// Bancada de Animação: as contas de corpo, quadro a quadro, em JavaScript puro (navegador e Node).
//
// Cada medida é a tradução da conta de um script de medição da equipe (Tools/Blender/heroi/), com o nome e a linha de
// origem anotados ao lado. Tudo em medidas do JOGO: o modelo tem 1 m e o jogo o escala para 1,8 m (CM = 1,8 × 100).
// A conferência destas contas contra os scripts está em Tools/Bancada/VALIDACAO.md (testes/validar.mjs).

import { Glb, Skeleton, skinVerts, mul, inv, fromRows, pos, apply, applyR, applyRT } from './glb.js';
import { LIMITES_MALHA } from './esqueleto.js';

export const FPS = 30;                   // medir.py FPS: os quadros que a bancada mede e mostra
export const CM = 1.8 * 100;             // medir.py SCALE: o jogo escala o modelo de 1 m para 1,8 m (Game.cs: hero.Scale = 1,8)

// ==== LIMITES: o único lugar com os números dos avisos ====================================================================
// amarelo = olhar com atenção; vermelho = aviso mais forte. Só alguns vermelhos vêm de defeito que o Diretor já reprovou
// (palma fora do cabo e ponta da arma no chão: relato de 2026-12-08); os demais são LIMITES PROVISÓRIOS à espera do
// Diretor: punho > 40°, joelho para a frente < -1 cm, lâmina ao corpo < 2 cm, pé afunda < -2,5 cm, pés flutuam > 5 cm,
// todos os de esqueleto, pesos e deformação (esqueleto.js) e todos os de marcha. "provisorio: true" = número proposto pela
// bancada, sem regra escrita na equipe; ajuste aqui quando o Diretor ou o crítico fixarem outro.
export const LIMITES = {
  // esqueleto, pesos e deformação da malha (rodada 4): TODOS PROVISÓRIOS; os números moram em esqueleto.js
  malha: LIMITES_MALHA,
  punho: {
    amarelo: 24, vermelho: 40, folga: 0.1, unidade: '°',
    motivo: '24° é o limite com que o gerador faz os clipes (rig.py WRIST_LIMIT) e o que o crítico conferiu em 2026-12-07 ("punho até 24 graus"); a folga de 0,1° é só para o arredondamento (o gerador para em 24,00). O vermelho (40°) é provisório.',
    provisorio_vermelho: true,
  },
  cotovelo: {
    vermelho_abaixo: 0, amarelo_abaixo: 5, amarelo_acima: 150, lado_amarelo: 12, unidade: '°',
    motivo: 'Faixa de bracos.py LIMITS["*"]: flexão 5° a 150°, dobra de lado até ±12°. Abaixo de 0° o cotovelo dobrou ao contrário (vermelho).',
  },
  joelho: {
    amarelo_abaixo: 0, vermelho_abaixo: -1, unidade: 'cm',
    motivo: 'Joelho tem de dobrar para a frente (skill personagem-3d). 0 cm = joelho na linha quadril–tornozelo; negativo = para trás. Margem de -1 cm para o vermelho é provisória.',
    provisorio: true,
  },
  palma: {
    amarelo_mais: 3, vermelho_mais: 6, margem_cabo: 0.02, unidade: 'cm',
    motivo: 'Relato 2026-12-08 (medidas.txt): mão "solta" = mais de 6 cm mais longe do eixo da arma que a mão direita, que é a pegada feita. O amarelo (+3 cm) é provisório. "Fora do cabo" = a palma passa do trecho do cabo com a folga de 0,02 do quadro da arma (medir_armas.py palma_no_cabo).',
  },
  ponta_chao: {
    vermelho_abaixo: 0, amarelo_abaixo: 2, unidade: 'cm',
    motivo: 'Relato 2026-12-08 (medidas.txt) marca "ponta no chão" quando a ponta da lâmina fica abaixo de 0. O amarelo (2 cm) é provisório.',
    provisorio_amarelo: true,
  },
  pe: {
    afunda_amarelo: -1, afunda_vermelho: -2.5, flutua_amarelo: 1.5, flutua_vermelho: 5, unidade: 'cm',
    motivo: 'Sola = ponto mais baixo da malha do pé (medir.py). 1,5 cm é a folga com que medir.py conta o pé como apoiado (stance_stats). Os outros números são provisórios. Flutuar não conta na corrida (tem quadros no ar) nem na morte.',
    provisorio: true,
  },
  quadril_parado: {
    estatua_abaixo: 3, exagero_acima: 12, unidade: 'cm',
    motivo: 'Só nos clipes parados. O crítico reprovou o "parado estátua" e aprovou a troca de peso de 6,4 cm (2026-12-07, medir2.py quadril_lado). Abaixo de 3 cm ou acima de 12 cm: provisório.',
    provisorio: true,
  },
  lamina_corpo: {
    amarelo_abaixo: 5, vermelho_abaixo: 2, unidade: 'cm',
    motivo: 'Menor distância do eixo da lâmina ao corpo sem mãos e antebraços (medir_armas.py blade_gap). Os números são provisórios: nos clipes aprovados ela fica acima de 11 cm.',
    provisorio: true,
  },
  // ---- marcha (só nos clipes Walk* e Run*, por perna) -------------------------------------------------------------------
  // TODOS os números de marcha são PROVISÓRIOS: a equipe ainda não tem regra escrita de marcha. "gente" é a referência
  // geral de marcha humana, não regra do projeto; só tem FONTE onde "fonte" está escrito (P9, P10 da lista de fontes de
  // Documentation/Producao/LEIA.md: ~60% de apoio, ~15° de joelho logo depois do contato, ~60° no balanço, andar). O
  // resto (saída do chão, tranco, contato, simetria, toda a corrida) é proposta da bancada, sem fonte: a página mostra
  // "proposta da bancada (sem fonte)". A dobra do joelho é 0° com a perna reta (180° menos o ângulo de medir.py joelho_). Entrada sem amarelo nem
  // vermelho = só mostra o valor (sem critério para avisar).
  marcha: {
    provisorio: true,
    amostras: 200,             // amostras por ciclo, entre as chaves (como marcha2.mjs do coordenador)
    apoio_tornozelo: 1.5,      // pé no chão: tornozelo até 1,5 cm acima do mais baixo dele no clipe...
    apoio_ponta: 1.5,          // ...ou a junta dos dedos até 1,5 cm acima da mais baixa (medir.py stance_stats: a folga de 1,5 cm)
    plano: 0.5,                // pé plano (onde a ponta deve andar à velocidade do chão): dedos até 0,5 cm do mais baixo (medir.py flat)
    alcance: 0.995,            // quadril→tornozelo ÷ (coxa + canela): 1 = perna toda esticada; o gerador para em 0,9985 (rig.py max_ext)
    motivo: 'Diretor, 2026-12-09: o herói "manca" andando, e a bancada dava 0 avisos no Walk. Os números vêm da marcha humana em geral; nenhum é regra aprovada.',
    Walk: {
      apoio_max: { amarelo_acima: 25, vermelho_acima: 35, gente: '15–20°', fonte: 'P9, P10', motivo: 'Gente dobra o joelho uns 15° logo depois do contato (absorve o peso) e estica de novo (fonte: P9, Kim et al. 2020, joelho ~15° na resposta à carga; P10, Neumann 2010, 10–15° a ~15% do ciclo); 23–37° no apoio é andar agachado. Os limites 25 e 35 são da bancada.' },
      apoio_min: { gente: '≈ 5°', motivo: 'No meio do apoio a perna fica quase reta. Só o valor.' },
      contato: { amarelo_acima: 15, gente: '0–10°', motivo: 'O calcanhar chega ao chão com a perna quase reta.' },
      saida: { amarelo_abaixo: 25, vermelho_abaixo: 15, gente: '35–45°', motivo: 'O pé sai do chão com o joelho já dobrando; perna reta na saída (6,3° = alcance no limite do gerador) é o "andar de pau".' },
      balanco: { amarelo_abaixo: 50, amarelo_acima: 75, gente: '60–65°', fonte: 'P10', motivo: 'Pico da dobra com o pé no ar, para o pé passar sem raspar (fonte: P10, Neumann 2010, ~60° no balanço). Os limites 50 e 75 são da bancada.' },
      alcance: { gente: '≈ ¼ do ciclo', motivo: 'Gente também passa perto de reto no contato e no meio do apoio; o defeito aparece na saída do chão e no tranco. Só o valor.' },
      tranco: { amarelo_acima: 500, vermelho_acima: 650, gente: '300–450 °/s', motivo: 'Velocidade máxima do joelho entre duas amostras. Gente andando depressa chega a uns 450 °/s; 700 °/s é um estalo.' },
      deslize: { amarelo_acima: 5, vermelho_acima: 15, gente: '0% (pé parado no chão)', motivo: 'Com o pé plano no chão a ponta tem de andar para trás à velocidade do chão do clipe; diferença em % dessa velocidade (5% do andar = 11 cm/s de patinação).' },
      apoio_pct: { gente: '≈ 60%', fonte: 'P9', motivo: 'Fração do ciclo com o pé no chão (fonte: P9, Kim et al. 2020, ~60% de apoio no andar). Só o valor.' },
      simetria_joelho: { amarelo_acima: 3, vermelho_acima: 6, gente: 'poucos graus', motivo: 'A direita deve repetir a esquerda meio ciclo depois; diferença grande se vê como mancar.' },
      simetria_tornozelo: { amarelo_acima: 1, vermelho_acima: 2.5, gente: '< 1 cm', motivo: 'Altura do tornozelo esquerdo × direito meio ciclo depois.' },
      impar: { amarelo: true, motivo: 'Com número ímpar de quadros no ciclo, meio ciclo cai entre dois quadros: a perna direita não pode ser a esquerda atrasada.' },
    },
    Run: {
      apoio_max: { amarelo_acima: 55, vermelho_acima: 65, gente: '40–45°', motivo: 'Correndo, o joelho absorve mais (40–45° no meio do apoio). Proposto pela bancada.' },
      apoio_min: { gente: '15–20°', motivo: 'Só o valor.' },
      contato: { gente: '15–25°', motivo: 'Correndo o pé chega com o joelho já um pouco dobrado. Só o valor.' },
      saida: { amarelo_abaixo: 10, gente: '15–25°', motivo: 'O pé sai quase esticado, mas não travado no limite. Proposto pela bancada.' },
      balanco: { gente: '90–110°', motivo: 'Depende muito da velocidade. Só o valor.' },
      alcance: { gente: 'pouco', motivo: 'Só o valor.' },
      tranco: { amarelo_acima: 1100, vermelho_acima: 1500, gente: '800–1000 °/s', motivo: 'Correndo o joelho é bem mais rápido. Proposto pela bancada.' },
      deslize: { amarelo_acima: 5, vermelho_acima: 15, gente: '0% (pé parado no chão)', motivo: 'Como no andar.' },
      apoio_pct: { gente: '≈ 35–40%', motivo: 'Só o valor.' },
      simetria_joelho: { amarelo_acima: 3, vermelho_acima: 6, gente: 'poucos graus', motivo: 'Como no andar.' },
      simetria_tornozelo: { amarelo_acima: 1, vermelho_acima: 2.5, gente: '< 1 cm', motivo: 'Como no andar.' },
      impar: { amarelo: true, motivo: 'Como no andar.' },
    },
  },
};

