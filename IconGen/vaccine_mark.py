"""タイトルの obj_vaccineMark 用の 32x32 スプライト。
ワクチンタブのフラスコ（ui_vaccine_flask 24x32 と ui_vaccine_liquid 24x20）を、
pf_ui_vaccineFlask と同じ色・同じ位置で重ね、液を満タンにして左右に 4 ドットずつ余白を足す。
使い方: python3 IconGen/vaccine_mark.py [プレビューの出力先]
"""
import sys
from PIL import Image

SRC = "Assets/Texture/UI/Vaccine/"
OUT = SRC + "ui_vaccine_mark.png"

# pf_ui_vaccineFlask の色（Image.color）
LIQUID = (0.35, 0.95, 0.55, 0.9)
FRAME = (0.85, 0.95, 0.9, 1.0)
LIQUID_Y = 1  # 液はフラスコの下から 1 ドット上（anchoredPosition.y 8 ÷ 8）


def tint(img, c):
    img = img.convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            px[x, y] = (round(r * c[0]), round(g * c[1]), round(b * c[2]), round(a * c[3]))
    return img


flask = tint(Image.open(SRC + "ui_vaccine_flask.png"), FRAME)
liquid = tint(Image.open(SRC + "ui_vaccine_liquid.png"), LIQUID)

body = Image.new("RGBA", flask.size, (0, 0, 0, 0))
body.alpha_composite(liquid, (0, flask.height - LIQUID_Y - liquid.height))
body.alpha_composite(flask)

mark = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
mark.alpha_composite(body, ((32 - body.width) // 2, (32 - body.height) // 2))
mark.save(OUT)
print("saved", OUT)
if len(sys.argv) > 1:
    mark.resize((256, 256), Image.NEAREST).save(sys.argv[1])
