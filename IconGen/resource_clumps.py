"""資源の塊（5 個分・25 個分以上）のドット絵と、飛び散る粒の絵。
- 5：手で描いた粗いドットの 1 個を、淡い色の縁 1 本で囲む。
- 25：5 より大きな 1 個を、白と資源の色の二重の縁で囲む。
  どちらも 1 ドット = 2 px。価値が上がるほど縁が豪華になる。
  （小さな粒を山積みにした絵は、細かすぎて気持ち悪く見えたのでやめた）
色は資源の種類を表すので、価値では変えない。
DD（変換で手に入る）と FF（ボスからリザルトへ直行する）は、その場に落ちないので作らない。

1 px が 1080p の画面でほぼ 1 px になる大きさ（PPU）で使う。

Assets/Texture/icon/resource に書き出すもの：
  clump_<種類>_5.png、clump_<種類>_25.png   塊の絵
  resource_grains.png                       飛び散る粒（ResourceGrains が使う）。36x36 のマスが横に 7 つ。
                                            AA〜FF の順（ResourceType の番号と同じ）に 1 個の絵、最後がきらめき
使い方: プロジェクト直下で python3 IconGen/resource_clumps.py [プレビューの出力先]
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from resource_icons import DIR, base_color, mix  # noqa: E402

NAMES = ["AA_cell", "BB_seed", "CC_shell", "EE"]
PPU = 108
SINGLE_PX = {"AA_cell": 19}         # 1080p での 1 個の大きさ（ほかは 22）

S5 = 42
S25 = 52
DOT = 2     # 手で描いた絵の 1 ドットの大きさ（px）


def outline_of(name):
    src = Image.open(DIR + f"old/icon_resource_{name}.png").convert("RGBA")
    base = base_color(src)
    return mix(base, (20, 18, 40), 0.8)


def grow(cv, color, diagonal=False):
    """絵の外側を 1 ドット太らせる。"""
    w, h = cv.size
    src = cv.load()
    out = cv.copy()
    px = out.load()
    near = [(1, 0), (-1, 0), (0, 1), (0, -1)]
    if diagonal:
        near += [(1, 1), (1, -1), (-1, 1), (-1, -1)]
    for y in range(h):
        for x in range(w):
            if src[x, y][3]:
                continue
            if any(0 <= x + dx < w and 0 <= y + dy < h and src[x + dx, y + dy][3] for dx, dy in near):
                px[x, y] = color
    return out


# 手で描いた絵。# は本体、h はつや、l は内側の光、o は穴や割れ目。陰影は paint、縁は clump5 と clump25 が付ける。
MID = {
    "AA_cell": """
...####...
.########.
.#hh#####.
##h#######
####oo####
####oo####
##########
.########.
.########.
...####...""",
    "BB_seed": """
...##...
...##...
..####..
..####..
.#h####.
.#h####.
##h#####
########
########
.######.
..####..""",
    "CC_shell": """
...#####...
..#hh####..
..#h######.
.#########.
###########
o#########o
#oo#####oo#
###ooooo###
.#########.""",
    "EE": """
.........##
.....#..##.
....##.###.
....######.
..########.
.##########
.#h#####...
##h#oo##...
####oo#....
.######....
..####.....""",
}

BIG = {
    "AA_cell": """
....#####....
..#########..
.###########.
.##hh#######.
###h#########
#####ooo#####
#####ooo#####
#####oool####
######ll#####
.###########.
.###########.
..#########..
....#####....""",
    "BB_seed": """
....##....
....##....
...####...
...####...
..######..
..#h####..
.##h#####.
.#hh#####.
##h#######
##########
##########
##########
.########.
.########.
...####...""",
    "CC_shell": """
....######.....
...########....
..##hh######...
..#hh########..
.#############.
###############
###############
o#############o
#oo#########oo#
###ooooooooo###
.#############.
...#########...""",
    "EE": """
.............##
.......#....###
......###..####
......###.####.
.....#########.
....#########..
...##########..
..#############
.##hh##########
.#hh########...
##h##ooo###....
#####ooo###....
#####oool#.....
.#####ll##.....
.########......
...#####.......""",
}


