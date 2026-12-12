// Bancada de Animação: composições de rastro para o JOGO (2026-12-10, pedido do Diretor: o rastro no ataque normal dentro
// do jogo). Duas coisas:
//   criar   — uma composição nova de um golpe, pelas ferramentas da bancada (composicao.js composicaoPadrao + a regra da
//             janela abaixo), gravada pelo servidor da bancada (composicoes.py, com o registro de alterações; origem "cli").
//   exportar — a composição validada vira Client/Assets/Efeitos/Composicoes/<clipe real>.json (um arquivo por clipe), o
//             arquivo que o leitor do jogo lê com EffectComposition.Parse. Recusa com erro objetivo; não sobrescreve sem
//             substituir. O caminho do jogo fica num lugar só: carregar.mjs COMPOSICOES_DO_JOGO.
//
// A REGRA DA JANELA (a mesma conta para todos os golpes, e a mesma da correção "janela_na_execucao" do ciclo): para cada
// lâmina com rastro, a janela é o trecho de EXECUÇÃO daquela arma medido no golpe (golpe.js fases, porArma[lado]: a
// velocidade da ponta ≥ alfa × pico, o trecho que contém o acerto; alfa do perfil de movimento do clipe, ou o padrão de
// golpe.js PARAMETROS_PADRAO), em fração do clipe, arredondada a 0,001. Nada de número a olho: muda a animação, muda a janela.
//
// F2-E1: criar com --habilidade descreve o rastro que o jogo JÁ liga numa habilidade (composicaoDaHabilidade). Aí nada
// é medido nem proposto: clipe, janela, cor, alfa, saturar, miolo e força vêm da tabela que o servidor da bancada lê dos
// .cs do jogo (servir.py habilidades()), todos com origem "regra".
//
// F2-E5: exportar com habilidade: true (cli: exportar --composicao N --habilidade) leva a composição de uma HABILIDADE para
// Client/Assets/Efeitos/Habilidades/<id da habilidade>.json (carregar.mjs HABILIDADES_DO_JOGO), o arquivo que o jogo lê
// atrás da chave MU_HABILIDADE_COMPOSTA (desligada por padrão). Sem isso a composição de habilidade continua recusada: a
// pasta dos rastros de ataque só recebe ataque normal. O que o jogo não usa desse arquivo: oJogoIgnoraHabilidade.

import { readFileSync, writeFileSync, existsSync, mkdirSync, renameSync, unlinkSync } from 'node:fs';
import { createHash } from 'node:crypto';
import path from 'node:path';
import * as L from './carregar.mjs';
import * as C from './pagina/composicao.js';
import * as K8 from './composicoes.mjs';
import { medirClipe } from './cli.mjs';
import { montar, clipesDaPostura } from './pagina/montagem.js';

const mil = (x) => Math.round(x * 1000) / 1000;
const v = (valor, origem) => ({ valor, origem });

/** A janela de cada lâmina pela regra (fração do clipe): { lado: { inicio, fim, inicio_s, fim_s, alfa } } e o golpe medido. */
export function janelasDaRegra(indice, { clipe, direita = null, esquerda = null, modelo = 'jogo' }) {
  const r = medirClipe(indice, { clipe, direita, esquerda, modelo });
  const T = r.med.duracao, out = {};
  for (const [lado, a] of Object.entries(r.med.fases.porArma || {})) {
    if (a.inicio === null || a.inicio === undefined) throw new Error(`${clipe}: a arma da ${lado} não tem execução medida (${a.motivo || a.como || 'sem motivo'})`);
    out[lado] = { inicio: mil(a.inicio / T), fim: mil(a.fim / T), inicio_s: a.inicio, fim_s: a.fim, como: a.como };
  }
  return { janelas: out, duracao: T, acerto: r.med.acerto / T, alfa: r.med.parametros?.alfa_corte ?? null, perfil: r.perfil };
}

/**
 * A composição nova de um golpe: composicaoPadrao (âncoras da lâmina, rastro por mão que tem arma, acerto do jogo; tudo
 * "proposta" no ataque normal) com a janela da regra; sem alvo e sem rajada (o contrato não pede, o jogo ignora).
 */
