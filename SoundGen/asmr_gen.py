# ASMR でよく使われる題材の音を作る（当たりの音などの候補）
# 使い方：python3 SoundGen/asmr_gen.py [名前 …]　名前を並べるとその音だけ。書き出し先は Assets/SE/Gen/ASMR/
# 叩く音は「いくつかの高さのサイン波が、それぞれの速さで消えていく」で作る（物ごとに高さの比と消える速さを変える）。
# 叩いた瞬間の「こつ」は、ごく短いノイズで足す。どれも短く、高すぎる音とざらつきは控えめにする。
import numpy as np, struct, os, sys

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SE', 'Gen', 'ASMR')
TARGET_RMS = 0.06
rng = np.random.default_rng(23)

def modes(f0, parts, dur, glide=0.0):
    """叩いた物の響き。parts は (高さの比, 大きさ, 消える速さ[秒])。glide は最初に少し下がる量"""
    n = int(SR * dur); t = np.arange(n) / SR
    bend = 1 + glide * np.exp(-t / 0.01)
    y = np.zeros(n)
    for ratio, amp, tau in parts:
        ph = 2 * np.pi * np.cumsum(f0 * ratio * bend) / SR + rng.uniform(0, 2 * np.pi)
        y += amp * np.sin(ph) * np.exp(-t / tau)
    return y

def click(dur, fc, q, amp=1.0, tau=0.002):
    """叩いた瞬間の短いノイズ"""
    n = int(SR * dur); t = np.arange(n) / SR
    return bandpass(rng.standard_normal(n), np.full(n, fc), q) * np.exp(-t / tau) * amp

def bandpass(x, fc, q):
    y = np.zeros_like(x); x2 = x1 = y1 = y2 = 0.0
    for i in range(len(x)):
        w = 2 * np.pi * fc[i] / SR; al = np.sin(w) / (2 * q); c = np.cos(w); a0 = 1 + al
        yi = (al * x[i] - al * x2 + 2 * c * y1 - (1 - al) * y2) / a0
        x2, x1 = x1, x[i]; y2, y1 = y1, yi; y[i] = yi
    return y

def lowpass(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); p = 0.0
    for i in range(len(x)):
        p = (1 - a) * x[i] + a * p; y[i] = p
    return y

def place(total, parts):
    y = np.zeros(int(SR * total))
    for start, s in parts:
        i = int(SR * start); m = min(len(s), len(y) - i)
        if m > 0: y[i:i + m] += s[:m]
    return y

def mix(*xs):
    """長さの違う音を、頭をそろえて重ねる"""
    y = np.zeros(max(len(x) for x in xs))
    for x in xs: y[:len(x)] += x
    return y

def finish(y):
    """音が消えたところで切り、頭と終わりをなめらかにして、大きさをそろえる"""
    loud = np.where(np.abs(y) > np.abs(y).max() * 0.01)[0]
    y = y[:min(len(y), loud[-1] + int(SR * 0.01))].copy()
    a, b = int(SR * 0.001), min(int(SR * 0.015), len(y) // 3)
    y[:a] *= np.linspace(0, 1, a); y[-b:] *= np.linspace(1, 0, b) ** 2
    y = y / (np.sqrt(np.mean(y ** 2)) + 1e-9) * TARGET_RMS
    m = np.abs(y).max()
    return y if m <= 0.6 else y / m * 0.6

def write(path, x):
    d = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    with open(path, 'wb') as f:
        f.write(b'RIFF' + struct.pack('<I', 36 + len(d)) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 1, SR, SR * 2, 2, 16) + b'data' + struct.pack('<I', len(d)) + d)

V = {}

# 01 ワイングラスを指先で叩く「ちん」。倍音がずれていて、少し長く澄んで残る
V['01_glass_tap'] = finish(mix(modes(2300, [(1, 1, 0.12), (2.32, 0.35, 0.05), (4.1, 0.15, 0.02)], 0.35),
                               click(0.01, 5000, 2, 0.15)))