// ==== vetores ===========================================================================================================
const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
const scl = (a, s) => [a[0] * s, a[1] * s, a[2] * s];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const norm = (a) => Math.hypot(a[0], a[1], a[2]);
const unit = (a) => { const n = norm(a); return n > 1e-12 ? scl(a, 1 / n) : a; };
const deg = (r) => (r * 180) / Math.PI;
const clamp = (x, lo, hi) => Math.min(hi, Math.max(lo, x));
const angle = (a, b) => deg(Math.acos(clamp(dot(unit(a), unit(b)), -1, 1)));   // medir.py angle
const UP = [0, 1, 0], FWD = [1, 0, 0], X = [1, 0, 0];

/** numpy.percentile (interpolação linear) */
function percentile(arr, q) {
  const a = Float64Array.from(arr).sort();
  if (!a.length) return NaN;
  const p = (a.length - 1) * q / 100, lo = Math.floor(p), hi = Math.min(lo + 1, a.length - 1);
  return a[lo] + (a[hi] - a[lo]) * (p - lo);
}
const median = (a) => percentile(a, 50);

/** Só o giro de uma matriz (bracos.py rot_only, pela decomposição polar: o mesmo u·vᵀ da SVD). */
function rotOnly(m) {
  let R = [m[0], m[1], m[2], m[4], m[5], m[6], m[8], m[9], m[10]];
  for (let it = 0; it < 40; it++) {
    const [a, b, c, d, e, f, g, h, i] = R;
    const det = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
    // inversa transposta = cofatores / det
    const IT = [(e * i - f * h) / det, -(d * i - f * g) / det, (d * h - e * g) / det,
      -(b * i - c * h) / det, (a * i - c * g) / det, -(a * h - b * g) / det,
      (b * f - c * e) / det, -(a * f - c * d) / det, (a * e - b * d) / det];
    const N = R.map((x, k) => 0.5 * (x + IT[k]));
    const diff = N.reduce((s, x, k) => s + Math.abs(x - R[k]), 0);
    R = N;
    if (diff < 1e-13) break;
  }
  return R;   // 3x3 em linhas
}
const m3v = (R, v) => [R[0] * v[0] + R[1] * v[1] + R[2] * v[2], R[3] * v[0] + R[4] * v[1] + R[5] * v[2], R[6] * v[0] + R[7] * v[1] + R[8] * v[2]];
const m3tv = (R, v) => [R[0] * v[0] + R[3] * v[1] + R[6] * v[2], R[1] * v[0] + R[4] * v[1] + R[7] * v[2], R[2] * v[0] + R[5] * v[1] + R[8] * v[2]];
const m3mul = (A, B) => { const o = new Array(9); for (let r = 0; r < 3; r++) for (let c = 0; c < 3; c++) o[r * 3 + c] = A[r * 3] * B[c] + A[r * 3 + 1] * B[3 + c] + A[r * 3 + 2] * B[6 + c]; return o; };
const m3T = (A) => [A[0], A[3], A[6], A[1], A[4], A[7], A[2], A[5], A[8]];

