# SE_Laser_2 から、高いシャーという音（ノイズ）を減らした版を作る
# 使い方：python3 SoundGen/laser_denoise.py
# macOS の afconvert で ogg を wav に変換してから読む。書き出し先は Assets/SE/Gen/
import numpy as np, struct, subprocess, tempfile, os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(ROOT, 'Assets', 'SE', 'SE_Laser_2.ogg')
OUT = os.path.join(ROOT, 'Assets', 'SE', 'Gen')
SR = 44100
N, HOP = 1024, 256

def read_wav(path):
    b = open(path, 'rb').read(); i = 12
    while i < len(b):
        cid = b[i:i + 4]; sz = struct.unpack('<I', b[i + 4:i + 8])[0]
        if cid == b'data':
            return np.frombuffer(b[i + 8:i + 8 + sz], dtype='<i2').astype(float) / 32768
        i += 8 + sz + (sz & 1)

def write_wav(path, x):
    d = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    with open(path, 'wb') as f:
        f.write(b'RIFF' + struct.pack('<I', 36 + len(d)) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 1, SR, SR * 2, 2, 16) + b'data' + struct.pack('<I', len(d)) + d)

def load_source():
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, 'src.wav')
        subprocess.run(['afconvert', '-f', 'WAVE', '-d', 'LEI16', '-c', '1', SRC, wav], check=True)
        return read_wav(wav)

def track(x):
    """澄んだ音の高さを、フレームごとに 2.5〜8.5 kHz の山から拾い、なめらかな線にする"""
    win = np.hanning(N); fr = np.fft.rfftfreq(N, 1 / SR); band = (fr > 2500) & (fr < 8500)
    ts, fs, ws = [], [], []
    for k in range(0, len(x) - N, HOP):
        s = np.abs(np.fft.rfft(x[k:k + N] * win))
        j = np.argmax(s * band)
        ts.append((k + N / 2) / SR); fs.append(fr[j]); ws.append(np.sqrt(np.mean(x[k:k + N] ** 2)))
    c = np.polyfit(ts, fs, 2, w=np.array(ws) + 1e-3)  # 大きいところを重く見て、2 次式で近づける
    return lambda t: np.polyval(c, t)

def stft_filter(x, gain_fn):
    """フレームごとに周波数ごとの倍率を掛けて、重ね合わせで戻す"""
    win = np.hanning(N); fr = np.fft.rfftfreq(N, 1 / SR)
    pad = np.concatenate([np.zeros(N), x, np.zeros(N)])
    y = np.zeros_like(pad); norm = np.zeros_like(pad)
    for k in range(0, len(pad) - N, HOP):
        t = (k - N + N / 2) / SR
        spec = np.fft.rfft(pad[k:k + N] * win) * gain_fn(fr, t)
        y[k:k + N] += np.fft.irfft(spec, N) * win; norm[k:k + N] += win ** 2
    y = y / np.maximum(norm, 1e-6)
    return y[N:N + len(x)]

def smooth_step(f, edge, width):
    """edge より上を width かけてなめらかに 0 にする"""
    return np.clip(1 - (f - edge) / width, 0, 1) ** 2

def match_rms(y, ref):
    r = np.sqrt(np.mean(ref ** 2)) / (np.sqrt(np.mean(y ** 2)) + 1e-9)
    y = y * r; m = np.abs(y).max()
    return y if m < 0.9 else y / m * 0.9

def fade(y, ms_in=2, ms_out=15):
    a, b = int(SR * ms_in / 1000), int(SR * ms_out / 1000)
    y = y.copy(); y[:a] *= np.linspace(0, 1, a); y[-b:] *= np.linspace(1, 0, b) ** 2
    return y

x = load_source()
f_of = track(x)

# 1. nohiss：澄んだ音より 1.5 kHz 上から先を切る。シャーだけ消して、ほかは元のまま
nohiss = stft_filter(x, lambda f, t: smooth_step(f, max(f_of(max(t, 0)), 3000) + 1500, 1500))

# 2. clean：澄んだ音の ±500 Hz だけを残し、そのほかは 15% にする。かすかなざらつきだけ残る
def clean_gain(f, t):
    c = f_of(max(t, 0)); d = np.abs(f - c)
    keep = np.clip(1 - (d - 500) / 400, 0, 1)
    return np.maximum(keep, 0.15 * smooth_step(f, c + 1000, 1000))
clean = stft_filter(x, clean_gain)

# 3. pure：同じ高さの動きと大きさの変わり方で、ノイズの無い音だけを作り直す
n = len(x); t = np.arange(n) / SR
ph = 2 * np.pi * np.cumsum(f_of(np.minimum(t, 0.2))) / SR
hop = int(SR * 0.005)
env = np.array([np.sqrt(np.mean(x[i:i + hop] ** 2)) for i in range(0, n, hop)])
env = np.convolve(env, np.ones(3) / 3, mode='same')
env = np.interp(t, np.arange(len(env)) * hop / SR, env)
pure = np.sin(ph) * env

for name, y in [('nohiss', nohiss), ('clean', clean), ('pure', pure)]:
    y = fade(match_rms(y, x))
    write_wav(os.path.join(OUT, f'SE_Laser_2_{name}.wav'), y)
    print(name, f'{len(y) / SR:.2f}s')
