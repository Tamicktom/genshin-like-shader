//* Libraries imports
using Godot;

//* Local imports
//* ...

/// <summary>
/// Shader uniform names. Must stay snake_case to match .gdshader files.
/// </summary>
public static class ShaderParams
{
	//* Albedo
	public const string AlbedoColor = "albedo_color";
	public const string AlbedoTexture = "albedo_texture";
	public const string UseAlbedoTexture = "use_albedo_texture";
	public const string TextureLodBias = "texture_lod_bias";
	public const string AlphaScissorThreshold = "alpha_scissor_threshold";
	public const string UseAlphaScissor = "use_alpha_scissor";
	public const string DoubleSided = "double_sided";

	//* Emission (glow parts; source 0 = off)
	public const string EmissionSource = "emission_source";
	public const string EmissionMaskTex = "emission_mask_tex";
	public const string EmissionColor = "emission_color";
	public const string EmissionStrength = "emission_strength";

	//* Cel shading
	public const string ShadowColor = "shadow_color";
	public const string LitColor = "lit_color";
	public const string ShadowThreshold = "shadow_threshold";
	public const string ShadowSmoothness = "shadow_smoothness";
	public const string LightWrap = "light_wrap";
	public const string UseOneSidedStep = "use_one_sided_step";
	public const string CastShadowSoftness = "cast_shadow_softness";
	public const string CastShadowStrength = "cast_shadow_strength";
	public const string LightIntensity = "light_intensity";
	public const string AmbientStrength = "ambient_strength";
	public const string AmbientColor = "ambient_color";
	public const string AmbientMaxBlend = "ambient_max_blend";
	public const string UseSceneLighting = "use_scene_lighting";
	public const string SkyFill = "sky_fill";
	public const string GroundFill = "ground_fill";
	public const string FillStrength = "fill_strength";
	public const string HeadShadowStrength = "head_shadow_strength";
	public const string HeadShadowCoverage = "head_shadow_coverage";
	public const string SunRimStrength = "sun_rim_strength";

	//* Shadow ramp (Genshin-style per-material-ID ramp; off = shadow_color)
	public const string UseShadowRamp = "use_shadow_ramp";
	public const string ShadowRampTex = "shadow_ramp_tex";
	public const string RampRowCount = "ramp_row_count";
	public const string RampRow = "ramp_row";
	public const string MaterialIdTex = "material_id_tex";
	public const string UseMaterialIdTex = "use_material_id_tex";
	public const string RampShadowWidth = "ramp_shadow_width";
	public const string RampCastPosition = "ramp_cast_position";
	public const string RampStrength = "ramp_strength";

	//* Metal matcap (view-space normal; masked by material ID)
	public const string UseMetalMatcap = "use_metal_matcap";
	public const string MetalMatcapTex = "metal_matcap_tex";
	public const string MetalMaterialId = "metal_material_id";
	public const string MetalDarkColor = "metal_dark_color";
	public const string MetalLightColor = "metal_light_color";
	public const string MetalLightBoost = "metal_light_boost";
	public const string MetalStrength = "metal_strength";
	public const string MetalSpecularColor = "metal_specular_color";
	public const string MetalSpecularStrength = "metal_specular_strength";
	public const string MetalShininess = "metal_shininess";

	//* Outer shadow (second terminator band; strength 0 = off)
	public const string OuterShadowColor = "outer_shadow_color";
	public const string OuterShadowOffset = "outer_shadow_offset";
	public const string OuterShadowSmoothness = "outer_shadow_smoothness";
	public const string OuterShadowStrength = "outer_shadow_strength";

	//* Terminator dither (Bayer; strength 0 = off)
	public const string DitherStrength = "dither_strength";
	public const string DitherScale = "dither_scale";