# 02 木のブロックを叩く「こっ」。低めで、すぐ消える
V['02_wood_tap'] = finish(mix(modes(620, [(1, 1, 0.025), (2.6, 0.5, 0.012), (4.3, 0.2, 0.006)], 0.12),
                              click(0.01, 1800, 1.5, 0.4, 0.0015)))

# 03 水滴「ぴちょん」。泡の音で、鳴った直後に高さが上がる
n = int(SR * 0.09); t = np.arange(n) / SR
f = 900 * (1 + 0.9 * (1 - np.exp(-t / 0.012)))
V['03_water_drop'] = finish(np.sin(2 * np.pi * np.cumsum(f) / SR) * np.clip(t / 0.002, 0, 1) * np.exp(-t / 0.022))

# 04 プチプチをつぶす「ぷちっ」。こもった破裂音に、小さな低い響き
pop = lowpass(click(0.03, 1400, 1.2, 1.0, 0.004), 4000)
V['04_bubble_wrap'] = finish(mix(pop, 0.4 * modes(380, [(1, 1, 0.012)], 0.05)))

# 05 ビー玉どうしが当たる「かちっ」。高くて硬い音が、ほぼ同時に 2 回
one = lambda f0: mix(modes(f0, [(1, 1, 0.018), (2.75, 0.5, 0.008)], 0.08), click(0.006, 6000, 3, 0.2, 0.001))
V['05_marble_click'] = finish(lowpass(place(0.1, [(0.0, one(3100)), (0.011, 0.5 * one(3400))]), 7000))

# 06 陶器のカップを叩く「こん」。グラスより低く、少し早く消える
V['06_ceramic_tap'] = finish(mix(modes(1350, [(1, 1, 0.06), (2.1, 0.45, 0.03), (3.6, 0.2, 0.012)], 0.22),
                                 click(0.008, 3000, 2, 0.25)))

# 07 グラスの中の氷「からん」。小さく高い当たりが、間をあけて 3 つ
ice = lambda f0, a: a * modes(f0, [(1, 1, 0.03), (1.9, 0.5, 0.015), (3.3, 0.25, 0.008)], 0.1)
V['07_ice_clink'] = finish(lowpass(place(0.2, [(0.0, ice(2600, 1.0)), (0.045, ice(3050, 0.6)), (0.09, ice(2800, 0.4))]), 7000))

# 08 やわらかいキーボードの「とこっ」。低い「と」に、こもった「こっ」
thock = modes(210, [(1, 1, 0.02), (2.2, 0.4, 0.01)], 0.08)
V['08_soft_key'] = finish(mix(thock, lowpass(click(0.02, 2200, 1.5, 0.6, 0.003), 5000)))

# 09 プラスチックを爪で叩く「とっ」。細い「と」に、ケースの小さな響き
V['09_nail_tap'] = finish(mix(click(0.015, 3200, 2.5, 1.0, 0.0018), 0.5 * modes(950, [(1, 1, 0.015), (2.4, 0.4, 0.007)], 0.06)))

# 10 カリンバ「ぽろん」。高さの比がずれた倍音が、やわらかく残る
V['10_kalimba'] = finish(mix(modes(880, [(1, 1, 0.25), (5.4, 0.25, 0.02), (11.2, 0.08, 0.008)], 0.45),
                             click(0.006, 2500, 2, 0.1)))

# --- 追加の 20 個（2026-12-12）。上の 10 個と乱数の順がずれないよう、ここから下に足す ---

def taps(total, hits):
    """同じ物が何度か当たる音。hits は (始まり[秒], 音)"""
    return place(total, hits)

def noise_swell(dur, f0, f1, q, rise, fall):
    """ノイズの帯が f0 → f1 に動きながら、ふくらんで消える（紙・ページの音）"""
    n = int(SR * dur); t = np.arange(n) / SR
    fc = f0 + (f1 - f0) * t / dur
    e = np.minimum(np.clip(t / rise, 0, 1), np.exp(-np.maximum(t - rise, 0) / fall))
    return bandpass(rng.standard_normal(n), fc, q) * e

