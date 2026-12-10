// Confere as MEDIDAS DO GOLPE da Bancada (rodada 7 e correções) com as mesmas contas da página (pagina/golpe.js,
// perfis.js) contra conta à parte, no herói do jogo, e a validação das referências.
//
//   node Tools/Bancada/testes/validar_golpe.mjs
//
// 1. fases pela ANIMATION_BIBLE.md §4: somam T; a execução contém o acerto (ou termina antes dele) e bate com uma busca à
//    parte; as fases de AttackDual, Attack, Attack2H e AttackDual2 contra as do QA; casos de borda em curvas feitas à mão
//    (pico depois do acerto, nenhum trecho acima do limiar, uma arma, nenhuma arma, pose segurada no limite);
// 2. velocidade da ponta e caminho contra conta à parte; pico e alcance contra amostragem fina (até 2% abaixo);
// 3. comparar um clipe com ele mesmo dá zero; alvo ou parâmetros diferentes viram aviso, não diferença; comparar nunca lança;
// 4. a referência reabre idêntica; testes/casos_medidas.json com o mesmo veredito na página e no servidor
//    (testes/validar_medidas.py, que também confere a gravação e as rotas HTTP na porta 8767 com pasta temporária);
// 5. a referência de partida contra o herói do jogo: diferença zero;
// 6. registros: medida sem referência é "medida" (fora da contagem); as três classes só com fonte; regras_do_jogo.json
//    igual ao Game.cs; continuidade de laço; picos do cotovelo com quaternion feito à mão; último quadro do clipe;
// 7. erros do comando (cli.mjs).
// Grava Tools/Bancada/saida/validacao_golpe.txt. Sai com código 1 se algo falhar.

import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as G from '../pagina/golpe.js';
import * as P from '../pagina/perfis.js';
import { lamina } from '../pagina/rajada.js';
import { contexto } from '../pagina/rastro.js';
import { quadrosDo } from '../pagina/contas.js';
import { medirClipe, referencia, compararCom } from '../cli.mjs';

const linhas = [];
let falhas = 0;
const ok = (cond, msg) => { linhas.push(`${cond ? 'OK  ' : 'FALHA'} ${msg}`); if (!cond) falhas++; };
const perto = (a, b, tol) => Math.abs(a - b) <= tol;
const pc = (s, T) => ((s / T) * 100).toFixed(1);

const indice = L.lerIndice();
const r = medirClipe(indice, { clipe: 'AttackDual', direita: 903, esquerda: 903, modelo: 'jogo' });
const { g, med } = r, T = med.duracao, tr = med.trajetoria;

