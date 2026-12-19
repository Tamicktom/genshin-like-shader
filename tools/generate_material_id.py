#!/usr/bin/env python3
"""Derive per-pixel material-ID maps from character atlases.

Raiden uses reviewed UV regions. Other models use albedo colour heuristics.
The greyscale PNG follows the albedo UV layout, with R = id * 32 (decoded as
round(r * 255 / 32)). Import it lossless, without mipmaps.

IDs match tools/generate_shadow_ramps.py:
	0 skin   1 hair   2 cloth light   3 cloth dark
	4 metal  5 accent (red/warm)      6 neutral   7 face

Fallback classifiers:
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
	("assets/raiden-shogun/source/raiden_shogun 2_5.png", "raiden_weapon", "weapon"),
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


def raiden_ids(albedo: Image.Image, stem: str) -> Image.Image:
	"""Data masks for the 1024px GLB atlases. Coordinates are texels from top left.

	Body, Dress and Legs share a layout but use different islands. Restrict
	colour tests to their respective UV regions, at native resolution. In
	particular the warm swirls in the sleeves are embroidery, never skin.
	"""
	if albedo.size != (1024, 1024):
		raise ValueError(f"{stem}: review UV regions for {albedo.size}")
	is_hair = stem == "raiden_hair"
	ids = Image.new("L", albedo.size, HAIR if is_hair else CLOTH_LIGHT)
	pixels = ids.load()
	rgb = albedo.load()

	def region(box, material, predicate=None):
		x0, y0, x1, y1 = box
		for y in range(y0, y1):
			for x in range(x0, x1):
				if predicate is None or predicate(*rgb[x, y]):
					pixels[x, y] = material

	def gold(r, g, b):
		return r > b + 18 and g > b + 6 and r >= g

	def red(r, g, b):
		return r > g + 32 and g < 90 and b < r

	if stem == "raiden_weapon":
		# Only the warm fittings take the matcap. The dark grip and its
		# painted red wrap share an island with the inlaid gold lines.
		region((0, 0, 1024, 1024), NEUTRAL)
		region((245, 0, 1024, 1024), METAL, gold)
		region((245, 365, 438, 681), ACCENT, red)
		return ids

	if is_hair:
		# Accs and Hair_Accs share this atlas with the braid. Keep the silk
		# tassel, red cords and the iris island out of the reflection mask.
		for box in [(360, 0, 900, 87), (496, 87, 854, 279), (792, 279, 888, 297),
					(922, 211, 1024, 328), (626, 267, 680, 318), (830, 470, 1024, 563)]:
			region(box, METAL, gold)
		region((681, 280, 789, 465), CLOTH_LIGHT, gold)
		for box in [(150, 120, 205, 300), (360, 0, 580, 44), (570, 85, 753, 161),
					(370, 300, 440, 364), (890, 559, 980, 768)]:
			region(box, ACCENT, red)
		return ids

	if stem == "raiden_dress":
		region((736, 492, 770, 590), ACCENT)
		return ids

	# Stockings, gloves and the dark bodice stay on the dark fabric row,
	# including highlights painted into the albedo.
	region((397, 175, 738, 590), CLOTH_DARK)
	region((839, 0, 1024, 590), CLOTH_DARK)
	region((802, 159, 839, 590), CLOTH_DARK)
	region((730, 292, 802, 590), CLOTH_DARK)
	region((370, 479, 606, 700), CLOTH_DARK)
	region((575, 588, 700, 676), CLOTH_DARK)

	def skin(r, g, b):
		return r > 192 and g > 138 and b > 122 and r > b + 8 and g + 6 >= b

	for box in [(465, 136, 732, 291), (602, 291, 730, 475), (506, 452, 599, 589),
				(604, 482, 655, 549), (590, 553, 705, 680), (730, 365, 1024, 511)]:
		region(box, SKIN, skin)
	# Ear interiors and the neck tattoo share the surrounding skin shading.
	region((609, 151, 695, 192), SKIN)
	region((567, 146, 604, 184), SKIN)
	if stem == "raiden_legs":
		return ids

	# Gold armour, clasps and Vision settings. The gold decorations on the
	# bow and kimono remain cloth. Keep the gems themselves non-metallic.
	# The diagonal edge of the armour borders both hands. Pale skin also
	# passes gold(), so clip the search to the armour side of that edge.
	for y in range(178, 457):
		right = min(539, 465 + max(0, y - 196) * 6 // 5)
		region((396, y, right, y + 1), METAL, gold)
	for box in [(701, 277, 795, 394), (680, 586, 783, 709),
				(400, 607, 560, 700), (454, 699, 552, 796), (961, 0, 1024, 169),
				(930, 816, 1024, 999), (846, 753, 940, 799)]:
		region(box, METAL, gold)
	for box in [(394, 52, 606, 122), (725, 53, 838, 286), (401, 507, 510, 622),
				(756, 586, 1024, 806), (500, 819, 1024, 952), (635, 950, 744, 1017)]:
		region(box, ACCENT, red)
	return ids


def build(src: Path, stem: str, mode: str) -> Image.Image:
	albedo = Image.open(src).convert("RGB")
	if stem.startswith("raiden_"):
		return raiden_ids(albedo, stem)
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
		ids = build(ROOT / rel, stem, mode)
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
