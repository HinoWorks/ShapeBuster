"""復讐のツリー（バッドの道）のアイコンと、にくしみの資源のアイコン（32x32 のドット絵）を作る。

使い方：python3 IconGen/revenge_icons.py [id ...]
  出力は Assets/Resources/Revenge/。実行時に名前で読み込む（EndingArt）。
    icon_revenge_<id>.png … 復讐のツリーのスキル（id は Revenge シートの id）
    icon_hate.png         … にくしみ（段 14 の敵が落とす資源。ツリーの上の数にも出す）
  id を省くと全部作る。確認用に 8 倍に拡大した一覧 IconGen/_preview_revenge.png も出す。

描き方は skill_icons.py と同じ（輪郭は最後にまとめて付ける、光は左上から）。
ただし普通のツリーと見分けが付くように、色を変えて少し怖くする：
  - 輪郭は黒ではなく、黒に近い赤。
  - 色は血の赤・骨の白・くすんだ紫・病んだ緑。明るい色は、目と光る点だけ。
  - 「＋」の緑のバッジは付けない。代わりに、したたる血のしずく。
"""
import math
import os
import sys
from PIL import Image

import skill_icons as sk
from skill_icons import Canvas, W, H

# 輪郭（skill_icons の outline は sk.OUT を使うので、ここで差し替える）
OUT = (26, 6, 14, 255)
sk.OUT = OUT

BLOOD = {"base": (178, 26, 38, 255), "hi": (236, 84, 80, 255), "shade": (132, 16, 32, 255), "deep": (88, 8, 24, 255)}
BONE = {"base": (226, 216, 198, 255), "hi": (250, 244, 230, 255), "shade": (176, 160, 142, 255), "deep": (124, 108, 96, 255)}
GLOOM = {"base": (98, 52, 104, 255), "hi": (150, 96, 156, 255), "shade": (70, 34, 80, 255), "deep": (46, 20, 56, 255)}
SICK = {"base": (140, 190, 70, 255), "hi": (206, 236, 120, 255), "shade": (90, 140, 50, 255), "deep": (54, 92, 36, 255)}
STEEL = {"base": (180, 176, 188, 255), "hi": (236, 232, 240, 255), "shade": (120, 114, 130, 255), "deep": (80, 74, 90, 255)}
EMBER = (255, 206, 96, 255)
PALE = {"base": (214, 236, 228, 255), "hi": (250, 255, 250, 255), "shade": (150, 186, 176, 255), "deep": (98, 132, 126, 255)}
GLASS = (200, 196, 214, 255)
CRACK = OUT


# ---- 部品 ----
def shade_of(pal, dx, dy, r):
    """左上から光の当たった色。dx,dy は中心からのずれ、r は大きさ。"""
    light = (-dx - dy) / max(r, 0.01)
    return pal["deep"] if light < -0.75 else pal["shade"] if light < -0.15 else pal["base"]


def fill(cv, inside, color, outline=True):
    """inside(x, y) が真のドットを color(x, y) で塗る。"""
    for y in range(H):
        for x in range(W):
            if inside(x + 0.5, y + 0.5):
                cv.put(x, y, color(x + 0.5, y + 0.5), outline)


def heart(cv, cx, cy, s, pal=BLOOD, crack=True):
    """ひびの入った心臓（ハート）。s は大きさ（幅の半分くらい）。"""
    def inside(x, y):
        u, v = (x - cx) / s, -(y - cy) / s
        # ハートの式 (u^2 + v^2 - 1)^3 - u^2 v^3 <= 0
        return (u * u + v * v - 1) ** 3 - u * u * v ** 3 <= 0
    fill(cv, inside, lambda x, y: shade_of(pal, x - cx, y - cy, s))
    # 左上の光
    for ox, oy in ((-0.55, -0.45), (-0.45, -0.55), (-0.6, -0.3)):
        cv.put(int(cx + ox * s), int(cy + oy * s), pal["hi"])
    if crack:
        pts = [(0.05, -0.55), (-0.12, -0.3), (0.12, -0.08), (-0.1, 0.15), (0.08, 0.38), (-0.02, 0.6)]
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            steps = 6
            for i in range(steps + 1):
                t = i / steps
                cv.put(int(cx + (ax + (bx - ax) * t) * s), int(cy + (ay + (by - ay) * t) * s), CRACK)


