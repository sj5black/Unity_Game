"""Slice Character.png sprite sheet into individual PNGs and Unity meta rects."""
from __future__ import annotations

import json
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Assets" / "Character.png"
OUT_DIR = ROOT / "Assets" / "Sprites" / "Character"
CHAR_GUID = "16b090e1477eee14b9eba7e6f48bf3c1"

# Row order top-to-bottom (Unity texture Y is bottom-up in meta; we store top-down names)
ANIM_GROUPS = [
    ("idle", 1),
    ("run_right", 6),
    ("run_left", 6),
    ("jump", 6),
    ("fall", 3),
    ("land", 3),
    ("djump", 4),
    ("cloud_idle", 1),
    ("cloud_run", 4),
    ("cloud_jump", 4),
    ("face_normal", 1),
    ("face_happy", 1),
    ("face_surprised", 1),
    ("face_determined", 1),
    ("face_sad", 1),
    ("effect_dust", 1),
    ("effect_speed", 1),
    ("effect_jump", 1),
    ("cloud_small", 1),
    ("cloud_medium", 1),
    ("cloud_large", 1),
]

EXPECTED = sum(c for _, c in ANIM_GROUPS)


def is_background(rgb: np.ndarray) -> np.ndarray:
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    near_white = (r > 248) & (g > 248) & (b > 248)
    checker = (np.abs(r.astype(int) - g.astype(int)) < 8) & (
        np.abs(g.astype(int) - b.astype(int)) < 8
    ) & (r > 220) & (r < 252)
    return near_white | checker


def find_sprites(img: Image.Image) -> list[dict]:
    arr = np.array(img.convert("RGBA"))
    rgb = arr[:, :, :3]
    mask = ~is_background(rgb)
    labeled, count = ndimage.label(mask)
    print(f"Detected {count} raw blobs")

    sprites: list[dict] = []
    h = arr.shape[0]
    for i in range(1, count + 1):
        ys, xs = np.where(labeled == i)
        if len(xs) < 800:
            continue
        x0, x1 = int(xs.min()), int(xs.max()) + 1
        y0, y1 = int(ys.min()), int(ys.max()) + 1
        bw, bh = x1 - x0, y1 - y0
        if bw < 50 or bh < 70:
            continue
        if bh < 95 and bw > bh * 1.6:
            continue
        sprites.append(
            {
                "x": x0,
                "y": y0,
                "w": bw,
                "h": bh,
                "area": len(xs),
                "cy": (y0 + y1) / 2,
            }
        )

    sprites.sort(key=lambda s: (round(s["cy"] / 65), s["x"]))
    return sprites


def assign_names(sprites: list[dict]) -> list[dict]:
    if len(sprites) < EXPECTED:
        print(f"Warning: found {len(sprites)} sprites, expected ~{EXPECTED}")

    named: list[dict] = []
    idx = 0
    for group, count in ANIM_GROUPS:
        for n in range(1, count + 1):
            if idx >= len(sprites):
                break
            s = dict(sprites[idx])
            suffix = "" if count == 1 else f"_{n}"
            s["name"] = f"{group}{suffix}"
            named.append(s)
            idx += 1
    return named


def export_slices(img: Image.Image, sprites: list[dict]) -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    arr = np.array(img.convert("RGBA"))
    h = arr.shape[0]

    for s in sprites:
        x, y, w, hgt = s["x"], s["y"], s["w"], s["h"]
        crop = arr[y : y + hgt, x : x + w].copy()
        # Make near-white transparent
        rgb = crop[:, :, :3]
        bg = is_background(rgb)
        crop[:, :, 3] = np.where(bg, 0, 255).astype(np.uint8)

        out_path = OUT_DIR / f"{s['name']}.png"
        Image.fromarray(crop).save(out_path)

        # Unity sprite rect: origin bottom-left
        unity_y = h - y - hgt
        s["unity_rect"] = [x, unity_y, w, hgt]

    manifest = OUT_DIR / "slices.json"
    manifest.write_text(
        json.dumps({"sprites": sprites}, indent=2),
        encoding="utf-8",
    )
    print(f"Exported {len(sprites)} sprites to {OUT_DIR}")


def build_character_meta(sprites: list[dict], tex_h: int) -> str:
  """Generate Character.png.meta sprite sheet section (Multiple mode)."""
  lines = []
  internal_id = 1000000000
  id_table = []
  for s in sprites:
    internal_id += 1
    x, y, w, h = s["unity_rect"]
    name = s["name"]
    lines.append(
      f"""    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.12}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData: 
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: 
      internalID: {internal_id}
      vertices: []
      indices: 
      edges: []
      weights: []"""
    )
    id_table.append(f"      {name}: {internal_id}")
  return "\n".join(lines), "\n".join(id_table)


def main() -> None:
    img = Image.open(SRC)
    print("Source size:", img.size)
    sprites = find_sprites(img)
    print("Filtered sprites:", len(sprites))
    for i, s in enumerate(sprites[:45]):
        print(f"  {i:2d} x={s['x']:4d} y={s['y']:4d} w={s['w']:4d} h={s['h']:4d}")

    named = assign_names(sprites)
    export_slices(img, named)
    print("Done. Assign names sample:", [s["name"] for s in named[:8]], "...")


if __name__ == "__main__":
    main()
