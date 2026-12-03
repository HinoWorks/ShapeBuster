"""パワーアップエリア（pf_PowerArea）のドット絵。色はプレハブで付けるので、すべて白で描く。

使い方：python3 IconGen/power_area.py
  Assets/Prefab/Field に、床の光（fill）・縁（ring）・矢印（arrow）の PNG を書き出す。1 ドット = 1/32 ユニット。
  円の半径は 28 ドット（0.875 ユニット。BlockPowerArea の designRadius と同じ）。
"""
import math
import os
from PIL import Image

S, C, R = 64, 32.0, 28.0


def canvas(w, h, alpha):
    """alpha(x, y) が 0〜1 の濃さを返す。"""
    img = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    for y in range(h):
        for x in range(w):
            img.putpixel((x, y), (255, 255, 255, int(255 * alpha(x, y))))
    return img


def fill(x, y):
    """外ほど濃い 3 段の円。2 ドットの市松で段をなじませる。"""
    d = math.hypot((x // 2) * 2 + 1 - C, (y // 2) * 2 + 1 - C)
    if d > R - 1:
        return 0.0
    k = d / R + (0.06 if (x // 2 + y // 2) % 2 else -0.06)
    return 1.0 if k > 0.84 else 0.6 if k > 0.6 else 0.35


def ring(x, y):
    """8 つに切れた太い縁と、その内側の細い輪。"""
    dx, dy = (x // 2) * 2 + 1 - C, (y // 2) * 2 + 1 - C
    d = math.hypot(dx, dy)
    if R - 3.2 < d <= R + 0.8:
        turn = (math.degrees(math.atan2(dy, dx)) % 45.0) / 45.0
        return 1.0 if turn < 0.68 else 0.0
    return 0.0


def arrow(x, y):
    """上向きの山形（20x12）。"""
    k = abs(x // 2 * 2 + 1 - 10) // 2
    row = y // 2
    return 1.0 if k <= row < k + 2 and k <= 4 else 0.0


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    out = os.path.join(root, "Assets/Prefab/Field")
    canvas(S, S, fill).save(os.path.join(out, "sp_PowerArea_fill.png"))
    canvas(S, S, ring).save(os.path.join(out, "sp_PowerArea_ring.png"))
    canvas(20, 12, arrow).save(os.path.join(out, "sp_PowerArea_arrow.png"))


if __name__ == "__main__":
    main()
