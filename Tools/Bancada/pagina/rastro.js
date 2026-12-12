// Bancada de Animação: a GEOMETRIA do rastro da arma e o diagnóstico mínimo dos efeitos, em JavaScript puro.
//
// Tudo é função do tempo do clipe (determinístico): o rastro no instante t se calcula amostrando o clipe em passos fixos
// dentro de [t − persistência, t] ∩ janela, pelas contas de glb.js (sample → fk → âncora). Não usa o relógio da tela:
// dá o mesmo resultado tocando, quadro a quadro, para trás, em qualquer velocidade de reprodução, e no Node.
// A fita segue WeaponTrail.cs: uma amostra (base, ponta) por instante; cada uma apaga em "persistência" segundos com
// vida = 1 − idade/persistência e opacidade = vida² (a base com 25% da opacidade da ponta).
// A persistência é em segundos de TEMPO REAL (formato da composição; o keep do WeaponTrail): com o golpe a v× ela cobre
// persistência × v segundos do CLIPE (tempo.js). v é a "velocidade do golpe" do contexto (padrão 1: os números de sempre).

import { posicao, ESCALA } from './ancoras.js';
import { acerto, TIPOS_ANCORA, BLOCOS } from './composicao.js';
import { conferirVelocidade, velocidadeDe, paraClipe, paraReal, textoDaVelocidade } from './tempo.js';

export const PASSO = 1 / 120;          // s do clipe entre amostras (o jogo amostra a cada quadro da tela, ~1/60, e alisa)

export const LIMITES_EFEITO = {
  provisorio: true,
  ponta_lenta: 1.5,        // m/s do jogo (clipe a 1×): abaixo disto a ponta da lâmina está "quase parada"
  fracao_lenta: 0.30,      // amarelo se a ponta passa mais de 30% da janela do rastro quase parada
  // rodada 6: alvo e rajada (rajada.js)
  lamina_longe: 0.10,      // m: no acerto, a lâmina passa a mais que isto do corpo do alvo = "não chega" (amarelo; 0,5 m = vermelho)
  lamina_muito_longe: 0.5,
  atravessa_antes: 0.10,   // s: a lâmina entra no corpo do alvo mais que isto antes do acerto (amarelo)
  atraso_max: 0.05,        // s: rajada mais longe que isto do acerto (amarelo; 50 ms ≈ 1,5 quadro a 30 qps)
  ponto_longe_lamina: 0.30,// m: o ponto da rajada mais longe que isto da lâmina no disparo (amarelo)
  fora_do_alvo: 0.15,      // m: o ponto da rajada mais longe que isto da superfície do alvo (amarelo)
  particulas_max: 64,      // por rajada (amarelo): teto provisório de custo e de leitura
  tamanho_max: 0.27,       // m: partícula maior que 15% da altura do herói (1,8 m) (amarelo)
  tamanho_min: 0.01,       // m: partícula menor que isto some na tela (amarelo)
  // F2-E2: clarão (clarao.js); os dois têm par em perfis/efeito_ataque_fisico.json (clarao.sobra e clarao.apaga_de_repente)
  clarao_sobra_max: 0,     // s de tempo real: luz acesa mais que isto depois do fim do clipe (amarelo)
  clarao_fim_max: 0,       // energia: curva que termina acima disto = a luz some de um quadro para o outro (amarelo)
  // F2-E3: peça (peca.js); cada um tem par em perfis/efeito_ataque_fisico.json (peca.sobra, peca.atravessa_heroi, peca.salto_no_laco)
  peca_sobra_max: 0,       // s do clipe: peça ainda na tela mais que isto depois do fim do clipe (amarelo)
  peca_atravessa_max: 0,   // fração da vida: a peça entra no cilindro do herói mais que isto (amarelo)
  peca_salto_max: 0,       // curvas: mais que isto de curvas com "repetir" que dão salto no laço (amarelo)
  heroi_raio: 0.30,        // m: o raio do cilindro do herói na medida "atravessa o herói" (proposta)
  heroi_altura: 1.8,       // m: a altura desse cilindro (a do herói na escala do jogo)
  motivo: 'Propostos pela bancada (rodadas 5 e 6). Nenhum vem do jogo; ajustar quando o Diretor julgar os primeiros golpes.',
};

