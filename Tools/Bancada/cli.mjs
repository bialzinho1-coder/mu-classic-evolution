// Bancada de Animação: MEDIDAS DO GOLPE na linha de comando (rodada 7), sem tela, com as mesmas contas da página.
//
//   node Tools/Bancada/cli.mjs medir --clipe AttackDual --direita 903 --esquerda 903 [--modelo jogo|candidato] [--json]
//        [--alvo-distancia 2.0] [--alvo-raio 0.3] [--perfil ataque_duplo]
//   node Tools/Bancada/cli.mjs comparar <referencia> [--modelo jogo|candidato] [--json]
//        (mede o clipe e as armas da referência e compara medida a medida e curva a curva)
//   node Tools/Bancada/cli.mjs alcance [--modelo jogo|candidato] [--json]
//        (todos os golpes Attack… e Skill… do herói, com a arma da postura: Tools/Bancada/saida/alcance_golpes.{json,md})
//   node Tools/Bancada/cli.mjs gravar-referencia --clipe AttackDual --direita 903 --esquerda 903 --nome N --origem "texto"
//        [--modelo jogo] [--substituir]   (grava em referencias/medidas/ pelo servidor da bancada: medidas.py gravar)
// Rodada 8 (composicoes.mjs; --pasta <dir> troca a pasta das composições, com o histórico dentro):
//   node Tools/Bancada/cli.mjs medir --composicao AttackDual_903_903 [--velocidade 1.8] [--json]
//        (golpe + efeitos numa lista, mesma contagem; --velocidade: a velocidade do golpe para os EFEITOS, padrão 1 =
//         os números de sempre; persistência, vida e atraso contam em tempo real nessa velocidade; o golpe segue a 1×)
//   node Tools/Bancada/cli.mjs ciclo --composicao N [--max 3] [--aplicar] [--autorizado-pelo-diretor "texto"] [--json]
//        (sem --aplicar é ENSAIO: não grava nada; com --aplicar grava UMA revisão nova e diz como voltar)
//   node Tools/Bancada/cli.mjs versoes --composicao N
//   node Tools/Bancada/cli.mjs diferenca --composicao N --de 1 [--para 2]   (sem --para: a atual)
//   node Tools/Bancada/cli.mjs restaurar --composicao N --revisao 1 [--motivo "texto"] [--autorizado-pelo-diretor "texto"]
//        (a revisão volta como revisão NOVA; a atual vai para o histórico: nada se perde)
// Entrega 4 (godot.mjs; contrato no LEIA.md, "Contrato bancada × Godot"):
//   node Tools/Bancada/cli.mjs godot-pedido --composicao AttackDual_903_903 [--quadros 0,6,8,9,14,24] [--saida <pasta>] [--json]
//        (--quadros todos: todos os quadros do clipe; F2-E4)
//   node Tools/Bancada/cli.mjs comparar-godot <pasta> [--json]
//   node Tools/Bancada/cli.mjs comparar-a-mao <pasta> [--pasta <composições>] [--json]
//        (F2-E4: esperado.json, medido.json e medido_a_mao.json → comparacao_a_mao.json e .md com C1, C2 e C3; sem nota agregada)
//   node Tools/Bancada/cli.mjs chaves-heroi <pasta> [--validacao <pasta do AttackDual_903_903>] [--json]
//        (efeito das chaves que o Godot retirou, em todos os clipes da lista: <pasta>/efeito.json e efeito.md)
// Rastro no jogo (exportar.mjs):
//   node Tools/Bancada/cli.mjs criar-composicao --clipe Attack --direita 903 [--esquerda 903] [--pasta <dir>] [--json]
//   node Tools/Bancada/cli.mjs criar-composicao --habilidade 902 --direita 903 [--pasta <dir>] [--json]
//       (F2-E1: o rastro que o jogo liga na habilidade, com os valores lidos dos .cs; o clipe sai da habilidade)
//        (composição padrão do golpe com a janela pela regra da execução da arma; nunca por cima)
//   node Tools/Bancada/cli.mjs exportar --composicao N [--substituir] [--destino <pasta>] [--json]
//   node Tools/Bancada/cli.mjs exportar --composicao N --habilidade [--substituir] [--destino <pasta>] [--json]
//       (F2-E5: o efeito composto da habilidade → Client/Assets/Efeitos/Habilidades/<id>.json, que o jogo só usa com
//        MU_HABILIDADE_COMPOSTA=1; sem --habilidade a composição de habilidade continua recusada)
//        (recusa com erro objetivo; grava Client/Assets/Efeitos/Composicoes/<clipe>.json; --destino: só para teste)
//
// Sai com código 0 quando mediu (medir não falha por medida fora: isso é informação), 1 em erro de uso ou de leitura
// (arma que não existe, armas que não são da postura do clipe, perfil que não está em perfis/, número ≤ 0).
//
// A velocidade máxima e o alcance máximo saem da grade de 1/120 s e ficam até ~2% abaixo do valor real (o pico cai entre
// duas amostras): servem para comparar versões, não como valor físico exato.

