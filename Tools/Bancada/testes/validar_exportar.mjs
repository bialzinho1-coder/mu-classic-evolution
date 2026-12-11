// Teste do exportar (composição de rastro para o jogo): node Tools/Bancada/testes/validar_exportar.mjs
// Tudo numa pasta temporária (composições de origem e destino): a suíte NÃO grava em Client/ nem em Tools/Bancada/composicoes,
// e confere isso pelo conteúdo da pasta do jogo antes e depois.
import { readFileSync, writeFileSync, existsSync, readdirSync, mkdtempSync, rmSync, mkdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import os from 'node:os';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as EX from '../exportar.mjs';

const AQUI = path.dirname(fileURLToPath(import.meta.url)), CLI = path.join(AQUI, '..', 'cli.mjs');
let falhas = 0, oks = 0;
const ok = (c, msg) => { if (c) oks++; else { falhas++; console.log('FALHOU: ' + msg); } };
const sha = (p) => createHash('sha256').update(readFileSync(p)).digest('hex');
const foto = (d) => existsSync(d) ? readdirSync(d, { withFileTypes: true }).filter((e) => e.isFile()).map((e) => e.name).sort().map((f) => `${f}:${sha(path.join(d, f))}`).join('|') : '(não existe)';
const cli = (...a) => spawnSync(process.execPath, [CLI, ...a], { encoding: 'utf8', timeout: 300000 });

const jogoAntes = foto(L.COMPOSICOES_DO_JOGO), compAntes = foto(L.COMPOSICOES);
const tmp = mkdtempSync(path.join(os.tmpdir(), 'bancada-exportar-'));
const pasta = path.join(tmp, 'composicoes'), destino = path.join(tmp, 'jogo');
mkdirSync(pasta);
try {
  const indice = L.lerIndice();
  // 1. criar (pelas ferramentas, com o registro) e a janela pela regra
  const c = EX.criar(indice, { clipe: 'Attack', direita: 903 }, { pasta });
  ok(c.nome === 'Attack_903' && existsSync(path.join(pasta, 'Attack_903.json')), 'criar grava Attack_903.json na pasta pedida');
  const reg = JSON.parse(readFileSync(path.join(pasta, 'historico', 'Attack_903', 'alteracoes.json'), 'utf8'));
  ok(reg.alteracoes.length === 1 && reg.alteracoes[0].campo === '(criada)' && reg.alteracoes[0].origem === 'cli', 'registro de alterações: (criada), origem cli');
  const comp = JSON.parse(readFileSync(path.join(pasta, 'Attack_903.json'), 'utf8'));
  const rastros = comp.trilhas.filter((t) => t.bloco === 'rastro');
  ok(rastros.length === 1 && comp.trilhas.length === 1 && !('alvo' in comp), 'uma mão: só o rastro da direita, sem rajada e sem alvo');
  const j = c.janelas.janelas.direita;
  ok(rastros[0].inicio.valor === j.inicio && rastros[0].fim.valor === j.fim && rastros[0].inicio.origem === 'proposta', 'janela = execução medida da arma, proposta');
  ok(j.inicio <= c.janelas.acerto && c.janelas.acerto <= j.fim, 'o acerto cai dentro da janela da regra');
  ok(Math.abs(j.inicio - Math.round(j.inicio_s / c.janelas.duracao * 1000) / 1000) < 1e-12, 'janela arredondada a 0,001 do clipe');
  let erro = null;
  try { EX.criar(indice, { clipe: 'Attack', direita: 903 }, { pasta }); } catch (e) { erro = e.message; }
  ok(erro !== null, 'criar não grava por cima de uma composição que existe');
  const d = EX.janelasDaRegra(indice, { clipe: 'AttackDual2', direita: 903, esquerda: 903 }).janelas;
  ok(d.direita && d.esquerda, 'duas armas: uma janela por lâmina');

  // 2. exportar: grava <clipe>.json, campo de origem, o resto igual à composição
  const r = EX.exportar(indice, 'Attack_903', { pasta, destino });
  const sai = path.join(destino, 'Attack.json');
  ok(r.arquivo === sai && existsSync(sai), 'exporta para <destino>/<clipe real>.json');
  const x = JSON.parse(readFileSync(sai, 'utf8'));
  ok(x.origem_bancada?.composicao === 'Attack_903' && x.origem_bancada.sha256 === sha(path.join(pasta, 'Attack_903.json')) && x.origem_bancada.revisao === 1, 'origem: nome, revisão e sha256 da composição de origem');
  const { origem_bancada: _o, ...resto } = x;
  ok(JSON.stringify(resto) === JSON.stringify(comp), 'o arquivo do jogo é a composição como está (mais a origem)');
  ok(r.sha256 === sha(sai) && r.bytes === readFileSync(sai).length, 'sha256 e tamanho devolvidos conferem com o arquivo');
  ok(r.contagem.erros_objetivos === 0, 'sem erro objetivo');

  // 3. não sobrescreve sem substituir; com substituir, sim
  erro = null;
  try { EX.exportar(indice, 'Attack_903', { pasta, destino }); } catch (e) { erro = e.message; }
  ok(erro && /--substituir/.test(erro), 'recusa sobrescrever sem --substituir');
  ok(EX.exportar(indice, 'Attack_903', { pasta, destino, substituir: true }).substituiu === true, 'com substituir grava por cima e diz');

  // 4. erro objetivo (âncora que não resolve: a lâmina esquerda num golpe de uma mão): recusa e não grava
  const ruim = { ...comp, nome: 'Attack_ruim', ancoras: [...comp.ancoras, { id: 'esq_ponta', tipo: 'arma', arma: 'esquerda', ponto: 'ponta' }],
    trilhas: comp.trilhas.map((t) => ({ ...t, ate: 'esq_ponta' })) };
  writeFileSync(path.join(pasta, 'Attack_ruim.json'), JSON.stringify(ruim, null, 1));
  const antes = foto(destino);
  erro = null;
  try { EX.exportar(indice, 'Attack_ruim', { pasta, destino, substituir: true }); } catch (e) { erro = e.message; }
  ok(erro && /erro\(s\) objetivo/.test(erro), 'recusa com erro objetivo do contrato');
  ok(foto(destino) === antes, 'a recusa não grava nada');

  // 5. --json pela linha de comando: ok e o contrato { ok: false, erro }
  const sj = cli('exportar', '--composicao', 'Attack_903', '--pasta', pasta, '--destino', destino, '--substituir', '--json');
  const pj = JSON.parse(sj.stdout);
  ok(sj.status === 0 && pj.ok === true && pj.clipe === 'Attack' && /^[0-9a-f]{64}$/.test(pj.sha256), '--json: { ok: true, arquivo, sha256, ... }');
  const nj = cli('exportar', '--composicao', 'Attack_903', '--pasta', pasta, '--destino', destino, '--json');
  const pn = JSON.parse(nj.stdout);
  ok(nj.status === 1 && pn.ok === false && /--substituir/.test(pn.erro), '--json: recusa vem como { ok: false, erro }');
  const ej = JSON.parse(cli('exportar', '--composicao', 'Attack_ruim', '--pasta', pasta, '--destino', destino, '--substituir', '--json').stdout);
  ok(ej.ok === false && /objetivo/.test(ej.erro), '--json: erro objetivo vem como { ok: false, erro }');
  const sem = JSON.parse(cli('exportar', '--json').stdout);
  ok(sem.ok === false && /--composicao/.test(sem.erro), '--json: falta --composicao');
} finally {
  rmSync(tmp, { recursive: true, force: true });
}
// 6. a suíte não tocou no jogo nem nas composições reais
ok(foto(L.COMPOSICOES_DO_JOGO) === jogoAntes, 'a pasta do jogo (Client/Assets/Efeitos/Composicoes) não mudou');
ok(foto(L.COMPOSICOES) === compAntes, 'as composições reais não mudaram');
ok(L.COMPOSICOES_DO_JOGO.endsWith(path.join('Client', 'Assets', 'Efeitos', 'Composicoes')), 'caminho do jogo num lugar só (carregar.mjs)');

console.log(`${oks} OK, ${falhas} falha(s)`);
process.exit(falhas ? 1 : 0);
