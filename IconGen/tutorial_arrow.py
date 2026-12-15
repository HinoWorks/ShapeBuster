"""資源を拾う案内（TutorialCollectArrow）の下向き矢印。マウスのカーソル（pointer_icons.py）と同じ色と輪郭のドット絵。
16x16 ドットで描き、1 ドットを 2px にして 32x32 で出す。先は下の真ん中。

使い方：python3 IconGen/tutorial_arrow.py
  出力は Assets/Resources/Tutorial/tutorial_arrow.png（実行時に Resources.Load で読む）。
  確認用に、暗い地と明るい地に並べたものを IconGen/_preview_tutorial_arrow.png に出す。
"""
import os
from PIL import Image

from pointer_icons import N, SCALE, OUT, HI, BASE, SHADE

OUT_PATH = "Assets/Resources/Tutorial/tutorial_arrow.png"

# '#' が中身。輪郭は自動でつける。
SHAPE = [
    "................",
    "................",
    "......####......",
    "......####......",
    "......####......",
    "......####......",
    "......####......",
    "......####......",
    "..############..",
    "...##########...",
    "....########....",
    ".....######.....",
    "......####......",
    ".......##.......",
    "................",
    "................",
]


def build():
    fill = {(x, y) for y, r in enumerate(SHAPE) for x, c in enumerate(r) if c == "#"}
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    px = img.load()
    for x, y in fill:
        # 左か上が外なら光、右か下が外なら影（カーソルと同じ、光は左上から）
        if (x - 1, y) not in fill or (x, y - 1) not in fill:
            px[x, y] = HI
        elif (x + 1, y) not in fill or (x, y + 1) not in fill:
            px[x, y] = SHADE
        else:
            px[x, y] = BASE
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
    img = build()
    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    img.save(OUT_PATH)

    big, pad = N * SCALE * 4, 16
    sheet = Image.new("RGBA", (big * 2 + pad * 3, big + pad * 2), (0, 0, 0, 255))
    for i, bg in enumerate([(52, 52, 58, 255), (205, 200, 185, 255)]):
        x = pad + i * (big + pad)
        sheet.paste(Image.new("RGBA", (big + pad, big + pad * 2), bg), (x - pad // 2, 0))
        sheet.alpha_composite(img.resize((big, big), Image.NEAREST), (x, pad))
    sheet.save(os.path.join(here, "_preview_tutorial_arrow.png"))
    print("ok", OUT_PATH, img.size)


if __name__ == "__main__":
    main()
