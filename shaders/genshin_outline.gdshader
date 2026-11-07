shader_type spatial;

render_mode unshaded, cull_front, depth_draw_never, shadows_disabled, ambient_light_disabled;

uniform vec4 albedo_color : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, filter_linear_mipmap, repeat_disable;
uniform bool use_albedo_texture = true;
uniform float texture_lod_bias : hint_range(-4.0, 4.0) = -0.75;
uniform vec4 outline_tint : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform float outline_darken : hint_range(0.0, 1.0) = 0.28;
uniform float outline_saturation : hint_range(0.0, 2.0) = 1.15;
// Width in pixels at a 720p viewport and at outline_reference_distance.
uniform float outline_width : hint_range(0.0, 12.0) = 1.25;
// View-space offset in meters. Positive pulls the hull toward the camera so
// thick limbs keep their rim in front of clothes just behind them. Negative
// pushes it away so it only survives at the silhouette (faces: hides the hull
// behind hair / inside eye sockets — Genshin's _OutlineZOffset).
uniform float outline_depth_bias : hint_range(-0.4, 0.4) = 0.015;
// CUSTOM0 = tangent-space smoothed normal (xyz) + width mask (w), baked by
// OutlineNormalBaker. Keeps the hull closed across split normals.
uniform bool use_smooth_normals = false;
// Genshin thins lines with distance: width scales by ref / depth, clamped to
// [outline_min_scale, 1]. Close-ups keep full width.
uniform float outline_reference_distance : hint_range(0.1, 20.0) = 2.0;
uniform float outline_min_scale : hint_range(0.0, 1.0) = 0.45;

void vertex() {
	vec3 normal_os = NORMAL;
	float width_mask = 1.0;
	// Surfaces baked without tangents carry zero CUSTOM0: keep the mesh normal.
	if (use_smooth_normals && dot(CUSTOM0.xyz, CUSTOM0.xyz) > 0.25) {
		normal_os = normalize(CUSTOM0.x * TANGENT + CUSTOM0.y * BINORMAL + CUSTOM0.z * NORMAL);
		width_mask = CUSTOM0.w;
	}

	vec4 view_pos = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	vec3 view_normal = normalize(MODELVIEW_NORMAL_MATRIX * normal_os);
	float depth = max(-view_pos.z, 0.001);

	vec3 toward_camera = normalize(-view_pos.xyz);
	view_pos.xyz += toward_camera * outline_depth_bias;

	vec4 clip_pos = PROJECTION_MATRIX * view_pos;
	vec3 view_normal_flat = view_normal;
	// Kill the view-Z component so pointed vertices (fingertips, nose) do not
	// extrude along their tangent and grow claw/nail spikes.
	view_normal_flat.z = 0.0;
	vec4 clip_normal = PROJECTION_MATRIX * vec4(normalize(view_normal_flat + vec3(1e-5, 0.0, 0.0)), 0.0);

	float distance_scale = clamp(outline_reference_distance / depth, outline_min_scale, 1.0);
	// Pixel width is authored at 720p; keep the same look at other resolutions.
	float resolution_scale = VIEWPORT_SIZE.y / 720.0;

	// Expand in clip XY only. Extruding along the 3D normal grows fingertips
	// into fake nails and turns the nose/chin into spikes.
	vec2 offset = normalize(clip_normal.xy + vec2(1e-5));
	offset *= outline_width * width_mask * distance_scale * resolution_scale * clip_pos.w * 2.0 / VIEWPORT_SIZE;
	clip_pos.xy += offset;

	POSITION = clip_pos;
}

vec3 adjust_saturation(vec3 color, float amount) {
	float luma = dot(color, vec3(0.299, 0.587, 0.114));
	return mix(vec3(luma), color, amount);
}

void fragment() {
	vec4 tex = use_albedo_texture ? texture(albedo_texture, UV, texture_lod_bias) : vec4(1.0);
	vec3 base = albedo_color.rgb * tex.rgb;

	// Darkened, slightly boosted local texture color for anime-style ink lines.
	vec3 line_color = adjust_saturation(base, outline_saturation) * outline_darken;
	line_color *= outline_tint.rgb;

	ALBEDO = line_color;
}
