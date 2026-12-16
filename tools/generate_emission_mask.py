#!/usr/bin/env python3
"""Derive glow (emission) masks for models that ship without Genshin's diffuse alpha.

Ganyu's body diffuse already carries the Genshin glow mask in alpha (only the
Vision gem is 255), so her slot uses EmissionSource = AlbedoAlpha. Raiden and
Ayaka have no such data: this script marks their Vision gems by colour, gated to
UV circles so painted highlights of the same hue (hair streaks) stay dark.
Raiden's weapon uses a separate continuous mask for the blade and violet inlays.

Output: greyscale PNG (R = mask) in the albedo's UV layout, slightly blurred so
the bloom edge is soft. Bind it as LookSlot.EmissionMaskTex (EmissionSource =
MaskTexture). Import lossless; mipmaps are fine.

	python3 tools/generate_emission_mask.py            # all jobs
	python3 tools/generate_emission_mask.py --preview  # also /tmp/*_emission_preview.png
"""

from __future__ import annotations

import colorsys
import sys
from pathlib import Path

from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "looks/emission"

# (albedo, output stem, hue range in degrees, min saturation, min value, UV circles (u, v, r))
JOBS = [
	# Raiden: Electro Vision tomoe on the body atlas (two copies of the emblem).
	(
		"assets/raiden-shogun/source/raiden_shogun 2_2.png",
		"raiden_body",
		(250.0, 310.0), 0.35, 0.2,
		[(0.481, 0.725, 0.03), (0.943, 0.897, 0.03)],
	),
	# Ayaka: Cryo Vision gem on the cloth atlas.
	(
		"assets/ayaka/source/Ayaka_服.png",
		"ayaka_cloth",
		(165.0, 210.0), 0.3, 0.7,
		[(0.05, 0.675, 0.05)],
	),
]


def in_circles(u: float, v: float, circles: list[tuple[float, float, float]]) -> bool:
	return any((u - cu) ** 2 + (v - cv) ** 2 <= r * r for cu, cv, r in circles)


def build(src: Path, hue: tuple[float, float], smin: float, vmin: float, circles) -> Image.Image:
	albedo = Image.open(src).convert("RGB")
	w, h = albedo.size
	px = albedo.load()
	mask = Image.new("L", (w, h))
	out = mask.load()
	for cu, cv, r in circles:
		x0, x1 = max(int((cu - r) * w), 0), min(int((cu + r) * w) + 1, w)
		y0, y1 = max(int((cv - r) * h), 0), min(int((cv + r) * h) + 1, h)
		for y in range(y0, y1):
			for x in range(x0, x1):
				u, v = (x + 0.5) / w, (y + 0.5) / h
				if not in_circles(u, v, circles):
					continue
				hh, ss, vv = colorsys.rgb_to_hsv(*(c / 255.0 for c in px[x, y]))
				if hue[0] <= hh * 360.0 <= hue[1] and ss >= smin and vv >= vmin:
					out[x, y] = 255
	return mask.filter(ImageFilter.GaussianBlur(1.5))


def raiden_weapon(albedo: Image.Image) -> Image.Image:
	"""Keep the blade pattern legible in shadow and isolate the violet inlays."""
	if albedo.size != (1024, 1024):
		raise ValueError("Review Raiden weapon UV layout")
	mask = Image.new("L", albedo.size)
	out = mask.load()
	for i, (r, g, b) in enumerate(albedo.get_flattened_data()):
		y, x = divmod(i, albedo.width)
		if x < 255 and b > 150 and b >= r:
			# The blade has a lavender field and near-white painted strokes.
			out[x, y] = 128 + max(0, g - 135) // 2
		elif b > 175 and b > g + 15 and r > g + 10:
			# Violet motifs at the guard and pink gems embedded in the hilt.
			out[x, y] = 190 if g < 185 else 155
	return mask.filter(ImageFilter.GaussianBlur(0.8))


def main() -> None:
	preview = "--preview" in sys.argv
	OUT_DIR.mkdir(parents=True, exist_ok=True)
	weapon = Image.open(ROOT / "assets/raiden-shogun/source/raiden_shogun 2_5.png").convert("RGB")
	mask = raiden_weapon(weapon)
	mask.save(OUT_DIR / "raiden_weapon.png")
	print("wrote looks/emission/raiden_weapon.png")
	if preview:
		Image.composite(Image.new("RGB", weapon.size, (255, 0, 255)), weapon, mask).save(
			Path("/tmp/raiden_weapon_emission_preview.png"))
	for rel, stem, hue, smin, vmin, circles in JOBS:
		mask = build(ROOT / rel, hue, smin, vmin, circles)
		out = OUT_DIR / f"{stem}.png"
		mask.save(out)
		lit = sum(1 for v in mask.get_flattened_data() if v > 128)
		print(f"wrote {out.relative_to(ROOT)}  ({lit} px > 50%)")
		if preview:
			albedo = Image.open(ROOT / rel).convert("RGB")
			Image.composite(Image.new("RGB", albedo.size, (255, 0, 255)), albedo, mask).save(
				Path("/tmp") / f"{stem}_emission_preview.png")


if __name__ == "__main__":
	main()
