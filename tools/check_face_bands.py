#!/usr/bin/env python3
"""Raiden's studio sweep, with angles relative to the head."""
from PIL import ImageChops, ImageStat

from check_environment import CHEEK, SHADOW
from check_face_relief import IRISES, NOSE
from check_raiden_studio import load


def shot(angle, variant="shade_p432"):
    return load(f"turn_{angle}_{variant}")


def green(image, box):
    return ImageStat.Stat(image.crop(box)).mean[1]


def nose_edge(image):
    # First dark pixel on each scanline from bridge to just below the tip.
    pixels = image.getchannel("G").load()
    return [next((x for x in range(725, 835) if pixels[x, y] < 170), 835)
            for y in range(391, 461, 5)]


def cheek_backtrack(image, left, right):
    # Trace the shadow in a strip below the eye. A straight or gently bowed
    # contour travels little beyond the distance between its endpoints.
    pixels = image.getchannel("G").load()
    xs = []
    for y in range(395, 451, 5):
        if pixels[left, y] < 135 or pixels[right, y] >= 135:
            raise SystemExit(f"Missing cheek boundary at row {y} in {left}–{right}")
        xs.append(next(x for x in range(left, right + 1) if pixels[x, y] < 135))
    return sum(abs(b - a) for a, b in zip(xs, xs[1:])) - abs(xs[-1] - xs[0])


def check_p432():
    angles = (0, 45, 60, 65, 70, 75, 80, 90, 95, 100, 105, 110, 115, 120, 135, 150)
    side = (80, 90, 95, 100)
    strip = (655, 406, 844, 446)
    levels = [green(shot(a), strip) for a in angles]
    print("Cheek strip, mean shade (255 = lit):", dict(zip(angles, map(round, levels))))
    edges = [nose_edge(shot(a)) for a in side]
    old = nose_edge(shot(90, "shade_p43"))
    drift = max(max(row) - min(row) for row in zip(*edges))
    print(f"Max lateral drift at 80–100°: {drift}px")
    checks = {
        "both cheeks lit in front": min(levels[:3]) > 245,
        "later onset on the far cheek": green(shot(60), SHADOW) >
            green(shot(60, "shade_p43"), SHADOW) + 15,
        "two distinct halves in side light": all(
            green(shot(a), CHEEK) > 245 and green(shot(a), SHADOW) < 10 for a in side),
        "opposite side mirrors the cut": green(shot(-90), CHEEK) < 10 and
            green(shot(-90), SHADOW) > 245,
        "stable nose contour": drift <= 3 and max(edges[1]) - min(edges[1]) <
            0.75 * (max(old) - min(old)),
        "near cheek stays lit beyond the old cutoff": green(shot(95), CHEEK) >
            green(shot(95, "shade_p43"), CHEEK) + 240,
        "rear sweep crosses the cheek instead of fading it uniformly":
            green(shot(115), (654, 405, 687, 442)) > 240 and
            40 < green(shot(115), CHEEK) < 210,
        "backlit cheeks in shadow": max(levels[-2:]) < 5 and green(shot(-120), strip) < 15,
        "shadow advances without reopening": all(b <= a + 3 for a, b in zip(levels, levels[1:])),
    }
    for a, left, right in ((65, 778, 846), (115, 685, 762)):
        before, after = [cheek_backtrack(shot(a, v), left, right) for v in ("shade_p431", "shade_p432")]
        print(f"Excess horizontal travel at {a}°: {before}px -> {after}px")
        checks[f"smooth cheek at {a}°"] = after <= 5 and after < before / 2
    far, near = (827, 408, 852, 436), (646, 410, 672, 450)
    checks["far cheek stays clear at 60°"] = green(shot(60), far) > 245
    checks["narrower lit strip at 120°"] = (
        green(shot(120), near) + 45 < green(shot(120, "shade_p431"), near))
    return checks


def check_angular():
    # Frontal 35° sweep. Each sample is a small box in the fixed 1280x720
    # camera. The targets approximate landmarks in the reference viewer.
    points = {
        "lower cheek": (595, 468, 77),
        "beside nose": (625, 417, 84),
        "under eye": (595, 421, 100),
        "near cheek": (715, 407, 105),
    }
    angles = range(55, 126)
    levels = {name: {} for name in points}
    for angle in angles:
        image = load(f"angle_{angle}_shade")
        for name, (x, y, _) in points.items():
            levels[name][angle] = green(image, (x - 3, y - 3, x + 4, y + 4))

    checks = {}
    for name, values in levels.items():
        # Neutral grade encodes a linear debug value of 0.5 as sRGB 188.
        crossing = next((a for a in angles if values[a] < 188), None)
        target = points[name][2]
        print(f"{name}: first half-shadow at {crossing}°, reference ~{target}°")
        checks[f"{name} timing"] = crossing is not None and abs(crossing - target) <= 3
        checks[f"{name} does not reopen"] = all(values[a+1] <= values[a] + 2 for a in range(55, 125))
    checks["nose shadow precedes the cheek"] = (
        green(load("angle_67_shade"), (639, 418, 646, 425)) < 150 and
        min(series[67] for series in levels.values()) > 245)
    checks["under-eye light survives the lower cheek at 90°"] = (
        levels["lower cheek"][90] < 10 and levels["under eye"][90] > 245)
    checks["both cheeks turn away by 115°"] = max(series[115] for series in levels.values()) < 10
    checks["opposite azimuth mirrors lower cheek"] = (
        green(shot(90, "shade"), (806, 440, 819, 450)) < 10 and
        green(shot(-90, "shade"), (806, 440, 819, 450)) > 245 and
        green(shot(-90, "shade"), (702, 448, 715, 457)) < 10)
    for a in (0, 45, 60, 65, 70, 75, 80, 90, 95, 100, 105, 110, 115, 120, 135, 150, -90, -120):
        checks[f"no nose glint at {a}°"] = shot(a, "dbg_face_relief").crop(NOSE).getextrema()[1][1] == 0
        delta = ImageChops.difference(shot(a, "ramp"), shot(a, "p43"))
        checks[f"iris interiors unchanged at {a}°"] = all(not delta.crop(b).getbbox() for b in IRISES)
    return checks


def main():
    checks = check_p432() | check_angular()
    for label, passed in checks.items():
        print(f"{'PASS' if passed else 'FAIL'}: {label}")
    if not all(checks.values()):
        raise SystemExit(1)


if __name__ == "__main__":
    main()
