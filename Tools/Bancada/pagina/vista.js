// Bancada de Animação: a CONTA DA VISTA "lado" e a projeção na tela, em JavaScript puro (navegador e Node; Entrega 4).
//
// Tudo nos EIXOS DA COMPOSIÇÃO e em m do jogo: +X frente do herói, +Y cima, +Z direita do herói, origem no pé dele.
// A página (automacao.js) aplica o giro do herói (grupo "giro" do app.js) para pôr a câmera no mundo do three.js; o comando
// godot-pedido usa a mesma conta para a câmera do pedido. Unidades da cena da página: o mundo do three.js já está em m do
// jogo (o herói é um grupo com escala 1,8 dentro do giro); por isso a câmera daqui vale lá sem conversão de escala.

/** A vista de lado padrão da página (app.js vistaRapida 'dir'): olha para o meio do herói, 3,6 m ao lado, 0,15 m acima. */
export const VISTA_PADRAO = { alvo_y: 0.95, distancia: 3.6, subida: 0.15 };
/** A altura do herói que a vista usa (2 × o alvo da vista padrão): a referência das folgas do enquadramento. */
export const ALTURA_DA_VISTA = 2 * VISTA_PADRAO.alvo_y;

/** A caixa do boneco de treino (vfx.js poeAlvo: a base tem raio 1,05 × r e o corpo vai do chão à altura), ou null. */
export function caixaDoBoneco(alvo) {
  if (!alvo || alvo.tipo !== 'boneco' || !alvo.ligado) return null;
  const d = alvo.distancia.valor, l = alvo.lateral.valor, h = alvo.altura.valor, r = 1.05 * alvo.raio.valor;
  return { min: [d - r, 0, l - r], max: [d + r, h, l + r] };
}

/**
 * A vista "lado" (do lado direito do herói, olhando para -Z): sem alvo, a vista padrão; com o alvo ligado, enquadra herói,
 * alvo, o caminho do rastro e a folga da rajada (a conta que era de automacao.js enquadraLado).
 * fov: graus, vertical; aspecto: largura/altura. Devolve { posicao, alvo, fov_vertical_graus, como }.
 */
export function vistaDoLado({ fov, aspecto, alvo = null }) {
  const caixa = caixaDoBoneco(alvo);
  if (!caixa) {
    const V = VISTA_PADRAO;
    return { posicao: [0, V.alvo_y + V.subida, V.distancia], alvo: [0, V.alvo_y, 0], fov_vertical_graus: fov, como: 'lado (sem alvo: vista do lado direito padrão)' };
  }
  const Hh = ALTURA_DA_VISTA;
  let fMax = Math.max(0.9 * Hh, caixa.min[0], caixa.max[0]);   // a lâmina chega a ~0,9 × a altura à frente
  let yMax = Math.max(1.35 * Hh, caixa.min[1], caixa.max[1]);  // e acima da cabeça
  const fMin = -0.35 * Hh; fMax += 0.25 * Hh; yMax += 0.15 * Hh;   // folga: a rajada espalha além do alvo
  const yMin = -0.05 * Hh, meioF = (fMin + fMax) / 2, meioY = (yMin + yMax) / 2;
  const tg = Math.tan((fov * Math.PI) / 360), dist = 1.08 * Math.max((yMax - yMin) / 2 / tg, (fMax - fMin) / 2 / (tg * aspecto));
  return { posicao: [meioF, meioY, dist], alvo: [meioF, meioY, 0], fov_vertical_graus: fov, como: 'lado (enquadra herói, alvo, rastro e rajada)' };
}

const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cruz = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const norm = (v) => { const l = Math.hypot(v[0], v[1], v[2]); return v.map((x) => x / l); };

/**
 * Projeta o ponto q (eixos da composição, m do jogo) na imagem da câmera { posicao, alvo, fov_vertical_graus, largura,
 * altura }, com "cima" +Y (o lookAt do three.js e do Godot): [px da esquerda, py de cima] ou null atrás da câmera.
 */
export function projetar(cam, q) {
  const f = norm(sub(cam.alvo, cam.posicao)), d = norm(cruz(f, [0, 1, 0])), c = cruz(d, f);
  const v = sub(q, cam.posicao), z = dot(v, f);
  if (!(z > 1e-9)) return null;
  const tg = Math.tan((cam.fov_vertical_graus * Math.PI) / 360), asp = cam.largura / cam.altura;
  return [((dot(v, d) / (z * tg * asp)) * 0.5 + 0.5) * cam.largura, ((-dot(v, c) / (z * tg)) * 0.5 + 0.5) * cam.altura];
}
