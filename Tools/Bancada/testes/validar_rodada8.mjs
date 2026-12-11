// Bancada de Animação, rodada 8: EFEITOS NO REGISTRO, O CICLO CONTROLADO (travas), VERSÕES pela linha de comando e o RAIO
// DOS MONSTROS. Só Node e o Python do servidor; nada é gravado no repositório (cópias numa pasta temporária).
//
//   node Tools/Bancada/testes/validar_rodada8.mjs

import { mkdtempSync, rmSync, readFileSync, writeFileSync, readdirSync, statSync, existsSync, mkdirSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import os from 'node:os';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as C from '../pagina/composicao.js';
import { contexto, diagnosticar } from '../pagina/rastro.js';
import { diagnosticarRajadas } from '../pagina/rajada.js';
import { medirEfeitos, registrosDeEfeito, perfilDeEfeito, CONTRATO, juntar } from '../pagina/efeitos_registro.js';
import { ciclo, TETO_RODADAS, limitarPasso, piora as pioraDe, folgaDe } from '../pagina/ciclo.js';
import { diferenca, estadoDaComposicao } from '../pagina/versoes.js';
import { medirComposicao, lerComposicao, confereOp, PASTA_REAL } from '../composicoes.mjs';
import { lerCliente, lerCena, lorencia, colisaoLida, tabelaMonstros, arquivosDoCliente, textoMonstros } from '../monstros.mjs';
import { alcance } from '../cli.mjs';

let falhas = 0;
const confere = (nome, ok, det = '') => { console.log(`${ok ? 'OK  ' : 'FALHOU'} ${nome}${!ok && det ? ' — ' + det : ''}`); if (!ok) falhas++; };
const copia = (x) => JSON.parse(JSON.stringify(x));
const hashPasta = (p) => {
  const h = createHash('sha256');
  const visita = (d) => { if (!existsSync(d)) return; for (const f of readdirSync(d).sort()) { const q = path.join(d, f); if (statSync(q).isDirectory()) visita(q); else { h.update(path.relative(p, q)); h.update(readFileSync(q)); } } };
  if (existsSync(p) && statSync(p).isFile()) h.update(readFileSync(p)); else visita(p);
  return h.digest('hex');
};
const cli = (args) => { const r = spawnSync('node', [path.join(L.AQUI, 'cli.mjs'), ...args], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }); return { code: r.status, out: r.stdout, err: r.stderr }; };
const reais = Object.fromEntries(['composicoes', 'perfis', 'referencias', 'aprovacoes.json'].map((x) => [x, hashPasta(path.join(L.AQUI, x))]));

const indice = L.lerIndice();
const base = lerComposicao('AttackDual_903_903');
const tabela = L.correcoes();

// ==== 1. efeitos no mesmo registro =========================================================================================
console.log('== 1. efeitos no mesmo registro');
const m = medirComposicao(indice, base);
const ef = m.registros.filter((r) => r.grupo === 'efeito');
// F2-E0: dentro e fora são os de antes (28 e 5). As medidas sem referência passam de 48 a 50: o campo no_jogo_hoje (false,
// gravado antes do rastro do ataque normal) dos dois rastros diverge do jogo de hoje (há AttackDual.json exportado), mas é
// campo de registro vencido, não medida do efeito: não conta como fora nem muda o estado; o arquivo não é regravado
confere('golpe + efeitos numa lista, com a mesma contagem (28 dentro, 5 fora, 50 medidas, 2 artístico)',
  m.contagem.dentro === 28 && m.contagem.fora === 5 && m.contagem.medidas === 50 && m.contagem.artistico === 2 && m.contagem.erros_objetivos === 0, JSON.stringify(m.contagem));
const njs = ef.filter((r) => r.metrica === 'rastro.no_jogo_hoje');
confere('no_jogo_hoje × jogo de hoje: um registro por rastro, medida sem referência (sem esperado, sem gravidade, nem dentro nem fora), com o campo, o calculado e o arquivo exportado na evidência',
  njs.length === 2 && njs.every((r) => r.classe === 'medida' && r.estado === 'sem referência' && r.gravidade === null && r.esperado === null && r.valor === 1 && r.evidencia.no_arquivo === false && r.evidencia.calculado === true &&
    r.evidencia.como === 'ataque_normal' && r.evidencia.arquivo_exportado === 'AttackDual.json'), JSON.stringify(njs.map((r) => [r.classe, r.estado, r.gravidade, r.evidencia.calculado])));
confere('todo registro de efeito declara a velocidade do golpe (1 no padrão) e as medidas de tempo dizem em que tempo estão',
  ef.every((r) => r.velocidade_do_golpe === 1) && m.velocidade === 1 && ef.filter((r) => ['rastro.sobra', 'rajada.sobra', 'rajada.atraso'].includes(r.metrica)).every((r) => /tempo real/.test(r.tempo)) &&
  ef.filter((r) => ['rastro.ponta_lenta', 'alvo.atravessa_antes'].includes(r.metrica)).every((r) => /clipe a 1×/.test(r.tempo)));
