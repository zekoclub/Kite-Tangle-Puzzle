"""Play Store feature graphic (1024 x 500) for Kite Tangle, built from the game's own art.

Writes Store/feature-graphic-1024x500.png. Run from the project root:
    python3 Tools/gen_feature_graphic.py ["Store name"] ["Tagline"]
Defaults: "Kite Tangle" and "Untangle the strings. Free the kites!".
"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

sys.path.insert(0, "Tools")
from gen_icon import ART, bezier, string, kite  # noqa: E402

W, H = 1024, 500
INK = (42, 26, 18, 255)
CREAM = (255, 248, 234, 255)
COLORS = {  # base, dark (as in gen_icon / LevelDefs.Palette)
    "red": ((224, 83, 61, 255), (184, 57, 42, 255)),
    "yellow": ((242, 184, 49, 255), (201, 144, 24, 255)),
    "blue": ((62, 140, 214, 255), (36, 98, 164, 255)),
    "green": ((86, 176, 92, 255), (52, 128, 60, 255)),
    "magenta": ((204, 76, 160, 255), (150, 46, 116, 255)),
}


def background():
    sky = Image.open(f"{ART}/backgrounds/sky_dusk.png").convert("RGBA")
    sw, sh = sky.size
    crop_h = int(sw * H / W)
    sky = sky.crop((0, int(sh * 0.15), sw, int(sh * 0.15) + crop_h)).resize((W, H), Image.LANCZOS)
    roof = Image.open(f"{ART}/backgrounds/roof_band.png").convert("RGBA")
    roof = roof.resize((W, int(roof.height * W / roof.width)), Image.LANCZOS)
    sky.alpha_composite(roof, (0, H - 70))
    return sky


def spool(layer, name, pos, width):
    s = Image.open(f"{ART}/spools/spool_{name}.png").convert("RGBA")
    s = s.resize((int(width), int(width * s.height / s.width)), Image.LANCZOS)
    layer.alpha_composite(s, (int(pos[0] - s.width / 2), int(pos[1] - s.height * 0.7)))


def tangle(img):
    """Five kites on the right half; their strings cross, drawn bottom layer first."""
    layer = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(layer)
    # (color, spool x, control point, kite anchor, kite width, angle) from the lowest string to the top one
    kites = [
        ("blue", 560, (720, 330), (930, 120), 120, -14),
        ("green", 960, (820, 300), (665, 140), 105, 8),
        ("yellow", 660, (820, 360), (860, 250), 125, -6),
        ("magenta", 880, (740, 390), (775, 285), 110, 12),
        ("red", 760, (900, 260), (965, 330), 105, -18),
    ]
    roof_y = H - 52
    for color, sx, ctrl, anchor, _, _ in kites:
        base, dark = COLORS[color]
        string(d, bezier((sx, roof_y), ctrl, anchor), base, dark, 0.32)
    for color, sx, *_ in kites:
        spool(layer, color, (sx, roof_y), 46)
    for color, _, _, anchor, width, angle in kites:
        kite(layer, color, anchor, width, angle)
    img.alpha_composite(layer)


def text(img, title, tagline):
    bold = ImageFont.truetype("Assets/Resources/Fonts/Baloo2-ExtraBold.ttf", 104)
    semi = ImageFont.truetype("Assets/Resources/Fonts/Baloo2-SemiBold.ttf", 38)
    x, y = 56, 120
    # soft shadow under the title
    shadow = Image.new("RGBA", (W, H))
    ImageDraw.Draw(shadow).text((x + 4, y + 8), title, font=bold, fill=(42, 26, 18, 120))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(6)))
    d = ImageDraw.Draw(img)
    d.text((x, y), title, font=bold, fill=CREAM, stroke_width=7, stroke_fill=INK)
    d.text((x + 4, y + 140), tagline, font=semi, fill=CREAM, stroke_width=4, stroke_fill=INK)


def main():
    title = sys.argv[1] if len(sys.argv) > 1 else "Kite Tangle"
    tagline = sys.argv[2] if len(sys.argv) > 2 else "Untangle the strings. Free the kites!"
    img = background()
    tangle(img)
    text(img, title, tagline)
    img.convert("RGB").save("Store/feature-graphic-1024x500.png")
    print("Store/feature-graphic-1024x500.png written")


if __name__ == "__main__":
    main()