import { writeFileSync, mkdirSync, readFileSync, existsSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import * as L from './carregar.mjs';
import * as G from './pagina/golpe.js';
import * as P from './pagina/perfis.js';
import { CORTE, lamina, maisAvanco } from './pagina/rajada.js';
import { corpo, maisPerto } from './pagina/alvo.js';
import * as K8 from './composicoes.mjs';
import { tabelaMonstros, textoMonstros } from './monstros.mjs';
import * as GD from './godot.mjs';
import { quadroSeConta } from './pagina/efeito_chaves.js';
import * as EX from './exportar.mjs';

const num = (x, d = 2) => (x === null || x === undefined || Number.isNaN(x) ? '–' : x.toFixed(d).replace('.', ','));

/**
 * Mede um clipe: { g (carregar.golpe), med, registros, contagem, perfil, alvo }. Confere antes: a arma existe, as armas
 * dão a postura do clipe, o perfil pedido está na lista real de perfis/, distância e raio do alvo > 0.
 */
export function medirClipe(indice, op) {
  const g = L.golpe(indice, op);
  if (!g.toca) throw new Error(`${op.clipe} é da postura "${g.postura || 'de base'}", as armas ${op.direita ?? '–'}/${op.esquerda ?? '–'} dão a postura "${g.m.postura || 'de base'}"`);
  const todos = L.perfis();
  if (op.perfil !== undefined && !todos.has(op.perfil)) throw new Error(`não há o perfil "${op.perfil}" em perfis/ (há: ${[...todos.keys()].join(', ') || 'nenhum'})`);
  const [nomePerfil, perfil] = op.perfil !== undefined ? [op.perfil, todos.get(op.perfil)] : L.perfilDoClipe(todos, op.clipe);
  for (const [k, v] of [['distância do alvo', op.alvoDistancia], ['raio do alvo', op.alvoRaio]]) if (v !== undefined && !(typeof v === 'number' && Number.isFinite(v) && v > 0)) throw new Error(`${k}: número maior que 0`);
  const alvo = 'alvoObj' in op ? op.alvoObj : L.alvo(op.alvoDistancia, op.alvoRaio);
  const med = G.medirGolpe(g.ctx, { acerto: g.acerto, alvo, idle: g.idle, clipe: op.clipe, parametros: P.parametrosDoPerfil(perfil) });
  const alvoInfo = { clipe: op.clipe, nome_no_jogo: g.nome, postura: g.postura, armas: g.ids, modelo: g.modelo, alvo: P.alvoDaReferencia(alvo), ...(op.extraAlvo || {}) };
  const regs = P.registros(med, perfil, alvoInfo, L.hoje(), L.regras());
  return { g, med, registros: regs, contagem: P.contagem(regs), perfil: nomePerfil, alvo };
}

/** A referência (P.referenciaDe) de uma medida. */
export function referencia(r, nome, origem) {
  return P.referenciaDe(r.med, { nome, data: L.hoje(), origem, modelo: r.g.modelo, clipe: r.g.clipe, nome_no_jogo: r.g.nome, postura: r.g.postura, armas: r.g.ids, perfil: r.perfil, alvo: r.alvo });
}

/** Compara a medida de agora com uma referência gravada. Nunca lança: { ok, linhas, curvas, avisos, r } ou { ok: false, erro }. */
export function compararCom(indice, ref, modelo, op = {}) {
  try {
    const erros = P.validarReferencia(ref);
    if (erros.length) return { ok: false, erro: 'referência inválida: ' + erros.slice(0, 4).join('; ') };
    const r = medirClipe(indice, { clipe: ref.clipe, direita: ref.armas_ids.direita, esquerda: ref.armas_ids.esquerda, modelo: modelo || ref.modelo, ...op });
    return { ...P.compararReferencias(referencia(r, ref.nome, 'comparação'), ref), r };
  } catch (e) { return { ok: false, erro: e.message }; }
}

/**
 * A tabela de alcance (B8): uma linha por golpe e arma, com a arma da postura. Alvo a 2,0 e 2,4 m, raio 0,30 e 0,50:
 * a distância com sinal da parte que corta (0,35 à ponta) ao corpo no acerto (≤ 0 = encosta ou entra).
 */
export function alcance(indice, modelo = 'jogo') {
  const h = L.heroi(modelo), linhas = [], segs = [];
  for (const { clipe, nome, postura } of P.golpesDoModelo(indice.aparencia, Object.keys(h.clipes))) {
    const [d, e] = L.ARMAS_DA_POSTURA[postura] ?? L.ARMAS_DA_POSTURA[''];
    const g = L.golpe(indice, { clipe, direita: d, esquerda: e, modelo });
    if (g.m.postura !== postura) throw new Error(`${clipe}: as armas ${d}/${e} dão a postura "${g.m.postura}", o clipe é de "${postura}"`);
    // soco (mãos vazias): não há lâmina, o golpe não entra na tabela (uma linha por golpe E arma)
    const tr = G.trajetoria(g.ctx), T = g.ctx.duracao, s0 = g.acerto === null ? null : g.acerto * T;
    for (const [lado, a] of Object.entries(tr.armas)) {
      const lin = { clipe, nome_no_jogo: nome, postura: postura || '(uma mão)', arma: lado === 'direita' ? d : e, lado, duracao_s: T,
        acerto_pct: g.acerto === null ? null : g.acerto * 100, alcance_m: a.alcance.x, alcance_pct: (a.alcance.s / T) * 100,
        alcance_menos_acerto_ms: s0 === null ? null : (a.alcance.s - s0) * 1000, no_acerto: {} };
      if (s0 !== null) {
        const Lm = lamina(g.ctx, lado, s0, CORTE);
        segs.push({ clipe, lado, base: Lm.base, ponta: Lm.ponta });
        for (const dist of [2.0, 2.4]) for (const raio of [0.30, 0.50]) lin.no_acerto[`${dist.toFixed(1)}_${raio.toFixed(2)}`] = maisPerto(Lm.base, Lm.ponta, corpo(L.alvo(dist, raio))).d;
        lin.ponta_x_no_acerto_m = lamina(g.ctx, lado, s0, 0).ponta[0];
      }
      linhas.push(lin);
    }
  }
  const encostam = (k) => [...new Set(linhas.filter((l) => l.no_acerto[k] !== undefined && l.no_acerto[k] <= 0).map((l) => l.clipe))];
  const resumo = { '2.0_0.30': encostam('2.0_0.30'), '2.0_0.50': encostam('2.0_0.50'), '2.4_0.30': encostam('2.4_0.30'), '2.4_0.50': encostam('2.4_0.50') };
  return { modelo, data: L.hoje(), ferramenta: P.FERRAMENTA, nota: 'm do jogo; ms a 1×; distância com sinal da parte que corta (0,35 à ponta) ao cilindro do alvo no acerto da regra: ≤ 0 = encosta ou entra.',
    depende_de: [
      'raio do monstro 0,30 e 0,50 m: PROPOSTA da bancada (nenhum raio de corpo do jogo foi conferido)',
      'armas: uma mão 903, Dual 903 + 903, 2H 904 (outra arma, outra lâmina)',
      'alvo: cilindro de altura 1,8 m, bem à frente do herói (lateral 0), herói de frente para ele e parado',
      'parar a 2,0 m é o caso de quem persegue (AttackRange 2,4 − ChaseSlack 0,4, Game.cs); 2,4 m é o AttackRange sem a folga',
      'acerto da regra (ImpactFraction), não o instante em que a lâmina passa mais perto',
      'rodada 8: a tabela dos monstros separa a CÁPSULA DO CLIQUE de cada monstro de Lorencia (Game.cs Monster.Looks) e um cilindro do CORPO tirado da malha (monstros.mjs); distâncias de perfis/regras_do_jogo.json',
    ], resumo, linhas, monstros: tabelaMonstros(segs) };
}

function tabelaAlcance(t) {
  const L2 = ['| Clipe | Nome no jogo | Postura | Arma (lado) | Acerto | Alcance máx. da ponta | Alcance − acerto | 2,0 m r 0,30 | 2,0 m r 0,50 | 2,4 m r 0,30 | 2,4 m r 0,50 |', '|---|---|---|---|---|---|---|---|---|---|---|'];
  for (const l of t.linhas) {
    const c = (k) => (l.no_acerto[k] === undefined ? '–' : `${num(l.no_acerto[k])}${l.no_acerto[k] <= 0 ? ' ✔' : ''}`);
    L2.push(`| ${l.clipe} | ${l.nome_no_jogo} | ${l.postura} | ${l.arma} (${l.lado}) | ${num(l.acerto_pct, 1)}% | ${num(l.alcance_m)} m (${num(l.alcance_pct, 1)}%) | ${num(l.alcance_menos_acerto_ms, 0)} ms | ${c('2.0_0.30')} | ${c('2.0_0.50')} | ${c('2.4_0.30')} | ${c('2.4_0.50')} |`);
  }
  const lista = (k) => (t.resumo[k].length ? `${t.resumo[k].length} (${t.resumo[k].join(', ')})` : 'nenhum');
  const resumo = `Resumo, alvo a 2,0 m: raio 0,30 → encosta ${lista('2.0_0.30')}; raio 0,50 → encostam ${lista('2.0_0.50')}. Alvo a 2,4 m: raio 0,30 → ${lista('2.4_0.30')}; raio 0,50 → ${lista('2.4_0.50')}.`;
  return `# Alcance de todos os golpes (${t.modelo}, ${t.data})\n\n${t.nota} ✔ = a lâmina encosta no corpo do alvo no acerto.\n\nDepende de:\n${t.depende_de.map((x) => '- ' + x).join('\n')}\n\n${resumo}\n\n${L2.join('\n')}\n\n${textoMonstros(t.monstros)}`;
}
/** As fases em texto (comando; a página tem a sua): por arma e do golpe, com o porquê quando não há. */
export function textoFases(med) {
  const F = med.fases, T = med.duracao, p = (s) => num((s / T) * 100, 1), ms = (s) => num(s * 1000, 0);
  if (!F.ok) return `Fases: não há (${F.motivo}).`;
  const armas = Object.entries(F.porArma).map(([l, a]) => (a.inicio === null ? `${l}: sem execução (${a.motivo})` : `${l} ${p(a.inicio)}–${p(a.fim)}% (${ms(a.fim - a.inicio)} ms, ${a.como})`)).join('; ');
  return `Fases (alfa ${num(med.parametros.alfa_corte)}): antecipação ${ms(F.antecipacao)} ms (0–${p(F.inicio)}%) · execução ${ms(F.execucao)} ms (${p(F.inicio)}–${p(F.fim)}%) · recuperação ${ms(F.recuperacao)} ms (${p(F.fim)}–100%) · acerto (instante) ${p(F.acerto)}%` +
    `\n  execução por arma: ${armas}` +
    (F.segurada ? `\n  pose segurada ${ms(F.segurada.duracao)} ms (${p(F.segurada.inicio)}–${p(F.segurada.fim)}%, abaixo de ${num(med.parametros.beta_segurar_ms, 1)} m/s)` : `\n  pose segurada: ${F.motivoSegurada}`);
}
/** Uma linha por registro (golpe e efeitos usam a mesma). */
export function linhaDoRegistro(x) {
  const quem = [x.evidencia?.trilha, x.evidencia?.arma, x.evidencia?.junta, x.evidencia?.lado].filter(Boolean).join(' ');
  const esp = x.esperado && typeof x.esperado === 'object' ? [x.esperado.min !== undefined ? `≥ ${num(x.esperado.min)}` : '', x.esperado.max !== undefined ? `≤ ${num(x.esperado.max)}` : '', x.esperado.valor !== undefined ? `= ${num(x.esperado.valor)}` : ''].filter(Boolean).join(' ') : x.esperado || '–';
  const onde = x.evidencia?.quadro !== null && x.evidencia?.quadro !== undefined ? ` · quadro ${x.evidencia.quadro} (${num(x.evidencia.pct, 1)}%)` : '';
  return `  [${P.etiqueta(x.classe)}] ${x.nome}${quem ? ' · ' + quem : ''}: ${typeof x.valor === 'number' ? num(x.valor, x.unidade === 'graus/s' || x.unidade === 'ms' || Number.isInteger(x.valor) ? 0 : 2) + ' ' + x.unidade : '–'}${x.valor_pct !== undefined && x.valor_pct !== null ? ` (${num(x.valor_pct, 1)}%)` : ''} · esperado ${esp} · ${x.estado}${x.gravidade ? ' (gravidade ' + x.gravidade + ')' : ''}${onde}`;
}
function textoRegistros(r) {
  const lin = [`${r.g.clipe} (${r.g.nome}, postura ${r.g.postura || 'de base'}) · armas ${r.g.ids.direita ?? '–'} / ${r.g.ids.esquerda ?? '–'} · modelo ${r.g.modelo} · ${num(r.med.duracao, 3)} s · acerto ${num((r.g.acerto ?? NaN) * 100, 1)}% (${r.g.acertoDe || 'sem acerto'}) · perfil ${r.perfil || 'nenhum'}`];
  lin.push(textoFases(r.med));
  lin.push('Registros: ' + P.textoContagem(r.contagem));
  lin.push('(velocidade e alcance máximos: grade de 1/120 s, até ~2% abaixo do real; servem para comparar versões)');
  for (const x of r.registros) lin.push(linhaDoRegistro(x));
  return lin.join('\n');
}

function args(argv) {
  const o = { _: [] };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (!a.startsWith('--')) { o._.push(a); continue; }
    const k = a.slice(2);
    if (['json', 'substituir', 'aplicar'].includes(k)) o[k] = true;
    // F2-E5: --habilidade sem valor (exportar --habilidade): vale true; com valor continua o id (criar-composicao --habilidade 902)
    else if (k === 'habilidade' && (i + 1 >= argv.length || argv[i + 1].startsWith('--'))) o[k] = true;
    else { if (i + 1 >= argv.length) throw new Error(`falta o valor de ${a}`); o[k] = argv[++i]; }
  }
  return o;
}
const idArma = (x) => { if (x === undefined || x === 'null' || x === '') return null; const n = Number(x); if (!Number.isInteger(n) || n < 0) throw new Error(`arma: id inteiro (${x})`); return n; };
const real = (x, nome) => { if (x === undefined) return undefined; const n = Number(x); if (x.trim?.() === '' || !Number.isFinite(n) || n <= 0) throw new Error(`${nome}: número maior que 0 (${x})`); return n; };