export function composicaoNova(indice, { clipe, direita = null, esquerda = null }) {
  const g = L.golpe(indice, { clipe, direita, esquerda });
  const regra = C.regraDe(indice, g.m, { nome: g.nome, clipe, todos: true }, { direita, esquerda },
    { direita: !!g.armas.direita, esquerda: !!g.armas.esquerda }, false);
  const c = C.composicaoPadrao(regra);
  const J = janelasDaRegra(indice, { clipe, direita, esquerda });
  c.trilhas = c.trilhas.filter((t) => t.bloco === 'rastro');
  c.ancoras = c.ancoras.filter((a) => a.tipo !== 'alvo');
  delete c.alvo;
  for (const t of c.trilhas) {
    const lado = c.ancoras.find((a) => a.id === t.ate)?.arma, j = J.janelas[lado];
    if (!j) throw new Error(`${clipe}: sem janela medida para a arma da ${lado}`);
    t.inicio = v(j.inicio, 'proposta');
    t.fim = v(j.fim, 'proposta');
    t.nota = `Janela pela regra da bancada (exportar.mjs): a execução da arma da ${lado} medida no golpe (ponta ≥ ${J.alfa} × pico, `
      + `o trecho que contém o acerto), ${(j.inicio_s * 1000).toFixed(0)}–${(j.fim_s * 1000).toFixed(0)} ms do clipe a 1×. `
      + `${t.no_jogo_hoje ? '' : 'Ao criar esta composição o jogo não ligava rastro nesta arma (no ataque normal ele liga quando existe o arquivo exportado do clipe). '}Persistência, início na lâmina, cor, opacidade e força: os do WeaponTrail do jogo (proposta).`;
  }
  return { comp: c, janelas: J };
}

/**
 * A composição do rastro que o jogo liga numa HABILIDADE (F2-E1): uma fita só, na mão direita, com o que o jogo faz hoje
 * (C.habilidadeDe: tabela lida dos .cs). O clipe é o que toca por trás do nome que o jogo pede (AnimationRules.SkillClip)
 * na postura das armas montadas; a janela é a do TrailFor do jogo (os "tempos" de aparencia.json do clipe, senão
 * TrailWindow). Tudo "regra"; sem alvo, sem rajada. Recusa: habilidade sem clipe "Skill…" com rastro, sem arma na direita.
 */
export function composicaoDaHabilidade(indice, { habilidade, direita = null, esquerda = null, clipe = null }) {
  const h = C.habilidadeDe(indice, habilidade);
  if (h.liga !== true) throw new Error(h.liga === false ? `a habilidade ${habilidade} toca ${h.clipe}: o jogo não liga rastro nesse clipe (StartSkillTrail)`
    : 'não deu para ler do jogo quando ele liga rastro nas habilidades (StartSkillTrail)');
  const m = montar(indice, direita, esquerda);
  const real = clipesDaPostura(indice.aparencia, m.postura, indice.clipes.map((x) => x.nome)).find((x) => x.nome === h.clipe)?.clipe;
  if (!real) throw new Error(`o modelo do herói não tem o clipe ${h.clipe} da habilidade ${habilidade}`);
  if (clipe && clipe !== real) throw new Error(`--clipe ${clipe} não é o clipe da habilidade ${habilidade} com estas armas (${real}): mande só --habilidade`);
  const g = L.golpe(indice, { clipe: real, direita, esquerda });
  if (!g.armas.direita) throw new Error(`a habilidade ${habilidade} sem arma na mão direita: o jogo não liga rastro (ele segue a arma da direita)`);
  const regra = C.regraDe(indice, g.m, { nome: g.nome, clipe: real, todos: true }, { direita, esquerda },
    { direita: true, esquerda: !!g.armas.esquerda }, false, habilidade);
  if (regra.nome !== h.clipe) throw new Error(`o clipe ${real} toca por trás de ${regra.nome}, não de ${h.clipe}: a tabela das posturas e a da habilidade não fecham`);
  const c = C.composicaoPadrao(regra);
  c.trilhas = c.trilhas.filter((t) => t.bloco === 'rastro');
  c.ancoras = c.ancoras.filter((a) => a.tipo !== 'alvo');
  delete c.alvo;
  const t = c.trilhas[0], T = g.ctx.duracao;
  if (c.trilhas.length !== 1 || !t) throw new Error(`a habilidade ${habilidade}: esperava uma fita (mão direita), saíram ${c.trilhas.length}`);
  return { comp: c, habilidade: h, janelas: { janelas: { direita: { inicio: t.inicio.valor, fim: t.fim.valor, inicio_s: t.inicio.valor * T, fim_s: t.fim.valor * T, como: 'TrailFor do jogo' } },
    duracao: T, acerto: g.acerto, alfa: null, perfil: null } };
}

