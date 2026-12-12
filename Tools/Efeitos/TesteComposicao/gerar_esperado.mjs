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
//
// F2-E3 (formato 1.3, o bloco "peca"): cinco grupos NOVOS depois de "contrato_f2_e1_e2", cada um uma lista de
// { entrada, saida }: "peca_tempo", "curvas_repetir", "gradiente", "peca_transformacao" e "arma_quadro", e a chave
// "contrato_f2_e3" com as contas e as unidades. Os grupos de antes continuam com o mesmo texto.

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
import { curvaEm, gradiente } from '../../Bancada/pagina/curvas.js';
import * as Pc from '../../Bancada/pagina/peca.js';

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

// ---- F2-E3: o bloco "peca" (peca.js e curvas.js) -------------------------------------------------------------------------------
// peca_tempo: os dois relógios, as três velocidades; t antes, no disparo, no meio, no fim calculado e depois.
const pecaDe = (base) => VEL_PECA.flatMap((vel) => {
  const z = Pc.pecaTempo({ ...base, velocidade_do_golpe: vel, t: 0 });
  return [
    { nome: 'antes do disparo', t: z.disparo_s - 0.05 },
    { nome: 'no disparo (u = 0: viva)', t: z.disparo_s },
    { nome: 'no meio da vida', t: z.disparo_s + (z.fim_s - z.disparo_s) / 2 },
    { nome: 'no fim calculado (u pode passar da duração pelo arredondamento: a saída diz)', t: z.fim_s },
    { nome: 'depois do fim', t: z.fim_s + 0.05 },
  ].map((c) => ({ ...base, nome: `${base.nome}: ${c.nome}`, velocidade_do_golpe: vel, t: c.t }));
});
const VEL_PECA = [0.85, 1, 1.8];
const pecaTempo = [
  ...pecaDe({ nome: 'real_s, presa ao acerto', acerto: 0.32, duracao_clipe: T, atraso_s: 0, relogio: 'real_s', duracao_peca: 0.3 }),
  ...pecaDe({ nome: 'real_s, atraso negativo', acerto: 0.32, duracao_clipe: T, atraso_s: -0.04, relogio: 'real_s', duracao_peca: 0.45 }),
  ...pecaDe({ nome: 'fracao_clipe, solta ("em")', acerto: 0.32, duracao_clipe: T, em: 0.15, relogio: 'fracao_clipe', duracao_peca: 0.57 }),
  ...pecaDe({ nome: 'fracao_clipe, presa ao acerto, passa do fim do clipe', acerto: 0.32, duracao_clipe: T, atraso_s: 0.02, relogio: 'fracao_clipe', duracao_peca: 1.25 }),
  // números exatos em binário: a 1× o fim cai em cima da duração e conta como viva
  { nome: 'real_s, no fim exato a 1× (0,25 + 0,5 = 0,75): viva, u = duração', acerto: 0, duracao_clipe: 1, em: 0.25, relogio: 'real_s', duracao_peca: 0.5, velocidade_do_golpe: 1, t: 0.75 },
  { nome: 'fracao_clipe, no fim exato a 1× (0,125 + 0,5 × 0,5 = 0,375): viva, u = duração', acerto: 0, duracao_clipe: 0.5, em: 0.25, relogio: 'fracao_clipe', duracao_peca: 0.5, velocidade_do_golpe: 1, t: 0.375 },
  { nome: 'fracao_clipe, o mesmo instante a 1,8× (o relógio não usa a velocidade): viva, u = duração', acerto: 0, duracao_clipe: 0.5, em: 0.25, relogio: 'fracao_clipe', duracao_peca: 0.5, velocidade_do_golpe: 1.8, t: 0.375 },
  { nome: 'real_s, o mesmo instante do primeiro a 2× (u = 0,25: no meio)', acerto: 0, duracao_clipe: 1, em: 0.25, relogio: 'real_s', duracao_peca: 0.5, velocidade_do_golpe: 2, t: 0.75 },
].map((entrada) => ({ entrada, saida: Pc.pecaTempo(entrada) }));