// ---- 1. fases ------------------------------------------------------------------------------------------------------------
linhas.push('== 1. fases (ANIMATION_BIBLE.md §4)');
for (const alfa of [0.15, 0.25, 0.35, 0.6]) {
  const F = G.fases(tr, T, med.acerto, { ...G.PARAMETROS_PADRAO, alfa_corte: alfa, beta_segurar_ms: 1.5 });
  ok(F.ok && perto(F.antecipacao + F.execucao + F.recuperacao, T, 1e-12), `alfa ${alfa}: ${(F.antecipacao * 1000).toFixed(1)} + ${(F.execucao * 1000).toFixed(1)} + ${(F.recuperacao * 1000).toFixed(1)} ms = ${(T * 1000).toFixed(1)} ms`);
  ok(F.inicio <= F.fim && Object.values(F.porArma).every((a) => a.inicio === null || (a.inicio >= F.inicio && a.fim <= F.fim)), `alfa ${alfa}: execução do golpe ${pc(F.inicio, T)}–${pc(F.fim, T)}% = união das armas`);
  if (F.segurada) ok(F.segurada.inicio > F.fim && F.segurada.fim <= T + 1e-9, `alfa ${alfa}: pose segurada (${pc(F.segurada.inicio, T)}–${pc(F.segurada.fim, T)}%) dentro da recuperação`);
}
// a execução contra busca à parte: por arma, o trecho ≥ alfa·pico que contém o acerto
{
  const F = med.fases, alfa = med.parametros.alfa_corte, t = tr.t;
  for (const [lado, a] of Object.entries(tr.armas)) {
    const lim = alfa * Math.max(...a.vel);
    let k = 0; while (k + 1 < t.length && t[k + 1] <= med.acerto) k++;      // a amostra no acerto (ou logo antes)
    let i0 = k, i1 = k;
    if (a.vel[k] >= lim) { while (i0 > 0 && a.vel[i0 - 1] >= lim) i0--; while (i1 + 1 < t.length && a.vel[i1 + 1] >= lim) i1++; }
    ok(a.vel[k] >= lim && perto(t[i0], F.porArma[lado].inicio, 1e-12) && perto(t[i1], F.porArma[lado].fim, 1e-12),
      `${lado}: execução à parte ${pc(t[i0], T)}–${pc(t[i1], T)}% = página ${pc(F.porArma[lado].inicio, T)}–${pc(F.porArma[lado].fim, T)}% (contém o acerto)`);
  }
}
// contra o QA (alfa 0,25; ±1 amostra de 1/120 s)
for (const [clipe, d, e, qa, ini, fim] of [['AttackDual', 903, 903, 100, 25.0, 37.5], ['Attack', 903, null, 125], ['Attack2H', 904, null, 92], ['AttackDual2', 903, 903, 125]]) {
  const m = clipe === 'AttackDual' ? med : medirClipe(indice, { clipe, direita: d, esquerda: e }).med, F = m.fases;
  const passo = m.duracao / (m.amostras - 1);
  ok(F.ok && Math.abs(F.execucao * 1000 - qa) <= passo * 1000 + 1e-6 && (ini === undefined || (perto(F.inicio / m.duracao * 100, ini, 0.05) && perto(F.fim / m.duracao * 100, fim, 0.05))),
    `${clipe}: execução ${(F.execucao * 1000).toFixed(1)} ms (${pc(F.inicio, m.duracao)}–${pc(F.fim, m.duracao)}%); QA ${qa} ms${ini !== undefined ? ` (${ini}–${fim}%)` : ''}`);
}
// casos de borda em curvas feitas à mão (t de 0 a 1 s, 101 amostras)
{
  const t = Array.from({ length: 101 }, (_, k) => k / 100);
  const arma = (vel) => ({ vel, velMax: { v: Math.max(...vel), s: t[vel.indexOf(Math.max(...vel))] } });
  const sino = (c, l, h) => t.map((_, k) => (Math.abs(k - Math.round(c * 100)) <= Math.round(l * 100) ? h : 0.2));   // em índices: sem erro de ponto flutuante
  const par = { ...G.PARAMETROS_PADRAO, beta_segurar_ms: 1, segurar_min_s: 0.1 };
  // pico depois do acerto, com um trecho menor antes: a execução é o que termina mais perto antes do acerto
  const v1 = t.map((s) => (s >= 0.1 && s <= 0.2 ? 5 : s >= 0.6 && s <= 0.7 ? 10 : 0.2));
  let F = G.fases({ t, armas: { direita: arma(v1) } }, 1, 0.4, par);
  ok(F.ok && perto(F.inicio, 0.1, 1e-12) && perto(F.fim, 0.2, 1e-12) && F.porArma.direita.como === 'termina antes do acerto', `borda: pico depois do acerto → execução 10–20% (o trecho que termina antes do acerto a 40%)`);
  // pico depois do acerto e nada antes: sem execução, diz por quê
  F = G.fases({ t, armas: { direita: arma(sino(0.65, 0.05, 10)) } }, 1, 0.4, par);
  ok(!F.ok && /depois do acerto/.test(F.motivo), `borda: só corta depois do acerto → sem fases ("${F.motivo.slice(0, 70)}…")`);
  // nenhum trecho acima do limiar (a ponta parada)
  F = G.fases({ t, armas: { direita: arma(t.map(() => 0)) } }, 1, 0.4, par);
  ok(!F.ok && /não se move/.test(F.motivo), 'borda: ponta parada → sem fases (nenhum trecho acima do limiar)');
  // uma arma
  F = G.fases({ t, armas: { esquerda: arma(sino(0.4, 0.05, 10)) } }, 1, 0.4, par);
  ok(F.ok && Object.keys(F.porArma).join() === 'esquerda' && perto(F.execucao, 0.1, 1e-12), 'borda: uma arma (só a esquerda) → execução 100 ms');
  // duas armas: união, cada uma com a sua
  F = G.fases({ t, armas: { direita: arma(sino(0.35, 0.05, 10)), esquerda: arma(sino(0.45, 0.05, 10)) } }, 1, 0.4, par);
  ok(F.ok && perto(F.inicio, 0.3, 1e-12) && perto(F.fim, 0.5, 1e-12) && perto(F.porArma.direita.fim, 0.4, 1e-12) && perto(F.porArma.esquerda.inicio, 0.4, 1e-12), 'borda: duas armas → execução do golpe = união 30–50%, cada arma com a sua');
  // nenhuma arma
  F = G.fases({ t, armas: {} }, 1, 0.4, par);
  ok(!F.ok && /sem arma/.test(F.motivo), 'borda: nenhuma arma → sem fases (diz por quê)');
  // sem acerto
  ok(!G.fases({ t, armas: { direita: arma(v1) } }, 1, null, par).ok, 'borda: sem acerto → sem fases');
  // pose segurada no limite: trecho lento de exatamente segurar_min_s conta; um pouco menor não
  const v2 = t.map((s) => (s >= 0.3 && s <= 0.4 ? 10 : s >= 0.6 && s <= 0.7 ? 0.5 : 3));
  F = G.fases({ t, armas: { direita: arma(v2) } }, 1, 0.35, par);
  ok(F.segurada && perto(F.segurada.duracao, 0.1, 1e-9), `borda: pose segurada de exatamente ${par.segurar_min_s * 1000} ms conta (${(F.segurada?.duracao * 1000).toFixed(1)} ms)`);
  F = G.fases({ t, armas: { direita: arma(v2) } }, 1, 0.35, { ...par, segurar_min_s: 0.11 });
  ok(F.segurada === null && /nenhum trecho/.test(F.motivoSegurada), 'borda: pose segurada 10 ms menor que o mínimo não conta (diz por quê)');
  // abaixo de beta é estrito (< beta)
  F = G.fases({ t, armas: { direita: arma(v2) } }, 1, 0.35, { ...par, beta_segurar_ms: 0.5 });
  ok(F.segurada === null, 'borda: ponta a exatamente beta não está "abaixo de beta"');
  F = G.fases({ t, armas: { direita: arma(v2) } }, 1, 0.35, { ...par, beta_segurar_ms: null });
  ok(F.segurada === null && /sem beta/.test(F.motivoSegurada), 'sem beta (sem perfil): pose segurada não é medida');
}

