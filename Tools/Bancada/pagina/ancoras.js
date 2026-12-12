// Bancada de Animação: ÂNCORAS (sockets) de efeito, em JavaScript puro (navegador e Node).
//
// Uma âncora é um ponto preso ao herói: num osso (nome + deslocamento), na mão, ou na arma (base, ponta ou uma fração
// da lâmina). A lâmina segue a MESMA definição do jogo (WeaponTrail.BladeAxis): o eixo mais comprido da caixa da malha
// da arma, no espaço da arma, no meio da caixa nos outros dois eixos, a ponta no lado positivo.
// As contas devolvem pontos no espaço do modelo (o do .glb, ~1 m de altura); m do jogo = modelo × ESCALA.
// Rodada 6: "alvo" (base, centro, peito ou cabeça do boneco de treino, alvo.js) e "mundo" (ponto fixo em m do jogo);
// as duas não seguem o herói. F2-E3: "heroi" (a origem do espaço da composição: o chão sob a raiz do herói, altura 0,
// com os eixos do herói; o deslocamento é em m do jogo nesses eixos).

import { mul, apply, fromRows } from './glb.js';
import { pontoDoAlvo } from './alvo.js';
import { desconhecidoNaAncora } from './composicao.js';

export const ESCALA = 1.8;
const MAO = { direita: 'Right', esquerda: 'Left' };

/** WeaponTrail.BladeAxis: { base, ponta } no espaço da arma, a partir dos vértices dela (Float64Array n*3). */
export function eixoDaLamina(P) {
  if (!P || P.length < 3) return { base: [0, 0.1, 0], ponta: [0, 1, 0], padrao: true };
  const lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
  for (let i = 0; i < P.length; i += 3) for (let k = 0; k < 3; k++) { const x = P[i + k]; if (x < lo[k]) lo[k] = x; if (x > hi[k]) hi[k] = x; }
  const s = hi.map((h, k) => h - lo[k]);
  if (s[0] * s[0] + s[1] * s[1] + s[2] * s[2] < 1e-6) return { base: [0, 0.1, 0], ponta: [0, 1, 0], padrao: true };
  const c = hi.map((h, k) => (h + lo[k]) / 2);
  const eixo = s[1] >= s[0] && s[1] >= s[2] ? 1 : s[0] >= s[2] ? 0 : 2;     // a mesma ordem de desempate do jogo
  const base = [...c], ponta = [...c];
  base[eixo] = lo[eixo]; ponta[eixo] = hi[eixo];
  return { base, ponta };
}

/**
 * As armas montadas, como o app.js põe na cena (aplicarMontagem): { direita, esquerda }, cada uma
 * { mao: 'Right'|'Left', pegada (matriz de linhas, na mão), eixo: {base, ponta} } ou nulo.
 * m: montagem.js montar(); eixos: { res://modelo -> eixo }; eixoArquivo: o eixo da espada do arquivo (nó Weapon_*).
 */
export function armasDaMontagem(indice, m, h, eixos, eixoArquivo) {
  const out = { direita: null, esquerda: null };
  if (m.direita.visivel) {
    const eixo = m.direita.modelo ? eixos[m.direita.modelo] : eixoArquivo;
    const pegada = m.direita.modelo && m.direita.pegada ? fromRows(indice.pegadas[m.direita.pegada].matriz) : h.arquivo?.local;
    if (eixo && pegada) out.direita = { mao: 'Right', pegada, eixo, modelo: m.direita.modelo || 'espada do arquivo' };
  }
  if (m.esquerdaArma) {
    const eixo = m.esquerdaArma.modelo ? eixos[m.esquerdaArma.modelo] : eixoArquivo;
    const chave = m.esquerdaArma.pegada || indice.aparencia.duas_armas?.pegada_esquerda || 'uma_mao_esquerda';
    if (eixo && indice.pegadas[chave]) out.esquerda = { mao: 'Left', pegada: fromRows(indice.pegadas[chave].matriz), eixo, modelo: m.esquerdaArma.modelo || 'espada do arquivo' };
  }
  return out;
}
/** O eixo da espada do arquivo (nó Weapon_* do herói): BladeAxis da malha dele. */
export function eixoDoArquivo(h) {
  const wn = h.g.findNodes('Weapon_')[0];
  return wn === undefined ? null : eixoDaLamina(h.g.meshData(wn).P);
}

const giroDe = (M, v) => {             // só o giro (colunas normalizadas) aplicado a v
  const out = [0, 0, 0];
  for (let c = 0; c < 3; c++) {
    const col = [M[c], M[4 + c], M[8 + c]], l = Math.hypot(...col) || 1;
    for (let r = 0; r < 3; r++) out[r] += (col[r] / l) * v[c];
  }
  return out;
};

/**
 * Onde está a âncora a numa pose. world: Skeleton.fk (mundo das juntas, espaço do modelo); armas: armasDaMontagem;
 * alvo: o da composição (para as âncoras do tipo "alvo"). Devolve { p: [x,y,z] (modelo) } ou { p: null, erro }.
 */
export function posicao(a, sk, world, armas, alvo) {
  const desl = a.deslocamento ? a.deslocamento.map((x) => x / ESCALA) : null;
  const noOsso = (nome) => {
    const i = sk.index[nome];
    if (i === undefined) return { p: null, erro: `osso ${nome} não existe no esqueleto` };
    const M = world[i], p = [M[3], M[7], M[11]];
    if (!desl) return { p };
    const d = giroDe(M, desl);
    return { p: [p[0] + d[0], p[1] + d[1], p[2] + d[2]] };
  };
  const dv = desconhecidoNaAncora(a);
  if (dv) return { p: null, erro: `${dv} (conservada, não resolvida)` };
  if (a.tipo === 'mundo') return { p: a.posicao.map((x) => x / ESCALA) };
  // F2-E3: o chão sob a raiz do herói (altura 0), com os eixos do herói; não depende de osso, não balança
  if (a.tipo === 'heroi') return { p: desl ?? [0, 0, 0] };
  if (a.tipo === 'alvo') {
    if (!alvo || alvo.tipo !== 'boneco') return { p: null, erro: 'a composição não tem alvo' };
    const p = pontoDoAlvo(alvo, a.ponto).map((x) => x / ESCALA);
    return { p: desl ? p.map((x, k) => x + desl[k]) : p };          // o alvo não gira: deslocamento nos eixos da composição
  }
  if (a.tipo === 'osso') return noOsso(a.osso);
  if (a.tipo === 'mao') return noOsso(MAO[a.mao] + 'Hand');
  if (a.tipo === 'arma') {
    const w = armas?.[a.arma];
    if (!w) return { p: null, erro: `não há arma na mão ${a.arma}` };
    const f = a.ponto === 'base' ? 0 : a.ponto === 'ponta' ? 1 : a.fracao.valor;
    const local = w.eixo.base.map((b, k) => b + (w.eixo.ponta[k] - b) * f);
    const M = mul(world[sk.index[w.mao + 'Hand']], w.pegada);
    const p = apply(M, local);
    if (!desl) return { p };
    const d = giroDe(M, desl);
    return { p: [p[0] + d[0], p[1] + d[1], p[2] + d[2]] };
  }
  return { p: null, erro: `tipo de âncora desconhecido: ${a.tipo}` };
}

/** Todas as âncoras da composição numa pose: { id -> {p, erro} }. */
export function resolver(comp, sk, world, armas) {
  const out = {};
  for (const a of comp.ancoras) out[a.id] = posicao(a, sk, world, armas, comp.alvo);
  return out;
}