confere('todo registro de efeito tem os campos do registro', ef.every((r) => ['metrica', 'valor', 'esperado', 'tolerancia', 'classe', 'gravidade', 'evidencia', 'sugestao', 'origem_do_limite', 'data', 'ferramenta'].every((k) => k in r)));
confere('"erro objetivo" só nos itens de contrato', ef.filter((r) => r.classe === 'erro objetivo').every((r) => CONTRATO.has(r.metrica)) && ef.some((r) => r.classe === 'erro objetivo'));
confere('limite só "proposta da bancada" nunca é erro objetivo (perfil de efeito)', Object.values(L.perfisDeEfeito().get('efeito_ataque_fisico').metricas).every((e) => !(e.classe === 'erro objetivo' && /^proposta/.test(e.fonte))));
confere('todo limite do perfil de efeito tem fonte e provisorio', Object.values(L.perfisDeEfeito().get('efeito_ataque_fisico').metricas).every((e) => typeof e.fonte === 'string' && typeof e.provisorio === 'boolean'));
const pontaDir = ef.find((r) => r.metrica === 'rastro.ponta_lenta' && r.evidencia.trilha === 'rastro_dir');
confere('rastro_dir: ponta quase parada 39,7% da janela, esperado ≤ 30, fora, aviso técnico, gravidade 1', Math.abs(pontaDir.valor - 39.69) < 0.05 && pontaDir.estado === 'fora' && pontaDir.classe === 'aviso técnico' && pontaDir.gravidade === 1);
// um perfil que pede "erro objetivo" para item que não é de contrato é rebaixado
const pRuim = copia(L.perfisDeEfeito().get('efeito_ataque_fisico'));
pRuim.metricas['rastro.ponta_lenta'].classe = 'erro objetivo';
const ctx0 = () => contexto(m.r.g.h.sk, m.r.g.ctx.clip, m.r.g.ctx.duracao, m.r.g.ctx.armas);
const rb = registrosDeEfeito(medirEfeitos(ctx0(), base).medidas, pRuim, {}, '2026-12-10').find((r) => r.metrica === 'rastro.ponta_lenta' && r.evidencia.trilha === 'rastro_dir');
confere('perfil que pede erro objetivo fora do contrato: rebaixado para aviso técnico', rb.classe === 'aviso técnico' && rb.gravidade === 1 && !!rb.nota_classe);
// contrato quebrado = erro objetivo, gravidade 2
const quebrada = copia(base);
quebrada.alvo.ligado = false;                                  // contato pede o alvo ligado
quebrada.trilhas[0].inicio.valor = 0.6;                         // janela invertida (fim 0,5)
const rq = registrosDeEfeito(medirEfeitos(ctx0(), quebrada).medidas, L.perfisDeEfeito().get('efeito_ataque_fisico'), {}, '2026-12-10');
const jan = rq.find((r) => r.metrica === 'efeito.janela_no_clipe' && r.evidencia.trilha === 'rastro_dir'), disp = rq.filter((r) => r.metrica === 'rajada.dispara');
confere('janela invertida: erro objetivo, gravidade 2', jan.classe === 'erro objetivo' && jan.gravidade === 2 && jan.estado === 'fora');
confere('contato com o alvo desligado: rajada.dispara erro objetivo, gravidade 2 (as duas)', disp.length === 2 && disp.every((r) => r.classe === 'erro objetivo' && r.gravidade === 2));
const semAncora = copia(base); semAncora.ancoras[0] = { id: 'espada_dir_base', tipo: 'osso', osso: 'NaoExiste' };
const ra = registrosDeEfeito(medirEfeitos(ctx0(), semAncora).medidas, L.perfisDeEfeito().get('efeito_ataque_fisico'), {}, '2026-12-10').find((r) => r.metrica === 'efeito.ancoras_resolvem');
confere('âncora que não resolve: erro objetivo, gravidade 2', ra.valor === 1 && ra.classe === 'erro objetivo' && ra.gravidade === 2);
// os textos da tela não mudaram com a lista de medidas
const sem = [...diagnosticar(ctx0(), base), ...diagnosticarRajadas(ctx0(), base)], com = medirEfeitos(ctx0(), base).avisos;
confere('os textos dos avisos são os mesmos com e sem a lista de medidas', JSON.stringify(sem) === JSON.stringify(com), `${sem.length} × ${com.length}`);
confere('perfilDeEfeito casa AttackDual e não casa Idle', perfilDeEfeito(L.perfisDeEfeito(), 'AttackDual')[0] === 'efeito_ataque_fisico' && perfilDeEfeito(L.perfisDeEfeito(), 'IdleDual')[0] === null);
confere('L.perfis() continua só com os de movimento', [...L.perfis().keys()].join(',') === 'ataque_duplo');
const rj = JSON.parse(cli(['medir', '--composicao', 'AttackDual_903_903', '--json']).out);
confere('medir --composicao --json: mesma contagem e registros', rj.ok && JSON.stringify(rj.contagem) === JSON.stringify(m.contagem) && rj.registros.length === m.registros.length && rj.estado.estado === 'medida');