// curvas_repetir: todas com laço. u negativo, dentro, na última chave (ainda não repete), e em 1, 2 e 3,5 períodos.
const VOLTA = [[0, 0], [1, 360]];
const ONDA = [[0.25, 1, 'sai_cubica'], [0.75, 3], [1.25, 1]];        // t0 diferente de 0; período 1
const DENTE = [[0, 0.2], [0.125, 1, 'sai_cubica'], [0.5, 0.2]];        // período 0,5
const DEGRAU = [[0.25, 10], [0.75, 30]];                              // t0 diferente de 0; período 0,5
const curvasRepetir = [
  ...[['u negativo (antes da primeira chave: a primeira, sem laço para trás)', -0.5], ['dentro', 0.25], ['na última chave (u = t_n: ainda vale a última)', 1],
    ['logo depois da última chave', 1.0625], ['1 período e meio', 1.5], ['2 períodos (u = t_0 + 2P: recomeça da primeira)', 2], ['3,5 períodos', 3.5]]
    .map(([nome, u]) => ({ nome: `uma volta por período (0 a 360): ${nome}`, chaves: VOLTA, u })),
  ...[['u negativo', -1], ['antes da primeira chave', 0.125], ['dentro, no trecho sai_cubica', 0.5], ['na última chave', 1.25], ['1 período depois de t_0 mais um quarto', 1.5],
    ['2 períodos depois de t_0 (cai em t_0)', 2.25], ['3,5 períodos depois de t_0', 3.75]]
    .map(([nome, u]) => ({ nome: `t_0 = 0,25 e período 1, com sai_cubica: ${nome}`, chaves: ONDA, u })),
  ...[['dentro', 0.0625], ['1 período (cai em t_0)', 0.5], ['2 períodos', 1], ['3,5 períodos', 1.75], ['um número que não é redondo', 1.2345678]]
    .map(([nome, u]) => ({ nome: `período 0,5: ${nome}`, chaves: DENTE, u })),
  // Acrescentados no FIM (os de cima não mudam): os casos que separam floor((u − t_0) ÷ P) de floor(u ÷ P). A primeira chave
  // fica fora do zero e u cai quase no fim de uma volta, onde as duas contas dão voltas diferentes. Tudo exato em binário.
  //   DEGRAU, u = 1,125: (1,125 − 0,25) ÷ 0,5 = 1,75 → k = 1, u' = 0,625, v = 10 + 20 × 0,375 ÷ 0,5 = 25 (com floor(u ÷ P) = 2
  //   daria u' = 0,125, antes da primeira chave: 10).
  //   ONDA, u = 2,125: (2,125 − 0,25) ÷ 1 = 1,875 → k = 1, u' = 1,125, v = 3 − 2 × 0,375 ÷ 0,5 = 1,5 (com floor(u ÷ P) = 2 daria
  //   u' = 0,125: 1).
  { nome: 't_0 = 0,25 e período 0,5: quase no fim da 2ª volta (k = floor((u − t_0) ÷ P) = 1; floor(u ÷ P) daria 2)', chaves: DEGRAU, u: 1.125 },
  { nome: 't_0 = 0,25 e período 1, com sai_cubica: quase no fim da 2ª volta (k = floor((u − t_0) ÷ P) = 1; floor(u ÷ P) daria 2)', chaves: ONDA, u: 2.125 },
].map((entrada) => ({ entrada, saida: { v: curvaEm(entrada.chaves, entrada.u, true) } }));

// gradiente: a curva em cada canal (byte ÷ 255), com as mesmas chaves, formas e laço.
const FOGO = [[0, '#ffffff'], [0.2, '#ffb833', 'sai_cubica'], [0.6, '#ff2a00'], [1, '#200000']];
const PISCA = [[0, '#4099ff'], [0.5, '#ffffff'], [1, '#4099ff']];
const gradienteCasos = [
  { nome: 'uma chave só', chaves: [[0.1, '#73bfff']], repetir: false, u: 3 },
  { nome: 'antes da primeira chave', chaves: FOGO, repetir: false, u: -0.2 },
  { nome: 'numa chave', chaves: FOGO, repetir: false, u: 0.2 },
  { nome: 'trecho linear', chaves: FOGO, repetir: false, u: 0.1 },
  { nome: 'trecho sai_cubica', chaves: FOGO, repetir: false, u: 0.3 },
  { nome: 'último trecho', chaves: FOGO, repetir: false, u: 0.9 },
  { nome: 'depois da última chave, sem laço (fica a última cor)', chaves: FOGO, repetir: false, u: 1.7 },
  { nome: 'depois da última chave, com laço (recomeça)', chaves: FOGO, repetir: true, u: 1.7 },
  { nome: 'laço: dentro', chaves: PISCA, repetir: true, u: 0.25 },
  { nome: 'laço: 2 períodos', chaves: PISCA, repetir: true, u: 2 },
  { nome: 'laço: 3,5 períodos', chaves: PISCA, repetir: true, u: 3.5 },
  { nome: 'laço: u negativo', chaves: PISCA, repetir: true, u: -1 },
].map((entrada) => ({ entrada, saida: { rgb: gradiente(entrada.chaves, entrada.u, entrada.repetir) } }));

