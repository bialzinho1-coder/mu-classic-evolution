// Bancada de Animação: as contas de ESQUELETO, PESOS e DEFORMAÇÃO da malha, em JavaScript puro (navegador e Node).
//
// No glTF a malha com pele ignora o giro do próprio nó: as posições dos vértices já estão no espaço de ligação do
// esqueleto (o mesmo dos ossos). Eixos do arquivo: X = frente, Y = altura, Z = lado (esquerda do herói = Z negativo,
// direita = Z positivo). O modelo tem ~1 m; o jogo o escala 1,8 (CM = 180), e os números do painel são do jogo.
// A conferência destas contas está em testes/validar_esqueleto.mjs (contra uma conta refeita à parte).

import { pos } from './glb.js';

export const CM = 180;
const PERNA = ['UpLeg', 'Leg', 'Foot', 'ToeBase', 'Toe_End'];

// ==== LIMITES (todos PROVISÓRIOS: a equipe ainda não tem regra escrita de pele e pesos) ================================
export const LIMITES_MALHA = {
  provisorio: true,
  meio: 0.01,                 // vértice a menos de 1 cm (modelo) do meio (|z|) não tem lado: não conta como "perna errada"
  perna_errada: {             // vértices de um lado com peso da perna do OUTRO lado, por malha e por lado
    conta_acima: 0.15,        // conta o vértice se o peso errado passa de 15%
    amarelo_vertices: 20,     // mais de 20 vértices acima de 15% = amarelo
    forte: 0.30, vermelho_vertices: 50,   // mais de 50 vértices acima de 30% = vermelho
    motivo: 'Ponto de um lado preso também à perna do outro lado estica quando as pernas abrem, e de lado parece uma perna que deforma sozinha. Pode ser coxa ou uma placa pendurada que cruza o meio (na calça do conjunto 1 são as placas: cortar o peso por lado rasga a peça, ver o relatório de 2026-12-10). Os números são propostos pela bancada.',
  },
  deformacao: {
    estica: 1.5, encolhe: 0.6,    // aresta fora do limite: mais de 1,5× ou menos de 0,6× do comprimento no descanso
    escala_min: 0.5, escala_max: 2.0,   // escala fixa das cores (0,5× azul pleno, 1× cinza, 2× vermelho pleno)
    amarelo_arestas: 20, vermelho_arestas: 60,   // arestas fora do limite num quadro, por lado
    motivo: 'Proposto pelo coordenador (2026-12-10): aresta que passa de 1,5× ou encolhe abaixo de 0,6× do descanso. Provisório.',
  },
  simetria: { amarelo_cm: 0.5, vermelho_cm: 2.0, motivo: 'Diferença entre a junta esquerda e o espelho da direita no descanso (cm do jogo). Provisório.' },
  descanso: { amarelo: 1e-4, vermelho: 1e-2, motivo: 'Maior diferença de matriz entre o descanso dos nós e a ligação da pele (inversa das matrizes de ligação).' },
};

export const ladoDoOsso = (nome) => (nome.startsWith('Left') ? 'E' : nome.startsWith('Right') ? 'D' : null);

// ==== malhas com pele ===================================================================================================
/** As malhas com pele do arquivo: { nome, no, P, J, W, n, tri (Uint32Array, índices já somados por primitiva), prims: [contagens] } */
export function malhasDaPele(g) {
  const out = [];
  g.doc.nodes.forEach((nd, i) => {
    if (nd.mesh === undefined || nd.skin === undefined) return;
    const md = g.meshData(i);
    const prims = [], tri = [];
    let off = 0;
    for (const prim of g.doc.meshes[nd.mesh].primitives) {
      const cnt = g.accessor(prim.attributes.POSITION).count;
      prims.push(cnt);
      if (prim.indices !== undefined) { const I = g.accessor(prim.indices).data; for (let k = 0; k < I.length; k++) tri.push(I[k] + off); }
      else for (let k = 0; k < cnt; k++) tri.push(k + off);
      off += cnt;
    }
    out.push({ nome: nd.name, no: i, ...md, tri: Uint32Array.from(tri), prims });
  });
  return out;
}

