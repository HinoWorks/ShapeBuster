# SE_Laser_2 をもとに、イメージを変えたレーザー音を作る
import numpy as np, struct, sys, os
SR = 44100
rng = np.random.default_rng(7)

def env(n, attack, decay_tau, hold=0.0):
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    d = np.where(t < attack + hold, 1.0, np.exp(-(t - attack - hold) / decay_tau))
    return a * d

def sweep(f0, f1, dur, curve=2.0):
    """f0 から f1 へ、指数っぽく下がる高さの位相"""
    n = int(SR * dur); t = np.arange(n) / n
    f = f1 + (f0 - f1) * (1 - t) ** curve
    return 2 * np.pi * np.cumsum(f) / SR, f

def biquad_bp(x, fc, q):
    """中心周波数が時間で動くバンドパス（fc は配列）"""
    y = np.zeros_like(x); x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        w = 2 * np.pi * fc[i] / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
        b0, b2 = al, -al; a0, a1, a2 = 1 + al, -2 * c, 1 - al
        yi = (b0 * x[i] + b2 * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1 = x1, x[i]; y2, y1 = y1, yi; y[i] = yi
    return y

def lowpass(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); p = 0.0
    for i in range(len(x)):
        p = (1 - a) * x[i] + a * p; y[i] = p
    return y

TARGET_RMS = 0.11  # 元の SE_Laser_2 に近い大きさ（元は 0.097。高い音ほど大きく聞こえるので少しだけ上げる）

def finish(x, peak=0.7, tail=0.03):
    """頭と終わりをなめらかにして、大きさをそろえる。peak は上限として使う"""
    n = len(x); fo = int(SR * tail)
    x = x.copy(); x[:int(SR * 0.002)] *= np.linspace(0, 1, int(SR * 0.002))
    x[-fo:] *= np.linspace(1, 0, fo) ** 2
    x = x / (np.sqrt(np.mean(x ** 2)) + 1e-9) * TARGET_RMS
    m = np.abs(x).max()
    return x if m <= peak else x / m * peak

def write(path, x):
    d = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    with open(path, 'wb') as f:
        f.write(b'RIFF' + struct.pack('<I', 36 + len(d)) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 1, SR, SR * 2, 2, 16) + b'data' + struct.pack('<I', len(d)) + d)

# 使い方：python3 SoundGen/laser_gen.py [名前 …]
#   名前（A_soft・D_short など）を並べると、その音だけを書き出す。省くと全部。
#   書き出し先は Assets/SE/Gen/。ただし、同じ名前のファイルが Assets/SE/ に移してあれば、そちらを上書きする。
ROOT_SE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SE')
only = set(sys.argv[1:])
V = {}

# A：やわらかいピュン。元の下がり方を 1 オクターブ半低くして、ノイズを減らす
dur = 0.24; ph, f = sweep(2600, 900, dur, 1.6); n = len(ph)
tone = np.sin(ph) + 0.25 * np.sin(2 * ph) * np.exp(-np.arange(n) / SR / 0.04)
noise = biquad_bp(rng.standard_normal(n), f * 1.5, 4) * 0.25
V['A_soft'] = finish((tone + noise) * env(n, 0.004, 0.07), 0.65)

# B：ガラスの光線。ベルのような音（倍音がずれている）が少しだけ下がって、きらっと消える
dur = 0.32; n = int(SR * dur); t = np.arange(n) / SR
glide = 1 - 0.12 * (1 - np.exp(-t / 0.05))
x = np.zeros(n)
for ratio, amp, tau in [(1, 1, 0.09), (2.76, 0.45, 0.05), (5.4, 0.25, 0.025), (8.9, 0.12, 0.015)]:
    x += amp * np.sin(2 * np.pi * np.cumsum(1900 * ratio * glide) / SR) * np.exp(-t / tau)
shimmer = biquad_bp(rng.standard_normal(n), np.full(n, 6500.0), 6) * 0.15 * np.exp(-t / 0.03)
V['B_glass'] = finish((x + shimmer) * env(n, 0.002, 1.0), 0.6, 0.05)

