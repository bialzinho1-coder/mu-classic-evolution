// Bancada de Animação: os EDITORES do painel de efeitos (rastro, rajada, alvo, acerto): o HTML de cada bloco e a ida e
// volta entre o valor da composição e o campo da tela. Sem estado: trilhas.js monta, lê e aplica.
// Cada campo é <input|select data-t="id da trilha | alvo | acerto" data-k="chave">, com a origem do valor ao lado.

import * as C from './composicao.js';

export const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const PCT = ['inicio', 'fim', 'em', 'solto'];          // fração do clipe, na tela em %
const INTEIROS = ['quantidade', 'semente'];

/** O { valor, origem } por trás do campo (ou null). */
export function objetoDo(comp, tid, k) {
  if (tid === 'alvo') return comp.alvo?.[k] ?? null;
  if (tid === 'acerto') return C.acerto(comp)?.em ?? null;
  const t = comp.trilhas.find((x) => x.id === tid);
  if (!t) return null;
  if (k === 'desde') return t.bloco === 'rajada' ? t.onde?.desde ?? null : C.ancora(comp, t.de)?.fracao ?? null;
  if (k === 'atraso') return t.quando?.atraso_s ?? null;
  if (k === 'solto') return t.quando?.em ?? null;
  return t[k] && typeof t[k] === 'object' && 'valor' in t[k] ? t[k] : null;
}
/** valor da composição -> texto do campo */
export function paraCampo(k, v) {
  if (PCT.includes(k)) return String(Math.round(v * 1000) / 10);
  if (k === 'atraso') return String(Math.round(v * 1000));
  return String(v);
}
/** texto do campo -> valor da composição (null = não vale) */
export function doCampo(k, tipo, texto) {
  if (tipo === 'color') return texto;
  let v = Number(texto);
  if (texto === '' || !Number.isFinite(v)) return null;
  if (PCT.includes(k)) v = Math.round(v * 10) / 1000;
  else if (k === 'atraso') v = Math.round(v) / 1000;
  else if (INTEIROS.includes(k)) v = Math.round(v);
  return v;
}

const campo = (tid, k, rot, tipo, extra = '') =>
  `<label class="efc">${rot} <input data-t="${esc(tid)}" data-k="${k}" type="${tipo}" ${extra}><small data-o="${esc(tid)}|${k}"></small></label>`;
const legenda = (t, extra) => `<legend><label><input type="checkbox" data-t="${esc(t.id)}" data-k="ligado"> ${esc(t.id)}</label> ${extra}` +
  `<button class="remove" data-remove="${esc(t.id)}" title="tirar este efeito da composição">✕</button></legend>`;

export function htmlRastro(t, comp, rotuloVolta) {
  const de = C.ancora(comp, t.de);
  return `<fieldset class="eft">${legenda(t, `<small>rastro · ${esc(t.de)} → ${esc(t.ate)}</small>`)}` +
    `<p class="nota-pequena">${t.no_jogo_hoje ? 'O jogo liga este rastro hoje.' : '<b>O jogo hoje não liga este rastro.</b>'}</p>` +
    campo(t.id, 'inicio', 'Início (% do clipe)', 'number', 'step="0.5" min="-100" max="200"') +
    campo(t.id, 'fim', 'Fim (% do clipe)', 'number', 'step="0.5" min="-100" max="200"') +
    campo(t.id, 'persistencia', 'Persistência (s)', 'number', 'step="0.01" min="0.01" max="2"') +
    (de?.ponto === 'lamina' ? campo(t.id, 'desde', 'Começa na lâmina (0 cabo, 1 ponta)', 'number', 'step="0.05" min="0" max="1"') : '') +
    campo(t.id, 'cor', 'Cor', 'color') +
    campo(t.id, 'opacidade', 'Opacidade', 'range', 'step="0.05" min="0" max="1"') +
    campo(t.id, 'forca', 'Força', 'range', 'step="0.1" min="0" max="4"') +
    `<button class="volta" data-volta="${esc(t.id)}">${rotuloVolta}</button>` +
    (t.nota ? `<p class="nota-pequena">${esc(t.nota)}</p>` : '') + '</fieldset>';
}

