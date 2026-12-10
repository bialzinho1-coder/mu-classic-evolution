// Bancada de Animação: os EFEITOS NO MESMO REGISTRO das medidas do golpe (rodada 8), em JavaScript puro (navegador e Node).
//
// O diagnóstico do rastro (rastro.js diagnosticar), do alvo e da rajada (rajada.js diagnosticarRajadas) continua dando os
// textos da tela; com a lista "med" ele também entrega as medidas cruas, dentro ou fora, na mesma passada (nenhuma conta a
// mais). Aqui elas viram registros no formato de perfis.js registros() (QUALITY_STANDARDS.md §1):
//   { metrica, nome, alvo, valor, unidade, esperado, tolerancia, classe, gravidade, estado, evidencia, sugestao,
//     origem_do_limite, provisorio, conta, nao_prova, data, ferramenta, grupo: 'efeito' }
// esperado e tolerância vêm SÓ do perfil de efeito (perfis/efeito_ataque_fisico.json), cada um com a fonte. "erro objetivo"
// só nos itens de CONTRATO (CONTRATO abaixo); em qualquer outro item o código rebaixa para "aviso técnico", diga o perfil o
// que disser: limite proposto pela bancada nunca é erro objetivo.

import { MEDIDA, dentro, contagem } from './perfis.js';
import { FPS } from './golpe.js';
import { diagnosticar } from './rastro.js';
import { diagnosticarRajadas } from './rajada.js';

export const FERRAMENTA_EFEITO = 'Tools/Bancada rodada 8 (pagina/efeitos_registro.js, rastro.js, rajada.js)';
export const FORMATO_PERFIL_EFEITO = 'bancada-perfil-efeito';
/** Itens de contrato da composição: os únicos que podem ser "erro objetivo". */
export const CONTRATO = new Set(['efeito.ancoras_resolvem', 'efeito.janela_no_clipe', 'rajada.dispara']);

