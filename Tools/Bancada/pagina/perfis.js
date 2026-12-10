// Bancada de Animação: REGISTRO DE AVALIAÇÃO, PERFIL E COMPARAÇÃO (rodada 7), em JavaScript puro (navegador e Node).
//
// Cada medida do golpe (golpe.js) vira um registro no formato de Documentation/Producao/QUALITY_STANDARDS.md §1:
//   { metrica, nome, alvo, valor, unidade, esperado, tolerancia, classe, gravidade, estado, evidencia, sugestao,
//     origem_do_limite, provisorio, data, ferramenta }
// esperado e tolerância vêm SÓ do perfil (Tools/Bancada/perfis/<tipo de movimento>.json), cada valor com a fonte. Onde o
// perfil não tem valor: classe "medida", estado "sem referência", gravidade null (só o valor, sem cor, fora da contagem
// de dentro/fora; QUALITY_STANDARDS.md §2 e §3.5). Nenhum limite é inventado aqui.
// As três classes do Diretor só aparecem com esperado que tem fonte (ou no item artístico): "erro objetivo" (regra do
// jogo, lida do código: perfis/regras_do_jogo.json, vale para todo golpe), "aviso técnico" (tolerância provisória do
// perfil), "avaliação artística" (só o Diretor: nunca recebe número automático). Sem nota agregada.

import { LADOS, JUNTAS_PICO, FPS } from './golpe.js';
import { textoENumeros, DISPOSITIVOS } from './composicao.js';

export const FERRAMENTA = 'Tools/Bancada rodada 7 (pagina/golpe.js, pagina/perfis.js)';
export const CLASSES = ['erro objetivo', 'aviso técnico', 'avaliação artística'];
/** A classe de quem não tem esperado com fonte: só o valor. */
export const MEDIDA = 'medida';
export const FORMATO_REF = 'bancada-medidas';
export const VERSAO_REF = 2;
export const NOME_REF = /^[A-Za-z0-9_-]{1,60}$/;
/** O arquivo de regras gerais do jogo (vale para todo golpe; não é um perfil de movimento). */
export const REGRAS = 'regras_do_jogo';

/**
 * O catálogo: como cada medida é calculada (conta) e o que ela NÃO prova. porArma: um registro por arma montada;
 * porJunta: um por junta e lado. classe: a padrão (o perfil pode dizer outra).
 */
