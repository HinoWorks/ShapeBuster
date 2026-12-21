"""フィールドの左右の帯に出す景色（ドット絵）を作る。

使い方：python3 IconGen/field_scenery.py
  2 つの見せ方の絵を、Assets/Texture/Field/Scenery に書き出す（SO_FieldScenery の style で切り替える）。
  - 横から見た町並み（Street）：scenery_<場所>_<left|right>_<before|after>.png（64x56）。帯の下側に 1 枚。
  - 上から見下ろした町（TopDown）：scenery_<場所>_top_<left|right>_<before|after>.png（64x96）。帯の上から下まで縦にくり返す。
  確認用に、8 倍に拡大して左右と前後を並べた IconGen/_preview_scenery.png（横から）と
  IconGen/_preview_scenery_top.png（上から。縦に 2 回くり返して、つなぎ目を確かめられる）も出す。

決まりごと
  - 1 ワールド単位 = 12 ドット（SO_FieldScenery の pixelsPerUnit）。ブロックの絵のドットの大きさに近い。
  - 絵の下の端は画面の下の端にそろう。空は透明にして、帯のマス目と灰の粒が透けて見えるようにする。
  - 左の帯の絵は右の端が、右の帯の絵は左の端が、フィールドに近い側。
  - 夜の町の色で、暗く、色数を少なくする（ゲームの中身より目立たせない）。
  - 上から見た町の地面の色は、書き出すときに場所ごとの色へ置き換える（GROUND_TINT）。
  - before はワクチンを撒く前（窓はほとんど暗い、枯れ木、くすんだ庭）。
    after は撒いたあと（窓に明かり、葉の茂った木と花、洗濯物）。
  - ゾンビは描かない（小さくて何かわかりにくい。いなくても寂しさは伝わる）。
"""
import math
import os
import random
import zlib
from PIL import Image


def rnd(*key):
    """key で決まる乱数。同じ key なら毎回同じ並びになる。
    撒く前と撒いたあとで同じ key を使うので、家や木の置き場所は前後で変わらない。"""
    return random.Random(zlib.crc32(repr(key).encode()))

W, H = 64, 56
GROUND = H - 3          # 地面の上の端の y

CLEAR = (0, 0, 0, 0)
OUT = (22, 22, 32, 255)
# 家
WALL = {"a": {"base": (62, 66, 88, 255), "shade": (50, 52, 72, 255)},
        "b": {"base": (70, 64, 78, 255), "shade": (56, 50, 64, 255)},
        "c": {"base": (58, 70, 74, 255), "shade": (46, 56, 60, 255)}}
ROOF = {"red": {"base": (92, 56, 62, 255), "hi": (112, 70, 74, 255)},
        "blue": {"base": (56, 72, 104, 255), "hi": (70, 88, 124, 255)},
        "brown": {"base": (88, 70, 54, 255), "hi": (106, 86, 66, 255)}}
WIN_DARK = (30, 32, 46, 255)
WIN_DIM = (118, 96, 66, 255)
WIN_LIT = (236, 196, 112, 255)
WIN_LIT_HI = (255, 230, 160, 255)
PLANK = (96, 74, 56, 255)
DOOR = (44, 40, 52, 255)
# 地面・塀・電柱
ASPHALT = (40, 40, 50, 255)
ASPHALT_LINE = (58, 58, 68, 255)
CURB = (66, 66, 76, 255)
FENCE = (76, 72, 80, 255)
FENCE_SHADE = (60, 56, 64, 255)
POLE = (74, 70, 78, 255)
WIRE = (52, 52, 62, 255)
# 木と花
BARK = (64, 54, 52, 255)
LEAF = (64, 104, 78, 255)
LEAF_HI = (90, 134, 96, 255)
FLOWER = (224, 150, 172, 255)
FLOWER_Y = (236, 214, 128, 255)
POT = (120, 78, 60, 255)
MOON = (214, 214, 196, 255)
MOON_SHADE = (176, 176, 166, 255)
# 洗濯物
CLOTH = [(206, 196, 214, 255), (150, 186, 212, 255), (226, 186, 150, 255)]


class Canvas:
    def __init__(self, w=W, h=H):
        self.w, self.h = w, h
        # 上から見た町の絵（高さ TH）は縦にくり返して敷くので、下にはみ出した分は上に回す（逆も）。
        self.wrap = h == TH
        self.img = Image.new("RGBA", (w, h), CLEAR)
        self.px = self.img.load()

    def put(self, x, y, c):
        if self.wrap:
            y %= self.h
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = c

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def get(self, x, y):
        if self.wrap:
            y %= self.h
        return self.px[x, y] if 0 <= x < self.w and 0 <= y < self.h else CLEAR

    def flip(self):
        self.img = self.img.transpose(Image.FLIP_LEFT_RIGHT)
        self.px = self.img.load()


# ---- 部品 ----
def ground(cv):
    """道路と縁石。"""
    cv.rect(0, GROUND, W - 1, H - 1, ASPHALT)
    cv.rect(0, GROUND, W - 1, GROUND, CURB)
    for x in range(2, W, 8):            # 道路の白線（かすれた点線）
        cv.put(x, H - 1, ASPHALT_LINE)
        cv.put(x + 1, H - 1, ASPHALT_LINE)


