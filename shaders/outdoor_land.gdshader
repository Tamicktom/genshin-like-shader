shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;

// Mesh vertex colours are authored in sRGB. UV.x selects the paint treatment.
uniform float night = 0.0;
uniform bool lawn = false;
uniform vec4 albedo_color : source_color = vec4(0.51, 0.72, 0.32, 1.0);
varying vec3 world;
varying float paint;

#include "res://shaders/outdoor_noise.gdshaderinc"

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	paint = lawn ? 0.0 : UV.x;
}

#include "res://shaders/ground_contact.gdshaderinc"

void fragment() {
	vec2 p = world.xz + world.y * vec2(0.6,1.5);
	vec3 color = pow(clamp(COLOR.rgb,vec3(0.0),vec3(1.0)),vec3(2.2));
	if (paint < 0.5) {
		float patch = noise(p*0.69)*0.71 + noise(p*3.0)*0.29;
		color = albedo_color.rgb * mix(vec3(0.38,0.61,1.06),vec3(1.4,1.10,0.84), smoothstep(0.32,0.68,patch));
	} else if (abs(paint-2.0) < 0.5) {
		float vein = noise(p*3.4) + noise(p*13.0)*0.32 + noise(p*32.0)*0.13;
		color *= 0.83 + 0.11*smoothstep(0.35,0.39,vein) + 0.10*smoothstep(0.7,0.74,vein);
	} else if (abs(paint-4.0) < 0.5) {
		float petals = noise(p*17.0) + noise(p*43.0)*0.55;
		color *= 0.8 + smoothstep(0.66,0.77,petals)*0.22 + smoothstep(1.01,1.06,petals)*0.17;
	} else if (abs(paint-6.0) < 0.5) {
		vec2 grain = world.xz * 13.0 + world.y * vec2(1.7,2.4);
		float streak = noise(grain) + 0.25*noise(grain*3.2);
		color *= 0.72 + 0.42*smoothstep(0.35,0.47,streak) + 0.54*smoothstep(0.85,0.92,streak);
	} else if (abs(paint-7.0) < 0.5) {
		color *= mix(vec3(0.62,0.43,0.69),vec3(1.0),smoothstep(0.53,1.9,world.y));
	} else if (abs(paint-8.0) < 0.5) {
		// Darken the paper towards the sill behind the wooden lattice.
		float transmission = smoothstep(0.4, 2.6, world.y) + 0.055 * noise(p * 24.0);
		color *= mix(vec3(0.48,0.40,0.61),vec3(1.0),transmission);
	}
	ALBEDO = color * contact_transmission(world);
	if (abs(paint-5.0) < 0.5) EMISSION = color * 1.5;
	if (abs(paint-8.0) < 0.5) EMISSION = color * mix(0.48,0.12,night);
}

void light() {
	float nl = dot(NORMAL,LIGHT);
	if (!LIGHT_IS_DIRECTIONAL) {
		DIFFUSE_LIGHT += LIGHT_COLOR * min(ATTENUATION, 1.0) * max(nl, 0.0);
	} else {
		// Soft clusters, with sharper cel edges on stone and timber.
		float band = smoothstep(-0.08,0.06,nl);
		if (abs(paint-3.0) < 0.5) band = 0.91;
		if (abs(paint-4.0) < 0.5) band = mix(0.22,1.0,smoothstep(-0.4,0.35,nl));
		if (abs(paint-7.0) < 0.5) band = smoothstep(-0.21,0.94,nl);
		float sun = band * smoothstep(0.02,0.86,ATTENUATION);
		vec3 shade = vec3(0.41,0.46,0.72);
		if (abs(paint-4.0) < 0.5) shade = vec3(0.62,0.54,0.88);
		shade *= mix(vec3(1.0),vec3(0.24,0.29,0.42),night);
		vec3 key = LIGHT_COLOR * 0.72;
		DIFFUSE_LIGHT += mix(shade * mix(vec3(1.0),key,0.36),key,sun);
	}
}
