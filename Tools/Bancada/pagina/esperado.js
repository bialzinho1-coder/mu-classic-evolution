// Bancada de Animação: o PEDIDO ao Godot e os NÚMEROS ESPERADOS (Entrega 4), em JavaScript puro (navegador e Node).
//
// O contrato, campo a campo, está no LEIA.md ("Contrato bancada × Godot"). Aqui só as contas, todas reaproveitadas:
// âncoras (ancoras.js posicao), fita e instantes (rastro.js), disparo, nascimentos e partículas (rajada.js), o alvo (alvo.js,
// por dentro do disparo) e a projeção pela câmera do pedido (vista.js). Não lê arquivo nenhum: recebe a composição
// (normalizada), o contexto do clipe montado (rastro.js contexto) e o pedido.
// Saída em m do jogo, eixos da composição (+X frente, +Y cima, +Z direita do herói); tempo em s do CLIPE.
// A velocidade do golpe (tempo.js) é a do contexto e vai declarada no esperado ("velocidade_do_golpe"; campo novo, o
// contrato segue na versão 1). O pedido ao Godot é sempre gerado a 1×: aí s do clipe = s de tempo real, como antes.
// F2-E2: composição com clarão ligado ganha, em cada quadro, "claroes": { id: { disparo_s, p, aceso, energia } } (ou
// { erro }), e o fim_s passa a contar a luz. Composição sem clarão: o esperado sai igual ao de antes, sem o campo (campo
// novo e opcional; o contrato segue na versão 1). O pedido não muda: o Godot lê o clarão do arquivo da composição.
// F2-E3: composição com peça ligada ganha, em cada quadro, "pecas": { id: { visivel, origem, colunas, opacidade, revelar?,
// tint?, ponta?, malha_da_arma? } } (ou { erro }), e o fim_s passa a contar o fim da peça. Sem peça ligada: nada muda.

import { posicao, ESCALA } from './ancoras.js';
import { poseEm, fita, PASSO } from './rastro.js';
import { disparo, nascimentos, particulas, sorteio } from './rajada.js';
import { acerto, trilhaConhecida } from './composicao.js';
import { vistaDoLado, projetar } from './vista.js';
import { velocidadeDe, paraClipe } from './tempo.js';
import { disparoDoClarao, claraoEm, chavesDoClarao, fimDoClarao } from './clarao.js';
import { pecasLigadas, prepararPeca, pecaEm } from './peca.js';

export const FORMATO_PEDIDO = 'bancada-pedido-godot';
export const FORMATO_ESPERADO = 'bancada-esperado';
export const FORMATO_MEDIDO = 'godot-medido';
export const VERSAO_CONTRATO = 1;
export const QUADROS_PADRAO = [0, 6, 8, 9, 14, 24];
/** A câmera do pedido: o campo de visão da câmera da página (app.js PerspectiveCamera 45) e a imagem que o Godot grava. */
export const CAMERA_PEDIDO = { fov_vertical_graus: 45, largura: 1600, altura: 900 };

/** s do quadro k (a conta de contas.js: k/fps, preso à duração). */
export const instanteDoQuadro = (k, fps, duracao) => Math.min(k / fps, duracao);
/** Os 8 primeiros valores do mulberry32 com semente 1. */
export const sorteioSemente1 = () => { const r = sorteio(1); return Array.from({ length: 8 }, () => r()); };

const ligadas = (comp, bloco) => comp.trilhas.filter((t) => t.ligado && t.bloco === bloco && trilhaConhecida(t));
const jogo = (p) => (p ? p.map((x) => x * ESCALA) : null);

/** A câmera do pedido: a vista "lado" da bancada (vista.js) na imagem de largura × altura. */
export function cameraDoPedido(comp, cam = CAMERA_PEDIDO) {
  const v = vistaDoLado({ fov: cam.fov_vertical_graus, aspecto: cam.largura / cam.altura, alvo: comp.alvo });
  return { posicao: v.posicao, alvo: v.alvo, fov_vertical_graus: v.fov_vertical_graus, largura: cam.largura, altura: cam.altura, como: v.como };
}

/**
 * O instante do CLIPE em que tudo já apagou: max(duração, fim·duração + persistência × v, disparo + vida × v), com v = a
 * velocidade do golpe do contexto (persistência e vida são tempo real: no clipe valem × v). Em tempo real: ÷ v.
 */
