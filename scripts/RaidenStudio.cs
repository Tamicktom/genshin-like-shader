using System.Collections.Generic;
using Godot;

/// <summary>Interactive light and camera controls for the isolated reference scene.</summary>
public partial class RaidenStudio : Node3D
{
	// Shared by keyboard shortcuts and the windowed capture sweep.
	internal virtual LookdevSweep.Framing[] Views { get; } = new LookdevSweep.Framing[]
	{
		new("raiden_studio", "RaidenShogun", true, 0.793f, 0.575f, 1f, 20f, -3f),
		new("raiden_studio_face", "RaidenShogun", true, 0.89f, 0.30f, 1f, 20f, -3f),
		new("raiden_studio_full", "RaidenShogun", true, 0.50f, 1.32f, 1f, 20f, -4f),
		new("raiden_studio_back", "RaidenShogun", true, 0.89f, 0.30f, 1f, 20f, -3f, 126f, -18f),
	};

	// Off-centre shots for the supplied static pose. Keep them opt-in in sweeps.
	private LookdevSweep.Framing Feet => new($"{Views[0].Name}_feet", "RaidenShogun", true,
		0.065f, 0.36f, 1f, 62f, -22f, FocusOffset: new(0.14f, 0f, 0.14f));
	private LookdevSweep.Framing Palm => new($"{Views[0].Name}_palm", "RaidenShogun", true,
		0.82f, 0.126f, 1f, -115f, 3f, FocusOffset: new(-0.59f, 0f, 0.435f));
	private LookdevSweep.Framing Sword => new($"{Views[0].Name}_sword", "RaidenShogun", true,
		0.54f, 0.95f, 1f, 20f, 1f, FocusOffset: new(-0.62f, 0f, 0.44f));
	private LookdevSweep.Framing Guard => new($"{Views[0].Name}_guard", "RaidenShogun", true,
		0.71f, 0.145f, 1f, -51f, 2f, FocusOffset: new(-0.658f, 0f, 0.495f));

	private LookdevSweep.Framing Braid => new($"{Views[0].Name}_braid", "RaidenShogun", true,
		0.675f, 0.74f, 1f, 164f, -5f, FocusOffset: new(0.18f, 0f, -0.18f));
	private LookdevSweep.Framing Profile => new($"{Views[0].Name}_profile", "RaidenShogun", true,
		0.895f, 0.27f, 1f, 101f, -6f, FocusOffset: new(0.10f, 0f, 0.18f));
	private LookdevSweep.Framing Obi => new($"{Views[0].Name}_obi", "RaidenShogun", true,
		0.699f, 0.229f, 1f, 15f, -4f, FocusOffset: new(0.106f, 0f, 0.27f));

	// Horizontal forward of the supplied pose before the studio turntable rotates.
	private const float RestHeadYaw = 31.34f;
	internal float HeadYaw => RestHeadYaw + _character.RotationDegrees.Y;
	private LookdevSweep.Framing Eyes => new($"{Views[0].Name}_eyes", "RaidenShogun", true,
		0.898f, 0.066f, 1f, RestHeadYaw, 9.18f, FocusOffset: new(0.159f, 0f, 0.246f));

