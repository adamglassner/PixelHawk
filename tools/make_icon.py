"""Generates the PixelHawk icon: src/PixelHawk.Desktop/Assets/pixelhawk.ico + .png and assets/pixelhawk-256.png.
Run: python tools/make_icon.py   (needs Pillow)

A violet tile holding a white photo card (a sunset sky, a sun and two mountains), with a paintbrush laid across its
lower right corner and a few dabs of paint.
"""
from PIL import Image, ImageDraw, ImageFilter
import os

S = 1024
here = os.path.dirname(os.path.abspath(__file__))
root = os.path.dirname(here)


def lerp(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def grad(box, c0, c1, vertical=0.65):
    x0, y0, x1, y1 = box
    g = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    px = g.load()
    for y in range(max(0, int(y0)), min(S, int(y1))):
        for x in range(max(0, int(x0)), min(S, int(x1))):
            t = (x - x0) / (x1 - x0) * (1 - vertical) + (y - y0) / (y1 - y0) * vertical
            px[x, y] = lerp(c0, c1, t)
    return g


def mask_of(draw_fn):
    m = Image.new("L", (S, S), 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def shadow(m, color, blur, offset):
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sh.paste(color, (0, 0), m)
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(blur)), offset)


img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Tile
tile = [96, 96, 928, 928]
tile_mask = mask_of(lambda d: d.rounded_rectangle(tile, radius=196, fill=255))
shadow(mask_of(lambda d: d.rounded_rectangle([110, 130, 914, 934], radius=190, fill=255)), (30, 10, 70, 130), 34, (0, 0))
img.paste(grad(tile, (146, 104, 255, 255), (66, 32, 168, 255)), (0, 0), tile_mask)
hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(hl).ellipse([60, -260, 964, 360], fill=(255, 255, 255, 44))
hl = hl.filter(ImageFilter.GaussianBlur(40))
img.paste(hl, (0, 0), Image.composite(hl.split()[3], Image.new("L", (S, S), 0), tile_mask))

# Photo card (white frame, picture inside)
fx0, fy0, fx1, fy1 = 190, 222, 752, 704
frame = mask_of(lambda d: d.rounded_rectangle([fx0, fy0, fx1, fy1], radius=48, fill=255))
shadow(frame, (25, 8, 60, 160), 26, (0, 18))
img.paste(Image.new("RGBA", (S, S), (255, 255, 255, 255)), (0, 0), frame)
px0, py0, px1, py1 = fx0 + 34, fy0 + 34, fx1 - 34, fy1 - 34
pic = mask_of(lambda d: d.rounded_rectangle([px0, py0, px1, py1], radius=26, fill=255))
img.paste(grad([px0, py0, px1, py1], (255, 170, 120, 255), (250, 100, 150, 255), vertical=1.0), (0, 0), pic)
layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(layer)
d.ellipse([px0 + 300, py0 + 60, px0 + 410, py0 + 170], fill=(255, 238, 170, 255))          # sun
d.polygon([(px0 - 10, py1), (px0 + 170, py0 + 170), (px0 + 360, py1)], fill=(90, 52, 170, 255))   # back mountain
d.polygon([(px0 + 170, py0 + 170), (px0 + 215, py0 + 222), (px0 + 182, py0 + 238), (px0 + 150, py0 + 214), (px0 + 128, py0 + 222)], fill=(236, 226, 255, 255))
d.polygon([(px0 + 190, py1), (px0 + 380, py0 + 230), (px1 + 20, py1)], fill=(56, 28, 128, 255))  # front mountain
img.paste(layer, (0, 0), Image.composite(layer.split()[3], Image.new("L", (S, S), 0), pic))

# Paintbrush across the lower right corner
brush = Image.new("RGBA", (S, S), (0, 0, 0, 0))
b = ImageDraw.Draw(brush)
b.rounded_rectangle([470, 470, 560, 900], radius=45, fill=(255, 196, 70, 255))      # handle
b.rounded_rectangle([462, 400, 568, 490], radius=14, fill=(214, 220, 232, 255))     # ferrule
b.rectangle([462, 430, 568, 444], fill=(170, 178, 196, 255))
b.polygon([(468, 404), (562, 404), (540, 330), (515, 285), (490, 330)], fill=(52, 210, 190, 255))  # bristles + paint
brush = brush.rotate(-38, center=(515, 600), resample=Image.BICUBIC)
bm = brush.split()[3]
shadow(bm, (20, 6, 50, 170), 18, (8, 16))
img.alpha_composite(brush)

# Paint dabs
d = ImageDraw.Draw(img)
d.ellipse([744, 740, 812, 808], fill=(52, 210, 190, 255))
d.ellipse([806, 676, 846, 716], fill=(255, 238, 170, 255))

out_dir = os.path.join(root, "src", "PixelHawk.Desktop", "Assets")
os.makedirs(out_dir, exist_ok=True)
os.makedirs(os.path.join(root, "assets"), exist_ok=True)
small = img.resize((256, 256), Image.LANCZOS)
small.save(os.path.join(out_dir, "pixelhawk.png"))
small.save(os.path.join(root, "assets", "pixelhawk-256.png"))
img.save(os.path.join(out_dir, "pixelhawk.ico"), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
print("icon written")
