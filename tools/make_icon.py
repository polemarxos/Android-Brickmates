"""Generates the Brickmates app icon: two paddles (cyan at the bottom, pink at the top) with a block of
neon bricks and a glowing ball between them.

Writes Assets/Brickmates/Icon/icon.png (full icon), icon_bg.png and icon_fg.png
(Android adaptive icon layers). Run: python3 tools/make_icon.py
"""
import os

from PIL import Image, ImageDraw, ImageFilter

S = 1024
SS = 3
W = S * SS
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Brickmates", "Icon")

BG = (10, 10, 24, 255)
ROWS = ["#FF4FD0", "#B25CFF", "#5C7CFF", "#22E3FF", "#7CFF6B", "#FFD84F"]


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def rrect(d, box, r, fill):
    d.rounded_rectangle(box, radius=r, fill=fill)


def foreground(scale):
    """Paddles, bricks and ball, drawn inside a centred square of size scale*W."""
    sharp = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    glow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ds, dg = ImageDraw.Draw(sharp), ImageDraw.Draw(glow)
    c = W / 2
    u = W * scale / 1000.0  # 1000 units across the drawing area

    def X(x):
        return c + (x - 500) * u

    def Y(y):
        return c + (y - 500) * u

    # bricks: 4 rows x 4 columns, with a gap
    bw, bh, g = 190, 70, 26
    x0 = 500 - (4 * bw + 3 * g) / 2
    y0 = 500 - (4 * bh + 3 * g) / 2
    for r in range(4):
        for k in range(4):
            if (r, k) in ((1, 2), (2, 1)):
                continue
            col = hexc(ROWS[(r + 2 * k) % 6])
            box = [X(x0 + k * (bw + g)), Y(y0 + r * (bh + g)), X(x0 + k * (bw + g) + bw), Y(y0 + r * (bh + g) + bh)]
            rrect(dg, [box[0] - 10 * u, box[1] - 10 * u, box[2] + 10 * u, box[3] + 10 * u], 22 * u, col[:3] + (170,))
            rrect(ds, box, 14 * u, col)
    # paddles
    for (y, col) in ((865, "#22E3FF"), (105, "#FF4FD0")):
        box = [X(300), Y(y), X(700), Y(y + 52)]
        rrect(dg, [box[0] - 22 * u, box[1] - 22 * u, box[2] + 22 * u, box[3] + 22 * u], 48 * u, hexc(col, 200))
        rrect(ds, box, 26 * u, hexc(col))
    # ball
    bx, by, br = 640, 760, 40
    dg.ellipse([X(bx - br - 40), Y(by - br - 40), X(bx + br + 40), Y(by + br + 40)], fill=hexc("#22E3FF", 210))
    ds.ellipse([X(bx - br), Y(by - br), X(bx + br), Y(by + br)], fill=(255, 255, 255, 255))
    glow = glow.filter(ImageFilter.GaussianBlur(28 * u))
    return Image.alpha_composite(glow, sharp)


def main():
    os.makedirs(OUT, exist_ok=True)
    bg = Image.new("RGBA", (W, W), BG)
    full = Image.alpha_composite(bg, foreground(0.86))
    full.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon.png"))
    bg.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_bg.png"))
    # adaptive icons are cropped to the middle ~66%: keep the drawing inside it
    foreground(0.6).resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_fg.png"))
    print("icons written to", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
