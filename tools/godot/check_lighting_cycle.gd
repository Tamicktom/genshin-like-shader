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
		var yaw: HSlider = root.get_node("SceneSidebar").find_child("FaceSunYaw", true, false)
		assert(yaw != null)
		var initial_angles := sun.rotation_degrees
		yaw.value = 67
		await process_frame
		assert(is_equal_approx(sun.rotation_degrees.y, 98.34))
		assert(is_equal_approx(sun.rotation_degrees.x, initial_angles.x))
		sun.rotation_degrees = initial_angles
		assert(not room.visible and not lamp.visible)
		assert(demo.GradeEnabled and demo.GradeStrength == 1.0)
		await _press(KEY_G)
		assert(not demo.GradeEnabled)
		await _press(KEY_E)
		assert(is_equal_approx(sun.light_energy, 0.51))
		await _press(KEY_K)
		assert(lamp.visible and is_equal_approx(sun.light_energy, 0.21))
		await _press(KEY_X)
		assert(is_equal_approx(demo.get_node("Camera3D").FocusRadius, 0.36))
		var floor_material: ShaderMaterial = room.get_node("Shoji").material_override
		var character: Node3D = demo.get_node("Characters/RaidenShogun")
		var receiver: ShaderMaterial
		var iris: ShaderMaterial
		for part in character.find_children("*", "MeshInstance3D", true, false):
			var material = part.get_active_material(0)
			if not material is ShaderMaterial:
				continue
			if material.get_shader_parameter("eye_parallax"):
				assert(material.get_shader_parameter("detail_mode") == 2)
				iris = material
			if not receiver and material.get_shader_parameter("use_scene_lighting"):
				receiver = material
		assert(receiver != null)
		assert(iris != null and demo.EyeParallax)
		await _press(KEY_SLASH)
		assert(is_equal_approx(demo.get_node("Camera3D").FocusRadius, 0.066))
		await _press(KEY_PERIOD)
		assert(not demo.EyeParallax and not iris.get_shader_parameter("eye_parallax"))
		await _press(KEY_X)
		assert(receiver.get_shader_parameter("bounce_strength") == 1.0)
		assert(receiver.get_shader_parameter("bounce_screen").w == 0.0)
		assert(demo.FaceBands and receiver.get_shader_parameter("face_bands"))
		assert(demo.SmoothCheeks and not receiver.get_shader_parameter("legacy_face_relief"))
		assert(demo.AngularFaceShadow and receiver.get_shader_parameter("angular_face_shadow"))
		await _press(KEY_COMMA)
		assert(not demo.AngularFaceShadow and not receiver.get_shader_parameter("angular_face_shadow"))
		await _press(KEY_W)
		assert(not demo.SmoothCheeks and receiver.get_shader_parameter("legacy_face_relief"))
		await _press(KEY_COMMA)
		assert(not demo.AngularFaceShadow)
		await _press(KEY_Z)
		assert(not demo.FaceBands and not receiver.get_shader_parameter("face_bands"))
		await _press(KEY_W)
		assert(not demo.SmoothCheeks)
		character.rotate_y(0.8)
		await RenderingServer.frame_post_draw
		var inverse: Transform3D = floor_material.get_shader_parameter("contact_from_world")
		assert((inverse * character.global_transform).is_equal_approx(Transform3D.IDENTITY))
		assert(floor_material.get_shader_parameter("ground_contact"))
		character.hide()
		await RenderingServer.frame_post_draw
		assert(not floor_material.get_shader_parameter("ground_contact"))
		character.show()
		await _press(KEY_A)
		assert(not demo.GroundContact and not floor_material.get_shader_parameter("ground_contact"))
		assert(demo.LocalShadows)
		await _press(KEY_S)
		assert(not demo.LocalShadows)
		if scene == "raiden_outdoor":
			for child in demo.get_node("Garden").get_children():
				if child is OmniLight3D:
					assert(not child.shadow_enabled)
		await _press(KEY_U)
		assert(not lamp.visible)
		await _press(KEY_I)
		assert(room.visible and (scene != "raiden_outdoor" or not demo.get_node("Garden").visible))
		await RenderingServer.frame_post_draw
		var blend: float = receiver.get_shader_parameter("bounce_screen").w
		assert(blend > 0.0 and blend < 1.0)
		for i in 50:
			await process_frame
		assert(receiver.get_shader_parameter("bounce_screen").w == 1.0)
		demo.SetBounceStrength(0.4)
		await _press(KEY_Q)
		assert(not demo.BounceEnabled and receiver.get_shader_parameter("bounce_strength") == 0.0)
		await _press(KEY_Q)
		assert(is_equal_approx(receiver.get_shader_parameter("bounce_strength"), 0.4))
		await _press(KEY_P)
		assert(demo.LightingVersion == 11)
		await _press(KEY_P)
		assert(demo.LightingVersion == 12)
		assert(not demo.GradeEnabled)
		demo.SetGradeStrength(0.4)
		assert(is_equal_approx(demo.GradeStrength, 0.4))
		await _press(KEY_R)
		assert(demo.GradeEnabled and demo.GradeStrength == 1.0)
		assert(demo.LocalShadows and demo.GroundContact)
		assert(demo.EyeParallax and iris.get_shader_parameter("eye_parallax"))
		assert(not receiver.get_shader_parameter("eye_parallax"))
		assert(demo.BounceEnabled and receiver.get_shader_parameter("bounce_strength") == 1.0)
		assert(demo.FaceBands and receiver.get_shader_parameter("face_bands"))
		assert(demo.SmoothCheeks and not receiver.get_shader_parameter("legacy_face_relief"))
		assert(demo.AngularFaceShadow and receiver.get_shader_parameter("angular_face_shadow"))
		assert(receiver.get_shader_parameter("bounce_screen").w == 0.0)
		assert(floor_material.get_shader_parameter("ground_contact"))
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
