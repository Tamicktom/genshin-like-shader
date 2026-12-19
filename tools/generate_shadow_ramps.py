#!/usr/bin/env python3
"""Author Genshin-style shadow ramps (one PNG per character).

Layout (matches genshin_toon.gdshader `shadow_ramp_tex`):
- width 256, one row per material ID, ROW_HEIGHT px tall (sampled at row centre);
- U = 0 deep shadow (far from the terminator), U = 1 at the terminator;
- colours are multipliers on albedo × light, like the old flat ShadowColor.

Each row is a few colour stops. The stop near U ≈ 0.85–1 is a touch lighter and
more saturated, which gives the warm/saturated band Genshin shows where light
meets shadow. Rows shared by every character live in BASE_ROWS; each character
overrides the cloth/accent rows with its own palette.

Material IDs (keep in sync with tools/generate_material_id.py and the presets):
	0 skin   1 hair   2 cloth light   3 cloth dark
	4 metal  5 accent (red/warm)      6 neutral   7 face
"""

from __future__ import annotations

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "looks/ramps"
WIDTH = 256
ROW_HEIGHT = 4
ROW_COUNT = 8

Stop = tuple[float, tuple[float, float, float]]

# (u, (r, g, b)) — sRGB multipliers (same space as ToonPreset.ShadowColor), authored by eye against the lookdev captures.
BASE_ROWS: dict[int, list[Stop]] = {
	# Skin: deep rosy shadow → warm peach edge.
	0: [(0.0, (0.74, 0.58, 0.63)), (0.55, (0.84, 0.68, 0.70)), (0.88, (0.93, 0.76, 0.74)), (1.0, (0.95, 0.81, 0.79))],
	# Hair: cool violet shadow (character override sets the hue).
	1: [(0.0, (0.40, 0.32, 0.60)), (0.55, (0.52, 0.42, 0.72)), (0.88, (0.62, 0.48, 0.80)), (1.0, (0.68, 0.56, 0.84))],
	# Light cloth: lavender shadow keeps whites from turning grey.
	2: [(0.0, (0.60, 0.54, 0.76)), (0.55, (0.70, 0.63, 0.84)), (0.88, (0.80, 0.70, 0.90)), (1.0, (0.86, 0.78, 0.93))],
	# Dark cloth: stays close to 1 so dark albedo does not crush to black.
	3: [(0.0, (0.62, 0.55, 0.78)), (0.55, (0.72, 0.64, 0.86)), (0.88, (0.82, 0.70, 0.92)), (1.0, (0.88, 0.80, 0.95))],
	# Metal / gold: warm brown shadow.
	4: [(0.0, (0.52, 0.42, 0.50)), (0.55, (0.64, 0.52, 0.56)), (0.88, (0.80, 0.62, 0.52)), (1.0, (0.86, 0.72, 0.62))],
	# Accent (reds): saturated warm shadow.
	5: [(0.0, (0.58, 0.40, 0.52)), (0.55, (0.70, 0.48, 0.58)), (0.88, (0.86, 0.56, 0.60)), (1.0, (0.90, 0.66, 0.68))],
	# Neutral fallback: same as the old cloth ShadowColor.
	6: [(0.0, (0.56, 0.48, 0.70)), (0.55, (0.66, 0.56, 0.80)), (0.88, (0.74, 0.62, 0.86)), (1.0, (0.80, 0.70, 0.90))],
	# Face: nearly flat light salmon (face shadow should never look dirty or orange).
	7: [(0.0, (0.84, 0.72, 0.75)), (0.55, (0.88, 0.76, 0.78)), (0.88, (0.92, 0.79, 0.79)), (1.0, (0.94, 0.82, 0.81))],
}

CHARACTERS: dict[str, dict[int, list[Stop]]] = {
	"raiden_shogun": {
		1: [(0.0, (0.38, 0.30, 0.62)), (0.55, (0.50, 0.40, 0.74)), (0.88, (0.62, 0.46, 0.82)), (1.0, (0.68, 0.54, 0.86))],
		2: [(0.0, (0.58, 0.50, 0.76)), (0.55, (0.68, 0.60, 0.86)), (0.88, (0.80, 0.66, 0.92)), (1.0, (0.86, 0.76, 0.95))],
	},
	"ayaka": {
		# Silver-blue hair and blue/white cloth: cooler, bluer shadows.
		1: [(0.0, (0.50, 0.52, 0.72)), (0.55, (0.60, 0.62, 0.82)), (0.88, (0.70, 0.70, 0.90)), (1.0, (0.78, 0.78, 0.93))],
		2: [(0.0, (0.56, 0.58, 0.78)), (0.55, (0.66, 0.68, 0.87)), (0.88, (0.76, 0.76, 0.93)), (1.0, (0.84, 0.84, 0.96))],
		3: [(0.0, (0.60, 0.60, 0.80)), (0.55, (0.70, 0.70, 0.88)), (0.88, (0.80, 0.78, 0.94)), (1.0, (0.88, 0.86, 0.97))],
	},
	"ganyu": {
		1: [(0.0, (0.46, 0.52, 0.74)), (0.55, (0.56, 0.62, 0.84)), (0.88, (0.66, 0.70, 0.92)), (1.0, (0.74, 0.78, 0.95))],
		2: [(0.0, (0.56, 0.58, 0.78)), (0.55, (0.66, 0.68, 0.87)), (0.88, (0.76, 0.76, 0.93)), (1.0, (0.84, 0.84, 0.96))],
		3: [(0.0, (0.62, 0.56, 0.78)), (0.55, (0.72, 0.65, 0.87)), (0.88, (0.82, 0.72, 0.93)), (1.0, (0.88, 0.80, 0.96))],
	},
}


def sample(stops: list[Stop], u: float) -> tuple[float, float, float]:
	if u <= stops[0][0]:
		return stops[0][1]
	for (u0, c0), (u1, c1) in zip(stops, stops[1:]):
		if u <= u1:
			t = (u - u0) / max(u1 - u0, 1e-6)
			# Smoothstep between stops keeps the gradient free of visible kinks.
			t = t * t * (3.0 - 2.0 * t)
			return tuple(a + (b - a) * t for a, b in zip(c0, c1))  # type: ignore[return-value]
	return stops[-1][1]


def to_srgb8(v: float) -> int:
	# Stops are authored like the old ShadowColor inspector values: sRGB, decoded
	# to linear by the `source_color` hint on shadow_ramp_tex. Store them as-is.
	return int(round(min(max(v, 0.0), 1.0) * 255.0))


def build(rows: dict[int, list[Stop]]) -> Image.Image:
	img = Image.new("RGB", (WIDTH, ROW_HEIGHT * ROW_COUNT))
	px = img.load()
	for row in range(ROW_COUNT):
		stops = rows[row]
		for x in range(WIDTH):
			u = (x + 0.5) / WIDTH
			color = tuple(to_srgb8(c) for c in sample(stops, u))
			for y in range(row * ROW_HEIGHT, (row + 1) * ROW_HEIGHT):
				px[x, y] = color
	return img


def main() -> None:
	OUT_DIR.mkdir(parents=True, exist_ok=True)
	for name, overrides in CHARACTERS.items():
		rows = dict(BASE_ROWS)
		rows.update(overrides)
		out = OUT_DIR / f"{name}_ramp.png"
		build(rows).save(out)
		print(f"wrote {out.relative_to(ROOT)}")


if __name__ == "__main__":
	main()
