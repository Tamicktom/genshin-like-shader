//* Libraries imports
using System;
using System.Collections.Generic;
using Godot;

//* Local imports
//* ...

/// <summary>
/// Persistent collapsible sidebar overlay to switch between showcase scenes
/// and control camera framings, lighting, turntable rotation, and shader debug views.
/// Automatically stays disabled during headless runs and <c>--lookdev</c> sweeps.
/// </summary>
public partial class SceneSidebar : CanvasLayer
{
	private readonly record struct SceneEntry(string Label, string Path);
	private readonly record struct MainFraming(
		string Label,
		string TargetChild,
		bool UseFocus,
		float FocusHeight,
		float FocusRadius,
		float Padding,
		float HeightBias,
		float YawDegrees,
		float PitchDegrees);

	private static readonly SceneEntry[] Scenes =
	{
		new("Lineup (3 Personagens)", "res://scenes/main.tscn"),
		new("Raiden — Jardim Costeiro", "res://scenes/raiden_outdoor.tscn"),
		new("Raiden — Estúdio", "res://scenes/raiden_studio.tscn"),
	};

	private static readonly MainFraming[] MainFramings =
	{
		new("1 • Lineup", "", false, 0f, 0f, 1.15f, 0.08f, 18f, -4f),
		new("2 • Lineup Close", "", false, 0f, 0f, 0.75f, 0.12f, 18f, -2f),
		new("3 • Raiden", "RaidenShogun", true, 0.50f, 1.00f, 1f, 0f, 20f, -4f),
		new("4 • Ayaka", "Ayaka", true, 0.42f, 0.80f, 1f, 0f, 20f, -4f),
		new("5 • Ganyu", "Ganyu", true, 0.50f, 1.00f, 1f, 0f, 20f, -4f),
		new("6 • Raiden Rosto", "RaidenShogun", true, 0.89f, 0.28f, 1f, 0f, 18f, -3f),
		new("7 • Ayaka Rosto", "Ayaka", true, 0.80f, 0.24f, 1f, 0f, 18f, -3f),
		new("8 • Ganyu Rosto", "Ganyu", true, 0.88f, 0.26f, 1f, 0f, 18f, -3f),
	};

	private static readonly string[] OutdoorViewLabels =
	{
		"1 • Corpo Inteiro",
		"2 • Busto",
		"3 • Jardim Amplo",
		"4 • Contraluz",
		"5 • Palma / Cabo",
		"6 • Espada",
		"7 • Guarda",
		"8 • Trança",
		"9 • Perfil",
		"0 • Obi",
		"X • Pés",
		"/ • Olhos",
	};

	private static readonly string[] StudioViewLabels =
	{
		"1 • Retrato",
		"2 • Rosto",
		"3 • Corpo Inteiro",
		"4 • Contraluz",
		"5 • Palma / Cabo",
		"6 • Espada",
		"7 • Guarda",
		"8 • Trança",
		"9 • Perfil",
		"0 • Obi",
		"X • Pés",
		"/ • Olhos",
	};

	private static readonly (string Label, int Value)[] DebugViews =
	{
		("Produção (0)", 0),
		("N·L (1)", 1),
		("Wrapped N·L (2)", 2),
		("Shade Final (3)", 3),
		("Sombra Projetada (4)", 4),
		("Face Shadow Map (5)", 5),
		("Face Angle (6)", 6),
		("Slot ID (7)", 7),
		("Shadow Ramp U (8)", 8),
		("Shadow Ramp Cor (9)", 9),
		("Material ID / Row (10)", 10),
		("Metal Mask (11)", 11),
		("Face/Neck Blend (12)", 12),
		("Detail Mask (13)", 13),
		("Scene Fill (14)", 14),
		("Sun Rim (15)", 15),
		("Franja, contato e íris (16)", 16),
		("Cabelo (17)", 17),
		("Oclusão da roupa (18)", 18),
		("Contorno 3D (19)", 19),
		("Ouro, seda e fosco (20)", 20),
		("Reflexos dos materiais (21)", 21),
		("Sombra externa do rosto (22)", 22),
		("Luz vertical e nariz (23)", 23),
		("Sombra da roupa (24)", 24),
		("Mechas e ouro (25)", 25),
		("Luz local (26)", 26),
		("Luz indireta ×4 (27)", 27),
		("Camadas dos olhos (28)", 28),
	};

	private const float SidebarWidth = 284f;

	// Styles
	private StyleBoxFlat _panelStyle;
	private StyleBoxFlat _buttonNormal;
	private StyleBoxFlat _buttonHover;
	private StyleBoxFlat _buttonActive;
	private StyleBoxFlat _floatingButtonNormal;
	private StyleBoxFlat _floatingButtonHover;
	private StyleBoxFlat _sectionBg;

	// UI widgets
	private PanelContainer _panel;
	private Button _openButton;
	private readonly List<(string Path, Button Button)> _sceneButtons = new();
	private GridContainer _cameraGrid;
	private HSlider _faceYawSlider;
	private Label _faceYawValue;
	private HSlider _sunYawSlider;
	private Label _sunYawValue;
	private HSlider _sunPitchSlider;
	private Label _sunPitchValue;
	private HSlider _sunEnergySlider;
	private Label _sunEnergyValue;
	private VBoxContainer _timeControls;
	private CheckButton _localShadowsToggle, _groundContactToggle;
	private CheckButton _sunsetToggle, _cycleToggle, _interiorToggle, _lampToggle;
	private HSlider _hourSlider, _distanceSlider;
	private Label _hourValue, _distanceValue;
	private CheckButton _fogToggle;
	private CheckButton _glowToggle;
	private CheckButton _spinToggle;
	private HSlider _spinSpeedSlider;
	private Label _spinSpeedValue;
	private VBoxContainer _characterToggleSection;
	private HBoxContainer _characterToggleRow;
	private VBoxContainer _lightingModeBox;
	private CheckButton _bounceToggle;
	private CheckButton _faceBandsToggle;
	private CheckButton _angularFaceToggle;
	private CheckButton _eyeParallaxToggle;
	private CheckButton _smoothCheeksToggle;
	private HSlider _bounceSlider;
	private Label _bounceValue;
	private CheckButton _gradeToggle;
	private HSlider _gradeSlider;
	private Label _gradeValue;
	private HSlider _clothShadowSlider;
	private Label _clothShadowValue;
	private readonly Dictionary<int, Button> _lightingModeButtons = new();
	private CheckButton _hullOutlineToggle;
	private CheckButton _compOutlineToggle;
	private CheckButton _rampToggle;
	private CheckButton _metalToggle;
	private OptionButton _debugViewOption;

