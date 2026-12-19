shader_type spatial;

render_mode cull_disabled, depth_draw_opaque, diffuse_lambert, specular_disabled, ambient_light_disabled;

group_uniforms Albedo;
uniform vec4 albedo_color : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, filter_linear_mipmap, repeat_disable;
uniform bool use_albedo_texture = true;
uniform float texture_lod_bias : hint_range(-4.0, 4.0) = -0.75;
uniform float alpha_scissor_threshold : hint_range(0.0, 1.0) = 0.5;
uniform bool use_alpha_scissor = false;
// Hair/dress cards need both faces. Body, hands, feet, and the sword do not —
// drawing backfaces on thin meshes reads as see-through.
uniform bool double_sided = false;

group_uniforms Emission;
// 0 = off, 1 = albedo alpha (Genshin diffuse alpha = emission mask), 2 = mask texture R.
uniform int emission_source : hint_range(0, 2) = 0;
uniform sampler2D emission_mask_tex : filter_linear_mipmap, repeat_disable;
uniform vec4 emission_color : source_color = vec4(1.0);
// HDR multiplier on albedo; > 1 pushes the area past the glow threshold.
uniform float emission_strength : hint_range(0.0, 16.0) = 0.0;

group_uniforms CelShading;
uniform vec4 shadow_color : source_color = vec4(0.62, 0.55, 0.78, 1.0);
// Lit-band tint. White = today's albedo × light look; warm/cool tints both bands.
uniform vec4 lit_color : source_color = vec4(1.0);
// Terminator in the wrapped N·L domain. With light_wrap 0.5 that domain is
// Half-Lambert [0, 1] where threshold = (signed_terminator + 1) / 2.
uniform float shadow_threshold : hint_range(0.0, 1.0) = 0.5;
uniform float shadow_smoothness : hint_range(0.001, 0.35) = 0.04;
// Remap of signed N·L: mix(raw, 1, wrap). 0.5 = Half-Lambert.
uniform float light_wrap : hint_range(0.0, 1.0) = 0.5;
// false = two-sided step around threshold (old look); true = one-sided Genshin-style step.
uniform bool use_one_sided_step = false;
// How cast shadows (shadow map) blend into the same cel tint instead of going black.
uniform float cast_shadow_softness : hint_range(0.001, 0.8) = 0.22;
// How much the shadow map darkens this surface. Faces use ~0: the shadow map
// cannot tell self-shadow (hair fringe, nose) from the world, and self-shadow
// on a face reads as jagged noise. The face map owns face shading instead.
uniform float cast_shadow_strength : hint_range(0.0, 1.0) = 1.0;
uniform float light_intensity : hint_range(0.0, 2.0) = 0.75;
uniform float ambient_strength : hint_range(0.0, 1.0) = 0.22;
uniform vec4 ambient_color : source_color = vec4(0.78, 0.8, 0.9, 1.0);
// 0 = additive ambient emission (legacy). 1 = subtract ambient from direct so
// a single key light approximates albedo * max(indirect, direct).
uniform float ambient_max_blend : hint_range(0.0, 1.0) = 1.0;

group_uniforms SceneLighting;
uniform bool environment_lighting = true;
uniform vec3 environment_fill = vec3(1.0);
uniform bool use_scene_lighting = false;
uniform vec4 sky_fill : source_color = vec4(0.5, 0.65, 0.95, 1.0);
uniform vec4 ground_fill : source_color = vec4(0.54, 0.64, 0.7, 1.0);
uniform float fill_strength : hint_range(0.0, 1.0) = 1.0;
// Linear reflectances. Screen W blends the room, lamp W is its power.
uniform float bounce_strength : hint_range(0.0, 2.0) = 0.0;
uniform vec3 bounce_floor;
uniform vec4 bounce_screen;
uniform vec4 bounce_lamp;
uniform vec4 bounce_lamp_color; // RGB and range in metres
uniform float sun_rim_strength : hint_range(0.0, 0.5) = 0.14;

group_uniforms ShadowRamp;
// Genshin-style shadow ramp: each row is one material ID, U runs from deep
// shadow (0) to the terminator (1). Replaces the flat shadow_color when on.
uniform bool use_shadow_ramp = false;
uniform sampler2D shadow_ramp_tex : source_color, filter_linear, repeat_disable;
uniform float ramp_row_count : hint_range(1.0, 32.0) = 8.0;
// Material ID for the whole surface when no per-pixel ID map is bound.
uniform float ramp_row : hint_range(0.0, 31.0) = 0.0;
// Per-pixel material ID in R, encoded as id * 32 / 255 (nearest sampled).
uniform sampler2D material_id_tex : filter_nearest, repeat_disable;
uniform bool use_material_id_tex = false;
// Span (wrapped N·L units below the terminator) mapped across the ramp.
uniform float ramp_shadow_width : hint_range(0.01, 1.0) = 0.35;
// Ramp U used inside cast shadows / for a back-lit face.
uniform float ramp_cast_position : hint_range(0.0, 1.0) = 0.6;
// 0 = legacy shadow_color, 1 = full ramp color.
uniform float ramp_strength : hint_range(0.0, 1.0) = 1.0;

group_uniforms MetalMatcap;
// Genshin metal: a matcap sampled with the view-space normal, only on pixels
// whose material ID (ramp row) is metal_material_id. Multiplies both cel bands.
uniform bool use_metal_matcap = false;
uniform sampler2D metal_matcap_tex : filter_linear, repeat_disable;
uniform float metal_material_id : hint_range(0.0, 31.0) = 4.0;
// Matcap 0 → dark, 1 → light. Light may exceed 1 so the reflection band pops.
uniform vec4 metal_dark_color : source_color = vec4(0.48, 0.4, 0.35, 1.0);
uniform vec4 metal_light_color : source_color = vec4(1.0, 0.95, 0.85, 1.0);
uniform float metal_light_boost : hint_range(0.5, 3.0) = 1.45;
uniform float metal_strength : hint_range(0.0, 1.0) = 1.0;
// Tight stepped Blinn highlight on top (lit band only).
uniform vec4 metal_specular_color : source_color = vec4(1.0, 0.92, 0.75, 1.0);
uniform float metal_specular_strength : hint_range(0.0, 2.0) = 0.7;
uniform float metal_shininess : hint_range(4.0, 256.0) = 64.0;

group_uniforms SurfaceFinish;
// Surface finish uses the existing detail map. G controls polished gold.
// Fabric atlases also carry finish coverage in R and silk weight in B.
uniform int surface_finish : hint_enum("Off", "Fabric", "Accessory") = 0;
uniform float silk_strength : hint_range(0.0, 2.0) = 1.0;
uniform float gold_finish_strength : hint_range(0.0, 1.0) = 1.0;
uniform bool refined_reflections = false;
const int FINISH_FABRIC = 1;
const int FINISH_ACCESSORY = 2;

group_uniforms OuterShadow;
// Thin second terminator band inside the main shadow. Strength 0 = off (current look).
uniform vec4 outer_shadow_color : source_color = vec4(0.5, 0.35, 0.58, 1.0);
uniform float outer_shadow_offset : hint_range(0.0, 0.35) = 0.06;
uniform float outer_shadow_smoothness : hint_range(0.001, 0.2) = 0.02;
uniform float outer_shadow_strength : hint_range(0.0, 1.0) = 0.0;

group_uniforms Dither;
// Ordered Bayer on shade only, gated to the terminator. 0 = today's look.
uniform float dither_strength : hint_range(0.0, 0.08) = 0.0;
// Integer-ish pixel scale of the Bayer matrix (1 = one matrix cell per pixel).
uniform float dither_scale : hint_range(0.25, 4.0) = 1.0;