// ==== 2. o ciclo: travas (medida de mentira, rápida) ==================================================================
console.log('== 2. travas do ciclo');
const reg = (metrica, trilha, valor, max, extra = {}) => ({ metrica, valor, esperado: { max }, tolerancia: 0, classe: 'aviso técnico', estado: valor <= max ? 'dentro' : 'fora', evidencia: { trilha, ...extra } });
const cx = { duracao: 0.8, porArma: { direita: { inicio: 0.2, fim: 0.292 }, esquerda: { inicio: 0.208, fim: 0.3 } } };
// a ponta "melhora" um pouco a cada rodada mas nunca entra: tem de parar no teto pedido
let chamadas = 0;
const lenta = (c) => { chamadas++; const t = c.trilhas.find((x) => x.id === 'rastro_dir'); return [reg('rastro.ponta_lenta', 'rastro_dir', 40 - 100 * Math.abs(t.inicio.valor - 0.12), 30)]; };
const tabPasso = copia(tabela); tabPasso.correcoes[0].passo_max = 0.01;     // passo pequeno: precisa de várias rodadas
const r2 = ciclo({ comp: base, tabela: tabPasso, contexto: cx, max: 2, medir: lenta });
confere('teto pedido (2): para em 2 rodadas, com "teto"', r2.ok && r2.rodadas.length === 2 && /teto/.test(r2.parou), r2.parou);
const r5 = ciclo({ comp: base, tabela: tabPasso, contexto: cx, max: 5, medir: lenta });
confere(`teto absoluto ${TETO_RODADAS}: 5 rodadas no máximo`, r5.ok && r5.rodadas.length === 5);
confere('6 rodadas: recusado (teto absoluto)', !ciclo({ comp: base, tabela, contexto: cx, max: 6, medir: lenta }).ok);
confere('0 rodadas e 2,5 rodadas: recusados', !ciclo({ comp: base, tabela, contexto: cx, max: 0, medir: lenta }).ok && !ciclo({ comp: base, tabela, contexto: cx, max: 2.5, medir: lenta }).ok);
const tabTeto = { ...tabela, teto_rodadas: 50 };
confere('a tabela não sobe o teto absoluto (teto_rodadas 50 → 6 recusado)', !ciclo({ comp: base, tabela: tabTeto, contexto: cx, max: 6, medir: lenta }).ok);
confere('passo limitado pela tabela (0,12 → 0,13 com passo 0,01)', r2.rodadas[0].propostas.find((p) => p.campo === 'inicio').depois === 0.13 && r2.rodadas[0].propostas[0].limitado_pelo_passo);
// manual e regra intocados
const manual = copia(base); manual.trilhas[0].inicio.origem = 'manual'; manual.trilhas[0].fim.origem = 'regra';
const rm = ciclo({ comp: manual, tabela, contexto: cx, max: 3, medir: lenta });
confere('"manual" e "regra": travados, nada muda, o ciclo para', rm.ok && rm.mudancas.length === 0 && JSON.stringify(rm.final) === JSON.stringify(manual) && rm.rodadas[0].bloqueadas.length === 2 && /travado/.test(rm.parou));
const meio = copia(base); meio.trilhas[0].fim.origem = 'manual';
const rmm = ciclo({ comp: meio, tabela, contexto: cx, max: 1, medir: lenta });
confere('só o campo "proposta" muda; o "manual" fica', rmm.final.trilhas[0].fim.valor === 0.5 && rmm.final.trilhas[0].fim.origem === 'manual' && rmm.final.trilhas[0].inicio.origem === 'ajuste_do_ciclo');
confere('o acerto nunca muda', JSON.stringify(r5.final.eventos) === JSON.stringify(base.eventos));
// aprovada
const ap = ciclo({ comp: base, tabela, contexto: cx, max: 3, medir: lenta, aprovada: true });
confere('composição aprovada: recusada', !ap.ok && ap.travada);
confere('aprovada com autorização explícita: roda', ciclo({ comp: base, tabela, contexto: cx, max: 1, medir: lenta, aprovada: true, autorizadoPeloDiretor: 'Diretor, 2026-12-10' }).ok);
confere('autorização vazia não vale', !ciclo({ comp: base, tabela, contexto: cx, max: 1, medir: lenta, aprovada: true, autorizadoPeloDiretor: '  ' }).ok);
// piora → desfaz
const piora = (c) => { const t = c.trilhas.find((x) => x.id === 'rastro_dir'); const mexeu = t.inicio.valor !== 0.12; return [reg('rastro.ponta_lenta', 'rastro_dir', mexeu ? 10 : 40, 30), reg('rastro.acerto_na_janela', 'rastro_dir', mexeu ? 5 : 0, 0)]; };
const rp = ciclo({ comp: base, tabela, contexto: cx, max: 3, medir: piora });
confere('métrica que estava dentro sai: a rodada é DESFEITA e o ciclo para', rp.ok && rp.rodadas[0].desfeita && /desfeita/.test(rp.parou) && JSON.stringify(rp.final) === JSON.stringify(base) && rp.mudancas.length === 0);
// nada melhora → para
const parada = () => [reg('rastro.ponta_lenta', 'rastro_dir', 40, 30)];
const rn = ciclo({ comp: base, tabela, contexto: cx, max: 3, medir: parada });
confere('nada melhora: desfaz e para', rn.ok && rn.parou === 'nada melhorou' && JSON.stringify(rn.final) === JSON.stringify(base));
// QA (item 3): a rodada só fica se o alvo melhorou E nenhuma outra métrica com referência piorou
const rjT = base.trilhas.find((t) => t.bloco === 'rajada' && t.quando && 'evento' in t.quando).id;
const qaBase = copia(base); qaBase.trilhas.find((t) => t.id === rjT).quando.atraso_s.valor = 0.2;
const qaMedir = (modo) => (c) => {
  const a = c.trilhas.find((t) => t.id === rjT).quando.atraso_s.valor, mexeu = a !== 0.2;
  const out = [reg('rajada.atraso', rjT, a * 1000, 50)];
  if (modo.longe) out.push(reg('rajada.longe_da_lamina', rjT, mexeu ? modo.longe : 0.35, 0.3));
  if (modo.nova && mexeu) out.push(reg('rajada.fora_do_alvo', rjT, 0.9, 0.15));
  return out;
};
const qa = ciclo({ comp: qaBase, tabela, contexto: cx, max: 3, medir: qaMedir({ longe: 1.35, nova: true }) });
const pi = qa.rodadas[0].pioraram || [];
confere('QA: atraso 200→0, longe_da_lamina 0,35→1,35 e fora_do_alvo nova 0,9: a rodada é DESFEITA', qa.ok && qa.rodadas[0].desfeita && /piorou/.test(qa.parou) && qa.mudancas.length === 0 &&
  JSON.stringify(qa.final) === JSON.stringify(qaBase) && qa.resumo.dentro === 0, qa.parou);
