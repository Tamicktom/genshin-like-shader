#!/usr/bin/env python3
"""Check face/neck continuity on both sides and every captured light yaw.

With no arguments, checks all three characters' light sweeps, high sun, and
Ganyu/Ayaka low views. Raiden's existing low views remain visual checks. An image
argument checks that framing only. Companion rampid, neckblend and noneckblend
captures are inferred from its name, or supplied explicitly. The boundary is
located by material IDs over the whole image; no camera-specific ROI is used.
"""

from __future__ import annotations

import argparse
from pathlib import Path
from statistics import median

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
CAPTURES = ROOT / "screenshots/lookdev"
OFFSETS = ((-4, -4), (0, -4), (4, -4), (-4, 0), (4, 0), (-4, 4), (0, 4), (4, 4))


def near(color: tuple[int, ...], target: tuple[int, int, int]) -> bool:
	return max(abs(a - b) for a, b in zip(color, target)) < 4


def check(image_path: Path, ids_path: Path, weights_path: Path, before_path: Path) -> bool:
	paths = (image_path, ids_path, weights_path, before_path)
	missing = [str(path) for path in paths if not path.is_file()]
	if missing:
		print("FAIL: missing captures: " + ", ".join(missing))
		return False
	images = [Image.open(path).convert("RGB") for path in paths]
	width, height = images[0].size
	if any(image.size != (width, height) for image in images):
		print("FAIL: captures have mismatched dimensions")
		return False
	color, ids, weights, before = [list(image.get_flattened_data()) for image in images]
	face = [near(pixel, (196, 196, 196)) for pixel in ids]
	skin = [near(pixel, (255, 124, 124)) for pixel in ids]

	def clear_of_silhouette(i: int) -> bool:
		# The ID pass has the compositor off. Reject endpoints where other
		# geometry or the background can ink the production colour. Allow
		# one antialiased pixel between the two valid materials.
		return all(
			face[i + d] or skin[i + d] or face[i + 2*d] or skin[i + 2*d]
			for d in (-1, 1, -width, width)
		)

	pairs = []
	for i, is_face in enumerate(face):
		if not is_face:
			continue
		x, y = i % width, i // width
		if not (2 <= x < width - 2 and 2 <= y < height - 2):
			continue
		for dx, dy in OFFSETS:
			if 2 <= x + dx < width - 2 and 2 <= y + dy < height - 2:
				j = i + dy * width + dx
				if skin[j] and clear_of_silhouette(i) and clear_of_silhouette(j):
					pairs.append((i, j))
	if len(pairs) < 20:
		print(f"FAIL: {image_path.stem}: too few face/neck pairs ({len(pairs)})")
		return False

	def jump(pixels: list[tuple[int, ...]]) -> float:
		return median(sum(abs(a - b) for a, b in zip(pixels[i], pixels[j])) / 3.0 for i, j in pairs)

	after_jump = jump(color)
	before_jump = jump(before)
	print(f"{image_path.stem}: pairs={len(pairs)}, median RGB jump={after_jump:.2f}, baseline={before_jump:.2f}")
	# Also require an improvement where the baseline has measurable contrast:
	# an old seam under favorable light must not pass merely because it is dim.
	if after_jump >= 12.0 or (before_jump >= 4.0 and after_jump > max(2.0, before_jump * 0.5)):
		print("FAIL: face/neck discontinuity, or no improvement over the baseline")
		return False
	if before_jump < 4.0:
		print("NOTE: baseline contrast too low to demonstrate improvement under this light")

	maximum_step = 0
	# Discard the two-pixel silhouette/hull fringe. Its production outline is
	# deliberately coloured even in debug view 12; treating it as mask data
	# yields false gaps at necklace/hair occlusions. Internal gaps remain skin
	# on both sides and are still checked (no per-camera ROI).
	interior = [False] * len(skin)
	for y in range(2, height - 2):
		for x in range(2, width - 2):
			i = y * width + x
			interior[i] = skin[i] and all(skin[i + dy * width + dx] for dy in range(-2, 3) for dx in range(-2, 3))
	for i, is_skin in enumerate(interior):
		if not is_skin:
			continue
		for j in (i + 1 if i % width + 1 < width else i, i + width if i + width < len(skin) else i):
			if interior[j]:
				maximum_step = max(maximum_step, abs(weights[i][0] - weights[j][0]))
	# Both Body and Legs contain neck geometry; missing either projection can
	# leave cutouts inside the band despite a continuous immediate jaw boundary.
	if maximum_step >= 64:
		print(f"FAIL: hard gaps inside the neck transition (adjacent jump {maximum_step})")
		return False
	return True


def main() -> int:
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("image", nargs="?", type=Path)
	parser.add_argument("--characters", nargs="+", choices=("raiden", "ganyu", "ayaka"), default=("raiden", "ganyu", "ayaka"))
	parser.add_argument("--ids", type=Path)
	parser.add_argument("--weights", type=Path)
	parser.add_argument("--before", type=Path)
	args = parser.parse_args()
	if args.image is None and any((args.ids, args.weights, args.before)):
		parser.error("capture overrides require an image argument")
	paths = [args.image] if args.image else [
		CAPTURES / f"{character}_face_neck_{side}{light}_ramp.png"
		for character in args.characters for side in ("r", "l") for light in ("", "_m120", "_m60", "_p90")
	]
	if not args.image:
		paths.extend(
			CAPTURES / f"{character}_face_neck_{view}_ramp.png"
			for character in args.characters
			for view in (("r_high", "l_high") if character == "raiden" else ("r_high", "l_high", "r_low", "l_low"))
		)
	passed = True
	for path in paths:
		prefix = path.stem.rsplit("_", 1)[0]
		passed = check(
			path,
			args.ids or path.with_name(f"{prefix}_rampid.png"),
			args.weights or path.with_name(f"{prefix}_neckblend.png"),
			args.before or path.with_name(f"{prefix}_noneckblend.png"),
		) and passed
	print("PASS: face/neck continuity across the requested captures" if passed else "FAIL: face/neck regression")
	return 0 if passed else 2


if __name__ == "__main__":
	raise SystemExit(main())
