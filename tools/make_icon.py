"""Draws the Icon Forge icon: a white anvil with orange sparks on a tile graded from dark navy to
blue, the colours of the app's title bar. Writes src/IconForge.Desktop/app.ico (every Windows size)
and tools/app-512.png. Needs Python with Pillow:  python tools/make_icon.py"""
from pathlib import Path
from PIL import Image, ImageDraw

S = 1024  # master canvas; each size is resampled from it
ROOT = Path(__file__).resolve().parent.parent
NAVY, BLUE = (10, 31, 68), (47, 123, 203)
SPARK, SPARK_HOT = (255, 159, 28), (255, 214, 102)


def tile():
    """Rounded square with a diagonal navy-to-blue gradient."""
    small = 256
    g = Image.new("RGB", (small, small))
    px = g.load()
    for y in range(small):
        for x in range(small):
            t = (x * 0.35 + y * 0.65) / (small - 1)
            px[x, y] = tuple(int(NAVY[i] + (BLUE[i] - NAVY[i]) * t) for i in range(3))
    g = g.resize((S, S), Image.BICUBIC).convert("RGBA")
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle((32, 32, S - 32, S - 32), radius=200, fill=255)
    g.putalpha(mask)
    return g


def anvil(d):
    """Horn to the left, face on top, waist, then a wide foot."""
    white = (255, 255, 255, 255)
    # face and horn
    d.polygon([(150, 470), (330, 450), (330, 430), (830, 430), (830, 560), (720, 560),
               (330, 560), (300, 530)], fill=white)
    d.rounded_rectangle((330, 430, 830, 560), radius=22, fill=white)
    # waist
    d.polygon([(420, 560), (740, 560), (690, 680), (470, 680)], fill=white)
    # foot
    d.rounded_rectangle((350, 680, 810, 790), radius=26, fill=white)


def sparks(d):
    """A burst above the face where the hammer strikes."""
    import math
    cx, cy = 600, 360
    for angle, length, width in [(-150, 170, 34), (-120, 200, 38), (-90, 220, 42), (-60, 200, 38), (-30, 170, 34)]:
        a = math.radians(angle)
        x2, y2 = cx + length * math.cos(a), cy + length * math.sin(a)
        d.line((cx, cy, x2, y2), fill=SPARK, width=width)
        d.ellipse((x2 - width / 2, y2 - width / 2, x2 + width / 2, y2 + width / 2), fill=SPARK)
    d.ellipse((cx - 52, cy - 52, cx + 52, cy + 52), fill=SPARK_HOT)


def draw():
    img = tile()
    d = ImageDraw.Draw(img)
    sparks(d)
    anvil(d)
    return img


if __name__ == "__main__":
    master = draw()
    master.resize((512, 512), Image.LANCZOS).save(ROOT / "tools" / "app-512.png")
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    frames = [master.resize((n, n), Image.LANCZOS) for n in sizes]
    frames[-1].save(ROOT / "src" / "IconForge.Desktop" / "app.ico", sizes=[(n, n) for n in sizes],
                    append_images=frames[:-1])
    print("Wrote app.ico and tools/app-512.png")
