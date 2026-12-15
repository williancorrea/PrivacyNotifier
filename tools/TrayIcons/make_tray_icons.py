"""Generates the tray icons of the App (ATV-15): multi-resolution .ico files (16, 20, 24, 32 px).

Usage (from the repository root): py tools/TrayIcons/make_tray_icons.py

Each size is drawn on its own (8x supersampled, then reduced), so the small sizes stay sharp. The white outline keeps the
icons visible on light and dark taskbars; the states differ by the glyph too, not only by the color:
- tray-idle.ico: dark circle with a hollow white ring (nothing in use).
- tray-active.ico: red circle with a filled white dot (camera or microphone in use).
"""

from pathlib import Path

from PIL import Image, ImageDraw

SIZES = (16, 20, 24, 32)
SUPERSAMPLE = 8
OUTPUT = Path(__file__).resolve().parents[2] / "src" / "CamMicIndicator.App" / "Assets"

WHITE = (255, 255, 255, 255)
IDLE_FILL = (48, 48, 48, 255)
ACTIVE_FILL = (229, 57, 53, 255)  # Same red as the camera on the floating icon.


def draw(size: int, fill: tuple[int, int, int, int], filled_dot: bool) -> Image.Image:
    big = size * SUPERSAMPLE
    image = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    canvas = ImageDraw.Draw(image)

    outline = max(1, round(size / 16)) * SUPERSAMPLE
    canvas.ellipse((0, 0, big - 1, big - 1), fill=WHITE)
    canvas.ellipse((outline, outline, big - 1 - outline, big - 1 - outline), fill=fill)

    center = big / 2
    radius = big * 0.22
    box = (center - radius, center - radius, center + radius, center + radius)
    if filled_dot:
        canvas.ellipse(box, fill=WHITE)
    else:
        canvas.ellipse(box, outline=WHITE, width=max(1, round(size / 12)) * SUPERSAMPLE)

    return image.resize((size, size), Image.Resampling.LANCZOS)


def save(name: str, fill: tuple[int, int, int, int], filled_dot: bool) -> None:
    images = [draw(size, fill, filled_dot) for size in SIZES]
    largest = images[-1]
    path = OUTPUT / name
    largest.save(
        path,
        format="ICO",
        sizes=[(size, size) for size in SIZES],
        append_images=images[:-1],
        bitmap_format="bmp",
    )
    print(f"Written {path}")


def main() -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    save("tray-idle.ico", IDLE_FILL, filled_dot=False)
    save("tray-active.ico", ACTIVE_FILL, filled_dot=True)


if __name__ == "__main__":
    main()
