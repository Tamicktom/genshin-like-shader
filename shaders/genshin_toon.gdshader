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
uniform bool use_scene_lighting = false;
uniform vec4 sky_fill : source_color = vec4(0.5, 0.65, 0.95, 1.0);
uniform vec4 ground_fill : source_color = vec4(0.54, 0.64, 0.7, 1.0);
uniform float fill_strength : hint_range(0.0, 1.0) = 1.0;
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
// 0 = keep anisotropic/Phong, 1 = replace with mask * shade * (1 - fresnel).
uniform float hair_highlight_blend : hint_range(0.0, 1.0) = 1.0;
uniform float hair_highlight_fresnel : hint_range(0.5, 8.0) = 5.0;

// Optional per-slot linear control map. Face uses the light-facing UV in
// light(); iris and surface read the shared atlas in fragment().
uniform int detail_mode : hint_enum("Off", "Face", "Iris", "Surface") = 0;
uniform sampler2D detail_tex : filter_linear, repeat_disable;
const int DETAIL_FACE = 1;
const int DETAIL_IRIS = 2;
const int DETAIL_SURFACE = 3;

group_uniforms Debug;
// 0 = production. Non-zero replaces lighting with a raw diagnostic signal:
// 1 signed N·L (as 0.5*raw+0.5), 2 wrapped N·L, 3 shade, 4 cast_shade,
// 5 face map value, 6 face angular threshold, 7 slot ID palette,
// 8 shadow-ramp U, 9 shadow-ramp color (full shadow), 10 material ID palette,
// 11 metal mask × matcap value, 12 face/neck transition weight, 13 UV controls.
// 14 hemispherical fill, 15 directional rim mask.
uniform int debug_view : hint_range(0, 15) = 0;
// Slot index uploaded per material so mismatched presets are visible.
uniform float debug_slot_id : hint_range(0.0, 8.0) = 0.0;

// Passed fragment → light (TANGENT/BINORMAL/UV/FRAGCOORD are not available inside light()).
varying vec3 v_tangent;
varying vec3 v_binormal;
varying vec2 v_uv;
varying vec2 v_fragcoord;
// Ramp row (material ID) resolved in fragment().
varying float v_ramp_row;
varying float v_neck_side;
varying vec3 v_detail;
varying vec3 v_ambient;

bool skin_or_face(float row) {
	return row < 0.5 || abs(row - 7.0) < 0.5;
}

// Limit colour spill from saturated grass. Up is world space even when
// the character rotates or the camera looks down onto the crown.
vec3 hemisphere(vec3 n, float row) {
	float up = clamp(0.5 + 0.5 * n.y, 0.0, 1.0);
	vec3 sky = sky_fill.rgb;
	vec3 ground = ground_fill.rgb;
	// Separate the hue of the visible backdrop from the diffuse light level.
	sky /= max(max(sky.r, sky.g), max(sky.b, 0.12));
	ground /= max(max(ground.r, ground.g), max(ground.b, 0.12));
	vec3 top = mix(vec3(1.0), sky, 0.76);
	vec3 bottom = mix(vec3(1.0), ground, 0.45) * 0.48;
	// Keep face and skin flat across the modeled nose and projected neck.
	return mix(bottom, top, skin_or_face(row) ? 0.54 : up);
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
		ALBEDO = mix(ALBEDO, vec3(1.0), 0.75 * glint);
	}
	ROUGHNESS = 1.0;
	METALLIC = 0.0;
	SPECULAR = 0.0;

	// Gentle flat fill — keep this low so lit areas are not washed out.
	// Combined with ambient_max_blend in light() to approximate max(indirect, direct).
	EMISSION = ALBEDO * ambient_color.rgb * ambient_strength;
	v_ambient = ambient_color.rgb * ambient_strength;
	if (use_scene_lighting) {
		vec3 up_normal = mat3(INV_VIEW_MATRIX) * NORMAL;
		v_ambient = mix(v_ambient, hemisphere(up_normal, v_ramp_row) * ambient_strength, fill_strength);
		EMISSION = ALBEDO * v_ambient;
	}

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