// ==== arma pronta ========================================================================================================
/**
 * Forma da arma (medir_armas.py class Weapon): vértices no quadro das armas prontas (Y = comprimento, pomo em -Y, meio
 * da mão em y = -0,40). Perfil de 1 em 1 cm do quadro: raio (90% dos vértices) em volta do eixo do cabo; o cabo é o
 * trecho contínuo em volta de y = -0,40 com raio até 1,25× o raio ali; o raio do cabo é a mediana.
 * P: Float64Array(n*3). Nulo se a arma não tem vértices perto de y = -0,40 (cajado, arco...).
 */
export function formaDaArma(P) {
  const n = P.length / 3;
  let tip = -Infinity, pommel = Infinity;
  for (let v = 0; v < n; v++) { const y = P[v * 3 + 1]; if (y > tip) tip = y; if (y < pommel) pommel = y; }
  let sx = 0, sz = 0, c = 0;
  for (let v = 0; v < n; v++) if (Math.abs(P[v * 3 + 1] + 0.40) < 0.06) { sx += P[v * 3]; sz += P[v * 3 + 2]; c++; }
  if (!c) return null;
  const axis = [sx / c, sz / c];
  const stop = tip + 0.01, cnt = Math.ceil((stop - pommel) / 0.01);
  const edges = Array.from({ length: cnt }, (_, i) => pommel + i * 0.01);   // numpy.arange
  const mids = edges.slice(0, -1).map((e, i) => 0.5 * (e + edges[i + 1]));
  const bins = mids.map(() => []);
  for (let v = 0; v < n; v++) {
    const y = P[v * 3 + 1];
    const k = Math.floor((y - pommel) / 0.01);
    for (const kk of [k - 1, k, k + 1]) {      // conferência exata dos limites (y >= a) & (y < b)
      if (kk >= 0 && kk < mids.length && y >= edges[kk] && y < edges[kk + 1]) { bins[kk].push(Math.hypot(P[v * 3] - axis[0], P[v * 3 + 2] - axis[1])); break; }
    }
  }
  const rad = bins.map((b) => (b.length ? percentile(b, 90) : 0));
  let k0 = 0;
  mids.forEach((m, i) => { if (Math.abs(m + 0.40) < Math.abs(mids[k0] + 0.40)) k0 = i; });
  const ref = median(rad.slice(Math.max(0, k0 - 3), k0 + 4));
  let i = k0; while (i > 0 && rad[i - 1] > 0 && rad[i - 1] <= 1.25 * ref) i--;
  let j = k0; while (j < mids.length - 1 && rad[j + 1] > 0 && rad[j + 1] <= 1.25 * ref) j++;
  const grip = [edges[i], edges[j + 1]];
  const gripRadius = median(rad.slice(i, j + 1));
  let guard = tip;
  if (j + 1 < mids.length) {
    const tail = rad.slice(j + 1, j + 40);
    let a = 0; tail.forEach((r, q) => { if (r > tail[a]) a = q; });
    guard = mids[j + 1 + a];
  }
  return { tip, pommel, axis, grip, gripRadius, guard };
}

/** Vértices de todas as malhas de um .glb de arma, no quadro dela (medir_armas.py Weapon: P @ node_world). */
export function verticesDaArma(glb) {
  const parts = [];
  glb.doc.nodes.forEach((nd, i) => {
    if (nd.mesh === undefined) return;
    const { P } = glb.meshData(i);
    const M = glb.nodeWorld(i), out = new Float64Array(P.length);
    for (let v = 0; v < P.length / 3; v++) { const q = apply(M, [P[v * 3], P[v * 3 + 1], P[v * 3 + 2]]); out.set(q, v * 3); }
    parts.push(out);
  });
  const all = new Float64Array(parts.reduce((s, a) => s + a.length, 0));
  let k = 0; for (const a of parts) { all.set(a, k); k += a.length; }
  return all;
}

// ==== o herói ============================================================================================================
/**
 * Prepara o herói para as contas (medir.py Hero.__init__ + bracos.py Arms + rig.py Rig): o corpo-base (malhas "Body_",
 * senão "Set0_", senão todas), as máscaras de pé, mão e tronco pela junta de maior peso de cada vértice, o descanso.
 */
