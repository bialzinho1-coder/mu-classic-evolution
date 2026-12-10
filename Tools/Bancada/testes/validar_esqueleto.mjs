// Confere as contas de ESQUELETO, PESOS e DEFORMAÇÃO da Bancada (pagina/esqueleto.js, as MESMAS que a página usa)
// contra uma conta refeita à parte, aqui, do jeito do roteiro de diagnóstico do coordenador (2026-12-10):
// vértice de perna (peso das duas pernas >= 2%), lado pela posição de ligação (|z| > 1 cm do modelo), peso da perna do
// outro lado acima de 5/15/30/50%; arestas únicas dos triângulos, lado quando as duas pontas estão do mesmo lado,
// razão comprimento no quadro ÷ no descanso, "fora" se > 1,5× ou < 0,6×; 24 quadros do clipe em t = q·T/24.
//
//   node Tools/Bancada/testes/validar_esqueleto.mjs [arquivo.glb] [clipe]      (padrão: o herói do jogo, Walk)
//
// Grava Tools/Bancada/saida/validacao_esqueleto.txt. Sai com código 1 se algum número diferir.

import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { Glb, Skeleton, skinVerts, pos } from '../pagina/glb.js';
import { relatorioEsqueleto, malhasDaPele, arestasDe, deformacao } from '../pagina/esqueleto.js';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const raiz = path.resolve(aqui, '..', '..', '..');
const arquivo = process.argv[2] || path.join(raiz, 'Client', 'Assets', 'Models', 'hero_knight.glb');
const clipe = process.argv[3] || 'Walk';
const b = readFileSync(arquivo);
const g = new Glb(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength));
const sk = new Skeleton(g);
const linhas = [];
let falhou = 0;
const confere = (nome, a, c, tol = 1e-9) => {
  const ok = typeof a === 'number' ? Math.abs(a - c) <= tol : JSON.stringify(a) === JSON.stringify(c);
  if (!ok) falhou++;
  linhas.push(`  ${nome.padEnd(54)} bancada ${String(typeof a === 'number' ? +a.toFixed(4) : a).padStart(10)}   à parte ${String(typeof c === 'number' ? +c.toFixed(4) : c).padStart(10)}${ok ? '' : '   <-- DIFERE'}`);
};

// ---- a conta à parte -----------------------------------------------------------------------------------------------------
const LEG = ['UpLeg', 'Leg', 'Foot', 'ToeBase', 'Toe_End'];
const isL = new Set(LEG.map((x) => sk.index['Left' + x])), isR = new Set(LEG.map((x) => sk.index['Right' + x]));
function aParte(i, nd) {
  const md = g.meshData(i);
  const idx = []; let off = 0;
  for (const prim of g.doc.meshes[nd.mesh].primitives) {
    const cnt = g.accessor(prim.attributes.POSITION).count;
    const I = g.accessor(prim.indices).data;
    for (let k = 0; k < I.length; k++) idx.push(I[k] + off);
    off += cnt;
  }
  const h = { E: [0, 0, 0, 0], D: [0, 0, 0, 0] };
  for (let v = 0; v < md.n; v++) {
    const z = md.P[v * 3 + 2];
    let wL = 0, wR = 0;
    for (let k = 0; k < 4; k++) { const j = md.J[v * 4 + k], w = md.W[v * 4 + k]; if (isL.has(j)) wL += w; if (isR.has(j)) wR += w; }
    if (wL + wR < 0.02 || Math.abs(z) < 0.01) continue;
    const lado = z < 0 ? 'E' : 'D', errado = z < 0 ? wR : wL;
    [0.05, 0.15, 0.3, 0.5].forEach((t, q) => { if (errado > t) h[lado][q]++; });
  }
  const ar = { E: [], D: [] }, seen = new Set();
  for (let t = 0; t < idx.length; t += 3) for (let e = 0; e < 3; e++) {
    const a = idx[t + e], c = idx[t + (e + 1) % 3]; const key = a < c ? a * 1e6 + c : c * 1e6 + a;
    if (seen.has(key)) continue; seen.add(key);
    const za = md.P[a * 3 + 2], zb = md.P[c * 3 + 2];
    if (za < -0.01 && zb < -0.01) ar.E.push([a, c]); else if (za > 0.01 && zb > 0.01) ar.D.push([a, c]);
  }
  return { md, h, ar };
}
const len = (P, a, c) => Math.hypot(P[a * 3] - P[c * 3], P[a * 3 + 1] - P[c * 3 + 1], P[a * 3 + 2] - P[c * 3 + 2]);

