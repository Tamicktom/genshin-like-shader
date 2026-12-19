extends SceneTree
## Project the facial lighting onto a short band of the adjoining neck mesh.
## RGB data: R = face-lighting weight, GB = nearest face-boundary UV folded to
## the right half (U >= 0.5). The shader restores the side in head space because
## these body atlases overlap the left/right neck UVs.
## Import lossless, without mipmaps or source_color. Source assets are untouched.
## Run with model=, face=<texture substring>, body=<texture substring>, out=.
## width and tolerance are in the imported model root's units (not scene meters).

const PosedMesh = preload("res://tools/godot/posed_mesh.gd")

var size := 1024
var width := 0.6
var tolerance := 0.002


func _initialize() -> void:
	call_deferred("bake")


func bake() -> void:
	var args := {}
	for arg in OS.get_cmdline_user_args():
		var kv := arg.split("=", true, 1)
		if kv.size() == 2:
			args[kv[0]] = kv[1]
	for key in ["model", "face", "body", "out"]:
		if not args.has(key):
			push_error("bake_face_neck_blend: missing " + key)
			quit(1)
			return
	size = int(args.get("size", "1024"))
	width = float(args.get("width", "0.6"))
	tolerance = float(args.get("tolerance", "0.002"))
	if size < 2 or width <= 0.0 or tolerance <= 0.0:
		push_error("bake_face_neck_blend: size, width and tolerance must be positive")
		quit(1)
		return
	var model = load(args["model"]).instantiate()
	root.add_child(model)
	await process_frame
	await process_frame
	var faces := []
	var bodies := []
	collect(model, model.global_transform.affine_inverse(), args["face"], faces)
	collect(model, model.global_transform.affine_inverse(), args["body"], bodies)
	model.free()
	if faces.is_empty() or bodies.is_empty():
		push_error("bake_face_neck_blend: missing face/body surfaces")
		quit(1)
		return
	faces.sort_custom(func(a, b): return a.vertices.size() > b.vertices.size())
	var face: Dictionary = faces[0]
	print("selected face vertices=", face.vertices.size(), " triangles=", face.indices.size()/3)
	var shared := {}
	for i in face.vertices.size():
		for body in bodies:
			for p in body.vertices:
				if face.vertices[i].distance_squared_to(p) < tolerance * tolerance:
					shared[i] = true
					break
	print("shared vertices=",shared.size())
	var edges := {}
	for t in range(0, face.indices.size(), 3):
		for k in 3:
			var a: int = face.indices[t + k]
			var b: int = face.indices[t + (k + 1) % 3]
			var edge := Vector2i(mini(a, b), maxi(a, b))
			edges[edge] = edges.get(edge, 0) + 1
	var segments := []
	for edge in edges:
		if edges[edge] == 1 and shared.has(edge.x) and shared.has(edge.y):
			segments.append([face.vertices[edge.x], face.vertices[edge.y], face.uv[edge.x], face.uv[edge.y]])
	if segments.is_empty():
		push_error("bake_face_neck_blend: no shared boundary; check tolerance/model units")
		quit(1)
		return
	var image := Image.create(size, size, false, Image.FORMAT_RGBA8)
	image.fill(Color(0, 0, 0, 1))
	var coverage := PackedByteArray()
	coverage.resize(size * size)
	for body in bodies:
		raster(body, segments, image, coverage)
	# Pad UV islands so bilinear filtering does not sample zero at their borders.
	for pass_index in 4:
		var src := image.duplicate()
		var cov := coverage.duplicate()
		for y in range(1, size - 1):
			for x in range(1, size - 1):
				var i := y * size + x
				if cov[i] != 0:
					continue
				for offset in [Vector2i(-1, 0), Vector2i(1, 0), Vector2i(0, -1), Vector2i(0, 1)]:
					if cov[(y + offset.y) * size + x + offset.x] != 0:
						image.set_pixel(x, y, src.get_pixel(x + offset.x, y + offset.y))
						coverage[i] = 1
						break
	var err := image.save_png(ProjectSettings.globalize_path(args["out"]))
	print("bake_face_neck_blend: %d seam segments, width %.3f, wrote %s (%s)" % [segments.size(), width, args["out"], error_string(err)])
	quit(0 if err == OK else 1)


