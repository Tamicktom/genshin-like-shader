#!/usr/bin/env python3
"""P3.6 regression for the 1280 × 720 studio cover sweep in README.md."""
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

CAPTURES = Path(__file__).resolve().parents[1] / "screenshots/lookdev"
CHEEK = (695, 401, 830, 456)
COLLAR = (650, 686, 818, 717)
PROTECTED = [(660, 361, 685, 380), (825, 344, 842, 359), (630, 62, 805, 156),
             (15, 562, 346, 646), COLLAR]


def load(view, variant):
    path = CAPTURES / f"raiden_studio_{view}_{variant}.png"
    if not path.is_file():
        raise SystemExit(f"Missing {path}. Run the P3.6 studio sweep first.")
    image = Image.open(path).convert("RGB")
    if image.size != (1280, 720):
        raise SystemExit(f"Unexpected resolution in {path}")
    return image


def mean(image, box):
    return ImageStat.Stat(image.crop(box)).mean


def main():
    checks = {}
    for current, old in [("ramp", "noheadshadow"), ("sunset", "sunset_noheadshadow")]:
        clear, partial, covered = [load(view, current) for view in ("face", "partial", "cover")]
        baseline = load("cover", old)
        checks[f"{current} unobstructed output unchanged"] = (
            ImageChops.difference(clear, load("face", old)).getbbox() is None)
        delta = ImageChops.difference(covered, baseline)
        checks[f"{current} irises, hair, sleeve and collar preserved"] = all(
            delta.crop(box).getbbox() is None for box in PROTECTED)
        bright, middle, dark = [mean(im, CHEEK)[1] for im in (clear, partial, covered)]
        print(f"{current} cheek green: {bright:.1f} -> {middle:.1f} -> {dark:.1f}")
        checks[f"{current} partial and full occlusion"] = bright > middle + 5 and middle > dark + 5
        checks[f"{current} covered face follows skin below collar"] = all(
            abs(a - b) < 14 for a, b in zip(mean(covered, CHEEK), mean(covered, COLLAR)))
        checks[f"{current} geometric shadow on collar"] = mean(clear, COLLAR)[1] - mean(covered, COLLAR)[1] > 25
        checks[f"{current} cheek drawing survives"] = (
            mean(covered, (695, 403, 740, 445))[1] - mean(covered, (790, 404, 830, 438))[1] > 3)

    checks["backlight without cover unchanged"] = ImageChops.difference(
        load("back", "ramp"), load("back", "noheadshadow")).getbbox() is None
    weights = [mean(load(view, "dbg_head_shadow"), CHEEK)[0] for view in ("face", "partial", "cover")]
    checks["debug weights"] = weights[0] == 0 and 80 < weights[1] < 240 and weights[2] == 255
    for name, passed in checks.items():
        print(f"{'PASS' if passed else 'FAIL'}: {name}")
    return 0 if all(checks.values()) else 1


if __name__ == "__main__":
    raise SystemExit(main())
