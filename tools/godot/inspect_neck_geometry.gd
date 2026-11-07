extends SceneTree
const PosedMesh = preload("res://tools/godot/posed_mesh.gd")
func _initialize():
	call_deferred("inspect")
func inspect():
	for path in ["res://assets/ganyu/source/ganyu.fbx", "res://assets/ayaka/source/Ayaka.glb"]:
		var model = load(path).instantiate()
		root.add_child(model)
		await process_frame
		await process_frame
		print("MODEL ", path)
		for node in model.find_children("*", "Skeleton3D", true, false):
			for b in node.get_bone_count():
				if str(node.get_bone_name(b)) in ["頭", "Head", "首", "Neck"]:
					print("BONE ", node.get_path(), " ", node.get_bone_name(b), " world ", node.global_transform * node.get_bone_global_pose(b))
		for mesh in model.find_children("*", "MeshInstance3D", true, false):
			if mesh.mesh == null:
				continue
			for s in mesh.mesh.get_surface_count():
				var mat = mesh.mesh.surface_get_material(s)
				if mat is BaseMaterial3D and mat.albedo_texture:
					var v = PosedMesh.world_vertices(mesh, s)
					var bounds = AABB(v[0],Vector3.ZERO)
					var raw_vertices = mesh.mesh.surface_get_arrays(s)[Mesh.ARRAY_VERTEX]
					var raw = AABB(mesh.global_transform * raw_vertices[0], Vector3.ZERO)
					for i in v.size():
						bounds = bounds.expand(v[i])
						raw = raw.expand(mesh.global_transform * raw_vertices[i])
					print("SURFACE ",mesh.name,"/",s," tex=",mat.albedo_texture.resource_path," vertices=",v.size()," raw=",raw," posed=",bounds)
		model.free()
	quit()
