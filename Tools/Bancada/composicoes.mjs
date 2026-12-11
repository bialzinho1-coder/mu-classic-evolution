// Bancada de Animação: COMPOSIÇÃO NA LINHA DE COMANDO (rodada 8): medir golpe + efeitos, versões e o ciclo controlado.
// As contas são as da página (pagina/*.js); ler, gravar, versões e travas são as do servidor (composicoes.py), chamadas por
// um Python isolado (as mesmas regras nos dois caminhos). --pasta troca a pasta das composições (o histórico vai junto:
// <pasta>/historico); --aprovacoes troca o arquivo do Diretor SÓ junto com --pasta FORA da pasta real (uso de teste): com a
// pasta real, as aprovações vêm sempre do Tools/Bancada/aprovacoes.json real (senão a trava cairia com um arquivo vazio).
// A trava é proteção contra acidente, não controle de acesso (LEIA.md).

import { spawnSync } from 'node:child_process';
import path from 'node:path';
import * as L from './carregar.mjs';
import * as C from './pagina/composicao.js';
import * as P from './pagina/perfis.js';
import { contexto } from './pagina/rastro.js';
import { conferirVelocidade, faixaDoJogo, foraDaFaixa } from './pagina/tempo.js';
import { medirEfeitos, registrosDeEfeito, perfilDeEfeito, juntar } from './pagina/efeitos_registro.js';
import { ciclo as cicloPuro, textoDoCiclo } from './pagina/ciclo.js';
import { diferenca, textoDaDiferenca, estadoDaComposicao, versaoDasRegras } from './pagina/versoes.js';
import { medirClipe } from './cli.mjs';

export const PASTA_REAL = path.join(L.AQUI, 'composicoes');
const dentro = (pai, filho) => { const r = path.relative(path.resolve(pai).toLowerCase(), path.resolve(filho).toLowerCase()); return r === '' || (!r.startsWith('..') && !path.isAbsolute(r)); };
/** --aprovacoes só com --pasta fora da pasta real de composições (teste); sem --pasta (ou com a real) nunca. */
export function confereOp(op = {}) {
  if (!op.aprovacoes) return;
  if (!op.pasta || dentro(PASTA_REAL, op.pasta) || dentro(op.pasta, PASTA_REAL))
    throw new Error('--aprovacoes só vale junto com --pasta fora de Tools/Bancada/composicoes (uso de teste): com a pasta real, as aprovações vêm sempre do aprovacoes.json real');
}

