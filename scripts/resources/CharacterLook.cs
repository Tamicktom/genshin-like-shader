//* Libraries imports
using System;
using Godot;
using Godot.Collections;

//* Local imports
//* ...

/// <summary>
/// Resolved look settings for one mesh surface (first matching slot or fallback).
/// </summary>
public readonly struct ResolvedLookSlot
{
	public ToonPreset Preset { get; init; }
	public bool DoubleSided { get; init; }
	public bool EnableOutline { get; init; }
	public bool IncludeInOutlineMask { get; init; }
	public float OutlineWidth { get; init; }
	public float LineWeight { get; init; }
	public float OutlineDepthBias { get; init; }
	public string SlotName { get; init; }
	public int SlotIndex { get; init; }
	public Texture2D FaceShadowTex { get; init; }
	public Texture2D FaceNeckBlendTex { get; init; }
	public float FaceMirrorAxis { get; init; }
	public float FaceYawOffsetDegrees { get; init; }
	public bool FaceForwardFlip { get; init; }
	public bool FaceSwapSides { get; init; }
	public DetailMode Detail { get; init; }
	public Texture2D DetailTex { get; init; }
	public bool EyeParallax { get; init; }
	public SurfaceFinish Finish { get; init; }
	public bool RefinedReflections { get; init; }
	public Texture2D HairHighlightTex { get; init; }
	public Texture2D HairLightTex { get; init; }
	public Texture2D OutfitAoTex { get; init; }
	public Texture2D ClothShadowTex { get; init; }
	public int RampRow { get; init; }
	public Texture2D MaterialIdTex { get; init; }
	public EmissionSourceKind EmissionSource { get; init; }
	public Texture2D EmissionMaskTex { get; init; }
	public Color EmissionColor { get; init; }
	public float EmissionStrength { get; init; }
}

/// <summary>
/// Ordered slot table + shaders for one character. First matching slot wins.
/// </summary>
[GlobalClass]
public partial class CharacterLook : Resource
{
	[Export]
	public string DisplayName { get; set; } = "";

	[Export]
	public Shader ToonShader { get; set; }

	[Export]
	public Shader OutlineShader { get; set; }

	[ExportGroup("Slots")]
	/// <summary>
	/// Evaluated in order; first match wins.
	/// </summary>
	[Export]
	public Array<LookSlot> Slots { get; set; } = new Array<LookSlot>();

	[Export]
	public ToonPreset FallbackPreset { get; set; }

	[Export]
	public bool FallbackDoubleSided { get; set; }

	[Export]
	public bool FallbackEnableOutline { get; set; } = true;

	[Export(PropertyHint.Range, "0.0,12.0")]
	public float FallbackOutlineWidth { get; set; } = 1.25f;

	[Export(PropertyHint.Range, "-0.4,0.4")]
	public float FallbackOutlineDepthBias { get; set; }

	[ExportGroup("Face Lighting")]
	[Export(PropertyHint.Range, "0,1,0.01")]
	public float HeadShadowStrength { get; set; }

	/// <summary>Linear fringe, contact and shadow threshold controls in face UV space.</summary>
	[Export]
	public Texture2D FaceLightTex { get; set; }

	/// <summary>RGBA stores the cheek threshold, legacy glint, underside and legacy threshold.</summary>
	[Export]
	public Texture2D FaceReliefTex { get; set; }

	/// <summary>Use the two-sided shadow sweep authored for Raiden's face UVs.</summary>
	[Export]
	public bool FaceBands { get; set; }

	/// <summary>Read the full cosine threshold in FaceLightTex alpha, including the projected neck.</summary>
	[Export]
	public bool AngularFaceShadow { get; set; }

	[ExportGroup("Shadow Ramp")]
	/// <summary>
	/// Genshin-style shadow ramp: one row per material ID, U = deep shadow → terminator.
	/// Null = presets keep their flat ShadowColor.
	/// </summary>
	[Export]
	public Texture2D ShadowRampTex { get; set; }

	[Export(PropertyHint.Range, "1,32")]
	public int RampRowCount { get; set; } = 8;

	[ExportGroup("Metal Matcap")]
	/// <summary>
	/// Genshin-style metal: matcap sampled with the view-space normal on pixels whose
	/// material ID (ramp row) is MetalMaterialId. Null = off. Needs ShadowRampTex
	/// (the material IDs come from the ramp rows / ID maps).
	/// </summary>
	[Export]
	public Texture2D MetalMatcapTex { get; set; }

	[Export(PropertyHint.Range, "0,31")]
	public int MetalMaterialId { get; set; } = 4;

	[Export]
	public Color MetalDarkColor { get; set; } = new Color(0.48f, 0.4f, 0.35f, 1.0f);

	[Export]
	public Color MetalLightColor { get; set; } = new Color(1.0f, 0.95f, 0.85f, 1.0f);

	[Export(PropertyHint.Range, "0.5,3.0")]
	public float MetalLightBoost { get; set; } = 1.45f;

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float MetalStrength { get; set; } = 1.0f;

	[Export]
	public Color MetalSpecularColor { get; set; } = new Color(1.0f, 0.92f, 0.75f, 1.0f);

	[Export(PropertyHint.Range, "0.0,2.0")]
	public float MetalSpecularStrength { get; set; } = 0.7f;

	[Export(PropertyHint.Range, "4.0,256.0")]
	public float MetalShininess { get; set; } = 64.0f;

