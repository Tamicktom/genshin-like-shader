extends SceneTree
## Bake a Genshin-style face shadow map from the face mesh geometry.
##
## Contract (genshin_toon.gdshader, use_face_shadow):
##   face_angle = 2θ/π for a light rotated θ from head-forward toward head-right
##   (light on the left samples the UV mirrored around face_mirror_axis).
##   A texel is lit while  map > face_angle.
## So each texel stores 2θ*/π, where θ* is the last light angle (front → right
## side) at which the texel still faces the light. With the head frame
## (right, forward) and a normal n = (x, z):  x >= 0 → 1;  else θ* = atan2(z, -x).
##
## Raw normals give noisy cheeks, painted Genshin maps are smooth sweeps. The
## normal is blended with an ellipsoid normal around the face centre (`blend`)
## and the result is lightly blurred inside the island.
##
## Usage (user args after `--`):
##   $GODOT --path . --headless -s res://tools/godot/bake_face_map.gd -- \
##       model=res://assets/ganyu/source/ganyu.fbx tex=Face_Diffuse \
##       out=res://looks/ganyu_face_shadow.png [size=1024] [blend=0.55] [blur=2]
##
## `tex` selects every surface whose albedo texture path contains it; the
## surface with the most triangles defines the centre / width and is drawn last.
##
## Geometry is moved into the model root's space. The head frame is estimated
## from the face UVs (posed heads are turned/tilted) and printed as a HeadAxes
## basis: put that basis on the character's HeadAxes Marker3D so the shader's
## head_forward/head_right match the bake. frame=root forces +Z forward / +Y up
## (optionally forward=x,y,z up=x,y,z).

var size := 1024
var blend := 0.55
var blur_passes := 2


func _initialize() -> void:
	var args := {}
	for arg in OS.get_cmdline_user_args():
		var kv := arg.split("=", true, 1)
		if kv.size() == 2:
			args[kv[0]] = kv[1]

	if not args.has("model") or not args.has("tex") or not args.has("out"):
		push_error("bake_face_map: need model=, tex=, out=")
		quit(1)
		return

	size = int(args.get("size", "1024"))
	blend = float(args.get("blend", "0.55"))
	blur_passes = int(args.get("blur", "2"))

	var scene: PackedScene = load(args["model"])
	if scene == null:
		push_error("bake_face_map: cannot load %s" % args["model"])
		quit(1)
		return

	var root := scene.instantiate()
	var surfaces := collect_surfaces(root, args["tex"])
	root.free()
	if surfaces.is_empty():
		push_error("bake_face_map: no surface uses a texture matching '%s'" % args["tex"])
		quit(1)
		return

	# Largest surface = the face skin. It defines the frame and is drawn last.
	surfaces.sort_custom(func(a, b): return a["indices"].size() < b["indices"].size())
	var main: Dictionary = surfaces[surfaces.size() - 1]
	var frame := head_frame(main)
	if args.get("frame", "auto") == "root":
		var forward := parse_vec(args.get("forward", "0,0,1"))
		var up := parse_vec(args.get("up", "0,1,0"))
		up = (up - forward * up.dot(forward)).normalized()
		frame["forward"] = forward
		frame["up"] = up
		frame["right"] = up.cross(forward).normalized()
		refit_centre(main, frame)
	print("bake_face_map: %d surfaces, main tris=%d" % [surfaces.size(), main["indices"].size() / 3])
	print("bake_face_map: forward=%s up=%s right=%s centre=%s half_width=%.4f" % [
		frame["forward"], frame["up"], frame["right"], frame["centre"], frame["half_width"]])

	var values := PackedFloat32Array()
	values.resize(size * size)
	var coverage := PackedByteArray()
	coverage.resize(size * size)
	for surface in surfaces:
		raster_surface(surface, frame, values, coverage)

	for i in blur_passes:
		blur_inside(values, coverage)
	dilate(values, coverage, 4)

	var image := Image.create(size, size, false, Image.FORMAT_RGBA8)
	for y in size:
		for x in size:
			var i := y * size + x
			var v := values[i]
			image.set_pixel(x, y, Color(v, v, v, 1.0 if coverage[i] > 0 else 0.0))

	var out_path: String = args["out"]
	var err := image.save_png(ProjectSettings.globalize_path(out_path))
	print("bake_face_map: mirror axis ≈ %.4f" % mirror_axis(main, frame))
	var b := Basis(frame["right"], frame["up"], frame["forward"])
	print("bake_face_map: HeadAxes basis (root space) = Transform3D(%.5f, %.5f, %.5f, %.5f, %.5f, %.5f, %.5f, %.5f, %.5f, <origin>)" % [
		b.x.x, b.y.x, b.z.x, b.x.y, b.y.y, b.z.y, b.x.z, b.y.z, b.z.z])
	print("bake_face_map: wrote %s (%s)" % [out_path, error_string(err)])
	quit(0 if err == OK else 1)


