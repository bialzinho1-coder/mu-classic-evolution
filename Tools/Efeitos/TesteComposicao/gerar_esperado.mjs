// Gera esperado.json: os números fixos que o teste em C# (Program.cs, nesta pasta) confere contra
// Client/Scripts/Effects/Composicao/CompositionMath.cs. Quem faz as contas aqui é o JavaScript da bancada, lido direto de
// Tools/Bancada/pagina (rajada.js, rastro.js, alvo.js, esperado.js): este roteiro só escolhe as entradas. Só leitura lá.
//
// Mudou a conta na bancada (ou as entradas aqui)? A partir da raiz do repositório:
//     node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs              regrava esperado.json
//     node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs conferir     só confere se o arquivo está em dia (sai 0 ou 1)
// Depois rode o teste em C# (o comando está no cabeçalho de TesteComposicao.csproj). O arquivo não leva data: gerar de
// novo sem mudar nada dá o mesmo arquivo, byte a byte.
//
// F2-E0 (velocidade do golpe): os casos de sempre ficam como estão (todos a 1×, sem o campo de velocidade) e os casos com
// velocidade diferente de 1 entram num grupo NOVO, "com_velocidade", que o teste em C# de antes não lê. O contrato desse
// grupo (campos e unidades) vai escrito dentro dele, em "leia" e "unidades".
//
// F2-E1 e F2-E2 (formato 1.2): três grupos NOVOS no fim do arquivo, "curvas", "clarao" e "cor_viva", cada um uma lista de
// { entrada, saida }, e a chave "contrato_f2_e1_e2" com o que cada campo quer dizer. Os grupos de antes ficam byte a byte
// como estavam (as chaves novas entram depois de "com_velocidade"). "curvas" e "clarao" são para o teste em C#
// (CompositionMath.Curve, FlashLit, FlashEnergy, FlashEnd); "cor_viva" é para a rodada no Godot (contra o
// WeaponTrail.Vivid do jogo, até 1e-6): o Program.cs não lê esse grupo.