function principal(argv) {
  const o = args(argv), cmd = o._[0];
  if (!['medir', 'comparar', 'alcance', 'gravar-referencia', 'ciclo', 'versoes', 'diferenca', 'restaurar', 'godot-pedido', 'comparar-godot', 'comparar-a-mao', 'chaves-heroi', 'criar-composicao', 'exportar'].includes(cmd)) throw new Error('uso: medir | comparar <referencia> | alcance | gravar-referencia | ciclo | versoes | diferenca | restaurar | godot-pedido | comparar-godot <pasta> | comparar-a-mao <pasta> | chaves-heroi <pasta> | criar-composicao | exportar (ver o topo de cli.mjs e o LEIA.md)');
  if (cmd === 'comparar-godot') return compararGodotCli(o);
  if (cmd === 'comparar-a-mao') return compararAMaoCli(o);
  const modelo = o.modelo || undefined;
  if (modelo && !['jogo', 'candidato'].includes(modelo)) throw new Error('--modelo: jogo ou candidato');
  const opP = { pasta: o.pasta, aprovacoes: o.aprovacoes, autorizado: o['autorizado-pelo-diretor'], motivo: o.motivo };
  if (['versoes', 'diferenca', 'restaurar'].includes(cmd)) return versoesCli(cmd, o, opP);
  const indice = L.lerIndice();
  if (cmd === 'godot-pedido') return godotPedidoCli(indice, o);
  if (cmd === 'criar-composicao') {
    const hab = o.habilidade === undefined ? null : o.habilidade === true ? NaN : Number(o.habilidade);
    if (hab !== null && (!Number.isInteger(hab) || hab < 1)) throw new Error(`--habilidade: id inteiro da habilidade (${o.habilidade === true ? 'faltou o id' : o.habilidade})`);
    if (hab === null && !o.clipe) throw new Error('--clipe ou --habilidade é obrigatório');
    const r = EX.criar(indice, { clipe: o.clipe ?? null, direita: idArma(o.direita), esquerda: idArma(o.esquerda), habilidade: hab }, opP);
    const jan = Object.entries(r.janelas.janelas).map(([l, j]) => `${l} ${j.inicio}–${j.fim} (${(j.inicio_s * 1000).toFixed(0)}–${(j.fim_s * 1000).toFixed(0)} ms)`).join('; ');
    console.log(o.json ? JSON.stringify({ ok: true, nome: r.nome, caminho: r.caminho, revisao: r.revisao, janelas: r.janelas, avisos: r.avisos, composicao: r.comp }, null, 1)
      : `Criada: ${r.nome} (revisão ${r.revisao}) em ${r.caminho}\n${hab === null ? `Janela pela regra (execução da arma, alfa ${r.janelas.alfa})` : `Rastro da habilidade ${hab} como o jogo liga hoje (tudo "regra"); janela do jogo`}: ${jan}${r.avisos.length ? '\nAvisos: ' + r.avisos.join('; ') : ''}`);
    return 0;
  }
  if (cmd === 'exportar') {
    if (!o.composicao) throw new Error('--composicao é obrigatório');
    // F2-E5: --habilidade (sozinho, ou com o id para conferir) exporta o efeito composto da habilidade para a pasta dela
    let hab;
    if (o.habilidade !== undefined && o.habilidade !== true) {
      hab = Number(o.habilidade);
      if (!Number.isInteger(hab) || hab < 1) throw new Error(`--habilidade: sozinho, ou com o id inteiro da habilidade (${o.habilidade})`);
    } else hab = o.habilidade;
    const r = EX.exportar(indice, o.composicao, { ...opP, substituir: !!o.substituir, destino: o.destino, habilidade: hab });
    console.log(o.json ? JSON.stringify({ ok: true, ...r }, null, 1)
      : `Exportada: ${r.composicao} (revisão ${r.revisao}) → ${r.arquivo}${r.substituiu ? ' (por cima)' : ''} · ${r.bytes} bytes · sha256 ${r.sha256} · ${P.textoContagem ? P.textoContagem(r.contagem) : JSON.stringify(r.contagem)}`
        + (r.habilidade !== undefined
          ? `\nEfeito composto da habilidade ${r.habilidade} (${r.clipe_no_jogo}): o jogo só o usa com MU_HABILIDADE_COMPOSTA=1.${r.o_jogo_ignora.length ? ` O jogo não usa deste arquivo: ${r.o_jogo_ignora.join('; ')}.` : ''}\nA exportação não garante que o jogo aceite o arquivo (o leitor do jogo não roda aqui): o teste no jogo é que prova.`
          : r.o_jogo_ignora.length ? `
O jogo de hoje lê deste arquivo só os rastros; ficam de fora: ${r.o_jogo_ignora.join('; ')}.` : ''));
    return 0;
  }
  if (cmd === 'chaves-heroi') {
    const r = GD.efeitoHeroi(indice, o._[1], { validacao: o.validacao });
    const ef = r.efeito, R = ef.resumo;
    if (o.json) { console.log(JSON.stringify({ ok: true, confiavel: ef.confiavel, validacao: ef.validacao, valores: ef.valores, resumo: R, arquivos: r.arquivos }, null, 1)); return 0; }
    console.log(`Validação (AttackDual, execução real): ${ef.validacao.texto}`);
    console.log(`${R.clipes} clipes · das ${R.chaves_glb} chaves do .glb, ${R.chaves_glb_no_godot} existem no Godot (${R.chaves_retiradas} retiradas) · o Godot tem ${R.chaves_godot} ao todo (${R.chaves_a_mais} em instantes sem chave no .glb, ${R.a_mais.entre_chaves} delas entre duas chaves do .glb; × .glb interpolado: até ${num(R.a_mais.rotacao_max_graus, 6)}° e ${num(R.a_mais.posicao_max_mm, 4)} mm) · acima de 1 cm: ${R.acima_1cm} · de 3 cm: ${R.acima_3cm} · de 5 cm: ${R.acima_5cm}`);
    for (const c of R.ordem.map((n) => ef.clipes.find((x) => x.clipe === n))) console.log(`  ${c.clipe.padEnd(16)} ${String(c.chaves.total_glb).padStart(4)} chaves no .glb · ${String(c.chaves.retiradas).padStart(3)} retiradas · ${String(c.chaves.total_godot).padStart(4)} no Godot (${c.chaves.a_mais ?? 0} a mais) · ${c.maior ? `${c.maior.ponto} ${num(c.maior.max_m * 100, 2)} cm no quadro ${quadroSeConta(c.maior.max_m, c.maior.quadro, ef.validacao?.tolerancia_m ?? 0.002)}` : '–'} · ${num(c.acima_1cm_s * 1000, 0)} ms acima de 1 cm`);
    console.log(`Gravado: ${r.arquivos.json}\n         ${r.arquivos.md}`);
    return 0;
  }
  if (cmd === 'ciclo') {
    if (!o.composicao) throw new Error('--composicao é obrigatório');
    if (o.max !== undefined && !/^[1-9][0-9]*$/.test(o.max)) throw new Error('--max: inteiro decimal simples de 1 a 5 (sem sinal, ponto ou expoente)');
    const max = o.max === undefined ? undefined : Number(o.max);
    const r = K8.ciclo(indice, o.composicao, { ...opP, max, aplicar: !!o.aplicar, modelo: modelo || 'jogo' });
    if (o.json) { const { regsInicio, regsFim, final, ...resto } = r; console.log(JSON.stringify({ ...resto, final: r.ok ? final : undefined }, null, 1)); return r.ok ? 0 : 1; }
    console.log(`${r.composicao || o.composicao} (revisão ${r.revisao_inicial ?? '?'}) · ${o.aplicar ? 'APLICAR' : 'ENSAIO (não grava nada)'}`);
    console.log(K8.textoDoCiclo(r));
    if (r.ok && o.aplicar) console.log(r.gravou ? `Gravada a revisão ${r.revisao_gravada} (a ${r.revisao_inicial} foi para composicoes/historico/). Para voltar: ${r.voltar}` : `Nada gravado: ${r.nota || 'sem mudança'}`);
    if (r.ok && !o.aplicar && r.mudancas.length) console.log(`Ensaio: ${r.mudancas.length} mudança(s) ficariam; para gravar, o mesmo comando com --aplicar (numa revisão nova, com volta).`);
    return r.ok ? 0 : 1;
  }
  if (cmd === 'medir' && o.composicao) {
    const m = K8.medirComposicao(indice, K8.lerComposicao(o.composicao, opP), modelo || 'jogo', { velocidade: real(o.velocidade, '--velocidade') });
    const est = K8.estado(m, opP);
    const vTxt = `${String(m.velocidade).replace('.', ',')}×`;
    // o estado é derivado da contagem: fora de 1× ele diz em que velocidade os efeitos foram medidos
    if (m.velocidade !== 1) est.texto += ` Efeitos medidos com o golpe a ${vTxt} (o golpe, a 1×).`;
    if (o.json) { console.log(JSON.stringify({ ok: true, composicao: m.comp.nome, revisao: m.comp.revisao ?? 1, velocidade_do_golpe: m.velocidade, avisos: m.avisos.filter((a) => a.sev > 0).map((a) => a.texto), notas: m.avisos.filter((a) => a.tipo === 'no_jogo_hoje').map((a) => a.texto), perfil: m.r.perfil, perfil_efeito: m.perfilEfeito, regras: m.regras, estado: est, contagem: m.contagem, fases: m.r.med.fases, registros: m.registros }, null, 1)); return 0; }
    console.log(`Composição ${m.comp.nome} (revisão ${m.comp.revisao ?? 1}) · perfil de efeito ${m.perfilEfeito || 'nenhum'}`);
    console.log(textoRegistros(m.r));
    console.log(`Efeitos (velocidade do golpe ${vTxt}${m.velocidade === 1 ? '' : ': persistência, vida e atraso em tempo real nessa velocidade'}):`);
    for (const x of m.registros.filter((y) => y.grupo === 'efeito')) console.log(linhaDoRegistro(x));
    // o campo no_jogo_hoje vencido é informação (não medida do efeito): aparece como nota e não entra na contagem
    for (const a of m.avisos.filter((y) => y.tipo === 'velocidade_fora_da_faixa' || y.tipo === 'no_jogo_hoje')) console.log(`  ${a.tipo === 'no_jogo_hoje' ? 'nota' : 'aviso'}: ${a.texto}`);
    console.log('Golpe + efeitos: ' + P.textoContagem(m.contagem));
    console.log('Estado: ' + est.texto);
    return 0;
  }
  if (cmd === 'medir' || cmd === 'gravar-referencia') {
    if (!o.clipe) throw new Error('--clipe é obrigatório');
    const r = medirClipe(indice, { clipe: o.clipe, direita: idArma(o.direita), esquerda: idArma(o.esquerda), modelo: modelo || 'jogo', perfil: o.perfil,
      alvoDistancia: real(o['alvo-distancia'], '--alvo-distancia'), alvoRaio: real(o['alvo-raio'], '--alvo-raio') });
    if (cmd === 'medir') {
      console.log(o.json ? JSON.stringify({ ok: true, perfil: r.perfil, contagem: r.contagem, fases: r.med.fases, registros: r.registros }, null, 1) : textoRegistros(r));
      return 0;
    }
    if (!o.nome || !P.NOME_REF.test(o.nome)) throw new Error('--nome: 1 a 60 letras sem acento, números, _ ou -');
    if (!o.origem) throw new Error('--origem: de onde vem esta referência (por exemplo "referência de partida, não aprovada pelo Diretor")');
    const ref = referencia(r, o.nome, o.origem);
    const py = spawnSync('python', ['-I', '-B', '-c',
      'import json,sys; sys.path.insert(0, sys.argv[1]); import medidas as Me; d = json.loads(sys.stdin.buffer.read().decode("utf-8")); n, r, s = Me.pedido(d); print(Me.gravar(n, r, s).name)', L.AQUI],
    { input: JSON.stringify({ acao: 'gravar', referencia: ref, substituir: !!o.substituir }), encoding: 'utf8' });
    if (py.status !== 0) throw new Error('não gravou: ' + (py.stderr.trim().split('\n').pop() || 'erro'));
    console.log(`Gravada: referencias/medidas/${py.stdout.trim()}`);
    return 0;
  }
  if (cmd === 'comparar') {
    const nome = o._[1];
    if (!nome || !P.NOME_REF.test(nome)) throw new Error('uso: comparar <nome da referência em referencias/medidas/>');
    const f = path.join(L.AQUI, 'referencias', 'medidas', nome + '.json');
    if (!existsSync(f)) throw new Error(`não há a referência ${nome}`);
    let ref;
    try { ref = JSON.parse(readFileSync(f, 'utf8')); } catch (e) { throw new Error(`a referência ${nome} não é JSON: ${e.message}`); }
    const c = compararCom(indice, ref, modelo, { alvoDistancia: real(o['alvo-distancia'], '--alvo-distancia'), alvoRaio: real(o['alvo-raio'], '--alvo-raio') });
    if (!c.ok) throw new Error(c.erro);
    if (o.json) { console.log(JSON.stringify({ ok: true, referencia: nome, modelo: c.r.g.modelo, avisos: c.avisos, linhas: c.linhas, curvas: c.curvas }, null, 1)); return 0; }
    console.log(`${ref.clipe} · armas ${ref.armas_ids?.direita ?? '–'} / ${ref.armas_ids?.esquerda ?? '–'} · agora: modelo ${c.r.g.modelo} · referência: ${ref.nome} (${ref.modelo}, ${ref.data}; ${ref.origem})`);
    for (const a of c.avisos) console.log('  AVISO: ' + a);
    for (const l of c.linhas) console.log(`  ${l.chave.padEnd(44)} atual ${num(l.atual, 3).padStart(10)}  ref ${num(l.referencia, 3).padStart(10)}  diferença ${(l.motivo ? '(' + l.motivo + ')' : num(l.diferenca, 3)).padStart(10)} ${l.unidade}`);
    for (const [lado, x] of Object.entries(c.curvas)) console.log(`  curva ${lado}: ${x.ponta_m !== undefined ? `ponta até ${num(x.ponta_m, 4)} m de diferença; velocidade até ${num(x.velocidade_ms, 3)} m/s` : JSON.stringify(x)}`);
    return 0;
  }
  const t = alcance(indice, modelo || 'jogo');
  const pasta = path.join(L.AQUI, 'saida');
  mkdirSync(pasta, { recursive: true });
  writeFileSync(path.join(pasta, 'alcance_golpes.json'), JSON.stringify(t, null, 1) + '\n');
  const md = tabelaAlcance(t);
  writeFileSync(path.join(pasta, 'alcance_golpes.md'), md);
  writeFileSync(path.join(pasta, 'alcance_monstros.json'), JSON.stringify({ formato: t.monstros.formato, versao: t.monstros.versao, modelo: t.modelo, data: t.data, ...t.monstros }, null, 1) + '\n');
  writeFileSync(path.join(pasta, 'alcance_monstros.md'), textoMonstros(t.monstros));
  console.log(o.json ? JSON.stringify(t, null, 1) : md + '\nGravado: Tools/Bancada/saida/alcance_golpes.json e .md, alcance_monstros.json e .md');
  return 0;
}

