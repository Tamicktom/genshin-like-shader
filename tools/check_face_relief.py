#!/usr/bin/env python3
"""P3.7 comparisons at the fixed 1280 × 720 studio face framing."""
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

CAPTURES = Path(__file__).resolve().parents[1] / "screenshots/lookdev"
IRISES = ((660, 361, 685, 380), (825, 344, 842, 359))
NOSE = (740, 390, 810, 450)
UNDERSIDE = (768, 425, 783, 435)


def load(view, variant):
    path = CAPTURES / f"raiden_studio_{view}_{variant}.png"
    if not path.is_file():
        raise SystemExit(f"Missing {path}. Run the P3.7 studio sweep first.")
    with Image.open(path) as image:
        if image.size != (1280, 720):
            raise SystemExit(f"Unexpected resolution in {path}")
        return image.convert("RGB")


def green(image, box):
    return ImageStat.Stat(image.crop(box)).mean[1]


def main():
    angles = ("sun_12", "sun_42", "sun_72")
    views = ("face", "front", "back", "cover", *angles)
    old = {view: load(view, "p36") for view in views}
    new = {view: load(view, "ramp") for view in views}
    checks = {}
    checks["iris interiors unchanged in all seven views"] = all(
        ImageChops.difference(new[v].crop(box), old[v].crop(box)).getbbox() is None
        for v in views for box in IRISES)

    # Count the bright core separately from the painted diffuse on the tip.
    before, after = [sum(im["face"].crop(NOSE).getchannel("G").histogram()[223:])
                     for im in (old, new)]
    print(f"Nose highlight: {before} -> {after} pixels")
    checks["compact highlight in side light"] = 0.15 * before < after < 0.7 * before
    patch, cheek = (825, 377, 840, 387), (805, 401, 836, 441)
    checks["continuous shade below the far eye"] = (
        abs(green(new["face"], patch) - green(new["face"], cheek)) < 12)
    checks["shadow under the tip in front light"] = (
        green(old["front"], UNDERSIDE) - green(new["front"], UNDERSIDE) > 12)
    back, cover, old_cover = [im.crop(NOSE).getextrema()[1][1]
                              for im in (new["back"], new["cover"], old["cover"])]
    checks["backlit glint softens under cover"] = back > cover + 10 and cover > old_cover + 3

    for name, box in (("nose", UNDERSIDE), ("jaw", (744, 515, 774, 533))):
        low, mid, high = [green(new[v], box) for v in angles]
        print(f"{name} green at 12°, 42°, 72°: {low:.1f} -> {mid:.1f} -> {high:.1f}")
        checks[f"{name} darkens with sun elevation"] = low > mid + 4 and mid > high + 4
    lit = [green(new[v], (697, 408, 735, 439)) for v in angles]
    checks["lit cheek stays stable"] = max(lit) - min(lit) < 2
    direct, covered = [load(v, "dbg_face_relief").crop(NOSE).getextrema() for v in ("sun_72", "cover")]
    checks["cover suppresses direct shadow and elevation, retains glint"] = (
        all(hi > 80 for _, hi in direct) and covered[0][1] == covered[2][1] == 0 and covered[1][1] > 80)
    for name, passed in checks.items():
        print(f"{'PASS' if passed else 'FAIL'}: {name}")
    return 0 if all(checks.values()) else 1


if __name__ == "__main__":
    raise SystemExit(main())
