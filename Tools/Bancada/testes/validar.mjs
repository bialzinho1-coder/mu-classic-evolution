// Confere as contas da Bancada (pagina/contas.js, as MESMAS que a página usa) contra os scripts da equipe.
//
//   node Tools/Bancada/testes/validar.mjs [referencia.json]
//
// A referência sai de testes/referencia.py (medir.py, bracos.py, medir_armas.py rodando nos mesmos clipes e montagens).
// Imprime a tabela lado a lado e grava Tools/Bancada/saida/validacao.txt. Sai com código 1 se alguma diferença passar
// da tolerância (0,05 nas medidas em graus e cm).

import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { Glb } from '../pagina/glb.js';
import { prepararHeroi, formaDaArma, verticesDaArma, analisarClipe } from '../pagina/contas.js';
import { montagemDasContas, montar, impactoDe } from '../pagina/montagem.js';
import { fromRows } from '../pagina/glb.js';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const raiz = path.resolve(aqui, '..', '..', '..');
const modelos = path.join(raiz, 'Client', 'Assets', 'Models');
const buf = (f) => { const b = readFileSync(f); return b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength); };
const refPath = process.argv[2] || path.join(raiz, 'Tools', 'Bancada', 'saida', 'referencia.json');
const ref = JSON.parse(readFileSync(refPath, 'utf8'));

const t0 = Date.now();
const h = prepararHeroi(buf(path.join(modelos, 'hero_knight.glb')));
const indice = {
  aparencia: JSON.parse(readFileSync(path.join(modelos, 'Armas', 'aparencia.json'), 'utf8')),
  pegadas: JSON.parse(readFileSync(path.join(modelos, 'hero_knight.pegadas.json'), 'utf8')),
  // o mínimo das regras que o servidor da bancada lê do código do jogo (o validador não sobe o servidor)
  itens: { 1: { slot: 'WeaponRight' }, 901: { slot: 'WeaponRight' }, 902: { slot: 'WeaponRight' }, 903: { slot: 'WeaponRight' }, 904: { slot: 'WeaponRight' } },
  duas_maos: [904, 25, 26, 27], mao_esquerda_armas: [1, 901, 902, 903], impacto: { padrao: 0.32 },
};
const formas = {};
for (const [, a] of Object.entries(indice.aparencia.armas)) {
  if (!formas[a.modelo]) formas[a.modelo] = formaDaArma(verticesDaArma(new Glb(buf(path.join(modelos, a.modelo.replace('res://Assets/Models/', ''))))));
}

// os mesmos casos de referencia.py, montados pela regra do jogo (montagem.js)
const CASOS = {
  Idle_903: ['Idle', 903, null],
  Attack_903: ['Attack', 903, null],
  AttackDual_903_903: ['AttackDual', 903, 903],
  Attack2H_904: ['Attack2H', 904, null],
};

const linhas = [];
const log = (s = '') => { console.log(s); linhas.push(s); };
let piorDif = 0, falhas = 0;
const TOL = 0.05;
const f2 = (x) => (typeof x === 'number' ? x.toFixed(2) : String(x));
function compara(caso, nome, nosso, deles) {
  const a = [].concat(nosso), b = [].concat(deles);
  const d = Math.max(...a.map((x, i) => Math.abs(x - b[i])));
  piorDif = Math.max(piorDif, d);
  const ok = d <= TOL;
  if (!ok) falhas++;
  log(`  ${nome.padEnd(26)} bancada ${a.map(f2).join(' .. ').padEnd(18)} scripts ${b.map(f2).join(' .. ').padEnd(18)} dif ${d.toFixed(3)}${ok ? '' : '  <-- PASSOU DA TOLERÂNCIA'}`);
}
const faixa = (v) => { const o = v.filter((x) => x !== null && x !== undefined); return [Math.min(...o), Math.max(...o)]; };