// peca_transformacao: os valores já avaliados no instante (m e graus) → origem (M·0) e as três colunas da parte linear.
const semArma = { ancora: [0, 0, 0], raio: 0, altura: 0, angulo: 0, base: [0, 0, 0], eixo_do_giro: 'y', giro: 0, escala: 1 };
const ARMA_Y = { k: 1.7999999523162842, eixo_da_lamina: 'y', sentido: 1, pivo: [0.0123, 0.1, -0.004] };
const pecaTransformacao = [
  { nome: 'tudo no padrão (identidade na âncora)', ...semArma },
  { nome: 'só a âncora', ...semArma, ancora: [0.4, 1.1, -0.3] },
  { nome: 'órbita: raio 1,2 a 0 grau (na frente)', ...semArma, raio: 1.2, altura: 0.9 },
  { nome: 'órbita: 90 graus (à direita, +Z)', ...semArma, raio: 1.2, altura: 0.9, angulo: 90 },
  { nome: 'órbita: 215,5 graus', ...semArma, raio: 0.85, altura: 1.05, angulo: 215.5 },
  { nome: 'órbita: ângulo negativo e mais de uma volta (−765 graus)', ...semArma, raio: 0.85, altura: 1.05, angulo: -765 },
  { nome: 'raio 0: o ângulo é o rumo da peça', ...semArma, angulo: 37 },
  { nome: 'raio negativo', ...semArma, raio: -0.6, angulo: 20 },
  { nome: 'base só em X', ...semArma, base: [30, 0, 0] },
  { nome: 'base só em Y', ...semArma, base: [0, 40, 0] },
  { nome: 'base só em Z', ...semArma, base: [0, 0, 50] },
  { nome: 'base nos três (ordem YXZ: a ordem importa)', ...semArma, base: [30, 40, 50] },
  { nome: 'base negativa nos três', ...semArma, base: [-75, 200, -10] },
  { nome: 'giro em volta de y', ...semArma, giro: 70 },
  { nome: 'giro em volta de x', ...semArma, eixo_do_giro: 'x', giro: 70 },
  { nome: 'giro em volta de z', ...semArma, eixo_do_giro: 'z', giro: 70 },
  { nome: 'giro depois da base (o eixo do giro é o da peça já inclinada)', ...semArma, base: [90, 0, 0], eixo_do_giro: 'y', giro: 45 },
  { nome: 'escala 2,5', ...semArma, escala: 2.5, base: [10, 20, 30] },
  { nome: 'escala 0 (as colunas zeram)', ...semArma, escala: 0, raio: 1, angulo: 30 },
  { nome: 'tudo junto, peça do catálogo', ancora: [0.1, 0.05, -0.2], raio: 1.1, altura: 0.95, angulo: 128.25, base: [15, -30, 80], eixo_do_giro: 'z', giro: 1234.5, escala: 0.7 },
  { nome: 'arma, lâmina em +Y, no padrão (a origem desconta o pivô)', ...semArma, arma: ARMA_Y },
  { nome: 'arma, lâmina em +Y, em órbita deitada para fora', ...semArma, raio: 1, altura: 1, angulo: 60, base: [0, 0, -90], giro: 300, arma: ARMA_Y },
  { nome: 'arma, lâmina em +X', ...semArma, raio: 1, altura: 1, angulo: 60, base: [0, 0, -90], giro: 300, arma: { k: 1.8, eixo_da_lamina: 'x', sentido: 1, pivo: [0.35, 0.01, -0.02] } },
  { nome: 'arma, lâmina em −X', ...semArma, raio: 1, altura: 1, angulo: 60, base: [0, 0, -90], giro: 300, arma: { k: 1.8, eixo_da_lamina: 'x', sentido: -1, pivo: [-0.35, 0.01, -0.02] } },
  { nome: 'arma, lâmina em −Y', ...semArma, raio: 0.5, altura: 1.2, angulo: -45, base: [20, 0, 0], eixo_do_giro: 'x', giro: 90, arma: { k: 0.9, eixo_da_lamina: 'y', sentido: -1, pivo: [0, -0.4, 0] } },
  { nome: 'arma, lâmina em +Z', ...semArma, raio: 0.5, altura: 1.2, angulo: -45, base: [20, 0, 0], eixo_do_giro: 'x', giro: 90, arma: { k: 0.9, eixo_da_lamina: 'z', sentido: 1, pivo: [0.02, 0, 0.4] } },
  { nome: 'arma, lâmina em −Z, com escala e âncora', ancora: [0.2, 0, 0.1], raio: 0.9, altura: 1.3, angulo: 400, base: [-10, 25, 170], eixo_do_giro: 'y', giro: -1000, escala: 1.5, arma: { k: 2.1, eixo_da_lamina: 'z', sentido: -1, pivo: [0.02, 0.03, -0.4] } },
].map((entrada) => ({ entrada, saida: Pc.transformacao(entrada) }));