/** Cria e grava (composicoes.py gravar_revisao, origem "cli"; nunca por cima). Devolve { nome, caminho, revisao, comp, janelas }. */
export function criar(indice, spec, op = {}) {
  const daHabilidade = spec.habilidade !== null && spec.habilidade !== undefined;
  const { comp, janelas } = daHabilidade ? composicaoDaHabilidade(indice, spec) : composicaoNova(indice, spec);
  const erros = C.validar(comp);
  if (erros.length) throw new Error(`a composição ${comp.nome} não é válida: ${erros.slice(0, 4).join('; ')}`);
  const motivo = daHabilidade ? `criada pela linha de comando (exportar.mjs criar --habilidade ${spec.habilidade}): o rastro que o jogo liga nesta habilidade, com os valores lidos do jogo`
    : `criada pela linha de comando (exportar.mjs criar): composição padrão do golpe com a janela pela regra da execução da arma`;
  const r = K8.py('r = K.gravar_revisao(d["nome"], d["c"], False, d["motivo"], None, None, "cli")\nprint(json.dumps({"caminho": str(r["caminho"]), "revisao": r["revisao"], "avisos": r["avisos"]}))',
    { nome: comp.nome, c: comp, motivo }, op);
  return { nome: comp.nome, caminho: r.caminho, revisao: r.revisao, avisos: r.avisos, comp, janelas };
}

/**
 * O que a composição traz e o jogo de hoje não desenha (ele lê só os rastros, sem saturar e sem miolo): textos para avisar
 * na exportação. Lista vazia = o arquivo só tem o que o jogo usa. Espelha o AttackTrailTable.Rest do cliente.
 */
export function oJogoIgnora(comp) {
  const tr = comp.trilhas || [], ligadas = (b) => tr.filter((t) => t.bloco === b && t.ligado !== false);
  const out = [], rj = ligadas('rajada'), cl = ligadas('clarao'), pc = ligadas('peca');
  if (rj.length) out.push(`${rj.length} rajada(s) ligada(s) (${rj.map((t) => t.id).join(', ')})`);
  if (cl.length) out.push(`${cl.length} clarão(ões) ligado(s) (${cl.map((t) => t.id).join(', ')})`);
  if (pc.length) out.push(`${pc.length} peça(s) ligada(s) (${pc.map((t) => t.id).join(', ')})`);
  if (tr.some((t) => t.bloco === 'rastro' && ('saturar' in t || 'miolo' in t))) out.push('saturar e miolo dos rastros (o jogo desenha o rastro do ataque sem eles)');
  if (comp.alvo) out.push('o alvo de treino');
  return out;
}

/**
 * F2-E5: o que a composição de HABILIDADE traz e o jogo não usa ao tocar o efeito composto (contrato da F2-E5, seção 4):
 * as trilhas "rastro" (o rastro da habilidade continua o do jogo, StartSkillTrail), a distância e a lateral do alvo de
 * treino (trocadas pelas do alvo real; a altura e o raio continuam os da composição) e as trilhas de bloco desconhecido.
 * Textos para avisar na exportação; lista vazia = o jogo usa tudo.
 */
export function oJogoIgnoraHabilidade(comp) {
  const tr = comp.trilhas || [], out = [], num = (x) => String(x).replace('.', ',');
  const ra = tr.filter((t) => t.bloco === 'rastro'), de = tr.filter((t) => !C.BLOCOS.includes(t.bloco));
  if (ra.length) out.push(`${ra.length} rastro(s) (${ra.map((t) => t.id).join(', ')}): na habilidade o rastro continua o do jogo (StartSkillTrail)`);
  if (comp.alvo) out.push(`a distância e a lateral do alvo de treino (${num(comp.alvo.distancia?.valor)} m; ${num(comp.alvo.lateral?.valor)} m): no jogo valem as do alvo real (a altura e o raio continuam os da composição)`);
  if (de.length) out.push(`${de.length} trilha(s) de bloco desconhecido (${de.map((t) => `${t.id}: ${t.bloco}`).join(', ')})`);
  return out;
}