// ---- 2. velocidade, caminho, pico e alcance --------------------------------------------------------------------------------
linhas.push('== 2. velocidade da ponta, caminho, pico e alcance');
for (const lado of ['direita', 'esquerda']) {
  const a = tr.armas[lado], t = tr.t, n = t.length;
  // cada conta à parte com o seu contexto: o cache de poses de rastro.js arredonda o instante ao µs, e instantes vizinhos
  // de outra conta (a derivada fina) dariam poses de ~1e-7 s ao lado
  const novo = () => contexto(g.h.sk, g.ctx.clip, g.ctx.duracao, g.armas);
  const c1 = novo();
  const pts = t.map((s) => lamina(c1, lado, s, 0).ponta);
  let maxDif = 0, comp = 0;
  for (let k = 0; k < n; k++) {
    const i = k === 0 ? 0 : k - 1, j = k === n - 1 ? n - 1 : k + 1;
    const v = Math.sqrt((pts[j][0] - pts[i][0]) ** 2 + (pts[j][1] - pts[i][1]) ** 2 + (pts[j][2] - pts[i][2]) ** 2) / (t[j] - t[i]);
    maxDif = Math.max(maxDif, Math.abs(v - a.vel[k]));
    if (k) comp += Math.sqrt((pts[k][0] - pts[k - 1][0]) ** 2 + (pts[k][1] - pts[k - 1][1]) ** 2 + (pts[k][2] - pts[k - 1][2]) ** 2);
  }
  ok(maxDif < 1e-9, `${lado}: velocidade da página = diferença central à parte em ${n} amostras (maior diferença ${maxDif.toExponential(1)} m/s)`);
  ok(perto(comp, a.comprimento, 1e-9), `${lado}: caminho da ponta ${comp.toFixed(4)} m = página ${a.comprimento.toFixed(4)} m`);
}
// Pico e alcance na grade de 1/120 s (PASSO do contrato) × amostragem fina à parte, nos 21 golpes do alcance.
// O que isto protege: (1) a grade NUNCA passa do fino — a diferença central da grade é a corda média num intervalo de
// 1/60 s, que não pode passar da maior velocidade ali; e a amostragem fina do alcance contém todos os instantes da
// grade, então o alcance da grade não passa do fino (folga só de float, 1e-9 relativo); (2) REGRESSÃO: o pico e o alcance da grade e os finos de cada golpe ficam
// gravados em testes/regressao_pico_grade.json (com a lei de interpolação de quando foram gravados) e têm de dar o mesmo
// número; mudou a conta, a lei ou o clipe, o teste diz qual golpe mudou. Quanto a grade fica abaixo do fino é a resolução
// da grade (o pico de um golpe rápido dura menos que 1/120 s); é informado por golpe, não é conferido contra um limite.
//   node testes/validar_golpe.mjs --gravar-pico   regrava o arquivo (só quando a mudança é a pretendida)
{
  const ARQ = path.join(L.AQUI, 'testes', 'regressao_pico_grade.json');
  const medidos = {};
  for (const { clipe, postura } of P.golpesDoModelo(indice.aparencia, Object.keys(L.heroi('jogo').clipes))) {
    const [d, e] = L.ARMAS_DA_POSTURA[postura] ?? L.ARMAS_DA_POSTURA[''];
    const gg = L.golpe(indice, { clipe, direita: d, esquerda: e }), trg = G.trajetoria(gg.ctx), TT = gg.ctx.duracao;
    for (const [lado, a] of Object.entries(trg.armas)) {
      const c2 = contexto(gg.h.sk, gg.ctx.clip, TT, gg.armas), c3 = contexto(gg.h.sk, gg.ctx.clip, TT, gg.armas);
      const s0 = a.velMax.s, h = 1e-4;
      let fina = 0, xFino = -Infinity;
      for (let s = Math.max(h, s0 - 1 / 60); s <= Math.min(TT - h, s0 + 1 / 60); s += 1 / 2400) {
        const p = lamina(c2, lado, s - h, 0).ponta, q = lamina(c2, lado, s + h, 0).ponta;
        fina = Math.max(fina, Math.hypot(q[0] - p[0], q[1] - p[1], q[2] - p[2]) / (2 * h));
      }
      // a amostragem fina do alcance é a da grade dividida em 20 (t = k·T/(20·N), N = round(T·120)): cada instante da
      // grade está nela exatamente (a duração vem em float32 e não é múltipla exata de 1/120 s)
      const NF = 20 * Math.max(2, Math.round(TT * 120));
      for (let k = 0; k <= NF; k++) xFino = Math.max(xFino, lamina(c3, lado, (k * TT) / NF, 0).ponta[0]);
      medidos[`${clipe}|${lado}`] = { pico_grade_ms: a.velMax.v, pico_fino_ms: fina, alcance_grade_m: a.alcance.x, alcance_fino_m: xFino };
    }
  }
  const nGolpes = Object.keys(medidos).length;
  const tudo = Object.entries(medidos);
  const acimaPico = tudo.filter(([, m]) => m.pico_grade_ms > m.pico_fino_ms * (1 + 1e-9)), acimaAlc = tudo.filter(([, m]) => m.alcance_grade_m > m.alcance_fino_m + 1e-9 * Math.abs(m.alcance_fino_m));
  ok(!acimaPico.length, `${nGolpes} golpes: o pico da grade nunca passa do pico fino${acimaPico.length ? ` (passa em ${acimaPico.map(([k]) => k).join(', ')})` : ''}`);
  ok(!acimaAlc.length, `${nGolpes} golpes: o alcance da grade nunca passa do alcance fino${acimaAlc.length ? ` (passa em ${acimaAlc.map(([k]) => k).join(', ')})` : ''}`);
  for (const [k, m] of tudo) linhas.push(`     (medida) ${k}: pico grade ${m.pico_grade_ms.toFixed(2)} × fino ${m.pico_fino_ms.toFixed(2)} m/s (${((1 - m.pico_grade_ms / m.pico_fino_ms) * 100).toFixed(2)}% abaixo); alcance ${(m.alcance_grade_m).toFixed(4)} × ${(m.alcance_fino_m).toFixed(4)} m`);
  if (process.argv.includes('--gravar-pico')) {
    writeFileSync(ARQ, JSON.stringify({ formato: 'bancada-regressao-pico', versao: 1, lei_de_interpolacao: 'glb.js valorNaTrilha (slerp na rotação)', data: new Date().toISOString().slice(0, 10),
      nota: 'Regressão, não esperado: o pico da velocidade da ponta e o alcance na grade de 1/120 s e na amostragem fina (1/2400 s) de cada golpe do alcance, armas padrão da postura. Ver validar_golpe.mjs, seção 2.', golpes: medidos }, null, 1) + '\n');
    linhas.push(`     gravado ${path.relative(L.AQUI, ARQ)} (${nGolpes} golpes)`);
  } else {
    let reg = null;
    try { reg = JSON.parse(readFileSync(ARQ, 'utf8')); } catch { /* falta o arquivo */ }
    const mudou = !reg || reg.formato !== 'bancada-regressao-pico' || reg.versao !== 1 ? ['(sem o arquivo de regressão)'] :
      [...new Set([...Object.keys(reg.golpes), ...Object.keys(medidos)])].filter((k) => !reg.golpes[k] || !medidos[k] || Object.keys(medidos[k]).some((c) => Math.abs(medidos[k][c] - reg.golpes[k][c]) > 1e-9 * Math.max(1, Math.abs(reg.golpes[k][c]))));
    ok(!mudou.length, `regressão (testes/regressao_pico_grade.json): pico e alcance, grade e fino, iguais nos ${nGolpes} golpes${mudou.length ? `; MUDOU: ${mudou.join(', ')}` : ''}`);
  }
}
ok(tr.t.length === Math.round(T * 120) + 1, `amostragem fixa: ${tr.t.length} instantes de ${(T / (tr.t.length - 1) * 1000).toFixed(3)} ms`);