confere('QA: o motivo traz antes/depois de cada métrica que piorou', pi.length === 2 && pi.some((x) => x.chave === `rajada.longe_da_lamina|${rjT}` && x.antes === 0.35 && x.depois === 1.35 && /mais longe/.test(x.porque)) &&
  pi.some((x) => x.chave === `rajada.fora_do_alvo|${rjT}` && x.antes === null && x.depois === 0.9 && /nova já fora/.test(x.porque)) && /1\.35/.test(qa.rodadas[0].motivo));
confere('só a fora que piorou (sem a nova): desfaz', ciclo({ comp: qaBase, tabela, contexto: cx, max: 3, medir: qaMedir({ longe: 1.35 }) }).rodadas[0].desfeita);
confere('só a nova já fora: desfaz', ciclo({ comp: qaBase, tabela, contexto: cx, max: 3, medir: qaMedir({ nova: true }) }).rodadas[0].desfeita);
const dentroFolga = ciclo({ comp: qaBase, tabela, contexto: cx, max: 1, medir: qaMedir({ longe: 0.3502 }) });
confere('fora que "piora" dentro da folga_piora da tabela (0,35 → 0,3502): a rodada fica', !dentroFolga.rodadas[0].desfeita && dentroFolga.mudancas.length === 1);
confere('folga_piora vem de perfis/correcoes.json', folgaDe(tabela).relativa === tabela.folga_piora.relativa && folgaDe({}).relativa === 0.01);
confere('piora(): dentro → fora, fora mais longe, nova fora; fora que melhora não', !!pioraDe({ estado_antes: 'dentro', estado_depois: 'fora' }) && !!pioraDe({ estado_antes: 'não havia', estado_depois: 'fora' }) &&
  !!pioraDe({ estado_antes: 'fora', estado_depois: 'fora', excesso_antes: 1, excesso_depois: 2 }) && !pioraDe({ estado_antes: 'fora', estado_depois: 'fora', excesso_antes: 2, excesso_depois: 1 }));
// item 10: a métrica-alvo por chave exata (rajada_dir × rajada_dir_2)
const parecida = (c) => {
  const a = c.trilhas.find((t) => t.id === rjT).quando.atraso_s.valor;
  return [reg('rajada.atraso', rjT + '_2', 200, 50), reg('rajada.atraso', rjT, a * 1000, 50)];
};
const rpar = ciclo({ comp: qaBase, tabela, contexto: cx, max: 1, medir: parecida });
confere(`trilha de nome parecido (${rjT} × ${rjT}_2): o alvo é casado pela chave exata e a rodada fica`, rpar.mudancas.length === 1 && rpar.mudancas[0].trilha === rjT && rpar.mudancas[0].alvo_depois === 0 && !rpar.rodadas[0].desfeita, rpar.parou);
// item 14: teto_rodadas não numérico não desliga o teto
for (const ruim of ['abc', 2.5, null, -1, 0]) {
  const t = { ...tabela, teto_rodadas: ruim };
  confere(`teto_rodadas ${JSON.stringify(ruim)} na tabela: o teto continua 5 (6 recusado, 5 aceito)`, !ciclo({ comp: base, tabela: t, contexto: cx, max: 6, medir: lenta }).ok && ciclo({ comp: base, tabela: t, contexto: cx, max: 5, medir: lenta }).ok);
}
confere('rodadas_padrao não numérico: usa 3', ciclo({ comp: base, tabela: { ...tabela, rodadas_padrao: 'x' }, contexto: cx, medir: lenta }).rodadas_pedidas === 3);
confere('o resultado nunca diz "aprovado"', ![r2, r5, rm, rp, rn].some((r) => /aprovad/i.test(r.resumo.texto)) && /espera o Diretor/.test(r5.resumo.texto));
confere('limitarPasso: inteiro desce no máximo a metade (100 → 50)', limitarPasso(100, 10, { passo_relativo_max: 0.5 }) === 50);

// ==== 3. as correções conhecidas, com a medida de verdade =================================================================
console.log('== 3. correções (a)–(d) com a medida de verdade');
const medirDe = (c) => juntar(m.r.registros, m.medirEf(c).regs).registros;
const cxr = { duracao: m.r.med.duracao, porArma: m.r.med.fases.porArma };
const ra2 = ciclo({ comp: base, tabela, contexto: cxr, max: 3, medir: medirDe });
const pa = ra2.mudancas.map((x) => `${x.trilha}.${x.campo}:${x.antes}→${x.depois}`).join(' ');
confere('(a) AttackDual: a janela do rastro_dir vai para a execução da direita (0,12→0,25, 0,5→0,365)', pa === 'rastro_dir.inicio:0.12→0.25 rastro_dir.fim:0.5→0.365', pa);
confere('(a) ponta quase parada do rastro_dir: fora → dentro; nada que estava dentro saiu', ra2.rodadas[0].comparacao.some((c) => c.chave === 'rastro.ponta_lenta|rastro_dir' && c.estado_depois === 'dentro') && !ra2.rodadas[0].desfeita);
confere('(a) AttackDual: 29 de 33 dentro, 4 sem correção conhecida (lâminas ao alvo, rajadas longe da lâmina); o campo no_jogo_hoje não entra na conta e o ciclo nunca o toca',
  ra2.resumo.dentro === 29 && ra2.resumo.n === 33 && ra2.resumo.sem_correcao.length === 4 && /decisão do Diretor/.test(ra2.resumo.sem_correcao[0].motivo) &&
  !ra2.resumo.sem_correcao.some((x) => /no_jogo_hoje/.test(x.chave)) && ra2.final.trilhas.filter((t) => t.bloco === 'rastro').every((t) => t.no_jogo_hoje === false));