// ---- relatório estático --------------------------------------------------------------------------------------------------
const rel = relatorioEsqueleto(g, sk);
linhas.push(`Esqueleto e malha: bancada (pagina/esqueleto.js) × conta à parte, ${path.basename(arquivo)}, clipe ${clipe}`);
linhas.push(`\n== relatório estático`);
const cont = {}; g.doc.nodes.forEach((n) => { cont[n.name] = (cont[n.name] || 0) + 1; });
confere('nomes repetidos', rel.repetidos.length, Object.values(cont).filter((c) => c > 1).length);
confere('juntas na pele', rel.juntas, g.doc.skins[0].joints.length);
const naPele = new Set(g.doc.skins[0].joints);
confere('nós sem malha fora da pele (raiz + soltos)', rel.fora.length + rel.raizes.length, g.doc.nodes.filter((n, i) => n.mesh === undefined && !naPele.has(i)).length);
let dm = 0; sk.names.forEach((_, i) => { for (let k = 0; k < 16; k++) dm = Math.max(dm, Math.abs(sk.restWorld[i][k] - sk.bindWorld[i][k])); });
confere('descanso × ligação (maior diferença de matriz)', rel.descanso.max, dm);
for (const s of rel.simetria) {
  const L = pos(sk.bindWorld[sk.index['Left' + s.osso]]), R = pos(sk.bindWorld[sk.index['Right' + s.osso]]);
  confere(`simetria do descanso ${s.osso} (cm do jogo)`, s.difCm, Math.hypot(L[0] - R[0], L[1] - R[1], L[2] + R[2]) * 180, 1e-9);
}
linhas.push(`  (só informação) raiz do esqueleto: ${rel.raizes.join(', ') || '–'}; soltos: ${rel.fora.join(', ') || 'nenhum'}`);
linhas.push(`  (só informação) quadril E z ${rel.simetria[0].E[2].toFixed(2)} × D ${rel.simetria[0].D[2].toFixed(2)} cm do modelo; tornozelo E x ${rel.simetria[2].E[0].toFixed(2)} × D ${rel.simetria[2].D[0].toFixed(2)}`);

// ---- pesos e deformação por malha ------------------------------------------------------------------------------------------
const c = g.clips()[clipe], N = 24;
const malhas = malhasDaPele(g);
const poses = Array.from({ length: N }, (_, q) => sk.skinMats(sk.fk(sk.sample(c, c.duracao * q / N))));
for (const m of malhas) {
  if (!/Pants|Boots|Armor/.test(m.nome)) continue;
  const nd = g.doc.nodes[m.no], ref = aParte(m.no, nd);
  const r = rel.malhas.find((x) => x.nome === m.nome).errada;
  linhas.push(`\n== ${m.nome}`);
  for (const s of ['E', 'D']) {
    confere(`${s}: vértices com peso da perna errada >5/15/30/50%`, [r[s].c05, r[s].c15, r[s].c30, r[s].c50].join(' '), ref.h[s].join(' '));
  }
  if (/Armor/.test(m.nome)) continue;
  const ar = arestasDe(m);
  const todos = Array.from({ length: m.n }, (_, k) => k);
  const pior = { E: { max: 1, min: 1, fora: 0 }, D: { max: 1, min: 1, fora: 0 } }, piorRef = { E: { max: 1, min: 1, fora: 0 }, D: { max: 1, min: 1, fora: 0 } };
  for (let q = 0; q < N; q++) {
    const P = skinVerts(poses[q], m.P, m.J, m.W, todos);
    const d = deformacao(m, ar, P);
    for (const s of ['E', 'D']) {
      pior[s].max = Math.max(pior[s].max, d[s].max); pior[s].min = Math.min(pior[s].min, d[s].min); pior[s].fora = Math.max(pior[s].fora, d[s].fora);
      const rr = ref.ar[s].map(([a, b2]) => { const l0 = len(ref.md.P, a, b2); return l0 < 1e-5 ? null : len(P, a, b2) / l0; }).filter((x) => x !== null);
      const o = piorRef[s];
      o.max = Math.max(o.max, ...rr); o.min = Math.min(o.min, ...rr); o.fora = Math.max(o.fora, rr.filter((x) => x > 1.5 || x < 0.6).length);
    }
  }
  for (const s of ['E', 'D']) {
    confere(`${s}: ${clipe}, estica máx. nos ${N} quadros (×)`, pior[s].max, piorRef[s].max);
    confere(`${s}: ${clipe}, encolhe mín. (×)`, pior[s].min, piorRef[s].min);
    confere(`${s}: ${clipe}, arestas fora (>1,5× ou <0,6×) no pior quadro`, pior[s].fora, piorRef[s].fora);
  }
}
linhas.push(`\n${falhou ? `FALHOU: ${falhou} número(s) diferem` : 'OK: todos os números batem com a conta à parte'}`);
const txt = linhas.join('\n');
console.log(txt);
mkdirSync(path.join(raiz, 'Tools', 'Bancada', 'saida'), { recursive: true });
writeFileSync(path.join(raiz, 'Tools', 'Bancada', 'saida', 'validacao_esqueleto.txt'), txt + '\n');
process.exit(falhou ? 1 : 0);