// arma_quadro: a lâmina (base e ponta no espaço da malha) → o eixo, o sentido, Pc (as três LINHAS) e o pivô.
const semMenosZero = (m) => m.map((l) => l.map((x) => x + 0));          // −0 vira 0 (o JSON escreveria "0" do mesmo jeito)
const armaQuadro = [
  { nome: 'lâmina em +Y (a identidade)', base: [0.01, 0.1, -0.02], ponta: [0.01, 1.3, -0.02], pivo: 0 },
  { nome: 'lâmina em −Y', base: [0.01, -0.1, -0.02], ponta: [0.01, -1.3, -0.02], pivo: 0.25 },
  { nome: 'lâmina em +X', base: [0.1, 0.01, -0.02], ponta: [1.3, 0.01, -0.02], pivo: 0.5 },
  { nome: 'lâmina em −X', base: [-0.1, 0.01, -0.02], ponta: [-1.3, 0.01, -0.02], pivo: 1 },
  { nome: 'lâmina em +Z', base: [0.01, -0.02, 0.1], ponta: [0.01, -0.02, 1.3], pivo: 0.35 },
  { nome: 'lâmina em −Z', base: [0.01, -0.02, -0.1], ponta: [0.01, -0.02, -1.3], pivo: 0.125 },
  { nome: 'lâmina inclinada: vale o eixo em que a ponta mais se afasta (aqui X)', base: [0, 0, 0], ponta: [0.9, 0.3, -0.2], pivo: 0.5 },
  { nome: 'empate entre Y e X: vale Y (a ordem do BladeAxis)', base: [0, 0, 0], ponta: [1, 1, 0.5], pivo: 0 },
  { nome: 'empate entre X e Z: vale X', base: [0, 0, 0], ponta: [-1, 0.5, 1], pivo: 0 },
  { nome: 'a lâmina padrão do WeaponTrail quando a malha não tem caixa (0; 0,1; 0 a 0; 1; 0)', base: [0, 0.1, 0], ponta: [0, 1, 0], pivo: 0.75 },
].map((entrada) => { const q = Pc.quadroDaArma(entrada.base, entrada.ponta, entrada.pivo); return { entrada, saida: { eixo_da_lamina: q.eixo_da_lamina, sentido: q.sentido, pc: semMenosZero(q.pc), pivo: q.pivo } }; });

