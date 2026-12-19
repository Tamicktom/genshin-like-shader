#!/usr/bin/env python3
"""Author a stylised metal matcap (Genshin "MetalMap"-like) as greyscale.

genshin_toon.gdshader samples it with the view-space normal
(uv = n.xy * 0.5 + 0.5, v flipped), so the image is a sphere seen from the
camera: centre = surfaces facing the viewer, rim = grazing angles.

Look: a soft bright core slightly above centre, a crisp bright band across the
upper half (the painted "reflection line" on Genshin gold), a dark band below
it and a dark rim. Values are data (0–1), not colour: the shader maps them
through metal_dark_color → metal_light_color.

	python3 tools/generate_metal_matcap.py   # → materials/textures/metal_matcap.png
"""

from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "materials/textures/metal_matcap.png"
SIZE = 256


def smoothstep(a: float, b: float, x: float) -> float:
	t = min(max((x - a) / (b - a), 0.0), 1.0)
	return t * t * (3.0 - 2.0 * t)


def value(u: float, v: float) -> float:
	# Sphere coords in [-1, 1], +y up.
	x = u * 2.0 - 1.0
	y = 1.0 - v * 2.0
	r = math.sqrt(x * x + y * y)
	if r > 1.0:
		return 0.15
	# Base: soft dome, brighter toward the upper-left key.
	core = 1.0 - smoothstep(0.0, 1.0, math.hypot(x + 0.15, y - 0.25))
	base = 0.28 + 0.42 * core
	# Bright reflection band (sky) bending with the sphere.
	band_y = 0.32 - 0.18 * x * x
	band = 1.0 - smoothstep(0.03, 0.11, abs(y - band_y))
	# Dark band below (ground reflection), softer.
	dark_y = -0.18 - 0.1 * x * x
	dark = 1.0 - smoothstep(0.05, 0.28, abs(y - dark_y))
	# Darken the rim (grazing angles read as deep metal).
	rim = smoothstep(0.72, 1.0, r)
	val = base + 0.5 * band - 0.22 * dark - 0.25 * rim
	return min(max(val, 0.0), 1.0)


def main() -> None:
	img = Image.new("L", (SIZE, SIZE))
	px = img.load()
	for j in range(SIZE):
		for i in range(SIZE):
			px[i, j] = int(round(value((i + 0.5) / SIZE, (j + 0.5) / SIZE) * 255.0))
	img = img.filter(ImageFilter.GaussianBlur(1.0))
	OUT.parent.mkdir(parents=True, exist_ok=True)
	img.save(OUT)
	print(f"wrote {OUT.relative_to(ROOT)}")


if __name__ == "__main__":
	main()
