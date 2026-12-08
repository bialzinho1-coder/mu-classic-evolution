shader_type spatial;

// Efeitos das habilidades (VFX, 2026-12-08): a parte escura (fenda no chão, sombra de contraste), misturada por cima
// do chão. Mesmos parâmetros por instância do vfx_brilho (fade, reveal) para andar junto com a parte que brilha.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform vec4 color : source_color = vec4(0.06, 0.025, 0.01, 0.8);
uniform float edge_soft : hint_range(0.0, 1.0) = 0.5;
uniform float front_soft : hint_range(0.001, 0.5) = 0.05;

instance uniform float fade = 1.0;
instance uniform float reveal = 2.0;

void fragment() {
	float across = abs(UV.x * 2.0 - 1.0);
	float edge = edge_soft < 0.01 ? 1.0 : 1.0 - smoothstep(1.0 - edge_soft, 1.0, across);
	float front = 1.0 - smoothstep(reveal - front_soft, reveal, UV.y);
	ALBEDO = color.rgb;
	ALPHA = clamp(color.a * COLOR.a * fade * edge * front, 0.0, 1.0);
}
