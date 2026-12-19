#!/usr/bin/env python3
"""P3.9 regression for the 1280 × 720 reflection sweep in README.md."""
from itertools import groupby

from PIL import ImageChops, ImageStat

from check_raiden_studio import load


def stroke_widths(box):
    mask = load("face_dbg_reflections").crop(box).getchannel("R")
    occupied = (mask.crop((x, 0, x + 1, mask.height)).getextrema()[1] > 90
                for x in range(mask.width))
    return [sum(group) for present, group in groupby(occupied) if present]


def main():
    checks = {}
    fringe = (580, 110, 844, 163)
    widths = stroke_widths(fringe)
    print(f"Fringe groups in pixels: {widths}")
    checks["broad locks interrupted by fine strokes"] = (
        sum(w >= 32 for w in widths) >= 2 and sum(4 <= w <= 12 for w in widths) >= 2)
    checks["strokes remain visible from the side"] = sum(load("fringe_side_dbg_reflections")
        .crop((960, 100, 1140, 235)).getchannel("R").histogram()[100:]) > 500
    for view in ("face", "back"):
        change = ImageChops.subtract(load(view + "_ramp"), load(view + "_p38"))
        checks[f"{view} catches light on individual locks"] = (
            sum(change.crop(fringe).getchannel("G").histogram()[23:]) > 75)

    # Restrict measurements to the interiors of the two gold loops.
    box = (485, 170, 795, 470)
    mask = load("obi_dbg_finish").crop(box)
    for current, old in (("ramp", "p38"), ("sunset", "sunset_p38")):
        before, after = [load("face_" + key) for key in (old, current)]
        veil = (690, 169, 785, 199)
        checks[f"{current} less haze below the band"] = (
            ImageStat.Stat(before.crop(veil)).mean[1] - ImageStat.Stat(after.crop(veil)).mean[1] > 6)
        delta = ImageChops.difference(before, after)
        checks[f"{current} irises, cheek and flower preserved"] = all(
            delta.crop(region).getbbox() is None for region in (
                (660, 361, 685, 380), (825, 344, 842, 359), (702, 399, 735, 433), (475, 126, 505, 154)))

        before, after = [load("obi_" + key) for key in (old, current)]
        samples = zip(*(im.crop(box).get_flattened_data() for im in (before, after)), mask.get_flattened_data())
        gold = [(a, b) for a, b, m in samples if m[0] > 233 and max(m[1:]) < 35]
        dark = [sum(pair[i][1] < 110 for pair in gold) for i in (0, 1)]
        bright = [sum(pair[i][1] > 160 for pair in gold) for i in (0, 1)]
        print(f"{current} gold pixels below 110 and above 160 in green: {dark}, {bright}")
        checks[f"{current} broader gold band with fewer dark facets"] = (
            len(gold) > 12000 and dark[1] < 0.75 * dark[0] and bright[1] > 1.5 * bright[0])
        checks[f"{current} gold retains colour"] = sum(min(b) > 230 for _, b in gold) < 20
        delta = ImageChops.difference(before, after)
        checks[f"{current} emblem and cord preserved"] = all(
            max(hi for _, hi in delta.crop(region).getextrema()) <= 2
            for region in ((597, 301, 660, 355), (768, 337, 856, 363)))

    bands = load("obi_dbg_reflections").crop((453, 180, 954, 480))
    broad = sum(bands.getchannel("G").histogram()[141:])
    flash = sum(g > 110 and b > 180 for _, g, b in bands.get_flattened_data())
    checks["small glint within the gold band"] = 20 < flash < 0.08 * broad
    for name, passed in checks.items():
        print(f"{'PASS' if passed else 'FAIL'}: {name}")
    return 0 if all(checks.values()) else 1


if __name__ == "__main__":
    raise SystemExit(main())
