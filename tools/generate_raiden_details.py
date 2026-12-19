#!/usr/bin/env python3
"""Author linear lighting controls in Raiden's 1024-texel UV space.

Run from any directory. These shapes are independent of albedo and of the
mesh bake. Y increases towards the top of the head on the face and bangs.
"""
from math import cos, radians
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parents[1] / "looks/details"


def channel():
	return Image.new("L", (1024, 1024))


def smooth(a, b, x):
	t = min(1., max(0., (x - a) / (b - a)))
	return t * t * (3 - 2 * t)


def face(refined=False, cheek_break=True):
	# Cross sections of the moving terminator. Columns are light angles
	# relative to the head in degrees. X is on the mirrored, far cheek.
	angles = (0, 43, 59, 72, 82, 90)
	sections = [
		# y    0   43   59   72   82   90
		(266, 20, 255, 360, 429, 480, 512),
		(330, 20, 273, 366, 435, 490, 512),
		(366, 20, 282, 373, 447, 500, 515),
		(399, 20, 284, 380, 459, 509, 519),
		(430, 20, 282, 382, 469, 517, 527),
		(452, 20, 278, 373, 446, 494, 510),
		(478, 20, 271, 367, 432, 486, 503),
		(524, 20, 257, 336, 426, 503, 516),
		(570, 20, 244, 328, 448, 514, 531),
		(618, 20, 262, 351, 443, 503, 525),
		(692, 20, 285, 373, 453, 502, 523),
		(780, 20, 293, 380, 445, 491, 518),
	]
	if refined:
		# Round the cheek as the key passes 60 degrees. Keep the tip of
		# the nose lit a little longer than the philtrum and nose bridge.
		sections[1:-1] = [
			(330, 20, 276, 372, 444, 493, 512),
			(372, 20, 291, 394, 462, 503, 516),
			(405, 20, 296, 402, 473, 515, 524),
			(427, 20, 291, 392, 462, 510, 521),
			(445, 20, 286, 383, 440, 485, 505),
			(465, 20, 278, 371, 415, 463, 489),
			(488, 20, 269, 362, 424, 484, 503),
			(512, 20, 255, 344, 445, 511, 523),
			(560, 20, 250, 335, 456, 517, 531),
			(618, 20, 264, 351, 443, 503, 525),
			(692, 20, 285, 373, 453, 502, 523),
		]
	threshold, weight, nose = channel(), channel(), channel()
	for a, b in zip(sections, sections[1:]):
		for y in range(a[0], b[0]):
			t = (y - a[0]) / (b[0] - a[0])
			xs = [round(i + (j - i) * t) for i, j in zip(a[1:], b[1:])]
			fade = smooth(266, 344, y) * (1 - smooth(672, 780, y))
			for x in range(190, 610):
				weight.putpixel((x, y), round(255 * fade * smooth(190, 300, x) * (1 - smooth(550, 610, x))))
				angle = 90
				for i in range(1, len(xs)):
					if x < xs[i]:
						f = (x - xs[i - 1]) / (xs[i] - xs[i - 1])
						angle = angles[i - 1] + f * (angles[i] - angles[i - 1])
						break
				threshold.putpixel((x, y), round(255 * angle / 90))
	if cheek_break:
		# The light break narrows towards the lower lid as the sun turns away.
		# Vary the cutoff inside it so the entire patch never switches at once.
		for y in range(456, 518):
			t = (y - 456) / 62
			for x in range(313, 410):
				edge = t - abs(x - 362) / 49
				if refined:
					edge = t ** 0.72 - abs(x - 366 - 10 * t) / 42
				if edge > 0:
					cut = 0.84 + 0.09 * t + 0.062 * edge
					threshold.putpixel((x, y), max(threshold.getpixel((x, y)), round(255 * cut)))
	ImageDraw.Draw(nose).polygon([(519, 451), (525, 476), (537, 486), (544, 473), (538, 458)], 255)
	return Image.merge("RGB", (threshold.filter(ImageFilter.GaussianBlur(3)), weight,
								nose.filter(ImageFilter.GaussianBlur(1.3))))


