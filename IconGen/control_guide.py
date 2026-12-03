"""インゲームの操作説明（pf_ui_controlGuide）の絵。
  ui_guide_key.png   … キーの枠（16x16。9 スライスの境界は 5 ドット。中に文字を重ねる）
  ui_guide_mouse.png … マウス（16x16。左ボタンを光らせない、ふつうのマウス。カーソルを動かす説明に使う）
使い方: python3 IconGen/control_guide.py
"""
from PIL import Image

OUT = "Assets/Texture/UI/Guide/"
LINE = (34, 32, 52, 255)
TOP = (236, 240, 250, 255)
FACE = (200, 206, 224, 255)
SIDE = (130, 138, 168, 255)
HI = (255, 255, 255, 255)


def key():
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    px = img.load()
    for y in range(16):
        for x in range(16):
            corner = (x in (0, 15)) and (y in (0, 15))
            if corner:
                continue
            if x in (0, 15) or y in (0, 15):
                px[x, y] = LINE
            elif y >= 12:
                px[x, y] = SIDE          # 手前の側面（キーの厚み）
            elif x == 1 or y == 1:
                px[x, y] = HI
            else:
                px[x, y] = FACE
    for x in range(2, 14):
        px[x, 12] = LINE if False else SIDE
    return img


def mouse():
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    px = img.load()
    import math
    for y in range(16):
        for x in range(16):
            # 縦長の角丸（中心 7.5、幅 11、高さ 15）
            dx = abs(x + 0.5 - 8) / 5.5
            dy = (y + 0.5 - 8) / 7.5
            if dx ** 2.6 + abs(dy) ** 2.6 <= 1.0:
                px[x, y] = FACE if x >= 8 else TOP
    # 輪郭
    src = [(x, y) for y in range(16) for x in range(16) if px[x, y][3] > 0]
    edge = [(x, y) for x, y in src if any(not (0 <= x + a < 16 and 0 <= y + b < 16) or px[x + a, y + b][3] == 0
                                          for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for x, y in edge:
        px[x, y] = LINE
    # ボタンの境目とホイール
    for x in range(3, 13):
        px[x, 7] = LINE
    for y in range(1, 7):
        px[8, y] = LINE
    for y in (3, 4):
        px[8, y] = SIDE
    for y in range(8, 14):
        for x in range(3, 13):
            if px[x, y] in (TOP, FACE) and (x >= 10 or y >= 12):
                px[x, y] = SIDE
    return img


key().save(OUT + "ui_guide_key.png")
mouse().save(OUT + "ui_guide_mouse.png")
z = 12
sheet = Image.new("RGBA", (16 * z * 2 + 48, 16 * z + 32), (40, 44, 60, 255))
sheet.alpha_composite(key().resize((16 * z, 16 * z), Image.NEAREST), (16, 16))
sheet.alpha_composite(mouse().resize((16 * z, 16 * z), Image.NEAREST), (32 + 16 * z, 16))
sheet.save("IconGen/_preview_guide.png")
