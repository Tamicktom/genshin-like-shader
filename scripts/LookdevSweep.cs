//* Libraries imports
using System;
using System.Collections.Generic;
using Godot;

//* Local imports
//* ...

/// <summary>
/// Data-driven lookdev capture: every framing × every shader variant.
/// Run with <c>-- --lookdev</c>; optional <c>--lookdev-variants=flat,ramp</c> and
/// <c>--lookdev-framings=raiden_bust,ayaka_full</c> filter the grid.
/// Writes <c>screenshots/lookdev/{framing}_{variant}.png</c>, then quits.
/// </summary>
public partial class LookdevSweep : Node
{
	[Export]
	public NodePath CharactersPath { get; set; } = new NodePath("../Characters");

	[Export]
	public NodePath CameraPath { get; set; } = new NodePath("../Camera3D");

	[Export]
	public NodePath SunPath { get; set; } = new NodePath("../Sun");

	[Export]
	public NodePath EnvironmentPath { get; set; } = new NodePath("../WorldEnvironment");

	[Export]
	public NodePath GroundPath { get; set; } = new NodePath("../Ground");

	[Export]
	public int SettleFrames { get; set; } = 10;

	internal readonly record struct Framing(
		string Name,
		string Target,
		bool UseFocus,
		float FocusHeightFraction,
		float FocusRadius,
		float Padding,
		float YawDegrees,
		float PitchDegrees,
		float SunYawDegrees = float.NaN,
		float SunPitchDegrees = -25.0f,
		Vector3 FocusOffset = default,
		int Cover = 0);

	/// <summary>
	/// Shader params go to every toon material (prefix "outline:" = its NextPass hull). Scene keys are "sun:prop",
	/// "env:prop", "sky:prop" (ProceduralSkyMaterial), "ground:prop" (ground
	/// ShaderMaterial, e.g. "ground:shader_parameter/albedo_color") or "comp:Prop"
	/// (ToonOutlineCompositorEffect: C# exports keep PascalCase, e.g. "comp:UseCharacterMask"; the built-in toggle is "comp:enabled").
	/// </summary>
	private readonly record struct LookVariant(
		string Name,
		Dictionary<string, Godot.Variant> Params,
		Dictionary<string, Godot.Variant> Scene = null,
		float? Hour = null, bool Inside = false, bool? Lamp = null, float Distance = 1.15f, float Grade = 1f,
		bool Shadows = true, bool Contact = true, float Bounce = 1f);

	private static Dictionary<string, Godot.Variant> LegacyScene() => new()
	{
		["sun:light_energy"] = 0.3f,
		["env:tonemap_mode"] = (int)Godot.Environment.ToneMapper.Filmic,
		["env:glow_enabled"] = false,
		["env:fog_light_color"] = new Color(0.72f, 0.7f, 0.86f),
		["env:fog_sky_affect"] = 1.0f,
		["env:ambient_light_color"] = new Color(0.82f, 0.84f, 0.92f),
		["sky:sky_top_color"] = new Color(0.45f, 0.58f, 0.92f),
		["sky:sky_horizon_color"] = new Color(0.84f, 0.78f, 0.92f),
		["sky:ground_horizon_color"] = new Color(0.72f, 0.68f, 0.8f),
		["sky:ground_bottom_color"] = new Color(0.22f, 0.2f, 0.3f),
		["ground:shader_parameter/albedo_color"] = new Color(0.58f, 0.54f, 0.64f),
		["ground:shader_parameter/shadow_color"] = new Color(0.48f, 0.44f, 0.62f),
	};

	/// <summary>Linear tonemap, no fog/saturation — for debug palettes.</summary>
	private static Dictionary<string, Godot.Variant> Neutral() => new()
	{
		["env:tonemap_mode"] = (int)Godot.Environment.ToneMapper.Linear,
		["env:fog_enabled"] = false,
		["env:adjustment_saturation"] = 1.0f,
		["env:glow_enabled"] = false,
		["comp:enabled"] = false,
	};

	private static Dictionary<string, Godot.Variant> Albedo(bool neckBlend = true)
	{
		Dictionary<string, Godot.Variant> parameters = new()
		{
			[ShaderParams.LightIntensity] = 0.0f,
			[ShaderParams.AmbientStrength] = 1.0f,
			[ShaderParams.AmbientColor] = Colors.White,
			[ShaderParams.HeadShadowStrength] = 0f,
			[ShaderParams.UseSceneLighting] = false,
			[ShaderParams.UseFaceLight] = false,
			[ShaderParams.DetailMode] = 0,
			[ShaderParams.UseHairLight] = false,
			[ShaderParams.UseOutfitAo] = false,
			[ShaderParams.UseClothShadow] = false,
			[ShaderParams.SurfaceFinish] = (int)SurfaceFinish.Off,
			[ShaderParams.RefinedReflections] = false,
			[ShaderParams.UseLineStyle] = false,
			["outline:" + ShaderParams.UseLineStyle] = false,
			[ShaderParams.SpecularStrength] = 0.0f,
			[ShaderParams.RimStrength] = 0.0f,
			[ShaderParams.UseMetalMatcap] = false,
			[ShaderParams.EmissionStrength] = 0.0f,
		};
		if (!neckBlend)
			parameters[ShaderParams.UseFaceNeckBlend] = false;
		return parameters;
	}

