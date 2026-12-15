"""リザルトの進捗ゲージで、倒したボスの顔に押す ✕。ペンで書いたような、少し曲がった 2 本の線。
16x16 ドットで描き、1 ドットを 2px にして 32x32 で出す。赤茶の線に、こげ茶の輪郭。

使い方：python3 IconGen/result_boss_cross.py
  出力は Assets/Resources/Result/result_boss_cross.png（実行時に Resources.Load で読む）。
"""
import os
from PIL import Image

N = 16
SCALE = 2
OUT_PATH = "Assets/Resources/Result/result_boss_cross.png"
INK = (196, 58, 48, 255)
OUT = (60, 22, 20, 255)

# '#' が線。輪郭は自動でつける。少しずらして手書きに見せる。
SHAPE = [
    "................",
    "..##............",
    "..###.......##..",
    "...###.....###..",
    "....###...###...",
    ".....###.###....",
    "......#####.....",
    ".......###......",
    "......#####.....",
    ".....###.###....",
    "....###...###...",
    "...###.....###..",
    "..###.......###.",
    "..##.........#..",
    "................",
    "................",
]


def build():
    fill = {(x, y) for y, r in enumerate(SHAPE) for x, c in enumerate(r) if c == "#"}
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    px = img.load()
    for x, y in fill:
        px[x, y] = INK
    for x, y in fill:
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1):
                nx, ny = x + ox, y + oy
                if 0 <= nx < N and 0 <= ny < N and (nx, ny) not in fill and px[nx, ny][3] == 0:
                    px[nx, ny] = OUT
    return img.resize((N * SCALE, N * SCALE), Image.NEAREST)


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    os.chdir(os.path.dirname(here))
    build().save(OUT_PATH)
    print("saved", OUT_PATH)


if __name__ == "__main__":
    main()
