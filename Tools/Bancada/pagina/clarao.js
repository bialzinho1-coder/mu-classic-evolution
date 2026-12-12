// Bancada de Animação: o CLARÃO (F2-E2), em JavaScript puro (navegador e Node). Só conta e diagnóstico: sem tela, sem
// three.js, sem arquivo. O clarão desta entrega é SÓ A LUZ (no jogo, um OmniLight3D sem sombra: cor, alcance e a energia
// no tempo); a esfera que brilha do "halo" é peça (F2-E3) e o brilho de tela é opção de gráficos.
//
// Disparo único num instante e num ponto, como a rajada (rajada.js):
//   instante  preso a um evento (o acerto) com atraso_s (s do clipe a 1×: anda com o golpe), ou solto ("em", fração do clipe)
//   ponto     a âncora NO INSTANTE DO DISPARO; depois a luz fica parada no mundo (não segue o herói)
//   energia   uma CURVA (curvas.js) em s de TEMPO REAL desde o disparo: não anda com a velocidade do golpe
// TEMPO (tempo.js), com v = a velocidade do golpe (padrão 1):
//   disparo (s do clipe) = acerto × duração + atraso_s      ou      em × duração
//   idade (s reais)      = (t − disparo) ÷ v
//   aceso                = 0 ≤ idade ≤ t da última chave
//   energia              = curva(chaves, idade) quando aceso; 0 quando não
//   fim (s do clipe)     = disparo + t da última chave × v
// O adaptador do jogo repete a conta em CompositionMath.cs (FlashLit, FlashEnergy, FlashEnd, reusando Age e BurstEnd) e
// o teste em C# confere os dois pelo grupo "clarao" de Tools/Efeitos/TesteComposicao/esperado.json.
// Unidades: m do jogo, eixos da composição (+X frente do herói, +Y alto, +Z direita).

import { curva, duracaoDaCurva, maximoDaCurva, valorFinal } from './curvas.js';
import { conferirVelocidade, paraReal, paraClipe, velocidadeDe, textoDaVelocidade } from './tempo.js';
import { posicao, ESCALA } from './ancoras.js';
import { poseEm, LIMITES_EFEITO } from './rastro.js';
import { instante, alvoLigado } from './rajada.js';
import { acerto, trilhaConhecida } from './composicao.js';

// ==== a conta pura (só números) ============================================================================================
/** O instante do disparo, em s do clipe: em × duração, ou acerto × duração + atraso_s (a regra da rajada). */
export const instanteDoDisparo = ({ acerto: ac, duracao, atraso_s, em }) => (em === undefined || em === null ? ac * duracao + atraso_s : em * duracao);
/** A idade do clarão em t (s do clipe), em s de tempo real: (t − disparo) ÷ v. */
export const idadeReal = (t, disparoS, velocidade) => paraReal(t - disparoS, conferirVelocidade(velocidade));
/** Aceso em t? 0 ≤ idade ≤ t da última chave (a ponta do fim conta). */
export function aceso(chaves, disparoS, t, velocidade) {
  const idade = idadeReal(t, disparoS, velocidade);
  return idade >= 0 && idade <= duracaoDaCurva(chaves);
}
/** A energia da luz em t (s do clipe): a curva na idade real quando aceso, 0 quando não. */
export const energiaEm = (chaves, disparoS, t, velocidade) => (aceso(chaves, disparoS, t, velocidade) ? curva(chaves, idadeReal(t, disparoS, velocidade)) : 0);
/** O s do clipe em que o clarão acaba: disparo + t da última chave × v. */
export const fimDoClarao = (chaves, disparoS, velocidade) => disparoS + paraClipe(duracaoDaCurva(chaves), conferirVelocidade(velocidade));
/**
 * Tudo de uma vez, só com números (é o caso do grupo "clarao" do esperado.json do adaptador):
 * { acerto, duracao, atraso_s | em, chaves, velocidade_do_golpe, t } → { disparo_s, idade_s, aceso, energia, fim_s }.
 */