	private static readonly Framing[] Framings =
	{
		new("lineup", "", false, 0.0f, 0.0f, 1.25f, 24.0f, -6.0f),
		new("lineup_tight", "", false, 0.0f, 0.0f, 0.75f, 18.0f, -2.0f),
		new("raiden_full", "RaidenShogun", true, 0.50f, 1.0f, 1.0f, 20.0f, -4.0f),
		new("raiden_bust", "RaidenShogun", true, 0.80f, 0.32f, 1.0f, 20.0f, -3.0f),
		// Key light from camera-left / behind: most of the visible surface is in shadow.
		new("raiden_side", "RaidenShogun", true, 0.72f, 0.5f, 1.0f, 20.0f, -3.0f, -75.0f),
		// Back-left key: the camera sees the shadow side, so the ramp dominates.
		new("raiden_back", "RaidenShogun", true, 0.72f, 0.5f, 1.0f, 20.0f, -3.0f, -120.0f),
		new("ganyu_back", "Ganyu", true, 0.72f, 0.5f, 1.0f, 20.0f, -3.0f, -120.0f),
		// Camera behind the character (Visions sit on the back / hip).
		new("raiden_rear", "RaidenShogun", true, 0.5f, 0.9f, 1.0f, 160.0f, -4.0f),
		new("ayaka_rear", "Ayaka", true, 0.42f, 0.8f, 1.0f, 200.0f, -4.0f),
		new("ganyu_rear", "Ganyu", true, 0.5f, 0.9f, 1.0f, 160.0f, -4.0f),
		new("ganyu_hip_r", "Ganyu", true, 0.52f, 0.35f, 1.0f, 75.0f, -4.0f),
		// Gold close-ups (metal matcap).
		new("raiden_obi", "RaidenShogun", true, 0.66f, 0.16f, 1.0f, 15.0f, -5.0f),
		new("ayaka_chest", "Ayaka", true, 0.6f, 0.16f, 1.0f, 15.0f, -5.0f),
		new("ayaka_full", "Ayaka", true, 0.42f, 0.8f, 1.0f, 20.0f, -4.0f),
		new("ayaka_side", "Ayaka", true, 0.72f, 0.42f, 1.0f, 20.0f, -3.0f, -75.0f),
		new("ganyu_full", "Ganyu", true, 0.50f, 1.0f, 1.0f, 20.0f, -4.0f),
		new("ganyu_bust", "Ganyu", true, 0.80f, 0.30f, 1.0f, 20.0f, -3.0f),
		new("ganyu_side", "Ganyu", true, 0.72f, 0.5f, 1.0f, 20.0f, -3.0f, -75.0f),
	};

	/// <summary>Face close-ups with the key light swept from front to behind (yaw 0 = from camera side).</summary>
	private static IEnumerable<Framing> FaceYawFramings()
	{
		(string Name, string Target, float Height)[] faces =
		{
			("raiden", "RaidenShogun", 0.905f),
			("ayaka", "Ayaka", 0.80f),
			("ganyu", "Ganyu", 0.885f),
		};
		float[] yaws = { 0.0f, 30.0f, 60.0f, 90.0f, 120.0f, -60.0f };
		foreach ((string name, string target, float height) in faces)
		{
			foreach (float yaw in yaws)
			{
				string label = yaw < 0.0f ? $"m{-yaw:0}" : $"p{yaw:0}";
				// Target "face:" = aim at the face-mapped meshes / head bone (see FrameFace).
				yield return new Framing($"{name}_face_{label}", $"face:{target}", true, height, 0.17f, 1.0f, 0.0f, 0.0f, yaw);
			}
		}

		// Opt-in jaw/neck seam checks from both rear three-quarter views.
		yield return new Framing("raiden_face_neck_r", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, 100.0f, 0.0f);
		yield return new Framing("raiden_face_neck_l", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, -100.0f, 0.0f);
		foreach (float yaw in new[] { -120.0f, -60.0f, 90.0f })
		{
			string label = yaw < 0.0f ? $"m{-yaw:0}" : $"p{yaw:0}";
			yield return new Framing($"raiden_face_neck_r_{label}", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, 100.0f, 0.0f, yaw);
			yield return new Framing($"raiden_face_neck_l_{label}", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, -100.0f, 0.0f, yaw);
		}
		// Low camera exposes the symmetry plane under the chin; a high sun checks
		// the deliberate return of cast shadows below the face-lighting band.
		yield return new Framing("raiden_face_neck_front_low_m47", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, 31.0f, 20.0f, -47.0f);
		yield return new Framing("raiden_face_neck_front_low_m51", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, 31.0f, 20.0f, -51.0f);
		yield return new Framing("raiden_face_neck_r_high", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, 100.0f, 0.0f, -60.0f, -75.0f);
		yield return new Framing("raiden_face_neck_l_high", "face:RaidenShogun", true, 0.905f, 0.20f, 1.0f, -100.0f, 0.0f, -60.0f, -75.0f);
		foreach ((string name, string target) in new[] { ("ganyu", "Ganyu"), ("ayaka", "Ayaka") })
		{
			foreach ((string side, float cameraYaw) in new[] { ("r", 75.0f), ("l", -75.0f) })
			{
				foreach ((string suffix, float sunYaw) in new[] { ("", 0.0f), ("_m120", -120.0f), ("_m60", -60.0f), ("_p90", 90.0f) })
				{
					yield return new Framing($"{name}_face_neck_{side}{suffix}", $"face:{target}", true, 0.85f, 0.20f, 1.0f, cameraYaw, 0.0f, sunYaw);
				}
				yield return new Framing($"{name}_face_neck_{side}_high", $"face:{target}", true, 0.85f, 0.20f, 1.0f, cameraYaw, 0.0f, -60.0f, -75.0f);
				// Both low three-quarter views expose the underside of the jaw.
				yield return new Framing($"{name}_face_neck_{side}_low", $"face:{target}", true, 0.85f, 0.20f, 1.0f, cameraYaw * 0.5f, 25.0f, -60.0f);
			}
		}
	}

