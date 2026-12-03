"""タレット（pf_Turret）のドット絵の案。上から見た砲台で、砲身は上向き（ゲームでは全体が回る）。

使い方：python3 IconGen/turret.py [出力フォルダ]
       python3 IconGen/turret.py --game   … 採用した C 案を Assets/Prefab/Field に書き出す
  案ごとに 20x20 の PNG と、8 倍に拡大した見比べ用の _turret_preview.png を出す。
  1 ドット = 1/32 ユニット（ブロックと同じ細かさ）。
"""
import math
import os
import sys
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from skill_icons import Canvas, OUT, HI  # noqa: E402

S = 20
CX, CY = 10.0, 12.0           # 台の中心（ゲームの回転の中心）

STEEL = {"hi": (200, 208, 224, 255), "base": (140, 148, 170, 255), "shade": (98, 104, 130, 255), "deep": (66, 70, 94, 255)}
GUN = {"hi": (120, 126, 150, 255), "base": (72, 76, 98, 255), "deep": (44, 46, 64, 255)}
ORANGE = {"hi": (255, 214, 120, 255), "base": (255, 158, 46, 255), "deep": (200, 100, 30, 255)}
WOOD = {"hi": (196, 140, 86, 255), "base": (150, 100, 56, 255), "deep": (104, 66, 36, 255)}
PIPE = {"hi": (170, 176, 190, 255), "base": (120, 126, 140, 255), "deep": (80, 84, 98, 255)}
DOME = {"hi": (255, 226, 150, 255), "base": (255, 170, 60, 255), "shade": (226, 124, 40, 255), "deep": (170, 84, 30, 255)}
LENS = (40, 40, 56, 255)
LENS_HI = (140, 230, 255, 255)


def disc(cv, cx, cy, r, shade):
    """円。shade(dx, dy, d) が色を返す。"""
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d <= r:
                cv.put(x, y, shade(dx, dy, d))


def barrel(cv, x0, w, y0, y1, pal, tip=None):
    """上向きの砲身。左が明るく右が暗い。tip は先端 2 ドットの色。"""
    for y in range(y0, y1 + 1):
        for x in range(x0, x0 + w):
            p = tip if tip and y <= y0 + 1 else pal
            c = p["hi"] if x == x0 else p["deep"] if x == x0 + w - 1 else p["base"]
            cv.put(x, y, c)


def ring_shade(pal, r):
    def f(dx, dy, d):
        light = (-dx - dy) / max(d, 0.01)
        if d > r - 1.2:
            return pal["hi"] if light > 0.4 else pal["deep"] if light < -0.4 else pal["base"]
        return pal["base"] if light > -0.2 else pal["shade"]
    return f


def hub(cv, r, pal):
    def f(dx, dy, d):
        light = (-dx - dy) / max(d, 0.01)
        return pal["hi"] if light > 0.5 and d > r - 1.4 else pal["deep"] if light < -0.4 and d > r - 1.4 else pal["base"]
    disc(cv, CX, CY, r, f)


def design_a(cv):
    """A 鉄の砲台：鋼の丸い台にボルト 4 本。黒い砲身の先と、真ん中の軸がオレンジ。"""
    disc(cv, CX, CY, 6.8, ring_shade(STEEL, 6.8))
    for a in (45, 135, 225, 315):          # ボルト
        t = math.radians(a)
        x, y = CX + 5.0 * math.cos(t), CY + 5.0 * math.sin(t)
        cv.put(int(x), int(y), STEEL["deep"])
    barrel(cv, 8, 4, 1, 10, GUN, tip=ORANGE)
    hub(cv, 3.3, ORANGE)
    cv.put(9, 11, ORANGE["hi"])


def design_b(cv):
    """B 手づくり砲台：板を打ちつけた木の台に、水道管の砲身。ゾンビの町の手作り感。"""
    for y in range(6, 19):
        for x in range(4, 16):
            k = (y - 6) % 4
            c = WOOD["hi"] if k == 0 else WOOD["deep"] if k == 3 else WOOD["base"]
            if x == 15:
                c = WOOD["deep"]
            elif x == 4 and k != 3:
                c = WOOD["hi"]
            cv.put(x, y, c)
    for x, y in ((5, 7), (14, 7), (5, 17), (14, 17)):   # 釘
        cv.put(x, y, PIPE["hi"])
    barrel(cv, 8, 4, 1, 11, PIPE)
    for x in range(8, 12):                 # 管のつなぎ目と口
        cv.put(x, 5, PIPE["deep"])
        cv.put(x, 1, PIPE["hi"] if x == 8 else PIPE["base"])
        cv.put(x, 2, PIPE["deep"])
    hub(cv, 3.0, PIPE)


def c_barrel(cv):
    """C の砲身（台の下に描く）。"""
    barrel(cv, 8, 4, 1, 8, GUN, tip=ORANGE)


def c_body(cv):
    """C の台：オレンジのドームに、青く光るレンズの目。"""
    def dome(dx, dy, d):
        light = (-dx - dy) / 6.8
        if light > 0.6:
            return DOME["hi"]
        if light < -0.6:
            return DOME["deep"]
        return DOME["shade"] if light < -0.15 else DOME["base"]
    disc(cv, CX, CY, 6.8, dome)
    # レンズの目は砲身の側（前）へ寄せ、光る瞳をさらに前に置く。台ごと回るので、目が狙う向きを見る
    disc(cv, CX, CY - 2.5, 2.6, lambda dx, dy, d: LENS)
    for x, y in ((9, 8), (10, 8)):
        cv.put(x, y, LENS_HI)
    for x, y in ((9, 9), (10, 9)):
        cv.put(x, y, (80, 160, 220, 255))
    cv.put(6, 8, HI)


def design_c(cv):
    """C まるい見張り番：オレンジのドームに、青く光るレンズの目。短い砲身。"""
    c_barrel(cv)
    c_body(cv)


DESIGNS = {"A": design_a, "B": design_b, "C": design_c}


def render(fn):
    cv = Canvas()
    fn(cv)
    cv.outline()
    return cv.img.crop((0, 0, S, S))


# ゲームに入れる絵（pf_Turret の Body と Barrel）。どちらも 20x20 で、台の中心が同じ位置にくる
GAME_PARTS = {"sp_TurretBody.png": c_body, "sp_TurretBarrel.png": c_barrel}
GAME_DIR = "Assets/Prefab/Field"


def main():
    if len(sys.argv) > 1 and sys.argv[1] == "--game":
        root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
        for name, fn in GAME_PARTS.items():
            render(fn).save(os.path.join(root, GAME_DIR, name))
        return
    here = os.path.dirname(os.path.abspath(__file__))
    out_dir = sys.argv[1] if len(sys.argv) > 1 else here
    tiles = []
    for name, fn in DESIGNS.items():
        img = render(fn)
        img.save(os.path.join(out_dir, f"turret_{name}.png"))
        tiles.append(img)
    scale, pad = 12, 12
    sheet = Image.new("RGBA", (len(tiles) * (S * scale + pad) + pad, S * scale + pad * 2), (40, 44, 60, 255))
    for i, img in enumerate(tiles):
        sheet.alpha_composite(img.resize((S * scale, S * scale), Image.NEAREST), (pad + i * (S * scale + pad), pad))
    sheet.save(os.path.join(out_dir, "_turret_preview.png"))


if __name__ == "__main__":
    main()
