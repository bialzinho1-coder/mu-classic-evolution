// Bancada de Animação: a PEÇA (F2-E3, formato 1.3), em JavaScript puro (navegador e Node). Só conta e diagnóstico: sem
// tela, sem three.js. Uma peça é uma malha que gira sobre si, orbita um centro, muda de escala e apaga por curvas. Há dois
// tipos de fonte: uma malha do CATÁLOGO (perfis/catalogo_pecas.json: as que o Vfx.cs do jogo já fabrica) e a CÓPIA DA ARMA
// equipada (direita ou esquerda). Nada aqui cria o efeito de habilidade nenhuma: é ferramenta.
//
// A PEÇA TEM UM RELÓGIO SÓ (o campo "tempo" da peça); todas as curvas dela usam esse relógio:
//   "real_s"        u = (t − disparo) ÷ v   s de tempo real desde o disparo (não anda com o golpe), como o clarão
//   "fracao_clipe"  u = (t − disparo) ÷ T   fração do clipe desde o disparo (anda com o golpe: o giro acompanha o corpo)
// com t e disparo em s do clipe, v = a velocidade do golpe e T = a duração do clipe a 1×.
//   viva  = 0 ≤ u ≤ duracao
//   fim   = disparo + duracao × v ("real_s")   ou   disparo + duracao × T ("fracao_clipe"), em s do clipe
//
// A TRANSFORMAÇÃO (m do jogo, eixos da composição: +X frente do herói, +Y alto, +Z direita), de um ponto q da malha:
//   θ = angulo(u), r = raio(u), h = altura(u), s = escala(u), γ = giro(u)                (graus; radianos = graus × π ÷ 180)
//   p    = [r·cos θ, h, r·sin θ]                 a posição na órbita (ângulo 0 = frente; positivo vai para a direita)
//   R_o  = Ry(−θ)                                leva o +X da peça para a direção radial (com raio 0 é o rumo da peça)
//   R_b  = Ry(ry)·Rx(rx)·Rz(rz)                  a "base" [rx, ry, rz], ordem YXZ
//   R_g  = R_eixo(γ)                             o giro em volta do eixo_do_giro da peça, depois da base
//   catálogo:  M·q = A + p + R_o·R_b·R_g·(s·q)
//   arma:      M·q = A + p + R_o·R_b·R_g·(s·k·Pc·(q − pivô))
// A = a âncora (no instante t com "seguir"; no instante do disparo sem). Só o PONTO da âncora entra: a orientação da peça
// usa sempre os eixos do herói, nunca o giro do osso. Pc = o quadro canônico da arma (a lâmina vira o +Y da peça) e k = o
// tamanho da arma no mundo do herói (escalaDaArma). O adaptador do jogo repete as contas em CompositionMath.cs e o teste
// em C# confere pelos grupos "peca_tempo", "curvas_repetir", "gradiente", "peca_transformacao" e "arma_quadro" de
// Tools/Efeitos/TesteComposicao/esperado.json. Rigor: somas, produtos e floor iguais; o que usa seno e cosseno, até 1e-12.

import { curvaEm, gradiente, periodo, RELOGIOS } from './curvas.js';
import { conferirVelocidade, paraReal, paraClipe, velocidadeDe, textoDaVelocidade } from './tempo.js';
import { posicao, ESCALA } from './ancoras.js';
import { poseEm, PASSO, LIMITES_EFEITO } from './rastro.js';
import { instante, alvoLigado } from './rajada.js';
import { mul } from './glb.js';
import { ALTURAS } from './alvo.js';
import { desconhecidoNaTrilha, entradaDoCatalogo, PECA_SEM_CAMPO, CURVAS_DA_PECA, materialDaPeca } from './composicao.js';

