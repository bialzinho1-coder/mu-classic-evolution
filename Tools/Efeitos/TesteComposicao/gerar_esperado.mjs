// Gera esperado.json: os números fixos que o teste em C# (Program.cs, nesta pasta) confere contra
// Client/Scripts/Effects/Composicao/CompositionMath.cs. Quem faz as contas aqui é o JavaScript da bancada, lido direto de
// Tools/Bancada/pagina (rajada.js, rastro.js, alvo.js, esperado.js): este roteiro só escolhe as entradas. Só leitura lá.
//
// Mudou a conta na bancada (ou as entradas aqui)? A partir da raiz do repositório:
//     node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs              regrava esperado.json
//     node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs conferir     só confere se o arquivo está em dia (sai 0 ou 1)
// Depois rode o teste em C# (o comando está no cabeçalho de TesteComposicao.csproj). O arquivo não leva data: gerar de
// novo sem mudar nada dá o mesmo arquivo, byte a byte.

import { readFileSync, writeFileSync, existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import * as J from '../../Bancada/pagina/rajada.js';
import * as R from '../../Bancada/pagina/rastro.js';
import * as A from '../../Bancada/pagina/alvo.js';
import { instanteDoQuadro } from '../../Bancada/pagina/esperado.js';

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
  `${instantes.length} grades, ${fita.length} fitas, ${superficie.length} pontos e ${contato.length} lâminas contra o alvo, ${quadros.length} quadros`);