func parse_vec(text: String) -> Vector3:
	var parts := text.split(",")
	return Vector3(float(parts[0]), float(parts[1]), float(parts[2])).normalized()


## Mirror axis + centre from UV symmetry. A symmetric unwrap maps every face
## vertex (u, v) to a partner near (2a − u, v). Search the axis a whose
## mirrored vertex set best matches the original, then take the 3D centre as the
## mean midpoint of the matched pairs (robust to one-sided strands / ears and to
## islands whose outline is not symmetric).
func refit_centre(s: Dictionary, f: Dictionary) -> void:
	var verts: PackedVector3Array = s["verts"]
	var normals: PackedVector3Array = s["normals"]
	var uvs: PackedVector2Array = s["uvs"]
	var pts: Array[int] = []
	for i in verts.size():
		if normals[i].dot(f["forward"]) > 0.2:
			pts.append(i)

	const CELL := 1.0 / 128.0
	var grid := {}
	for i in pts:
		var key := Vector2i(int(uvs[i].x / CELL), int(uvs[i].y / CELL))
		if not grid.has(key):
			grid[key] = []
		grid[key].append(i)

	var best_axis := 0.5
	var best_score := INF
	var a := 0.35
	while a <= 0.65:
		var score := 0.0
		for i in pts:
			score += minf(nearest_uv(grid, Vector2(2.0 * a - uvs[i].x, uvs[i].y), uvs, CELL)[1], CELL * 2.0)
		if score < best_score:
			best_score = score
			best_axis = a
		a += 0.0025
	f["axis"] = best_axis

	var right: Vector3 = f["right"]
	var mid_sum := 0.0
	var pairs := 0
	for i in pts:
		var hit: Array = nearest_uv(grid, Vector2(2.0 * best_axis - uvs[i].x, uvs[i].y), uvs, CELL)
		if hit[0] >= 0 and hit[1] < CELL:
			mid_sum += (verts[i].dot(right) + verts[hit[0]].dot(right)) * 0.5
			pairs += 1
	var c_sum := Vector3.ZERO
	for i in pts:
		c_sum += verts[i]
	var centre := c_sum / maxi(pts.size(), 1)
	if pairs > 0:
		centre += right * (mid_sum / pairs - centre.dot(right))
	f["centre"] = centre
	var half_width := 0.0
	for i in pts:
		half_width = maxf(half_width, absf((verts[i] - centre).dot(right)))
	f["half_width"] = maxf(half_width, 1e-6)
	print("bake_face_map: symmetry pairs=%d/%d" % [pairs, pts.size()])


## [index, distance] of the nearest UV vertex to `target` within ±1 cell.
func nearest_uv(grid: Dictionary, target: Vector2, uvs: PackedVector2Array, cell: float) -> Array:
	var cx := int(target.x / cell)
	var cy := int(target.y / cell)
	var best := -1
	var best_d := INF
	for dy in range(-1, 2):
		for dx in range(-1, 2):
			var key := Vector2i(cx + dx, cy + dy)
			if not grid.has(key):
				continue
			for j in grid[key]:
				var d := uvs[j].distance_to(target)
				if d < best_d:
					best_d = d
					best = j
	return [best, best_d]