def angular_threshold():
	# Sun azimuth at half light, in Raiden's mirrored face UVs. The far
	# cheek is on the left. Each row spans both sides, including backlight.
	xs = (0, 250, 320, 365, 402, 420, 449, 467, 486, 502, 512, 523, 550, 610, 700, 780, 1024)
	rows = [
		# v   rim             under eye       nose               near cheek
		(180, 38, 52, 59, 64, 67, 68, 70, 73, 77, 83, 90, 96, 101, 106, 116, 125, 140),
		(320, 41, 61, 68, 72, 74, 75, 76, 77, 78, 82, 90, 96, 100, 106, 112, 120, 139),
		(390, 42, 62, 70, 74, 77, 78, 77, 76, 76, 80, 90, 97, 101, 106, 111, 119, 138),
		(425, 42, 62, 70, 76, 82, 84, 81, 76, 73, 79, 90, 98, 102, 106, 111, 119, 138),
		(449, 42, 62, 70, 78, 91, 94, 84, 79, 72, 74, 90, 99, 103, 106, 111, 119, 138),
		(473, 42, 62, 70, 79, 96,100, 92, 84, 76, 70, 90, 99, 102, 106, 111, 119, 138),
		(508, 42, 62, 70, 85,101,102, 96, 87, 81, 82, 90, 97, 101, 106, 111, 119, 138),
		(555, 42, 62, 70, 79, 84, 86, 87, 86, 85, 87, 90, 96, 100, 106, 111, 119, 138),
		(700, 42, 61, 68, 73, 75, 76, 78, 80, 83, 87, 90, 94,  99, 106, 112, 120, 138),
	]
	result = channel()
	pixels = result.load()
	# A single linear channel stores (1 - cos(angle)) / 2. Extend the
	# outer rows through the forehead and the projected neck.
	seg = 0
	for y in range(1024):
		while seg < len(rows) - 2 and y >= rows[seg + 1][0]:
			seg += 1
		a, b = rows[seg:seg + 2]
		t = min(1., max(0., (y + 0.5 - a[0]) / (b[0] - a[0])))
		angles = [lo + (hi - lo) * t for lo, hi in zip(a[1:], b[1:], strict=True)]
		for x0, x1, lo, hi in zip(xs[:-1], xs[1:], angles[:-1], angles[1:], strict=True):
			for x in range(x0, x1):
				angle = lo + (hi - lo) * (x + 0.5 - x0) / (x1 - x0)
				pixels[x, y] = round(127.5 * (1. - cos(radians(angle))))
	# The nose casts a small wedge toward the far cheek before the cheek
	# itself turns. Join its base to the moving underside shadow.
	nose = [(501, 483), (492, 470), (484, 451), (498, 443), (504, 457)]
	ImageDraw.Draw(result).polygon(nose, round(127.5 * (1. - cos(radians(56)))))
	return result.filter(ImageFilter.GaussianBlur(3))


def face_light():
	# R is the silhouette at the forehead in the original (unmirrored)
	# face UVs. Trace the parting and tips separately so the gaps survive.
	fringe = channel()
	draw = ImageDraw.Draw(fringe)
	draw.polygon([(190, 938), (190, 570), (250, 531), (283, 604),
				  (302, 706), (327, 626), (347, 676), (360, 744),
				  (388, 821), (408, 722), (427, 667), (450, 607),
				  (438, 661), (465, 631), (514, 606), (477, 664),
				  (455, 711), (492, 656), (531, 615), (563, 628),
				  (548, 685), (569, 628), (612, 625), (607, 683),
				  (631, 627), (650, 633), (642, 697), (672, 634),
				  (715, 622), (780, 570), (844, 569), (844, 938)], 255)
	# G is fixed to the lids and underside of the jaw. The latter continues
	# onto both neck meshes via the same projection as the face ramp.
	contact = channel()
	for y in range(118, 640):
		for x in range(165, 859):
			dx = abs(x - 512)
			jaw = smooth(122, 160, y) * smooth(278, 207, y - 0.00125 * dx * dx)
			jaw *= smooth(314, 182, dx)
			d = (dx - 159) / 77
			lid = 0.
			if abs(d) < 1.1:
				top = 569 - 12 * d * d + 5 * d
				lid = smooth(top - 12, top + 1, y) * smooth(top + 35, top + 12, y)
				lid *= smooth(1.1, 0.77, abs(d))
			contact.putpixel((x, y), round(255 * max(jaw, lid * 0.80)))
	# B is sampled on the light-facing half, unlike the fixed R/G channels.
	return Image.merge("RGBA", (fringe.filter(ImageFilter.GaussianBlur(2.1)),
								contact.filter(ImageFilter.GaussianBlur(2)), face(refined=True).getchannel("R"),
								angular_threshold()))


