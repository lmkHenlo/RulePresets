"""Build the Thunderstore icon: the Rule Presets pill above eight numbered pills in 4x2.

The eight numbered buttons come from the real in-game capture in tools/icon-assets, so their
corner shape, tan/yellow colours, warm text colour, and Gabarito Black lettering match the
Rules page exactly. The header is drawn from the measured Save/Edit Preset pill: the same
flat fill, a 20px corner radius at 52px height, and Gabarito Black lettering. Requires Pillow.
Gabarito is bundled under tools/icon-assets with its SIL Open Font License; the font is only
needed when regenerating this icon.
"""

from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parent.parent
FONT = ROOT / "tools" / "icon-assets" / "Gabarito-wght.ttf"
NUMBER_BUTTONS = ROOT / "tools" / "icon-assets" / "number-buttons.png"
OUTPUT = ROOT / "icon.png"

CANVAS = 1024
CREAM = (255, 249, 235, 255)
TAN = (232, 221, 190, 255)
TEXT = (86, 81, 69, 255)

# Final 256 px layout. The numbered pills are copied at their native 52x52 size.
FINAL_SIZE = 256
PILL_SIZE = 52
PILL_GAP = 8
GRID_LEFT = 12
ROW_TOPS = (105, 165)

# (x, y) of each numbered button inside the 488x80 in-game capture: 1-8 left to right.
NUMBER_BUTTON_ORIGINS = (
    (10, 15), (70, 15), (130, 15), (190, 15),
    (250, 15), (310, 15), (370, 15), (430, 15),
)


def load_font(size: int) -> ImageFont.FreeTypeFont:
    if FONT.exists():
        font = ImageFont.truetype(str(FONT), size)
        try:
            font.set_variation_by_name("Black")
        except OSError:
            pass
        return font

    # Fallback for a checkout without the bundled font.
    for name in ("segoeuib.ttf", "arialbd.ttf"):
        candidate = Path("C:/Windows/Fonts") / name
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


def draw_centered(
    draw: ImageDraw.ImageDraw,
    bounds: tuple[int, int, int, int],
    text: str,
    font: ImageFont.FreeTypeFont,
    fill: tuple[int, int, int, int],
) -> None:
    """Center the visible glyph bounds inside bounds (left, top, right, bottom)."""
    left, top, right, bottom = bounds
    box = draw.textbbox((0, 0), text, font=font)
    width = box[2] - box[0]
    height = box[3] - box[1]
    x = (left + right - width) / 2 - box[0]
    y = (top + bottom - height) / 2 - box[1]
    draw.text((x, y), text, font=font, fill=fill)


def main() -> int:
    if not NUMBER_BUTTONS.exists():
        print(f"Missing in-game number-button capture: {NUMBER_BUTTONS}", file=sys.stderr)
        return 1
    numbers = Image.open(NUMBER_BUTTONS).convert("RGBA")
    if numbers.size != (488, 80):
        print(f"Expected a 488x80 number-button capture, got {numbers.size}", file=sys.stderr)
        return 1

    # Draw the header at 4x, then downsample. The measured Save/Edit Preset pill is a
    # flat tan shape with a corner radius of 0.4 x height and warm dark Gabarito lettering.
    header_width = 224
    header_height = 52
    header_top = 39
    scale = CANVAS // FINAL_SIZE
    header = (
        (FINAL_SIZE - header_width) // 2 * scale,
        header_top * scale,
        (FINAL_SIZE + header_width) // 2 * scale,
        (header_top + header_height) * scale,
    )
    canvas = Image.new("RGBA", (CANVAS, CANVAS), CREAM)
    draw = ImageDraw.Draw(canvas)
    draw.rounded_rectangle(
        header,
        radius=round(header_height * 0.4 * scale),
        fill=TAN,
    )
    draw_centered(draw, header, "Rule Presets", load_font(132), TEXT)
    image = canvas.resize((FINAL_SIZE, FINAL_SIZE), Image.Resampling.LANCZOS)

    # Paste the real buttons at 1:1 so their shape and typography stay untouched.
    for index, (source_x, source_y) in enumerate(NUMBER_BUTTON_ORIGINS):
        button = numbers.crop((source_x, source_y, source_x + PILL_SIZE, source_y + PILL_SIZE))
        column = index % 4
        row = index // 4
        left = GRID_LEFT + column * (PILL_SIZE + PILL_GAP)
        top = ROW_TOPS[row]
        image.paste(button, (left, top))

    image.save(OUTPUT, optimize=True)
    print(f"Wrote {OUTPUT} ({image.size[0]}x{image.size[1]})")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except ModuleNotFoundError as error:
        print(f"Pillow is required to build the icon: {error}", file=sys.stderr)
        raise SystemExit(1)
