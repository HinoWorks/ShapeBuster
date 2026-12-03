"""ステージ選択の「クリア済み」の星（17x17 のドット絵）。
使い方: python3 IconGen/stage_star.py [プレビューの出力先]
"""
import math
import os
import sys
from PIL import Image, ImageDraw

N, SS = 17, 16
OUT_PATH = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets/Texture/UI/ui_stage_star.png")
OUTLINE = (34, 32, 52, 255)
BASE, HI, SHADE = (255, 206, 72, 255), (255, 244, 180, 255), (214, 140, 40, 255)

# 5 つの角の星。大きく描いてから、ドットごとに半分以上塗られているかで決める。
c = N / 2
pts = []
for i in range(10):
    r = 7.9 if i % 2 == 0 else 3.9
    a = -math.pi / 2 + i * math.pi / 5
    pts.append(((c + r * math.cos(a)) * SS, (c + 0.6 + r * math.sin(a)) * SS))
big = Image.new("L", (N * SS, N * SS), 0)
ImageDraw.Draw(big).polygon(pts, fill=255)
small = big.resize((N, N), Image.BOX).load()
body = {(x, y) for x in range(N) for y in range(N) if small[min(x, N - 1 - x), y] >= 120}

img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
for x in range(N):
    for y in range(N):
        if (x, y) in body:
            if (x - 1, y) not in body or (x, y - 1) not in body:
                color = HI
            elif (x + 1, y) not in body or (x, y + 1) not in body:
                color = SHADE
            else:
                color = BASE
            img.putpixel((x, y), color)
        elif any((x + dx, y + dy) in body for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            img.putpixel((x, y), OUTLINE)
img.save(OUT_PATH)
print("saved", OUT_PATH)
if len(sys.argv) > 1:
    bg = Image.new("RGBA", (N * 16, N * 16), (151, 151, 151, 255))
    bg.alpha_composite(img.resize(bg.size, Image.NEAREST))
    bg.save(sys.argv[1])
