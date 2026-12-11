// Bancada de Animação: contas de COR (F2-E1), em JavaScript puro (navegador e Node). Só conta: sem tela, sem three.js.
//
// corViva é a conta do "rastro saturado" do jogo: WeaponTrail.Vivid(color) = a mesma matiz e o mesmo valor, com a
// saturação s' = min(1, s × 1,6 + 0,1); o alfa passa sem mudar. O jogo a faz com Color.ToHsv e Color.FromHsv do Godot.
//
// A CONFIRMAR NA RODADA DO GODOT: a ida e a volta em HSV abaixo foram escritas a partir da descrição do contrato da
// F2-E1 (o arquiteto as escreveu de memória), não copiadas do código do Godot. A referência é o WeaponTrail.Vivid do
// jogo; os casos do grupo "cor_viva" de Tools/Efeitos/TesteComposicao/esperado.json estão prontos para essa conferência
// (até 1e-6: o Godot calcula em 32 bits). Dois pontos que a descrição deixa em aberto e que aqui ficaram assim:
//   - empate no máximo: vale a ordem vermelho, verde, azul (quem for igual ao máximo primeiro nessa ordem);
//   - a saturação da ida é d ÷ max (o contrato); 1 − min ÷ max dá o mesmo número fora do último dígito.
// Não há cópia desta conta em C#: quem satura no jogo é o próprio WeaponTrail.Vivid.

/** O fator e a soma do ajuste de saturação do WeaponTrail.Vivid (Client/Scripts/Effects/WeaponTrail.cs). */
export const VIVA = { fator: 1.6, soma: 0.1 };

/** [h, s, v] de uma cor (canais de 0 a 1): h de 0 a 1 (0 no cinza), s = d ÷ max (0 no preto), v = max. */
export function paraHsv(r, g, b) {
  const max = Math.max(r, g, b), min = Math.min(r, g, b), d = max - min;
  let h = 0;
  if (d !== 0) {
    if (r === max) h = (g - b) / d;
    else if (g === max) h = 2 + (b - r) / d;
    else h = 4 + (r - g) / d;
    h /= 6;
    if (h < 0) h += 1;
  }
  return [h, max === 0 ? 0 : d / max, max];
}

/** [r, g, b] de uma cor em HSV (h de 0 a 1, s e v de 0 a 1). */
export function deHsv(h, s, v) {
  if (s === 0) return [v, v, v];
  const h6 = (h * 6) % 6, i = Math.floor(h6), f = h6 - i;
  const p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
  switch (i) {
    case 0: return [v, t, p];
    case 1: return [q, v, p];
    case 2: return [p, v, t];
    case 3: return [p, q, v];
    case 4: return [t, p, v];
    default: return [v, p, q];
  }
}

/** A cor do rastro saturado: [r, g, b] (canais de 0 a 1). O alfa não entra: passa sem mudar. */
export function corViva(r, g, b) {
  const [h, s, v] = paraHsv(r, g, b);
  return deHsv(h, Math.min(1, s * VIVA.fator + VIVA.soma), v);
}

/** "#rrggbb" → [r, g, b] de 0 a 1. */
export const hexParaRgb = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255);
/** [r, g, b] de 0 a 1 → "#rrggbb" (cada canal arredondado para 1/255 e preso a 0–255). */
export const rgbParaHex = (rgb) => '#' + rgb.map((x) => Math.min(255, Math.max(0, Math.round(x * 255))).toString(16).padStart(2, '0')).join('');

// ==== a cor da fita do rastro como a bancada a desenha =====================================================================
/** A força do rastro comum do jogo (WeaponTrail.Follow sem "saturated"): a bancada desenha a cor inteira nessa força. */
export const FORCA_DE_REFERENCIA = 1.6;
/**
 * As duas cores da fita, [r, g, b] de 0 a 1: na BASE (o lado do cabo) e na PONTA. Segue a conta do material do jogo
 * (Shaders/vfx_brilho.gdshader, com a fita do WeaponTrail: UV.x 0 no cabo e 0,5 na ponta):
 *   cor      a do arquivo; com saturar, passa antes pelo corViva (WeaponTrail.Vivid);
 *   força    multiplica a cor; a tela da bancada não tem o brilho de tela do jogo (acima de 1 ele estoura), então a
 *            bancada desenha cor × força ÷ 1,6, presa a 1: a força 1,6 do rastro comum mostra a cor inteira;
 *   miolo    o "core_white": a cor vai para o branco na proporção miolo × 0,5 na ponta e 0 na base, em linha reta entre
 *            as duas (a fita da bancada tem um vértice na base e um na ponta: a mistura por vértice dá a mesma reta).
 * Sem "saturar" e sem "miolo" no arquivo vale false e 0,3 (o rastro do ataque de hoje). A aparência final (aditivo sobre
 * o chão, brilho de tela) só se vê no jogo.
 */
export function corDaFita({ cor, forca, saturar = false, miolo = 0.3 }) {
  const rgb = Array.isArray(cor) ? cor : hexParaRgb(cor);
  const viva = saturar ? corViva(rgb[0], rgb[1], rgb[2]) : rgb;
  const base = viva.map((x) => Math.min(1, (x * forca) / FORCA_DE_REFERENCIA));
  const m = Math.min(1, Math.max(0, miolo * 0.5));
  return { base, ponta: base.map((x) => x + (1 - x) * m) };
}