/** O arquivo do jogo de uma composição: <destino>/<clipe real>.json. */
export const arquivoDoJogo = (clipe, destino = L.COMPOSICOES_DO_JOGO) => path.join(destino, `${clipe}.json`);
/** F2-E5: o arquivo do jogo do efeito composto de uma habilidade: <destino>/<id da habilidade>.json. */
export const arquivoDaHabilidade = (habilidade, destino = L.HABILIDADES_DO_JOGO) => path.join(destino, `${habilidade}.json`);

/**
 * F2-E5 (correção da revisão): o que faria o jogo RECUSAR INTEIRA esta composição como efeito de habilidade, olhando só o
 * arquivo. O jogo aceita o efeito composto inteiro ou não aceita (SkillEffectTable.Unfit): uma peça, rajada ou clarão
 * LIGADO que o leitor dele deixa de fora (EffectComposition.ReadPiece, ReadBurst, ReadFlash) derruba a composição, e a
 * habilidade sai com o efeito feito à mão, com um aviso só no log. O validador da bancada CONSERVA formas que esse
 * leitor recusa (o desconhecido e o reservado); aqui elas viram recusa da exportação. Regra por regra (LEIA.md, "O que a
 * exportação confere"):
 *   acerto         Unfit: não tem evento "acerto" com a fração "em"
 *   acerto_fora    Unfit: o acerto fora de 0 a 1 (o validador aceita de -1 a 2)
 *   clipe          Unfit: "nome_no_jogo" (sem ele, "clipe") diferente do clipe que o jogo pede para a habilidade
 *   peca           Unfit pelo ReadPiece: forma desconhecida ou reservada (composicao.js desconhecidoNaTrilha: fonte, nome do
 *                  catálogo, arma, quando, onde, relógio, eixo do giro, material, forma de trecho, esconder_original: true)
 *   parametro      Unfit pelo ReadPiece: nome em fonte.parametros que a peça do catálogo não tem (o validador conserva)
 *   material       Unfit pelo ReadPiece: nome em material_parametros que não é borda, miolo nem ponta (o validador já recusa)
 *   rajada, clarao Unfit pelo ReadBurst e pelo ReadFlash: forma desconhecida ou reservada (desconhecidoNaTrilha: quando,
 *                  onde, lado do contato, direção; no clarão também onde.contato, onde.seguir true, relógio e forma de trecho)
 *   vazio          Unfit: nenhuma peça, rajada ou clarão ligado
 *   leitura        o Parse lança (composição inválida) no que o validador conserva sem olhar por dentro: evento de tipo
 *                  desconhecido com "em" que não é { valor: número }; âncora de tipo desconhecido com "deslocamento" que
 *                  não é [x, y, z]
 * clipeNoJogo: o clipe que o jogo pede para a habilidade (AnimationRules.SkillClip). Devolve [{ regra, onde, motivo }];
 * lista vazia NÃO garante que o jogo aceite (não roda o leitor do jogo): o teste no jogo é que prova.
 */
