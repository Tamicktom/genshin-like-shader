#!/usr/bin/env python3
"""Author linear lighting controls in Raiden's 1024-texel UV space.

Run from any directory. These shapes are independent of albedo and of the
mesh bake. Y increases towards the top of the head on the face and bangs.
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parents[1] / "looks/details"


def channel():
	return Image.new("L", (1024, 1024))


def smooth(a, b, x):
	t = min(1., max(0., (x - a) / (b - a)))
	return t * t * (3 - 2 * t)


def face():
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
	# The light break narrows towards the lower lid as the sun turns away.
	# Vary the cutoff inside it so the entire patch never switches at once.
	for y in range(456, 518):
		t = (y - 456) / 62
		for x in range(313, 410):
			edge = t - abs(x - 362) / 49
			if edge > 0:
				cut = 0.84 + 0.09 * t + 0.062 * edge
				threshold.putpixel((x, y), max(threshold.getpixel((x, y)), round(255 * cut)))
	ImageDraw.Draw(nose).polygon([(519, 451), (525, 476), (537, 486), (544, 473), (538, 458)], 255)
	return Image.merge("RGB", (threshold.filter(ImageFilter.GaussianBlur(3)), weight,
								nose.filter(ImageFilter.GaussianBlur(1.3))))


def head():
	hair, gold, eye = channel(), channel(), channel()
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
	# B = eye finish. A dark upper lid, neutral centre, luminous lower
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
	return Image.merge("RGB", (channel(), gold, channel())).resize((256, 256), Image.Resampling.BOX)


if __name__ == "__main__":
	OUT.mkdir(parents=True, exist_ok=True)
	for name, build in [("face", face), ("head", head), ("body", body)]:
		path = OUT / f"raiden_{name}.png"
		build().save(path)
		print(path.relative_to(OUT.parent.parent))
