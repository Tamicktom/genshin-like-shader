extends SceneTree
## Exercise ApplyCharacterLook and compare its side plane to the face UV midline.
## Run headless with timeout -s INT. Skinned surfaces are evaluated in current pose.
const PosedMesh = preload("res://tools/godot/posed_mesh.gd")

var characters: Node3D
var frames := 0


func _initialize() -> void:
	var main = load("res://scenes/main.tscn").instantiate()
	root.add_child(main)
	characters = main.get_node("Characters")
	for character in characters.get_children():
		character.get_node("SpinY").process_mode = Node.PROCESS_MODE_DISABLED


func _process(_delta: float) -> bool:
	frames += 1
	if frames < 3:
		return false
	var passed := true
	for character in characters.get_children():
		passed = check(character) and passed
	quit(0 if passed else 2)
	return true


func check(character: Node3D) -> bool:
	var face: MeshInstance3D
	var face_surface := -1
	var count := 0
	var neck_material: ShaderMaterial
	for node in character.find_children("*", "MeshInstance3D", true, false):
		var mesh := node as MeshInstance3D
		if mesh.mesh == null:
			continue
		for s in mesh.mesh.get_surface_count():
			var material = mesh.get_active_material(s)
			if not material is ShaderMaterial:
				continue
			if material.get_shader_parameter("use_face_neck_blend"):
				neck_material = material
			if material.get_shader_parameter("use_face_shadow") and mesh.mesh.surface_get_array_len(s) > count:
				face = mesh
				face_surface = s
				count = mesh.mesh.surface_get_array_len(s)
	if face == null or neck_material == null:
		print("FAIL: missing face or neck material")
		return false
	var center: Vector3 = neck_material.get_shader_parameter("face_neck_center")
	var right: Vector3 = neck_material.get_shader_parameter("head_right")
	var material := face.get_active_material(face_surface) as ShaderMaterial
	var axis: float = material.get_shader_parameter("face_mirror_axis")
	var arrays := face.mesh.surface_get_arrays(face_surface)
	var positions := PosedMesh.world_vertices(face, face_surface)
	var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
	var maximum := 0.0
	var samples := 0
	for i in positions.size():
		if absf(uv[i].x - axis) < 0.001:
			maximum = maxf(maximum, absf((positions[i] - center).dot(right)))
			samples += 1
	print(str(character.name) + " face UV midline samples: %d; maximum side-plane offset: %.6f m" % [samples, maximum])
	var passed := samples >= 3 and maximum < 0.0005
	print("PASS: neck side plane follows the facial midline" if passed else "FAIL: neck side plane is displaced from the facial midline")
	return check_projection(character, face, face_surface) and passed


## UV overlap audit: every opted-in body surface, including remote limbs and
## triangle interiors, must keep its positive mask within the 6 cm neck band.
## Sampling uses the same bilinear data map and skin-ID filter as the shader.
func check_projection(character: Node3D, face: MeshInstance3D, face_surface: int) -> bool:
	var facial := PosedMesh.world_vertices(face, face_surface)
	var checked := 0
	var active := 0
	var farthest := 0.0
	var samples := [Vector3(1,0,0), Vector3(0,1,0), Vector3(0,0,1), Vector3(0.5,0.5,0), Vector3(0,0.5,0.5), Vector3(0.5,0,0.5), Vector3.ONE/3.0]
	for mesh in character.find_children("*", "MeshInstance3D", true, false):
		if mesh.mesh == null or not mesh.is_visible_in_tree():
			continue
		for s in mesh.mesh.get_surface_count():
			var material = mesh.get_active_material(s)
			if not material is ShaderMaterial or not material.get_shader_parameter("use_face_neck_blend"):
				continue
			var mask: Image = material.get_shader_parameter("face_neck_blend_tex").get_image()
			var ids: Image
			if material.get_shader_parameter("use_material_id_tex"):
				ids = material.get_shader_parameter("material_id_tex").get_image()
			var arrays = mesh.mesh.surface_get_arrays(s)
			var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
			var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
			var vertices := PosedMesh.world_vertices(mesh, s)
			for t in range(0, indices.size(), 3):
				for bary in samples:
					var tex: Vector2 = uv[indices[t]] * bary.x + uv[indices[t+1]] * bary.y + uv[indices[t+2]] * bary.z
					checked += 1
					if ids != null and floorf(sample(ids,tex).r * 255.0 / 32.0 + 0.5) != 0.0:
						continue
					if sample(mask,tex).r <= 0.01:
						continue
					active += 1
					var p: Vector3 = vertices[indices[t]] * bary.x + vertices[indices[t+1]] * bary.y + vertices[indices[t+2]] * bary.z
					var nearest := INF
					for q in facial:
						nearest = minf(nearest,p.distance_squared_to(q))
					farthest = maxf(farthest,sqrt(nearest))
	var passed := active > 0 and farthest < 0.065
	print("%s projection: %d/%d active samples, farthest from face %.5f m: %s" % [character.name,active,checked,farthest,"PASS" if passed else "FAIL"])
	return passed


func sample(image: Image, uv: Vector2) -> Color:
	var p := uv * Vector2(image.get_size()) - Vector2(0.5,0.5)
	var x := int(floorf(p.x))
	var y := int(floorf(p.y))
	var x0 := clampi(x,0,image.get_width()-1)
	var y0 := clampi(y,0,image.get_height()-1)
	var x1 := clampi(x+1,0,image.get_width()-1)
	var y1 := clampi(y+1,0,image.get_height()-1)
	return image.get_pixel(x0,y0).lerp(image.get_pixel(x1,y0),p.x-x).lerp(image.get_pixel(x0,y1).lerp(image.get_pixel(x1,y1),p.x-x),p.y-y)