export const METRICAS = {
  'trajetoria.comprimento': { nome: 'Caminho da ponta', unidade: 'm', porArma: true, classe: 'aviso técnico',
    conta: 'soma das distâncias entre amostras seguidas da ponta da lâmina (1/120 s, m do jogo)', naoProva: 'que o arco é bonito ou legível' },
  'trajetoria.velocidade_max': { nome: 'Velocidade máxima da ponta', unidade: 'm/s', porArma: true, classe: 'aviso técnico',
    conta: 'maior |Δp|/Δt da ponta, diferença central entre amostras de 1/120 s, a 1×', naoProva: 'que o golpe "pesa"; nenhuma referência humana de velocidade de ponta foi conferida' },
  'trajetoria.alcance_max': { nome: 'Alcance da ponta à frente', unidade: 'm', porArma: true, classe: 'aviso técnico',
    conta: 'maior x da ponta (+X = frente do herói, a partir dos pés), no clipe inteiro', naoProva: 'que o golpe acerta: o alvo do jogo fica a 2,0 m (centro), não na ponta' },
  'fases.inicio_execucao': { nome: 'Início da execução', unidade: '% do clipe', classe: 'aviso técnico',
    conta: 'por arma, o trecho com velocidade da ponta ≥ alfa × pico do clipe que contém o acerto (ou o que termina mais perto antes); o golpe: o primeiro início das armas', naoProva: 'que a antecipação lê bem pela câmera do jogo' },
  'fases.fim_execucao': { nome: 'Fim da execução', unidade: '% do clipe', classe: 'aviso técnico',
    conta: 'o fim do mesmo trecho; o golpe: o último fim das armas (a execução do golpe é a união)', naoProva: 'que o corte termina no lugar certo para o olho' },
  'fases.antecipacao': { nome: 'Antecipação', unidade: 'ms', classe: 'aviso técnico', conta: 'do começo do clipe ao início da execução (ms a 1×)', naoProva: 'que a antecipação lê; as proporções do MU só o vídeo compara' },
  'fases.execucao': { nome: 'Execução', unidade: 'ms', classe: 'aviso técnico', conta: 'do início ao fim da execução do golpe (união das armas; ms a 1×)', naoProva: 'que o corte é rápido o bastante para o olho' },
  'fases.execucao_arma': { nome: 'Execução da arma', unidade: 'ms', porArma: true, classe: 'aviso técnico', conta: 'o trecho de execução de cada arma (ms a 1×); a evidência traz início e fim', naoProva: 'que as duas armas estão bem encadeadas' },
  'fases.recuperacao': { nome: 'Recuperação', unidade: 'ms', classe: 'aviso técnico', conta: 'do fim da execução ao fim do clipe (ms a 1×)', naoProva: 'que a volta é natural' },
  'fases.pose_segurada': { nome: 'Pose segurada', unidade: 'ms', classe: 'aviso técnico',
    conta: 'maior trecho da recuperação com TODAS as pontas abaixo de beta (m/s, do perfil), de pelo menos segurar_min_s', naoProva: 'que a pose segurada é a do MU' },
  'regra.acerto_antes_do_corte': { nome: 'Acerto antes do corte por andar', unidade: '% do clipe', classe: 'erro objetivo',
    conta: 'o acerto da regra (ImpactFraction) em % do clipe, contra o ponto em que andar pode cortar o golpe (Game.cs ActionCutPoint)', naoProva: 'nada sobre a aparência' },
  'regra.fim_execucao_antes_do_corte': { nome: 'Fim da execução antes do corte por andar', unidade: '% do clipe', classe: 'erro objetivo',
    conta: 'o fim da execução do golpe em % do clipe, contra Game.cs ActionCutPoint (ANIMATION_BIBLE.md §4: t_fim ≤ corte)', naoProva: 'nada sobre a aparência; depende de alfa' },
  'sincronia.desde_inicio': { nome: 'Acerto − início da execução', unidade: 'ms', porArma: true, classe: 'aviso técnico',
    conta: 'o acerto menos o início da execução (ms a 1×), por arma e do golpe', naoProva: 'que o impacto "sente" no quadro certo' },
  'sincronia.ate_fim': { nome: 'Fim da execução − acerto', unidade: 'ms', porArma: true, classe: 'aviso técnico',
    conta: 'o fim da execução menos o acerto (ms a 1×; negativo = a execução acabou antes do acerto), por arma e do golpe', naoProva: 'que o impacto "sente" no quadro certo' },
  'sincronia.pico': { nome: 'Pico de velocidade − acerto', unidade: 'ms', porArma: true, classe: 'aviso técnico',
    conta: 'instante do pico de velocidade da ponta menos o acerto (ms a 1×; + = depois)', naoProva: 'que o impacto "sente" no quadro certo' },
  'sincronia.alcance': { nome: 'Alcance máximo − acerto', unidade: 'ms', porArma: true, classe: 'aviso técnico',
    conta: 'instante do maior x da ponta menos o acerto (ms a 1×; + = depois)', naoProva: 'que o golpe acerta o monstro' },
  'sincronia.perto': { nome: 'Mais perto do alvo − acerto', unidade: 'ms', porArma: true, classe: 'aviso técnico',
    conta: 'instante em que a parte que corta (0,35 à ponta) fica mais perto do corpo do alvo, no clipe inteiro, menos o acerto (ms a 1×)', naoProva: 'nada sem o alvo ligado; o corpo é um cilindro' },
  'sincronia.lamina_alvo_no_acerto': { nome: 'Lâmina ao alvo no acerto', unidade: 'm', porArma: true, classe: 'aviso técnico',
    conta: 'distância com sinal da parte que corta (0,35 à ponta) ao cilindro do alvo no instante do acerto (negativo = dentro)', naoProva: 'que o jogo mostra o golpe passando no monstro: o servidor aceita o acerto até 4,2 m' },
  'continuidade.pose': { nome: 'Fim do golpe → Idle: maior giro', unidade: 'graus', classe: 'aviso técnico',
    conta: 'maior ângulo entre as rotações LOCAIS de cada junta principal no último quadro do clipe e no primeiro do Idle da postura (nos laços: último × primeiro do próprio clipe)', naoProva: 'como fica a mistura do Godot (0,05 s a 0,22 s de troca); a bancada não mistura clipes' },
  'continuidade.quadril': { nome: 'Fim do golpe → Idle: quadril', unidade: 'cm', classe: 'aviso técnico',
    conta: 'distância da junta Hips (mundo do modelo, cm do jogo) entre os mesmos dois quadros', naoProva: 'que o pé não desliza na troca' },
  'picos.velocidade': { nome: 'Velocidade angular máxima', unidade: 'graus/s', porJunta: true, classe: 'aviso técnico',
    conta: 'ângulo da rotação local da junta entre quadros vizinhos (1/30 s) ÷ Δt; o maior', naoProva: 'limite físico: a referência humana não foi conferida' },
  'picos.mudanca': { nome: 'Mudança brusca da velocidade angular', unidade: 'graus/s', porJunta: true, classe: 'aviso técnico',
    conta: 'maior |ω(k→k+1) − ω(k−1→k)| entre intervalos seguidos de 1/30 s (descritivo)', naoProva: 'que o tranco se vê; é sensível às chaves da animação' },
  'artistico.peso_e_leitura': { nome: 'Peso, leitura e ritmo do golpe', unidade: '', classe: 'avaliação artística',
    conta: 'só o olho do Diretor (aprovar, reprovar, nota em texto)', naoProva: '—' },
};

