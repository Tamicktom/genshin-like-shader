#!/usr/bin/env python3
"""Compare the studio eyes* captures with P4.3.3 at 1280 × 720."""
from PIL import ImageChops, ImageFilter

from check_raiden_studio import load


def layers(view, variant="dbg_eyes"):
    return load(f"eyes{view}_{variant}")


def coverage(image, threshold):
    red, green, blue = image.split()
    return ImageChops.lighter(red, ImageChops.lighter(green, blue)).point(
        lambda x: 255 if x > threshold else 0)


def center(image, channel, tag):
    # Skip partially covered samples along the MSAA edges.
    mask = image.getchannel(channel).point(lambda x: 255 if x > 220 else 0)
    bounds = mask.getbbox()
    if not bounds:
        raise SystemExit(f"Missing eye layer {channel} in {tag}")
    x0, y0, x1, y1 = bounds
    total = sx = sy = 0
    pixels = mask.load()
    for y in range(y0, y1):
        for x in range(x0, x1):
            if pixels[x, y]:
                total += 1
                sx += x
                sy += y
    return sx / total, sy / total, total


def main():
    checks = {}
    for view in ("", "_-25", "_25", "_-45", "_45", "_-60", "_60", "_high", "_low", "_side_sun"):
        label = view.lstrip("_") or "front"
        old, new = layers(view, "dbg_eyes_p433"), layers(view)
        # A displaced layer must not extend beyond the original eye silhouette.
        outside = ImageChops.subtract(coverage(new, 190), coverage(old, 80))
        checks[f"{label} layers inside iris"] = not outside.getbbox()
        delta = ImageChops.difference(layers(view, "ramp"), layers(view, "p433"))
        mask = coverage(old, 60).filter(ImageFilter.MaxFilter(5))
        checks[f"{label} surrounding face preserved"] = all(
            ImageChops.subtract(channel, mask).getextrema()[1] <= 4 for channel in delta.split())

        for half in (0, 1):
            # At ±60° the far eye is hidden by the face.
            if (view, half) in (("_60", 0), ("_-60", 1)):
                continue
            box = (640 * half, 120, 640 * (half + 1), 560)
            tag = f"{label} eye {half + 1}"
            shifts = []
            for channel in ("G", "B"):
                x, y, area = center(old.crop(box), channel, tag)
                u, v, moved_area = center(new.crop(box), channel, tag)
                checks[f"{tag} {channel} coverage"] = 0.90 < moved_area / area < 1.10
                shifts.append((u - x, v - y))
            pupil, glints = shifts
            if view in ("", "_-60", "_60"):
                checks[f"{tag} neutral or profile"] = max(abs(n) for xy in shifts for n in xy) < 0.6
            elif view in ("_high", "_low"):
                sign = 1 if view == "_low" else -1
                checks[f"{tag} vertical"] = sign * pupil[1] > 2 and sign * glints[1] < -2
            elif view in ("_-25", "_25") or (view, half) in (("_-45", 0), ("_45", 1)):
                sign = -1 if view.startswith("_-") else 1
                checks[f"{tag} horizontal"] = sign * pupil[0] > 1 and sign * glints[0] < -1
                print(f"{tag} horizontal shift in px: pupil {pupil[0]:+.2f}, glints {glints[0]:+.2f}")

    for channel in ("G", "B"):
        # The sun moves but the camera and the eye geometry stay fixed.
        a, b = [layers(v).getchannel(channel).point(lambda x: 255 if x > 220 else 0)
                for v in ("_25", "_side_sun")]
        checks[f"{channel} independent of sun"] = ImageChops.difference(a, b).getbbox() is None
    failures = [label for label, passed in checks.items() if not passed]
    if failures:
        raise SystemExit("FAIL: " + ", ".join(failures))
    print(f"PASS: {len(checks)} eye checks")


if __name__ == "__main__":
    main()
