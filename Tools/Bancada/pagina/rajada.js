// Bancada de Animação: a RAJADA de partículas de impacto, em JavaScript puro (navegador e Node).
//
// Disparo único num instante e num ponto. Instante: preso a um evento (o acerto) com atraso em s, ou solto (fração do
// clipe). Ponto: uma âncora, ou "contato": o ponto do alvo mais perto da PARTE QUE CORTA da lâmina (de "desde", fração
// da lâmina, até a ponta; padrão 0,35 como o rastro do jogo) no instante do disparo (alvo.js). Contato e âncora no alvo
// pedem o alvo LIGADO: com ele desligado a rajada não dispara (aviso vermelho).
// Depois de disparada a rajada fica no MUNDO (não segue a lâmina). Cada partícula nasce com direção, velocidade e
// tamanho sorteados por semente (sempre a mesma sequência) e a posição no instante t é fórmula fechada:
//     p(t) = ponto + direção·velocidade·idade + ½·gravidade·idade²,   idade = t − disparo (s)
// Por isso dá o mesmo quadro a quadro, para trás, em qualquer velocidade de reprodução e no Node.
// TEMPO (tempo.js): t e o disparo são s do CLIPE; a idade da partícula é TEMPO REAL: idade = (t − disparo) ÷ v, com v = a
// velocidade do golpe (padrão 1: os números de sempre). A vida é em s de tempo real (como a persistência do rastro) e as
// partículas voam em tempo real (m/s, m/s²). O atraso_s é s do clipe a 1× (o formato): no tempo real vale atraso_s ÷ v.
// Unidades: m do jogo, eixos da composição (+X frente do herói, +Y alto, +Z direita).

import { posicao, ESCALA } from './ancoras.js';
import { corpo, distancia, superficie, maisPerto } from './alvo.js';
import { poseEm, PASSO, LIMITES_EFEITO } from './rastro.js';
import { acerto, RASTRO_JOGO, trilhaConhecida } from './composicao.js';
import { velocidadeDe, conferirVelocidade, paraReal, paraClipe, textoDaVelocidade } from './tempo.js';

/** Teto do desenho (vfx.js): partículas vivas ao mesmo tempo. A soma das quantidades acima disto é avisada. */
export const MAX_DESENHO = 1024;
/** Onde a parte que corta começa, quando o "onde" não diz (fração da lâmina; a mesma do rastro do jogo). */
export const CORTE = RASTRO_JOGO.from;
const alvoDe = (comp) => (comp.alvo?.tipo === 'boneco' ? comp.alvo : null);
/** O alvo, só se está ligado (o que contato, âncora no alvo e medidas usam). */
export const alvoLigado = (comp) => { const a = alvoDe(comp); return a && a.ligado ? a : null; };

/** Sorteio com semente (mulberry32): a mesma semente dá a mesma sequência em qualquer lugar. */
export function sorteio(semente) {
  let a = semente >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
const norm = (v) => { const l = Math.hypot(v[0], v[1], v[2]); return l > 1e-12 ? v.map((x) => x / l) : null; };
const cruz = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];

/** O instante do disparo (s do clipe) ou null. */
export function instante(comp, rj, T) {
  const q = rj.quando;
  if (q.em) return q.em.valor * T;
  const ev = comp.eventos.find((e) => e.id === q.evento);
  return ev?.em ? ev.em.valor * T + q.atraso_s.valor : null;
}
/**
 * A lâmina (base e ponta, m do jogo) da arma do lado no instante s, ou null. desde: fração da lâmina onde a "base"
 * começa (0 = cabo; CORTE = a parte que corta).
 */
export function lamina(ctx, lado, s, desde = 0) {
  if (!ctx.armas?.[lado]) return null;
  const w = poseEm(ctx, s);
  const b = posicao({ tipo: 'arma', arma: lado, ponto: 'lamina', fracao: { valor: desde } }, ctx.sk, w, ctx.armas).p;
  const p = posicao({ tipo: 'arma', arma: lado, ponto: 'ponta' }, ctx.sk, w, ctx.armas).p;
  return b && p ? { base: b.map((x) => x * ESCALA), ponta: p.map((x) => x * ESCALA) } : null;
}

