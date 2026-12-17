#!/usr/bin/env python3
"""P3.8 regression for the fixed studio views in README.md."""
from PIL import ImageChops, ImageStat

from check_raiden_studio import load


def mean(image, box, channel=1):
    return ImageStat.Stat(image.crop(box)).mean[channel]


def main():
    checks = {}
    fold = (343, 402, 392, 419)
    panel = (320, 433, 386, 451)
    hem = (405, 563, 471, 586)
    overlap = (775, 235, 838, 257)
    mask = load("dbg_cloth_shadow")
    checks["shadow and light controls have opposite signs"] = (
        mean(mask, fold, 0) > 130 and mean(mask, fold) < 10
        and mean(mask, panel) > 100 and mean(mask, panel, 0) < 10)

    # Inspect the cel signal separately from the colour and specular response.
    crest = (325, 486, 468, 551)
    for view in ("shade_p37", "shade"):
        region = load(view).crop(crest).getchannel("G")
        mid = sum(region.histogram()[30:226]) / (region.width * region.height)
        print(f"{view} intermediate sleeve pixels: {mid:.1%}")
        checks[f"{view} sleeve transition"] = mid > 0.60 if view == "shade_p37" else mid < 0.25
    front, key, side = [mean(load(v), crest) for v in ("cloth_front_shade", "shade", "cloth_side_shade")]
    checks["sleeve tracks the sun"] = front > key + 10 and key > side + 30
    checks["sash overlap turns into shadow"] = (
        mean(load("obi_shade_p37"), overlap) - mean(load("obi_shade"), overlap) > 120)

    # Later stages also change the hair and clasp, both protected in this A/B.
    for current, old in (("p38", "p37"), ("sunset_p38", "sunset_p37")):
        before, after = load(old), load(current)
        checks[f"{current} sleeve folds frame the brighter panel"] = (
            mean(before, fold) > mean(after, fold) + 7
            and mean(before, hem) > mean(after, hem) + 7
            and mean(after, panel) > mean(before, panel) + 7)
        checks[f"{current} head and upper sleeve preserved"] = (
            ImageChops.difference(before, after).crop((0, 0, 1280, 350)).getbbox() is None)
        before, after = load("obi_" + old), load("obi_" + current)
        checks[f"{current} sash fold deepens"] = mean(before, overlap) > mean(after, overlap) + 6
        delta = ImageChops.difference(before, after)
        checks[f"{current} gold, emblem and cord preserved"] = all(
            max(hi for _, hi in delta.crop(box).getextrema()) <= 2 for box in
            [(543, 205, 588, 242), (595, 307, 660, 344), (768, 337, 856, 363)])

    checks["full cover cancels the bias"] = ImageChops.difference(
        load("obi_cover_p38"), load("obi_cover_p37")).getbbox() is None
    for name, passed in checks.items():
        print(f"{'PASS' if passed else 'FAIL'}: {name}")
    return 0 if all(checks.values()) else 1


if __name__ == "__main__":
    raise SystemExit(main())