/** opções do "onde": as duas lâminas (contato) e as âncoras da composição */
function opcoesOnde(t, comp) {
  const atual = t.onde.contato ? `contato:${t.onde.contato}` : `ancora:${t.onde.ancora}`;
  const ops = [['contato:direita', 'contato com a lâmina direita'], ['contato:esquerda', 'contato com a lâmina esquerda'],
    ...comp.ancoras.map((a) => [`ancora:${a.id}`, `âncora ${a.id}`])];
  return ops.map(([v, r]) => `<option value="${esc(v)}"${v === atual ? ' selected' : ''}>${esc(r)}</option>`).join('');
}
function opcoesDirecao(t) {
  const d = t.direcao.valor;
  const nomes = { normal_do_alvo: 'para fora do alvo', contra_a_lamina: 'contra a lâmina', para_cima: 'para cima' };
  return C.DIRECOES.map((x) => `<option value="${x}"${x === d ? ' selected' : ''}>${nomes[x]}</option>`).join('') +
    (Array.isArray(d) ? `<option value="vetor" selected disabled>vetor [${d.map((x) => x.toFixed(2)).join(', ')}]</option>` : '');
}
export function htmlRajada(t, comp, rotuloVolta) {
  const preso = !!t.quando.evento;
  return `<fieldset class="eft">${legenda(t, '<small>rajada de partículas</small>')}` +
    `<p class="nota-pequena">${t.no_jogo_hoje ? 'O jogo solta estas partículas hoje.' : '<b>O ataque do jogo hoje não solta partícula aqui (proposta).</b>'}</p>` +
    (preso
      ? `<p class="nota-pequena">Presa ao evento <b>${esc(t.quando.evento)}</b> (arrastar o acerto leva a rajada junto).</p>` +
        campo(t.id, 'atraso', 'Atraso depois do evento (ms)', 'number', 'step="1" min="-2000" max="2000"') +
        `<button class="volta" data-soltar="${esc(t.id)}">soltar do acerto</button>`
      : campo(t.id, 'solto', 'Dispara em (% do clipe)', 'number', 'step="0.5" min="-100" max="200"') +
        `<button class="volta" data-prender="${esc(t.id)}">prender ao acerto</button>`) +
    `<label class="efc">Onde <select data-t="${esc(t.id)}" data-k="onde">${opcoesOnde(t, comp)}</select></label>` +
    (t.onde.contato && t.onde.desde ? campo(t.id, 'desde', 'Parte que corta: desde (0 cabo, 1 ponta)', 'number', 'step="0.05" min="0" max="1"') : '') +
    campo(t.id, 'quantidade', 'Quantidade', 'number', `step="1" min="1" max="${C.MAX.particulas}"`) +
    campo(t.id, 'vida', 'Vida (s)', 'number', 'step="0.01" min="0.01" max="5"') +
    `<label class="efc">Direção <select data-t="${esc(t.id)}" data-k="direcao">${opcoesDirecao(t)}</select><small data-o="${esc(t.id)}|direcao"></small></label>` +
    campo(t.id, 'abertura', 'Abertura do cone (graus, meia)', 'range', 'step="1" min="0" max="180"') +
    campo(t.id, 'velocidade_min', 'Velocidade mín. (m/s)', 'number', 'step="0.25" min="0" max="50"') +
    campo(t.id, 'velocidade_max', 'Velocidade máx. (m/s)', 'number', 'step="0.25" min="0" max="50"') +
    campo(t.id, 'gravidade', 'Gravidade (m/s², para baixo)', 'number', 'step="0.5" min="-50" max="50"') +
    campo(t.id, 'tamanho_min', 'Tamanho mín. (m)', 'number', 'step="0.01" min="0.005" max="2"') +
    campo(t.id, 'tamanho_max', 'Tamanho máx. (m)', 'number', 'step="0.01" min="0.005" max="2"') +
    campo(t.id, 'tamanho_fim', 'Tamanho no fim (× o inicial)', 'number', 'step="0.1" min="0" max="10"') +
    campo(t.id, 'cor_inicio', 'Cor no início', 'color') + campo(t.id, 'cor_fim', 'Cor no fim', 'color') +
    campo(t.id, 'opacidade_inicio', 'Opacidade no início', 'range', 'step="0.05" min="0" max="1"') +
    campo(t.id, 'opacidade_fim', 'Opacidade no fim', 'range', 'step="0.05" min="0" max="1"') +
    campo(t.id, 'semente', 'Semente', 'number', `step="1" min="0" max="${C.MAX.semente}"`) +
    `<button class="volta" data-volta="${esc(t.id)}">${rotuloVolta}</button>` +
    (t.nota ? `<p class="nota-pequena">${esc(t.nota)}</p>` : '') + '</fieldset>';
}
export function htmlAlvo(comp) {
  if (!comp.alvo) return `<fieldset class="eft"><legend>Alvo de treinamento</legend><button class="volta" data-alvo-novo>+ pôr o alvo</button></fieldset>`;
  if (comp.alvo.tipo !== 'boneco') return `<p class="nota-pequena">Alvo de tipo "${esc(comp.alvo.tipo)}" desconhecido: conservado, não desenhado.</p>`;
  return `<fieldset class="eft"><legend><label><input type="checkbox" data-t="alvo" data-k="ligado"> Alvo de treinamento</label> <small>boneco</small></legend>` +
    campo('alvo', 'distancia', 'Distância à frente (m)', 'number', 'step="0.05" min="0.3" max="20"') +
    campo('alvo', 'lateral', 'Para o lado (m, + = direita)', 'number', 'step="0.05" min="-10" max="10"') +
    campo('alvo', 'altura', 'Altura (m)', 'number', 'step="0.05" min="0.3" max="5"') +
    campo('alvo', 'raio', 'Raio do corpo (m)', 'number', 'step="0.01" min="0.05" max="2"') +
    `<button class="volta" data-volta="alvo">↺ voltar para o padrão</button>` +
    `<p class="nota-pequena">Distância "regra": o herói para a 2,0 m do monstro ao chegar perto (cliente: alcance 2,4 − folga 0,4); o servidor aceita até 4,2 m. Altura e raio: proposta.</p></fieldset>`;
}
export const htmlAcerto = (comp) => (C.acerto(comp)
  ? `<fieldset class="eft"><legend>Acerto</legend>${campo('acerto', 'em', 'Em (% do clipe)', 'number', 'step="0.5" min="-100" max="200"')}<button class="volta" data-volta="acerto">↺ voltar para a regra</button></fieldset>`
  : '');
export const htmlAdicionar = () => `<div class="linha-ef"><button data-novo="rastro">+ rastro</button><button data-novo="rajada">+ rajada</button></div>`;
