//* Libraries imports
using System.Collections.Generic;
using Godot;

//* Local imports
//* ...

/// <summary>
/// Bakes smoothed outline normals into CUSTOM0 so the inverted hull stays closed
/// across split (hard-edge) normals. Lighting keeps the original NORMAL.
///
/// CUSTOM0.xyz = smoothed normal in the vertex's tangent frame (T, B, N), so it
/// survives skinning (the shader rebuilds it from the skinned TANGENT/BINORMAL/
/// NORMAL). CUSTOM0.w = outline width mask (1 = full width).
///
/// Smoothing averages the normals of every vertex that shares a position
/// (welded on a grid relative to the mesh size). Results are cached per source
/// mesh, so instanced characters bake once.
/// </summary>
public static class OutlineNormalBaker
{
	private static readonly Dictionary<ArrayMesh, ArrayMesh> Cache = new();

	/// <summary>
	/// Returns a baked copy, or the source unchanged when it is not an ArrayMesh.
	/// </summary>
	public static Mesh Bake(Mesh source)
	{
		if (source is not ArrayMesh mesh)
		{
			return source;
		}

		if (Cache.TryGetValue(mesh, out ArrayMesh cached))
		{
			return cached;
		}

		var result = new ArrayMesh
		{
			BlendShapeMode = mesh.BlendShapeMode,
			ResourceName = mesh.ResourceName,
		};
		for (int b = 0; b < mesh.GetBlendShapeCount(); b++)
		{
			result.AddBlendShape(mesh.GetBlendShapeName(b));
		}

		var customFormat = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);

		for (int s = 0; s < mesh.GetSurfaceCount(); s++)
		{
			Godot.Collections.Array arrays = mesh.SurfaceGetArrays(s);
			Godot.Collections.Array<Godot.Collections.Array> blendShapes = mesh.SurfaceGetBlendShapeArrays(s);
			Mesh.ArrayFormat flags = 0;
			if ((mesh.SurfaceGetFormat(s) & Mesh.ArrayFormat.FlagUse8BoneWeights) != 0)
			{
				flags |= Mesh.ArrayFormat.FlagUse8BoneWeights;
			}

			float[] custom = BuildCustom(arrays);
			if (custom != null)
			{
				arrays[(int)Mesh.ArrayType.Custom0] = custom;
				flags |= customFormat;
			}

			result.AddSurfaceFromArrays(mesh.SurfaceGetPrimitiveType(s), arrays, blendShapes, null, flags);
			result.SurfaceSetMaterial(s, mesh.SurfaceGetMaterial(s));
			string surfaceName = mesh.SurfaceGetName(s);
			if (!string.IsNullOrEmpty(surfaceName))
			{
				result.SurfaceSetName(s, surfaceName);
			}
		}

		Cache[mesh] = result;
		return result;
	}

	private static float[] BuildCustom(Godot.Collections.Array arrays)
	{
		if (arrays[(int)Mesh.ArrayType.Vertex].VariantType != Variant.Type.PackedVector3Array
			|| arrays[(int)Mesh.ArrayType.Normal].VariantType != Variant.Type.PackedVector3Array
			|| arrays[(int)Mesh.ArrayType.Tangent].VariantType != Variant.Type.PackedFloat32Array)
		{
			return null;
		}

		Vector3[] verts = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		Vector3[] normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
		float[] tangents = arrays[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
		if (verts.Length == 0 || normals.Length != verts.Length || tangents.Length != verts.Length * 4)
		{
			return null;
		}

		// Weld tolerance relative to mesh size (meshes range from cm to 20+ units).
		Aabb bounds = new Aabb(verts[0], Vector3.Zero);
		foreach (Vector3 v in verts)
		{
			bounds = bounds.Expand(v);
		}

		float cell = Mathf.Max(bounds.Size.Length() * 1e-5f, 1e-7f);
		var groups = new Dictionary<Vector3I, List<int>>(verts.Length);
		var keys = new Vector3I[verts.Length];
		for (int i = 0; i < verts.Length; i++)
		{
			Vector3I key = new(
				Mathf.RoundToInt(verts[i].X / cell),
				Mathf.RoundToInt(verts[i].Y / cell),
				Mathf.RoundToInt(verts[i].Z / cell));
			keys[i] = key;
			if (!groups.TryGetValue(key, out List<int> list))
			{
				list = new List<int>(4);
				groups[key] = list;
			}

			list.Add(i);
		}

		var custom = new float[verts.Length * 4];
		for (int i = 0; i < verts.Length; i++)
		{
			Vector3 n = normals[i].Normalized();
			// Only average same-side normals: double-sided cards duplicate each
			// vertex with the opposite normal, and summing both collapses the
			// result into the card plane (the hull then vanishes or smears).
			Vector3 smooth = Vector3.Zero;
			foreach (int j in groups[keys[i]])
			{
				if (normals[j].Dot(n) > 0.0f)
				{
					smooth += normals[j].Normalized();
				}
			}

			smooth = smooth.LengthSquared() > 1e-12f ? smooth.Normalized() : n;

			Vector3 t = new Vector3(tangents[i * 4], tangents[i * 4 + 1], tangents[i * 4 + 2]);
			// Gram-Schmidt so the frame is orthonormal; binormal sign from tangent.w (Godot convention).
			t -= n * n.Dot(t);
			if (t.LengthSquared() < 1e-10f)
			{
				// Degenerate tangent: any perpendicular works as long as the shader sees the same frame.
				t = Mathf.Abs(n.X) < 0.9f ? n.Cross(Vector3.Right) : n.Cross(Vector3.Up);
			}

			t = t.Normalized();
			Vector3 b = n.Cross(t) * tangents[i * 4 + 3];

			custom[i * 4] = smooth.Dot(t);
			custom[i * 4 + 1] = smooth.Dot(b);
			custom[i * 4 + 2] = smooth.Dot(n);
			custom[i * 4 + 3] = 1.0f;
		}

		return custom;
	}
}