/**
 * Contexto de um clipe montado: { sk, clip, duracao, armas, velocidade, cache } (cache das poses por instante do clipe).
 * velocidade: a velocidade do golpe (tempo.js; padrão 1 = o clipe a 1×). Número que não é finito e maior que 0: erro.
 */
export function contexto(sk, clip, duracao, armas, velocidade) {
  return { sk, clip, duracao, armas, velocidade: conferirVelocidade(velocidade), cache: new Map() };
}
/** O mesmo clipe montado com outra velocidade do golpe (as poses por instante do clipe são as mesmas: o cache é o mesmo). */
export const naVelocidade = (ctx, velocidade) => ({ ...ctx, velocidade: conferirVelocidade(velocidade) });
/** A persistência da trilha em s do CLIPE na velocidade do golpe do contexto: persistência (s reais) × v. */
export const persistenciaNoClipe = (ctx, trilha) => paraClipe(trilha.persistencia.valor, velocidadeDe(ctx));
/** Pose (mundo das juntas) no instante s do clipe, com cache. */
export function poseEm(ctx, s) {
  const k = Math.round(s * 1e6);
  let w = ctx.cache.get(k);
  if (!w) {
    if (ctx.cache.size > 800) ctx.cache.clear();
    w = ctx.sk.fk(ctx.sk.sample(ctx.clip, Math.max(0, Math.min(ctx.duracao, s))));
    ctx.cache.set(k, w);
  }
  return w;
}
const pontoEm = (ctx, comp, id, s) => {
  const a = comp.ancoras.find((x) => x.id === id);
  return a ? posicao(a, ctx.sk, poseEm(ctx, s), ctx.armas, comp.alvo).p : null;
};

/**
 * Os instantes amostrados da trilha em t (s do clipe): grade fixa k·PASSO dentro de [a, b], mais as duas pontas, com
 * a = max(t − persistência × v, início·T) e b = min(t, fim·T); v = a velocidade do golpe do contexto.
 */
export function instantes(ctx, trilha, t) {
  const T = ctx.duracao;
  const ini = Math.max(0, trilha.inicio.valor * T), fim = Math.min(T, trilha.fim.valor * T);
  const a = Math.max(t - persistenciaNoClipe(ctx, trilha), ini), b = Math.min(t, fim);
  if (!(b > a)) return [];
  const out = [a];
  for (let k = Math.floor(a / PASSO) + 1; k * PASSO < b - 1e-9; k++) if (k * PASSO > a + 1e-9) out.push(k * PASSO);
  out.push(b);
  return out;
}

/**
 * A fita de uma trilha no instante t (s do clipe): { id, pontos: [{ s, base, ponta, vida, alfa }] } em espaço do modelo.
 * vida = 1 − (t − s) ÷ (persistência × v), presa a 0–1: (t − s) ÷ v é a idade da amostra em tempo real.
 * Menos de 2 pontos = nada na tela.
 */
export function fita(ctx, comp, trilha, t) {
  const keep = persistenciaNoClipe(ctx, trilha);
  const pontos = [];
  for (const s of instantes(ctx, trilha, t)) {
    const base = pontoEm(ctx, comp, trilha.de, s), ponta = pontoEm(ctx, comp, trilha.ate, s);
    if (!base || !ponta) return { id: trilha.id, pontos: [], erro: 'âncora que não resolve' };
    const vida = Math.max(0, Math.min(1, 1 - (t - s) / keep));
    pontos.push({ s, base, ponta, vida, alfa: vida * vida });
  }
  return { id: trilha.id, pontos };
}
/** Todas as fitas ligadas no instante t. */
export const fitas = (ctx, comp, t) => comp.trilhas.filter((tr) => tr.ligado && tr.bloco === 'rastro').map((tr) => fita(ctx, comp, tr, t));