void light() {
	float soft = max(shadow_smoothness, 0.001);
	float face_soft = max(face_shadow_softness, 0.001);
	float wrap_ndl;
	float ndl_shade;
	float signed_ndl = dot(NORMAL, LIGHT);
	float face_map_value = 0.0;
	float face_angle = 0.0;
	float ramp_u = 1.0;
	vec3 detail = v_detail;

	vec3 neck_projection = vec3(0.0);
	if (use_face_neck_blend && abs(v_ramp_row) < 0.5) {
		neck_projection = texture(face_neck_blend_tex, v_uv).rgb;
	}
	float neck_blend = neck_projection.r;
	float face_weight = use_face_shadow ? 1.0 : neck_blend;
	// Preserve the body's normal lighting outside the projected neck band.
	float body_wrap = mix(signed_ndl, 1.0, light_wrap);
	float body_shade = use_one_sided_step
		? smoothstep(0.0, soft, body_wrap - shadow_threshold)
		: smoothstep(shadow_threshold - soft, shadow_threshold + soft, body_wrap);
	float body_ramp_u = clamp(1.0 - (shadow_threshold - body_wrap) / max(ramp_shadow_width, 0.01), 0.0, 1.0);
	wrap_ndl = body_wrap;
	ndl_shade = body_shade;
	ramp_u = body_ramp_u;

	if (face_weight > 0.0) {
		// URP-compatible face lightmap: one directional gradient in R, mirrored
		// by light side. LIGHT is view-space; convert to world for head axes.
		vec3 light_world = normalize((INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz);
		vec2 light_xz = normalize(light_world.xz);
		// Rotate light around Y by face_yaw_offset (radians).
		float cy = cos(face_yaw_offset);
		float sy = sin(face_yaw_offset);
		light_xz = vec2(cy * light_xz.x - sy * light_xz.y, sy * light_xz.x + cy * light_xz.y);

		vec2 forward_xz = normalize(head_forward.xz);
		vec2 right_xz = normalize(head_right.xz);

		float dot_f = face_forward_sign * dot(forward_xz, light_xz);
		float dot_r = clamp(face_side_sign * dot(right_xz, light_xz), -1.0, 1.0);
		// Fade out just *past* 90° so a pure side light still fully lights the near half.
		float front = smoothstep(-2.0 * face_soft, 0.0, dot_f);

		// acos/PI*2 ∈ [0,2]. Remap so front ≈ 0 and side ≈ 1: lit when map > angle.
		float dot_r_acos = (acos(dot_r) / PI) * 2.0;
		face_angle = (dot_r < 0.0) ? (dot_r_acos - 1.0) : (1.0 - dot_r_acos);

		vec2 base_face_uv = use_face_shadow ? v_uv : neck_projection.gb;
		if (!use_face_shadow && v_neck_side < 0.0) {
			base_face_uv.x = 2.0 * face_mirror_axis - base_face_uv.x;
		}
		vec2 face_uv = vec2(2.0 * face_mirror_axis - base_face_uv.x, base_face_uv.y);
		vec2 sample_uv = (dot_r < 0.0) ? face_uv : base_face_uv;
		face_map_value = texture(face_shadow_tex, sample_uv).r;
		float edge_soft = face_soft;
		if (use_face_shadow && detail_mode == DETAIL_FACE) {
			// R: artist threshold. G: blend back to the mesh bake at the jaw.
			// Keep the original front/back fade independent of edge definition.
			detail = texture(detail_tex, sample_uv).rgb;
			face_map_value = mix(face_map_value, detail.r, detail.g);
			edge_soft *= mix(1.0, 0.35, detail.g);
		}

		// Soft comparison against the face map. Cap the threshold so texels baked
		// at 1 ("lit until the light is fully to the side") stay lit at 90°.
		float face_cut = min(face_angle, 1.0 - edge_soft);
		ndl_shade = smoothstep(-edge_soft, edge_soft, face_map_value - face_cut) * front;
		ramp_u = clamp(1.0 - (face_angle - face_map_value) / max(ramp_shadow_width, 0.01), 0.0, 1.0);
		ramp_u = min(ramp_u, mix(ramp_cast_position, 1.0, front));
		// Outer band uses the map value as its "wrap" source so strength 0 still no-ops.
		wrap_ndl = mix(body_wrap, face_map_value, face_weight);
		ndl_shade = mix(body_shade, ndl_shade, face_weight);
		ramp_u = mix(body_ramp_u, ramp_u, face_weight);
	}

	// Genshin-style cast shadows: remap shadow-map attenuation into the same
	// cel band. Multiplying DIFFUSE by ATTENUATION would crush shadowed areas
	// to black/ambient instead of the cool shadow tint.
	// Widen the remap with fwidth so the silhouette tracks screen pixels
	// instead of crawling across shadow-map texels as the caster rotates.
	float cast_soft = max(cast_shadow_softness, 0.001);
	float cast_aa = max(cast_soft, fwidth(ATTENUATION) * 1.5);
	float cast_shade = mix(1.0, smoothstep(0.0, cast_aa, ATTENUATION), cast_shadow_strength * (1.0 - neck_blend));
	float shade = min(ndl_shade, cast_shade);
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

	// Ordered dither only across the terminator (peaks at shade = 0.5).
	// Strength 0 is a no-op so old presets stay identical.
	float dither_band = 4.0 * shade * (1.0 - shade);
	float dither = (bayer4(v_fragcoord * dither_scale) - 0.5) * dither_strength * dither_band;
	shade = clamp(shade + dither, 0.0, 1.0);
	float sun_mask = 0.0;
	if (use_scene_lighting && LIGHT_IS_DIRECTIONAL && sun_rim_strength > 0.0 && !skin_or_face(v_ramp_row)) {
		sun_mask = sun_edge(NORMAL, VIEW, LIGHT) * cast_shade;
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
		}
		DIFFUSE_LIGHT = signal;
		SPECULAR_LIGHT = vec3(0.0);
	} else {
		// Second NdotL cut inset into the shadow: a narrow tinted stripe at the
		// terminator. Strength 0 leaves main_term alone (today's single band).
		// Outer band stays two-sided around the offset threshold (not one-sided).
		float outer_soft = max(outer_shadow_smoothness, 0.001);
		float outer_threshold = shadow_threshold - outer_shadow_offset;
		float shade_outer = smoothstep(outer_threshold - outer_soft, outer_threshold + outer_soft, wrap_ndl);
		shade_outer = min(shade_outer, cast_shade);

		vec3 main_term = mix(shadow_rgb, mix(lit_color.rgb, vec3(1.0), neck_blend), shade);
		float outer_band = (1.0 - shade) * shade_outer;
		vec3 lit_term = mix(main_term, outer_shadow_color.rgb, outer_band * outer_shadow_strength);
		if (metal_mask > 0.0) {
			vec3 metal_tint = mix(metal_dark_color.rgb, metal_light_color.rgb * metal_light_boost, metal_value);
			if (detail_mode == DETAIL_SURFACE) {
				// Satin trim keeps more of its painted base than polished fittings.
				float band = smoothstep(0.64, 0.83, metal_value);
				metal_tint = mix(vec3(1.0), metal_tint, 0.48 + 0.29 * detail.g);
				metal_tint += vec3(0.38, 0.32, 0.24) * band * detail.g;
			}
			lit_term *= mix(vec3(1.0), metal_tint, metal_mask);
		}
		if (use_scene_lighting) {
			// In shadow the scene supplies most of the tint. Keep the lit band close to the key.
			float fill = LIGHT_IS_DIRECTIONAL ? fill_strength * mix(1.0, 0.14, shade) : 0.0;
			bool skin = skin_or_face(v_ramp_row);
			float peak = max(max(LIGHT_COLOR.r, LIGHT_COLOR.g), LIGHT_COLOR.b);
			vec3 tint = v_ambient / max(max(v_ambient.r, v_ambient.g), max(v_ambient.b, 0.001));
			vec3 indirect = mix(vec3(1.0), tint, skin ? 0.36 : 0.62) * peak;
			vec3 key = mix(LIGHT_COLOR, indirect, fill * 0.64);
			float bounce = fill * (skin ? 0.55 : 1.0);
			vec3 direct = lit_term * key * light_intensity * (1.0 - 0.18 * bounce);
			vec3 floor_term = v_ambient * ambient_max_blend * (1.0 - 0.9 * bounce);
			DIFFUSE_LIGHT += max(direct - floor_term, vec3(0.0));
		} else {
			vec3 direct = lit_term * LIGHT_COLOR * light_intensity;
			vec3 ambient_term = ambient_color.rgb * ambient_strength;
			DIFFUSE_LIGHT += max(direct - ambient_term * ambient_max_blend, vec3(0.0));
		}

		vec3 half_dir = normalize(VIEW + LIGHT);

		float spec = 0.0;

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

			// Soft anime bands — avoid hardstep which reintroduces plastic edges.
			float spec_soft = max(specular_smoothness, 0.001);
			float band = smoothstep(0.35 - spec_soft, 0.35 + spec_soft, primary + secondary);
			spec = band * shade;
		} else {
			float spec_raw = pow(clamp(dot(NORMAL, half_dir), 0.0, 1.0), specular_size);
			spec = smoothstep(0.5 - specular_smoothness, 0.5 + specular_smoothness, spec_raw) * shade;
		}

		// Painted streak replaces (or mixes with) Kajiya-Kay when a mask is bound.
		if (use_hair_highlight) {
			float spec_mask = texture(hair_highlight_tex, v_uv).r;
			float hl_fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), hair_highlight_fresnel);
			float mask_spec = spec_mask * shade * (1.0 - hl_fresnel);
			if (detail_mode == DETAIL_SURFACE) {
				// The UV strokes stay on their locks. Their intensity follows the
				// half-vector, with a weak reflected band on the shadow side.
				float facing = smoothstep(0.12, 0.94, dot(NORMAL, half_dir));
				float streak = detail.r * mix(0.18, 1.0, shade) * mix(0.35, 1.3, facing);
				mask_spec = 0.72 * mask_spec + streak * (1.0 - hl_fresnel);
			}
			spec = mix(spec, mask_spec, hair_highlight_blend);
		}

		if (detail_mode == DETAIL_FACE && use_face_shadow) {
			// Avoid flipping the nose facet across the bridge at frontal light.
			spec = detail.b * smoothstep(0.05, 0.35, face_angle) * shade * 2.5;
		}
		if (detail_mode == DETAIL_SURFACE && metal_mask > 0.0) {
			spec *= 1.0 - metal_mask;
		}
		SPECULAR_LIGHT += specular_color.rgb * spec * specular_strength * LIGHT_COLOR;

		if (metal_mask > 0.0) {
			float n_dot_h = clamp(dot(NORMAL, half_dir), 0.0, 1.0);
			float metal_spec = smoothstep(0.45, 0.55, pow(n_dot_h, metal_shininess)) * shade;
			if (detail_mode == DETAIL_SURFACE) {
				metal_spec *= mix(0.08, 0.38, detail.g);
			}
			SPECULAR_LIGHT += metal_specular_color.rgb * metal_spec * metal_specular_strength * metal_mask * LIGHT_COLOR;
		}

		float fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), rim_power);
		// Additive rim fights hair-mask Fresnel suppress — gate it when the mask drives spec.
		float rim_gate = 1.0 - (use_hair_highlight ? hair_highlight_blend : 0.0);
		SPECULAR_LIGHT += rim_color.rgb * fresnel * rim_strength * shade * LIGHT_COLOR * rim_gate;
		if (sun_mask > 0.0) {
			SPECULAR_LIGHT += mix(rim_color.rgb, vec3(1.0), 0.45) * LIGHT_COLOR * sun_mask * sun_rim_strength;
		}
	}
}
