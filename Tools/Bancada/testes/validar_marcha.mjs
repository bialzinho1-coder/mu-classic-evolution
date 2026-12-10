// Confere as contas de MARCHA da Bancada (pagina/contas.js analisarMarcha, as MESMAS que a página usa) contra as
// definições do roteiro de medição do coordenador (marcha2.mjs, 2026-12-09), refeitas aqui à parte, linha a linha:
// 200 amostras por ciclo em t = i·T/200; dobra = 180° − ângulo(quadril−joelho, tornozelo−joelho); tranco = maior
// |Δdobra|/Δt entre amostras vizinhas; simetria = maior |esq(i) − dir(i + 100)|.
//
//   node Tools/Bancada/testes/validar_marcha.mjs [arquivo.glb]       (padrão: o herói do jogo)
//
// O apoio é DIFERENTE de propósito (a bancada usa o critério de medir.py, o roteiro usava "ponta abaixo de 4 cm"):
// as medidas que dependem do apoio saem nas duas definições, lado a lado, sem tolerância. Grava
// Tools/Bancada/saida/validacao_marcha.txt. Sai com código 1 se uma medida de MESMA definição diferir mais de 0,05.

import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { prepararHeroi, analisarMarcha, CM } from '../pagina/contas.js';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const raiz = path.resolve(aqui, '..', '..', '..');
const arquivo = process.argv[2] || path.join(raiz, 'Client', 'Assets', 'Models', 'hero_knight.glb');
const b = readFileSync(arquivo);
const h = prepararHeroi(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength));
// a velocidade do chão: a mesma leitura do servir.py (MovementRules.cs), para o teste não ter número solto
const regra = readFileSync(path.join(raiz, 'Server', 'src', 'MuClassicEvolution.Server.Persistence', 'MovementRules.cs'), 'utf8');
const vel = (nome) => Number(regra.match(new RegExp(`const float ${nome}\\s*=\\s*([0-9.]+)`))[1]);
const VEL = { Walk: vel('TownWalkSpeed'), Run: vel('RunSpeed') };

const sub = (a, c) => [a[0] - c[0], a[1] - c[1], a[2] - c[2]], dot = (a, c) => a[0] * c[0] + a[1] * c[1] + a[2] * c[2], len = (a) => Math.hypot(...a);
const ang = (a, c) => Math.acos(Math.max(-1, Math.min(1, dot(a, c) / (len(a) * len(c))))) * 180 / Math.PI;

function roteiro(clipe) {        // marcha2.mjs, refeito
  const c = h.clipes[clipe], T = c.duracao, M = 200;
  const at = (t) => { const w = h.sk.fk(h.sk.sample(c, ((t % T) + T) % T)); const p = (n) => h.sk.pos(w, n); const o = {};
    for (const s of ['Left', 'Right']) { const hip = p(s + 'UpLeg'), knee = p(s + 'Leg'), ank = p(s + 'Foot'), toe = p(s + 'ToeBase');
      o[s] = { flex: 180 - ang(sub(hip, knee), sub(ank, knee)), toeX: toe[0] * CM, toeY: toe[1] * CM, ankY: ank[1] * CM }; }
    return o; };
  const S = []; for (let i = 0; i < M; i++) S.push(at(i * T / M));
  const out = {};
  for (const s of ['Left', 'Right']) {
    const f = S.map((q) => q[s].flex);
    let vmax = 0, kv = 0; for (let i = 0; i < M; i++) { const v = Math.abs(f[(i + 1) % M] - f[i]) / (T / M); if (v > vmax) { vmax = v; kv = i; } }
    const apoio = S.map((q) => q[s].toeY < 4.0);
    const vels = []; for (let i = 0; i < M; i++) if (apoio[i] && apoio[(i + 1) % M]) vels.push(-(S[(i + 1) % M][s].toeX - S[i][s].toeX) / (T / M) / 100);
    const fa = f.filter((_, i) => apoio[i]);
    out[s] = { min: Math.min(...f), max: Math.max(...f), vmax, kv, apoioPct: apoio.filter(Boolean).length / M * 100,
      apoioMin: Math.min(...fa), apoioMax: Math.max(...fa), velMin: Math.min(...vels), velMax: Math.max(...vels) };
  }
  let d = 0, kd = 0; for (let i = 0; i < M; i++) { const x = Math.abs(S[i].Left.flex - S[(i + M / 2) % M].Right.flex); if (x > d) { d = x; kd = i; } }
  out.sim = d; out.kd = kd;
  return out;
}

