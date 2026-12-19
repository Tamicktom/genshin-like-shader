shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;

// One continuous paper backdrop on the inside of a box. The gradient stays
// fixed during light sweeps. Only the floor picks up the character's shadow.
uniform vec3 upper : source_color = vec3(0.23, 0.31, 0.42);
uniform vec3 lower : source_color = vec3(0.54, 0.64, 0.70);
varying float floor_weight;

#include "res://shaders/ground_contact.gdshaderinc"

void fragment() {
	vec2 p = SCREEN_UV - vec2(0.5, 0.43);
	float vignette = smoothstep(0.12, 0.65, length(p));
	ALBEDO = mix(upper, lower, smoothstep(-0.15, 1.05, SCREEN_UV.y)) * (1.0 - 0.36 * vignette);
	vec3 world = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	ALBEDO *= contact_transmission(world);
	floor_weight = 1.0 - smoothstep(0.0, 0.1, world.y);
}

void light() {
	if (LIGHT_IS_DIRECTIONAL) {
		DIFFUSE_LIGHT += vec3(1.0 - 0.48 * floor_weight * (1.0 - ATTENUATION));
	} else {
		DIFFUSE_LIGHT += floor_weight * LIGHT_COLOR * ATTENUATION * max(0.0, dot(NORMAL, LIGHT));
	}
}