const contratoF3 = {
  leia: 'Grupos do formato 1.3 da composicao (F2-E3, o bloco "peca"), cada um uma lista de { entrada, saida }. '
    + 'peca_tempo: disparo_s = em * duracao_clipe, ou acerto * duracao_clipe + atraso_s (cada caso traz "em" OU "atraso_s"); u = (t - disparo_s) / velocidade_do_golpe no relogio "real_s", '
    + 'ou (t - disparo_s) / duracao_clipe no relogio "fracao_clipe"; viva = 0 <= u <= duracao_peca; fim_s = disparo_s + duracao_peca * velocidade_do_golpe ("real_s") ou disparo_s + duracao_peca * duracao_clipe ("fracao_clipe"). '
    + 'curvas_repetir: a curva COM laco. Com P = t_n - t_0: se u > t_n, k = floor((u - t_0) / P) e u2 = u - k * P; senao u2 = u; saida.v = a curva do grupo "curvas" em u2. '
    + 'gradiente: a mesma conta em cada canal; chaves [t, "#rrggbb", forma?], canal = byte / 255; "repetir" liga o laco; saida.rgb = [r, g, b] de 0 a 1. '
    + 'peca_transformacao (valores ja avaliados no instante; graus * pi / 180 = radianos): p = [raio * cos(angulo), altura, raio * sin(angulo)]; '
    + 'Ry(a) = [[c,0,s],[0,1,0],[-s,0,c]], Rx(a) = [[1,0,0],[0,c,-s],[0,s,c]], Rz(a) = [[c,-s,0],[s,c,0],[0,0,1]] (linhas); R = Ry(-angulo) * (Ry(ry) * Rx(rx) * Rz(rz)) * R_eixo_do_giro(giro), com base = [rx, ry, rz]; '
    + 'sem "arma": L = R * escala e origem = ancora + p; com "arma": L = R * (escala * k) * Pc e origem = ancora + p - L * pivo, com Pc do grupo arma_quadro para o eixo e o sentido dados; '
    + 'saida.origem = M * 0 e saida.colunas = as tres COLUNAS de L (cada uma [x, y, z]). '
    + 'arma_quadro: eixo_da_lamina = o eixo em que |ponta - base| e maior (empate: y, depois x, depois z); sentido = -1 se ponta < base nesse eixo, senao 1; '
    + 'pc = as tres LINHAS da matriz: y: identidade; x: Pc * q = [q_z, q_x, q_y]; z: Pc * q = [q_y, q_z, q_x]; com sentido -1, a segunda e a terceira linhas trocam de sinal (giro de 180 graus em volta de X); '
    + 'saida.pivo = base + (ponta - base) * pivo.',
  rigor: 'peca_tempo, curvas_repetir, gradiente e arma_quadro: iguais (somas, produtos e floor na ordem escrita). peca_transformacao: ate 1e-12 (seno e cosseno).',
  unidades: {
    'peca_tempo.acerto': 'fracao do clipe', 'peca_tempo.duracao_clipe': 's do clipe a 1x', 'peca_tempo.atraso_s': 's do clipe a 1x', 'peca_tempo.em': 'fracao do clipe',
    'peca_tempo.relogio': '"real_s" ou "fracao_clipe"', 'peca_tempo.duracao_peca': 'no relogio da peca: s de tempo real, ou fracao do clipe', 'peca_tempo.velocidade_do_golpe': 'fator maior que 0',
    'peca_tempo.t': 's do clipe', 'peca_tempo.saida.disparo_s': 's do clipe', 'peca_tempo.saida.u': 'no relogio da peca', 'peca_tempo.saida.fim_s': 's do clipe',
    'curvas_repetir.chaves': '[t, v, forma?] como no grupo curvas; u na mesma unidade de t',
    'gradiente.chaves': '[t, "#rrggbb", forma?]', 'gradiente.saida.rgb': '[r, g, b], cada um de 0 a 1',
    'peca_transformacao.ancora': '[x, y, z] em m do jogo, eixos da composicao (+X frente do heroi, +Y alto, +Z direita)', 'peca_transformacao.raio': 'm do jogo', 'peca_transformacao.altura': 'm do jogo',
    'peca_transformacao.angulo': 'graus (0 = frente, positivo vai para a direita)', 'peca_transformacao.base': '[rx, ry, rz] em graus', 'peca_transformacao.giro': 'graus', 'peca_transformacao.escala': 'fator',
    'peca_transformacao.arma.k': 'm do jogo por unidade da malha da arma', 'peca_transformacao.arma.pivo': '[x, y, z] no espaco da malha da arma',
    'arma_quadro.base': '[x, y, z] no espaco da malha da arma', 'arma_quadro.ponta': 'idem', 'arma_quadro.pivo': 'fracao da lamina, 0 (base) a 1 (ponta)', 'arma_quadro.saida.pivo': '[x, y, z] no espaco da malha da arma',
  },
  fontes: ['Tools/Bancada/pagina/peca.js', 'Tools/Bancada/pagina/curvas.js', 'Tools/Bancada/pagina/tempo.js'],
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
  peca_tempo: pecaTempo, curvas_repetir: curvasRepetir, gradiente: gradienteCasos, peca_transformacao: pecaTransformacao, arma_quadro: armaQuadro,
  contrato_f2_e3: contratoF3,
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
  `; formato 1.2: ${curvas.length} curvas, ${clarao.length} instantes de clarão, ${corVivaCasos.length} cores vivas` +
  `; formato 1.3: ${pecaTempo.length} instantes de peça, ${curvasRepetir.length} curvas com laço, ${gradienteCasos.length} gradientes, ${pecaTransformacao.length} transformações, ${armaQuadro.length} quadros da arma`);