def crackle(dur, count, fc, q, decay):
    """細かい「ぱち」をばらばらに並べる"""
    hits = []
    for i in range(count):
        at = rng.uniform(0, dur * 0.8); a = np.exp(-at / decay) * rng.uniform(0.4, 1.0)
        hits.append((at, click(0.006, fc * rng.uniform(0.8, 1.25), q, a, 0.0007)))
    return place(dur, hits)

def rising_blip(f_start, rise, dur, tau):
    """泡の音。鳴った直後に高さが上がる"""
    n = int(SR * dur); t = np.arange(n) / SR
    f = f_start * (1 + rise * (1 - np.exp(-t / 0.012)))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.clip(t / 0.002, 0, 1) * np.exp(-t / tau)

# 11 鉛筆の先で机を叩く「とっ」。木より細く高い
V['11_pencil_desk'] = finish(mix(modes(1100, [(1, 1, 0.012), (2.9, 0.4, 0.006)], 0.06),
                                 click(0.01, 2600, 2, 0.6, 0.0015)))

# 12 お箸どうしが当たる「かちっ」。竹の乾いた音が、ほぼ同時に 2 回
bamboo = lambda f0, a: a * mix(modes(f0, [(1, 1, 0.015), (2.7, 0.5, 0.007), (5.1, 0.15, 0.004)], 0.06),
                               click(0.006, 3500, 2, 0.4, 0.001))
V['12_chopsticks'] = finish(lowpass(taps(0.08, [(0.0, bamboo(1800, 1.0)), (0.009, bamboo(1950, 0.5))]), 7000))

# 13 小石どうしが当たる「こちっ」。響きが詰まっていて、少しざらっとする
V['13_pebble_clack'] = finish(lowpass(mix(modes(2200, [(1, 1, 0.008), (1.7, 0.7, 0.006), (2.9, 0.5, 0.004)], 0.04),
                                          click(0.01, 3500, 1.2, 0.8, 0.0012)), 6000))

# 14 コルクを抜く「ぽん」。低い音が少し下がりながら消える
V['14_cork_pop'] = finish(mix(modes(380, [(1, 1, 0.03), (2, 0.2, 0.01)], 0.12, glide=0.5),
                              lowpass(click(0.01, 1500, 1, 0.5, 0.002), 3000)))

# 15 小さな硬貨を指ではじく「ちん」。金属らしく、倍音が長めに残る
V['15_coin_tap'] = finish(lowpass(mix(modes(3200, [(1, 1, 0.08), (2.76, 0.3, 0.04), (5.4, 0.1, 0.015)], 0.25),
                                      click(0.004, 5000, 3, 0.2, 0.0008)), 7000))

# 16 風鈴「ちりん」。2 回当たって、長く澄んで残る（一番長い）
chime = lambda f0, a: a * modes(f0, [(1, 1, 0.3), (2.76, 0.25, 0.1), (5.4, 0.06, 0.03)], 0.6)
V['16_wind_chime'] = finish(lowpass(taps(0.65, [(0.0, chime(1568, 1.0)), (0.07, chime(1760, 0.45))]), 7000))

# 17 本のページをめくる「ぱらっ」。ノイズの帯がふわっと上がって消える
V['17_page_flip'] = finish(lowpass(noise_swell(0.14, 1500, 3500, 1.0, 0.03, 0.035), 3500))

# 18 ガラスの瓶を爪で叩く「こん」。ワイングラスより低く、厚い
V['18_jar_tap'] = finish(mix(modes(950, [(1, 1, 0.05), (2.4, 0.4, 0.025), (4.6, 0.15, 0.01)], 0.2),
                             click(0.008, 4000, 2, 0.3, 0.001)))

# 19 水の中の泡「ぽこっ」。水滴（03）より低く、丸い
V['19_bubble_bloop'] = finish(rising_blip(420, 0.7, 0.12, 0.03))

# 20 炭酸の泡がはじける「ぷちぷち」。小さな粒がばらばらに鳴って、だんだん減る
V['20_fizz'] = finish(lowpass(crackle(0.25, 14, 2400, 1.5, 0.1), 3000))