export function prepararHeroi(buffer) {
  const g = new Glb(buffer);
  const sk = new Skeleton(g);
  const nodes = g.doc.nodes.map((nd, i) => [nd, i]).filter(([nd]) => nd.mesh !== undefined && nd.skin !== undefined);
  let body = nodes.filter(([nd]) => nd.name.startsWith('Body_'));
  if (!body.length) body = nodes.filter(([nd]) => nd.name.startsWith('Set0_'));
  if (!body.length) body = nodes;
  const parts = body.map(([, i]) => g.meshData(i));
  const n = parts.reduce((s, p) => s + p.n, 0);
  const P = new Float64Array(n * 3), J = new Int32Array(n * 4), W = new Float64Array(n * 4);
  let o = 0;
  for (const p of parts) { P.set(p.P, o * 3); J.set(p.J, o * 4); W.set(p.W, o * 4); o += p.n; }
  const dom = new Array(n);
  for (let v = 0; v < n; v++) {
    let best = 0; for (let k = 1; k < 4; k++) if (W[v * 4 + k] > W[v * 4 + best]) best = k;   // numpy argmax: o primeiro maior
    dom[v] = sk.names[J[v * 4 + best]];
  }
  const pick = (f) => { const a = []; for (let v = 0; v < n; v++) if (f(dom[v])) a.push(v); return a; };
  const masks = {
    peLeft: pick((nm) => ['LeftFoot', 'LeftToeBase', 'LeftToe_End'].includes(nm)),        // medir.py foot_mask
    peRight: pick((nm) => ['RightFoot', 'RightToeBase', 'RightToe_End'].includes(nm)),
    maoLeft: pick((nm) => nm.startsWith('LeftHand')),                                    // medir.py hand_mask / medir_armas palm_mask
    maoRight: pick((nm) => nm.startsWith('RightHand')),
    tronco: pick((nm) => !(nm.includes('Hand') || nm.includes('ForeArm'))).filter((_, k) => k % 3 === 0),   // medir_armas blade_gap [::3]
  };
  // um só cálculo de pele por quadro, para a união dos vértices usados
  const union = [...new Set([...masks.peLeft, ...masks.peRight, ...masks.maoLeft, ...masks.maoRight, ...masks.tronco])].sort((a, b) => a - b);
  const where = new Map(union.map((v, k) => [v, k]));
  const local = Object.fromEntries(Object.entries(masks).map(([k, a]) => [k, a.map((v) => where.get(v))]));
  const rest = sk.bindWorld;
  // bracos.py: R0 = rot_only(bind_world); rig.py: a0 = unit(cotovelo - ombro) no descanso; eixo natural do cotovelo
  const R0 = rest.map(rotOnly);
  const braco = {};
  for (const s of ['Left', 'Right']) {
    const sh = pos(rest[sk.index[s + 'Arm']]), el = pos(rest[sk.index[s + 'ForeArm']]);
    const a0 = unit(sub(el, sh)), h0 = unit(cross(a0, X)), fwd0 = cross(h0, a0);
    braco[s] = { a0, h0, fwd0 };
  }
  // pegada do nó Weapon_* do arquivo (a espada de quando o item não tem linha na tabela) e a forma dela
  const wn = g.findNodes('Weapon_')[0];
  let arquivo = null;
  if (wn !== undefined) {
    const forma = formaDaArma(g.meshData(wn).P);
    arquivo = { local: g.nodeLocal(wn), forma };
  }
  return { g, sk, P, J, W, union, local, rest, R0, braco, arquivo, clipes: g.clips() };
}

// ==== medidas de um quadro ===============================================================================================
/**
 * montagem: { armas: [{ mao: 'Right'|'Left', pegada: matriz 4x4 (pegadas.json, no espaço do osso), forma }],
 *             maos: [{ mao: 'Right'|'Left', arma: índice em armas }] }  (que mão confere qual cabo)
 */
export function medirQuadro(h, world, montagem) {
  const { sk, rest } = h;
  const p = (nm) => sk.pos(world, nm);
  const sv = skinVerts(sk.skinMats(world), h.P, h.J, h.W, h.union);
  const vert = (k) => [sv[k * 3], sv[k * 3 + 1], sv[k * 3 + 2]];
  const q = { pontos: {} };
  const hipsI = sk.index.Hips;
  // medir.py frame: frente do corpo pelo quadril, sem a altura
  const bf = applyR(world[hipsI], applyRT(rest[hipsI], FWD));
  const bodyFwd = unit([bf[0], 0, bf[2]]);
  for (const s of ['Left', 'Right']) {
    // joelho (medir.py: joelho_ e joelho_frente_)
    const hip = p(s + 'UpLeg'), knee = p(s + 'Leg'), ank = p(s + 'Foot');
    q['joelho_' + s] = angle(sub(hip, knee), sub(ank, knee));
    const ha = sub(ank, hip);
    const mid = add(hip, scl(ha, dot(sub(knee, hip), ha) / Math.max(dot(ha, ha), 1e-9)));
    q['joelho_frente_' + s] = dot(sub(knee, mid), bodyFwd) * CM;
    q.pontos['joelho_' + s] = knee;
    // punho (medir.py: punho_ = ângulo entre o eixo do antebraço e o rumo punho -> nó do dedo médio)
    const fore = unit(sub(p(s + 'Hand'), p(s + 'ForeArm'))), hand = unit(sub(p(s + 'HandMiddle1'), p(s + 'Hand')));
    q['punho_' + s] = angle(fore, hand);
    q.pontos['punho_' + s] = p(s + 'Hand');
    // cotovelo (bracos.py frame: flexão no sentido natural e dobra de lado, no referencial do osso do braço)
    const sh = p(s + 'Arm'), el = p(s + 'ForeArm'), wr = p(s + 'Hand');
    const ai = sk.index[s + 'Arm'];
    const Da = m3mul(rotOnly(world[ai]), m3T(h.R0[ai]));
    const fl = m3tv(Da, unit(sub(wr, el)));
    const { a0, h0, fwd0 } = h.braco[s];
    q['cotovelo_' + s] = deg(Math.atan2(dot(fl, fwd0), dot(fl, a0)));
    q['cotovelo_lado_' + s] = deg(Math.asin(clamp(dot(fl, h0), -1, 1)));
    q.pontos['cotovelo_' + s] = el;
    void sh;
    // sola (medir.py: ponto mais baixo da malha do pé)
    let lo = Infinity, at = null;
    for (const k of h.local['pe' + s]) { const y = sv[k * 3 + 1]; if (y < lo) { lo = y; at = k; } }
    q['sola_' + s] = lo * CM;
    q.pontos['sola_' + s] = vert(at);
  }
  // quadril (medir2.py idle: posição do quadril; o lado é o eixo Z do modelo)
  const hp = p('Hips');
  q.quadril = scl(hp, CM);
  q.pontos.quadril = hp;
  // armas (medir_armas.py: hand_on, blade, blade_gap)
  q.armas = [];
  const frames = (montagem?.armas || []).map((a) => (a.forma ? mul(world[sk.index[a.mao + 'Hand']], a.pegada) : null));
  (montagem?.armas || []).forEach((a, i) => {
    const M = frames[i];
    if (!M) { q.armas.push(null); return; }
    const w = a.forma, sc = norm([M[0], M[4], M[8]]);
    const ax = unit(applyR(M, [0, 1, 0]));
    const tip = add(applyR(M, [w.axis[0], w.tip, w.axis[1]]), pos(M));
    // lâmina ao corpo: da guarda à ponta, 40 pontos no eixo, contra o tronco sem mãos e antebraços
    let best = Infinity, bestAt = null;
    for (let k = 0; k < 40; k++) {
      const y = w.guard + (w.tip - w.guard) * k / 39;
      const pt = apply(M, [w.axis[0], y, w.axis[1]]);
      for (const t of h.local.tronco) {
        const d = Math.hypot(pt[0] - sv[t * 3], pt[1] - sv[t * 3 + 1], pt[2] - sv[t * 3 + 2]);
        if (d < best) { best = d; bestAt = pt; }
      }
    }
    q.armas.push({
      lamina: deg(Math.asin(clamp(ax[1], -1, 1))), ponta_y: tip[1] * CM, ponta: tip,
      lamina_corpo: best * CM, lamina_corpo_em: bestAt, escala: sc,
    });
  });
  q.maos = {};
  for (const mh of montagem?.maos || []) {
    const M = frames[mh.arma];
    if (!M) continue;
    const w = montagem.armas[mh.arma].forma, s = mh.mao;
    const Mi = inv(M), sc = norm([M[0], M[4], M[8]]);
    const palm = scl(add(p(s + 'Hand'), p(s + 'HandMiddle1')), 0.5);
    const lq = apply(Mi, palm);
    const d = Math.hypot(lq[0] - w.axis[0], lq[2] - w.axis[1]) * sc * CM;
    let rmin = Infinity;
    for (const k of h.local['mao' + s]) {
      const v = apply(Mi, vert(k));
      if (v[1] >= w.grip[0] && v[1] <= w.grip[1]) rmin = Math.min(rmin, Math.hypot(v[0] - w.axis[0], v[2] - w.axis[1]));
    }
    q.maos[s] = {
      cabo_palma: d, palma_y: lq[1],
      pele_dentro: rmin < Infinity ? Math.max(0, w.gripRadius - rmin) * sc * CM : 0,
      no_cabo: w.grip[0] - LIMITES.palma.margem_cabo <= lq[1] && lq[1] <= w.grip[1] + LIMITES.palma.margem_cabo,
      palma: palm,
    };
  }
  return q;
}

