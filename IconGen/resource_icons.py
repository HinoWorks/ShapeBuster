"""リソース 6 種のアイコン（Assets/Texture/icon/resource/old の 512x512 の絵）を、形を保ったまま 32x32 のドット絵にする。
元の絵の形（アルファ）を縮めて、輪郭・左上の光・右下の影を足す。色は元の絵の色から作る。
出力は同じフォルダの icon_resource_<名前>_dot.png。
使い方: python3 IconGen/resource_icons.py [プレビューの出力先]
"""
import sys
from collections import Counter
from PIL import Image

DIR = "Assets/Texture/icon/resource/"
NAMES = ["AA_cell", "BB_seed", "CC_shell", "DD_extract", "EE", "FF_core"]
SIZE = 32
INNER = 30  # 輪郭の 1 ドットを外に足すので、形は 30 ドットに収める


def mix(c, d, t):
    return tuple(round(c[i] + (d[i] - c[i]) * t) for i in range(3)) + (255,)


def base_color(img):
    px = [p[:3] for p in img.getdata() if p[3] > 250]
    return Counter(px).most_common(1)[0][0]


def shape_mask(img, inner=INNER, size=SIZE):
    """形を inner に収まるよう縮め、面積の半分以上が塗られたドットを形とする。"""
    a = img.getchannel("A")
    l, t, r, b = a.getbbox()
    w, h = r - l, b - t
    side = max(w, h)
    sq = Image.new("L", (side, side), 0)
    sq.paste(a.crop((l, t, r, b)), ((side - w) // 2, (side - h) // 2))
    small = sq.resize((inner, inner), Image.BOX)
    off = (size - inner) // 2
    m = [[False] * size for _ in range(size)]
    for y in range(inner):
        for x in range(inner):
            m[y + off][x + off] = small.getpixel((x, y)) >= 128
    return m


def render(name):
    return render_shape(name, INNER)


def render_shape(name, inner, dim=0.0):
    """形を inner ドットに縮めた絵（輪郭の分だけ 2 ドット大きい）。dim で暗くする（奥に置くとき）。
    元の絵は old/ に移したので、そちらを読む。"""
    size = inner + 2
    src = Image.open(DIR + f"old/icon_resource_{name}.png").convert("RGBA")
    base = base_color(src) + (255,)
    if dim > 0:
        base = mix(base, (20, 18, 40), dim)
    light = mix(base, (255, 255, 255), 0.45)
    shade = mix(base, (0, 0, 0), 0.28)
    outline = mix(base, (20, 18, 40), 0.72)
    hi = mix(base, (255, 255, 255), 0.8)

    m = shape_mask(src, inner, size)
    inside = lambda x, y: 0 <= x < size and 0 <= y < size and m[y][x]
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    px = out.load()

    for y in range(size):
        for x in range(size):
            if inside(x, y):
                c = base
                # 右下が外なら影（2 ドット幅）、左上が外なら光
                if not inside(x + 1, y + 1) or not inside(x + 1, y) or not inside(x, y + 1):
                    c = shade
                elif not inside(x + 2, y + 2):
                    c = shade
                elif not inside(x - 1, y - 1) or not inside(x - 1, y) or not inside(x, y - 1):
                    c = light
                px[x, y] = c
            elif any(inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = outline

    # つや：形の左上寄りで、まわりが内側の場所に小さな光を置く
    best = None
    for y in range(size):
        for x in range(size):
            if all(inside(x + dx, y + dy) for dx in range(-2, 4) for dy in range(-2, 4)):
                if px[x, y] == base and px[x + 1, y] == base and px[x, y + 1] == base:
                    if best is None or x + y < best[0] + best[1]:
                        best = (x, y)
    if best:
        x, y = best
        px[x, y] = hi
        px[x + 1, y] = light
        px[x, y + 1] = light
    return out


def main():
    imgs = []
    for n in NAMES:
        img = render(n)
        path = DIR + f"icon_resource_{n}_dot.png"
        img.save(path)
        print("saved", path)
        imgs.append(img)
    if len(sys.argv) > 1:
        z = 8
        sheet = Image.new("RGBA", (SIZE * z * len(imgs) + 16 * (len(imgs) + 1), SIZE * z + 32), (58, 60, 72, 255))
        for i, img in enumerate(imgs):
            sheet.alpha_composite(img.resize((SIZE * z, SIZE * z), Image.NEAREST), (16 + i * (SIZE * z + 16), 16))
        sheet.save(sys.argv[1])


if __name__ == "__main__":
    main()