group_uniforms Specular;
uniform vec4 specular_color : source_color = vec4(1.0, 0.96, 0.92, 1.0);
uniform float specular_size : hint_range(1.0, 256.0) = 48.0;
uniform float specular_smoothness : hint_range(0.001, 0.5) = 0.08;
uniform float specular_strength : hint_range(0.0, 1.0) = 0.18;
// Hair: elongated Kajiya-Kay bands instead of isotropic plastic blobs.
uniform bool use_anisotropic_specular = false;
// 0 = mesh TANGENT (U), 1 = BINORMAL (V / typical strand flow).
uniform float hair_flow_blend : hint_range(0.0, 1.0) = 1.0;
uniform float hair_spec_shift : hint_range(-1.0, 1.0) = 0.08;
uniform float hair_spec_secondary : hint_range(0.0, 1.0) = 0.4;
uniform float hair_spec_secondary_shift : hint_range(-1.0, 1.0) = -0.12;
uniform float hair_spec_secondary_size : hint_range(1.0, 256.0) = 24.0;

group_uniforms Rim;
uniform vec4 rim_color : source_color = vec4(0.7, 0.78, 1.0, 1.0);
uniform float rim_power : hint_range(0.5, 8.0) = 4.0;
uniform float rim_strength : hint_range(0.0, 1.0) = 0.18;

group_uniforms ExtraMaps;
// Single-channel face lightmap in R (data, not sRGB). Sampled with mirrored UV
// when the light is on the left. Off = mesh NdotL.
uniform sampler2D face_shadow_tex : filter_linear, repeat_disable;
uniform bool use_face_shadow = false;
// Scene visibility is shared by the face and its projected neck band.
// Keep geometric self-shadow out of the authored face map.
uniform float head_shadow_coverage : hint_range(0.0, 1.0) = 0.0;
uniform float head_shadow_strength : hint_range(0.0, 1.0) = 0.0;
// R: fringe, G: lid/jaw contact, B: legacy threshold, A: full angular threshold.
uniform sampler2D face_light_tex : filter_linear, repeat_disable;
uniform bool use_face_light = false;
// R/A: current/legacy mirrored cheek. G/B: legacy glint and underside in fixed UVs.
uniform sampler2D face_relief_tex : filter_linear, repeat_disable;
uniform bool use_face_relief = false;
uniform bool face_bands = false;
uniform bool angular_face_shadow = false;
uniform bool legacy_face_relief = false;
uniform float fringe_strength : hint_range(0.0, 1.0) = 0.78;
// Neck-only projection: R = facial blend weight, GB = UV on face_shadow_tex.
// Uses the face ramp (row 7) at the seam and fades back into body shading below.
uniform sampler2D face_neck_blend_tex : filter_linear, repeat_disable;
uniform bool use_face_neck_blend = false;
uniform vec3 face_neck_center = vec3(0.0);
// Horizontal UV symmetry axis of the face island (0.5 = centered).
uniform float face_mirror_axis : hint_range(0.0, 1.0) = 0.5;
// Softness for face map comparison. Independent of body shadow_smoothness.
uniform float face_shadow_softness : hint_range(0.001, 0.35) = 0.04;
// Extra yaw (radians) applied to light XZ before face dots.
uniform float face_yaw_offset = 0.0;
// +1 / -1. Negate to flip head forward for the angular threshold.
uniform float face_forward_sign = 1.0;
// +1 / -1. Negate to swap left/right mirrored-UV selection.
uniform float face_side_sign = 1.0;
uniform vec3 head_forward = vec3(0.0, 0.0, 1.0);
uniform vec3 head_right = vec3(1.0, 0.0, 0.0);
// Greyscale hair streak mask (data, not sRGB). Off = Kajiya-Kay / Phong.
uniform sampler2D hair_highlight_tex : filter_linear, repeat_disable;
uniform bool use_hair_highlight = false;
// Per-lock controls in the hair atlas, separate from the shared accessory slot.
uniform sampler2D hair_light_tex : filter_linear, repeat_disable;
uniform bool use_hair_light = false;
uniform float hair_occlusion_strength : hint_range(0.0, 1.0) = 0.85;
uniform float hair_sheen_strength : hint_range(0.0, 2.0) = 1.0;
// 0 = keep anisotropic/Phong, 1 = replace with mask * shade * (1 - fresnel).
uniform float hair_highlight_blend : hint_range(0.0, 1.0) = 1.0;
uniform float hair_highlight_fresnel : hint_range(0.5, 8.0) = 5.0;

// Baked local contacts. Double-sided cloth has independent front and back weights.
uniform sampler2D outfit_ao_tex : filter_linear, repeat_disable;
uniform bool use_outfit_ao = false;
uniform float outfit_ao_strength : hint_range(0.0, 1.0) = 0.9;

// Signed shift of the directional cel threshold on cloth only.
uniform sampler2D cloth_shadow_tex : filter_linear, repeat_disable;
uniform bool use_cloth_shadow = false;
uniform float cloth_shadow_strength : hint_range(0.0, 2.0) = 1.0;

// Optional per-slot linear control map. Face uses the light-facing UV in
// light(); iris and surface read the shared atlas in fragment().
uniform int detail_mode : hint_enum("Off", "Face", "Iris", "Surface") = 0;
uniform sampler2D detail_tex : filter_linear, repeat_disable;
uniform bool eye_parallax = false;
const int DETAIL_FACE = 1;
const int DETAIL_IRIS = 2;
const int DETAIL_SURFACE = 3;

// The dedicated character camera stores coverage in alpha and styled lines in red.
uniform uint outline_mask_layer = 0u;
uniform bool use_line_style = false;

group_uniforms Debug;
// 0 = production. Non-zero replaces lighting with a raw diagnostic signal:
// 1 signed N·L (as 0.5*raw+0.5), 2 wrapped N·L, 3 shade, 4 cast_shade,
// 5 face map value, 6 face angular threshold, 7 slot ID palette,
// 8 shadow-ramp U, 9 shadow-ramp color (full shadow), 10 material ID palette,
// 11 metal mask × matcap value, 12 face/neck transition weight, 13 UV controls.
// 14 hemispherical fill, 15 directional rim mask, 16 fringe / contact / upper iris.
// 17 hair occlusion / tint weight / crown band, 18 outfit contact weight.
// 19 leaves the fill black to isolate the white outline hull.
// 20 finish weights, 21 active reflections (R gold, G silk, B matte).
// 22 external shadow weight on face and neck.
// 23 nose shadow, compact glint, elevation response.
// 24 applied cloth bias (R expands shadow, G expands light).
// 25 refined hair strokes, broad gold band and narrow flash.
// 26 local diffuse light before albedo.
// 27 indirect diffuse before albedo, amplified four times.
// 28 iris disk, pupil and catchlights.
uniform int debug_view : hint_range(0, 28) = 0;
// Slot index uploaded per material so mismatched presets are visible.
uniform float debug_slot_id : hint_range(0.0, 8.0) = 0.0;

// Passed fragment → light (TANGENT/BINORMAL/UV/FRAGCOORD are not available inside light()).
varying float v_mask_pass;
varying vec3 v_tangent;
varying vec3 v_binormal;
varying vec2 v_uv;
varying vec2 v_fragcoord;
// Ramp row (material ID) resolved in fragment().
varying float v_ramp_row;
varying float v_neck_side;
varying vec3 v_detail;
varying vec4 v_hair;
varying float v_outfit_ao;
varying vec3 v_ambient;
varying vec3 v_bounce; // sky, floor, lantern pool weights