/** O catálogo das medidas de efeito: nome, unidade, a conta e o que ela NÃO prova. */
export const METRICAS_EFEITO = {
  'efeito.ancoras_resolvem': { nome: 'Âncoras que não resolvem', unidade: 'âncoras', conta: 'quantas âncoras de tipo conhecido não dão ponto no herói montado (quadro 0), mais as de tipo desconhecido com efeito dependendo delas', naoProva: 'que a âncora está no lugar bonito' },
  'efeito.janela_no_clipe': { nome: 'Janela do rastro fora do clipe ou invertida', unidade: 'problemas', conta: '1 se início ou fim fora de 0–100%, mais 1 se o fim não vem depois do início', naoProva: 'que a janela é a certa para o golpe' },
  'rajada.dispara': { nome: 'Rajada que não dispara', unidade: 'problemas', conta: '1 se o evento não existe, o contato ou a âncora no alvo pedem o alvo ligado, falta a arma do contato, ou o disparo cai fora do clipe', naoProva: 'que a rajada aparece bem' },
  'efeito.lamina_da_arma': { nome: 'Armas na lâmina padrão', unidade: 'armas', conta: 'quantas armas das âncoras não têm malha e caíram no BladeAxis do jogo (0,1 a 1,0)', naoProva: 'que a lâmina padrão está errada' },
  'rastro.acerto_na_janela': { nome: 'Acerto fora da janela do rastro', unidade: '% do clipe', conta: 'quanto o acerto (fração do evento) fica antes do início ou depois do fim da janela; 0 = dentro', naoProva: 'que o rastro lê no acerto pela câmera do jogo' },
  'rastro.ponta_lenta': { nome: 'Ponta quase parada na janela', unidade: '% da janela', conta: 'parte da janela do rastro com a ponta da lâmina abaixo de LIMITES_EFEITO.ponta_lenta (m/s do jogo, amostras de 1/120 s)', naoProva: 'que o rastro é bonito; só que há trecho de fita quase parada' },
  'rastro.sobra': { nome: 'Rastro depois do fim do clipe', unidade: 's', conta: 'fim × duração + persistência − duração (0 se cabe)', naoProva: 'como o jogo emenda o próximo golpe' },
  'alvo.atravessa_antes': { nome: 'Lâmina entra no alvo antes do acerto', unidade: 'ms', conta: 'acerto − primeiro instante em que a parte que corta (0,35 à ponta) fica dentro do cilindro do alvo (0 se não entra antes)', naoProva: 'que o jogo mostra a lâmina dentro do monstro: o corpo do alvo é um cilindro' },
  'rajada.atraso': { nome: 'Rajada longe do acerto', unidade: 'ms', conta: '|disparo − acerto| (ms do clipe a 1×)', naoProva: 'que o impacto "sente" no quadro certo' },
  'rajada.longe_da_lamina': { nome: 'Rajada longe da lâmina', unidade: 'm', conta: 'menor distância do ponto de disparo à lâmina inteira (cabo à ponta) das armas do lado, no disparo', naoProva: 'que a rajada parece sair do golpe' },
  'rajada.fora_do_alvo': { nome: 'Rajada longe da superfície do alvo', unidade: 'm', conta: 'distância com sinal do ponto de disparo ao cilindro do alvo (negativo = dentro)', naoProva: 'que as partículas são vistas: ver o texto "sai do corpo"' },
  'rajada.sobra': { nome: 'Partículas depois do fim do clipe', unidade: 's', conta: 'disparo + vida − duração (0 se cabe)', naoProva: 'como fica a emenda com o próximo golpe no jogo' },
  'rajada.quantidade': { nome: 'Partículas da rajada', unidade: 'partículas', conta: 'quantidade da rajada', naoProva: 'o custo no jogo (o Godot desenha diferente)' },
  'rajada.tamanho_max': { nome: 'Maior partícula', unidade: 'm', conta: 'tamanho_max × max(1, tamanho_fim)', naoProva: 'que a partícula é grande demais para o olho' },
  'rajada.tamanho_min': { nome: 'Menor partícula', unidade: 'm', conta: 'tamanho_min', naoProva: 'que a partícula some no jogo (depende da câmera)' },
  'efeito.soma_particulas': { nome: 'Soma das partículas', unidade: 'partículas', conta: 'soma das quantidades das rajadas ligadas contra o teto do desenho da bancada', naoProva: 'nada sobre o jogo: o teto é da bancada' },
  'artistico.efeito': { nome: 'Beleza e leitura do efeito', unidade: '', conta: 'só o olho do Diretor (aprovar, reprovar, nota em texto); a aparência final só no jogo', naoProva: '—' },
};

/**
 * Mede os efeitos da composição no clipe montado: { avisos (os textos de sempre), medidas: [{ metrica, valor, evidencia }] }.
 * A mesma passada dos diagnósticos (diagnosticar + diagnosticarRajadas); mais o item artístico.
 */
export function medirEfeitos(ctx, comp) {
  const medidas = [];
  const avisos = [...diagnosticar(ctx, comp, medidas), ...diagnosticarRajadas(ctx, comp, medidas)];
  medidas.push({ metrica: 'artistico.efeito', valor: null, evidencia: { quadro: null, pct: null, s: null } });
  return { avisos, medidas };
}

/** O perfil de efeito de um clipe: [nome, perfil] do primeiro perfil de efeito cujo clipes_padrao casa, ou [null, null]. */
export function perfilDeEfeito(todos, clipe) {
  for (const [nome, p] of todos) {
    if (p?.formato !== FORMATO_PERFIL_EFEITO) continue;
    try { if (new RegExp(p.aplica_a?.clipes_padrao ?? '$^').test(clipe)) return [nome, p]; } catch { /* padrão ruim: não casa */ }
  }
  return [null, null];
}

/** A entrada do perfil para uma medida (a mais específica: com trilha/lado igual, depois a geral) ou null. */
function entrada(perfil, m) {
  const metricas = perfil?.metricas;
  const lista = metricas && Object.hasOwn(metricas, m.metrica) ? metricas[m.metrica] : null;
  if (!lista) return null;
  const itens = Array.isArray(lista) ? lista : [lista];
  return itens.find((e) => ['trilha', 'lado'].every((k) => e[k] === undefined || e[k] === m.evidencia?.[k])) || null;
}