/** Chama composicoes.py: codigo usa K e d (a entrada) e imprime JSON. Erro do Python vira Error com a última linha. */
export function py(codigo, entrada = {}, op = {}) {
  confereOp(op);
  const pre = 'import json,sys\nsys.path.insert(0, sys.argv[1])\nimport composicoes as K\nfrom pathlib import Path\n' +
    'if sys.argv[2]: K.PASTA = Path(sys.argv[2]).resolve()\nif sys.argv[3]: K.APROVACOES = Path(sys.argv[3]).resolve()\n' +
    'd = json.loads(sys.stdin.buffer.read().decode("utf-8"))\n';
  const r = spawnSync('python', ['-I', '-B', '-c', pre + codigo, L.AQUI, op.pasta || '', op.aprovacoes || ''], { input: JSON.stringify(entrada), encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  if (r.status !== 0) {
    const ultima = (r.stderr || r.error?.message || 'erro').trim().split('\n').pop();
    const e = new Error(ultima.replace(/^composicoes\.(Travada|Conflito|AprovacoesIlegiveis): |^(ValueError|Exception|FileExistsError): /, ''));
    e.travada = /Travada/.test(ultima);
    e.ilegivel = /AprovacoesIlegiveis/.test(ultima);
    throw e;
  }
  return JSON.parse(r.stdout);
}

/** A composição gravada (normalizada) ou erro claro. */
export function lerComposicao(nome, op = {}) {
  if (!C.NOME_VALIDO.test(nome || '')) throw new Error('--composicao: 1 a 60 letras sem acento, números, _ ou -');
  const c = py('print(json.dumps(K.ler(d["nome"])))', { nome }, op);
  if (!c) throw new Error(`não há a composição ${nome}${op.pasta ? ' em ' + op.pasta : ' em composicoes/'}`);
  const erros = C.validar(c);
  if (erros.length) throw new Error(`a composição ${nome} não é válida: ${erros.slice(0, 4).join('; ')}`);
  return C.normalizar(c);
}
/** As versões das regras com que se mede (o texto do estado "passou nos testes técnicos (regras versão X)"). */
export function regrasUsadas(nomePerfil, nomeEf) {
  const v = { regras_do_jogo: L.regras().versao ?? 1 };
  if (nomePerfil) v[nomePerfil] = L.perfis().get(nomePerfil)?.versao ?? 1;
  if (nomeEf) v[nomeEf] = L.perfisDeEfeito().get(nomeEf)?.versao ?? 1;
  return versaoDasRegras(v);
}

/**
 * Mede uma composição: golpe (com o alvo DELA) + efeitos, numa lista só. Devolve { r (golpe), comp, perfilEfeito,
 * medirEf(c) → { avisos, regs }, registros, contagem, regras }.
 */
export function medirComposicao(indice, comp, modelo = 'jogo', op = {}) {
  // op.velocidade: a velocidade do golpe (padrão 1). Vale para os EFEITOS (persistência, vida e atraso em tempo real);
  // as medidas do golpe são sempre do clipe a 1×. Fora da faixa do jogo (índice): mede e avisa, não recusa.
  const velocidade = conferirVelocidade(op.velocidade);
  const foraFaixa = foraDaFaixa(velocidade, faixaDoJogo(indice));
  const alvo = comp.alvo?.tipo === 'boneco' && comp.alvo.ligado ? comp.alvo : null;
  const r = medirClipe(indice, { clipe: comp.clipe, direita: comp.armas.direita, esquerda: comp.armas.esquerda, modelo, alvoObj: alvo,
    extraAlvo: { composicao: comp.nome, revisao: comp.revisao ?? null } });
  const [nomeEf, perfilEf] = perfilDeEfeito(L.perfisDeEfeito(), comp.clipe);
  const info = { ...r.registros[0]?.alvo };
  const medirEf = (c) => {
    const ctx = contexto(r.g.h.sk, r.g.ctx.clip, r.g.ctx.duracao, r.g.ctx.armas, velocidade);   // contexto novo: nada de cache de outra conta
    const m = medirEfeitos(ctx, c, { rastroNoJogo: indice.rastro_no_jogo ?? null });
    return { avisos: foraFaixa ? [...m.avisos, { sev: 1, tipo: 'velocidade_fora_da_faixa', valor: velocidade, texto: foraFaixa[0].toUpperCase() + foraFaixa.slice(1) + '.' }] : m.avisos, regs: registrosDeEfeito(m.medidas, perfilEf, { ...info, composicao: c.nome, revisao: c.revisao ?? null }, L.hoje()) };
  };
  const ef = medirEf(comp);
  const j = juntar(r.registros, ef.regs);
  return { r, comp, perfilEfeito: nomeEf, medirEf, avisos: ef.avisos, registros: j.registros, contagem: j.contagem, regras: regrasUsadas(r.perfil, nomeEf), velocidade };
}

/** O estado derivado (versoes.js estadoDaComposicao), com o aprovacoes.json lido pelo Python (o mesmo arquivo do servidor). */
export function estado(m, op = {}) {
  let aprov;
  try { aprov = py('print(json.dumps(K.ler_aprovacoes_arquivo()))', {}, op); } catch (e) {
    if (!e.ilegivel) throw e;
    const s = estadoDaComposicao(m.comp.nome, m.comp.revisao ?? 1, { registros: [] }, m.contagem, m.regras);
    return { ...s, travada: null, aprovacoes_ilegiveis: true, texto: s.texto + ' ATENÇÃO: aprovacoes.json ilegível: o veredito do Diretor não pôde ser lido (gravar fica recusado).' };
  }
  return estadoDaComposicao(m.comp.nome, m.comp.revisao ?? 1, aprov, m.contagem, m.regras);
}

/**
 * O ciclo na linha de comando. Ensaio (aplicar falso): mede e propõe, não grava nada. aplicar: grava UMA revisão nova no fim
 * (a anterior vai para o histórico) e o registro das alterações; diz como voltar.
 */
export function ciclo(indice, nome, op = {}) {
  const comp = lerComposicao(nome, op);
  const aprovada = py('print(json.dumps(K.revisao_aprovada(K.ler_aprovacoes_arquivo(), d["nome"])))', { nome }, op);
  const m = medirComposicao(indice, comp, op.modelo || 'jogo');
  const golpe = m.r.registros;
  const revisaoNova = op.aplicar ? py('print(json.dumps(K.proxima_revisao(d["nome"])))', { nome }, op) : null;
  const res = cicloPuro({
    comp, tabela: L.correcoes(), max: op.max, aprovada: aprovada !== null, autorizadoPeloDiretor: op.autorizado, revisaoNova,
    contexto: { duracao: m.r.med.duracao, porArma: m.r.med.fases?.porArma || {} },
    medir: (c) => juntar(golpe, m.medirEf(c).regs).registros,
  });
  res.aprovada = aprovada;
  res.revisao_inicial = comp.revisao ?? 1;
  res.composicao = comp.nome;
  if (!res.ok || !op.aplicar) { res.gravou = false; return res; }
  if (!res.mudancas.length) { res.gravou = false; res.nota = 'nada mudou: nenhuma revisão nova'; return res; }
  const motivo = `ciclo controlado: ${res.mudancas.length} mudança(s) em ${res.rodadas.filter((x) => x.motivo === 'aplicada').length} rodada(s) (${[...new Set(res.mudancas.map((x) => x.correcao))].join(', ')})`;
  // UMA chamada: trava entre processos, confere que ninguém gravou no meio (revisao_esperada), grava a composição e o
  // registro de alterações juntos (quem grava calcula a diferença; as mudanças do ciclo só completam rodada e correção)
  const ciclo = res.mudancas.map((x) => ({ campo: `trilhas[${x.trilha}].${x.campo}`, rodada: x.rodada, depois: x.depois, correcao: x.correcao,
    metrica_alvo: x.deve_melhorar, alvo_antes: x.alvo_antes, alvo_depois: x.alvo_depois }));
  const g = py('c = d["c"]\nr = K.gravar_revisao(c["nome"], c, True, d["motivo"], None, d.get("autorizado"), "ciclo", d["ciclo"], d["esperada"])\n' +
    'print(json.dumps({"revisao": r["revisao"], "avisos": r["avisos"], "alteracoes": r["alteracoes"]}))',
  { c: C.normalizar(res.final), motivo, autorizado: op.autorizado || null, ciclo, esperada: revisaoNova }, op);
  Object.assign(res, { gravou: true, revisao_gravada: g.revisao, avisos_da_gravacao: g.avisos, voltar: `node Tools/Bancada/cli.mjs restaurar --composicao ${comp.nome} --revisao ${res.revisao_inicial} --motivo "desfazer o ciclo"${op.pasta ? ` --pasta "${op.pasta}"` : ''}` });
  return res;
}

export const versoes = (nome, op = {}) => {
  const v = py('print(json.dumps(K.listar_versoes(d["nome"])))', { nome }, op);
  if (!v) throw new Error(`não há a composição ${nome} nem histórico dela`);
  return v;
};
export function lerVersao(nome, n, op = {}) {
  const c = py('print(json.dumps(K.ler_versao(d["nome"], d["n"])))', { nome, n }, op);
  if (!c) throw new Error(`não há a revisão ${n} de ${nome}`);
  return c;
}
export const diferencaEntre = (nome, a, b, op = {}) => diferenca(lerVersao(nome, a, op), lerVersao(nome, b, op));
export function restaurar(nome, n, op = {}) {
  return py('c = K.restaurar(d["nome"], d["n"], d.get("motivo"), None, d.get("autorizado"))\nprint(json.dumps({"nome": c["nome"], "revisao": c["revisao"], "avisos": c.get("_avisos", [])}))',
    { nome, n, motivo: op.motivo || null, autorizado: op.autorizado || null }, op);
}
export { textoDoCiclo, textoDaDiferenca };
