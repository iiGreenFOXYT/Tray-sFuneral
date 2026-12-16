#!/usr/bin/env python3
"""Regenerates every app and Store icon from the brand art.

    pip install pillow
    python scripts/make-icons.py

Reads assets/brand/logo.png and assets/brand/banner.png (never changed) and writes
src/TraysFuneral/Assets/: the MSIX tiles at scale 100 to 400, the Square44x44 targetsize
icons (plain, altform-unplated and altform-lightunplated), TraysFuneral.ico for the exe, and the notification
area icon: TrayIconDark.ico (a white hat, for a dark taskbar) and TrayIconLight.ico (a dark hat, for a light one).
"""

from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
BRAND = ROOT / "assets" / "brand"
OUT = ROOT / "src" / "TraysFuneral" / "Assets"

SCALES = (100, 125, 150, 200, 400)
TARGET_SIZES = (16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256)
ICO_SIZES = (16, 20, 24, 32, 40, 48, 64, 256)
BACKGROUND = (0, 0, 0, 255)

# The notification area icon: Windows asks for 16, 20 and 24 px (100%, 125% and 150%) and 32 px, simple enough to
# read at that size (learn.microsoft.com/windows/win32/uxguide/winenv-notification). The full logo on its black
# plate read as an empty dark square on a dark taskbar, so the tray gets a glyph instead: the logo's top hat with its
# gold band, in the taskbar's own text colour, one file per taskbar theme.
TRAY_SIZES = (16, 20, 24, 32, 40, 48, 64)
TRAY_GOLD = (236, 186, 96, 255)  # The band's colour in assets/brand/logo.png.
TRAY_INKS = {"TrayIconDark.ico": (255, 255, 255, 255), "TrayIconLight.ico": (28, 28, 28, 255)}


def rounded_plate(art: Image.Image, size: int, fill: float) -> Image.Image:
    """The art on a black rounded square, transparent outside the corners.
    The logo's hat and coffin are black, so it always sits on its own black plate."""
    supersample = 4
    big = size * supersample
    mask = Image.new("L", (big, big), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, big - 1, big - 1), radius=round(big * 0.2), fill=255)
    plate = fit(art, (size, size), fill)
    plate.putalpha(mask.resize((size, size), Image.LANCZOS))
    return plate


def fit(art: Image.Image, size: tuple[int, int], fill: float) -> Image.Image:
    """Scales art to cover `fill` of a black canvas on its tighter side and centres it."""
    canvas = Image.new("RGBA", size, BACKGROUND)
    ratio = min(size[0] * fill / art.width, size[1] * fill / art.height)
    scaled = art.resize((max(1, round(art.width * ratio)), max(1, round(art.height * ratio))), Image.LANCZOS)
    canvas.alpha_composite(scaled, ((size[0] - scaled.width) // 2, (size[1] - scaled.height) // 2))
    return canvas


def tray_glyph(size: int, ink: tuple[int, int, int, int]) -> Image.Image:
    """A top hat: crown flaring a little to the top, a gold band, a wide brim. Every edge is snapped to the
    icon's own pixel grid before drawing at 8x, so the small sizes stay sharp instead of blurring to grey."""
    ss = 8
    big = size * ss

    def px(f: float) -> int:
        return round(f * size) * ss

    image = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    crown_top, crown_bottom = px(0.10), px(0.76)
    draw.polygon(
        [(px(0.22), crown_top), (px(0.78), crown_top), (px(0.72), crown_bottom), (px(0.28), crown_bottom)], fill=ink
    )
    draw.rectangle((px(0.27), px(0.56), px(0.73) - 1, px(0.70) - 1), fill=TRAY_GOLD)
    brim = (px(0.04), px(0.72), px(0.96) - 1, px(0.88) - 1)
    draw.rounded_rectangle(brim, radius=(brim[3] - brim[1]) // 2, fill=ink)
    return image.resize((size, size), Image.LANCZOS)


def save(image: Image.Image, name: str) -> None:
    image.save(OUT / name, optimize=True)


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("*.png"):
        old.unlink()

    logo = Image.open(BRAND / "logo.png").convert("RGBA")
    banner = Image.open(BRAND / "banner.png").convert("RGBA")

    for scale in SCALES:
        s = scale / 100
        px = lambda n: round(n * s)
        # Tiles are black squares; the manifest's BackgroundColor is black to match.
        save(rounded_plate(logo, px(44), 0.9), f"Square44x44Logo.scale-{scale}.png")
        save(fit(logo, (px(71), px(71)), 0.85), f"SmallTile.scale-{scale}.png")
        save(fit(logo, (px(150), px(150)), 0.75), f"Square150x150Logo.scale-{scale}.png")
        save(fit(logo, (px(50), px(50)), 0.9), f"StoreLogo.scale-{scale}.png")
        save(fit(banner, (px(310), px(150)), 0.95), f"Wide310x150Logo.scale-{scale}.png")
        save(fit(banner, (px(620), px(300)), 0.9), f"SplashScreen.scale-{scale}.png")

    for size in TARGET_SIZES:
        icon = rounded_plate(logo, size, 0.9)
        save(icon, f"Square44x44Logo.targetsize-{size}.png")
        save(icon, f"Square44x44Logo.targetsize-{size}_altform-unplated.png")
        save(icon, f"Square44x44Logo.targetsize-{size}_altform-lightunplated.png")

    icons = [rounded_plate(logo, size, 0.9) for size in ICO_SIZES]
    # Uncompressed bitmaps load everywhere, including the compiler that embeds the exe icon.
    icons[-1].save(
        OUT / "TraysFuneral.ico", sizes=[(n, n) for n in ICO_SIZES], append_images=icons[:-1], bitmap_format="bmp"
    )

    for name, ink in TRAY_INKS.items():
        glyphs = [tray_glyph(size, ink) for size in TRAY_SIZES]
        glyphs[-1].save(
            OUT / name, sizes=[(n, n) for n in TRAY_SIZES], append_images=glyphs[:-1], bitmap_format="bmp"
        )


if __name__ == "__main__":
    main()