def cheek_threshold():
	# One smooth arc per threshold, sampled at texel centres. The nose belongs
	# to the central side-light contour in the shader, not every cheek isoline.
	cheek = channel()
	pixels = cheek.load()
	for y in range(1024):
		v = (y + 0.5) / 1024
		curve = 0.94 + 2.25 * (v - 0.45) ** 2
		for x in range(1024):
			u = (x + 0.5) / 1024
			value = curve + 1.92 * (u - 0.5)
			pixels[x, y] = round(255 * min(1.0, max(0.0, value)))
	return cheek


def face_relief():
	# Keep the old cheek and glint available for direct A/B comparisons.
	legacy = face(refined=True, cheek_break=False).getchannel("R")
	glint, underside = channel(), channel()
	# Facing the sun, both marks straddle the painted nose tip at u=0.5.
	# They slide in opposite directions as the key moves.
	ImageDraw.Draw(glint).polygon([(509, 453), (506, 464), (512, 478),
								   (518, 465), (516, 456)], 255)
	ImageDraw.Draw(underside).polygon([(500, 451), (510, 440), (515, 439),
									   (524, 449), (517, 456), (512, 460), (505, 457)], 255)
	return Image.merge("RGBA", (cheek_threshold(), glint.filter(ImageFilter.GaussianBlur(1.2)),
								underside.filter(ImageFilter.GaussianBlur(1.8)), legacy))


def head():
	hair, gold = channel(), channel()
	# Broken strokes follow the parting and the different UV directions
	# of the fringe, side locks and crown. Leave the gaps between locks.
	draw = ImageDraw.Draw(hair)
	for value, vertices in [
		(130, [(348, 213), (357, 229), (361, 217), (358, 210), (354, 217)]),
		(212, [(363, 210), (369, 221), (373, 210), (378, 215), (376, 207), (368, 207)]),
		(106, [(381, 205), (385, 216), (389, 207), (387, 202)]),
		(180, [(397, 195), (401, 207), (406, 201), (417, 203), (422, 197), (407, 199)]),
		(220, [(422, 196), (426, 205), (428, 199), (436, 201), (441, 193), (435, 196), (431, 193)]),
		(126, [(447, 193), (449, 203), (454, 199), (455, 189)]),
		(192, [(460, 191), (465, 205), (470, 191), (472, 180), (466, 190)]),
		(115, [(476, 187), (480, 204), (482, 197), (482, 188)]),
		(150, [(828, 945), (833, 958), (843, 964), (838, 953)]),
		(215, [(837, 967), (838, 977), (834, 978), (841, 980), (850, 975), (842, 974)]),
		(145, [(840, 985), (842, 997), (847, 1000), (844, 990), (849, 987)]),
		(165, [(842, 1002), (847, 1014), (852, 1013), (855, 1004), (849, 1009)]),
		(122, [(583, 977), (591, 969), (601, 976), (589, 977), (585, 985)]),
		(130, [(565, 831), (581, 815), (600, 817), (582, 822), (576, 830)]),
		(152, [(607, 812), (628, 790), (645, 793), (630, 796), (612, 818)]),
		(110, [(653, 785), (671, 777), (698, 778), (683, 782), (674, 788)]),
		(131, [(709, 778), (745, 784), (752, 794), (734, 786), (709, 784)]),
		(110, [(765, 794), (799, 815), (777, 805), (763, 802)]),
	]:
		draw.polygon(vertices, value)
	# Polish is gated by the metal ID in the shader. Clasp loops and the
	# comb reflect more strongly than the small fittings and gold cord.
	draw = ImageDraw.Draw(gold)
	draw.rectangle((582, 1, 772, 45), 246)
	draw.rectangle((771, 1, 851, 86), 153)
	draw.polygon([(503, 279), (568, 148), (701, 148), (640, 286)], 193)
	draw.rectangle((716, 136, 876, 299), 232)
	draw.rectangle((910, 205, 1023, 325), 209)
	draw.rectangle((832, 472, 1023, 562), 122)
	# B shares disjoint hair and iris islands. Keep the P1 strokes in R
	# for older looks. Group the new fringe into wide planes separated by
	# narrow, tapered catches. The centre part interrupts the main band.
	locks = channel()
	draw = ImageDraw.Draw(locks)
	for value, vertices in [
		(112, [(348, 214), (354, 224), (354, 212)]),
		(174, [(359, 211), (362, 221), (371, 218), (382, 214), (386, 208),
			   (381, 211), (377, 209), (374, 212), (366, 209), (362, 205)]),
		(116, [(387, 203), (390, 214), (392, 212), (390, 205)]),
		(210, [(401, 198), (406, 212), (407, 205), (415, 207), (421, 203),
			   (431, 204), (437, 201), (441, 195), (432, 197), (429, 193),
			   (426, 198), (414, 197), (411, 201)]),
		(132, [(445, 193), (448, 206), (449, 200), (448, 194)]),
		(104, [(459, 192), (464, 200), (464, 195), (477, 188), (468, 190)]),
		(93, [(465, 201), (469, 196), (467, 201)]),
		(135, [(828, 946), (833, 959), (843, 963), (838, 953)]),
		(180, [(837, 969), (835, 981), (840, 995), (846, 998), (843, 985),
			   (849, 979), (842, 977)]),
		(106, [(842, 1005), (852, 1012), (850, 1006)]),
		(122, [(584, 978), (591, 970), (596, 976), (584, 985)]),
		(112, [(564, 833), (584, 812), (590, 813), (575, 827)]),
		(174, [(601, 819), (622, 792), (643, 788), (658, 784), (640, 798),
			   (623, 801), (614, 813)]),
		(104, [(665, 786), (674, 776), (681, 777)]),
		(145, [(699, 777), (739, 780), (763, 798), (735, 787), (705, 785)]),
		(94, [(779, 799), (799, 816), (777, 806)]),
	]:
		draw.polygon(vertices, value)
	# Leave a hairline of base colour through the broadest lock.
	draw.line([(417, 197), (420, 207)], 32, width=1)
	eye = locks.filter(ImageFilter.GaussianBlur(0.65))
	# Eye finish. A dark upper lid, neutral centre, luminous lower
	# crescent, isolated catchlights. Pupil is a separate island.
	draw = ImageDraw.Draw(eye)
	draw.rectangle((844, 0, 1023, 239), 128)
	for y in range(205):
		for x in range(848, 1019):
			r = ((x - 932) / 75) ** 2
			lower = smooth(85, 40, y + 42 * r) * smooth(1, 26, y)
			upper = smooth(95, 161, y + 28 * r)
			eye.putpixel((x, y), round(128 + 84 * lower - 113 * upper))
	draw.ellipse((981, 178, 1023, 235), 128)
	draw.ellipse((854, 184, 887, 229), 255)
	draw.ellipse((886, 208, 925, 240), 234)
	return Image.merge("RGB", (hair.filter(ImageFilter.GaussianBlur(0.7)), gold, eye))