// ---- 3. comparar --------------------------------------------------------------------------------------------------------
linhas.push('== 3. comparar');
{
  const a = referencia(r, 'mesmo', 'teste'), b = referencia(medirClipe(indice, { clipe: 'AttackDual', direita: 903, esquerda: 903 }), 'mesmo', 'teste');
  const c = P.compararReferencias(a, b);
  ok(c.ok && c.linhas.length > 40 && c.linhas.every((l) => l.diferenca === 0) && !c.avisos.length, `o clipe contra ele mesmo: ${c.linhas.length} medidas com diferença 0, sem aviso`);
  ok(Object.values(c.curvas).every((x) => x.ponta_m === 0 && x.velocidade_ms === 0), `curvas: ${JSON.stringify(c.curvas)}`);
  const outro = referencia(medirClipe(indice, { clipe: 'AttackDual', direita: 903, esquerda: 903, alvoDistancia: 2.4 }), 'outro', 'teste');
  const d = P.compararReferencias(outro, b);
  const comMotivo = d.linhas.filter((l) => l.motivo === 'alvo diferente').map((l) => l.metrica);
  ok(d.ok && d.avisos.length === 1 && /alvo/.test(d.avisos[0]) && comMotivo.length === 4 && d.linhas.every((l) => l.motivo || l.diferenca === 0),
    `alvo a 2,4 m × referência a 2,0 m: um aviso; as ${comMotivo.length} medidas do alvo ficam "alvo diferente" (sem diferença), o resto 0`);
  const par = structuredClone(b); par.parametros.alfa_corte = 0.3;
  const e = P.compararReferencias(a, par);
  ok(e.ok && e.avisos.some((x) => /parâmetros/.test(x)) && e.linhas.filter((l) => l.metrica.startsWith('fases.')).every((l) => l.motivo === 'parâmetros diferentes'), 'parâmetros diferentes: aviso, e as fases não são comparadas');
  let lancou = false, res = [];
  try { res = [P.compararReferencias(a, null), P.compararReferencias(a, { medidas: ['qualquer'] }), P.compararReferencias(a, { ...b, medidas: [{ chave: 1 }] }), P.compararReferencias(null, b)]; } catch { lancou = true; }
  ok(!lancou && res.every((x) => x.ok === false && typeof x.erro === 'string'), `comparar nunca lança: ${res.map((x) => x.erro?.slice(0, 40)).join(' | ')}`);
  const cl = compararCom(indice, { ...b, clipe: 'Nada' }, 'jogo');
  ok(cl.ok === false && typeof cl.erro === 'string', `compararCom com referência de clipe que não existe: { ok: false } (${cl.erro})`);
}

