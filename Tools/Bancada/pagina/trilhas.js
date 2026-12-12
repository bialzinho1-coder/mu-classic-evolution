// Bancada de Animação: a COMPOSIÇÃO DE EFEITOS na página (painel, trilhas na linha do tempo, salvar e abrir, avisos).
//
// As contas são de composicao.js (formato), ancoras.js, rastro.js, alvo.js e rajada.js; o desenho é de vfx.js e os
// editores do painel de editores.js. Sem composição ativa (e com as âncoras desligadas) nada disto calcula por quadro.
// Tudo segue o relógio da bancada (E.t): tocando, quadro a quadro, para trás e em qualquer velocidade de reprodução o
// rastro e as partículas são os mesmos, porque são função do tempo do clipe.
// A VELOCIDADE DO GOLPE (tempo.js; campo "Velocidade do golpe" do painel, comando velocidadeDoGolpe) é outra coisa: é a
// velocidade em que o JOGO tocaria o clipe. Ela muda as contas (persistência, vida e atraso valem em tempo real), não a
// reprodução da bancada, que segue no tempo do clipe com a lente de sempre.

import * as C from './composicao.js';
import * as Ed from './editores.js';
import { armasDaMontagem, eixoDoArquivo, resolver, ESCALA } from './ancoras.js';
import { contexto, naVelocidade, poseEm, fitas, LIMITES_EFEITO } from './rastro.js';
import { VELOCIDADE_PADRAO, erroDeVelocidade, paraClipe, faixaDoJogo, foraDaFaixa, textoDaVelocidade } from './tempo.js';
import { disparo, nascimentos, particulas, toques, instante, CORTE } from './rajada.js';
import { medirEfeitos } from './efeitos_registro.js';
import { criarDesenhoVfx } from './vfx.js';
import { disparoDoClarao, claraoEm, chavesDoClarao } from './clarao.js';
import { duracaoDaCurva } from './curvas.js';
import { prepararPeca, pecaEm, parametrosDa } from './peca.js';

const $ = (id) => document.getElementById(id);
const esc = Ed.esc;
const copia = (o) => JSON.parse(JSON.stringify(o));
const eixoArq = new WeakMap();

/**
 * A: { THREE, camera, canvas, heroi, redesenha, estado() -> { h, indice, m, atual, ids, duracao, n, t, quadro, armadura, modelo },
 *      eixos() -> { res -> eixo }, irParaFracao(f), aplicarComposicao(obj) -> Promise<{ok, erro}> }
 */
