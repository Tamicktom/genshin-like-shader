// Ground receivers share the same inverse pose, in Raiden's imported units
// (10 units per metre). The anchors follow the turntable and camera orbits.
uniform mat4 contact_from_world;
uniform bool ground_contact = false;

float sole_distance(vec2 p, vec2 a, vec2 b) {
	vec2 axis = b - a;
	vec2 delta = p - a;
	return length(delta - axis * clamp(dot(delta, axis) / dot(axis, axis), 0.0, 1.0));
}

vec3 contact_transmission(vec3 world_position) {
	if (!ground_contact) return vec3(1.0);
	vec3 p = (contact_from_world * vec4(world_position, 1.0)).xyz;
	if (abs(p.y) > 0.65 || dot(p.xz, p.xz) > 36.0) return vec3(1.0);

	// Fit the actual two soles in the supplied pose. The rear heel is raised.
	float front = sole_distance(p.xz, vec2(1.14, 0.02), vec2(1.22, 1.31));
	float toe = sole_distance(p.xz, vec2(1.15, -1.82), vec2(1.17, -1.42));
	float back = sole_distance(p.xz, vec2(1.32, -2.60), vec2(1.17, -1.42));
	float core = 1.0 - smoothstep(0.18, 0.64, min(front, toe));
	float soft = 1.0 - smoothstep(0.02, 1.55, min(front, back));
	float occlusion = (0.48 * core + 0.32 * soft) * (1.0 - smoothstep(0.06, 0.65, abs(p.y)));
	return vec3(1.0) - vec3(1.0, 0.97, 0.77) * occlusion;
}
