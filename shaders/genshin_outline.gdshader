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

uniform int debug_view = 0;
uniform bool use_line_style = false;
uniform bool double_sided = false;
uniform uint outline_mask_layer = 0u;
uniform float line_weight : hint_range(0.0, 2.0) = 1.0;
uniform vec3 line_light_direction = vec3(0.0);
uniform float ramp_row = 0.0;
uniform sampler2D material_id_tex : filter_nearest, repeat_disable;
uniform bool use_material_id_tex = false;
varying float line_light;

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
	// Both sides of a thin panel are visible. Keep its back-facing hull
	// behind the cloth even when the expanded triangle crosses the panel.
	float bias = outline_depth_bias;
	if (use_line_style && double_sided) {
		bias = min(bias, -0.003 * depth);
	}
	view_pos.xyz += toward_camera * bias;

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
	line_light = 0.0;
	if (use_line_style) {
		// Convert the projected normal to pixel space before normalizing.
		// Let nearly head-on vertices taper instead of growing a full-width spike.
		vec2 axis = clip_normal.xy * VIEWPORT_SIZE;
		offset = axis / max(length(axis), 0.001);
		float taper = smoothstep(0.08, 0.68, length(view_normal.xy));
		vec3 light_vs = mat3(VIEW_MATRIX) * line_light_direction;
		line_light = smoothstep(-0.55, 0.65, dot(view_normal, light_vs));
		width_mask *= line_weight * mix(1.26, 0.72, line_light) * mix(0.24, 1.0, taper);
	}
	offset *= outline_width * width_mask * distance_scale * resolution_scale * clip_pos.w * 2.0 / VIEWPORT_SIZE;
	clip_pos.xy += offset;

	// Collapse disabled triangles before rasterization. Width zero alone
	// still leaves coplanar back faces on double-sided panels.
	bool disabled = outline_width <= 0.0 || (use_line_style && line_weight <= 0.0);
	POSITION = disabled ? vec4(0.0, 0.0, 0.0, 1.0) : clip_pos;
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
	if (use_line_style) {
		// Use the same atlas IDs as the diffuse shader for mixed skin/cloth surfaces.
		float row = ramp_row;
		if (use_material_id_tex) {
			row = floor(texture(material_id_tex, UV).r * 255.0 / 32.0 + 0.5);
		}
		vec3 ink = vec3(0.028, 0.010, 0.051);
		if (row < 0.5 || abs(row - 7.0) < 0.5) {
			ink = vec3(0.18, 0.046, 0.055);
		} else if (abs(row - 1.0) < 0.5) {
			ink = vec3(0.013, 0.005, 0.040);
		} else if (abs(row - 4.0) < 0.5) {
			ink = vec3(0.095, 0.032, 0.025);
		}
		// Preserve the local hue without letting dark hair collapse to pure black.
		line_color = mix(ink, max(line_color, vec3(0.0)), 0.34) * mix(0.69, 1.39, line_light);
	}
	line_color *= outline_tint.rgb;
	if (debug_view == 19) {
		line_color = vec3(1.0);
	}
	if (CAMERA_VISIBLE_LAYERS == outline_mask_layer) {
		line_color = vec3(float(use_line_style), 0.0, 0.0);
	}

	ALBEDO = line_color;
}
