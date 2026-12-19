#version 450

// Toon outline + edge highlight from reverse-Z linear depth Sobel.
// Color is read/written as storage image; depth is sampled (no normal_roughness —
// NeedsNormalRoughness blacks out this project's custom light() toon mats).
// Optional character mask (set 2) gates dark outline and far-side highlight.
// Push constants stay <= 128 bytes (Godot RD limit).

layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

layout(rgba16f, set = 0, binding = 0) uniform image2D color_image;
layout(set = 1, binding = 0) uniform sampler2D depth_sampler;
layout(set = 2, binding = 0) uniform sampler2D mask_sampler;

layout(push_constant, std430) uniform Params {
	vec2 raster_size;
	float thickness;
	float depth_threshold; // relative linear-depth Sobel threshold

	float environment_outline_strength; // outside character mask
	float outline_strength;
	float highlight_strength;
	float highlight_y_offset;

	vec4 outline_color;
	vec4 highlight_color;

	float z_near;
	float debug_mode; // 0 Final, 1 RawDepth, 3 DepthEdges, 4 Combined, 5 CharacterMask, 6 LineWeights
	float use_character_mask; // 0/1
	float garden;
	vec4 grade; // strength, dusk, night, interior
} params;

ivec2 clamp_coord(ivec2 c) {
	return clamp(c, ivec2(0), ivec2(params.raster_size) - ivec2(1));
}

float raw_depth(ivec2 c) {
	return texelFetch(depth_sampler, clamp_coord(c), 0).r;
}

// Reverse-Z, typically infinite far: view Z = z_near / raw (near≈1, far≈0).
// Clamp sky (raw≈0) so Sobel does not explode.
float linear_depth(ivec2 c) {
	float d = raw_depth(c);
	float max_z = 80.0;
	return params.z_near / max(d, params.z_near / max_z);
}

vec2 depth_edges(ivec2 coord) {
	int t = max(int(round(params.thickness)), 1);
	float nw = linear_depth(coord + ivec2(-t, -t));
	float n = linear_depth(coord + ivec2(0, -t));
	float ne = linear_depth(coord + ivec2(t, -t));
	float w = linear_depth(coord + ivec2(-t, 0));
	float e = linear_depth(coord + ivec2(t, 0));
	float sw = linear_depth(coord + ivec2(-t, t));
	float s = linear_depth(coord + ivec2(0, t));
	float se = linear_depth(coord + ivec2(t, t));

	float gx = -nw + ne - 2.0 * w + 2.0 * e - sw + se;
	float gy = -nw - 2.0 * n - ne + sw + 2.0 * s + se;
	float edge = sqrt(gx * gx + gy * gy);
	float center = linear_depth(coord);
	float rel = edge / max(center, 0.05);
	float thresh = max(params.depth_threshold, 0.001);
	float sobel = smoothstep(thresh, thresh * 2.5, rel);

	// Positive second differences select the nearer lip of a fold. A
	// constant depth slope cancels, avoiding stripes on grazing surfaces.
	vec4 gap = (vec4(n + s, w + e, nw + se, ne + sw) - 2.0 * center) / max(center, 0.05);
	// Blend axial and diagonal support to soften single-pixel stairs after MSAA.
	vec4 contact = smoothstep(vec4(thresh * 0.025), vec4(thresh * 0.14), gap);
	float support = 0.54 * max(contact.x, contact.y) + 0.23 * (contact.z + contact.w);
	// At large discontinuities the hull already supplies the silhouette.
	float exterior = smoothstep(0.045, 0.20, max(max(gap.x, gap.y), max(gap.z, gap.w)));
	return vec2(sobel, support * mix(0.63, 0.21, exterior));
}

// Far side of a 1px depth jump (larger linear Z = farther from camera).
// Independent of outline Thickness so the white rim stays a hairline.
float highlight_mask(ivec2 coord) {
	float c = linear_depth(coord);
	float n = linear_depth(coord + ivec2(0, -1));
	float s = linear_depth(coord + ivec2(0, 1));
	float e = linear_depth(coord + ivec2(1, 0));
	float w = linear_depth(coord + ivec2(-1, 0));
	float mx = max(max(n, s), max(e, w));
	float mn = min(min(n, s), min(e, w));
	float jump = (mx - mn) / max(c, 0.05);
	float thresh = max(params.depth_threshold, 0.001) * 1.7;
	float edge = smoothstep(thresh, thresh * 1.6, jump);
	edge *= edge;
	float farther = step((mx + mn) * 0.5, c);
	return edge * farther;
}

// Sample character coverage; max over a small neighborhood so hull/Sobel
// dilation still sees the silhouette when the mask is half-resolution.
vec2 character_mask(ivec2 coord, out float center_coverage) {
	vec2 px = 1.0 / params.raster_size;
	vec2 uv = (vec2(coord) + 0.5) * px;
	// A = coverage. R = surfaces opting into the finer edge treatment.
	vec2 m = texture(mask_sampler, uv).ar;
	center_coverage = m.x;
	if (params.use_character_mask < 0.5) {
		return vec2(1.0, 0.0);
	}
	m = max(m, texture(mask_sampler, uv + vec2(px.x, 0.0)).ar);
	m = max(m, texture(mask_sampler, uv - vec2(px.x, 0.0)).ar);
	m = max(m, texture(mask_sampler, uv + vec2(0.0, px.y)).ar);
	m = max(m, texture(mask_sampler, uv - vec2(0.0, px.y)).ar);
	return vec2(m.x, smoothstep(0.02, 0.65, m.y));
}