// ==== o clipe inteiro: medidas, avisos, pior quadro ======================================================================
const lado = { Left: 'esquerdo', Right: 'direito' };
const ladoA = { Left: 'esquerda', Right: 'direita' };
const parado = (c) => /^Idle/.test(c);
const semFlutuar = (c) => /^(Run|Death)/.test(c);

/**
 * As medidas que aparecem no painel. valor(q) -> número (ou nulo: não se aplica); sev(v, q, ctx) -> 0 ok, 1 amarelo,
 * 2 vermelho; pior: 'max' ou 'min' (para que lado é pior); origem: de onde veio a conta.
 */
export function medidasDoPainel(montagem) {
  const L = LIMITES, out = [];
  for (const s of ['Right', 'Left']) {
    out.push({
      id: 'punho_' + s, nome: 'Punho ' + lado[s], un: '°', pior: 'max', ponto: 'punho_' + s,
      valor: (q) => q['punho_' + s],
      sev: (v) => (v > L.punho.vermelho ? 2 : v > L.punho.amarelo + L.punho.folga ? 1 : 0),
      origem: 'medir.py, punho_ (mão × antebraço)', limite: `amarelo > ${L.punho.amarelo}°, vermelho > ${L.punho.vermelho}°`,
    });
    out.push({
      id: 'cotovelo_' + s, nome: 'Cotovelo ' + lado[s], un: '°', pior: 'min', ponto: 'cotovelo_' + s,
      valor: (q) => q['cotovelo_' + s],
      extra: (q) => `de lado ${fmt(q['cotovelo_lado_' + s])}°`,
      sev: (v, q) => (v < L.cotovelo.vermelho_abaixo ? 2
        : v < L.cotovelo.amarelo_abaixo || v > L.cotovelo.amarelo_acima || Math.abs(q['cotovelo_lado_' + s]) > L.cotovelo.lado_amarelo ? 1 : 0),
      origem: 'bracos.py, cotovelo e lado (flexão no sentido natural; negativo = ao contrário)',
      limite: `vermelho < ${L.cotovelo.vermelho_abaixo}°, amarelo < ${L.cotovelo.amarelo_abaixo}° ou > ${L.cotovelo.amarelo_acima}° ou de lado > ±${L.cotovelo.lado_amarelo}°`,
    });
  }
  for (const s of ['Left', 'Right']) {
    out.push({
      id: 'joelho_' + s, nome: 'Joelho ' + lado[s], un: 'cm', pior: 'min', ponto: 'joelho_' + s,
      valor: (q) => q['joelho_frente_' + s],
      extra: (q) => `ângulo ${fmt(q['joelho_' + s])}°`,
      sev: (v) => (v < L.joelho.vermelho_abaixo ? 2 : v < L.joelho.amarelo_abaixo ? 1 : 0),
      origem: 'medir.py, joelho_frente_ (quanto o joelho sai da linha quadril–tornozelo para a frente)',
      limite: `amarelo < ${L.joelho.amarelo_abaixo} cm, vermelho < ${L.joelho.vermelho_abaixo} cm (provisório)`,
    });
  }
  for (const s of ['Right', 'Left']) {
    if (!(montagem?.maos || []).some((m) => m.mao === s)) continue;
    out.push({
      id: 'palma_' + s, nome: 'Palma ' + ladoA[s] + ' ao cabo', un: 'cm', pior: 'max', ponto: 'palma_' + s,
      valor: (q) => q.maos[s]?.cabo_palma ?? null,
      extra: (q) => (q.maos[s] ? (q.maos[s].no_cabo ? 'no cabo' : 'FORA do cabo') + `, pele dentro ${fmt(q.maos[s].pele_dentro)} cm` : ''),
      sev: (v, q) => {
        const m = q.maos[s], ref = q.maos.Right?.cabo_palma ?? v;
        if (!m) return 0;
        if (!m.no_cabo || v - ref > L.palma.vermelho_mais) return 2;
        return v - ref > L.palma.amarelo_mais ? 1 : 0;
      },
      origem: 'medir_armas.py, hand_on (eixo do cabo ao centro da palma; palma_no_cabo)',
      limite: `vermelho: fora do cabo ou > mão direita + ${L.palma.vermelho_mais} cm; amarelo: > mão direita + ${L.palma.amarelo_mais} cm (provisório)`,
    });
  }
  (montagem?.armas || []).forEach((a, i) => {
    if (!a.forma) return;
    const qual = a.mao === 'Right' ? 'direita' : 'esquerda';
    out.push({
      id: 'ponta_' + i, nome: 'Ponta da arma ' + qual + ' ao chão', un: 'cm', pior: 'min', ponto: 'ponta_' + i,
      valor: (q) => q.armas[i]?.ponta_y ?? null,
      sev: (v) => (v < L.ponta_chao.vermelho_abaixo ? 2 : v < L.ponta_chao.amarelo_abaixo ? 1 : 0),
      origem: 'medir_armas.py, blade (ponta_y_cm)', limite: `vermelho < ${L.ponta_chao.vermelho_abaixo} cm, amarelo < ${L.ponta_chao.amarelo_abaixo} cm`,
    });
    out.push({
      id: 'lamina_' + i, nome: 'Lâmina ' + qual + ' ao corpo', un: 'cm', pior: 'min', ponto: 'lamina_' + i,
      valor: (q) => q.armas[i]?.lamina_corpo ?? null,
      sev: (v) => (v < L.lamina_corpo.vermelho_abaixo ? 2 : v < L.lamina_corpo.amarelo_abaixo ? 1 : 0),
      origem: 'medir_armas.py, blade_gap', limite: `vermelho < ${L.lamina_corpo.vermelho_abaixo} cm, amarelo < ${L.lamina_corpo.amarelo_abaixo} cm (provisório)`,
    });
  });
  for (const s of ['Left', 'Right']) {
    out.push({
      id: 'afunda_' + s, nome: 'Pé ' + lado[s] + ': sola', un: 'cm', pior: 'min', ponto: 'sola_' + s,
      valor: (q) => q['sola_' + s],
      sev: (v) => (v < L.pe.afunda_vermelho ? 2 : v < L.pe.afunda_amarelo ? 1 : 0),
      origem: 'medir.py, sola_ (ponto mais baixo da malha do pé; abaixo de 0 = afunda no chão)',
      limite: `afunda: amarelo < ${L.pe.afunda_amarelo} cm, vermelho < ${L.pe.afunda_vermelho} cm (provisório)`,
    });
  }
  out.push({
    id: 'flutua', nome: 'Pés: o mais baixo', un: 'cm', pior: 'max', ponto: (q) => (q.sola_Left < q.sola_Right ? 'sola_Left' : 'sola_Right'),
    valor: (q) => Math.min(q.sola_Left, q.sola_Right),
    sev: (v, q, ctx) => (semFlutuar(ctx.clipe) ? 0 : v > L.pe.flutua_vermelho ? 2 : v > L.pe.flutua_amarelo ? 1 : 0),
    origem: 'medir.py, sola_ (os dois pés acima do chão = flutua)',
    limite: `flutua: amarelo > ${L.pe.flutua_amarelo} cm, vermelho > ${L.pe.flutua_vermelho} cm; não conta em Run e Death`,
  });
  out.push({
    id: 'quadril', nome: 'Quadril de lado (parado)', un: 'cm', pior: 'abs', ponto: 'quadril', soParado: true,
    valor: (q, ctx) => (parado(ctx.clipe) ? q.quadril[2] - ctx.q0.quadril[2] : null),
    sev: (v, q, ctx) => {
      const a = ctx.amplitudeQuadril;
      return a < L.quadril_parado.estatua_abaixo || a > L.quadril_parado.exagero_acima ? 1 : 0;
    },
    origem: 'medir2.py idle, quadril_lado (amplitude do quadril no eixo do lado)',
    limite: `amplitude no clipe: amarelo < ${L.quadril_parado.estatua_abaixo} cm (estátua) ou > ${L.quadril_parado.exagero_acima} cm (provisório)`,
  });
  return out;
}