// ==== as contas puras (só números) =========================================================================================
export const RAD = Math.PI / 180;
/** As três rotações do contrato (matrizes 3×3 em linhas), ângulo em radianos. */
export const Ry = (a) => { const c = Math.cos(a), s = Math.sin(a); return [[c, 0, s], [0, 1, 0], [-s, 0, c]]; };
export const Rx = (a) => { const c = Math.cos(a), s = Math.sin(a); return [[1, 0, 0], [0, c, -s], [0, s, c]]; };
export const Rz = (a) => { const c = Math.cos(a), s = Math.sin(a); return [[c, -s, 0], [s, c, 0], [0, 0, 1]]; };
/** Produto de duas matrizes 3×3 (linhas) e de uma matriz por um vetor. */
export const mm = (A, B) => A.map((l) => [0, 1, 2].map((c) => l[0] * B[0][c] + l[1] * B[1][c] + l[2] * B[2][c]));
export const mv = (A, q) => A.map((l) => l[0] * q[0] + l[1] * q[1] + l[2] * q[2]);
/** R_base = Ry(ry)·Rx(rx)·Rz(rz), com [rx, ry, rz] em graus (ordem YXZ). */
export const rotBase = ([rx, ry, rz]) => mm(mm(Ry(ry * RAD), Rx(rx * RAD)), Rz(rz * RAD));
/** R_giro: a rotação de "graus" em volta do eixo "x", "y" ou "z" da peça. */
export const rotGiro = (eixo, graus) => (eixo === 'x' ? Rx : eixo === 'z' ? Rz : Ry)(graus * RAD);

/** O tempo da peça em t (s do clipe): (t − disparo) ÷ v no relógio "real_s"; (t − disparo) ÷ T no "fracao_clipe". */
export const tempoDaPeca = ({ t, disparo, relogio, velocidade, duracaoClipe }) => (relogio === 'fracao_clipe' ? (t - disparo) / duracaoClipe : paraReal(t - disparo, conferirVelocidade(velocidade)));
/** Viva em u? 0 ≤ u ≤ duracao (as duas pontas contam). */
export const viva = (u, duracao) => u >= 0 && u <= duracao;
/** O s do clipe em que a peça acaba: disparo + duracao × v ("real_s") ou disparo + duracao × T ("fracao_clipe"). */
export const fimDaPeca = ({ disparo, relogio, duracao, velocidade, duracaoClipe }) => disparo + (relogio === 'fracao_clipe' ? duracao * duracaoClipe : paraClipe(duracao, conferirVelocidade(velocidade)));
/**
 * Tudo de uma vez, só com números (o caso do grupo "peca_tempo" do esperado.json do adaptador):
 * { acerto, duracao_clipe, atraso_s | em, relogio, duracao_peca, velocidade_do_golpe, t } → { disparo_s, u, viva, fim_s }.
 * O disparo é a regra do clarão: em × T, ou acerto × T + atraso_s.
 */
export function pecaTempo({ acerto, duracao_clipe: T, atraso_s, em, relogio, duracao_peca, velocidade_do_golpe = 1, t }) {
  const disparo = em === undefined || em === null ? acerto * T + atraso_s : em * T;
  const u = tempoDaPeca({ t, disparo, relogio, velocidade: velocidade_do_golpe, duracaoClipe: T });
  return { disparo_s: disparo, u, viva: viva(u, duracao_peca), fim_s: fimDaPeca({ disparo, relogio, duracao: duracao_peca, velocidade: velocidade_do_golpe, duracaoClipe: T }) };
}

/**
 * O quadro canônico da arma (contrato, conta 8): { eixo_da_lamina: "x"|"y"|"z", sentido: 1|−1, pc (as três LINHAS da
 * matriz), pivo: [x, y, z] }. O eixo é aquele em que a ponta mais se afasta da base (no empate, Y, depois X, depois Z: a
 * ordem do WeaponTrail.BladeAxis). Pc é a permutação cíclica que leva o eixo da lâmina para o +Y da peça conservando a
 * mão direita: Y = identidade; X: Pc·q = [q_z, q_x, q_y]; Z: Pc·q = [q_y, q_z, q_x]. Com a ponta no sentido negativo do
 * eixo, depois da permutação vem um giro de 180° em volta de X' ([x, −y, −z]): a ponta fica em +Y'.
 * pivô = base + (ponta − base) × pivo, no espaço da malha da arma.
 */