# C：スーッと横に流れる音（横のレーザー向け）。こもったノイズの帯が下がり、細い音が添う
dur = 0.30; ph, f = sweep(3200, 1100, dur, 1.2); n = len(ph); t = np.arange(n) / SR
whoosh = biquad_bp(rng.standard_normal(n), f, 3.5)
whoosh = lowpass(whoosh, 5000)
tone = 0.35 * np.sin(ph * 0.5)
e = np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 1.5
V['C_sweep'] = finish((whoosh + tone) * e, 0.6, 0.04)

# D：ピピュッと 2 本（十字のレーザー向け）。少しずらして 2 つの下がる音を重ねる
dur = 0.26; n = int(SR * dur); x = np.zeros(n)
for start, f0, f1, amp in [(0.0, 2400, 1100, 1.0), (0.045, 3000, 1300, 0.8)]:
    m = int(SR * (dur - start)); ph, f = sweep(f0, f1, dur - start, 1.8)
    seg = (np.sin(ph) + 0.15 * np.sin(3 * ph)) * env(m, 0.003, 0.055) * amp
    x[int(SR * start):int(SR * start) + m] += seg[:n - int(SR * start)]
V['D_double'] = finish(x, 0.6)

# E：元の形のまま丸くする。7.1k→3.7k を 3.6k→1.85k に下げ、シャーを弱めて、2 回目のふくらみも残す
dur = 0.22; ph, f = sweep(3600, 1850, dur, 1.0); n = len(ph); t = np.arange(n) / SR
tone = np.sin(ph)
hiss = lowpass(biquad_bp(rng.standard_normal(n), f * 1.1, 2.5), 6000) * 0.5
e = np.exp(-((t - 0.04) / 0.035) ** 2) + 0.35 * np.exp(-((t - 0.17) / 0.025) ** 2)
e[t < 0.04] = np.maximum(e[t < 0.04], np.clip(t[t < 0.04] / 0.04, 0, 1))
V['E_round'] = finish((tone + hiss) * e, 0.65)

# --- 続けて鳴らす用（2026-12-10）---
# A と D は気に入られたが、続けて鳴るとうるさかった。雰囲気はそのままで、
# 長さを半分にし（重なりにくくする）、すぐ消えるようにし、耳につく 1〜2.5 kHz を少し下げる。
# 大きさも少し小さくする（rms 0.085）。上の A〜E と乱数の順がずれないよう、ここから下に足す。
REPEAT_RMS = 0.085

def soften(x):
    """4 kHz より上をなだらかに落とし、角を丸める"""
    return lowpass(x, 4000)

# A_short：やわらかい「ぴゅっ」。A の下がり方を少し低く、0.12 秒に詰める
dur = 0.12; ph, f = sweep(2100, 850, dur, 1.6); n = len(ph)
tone = np.sin(ph) + 0.15 * np.sin(2 * ph) * np.exp(-np.arange(n) / SR / 0.02)
V['A_short'] = finish(soften(tone * env(n, 0.003, 0.03)), 0.6, 0.025) * (REPEAT_RMS / TARGET_RMS)

# D_short：「ぴぴゅっ」を短く。2 本のずれを 0.045 → 0.03 秒に詰め、0.13 秒で終える
dur = 0.13; n = int(SR * dur); x = np.zeros(n)
for start, f0, f1, amp in [(0.0, 1900, 900, 1.0), (0.03, 2400, 1100, 0.7)]:
    m = int(SR * (dur - start)); ph, f = sweep(f0, f1, dur - start, 1.8)
    seg = (np.sin(ph) + 0.1 * np.sin(3 * ph)) * env(m, 0.003, 0.028) * amp
    x[int(SR * start):int(SR * start) + m] += seg[:n - int(SR * start)]
V['D_short'] = finish(soften(x), 0.6, 0.025) * (REPEAT_RMS / TARGET_RMS)

os.makedirs(os.path.join(ROOT_SE, 'Gen'), exist_ok=True)
for k, v in V.items():
    if only and k not in only: continue
    name = f'SE_Laser_gen_{k}.wav'
    moved = os.path.join(ROOT_SE, name)
    path = moved if os.path.exists(moved) else os.path.join(ROOT_SE, 'Gen', name)
    write(path, v)
    print(k, f'{len(v)/SR:.2f}s', os.path.relpath(path, os.path.join(ROOT_SE, '..', '..')))
