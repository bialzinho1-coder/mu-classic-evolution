shader_type spatial;
render_mode cull_disabled;

// Monstro dourado (invasão dourada): o mesmo modelo do monstro comum, com a textura dele lida só pelo claro-escuro
// e pintada em ouro. Autoral. Usado pela tabela Variants da classe Monster (Client/Scripts/Game.cs).
// O claro-escuro da textura original fica (escamas, dobras, sombra pintada); a cor some. Metal polido, com um
// brilho de contorno e um clarão que sobe pelo corpo de tempos em tempos, pra ler como ouro e não como amarelo.
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 gold_dark : source_color = vec3(0.30, 0.15, 0.03);
uniform vec3 gold_mid : source_color = vec3(0.92, 0.58, 0.10);
uniform vec3 gold_light : source_color = vec3(1.0, 0.84, 0.38);
uniform float metallic : hint_range(0.0, 1.0) = 0.85;
uniform float roughness : hint_range(0.0, 1.0) = 0.30;
uniform float glow : hint_range(0.0, 1.0) = 0.16;      // luz própria: o ouro não apaga na sombra
uniform float rim : hint_range(0.0, 2.0) = 0.55;       // brilho no contorno
uniform float glint : hint_range(0.0, 2.0) = 0.45;     // força do clarão que passa
uniform float glint_every = 2.6;                        // segundos entre um clarão e outro

varying vec3 model_pos;
varying float phase;

void vertex() {
	model_pos = VERTEX;
	phase = dot(NODE_POSITION_WORLD, vec3(0.37, 0.0, 0.53));   // cada monstro brilha na sua hora
}

void fragment() {
	vec3 tex = texture(albedo_tex, UV).rgb;
	float light = smoothstep(0.04, 0.90, dot(tex, vec3(0.299, 0.587, 0.114)));   // pele clara não vira amarelo pálido
	vec3 gold = light < 0.5 ? mix(gold_dark, gold_mid, light * 2.0) : mix(gold_mid, gold_light, light * 2.0 - 1.0);
	ALBEDO = gold;
	METALLIC = metallic;
	ROUGHNESS = roughness;
	SPECULAR = 0.7;
	float edge = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 3.0);
	// uma faixa de luz que sobe do pé à cabeça e some
	float sweep = fract((TIME + phase) / glint_every) * 4.2 - 0.6;   // do pé até 3,6 (o Giant tem 3 de altura)
	float band = 1.0 - smoothstep(0.0, 0.16, abs(model_pos.y - sweep));
	EMISSION = gold * glow + gold_light * (edge * rim + band * glint * (0.35 + 0.65 * light));
}