	internal IEnumerable<LookdevSweep.Framing> SweepViews(bool includeDetails)
	{
		foreach (var view in Views) yield return view;
		if (!includeDetails) yield break;
		yield return Eyes;
		foreach (int yaw in new[] { -60, -45, -25, 25, 45, 60 })
			yield return Eyes with { Name = $"{Eyes.Name}_{yaw}", YawDegrees = RestHeadYaw + yaw };
		yield return Eyes with { Name = $"{Eyes.Name}_high", PitchDegrees = -12f };
		yield return Eyes with { Name = $"{Eyes.Name}_low", PitchDegrees = 28f };
		yield return Eyes with { Name = $"{Eyes.Name}_side_sun", YawDegrees = RestHeadYaw + 25f, SunYawDegrees = RestHeadYaw + 90f };
		if (this is not RaidenOutdoor)
			foreach (int angle in new[] { 0, 45, 60, 65, 70, 75, 80, 90, 95, 100, 105, 110, 115, 120, 135, 150, -90, -120 })
				yield return Views[1] with { Name = $"raiden_studio_turn_{angle}",
					SunYawDegrees = RestHeadYaw - angle, SunPitchDegrees = -24f };
		// Frontal comparison at the reference viewer's 35° elevation.
		// Positive angles light screen right, opposite to the older turn_* series.
		if (this is not RaidenOutdoor)
			for (int angle = 55; angle <= 125; angle++)
				yield return Views[1] with { Name = $"raiden_studio_angle_{angle}",
					YawDegrees = RestHeadYaw, SunYawDegrees = RestHeadYaw + angle, SunPitchDegrees = -35f };
		// Hold framing and azimuth fixed while changing only the sun's elevation.
		foreach (int elevation in new[] { 12, 42, 72 })
			yield return Views[1] with { Name = $"{Views[0].Name}_sun_{elevation}",
				SunYawDegrees = -53f, SunPitchDegrees = -elevation };
		yield return Views[1] with { Name = Views[0].Name + "_front",
			SunYawDegrees = 31f, SunPitchDegrees = -36f };
		yield return Views[1] with { Name = Views[0].Name + "_cover", Cover = 2 };
		yield return Views[1] with { Name = Views[0].Name + "_partial", Cover = 1 };
		foreach (var (side, yaw) in new[] { ("r", 100f), ("l", -100f) })
			yield return new LookdevSweep.Framing($"{Views[0].Name}_cover_neck_{side}",
				"face:RaidenShogun", true, 0.905f, 0.20f, 1f, yaw, 0f, Cover: 2);
		yield return Feet;
		yield return Palm;
		yield return Sword;
		yield return Guard;
		yield return Braid;
		yield return Profile;
		yield return Views[1] with { Name = Views[0].Name + "_fringe_side", YawDegrees = -26f };
		yield return Obi;
		yield return Obi with { Name = Obi.Name + "_cover", Cover = 2 };
		yield return Views[0] with { Name = Views[0].Name + "_cloth_side", SunYawDegrees = -65f, SunPitchDegrees = -24f };
		yield return Views[0] with { Name = Views[0].Name + "_cloth_front", SunYawDegrees = 12f, SunPitchDegrees = -24f };
		// Isolate movement with the camera and with the light at the same scale.
		yield return Obi with { Name = Obi.Name + "_side", YawDegrees = -27f };
		yield return Obi with { Name = Obi.Name + "_backlight", SunYawDegrees = 152f, SunPitchDegrees = -18f };
	}

	internal readonly record struct Palette(Color Upper, Color Lower, Color Sun, float Energy);
	internal static readonly Palette Sunset = new(
		new Color(0.29f, 0.23f, 0.48f), new Color(0.93f, 0.56f, 0.39f),
		new Color(1f, 0.79f, 0.65f), 0.51f);

	protected virtual float MaxPitch => 65f;
	public bool IsSunset => Mathf.IsEqualApprox(Hour, 18f);
	public float Hour { get; private set; } = 12f;
	public bool Cycling { get; set; }
	public bool Inside { get; private set; }
	private float LampPower => _lampOverride switch { true => 1f, false => 0f, null => Inside ? 1f : Night };
	public bool LampOn => LampPower > 0f;
	public float LampDistance { get; private set; } = 1.15f;
	protected float Night => Mathf.SmoothStep(6f, 9f, Mathf.Abs(Hour - 12f));
	protected float SunsetWeight => Mathf.SmoothStep(2f, 6f, Mathf.Abs(Hour - 12f));
	// Finishing is independent of material versions so both sides of an A/B
	// see the same display transform. The lineup has no grade.
	public bool GradeEnabled { get; set; } = true;
	public float GradeStrength { get; private set; } = 1f;
	internal bool DiagnosticView { get; set; }
	internal ToonOutlineCompositorEffect.Grade ColorGrade => new(
		GradeEnabled && !DiagnosticView ? GradeStrength : 0f,
		SunsetWeight, Night, Inside, this is RaidenOutdoor && !Inside);

	public void SetGradeStrength(float value) => GradeStrength = Mathf.Clamp(value, 0f, 1f);

	public bool LocalShadows => _preview.Lamp.ShadowEnabled;
	public bool GroundContact { get; private set; } = true;
	protected readonly List<ShaderMaterial> FloorMaterials = new();
	private Transform3D _lastPose;
	private bool _contactVisible;

	public virtual void SetLocalShadows(bool enabled) => _preview.Lamp.ShadowEnabled = enabled;

	public void SetGroundContact(bool enabled)
	{
		GroundContact = enabled;
		UpdateContact();
	}

