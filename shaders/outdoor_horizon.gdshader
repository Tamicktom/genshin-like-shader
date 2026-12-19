shader_type spatial;
render_mode unshaded, fog_disabled, depth_draw_opaque;

uniform float sunset = 0.0;
uniform float night = 0.0;

vec3 palette(vec3 day, vec3 dusk, vec3 moon) {
	return mix(mix(day, dusk, sunset), moon, night);
}
varying vec3 ray;

#include "res://shaders/outdoor_noise.gdshaderinc"

void vertex() {
	ray = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz - CAMERA_POSITION_WORLD;
}

void fragment() {
	vec3 d = normalize(ray);
	vec3 mist = palette(vec3(0.63,0.87,1.0), vec3(1.0,0.58,0.32), vec3(0.071,0.104,0.24));
	if (d.y > 0.0) {
		// Broken banks with a flat base and scalloped upper edges.
		vec2 p = vec2(atan(d.x, -d.z) * 4.0, d.y * 9.0);
		float wisps = noise(p * vec2(6.0,14.0));
		float cumulus = noise(p) * 0.63 + noise(p*2.8) * 0.26 + noise(p*7.0)*0.11;
		float bank = cumulus + 0.078*wisps - 0.12*smoothstep(0.04,0.4,d.y);
		if (bank < 0.55 || d.y < 0.008) discard;
		vec3 shadow = palette(vec3(0.42,0.70,0.94), vec3(0.68,0.32,0.47), vec3(0.028,0.039,0.12));
		vec3 light = palette(vec3(1.0,0.99,0.98), vec3(1.15,0.70,0.45), vec3(0.135,0.16,0.33));
		float lining = smoothstep(0.54,0.60,bank) - smoothstep(0.60,0.66,bank);
		vec3 cloud = mix(shadow, light, 0.48 + 0.22*lining + 0.08*wisps);
		ALBEDO = mix(mist,cloud,smoothstep(0.0,0.10,d.y));
	} else {
		// Anchor highlights to the sea plane as the camera orbits.
		float distance_to_sea = length(ray);
		vec2 water = CAMERA_POSITION_WORLD.xz + ray.xz;
		vec2 p = mat2(vec2(0.94,0.342),vec2(-0.342,0.94))*water;
		float depth = smoothstep(10.0,85.0,distance_to_sea);
		float pools = noise(p*vec2(0.09,0.18));
		vec3 shallow = palette(vec3(0.035,0.55,0.64), vec3(0.59,0.30,0.45), vec3(0.018,0.083,0.16));
		vec3 deep = palette(vec3(0.04,0.24,0.54), vec3(0.24,0.20,0.47), vec3(0.014,0.03,0.091));
		vec3 sea = mix(shallow,deep,clamp(depth + pools*0.40, 0.0, 1.0));
		float ripple = noise(p*vec2(0.72,5.0))+0.18*noise(p*vec2(2.0,15.0));
		float glints = 0.56*smoothstep(0.92,0.99,ripple) + 0.12*smoothstep(0.63,0.69,ripple);
		sea += glints * mist * (1.0-depth);
		ALBEDO = mix(sea,mist,smoothstep(25.0,137.0,distance_to_sea));
	}
}
