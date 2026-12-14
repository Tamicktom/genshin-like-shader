using System.Collections.Generic;
using Godot;

/// <summary>Interactive light and camera controls for the isolated reference scene.</summary>
public partial class RaidenStudio : Node3D
{
	// Shared by keyboard shortcuts and the windowed capture sweep.
	internal static readonly LookdevSweep.Framing[] Views =
	{
		new("raiden_studio", "RaidenShogun", true, 0.793f, 0.575f, 1f, 20f, -3f),
		new("raiden_studio_face", "RaidenShogun", true, 0.89f, 0.30f, 1f, 20f, -3f),
		new("raiden_studio_full", "RaidenShogun", true, 0.50f, 1.32f, 1f, 20f, -4f),
		new("raiden_studio_back", "RaidenShogun", true, 0.89f, 0.30f, 1f, 20f, -3f, 126f, -18f),
	};

	internal readonly record struct Palette(Color Upper, Color Lower, Color Sun, float Energy);
	internal static readonly Palette Sunset = new(
		new Color(0.29f, 0.23f, 0.48f), new Color(0.93f, 0.56f, 0.39f),
		new Color(1f, 0.79f, 0.65f), 0.51f);

	private FrameCharacterCamera _camera;
	private DirectionalLight3D _sun;
	private ShaderMaterial _paper;
	private Palette _day;
	private bool _sunset;
	private Node3D _character;
	private SpinY _spin;
	private Vector3 _initialSun;
	private readonly Dictionary<ShaderMaterial, (Variant Detail, bool Lighting)> _production = new();
	private int _version = 2;

	public override void _Ready()
	{
		_camera = GetNode<FrameCharacterCamera>("Camera3D");
		_sun = GetNode<DirectionalLight3D>("Sun");
		_character = GetNode<Node3D>("Characters/RaidenShogun");
		_spin = _character.GetNode<SpinY>("SpinY");
		_paper = (ShaderMaterial)((BoxMesh)GetNode<MeshInstance3D>("Ground").Mesh).Material;
		_day = new Palette(_paper.GetShaderParameter("upper").AsColor(),
			_paper.GetShaderParameter("lower").AsColor(), _sun.LightColor, _sun.LightEnergy);
		_initialSun = _sun.RotationDegrees;
		ResetStudio();

		bool interactive = !System.Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--lookdev");
		SetProcess(interactive);
		SetProcessUnhandledInput(interactive);
	}

	private void ResetStudio()
	{
		if (_version != 2) SetVersion(2);
		if (_sunset) TogglePalette();
		_spin.Paused = true;
		_character.Rotation = Vector3.Zero;
		_sun.RotationDegrees = _initialSun;
		LookdevSweep.FrameCamera(_camera, Views[0]);
	}

	private void TogglePalette()
	{
		_sunset = !_sunset;
		Palette palette = _sunset ? Sunset : _day;
		_paper.SetShaderParameter("upper", palette.Upper);
		_paper.SetShaderParameter("lower", palette.Lower);
		_sun.LightColor = palette.Sun;
		_sun.LightEnergy = palette.Energy;
	}

	private void SetVersion(int version)
	{
		if (_production.Count == 0)
		{
			List<ShaderMaterial> materials = new();
			LookdevSweep.CollectToonMaterials(_character, materials);
			foreach (ShaderMaterial material in materials)
				_production[material] = (material.GetShaderParameter(ShaderParams.DetailMode),
					material.GetShaderParameter(ShaderParams.UseSceneLighting).AsBool());
		}

		foreach (var (material, saved) in _production)
		{
			material.SetShaderParameter(ShaderParams.DetailMode, version == 0 ? 0 : saved.Detail);
			material.SetShaderParameter(ShaderParams.UseSceneLighting, version == 2 && saved.Lighting);
		}
		_version = version;
		GD.Print($"Raiden studio P{version}");
	}

	public override void _Process(double delta)
	{
		Vector2 input = Input.GetVector("ui_left", "ui_right", "ui_down", "ui_up");
		if (input == Vector2.Zero)
			return;

		Vector3 angles = _sun.RotationDegrees;
		float step = 48f * (float)delta;
		angles.Y += input.X * step;
		angles.X = Mathf.Clamp(angles.X - input.Y * step, -85f, -3f);
		_sun.RotationDegrees = angles;
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (input is InputEventKey { Pressed: true, Echo: false } key)
		{
			switch (key.Keycode)
			{
				case Key.Key1: LookdevSweep.FrameCamera(_camera, Views[0]); break;
				case Key.Key2: LookdevSweep.FrameCamera(_camera, Views[1]); break;
				case Key.Key3: LookdevSweep.FrameCamera(_camera, Views[2]); break;
				case Key.Key4:
					LookdevSweep.FrameCamera(_camera, Views[3]);
					_sun.RotationDegrees = new Vector3(Views[3].SunPitchDegrees, Views[3].SunYawDegrees, 0f);
					break;
				case Key.E: TogglePalette(); break;
				case Key.D: SetVersion(_version == 0 ? 2 : 0); break;
				case Key.L: SetVersion(_version == 1 ? 2 : 1); break;
				case Key.R: ResetStudio(); break;
			}
		}
		if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
		{
			_camera.YawDegrees -= motion.Relative.X * 0.25f;
			_camera.PitchDegrees = Mathf.Clamp(_camera.PitchDegrees + motion.Relative.Y * 0.25f, -65f, 65f);
			_camera.FrameTarget();
		}
	}
}