	private void UpdateContact()
	{
		bool visible = GroundContact && _character.IsVisibleInTree();
		Transform3D pose = _character.GlobalTransform;
		if (visible == _contactVisible && pose == _lastPose) return;
		_lastPose = pose;
		_contactVisible = visible;
		Transform3D inverse = pose.AffineInverse();
		foreach (var material in FloorMaterials)
		{
			material.SetShaderParameter("contact_from_world", inverse);
			material.SetShaderParameter("ground_contact", visible);
		}
	}

	public bool FaceBands { get; private set; }
	public bool SmoothCheeks { get; private set; }

	public bool AngularFaceShadow { get; private set; }
	private readonly List<ShaderMaterial> _irisMaterials = new();
	public bool EyeParallax { get; private set; }

	public void SetEyeParallax(bool enabled)
	{
		EyeParallax = enabled && _irisMaterials.Count > 0;
		foreach (ShaderMaterial material in _irisMaterials)
			material.SetShaderParameter(ShaderParams.EyeParallax, EyeParallax);
	}

	public void SetAngularFaceShadow(bool enabled)
	{
		AngularFaceShadow = enabled && _character.Look.AngularFaceShadow;
		foreach (ShaderMaterial material in _materials)
			material.SetShaderParameter(ShaderParams.AngularFaceShadow, AngularFaceShadow);
	}

	public void SetSmoothCheeks(bool enabled)
	{
		SmoothCheeks = enabled;
		foreach (ShaderMaterial material in _materials)
			material.SetShaderParameter(ShaderParams.LegacyFaceRelief, !enabled);
	}

	public void SetFaceBands(bool enabled)
	{
		FaceBands = enabled && _character.Look.FaceBands;
		foreach (ShaderMaterial material in _materials)
			material.SetShaderParameter(ShaderParams.FaceBands, FaceBands);
	}

	// The scene owns the indirect sources independently of the material A/Bs.
	public bool BounceEnabled { get; set; } = true;
	public float BounceStrength { get; private set; } = 1f;
	public void SetBounceStrength(float strength) => BounceStrength = Mathf.Clamp(strength, 0f, 2f);

	protected virtual Color FloorReflectance => _paper.GetShaderParameter("lower").AsColor().SrgbToLinear();
	private float _roomWeight;
	private (float Strength, Color Floor, float Room, Vector4 Lamp)? _lastBounce;

	private void UpdateBounce()
	{
		float strength = BounceEnabled ? BounceStrength : 0f;
		Color floor = FloorReflectance.Lerp(LightingPreview.FloorReflectance, _roomWeight);
		Vector3 pos = _preview.Lamp.GlobalPosition;
		Vector4 lamp = new(pos.X, pos.Y, pos.Z, LampPower);
		var state = (strength, floor, _roomWeight, lamp);
		if (_lastBounce == state) return;
		_lastBounce = state;

		Color paper = LightingPreview.ScreenPaper.SrgbToLinear().Lerp(Colors.White, 0.22f);
		Vector4 screen = new(paper.R, paper.G, paper.B, _roomWeight);
		foreach (ShaderMaterial material in _materials)
		{
			material.SetShaderParameter(ShaderParams.BounceStrength, strength);
			material.SetShaderParameter(ShaderParams.BounceFloor, new Vector3(floor.R, floor.G, floor.B));
			material.SetShaderParameter(ShaderParams.BounceScreen, screen);
			material.SetShaderParameter(ShaderParams.BounceLamp, lamp);
		}
	}

	public int LightingVersion => _version;
	public bool ClothShadowEnabled => _version >= 10;
	public float ClothShadowStrength { get; private set; } = 1f;
	public float CameraMaxPitch => MaxPitch;
	private FrameCharacterCamera _camera;
	protected DirectionalLight3D Sun { get; private set; }
	private ShaderMaterial _paper;
	private Palette _day;
	private LightingPreview _preview;
	private bool? _lampOverride;
	private ApplyCharacterLook _character;
	private SpinY _spin;
	private Vector3 _initialSun;
	private readonly List<ShaderMaterial> _materials = new();
	private readonly Dictionary<(ShaderMaterial, string), Variant> _production = new();
	private const int Production = 12;
	private int _version = Production;
	private MeshInstance3D _cover;
	private int _coverStep;

