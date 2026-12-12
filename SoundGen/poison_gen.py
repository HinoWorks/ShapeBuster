# 毒沼が出たときの音を作る（SEType.Poison 用）
# 使い方：python3 SoundGen/poison_gen.py　書き出し先は Assets/SE/Gen/
# 泡の音は、鳴った直後に高さが少し上がる（小さな泡ほど高い）。これを短いサイン波で作り、
# こもったノイズの「じゅわっ」と組み合わせる。チルな調子に合うよう、高い音とざらつきは控えめにする。
import numpy as np, struct, os

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SE', 'Gen')
TARGET_RMS = 0.08  # 何度も鳴る音ではないが、ほかの音より前に出ないように小さめ
rng = np.random.default_rng(11)

def bubble(f0, dur=0.07, rise=1.6, tau=0.025, amp=1.0):
    """泡 1 つ。f0 から f0*rise へ高さが上がりながら、すぐ消える"""
    n = int(SR * dur); t = np.arange(n) / SR
    f = f0 * (1 + (rise - 1) * (1 - np.exp(-t / 0.02)))
    ph = 2 * np.pi * np.cumsum(f) / SR
    e = np.clip(t / 0.003, 0, 1) * np.exp(-t / tau)
    return amp * np.sin(ph) * e

def lowpass(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); p = 0.0
    for i in range(len(x)):
        p = (1 - a) * x[i] + a * p; y[i] = p
    return y

def bandpass(x, fc, q):
    """中心周波数が時間で動くバンドパス（fc は配列）"""
    y = np.zeros_like(x); x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        w = 2 * np.pi * fc[i] / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
        a0 = 1 + al
        yi = (al * x[i] - al * x2 + 2 * c * y1 - (1 - al) * y2) / a0
        x2, x1 = x1, x[i]; y2, y1 = y1, yi; y[i] = yi
    return y

def place(total, parts):
    """(開始秒, 音) を重ねる"""
    y = np.zeros(int(SR * total))
    for start, s in parts:
        i = int(SR * start); m = min(len(s), len(y) - i)
        if m > 0: y[i:i + m] += s[:m]
    return y

def finish(y, tail=0.04):
    """音が消えたところ（一番大きいところの 1% を下回ったところ）の 15 ms 先で切り、なめらかに終える"""
    loud = np.where(np.abs(y) > np.abs(y).max() * 0.01)[0]
    y = y[:min(len(y), loud[-1] + int(SR * 0.015))].copy()
    a, b = int(SR * 0.002), min(int(SR * tail), len(y) // 3)
    y[:a] *= np.linspace(0, 1, a); y[-b:] *= np.linspace(1, 0, b) ** 2
    y = y / (np.sqrt(np.mean(y ** 2)) + 1e-9) * TARGET_RMS
    m = np.abs(y).max()
    return y if m <= 0.7 else y / m * 0.7

def write(path, x):
    d = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    with open(path, 'wb') as f:
        f.write(b'RIFF' + struct.pack('<I', 36 + len(d)) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 1, SR, SR * 2, 2, 16) + b'data' + struct.pack('<I', len(d)) + d)

V = {}
# どれも 0.3 秒前後で終わる。ほかの音がたくさん鳴っている中で、さっと終わるようにする（2026-12-10）

# A：ぽこぽこ。泡を 3 つ、間を詰めて。だんだん小さく、少し高くなる
parts = []
for k, (start, f0) in enumerate([(0.0, 340), (0.065, 450), (0.13, 560)]):
    parts.append((start, bubble(f0, 0.07, 1.7, 0.022, 1.0 * 0.78 ** k)))
V['A_bubbles'] = finish(place(0.22, parts), 0.03)

# B：じゅわっ。こもったノイズが短く広がって下がり、小さな泡が 2 つはじける
dur = 0.22; n = int(SR * dur); t = np.arange(n) / SR
fc = 900 * np.exp(-t / 0.12) + 280
hiss = lowpass(bandpass(rng.standard_normal(n), fc, 1.8), 2500)
e = np.clip(t / 0.025, 0, 1) * np.exp(-np.maximum(t - 0.025, 0) / 0.08)
body = hiss * e * 0.7
pops = place(dur, [(0.03, bubble(450, 0.06, 1.6, 0.02, 0.6)), (0.11, bubble(560, 0.06, 1.6, 0.018, 0.4))])
V['B_fizz'] = finish(body + pops, 0.05)

# C：どろっ。低い大きな泡が 1 つ「ぼこっ」と上がり、すぐあとに小さな泡が 1 つ
big_n = int(SR * 0.14); tb = np.arange(big_n) / SR
fb = 170 * (1 + 0.9 * (1 - np.exp(-tb / 0.04))) * (1 + 0.02 * np.sin(2 * np.pi * 18 * tb))
big = np.sin(2 * np.pi * np.cumsum(fb) / SR) * np.clip(tb / 0.006, 0, 1) * np.exp(-tb / 0.045)
big += 0.3 * np.sin(2 * 2 * np.pi * np.cumsum(fb) / SR) * np.exp(-tb / 0.02)
V['C_gloop'] = finish(place(0.26, [(0.0, big), (0.12, bubble(400, 0.07, 1.7, 0.02, 0.35))]), 0.03)

# D：ぷくぷく（小さめ）。高めの小さな泡を細かく 4 つ。いちばん目立たない
parts = []
starts = np.cumsum([0.0, 0.035, 0.04, 0.045])
for k, s0 in enumerate(starts):
    f0 = rng.uniform(650, 950)
    parts.append((s0, bubble(f0, 0.05, 1.5, 0.013, 0.88 ** k)))
V['D_tiny'] = finish(place(0.2, parts), 0.03)

os.makedirs(OUT, exist_ok=True)
for k, v in V.items():
    write(os.path.join(OUT, f'SE_Poison_gen_{k}.wav'), v)
    print(k, f'{len(v) / SR:.2f}s')