def house(cv, x0, w, wall_h, wall, roof, windows, door_at=None, pots=False, roof_h=None):
    """x0 は左の端、w は幅。壁の下は地面の上の端。windows は (x, y, 状態) の並び（壁の左上からの位置）。
    状態は "dark"・"dim"・"lit"・"board"。"""
    base = GROUND - 1
    top = base - wall_h + 1
    # 壁（右の 2 列は影）
    for y in range(top, base + 1):
        for x in range(x0, x0 + w):
            cv.put(x, y, wall["shade"] if x >= x0 + w - 2 else wall["base"])
    # 屋根：壁より 1 ドットずつ張り出した三角
    rh = roof_h or (w + 2) // 2 - 1
    for i in range(rh):
        y = top - 1 - i
        l = x0 - 1 + i
        r = x0 + w - i
        if l > r:
            break
        for x in range(l, r + 1):
            cv.put(x, y, roof["hi"] if x < (l + r) // 2 else roof["base"])
    # 軒の影
    for x in range(x0, x0 + w):
        cv.put(x, top, wall["shade"])
    # 窓
    for wx, wy, state in windows:
        x, y = x0 + wx, top + wy
        if state == "board":
            cv.rect(x, y, x + 2, y + 2, WIN_DARK)
            for k in range(3):
                cv.put(x + k, y + k, PLANK)          # 斜めの板
            cv.rect(x - 1, y + 1, x + 3, y + 1, PLANK)
            continue
        c = {"dark": WIN_DARK, "dim": WIN_DIM, "lit": WIN_LIT}[state]
        cv.rect(x, y, x + 2, y + 2, c)
        if state == "lit":
            cv.put(x, y, WIN_LIT_HI)
        cv.rect(x + 1, y, x + 1, y + 2, wall["shade"])   # 窓の桟
    # 戸
    if door_at is not None:
        dx = x0 + door_at
        cv.rect(dx, base - 4, dx + 2, base, DOOR)
        cv.put(dx + 2, base - 2, WIN_DIM)
        if pots:
            cv.put(dx - 2, base, POT)
            cv.put(dx - 2, base - 1, LEAF)
            cv.put(dx - 2, base - 2, FLOWER)
            cv.put(dx + 4, base, POT)
            cv.put(dx + 4, base - 1, LEAF_HI)
            cv.put(dx + 4, base - 2, FLOWER_Y)


def fence(cv, x0, x1, broken=False):
    """ブロック塀（低い）。broken なら、ところどころ欠けている。"""
    base = GROUND - 1
    for x in range(x0, x1 + 1):
        if broken and x % 7 == 3:
            continue
        cv.put(x, base, FENCE_SHADE)
        cv.put(x, base - 1, FENCE)
        cv.put(x, base - 2, FENCE if not (broken and x % 5 == 1) else CLEAR)
        if x % 4 == 0:
            cv.put(x, base - 1, FENCE_SHADE)


def pole(cv, x, top, wires_to=()):
    """電柱。wires_to は電線のもう片方の端（x, y）。電線は少したるませる。"""
    cv.rect(x, top, x + 1, GROUND - 1, POLE)
    cv.rect(x - 2, top + 2, x + 3, top + 2, POLE)       # 腕木
    for tx, ty in wires_to:
        x0, y0 = x + 1, top + 2
        n = abs(tx - x0)
        for i in range(1, n):
            t = i / n
            sag = 3.0 * 4 * t * (1 - t)
            cv.put(x0 + (1 if tx > x0 else -1) * i, round(y0 + (ty - y0) * t + sag), WIRE)


def tree(cv, x, leafy, flowers=False):
    """x は幹の左。leafy でなければ枯れ木（枝だけ）。"""
    base = GROUND - 1
    cv.rect(x, base - 9, x + 1, base, BARK)
    if not leafy:
        for i in range(5):                                  # 枝
            cv.put(x - 1 - i, base - 10 - i, BARK)
            cv.put(x + 2 + i, base - 11 - i, BARK)
        for i in range(3):                                  # 細い枝
            cv.put(x, base - 10 - i, BARK)
            cv.put(x + 4, base - 13 - i, BARK)
        cv.put(x - 3, base - 13, BARK)
        return
    cx, cy, r = x + 1, base - 15, 7
    for y in range(cy - r, cy + r + 1):
        for xx in range(cx - r, cx + r + 2):
            dx, dy = xx - cx - 0.5, y - cy
            if dx * dx / 1.1 + dy * dy <= r * r:
                cv.put(xx, y, LEAF_HI if dx + dy < -3 else LEAF)
    if flowers:
        for fx, fy in ((-4, -3), (2, -5), (4, 1), (-2, 3), (0, -1), (5, -2)):
            cv.put(cx + fx, cy + fy, FLOWER)


def moon(cv, x, y):
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            if dx * dx + dy * dy <= 10:
                cv.put(x + dx, y + dy, MOON_SHADE if dx + dy > 1 else MOON)
    for dx, dy in ((1, -1), (-1, 1)):                      # 欠け
        cv.put(x + 2 + dx, y - 2 + dy, CLEAR)


def laundry(cv, x0, x1, y):
    """物干しの紐と洗濯物。"""
    for x in range(x0, x1 + 1):
        cv.put(x, y, WIRE)
    for i, x in enumerate(range(x0 + 2, x1 - 1, 4)):
        c = CLOTH[i % len(CLOTH)]
        cv.rect(x, y + 1, x + 2, y + 3, c)





# ---- 場所 ----
def residential_left(cured):
    """左の帯（右の端がフィールド側）。奥に月、2 軒の家、電柱、枯れ木／葉の木。"""
    cv = Canvas()
    moon(cv, 10, 8)
    ground(cv)
    pole(cv, 6, 16, wires_to=((-1, 20),))
    house(cv, 10, 18, 13, WALL["a"], ROOF["red"],
          [(3, 3, "lit" if cured else "dark"), (11, 3, "lit" if cured else "board"), (3, 8, "lit" if cured else "dim")],
          door_at=11, pots=cured)
    tree(cv, 32, leafy=cured, flowers=cured)
    house(cv, 38, 16, 17, WALL["b"], ROOF["blue"],
          [(3, 3, "lit" if cured else "dark"), (10, 3, "dim" if cured else "dark"),
           (3, 9, "lit" if cured else "dark"), (10, 9, "lit" if cured else "dim")],
          door_at=6, pots=cured)
    fence(cv, 55, 63, broken=not cured)
    return cv


def residential_right(cured):
    """右の帯（左の端がフィールド側）。左右を逆に描いてから、最後に反転する。"""
    cv = Canvas()
    ground(cv)
    fence(cv, 0, 63, broken=not cured)
    house(cv, 4, 20, 15, WALL["c"], ROOF["brown"],
          [(3, 3, "dim" if cured else "dark"), (8, 3, "lit" if cured else "dark"), (14, 3, "lit" if cured else "board"),
           (3, 9, "lit" if cured else "dark"), (14, 9, "lit" if cured else "dim")],
          door_at=9, pots=cured)
    pole(cv, 30, 12, wires_to=((-1, 16),))
    tree(cv, 40, leafy=cured, flowers=cured)
    house(cv, 46, 14, 11, WALL["a"], ROOF["red"],
          [(3, 3, "lit" if cured else "dark"), (9, 3, "lit" if cured else "dim")],
          door_at=5, pots=cured)
    if cured:
        laundry(cv, 24, 37, 30)
    cv.flip()
    return cv


# ---- 上から見下ろした町（TopDown） ----
# 縦 TH ドットの絵を、帯の上から下まで縦にくり返して敷く。上の端と下の端がつながるように描く
# （縦に続くもの＝道路・歩道・生け垣は、模様の周期を TH の約数にする。家と木は絵の中に収める）。
TW, TH = 64, 96
GRASS = {"before": (50, 52, 50, 255), "after": (40, 60, 46, 255)}
GRASS_DOT = {"before": (58, 58, 54, 255), "after": (48, 72, 54, 255)}
SHADOW = (24, 26, 32, 255)
ROAD = (36, 36, 44, 255)
ROAD_LINE = (70, 70, 78, 255)
SIDEWALK = (60, 60, 68, 255)
SIDEWALK_JOINT = (52, 52, 60, 255)
HEDGE = {"before": {"base": (54, 62, 52, 255), "hi": (64, 72, 60, 255)},
         "after": {"base": (46, 76, 56, 255), "hi": (60, 96, 70, 255)}}
ROOF_TD = {"red": {"a": (96, 58, 64, 255), "b": (78, 46, 54, 255)},
           "blue": {"a": (60, 76, 108, 255), "b": (48, 60, 90, 255)},
           "brown": {"a": (92, 74, 56, 255), "b": (74, 58, 44, 255)},
           "teal": {"a": (58, 84, 86, 255), "b": (46, 68, 70, 255)}}
LEAF_SHADE = (54, 90, 68, 255)
FLAT_ROOF = (70, 72, 82, 255)
FLAT_ROOF_EDGE = (58, 60, 70, 255)
CHIMNEY = (60, 58, 64, 255)
SOLAR = (44, 52, 78, 255)
SOLAR_LINE = (66, 76, 104, 255)
CARS = [(96, 60, 60, 255), (70, 84, 104, 255), (110, 108, 104, 255), (64, 80, 66, 255)]
CAR_GLASS = (40, 44, 58, 255)
LAMP = (90, 88, 96, 255)
LAMP_GLOW = (120, 104, 70, 255)
LAMP_GLOW_HI = (236, 206, 130, 255)


def shadow_of(cv, pts, dx=2, dy=2):
    """pts（塗った点）の右下に影を落とす。すでに何か塗ってある所には落とさない。"""
    for x, y in pts:
        nx, ny = x + dx, y + dy
        if (nx, ny) not in pts:
            c = cv.get(nx, ny)
            if c[3] == 0 or c in GRASS.values() or c in GRASS_DOT.values():
                cv.put(nx, ny, SHADOW)


def td_ground(cv, phase, seed=0):
    """庭の草地（全面）。点々をばらまき、ところどころ草の濃いところを作る（上下はつながる）。"""
    g = rnd("ground", seed)
    dot = GRASS_DOT[phase]
    cv.rect(0, 0, TW - 1, TH - 1, GRASS[phase])
    for _ in range(100):
        x, y = g.randint(12, 56), g.randrange(TH)
        cv.put(x, y, dot)
        if g.random() < 0.3:
            cv.put(x + 1, y, dot)
    for _ in range(6):                                      # 草の濃いところ
        cx, cy = g.randint(14, 52), g.randrange(TH)
        for _ in range(g.randint(5, 10)):
            cv.put(cx + g.randint(-2, 2), cy + g.randint(-1, 1), dot)


def td_road(cv):
    """外側の道路（x 0〜9）と縁石、中央の点線（周期 12）。"""
    cv.rect(0, 0, 9, TH - 1, ROAD)
    for y in range(0, TH, 12):
        cv.rect(4, y + 2, 5, y + 7, ROAD_LINE)
    cv.rect(10, 0, 11, TH - 1, SIDEWALK)


def td_sidewalk(cv, x0, x1):
    """フィールド寄りの歩道（継ぎ目は周期 8）。"""
    cv.rect(x0, 0, x1, TH - 1, SIDEWALK)
    for y in range(0, TH, 8):
        cv.rect(x0, y, x1, y, SIDEWALK_JOINT)


def td_hedge(cv, x0, x1, phase):
    """フィールドの縁に沿った生け垣。丸い茂みを周期 6 で並べる。"""
    pal = HEDGE[phase]
    cv.rect(x0, 0, x1, TH - 1, pal["base"])
    for y in range(0, TH, 6):
        cv.put(x0 + 1, y + 1, pal["hi"])
        cv.put(x0 + 2, y + 1, pal["hi"])
        cv.put(x0 + 1, y + 2, pal["hi"])
        cv.put(x1, y + 4, SHADOW)


def td_house(cv, x0, y0, w, h, roof, lit=False):
    """上から見た切妻屋根。棟は横向きで、上半分が明るく、下半分が暗い。右下に影。
    家ごとに（置き場所で決まる乱数で）、瓦の筋の間かく・汚れ・煙突・太陽光パネル・平屋根の増築を変える。"""
    pal = ROOF_TD[roof]
    g = rnd("house", x0, y0, w, h)
    step = g.choice((2, 3, 3, 4))
    start = g.randint(1, step)
    stains = [(g.randint(x0 + 1, x0 + w - 2), g.randint(y0, y0 + h - 1)) for _ in range(g.randint(3, 7))]
    annex = g.random() < 0.5
    aw, ah = g.randint(5, 8), g.randint(5, 7)
    ax = x0 + 1 if g.random() < 0.5 else x0 + w - aw - 1
    chimney = g.random() < 0.5
    cx, cy = g.randint(x0 + 2, x0 + w - 4), g.randint(y0 + 1, y0 + h // 2 - 3)
    solar = g.random() < 0.35
    sx = g.randint(x0 + 2, max(x0 + 2, x0 + w - 8))
    light_x = g.randint(x0 + 2, x0 + w - 4)
    pts = set()
    if annex:                                               # 平屋根の増築（下にはみ出す）
        for y in range(y0 + h - 2, y0 + h - 2 + ah):
            for x in range(ax, ax + aw):
                edge = x in (ax, ax + aw - 1) or y == y0 + h - 3 + ah
                cv.put(x, y, FLAT_ROOF_EDGE if edge else FLAT_ROOF)
                pts.add((x, y))
    for y in range(y0, y0 + h):
        for x in range(x0, x0 + w):
            c = pal["a"] if y < y0 + h // 2 else pal["b"]
            if y == y0 + h // 2:
                c = OUT                                     # 棟
            cv.put(x, y, c)
            pts.add((x, y))
    for x in range(x0 + start, x0 + w - 1, step):           # 瓦の筋
        cv.put(x, y0 + 1, pal["b"])
        cv.put(x, y0 + h - 2, OUT)
    for x, y in stains:                                     # 色むら
        if y != y0 + h // 2:
            cv.put(x, y, pal["b"] if y < y0 + h // 2 else pal["a"])
    if solar:                                               # 太陽光パネル（下の面）
        cv.rect(sx, y0 + h // 2 + 2, min(sx + 5, x0 + w - 2), y0 + h - 3, SOLAR)
        for x in range(sx + 2, min(sx + 5, x0 + w - 2), 2):
            cv.rect(x, y0 + h // 2 + 2, x, y0 + h - 3, SOLAR_LINE)
    if chimney:
        cv.rect(cx, cy, cx + 1, cy + 1, CHIMNEY)
        cv.put(cx + 1, cy + 1, OUT)
    if lit:                                                 # 天窓の明かり
        cv.rect(light_x, y0 + 2, light_x + 1, y0 + 3, WIN_LIT)
    shadow_of(cv, pts)


def blob(cv, cx, cy, r, base, hi, shade, g):
    """でこぼこした丸い茂み。向き（8 方向）ごとに半径を ±1 変え、明るい所と暗い所をまだらにする。塗った点を返す。"""
    bumps = [g.choice((-1, 0, 0, 1)) for _ in range(8)]
    pts = set()
    for y in range(cy - r - 1, cy + r + 2):
        for x in range(cx - r - 1, cx + r + 2):
            dx, dy = x - cx, y - cy
            k = int((math.atan2(dy, dx) + math.pi) / (2 * math.pi) * 8) % 8
            rr = r + bumps[k]
            if dx * dx + dy * dy > rr * rr + rr:
                continue
            n = g.random()
            if dx + dy < -r * 0.6 + (n - 0.5) * 2.5:
                c = hi
            elif shade is not None and dx + dy > r * 0.7 + (n - 0.5) * 2.5:
                c = shade
            else:
                c = base
            cv.put(x, y, c)
            pts.add((x, y))
    return pts


def td_tree(cv, cx, cy, r, leafy, flowers=False):
    """上から見た木。leafy なら丸い葉の茂み、そうでなければ枝が広がる枯れ木。
    形は置き場所で決まる乱数で、1 本ずつ変える（茂みのでこぼこ・花の位置・枝の長さ）。"""
    g = rnd("tree", cx, cy, r)
    pts = set()
    if leafy:
        pts = blob(cv, cx, cy, r, LEAF, LEAF_HI, LEAF_SHADE, g)
        if flowers:
            for _ in range(g.randint(3, 6)):
                fx, fy = g.randint(-r + 1, r - 1), g.randint(-r + 1, r - 1)
                if fx * fx + fy * fy <= (r - 1) * (r - 1):
                    cv.put(cx + fx, cy + fy, FLOWER)
    else:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            length = max(1, r - (1 if dx and dy else 0) - g.randint(0, 2))
            for i in range(1, length + 1):
                cv.put(cx + dx * i, cy + dy * i, BARK)
                pts.add((cx + dx * i, cy + dy * i))
            if length >= 2 and g.random() < 0.5:            # 小枝
                tx, ty = cx + dx * length - dy, cy + dy * length + dx
                cv.put(tx, ty, BARK)
                pts.add((tx, ty))
        cv.put(cx, cy, BARK)
        pts.add((cx, cy))
    shadow_of(cv, pts)


def td_car(cv, x, y, color):
    """道路にとめた車（上から。縦向き 4x7）。"""
    cv.rect(x, y, x + 3, y + 6, color)
    cv.rect(x, y + 1, x + 3, y + 2, CAR_GLASS)
    cv.rect(x, y + 5, x + 3, y + 5, CAR_GLASS)
    shadow_of(cv, {(xx, yy) for xx in range(x, x + 4) for yy in range(y, y + 7)}, 1, 1)


def td_lamp(cv, x, y, lit):
    """街灯。lit なら足もとが丸く明るい。"""
    if lit:
        for dy in range(-3, 4):
            for dx in range(-3, 4):
                if dx * dx + dy * dy <= 9:
                    cv.put(x + dx, y + dy, LAMP_GLOW)
        cv.put(x, y, LAMP_GLOW_HI)
    else:
        cv.put(x, y, LAMP)
        cv.put(x + 1, y, LAMP)





def residential_top(cured, variant):
    """左の帯の絵（右の端がフィールド側）。variant で家と木の並びを変える。右の帯は反転する。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    g = rnd("residential", variant)
    td_ground(cv, phase, ("residential", variant))
    td_road(cv)
    td_sidewalk(cv, 54, 57)
    td_hedge(cv, 58, 63, phase)
    # 並びの土台（家：x, y, 幅, 高さ ／ 木：x, y, 半径）。ここから少しずつずらす。
    if variant == 0:
        houses = [(16, 6, 18, 14), (30, 34, 20, 16), (16, 64, 16, 14)]
        trees = [(44, 12, 5), (20, 42, 4), (42, 72, 6)]
        lamps = (30, 78)
    else:
        houses = [(32, 4, 18, 16), (15, 30, 18, 14), (30, 62, 20, 18)]
        trees = [(22, 10, 5), (43, 40, 5), (21, 60, 4)]
        lamps = (18, 66)
    roofs = list(ROOF_TD)
    g.shuffle(roofs)
    placed_houses = []
    for i, (x, y, w, h) in enumerate(houses):
        w += g.randint(-2, 2)
        h += g.randint(-2, 1)
        x = min(max(14, x + g.randint(-2, 2)), 52 - w)
        y += g.randint(-3, 3)
        placed_houses.append((x, y, w, h, roofs[i % len(roofs)]))
    placed_trees = []
    for x, y, r in trees:
        r = min(6, max(3, r + g.randint(-1, 1)))
        x = min(max(14 + r, x + g.randint(-2, 2)), 52 - r)
        placed_trees.append((x, y + g.randint(-3, 3), r))
    bushes = [(g.randint(15, 50), g.randrange(TH)) for _ in range(g.randint(3, 5))]
    car_y, car_color = g.randrange(TH), g.choice(CARS)
    for bx, by in bushes:                                   # 小さな植え込み（家や木の下に隠れてもよい）
        td_tree(cv, bx, by, 2, cured)
    for x, y, w, h, roof in placed_houses:
        td_house(cv, x, y, w, h, roof, lit=cured)
    for x, y, r in placed_trees:
        td_tree(cv, x, y, r, cured, cured)
    td_car(cv, 1, car_y, car_color)
    for y in lamps:
        td_lamp(cv, 12, y, cured)
    return cv


def residential_top_left(cured):
    return residential_top(cured, 0)


def shift_half(cv):
    """縦に半周期（TH / 2）ずらす（上下はつながっているので、はみ出た分は反対側に回る）。
    左右の帯で家や木の高さがそろって見えないように、右の帯の絵に使う。
    額縁の模様は周期が TH / 2 の約数なので、ずらしても左右でそろったまま。"""
    from PIL import ImageChops
    cv.img = ImageChops.offset(cv.img, 0, TH // 2)
    cv.px = cv.img.load()
    return cv


def residential_top_right(cured):
    cv = residential_top(cured, 1)
    cv.flip()
    return shift_half(cv)


# ---- 公園（上から） ----
WATER = {"before": {"base": (40, 50, 50, 255), "hi": (52, 62, 58, 255), "edge": (34, 40, 40, 255)},
         "after": {"base": (54, 88, 118, 255), "hi": (82, 120, 150, 255), "edge": (44, 70, 92, 255)}}
LILY = (60, 110, 70, 255)
DUCK = (226, 218, 196, 255)
DUCK_BILL = (230, 170, 80, 255)
PATH_TD = (84, 76, 62, 255)
PATH_EDGE = (68, 62, 52, 255)
SAND = (104, 94, 74, 255)
SAND_DOT = (92, 82, 64, 255)
WOOD = (100, 76, 56, 255)
WOOD_DARK = (78, 58, 44, 255)
METAL = (96, 98, 110, 255)
SLIDE = {"before": (88, 72, 72, 255), "after": (196, 108, 96, 255)}
SOIL = (66, 54, 46, 255)
BED_FLOWERS = [(224, 150, 172, 255), (236, 214, 128, 255), (170, 150, 220, 255)]


def td_park_fence(cv, x):
    """フィールドの縁に沿った低い柵。上から見ると、細い横木 1 本と、周期 8 の柱。"""
    for y in range(TH):
        cv.put(x, y, WOOD)
        cv.put(x + 1, y, SHADOW)
    for y in range(0, TH, 8):
        cv.rect(x - 1, y, x + 1, y + 1, WOOD_DARK)
        cv.put(x + 2, y + 1, SHADOW)


def td_path(cv, cx, half):
    """縦にくねる散歩道。くねりの周期は 48（TH の約数）なので、上下がつながる。"""
    import math
    for y in range(TH):
        off = round(2.5 * math.sin(2 * math.pi * y / 48))
        for x in range(cx - half + off, cx + half + off + 1):
            edge = x in (cx - half + off, cx + half + off)
            cv.put(x, y, PATH_EDGE if edge else PATH_TD)


def td_tree_row(cv, cx, cured, seed=0):
    """外側の木の列。だいたい 24 ドットおきに 4 本。高さ・大きさ・花を 1 本ずつ変える。"""
    g = rnd("row", cx, seed)
    for y in range(10, TH, 24):
        x, yy, r, flowers = cx + g.randint(-1, 1), y + g.randint(-3, 3), g.choice((4, 5, 5, 6)), g.random() < 0.5
        td_tree(cv, x, yy, r, cured, cured and flowers)


def td_pond(cv, cx, cy, rx, ry, phase):
    """池。ふちは、向きによって少しふくらんだりへこんだりする。"""
    pal = WATER[phase]
    g = rnd("pond", cx, cy)
    a3, a5 = g.uniform(0, 6.28), g.uniform(0, 6.28)
    for y in range(cy - ry - 2, cy + ry + 3):
        for x in range(cx - rx - 2, cx + rx + 3):
            th = math.atan2(y - cy, x - cx)
            k = 1 + 0.12 * math.sin(3 * th + a3) + 0.07 * math.sin(5 * th + a5)
            d = (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2) / (k * k)
            if d <= 1.0:
                c = pal["hi"] if d < 0.5 and (x + y) % 5 == 0 else pal["base"]
                if d > 0.78:
                    c = pal["edge"]
                cv.put(x, y, c)


def td_bench(cv, x, y):
    """横向きのベンチ（上から見た座面と背もたれ）。"""
    cv.rect(x, y, x + 7, y + 1, WOOD)
    cv.rect(x, y + 2, x + 7, y + 2, WOOD_DARK)          # 背もたれ
    shadow_of(cv, {(xx, yy) for xx in range(x, x + 8) for yy in range(y, y + 3)}, 1, 1)


def td_sandbox(cv, x0, y0, w, h):
    cv.rect(x0, y0, x0 + w - 1, y0 + h - 1, WOOD)
    cv.rect(x0 + 1, y0 + 1, x0 + w - 2, y0 + h - 2, SAND)
    for yy in range(y0 + 2, y0 + h - 2, 3):
        cv.put(x0 + 2 + (yy % 4), yy, SAND_DOT)


def td_slide(cv, x0, y0, phase):
    """すべり台：はしご（左）と、すべる板（右へのびる）。"""
    cv.rect(x0, y0, x0 + 2, y0 + 3, METAL)
    for yy in range(y0, y0 + 4, 2):
        cv.put(x0 + 1, yy, WOOD_DARK)
    cv.rect(x0 + 3, y0 + 1, x0 + 10, y0 + 2, SLIDE[phase])
    shadow_of(cv, {(xx, yy) for xx in range(x0, x0 + 11) for yy in range(y0, y0 + 4)}, 1, 2)


def td_swing(cv, x0, y0, broken):
    """ブランコ：横の枠と、2 つの座面。broken なら片方の座面がない（鎖が切れている）。"""
    cv.rect(x0, y0, x0 + 12, y0, METAL)
    cv.rect(x0, y0, x0, y0 + 5, METAL)
    cv.rect(x0 + 12, y0, x0 + 12, y0 + 5, METAL)
    cv.rect(x0 + 3, y0 + 3, x0 + 4, y0 + 3, WOOD)
    if not broken:
        cv.rect(x0 + 8, y0 + 3, x0 + 9, y0 + 3, WOOD)
    else:
        cv.put(x0 + 9, y0 + 5, WOOD_DARK)                  # 落ちた座面


def td_flower_bed(cv, x0, y0, w, h, cured):
    cv.rect(x0, y0, x0 + w - 1, y0 + h - 1, SOIL)
    if cured:
        i = 0
        for yy in range(y0 + 1, y0 + h - 1, 2):
            for xx in range(x0 + 1 + (yy % 2), x0 + w - 1, 2):
                cv.put(xx, yy, BED_FLOWERS[i % len(BED_FLOWERS)])
                i += 1
    else:
        for xx in range(x0 + 1, x0 + w - 1, 3):
            cv.put(xx, y0 + h // 2, BARK)                  # 枯れた茎


def park_top(cured, variant):
    """左の帯の絵（右の端がフィールド側）。variant 0 は池とベンチ、1 は遊び場と花壇。
    列の多い段は帯が細い（段 5 で約 41 ドットしか見えない）ので、見せたいものはフィールド側の 40 ドット以内（x 24 以上）に置く。
    外側の木の列は、帯が広いときだけ見えるおまけ。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    g = rnd("park", variant)
    j = [(g.randint(-2, 2), g.randint(-3, 3)) for _ in range(8)]   # 物ごとのずれ（x, y）
    td_ground(cv, phase, ("park", variant))
    td_tree_row(cv, 5, cured, ("park", variant))
    if variant == 0:
        td_path(cv, 49, 2)                                  # くねった散歩道は左の帯だけ
    td_park_fence(cv, 60)
    if variant == 0:
        td_pond(cv, 32 + j[0][0], 30 + j[0][1], 9 + g.randint(-1, 1), 8 + g.randint(-1, 1), phase)
        if cured:
            for lx, ly in ((27, 27), (36, 33), (30, 35)):
                cv.put(lx, ly, LILY)
                cv.put(lx + 1, ly, LILY)
                cv.put(lx, ly + 1, LILY)
            cv.rect(34, 25, 35, 26, DUCK)                  # カモ
            cv.put(36, 25, DUCK_BILL)
        td_tree(cv, 31 + j[1][0], 56 + j[1][1], 5, cured, cured)
        td_bench(cv, 33 + j[2][0], 70 + j[2][1] // 2)
        td_flower_bed(cv, 24 + j[3][0], 80 + j[3][1] // 2, 12, 6, cured)
        td_tree(cv, 17 + j[4][0], 72 + j[4][1], 4, cured, cured)
        td_lamp(cv, 56, 20, cured)
        td_lamp(cv, 56, 68, cured)
    else:
        td_sandbox(cv, 26 + j[0][0], 6 + j[0][1], 14, 11)
        td_slide(cv, 27 + j[1][0], 28 + j[1][1] // 2, phase)
        td_swing(cv, 26 + j[2][0], 44 + j[2][1] // 2, broken=not cured)
        td_tree(cv, 18 + j[3][0], 24 + j[3][1], 4, cured, cured)
        td_flower_bed(cv, 24 + j[4][0], 64 + j[4][1], 16, 7, cured)
        td_tree(cv, 32 + j[5][0], 84 + j[5][1], 5, cured, cured)
        # 街灯は額縁の一部。右の絵は半周期ずらすので、ずらしたあとに左と同じ高さ（20・68）に来る位置に置く。
        td_lamp(cv, 56, 68, cured)
        td_lamp(cv, 56, 20, cured)
    return cv


def park_top_left(cured):
    return park_top(cured, 0)


def park_top_right(cured):
    cv = park_top(cured, 1)
    cv.flip()
    return shift_half(cv)


# ---- 共通（後半の場所） ----
# 後半の段は帯が細い（段 7〜8 で約 30 ドット、段 11〜12 で約 20 ドットしか見えない）。
# なので、主役はフィールド側の 20 ドット（x 44 以上）に置き、その外側はおまけにする。


def td_fill(cv, x0, x1, color, dot=None, period=6):
    """x0〜x1 を 1 色で塗る。dot を渡すと、縦の周期 period の点々を散らす。"""
    cv.rect(x0, 0, x1, TH - 1, color)
    if dot is None:
        return
    g = rnd("fill", x0, x1, period)
    for _ in range((x1 - x0 + 1) * TH // (5 * period)):
        cv.put(g.randint(x0, x1), g.randrange(TH), dot)


def glow_dot(cv, x, y, core, glow, r=2):
    """明かり。真ん中が core、まわりが glow（半径 r）。"""
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r and cv.get(x + dx, y + dy) != core:
                cv.put(x + dx, y + dy, glow)
    cv.put(x, y, core)


# ---- 商店街（上から） ----
PAVE = (72, 70, 76, 255)
PAVE_JOINT = (60, 58, 64, 255)
SHOP_ROOFS = [((74, 60, 60, 255), (62, 50, 52, 255)),
              ((58, 64, 80, 255), (48, 54, 68, 255)),
              ((76, 68, 56, 255), (64, 56, 46, 255))]
SHOP_ROOF_EDGE = (40, 40, 50, 255)
SIGN = {"before": (54, 50, 50, 255), "after": (210, 186, 140, 255)}
SIGN_TEXT = {"before": (44, 40, 40, 255), "after": (150, 70, 60, 255)}
AC_UNIT = (88, 90, 100, 255)
SHUTTER = (82, 84, 94, 255)
SHUTTER_LINE = (66, 68, 78, 255)
AWNINGS = [((150, 72, 72, 255), (176, 164, 150, 255)),
           ((70, 108, 132, 255), (170, 168, 156, 255)),
           ((110, 128, 70, 255), (176, 170, 140, 255)),
           ((150, 116, 60, 255), (178, 168, 150, 255))]
CHOCHIN = {"before": (96, 88, 82, 255), "after": (230, 116, 78, 255)}
CHOCHIN_GLOW = (120, 74, 60, 255)
VENDING = (64, 84, 124, 255)
VENDING_PANEL = {"before": (96, 110, 130, 255), "after": (196, 226, 250, 255)}
PRODUCE = [(204, 82, 70, 255), (124, 172, 92, 255), (196, 146, 84, 255), (220, 190, 90, 255)]


def shop_top(cured, variant):
    """左の帯の絵（右の端がフィールド側）。外から順に、道路・店の屋根・店先（シャッター／日よけ）・石畳の通り。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    td_road(cv)
    td_fill(cv, 12, 63, PAVE)
    for y in range(0, TH, 8):                               # 石畳の継ぎ目
        cv.rect(52, y, 63, y, PAVE_JOINT)
        cv.put(57 + (y // 8) % 2 * 3, y + 4, PAVE_JOINT)
    g = rnd("shop", variant)
    # 店の間口（縦の長さ）を 18〜30 でばらばらに決めて、合計をちょうど TH にする。最初の店の位置もずらす。
    heights, rest = [], TH
    while rest > 34:
        h = g.randint(18, min(30, rest - 18))
        heights.append(h)
        rest -= h
    heights.append(rest)
    y0 = g.randrange(24)
    prev = -1
    for i, height in enumerate(heights):
        # この店の決めごと（撒く前と後で同じにするため、先に全部引いておく）
        ri = g.choice([k for k in range(len(SHOP_ROOFS)) if k != prev])
        prev = ri
        step = g.choice((2, 3, 3))
        acs = [(g.randint(16, 40), g.randint(y0 + 3, y0 + height - 6)) for _ in range(g.randint(0, 2))]
        sign_h = g.randint(4, 8)
        sy = g.randint(y0 + 2, y0 + height - sign_h - 2)
        awning = g.randrange(len(AWNINGS))
        shutter_open = g.random() < 0.3                     # 撒く前：半分開いたままのシャッター
        lanterns = sorted(g.sample(range(y0 + 3, y0 + height - 3), g.choice((1, 2, 2))))
        produce = g.randrange(len(PRODUCE))
        # 屋根（瓦の筋。店ごとに色を変える。境目に線、屋上の室外機）
        roof, roof_line = SHOP_ROOFS[ri]
        cv.rect(12, y0, 47, y0 + height - 1, roof)
        for x in range(13 + step, 48, step):
            cv.rect(x, y0 + 1, x, y0 + height - 1, roof_line)
        cv.rect(12, y0, 47, y0, SHOP_ROOF_EDGE)
        # 看板（軒先に縦長。撒いたあとは明かりがついて、文字が読める）
        cv.rect(45, sy, 47, sy + sign_h - 1, SIGN[phase])
        for k in range(sy + 1, sy + sign_h - 1, 2):
            cv.put(46, k, SIGN_TEXT[phase])
        for ax, ay in acs:
            cv.rect(ax, ay, ax + 3, ay + 2, AC_UNIT)
            shadow_of(cv, {(x, y) for x in range(ax, ax + 4) for y in range(ay, ay + 3)}, 1, 1)
        # 店先：撒く前はシャッター、撒いたあとは縞の日よけと品物
        if cured:
            a, b = AWNINGS[awning]
            for y in range(y0 + 2, y0 + height - 2):
                for x in range(48, 54):
                    cv.put(x, y, a if (x - 48) % 2 == 0 else b)
            for k, y in enumerate(range(y0 + 4, y0 + height - 4, 4)):
                cv.rect(54, y, 55, y + 2, WOOD)
                cv.put(54, y + 1, PRODUCE[(k + produce) % len(PRODUCE)])
                cv.put(55, y + 1, PRODUCE[(k + produce + 1) % len(PRODUCE)])
        else:
            bottom = y0 + height // 2 if shutter_open else y0 + height - 3
            cv.rect(48, y0 + 2, 51, bottom, SHUTTER)
            for y in range(y0 + 3, bottom, 2):
                cv.rect(48, y, 51, y, SHUTTER_LINE)
        # ちょうちん（軒先、店ごとに 1〜2 つ）
        for y in lanterns:
            if cured:
                glow_dot(cv, 58, y, CHOCHIN["after"], CHOCHIN_GLOW, 1)
            else:
                cv.put(58, y, CHOCHIN["before"])
                cv.put(58, y + 1, CHOCHIN["before"])
        y0 += height
    # 自販機（どちらでも薄く光る。撒いたあとは明るい）
    vy = g.randrange(TH)
    cv.rect(52, vy, 55, vy + 5, VENDING)
    cv.rect(53, vy + 1, 54, vy + 3, VENDING_PANEL[phase])
    return cv


# ---- 川べり（上から） ----
RIVER = {"before": {"base": (40, 50, 50, 255), "streak": (48, 58, 56, 255)},
         "after": {"base": (50, 82, 112, 255), "streak": (72, 108, 140, 255)}}
MOON_STREAK = (170, 180, 170, 255)
BANK_STONE = (74, 74, 78, 255)
REED = {"before": (92, 80, 62, 255), "after": (82, 122, 82, 255)}
FIREFLY = (220, 240, 140, 255)
FIREFLY_GLOW = (90, 110, 70, 255)
GRAVEL = (70, 68, 66, 255)
GRAVEL_DOT = (80, 78, 76, 255)
BOAT = {"before": (72, 58, 48, 255), "after": (112, 84, 60, 255)}


def river_frame(cv):
    """額縁（左右で同じ）：土手の道（x 55〜63）と手すり（x 62、柱は周期 8）。"""
    td_fill(cv, 55, 63, GRAVEL, GRAVEL_DOT, 4)
    for y in range(TH):
        cv.put(62, y, METAL)
    for y in range(0, TH, 8):
        cv.rect(61, y, 63, y, METAL)


def river_top(cured, variant):
    """左の帯の絵（右の端がフィールド側）。外から順に、草の土手と木・川・アシ・石の岸・手すりのある土手の道。"""
    phase = "after" if cured else "before"
    pal = RIVER[phase]
    cv = Canvas(TW, TH)
    g = rnd("river", variant)
    td_ground(cv, phase, ("river", variant))
    td_tree_row(cv, 5, cured, ("river", variant))
    # 川（x 26〜53）。流れの筋をばらまく。
    cv.rect(26, 0, 53, TH - 1, pal["base"])
    for _ in range(24):
        x, y = g.randint(28, 49), g.randrange(TH)
        cv.rect(x, y, x + g.randint(1, 3), y, pal["streak"])
    moon = [g.randint(-1, 1) for _ in range(TH // 6)]
    if cured:                                               # 月の映り込み（ゆらゆらした光の筋）
        for i, y in enumerate(range(0, TH, 6)):
            cv.rect(40 + moon[i], y + 2, 42 + moon[i] + (i % 2), y + 2, MOON_STREAK)
    # 岸の石（両側。ところどころ抜ける）と、アシの茂み（ばらばらの高さに 8 か所ずつ）
    for x in (25, 54):
        for y in range(0, TH, 2):
            if g.random() < 0.85:
                cv.put(x, y, BANK_STONE)
    for bx, side in ((52, -1), (27, 1)):
        for _ in range(8):
            ry, n = g.randrange(TH), g.randint(2, 4)
            for k in range(n):
                cv.put(bx, ry + k * 2, REED[phase])
                cv.put(bx - side, ry + k * 2 + 1, REED[phase])
    flies = [(g.randint(30, 50), g.randrange(TH)) for _ in range(4)]
    if cured:                                               # ホタル
        for fx, fy in flies:
            glow_dot(cv, fx, fy, FIREFLY, FIREFLY_GLOW, 1)
    river_frame(cv)
    # 小舟：撒く前は壊れて斜め、撒いたあとは岸につないで明かりつき
    by = (30 if variant == 0 else 66) + g.randint(-4, 4)
    if cured:
        cv.rect(36, by, 39, by + 9, BOAT["after"])
        cv.rect(37, by + 1, 38, by + 8, WOOD_DARK)
        glow_dot(cv, 38, by + 2, WIN_LIT, LAMP_GLOW, 1)
        for x in range(40, 55):                             # もやい綱
            cv.put(x, by + 4, WIRE)
    else:
        for k in range(8):
            cv.rect(34 + k // 2, by + k, 37 + k // 2, by + k, BOAT["before"])
        cv.put(36, by + 3, pal["base"])                     # 穴
    # 釣り竿（撒いたあと）
    if cured:
        ry = 80 if variant == 0 else 14
        for k in range(8):
            cv.put(57 - k, ry - k // 2, WOOD)
        for y in range(ry - 3, ry + 4):
            cv.put(49, y, (150, 150, 150, 255))
    return cv


# ---- 神社と墓地（上から） ----
SANDO = (84, 82, 80, 255)
SANDO_JOINT = (70, 68, 66, 255)
VERMILION = {"before": (100, 62, 56, 255), "after": (146, 68, 58, 255)}
TORO = (100, 100, 106, 255)
TORO_DARK = (76, 76, 82, 255)
GRAVE = (92, 94, 102, 255)
GRAVE_SHADE = (74, 76, 84, 255)
GRAVE_BASE = (64, 64, 70, 255)
OFFERINGS = [(224, 150, 172, 255), (236, 214, 128, 255), (220, 220, 220, 255)]
GROUND_SHRINE = {"before": (54, 54, 52, 255), "after": (50, 58, 50, 255)}
GROUND_SHRINE_DOT = {"before": (62, 62, 60, 255), "after": (58, 66, 58, 255)}


def shrine_frame(cv, phase):
    """額縁（左右で同じ）：玉垣（x 60〜62。柱は周期 4、横木 2 本）。"""
    for y in range(TH):
        cv.put(60, y, VERMILION[phase])
        cv.put(62, y, VERMILION[phase])
    for y in range(0, TH, 4):
        cv.rect(60, y, 62, y, VERMILION[phase])
        cv.put(63, y + 1, SHADOW)


def grave(cv, x, y, offering=None, fallen=False, tall=5):
    """墓石（幅 3、縦 tall）と台。offering は供える花の色。fallen なら倒れている（横向き）。"""
    cv.rect(x - 1, y + 5, x + 3, y + 6, GRAVE_BASE)
    if fallen:
        cv.rect(x - 2, y + 2, x + 2, y + 4, GRAVE)
        cv.rect(x - 2, y + 4, x + 2, y + 4, GRAVE_SHADE)
        pts = {(xx, yy) for xx in range(x - 2, x + 3) for yy in range(y + 2, y + 7)}
    else:
        top = y + 5 - tall
        cv.rect(x, top, x + 2, y + 4, GRAVE)
        cv.rect(x + 2, top, x + 2, y + 4, GRAVE_SHADE)
        pts = {(xx, yy) for xx in range(x - 1, x + 4) for yy in range(top, y + 7)}
    shadow_of(cv, pts, 1, 1)
    if offering is not None:
        cv.put(x - 1, y + 4, offering)


def shrine_top(cured, variant):
    """左の帯の絵（右の端がフィールド側）。外から順に、杉・墓石の列・鳥居のある参道・灯ろう・玉垣。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    g = rnd("shrine", variant)
    td_fill(cv, 0, 63, GROUND_SHRINE[phase], GROUND_SHRINE_DOT[phase], 6)
    td_tree_row(cv, 5, cured, ("shrine", variant))
    # 墓石（だいたい 12 おきの行、3 列。1 つずつ少しずらし、高さも変える）
    for row, y in enumerate(range(2, TH, 12)):
        for col, x in enumerate((16, 24, 32)):
            skip, dx, dy, tall, off = g.random() < 0.2, g.randint(-1, 1), g.randint(-1, 1), g.choice((4, 5, 5, 6)), g.randrange(3)
            if skip:
                continue                                    # ところどころ空き
            grave(cv, x + dx, y + dy, OFFERINGS[off] if cured else None, tall=tall)
    # 参道（x 44〜53）
    cv.rect(44, 0, 53, TH - 1, SANDO)
    for y in range(0, TH, 8):
        cv.rect(44, y, 53, y, SANDO_JOINT)
        cv.put(48 + (y // 8) % 2 * 2, y + 4, SANDO_JOINT)
    # 鳥居：参道を横切る笠木（2 ドット）と、柱 2 本
    ty = 40 if variant == 0 else 76
    pts = set()
    for x in range(41, 57):
        for y in (ty, ty + 1):
            cv.put(x, y, VERMILION[phase])
            pts.add((x, y))
    for x in (43, 54):
        cv.rect(x, ty + 2, x, ty + 3, VERMILION[phase])
        pts.add((x, ty + 2))
    shadow_of(cv, pts, 1, 2)
    # 灯ろう（x 56〜57、周期 24）
    for y in range(6, TH, 24):
        cv.rect(56, y, 57, y + 1, TORO)
        cv.put(57, y + 1, TORO_DARK)
        if cured:
            glow_dot(cv, 56, y, WIN_LIT, LAMP_GLOW, 1)
    shrine_frame(cv, phase)
    return cv


# ---- 研究所のそば（上から） ----
LOT = (38, 38, 46, 255)
LOT_LINE = (64, 64, 72, 255)
LAB_ROOF = (72, 76, 86, 255)
LAB_EDGE = (56, 58, 68, 255)
SKY_DARK = (30, 32, 46, 255)
SKY_BROKEN = (120, 124, 136, 255)
VACCINE_GREEN = (110, 176, 132, 255)
VACCINE_GLOW = (60, 86, 72, 255)
TANK = {"base": (96, 100, 110, 255), "hi": (120, 124, 134, 255)}
MESH = (70, 72, 80, 255)
WARN = {"before": (200, 64, 54, 255), "after": (120, 220, 160, 255)}
WARN_GLOW = {"before": (90, 44, 44, 255), "after": (56, 90, 70, 255)}
STEAM = (170, 178, 176, 255)


def lab_frame(cv, phase, cured, gate):
    """額縁（左右で同じ）：構内の道（x 52〜57）、金網と有刺鉄線のフェンス（x 59〜63）、警告灯（x 58、周期 24）。
    撒いたあとは、y = gate のところで門が開いている。警告灯は撒く前は赤、撒いたあとは緑。"""
    cv.rect(52, 0, 57, TH - 1, LOT)
    for y in range(TH):
        if cured and gate <= y < gate + 8:
            continue
        for x in range(59, 63):
            if (x + y) % 3 == 0 or (x - y) % 3 == 0:
                cv.put(x, y, MESH)
        if y % 2 == 0:
            cv.put(63, y, METAL)                            # 有刺鉄線
    if cured:
        cv.rect(55, gate, 58, gate, MESH)                   # 開いた門の扉
        cv.rect(55, gate + 7, 58, gate + 7, MESH)
    for y in range(12, TH, 24):
        glow_dot(cv, 58, y, WARN[phase], WARN_GLOW[phase], 1)


def lab_top(cured, variant):
    """左の帯の絵（右の端がフィールド側）。外から順に、駐車場・タンク・研究所の屋根と天窓・構内の道・フェンスと警告灯。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    td_fill(cv, 0, 63, LOT)
    for y in range(0, TH, 8):                               # 駐車場の白線
        cv.rect(1, y, 8, y, LOT_LINE)
    # タンク（おまけ）
    for k, ty in enumerate((20, 68) if variant == 0 else (44, 88)):
        pts = set()
        for y in range(ty - 5, ty + 6):
            for x in range(10, 22):
                dx, dy = x - 15.5, y - ty
                if dx * dx + dy * dy <= 30:
                    cv.put(x, y, TANK["hi"] if dx + dy < -2 else TANK["base"])
                    pts.add((x, y))
        shadow_of(cv, pts)
        for x in range(22, 26):                             # 研究所へのびる管
            cv.put(x, ty, METAL)
    # 研究所の屋根（x 26〜51、縦に続く長い建物）と天窓（周期 12）
    cv.rect(26, 0, 51, TH - 1, LAB_ROOF)
    cv.rect(26, 0, 26, TH - 1, LAB_EDGE)
    cv.rect(51, 0, 51, TH - 1, LAB_EDGE)
    g = rnd("lab", variant)
    for row, y in enumerate(range(3, TH, 12)):
        for col, x in enumerate((31, 38, 45)):
            broken, off = g.random() < 0.3, g.random() < 0.15
            if cured and off:                               # 撒いたあとも、ところどころ消えている
                cv.rect(x, y, x + 3, y + 4, SKY_DARK)
            elif cured:
                cv.rect(x - 1, y - 1, x + 4, y + 5, VACCINE_GLOW)
                cv.rect(x, y, x + 3, y + 4, VACCINE_GREEN)
            else:
                cv.rect(x, y, x + 3, y + 4, SKY_DARK)
                if broken:                                  # 割れた窓
                    cv.put(x + 1, y + 1, SKY_BROKEN)
                    cv.put(x + 2, y + 2, SKY_BROKEN)
                    cv.put(x + 1, y + 3, SKY_BROKEN)
    # 煙突（丸）。撒いたあとは白い湯気
    cy = 46 if variant == 0 else 22
    for y in range(cy - 2, cy + 3):
        for x in range(34, 39):
            if (x - 36) ** 2 + (y - cy) ** 2 <= 5:
                cv.put(x, y, TANK["base"])
    cv.put(36, cy, OUT)
    if cured:
        for k, (dx, dy) in enumerate(((2, -3), (4, -5), (3, -8), (6, -9))):
            cv.rect(36 + dx, cy + dy, 37 + dx, cy + dy + (1 if k % 2 else 0), STEAM)
    lab_frame(cv, phase, cured, 60)
    return cv


# ---- アジト（上から。段 14、思い出したあとだけ） ----
# 大人たちのアジト。町の道路に面した高い塀、窓の大きな建物、黒い車の並ぶ中庭。
# before はワクチン②を撒く前：夜。地面は暗いワイン色、窓と灯りは赤い。
# after は撒いたあと：蛍光灯の白い光。地面はつめたい灰色、窓は白っぽい。だれもいない、ただの建物になる。
# （この場所だけ、before / after の切り替えは本編のワクチンではなく、裏のスキルツリーのワクチン②で決まる）
HIDE_GROUND = {"before": (52, 34, 40, 255), "after": (84, 86, 92, 255)}
HIDE_GROUND_DOT = {"before": (60, 40, 46, 255), "after": (92, 94, 100, 255)}
HIDE_WALL = {"before": {"base": (66, 46, 52, 255), "cap": (84, 60, 66, 255)},
             "after": {"base": (112, 114, 120, 255), "cap": (130, 132, 138, 255)}}
HIDE_ROOF = {"before": (40, 28, 34, 255), "after": (96, 98, 104, 255)}
HIDE_ROOF_EDGE = {"before": (30, 20, 26, 255), "after": (78, 80, 86, 255)}
HIDE_WIN = {"before": (122, 40, 46, 255), "after": (158, 166, 172, 255)}
HIDE_WIN_GLOW = {"before": (64, 28, 34, 255), "after": (118, 124, 132, 255)}
HIDE_WIN_DARK = {"before": (28, 18, 24, 255), "after": (84, 88, 96, 255)}
HIDE_LAMP = {"before": (190, 60, 56, 255), "after": (214, 220, 224, 255)}
HIDE_LAMP_GLOW = {"before": (96, 36, 40, 255), "after": (150, 156, 162, 255)}
HIDE_CAR = (24, 22, 28, 255)
HIDE_CAR_HI = (44, 40, 50, 255)
HIDE_CAR_GLASS = {"before": (54, 36, 44, 255), "after": (120, 132, 144, 255)}
HIDE_WIRE = (40, 36, 42, 255)


def hideout_frame(cv, phase):
    """額縁（左右で同じ）：中庭の舗装（x 52〜59）、内側の低い塀（x 60〜63）と灯り（x 61、周期 24）。"""
    td_fill(cv, 52, 59, HIDE_GROUND[phase], HIDE_GROUND_DOT[phase], 5)
    wall = HIDE_WALL[phase]
    cv.rect(60, 0, 63, TH - 1, wall["base"])
    cv.rect(60, 0, 60, TH - 1, wall["cap"])
    for y in range(6, TH, 24):
        glow_dot(cv, 61, y, HIDE_LAMP[phase], HIDE_LAMP_GLOW[phase], 1)


def hide_car(cv, x, y, phase):
    """上から見た黒い車（幅 5、長さ 9。前が上）。"""
    pts = set()
    for yy in range(y, y + 9):
        for xx in range(x, x + 5):
            if (yy in (y, y + 8)) and xx in (x, x + 4):
                continue
            cv.put(xx, yy, HIDE_CAR_HI if xx == x else HIDE_CAR)
            pts.add((xx, yy))
    cv.rect(x + 1, y + 2, x + 3, y + 3, HIDE_CAR_GLASS[phase])   # 前の窓
    cv.rect(x + 1, y + 6, x + 3, y + 6, HIDE_CAR_GLASS[phase])   # 後ろの窓
    shadow_of(cv, pts, 1, 1)


def hideout_top(cured, variant):
    """左の帯の絵（右の端がフィールド側）。外から順に、町の道路・高い塀と有刺鉄線・アジトの屋根と窓・中庭の黒い車・内側の塀。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    td_road(cv)
    # 高い塀（x 12〜17）。上に有刺鉄線（x 15）
    wall = HIDE_WALL[phase]
    cv.rect(12, 0, 17, TH - 1, wall["base"])
    cv.rect(12, 0, 13, TH - 1, wall["cap"])
    for y in range(TH):
        if y % 2 == 0:
            cv.put(15, y, HIDE_WIRE)
    # 塀と建物のすき間（地面）
    td_fill(cv, 18, 20, HIDE_GROUND[phase], HIDE_GROUND_DOT[phase], 5)
    # アジトの屋根（x 21〜49）。左の帯は 1 棟が縦に続き、右の帯は 2 棟に分かれて中庭が見える。
    roof, edge = HIDE_ROOF[phase], HIDE_ROOF_EDGE[phase]
    blocks = [(0, TH - 1)] if variant == 0 else [(4, 40), (52, 90)]
    g = rnd("hideout", variant)
    for y0, y1 in blocks:
        cv.rect(21, y0, 49, y1, roof)
        cv.rect(21, y0, 21, y1, edge)
        cv.rect(49, y0, 49, y1, edge)
        if variant == 1:
            cv.rect(21, y0, 49, y0, edge)
            cv.rect(21, y1, 49, y1, edge)
            shadow_of(cv, {(x, y1) for x in range(21, 50)}, 0, 1)
        # 天窓（3 列、周期 10）。撒く前は赤く、ところどころ暗い。撒いたあとは白い蛍光灯。
        for y in range(y0 + 3, y1 - 3, 10):
            for x in (26, 33, 40):
                dark = g.random() < 0.25
                if dark and not cured:
                    cv.rect(x, y, x + 3, y + 4, HIDE_WIN_DARK[phase])
                    continue
                cv.rect(x - 1, y - 1, x + 4, y + 5, HIDE_WIN_GLOW[phase])
                cv.rect(x, y, x + 3, y + 4, HIDE_WIN[phase])
    if variant == 1:
        # 2 棟のあいだの中庭に、黒い車を 1 台
        cv.rect(21, 41, 49, 51, HIDE_GROUND[phase])
        hide_car(cv, 30, 42, phase)
    # 中庭（額縁の内側）に、黒い車を縦に並べる
    hideout_frame(cv, phase)
    for y in ((10, 58) if variant == 0 else (30, 78)):
        hide_car(cv, 53, y, phase)
    return cv


# ---- 右の帯の中身（額縁は左と同じ。その内側を左と変える） ----
SAKURA = {"base": (164, 116, 136, 255), "hi": (190, 144, 164, 255)}
SOTOBA = (110, 96, 78, 255)
STEP = (86, 84, 86, 255)
TRUCK_CAB = {"before": (92, 70, 64, 255), "after": (138, 144, 152, 255)}
TRUCK_BOX = {"before": (78, 74, 72, 255), "after": (108, 114, 124, 255)}
CRATE_GREEN = (100, 168, 122, 255)
HAZARD = (190, 150, 60, 255)


def cemetery_top(cured):
    """神社と墓地の右の帯（左の向きで描き、あとで反転する）。玉垣のすぐ内側が墓地。
    撒く前は倒れた墓石と、何も供えていない墓。撒いたあとは、どの墓にも花。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    td_fill(cv, 0, 63, GROUND_SHRINE[phase], GROUND_SHRINE_DOT[phase], 6)
    td_tree_row(cv, 5, cured, "cemetery")
    # 墓のあいだの石の小道（x 40〜42）
    cv.rect(40, 0, 42, TH - 1, SANDO)
    for y in range(0, TH, 6):
        cv.put(41, y, SANDO_JOINT)
    # 玉垣のすぐ内側の墓（2 列）と、その外側の墓（3 列）。行は周期 12。
    g = rnd("cemetery")
    for row, y in enumerate(range(2, TH, 12)):
        for col, x in enumerate((45, 52, 16, 24, 32)):
            skip, dx, dy, tall, off = g.random() < 0.15, g.randint(-1, 1), g.randint(-1, 1), g.choice((4, 5, 5, 6)), g.randrange(3)
            fall, sotoba = g.random() < 0.22, g.random() < 0.7
            if skip:
                continue                                    # ところどころ空き
            fallen = not cured and fall
            grave(cv, x + dx, y + dy, OFFERINGS[off] if cured else None, fallen, tall)
            if col < 2 and not fallen and sotoba:
                cv.rect(x + dx + 4, y + dy - 1, x + dx + 4, y + dy + 4, SOTOBA)   # 卒塔婆
    shrine_frame(cv, phase)
    return cv


def riverbank_top(cured):
    """川べりの右の帯（左の向きで描き、あとで反転する）。手すりのすぐ内側が河川敷の草地と桜並木。
    外側に細い小川。撒く前は枯れた桜、撒いたあとは満開。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    g = rnd("riverbank")
    td_ground(cv, phase, "riverbank")
    # 小川（おまけ）
    pal = RIVER[phase]
    cv.rect(16, 0, 23, TH - 1, pal["base"])
    for y in range(0, TH, 16):
        cv.rect(18, y + 5, 19, y + 5, pal["streak"])
    for x in (15, 24):
        for y in range(0, TH, 2):
            cv.put(x, y, BANK_STONE)
    # 土手の石段（周期 48）
    for y0 in range(20, TH, 48):
        for k in range(4):
            cv.rect(44, y0 + k * 2, 54, y0 + k * 2, STEP)
    # 桜並木（x 47 あたり、周期 32）
    for i, cy in enumerate(range(6, TH, 32)):
        cx, cy, r = 48 + g.randint(-1, 1), cy + g.randint(-3, 3), g.choice((4, 5, 5))
        petals = [(g.randint(-8, 8), g.randint(-8, 8)) for _ in range(g.randint(3, 6))]
        if cured:
            pts = blob(cv, cx, cy, r, SAKURA["base"], SAKURA["hi"], None, rnd("sakura", cx, cy))
            shadow_of(cv, pts)
            for fx, fy in petals:                           # 散った花びら
                if fx * fx + fy * fy > (r + 1) ** 2:
                    cv.put(cx + fx, cy + fy, SAKURA["hi"])
        else:
            td_tree(cv, cx, cy, r, False)
    # ベンチ（撒いたあとは、そばに自転車）
    td_bench(cv, 30, 60)
    if cured:
        cv.rect(30, 52, 35, 52, METAL)                      # 自転車
        cv.put(30, 51, METAL)
        cv.put(35, 51, METAL)
    river_frame(cv)
    return cv


def tankyard_top(cured):
    """研究所のそばの右の帯（左の向きで描き、あとで反転する）。フェンスのすぐ内側がタンクと搬入のトラック。
    撒く前はさびたトラックと、黄色の危険の帯のタンク。撒いたあとは、緑の木箱を積んだトラック。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    td_fill(cv, 0, 63, LOT)
    for y in range(0, TH, 8):                               # 駐車場の白線（おまけ）
        cv.rect(1, y, 8, y, LOT_LINE)
    # 倉庫の屋根（おまけ。波板の筋）
    cv.rect(12, 0, 33, TH - 1, LAB_EDGE)
    for x in range(13, 33, 2):
        cv.rect(x, 0, x, TH - 1, LAB_ROOF)
    # タンク（フェンスのすぐ内側、周期 48）
    for ty in (14, 62):
        pts = set()
        for y in range(ty - 6, ty + 7):
            for x in range(38, 51):
                dx, dy = x - 44, y - ty
                if dx * dx + dy * dy <= 40:
                    cv.put(x, y, TANK["hi"] if dx + dy < -3 else TANK["base"])
                    pts.add((x, y))
        shadow_of(cv, pts)
        for x in range(39, 50, 3):                          # 危険の帯／撒いたあとは緑の印
            cv.put(x, ty, HAZARD if not cured else CRATE_GREEN)
        for y in range(ty + 7, ty + 20):                    # 管
            cv.put(36, y, METAL)
    # 搬入のトラック（y 34〜46）
    cv.rect(39, 34, 49, 37, TRUCK_CAB[phase])
    cv.rect(39, 38, 49, 46, TRUCK_BOX[phase])
    shadow_of(cv, {(x, y) for x in range(39, 50) for y in range(34, 47)})
    if cured:
        for x in range(40, 49, 3):
            cv.rect(x, 40, x + 1, 41, CRATE_GREEN)
            cv.rect(x, 43, x + 1, 44, CRATE_GREEN)
    else:
        cv.put(42, 40, (110, 80, 60, 255))                  # さび
        cv.put(46, 44, (110, 80, 60, 255))
    lab_frame(cv, phase, cured, 84)
    return cv


# ---- 小さな駅（上から） ----
# 額縁は線路（左右で同じ）。左はホームと駅舎、右は引き込み線に止まった電車と信号。
# 踏切（y CROSS_Y〜）は額縁の一部として左右の同じ高さに描く。なので駅は右の絵を半周期ずらさない。
BALLAST = (66, 64, 64, 255)
BALLAST_DOT = (78, 76, 74, 255)
SLEEPER = (58, 48, 42, 255)
RAIL = {"before": (88, 76, 70, 255), "after": (128, 130, 142, 255)}   # 撒く前はさびている
PLATFORM = (78, 78, 86, 255)
PLATFORM_JOINT = (68, 68, 76, 255)
PLATFORM_EDGE = (140, 140, 144, 255)
TACTILE = {"before": (110, 100, 60, 255), "after": (196, 172, 82, 255)}
CANOPY = (58, 62, 76, 255)
CANOPY_EDGE = (46, 48, 60, 255)
STATION_ROOF = {"a": (84, 64, 58, 255), "b": (70, 52, 48, 255)}
NAMEBOARD = {"before": (92, 94, 100, 255), "after": (226, 228, 220, 255)}
NAMEBOARD_TEXT = (60, 64, 80, 255)
TRAIN = {"before": {"base": (84, 88, 96, 255), "line": (70, 74, 82, 255), "rust": (100, 70, 56, 255)},
         "after": {"base": (128, 134, 146, 255), "line": (64, 112, 96, 255), "rust": None}}
TRAIN_SPILL = (88, 82, 60, 255)
GATE_RED = (170, 60, 54, 255)
GATE_WHITE = (196, 196, 190, 255)
CROSS_Y = 82              # 踏切の道の上の端（幅 10）
CROSS_H = 10


def td_track(cv, x0, phase, sleepers=True):
    """1 本の線路（x0〜x0+9）。砂利・まくら木（周期 4）・2 本のレール。"""
    td_fill(cv, x0, x0 + 9, BALLAST, BALLAST_DOT, 4)
    if sleepers:
        for y in range(0, TH, 4):
            cv.rect(x0 + 1, y, x0 + 8, y + 1, SLEEPER)
    for y in range(TH):
        cv.put(x0 + 2, y, RAIL[phase])
        cv.put(x0 + 7, y, RAIL[phase])


def crossing_road(cv, x0, x1):
    """踏切の道（横向き、y CROSS_Y〜）。中央の点線。"""
    cv.rect(x0, CROSS_Y, x1, CROSS_Y + CROSS_H - 1, ROAD)
    for x in range(x0, x1 + 1, 8):
        cv.rect(x + 1, CROSS_Y + CROSS_H // 2, x + 4, CROSS_Y + CROSS_H // 2, ROAD_LINE)


def station_frame(cv, phase, cured):
    """額縁（左右で同じ）：線路（x 53〜62）と、その外の柵（x 63）、踏切。
    踏切は撒く前は遮断機が下りたままで、警報灯が 1 つだけ赤く点いている。撒いたあとは遮断機が上がり、街灯が点く。"""
    td_track(cv, 53, phase)
    for y in range(0, TH, 2):
        cv.put(63, y, FENCE_SHADE)
    crossing_road(cv, 52, 63)
    for y in range(CROSS_Y, CROSS_Y + CROSS_H):             # 道の上のレール
        cv.put(55, y, RAIL[phase])
        cv.put(60, y, RAIL[phase])
    # 遮断機（線路の手前、x 51）
    cv.rect(51, CROSS_Y - 2, 51, CROSS_Y - 1, POLE)
    if cured:
        cv.put(51, CROSS_Y - 3, GATE_RED)                   # 上がった竿の根もと
        td_lamp(cv, 50, CROSS_Y + CROSS_H + 2, True)
    else:
        for k, y in enumerate(range(CROSS_Y, CROSS_Y + CROSS_H)):
            cv.put(51, y, GATE_RED if (k // 2) % 2 == 0 else GATE_WHITE)
        glow_dot(cv, 50, CROSS_Y - 2, WARN["before"], WARN_GLOW["before"], 1)


def station_top(cured):
    """駅の左の帯（右の端がフィールド側）。外から順に、道路・駅舎の屋根と自転車置き場・ホーム（屋根・ベンチ・駅名標）・線路。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    g = rnd("station")
    td_ground(cv, phase, "station")
    td_road(cv)
    crossing_road(cv, 0, 52)
    # ホーム（x 38〜52、y 0〜CROSS_Y-5 の長さ。両端はスロープ）
    top, bottom = 2, CROSS_Y - 5
    cv.rect(38, top, 52, bottom, PLATFORM)
    for y in range(top, bottom, 6):
        cv.rect(38, y, 49, y, PLATFORM_JOINT)
    cv.rect(52, top, 52, bottom, PLATFORM_EDGE)
    cv.rect(50, top, 50, bottom, TACTILE[phase])
    for y in (top - 1, bottom + 1):                         # スロープ
        cv.rect(40, y, 50, y, PLATFORM_JOINT)
    # ホームの屋根（真ん中のあたり）
    c0, c1 = 22 + g.randint(-2, 2), 54 + g.randint(-2, 2)
    cv.rect(39, c0, 47, c1, CANOPY)
    for y in range(c0, c1 + 1, 3):
        cv.rect(39, y, 47, y, CANOPY_EDGE)
    shadow_of(cv, {(x, y) for x in range(39, 48) for y in range(c0, c1 + 1)}, 1, 1)
    # ベンチ（屋根の下は暗くて見えないので、外に）と駅名標
    td_bench(cv, 40, c1 + 5)
    td_bench(cv, 40, top + 6)
    ny = c1 + 12
    cv.rect(44, ny, 48, ny + 2, NAMEBOARD[phase])
    if cured:
        cv.rect(45, ny + 1, 47, ny + 1, NAMEBOARD_TEXT)
        glow_dot(cv, 49, c0 - 3, LAMP_GLOW_HI, LAMP_GLOW, 2)
    else:
        cv.put(46, ny + 1, NAMEBOARD_TEXT)
    # 駅舎の屋根（x 14〜34）。撒いたあとは改札のあたりに明かり。
    r0, r1 = 26, 62
    for y in range(r0, r1 + 1):
        cv.rect(14, y, 34, y, STATION_ROOF["a"] if (y - r0) % 3 else STATION_ROOF["b"])
    cv.rect(24, r0, 24, r1, STATION_ROOF["b"])              # 棟
    shadow_of(cv, {(x, y) for x in range(14, 35) for y in range(r0, r1 + 1)})
    cv.rect(35, 40, 37, 48, PLATFORM)                       # ホームへの通路
    if cured:
        glow_dot(cv, 36, 44, WIN_LIT, LAMP_GLOW, 2)
    # 自転車置き場（駅舎の上）。撒く前は 1 台だけ倒れている。
    if cured:
        for k in range(5):
            cv.rect(16 + k * 3, 12, 16 + k * 3, 17, METAL)
    else:
        cv.rect(20, 14, 25, 14, METAL)
        cv.put(20, 13, METAL)
        cv.put(25, 15, METAL)
    station_frame(cv, phase, cured)
    return cv


def trackside_top(cured):
    """駅の右の帯（左の向きで描き、あとで反転する）。線路のすぐ内側が引き込み線で、電車が 1 両止まっている。
    撒く前は屋根がさびて、信号は赤。撒いたあとは窓の明かりが砂利にこぼれ、信号は緑。外側は草地と木。"""
    phase = "after" if cured else "before"
    cv = Canvas(TW, TH)
    g = rnd("trackside")
    td_ground(cv, phase, "trackside")
    td_tree_row(cv, 8, cured, "trackside")
    crossing_road(cv, 0, 39)
    # 引き込み線（x 40〜49）は踏切の手前で止まる（車止め）
    td_track(cv, 40, phase)
    cv.rect(40, CROSS_Y - 4, 49, CROSS_Y - 1, GRASS[phase])
    cv.rect(41, CROSS_Y - 5, 48, CROSS_Y - 5, GATE_RED)     # 車止め
    # 電車（x 41〜48、長さ 44）
    pal = TRAIN[phase]
    t0 = 10 + g.randint(-2, 2)
    t1 = t0 + 44
    if cured:
        for y in range(t0 + 2, t1 - 1, 4):                  # 窓の明かりが砂利にこぼれる
            cv.rect(39, y, 39, y + 1, TRAIN_SPILL)
            cv.rect(50, y, 50, y + 1, TRAIN_SPILL)
    cv.rect(41, t0, 48, t1, pal["base"])
    cv.rect(41, t0, 48, t0, pal["line"])
    cv.rect(41, t1, 48, t1, pal["line"])
    cv.rect(44, t0 + 1, 45, t1 - 1, pal["line"])            # 屋根の筋
    for y in (t0 + 10, t1 - 12):                            # 屋根の上の冷房
        cv.rect(42, y, 47, y + 3, AC_UNIT)
    cv.rect(43, t0 + 20, 46, t0 + 21, METAL)                # パンタグラフ
    if pal["rust"]:
        for _ in range(10):
            cv.put(g.randint(41, 48), g.randint(t0 + 1, t1 - 1), pal["rust"])
    shadow_of(cv, {(x, y) for x in range(41, 49) for y in range(t0, t1 + 1)}, 1, 1)
    # 信号（引き込み線と本線のあいだ、x 51）
    sy = 64
    cv.rect(51, sy, 51, sy + 3, POLE)
    glow_dot(cv, 51, sy, WARN[phase], WARN_GLOW[phase], 1)
    station_frame(cv, phase, cured)
    return cv


def _flipped(fn):
    def make(cured):
        cv = fn(cured)
        cv.flip()
        return cv
    return make


def _left(fn):
    return lambda cured: fn(cured, 0)


def _right(fn):
    def make(cured):
        cv = fn(cured, 1)
        cv.flip()
        return cv
    return make


PLACES = {
    "residential": (residential_left, residential_right),
}

TOP_PLACES = {
    "residential_top": (residential_top_left, residential_top_right),
    "park_top": (park_top_left, park_top_right),
    "station_top": (station_top, _flipped(trackside_top)),
    "shop_top": (_left(shop_top), lambda cured: shift_half(_right(shop_top)(cured))),
    "river_top": (_left(river_top), _flipped(riverbank_top)),
    "shrine_top": (_left(shrine_top), _flipped(cemetery_top)),
    "lab_top": (_left(lab_top), _flipped(tankyard_top)),
    "hideout_top": (_left(hideout_top), _right(hideout_top)),
}


# 上から見た町の、地面の色（元の色 → その場所の色）。描き終わった絵の、その色の点だけを書き出すときに置き換える。
# 描くときの色（GRASS など）は場所どうしで同じなので、そのままだと、ぱっと見ではどこも同じに見える。
# 撒く前はくすませる。床（SO_FieldScenery の floorBefore / floorAfter）より暗くして、フィールドより目立たせない。
GROUND_TINT = {
    "residential_top": {
        "before": {GRASS["before"]: (58, 61, 56), GRASS_DOT["before"]: (68, 70, 64),
                   HEDGE["before"]["base"]: (62, 72, 60), HEDGE["before"]["hi"]: (74, 84, 70)},
        "after": {GRASS["after"]: (46, 74, 50), GRASS_DOT["after"]: (56, 88, 58),
                  HEDGE["after"]["base"]: (52, 90, 60), HEDGE["after"]["hi"]: (68, 110, 76)}},
    "park_top": {
        "before": {GRASS["before"]: (78, 69, 50), GRASS_DOT["before"]: (90, 80, 58)},
        "after": {GRASS["after"]: (70, 84, 46), GRASS_DOT["after"]: (84, 100, 56)}},
    "station_top": {
        "before": {GRASS["before"]: (62, 66, 72), GRASS_DOT["before"]: (72, 76, 82)},
        "after": {GRASS["after"]: (58, 74, 70), GRASS_DOT["after"]: (70, 88, 82)}},
    "shop_top": {
        "before": {PAVE: (82, 70, 66)},
        "after": {PAVE: (98, 78, 66)}},
    "river_top": {
        "before": {RIVER["before"]["base"]: (42, 64, 68),
                   GRASS["before"]: (54, 66, 60), GRASS_DOT["before"]: (64, 78, 70)},
        "after": {RIVER["after"]["base"]: (52, 92, 128),
                  GRASS["after"]: (48, 82, 66), GRASS_DOT["after"]: (60, 96, 78)}},
    "shrine_top": {
        "before": {GROUND_SHRINE["before"]: (64, 56, 68), GROUND_SHRINE_DOT["before"]: (76, 66, 80)},
        "after": {GROUND_SHRINE["after"]: (76, 60, 76), GROUND_SHRINE_DOT["after"]: (90, 72, 90)}},
    "lab_top": {
        "before": {LOT: (42, 48, 62), LAB_ROOF: (70, 78, 96)},
        "after": {LOT: (40, 60, 58), LAB_ROOF: (70, 92, 86)}},
}


def tint_ground(img, name, phase):
    """絵の地面の色を、GROUND_TINT の場所ごとの色に置き換える。"""
    table = GROUND_TINT.get(name, {}).get(phase)
    if not table:
        return img
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            new = table.get(px[x, y])
            if new is not None:
                px[x, y] = new + (255,)
    return img


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)
    out_dir = os.path.join(root, "Assets/Texture/Field/Scenery")
    os.makedirs(out_dir, exist_ok=True)

    rows = []
    for name, (left_fn, right_fn) in PLACES.items():
        for cured in (False, True):
            phase = "after" if cured else "before"
            left = left_fn(cured).img
            right = right_fn(cured).img
            left.save(os.path.join(out_dir, f"scenery_{name}_left_{phase}.png"))
            right.save(os.path.join(out_dir, f"scenery_{name}_right_{phase}.png"))
            rows.append((left, right))

    # 確認用：帯の暗い色の上に、左の絵・フィールドの幅の空き・右の絵を並べ、8 倍に拡大する。
    scale, gap = 8, 40
    sheet = Image.new("RGBA", ((W * 2 + gap) * scale, H * len(rows) * scale + (len(rows) - 1) * 8),
                      (38, 38, 40, 255))
    for i, (left, right) in enumerate(rows):
        y = i * (H * scale + 8)
        sheet.alpha_composite(left.resize((W * scale, H * scale), Image.NEAREST), (0, y))
        field = Image.new("RGBA", (gap * scale, H * scale), (120, 120, 124, 255))
        sheet.alpha_composite(field, (W * scale, y))
        sheet.alpha_composite(right.resize((W * scale, H * scale), Image.NEAREST), ((W + gap) * scale, y))
    sheet.save(os.path.join(here, "_preview_scenery.png"))

    # 上から見下ろした町：左右と前後を書き出し、縦に 2 回くり返した確認用の一覧を作る。
    tops = []
    for name, (left_fn, right_fn) in TOP_PLACES.items():
        for cured in (False, True):
            phase = "after" if cured else "before"
            left = tint_ground(left_fn(cured).img, name, phase)
            right = tint_ground(right_fn(cured).img, name, phase)
            left.save(os.path.join(out_dir, f"scenery_{name}_left_{phase}.png"))
            right.save(os.path.join(out_dir, f"scenery_{name}_right_{phase}.png"))
            tops.append((left, right))
    scale, gap, reps = 4, 40, 2
    col = TW * 2 + gap
    sheet = Image.new("RGBA", (col * len(tops) * scale + (len(tops) - 1) * 16, TH * reps * scale), (38, 38, 40, 255))
    for i, (left, right) in enumerate(tops):
        x = i * (col * scale + 16)
        for r in range(reps):
            y = r * TH * scale
            sheet.alpha_composite(left.resize((TW * scale, TH * scale), Image.NEAREST), (x, y))
            sheet.alpha_composite(Image.new("RGBA", (gap * scale, TH * scale), (120, 120, 124, 255)), (x + TW * scale, y))
            sheet.alpha_composite(right.resize((TW * scale, TH * scale), Image.NEAREST), (x + (TW + gap) * scale, y))
    sheet.save(os.path.join(here, "_preview_scenery_top.png"))


if __name__ == "__main__":
    main()
