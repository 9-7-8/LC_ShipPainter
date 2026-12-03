"""python -I tools/make_icon.py: draws release/icon.png (256x256): the ship from the side, its hull half painted pink with
hearts, a paint roller rolling the colour on. Drawn at 4x and shrunk, for smooth edges."""
import math, os
from PIL import Image, ImageDraw

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 4
W = 256 * S
BG = (29, 31, 36)
GREY, DARK, PINK, PINK2, TEAL, CREAM, ORANGE = (122, 126, 134), (70, 74, 82), (236, 92, 168), (255, 150, 205), (31, 181, 168), (244, 230, 200), (232, 102, 28)

img = Image.new("RGB", (W, W), BG)
d = ImageDraw.Draw(img)

def box(x0, y0, x1, y1, fill, r=0):
    d.rounded_rectangle([x0 * S, y0 * S, x1 * S, y1 * S], radius=r * S, fill=fill)

# the ship, from the side: a long room, a raised cabin at the front, a catwalk and thrusters under it
hull = (28, 92, 214, 178)
box(*hull, GREY, 14)
box(150, 64, 214, 100, GREY, 10)          # cabin
box(18, 178, 228, 186, CREAM, 2)          # catwalk
for x in range(26, 228, 22): box(x, 186, x + 4, 200, CREAM)   # railing posts
box(46, 186, 76, 206, DARK, 4); box(166, 186, 196, 206, DARK, 4)   # thrusters
box(160, 74, 204, 92, (150, 200, 230), 6)  # cabin window

# the painted half: pink with hearts, up to a wavy wet edge
paint = Image.new("L", (W, W), 0)
pd = ImageDraw.Draw(paint)
edge = []
for i in range(0, 101):
    y = 60 + i * 1.5
    edge.append(((128 + 6 * math.sin(i / 6.0)) * S, y * S))
pd.polygon([(0, 60 * S)] + edge + [(0, 210 * S)], fill=255)
mask = Image.new("L", (W, W), 0)
md = ImageDraw.Draw(mask)
md.rounded_rectangle([hull[0] * S, hull[1] * S, hull[2] * S, hull[3] * S], radius=14 * S, fill=255)
md.rounded_rectangle([150 * S, 64 * S, 214 * S, 100 * S], radius=10 * S, fill=255)
layer = Image.new("RGB", (W, W), PINK)
ld = ImageDraw.Draw(layer)

def heart(cx, cy, s, fill):
    pts = []
    for k in range(64):
        t = k / 64 * 2 * math.pi
        x = 16 * math.sin(t) ** 3
        y = -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))
        pts.append(((cx + x * s) * S, (cy + y * s) * S))
    ld.polygon(pts, fill=fill)

for row, y in enumerate(range(104, 180, 24)):
    for x in range(38 + (row % 2) * 14, 140, 28):
        heart(x, y, 0.55, PINK2)
from PIL import ImageChops
img.paste(layer, (0, 0), ImageChops.multiply(paint, mask))
# drips under the wet edge
for x, l in ((112, 10), (124, 16)):
    box(x, 170, x + 5, 170 + l, PINK, 2.5)

# the roller on the wet edge, its frame and grip going up past the cabin
d.line([(150 * S, 114 * S), (164 * S, 114 * S), (164 * S, 48 * S)], fill=CREAM, width=6 * S, joint="curve")
box(157, 12, 171, 50, ORANGE, 6)          # grip
box(97, 100, 155, 128, (150, 40, 100), 11)  # roller, outlined
box(100, 103, 152, 125, PINK, 9)
box(100, 103, 152, 109, PINK2, 4)

img = img.resize((256, 256), Image.LANCZOS)
out = os.path.join(R, "release", "icon.png")
os.makedirs(os.path.dirname(out), exist_ok=True)
img.save(out)
print("icon:", out)
