#!/usr/bin/env python3
"""Check Raiden's studio at the project's default 1280x720 resolution.

Run raiden_studio.tscn with -- --lookdev
--lookdev-variants=ramp,p0,p1,p2,p31,p32,p33,p34,p34_nocomp,dbg_finish,nosilk,p33_nocomp,dbg_hull,dbg_lines,nofill,nosunrim,sunset,sunset_p1,sunset_p2,nocomp,nometal,rampid,dbg_slot,metalmask,nofringe,dbg_face_light,nosheen,dbg_hair_light
and --lookdev-framings=raiden_studio_braid --lookdev-variants=ramp,nohairao,dbg_hair_light
and --lookdev-framings=raiden_studio_obi --lookdev-variants=ramp,p32,p33,p34,p35,sunset,sunset_p32,sunset_p33,sunset_p34,sunset_p35,dbg_outfit_ao,dbg_finish,dbg_specular
and --lookdev-framings=raiden_studio_obi_side,raiden_studio_obi_backlight --lookdev-variants=dbg_specular
and --lookdev-framings=raiden_studio_palm --lookdev-variants=dbg_finish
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


def check_hand_and_weapon():
	"""Adjacent UV samples on the shared hand/armour atlas and on the weapon."""
	looks = CAPTURES.parents[1] / "looks"
	body = Image.open(looks / "material_id/raiden_body.png")
	weapon = Image.open(looks / "material_id/raiden_weapon.png")
	glow = Image.open(looks / "emission/raiden_weapon.png")
	blade = (86, 350, 175, 405)
	grip = (320, 418, 355, 430)
	checks = {
		"palm stays on the skin row": body.crop((480, 187, 515, 204)).getextrema() == (0, 0),
		"adjacent armour stays metallic": body.crop((475, 223, 482, 227)).getextrema() == (128, 128),
		"guard receives metal": weapon.crop((640, 120, 655, 130)).getextrema() == (128, 128),
		"grip stays matte": 128 not in weapon.crop(grip).get_flattened_data() and not glow.crop(grip).getbbox(),
		"blade pattern emits": glow.crop(blade).getextrema()[0] > 100,
	}
	for name, ok in checks.items():
		print(f"{name}: {ok}")
	return all(checks.values())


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
	# Isolate fill. P3.1 deliberately changes the upper iris even with fill disabled.
	eye_delta = fill.crop(iris)
	old_delta = ImageChops.difference(load("face_p2").crop(iris), load("face_p1").crop(iris))
	print(f"fill changed {changed} pixels, iris max delta {max(hi for _, hi in eye_delta.getextrema())}")
	checks = [changed > 10000, all(hi <= 2 for delta in (eye_delta, old_delta) for _, hi in delta.getextrema())]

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
	before, after = load("face_sunset_p1"), load("face_sunset_p2")
	def blue_change(box):
		return ImageStat.Stat(after.crop(box)).mean[2] - ImageStat.Stat(before.crop(box)).mean[2]

	lit = blue_change((710, 397, 749, 444))
	shaded = blue_change((802, 412, 829, 445))
	print(f"sunset blue delta lit/shaded: {lit:.1f}/{shaded:.1f}")
	checks.append(shaded > 15 and shaded > 2 * abs(lit))
	return all(checks)


def check_face_light():
	"""Compare P3.1 to the same key, fill and camera without facial controls."""
	def changed(diff, box):
		return sum(max(c) > 5 for c in diff.crop(box).get_flattened_data())

	face = load("face_ramp")
	p2 = load("face_p2")
	delta = ImageChops.difference(load("face_p31"), p2)
	fringe = ImageChops.difference(face, load("face_nofringe"))
	back = ImageChops.difference(load("back_ramp"), load("back_nofringe"))
	forehead = (590, 177, 777, 335)
	eye = (645, 352, 695, 372)
	lower = (655, 377, 688, 389)
	jaw = (687, 500, 772, 562)
	contacts = load("face_dbg_face_light").crop(jaw)
	highlights = [max(abs(a - b) for a, b in zip(old, new))
				  for old, new in zip(p2.crop(eye).get_flattened_data(), face.crop(eye).get_flattened_data())
				  if min(old) > 219]
	checks = {
		"fringe reaches the forehead": changed(fringe, forehead) > 1000,
		"fringe fades in backlight": changed(back, forehead) < 10,
		"upper iris shaded": changed(delta, (663, 354, 685, 365)) > 35,
		"lower iris preserved": changed(delta, lower) == 0,
		"catchlights preserved": bool(highlights) and max(highlights) <= 3,
		"nose and cheek reshaped": changed(delta, (724, 369, 793, 424)) > 300,
		"contact reaches the jaw": sum(g > 100 and r < 10 for r, g, b in contacts.get_flattened_data()) > 100,
	}
	for name, ok in checks.items():
		print(f"{name}: {ok}")
	return all(checks.values())


def check_hair_light():
	"""Isolate the sheen, the braid contacts and the scope of the P3.2 map."""
	face = load("face_ramp")
	delta = ImageChops.difference(load("face_p32"), load("face_p31"))
	mask = load("face_dbg_hair_light")
	crown = (635, 108, 826, 180)
	flower = (475, 126, 505, 154)
	iris = (650, 350, 693, 390)
	cheek = (714, 403, 765, 455)
	sheen = ImageChops.subtract(face, load("face_nosheen")).crop(crown)
	contact = ImageChops.subtract(load("braid_nohairao"), load("braid_ramp"))
	weave = contact.crop((552, 210, 728, 520))
	tip = load("braid_dbg_hair_light").crop((484, 618, 520, 652))
	root = mask.crop((666, 81, 797, 106))
	checks = {
		"crown catches the secondary highlight": ImageStat.Stat(sheen).mean[2] > 5,
		"braid darkens between locks": sum(max(c) > 5 for c in weave.get_flattened_data()) > 300,
		"tint increases toward the tip": ImageStat.Stat(tip).mean[1] - ImageStat.Stat(root).mean[1] > 100,
		"hair map excludes flower": check_region(mask, flower, (0, 0, 0), "flower interior"),
		"iris and cheek unchanged from P3.1": all(
			max(hi for _, hi in delta.crop(box).getextrema()) <= 2 for box in (iris, cheek)),
	}
	for name, ok in checks.items():
		print(f"{name}: {ok}")
	return all(checks.values())


def check_outfit_ao():
	"""Compare P3.3 and P3.2 with identical cameras and palettes."""
	def darkened(diff, box):
		return sum(max(c) > 5 for c in diff.crop(box).get_flattened_data())

	def preserved(diff, *boxes):
		return all(max(hi for _, hi in diff.crop(box).getextrema()) <= 3 for box in boxes)

	portrait = ImageChops.difference(load("p32"), load("p33"))
	face = ImageChops.difference(load("face_p32"), load("face_p33"))
	bow = (522, 212, 731, 470)
	gem = (597, 301, 660, 355)
	gold = (504, 184, 618, 276)
	mask = load("obi_dbg_outfit_ao")
	checks = {
		"collar and neck bow": darkened(portrait, (565, 317, 779, 428)) > 2000
			and darkened(portrait, (650, 287, 703, 328)) > 200,
		"sleeve clasp": darkened(portrait, (227, 401, 367, 474)) > 400,
		"embroidery and skin unchanged": preserved(portrait, (360, 468, 470, 525), (679, 369, 694, 380)),
		"flower, hair and cheek unchanged": preserved(face, (470, 126, 505, 154),
			(635, 108, 826, 180), (714, 403, 765, 455)),
		"contacts fade below belt": ImageStat.Stat(mask.crop((526, 499, 853, 561))).mean[0] > 50
			and ImageStat.Stat(mask.crop((522, 620, 850, 702))).mean[0] < 20,
	}
	for old, new in [("obi_p32", "obi_p33"), ("obi_sunset_p32", "obi_sunset_p33")]:
		before, after = load(old), load(new)
		diff = ImageChops.difference(before, after)
		glints = [max(d) for c, d in zip(before.crop(gold).get_flattened_data(),
			diff.crop(gold).get_flattened_data()) if c[0] > 227 and c[1] > 201]
		checks[f"{new} recessed bow"] = darkened(ImageChops.subtract(before, after), bow) > 6000
		checks[f"{new} gold and emission preserved"] = len(glints) > 50 and max(glints) <= 3 and preserved(diff, gem)
	for name, ok in checks.items():
		print(f"{name}: {ok}")
	return all(checks.values())


def check_outlines():
	"""The same static camera sees the key move from the left to the right."""
	def hull_pixels(image, box):
		return sum(min(c) > 185 for c in image.crop(box).get_flattened_data())

	def compositor_pixels(variant, disabled):
		crown = (540, 36, 940, 162)
		diff = ImageChops.difference(load(variant), load(disabled))
		return sum(max(c) > 5 for c in diff.crop(crown).get_flattened_data())

	day, back = load("face_dbg_hull"), load("back_dbg_hull")
	left, right = (320, 323, 505, 607), (796, 46, 955, 300)
	old = compositor_pixels("face_p33", "face_p33_nocomp")
	new = compositor_pixels("face_p34", "face_p34_nocomp")
	face = ImageChops.difference(load("face_p33"), load("face_p34"))
	lines = load("dbg_lines")
	# Green without red marks a contact missed by the original Sobel pass.
	def contacts(box):
		return sum(g > 85 and r < 40 for r, g, _ in lines.crop(box).get_flattened_data())

	checks = {
		"left lock thickens in shadow": hull_pixels(back, left) > 1.07 * hull_pixels(day, left),
		"right lock thins in light": hull_pixels(back, right) < 0.85 * hull_pixels(day, right),
		"less double ink along crown": 80 < new < 0.65 * old,
		"collar and bow gain internal lines": contacts((571, 285, 784, 436)) > 200
			and contacts((580, 461, 721, 574)) > 120,
		"skirt panel free of hull triangles": hull_pixels(load("dbg_hull"), (672, 628, 719, 703)) < 5,
		"iris and cheek interiors preserved": all(
			max(hi for _, hi in face.crop(box).getextrema()) <= 3
			for box in ((650, 355, 695, 378), (827, 340, 850, 360), (721, 406, 770, 453))),
	}
	print(f"crown pixels changed by compositor P3.3/P3.4: {old}/{new}")
	for name, ok in checks.items():
		print(f"{name}: {ok}")
	return all(checks.values())


def check_surface_finish():
	"""Silk, matte cloth and gold should react differently to the same key."""
	mask = load("dbg_finish")
	obi = load("obi_dbg_finish")
	sleeve = (265, 325, 526, 356)
	seam = (427, 321, 458, 351)
	embroidery = (360, 468, 470, 525)
	gem = (597, 301, 660, 355)
	palm = (510, 348, 702, 435)
	silk = ImageChops.difference(load("ramp"), load("nosilk"))

	def mean(image, box):
		return ImageStat.Stat(image.crop(box)).mean

	def response(view):
		return mean(load(view + "dbg_specular"), (439, 95, 899, 468))

	front, side, back = [response(f) for f in ("obi_", "obi_side_", "obi_backlight_")]
	checks = {
		"continuous silk across sleeve UV split": mask.crop(seam).getextrema()[1][0] > 210,
		"sleeve catches light, embroidery stays muted": mean(silk, sleeve)[1] > 6 and mean(silk, embroidery)[1] < 1,
		"matte belt below satin sash": mean(obi, (782, 376, 850, 428))[2] > 220
			and mean(obi, (669, 145, 804, 196))[1] > 220,
		"skin and palm excluded": not mask.crop((679, 369, 694, 380)).getbbox()
			and not load("palm_dbg_finish").crop(palm).getbbox(),
		"silk fades in backlight": front[1] > 2 * back[1],
		"gold and silk respond to camera angle": side[0] > 1.2 * front[0] and side[1] > 1.15 * front[1],
	}
	box = (485, 149, 811, 510)
	# P3.5 introduced strong dark facets. P3.9 deliberately lifts those lows
	# and has its own comparison against P3.8 in check_reflections.py.
	for old, new in [("obi_p34", "obi_p35"), ("obi_sunset_p34", "obi_sunset_p35")]:
		before, after = load(old), load(new)
		samples = zip(*(im.crop(box).get_flattened_data() for im in (before, after, obi)))
		gold = [(a, b) for a, b, m in samples if m[0] > 233]
		checks[f"{new} bright and dark gold facets"] = (sum(b[0] > a[0] + 10 for a, b in gold) > 900
			and sum(b[1] < a[1] - 6 for a, b in gold) > 3500 and sum(min(b) > 230 for _, b in gold) < 20)
		diff = ImageChops.difference(before.crop(gem), after.crop(gem))
		checks[f"{new} glowing emblem preserved"] = max(hi for _, hi in diff.getextrema()) <= 3
	for name, ok in checks.items():
		print(f"{name}: {ok}")
	return all(checks.values())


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
	checks.append(check_hand_and_weapon())
	checks.append(check_details())
	checks.append(check_lighting())
	checks.append(check_face_light())
	checks.append(check_hair_light())
	checks.append(check_outfit_ao())
	checks.append(check_outlines())
	checks.append(check_surface_finish())
	for variant in ("nocomp", "nometal"):
		delta = ImageChops.difference(current, load(variant))
		changed = sum(max(pixel) > 5 for pixel in delta.get_flattened_data())
		print(f"{variant}: {changed} pixels changed by more than 5/255")
		checks.append(changed > 1000)
	print("PASS: Raiden studio" if all(checks) else "FAIL: Raiden studio")
	return 0 if all(checks) else 2


if __name__ == "__main__":
	raise SystemExit(main())
