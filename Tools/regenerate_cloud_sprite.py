"""Regenerate Cloud.png cartoon sprite (body + shading + outline)."""
from __future__ import annotations

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets" / "Cloud.png"
SKY = (232, 240, 248, 255)
FILL = (248, 252, 255, 255)
SHADE = (205, 228, 250, 255)
OUTLINE = (118, 168, 228, 255)


def main() -> None:
    w, h = 1536, 1024
    img = Image.new("RGBA", (w, h), SKY)
    draw = ImageDraw.Draw(img)

    cx, cy = w // 2, int(h * 0.52)
    blobs = [
        (cx - 280, cy + 40, 320, 200),
        (cx + 250, cy + 30, 300, 190),
        (cx - 80, cy - 60, 360, 220),
        (cx + 120, cy + 80, 280, 170),
        (cx - 320, cy - 20, 240, 160),
        (cx + 340, cy - 10, 250, 165),
        (cx, cy + 20, 420, 230),
    ]

    for ex, ey, rx, ry in blobs:
        draw.ellipse((ex - rx, ey - ry, ex + rx, ey + ry), fill=SHADE)

    for ex, ey, rx, ry in blobs:
        draw.ellipse((ex - rx, ey - ry - 18, ex + rx, ey + ry - 10), fill=FILL)

    # outline strokes
    for ex, ey, rx, ry in blobs:
        draw.ellipse((ex - rx, ey - ry, ex + rx, ey + ry), outline=OUTLINE, width=6)

    arr = np.array(img)
    print("Generated opaque pixels:", (arr[:, :, 3] > 128).sum())
    img.save(OUT)
    print("Saved", OUT)


if __name__ == "__main__":
    main()
