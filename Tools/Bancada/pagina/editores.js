// Bancada de Animação: os EDITORES do painel de efeitos (rastro, rajada, alvo, acerto): o HTML de cada bloco e a ida e
// volta entre o valor da composição e o campo da tela. Sem estado: trilhas.js monta, lê e aplica.
// Cada campo é <input|select data-t="id da trilha | alvo | acerto" data-k="chave">, com a origem do valor ao lado.

import * as C from './composicao.js';
import { FORMAS, FAIXA_DA_CURVA } from './curvas.js';

export const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const PCT = ['inicio', 'fim', 'em', 'solto'];          // fração do clipe, na tela em %
const INTEIROS = ['quantidade', 'semente'];

/** O { valor, origem } por trás do campo (ou null). */
export function objetoDo(comp, tid, k) {
  if (tid === 'alvo') return comp.alvo?.[k] ?? null;
  if (tid === 'acerto') return C.acerto(comp)?.em ?? null;
  const t = comp.trilhas.find((x) => x.id === tid);
  if (!t) return null;
  if (t.bloco === 'clarao' && k === 'desde') return null;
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

// ---- a CURVA num campo de texto: "t valor [forma]; t valor [forma]; …" (t em s de tempo real, vírgula ou ponto) -----------
const numTexto = (x) => String(x).replace('.', ',');
/** chaves [[t, v, forma?]] -> "0 1,6; 0,2 0" (a forma só aparece quando não é linear) */
export const curvaParaTexto = (chaves) => chaves.map((k) => `${numTexto(k[0])} ${numTexto(k[1])}${k.length === 3 && k[2] !== 'linear' ? ' ' + k[2] : ''}`).join('; ');
/** o texto do campo -> chaves, ou null se não dá para ler (quem valida as faixas e a ordem é composicao.js validar) */
export function textoParaCurva(texto) {
  const partes = String(texto).split(';').map((p) => p.trim()).filter(Boolean);
  if (!partes.length || partes.length > FAIXA_DA_CURVA.chaves_max) return null;
  const out = [];
  for (const p of partes) {
    const x = p.split(/\s+/);
    if (x.length < 2 || x.length > 3) return null;
    const t = Number(x[0].replace(',', '.')), v = Number(x[1].replace(',', '.'));
    if (!Number.isFinite(t) || !Number.isFinite(v) || (x.length === 3 && !FORMAS.includes(x[2]))) return null;
    out.push(x.length === 3 ? [t, v, x[2]] : [t, v]);
  }
  return out;
}

const campo = (tid, k, rot, tipo, extra = '') =>
  `<label class="efc">${rot} <input data-t="${esc(tid)}" data-k="${k}" type="${tipo}" ${extra}><small data-o="${esc(tid)}|${k}"></small></label>`;
const legenda = (t, extra) => `<legend><label><input type="checkbox" data-t="${esc(t.id)}" data-k="ligado"> ${esc(t.id)}</label> ${extra}` +
  `<button class="remove" data-remove="${esc(t.id)}" title="tirar este efeito da composição">✕</button></legend>`;

/**
 * A linha "o jogo liga este rastro hoje?": pelo estado CALCULADO (calc: composicao.js rastroNoJogoHoje), com o motivo;
 * sem cálculo (índice sem a regra lida), pelo campo do arquivo, dito como tal. Campo ≠ calculado: diz que vale o calculado.
 */
export function htmlNoJogo(t, calc) {
  if (!calc || calc.liga === null)
    return `<p class="nota-pequena">${t.no_jogo_hoje ? 'O arquivo diz que o jogo liga este rastro' : '<b>O arquivo diz que o jogo não liga este rastro</b>'} (não calculado: ${esc(calc?.motivo || 'falta a regra lida do jogo')}).</p>`;
  return `<p class="nota-pequena">${calc.liga ? 'O jogo liga este rastro hoje' : '<b>O jogo hoje não liga este rastro</b>'}: ${esc(calc.motivo)}.` +
    (calc.liga !== t.no_jogo_hoje ? ` O arquivo diz no_jogo_hoje ${t.no_jogo_hoje}: fica como está, vale o calculado.` : '') + '</p>';
}
export function htmlRastro(t, comp, rotuloVolta, calc = null) {
  const de = C.ancora(comp, t.de);
  return `<fieldset class="eft">${legenda(t, `<small>rastro · ${esc(t.de)} → ${esc(t.ate)}</small>`)}` +
    htmlNoJogo(t, calc) +
    campo(t.id, 'inicio', 'Início (% do clipe)', 'number', 'step="0.5" min="-100" max="200"') +
    campo(t.id, 'fim', 'Fim (% do clipe)', 'number', 'step="0.5" min="-100" max="200"') +
    campo(t.id, 'persistencia', 'Persistência (s)', 'number', 'step="0.01" min="0.01" max="2"') +
    (de?.ponto === 'lamina' ? campo(t.id, 'desde', 'Começa na lâmina (0 cabo, 1 ponta)', 'number', 'step="0.05" min="0" max="1"') : '') +
    campo(t.id, 'cor', 'Cor', 'color') +
    campo(t.id, 'opacidade', 'Opacidade', 'range', 'step="0.05" min="0" max="1"') +
    campo(t.id, 'forca', 'Força', 'range', 'step="0.1" min="0" max="4"') +
    `<label class="efc" title="o jogo passa a cor pelo WeaponTrail.Vivid antes de desenhar (mesma matiz, mais saturação); a cor do arquivo continua sendo a da habilidade"><input type="checkbox" data-t="${esc(t.id)}" data-k="saturar"> Saturar a cor (rastro de habilidade)<small data-o="${esc(t.id)}|saturar"></small></label>` +
    campo(t.id, 'miolo', 'Miolo branco (0 a 2)', 'number', `step="0.05" min="${C.FAIXA_V12.miolo[0]}" max="${C.FAIXA_V12.miolo[1]}"`) +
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
    `<p class="nota-pequena">${t.no_jogo_hoje ? 'O arquivo diz que o jogo solta estas partículas hoje.' : '<b>Pelo arquivo, o jogo hoje não solta partícula aqui (proposta).</b>'} Não é calculado: o jogo não lê rajada de composição.</p>` +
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
/** opções do "onde" do clarão: só as âncoras da composição (o contato da lâmina é reservado para a F2-E3) */
const opcoesAncora = (t, comp) => comp.ancoras.map((a) => `<option value="${esc(a.id)}"${a.id === t.onde.ancora ? ' selected' : ''}>âncora ${esc(a.id)}</option>`).join('');
/**
 * O clarão (F2-E2): só a luz. Quando (preso ao acerto com atraso, ou solto), onde (âncora; a luz fica parada no ponto do
 * disparo), cor, alcance e a energia no tempo (a curva num campo de texto: "s valor [sai_cubica]; …").
 */
export function htmlClarao(t, comp, rotuloVolta) {
  const preso = !!t.quando.evento;
  return `<fieldset class="eft">${legenda(t, '<small>clarão (só a luz)</small>')}` +
    `<p class="nota-pequena">${t.no_jogo_hoje ? 'O arquivo diz que o jogo acende esta luz hoje.' : '<b>Pelo arquivo, o jogo hoje não acende luz aqui (proposta).</b>'} Não é calculado: o jogo não lê clarão de composição. No jogo a luz só existe nas qualidades Alto e Ultra; aqui a esfera é um marcador (raio = alcance, opacidade = energia), não a luz.</p>` +
    (preso
      ? `<p class="nota-pequena">Preso ao evento <b>${esc(t.quando.evento)}</b> (arrastar o acerto leva o clarão junto).</p>` +
        campo(t.id, 'atraso', 'Atraso depois do evento (ms do clipe a 1×)', 'number', 'step="1" min="-2000" max="2000"') +
        `<button class="volta" data-soltar="${esc(t.id)}">soltar do acerto</button>`
      : campo(t.id, 'solto', 'Acende em (% do clipe)', 'number', 'step="0.5" min="-100" max="200"') +
        `<button class="volta" data-prender="${esc(t.id)}">prender ao acerto</button>`) +
    `<label class="efc">Onde <select data-t="${esc(t.id)}" data-k="onde_ancora">${opcoesAncora(t, comp)}</select></label>` +
    campo(t.id, 'cor', 'Cor da luz', 'color') +
    campo(t.id, 'alcance', 'Alcance (m)', 'number', `step="0.25" min="0.25" max="${C.FAIXA_V12.alcance_max}"`) +
    `<label class="efc" title="uma chave por ponto e vírgula: segundos de tempo real desde o disparo, a energia, e a forma do trecho que começa ali (linear se não disser, ou sai_cubica)">Energia no tempo (s valor [forma]; …) <input data-t="${esc(t.id)}" data-k="energia" type="text" size="26" spellcheck="false"><small data-o="${esc(t.id)}|energia"></small></label>` +
    `<p class="nota-pequena">Energia: de ${C.FAIXA_V12.energia[0]} a ${C.FAIXA_V12.energia[1]}; tempo em s reais (não anda com a velocidade do golpe), de ${FAIXA_DA_CURVA.t_min} a ${FAIXA_DA_CURVA.t_max}, crescente. Para a luz apagar aos poucos a última chave vale 0.</p>` +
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
export const htmlAdicionar = () => `<div class="linha-ef"><button data-novo="rastro">+ rastro</button><button data-novo="rajada">+ rajada</button><button data-novo="clarao" title="a luz de um clarão no acerto (proposta: o ataque normal do jogo não acende luz)">+ clarão</button></div>`;