# 21 木のビーズが転がる「からから」。小さな当たりが 4 つ
bead = lambda f0, a: a * mix(modes(f0, [(1, 1, 0.01), (2.6, 0.4, 0.005)], 0.04), click(0.005, 3000, 2, 0.3, 0.001))
V['21_wood_beads'] = finish(taps(0.14, [(0.0, bead(1700, 1.0)), (0.035, bead(1950, 0.7)), (0.06, bead(1600, 0.5)), (0.09, bead(1850, 0.3))]))

# 22 段ボール箱を指で叩く「ぼこっ」。こもった低い音
V['22_cardboard_tap'] = finish(mix(lowpass(click(0.05, 400, 0.8, 1.0, 0.008), 1200),
                                   modes(180, [(1, 1, 0.02)], 0.06)))

# 23 ボールペンをノックする「かちっ」。押して、少しあとに戻る音
pen = lambda a, f0: a * mix(click(0.008, 4000, 3, 1.0, 0.0008), modes(f0, [(1, 1, 0.006)], 0.02))
V['23_pen_click'] = finish(lowpass(taps(0.06, [(0.0, pen(1.0, 2600)), (0.028, pen(0.5, 2300))]), 7000))

# 24 小枝を折る「ぱきっ」。乾いた割れる音に、小さなかけらの音が続く
V['24_twig_snap'] = finish(lowpass(mix(click(0.015, 2500, 0.8, 1.0, 0.002),
                                       0.4 * modes(900, [(1, 1, 0.01)], 0.04),
                                       0.4 * crackle(0.05, 4, 3000, 1.5, 0.02)), 5000))

# 25 ボタンが机に落ちる「ころん」。跳ねるたびに間が詰まって小さくなる
btn = lambda a: a * mix(modes(2400, [(1, 1, 0.01), (2.3, 0.4, 0.005)], 0.04), click(0.004, 4000, 2, 0.3, 0.0008))
V['25_button_drop'] = finish(lowpass(taps(0.15, [(0.0, btn(1.0)), (0.05, btn(0.55)), (0.085, btn(0.3)), (0.105, btn(0.15))]), 7000))

# 26 スプーンでマグカップを叩く「ちん」。陶器の響きに、金属の硬い当たり
V['26_spoon_mug'] = finish(lowpass(mix(modes(1700, [(1, 1, 0.08), (2.2, 0.35, 0.04), (3.9, 0.12, 0.015)], 0.28),
                                       click(0.004, 6000, 3, 0.35, 0.0008)), 7000))

# 27 傘に雨粒が落ちる「ぽつ」。やわらかい当たりに、布の小さな響き
V['27_rain_umbrella'] = finish(mix(lowpass(click(0.03, 900, 1, 1.0, 0.004), 2500),
                                   0.5 * modes(650, [(1, 1, 0.01)], 0.04, glide=0.3)))

# 28 紙をくしゃっとする「かさっ」。ざらっとした音の粒が、短く集まる
V['28_paper_crinkle'] = finish(lowpass(mix(0.5 * noise_swell(0.1, 2000, 2800, 0.8, 0.01, 0.03),
                                           crackle(0.1, 10, 2500, 1.0, 0.05)), 3500))

# 29 シャボン玉が割れる「ぷっ」。ごく小さく短い
V['29_soap_bubble'] = finish(mix(modes(1200, [(1, 1, 0.006)], 0.03), lowpass(click(0.01, 2000, 1, 0.4, 0.001), 5000)))

# 30 木琴「ぽん」。カリンバ（10）より木らしく、短く消える
V['30_xylophone'] = finish(mix(modes(1047, [(1, 1, 0.09), (3.93, 0.3, 0.02), (9.2, 0.05, 0.006)], 0.3),
                               click(0.006, 2000, 2, 0.15, 0.0015)))

os.makedirs(OUT, exist_ok=True)
only = set(sys.argv[1:])
for k, v in V.items():
    if only and k not in only: continue
    write(os.path.join(OUT, f'SE_ASMR_{k}.wav'), v)
    print(k, f'{len(v) / SR:.2f}s')