/** Peso de cada perna num vértice: [esquerda, direita]. */
export function pesoDasPernas(m, sk, v) {
  const L = PERNA_SET(sk);
  let wl = 0, wr = 0;
  for (let k = 0; k < 4; k++) { const j = m.J[v * 4 + k], w = m.W[v * 4 + k]; if (L.E.has(j)) wl += w; else if (L.D.has(j)) wr += w; }
  return [wl, wr];
}
const cachePerna = new WeakMap();
function PERNA_SET(sk) {
  if (!cachePerna.has(sk)) cachePerna.set(sk, { E: new Set(PERNA.map((b) => sk.index['Left' + b]).filter((x) => x !== undefined)), D: new Set(PERNA.map((b) => sk.index['Right' + b]).filter((x) => x !== undefined)) });
  return cachePerna.get(sk);
}
/** Lado do vértice pela posição de ligação: 'E' (z < -meio), 'D' (z > meio) ou null (no meio). */
export const ladoDoVertice = (m, v) => { const z = m.P[v * 3 + 2]; return z < -LIMITES_MALHA.meio ? 'E' : z > LIMITES_MALHA.meio ? 'D' : null; };

/** Contagem de vértices com peso da perna do outro lado, por lado: { E: {pernas, c05, c15, c30, c50, faixa}, D: {...} } */
export function pernaErrada(m, sk) {
  const r = { E: { pernas: 0, c05: 0, c15: 0, c30: 0, c50: 0, ys: [], zs: [] }, D: { pernas: 0, c05: 0, c15: 0, c30: 0, c50: 0, ys: [], zs: [] } };
  for (let v = 0; v < m.n; v++) {
    const [wl, wr] = pesoDasPernas(m, sk, v);
    if (wl + wr < 0.02) continue;
    const s = ladoDoVertice(m, v);
    if (!s) continue;
    const e = s === 'E' ? wr : wl, o = r[s];
    o.pernas++;
    if (e > 0.05) o.c05++;
    if (e > 0.15) { o.c15++; o.ys.push(m.P[v * 3 + 1]); o.zs.push(Math.abs(m.P[v * 3 + 2])); }
    if (e > 0.30) o.c30++;
    if (e > 0.50) o.c50++;
  }
  for (const s of ['E', 'D']) {
    const o = r[s];
    o.faixa = o.ys.length ? { y: [Math.min(...o.ys) * 100, Math.max(...o.ys) * 100], meio: Math.max(...o.zs) * 100 } : null;   // cm do MODELO
    delete o.ys; delete o.zs;
  }
  return r;
}
export function sevPernaErrada(o) {
  const L = LIMITES_MALHA.perna_errada;
  return o.c50 > 0 || o.c30 > L.vermelho_vertices ? 2 : o.c15 > L.amarelo_vertices ? 1 : 0;
}

