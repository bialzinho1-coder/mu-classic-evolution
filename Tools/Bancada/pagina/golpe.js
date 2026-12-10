// Bancada de Animação: MEDIDAS DO GOLPE (rodada 7), em JavaScript puro (navegador e Node; o desenho é de golpe_tela.js).
//
// Tudo é DESCRITIVO: mede o clipe como ele está. Nada aqui diz se o golpe é bom; o perfil (perfis.js) compara com
// valores que têm fonte escrita, e onde não há fonte o registro fica "sem referência".
//
// Amostragem fixa: N = round(T / PASSO) intervalos iguais em [0, T] (PASSO = 1/120 s, o mesmo do rastro), t_k = k·T/N.
// A velocidade máxima e o alcance máximo saem dessa grade e ficam até ~2% abaixo do valor real (o pico cai entre duas
// amostras); servem para comparar versões, não como valor físico exato.
// Unidades: m do jogo (modelo × 1,8), s do clipe a 1× (tempo do golpe a velocidade 1; o jogo acelera o clipe com a
// velocidade de ataque, e todas as frações ficam iguais), eixos da composição (+X frente do herói, +Y alto, +Z direita).
//
// Definições (as mesmas do LEIA.md, "Medidas do golpe"):
//   trajetória     ponta (fração 1) e base (fração 0) da lâmina de cada arma, WeaponTrail.BladeAxis (ancoras.js)
//   velocidade     |p(t_{k+1}) − p(t_{k−1})| / (t_{k+1} − t_{k−1}) (diferença central; nas pontas, de um lado só)
//   comprimento    Σ |p(t_{k+1}) − p(t_k)| da ponta
//   alcance        maior x da ponta (para a frente do herói, a partir dos pés), e o instante
//   execução       (ANIMATION_BIBLE.md §4) por arma, o trecho contínuo com velocidade da ponta ≥ alfa × pico do clipe
//                  que CONTÉM o acerto; se nenhum contém, o que termina mais perto antes dele. Duas armas: a do golpe é a
//                  UNIÃO (do primeiro início ao último fim); cada arma guarda a sua
//   fases          antecipação [0, início da execução); execução [início, fim]; recuperação (fim, T]. O acerto é um
//                  INSTANTE da regra (ImpactFraction), não o fim de uma fase
//   pose segurada  dentro da recuperação, o maior trecho em que TODAS as pontas andam abaixo de beta (m/s, ABSOLUTO,
//                  do perfil: sem perfil não se mede), com duração ≥ segurar_min_s
//   sincronia      ms (a 1×) do acerto até: o pico de velocidade, o alcance máximo, a menor distância ao alvo; e a
//                  distância lâmina (parte que corta, 0,35 à ponta) → corpo do alvo no acerto (rajada.js, alvo.js)
//   continuidade   maior diferença de rotação LOCAL (graus) por junta principal entre o último quadro do golpe e o
//                  primeiro do Idle da mesma postura; nos laços (Idle, Walk, Run), último × primeiro do próprio clipe
//   picos          velocidade angular de ombro, cotovelo, punho, quadril e joelho (ângulo da rotação local entre
//                  quadros vizinhos ÷ Δt, graus/s) e a maior mudança dela de um intervalo para o seguinte

import { poseEm, PASSO } from './rastro.js';
import { lamina, CORTE, maisPertoNoTempo } from './rajada.js';
import { corpo, maisPerto } from './alvo.js';
import { ESCALA } from './ancoras.js';

export const FPS = 30;
export const LADOS = ['direita', 'esquerda'];
/** Parâmetros das contas (o perfil pode trocar; cada um diz de onde vem em perfis/*.json). */
export const PARAMETROS_PADRAO = {
  alfa_corte: 0.25,        // fração do pico da ponta que marca a execução (ANIMATION_BIBLE.md §4: proposta 0,25)
  beta_segurar_ms: null,   // m/s abaixo dos quais a ponta "segura": SÓ do perfil (não há valor universal)
  segurar_min_s: 2 / FPS,  // o trecho segurado conta com 2 quadros ou mais (ANIMATION_BIBLE.md §4)
};
/** Juntas dos picos: [nome na tela, osso sem o lado]. */
export const JUNTAS_PICO = [['ombro', 'Arm'], ['cotovelo', 'ForeArm'], ['punho', 'Hand'], ['quadril', 'UpLeg'], ['joelho', 'Leg']];
/** Juntas principais da continuidade (sem os dedos e as pontas). */
export const JUNTAS_POSE = ['Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head',
  ...['Left', 'Right'].flatMap((s) => ['Shoulder', 'Arm', 'ForeArm', 'Hand', 'UpLeg', 'Leg', 'Foot'].map((b) => s + b))];