	//* Specular
	public const string SpecularColor = "specular_color";
	public const string SpecularSize = "specular_size";
	public const string SpecularSmoothness = "specular_smoothness";
	public const string SpecularStrength = "specular_strength";
	public const string UseAnisotropicSpecular = "use_anisotropic_specular";
	public const string HairFlowBlend = "hair_flow_blend";
	public const string HairSpecShift = "hair_spec_shift";
	public const string HairSpecSecondary = "hair_spec_secondary";
	public const string HairSpecSecondaryShift = "hair_spec_secondary_shift";
	public const string HairSpecSecondarySize = "hair_spec_secondary_size";

	//* Rim
	public const string RimColor = "rim_color";
	public const string RimPower = "rim_power";
	public const string RimStrength = "rim_strength";

	//* Outline
	public const string UseLineStyle = "use_line_style";
	public const string LineWeight = "line_weight";
	public const string LineLightDirection = "line_light_direction";
	public const string OutlineMaskLayer = "outline_mask_layer";
	public const string OutlineTint = "outline_tint";
	public const string OutlineDarken = "outline_darken";
	public const string OutlineSaturation = "outline_saturation";
	public const string OutlineWidth = "outline_width";
	public const string OutlineDepthBias = "outline_depth_bias";
	public const string UseSmoothNormals = "use_smooth_normals";
	public const string OutlineReferenceDistance = "outline_reference_distance";
	public const string OutlineMinScale = "outline_min_scale";

	//* Extra maps (LookSlot; missing tex = old path)
	public const string FaceShadowTex = "face_shadow_tex";
	public const string UseFaceShadow = "use_face_shadow";
	public const string FaceNeckBlendTex = "face_neck_blend_tex";
	public const string UseFaceNeckBlend = "use_face_neck_blend";
	public const string FaceNeckCenter = "face_neck_center";
	public const string FaceMirrorAxis = "face_mirror_axis";
	public const string FaceShadowSoftness = "face_shadow_softness";
	public const string FaceYawOffset = "face_yaw_offset";
	public const string FaceForwardSign = "face_forward_sign";
	public const string FaceSideSign = "face_side_sign";
	public const string HeadForward = "head_forward";
	public const string HeadRight = "head_right";
	public const string FaceReliefTex = "face_relief_tex";
	public const string UseFaceRelief = "use_face_relief";
	public const string AngularFaceShadow = "angular_face_shadow";
	public const string FaceBands = "face_bands";
	public const string LegacyFaceRelief = "legacy_face_relief";
	public const string FaceLightTex = "face_light_tex";
	public const string UseFaceLight = "use_face_light";
	public const string FringeStrength = "fringe_strength";
	public const string DetailMode = "detail_mode";
	public const string DetailTex = "detail_tex";
	public const string EyeParallax = "eye_parallax";
	public const string SurfaceFinish = "surface_finish";
	public const string SilkStrength = "silk_strength";
	public const string GoldFinishStrength = "gold_finish_strength";
	public const string EnvironmentLighting = "environment_lighting";
	public const string BounceStrength = "bounce_strength";
	public const string BounceFloor = "bounce_floor";
	public const string BounceScreen = "bounce_screen";
	public const string BounceLamp = "bounce_lamp";
	public const string BounceLampColor = "bounce_lamp_color";
	public const string EnvironmentFill = "environment_fill";
	public const string RefinedReflections = "refined_reflections";
	public const string OutfitAoTex = "outfit_ao_tex";
	public const string UseOutfitAo = "use_outfit_ao";
	public const string ClothShadowTex = "cloth_shadow_tex";
	public const string UseClothShadow = "use_cloth_shadow";
	public const string ClothShadowStrength = "cloth_shadow_strength";
	public const string HairLightTex = "hair_light_tex";
	public const string UseHairLight = "use_hair_light";
	public const string HairOcclusionStrength = "hair_occlusion_strength";
	public const string HairSheenStrength = "hair_sheen_strength";
	public const string HairHighlightTex = "hair_highlight_tex";
	public const string UseHairHighlight = "use_hair_highlight";
	public const string HairHighlightBlend = "hair_highlight_blend";
	public const string HairHighlightFresnel = "hair_highlight_fresnel";

	//* Debug diagnostics (0 = production)
	public const string DebugView = "debug_view";
	public const string DebugSlotId = "debug_slot_id";
}