export function quadroDaArma(base, ponta, pivo = 0) {
  const d = [0, 1, 2].map((k) => Math.abs(ponta[k] - base[k]));
  const e = d[1] >= d[0] && d[1] >= d[2] ? 1 : d[0] >= d[2] ? 0 : 2;
  const sentido = ponta[e] - base[e] < 0 ? -1 : 1;
  const P = e === 1 ? [[1, 0, 0], [0, 1, 0], [0, 0, 1]] : e === 0 ? [[0, 0, 1], [1, 0, 0], [0, 1, 0]] : [[0, 1, 0], [0, 0, 1], [1, 0, 0]];
  const pc = sentido === 1 ? P : [P[0], P[1].map((x) => -x), P[2].map((x) => -x)];
  return { eixo_da_lamina: 'xyz'[e], sentido, pc, pivo: [0, 1, 2].map((k) => base[k] + (ponta[k] - base[k]) * pivo) };
}
/** Pc a partir do eixo e do sentido (o que o grupo "peca_transformacao" traz em "arma"). */
export const pcDe = (eixo, sentido) => quadroDaArma([0, 0, 0], [0, 1, 2].map((k) => ('xyz'[k] === eixo ? sentido : 0))).pc;

/**
 * A transformação num instante, com os valores das curvas já avaliados (o caso do grupo "peca_transformacao"):
 * { ancora: [x, y, z], raio, altura, angulo, base: [rx, ry, rz], eixo_do_giro, giro, escala, arma?: { k, eixo_da_lamina,
 * sentido, pivo: [x, y, z] } } → { origem: M·0, colunas: as três COLUNAS da parte linear de M (com a escala) }.
 * M·q = origem + L·q, com L = R_o·R_b·R_g·s (catálogo) ou R_o·R_b·R_g·(s·k)·Pc (arma); na arma a origem desconta o pivô.
 */
export function transformacao({ ancora, raio, altura, angulo, base, eixo_do_giro, giro, escala, arma }) {
  const th = angulo * RAD;
  const p = [raio * Math.cos(th), altura, raio * Math.sin(th)];
  const R = mm(mm(Ry(-th), rotBase(base)), rotGiro(eixo_do_giro, giro));
  const f = arma ? escala * arma.k : escala;
  const Rs = R.map((l) => l.map((x) => x * f));
  const L = arma ? mm(Rs, pcDe(arma.eixo_da_lamina, arma.sentido)) : Rs;
  const fora = arma ? mv(L, arma.pivo) : [0, 0, 0];
  return { origem: [0, 1, 2].map((k) => ancora[k] + p[k] - fora[k]), colunas: [0, 1, 2].map((c) => [L[0][c], L[1][c], L[2][c]]) };
}
/** M·q a partir de { origem, colunas }. */
export const aplicar = (M, q) => [0, 1, 2].map((k) => M.origem[k] + M.colunas[0][k] * q[0] + M.colunas[1][k] * q[1] + M.colunas[2][k] * q[2]);

// ==== a esfera nominal de cada malha do catálogo (medidas nominais; para "atravessa o herói" e "passa na câmera") ========
/**
 * A esfera que contém a malha nominal da entrada do catálogo, no espaço da malha: { centro: [x, y, z], raio } em m.
 * par: { nome do parâmetro: valor }. É a medida nominal (a bancada não afirma que é a malha do jogo).
 */
export function esferaNominal(nome, par) {
  const meio = (L, w) => ({ centro: [L / 2, 0, 0], raio: Math.hypot(L / 2, w / 2) });
  switch (nome) {
    case 'esfera': return { centro: [0, 0, 0], raio: par.raio };
    case 'anel': case 'arco': return { centro: [0, 0, 0], raio: par.raio + par.largura / 2 };
    case 'faixa': return { centro: [0, par.altura / 2, 0], raio: Math.hypot(par.raio, par.altura / 2) };
    case 'meia_lua': return { centro: [0, 0, 0], raio: par.raio };
    case 'lanca': case 'lamina': case 'risco_chao': return meio(par.comprimento, par.largura);
    default: return null;
  }
}

// ==== geometria do herói e da câmera (para as medidas) =====================================================================
/**
 * A câmera do jogo nos eixos da composição, com o herói no rumo de base da bancada (olhando para o +Z do mundo): o braço
 * de Game.cs (6,5/√2; 7,5; 6,5/√2) a partir do ponto 1 m acima do herói. No mundo da bancada a câmera fica em
 * (6,5/√2; 8,5; 6,5/√2); nos eixos do herói (+X frente = +Z do mundo, +Z direita = −X do mundo) isso é o vetor abaixo.
 * No jogo a câmera não gira com o herói: a medida vale para este rumo (testes/validar_f2e3.mjs confere contra o app.js).
 */