export const ehGolpe = (clipe) => /^(Attack|Skill)/.test(clipe || '');
export const ehLaco = (clipe) => /^(Idle|Walk|Run)/.test(clipe || '');

/** Os instantes fixos do clipe: N + 1 amostras de 0 a T. */
export function instantesFixos(T) {
  const N = Math.max(2, Math.round(T / PASSO));
  return Array.from({ length: N + 1 }, (_, k) => (k * T) / N);
}
/** Velocidade (m/s) de uma curva de pontos amostrada em t: diferença central, de um lado só nas pontas. */
export function velocidade(P, t) {
  const n = P.length;
  return P.map((_, k) => {
    const a = Math.max(0, k - 1), b = Math.min(n - 1, k + 1);
    return Math.hypot(P[b][0] - P[a][0], P[b][1] - P[a][1], P[b][2] - P[a][2]) / (t[b] - t[a]);
  });
}
const maxIdx = (v) => v.reduce((bi, x, i) => (x > v[bi] ? i : bi), 0);

/** Trajetória de cada arma montada: { t, armas: { lado: { ponta: [[x,y,z]], base, vel, comprimento, velMax, alcance } } }. */
export function trajetoria(ctx) {
  const t = instantesFixos(ctx.duracao), armas = {};
  for (const lado of LADOS) {
    if (!ctx.armas?.[lado]) continue;
    const L = t.map((s) => lamina(ctx, lado, s, 0));
    if (L.some((x) => !x)) continue;
    const ponta = L.map((x) => x.ponta), base = L.map((x) => x.base), vel = velocidade(ponta, t);
    let comprimento = 0;
    for (let k = 1; k < ponta.length; k++) comprimento += Math.hypot(ponta[k][0] - ponta[k - 1][0], ponta[k][1] - ponta[k - 1][1], ponta[k][2] - ponta[k - 1][2]);
    const iv = maxIdx(vel), ia = maxIdx(ponta.map((p) => p[0]));
    armas[lado] = { ponta, base, vel, comprimento, velMax: { v: vel[iv], s: t[iv], k: iv }, alcance: { x: ponta[ia][0], s: t[ia], k: ia } };
  }
  return { t, armas };
}

/** Trechos contínuos [i0, i1] (índices) em que cond(k) vale. */
function trechos(n, cond) {
  const out = [];
  let i0 = null;
  for (let k = 0; k < n; k++) {
    if (cond(k)) { if (i0 === null) i0 = k; }
    else if (i0 !== null) { out.push([i0, k - 1]); i0 = null; }
  }
  if (i0 !== null) out.push([i0, n - 1]);
  return out;
}

/**
 * As fases (s do clipe a 1×). Com execução: { ok: true, inicio, fim, acerto, antecipacao, execucao, recuperacao,
 * segurada: {inicio, fim, duracao} | null, motivoSegurada, porArma: { lado: { pico, limiar, inicio, fim, como | motivo } } }.
 * Sem: { ok: false, motivo, porArma? } (sem arma, sem acerto, ou nenhuma arma com execução). tr: trajetoria(); acerto: s.
 */