export const fmt = (v, d = 1) => (v === null || v === undefined || Number.isNaN(v) ? '–' : v.toFixed(d).replace('.', ',').replace(/^-0,0$/, '0,0'));

/** Duração e quadros de um clipe (medir.py clip_frames: round(duração × 30) + 1 quadros). */
export function quadrosDo(h, clipe) {
  const c = h.clipes[clipe];
  const n = Math.round(c.duracao * FPS);
  return { duracao: c.duracao, n: n + 1, tempo: (k) => Math.min(k / FPS, c.duracao) };
}

/** Pose (mundo das juntas, espaço do modelo) no quadro k. */
export function poseNo(h, clipe, k) {
  const { tempo } = quadrosDo(h, clipe);
  return h.sk.fk(h.sk.sample(h.clipes[clipe], tempo(k)));
}

/**
 * Mede o clipe inteiro. Devolve { quadros: [q], medidas: [{id, nome, un, valores, sev, pior: {k, v, sev}, ...}],
 * marcas: [sev máx. por quadro], amplitudeQuadril }.
 */
export function analisarClipe(h, clipe, montagem, prontos) {
  const { n } = quadrosDo(h, clipe);
  const quadros = prontos || [];
  for (let k = quadros.length; k < n; k++) quadros.push(medirQuadro(h, poseNo(h, clipe, k), montagem));
  const zs = quadros.map((q) => q.quadril[2]);
  const ctx = { clipe, q0: quadros[0], amplitudeQuadril: Math.max(...zs) - Math.min(...zs) };
  const medidas = medidasDoPainel(montagem).map((m) => {
    const valores = quadros.map((q) => m.valor(q, ctx));
    if (valores.every((v) => v === null || v === undefined)) return null;
    const sev = valores.map((v, k) => (v === null || v === undefined ? 0 : m.sev(v, quadros[k], ctx)));
    // pior quadro: o de aviso mais grave; no empate, o valor mais extremo para o lado ruim
    let best = -1, bestScore = -Infinity;
    valores.forEach((v, k) => {
      if (v === null || v === undefined) return;
      const lado = m.pior === 'max' ? v : m.pior === 'min' ? -v : Math.abs(v);
      const score = sev[k] * 1e6 + lado;
      if (score > bestScore) { bestScore = score; best = k; }
    });
    const ok = valores.filter((v) => v !== null && v !== undefined);
    return { ...m, valores, sev, pior: { k: best, v: valores[best], sev: sev[best] }, faixa: [Math.min(...ok), Math.max(...ok)],
      foraQuadros: sev.filter((x) => x > 0).length };
  }).filter(Boolean);
  const marcas = quadros.map((_, k) => Math.max(0, ...medidas.map((m) => m.sev[k])));
  return { quadros, medidas, marcas, amplitudeQuadril: ctx.amplitudeQuadril, ctx };
}

/** O ponto (espaço do modelo) para destacar uma medida no quadro. */
export function pontoDa(medida, q) {
  const id = typeof medida.ponto === 'function' ? medida.ponto(q) : medida.ponto;
  if (id.startsWith('palma_')) return q.maos[id.slice(6)]?.palma ?? null;
  if (id.startsWith('ponta_')) return q.armas[+id.slice(6)]?.ponta ?? null;
  if (id.startsWith('lamina_')) return q.armas[+id.slice(7)]?.lamina_corpo_em ?? null;
  return q.pontos[id] ?? null;
}

// ==== marcha: Walk* e Run* ===============================================================================================
/** 'Walk', 'Run' ou nulo (o clipe não é de marcha). */
export const tipoDeMarcha = (clipe) => (/^Run/.test(clipe) ? 'Run' : /^Walk/.test(clipe) ? 'Walk' : null);