// The 1024px head atlas has four disconnected mesh islands per eye.
// Use the gaps between islands so every vertex in a layer moves together.
float eye_depth(vec2 uv) {
	vec2 p = uv * 1024.0;
	if (p.x > 982.0 && p.y > 181.0) return -0.019; // recessed pupil
	if (p.x < 884.0 && p.y > 186.0) return 0.029; // white reflection
	if (p.x < 928.0 && p.y > 208.0) return 0.018; // lavender reflection
	return 0.0;
}

void vertex() {
	if (eye_parallax && detail_mode == DETAIL_IRIS) {
		// One view direction for both eyes. Keep the lid and iris rim fixed.
		mat3 to_model = transpose(mat3(MODEL_MATRIX));
		vec3 view_axis = normalize(to_model * MAIN_CAM_INV_VIEW_MATRIX[2].xyz);
		vec3 forward = normalize(to_model * head_forward);
		vec3 lateral = view_axis - dot(view_axis, forward) * forward;
		// Plane normals fitted to the two iris disks in the supplied mesh.
		// Project along each disk to avoid burying the far pupil under it.
		vec3 axis = VERTEX.x < 0.3 ? vec3(0.369, -0.262, 0.892) : vec3(0.704, -0.229, 0.673);
		float facing = smoothstep(0.42, 0.82, dot(view_axis, axis));
		vec3 slide = lateral - axis * dot(axis, lateral);
		// The outer reflection has very little clearance at three-quarter views.
		// Return to the mesh's own depth as the head reaches profile.
		float depth = eye_depth(UV);
		float fade = smoothstep(0.48, depth > 0.0 ? 0.89 : 0.76, dot(view_axis, forward));
		VERTEX -= slide * depth * facing * fade;
	}
}

bool skin_or_face(float row) {
	return row < 0.5 || abs(row - 7.0) < 0.5;
}

// Limit colour spill from saturated grass. Up is world space even when
// the character rotates or the camera looks down onto the crown.
vec3 hemisphere(vec3 n, float row) {
	float up = clamp(0.5 + 0.5 * n.y, 0.0, 1.0);
	float room = bounce_screen.w * min(1.0, bounce_strength);
	vec3 sky = mix(sky_fill.rgb, bounce_screen.rgb, room);
	vec3 ground = mix(ground_fill.rgb, bounce_floor, room);
	// Separate the hue of the visible backdrop from the diffuse light level.
	sky /= max(max(sky.r, sky.g), max(sky.b, 0.12));
	ground /= max(max(ground.r, ground.g), max(ground.b, 0.12));
	vec3 top = mix(vec3(1.0), sky, 0.76);
	vec3 bottom = mix(vec3(1.0), ground, 0.45) * 0.48;
	// Keep face and skin flat across the modeled nose and projected neck.
	return mix(bottom, top, skin_or_face(row) ? 0.54 : up);
}

// Broad diffuse response from the upper hemisphere and the floor below
// this point. Ignore sculpted skin normals across the face/neck interface.
vec3 bounce_sources(vec3 world, vec3 n, float row) {
	bool skin = skin_or_face(row);
	float up = skin ? 0.52 : smoothstep(-0.92, 0.92, n.y);
	float height = smoothstep(0.0, 2.1, world.y);
	float downward = (1.0 - 0.75 * up) * mix(1.0, 0.44, height);
	float pool = 0.0;
	if (bounce_lamp.w > 0.0) {
		vec3 ray = bounce_lamp.xyz - vec3(world.x, 0.0, world.z);
		float range = max(bounce_lamp_color.w, 0.01);
		float falloff = max(1.0 - dot(ray, ray) / (range * range), 0.0);
		pool = bounce_lamp.w * downward * falloff * falloff;
	}
	return vec3(0.18 + 0.72 * up, downward, pool);
}

// Project the sun onto the view plane. Its length fades the highlight
// at exact front/back alignment, where there is no preferred screen side.
float sun_edge(vec3 n, vec3 v, vec3 l) {
	float vl = dot(v, l);
	float facing = abs(dot(n, v));
	float towards_sun = dot(n, l - v * vl);
	float edge = 1.0 - smoothstep(0.16, 0.29, facing);
	float side = smoothstep(0.12, 0.78, towards_sun);
	float back = 1.0 - smoothstep(-0.65, 0.78, vl);
	return edge * side * back;
}

// 4x4 Bayer matrix, values normalized to [0, 1).
float bayer4(vec2 frag_xy) {
	ivec2 p = ivec2(mod(floor(frag_xy), 4.0));
	int index = p.y * 4 + p.x;
	// Standard ordered dither thresholds / 16.
	const float[16] bayer = float[16](
		0.0 / 16.0, 8.0 / 16.0, 2.0 / 16.0, 10.0 / 16.0,
		12.0 / 16.0, 4.0 / 16.0, 14.0 / 16.0, 6.0 / 16.0,
		3.0 / 16.0, 11.0 / 16.0, 1.0 / 16.0, 9.0 / 16.0,
		15.0 / 16.0, 7.0 / 16.0, 13.0 / 16.0, 5.0 / 16.0
	);
	return bayer[index];
}

// The iris has a strong ambient floor. Shade the upper crescent before
// both light paths and leave the separate catchlight islands untouched.
float upper_lid(float eye) {
	return 1.0 - smoothstep(0.13, 0.5, eye);
}

