// Bancada de Animação, F2-E3: o formato 1.3 da composição (bloco "peca", âncora "heroi", "repetir", relógio "fracao_clipe").
//
//   node Tools/Bancada/testes/validar_f2e3.mjs
//
// A. CONTAS PURAS, refeitas aqui à mão (números escritos) ou por uma CONTA À PARTE (outra fórmula), contra os módulos:
//      laço (curvas.js)        P = t_n − t_0; se u > t_n: k = floor((u − t_0) ÷ P), u' = u − k·P; senão u' = u
//      gradiente (curvas.js)   a curva em cada canal, canal = byte ÷ 255
//      relógio (peca.js)       u = (t − disparo) ÷ v ("real_s") ou ÷ T ("fracao_clipe"); viva = 0 ≤ u ≤ duracao;
//                              fim = disparo + duracao·v ou disparo + duracao·T
//      transformação (peca.js) M·q = A + [r·cos θ, h, r·sin θ] + Ry(−θ)·Ry(ry)·Rx(rx)·Rz(rz)·giro·(s·q); na cópia da arma
//                              (s·k·Pc·(q − pivô)). A conta à parte gira vetor por vetor (fórmula de Rodrigues), sem matriz.
//      geometria das medidas   trecho × cilindro, esfera × cilindro, esfera × trecho, a volta mais curta
//    e TODOS os casos dos cinco grupos novos do esperado.json do adaptador (Tools/Efeitos/TesteComposicao) batem com a
//    conta à parte.
// B. O CATÁLOGO contra o Vfx.cs (nomes, argumentos, ordem, lidos do .cs), o SUBSTITUTO da página contra as tabelas do
//    .cs e contra a esfera nominal, a câmera do jogo contra o app.js e o Game.cs.
// C. FORMATO: versão menor 3 só quando usa algo novo; teto de 16 trilhas; página e servidor com o mesmo veredito e a mesma
//    normalização; o que a bancada conserva sem desenhar; as seis composições gravadas e as seis exportadas regravam iguais.
// D. REGISTROS: classes certas e valores contra contas feitas aqui (voltas, sobra, velocidade da ponta, corpo, câmera).
// E. O ESPERADO para o Godot ("pecas" por quadro) e a COMPARAÇÃO (o que o nó tem), com as tolerâncias "proposta".
// F. A PÁGINA sem navegador: editor da peça (ida e volta), matriz do nó, peça padrão.
// Tudo em pasta temporária: as pastas de composições (a da bancada e a do jogo) são conferidas antes e depois.

