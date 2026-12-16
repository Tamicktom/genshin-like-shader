extends SceneTree
## Use --fixed-fps 60. Move an actual shadow-only mesh through the sun rays.
## The studio has no physics shapes, and no lookdev cuts should snap the filter.

var face: ShaderMaterial
var neck: ShaderMaterial


func _initialize() -> void:
	run.call_deferred()


func run() -> void:
	var scene := preload("res://scenes/raiden_studio.tscn").instantiate()
	root.add_child(scene)
	for node in scene.get_node("Characters/RaidenShogun").find_children("*", "MeshInstance3D", true, false):
		for i in node.mesh.get_surface_count():
			var mat = node.get_active_material(i)
			if mat is ShaderMaterial:
				if mat.get_shader_parameter("use_face_shadow"):
					face = mat
				if mat.get_shader_parameter("use_face_neck_blend"):
					neck = mat
	await process_frame
	await process_frame
	if not face or not neck or coverage() != 0.0:
		fail("expected an unobstructed face and neck")
		return

	var roof := MeshInstance3D.new()
	roof.mesh = BoxMesh.new()
	roof.mesh.size = Vector3(14.0, 0.1, 14.0)
	roof.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
	roof.position = Vector3(-8.5, 2.45, 0.0)
	scene.add_child(roof)
	var previous := coverage()
	for direction in [1, -1]:
		var intermediate := 0
		for frame in 70:
			if frame < 40:
				roof.position.x += direction * 0.025
			await process_frame
			var value := coverage()
			var change: float = (value - previous) * direction
			if change < -0.0001 or change > 0.15 or value != neck.get_shader_parameter("head_shadow_coverage"):
				fail("unexpected transition %f -> %f, or neck mismatch" % [previous, value])
				return
			if value > 0.05 and value < 0.95:
				intermediate += 1
			previous = value
		if intermediate < 8 or previous != (1.0 if direction == 1 else 0.0):
			fail("missing intermediate values or endpoint")
			return
		print("Shadow transition: %d intermediate frames, endpoint %.1f" % [intermediate, previous])

	roof.position.x = 0.0
	await process_frame
	await process_frame
	if coverage() <= 0.0 or coverage() >= 1.0:
		fail("a sudden obstruction must be filtered")
		return
	roof.queue_free()
	for i in 30:
		await process_frame
	if coverage() != 0.0:
		fail("stale caster after removal")
		return
	print("PASS: moving cover, face/neck synchronization and caster removal")
	quit()


func coverage() -> float:
	return face.get_shader_parameter("head_shadow_coverage")


func fail(reason: String) -> void:
	push_error(reason)
	quit(1)
