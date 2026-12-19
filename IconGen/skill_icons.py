"""スキルツリーのアイコン（32x32、色つき・輪郭つきのドット絵）を作る。

使い方：python3 IconGen/skill_icons.py [出力フォルダ] [index ...]
       python3 IconGen/skill_icons.py --balls   … HUD のボールの列の絵を Assets/Texture/icon/ball に書き出す
  出力フォルダの既定は Assets/Texture/icon/skillTree。index を省くと全部作る。
  確認用に 8 倍に拡大した一覧 _preview.png も同じフォルダの外（IconGen/）に出す。

描き方のルール
  - 輪郭は最後にまとめて付ける（色を塗ったピクセルの外側 1 ドット）。軌跡など輪郭のいらないものは NO_OUTLINE で塗る。
  - 光は左上から。影は右下。
  - 「＋」のつくスキルは、右下に緑の「＋」バッジを付ける。
"""
import math
import os
import sys
from PIL import Image

W = H = 32
CLEAR = (0, 0, 0, 0)

OUT = (34, 32, 52, 255)
HI = (255, 255, 255, 255)

BALL = {"base": (236, 240, 250, 255), "shade": (150, 160, 190, 255), "deep": (96, 104, 140, 255)}
SPARK = {"base": (255, 196, 64, 255), "hi": (255, 240, 170, 255), "shade": (255, 196, 64, 255)}
SPARK_HOT = {"base": (255, 120, 60, 255), "hi": (255, 214, 120, 255)}
TRAIL = (120, 190, 255, 255)
WAVE = (120, 220, 255, 255)
WAVE_HOT = (255, 150, 220, 255)
BLADE = {"base": (210, 220, 232, 255), "shade": (130, 142, 165, 255), "edge": (255, 255, 255, 255)}
EX = {"base": (220, 170, 255, 255), "shade": (176, 104, 240, 255), "deep": (120, 60, 200, 255), "hi": (240, 210, 255, 255)}
EX_HOT = {"base": (255, 170, 200, 255), "shade": (240, 90, 140, 255), "deep": (180, 40, 96, 255), "hi": (255, 215, 230, 255)}
CRIT = {"base": (255, 84, 84, 255), "hi": (255, 180, 170, 255), "deep": (190, 40, 56, 255)}
SPEED = (110, 232, 210, 255)
GHOST = {"base": (120, 190, 210, 255), "shade": (90, 150, 180, 255), "deep": (70, 120, 160, 255)}
GHOST_FAR = {"base": (80, 130, 160, 255), "shade": (70, 110, 145, 255), "deep": (60, 96, 130, 255)}
GOLD = {"base": (255, 206, 72, 255), "hi": (255, 244, 180, 255), "shade": (214, 140, 40, 255), "deep": (160, 92, 30, 255)}
GEM = (240, 70, 110, 255)
BLOCK = {"base": (120, 200, 140, 255), "hi": (190, 240, 190, 255), "shade": (70, 150, 110, 255), "deep": (46, 104, 84, 255)}
HP_FULL = (110, 230, 110, 255)
HP_LOW = (250, 70, 70, 255)
HP_EMPTY = (70, 66, 90, 255)
SPARK_J = {"base": (255, 196, 64, 255), "hi": (255, 240, 170, 255), "deep": (230, 140, 40, 255)}
PATH = (150, 170, 210, 255)
CURSOR = {"base": (255, 222, 90, 255), "shade": (226, 160, 50, 255)}
# ボムボール（pf_Ball_Bomb の mat_BallBomb / SpriteBombBall シェーダーの色）
BOMB_BODY = (255, 107, 20)      # _Color
BOMB_EDGE = (115, 20, 5)        # _EdgeColor
BOMB_RIM = (63, 11, 3, 255)     # _EdgeColor × 0.55（縁取り）
BOMB_CORE = (255, 242, 191, 255)  # _CoreColor
BOMB_RING = (255, 217, 77, 255)   # _RingColor
EXPLO = {"base": (255, 140, 50, 255), "deep": (220, 80, 40, 255), "hi": (255, 200, 90, 255)}
EXPLO_CORE = {"base": (255, 226, 110, 255), "deep": (255, 190, 70, 255), "hi": (255, 250, 210, 255)}
# レーザーボール（pf_Ball_Laser / pf_Ball_LaserRow の mat_BallLaser / SpriteLaserBall シェーダーの色）
LASER_BODY = (64, 230, 255)     # _Color
LASER_EDGE = (13, 51, 217)      # _EdgeColor
LASER_CORE = (242, 255, 255, 255)  # _CoreColor
# クロスレーザーボール（pf_Ball_LaserCross の mat_BallLaser_Cross、光線は pf_LaserBeamCross の色）
CROSS_BODY = (161, 77, 188)     # _Color
CROSS_EDGE = (120, 30, 160)     # _EdgeColor は (177, 13, 217) だが、縁を少し暗くして玉の丸みを出す
CROSS_CORE = (185, 0, 100, 255)   # _CoreColor
CROSS_BEAM = (255, 32, 244)       # mat_LaserBeamCross の _Color
CROSS_BEAM_CORE = (255, 210, 250)
CROSS_BEAM_EDGE = (150, 10, 150)
# オービットボール（pf_Ball_Orbit の mat_BallOrbit / SpriteOrbitBall シェーダーの色）
ORBIT_BODY = (255, 184, 46)       # _Color
ORBIT_EDGE = (140, 51, 5)         # _EdgeColor
ORBIT_CORE = (255, 245, 184, 255)   # _CoreColor
ORBIT_MOON = (255, 250, 219, 255)   # _MoonColor
ORBIT_TRACK = (190, 146, 62, 255)   # _TrackColor (1, 0.8, 0.32) を _TrackAlpha 0.55 で暗い地に重ねた色
ORBIT_TRACK_HI = (255, 204, 82, 255)  # _TrackColor そのまま（威力のアイコンで光らせるとき）
# ポイズンボール（pf_Ball_Poison の mat_BallPoison / SpritePoisonBall シェーダーの色）
POISON_BODY = (77, 184, 61)       # _Color
POISON_CORE = (158, 242, 107)     # _CoreColor
POISON_EDGE = (15, 61, 20)        # _EdgeColor
POISON_BUBBLE = (219, 255, 189, 255)  # _BubbleColor
# 毒の沼（pf_PoisonPool：暗い緑の円に、明るい緑の縁）
POOL_FILL = (34, 82, 46, 255)
POOL_EDGE = (84, 200, 84, 255)
POOL_BUBBLE = (70, 150, 76, 255)
# ヘビーボール（pf_Ball_Heavy の mat_BallHeavy / SpriteHeavyBall シェーダーの色）
HEAVY_BODY = (66, 71, 84, 255)        # _Color
HEAVY_MID = (38, 40, 48, 255)         # 地と影の中間
HEAVY_SHADOW = (18, 18, 23, 255)      # _ShadowColor
HEAVY_EDGE = (5, 5, 8, 255)           # _EdgeColor
HEAVY_HI = (199, 214, 242, 255)       # _HighlightColor
HEAVY_RIMLIGHT = (77, 87, 112, 255)   # _RimColor
HEAVY_BAND = (25, 25, 31, 255)        # _BandColor
HEAVY_RIVET = (153, 166, 191, 255)    # _RivetColor
HEAVY_OUTLINE = (158, 173, 204, 255)  # _OutlineColor
# 資源 A（icon_resource_AA_cell の赤いリング）
CELL = {"base": (238, 58, 20, 255), "hi": (255, 140, 100, 255), "deep": (170, 34, 12, 255)}
MAGNET = {"base": (232, 64, 72, 255), "hi": (255, 150, 150, 255), "deep": (160, 30, 46, 255)}
MAGNET_TIP = {"base": (214, 222, 236, 255), "deep": (150, 160, 182, 255)}
FIELD = (150, 200, 255, 255)
# ゾンビブロック（pf_Block_Square / Regen / Armor を描き出した見た目）
ZB_NORMAL = {"fill": (160, 182, 150, 255), "alt": (148, 170, 140, 255), "border": (80, 190, 80, 255), "eye": (230, 240, 100, 255)}
ZB_REGEN = {"fill": (140, 180, 192, 255), "alt": (128, 168, 180, 255), "border": (40, 140, 230, 255), "eye": (230, 240, 100, 255)}
ZB_ARMOR = {"fill": (204, 164, 116, 255), "alt": (192, 152, 104, 255), "border": (112, 70, 12, 255), "eye": (240, 110, 90, 255)}
ZB_MOUTH = (24, 8, 10, 255)
# 資源 B（icon_resource_BB_seed の青い種）と C（icon_resource_CC_shell の黄色い貝）
SEED = {"base": (24, 120, 240, 255), "hi": (120, 190, 255, 255), "deep": (14, 76, 180, 255)}
SHELL = {"base": (244, 204, 20, 255), "hi": (255, 240, 140, 255), "deep": (196, 150, 10, 255)}
DEADLINE = (240, 70, 70, 255)
PLUS = (100, 220, 110, 255)
PLUS_HI = (200, 255, 190, 255)


class Canvas:
    def __init__(self):
        self.img = Image.new("RGBA", (W, H), CLEAR)
        self.px = self.img.load()
        self.no_outline = set()

    def put(self, x, y, c, outline=True):
        if 0 <= x < W and 0 <= y < H:
            self.px[x, y] = c
            if outline:
                self.no_outline.discard((x, y))
            else:
                self.no_outline.add((x, y))

    def filled(self, x, y):
        return 0 <= x < W and 0 <= y < H and self.px[x, y][3] > 0

    def outline(self):
        src = [(x, y) for y in range(H) for x in range(W)
               if self.px[x, y][3] > 0 and (x, y) not in self.no_outline and self.px[x, y] != OUT]
        for x, y in src:
            for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + ox, y + oy
                if 0 <= nx < W and 0 <= ny < H and self.px[nx, ny][3] == 0:
                    self.px[nx, ny] = OUT


# ---- 部品 ----
def ball(cv, cx, cy, r, pal=BALL, highlight=True, rim=False):
    """左上から光の当たった球。輪郭はふつう最後の outline で付く。
    rim=True なら球の一番外側を輪郭色で塗る（ほかの部品と重なるとき用）。"""
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            if dx * dx + dy * dy <= r * r:
                light = (-dx - dy) / r
                c = pal["deep"] if light < -0.75 else pal["shade"] if light < -0.15 else pal["base"]
                if rim and dx * dx + dy * dy > (r - 1.0) ** 2:
                    c = OUT
                cv.put(x, y, c)
    if highlight:
        hx, hy = int(cx - r * 0.5), int(cy - r * 0.55)
        for ox, oy in ((0, 0), (1, 0), (0, 1), (-1, 1), (-1, 2), (2, -1)):
            if r < 6 and (ox, oy) in ((-1, 2), (2, -1)):
                continue
            cv.put(hx + ox, hy + oy, HI)


def trails(cv, lines, color=TRAIL):
    """左下へ伸びる斜めの軌跡。lines は (x0, y0, 長さ)。"""
    for x0, y0, n in lines:
        for i in range(n):
            cv.put(x0 + i, y0 - i, color, outline=False)


def burst(cv, sx, sy, rays, pal=SPARK):
    """星形の衝撃。rays は ((dx, dy), 長さ)。"""
    for (dx, dy), n in rays:
        for i in range(1, n + 1):
            cv.put(sx + dx * i, sy + dy * i, pal["hi"] if i == 1 else pal["base"])
    for ox in (-1, 0, 1):
        for oy in (-1, 0, 1):
            cv.put(sx + ox, sy + oy, pal["hi"])


def arc(cv, cx, cy, r, a0, a1, color, width=1.0):
    """中心 cx,cy、半径 r の円弧（角度は度、0 が右、反時計回り、y は下向き）。"""
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if abs(d - r) <= width / 2:
                a = math.degrees(math.atan2(-dy, dx)) % 360
                lo, hi = a0 % 360, a1 % 360
                inside = lo <= a <= hi if lo <= hi else (a >= lo or a <= hi)
                if inside:
                    cv.put(x, y, color, outline=False)


def plus_badge(cv, x=26, y=26):
    """右下の「＋」バッジ（中心 x,y、腕の長さ 2）。"""
    for i in range(-2, 3):
        cv.put(x + i, y, PLUS)
        cv.put(x, y + i, PLUS)
    cv.put(x, y, PLUS_HI)
    cv.put(x - 1, y, PLUS_HI)
    cv.put(x, y - 1, PLUS_HI)


def up_arrow(cv, x, y, pal):
    """上向きの太い矢印。x,y は先端。"""
    for row in range(4):
        for col in range(-row, row + 1):
            cv.put(x + col, y + row, pal["hi"] if col <= 0 else pal["base"])
    for row in range(4, 8):
        for col in (-1, 0, 1):
            cv.put(x + col, y + row, pal["hi"] if col < 0 else pal["base"])


def sparkle(cv, x, y, pal, small=False):
    """4 方向のきらめき。"""
    n = 1 if small else 2
    for i in range(1, n + 1):
        for ox, oy in ((i, 0), (-i, 0), (0, i), (0, -i)):
            cv.put(x + ox, y + oy, pal["shade"] if i == n and not small else pal["hi"])
    cv.put(x, y, HI)


def reticle(cv, cx, cy, r, pal=CRIT):
    """照準。輪と、内側へ向かう 4 本の目盛りと、中心の点。"""
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if abs(d - r) <= 0.6:
                cv.put(x, y, pal["base"])
    ix, iy = int(cx), int(cy)
    n = int(r) + 2
    for i in range(int(r * 0.45), n + 1):
        for ox, oy in ((i, 0), (-i, 0), (0, i), (0, -i)):
            cv.put(ix + ox, iy + oy, pal["base"])
    cv.put(ix, iy, pal["hi"])