const pct = (s, T) => (s / T) * 100;
const ev = (s, T, extra = {}) => (s === null || s === undefined ? { quadro: null, pct: null, s: null, ...extra }
  : { quadro: Math.round(s * FPS), pct: pct(s, T), s, ...extra });

/** As medidas do golpe, sem avaliação: [{ metrica, valor, valor_pct?, evidencia }]. med: golpe.js medirGolpe(). */
export function medidas(med) {
  const T = med.duracao, out = [];
  const poe = (metrica, valor, evidencia, extra = {}) => out.push({ metrica, valor: valor ?? null, evidencia, ...extra });
  const tr = med.trajetoria.armas;
  for (const lado of LADOS) {
    const a = tr[lado];
    if (!a) continue;
    poe('trajetoria.comprimento', a.comprimento, ev(null, T, { arma: lado }));
    poe('trajetoria.velocidade_max', a.velMax.v, ev(a.velMax.s, T, { arma: lado }));
    poe('trajetoria.alcance_max', a.alcance.x, ev(a.alcance.s, T, { arma: lado }));
  }
  const F = med.fases;
  if (F?.ok) {
    poe('fases.inicio_execucao', pct(F.inicio, T), ev(F.inicio, T));
    poe('fases.fim_execucao', pct(F.fim, T), ev(F.fim, T));
    poe('fases.antecipacao', F.antecipacao * 1000, ev(0, T), { valor_pct: pct(F.antecipacao, T) });
    poe('fases.execucao', F.execucao * 1000, ev(F.inicio, T, { ate_pct: pct(F.fim, T) }), { valor_pct: pct(F.execucao, T) });
    for (const lado of LADOS) {
      const a = F.porArma[lado];
      if (a) poe('fases.execucao_arma', a.inicio === null ? null : (a.fim - a.inicio) * 1000, ev(a.inicio, T, { arma: lado, ate_pct: a.fim === null ? null : pct(a.fim, T), ...(a.motivo ? { motivo: a.motivo } : {}) }));
    }
    poe('fases.recuperacao', F.recuperacao * 1000, ev(F.fim, T), { valor_pct: pct(F.recuperacao, T) });
    poe('fases.pose_segurada', F.segurada ? F.segurada.duracao * 1000 : null, ev(F.segurada?.inicio ?? null, T, F.segurada ? { ate_pct: pct(F.segurada.fim, T) } : { motivo: F.motivoSegurada }),
      { valor_pct: F.segurada ? pct(F.segurada.duracao, T) : null });
    poe('regra.fim_execucao_antes_do_corte', pct(F.fim, T), ev(F.fim, T));
  }
  if (med.acerto !== null) poe('regra.acerto_antes_do_corte', pct(med.acerto, T), ev(med.acerto, T));
  if (med.sincronia) for (const lado of LADOS) {
    const s = med.sincronia[lado];
    if (!s) continue;
    poe('sincronia.pico', s.pico * 1000, ev(med.acerto + s.pico, T, { arma: lado }));
    poe('sincronia.alcance', s.alcance * 1000, ev(med.acerto + s.alcance, T, { arma: lado }));
    poe('sincronia.perto', s.perto ? s.perto.s * 1000 : null, ev(s.perto ? s.perto.em : null, T, { arma: lado, distancia: s.perto?.d ?? null }));
    poe('sincronia.lamina_alvo_no_acerto', s.noAcerto, ev(med.acerto, T, { arma: lado }));
    if (s.desdeInicio !== undefined) {
      poe('sincronia.desde_inicio', s.desdeInicio * 1000, ev(med.acerto - s.desdeInicio, T, { arma: lado }));
      poe('sincronia.ate_fim', s.ateFim * 1000, ev(med.acerto + s.ateFim, T, { arma: lado }));
    }
  }
  if (med.sincronia?.golpe) {
    const g = med.sincronia.golpe;
    poe('sincronia.desde_inicio', g.desdeInicio * 1000, ev(med.acerto - g.desdeInicio, T, { arma: 'golpe' }));
    poe('sincronia.ate_fim', g.ateFim * 1000, ev(med.acerto + g.ateFim, T, { arma: 'golpe' }));
  }
  const C = med.continuidade;
  if (C) {
    poe('continuidade.pose', C.maior?.graus ?? null, { quadro: null, pct: 100, s: T, junta: C.maior?.junta ?? null, com: C.com, tipo: C.tipo });
    poe('continuidade.quadril', C.quadril * 100, { quadro: null, pct: 100, s: T, com: C.com, tipo: C.tipo });
  }
  for (const p of med.picos) {
    const sMax = Math.min(T, (p.max.k + 1) / FPS);
    poe('picos.velocidade', p.max.v, { quadro: p.max.k + 1, pct: pct(sMax, T), s: sMax, junta: p.junta, lado: p.lado, intervalo: [p.max.k, p.max.k + 1] });
    const sM = p.mudanca.k === null ? null : Math.min(T, p.mudanca.k / FPS);
    poe('picos.mudanca', p.mudanca.v, { quadro: p.mudanca.k, pct: sM === null ? null : pct(sM, T), s: sM, junta: p.junta, lado: p.lado });
  }
  poe('artistico.peso_e_leitura', null, { quadro: null, pct: null, s: null });
  return out;
}

