shader_type canvas_item;

// Esfera de HP/MP estilo MU (autoral): líquido que sobe/desce com uma onda, brilho e aro dourado.
uniform float fill : hint_range(0.0, 1.0) = 1.0;
uniform vec4 liquid_color : source_color = vec4(0.75, 0.08, 0.08, 1.0);
uniform vec4 empty_color : source_color = vec4(0.05, 0.035, 0.03, 1.0);
uniform vec4 rim_color : source_color = vec4(0.78, 0.62, 0.30, 1.0);

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	if (r > 1.0) {
		discard;
	}

	float level = 1.0 - fill * 2.0;
	float wave = 0.035 * sin(p.x * 6.0 + TIME * 2.2) * step(0.02, fill) * step(fill, 0.98);
	float liquid = step(level + wave, p.y);

	vec3 liquid_shaded = liquid_color.rgb * (0.55 + 0.6 * (1.0 - (p.y + 1.0) * 0.5));
	vec3 col = mix(empty_color.rgb, liquid_shaded, liquid);

	float highlight = smoothstep(0.5, 0.0, length(p - vec2(-0.32, -0.42)));
	col += highlight * 0.28;

	float rim = smoothstep(0.84, 0.92, r);
	col = mix(col, rim_color.rgb * (0.65 + 0.35 * (1.0 - (p.y + 1.0) * 0.5)), rim);

	COLOR = vec4(col, 1.0 - smoothstep(0.975, 1.0, r));
}