/**
 * Curva da dobra do joelho (graus × % do ciclo, 0% = contato do calcanhar): referência geral, não regra. Walk: só dois
 * pontos têm fonte, ~15° logo depois do contato (P9, P10) e ~60° no balanço (P10), de Documentation/Producao/LEIA.md; o
 * resto da forma é proposta da bancada. Run: toda a curva é proposta da bancada, sem fonte.
 */
export const REF_JOELHO = {
  Walk: { faixa: 7, fonte: 'P9, P10: só ~15° depois do contato e ~60° no balanço', pontos: [[0, 5], [5, 12], [12, 18], [20, 15], [30, 8], [40, 5], [50, 10], [55, 20], [62, 38], [70, 58], [73, 62], [80, 52], [87, 35], [93, 15], [100, 5]] },
  Run: { faixa: 10, fonte: null, pontos: [[0, 20], [10, 38], [15, 42], [25, 30], [35, 18], [40, 20], [50, 50], [60, 80], [70, 95], [75, 95], [85, 60], [95, 25], [100, 20]] },
};
export function refJoelho(tipo, pct) {
  const p = REF_JOELHO[tipo].pontos, x = ((pct % 100) + 100) % 100;
  for (let i = 1; i < p.length; i++) if (x <= p[i][0]) { const [x0, y0] = p[i - 1], [x1, y1] = p[i]; return y0 + (y1 - y0) * (x - x0) / (x1 - x0); }
  return p[p.length - 1][1];
}

/** Maior trecho contínuo verdadeiro, com a volta do ciclo: { ini, n } (índices módulo M); nulo se não há nenhum. */
function maiorTrecho(b) {
  const M = b.length;
  if (b.every(Boolean)) return { ini: 0, n: M };
  let best = null;
  for (let i = 0; i < M; i++) {
    if (!b[i] || b[(i - 1 + M) % M]) continue;          // começo de trecho
    let n = 0; while (n < M && b[(i + n) % M]) n++;
    if (!best || n > best.n) best = { ini: i, n };
  }
  return best;
}

/** Aviso de um valor contra uma entrada de LIMITES.marcha (0 ok, 1 amarelo, 2 vermelho). */
export function sevMarcha(lim, v) {
  if (!lim || v === null || v === undefined || Number.isNaN(v)) return 0;
  if ((lim.vermelho_acima !== undefined && v > lim.vermelho_acima) || (lim.vermelho_abaixo !== undefined && v < lim.vermelho_abaixo)) return 2;
  if ((lim.amarelo_acima !== undefined && v > lim.amarelo_acima) || (lim.amarelo_abaixo !== undefined && v < lim.amarelo_abaixo)) return 1;
  return 0;
}
const limiteTexto = (lim, un) => {
  const p = [];
  if (lim.amarelo_acima !== undefined) p.push(`amarelo > ${fmt(lim.amarelo_acima, 0)}${un}`);
  if (lim.amarelo_abaixo !== undefined) p.push(`amarelo < ${fmt(lim.amarelo_abaixo, 0)}${un}`);
  if (lim.vermelho_acima !== undefined) p.push(`vermelho > ${fmt(lim.vermelho_acima, 0)}${un}`);
  if (lim.vermelho_abaixo !== undefined) p.push(`vermelho < ${fmt(lim.vermelho_abaixo, 0)}${un}`);
  return p.length ? p.join(', ') + ' (provisório)' : 'só o valor, sem aviso';
};

/** As linhas do bloco Marcha, na ordem do painel. porPerna = um valor para cada perna. */
export const LINHAS_MARCHA = [
  { id: 'apoio_max', nome: 'Joelho no apoio (máx.)', un: '°', porPerna: true, conta: 'maior dobra nos primeiros 60% do apoio (antes de o joelho dobrar para o pé sair)' },
  { id: 'apoio_min', nome: 'Joelho no apoio (mín.)', un: '°', porPerna: true, conta: 'menor dobra com o pé no chão' },
  { id: 'contato', nome: 'Joelho no contato', un: '°', porPerna: true, conta: 'dobra na primeira amostra do apoio' },
  { id: 'saida', nome: 'Joelho na saída do chão', un: '°', porPerna: true, conta: 'dobra na última amostra do apoio' },
  { id: 'balanco', nome: 'Joelho: pico no balanço', un: '°', porPerna: true, conta: 'maior dobra com o pé no ar' },
  { id: 'alcance', nome: 'Perna no limite de alcance', un: '%', porPerna: true, conta: 'quadril→tornozelo ÷ perna ≥ 0,995, em % do ciclo' },
  { id: 'tranco', nome: 'Tranco do joelho', un: ' °/s', porPerna: true, conta: 'maior |Δdobra| ÷ Δt entre amostras vizinhas' },
  { id: 'deslize', nome: 'Ponta do pé no apoio', un: '%', porPerna: true, conta: 'velocidade da junta dos dedos com o pé plano × velocidade do chão' },
  { id: 'apoio_pct', nome: 'Pé no chão', un: '%', porPerna: true, conta: 'fração do ciclo no apoio' },
  { id: 'simetria_joelho', nome: 'Simetria do joelho', un: '°', porPerna: false, conta: 'maior |esq(t) − dir(t + ½ ciclo)|' },
  { id: 'simetria_tornozelo', nome: 'Simetria do tornozelo', un: ' cm', porPerna: false, conta: 'maior |altura esq(t) − dir(t + ½ ciclo)|' },
  { id: 'impar', nome: 'Quadros no ciclo', un: '', porPerna: false, conta: 'round(duração × 30); ímpar = meio ciclo cai entre quadros' },
];

/**
 * Mede a marcha de um clipe Walk… ou Run… com amostras finas entre as chaves (M por ciclo, t = i·T/M; o clipe é um ciclo).
 * velocidade: m/s do chão no jogo (MovementRules, lida pelo servir.py). Devolve
 * { tipo, M, duracao, ciclo (quadros), velocidade, curva: {Left, Right} (dobra por amostra), apoio: {Left, Right} ({ini, n}),
 *   valores: { [id]: { Left: r, Right: r } | r }, marcas: [sev por quadro] }, com r = { v, i (amostra), k (quadro), sev, txt }.
 */
