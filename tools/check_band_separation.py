#!/usr/bin/env python3
"""Report lit/shadow band separation from a final-color capture.

Select the bands independently using the matching grayscale shade pass.
A split by output luminance would guarantee separation even on a flat shader.
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
DEFAULT = ROOT / "screenshots/lookdev/raiden_back_ramp.png"  # --lookdev --lookdev-framings=raiden_back --lookdev-variants=ramp,shade


def main() -> int:
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("image", nargs="?", type=Path, default=DEFAULT)
	parser.add_argument("--shade", type=Path, help="matching shade debug capture")
	args = parser.parse_args()

	path: Path = args.image
	if not path.is_file():
		print(f"missing image: {path}", file=sys.stderr)
		return 1

	shade_path = args.shade or path.with_name(path.stem.removesuffix("_ramp") + "_shade.png")
	if not shade_path.is_file():
		print(f"missing shade capture: {shade_path}", file=sys.stderr)
		return 1
	im = Image.open(path).convert("RGB")
	shade = Image.open(shade_path).convert("RGB")
	if im.size != shade.size:
		print("capture sizes differ", file=sys.stderr)
		return 1

	shadow, lit = [], []
	for (r, g, b), signal in zip(im.get_flattened_data(), shade.get_flattened_data()):
		if max(signal) - min(signal) > 5:
			continue
		lum = (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255.0
		if max(signal) <= 20:
			shadow.append(lum)
		elif min(signal) >= 243:
			lit.append(lum)
	if len(shadow) < 200 or len(lit) < 200:
		print(
			f"FAIL: weak clusters shadow={len(shadow)} lit={len(lit)}",
			file=sys.stderr,
		)
		return 2

	shadow_mean = sum(shadow) / len(shadow)
	lit_mean = sum(lit) / len(lit)
	sep = lit_mean - shadow_mean

	print(f"image: {path}")
	print(f"shade: {shade_path}")
	print(f"shadow n/mean: {len(shadow)} / {shadow_mean:.3f}")
	print(f"lit n/mean: {len(lit)} / {lit_mean:.3f}")
	print(f"separation: {sep:.3f}")

	if sep < 0.12:
		print("FAIL: lit/shadow separation < 0.12", file=sys.stderr)
		return 2

	print("PASS: readable lit/shadow separation")
	return 0


if __name__ == "__main__":
	raise SystemExit(main())