func to_root(root: Node, node: Node) -> Transform3D:
	var xf := Transform3D.IDENTITY
	var n := node
	while n != null and n != root:
		if n is Node3D:
			xf = (n as Node3D).transform * xf
		n = n.get_parent()
	return xf


func collect_surfaces(root: Node, tex_filter: String) -> Array:
	var result := []
	for node in root.find_children("*", "MeshInstance3D", true, false):
		var mi := node as MeshInstance3D
		if mi.mesh == null:
			continue
		var xf := to_root(root, mi)
		var nbasis := xf.basis.inverse().transposed()
		for s in mi.mesh.get_surface_count():
			var mat := mi.mesh.surface_get_material(s)
			var path := ""
			if mat is BaseMaterial3D and mat.albedo_texture != null:
				path = mat.albedo_texture.resource_path
			if not path.contains(tex_filter):
				continue
			var arrays := mi.mesh.surface_get_arrays(s)
			var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
			var verts: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
			var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
			for i in verts.size():
				verts[i] = xf * verts[i]
				normals[i] = (nbasis * normals[i]).normalized()
			if indices.is_empty():
				indices.resize(verts.size())
				for i in verts.size():
					indices[i] = i
			result.append({
				"name": mi.name,
				"verts": verts,
				"normals": normals,
				"uvs": arrays[Mesh.ARRAY_TEX_UV],
				"indices": indices,
			})
	return result


## Head frame from the face UV layout (the face island is a front projection):
## lateral = mean dP/du, vertical = mean dP/dv, forward = their cross product
## (signed to agree with the mean normal), up signed toward root +Y.
## right = up × forward (Godot: Y × Z = X — matches head_right / HeadAxes +X).
## Robust to a posed (turned / tilted) head and to whole-head shells.
func head_frame(s: Dictionary) -> Dictionary:
	var verts: PackedVector3Array = s["verts"]
	var normals: PackedVector3Array = s["normals"]
	var uvs: PackedVector2Array = s["uvs"]
	var idx: PackedInt32Array = s["indices"]
	var n_sum := Vector3.ZERO
	var du_sum := Vector3.ZERO
	var dv_sum := Vector3.ZERO
	for t in range(0, idx.size(), 3):
		var a := idx[t]
		var b := idx[t + 1]
		var c := idx[t + 2]
		var e1 := verts[b] - verts[a]
		var e2 := verts[c] - verts[a]
		var area := e1.cross(e2).length() * 0.5
		if area <= 0.0:
			continue
		n_sum += (normals[a] + normals[b] + normals[c]) * area
		var d1 := uvs[b] - uvs[a]
		var d2 := uvs[c] - uvs[a]
		var det := d1.x * d2.y - d2.x * d1.y
		if absf(det) > 1e-12:
			var dp_du := (e1 * d2.y - e2 * d1.y) / det
			var dp_dv := (e2 * d1.x - e1 * d2.x) / det
			du_sum += dp_du.normalized() * area
			dv_sum += dp_dv.normalized() * area
	var up := -dv_sum.normalized()
	# UV v runs down on some imports and up on others, so sign "up" toward root +Y.
	# That needs a Y-up root: Z-up armatures (e.g. Ayaka.glb) flip the frame — bake
	# those from a Y-up export (Ayaka.fbx) or pass frame=root forward=… up=….
	if absf(up.y) < 0.5:
		push_warning("bake_face_map: face 'up' is not near root +Y (%s); the model root is probably not Y-up — the frame may be flipped" % up)
	if up.y < 0.0:
		up = -up
	var lateral := du_sum - up * du_sum.dot(up)
	var forward := lateral.cross(up).normalized()
	if forward.dot(n_sum) < 0.0:
		forward = -forward
	var f := {"forward": forward, "up": up, "right": up.cross(forward).normalized()}
	refit_centre(s, f)
	return f