function godotPedidoCli(indice, o) {
  if (!o.composicao) throw new Error('--composicao é obrigatório');
  const r = GD.gerarPedido(indice, { composicao: o.composicao, quadros: o.quadros, saida: o.saida, pasta: o.pasta });
  if (o.json) { console.log(JSON.stringify({ ok: true, pasta: r.pasta, arquivos: r.arquivos, quadros: r.pedido.quadros, camera: r.pedido.camera, avisos: r.avisos }, null, 1)); return 0; }
  const c = r.pedido.camera, v = (p) => `[${p.map((x) => num(x, 3)).join('; ')}]`;
  console.log(`Pedido ao Godot: ${r.pedido.composicao_nome} (revisão ${r.pedido.composicao_revisao}) · ${r.pedido.clipe} (${r.pedido.nome_no_jogo}) · quadros ${r.pedido.quadros.join(', ')}`);
  console.log(`  câmera (eixos da composição, m do jogo): posição ${v(c.posicao)} · alvo ${v(c.alvo)} · fov vertical ${c.fov_vertical_graus}° · ${c.largura} × ${c.altura} · ${c.como}`);
  for (const a of r.avisos) console.log('  AVISO: ' + a);
  console.log(`Gravado: ${r.arquivos.pedido}
         ${r.arquivos.esperado}`);
  return 0;
}
function compararGodotCli(o) {
  const r = GD.compararPasta(o._[1]);
  if (o.json) { console.log(JSON.stringify({ ...r.resultado, arquivos: r.arquivos }, null, 1)); return 0; }
  console.log(`Comparação bancada × Godot: ${r.resultado.composicao} · ${r.resultado.texto_contagem}`);
  for (const x of r.resultado.registros) console.log(`  [${x.estado}] ${x.classe} · ${x.nome}${x.id ? ' · ' + x.id : ''}: ${typeof x.valor === 'number' ? x.valor.toPrecision(4) : '–'} (tolerância ${x.tolerancia ?? '–'} ${x.unidade})${x.texto ? ' · ' + x.texto : ''}${x.estado === 'não comparado' ? ' · ' + JSON.stringify(x.evidencia) : ''}${x.sugestao ? ' · ' + x.sugestao : ''}`);
  console.log(`Gravado: ${r.arquivos.json}
         ${r.arquivos.md}
         ${r.arquivos.html}`);
  return 0;
}