export function fases(tr, T, acerto, par = PARAMETROS_PADRAO) {
  const lados = Object.keys(tr.armas);
  if (!lados.length) return { ok: false, motivo: 'sem arma montada: sem ponta de lâmina, sem fases' };
  if (acerto === null || acerto === undefined) return { ok: false, motivo: 'sem acerto da regra (não é golpe): sem fases' };
  const t = tr.t, n = t.length, porArma = {};
  for (const lado of lados) {
    const a = tr.armas[lado], pico = a.velMax.v, lim = par.alfa_corte * pico;
    if (!(pico > 1e-9)) { porArma[lado] = { pico, limiar: lim, inicio: null, fim: null, motivo: 'a ponta não se move: nenhum trecho acima do limiar' }; continue; }
    const tre = trechos(n, (k) => a.vel[k] >= lim).map(([i0, i1]) => ({ inicio: t[i0], fim: t[i1] }));
    let ex = tre.find((x) => x.inicio <= acerto + 1e-9 && x.fim >= acerto - 1e-9), como = 'contém o acerto';
    if (!ex) { const antes = tre.filter((x) => x.fim < acerto); ex = antes.length ? antes[antes.length - 1] : null; como = 'termina antes do acerto'; }
    porArma[lado] = ex ? { pico, limiar: lim, inicio: ex.inicio, fim: ex.fim, como }
      : { pico, limiar: lim, inicio: null, fim: null, motivo: 'nenhum trecho ≥ alfa × pico contém o acerto nem termina antes dele (a lâmina só corta depois do acerto)' };
  }
  const com = lados.filter((l) => porArma[l].inicio !== null);
  if (!com.length) return { ok: false, motivo: 'nenhuma arma tem execução: ' + lados.map((l) => `${l}, ${porArma[l].motivo}`).join('; '), porArma, acerto };
  const inicio = Math.min(...com.map((l) => porArma[l].inicio)), fim = Math.max(...com.map((l) => porArma[l].fim));
  let seg = null, motivoSegurada = null;
  if (typeof par.beta_segurar_ms === 'number' && Number.isFinite(par.beta_segurar_ms)) {
    const lento = (k) => t[k] > fim + 1e-9 && lados.every((l) => tr.armas[l].vel[k] < par.beta_segurar_ms);
    seg = trechos(n, lento).map(([i0, i1]) => ({ inicio: t[i0], fim: t[i1], duracao: t[i1] - t[i0] }))
      .filter((x) => x.duracao >= par.segurar_min_s - 1e-9).sort((x, y) => y.duracao - x.duracao)[0] || null;
    if (!seg) motivoSegurada = `nenhum trecho da recuperação com as pontas abaixo de ${par.beta_segurar_ms} m/s por ${Math.round(par.segurar_min_s * 1000)} ms`;
  } else motivoSegurada = 'sem beta (m/s) no perfil: a pose segurada não é medida';
  return { ok: true, inicio, fim, acerto, antecipacao: inicio, execucao: fim - inicio, recuperacao: T - fim, segurada: seg, motivoSegurada, porArma };
}

/**
 * Sincronia com o acerto (s relativos ao acerto, + = depois) por arma: { pico, alcance, perto: {s, d}|null, noAcerto: d|null }.
 * alvo: o da composição (boneco) ou null. A distância é da parte que corta (CORTE à ponta) ao corpo do alvo.
 */
export function sincronia(ctx, tr, acerto, alvo) {
  const out = {}, k = alvo ? corpo(alvo) : null;
  for (const [lado, a] of Object.entries(tr.armas)) {
    const o = { pico: a.velMax.s - acerto, alcance: a.alcance.s - acerto, perto: null, noAcerto: null };
    if (k) {
      const m = maisPertoNoTempo(ctx, k, lado, 0, ctx.duracao);
      if (m) o.perto = { s: m.s - acerto, d: m.d, em: m.s };
      const L = lamina(ctx, lado, acerto, CORTE);
      if (L) o.noAcerto = maisPerto(L.base, L.ponta, k).d;
    }
    out[lado] = o;
  }
  return out;
}

// ---- rotações locais ----------------------------------------------------------------------------------------------------
/** Só o giro (3×3, colunas normalizadas) de uma matriz de linhas 4×4. */
export function giro(M) {
  const R = new Float64Array(9);
  for (let c = 0; c < 3; c++) {
    const l = Math.hypot(M[c], M[4 + c], M[8 + c]) || 1;
    for (let r = 0; r < 3; r++) R[r * 3 + c] = M[r * 4 + c] / l;
  }
  return R;
}
/** Ângulo (graus) entre duas rotações 3×3: acos((tr(Aᵀ·B) − 1) / 2). */
export function anguloEntre(A, B) {
  let tr = 0;
  for (let i = 0; i < 3; i++) for (let r = 0; r < 3; r++) tr += A[r * 3 + i] * B[r * 3 + i];
  return (Math.acos(Math.max(-1, Math.min(1, (tr - 1) / 2))) * 180) / Math.PI;
}

/**
 * Diferença de pose entre (clipeA, sA) e (clipeB, sB) do mesmo esqueleto: { juntas: { nome: graus }, maior: {junta, graus},
 * quadril: m (distância da junta Hips no mundo do modelo, em m do jogo) }.
 */
export function diferencaDePose(sk, clipA, sA, clipB, sB, juntas = JUNTAS_POSE) {
  const La = sk.sample(clipA, sA), Lb = sk.sample(clipB, sB), out = {};
  let maior = null;
  for (const nome of juntas) {
    const i = sk.index[nome];
    if (i === undefined) continue;
    const g = anguloEntre(giro(La[i]), giro(Lb[i]));
    out[nome] = g;
    if (!maior || g > maior.graus) maior = { junta: nome, graus: g };
  }
  const h = sk.index.Hips, wa = sk.fk(La)[h], wb = sk.fk(Lb)[h];
  return { juntas: out, maior, quadril: Math.hypot(wa[3] - wb[3], wa[7] - wb[7], wa[11] - wb[11]) * ESCALA };
}