	public void ApplyMetal(ShaderMaterial material)
	{
		bool on = MetalMatcapTex != null && ShadowRampTex != null;
		material.SetShaderParameter(ShaderParams.UseMetalMatcap, on);
		if (!on)
		{
			return;
		}

		material.SetShaderParameter(ShaderParams.MetalMatcapTex, MetalMatcapTex);
		material.SetShaderParameter(ShaderParams.MetalMaterialId, (float)MetalMaterialId);
		material.SetShaderParameter(ShaderParams.MetalDarkColor, MetalDarkColor);
		material.SetShaderParameter(ShaderParams.MetalLightColor, MetalLightColor);
		material.SetShaderParameter(ShaderParams.MetalLightBoost, MetalLightBoost);
		material.SetShaderParameter(ShaderParams.MetalStrength, MetalStrength);
		material.SetShaderParameter(ShaderParams.MetalSpecularColor, MetalSpecularColor);
		material.SetShaderParameter(ShaderParams.MetalSpecularStrength, MetalSpecularStrength);
		material.SetShaderParameter(ShaderParams.MetalShininess, MetalShininess);
	}

	[ExportGroup("Mesh / Texture")]
	/// <summary>
	/// Keeps high mesh/detail longer when the camera pulls away (toon needs full normals).
	/// </summary>
	[Export]
	public float MeshLodBias { get; set; } = 16.0f;

	/// <summary>
	/// Negative = sharper albedo farther from camera (delays blurry mips).
	/// </summary>
	[Export]
	public float TextureLodBias { get; set; } = -0.75f;

	[ExportGroup("Outline Defaults")]
	/// <summary>Light-sensitive hull and fine front-side depth lines for this character.</summary>
	[Export]
	public bool UseLineStyle { get; set; }

	[Export]
	public Color OutlineTint { get; set; } = new Color(1.0f, 1.0f, 1.0f, 1.0f);

	[Export(PropertyHint.Range, "0.0,1.0")]
	public float OutlineDarken { get; set; } = 0.28f;

	[Export(PropertyHint.Range, "0.0,2.0")]
	public float OutlineSaturation { get; set; } = 1.15f;

	/// <summary>
	/// Bake smoothed normals into CUSTOM0 for outlined meshes (closes hull gaps at
	/// split normals). Lighting normals are untouched.
	/// </summary>
	[Export]
	public bool SmoothOutlineNormals { get; set; } = true;

	/// <summary>
	/// Distance (m) at which OutlineWidth is reached; farther lines thin as ref / depth.
	/// </summary>
	[Export(PropertyHint.Range, "0.1,20.0")]
	public float OutlineReferenceDistance { get; set; } = 2.0f;

	/// <summary>
	/// Lower clamp for the distance thinning (0.45 = never below 45 % width).
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float OutlineMinScale { get; set; } = 0.45f;

	public ResolvedLookSlot ResolveSlot(string meshName, string texturePath, string materialName)
	{
		for (int slotIndex = 0; slotIndex < Slots.Count; slotIndex++)
		{
			LookSlot slot = Slots[slotIndex];
			if (slot == null)
			{
				continue;
			}

			if (slot.Matches(meshName, texturePath, materialName))
			{
				return new ResolvedLookSlot
				{
					Preset = slot.Preset,
					DoubleSided = slot.DoubleSided,
					EnableOutline = slot.EnableOutline,
					IncludeInOutlineMask = slot.IncludeInOutlineMask,
					OutlineWidth = slot.OutlineWidth,
					LineWeight = slot.LineWeight,
					OutlineDepthBias = slot.OutlineDepthBias,
					SlotName = slot.SlotName,
					SlotIndex = slotIndex,
					FaceShadowTex = slot.FaceShadowTex,
					FaceNeckBlendTex = slot.FaceNeckBlendTex,
					FaceMirrorAxis = slot.FaceMirrorAxis,
					FaceYawOffsetDegrees = slot.FaceYawOffsetDegrees,
					FaceForwardFlip = slot.FaceForwardFlip,
					FaceSwapSides = slot.FaceSwapSides,
					Detail = slot.Detail,
					DetailTex = slot.DetailTex,
					EyeParallax = slot.EyeParallax,
					Finish = slot.Finish,
					RefinedReflections = slot.RefinedReflections,
					HairHighlightTex = slot.HairHighlightTex,
					HairLightTex = slot.HairLightTex,
					OutfitAoTex = slot.OutfitAoTex,
					ClothShadowTex = slot.ClothShadowTex,
					RampRow = slot.RampRow,
					MaterialIdTex = slot.MaterialIdTex,
					EmissionSource = slot.EmissionSource,
					EmissionMaskTex = slot.EmissionMaskTex,
					EmissionColor = slot.EmissionColor,
					EmissionStrength = slot.EmissionStrength,
				};
			}
		}

		return new ResolvedLookSlot
		{
			Preset = FallbackPreset,
			DoubleSided = FallbackDoubleSided,
			EnableOutline = FallbackEnableOutline,
			IncludeInOutlineMask = true,
			OutlineWidth = FallbackOutlineWidth,
			LineWeight = 1.0f,
			OutlineDepthBias = FallbackOutlineDepthBias,
			SlotName = "fallback",
			SlotIndex = Math.Max(Slots.Count, 0),
			FaceShadowTex = null,
			FaceMirrorAxis = 0.5f,
			FaceYawOffsetDegrees = 0.0f,
			FaceForwardFlip = false,
			FaceSwapSides = false,
			HairHighlightTex = null,
			RampRow = -1,
			MaterialIdTex = null,
			EmissionSource = EmissionSourceKind.Off,
			EmissionMaskTex = null,
			EmissionColor = Colors.White,
			EmissionStrength = 0.0f,
		};
	}
}