/** F2-E4: as três comparações com o efeito feito à mão. Sai 0 quando comparou (fora é informação, como no comparar-godot). */
function compararAMaoCli(o) {
  const r = GD.compararAMao(o._[1], { pasta: o.pasta });
  if (o.json) { console.log(JSON.stringify({ ...r.resultado, arquivos: r.arquivos }, null, 1)); return 0; }
  const R = r.resultado;
  console.log(`Comparações com o efeito feito à mão: ${R.composicao} (revisão ${R.composicao_revisao}) · sem nota agregada`);
  for (const n of ['C1', 'C2', 'C3']) {
    const c = R[n];
    console.log(`${n} ${c.lados[0]} × ${c.lados[1]}: ${c.texto_contagem}`);
    for (const x of c.registros.filter((y) => y.estado === 'fora')) console.log(`  [fora] ${x.classe} · ${x.nome}${x.id ? ' · ' + x.id : ''}: ${typeof x.valor === 'number' ? x.valor.toPrecision(4) : '–'} (tolerância ${x.tolerancia ?? '–'} ${x.unidade})${x.evidencia?.quadro !== undefined ? ` · quadro ${x.evidencia.quadro}` : ''}${x.evidencia?.nota ? ' · ' + x.evidencia.nota : ''}`);
    if (n !== 'C1') for (const x of c.registros.filter((y) => y.lacuna)) console.log(`  [lacuna ${x.lacuna}] ${x.nome}${x.id ? ' · ' + x.id : ''}: ${typeof x.valor === 'number' ? x.valor.toPrecision(4) + ' ' + x.unidade : 'sem número'}`);
    // F2-E5: de onde veio o material do lado da composição (o nó do composto, a composição, ou os padrões do material)
    if (n === 'C2' && R.material_do_lado_composto) console.log(`  material do lado composto: ${R.material_do_lado_composto.texto}`);
    if (n === 'C3' && R.material_do_lado_da_bancada) console.log(`  material do lado da bancada: ${R.material_do_lado_da_bancada.texto}`);
  }
  console.log(`Gravado: ${r.arquivos.json}
         ${r.arquivos.md}`);
  return 0;
}