	// Same shadow-only roof as the P3.5 audit. The intermediate position
	// puts its edge across the head at the studio's default sun angle.
	internal void SetCover(int step)
	{
		_coverStep = step;
		if (step == 0 && _cover == null) return;
		if (_cover == null)
		{
			_cover = new MeshInstance3D
			{
				Name = "LookdevCover",
				Mesh = new BoxMesh { Size = new Vector3(14f, 0.1f, 14f) },
				CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
			};
			AddChild(_cover);
		}
		_cover.Visible = step != 0;
		// Align the near edge to the head for both daylight setups. A fixed
		// position after placement lets the user sweep the sun across it.
		Vector3 head = _character.ProbeCenter;
		Vector3 light = Sun.GlobalBasis.Z.Normalized();
		float edge = head.X + light.X * ((2.5f - head.Y) / Mathf.Max(light.Y, 0.01f));
		_cover.Position = new Vector3(step == 1 ? edge - 7f : 0f, 2.45f, 0f);
	}

	public override void _Ready()
	{
		_camera = GetNode<FrameCharacterCamera>("Camera3D");
		Sun = GetNode<DirectionalLight3D>("Sun");
		_character = GetNode<ApplyCharacterLook>("Characters/RaidenShogun");
		_spin = _character.GetNode<SpinY>("SpinY");
		CaptureDay();
		_day = new Palette(_paper?.GetShaderParameter("upper").AsColor() ?? default,
			_paper?.GetShaderParameter("lower").AsColor() ?? default, Sun.LightColor, Sun.LightEnergy);
		_preview = new LightingPreview(this, _character);
		FloorMaterials.Add(_preview.FloorMaterial);
		RenderingServer.FramePreDraw += UpdateContact;
		LookdevSweep.CollectToonMaterials(_character, _materials);
		foreach (ShaderMaterial material in _materials)
			if (material.GetShaderParameter(ShaderParams.EyeParallax).AsBool())
				_irisMaterials.Add(material);
		Color light = _preview.Lamp.LightColor.SrgbToLinear();
		Vector4 lampColor = new(light.R, light.G, light.B, _preview.Lamp.OmniRange);
		foreach (var material in _materials)
			material.SetShaderParameter(ShaderParams.BounceLampColor, lampColor);
		RenderingServer.FramePreDraw += UpdateBounce;
		_initialSun = Sun.RotationDegrees;
		ResetStudio();

		bool interactive = !System.Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--lookdev");
		SetProcess(interactive);
		SetProcessUnhandledInput(interactive);
	}

	public override void _ExitTree()
	{
		RenderingServer.FramePreDraw -= UpdateContact;
		RenderingServer.FramePreDraw -= UpdateBounce;
	}

	private void ResetStudio()
	{
		if (_version != Production) SetVersion(Production);
		SetFaceBands(true);
		SetSmoothCheeks(true);
		SetAngularFaceShadow(true);
		SetEyeParallax(true);
		BounceEnabled = true;
		SetBounceStrength(1f);
		GradeEnabled = true;
		SetGradeStrength(1f);
		SetLocalShadows(true);
		SetGroundContact(true);
		SetClothShadowStrength(1f);
		SetLighting(12f);
		SetCover(0);
		_spin.Paused = true;
		_character.Rotation = Vector3.Zero;
		Sun.RotationDegrees = _initialSun;
		LookdevSweep.FrameCamera(_camera, Views[0]);
	}

	private void InspectDetail(LookdevSweep.Framing view)
	{
		// The detail offsets are measured from the starting pose.
		_spin.Paused = true;
		_character.Rotation = Vector3.Zero;
		LookdevSweep.FrameCamera(_camera, view);
	}

	protected virtual void CaptureDay()
	{
		_paper = (ShaderMaterial)((BoxMesh)GetNode<MeshInstance3D>("Ground").Mesh).Material;
		FloorMaterials.Add(_paper);
	}

	// The same anchors work on both sides of midnight. Presets and captures
	// leave the direction fixed so a change of palette can be isolated.
	protected Color Blend(Color day, Color dusk, Color night) =>
		day.Lerp(dusk, SunsetWeight).Lerp(night, Night);

	internal void SetLighting(float hour, bool inside = false, bool? lamp = null, float distance = 1.15f)
	{
		Inside = inside;
		_roomWeight = inside ? 1f : 0f; // reset and lookdev cuts settle immediately
		_lampOverride = lamp;
		LampDistance = distance;
		SetHour(hour);
	}

	public void SetHour(float value)
	{
		Cycling = false;
		Hour = Mathf.Clamp(value, 0f, 24f);
		ApplyPalette();
	}

	public void SetInterior(bool value)
	{
		Inside = value;
		ApplyPalette();
	}

	public void SetLamp(bool on)
	{
		_lampOverride = on;
		UpdateLamp();
	}

	public void SetLampDistance(float distance)
	{
		LampDistance = distance;
		UpdateLamp();
	}

