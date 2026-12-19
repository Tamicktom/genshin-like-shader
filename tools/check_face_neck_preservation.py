#!/usr/bin/env python3
"""Verify full-body A/B changes stay inside the neck and unlit albedo is identical.

Requires *_full_{ramp,noneckblend,neckblend,albedo,albedo_noneckblend}.png
from LookdevSweep. The eight-pixel dilation only covers MSAA/FXAA/bloom at
mask edges; large remote UV overlaps are also checked by the headless audit.
"""
import argparse
from pathlib import Path
from PIL import Image, ImageChops, ImageFilter

CAPTURES = Path(__file__).resolve().parents[1] / "screenshots/lookdev"


def check(stem: str) -> bool:
    def load(variant: str) -> Image.Image:
        return Image.open(CAPTURES / f"{stem}_{variant}.png").convert("RGB")

    unlit_difference = ImageChops.difference(load("albedo"), load("albedo_noneckblend"))
    weights = load("neckblend")
    mask = Image.new("L", weights.size)
    mask.putdata([255 if max(c) - min(c) < 3 and c[0] > 1 else 0 for c in weights.get_flattened_data()])
    outside = ImageChops.invert(mask.filter(ImageFilter.MaxFilter(17)))
    channels = ImageChops.difference(load("ramp"), load("noneckblend")).split()
    maximum = ImageChops.lighter(channels[0], ImageChops.lighter(channels[1], channels[2]))
    outside_difference = ImageChops.multiply(maximum, outside)
    remote_pixels = sum(outside_difference.histogram()[4:])
    changed_pixels = sum(maximum.histogram()[4:])
    passed = unlit_difference.getbbox() is None and remote_pixels == 0 and changed_pixels > 0
    print(f"{stem}: albedo identical={unlit_difference.getbbox() is None}; "
          f"changed pixels={changed_pixels}; outside band >3/255={remote_pixels}: "
          f"{'PASS' if passed else 'FAIL'}")
    return passed


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline-dir", type=Path, default=CAPTURES / "before_ganyu_ayaka",
                        help="independent pre-change renders captured with the same GPU and driver")
    args = parser.parse_args()
    if args.baseline_dir.resolve() == CAPTURES.resolve():
        parser.error("baseline must be independent of the current captures")
    passed = True
    for character in ("raiden", "ganyu", "ayaka"):
        passed = check(f"{character}_full") and passed
    # Check the preserved pre-implementation captures against the disabled path.
    for character in ("ganyu", "ayaka"):
        for side in ("r", "l"):
            name = f"{character}_face_neck_{side}_m120_noneckblend.png"
            original = Image.open(args.baseline_dir / name).convert("RGB")
            current = Image.open(CAPTURES / name).convert("RGB")
            identical = ImageChops.difference(original, current).getbbox() is None
            print(f"{name}: original baseline identical={identical}")
            passed = identical and passed
    return 0 if passed else 2


if __name__ == "__main__":
    raise SystemExit(main())