// ==== diagnóstico mínimo ===================================================================================================
/**
 * Avisos da composição neste clipe montado: [{ sev (0 informação, 1 amarelo, 2 vermelho), tipo, trilha, texto, valor }].
 * Âncora que não resolve; janela fora do clipe ou invertida; acerto fora da janela; ponta da lâmina quase parada dentro
 * da janela; rastro que ainda some depois do fim do clipe.
 * med (rodada 8, opcional): uma lista que recebe as MEDIDAS cruas, dentro ou fora, para o registro de avaliação
 * (efeitos_registro.js): [{ metrica, valor, evidencia }]. Os textos (out) não mudam; nada a mais é calculado.
 */
export function diagnosticar(ctx, comp, med = null) {
  const out = [], L = LIMITES_EFEITO, T = ctx.duracao, golpeV = velocidadeDe(ctx);
  const poe = (metrica, valor, evidencia) => { if (med) med.push({ metrica, valor, evidencia, velocidade: golpeV }); };
  const naoResolvem = [];
  const w0 = poseEm(ctx, 0);
  const usadas = new Set(comp.trilhas.filter((t) => BLOCOS.includes(t.bloco) && t.ligado).flatMap((t) => (t.bloco === 'rastro' ? [t.de, t.ate] : [t.onde?.ancora])));
  const padrao = new Set();
  for (const a of comp.ancoras) {
    if (!TIPOS_ANCORA.includes(a.tipo)) {
      if (usadas.has(a.id)) { naoResolvem.push(a.id); out.push({ sev: 2, tipo: 'ancora', ancora: a.id, texto: `Âncora ${a.id} é de um tipo que esta bancada não conhece (${a.tipo}) e um efeito depende dela.` }); }
      continue;      // tipo desconhecido: conservado, avisado em avisosDoFormato
    }
    const r = posicao(a, ctx.sk, w0, ctx.armas, comp.alvo);
    if (!r.p) { naoResolvem.push(a.id); out.push({ sev: 2, tipo: 'ancora', ancora: a.id, texto: `Âncora ${a.id} não resolve: ${r.erro}.` }); }
    else if (a.tipo === 'arma' && ctx.armas?.[a.arma]?.eixo?.padrao && !padrao.has(a.arma)) {
      padrao.add(a.arma);
      out.push({ sev: 1, tipo: 'lamina_padrao', ancora: a.id, texto: `A arma da mão ${a.arma} não tem malha: a lâmina caiu no padrão do jogo (BladeAxis: de 0,1 a 1,0 no eixo da arma). As âncoras dela não são da arma de verdade.` });
    }
  }
  poe('efeito.ancoras_resolvem', naoResolvem.length, { quadro: 0, pct: 0, s: 0, ancoras: naoResolvem });
  if (padrao.size) poe('efeito.lamina_da_arma', padrao.size, { quadro: 0, pct: 0, s: 0, armas: [...padrao] });
  else if (comp.ancoras.some((a) => a.tipo === 'arma')) poe('efeito.lamina_da_arma', 0, { quadro: 0, pct: 0, s: 0, armas: [] });
  const ac = acerto(comp);
  for (const tr of comp.trilhas) {
    if (!tr.ligado || tr.bloco !== 'rastro') continue;
    const ini = tr.inicio.valor, fim = tr.fim.valor, keep = tr.persistencia.valor;
    const quem = `Rastro ${tr.id}`, evJ = { trilha: tr.id, quadro: null, pct: ini * 100, s: ini * T, ate_pct: fim * 100 };
    const fora = ini < 0 || fim > 1 || ini > 1 || fim < 0;
    if (fora) out.push({ sev: 2, tipo: 'janela_fora', trilha: tr.id, texto: `${quem}: janela fora do clipe (${pc(ini)} a ${pc(fim)}).` });
    poe('efeito.janela_no_clipe', (fora ? 1 : 0) + (fim > ini ? 0 : 1), evJ);
    if (!(fim > ini)) { out.push({ sev: 2, tipo: 'janela_invertida', trilha: tr.id, texto: `${quem}: janela invertida ou vazia (${pc(ini)} a ${pc(fim)}).` }); continue; }
    if (ac && (ac.em.valor < ini || ac.em.valor > fim))
      out.push({ sev: 1, tipo: 'acerto_fora', trilha: tr.id, texto: `${quem}: o acerto (${pc(ac.em.valor)}) cai fora da janela do rastro (${pc(ini)} a ${pc(fim)}).` });
    if (ac) poe('rastro.acerto_na_janela', Math.max(0, ini - ac.em.valor, ac.em.valor - fim) * 100, { ...evJ, quadro: null, pct: ac.em.valor * 100, s: ac.em.valor * T, janela_pct: [ini * 100, fim * 100] });
    // velocidade da ponta dentro da janela
    const a = Math.max(0, ini * T), b = Math.min(T, fim * T);
    const ss = [];
    for (let s = a; s < b - 1e-9; s += PASSO) ss.push(s);
    ss.push(b);
    let lento = 0, ruins = [];
    const vel = [];
    let antes = pontoEm(ctx, comp, tr.ate, ss[0]);
    for (let i = 1; i < ss.length && antes; i++) {
      const p = pontoEm(ctx, comp, tr.ate, ss[i]);
      if (!p) break;
      const dt = ss[i] - ss[i - 1];
      const v = (Math.hypot(p[0] - antes[0], p[1] - antes[1], p[2] - antes[2]) * ESCALA) / dt;
      vel.push(v);
      if (v < L.ponta_lenta) { lento += dt; ruins.push((ss[i - 1] + ss[i]) / 2 / T); }
      antes = p;
    }
    if (vel.length) {
      const ord = [...vel].sort((x, y) => x - y);
      const frac = lento / Math.max(1e-9, b - a);
      const trechos = juntar(ruins, (PASSO * 1.5) / T).map(([x, y]) => `${pc(x)}–${pc(y)}`).join(', ');
      const r0 = ruins.length ? ruins[0] * T : null;
      poe('rastro.ponta_lenta', frac * 100, { trilha: tr.id, quadro: null, pct: r0 === null ? null : (r0 / T) * 100, s: r0,
        trechos_pct: juntar(ruins, (PASSO * 1.5) / T).map(([x, y]) => [x * 100, y * 100]), ponta_ms: { min: ord[0], mediana: ord[ord.length >> 1], max: ord[ord.length - 1] }, limiar_ms: L.ponta_lenta, janela_pct: [ini * 100, fim * 100] });
      out.push({
        sev: frac > L.fracao_lenta ? 1 : 0, tipo: 'ponta_lenta', trilha: tr.id, valor: { min: ord[0], mediana: ord[ord.length >> 1], max: ord[ord.length - 1], fracao_lenta: frac },
        texto: `${quem}: ponta da lâmina na janela a ${num(ord[0])}–${num(ord[ord.length - 1])} m/s (mediana ${num(ord[ord.length >> 1])}); ` +
          (lento > 0 ? `quase parada (< ${num(L.ponta_lenta)} m/s) em ${Math.round(frac * 100)}% da janela (${trechos}).` : 'nunca quase parada.'),
      });
    }
    // tempo real na velocidade do golpe: a janela fecha em fim·T ÷ v, a fita some persistência depois, o clipe acaba em T ÷ v
    const sobra = paraReal(fim * T, golpeV) + keep - paraReal(T, golpeV);
    poe('rastro.sobra', Math.max(0, sobra), { trilha: tr.id, quadro: null, pct: Math.min(100, fim * 100), s: Math.min(T, fim * T), persistencia_s: keep, persistencia_no_clipe_s: paraClipe(keep, golpeV) });
    if (sobra > 1e-6) out.push({ sev: 1, tipo: 'sobra', trilha: tr.id, valor: sobra,
      texto: `${quem}: ainda está sumindo quando o clipe acaba (sobram ${num(sobra, 3)} s${golpeV === 1 ? '' : ` de tempo real, com o golpe a ${textoDaVelocidade(golpeV)}`}).` });
  }
  return out;
}
const pc = (f) => `${Math.round(f * 1000) / 10}%`.replace('.', ',');
const num = (x, d = 1) => x.toFixed(d).replace('.', ',');
function juntar(fs, gap) {
  const out = [];
  for (const f of fs) { const u = out[out.length - 1]; if (u && f - u[1] <= gap) u[1] = f; else out.push([f, f]); }
  return out;
}