export function oJogoRecusaria(comp, clipeNoJogo) {
  const out = [], rec = (regra, onde, motivo) => out.push({ regra, onde, motivo });
  const tr = Array.isArray(comp.trilhas) ? comp.trilhas : [], ehObj = (x) => x !== null && typeof x === 'object' && !Array.isArray(x);
  const ev = (comp.eventos || []).find((e) => e?.tipo === 'acerto'), em = ev?.em?.valor;
  if (!ev || typeof em !== 'number') rec('acerto', 'eventos', 'não tem o evento de acerto com a fração "em"');
  else if (!(em >= 0 && em <= 1)) rec('acerto_fora', `evento ${ev.id}`, `o acerto (${em}) tem de ser uma fração do clipe, de 0 a 1`);
  const nome = typeof comp.nome_no_jogo === 'string' && comp.nome_no_jogo ? comp.nome_no_jogo : comp.clipe;
  if (nome !== clipeNoJogo) rec('clipe', 'nome_no_jogo', `"${nome}" não é o clipe que o jogo pede para a habilidade ("${clipeNoJogo}")`);
  const ligadas = tr.filter((t) => ehObj(t) && t.ligado === true);
  for (const t of ligadas) {
    if (!['peca', 'rajada', 'clarao'].includes(t.bloco)) continue;
    const nomeDoBloco = t.bloco === 'peca' ? 'peça' : t.bloco === 'clarao' ? 'clarão' : 'rajada';
    const d = C.desconhecidoNaTrilha(t);
    if (d) { rec(t.bloco, `${nomeDoBloco} ${t.id}`, d); continue; }
    if (t.bloco !== 'peca') continue;
    const entrada = 'catalogo' in t.fonte ? C.entradaDoCatalogo(t.fonte.catalogo) : null;
    if (entrada && ehObj(t.fonte.parametros))
      for (const k of Object.keys(t.fonte.parametros)) if (!entrada.parametros.some((p) => p.nome === k))
        rec('parametro', `peça ${t.id}`, `a peça "${entrada.nome}" do catálogo não tem o parâmetro "${k}" (fonte.parametros)`);
    if (ehObj(t.material_parametros))
      for (const k of Object.keys(t.material_parametros)) if (!C.PARAMETROS_DO_MATERIAL.includes(k))
        rec('material', `peça ${t.id}`, `material_parametros não tem o parâmetro "${k}" (só borda, miolo e ponta)`);
  }
  if (!ligadas.some((t) => ['peca', 'rajada', 'clarao'].includes(t.bloco))) rec('vazio', 'trilhas', 'não tem peça, rajada nem clarão ligado: não haveria efeito no golpe');
  for (const e of comp.eventos || []) if (ehObj(e) && ehObj(e.em) && typeof e.em.valor !== 'number')
    rec('leitura', `evento ${e.id}`, 'o "em" não é { valor: número } (evento de tipo que a bancada conserva; o leitor do jogo lê o "em" de todo evento)');
  for (const a of comp.ancoras || []) if (ehObj(a) && a.tipo !== 'heroi' && 'deslocamento' in a
    && !(Array.isArray(a.deslocamento) && a.deslocamento.length === 3 && a.deslocamento.every((x) => typeof x === 'number')))
    rec('leitura', `âncora ${a.id}`, 'o "deslocamento" não é [x, y, z] (âncora de tipo que a bancada conserva; o leitor do jogo lê o deslocamento de toda âncora)');
  return out;
}

/**
 * F2-E5: confere que a composição pode ser o efeito composto da habilidade dela e devolve a habilidade lida do jogo.
 * Exige: "habilidade" inteira; o evento de acerto; o clipe igual ao que toca por trás do clipe que o jogo pede para essa
 * habilidade (AnimationRules.SkillClip, lido dos .cs) na postura das armas da composição; ao menos uma trilha ligada que
 * o jogo desenhe (peça, rajada ou clarão: os rastros ele ignora); e nada do que faria o jogo recusar a composição inteira
 * (oJogoRecusaria). op.habilidade pode trazer o id esperado (tem de bater). Passar aqui NÃO garante que o jogo aceite o
 * arquivo: o leitor do jogo não roda aqui; o teste no jogo é que prova.
 */
export function conferirHabilidade(indice, comp, esperada = true) {
  const id = comp.habilidade;
  if (!Number.isInteger(id)) throw new Error(`a composição ${comp.nome} não é de habilidade (sem o campo "habilidade"): exporte sem --habilidade (o rastro do ataque normal)`);
  if (esperada !== true && esperada !== id) throw new Error(`--habilidade ${esperada}: a composição ${comp.nome} é da habilidade ${id}`);
  if (!C.acerto(comp)) throw new Error(`a composição ${comp.nome} não tem o evento de acerto: o jogo dispara o efeito da habilidade no acerto; não exportada`);
  const h = C.habilidadeDe(indice, id);
  const m = montar(indice, comp.armas?.direita ?? null, comp.armas?.esquerda ?? null);
  const real = clipesDaPostura(indice.aparencia, m.postura, indice.clipes.map((x) => x.nome)).find((x) => x.nome === h.clipe)?.clipe;
  if (!real) throw new Error(`o modelo do herói não tem o clipe ${h.clipe} da habilidade ${id}; não exportada`);
  if (comp.clipe !== real) throw new Error(`a composição ${comp.nome} é do clipe ${comp.clipe}, e a habilidade ${id} toca ${real} com estas armas (${h.clipe} no jogo); não exportada`);
  const desenha = (comp.trilhas || []).filter((t) => ['peca', 'rajada', 'clarao'].includes(t.bloco) && t.ligado !== false);
  if (!desenha.length) throw new Error(`a composição ${comp.nome} não tem peça, rajada nem clarão ligados: o jogo ignora os rastros da habilidade e não teria o que desenhar; não exportada`);
  const recusas = oJogoRecusaria(comp, h.clipe);
  if (recusas.length) throw new Error(`o jogo recusaria a composição ${comp.nome} inteira (SkillEffectTable: Unfit ou erro de leitura) e a habilidade ${id} sairia com o efeito feito à mão: ${recusas.map((r) => `${r.onde}: ${r.motivo} [${r.regra}]`).join('; ')}; não exportada`);
  return h;
}