for (const [caso, [clipe, dir, esq]] of Object.entries(CASOS)) {
  const m = montar(indice, dir, esq);
  const mont = montagemDasContas(indice, m, formas, h.arquivo, fromRows);
  const t = Date.now();
  const an = analisarClipe(h, clipe, mont);
  const r = ref[caso];
  const imp = impactoDe(indice, m.postura, clipe.replace(/(2H|Dual)/, ''), clipe);
  log(`== ${caso}: clipe ${clipe}, postura "${m.postura}", ${an.quadros.length} quadros (scripts: ${r.quadros}); ${Date.now() - t} ms` +
    (imp ? `; acerto a ${imp.fracao.toFixed(2)} (${imp.de})` : ''));
  const Q = an.quadros;
  for (const s of ['Left', 'Right']) {
    compara(caso, 'punho_' + s, faixa(Q.map((q) => q['punho_' + s])), r['punho_' + s]);
    compara(caso, 'cotovelo_' + s, faixa(Q.map((q) => q['cotovelo_' + s])), r['cotovelo_' + s]);
    compara(caso, 'cotovelo_lado_' + s, faixa(Q.map((q) => q['cotovelo_lado_' + s])), r['cotovelo_lado_' + s]);
    compara(caso, 'joelho_' + s, faixa(Q.map((q) => q['joelho_' + s])), r['joelho_' + s]);
    compara(caso, 'joelho_frente_' + s, faixa(Q.map((q) => q['joelho_frente_' + s])), r['joelho_frente_' + s]);
    compara(caso, 'sola_' + s, faixa(Q.map((q) => q['sola_' + s])), r['sola_' + s]);
  }
  compara(caso, 'quadril_lado_amplitude', an.amplitudeQuadril, r.quadril_lado_amplitude);
  mont.armas.forEach((_, i) => {
    compara(caso, 'ponta_y_' + i, faixa(Q.map((q) => q.armas[i].ponta_y)), r['ponta_y_' + i]);
    compara(caso, 'lamina_corpo_' + i, faixa(Q.map((q) => q.armas[i].lamina_corpo)), r['lamina_corpo_' + i]);
  });
  for (const { mao } of mont.maos) {
    compara(caso, 'cabo_palma_' + mao, faixa(Q.map((q) => q.maos[mao].cabo_palma)), r['cabo_palma_' + mao]);
    compara(caso, 'pele_dentro_' + mao, faixa(Q.map((q) => q.maos[mao].pele_dentro)), r['pele_dentro_' + mao]);
    compara(caso, 'quadros_fora_do_cabo_' + mao, Q.filter((q) => !q.maos[mao].no_cabo).length, r['fora_do_cabo_' + mao]);
  }
  // a forma da arma (cabo, raio, guarda), contra medir_armas.Weapon
  mont.armas.forEach((a, i) => {
    const key = Object.keys(r.armas)[Math.min(i, Object.keys(r.armas).length - 1)];
    const w = r.armas[key];
    compara(caso, 'arma_cabo_y_' + i, a.forma.grip, w.cabo);
    compara(caso, 'arma_raio_e_guarda_' + i, [a.forma.gripRadius, a.forma.guard], [w.raio_cabo, w.guarda]);
  });
  // avisos que a página mostraria
  const av = an.medidas.filter((x) => x.foraQuadros).map((x) => `${x.nome} (${x.foraQuadros} q, pior q ${x.pior.k}: ${f2(x.pior.v)} ${x.un})`);
  log(`  avisos: ${av.length ? av.join('; ') : 'nenhum'}`);
  log();
}
log(`Maior diferença: ${piorDif.toFixed(4)}; medidas fora da tolerância (${TOL}): ${falhas}. Tempo total ${((Date.now() - t0) / 1000).toFixed(1)} s.`);
mkdirSync(path.join(raiz, 'Tools', 'Bancada', 'saida'), { recursive: true });
writeFileSync(path.join(raiz, 'Tools', 'Bancada', 'saida', 'validacao.txt'), linhas.join('\n') + '\n', 'utf8');
process.exit(falhas ? 1 : 0);
