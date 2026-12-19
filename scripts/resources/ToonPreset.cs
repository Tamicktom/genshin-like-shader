//* Libraries imports
using Godot;

//* Local imports
//* ...

/// <summary>
/// Shared cel / specular / rim knobs for one material kind (face, hair, cloth…).
/// Albedo and matching live elsewhere; this resource is shading only.
/// </summary>
[GlobalClass]
public partial class ToonPreset : Resource
{
	[ExportGroup("Cel Shading")]
	[Export]
	public Color ShadowColor { get; set; } = new Color(0.62f, 0.55f, 0.78f, 1.0f);

	/// <summary>
	/// Lit-band tint. White keeps today's albedo × light look.
	/// </summary>
	[Export]
	public Color LitColor { get; set; } = new Color(1.0f, 1.0f, 1.0f, 1.0f);

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float ShadowThreshold { get; set; } = 0.5f;

	[Export(PropertyHint.Range, "0.001,0.35")]
	public float ShadowSmoothness { get; set; } = 0.04f;

	/// <summary>
	/// 0 = raw signed NdotL, 0.5 = Half-Lambert (default domain for thresholds).
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float LightWrap { get; set; } = 0.5f;

	/// <summary>
	/// false = two-sided step around threshold; true = one-sided Genshin-style step.
	/// </summary>
	[Export]
	public bool UseOneSidedStep { get; set; }

	[Export(PropertyHint.Range, "0.001,0.8")]
	public float CastShadowSoftness { get; set; } = 0.22f;

	/// <summary>
	/// 1 = full shadow-map darkening, 0 = ignore cast shadows (faces: avoids
	/// jagged hair/nose self-shadow; the face map owns face shading).
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float CastShadowStrength { get; set; } = 1.0f;

	[Export(PropertyHint.Range, "0.0,2.0")]
	public float LightIntensity { get; set; } = 0.7f;

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float AmbientStrength { get; set; } = 0.2f;

	[Export]
	public Color AmbientColor { get; set; } = new Color(0.78f, 0.8f, 0.9f, 1.0f);

	/// <summary>
	/// 0 = additive ambient emission. 1 = subtract ambient from direct so a
	/// single key approximates albedo * max(indirect, direct).
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float AmbientMaxBlend { get; set; } = 1.0f;

	[ExportGroup("Shadow Ramp")]
	/// <summary>
	/// Default ramp row (material ID) for surfaces using this preset. A slot's
	/// RampRow or MaterialIdTex overrides it. Only used when the look has a ramp.
	/// </summary>
	[Export(PropertyHint.Range, "0,31")]
	public int RampRow { get; set; }

	/// <summary>
	/// Wrapped N·L span below the terminator mapped across the ramp (0 → deep, 1 → edge).
	/// </summary>
	[Export(PropertyHint.Range, "0.01,1.0")]
	public float RampShadowWidth { get; set; } = 0.35f;

	/// <summary>
	/// Ramp U used inside cast shadows (and for a back-lit face).
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float RampCastPosition { get; set; } = 0.6f;

	/// <summary>
	/// 0 = flat ShadowColor, 1 = full ramp color.
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float RampStrength { get; set; } = 1.0f;

	[ExportGroup("Outer Shadow")]
	[Export]
	public Color OuterShadowColor { get; set; } = new Color(0.5f, 0.35f, 0.58f, 1.0f);

	[Export(PropertyHint.Range, "0.0,0.35")]
	public float OuterShadowOffset { get; set; } = 0.06f;

	[Export(PropertyHint.Range, "0.001,0.2")]
	public float OuterShadowSmoothness { get; set; } = 0.02f;

	/// <summary>
	/// 0 = off (single terminator). Above 0 paints a thin second band inside the main shadow.
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float OuterShadowStrength { get; set; }

	[ExportGroup("Dither")]
	/// <summary>
	/// Ordered Bayer amplitude on the cel terminator only. 0 = off (today's look).
	/// </summary>
	[Export(PropertyHint.Range, "0.0,0.08")]
	public float DitherStrength { get; set; }

	/// <summary>
	/// Pixel scale of the Bayer matrix (1 = one cell per screen pixel).
	/// </summary>
	[Export(PropertyHint.Range, "0.25,4.0")]
	public float DitherScale { get; set; } = 1.0f;

	[ExportGroup("Specular")]
	[Export]
	public Color SpecularColor { get; set; } = new Color(1.0f, 0.96f, 0.92f, 1.0f);

	[Export(PropertyHint.Range, "1.0,256.0")]
	public float SpecularSize { get; set; } = 48.0f;

	[Export(PropertyHint.Range, "0.001,0.5")]
	public float SpecularSmoothness { get; set; } = 0.08f;

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float SpecularStrength { get; set; } = 0.18f;

	[Export]
	public bool UseAnisotropicSpecular { get; set; }

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float HairFlowBlend { get; set; } = 1.0f;

	[Export(PropertyHint.Range, "-1.0,1.0")]
	public float HairSpecShift { get; set; } = 0.08f;

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float HairSpecSecondary { get; set; } = 0.4f;

