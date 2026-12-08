shader_type spatial;

// Labareda procedural (VFX, 2026-12-08). Arte própria, sem textura: a forma e o tremor vêm de ruído calculado aqui.
// Feita para MultiMesh de QuadMesh 1x1 (uma chamada de desenho para todas as labaredas de um efeito).
// Cada labareda fica em pé no ponto da instância (inclinada pelo giro da instância), virada para a câmera em volta
// do eixo vertical e um pouco deitada para ela (a câmera do jogo olha de cima). Larga embaixo, fina em cima; amarela no pé, brasa na ponta.
// Dados por instância (INSTANCE_CUSTOM):
//   x = vida de 0 a 1 (menor que 0 = ainda não nasceu; 1 = acabou);  y = semente (0 a 1);
//   z = altura em metros;  w = largura em metros.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform vec4 hot : source_color = vec4(1.0, 0.86, 0.42, 1.0);
uniform vec4 mid : source_color = vec4(1.0, 0.42, 0.07, 1.0);
uniform vec4 low : source_color = vec4(0.5, 0.06, 0.0, 1.0);
uniform float strength : hint_range(0.0, 4.0) = 1.8;
uniform float lean : hint_range(0.0, 1.0) = 0.45;

varying vec4 data;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p) {
	return 0.55 * noise(p) + 0.3 * noise(p * 2.07) + 0.15 * noise(p * 4.31);
}

void vertex() {
	data = INSTANCE_CUSTOM;
	float life = data.x;
	float alive = (life < 0.0 || life >= 1.0) ? 0.0 : 1.0;
	// nasce baixa e cresce rápido; no fim encolhe para o chão
	float grow = clamp(life * 6.0, 0.0, 1.0) * (1.0 - 0.45 * smoothstep(0.55, 1.0, life));
	vec2 size = vec2(data.w, data.z) * vec2(mix(0.6, 1.0, grow), grow) * alive;
	vec3 base = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	vec3 right = INV_VIEW_MATRIX[0].xyz;
	right = normalize(vec3(right.x, 0.0, right.z) + vec3(1e-4, 0.0, 0.0));
	// o eixo Y da instância inclina cada labareda (girar a instância = chama torta); depois deita um pouco para a câmera
	vec3 up = normalize(mix(normalize(MODEL_MATRIX[1].xyz), INV_VIEW_MATRIX[1].xyz, lean));
	// sobe um pouco ao longo da vida (a chama se solta do chão)
	base.y += life * 0.25 * data.z;
	vec3 world = base + right * VERTEX.x * size.x + up * (VERTEX.y + 0.5) * size.y;
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}

void fragment() {
	float life = data.x;
	float seed = data.y;
	float y = 1.0 - UV.y;          // 0 no pé, 1 na ponta
	float t = TIME * 1.3 + seed * 17.0;
	float n = fbm(vec2(UV.x * 2.6 + seed * 9.0, y * 2.2 - t * 2.8));
	float x = (UV.x - 0.5) + (n - 0.5) * 0.55 * y;               // a ponta balança mais que o pé
	float half_width = mix(0.46, 0.03, pow(y, 0.7));               // larga embaixo, fina em cima
	float body = 1.0 - smoothstep(half_width * 0.45, half_width, abs(x));
	float tip = 1.0 - smoothstep(0.45, 0.95, y + (n - 0.5) * 0.45 + life * 0.3); // a ponta recua quando a chama morre
	float foot = smoothstep(0.0, 0.1, y);
	float shape = body * tip * foot;
	float heat = clamp((1.0 - abs(x) / max(half_width, 0.01)) * (1.15 - y) + (n - 0.5) * 0.25, 0.0, 1.0);
	vec3 color = heat > 0.55 ? mix(mid.rgb, hot.rgb, (heat - 0.55) / 0.45) : mix(low.rgb, mid.rgb, heat / 0.55);
	float out_fade = 1.0 - smoothstep(0.6, 1.0, life);
	ALBEDO = color * strength;
	ALPHA = clamp(shape * out_fade * (0.55 + 0.45 * n), 0.0, 1.0);
}