function versoesCli(cmd, o, op) {
  if (!o.composicao) throw new Error('--composicao é obrigatório');
  const inteiro = (x, nome) => { const n = Number(x); if (x === undefined || !Number.isInteger(n) || n < 1) throw new Error(`${nome}: número da revisão (1, 2, ...)`); return n; };
  if (cmd === 'versoes') {
    const v = K8.versoes(o.composicao, op);
    if (o.json) { console.log(JSON.stringify({ ok: true, ...v }, null, 1)); return 0; }
    console.log(`${v.nome}: atual ${v.atual ? 'revisão ' + v.atual.revisao : '(apagada)'} · ${v.versoes.length} no histórico · ${v.alteracoes} alteração(ões) do ciclo registradas`);
    for (const x of v.versoes) console.log(`  revisão ${x.revisao} · substituída em ${x.substituida_em || '?'} · ${x.motivo || ''}${x.autorizado_pelo_diretor ? ' · autorizado: ' + x.autorizado_pelo_diretor : ''}`);
    return 0;
  }
  if (cmd === 'diferenca') {
    const a = inteiro(o.de, '--de'), b = o.para === undefined ? K8.versoes(o.composicao, op).atual?.revisao : inteiro(o.para, '--para');
    if (!b) throw new Error('--para: a composição foi apagada; diga a revisão');
    const d = K8.diferencaEntre(o.composicao, a, b, op);
    console.log(o.json ? JSON.stringify({ ok: true, de: a, para: b, diferenca: d }, null, 1) : `${o.composicao}: revisão ${a} → ${b} (${d.length} campo(s))\n${K8.textoDaDiferenca(d)}`);
    return 0;
  }
  const r = K8.restaurar(o.composicao, inteiro(o.revisao, '--revisao'), op);
  console.log(o.json ? JSON.stringify({ ok: true, nome: r.nome, revisao: r.revisao, restaurada: Number(o.revisao) }, null, 1) : `Restaurada: ${r.nome} agora é a revisão ${r.revisao}, igual à ${o.revisao}; a anterior foi para o histórico.`);
  return 0;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try { process.exit(principal(process.argv.slice(2))); } catch (e) {
    // com --json, todo comando devolve o erro no contrato { ok: false, erro } (código 1)
    if (process.argv.slice(2).includes('--json')) console.log(JSON.stringify({ ok: false, erro: e.message, ...(e.travada ? { travada: true } : {}), ...(e.ilegivel ? { ilegivel: true } : {}) }));
    else console.error('Erro: ' + e.message);
    process.exit(1);
  }
}
export { maisAvanco };