import { readFileSync, existsSync, readdirSync, mkdtempSync, rmSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import os from 'node:os';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as C from '../pagina/composicao.js';
import * as Cv from '../pagina/curvas.js';
import * as Pe from '../pagina/peca.js';
import * as VP from '../pagina/vfx_pecas.js';
import * as Ed from '../pagina/editores.js';
import * as K8 from '../composicoes.mjs';
import * as EX from '../exportar.mjs';
import * as CG from '../pagina/comparar_godot.js';
import * as Rt from '../pagina/rastro.js';
import { CATALOGO } from '../pagina/catalogo.js';
import { posicao, ESCALA } from '../pagina/ancoras.js';
import { ALTURAS } from '../pagina/alvo.js';
import { CONTRATO, METRICAS_EFEITO } from '../pagina/efeitos_registro.js';
import { gerarPedido, TOLERANCIAS } from '../godot.mjs';

const AQUI = path.dirname(fileURLToPath(import.meta.url)), BANCADA = path.join(AQUI, '..'), RAIZ = path.join(BANCADA, '..', '..');
const CLI = path.join(BANCADA, 'cli.mjs');
let falhas = 0, oks = 0;
const confere = (nome, ok, det = '') => { console.log(`${ok ? 'OK    ' : 'FALHOU'} ${nome}${det ? ' — ' + det : ''}`); if (ok) oks++; else falhas++; };
const perto = (a, b, tol = 1e-12) => typeof a === 'number' && typeof b === 'number' && Math.abs(a - b) <= tol;
const pertoV = (a, b, tol = 1e-12) => Array.isArray(a) && Array.isArray(b) && a.length === b.length && a.every((x, i) => perto(x, b[i], tol));
const pertoM = (a, b, tol = 1e-12) => Array.isArray(a) && a.length === b.length && a.every((l, i) => pertoV(l, b[i], tol));
const igual = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const copia = (o) => JSON.parse(JSON.stringify(o));
const lanca = (f) => { try { f(); return null; } catch (e) { return e.message; } };
const sha = (p) => createHash('sha256').update(readFileSync(p)).digest('hex');
const foto = (d) => (existsSync(d) ? readdirSync(d, { withFileTypes: true }).filter((e) => e.isFile()).map((e) => e.name).sort().map((f) => `${f}:${sha(path.join(d, f))}`).join('|') : '(não existe)');
const cli = (...a) => spawnSync(process.execPath, [CLI, ...a], { encoding: 'utf8', timeout: 300000 });
const ler = (...p) => readFileSync(path.join(RAIZ, ...p), 'utf8');
const pyNormalizar = (c) => K8.py('print(json.dumps(K.normalizar(d["c"])))', { c });
const pyValidar = (c) => K8.py('print(json.dumps(K.validar(d["c"])))', { c });
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

const PASTA_BANCADA = path.join(BANCADA, 'composicoes'), PASTA_JOGO = L.COMPOSICOES_DO_JOGO;
const antes = { bancada: foto(PASTA_BANCADA), jogo: foto(PASTA_JOGO) };
const indice = L.lerIndice();
const tmp = mkdtempSync(path.join(os.tmpdir(), 'bancada-f2e3-'));

// ---- a CONTA À PARTE (nada daqui chama peca.js nem curvas.js) ---------------------------------------------------------------
/** gira o vetor v em volta do eixo x, y ou z (regra da mão direita), em graus: fórmula de Rodrigues */
const rod = (v, eixo, graus) => {
  const a = (graus * Math.PI) / 180, c = Math.cos(a), s = Math.sin(a), e = { x: [1, 0, 0], y: [0, 1, 0], z: [0, 0, 1] }[eixo];
  const cr = [e[1] * v[2] - e[2] * v[1], e[2] * v[0] - e[0] * v[2], e[0] * v[1] - e[1] * v[0]], d = e[0] * v[0] + e[1] * v[1] + e[2] * v[2];
  return v.map((x, i) => x * c + cr[i] * s + e[i] * d * (1 - c));
};
/** Pc·q escrito por extenso: Y identidade, X [q_z, q_x, q_y], Z [q_y, q_z, q_x]; sentido negativo nega a 2ª e a 3ª linha */
const pcAparte = (eixo, sentido, q) => {
  const p = eixo === 'y' ? [q[0], q[1], q[2]] : eixo === 'x' ? [q[2], q[0], q[1]] : [q[1], q[2], q[0]];
  return sentido > 0 ? p : [p[0], -p[1], -p[2]];
};
const transformacaoAparte = (e) => {
  const linear = (q) => {
    let v = e.arma ? pcAparte(e.arma.eixo_da_lamina, e.arma.sentido, q).map((x) => x * e.arma.k) : [...q];
    v = v.map((x) => x * e.escala);
    v = rod(v, e.eixo_do_giro, e.giro);                               // o giro sobre si
    v = rod(rod(rod(v, 'z', e.base[2]), 'x', e.base[0]), 'y', e.base[1]);   // base = Ry·Rx·Rz: primeiro Z, depois X, depois Y
    return rod(v, 'y', -e.angulo);                                    // a órbita: Ry(−θ)
  };
  const th = (e.angulo * Math.PI) / 180, p = [e.raio * Math.cos(th), e.altura, e.raio * Math.sin(th)];
  const piv = e.arma ? linear(e.arma.pivo) : [0, 0, 0];
  return { origem: [0, 1, 2].map((i) => e.ancora[i] + p[i] - piv[i]), colunas: [[1, 0, 0], [0, 1, 0], [0, 0, 1]].map(linear) };
};
const curvaAparte = (ch, u, repetir) => {
  const n = ch.length;
  if (repetir && n >= 2 && u > ch[n - 1][0]) { const P = ch[n - 1][0] - ch[0][0]; u -= Math.floor((u - ch[0][0]) / P) * P; }
  if (u <= ch[0][0]) return ch[0][1];
  if (u >= ch[n - 1][0]) return ch[n - 1][1];
  for (let i = 0; i + 1 < n; i++) if (u < ch[i + 1][0]) {
    const x = (u - ch[i][0]) / (ch[i + 1][0] - ch[i][0]), f = ch[i][2] === 'sai_cubica' ? 1 - (1 - x) * (1 - x) * (1 - x) : x;
    return ch[i][1] + (ch[i + 1][1] - ch[i][1]) * f;
  }
  return ch[n - 1][1];
};
const canal = (hex, i) => parseInt(hex.slice(1 + 2 * i, 3 + 2 * i), 16) / 255;
const gradienteAparte = (ch, u, repetir) => [0, 1, 2].map((i) => curvaAparte(ch.map((k) => (k.length === 3 ? [k[0], canal(k[1], i), k[2]] : [k[0], canal(k[1], i)])), u, repetir));
const tempoAparte = (e) => {
  const disparo = 'em' in e ? e.em * e.duracao_clipe : e.acerto * e.duracao_clipe + e.atraso_s;
  const u = (e.t - disparo) / (e.relogio === 'fracao_clipe' ? e.duracao_clipe : e.velocidade_do_golpe);
  return { disparo_s: disparo, u, viva: u >= 0 && u <= e.duracao_peca, fim_s: disparo + e.duracao_peca * (e.relogio === 'fracao_clipe' ? e.duracao_clipe : e.velocidade_do_golpe) };
};

try {
  // ==== A. contas puras =======================================================================================================
  console.log('== A. contas puras (números escritos à mão e conta à parte)');
  {
    // laço: chaves de 0,1 a 0,4 (P = 0,3), de 0 a 360
    const ch = [[0.1, 0], [0.4, 360]];
    confere('laço: u = 0,55 passa do fim: k = floor(0,45 ÷ 0,3) = 1, u\' = 0,25, valor 360 × 0,15 ÷ 0,3 = 180', perto(Cv.curvaEm(ch, 0.55, true), 180, 1e-9) && perto(Cv.uNoLaco(ch, 0.55), 0.25, 1e-12));
    confere('laço: u = 1,05: k = floor(0,95 ÷ 0,3) = 3, u\' = 0,15, valor 60', perto(Cv.curvaEm(ch, 1.05, true), 60, 1e-9));
    // a volta conta a partir da PRIMEIRA chave: chaves de 0,25 a 0,75 (P = 0,5), u = 1,125 → (1,125 − 0,25) ÷ 0,5 = 1,75 → k = 1,
    // u' = 0,625, valor 10 + 20 × 0,375 ÷ 0,5 = 25. Com floor(u ÷ P) = 2 daria u' = 0,125 (antes da primeira chave): 10.
    confere('laço com a primeira chave fora do zero: [[0,25, 10], [0,75, 30]] em u = 1,125 → u2 = 0,625 e valor 25 (a conta errada, floor(u ÷ P), daria 10)',
      Cv.uNoLaco([[0.25, 10], [0.75, 30]], 1.125) === 0.625 && Cv.curvaEm([[0.25, 10], [0.75, 30]], 1.125, true) === 25);
    confere('laço exatamente uma volta depois da primeira chave (u = t_0 + P = 0,75 é a última chave: vale 30); em u = 1,25 (t_0 + 2P) recomeça da primeira: 10',
      Cv.curvaEm([[0.25, 10], [0.75, 30]], 0.75, true) === 30 && Cv.curvaEm([[0.25, 10], [0.75, 30]], 1.25, true) === 10);
    confere('laço: exatamente na última chave (u = 0,4) ainda vale a última (360), não recomeça', Cv.curvaEm(ch, 0.4, true) === 360);
    confere('laço: antes da primeira chave (u = 0,05) vale a primeira; o laço só age depois do fim', Cv.curvaEm(ch, 0.05, true) === 0 && Cv.uNoLaco(ch, 0.05) === 0.05);
    confere('sem "repetir", depois do fim vale a última chave (360 em u = 0,55)', Cv.curvaEm(ch, 0.55, false) === 360 && Cv.curvaEm(ch, 0.55) === 360);
    confere('laço com trecho sai_cubica: [[0, 0, sai_cubica], [0,2, 10]] em u = 0,3: u\' = 0,1, x = 0,5, f = 1 − 0,125 = 0,875, valor 8,75',
      perto(Cv.curvaEm([[0, 0, 'sai_cubica'], [0.2, 10]], 0.3, true), 8.75, 1e-9) && Cv.curvaEm([[0, 0, 'sai_cubica'], [0.2, 10]], 0.3, false) === 10);
    confere('período: t da última − t da primeira (0,3); laço de período 0 (uma chave) lança', perto(Cv.periodo(ch), 0.3) && lanca(() => Cv.uNoLaco([[0.2, 1]], 5)) !== null);
    // gradiente
    confere('cor: "#ff8000" = [1, 128 ÷ 255, 0]', pertoV(Cv.canaisDoHex('#ff8000'), [1, 128 / 255, 0]));
    confere('gradiente: no meio de "#000000" a "#ff8000" (linear) = [0,5; 64 ÷ 255; 0]', pertoV(Cv.gradiente([[0, '#000000'], [1, '#ff8000']], 0.5), [0.5, 64 / 255, 0]));
    confere('gradiente com laço: [[0, #000000], [0,2, #ffffff]] em u = 0,25: u\' = 0,05, cada canal 0,25', pertoV(Cv.gradiente([[0, '#000000'], [0.2, '#ffffff']], 0.25, true), [0.25, 0.25, 0.25], 1e-9) &&
      pertoV(Cv.gradiente([[0, '#000000'], [0.2, '#ffffff']], 0.25, false), [1, 1, 1]));
    // relógio: acerto 0,32 × 0,8 s + 0,05 s = 0,306 s; t = 0,666 s (0,36 s depois)
    const base = { acerto: 0.32, duracao_clipe: 0.8, atraso_s: 0.05, duracao_peca: 0.3, t: 0.666 };
    const r18 = Pe.pecaTempo({ ...base, relogio: 'real_s', velocidade_do_golpe: 1.8 }), r085 = Pe.pecaTempo({ ...base, relogio: 'real_s', velocidade_do_golpe: 0.85 }), r1 = Pe.pecaTempo({ ...base, relogio: 'real_s', velocidade_do_golpe: 1 });
    confere('relógio real_s a 1,8×: disparo 0,306 s; u = 0,36 ÷ 1,8 = 0,2 (viva: ≤ 0,3); fim = 0,306 + 0,3 × 1,8 = 0,846 s do clipe',
      perto(r18.disparo_s, 0.306) && perto(r18.u, 0.2) && r18.viva === true && perto(r18.fim_s, 0.846));
    confere('relógio real_s a 0,85×: u = 0,36 ÷ 0,85 = 0,42353 (já passou de 0,3: não viva); fim = 0,306 + 0,255 = 0,561', perto(r085.u, 0.36 / 0.85) && r085.viva === false && perto(r085.fim_s, 0.561));
    confere('relógio real_s a 1×: u = 0,36 (não viva); fim = 0,606', perto(r1.u, 0.36) && r1.viva === false && perto(r1.fim_s, 0.606));
    const f = [0.85, 1, 1.8].map((v) => Pe.pecaTempo({ ...base, duracao_peca: 0.6, relogio: 'fracao_clipe', velocidade_do_golpe: v }));
    confere('relógio fracao_clipe: u = 0,36 ÷ 0,8 = 0,45 e fim = 0,306 + 0,6 × 0,8 = 0,786, IGUAIS a 0,85×, 1× e 1,8× (anda com o golpe)', f.every((x) => perto(x.u, 0.45) && x.viva === true && perto(x.fim_s, 0.786)));
    confere('disparo solto: "em" 0,25 num clipe de 0,8 s = 0,2 s; na borda u = duracao ainda é viva, um pouco depois não',
      perto(Pe.pecaTempo({ acerto: 0.9, duracao_clipe: 0.8, em: 0.25, relogio: 'real_s', duracao_peca: 0.3, velocidade_do_golpe: 1, t: 0.5 }).disparo_s, 0.2) && Pe.viva(0.3, 0.3) && !Pe.viva(0.3000001, 0.3) && !Pe.viva(-1e-9, 0.3) && Pe.viva(0, 0.3));
    // rotações (matriz em LINHAS)
    const q = Math.PI / 2;
    confere('Ry(90°)·[1, 0, 0] = [0, 0, −1]; Rx(90°)·[0, 1, 0] = [0, 0, 1]; Rz(90°)·[1, 0, 0] = [0, 1, 0]', pertoV(Pe.mv(Pe.Ry(q), [1, 0, 0]), [0, 0, -1]) && pertoV(Pe.mv(Pe.Rx(q), [0, 1, 0]), [0, 0, 1]) && pertoV(Pe.mv(Pe.Rz(q), [1, 0, 0]), [0, 1, 0]));
    confere('base [rx 90, ry 90, rz 0] = Ry·Rx·Rz: leva [0, 1, 0] a [1, 0, 0] (na ordem trocada, Rx·Ry, daria [0, 0, 1])', pertoV(Pe.mv(Pe.rotBase([90, 90, 0]), [0, 1, 0]), [1, 0, 0]));
    confere('base [0, 0, −90]: leva [0, 1, 0] a [1, 0, 0] (a lâmina canônica, +Y, aponta para a frente)', pertoV(Pe.mv(Pe.rotBase([0, 0, -90]), [0, 1, 0]), [1, 0, 0]));
    confere('giro de 90° no eixo x leva [0, 1, 0] a [0, 0, 1]; no eixo z leva [1, 0, 0] a [0, 1, 0]; no eixo y leva [1, 0, 0] a [0, 0, −1]',
      pertoV(Pe.mv(Pe.rotGiro('x', 90), [0, 1, 0]), [0, 0, 1]) && pertoV(Pe.mv(Pe.rotGiro('z', 90), [1, 0, 0]), [0, 1, 0]) && pertoV(Pe.mv(Pe.rotGiro('y', 90), [1, 0, 0]), [0, 0, -1]));
    // órbita
    const neutra = { ancora: [1, 2, 3], raio: 2, altura: 0.5, angulo: 90, base: [0, 0, 0], eixo_do_giro: 'y', giro: 0, escala: 1 };
    const M90 = Pe.transformacao(neutra);
    confere('órbita: âncora [1, 2, 3], raio 2, altura 0,5, ângulo 90° → origem [1, 2,5, 5] (ângulo positivo vai para a direita, +Z)', pertoV(M90.origem, [1, 2.5, 5]));
    confere('órbita: em 90° a frente da peça (+X da malha) aponta para fora, +Z; +Z da malha vira −X; +Y fica', pertoM(M90.colunas, [[0, 0, 1], [0, 1, 0], [-1, 0, 0]]));
    const M0 = Pe.transformacao({ ...neutra, ancora: [0, 0, 0], angulo: 0, giro: 90, escala: 2 });
    confere('ângulo 0, giro 90° em y, escala 2: origem [2, 0,5, 0]; +X da malha vira [0, 0, −2]; +Z vira [2, 0, 0]', pertoV(M0.origem, [2, 0.5, 0]) && pertoM(M0.colunas, [[0, 0, -2], [0, 2, 0], [2, 0, 0]]));
    // Pc e pivô
    const qa = (b, p, pv) => Pe.quadroDaArma(b, p, pv);
    const det = (m) => m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1]) - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0]) + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0]);
    const seis = [['x', 1, [1.2, 0.05, 0]], ['x', -1, [-1.2, 0.05, 0]], ['y', 1, [0, 0.9, 0.1]], ['y', -1, [0.1, -0.9, 0]], ['z', 1, [0, 0.1, 1]], ['z', -1, [0.02, 0, -1]]];
    confere('Pc: nas seis direções da lâmina (±X, ±Y, ±Z) acha o eixo de maior extensão e o sentido, leva a direção da lâmina a +Y e é uma rotação (determinante 1)',
      seis.every(([eixo, sent, d]) => { const r = qa([0, 0, 0], d, 0), i = 'xyz'.indexOf(eixo), un = [0, 0, 0]; un[i] = sent; return r.eixo_da_lamina === eixo && r.sentido === sent && pertoV(Pe.mv(r.pc, un), [0, 1, 0]) && perto(det(r.pc), 1); }));
    confere('Pc por extenso: X = [q_z, q_x, q_y]; Z = [q_y, q_z, q_x]; −X = [q_z, −q_x, −q_y]; Y = identidade',
      igual(qa([0, 0, 0], [1, 0, 0], 0).pc, [[0, 0, 1], [1, 0, 0], [0, 1, 0]]) && igual(qa([0, 0, 0], [0, 0, 1], 0).pc, [[0, 1, 0], [0, 0, 1], [1, 0, 0]]) &&
      igual(qa([0, 0, 0], [-1, 0, 0], 0).pc, [[0, 0, 1], [-1, 0, 0], [0, -1, 0]]) && igual(qa([0, 0, 0], [0, 1, 0], 0).pc, [[1, 0, 0], [0, 1, 0], [0, 0, 1]]));
    confere('pivô: base [0,1; 0; 0], ponta [1,3; 0,05; 0], fração 0,25 → [0,4; 0,0125; 0]; fração 0 = a base; 1 = a ponta',
      pertoV(qa([0.1, 0, 0], [1.3, 0.05, 0], 0.25).pivo, [0.4, 0.0125, 0]) && pertoV(qa([0.1, 0, 0], [1.3, 0.05, 0], 0).pivo, [0.1, 0, 0]) && pertoV(qa([0.1, 0, 0], [1.3, 0.05, 0], 1).pivo, [1.3, 0.05, 0]));
    // a cópia da arma: lâmina em +X, k 0,5, escala 2, pivô [0,2; 0; 0], raio 1 em ângulo 0
    const Ma = Pe.transformacao({ ancora: [0, 0, 0], raio: 1, altura: 0, angulo: 0, base: [0, 0, 0], eixo_do_giro: 'y', giro: 0, escala: 2, arma: { k: 0.5, eixo_da_lamina: 'x', sentido: 1, pivo: [0.2, 0, 0] } });
    confere('cópia da arma: o pivô cai exatamente no ponto da órbita ([1, 0, 0]) e a ponta [1,2; 0; 0] fica 1 m acima dele (2 × 0,5 × Pc leva a lâmina a +Y)',
      pertoV(Pe.aplicar(Ma, [0.2, 0, 0]), [1, 0, 0]) && pertoV(Pe.aplicar(Ma, [1.2, 0, 0]), [1, 1, 0]));
    const Mb = Pe.transformacao({ ancora: [0, 0, 0], raio: 1, altura: 0, angulo: 0, base: [0, 0, -90], eixo_do_giro: 'y', giro: 0, escala: 1, arma: { k: 1, eixo_da_lamina: 'x', sentido: 1, pivo: [0, 0, 0] } });
    confere('cópia com base [0, 0, −90]: a lâmina deita e aponta para fora da órbita (a ponta [1, 0, 0] da malha vai a [2, 0, 0])', pertoV(Pe.aplicar(Mb, [1, 0, 0]), [2, 0, 0]));
    // geometria das medidas
    confere('trecho × cilindro (raio 0,3, altura 1,8): atravessa a 1 m de altura; passa por cima a 2 m; passa ao lado a z = 1; fica curto antes de chegar',
      Pe.trechoNoCilindro([1, 1, 0], [-1, 1, 0], 0.3, 1.8) === true && Pe.trechoNoCilindro([1, 2, 0], [-1, 2, 0], 0.3, 1.8) === false &&
      Pe.trechoNoCilindro([1, 1, 1], [-1, 1, 1], 0.3, 1.8) === false && Pe.trechoNoCilindro([1, 1, 0], [0.5, 1, 0], 0.3, 1.8) === false && Pe.trechoNoCilindro([1, 1, 0], [0.29, 1, 0], 0.3, 1.8) === true);
    confere('trecho inclinado que entra pelo topo: de [0, 3, 0] a [0, 1, 0] entra; de [0, 3, 0] a [0, 1,9, 0] não', Pe.trechoNoCilindro([0, 3, 0], [0, 1, 0], 0.3, 1.8) === true && Pe.trechoNoCilindro([0, 3, 0], [0, 1.9, 0], 0.3, 1.8) === false);
    confere('esfera × cilindro: centro a 0,5 m do eixo (0,2 m da parede): raio 0,25 toca, 0,15 não; 0,2 m acima do topo: 0,25 toca, 0,15 não',
      Pe.esferaNoCilindro([0.5, 1, 0], 0.25, 0.3, 1.8) && !Pe.esferaNoCilindro([0.5, 1, 0], 0.15, 0.3, 1.8) && Pe.esferaNoCilindro([0, 2, 0], 0.25, 0.3, 1.8) && !Pe.esferaNoCilindro([0, 2, 0], 0.15, 0.3, 1.8));
    confere('esfera × trecho (raio 1 na origem): a 0,5 de distância corta; a 1,5 não; trecho que começa em x = 2 não; que começa em x = 0,5 sim',
      Pe.esferaNoTrecho([0, 0, 0], 1, [-2, 0.5, 0], [2, 0.5, 0]) && !Pe.esferaNoTrecho([0, 0, 0], 1, [-2, 1.5, 0], [2, 1.5, 0]) && !Pe.esferaNoTrecho([0, 0, 0], 1, [2, 0, 0], [3, 0, 0]) && Pe.esferaNoTrecho([0, 0, 0], 1, [0.5, 0, 0], [3, 0, 0]));
    confere('a volta mais curta: 370° → 10°; −190° → 170°; 720° → 0°; 180° fica 180°', perto(Pe.voltaCurta(370), 10) && perto(Pe.voltaCurta(-190), 170) && perto(Pe.voltaCurta(720), 0) && perto(Pe.voltaCurta(180), 180) && perto(Pe.foraDeVolta(350), 10));

    // o esperado.json do adaptador: os cinco grupos, caso a caso, contra a conta à parte
    const esp = JSON.parse(ler('Tools', 'Efeitos', 'TesteComposicao', 'esperado.json'));
    const chavesDe = (o) => Object.keys(o).sort().join(',');
    confere('esperado.json do adaptador: os cinco grupos novos existem, com a forma { entrada, saida } e as chaves da tabela do contrato',
      ['peca_tempo', 'curvas_repetir', 'gradiente', 'peca_transformacao', 'arma_quadro'].every((g) => Array.isArray(esp[g]) && esp[g].length >= 10 && esp[g].every((x) => chavesDe(x) === 'entrada,saida' && typeof x.entrada.nome === 'string')) &&
      esp.peca_tempo.every((x) => chavesDe(x.saida) === 'disparo_s,fim_s,u,viva' && ('em' in x.entrada) !== ('atraso_s' in x.entrada)) && esp.curvas_repetir.every((x) => chavesDe(x.entrada) === 'chaves,nome,u' && chavesDe(x.saida) === 'v') &&
      esp.gradiente.every((x) => chavesDe(x.entrada) === 'chaves,nome,repetir,u' && chavesDe(x.saida) === 'rgb') && esp.peca_transformacao.every((x) => chavesDe(x.saida) === 'colunas,origem') &&
      esp.arma_quadro.every((x) => chavesDe(x.entrada) === 'base,nome,pivo,ponta' && chavesDe(x.saida) === 'eixo_da_lamina,pc,pivo,sentido'),
      ['peca_tempo', 'curvas_repetir', 'gradiente', 'peca_transformacao', 'arma_quadro'].map((g) => `${g} ${esp[g]?.length}`).join(', '));
    const ruimT = esp.peca_tempo.filter((x) => { const a = tempoAparte(x.entrada); return !(perto(a.disparo_s, x.saida.disparo_s, 1e-12) && perto(a.u, x.saida.u, 1e-12) && a.viva === x.saida.viva && perto(a.fim_s, x.saida.fim_s, 1e-12)); });
    confere(`esperado.json: os ${esp.peca_tempo.length} casos de peca_tempo batem com a conta à parte (os dois relógios, com as três velocidades)`, ruimT.length === 0 &&
      ['real_s', 'fracao_clipe'].every((r) => [0.85, 1, 1.8].every((v) => esp.peca_tempo.some((x) => x.entrada.relogio === r && x.entrada.velocidade_do_golpe === v))), ruimT.map((x) => x.entrada.nome).join(' | '));
    const ruimC = esp.curvas_repetir.filter((x) => !perto(curvaAparte(x.entrada.chaves, x.entrada.u, true), x.saida.v, 1e-9));
    confere(`esperado.json: os ${esp.curvas_repetir.length} casos de curvas_repetir batem com a conta à parte (e algum passa do fim da curva)`, ruimC.length === 0 && esp.curvas_repetir.some((x) => x.entrada.u > x.entrada.chaves[x.entrada.chaves.length - 1][0]), ruimC.map((x) => x.entrada.nome).join(' | '));
    // a conta ERRADA de propósito (voltas contadas do zero, floor(u ÷ P)): o grupo tem de ter casos em que ela dá outro número
    const errada = (ch, u) => { const n = ch.length, P = ch[n - 1][0] - ch[0][0]; return curvaAparte(ch, u > ch[n - 1][0] ? u - Math.floor(u / P) * P : u, false); };
    const separam = esp.curvas_repetir.filter((x) => Math.abs(errada(x.entrada.chaves, x.entrada.u) - x.saida.v) > 1e-6);
    confere('esperado.json: curvas_repetir tem casos que separam floor((u − t_0) ÷ P) de floor(u ÷ P) (a conta errada dá outro valor), entre eles o exato [[0,25, 10], [0,75, 30]], u = 1,125 → 25',
      separam.length >= 2 && separam.some((x) => igual(x.entrada.chaves, [[0.25, 10], [0.75, 30]]) && x.entrada.u === 1.125 && x.saida.v === 25), `${separam.length} caso(s)`);
    const ruimG = esp.gradiente.filter((x) => !pertoV(gradienteAparte(x.entrada.chaves, x.entrada.u, x.entrada.repetir), x.saida.rgb, 1e-9));
    confere(`esperado.json: os ${esp.gradiente.length} casos de gradiente batem com a conta à parte (com e sem laço)`, ruimG.length === 0 && esp.gradiente.some((x) => x.entrada.repetir) && esp.gradiente.some((x) => !x.entrada.repetir), ruimG.map((x) => x.entrada.nome).join(' | '));
    const ruimM = esp.peca_transformacao.filter((x) => { const a = transformacaoAparte(x.entrada); return !(pertoV(a.origem, x.saida.origem, 1e-9) && pertoM(a.colunas, x.saida.colunas, 1e-9)); });
    confere(`esperado.json: os ${esp.peca_transformacao.length} casos de peca_transformacao batem com a conta à parte (Rodrigues, vetor por vetor), com peça do catálogo e cópia da arma nos três eixos`,
      ruimM.length === 0 && esp.peca_transformacao.some((x) => !x.entrada.arma) && ['x', 'y', 'z'].every((e) => esp.peca_transformacao.some((x) => x.entrada.arma?.eixo_da_lamina === e)) && esp.peca_transformacao.some((x) => x.entrada.arma?.sentido === -1), ruimM.map((x) => x.entrada.nome).join(' | '));
    const ruimQ = esp.arma_quadro.filter((x) => {
      // o eixo em que a ponta mais se afasta da base; no empate vale Y, depois X, depois Z (a ordem do WeaponTrail.BladeAxis)
      const e = x.entrada, d = [0, 1, 2].map((i) => e.ponta[i] - e.base[i]), i = [1, 0, 2].reduce((m, k) => (Math.abs(d[k]) > Math.abs(d[m]) ? k : m), 1), sent = d[i] >= 0 ? 1 : -1;
      const pc = [[1, 0, 0], [0, 1, 0], [0, 0, 1]].map((_, l) => [0, 1, 2].map((c) => { const u = [0, 0, 0]; u[c] = 1; return pcAparte('xyz'[i], sent, u)[l]; }));
      return !(x.saida.eixo_da_lamina === 'xyz'[i] && x.saida.sentido === sent && pertoM(x.saida.pc, pc) && pertoV(x.saida.pivo, [0, 1, 2].map((k) => e.base[k] + e.pivo * d[k]), 1e-12));
    });
    confere(`esperado.json: os ${esp.arma_quadro.length} casos de arma_quadro batem com a conta à parte (eixo de maior extensão, sentido, Pc por extenso, pivô)`, ruimQ.length === 0, ruimQ.map((x) => x.entrada.nome).join(' | '));
    const g = spawnSync(process.execPath, [path.join(RAIZ, 'Tools', 'Efeitos', 'TesteComposicao', 'gerar_esperado.mjs'), 'conferir'], { encoding: 'utf8', timeout: 300000 });
    confere('gerar_esperado.mjs conferir: o esperado.json do adaptador está em dia com a bancada', g.status === 0, (g.stdout || g.stderr || '').trim().split('\n').pop());
  }

  // ==== B. catálogo × Vfx.cs, substituto × esfera nominal, câmera ============================================================
  console.log('== B. catálogo de peças × Vfx.cs; substituto da página; câmera do jogo');
  {
    const vfx = ler('Client', 'Scripts', 'Effects', 'Vfx.cs');
    const assinatura = (nome) => (vfx.match(new RegExp(`public static Mesh ${nome}\\(([^)]*)\\)`)) || [])[1];
    confere('catálogo: 8 entradas com nome único, e cada uma aponta para uma fábrica "public static Mesh <Nome>(...)" que existe no Vfx.cs', CATALOGO.pecas.length === 8 && new Set(CATALOGO.pecas.map((p) => p.nome)).size === 8 &&
      CATALOGO.pecas.every((p) => assinatura(p.vfx) !== undefined), CATALOGO.pecas.filter((p) => assinatura(p.vfx) === undefined).map((p) => p.vfx).join(', '));
    const ruins = CATALOGO.pecas.filter((p) => {
      const args = assinatura(p.vfx).split(',').map((a) => a.trim()), medidas = args.filter((a) => a.startsWith('float ') && !a.includes('='));
      return !(p.assinatura === `Vfx.${p.vfx}(${assinatura(p.vfx)})` && medidas.length === p.parametros.length && p.parametros.every((x, i) => medidas[i] === `float ${x.vfx}`));
    });
    confere('catálogo: a assinatura escrita é a do .cs, e os parâmetros são os "float" sem padrão da fábrica, com o mesmo nome e na mesma ordem (segments fica de fora)', ruins.length === 0, ruins.map((p) => p.nome).join(', '));
    confere('catálogo: todo parâmetro tem faixa (maior_que 0, até 10 m ou 360 graus), padrão dentro da faixa e de onde veio', CATALOGO.pecas.every((p) => p.parametros.every((x) => x.maior_que === 0 && x.ate === (x.unidade === 'graus' ? 360 : 10) && x.padrao > 0 && x.padrao <= x.ate && typeof x.de_onde === 'string' && x.de_onde.length > 5)));
    const literais = CATALOGO.pecas.flatMap((p) => p.parametros.map((x) => x.de_onde.match(/Vfx\.\w+\([^)]*\)/)?.[0])).filter(Boolean);
    const jogo = ['Game.Skills.cs', 'Game.cs', 'Effects/Vfx.cs', 'Effects/SkillEffects.cs'].filter((f) => existsSync(path.join(RAIZ, 'Client', 'Scripts', f))).map((f) => ler('Client', 'Scripts', f)).join('\n') +
      readdirSync(path.join(RAIZ, 'Client', 'Scripts', 'Effects')).filter((f) => f.endsWith('.cs')).map((f) => ler('Client', 'Scripts', 'Effects', f)).join('\n') +
      readdirSync(path.join(RAIZ, 'Client', 'Scripts')).filter((f) => f.endsWith('.cs')).map((f) => ler('Client', 'Scripts', f)).join('\n');
    confere('catálogo: toda "chamada literal no jogo" citada como origem de um padrão existe de fato no código do cliente', literais.length > 0 && literais.every((l) => jogo.includes(l)), literais.filter((l) => !jogo.includes(l)).join(' | '));
    confere('catálogo: os materiais brilho, brilho_frente, sombra e proprio; Vfx.Glow e Vfx.Dark existem no .cs com os padrões escritos (edgeSoft 0.6, core 0.6, onTop; Dark com a cor no material)',
      igual(Object.keys(CATALOGO.materiais), C.MATERIAIS) && /public static ShaderMaterial Glow\(float edgeSoft = 0\.6f, float core = 0\.6f, float tipBoost = 0f, bool onTop = false\)/.test(vfx) && /public static ShaderMaterial Dark\(Color color, float edgeSoft = 0\.5f\)/.test(vfx));
    const sombra = ler('Client', 'Shaders', 'vfx_sombra.gdshader'), brilho = ler('Client', 'Shaders', 'vfx_brilho.gdshader');
    confere('catálogo: o que cada material aceita por instância é o que o shader declara (brilho: tint, fade, reveal; sombra: fade e reveal, SEM tint: ponto em aberto do contrato)',
      ['tint', 'fade', 'reveal'].every((u) => new RegExp(`instance uniform \\w+ ${u}\\b`).test(brilho)) && igual(CATALOGO.materiais.brilho.por_instancia, ['tint', 'fade', 'reveal']) &&
      !/instance uniform \w+ tint\b/.test(sombra) && /instance uniform \w+ fade\b/.test(sombra) && /instance uniform \w+ reveal\b/.test(sombra) && igual(CATALOGO.materiais.sombra.por_instancia, ['fade', 'reveal']));
    // o substituto × as tabelas do .cs (lidas do texto do .cs)
    const lista = (nome, bloco) => (bloco.match(new RegExp(`var ${nome} = new\\[\\] \\{([^}]*)\\}`)) || [])[1]?.split(',').map((x) => parseFloat(x));
    const corpo = (nome) => vfx.slice(vfx.indexOf(`public static Mesh ${nome}(`), vfx.indexOf('return st.Commit();', vfx.indexOf(`public static Mesh ${nome}(`)));
    const lance = corpo('Lance'), risco = corpo('GroundStreak'), blade = corpo('Blade'), cres = corpo('Crescent');
    confere('substituto: as tabelas da lança (onde, largura, alfa; altura 0,55 da largura) são as do Vfx.Lance',
      pertoV(VP.TABELAS.lanca.ao_longo, lista('along', lance), 1e-7) && pertoV(VP.TABELAS.lanca.largura, lista('w', lance), 1e-7) && pertoV(VP.TABELAS.lanca.alfa, lista('alpha', lance), 1e-7) && /new Vector3\(0, 0\.275f, 0\)/.test(lance) && VP.TABELAS.lanca.altura === 0.55);
    confere('substituto: as tabelas do risco no chão são as do Vfx.GroundStreak', pertoV(VP.TABELAS.risco_chao.ao_longo, lista('along', risco), 1e-7) && pertoV(VP.TABELAS.risco_chao.largura, lista('w', risco), 1e-7));
    const partes = [...blade.matchAll(/Part\(([^)]*)\);/g)].map((m) => m[1].split(',').map((x) => parseFloat(x)));
    confere('substituto: as quatro partes da lâmina (cabo, guarda, lâmina, ponta) são as do Vfx.Blade', partes.length === 4 && pertoM(VP.TABELAS.lamina, partes, 1e-7));
    confere('substituto: a largura da meia-lua é a do Vfx.Crescent (largura × sen(π·(0,92u + 0,04))^0,7 × (0,55 + 0,45u)); no meio do arco, com largura 0,3: 0,3 × 1 × 0,775 = 0,2325',
      /u \* 0\.92f \+ 0\.04f/.test(cres) && /0\.7f\) \* \(0\.55f \+ 0\.45f \* u\)/.test(cres) && perto(VP.larguraDaMeiaLua(0.3, 0.5), 0.2325, 1e-12) &&
      // a um quarto do arco: 0,3 × sen(π × 0,27)^0,7 × 0,6625 = 0,162516 (sem o expoente daria 0,149085)
      perto(VP.larguraDaMeiaLua(0.3, 0.25), 0.3 * Math.sin(Math.PI * 0.27) ** 0.7 * 0.6625, 1e-12) && perto(VP.larguraDaMeiaLua(0.3, 0.25), 0.162516, 1e-6) && /0\.25f \+ 0\.75f \* u0/.test(cres) && /h0 \* 0\.08f/.test(cres));
    const padraoSeg = (nome) => Number((assinatura(nome).match(/int segments = (\d+)/) || [])[1]);
    confere('substituto: as fatias são os padrões das fábricas (Ring 64, Band 24, Arc 24, Crescent 28; esfera 12 × 6 como o SphereMesh de Vfx.Sphere)',
      VP.FATIAS.anel === padraoSeg('Ring') && VP.FATIAS.faixa === padraoSeg('Band') && VP.FATIAS.arco === padraoSeg('Arc') && VP.FATIAS.meia_lua === padraoSeg('Crescent') && /RadialSegments = 12, Rings = 6/.test(vfx) && VP.FATIAS.esfera.volta === 12 && VP.FATIAS.esfera.aneis === 6);
    const padroes = (p) => Object.fromEntries(p.parametros.map((x) => [x.nome, x.padrao]));
    const variante = (p) => Object.fromEntries(p.parametros.map((x, i) => [x.nome, x.unidade === 'graus' ? 275 : x.padrao * (1.7 + i)]));
    const vertices = (s) => Array.from({ length: s.p.length / 3 }, (_, i) => [s.p[3 * i], s.p[3 * i + 1], s.p[3 * i + 2]]);
    const medidas = CATALOGO.pecas.flatMap((p) => [padroes(p), variante(p)].map((par) => {
      const s = VP.substituto(p.nome, par), e = Pe.esferaNominal(p.nome, par), ds = vertices(s).map((v) => dist(v, e.centro));
      return { nome: p.nome, n: ds.length, max: Math.max(...ds), raio: e.raio, tri: s.p.length % 9 === 0 && s.alfa.length === ds.length && s.v.length === ds.length };
    }));
    confere('substituto × esfera nominal: nas 8 malhas (com os padrões e com outras medidas) nenhum vértice sai da esfera, e o mais distante chega a pelo menos 80% do raio (a esfera contém a malha sem ser folgada demais; a da lâmina é a mais folgada: a guarda larga fica perto do cabo)',
      medidas.length === 16 && medidas.every((m) => m.tri && m.max <= m.raio + 1e-9 && m.max >= m.raio * 0.8), medidas.filter((m) => !(m.max <= m.raio + 1e-9 && m.max >= m.raio * 0.8)).map((m) => `${m.nome} ${m.max.toFixed(4)}/${m.raio.toFixed(4)}`).join(' | '));
    const nv = (nome) => VP.substituto(nome, padroes(CATALOGO.pecas.find((p) => p.nome === nome))).p.length / 3;
    confere('substituto: a quantidade de vértices é a da fábrica (6 por quadrado: anel 64 × 6, faixa e arco 24 × 6, meia-lua 28 × 6, lança 4 trechos × 4 faces × 6, lâmina 4 × 6, risco 4 × 6)',
      nv('anel') === 384 && nv('faixa') === 144 && nv('arco') === 144 && nv('meia_lua') === 168 && nv('lanca') === 96 && nv('lamina') === 24 && nv('risco_chao') === 24);
    const anel = vertices(VP.substituto('anel', { raio: 0.5, largura: 0.14 })), faixa = VP.substituto('faixa', { raio: 0.95, altura: 0.2, graus: 200 }), fv = vertices(faixa);
    confere('substituto do anel (0,5; 0,14): deitado em y = 0, todos os vértices a 0,43 ou 0,57 do centro', anel.every((v) => v[1] === 0 && (perto(Math.hypot(v[0], v[2]), 0.43, 1e-12) || perto(Math.hypot(v[0], v[2]), 0.57, 1e-12))));
    confere('substituto da faixa (0,95; 0,2; 200°): em pé (y de 0 a 0,2), no raio 0,95, do ângulo 0 (+X, alfa 1) até 200° no sentido de +Z (alfa 0)',
      fv.every((v) => (v[1] === 0 || perto(v[1], 0.2)) && perto(Math.hypot(v[0], v[2]), 0.95, 1e-12)) && pertoV(fv[0], [0.95, 0, 0]) && faixa.alfa[0] === 1 && perto(Math.min(...faixa.alfa), 0) &&
      fv.some((v) => perto(v[0], 0.95 * Math.cos((200 * Math.PI) / 180), 1e-9) && perto(v[2], 0.95 * Math.sin((200 * Math.PI) / 180), 1e-9)) && fv[2][2] > 0);
    confere('substituto: nome fora do catálogo devolve null (nada é desenhado)', VP.substituto('cometa', {}) === null && Pe.esferaNominal('cometa', {}) === null);
    // a câmera do jogo nos eixos da composição
    const app = ler('Tools', 'Bancada', 'pagina', 'app.js'), game = ler('Client', 'Scripts', 'Game.cs');
    const arm = app.match(/const ARM = new THREE\.Vector3\(([\d.]+) \/ Math\.SQRT2, ([\d.]+), ([\d.]+) \/ Math\.SQRT2\);/), alvo = app.match(/CAM_JOGO = \{[^}]*alvo: ([\d.]+) \}/), giro = app.match(/giro\.rotation\.y = -Math\.PI \/ 2;/);
    const off = game.match(/CameraOffset = new\(([\d.]+)f \/ Mathf\.Sqrt2, ([\d.]+)f, ([\d.]+)f \/ Mathf\.Sqrt2\)/);
    // no mundo da bancada a câmera fica no braço + o alvo (em Y); o herói é girado −90° em Y: local = (z do mundo, y, −x do mundo)
    const mundo = arm && alvo ? [Number(arm[1]) / Math.SQRT2, Number(arm[2]) + Number(alvo[1]), Number(arm[3]) / Math.SQRT2] : null;
    confere('câmera: CAMERA_DO_JOGO = a posição da câmera do app.js (braço + alvo) levada aos eixos do herói (girado −90° em Y: [z, y, −x]), e é o CameraOffset do Game.cs',
      !!(arm && alvo && giro && off) && pertoV(Pe.CAMERA_DO_JOGO, [mundo[2], mundo[1], -mundo[0]], 1e-12) && pertoV(mundo, [Number(off[1]) / Math.SQRT2, Number(off[2]), Number(off[3]) / Math.SQRT2], 1e-12),
      JSON.stringify(Pe.CAMERA_DO_JOGO));
    confere('peito do herói: 0,72 × 1,8 m = 1,296 m acima do chão, no eixo do herói', pertoV(Pe.peitoDoHeroi(), [0, 1.296, 0], 1e-12) && ALTURAS.peito === 0.72 && Rt.LIMITES_EFEITO.heroi_altura === 1.8);
  }

  // ==== C. formato ============================================================================================================
  console.log('== C. formato 1.3: versão menor, teto de trilhas, conservados, página × servidor');
  const base = K8.lerComposicao('AttackDual_903_903');
  const V = (valor, origem = 'proposta') => ({ valor, origem });
  const HEROI = { id: 'heroi', tipo: 'heroi' };
  const pecaCat = (extra = {}) => ({ id: 'peca_anel', bloco: 'peca', ligado: true, no_jogo_hoje: false, fonte: { catalogo: 'anel', parametros: { raio: V(0.6) } }, quando: { evento: 'acerto', atraso_s: V(0) },
    duracao: V(0.3), onde: { ancora: 'heroi' }, altura: V({ chaves: [[0, 0.05]] }), escala: V({ chaves: [[0, 0.4, 'sai_cubica'], [0.3, 1.6]] }), opacidade: V({ chaves: [[0, 1], [0.3, 0]] }),
    cor: V({ chaves: [[0, '#ffffff'], [0.3, '#4099ff']] }), forca: V({ chaves: [[0, 1.5], [0.3, 0.5]] }), ...extra });
  const pecaArma = (extra = {}) => ({ id: 'peca_arma', bloco: 'peca', ligado: true, no_jogo_hoje: false, fonte: { arma: 'direita', pivo: V(0) }, quando: { em: V(0.15) }, duracao: V(0.6), tempo: 'fracao_clipe',
    onde: { ancora: 'heroi' }, raio: V({ chaves: [[0, 0.6]] }), altura: V({ chaves: [[0, 1.0]] }), angulo: V({ tempo: 'fracao_clipe', chaves: [[0, 0], [0.3, 360]], repetir: true }), base: V([0, 0, -90]),
    eixo_do_giro: V('y'), giro: V({ chaves: [[0, 0], [0.15, 360]], repetir: true }), opacidade: V({ chaves: [[0, 0], [0.05, 1], [0.55, 1], [0.6, 0]] }), ...extra });
  /** a composição de teste: a de sempre + a âncora do herói + as peças dadas (nunca gravada fora da pasta temporária) */
  const com = (pecas, nome = 'Teste_Peca_Orbita', de = base) => { const c = copia(de); delete c.revisao; c.nome = nome; c.ancoras.push(copia(HEROI)); c.trilhas.push(...pecas.map(copia)); return c; };
  const orbita = com([pecaCat(), pecaArma()]);
  {
    const consts = K8.py('print(json.dumps({"vm": K.VERSAO_MENOR, "trilhas": K.MAX["trilhas"], "blocos": list(K.BLOCOS), "tipos": list(K.TIPOS_ANCORA), "relogios": list(K.RELOGIOS), "materiais": list(K.MATERIAIS), "eixos": list(K.EIXOS), "nomes": list(K.NOMES_DO_CATALOGO), "faixa": K.FAIXA_V13, "campos": K.CAMPOS["peca"], "unidades": K.UNIDADES_PECA}))', {});
    // (a F2-E5 levou a versão menor a 4, com material_parametros na peça: validar_f2e5.mjs; aqui basta ler a 3, e os dois lados iguais)
    confere('página e servidor leem a versão menor 3 (hoje vão até a 4: F2-E5), com teto de 16 trilhas, o bloco "peca" e a âncora "heroi"', C.VERSAO_MENOR >= 3 && consts.vm === C.VERSAO_MENOR && C.MAX.trilhas === 16 && consts.trilhas === 16 && C.BLOCOS.includes('peca') && igual(consts.blocos, C.BLOCOS) && C.TIPOS_ANCORA.includes('heroi') && igual(consts.tipos, C.TIPOS_ANCORA));
    confere('página e servidor: os mesmos relógios, materiais, eixos, nomes do catálogo (lidos do mesmo arquivo), faixas, ordem dos campos da peça e textos das unidades',
      igual(consts.relogios, Cv.RELOGIOS) && igual(consts.materiais, C.MATERIAIS) && igual(consts.eixos, C.EIXOS) && igual(consts.nomes, C.NOMES_DO_CATALOGO) && igual(consts.nomes, CATALOGO.pecas.map((p) => p.nome)) &&
      igual(consts.faixa, copia(C.FAIXA_V13)) && igual(consts.campos, C.CAMPOS.peca) && igual(consts.unidades, C.UNIDADES_PECA));
    confere('a composição de teste (anel do catálogo + cópia da arma em órbita) é válida na página e no servidor, sem aviso de formato', C.validar(orbita).length === 0 && pyValidar(orbita).length === 0 && C.avisosDoFormato(C.normalizar(orbita)).length === 0, [...C.validar(orbita), ...C.avisosDoFormato(C.normalizar(orbita))].join(' | '));
    const n = C.normalizar(orbita);
    confere('normalizar: versao_menor 3, as unidades da peça entram (depois das de sempre) e página e servidor dão o MESMO texto', n.versao_menor === 3 && igual(Object.keys(n.unidades).slice(-2), ['peca', 'relogio_da_peca']) && JSON.stringify(pyNormalizar(orbita)) === JSON.stringify(n) && igual(C.normalizar(n), n));
    // ARQUIVO COMPLETO SOZINHO: o jogo não lê o catálogo; a peça gravada traz todos os parâmetros e o material
    const magra = pecaCat({ fonte: { catalogo: 'anel' } }), nm = C.normalizar(com([magra])).trilhas.at(-1), anel = CATALOGO.pecas.find((p) => p.nome === 'anel');
    confere('completa sozinha: peça do catálogo sem parâmetros nem material é válida, e normalizar escreve TODOS os parâmetros da entrada (padrão do catálogo, origem "proposta", na ordem da fábrica) e o material padrão ("proposta")',
      C.validar(com([magra])).length === 0 && pyValidar(com([magra])).length === 0 && !('material' in magra) && igual(Object.keys(nm.fonte.parametros), ['raio', 'largura']) && igual(anel.parametros.map((x) => x.nome), ['raio', 'largura']) &&
      igual(nm.fonte.parametros, { raio: { valor: anel.parametros[0].padrao, origem: 'proposta' }, largura: { valor: anel.parametros[1].padrao, origem: 'proposta' } }) && igual(nm.material, { valor: anel.material_padrao, origem: 'proposta' }) && anel.material_padrao === 'brilho');
    confere('completa sozinha: o que o arquivo já diz fica (raio 0,6 "manual", material sombra "manual"); só entra o que falta (largura); a ordem dos campos é a do formato',
      (() => { const x = C.normalizar(com([pecaCat({ fonte: { catalogo: 'anel', parametros: { raio: V(0.6, 'manual') } }, material: V('sombra', 'manual') })])).trilhas.at(-1);
        return igual(x.fonte.parametros.raio, V(0.6, 'manual')) && igual(x.fonte.parametros.largura, V(anel.parametros[1].padrao)) && igual(x.material, V('sombra', 'manual')) && igual(Object.keys(x), C.CAMPOS.peca.filter((k) => k in x)) && igual(Object.keys(x.fonte), ['catalogo', 'parametros']); })());
    confere('completa sozinha: a cópia da arma ganha material "proprio" ("proposta"); a peça de nome fora do catálogo fica como veio (nada a completar)',
      igual(C.normalizar(com([pecaArma()])).trilhas.at(-1).material, V('proprio')) && (() => { const x = C.normalizar(com([pecaCat({ fonte: { catalogo: 'cometa' } })])).trilhas.at(-1); return !('material' in x) && !('parametros' in x.fonte); })());
    const todas = com(CATALOGO.pecas.map((p, i) => pecaCat({ id: `p_${p.nome}`, fonte: { catalogo: p.nome } })).concat([pecaArma()]));
    confere('completa sozinha: nas 8 entradas do catálogo e na cópia, página e servidor escrevem o MESMO arquivo, e normalizar de novo não muda nada',
      C.validar(todas).length === 0 && JSON.stringify(pyNormalizar(todas)) === JSON.stringify(C.normalizar(todas)) && igual(C.normalizar(C.normalizar(todas)), C.normalizar(todas)) &&
      C.normalizar(todas).trilhas.filter((x) => x.bloco === 'peca').every((x) => 'material' in x && ('arma' in x.fonte || igual(Object.keys(x.fonte.parametros), C.entradaDoCatalogo(x.fonte.catalogo).parametros.map((y) => y.nome)))));
    confere('normalizar: os campos da peça saem na ordem do formato, qualquer que seja a ordem em que foram escritos', (() => { const t = pecaArma(), inv = Object.fromEntries(Object.entries(t).reverse()); const x = C.normalizar(com([inv])).trilhas.at(-1); return igual(Object.keys(x), C.CAMPOS.peca.filter((k) => k in t || k === 'material')) && igual(x, C.normalizar(com([t])).trilhas.at(-1)); })());
    // só o que usa algo novo passa a 3
    const so = (f) => { const c = copia(base); delete c.revisao; f(c); return c; };
    const clarao = (energia) => (c) => { c.ancoras.push({ id: 'alvo_peito_2', tipo: 'alvo', ponto: 'peito' }); c.trilhas.push({ ...C.claraoPadrao('clarao', 'alvo_peito_2'), energia: V(energia) }); };
    const usos = [
      ['a âncora "heroi" sozinha', so((c) => { c.ancoras.push(copia(HEROI)); }), 3],
      ['um bloco "peca"', com([pecaCat()]), 3],
      ['"repetir" na curva de um clarão', so(clarao({ chaves: [[0, 1], [0.2, 0]], repetir: true })), 3],
      ['o relógio "fracao_clipe" na curva de um clarão', so(clarao({ tempo: 'fracao_clipe', chaves: [[0, 1], [0.2, 0]] })), 3],
      ['um clarão comum (1.2)', so(clarao({ tempo: 'real_s', chaves: [[0, 1], [0.2, 0]] })), 2],
      ['nada novo', so(() => {}), base.versao_menor],
    ];
    for (const [nome, c, vm] of usos) {
      const a = C.normalizar(c), b = pyNormalizar(c);
      confere(`versão menor: ${nome} → ${vm} (página e servidor iguais; usaV13 ${vm === 3})`, C.validar(c).length === 0 && a.versao_menor === vm && JSON.stringify(a) === JSON.stringify(b) && C.usaV13(a) === (vm === 3), `página ${a.versao_menor}, servidor ${b.versao_menor}; ${C.validar(c)[0] || ''}`);
    }
    // as seis gravadas e as seis exportadas: regravam iguais e ficam na versão que tinham
    // (as provas de ferramenta, "Prova_*.json", são da 1.3 de propósito e têm o teste delas: a da F2-E4 está em validar_f2e4.mjs)
    const arquivos = [PASTA_BANCADA, PASTA_JOGO].flatMap((d) => readdirSync(d).filter((f) => f.endsWith('.json') && !f.startsWith('Prova_')).map((f) => path.join(d, f)));
    const mudou = arquivos.filter((f) => { const t = readFileSync(f, 'utf8'), o = JSON.parse(t), semOrigem = copia(o); return !(igual(C.normalizar(o), semOrigem) && igual(pyNormalizar(o), semOrigem) && C.validar(o).length === 0 && !C.usaV13(o) && o.versao_menor < 3); });
    confere(`as ${arquivos.length} composições de ataque gravadas e exportadas: válidas, nenhuma usa a 1.3, e normalizar (página e servidor) devolve exatamente o que está no arquivo (a versão menor não sobe)`, arquivos.length === 12 && mudou.length === 0, mudou.map((f) => path.basename(f)).join(', '));
    // teto de trilhas
    const muitas = (k) => com(Array.from({ length: k }, (_, i) => pecaCat({ id: `p${i}` })));
    confere('teto de trilhas: 16 aceita, 17 recusa, na página e no servidor (a composição de teste tem 4 + as peças)', base.trilhas.length === 4 && C.validar(muitas(12)).length === 0 && pyValidar(muitas(12)).length === 0 && C.validar(muitas(13)).length > 0 && pyValidar(muitas(13)).length > 0);
    // conservados: válidos, com aviso, não desenhados, e "não aparece" no registro
    const g0 = L.golpe(indice, { clipe: base.clipe, direita: base.armas.direita, esquerda: base.armas.esquerda });
    const conservados = [
      ['nome fora do catálogo', pecaCat({ fonte: { catalogo: 'cometa' } }), /catálogo/],
      ['fonte de forma desconhecida', pecaCat({ fonte: { malha: 'x' } }), /fonte/],
      ['relógio desconhecido', pecaCat({ tempo: 'batida' }), /relógio/],
      ['eixo do giro desconhecido', pecaCat({ eixo_do_giro: V('w') }), /eixo/],
      ['material desconhecido', pecaCat({ material: V('vidro') }), /material/],
      ['forma de trecho desconhecida', pecaCat({ altura: V({ chaves: [[0, 0, 'mola'], [0.3, 1]] }) }), /mola/],
      ['"onde" sem âncora', pecaCat({ onde: { contato: 'direita' } }), /onde/],
      ['esconder_original true (reservado)', pecaArma({ esconder_original: V(true) }), /esconder_original/],
    ];
    for (const [nome, p, re] of conservados) {
      const c = com([p]), n2 = C.normalizar(c), tr = n2.trilhas.at(-1), med = [];
      Pe.diagnosticarPecas(g0.ctx, n2, med);
      const ap = med.find((m) => m.metrica === 'peca.aparece');
      confere(`conservado: ${nome} → válido nos dois lados, aviso de formato, não desenhado, e peca.aparece = 1 (com o motivo)`, C.validar(c).length === 0 && pyValidar(c).length === 0 && C.avisosDoFormato(n2).some((a) => re.test(a)) && !C.trilhaConhecida(tr) &&
        igual(tr, C.normalizar(n2).trilhas.at(-1)) && JSON.stringify(pyNormalizar(c)) === JSON.stringify(n2) && Pe.pecasLigadas(n2).length === 0 && ap?.valor === 1 && re.test(ap.evidencia.erro) && med.length === 1, C.avisosDoFormato(n2).join(' | '));
    }
    confere('esconder_original false não muda nada: a peça é desenhada e sem aviso', (() => { const n2 = C.normalizar(com([pecaArma({ esconder_original: V(false) })])); return C.trilhaConhecida(n2.trilhas.at(-1)) && C.avisosDoFormato(n2).length === 0; })());
    confere('"revelar" com o material da arma (proprio): aceito e conservado, com aviso de que não tem efeito; a peça continua desenhada', (() => { const c = com([pecaArma({ revelar: V({ chaves: [[0, 0], [0.5, 1]] }) })]), n2 = C.normalizar(c); return C.validar(c).length === 0 && pyValidar(c).length === 0 && C.avisosDoFormato(n2).some((a) => /revelar/.test(a)) && C.trilhaConhecida(n2.trilhas.at(-1)); })());
    confere('campo desconhecido dentro da peça, da fonte e de uma curva: conservado, com aviso', (() => { const p = pecaCat({ brilho_extra: 3 }); p.fonte.de_onde = 'x'; p.escala.valor.suave = true; const n2 = C.normalizar(com([p])), t = n2.trilhas.at(-1); return C.validar(n2).length === 0 && C.avisosDoFormato(n2).length >= 3 && t.brilho_extra === 3 && t.fonte.de_onde === 'x' && t.escala.valor.suave === true && igual(pyNormalizar(com([p])), n2); })());
    // erros de formato (mesmo veredito nos dois lados; a lista comprida está em casos_composicao.json)
    const recusas = [
      ['curva com relógio diferente do da peça', pecaCat({ altura: V({ tempo: 'fracao_clipe', chaves: [[0, 0.05]] }) })],
      ['cor com o material da arma (proprio)', pecaArma({ cor: V({ chaves: [[0, '#ffffff']] }) })],
      ['força com o material da arma (proprio)', pecaArma({ forca: V({ chaves: [[0, 2]] }) })],
      ['material proprio em peça do catálogo', pecaCat({ material: V('proprio') })],
      ['catalogo e arma juntos na fonte', pecaCat({ fonte: { catalogo: 'anel', arma: 'direita' } })],
      ['repetir com uma chave só', pecaCat({ angulo: V({ chaves: [[0, 90]], repetir: true }) })],
      ['duração acima de 2 no relógio fracao_clipe', pecaArma({ duracao: V(2.5) })],
      ['parâmetro do catálogo igual a 0', pecaCat({ fonte: { catalogo: 'anel', parametros: { raio: V(0) } } })],
    ];
    const naoRecusa = recusas.filter(([, p]) => !(C.validar(com([p])).length > 0 && pyValidar(com([p])).length > 0));
    confere(`erro de formato: ${recusas.length} peças erradas são recusadas pela página e pelo servidor`, naoRecusa.length === 0, naoRecusa.map((x) => x[0]).join(' | '));
    const casos = JSON.parse(readFileSync(path.join(AQUI, 'casos_composicao.json'), 'utf8')).casos.filter((c) => c.motivo.startsWith('v1.3: '));
    confere(`casos_composicao.json traz os casos da 1.3 (${casos.length}: aceita e recusa), que os dois validadores leem (validar_composicao.mjs e .py)`, casos.length >= 50 && casos.some((c) => c.veredito === 'aceita') && casos.filter((c) => c.veredito === 'recusa').length >= 30);
    // gravar direto (sem normalizar antes) confere a versão menor
    const pastaG = path.join(tmp, 'grava');
    const crua = copia(orbita); crua.versao_menor = 1;
    const gr = K8.py('r = K.gravar_revisao(d["nome"], d["c"], True, "teste F2-E3", None, None, "cli")\nprint(json.dumps({"revisao": r["revisao"]}))', { nome: crua.nome, c: crua }, { pasta: pastaG });
    const gravado = JSON.parse(readFileSync(path.join(pastaG, 'Teste_Peca_Orbita.json'), 'utf8'));
    confere('gravar_revisao chamado direto com versao_menor 1 e uma peça: o arquivo sai com versao_menor 3 (não grava 1.3 dizendo que é 1.1)', gr.revisao === 1 && gravado.versao_menor === 3 && gravado.trilhas.some((t) => t.bloco === 'peca'));
    confere('gravar_revisao chamado direto (sem normalizar antes): o arquivo no disco já sai completo (o anel com raio e largura; as duas peças com material)',
      !('largura' in crua.trilhas.find((t) => t.id === 'peca_anel').fonte.parametros) && igual(Object.keys(gravado.trilhas.find((t) => t.id === 'peca_anel').fonte.parametros), ['raio', 'largura']) &&
      gravado.trilhas.find((t) => t.id === 'peca_anel').material.valor === 'brilho' && gravado.trilhas.find((t) => t.id === 'peca_arma').material.valor === 'proprio');
    confere('exportar: a lista do que o jogo ignora diz as peças ligadas, com os ids', EX.oJogoIgnora(orbita).some((t) => /2 peça\(s\) ligada\(s\) \(peca_anel, peca_arma\)/.test(t)) && !EX.oJogoIgnora(base).some((t) => /peça/.test(t)));
  }

  // ==== D. registros ==========================================================================================================
  console.log('== D. registros da peça: classes e valores contra contas feitas aqui');
  const g = L.golpe(indice, { clipe: base.clipe, direita: base.armas.direita, esquerda: base.armas.esquerda }), T = g.ctx.duracao;
  const medir = (pecas, v = 1, de = base, ctx = g.ctx) => { const med = [], c = C.normalizar(com(pecas, 'Teste_Peca_X', de)); const avisos = Pe.diagnosticarPecas(Rt.naVelocidade(ctx, v), c, med); return { med, avisos, de: (m, id) => med.find((x) => x.metrica === m && x.evidencia.trilha === id) }; };
  const pastaD = path.join(tmp, 'registros');
  const grava = (c) => K8.py('r = K.gravar_revisao(d["nome"], d["c"], True, "teste F2-E3", None, None, "cli")\nprint(json.dumps({"revisao": r["revisao"]}))', { nome: c.nome, c: C.normalizar(c) }, { pasta: pastaD });
  {
    const NOVAS = ['peca.aparece', 'peca.sobra', 'peca.atravessa_heroi', 'peca.salto_no_laco', 'peca.velocidade_ponta_max', 'peca.voltas', 'peca.giro_voltas', 'peca.passa_na_camera', 'peca.escala_arma'];
    confere('catálogo das medidas: as 9 métricas da peça, cada uma com a conta e o que NÃO prova; só "peca.aparece" é item de contrato', NOVAS.every((k) => METRICAS_EFEITO[k]?.conta?.length > 20 && METRICAS_EFEITO[k]?.naoProva?.length > 5) && CONTRATO.has('peca.aparece') && NOVAS.slice(1).every((k) => !CONTRATO.has(k)));
    grava(orbita);
    const r = cli('medir', '--composicao', 'Teste_Peca_Orbita', '--pasta', pastaD, '--json');
    const j = r.status === 0 ? JSON.parse(r.stdout) : null, regs = j?.registros.filter((x) => x.metrica.startsWith('peca.')) ?? [];
    const de = (m, id) => regs.find((x) => x.metrica === m && x.evidencia?.trilha === id);
    confere('cli medir --composicao Teste_Peca_Orbita (pasta temporária): sai 0, com os registros das duas peças (8 do anel, 9 da cópia: só ela tem peca.escala_arma)', r.status === 0 && j.ok === true &&
      regs.filter((x) => x.evidencia.trilha === 'peca_anel').length === 8 && regs.filter((x) => x.evidencia.trilha === 'peca_arma').length === 9 && !de('peca.escala_arma', 'peca_anel'), (r.stderr || '').slice(0, 300));
    confere('classes: peca.aparece = erro objetivo (não provisório); sobra, atravessa_heroi e salto_no_laco = aviso técnico provisório (proposta); as outras cinco = medida sem referência',
      ['peca_anel', 'peca_arma'].every((id) => de('peca.aparece', id).classe === 'erro objetivo' && de('peca.aparece', id).provisorio === false &&
        ['peca.sobra', 'peca.atravessa_heroi', 'peca.salto_no_laco'].every((m) => de(m, id).classe === 'aviso técnico' && de(m, id).provisorio === true && /proposta da bancada \(F2-E3\)/.test(de(m, id).origem_do_limite)) &&
        ['peca.velocidade_ponta_max', 'peca.voltas', 'peca.giro_voltas', 'peca.passa_na_camera'].every((m) => de(m, id).classe === 'medida' && de(m, id).estado === 'sem referência')) && de('peca.escala_arma', 'peca_arma').estado === 'sem referência',
      JSON.stringify(de('peca.sobra', 'peca_anel') ?? null).slice(0, 300));
    confere('nenhuma avaliação artística nova e nenhum "aprovado": a peça só acrescenta registros de erro objetivo, aviso técnico e medida', regs.every((x) => ['erro objetivo', 'aviso técnico', 'medida'].includes(x.classe)) && !/aprovad/i.test(JSON.stringify(regs)));
    // valores, à mão: a cópia dá 360° a cada 0,3 do clipe durante 0,6 → 2 voltas; o giro 360° a cada 0,15 → 4
    confere('voltas: a cópia orbita 2 voltas (0,6 ÷ 0,3) e gira 4 vezes sobre si (0,6 ÷ 0,15); o anel 0 e 0', perto(de('peca.voltas', 'peca_arma').valor, 2, 1e-9) && perto(de('peca.giro_voltas', 'peca_arma').valor, 4, 1e-9) && de('peca.voltas', 'peca_anel').valor === 0 && de('peca.giro_voltas', 'peca_anel').valor === 0);
    confere('a sobra diz em que régua está: s do clipe na velocidade do contexto (não é "a 1×" nem tempo real)', /s do clipe com o golpe na velocidade/.test(de('peca.sobra', 'peca_anel').tempo) && /tempo real/.test(de('peca.velocidade_ponta_max', 'peca_arma').tempo));
    confere('aparece 0 nas duas; sobra 0 (a cópia acaba em 0,15 T + 0,6 T = 0,75 T; o anel em 0,32 T + 0,3 s = 0,556 s < 0,8 s)', ['peca_anel', 'peca_arma'].every((id) => de('peca.aparece', id).valor === 0 && de('peca.sobra', id).valor === 0 && de('peca.sobra', id).estado === 'dentro') &&
      perto(de('peca.sobra', 'peca_arma').evidencia.fim_s, 0.75 * T, 1e-12) && perto(de('peca.sobra', 'peca_anel').evidencia.fim_s, 0.32 * T + 0.3, 1e-12));
    confere('o anel no chão sob o herói (raio 0, esfera nominal de 0,67 m × escala) entra no cilindro do corpo em 100% da vida: aviso técnico FORA; a cópia a 0,6 m apontando para fora: 0',
      de('peca.atravessa_heroi', 'peca_anel').valor === 1 && de('peca.atravessa_heroi', 'peca_anel').estado === 'fora' && de('peca.atravessa_heroi', 'peca_arma').valor === 0 && de('peca.atravessa_heroi', 'peca_arma').estado === 'dentro');
    // k: o tamanho da arma, por outro caminho (a distância entre a base e a ponta da lâmina no mundo ÷ a distância na malha)
    const w = g.ctx.armas.direita, pose = Rt.poseEm(g.ctx, 0);
    const noMundo = (ponto) => posicao({ id: 'x', tipo: 'arma', arma: 'direita', ponto }, g.ctx.sk, pose, g.ctx.armas, null).p.map((x) => x * ESCALA);
    const kAparte = dist(noMundo('base'), noMundo('ponta')) / dist(w.eixo.base, w.eixo.ponta), esc = de('peca.escala_arma', 'peca_arma');
    confere('escala da arma: k (média das 3 colunas de mão × pegada, em m do jogo) = a lâmina medida no mundo ÷ a lâmina na malha, a menos da diferença entre as colunas',
      Math.abs(esc.valor - kAparte) <= esc.evidencia.diferenca + 1e-9 && esc.valor > 0.5 && esc.valor < 2 && esc.evidencia.colunas.length === 3 && perto(esc.valor, esc.evidencia.colunas.reduce((a, b) => a + b, 0) / 3, 1e-12), `k ${esc.valor}, à parte ${kAparte}, diferença ${esc.evidencia.diferenca}`);
    // velocidade da ponta: sem giro, a ponta corre um círculo de raio 0,6 + lâmina × k a 360° por 0,3 T; a corda de um passo ÷ o passo
    const lam = dist(w.eixo.base, w.eixo.ponta) * esc.valor, rT = 0.6 + lam, omega = (2 * Math.PI) / (0.3 * T);
    for (const v of [0.85, 1, 1.8]) {
      const m = medir([pecaArma({ giro: V({ chaves: [[0, 0]] }) })], v).de('peca.velocidade_ponta_max', 'peca_arma');
      const corda = (2 * rT * Math.sin((omega * Rt.PASSO) / 2)) / (Rt.PASSO / v), arco = omega * rT * v;
      confere(`velocidade da ponta a ${v}× (sem giro): entre a corda de um passo de 1/120 s e o arco, raio × ω × v = ${arco.toFixed(2)} m/s de tempo real (relógio do clipe: anda com o golpe)`, m.valor >= corda - 1e-6 && m.valor <= arco + 1e-6, `${m.valor} fora de [${corda}; ${arco}]`);
    }
    // sobra: real_s estica com a velocidade do golpe; fracao_clipe não
    const longa = pecaCat({ duracao: V(0.4), escala: V({ chaves: [[0, 0.4], [0.3, 1.6]] }) });
    confere('sobra, relógio real_s (0,4 s a partir de 0,32 T): a 1× acaba em 0,656 s (0); a 1,8× em 0,256 + 0,72 = 0,976 s: sobram 0,176 s do clipe (aviso)',
      medir([longa], 1).de('peca.sobra', 'peca_anel').valor === 0 && perto(medir([longa], 1.8).de('peca.sobra', 'peca_anel').valor, 0.32 * T + 0.4 * 1.8 - T, 1e-12) && medir([longa], 1.8).avisos.some((a) => a.tipo === 'peca_sobra' && a.sev === 1) && !medir([longa], 1).avisos.some((a) => a.tipo === 'peca_sobra'));
    const comprida = pecaArma({ duracao: V(0.9) });
    confere('sobra, relógio fracao_clipe (0,9 a partir de 0,15): acaba em 1,05 T; sobram 0,05 T, IGUAL a 0,85×, 1× e 1,8×', [0.85, 1, 1.8].every((v) => perto(medir([comprida], v).de('peca.sobra', 'peca_arma').valor, 0.05 * T, 1e-12)));
    // atravessa o herói
    const paraDentro = pecaArma({ base: V([0, 0, 90]), angulo: V({ chaves: [[0, 0]] }), giro: V({ chaves: [[0, 0]] }), raio: V({ chaves: [[0, 0.6]] }) });
    confere('atravessa: a cópia a 0,6 m com a lâmina apontando para DENTRO (base [0, 0, 90]) cruza o corpo em 100% da vida; apontando para fora, 0; a 0,6 m a esfera pequena (raio 0,1) do catálogo não encosta (0,6 − 0,1 > 0,3)',
      medir([paraDentro]).de('peca.atravessa_heroi', 'peca_arma').valor === 1 && medir([pecaArma()]).de('peca.atravessa_heroi', 'peca_arma').valor === 0 &&
      medir([pecaCat({ fonte: { catalogo: 'esfera', parametros: { raio: V(0.1) } }, raio: V({ chaves: [[0, 0.6]] }), altura: V({ chaves: [[0, 1]] }), escala: V({ chaves: [[0, 1]] }) })]).de('peca.atravessa_heroi', 'peca_anel').valor === 0 &&
      medir([pecaCat({ fonte: { catalogo: 'esfera', parametros: { raio: V(0.1) } }, raio: V({ chaves: [[0, 0.35]] }), altura: V({ chaves: [[0, 1]] }), escala: V({ chaves: [[0, 1]] }) })]).de('peca.atravessa_heroi', 'peca_anel').valor === 1);
    // passa na câmera: uma esfera no meio do caminho entre a câmera e o peito
    const cam = Pe.CAMERA_DO_JOGO, meio = [cam[0] / 2, (cam[1] + 1.296) / 2, cam[2] / 2];
    const noMeio = (ang) => pecaCat({ fonte: { catalogo: 'esfera', parametros: { raio: V(0.25) } }, raio: V({ chaves: [[0, Math.hypot(meio[0], meio[2])]] }), angulo: V({ chaves: [[0, ang]] }), altura: V({ chaves: [[0, meio[1]]] }), escala: V({ chaves: [[0, 1]] }) });
    confere('passa na câmera: a esfera posta no meio do trecho câmera–peito (ângulo −45°, a 3,25 m, a 4,9 m de altura) tapa em 100% da vida; do outro lado (+45°) 0%; é medida sem referência (não vira aviso)',
      perto(Math.hypot(meio[0], meio[2]), 3.25, 1e-9) && medir([noMeio(-45)]).de('peca.passa_na_camera', 'peca_anel').valor === 1 && medir([noMeio(45)]).de('peca.passa_na_camera', 'peca_anel').valor === 0 && !medir([noMeio(-45)]).avisos.some((a) => /câmera/.test(a.texto) && a.sev > 0));
    // salto no laço
    const salto = (campo, cv) => medir([pecaCat({ [campo]: V(cv) })]).de('peca.salto_no_laco', 'peca_anel');
    confere('salto no laço: ângulo de 0 a 350 repetindo = 1 curva (faltam 10°); de 0 a 720 = 0 (voltas inteiras); raio de 0,5 a 0,6 repetindo = 1; sem "repetir" = 0; cor que termina noutra cor = 1',
      salto('angulo', { chaves: [[0, 0], [0.3, 350]], repetir: true }).valor === 1 && perto(salto('angulo', { chaves: [[0, 0], [0.3, 350]], repetir: true }).evidencia.curvas[0].salto, 10, 1e-9) &&
      salto('angulo', { chaves: [[0, 0], [0.3, 720]], repetir: true }).valor === 0 && salto('raio', { chaves: [[0, 0.5], [0.3, 0.6]], repetir: true }).valor === 1 && salto('raio', { chaves: [[0, 0.5], [0.3, 0.6]] }).valor === 0 &&
      salto('cor', { chaves: [[0, '#ffffff'], [0.3, '#4099ff']], repetir: true }).valor === 1 && salto('cor', { chaves: [[0, '#ffffff'], [0.15, '#4099ff'], [0.3, '#ffffff']], repetir: true }).valor === 0);
    // não aparece
    const fora = medir([pecaCat({ quando: { em: V(1.5) } })]);
    confere('não aparece: disparo fora do clipe (em 150%) → peca.aparece 1, aviso vermelho', fora.de('peca.aparece', 'peca_anel').valor === 1 && fora.avisos.some((a) => a.sev === 2 && a.trilha === 'peca_anel'));
    const umaMao = K8.lerComposicao('Attack_903'), g1 = L.golpe(indice, { clipe: umaMao.clipe, direita: umaMao.armas.direita, esquerda: umaMao.armas.esquerda });
    const vazia = medir([pecaArma({ fonte: { arma: 'esquerda' } })], 1, umaMao, g1.ctx);
    confere('não aparece: cópia da arma da mão esquerda num golpe de uma arma só → peca.aparece 1, com o motivo, e nenhuma outra medida da peça', umaMao.armas.esquerda === null && vazia.de('peca.aparece', 'peca_arma').valor === 1 && /esquerda/.test(vazia.de('peca.aparece', 'peca_arma').evidencia.erro) && vazia.med.length === 1);
    grava(com([pecaCat({ fonte: { catalogo: 'cometa' } })], 'Teste_Peca_Erro'));
    const re = cli('medir', '--composicao', 'Teste_Peca_Erro', '--pasta', pastaD, '--json'), je = re.status === 0 ? JSON.parse(re.stdout) : null, ap = je?.registros.find((x) => x.metrica === 'peca.aparece');
    confere('cli medir de uma peça que não aparece: peca.aparece fora, erro objetivo, e a contagem de erros objetivos sobe', !!ap && ap.estado === 'fora' && ap.classe === 'erro objetivo' && je.contagem.erros_objetivos >= 1, JSON.stringify(je?.contagem ?? null));
    // peça desligada e composição sem peça: nada
    confere('peça desligada não entra nas medidas; composição sem peça não ganha nenhum registro "peca."', medir([pecaCat({ ligado: false })]).med.length === 0 && (() => { const med = []; Pe.diagnosticarPecas(g.ctx, base, med); return med.length === 0; })());
    confere('seguir a âncora: com "seguir" a peça acompanha a mão; sem, fica no ponto do disparo', (() => {
      const na = (seguir) => { const c = C.normalizar(com([pecaCat({ onde: { ancora: 'mao_dir', ...(seguir ? { seguir: V(true) } : {}) }, quando: { em: V(0.1) }, duracao: V(0.5) })])), tr = c.trilhas.at(-1), d = Pe.prepararPeca(g.ctx, c, tr); return [Pe.pecaEm(g.ctx, c, tr, d, 0.1 * T).origem, Pe.pecaEm(g.ctx, c, tr, d, 0.4 * T).origem]; };
      const mao = (s) => posicao(base.ancoras.find((a) => a.id === 'mao_dir'), g.ctx.sk, Rt.poseEm(g.ctx, s), g.ctx.armas, null).p.map((x) => x * ESCALA);
      const [p0, p1] = na(false), [q0, q1] = na(true), h = [0, 0.05, 0];
      const menos = (a) => [a[0] - h[0], a[1] - h[1], a[2] - h[2]];
      return dist(mao(0.1 * T), mao(0.4 * T)) > 0.05 && pertoV(menos(p0), mao(0.1 * T), 1e-9) && pertoV(menos(p1), mao(0.1 * T), 1e-9) && pertoV(menos(q0), mao(0.1 * T), 1e-9) && pertoV(menos(q1), mao(0.4 * T), 1e-9);
    })());
  }

  // ==== E. esperado para o Godot e comparação =================================================================================
  console.log('== E. esperado para o Godot ("pecas") e comparação com o que o nó tem');
  {
    const ped = gerarPedido(indice, { composicao: 'Teste_Peca_Orbita', pasta: pastaD, saida: path.join(tmp, 'g') }), esp = ped.esperado;
    const semPeca = gerarPedido(indice, { composicao: 'AttackDual_903_903', saida: path.join(tmp, 'g0') }).esperado;
    confere('pedido: não muda de forma (as mesmas chaves do pedido de uma composição sem peça)', igual(Object.keys(ped.pedido), Object.keys(gerarPedido(indice, { composicao: 'AttackDual_903_903', saida: path.join(tmp, 'g1') }).pedido)));
    confere('esperado sem peça: nenhum quadro tem "pecas" (o campo só existe com peça ligada)', semPeca.quadros.every((q) => !('pecas' in q) && Object.keys(q).at(-1) === 'imagem'));
    const chaves = (o) => Object.keys(o).join(',');
    confere('esperado com peça: todo quadro tem "pecas" (entre "rajadas" e "imagem"); o anel com visivel, origem, colunas, opacidade, revelar, tint; a cópia com visivel, origem, colunas, opacidade, ponta, malha_da_arma (sem revelar nem tint: material proprio)',
      esp.quadros.every((q) => igual(Object.keys(q).slice(-3), ['rajadas', 'pecas', 'imagem']) && chaves(q.pecas.peca_anel) === 'visivel,origem,colunas,opacidade,revelar,tint' && chaves(q.pecas.peca_arma) === 'visivel,origem,colunas,opacidade,ponta,malha_da_arma' && q.pecas.peca_arma.malha_da_arma === true && q.pecas.peca_anel.tint.length === 4 && q.pecas.peca_anel.tint[3] === 1));
    // um quadro à mão: k = 9 (0,3 s). Cópia: u = (0,3 − 0,15 T) ÷ T; θ = 360 × u ÷ 0,3 (no laço); pivô (= a base da lâmina) no ponto da órbita
    const q9 = esp.quadros.find((q) => q.k === 9), a9 = q9.pecas.peca_arma, w = g.ctx.armas.direita;
    const u9 = (0.3 - 0.15 * T) / T, th = (((u9 % 0.3) / 0.3) * 360 * Math.PI) / 180, noPonto = [0.6 * Math.cos(th), 1.0, 0.6 * Math.sin(th)];
    const lam = dist(w.eixo.base, w.eixo.ponta), kk = Pe.escalaDaArma(g.ctx, w, 0.15 * T).k;
    confere('esperado, quadro 9, cópia: visível; M × (base da lâmina) = o ponto da órbita [0,6·cos θ; 1; 0,6·sin θ]; a ponta fica a lâmina × k desse ponto; as três colunas têm comprimento k (escala 1)',
      a9.visivel === true && pertoV(Pe.aplicar(a9, w.eixo.base), noPonto, 1e-9) && perto(dist(a9.ponta, noPonto), lam * kk, 1e-9) && pertoV(Pe.aplicar(a9, w.eixo.ponta), a9.ponta, 1e-12) && a9.colunas.every((c) => perto(Math.hypot(...c), kk, 1e-9)), JSON.stringify({ u9, noPonto, origem: a9.origem }));
    const n9 = q9.pecas.peca_anel, x9 = (0.3 - 0.32 * T) / 0.3, e9 = 0.4 + 1.2 * (1 - (1 - x9) ** 3), f9 = 1.5 - x9;
    confere('esperado, quadro 9, anel: u = 0,3 − 0,32 T; escala 0,4 + 1,2 × (1 − (1 − x)³); opacidade 1 − x; tint = (branco → #4099ff em x) × força (1,5 − x), alfa 1; revelar 2 (sem a curva); origem [0; 0,05; 0]',
      n9.visivel === true && pertoM(n9.colunas, [[e9, 0, 0], [0, e9, 0], [0, 0, e9]], 1e-9) && perto(n9.opacidade, 1 - x9, 1e-9) && n9.revelar === 2 && pertoV(n9.origem, [0, 0.05, 0]) &&
      pertoV(n9.tint, [(1 + (64 / 255 - 1) * x9) * f9, (1 + (153 / 255 - 1) * x9) * f9, 1 * f9, 1], 1e-9));
    const visiveis = (id) => esp.quadros.filter((q) => q.pecas[id].visivel).map((q) => q.k);
    confere('esperado: visível só dentro da vida (anel: de 0,256 s a 0,556 s → quadros 8, 9 e 14; cópia: de 0,12 s a 0,6 s → 6, 8, 9 e 14)', igual(visiveis('peca_anel'), [8, 9, 14]) && igual(visiveis('peca_arma'), [6, 8, 9, 14]), `${visiveis('peca_anel')} | ${visiveis('peca_arma')}`);
    confere('esperado: fim_s conta a peça (com a cópia durando 0,9 do clipe o fim passa a 1,05 T); nos_de_efeito_no_fim continua 0; a peça entra em "lados" (sem braço: null)', esp.fim_s === T && esp.nos_de_efeito_no_fim === 0 && esp.lados.trilhas.peca_arma === null && 'peca_anel' in esp.lados.trilhas &&
      (() => { grava(com([pecaArma({ duracao: V(0.9) })], 'Teste_Peca_Longa')); return perto(gerarPedido(indice, { composicao: 'Teste_Peca_Longa', pasta: pastaD, saida: path.join(tmp, 'g2') }).esperado.fim_s, 1.05 * T, 1e-12); })());
    confere('esperado: peça que não aparece sai como { erro } em todos os quadros', (() => { grava(com([pecaArma({ onde: { ancora: 'alvo_peito' } })], 'Teste_Peca_SemAlvo', { ...copia(base), alvo: { ...copia(base.alvo), ligado: false } })); const e = gerarPedido(indice, { composicao: 'Teste_Peca_SemAlvo', pasta: pastaD, saida: path.join(tmp, 'g3') }).esperado; return e.quadros.every((q) => typeof q.pecas.peca_arma.erro === 'string' && Object.keys(q.pecas.peca_arma).length === 1); })());
    // as contas da comparação, à mão
    confere('giroEntre: identidade × Rz(90°) = 90°; com as colunas em outra escala dá o mesmo ângulo; coluna nula = null', perto(CG.giroEntre([[1, 0, 0], [0, 1, 0], [0, 0, 1]], [[0, 1, 0], [-1, 0, 0], [0, 0, 1]]), 90, 1e-9) &&
      perto(CG.giroEntre([[3, 0, 0], [0, 3, 0], [0, 0, 3]], [[0, 0.5, 0], [-0.5, 0, 0], [0, 0, 0.5]]), 90, 1e-9) && CG.giroEntre([[0, 0, 0], [0, 1, 0], [0, 0, 1]], [[1, 0, 0], [0, 1, 0], [0, 0, 1]]) === null && CG.giroEntre([[1, 0, 0], [0, 1, 0], [0, 0, 1]], [[1, 0, 0], [0, 1, 0], [0, 0, 1]]) === 0);
    confere('escalaEntre: colunas de comprimento 2 contra 2,002 = 0,001 relativo; coluna esperada nula conta a diferença absoluta', perto(CG.escalaEntre([[2, 0, 0], [0, 2, 0], [0, 0, 2]], [[2.002, 0, 0], [0, 2, 0], [0, 0, 2]]), 0.001, 1e-12) && perto(CG.escalaEntre([[0, 0, 0], [0, 1, 0], [0, 0, 1]], [[0.01, 0, 0], [0, 1, 0], [0, 0, 1]]), 0.01, 1e-12));
    const tol = JSON.parse(readFileSync(TOLERANCIAS, 'utf8')), t = tol.tolerancias;
    const NOVAS = { peca_visivel: [0, 'erro objetivo'], peca_malha_da_arma: [0, 'erro objetivo'], peca_origem: [0.005, 'aviso técnico'], peca_giro: [0.5, 'aviso técnico'], peca_escala: [0.0001, 'aviso técnico'], peca_ponta: [0.005, 'aviso técnico'],
      peca_opacidade: [0.00001, 'aviso técnico'], peca_revelar: [0.00001, 'aviso técnico'], peca_tint: [0.00001, 'aviso técnico'] };
    confere('tolerâncias da peça: as nove da tabela do contrato, com o valor e a classe de lá, todas "proposta"', CG.confereTolerancias(tol) === null && Object.entries(NOVAS).every(([k, [v, cl]]) => t[k]?.valor === v && t[k].classe === cl && t[k].origem === 'proposta' && /F2-E3/.test(t[k].motivo)));
    const medidoDe = (e) => { const m = copia(e); m.formato = 'godot-medido'; m.clipe.acerto_regra = m.clipe.acerto_fracao; delete m.fim_s; m.quadros.forEach((q) => { q.imagem = `godot_q${q.k}.png`; }); return m; };
    const G = Object.keys(NOVAS).map((k) => 'godot.' + k);
    const r0 = CG.comparar(esp, medidoDe(esp), tol), achado = (r, k, id) => r.registros.find((x) => x.metrica === k && x.evidencia?.id === id);
    confere('comparação com o medido igual: nenhuma fora; a cópia tem visivel, malha_da_arma, origem, giro, escala, ponta e opacidade; o anel tem tint e revelar e não tem ponta',
      r0.contagem.fora === 0 && ['godot.peca_visivel', 'godot.peca_malha_da_arma', 'godot.peca_origem', 'godot.peca_giro', 'godot.peca_escala', 'godot.peca_ponta', 'godot.peca_opacidade'].every((k) => achado(r0, k, 'peca_arma')?.estado === 'dentro') &&
      !achado(r0, 'godot.peca_tint', 'peca_arma') && !achado(r0, 'godot.peca_revelar', 'peca_arma') && ['godot.peca_tint', 'godot.peca_revelar', 'godot.peca_origem', 'godot.peca_giro', 'godot.peca_escala'].every((k) => achado(r0, k, 'peca_anel')?.estado === 'dentro') && !achado(r0, 'godot.peca_ponta', 'peca_anel'));
    const r00 = CG.comparar(semPeca, medidoDe(semPeca), tol);
    confere('comparação de composição sem peça: nenhuma métrica de peça aparece', !r00.registros.some((r) => /godot\.peca/.test(r.metrica)) && r00.contagem.fora === 0);
    const muda = (id, f, k = 9) => { const m = medidoDe(esp); f(m.quadros.find((q) => q.k === k).pecas[id], m); return CG.comparar(esp, m, tol); };
    const est = (id, f, metrica, k) => achado(muda(id, f, k), metrica, id);
    confere('visível trocado num quadro: godot.peca_visivel fora, erro objetivo, com o quadro na evidência', (() => { const a = est('peca_arma', (p) => { p.visivel = false; }, 'godot.peca_visivel'); return a.estado === 'fora' && a.classe === 'erro objetivo' && a.gravidade === 2 && a.evidencia.quadro === 9; })());
    confere('a cópia que NÃO é a malha da arma (malha_da_arma false, ou sem o campo): fora, erro objetivo; peça do catálogo que diz ser a arma: fora',
      est('peca_arma', (p) => { p.malha_da_arma = false; }, 'godot.peca_malha_da_arma').estado === 'fora' && est('peca_arma', (p) => { p.malha_da_arma = false; }, 'godot.peca_malha_da_arma').classe === 'erro objetivo' &&
      est('peca_arma', (p) => { delete p.malha_da_arma; }, 'godot.peca_malha_da_arma').estado === 'fora' && est('peca_anel', (p) => { p.malha_da_arma = true; }, 'godot.peca_malha_da_arma').estado === 'fora');
    confere('origem 6 mm fora: fora (aviso técnico); 4 mm: dentro', (() => { const a = est('peca_arma', (p) => { p.origem[1] += 0.006; }, 'godot.peca_origem'), b = est('peca_arma', (p) => { p.origem[1] += 0.004; }, 'godot.peca_origem'); return a.estado === 'fora' && a.classe === 'aviso técnico' && perto(a.valor, 0.006, 1e-9) && b.estado === 'dentro'; })());
    const girar = (graus) => (p) => { p.colunas = p.colunas.map((c) => rod(c, 'z', graus)); };
    confere('nó girado 0,6° em volta de Z: godot.peca_giro mede 0,6° e fica fora; 0,4°: dentro; a escala e a origem não acusam', (() => { const r = muda('peca_arma', girar(0.6)), a = achado(r, 'godot.peca_giro', 'peca_arma'), b = est('peca_arma', girar(0.4), 'godot.peca_giro'); return a.estado === 'fora' && perto(a.valor, 0.6, 1e-6) && b.estado === 'dentro' && perto(b.valor, 0.4, 1e-6) && achado(r, 'godot.peca_escala', 'peca_arma').estado === 'dentro' && achado(r, 'godot.peca_origem', 'peca_arma').estado === 'dentro'; })());
    const escalar = (f) => (p) => { p.colunas = p.colunas.map((c) => c.map((x) => x * f)); };
    confere('nó 0,02% maior: godot.peca_escala mede 2e-4 e fica fora; 0,005% maior: dentro; o giro não acusa', (() => { const r = muda('peca_anel', escalar(1.0002)), a = achado(r, 'godot.peca_escala', 'peca_anel'); return a.estado === 'fora' && perto(a.valor, 2e-4, 1e-9) && est('peca_anel', escalar(1.00005), 'godot.peca_escala').estado === 'dentro' && achado(r, 'godot.peca_giro', 'peca_anel').estado === 'dentro'; })());
    confere('ponta 6 mm fora: fora; 4 mm: dentro; sem a ponta no medido: falta (fora)', est('peca_arma', (p) => { p.ponta[0] += 0.006; }, 'godot.peca_ponta').estado === 'fora' && est('peca_arma', (p) => { p.ponta[0] += 0.004; }, 'godot.peca_ponta').estado === 'dentro' && est('peca_arma', (p) => { delete p.ponta; }, 'godot.peca_ponta').estado === 'fora');
    confere('opacidade, revelar e um canal do tint 2e-5 diferentes: cada um fora (aviso técnico); 5e-6: dentro',
      est('peca_anel', (p) => { p.opacidade += 2e-5; }, 'godot.peca_opacidade').estado === 'fora' && est('peca_anel', (p) => { p.opacidade += 5e-6; }, 'godot.peca_opacidade').estado === 'dentro' &&
      est('peca_anel', (p) => { p.revelar -= 2e-5; }, 'godot.peca_revelar').estado === 'fora' && est('peca_anel', (p) => { p.revelar -= 5e-6; }, 'godot.peca_revelar').estado === 'dentro' &&
      est('peca_anel', (p) => { p.tint[2] += 2e-5; }, 'godot.peca_tint').estado === 'fora' && est('peca_anel', (p) => { p.tint[2] += 5e-6; }, 'godot.peca_tint').estado === 'dentro' && est('peca_anel', (p) => { p.tint[3] = 0.5; }, 'godot.peca_tint').classe === 'aviso técnico');
    confere('quadro em que a peça NÃO está visível: o medido pode trazer só { visivel: false } (o nó não existe) e continua tudo dentro', (() => { const m = medidoDe(esp); for (const q of m.quadros) for (const id of Object.keys(q.pecas)) if (!q.pecas[id].visivel) q.pecas[id] = { visivel: false }; return CG.comparar(esp, m, tol).contagem.fora === 0; })());
    confere('quadro visível sem origem, colunas ou opacidade no medido: falta (fora), não passa', (() => { const r = muda('peca_arma', (p) => { delete p.origem; delete p.colunas; delete p.opacidade; }); return ['godot.peca_origem', 'godot.peca_giro', 'godot.peca_escala', 'godot.peca_opacidade'].every((k) => achado(r, k, 'peca_arma').estado === 'fora'); })());
    confere('medido sem "pecas", ou com { erro } onde o esperado desenha: conta como falta (fora), não some', (() => { const m = medidoDe(esp); m.quadros.forEach((q) => { delete q.pecas; }); const a = CG.comparar(esp, m, tol); const b = muda('peca_anel', (p) => { for (const k of Object.keys(p)) delete p[k]; p.erro = 'não achei a malha'; }); return achado(a, 'godot.peca_visivel', 'peca_arma').estado === 'fora' && achado(a, 'godot.peca_visivel', 'peca_anel').estado === 'fora' && achado(b, 'godot.peca_visivel', 'peca_anel').estado === 'fora'; })());
    // peça A MAIS: o medido traz um id que o esperado não tem
    const comIntrusa = (e, k, peca) => { const m = medidoDe(e), q = m.quadros.find((x) => x.k === k); q.pecas = { ...(q.pecas || {}), intrusa: peca }; return CG.comparar(e, m, tol); };
    const noDaIntrusa = { visivel: true, origem: [0, 0.05, 0], colunas: [[1, 0, 0], [0, 1, 0], [0, 0, 1]], opacidade: 1, revelar: 2, tint: [1, 1, 1, 1] };
    confere('peça A MAIS no medido (um id que o esperado não tem): godot.peca_visivel fora, erro objetivo, com o id e o quadro na evidência; só ela fica fora (as duas peças pedidas continuam dentro) e o medido certo continua todo dentro', (() => {
      const r = comIntrusa(esp, 9, noDaIntrusa), a = achado(r, 'godot.peca_visivel', 'intrusa');
      return a?.estado === 'fora' && a.classe === 'erro objetivo' && a.gravidade === 2 && a.valor === 1 && a.evidencia.quadro === 9 && a.evidencia.trilha === 'intrusa' && /"intrusa" está no medido e não existe no esperado/.test(a.evidencia.nota) &&
        r.contagem.fora === 1 && r.contagem.dentro === r0.contagem.dentro && ['peca_anel', 'peca_arma'].every((id) => achado(r, 'godot.peca_visivel', id).estado === 'dentro') && r0.contagem.fora === 0 && !achado(r0, 'godot.peca_visivel', 'intrusa');
    })());
    confere('peça a mais numa composição SEM peça: também fora (erro objetivo); a peça a mais que diz { visivel: false } também (o medido não pode trazer peça que a composição não pede)', (() => {
      const a = comIntrusa(semPeca, 0, noDaIntrusa), b = comIntrusa(esp, 0, { visivel: false }), x = achado(a, 'godot.peca_visivel', 'intrusa'), y = achado(b, 'godot.peca_visivel', 'intrusa');
      return x?.estado === 'fora' && x.classe === 'erro objetivo' && x.evidencia.quadro === 0 && a.contagem.fora === 1 && r00.contagem.fora === 0 && y?.estado === 'fora' && b.contagem.fora === 1;
    })());
    confere('a única exceção: a peça a mais que vem como { erro } (o jogo diz que NÃO a desenhou) não conta como fora: fica "não comparada", à vista, com o erro do medido', (() => {
      const r = comIntrusa(esp, 9, { erro: 'nome fora do catálogo' }), nc = r.registros.find((x) => x.metrica === 'godot.peca_visivel' && x.estado === 'não comparado');
      return r.contagem.fora === 0 && nc?.evidencia.trilha === 'intrusa' && nc.evidencia.erro_medido === 'nome fora do catálogo' && !achado(r, 'godot.peca_visivel', 'intrusa');
    })());
    confere('nós de peça que sobram depois do fim: godot.nos_no_fim fora (erro objetivo)', (() => { const m = medidoDe(esp); m.nos_de_efeito_no_fim = 2; const a = CG.comparar(esp, m, tol).registros.find((x) => x.metrica === 'godot.nos_no_fim'); return a.estado === 'fora' && a.classe === 'erro objetivo' && a.valor === 2; })());
    confere('as métricas da peça estão no catálogo da comparação, cada uma com a sua tolerância', G.every((k) => CG.METRICAS_GODOT[k] && t[CG.METRICAS_GODOT[k][0]]));
  }

  // ==== F. a página, sem navegador ============================================================================================
  console.log('== F. a página sem navegador: editor da peça, matriz do nó, peça padrão');
  {
    confere('matriz do nó: origem [1,8; 3,6; 0], colunas [1,8; 0; 0], [0; 0; 3,6], [0; −1,8; 0], escala 1,8 → linhas [1 0 0 1], [0 0 −1 2], [0 2 0 0], [0 0 0 1] (m do jogo ÷ 1,8 = espaço do modelo)',
      igual(VP.matrizDoNo([1.8, 3.6, 0], [[1.8, 0, 0], [0, 0, 3.6], [0, -1.8, 0]], 1.8).map((x) => Math.round(x * 1e9) / 1e9 + 0), [1, 0, 0, 1, 0, 0, -1, 2, 0, 2, 0, 0, 0, 0, 0, 1]));
    // um caso sem simetria (a matriz transposta daria outra coisa): colunas [0; 1,8; 0], [−1,8; 0; 0], [0; 0; 3,6]. O ponto [1, 2, 3]
    // vai a origem + 1·c0 + 2·c1 + 3·c2 = [1,8 − 3,6; 3,6 + 1,8; 10,8] = [−1,8; 5,4; 10,8] m, ÷ 1,8 = [−1, 3, 6] no espaço do modelo
    const mNo = VP.matrizDoNo([1.8, 3.6, 0], [[0, 1.8, 0], [-1.8, 0, 0], [0, 0, 3.6]], 1.8), em = (q) => [0, 1, 2].map((l) => mNo[4 * l] * q[0] + mNo[4 * l + 1] * q[1] + mNo[4 * l + 2] * q[2] + mNo[4 * l + 3]);
    confere('matriz do nó sem simetria: linhas [0 −1 0 1], [1 0 0 2], [0 0 2 0]; o ponto [1, 2, 3] da malha vai a [−1, 3, 6] (as COLUNAS da conta viram colunas da matriz, não linhas)',
      pertoV(mNo, [0, -1, 0, 1, 1, 0, 0, 2, 0, 0, 2, 0, 0, 0, 0, 1], 1e-12) && pertoV(em([1, 2, 3]), [-1, 3, 6], 1e-12));
    confere('a escala da página é 1,8 (m do jogo por unidade do modelo) e os materiais do desenho cobrem os três do catálogo', ESCALA === 1.8 && igual(Object.keys(VP.DESENHO_DO_MATERIAL), ['brilho', 'brilho_frente', 'sombra']) && VP.DESENHO_DO_MATERIAL.brilho_frente.por_cima === true && VP.DESENHO_DO_MATERIAL.sombra.aditivo === false);
    const padrao = C.pecaPadrao('peca_nova', { catalogo: 'lanca' }, 'heroi'), padraoArma = C.pecaPadrao('copia', { arma: 'esquerda' }, 'heroi', 'acerto', 0.5);
    confere('peça padrão ("+ peça"): válida nos dois lados, presa ao acerto (ou solta em 50%), tudo "proposta", parada (sem ângulo nem giro) a 0,8 m e 1 m de altura; não é efeito de habilidade nenhuma',
      C.validar(com([padrao])).length === 0 && pyValidar(com([padrao, padraoArma])).length === 0 && padrao.quando.evento === 'acerto' && padraoArma.quando.em.valor === 0.5 && !('angulo' in padrao) && !('giro' in padrao) &&
      padrao.raio.valor.chaves[0][1] === 0.8 && padrao.altura.valor.chaves[0][1] === 1 && padrao.duracao.origem === 'proposta' && padrao.no_jogo_hoje === false && !('habilidade' in com([padrao])));
    // editor: ida e volta
    const tr = copia(pecaArma());
    const poe = (k, x) => Ed.aplicarCampoDaPeca(tr, k, x);
    confere('editor: curva em texto vai e volta ("0 0; 0,3 360" e a caixa "repetir")', poe('curva:angulo', '0 0; 0,3 360') === null && igual(tr.angulo.valor.chaves, [[0, 0], [0.3, 360]]) && tr.angulo.origem === 'manual' && tr.angulo.valor.repetir === true &&
      Ed.valorDoCampoDaPeca(tr, 'curva:angulo') === '0 0; 0,3 360' && Ed.valorDoCampoDaPeca(tr, 'repetir:angulo') === true && poe('repetir:angulo', false) === null && !('repetir' in tr.angulo.valor));
    confere('editor: campo de curva vazio tira a curva (vale o "sem campo"); "repetir" sem curva diz o que falta', poe('curva:giro', '  ') === null && !('giro' in tr) && Ed.valorDoCampoDaPeca(tr, 'curva:giro') === '' && typeof poe('repetir:giro', true) === 'string');
    confere('editor: texto que não é curva não muda nada e devolve a explicação', (() => { const a = copia(tr); return typeof poe('curva:raio', 'abc') === 'string' && igual(a, tr); })());
    confere('editor: base "90 0 -45", pivô, duração e eixo do giro viram { valor, origem: manual }', poe('base', '90 0 -45') === null && igual(tr.base, { valor: [90, 0, -45], origem: 'manual' }) && poe('pivo', '0,5') === null && tr.fonte.pivo.valor === 0.5 &&
      poe('duracao', '0,45') === null && tr.duracao.valor === 0.45 && poe('eixo_do_giro', 'z') === null && tr.eixo_do_giro.valor === 'z' && Ed.valorDoCampoDaPeca(tr, 'base') === '90 0 -45' && typeof poe('base', '90 0') === 'string');
    confere('editor: trocar o relógio muda o da peça e o das curvas que o escrevem (a peça continua com um relógio só e válida)', (() => { const t2 = copia(pecaArma()); Ed.aplicarCampoDaPeca(t2, 'relogio', 'real_s'); return t2.tempo === 'real_s' && t2.angulo.valor.tempo === 'real_s' && !('tempo' in t2.giro.valor) && C.validar(com([t2])).length === 0; })());
    const tc = copia(pecaCat());
    confere('editor: parâmetro do catálogo, gradiente e material; material vazio tira o campo (volta o padrão)', Ed.aplicarCampoDaPeca(tc, 'par:largura', '0,2') === null && tc.fonte.parametros.largura.valor === 0.2 && tc.fonte.parametros.raio.valor === 0.6 &&
      Ed.aplicarCampoDaPeca(tc, 'curva:cor', '0 #FF0000; 0,2 #0000ff') === null && igual(tc.cor.valor.chaves, [[0, '#ff0000'], [0.2, '#0000ff']]) && Ed.valorDoCampoDaPeca(tc, 'curva:cor') === '0 #ff0000; 0,2 #0000ff' &&
      Ed.aplicarCampoDaPeca(tc, 'material', 'sombra') === null && tc.material.valor === 'sombra' && Ed.aplicarCampoDaPeca(tc, 'material', '') === null && !('material' in tc) && Ed.valorDoCampoDaPeca(tc, 'par:largura') === '0.2' && C.validar(com([tc])).length === 0);
    confere('editor: as opções de "+ peça" são a cópia de cada arma montada e as 8 entradas do catálogo', igual(Ed.opcoesDePeca({ direita: {}, esquerda: null }).map((o) => o[0]), ['arma:direita', ...CATALOGO.pecas.map((p) => 'catalogo:' + p.nome)]) && Ed.opcoesDePeca(null).length === 8);
    const html = Ed.htmlPeca(C.normalizar(com([pecaArma()])).trilhas.at(-1), C.normalizar(com([pecaArma()])));
    confere('editor: o painel da cópia tem relógio, duração, onde, seguir, pivô, base, eixo, material e as nove curvas com "repetir"; diz que é proposta e não chama nada de aprovado',
      ['relogio', 'duracao', 'onde_ancora', 'seguir', 'pivo', 'base', 'eixo_do_giro', 'material', ...Ed.CURVAS_NO_PAINEL.flatMap(([c]) => ['curva:' + c, 'repetir:' + c])].every((k) => html.includes(`data-k="${k}"`)) && Ed.CURVAS_NO_PAINEL.length === 9 && /proposta/.test(html) && !/aprovad/i.test(html));
  }

  // ==== G. nada de máquina nos arquivos da rodada =============================================================================
  console.log('== G. os arquivos da rodada não trazem caminho de máquina');
  {
    const arquivos = [['pagina', 'peca.js'], ['pagina', 'vfx_pecas.js'], ['pagina', 'catalogo.js'], ['perfis', 'catalogo_pecas.json'], ['testes', 'validar_f2e3.mjs'], ['LEIA.md'], ['VALIDACAO.md']].map((p) => path.join(BANCADA, ...p));
    // os nomes montados em pedaços, para este arquivo não se acusar a si mesmo
    const U = 'Us' + 'ers', ruim = new RegExp(`[A-Za-z]:[\\\\/]+(tmp|${U})|[\\\\/]${U}[\\\\/]|App${''}Data`);
    confere('a varredura de caminho de máquina acusa o que deve (uma letra de disco com a pasta temporária; a pasta de usuários) e não acusa texto comum',
      ruim.test(['C:', 'tmp', 'x'].join('\\')) && ruim.test(['c:', 'tmp'].join('/')) && ruim.test(['', U, 'alguem'].join('/')) && !ruim.test('pasta temporária do sistema; tmp; usuários'));
    const achados = arquivos.filter((f) => ruim.test(readFileSync(f, 'utf8')));
    confere('nenhum arquivo novo da F2-E3 (nem o LEIA.md e o VALIDACAO.md) traz caminho de usuário ou pasta temporária da máquina', achados.length === 0, achados.map((f) => path.basename(f)).join(', '));
  }
} finally {
  rmSync(tmp, { recursive: true, force: true });
}

// ==== nada foi gravado nas pastas reais =======================================================================================
confere('a pasta de composições da bancada não mudou (mesmos arquivos, mesmos bytes)', foto(PASTA_BANCADA) === antes.bancada);
confere('a pasta de composições do jogo não mudou (mesmos arquivos, mesmos bytes)', foto(PASTA_JOGO) === antes.jogo);

console.log(`\n${falhas ? `FALHOU: ${falhas} conferência(s)` : `OK: ${oks} conferências`}`);
process.exit(falhas ? 1 : 0);