	// Scene bindings
	private Node _boundScene;
	private string _boundScenePath = "";
	private RaidenStudio _studio;
	private FrameCharacterCamera _camera;
	private DirectionalLight3D _sun;
	private WorldEnvironment _worldEnv;
	private Node3D _charactersRoot;
	private readonly List<SpinY> _spins = new();
	private readonly List<ShaderMaterial> _toonMaterials = new();
	private readonly Dictionary<ShaderMaterial, float> _defaultOutlineWidths = new();
	private readonly Dictionary<ShaderMaterial, bool> _defaultUseRamp = new();
	private readonly Dictionary<ShaderMaterial, bool> _defaultUseMetal = new();
	private ToonOutlineCompositorEffect _compositorEffect;

	// Saved defaults for reset (mainly used in main.tscn)
	private Vector3 _initialSunRotation;
	private float _initialSunEnergy = 0.45f;
	private bool _initialFogEnabled;
	private bool _initialGlowEnabled;
	private float _initialSpinSpeed = 0.2f;
	private bool _initialSpinPaused;
	private bool _initialCameraUseFocus;
	private float _initialCameraPadding = 0.75f;
	private float _initialCameraHeightBias = 0.12f;
	private float _initialCameraFocusHeight = 0.9f;
	private float _initialCameraFocusRadius = 0.18f;
	private float _initialCameraYaw = 18f;
	private float _initialCameraPitch = -2f;
	private Vector3 _initialCameraOffset;
	private NodePath _initialCameraTarget;

	// State flags
	private bool _sidebarOpen = true;
	private bool _syncingUi;
	private bool _hullEnabled = true;
	private bool _rampEnabled = true;
	private bool _metalEnabled = true;
	private int _debugView;

	public override void _Ready()
	{
		Layer = 20;

		bool headless = DisplayServer.GetName() == "headless";
		bool lookdev = Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--lookdev");
		if (headless || lookdev)
		{
			Visible = false;
			SetProcess(false);
			SetProcessUnhandledInput(false);
			return;
		}

		BuildStyles();
		BuildUi();
		SetSidebarOpen(true);
		CallDeferred(MethodName.TryBindCurrentScene);
	}