	private void UpdateLamp() => _preview.Update(Inside, Night, LampPower, LampDistance);

	protected virtual void ApplyPalette()
	{
		if (_paper != null)
		{
			_paper.SetShaderParameter("upper", Blend(_day.Upper, Sunset.Upper, new Color("151639")));
			_paper.SetShaderParameter("lower", Blend(_day.Lower, Sunset.Lower, new Color("524c80")));
		}
		Sun.LightColor = Blend(_day.Sun, Sunset.Sun, new Color("abc3ff"));
		float energy = Mathf.Lerp(Mathf.Lerp(_day.Energy, Sunset.Energy, SunsetWeight), 0.21f, Night);
		Sun.LightEnergy = Inside ? energy * 0.64f : energy;
		Vector3 fill = Vector3.One.Lerp(new Vector3(0.42f, 0.52f, 0.83f), Night);
		if (Inside) fill = fill.Lerp(new Vector3(0.85f, 0.60f, 0.54f), 0.74f);
		foreach (ShaderMaterial material in _materials)
			material.SetShaderParameter(ShaderParams.EnvironmentFill, fill);
		UpdateLamp();
	}

	private void AdvanceClock(float delta)
	{
		// Move relative to the manual direction, even when resuming mid-cycle.
		float phase = Hour * Mathf.Tau / 24f;
		Hour = Mathf.PosMod(Hour + delta * 0.5f, 24f);
		float next = Hour * Mathf.Tau / 24f;
		Vector3 angles = Sun.RotationDegrees;
		angles.Y += 76f * (Mathf.Sin(phase) - Mathf.Sin(next));
		angles.X = Mathf.Clamp(angles.X + 9f * (Mathf.Cos(2f * phase) - Mathf.Cos(2f * next)), -85f, -3f);
		Sun.RotationDegrees = angles;
		ApplyPalette();
	}

	// Remove later stages without enabling maps on slots that lack them.
	internal static Dictionary<string, Variant> Baseline(int version)
	{
		Dictionary<string, Variant> parameters = new();
		if (version < 1) parameters[ShaderParams.DetailMode] = 0;
		if (version < 2) parameters[ShaderParams.UseSceneLighting] = false;
		if (version < 3) parameters[ShaderParams.UseFaceLight] = false;
		if (version < 4) parameters[ShaderParams.UseHairLight] = false;
		if (version < 5) parameters[ShaderParams.UseOutfitAo] = false;
		if (version < 6)
		{
			parameters[ShaderParams.UseLineStyle] = false;
			parameters["outline:" + ShaderParams.UseLineStyle] = false;
		}
		if (version < 7) parameters[ShaderParams.SurfaceFinish] = (int)SurfaceFinish.Off;
		if (version < 8) parameters[ShaderParams.HeadShadowStrength] = 0f;
		if (version < 9) parameters[ShaderParams.UseFaceRelief] = false;
		if (version < 10) parameters[ShaderParams.UseClothShadow] = false;
		if (version < 11) parameters[ShaderParams.RefinedReflections] = false;
		if (version < 12) parameters[ShaderParams.EnvironmentLighting] = false;
		return parameters;
	}

	private void SetVersion(int version)
	{
		LookdevSweep.RestoreParameters(_production);
		LookdevSweep.ApplyParameters(_materials, Baseline(version), _production);
		_version = version;
		string label = version switch { Production => "P4.0", 11 => "P3.9", 10 => "P3.8", 9 => "P3.7", 8 => "P3.6", 7 => "P3.5", 6 => "P3.4", 5 => "P3.3", 4 => "P3.2", 3 => "P3.1", _ => $"P{version}" };
		GD.Print($"{Name} {label}");
	}

	public override void _Process(double delta)
	{
		if (Cycling) AdvanceClock((float)delta);
		float room = Inside ? 1f : 0f;
		_roomWeight = Mathf.Lerp(_roomWeight, room, 1f - Mathf.Exp(-9f * (float)delta));
		if (Mathf.Abs(room - _roomWeight) < 0.001f) _roomWeight = room;
		Vector2 input = Input.GetVector("ui_left", "ui_right", "ui_down", "ui_up");
		if (input == Vector2.Zero)
			return;

		Vector3 angles = Sun.RotationDegrees;
		float step = 48f * (float)delta;
		angles.Y += input.X * step;
		angles.X = Mathf.Clamp(angles.X - input.Y * step, -85f, -3f);
		Sun.RotationDegrees = angles;
	}

