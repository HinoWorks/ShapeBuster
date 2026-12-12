"""マウスのカーソル（矢印）の候補を作る。インゲームの照準の印（cursor_icons.py）と同じ色と輪郭のドット絵。
16x16 ドットで描き、1 ドットを 2px にして 32x32 で出す（CursorManager はそのままの大きさで出す。48px は大きかった）。
光は左上から。輪郭は 8 方向につけるので、矢印の先（左上の角 0,0）がそのまま指す点になる。

使い方：python3 IconGen/pointer_icons.py
  出力は Assets/Texture/UI/Cursor/ui_pointer_{A_classic,B_round,C_hand,D_bandage}.png。
  確認用に、暗い地と明るい地に並べた一覧を IconGen/_preview_pointer.png に出す。
"""
import os
from PIL import Image

N = 16
SCALE = 2
OUT_DIR = "Assets/Texture/UI/Cursor"
OUT = (34, 32, 52, 255)          # 輪郭（照準の印と同じ）
HI = (255, 255, 255, 255)        # 光の当たる側
BASE = (232, 236, 246, 255)      # 地
SHADE = (176, 184, 208, 255)     # 影の側
TAPE = (236, 206, 160, 255)      # ばんそうこう
TAPE_SHADE = (204, 168, 122, 255)
TAPE_DOT = (190, 150, 108, 255)

# '#' が中身。輪郭は自動でつける。左上の 1 ドットは輪郭のために空けておく。
SHAPES = {
    # A：ふつうの矢印。今の矢印と同じ形を、輪郭つきのドット絵にした
    "A_classic": [
        "................",
        ".#..............",
        ".##.............",
        ".###............",
        ".####...........",
        ".#####..........",
        ".######.........",
        ".#######........",
        ".########.......",
        ".#####..........",
        ".##.##..........",
        ".#...##.........",
        "......##........",
        "......##........",
        "................",
        "................",
    ],
    # B：しっぽのない、角の丸い三角。ゆるい感じにした
    "B_round": [
        "................",
        ".##.............",
        ".####...........",
        ".######.........",
        ".#######........",
        ".########.......",
        ".########.......",
        "..#######.......",
        "..#######.......",
        "...######.......",
        "....####........",
        "................",
        "................",
        "................",
        "................",
        "................",
    ],
    # C：人さし指で上を指す手（子どもの手のように、指を短く丸く）。指の先が指す点
    "C_hand": [
        "................",
        ".....##.........",
        "....####........",
        "....####........",
        "....####........",
        "....####........",
        "....#######.....",
        ".#..##########..",
        ".##.##########..",
        ".#############..",
        ".#############..",
        "..############..",
        "...##########...",
        "....########....",
        "....########....",
        "................",
    ],
}
# D：A の矢印に、ばんそうこうを斜めに貼った（ゾンビの町らしさ）
SHAPES["D_bandage"] = SHAPES["A_classic"]
# 矢印の向き（右下）に直角な帯。x + y が 8〜9 のマス
TAPE_SUM = (8, 9)

# 手の指の間の線（影の色）
HAND_LINES = [(7, 7), (7, 8), (10, 7), (10, 8), (13, 8)]
HOTSPOT = {"A_classic": (0, 0), "B_round": (0, 0), "C_hand": (5, 0), "D_bandage": (0, 0)}


def build(name):
    rows = SHAPES[name]
    fill = {(x, y) for y, r in enumerate(rows) for x, c in enumerate(r) if c == "#"}
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    px = img.load()
    for x, y in fill:
        # 左か上が外なら光、右か下が外なら影
        if (x - 1, y) not in fill or (x, y - 1) not in fill:
            px[x, y] = HI
        elif (x + 1, y) not in fill or (x, y + 1) not in fill:
            px[x, y] = SHADE
        else:
            px[x, y] = BASE
    if name == "C_hand":
        for x, y in HAND_LINES:
            if (x, y) in fill:
                px[x, y] = SHADE
    if name == "D_bandage":
        for x, y in fill:
            if TAPE_SUM[0] <= x + y <= TAPE_SUM[1]:
                px[x, y] = TAPE_SHADE if x + y == TAPE_SUM[1] else TAPE
                if x + y == TAPE_SUM[0] and x % 2 == 0 and 2 <= x <= 6:
                    px[x, y] = TAPE_DOT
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
    os.makedirs(OUT_DIR, exist_ok=True)
    tiles = []
    for name in SHAPES:
        img = build(name)
        img.save(os.path.join(OUT_DIR, f"ui_pointer_{name}.png"))
        hx, hy = HOTSPOT[name]
        print(name, img.size, "指す点（px）", (hx * SCALE + (SCALE if hx else 0), hy * SCALE))
        tiles.append(img)

    # 確認用：暗い地（インゲーム）と明るい地に、4 倍で並べる
    big, pad = N * SCALE * 4, 16
    w = len(tiles) * (big + pad) + pad
    sheet = Image.new("RGBA", (w, big * 2 + pad * 3), (0, 0, 0, 255))
    for row, bg in enumerate([(52, 52, 58, 255), (205, 200, 185, 255)]):
        y = pad + row * (big + pad)
        sheet.paste(Image.new("RGBA", (w, big + pad), bg), (0, y - pad // 2))
        for i, img in enumerate(tiles):
            sheet.alpha_composite(img.resize((big, big), Image.NEAREST), (pad + i * (big + pad), y))
    sheet.save(os.path.join(here, "_preview_pointer.png"))
    print("ok")


if __name__ == "__main__":
    main()