def jag_burst(cv, cx, cy, outer, inner, points, pal=CRIT, bang=True):
    """ギザギザの衝撃（塗りつぶし）。bang=True なら中に「！」。"""
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            a = (math.atan2(dy, dx) + math.pi / 2) % (2 * math.pi)
            t = (a / (2 * math.pi) * points) % 1.0
            edge = inner + (outer - inner) * (1.0 - abs(t * 2 - 1))
            if d <= edge:
                light = (-dx - dy) / max(d, 0.01)
                c = pal["deep"] if light < -0.4 and d > inner * 0.8 else pal["base"]
                cv.put(x, y, c)
    if bang:
        ix, iy = int(cx), int(cy)
        for yy in range(iy - 4, iy + 1):
            cv.put(ix, yy, HI)
            cv.put(ix - 1, yy, HI)
        cv.put(ix, iy + 2, HI)
        cv.put(ix - 1, iy + 2, HI)


def speed_lines(cv, lines, color=SPEED):
    """水平のスピード線。lines は (x0, y, 長さ)。輪郭なし。"""
    for x0, y, n in lines:
        for i in range(n):
            cv.put(x0 + i, y, color, outline=False)


def crown(cv, x0, y0, w=15, h=11, pal=GOLD, crack=False):
    """ボスの印の王冠。x0,y0 は左上。3 つのとがりと、帯に宝石。"""
    band = 4
    body = h - band
    peaks = (0, w // 2, w - 1)
    for y in range(h):
        for x in range(w):
            if y >= body:
                c = pal["shade"] if y == h - 1 else pal["base"]
            else:
                # とがり：各とがりからの距離が、上ほど狭い三角になる
                k = (body - y) / body
                if min(abs(x - p) for p in peaks) > (1 - k) * (w / 4) + 0.5:
                    continue
                c = pal["hi"] if x < w // 2 - 1 and y > 1 else pal["base"] if x < w - 3 else pal["shade"]
            cv.put(x0 + x, y0 + y, c)
    for p in peaks:
        cv.put(x0 + p, y0 - 1, pal["hi"])
    gy = y0 + body + 1
    for gx in (x0 + 3, x0 + w // 2, x0 + w - 4):
        cv.put(gx, gy, GEM)
        cv.put(gx, gy + 1, GEM)
    if crack:
        # 右上から左下へ走るひび
        pts = [(w - 4, 2), (w - 5, 3), (w - 5, 4), (w - 6, 5), (w - 7, 6), (w - 7, 7), (w - 8, 8), (w - 9, 9), (w - 9, 10)]
        for px_, py_ in pts:
            cv.put(x0 + px_, y0 + py_, OUT)


def block(cv, x0, y0, w, h, pal=BLOCK, crack=0):
    """ブロック（四角）。crack はひびの量（0〜2）。輪郭は最後の outline で付く。"""
    for y in range(h):
        for x in range(w):
            if x == 0 or y == 0:
                c = pal["hi"]
            elif x == w - 1 or y == h - 1:
                c = pal["deep"]
            elif x >= w - 3 or y >= h - 3:
                c = pal["shade"]
            else:
                c = pal["base"]
            cv.put(x0 + x, y0 + y, c)
    if crack >= 1:
        for x, y in ((w - 4, 1), (w - 5, 2), (w - 5, 3), (w - 6, 4), (w - 7, 5), (w - 7, 6), (w - 8, 7)):
            cv.put(x0 + x, y0 + y, OUT)
    if crack >= 2:
        for x, y in ((1, h - 4), (2, h - 5), (3, h - 5), (4, h - 6), (5, h - 7), (2, h - 3)):
            cv.put(x0 + x, y0 + y, OUT)
        for x, y in ((w - 8, 8), (w - 9, 9), (w - 9, 10)):
            cv.put(x0 + x, y0 + y, OUT)


def hp_bar(cv, x0, y0, w, ratio, color):
    """HP バー（高さ 2）。ratio は 0〜1。輪郭は outline で付く。"""
    fill = round((w - 0) * ratio)
    for y in range(2):
        for x in range(w):
            cv.put(x0 + x, y0 + y, color if x < fill else HP_EMPTY)


def path(cv, pts, color=PATH, step=2):
    """点線の道すじ。pts を順に結ぶ。輪郭なし。"""
    k = 0
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(n):
            if k % step == 0:
                cv.put(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), color, outline=False)
            k += 1


# ---- アイコン ----
STAR8 = [((0, -1), 5), ((1, 0), 5), ((1, -1), 4), ((-1, 0), 2), ((0, 1), 2), ((-1, -1), 3), ((1, 1), 3)]


def icon_1000(cv):
    """球威（攻撃力 +1）：ボールが右上へ飛んで当たる。"""
    ball(cv, 13.5, 18.5, 7.5)
    trails(cv, [(2, 26, 4), (5, 29, 4), (0, 22, 3)])
    burst(cv, 23, 8, STAR8)


def icon_1001(cv):
    """球威＋（攻撃力 +3）：衝撃が大きく、赤くなる。"""
    ball(cv, 12.5, 19.5, 7.5)
    trails(cv, [(1, 27, 4), (4, 30, 4), (0, 23, 2)])
    burst(cv, 22, 9, [((0, -1), 6), ((1, 0), 6), ((1, -1), 5), ((-1, -1), 4), ((1, 1), 4),
                      ((-1, 0), 3), ((0, 1), 3), ((-1, 1), 2)], SPARK_HOT)
    plus_badge(cv)


def icon_1002(cv):
    """増幅（攻撃力 +6）：ボールから力の輪が広がる。"""
    ball(cv, 15.5, 16.5, 6.5)
    arc(cv, 15.5, 16.5, 10.0, 20, 70, WAVE)
    arc(cv, 15.5, 16.5, 10.0, 200, 250, WAVE)
    arc(cv, 15.5, 16.5, 13.5, 30, 60, WAVE)
    arc(cv, 15.5, 16.5, 13.5, 210, 240, WAVE)
    arc(cv, 15.5, 16.5, 10.0, 110, 160, WAVE)
    arc(cv, 15.5, 16.5, 10.0, 290, 340, WAVE)


def icon_1003(cv):
    """増幅＋（攻撃力 +25）：輪が増えて、色が熱くなる。"""
    ball(cv, 14.5, 15.5, 6.5)
    for a0, a1 in ((15, 75), (105, 165), (195, 255), (285, 345)):
        arc(cv, 14.5, 15.5, 9.5, a0, a1, WAVE_HOT)
    for a0, a1 in ((25, 65), (115, 155), (205, 245), (295, 335)):
        arc(cv, 14.5, 15.5, 13.0, a0, a1, WAVE_HOT)
    plus_badge(cv)


def icon_1004(cv):
    """刃（攻撃力 +100）：刃のついた丸のこボール。"""
    cx, cy = 15.5, 16.5
    teeth = 8
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            a = math.atan2(dy, dx) % (2 * math.pi)
            t = (a / (2 * math.pi) * teeth) % 1.0
            edge = 9.0 + 4.5 * (1.0 - t)   # のこぎりの歯（片側が切り立つ）
            if 9.0 <= d <= edge:
                light = (-dx - dy) / d
                c = BLADE["edge"] if t > 0.8 and d > 10.5 else BLADE["shade"] if light < -0.2 else BLADE["base"]
                cv.put(x, y, c)
    ball(cv, cx, cy, 9.5, rim=True)


def icon_1005(cv):
    """EXパワー（攻撃力 ×+10%）：紫に光るボールと上向きの矢印。"""
    ball(cv, 12.5, 18.5, 7.5, EX)
    up_arrow(cv, 25, 4, SPARK)
    sparkle(cv, 5, 6, EX)
    sparkle(cv, 21, 27, EX, small=True)


def icon_1006(cv):
    """EXパワー（2 つめ、×+10%）：赤く光るボールと 2 本の矢印。"""
    ball(cv, 11.5, 19.5, 7.5, EX_HOT)
    up_arrow(cv, 22, 6, SPARK)
    up_arrow(cv, 28, 3, SPARK_HOT)
    sparkle(cv, 4, 7, EX_HOT)
    sparkle(cv, 21, 28, EX_HOT, small=True)


def icon_1010(cv):
    """クリティカル（率 +5%）：ボールの上に赤い照準。"""
    ball(cv, 12.5, 19.5, 7.5)
    reticle(cv, 22.5, 9.5, 5.5)


def icon_1011(cv):
    """クリティカル＋（率 +10%）：照準が大きく 2 重になる。"""
    ball(cv, 11.5, 20.5, 7.5)
    reticle(cv, 21.5, 9.5, 7.0)
    for y in range(H):
        for x in range(W):
            if abs(math.hypot(x + 0.5 - 21.5, y + 0.5 - 9.5) - 3.5) <= 0.5:
                cv.put(x, y, CRIT["base"])
    cv.put(21, 9, CRIT["hi"])
    plus_badge(cv)


def icon_1020(cv):
    """クリティカル威力（倍率 +25%）：ボールに「！」入りの赤い衝撃。"""
    ball(cv, 11.5, 20.5, 7.5)
    jag_burst(cv, 22.5, 9.5, 8.5, 4.5, 8)


def icon_1021(cv):
    """クリティカル威力＋（倍率 +50%）：衝撃が大きく、とげが増える。"""
    ball(cv, 9.5, 22.5, 7.5)
    jag_burst(cv, 21.5, 10.5, 10.0, 5.5, 10)
    plus_badge(cv)


def icon_1030(cv):
    """球速（+10%）：右へ走るボールと水平のスピード線。"""
    speed_lines(cv, [(1, 12, 7), (3, 16, 9), (0, 20, 8), (4, 24, 5)])
    ball(cv, 19.5, 17.5, 7.5)


def icon_1031(cv):
    """超球速（+20%）：残像が 1 つ付き、線が長くなる。"""
    speed_lines(cv, [(0, 9, 8), (2, 13, 6), (0, 17, 5), (1, 21, 6), (0, 25, 9)])
    ball(cv, 15.5, 16.5, 7.0, GHOST, highlight=False)
    ball(cv, 21.5, 16.5, 7.5, rim=True)


def icon_1032(cv):
    """超球速＋（+30%）：残像が 2 つになり、「＋」つき。"""
    speed_lines(cv, [(0, 7, 6), (0, 11, 4), (0, 19, 3), (0, 23, 5)])
    ball(cv, 11.5, 14.5, 6.5, GHOST_FAR, highlight=False)
    ball(cv, 16.5, 14.5, 7.0, GHOST, highlight=False, rim=True)
    ball(cv, 22.5, 14.5, 7.5, rim=True)
    plus_badge(cv)


def icon_1040(cv):
    """ボス特攻（ボスへの攻撃力 +30%）：ボスの王冠へボールが飛ぶ。"""
    crown(cv, 15, 4, 15, 11)
    trails(cv, [(1, 29, 3), (4, 31, 3)])
    ball(cv, 11.5, 20.5, 7.5)


def icon_1041(cv):
    """ボス殺し（ボスへの攻撃力 +50%）：王冠が左右に割れ、かけらが飛ぶ。"""
    part = Canvas()
    crown(part, 0, 1, 15, 11)
    cut = 7   # この列から右を割れた側にする
    for y in range(H):
        for x in range(W):
            c = part.px[x, y]
            if c[3] == 0:
                continue
            # ジグザグの割れ目：行ごとに 1 列ずれる
            edge = cut + (1 if y % 4 in (1, 2) else 0)
            if x < edge:
                cv.put(13 + x, 5 + y, c)          # 左の半分は左下へ
            else:
                cv.put(17 + x, 2 + y, c)          # 右の半分は右上へ
    # 割れ目から飛ぶかけら
    for x, y, c in ((22, 1, GOLD["hi"]), (23, 3, GOLD["base"]), (22, 17, GOLD["shade"])):
        cv.put(x, y, c)
    trails(cv, [(1, 29, 3), (4, 31, 3)])
    ball(cv, 11.5, 21.5, 7.5)


def icon_1050(cv):
    """連撃：ボールが下から上へ跳ね上がり、当たるたびに光が大きくなる。"""
    path(cv, [(14, 31), (4, 23), (23, 14), (17, 10)])
    sparkle(cv, 4, 23, SPARK, small=True)
    sparkle(cv, 23, 14, SPARK)
    ball(cv, 13.5, 7.5, 6.5)


def icon_1051(cv):
    """連撃＋：跳ねる回数が増え、最後の光が赤くなり、「＋」つき。"""
    path(cv, [(18, 31), (4, 25), (24, 18), (5, 11), (12, 8)])
    sparkle(cv, 4, 25, SPARK, small=True)
    sparkle(cv, 24, 18, SPARK)
    burst(cv, 5, 11, [((0, -1), 3), ((-1, 0), 3), ((0, 1), 3), ((-1, -1), 3), ((-1, 1), 2), ((1, -1), 2), ((1, 1), 2)], SPARK_HOT)
    ball(cv, 19.5, 7.5, 6.5)
    plus_badge(cv, 28, 28)


def icon_1060(cv):
    """先制：満タンの HP バーのブロックへ、ボールが当たる。"""
    hp_bar(cv, 15, 2, 15, 1.0, HP_FULL)
    block(cv, 16, 7, 13, 13)
    ball(cv, 10.5, 22.5, 7.5)
    sparkle(cv, 16, 18, SPARK)


def icon_1061(cv):
    """先制撃破：満タンのブロックが、一撃で大きく砕ける。"""
    hp_bar(cv, 15, 2, 15, 1.0, HP_FULL)
    block(cv, 16, 7, 13, 13, crack=2)
    ball(cv, 10.5, 22.5, 7.5)
    jag_burst(cv, 17.5, 18.5, 5.5, 3.0, 8, pal=SPARK_J, bang=False)


def icon_1062(cv):
    """止め：HP がほとんどないブロック（ひび入り）へ、ボールが当たる。"""
    hp_bar(cv, 15, 2, 15, 0.2, HP_LOW)
    block(cv, 16, 7, 13, 13, crack=1)
    ball(cv, 10.5, 22.5, 7.5)
    sparkle(cv, 16, 18, SPARK)


def icon_1063(cv):
    """止め撃破：HP の尽きたブロックが、ばらばらに砕け散る。"""
    hp_bar(cv, 15, 2, 15, 0.07, HP_LOW)
    block(cv, 17, 7, 6, 6)
    block(cv, 24, 6, 6, 6)
    block(cv, 25, 14, 5, 5)
    block(cv, 19, 16, 4, 4)
    ball(cv, 10.5, 22.5, 7.5)
    sparkle(cv, 22, 13, SPARK)


def ball_pile(cv, rows, r, x_center, y_bottom):
    """ボールを積んだ山。rows は下の段から並べた各段の個数（例：[3, 2, 1]）。"""
    d = r * 2 - 1
    for k, n in enumerate(rows):
        cy = y_bottom - r - k * (d - 1.5)
        x0 = x_center - (n - 1) * d / 2
        for j in range(n):
            ball(cv, x0 + j * d, cy, r, rim=True)


def icon_1070(cv):
    """全弾（全部回収してから撃つと攻撃力 +25%）：3 つ積んだボールと衝撃。"""
    ball_pile(cv, [2, 1], 5.5, 11.0, 31.0)
    burst(cv, 23, 8, STAR8)


def icon_1071(cv):
    """全弾＋（+50%）：6 つ積んだボールと赤い衝撃、「＋」つき。"""
    ball_pile(cv, [3, 2, 1], 4.5, 12.5, 31.0)
    burst(cv, 23, 8, [((0, -1), 6), ((1, 0), 6), ((1, -1), 5), ((-1, -1), 4), ((1, 1), 4),
                      ((-1, 0), 3), ((0, 1), 3), ((-1, 1), 2)], SPARK_HOT)
    plus_badge(cv, 27, 27)


CURSOR_ART = [
    "1",
    "11",
    "121",
    "1221",
    "12221",
    "122221",
    "1222221",
    "12222221",
    "122222221",
    "1222221111",
    "12211221",
    "121 1221",
    "11   1221",
    "      1221",
    "       11",
]


def cursor(cv, x0, y0, pal=CURSOR):
    """マウスカーソルの矢印。x0,y0 は先端。輪郭は絵に含める。"""
    for y, row in enumerate(CURSOR_ART):
        for x, ch in enumerate(row):
            if ch == "1":
                cv.put(x0 + x, y0 + y, OUT)
            elif ch == "2":
                cv.put(x0 + x, y0 + y, pal["shade"] if x >= y - 3 and x > 3 else pal["base"])


def icon_1080(cv):
    """キャッチ：上から落ちてくるボールに、カーソルが触れる。"""
    for x0, y0, n in ((9, 0, 4), (13, 0, 6), (17, 0, 4)):
        for i in range(n):
            cv.put(x0, y0 + i, TRAIL, outline=False)
    ball(cv, 13.5, 12.5, 7.5)
    sparkle(cv, 26, 15, SPARK, small=True)
    cursor(cv, 19, 16)


def icon_1100(cv):
    """増弾（ノーマルボール +1）：ボールの横に、新しいボールがもう 1 つ出る。"""
    ball(cv, 10.5, 20.5, 7.5)
    ball(cv, 22.5, 10.5, 6.5)
    sparkle(cv, 27, 23, SPARK)
    sparkle(cv, 14, 4, SPARK, small=True)
    sparkle(cv, 30, 2, SPARK, small=True)


def bomb_ball(cv, cx, cy, r, ring=0.74, ember_rate=16, seed=0):
    """ボムボール（ゲームの pf_Ball_Bomb の見た目に合わせる）。
    中心のオレンジから縁の暗い赤へのグラデーション、暗い縁取り、ひし形のクリーム色の芯、
    外寄りの黄色の輪（半径の ring 倍）、散らばる火の粉（ember_rate %）、外側のうっすらした光。
    縁取りがあるので outline はかけない。"""
    def mix(t):
        t = min(1.0, max(0.0, round(t * 4) / 4))   # 4 段に区切ってドット絵らしくする
        return tuple(round(BOMB_BODY[i] * (1 - t) + BOMB_EDGE[i] * t) for i in range(3)) + (255,)
    core = max(1.5, r * 0.42)
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d <= r:
                if d > r - 1.0:
                    c = BOMB_RIM
                elif abs(dx) + abs(dy) <= core:
                    c = BOMB_CORE
                elif ring and abs(d - r * ring) <= 0.6:
                    c = BOMB_RING
                elif ((x * 73856093) ^ (y * 19349663) ^ (seed * 83492791)) % 100 < ember_rate and d < r - 1.5:
                    c = BOMB_CORE   # 火の粉
                else:
                    c = mix((d / r) ** 2.2)   # 中ほどまでオレンジを保ち、縁で急に暗くする
                cv.put(x, y, c, outline=False)
            elif d <= r + 1.0:
                cv.put(x, y, BOMB_BODY + (90,), outline=False)   # 外の光


def laser_ball(cv, cx, cy, r, streak_phase=0.35, rim=False, horizontal=False,
               body=None, edge=None, core=None, core_ratio=0.17, x_shape=False):
    """縦レーザーのボール（ゲームの pf_Ball_Laser の見た目に合わせる）。
    中央を縦に貫く白い芯、芯から離れるほど水色から青へ、明るい横の帯が流れる。
    rim=True なら一番外側を輪郭色で塗る（後ろの光線やボールと重なっても黒枠が残る）。
    horizontal=True なら横レーザー（芯が横に貫く）。
    body・edge・core・core_ratio を渡すと、同じシェーダーを使うほかのボール（クロスなど）になる。
    x_shape=True なら帯を×の形（±45 度の 2 本）にする（シェーダーの _Cross と同じ）。"""
    body = body or LASER_BODY
    edge = edge or LASER_EDGE
    core = core or LASER_CORE
    core_w = max(1.0, r * core_ratio)
    period = r * 1.15
    def mix(t):
        t = min(1.0, max(0.0, round(t * 4) / 4))
        return tuple(round(body[i] * (1 - t) + edge[i] * t) for i in range(3)) + (255,)
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            if dx * dx + dy * dy > r * r:
                continue
            if x_shape:
                # 近いほうの斜めの線までの距離と、その線に沿った位置
                d1, d2 = abs(dx - dy), abs(dx + dy)
                axial = min(d1, d2) * 0.70710678
                along = (dx + dy if d1 < d2 else dx - dy) * 0.70710678
            else:
                axial = abs(dy) if horizontal else abs(dx)
                along = dx if horizontal else dy
            if rim and dx * dx + dy * dy > (r - 1.0) ** 2:
                c = OUT
            elif axial <= core_w:
                c = core
            else:
                t = (axial - core_w) / max(r - core_w, 0.01)
                c = mix(t)
                if streak_phase is not None and ((along / period + streak_phase) % 1.0) < 0.16 and t < 0.8:
                    # 流れる帯：その場の色に芯の色を 1/3 まぜる（中央を避け、十字に見えないようにする）
                    c = tuple((c[i] * 2 + core[i]) // 3 for i in range(3)) + (255,)
            cv.put(x, y, c)


def laser_beam(cv, x, y0, y1, width=1, alpha=255):
    """縦のレーザー光線。中央が白、両脇が水色、外が青。輪郭なし。"""
    for y in range(min(y0, y1), max(y0, y1) + 1):
        for ox in range(-width - 1, width + 2):
            a = abs(ox)
            if a < width:
                c = LASER_CORE[:3]
            elif a == width:
                c = LASER_BODY
            else:
                c = LASER_EDGE
            cv.put(x + ox, y, c + (alpha,), outline=False)


def cross_ball(cv, cx, cy, r, rim=False):
    """クロスレーザーのボール（ゲームの pf_Ball_LaserCross の見た目に合わせる）。
    紫の玉に、マゼンタの×の帯（mat_BallLaser_Cross の _Cross = 1、_CoreWidth 0.12 / _Radius 0.72）。"""
    # 流れる帯は、×と重なると散らかって見えるので描かない（ゲームでも _FlowSpeed 0 で止まっている）
    laser_ball(cv, cx, cy, r, streak_phase=None, rim=rim,
               body=CROSS_BODY, edge=CROSS_EDGE, core=CROSS_CORE, core_ratio=0.14, x_shape=True)


def diag_beam(cv, cx, cy, slope, width=1):
    """斜め 45 度のクロスの光線。点 cx,cy を通る。slope は 1（＼）か -1（／）。輪郭なし。"""
    for y in range(H):
        for x in range(W):
            # 光線からの距離（ドット単位、斜めなので √2 で割る）
            d = abs((x - cx) - slope * (y - cy)) / math.sqrt(2)
            if d <= width * 0.75:
                c = CROSS_BEAM_CORE
            elif d <= width * 0.75 + 0.75:
                c = CROSS_BEAM
            elif d <= width * 0.75 + 1.45:
                c = CROSS_BEAM_EDGE
            else:
                continue
            cv.put(x, y, c + (255,), outline=False)


def orbit_ball(cv, cx, cy, R, moons=3, phase=-60.0, rim=False, bright=False, moon_scale=1.0):
    """オービットボール（ゲームの pf_Ball_Orbit の見た目に合わせる）。R は軌道の半径。
    中の玉（半径 0.55R）：オレンジから縁の茶色へ、クリーム色のひし形の芯。
    軌道の輪と、輪の上の衛星（moons 個、phase 度から等間隔）。
    rim=True なら玉の一番外側を輪郭色で塗る（後ろのものと重なっても黒枠が残る）。
    bright=True なら軌道を太く明るくする。"""
    r = R * 0.55
    core = r * 0.42
    # 軌道の輪
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if abs(d - R) <= (1.0 if bright else 0.5):
                cv.put(x, y, ORBIT_TRACK_HI if bright else ORBIT_TRACK, outline=False)
    # 中の玉
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d > r:
                continue
            if rim and d > r - 1.0:
                c = OUT
            elif abs(dx) + abs(dy) <= core:
                c = ORBIT_CORE
            else:
                t = min(1.0, max(0.0, round(((d - core * 0.7) / max(r - core * 0.7, 0.01)) * 3) / 3))
                c = tuple(round(ORBIT_BODY[i] * (1 - t) + ORBIT_EDGE[i] * t) for i in range(3)) + (255,)
            cv.put(x, y, c)
    # 衛星
    mr = max(1.6, R * 0.17) * moon_scale
    for k in range(moons):
        a = math.radians(phase + 360.0 * k / moons)
        mx, my = cx + math.cos(a) * R, cy + math.sin(a) * R
        for y in range(H):
            for x in range(W):
                d = math.hypot(x + 0.5 - mx, y + 0.5 - my)
                if d <= mr:
                    # 衛星は小さいので黒枠で塗らない（輪郭は最後の outline で付く）
                    cv.put(x, y, ORBIT_CORE if d <= mr * 0.45 else ORBIT_MOON)


def bubble(cv, x, y, br, color=POISON_BUBBLE, shine=True):
    """泡の輪（半径 br）。shine なら左上に白い光の点。br が 1 以下なら小さい十字の泡。"""
    if br <= 1:
        for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            cv.put(x + ox, y + oy, color, outline=False)
        return
    for yy in range(H):
        for xx in range(W):
            if abs(math.hypot(xx - x, yy - y) - br) <= 0.5:
                cv.put(xx, yy, color, outline=False)
    if shine:
        cv.put(x - int(br * 0.5), y - int(br * 0.5), HI, outline=False)


def poison_ball(cv, cx, cy, r, rim=False, bubbles=None):
    """ポイズンボール（ゲームの pf_Ball_Poison の見た目に合わせる）。
    左上寄りの明るい芯から、緑、縁の暗い緑へ。中に泡の輪がいくつか浮く。
    bubbles は (中心からの x 割合, y 割合, 泡の半径) の並び。"""
    ccx, ccy = cx - r * 0.25, cy - r * 0.25   # 芯は左上寄り
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if d > r:
                continue
            if (rim and d > r - 1.0) or d > r - 1.0 and not rim:
                c = POISON_EDGE + (255,)
            else:
                t = math.hypot(x + 0.5 - ccx, y + 0.5 - ccy) / (r * 1.2)
                t = min(1.0, max(0.0, round(t * 4) / 4))
                if t <= 0.25:
                    c = POISON_CORE + (255,)
                elif t >= 1.0:
                    c = tuple(round(POISON_BODY[i] * 0.5 + POISON_EDGE[i] * 0.5) for i in range(3)) + (255,)
                else:
                    k = (t - 0.25) / 0.75
                    c = tuple(round(POISON_BODY[i] * (1 - k * 0.6) + POISON_EDGE[i] * k * 0.6) for i in range(3)) + (255,)
            cv.put(x, y, c)
    if bubbles is None:
        bubbles = ((-0.3, -0.05, 0.22), (0.35, -0.15, 0.17), (0.05, 0.4, 0.08))
    for bx, by, bs in bubbles:
        bubble(cv, int(cx + bx * r), int(cy + by * r), max(1, round(bs * r)))


def pool(cv, cx, cy, rx, ry, bubbles=((-0.35, 0.0, 2), (0.3, -0.1, 1))):
    """毒の沼（横に長い楕円）。暗い緑に、明るい緑の縁、薄い泡。"""
    for y in range(H):
        for x in range(W):
            dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            e = dx * dx + dy * dy
            if e <= 1.0:
                inner = ((x + 0.5 - cx) / max(rx - 1, 0.5)) ** 2 + ((y + 0.5 - cy) / max(ry - 1, 0.5)) ** 2
                cv.put(x, y, POOL_EDGE if inner > 1.0 else POOL_FILL)
    for bx, by, bs in bubbles:
        bubble(cv, int(cx + bx * rx), int(cy + by * ry), bs, POOL_BUBBLE, shine=False)


def heavy_ball(cv, cx, cy, r):
    """ヘビーボール（ゲームの pf_Ball_Heavy の見た目に合わせる）。
    暗い鉄の玉：左上からの光で 3 段の陰、左上に青白い照り、右下の縁に照り返し、
    少し傾いた暗い帯と鋲、黒い縁、その外を明るい青灰色の線で 1 ドット囲む。
    一番外が明るい線なので、後ろのものと重なっても輪郭が残る（outline はかけない）。"""
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d > r + 1.0:
                continue
            if d > r:
                c = HEAVY_OUTLINE                      # 外の線
            elif d > r - 1.0:
                c = HEAVY_EDGE                         # 黒い縁
            else:
                light = (-dx - dy) / r
                if light < -0.7 and d > r - 2.2:
                    c = HEAVY_RIMLIGHT                 # 右下の照り返し
                elif light > 0.25:
                    c = HEAVY_BODY
                elif light > -0.35:
                    c = HEAVY_MID
                else:
                    c = HEAVY_SHADOW
                # 少し傾いた帯（右上がり）
                band = dy - 0.35 * dx - r * 0.3
                if abs(band) <= max(1.0, r * 0.14):
                    c = HEAVY_BAND
            cv.put(x, y, c, outline=False)
    # 帯の上の鋲
    n = 3 if r < 9 else 4
    for k in range(n):
        t = (k + 0.5) / n * 2 - 1                      # -1〜1
        rx = cx + t * r * 0.75
        ry = cy + r * 0.3 + 0.35 * (rx - cx)
        if math.hypot(rx - cx, ry - cy) < r - 2:
            cv.put(int(rx), int(ry), HEAVY_RIVET, outline=False)
    # 照り（左上の小さい四角）
    hx, hy = int(cx - r * 0.45), int(cy - r * 0.5)
    hw = max(1, round(r * 0.25))
    for oy in range(max(1, hw - 1)):
        for ox in range(hw):
            cv.put(hx + ox, hy + oy, HEAVY_HI, outline=False)


def cell(cv, cx, cy, r=3.6):
    """資源 A の赤いリング（真ん中に穴）。左上が明るく、右下が暗い。"""
    hole = max(1.0, r * 0.42)   # 中心は整数の座標に置くと、とげのない左右対称の輪になる
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if hole < d <= r:
                light = (-dx - dy) / max(d, 0.01)
                c = CELL["hi"] if light > 0.6 and d > r - 1.2 else CELL["deep"] if light < -0.6 else CELL["base"]
                cv.put(x, y, c)


def magnet(cv, cx, cy, R=7.0, w=3.0, leg=6, up=False):
    """U 字の磁石。cx,cy は弧の中心。R は外の半径、w は太さ、leg は脚の長さ。脚の先は銀色。
    up=False なら下向きに開く（∩）、up=True なら上向きに開く（U）。"""
    r_in = R - w
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            if up:
                dy = -dy   # 上下を入れかえて同じ式で描く
            d = math.hypot(dx, dy)
            on_arc = dy <= 0 and r_in < d <= R
            on_leg = 0 < dy <= leg and r_in < abs(dx) <= R
            if not (on_arc or on_leg):
                continue
            if on_leg and dy > leg - 2.5:
                c = MAGNET_TIP["deep"] if dx > 0 else MAGNET_TIP["base"]
            else:
                light = -dx - dy
                c = MAGNET["hi"] if (on_arc and d > R - 1.2 and light > R * 0.6) else MAGNET["deep"] if dx > r_in else MAGNET["base"]
            cv.put(x, y, c)


def zombie_block(cv, x0, y0, n, pal=ZB_NORMAL, emblem=False, eye=None):
    """ゾンビブロック（n×n）。色つきの枠、まだらの地、目 2 つと口。emblem=True なら中央に青い種（再生ブロック）。"""
    for y in range(n):
        for x in range(n):
            if x == 0 or y == 0 or x == n - 1 or y == n - 1:
                c = pal["border"]
            else:
                c = pal["alt"] if ((x // 2) + (y // 2) * 3) % 4 == 0 else pal["fill"]
            cv.put(x0 + x, y0 + y, c)
    e = eye or max(1, n // 8)              # 目の大きさ
    ey = y0 + n // 2 + (0 if emblem else -1)
    for ox in range(e):
        for oy in range(e):
            inset = 2 if n >= 7 else 1   # 小さいブロックは目を外へ寄せて 2 つに見せる
            cv.put(x0 + inset + ox, ey + oy, pal["eye"])
            cv.put(x0 + n - inset - e + ox, ey + oy, pal["eye"])
    my = y0 + n - 3 - (1 if n >= 12 else 0)
    for x in range(x0 + n // 2 - n // 5, x0 + n // 2 + n // 5 + 1):
        cv.put(x, my, ZB_MOUTH)
    if emblem:
        seed(cv, x0 + n / 2, y0 + n * 0.36, max(2.0, n * 0.16))


def seed(cv, cx, cy, r):
    """資源 B の青い種（上がとがったしずく形）。cx,cy は丸い部分の中心。"""
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            # 下は円、上は先へ向かって細くなる
            if dy >= 0:
                inside = dx * dx + dy * dy <= r * r
            else:
                inside = abs(dx) <= r * (1 + dy / (r * 2.0)) and dy >= -r * 2.0
            if inside:
                c = SEED["hi"] if dx < -r * 0.3 and dy < r * 0.2 else SEED["deep"] if dx > r * 0.45 else SEED["base"]
                cv.put(x, y, c)


def shell(cv, cx, cy, r):
    """資源 C の黄色い貝（icon_resource_CC_shell の形）。
    背の高い丸い殻と、その下に 1 ドットのすき間をあけた三日月形の殻。すき間は両端で上へ反る。"""
    # すき間と下の殻は、中心の下 c の点を中心にした大きな円の帯で作る。
    # 真ん中で dy = 1.6、両端（|dx| = 0.95r）で dy = -0.4 を通るように c を決める
    c = (0.9025 * r * r - 2.4) / 4
    gap_in, gap_out = c + 0.6, c + 1.6
    lip_out = gap_out + max(1.5, r * 0.25)
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            ld = math.hypot(dx, dy + c)
            top = (dx / r) ** 2 + (dy / (r * 1.05)) ** 2 <= 1.0 and ld <= gap_in
            lip = abs(dx) <= r * 0.95 and gap_out <= ld <= lip_out and dy > -r * 0.3
            if top:
                col = SHELL["hi"] if dx < -r * 0.3 and dy < -r * 0.35 else SHELL["deep"] if ld > gap_in - 1.0 else SHELL["base"]
                cv.put(x, y, col)
            elif lip:
                cv.put(x, y, SHELL["base"])


def explosion(cv, cx, cy, outer):
    """爆発：オレンジのギザギザの中に、黄色の芯。"""
    jag_burst(cv, cx, cy, outer, outer * 0.6, 9, pal=EXPLO, bang=False)
    jag_burst(cv, cx, cy, outer * 0.55, outer * 0.35, 7, pal=EXPLO_CORE, bang=False)


def icon_2000(cv):
    """ボムボール（解放）：ボムボールを真ん中に大きく。"""
    bomb_ball(cv, 16.0, 16.0, 13.0)


def icon_2001(cv):
    """爆風の発生（発生率 +10%）：ボムボールの周りで、小さな爆風があちこちで起きる。"""
    explosion(cv, 23.5, 7.5, 6.5)
    explosion(cv, 7.5, 6.5, 4.5)
    explosion(cv, 26.5, 24.5, 4.5)
    bomb_ball(cv, 13.5, 19.5, 9.0)


def icon_2002(cv):
    """爆風の威力：ボムボールの後ろで、大きな爆発が 1 つ。"""
    explosion(cv, 19.5, 12.5, 12.0)
    bomb_ball(cv, 10.5, 21.5, 8.0)


def icon_2003(cv):
    """ボム＋1（ボムの数 +1）：ボムボールの横に、もう 1 つボムボールが出る。"""
    bomb_ball(cv, 21.5, 10.5, 7.5, seed=1)
    bomb_ball(cv, 10.5, 21.5, 8.5)
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def icon_2010(cv):
    """レーザーボール（解放）：縦レーザーのボールを真ん中に大きく。"""
    laser_ball(cv, 16.0, 16.0, 12.5)


def icon_2011(cv):
    """列の発生（発生率 +10%）：ボールの後ろで、縦の光線が 2 本走る（間隔はわざとそろえない）。"""
    laser_beam(cv, 11, 0, 31, width=1)
    laser_beam(cv, 21, 0, 31, width=0)
    laser_ball(cv, 16.0, 16.0, 9.5, rim=True)


def icon_2012(cv):
    """列の威力：ボールの後ろを、太く明るい縦の光線が 1 本貫く。"""
    laser_beam(cv, 16, 0, 31, width=4)
    laser_ball(cv, 16.0, 16.0, 9.5, rim=True)


def icon_2013(cv):
    """縦レーザー＋1（数 +1）：手前のボールの後ろに、もう 1 つボールが重なる。"""
    # 大きさと位置は 2003（ボム＋1）に合わせる
    laser_ball(cv, 21.5, 10.5, 7.5, streak_phase=0.6)
    laser_ball(cv, 10.5, 21.5, 8.5, rim=True)
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def transposed(fn):
    """縦向きの絵を、左上から右下への対角線で折り返して横向きにする（光の向きは左上のまま）。"""
    def draw(cv):
        tmp = Canvas()
        fn(tmp)
        tmp.outline()
        for y in range(H):
            for x in range(W):
                c = tmp.px[x, y]
                if c[3] > 0:
                    cv.put(y, x, c, outline=False)
    draw.__doc__ = fn.__doc__
    return draw


icon_2020 = transposed(icon_2010)   # 横レーザーボール
icon_2021 = transposed(icon_2011)   # 段の発生
icon_2022 = transposed(icon_2012)   # 段の威力
def icon_2023(cv):
    """横レーザー＋1（数 +1）：2013 と同じ配置で、横レーザーのボール。手前は左下。"""
    laser_ball(cv, 21.5, 10.5, 7.5, streak_phase=0.6, horizontal=True)
    laser_ball(cv, 10.5, 21.5, 8.5, rim=True, horizontal=True)
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def icon_2030(cv):
    """クロスレーザーボール（解放）：クロスのボールを真ん中に大きく。"""
    cross_ball(cv, 16.0, 16.0, 12.5)


def icon_2031(cv):
    """斜めの発生（発生率 +10%）：ボールの後ろで、細い斜めの光線が 2 本走る。"""
    diag_beam(cv, 15, 16, 1, width=0)
    diag_beam(cv, 17, 16, -1, width=1)
    cross_ball(cv, 16.0, 16.0, 9.5, rim=True)


def icon_2032(cv):
    """斜めの威力：ボールの後ろを、太く明るい斜めの光線が 2 本、×の形に貫く。"""
    diag_beam(cv, 16, 16, 1, width=2)
    diag_beam(cv, 16, 16, -1, width=2)
    cross_ball(cv, 16.0, 16.0, 9.5, rim=True)


def icon_2033(cv):
    """クロス＋1（数 +1）：2003 と同じ配置で、手前のボールの後ろにもう 1 つ重なる。"""
    cross_ball(cv, 21.5, 10.5, 7.5)
    cross_ball(cv, 10.5, 21.5, 8.5, rim=True)
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def icon_2060(cv):
    """オービットボール（解放）：軌道と衛星 3 つをつれた玉を真ん中に大きく。"""
    orbit_ball(cv, 16.0, 16.0, 12.5)


def icon_2061(cv):
    """衛星（衛星の数 +1）：衛星が 4 つになり、増えた 1 つがきらめく。"""
    orbit_ball(cv, 16.0, 16.0, 12.5, moons=4, phase=-45.0)
    sparkle(cv, 29, 3, SPARK)


def icon_2062(cv):
    """周回の威力：軌道が太く明るくなり、衛星が大きくなる。"""
    orbit_ball(cv, 16.0, 16.0, 12.0, bright=True, moon_scale=1.4)


def icon_2063(cv):
    """オービット＋1（数 +1）：2003 と同じ配置で、手前のボールの後ろにもう 1 つ重なる。"""
    orbit_ball(cv, 21.5, 10.5, 7.5, phase=-20.0)
    orbit_ball(cv, 10.5, 21.5, 8.5, phase=-80.0, rim=True)
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def icon_2040(cv):
    """ポイズンボール（解放）：泡の浮いたポイズンボールを真ん中に大きく。"""
    poison_ball(cv, 16.0, 16.0, 12.5)


def icon_2041(cv):
    """沼の発生（発生率 +10%）：ボールの後ろに、大きさの違う毒の沼が 2 つ。"""
    pool(cv, 23.5, 25.5, 8.0, 4.5)
    pool(cv, 7.5, 6.5, 6.0, 3.5, bubbles=((0.1, 0.0, 1),))
    poison_ball(cv, 14.5, 15.5, 9.0, rim=True, bubbles=((-0.3, -0.05, 0.25), (0.35, 0.25, 0.12)))


def icon_2042(cv):
    """沼の威力：ボールの後ろに、泡の立つ大きな毒の沼が 1 つ。"""
    pool(cv, 16.0, 23.5, 15.5, 7.5, bubbles=((-0.6, 0.15, 2), (0.65, 0.0, 2), (0.45, 0.55, 1)))
    poison_ball(cv, 16.0, 12.5, 9.0, rim=True, bubbles=((-0.3, -0.05, 0.25), (0.35, 0.25, 0.12)))


def icon_2043(cv):
    """ポイズン＋1（数 +1）：2003 と同じ配置で、手前のボールの後ろにもう 1 つ重なる。"""
    poison_ball(cv, 21.5, 10.5, 7.5, bubbles=((-0.25, 0.0, 0.25), (0.35, 0.3, 0.1)))
    poison_ball(cv, 10.5, 21.5, 8.5, rim=True, bubbles=((-0.3, -0.05, 0.25), (0.35, 0.25, 0.12)))
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def icon_2050(cv):
    """ヘビーボール（解放）：重い鉄の玉を真ん中に大きく。"""
    heavy_ball(cv, 16.0, 16.0, 12.5)


def icon_2051(cv):
    """ヘビーの速さ：鉄の玉の後ろに、長さの違うスピード線。"""
    speed_lines(cv, [(0, 10, 15), (2, 22, 12)])
    heavy_ball(cv, 20.5, 16.0, 10.0)


def icon_2052(cv):
    """ヘビーの威力：鉄の玉が、後ろのブロックを砕いて突き抜ける。"""
    block(cv, 13, 2, 17, 17, crack=2)
    for x, y, w in ((27, 21, 3), (29, 25, 2), (24, 27, 2)):
        block(cv, x, y, w, w)
    heavy_ball(cv, 12.0, 20.0, 10.0)


def icon_2053(cv):
    """ヘビー＋1（数 +1）：2003 と同じ配置で、手前の玉の後ろにもう 1 つ重なる。"""
    heavy_ball(cv, 21.5, 10.5, 7.5)
    heavy_ball(cv, 10.5, 21.5, 8.5)
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def icon_3000(cv):
    """収穫（ブロックが落とす A +1）：資源 A のリングが 2 つ。"""
    cell(cv, 22.0, 10.0, 6.6)
    cell(cv, 10.0, 22.0, 7.6)


def icon_3001(cv):
    """大漁（ブロックが落とす A が確率で 2 倍）：資源 A のリングと、金色の「×2」。"""
    cell(cv, 11.0, 11.0, 8.6)
    # 「×」（5x5）
    for i in range(5):
        cv.put(15 + i, 21 + i, GOLD["base"])
        cv.put(19 - i, 21 + i, GOLD["base"])
    # 「2」（3x5 を 2 倍に）。上の段は明るく、下は影
    two = ["###", "..#", "###", "#..", "###"]
    for row, line in enumerate(two):
        for col, c in enumerate(line):
            if c != "#":
                continue
            color = GOLD["hi"] if row == 0 else GOLD["shade"] if row == 4 else GOLD["base"]
            for sy in range(2):
                for sx in range(2):
                    cv.put(23 + col * 2 + sx, 19 + row * 2 + sy, color)


def magnet_lines(cv, lines):
    """磁石の先からのびる磁力の線。lines は ((x0, y0), (x1, y1)) の並び。"""
    for a, b in lines:
        path(cv, [a, b], FIELD, step=1)


def icon_3002(cv):
    """細胞の収量（落とす A +10%）：資源 A のリングが 3 つと、増えることを表す緑の上向き矢印。"""
    cell(cv, 10.0, 9.0, 6.0)
    cell(cv, 8.0, 24.0, 5.4)
    cell(cv, 20.0, 21.0, 6.0)
    up_arrow(cv, 25, 3, {"hi": PLUS_HI, "base": PLUS})


def icon_3010(cv):
    """磁石（拾える範囲 +20%）：上向きに開いた U 字の磁石と、先からのびる磁力の線。"""
    magnet(cv, 16.0, 19.0, 10.0, 4.0, 8, up=True)
    magnet_lines(cv, [((8, 8), (7, 3)), ((23, 8), (24, 3))])


def icon_3011(cv):
    """磁石＋（拾える範囲 +30%）：磁力の線が増える。「＋」つき。"""
    magnet(cv, 16.0, 19.0, 10.0, 4.0, 8, up=True)
    magnet_lines(cv, [((8, 8), (7, 3)), ((23, 8), (24, 3)),
                      ((5, 9), (1, 5)), ((26, 9), (30, 5)),
                      ((11, 8), (13, 4)), ((20, 8), (18, 4))])
    plus_badge(cv, 28, 28)


def icon_3020(cv):
    """残留（資源がデッドラインに残る）：赤い点線のデッドラインの上に、A が止まっている。"""
    for x in range(0, W, 3):
        cv.put(x, 25, DEADLINE, outline=False)
        cv.put(x + 1, 25, DEADLINE, outline=False)
    cell(cv, 8.0, 19.0, 5.0)
    cell(cv, 23.0, 19.0, 5.0)
    path(cv, [(8, 3), (8, 11)], FIELD)
    path(cv, [(23, 3), (23, 11)], FIELD)


def icon_3050(cv):
    """再生の出現（再生ブロックの出やすさ +1%）：再生ブロックが新しく出てくる。"""
    zombie_block(cv, 17, 3, 12, ZB_REGEN, emblem=True)
    zombie_block(cv, 2, 12, 17, ZB_REGEN, emblem=True)
    sparkle(cv, 15, 5, SPARK, small=True)
    sparkle(cv, 26, 22, SPARK)


def icon_3051(cv):
    """再生の収量（再生ブロックの B +1）：3000 と同じ構図で、資源 B の種が 2 つ。"""
    seed(cv, 22.0, 11.5, 4.4)
    seed(cv, 10.0, 22.5, 5.4)


def icon_3060(cv):
    """壁の出現（壁ブロックの出やすさ +1%）：壁ブロックが新しく出てくる。"""
    zombie_block(cv, 17, 3, 12, ZB_ARMOR)
    zombie_block(cv, 2, 12, 17, ZB_ARMOR)
    sparkle(cv, 15, 5, SPARK, small=True)
    sparkle(cv, 26, 22, SPARK)


def icon_3061(cv):
    """壁の収量（壁ブロックの C +1）：3000 と同じ構図で、資源 C の貝が 2 つ。"""
    shell(cv, 22.0, 9.5, 6.4)
    shell(cv, 10.0, 21.5, 7.4)


# 資源 D（icon_resource_DD_extract の緑のしずく）
DROP = {"base": (12, 229, 58, 255), "hi": (150, 255, 170, 255), "deep": (8, 160, 44, 255)}
FLAG = {"base": (240, 70, 80, 255), "hi": (255, 150, 150, 255), "deep": (170, 36, 52, 255)}
POLE = {"base": (214, 222, 236, 255), "deep": (150, 160, 182, 255)}
STONE = {"base": (150, 156, 176, 255), "hi": (200, 206, 222, 255), "deep": (100, 104, 130, 255)}


def drop(cv, cx, cy, r):
    """資源 D の緑のしずく。cx,cy は丸い部分の中心。"""
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            if dy >= 0:
                inside = dx * dx + dy * dy <= r * r
            else:
                inside = abs(dx) <= r * (1 + dy / (r * 1.9)) and dy >= -r * 1.9
            if inside:
                c = DROP["hi"] if dx < -r * 0.3 and dy < r * 0.2 else DROP["deep"] if dx > r * 0.45 else DROP["base"]
                cv.put(x, y, c)


def h_arrow(cv, x0, x1, y, pal=SPARK, both=True, thick=1):
    """横向きの矢印（太さ 2*thick+1）。both=True なら両側に矢じり。"""
    for x in range(x0 + 3, x1 - 2):
        for t in range(-thick, thick + 1):
            cv.put(x, y + t, pal["hi"] if t < 0 else pal["base"])
    heads = [(x1, 1)] + ([(x0, -1)] if both else [])
    for tip, d in heads:
        for i in range(4):
            for t in range(-i - thick + 1, i + thick):
                cv.put(tip - d * i, y + t, pal["hi"] if t < 0 else pal["base"])


def block_row(cv, n, size, y0, gap=1, eye=None):
    """ゾンビブロックを横に n 個ならべる（全体を真ん中にそろえる）。"""
    total = n * size + (n - 1) * gap
    x = (W - total) // 2
    for i in range(n):
        zombie_block(cv, x, y0, size, eye=eye)
        x += size + gap


def icon_4000(cv):
    """細片（ブロックの列 +1）：横にならんだブロックと、左右へ広がる矢印。"""
    block_row(cv, 3, 9, 5, eye=2)
    h_arrow(cv, 2, 29, 21)


def icon_4001(cv):
    """細片＋：4000 に「＋」を 1 つ。"""
    icon_4000(cv)
    plus_badge(cv, 28, 28)


def icon_4002(cv):
    """細片＋＋：4000 に「＋」を 2 つ。"""
    icon_4000(cv)
    plus_badge(cv, 21, 28)
    plus_badge(cv, 28, 28)


def icon_5000(cv):
    """マイルストーン（タブを開く）：石の道しるべに立てた旗。"""
    # 土台の石
    for y in range(22, 29):
        for x in range(7, 25):
            dx = x + 0.5 - 16
            if abs(dx) <= 9 - max(0, 24 - y) * 1.2:
                c = STONE["hi"] if y <= 23 or dx < -6 else STONE["deep"] if dx > 5 or y >= 27 else STONE["base"]
                cv.put(x, y, c)
    # ポール
    for y in range(3, 23):
        cv.put(11, y, POLE["base"])
        cv.put(12, y, POLE["deep"])
    cv.put(11, 2, GOLD["hi"]); cv.put(12, 2, GOLD["base"])
    # 旗（右へなびく）
    for y in range(4, 15):
        for x in range(13, 27):
            k = x - 13
            wave = round(math.sin(k / 13 * math.pi * 1.2) * 1.5)
            top, bot = 4 + wave, 14 - (k * 4) // 13 + wave
            if top <= y <= bot:
                c = FLAG["hi"] if y == top else FLAG["deep"] if y == bot or y == bot - 1 else FLAG["base"]
                cv.put(x, y, c)
    sparkle(cv, 26, 19, SPARK, small=True)


def v_arrow_down(cv, y0, y1, pal=SPARK):
    """真ん中の下向き矢印（太さ 2）。y1 が先端。"""
    for y in range(y0, y1 - 2):
        cv.put(15, y, pal["hi"]); cv.put(16, y, pal["base"])
    for i, half in enumerate((3, 2, 1)):
        for x in range(16 - half, 16 + half):
            cv.put(x, y1 - 2 + i, pal["hi"] if x < 16 else pal["base"])


def cycle_arrows(cv, cx, cy, R, w, pal=SPARK):
    """円をえがく 2 本の矢印（時計回り）。R は帯の真ん中の半径、w は帯の太さ。"""
    def tri(px, py, pts):
        (x1, y1), (x2, y2), (x3, y3) = pts
        d1 = (px - x2) * (y1 - y2) - (x1 - x2) * (py - y2)
        d2 = (px - x3) * (y2 - y3) - (x2 - x3) * (py - y3)
        d3 = (px - x1) * (y3 - y1) - (x3 - x1) * (py - y1)
        return not ((d1 < 0 or d2 < 0 or d3 < 0) and (d1 > 0 or d2 > 0 or d3 > 0))
    heads = []
    arcs = []
    for start in (200.0, 20.0):           # 角度は画面の上を 0、時計回り
        a0, a1 = start, start + 125.0
        arcs.append((a0, a1))
        t = math.radians(a1)
        ex, ey = cx + R * math.sin(t), cy - R * math.cos(t)       # 帯の終わり
        tx, ty = math.cos(t), math.sin(t)                         # 進む向き
        nx, ny = math.sin(t), -math.cos(t)                        # 外向き
        hw, hl = w * 1.25, w * 1.5
        heads.append(((ex + nx * hw, ey + ny * hw), (ex - nx * hw, ey - ny * hw), (ex + tx * hl, ey + ty * hl)))
    for y in range(H):
        for x in range(W):
            px_, py_ = x + 0.5, y + 0.5
            dx, dy = px_ - cx, py_ - cy
            d = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(dx, -dy)) % 360
            on = abs(d - R) <= w / 2 and any(a0 <= ang <= a1 or a0 <= ang + 360 <= a1 for a0, a1 in arcs)
            on = on or any(tri(px_, py_, h) for h in heads)
            if on:
                light = (-dx - dy) / max(d, 0.01)
                edge = d > R + w / 2 - 1.2           # 帯の外側 1 ドット
                c = pal["hi"] if edge and light > 0.3 else pal["deep"] if edge and light < -0.3 else pal["base"]
                cv.put(x, y, c)


def icon_5001(cv):
    """Convert（タブを開く）：ぐるりと回る 2 本の矢印で「換える」を表す。"""
    cycle_arrows(cv, 16.0, 16.0, 9.5, 4.0, SPARK_J)

# ---- 9000 番台（ワクチン研究所へつづく道。少しあやしい色） ----
MIST = {"base": (190, 176, 230, 255), "hi": (236, 228, 255, 255), "deep": (130, 112, 190, 255)}
SKIN = {"base": (240, 196, 160, 255), "hi": (255, 226, 200, 255), "deep": (200, 150, 120, 255)}
ZSKIN = {"base": (150, 196, 120, 255), "hi": (190, 228, 160, 255), "deep": (100, 150, 90, 255)}
HEART = {"base": (200, 40, 70, 255), "hi": (255, 120, 130, 255), "deep": (130, 20, 50, 255)}
PULSE = (120, 255, 200, 255)
BAR = {"base": (150, 156, 176, 255), "hi": (210, 216, 232, 255), "deep": (96, 100, 124, 255)}
DOOR = {"base": (120, 80, 60, 255), "hi": (160, 112, 80, 255), "deep": (80, 50, 40, 255)}
WALL = {"base": (70, 66, 96, 255), "hi": (96, 92, 124, 255)}
CHEM = {"base": (120, 240, 170, 255), "hi": (210, 255, 225, 255), "deep": (60, 180, 120, 255)}
GLASS = {"base": (200, 230, 245, 255), "hi": (255, 255, 255, 255), "deep": (140, 170, 200, 255)}


def icon_9001(cv):
    """ささやき：ぼんやりした吹き出しに「…」と、遠くから届く音の波。"""
    cx, cy, rx, ry = 13.5, 13.5, 10.5, 7.5
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            inside = (dx / rx) ** 2 + (dy / ry) ** 2 <= 1.0
            tail = 0 <= y - 20 <= 5 and 7 + (y - 20) * 0 <= x <= 11 - (y - 20)
            if inside or tail:
                light = -dx / rx - dy / ry
                c = MIST["hi"] if light > 0.9 else MIST["deep"] if light < -0.9 else MIST["base"]
                cv.put(x, y, c)
    for x in (8, 13, 18):
        cv.put(x, 13, OUT); cv.put(x + 1, 13, OUT); cv.put(x, 14, OUT); cv.put(x + 1, 14, OUT)
    # 遠くのもう 1 つの吹き出し（だれかが呼んでいる）
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - 25.0, y + 0.5 - 24.5
            if (dx / 5.5) ** 2 + (dy / 4.0) ** 2 <= 1.0 or (y in (28, 29) and 27 <= x <= 29 - (y - 28)):
                if not cv.filled(x, y):
                    cv.put(x, y, MIST["deep"])
    for x in (22, 25, 28):
        cv.put(x, 24, MIST["hi"])


def icon_9002(cv):
    """にじむ境界：左は人、右はゾンビの顔。あいだの線が市松模様でにじむ。"""
    cx, cy, r = 16.0, 16.0, 11.5
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            if dx * dx + dy * dy > r * r:
                continue
            k = x - 16                     # 境界からの距離（-3〜2 がにじむ）
            if k < -3:
                zombie = False
            elif k > 2:
                zombie = True
            else:
                zombie = (x + y) % 2 == 0 if k in (-1, 0) else ((x + y) % 4 == 0) if k < -1 else ((x + y) % 4 != 0)
            pal = ZSKIN if zombie else SKIN
            light = (-dx - dy) / r
            c = pal["hi"] if light > 0.75 else pal["deep"] if light < -0.55 else pal["base"]
            cv.put(x, y, c)
    for x, y in ((9, 13), (10, 13), (9, 14), (10, 14)):
        cv.put(x, y, OUT)                  # 人の目
    for x, y in ((21, 13), (22, 13), (21, 14), (22, 14)):
        cv.put(x, y, (230, 240, 100, 255))  # ゾンビの目
    for x in range(12, 20):
        cv.put(x, 21, OUT if x < 16 else ZB_MOUTH)
    cv.put(12, 20, OUT)
    cv.put(19, 22, ZB_MOUTH)


def icon_9003(cv):
    """逆さの脈：心臓に、逆向き（左へ）に走る脈の線。"""
    cx, cy, s = 16.0, 14.0, 9.0
    for y in range(H):
        for x in range(W):
            u = (x + 0.5 - cx) / s
            v = -(y + 0.5 - cy) / s
            if (u * u + v * v - 1) ** 3 - u * u * v ** 3 <= 0:
                light = -u + v
                c = HEART["hi"] if light > 0.9 else HEART["deep"] if light < -0.5 else HEART["base"]
                cv.put(x, y, c)
    pts = [(31, 16), (22, 16), (20, 11), (17, 22), (14, 8), (12, 16), (4, 16)]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(n + 1):
            cv.put(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), PULSE)
    for i in range(1, 4):                  # 左向きの矢じり
        cv.put(3 + i, 16 - i, PULSE); cv.put(3 + i, 16 + i, PULSE)
    cv.put(3, 16, PULSE)


def icon_9004(cv):
    """緑のかけら：道に落ちたガラスのかけら。ほんのり緑色に光っている（黒こげの部屋のわれたびんと同じ緑）。"""
    def tri(pts, c_base, c_hi, c_deep):
        (ax, ay), (bx, by), (qx, qy) = pts
        def side(px, py, x0, y0, x1, y1):
            return (px - x1) * (y0 - y1) - (x0 - x1) * (py - y1)
        for y in range(H):
            for x in range(W):
                px, py = x + 0.5, y + 0.5
                d1 = side(px, py, ax, ay, bx, by)
                d2 = side(px, py, bx, by, qx, qy)
                d3 = side(px, py, qx, qy, ax, ay)
                if (d1 >= 0 and d2 >= 0 and d3 >= 0) or (d1 <= 0 and d2 <= 0 and d3 <= 0):
                    # 左上ほど明るく、右下ほど暗い
                    t = (px - ax) + (py - ay)
                    cv.put(x, y, c_hi if t < 2.5 else c_deep if t > 9 else c_base)
    # 道（暗いアスファルト）と、ひび
    ROAD = {"base": (70, 72, 90, 255), "deep": (52, 54, 70, 255)}
    for y in range(22, 30):
        for x in range(2, 30):
            cv.put(x, y, ROAD["base"] if y < 27 else ROAD["deep"])
    for x, y in ((6, 24), (7, 25), (8, 25), (9, 26), (23, 23), (24, 24), (26, 24)):
        cv.put(x, y, ROAD["deep"])
    # かけらのまわりの、地面にうつる緑の光（輪郭なし）
    glow = (60, 180, 120, 120)
    for x, y in ((5, 21), (6, 20), (21, 21), (28, 21), (12, 21), (17, 21), (19, 26), (27, 26)):
        cv.put(x, y, glow, outline=False)
    # 大きいかけら（ななめに立っている）
    tri(((9, 7), (18, 20), (7, 22)), CHEM["base"], CHEM["hi"], CHEM["deep"])
    # 中くらいのかけら
    tri(((20, 15), (27, 22), (18, 23)), CHEM["base"], CHEM["hi"], CHEM["deep"])
    # 小さいかけら
    tri(((24, 25), (28, 27), (23, 28)), CHEM["base"], CHEM["hi"], CHEM["deep"])
    tri(((12, 25), (15, 26), (11, 27)), CHEM["deep"], CHEM["base"], CHEM["deep"])
    # 光の粒
    for x, y in ((10, 10), (21, 17), (4, 13), (29, 14), (16, 9)):
        cv.put(x, y, CHEM["hi"], outline=False)


def icon_9005(cv):
    """名もない扉：札のない扉が少しだけ開き、すき間から薬品の緑のけむりが出る。"""
    # 枠
    for y in range(4, 30):
        for x in range(7, 23):
            cv.put(x, y, WALL["hi"] if x in (7, 8) or y in (4, 5) else WALL["base"])
    # すき間（緑の光）
    for y in range(6, 30):
        cv.put(20, y, CHEM["hi"]); cv.put(21, y, CHEM["base"])
    # 扉の板（左のちょうつがいから少し開く）
    for y in range(6, 30):
        for x in range(9, 20):
            c = DOOR["hi"] if x == 9 else DOOR["deep"] if x >= 18 else DOOR["base"]
            if x in (11, 17) and 9 <= y <= 26 or y in (9, 17, 26) and 11 <= x <= 17:
                c = DOOR["deep"]
            cv.put(x, y, c)
    # 名札のない白い札
    for x in range(12, 17):
        cv.put(x, 12, (230, 226, 210, 255)); cv.put(x, 13, (200, 196, 180, 255))
    # ドアノブ
    cv.put(17, 19, GOLD["base"]); cv.put(16, 19, GOLD["hi"])
    # けむり
    for x, y in ((24, 20), (25, 19), (26, 17), (25, 15), (26, 13), (27, 11), (24, 25), (26, 24), (27, 22), (28, 20)):
        cv.put(x, y, CHEM["base"], outline=False)
    bubble(cv, 28, 8, 1, color=CHEM["hi"], shine=False)


def icon_9006(cv):
    """ワクチン研究所（タブを開く）：ワクチンの入ったフラスコ。泡がのぼる。"""
    cx = 16.0
    for y in range(4, 30):
        for x in range(W):
            dx = x + 0.5 - cx
            if y <= 12:
                half = 3.0            # 首
            else:
                half = 3.0 + (y - 12) * 0.62
            if abs(dx) > half:
                continue
            liquid = y >= 17
            if y <= 5:
                c = GLASS["hi"] if dx < 0 else GLASS["base"]   # 口のふち
            elif abs(dx) > half - 1.0:
                c = GLASS["hi"] if dx < 0 else GLASS["deep"]
            elif liquid:
                c = CHEM["hi"] if y == 17 else CHEM["deep"] if dx > half - 3 else CHEM["base"]
            else:
                c = (60, 70, 96, 255)  # 空の部分（ガラスの中の暗がり）
            cv.put(x, y, c)
    for x0 in range(12, 21):
        cv.put(x0, 4, GLASS["hi"])
    for x, y, br in ((14, 22, 1), (18, 25, 1)):
        bubble(cv, x, y, br, color=CHEM["hi"], shine=False)


def icon_9007(cv):
    """奥のかぎ（わすれもののタブを開く）：古い金色のかぎ。斜めに置き、持ち手の輪に小さな札が下がる。"""
    cx, cy = 10.5, 10.5
    # 持ち手の輪
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if 3.0 < d <= 6.5:
                c = GOLD["hi"] if x + y < 19 else GOLD["shade"] if x + y > 23 else GOLD["base"]
                cv.put(x, y, c)
    # 軸（左上から右下へ）
    for t in range(0, 15):
        x, y = 14 + t, 14 + t
        if x >= W - 2 or y >= H - 2:
            break
        cv.put(x, y, GOLD["base"]); cv.put(x + 1, y, GOLD["shade"]); cv.put(x, y + 1, GOLD["hi"])
    # かぎの歯（軸の先から左下へ出る）
    for x, y in ((23, 25), (22, 26), (24, 26), (26, 28), (25, 29), (27, 29)):
        cv.put(x, y, GOLD["deep"])
    # 札（白い紙。字は無い）
    for y in range(17, 25):
        for x in range(3, 9):
            cv.put(x, y, (230, 226, 210, 255) if y < 24 else (200, 196, 180, 255))
    cv.put(6, 15, BAR["base"]); cv.put(6, 16, BAR["base"])
    for x, y in ((16, 14), (15, 10)):
        cv.put(x, y, CHEM["hi"])
    sparkle(cv, 27, 9, SPARK)
    cv.put(11, 19, GLASS["hi"]); cv.put(11, 20, GLASS["hi"])



# ---- 9990・9991（結末の選択。LevelDesign/TrueStory.md の 11 章）：目を閉じるか、ひらくか ----
LID = (64, 48, 64, 255)
CHEEK = (255, 176, 186, 255)
SOFT_GLOW = {"hi": (255, 250, 220, 255), "shade": (255, 214, 140, 255)}
EYE_WHITE = {"base": (238, 234, 240, 255), "shade": (206, 198, 212, 255)}
EYE_RED = {"base": (222, 58, 58, 255), "hi": (255, 140, 120, 255), "deep": (150, 30, 40, 255)}
PUPIL = (36, 10, 18, 255)
EYE_CRACK = (28, 22, 32, 255)
VEIN = (226, 150, 160, 255)


def icon_9990(cv):
    """思い出さない：おだやかに閉じた目（下にふくらむ弧と、まつ毛 3 本）。ほおがほんのり赤い。"""
    cx, top, half, depth = 16.0, 13.0, 11.0, 4.5
    seam = {}
    for x in range(5, 28):
        t = (x + 0.5 - cx) / half
        seam[x] = int(round(top + depth * (1 - t * t)))
        cv.put(x, seam[x], LID)
        cv.put(x, seam[x] + 1, LID)
    # まつ毛（弧から下へ、外向きに少し開く）
    for x0, lean in ((10, -1), (16, 0), (22, 1)):
        y0 = seam[x0] + 2
        cv.put(x0, y0, LID)
        cv.put(x0 + lean, y0 + 1, LID)
    # ほお
    for x, y in ((6, 22), (7, 22), (25, 22), (26, 22)):
        cv.put(x, y, CHEEK, outline=False)
    sparkle(cv, 27, 6, SOFT_GLOW)
    sparkle(cv, 5, 7, SOFT_GLOW, small=True)


def icon_9991(cv):
    """思い出す：見開いた目。赤い瞳にひびが走り、白目に赤いすじ。"""
    cx, cy, rx, ry = 16.0, 16.5, 12.5, 7.5
    for y in range(H):
        for x in range(W):
            dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            if dx * dx + dy * dy <= 1.0:
                cv.put(x, y, EYE_WHITE["base"] if dy < 0.35 else EYE_WHITE["shade"])
    # 白目の赤いすじ（左右の端から）
    for x, y in ((6, 16), (7, 16), (8, 15), (7, 18), (8, 18), (25, 15), (24, 16), (25, 18), (24, 18), (23, 19)):
        cv.put(x, y, VEIN)
    # 瞳
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if d <= 5.6:
                light = (x + 0.5 - cx) + (y + 0.5 - cy)
                c = PUPIL if d <= 2.3 else EYE_RED["deep"] if light > 4 else EYE_RED["base"]
                cv.put(x, y, c)
    cv.put(13, 13, EYE_RED["hi"]); cv.put(14, 13, EYE_RED["hi"]); cv.put(13, 14, EYE_RED["hi"])
    # 瞳のひび（右上から左下へ。枝が 1 本）
    for x, y in ((21, 11), (20, 12), (19, 13), (19, 14), (18, 15), (17, 16), (16, 17), (16, 18), (15, 19), (14, 20), (13, 21)):
        cv.put(x, y, EYE_CRACK)
    for x, y in ((19, 14), (20, 15), (21, 16), (22, 16)):
        cv.put(x, y, EYE_CRACK)
    # 上まぶたの太い線
    for x in range(4, 29):
        t = (x + 0.5 - cx) / rx
        y = int(round(cy - ry * math.sqrt(max(0.0, 1 - t * t))))
        cv.put(x, y, LID)
        cv.put(x, y - 1, LID)

# ---- 2100 番台（タレット：pf_Turret の C 案と同じ見た目）と 2110 番台（オートビーム：pf_RowEmitter） ----
TUR_DOME = {"hi": (255, 226, 150, 255), "base": (255, 170, 60, 255), "shade": (226, 124, 40, 255), "deep": (170, 84, 30, 255)}
TUR_GUN = {"hi": (120, 126, 150, 255), "base": (72, 76, 98, 255), "deep": (44, 46, 64, 255)}
TUR_TIP = {"hi": (255, 214, 120, 255), "base": (255, 158, 46, 255), "deep": (200, 100, 30, 255)}
TUR_LENS = (40, 40, 56, 255)
TUR_LENS_HI = (140, 230, 255, 255)
TUR_LENS_MID = (80, 160, 220, 255)
TUR_BALL = {"base": (255, 170, 70, 255), "shade": (236, 126, 40, 255), "deep": (184, 84, 30, 255)}   # pf_Ball_Turret の色
EMI_DOME = {"hi": (160, 240, 232, 255), "base": (62, 184, 186, 255), "shade": (40, 142, 156, 255), "deep": (26, 96, 116, 255)}
EMI_RAIL = {"hi": (200, 208, 224, 255), "base": (140, 148, 170, 255), "deep": (66, 70, 94, 255)}
ROWBEAM = {"hi": (255, 250, 190, 255), "base": (255, 229, 0, 255), "deep": (220, 170, 0, 255)}   # mat_RowBeam の黄色


def turret(cv, cx, cy, r, barrel=None):
    """タレット（上から見たオレンジのドームとレンズの目。砲身は上向き）。barrel は砲身の長さ。"""
    bl = barrel if barrel is not None else r * 0.9
    bw = max(3, int(round(r * 0.6)))
    x0 = int(round(cx - bw / 2))
    top = int(round(cy - r - bl))
    for y in range(top, int(cy)):
        for x in range(x0, x0 + bw):
            pal = TUR_TIP if y <= top + max(1, int(r * 0.25)) else TUR_GUN
            c = pal["hi"] if x == x0 else pal["deep"] if x == x0 + bw - 1 else pal["base"]
            cv.put(x, y, c)
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            if dx * dx + dy * dy <= r * r:
                light = (-dx - dy) / r
                c = TUR_DOME["hi"] if light > 0.6 else TUR_DOME["deep"] if light < -0.6 else TUR_DOME["shade"] if light < -0.15 else TUR_DOME["base"]
                cv.put(x, y, c)
    lr, ly = r * 0.4, cy - r * 0.32
    for y in range(H):
        for x in range(W):
            if math.hypot(x + 0.5 - cx, y + 0.5 - ly) <= lr:
                cv.put(x, y, TUR_LENS)
    px, py = int(cx) - 1, int(ly - lr * 0.45)
    for ox, oy in ((0, 0), (1, 0)):
        cv.put(px + ox, py + oy, TUR_LENS_HI)
        cv.put(px + ox, py + oy + 1, TUR_LENS_MID)
    cv.put(int(cx - r * 0.55), int(cy - r * 0.5), HI)


def emitter(cv, rx, cy, r):
    """オートビームの発射体（青緑の半分のドーム。右はしのレールに目と出口）。rx はレールの左の列。"""
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - rx, y + 0.5 - cy
            if x < rx and dx * dx + dy * dy <= r * r:
                light = (-dx * 0.4 - dy) / r
                c = EMI_DOME["hi"] if light > 0.75 else EMI_DOME["deep"] if light < -0.45 else EMI_DOME["shade"] if light < 0.0 else EMI_DOME["base"]
                cv.put(x, y, c)
    lr, lx = r * 0.36, rx - r * 0.38
    for y in range(H):
        for x in range(W):
            if x < rx and math.hypot(x + 0.5 - lx, y + 0.5 - cy) <= lr:
                cv.put(x, y, TUR_LENS)
    ex = int(lx + lr * 0.3)
    for ox, oy in ((0, -1), (1, -1), (0, 0), (1, 0)):
        cv.put(ex + ox, int(cy) + oy, ROWBEAM["hi"] if (ox, oy) == (1, -1) else ROWBEAM["base"])
    cv.put(int(rx - r * 0.6), int(cy - r * 0.65), HI)
    for y in range(int(cy - r - 1), int(cy + r + 1)):
        cv.put(int(rx), y, EMI_RAIL["base"] if (y - int(cy)) % 4 else EMI_RAIL["deep"])
        cv.put(int(rx) + 1, y, EMI_RAIL["hi"])
    half = max(1, int(r * 0.25))
    for y in range(int(cy) - half, int(cy) + half):
        cv.put(int(rx) + 2, y, ROWBEAM["base"])


def row_beam(cv, x0, x1, cy, half):
    """右へのびる黄色い横ビーム。cy は中心、half は太さの半分。輪郭なし。"""
    for y in range(int(cy - half), int(cy + half)):
        for x in range(x0, x1 + 1):
            k = abs(y + 0.5 - cy)
            c = ROWBEAM["hi"] if k < half * 0.45 else ROWBEAM["base"] if k < half - 0.6 else ROWBEAM["deep"]
            cv.put(x, y, c, outline=False)


def icon_2100(cv):
    """タレット（解放）：タレットを真ん中に大きく。"""
    turret(cv, 16.0, 19.0, 10.0, barrel=8)


def icon_2101(cv):
    """タレットの威力：タレットの後ろで、大きな爆発が 1 つ。"""
    explosion(cv, 19.5, 10.5, 11.5)
    turret(cv, 12.0, 22.0, 8.0, barrel=6)


def stopwatch(cv, cx, cy, r, hand_deg=100, sweep=110):
    """ストップウォッチ。上に押しボタン。針は真上から時計回りに hand_deg 度で、
    その後ろ sweep 度ぶんに残像の扇（速く回っている）を付ける。"""
    FACE = {"hi": (255, 255, 255, 255), "base": (236, 240, 250, 255), "shade": (180, 188, 214, 255)}
    CASE = {"hi": (255, 226, 150, 255), "base": (240, 180, 60, 255), "deep": (180, 110, 30, 255)}
    SWEEP = (150, 220, 255, 255)
    for y in range(int(cy - r - 3), int(cy - r + 1)):          # 押しボタン
        for x in range(int(cx) - 1, int(cx) + 1):
            cv.put(x, y, CASE["hi"] if x < int(cx) else CASE["base"])
    for x in range(int(cx) - 2, int(cx) + 2):
        cv.put(x, int(cy - r - 3), CASE["base"])
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d > r:
                continue
            if d > r - 1.5:
                light = (-dx - dy) / d
                c = CASE["hi"] if light > 0.5 else CASE["deep"] if light < -0.5 else CASE["base"]
            else:
                ang = math.degrees(math.atan2(dx, -dy)) % 360   # 真上が 0、時計回り
                behind = (hand_deg - ang) % 360
                c = SWEEP if 0 < behind <= sweep and d > 1.2 else FACE["shade"] if dx + dy > r * 0.9 else FACE["base"]
            cv.put(x, y, c)
    for k, col in ((sweep * 0.66, (110, 170, 230, 255)), (sweep * 0.33, (80, 130, 200, 255))):   # 針の残像
        tg = math.radians(hand_deg - k)
        for i in range(2, int(r - 2) + 1):
            cv.put(int(cx + math.sin(tg) * i), int(cy - math.cos(tg) * i), col)
    t = math.radians(hand_deg)
    for i in range(int(r - 2) + 1):                            # 針
        cv.put(int(cx + math.sin(t) * i), int(cy - math.cos(t) * i), OUT)
    for a in (0, 90, 180, 270):                                # 目盛り
        ta = math.radians(a)
        cv.put(int(cx + math.sin(ta) * (r - 2.2)), int(cy - math.cos(ta) * (r - 2.2)), FACE["shade"])
    cv.put(int(cx), int(cy), OUT)


def icon_2102(cv):
    """タレットの速度（攻撃の間隔が短くなる）：タレットと、針が速く回るストップウォッチ。"""
    stopwatch(cv, 22.0, 11.0, 7.5)
    turret(cv, 10.0, 22.0, 8.0, barrel=5)


def icon_2103(cv):
    """タレット＋1（続けてもう 1 発）：2003 と同じ並びで、タレットの弾が 2 つ。"""
    ball(cv, 21.5, 10.5, 7.5, pal=TUR_BALL)
    ball(cv, 10.5, 21.5, 8.5, pal=TUR_BALL, rim=True)
    sparkle(cv, 27, 25, SPARK)
    sparkle(cv, 6, 5, SPARK, small=True)


def icon_2110(cv):
    """オートビーム（解放）：発射体を真ん中に大きく。"""
    emitter(cv, 22.0, 16.0, 12.0)


def icon_2111(cv):
    """ビームの威力：発射体から、太く明るい横ビームが 1 本のびる。"""
    row_beam(cv, 14, 31, 16.0, 6.0)
    emitter(cv, 12.0, 16.0, 10.0)


def icon_2112(cv):
    """ビームの間隔（攻撃の間隔が短くなる）：発射体と横ビームに、針が速く回るストップウォッチ。"""
    row_beam(cv, 14, 31, 22.0, 2.5)
    stopwatch(cv, 22.0, 9.0, 7.5)
    emitter(cv, 12.0, 22.0, 8.5)

# 宝箱（pf_Block_Chest：茶色の木の箱に、金の帯と錠）
WOOD = {"hi": (196, 128, 72, 255), "base": (156, 94, 52, 255), "shade": (124, 72, 40, 255), "deep": (88, 50, 30, 255)}
LOCK_HOLE = (60, 40, 30, 255)
# 壁の加速帯（pf_WallBand_Boost：黄色い板に、右向きの淡い黄色の矢印）
BAND = {"hi": (255, 236, 120, 255), "base": (255, 214, 26, 255), "deep": (214, 160, 10, 255)}
BAND_ARROW = (255, 255, 200, 255)


def chest(cv, x0, y0, w, h, lid=None):
    """宝箱。x0,y0 は左上。上 1/3 がふた、真ん中に金の帯と錠。
    lid に数を渡すと、ふたがその数だけ上に浮いて開いている（中は暗い）。"""
    lid_h = max(3, h // 3)
    gap = lid or 0
    for y in range(h):
        for x in range(w):
            in_lid = y < lid_h
            yy = y0 + y - (gap if in_lid else 0)
            if x == 0 or y == 0 or (y == lid_h and not gap):
                c = WOOD["hi"]
            elif x == w - 1 or y == h - 1:
                c = WOOD["deep"]
            elif y == lid_h - 1:
                c = WOOD["deep"]          # ふたの下の縁
            elif x >= w - 3:
                c = WOOD["shade"]
            else:
                c = WOOD["base"] if (y - lid_h) % 3 else WOOD["shade"]   # 板の継ぎ目
                if in_lid:
                    c = WOOD["base"]
            # 縦の金の帯（左右の端の少し内側）
            if x in (2, w - 3) and 0 < y < h - 1:
                c = GOLD["shade"] if x == w - 3 else GOLD["base"]
            cv.put(x0 + x, yy, c)
    if gap:
        for y in range(lid_h - gap + 1, lid_h + 1):    # 開いた口（中は暗い）
            for x in range(1, w - 1):
                cv.put(x0 + x, y0 + y, LOCK_HOLE)
    # 錠：ふたと本体の境目の真ん中
    cx = x0 + w // 2
    ly = y0 + lid_h - 1
    for y in range(ly, ly + 4):
        for x in range(cx - 2, cx + 2):
            cv.put(x, y, GOLD["hi"] if y == ly or x == cx - 2 else GOLD["shade"] if x == cx + 1 else GOLD["base"])
    cv.put(cx - 1, ly + 2, LOCK_HOLE)
    cv.put(cx, ly + 2, LOCK_HOLE)


def wall_band(cv, x0, y0, w, h, arrows=3):
    """壁の加速帯。x0,y0 は左上。縦長の黄色い板に、右向きの矢印（＞）を縦に並べる。"""
    for y in range(h):
        for x in range(w):
            c = BAND["hi"] if x == 0 or y == 0 else BAND["deep"] if x == w - 1 or y == h - 1 else BAND["base"]
            cv.put(x0 + x, y0 + y, c)
    step = h / arrows
    for i in range(arrows):
        cy = int(y0 + step * (i + 0.5))
        for k in range(3):        # 「＞」：左上から右の先端へ、左下へ戻る
            cv.put(x0 + 1 + k, cy - 2 + k, BAND_ARROW)
            cv.put(x0 + 1 + k, cy + 2 - k, BAND_ARROW)
            if w > 5:
                cv.put(x0 + 2 + k, cy - 2 + k, BAND_ARROW)
                cv.put(x0 + 2 + k, cy + 2 - k, BAND_ARROW)


def icon_3070(cv):
    """宝箱の出現（宝箱が出るようになる）：3050 と同じ構図で、宝箱が新しく出てくる。"""
    chest(cv, 17, 3, 12, 10)
    chest(cv, 2, 13, 17, 14)
    sparkle(cv, 15, 5, SPARK, small=True)
    sparkle(cv, 26, 22, SPARK)


def icon_3071(cv):
    """宝箱の中身（宝箱の A +10%）：ふたの開いた宝箱から、資源 A のリングがあふれ出る。"""
    chest(cv, 5, 15, 20, 14, lid=3)
    cell(cv, 11.0, 9.0, 4.6)
    cell(cv, 21.0, 6.5, 4.0)
    cell(cv, 25.5, 14.0, 3.4)
    sparkle(cv, 4, 5, SPARK, small=True)


def icon_3080(cv):
    """加速帯（壁に加速の帯が出る）：左の壁の黄色い帯から、ボールが速くなって右へ飛び出す。"""
    wall_band(cv, 1, 4, 7, 24)
    speed_lines(cv, [(10, 11, 5), (9, 16, 6), (10, 21, 5)])
    ball(cv, 21.5, 16.5, 7.5)


def icon_3081(cv):
    """加速帯の勢い（加速帯で上がる速さ +10%）：3080 に、ボールの残像と長いスピード線が付く。"""
    wall_band(cv, 1, 4, 7, 24)
    speed_lines(cv, [(9, 9, 6), (9, 13, 4), (9, 20, 4), (9, 24, 6)])
    ball(cv, 17.0, 16.5, 6.5, GHOST, highlight=False)
    ball(cv, 23.5, 16.5, 7.0, rim=True)

BOOK = {"hi": (196, 120, 96, 255), "base": (150, 76, 64, 255), "deep": (104, 48, 46, 255)}
PAGE = {"base": (240, 232, 210, 255), "deep": (200, 188, 160, 255)}


def icon_5002(cv):
    """ゾンビ図鑑（タブを開く）：表紙にゾンビの顔をはった、厚い観察ノート。"""
    for y in range(4, 28):                  # 小口（ページの束）
        for x in range(23, 26):
            cv.put(x, y + 1, PAGE["deep"] if (y + x) % 2 else PAGE["base"])
    for y in range(3, 28):                  # 表紙
        for x in range(6, 24):
            c = BOOK["hi"] if y == 3 or x == 9 else BOOK["deep"] if y == 27 or x == 23 else BOOK["base"]
            if x <= 8:
                c = BOOK["deep"] if x == 6 else BOOK["base"]     # 背
            cv.put(x, y, c)
    for y in (6, 24):                       # 背の帯
        for x in range(6, 9):
            cv.put(x, y, GOLD["base"])
    zombie_block(cv, 11, 8, 10, eye=2)      # 表紙のゾンビ
    for x in range(12, 21):                 # 題名の線
        cv.put(x, 22, PAGE["base"])
    sparkle(cv, 27, 5, SPARK, small=True)


# ---- 自動回収機（pf_Collector と同じ絵。collector.py がここの部品で書き出す） ----
ROBOT = {
    "o": OUT,
    "w": (246, 240, 222, 255), "g": (206, 196, 176, 255), "d": (158, 146, 136, 255),   # 体（明・中・影）
    "v": (44, 52, 84, 255), "e": (110, 240, 220, 255),                                  # 顔の画面と目
    "y": (255, 190, 70, 255), "n": (214, 128, 40, 255), "k": (72, 60, 70, 255),         # 下の吸い込み口
    "m": (150, 160, 182, 255), "p": (200, 226, 250, 255),                               # 軸とプロペラ
}
# 18x15。プロペラは別に重ねる。E は目（まばたきのときは下の段だけ光る）。
ROBOT_BODY = [
    "........mm........",
    "......oooooo......",
    "....oowwwwwwoo....",
    "...owwwwwwwwggo...",
    "..owwvvvvvvvvggo..",
    ".oowvvvvvvvvvvgoo.",
    "oyowvvEEvvEEvvgoyo",
    "oyowvvEEvvEEvvgoyo",
    "onowvvvvvvvvvvdono",
    ".oowwvvvvvvvvgdoo.",
    "..owwwwwwwwgggdo..",
    "...owwggggggddo...",
    "....ooyyyyynoo....",
    "....oykkkkkkno....",
    ".....oooooooo.....",
]
ROBOT_W, ROBOT_H = 18, 15


def robot_body(cv, ox, oy, blink=False):
    """自動回収機の体。(ox, oy) が左上。"""
    for y, row in enumerate(ROBOT_BODY):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            if ch == "E":
                lit = not blink or ROBOT_BODY[y - 1][x] == "E"
                ch = "e" if lit else "v"
            cv.put(ox + x, oy + y, ROBOT[ch], outline=False)


def robot_propeller(cv, ox, oy, frame=0):
    """プロペラ。(ox, oy) は体の左上。体の 2 ドット上に描く。0 は広がった羽、1 は横を向いた羽。"""
    half = 7 if frame == 0 else 3
    for x in range(9 - half, 9 + half):
        cv.put(ox + x, oy - 1, ROBOT["p"] if x not in (8, 9) else ROBOT["m"], outline=False)
        cv.put(ox + x, oy - 2, OUT, outline=False)
    cv.put(ox + 9 - half - 1, oy - 1, OUT, outline=False)
    cv.put(ox + 9 + half, oy - 1, OUT, outline=False)
    for x in list(range(9 - half, 8)) + list(range(10, 9 + half)):
        cv.put(ox + x, oy, OUT, outline=False)


def icon_3090(cv):
    """自動回収機（資源を拾って回る）：プロペラで飛ぶロボットの下に、A が 3 つ。"""
    robot_propeller(cv, 7, 5)
    robot_body(cv, 7, 5)
    cell(cv, 6.0, 26.0, 3.6)
    cell(cv, 16.0, 27.0, 3.6)
    cell(cv, 26.0, 26.0, 3.6)


def icon_3091(cv):
    """回収機の速さ（+20%）：ロボットが右へ飛び、後ろに長いスピード線が付く。"""
    speed_lines(cv, [(1, 10, 8), (3, 15, 7), (0, 20, 9), (4, 24, 7)])
    robot_propeller(cv, 12, 9)
    robot_body(cv, 12, 9)


# 加速中のボール（帯の色に寄る）と、資源 E の青紫のふわふわ（icon_resource_EE_dot の形）
BOOSTED = {"base": (255, 226, 92, 255), "shade": (240, 176, 40, 255), "deep": (196, 120, 24, 255)}
WISP = {"o": (80, 82, 212, 255), "h": (162, 162, 240, 255), "d": (56, 56, 152, 255), "k": (34, 32, 72, 255)}
WISP_BIG = (
    "............h...",
    ".......h...ho...",
    "......ho..hod...",
    "....hho..hood...",
    "...hooohhooo....",
    "..hooooooood....",
    ".hoooooooooohhh.",
    ".hooooooooooood.",
    "hoookkkkoooodd..",
    "hookkkkkkooo....",
    "hookkkkkkhod....",
    "hookkkkkkhod....",
    ".hookkkkhood....",
    ".dooohhhoood....",
    "..ddoooood......",
    "....dddd........",
)
WISP_SMALL = (
    ".........h.",
    "....h...ho.",
    "...ho.hood.",
    "..hoohooo..",
    ".hoooooohh.",
    "hookkkooood",
    "hokkkkkoo..",
    "hokkkkhod..",
    ".okkkhood..",
    ".doooood...",
    "..dddd.....",
)


def wisp(cv, x0, y0, shape):
    for y, line in enumerate(shape):
        for x, ch in enumerate(line):
            if ch != ".":
                cv.put(x0 + x, y0 + y, WISP[ch])


def icon_3082(cv):
    """加速帯の一撃（加速中の攻撃力 +10%）：帯の色に染まったボールが、右へぶつかって火花を散らす。"""
    wall_band(cv, 1, 4, 7, 24)
    speed_lines(cv, [(9, 11, 5), (9, 16, 3), (9, 21, 5)])
    jag_burst(cv, 25.0, 16.0, 6.8, 3.6, 8, bang=False)
    ball(cv, 18.0, 16.5, 6.5, BOOSTED, highlight=False, rim=True)
    for x, y in ((15, 13), (16, 13), (15, 14)):
        cv.put(x, y, HI)


def icon_3100(cv):
    """ふわふわの収量（分裂・幽霊の EE +20%）：3051・3061 と同じ構図で、資源 E が 2 つ。"""
    wisp(cv, 19, 2, WISP_SMALL)
    wisp(cv, 2, 14, WISP_BIG)


# ---- パワーアップエリア（pf_PowerArea と同じピンク） ----
POWER = {"base": (255, 92, 184, 255), "hi": (255, 184, 230, 255), "deep": (176, 44, 126, 255), "floor": (92, 34, 78, 255)}


def power_area(cv, cx, cy, rx, ry):
    """床に描かれた楕円のエリア。縁は切れた線、中は暗いピンク。"""
    for y in range(H):
        for x in range(W):
            dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            d = math.hypot(dx, dy)
            if d > 1.0:
                continue
            if d > 0.8:
                turn = (math.degrees(math.atan2(dy, dx)) % 45.0) / 45.0
                cv.put(x, y, POWER["base"] if turn < 0.7 else POWER["deep"])
            else:
                cv.put(x, y, POWER["floor"])


def chevron(cv, cx, y, c=None):
    """上向きの山形。cx は左右の真ん中の 2 ドットの左。"""
    for k in range(5):
        for x in (cx - k, cx + 1 + k):
            cv.put(x, y + k, c or POWER["hi"], outline=False)
            cv.put(x, y + k + 1, POWER["base"], outline=False)


def icon_1090(cv):
    """パワーアップエリア（中から撃つと攻撃力 +30%）：光る円の中のボールと、左右の上向きの矢印。"""
    power_area(cv, 16.0, 23.0, 14.5, 7.5)
    ball(cv, 16.0, 15.0, 7.0, rim=True)
    chevron(cv, 4, 5)
    chevron(cv, 26, 5)


def icon_1091(cv):
    """エリアの強化（+10%）：光る円から、大きな矢印が重なって上がる。「＋」つき。"""
    power_area(cv, 16.0, 23.0, 14.5, 7.5)
    for i, y in enumerate((3, 9, 15)):
        for o in (0, 1):
            chevron(cv, 15, y + o, POWER["hi"])
    plus_badge(cv, 27, 27)


ICONS = {
    1000: icon_1000, 1001: icon_1001, 1002: icon_1002, 1003: icon_1003,
    1004: icon_1004, 1005: icon_1005, 1006: icon_1006,
    1010: icon_1010, 1011: icon_1011, 1020: icon_1020, 1021: icon_1021,
    1030: icon_1030, 1031: icon_1031, 1032: icon_1032,
    1040: icon_1040, 1041: icon_1041,
    1050: icon_1050, 1051: icon_1051,
    1060: icon_1060, 1061: icon_1061, 1062: icon_1062, 1063: icon_1063,
    1070: icon_1070, 1071: icon_1071,
    1080: icon_1080, 1100: icon_1100,
    2000: icon_2000, 2001: icon_2001, 2002: icon_2002, 2003: icon_2003,
    2010: icon_2010, 2011: icon_2011, 2012: icon_2012, 2013: icon_2013,
    2020: icon_2020, 2021: icon_2021, 2022: icon_2022, 2023: icon_2023,
    2030: icon_2030, 2031: icon_2031, 2032: icon_2032, 2033: icon_2033,
    2040: icon_2040, 2041: icon_2041, 2042: icon_2042, 2043: icon_2043,
    2050: icon_2050, 2051: icon_2051, 2052: icon_2052, 2053: icon_2053,
    3000: icon_3000, 3001: icon_3001, 3002: icon_3002, 3010: icon_3010, 3011: icon_3011,
    3020: icon_3020, 3050: icon_3050, 3051: icon_3051, 3060: icon_3060, 3061: icon_3061,
    3070: icon_3070, 3071: icon_3071, 3080: icon_3080, 3081: icon_3081, 3082: icon_3082, 3090: icon_3090, 3091: icon_3091, 3100: icon_3100,
    1090: icon_1090, 1091: icon_1091,
    4000: icon_4000, 4001: icon_4001, 4002: icon_4002, 5000: icon_5000, 5001: icon_5001, 5002: icon_5002,
    9001: icon_9001, 9002: icon_9002, 9003: icon_9003, 9004: icon_9004, 9005: icon_9005, 9006: icon_9006, 9007: icon_9007,
    9990: icon_9990, 9991: icon_9991,
    2100: icon_2100, 2101: icon_2101, 2102: icon_2102, 2103: icon_2103,
    2110: icon_2110, 2111: icon_2111, 2112: icon_2112,
    2060: icon_2060, 2061: icon_2061, 2062: icon_2062, 2063: icon_2063,
}


# ---- HUD のボールの列（UI_BallQueue）で使う絵 ----
def ball_icon_normal(cv):
    """ノーマルボール：白いボールを真ん中に大きく。"""
    ball(cv, 16.0, 16.0, 12.5)


def ball_icon_empty(cv):
    """撃って手元にないボールの、黒い枠。"""
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - 16.0, y + 0.5 - 16.0)
            if 12.0 < d <= 13.0:
                cv.put(x, y, (120, 126, 150, 255), outline=False)   # 暗い画面でも枠が見えるよう、外を明るい線で縁取る
            elif 10.0 < d <= 12.0:
                cv.put(x, y, OUT)
            elif d <= 10.0:
                cv.put(x, y, (20, 20, 30, 110), outline=False)


# ボールの種類（BlockBallKind の名前）→ 絵。特殊ボールは解放スキルのアイコンと同じ絵
BALL_ICONS = {
    "Normal": ball_icon_normal, "Bomb": icon_2000, "Laser": icon_2010, "LaserRow": icon_2020,
    "Cross": icon_2030, "Poison": icon_2040, "Heavy": icon_2050, "Orbit": icon_2060,
    "Empty": ball_icon_empty,
}
BALL_ICON_DIR = "Assets/Texture/icon/ball"


def render_fn(fn):
    cv = Canvas()
    fn(cv)
    cv.outline()
    return cv.img


def render(index):
    cv = Canvas()
    ICONS[index](cv)
    cv.outline()
    return cv.img


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)
    if len(sys.argv) > 1 and sys.argv[1] == "--balls":
        os.makedirs(os.path.join(root, BALL_ICON_DIR), exist_ok=True)
        for name, fn in BALL_ICONS.items():
            render_fn(fn).save(os.path.join(root, BALL_ICON_DIR, f"icon_ball_{name}.png"))
        return
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(root, "Assets/Texture/icon/skillTree")
    targets = [int(a) for a in sys.argv[2:]] or sorted(ICONS)

    tiles = []
    for index in targets:
        img = render(index)
        img.save(os.path.join(out_dir, f"icon_skill_{index}.png"))
        tiles.append(img)

    # 8 倍に拡大した一覧（背景はゲームの UI に近い暗い色）
    scale, pad = 8, 8
    sheet = Image.new("RGBA", (len(tiles) * (W * scale + pad) + pad, H * scale + pad * 2), (40, 44, 60, 255))
    for i, img in enumerate(tiles):
        big = img.resize((W * scale, H * scale), Image.NEAREST)
        sheet.alpha_composite(big, (pad + i * (W * scale + pad), pad))
    sheet.save(os.path.join(here, "_preview.png"))


if __name__ == "__main__":
    main()