export function fimDosEfeitos(ctx, comp) {
  let f = ctx.duracao;
  const v = velocidadeDe(ctx);
  for (const t of ligadas(comp, 'rastro')) f = Math.max(f, t.fim.valor * ctx.duracao + paraClipe(t.persistencia.valor, v));
  for (const t of ligadas(comp, 'rajada')) { const d = disparo(ctx, comp, t); if (!d.erro) f = Math.max(f, d.s + paraClipe(t.vida.valor, v)); }
  for (const t of ligadas(comp, 'clarao')) { const d = disparoDoClarao(ctx, comp, t); if (!d.erro) f = Math.max(f, fimDoClarao(chavesDoClarao(t), d.s, v)); }
  // F2-E3: a peça some em disparo + duracao × v ("real_s") ou disparo + duracao × T ("fracao_clipe") (peca.js fimDaPeca)
  for (const t of pecasLigadas(comp)) { const d = prepararPeca(ctx, comp, t); if (!d.erro) f = Math.max(f, d.fim); }
  return f;
}

/** O lado (direita, esquerda ou null) de uma âncora: arma ou mão daquele lado. */
const ladoDaAncora = (a) => (a?.tipo === 'arma' ? a.arma : a?.tipo === 'mao' ? a.mao : null);
/**
 * De que lado é cada âncora e cada trilha (a cadeia do braço que move o ponto): { ancoras: {id: lado}, trilhas: {id: lado} }.
 * Rastro: o lado da âncora "ate" (ou "de"); rajada: o lado do disparo (contato ou âncora na arma).
 */
function ladosDe(comp, disparos) {
  const ancoras = {}, trilhas = {};
  for (const a of comp.ancoras) ancoras[a.id] = ladoDaAncora(a);
  for (const t of ligadas(comp, 'rastro')) trilhas[t.id] = ancoras[t.ate] ?? ancoras[t.de] ?? null;
  for (const [id, { d }] of disparos) trilhas[id] = d.lado ?? null;
  for (const t of ligadas(comp, 'clarao')) trilhas[t.id] = ancoras[t.onde.ancora] ?? null;
  // a peça: o braço que move o ponto dela (a âncora); a cópia da arma presa ao herói não depende de braço nenhum
  for (const t of pecasLigadas(comp)) trilhas[t.id] = ancoras[t.onde.ancora] ?? null;
  return { ancoras, trilhas };
}

/**
 * O pedido.json. arquivo: { caminho (absoluto), sha256 }; saida: a pasta absoluta; quadros: a lista já conferida.
 */
export function pedido(comp, { arquivo, saida, quadros = QUADROS_PADRAO, fps, armas }) {
  return {
    formato: FORMATO_PEDIDO, versao: VERSAO_CONTRATO, ok: true,
    composicao: arquivo.caminho, composicao_nome: comp.nome, composicao_revisao: comp.revisao ?? 1, composicao_sha256: arquivo.sha256,
    clipe: comp.clipe, nome_no_jogo: comp.nome_no_jogo, armas: { direita: armas.direita ?? null, esquerda: armas.esquerda ?? null },
    quadros: [...quadros], fps, passo: PASSO,
    camera: cameraDoPedido(comp),
    saida, esperado: 'esperado.json',
  };
}

/**
 * O corpo do esperado.json: { formato, versao, ok, composicao, composicao_revisao, clipe, eixos, sorteio_semente_1, fim_s,
 * quadros: [{ k, s, ancoras, tela, fitas, rajadas, claroes?, imagem: null }], nos_de_efeito_no_fim: 0 }.
 * claroes (só quando a composição tem clarão ligado): { id: { disparo_s (s do clipe), p (m do jogo, o ponto da âncora no
 * disparo, parado no mundo), aceso (0 ≤ idade ≤ t da última chave), energia (a curva na idade real; 0 apagado) } | { erro } }.
 * nos_de_efeito_no_fim continua 0: as luzes dos clarões contam como nós de efeito.
 * pecas (só quando a composição tem peça ligada): { id: { visivel (0 ≤ u ≤ duracao), origem (M·0, m do jogo), colunas (as
 * três colunas da parte linear de M, com a escala), opacidade, revelar e tint ([r, g, b, 1] = gradiente × forca; os dois não
 * existem com material "proprio"), ponta (só na cópia da arma: M × a ponta da lâmina) e malha_da_arma (true, só na cópia) }
 * | { erro } }. Os números saem em todos os quadros (as curvas valem fora da vida: seguram a primeira e a última chave);
 * a comparação só olha origem, colunas e o resto nos quadros em que a peça está visível. Os nós das peças contam no fim.
 * ctx: rastro.js contexto do clipe montado com as armas; ped: o pedido (quadros, fps, camera).
 */
