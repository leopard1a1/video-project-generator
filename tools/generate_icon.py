"""Generate the Video Project Generator application icon.

The script is a developer tool only. The committed assets/app.ico is used by
the build, so the application and CI do not need Python or Pillow.
"""

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw


CANVAS = 1024
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def gradient_background() -> Image.Image:
    top_left = np.array([31, 51, 168], dtype=np.float32)
    bottom_right = np.array([112, 61, 211], dtype=np.float32)
    x = np.linspace(0.0, 1.0, CANVAS, dtype=np.float32)[None, :]
    y = np.linspace(0.0, 1.0, CANVAS, dtype=np.float32)[:, None]
    t = 0.45 * x + 0.55 * y
    rgb = top_left[None, None, :] + (bottom_right - top_left)[None, None, :] * t[:, :, None]
    data = np.zeros((CANVAS, CANVAS, 4), dtype=np.uint8)
    data[:, :, :3] = np.clip(rgb, 0, 255).astype(np.uint8)
    data[:, :, 3] = 255
    image = Image.fromarray(data, "RGBA")

    mask = Image.new("L", (CANVAS, CANVAS), 0)
    mask_draw = ImageDraw.Draw(mask)
    mask_draw.rounded_rectangle([36, 36, 988, 988], radius=224, fill=255)
    image.putalpha(mask)
    return image


def draw_icon() -> Image.Image:
    image = gradient_background()
    draw = ImageDraw.Draw(image)

    # Soft top highlight helps the small sizes feel like a finished app icon.
    highlight = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    highlight_draw = ImageDraw.Draw(highlight)
    highlight_draw.rounded_rectangle([76, 76, 948, 460], radius=180, fill=(255, 255, 255, 28))
    highlight.putalpha(Image.composite(highlight.getchannel("A"), Image.new("L", (CANVAS, CANVAS), 0), image.getchannel("A")))
    image = Image.alpha_composite(image, highlight)
    draw = ImageDraw.Draw(image)

    # White folder silhouette: recognizable as a project folder at 16 px.
    off_white = (248, 250, 255, 255)
    navy = (21, 30, 84, 255)
    orange = (255, 153, 43, 255)

    draw.rounded_rectangle([150, 216, 430, 410], radius=54, fill=off_white)
    draw.rounded_rectangle([150, 286, 874, 812], radius=90, fill=off_white)

    # Dark preview screen inside the folder.
    draw.rounded_rectangle([232, 354, 792, 738], radius=62, fill=navy)

    # Orange play triangle: the main focal point at small sizes.
    draw.polygon([(438, 414), (438, 682), (682, 548)], fill=orange)

    # Two small film perforations on the folder tab.
    for x in (190, 262, 334):
        draw.rounded_rectangle([x, 264, x + 42, 310], radius=9, fill=navy)

    return image


def main() -> None:
    root = Path(__file__).resolve().parent.parent
    assets = root / "assets"
    assets.mkdir(parents=True, exist_ok=True)

    master = draw_icon()
    preview = master.resize((256, 256), Image.Resampling.LANCZOS)
    preview.save(assets / "app-icon-256.png", format="PNG")

    # Pillow assembles all requested sizes into one ICO with a 256px entry.
    master.save(assets / "app.ico", format="ICO", sizes=[(s, s) for s in SIZES])
    print("Generated:", assets / "app.ico")
    print("Preview:", assets / "app-icon-256.png")


if __name__ == "__main__":
    main()
