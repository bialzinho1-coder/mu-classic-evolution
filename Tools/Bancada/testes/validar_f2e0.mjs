// Bancada de Animação, F2-E0: o que a Fase 1 deixou pendente no lado da bancada.
//
//   node Tools/Bancada/testes/validar_f2e0.mjs
//
// A. VELOCIDADE DO GOLPE (tempo real × tempo do clipe; pagina/tempo.js). v = velocidade do golpe: em 1 s de tempo real
//    passam v segundos do clipe. As contas, escritas aqui à parte e conferidas contra rastro.js, rajada.js,
//    efeitos_registro.js e esperado.js:
//      fita       a persistência (s reais) cobre persistência × v segundos do clipe:
//                 começo = max(t − persistência × v, início × T), fim = min(t, fim × T);
//                 vida de cada amostra = 1 − (t − s) ÷ (persistência × v)
//      partícula  nasce no disparo (s do clipe, não muda com v) e morre em disparo + vida × v (s do clipe);
//                 no tempo real: nasce em disparo ÷ v e morre em disparo ÷ v + vida; idade = (t − disparo) ÷ v
//      medidas    rastro.sobra = fim × T ÷ v + persistência − T ÷ v;  rajada.sobra = disparo ÷ v + vida − T ÷ v;
//                 rajada.atraso = |disparo − acerto × T| ÷ v   (tudo em tempo real; 0 se cabe)
//    A 1× nada muda (x × 1 e x ÷ 1 são exatos): contexto sem velocidade = contexto com velocidade 1, e a conta de antes.
// B. P-24: o "no jogo hoje" do rastro é CALCULADO (regra lida do código do jogo pelo servidor + arquivo exportado); o campo
//    no_jogo_hoje do arquivo fica como está e a divergência é INFORMAÇÃO (campo de registro vencido, não medida do efeito):
//    medida sem referência no registro, nunca "fora", e não tira a composição de "passou nos testes técnicos".
// C. LIMITES_EFEITO (pagina/rastro.js) × perfis: os dois lugares têm de dizer o mesmo número.
// D. A POSTURA PELO QUE ESTÁ NAS MÃOS (pagina/montagem.js montar = HeroGearView.Show): "Punho" só com as duas mãos vazias,
//    "Escudo" com escudo e a direita vazia; "Cidade" é camada (arma guardada), não postura. Os nomes vêm de WeaponLooks.cs
//    e os clipes de aparencia.json (os dois só lidos).
// Nada é gravado: as pastas de composições (a da bancada e a do jogo) são conferidas antes e depois.

