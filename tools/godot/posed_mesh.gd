extends RefCounted
## CPU skinning into world space; usable with the headless dummy renderer.
## Matches skeleton-global * current bone pose * skin inverse bind, not the
## MeshInstance's bind-space AABB. Blend shapes are deliberately out of scope.
static func world_vertices(mesh: MeshInstance3D, surface: int) -> PackedVector3Array:
	var arrays := mesh.mesh.surface_get_arrays(surface)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX].duplicate()
	var skeleton := mesh.get_node_or_null(mesh.skeleton) as Skeleton3D
	var skin := mesh.skin
	if skeleton == null or skin == null or arrays[Mesh.ARRAY_BONES] == null:
		for i in vertices.size():
			vertices[i] = mesh.global_transform * vertices[i]
		return vertices
	var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
	var transforms: Array[Transform3D] = []
	for bind in skin.get_bind_count():
		var bone := skeleton.find_bone(skin.get_bind_name(bind)) if skin.get_bind_name(bind) != &"" else skin.get_bind_bone(bind)
		transforms.append(skeleton.global_transform * skeleton.get_bone_global_pose(bone) * skin.get_bind_pose(bind))
	var influences := bones.size() / vertices.size()
	for i in vertices.size():
		var p := Vector3.ZERO
		for k in influences:
			var j: int = i * influences + k
			if weights[j] > 0.0:
				p += (transforms[bones[j]] * vertices[i]) * weights[j]
		vertices[i] = p
	return vertices
