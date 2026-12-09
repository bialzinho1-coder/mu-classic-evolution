shader_type spatial;

// Efeitos das habilidades (VFX, 2026-12-08, lotes 1 e 2): o mesmo vfx_brilho, mas desenhado POR CIMA de tudo
// (depth_test_disabled). Usado SÓ como a passada fraca de raio-x (Vfx.XrayPiece, ~25% da força) por cima da passada
// forte, que tem teste de profundidade: o alvo não esconde por completo a forma do golpe que fica atrás dele (a meia-lua
// em pé, a lança da estocada, a marca no alvo) e a parede continua parede. Nenhuma peça forte usa este shader.
// Arte própria, sem textura: brilho aditivo pela cor do vértice.
// Um material só para muitos efeitos; o que muda por efeito vai por instância (instance uniform):
//   tint   = cor e força; fade = apagar (1 = aceso, 0 = sumiu);
//   reveal = até onde a peça já apareceu ao longo do comprimento (UV.y de 0 a 1; 2 = inteira).
// A largura da peça é UV.x de 0 a 1: as bordas esmaecem (edge_soft) e o meio fica mais claro (core_white).
render_mode unshaded, blend_add, depth_draw_never, depth_test_disabled, cull_disabled, shadows_disabled, fog_disabled;

uniform float edge_soft : hint_range(0.0, 1.0) = 0.6;
uniform float core_white : hint_range(0.0, 2.0) = 0.6;
uniform float front_soft : hint_range(0.001, 0.5) = 0.05;
// ponta mais forte (acima de 1, o brilho da tela pega): só nas peças que correm ao longo de UV.y, como as lâminas
uniform float tip_boost : hint_range(0.0, 4.0) = 0.0;

instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform float fade = 1.0;
instance uniform float reveal = 2.0;

void fragment() {
	float across = abs(UV.x * 2.0 - 1.0);
	float edge = edge_soft < 0.01 ? 1.0 : 1.0 - smoothstep(1.0 - edge_soft, 1.0, across);
	float front = 1.0 - smoothstep(reveal - front_soft, reveal, UV.y);
	vec3 base = tint.rgb * COLOR.rgb;
	ALBEDO = mix(base, vec3(1.0), clamp((1.0 - across) * core_white * 0.5, 0.0, 1.0)) * (1.0 + tip_boost * smoothstep(0.78, 1.0, UV.y));
	ALPHA = clamp(tint.a * COLOR.a * fade * edge * front, 0.0, 1.0);
}