/**
 * Exporta. Mede a composição (golpe + efeitos, como medir --composicao) e recusa se houver erro objetivo; grava
 * <destino>/<clipe>.json com a composição como está (formato bancada-composicao v1.1) mais "origem_bancada" (nome,
 * revisão, sha256 do arquivo de origem, data): campo que o EffectComposition.Parse não lê. Existe e não é substituir: recusa.
 * op.habilidade (F2-E5; true ou o id): a composição é o efeito composto de uma habilidade (conferirHabilidade) e o
 * arquivo é <destino>/<id da habilidade>.json, com destino padrão HABILIDADES_DO_JOGO; o resto é igual.
 */
export function exportar(indice, nome, op = {}) {
  const daHabilidade = op.habilidade !== undefined && op.habilidade !== null && op.habilidade !== false;
  const destino = op.destino ? path.resolve(op.destino) : daHabilidade ? L.HABILIDADES_DO_JOGO : L.COMPOSICOES_DO_JOGO;
  const comp = K8.lerComposicao(nome, op);
  // Da pasta dos rastros o jogo só lê o rastro dos clipes de ataque normal (AttackTrailTable): um arquivo de habilidade
  // ali não mudaria nada no jogo e passaria a constar entre os exportados. O efeito composto de uma habilidade tem a
  // pasta dele (F2-E5), e só vai para lá quando o pedido diz habilidade.
  if (!daHabilidade && comp.habilidade !== undefined && comp.habilidade !== null)
    throw new Error(`a composição ${comp.nome} é de habilidade (${comp.habilidade}): a pasta dos rastros de ataque só recebe ataque normal; para o efeito composto da habilidade mande --habilidade (Client/Assets/Efeitos/Habilidades/${comp.habilidade}.json); não exportada`);
  const hab = daHabilidade ? conferirHabilidade(indice, comp, op.habilidade) : null;
  const origem = path.join(op.pasta ? path.resolve(op.pasta) : L.COMPOSICOES, `${comp.nome}.json`);
  const bytes = readFileSync(origem);
  const m = K8.medirComposicao(indice, comp, 'jogo');
  const erros = m.registros.filter((r) => r.classe === 'erro objetivo' && r.estado === 'fora');
  if (erros.length) throw new Error(`a composição ${comp.nome} tem ${erros.length} erro(s) objetivo(s) (perfis/efeito_ataque_fisico.json): ${erros.map((r) => `${r.metrica}${r.id ? ' ' + r.id : ''}`).join(', ')}; não exportada`);
  const alvo = hab ? arquivoDaHabilidade(hab.id, destino) : arquivoDoJogo(comp.clipe, destino);
  const existia = existsSync(alvo);
  if (existia && !op.substituir) throw new Error(`já existe ${alvo}: mande --substituir para gravar por cima (${hab ? `um arquivo por habilidade: ${hab.id}` : `um arquivo por clipe: ${comp.clipe}`})`);
  const sai = { ...comp, origem_bancada: {
    nota: 'De onde veio este arquivo (a bancada grava; o jogo não lê este campo).',
    composicao: comp.nome, revisao: comp.revisao ?? 1, sha256: createHash('sha256').update(bytes).digest('hex'), exportado_em: L.hoje(),
    ...(hab ? { habilidade: hab.id, clipe_no_jogo: hab.clipe } : {}),
    contagem: m.contagem,
  } };
  mkdirSync(destino, { recursive: true });
  const texto = JSON.stringify(sai, null, 1) + '\n', tmp = alvo + '.tmp';
  writeFileSync(tmp, texto);
  try { renameSync(tmp, alvo); } catch (e) { try { unlinkSync(tmp); } catch { /* nada */ } throw e; }
  return { arquivo: alvo, clipe: comp.clipe, composicao: comp.nome, revisao: comp.revisao ?? 1, bytes: Buffer.byteLength(texto),
    sha256: createHash('sha256').update(texto).digest('hex'), contagem: m.contagem, substituiu: existia,
    ...(hab ? { habilidade: hab.id, clipe_no_jogo: hab.clipe } : {}), o_jogo_ignora: hab ? oJogoIgnoraHabilidade(comp) : oJogoIgnora(comp) };
}
