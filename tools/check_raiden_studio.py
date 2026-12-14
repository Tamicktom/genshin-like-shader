#!/usr/bin/env python3
"""Check Raiden's studio at the project's default 1280x720 resolution.

Run raiden_studio.tscn with -- --lookdev
--lookdev-variants=ramp,p0,p1,nofill,nosunrim,sunset,sunset_p1,nocomp,nometal,rampid,dbg_slot,metalmask
before this test. Boxes are interior samples of the fixed studio cameras.
"""
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

CAPTURES = Path(__file__).resolve().parents[1] / "screenshots/lookdev"


def load(variant: str) -> Image.Image:
	path = CAPTURES / f"raiden_studio_{variant}.png"
	if not path.exists():
		raise SystemExit(f"Missing {path}. Render the studio sweep first.")
	image = Image.open(path).convert("RGB")
	if image.size != (1280, 720):
		raise SystemExit(f"Expected a 1280x720 capture: {path}")
	return image


def check_region(image, box, expected, name):
	samples = image.crop(box)
	count = sum(max(abs(a - b) for a, b in zip(pixel, expected)) <= 4
				for pixel in samples.get_flattened_data())
	ratio = count / (samples.width * samples.height)
	print(f"{name}: {ratio:.1%} expected colour")
	return ratio >= 0.95


def check_details():
	"""Check lighting changes against the same scene with UV controls disabled."""
	face, baseline = load("face_p1"), load("face_p0")
	current = load("p1")
	portrait = load("p0")
	checks = []
	for name, box, minimum in [
		("bangs", (568, 121, 810, 165), 1000),
		("near iris", (657, 380, 684, 387), 100),
		("far iris", (817, 341, 845, 363), 100),
		("nose", (756, 399, 781, 438), 150),
		("far cheek", (823, 376, 844, 397), 150),
	]:
		diff = ImageChops.difference(face.crop(box), baseline.crop(box))
		changed = sum(max(pixel) > 5 for pixel in diff.get_flattened_data())
		print(f"{name} vs P0: {changed} pixels changed by more than 5/255")
		checks.append(changed >= minimum)

	clasp = (578, 453, 699, 577)
	before, after = [sum(min(p) > 230 for p in im.crop(clasp).get_flattened_data())
					 for im in (portrait, current)]
	print(f"near-white pixels on clasp: {before} -> {after}")
	checks.append(after < before)
	sleeve = (407, 371, 480, 407)
	unchanged = ImageChops.difference(portrait.crop(sleeve), current.crop(sleeve)).getbbox() is None
	print(f"sleeve unchanged: {unchanged}")
	return all(checks) and unchanged


def check_lighting():
	"""Compare each P2 component in isolation at the fixed studio angles."""
	face = load("face_ramp")
	fill = ImageChops.difference(face, load("face_nofill"))
	changed = sum(max(p) > 5 for p in fill.get_flattened_data())
	iris = (659, 358, 683, 380)
	eye_delta = ImageChops.difference(face.crop(iris), load("face_p1").crop(iris))
	print(f"fill changed {changed} pixels, iris max delta {max(hi for _, hi in eye_delta.getextrema())}")
	checks = [changed > 10000, all(hi <= 2 for _, hi in eye_delta.getextrema())]

	# Same framing, sun on opposite sides. The mask must move with the sun.
	for view, left_lit in [("face", True), ("back", False)]:
		diff = ImageChops.difference(load(f"{view}_ramp"), load(f"{view}_nosunrim"))
		left, right = [sum(max(p) > 5 for p in diff.crop(box).get_flattened_data())
					   for box in [(412, 0, 669, 300), (670, 0, 961, 300)]]
		print(f"{view} rim pixels left/right: {left}/{right}")
		near, far = (left, right) if left_lit else (right, left)
		checks.append(near > 1000 and near > 2 * far)

	# Same warm key and backdrop in both versions. The shadow should pick
	# up much more of the cool sky than the illuminated cheek does.
	before, after = load("face_sunset_p1"), load("face_sunset")
	def blue_change(box):
		return ImageStat.Stat(after.crop(box)).mean[2] - ImageStat.Stat(before.crop(box)).mean[2]

	lit = blue_change((710, 397, 749, 444))
	shaded = blue_change((802, 412, 829, 445))
	print(f"sunset blue delta lit/shaded: {lit:.1f}/{shaded:.1f}")
	checks.append(shaded > 15 and shaded > 2 * abs(lit))
	return all(checks)


def main() -> int:
	face = load("face_dbg_slot")
	ids = load("rampid")
	metal = load("metalmask")
	# Slot and ramp views use the same palette with different meanings.
	iris = (137, 218, 255)  # slot 4
	hair = (211, 160, 255)  # slot 5
	cloth = (249, 249, 124)  # row 2
	checks = [
		check_region(face, (660, 361, 685, 380), iris, "left iris"),
		check_region(face, (825, 344, 842, 359), iris, "right iris"),
		check_region(face, (664, 145, 720, 180), hair, "bangs"),
		check_region(ids, (360, 468, 470, 525), cloth, "sleeve embroidery"),
		check_region(ids, (442, 321, 508, 351), cloth, "upper sleeve"),
		check_region(ids, (679, 369, 694, 380), (255, 124, 124), "skin"),
		check_region(ids, (586, 472, 595, 480), (137, 218, 255), "gold clasp"),
		check_region(metal, (360, 468, 470, 525), (0, 0, 0), "non-metallic sleeve"),
	]
	current = load("ramp")
	checks.append(check_details())
	checks.append(check_lighting())
	for variant in ("nocomp", "nometal"):
		delta = ImageChops.difference(current, load(variant))
		changed = sum(max(pixel) > 5 for pixel in delta.get_flattened_data())
		print(f"{variant}: {changed} pixels changed by more than 5/255")
		checks.append(changed > 1000)
	print("PASS: Raiden studio" if all(checks) else "FAIL: Raiden studio")
	return 0 if all(checks) else 2


if __name__ == "__main__":
	raise SystemExit(main())
