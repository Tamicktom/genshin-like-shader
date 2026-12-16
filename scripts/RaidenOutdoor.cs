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
	private Color _zenith, _horizonColor, _mist, _light;
	private float _energy;

	protected override void CaptureDay()
	{
		_environment = GetNode<WorldEnvironment>("WorldEnvironment").Environment;
		_sky = (ProceduralSkyMaterial)_environment.Sky.SkyMaterial;
		_horizon = (ShaderMaterial)GetNode<MeshInstance3D>("Horizon").MaterialOverride;
		_zenith = _sky.SkyTopColor;
		_horizonColor = _sky.SkyHorizonColor;
		_mist = _environment.FogLightColor;
		_light = Sun.LightColor;
		_energy = Sun.LightEnergy;
	}

	protected override void ApplyPalette(bool sunset)
	{
		Sun.LightColor = sunset ? Sunset.Sun : _light;
		Sun.LightEnergy = sunset ? Sunset.Energy : _energy;
		_sky.SkyTopColor = sunset ? new Color("594aab") : _zenith;
		_sky.SkyHorizonColor = sunset ? new Color("ffc597") : _horizonColor;
		_environment.FogLightColor = sunset ? _sky.SkyHorizonColor : _mist;
		_horizon.SetShaderParameter("sunset", sunset);
	}
}
