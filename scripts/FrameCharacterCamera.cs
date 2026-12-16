//* Libraries imports
using Godot;
using Godot.Collections;

//* Local imports
//* ...

/// <summary>
/// Places the camera so the target character fills the view, including on resize.
/// Optional focus mode frames a height band (e.g. face close-up) instead of the full AABB.
/// </summary>
public partial class FrameCharacterCamera : Camera3D
{
	[Export]
	public NodePath TargetPath { get; set; }

	[Export]
	public float Padding { get; set; } = 1.35f;

	[Export]
	public float HeightBias { get; set; } = 0.15f;

	[Export]
	public float YawDegrees { get; set; } = 28.0f;

	[Export]
	public float PitchDegrees { get; set; } = -8.0f;

	/// <summary>
	/// When true, frame a focus sphere instead of the full character AABB.
	/// </summary>
	[Export]
	public bool UseFocus { get; set; }

	/// <summary>
	/// Fraction of AABB height used as focus center (0 = feet, 1 = top).
	/// Face is typically around 0.88–0.92 for biped characters.
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float FocusHeightFraction { get; set; } = 0.9f;

	/// <summary>
	/// World-space radius of the focus framing sphere.
	/// </summary>
	[Export(PropertyHint.Range, "0.01,5.0")]
	public float FocusRadius { get; set; } = 0.18f;

	// Offset from the AABB focus point, retained when orbiting or resizing.
	public Vector3 FocusOffset { get; set; }

	public override void _Ready()
	{
		GetViewport().SizeChanged += OnViewportSizeChanged;
		CallDeferred(MethodName.FrameTarget);
	}

	public override void _ExitTree()
	{
		Viewport viewport = GetViewport();
		if (viewport != null)
		{
			viewport.SizeChanged -= OnViewportSizeChanged;
		}
	}

	private void OnViewportSizeChanged()
	{
		FrameTarget();
	}

	public void FrameTarget()
	{
		Node target = GetNodeOrNull(TargetPath);
		if (target == null)
		{
			return;
		}

		Aabb bounds = ComputeAabb(target);
		if (bounds.Size == Vector3.Zero)
		{
			return;
		}

		Vector3 center;
		float radius;
		if (UseFocus)
		{
			float focusY = bounds.Position.Y + bounds.Size.Y * FocusHeightFraction;
			center = new Vector3(bounds.GetCenter().X, focusY, bounds.GetCenter().Z) + FocusOffset;
			radius = Mathf.Max(FocusRadius, 0.01f);
		}
		else
		{
			center = bounds.GetCenter() + new Vector3(0.0f, bounds.Size.Y * HeightBias, 0.0f);
			radius = bounds.Size.Length() * 0.5f * Padding;
		}

		// Account for viewport aspect so the character stays framed when resizing.
		Vector2 viewportSize = GetViewport().GetVisibleRect().Size;
		float aspect = viewportSize.X / Mathf.Max(viewportSize.Y, 1.0f);
		float verticalFov = Mathf.DegToRad(Fov);
		float horizontalFov = 2.0f * Mathf.Atan(Mathf.Tan(verticalFov * 0.5f) * aspect);
		float limitingFov = Mathf.Min(verticalFov, horizontalFov);
		float distance = radius / Mathf.Max(Mathf.Tan(limitingFov * 0.5f), 0.001f);

		float yaw = Mathf.DegToRad(YawDegrees);
		float pitch = Mathf.DegToRad(PitchDegrees);
		Vector3 offset = new Vector3(
			Mathf.Sin(yaw) * Mathf.Cos(pitch),
			-Mathf.Sin(pitch),
			Mathf.Cos(yaw) * Mathf.Cos(pitch)
		) * distance;

		GlobalPosition = center + offset;
		LookAt(center, Vector3.Up);
	}

	public static Aabb ComputeAabb(Node root)
	{
		bool hasBounds = false;
		Aabb bounds = new Aabb();

		foreach (MeshInstance3D meshInstance in CollectMeshes(root))
		{
			// Hidden meshes (e.g. skipped MMD shells) must not inflate the frame.
			if (meshInstance.Mesh == null || !meshInstance.IsVisibleInTree())
			{
				continue;
			}

			Aabb localAabb = meshInstance.Mesh.GetAabb();
			Aabb globalAabb = meshInstance.GlobalTransform * localAabb;
			if (!hasBounds)
			{
				bounds = globalAabb;
				hasBounds = true;
			}
			else
			{
				bounds = bounds.Merge(globalAabb);
			}
		}

		Aabb skeletonBounds = ComputeSkeletonAabb(root);
		// Skinned MMD meshes report bind-space bounds (the skeleton carries the
		// scale), so they can be orders of magnitude too small. Trust the bones then.
		if (skeletonBounds.Size.Y > 0.0f && (!hasBounds || bounds.Size.Y < skeletonBounds.Size.Y * 0.25f))
		{
			// Bones stop at the head joint; pad the top for hair.
			skeletonBounds.Size += new Vector3(0.0f, skeletonBounds.Size.Y * 0.1f, 0.0f);
			return skeletonBounds;
		}

		return hasBounds ? bounds : new Aabb();
	}

	private static Aabb ComputeSkeletonAabb(Node root)
	{
		bool hasBounds = false;
		Aabb bounds = new Aabb();
		foreach (Node node in root.FindChildren("*", nameof(Skeleton3D), true, false))
		{
			var skeleton = (Skeleton3D)node;
			for (int bone = 0; bone < skeleton.GetBoneCount(); bone++)
			{
				Vector3 point = skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(bone).Origin;
				if (!hasBounds)
				{
					bounds = new Aabb(point, Vector3.Zero);
					hasBounds = true;
				}
				else
				{
					bounds = bounds.Expand(point);
				}
			}
		}

		return bounds;
	}

	private static Array<MeshInstance3D> CollectMeshes(Node root)
	{
		var result = new Array<MeshInstance3D>();
		CollectMeshesRecursive(root, result);
		return result;
	}

	private static void CollectMeshesRecursive(Node node, Array<MeshInstance3D> result)
	{
		if (node is MeshInstance3D meshInstance)
		{
			result.Add(meshInstance);
		}

		foreach (Node child in node.GetChildren())
		{
			CollectMeshesRecursive(child, result);
		}
	}
}