func lit_angle(p: Vector3, n: Vector3, f: Dictionary) -> float:
	var xe := clampf((p - f["centre"]).dot(f["right"]) / maxf(f["half_width"], 1e-6), -1.0, 1.0)
	var n_e: Vector3 = f["right"] * xe + f["forward"] * sqrt(1.0 - xe * xe)
	var nn := n.normalized().lerp(n_e, blend).normalized()
	var x := nn.dot(f["right"])
	var z := nn.dot(f["forward"])
	if x >= 0.0:
		return 1.0
	return clampf(atan2(z, -x) / (PI * 0.5), 0.0, 1.0)


func raster_surface(s: Dictionary, f: Dictionary, values: PackedFloat32Array, coverage: PackedByteArray) -> void:
	var verts: PackedVector3Array = s["verts"]
	var normals: PackedVector3Array = s["normals"]
	var uvs: PackedVector2Array = s["uvs"]
	var idx: PackedInt32Array = s["indices"]
	for t in range(0, idx.size(), 3):
		var ia := idx[t]
		var ib := idx[t + 1]
		var ic := idx[t + 2]
		var a := uvs[ia] * size
		var b := uvs[ib] * size
		var c := uvs[ic] * size
		var area := (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)
		if absf(area) < 1e-9:
			continue
		var x0 := clampi(int(floor(minf(a.x, minf(b.x, c.x)))), 0, size - 1)
		var x1 := clampi(int(ceil(maxf(a.x, maxf(b.x, c.x)))), 0, size - 1)
		var y0 := clampi(int(floor(minf(a.y, minf(b.y, c.y)))), 0, size - 1)
		var y1 := clampi(int(ceil(maxf(a.y, maxf(b.y, c.y)))), 0, size - 1)
		for y in range(y0, y1 + 1):
			for x in range(x0, x1 + 1):
				var px := Vector2(x + 0.5, y + 0.5)
				var w0 := ((b.x - px.x) * (c.y - px.y) - (c.x - px.x) * (b.y - px.y)) / area
				var w1 := ((c.x - px.x) * (a.y - px.y) - (a.x - px.x) * (c.y - px.y)) / area
				var w2 := 1.0 - w0 - w1
				if w0 < -1e-4 or w1 < -1e-4 or w2 < -1e-4:
					continue
				var p := verts[ia] * w0 + verts[ib] * w1 + verts[ic] * w2
				var n := normals[ia] * w0 + normals[ib] * w1 + normals[ic] * w2
				var i := y * size + x
				values[i] = lit_angle(p, n, f)
				coverage[i] = 1


## 3×3 box blur restricted to covered texels (does not bleed the background in).
func blur_inside(values: PackedFloat32Array, coverage: PackedByteArray) -> void:
	var src := values.duplicate()
	for y in range(1, size - 1):
		for x in range(1, size - 1):
			var i := y * size + x
			if coverage[i] == 0:
				continue
			var sum := 0.0
			var count := 0
			for dy in range(-1, 2):
				for dx in range(-1, 2):
					var j := i + dy * size + dx
					if coverage[j] != 0:
						sum += src[j]
						count += 1
			values[i] = sum / count


## Grow islands by copying neighbours so bilinear sampling at seams stays valid.
func dilate(values: PackedFloat32Array, coverage: PackedByteArray, passes: int) -> void:
	for p in passes:
		var src := values.duplicate()
		var cov := coverage.duplicate()
		for y in range(1, size - 1):
			for x in range(1, size - 1):
				var i := y * size + x
				if cov[i] != 0:
					continue
				for j in [i - 1, i + 1, i - size, i + size]:
					if cov[j] != 0:
						values[i] = src[j]
						coverage[i] = 1
						break


func mirror_axis(_s: Dictionary, f: Dictionary) -> float:
	return f.get("axis", 0.5)