export function clarao({ acerto: ac, duracao, atraso_s, em, chaves, velocidade_do_golpe = 1, t }) {
  const d = instanteDoDisparo({ acerto: ac, duracao, atraso_s, em });
  return { disparo_s: d, idade_s: idadeReal(t, d, velocidade_do_golpe), aceso: aceso(chaves, d, t, velocidade_do_golpe),
    energia: energiaEm(chaves, d, t, velocidade_do_golpe), fim_s: fimDoClarao(chaves, d, velocidade_do_golpe) };
}

// ==== na composição montada (contexto de rastro.js) ========================================================================
/** As chaves da curva de energia de uma trilha "clarao". */
export const chavesDoClarao = (tr) => tr.energia.valor.chaves;
/** Os clarões que esta bancada desenha: ligados, de forma conhecida (sem forma reservada: a reservada é conservada no arquivo e ainda não desenhada). */
export const claroesLigados = (comp) => comp.trilhas.filter((t) => t.bloco === 'clarao' && t.ligado && trilhaConhecida(t));
const hexRgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16) / 255);

/**
 * Onde e quando o clarão dispara: { s (s do clipe), p (m do jogo, o ponto da âncora no disparo), velocidade (a do golpe
 * no contexto), erro? }. Âncora no alvo pede o alvo ligado, como na rajada.
 */
export function disparoDoClarao(ctx, comp, tr) {
  const s = instante(comp, tr, ctx.duracao);
  if (s === null) return { erro: `o evento ${tr.quando.evento} não existe` };
  const a = comp.ancoras.find((x) => x.id === tr.onde.ancora);
  if (a?.tipo === 'alvo' && comp.alvo?.tipo === 'boneco' && !alvoLigado(comp)) return { s, erro: `a âncora ${a.id} está no alvo: pede o alvo ligado` };
  const r = a ? posicao(a, ctx.sk, poseEm(ctx, s), ctx.armas, comp.alvo) : { p: null, erro: 'âncora que não existe' };
  if (!r.p) return { s, erro: r.erro };
  return { s, p: r.p.map((x) => x * ESCALA), velocidade: velocidadeDe(ctx) };
}

/**
 * O clarão no instante t (s do clipe): { aceso, energia, idade_s, p, alcance (m do jogo), cor [r, g, b] }; null se não
 * dispara. velocidade: a do golpe (padrão: a do disparo).
 */
export function claraoEm(disp, tr, t, velocidade = disp?.velocidade) {
  if (!disp || disp.erro) return null;
  const chaves = chavesDoClarao(tr);
  return { aceso: aceso(chaves, disp.s, t, velocidade), energia: energiaEm(chaves, disp.s, t, velocidade), idade_s: idadeReal(t, disp.s, velocidade),
    p: disp.p, alcance: tr.alcance.valor, cor: hexRgb(tr.cor.valor) };
}

// ==== diagnóstico ==========================================================================================================
const num = (x, d = 2) => x.toFixed(d).replace('.', ',');
const ms = (s) => `${Math.round(s * 1000)} ms`;
/** Como num, mas sem arredondar para zero um valor pequeno que passou do limite (0,0000005 não vira "0,000"). */
const pequeno = (x, d = 2) => (x !== 0 && Math.abs(x) < 0.5 * 10 ** -d ? x.toExponential(1).replace('.', ',') : num(x, d));
/**
 * Avisos dos clarões: [{ sev, tipo, trilha, texto, valor }]. Não dispara (vermelho: é o contrato); longe do acerto; luz
 * ainda acesa quando o clipe acaba; curva que termina com energia (a luz some de repente). O resto é informação.
 * med (opcional): recebe as medidas cruas, dentro ou fora (efeitos_registro.js). Tempos em s de TEMPO REAL na velocidade
 * do golpe do contexto, como a rajada: disparo ÷ v, clipe ÷ v; a duração da curva já é tempo real.
 * Os limites do texto são os de LIMITES_EFEITO (rastro.js): atraso_max (a mesma proposta da rajada), clarao_sobra_max e
 * clarao_fim_max; o teste validar_f2e0.mjs (parte C) amarra cada um ao número do perfil.
 * O registro compara com perfis/efeito_ataque_fisico.json (esperado e tolerância de lá).
 */