/**
 * Onde e quando a rajada dispara: { s (s do clipe), p (m do jogo), n (normal para fora do alvo), dir (direção de base),
 * lado?, velocidade (a do golpe no contexto: particulas() a usa), erro? }.
 * Direção: "normal_do_alvo" (para fora do alvo no ponto: sempre visível, nunca para dentro do corpo; é a padrão),
 * "contra_a_lamina" (contra a velocidade da ponta da lâmina), "para_cima", ou [x, y, z].
 */
export function disparo(ctx, comp, rj) {
  const s = instante(comp, rj, ctx.duracao);
  if (s === null) return { erro: `o evento ${rj.quando.evento} não existe` };
  const alvo = alvoLigado(comp);
  const k = alvo ? corpo(alvo) : null;
  let p, n, lado = null;
  if (rj.onde.contato) {
    lado = rj.onde.contato;
    if (!alvoDe(comp)) return { s, erro: 'contato pede um alvo' };
    if (!k) return { s, erro: 'contato pede o alvo ligado' };
    const L = lamina(ctx, lado, s, rj.onde.desde?.valor ?? CORTE);
    if (!L) return { s, erro: `não há arma na mão ${lado}` };
    const m = maisPerto(L.base, L.ponta, k);
    p = m.p; n = m.n;
  } else {
    const a = comp.ancoras.find((x) => x.id === rj.onde.ancora);
    if (a?.tipo === 'alvo' && alvoDe(comp) && !k) return { s, erro: `a âncora ${a.id} está no alvo: pede o alvo ligado` };
    const r = a ? posicao(a, ctx.sk, poseEm(ctx, s), ctx.armas, comp.alvo) : { p: null, erro: 'âncora que não existe' };
    if (!r.p) return { s, erro: r.erro };
    p = r.p.map((x) => x * ESCALA);
    if (k) { const sup = superficie(p, k); n = distancia(p, k) > 1e-6 ? sup.n : [sup.n[0], 0, sup.n[2]]; }
    else n = [-1, 0, 0];
    if (a.tipo === 'arma') lado = a.arma;
  }
  let dir = n;
  const d = rj.direcao.valor;
  if (Array.isArray(d)) dir = norm(d) || n;
  else if (d === 'para_cima') dir = [0, 1, 0];
  else if (d === 'contra_a_lamina' && lado) {
    const a = lamina(ctx, lado, Math.max(0, s - PASSO)), b = lamina(ctx, lado, Math.min(ctx.duracao, s + PASSO));
    dir = (a && b && norm(a.ponta.map((x, i) => x - b.ponta[i]))) || n;
  }
  return { s, p, n, dir, lado, velocidade: velocidadeDe(ctx) };
}

/**
 * O nascimento de cada partícula (sorteado pela semente, 4 sorteios por partícula, sempre na mesma ordem):
 * [{ d (direção unitária dentro do cone), v (m/s), tam (m) }]. Cone: direções uniformes na calota de meia-abertura
 * "abertura" em volta de dir.
 */
export function nascimentos(rj, dir) {
  const rnd = sorteio(rj.semente.valor);
  const ab = (Math.min(180, Math.max(0, rj.abertura.valor)) * Math.PI) / 180;
  const ref = Math.abs(dir[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0];
  const u = norm(cruz(dir, ref)), w = cruz(dir, u);
  const vmin = rj.velocidade_min.valor, vmax = rj.velocidade_max.valor, tmin = rj.tamanho_min.valor, tmax = rj.tamanho_max.valor;
  const out = [];
  for (let i = 0; i < rj.quantidade.valor; i++) {
    const c = 1 - rnd() * (1 - Math.cos(ab)), sn = Math.sqrt(Math.max(0, 1 - c * c)), f = 2 * Math.PI * rnd();
    const d = [0, 1, 2].map((k) => dir[k] * c + (u[k] * Math.cos(f) + w[k] * Math.sin(f)) * sn);
    out.push({ d, v: vmin + (vmax - vmin) * rnd(), tam: tmin + (tmax - tmin) * rnd() });
  }
  return out;
}

const hexRgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16) / 255);
/**
 * As partículas vivas no instante t (s do clipe): [{ p (m do jogo), tam (m), cor [r,g,b], alfa }]. Antes do disparo ou
 * depois da vida: nenhuma. nasc: nascimentos(rj, disp.dir) (pode vir do cache).
 * velocidade: a do golpe (padrão: a do disparo, senão 1). idade = (t − disparo) ÷ velocidade, em s de TEMPO REAL; viva
 * se 0 ≤ idade ≤ vida; posição, cor, opacidade e tamanho são função dessa idade. No tempo do clipe a rajada dura vida × v.
 */
