// Bancada de Animação: o ALVO DE TREINAMENTO (boneco), em JavaScript puro (navegador e Node). Tudo em metros do jogo,
// nos eixos da composição: +X = frente do herói, +Y = alto, +Z = lado direito; o herói tem os pés na origem.
//
// O corpo do alvo, para as contas de contato, é um cilindro em pé: centro no chão em (distância, 0, lateral), raio e
// altura da composição. O boneco desenhado (vfx.js) fica dentro desse cilindro: poste, tronco e cabeça.
// As contas usam a distância com sinal ao cilindro (negativa = dentro): é convexa, então o ponto da lâmina mais perto do
// alvo sai de uma busca ternária ao longo da lâmina, sem amostragem.

/** Altura de cada ponto do alvo, em fração da altura. */
export const ALTURAS = { base: 0, centro: 0.5, peito: 0.72, cabeca: 0.92 };

/** O corpo do alvo (m do jogo): { c: [x, 0, z], r, h }. */
export const corpo = (alvo) => ({ c: [alvo.distancia.valor, 0, alvo.lateral.valor], r: alvo.raio.valor, h: alvo.altura.valor });

/** Um ponto do alvo (base, centro, peito, cabeca), no eixo dele (m do jogo). */
export function pontoDoAlvo(alvo, ponto) {
  const k = corpo(alvo);
  return [k.c[0], ALTURAS[ponto] * k.h, k.c[2]];
}

/** Distância com sinal do ponto q ao cilindro (m; negativa = dentro). */
export function distancia(q, k) {
  const rad = Math.hypot(q[0] - k.c[0], q[2] - k.c[2]) - k.r;
  const alt = Math.max(-q[1], q[1] - k.h);
  return Math.min(Math.max(rad, alt), 0) + Math.hypot(Math.max(rad, 0), Math.max(alt, 0));
}

/**
 * O ponto da superfície do alvo mais perto de q e a normal para fora ali: { p, n }. Fora: o ponto do cilindro mais perto.
 * Dentro: o empurrão mais curto até a superfície (lado, topo ou chão). No eixo, a normal aponta para o herói.
 */
export function superficie(q, k) {
  const dx = q[0] - k.c[0], dz = q[2] - k.c[2], rh = Math.hypot(dx, dz);
  const rx = rh > 1e-9 ? dx / rh : -Math.sign(k.c[0]) || -1, rz = rh > 1e-9 ? dz / rh : 0;   // radial (no eixo: para o herói)
  const lado = [k.c[0] + rx * k.r, Math.min(k.h, Math.max(0, q[1])), k.c[2] + rz * k.r];
  if (distancia(q, k) > 0) {
    const p = [k.c[0] + rx * Math.min(rh, k.r), Math.min(k.h, Math.max(0, q[1])), k.c[2] + rz * Math.min(rh, k.r)];
    const d = [q[0] - p[0], q[1] - p[1], q[2] - p[2]], l = Math.hypot(...d);
    return { p, n: l > 1e-9 ? d.map((x) => x / l) : [rx, 0, rz] };
  }
  const paraLado = k.r - rh, paraTopo = k.h - q[1], paraChao = q[1];
  if (paraLado <= paraTopo && paraLado <= paraChao) return { p: lado, n: [rx, 0, rz] };
  if (paraTopo <= paraChao) return { p: [q[0], k.h, q[2]], n: [0, 1, 0] };
  return { p: [q[0], 0, q[2]], n: [0, -1, 0] };
}

/**
 * O ponto do segmento a→b (a lâmina, m do jogo) mais perto do alvo: { f (0 = a, 1 = b), q (na lâmina), d (distância com
 * sinal), p (na superfície do alvo), n (normal para fora) }. Busca ternária na distância com sinal (convexa).
 */
export function maisPerto(a, b, k) {
  const em = (f) => [a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f, a[2] + (b[2] - a[2]) * f];
  let lo = 0, hi = 1;
  for (let i = 0; i < 80; i++) {
    const m1 = lo + (hi - lo) / 3, m2 = hi - (hi - lo) / 3;
    if (distancia(em(m1), k) <= distancia(em(m2), k)) hi = m2; else lo = m1;
  }
  let f = (lo + hi) / 2;
  for (const x of [0, 1]) if (distancia(em(x), k) < distancia(em(f), k)) f = x;
  const q = em(f), s = superficie(q, k);
  return { f, q, d: distancia(q, k), p: s.p, n: s.n };
}