export function diagnosticarClaroes(ctx, comp, med = null) {
  const out = [], L = LIMITES_EFEITO, T = ctx.duracao, golpeV = velocidadeDe(ctx);
  const poe = (metrica, valor, evidencia) => { if (med) med.push({ metrica, valor, evidencia, velocidade: golpeV }); };
  const noReal = golpeV === 1 ? '' : ` de tempo real, com o golpe a ${textoDaVelocidade(golpeV)}`;
  const ev = (s, extra) => ({ quadro: null, pct: s === null ? null : (s / T) * 100, s, ...extra });
  const ac = acerto(comp);
  for (const tr of claroesLigados(comp)) {
    const quem = `Clarão ${tr.id}`, d = disparoDoClarao(ctx, comp, tr), chaves = chavesDoClarao(tr);
    const foraDoClipe = !d.erro && (d.s < 0 || d.s > T);
    poe('clarao.dispara', d.erro || foraDoClipe ? 1 : 0, ev(d.s ?? null, { trilha: tr.id, ...(d.erro ? { erro: d.erro } : foraDoClipe ? { erro: 'dispara fora do clipe' } : {}) }));
    if (d.erro) { out.push({ sev: 2, tipo: 'clarao_erro', trilha: tr.id, texto: `${quem}: não acende (${d.erro}).` }); continue; }
    if (foraDoClipe) out.push({ sev: 2, tipo: 'clarao_fora', trilha: tr.id, valor: d.s, texto: `${quem}: acende fora do clipe (${num(d.s, 3)} s; o clipe tem ${num(T, 3)} s).` });
    const dura = duracaoDaCurva(chaves), max = maximoDaCurva(chaves), fim = valorFinal(chaves);
    if (ac) {
      const noClipe = d.s - ac.em.valor * T, at = paraReal(noClipe, golpeV);
      poe('clarao.atraso', Math.abs(at) * 1000, ev(d.s, { trilha: tr.id, atraso_ms: at * 1000, atraso_no_clipe_ms: noClipe * 1000, acerto_pct: ac.em.valor * 100 }));
      out.push({ sev: Math.abs(at) > L.atraso_max ? 1 : 0, tipo: 'clarao_atraso', trilha: tr.id, valor: at,
        texto: `${quem}: ${Math.abs(at) < 0.0005 ? 'acende junto com o acerto' : `acende ${ms(Math.abs(at))}${noReal} ${at > 0 ? 'depois' : 'antes'} do acerto`}.` });
    }
    // tempo real na velocidade do golpe: acende em disparo ÷ v, dura "dura" segundos, o clipe acaba em T ÷ v
    const sobra = paraReal(d.s, golpeV) + dura - paraReal(T, golpeV);
    poe('clarao.sobra', Math.max(0, sobra), ev(d.s, { trilha: tr.id, duracao_s: dura, duracao_no_clipe_s: paraClipe(dura, golpeV), disparo_s: d.s }));
    if (sobra > L.clarao_sobra_max) out.push({ sev: 1, tipo: 'clarao_sobra', trilha: tr.id, valor: sobra,
      texto: `${quem}: a luz ainda está acesa quando o clipe acaba (sobram ${pequeno(sobra, 3)} s${golpeV === 1 ? '' : ' de tempo real'}); o próximo golpe, a ${textoDaVelocidade(golpeV)} e sem pausa, começaria aí.` });
    poe('clarao.apaga_de_repente', fim, ev(d.s, { trilha: tr.id, ultima_chave_s: dura }));
    if (fim > L.clarao_fim_max) out.push({ sev: 1, tipo: 'clarao_apaga_de_repente', trilha: tr.id, valor: fim,
      texto: `${quem}: a curva termina com energia ${pequeno(fim)} (a luz some de um quadro para o outro; para apagar aos poucos a última chave tem de valer 0).` });
    poe('clarao.energia_max', max, ev(d.s, { trilha: tr.id }));
    poe('clarao.duracao_s', dura, ev(d.s, { trilha: tr.id }));
    out.push({ sev: 0, tipo: 'clarao_info', trilha: tr.id, valor: { disparo_s: d.s, duracao_s: dura, energia_max: max },
      texto: `${quem}: acende em ${num((d.s / T) * 100, 1)}% do clipe, dura ${num(dura)} s de tempo real, energia até ${num(max)}, alcance ${num(tr.alcance.valor, 1)} m, parado no ponto do disparo. No jogo a luz só existe nas qualidades Alto e Ultra.` });
  }
  return out;
}
