using Godot;
using static GardenMesh.Paint;

/// <summary>Open-front room and movable paper lantern in the default camera frame.</summary>
internal sealed class LightingPreview
{
	private static readonly Color LightBoard = new("bc8060"), DarkBoard = new("b17759");
	internal static readonly Color ScreenPaper = new("e6c298");
	internal static readonly Color FloorReflectance = LightBoard.SrgbToLinear().Lerp(DarkBoard.SrgbToLinear(), 0.5f);

	private readonly Node3D _room = new() { Name = "TeaRoom", Visible = false };
	private readonly Node3D _stand = new() { Name = "Andon", Visible = false };
	private readonly MeshInstance3D _lantern;
	internal ShaderMaterial FloorMaterial => _material;
	// Two receivers, one shadow map. Keep local self-shadow off the character
	// so the fringe cannot stipple the painted face and neck.
	internal const uint HousingLayer = 1u << 2;
	internal const uint CharacterLightLayer = 1u << 3;
	private readonly OmniLight3D _fill;
	internal OmniLight3D Lamp { get; } = new()
	{
		Position = new Vector3(0, 1.42f, 0), LightColor = new Color("ffbb78"),
		LightCullMask = 1 | HousingLayer, OmniRange = 3.3f, OmniAttenuation = 1.5f,
		ShadowBias = 0.025f, ShadowNormalBias = 0.65f, ShadowBlur = 1.15f,
	};
	private readonly ShaderMaterial _material = new() { Shader = GD.Load<Shader>("res://shaders/outdoor_land.gdshader") };

	public LightingPreview(Node3D parent, Node3D character)
	{
		var stage = new Node3D { Name = "LightingPreview", RotationDegrees = new Vector3(0, 20, 0) };
		parent.AddChild(stage);
		stage.AddChild(_room);
		stage.AddChild(_stand);
		_stand.AddChild(Lamp);
		_fill = (OmniLight3D)Lamp.Duplicate();
		_fill.Name = "CharacterFill";
		_fill.LightCullMask = CharacterLightLayer;
		_stand.AddChild(_fill);
		// Preserve layer 2 for the outline mask. The sun sees both groups.
		foreach (MeshInstance3D part in character.FindChildren("*", "MeshInstance3D", true, false))
			part.Layers = (part.Layers & ~1u) | CharacterLightLayer;

		var mesh = new GardenMesh();
		Color wood = new("673c36"), ink = new("372339"), trim = new("cd9251");
		// A single opaque roof casts both the real shadow and the head probe rays.
		mesh.Block(new(0, 3.24f, 0), new(9, 0.16f, 7), ink);
		mesh.Block(new(0, 1.6f, -3.04f), new(9, 3.2f, 0.08f), wood);
		for (int i = -8; i <= 8; i++)
			mesh.Block(new(0, -0.038f, i * 0.45f), new(9, 0.08f, 0.448f),
				i % 2 == 0 ? LightBoard : DarkBoard);
		for (int i = -2; i <= 2; i++)
		{
			float x = 1.76f * i;
			Color paper = i == 0 ? new("59476b") : ScreenPaper;
			mesh.Block(new(x, 1.62f, -2.97f), new(1.72f, 2.56f, 0.05f), paper, 1, Paper);
			mesh.Block(new(x - 0.88f, 1.6f, -2.91f), new(0.11f, 3.2f, 0.15f), ink);
			if (i == 0) continue;
			for (int k = -3; k <= 3; k++)
				mesh.Block(new(x + k * 0.22f, 1.62f, -2.93f), new(0.022f, 2.56f, 0.04f), wood);
			for (int j = -4; j <= 4; j++)
				mesh.Block(new(x, 1.62f + j * 0.29f, -2.92f), new(1.72f, 0.026f, 0.04f), wood);
		}
		// Gilded moon and narrow cloud bands on the centre screen.
		mesh.Tube(new(-0.49f, 2.39f, -2.93f), new(-0.49f, 2.39f, -2.92f),
			0.20f, 0.20f, new Color("ffcf8b"), 48, Paper);
		mesh.Block(new(-0.50f, 2.29f, -2.91f), new(0.64f, 0.035f, 0.01f), wood);
		mesh.Block(new(-0.28f, 2.23f, -2.91f), new(0.70f, 0.018f, 0.01f), trim);
		foreach (float y in new[] { 0.34f, 2.90f })
		{
			mesh.Block(new(0, y, -2.86f), new(9, 0.12f, 0.14f), ink);
			mesh.Block(new(0, y, -2.78f), new(9, 0.012f, 0.024f), trim);
		}
		foreach (int side in new[] { -1, 1 })
			mesh.Block(new(4.45f * side, 1.6f, 0), new(0.1f, 3.2f, 6), wood);
		mesh.Flush(_room, "Shoji", _material);

		mesh.Block(new(0, 0.055f, 0), new(0.38f, 0.11f, 0.38f), ink, 0.72f);
		mesh.Block(new(0, 0.64f, 0), new(0.069f, 1.16f, 0.069f), wood);
		mesh.Block(Lamp.Position, new(0.235f, 0.44f, 0.235f), new("ffbf6b"), 1, Light);
		foreach (float y in new[] { 1.19f, 1.65f })
		{
			mesh.Block(new(0, y, 0), new(0.32f, 0.045f, 0.32f), ink);
			mesh.Block(new(0, y + 0.023f, 0), new(0.28f, 0.009f, 0.28f), trim);
		}
		foreach (float x in new[] { -0.12f, 0.12f })
			foreach (float z in new[] { -0.12f, 0.12f })
				mesh.Block(new(x, 1.42f, z), new(0.021f, 0.45f, 0.021f), ink);
		mesh.Flush(_stand, "Lantern", _material, false);
		_lantern = _stand.GetNode<MeshInstance3D>("Lantern");
	}

	public void Update(bool inside, float night, float strength, float distance)
	{
		_room.Visible = inside;
		_material.SetShaderParameter("night", night);
		_stand.Position = new Vector3(-distance, 0, 0.61f);
		_stand.Visible = strength > 0;
		_lantern.Transparency = 1f - Mathf.SmoothStep(0f, 0.22f, strength);
		Lamp.LightEnergy = _fill.LightEnergy = strength;
	}
}
