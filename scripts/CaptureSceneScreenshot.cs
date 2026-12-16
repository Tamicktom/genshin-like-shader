//* Libraries imports
using System;
using Godot;

//* Local imports
//* ...

/// <summary>
/// After the demo scene finishes loading (required node has meshes + settle
/// frames), captures one viewport PNG for lookdev / agent verification.
/// A/B sweeps live in <see cref="LookdevSweep"/> (<c>-- --lookdev</c>); this node
/// stays out of the way while a sweep runs.
/// </summary>
public partial class CaptureSceneScreenshot : Node
{
	[Export]
	public bool Enabled { get; set; } = true;

	/// <summary>
	/// Node that must exist (with at least one mesh) before capturing.
	/// </summary>
	[Export]
	public NodePath RequiredNodePath { get; set; } = new NodePath("Characters");

	/// <summary>
	/// Extra process frames after the required node is ready so deferred
	/// camera framing and the first shaded draw can land.
	/// </summary>
	[Export(PropertyHint.Range, "1,120")]
	public int SettleFrames { get; set; } = 12;

	/// <summary>
	/// Written under <c>res://screenshots/</c>. Folder is created if missing.
	/// </summary>
	[Export]
	public string FileName { get; set; } = "scene_loaded.png";

	private int _settleCount = -1;

	public override void _Ready()
	{
		bool sweeping = Array.IndexOf(OS.GetCmdlineUserArgs(), "--lookdev") >= 0;
		bool exported = OS.HasFeature("template");
		SetProcess(Enabled && !sweeping && !exported);
	}

	public override void _Process(double delta)
	{
		if (_settleCount < 0)
		{
			if (!IsSceneReady())
			{
				return;
			}

			_settleCount = 0;
		}

		if (++_settleCount < SettleFrames)
		{
			return;
		}

		Capture(FileName);
		SetProcess(false);
	}

	private bool IsSceneReady()
	{
		Node required = GetNodeOrNull(RequiredNodePath);
		return required != null && required.IsNodeReady() && HasMesh(required);
	}

	private static bool HasMesh(Node root)
	{
		if (root is MeshInstance3D mesh && mesh.Mesh != null)
		{
			return true;
		}

		foreach (Node child in root.GetChildren())
		{
			if (HasMesh(child))
			{
				return true;
			}
		}

		return false;
	}

	private void Capture(string fileName)
	{
		Image image = GetViewport()?.GetTexture()?.GetImage();
		if (image == null)
		{
			GD.PushError("capture_scene_screenshot: viewport image was null");
			return;
		}

		string safeName = string.IsNullOrWhiteSpace(fileName) ? "scene_loaded.png" : fileName.Trim();
		string path = ProjectSettings.GlobalizePath($"res://screenshots/{safeName}");
		DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
		Error error = image.SavePng(path);
		if (error != Error.Ok)
		{
			GD.PushError($"capture_scene_screenshot: save_png failed ({error}) -> {path}");
			return;
		}

		GD.Print($"capture_scene_screenshot: saved {path}");
	}
}
