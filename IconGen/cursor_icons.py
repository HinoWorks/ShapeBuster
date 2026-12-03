"""インゲームのカーソルの印（20x20、輪郭つきのドット絵）を作る。
80x80 の枠に引き伸ばして出すので、1 ドットが 4px になる。
色はコードで変える（白 → 発射できないときは赤）ので、地は白にする。光は左上から。

使い方：python3 IconGen/cursor_icons.py
  出力は Assets/Texture/UI/Cursor/ui_cursor_cross.png（照準の「×」、pf_ui_CursorBase）
        と ui_cursor_ring.png（「○」、pf_ui_blockCursorInfo の Image）。
  確認用に 8 倍に拡大した一覧を IconGen/_preview_cursor.png に出す。
"""
import math
import os
from PIL import Image

N = 20
OUT_DIR = "Assets/Texture/UI/Cursor"
OUT = (34, 32, 52, 255)          # 輪郭
HI = (255, 255, 255, 255)        # 光の当たる側
BASE = (232, 236, 246, 255)      # 地
SHADE = (176, 184, 208, 255)     # 影の側


def shade_for(x, y):
    """左上から光。中心からの向きで明るさを分ける。"""
    dx, dy = x + 0.5 - N / 2, y + 0.5 - N / 2
    light = -dx - dy
    if light > 3:
        return HI
    if light < -3:
        return SHADE
    return BASE


def outline(img):
    px = img.load()
    body = [(x, y) for y in range(N) for x in range(N) if px[x, y][3] > 0]
    for x, y in body:
        for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + ox, y + oy
            if 0 <= nx < N and 0 <= ny < N and px[nx, ny][3] == 0:
                px[nx, ny] = OUT
    return img


def cross():
    """四隅から中心へ向かう、斜めの短い線が 4 本。中心は空ける。"""
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    px = img.load()
    # 左上の 1 本（45 度の太い線）を描いて、上下左右に折り返す
    stroke = []
    for i in range(4):
        stroke.append((3 + i, 3 + i))
        if i < 3:
            stroke.append((4 + i, 3 + i))
            stroke.append((3 + i, 4 + i))
    for x, y in stroke:
        for mx, my in ((x, y), (N - 1 - x, y), (x, N - 1 - y), (N - 1 - x, N - 1 - y)):
            px[mx, my] = shade_for(mx, my)
    return outline(img)


def ring():
    """輪。外の半径 6.5、太さ 2 ドット。"""
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    px = img.load()
    c = N / 2
    for y in range(N):
        for x in range(N):
            d = math.hypot(x + 0.5 - c, y + 0.5 - c)
            if 4.6 <= d <= 6.6:
                px[x, y] = shade_for(x, y)
    return outline(img)


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    os.chdir(os.path.dirname(here))
    os.makedirs(OUT_DIR, exist_ok=True)
    tiles = [("ui_cursor_cross", cross()), ("ui_cursor_ring", ring())]
    for name, img in tiles:
        img.save(os.path.join(OUT_DIR, name + ".png"))

    scale, pad = 8, 8
    sheet = Image.new("RGBA", (len(tiles) * (N * scale + pad) + pad, N * scale + pad * 2), (90, 90, 100, 255))
    for i, (_, img) in enumerate(tiles):
        sheet.alpha_composite(img.resize((N * scale, N * scale), Image.NEAREST), (pad + i * (N * scale + pad), pad))
    sheet.save(os.path.join(here, "_preview_cursor.png"))
    print("ok")


if __name__ == "__main__":
    main()