	public override void _Process(double delta)
	{
		TryBindCurrentScene();
		if (_boundScene == null || !GodotObject.IsInstanceValid(_boundScene))
		{
			return;
		}

		// Arrow keys move the sun in non-studio scenes too (RaidenStudio handles its own arrows).
		if (_studio == null && _sun != null && GodotObject.IsInstanceValid(_sun))
		{
			Vector2 input = Input.GetVector("ui_left", "ui_right", "ui_down", "ui_up");
			if (input != Vector2.Zero)
			{
				Vector3 angles = _sun.RotationDegrees;
				float step = 48f * (float)delta;
				angles.Y = WrapAngle(angles.Y + input.X * step);
				angles.X = Mathf.Clamp(angles.X - input.Y * step, -85f, -3f);
				_sun.RotationDegrees = angles;
			}
		}

		SyncLiveStateToUi();
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (input is InputEventKey { Pressed: true, Echo: false } key)
		{
			if (key.Keycode == Key.Tab)
			{
				SetSidebarOpen(!_sidebarOpen);
				GetViewport().SetInputAsHandled();
				return;
			}
			if (key.Keycode == Key.F11)
			{
				ToggleFullscreen();
				GetViewport().SetInputAsHandled();
				return;
			}

			// Extra keyboard shortcuts for main.tscn (RaidenStudio handles its own 0-9 and R).
			if (_studio == null && _boundScenePath == "res://scenes/main.tscn")
			{
				int viewIndex = key.Keycode switch
				{
					Key.Key1 => 0,
					Key.Key2 => 1,
					Key.Key3 => 2,
					Key.Key4 => 3,
					Key.Key5 => 4,
					Key.Key6 => 5,
					Key.Key7 => 6,
					Key.Key8 => 7,
					_ => -1,
				};
				if (viewIndex >= 0 && viewIndex < MainFramings.Length)
				{
					ApplyMainFraming(MainFramings[viewIndex]);
					GetViewport().SetInputAsHandled();
					return;
				}
				if (key.Keycode == Key.R)
				{
					ResetCurrentScene();
					GetViewport().SetInputAsHandled();
					return;
				}
			}
		}

		if (_camera == null || !GodotObject.IsInstanceValid(_camera))
		{
			return;
		}

		// Left-drag orbit for scenes without RaidenStudio (e.g. main.tscn).
		if (_studio == null && input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
		{
			_camera.YawDegrees -= motion.Relative.X * 0.25f;
			_camera.PitchDegrees = Mathf.Clamp(_camera.PitchDegrees + motion.Relative.Y * 0.25f, -65f, 45f);
			_camera.FrameTarget();
			return;
		}

		// Mouse wheel zoom across all scenes.
		if (input is InputEventMouseButton { Pressed: true } mouseButton)
		{
			if (mouseButton.ButtonIndex == MouseButton.WheelUp)
			{
				ZoomCamera(0.90f);
			}
			else if (mouseButton.ButtonIndex == MouseButton.WheelDown)
			{
				ZoomCamera(1.11f);
			}
		}
	}

	private void ZoomCamera(float factor)
	{
		if (_camera == null || !GodotObject.IsInstanceValid(_camera))
		{
			return;
		}

		if (_camera.UseFocus)
		{
			_camera.FocusRadius = Mathf.Clamp(_camera.FocusRadius * factor, 0.08f, 4.5f);
		}
		else
		{
			_camera.Padding = Mathf.Clamp(_camera.Padding * factor, 0.25f, 2.5f);
		}
		_camera.FrameTarget();
	}

	private void TryBindCurrentScene()
	{
		Node current = GetTree()?.CurrentScene;
		if (current == null || !GodotObject.IsInstanceValid(current) || !current.IsNodeReady())
		{
			return;
		}

		if (current == _boundScene)
		{
			return;
		}

		BindScene(current);
	}

	private void BindScene(Node scene)
	{
		_boundScene = scene;
		_boundScenePath = scene.SceneFilePath ?? "";
		_studio = scene as RaidenStudio;
		_camera = scene.GetNodeOrNull<FrameCharacterCamera>("Camera3D");
		_sun = scene.GetNodeOrNull<DirectionalLight3D>("Sun");
		_worldEnv = scene.GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
		_charactersRoot = scene.GetNodeOrNull<Node3D>("Characters");

		_spins.Clear();
		Node spinRoot = (Node)_charactersRoot ?? scene;
		foreach (Node node in spinRoot.FindChildren("*", nameof(SpinY), true, false))
		{
			if (node is SpinY spin)
			{
				_spins.Add(spin);
			}
		}

		_toonMaterials.Clear();
		_defaultOutlineWidths.Clear();
		_defaultUseRamp.Clear();
		_defaultUseMetal.Clear();
		if (_charactersRoot != null)
		{
			LookdevSweep.CollectToonMaterials(_charactersRoot, _toonMaterials);
			foreach (ShaderMaterial mat in _toonMaterials)
			{
				_defaultUseRamp[mat] = mat.GetShaderParameter(ShaderParams.UseShadowRamp).AsBool();
				_defaultUseMetal[mat] = mat.GetShaderParameter(ShaderParams.UseMetalMatcap).AsBool();
				if (mat.NextPass is ShaderMaterial hull)
				{
					_defaultOutlineWidths[hull] = hull.GetShaderParameter(ShaderParams.OutlineWidth).AsSingle();
				}
			}
		}

		_compositorEffect = null;
		Compositor compositor = _worldEnv?.Compositor;
		if (compositor?.CompositorEffects != null)
		{
			foreach (CompositorEffect effect in compositor.CompositorEffects)
			{
				if (effect is ToonOutlineCompositorEffect outline)
				{
					_compositorEffect = outline;
					// Reset shared compositor resource to clean production defaults on scene switch.
					_compositorEffect.Enabled = true;
					_compositorEffect.DrawOutlines = true;
					_compositorEffect.DebugMode = ToonOutlineCompositorEffect.OutlineDebugMode.Final;
					break;
				}
			}
		}

		// Capture defaults for Reset
		if (_sun != null)
		{
			_initialSunRotation = _sun.RotationDegrees;
			_initialSunEnergy = _sun.LightEnergy;
		}
		if (_worldEnv?.Environment != null)
		{
			_initialFogEnabled = _worldEnv.Environment.FogEnabled;
			_initialGlowEnabled = _worldEnv.Environment.GlowEnabled;
		}
		if (_spins.Count > 0)
		{
			_initialSpinSpeed = _spins[0].RadiansPerSecond;
			_initialSpinPaused = _spins[0].Paused;
		}
		if (_camera != null)
		{
			_initialCameraTarget = _camera.TargetPath;
			_initialCameraUseFocus = _camera.UseFocus;
			_initialCameraPadding = _camera.Padding;
			_initialCameraHeightBias = _camera.HeightBias;
			_initialCameraFocusHeight = _camera.FocusHeightFraction;
			_initialCameraFocusRadius = _camera.FocusRadius;
			_initialCameraYaw = _camera.YawDegrees;
			_initialCameraPitch = _camera.PitchDegrees;
			_initialCameraOffset = _camera.FocusOffset;
		}

		_hullEnabled = true;
		_rampEnabled = true;
		_metalEnabled = true;
		_debugView = 0;

		RebuildDynamicSections();
		SyncAllControlsToUi();
	}

	private void SwitchScene(string scenePath)
	{
		if (string.IsNullOrEmpty(scenePath) || scenePath == _boundScenePath)
		{
			return;
		}

		Error err = GetTree().ChangeSceneToFile(scenePath);
		if (err != Error.Ok)
		{
			GD.PushError($"SceneSidebar: failed to switch to {scenePath} ({err})");
		}
	}

	private void ApplyMainFraming(MainFraming framing)
	{
		if (_camera == null || !GodotObject.IsInstanceValid(_camera) || _charactersRoot == null)
		{
			return;
		}

		Node target = string.IsNullOrEmpty(framing.TargetChild)
			? _charactersRoot
			: _charactersRoot.GetNodeOrNull(framing.TargetChild);
		if (target == null)
		{
			return;
		}

		if (target is Node3D target3D && !target3D.Visible)
		{
			target3D.Visible = true;
			RefreshCharacterToggleButtons();
		}

		_camera.TargetPath = _camera.GetPathTo(target);
		_camera.UseFocus = framing.UseFocus;
		_camera.FocusHeightFraction = framing.FocusHeight;
		_camera.FocusRadius = framing.FocusRadius;
		_camera.FocusOffset = Vector3.Zero;
		_camera.Padding = framing.Padding;
		_camera.HeightBias = framing.HeightBias;
		_camera.YawDegrees = framing.YawDegrees;
		_camera.PitchDegrees = framing.PitchDegrees;
		_camera.FrameTarget();
	}

	private void ResetCurrentScene()
	{
		if (_boundScene == null || !GodotObject.IsInstanceValid(_boundScene))
		{
			return;
		}

		// Reset shader toggles & debug view first
		SetHullOutlineEnabled(true);
		SetCompositorOutlineEnabled(true);
		SetShadowRampEnabled(true);
		SetMetalMatcapEnabled(true);
		SetDebugView(0);

		if (_worldEnv?.Environment != null)
		{
			_worldEnv.Environment.FogEnabled = _initialFogEnabled;
			_worldEnv.Environment.GlowEnabled = _initialGlowEnabled;
		}

		foreach (SpinY spin in _spins)
		{
			if (GodotObject.IsInstanceValid(spin))
			{
				spin.RadiansPerSecond = _initialSpinSpeed;
			}
		}

		if (_studio != null && GodotObject.IsInstanceValid(_studio))
		{
			_studio.ResetAll();
		}
		else
		{
			if (_sun != null && GodotObject.IsInstanceValid(_sun))
			{
				_sun.RotationDegrees = _initialSunRotation;
				_sun.LightEnergy = _initialSunEnergy;
			}

			if (_charactersRoot != null && GodotObject.IsInstanceValid(_charactersRoot))
			{
				foreach (Node child in _charactersRoot.GetChildren())
				{
					if (child is Node3D character)
					{
						character.Visible = true;
						character.Rotation = Vector3.Zero;
					}
				}
			}

			foreach (SpinY spin in _spins)
			{
				if (GodotObject.IsInstanceValid(spin))
				{
					spin.Paused = _initialSpinPaused;
				}
			}

			if (_camera != null && GodotObject.IsInstanceValid(_camera))
			{
				_camera.TargetPath = _initialCameraTarget;
				_camera.UseFocus = _initialCameraUseFocus;
				_camera.Padding = _initialCameraPadding;
				_camera.HeightBias = _initialCameraHeightBias;
				_camera.FocusHeightFraction = _initialCameraFocusHeight;
				_camera.FocusRadius = _initialCameraFocusRadius;
				_camera.FocusOffset = _initialCameraOffset;
				_camera.YawDegrees = _initialCameraYaw;
				_camera.PitchDegrees = _initialCameraPitch;
				_camera.FrameTarget();
			}
		}

		RefreshCharacterToggleButtons();
		SyncAllControlsToUi();
	}

	private void SetHullOutlineEnabled(bool enabled)
	{
		_hullEnabled = enabled;
		foreach (var (hull, defaultWidth) in _defaultOutlineWidths)
		{
			if (hull != null && GodotObject.IsInstanceValid(hull))
			{
				hull.SetShaderParameter(ShaderParams.OutlineWidth, enabled ? defaultWidth : 0f);
			}
		}
	}

	private void SetCompositorOutlineEnabled(bool enabled)
	{
		if (_compositorEffect != null && GodotObject.IsInstanceValid(_compositorEffect))
		{
			_compositorEffect.DrawOutlines = enabled;
		}
	}

	private void SetShadowRampEnabled(bool enabled)
	{
		_rampEnabled = enabled;
		foreach (var (mat, defaultUse) in _defaultUseRamp)
		{
			if (mat != null && GodotObject.IsInstanceValid(mat))
			{
				mat.SetShaderParameter(ShaderParams.UseShadowRamp, enabled && defaultUse);
			}
		}
	}

	private void SetMetalMatcapEnabled(bool enabled)
	{
		_metalEnabled = enabled;
		foreach (var (mat, defaultUse) in _defaultUseMetal)
		{
			if (mat != null && GodotObject.IsInstanceValid(mat))
			{
				mat.SetShaderParameter(ShaderParams.UseMetalMatcap, enabled && defaultUse);
			}
		}
	}

	private void SetDebugView(int viewIndex)
	{
		_debugView = viewIndex;
		if (_studio != null) _studio.DiagnosticView = viewIndex != 0;
		foreach (ShaderMaterial mat in _toonMaterials)
		{
			if (mat != null && GodotObject.IsInstanceValid(mat))
			{
				mat.SetShaderParameter(ShaderParams.DebugView, viewIndex);
				if (mat.NextPass is ShaderMaterial hull)
					hull.SetShaderParameter(ShaderParams.DebugView, viewIndex);
			}
		}
	}

	private void SetSidebarOpen(bool open)
	{
		_sidebarOpen = open;
		_panel.Visible = open;
		_openButton.Visible = !open;
	}

	private static void ToggleFullscreen()
	{
		DisplayServer.WindowMode current = DisplayServer.WindowGetMode();
		DisplayServer.WindowSetMode(current == DisplayServer.WindowMode.Fullscreen
			? DisplayServer.WindowMode.Windowed
			: DisplayServer.WindowMode.Fullscreen);
	}

	private void BuildStyles()
	{
		_panelStyle = new StyleBoxFlat
		{
			BgColor = new Color(0.07f, 0.08f, 0.12f, 0.88f),
			BorderColor = new Color(0.68f, 0.58f, 0.94f, 0.30f),
			BorderWidthRight = 1,
			ContentMarginLeft = 12,
			ContentMarginRight = 12,
			ContentMarginTop = 12,
			ContentMarginBottom = 12,
		};

		_sectionBg = new StyleBoxFlat
		{
			BgColor = new Color(0.11f, 0.13f, 0.19f, 0.65f),
			BorderColor = new Color(0.45f, 0.48f, 0.64f, 0.22f),
			BorderWidthLeft = 1,
			BorderWidthTop = 1,
			BorderWidthRight = 1,
			BorderWidthBottom = 1,
			CornerRadiusTopLeft = 6,
			CornerRadiusTopRight = 6,
			CornerRadiusBottomLeft = 6,
			CornerRadiusBottomRight = 6,
			ContentMarginLeft = 10,
			ContentMarginRight = 10,
			ContentMarginTop = 8,
			ContentMarginBottom = 10,
		};

		_buttonNormal = CreateButtonStyle(
			new Color(0.15f, 0.17f, 0.25f, 0.90f),
			new Color(0.40f, 0.44f, 0.60f, 0.35f));
		_buttonHover = CreateButtonStyle(
			new Color(0.22f, 0.25f, 0.37f, 0.96f),
			new Color(0.66f, 0.56f, 0.96f, 0.68f));
		_buttonActive = CreateButtonStyle(
			new Color(0.36f, 0.28f, 0.64f, 0.96f),
			new Color(0.84f, 0.74f, 1.00f, 0.92f));

		_floatingButtonNormal = CreateButtonStyle(
			new Color(0.08f, 0.09f, 0.14f, 0.86f),
			new Color(0.68f, 0.58f, 0.94f, 0.50f),
			radius: 6, padX: 12, padY: 7);
		_floatingButtonHover = CreateButtonStyle(
			new Color(0.18f, 0.20f, 0.31f, 0.94f),
			new Color(0.82f, 0.72f, 1.00f, 0.85f),
			radius: 6, padX: 12, padY: 7);
	}

	private static StyleBoxFlat CreateButtonStyle(Color bg, Color border, int radius = 5, int padX = 8, int padY = 5)
	{
		return new StyleBoxFlat
		{
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = 1,
			BorderWidthTop = 1,
			BorderWidthRight = 1,
			BorderWidthBottom = 1,
			CornerRadiusTopLeft = radius,
			CornerRadiusTopRight = radius,
			CornerRadiusBottomLeft = radius,
			CornerRadiusBottomRight = radius,
			ContentMarginLeft = padX,
			ContentMarginRight = padX,
			ContentMarginTop = padY,
			ContentMarginBottom = padY,
		};
	}

	private void ApplyButtonStyle(Button button, bool active = false)
	{
		button.FocusMode = Control.FocusModeEnum.None;
		button.AddThemeStyleboxOverride("normal", active ? _buttonActive : _buttonNormal);
		button.AddThemeStyleboxOverride("hover", active ? _buttonActive : _buttonHover);
		button.AddThemeStyleboxOverride("pressed", _buttonActive);
		button.AddThemeColorOverride("font_color", active ? Colors.White : new Color(0.90f, 0.92f, 0.97f));
		button.AddThemeColorOverride("font_hover_color", Colors.White);
		button.AddThemeColorOverride("font_pressed_color", Colors.White);
		button.AddThemeFontSizeOverride("font_size", 12);
	}

	private void BuildUi()
	{
		// Floating button when sidebar is collapsed
		_openButton = new Button
		{
			Text = "☰  Menu",
			Position = new Vector2(12, 12),
			FocusMode = Control.FocusModeEnum.None,
			MouseFilter = Control.MouseFilterEnum.Stop,
		};
		_openButton.AddThemeStyleboxOverride("normal", _floatingButtonNormal);
		_openButton.AddThemeStyleboxOverride("hover", _floatingButtonHover);
		_openButton.AddThemeStyleboxOverride("pressed", _buttonActive);
		_openButton.AddThemeColorOverride("font_color", new Color(0.94f, 0.95f, 1f));
		_openButton.AddThemeFontSizeOverride("font_size", 13);
		_openButton.Pressed += () => SetSidebarOpen(true);
		AddChild(_openButton);

		// Main sidebar panel (docked left, full height)
		_panel = new PanelContainer
		{
			AnchorLeft = 0f,
			AnchorTop = 0f,
			AnchorRight = 0f,
			AnchorBottom = 1f,
			OffsetLeft = 0f,
			OffsetTop = 0f,
			OffsetRight = SidebarWidth,
			OffsetBottom = 0f,
			MouseFilter = Control.MouseFilterEnum.Stop,
		};
		_panel.AddThemeStyleboxOverride("panel", _panelStyle);
		AddChild(_panel);

		var rootVBox = new VBoxContainer();
		rootVBox.AddThemeConstantOverride("separation", 8);
		_panel.AddChild(rootVBox);

		// Header
		var header = new HBoxContainer();
		header.AddThemeConstantOverride("separation", 6);
		rootVBox.AddChild(header);

		var titleBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		titleBox.AddThemeConstantOverride("separation", 0);
		header.AddChild(titleBox);

		var title = new Label { Text = "Genshin-like Shader" };
		title.AddThemeFontSizeOverride("font_size", 15);
		title.AddThemeColorOverride("font_color", new Color(0.95f, 0.94f, 1.0f));
		titleBox.AddChild(title);

		var subtitle = new Label { Text = "Controle de Cenas & Lookdev" };
		subtitle.AddThemeFontSizeOverride("font_size", 11);
		subtitle.AddThemeColorOverride("font_color", new Color(0.68f, 0.72f, 0.84f));
		titleBox.AddChild(subtitle);

		var fullscreenBtn = new Button { Text = "F11", TooltipText = "Tela cheia (F11)" };
		ApplyButtonStyle(fullscreenBtn);
		fullscreenBtn.CustomMinimumSize = new Vector2(32, 28);
		fullscreenBtn.Pressed += ToggleFullscreen;
		header.AddChild(fullscreenBtn);

		var closeBtn = new Button { Text = "✕", TooltipText = "Ocultar menu (Tab)" };
		ApplyButtonStyle(closeBtn);
		closeBtn.CustomMinimumSize = new Vector2(28, 28);
		closeBtn.Pressed += () => SetSidebarOpen(false);
		header.AddChild(closeBtn);

		// Scrollable content area
		var scroll = new ScrollContainer
		{
			SizeFlagsVertical = Control.SizeFlags.ExpandFill,
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
		};
		rootVBox.AddChild(scroll);

		var content = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		content.AddThemeConstantOverride("separation", 8);
		scroll.AddChild(content);

		// 1. Scenes section
		VBoxContainer scenesBody = AddSection(content, "CENAS");
		foreach (SceneEntry entry in Scenes)
		{
			var btn = new Button
			{
				Text = entry.Label,
				Alignment = HorizontalAlignment.Left,
				SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			};
			ApplyButtonStyle(btn);
			string targetPath = entry.Path;
			btn.Pressed += () => SwitchScene(targetPath);
			scenesBody.AddChild(btn);
			_sceneButtons.Add((targetPath, btn));
		}

		// 2. Camera / Views section
		VBoxContainer camBody = AddSection(content, "CÂMERA & ENQUADRAMENTO");
		_cameraGrid = new GridContainer { Columns = 2 };
		_cameraGrid.AddThemeConstantOverride("h_separation", 6);
		_cameraGrid.AddThemeConstantOverride("v_separation", 6);
		camBody.AddChild(_cameraGrid);

		var resetBtn = new Button
		{
			Text = "Resetar Câmera e Luz (R)",
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
		};
		ApplyButtonStyle(resetBtn);
		resetBtn.Pressed += ResetCurrentScene;
		camBody.AddChild(resetBtn);

		// 3. Lighting & Atmosphere section
		VBoxContainer lightBody = AddSection(content, "ILUMINAÇÃO & AMBIENTE");
		(_sunYawSlider, _sunYawValue) = AddSliderRow(lightBody, "Sol — Azimute", -180f, 180f, 1f, value =>
		{
			if (_syncingUi || _sun == null || !GodotObject.IsInstanceValid(_sun)) return;
			Vector3 rot = _sun.RotationDegrees;
			rot.Y = (float)value;
			_sun.RotationDegrees = rot;
			_sunYawValue.Text = $"{value:0}°";
		});

		(_sunPitchSlider, _sunPitchValue) = AddSliderRow(lightBody, "Sol — Elevação", 3f, 85f, 1f, value =>
		{
			if (_syncingUi || _sun == null || !GodotObject.IsInstanceValid(_sun)) return;
			Vector3 rot = _sun.RotationDegrees;
			rot.X = -(float)value;
			_sun.RotationDegrees = rot;
			_sunPitchValue.Text = $"{value:0}°";
		});

		(_sunEnergySlider, _sunEnergyValue) = AddSliderRow(lightBody, "Energia do Sol", 0f, 1.5f, 0.01f, value =>
		{
			if (_syncingUi || _sun == null || !GodotObject.IsInstanceValid(_sun)) return;
			_sun.LightEnergy = (float)value;
			_sunEnergyValue.Text = $"{value:0.00}";
		});

		_timeControls = new VBoxContainer();
		lightBody.AddChild(_timeControls);
		(_faceYawSlider, _faceYawValue) = AddSliderRow(_timeControls, "Sol relativo ao rosto", -180f, 180f, 1f, value =>
		{
			if (_syncingUi || _studio == null || _sun == null) return;
			Vector3 rot = _sun.RotationDegrees;
			rot.Y = WrapAngle(_studio.HeadYaw + (float)value);
			_sun.RotationDegrees = rot;
		});
		_faceYawSlider.Name = "FaceSunYaw";
		(_hourSlider, _hourValue) = AddSliderRow(_timeControls, "Hora do dia", 0f, 24f, 0.05f, value =>
		{
			if (!_syncingUi) _studio?.SetHour((float)value);
		});
		_cycleToggle = AddToggleRow(_timeControls, "Ciclo dia/noite (Y)", pressed =>
		{
			if (!_syncingUi && _studio != null) _studio.Cycling = pressed;
		});
		_interiorToggle = AddToggleRow(_timeControls, "Interior (I)", pressed =>
		{
			if (!_syncingUi) _studio?.SetInterior(pressed);
		});
		_lampToggle = AddToggleRow(_timeControls, "Lanterna (U)", pressed =>
		{
			if (!_syncingUi) _studio?.SetLamp(pressed);
		});
		(_distanceSlider, _distanceValue) = AddSliderRow(_timeControls, "Distância lateral", 0.85f, 4f, 0.05f, value =>
		{
			if (!_syncingUi) _studio?.SetLampDistance((float)value);
		});
		_localShadowsToggle = AddToggleRow(_timeControls, "Sombras locais (S)", pressed =>
		{
			if (!_syncingUi) _studio?.SetLocalShadows(pressed);
		});
		_groundContactToggle = AddToggleRow(_timeControls, "Contato dos pés (A)", pressed =>
		{
			if (!_syncingUi) _studio?.SetGroundContact(pressed);
		});
		_sunsetToggle = AddToggleRow(_timeControls, "Pôr do Sol (E)", pressed =>
		{
			if (_syncingUi || _studio == null || !GodotObject.IsInstanceValid(_studio)) return;
			_studio.SetSunsetMode(pressed);
			SyncLiveStateToUi();
		});

		_fogToggle = AddToggleRow(lightBody, "Neblina (Fog)", pressed =>
		{
			if (_syncingUi || _worldEnv?.Environment == null) return;
			_worldEnv.Environment.FogEnabled = pressed;
		});

		_glowToggle = AddToggleRow(lightBody, "Bloom / Glow", pressed =>
		{
			if (_syncingUi || _worldEnv?.Environment == null) return;
			_worldEnv.Environment.GlowEnabled = pressed;
		});

		// 4. Characters & Turntable section
		VBoxContainer charBody = AddSection(content, "PERSONAGENS & ROTAÇÃO");
		_spinToggle = AddToggleRow(charBody, "Girar Personagens (Espaço)", pressed =>
		{
			if (_syncingUi) return;
			foreach (SpinY spin in _spins)
			{
				if (GodotObject.IsInstanceValid(spin))
				{
					spin.Paused = !pressed;
				}
			}
		});

		(_spinSpeedSlider, _spinSpeedValue) = AddSliderRow(charBody, "Velocidade", 0f, 1.5f, 0.05f, value =>
		{
			if (_syncingUi) return;
			foreach (SpinY spin in _spins)
			{
				if (GodotObject.IsInstanceValid(spin))
				{
					spin.RadiansPerSecond = (float)value;
				}
			}
			_spinSpeedValue.Text = $"{value:0.00} rad/s";
		});

		_characterToggleSection = new VBoxContainer();
		_characterToggleSection.AddThemeConstantOverride("separation", 4);
		charBody.AddChild(_characterToggleSection);

		var visLabel = new Label { Text = "Visibilidade na Cena" };
		visLabel.AddThemeFontSizeOverride("font_size", 11);
		visLabel.AddThemeColorOverride("font_color", new Color(0.75f, 0.78f, 0.88f));
		_characterToggleSection.AddChild(visLabel);

		_characterToggleRow = new HBoxContainer();
		_characterToggleRow.AddThemeConstantOverride("separation", 6);
		_characterToggleSection.AddChild(_characterToggleRow);

		// 5. Shader & Lookdev section
		VBoxContainer shaderBody = AddSection(content, "SHADER & LOOKDEV");

		_lightingModeBox = new VBoxContainer();
		_lightingModeBox.AddThemeConstantOverride("separation", 4);
		shaderBody.AddChild(_lightingModeBox);

		_eyeParallaxToggle = AddToggleRow(_lightingModeBox, "P4.4 · Paralaxe dos olhos (.)", pressed =>
		{
			if (!_syncingUi) _studio?.SetEyeParallax(pressed);
		});
		_angularFaceToggle = AddToggleRow(_lightingModeBox, "P4.3.3 · Sombra angular (,)", pressed =>
		{
			if (!_syncingUi) _studio?.SetAngularFaceShadow(pressed);
		});
		_smoothCheeksToggle = AddToggleRow(_lightingModeBox, "P4.3.2 · Bochechas e nariz (W)", pressed =>
		{
			if (!_syncingUi) _studio?.SetSmoothCheeks(pressed);
		});
		_faceBandsToggle = AddToggleRow(_lightingModeBox, "P4.3.1 · Sombra facial (Z)", pressed =>
		{
			if (!_syncingUi) _studio?.SetFaceBands(pressed);
		});
		_bounceToggle = AddToggleRow(_lightingModeBox, "P4.3 · Luz indireta (Q)", pressed =>
		{
			if (!_syncingUi && _studio != null) _studio.BounceEnabled = pressed;
		});
		(_bounceSlider, _bounceValue) = AddSliderRow(_lightingModeBox, "Intensidade indireta", 0f, 2f, 0.05f, value =>
		{
			if (!_syncingUi) _studio?.SetBounceStrength((float)value);
		});
		_gradeToggle = AddToggleRow(_lightingModeBox, "P4.1 · Cor da cena (G)", pressed =>
		{
			if (!_syncingUi && _studio != null) _studio.GradeEnabled = pressed;
		});
		(_gradeSlider, _gradeValue) = AddSliderRow(_lightingModeBox, "Intensidade da cor", 0f, 1f, 0.05f, value =>
		{
			if (!_syncingUi) _studio?.SetGradeStrength((float)value);
		});

		var modeLabel = new Label { Text = "Pipeline Raiden (D L F H O C B V N M J P)" };
		modeLabel.AddThemeFontSizeOverride("font_size", 11);
		modeLabel.AddThemeColorOverride("font_color", new Color(0.75f, 0.78f, 0.88f));
		_lightingModeBox.AddChild(modeLabel);

		var modeRow = new GridContainer { Columns = 2 };
		modeRow.AddThemeConstantOverride("h_separation", 6);
		_lightingModeBox.AddChild(modeRow);

		foreach ((int version, string label) in new[] { (0, "P0 Base"), (1, "P1 Detalhes"), (2, "P2 Cena"), (3, "P3.1 Rosto"), (4, "P3.2 Cabelo"), (5, "P3.3 Roupa"), (6, "P3.4 Contorno"), (7, "P3.5 Brilho"), (8, "P3.6 Sombra"), (9, "P3.7 Relevo"), (10, "P3.8 Tecido"), (11, "P3.9 Reflexos"), (12, "P4.0 Ambiente") })
		{
			var btn = new Button
			{
				Text = label,
				SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			};
			ApplyButtonStyle(btn);
			int capturedVersion = version;
			btn.Pressed += () =>
			{
				if (_studio != null && GodotObject.IsInstanceValid(_studio))
				{
					_studio.SetLightingVersion(capturedVersion);
					UpdateLightingModeButtons();
				}
			};
			modeRow.AddChild(btn);
			_lightingModeButtons[version] = btn;
		}
		var cover = new Button { Text = "Cobertura (T)" };
		ApplyButtonStyle(cover);
		cover.Pressed += () => _studio?.CycleCover();
		_lightingModeBox.AddChild(cover);

		(_clothShadowSlider, _clothShadowValue) = AddSliderRow(_lightingModeBox,
			"Sombra da roupa", 0f, 2f, 0.05f, value =>
			{
				if (!_syncingUi) _studio?.SetClothShadowStrength((float)value);
			});

		_hullOutlineToggle = AddToggleRow(shaderBody, "Contorno Hull (3D)", pressed =>
		{
			if (_syncingUi) return;
			SetHullOutlineEnabled(pressed);
		});

		_compOutlineToggle = AddToggleRow(shaderBody, "Contorno Compositor", pressed =>
		{
			if (_syncingUi) return;
			SetCompositorOutlineEnabled(pressed);
		});

		_rampToggle = AddToggleRow(shaderBody, "Shadow Ramp", pressed =>
		{
			if (_syncingUi) return;
			SetShadowRampEnabled(pressed);
		});

		_metalToggle = AddToggleRow(shaderBody, "Metal Matcap", pressed =>
		{
			if (_syncingUi) return;
			SetMetalMatcapEnabled(pressed);
		});

		var dbgLabel = new Label { Text = "Modo de Visualização" };
		dbgLabel.AddThemeFontSizeOverride("font_size", 11);
		dbgLabel.AddThemeColorOverride("font_color", new Color(0.75f, 0.78f, 0.88f));
		shaderBody.AddChild(dbgLabel);

		_debugViewOption = new OptionButton
		{
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			FocusMode = Control.FocusModeEnum.None,
		};
		_debugViewOption.AddThemeStyleboxOverride("normal", _buttonNormal);
		_debugViewOption.AddThemeStyleboxOverride("hover", _buttonHover);
		_debugViewOption.AddThemeStyleboxOverride("pressed", _buttonActive);
		_debugViewOption.AddThemeFontSizeOverride("font_size", 12);
		foreach ((string label, int value) in DebugViews)
		{
			_debugViewOption.AddItem(label, value);
		}
		_debugViewOption.ItemSelected += index =>
		{
			if (_syncingUi) return;
			int id = _debugViewOption.GetItemId((int)index);
			SetDebugView(id);
		};
		shaderBody.AddChild(_debugViewOption);

		// Footer hints
		var footer = new Label
		{
			Text = "Arrastar: Orbitar  •  Scroll: Zoom  •  Setas: Sol\nEspaço: Girar  •  R: Reset  •  Tab: Menu",
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.Word,
		};
		footer.AddThemeFontSizeOverride("font_size", 10);
		footer.AddThemeColorOverride("font_color", new Color(0.58f, 0.62f, 0.74f));
		rootVBox.AddChild(footer);
	}

	private VBoxContainer AddSection(VBoxContainer parent, string titleText)
	{
		var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		panel.AddThemeStyleboxOverride("panel", _sectionBg);
		parent.AddChild(panel);

		var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		box.AddThemeConstantOverride("separation", 6);
		panel.AddChild(box);

		var label = new Label { Text = titleText };
		label.AddThemeFontSizeOverride("font_size", 11);
		label.AddThemeColorOverride("font_color", new Color(0.78f, 0.71f, 0.98f));
		box.AddChild(label);

		return box;
	}

	private (HSlider Slider, Label ValueLabel) AddSliderRow(
		VBoxContainer parent,
		string title,
		float min,
		float max,
		float step,
		Action<double> onChanged)
	{
		var wrapper = new VBoxContainer();
		wrapper.AddThemeConstantOverride("separation", 2);
		parent.AddChild(wrapper);

		var header = new HBoxContainer();
		wrapper.AddChild(header);

		var nameLabel = new Label
		{
			Text = title,
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
		};
		nameLabel.AddThemeFontSizeOverride("font_size", 12);
		nameLabel.AddThemeColorOverride("font_color", new Color(0.88f, 0.90f, 0.96f));
		header.AddChild(nameLabel);

		var valueLabel = new Label { Text = "" };
		valueLabel.AddThemeFontSizeOverride("font_size", 11);
		valueLabel.AddThemeColorOverride("font_color", new Color(0.76f, 0.72f, 0.96f));
		header.AddChild(valueLabel);

		var slider = new HSlider
		{
			MinValue = min,
			MaxValue = max,
			Step = step,
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			FocusMode = Control.FocusModeEnum.None,
		};
		slider.ValueChanged += value => onChanged(value);
		wrapper.AddChild(slider);

		return (slider, valueLabel);
	}

	private CheckButton AddToggleRow(VBoxContainer parent, string label, Action<bool> onToggled)
	{
		var toggle = new CheckButton
		{
			Text = label,
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			FocusMode = Control.FocusModeEnum.None,
		};
		toggle.AddThemeFontSizeOverride("font_size", 12);
		toggle.AddThemeColorOverride("font_color", new Color(0.88f, 0.90f, 0.96f));
		toggle.Toggled += pressed => onToggled(pressed);
		parent.AddChild(toggle);
		return toggle;
	}

	private void RebuildDynamicSections()
	{
		// Highlight active scene button
		foreach (var (path, button) in _sceneButtons)
		{
			ApplyButtonStyle(button, active: path == _boundScenePath);
		}

		// Rebuild camera preset buttons
		foreach (Node child in _cameraGrid.GetChildren())
		{
			child.QueueFree();
		}

		if (_studio != null)
		{
			string[] labels = _boundScenePath.Contains("outdoor", StringComparison.OrdinalIgnoreCase)
				? OutdoorViewLabels
				: StudioViewLabels;
			for (int i = 0; i < labels.Length; i++)
			{
				int index = i;
				var btn = new Button
				{
					Text = labels[i],
					SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
					ClipText = true,
				};
				ApplyButtonStyle(btn);
				btn.AddThemeFontSizeOverride("font_size", 11);
				btn.Pressed += () =>
				{
					if (_studio != null && GodotObject.IsInstanceValid(_studio))
					{
						_studio.SelectView(index);
						SyncLiveStateToUi();
					}
				};
				_cameraGrid.AddChild(btn);
			}
		}
		else if (_boundScenePath == "res://scenes/main.tscn")
		{
			foreach (MainFraming framing in MainFramings)
			{
				MainFraming captured = framing;
				var btn = new Button
				{
					Text = framing.Label,
					SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
					ClipText = true,
				};
				ApplyButtonStyle(btn);
				btn.AddThemeFontSizeOverride("font_size", 11);
				btn.Pressed += () => ApplyMainFraming(captured);
				_cameraGrid.AddChild(btn);
			}
		}

		// Rebuild per-character visibility toggles (when there are multiple characters)
		foreach (Node child in _characterToggleRow.GetChildren())
		{
			child.QueueFree();
		}

		var characters = new List<Node3D>();
		if (_charactersRoot != null)
		{
			foreach (Node child in _charactersRoot.GetChildren())
			{
				if (child is Node3D char3D)
				{
					characters.Add(char3D);
				}
			}
		}

		_characterToggleSection.Visible = characters.Count > 1;
		foreach (Node3D character in characters)
		{
			Node3D captured = character;
			string displayName = character.Name.ToString().Replace("Shogun", "");
			var btn = new Button
			{
				Text = displayName,
				SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			};
			ApplyButtonStyle(btn, active: character.Visible);
			btn.Pressed += () =>
			{
				if (!GodotObject.IsInstanceValid(captured)) return;
				captured.Visible = !captured.Visible;
				RefreshCharacterToggleButtons();
			};
			_characterToggleRow.AddChild(btn);
		}

		// Studio-only controls
		_timeControls.Visible = _studio != null;
		_lightingModeBox.Visible = _studio != null;
		_fogToggle.Visible = _worldEnv?.Environment != null && _boundScenePath != "res://scenes/raiden_studio.tscn";
		_glowToggle.Visible = _worldEnv?.Environment != null;
		_compOutlineToggle.Visible = _compositorEffect != null;
	}

	private void RefreshCharacterToggleButtons()
	{
		if (_charactersRoot == null || !GodotObject.IsInstanceValid(_charactersRoot))
		{
			return;
		}

		int idx = 0;
		var buttons = _characterToggleRow.GetChildren();
		foreach (Node child in _charactersRoot.GetChildren())
		{
			if (child is Node3D character && idx < buttons.Count && buttons[idx] is Button btn)
			{
				ApplyButtonStyle(btn, active: character.Visible);
				idx++;
			}
		}
	}

	private void SyncAllControlsToUi()
	{
		_syncingUi = true;
		try
		{
			if (_spins.Count > 0 && GodotObject.IsInstanceValid(_spins[0]))
			{
				_spinSpeedSlider.Value = _spins[0].RadiansPerSecond;
				_spinSpeedValue.Text = $"{_spins[0].RadiansPerSecond:0.00} rad/s";
			}

			_hullOutlineToggle.ButtonPressed = _hullEnabled;
			_compOutlineToggle.ButtonPressed = _compositorEffect?.DrawOutlines ?? false;
			_rampToggle.ButtonPressed = _rampEnabled;
			_metalToggle.ButtonPressed = _metalEnabled;
			_debugViewOption.Select(0);
		}
		finally
		{
			_syncingUi = false;
		}

		SyncLiveStateToUi();
	}

	private void SyncLiveStateToUi()
	{
		_syncingUi = true;
		try
		{
			if (_sun != null && GodotObject.IsInstanceValid(_sun))
			{
				float yaw = WrapAngle(_sun.RotationDegrees.Y);
				float pitch = Mathf.Clamp(-_sun.RotationDegrees.X, 3f, 85f);
				if (Mathf.Abs((float)_sunYawSlider.Value - yaw) > 0.5f)
				{
					_sunYawSlider.Value = yaw;
				}
				_sunYawValue.Text = $"{yaw:0}°";
				if (_studio != null && GodotObject.IsInstanceValid(_studio))
				{
					float relative = WrapAngle(yaw - _studio.HeadYaw);
					_faceYawSlider.SetValueNoSignal(relative);
					_faceYawValue.Text = $"{relative:0}°";
				}

				if (Mathf.Abs((float)_sunPitchSlider.Value - pitch) > 0.5f)
				{
					_sunPitchSlider.Value = pitch;
				}
				_sunPitchValue.Text = $"{pitch:0}°";

				if (Mathf.Abs((float)_sunEnergySlider.Value - _sun.LightEnergy) > 0.005f)
				{
					_sunEnergySlider.Value = _sun.LightEnergy;
				}
				_sunEnergyValue.Text = $"{_sun.LightEnergy:0.00}";
			}

			if (_studio != null && GodotObject.IsInstanceValid(_studio))
			{
				int minutes = Mathf.RoundToInt(_studio.Hour * 60) % 1440;
				_hourSlider.Value = _studio.Hour;
				_hourValue.Text = $"{minutes / 60:00}:{minutes % 60:00}";
				_cycleToggle.ButtonPressed = _studio.Cycling;
				_interiorToggle.ButtonPressed = _studio.Inside;
				_lampToggle.ButtonPressed = _studio.LampOn;
				_localShadowsToggle.ButtonPressed = _studio.LocalShadows;
				_groundContactToggle.ButtonPressed = _studio.GroundContact;
				_distanceSlider.Value = _studio.LampDistance;
				_distanceSlider.Editable = _studio.LampOn;
				_distanceValue.Text = $"{_studio.LampDistance:0.00} m";
				if (_sunsetToggle.ButtonPressed != _studio.IsSunset)
				{
					_sunsetToggle.ButtonPressed = _studio.IsSunset;
				}
				_faceBandsToggle.ButtonPressed = _studio.FaceBands;
				_faceBandsToggle.Disabled = _studio.LightingVersion < 9;
				_smoothCheeksToggle.Disabled = !_studio.FaceBands || _faceBandsToggle.Disabled;
				_smoothCheeksToggle.ButtonPressed = !_smoothCheeksToggle.Disabled && _studio.SmoothCheeks;
				_angularFaceToggle.Disabled = !_smoothCheeksToggle.ButtonPressed;
				_angularFaceToggle.ButtonPressed = !_angularFaceToggle.Disabled && _studio.AngularFaceShadow;
				_eyeParallaxToggle.Disabled = _studio.LightingVersion < 1;
				_eyeParallaxToggle.ButtonPressed = !_eyeParallaxToggle.Disabled && _studio.EyeParallax;
				_bounceToggle.ButtonPressed = _studio.BounceEnabled;
				_bounceSlider.Editable = _studio.BounceEnabled;
				_bounceSlider.Value = _studio.BounceStrength;
				_bounceValue.Text = _studio.BounceEnabled ? $"{_studio.BounceStrength * 100:0}%" : "Off";
				_gradeToggle.ButtonPressed = _studio.GradeEnabled;
				_gradeToggle.Disabled = _studio.DiagnosticView;
				_gradeSlider.Editable = _studio.GradeEnabled && !_studio.DiagnosticView;
				_gradeSlider.Value = _studio.GradeStrength;
				_gradeValue.Text = _gradeSlider.Editable ? $"{_studio.GradeStrength * 100:0}%" : "Off";
				_clothShadowSlider.Editable = _studio.ClothShadowEnabled;
				_clothShadowSlider.Value = _studio.ClothShadowStrength;
				_clothShadowValue.Text = _studio.ClothShadowEnabled ? $"{_studio.ClothShadowStrength:0.00}×" : "Off";
				UpdateLightingModeButtons();
			}

			if (_worldEnv?.Environment != null)
			{
				if (_fogToggle.ButtonPressed != _worldEnv.Environment.FogEnabled)
				{
					_fogToggle.ButtonPressed = _worldEnv.Environment.FogEnabled;
				}
				if (_glowToggle.ButtonPressed != _worldEnv.Environment.GlowEnabled)
				{
					_glowToggle.ButtonPressed = _worldEnv.Environment.GlowEnabled;
				}
			}

			if (_spins.Count > 0 && GodotObject.IsInstanceValid(_spins[0]))
			{
				bool spinning = !_spins[0].Paused;
				if (_spinToggle.ButtonPressed != spinning)
				{
					_spinToggle.ButtonPressed = spinning;
				}
			}
		}
		finally
		{
			_syncingUi = false;
		}
	}

	private void UpdateLightingModeButtons()
	{
		if (_studio == null || !GodotObject.IsInstanceValid(_studio))
		{
			return;
		}

		int current = _studio.LightingVersion;
		foreach (var (version, button) in _lightingModeButtons)
		{
			ApplyButtonStyle(button, active: version == current);
		}
	}

	private static float WrapAngle(float degrees)
	{
		float wrapped = Mathf.PosMod(degrees + 180f, 360f) - 180f;
		return wrapped;
	}
}