confere('(a) o valor mudado leva origem ajuste_do_ciclo e a rodada', ra2.final.trilhas[0].inicio.origem === 'ajuste_do_ciclo' && ra2.final.trilhas[0].inicio.ciclo.rodada === 1 && ra2.final.trilhas[0].inicio.ciclo.correcao === 'janela_na_execucao');
confere('(a) a composição do ciclo continua válida (os dois validadores: JS aqui)', C.validar(ra2.final).length === 0);
const b = copia(base); b.trilhas[3].quando.atraso_s.valor = 0.2;
const rb2 = ciclo({ comp: b, tabela, contexto: cxr, max: 3, medir: medirDe });
// com a medida de verdade, voltar a rajada_esq ao acerto leva o ponto dela para longe da lâmina (0,60 → 0,96 m, já fora): a
// rodada INTEIRA é desfeita (a regra do Diretor), inclusive a janela do rastro que ia bem. A correção (b) em si está provada
// acima com a medida de mentira (fora que "piora" dentro da folga: a rodada fica, atraso_s → 0).
const pb = rb2.rodadas[0].pioraram || [];
confere('(b) rajada_esq a 200 ms do acerto, medida de verdade: atraso_s → 0 piora longe_da_lamina (já fora): rodada desfeita, nada muda', rb2.ok && rb2.rodadas[0].desfeita &&
  rb2.rodadas[0].propostas.some((x) => x.correcao === 'rajada_no_acerto' && x.depois === 0) && pb.some((x) => x.chave === 'rajada.longe_da_lamina|rajada_esq' && x.depois > x.antes) &&
  rb2.mudancas.length === 0 && JSON.stringify(rb2.final) === JSON.stringify(b), JSON.stringify(pb));
const c3 = copia(base); c3.trilhas[2].vida.valor = 2.0;
const rc = ciclo({ comp: c3, tabela, contexto: cxr, max: 3, medir: medirDe });
const vida = rc.final.trilhas[2].vida.valor;
confere('(c) vida 2,0 s: desce em passos de 0,5 até caber, sobra → 0 (piso 0,1)', rc.mudancas.filter((x) => x.correcao === 'vida_cabe_no_clipe').length >= 3 && vida >= 0.1 && vida <= 0.8 - 0.256 + 1e-9 && rc.regsFim.find((r) => r.metrica === 'rajada.sobra' && r.evidencia.trilha === 'rajada_dir').estado === 'dentro', `vida ${vida}`);
const d4 = copia(base);
d4.trilhas.push({ ...copia(base.trilhas[2]), id: 'rajada_3' }, { ...copia(base.trilhas[3]), id: 'rajada_4' });
for (const t of d4.trilhas) if (t.bloco === 'rajada') t.quantidade.valor = 400;
const rd = ciclo({ comp: d4, tabela, contexto: cxr, max: 3, medir: medirDe });
const soma = rd.final.trilhas.filter((t) => t.bloco === 'rajada').reduce((u, t) => u + t.quantidade.valor, 0);
confere('(d) 4 × 400 = 1600 partículas: reduz na proporção até ≤ 1024', soma <= 1024 && rd.mudancas.some((x) => x.correcao === 'soma_no_teto'), `soma ${soma}`);

