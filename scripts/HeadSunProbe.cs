using System.Collections.Generic;
using Godot;

/// <summary>Visibility of the key light across a head-sized disk. The garden and
/// shadow-only geometry don't have colliders. Use Godot's cached mesh BVHs.</summary>
internal sealed class HeadSunProbe
{
	private const int Samples = 21;
	private readonly Dictionary<MeshInstance3D, SampleCache> _casters = new();
	private sealed class SampleCache
	{
		public TriangleMesh Mesh;
		public Transform3D Disk;
		public Vector3 Ray;
		public uint Mask;
	}
	private readonly SceneTree _tree;
	private float _coverage = -1f;

	public HeadSunProbe(SceneTree tree)
	{
		_tree = tree;
		foreach (Node node in tree.Root.FindChildren("*", nameof(MeshInstance3D), true, false))
			Track(node);
		tree.NodeAdded += Track;
		tree.NodeRemoved += Forget;
	}

	public void Detach()
	{
		_tree.NodeAdded -= Track;
		_tree.NodeRemoved -= Forget;
	}

	private void Track(Node node)
	{
		if (node is not MeshInstance3D mesh) return;
		for (Node parent = mesh.GetParent(); parent != null; parent = parent.GetParent())
			if (parent is ApplyCharacterLook) return;
		_casters.TryAdd(mesh, new SampleCache());
	}

	private void Forget(Node node)
	{
		if (node is MeshInstance3D mesh) _casters.Remove(mesh);
	}

	public float Update(DirectionalLight3D sun, Vector3 center, float radius, double delta)
	{
		if (!GodotObject.IsInstanceValid(sun) || !sun.ShadowEnabled || !sun.IsVisibleInTree())
			return _coverage = 0f;

		Basis axes = sun.GlobalBasis.Orthonormalized();
		Vector3 ray = axes.Z * sun.DirectionalShadowMaxDistance;
		World3D world = sun.GetWorld3D();
		Transform3D disk = new(axes.Scaled(Vector3.One * radius), center);
		uint blocked = 0;
		foreach (var (caster, cached) in _casters)
		{
			if (caster.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off ||
				(caster.Layers & sun.ShadowCasterMask) == 0 || !caster.IsVisibleInTree() ||
				caster.GetWorld3D() != world || caster.Mesh == null) continue;

			Transform3D transform = caster.GlobalTransform;
			Aabb bounds = (transform * caster.GetAabb()).Grow(radius);
			if (!bounds.IntersectsSegment(center, center + ray) || transform.Basis.Determinant() == 0f) continue;
			TriangleMesh mesh = caster.Mesh.GenerateTriangleMesh();
			if (mesh == null) continue;
			Transform3D local = transform.AffineInverse();
			Transform3D localDisk = local * disk;
			Vector3 localRay = local.Basis * ray;
			// Avoid repeating intersection queries while the studio is stationary.
			if (cached.Mesh != mesh || cached.Disk != localDisk || cached.Ray != localRay)
			{
				cached.Mesh = mesh;
				cached.Disk = localDisk;
				cached.Ray = localRay;
				cached.Mask = Sample(mesh, localDisk, localRay);
			}
			blocked |= cached.Mask;
			if (blocked == (1u << Samples) - 1) break;
		}

		float target = System.Numerics.BitOperations.PopCount(blocked) / (float)Samples;
		// Initial frame and lookdev cuts need an exact result. Filter live motion only.
		if (_coverage < 0f || delta <= 0) return _coverage = target;
		_coverage = Mathf.Lerp(_coverage, target, 1f - Mathf.Exp(-22f * (float)delta));
		if (Mathf.Abs(_coverage - target) < 0.001f) _coverage = target;
		return _coverage;
	}

	private static uint Sample(TriangleMesh mesh, Transform3D disk, Vector3 ray)
	{
		// A sunflower pattern avoids entire rows switching together on a straight edge.
		uint mask = 0;
		for (int i = 0; i < Samples; i++)
		{
			float angle = i * 2.3999632f;
			Vector3 offset = disk.Basis.X * Mathf.Cos(angle) + disk.Basis.Y * Mathf.Sin(angle);
			Vector3 from = disk.Origin + offset * Mathf.Sqrt(i / (Samples - 1f));
			using var hit = mesh.IntersectSegment(from, from + ray);
			if (hit.Count != 0) mask |= 1u << i;
		}
		return mask;
	}
}