export function particulas(disp, rj, t, nasc = nascimentos(rj, disp.dir), velocidade = disp?.velocidade) {
  if (!disp || disp.erro) return [];
  const idade = paraReal(t - disp.s, conferirVelocidade(velocidade)), vida = rj.vida.valor;
  if (idade < 0 || idade > vida) return [];
  const l = idade / vida, g = rj.gravidade.valor;
  const c0 = hexRgb(rj.cor_inicio.valor), c1 = hexRgb(rj.cor_fim.valor);
  const cor = c0.map((x, i) => x + (c1[i] - x) * l);
  const alfa = rj.opacidade_inicio.valor + (rj.opacidade_fim.valor - rj.opacidade_inicio.valor) * l;
  const escala = 1 + (rj.tamanho_fim.valor - 1) * l;
  return nasc.map((q) => ({
    p: [disp.p[0] + q.d[0] * q.v * idade, disp.p[1] + q.d[1] * q.v * idade - 0.5 * g * idade * idade, disp.p[2] + q.d[2] * q.v * idade],
    tam: q.tam * escala, cor, alfa,
  }));
}

/**
 * Quando cada lâmina AVANÇA MAIS na direção do alvo (o ponto da lâmina mais adiantado na linha herói → alvo, no chão),
 * perto do acerto (±25% do clipe). O acerto é UM por golpe (regra do jogo): a lâmina da direita (a do jogo) fica no
 * acerto; a outra ganha a diferença como atraso proposto. Devolve { direita, esquerda } em s relativos (0 se a menos de
 * um passo de 1/120 s) e { avanco: { lado: s do clipe } }, ou null sem alvo ou acerto.
 */
export function toques(ctx, comp) {
  const ac = acerto(comp), alvo = alvoDe(comp);
  if (!ac || !alvo) return null;
  const T = ctx.duracao, s0 = ac.em.valor * T, avanco = {};
  for (const lado of ['direita', 'esquerda']) {
    const m = maisAvanco(ctx, alvo, lado, Math.max(0, s0 - 0.25 * T), Math.min(T, s0 + 0.25 * T));
    if (m) avanco[lado] = m.s;
  }
  const ref = avanco.direita ?? avanco.esquerda, out = { avanco };
  for (const [lado, s] of Object.entries(avanco)) out[lado] = Math.abs(s - ref) < PASSO ? 0 : s - ref;
  return out;
}
/**
 * O instante em [a, b] em que a lâmina do lado chega mais adiante na linha herói → alvo (no chão): { s, x (m) } ou
 * null. Mede a parte que corta (CORTE até a ponta).
 */
export function maisAvanco(ctx, alvo, lado, a, b) {
  const l = Math.hypot(alvo.distancia.valor, alvo.lateral.valor) || 1, u = [alvo.distancia.valor / l, alvo.lateral.valor / l];
  let best = null;
  for (let s = a; s <= b + 1e-9; s += PASSO) {
    const L = lamina(ctx, lado, s, CORTE);
    if (!L) return null;
    const x = Math.max(L.base[0] * u[0] + L.base[2] * u[1], L.ponta[0] * u[0] + L.ponta[2] * u[1]);
    if (!best || x > best.x) best = { s, x };
  }
  return best;
}
/** O instante em [a, b] em que a parte que corta da lâmina do lado passa mais perto do alvo: { s, d } ou null. */
export function maisPertoNoTempo(ctx, k, lado, a, b) {
  let best = null;
  for (let s = a; s <= b + 1e-9; s += PASSO) {
    const L = lamina(ctx, lado, s, CORTE);
    if (!L) return null;
    const d = maisPerto(L.base, L.ponta, k).d;
    if (!best || d < best.d) best = { s, d };
  }
  return best;
}

