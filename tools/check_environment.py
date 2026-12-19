#!/usr/bin/env python3
"""Check the 1280×720 P4.0 studio and garden sweeps listed in README.md."""
from PIL import Image, ImageChops, ImageStat

from check_raiden_studio import CAPTURES, load

CHEEK = (695, 401, 735, 440)
SHADOW = (800, 401, 836, 441)
IRIS = (660, 361, 685, 380)
SLEEVE = (15, 562, 346, 646)


def mean(image, box):
    return ImageStat.Stat(image.crop(box)).mean


def garden(variant):
    path = CAPTURES / f"raiden_outdoor_wide_{variant}.png"
    if not path.is_file():
        raise SystemExit(f"Missing {path}. Run the garden sweep first.")
    image = Image.open(path).convert("RGB")
    if image.size != (1280, 720):
        raise SystemExit(f"Unexpected resolution in {path}")
    return image


def main():
    def face(variant):
        return load("face_" + variant)

    def same(a, b, box=None):
        diff = ImageChops.difference(face(a), face(b))
        return (diff.crop(box) if box else diff).getbbox() is None

    def red(variant, box=CHEEK):
        return mean(face(variant), box)[0]

    near, far, off = [red(key) for key in ("night", "night_far", "night_nolamp")]
    print(f"Cheek red at 1.15 m / 2.25 m / off = {near:.1f} / {far:.1f} / {off:.1f}")
    local = face("dbg_local")
    sky = (530, 12, 660, 52)
    path = (507, 547, 567, 577)
    dusk, twilight, midnight = [mean(garden(v), sky)[0] for v in ("sunset", "twilight", "night")]
    checks = {
        "noon matches P3.9": same("ramp", "p39"),
        "local light falls off": near > far + 15 and far > off + 15,
        "out of range matches off": same("night_outside", "night_nolamp"),
        "directional face bands retained": same("night_shade", "shade", (600, 280, 855, 460)),
        "night fill cools shaded skin": red("night_p39", SHADOW) > red("night_nolamp", SHADOW) + 5,
        "local light reaches cloth": red("night", SLEEVE) > red("night_nolamp", SLEEVE) + 20,
        "iris protected": same("night", "night_nolamp", IRIS) and not local.crop(IRIS).getbbox(),
        "warm local signal": mean(local, CHEEK)[0] > mean(local, CHEEK)[2] + 40,
        "roof covers head": min(mean(face("interior_cover"), CHEEK)) > 245,
        "interior light reaches skin": red("interior") > red("interior_nolamp") + 20,
        "garden sky darkens": dusk > twilight + 25 and twilight > midnight + 25,
        "garden path receives lamp": mean(garden("night"), path)[0] > mean(garden("night_nolamp"), path)[0] + 50,
    }
    for name, ok in checks.items():
        print(f"{name}: {ok}")
    if not all(checks.values()):
        raise SystemExit(1)


if __name__ == "__main__":
    main()