/**
 * Os registros dos efeitos (mesmo formato do golpe). alvo: { clipe, ..., composicao, revisao }. Classe: a do perfil, com a
 * trava do contrato (só CONTRATO pode ser "erro objetivo"); sem entrada com fonte: "medida" (só o valor).
 */
export function registrosDeEfeito(medidas, perfil, alvo, data) {
  return medidas.map((m) => {
    const cat = METRICAS_EFEITO[m.metrica] || { nome: m.metrica, unidade: '', conta: '—', naoProva: '—' };
    const e = entrada(perfil, m);
    const temFonte = !!(e && typeof e.fonte === 'string' && e.fonte);
    let classe = m.metrica.startsWith('artistico.') ? 'avaliação artística' : temFonte ? (e.classe || 'aviso técnico') : MEDIDA;
    let notaClasse = null;
    if (classe === 'erro objetivo' && !CONTRATO.has(m.metrica)) { classe = 'aviso técnico'; notaClasse = 'o perfil pedia "erro objetivo", mas só item de contrato pode ser: rebaixado para aviso técnico'; }
    const r = { metrica: m.metrica, nome: cat.nome, alvo, valor: m.valor, unidade: cat.unidade,
      esperado: classe === MEDIDA ? null : e?.esperado ?? null, tolerancia: classe === MEDIDA || !e ? null : (e.tolerancia ?? 0), classe, gravidade: null, estado: 'sem referência',
      evidencia: { ...m.evidencia, quadro: typeof m.evidencia?.s === 'number' ? Math.round(m.evidencia.s * FPS) : null }, sugestao: '', origem_do_limite: classe === MEDIDA ? null : e?.fonte ?? null, provisorio: classe === MEDIDA || !e ? null : e.provisorio === true,
      conta: cat.conta, nao_prova: cat.naoProva, data, ferramenta: FERRAMENTA_EFEITO, grupo: 'efeito', ...(notaClasse ? { nota_classe: notaClasse } : {}) };
    if (classe === 'avaliação artística') { r.estado = 'só o Diretor'; r.esperado = e?.esperado ?? 'veredito do Diretor (aprovacoes.json)'; return r; }
    if (m.valor === null || m.valor === undefined) { r.estado = classe === MEDIDA ? 'sem referência' : 'sem valor'; return r; }
    if (classe === MEDIDA) return r;
    const d = dentro(m.valor, e.esperado, e.tolerancia);
    if (d === null) return r;
    r.estado = d ? 'dentro' : 'fora';
    r.gravidade = d ? 0 : classe === 'erro objetivo' ? 2 : 1;
    if (!d) r.sugestao = e.sugestao || '';
    return r;
  });
}

/** Golpe + efeitos numa lista só, com a mesma contagem (perfis.js contagem). */
export function juntar(golpe, efeito) {
  const registros = [...golpe.map((r) => ({ ...r, grupo: r.grupo || 'golpe' })), ...efeito];
  return { registros, contagem: contagem(registros) };
}

/** A chave de um registro para comparar versões: métrica + trilha/lado/arma/junta. */
export const chaveDoRegistro = (r) => [r.metrica, r.evidencia?.trilha, r.evidencia?.lado, r.evidencia?.arma, r.evidencia?.junta].filter((x) => x !== undefined && x !== null).join('|');
/** Quanto o valor passa do esperado (0 = dentro; null = sem como dizer). */
export function excesso(r) {
  if (typeof r.valor !== 'number' || !r.esperado || typeof r.esperado !== 'object') return null;
  const tol = typeof r.tolerancia === 'number' ? r.tolerancia : 0;
  if (typeof r.esperado.valor === 'number') return Math.max(0, Math.abs(r.valor - r.esperado.valor) - tol);
  let x = 0;
  if (typeof r.esperado.min === 'number') x = Math.max(x, r.esperado.min - tol - r.valor);
  if (typeof r.esperado.max === 'number') x = Math.max(x, r.valor - r.esperado.max - tol);
  return Math.max(0, x);
}