def body():
	# Broad weight regions for the fittings. The material ID supplies the
	# exact edges. This atlas can therefore be stored at quarter resolution.
	gold = channel()
	draw = ImageDraw.Draw(gold)
	draw.rectangle((394, 170, 545, 469), 150)
	draw.rectangle((690, 269, 799, 395), 206)
	draw.rectangle((668, 577, 792, 713), 206)
	draw.rectangle((390, 595, 568, 801), 182)
	draw.rectangle((954, 0, 1023, 173), 146)
	draw.rectangle((834, 746, 1023, 1001), 244)

	# Body and Dress share this layout. R selects the finish, B varies from
	# matte to silk. Keep exposed skin, flowers and emblem islands clear.
	fabric, silk = channel(), channel()
	coverage, sheen = ImageDraw.Draw(fabric), ImageDraw.Draw(silk)

	def panel(points, weight):
		coverage.polygon(points, 255)
		sheen.polygon(points, weight)

	# Long skirt panels, folded collar, light sleeves and their patterned lining.
	panel([(0, 0), (391, 0), (391, 495), (0, 495)], 174)
	panel([(0, 496), (370, 496), (370, 699), (0, 699)], 205)
	panel([(396, 0), (838, 0), (838, 54), (396, 54)], 163)
	# Both ends of the split upper sleeve need the same weight and padding.
	panel([(605, 44), (773, 44), (773, 157), (680, 138), (605, 138)], 205)
	panel([(0, 700), (452, 700), (452, 797), (365, 882), (60, 895), (0, 899)], 205)
	panel([(0, 980), (135, 885), (355, 882), (539, 936), (539, 1023), (0, 1023)], 188)
	# Dampen the woven motifs in the sleeves. The warm details stay textile.
	sheen.polygon([(149, 721), (451, 721), (451, 797), (363, 881), (116, 881)], 54)
	sheen.polygon([(0, 980), (135, 885), (313, 885), (229, 985), (0, 999)], 54)
	# Matte bodice, stocking and red backing. Satin sash above the braided cord.
	# Follow the diagonal armour edge to avoid both hands on the same atlas.
	panel([(394, 170), (461, 170), (461, 196), (549, 288), (636, 282),
		  (591, 469), (394, 469)], 0)
	panel([(833, 0), (946, 0), (1023, 184), (1023, 359), (754, 359)], 0)
	panel([(765, 416), (897, 512), (1023, 453), (1023, 585), (765, 585)], 0)
	panel([(758, 588), (1023, 588), (1023, 718), (976, 800), (765, 776)], 71)
	panel([(510, 830), (935, 830), (914, 949), (542, 949)], 36)
	panel([(439, 794), (647, 791), (708, 743), (831, 780), (994, 799),
		  (994, 821), (928, 846), (830, 846), (741, 824),
		  (644, 846), (517, 846), (439, 822)], 245)
	sheen.rectangle((511, 864, 934, 894), 5)
	# Include the gold fittings but leave both circular emblems on their
	# existing response, including the thin gold inlays around the glow.
	for box in [(690, 269, 799, 395), (668, 577, 792, 713),
				(390, 595, 568, 701), (954, 0, 1023, 173), (834, 746, 1023, 801)]:
		coverage.rectangle(box, 255)
	coverage.ellipse((450, 694, 557, 803), 0)
	coverage.ellipse((920, 873, 1012, 965), 0)
	blur = ImageFilter.GaussianBlur(2.5)
	return Image.merge("RGB", (fabric.filter(blur), gold, silk.filter(blur))).resize((256, 256), Image.Resampling.BOX)


