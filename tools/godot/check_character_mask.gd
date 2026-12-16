extends SceneTree
## Regression for switching the current camera while the original stays in the tree.

func _initialize() -> void:
	run.call_deferred()


func run() -> void:
	var scene := preload("res://scenes/raiden_studio.tscn").instantiate()
	root.add_child(scene)
	var original: Camera3D = scene.get_node("Camera3D")
	var mask: Camera3D = scene.get_node("CharacterMaskPass/MaskViewport/MaskCamera")
	var other := Camera3D.new()
	scene.add_child(other)
	other.position = Vector3(1, 2, 3)
	other.rotation_degrees = Vector3(0, 30, 0)
	other.h_offset = 0.12
	other.v_offset = -0.05
	other.set_orthogonal(2.4, 0.1, 80.0)
	other.make_current()
	await RenderingServer.frame_post_draw
	if not matches_view(mask, other):
		push_error("Mask failed to follow the new current camera")
		quit(1)
		return

	original.make_current()
	await RenderingServer.frame_post_draw
	if not matches_view(mask, original):
		push_error("Mask failed to restore the original camera")
		quit(1)
		return
	print("PASS: character mask follows camera changes and offsets")
	quit()


func matches_view(mask: Camera3D, source: Camera3D) -> bool:
	return (mask.get_camera_transform().is_equal_approx(source.get_camera_transform())
		and mask.projection == source.projection
		and is_equal_approx(mask.size, source.size)
		and is_equal_approx(mask.fov, source.fov)
		and is_equal_approx(mask.near, source.near)
		and is_equal_approx(mask.far, source.far))