/** A entrada do perfil para uma medida (a mais específica: metrica + arma/junta/lado, depois só a metrica) ou null. */
export function entradaDoPerfil(perfil, m) {
  const metricas = perfil?.metricas;
  const lista = metricas && Object.hasOwn(metricas, m.metrica) ? metricas[m.metrica] : null;
  if (!lista) return null;
  const itens = Array.isArray(lista) ? lista : [lista];
  const casa = (e) => ['arma', 'junta', 'lado'].every((k) => e[k] === undefined || e[k] === m.evidencia?.[k]);
  return itens.find(casa) || null;
}
/** Dentro (true), fora (false) ou sem como dizer (null). esperado: { min?, max? } ou { valor }; tolerancia: número. */
export function dentro(valor, esperado, tolerancia = 0) {
  if (typeof valor !== 'number' || !esperado) return null;
  const tol = typeof tolerancia === 'number' ? tolerancia : 0;
  if (typeof esperado.valor === 'number') return Math.abs(valor - esperado.valor) <= tol + 1e-12;
  if (typeof esperado.min === 'number' && valor < esperado.min - tol - 1e-12) return false;
  if (typeof esperado.max === 'number' && valor > esperado.max + tol + 1e-12) return false;
  return typeof esperado.min === 'number' || typeof esperado.max === 'number' ? true : null;
}

/**
 * Os registros de avaliação: medidas + regras do jogo + perfil. alvo: { clipe, nome_no_jogo, postura, armas, modelo };
 * data: AAAA-MM-DD; regras: perfis/regras_do_jogo.json (valem para todo golpe e vêm antes do perfil).
 * Classe: a da entrada com fonte (regras ou perfil); sem entrada, "medida" (só o valor). Gravidade: 0 dentro; fora: 2 se
 * "erro objetivo", 1 nas outras; medida sem referência e artístico: null (sem cor).
 */