// ==== o relatório estático do esqueleto e da malha =========================================================================
export function relatorioEsqueleto(g, sk) {
  const doc = g.doc;
  const cont = {};
  doc.nodes.forEach((n) => { cont[n.name] = (cont[n.name] || 0) + 1; });
  const repetidos = Object.entries(cont).filter(([, c]) => c > 1).map(([n, c]) => `${n} ×${c}`);
  // nós sem malha fora da pele: a raiz do esqueleto (pai de juntas) é normal; outro nó solto é "osso fora da pele"
  const naPele = new Set(sk.nodes), pais = g.parents();
  const ancestral = new Set();
  for (const j of sk.nodes) { let p = pais.get(j); while (p !== undefined) { ancestral.add(p); p = pais.get(p); } }
  const fora = [], raizes = [];
  doc.nodes.forEach((n, i) => {
    if (n.mesh !== undefined || naPele.has(i)) return;
    if (ancestral.has(i)) raizes.push(n.name); else fora.push(n.name);
  });
  // descanso dos nós × ligação da pele
  let dmax = 0, dosso = '';
  sk.names.forEach((nm, i) => { const a = sk.restWorld[i], b = sk.bindWorld[i]; let d = 0; for (let k = 0; k < 16; k++) d = Math.max(d, Math.abs(a[k] - b[k])); if (d > dmax) { dmax = d; dosso = nm; } });
  // simetria do descanso: junta esquerda × espelho (z → -z) da direita, em cm do jogo
  const simetria = [];
  for (const b of ['UpLeg', 'Leg', 'Foot', 'ToeBase', 'Toe_End', 'Shoulder', 'Arm', 'ForeArm', 'Hand']) {
    if (sk.index['Left' + b] === undefined || sk.index['Right' + b] === undefined) continue;
    const L = pos(sk.bindWorld[sk.index['Left' + b]]), R = pos(sk.bindWorld[sk.index['Right' + b]]);
    const d = [L[0] - R[0], L[1] - R[1], L[2] + R[2]];
    simetria.push({ osso: b, E: L.map((x) => x * 100), D: R.map((x) => x * 100), dif: d.map((x) => x * CM), difCm: Math.hypot(...d) * CM });
  }
  const malhas = malhasDaPele(g).map((m) => ({ nome: m.nome, n: m.n, errada: pernaErrada(m, sk) }));
  return { juntas: sk.names.length, peles: doc.skins.length, repetidos, fora, raizes, descanso: { max: dmax, osso: dosso }, simetria, malhas };
}

// ==== deformação: arestas no descanso × no quadro ===========================================================================
/** Arestas únicas de uma malha, com o comprimento no descanso e o lado (E se as duas pontas estão à esquerda, D à direita). */
export function arestasDe(m) {
  const vis = new Set(), A = [], B = [], L0 = [], S = [];
  const lado = (v) => ladoDoVertice(m, v);
  for (let t = 0; t + 2 < m.tri.length; t += 3) for (let e = 0; e < 3; e++) {
    let a = m.tri[t + e], b = m.tri[t + (e + 1) % 3];
    if (a > b) [a, b] = [b, a];
    const key = a * 4194304 + b;
    if (vis.has(key)) continue;
    vis.add(key);
    const l0 = Math.hypot(m.P[a * 3] - m.P[b * 3], m.P[a * 3 + 1] - m.P[b * 3 + 1], m.P[a * 3 + 2] - m.P[b * 3 + 2]);
    if (l0 < 1e-5) continue;
    const la = lado(a), lb = lado(b);
    A.push(a); B.push(b); L0.push(l0); S.push(la && la === lb ? (la === 'E' ? 1 : 2) : 0);
  }
  return { a: Uint32Array.from(A), b: Uint32Array.from(B), l0: Float64Array.from(L0), lado: Uint8Array.from(S) };
}

/**
 * Deformação num quadro. P: posições deformadas (Float64Array n*3, mesma ordem). Devolve
 * { E: {fora, max, min}, D: {...}, todas: {fora, max, min}, porVertice: Float32Array(n) (razão mais extrema de cada vértice) }
 */
