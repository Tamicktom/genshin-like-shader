extends SceneTree
## Bake the clothing only. Leave moving hair and handheld props out of the BVH.
const MODEL := "res://assets/raiden-shogun/source/raiden_shogun 2.glb"
const OUTPUT := "res://looks/details/raiden_ao_%s.png"
const TARGETS := {"Body.002": "body", "Accs.002": "metal", "Dress.002": "dress"}
const SKIN := "material_12" # Hands, neck and legs can occlude cloth, never receive this effect.
const UvOcclusion := preload("res://tools/godot/uv_occlusion.gd")
const REACH := 0.46 # 4.6 cm at the reference scale

var baker := UvOcclusion.new()


func _initialize() -> void:
	bake.call_deferred()


func bake() -> void:
	var model: Node = load(MODEL).instantiate()
	root.add_child(model)
	var surfaces := {}
	var faces := PackedVector3Array()
	for node: MeshInstance3D in model.find_children("*", "MeshInstance3D", true, false):
		var material := node.mesh.surface_get_material(0).resource_name
		if material not in TARGETS and material != SKIN:
			continue
		if node.skin != null or surfaces.has(material) or node.mesh.get_surface_count() != 1:
			push_error("Expected one rigid surface for " + material)
			quit(1)
			return
		surfaces[material] = node
		for point in node.mesh.get_faces():
			faces.append(node.global_transform * point)
	if surfaces.size() != TARGETS.size() + 1 or not baker.setup(faces):
		push_error("Missing Raiden outfit meshes")
		quit(1)
		return
	for material: String in TARGETS:
		var double_sided := material == "Dress.002"
		var output := baker.rasterize(surfaces[material], controls.bind(double_sided))
		output.convert(Image.FORMAT_RGB8 if double_sided else Image.FORMAT_L8)
		var path := OUTPUT % TARGETS[material]
		var err := output.save_png(path)
		print(path, " ", error_string(err))
		if err != OK:
			quit(1)
			return
	model.free()
	quit()


func controls(point: Vector3, normal: Vector3, double_sided: bool) -> Color:
	# The hair flower shares the Dress atlas with the lower panels.
	if point.y > 18.5:
		return Color.BLACK
	var weights := Vector2(0.68, 0.32)
	var front := baker.occlusion(point, normal, REACH).dot(weights)
	if not double_sided:
		return Color(front, front, front, 1.0)
	# The skirt has overlapping lining UVs. Concentrate the contact just
	# under the belt and keep the long, flat front panels light.
	var waist := smoothstep(12.55, 13.95, point.y)
	var back := baker.occlusion(point, -normal, REACH).dot(weights)
	return Color(front * waist, back * waist, 0.0, 1.0)