export function registros(med, perfil, alvo, data, regras = null) {
  return medidas(med).map((m) => {
    const cat = METRICAS[m.metrica], e = entradaDoPerfil(regras, m) || entradaDoPerfil(perfil, m);
    const classe = cat.classe === 'avaliação artística' ? cat.classe : e && typeof e.fonte === 'string' && e.fonte ? (e.classe || cat.classe) : MEDIDA;
    const r = { metrica: m.metrica, nome: cat.nome, alvo, valor: m.valor, unidade: cat.unidade, ...(m.valor_pct !== undefined ? { valor_pct: m.valor_pct } : {}),
      esperado: classe === MEDIDA ? null : e?.esperado ?? null, tolerancia: classe === MEDIDA || !e ? null : (e.tolerancia ?? 0), classe, gravidade: null, estado: 'sem referência',
      evidencia: m.evidencia, sugestao: '', origem_do_limite: classe === MEDIDA ? null : e?.fonte ?? null, provisorio: classe === MEDIDA || !e ? null : e.provisorio === true,
      conta: cat.conta, nao_prova: cat.naoProva, data, ferramenta: FERRAMENTA };
    if (classe === 'avaliação artística') { r.estado = 'só o Diretor'; r.esperado = e?.esperado ?? 'veredito do Diretor (aprovacoes.json)'; return r; }
    if (m.valor === null) { r.estado = classe === MEDIDA ? 'sem referência' : 'sem valor'; return r; }
    if (classe === MEDIDA) return r;
    const d = dentro(m.valor, e.esperado, e.tolerancia);
    if (d === null) return r;
    r.estado = d ? 'dentro' : 'fora';
    r.gravidade = d ? 0 : classe === 'erro objetivo' ? 2 : 1;
    if (!d) r.sugestao = e.sugestao || '';
    return r;
  });
}
/**
 * Resumo por contagem (QUALITY_STANDARDS.md §3: nunca nota): { dentro, fora, erros_objetivos, sem_valor, medidas
 * (sem referência), artistico }. Só "dentro" e "fora" são avaliação; "medidas" fica fora dela.
 */
export function contagem(regs) {
  const n = { dentro: 0, fora: 0, erros_objetivos: 0, sem_valor: 0, medidas: 0, artistico: 0 };
  for (const r of regs) {
    if (r.classe === 'avaliação artística') n.artistico++;
    else if (r.classe === MEDIDA) n.medidas++;
    else if (r.estado === 'dentro') n.dentro++;
    else if (r.estado === 'fora') { n.fora++; if (r.classe === 'erro objetivo') n.erros_objetivos++; }
    else n.sem_valor++;
  }
  return n;
}
/** A linha da contagem, igual no comando e na página. */
export const textoContagem = (c) => `${c.dentro} dentro, ${c.fora} fora (${c.erros_objetivos} erro objetivo)${c.sem_valor ? `, ${c.sem_valor} sem valor` : ''}, ${c.medidas} medidas sem referência, ${c.artistico} artístico (só o Diretor). Sem nota agregada.`;
/** A etiqueta curta da classe (comando e página). */
export const etiqueta = (classe) => ({ 'erro objetivo': 'erro objetivo', 'aviso técnico': 'aviso técnico', 'avaliação artística': 'artístico', [MEDIDA]: 'medida' }[classe] || classe);

// ==== referência e comparação ===============================================================================================
/** Chave de uma medida na comparação: metrica + arma/junta/lado. */
export const chave = (m) => [m.metrica, m.evidencia?.arma, m.evidencia?.junta, m.evidencia?.lado].filter((x) => x !== undefined && x !== null).join('|');

/** O alvo como a referência guarda: { ligado, distancia, lateral, altura, raio } (números) ou null. */
export const alvoDaReferencia = (a) => (a && a.tipo === 'boneco'
  ? { ligado: !!a.ligado, distancia: a.distancia.valor, lateral: a.lateral.valor, altura: a.altura.valor, raio: a.raio.valor } : null);

/**
 * A referência gravável (só números, com data, modelo, origem, alvo e parâmetros): medidas com valor + curvas da ponta,
 * da base e da velocidade. info: { nome, data, modelo, clipe, nome_no_jogo, postura, armas: {direita, esquerda}, origem,
 * perfil, alvo (o da composição ou null) }.
 */