export const CAMERA_DO_JOGO = [6.5 / Math.SQRT2, 8.5, -6.5 / Math.SQRT2];
/** O peito do herói: a fração do peito do alvo de treino (alvo.js ALTURAS.peito) na altura do cilindro do herói. */
export const peitoDoHeroi = () => [0, ALTURAS.peito * LIMITES_EFEITO.heroi_altura, 0];
/** O trecho a→b entra no cilindro em pé na origem (raio r, do chão até a altura h)? Conta exata (sem amostrar). */
export function trechoNoCilindro(a, b, r, h) {
  let lo = 0, hi = 1;
  const dy = b[1] - a[1];
  if (dy === 0) { if (a[1] < 0 || a[1] > h) return false; } else {
    const t0 = (0 - a[1]) / dy, t1 = (h - a[1]) / dy;
    lo = Math.max(lo, Math.min(t0, t1)); hi = Math.min(hi, Math.max(t0, t1));
    if (lo > hi) return false;
  }
  const dx = b[0] - a[0], dz = b[2] - a[2], q = dx * dx + dz * dz;
  let t = q === 0 ? lo : -(a[0] * dx + a[2] * dz) / q;
  t = Math.max(lo, Math.min(hi, t));
  return Math.hypot(a[0] + dx * t, a[2] + dz * t) <= r;
}
/** A esfera (centro c, raio R) toca o cilindro em pé na origem (raio r, altura h)? */
export const esferaNoCilindro = (c, R, r, h) => Math.hypot(Math.max(0, Math.hypot(c[0], c[2]) - r), Math.max(0, -c[1], c[1] - h)) <= R;
/** A esfera (centro c, raio R) corta o trecho a→b? (distância do centro ao trecho ≤ R) */
export function esferaNoTrecho(c, R, a, b) {
  const d = [0, 1, 2].map((k) => b[k] - a[k]), q = d[0] * d[0] + d[1] * d[1] + d[2] * d[2];
  const t = q === 0 ? 0 : Math.max(0, Math.min(1, ((c[0] - a[0]) * d[0] + (c[1] - a[1]) * d[1] + (c[2] - a[2]) * d[2]) / q));
  return Math.hypot(c[0] - a[0] - d[0] * t, c[1] - a[1] - d[1] * t, c[2] - a[2] - d[2] * t) <= R;
}
/** A diferença de ângulo levada para (−180, 180] (para desenrolar um ângulo amostrado na grade). */
export const voltaCurta = (d) => { const x = ((d % 360) + 360) % 360; return x > 180 ? x - 360 : x; };
/** O que falta para d ser múltiplo de 360 (0 = é múltiplo), em graus de 0 a 180. */
export const foraDeVolta = (d) => Math.abs(voltaCurta(d));

// ==== na composição montada (contexto de rastro.js) ========================================================================
/** As peças ligadas do arquivo (desenhadas ou não) e as que esta bancada desenha (sem nada desconhecido ou reservado). */
export const pecasDoArquivo = (comp) => comp.trilhas.filter((t) => t.bloco === 'peca' && t.ligado);
export const pecasLigadas = (comp) => pecasDoArquivo(comp).filter((t) => !desconhecidoNaTrilha(t));
/** O relógio da peça ("real_s" sem o campo) e o material (o padrão da entrada do catálogo; "proprio" na arma). */
export const relogioDa = (tr) => tr.tempo ?? PECA_SEM_CAMPO.tempo;
/** Os parâmetros da malha do catálogo: os padrões da entrada, trocados pelos que o arquivo traz. */
export function parametrosDa(tr) {
  const e = entradaDoCatalogo(tr.fonte.catalogo);
  if (!e) return null;
  return Object.fromEntries(e.parametros.map((p) => [p.nome, tr.fonte.parametros?.[p.nome]?.valor ?? p.padrao]));
}
/** Os campos de curva (e o gradiente) da peça que estão no arquivo: [[campo, { tempo?, chaves, repetir? }]]. */
export const curvasDa = (tr) => [...Object.keys(CURVAS_DA_PECA), 'cor'].filter((k) => tr[k]?.valor).map((k) => [k, tr[k].valor]);
/** O valor da curva "campo" em u; sem o campo, o padrão do formato (CURVAS_DA_PECA). */
export const valorDa = (tr, campo, u) => { const cv = tr[campo]?.valor; return cv ? curvaEm(cv.chaves, u, cv.repetir === true) : CURVAS_DA_PECA[campo]; };