export function esperado(ctx, comp, ped) {
  const T = ctx.duracao, ac = acerto(comp);
  const rastros = ligadas(comp, 'rastro'), rajadas = ligadas(comp, 'rajada');
  const disparos = new Map(rajadas.map((t) => { const d = disparo(ctx, comp, t); return [t.id, { d, nasc: d.erro ? null : nascimentos(t, d.dir), t }]; }));
  const luzes = ligadas(comp, 'clarao').map((t) => ({ t, d: disparoDoClarao(ctx, comp, t) }));
  const pecas = pecasLigadas(comp).map((t) => ({ t, d: prepararPeca(ctx, comp, t) }));
  const eixo = (lado) => (ctx.armas?.[lado] ? { base: [...ctx.armas[lado].eixo.base], ponta: [...ctx.armas[lado].eixo.ponta] } : null);
  const quadros = ped.quadros.map((k) => {
    const s = instanteDoQuadro(k, ped.fps, T), w = poseEm(ctx, s);
    const ancoras = {}, tela = {}, fitas = {}, raj = {};
    for (const a of comp.ancoras) {
      const p = jogo(posicao(a, ctx.sk, w, ctx.armas, comp.alvo).p);
      ancoras[a.id] = p;
      tela[a.id] = p ? projetar(ped.camera, p) : null;
    }
    for (const t of rastros) {
      const f = fita(ctx, comp, t, s);
      fitas[t.id] = f.erro ? { erro: f.erro } : f.pontos.map((x) => ({ s: x.s, base: jogo(x.base), ponta: jogo(x.ponta), alfa: x.alfa }));
    }
    for (const [id, { d, nasc, t }] of disparos) {
      if (d.erro) { raj[id] = { erro: d.erro }; continue; }
      const ps = particulas(d, t, s, nasc);
      raj[id] = { disparo_s: d.s, p: [...d.p], dir: [...d.dir], vivas: ps.length, particulas: ps.map((x) => [x.p[0], x.p[1], x.p[2], x.tam]) };
    }
    // "claroes" e "pecas" entram depois de "rajadas" e antes de "imagem"; composição sem clarão e sem peça não ganha campo
    const q = { k, s, ancoras, tela, fitas, rajadas: raj };
    if (luzes.length) {
      const cl = {};
      for (const { t, d } of luzes) {
        const x = claraoEm(d, t, s);
        cl[t.id] = x ? { disparo_s: d.s, p: [...d.p], aceso: x.aceso, energia: x.energia } : { erro: d.erro };
      }
      q.claroes = cl;
    }
    if (pecas.length) {
      const pc = {};
      for (const { t, d } of pecas) {
        const x = pecaEm(ctx, comp, t, d, s);
        if (!x) { pc[t.id] = { erro: d.erro }; continue; }
        const o = { visivel: x.visivel, origem: [...x.origem], colunas: x.colunas.map((c) => [...c]), opacidade: x.opacidade };
        if ('revelar' in x) { o.revelar = x.revelar; o.tint = [...x.tint]; }
        if (d.arma) { o.ponta = [...x.ponta]; o.malha_da_arma = true; }
        pc[t.id] = o;
      }
      q.pecas = pc;
    }
    q.imagem = null;
    return q;
  });
  return {
    formato: FORMATO_ESPERADO, versao: VERSAO_CONTRATO, ok: true,
    composicao: comp.nome, composicao_revisao: comp.revisao ?? 1, composicao_sha256: ped.composicao_sha256 ?? null,
    clipe: { nome: comp.clipe, duracao_s: T, acerto_fracao: ac?.em ? ac.em.valor : null },
    velocidade_do_golpe: velocidadeDe(ctx),
    eixos: { direita: eixo('direita'), esquerda: eixo('esquerda') },
    lados: ladosDe(comp, disparos),
    sorteio_semente_1: sorteioSemente1(),
    fim_s: fimDosEfeitos(ctx, comp),
    quadros,
    nos_de_efeito_no_fim: 0,
  };
}