	private static IEnumerable<Framing> AllFramings()
	{
		foreach (Framing framing in Framings)
		{
			yield return framing;
		}

		foreach (Framing framing in FaceYawFramings())
		{
			yield return framing;
		}
	}

	private static LookVariant[] BuildVariants(bool outdoors)
	{
		return new[]
		{
			new LookVariant("flat", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.UseShadowRamp] = false,
			}),
			new LookVariant("ramp", new Dictionary<string, Godot.Variant>()),
			new LookVariant("p0", RaidenStudio.Baseline(0)),
			new LookVariant("p1", RaidenStudio.Baseline(1)),
			new LookVariant("p2", RaidenStudio.Baseline(2)),
			new LookVariant("p31", RaidenStudio.Baseline(3)),
			new LookVariant("p32", RaidenStudio.Baseline(4)),
			new LookVariant("p33", RaidenStudio.Baseline(5)),
			new LookVariant("p433", new() { [ShaderParams.EyeParallax] = false }),
			new LookVariant("dbg_eyes", new() { [ShaderParams.DebugView] = 28 }, Neutral()),
			new LookVariant("dbg_eyes_p433", new() { [ShaderParams.EyeParallax] = false, [ShaderParams.DebugView] = 28 }, Neutral()),
			new LookVariant("p432", new() { [ShaderParams.AngularFaceShadow] = false }),
			new LookVariant("shade_p432", new() { [ShaderParams.AngularFaceShadow] = false, [ShaderParams.DebugView] = 3 }, Neutral()),
			new LookVariant("p431", new() { [ShaderParams.LegacyFaceRelief] = true }),
			new LookVariant("shade_p431", new() { [ShaderParams.LegacyFaceRelief] = true, [ShaderParams.DebugView] = 3 }, Neutral()),
			new LookVariant("dbg_face_relief_p431", new() { [ShaderParams.LegacyFaceRelief] = true, [ShaderParams.DebugView] = 23 }, Neutral()),
			new LookVariant("p43", new() { [ShaderParams.FaceBands] = false }),
			new LookVariant("shade_p43", new() { [ShaderParams.FaceBands] = false, [ShaderParams.DebugView] = 3 }, Neutral()),
			new LookVariant("p42", new(), Hour: 12f, Bounce: 0f),
			new LookVariant("shade_p42", new() { [ShaderParams.DebugView] = 3 }, Neutral(), Hour: 12f, Bounce: 0f),
			new LookVariant("sunset_p42", new(), Hour: 18f, Bounce: 0f),
			new LookVariant("night_p42", new(), Hour: 0f, Bounce: 0f),
			new LookVariant("interior_p42", new(), Hour: 12f, Inside: true, Bounce: 0f),
			new LookVariant("bounce_half", new(), Hour: 12f, Bounce: 0.5f),
			new LookVariant("dbg_bounce", new() { [ShaderParams.DebugView] = 27 }, Neutral(), Hour: 12f),
			new LookVariant("interior_bounce", new() { [ShaderParams.DebugView] = 27 }, Neutral(), Hour: 12f, Inside: true),
			new LookVariant("night_bounce", new() { [ShaderParams.DebugView] = 27 }, Neutral(), Hour: 0f),
			new LookVariant("night_bounce_far", new() { [ShaderParams.DebugView] = 27 }, Neutral(), Hour: 0f, Distance: 2.25f),
			new LookVariant("p41", new(), Hour: 12f, Shadows: false, Contact: false),
			new LookVariant("night_p41", new(), Hour: 0f, Shadows: false, Contact: false),
			new LookVariant("interior_p41", new(), Hour: 12f, Inside: true, Shadows: false, Contact: false),
			new LookVariant("night_noshadows", new(), Hour: 0f, Shadows: false),
			new LookVariant("night_far_noshadows", new(), Hour: 0f, Distance: 2.25f, Shadows: false),
			new LookVariant("night_nocontact", new(), Hour: 0f, Contact: false),
			new LookVariant("interior_noshadows", new(), Hour: 12f, Inside: true, Shadows: false),
			new LookVariant("p40", new(), Hour: 12f, Grade: 0f),
			new LookVariant("sunset_p40", new(), Hour: 18f, Grade: 0f),
			new LookVariant("twilight_p40", new(), Hour: 19.5f, Grade: 0f),
			new LookVariant("night_p40", new(), Hour: 0f, Grade: 0f),
			new LookVariant("interior_p40", new(), Hour: 12f, Inside: true, Grade: 0f),
			new LookVariant("grade_half", new(), Hour: 12f, Grade: 0.5f),
			new LookVariant("p39", RaidenStudio.Baseline(11)),
			new LookVariant("twilight", new(), Hour: 19.5f),
			new LookVariant("night", new(), Hour: 0f),
			new LookVariant("night_nolamp", new(), Hour: 0f, Lamp: false),
			new LookVariant("night_far", new(), Hour: 0f, Distance: 2.25f),
			new LookVariant("night_outside", new(), Hour: 0f, Distance: 4f),
			new LookVariant("night_p39", RaidenStudio.Baseline(11), Hour: 0f),
			new LookVariant("dbg_local", new() { [ShaderParams.DebugView] = 26 }, Neutral(), Hour: 0f),
			new LookVariant("night_shade", new() { [ShaderParams.DebugView] = 3 }, Neutral(), Hour: 0f),
			new LookVariant("interior_cover", new() { [ShaderParams.DebugView] = 22 }, Neutral(), Hour: 12f, Inside: true),
			new LookVariant("interior", new(), Hour: 12f, Inside: true),
			new LookVariant("interior_nolamp", new(), Hour: 12f, Inside: true, Lamp: false),
			new LookVariant("interior_night", new(), Hour: 0f, Inside: true),
			new LookVariant("p38", RaidenStudio.Baseline(10)),
			new LookVariant("dbg_reflections", new() { [ShaderParams.DebugView] = 25 }, Neutral()),
			new LookVariant("p37", RaidenStudio.Baseline(9)),
			new LookVariant("dbg_cloth_shadow", new() { [ShaderParams.DebugView] = 24 }, Neutral()),
			new LookVariant("shade_p37", new() { [ShaderParams.DebugView] = 3, [ShaderParams.UseClothShadow] = false }, Neutral()),
			new LookVariant("p36", RaidenStudio.Baseline(8)),
			new LookVariant("dbg_face_relief", new() { [ShaderParams.DebugView] = 23 }, Neutral()),
			new LookVariant("noheadshadow", new() { [ShaderParams.HeadShadowStrength] = 0f }),
			new LookVariant("sunset_noheadshadow", new() { [ShaderParams.HeadShadowStrength] = 0f }),
			new LookVariant("p35", RaidenStudio.Baseline(7)),
			new LookVariant("dbg_head_shadow", new() { [ShaderParams.DebugView] = 22 }, Neutral()),
			new LookVariant("p34", RaidenStudio.Baseline(6)),
			new LookVariant("p34_nocomp", RaidenStudio.Baseline(6), new() { ["comp:DrawOutlines"] = false }),
			new LookVariant("nosilk", new() { [ShaderParams.SilkStrength] = 0.0f }),
			new LookVariant("nogoldfinish", new() { [ShaderParams.GoldFinishStrength] = 0.0f }),
			new LookVariant("dbg_finish", new() { [ShaderParams.DebugView] = 20 }, Neutral()),
			new LookVariant("dbg_specular", new() { [ShaderParams.DebugView] = 21 }, Neutral()),
			new LookVariant("p33_nocomp", RaidenStudio.Baseline(5), new() { ["comp:DrawOutlines"] = false }),
			new LookVariant("dbg_hull", new() { [ShaderParams.DebugView] = 19, ["outline:" + ShaderParams.DebugView] = 19 }, Neutral()),
			new LookVariant("dbg_lines", new(), new() { ["comp:DebugMode"] = (int)ToonOutlineCompositorEffect.OutlineDebugMode.LineWeights }),
			new LookVariant("dbg_outfit_ao", new() { [ShaderParams.DebugView] = 18 }, Neutral()),
			new LookVariant("nohairao", new() { [ShaderParams.HairOcclusionStrength] = 0.0f }),
			new LookVariant("nosheen", new() { [ShaderParams.HairSheenStrength] = 0.0f }),
			new LookVariant("dbg_hair_light", new() { [ShaderParams.DebugView] = 17 }, Neutral()),
			new LookVariant("nofringe", new() { [ShaderParams.FringeStrength] = 0.0f }),
			new LookVariant("dbg_face_light", new() { [ShaderParams.DebugView] = 16 }, Neutral()),
			new LookVariant("sunset", new()),
			new LookVariant("sunset_p38", RaidenStudio.Baseline(10)),
			new LookVariant("sunset_p37", RaidenStudio.Baseline(9)),
			new LookVariant("sunset_p36", RaidenStudio.Baseline(8)),
			new LookVariant("sunset_p35", RaidenStudio.Baseline(7)),
			new LookVariant("sunset_p34", RaidenStudio.Baseline(6)),
			new LookVariant("sunset_p33", RaidenStudio.Baseline(5)),
			new LookVariant("sunset_p32", RaidenStudio.Baseline(4)),
			new LookVariant("sunset_p31", RaidenStudio.Baseline(3)),
			new LookVariant("sunset_p2", RaidenStudio.Baseline(2)),
			new LookVariant("sunset_p1", RaidenStudio.Baseline(1)),
			new LookVariant("nofill", new() { [ShaderParams.FillStrength] = 0.0f }),
			new LookVariant("nosunrim", new() { [ShaderParams.SunRimStrength] = 0.0f }),
			new LookVariant("dbg_fill", new() { [ShaderParams.DebugView] = 14 }, Neutral()),
			new LookVariant("dbg_sunrim", new() { [ShaderParams.DebugView] = 15 }, Neutral()),
			new LookVariant("dbg_detail", new() { [ShaderParams.DebugView] = 13 }, Neutral()),
			new LookVariant("albedo", Albedo(), Neutral()),
			new LookVariant("albedo_noneckblend", Albedo(false), Neutral()),
			// Pre-ramp baseline: flat ShadowColor, face self-shadow, no glow, old
			// sun / Filmic grade and the old lavender sky + grey ground (face maps stay baked).
			new LookVariant("legacy", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.HeadShadowStrength] = 0f,
				[ShaderParams.UseSceneLighting] = false,
				[ShaderParams.UseHairLight] = false,
				[ShaderParams.UseOutfitAo] = false,
				[ShaderParams.UseClothShadow] = false,
				[ShaderParams.SurfaceFinish] = (int)SurfaceFinish.Off,
				[ShaderParams.RefinedReflections] = false,
				[ShaderParams.UseLineStyle] = false,
				["outline:" + ShaderParams.UseLineStyle] = false,
				[ShaderParams.UseFaceLight] = false,
				[ShaderParams.UseShadowRamp] = false,
				[ShaderParams.UseFaceNeckBlend] = false,
				[ShaderParams.EmissionStrength] = 0.0f,
				[ShaderParams.CastShadowStrength] = 1.0f,
			}, LegacyScene()),
			// Previous hand-made Raiden face map (misaligned with the face UVs).
			// Post / environment A/Bs (item 3).
			// Grade / fog (formerly --grade-ab / --fog-ab).
			new LookVariant("grade_filmic", new(), new() { ["env:tonemap_mode"] = (int)Godot.Environment.ToneMapper.Filmic }),
			new LookVariant("grade_aces", new(), new() { ["env:tonemap_mode"] = (int)Godot.Environment.ToneMapper.Aces }),
			new LookVariant("grade_agx", new(), new() { ["env:tonemap_mode"] = (int)Godot.Environment.ToneMapper.Agx }),
			new LookVariant("grade_reinhard", new(), new() { ["env:tonemap_mode"] = (int)Godot.Environment.ToneMapper.Reinhardt }),
			new LookVariant("fog_off", new(), new() { ["env:fog_enabled"] = false }),
			new LookVariant("fog_dense", new(), new() { ["env:fog_density"] = outdoors ? 1f : 0.008f }),
			// Hair / dither / ambient (formerly --hair-ab / --dither-ab / --ambient-ab).
			new LookVariant("nohairmask", new() { [ShaderParams.UseHairHighlight] = false }),
			new LookVariant("dither", new() { [ShaderParams.DitherStrength] = 0.04f }),
			new LookVariant("ambient_zero", new() { [ShaderParams.AmbientStrength] = 0.0f, [ShaderParams.FillStrength] = 0.0f, [ShaderParams.AmbientMaxBlend] = 0.0f }),
			new LookVariant("ambient_add", new() { [ShaderParams.AmbientStrength] = 0.2f, [ShaderParams.AmbientMaxBlend] = 0.0f }),
			// Outline ownership (formerly --outline-ab): hull vs screen-space compositor.
			new LookVariant("nohull", new() { ["outline:" + ShaderParams.OutlineWidth] = 0.0f }),
			new LookVariant("nocomp", new(), new() { ["comp:DrawOutlines"] = false }),
			new LookVariant("comp_unmasked", new(), new() { ["comp:UseCharacterMask"] = false, ["comp:EnvironmentOutlineStrength"] = 1.0f }),
			new LookVariant("comp_mask", new(), new() { ["comp:DebugMode"] = (int)ToonOutlineCompositorEffect.OutlineDebugMode.CharacterMask }),
			new LookVariant("nohighlight", new(), new() { ["comp:HighlightStrength"] = 0.0f }),
			new LookVariant("nometal", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.UseMetalMatcap] = false,
			}),
			new LookVariant("metal_strong", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.MetalDarkColor] = new Color(0.42f, 0.33f, 0.28f),
				[ShaderParams.MetalLightBoost] = 1.7f,
				[ShaderParams.MetalSpecularStrength] = 1.0f,
			}),
			new LookVariant("metalmask", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.DebugView] = 11,
			}, Neutral()),
			new LookVariant("hardnormals", new Dictionary<string, Godot.Variant>
			{
				["outline:" + ShaderParams.UseSmoothNormals] = false,
			}),
			new LookVariant("outline_thick", new Dictionary<string, Godot.Variant>
			{
				["outline:" + ShaderParams.OutlineWidth] = 8.0f,
			}),
			new LookVariant("nooutline_falloff", new Dictionary<string, Godot.Variant>
			{
				["outline:" + ShaderParams.OutlineMinScale] = 1.0f,
			}),
			new LookVariant("noglow", new Dictionary<string, Godot.Variant>(), new()
			{
				["env:glow_enabled"] = false,
			}),
			new LookVariant("stone", new Dictionary<string, Godot.Variant>(), new()
			{
				["ground:shader_parameter/albedo_color"] = new Color(0.78f, 0.76f, 0.7f),
			}),
			// Exaggerated emission to locate glow parts.
			new LookVariant("emis_locate", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.EmissionStrength] = 12.0f,
			}),
			new LookVariant("facemap_old", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.FaceShadowTex] = GD.Load<Texture2D>("res://looks/raiden_face_shadow.png"),
				[ShaderParams.FaceMirrorAxis] = 0.5f,
				[ShaderParams.DetailMode] = 0,
				[ShaderParams.UseHairLight] = false,
				[ShaderParams.UseOutfitAo] = false,
				[ShaderParams.UseClothShadow] = false,
				[ShaderParams.SurfaceFinish] = (int)SurfaceFinish.Off,
				[ShaderParams.RefinedReflections] = false,
				[ShaderParams.UseLineStyle] = false,
				["outline:" + ShaderParams.UseLineStyle] = false,
				[ShaderParams.UseFaceLight] = false,
			}),
			new LookVariant("noface", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.UseFaceShadow] = false,
				[ShaderParams.UseFaceLight] = false,
				[ShaderParams.UseFaceNeckBlend] = false,
			}),
			new LookVariant("noneckblend", new() { [ShaderParams.UseFaceNeckBlend] = false }),
			new LookVariant("neckblend", new() { [ShaderParams.DebugView] = 12 }, Neutral()),
			// Shader debug views (formerly --debug-ab), neutral grade.
			new LookVariant("dbg_ndl", new() { [ShaderParams.DebugView] = 1 }, Neutral()),
			new LookVariant("dbg_wrap", new() { [ShaderParams.DebugView] = 2 }, Neutral()),
			new LookVariant("shade", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.DebugView] = 3,
			}, Neutral()),
			new LookVariant("dbg_cast", new() { [ShaderParams.DebugView] = 4 }, Neutral()),
			new LookVariant("dbg_facemap", new() { [ShaderParams.DebugView] = 5 }, Neutral()),
			new LookVariant("dbg_slot", new() { [ShaderParams.DebugView] = 7 }, Neutral()),
			new LookVariant("dbg_rampcolor", new() { [ShaderParams.DebugView] = 9 }, Neutral()),
			new LookVariant("faceangle", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.DebugView] = 6,
			}, Neutral()),
			new LookVariant("rampid", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.DebugView] = 10,
			}, Neutral()),
			new LookVariant("rampu", new Dictionary<string, Godot.Variant>
			{
				[ShaderParams.DebugView] = 8,
			}, Neutral()),
		};
	}

	private readonly List<(Framing Framing, LookVariant Variant)> _shots = new();
	private readonly Dictionary<(ShaderMaterial, string), Godot.Variant> _saved = new();
	private readonly Dictionary<(GodotObject, string), Godot.Variant> _savedScene = new();
	private List<ShaderMaterial> _materials;
	private FrameCharacterCamera _camera;
	private DirectionalLight3D _sun;
	private Transform3D _sunDefault;
	private Godot.Environment _environment;
	private Node3D _characters;
	private int _index;
	private int _settle = -1;
	private bool _failed;

	public override void _Ready()
	{
		if (!HasArg("--lookdev"))
		{
			SetProcess(false);
			return;
		}

		// Stop rotation before the first frame. Even one variable-duration
		// spin followed by Euler decomposition can perturb the model scale.
		foreach (Node child in GetNode<Node3D>(CharactersPath).GetChildren())
		{
			if (child is not Node3D character) continue;
			character.Rotation = Vector3.Zero;
			foreach (Node sub in character.GetChildren())
			{
				if (sub is SpinY)
					sub.ProcessMode = ProcessModeEnum.Disabled;
			}
		}

		HashSet<string> variantFilter = ArgList("--lookdev-variants=");
		HashSet<string> framingFilter = ArgList("--lookdev-framings=");
		var studio = GetParent() as RaidenStudio;
		var variants = BuildVariants(studio is RaidenOutdoor);
		foreach (Framing framing in studio?.SweepViews(framingFilter.Count > 0) ?? AllFramings())
		{
			// Face sweeps are opt-in (by name or prefix) so a plain --lookdev stays short.
			bool isFace = framing.Name.Contains("_face_", StringComparison.Ordinal);
			bool wanted = framingFilter.Count == 0
				? !isFace
				: framingFilter.Contains(framing.Name) || MatchesPrefix(framingFilter, framing.Name);
			if (!wanted)
			{
				continue;
			}

			foreach (LookVariant variant in variants)
			{
				// Only the lineup has the legacy toon ground. The outdoor lawn
				// supports the albedo override used by the stone comparison.
				if (studio != null && variant.Name == "legacy")
					continue;
				if (studio != null && studio is not RaidenOutdoor && variant.Name == "stone")
					continue;
				if (studio == null && (variant.Hour.HasValue || variant.Name.StartsWith("sunset", StringComparison.Ordinal)))
					continue;
				if (variantFilter.Count > 0 && !variantFilter.Contains(variant.Name))
				{
					continue;
				}

				_shots.Add((framing, variant));
			}
		}

		if (_shots.Count == 0)
		{
			GD.PushError("lookdev: no matching framings or variants for this scene");
			SetProcess(false);
			GetTree().Quit(1);
		}
	}

	public override void _Process(double delta)
	{
		if (_materials == null && !TryBegin())
		{
			return;
		}

		if (_index >= _shots.Count)
		{
			SetProcess(false);
			RestoreParams();
			// Drop temporary texture references before the render server shuts down.
			_shots.Clear();
			_materials.Clear();
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GetTree().Quit(_failed ? 1 : 0);
			return;
		}

		if (_settle < 0)
		{
			Apply(_shots[_index]);
			_settle = 0;
			return;
		}

		if (++_settle < SettleFrames)
		{
			return;
		}

		(Framing framing, LookVariant variant) = _shots[_index];
		Capture($"lookdev/{framing.Name}_{variant.Name}.png");
		_index++;
		_settle = -1;
	}

	private bool TryBegin()
	{
		_characters = GetNodeOrNull<Node3D>(CharactersPath);
		_camera = GetNodeOrNull<FrameCharacterCamera>(CameraPath);
		if (_characters == null || _camera == null)
		{
			return false;
		}

		List<ShaderMaterial> materials = new();
		CollectToonMaterials(_characters, materials);
		if (materials.Count == 0)
		{
			return false;
		}

		_materials = materials;
		_sun = GetNodeOrNull<DirectionalLight3D>(SunPath);
		if (_sun != null)
		{
			_sunDefault = _sun.GlobalTransform;
		}

		_environment = GetNodeOrNull<WorldEnvironment>(EnvironmentPath)?.Environment;

		GD.Print($"lookdev: {_shots.Count} shots, {_materials.Count} toon materials");
		foreach (Node child in _characters.GetChildren())
		{
			GD.Print($"lookdev: bounds {child.Name} = {FrameCharacterCamera.ComputeAabb(child)}");
		}
		return true;
	}

	// Version switching and automated comparisons must target the same passes.
	internal static void ApplyParameters(List<ShaderMaterial> materials, Dictionary<string, Variant> parameters,
		Dictionary<(ShaderMaterial, string), Variant> saved)
	{
		foreach (ShaderMaterial toon in materials)
		{
			foreach (var (key, value) in parameters)
			{
				bool hull = key.StartsWith("outline:", StringComparison.Ordinal);
				ShaderMaterial target = hull ? toon.NextPass as ShaderMaterial : toon;
				if (target == null) continue;
				string name = hull ? key.Substring(8) : key;
				saved.TryAdd((target, name), target.GetShaderParameter(name));
				target.SetShaderParameter(name, value);
			}
		}
	}

	internal static void RestoreParameters(Dictionary<(ShaderMaterial, string), Variant> saved)
	{
		foreach (((ShaderMaterial material, string name), Variant value) in saved)
			material.SetShaderParameter(name, value);
		saved.Clear();
	}

	private void Apply((Framing Framing, LookVariant Variant) shot)
	{
		RestoreParams();
		var studio = GetParent() as RaidenStudio;
		var variant = shot.Variant;
		float hour = variant.Hour ?? (variant.Name.StartsWith("sunset", StringComparison.Ordinal) ? 18f : 12f);
		studio?.SetLocalShadows(variant.Shadows);
		studio?.SetGroundContact(variant.Contact);
		studio?.SetGradeStrength(variant.Grade);
		studio?.SetBounceStrength(variant.Bounce);
		studio?.SetLighting(hour, variant.Inside, variant.Lamp, variant.Distance);
		ApplyParameters(_materials, shot.Variant.Params, _saved);

		if (shot.Variant.Scene != null)
		{
			foreach ((string key, Godot.Variant value) in shot.Variant.Scene)
			{
				string[] parts = key.Split(':', 2);
				GodotObject sceneObject = parts[0] switch
				{
					"sun" => _sun,
					"env" => _environment,
					"sky" => _environment?.Sky?.SkyMaterial,
					"ground" => (GetNodeOrNull<MeshInstance3D>(GroundPath)?.Mesh as PrimitiveMesh)?.Material,
					"comp" => FindOutlineEffect(),
					_ => null,
				};
				// Godot silently ignores Set() for misspelled properties. Require
				// a readable original value for every scene override we restore.
				if (sceneObject == null || parts.Length < 2 || sceneObject.Get(parts[1]).VariantType == Variant.Type.Nil)
				{
					GD.PushError($"lookdev: unknown scene key {key}");
					_failed = true;
					continue;
				}

				_savedScene.TryAdd((sceneObject, parts[1]), sceneObject.Get(parts[1]));
				sceneObject.Set(parts[1], value);
			}
		}

		Framing f = shot.Framing;
		// Isolate close-ups: another character in the background contaminates
		// whole-image boundary measurements and the A/B difference.
		foreach (Node child in _characters.GetChildren())
		{
			if (child is Node3D character)
				character.Visible = !f.Target.StartsWith("face:", StringComparison.Ordinal)
					|| character.Name == f.Target.Substring(5);
		}
		if (_sun != null)
		{
			_sun.GlobalTransform = float.IsNaN(f.SunYawDegrees)
				? _sunDefault
				: new Transform3D(
					Basis.FromEuler(new Vector3(Mathf.DegToRad(f.SunPitchDegrees), Mathf.DegToRad(f.SunYawDegrees), 0.0f)),
					_sunDefault.Origin);
		}

		studio?.SetCover(f.Cover);
		// Settle discontinuous camera/lighting cuts independently of GPU frame time.
		foreach (Node child in _characters.GetChildren())
			if (child is ApplyCharacterLook look) look.UpdateHeadShadow(0);

		if (f.Target.StartsWith("face:", StringComparison.Ordinal))
		{
			FrameFace(GetNode<Node3D>($"{CharactersPath}/{f.Target.Substring(5)}"), f);
			return;
		}

		string target = string.IsNullOrEmpty(f.Target)
			? CharactersPath.ToString()
			: $"{CharactersPath}/{f.Target}";
		_camera.TargetPath = _camera.GetPathTo(GetNode(target));
		FrameCamera(_camera, f);
	}

	internal static void FrameCamera(FrameCharacterCamera camera, Framing f)
	{
		camera.UseFocus = f.UseFocus;
		camera.FocusHeightFraction = f.FocusHeightFraction;
		camera.FocusRadius = f.FocusRadius;
		camera.FocusOffset = f.FocusOffset;
		camera.Padding = f.Padding;
		camera.YawDegrees = f.YawDegrees;
		camera.PitchDegrees = f.PitchDegrees;
		camera.FrameTarget();
	}

	/// <summary>
	/// Close-up on the face: centre of the meshes whose material uses the face
	/// map; skinned MMD meshes report bind-space bounds, so fall back to the
	/// 頭 / Head bone (+ a small lift to reach the eyes).
	/// </summary>
	private void FrameFace(Node3D character, Framing f)
	{
		Vector3? centre = null;
		foreach (Node node in character.FindChildren("*", nameof(Skeleton3D), true, false))
		{
			var skeleton = (Skeleton3D)node;
			int bone = skeleton.FindBone("頭");
			if (bone < 0)
			{
				bone = skeleton.FindBone("Head");
			}

			if (bone >= 0)
			{
				centre = skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(bone).Origin + new Vector3(0.0f, 0.07f, 0.0f);
				break;
			}
		}

		if (centre == null)
		{
			Aabb bounds = new();
			bool any = false;
			foreach (Node node in character.FindChildren("*", nameof(MeshInstance3D), true, false))
			{
				var mesh = (MeshInstance3D)node;
				if (mesh.Mesh == null || !mesh.IsVisibleInTree())
				{
					continue;
				}

				for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
				{
					if (mesh.GetActiveMaterial(i) is ShaderMaterial material
						&& (_saved.TryGetValue((material, ShaderParams.UseFaceShadow), out Godot.Variant originalFace)
							? originalFace.AsBool()
							: material.GetShaderParameter(ShaderParams.UseFaceShadow).AsBool()))
					{
						Aabb world = mesh.GlobalTransform * mesh.Mesh.GetAabb();
						bounds = any ? bounds.Merge(world) : world;
						any = true;
					}
				}
			}

			if (!any)
			{
				GD.PushWarning($"lookdev: no face-mapped mesh under {character.Name}");
				return;
			}

			centre = bounds.GetCenter();
		}

		float yaw = Mathf.DegToRad(f.YawDegrees);
		float pitch = Mathf.DegToRad(f.PitchDegrees);
		float distance = f.FocusRadius / Mathf.Tan(Mathf.DegToRad(_camera.Fov) * 0.5f);
		Vector3 offset = new Vector3(
			Mathf.Sin(yaw) * Mathf.Cos(pitch),
			-Mathf.Sin(pitch),
			Mathf.Cos(yaw) * Mathf.Cos(pitch)) * distance;
		_camera.GlobalPosition = centre.Value + offset;
		_camera.LookAt(centre.Value, Vector3.Up);
	}

	private ToonOutlineCompositorEffect FindOutlineEffect()
	{
		Compositor compositor = GetNodeOrNull<WorldEnvironment>(EnvironmentPath)?.Compositor;
		if (compositor == null)
		{
			return null;
		}

		foreach (CompositorEffect effect in compositor.CompositorEffects)
		{
			if (effect is ToonOutlineCompositorEffect outline)
			{
				return outline;
			}
		}

		return null;
	}

	private void RestoreParams()
	{
		RestoreParameters(_saved);

		foreach (((GodotObject target, string property), Godot.Variant value) in _savedScene)
		{
			target.Set(property, value);
		}

		_savedScene.Clear();
	}

	private void Capture(string relative)
	{
		using Image image = GetViewport().GetTexture()?.GetImage();
		if (image == null)
		{
			GD.PushError("lookdev: viewport image was null");
			_failed = true;
			return;
		}

		string path = ProjectSettings.GlobalizePath($"res://screenshots/{relative}");
		DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
		Error error = image.SavePng(path);
		_failed |= error != Error.Ok;
		GD.Print(error == Error.Ok ? $"lookdev: saved {relative}" : $"lookdev: save failed {error} {relative}");
	}

	internal static void CollectToonMaterials(Node node, List<ShaderMaterial> result)
	{
		if (node is MeshInstance3D mesh && mesh.Mesh != null)
		{
			for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
			{
				if (mesh.GetActiveMaterial(i) is ShaderMaterial material
					&& material.Shader != null
					&& material.Shader.ResourcePath.Contains("genshin_toon", StringComparison.OrdinalIgnoreCase))
				{
					result.Add(material);
				}
			}
		}

		foreach (Node child in node.GetChildren())
		{
			CollectToonMaterials(child, result);
		}
	}

	private static bool MatchesPrefix(HashSet<string> filters, string name)
	{
		foreach (string filter in filters)
		{
			if (filter.EndsWith('*') && name.StartsWith(filter.TrimEnd('*'), StringComparison.Ordinal))
			{
				return true;
			}
		}

		return false;
	}

	private static bool HasArg(string flag)
	{
		return Array.IndexOf(OS.GetCmdlineUserArgs(), flag) >= 0;
	}

	private static HashSet<string> ArgList(string prefix)
	{
		var result = new HashSet<string>();
		foreach (string arg in OS.GetCmdlineUserArgs())
		{
			if (arg.StartsWith(prefix, StringComparison.Ordinal))
			{
				foreach (string item in arg.Substring(prefix.Length).Split(',', StringSplitOptions.RemoveEmptyEntries))
				{
					result.Add(item.Trim());
				}
			}
		}

		return result;
	}
}