// ==== 4. CLI: ensaio não grava; aplicar numa cópia; versões; volta; trava ======================================================
console.log('== 4. linha de comando numa cópia (pasta temporária)');
const tmp = mkdtempSync(path.join(os.tmpdir(), 'bancada8-'));
try {
  const pasta = path.join(tmp, 'composicoes'), aprov = path.join(tmp, 'aprovacoes.json');
  mkdirSync(pasta);
  writeFileSync(path.join(pasta, 'AttackDual_903_903.json'), readFileSync(path.join(L.AQUI, 'composicoes', 'AttackDual_903_903.json')));
  writeFileSync(aprov, JSON.stringify({ registros: [] }));
  const h0 = hashPasta(tmp);
  const en = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--pasta', pasta, '--aprovacoes', aprov]);
  confere('ensaio: sai 0 e diz ENSAIO', en.code === 0 && /ENSAIO/.test(en.out), en.err);
  confere('ensaio: não grava nada (a pasta é a mesma, byte a byte)', hashPasta(tmp) === h0);
  const ap1 = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--aplicar', '--pasta', pasta, '--aprovacoes', aprov, '--json']);
  const j = JSON.parse(ap1.out);
  const nova = JSON.parse(readFileSync(path.join(pasta, 'AttackDual_903_903.json'), 'utf8'));
  confere('--aplicar: UMA revisão nova (2), a 1 no histórico', j.gravou && j.revisao_gravada === 2 && nova.revisao === 2 && existsSync(path.join(pasta, 'historico', 'AttackDual_903_903', '1.json')) && readdirSync(path.join(pasta, 'historico', 'AttackDual_903_903')).filter((f) => /^\d+\.json$/.test(f)).length === 1);
  confere('--aplicar: valores com origem ajuste_do_ciclo e { revisao 2, rodada 1 }', nova.trilhas[0].inicio.origem === 'ajuste_do_ciclo' && nova.trilhas[0].inicio.ciclo.revisao === 2 && nova.trilhas[0].inicio.ciclo.rodada === 1);
  const alt = JSON.parse(readFileSync(path.join(pasta, 'historico', 'AttackDual_903_903', 'alteracoes.json'), 'utf8'));
  confere('registro de alterações: rodada, campo, antes, depois, correção, métrica alvo antes → depois', alt.formato === 'bancada-alteracoes' && alt.versao === 1 && alt.alteracoes.length === 2 &&
    alt.alteracoes.every((a) => a.rodada === 1 && a.correcao === 'janela_na_execucao' && a.metrica_alvo === 'rastro.ponta_lenta' && a.alvo_antes > 30 && a.alvo_depois === 0 && 'antes' in a && 'depois' in a));
  confere('--aplicar diz como voltar', /restaurar --composicao AttackDual_903_903 --revisao 1/.test(j.voltar));
  const dif = JSON.parse(cli(['diferenca', '--composicao', 'AttackDual_903_903', '--de', '1', '--pasta', pasta, '--json']).out);
  confere('diferenca 1 → atual: só inicio e fim do rastro_dir, antes → depois', dif.ok && dif.diferenca.map((x) => x.campo).join(',') === 'trilhas[rastro_dir].inicio,trilhas[rastro_dir].fim' && dif.diferenca[0].antes.valor === 0.12 && dif.diferenca[0].depois.valor === 0.25);
  const vs = JSON.parse(cli(['versoes', '--composicao', 'AttackDual_903_903', '--pasta', pasta, '--json']).out);
  confere('versoes: atual 2, histórico [1] com motivo do ciclo, 2 alterações', vs.ok && vs.atual.revisao === 2 && vs.versoes.length === 1 && /ciclo controlado/.test(vs.versoes[0].motivo) && vs.alteracoes === 2);
  const re = JSON.parse(cli(['restaurar', '--composicao', 'AttackDual_903_903', '--revisao', '1', '--motivo', 'desfazer o ciclo', '--pasta', pasta, '--json']).out);
  const volta = JSON.parse(readFileSync(path.join(pasta, 'AttackDual_903_903.json'), 'utf8'));
  confere('restaurar a 1: vira a revisão 3, igual à 1; nada se perde (1 e 2 no histórico)', re.ok && re.revisao === 3 && diferenca(volta, JSON.parse(readFileSync(path.join(L.AQUI, 'composicoes', 'AttackDual_903_903.json'), 'utf8'))).length === 0 &&
    readdirSync(path.join(pasta, 'historico', 'AttackDual_903_903')).filter((f) => /^\d+\.json$/.test(f)).sort().join(',') === '1.json,2.json');
  // trava: aprovada
  writeFileSync(aprov, JSON.stringify({ registros: [{ tipo: 'composicao', composicao: 'AttackDual_903_903', revisao: 3, veredito: 'aprovado' }] }));
  const h1 = hashPasta(pasta);
  const tr = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--aplicar', '--pasta', pasta, '--aprovacoes', aprov, '--json']);
  confere('aprovada: o ciclo recusa (código 1, travada) e nada muda', tr.code === 1 && JSON.parse(tr.out).ok === false && JSON.parse(tr.out).travada && hashPasta(pasta) === h1);
  const tr2 = cli(['restaurar', '--composicao', 'AttackDual_903_903', '--revisao', '2', '--pasta', pasta, '--aprovacoes', aprov, '--json']);
  confere('aprovada: restaurar recusa sem autorização ({ ok: false, erro })', tr2.code === 1 && JSON.parse(tr2.out).ok === false && hashPasta(pasta) === h1);
  const au = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--aplicar', '--pasta', pasta, '--aprovacoes', aprov, '--autorizado-pelo-diretor', 'teste: autorização de mentira', '--json']);
  confere('aprovada com --autorizado-pelo-diretor: grava a revisão 4', JSON.parse(au.out).revisao_gravada === 4);
  const sb = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--max', '9', '--pasta', pasta, '--json']);
  confere('--max 9: recusado no contrato { ok: false, erro }', sb.code === 1 && JSON.parse(sb.out).ok === false && /no máximo 5/.test(JSON.parse(sb.out).erro));
  for (const mx of ['2.0', '1e0', '+3', ' 3', '0x2']) {
    const x = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--max', mx, '--pasta', pasta, '--json']);
    confere(`--max "${mx}": recusado (inteiro decimal simples)`, x.code === 1 && /inteiro decimal simples/.test(JSON.parse(x.out).erro));
  }
  // item 2: aprovações ilegíveis → ciclo --aplicar e restaurar recusam, nada muda
  writeFileSync(aprov, '{ "registros": [ ,,, ');
  const h2 = hashPasta(pasta);
  const il = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--aplicar', '--pasta', pasta, '--aprovacoes', aprov, '--autorizado-pelo-diretor', 'x', '--json']);
  confere('aprovacoes.json ilegível: ciclo --aplicar recusa ({ ok: false, erro: "…ilegivel…" }) e nada muda', il.code === 1 && /ilegivel/.test(JSON.parse(il.out).erro) && hashPasta(pasta) === h2, il.out.slice(0, 200));
  const il2 = cli(['restaurar', '--composicao', 'AttackDual_903_903', '--revisao', '1', '--pasta', pasta, '--aprovacoes', aprov, '--autorizado-pelo-diretor', 'x', '--json']);
  confere('aprovacoes.json ilegível: restaurar recusa e nada muda', il2.code === 1 && JSON.parse(il2.out).ok === false && hashPasta(pasta) === h2);
  const il3 = JSON.parse(cli(['medir', '--composicao', 'AttackDual_903_903', '--pasta', pasta, '--aprovacoes', aprov, '--json']).out);
  confere('aprovacoes.json ilegível: medir diz no estado (sem cair)', il3.ok && il3.estado.aprovacoes_ilegiveis === true && /ilegível/.test(il3.estado.texto));
  const nao = cli(['medir', '--composicao', 'nao_existe', '--pasta', pasta, '--json']);
  confere('medir --composicao que não existe: { ok: false, erro }, código 1', nao.code === 1 && JSON.parse(nao.out).ok === false);
} finally { rmSync(tmp, { recursive: true, force: true }); }