export function referenciaDe(med, info) {
  const tr = med.trajetoria, armas = {};
  for (const [lado, a] of Object.entries(tr.armas)) armas[lado] = { ponta: a.ponta, base: a.base, vel: a.vel };
  return {
    formato: FORMATO_REF, versao: VERSAO_REF, nome: info.nome, data: info.data, origem: info.origem, modelo: info.modelo,
    clipe: info.clipe, nome_no_jogo: info.nome_no_jogo, postura: info.postura, armas_ids: info.armas, perfil: info.perfil ?? null,
    ferramenta: FERRAMENTA, unidades: 'm do jogo, s do clipe a 1x, ms a 1x, graus; eixos: +X frente do heroi, +Y alto, +Z direita',
    duracao: med.duracao, acerto_s: med.acerto, parametros: { ...med.parametros }, alvo: alvoDaReferencia(info.alvo),
    medidas: medidas(med).filter((m) => m.metrica !== 'artistico.peso_e_leitura' && typeof m.valor === 'number')
      .map((m) => ({ chave: chave(m), metrica: m.metrica, valor: m.valor, evidencia: m.evidencia })),
    curvas: { t: tr.t, armas },
  };
}

// ---- validação da referência: as MESMAS regras de medidas.py validar (casos em testes/casos_medidas.json) ------------------
const CONTROLE = /[\u0000-\u001f\u007f]/;
const DATA = /^(\d{4})-(\d{2})-(\d{2})$/;
const CLIPE_REF = /^[A-Za-z0-9_]{1,60}$/;
const PARAMETRO = /^[a-z_]{1,40}$/;
export const MODELOS_REF = ['jogo', 'candidato'];
export const TEXTO_MAX = { origem: 300, nome_no_jogo: 60, postura: 20, perfil: 60, ferramenta: 200, unidades: 300, chave: 200, metrica: 80 };
const finito = (x) => typeof x === 'number' && Number.isFinite(x);
const texto = (x, max) => typeof x === 'string' && x.length <= max && !CONTROLE.test(x);
const ehObjeto = (x) => !!x && typeof x === 'object' && !Array.isArray(x);
export function dataValida(x) {
  const m = typeof x === 'string' ? DATA.exec(x) : null;
  if (!m) return false;
  const [a, me, d] = [+m[1], +m[2], +m[3]];
  const dias = [31, a % 4 === 0 && (a % 100 !== 0 || a % 400 === 0) ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
  return a >= 2000 && me >= 1 && me <= 12 && d >= 1 && d <= dias[me - 1];
}
/** Confere uma referência lida. Lista de erros (vazia = válida). Nunca lança. */
export function validarReferencia(r) {
  try {
    const e = [];
    if (!ehObjeto(r)) return ['referência: objeto'];
    const ruim = textoENumeros(r);
    if (ruim) e.push(ruim);
    if (r.formato !== FORMATO_REF) e.push(`formato tem de ser "${FORMATO_REF}"`);
    if (r.versao !== VERSAO_REF) e.push(`versão ${JSON.stringify(r.versao)} não suportada (esta bancada lê ${VERSAO_REF})`);
    if (typeof r.nome !== 'string' || !NOME_REF.test(r.nome) || DISPOSITIVOS.test(r.nome)) e.push('nome: 1 a 60 letras sem acento, números, _ ou - (e não um nome reservado do Windows)');
    if (!dataValida(r.data)) e.push('data: AAAA-MM-DD');
    if (!texto(r.origem, TEXTO_MAX.origem) || !r.origem.trim()) e.push(`origem: texto de 1 a ${TEXTO_MAX.origem} caracteres, sem caractere de controle`);
    if (!MODELOS_REF.includes(r.modelo)) e.push('modelo: "jogo" ou "candidato"');
    if (typeof r.clipe !== 'string' || !CLIPE_REF.test(r.clipe)) e.push('clipe: 1 a 60 letras sem acento, números ou _');
    for (const k of ['nome_no_jogo', 'postura', 'ferramenta', 'unidades']) if (k in r && !texto(r[k], TEXTO_MAX[k])) e.push(`${k}: texto de até ${TEXTO_MAX[k]} caracteres, sem caractere de controle`);
    if (r.perfil !== null && r.perfil !== undefined && !(typeof r.perfil === 'string' && NOME_REF.test(r.perfil))) e.push('perfil: nome ou null');
    if (!finito(r.duracao) || r.duracao <= 0) e.push('duracao: número maior que 0');
    if (r.acerto_s !== null && !finito(r.acerto_s)) e.push('acerto_s: número ou null');
    if (!ehObjeto(r.parametros) || !Object.entries(r.parametros).every(([k, v]) => PARAMETRO.test(k) && (v === null || finito(v)))) e.push('parametros: objeto de números (ou null)');
    if (r.alvo !== null && !(ehObjeto(r.alvo) && typeof r.alvo.ligado === 'boolean' && ['distancia', 'lateral', 'altura', 'raio'].every((k) => finito(r.alvo[k])))) e.push('alvo: null ou { ligado, distancia, lateral, altura, raio }');
    if (!ehObjeto(r.armas_ids) || !LADOS.every((l) => r.armas_ids[l] === null || (Number.isInteger(r.armas_ids[l]) && r.armas_ids[l] >= 0 && r.armas_ids[l] <= 1e6))) e.push('armas_ids: { direita, esquerda } inteiros ou null');
    if (!Array.isArray(r.medidas)) e.push('medidas: lista');
    else r.medidas.forEach((m, i) => {
      if (!ehObjeto(m) || !texto(m.chave, TEXTO_MAX.chave) || !m.chave || !texto(m.metrica, TEXTO_MAX.metrica) || !m.metrica || !finito(m.valor)) e.push(`medidas[${i}]: { chave, metrica (texto), valor (número) }`);
      else if (m.evidencia !== undefined && !ehObjeto(m.evidencia)) e.push(`medidas[${i}].evidencia: objeto`);
    });
    const c = r.curvas, t = ehObjeto(c) ? c.t : null;
    if (!Array.isArray(t) || t.length < 3 || !t.every(finito)) e.push('curvas.t: lista de 3 números ou mais');
    else if (!ehObjeto(c.armas)) e.push('curvas.armas: objeto');
    else for (const [lado, a] of Object.entries(c.armas)) {
      if (!LADOS.includes(lado) || !ehObjeto(a)) { e.push(`curvas.armas.${lado}: lado desconhecido`); continue; }
      for (const k of ['ponta', 'base']) if (!Array.isArray(a[k]) || a[k].length !== t.length || !a[k].every((p) => Array.isArray(p) && p.length === 3 && p.every(finito))) e.push(`curvas.armas.${lado}.${k}: ${t.length} pontos [x, y, z]`);
      if (!Array.isArray(a.vel) || a.vel.length !== t.length || !a.vel.every(finito)) e.push(`curvas.armas.${lado}.vel: ${t.length} números`);
    }
    return e;
  } catch (err) { return ['referência ilegível: ' + err.message]; }
}

const DO_ALVO = new Set(['sincronia.perto', 'sincronia.lamina_alvo_no_acerto']);
const DOS_PARAMETROS = new Set(['fases.inicio_execucao', 'fases.fim_execucao', 'fases.antecipacao', 'fases.execucao', 'fases.execucao_arma',
  'fases.recuperacao', 'fases.pose_segurada', 'regra.fim_execucao_antes_do_corte', 'sincronia.desde_inicio', 'sincronia.ate_fim']);
const igual = (a, b) => JSON.stringify(a ?? null) === JSON.stringify(b ?? null);
const ordenado = (o) => (o ? Object.fromEntries(Object.entries(o).sort()) : null);

/**
 * Compara a medida de agora (uma referenciaDe() da tela ou do comando) com uma referência gravada. Nunca lança:
 * { ok: true, linhas: [{ chave, metrica, nome, unidade, atual, referencia, diferenca, motivo? }], curvas, avisos } ou
 * { ok: false, erro }. Se o alvo ou os parâmetros da referência não são os de agora, as medidas que dependem deles ficam
 * com diferenca null e o motivo (a diferença não seria do clipe) e há um aviso.
 */
export function compararReferencias(atual, ref) {
  try {
    const erros = validarReferencia(ref);
    if (erros.length) return { ok: false, erro: 'referência inválida: ' + erros.slice(0, 4).join('; ') };
    if (atual.clipe !== ref.clipe) return { ok: false, erro: `a referência é do clipe ${ref.clipe}; o medido é ${atual.clipe}` };
    const avisos = [], alvoDif = !igual(ordenado(atual.alvo), ordenado(ref.alvo)), parDif = !igual(ordenado(atual.parametros), ordenado(ref.parametros));
    if (alvoDif) avisos.push(`o alvo da referência (${JSON.stringify(ref.alvo)}) não é o de agora (${JSON.stringify(atual.alvo)}): as medidas do alvo não são comparadas`);
    if (parDif) avisos.push(`os parâmetros da referência (${JSON.stringify(ref.parametros)}) não são os de agora (${JSON.stringify(atual.parametros)}): as fases não são comparadas`);
    if (!igual(atual.armas_ids, ref.armas_ids)) avisos.push(`armas diferentes: agora ${JSON.stringify(atual.armas_ids)}, referência ${JSON.stringify(ref.armas_ids)}`);
    const A = new Map(atual.medidas.map((m) => [m.chave, m])), R = new Map(ref.medidas.map((m) => [m.chave, m]));
    const linhas = [...new Set([...A.keys(), ...R.keys()])].map((k) => {
      const a = A.get(k), r = R.get(k), metrica = (a || r).metrica, cat = Object.hasOwn(METRICAS, metrica) ? METRICAS[metrica] : { nome: metrica, unidade: '' };
      const va = a?.valor ?? null, vr = r?.valor ?? null;
      const motivo = alvoDif && DO_ALVO.has(metrica) ? 'alvo diferente' : parDif && DOS_PARAMETROS.has(metrica) ? 'parâmetros diferentes' : null;
      return { chave: k, metrica, nome: cat.nome, unidade: cat.unidade, atual: va, referencia: vr,
        diferenca: !motivo && typeof va === 'number' && typeof vr === 'number' ? va - vr : null, ...(motivo ? { motivo } : {}) };
    });
    return { ok: true, linhas, curvas: compararCurvas(atual.curvas, ref.curvas), avisos };
  } catch (err) { return { ok: false, erro: 'não comparou: ' + err.message }; }
}
/** Diferença entre as curvas (mesmo número de amostras): maior distância da ponta (m) e maior |Δ velocidade| por arma. */
export function compararCurvas(atual, ref) {
  const out = {};
  for (const lado of LADOS) {
    const a = atual.armas?.[lado], r = ref.armas?.[lado];
    if (!a || !r) { if (a || r) out[lado] = { so: a ? 'atual' : 'referência' }; continue; }
    if (a.ponta.length !== r.ponta.length) { out[lado] = { amostras: [a.ponta.length, r.ponta.length] }; continue; }
    let dp = 0, dv = 0;
    a.ponta.forEach((p, k) => { dp = Math.max(dp, Math.hypot(p[0] - r.ponta[k][0], p[1] - r.ponta[k][1], p[2] - r.ponta[k][2])); dv = Math.max(dv, Math.abs(a.vel[k] - r.vel[k])); });
    out[lado] = { ponta_m: dp, velocidade_ms: dv };
  }
  return out;
}

/** Os parâmetros das contas que o perfil troca: { alfa_corte, beta_segurar, segurar_min_s } (só os que ele tem). */
export const parametrosDoPerfil = (perfil) => Object.fromEntries(Object.entries(perfil?.parametros || {})
  .filter(([, v]) => v && typeof v.valor === 'number' && Number.isFinite(v.valor)).map(([k, v]) => [k, v.valor]));

/** Os clipes de golpe de um modelo, cada um com a postura e o nome no jogo (aparencia.json): [{ clipe, nome, postura }]. */
export function golpesDoModelo(aparencia, clipes) {
  const dePostura = new Map();
  for (const [postura, tabela] of Object.entries(aparencia.posturas || {}))
    for (const [nome, v] of Object.entries(tabela)) { const c = [].concat(v)[0]; if (!dePostura.has(c)) dePostura.set(c, { postura, nome }); }
  return clipes.filter((c) => /^(Attack|Skill)/.test(c)).map((clipe) => ({ clipe, ...(dePostura.get(clipe) || { postura: '', nome: clipe }) }));
}
/** O Idle da postura (aparencia.json): Idle, IdleDual, Idle2H. */
export const idleDaPostura = (aparencia, postura) => [].concat(aparencia.posturas?.[postura]?.Idle || 'Idle')[0];
export { JUNTAS_PICO };