// ---- 4. referência reaberta e casos compartilhados ----------------------------------------------------------------------
linhas.push('== 4. referência reaberta e testes/casos_medidas.json');
{
  const ref = referencia(r, 'teste_reabrir', 'teste automático (pasta temporária)');
  const py = spawnSync('python', ['-I', '-B', '-c', `
import json, sys, tempfile, pathlib
sys.path.insert(0, sys.argv[1])
import medidas as Me
d = json.loads(sys.stdin.buffer.read().decode("utf-8"))
with tempfile.TemporaryDirectory() as tmp:
    p = pathlib.Path(tmp)
    Me.gravar("teste_reabrir", d, pasta=p)
    print(json.dumps({"lida": json.loads((p / "teste_reabrir.json").read_text(encoding="utf-8")), "erros": Me.validar(d)}))
`, L.AQUI], { input: JSON.stringify(ref), encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  const o = py.status === 0 ? JSON.parse(py.stdout) : null;
  ok(o && JSON.stringify(o.lida) === JSON.stringify(ref) && o.erros.length === 0, 'a referência gravada (medidas.py, pasta temporária) reabre com o mesmo JSON e passa nos dois validadores' + (o ? '' : ': ' + py.stderr.slice(-200)));
  ok(P.validarReferencia(JSON.parse(JSON.stringify(ref))).length === 0 && ref.alvo && ref.parametros.beta_segurar_ms === 1.5, 'a referência guarda o alvo e os parâmetros');
  const casos = JSON.parse(readFileSync(path.join(L.AQUI, 'testes', 'casos_medidas.json'), 'utf8'));
  const aplica = (base, trocas) => {
    let c = structuredClone(base);
    for (const [cam, v] of trocas) {
      if (!cam.length) { c = v; continue; }
      let x = c; for (const k of cam.slice(0, -1)) x = x[k];
      if (v === '@apagar') delete x[cam[cam.length - 1]]; else x[cam[cam.length - 1]] = v;
    }
    return c;
  };
  let bateu = 0;
  for (const caso of casos.casos) {
    let v;
    try { v = P.validarReferencia(aplica(casos.base, caso.trocas)).length ? 'recusa' : 'aceita'; } catch { v = 'QUEBROU'; }
    if (v === caso.veredito) bateu++; else ok(false, `${caso.veredito}: ${caso.motivo} (deu ${v})`);
  }
  ok(bateu === casos.casos.length, `página: ${bateu} de ${casos.casos.length} casos com o veredito escrito`);
  const s = spawnSync('python', ['-B', path.join(L.AQUI, 'testes', 'validar_medidas.py')], { encoding: 'utf8' });
  ok(s.status === 0, `servidor (testes/validar_medidas.py): os mesmos casos, a gravação e as rotas HTTP — ${(s.stdout || '').trim().split('\n').pop()}`);
}

// ---- 5. a referência de partida -----------------------------------------------------------------------------------------
linhas.push('== 5. referência de partida × herói do jogo e × candidato');
{
  const ref = JSON.parse(readFileSync(path.join(L.AQUI, 'referencias', 'medidas', 'AttackDual_903_903_jogo.json'), 'utf8'));
  ok(P.validarReferencia(ref).length === 0 && /não aprovada pelo Diretor/.test(ref.origem) && ref.versao === P.VERSAO_REF, `válida (versão ${ref.versao}) e marcada "${ref.origem.slice(0, 60)}…"`);
  const c = compararCom(indice, ref, 'jogo');
  ok(c.ok && c.linhas.length === ref.medidas.length && c.linhas.every((l) => l.diferenca === 0) && !c.avisos.length, `jogo: ${c.linhas?.length} medidas com diferença 0, sem aviso`);
  ok(c.ok && Object.values(c.curvas).every((x) => x.ponta_m === 0 && x.velocidade_ms === 0), 'jogo: curvas com diferença 0');
  const k = compararCom(indice, ref, 'candidato');
  linhas.push(`     (medida, não é conferência) candidato: ${k.ok ? `${k.linhas.filter((l) => l.diferenca !== 0).length} de ${k.linhas.length} medidas diferentes` : k.erro}`);
}

// ---- 6. registros, regras e outras medidas ------------------------------------------------------------------------------
linhas.push('== 6. registros, regras do jogo e outras medidas');
{
  const regs = r.registros;
  const campos = ['metrica', 'valor', 'esperado', 'tolerancia', 'gravidade', 'classe', 'evidencia', 'sugestao', 'origem_do_limite'];
  ok(regs.every((x) => campos.every((c) => c in x)), 'todo registro tem metrica, valor, esperado, tolerancia, gravidade, classe, evidencia, sugestao, origem_do_limite');
  ok(regs.every((x) => !('nota' in x) && !('pontuacao' in x)), 'nenhum registro tem nota');
  const semRef = regs.filter((x) => x.estado === 'sem referência');
  ok(semRef.length > 30 && semRef.every((x) => x.classe === P.MEDIDA && x.gravidade === null && x.esperado === null && x.origem_do_limite === null), `${semRef.length} sem referência: todas com classe "medida", sem gravidade nem esperado`);
  ok(regs.filter((x) => P.CLASSES.includes(x.classe) && x.classe !== 'avaliação artística').every((x) => typeof x.origem_do_limite === 'string' && x.origem_do_limite && x.esperado), 'erro objetivo e aviso técnico só com esperado e fonte');
  const c = r.contagem;
  ok(c.medidas === semRef.length && c.dentro + c.fora + c.medidas + c.artistico + c.sem_valor === regs.length, `contagem: ${P.textoContagem(c)}`);
  const art = regs.filter((x) => x.classe === 'avaliação artística');
  ok(art.length === 1 && art[0].valor === null && art[0].gravidade === null, 'o artístico não tem número nem gravidade');
  // regras do jogo: lidas do Game.cs
  const game = readFileSync(path.join(L.RAIZ, 'Client', 'Scripts', 'Game.cs'), 'utf8');
  const corte = Number(/ActionCutPoint\s*=\s*([0-9.]+)f?/.exec(game)?.[1]);
  const regras = L.regras();
  const entradas = Object.values(regras.metricas);
  ok(Number.isFinite(corte) && entradas.length === 2 && entradas.every((e) => perto(e.esperado.max, corte * 100, 1e-9) && e.classe === 'erro objetivo' && !('provisorio' in e) && /ActionCutPoint/.test(e.fonte)),
    `regras_do_jogo.json: corte por andar ${entradas.map((e) => e.esperado.max).join(' e ')}% = Game.cs ActionCutPoint ${corte}; erro objetivo, sem "provisorio"`);
  ok(!('regra.acerto_antes_do_corte' in L.perfis().get('ataque_duplo').metricas), 'o corte por andar saiu do perfil ataque_duplo (vale para todo golpe)');
  const atk = medirClipe(indice, { clipe: 'Attack2H', direita: 904 });
  ok(atk.perfil === null && atk.registros.filter((x) => x.metrica.startsWith('regra.')).every((x) => x.classe === 'erro objetivo' && x.estado === 'dentro'), 'Attack2H (sem perfil): as duas regras do corte valem e ficam dentro');
  const perfil = L.perfis().get('ataque_duplo');
  const ent = [...Object.values(perfil.parametros), ...Object.values(perfil.metricas)];
  ok(ent.every((e) => typeof e.fonte === 'string' && e.fonte && e.provisorio === true) && perfil.parametros.beta_segurar_ms.valor === 1.5, `perfil ataque_duplo: ${ent.length} entradas com fonte e provisorio; beta 1,5 m/s`);
  const falso = P.registros({ ...med, acerto: 0.6 * T }, perfil, {}, '2026-01-01', regras).find((x) => x.metrica === 'regra.acerto_antes_do_corte');
  ok(falso.estado === 'fora' && falso.gravidade === 2, 'acerto a 60% (depois do corte a 55%): erro objetivo fora, gravidade 2');
  // continuidade de laço
  const idle = L.golpe(indice, { clipe: 'Idle', direita: 903 });
  const mi = G.medirGolpe(idle.ctx, { clipe: 'Idle', acerto: null });
  ok(mi.continuidade?.tipo === 'laco' && !mi.fases.ok, `Idle (laço): último × primeiro quadro, maior ${mi.continuidade.maior.junta} ${mi.continuidade.maior.graus.toFixed(4)}°; sem fases (${mi.fases.motivo})`);
  // picos do cotovelo com quaternion feito à mão (sem G.giro nem G.anguloEntre)
  const quat = (M) => {
    const c = [0, 1, 2].map((j) => Math.hypot(M[j], M[4 + j], M[8 + j]));
    const m = (i, j) => M[i * 4 + j] / c[j];
    const tr2 = m(0, 0) + m(1, 1) + m(2, 2);
    let w, x, y, z;
    if (tr2 > 0) { const s = Math.sqrt(tr2 + 1) * 2; w = s / 4; x = (m(2, 1) - m(1, 2)) / s; y = (m(0, 2) - m(2, 0)) / s; z = (m(1, 0) - m(0, 1)) / s; }
    else if (m(0, 0) > m(1, 1) && m(0, 0) > m(2, 2)) { const s = Math.sqrt(1 + m(0, 0) - m(1, 1) - m(2, 2)) * 2; w = (m(2, 1) - m(1, 2)) / s; x = s / 4; y = (m(0, 1) + m(1, 0)) / s; z = (m(0, 2) + m(2, 0)) / s; }
    else if (m(1, 1) > m(2, 2)) { const s = Math.sqrt(1 + m(1, 1) - m(0, 0) - m(2, 2)) * 2; w = (m(0, 2) - m(2, 0)) / s; x = (m(0, 1) + m(1, 0)) / s; y = s / 4; z = (m(1, 2) + m(2, 1)) / s; }
    else { const s = Math.sqrt(1 + m(2, 2) - m(0, 0) - m(1, 1)) * 2; w = (m(1, 0) - m(0, 1)) / s; x = (m(0, 2) + m(2, 0)) / s; y = (m(1, 2) + m(2, 1)) / s; z = s / 4; }
    const n = Math.hypot(w, x, y, z);
    return [w / n, x / n, y / n, z / n];
  };
  const ang = (a, b) => (2 * Math.acos(Math.min(1, Math.abs(a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3]))) * 180) / Math.PI;
  const pk = med.picos.find((p) => p.osso === 'RightForeArm'), ts = G.quadros(T), i = g.h.sk.index.RightForeArm;
  const Q = ts.map((s) => quat(g.h.sk.sample(g.ctx.clip, s)[i]));
  const w = []; for (let k = 0; k + 1 < ts.length; k++) w.push(ang(Q[k], Q[k + 1]) / (ts[k + 1] - ts[k]));
  let mud = 0; for (let k = 0; k + 1 < w.length; k++) mud = Math.max(mud, Math.abs(w[k + 1] - w[k]));
  ok(perto(Math.max(...w), pk.max.v, 1e-6 * pk.max.v) && perto(mud, pk.mudanca.v, 1e-6 * pk.mudanca.v), `cotovelo direito com quaternion à mão: pico ${Math.max(...w).toFixed(2)} × ${pk.max.v.toFixed(2)}°/s, mudança ${mud.toFixed(2)} × ${pk.mudanca.v.toFixed(2)}°/s`);
  // último instante do clipe
  const q1 = G.quadros(0.81), q2 = G.quadros(0.8);
  ok(perto(q1[q1.length - 1], 0.81, 1e-15) && q1.length === 26 && q2.length === 25 && perto(q2[24], 0.8, 1e-15), `quadros: 0,81 s termina em 0,81 (${q1.length} instantes); 0,8 s tem 25 (o último em 0,8)`);
  const d2 = G.medirGolpe(contexto(g.h.sk, g.ctx.clip, quadrosDo(g.h, 'AttackDual').duracao, g.armas), { acerto: g.acerto, alvo: L.alvo(), idle: g.idle, clipe: 'AttackDual', parametros: P.parametrosDoPerfil(perfil) });
  ok(JSON.stringify(P.medidas(d2)) === JSON.stringify(P.medidas(med)), 'medir de novo (contexto novo) dá exatamente o mesmo');
}

// ---- 7. erros do comando -------------------------------------------------------------------------------------------------
linhas.push('== 7. erros do comando (cli.mjs)');
for (const [args, re] of [
  [['medir', '--clipe', 'AttackDual', '--direita', '99999', '--esquerda', '903'], /não existe no catálogo/],
  [['medir', '--clipe', 'AttackDual', '--direita', '2'], /não é arma de mão direita/],
  [['medir', '--clipe', 'AttackDual', '--direita', '903'], /postura/],
  [['medir', '--clipe', 'Attack', '--direita', '903', '--perfil', 'constructor'], /não há o perfil/],
  [['medir', '--clipe', 'Attack', '--direita', '903', '--perfil', 'regras_do_jogo'], /não há o perfil/],
  [['medir', '--clipe', 'Attack', '--direita', '903', '--alvo-raio', '0'], /maior que 0/],
  [['medir', '--clipe', 'Attack', '--direita', '903', '--alvo-distancia', 'abc'], /maior que 0/],
  [['medir', '--clipe', 'Nada', '--direita', '903'], /não existe no modelo/],
  [['comparar', '../fora'], /uso: comparar/],
  [['comparar', 'nao_existe'], /não há a referência/],
  [['voar'], /uso:/],
]) {
  const s = spawnSync('node', [path.join(L.AQUI, 'cli.mjs'), ...args], { encoding: 'utf8' });
  ok(s.status === 1 && re.test(s.stderr), `${args.join(' ')} → código ${s.status}: ${s.stderr.trim().slice(0, 90)}`);
}

const txt = `Validação das medidas do golpe (rodada 7 e correções) — ${new Date().toISOString().slice(0, 10)}\n\n${linhas.join('\n')}\n\n${falhas ? `${falhas} FALHA(S)` : 'Tudo OK'}\n`;
mkdirSync(path.join(L.AQUI, 'saida'), { recursive: true });
writeFileSync(path.join(L.AQUI, 'saida', 'validacao_golpe.txt'), txt);
console.log(txt);
process.exit(falhas ? 1 : 0);