/**
 * O tamanho da arma no mundo do herói: { k, colunas: [3 comprimentos], diferenca }. k = a média dos comprimentos das três
 * colunas do giro global do nó da arma (mão × pegada), já em m do jogo por unidade da malha (inclui o 1,8 do herói e a
 * pegada). diferenca = maior − menor coluna (0 = escala uniforme; pegada torta aparece aqui). Medido uma vez, na pose do
 * instante dado (o esqueleto do herói não anima escala).
 */
export function escalaDaArma(ctx, w, s = 0) {
  const M = mul(poseEm(ctx, s)[ctx.sk.index[w.mao + 'Hand']], w.pegada);
  const colunas = [0, 1, 2].map((c) => Math.hypot(M[c], M[4 + c], M[8 + c]) * ESCALA);
  return { k: (colunas[0] + colunas[1] + colunas[2]) / 3, colunas, diferenca: Math.max(...colunas) - Math.min(...colunas) };
}

const pontoDaAncora = (ctx, comp, a, s) => { const r = posicao(a, ctx.sk, poseEm(ctx, s), ctx.armas, comp.alvo); return r.p ? { p: r.p.map((x) => x * ESCALA) } : r; };
/**
 * O que a peça precisa para ser calculada em qualquer instante: { s (disparo, s do clipe), relogio, duracao, fim,
 * velocidade, T, seguir, ancora, A0 (o ponto da âncora no disparo, m do jogo), material, catalogo?: { entrada, par,
 * esfera }, arma?: { lado, k, colunas, diferenca, eixo_da_lamina, sentido, pivo, base, ponta } } ou { erro } (com s
 * quando o disparo existe). erro = a peça NÃO APARECE: fonte que não resolve, âncora que não resolve, relógio de curva
 * diferente do da peça. O disparo fora do clipe é conferido por quem chama (não impede a conta).
 */
export function prepararPeca(ctx, comp, tr) {
  const dv = desconhecidoNaTrilha(tr);
  if (dv) return { erro: dv };
  const T = ctx.duracao, s = instante(comp, tr, T);
  if (s === null) return { erro: `o evento ${tr.quando.evento} não existe` };
  const relogio = relogioDa(tr), velocidade = velocidadeDe(ctx);
  const outro = curvasDa(tr).find(([, cv]) => 'tempo' in cv && cv.tempo !== relogio);
  if (outro) return { s, erro: `a curva "${outro[0]}" usa o relógio "${outro[1].tempo}" e a peça usa "${relogio}" (a peça tem um relógio só)` };
  const a = comp.ancoras.find((x) => x.id === tr.onde.ancora);
  if (!a) return { s, erro: 'âncora que não existe' };
  if (a.tipo === 'alvo' && comp.alvo?.tipo === 'boneco' && !alvoLigado(comp)) return { s, erro: `a âncora ${a.id} está no alvo: pede o alvo ligado` };
  const A0 = pontoDaAncora(ctx, comp, a, s);
  if (!A0.p) return { s, erro: A0.erro };
  const duracao = tr.duracao.valor;
  const base = { s, relogio, duracao, velocidade, T, seguir: tr.onde.seguir?.valor === true, ancora: a, A0: A0.p, material: materialDaPeca(tr),
    fim: fimDaPeca({ disparo: s, relogio, duracao, velocidade, duracaoClipe: T }) };
  if ('arma' in tr.fonte) {
    const lado = tr.fonte.arma, w = ctx.armas?.[lado];
    if (!w) return { s, erro: `não há arma na mão ${lado} para copiar` };
    const q = quadroDaArma(w.eixo.base, w.eixo.ponta, tr.fonte.pivo?.valor ?? PECA_SEM_CAMPO.pivo);
    return { ...base, arma: { lado, ...escalaDaArma(ctx, w, s), eixo_da_lamina: q.eixo_da_lamina, sentido: q.sentido, pivo: q.pivo, base: w.eixo.base, ponta: w.eixo.ponta } };
  }
  const entrada = entradaDoCatalogo(tr.fonte.catalogo), par = parametrosDa(tr);
  if (!entrada) return { s, erro: `"${tr.fonte.catalogo}" não está no catálogo de peças` };
  return { ...base, catalogo: { entrada, par, esfera: esferaNominal(entrada.nome, par) } };
}