// ==== diagnóstico do alvo e das rajadas =====================================================================================
const num = (x, d = 2) => x.toFixed(d).replace('.', ',');
const ms = (s) => `${Math.round(s * 1000)} ms`;
/**
 * Avisos do alvo e das rajadas: [{ sev, tipo, trilha?, texto, valor }]. A lâmina (a parte que corta) chega ao alvo no
 * acerto? Entra no corpo muito antes? Atraso da rajada; ponto longe da lâmina ou fora do alvo; quanto tempo as
 * partículas levam para sair do corpo (informativo: o Burst do jogo também nasce dentro do monstro); vivas no fim do
 * clipe; quantidade, tamanho e o teto do desenho. Só o alvo LIGADO conta.
 * med (rodada 8, opcional): recebe as medidas cruas, dentro ou fora (ver rastro.js diagnosticar). A lâmina ao alvo no
 * acerto NÃO entra aqui: é a mesma conta de sincronia.lamina_alvo_no_acerto (golpe), que já está no registro do golpe.
 */
export function diagnosticarRajadas(ctx, comp, med = null) {
  const out = [], L = LIMITES_EFEITO, T = ctx.duracao, golpeV = velocidadeDe(ctx);
  const poe = (metrica, valor, evidencia) => { if (med) med.push({ metrica, valor, evidencia, velocidade: golpeV }); };
  const noReal = golpeV === 1 ? '' : ` de tempo real, com o golpe a ${textoDaVelocidade(golpeV)}`;
  const ev = (s, extra) => ({ quadro: null, pct: s === null ? null : (s / T) * 100, s, ...extra });
  const ac = acerto(comp), alvo = alvoLigado(comp), k = alvo ? corpo(alvo) : null;
  if (ac && k) for (const lado of ['direita', 'esquerda']) {
    const s0 = ac.em.valor * T, La = lamina(ctx, lado, s0, CORTE);
    if (!La) continue;
    const m = maisPerto(La.base, La.ponta, k);
    const quem = `Lâmina ${lado}`;
    if (m.d > L.lamina_longe) out.push({ sev: m.d > L.lamina_muito_longe ? 2 : 1, tipo: 'lamina_nao_chega', lado, valor: m.d,
      texto: `${quem}: no acerto passa a ${num(m.d)} m do corpo do alvo (não chega; o alvo está a ${num(alvo.distancia.valor, 1)} m, raio ${num(alvo.raio.valor)}).` });
    else out.push({ sev: 0, tipo: 'lamina_chega', lado, valor: m.d, texto: m.d >= 0 ? `${quem}: no acerto está a ${num(m.d)} m do corpo do alvo (chega).` : `${quem}: no acerto está ${num(-m.d)} m dentro do corpo do alvo.` });
    let entra = null;
    for (let s = 0; s <= s0 + 1e-9; s += PASSO) { const Ls = lamina(ctx, lado, s, CORTE); if (Ls && maisPerto(Ls.base, Ls.ponta, k).d < 0) { entra = s; break; } }
    poe('alvo.atravessa_antes', entra === null ? 0 : Math.max(0, s0 - entra) * 1000, ev(entra, { lado }));
    if (entra !== null && s0 - entra > L.atravessa_antes) out.push({ sev: 1, tipo: 'atravessa_antes', lado, valor: s0 - entra,
      texto: `${quem}: entra no corpo do alvo ${ms(s0 - entra)} antes do acerto (${num((entra / T) * 100, 1)}% do clipe).` });
    const rel = (x) => (Math.abs(x - s0) < 0.0005 ? 'no acerto' : x >= s0 ? ms(x - s0) + ' depois do acerto' : ms(s0 - x) + ' antes do acerto');
    const av = maisAvanco(ctx, alvo, lado, Math.max(0, s0 - 0.25 * T), Math.min(T, s0 + 0.25 * T));
    const perto = maisPertoNoTempo(ctx, k, lado, Math.max(0, s0 - 0.25 * T), Math.min(T, s0 + 0.25 * T));
    if (av && perto) out.push({ sev: 0, tipo: 'toque', lado, valor: { avanco: av.s, perto: perto.s, d: perto.d },
      texto: `${quem}: avança mais em ${num((av.s / T) * 100, 1)}% do clipe (${rel(av.s)}); passa mais perto do alvo em ${num((perto.s / T) * 100, 1)}% (${rel(perto.s)}), a ${num(perto.d)} m.` });
  }
  let soma = 0;
  for (const rj of comp.trilhas) {
    if (rj.bloco !== 'rajada' || !rj.ligado || !trilhaConhecida(rj)) continue;
    soma += rj.quantidade.valor;
    const quem = `Rajada ${rj.id}`, d = disparo(ctx, comp, rj);
    const foraDoClipe = !d.erro && (d.s < 0 || d.s > T);
    poe('rajada.dispara', d.erro || foraDoClipe ? 1 : 0, ev(d.s ?? null, { trilha: rj.id, ...(d.erro ? { erro: d.erro } : foraDoClipe ? { erro: 'dispara fora do clipe' } : {}) }));
    if (d.erro) { out.push({ sev: 2, tipo: 'rajada_erro', trilha: rj.id, texto: `${quem}: não dispara (${d.erro}).` }); continue; }
    if (d.s < 0 || d.s > T) out.push({ sev: 2, tipo: 'rajada_fora', trilha: rj.id, valor: d.s, texto: `${quem}: dispara fora do clipe (${num(d.s, 3)} s; o clipe tem ${num(T, 3)} s).` });
    if (ac) {
      // tempo real na velocidade do golpe: o disparo e o acerto andam com o clipe, a distância entre eles fica ÷ v
      const noClipe = d.s - ac.em.valor * T, at = paraReal(noClipe, golpeV);
      poe('rajada.atraso', Math.abs(at) * 1000, ev(d.s, { trilha: rj.id, atraso_ms: at * 1000, atraso_no_clipe_ms: noClipe * 1000, acerto_pct: ac.em.valor * 100 }));
      out.push({ sev: Math.abs(at) > L.atraso_max ? 1 : 0, tipo: 'atraso', trilha: rj.id, valor: at,
        texto: `${quem}: ${Math.abs(at) < 0.0005 ? 'dispara junto com o acerto' : `dispara ${ms(Math.abs(at))}${noReal} ${at > 0 ? 'depois' : 'antes'} do acerto`}.` });
    }
    const lados = d.lado ? [d.lado] : ['direita', 'esquerda'];
    const dl = lados.map((l) => lamina(ctx, l, d.s, 0)).filter(Boolean).map((La) => segDist(d.p, La.base, La.ponta));
    if (dl.length) poe('rajada.longe_da_lamina', Math.min(...dl), ev(d.s, { trilha: rj.id }));
    if (dl.length && Math.min(...dl) > L.ponto_longe_lamina) out.push({ sev: 1, tipo: 'longe_da_lamina', trilha: rj.id, valor: Math.min(...dl),
      texto: `${quem}: nasce a ${num(Math.min(...dl))} m da lâmina (no disparo).` });
    if (k) {
      const dd = distancia(d.p, k);
      poe('rajada.fora_do_alvo', dd, ev(d.s, { trilha: rj.id }));
      if (dd < -0.01) {
        const sai = saidaDoCorpo(d, rj, k), vida = rj.vida.valor;
        out.push({ sev: 0, tipo: 'dentro_do_alvo', trilha: rj.id, valor: { dentro: -dd, ...sai },
          texto: `${quem}: nasce ${num(-dd)} m dentro do corpo do alvo; ` + (sai.presas
            ? `${sai.presas} de ${sai.n} partículas não saem do corpo durante a vida (${ms(vida)}); as outras saem até ${ms(sai.max)}.`
            : `as partículas saem do corpo entre ${ms(sai.min)} e ${ms(sai.max)} (vida ${ms(vida)}).`) + ' O Burst do jogo também nasce dentro do monstro (alvo + 1,1 m) e sai em ~0,1 s.' });
      }
      else if (dd > L.fora_do_alvo) out.push({ sev: 1, tipo: 'fora_do_alvo', trilha: rj.id, valor: dd, texto: `${quem}: nasce a ${num(dd)} m da superfície do alvo.` });
    }
    // tempo real na velocidade do golpe: dispara em disparo ÷ v, vive "vida" segundos, o clipe acaba em T ÷ v
    const sobra = paraReal(d.s, golpeV) + rj.vida.valor - paraReal(T, golpeV);
    poe('rajada.sobra', Math.max(0, sobra), ev(d.s, { trilha: rj.id, vida_s: rj.vida.valor, vida_no_clipe_s: paraClipe(rj.vida.valor, golpeV), disparo_s: d.s }));
    poe('rajada.quantidade', rj.quantidade.valor, ev(d.s, { trilha: rj.id }));
    poe('rajada.tamanho_max', rj.tamanho_max.valor * Math.max(1, rj.tamanho_fim.valor), ev(d.s, { trilha: rj.id }));
    poe('rajada.tamanho_min', rj.tamanho_min.valor, ev(d.s, { trilha: rj.id }));
    if (sobra > 1e-6) out.push({ sev: 1, tipo: 'rajada_sobra', trilha: rj.id, valor: sobra,
      texto: `${quem}: ainda há partículas quando o clipe acaba (sobram ${num(sobra, 3)} s${golpeV === 1 ? '' : ' de tempo real'}); o próximo golpe, a ${textoDaVelocidade(golpeV)} e sem pausa, começaria aí.` });
    if (rj.quantidade.valor > L.particulas_max) out.push({ sev: 1, tipo: 'quantidade', trilha: rj.id, valor: rj.quantidade.valor, texto: `${quem}: ${rj.quantidade.valor} partículas (teto provisório ${L.particulas_max}).` });
    const maior = rj.tamanho_max.valor * Math.max(1, rj.tamanho_fim.valor);
    if (maior > L.tamanho_max) out.push({ sev: 1, tipo: 'tamanho', trilha: rj.id, valor: maior, texto: `${quem}: partícula de até ${num(maior)} m (mais de ${Math.round((L.tamanho_max / 1.8) * 100)}% da altura do herói).` });
    if (rj.tamanho_min.valor < L.tamanho_min) out.push({ sev: 1, tipo: 'tamanho', trilha: rj.id, valor: rj.tamanho_min.valor,
      texto: `${quem}: partícula de ${num(rj.tamanho_min.valor, 3)} m some na tela (menos de ${num(L.tamanho_min)} m).` });
  }
  if (comp.trilhas.some((t) => t.bloco === 'rajada' && t.ligado && trilhaConhecida(t))) poe('efeito.soma_particulas', soma, { quadro: null, pct: null, s: null, teto: MAX_DESENHO });
  if (soma > MAX_DESENHO) out.push({ sev: 1, tipo: 'teto_desenho', valor: soma,
    texto: `As rajadas ligadas somam ${soma} partículas; o desenho da bancada mostra no máximo ${MAX_DESENHO} ao mesmo tempo (o resto é cortado).` });
  return out;
}
/**
 * Quanto tempo cada partícula leva para sair do corpo do alvo (passo de 1/240 s, até a vida): { n, min, max (s), presas }.
 * presas: as que ainda estão dentro no fim da vida.
 */