export function analisarMarcha(h, clipe, velocidade, M = LIMITES.marcha.amostras) {
  const tipo = tipoDeMarcha(clipe);
  if (!tipo) return null;
  const c = h.clipes[clipe], T = c.duracao, L = LIMITES.marcha, LT = L[tipo], dt = T / M;
  const { n } = quadrosDo(h, clipe), ciclo = n - 1;
  const quadroDe = (i) => Math.min(ciclo, Math.round(((((i % M) + M) % M) * dt) * FPS));
  const S = { Left: [], Right: [] };
  for (let i = 0; i < M; i++) {
    const w = h.sk.fk(h.sk.sample(c, i * dt));
    const p = (nm) => h.sk.pos(w, nm);
    for (const s of ['Left', 'Right']) {
      const hip = p(s + 'UpLeg'), knee = p(s + 'Leg'), ank = p(s + 'Foot'), toe = p(s + 'ToeBase');
      const perna = norm(sub(knee, hip)) + norm(sub(ank, knee));
      S[s].push({ f: 180 - angle(sub(hip, knee), sub(ank, knee)), alc: norm(sub(ank, hip)) / perna, ankY: ank[1] * CM, toeY: toe[1] * CM, toeX: toe[0] * CM });
    }
  }
  const r = (v, i, lim, txt) => ({ v, i, k: i === null ? null : quadroDe(i), sev: sevMarcha(lim, v), txt });
  const valores = {}, apoio = {}, curva = {};
  for (const id of LINHAS_MARCHA.filter((x) => x.porPerna).map((x) => x.id)) valores[id] = {};
  for (const s of ['Left', 'Right']) {
    const A = S[s], f = A.map((q) => q.f);
    curva[s] = f;
    const am = Math.min(...A.map((q) => q.ankY)), tm = Math.min(...A.map((q) => q.toeY));
    const chao = A.map((q) => q.ankY < am + L.apoio_tornozelo || q.toeY < tm + L.apoio_ponta);
    const tr = maiorTrecho(chao) || { ini: 0, n: 0 };
    apoio[s] = tr;
    const noApoio = new Array(M).fill(false);
    for (let j = 0; j < tr.n; j++) noApoio[(tr.ini + j) % M] = true;
    const arg = (sel, cmp) => { let b = null; for (let i = 0; i < M; i++) if (sel(i) && (b === null || cmp(f[i], f[b]))) b = i; return b; };
    // apoio (máx.): só os primeiros 60% do apoio (receber o peso e passar por cima do pé). No fim do apoio o joelho
    // dobra de propósito para o pé sair (é a medida "saída do chão"), e isso não é andar agachado.
    const carga = new Array(M).fill(false);
    for (let j = 0; j < Math.round(tr.n * 0.6); j++) carga[(tr.ini + j) % M] = true;
    const iMax = arg((i) => carga[i], (a, b) => a > b), iMin = arg((i) => noApoio[i], (a, b) => a < b), iBal = arg((i) => !noApoio[i], (a, b) => a > b);
    const iCont = tr.n ? tr.ini : null, iSai = tr.n ? (tr.ini + tr.n - 1) % M : null;
    valores.apoio_max[s] = r(iMax === null ? null : f[iMax], iMax, LT.apoio_max);
    valores.apoio_min[s] = r(iMin === null ? null : f[iMin], iMin, LT.apoio_min);
    valores.contato[s] = r(iCont === null ? null : f[iCont], iCont, LT.contato);
    valores.saida[s] = r(iSai === null ? null : f[iSai], iSai, LT.saida);
    valores.balanco[s] = r(iBal === null ? null : f[iBal], iBal, LT.balanco);
    const no = A.map((q) => q.alc >= L.alcance);
    const iAlc = no.indexOf(true);
    valores.alcance[s] = r((no.filter(Boolean).length / M) * 100, iAlc < 0 ? null : iAlc, LT.alcance, `reta até ${fmt(Math.max(...A.map((q) => q.alc)), 4)}`);
    let vmax = 0, kv = 0;
    for (let i = 0; i < M; i++) { const v = Math.abs(f[(i + 1) % M] - f[i]) / dt; if (v > vmax) { vmax = v; kv = i; } }
    valores.tranco[s] = r(vmax, kv, LT.tranco);
    // deslize: com o pé plano (dedos até 0,5 cm do mais baixo, nas duas pontas do passo) a ponta anda para trás (-X)
    let vs = [], pior = null;
    for (let i = 0; i < M; i++) {
      const j = (i + 1) % M;
      if (!(A[i].toeY < tm + L.plano && A[j].toeY < tm + L.plano)) continue;
      const v = -(A[j].toeX - A[i].toeX) / dt / 100;
      vs.push(v);
      const d = Math.abs(v - velocidade) / velocidade * 100;
      if (!pior || d > pior.d) pior = { d, i };
    }
    valores.deslize[s] = vs.length >= 2 && velocidade
      ? r(pior.d, pior.i, LT.deslize, `${fmt(Math.min(...vs), 2)}..${fmt(Math.max(...vs), 2)} m/s (chão ${fmt(velocidade, 1)})`)
      : r(null, null, null, velocidade ? 'pé plano em menos de 2 amostras' : 'sem velocidade do chão');
    valores.apoio_pct[s] = r((tr.n / M) * 100, iCont, LT.apoio_pct);
  }
  // simetria: a direita deveria repetir a esquerda meio ciclo depois (M par: M/2 amostras exatas)
  const meio = Math.round(M / 2);
  let dj = 0, ij = 0, da = 0, ia = 0;
  for (let i = 0; i < M; i++) {
    const a = S.Left[i], b = S.Right[(i + meio) % M];
    const x = Math.abs(a.f - b.f); if (x > dj) { dj = x; ij = i; }
    const y = Math.abs(a.ankY - b.ankY); if (y > da) { da = y; ia = i; }
  }
  valores.simetria_joelho = r(dj, ij, LT.simetria_joelho);
  valores.simetria_tornozelo = r(da, ia, LT.simetria_tornozelo);
  valores.impar = { v: ciclo, i: null, k: null, sev: ciclo % 2 === 1 && LT.impar.amarelo ? 1 : 0, txt: ciclo % 2 ? 'ímpar' : 'par' };
  // marcas por quadro: o quadro de cada valor com aviso
  const marcas = new Array(n).fill(0);
  for (const lin of LINHAS_MARCHA) {
    const vals = lin.porPerna ? [valores[lin.id].Left, valores[lin.id].Right] : [valores[lin.id]];
    for (const x of vals) if (x.sev && x.k !== null) marcas[x.k] = Math.max(marcas[x.k], x.sev);
  }
  const limites = Object.fromEntries(LINHAS_MARCHA.map((lin) => [lin.id, { ...LT[lin.id], texto: lin.id === 'impar' ? 'amarelo se ímpar' : limiteTexto(LT[lin.id], lin.un) }]));
  return { tipo, M, duracao: T, ciclo, velocidade, curva, apoio, valores, marcas, limites };
}

export { fromRows };