import { readFileSync, writeFileSync, existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import * as J from '../../Bancada/pagina/rajada.js';
import * as R from '../../Bancada/pagina/rastro.js';
import * as A from '../../Bancada/pagina/alvo.js';
import * as Tm from '../../Bancada/pagina/tempo.js';   // as conversões prontas do grupo com_velocidade saem daqui, não de fórmula escrita à mão
import { instanteDoQuadro } from '../../Bancada/pagina/esperado.js';
import { curva } from '../../Bancada/pagina/curvas.js';
import * as Cl from '../../Bancada/pagina/clarao.js';
import { corViva } from '../../Bancada/pagina/cores.js';

const v = (x) => ({ valor: x });
const unit = (d) => { const l = Math.hypot(d[0], d[1], d[2]); return d.map((x) => x / l); };
const T = 0.800000011920929;      // duração do AttackDual como o glb a guarda (float32): um número que não é redondo

// ---- sorteio ---------------------------------------------------------------------------------------------------------------
const sorteio = [1, 0, 20261210, 4294967295].map((semente) => {
  const rnd = J.sorteio(semente);
  return { semente, valores: Array.from({ length: 8 }, () => rnd()) };
});

// ---- nascimentos -----------------------------------------------------------------------------------------------------------
const rajada = (e) => ({
  semente: v(e.semente), quantidade: v(e.quantidade), abertura: v(e.abertura),
  velocidade_min: v(e.velocidade_min), velocidade_max: v(e.velocidade_max), tamanho_min: v(e.tamanho_min), tamanho_max: v(e.tamanho_max),
});
const nascimentos = [
  { nome: 'para o lado', semente: 1, quantidade: 12, abertura: 35, velocidade_min: 1.5, velocidade_max: 4, tamanho_min: 0.03, tamanho_max: 0.08, dir: unit([-0.76, 0, 0.65]) },
  { nome: 'para cima (troca o eixo de apoio)', semente: 7, quantidade: 6, abertura: 60, velocidade_min: 2, velocidade_max: 2.5, tamanho_min: 0.05, tamanho_max: 0.05, dir: [0, 1, 0] },
  { nome: 'inclinada, esfera inteira', semente: 4294967295, quantidade: 5, abertura: 180, velocidade_min: 0.5, velocidade_max: 6, tamanho_min: 0.01, tamanho_max: 0.2, dir: unit([0.3, 0.8, -0.5]) },
  { nome: 'abertura 0 (todas na direção)', semente: 3, quantidade: 3, abertura: 0, velocidade_min: 1, velocidade_max: 3, tamanho_min: 0.02, tamanho_max: 0.04, dir: unit([-1, 0.2, 0]) },
  { nome: 'abertura 200 (presa a 180)', semente: 20261210, quantidade: 4, abertura: 200, velocidade_min: 1, velocidade_max: 3, tamanho_min: 0.02, tamanho_max: 0.04, dir: unit([0, -0.5, 1]) },
  { nome: 'quantidade 0', semente: 1, quantidade: 0, abertura: 35, velocidade_min: 1, velocidade_max: 3, tamanho_min: 0.02, tamanho_max: 0.04, dir: [1, 0, 0] },
].map((entrada) => ({ entrada, saida: J.nascimentos(rajada(entrada), entrada.dir).map((q) => ({ d: q.d, v: q.v, tam: q.tam })) }));

// ---- partículas num instante -----------------------------------------------------------------------------------------------
// Sempre os nascimentos do caso 0. t − disparo = vida exata em 0,75 (a ponta do fim conta); 0,2 é antes, 0,76 é depois.
const base = nascimentos[0].entrada;
const particulas = [
  { nome: 'antes do disparo', t: 0.2, vida: 0.5, gravidade: 6, tamanho_fim: 0.4 },
  { nome: 'no disparo', t: 0.25, vida: 0.5, gravidade: 6, tamanho_fim: 0.4 },
  { nome: 'no meio da vida', t: 0.375, vida: 0.5, gravidade: 6, tamanho_fim: 0.4 },
  { nome: 'um instante qualquer', t: 0.6180339887, vida: 0.5, gravidade: 6, tamanho_fim: 0.4 },
  { nome: 'no fim da vida (conta)', t: 0.75, vida: 0.5, gravidade: 6, tamanho_fim: 0.4 },
  { nome: 'depois da vida', t: 0.76, vida: 0.5, gravidade: 6, tamanho_fim: 0.4 },
  { nome: 'sem gravidade, crescendo', t: 0.5, vida: 0.5, gravidade: 0, tamanho_fim: 2.5 },
  { nome: 'gravidade para cima', t: 0.4, vida: 0.3, gravidade: -2, tamanho_fim: 1 },
].map((e) => {
  const entrada = { ...e, nascimentos: 0, ponto: [1.77, 1.54, 0.19], disparo_s: 0.25 };
  const rj = { ...rajada(base), vida: v(e.vida), gravidade: v(e.gravidade), tamanho_fim: v(e.tamanho_fim),
    cor_inicio: v('#ffffff'), cor_fim: v('#ffffff'), opacidade_inicio: v(1), opacidade_fim: v(0) };
  const disp = { s: entrada.disparo_s, p: entrada.ponto, dir: base.dir };
  return { entrada, saida: J.particulas(disp, rj, e.t).map((q) => ({ p: q.p, tam: q.tam })) };
});

// ---- grade de instantes e fita (vida e opacidade) --------------------------------------------------------------------------
const trilha = (e) => ({ id: 'r', de: 'a', ate: 'b', inicio: v(e.inicio), fim: v(e.fim), persistencia: v(e.persistencia) });
const janelas = [
  { nome: 'dentro da janela', t: 0.3, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 'antes da janela', t: 0.1, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 'no começo exato da janela', t: 0.2 * T, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 'depois da janela, ainda sumindo', t: 0.55, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 'depois de tudo', t: 0.7, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 't em cima da grade', t: 0.5, inicio: 0, fim: 1, persistencia: 0.1, duracao: 1 },
  { nome: 'janela maior que o clipe, no fim do clipe', t: T, inicio: -0.5, fim: 1.5, persistencia: 0.2, duracao: T },
  { nome: 'persistência longa', t: 0.4, inicio: 0.25, fim: 0.9, persistencia: 5, duracao: T },
];
const instantes = janelas.map((entrada) => ({ entrada, saida: R.instantes({ duracao: entrada.duracao }, trilha(entrada), entrada.t) }));

// fita: duas âncoras no mundo (não dependem do esqueleto) para medir só a lei de vida e opacidade; 'nao_existe' não resolve
const fita = [...janelas.slice(0, 4).map((e) => ({ ...e, ate: 'b' })), { ...janelas[0], nome: 'âncora que não resolve', ate: 'nao_existe' }].map((entrada) => {
  const comp = { alvo: null, ancoras: [{ id: 'a', tipo: 'mundo', posicao: [0.5, 1, 0] }, { id: 'b', tipo: 'mundo', posicao: [1.5, 1.2, 0.3] }] };
  const ctx = { duracao: entrada.duracao, cache: new Map(), clip: null, armas: null, sk: { sample: () => ({}), fk: () => ({}) } };
  const f = R.fita(ctx, comp, { ...trilha(entrada), ate: entrada.ate }, entrada.t);
  return { entrada, saida: f.erro ? null : f.pontos.map((p) => ({ s: p.s, vida: p.vida, alfa: p.alfa })) };
});

// ---- com a velocidade do golpe (tempo real × tempo do clipe; Tools/Bancada/pagina/tempo.js) -------------------------------
// t e disparo_s são s do CLIPE; vida e persistencia são s de TEMPO REAL; velocidade_do_golpe = v (1 s real = v s do clipe).
// Partículas: idade = (t − disparo_s) ÷ v. Fita: a persistência cobre persistencia × v segundos do clipe.
const VELOCIDADES = [1.8, 0.85];            // as pontas da faixa do jogo (AnimationRules.MaxActionSpeed e MinActionSpeed)
const BORDA = 1e-6;
const particulasV = [1, ...VELOCIDADES].flatMap((vel) => {
  const vida = 0.5, disparo_s = 0.25, morre = disparo_s + vida * vel;       // s do clipe em que a vida acaba
  const casos = vel === 1
    ? [{ nome: 'a 1×: igual ao caso "no meio da vida" de "particulas"', t: 0.375 }]
    : [
      { nome: 'antes do disparo', t: 0.2 },
      { nome: 'no disparo (nasce no mesmo instante do clipe em qualquer velocidade)', t: disparo_s },
      { nome: 'meio da vida: 0,25 s reais depois do disparo', t: disparo_s + 0.25 * vel },
      { nome: 't = 0,76 s do clipe: a 1× já teria morrido (idade 0,51 s); a 1,8× vive, a 0,85× morreu', t: 0.76 },
      { nome: 'logo antes de morrer (disparo + vida × v − 1e-6)', t: morre - BORDA },
      { nome: 'logo depois de morrer (disparo + vida × v + 1e-6)', t: morre + BORDA },
    ];
  return casos.map((c) => {
    const entrada = { ...c, velocidade_do_golpe: vel, vida, gravidade: 6, tamanho_fim: 0.4, nascimentos: 0, ponto: [1.77, 1.54, 0.19], disparo_s };
    const rj = { ...rajada(base), vida: v(vida), gravidade: v(6), tamanho_fim: v(0.4), cor_inicio: v('#ffffff'), cor_fim: v('#ffffff'), opacidade_inicio: v(1), opacidade_fim: v(0) };
    const saida = J.particulas({ s: disparo_s, p: entrada.ponto, dir: base.dir, velocidade: vel }, rj, c.t).map((q) => ({ p: q.p, tam: q.tam }));
    return { entrada, idade_real_s: Tm.paraReal(c.t - disparo_s, vel), morre_no_clipe_s: disparo_s + Tm.paraClipe(vida, vel), vivas: saida.length, saida };
  });
});
const janelasV = [
  { nome: 'dentro da janela', t: 0.5, inicio: 0.2, fim: 0.9, persistencia: 0.14, duracao: T },
  { nome: 'depois da janela, ainda sumindo', t: 0.55, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 't = 0,61: a 1× ainda some; a 0,85× já sumiu', t: 0.61, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 't = 0,7: a 1× já sumiu; a 1,8× ainda some', t: 0.7, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
  { nome: 't = 0,3: a 1,8× o começo da janela corta a fita; a 0,85× não', t: 0.3, inicio: 0.2, fim: 0.6, persistencia: 0.14, duracao: T },
].flatMap((j) => VELOCIDADES.map((vel) => ({ ...j, velocidade_do_golpe: vel })));
const instantesV = janelasV.map((entrada) => ({
  entrada, persistencia_no_clipe_s: Tm.paraClipe(entrada.persistencia, entrada.velocidade_do_golpe),
  saida: R.instantes({ duracao: entrada.duracao, velocidade: entrada.velocidade_do_golpe }, trilha(entrada), entrada.t),
}));
const fitaV = janelasV.map((e) => ({ ...e, ate: 'b' })).map((entrada) => {
  const comp = { alvo: null, ancoras: [{ id: 'a', tipo: 'mundo', posicao: [0.5, 1, 0] }, { id: 'b', tipo: 'mundo', posicao: [1.5, 1.2, 0.3] }] };
  const ctx = { duracao: entrada.duracao, velocidade: entrada.velocidade_do_golpe, cache: new Map(), clip: null, armas: null, sk: { sample: () => ({}), fk: () => ({}) } };
  const f = R.fita(ctx, comp, { ...trilha(entrada), ate: entrada.ate }, entrada.t);
  return { entrada, persistencia_no_clipe_s: Tm.paraClipe(entrada.persistencia, entrada.velocidade_do_golpe), saida: f.erro ? null : f.pontos.map((p) => ({ s: p.s, vida: p.vida, alfa: p.alfa })) };
});
const comVelocidade = {
  leia: 'Casos com a velocidade do golpe (v = velocidade_do_golpe; 1 s de tempo real = v s do clipe). As contas: '
    + 'particulas: idade = (t - disparo_s) / v; viva se 0 <= idade <= vida; posicao, tamanho e rampa pela mesma lei de "particulas", com essa idade no lugar de (t - disparo_s). '
    + 'instantes: os de "instantes" com persistencia * v no lugar da persistencia: a = max(t - persistencia * v, inicio * duracao), b = min(t, fim * duracao), grade de "passo". '
    + 'fita: vida = 1 - (t - s) / (persistencia * v), presa a 0..1; alfa = vida * vida. Com v = 1 da exatamente os grupos sem velocidade.',
  unidades: {
    velocidade_do_golpe: 'fator sem unidade, maior que 0 (1 = o clipe a 1x; no jogo, AnimationRules.ActionSpeed / SpeedScale do AnimationPlayer)',
    t: 's do clipe', disparo_s: 's do clipe', duracao: 's do clipe', inicio: 'fracao do clipe', fim: 'fracao do clipe',
    vida: 's de tempo real', persistencia: 's de tempo real',
    idade_real_s: 's de tempo real: (t - disparo_s) / velocidade_do_golpe', morre_no_clipe_s: 's do clipe: disparo_s + vida * velocidade_do_golpe',
    persistencia_no_clipe_s: 's do clipe: persistencia * velocidade_do_golpe', 'saida.s': 's do clipe', 'saida.p': 'm do jogo', 'saida.tam': 'm do jogo',
  },
  velocidades: VELOCIDADES,
  particulas: particulasV, instantes: instantesV, fita: fitaV,
};

// ---- alvo: pontos, distância com sinal, superfície e contato da lâmina -----------------------------------------------------
const corpos = [
  { distancia: 1.6, lateral: 0.1, raio: 0.3, altura: 1.8 },
  { distancia: -1.2, lateral: 0, raio: 0.5, altura: 1 },       // atrás do herói: no eixo, a normal troca de lado
  { distancia: 0, lateral: 0, raio: 0.4, altura: 2 },
];
const alvoDe = (c) => ({ tipo: 'boneco', ligado: true, distancia: v(c.distancia), lateral: v(c.lateral), raio: v(c.raio), altura: v(c.altura) });
const pontos = corpos.flatMap((c, corpo) => Object.keys(A.ALTURAS).map((ponto) => ({ corpo, ponto, p: A.pontoDoAlvo(alvoDe(c), ponto) })));
const superficie = [
  [0, [1.0, 0.9, 0.3], 'fora, ao lado'],
  [0, [1.6, 2.5, 0.1], 'fora, acima do topo, no eixo'],
  [0, [2.2, 2.2, 0.5], 'fora, na quina do topo'],
  [0, [1.5, -0.4, 0.2], 'fora, abaixo do chão'],
  [0, [1.45, 0.9, 0.1], 'dentro, perto do lado'],
  [0, [1.6, 1.75, 0.15], 'dentro, perto do topo'],
  [0, [1.62, 0.05, 0.1], 'dentro, perto do chão'],
  [0, [1.6, 0.9, 0.1], 'dentro, no eixo (normal para o herói)'],
  [1, [-1.2, 0.5, 0], 'dentro, no eixo, alvo atrás'],
  [2, [0, 0.9, 0], 'dentro, no eixo, alvo em cima do herói'],
  [1, [-0.3, 0.2, 0.8], 'fora, alvo atrás'],
].map(([corpo, q, nome]) => {
  const k = A.corpo(alvoDe(corpos[corpo])), s = A.superficie(q, k);
  return { nome, corpo, q, d: A.distancia(q, k), p: s.p, n: s.n };
});
const contato = [
  [0, [1.0, 1.2, -0.4], [1.9, 1.4, 0.5], 'a lâmina atravessa o alvo'],
  [0, [0.5, 1.0, 0.0], [1.1, 1.3, 0.2], 'não chega: o mais perto é a ponta'],
  [0, [1.0, 0.5, -0.6], [1.5, 1.5, 0.9], 'passa ao lado'],
  [0, [1.2, 2.2, 0.0], [2.0, 2.0, 0.3], 'passa por cima do topo'],
  [0, [1.2, 1.0, 0.1], [0.4, 1.5, 0.1], 'afasta-se: o mais perto é a base'],
  [1, [-0.2, 0.4, 0.3], [-1.0, 0.9, -0.4], 'alvo atrás'],
].map(([corpo, a, b, nome]) => {
  const m = A.maisPerto(a, b, A.corpo(alvoDe(corpos[corpo])));
  return { nome, corpo, a, b, f: m.f, q: m.q, d: m.d, p: m.p, n: m.n };
});

// ---- s do quadro -----------------------------------------------------------------------------------------------------------
const quadros = [[0, 30, T], [6, 30, T], [24, 30, T], [25, 30, T], [7, 24, 1]].map(([k, fps, duracao]) => ({ k, fps, duracao, s: instanteDoQuadro(k, fps, duracao) }));

// ---- F2-E2: a curva (curvas.js) ---------------------------------------------------------------------------------------------
// chaves: [[t, v, forma?]], t em s de tempo real desde o disparo; u no mesmo relógio. Saída: o valor da curva em u.
const GOLPE = [[0, 1.6], [0.2, 0]];                                   // o clarão dos golpes de alvo do jogo: 1,6 caindo a 0 em 0,2 s
const GIRO = [[0, 2, 'sai_cubica'], [0.45, 0]];                       // cai depressa no começo e devagar no fim
const TRES = [[0, 0], [0.05, 1.6, 'sai_cubica'], [0.2, 0.4, 'linear'], [0.5, 0]];
const COMBO = [[0, 0], [0.06, 0], [0.061, 1.8], [0.28, 0]];           // apagado até 0,06 s, acende quase num degrau e cai até 0,28 s
const curvas = [
  { nome: 'uma chave só, u antes dela', chaves: [[0.1, 1.6]], u: 0 },
  { nome: 'uma chave só, u depois dela', chaves: [[0.1, 1.6]], u: 3 },
  { nome: 'u antes da primeira chave: vale a primeira', chaves: [[0.1, 2], [0.3, 0]], u: 0.05 },
  { nome: 'u exatamente na primeira chave', chaves: [[0.1, 2], [0.3, 0]], u: 0.1 },
  { nome: 'u exatamente numa chave do meio (fim de um trecho linear, começo de um sai_cubica)', chaves: TRES, u: 0.05 },
  { nome: 'u exatamente noutra chave do meio (fim de um sai_cubica)', chaves: TRES, u: 0.2 },
  { nome: 'u exatamente na última chave', chaves: TRES, u: 0.5 },
  { nome: 'u depois da última chave: vale a última', chaves: TRES, u: 0.75 },
  { nome: 'meio de trecho linear', chaves: GOLPE, u: 0.1 },
  { nome: 'trecho linear, um ponto qualquer', chaves: GOLPE, u: 0.0618033988749895 },
  { nome: 'trecho linear com a forma escrita', chaves: TRES, u: 0.35 },
  { nome: 'meio de sai_cubica (descendo)', chaves: GIRO, u: 0.225 },
  { nome: 'sai_cubica, um ponto qualquer', chaves: GIRO, u: 0.1 },
  { nome: 'sai_cubica subindo', chaves: TRES, u: 0.11 },
  { nome: 'padrão atrasado do Combo: ainda apagado', chaves: COMBO, u: 0.03 },
  { nome: 'padrão atrasado do Combo: no meio do degrau', chaves: COMBO, u: 0.0605 },
  { nome: 'padrão atrasado do Combo: caindo', chaves: COMBO, u: 0.17 },
  { nome: 'u negativo', chaves: GOLPE, u: -0.5 },
].map((entrada) => ({ entrada, saida: { v: curva(entrada.chaves, entrada.u) } }));

// ---- F2-E2: o clarão (clarao.js) --------------------------------------------------------------------------------------------
// t, disparo_s e fim_s são s do CLIPE; as chaves e idade_s são s de TEMPO REAL; velocidade_do_golpe = v.
// O t de cada caso sai da própria conta (o disparo e o fim calculados), para cair em cima das bordas.
const claroDe = (base, casos) => [0.85, 1, 1.8].flatMap((vel) => {
  const d = Cl.instanteDoDisparo(base), fim = Cl.fimDoClarao(base.chaves, d, vel);
  return casos(d, fim, vel).map((c) => ({ ...base, ...c, velocidade_do_golpe: vel }));
});
const clarao = [
  ...claroDe({ acerto: 0.32, duracao: T, atraso_s: 0, chaves: GOLPE }, (d, fim, vel) => [
    { nome: 'preso ao acerto: antes do disparo', t: d - 0.05 },
    { nome: 'preso ao acerto: no disparo (idade 0: aceso, a energia da primeira chave)', t: d },
    { nome: 'preso ao acerto: 0,1 s reais depois do disparo (meio da curva)', t: d + 0.1 * vel },
    { nome: 'preso ao acerto: logo antes do fim (fim − 1e-6)', t: fim - BORDA },
    { nome: 'preso ao acerto: no fim calculado (a idade pode passar da última chave pelo arredondamento: a saída diz)', t: fim },
    { nome: 'preso ao acerto: logo depois do fim (fim + 1e-6)', t: fim + BORDA },
    { nome: 'preso ao acerto: bem depois', t: fim + 0.3 },
  ]),
  ...claroDe({ acerto: 0.32, duracao: T, atraso_s: -0.04, chaves: GIRO }, (d, fim, vel) => [
    { nome: 'atraso negativo, sai_cubica: no disparo', t: d },
    { nome: 'atraso negativo, sai_cubica: 0,2 s reais depois', t: d + 0.2 * vel },
    { nome: 'atraso negativo, sai_cubica: depois do fim', t: fim + 0.01 },
  ]),
  ...claroDe({ acerto: 0.32, duracao: T, em: 0.5, chaves: COMBO }, (d, fim, vel) => [
    { nome: 'solto ("em"), curva atrasada: aceso com energia 0 (antes do degrau)', t: d + 0.03 * vel },
    { nome: 'solto ("em"), curva atrasada: caindo', t: d + 0.17 * vel },
  ]),
  // números exatos em binário: a 1× o fim cai em cima da última chave e conta como aceso
  { nome: 'no fim exato a 1× (0,25 + 0,5 = 0,75): aceso, a energia da última chave', acerto: 0, duracao: 1, em: 0.25, chaves: [[0, 2, 'sai_cubica'], [0.5, 0.25]], velocidade_do_golpe: 1, t: 0.75 },
  { nome: 'primeira chave depois do disparo: aceso desde o disparo, com o valor da primeira chave', acerto: 0, duracao: 1, em: 0.25, chaves: [[0.125, 3], [0.5, 0]], velocidade_do_golpe: 1, t: 0.3125 },
].map((entrada) => ({ entrada, saida: Cl.clarao(entrada) }));

// ---- F2-E1: a cor do rastro saturado (cores.js corViva) ---------------------------------------------------------------------
// rgba de 0 a 1 (o alfa passa sem mudar). As cores são as que o jogo satura ou usa no rastro das habilidades, mais os
// casos de borda da conta; Tools/Bancada/testes confere estas entradas contra os .cs do jogo.
const corVivaCasos = [
  { nome: 'padrão do rastro (SkillTrailColor sem habilidade)', rgba: [0.8, 0.9, 1, 0.85] },
  { nome: 'WeaponStrikeVfx.Uppercut', rgba: [1, 0.72, 0.2, 1] },
  { nome: 'WeaponStrikeVfx.Lunge', rgba: [0.45, 0.75, 1, 1] },
  { nome: 'WeaponStrikeVfx.Cyclone', rgba: [0.45, 0.8, 1, 1] },
  { nome: 'WeaponStrikeVfx.Slash', rgba: [0.9, 0.92, 1, 1] },
  { nome: 'WeaponStrikeVfx.FallingSlash', rgba: [1, 0.45, 0.12, 1] },
  { nome: 'WeaponStrikeVfx.Impale', rgba: [0.2, 1, 0.55, 1] },
  { nome: 'TwistingSlashVfx.Wind', rgba: [0.25, 0.6, 1, 1] },
  { nome: 'RagefulBlowVfx.Ember', rgba: [1, 0.36, 0.05, 1] },
  { nome: 'DeathStabVfx.Color', rgba: [0.55, 0.28, 1, 1] },
  { nome: 'cinza (sem matiz: a saturação vira 0,1 com matiz 0)', rgba: [0.5, 0.5, 0.5, 1] },
  { nome: 'vermelho puro (já saturado)', rgba: [1, 0, 0, 1] },
  { nome: 'matiz que dá a volta (vermelho no máximo, azul maior que verde: h negativo + 1)', rgba: [1, 0.2, 0.6, 1] },
  { nome: 'preto (max 0)', rgba: [0, 0, 0, 1] },
  { nome: 'branco', rgba: [1, 1, 1, 1] },
  { nome: 'empate no máximo entre vermelho e verde (amarelo)', rgba: [1, 1, 0.2, 1] },
  { nome: 'empate no máximo entre verde e azul (ciano)', rgba: [0.2, 1, 1, 1] },
  { nome: 'alfa 0,4 passa sem mudar', rgba: [0.3, 0.5, 0.7, 0.4] },
].map((entrada) => ({ entrada, saida: { rgba: [...corViva(entrada.rgba[0], entrada.rgba[1], entrada.rgba[2]), entrada.rgba[3]] } }));

const contratoF2 = {
  leia: 'Grupos do formato 1.2 da composicao (F2-E1 e F2-E2), cada um uma lista de { entrada, saida }. '
    + 'curvas: saida.v = o valor da curva em u. u <= t da primeira chave: v da primeira; u >= t da ultima: v da ultima; senao, no trecho i (t_i <= u < t_i+1), '
    + 'x = (u - t_i) / (t_i+1 - t_i), f = x ("linear" ou sem forma) ou f = 1 - (1 - x) * (1 - x) * (1 - x) ("sai_cubica": a forma e a da chave que COMECA o trecho), v = v_i + (v_i+1 - v_i) * f. '
    + 'clarao: disparo_s = em * duracao, ou acerto * duracao + atraso_s; idade_s = (t - disparo_s) / velocidade_do_golpe; aceso = 0 <= idade_s <= t da ultima chave; '
    + 'energia = curva(chaves, idade_s) se aceso, senao 0; fim_s = disparo_s + (t da ultima chave) * velocidade_do_golpe. Cada caso traz "em" OU "atraso_s", nunca os dois. '
    + 'cor_viva: saida.rgba = a cor do rastro saturado (WeaponTrail.Vivid do jogo): mesma matiz e mesmo valor, saturacao min(1, s * 1.6 + 0.1), alfa igual. '
    + 'A conta HSV da bancada (Tools/Bancada/pagina/cores.js) esta A CONFIRMAR contra o Godot: a referencia e o WeaponTrail.Vivid, ate 1e-6 (o Godot calcula em 32 bits). O teste em C# nao le cor_viva.',
  unidades: {
    'curvas.chaves': '[t, v, forma?]: t em s de tempo real desde o disparo (estritamente crescente); v na unidade de quem usa a curva; forma "linear" (padrao) ou "sai_cubica"',
    'curvas.u': 's de tempo real desde o disparo', 'curvas.saida.v': 'a unidade de v',
    'clarao.acerto': 'fracao do clipe', 'clarao.duracao': 's do clipe', 'clarao.atraso_s': 's do clipe a 1x (anda com o golpe)', 'clarao.em': 'fracao do clipe',
    'clarao.chaves': 'as de curvas (t em s de tempo real; v = energia da luz)', 'clarao.velocidade_do_golpe': 'fator sem unidade, maior que 0 (1 s de tempo real = v s do clipe)',
    'clarao.t': 's do clipe', 'clarao.saida.disparo_s': 's do clipe', 'clarao.saida.idade_s': 's de tempo real', 'clarao.saida.aceso': 'true ou false',
    'clarao.saida.energia': 'energia da luz (0 quando apagado)', 'clarao.saida.fim_s': 's do clipe',
    'cor_viva.rgba': '[r, g, b, a], cada um de 0 a 1',
  },
  fontes: ['Tools/Bancada/pagina/curvas.js', 'Tools/Bancada/pagina/clarao.js', 'Tools/Bancada/pagina/cores.js', 'Tools/Bancada/pagina/tempo.js'],
};

const esperado = {
  formato: 'teste-composicao-esperado',
  versao: 1,
  gerado_por: 'Tools/Efeitos/TesteComposicao/gerar_esperado.mjs (não edite à mão)',
  fontes: ['Tools/Bancada/pagina/rajada.js', 'Tools/Bancada/pagina/rastro.js', 'Tools/Bancada/pagina/alvo.js', 'Tools/Bancada/pagina/esperado.js'],
  passo: R.PASSO,
  corte: J.CORTE,
  alturas: A.ALTURAS,
  sorteio, nascimentos, particulas, instantes, fita,
  alvo: { corpos, pontos, superficie, contato },
  quadros,
  com_velocidade: comVelocidade,
  curvas, clarao, cor_viva: corVivaCasos,
  contrato_f2_e1_e2: contratoF2,
};

const arquivo = fileURLToPath(new URL('./esperado.json', import.meta.url));
const texto = JSON.stringify(esperado, null, 1) + '\n';
if (process.argv.includes('conferir') || process.argv.includes('--conferir')) {
  const emDia = existsSync(arquivo) && readFileSync(arquivo, 'utf8').replace(/\r\n/g, '\n') === texto;
  console.log(emDia ? 'esperado.json está em dia com a bancada' : 'esperado.json NÃO bate com a bancada de hoje: rode sem "conferir" e depois o teste em C#');
  process.exit(emDia ? 0 : 1);
}
writeFileSync(arquivo, texto);
console.log(`gravei esperado.json: ${sorteio.length} sementes, ${nascimentos.length} nascimentos, ${particulas.length} instantes de partículas, ` +
  `${instantes.length} grades, ${fita.length} fitas, ${superficie.length} pontos e ${contato.length} lâminas contra o alvo, ${quadros.length} quadros` +
  `; com velocidade do golpe (${VELOCIDADES.join(' e ')}): ${particulasV.length} instantes de partículas, ${instantesV.length} grades, ${fitaV.length} fitas` +
  `; formato 1.2: ${curvas.length} curvas, ${clarao.length} instantes de clarão, ${corVivaCasos.length} cores vivas`);