// ==== 4b. --aprovacoes com a pasta real (item 1): recusado ANTES de qualquer chamada (sem --aplicar na pasta real) =========
console.log('== 4b. --aprovacoes só com --pasta de teste');
const vazio = path.join(os.tmpdir(), 'bancada8-vazio.json');
writeFileSync(vazio, JSON.stringify({ registros: [] }));
const recusa = (op) => { try { confereOp(op); return false; } catch (e) { return /só vale junto com --pasta fora/.test(e.message); } };
confere('confereOp: --aprovacoes sem --pasta recusado', recusa({ aprovacoes: vazio }));
confere('confereOp: --aprovacoes com --pasta = a real recusado (também com outra caixa)', recusa({ aprovacoes: vazio, pasta: PASTA_REAL }) && recusa({ aprovacoes: vazio, pasta: PASTA_REAL.toUpperCase() }));
confere('confereOp: --aprovacoes com --pasta dentro da real ou que contém a real recusado', recusa({ aprovacoes: vazio, pasta: path.join(PASTA_REAL, 'historico') }) && recusa({ aprovacoes: vazio, pasta: L.AQUI }));
confere('confereOp: --aprovacoes com --pasta de teste aceito; sem --aprovacoes, a pasta real lê o aprovacoes.json real', !recusa({ aprovacoes: vazio, pasta: os.tmpdir() }) && !recusa({ pasta: PASTA_REAL }));
const cr = cli(['ciclo', '--composicao', 'AttackDual_903_903', '--aprovacoes', vazio, '--json']);
confere('cli ciclo --aprovacoes sem --pasta: { ok: false, erro } (o ensaio nem mede)', cr.code === 1 && /só vale junto com --pasta/.test(JSON.parse(cr.out).erro));
const cr2 = cli(['versoes', '--composicao', 'AttackDual_903_903', '--pasta', PASTA_REAL, '--aprovacoes', vazio, '--json']);
confere('cli versoes --pasta real --aprovacoes: recusado', cr2.code === 1 && JSON.parse(cr2.out).ok === false);
rmSync(vazio, { force: true });

// ==== 5. estado derivado ==================================================================================================
console.log('== 5. estado derivado');
const k0 = { dentro: 10, fora: 0, erros_objetivos: 0, medidas: 48, artistico: 2 }, k1 = { dentro: 9, fora: 1, erros_objetivos: 0, medidas: 48, artistico: 2 };
confere('sem veredito e tudo dentro: "passou nos testes técnicos (regras versão X)", nunca aprovada', estadoDaComposicao('X', 1, { registros: [] }, k0, 'r v1').estado === 'passou nos testes técnicos' && /regras versão r v1/.test(estadoDaComposicao('X', 1, { registros: [] }, k0, 'r v1').texto));
const tx = estadoDaComposicao('X', 1, { registros: [] }, { dentro: 2, fora: 0, erros_objetivos: 0, medidas: 48, artistico: 2 }, 'r v1').texto;
confere('texto do estado: "2 de 2 métricas com referência dentro; 48 medidas sem referência; artístico espera o Diretor", nunca "aprovad"',
  /^2 de 2 métricas com referência dentro; 48 medidas sem referência; artístico \(2\) espera o Diretor/.test(tx) && !/aprovad/i.test(tx), tx);
confere('com algo fora: "medida"', estadoDaComposicao('X', 1, { registros: [] }, k1, 'r v1').estado === 'medida');
const ap1 = { registros: [{ tipo: 'composicao', composicao: 'X', revisao: 1, veredito: 'aprovado', data: 'd' }] };
confere('aprovada só pelo veredito em aprovacoes.json, e só aquela revisão', estadoDaComposicao('X', 1, ap1, k1, '').estado === 'aprovada pelo Diretor' && estadoDaComposicao('X', 2, ap1, k0, '').estado === 'passou nos testes técnicos' && estadoDaComposicao('X', 2, ap1, k0, '').travada);
confere('reprovada', estadoDaComposicao('X', 1, { registros: [{ ...ap1.registros[0], veredito: 'reprovado' }] }, k0, '').estado === 'reprovada pelo Diretor');

