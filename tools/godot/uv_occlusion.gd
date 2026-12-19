extends RefCounted
## Deterministic local AO for rigid, indexed, single-surface meshes.
const SIZE := 512
const RAYS := 28

var tree := TriangleMesh.new()
var samples := PackedVector3Array()


func setup(faces: PackedVector3Array) -> bool:
	# Cosine-weighted hemisphere with a deterministic golden-angle sequence.
	for i in RAYS:
		var r := sqrt((i + 0.5) / RAYS)
		var a := i * 2.39996323
		samples.append(Vector3(r * cos(a), r * sin(a), sqrt(1.0 - r*r)))
	return tree.create_from_faces(faces)


## Return wide and tight contact weights from the same set of rays.
func occlusion(point: Vector3, normal: Vector3, reach: float) -> Vector2:
	var frame := Basis.looking_at(-normal, Vector3.RIGHT if absf(normal.y) > 0.95 else Vector3.UP)
	var start := point + normal * 0.012
	var blocked := Vector2.ZERO
	for ray in samples:
		var hit := tree.intersect_segment(start, start + (frame * ray) * reach)
		if not hit.is_empty():
			var distance := start.distance_to(hit.position)
			blocked.x += 1.0 - smoothstep(0.08, reach, distance)
			blocked.y += 1.0 - smoothstep(0.02, 0.14, distance)
	return blocked / RAYS


## The callback returns RGB weights with unit alpha.
func rasterize(node: MeshInstance3D, controls: Callable) -> Image:
	var arrays := node.mesh.surface_get_arrays(0)
	var pos: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
	var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
	var normal_basis := node.global_basis.inverse().transposed()
	for i in pos.size():
		pos[i] = node.global_transform * pos[i]
		normals[i] = (normal_basis * normals[i]).normalized()
		uv[i] = uv[i] * SIZE - Vector2.ONE * 0.5

	# Accumulate overlapping islands before filtering. Alpha stores the count.
	var image := Image.create_empty(SIZE, SIZE, false, Image.FORMAT_RGBAF)
	for t in range(0, indices.size(), 3):
		var i := indices[t]
		var j := indices[t+1]
		var k := indices[t+2]
		var a := uv[i]
		var b := uv[j]
		var c := uv[k]
		var area := (b-a).cross(c-a)
		if absf(area) < 0.00001:
			continue
		var lo := a.min(b).min(c).ceil().max(Vector2.ZERO)
		var hi := a.max(b).max(c).floor().min(Vector2.ONE * (SIZE-1))
		for y in range(int(lo.y), int(hi.y)+1):
			for x in range(int(lo.x), int(hi.x)+1):
				var p := Vector2(x, y)
				var u := (b-p).cross(c-p) / area
				var v := (c-p).cross(a-p) / area
				var w := 1.0-u-v
				if minf(u, minf(v, w)) < 0.0:
					continue
				var point := u*pos[i] + v*pos[j] + w*pos[k]
				var n := (u*normals[i] + v*normals[j] + w*normals[k]).normalized()
				image.set_pixel(x, y, image.get_pixel(x, y) + controls.call(point, n))

	# A normalized tent filter also pads UV borders without black seams.
	var output := Image.create_empty(SIZE, SIZE, false, Image.FORMAT_RGB8)
	for y in SIZE:
		for x in SIZE:
			var sum := Color(0, 0, 0, 0)
			for dy in range(maxi(-2, -y), mini(3, SIZE-y)):
				for dx in range(maxi(-2, -x), mini(3, SIZE-x)):
					sum += image.get_pixel(x+dx, y+dy) * float((3-absi(dx))*(3-absi(dy)))
			if sum.a > 0.0:
				output.set_pixel(x, y, sum / sum.a)
	return output