/**
 * A peça no instante t (s do clipe): { visivel, u, origem, colunas, opacidade, revelar?, tint?, ponta?, pivo, esfera:
 * { centro, raio }, lamina?: { base, ponta } } (m do jogo, eixos da composição); null se a peça não aparece.
 *   visivel   0 ≤ u ≤ duracao
 *   tint      [r, g, b, 1]: a cor do gradiente × forca (não existe com material "proprio", nem "revelar")
 *   ponta     só na cópia da arma: M × a ponta da lâmina (espaço da malha da arma)
 *   pivo      M·pivô na arma; a origem no catálogo
 *   esfera    a esfera nominal levada por M (na arma: a esfera que tem a lâmina por diâmetro)
 */
export function pecaEm(ctx, comp, tr, prep, t) {
  if (!prep || prep.erro) return null;
  const u = tempoDaPeca({ t, disparo: prep.s, relogio: prep.relogio, velocidade: prep.velocidade, duracaoClipe: prep.T });
  let A = prep.A0;
  if (prep.seguir) { const r = pontoDaAncora(ctx, comp, prep.ancora, t); if (r.p) A = r.p; }
  const escala = valorDa(tr, 'escala', u);
  const M = transformacao({ ancora: A, raio: valorDa(tr, 'raio', u), altura: valorDa(tr, 'altura', u), angulo: valorDa(tr, 'angulo', u),
    base: tr.base?.valor ?? PECA_SEM_CAMPO.base, eixo_do_giro: tr.eixo_do_giro?.valor ?? PECA_SEM_CAMPO.eixo_do_giro, giro: valorDa(tr, 'giro', u), escala,
    arma: prep.arma ? { k: prep.arma.k, eixo_da_lamina: prep.arma.eixo_da_lamina, sentido: prep.arma.sentido, pivo: prep.arma.pivo } : undefined });
  const out = { visivel: viva(u, prep.duracao), u, origem: M.origem, colunas: M.colunas, opacidade: valorDa(tr, 'opacidade', u) };
  if (prep.material !== 'proprio') {
    const cor = tr.cor?.valor, rgb = cor ? gradiente(cor.chaves, u, cor.repetir === true) : [1, 1, 1], f = valorDa(tr, 'forca', u);
    out.revelar = valorDa(tr, 'revelar', u);
    out.tint = [rgb[0] * f, rgb[1] * f, rgb[2] * f, 1];
  }
  if (prep.arma) {
    const b = aplicar(M, prep.arma.base), p = aplicar(M, prep.arma.ponta);
    out.ponta = p; out.pivo = aplicar(M, prep.arma.pivo); out.lamina = { base: b, ponta: p };
    out.esfera = { centro: [0, 1, 2].map((k) => (b[k] + p[k]) / 2), raio: Math.hypot(p[0] - b[0], p[1] - b[1], p[2] - b[2]) / 2 };
  } else {
    out.pivo = M.origem;
    out.esfera = { centro: aplicar(M, prep.catalogo.esfera.centro), raio: prep.catalogo.esfera.raio * Math.abs(escala) };
  }
  return out;
}

// ==== diagnóstico ==========================================================================================================
const num = (x, d = 2) => x.toFixed(d).replace('.', ',');
const pequeno = (x, d = 2) => (x !== 0 && Math.abs(x) < 0.5 * 10 ** -d ? x.toExponential(1).replace('.', ',') : num(x, d));
const ANGULOS = ['angulo', 'giro'];
/**
 * As curvas com "repetir" que dão salto no laço: [{ campo, salto }]. Salto = último valor − primeiro; nos ângulos (angulo e
 * giro) só conta o que falta para um múltiplo de 360; no gradiente, a maior diferença de canal entre a última e a primeira cor.
 */
