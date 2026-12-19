#!/usr/bin/env python3
"""P4.2 ground receivers at the fixed 1280×720 feet framing in README.md."""
from PIL import Image, ImageChops, ImageStat

from check_raiden_studio import CAPTURES, load


def feet(scene, variant):
    path = CAPTURES / f"raiden_{scene}_feet_{variant}.png"
    if not path.is_file():
        raise SystemExit(f"Missing {path}. Run the P4.2 sweep first.")
    with Image.open(path) as image:
        if image.size != (1280, 720):
            raise SystemExit(f"Unexpected resolution in {path}")
        return image.convert("RGB")


def red_drop(scene, before, after):
    # The local emitter is warm. Compare red against the same shot without
    # one feature, so directional shadows and exposure cancel out.
    return ImageChops.subtract(feet(scene, before), feet(scene, after)).getchannel("R")


def mean(image, box):
    return ImageStat.Stat(image.crop(box)).mean[0]


def main():
    soles = [(450, 532, 518, 546), (690, 470, 750, 482)]
    # Two different shadows extend to the right with a lit gap between them.
    rear, front = (910, 448, 940, 470), (910, 560, 940, 584)
    gap = (910, 500, 940, 520)
    checks = {}
    for scene in ("studio", "outdoor"):
        for label, old, new in (("day", "p41", "ramp"), ("night", "night_nocontact", "night")):
            contact = red_drop(scene, old, new)
            checks[f"{scene} {label} both soles grounded"] = all(mean(contact, box) > 12 for box in soles)
            checks[f"{scene} {label} contact confined to feet"] = (
                mean(contact, front) < 1 and mean(contact, (0, 0, 1280, 325)) < 0.1)
        for lighting in ("night", "interior"):
            cast = red_drop(scene, lighting + "_noshadows", lighting)
            checks[f"{scene} {lighting} separate projected shadows"] = (
                min(mean(cast, front), mean(cast, rear)) > mean(cast, gap) + 6)

    near = red_drop("outdoor", "night_noshadows", "night")
    far = red_drop("outdoor", "night_far_noshadows", "night_far")
    checks["weaker projection with distant lamp"] = mean(near, front) > mean(far, front) + 30
    for lighting in ("night", "interior"):
        checks[f"{lighting} portrait preserved"] = ImageChops.difference(
            load(f"face_{lighting}"), load(f"face_{lighting}_p41")).getbbox() is None
    for name, passed in checks.items():
        print(f"{'PASS' if passed else 'FAIL'}: {name}")
    return 0 if all(checks.values()) else 1


if __name__ == "__main__":
    raise SystemExit(main())