import { readFileSync, existsSync, readdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as C from '../pagina/composicao.js';
import * as Rt from '../pagina/rastro.js';
import * as Rj from '../pagina/rajada.js';
import * as T from '../pagina/tempo.js';
import * as M from '../pagina/montagem.js';
import { medirEfeitos, registrosDeEfeito, METRICAS_EFEITO } from '../pagina/efeitos_registro.js';
import * as E from '../pagina/esperado.js';
import { VELOCIDADE_MEDIDA } from '../pagina/efeito_chaves.js';
import { medirComposicao, lerComposicao } from '../composicoes.mjs';
import { estadoDaComposicao } from '../pagina/versoes.js';
import { FPS } from '../pagina/golpe.js';

const AQUI = path.dirname(fileURLToPath(import.meta.url)), CLI = path.join(AQUI, '..', 'cli.mjs');
let falhas = 0, oks = 0;
const confere = (nome, ok, det = '') => { console.log(`${ok ? 'OK    ' : 'FALHOU'} ${nome}${det ? ' — ' + det : ''}`); if (ok) oks++; else falhas++; };
const perto = (a, b, tol = 1e-12) => Math.abs(a - b) <= tol;
const igual = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const sha = (p) => createHash('sha256').update(readFileSync(p)).digest('hex');
const foto = (d) => (existsSync(d) ? readdirSync(d, { withFileTypes: true }).filter((e) => e.isFile()).map((e) => e.name).sort().map((f) => `${f}:${sha(path.join(d, f))}`).join('|') : '(não existe)');
const cli = (...a) => spawnSync(process.execPath, [CLI, ...a], { encoding: 'utf8', timeout: 300000 });
const n = (x, d = 4) => x.toFixed(d).replace('.', ',');

const compAntes = foto(L.COMPOSICOES), jogoAntes = foto(L.COMPOSICOES_DO_JOGO);
const indice = L.lerIndice();
const comp = lerComposicao('AttackDual_903_903');
const g = L.golpe(indice, { clipe: 'AttackDual', direita: 903, esquerda: 903 });
const dur = g.ctx.duracao;
const novo = (v) => Rt.contexto(g.h.sk, g.ctx.clip, dur, g.armas, v);
const VS = [1.8, 0.85];
const rastro = (id) => comp.trilhas.find((t) => t.id === id), rajada = rastro;
const TS = [0, 0.05, 0.1, 0.16, 0.2, 0.256, 0.3, 0.37, 0.4, 0.45, 0.5, 0.56, 0.61, 0.7, dur];

// ==== A1. tempo.js =========================================================================================================
console.log('== A1. tempo.js (as duas conversões)');
confere('1 s real = v s do clipe; 1 s do clipe = 1 ÷ v s reais (1,8× e 0,85×)', T.paraClipe(1, 1.8) === 1.8 && T.paraReal(1.8, 1.8) === 1 && perto(T.paraReal(1, 0.85), 1 / 0.85) && T.paraClipe(0.14, 0.85) === 0.14 * 0.85);
confere('padrão 1: sem velocidade as conversões não mexem no número', T.paraClipe(0.14) === 0.14 && T.paraReal(0.37) === 0.37 && T.VELOCIDADE_PADRAO === 1 && T.velocidadeDe({}) === 1 && T.velocidadeDe(null) === 1);
confere('velocidade que não serve é recusada (0, negativa, NaN, infinito, texto); undefined = 1',
  [0, -1, NaN, Infinity, '1.8'].every((v) => T.erroDeVelocidade(v) !== null && (() => { try { novo(v); return false; } catch { return true; } })()) && novo(undefined).velocidade === 1 && novo(1.8).velocidade === 1.8);
const faixa = T.faixaDoJogo(indice);
const ar = readFileSync(path.join(L.RAIZ, 'Server', 'src', 'MuClassicEvolution.Server.Persistence', 'AnimationRules.cs'), 'utf8').match(/const float MinActionSpeed\s*=\s*([0-9.]+)f?\s*,\s*MaxActionSpeed\s*=\s*([0-9.]+)f?/);
confere('a faixa do jogo vem do índice e é a de AnimationRules.cs (MinActionSpeed, MaxActionSpeed); nada escrito à mão na bancada',
  !!ar && !!faixa && faixa.min === +ar[1] && faixa.max === +ar[2] && /AnimationRules\.cs/.test(faixa.origem), ar ? `${ar[1]} a ${ar[2]}` : 'não achei no .cs');
confere('fora da faixa é só aviso (texto), dentro é null; sem faixa lida não há aviso', T.foraDaFaixa(3, faixa) !== null && T.foraDaFaixa(0.5, faixa) !== null && T.foraDaFaixa(1, faixa) === null &&
  T.foraDaFaixa(faixa.min, faixa) === null && T.foraDaFaixa(faixa.max, faixa) === null && T.foraDaFaixa(3, null) === null);

// ==== A2. a 1× nada muda ===================================================================================================
console.log('== A2. a 1× nada muda');
{
  const semCampo = { sk: g.h.sk, clip: g.ctx.clip, duracao: dur, armas: g.armas, cache: new Map() };      // o contexto como era antes (sem "velocidade")
  const c1 = novo(1), cP = novo(), cN = Rt.naVelocidade(novo(1.8), 1);
  const tudo = (ctx) => JSON.stringify({
    fitas: TS.map((t) => Rt.fitas(ctx, comp, t)),
    inst: TS.map((t) => comp.trilhas.filter((x) => x.bloco === 'rastro').map((x) => Rt.instantes(ctx, x, t))),
    part: TS.map((t) => comp.trilhas.filter((x) => x.bloco === 'rajada').map((x) => { const d = Rj.disparo(ctx, comp, x); return Rj.particulas(d, x, t).map((p) => [p.p, p.tam, p.alfa]); })),
    med: medirEfeitos(ctx, comp).medidas.map((m) => [m.metrica, m.valor, m.evidencia]),
    avisos: medirEfeitos(ctx, comp).avisos,
    fim: E.fimDosEfeitos(ctx, comp),
  });
  const ref = tudo(semCampo);
  confere('contexto sem o campo, com o padrão, com 1 e voltando de 1,8 para 1: fitas, instantes, partículas, medidas, avisos e fim_s idênticos (texto JSON)',
    tudo(cP) === ref && tudo(c1) === ref && tudo(cN) === ref, `${ref.length} caracteres comparados em ${TS.length} instantes`);
  // a conta de antes, escrita aqui: a = max(t − persistência, início × T); b = min(t, fim × T); vida = 1 − (t − s)/persistência
  let pior = 0, pontos = 0;
  for (const tr of comp.trilhas.filter((x) => x.bloco === 'rastro')) for (const t of TS) {
    const keep = tr.persistencia.valor, a = Math.max(t - keep, tr.inicio.valor * dur), b = Math.min(t, tr.fim.valor * dur);
    const f = Rt.fita(c1, comp, tr, t).pontos;
    if (!(b > a)) { if (f.length) pior = 1; continue; }
    pior = Math.max(pior, Math.abs(f[0].s - a), Math.abs(f[f.length - 1].s - b), ...f.map((p) => Math.abs(p.vida - Math.max(0, Math.min(1, 1 - (t - p.s) / keep)))));
    pontos += f.length;
  }
  confere('a 1×: começo, fim e vida da fita pela conta de antes (sem velocidade)', pior === 0 && pontos > 100, `${pontos} amostras, maior diferença ${pior}`);
  const rj = rajada('rajada_esq'), d = Rj.disparo(c1, comp, rj), vida = rj.vida.valor;
  confere('a 1×: a partícula nasce no disparo e morre em disparo + vida (s do clipe = s reais)',
    Rj.particulas(d, rj, d.s - 1e-9).length === 0 && Rj.particulas(d, rj, d.s).length === rj.quantidade.valor &&
    Rj.particulas(d, rj, d.s + vida - 1e-9).length === rj.quantidade.valor && Rj.particulas(d, rj, d.s + vida + 1e-9).length === 0, `disparo ${n(d.s)} s, vida ${vida} s`);
  const ger = spawnSync(process.execPath, [path.join(L.RAIZ, 'Tools', 'Efeitos', 'TesteComposicao', 'gerar_esperado.mjs'), 'conferir'], { encoding: 'utf8', cwd: L.RAIZ });
  confere('esperado.json do adaptador (Tools/Efeitos/TesteComposicao) está em dia com a bancada', ger.status === 0, (ger.stdout || ger.stderr).trim());
  const esp = JSON.parse(readFileSync(path.join(L.RAIZ, 'Tools', 'Efeitos', 'TesteComposicao', 'esperado.json'), 'utf8'));
  const p1 = esp.com_velocidade.particulas.find((x) => x.entrada.velocidade_do_golpe === 1), p0 = esp.particulas.find((x) => x.entrada.nome === 'no meio da vida');
  confere('esperado.json: os grupos de antes não levam velocidade; o caso a 1× do grupo novo dá os mesmos números do caso de antes',
    ['particulas', 'instantes', 'fita'].every((k) => esp[k].every((x) => !('velocidade_do_golpe' in x.entrada))) && !!p1 && !!p0 && igual(p1.saida, p0.saida) &&
    esp.com_velocidade.particulas.concat(esp.com_velocidade.instantes, esp.com_velocidade.fita).every((x) => typeof x.entrada.velocidade_do_golpe === 'number'));
}

// ==== A3. a fita a 1,8× e a 0,85× ==========================================================================================
console.log('== A3. o comprimento da fita na velocidade do golpe');
for (const v of VS) {
  const ctx = novo(v), c1 = novo(1);
  let pior = 0, pontos = 0, mudou = 0, maiorReal = 0;
  for (const tr of comp.trilhas.filter((x) => x.bloco === 'rastro')) for (const t of TS) {
    // A CONTA: a persistência (s reais) cobre persistência × v segundos do clipe
    const keepClipe = tr.persistencia.valor * v;
    const a = Math.max(t - keepClipe, tr.inicio.valor * dur), b = Math.min(t, tr.fim.valor * dur);
    const f = Rt.fita(ctx, comp, tr, t).pontos, f1 = Rt.fita(c1, comp, tr, t).pontos;
    if (!(b > a)) { if (f.length) pior = 1; continue; }
    pior = Math.max(pior, Math.abs(f[0].s - a), Math.abs(f[f.length - 1].s - b), ...f.map((p) => Math.abs(p.vida - Math.max(0, Math.min(1, 1 - (t - p.s) / keepClipe)))),
      ...f.map((p) => Math.abs(p.alfa - p.vida * p.vida)));
    pontos += f.length;
    maiorReal = Math.max(maiorReal, (b - a) / v);                                   // o trecho coberto, em s reais
    if (f.length !== f1.length || f[0].s !== (f1[0]?.s)) mudou++;
  }
  confere(`a ${T.textoDaVelocidade(v)}: começo = max(t − persistência × ${v}, início × T), fim = min(t, fim × T), vida = 1 − (t − s) ÷ (persistência × ${v})`, pior < 1e-12 && pontos > 50, `${pontos} amostras, maior diferença ${pior.toExponential(1)}`);
  confere(`a ${T.textoDaVelocidade(v)}: o trecho coberto nunca passa da persistência em tempo real (0,14 s) e é diferente do de 1× em vários instantes`, maiorReal <= 0.14 + 1e-12 && mudou > 3, `maior ${n(maiorReal)} s reais; ${mudou} casos diferentes de 1×`);
}
{
  // um instante escrito à mão: rastro_dir (janela 0,12–0,50 de 0,8 s = 0,096–0,400 s), t = 0,37 s do clipe
  const tr = rastro('rastro_dir'), t = 0.37;
  const com = (v) => { const f = Rt.fita(novo(v), comp, tr, t).pontos; return f[f.length - 1].s - f[0].s; };
  confere('rastro_dir em t = 0,37 s: a fita cobre 0,140 s do clipe a 1×, 0,252 s a 1,8× (0,14 × 1,8) e 0,119 s a 0,85× (0,14 × 0,85)',
    perto(com(1), 0.14, 1e-9) && perto(com(1.8), 0.252, 1e-9) && perto(com(0.85), 0.119, 1e-9), `${n(com(1))} / ${n(com(1.8))} / ${n(com(0.85))}`);
  // a mesma fita por outro caminho: a 1× com a persistência já multiplicada (é assim que o adaptador em C# pode fazer)
  const trV = { ...tr, persistencia: { ...tr.persistencia, valor: tr.persistencia.valor * 1.8 } };
  confere('a fita a 1,8× = a fita a 1× de uma trilha com a persistência × 1,8 (mesmos pontos, mesma vida)', igual(Rt.fita(novo(1.8), comp, tr, t).pontos, Rt.fita(novo(1), comp, trV, t).pontos));
}

// ==== A4. as partículas a 1,8× e a 0,85× ===================================================================================
console.log('== A4. nascimento e morte das partículas na velocidade do golpe');
for (const v of VS) for (const id of ['rajada_dir', 'rajada_esq']) {
  const rj = rajada(id), ctx = novo(v), d = Rj.disparo(ctx, comp, rj), d1 = Rj.disparo(novo(1), comp, rj), vida = rj.vida.valor, q = rj.quantidade.valor;
  // A CONTA: nasce em disparo (s do clipe; não depende de v); morre em disparo + vida × v (s do clipe)
  const nasce = d1.s, morre = d1.s + vida * v, eps = 1e-9;
  const viva = (t) => Rj.particulas(d, rj, t).length;
  confere(`${id} a ${T.textoDaVelocidade(v)}: nasce no mesmo instante do clipe (${n(nasce)} s) e morre em disparo + vida × ${v} = ${n(morre)} s do clipe`,
    d.s === d1.s && d.velocidade === v && igual(d.p, d1.p) && viva(nasce - eps) === 0 && viva(nasce) === q && viva(morre - eps) === q && viva(morre + eps) === 0);
  // (em tempo real isso é "vive vida s, qualquer que seja v"; quem prova é a conferência acima, que pergunta ao rajada.js
  // quantas estão vivas logo antes e logo depois de disparo + vida × v. A ponta exata só é garantida a 1×: com v ≠ 1 o
  // arredondamento de (t − disparo) ÷ v pode passar da vida no último bit, igual no JavaScript e no C#.)
  // a mesma idade real = a mesma partícula: a v× no instante disparo + i × v do clipe ela está onde está a 1× em disparo + i
  let pior = 0;
  for (const i of [0, 0.05, 0.1234, 0.2, 0.3, vida]) {
    const a = Rj.particulas(d, rj, nasce + i * v), b = Rj.particulas(d1, rj, nasce + i);
    if (a.length !== b.length) { pior = 1; break; }
    for (let k = 0; k < a.length; k++) pior = Math.max(pior, Math.hypot(...a[k].p.map((x, j) => x - b[k].p[j])), Math.abs(a[k].tam - b[k].tam), Math.abs(a[k].alfa - b[k].alfa));
  }
  confere(`${id} a ${T.textoDaVelocidade(v)}: com a mesma idade real, posição, tamanho e opacidade são as de 1× (as partículas voam em tempo real)`, pior < 1e-12, `maior diferença ${pior.toExponential(1)}`);
}
{
  const rj = rajada('rajada_dir'), d = Rj.disparo(novo(1), comp, rj), t = d.s + 0.4;       // 0,4 s do clipe depois do disparo; vida 0,35 s
  const vivas = (v) => Rj.particulas({ ...d, velocidade: v }, rj, t).length;
  confere('0,4 s do clipe depois do disparo (vida 0,35 s): a 1× já morreram (idade 0,400), a 1,8× vivem (0,222), a 0,85× morreram (0,471)', vivas(1) === 0 && vivas(1.8) === 18 && vivas(0.85) === 0);
  confere('particulas() aceita a velocidade como 5º argumento e, sem ele, usa a do disparo (sem nenhuma, 1)',
    Rj.particulas(d, rj, t, undefined, 1.8).length === 18 && Rj.particulas({ s: d.s, p: d.p, dir: d.dir }, rj, t).length === 0);
}

// ==== A5. medidas e registro ===============================================================================================
console.log('== A5. medidas em tempo real e o registro');
const ac = C.acerto(comp).em.valor;
for (const v of [1, ...VS]) {
  const ctx = novo(v), m = medirEfeitos(ctx, comp), val = (met, tr) => m.medidas.find((x) => x.metrica === met && x.evidencia.trilha === tr);
  let ok = m.velocidade === v && m.medidas.every((x) => x.velocidade === v), det = [];
  for (const tr of comp.trilhas.filter((x) => x.bloco === 'rastro')) {
    const conta = Math.max(0, (tr.fim.valor * dur) / v + tr.persistencia.valor - dur / v);          // fim × T ÷ v + persistência − T ÷ v
    ok = ok && perto(val('rastro.sobra', tr.id).valor, conta);
  }
  for (const rj of comp.trilhas.filter((x) => x.bloco === 'rajada')) {
    const d = Rj.disparo(ctx, comp, rj);
    const sobra = Math.max(0, d.s / v + rj.vida.valor - dur / v), atraso = (Math.abs(d.s - ac * dur) / v) * 1000;   // disparo ÷ v + vida − T ÷ v; |disparo − acerto × T| ÷ v
    ok = ok && perto(val('rajada.sobra', rj.id).valor, sobra) && perto(val('rajada.atraso', rj.id).valor, atraso, 1e-9);
    det.push(`${rj.id}: sobra ${n(sobra, 3)} s, atraso ${n(atraso, 1)} ms`);
  }
  confere(`a ${T.textoDaVelocidade(v)}: rastro.sobra, rajada.sobra e rajada.atraso pela conta em tempo real; toda medida declara a velocidade`, ok, det.join('; '));
}
{
  const reg = (v) => registrosDeEfeito(medirEfeitos(novo(v), comp).medidas, L.perfisDeEfeito().get('efeito_ataque_fisico'), {}, '2026-12-11');
  const r1 = reg(1), r18 = reg(1.8);
  const s = (r, tr) => r.find((x) => x.metrica === 'rajada.sobra' && x.evidencia.trilha === tr);
  confere('registro: todo item declara velocidade_do_golpe; a 1,8× as partículas passam do fim do clipe (fora), a 1× cabem (dentro)',
    r1.every((x) => x.velocidade_do_golpe === 1) && r18.every((x) => x.velocidade_do_golpe === 1.8) && s(r1, 'rajada_dir').estado === 'dentro' && s(r18, 'rajada_dir').estado === 'fora' && s(r18, 'rajada_dir').classe === 'aviso técnico',
    `rajada_dir a 1,8×: ${n(s(r18, 'rajada_dir').valor, 3)} s de tempo real depois do fim`);
  confere('registro: as medidas de tempo dizem em que tempo estão (real na velocidade do golpe, ou do clipe a 1×); o catálogo escreve a conta com v',
    r18.filter((x) => ['rastro.sobra', 'rajada.sobra', 'rajada.atraso'].includes(x.metrica)).every((x) => /tempo real/.test(x.tempo) && /÷ v/.test(x.conta)) &&
    r18.filter((x) => ['rastro.ponta_lenta', 'alvo.atravessa_antes'].includes(x.metrica)).every((x) => /clipe a 1×/.test(x.tempo)) && Object.values(METRICAS_EFEITO).every((c) => typeof c.conta === 'string' && c.conta.length > 3));
  const iguaisFora = r1.filter((x, i) => !['rastro.sobra', 'rajada.sobra', 'rajada.atraso'].includes(x.metrica) && (x.valor !== r18[i].valor || x.estado !== r18[i].estado)).map((x) => x.metrica);
  confere('as medidas que não são de tempo real (âncoras, janela, ponta lenta, ponto da rajada, tamanhos, quantidade) não mudam com a velocidade', iguaisFora.length === 0, iguaisFora.join(', '));
  confere('efeito das chaves (efeito_chaves.js) declara que mede com o clipe a 1×', VELOCIDADE_MEDIDA === 1);
}
{
  // esperado.js: fim_s (s do clipe) = max(T, fim × T + persistência × v, disparo + vida × v); o campo novo velocidade_do_golpe
  const ped = E.pedido(comp, { arquivo: { caminho: 'x', sha256: 'y' }, saida: 'z', quadros: [0, 8, 14], fps: FPS, armas: comp.armas });
  let ok = true; const det = [];
  for (const v of [1, ...VS]) {
    const ctx = novo(v), e = E.esperado(ctx, comp, ped);
    let fim = dur;
    for (const tr of comp.trilhas.filter((x) => x.bloco === 'rastro')) fim = Math.max(fim, tr.fim.valor * dur + tr.persistencia.valor * v);
    for (const rj of comp.trilhas.filter((x) => x.bloco === 'rajada')) fim = Math.max(fim, Rj.disparo(ctx, comp, rj).s + rj.vida.valor * v);
    ok = ok && e.velocidade_do_golpe === v && perto(e.fim_s, fim) && e.versao === 1;
    det.push(`${T.textoDaVelocidade(v)}: ${n(e.fim_s, 3)} s`);
  }
  confere('esperado.js: declara velocidade_do_golpe e fim_s = max(T, fim × T + persistência × v, disparo + vida × v), na mesma versão do contrato', ok, det.join('; '));
  confere('o pedido ao Godot (godot-pedido) continua a 1×: o contexto de carregar.golpe não leva velocidade', g.ctx.velocidade === 1 && E.esperado(g.ctx, comp, ped).velocidade_do_golpe === 1);
}

// ==== A6. a linha de comando ===============================================================================================
console.log('== A6. cli.mjs medir --composicao … --velocidade');
{
  const j = (...a) => { const r = cli('medir', '--composicao', 'AttackDual_903_903', '--json', ...a); let d = null; try { d = JSON.parse(r.stdout); } catch { /* não é JSON */ } return { r, d }; };
  const p = j(), um = j('--velocidade', '1'), rap = j('--velocidade', '1.8'), len = j('--velocidade', '0.85'), fora = j('--velocidade', '3');
  confere('sem --velocidade = --velocidade 1: a mesma saída, byte a byte, e velocidade_do_golpe 1', p.r.status === 0 && p.r.stdout === um.r.stdout && p.d.velocidade_do_golpe === 1);
  const sob = (d, tr) => d.registros.find((x) => x.metrica === 'rajada.sobra' && x.evidencia.trilha === tr);
  confere('--velocidade 1.8: declara 1,8 no resultado e em cada registro de efeito; as medidas do golpe são as mesmas de 1×',
    rap.r.status === 0 && rap.d.velocidade_do_golpe === 1.8 && rap.d.registros.filter((x) => x.grupo === 'efeito').every((x) => x.velocidade_do_golpe === 1.8) && sob(rap.d, 'rajada_dir').valor > 0 && sob(p.d, 'rajada_dir').valor === 0 &&
    igual(rap.d.registros.filter((x) => x.grupo !== 'efeito'), p.d.registros.filter((x) => x.grupo !== 'efeito')) && /1,8×/.test(rap.d.estado.texto));
  confere('--velocidade 0.85 mede e declara 0,85', len.r.status === 0 && len.d.velocidade_do_golpe === 0.85);
  confere('--velocidade 3 (fora da faixa do jogo): mede e AVISA, não recusa', fora.r.status === 0 && fora.d.velocidade_do_golpe === 3 && fora.d.avisos.some((a) => /fora da faixa que o jogo usa/.test(a)));
  const ruins = ['0', '-1', 'abc'].map((x) => j('--velocidade', x));
  confere('--velocidade 0, -1 e abc: erro de uso (código 1, { ok: false, erro })', ruins.every((x) => x.r.status === 1 && x.d?.ok === false && /--velocidade/.test(x.d.erro)));
  const m = medirComposicao(indice, comp, 'jogo', { velocidade: 1.8 });
  confere('medirComposicao(…, { velocidade }): devolve a velocidade usada; sem ela, 1', m.velocidade === 1.8 && medirComposicao(indice, comp).velocidade === 1);
}

// ==== B. P-24: "no jogo hoje" calculado ====================================================================================
console.log('== B. o rastro no jogo hoje: calculado, com o campo do arquivo conservado');
{
  const R = indice.rastro_no_jogo;
  const skills = readFileSync(path.join(L.RAIZ, 'Client', 'Scripts', 'Game.Skills.cs'), 'utf8');
  const tabela = readFileSync(path.join(L.RAIZ, 'Client', 'Scripts', 'Effects', 'Composicao', 'AttackTrailTable.cs'), 'utf8');
  const h = skills.match(/clip\.StartsWith\("(\w+)", StringComparison\.Ordinal\) && clip != "(\w+)"/);
  const a = skills.match(/played is not \(("\w+"(?: or "\w+")*)\)/);
  const pasta = tabela.match(/public const string Folder = "res:\/\/([A-Za-z0-9_/]+)"/);
  confere('índice: a condição das habilidades é a de Game.Skills.cs StartSkillTrail (prefixo, exceção), lida por expressão regular', !!h && R?.habilidade?.prefixo === h[1] && R.habilidade.excecao === h[2] && R.habilidade.mao === 'direita');
  confere('índice: a condição do ataque normal é a de StartAttackTrails (os nomes de "played is not (…)") e a pasta é AttackTrailTable.Folder',
    !!a && !!pasta && igual(R?.ataque_normal?.nomes, a[1].match(/\w+/g).filter((x) => x !== 'or')) && R.ataque_normal.pasta === 'Client/' + pasta[1] && R.nao_lido.length === 0);
  confere('a pasta lida do .cs é a mesma de carregar.mjs COMPOSICOES_DO_JOGO (o exportar grava onde o jogo lê)', !!pasta && path.resolve(L.RAIZ, 'Client', ...pasta[1].split('/')) === path.resolve(L.COMPOSICOES_DO_JOGO));
  const noDisco = existsSync(L.COMPOSICOES_DO_JOGO) ? readdirSync(L.COMPOSICOES_DO_JOGO).filter((f) => f.toLowerCase().endsWith('.json')).sort() : [];
  confere('índice: um item por arquivo exportado, com o "clipe" de dentro do arquivo e a composição de origem',
    igual(R.exportados.map((x) => x.arquivo), noDisco) && R.exportados.every((x) => x.erro || (JSON.parse(readFileSync(path.join(L.COMPOSICOES_DO_JOGO, x.arquivo), 'utf8')).clipe === x.clipe && Array.isArray(x.rastros))), `${noDisco.length} arquivo(s)`);
  // cada composição gravada: o campo do arquivo × o calculado. O teste não afirma o estado de hoje (ele muda quando alguém
  // exporta ou regrava): afirma que o registro diz a verdade nos dois casos, e mostra o estado.
  let ok = true, divergem = 0, rastros = 0; const estado = [];
  for (const f of readdirSync(L.COMPOSICOES).filter((x) => x.endsWith('.json')).sort()) {
    const c = lerComposicao(f.replace(/\.json$/, ''));
    const exp = R.exportados.find((x) => x.clipe === c.clipe && !x.erro);
    for (const x of C.conferirNoJogoHoje(R, c)) {
      rastros++;
      const esperado = R.ataque_normal.nomes.includes(c.nome_no_jogo) ? !!exp && exp.rastros.includes(x.lado) : c.nome_no_jogo.startsWith(R.habilidade.prefixo) && c.nome_no_jogo !== R.habilidade.excecao && x.lado === 'direita';
      ok = ok && x.calculado === esperado && x.valor === (x.campo === x.calculado ? 0 : 1) && (x.valor === 1) === (x.aviso !== null) && (!x.aviso || x.aviso.sev === 0);
      if (x.valor === 1) divergem++;
      estado.push(`${c.nome} ${x.trilha}: arquivo ${x.campo}, jogo ${x.calculado}`);
    }
  }
  confere('composições gravadas: o calculado segue o arquivo exportado do clipe; campo ≠ calculado dá a nota (aviso de sev 0, informação) e campo = calculado não dá', ok && rastros > 0, `${rastros} rastros, ${divergem} com o campo diferente do jogo de hoje`);
  for (const e of estado) console.log(`         (estado) ${e}`);
  const m = medirComposicao(indice, comp), njs = m.registros.filter((x) => x.metrica === 'rastro.no_jogo_hoje');
  confere('no registro a divergência é medida sem referência: sem esperado, sem gravidade, nem dentro nem fora; o perfil não lhe dá limite',
    njs.length === 2 && njs.every((x) => x.classe === 'medida' && x.estado === 'sem referência' && x.gravidade === null && x.esperado === null && (x.valor === 0 || x.valor === 1)) &&
    !('rastro.no_jogo_hoje' in L.perfisDeEfeito().get(m.perfilEfeito).metricas) && m.contagem.erros_objetivos === 0);
  // o campo vencido não pesa no estado técnico: a contagem com a conferência = a contagem sem ela, fora as medidas sem referência
  {
    let igual = true; const linhas = [];
    // o estado derivado só da contagem (sem veredito do Diretor): "passou nos testes técnicos" pede fora = 0 e nenhum erro objetivo
    const est = (x) => estadoDaComposicao(x.comp.nome, x.comp.revisao ?? 1, { registros: [] }, x.contagem, x.regras).estado;
    for (const f of readdirSync(path.join(L.AQUI, 'composicoes')).filter((x) => x.endsWith('.json')).sort()) {
      const c = lerComposicao(f.replace(/\.json$/, ''));
      const com = medirComposicao(indice, c), sem = medirComposicao({ ...indice, rastro_no_jogo: null }, c);
      const n = com.registros.filter((x) => x.metrica === 'rastro.no_jogo_hoje').length;
      igual = igual && n > 0 && com.contagem.dentro === sem.contagem.dentro && com.contagem.fora === sem.contagem.fora && com.contagem.erros_objetivos === sem.contagem.erros_objetivos &&
        com.contagem.artistico === sem.contagem.artistico && com.contagem.medidas === sem.contagem.medidas + n && est(com) === est(sem);
      linhas.push(`${c.nome}: ${com.contagem.dentro} dentro, ${com.contagem.fora} fora, ${com.contagem.medidas} medidas (${n} do campo no_jogo_hoje) · ${est(com)}`);
    }
    confere('nas composições gravadas: dentro, fora, erros objetivos e o estado são os mesmos com e sem a conferência do campo; só as medidas sem referência sobem (1 por rastro)', igual);
    for (const l of linhas) console.log(`         (contagem) ${l}`);
  }
  const semRegra = medirEfeitos(novo(1), comp).medidas.filter((x) => x.metrica === 'rastro.no_jogo_hoje');
  confere('sem a regra lida (medirEfeitos sem op.rastroNoJogo) a conferência não sai: nada é adivinhado', semRegra.length === 0 && C.rastroNoJogoHoje(null, { clipe: 'AttackDual', nome: 'Attack', lado: 'direita' }).liga === null);
  // a composição padrão montada com o índice de verdade diz o estado calculado; os valores seguem "proposta" no ataque normal
  const regra = C.regraDe(indice, g.m, { nome: g.nome, clipe: 'AttackDual', todos: true }, { direita: 903, esquerda: 903 }, { direita: true, esquerda: true }, false);
  const pad = C.composicaoPadrao(regra), expDual = R.exportados.find((x) => x.clipe === 'AttackDual' && !x.erro);
  confere('composição padrão com o índice: no_jogo_hoje de cada rastro = o calculado; janela e persistência seguem "proposta"; válida',
    pad.trilhas.filter((t) => t.bloco === 'rastro').every((t) => t.no_jogo_hoje === (!!expDual && expDual.rastros.includes(C.ladoDoRastro(pad, t))) && t.inicio.origem === 'proposta' && t.persistencia.origem === 'proposta') && C.validar(pad).length === 0);
  // os textos da tela e das notas não afirmam mais que só habilidade tem rastro
  const fontes = ['composicao.js', 'editores.js', 'trilhas.js'].map((f) => readFileSync(path.join(L.AQUI, 'pagina', f), 'utf8')).join('\n') + readFileSync(path.join(L.AQUI, 'exportar.mjs'), 'utf8');
  confere('código da página: nenhuma frase diz que o jogo "só" liga rastro em habilidade nem que não liga "neste clipe (só nos golpes Skill…)"', !/só nos golpes Skill|liga o rastro só nos golpes|O jogo hoje NÃO liga rastro neste clipe/.test(fontes));
}

// ==== C. LIMITES_EFEITO × perfis ===========================================================================================
console.log('== C. LIMITES_EFEITO (pagina/rastro.js) × perfis/*.json');
{
  const Lm = Rt.LIMITES_EFEITO, pe = L.perfisDeEfeito().get('efeito_ataque_fisico').metricas, pg = L.perfis().get('ataque_duplo').metricas;
  // [chave de LIMITES_EFEITO, valor no perfil, a conversão de unidade, onde está no perfil]
  const pares = [
    ['fracao_lenta', pe['rastro.ponta_lenta'].esperado.max, 100, 'efeito_ataque_fisico rastro.ponta_lenta.max (% da janela = fração × 100)'],
    ['atravessa_antes', pe['alvo.atravessa_antes'].esperado.max, 1000, 'efeito_ataque_fisico alvo.atravessa_antes.max (ms = s × 1000)'],
    ['atraso_max', pe['rajada.atraso'].esperado.max, 1000, 'efeito_ataque_fisico rajada.atraso.max (ms = s × 1000)'],
    ['ponto_longe_lamina', pe['rajada.longe_da_lamina'].esperado.max, 1, 'efeito_ataque_fisico rajada.longe_da_lamina.max (m)'],
    ['fora_do_alvo', pe['rajada.fora_do_alvo'].esperado.max, 1, 'efeito_ataque_fisico rajada.fora_do_alvo.max (m)'],
    ['particulas_max', pe['rajada.quantidade'].esperado.max, 1, 'efeito_ataque_fisico rajada.quantidade.max'],
    ['tamanho_max', pe['rajada.tamanho_max'].esperado.max, 1, 'efeito_ataque_fisico rajada.tamanho_max.max (m)'],
    ['tamanho_min', pe['rajada.tamanho_min'].esperado.min, 1, 'efeito_ataque_fisico rajada.tamanho_min.min (m)'],
    ['lamina_longe', pg['sincronia.lamina_alvo_no_acerto'].esperado.max, 1, 'ataque_duplo sincronia.lamina_alvo_no_acerto.max (m)'],
    ['clarao_sobra_max', pe['clarao.sobra'].esperado.max, 1, 'efeito_ataque_fisico clarao.sobra.max (s de tempo real)'],
    ['clarao_fim_max', pe['clarao.apaga_de_repente'].esperado.max, 1, 'efeito_ataque_fisico clarao.apaga_de_repente.max (energia)'],
    // F2-E3: a peça (peca.js)
    ['peca_sobra_max', pe['peca.sobra'].esperado.max, 1, 'efeito_ataque_fisico peca.sobra.max (s do clipe)'],
    ['peca_atravessa_max', pe['peca.atravessa_heroi'].esperado.max, 1, 'efeito_ataque_fisico peca.atravessa_heroi.max (fração da vida)'],
    ['peca_salto_max', pe['peca.salto_no_laco'].esperado.max, 1, 'efeito_ataque_fisico peca.salto_no_laco.max (curvas)'],
    ['heroi_raio', pe['peca.atravessa_heroi'].parametros.heroi_raio_m, 1, 'efeito_ataque_fisico peca.atravessa_heroi.parametros.heroi_raio_m (m)'],
    ['heroi_altura', pe['peca.atravessa_heroi'].parametros.heroi_altura_m, 1, 'efeito_ataque_fisico peca.atravessa_heroi.parametros.heroi_altura_m (m)'],
  ];
  for (const [k, noPerfil, fator, onde] of pares)
    confere(`LIMITES_EFEITO.${k} (${Lm[k]}) = ${onde}`, typeof Lm[k] === 'number' && typeof noPerfil === 'number' && perto(Lm[k] * fator, noPerfil, 1e-9), `rastro.js ${Lm[k]} × ${fator} = ${Lm[k] * fator}; perfil ${noPerfil}`);
  // o limiar de "quase parada" não é um "esperado" do perfil: está escrito na fonte da métrica, e tem de ser o mesmo número
  const naFonte = (pe['rastro.ponta_lenta'].fonte.match(/LIMITES_EFEITO\.ponta_lenta = ([0-9]+(?:,[0-9]+)?) m\/s/) || [])[1];
  confere(`LIMITES_EFEITO.ponta_lenta (${Lm.ponta_lenta} m/s) = o número escrito na fonte de rastro.ponta_lenta no perfil`, naFonte !== undefined && perto(+naFonte.replace(',', '.'), Lm.ponta_lenta), `fonte: ${naFonte}`);
  confere(`rajada.js MAX_DESENHO (${Rj.MAX_DESENHO}) = efeito_ataque_fisico efeito.soma_particulas.max`, Rj.MAX_DESENHO === pe['efeito.soma_particulas'].esperado.max);
  // chave nova em LIMITES_EFEITO sem par aqui: o teste falha até alguém dizer onde ela vive no perfil (ou que não vive)
  const soNoCodigo = ['lamina_muito_longe'];     // só decide a cor do aviso de texto (vermelho); não tem "esperado" em perfil nenhum
  const semPar = Object.keys(Lm).filter((k) => typeof Lm[k] === 'number' && k !== 'ponta_lenta' && !pares.some((p) => p[0] === k) && !soNoCodigo.includes(k));
  confere('toda chave numérica de LIMITES_EFEITO tem par conferido aqui (ou está na lista "só no código", com o motivo)', semPar.length === 0 && soNoCodigo.every((k) => typeof Lm[k] === 'number'), semPar.join(', '));
}

// ==== D. a postura pelo que está nas mãos ===================================================================================
console.log('== D. postura pela tabela do jogo: "Punho", "Escudo" e a camada "Cidade"');
{
  const ap = indice.aparencia, nomes = Object.keys(g.h.clipes);
  const cs = (f) => readFileSync(path.join(L.RAIZ, 'Client', 'Scripts', f), 'utf8');
  const looks = cs('Items/WeaponLooks.cs'), show = cs('Game.Weapons.cs');
  const constante = (n) => new RegExp(`const string ${n} = "([^"]+)"`).exec(looks)?.[1];
  confere('WeaponLooks.cs: FistPosture, ShieldPosture e CityLayer são os nomes que montagem.js usa, e aparencia.json tem as três tabelas',
    constante('FistPosture') === M.POSTURA_PUNHO && constante('ShieldPosture') === M.POSTURA_ESCUDO && constante('CityLayer') === M.CAMADA_CIDADE &&
    [M.POSTURA_PUNHO, M.POSTURA_ESCUDO, M.CAMADA_CIDADE].every((p) => ap.posturas[p]), `${constante('FistPosture')}, ${constante('ShieldPosture')}, ${constante('CityLayer')}`);
  // a ordem das condições de HeroGearView.Show, lida do código: mãos vazias; direita vazia sem arma na esquerda; duas armas; a da linha
  const regra = /var posture = weaponId is null && shieldId is null \? WeaponLooks\.FistPosture\s*: weaponId is null && leftWeapon is null \? WeaponLooks\.ShieldPosture\s*: leftWeapon is not null && weaponId is \{ \} right && DualWieldRules\.IsWeapon\(right\) \? WeaponLooks\.DualPosture\s*: mesh is not null && look is \{ \} p \? p\.Posture : "";/.test(show);
  confere('Game.Weapons.cs (HeroGearView.Show): a escolha da postura é a que montar() traduz (se o jogo mudar a regra, este teste avisa)', regra);
  const escudo = Number(Object.keys(ap.escudos)[0]);
  const P = (d, e2) => M.montar(indice, d, e2).postura;
  confere('montar(): nada nas mãos = "Punho"; só escudo = "Escudo"; espada = base; espada + escudo = base; espadão = "2H"; duas espadas = "Dual"; só arma na esquerda = base',
    P(null, null) === 'Punho' && P(null, escudo) === 'Escudo' && P(903, null) === '' && P(903, escudo) === '' && P(904, null) === '2H' && P(903, 903) === 'Dual' && P(null, 903) === '',
    [[null, null], [null, escudo], [903, null], [903, escudo], [904, null], [903, 903], [null, 903]].map(([d, e2]) => `${d}/${e2}: "${P(d, e2)}"`).join(' · '));
  const lista = (postura, cidade) => Object.fromEntries(M.clipesDaPostura(ap, postura, nomes, cidade).map((x) => [x.nome, x.clipe]));
  const punho = lista('Punho'), esc = lista('Escudo'), duas = lista('2H'), base = lista('');
  confere('"Punho": Idle, Walk, Run, Attack e Attack2 tocam IdleFist, WalkFist, RunFist, AttackFist e AttackFist2 (clipes que o modelo tem); o resto, o de base',
    punho.Idle === 'IdleFist' && punho.Walk === 'WalkFist' && punho.Run === 'RunFist' && punho.Attack === 'AttackFist' && punho.Attack2 === 'AttackFist2' && punho.SkillSlash === 'SkillSlash' &&
    ['IdleFist', 'WalkFist', 'RunFist', 'AttackFist', 'AttackFist2'].every((c) => g.h.clipes[c]));
  confere('"Escudo": parado, andar e correr de mãos vazias e os DOIS golpes no soco de direita (Attack e Attack2 → AttackFist)',
    esc.Idle === 'IdleFist' && esc.Walk === 'WalkFist' && esc.Run === 'RunFist' && esc.Attack === 'AttackFist' && esc.Attack2 === 'AttackFist');
  confere('a camada não esconde clipe de base: Hit e Death seguem na lista de toda postura (base: os próprios; "2H": Hit2H e Death2H) e nenhum clipe de postura aparece como nome',
    base.Hit === 'Hit' && base.Death === 'Death' && punho.Hit === 'Hit' && duas.Hit === 'Hit2H' && duas.Death === 'Death2H' && !('IdleFist' in base) && !('AttackFist' in base) && !('Hit2H' in base));
  const cid = lista('2H', true);
  confere('camada "Cidade" sobre o "2H" (arma guardada): parado, andar e correr de mãos vazias, Hit e Death de base; os golpes seguem os da postura',
    cid.Idle === 'IdleFist' && cid.Walk === 'WalkFist' && cid.Run === 'RunFist' && cid.Hit === 'Hit' && cid.Death === 'Death' && cid.Attack === 'Attack2H' && cid.SkillSlash === 'SkillSlash2H' && duas.Idle === 'Idle2H');
  const o = (c, p) => { const x = M.origemDoClipe(ap, c, p); return `${x.postura}|${x.nome}`; };
  confere('origem do clipe: Hit e Death são de base (não "Cidade"); IdleFist é do "Punho"; AttackFist é do "Punho", e do "Escudo" quando é o escudo que está montado',
    o('Hit') === '|Hit' && o('Death') === '|Death' && o('IdleFist') === 'Punho|Idle' && o('AttackFist') === 'Punho|Attack' && o('AttackFist', 'Escudo') === 'Escudo|Attack' &&
    o('AttackFist2', 'Escudo') === 'Punho|Attack2' && o('Attack2H', 'Dual') === '2H|Attack' && o('AttackDual', 'Dual') === 'Dual|Attack' && o('Attack', 'Punho') === '|Attack');
  const soco = L.golpe(indice, { clipe: 'AttackFist' }), socoEsc = L.golpe(indice, { clipe: 'AttackFist', esquerda: escudo }), semArma = L.golpe(indice, { clipe: 'Attack' });
  confere('medidas sem tela: AttackFist com as mãos vazias é "Punho" e com o escudo é "Escudo" (montada = a do clipe; parado de referência IdleFist; nenhuma lâmina); o Attack de base não é o que toca de mãos vazias',
    soco.m.postura === 'Punho' && soco.postura === 'Punho' && soco.nome === 'Attack' && soco.idle?.nome === 'IdleFist' && soco.armas.direita === null && soco.armas.esquerda === null &&
    socoEsc.m.postura === 'Escudo' && socoEsc.postura === 'Escudo' && socoEsc.nome === 'Attack' && socoEsc.idle?.nome === 'IdleFist' && semArma.m.postura === 'Punho' && semArma.postura === '');
  confere('carregar.mjs: as armas de cada postura das medidas sem tela dão essa postura em montar()', Object.entries(L.ARMAS_DA_POSTURA).every(([p, [d, e2]]) => P(d, e2) === p));
  // clipe de base que a postura montada NÃO troca: o jogo o toca (de mãos vazias a tabela "Punho" só troca Idle, Walk, Run,
  // Attack e Attack2; com duas espadas a "Dual" também não troca Hit nem Death)
  const toca = (clipe, d = null, e2 = null) => L.golpe(indice, { clipe, direita: d, esquerda: e2 }).toca;
  const trocaPunho = Object.keys(ap.posturas.Punho || {});
  confere('o jogo toca o clipe com estas armas? os de base que a postura não troca sim (Hit, Death, SkillSlash de mãos vazias; Hit com duas espadas); o nome que ela troca não (Attack de mãos vazias ou com duas espadas); clipe de outra postura não (Attack2H com uma espada)',
    toca('Hit') && toca('Death') && toca('SkillSlash') && toca('AttackFist') && toca('Hit', 903, 903) && toca('AttackDual', 903, 903) && toca('Attack', 903) &&
    !toca('Attack') && !toca('Attack', 903, 903) && !toca('Attack2H', 903) && trocaPunho.includes('Attack') && !trocaPunho.includes('Hit'), `a "Punho" troca: ${trocaPunho.join(', ')}`);
  const cliHit = spawnSync(process.execPath, [path.join(L.AQUI, 'cli.mjs'), 'medir', '--clipe', 'Hit', '--json'], { encoding: 'utf8' });
  confere('cli.mjs medir --clipe Hit sem arma: aceito (o jogo toca o Hit de base de mãos vazias)', cliHit.status === 0, (cliHit.stdout + cliHit.stderr).trim().slice(0, 120));
  const cli = spawnSync(process.execPath, [path.join(L.AQUI, 'cli.mjs'), 'medir', '--clipe', 'Attack', '--json'], { encoding: 'utf8' });
  confere('cli.mjs medir --clipe Attack sem arma: recusado com o motivo (de mãos vazias o jogo toca o AttackFist)', cli.status !== 0 && /Attack é da postura .{0,2}de base.{0,4}as armas .* dão a postura .{0,2}Punho/.test(cli.stdout + cli.stderr), (cli.stdout + cli.stderr).trim().slice(0, 160));
}

// ==== nada gravado =========================================================================================================
confere('as composições da bancada e as exportadas para o jogo não mudaram (o teste só lê)', foto(L.COMPOSICOES) === compAntes && foto(L.COMPOSICOES_DO_JOGO) === jogoAntes);

console.log(falhas ? `\nFALHOU: ${falhas} (de ${oks + falhas})` : `\nOK: F2-E0, ${oks} conferências (velocidade do golpe, rastro no jogo hoje, limites × perfis, postura pelas mãos)`);
process.exit(falhas ? 1 : 0);
