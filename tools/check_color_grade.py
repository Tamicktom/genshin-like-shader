#!/usr/bin/env python3
"""P4.1 comparisons of matched 1280×720 lookdev frames. See README.md."""
from PIL import ImageChops, ImageStat

from check_environment import CHEEK, IRIS, SHADOW, garden, mean
from check_raiden_studio import load


def face(variant):
    return load("face_" + variant)


def difference(view, variant):
    old = "p40" if variant in ("ramp", "grade_half") else variant + "_p40"
    return ImageChops.difference(view(variant), view(old))


def red_clipping(image):
    patch = image.crop(CHEEK)
    return patch.getchannel("R").histogram()[255] / (patch.width * patch.height)


def main():
    day, night = face("ramp"), face("night")
    before, after = map(red_clipping, (face("sunset_p40"), face("sunset")))
    print(f"Sunset cheek at maximum red: {before:.1%} -> {after:.1%}")

    # Compare equal camera cuts. The torii is well behind the character.
    gate = (740, 136, 806, 157)
    foreground = (592, 185, 690, 464)
    lamp = (403, 279, 429, 340)
    corner = (35, 38, 213, 115)
    half = mean(difference(face, "grade_half"), CHEEK)[0]
    full = mean(difference(face, "ramp"), CHEEK)[0]
    checks = {
        "sunset leaves red headroom": before > 0.8 and after < 0.02,
        "daylight retains face bands": mean(day, CHEEK)[1] > mean(day, SHADOW)[1] + 40,
        "half strength lies between off and full": full > 3 and 0.35 * full < half < 0.65 * full,
        "night lifts blue in lit skin": mean(night, CHEEK)[2] > mean(face("night_p40"), CHEEK)[2] + 4,
        "iris colour stays close": all(max(mean(difference(face, v), IRIS)) < 9
                                       for v in ("ramp", "sunset", "night", "interior")),
        "indoor paper recedes": mean(face("interior_p40"), corner)[1] > mean(face("interior"), corner)[1] + 7,
    }
    for variant in ("ramp", "sunset", "twilight", "night"):
        delta = difference(garden, variant)
        if variant == "night":
            checks["lamp core retained"] = max(mean(delta, lamp)) < 2
        checks[f"{variant} stronger treatment on distant gate"] = (
            max(mean(delta, gate)) > 2 * max(mean(delta, foreground)) + 2)
    for name, passed in checks.items():
        print(f"{'PASS' if passed else 'FAIL'}: {name}")
    return 0 if all(checks.values()) else 1


if __name__ == "__main__":
    raise SystemExit(main())