def drip(cv, x, y, n=3, pal=BLOOD):
    """したたる血。x,y から下へ n ドット、先がふくらむ。"""
    for i in range(n):
        cv.put(x, y + i, pal["base"])
    cv.put(x, y + n, pal["base"])
    cv.put(x + 1, y + n, pal["shade"])
    cv.put(x, y + n + 1, pal["shade"])
    cv.put(x + 1, y + n + 1, pal["deep"])
    cv.put(x, y + n - 1, pal["hi"]) if n > 1 else None


def orb(cv, cx, cy, r, pal):
    sk.ball(cv, cx, cy, r, pal, highlight=False)
    cv.put(int(cx - r * 0.45), int(cy - r * 0.5), pal["hi"])
    if r >= 4:
        cv.put(int(cx - r * 0.45) + 1, int(cy - r * 0.5), pal["hi"])


def angry_brow(cv, cx, cy, r):
    """玉の上につり上がった眉と、細い目。"""
    for i in range(3):
        cv.put(int(cx - r * 0.55) + i, int(cy - r * 0.35) + i // 2 - 1, OUT)
        cv.put(int(cx + r * 0.55) - i, int(cy - r * 0.35) + i // 2 - 1, OUT)
    cv.put(int(cx - r * 0.35), int(cy + r * 0.05), EMBER)
    cv.put(int(cx + r * 0.3), int(cy + r * 0.05), EMBER)


def syringe(cv, liquid, glow=None):
    """右上から左下へ斜めの注射器。liquid は中身のパレット。"""
    # 筒（太さ 5 の斜めの帯）を軸に沿って塗る
    ax, ay, bx, by = 22.0, 9.0, 9.0, 22.0
    length = math.hypot(bx - ax, by - ay)
    ux, uy = (bx - ax) / length, (by - ay) / length
    nx, ny = -uy, ux

    def coord(x, y):
        dx, dy = x - ax, y - ay
        return dx * ux + dy * uy, dx * nx + dy * ny

    def body(x, y):
        t, n = coord(x, y)
        return 0 <= t <= length and abs(n) <= 3.2

    def color(x, y):
        t, n = coord(x, y)
        if abs(n) > 2.2:
            return GLASS
        if t > length * 0.25:
            return liquid["base"] if n < 0.6 else liquid["shade"]
        return GLASS
    fill(cv, body, color)
    # 目盛り
    for k in (0.45, 0.65, 0.85):
        t = length * k
        px, py = ax + ux * t + nx * 2.6, ay + uy * t + ny * 2.6
        cv.put(int(px), int(py), liquid["deep"])
    # 押し子と持ち手（右上）
    for i in range(-4, 5):
        cv.put(int(ax + nx * i * 0.9 + 0.5), int(ay + ny * i * 0.9 + 0.5), STEEL["shade"])
    for i in range(1, 5):
        cv.put(int(ax - ux * i + 0.5), int(ay - uy * i + 0.5), STEEL["base"])
    for i in range(-2, 3):
        cv.put(int(ax - ux * 5 + nx * i + 0.5), int(ay - uy * 5 + ny * i + 0.5), STEEL["base"])
    # 針（左下）
    for i in range(1, 6):
        cv.put(int(bx + ux * i + 0.5), int(by + uy * i + 0.5), STEEL["hi"], outline=False)
    if glow:
        sk.sparkle(cv, 6, 8, glow, small=True)


def vial(cv, liquid, x0=10, y0=6, w=12, h=20):
    """ふたのついた丸底の小びん。"""
    cx = x0 + w / 2
    neck = 4

    def inside(x, y):
        if y < y0 or y > y0 + h:
            return False
        if y < y0 + neck + 2:
            return abs(x - cx) <= 2.6
        r = w / 2
        by = y0 + h - r
        if y > by:
            return (x - cx) ** 2 + (y - by) ** 2 <= r * r
        return abs(x - cx) <= r

    def color(x, y):
        if y < y0 + neck + 2:
            return GLASS
        level = y0 + h * 0.42
        if y < level:
            return GLASS
        return shade_of(liquid, x - cx, y - (y0 + h * 0.7), w / 2)
    fill(cv, inside, color)
    # ふた
    for x in range(int(cx) - 3, int(cx) + 3):
        cv.put(x, y0 - 1, STEEL["base"])
        cv.put(x, y0 - 2, STEEL["shade"])
    cv.put(int(cx) - 4, int(y0 + h * 0.55), BONE["hi"])
    cv.put(int(cx) - 4, int(y0 + h * 0.55) + 1, BONE["hi"])


# ---- 資源：にくしみ ----
def icon_hate(cv):
    """にくしみ：ひびの入った赤黒い心臓から、血がしたたる。"""
    # ハートは上の山が下の先より広がるので、中心を下げて、上下の余白をそろえる（3〜28 行目）。
    heart(cv, 16, 18, 11)
    drip(cv, 20, 26, 1)


# ---- 復讐のツリー ----
def icon_1(cv):
    """復讐のワクチン：赤い薬の注射器。針の先から一滴。"""
    syringe(cv, BLOOD)
    drip(cv, 5, 27, 1)


def icon_2(cv):
    """復讐の形：とげの生えた赤い玉。"""
    cx, cy = 16, 16
    sk.jag_burst(cv, cx, cy, 13.5, 9.0, 8, pal={"base": BLOOD["shade"], "deep": BLOOD["deep"]}, bang=False)
    orb(cv, cx, cy, 8.5, BLOOD)


def icon_3(cv):
    """敵意：つり目の赤い玉が 2 つ。"""
    for cx, cy, r in ((11, 18, 7.5), (22, 12, 6.5)):
        orb(cv, cx, cy, r, BLOOD)
        angry_brow(cv, cx, cy, r)


def icon_4(cv):
    """恨み：心臓に、とげのある黒いつるが巻きつく。"""
    heart(cv, 16, 15, 10.5, crack=False)
    # つる（左上から右下へ 2 回巻く。輪郭なしで、心臓の上にも重ねる）
    for i in range(0, 64):
        t = i / 63
        x = 3 + 26 * t
        y = 15 + 7 * math.sin(t * math.pi * 2.2 + 0.6)
        cv.put(int(x), int(y), GLOOM["deep"], outline=False)
        cv.put(int(x), int(y) + 1, GLOOM["shade"], outline=False)
    for x, y in ((6, 11), (11, 21), (17, 11), (22, 20), (27, 12)):
        cv.put(x, y, BONE["base"], outline=False)
        cv.put(x, y - 1 if y < 15 else y + 1, BONE["shade"], outline=False)
    drip(cv, 13, 24, 2)


def icon_5(cv):
    """怒り：怒りの印。4 つの弧が、まん中へ向かってふくらむ。"""
    cx, cy, R = 16.0, 16.0, 13.0
    rad = R * math.sqrt(2) - 8.0
    for qx, qy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        ox, oy = cx + qx * R, cy + qy * R

        def inside(x, y, ox=ox, oy=oy, qx=qx, qy=qy):
            if not (2.5 <= (x - cx) * qx <= R - 1 and 2.5 <= (y - cy) * qy <= R - 1):
                return False
            return abs(math.hypot(x - ox, y - oy) - rad) <= 1.6

        fill(cv, inside, lambda x, y, ox=ox, oy=oy: BLOOD["shade"] if math.hypot(x - ox, y - oy) > rad + 0.4 else BLOOD["base"])
    for x, y in ((11, 11), (20, 11), (11, 20)):
        cv.put(x, y, BLOOD["hi"])


def icon_6(cv):
    """報い：血走った目を、照準が捉える。"""
    cx, cy = 16, 16
    fill(cv, lambda x, y: ((x - cx) / 9.5) ** 2 + ((y - cy) / 5.5) ** 2 <= 1,
         lambda x, y: BONE["base"] if y < cy + 1.5 else BONE["shade"])
    for x, y in ((8, 16), (9, 15), (23, 17), (24, 16), (22, 14)):
        cv.put(x, y, BLOOD["hi"])
    fill(cv, lambda x, y: math.hypot(x - cx, y - cy) <= 3.8,
         lambda x, y: OUT if math.hypot(x - cx, y - cy) <= 1.6 else BLOOD["base"])
    cv.put(15, 14, BLOOD["hi"])
    # 照準（輪郭なし）
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if abs(d - 12.5) <= 0.55 and not cv.filled(x, y):
                cv.put(x, y, BLOOD["base"], outline=False)
    for i in range(10, 15):
        for ox, oy in ((i, 0), (-i, 0), (0, i), (0, -i)):
            cv.put(cx + ox, cy + oy, BLOOD["hi"], outline=False)


def icon_7(cv):
    """牙：骨の色の牙が 1 本。後ろに速さの線。"""
    sk.speed_lines(cv, ((1, 10, 6), (2, 15, 5), (1, 20, 6)), color=BLOOD["shade"])
    cx, top, bottom = 18.0, 4.0, 28.0

    def inside(x, y):
        if y < top or y > bottom:
            return False
        t = (y - top) / (bottom - top)
        half = 6.5 * (1 - t) ** 0.8
        bend = 3.0 * t * t
        return abs(x - (cx + bend)) <= half + 0.3

    def color(x, y):
        t = (y - top) / (bottom - top)
        dx = x - (cx + 3.0 * t * t)
        return BONE["hi"] if dx < -2 and t < 0.6 else BONE["shade"] if dx > 1.5 else BONE["base"]
    fill(cv, inside, color)
    # 根もとの血
    for x in range(12, 25):
        cv.put(x, 4, BLOOD["shade"])
        cv.put(x, 5, BLOOD["base"] if 13 < x < 23 else BLOOD["shade"])
    drip(cv, 21, 26, 1)


def icon_8(cv):
    """呪い：割れた王冠に、紫のもやが巻きつく。"""
    pal = {"base": STEEL["base"], "hi": STEEL["hi"], "shade": STEEL["shade"]}
    sk.crown(cv, 8, 12, w=17, h=12, pal=pal, crack=True)
    # 宝石を血の色に
    for x in range(8, 25):
        for y in range(18, 24):
            if cv.px[x, y] == sk.GEM:
                cv.put(x, y, BLOOD["base"])
    sk.arc(cv, 16, 18, 12.5, 200, 340, GLOOM["base"], width=1.6)
    sk.arc(cv, 16, 17, 10.5, 20, 160, GLOOM["hi"], width=1.0)
    for x, y in ((3, 22), (4, 25), (28, 22), (27, 25)):
        cv.put(x, y, GLOOM["hi"], outline=False)


def icon_9(cv):
    """仕返し：血のついた短剣。"""
    ax, ay, bx, by = 26.0, 5.0, 11.0, 20.0   # 刃の先から根もと
    length = math.hypot(bx - ax, by - ay)
    ux, uy = (bx - ax) / length, (by - ay) / length
    nx, ny = -uy, ux

    def coord(x, y):
        dx, dy = x - ax, y - ay
        return dx * ux + dy * uy, dx * nx + dy * ny

    def blade(x, y):
        t, n = coord(x, y)
        return 0 <= t <= length and abs(n) <= 0.6 + 2.4 * min(1, t / 5)

    def color(x, y):
        t, n = coord(x, y)
        if t < length * 0.45:
            return BLOOD["base"] if n < 0.5 else BLOOD["shade"]
        return STEEL["hi"] if n < -0.6 else STEEL["base"] if n < 0.8 else STEEL["shade"]
    fill(cv, blade, color)
    # つば
    for i in range(-5, 6):
        cv.put(int(bx + nx * i + 0.5), int(by + ny * i + 0.5), GLOOM["base"])
        cv.put(int(bx + ux + nx * i + 0.5), int(by + uy + ny * i + 0.5), GLOOM["shade"])
    # 柄
    for i in range(2, 8):
        for w in (-1, 0, 1):
            c = BONE["shade"] if w == 1 else BONE["base"]
            cv.put(int(bx + ux * i + nx * w * 0.8 + 0.5), int(by + uy * i + ny * w * 0.8 + 0.5), c)
    drip(cv, 21, 15, 3)


def icon_10(cv):
    """執念：こちらを見つめる赤い玉が 3 つ。"""
    for cx, cy, r in ((9, 21, 6.0), (23, 21, 6.0), (16, 10, 6.5)):
        orb(cv, cx, cy, r, BLOOD)
        cv.put(int(cx) - 2, int(cy), EMBER)
        cv.put(int(cx) + 1, int(cy), EMBER)
        cv.put(int(cx) - 2, int(cy) - 1, OUT)
        cv.put(int(cx) + 1, int(cy) - 1, OUT)


def icon_11(cv):
    """憎しみ：黒い芯の、赤いギザギザ。中に燃える目。"""
    cx, cy = 16, 16
    sk.jag_burst(cv, cx, cy, 15.0, 8.5, 10, pal={"base": BLOOD["base"], "deep": BLOOD["deep"]}, bang=False)
    fill(cv, lambda x, y: math.hypot(x - cx, y - cy) <= 6.5, lambda x, y: GLOOM["deep"])
    fill(cv, lambda x, y: ((x - cx) / 4.5) ** 2 + ((y - cy) / 2.0) ** 2 <= 1, lambda x, y: EMBER)
    cv.put(cx, cy, OUT)
    cv.put(cx - 1, cy, OUT)


def icon_12(cv):
    """ゾンビ化を解くワクチン：白く光る薬の注射器。"""
    syringe(cv, PALE, glow={"hi": PALE["hi"], "shade": PALE["shade"]})
    sk.sparkle(cv, 26, 25, {"hi": PALE["hi"], "shade": PALE["shade"]})


def icon_13(cv):
    """妬み：暗がりからのぞく、病んだ緑の目。"""
    cx, cy = 16, 17
    fill(cv, lambda x, y: ((x - cx) / 14.0) ** 2 + ((y - cy) / 10.5) ** 2 <= 1,
         lambda x, y: GLOOM["deep"] if y > cy - 2 else GLOOM["shade"])
    fill(cv, lambda x, y: ((x - cx) / 10.0) ** 2 + ((y - cy) / 4.0) ** 2 <= 1 and y > cy - 3.2,
         lambda x, y: SICK["hi"] if y < cy else SICK["base"])
    fill(cv, lambda x, y: ((x - cx) / 1.2) ** 2 + ((y - cy) / 3.6) ** 2 <= 1, lambda x, y: OUT)
    # 下まぶたの線と、上から垂れる影
    for x in range(8, 25):
        if cv.px[x, cy + 4][3] > 0:
            cv.put(x, cy + 4, GLOOM["base"])
    for x in (10, 13, 19, 22):
        cv.put(x, 11, GLOOM["base"])


def icon_14(cv):
    """怨念：紫と赤の人魂。尾を引いてゆらめく。"""
    cx, cy, r = 15.0, 18.0, 8.0

    def inside(x, y):
        if math.hypot(x - cx, y - cy) <= r:
            return True
        # 右上へ伸びる尾
        t = (cy - y) / 15.0
        if 0 < t <= 1:
            mid = cx + 2 + 7 * t + 2.0 * math.sin(t * 6)
            return abs(x - mid) <= r * (1 - t) * 0.9
        return False

    def color(x, y):
        d = math.hypot(x - (cx - 1), y - (cy + 1))
        if d < 3.2:
            return BLOOD["hi"]
        if d < 6:
            return BLOOD["base"]
        return GLOOM["hi"] if x < cx else GLOOM["base"]
    fill(cv, inside, color)
    for x, y in ((5, 9), (4, 13), (26, 26), (28, 22)):
        cv.put(x, y, GLOOM["hi"], outline=False)


ICONS = {i: globals()[f"icon_{i}"] for i in range(1, 15)}


def render(fn):
    cv = Canvas()
    fn(cv)
    cv.outline()
    return cv.img


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)
    out_dir = os.path.join(root, "Assets/Resources/Revenge")
    os.makedirs(out_dir, exist_ok=True)
    targets = [int(a) for a in sys.argv[1:]] or sorted(ICONS)

    tiles = [render(icon_hate)]
    tiles[0].save(os.path.join(out_dir, "icon_hate.png"))
    for i in targets:
        img = render(ICONS[i])
        img.save(os.path.join(out_dir, f"icon_revenge_{i}.png"))
        tiles.append(img)

    # 8 倍に拡大した一覧（背景は復讐のツリーの暗い赤）
    scale, pad = 8, 8
    cols = 8
    rows = (len(tiles) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * (W * scale + pad) + pad, rows * (H * scale + pad) + pad), (40, 14, 18, 255))
    for i, img in enumerate(tiles):
        big = img.resize((W * scale, H * scale), Image.NEAREST)
        sheet.alpha_composite(big, (pad + (i % cols) * (W * scale + pad), pad + (i // cols) * (H * scale + pad)))
    sheet.save(os.path.join(here, "_preview_revenge.png"))


if __name__ == "__main__":
    main()