export function deformacao(m, ar, P) {
  const Ld = LIMITES_MALHA.deformacao;
  const r = { E: { fora: 0, max: 1, min: 1 }, D: { fora: 0, max: 1, min: 1 }, todas: { fora: 0, max: 1, min: 1 } };
  const pv = new Float32Array(m.n).fill(1);
  for (let e = 0; e < ar.a.length; e++) {
    const a = ar.a[e], b = ar.b[e];
    const x = Math.hypot(P[a * 3] - P[b * 3], P[a * 3 + 1] - P[b * 3 + 1], P[a * 3 + 2] - P[b * 3 + 2]) / ar.l0[e];
    const fora = x > Ld.estica || x < Ld.encolhe;
    for (const o of [r.todas, ar.lado[e] === 1 ? r.E : ar.lado[e] === 2 ? r.D : null]) {
      if (!o) continue;
      if (fora) o.fora++;
      if (x > o.max) o.max = x;
      if (x < o.min) o.min = x;
    }
    const lx = Math.abs(Math.log(x));
    if (lx > Math.abs(Math.log(pv[a]))) pv[a] = x;
    if (lx > Math.abs(Math.log(pv[b]))) pv[b] = x;
  }
  r.porVertice = pv;
  return r;
}
export function sevDeformacao(fora) {
  const L = LIMITES_MALHA.deformacao;
  return fora > L.vermelho_arestas ? 2 : fora > L.amarelo_arestas ? 1 : 0;
}

// ==== cores (r, g, b de 0 a 1) ==============================================================================================
const mix = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
export const COR = { esquerda: [0.25, 0.55, 1.0], direita: [1.0, 0.55, 0.1], neutro: [0.42, 0.42, 0.45], alerta: [1.0, 0.05, 0.55],
  azul: [0.15, 0.35, 1.0], vermelho: [1.0, 0.15, 0.1] };
/** "pernas": azul = perna esquerda, laranja = direita, cinza = resto; magenta = peso da perna do outro lado (mais forte = mais peso). */
export function coresPernas(m, sk) {
  const c = new Float32Array(m.n * 3);
  for (let v = 0; v < m.n; v++) {
    const [wl, wr] = pesoDasPernas(m, sk, v);
    let k = COR.neutro.map((x) => x * Math.max(0, 1 - wl - wr));
    k = [k[0] + COR.esquerda[0] * wl + COR.direita[0] * wr, k[1] + COR.esquerda[1] * wl + COR.direita[1] * wr, k[2] + COR.esquerda[2] * wl + COR.direita[2] * wr];
    const s = ladoDoVertice(m, v), e = s === 'E' ? wr : s === 'D' ? wl : 0;
    if (e > 0.05) k = mix(k, COR.alerta, Math.min(1, 0.35 + e / 0.5 * 0.65));
    c.set(k, v * 3);
  }
  return c;
}
/** Mapa de calor do peso de uma junta: azul escuro (0) → verde → amarelo → vermelho (1). */
export function calor(w) {
  const p = [[0.08, 0.1, 0.3], [0.1, 0.55, 0.9], [0.2, 0.85, 0.3], [1.0, 0.9, 0.15], [1.0, 0.15, 0.1]];
  const x = Math.max(0, Math.min(1, w)) * (p.length - 1), i = Math.min(p.length - 2, Math.floor(x));
  return mix(p[i], p[i + 1], x - i);
}
export function coresOsso(m, junta) {
  const c = new Float32Array(m.n * 3);
  for (let v = 0; v < m.n; v++) {
    let w = 0;
    for (let k = 0; k < 4; k++) if (m.J[v * 4 + k] === junta) w += m.W[v * 4 + k];
    c.set(calor(w), v * 3);
  }
  return c;
}
/** Deformação: razão 0,5× = azul pleno, 1× = cinza, 2× = vermelho pleno (escala em log, fixa). */
export function corDeformacao(x) {
  const L = LIMITES_MALHA.deformacao, l = Math.log(x);
  if (l >= 0) return mix(COR.neutro, COR.vermelho, Math.min(1, l / Math.log(L.escala_max)));
  return mix(COR.neutro, COR.azul, Math.min(1, l / Math.log(L.escala_min)));
}
export function coresDeformacao(pv, saida) {
  const c = saida || new Float32Array(pv.length * 3);
  for (let v = 0; v < pv.length; v++) c.set(corDeformacao(pv[v]), v * 3);
  return c;
}
