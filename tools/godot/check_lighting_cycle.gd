extends SceneTree
## Run with --fixed-fps 60. One simulated hour passes every five frames.

func _initialize() -> void:
	_run.call_deferred()


func _press(key: Key) -> void:
	var event := InputEventKey.new()
	event.keycode = key
	event.pressed = true
	root.push_input(event)
	await process_frame
	event.pressed = false
	root.push_input(event)
	await process_frame


func _run() -> void:
	for scene in ["raiden_studio", "raiden_outdoor"]:
		var demo = load("res://scenes/%s.tscn" % scene).instantiate()
		root.add_child(demo)
		current_scene = demo
		for i in 6:
			await process_frame
		var sun: DirectionalLight3D = demo.get_node("Sun")
		var lamp: Node3D = demo.get_node("LightingPreview/Andon")
		var room: Node3D = demo.get_node("LightingPreview/TeaRoom")
		var day := sun.light_energy
		assert(not room.visible and not lamp.visible)
		await _press(KEY_E)
		assert(is_equal_approx(sun.light_energy, 0.51))
		await _press(KEY_K)
		assert(lamp.visible and is_equal_approx(sun.light_energy, 0.21))
		await _press(KEY_U)
		assert(not lamp.visible)
		await _press(KEY_I)
		assert(room.visible and (scene != "raiden_outdoor" or not demo.get_node("Garden").visible))
		await _press(KEY_P)
		assert(demo.LightingVersion == 11)
		await _press(KEY_P)
		assert(demo.LightingVersion == 12)
		await _press(KEY_R)
		assert(not room.visible and not lamp.visible and is_equal_approx(day, sun.light_energy))

		Engine.time_scale = 24.0
		await _press(KEY_Y)
		var start: float = demo.Hour
		var basis := sun.basis
		for half_cycle in 2:
			for i in 60:
				await process_frame
			assert(lamp.visible == (half_cycle == 0))
		assert(absf(demo.Hour - start) < 0.001)
		assert(sun.basis.z.distance_to(basis.z) < 0.001)
		await _press(KEY_Y)
		Engine.time_scale = 1.0
		var paused: float = demo.Hour
		await process_frame
		assert(demo.Hour == paused)
		await _press(KEY_R)
		assert(demo.Hour == 12 and not demo.Cycling)
		print(scene, " lighting controls and full cycle passed")
		demo.queue_free()
		await process_frame
	quit()
