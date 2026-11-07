#!/usr/bin/env python3
"""Derive per-pixel material-ID maps from albedo atlases (heuristic).

The source models ship without Genshin's lightmap, so the ramp row for each
pixel is guessed from albedo colour. The output is a greyscale PNG in the same
UV layout as the albedo, with R = id * 32 (decoded in genshin_toon.gdshader as
round(r * 255 / 32)). Import it lossless, without mipmaps.

IDs match tools/generate_shadow_ramps.py:
	0 skin   1 hair   2 cloth light   3 cloth dark
	4 metal  5 accent (red/warm)      6 neutral   7 face

Two classifiers:
- "body": skin / gold / red / dark cloth / light cloth;
- "hair": gold / red stay as accessories, everything else is hair.

Usage:
	python3 tools/generate_material_id.py            # every atlas in JOBS
	python3 tools/generate_material_id.py --preview  # also writes *_preview.png
"""

from __future__ import annotations

import colorsys
import sys
from pathlib import Path

from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "looks/material_id"

SKIN, HAIR, CLOTH_LIGHT, CLOTH_DARK, METAL, ACCENT, NEUTRAL, FACE = range(8)

# (albedo path, output stem, classifier)
JOBS: list[tuple[str, str, str]] = [
	("assets/raiden-shogun/source/raiden_shogun 2_1.png", "raiden_hair", "hair"),
	("assets/raiden-shogun/source/raiden_shogun 2_2.png", "raiden_body", "body"),
	("assets/raiden-shogun/source/raiden_shogun 2_3.png", "raiden_dress", "body"),
	("assets/raiden-shogun/source/raiden_shogun 2_4.png", "raiden_legs", "body"),
	("assets/ayaka/source/Ayaka_发.png", "ayaka_hair", "hair"),
	("assets/ayaka/source/Ayaka_服.png", "ayaka_cloth", "body"),
	("assets/ganyu/source/Avatar_Girl_Bow_Ganyu_Tex_Hair_Diffuse.png", "ganyu_hair", "hair"),
	("assets/ganyu/source/Avatar_Girl_Bow_Ganyu_Tex_Body_Diffuse.png", "ganyu_body", "body"),
]

PREVIEW_COLORS = {
	SKIN: (255, 190, 160),
	HAIR: (120, 90, 220),
	CLOTH_LIGHT: (210, 210, 240),
	CLOTH_DARK: (50, 45, 70),
	METAL: (240, 190, 40),
	ACCENT: (220, 40, 60),
	NEUTRAL: (128, 128, 128),
	FACE: (255, 220, 200),
}


def is_skin(h: float, s: float, v: float) -> bool:
	return (h < 35.0 or h > 340.0) and 0.06 < s < 0.5 and v > 0.6


def is_gold(h: float, s: float, v: float, mode: str = "body") -> bool:
	# Hair atlases hold no skin, so pale gold (lower saturation) is safe there.
	smin = 0.22 if mode == "hair" else 0.4
	vmin = 0.5 if mode == "hair" else 0.35
	return 35.0 <= h <= 65.0 and s > smin and v > vmin


def is_accent(h: float, s: float, v: float) -> bool:
	return (h < 25.0 or h > 325.0) and s >= 0.5 and v > 0.2


def classify(rgb: tuple[int, int, int], mode: str) -> int:
	r, g, b = (c / 255.0 for c in rgb)
	h, s, v = colorsys.rgb_to_hsv(r, g, b)
	h *= 360.0
	if is_gold(h, s, v, mode):
		return METAL
	if is_accent(h, s, v):
		return ACCENT
	if mode == "hair":
		return HAIR
	if is_skin(h, s, v):
		return SKIN
	return CLOTH_DARK if v < 0.3 else CLOTH_LIGHT


def build(src: Path, mode: str) -> Image.Image:
	albedo = Image.open(src).convert("RGB")
	# Classify a quarter-res copy (speed + less JPEG-ish noise), then upscale nearest.
	small = albedo.resize((albedo.width // 4, albedo.height // 4), Image.Resampling.BOX)
	ids = Image.new("L", small.size)
	ids.putdata([classify(p, mode) for p in small.get_flattened_data()])
	# Majority vote removes speckles on painted gradients and line art.
	ids = ids.filter(ImageFilter.ModeFilter(5))
	ids = ids.resize(albedo.size, Image.Resampling.NEAREST)
	return ids


def main() -> None:
	preview = "--preview" in sys.argv
	OUT_DIR.mkdir(parents=True, exist_ok=True)
	for rel, stem, mode in JOBS:
		ids = build(ROOT / rel, mode)
		encoded = ids.point(lambda i: i * 32)
		out = OUT_DIR / f"{stem}.png"
		encoded.save(out)
		hist = ids.histogram()[:8]
		total = sum(hist) or 1
		share = " ".join(f"{i}:{100.0 * n / total:.0f}%" for i, n in enumerate(hist) if n)
		print(f"wrote {out.relative_to(ROOT)}  [{share}]")
		if preview:
			pal = Image.new("RGB", ids.size)
			pal.putdata([PREVIEW_COLORS[i] for i in ids.get_flattened_data()])
			pal.save(Path("/tmp") / f"{stem}_preview.png")


if __name__ == "__main__":
	main()
