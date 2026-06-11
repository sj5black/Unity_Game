"""Rebuild cloud body volume from remaining outline alpha."""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
CLOUD_PATH = ROOT / "Assets" / "Cloud.png"
FILL_RGB = np.array([248, 252, 255], dtype=np.uint8)
SHADE_RGB = np.array([215, 235, 252], dtype=np.uint8)
OUTLINE_DARK = 150  # keep existing darker outline pixels


def dilate_mask(mask: np.ndarray, iterations: int) -> np.ndarray:
    h, w = mask.shape
    out = mask.copy()
    for _ in range(iterations):
        grown = out.copy()
        ys, xs = np.where(out)
        for y, x in zip(ys, xs):
            y0, y1 = max(0, y - 1), min(h, y + 2)
            x0, x1 = max(0, x - 1), min(w, x + 2)
            grown[y0:y1, x0:x1] = True
        out = grown
    return out


def fill_holes(mask: np.ndarray) -> np.ndarray:
    h, w = mask.shape
    filled = mask.copy()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if filled[y, x]:
                continue
            if filled[y - 1, x] and filled[y + 1, x] and filled[y, x - 1] and filled[y, x + 1]:
                filled[y, x] = True
    return filled


def main() -> None:
    img = Image.open(CLOUD_PATH).convert("RGBA")
    arr = np.array(img)
    outline = arr[:, :, 3] > 128

    print(f"Before restore opaque: {outline.sum()}")

    body = fill_holes(dilate_mask(outline, 26))
    restored = body & ~outline

    arr[restored] = np.concatenate([FILL_RGB, [255]])
    # bottom shading band inside restored area
    h = arr.shape[0]
    for y in range(h):
        if y < h * 0.42:
            continue
        row = restored[y]
        arr[y, row] = np.where(
            row[:, None],
            np.concatenate([SHADE_RGB, [255]]),
            arr[y, row],
        )

    # preserve darker outline strokes
    dark = outline & (arr[:, :, 0].astype(int) < OUTLINE_DARK)
    # outlines already in arr from original

    out = Image.fromarray(arr)
    out.save(CLOUD_PATH)
    print(f"After restore opaque: {(arr[:, :, 3] > 128).sum()}")


if __name__ == "__main__":
    main()