func collect(node: Node, to_root: Transform3D, texture: String, surfaces: Array) -> void:
	if node is MeshInstance3D and node.mesh != null:
		for s in node.mesh.get_surface_count():
			var mat = node.mesh.surface_get_material(s)
			if not mat is BaseMaterial3D or mat.albedo_texture == null or not texture in mat.albedo_texture.resource_path:
				continue
			var arr = node.mesh.surface_get_arrays(s)
			var vertices := PosedMesh.world_vertices(node, s)
			for i in vertices.size():
				vertices[i] = to_root * vertices[i]
			print("bake surface ", node.name, "/", s, " vertices=", vertices.size(), " skinned=", node.skin != null)
			surfaces.append({"vertices": vertices, "uv": arr[Mesh.ARRAY_TEX_UV], "indices": arr[Mesh.ARRAY_INDEX]})
	for child in node.get_children():
		collect(child, to_root, texture, surfaces)


func projection(p: Vector3, segments: Array) -> Color:
	var best := INF
	var uv := Vector2.ZERO
	for seg in segments:
		var ab: Vector3 = seg[1] - seg[0]
		var t := clampf((p - seg[0]).dot(ab) / maxf(ab.length_squared(), 1e-12), 0.0, 1.0)
		var distance := p.distance_squared_to(seg[0] + ab * t)
		if distance < best:
			best = distance
			uv = seg[2].lerp(seg[3], t)
	# A tiny full-weight plateau absorbs import mismatch and bilinear filtering.
	var weight := 1.0 - smoothstep(tolerance * 4.0, width, sqrt(best))
	return Color(weight, 0.5 + absf(uv.x - 0.5), uv.y, 1)


func raster(s: Dictionary, segments: Array, image: Image, coverage: PackedByteArray) -> void:
	var band_bounds := AABB(segments[0][0], Vector3.ZERO)
	for seg in segments:
		band_bounds = band_bounds.expand(seg[0]).expand(seg[1])
	band_bounds = band_bounds.grow(width)
	for t in range(0, s.indices.size(), 3):
		var ia: int = s.indices[t]
		var ib: int = s.indices[t + 1]
		var ic: int = s.indices[t + 2]
		# Test triangle bounds, not only vertices: a long neck triangle may cross
		# the band even when all three of its vertices are outside the radius.
		var triangle_bounds := AABB(s.vertices[ia], Vector3.ZERO).expand(s.vertices[ib]).expand(s.vertices[ic]).grow(tolerance)
		if not band_bounds.intersects(triangle_bounds):
			continue
		var a: Vector2 = s.uv[ia] * size
		var b: Vector2 = s.uv[ib] * size
		var c: Vector2 = s.uv[ic] * size
		var area := (b - a).cross(c - a)
		if absf(area) < 1e-8:
			continue
		for y in range(maxi(0, int(floor(minf(a.y, minf(b.y, c.y))))), mini(size - 1, int(ceil(maxf(a.y, maxf(b.y, c.y))))) + 1):
			for x in range(maxi(0, int(floor(minf(a.x, minf(b.x, c.x))))), mini(size - 1, int(ceil(maxf(a.x, maxf(b.x, c.x))))) + 1):
				var p := Vector2(x + 0.5, y + 0.5)
				var w0 := (b - p).cross(c - p) / area
				var w1 := (c - p).cross(a - p) / area
				var w2 := 1.0 - w0 - w1
				if minf(w0, minf(w1, w2)) < -1e-4:
					continue
				var value := projection(s.vertices[ia] * w0 + s.vertices[ib] * w1 + s.vertices[ic] * w2, segments)
				# Mirrored UVs may overlap triangles with different tessellation.
				# Retain the closest seam instead of punching holes with the last face.
				if value.r > image.get_pixel(x, y).r:
					image.set_pixel(x, y, value)
				coverage[y * size + x] = 1
