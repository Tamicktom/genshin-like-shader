extends SceneTree
## Bake the rigid hair in the supplied Raiden GLB. RGB = local occlusion,
## root-to-tip tint weight, broad highlight around the crown.
const MODEL := "res://assets/raiden-shogun/source/raiden_shogun 2.glb"
const OUTPUT := "res://looks/details/raiden_hair_light.png"
const UvOcclusion := preload("res://tools/godot/uv_occlusion.gd")
const REACH := 0.38 # imported units, 3.8 cm at the reference scale
const HEAD_UP := Vector3(-0.01646, 0.98055, 0.19558)

var baker := UvOcclusion.new()
var crown := -INF


func _initialize() -> void:
	bake.call_deferred()


func bake() -> void:
	var model: Node = load(MODEL).instantiate()
	root.add_child(model)
	var hair: MeshInstance3D
	var faces := PackedVector3Array()
	for node: MeshInstance3D in model.find_children("*", "MeshInstance3D", true, false):
		var material := node.mesh.surface_get_material(0).resource_name
		# Hair, scalp and head ornaments only. Do not imprint the dress or
		# shoulders onto the braid when it swings away from the body.
		if material not in ["material_7", "material_1", "Hair_Accs.002"]:
			continue
		if material == "material_7":
			hair = node
		for point in node.mesh.get_faces():
			faces.append(node.global_transform * point)
	if hair == null or hair.skin != null or not baker.setup(faces):
		push_error("Expected the rigid Raiden hair surface and its occluders")
		quit(1)
		return
	for point in hair.mesh.get_faces():
		crown = maxf(crown, (hair.global_transform * point).dot(HEAD_UP))
	var output := baker.rasterize(hair, controls)
	model.free()
	var err := output.save_png(OUTPUT)
	print("Raiden hair: ", OUTPUT, " ", error_string(err))
	quit(0 if err == OK else 1)


func controls(point: Vector3, normal: Vector3) -> Color:
	var blocked := baker.occlusion(point, normal, REACH).x
	# A short gradient on the bangs and a slower one down the braid.
	var depth := crown - point.dot(HEAD_UP)
	var tint := 0.48 * smoothstep(0.0, 1.9, depth) + 0.52 * smoothstep(3.0, 12.0, depth)
	var band := 1.0 - smoothstep(0.06, 0.38, absf(depth - 0.87))
	return Color(blocked, tint, band, 1.0)