export function saidaDoCorpo(disp, rj, k) {
  const nasc = nascimentos(rj, disp.dir), vida = rj.vida.valor, g = rj.gravidade.valor, passo = 1 / 240;
  let min = Infinity, max = 0, presas = 0;
  for (const q of nasc) {
    let t = null;
    for (let a = 0; a <= vida + 1e-9; a += passo) {
      const p = [disp.p[0] + q.d[0] * q.v * a, disp.p[1] + q.d[1] * q.v * a - 0.5 * g * a * a, disp.p[2] + q.d[2] * q.v * a];
      if (distancia(p, k) >= 0) { t = a; break; }
    }
    if (t === null) presas++; else { min = Math.min(min, t); max = Math.max(max, t); }
  }
  return { n: nasc.length, min: Number.isFinite(min) ? min : null, max, presas };
}
function segDist(q, a, b) {
  const ab = b.map((x, i) => x - a[i]), aq = q.map((x, i) => x - a[i]);
  const f = Math.max(0, Math.min(1, (aq[0] * ab[0] + aq[1] * ab[1] + aq[2] * ab[2]) / Math.max(1e-12, ab[0] ** 2 + ab[1] ** 2 + ab[2] ** 2)));
  return Math.hypot(q[0] - a[0] - ab[0] * f, q[1] - a[1] - ab[1] * f, q[2] - a[2] - ab[2] * f);
}