export function criarEfeitos(A) {
  const vfx = criarDesenhoVfx(A.THREE, A.heroi);
  const S = { comp: null, regra: null, ctx: null, armas: null, ancoras: false, diag: [], medEf: null, versao: 0, desenhado: '', disp: null, dispVersao: -1, velocidade: VELOCIDADE_PADRAO };
  /** a regra de quando o jogo liga rastro, como o servidor a leu (índice); null se o índice não a traz */
  const regraDoJogo = () => A.estado().indice?.rastro_no_jogo ?? null;
  /** o jogo liga hoje este rastro? calculado (composicao.js rastroNoJogoHoje); null se não dá para saber a mão */
  const noJogo = (t) => { const lado = C.ladoDoRastro(S.comp, t); return lado ? C.rastroNoJogoHoje(regraDoJogo(), { clipe: S.comp.clipe, nome: S.comp.nome_no_jogo, lado }) : null; };

  // ---- contexto do clipe montado ----------------------------------------------------------------------------------------
  function armasAgora(e) {
    if (!eixoArq.has(e.h)) eixoArq.set(e.h, eixoDoArquivo(e.h));
    return armasDaMontagem(e.indice, e.m, e.h, A.eixos(), eixoArq.get(e.h));
  }
  function aoMontar() {
    const e = A.estado();
    if (!e.atual || !e.h.clipes[e.atual.clipe]) { S.ctx = null; S.regra = null; return mudou(true); }
    S.armas = armasAgora(e);
    S.ctx = contexto(e.h.sk, e.h.clipes[e.atual.clipe], e.duracao, S.armas, S.velocidade);
    S.ctxClipe = e.atual.clipe;
    const regra = C.regraDe(e.indice, e.m, e.atual, e.ids, { direita: !!S.armas.direita, esquerda: !!S.armas.esquerda }, e.armadura);
    regra.toques = toques(S.ctx, C.composicaoPadrao(regra));      // quando cada lâmina avança mais (atraso proposto da 2ª)
    S.regra = C.composicaoPadrao(regra);
    mudou(true);
    mostraVelocidade();
  }
  const ativo = () => !!(S.comp && S.ctx && S.ctxClipe === S.comp.clipe && A.estado().atual?.clipe === S.comp.clipe);

  // ---- mudanças ---------------------------------------------------------------------------------------------------------
  function mudou(estrutura = false) {
    S.versao++;
    S.diag = calcDiag();
    if (estrutura) montaPainel(); else atualizaCampos();
    montaTrilhas();
    montaAvisos();
    A.redesenha();
    if (A.aoMudar) A.aoMudar();          // as medidas do golpe (rodada 7) refazem só se o alvo ou o clipe mudou
  }
  function calcDiag() {
    S.medEf = null;
    if (!S.comp) return [];
    const e = A.estado();
    if (!S.ctx || e.atual?.clipe !== S.comp.clipe) return [{ sev: 1, tipo: 'outro_clipe', texto: `A composição ${S.comp.nome} é do clipe ${S.comp.clipe}; o que está na tela é ${e.atual?.clipe || '–'}. Nada é desenhado.` }];
    // rodada 8: a mesma passada dá os textos (iguais aos de antes) e as medidas cruas do registro de avaliação
    const m = medirEfeitos(S.ctx, S.comp, { rastroNoJogo: regraDoJogo() });
    S.medEf = m.medidas;
    const d = m.avisos;
    const fora = foraDaFaixa(S.velocidade, faixaDoJogo(e.indice));
    if (fora) d.unshift({ sev: 1, tipo: 'velocidade_fora_da_faixa', valor: S.velocidade, texto: fora[0].toUpperCase() + fora.slice(1) + '.' });
    for (const t of C.avisosDoFormato(S.comp)) d.unshift({ sev: 1, tipo: 'formato', texto: t[0].toUpperCase() + t.slice(1) + '.' });
    for (const l of ['direita', 'esquerda']) if ((S.comp.armas[l] ?? null) !== (e.ids[l] ?? null))
      d.unshift({ sev: 1, tipo: 'armas', texto: `Arma da ${l}: a composição pede ${S.comp.armas[l] ?? 'nada'}, está montada ${e.ids[l] ?? 'nada'}.` });
    return d;
  }
  function manual(o, valor) { o.valor = valor; o.origem = 'manual'; delete o.ciclo; }
  const rastros = () => S.comp.trilhas.filter((t) => t.bloco === 'rastro');      // os blocos desconhecidos não se desenham
  const rajadas = () => S.comp.trilhas.filter((t) => t.bloco === 'rajada' && C.trilhaConhecida(t));   // valor desconhecido: conservada
  const claroes = () => S.comp.trilhas.filter((t) => t.bloco === 'clarao' && C.trilhaConhecida(t));   // forma reservada: conservada, não desenhada
  const pecas = () => S.comp.trilhas.filter((t) => t.bloco === 'peca' && C.trilhaConhecida(t));       // F2-E3; valor desconhecido: conservada
  const trilha = (id) => S.comp.trilhas.find((t) => t.id === id);
  /**
   * O padrão da composição ativa: o do clipe na tela (S.regra) ou, se a composição diz a habilidade, o rastro que o jogo
   * liga nela (composicao.js habilidadeDe: tabela lida do jogo). Sem a tabela, ou com habilidade que ela não tem: S.regra.
   */
  function regraDaComp() {
    if (!S.comp || S.comp.habilidade === undefined || !S.regra) return S.regra;
    try {
      const e = A.estado();
      return C.composicaoPadrao(C.regraDe(e.indice, e.m, e.atual, e.ids, { direita: !!S.armas.direita, esquerda: !!S.armas.esquerda }, e.armadura, S.comp.habilidade));
    } catch { return S.regra; }
  }
  /** os disparos das rajadas (ponto, direção, nascimentos), refeitos só quando a composição muda */
  function disparos() {
    if (S.dispVersao !== S.versao) {
      S.disp = new Map();
      for (const rj of rajadas()) {
        const d = disparo(S.ctx, S.comp, rj);
        S.disp.set(rj.id, { d, nasc: d.erro ? [] : nascimentos(rj, d.dir) });
      }
      for (const cl of claroes()) S.disp.set(cl.id, { d: disparoDoClarao(S.ctx, S.comp, cl) });
      for (const pc of pecas()) S.disp.set(pc.id, { d: prepararPeca(S.ctx, S.comp, pc) });
      S.dispVersao = S.versao;
    }
    return S.disp;
  }
  function particulasEm(t) {
    const out = [], D = disparos();
    for (const rj of rajadas()) if (rj.ligado) { const x = D.get(rj.id); if (x) out.push(...particulas(x.d, rj, t, x.nasc)); }
    return out;
  }
  /** os clarões ligados no instante t: { p, alcance, cor, energia, aceso } (clarao.js claraoEm) */
  function claroesEm(t) {
    const D = disparos();
    return claroes().filter((cl) => cl.ligado).map((cl) => claraoEm(D.get(cl.id)?.d, cl, t)).filter(Boolean);
  }
  /** as peças ligadas e VISÍVEIS no instante t, prontas para o desenho (vfx_pecas.js poe); a conta é de peca.js pecaEm */
  function pecasEm(t) {
    const D = disparos(), out = [];
    for (const pc of pecas()) {
      const d = D.get(pc.id)?.d, x = pc.ligado && d ? pecaEm(S.ctx, S.comp, pc, d, t) : null;
      if (!x || !x.visivel) continue;
      out.push({ id: pc.id, material: d.material, origem: x.origem, colunas: x.colunas, opacidade: x.opacidade, tint: x.tint, revelar: x.revelar,
        ...(d.arma ? { arma: { objeto: A.objetoDaArma ? A.objetoDaArma(d.arma.lado) : null } } : { catalogo: { nome: d.catalogo.entrada.nome, par: d.catalogo.par } }) });
    }
    return out;
  }
  /** o padrão desta trilha é todo "regra" (o jogo faz hoje) ou tem "proposta"? */
  function rotuloVolta(id) {
    const r = regraDaComp()?.trilhas.find((t) => t.id === id);
    const todosRegra = r && ['inicio', 'fim', 'persistencia', 'cor', 'opacidade', 'forca'].every((k) => r[k].origem === 'regra');
    return todosRegra ? '↺ voltar para a regra' : '↺ voltar para o padrão';
  }

  // ---- desenho (antes de cada quadro da tela) ------------------------------------------------------------------------------
  const rotulos = $('ef-rotulos');
  function antesDeDesenhar() {
    const e = A.estado();
    const mostrarFitas = ativo();
    const fonteAnc = S.ancoras ? (S.comp || S.regra) : null;
    if (!mostrarFitas && !(fonteAnc && S.ctx)) { if (S.desenhado) { vfx.esconder(); rotulos.innerHTML = ''; S.desenhado = ''; } return; }
    const chave = `${S.versao}|${e.modelo}|${e.t.toFixed(6)}|${S.ancoras}`;
    if (chave === S.desenhado) { if (fonteAnc) poeRotulos(); return; }
    S.desenhado = chave;
    if (mostrarFitas) {
      vfx.poeFitas(fitas(S.ctx, S.comp, e.t), (id) => S.comp.trilhas.find((t) => t.id === id));
      vfx.poeAlvo(S.comp.alvo, ESCALA);
      vfx.poeParticulas(particulasEm(e.t), ESCALA);
      vfx.poeClaroes(claroesEm(e.t), ESCALA);
      vfx.poePecas(pecasEm(e.t), ESCALA);
    } else { vfx.poeFitas([], () => null); vfx.poeAlvo(null); vfx.poeParticulas([], ESCALA); vfx.poeClaroes([], ESCALA); vfx.poePecas([], ESCALA); }
    if (fonteAnc && S.ctx) {
      const r = resolver(fonteAnc, S.ctx.sk, poseEm(S.ctx, e.t), S.armas);
      S.ancPos = Object.entries(r).map(([id, x]) => ({ id, p: x.p, erro: x.erro }));
      vfx.poeAncoras(S.ancPos);
      poeRotulos();
    } else { vfx.poeAncoras(null); rotulos.innerHTML = ''; S.ancPos = null; }
  }
  function poeRotulos() {
    if (!S.ancPos) return;
    const w = A.canvas.clientWidth, h = A.canvas.clientHeight;
    vfx.grupo.updateMatrixWorld(true);
    rotulos.innerHTML = S.ancPos.filter((a) => a.p).map((a) => {
      const s = vfx.naTela(a.p, A.camera, w, h);
      return s ? `<span style="left:${s[0] + 7}px;top:${s[1] - 7}px">${esc(a.id)}</span>` : '';
    }).join('');
  }

  // ---- linha do tempo: uma linha por trilha + o acerto ------------------------------------------------------------------
  const caixa = $('trilhas');
  const xDe = (f) => { const n = Math.max(2, A.estado().n); return ((f * (n - 1) + 0.5) / n) * 100; };
  const fDe = (px, largura) => { const n = Math.max(2, A.estado().n); return Math.round((((px / largura) * n - 0.5) / (n - 1)) * 1000) / 1000; };
  function montaTrilhas() {
    if (!S.comp) { caixa.hidden = true; caixa.innerHTML = ''; return; }
    caixa.hidden = false;
    const desenha = ativo();
    const linhas = rastros().map((t) => {
      const a = Math.min(t.inicio.valor, t.fim.valor), b = Math.max(t.inicio.valor, t.fim.valor);
      const cor = t.cor.valor;
      const nj = noJogo(t), liga = nj && nj.liga !== null ? nj.liga : t.no_jogo_hoje;       // o calculado; sem cálculo, o campo do arquivo
      return `<div class="trilha${t.ligado ? '' : ' desligada'}" data-id="${esc(t.id)}" title="${esc((liga ? 'O jogo liga este rastro hoje' : 'O jogo hoje não liga este rastro (proposta)') + (nj?.motivo ? ': ' + nj.motivo : ''))}"><span class="rot">${esc(t.id)}${liga ? '' : ' (proposta)'}${t.inicio.origem === 'manual' || t.fim.origem === 'manual' ? ' · manual' : ''}</span>` +
        `<div class="faixa" style="left:${xDe(a)}%;width:${xDe(b) - xDe(a)}%;background:${cor}55;border-color:${cor}"></div>` +
        `<div class="alca" data-k="inicio" title="início do rastro (arraste)" style="left:${xDe(t.inicio.valor)}%"></div>` +
        `<div class="alca" data-k="fim" title="fim do rastro (arraste)" style="left:${xDe(t.fim.valor)}%"></div><div class="cabeca"></div></div>`;
    });
    const T = A.estado().duracao || 1;
    for (const rj of rajadas()) {
      // a barra é a vida no tempo do CLIPE: vida (s reais) × velocidade do golpe
      const f = (instante(S.comp, rj, T) ?? 0) / T, w = paraClipe(rj.vida.valor, S.velocidade) / T, preso = !!rj.quando.evento;
      const x0 = xDe(Math.max(0, Math.min(1, f))), x1 = xDe(Math.min(1, f + w)), passa = f + w > 1;
      const cor = rj.cor_inicio.valor;
      linhas.push(`<div class="trilha${rj.ligado ? '' : ' desligada'}" data-id="${esc(rj.id)}" title="rajada: o marcador é o disparo (arraste para soltar do acerto); a barra é a vida das partículas">` +
        `<span class="rot">${esc(rj.id)}${rj.no_jogo_hoje ? '' : ' (proposta)'}${preso ? '' : ' · solta'}</span>` +
        `<div class="vida${passa ? ' passa' : ''}" style="left:${x0}%;width:${Math.max(0, x1 - x0)}%;background:${cor}33;border-color:${cor}"></div>` +
        `<div class="marca alca" data-k="disparo" title="disparo da rajada (arraste: solta do acerto)" style="left:${x0}%;background:${cor}"></div><div class="cabeca"></div>` +
        (preso ? '' : `<button class="volta" data-prender="${esc(rj.id)}" title="a rajada volta a seguir o acerto">prender ao acerto</button>`) + '</div>');
    }
    for (const cl of claroes()) {
      // a barra é a duração da curva no tempo do CLIPE: t da última chave (s reais) × velocidade do golpe
      const f = (instante(S.comp, cl, T) ?? 0) / T, w = paraClipe(duracaoDaCurva(chavesDoClarao(cl)), S.velocidade) / T, preso = !!cl.quando.evento;
      const x0 = xDe(Math.max(0, Math.min(1, f))), x1 = xDe(Math.min(1, f + w)), passa = f + w > 1;
      const cor = cl.cor.valor;
      linhas.push(`<div class="trilha${cl.ligado ? '' : ' desligada'}" data-id="${esc(cl.id)}" title="clarão: o marcador é o instante em que a luz acende (arraste para soltar do acerto); a barra é quanto a curva de energia dura">` +
        `<span class="rot">${esc(cl.id)}${cl.no_jogo_hoje ? '' : ' (proposta)'}${preso ? '' : ' · solto'}</span>` +
        `<div class="vida${passa ? ' passa' : ''}" style="left:${x0}%;width:${Math.max(0, x1 - x0)}%;background:${cor}33;border-color:${cor}"></div>` +
        `<div class="marca alca" data-k="disparo" title="instante do clarão (arraste: solta do acerto)" style="left:${x0}%;background:${cor}"></div><div class="cabeca"></div>` +
        (preso ? '' : `<button class="volta" data-prender="${esc(cl.id)}" title="o clarão volta a seguir o acerto">prender ao acerto</button>`) + '</div>');
    }
    for (const pc of pecas()) {
      // a barra vai do disparo ao fim da peça no tempo do CLIPE: duracao × v ("real_s") ou duracao × T ("fracao_clipe")
      const s = instante(S.comp, pc, T) ?? 0, relogio = pc.tempo ?? C.PECA_SEM_CAMPO.tempo;
      const f = s / T, w = (relogio === 'fracao_clipe' ? pc.duracao.valor * T : paraClipe(pc.duracao.valor, S.velocidade)) / T, preso = !!pc.quando.evento;
      const x0 = xDe(Math.max(0, Math.min(1, f))), x1 = xDe(Math.min(1, f + w)), passa = f + w > 1;
      const cor = pc.cor?.valor?.chaves?.[0]?.[1] ?? ('arma' in pc.fonte ? '#c8c8c8' : C.PECA_SEM_CAMPO.cor);
      linhas.push(`<div class="trilha${pc.ligado ? '' : ' desligada'}" data-id="${esc(pc.id)}" title="peça: o marcador é o instante em que ela aparece (arraste para soltar do acerto); a barra é a duração (${relogio === 'fracao_clipe' ? 'fração do clipe: anda com o golpe' : 's reais: não anda com a velocidade do golpe'})">` +
        `<span class="rot">${esc(pc.id)}${pc.no_jogo_hoje ? '' : ' (proposta)'}${preso ? '' : ' · solta'}</span>` +
        `<div class="vida${passa ? ' passa' : ''}" style="left:${x0}%;width:${Math.max(0, x1 - x0)}%;background:${cor}33;border-color:${cor}"></div>` +
        `<div class="marca alca" data-k="disparo" title="instante da peça (arraste: solta do acerto)" style="left:${x0}%;background:${cor}"></div><div class="cabeca"></div>` +
        (preso ? '' : `<button class="volta" data-prender="${esc(pc.id)}" title="a peça volta a seguir o acerto">prender ao acerto</button>`) + '</div>');
    }
    const ac = C.acerto(S.comp);
    if (ac) linhas.push(`<div class="trilha" data-id="acerto"><span class="rot">acerto${ac.em.origem === 'manual' ? ' · manual' : ''}</span>` +
      `<div class="marca alca" data-k="em" title="acerto do golpe (arraste)" style="left:${xDe(ac.em.valor)}%"></div><div class="cabeca"></div>` +
      `<button class="volta" data-volta="acerto" title="voltar para a regra do jogo">↺ regra</button></div>`);
    caixa.innerHTML = linhas.join('') + (desenha ? '' : '<div class="nota-pequena">(outro clipe na tela: as trilhas não desenham)</div>');
    aoQuadro();
  }
  function aoQuadro() {
    if (!S.comp || caixa.hidden) return;
    const e = A.estado();
    const x = `${xDe(e.duracao ? e.t / e.duracao : 0)}%`;
    for (const c of caixa.querySelectorAll('.cabeca')) c.style.left = x;
  }
  let arrasto = null;
  caixa.addEventListener('pointerdown', (ev) => {
    const lin = ev.target.closest('.trilha');
    if (!lin || !S.comp || ev.target.closest('button')) return;
    const r = lin.getBoundingClientRect();
    if (ev.target.classList.contains('alca')) {
      arrasto = { id: lin.dataset.id, k: ev.target.dataset.k, r };
      caixa.setPointerCapture(ev.pointerId);
      ev.preventDefault();
    } else A.irParaFracao(Math.max(0, Math.min(1, fDe(ev.clientX - r.left, r.width))));
  });
  caixa.addEventListener('pointermove', (ev) => {
    if (!arrasto) return;
    const f = Math.max(0, Math.min(1, fDe(ev.clientX - arrasto.r.left, arrasto.r.width)));
    if (arrasto.id === 'acerto') manual(C.acerto(S.comp).em, f);
    else if (arrasto.k === 'disparo') {
      const rj = trilha(arrasto.id), solta = !rj.quando.em;
      rj.quando = { em: { valor: f, origem: 'manual' } };
      if (solta) return mudou(true);          // o painel troca o atraso pelo "dispara em"
    } else manual(trilha(arrasto.id)[arrasto.k], f);
    mudou();
  });
  const solta = () => { arrasto = null; };
  caixa.addEventListener('pointerup', solta);
  caixa.addEventListener('pointercancel', solta);
  caixa.addEventListener('click', (ev) => {
    const b = ev.target.closest('[data-volta]'), p = ev.target.closest('[data-prender]');
    if (b) voltaRegra(b.dataset.volta);
    if (p) prender(p.dataset.prender);
  });

  // ---- volta para o padrão (a regra do jogo, ou a proposta onde o jogo não faz) -----------------------------------------
  function voltaRegra(id) {
    if (!S.comp || !S.regra) return;
    if (id === 'acerto') {
      const r = C.acerto(S.regra), c = C.acerto(S.comp);
      if (r && c) c.em = copia(r.em);
    } else if (id === 'alvo') {
      S.comp.alvo = { ...(S.regra.alvo ? copia(S.regra.alvo) : C.alvoPadrao()), ligado: S.comp.alvo?.ligado ?? true };
    } else if (trilha(id)?.bloco === 'rajada') {
      const c = trilha(id), r = S.regra.trilhas.find((t) => t.id === id && t.bloco === 'rajada') || C.rajadaPadrao(id, c.onde);
      for (const k of C.VALORES_RAJADA) c[k] = copia(r[k]);
      c.quando = copia(r.quando);
      c.onde = copia(r.onde);
    } else if (trilha(id)?.bloco === 'clarao') {
      // o padrão do clarão (proposta): cor, alcance e energia; o instante e a âncora ficam como estão
      const c = trilha(id), r = C.claraoPadrao(id, c.onde.ancora);
      for (const k of C.VALORES_CLARAO) c[k] = copia(r[k]);
    } else {
      const r = regraDaComp().trilhas.find((t) => t.id === id), c = S.comp.trilhas.find((t) => t.id === id);
      if (r && c) {
        for (const k of ['inicio', 'fim', 'persistencia', 'cor', 'opacidade', 'forca']) c[k] = copia(r[k]);
        // saturar e miolo (v1.2): os do padrão; se o padrão não os traz, saem (vale false e 0,3)
        for (const k of ['saturar', 'miolo']) { if (r[k]) c[k] = copia(r[k]); else delete c[k]; }
        const ra = C.ancora(S.regra, r.de), ca = C.ancora(S.comp, c.de);
        if (ra?.fracao && ca?.fracao) ca.fracao = copia(ra.fracao);
      }
    }
    mudou(true);
  }

    // ---- painel da composição (coluna da esquerda) ----------------------------------------------------------------------------
  const painel = $('ef-corpo');
  function montaPainel() {
    const e = A.estado();
    $('ef-ancoras').setAttribute('aria-pressed', String(S.ancoras));
    $('ef-desligar').disabled = !S.comp;
    if (!S.comp) {
      painel.innerHTML = `<p class="nota-pequena">Sem composição ativa: nada de efeito é calculado. "Nova pelo padrão" monta a do clipe na tela (${esc(e.atual?.clipe || '–')}): proposta a partir das regras do jogo, com cada valor marcado "regra" (o jogo usa hoje neste clipe) ou "proposta".</p>`;
      $('ef-nome').value = S.regra ? S.regra.nome : '';
      return;
    }
    $('ef-nome').value = S.comp.nome;
    const desconhecidas = S.comp.trilhas.filter((t) => !C.trilhaConhecida(t));
    painel.innerHTML = `<p class="nota-pequena" id="ef-status"></p>` + Ed.htmlAlvo(S.comp) +
      rastros().map((t) => Ed.htmlRastro(t, S.comp, rotuloVolta(t.id), noJogo(t))).join('') +
      rajadas().map((t) => Ed.htmlRajada(t, S.comp, '↺ voltar para o padrão')).join('') +
      claroes().map((t) => Ed.htmlClarao(t, S.comp, '↺ voltar para o padrão')).join('') +
      pecas().map((t) => Ed.htmlPeca(t, S.comp)).join('') +
      desconhecidas.map((t) => `<p class="nota-pequena">Trilha ${esc(t.id)}: ${C.BLOCOS.includes(t.bloco) ? esc(C.desconhecidoNaTrilha(t)) : `bloco "${esc(t.bloco)}" desconhecido`} nesta bancada; conservada no arquivo, não desenhada.</p>`).join('') +
      Ed.htmlAcerto(S.comp) + Ed.htmlAdicionar(S.armas);
    atualizaCampos();
  }
  function atualizaCampos() {
    if (!S.comp) return;
    // F2-E3: os campos próprios da peça (texto, caixa e lista); atraso e "aparece em" seguem pelo caminho de sempre
    for (const inp of painel.querySelectorAll('input[data-t], select[data-t]')) {
      const { t, k } = inp.dataset, tr = t === 'alvo' || t === 'acerto' ? null : trilha(t);
      if (tr?.bloco !== 'peca' || ['ligado', 'atraso', 'solto', 'onde_ancora'].includes(k)) continue;
      const x = Ed.valorDoCampoDaPeca(tr, k);
      if (inp.type === 'checkbox') inp.checked = x === true;
      else if (inp !== document.activeElement && x !== null) inp.value = x;
    }
    for (const inp of painel.querySelectorAll('input[data-t]')) {
      if (inp === document.activeElement && inp.type === 'number') continue;
      const { t, k } = inp.dataset;
      if (k === 'ligado') { inp.checked = !!(t === 'alvo' ? S.comp.alvo?.ligado : trilha(t)?.ligado); continue; }
      if (t !== 'alvo' && t !== 'acerto' && trilha(t)?.bloco === 'peca' && !['atraso', 'solto'].includes(k)) continue;
      const o = Ed.objetoDo(S.comp, t, k);
      // v1.2: sem o campo no arquivo, o editor mostra o que vale (saturar false, miolo 0,3)
      if (k === 'saturar') { inp.checked = o ? !!o.valor : C.RASTRO_SEM_CAMPO.saturar; continue; }
      if (k === 'energia') { if (o && inp !== document.activeElement) inp.value = Ed.curvaParaTexto(o.valor.chaves); continue; }
      if (k === 'miolo' && !o) { inp.value = String(C.RASTRO_SEM_CAMPO.miolo); continue; }
      if (o) inp.value = Ed.paraCampo(k, o.valor);
    }
    for (const s of painel.querySelectorAll('small[data-o]')) {
      const [t, k] = s.dataset.o.split('|'), o = Ed.objetoDo(S.comp, t, k);
      s.textContent = o ? ` ${o.origem}` : '';
      s.className = o?.origem === 'manual' ? 'manual' : '';
    }
    const n = C.contarOrigens(S.comp);
    const st = $('ef-status');
    if (st) st.textContent = `${S.comp.nome} · clipe ${S.comp.clipe} · ${n.regra} regra · ${n.proposta} proposta · ${n.manual} manual${ativo() ? '' : ' · outro clipe na tela'}`;
  }
  /** aplica a mudança só se a composição continua válida (senão volta e diz por quê) */
  function tenta(muda, estrutura = false) {
    const antes = copia(S.comp);
    muda();
    const erros = C.validar(S.comp);
    if (erros.length) { S.comp = antes; msg('Valor recusado: ' + erros[0]); return mudou(); }
    msg('');
    mudou(estrutura);
  }
  function doCampo(inp) {
    const { t, k } = inp.dataset;
    if (!S.comp || !t) return;
    if (k === 'ligado') return tenta(() => { (t === 'alvo' ? S.comp.alvo : trilha(t)).ligado = inp.checked; });
    // F2-E3: a peça (editores.js aplicarCampoDaPeca); trocar o relógio ou o material refaz o painel (rótulos e opções)
    if (t !== 'alvo' && t !== 'acerto' && trilha(t)?.bloco === 'peca' && !['atraso', 'solto', 'onde_ancora'].includes(k)) {
      let erro = null;
      tenta(() => { erro = Ed.aplicarCampoDaPeca(trilha(t), k, inp.type === 'checkbox' ? inp.checked : inp.value); }, k === 'relogio' || k === 'material');
      if (erro) { msg('Peça: ' + erro + '.'); atualizaCampos(); }
      return;
    }
    // v1.2: saturar e miolo podem não existir no arquivo; mexer neles cria o campo (e o arquivo passa a 1.2 ao gravar)
    if (k === 'saturar') return tenta(() => { trilha(t).saturar = { valor: inp.checked, origem: 'manual' }; });
    if (k === 'miolo' && !trilha(t)?.miolo) {
      const v = Ed.doCampo(k, inp.type, inp.value);
      return v === null ? undefined : tenta(() => { trilha(t).miolo = { valor: v, origem: 'manual' }; });
    }
    if (k === 'energia') {
      const chaves = Ed.textoParaCurva(inp.value);
      if (!chaves) { msg('Energia: escreva "segundos valor" separados por ponto e vírgula, por exemplo "0 1,6; 0,2 0" (forma opcional: sai_cubica).'); return atualizaCampos(); }
      return tenta(() => { const o = trilha(t).energia; o.valor = { ...o.valor, chaves }; o.origem = 'manual'; delete o.ciclo; });
    }
    if (inp.tagName === 'SELECT') {
      const tr = trilha(t);
      if (k === 'onde_ancora') return tenta(() => { tr.onde = { ...tr.onde, ancora: inp.value }; }, true);
      if (k === 'onde') {
        const i = inp.value.indexOf(':'), tipo = inp.value.slice(0, i), x = inp.value.slice(i + 1);
        const desde = tr.onde.desde || { valor: CORTE, origem: 'proposta' };          // a parte que corta fica ao trocar de lâmina
        return tenta(() => { tr.onde = tipo === 'contato' ? { contato: x, desde } : { ancora: x }; }, true);
      }
      if (k === 'direcao') return tenta(() => manual(tr.direcao, inp.value));
      return;
    }
    const o = Ed.objetoDo(S.comp, t, k);
    const v = o ? Ed.doCampo(k, inp.type, inp.value) : null;
    if (v === null) return;
    tenta(() => manual(Ed.objetoDo(S.comp, t, k), v));
  }
  painel.addEventListener('input', (ev) => { if (ev.target.matches('input[type=range], input[type=color], input[type=number]')) doCampo(ev.target); });
  painel.addEventListener('change', (ev) => { if (ev.target.matches('input[type=checkbox], input[type=text], select')) doCampo(ev.target); });
  painel.addEventListener('click', (ev) => {
    const q = (a) => ev.target.closest(`[${a}]`);
    let b;
    if ((b = q('data-volta'))) voltaRegra(b.dataset.volta);
    else if ((b = q('data-prender'))) prender(b.dataset.prender);
    else if ((b = q('data-soltar'))) soltar(b.dataset.soltar);
    else if ((b = q('data-remove'))) { ev.preventDefault(); remover(b.dataset.remove); }
    else if ((b = q('data-novo'))) novo(b.dataset.novo);
    else if (q('data-alvo-novo')) tenta(() => { S.comp.alvo = S.regra?.alvo ? copia(S.regra.alvo) : C.alvoPadrao(); }, true);
  });

  // ---- prender, soltar, tirar e pôr efeitos ----------------------------------------------------------------------------------
  function prender(id) {
    const rj = trilha(id);
    if (!rj || !C.acerto(S.comp)) return msg('Não há acerto para prender o efeito.');
    const r = S.regra?.trilhas.find((t) => t.id === id && t.bloco === 'rajada');
    tenta(() => { rj.quando = r ? copia(r.quando) : { evento: C.acerto(S.comp).id, atraso_s: { valor: 0, origem: 'proposta' } }; }, true);
  }
  function soltar(id) {
    const rj = trilha(id), T = A.estado().duracao || 1;
    const f = Math.round(((instante(S.comp, rj, T) ?? 0) / T) * 1000) / 1000;
    tenta(() => { rj.quando = { em: { valor: f, origem: 'manual' } }; }, true);
  }
  function remover(id) { tenta(() => { S.comp.trilhas = S.comp.trilhas.filter((t) => t.id !== id); }, true); }
  const usado = (id) => [...S.comp.ancoras, ...S.comp.trilhas, ...S.comp.eventos].some((x) => String(x.id).toLowerCase() === id.toLowerCase());
  const idLivre = (base) => { let n = 2, id = base; while (usado(id)) id = `${base}_${n++}`; return id; };
  function novo(bloco) {
    if (S.comp.trilhas.length >= C.MAX.trilhas) return msg(`No máximo ${C.MAX.trilhas} efeitos.`);
    const lado = S.armas?.direita ? 'direita' : S.armas?.esquerda ? 'esquerda' : null, s = lado === 'esquerda' ? 'esq' : 'dir';
    if (bloco === 'rastro') {
      const r = lado && S.regra?.trilhas.find((t) => t.id === `rastro_${s}`);
      if (!r) return msg('Sem arma na mão: não há lâmina para o rastro.');
      return tenta(() => {
        for (const id of [r.de, r.ate]) if (!C.ancora(S.comp, id)) S.comp.ancoras.push(copia(C.ancora(S.regra, id)));
        S.comp.trilhas.push({ ...copia(r), id: idLivre(`rastro_${s}`) });
      }, true);
    }
    if (bloco === 'peca') {
      // presa ao herói (âncora "heroi": o chão sob a raiz); sem ela, cria. A fonte é a escolhida na lista ao lado do botão
      const escolha = $('ef-nova-peca')?.value || '', i = escolha.indexOf(':'), tipo = escolha.slice(0, i), x = escolha.slice(i + 1);
      if (tipo !== 'arma' && tipo !== 'catalogo') return msg('Escolha de onde vem a peça.');
      if (tipo === 'arma' && !S.armas?.[x]) return msg(`Não há arma na mão ${x} para copiar.`);
      return tenta(() => {
        let anc = S.comp.ancoras.find((a) => a.tipo === 'heroi');
        if (!anc) { anc = { id: idLivre('heroi'), tipo: 'heroi' }; S.comp.ancoras.push(anc); }
        const ac = C.acerto(S.comp);
        S.comp.trilhas.push(C.pecaPadrao(idLivre(tipo === 'arma' ? 'peca_arma' : 'peca_' + x), tipo === 'arma' ? { arma: x } : { catalogo: x }, anc.id, ac?.id ?? 'acerto', ac ? null : 0.5,
          'Proposta: o jogo não lê peça de composição. Parada à frente do herói; raio, ângulo, giro e o resto são curvas no relógio da peça.'));
      }, true);
    }
    if (bloco === 'clarao') return tenta(() => {
      // no peito do alvo (onde os golpes de alvo do jogo acendem a luz); sem âncora de alvo, cria a do peito e o alvo
      if (!S.comp.alvo) S.comp.alvo = S.regra?.alvo ? copia(S.regra.alvo) : C.alvoPadrao();
      let anc = S.comp.ancoras.find((a) => a.tipo === 'alvo');
      if (!anc) { anc = { id: idLivre('alvo_peito'), tipo: 'alvo', ponto: 'peito' }; S.comp.ancoras.push(anc); }
      const ac = C.acerto(S.comp);
      S.comp.trilhas.push(C.claraoPadrao(idLivre('clarao'), anc.id, ac?.id ?? 'acerto', ac ? null : 0.5,
        'Proposta: o ataque normal do jogo hoje não acende luz. Alcance e energia são os da luz dos golpes de alvo do jogo (alcance 3 m, 1,6 caindo a 0 em 0,2 s).'));
    }, true);
    tenta(() => {
      let onde = lado ? { contato: lado } : { ancora: 'alvo_peito' };
      if (!S.comp.alvo) S.comp.alvo = S.regra?.alvo ? copia(S.regra.alvo) : C.alvoPadrao();
      if (!lado && !C.ancora(S.comp, 'alvo_peito')) S.comp.ancoras.push({ id: idLivre('alvo_peito'), tipo: 'alvo', ponto: 'peito' });
      if (!lado) onde = { ancora: S.comp.ancoras.find((a) => a.tipo === 'alvo').id };
      const rj = C.rajadaPadrao(idLivre('rajada'), onde, 0, S.comp.trilhas.length + 1);
      const ac = C.acerto(S.comp);
      rj.quando = ac ? { evento: ac.id, atraso_s: { valor: 0, origem: 'proposta' } } : { em: { valor: 0.5, origem: 'manual' } };
      S.comp.trilhas.push(rj);
    }, true);
  }

  // ---- avisos de efeito (painel da direita) ----------------------------------------------------------------------------
  function montaAvisos() {
    const box = $('efeitos-avisos');
    if (!S.comp) { box.hidden = true; return; }
    box.hidden = false;
    $('efeitos-lista').innerHTML = S.diag.length
      ? S.diag.map((d) => `<li class="s${d.sev}">${esc(d.texto)}</li>`).join('')
      : '<li class="s0">Nenhum aviso.</li>';
  }

  // ---- salvar, abrir, listar, apagar -----------------------------------------------------------------------------------
  async function listar() {
    const r = await fetch('/composicoes.json', { cache: 'no-store' }).then((x) => x.json());
    $('ef-lista').innerHTML = r.composicoes.length ? r.composicoes.map((c) =>
      `<li><span>${esc(c.nome)} <small>${esc(c.clipe || '')}${c.valida === false ? ' · inválida' : ''}${c.manual ? ` · ${c.manual} manual` : ''}</small></span>` +
      `<button data-abrir="${esc(c.nome)}">Abrir</button><button data-apagar="${esc(c.nome)}">Apagar</button></li>`).join('')
      : '<li class="nota-pequena">Nenhuma gravada.</li>';
    return r.composicoes;
  }
  async function enviar(corpo) {
    const r = await fetch('/composicao', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) });
    const d = await r.json().catch(() => ({}));
    if (!r.ok) { const e = new Error(d.erro || `erro ${r.status}`); e.conflito = r.status === 409; e.travada = r.status === 423; throw e; }
    return d;
  }
  /** grava; se o nome já existe (sem diferenciar maiúsculas), só com substituir = true (a página pergunta antes) */
  async function salvar(nome, substituir = false, extra = {}) {
    if (!S.comp) throw new Error('sem composição ativa');
    const c = copia(S.comp);
    if (nome) c.nome = nome;
    const erros = C.validar(c);
    if (erros.length) throw new Error(erros.join('; '));
    // rodada 8: motivo e autorizado_pelo_diretor (só para composição com revisão aprovada) vão junto; o servidor numera a revisão
    const d = await enviar({ acao: 'gravar', composicao: C.normalizar(c), substituir, ...(extra.motivo ? { motivo: extra.motivo } : {}),
      ...(extra.autorizado ? { autorizado_pelo_diretor: extra.autorizado } : {}) });
    S.comp.nome = c.nome;
    if (d.composicao?.revisao) S.comp.revisao = d.composicao.revisao;
    await listar();
    mudou();
    return d;
  }
  async function abrir(nome) {
    const r = await fetch('/composicao/' + encodeURIComponent(nome), { cache: 'no-store' });
    if (!r.ok) throw new Error('não achei ' + nome);
    return A.aplicarComposicao(await r.json());
  }
  async function apagar(nome) { const d = await enviar({ acao: 'apagar', nome }); await listar(); return d; }
  const msg = (t) => { $('ef-msg').textContent = t; };
  $('ef-salvar').addEventListener('click', async () => {
    const nome = $('ef-nome').value.trim();
    try {
      const lista = await listar();
      const igual = lista.find((x) => x.nome.toLowerCase() === nome.toLowerCase());
      if (igual && !window.confirm(`Já existe a composição ${igual.nome}. Gravar por cima?`)) return msg('Não gravou (já existe).');
      await salvar(nome, !!igual);
      msg('Gravada.');
    } catch (e) { msg('Não gravou: ' + e.message); }
  });
  $('ef-lista').addEventListener('click', (ev) => {
    const a = ev.target.closest('[data-abrir]'), d = ev.target.closest('[data-apagar]');
    if (a) abrir(a.dataset.abrir).then((r) => msg(r.ok ? `Aberta: ${a.dataset.abrir}` : 'Não abriu: ' + r.erro), (e) => msg(e.message));
    if (d && window.confirm(`Apagar a composição ${d.dataset.apagar}? O arquivo sai da pasta composicoes/.`)) apagar(d.dataset.apagar).then(() => msg('Apagada.'), (e) => msg(e.message));
  });
  // ---- a velocidade do golpe (entrada das contas; não é a velocidade de reprodução) ------------------------------------
  const campoV = $('ef-velocidade'), notaV = $('ef-velocidade-nota'), atalhosV = $('ef-velocidade-atalhos');
  function mostraVelocidade() {
    if (!campoV) return;
    const faixa = faixaDoJogo(A.estado().indice), v = S.velocidade;
    if (campoV !== document.activeElement) campoV.value = String(v);
    if (atalhosV && !atalhosV.dataset.feito) {
      const vs = faixa ? [...new Set([faixa.min, VELOCIDADE_PADRAO, faixa.max])].sort((a, b) => a - b) : [VELOCIDADE_PADRAO];
      atalhosV.innerHTML = vs.map((x) => `<button data-golpe-v="${x}" title="${x === VELOCIDADE_PADRAO ? 'o clipe a 1×: os números de sempre' : `${x === faixa.min ? 'a menor' : 'a maior'} velocidade do golpe no jogo (${esc(faixa.origem)})`}">${textoDaVelocidade(x)}</button>`).join('');
      if (faixa) atalhosV.dataset.feito = '1';
    }
    if (notaV) notaV.textContent = (v === VELOCIDADE_PADRAO
      ? 'A 1× o tempo do clipe é o tempo real.'
      : `A ${textoDaVelocidade(v)}: 1 s do clipe dura ${(1 / v).toFixed(3).replace('.', ',')} s reais; persistência e vida (s reais) cobrem × ${String(v).replace('.', ',')} do clipe; o atraso da rajada dura ÷ ${String(v).replace('.', ',')}.`)
      + (faixa ? ` Faixa do jogo: ${textoDaVelocidade(faixa.min)} a ${textoDaVelocidade(faixa.max)} (${faixa.origem}).` : ' Faixa do jogo: não lida.')
      + (foraDaFaixa(v, faixa) ? ' FORA da faixa do jogo.' : '');
  }
  /** escolhe a velocidade do golpe: { ok, velocidade_do_golpe, aviso } ou { ok: false, erro }; nada muda se v não serve */
  function porVelocidade(v) {
    const erro = erroDeVelocidade(v);
    if (erro) return { ok: false, erro };
    S.velocidade = v;
    if (S.ctx) S.ctx = naVelocidade(S.ctx, v);       // as poses por instante do clipe são as mesmas: o cache fica
    mudou(false);
    mostraVelocidade();
    return { ok: true, velocidade_do_golpe: v, faixa_do_jogo: faixaDoJogo(A.estado().indice), aviso: foraDaFaixa(v, faixaDoJogo(A.estado().indice)) };
  }
  if (campoV) campoV.addEventListener('change', () => { const r = porVelocidade(Number(campoV.value)); if (!r.ok) { campoV.value = String(S.velocidade); if (notaV) notaV.textContent = r.erro; } });
  if (atalhosV) atalhosV.addEventListener('click', (ev) => { const b = ev.target.closest('button[data-golpe-v]'); if (b) porVelocidade(Number(b.dataset.golpeV)); });
  $('ef-nova').addEventListener('click', () => api.novaPeloPadrao());
  $('ef-desligar').addEventListener('click', () => api.desligar());
  $('ef-ancoras').addEventListener('click', () => api.ancoras());

  const api = {
    aoMontar, antesDeDesenhar, aoQuadro, listar, salvar, abrir, apagar,
    novaPeloPadrao() { if (!S.regra) return false; S.comp = copia(S.regra); mudou(true); return true; },
    desligar() { S.comp = null; mudou(true); },
    ancoras(on = !S.ancoras) { S.ancoras = on; S.desenhado = ''; $('ef-ancoras').setAttribute('aria-pressed', String(on)); A.redesenha(); },
    /** põe a composição (já validada) como ativa; o app já montou armas e clipe */
    ativar(c) { S.comp = C.normalizar(c); mudou(true); },
    /** o alvo e as rajadas para estado(): o alvo e, por rajada, o disparo e quantas partículas estão vivas agora */
    resumo() {
      if (!S.comp) return { alvo: null, rajadas: [], claroes: [], pecas: [] };
      const a = S.comp.alvo, D = ativo() ? disparos() : null, t = A.estado().t;
      return {
        alvo: a?.tipo === 'boneco' ? { ligado: a.ligado, distancia: a.distancia.valor, lateral: a.lateral.valor, altura: a.altura.valor, raio: a.raio.valor } : null,
        rajadas: rajadas().map((rj) => {
          const x = D?.get(rj.id), vivas = x && rj.ligado ? particulas(x.d, rj, t, x.nasc) : [];
          const centro = vivas.length ? [0, 1, 2].map((k) => vivas.reduce((u, q) => u + q.p[k], 0) / vivas.length) : null;
          return { id: rj.id, ligado: rj.ligado, disparo_s: x?.d.s ?? null, erro: x?.d.erro ?? null, ponto: x?.d.p ?? null, vivas: vivas.length, centro };
        }),
        // F2-E2: por clarão, o disparo e como ele está agora (aceso, energia); null fora do clipe da composição
        claroes: claroes().map((cl) => {
          const d = D?.get(cl.id)?.d, agora = d && cl.ligado ? claraoEm(d, cl, t) : null;
          return { id: cl.id, ligado: cl.ligado, disparo_s: d?.s ?? null, erro: d?.erro ?? null, ponto: d?.p ?? null, alcance: cl.alcance.valor,
            aceso: agora ? agora.aceso : false, energia: agora ? agora.energia : 0 };
        }),
        // F2-E3: por peça, o disparo, o fim e como ela está agora (a conta de peca.js) e o que a página desenhou
        pecas: pecas().map((pc) => {
          const d = D?.get(pc.id)?.d, agora = d && pc.ligado ? pecaEm(S.ctx, S.comp, pc, d, t) : null;
          return { id: pc.id, ligado: pc.ligado, fonte: 'arma' in pc.fonte ? 'arma:' + pc.fonte.arma : 'catalogo:' + pc.fonte.catalogo, parametros: 'arma' in pc.fonte ? null : parametrosDa(pc),
            disparo_s: d?.s ?? null, fim_s: d?.fim ?? null, erro: d?.erro ?? null, material: d?.material ?? null, escala_da_arma: d?.arma?.k ?? null,
            visivel: agora ? agora.visivel : false, u: agora ? agora.u : null, origem: agora ? agora.origem : null, colunas: agora ? agora.colunas : null,
            opacidade: agora ? agora.opacidade : null, tint: agora?.tint ?? null, revelar: agora?.revelar ?? null, ponta: agora?.ponta ?? null, pivo: agora ? agora.pivo : null,
            desenhada: vfx.pecasDesenhadas().find((n) => n.id === pc.id) ?? null };
        }),
      };
    },
    atual: () => (S.comp ? C.normalizar(S.comp) : null),
    /** o contexto do clipe montado e o alvo das medidas: o da composição ativa (se ligado), senão o padrão */
    contexto() {
      if (!S.ctx) return null;
      const a = ativo() ? S.comp.alvo : S.regra?.alvo;
      return { ctx: S.ctx, clipe: S.ctxClipe, alvo: a?.tipo === 'boneco' && a.ligado ? a : null };
    },
    regra: () => (S.regra ? copia(S.regra) : null),
    /** F2-E0: sem argumento devolve a velocidade do golpe das contas; com número (> 0) escolhe (ver porVelocidade) */
    velocidadeDoGolpe: (v) => (v === undefined ? S.velocidade : porVelocidade(v)),
    /** mostra a velocidade e a faixa do jogo no painel (o app chama depois de carregar o índice) */
    mostraVelocidade,
    /** o jogo liga hoje cada rastro da composição ativa? [{ trilha, lado, campo, calculado, ... }] (composicao.js conferirNoJogoHoje) */
    noJogoHoje: () => (S.comp ? C.conferirNoJogoHoje(regraDoJogo(), S.comp).map(({ aviso, ...x }) => x) : []),
    avisos: () => S.diag.map((d) => ({ ...d })),
    /** rodada 8: a composição está desenhada (é do clipe na tela)? */
    ativa: () => ativo(),
    /** rodada 8: as medidas cruas dos efeitos da composição ativa (da última passada do diagnóstico; nada recalcula) */
    medidasEfeito: () => (S.medEf ? S.medEf.map((m) => ({ ...m })) : null),
    /** rodada 8 (ciclo na página): mede OUTRA composição no clipe montado, num contexto novo (não mexe no que está na tela) */
    medirEfeitosDe(c) {
      const e = A.estado();
      if (!S.ctx || !e.h.clipes[c.clipe] || c.clipe !== S.ctxClipe) return null;
      // sempre a 1× (não na velocidade do golpe escolhida no painel): o ciclo só propõe correção pelos números padrão
      return medirEfeitos(contexto(e.h.sk, e.h.clipes[c.clipe], e.duracao, S.armas), c, { rastroNoJogo: regraDoJogo() });
    },
    limites: () => ({ ...LIMITES_EFEITO }),
    escala: ESCALA,
  };
  return api;
}