	public void CycleCover() => SetCover((_coverStep + 1) % 3);

	public void ResetAll() => ResetStudio();

	public void SetSunsetMode(bool value) => SetHour(value ? 18f : 12f);

	public void SetLightingVersion(int version) => SetVersion(version);

	public void SetClothShadowStrength(float value)
	{
		value = Mathf.Clamp(value, 0f, 2f);
		if (value == ClothShadowStrength) return;
		ClothShadowStrength = value;
		foreach (ShaderMaterial material in _materials)
			material.SetShaderParameter(ShaderParams.ClothShadowStrength, value);
	}

	public void SelectView(int index)
	{
		switch (index)
		{
			case 0: LookdevSweep.FrameCamera(_camera, Views[0]); break;
			case 1: LookdevSweep.FrameCamera(_camera, Views[1]); break;
			case 2: LookdevSweep.FrameCamera(_camera, Views[2]); break;
			case 3:
				LookdevSweep.FrameCamera(_camera, Views[3]);
				Sun.RotationDegrees = new Vector3(Views[3].SunPitchDegrees, Views[3].SunYawDegrees, 0f);
				break;
			case 4: InspectDetail(Palm); break;
			case 5: InspectDetail(Sword); break;
			case 6: InspectDetail(Guard); break;
			case 7: InspectDetail(Braid); break;
			case 8: InspectDetail(Profile); break;
			case 9: InspectDetail(Obi); break;
			case 10: InspectDetail(Feet); break;
			case 11: InspectDetail(Eyes); break;
		}
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (input is InputEventKey { Pressed: true, Echo: false } key)
		{
			switch (key.Keycode)
			{
				case Key.Key1: SelectView(0); break;
				case Key.Key2: SelectView(1); break;
				case Key.Key3: SelectView(2); break;
				case Key.Key4: SelectView(3); break;
				case Key.Key5: SelectView(4); break;
				case Key.Key6: SelectView(5); break;
				case Key.Key7: SelectView(6); break;
				case Key.Key8: SelectView(7); break;
				case Key.Key9: SelectView(8); break;
				case Key.Key0: SelectView(9); break;
				case Key.X: SelectView(10); break;
				case Key.Slash: SelectView(11); break;
				case Key.Period when _version >= 1: SetEyeParallax(!EyeParallax); break;
				case Key.S: SetLocalShadows(!LocalShadows); break;
				case Key.A: SetGroundContact(!GroundContact); break;
				case Key.E: SetSunsetMode(!IsSunset); break;
				case Key.K: SetHour(Hour == 0f || Hour == 24f ? 12f : 0f); break;
				case Key.Y: Cycling = !Cycling; break;
				case Key.I: SetInterior(!Inside); break;
				case Key.U: SetLamp(!LampOn); break;
				case Key.Q: BounceEnabled = !BounceEnabled; break;
				case Key.Z: SetFaceBands(!FaceBands); break;
				case Key.Comma when FaceBands && SmoothCheeks && _version >= 9: SetAngularFaceShadow(!AngularFaceShadow); break;
				case Key.W when FaceBands && _version >= 9: SetSmoothCheeks(!SmoothCheeks); break;
				case Key.G: GradeEnabled = !GradeEnabled; break;
				case Key.P: SetVersion(_version == 11 ? Production : 11); break;
				case Key.D: SetVersion(_version == 0 ? Production : 0); break;
				case Key.L: SetVersion(_version == 1 ? Production : 1); break;
				case Key.F: SetVersion(_version == 2 ? Production : 2); break;
				case Key.H: SetVersion(_version == 3 ? Production : 3); break;
				case Key.O: SetVersion(_version == 4 ? Production : 4); break;
				case Key.C: SetVersion(_version == 5 ? Production : 5); break;
				case Key.T: CycleCover(); break;
				case Key.J: SetVersion(_version == 10 ? Production : 10); break;
				case Key.M: SetVersion(_version == 9 ? Production : 9); break;
				case Key.N: SetVersion(_version == 8 ? Production : 8); break;
				case Key.V: SetVersion(_version == 7 ? Production : 7); break;
				case Key.B: SetVersion(_version == 6 ? Production : 6); break;
				case Key.R: ResetStudio(); break;
			}
		}
		if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
		{
			_camera.YawDegrees -= motion.Relative.X * 0.25f;
			_camera.PitchDegrees = Mathf.Clamp(_camera.PitchDegrees + motion.Relative.Y * 0.25f, -65f, MaxPitch);
			_camera.FrameTarget();
		}
	}
}