/** Quadros do clipe (30 por s, o último em T): [s]. */
export function quadros(T) {
  const out = [];
  for (let k = 0; k / FPS < T - 1e-6; k++) out.push(k / FPS);
  out.push(T);                                    // o último instante do clipe, também quando T não é múltiplo de 1/30 s
  return out;
}

/**
 * Picos de velocidade angular por junta e lado: [{ junta, osso, lado, max: {v (graus/s), k (intervalo k→k+1)},
 * mudanca: {v (graus/s), k (quadro do meio)} }]. A velocidade é da rotação LOCAL (em relação ao osso pai).
 */
export function picosAngulares(sk, clip, T, juntas = JUNTAS_PICO) {
  const ts = quadros(T), L = ts.map((s) => sk.sample(clip, s)), out = [];
  for (const [junta, osso] of juntas) for (const [lado, s] of [['esquerda', 'Left'], ['direita', 'Right']]) {
    const i = sk.index[s + osso];
    if (i === undefined) continue;
    const R = L.map((l) => giro(l[i])), w = [];
    for (let k = 0; k + 1 < ts.length; k++) { const dt = ts[k + 1] - ts[k]; w.push(dt > 1e-9 ? anguloEntre(R[k], R[k + 1]) / dt : 0); }
    const km = maxIdx(w);
    let mud = { v: 0, k: null };
    for (let k = 0; k + 1 < w.length; k++) { const d = Math.abs(w[k + 1] - w[k]); if (d > mud.v) mud = { v: d, k: k + 1 }; }
    out.push({ junta, osso: s + osso, lado, max: { v: w[km] ?? 0, k: km }, mudanca: mud, curva: w });
  }
  return out;
}

/**
 * Tudo do golpe de uma vez. ctx: rastro.js contexto (sk, clip, duracao, armas). op: { acerto (fração do clipe ou null),
 * alvo (o da composição ou null), parametros, idle: { clip, nome } | null (o Idle da mesma postura), clipe (nome) }.
 */
export function medirGolpe(ctx0, op = {}) {
  // cache de poses próprio: o de rastro.js arredonda o instante ao µs, e um instante vizinho já visitado pela página
  // (rajadas, rastro) daria uma pose de ~1e-8 s ao lado; assim a medida não depende do que a tela fez antes
  const ctx = { ...ctx0, cache: new Map() };
  const T = ctx.duracao, par = { ...PARAMETROS_PADRAO, ...(op.parametros || {}) };
  const tr = trajetoria(ctx);
  const acerto = op.acerto === null || op.acerto === undefined ? null : op.acerto * T;
  const out = { duracao: T, passo: tr.t[1] - tr.t[0], amostras: tr.t.length, parametros: par, acerto, trajetoria: tr };
  out.fases = fases(tr, T, acerto, par);
  out.sincronia = acerto === null ? null : sincronia(ctx, tr, acerto, op.alvo || null);
  if (out.sincronia && out.fases.ok) {
    for (const [lado, a] of Object.entries(out.fases.porArma)) if (a.inicio !== null && out.sincronia[lado]) {
      out.sincronia[lado].desdeInicio = acerto - a.inicio; out.sincronia[lado].ateFim = a.fim - acerto;
    }
    out.sincronia.golpe = { desdeInicio: acerto - out.fases.inicio, ateFim: out.fases.fim - acerto };
  }
  out.picos = picosAngulares(ctx.sk, ctx.clip, T);
  if (ehLaco(op.clipe)) out.continuidade = { tipo: 'laco', com: op.clipe, ...diferencaDePose(ctx.sk, ctx.clip, T, ctx.clip, 0) };
  else if (op.idle) out.continuidade = { tipo: 'idle', com: op.idle.nome, ...diferencaDePose(ctx.sk, ctx.clip, T, op.idle.clip, 0) };
  else out.continuidade = null;
  return out;
}

/** A posição (m do jogo) no instante s de uma curva amostrada em t (interpolação linear; o cursor da tela). */
export function naCurva(t, P, s) {
  if (s <= t[0]) return P[0];
  const n = t.length;
  if (s >= t[n - 1]) return P[n - 1];
  const k = Math.min(n - 2, Math.floor((s / t[n - 1]) * (n - 1)));
  const f = (s - t[k]) / (t[k + 1] - t[k]);
  return Array.isArray(P[k]) ? P[k].map((x, i) => x + (P[k + 1][i] - x) * f) : P[k] + (P[k + 1] - P[k]) * f;
}
export { ESCALA, poseEm };