const linhas = [], f = (x, d = 2) => (x === null || x === undefined ? '–' : x.toFixed(d));
let falhou = 0;
const igual = (nome, a, c) => { const df = Math.abs(a - c); if (df > 0.05) falhou++; linhas.push(`  ${nome.padEnd(36)} roteiro ${f(c).padStart(8)}   bancada ${f(a).padStart(8)}   dif ${df.toFixed(4)}${df > 0.05 ? '  <-- PASSA DA TOLERÂNCIA' : ''}`); };
const lado = (nome, a, c) => linhas.push(`  ${nome.padEnd(36)} roteiro ${c.padStart(14)}   bancada ${a.padStart(14)}   (definição diferente)`);
linhas.push(`Marcha: bancada (contas.js analisarMarcha) × roteiro do coordenador (marcha2.mjs), ${path.basename(arquivo)}; chão Walk ${VEL.Walk} m/s, Run ${VEL.Run} m/s (MovementRules.cs)`);
for (const clipe of ['Walk', 'Run']) {
  const m = analisarMarcha(h, clipe, VEL[clipe]), r = roteiro(clipe);
  linhas.push(`\n=== ${clipe}: ${m.ciclo} quadros no ciclo (${m.ciclo % 2 ? 'ímpar' : 'par'}), ${m.duracao.toFixed(3)} s`);
  for (const s of ['Left', 'Right']) {
    const nm = s === 'Left' ? 'esq' : 'dir';
    const curva = m.curva[s];
    igual(`${nm}: joelho mín. no ciclo (°)`, Math.min(...curva), r[s].min);
    igual(`${nm}: joelho máx. no ciclo (°)`, Math.max(...curva), r[s].max);
    igual(`${nm}: tranco (°/s)`, m.valores.tranco[s].v, r[s].vmax);
    igual(`${nm}: amostra do tranco`, m.valores.tranco[s].i, r[s].kv);
    lado(`${nm}: pé no chão (% do ciclo)`, f(m.valores.apoio_pct[s].v, 1), f(r[s].apoioPct, 1));
    lado(`${nm}: joelho no apoio mín..máx (°)`, `${f(m.valores.apoio_min[s].v, 1)}..${f(m.valores.apoio_max[s].v, 1)}`, `${f(r[s].apoioMin, 1)}..${f(r[s].apoioMax, 1)}`);
    lado(`${nm}: ponta no apoio (m/s)`, m.valores.deslize[s].txt.split(' (')[0].replace(/,/g, '.'), `${f(r[s].velMin)}..${f(r[s].velMax)}`);
    linhas.push(`  ${nm}: só na bancada: contato ${f(m.valores.contato[s].v, 1)}°, saída ${f(m.valores.saida[s].v, 1)}°, balanço ${f(m.valores.balanco[s].v, 1)}°, alcance ≥ 0,995 em ${f(m.valores.alcance[s].v, 1)}% do ciclo, deslize ${f(m.valores.deslize[s].v, 1)}%`);
  }
  igual('simetria do joelho (°)', m.valores.simetria_joelho.v, r.sim);
  igual('amostra da simetria', m.valores.simetria_joelho.i, r.kd);
  linhas.push(`  só na bancada: simetria do tornozelo ${f(m.valores.simetria_tornozelo.v)} cm`);
}
linhas.push(`\n${falhou ? `FALHOU: ${falhou} medida(s) de mesma definição passaram de 0,05` : 'OK: todas as medidas de mesma definição batem (tolerância 0,05)'}`);
const txt = linhas.join('\n');
console.log(txt);
mkdirSync(path.join(raiz, 'Tools', 'Bancada', 'saida'), { recursive: true });
writeFileSync(path.join(raiz, 'Tools', 'Bancada', 'saida', 'validacao_marcha.txt'), txt + '\n');
process.exit(falhou ? 1 : 0);