	[Export(PropertyHint.Range, "-1.0,1.0")]
	public float HairSpecSecondaryShift { get; set; } = -0.12f;

	[Export(PropertyHint.Range, "1.0,256.0")]
	public float HairSpecSecondarySize { get; set; } = 24.0f;

	/// <summary>
	/// When a hair highlight mask is bound: 0 = Kajiya-Kay only, 1 = mask only.
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float HairHighlightBlend { get; set; } = 1.0f;

	/// <summary>
	/// Fresnel power that suppresses the hair highlight toward the silhouette.
	/// Independent of RimPower so cloth/face rim stays unchanged.
	/// </summary>
	[Export(PropertyHint.Range, "0.5,8.0")]
	public float HairHighlightFresnel { get; set; } = 5.0f;

	[ExportGroup("Rim")]
	[Export]
	public Color RimColor { get; set; } = new Color(0.7f, 0.78f, 1.0f, 1.0f);

	[Export(PropertyHint.Range, "0.5,8.0")]
	public float RimPower { get; set; } = 4.0f;

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float RimStrength { get; set; } = 0.18f;

	[ExportGroup("Face")]
	/// <summary>
	/// Softness for face-map comparison. Independent of body ShadowSmoothness.
	/// </summary>
	[Export(PropertyHint.Range, "0.001,0.35")]
	public float FaceShadowSoftness { get; set; } = 0.04f;

	public void ApplyToMaterial(ShaderMaterial material)
	{
		material.SetShaderParameter(ShaderParams.ShadowColor, ShadowColor);
		material.SetShaderParameter(ShaderParams.LitColor, LitColor);
		material.SetShaderParameter(ShaderParams.ShadowThreshold, ShadowThreshold);
		material.SetShaderParameter(ShaderParams.ShadowSmoothness, ShadowSmoothness);
		material.SetShaderParameter(ShaderParams.LightWrap, LightWrap);
		material.SetShaderParameter(ShaderParams.UseOneSidedStep, UseOneSidedStep);
		material.SetShaderParameter(ShaderParams.CastShadowSoftness, CastShadowSoftness);
		material.SetShaderParameter(ShaderParams.CastShadowStrength, CastShadowStrength);
		material.SetShaderParameter(ShaderParams.LightIntensity, LightIntensity);
		material.SetShaderParameter(ShaderParams.AmbientStrength, AmbientStrength);
		material.SetShaderParameter(ShaderParams.AmbientColor, AmbientColor);
		material.SetShaderParameter(ShaderParams.AmbientMaxBlend, AmbientMaxBlend);

		material.SetShaderParameter(ShaderParams.RampRow, (float)RampRow);
		material.SetShaderParameter(ShaderParams.RampShadowWidth, RampShadowWidth);
		material.SetShaderParameter(ShaderParams.RampCastPosition, RampCastPosition);
		material.SetShaderParameter(ShaderParams.RampStrength, RampStrength);

		material.SetShaderParameter(ShaderParams.OuterShadowColor, OuterShadowColor);
		material.SetShaderParameter(ShaderParams.OuterShadowOffset, OuterShadowOffset);
		material.SetShaderParameter(ShaderParams.OuterShadowSmoothness, OuterShadowSmoothness);
		material.SetShaderParameter(ShaderParams.OuterShadowStrength, OuterShadowStrength);

		material.SetShaderParameter(ShaderParams.DitherStrength, DitherStrength);
		material.SetShaderParameter(ShaderParams.DitherScale, DitherScale);

		material.SetShaderParameter(ShaderParams.SpecularColor, SpecularColor);
		material.SetShaderParameter(ShaderParams.SpecularSize, SpecularSize);
		material.SetShaderParameter(ShaderParams.SpecularSmoothness, SpecularSmoothness);
		material.SetShaderParameter(ShaderParams.SpecularStrength, SpecularStrength);
		material.SetShaderParameter(ShaderParams.UseAnisotropicSpecular, UseAnisotropicSpecular);
		material.SetShaderParameter(ShaderParams.HairFlowBlend, HairFlowBlend);
		material.SetShaderParameter(ShaderParams.HairSpecShift, HairSpecShift);
		material.SetShaderParameter(ShaderParams.HairSpecSecondary, HairSpecSecondary);
		material.SetShaderParameter(ShaderParams.HairSpecSecondaryShift, HairSpecSecondaryShift);
		material.SetShaderParameter(ShaderParams.HairSpecSecondarySize, HairSpecSecondarySize);
		material.SetShaderParameter(ShaderParams.HairHighlightBlend, HairHighlightBlend);
		material.SetShaderParameter(ShaderParams.HairHighlightFresnel, HairHighlightFresnel);

		material.SetShaderParameter(ShaderParams.RimColor, RimColor);
		material.SetShaderParameter(ShaderParams.RimPower, RimPower);
		material.SetShaderParameter(ShaderParams.RimStrength, RimStrength);

		material.SetShaderParameter(ShaderParams.FaceShadowSoftness, FaceShadowSoftness);
	}
}