void fragment() {
	v_tangent = TANGENT;
	v_binormal = BINORMAL;
	v_uv = UV;
	v_fragcoord = FRAGCOORD.xy;
	v_neck_side = 0.0;
	if (use_face_neck_blend) {
		v_neck_side = dot((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz - face_neck_center, head_right);
	}
	v_ramp_row = ramp_row;
	if (use_material_id_tex) {
		v_ramp_row = floor(texture(material_id_tex, UV).r * 255.0 / 32.0 + 0.5);
	}

	if (!double_sided && !FRONT_FACING) {
		discard;
	}

	vec4 tex = use_albedo_texture ? texture(albedo_texture, UV, texture_lod_bias) : vec4(1.0);
	vec4 base = albedo_color * tex;

	// Use discard instead of writing ALPHA. Any ALPHA write marks the whole
	// shader as transparent in Godot and breaks depth sorting between meshes.
	if (use_alpha_scissor && base.a < alpha_scissor_threshold) {
		discard;
	}

	ALBEDO = base.rgb;
	v_outfit_ao = 0.0;
	if (use_outfit_ao && !skin_or_face(v_ramp_row)) {
		vec2 contacts = texture(outfit_ao_tex, UV).rg;
		float ao = FRONT_FACING ? contacts.r : contacts.g;
		// Keep flat fabric clean and compress the deepest folds into one cool tone.
		float strength = abs(v_ramp_row - metal_material_id) < 0.5 ? 0.45 : 1.0;
		float fold = 0.42 * smoothstep(0.07, 0.26, ao) + 0.58 * smoothstep(0.34, 0.51, ao);
		v_outfit_ao = fold * strength * outfit_ao_strength;
		ALBEDO *= vec3(1.0) - vec3(0.46, 0.53, 0.32) * v_outfit_ao;
	}
	v_hair = vec4(0.0);
	if (use_hair_light && abs(v_ramp_row - 1.0) < 0.5) {
		v_hair.rgb = texture(hair_light_tex, UV).rgb;
		// Extract violet streaks from this GLB's linear albedo. The legacy
		// mask places a rectangular accessory highlight on the temple.
		v_hair.a = smoothstep(0.22, 0.58, tex.b);
		v_hair.r = smoothstep(0.015, 0.39, v_hair.r) * hair_occlusion_strength;
		// Tint before the ambient floor so even the dark side retains depth.
		vec3 tint = mix(vec3(0.78, 0.76, 1.03), vec3(1.54, 1.14, 1.45), v_hair.g);
		ALBEDO *= tint * (vec3(1.0) - vec3(0.51, 0.57, 0.40) * v_hair.r);
	}
	v_detail = vec3(0.0);
	if (detail_mode == DETAIL_IRIS || detail_mode == DETAIL_SURFACE) {
		v_detail = texture(detail_tex, UV).rgb;
	}
	if (detail_mode == DETAIL_IRIS) {
		// B: lid occlusion below 0.5, lower iris above, separate catchlight islands.
		float eye = v_detail.b;
		float glint = smoothstep(0.85, 1.0, eye);
		float lower = smoothstep(0.505, 0.83, eye) * (1.0 - glint);
		ALBEDO *= mix(vec3(0.54, 0.45, 0.72), vec3(1.0), smoothstep(0.04, 0.5, eye));
		ALBEDO *= vec3(1.0) + lower * vec3(0.17, 0.26, 0.28);
		if (use_face_light) {
			ALBEDO *= vec3(1.0) - vec3(0.34, 0.42, 0.20) * upper_lid(eye);
		}
		ALBEDO = mix(ALBEDO, vec3(1.0), 0.75 * glint);
	}
	ROUGHNESS = 1.0;
	METALLIC = 0.0;
	SPECULAR = 0.0;

	// Gentle flat fill — keep this low so lit areas are not washed out.
	// Combined with ambient_max_blend in light() to approximate max(indirect, direct).
	v_bounce = vec3(0.0);
	v_ambient = ambient_color.rgb * ambient_strength;
	if (use_scene_lighting) {
		vec3 up_normal = mat3(INV_VIEW_MATRIX) * NORMAL;
		if (bounce_strength > 0.0 && fill_strength > 0.0) {
			v_bounce = bounce_sources((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, up_normal, v_ramp_row);
		}
		v_ambient = mix(v_ambient, hemisphere(up_normal, v_ramp_row) * ambient_strength, fill_strength);
	}
	if (environment_lighting) {
		// Preserve some of the painted eye contrast in low light.
		v_ambient *= detail_mode == DETAIL_IRIS ? mix(vec3(1.0), environment_fill, 0.48) : environment_fill;
	}
	EMISSION = ALBEDO * v_ambient;

	if (emission_source != 0 && emission_strength > 0.0) {
		float mask = emission_source == 1 ? tex.a : texture(emission_mask_tex, UV).r;
		// Soft gate: Genshin masks carry low-value noise (alpha 1–4) outside the glow parts.
		mask = smoothstep(0.2, 0.9, mask);
		EMISSION += base.rgb * emission_color.rgb * emission_strength * mask;
	}

	// Debug views need a clean signal: albedo multiplies DIFFUSE_LIGHT and
	// ambient emission would wash grayscale diagnostics.
	if (debug_view != 0) {
		ALBEDO = vec3(1.0);
		EMISSION = vec3(0.0);
	}

	v_mask_pass = float(CAMERA_VISIBLE_LAYERS == outline_mask_layer);
	if (v_mask_pass > 0.5) {
		ALBEDO = vec3(0.0);
		EMISSION = vec3(float(use_line_style), 0.0, 0.0);
	}

	// Do not write DEPTH in this shader. A conditional DEPTH assignment still
	// disables early-Z / MSAA coverage and stipples every mesh that shares
	// genshin_toon (ground, cloth, hair). Face inner-ink is suppressed by the
	// compositor's relative depth threshold instead.
}

vec3 slot_debug_color(float slot_id) {
	int id = int(slot_id + 0.5);
	if (id == 0) {
		return vec3(1.0, 0.2, 0.2);
	}
	if (id == 1) {
		return vec3(1.0, 0.7, 0.15);
	}
	if (id == 2) {
		return vec3(0.95, 0.95, 0.2);
	}
	if (id == 3) {
		return vec3(0.25, 0.85, 0.3);
	}
	if (id == 4) {
		return vec3(0.25, 0.7, 1.0);
	}
	if (id == 5) {
		return vec3(0.65, 0.35, 1.0);
	}
	if (id == 6) {
		return vec3(1.0, 0.4, 0.85);
	}
	if (id == 8) {
		return vec3(0.05, 0.85, 0.75);
	}
	return vec3(0.55, 0.55, 0.55);
}

bool cloth_row(float row) {
	return row == 2.0 || row == 3.0 || row == 5.0;
}

// Neither hair nor eyes use the fabric channels of their shared atlas.
vec3 finish_weights(float row, vec3 detail) {
	if (surface_finish == 0 || skin_or_face(row)) {
		return vec3(0.0);
	}
	if (abs(row - metal_material_id) < 0.5) {
		float coverage = surface_finish == FINISH_FABRIC ? detail.r : 1.0;
		return vec3(coverage * gold_finish_strength, 0.0, 0.0);
	}
	if (surface_finish == FINISH_FABRIC && cloth_row(row)) {
		// Keep red backing matte where it meets the padded edge of the sash.
		float silk = row == 5.0 ? min(detail.b, 0.12) : detail.b;
		return vec3(0.0, silk, 1.0 - silk) * detail.r;
	}
	return vec3(0.0);
}

// Half-vector lobes. The silk band stretches along the weave. Squaring
// the across-weave projection keeps mirrored UV islands consistent.
vec3 finish_reflections(vec3 weights, float nh, float across, float shade,
		float matcap, float polish, float occlusion, float metal_lobe) {
	float exposed = shade * (1.0 - 0.82 * occlusion);
	float weave = nh - 0.40 * across * across;
	float silk = 0.32 * smoothstep(0.26, 0.76, weave)
		+ 0.44 * smoothstep(0.60, 0.78, weave)
		+ 0.24 * (1.0 - smoothstep(0.025, 0.12, abs(weave - 0.72)));
	float matte = smoothstep(0.34, 0.97, nh);
	float flash = smoothstep(0.18, 0.76, metal_lobe);
	float band = smoothstep(0.51, 0.81, matcap) * smoothstep(0.36, 0.88, nh);
	float gold = mix(0.20, 0.99, polish) * (0.59 * flash + 0.41 * band);
	return weights * vec3(gold, silk * silk_strength, matte) * exposed;
}

void light() {
	// Keep distance falloff continuous. Only the key drives the face map,
	// cel terminator, ambient subtraction, rim and material highlights.
	if (!LIGHT_IS_DIRECTIONAL) {
		if (environment_lighting && v_mask_pass < 0.5 && detail_mode != DETAIL_IRIS
				&& (debug_view == 0 || debug_view == 26)) {
			vec3 flux = LIGHT_COLOR * ATTENUATION;
			float peak = max(max(flux.r, flux.g), flux.b);
			// Use the same response on both sides of the face / neck boundary.
			float wrap = skin_or_face(v_ramp_row) ? 0.64 : smoothstep(-0.55, 0.8, dot(NORMAL, LIGHT));
			DIFFUSE_LIGHT += 0.86 * wrap * flux / (1.0 + peak);
		}
	} else if (debug_view != 26) {
		float soft = max(shadow_smoothness, 0.001);
		float face_soft = max(face_shadow_softness, 0.001);
		float wrap_ndl;
		float ndl_shade;
		float signed_ndl = dot(NORMAL, LIGHT);
		float face_map_value = 0.0;
		float face_angle = 0.0;
		float ramp_u = 1.0;
		vec3 detail = v_detail;
		float fringe = 0.0;
		float contact = 0.0;
		bool relief = use_face_relief && use_face_light;
		float elevation = 0.0;
		float nose_shadow = 0.0;
		float nose_glint = 0.0;

		vec3 neck_projection = vec3(0.0);
		if (use_face_neck_blend && abs(v_ramp_row) < 0.5) {
			neck_projection = texture(face_neck_blend_tex, v_uv).rgb;
		}
		float neck_blend = neck_projection.r;
		float face_weight = use_face_shadow ? 1.0 : neck_blend;
		// Genshin-style cast shadows: remap shadow-map attenuation into the same
		// cel band. Multiplying DIFFUSE by ATTENUATION would crush shadowed areas
		// to black/ambient instead of the cool shadow tint.
		// Widen the remap with fwidth so the silhouette tracks screen pixels
		// instead of crawling across shadow-map texels as the caster rotates.
		float cast_soft = max(cast_shadow_softness, 0.001);
		float cast_aa = max(cast_soft, fwidth(ATTENUATION) * 1.5);
		float cast_shade = mix(1.0, smoothstep(0.0, cast_aa, ATTENUATION), cast_shadow_strength * (1.0 - neck_blend));

		// Offset the cut and ramp together. Fully cast shadows ignore the map.
		float cloth_bias = 0.0;
		if (use_cloth_shadow && cloth_row(v_ramp_row)) {
			vec2 control = texture(cloth_shadow_tex, v_uv).rg;
			cloth_bias = (control.r - control.g) * cloth_shadow_strength * cast_shade;
		}
		float body_threshold = shadow_threshold + 0.12 * cloth_bias;
		// Preserve the body's normal lighting outside the projected neck band.
		float body_wrap = mix(signed_ndl, 1.0, light_wrap) - 0.085 * v_hair.r;
		float body_shade = use_one_sided_step
			? smoothstep(0.0, soft, body_wrap - body_threshold)
			: smoothstep(body_threshold - soft, body_threshold + soft, body_wrap);
		float body_ramp_u = clamp(1.0 - (body_threshold - body_wrap) / max(ramp_shadow_width, 0.01), 0.0, 1.0);
		wrap_ndl = body_wrap;
		ndl_shade = body_shade;
		ramp_u = body_ramp_u;

		if (face_weight > 0.0) {
			// URP-compatible face lightmap: one directional gradient in R, mirrored
			// by light side. LIGHT is view-space; convert to world for head axes.
			vec3 light_world = normalize((INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz);
			vec2 light_xz = length(light_world.xz) > 0.0001 ? normalize(light_world.xz) : normalize(head_forward.xz);
			// Rotate light around Y by face_yaw_offset (radians).
			float cy = cos(face_yaw_offset);
			float sy = sin(face_yaw_offset);
			light_xz = vec2(cy * light_xz.x - sy * light_xz.y, sy * light_xz.x + cy * light_xz.y);

			vec2 forward_xz = normalize(head_forward.xz);
			vec2 right_xz = normalize(head_right.xz);

			float dot_f = face_forward_sign * dot(forward_xz, light_xz);
			float dot_r = clamp(face_side_sign * dot(right_xz, light_xz), -1.0, 1.0);
			// Legacy maps fade the lit half out just past 90°.
			float front = smoothstep(-2.0 * face_soft, 0.0, dot_f);
			bool bands = face_bands && relief;
			bool angular = bands && angular_face_shadow && !legacy_face_relief;
			bool rear = bands && !angular && dot_f < 0.0;
			float side = 0.0;
			if (angular) {
				// One monotonic threshold for both halves of the head rotation.
				face_angle = clamp(0.5 - 0.5 * dot_f, 0.03, 0.97);
				front = 1.0 - smoothstep(0.5, 0.72, face_angle);
			} else if (bands) {
				// Read the far-cheek SDF in reverse from the other side for backlight.
				// Hold a common centre contour across 80–100° on both sweeps.
				float angle = degrees(acos(clamp(abs(dot_f), 0.0, 1.0)));
				float sweep = smoothstep(34.0, 80.0, angle);
				face_angle = mix(-face_soft, 1.0, sweep);
				side = smoothstep(0.65, 1.0, sweep);
				front = rear ? sweep : 1.0;
			} else {
				float dot_r_acos = (acos(dot_r) / PI) * 2.0;
				face_angle = (dot_r < 0.0) ? (dot_r_acos - 1.0) : (1.0 - dot_r_acos);
			}

			vec2 base_face_uv = use_face_shadow ? v_uv : neck_projection.gb;
			if (!use_face_shadow && v_neck_side < 0.0) {
				base_face_uv.x = 2.0 * face_mirror_axis - base_face_uv.x;
			}
			vec2 face_uv = vec2(2.0 * face_mirror_axis - base_face_uv.x, base_face_uv.y);
			vec2 sample_uv = ((dot_r < 0.0) != rear) ? face_uv : base_face_uv;
			face_map_value = angular ? texture(face_light_tex, sample_uv).a : texture(face_shadow_tex, sample_uv).r;
			float edge_soft = face_soft;
			if (use_face_light) {
				// The jaw straddles the seam. Sample the same fixed contact
				// pattern on both sides and fade it with the neck projection.
				contact = texture(face_light_tex, base_face_uv).g * face_weight;
				vec3 up = normalize(cross(head_forward, head_right));
				vec2 sun = vec2(dot(light_world, head_right), dot(light_world, up));
				if (relief) {
					// Keep the jaw projection continuous and fade the direct response under cover.
					float visible = 1.0 - head_shadow_coverage * head_shadow_strength;
					elevation = smoothstep(0.16, 0.96, sun.y) * visible;
					// Extend the existing under-chin contact toward the jawline, stopping
					// below the mouth. Use the projected UV on the neck as well.
					float chin = 1.0 - smoothstep(0.27, 0.32, base_face_uv.y);
					float raised = texture(face_light_tex, base_face_uv - vec2(0.0, 0.046)).g;
					contact = mix(contact, max(contact, raised * face_weight), chin * elevation);
					contact *= 1.0 + 0.55 * elevation;
					if (use_face_shadow && detail_mode == DETAIL_FACE) {
						// The albedo already has a painted highlight. Only older
						// comparisons add a second, moving specular spot.
						if (!bands || legacy_face_relief) {
							vec2 peak = base_face_uv - vec2(0.007 * sun.x, 0.005 * elevation);
							nose_glint = texture(face_relief_tex, peak).g * (0.30 + 0.70 * visible);
						}
						// The angular map already shades the side of the nose.
						// Keep the moving underside closer to the tip.
						vec2 foot = base_face_uv + vec2((angular ? 0.009 : 0.014) * sun.x, 0.010 * elevation);
						nose_shadow = texture(face_relief_tex, foot).b * (0.25 + 0.68 * elevation) * visible * front;
					}
				}
				if (use_face_shadow) {
					// Project toward the sun in the tilted head frame. Hair does
					// not mirror when the key crosses the centre of the face.
					vec2 offset = sun * vec2(0.036, 0.051) + vec2(0.0, 0.005);
					float coverage = texture(face_light_tex, base_face_uv + offset).r;
					float forehead = smoothstep(0.55, 0.595, base_face_uv.y);
					fringe = coverage * forehead * smoothstep(-0.18, 0.17, dot_f);
				}
			}
			if (!angular && use_face_shadow && detail_mode == DETAIL_FACE) {
				// R: artist threshold. G: blend back to the mesh bake at the jaw.
				// Keep the original front/back fade independent of edge definition.
				detail = texture(detail_tex, sample_uv).rgb;
				float threshold = detail.r;
				if (relief) {
					vec4 contours = texture(face_relief_tex, sample_uv);
					threshold = bands && !legacy_face_relief ? contours.r : contours.a;
					// Let the far cheek turn away a little sooner under a high key.
					// The baked jaw and the fully lit side keep their original cut.
					face_angle += 0.055 * elevation * detail.g * smoothstep(0.05, 0.5, face_angle) * (1.0 - side);
				} else if (use_face_light) {
					threshold = texture(face_light_tex, sample_uv).b;
				}
				face_map_value = mix(face_map_value, threshold, detail.g);
				edge_soft *= mix(1.0, use_face_light ? 0.46 : 0.35, detail.g);
			}

			// Soft comparison against the face map. Cap the threshold so texels baked
			// at 1 ("lit until the light is fully to the side") stay lit at 90°.
			float face_cut = min(face_angle, 1.0 - edge_soft);
			if (angular) {
				// The alpha map covers the entire face and projected neck. Mirror
				// only by light side, keeping the under-eye shape through 90°.
				float delta = face_map_value - face_angle;
				ndl_shade = 1.0 / (1.0 + exp(-100.0 * delta));
				float jaw = 1.0 - smoothstep(0.23, 0.34, base_face_uv.y);
				ndl_shade *= 1.0 - 0.32 * jaw * (1.0 - abs(dot_f));
				ramp_u = clamp(1.0 + delta / max(ramp_shadow_width, 0.01), 0.0, 1.0);
			} else if (bands) {
				// One shallow turn at the nose. Use the same signed distance on
				// the projected jaw so neither the colour nor the cut flips at 90°.
				float tip = 1.0 - smoothstep(0.0, 0.044, abs(base_face_uv.y - 0.453));
				float x = (dot_r < 0.0 ? face_uv.x : base_face_uv.x) - face_mirror_axis;
				float centre = 2.4 * (x + (0.008 - 0.012 * elevation) * tip);
				float distance_to_cut = (face_map_value - face_cut) * (rear ? -1.0 : 1.0);
				distance_to_cut = mix(distance_to_cut, centre, side);
				edge_soft *= 1.0 - 0.40 * side;
				ndl_shade = smoothstep(-edge_soft, edge_soft, distance_to_cut);
				// Grazing light reaches the cheek more readily than the underside
				// of the jaw. Continue this attenuation into the projected neck.
				float jaw = 1.0 - smoothstep(0.23, 0.34, base_face_uv.y);
				ndl_shade *= 1.0 - 0.32 * jaw * side;
				ramp_u = clamp(1.0 + distance_to_cut / max(ramp_shadow_width, 0.01), 0.0, 1.0);
			} else {
				ndl_shade = smoothstep(-edge_soft, edge_soft, face_map_value - face_cut) * front;
				ramp_u = clamp(1.0 - (face_angle - face_map_value) / max(ramp_shadow_width, 0.01), 0.0, 1.0);
				ramp_u = min(ramp_u, mix(ramp_cast_position, 1.0, front));
			}
			// Outer band uses the map value as its "wrap" source so strength 0 still no-ops.
			wrap_ndl = mix(body_wrap, face_map_value, face_weight);
			ndl_shade = mix(body_shade, ndl_shade, face_weight);
			ramp_u = mix(body_ramp_u, ramp_u, face_weight);
		}

		// Merge the fringe into the cel band without doubling the far-cheek shade.
		float shade = min(ndl_shade, cast_shade);
		shade = min(shade, 1.0 - fringe * fringe_strength);
		shade = min(shade, 1.0 - nose_shadow);
		// The shadow map already covers (1 - neck_blend). Supply the missing
		// face share once, retaining a little of the painted cheek in full shade.
		float head_shadow = head_shadow_coverage * head_shadow_strength * face_weight;
		if (head_shadow > 0.0) {
			cast_shade = max(0.0, cast_shade - head_shadow);
			shade = min(shade, cast_shade + 0.12 * head_shadow);
		}
		// Cast shadows sit at a fixed ramp position instead of the deep end.
		ramp_u = min(ramp_u, mix(ramp_cast_position, 1.0, cast_shade));

		// Metal matcap (view-space normal → sphere UV). Mask = this pixel's material ID.
		float metal_mask = 0.0;
		float metal_value = 0.0;
		if (use_metal_matcap) {
			metal_mask = (1.0 - step(0.5, abs(v_ramp_row - metal_material_id))) * metal_strength;
			vec2 matcap_uv = vec2(NORMAL.x, -NORMAL.y) * 0.5 + 0.5;
			metal_value = texture(metal_matcap_tex, matcap_uv).r;
		}

		vec3 shadow_rgb = shadow_color.rgb;
		if (use_shadow_ramp) {
			float row_v = (clamp(v_ramp_row, 0.0, ramp_row_count - 1.0) + 0.5) / ramp_row_count;
			vec3 ramp_rgb = texture(shadow_ramp_tex, vec2(clamp(ramp_u, 0.002, 0.998), row_v)).rgb;
			if (neck_blend > 0.0) {
				vec3 face_ramp_rgb = texture(shadow_ramp_tex, vec2(clamp(ramp_u, 0.002, 0.998), 7.5 / ramp_row_count)).rgb;
				ramp_rgb = mix(ramp_rgb, face_ramp_rgb, neck_blend);
			}
			shadow_rgb = mix(shadow_color.rgb, ramp_rgb, ramp_strength);
		}

		if (use_face_light) {
			// Warm the shadow across the cheek and the adjoining neck band.
			shadow_rgb *= mix(vec3(1.0), vec3(1.07, 0.985, 0.955), face_weight);
		}

		if (use_hair_light && abs(v_ramp_row - 1.0) < 0.5) {
			shadow_rgb *= mix(vec3(1.06, 0.94, 1.16), vec3(1.30, 1.04, 1.14), v_hair.g);
		}

		// Ordered dither only across the terminator (peaks at shade = 0.5).
		// Strength 0 is a no-op so old presets stay identical.
		float dither_band = 4.0 * shade * (1.0 - shade);
		float dither = (bayer4(v_fragcoord * dither_scale) - 0.5) * dither_strength * dither_band;
		shade = clamp(shade + dither, 0.0, 1.0);
		float sun_mask = 0.0;
		if (use_scene_lighting && sun_rim_strength > 0.0 && !skin_or_face(v_ramp_row)) {
			sun_mask = sun_edge(NORMAL, VIEW, LIGHT) * cast_shade;
		}

		vec3 half_dir = normalize(VIEW + LIGHT);
		float nh = clamp(dot(NORMAL, half_dir), 0.0, 1.0);
		float metal_lobe = metal_mask > 0.0 ? pow(nh, metal_shininess) : 0.0;
		vec3 finish = finish_weights(v_ramp_row, detail);
		bool refined_hair = refined_reflections && use_hair_light && use_hair_highlight
			&& abs(v_ramp_row - 1.0) < 0.5;
		float hair_stroke = refined_hair ? detail.b : detail.r;
		float polished = 0.0;
		vec2 gold_bands = vec2(0.0);
		vec3 reflection = vec3(0.0);
		if (surface_finish != 0) {
			reflection = finish_reflections(finish, nh, dot(v_binormal, half_dir),
				shade, metal_value, detail.g, v_outfit_ao, metal_lobe);
			reflection.r *= metal_mask;
			if (refined_reflections && surface_finish == FINISH_ACCESSORY && metal_mask > 0.0) {
				// Lift the low facets on the loops. The broad band follows the view,
				// while the much smaller sun glint stays on the most reflective facets.
				polished = smoothstep(0.64, 0.96, detail.g) * finish.r;
				float band = smoothstep(0.34, 0.82, nh) * (0.52 + 0.48 * smoothstep(0.22, 0.76, metal_value));
				float flash = smoothstep(0.52, 0.95, metal_lobe);
				gold_bands = vec2(band, flash) * shade * (1.0 - 0.82 * v_outfit_ao) * metal_mask;
				reflection.r = mix(reflection.r, dot(gold_bands, vec2(0.26, 0.62)), polished);
			}
		}

		// The directional pass resolves bounce once. Feather the reflected
		// contribution across the existing cel edge without moving the cut.
		vec3 reflected = vec3(0.0);
		if (use_scene_lighting && bounce_strength > 0.0 && fill_strength > 0.0) {
			float weight = 1.0 - shade;
			if (cloth_row(v_ramp_row)) {
				// Painted fold offsets steer the direct cut only.
				float edge = smoothstep(-0.12, 0.12 + soft, body_wrap - shadow_threshold);
				weight = 1.0 - min(edge, cast_shade);
			}
			float exposure = mix(0.48, 1.0, cast_shade);
			float occlusion = 1.0 - 0.78 * max(v_outfit_ao, max(v_hair.r, contact));
			float response = skin_or_face(v_ramp_row) ? 0.56 : mix(0.85, 0.24, metal_mask);
			// Keep sky chroma independent of the key, especially at dusk.
			float energy = max(max(LIGHT_COLOR.r, LIGHT_COLOR.g), LIGHT_COLOR.b);
			vec3 sky = mix(sky_fill.rgb, bounce_screen.rgb, bounce_screen.w);
			vec3 upper = sky * (v_bounce.x * energy * exposure * 0.33);
			vec3 lower = bounce_floor * LIGHT_COLOR * (v_bounce.y * exposure * 0.31);
			vec3 pool = bounce_lamp_color.rgb * mix(bounce_floor, vec3(0.48), 0.32) * v_bounce.z * 1.22;
			reflected = (upper + lower + pool) * (weight * response * occlusion * bounce_strength * fill_strength);
		}

		if (debug_view != 0) {
			vec3 signal = vec3(0.0);
			if (debug_view == 1) {
				signal = vec3(signed_ndl * 0.5 + 0.5);
			} else if (debug_view == 2) {
				signal = vec3(wrap_ndl);
			} else if (debug_view == 3) {
				signal = vec3(shade);
			} else if (debug_view == 4) {
				signal = vec3(cast_shade);
			} else if (debug_view == 5) {
				signal = vec3(face_map_value);
			} else if (debug_view == 6) {
				signal = vec3(face_angle);
			} else if (debug_view == 7) {
				signal = slot_debug_color(debug_slot_id);
			} else if (debug_view == 8) {
				signal = vec3(ramp_u);
			} else if (debug_view == 9) {
				signal = shadow_rgb;
			} else if (debug_view == 10) {
				signal = slot_debug_color(v_ramp_row);
			} else if (debug_view == 11) {
				signal = vec3(metal_mask * metal_value, metal_mask * 0.25, 0.0);
			} else if (debug_view == 12) {
				signal = vec3(neck_blend);
			} else if (debug_view == 13) {
				signal = detail;
			} else if (debug_view == 14 && use_scene_lighting) {
				signal = v_ambient;
			} else if (debug_view == 15) {
				signal = vec3(sun_mask);
			} else if (debug_view == 16) {
				float lid = use_face_light && detail_mode == DETAIL_IRIS ? upper_lid(detail.b) : 0.0;
				signal = vec3(fringe, contact, lid);
			} else if (debug_view == 17) {
				signal = v_hair.rgb;
			} else if (debug_view == 18) {
				signal = vec3(v_outfit_ao);
			} else if (debug_view == 20) {
				signal = finish;
			} else if (debug_view == 21) {
				signal = reflection;
			} else if (debug_view == 22) {
				signal = vec3(head_shadow);
			} else if (debug_view == 23) {
				signal = vec3(nose_shadow, nose_glint, elevation * face_weight);
			} else if (debug_view == 24) {
				signal = vec3(max(cloth_bias, 0.0), max(-cloth_bias, 0.0), 0.0);
			} else if (debug_view == 25) {
				signal = vec3(refined_hair ? hair_stroke : 0.0, polished * gold_bands);
			} else if (debug_view == 27) {
				signal = reflected * 4.0;
			} else if (debug_view == 28 && detail_mode == DETAIL_IRIS) {
				float depth = eye_depth(v_uv);
				signal = depth < 0.0 ? vec3(0.0, 1.0, 0.0) :
					(depth > 0.0 ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0));
			}
			DIFFUSE_LIGHT = signal;
			SPECULAR_LIGHT = vec3(0.0);
		} else {
			// Second NdotL cut inset into the shadow: a narrow tinted stripe at the
			// terminator. Strength 0 leaves main_term alone (today's single band).
			// Outer band stays two-sided around the offset threshold (not one-sided).
			float outer_soft = max(outer_shadow_smoothness, 0.001);
			float outer_threshold = body_threshold - outer_shadow_offset;
			float shade_outer = smoothstep(outer_threshold - outer_soft, outer_threshold + outer_soft, wrap_ndl);
			shade_outer = min(shade_outer, cast_shade);

			vec3 main_term = mix(shadow_rgb, mix(lit_color.rgb, vec3(1.0), neck_blend), shade);
			float outer_band = (1.0 - shade) * shade_outer;
			vec3 lit_term = mix(main_term, outer_shadow_color.rgb, outer_band * outer_shadow_strength);
			if (use_face_light) {
				lit_term *= vec3(1.0) - vec3(0.17, 0.30, 0.26) * contact;
			}
			// Ease the brighter face ramp toward the covered skin below the collar.
			lit_term *= vec3(1.0) - head_shadow * vec3(0.09, 0.12, 0.08);
			if (metal_mask > 0.0) {
				vec3 metal_tint = mix(metal_dark_color.rgb, metal_light_color.rgb * metal_light_boost, metal_value);
				if (detail_mode == DETAIL_SURFACE) {
					// Satin trim keeps more of its painted base than polished fittings.
					float band = smoothstep(0.64, 0.83, metal_value);
					metal_tint = mix(vec3(1.0), metal_tint, 0.48 + 0.29 * detail.g);
					metal_tint += vec3(0.38, 0.32, 0.24) * band * detail.g;
				}
				// A richer reflected shadow separates polished trim from flat yellow paint.
				float contrast = (1.0 - smoothstep(0.12, 0.55, metal_value)) * detail.g * finish.r;
				metal_tint *= vec3(1.0) - contrast * vec3(0.23, 0.39, 0.48);
				metal_tint = mix(metal_tint, vec3(0.98, 0.86, 0.70)
					+ vec3(0.48, 0.42, 0.30) * metal_value, polished * 0.86);
				lit_term *= mix(vec3(1.0), metal_tint, metal_mask);
			}
			if (use_scene_lighting) {
				// In shadow the scene supplies most of the tint. Keep the lit band close to the key.
				float fill = fill_strength * mix(1.0, 0.14, shade);
				bool skin = skin_or_face(v_ramp_row);
				float peak = max(max(LIGHT_COLOR.r, LIGHT_COLOR.g), LIGHT_COLOR.b);
				vec3 tint = v_ambient / max(max(v_ambient.r, v_ambient.g), max(v_ambient.b, 0.001));
				vec3 indirect = mix(vec3(1.0), tint, skin ? 0.36 : 0.62) * peak;
				vec3 key = mix(LIGHT_COLOR, indirect, fill * 0.64);
				float bounce = fill * (skin ? 0.55 : 1.0);
				vec3 direct = lit_term * key * light_intensity * (1.0 - 0.18 * bounce);
				vec3 floor_term = v_ambient * ambient_max_blend * (1.0 - 0.9 * bounce);
				DIFFUSE_LIGHT += max(direct - floor_term, vec3(0.0)) + reflected;
			} else {
				vec3 direct = lit_term * LIGHT_COLOR * light_intensity;
				vec3 ambient_term = v_ambient;
				DIFFUSE_LIGHT += max(direct - ambient_term * ambient_max_blend, vec3(0.0));
			}

			float spec = 0.0;
			float strand_sheen = 0.0;

			if (use_anisotropic_specular) {
				// Strand direction: prefer BINORMAL (UV.v flow on most hair cards).
				vec3 strand = normalize(mix(v_tangent, v_binormal, hair_flow_blend));

				vec3 t1 = normalize(strand + NORMAL * hair_spec_shift);
				float t1h = clamp(dot(t1, half_dir), -1.0, 1.0);
				float sin1 = sqrt(max(1.0 - t1h * t1h, 0.0));
				float primary = pow(sin1, specular_size);

				vec3 t2 = normalize(strand + NORMAL * hair_spec_secondary_shift);
				float t2h = clamp(dot(t2, half_dir), -1.0, 1.0);
				float sin2 = sqrt(max(1.0 - t2h * t2h, 0.0));
				float secondary = pow(sin2, hair_spec_secondary_size) * hair_spec_secondary;
				strand_sheen = secondary;

				// Soft anime bands — avoid hardstep which reintroduces plastic edges.
				float spec_soft = max(specular_smoothness, 0.001);
				float band = smoothstep(0.35 - spec_soft, 0.35 + spec_soft, primary + secondary);
				spec = band * shade;
			} else {
				float spec_raw = pow(nh, specular_size);
				spec = smoothstep(0.5 - specular_smoothness, 0.5 + specular_smoothness, spec_raw) * shade;
			}

			// Painted streak replaces (or mixes with) Kajiya-Kay when a mask is bound.
			if (use_hair_highlight) {
				bool layered = use_hair_light && abs(v_ramp_row - 1.0) < 0.5;
				float spec_mask = layered ? v_hair.a : texture(hair_highlight_tex, v_uv).r;
				float hl_fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), hair_highlight_fresnel);
				float mask_spec = spec_mask * shade * (1.0 - hl_fresnel);
				if (detail_mode == DETAIL_SURFACE) {
					// The UV strokes stay on their locks. Their intensity follows the
					// half-vector, with a weak reflected band on the shadow side.
					float facing = smoothstep(0.12, 0.94, dot(NORMAL, half_dir));
					float streak = hair_stroke * mix(0.18, 1.0, shade) * mix(0.35, 1.3, facing);
					mask_spec = 0.72 * mask_spec + streak * (1.0 - hl_fresnel);
				}
				if (layered) {
					// Keep the painted breaks sharp. A softer lobe moves with the
					// half-vector and the strands, even when mask blend is 100%.
					float facing = smoothstep(0.10, 0.93, dot(NORMAL, half_dir));
					float exposed = (1.0 - v_hair.r) * (1.0 - hl_fresnel);
					float crown = smoothstep(0.08, 0.96, v_hair.b);
					float glint = mix(0.26, 1.0, shade) * mix(0.38, 1.0, facing);
					float sheen = crown * (0.24 + 0.82 * strand_sheen) + 0.24 * strand_sheen;
					float strokes = hair_stroke * 1.05 + spec_mask * 0.48;
					if (refined_hair) {
						// Concentrate the moving lobe around the drawn shapes. Leave
						// the braid outside the crown band on its existing response.
						sheen *= mix(1.0, 0.24 + 0.95 * hair_stroke, smoothstep(0.0, 0.34, crown));
						strokes += hair_stroke * (0.58 + 2.1 * strand_sheen);
					}
					float intensity = hair_sheen_strength * exposed * glint;
					mask_spec *= 1.0 - 0.75 * v_hair.r;
					// Keep a violet reflected edge on the shadowed side of each lock.
					vec3 hair_reflection = mix(vec3(0.41, 0.24, 1.0), vec3(0.75, 0.63, 1.0), shade);
					SPECULAR_LIGHT += hair_reflection * (sheen + strokes) * intensity
						* specular_strength * hair_highlight_blend * LIGHT_COLOR;
				}
				spec = mix(spec, mask_spec, hair_highlight_blend);
			}

			if (detail_mode == DETAIL_FACE && use_face_shadow) {
				// Avoid flipping the nose facet across the bridge at frontal light.
				spec = relief ? nose_glint * mix(4.2, 1.85, shade)
					: detail.b * smoothstep(0.05, 0.35, face_angle) * shade * 2.5;
			}
			if (detail_mode == DETAIL_SURFACE && metal_mask > 0.0) {
				spec *= 1.0 - metal_mask;
			}
			if (surface_finish == FINISH_FABRIC) {
				// Replace the generic white spot. Tint the satin lobe with the local
				// dye and keep the broad matte response close to diffuse colour.
				spec *= 1.0 - (finish.g + finish.b);
				vec3 dye = sqrt(max(ALBEDO, vec3(0.0)));
				vec3 satin = mix(dye, vec3(0.96, 0.85, 1.0), 0.38);
				SPECULAR_LIGHT += (satin * reflection.g * 3.4 + dye * reflection.b * 0.32)
					* specular_strength * LIGHT_COLOR;
			}
			SPECULAR_LIGHT += specular_color.rgb * spec * specular_strength * LIGHT_COLOR;

			if (metal_mask > 0.0) {
				float metal_spec = smoothstep(0.45, 0.55, metal_lobe) * shade;
				if (detail_mode == DETAIL_SURFACE) {
					metal_spec *= mix(0.08, 0.38, detail.g);
				}
				vec3 highlight = metal_specular_color.rgb * metal_spec * metal_mask * (1.0 - finish.r);
				highlight += metal_specular_color.rgb * vec3(1.0, 0.78, 0.44) * reflection.r;
				SPECULAR_LIGHT += highlight * metal_specular_strength * LIGHT_COLOR;
			}

			float fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), rim_power);
			// Additive rim fights hair-mask Fresnel suppress — gate it when the mask drives spec.
			float rim_gate = 1.0 - (use_hair_highlight ? hair_highlight_blend : 0.0);
			SPECULAR_LIGHT += rim_color.rgb * fresnel * rim_strength * shade * LIGHT_COLOR * rim_gate;
			if (sun_mask > 0.0) {
				SPECULAR_LIGHT += mix(rim_color.rgb, vec3(1.0), 0.45) * LIGHT_COLOR * sun_mask * sun_rim_strength;
			}
		}
		if (v_mask_pass > 0.5) {
			SPECULAR_LIGHT = vec3(0.0);
		}
	}
}
