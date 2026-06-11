"""Bake background pixels to transparent on source PNGs."""
from __future__ import annotations

from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
TARGETS = [
    ROOT / "Assets" / "Character.png",
    ROOT / "Assets" / "Cloud.png",
    ROOT / "Assets" / "Flag.png",
]

CLOUD_SKY_RGB = (232, 240, 248)


def is_neutral_background(rgb: np.ndarray) -> np.ndarray:
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    near_white = (r > 245) & (g > 245) & (b > 245)
    neutral = (np.abs(r.astype(int) - g.astype(int)) < 10) & (
        np.abs(g.astype(int) - b.astype(int)) < 10
    ) & (r > 215) & (r < 253)
    return near_white | neutral


def is_flat_sky_pixel(r: int, g: int, b: int, tol: int = 10) -> bool:
    tr, tg, tb = CLOUD_SKY_RGB
    return abs(int(r) - tr) <= tol and abs(int(g) - tg) <= tol and abs(int(b) - tb) <= tol


def flood_cloud_sky_from_edges(arr: np.ndarray) -> np.ndarray:
    """Remove only flat sky-blue background connected to image borders."""
    h, w = arr.shape[:2]
    rgb = arr[:, :, :3]
    alpha = arr[:, :, 3]
    remove = np.zeros((h, w), dtype=bool)
    visited = np.zeros((h, w), dtype=bool)
    q: deque[tuple[int, int]] = deque()

    for x in range(w):
        q.append((x, 0))
        q.append((x, h - 1))
    for y in range(h):
        q.append((0, y))
        q.append((w - 1, y))

    while q:
        x, y = q.popleft()
        if x < 0 or x >= w or y < 0 or y >= h or visited[y, x]:
            continue
        visited[y, x] = True
        r, g, b = int(rgb[y, x, 0]), int(rgb[y, x, 1]), int(rgb[y, x, 2])
        a = alpha[y, x]

        if a >= 20:
            if is_flat_sky_pixel(r, g, b):
                remove[y, x] = True
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q.append((x + dx, y + dy))
            continue

        # transparent pixel on border path
        remove[y, x] = True
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h:
                q.append((nx, ny))

    return remove


def bake(path: Path) -> None:
    img = Image.open(path).convert("RGBA")
    arr = np.array(img)
    rgb = arr[:, :, :3]

    if path.name.lower() == "cloud.png":
        remove = flood_cloud_sky_from_edges(arr) | is_neutral_background(rgb)
    else:
        remove = is_neutral_background(rgb)

    arr[:, :, 3] = np.where(remove, 0, arr[:, :, 3]).astype(np.uint8)
    Image.fromarray(arr).save(path)
    print(f"Baked alpha: {path} (removed {int(remove.sum())} px)")


def main() -> None:
    for path in TARGETS:
        if path.exists():
            bake(path)
        else:
            print(f"Skip missing: {path}")


if __name__ == "__main__":
    main()