def paint(name, art, canvas):
    """art に陰影を付け、暗い輪郭で囲む。canvas は縁を足す分を含めた大きさ（px）。資源の色も返す。"""
    rows = art[name].strip("\n").split("\n")
    w, h = len(rows[0]), len(rows)
    src = Image.open(DIR + f"old/icon_resource_{name}.png").convert("RGBA")
    base = base_color(src) + (255,)
    outline = outline_of(name)
    light = mix(base, (255, 255, 255), 0.45)
    marks = {"o": outline, "h": mix(base, (255, 255, 255), 0.85), "l": light}

    def inside(x, y):
        return 0 <= x < w and 0 <= y < h and rows[y][x] != "."

    size = canvas // DOT
    ox, oy = (size - w) // 2, (size - h) // 2
    cv = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    for y in range(h):
        for x in range(w):
            if not inside(x, y):
                continue
            if rows[y][x] in marks:
                color = marks[rows[y][x]]
            elif not inside(x + 1, y) or not inside(x, y + 1):
                color = mix(base, (0, 0, 0), 0.28)
            elif not inside(x - 1, y) or not inside(x, y - 1):
                color = light
            else:
                color = base
            cv.putpixel((x + ox, y + oy), color)
    return grow(cv, outline), base


def clump5(name):
    """中くらいの 1 個を、淡い色の縁 1 本で囲む。25 の白い縁と見分けられるよう、縁は白くしすぎない。"""
    cv, base = paint(name, MID, S5)
    cv = grow(cv, mix(base, (255, 255, 255), 0.4), True)
    cv = grow(cv, outline_of(name))
    return cv.resize((S5, S5), Image.NEAREST)


def clump25(name):
    """大きな 1 個。外へ向かって、暗い輪郭・白・資源の色・暗い輪郭の順に囲む。"""
    cv, base = paint(name, BIG, S25)
    cv = grow(cv, mix(base, (255, 255, 255), 0.85), True)
    cv = grow(cv, mix(base, (255, 255, 255), 0.2))
    cv = grow(cv, outline_of(name))
    return cv.resize((S25, S25), Image.NEAREST)


def preview(path):
    """上：拡大。下：1080p で見える大きさ（1 倍）と、その 3 倍。"""
    bg = (138, 138, 138, 255)
    z = 4
    col = 270
    sheet = Image.new("RGBA", (col * len(NAMES), 580), bg)
    for i, n in enumerate(NAMES):
        x0 = i * col + 10
        px = SINGLE_PX.get(n, 22)
        one = Image.open(DIR + f"icon_resource_{n}_dot.png").convert("RGBA").resize((px, px), Image.NEAREST)
        imgs = [one, clump5(n), clump25(n)]
        y = 10
        for im in imgs:
            big = im.resize((im.width * z, im.height * z), Image.NEAREST)
            sheet.alpha_composite(big, (x0 + (250 - big.width) // 2, y))
            y += big.height + 12
        x = x0
        for im in imgs:
            sheet.alpha_composite(im, (x, y + 10 + (S25 - im.height) // 2))
            x += im.width + 10
    sheet.save(path)


CELL = 36  # 隣のマスの色がにじまないよう、32x32 の絵のまわりを 2 ドット空ける


def spark():
    """きらめき。十字に伸びた白い光。25 の絵に合わせて、粗いドット（3x3）で描く。"""
    cv = Image.new("RGBA", (CELL // 3, CELL // 3), (0, 0, 0, 0))
    c = 5
    for i in range(-4, 5):
        cv.putpixel((c + i, c), (255, 255, 255, 255))
        cv.putpixel((c, c + i), (255, 255, 255, 255))
    for x, y in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        cv.putpixel((c + x, c + y), (255, 255, 255, 255))
    return cv.resize((CELL, CELL), Image.NEAREST)


def grains():
    names = ["AA_cell", "BB_seed", "CC_shell", "DD_extract", "EE", "FF_core"]
    sheet = Image.new("RGBA", (CELL * (len(names) + 1), CELL), (0, 0, 0, 0))
    for i, n in enumerate(names):
        sheet.alpha_composite(Image.open(DIR + f"icon_resource_{n}_dot.png").convert("RGBA"), (i * CELL + 2, 2))
    sheet.alpha_composite(spark(), (len(names) * CELL, 0))
    return sheet


def main():
    for n in NAMES:
        clump5(n).save(DIR + f"clump_{n[:2]}_5.png")
        clump25(n).save(DIR + f"clump_{n[:2]}_25.png")
    grains().save(DIR + "resource_grains.png")
    if len(sys.argv) > 1:
        preview(sys.argv[1])


if __name__ == "__main__":
    main()