export function saltosNoLaco(tr) {
  const out = [];
  for (const [campo, cv] of curvasDa(tr)) {
    if (cv.repetir !== true || cv.chaves.length < 2) continue;
    const a = cv.chaves[0][1], b = cv.chaves[cv.chaves.length - 1][1];
    let salto;
    if (campo === 'cor') { const ca = gradiente(cv.chaves, cv.chaves[0][0]), cb = gradiente(cv.chaves, cv.chaves[cv.chaves.length - 1][0]); salto = Math.max(...[0, 1, 2].map((k) => Math.abs(cb[k] - ca[k]))); }
    else salto = ANGULOS.includes(campo) ? foraDeVolta(b - a) : Math.abs(b - a);
    if (salto > 1e-9) out.push({ campo, salto, periodo: periodo(cv.chaves) });
  }
  return out;
}
/**
 * Avisos das peças: [{ sev, tipo, trilha, texto, valor }]. Não aparece (vermelho: é o contrato); sobra depois do clipe;
 * atravessa o herói; salto no laço. O resto é informação. med (opcional): recebe as medidas cruas (efeitos_registro.js).
 * A grade é a do rastro (PASSO = 1/120 s do clipe), da vida da peça dentro do clipe. Os limites do texto são os de
 * LIMITES_EFEITO (peca_sobra_max, peca_atravessa_max, peca_salto_max; cilindro do herói heroi_raio × heroi_altura); o
 * teste validar_f2e0.mjs (parte C) amarra cada um ao número do perfil perfis/efeito_ataque_fisico.json.
 */
