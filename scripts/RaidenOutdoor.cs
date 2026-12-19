using Godot;

/// <summary>Coastal reference lighting with the same controls as the studio.</summary>
public partial class RaidenOutdoor : RaidenStudio
{
	internal override LookdevSweep.Framing[] Views { get; } = new LookdevSweep.Framing[]
	{
		new("raiden_outdoor", "RaidenShogun", true, 0.50f, 1.28f, 1f, 20f, -5f),
		new("raiden_outdoor_bust", "RaidenShogun", true, 0.785f, 0.59f, 1f, 20f, -3f),
		new("raiden_outdoor_wide", "RaidenShogun", true, 0.53f, 2.14f, 1f, 12f, -6f),
		new("raiden_outdoor_back", "RaidenShogun", true, 0.715f, 0.86f, 1f, 30f, -3f, 126f, -18f),
	};

	// Keep the orbit above the path, including the wide framing.
	protected override float MaxPitch => 8f;

	private Godot.Environment _environment;
	private ProceduralSkyMaterial _sky;
	private ShaderMaterial _horizon;
	private Color _zenith, _horizonColor, _mist;
	private OutdoorGarden _garden;
	private ShaderMaterial _lawn;

	protected override void CaptureDay()
	{
		_environment = GetNode<WorldEnvironment>("WorldEnvironment").Environment;
		_sky = (ProceduralSkyMaterial)_environment.Sky.SkyMaterial;
		_horizon = (ShaderMaterial)GetNode<MeshInstance3D>("Horizon").MaterialOverride;
		_zenith = _sky.SkyTopColor;
		_horizonColor = _sky.SkyHorizonColor;
		_mist = _environment.FogLightColor;
		_garden = GetNode<OutdoorGarden>("Garden");
		_lawn = (ShaderMaterial)((PlaneMesh)GetNode<MeshInstance3D>("Ground").Mesh).Material;
		FloorMaterials.Add(_lawn);
		FloorMaterials.Add(_garden.FloorMaterial);
	}

	public override void SetLocalShadows(bool enabled)
	{
		base.SetLocalShadows(enabled);
		_garden.SetShadows(enabled);
	}

	// The path occupies most of the lower hemisphere. Keep a small contribution
	// from the adjacent lawn, including lookdev albedo overrides.
	protected override Color FloorReflectance => _garden.PathReflectance.Lerp(
		_lawn.GetShaderParameter(ShaderParams.AlbedoColor).AsColor().SrgbToLinear(), 0.28f);

	protected override void ApplyPalette()
	{
		base.ApplyPalette();
		_sky.SkyTopColor = Blend(_zenith, new Color("594aab"), new Color("111636"));
		_sky.SkyHorizonColor = Blend(_horizonColor, new Color("ffc597"), new Color("4b5b86"));
		_environment.FogLightColor = Blend(_mist, new Color("ffc597"), new Color("4b5b86"));
		_horizon.SetShaderParameter("sunset", SunsetWeight);
		_horizon.SetShaderParameter("night", Night);
		_lawn.SetShaderParameter("night", Night);
		_garden.Visible = !Inside;
		_garden.SetNight(Night);
	}
}
