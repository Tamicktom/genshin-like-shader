//* Libraries imports
using Godot;

//* Local imports
//* ...

// Matches detail_mode in genshin_toon.gdshader.
public enum DetailMode
{
	Off = 0,
	Face = 1,
	Iris = 2,
	Surface = 3,
}

// Matches surface_finish in genshin_toon.gdshader. Only Fabric uses detail R/B.
public enum SurfaceFinish
{
	Off = 0,
	Fabric = 1,
	Accessory = 2,
}

public enum EmissionSourceKind
{
	Off = 0,
	AlbedoAlpha = 1,
	MaskTexture = 2,
}

/// <summary>
/// One part of a character look: how to match a mesh, which preset, outline flags.
/// </summary>
[GlobalClass]
public partial class LookSlot : Resource
{
	[Export]
	public string SlotName { get; set; } = "";

	/// <summary>
	/// Case-insensitive wildcards matched against MeshInstance3D.Name (`*face*`).
	/// </summary>
	[Export]
	public string[] NamePatterns { get; set; } = System.Array.Empty<string>();

	/// <summary>
	/// Case-insensitive wildcards matched against albedo texture ResourcePath.
	/// </summary>
	[Export]
	public string[] TexturePatterns { get; set; } = System.Array.Empty<string>();

	/// <summary>Optional additional constraint for surfaces sharing an albedo atlas.</summary>
	[Export]
	public string SourceMaterialName { get; set; } = "";

	[Export]
	public ToonPreset Preset { get; set; }

	[ExportGroup("Flags")]
	[Export]
	public bool DoubleSided { get; set; }

	[Export]
	public bool EnableOutline { get; set; } = true;

	/// <summary>
	/// When true, mesh surfaces matching this slot are placed on the character
	/// outline-mask render layer (see ApplyCharacterLook.CharacterMaskLayer).
	/// Face typically leaves this false so the compositor skips internal face edges.
	/// </summary>
	[Export]
	public bool IncludeInOutlineMask { get; set; } = true;

	[Export(PropertyHint.Range, "0.0,12.0")]
	public float OutlineWidth { get; set; } = 1.25f;

	/// <summary>Slot multiplier for the light-sensitive outline.</summary>
	[Export(PropertyHint.Range, "0.0,2.0,0.05")]
	public float LineWeight { get; set; } = 1.0f;

	/// <summary>
	/// View-space meters. Positive pulls the hull toward the camera (limbs over
	/// cloth); negative pushes it behind nearby surfaces so only the silhouette
	/// survives (faces).
	/// </summary>
	[Export(PropertyHint.Range, "-0.4,0.4")]
	public float OutlineDepthBias { get; set; }

	[ExportGroup("Shadow Ramp")]
	/// <summary>
	/// Ramp row (material ID) for this slot. -1 = use the preset's RampRow.
	/// </summary>
	[Export(PropertyHint.Range, "-1,31")]
	public int RampRow { get; set; } = -1;

	/// <summary>
	/// Per-pixel material ID map (R = id * 32 / 255) for atlases that mix skin,
	/// cloth and metal. Overrides RampRow where bound.
	/// </summary>
	[Export]
	public Texture2D MaterialIdTex { get; set; }

	[ExportGroup("Emission")]
	/// <summary>
	/// Off, AlbedoAlpha (Genshin diffuse alpha = glow mask), or MaskTexture (R of EmissionMaskTex).
	/// </summary>
	[Export]
	public EmissionSourceKind EmissionSource { get; set; } = EmissionSourceKind.Off;

	[Export]
	public Texture2D EmissionMaskTex { get; set; }

	[Export]
	public Color EmissionColor { get; set; } = new Color(1.0f, 1.0f, 1.0f, 1.0f);

	/// <summary>
	/// HDR multiplier on albedo. Above ~1.5 the part crosses the glow threshold and blooms.
	/// </summary>
	[Export(PropertyHint.Range, "0.0,16.0")]
	public float EmissionStrength { get; set; } = 2.5f;

	[ExportGroup("Extra Maps")]
	/// <summary>
	/// Single-channel face lightmap in R. Null = NdotL fallback. Sampled with
	/// mirrored UV when the light is on the left of the head.
	/// </summary>
	[Export]
	public Texture2D FaceShadowTex { get; set; }

	/// <summary>
	/// Optional neck projection: R = blend weight, GB = facial UV. When assigned
	/// with FaceShadowTex, only the mapped skin band receives facial lighting.
	/// </summary>
	[Export]
	public Texture2D FaceNeckBlendTex { get; set; }

	/// <summary>
	/// Horizontal UV symmetry axis of the face island (0.5 = centered).
	/// </summary>
	[Export(PropertyHint.Range, "0.0,1.0")]
	public float FaceMirrorAxis { get; set; } = 0.5f;

	/// <summary>
	/// Extra yaw (degrees) applied to the light XZ projection before face-map
	/// comparison. Positive rotates the light around world Y.
	/// </summary>
	[Export(PropertyHint.Range, "-180.0,180.0")]
	public float FaceYawOffsetDegrees { get; set; }

	/// <summary>
	/// When true, negate head forward for the face angular threshold.
	/// </summary>
	[Export]
	public bool FaceForwardFlip { get; set; }

	/// <summary>
	/// When true, swap left/right light-side selection (mirrored UV).
	/// </summary>
	[Export]
	public bool FaceSwapSides { get; set; }

	/// <summary>
	/// Greyscale hair highlight streak mask. Null = Kajiya-Kay / Phong fallback.
	/// </summary>
	[Export]
	public Texture2D HairHighlightTex { get; set; }

	/// <summary>Local occlusion, root-to-tip weight and crown sheen. Hair only.</summary>
	[Export]
	public Texture2D HairLightTex { get; set; }

	/// <summary>Linear outfit contacts. R front, G back on two-sided cloth.</summary>
	[Export]
	public Texture2D OutfitAoTex { get; set; }

	/// <summary>Signed cloth threshold control. R expands shadow, G expands light.</summary>
	[Export]
	public Texture2D ClothShadowTex { get; set; }

	/// <summary>Linear UV controls. Face uses mirrored UVs, other modes use mesh UVs.</summary>
	[Export]
	public DetailMode Detail { get; set; }

	[Export]
	public Texture2D DetailTex { get; set; }

	/// <summary>View-dependent pupil and catchlight layers on Raiden's iris mesh.</summary>
	[Export]
	public bool EyeParallax { get; set; }

	[Export]
	public SurfaceFinish Finish { get; set; }

	/// <summary>Use the second hair pattern in B or soften polished accessory gold.</summary>
	[Export]
	public bool RefinedReflections { get; set; }

	public bool Matches(string meshName, string texturePath, string materialName)
	{
		if (!string.IsNullOrEmpty(SourceMaterialName) && SourceMaterialName != materialName)
		{
			return false;
		}

		if (AnyPatternMatches(NamePatterns, meshName))
		{
			return true;
		}

		if (!string.IsNullOrEmpty(texturePath) && AnyPatternMatches(TexturePatterns, texturePath))
		{
			return true;
		}

		return false;
	}

	private static bool AnyPatternMatches(string[] patterns, string haystack)
	{
		if (patterns == null)
		{
			return false;
		}

		foreach (string pattern in patterns)
		{
			if (string.IsNullOrEmpty(pattern))
			{
				continue;
			}

			if (haystack.MatchN(pattern))
			{
				return true;
			}
		}

		return false;
	}
}