// Linear HDR, after ink and before Godot glow and output conversion.
// Use centre coverage rather than the expanded mask used by the hull.
vec3 finish_color(vec3 source, ivec2 pixel, float background) {
	vec2 uv = (vec2(pixel) + 0.5) / params.raster_size;
	float night = params.grade.z;
	float dusk = params.grade.y * (1.0 - night);
	float room = params.grade.w;
	vec3 rgb = max(source, vec3(0.0));
	float peak = max(max(rgb.r, rgb.g), rgb.b);
	float luma = dot(rgb, vec3(0.2126, 0.7152, 0.0722));

	// Keep deep ink black. Cool penumbrae, with warmer paper bounce indoors.
	float shadow = 1.0 - smoothstep(0.025, 0.42, luma);
	vec3 lift = mix(vec3(0.002, 0.003, 0.010), vec3(0.007, 0.003, 0.006), room);
	rgb += lift * shadow * smoothstep(0.035, 0.16, luma) * (1.0 + 0.65 * night);
	vec3 light = vec3(1.055, 1.021, 0.978) + dusk * vec3(-0.050, 0.068, 0.111);
	light += night * vec3(0.014, 0.070, 0.127);
	rgb *= mix(light, vec3(1.0), 0.65 * shadow);

	// Recede busy scenery at medium distance. Existing fog handles the horizon.
	float air = params.garden * background * smoothstep(3.0, 16.0, linear_depth(pixel));
	vec3 haze = mix(vec3(0.52, 0.69, 0.95), vec3(0.84, 0.44, 0.41), dusk);
	haze = mix(haze, vec3(0.085, 0.118, 0.255), night);
	rgb = mix(rgb, haze, 0.078 * air);
	rgb = mix(rgb, vec3(dot(rgb, vec3(0.2126, 0.7152, 0.0722))), 0.022 * background + 0.065 * air);
	vec2 offset = uv - vec2(0.5, 0.46);
	float corners = smoothstep(0.045, 0.46, dot(offset, offset));
	rgb *= 1.0 - background * (0.024 + 0.20 * corners + 0.045 * room);

	// Roll off the brightest channel with one scale for all three. Preserve
	// high-energy emission so the gems and lamps can still drive bloom.
	float high = max(max(rgb.r, rgb.g), rgb.b);
	float excess = max(high - 0.835, 0.0);
	float compressed = 0.835 + excess / (1.0 + 7.0 * excess);
	rgb *= min(1.0, compressed / max(high, 0.001));
	rgb = mix(rgb, source, smoothstep(1.06, 1.52, peak));
	return mix(source, rgb, params.grade.x);
}

void main() {
	ivec2 uv = ivec2(gl_GlobalInvocationID.xy);
	ivec2 size = ivec2(params.raster_size);
	if (uv.x >= size.x || uv.y >= size.y) {
		return;
	}

	float center_coverage;
	vec2 coverage = character_mask(uv, center_coverage);
	float mask = coverage.x;
	vec2 edges = depth_edges(uv);
	float edge = mix(edges.x, edges.y, coverage.y);
	float gated = edge * mix(params.environment_outline_strength, 1.0, mask);
	int mode = int(params.debug_mode + 0.5);

	if (mode == 1) {
		float raw = raw_depth(uv);
		float lin = linear_depth(uv);
		float vis = 1.0 - clamp(lin / 12.0, 0.0, 1.0);
		imageStore(color_image, uv, vec4(vis, vis, raw, 1.0));
		return;
	}
	if (mode == 3 || mode == 4) {
		imageStore(color_image, uv, vec4(vec3(gated), 1.0));
		return;
	}
	if (mode == 5) {
		imageStore(color_image, uv, vec4(vec3(mask), 1.0));
		return;
	}

	if (mode == 6) {
		imageStore(color_image, uv, vec4(edges.x * mask, edges.y * mask * coverage.y, 0.0, 1.0));
		return;
	}

	vec4 color = imageLoad(color_image, uv);
	color.rgb *= mix(vec3(1.0), params.outline_color.rgb, clamp(gated * params.outline_strength, 0.0, 1.0));

	if (params.highlight_strength > 0.001) {
		int y_off = int(round(params.highlight_y_offset));
		float hi = highlight_mask(uv + ivec2(0, y_off)) * params.highlight_strength * mask * (1.0 - coverage.y);
		color.rgb += params.highlight_color.rgb * clamp(hi, 0.0, 1.0);
	}

	if (params.grade.x > 0.0) {
		color.rgb = finish_color(color.rgb, uv, 1.0 - center_coverage);
	}
	imageStore(color_image, uv, color);
}