def cloth_shadow():
	# Body UVs. Red extends shadow, green extends light. The hanging sleeve
	# runs left to right in the atlas, with its cuff along the top edge.
	shade, light = channel(), channel()
	dark, bright = ImageDraw.Draw(shade), ImageDraw.Draw(light)
	# Turn the cloth under the arm and let a broad lit plane sweep around
	# the embroidered crest. Stop short of the clasp and the separate lining.
	dark.polygon([(58, 707), (56, 872), (167, 865), (189, 839),
				  (140, 815), (107, 768), (99, 706)], 170)
	bright.polygon([(116, 706), (128, 758), (169, 810), (221, 848),
					(262, 851), (303, 819), (325, 777), (354, 706)], 136)
	dark.polygon([(358, 706), (335, 765), (308, 811), (333, 841),
				  (385, 821), (428, 788), (440, 706)], 142)
	# The upper sash folds across the red backing. Keep its crest lit and
	# turn the lower lip into shade before the knot. Leave the cord clear.
	bright.polygon([(649, 800), (708, 755), (753, 781), (813, 798),
					(786, 812), (741, 801), (698, 791)], 128)
	dark.polygon([(650, 818), (695, 806), (734, 815), (784, 826),
				  (819, 818), (812, 845), (753, 838), (704, 823)], 218)
	dark.polygon([(690, 829), (768, 839), (812, 845), (802, 858),
				  (749, 857), (719, 844)], 190)
	bright.polygon([(703, 919), (750, 907), (792, 912),
					(774, 923), (736, 927)], 114)
	blur = ImageFilter.GaussianBlur(4)
	return Image.merge("RGB", (shade.filter(blur), light.filter(blur), channel())).resize(
		(512, 512), Image.Resampling.BOX)


def weapon():
	# Satin on the wide guard faces, brighter on the narrow gold inlays.
	gold = channel()
	draw = ImageDraw.Draw(gold)
	draw.rectangle((245, 0, 1023, 1023), 65)
	draw.rectangle((245, 0, 438, 1023), 154)
	draw.rectangle((245, 422, 438, 495), 208)
	return Image.merge("RGB", (channel(), gold, channel())).resize((256, 256), Image.Resampling.BOX)


if __name__ == "__main__":
	OUT.mkdir(parents=True, exist_ok=True)
	for name, build in [("face", face), ("face_light", face_light),
					("face_relief", face_relief), ("head", head), ("body", body),
					("cloth_shadow", cloth_shadow), ("weapon", weapon)]:
		path = OUT / f"raiden_{name}.png"
		build().save(path)
		print(path.relative_to(OUT.parent.parent))
