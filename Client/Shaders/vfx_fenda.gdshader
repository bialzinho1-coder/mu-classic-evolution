shader_type spatial;

// Fenda no chão (VFX, 2026-12-08). Arte própria, sem textura. Desenhada sobre as fitas de Vfx.Ribbons (UV.x atravessa
// a largura, UV.y corre ao longo da rachadura de 0 a 1). Uma passada só: borda escura e quebrada (o chão rachado) e,
// no fundo, a brasa (acima de 1, para o brilho da tela pegar). A borda e a largura da brasa variam com ruído ao longo.
// Por instância: tint = cor da brasa; heat = quanto a brasa está acesa (1 = viva, 0 = só a fenda escura);
// fade = apagar tudo; reveal = até onde a rachadura já correu (UV.y).
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform vec4 rim : source_color = vec4(0.03, 0.018, 0.01, 0.9);
uniform float glow_strength : hint_range(0.0, 4.0) = 1.5;
uniform float front_soft : hint_range(0.001, 0.2) = 0.025;

instance uniform vec4 tint : source_color = vec4(1.0, 0.42, 0.06, 1.0);
instance uniform float heat = 1.0;
instance uniform float fade = 1.0;
instance uniform float reveal = 2.0;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

void fragment() {
	float across = abs(UV.x * 2.0 - 1.0);
	float along = UV.y;
	// borda quebrada: cada lado com o seu ruído, em duas escalas
	float side = UV.x > 0.5 ? 31.0 : 0.0;
	float broken = 0.62 + 0.38 * (0.65 * noise(vec2(along * 70.0 + side, 1.7)) + 0.35 * noise(vec2(along * 210.0 + side, 5.3)));
	float rim_alpha = 1.0 - smoothstep(broken - 0.1, broken, across);
	// a brasa no fundo: fina, com a largura variando e uns pontos mais quentes
	float core_width = 0.16 * (0.55 + 0.9 * noise(vec2(along * 28.0, 9.1)));
	float core = 1.0 - smoothstep(core_width * 0.35, core_width, across);
	float hot_spot = 0.75 + 0.5 * noise(vec2(along * 55.0, 3.3));
	float glow = core * heat * hot_spot;
	float front = 1.0 - smoothstep(reveal - front_soft, reveal, along);
	vec3 ember = mix(tint.rgb, vec3(1.0, 0.82, 0.45), clamp(core * core * heat * 0.18, 0.0, 1.0)) * glow_strength;
	ALBEDO = mix(rim.rgb, ember, clamp(glow, 0.0, 1.0));
	ALPHA = clamp(max(rim.a * rim_alpha, glow) * COLOR.a * fade * front, 0.0, 1.0);
}
