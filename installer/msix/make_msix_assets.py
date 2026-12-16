"""Generates the logos of the MSIX package (ATV-29) in installer/msix/Assets.

Usage (from the repository root): py installer/msix/make_msix_assets.py

Same drawing as the "in use" tray icon (tools/TrayIcons/make_tray_icons.py): a red circle with a white outline and a
white dot. Each file is drawn on its own (8x supersampled, then reduced). The file names carry the MRT qualifiers
(scale, targetsize, altform-unplated) that makepri indexes in resources.pri; the manifest names only the base file.
"""

from pathlib import Path

from PIL import Image, ImageDraw

SUPERSAMPLE = 8
OUTPUT = Path(__file__).resolve().parent / "Assets"

WHITE = (255, 255, 255, 255)
RED = (229, 57, 53, 255)  # Same red as the camera on the floating icon.

SCALES = {100: 1.0, 125: 1.25, 150: 1.5, 200: 2.0, 400: 4.0}
TARGET_SIZES = (16, 24, 32, 48, 256)


def draw_mark(width: int, height: int, mark_ratio: float) -> Image.Image:
    """The circle centered on a transparent canvas, with a diameter of mark_ratio of the shorter side."""
    big_w, big_h = width * SUPERSAMPLE, height * SUPERSAMPLE
    image = Image.new("RGBA", (big_w, big_h), (0, 0, 0, 0))
    canvas = ImageDraw.Draw(image)

    diameter = min(big_w, big_h) * mark_ratio
    left, top = (big_w - diameter) / 2, (big_h - diameter) / 2
    outline = max(SUPERSAMPLE, diameter / 16)
    canvas.ellipse((left, top, left + diameter, top + diameter), fill=WHITE)
    canvas.ellipse((left + outline, top + outline, left + diameter - outline, top + diameter - outline), fill=RED)

    radius = diameter * 0.22
    cx, cy = big_w / 2, big_h / 2
    canvas.ellipse((cx - radius, cy - radius, cx + radius, cy + radius), fill=WHITE)

    return image.resize((width, height), Image.Resampling.LANCZOS)


def save(image: Image.Image, name: str) -> None:
    path = OUTPUT / name
    image.save(path, format="PNG")
    print(f"Written {path.name} ({image.width}x{image.height})")


def main() -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for scale, factor in SCALES.items():
        save(draw_mark(round(150 * factor), round(150 * factor), 0.6), f"Square150x150Logo.scale-{scale}.png")
        save(draw_mark(round(44 * factor), round(44 * factor), 0.8), f"Square44x44Logo.scale-{scale}.png")
        save(draw_mark(round(50 * factor), round(50 * factor), 0.9), f"StoreLogo.scale-{scale}.png")
        save(draw_mark(round(620 * factor), round(300 * factor), 0.5), f"SplashScreen.scale-{scale}.png")

    # Taskbar, Start list and notification icons: drawn edge to edge, with and without the plate.
    for size in TARGET_SIZES:
        mark = draw_mark(size, size, 1.0)
        save(mark, f"Square44x44Logo.targetsize-{size}.png")
        save(mark, f"Square44x44Logo.targetsize-{size}_altform-unplated.png")


if __name__ == "__main__":
    main()