export function diagnosticarPecas(ctx, comp, med = null) {
  const out = [], L = LIMITES_EFEITO, T = ctx.duracao, golpeV = velocidadeDe(ctx);
  const poe = (metrica, valor, evidencia) => { if (med) med.push({ metrica, valor, evidencia, velocidade: golpeV }); };
  const ev = (s, extra) => ({ quadro: null, pct: s === null || s === undefined ? null : (s / T) * 100, s: s ?? null, ...extra });
  const peito = peitoDoHeroi();
  for (const tr of pecasDoArquivo(comp)) {
    const quem = `Peça ${tr.id}`, d = prepararPeca(ctx, comp, tr);
    const foraDoClipe = !d.erro && (d.s < 0 || d.s > T);
    poe('peca.aparece', d.erro || foraDoClipe ? 1 : 0, ev(d.s, { trilha: tr.id, ...(d.erro ? { erro: d.erro } : foraDoClipe ? { erro: 'dispara fora do clipe' } : {}) }));
    if (d.erro) { out.push({ sev: 2, tipo: 'peca_erro', trilha: tr.id, texto: `${quem}: não aparece (${d.erro}).` }); continue; }
    if (foraDoClipe) out.push({ sev: 2, tipo: 'peca_fora', trilha: tr.id, valor: d.s, texto: `${quem}: aparece fora do clipe (${num(d.s, 3)} s; o clipe tem ${num(T, 3)} s).` });
    const sobra = Math.max(0, d.fim - T);
    poe('peca.sobra', sobra, ev(d.s, { trilha: tr.id, fim_s: d.fim, duracao: d.duracao, relogio: d.relogio }));
    if (sobra > L.peca_sobra_max) out.push({ sev: 1, tipo: 'peca_sobra', trilha: tr.id, valor: sobra,
      texto: `${quem}: ainda está na tela quando o clipe acaba (sobram ${pequeno(sobra, 3)} s do clipe${golpeV === 1 ? '' : `, com o golpe a ${textoDaVelocidade(golpeV)}`}); o próximo golpe começaria com ela.` });
    // a grade: de PASSO em PASSO (s do clipe) dentro da vida que cabe no clipe, com as duas pontas
    const a = Math.max(0, d.s), b = Math.min(T, d.fim), grade = [];
    if (b >= a) { grade.push(a); for (let k = Math.ceil(a / PASSO); k * PASSO < b - 1e-9; k++) if (k * PASSO > a + 1e-9) grade.push(k * PASSO); if (b > a) grade.push(b); }
    let dentro = 0, naCamera = 0, vMax = 0, sMax = null, voltas = 0, giros = 0, antes = null;
    for (const s of grade) {
      const q = pecaEm(ctx, comp, tr, d, s);
      const toca = q.lamina ? trechoNoCilindro(q.lamina.base, q.lamina.ponta, L.heroi_raio, L.heroi_altura) : esferaNoCilindro(q.esfera.centro, q.esfera.raio, L.heroi_raio, L.heroi_altura);
      if (toca) dentro++;
      if (esferaNoTrecho(q.esfera.centro, q.esfera.raio, CAMERA_DO_JOGO, peito)) naCamera++;
      const ponto = q.ponta ?? q.pivo, th = valorDa(tr, 'angulo', q.u), g = valorDa(tr, 'giro', q.u);
      if (antes) {
        const dt = paraReal(s - antes.s, golpeV), vel = dt > 0 ? Math.hypot(ponto[0] - antes.ponto[0], ponto[1] - antes.ponto[1], ponto[2] - antes.ponto[2]) / dt : 0;
        if (vel > vMax) { vMax = vel; sMax = s; }
        voltas += voltaCurta(th - antes.th); giros += voltaCurta(g - antes.g);
      }
      antes = { s, ponto, th, g };
    }
    const n = grade.length, fr = n ? dentro / n : 0, frCam = n ? naCamera / n : 0;
    poe('peca.atravessa_heroi', fr, ev(d.s, { trilha: tr.id, amostras: n, dentro, raio_m: L.heroi_raio, altura_m: L.heroi_altura, o_que: d.arma ? 'a lâmina da cópia (base a ponta)' : 'a esfera nominal da peça' }));
    if (fr > L.peca_atravessa_max) out.push({ sev: 1, tipo: 'peca_atravessa', trilha: tr.id, valor: fr,
      texto: `${quem}: ${d.arma ? 'a lâmina da cópia' : 'a esfera nominal da peça'} entra no corpo do herói em ${num(fr * 100, 0)}% da vida (cilindro de ${num(L.heroi_raio)} m de raio e ${num(L.heroi_altura, 1)} m de altura).${d.arma ? '' : ' Medida aproximada: a esfera nominal cobre o miolo vazio e erra para mais em anel, arco e faixa centrados no herói.'}` });
    const saltos = saltosNoLaco(tr);
    poe('peca.salto_no_laco', saltos.length, ev(d.s, { trilha: tr.id, curvas: saltos }));
    if (saltos.length > L.peca_salto_max) out.push({ sev: 1, tipo: 'peca_salto', trilha: tr.id, valor: saltos.length,
      texto: `${quem}: ${saltos.map((x) => `a curva "${x.campo}" repete e dá um salto de ${pequeno(x.salto)} a cada volta do laço`).join('; ')} (o último valor tem de bater com o primeiro; nos ângulos, a menos de voltas inteiras).` });
    poe('peca.velocidade_ponta_max', vMax, ev(sMax, { trilha: tr.id, ponto: d.arma ? 'a ponta da lâmina da cópia' : 'o pivô da peça', amostras: n }));
    poe('peca.voltas', voltas / 360, ev(d.s, { trilha: tr.id, graus: voltas, amostras: n }));
    poe('peca.giro_voltas', giros / 360, ev(d.s, { trilha: tr.id, graus: giros, eixo: tr.eixo_do_giro?.valor ?? PECA_SEM_CAMPO.eixo_do_giro, amostras: n }));
    poe('peca.passa_na_camera', frCam, ev(d.s, { trilha: tr.id, amostras: n, na_frente: naCamera, camera: CAMERA_DO_JOGO, peito }));
    if (d.arma) poe('peca.escala_arma', d.arma.k, ev(d.s, { trilha: tr.id, lado: d.arma.lado, colunas: d.arma.colunas, diferenca: d.arma.diferenca }));
    out.push({ sev: 0, tipo: 'peca_info', trilha: tr.id, valor: { disparo_s: d.s, fim_s: d.fim, voltas: voltas / 360, giro_voltas: giros / 360 },
      texto: `${quem}: ${d.arma ? `cópia da arma da ${d.arma.lado}` : `"${d.catalogo.entrada.nome}" do catálogo`}, aparece em ${num((d.s / T) * 100, 1)}% do clipe e dura ${num(d.duracao)} ${d.relogio === 'fracao_clipe' ? 'do clipe (anda com o golpe)' : 's de tempo real'}; `
        + `${num(voltas / 360)} volta(s) em órbita e ${num(giros / 360)} sobre si; ponta a até ${num(vMax, 1)} m/s${golpeV === 1 ? '' : ` com o golpe a ${textoDaVelocidade(golpeV)}`}. ${prepSegue(d)}` });
  }
  return out;
}
const prepSegue = (d) => (d.seguir ? 'Segue a âncora (no jogo, com o herói andando ou girando, a diferença só aparece lá).' : 'Centro e eixos presos no instante do disparo.');