// ==== 6. raio dos monstros ==================================================================================================
console.log('== 6. monstros de Lorencia (Game.cs, MonsterCatalog.cs)');
const txt = arquivosDoCliente(), cl = lerCliente(txt.game), lo = lorencia(txt.catalogo);
confere('Game.cs: 14 Looks, Elite Bull Fighter = Bull Fighter × 1,12, Budge Dragon voa 1,1 m (Flyers com várias por linha)', Object.keys(cl.looks).length === 14 && cl.variantes['Elite Bull Fighter'].escala === 1.12 && cl.voo['Budge Dragon'] === 1.1 && cl.voo['Golden Budge Dragon'] === 1.2 && cl.looks.Giant.raio === 0.9);
confere('Lorencia: 8 tipos, 290 monstros', lo.length === 8 && lo.reduce((u, x) => u + x.quantidade, 0) === 290, JSON.stringify(lo));
// item 13: Game.cs falso com valor que não é literal, Looks que falta, ClickLayer que falta → erro alto
const lanca = (f, re) => { try { f(); return false; } catch (e) { return re.test(e.message); } };
const naoLiteral = txt.game.replace(/\["Hound"\] = \("hound", ([0-9.]+f), [0-9.]+f,/, '["Hound"] = ("hound", $1, RaioPadrao,');
confere('Game.cs falso: Looks["Hound"] com raio que não é literal → "não consegui ler Looks["Hound"] em Game.cs:linha"', naoLiteral !== txt.game && lanca(() => lerCliente(naoLiteral), /não consegui ler Looks\["Hound"\] em Game\.cs:\d+/));
confere('Game.cs falso: sem ClickLayer → erro', lanca(() => lerCliente(txt.game.replace(/const\s+uint\s+ClickLayer\s*=\s*\d+;/, '')), /ClickLayer/));
confere('Game.cs falso: sem o bloco Looks → erro', lanca(() => lerCliente(txt.game.replace('Looks = new()', 'Aparencias = new()')), /não consegui ler Looks/));
const semGiant = txt.game.replace(/\s*\["Giant"\] = \([^\n]*\),?/, '');
confere('Game.cs falso: monstro de Lorencia sem Looks → erro na tabela (nunca a cápsula padrão)', semGiant !== txt.game && lanca(() => tabelaMonstros([], L.regras(), { ...txt, game: semGiant }), /não consegui ler Looks\["Giant"\]/));
// item 12: as distâncias e o fator vêm de regras_do_jogo.json e batem com Game.cs
const al = L.regras().alcance, num1 = (re) => Number(re.exec(txt.game)?.[1]);
confere('regras_do_jogo.json alcance = Game.cs (AttackRange, ChaseSlack, Radius × fator)', al.attack_range_m === num1(/AttackRange\s*=\s*([0-9.]+)f/) && al.chase_slack_m === num1(/ChaseSlack\s*=\s*([0-9.]+)f/) &&
  al.capsula_altura_min_fator_raio === num1(/look\.Radius \* ([0-9.]+)f/), JSON.stringify(al));
confere('tabela sem o bloco alcance nas regras → erro', lanca(() => tabelaMonstros([], { metricas: {} }, txt), /alcance/));
// item 5: a colisão lida da máscara do PLAYER contra a ClickLayer (não da máscara do monstro), sem booleano
const cena = lerCena(txt.cena), col = colisaoLida(cl, cena);
confere('herói × cápsula: lido em Game.tscn:linha e Game.cs:linha; 1 & 4 = 0 → não bate (padrão do Godot dito)', /Game\.tscn:\d+/.test(col) && /Game\.cs:\d+ \(ClickLayer = 4\)/.test(col) && /não bate/.test(col) && /padrão do Godot/.test(col) && cena.collision_mask === null);
const cenaQueBate = txt.cena.replace('[node name="Player" type="CharacterBody3D" parent="."]', '[node name="Player" type="CharacterBody3D" parent="."]\ncollision_mask = 5');
confere('Game.tscn falso com o Player na máscara 5: a leitura diz que BATE', /BATE/.test(colisaoLida(cl, lerCena(cenaQueBate))));
const segs = [];
const tAl = alcance(L.lerIndice());
const tm = tAl.monstros, bd = tm.linhas.find((x) => x.nome === 'Budge Dragon');
confere('tabela: formato e versão; cápsula do clique e corpo em contagens separadas', tm.formato === 'bancada-monstros' && tm.versao === 1 && tm.linhas.every((x) => x.encostam_na_capsula && x.encostam_no_corpo && x.capsula_do_clique && x.corpo));
confere('corpo = cilindro da malha: raio p90 ≤ máximo, mediana ≤ p90; altura = faixa da malha', tm.linhas.every((x) => x.corpo.raio_mediana_m <= x.corpo.raio_p90_m && x.corpo.raio_p90_m <= x.corpo.raio_max_m && x.corpo.raio_m === x.corpo.raio_p90_m && x.corpo.topo_m > x.corpo.base_m));
confere(`Budge Dragon: o corpo voa (de ~1,25 a ~2,6 m; ${bd.corpo.base_m.toFixed(2)}–${bd.corpo.topo_m.toFixed(2)}), a cápsula fica no chão`, bd.corpo.base_m > 1.1 && bd.corpo.base_m < 1.4 && bd.corpo.topo_m > 2.4 && bd.corpo.topo_m < 2.8 && bd.capsula_do_clique.de_m === 0);
const md = textoMonstros(tm);
confere('o texto diz "cápsula do clique", não "raio real" nem "tamanho do tronco"; diz o que não foi conferido (escala do .glb)', /cápsula do clique/i.test(md) && !/raio real/i.test(md) && !/tronco/i.test(md) && /escala com que o Godot importa/.test(md) && /mistura asa, braço e arma/.test(md));
// item 12: comando antigo com --json devolve { ok: false, erro }
const velho = cli(['medir', '--clipe', 'NaoExiste', '--json']);
confere('comando antigo (medir --clipe) com --json: erro no contrato { ok: false, erro }', velho.code === 1 && JSON.parse(velho.out).ok === false);

const depois = Object.fromEntries(Object.keys(reais).map((x) => [x, hashPasta(path.join(L.AQUI, x))]));
confere('composicoes/, perfis/, referencias/ e aprovacoes.json reais não mudaram', JSON.stringify(depois) === JSON.stringify(reais));
console.log(falhas ? `\nFALHOU: ${falhas}` : '\nOK: rodada 8 (efeitos, ciclo, versões, estado, monstros)');
process.exit(falhas ? 1 : 0);
