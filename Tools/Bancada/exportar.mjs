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

import { readFileSync, writeFileSync, existsSync, mkdirSync, renameSync, unlinkSync } from 'node:fs';
import { createHash } from 'node:crypto';
import path from 'node:path';
import * as L from './carregar.mjs';
import * as C from './pagina/composicao.js';
import * as K8 from './composicoes.mjs';
import { medirClipe } from './cli.mjs';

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
      + `${t.no_jogo_hoje ? '' : 'O jogo hoje não liga rastro neste golpe. '}Persistência, início na lâmina, cor, opacidade e força: os do WeaponTrail do jogo (proposta).`;
  }
  return { comp: c, janelas: J };
}

/** Cria e grava (composicoes.py gravar_revisao, origem "cli"; nunca por cima). Devolve { nome, caminho, revisao, comp, janelas }. */
export function criar(indice, spec, op = {}) {
  const { comp, janelas } = composicaoNova(indice, spec);
  const erros = C.validar(comp);
  if (erros.length) throw new Error(`a composição ${comp.nome} não é válida: ${erros.slice(0, 4).join('; ')}`);
  const motivo = `criada pela linha de comando (exportar.mjs criar): composição padrão do golpe com a janela pela regra da execução da arma`;
  const r = K8.py('r = K.gravar_revisao(d["nome"], d["c"], False, d["motivo"], None, None, "cli")\nprint(json.dumps({"caminho": str(r["caminho"]), "revisao": r["revisao"], "avisos": r["avisos"]}))',
    { nome: comp.nome, c: comp, motivo }, op);
  return { nome: comp.nome, caminho: r.caminho, revisao: r.revisao, avisos: r.avisos, comp, janelas };
}

/** O arquivo do jogo de uma composição: <destino>/<clipe real>.json. */
export const arquivoDoJogo = (clipe, destino = L.COMPOSICOES_DO_JOGO) => path.join(destino, `${clipe}.json`);

/**
 * Exporta. Mede a composição (golpe + efeitos, como medir --composicao) e recusa se houver erro objetivo; grava
 * <destino>/<clipe>.json com a composição como está (formato bancada-composicao v1.1) mais "origem_bancada" (nome,
 * revisão, sha256 do arquivo de origem, data): campo que o EffectComposition.Parse não lê. Existe e não é substituir: recusa.
 */
export function exportar(indice, nome, op = {}) {
  const destino = op.destino ? path.resolve(op.destino) : L.COMPOSICOES_DO_JOGO;
  const comp = K8.lerComposicao(nome, op);
  const origem = path.join(op.pasta ? path.resolve(op.pasta) : L.COMPOSICOES, `${comp.nome}.json`);
  const bytes = readFileSync(origem);
  const m = K8.medirComposicao(indice, comp, 'jogo');
  const erros = m.registros.filter((r) => r.classe === 'erro objetivo' && r.estado === 'fora');
  if (erros.length) throw new Error(`a composição ${comp.nome} tem ${erros.length} erro(s) objetivo(s) (perfis/efeito_ataque_fisico.json): ${erros.map((r) => `${r.metrica}${r.id ? ' ' + r.id : ''}`).join(', ')}; não exportada`);
  const alvo = arquivoDoJogo(comp.clipe, destino);
  const existia = existsSync(alvo);
  if (existia && !op.substituir) throw new Error(`já existe ${alvo}: mande --substituir para gravar por cima (um arquivo por clipe: ${comp.clipe})`);
  const sai = { ...comp, origem_bancada: {
    nota: 'De onde veio este arquivo (a bancada grava; o jogo não lê este campo).',
    composicao: comp.nome, revisao: comp.revisao ?? 1, sha256: createHash('sha256').update(bytes).digest('hex'), exportado_em: L.hoje(),
    contagem: m.contagem,
  } };
  mkdirSync(destino, { recursive: true });
  const texto = JSON.stringify(sai, null, 1) + '\n', tmp = alvo + '.tmp';
  writeFileSync(tmp, texto);
  try { renameSync(tmp, alvo); } catch (e) { try { unlinkSync(tmp); } catch { /* nada */ } throw e; }
  return { arquivo: alvo, clipe: comp.clipe, composicao: comp.nome, revisao: comp.revisao ?? 1, bytes: Buffer.byteLength(texto),
    sha256: createHash('sha256').update(texto).digest('hex'), contagem: m.contagem, substituiu: existia };
}
