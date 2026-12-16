from PIL import Image, ImageDraw, ImageFilter
from pathlib import Path
import math

SIZE = 512
out = Path("src/Raptor/Assets")
out.mkdir(parents=True, exist_ok=True)

# Deep navy rounded-square tile with a subtle radial blue glow.
im = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
d.rounded_rectangle((12, 12, 500, 500), radius=112, fill=(7, 15, 31, 255), outline=(34, 178, 255, 255), width=10)

glow = Image.new("RGBA", im.size, (0, 0, 0, 0))
gd = ImageDraw.Draw(glow)
gd.ellipse((70, 45, 442, 420), fill=(0, 122, 255, 75))
glow = glow.filter(ImageFilter.GaussianBlur(75))
im = Image.alpha_composite(im, glow)
d = ImageDraw.Draw(im)

# Rocket exhaust.
d.polygon([(256, 476), (202, 344), (240, 365), (256, 312), (272, 365), (310, 344)], fill=(255, 92, 34, 255))
d.polygon([(256, 443), (226, 354), (256, 377), (286, 354)], fill=(255, 206, 84, 255))

# Swept raptor-like rocket fins.
d.polygon([(174, 190), (52, 345), (190, 302), (224, 246)], fill=(12, 75, 135, 255), outline=(43, 205, 255, 255))
d.polygon([(338, 190), (460, 345), (322, 302), (288, 246)], fill=(12, 75, 135, 255), outline=(43, 205, 255, 255))
d.line([(171, 225), (105, 309), (184, 280)], fill=(36, 195, 248, 255), width=12)
d.line([(341, 225), (407, 309), (328, 280)], fill=(36, 195, 248, 255), width=12)

# Main rocket fuselage.
d.polygon([(256, 44), (326, 128), (370, 256), (344, 374), (256, 430), (168, 374), (142, 256), (186, 128)],
          fill=(11, 30, 59, 255), outline=(47, 204, 255, 255))
d.polygon([(256, 44), (326, 128), (256, 164), (186, 128)], fill=(12, 116, 177, 255), outline=(115, 232, 255, 255))
d.line([(256, 57), (256, 147)], fill=(180, 245, 255, 255), width=7)

# Dark visor and fierce raptor eyes.
d.polygon([(164, 190), (256, 160), (348, 190), (330, 276), (256, 326), (182, 276)],
          fill=(2, 10, 24, 255), outline=(27, 158, 222, 255))
d.polygon([(183, 215), (240, 232), (219, 261), (185, 249)], fill=(70, 236, 255, 255))
d.polygon([(329, 215), (272, 232), (293, 261), (327, 249)], fill=(70, 236, 255, 255))
d.polygon([(256, 235), (293, 278), (256, 312), (219, 278)], fill=(182, 230, 255, 255), outline=(36, 165, 228, 255))

# Armor highlights and central energy core.
d.line([(184, 284), (205, 354), (237, 389)], fill=(34, 180, 239, 255), width=12)
d.line([(328, 284), (307, 354), (275, 389)], fill=(34, 180, 239, 255), width=12)
d.rounded_rectangle((246, 330, 266, 395), radius=9, fill=(85, 239, 255, 255))

# Export crisp multi-resolution Windows icon.
im = im.resize((256, 256), Image.Resampling.LANCZOS)
im.save(out / "Raptor.ico", format="ICO", sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
print(f"Created {out / 'Raptor.ico'}")
