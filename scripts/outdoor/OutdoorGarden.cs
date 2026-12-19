using Godot;

/// <summary>Preview the same geometry in the editor, without saving generated meshes in the scene.</summary>
[Tool]
public partial class OutdoorGarden : Node3D
{
	private readonly System.Collections.Generic.List<OmniLight3D> _lights = new();
	private ShaderMaterial _land;

	internal Color PathReflectance { get; private set; }
	internal ShaderMaterial FloorMaterial => _land;
	internal void SetShadows(bool enabled)
	{
		foreach (var light in _lights) light.ShadowEnabled = enabled;
	}

	internal void SetNight(float weight)
	{
		_land.SetShaderParameter("night", weight);
		foreach (var light in _lights)
		{
			light.Visible = weight > 0f;
			light.LightEnergy = weight * 1.2f;
		}
	}

	public override void _Ready()
	{
		var garden = new CliffGarden();
		garden.Build(this);
		PathReflectance = garden.PathReflectance;
		_land = (ShaderMaterial)GetNode<MeshInstance3D>("Flagstones").MaterialOverride;
		foreach (Node child in GetChildren())
			if (child is OmniLight3D light) _lights.Add(light);
	}
}
