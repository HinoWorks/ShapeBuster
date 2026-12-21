# 復讐のツリーでスキルを取ったときの音の候補を作る（普通のツリーの音とは分ける）。
# 使い方：python3 SoundGen/revenge_gen.py [名前 …]　名前を並べるとその音だけ。書き出し先は Assets/SE/Gen/Revenge/
# 方針：普通のツリーの明るい音とは逆に、低く・暗く・少しずれた響きにする。ただし効果音の好み（さりげなく優しい）に合わせ、
# 大きな音・鋭い音・電子音にはしない。
import os, struct, sys
from types import SimpleNamespace
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SE', 'Gen', 'Revenge')
SR = 44100
TARGET_RMS = 0.06
rng = np.random.default_rng(31)


# ---- 道具（asmr_gen.py と同じもの。asmr_gen.py は読み込むと全部の音を書き出すので、写して使う） ----
def modes(f0, parts, dur, glide=0.0):
    n = int(SR * dur); t = np.arange(n) / SR
    bend = 1 + glide * np.exp(-t / 0.01)
    y = np.zeros(n)
    for ratio, amp, tau in parts:
        ph = 2 * np.pi * np.cumsum(f0 * ratio * bend) / SR + rng.uniform(0, 2 * np.pi)
        y += amp * np.sin(ph) * np.exp(-t / tau)
    return y


def bandpass(x, fc, q):
    y = np.zeros_like(x); x2 = x1 = y1 = y2 = 0.0
    for i in range(len(x)):
        w = 2 * np.pi * fc[i] / SR; al = np.sin(w) / (2 * q); c = np.cos(w); a0 = 1 + al
        yi = (al * x[i] - al * x2 + 2 * c * y1 - (1 - al) * y2) / a0
        x2, x1 = x1, x[i]; y2, y1 = y1, yi; y[i] = yi
    return y


def click(dur, fc, q, amp=1.0, tau=0.002):
    n = int(SR * dur); t = np.arange(n) / SR
    return bandpass(rng.standard_normal(n), np.full(n, fc), q) * np.exp(-t / tau) * amp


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
    y = np.zeros(max(len(x) for x in xs))
    for x in xs: y[:len(x)] += x
    return y


def finish(y):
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


g = SimpleNamespace(modes=modes, click=click, lowpass=lowpass, place=place, mix=mix, finish=finish, write=write, rng=rng)


def thump(f0, dur=0.35, amp=1.0):
    """胸の奥でくぐもって鳴る、低い「どくん」。下がりながら消えるサイン波に、こもったノイズを少し足す"""
    n = int(SR * dur); t = np.arange(n) / SR
    f = f0 * (1 + 0.6 * np.exp(-t / 0.03))
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.09)
    noise = g.lowpass(g.rng.standard_normal(n), 300) * np.exp(-t / 0.02) * 0.6
    return (body + noise) * amp


def dark_bell(f0, dur=1.6, amp=1.0):
    """低い鐘。倍音を整数からずらして、少し濁った響きにする"""
    return g.modes(f0, [(1.0, 1.0, 0.7), (2.41, 0.45, 0.35), (3.93, 0.2, 0.18), (1.006, 0.6, 0.8)], dur) * amp


def music_box(f0, dur=1.2, amp=1.0):
    """オルゴールの 1 音。少しだけ音程を外す（ずれた 2 本を重ねる）"""
    tine = [(1.0, 1.0, 0.5), (3.0, 0.18, 0.12), (5.4, 0.06, 0.05)]
    a = g.modes(f0, tine, dur)
    b = g.modes(f0 * 1.012, tine, dur) * 0.55
    return g.mix(a + b, g.click(0.02, 3000, 2, 0.15)) * amp


def note(name):
    """音名から高さ（A4 = 440）"""
    names = {'C': -9, 'C#': -8, 'D': -7, 'D#': -6, 'E': -5, 'F': -4, 'F#': -3, 'G': -2, 'G#': -1, 'A': 0, 'A#': 1, 'B': 2}
    return 440.0 * 2 ** ((names[name[:-1]] + 12 * (int(name[-1]) - 4)) / 12)


def heart():
    """A：くぐもった心臓の音（どくん・どくん）と、遠くで鳴る低い鐘"""
    return g.place(1.6, [(0.0, thump(55)), (0.22, thump(48, amp=0.7)), (0.05, dark_bell(note('D3'), amp=0.25))])


def bell():
    """B：低い鐘を 1 つ。根音と、半音ずれた音をわずかに重ねる"""
    return g.mix(dark_bell(note('C3')), dark_bell(note('C#3'), amp=0.18))


def box():
    """C：音程の少し外れたオルゴールが、短調で 2 音下がる"""
    return g.place(1.5, [(0.0, music_box(note('E5'))), (0.16, music_box(note('C5'), amp=0.8))])


def box_all():
    """C の全部取ったとき：短調で 4 音下がり、最後に低い鐘と心臓の音が重なる"""
    seq = ['B5', 'G5', 'E5', 'D#5']
    parts = [(i * 0.17, music_box(note(n), amp=1.0 - 0.1 * i)) for i, n in enumerate(seq)]
    parts += [(0.68, dark_bell(note('E3'), dur=2.2, amp=0.4)), (0.68, thump(50, amp=0.8))]
    return g.place(2.8, parts)


def heart_all():
    """A の全部取ったとき：心臓の音が 2 回と、半音でぶつかる低い鐘"""
    parts = [(0.0, thump(55)), (0.22, thump(48, amp=0.7)), (0.75, thump(55)), (0.97, thump(48, amp=0.7)),
             (0.75, dark_bell(note('D3'), dur=2.2, amp=0.5)), (0.75, dark_bell(note('D#3'), dur=2.2, amp=0.15))]
    return g.place(3.0, parts)


def heart_only():
    """D：心臓の音だけ（どくん・どくん）。鐘を重ねず、くぐもった低い 2 拍だけにする"""
    return g.place(0.7, [(0.0, thump(55)), (0.22, thump(48, amp=0.7))])


def reveal():
    """E：次のノードが出てくるときの音。低く外れたオルゴールの 1 音を、こもらせて短く。何度か続けて鳴るので控えめにする"""
    return g.lowpass(music_box(note('A4'), dur=0.6), 2500)


def reveal_heart():
    """E2：出てくるときの音の別案。小さな心臓の音 1 拍"""
    return thump(60, dur=0.3, amp=0.8)


SOUNDS = {
    'SE_Revenge_E_reveal': reveal,
    'SE_Revenge_E2_reveal_heart': reveal_heart,
    'SE_Revenge_D_heart_only': heart_only,
    'SE_Revenge_A_heart': heart,
    'SE_Revenge_B_bell': bell,
    'SE_Revenge_C_box': box,
    'SE_Revenge_C_box_all': box_all,
    'SE_Revenge_A_heart_all': heart_all,
}


def main():
    os.makedirs(OUT, exist_ok=True)
    names = sys.argv[1:] or list(SOUNDS)
    for name in names:
        y = g.finish(SOUNDS[name]())
        g.write(os.path.join(OUT, name + '.wav'), y)
        print(name, f'{len(y) / SR:.2f}s')


if __name__ == '__main__':
    main()
