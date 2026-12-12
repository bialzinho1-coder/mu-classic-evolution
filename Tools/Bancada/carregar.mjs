// Bancada de Animação: carregar herói, armas e clipe NO NODE (sem tela), para a linha de comando (cli.mjs) e os testes.
// Usa as MESMAS contas da página (pagina/*.js) e o MESMO índice do servidor (servir.py indice(), lido por um Python
// isolado: as regras do jogo continuam lidas dos .cs num lugar só). Só lê: Client/ (modelos), Tools/Bancada/.

import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { Glb } from './pagina/glb.js';
import { prepararHeroi, verticesDaArma, quadrosDo } from './pagina/contas.js';
import { montar, origemDoClipe, clipeTocaNaPostura, impactoDe } from './pagina/montagem.js';
import { armasDaMontagem, eixoDaLamina, eixoDoArquivo } from './pagina/ancoras.js';
import { contexto } from './pagina/rastro.js';
import { ALVO_JOGO, alvoPadrao } from './pagina/composicao.js';
import { idleDaPostura, REGRAS } from './pagina/perfis.js';

export const AQUI = path.dirname(fileURLToPath(import.meta.url));
export const RAIZ = path.resolve(AQUI, '..', '..');
export const MODELOS = path.join(RAIZ, 'Client', 'Assets', 'Models');
export const HEROIS = { jogo: path.join(MODELOS, 'hero_knight.glb'), candidato: path.join(AQUI, 'saida', 'candidatos', 'hero_knight.glb') };
/**
 * As armas de cada postura para as medidas sem tela (a espada de uma mão 903; duas 903; a de duas mãos 904; "Punho", a
 * dos socos: as duas mãos vazias, como montagem.js montar() e o jogo dão desde a #216).
 */
export const ARMAS_DA_POSTURA = { '': [903, null], Dual: [903, 903], '2H': [904, null], Punho: [null, null] };

const buf = (f) => { const b = readFileSync(f); return b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength); };

/** O índice do servidor (servir.py indice()), com o candidato padrão em saida/candidatos. */
export function lerIndice() {
  const r = spawnSync('python', ['-I', '-B', '-c',
    'import json,sys; sys.path.insert(0, sys.argv[1]); import servir as S; S.CANDIDATO = (S.CANDIDATOS / "hero_knight.glb").resolve(); print(json.dumps(S.indice()))', AQUI],
  { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  if (r.status !== 0) throw new Error('não li o índice (servir.py): ' + (r.stderr || r.error?.message || '').slice(0, 400));
  return JSON.parse(r.stdout);
}

const herois = new Map();
/** O herói preparado (contas.js prepararHeroi), do jogo ou o candidato. */
export function heroi(modelo = 'jogo') {
  if (!HEROIS[modelo]) throw new Error('modelo: jogo ou candidato');
  if (!existsSync(HEROIS[modelo])) throw new Error(`não há o herói ${modelo} (${path.relative(RAIZ, HEROIS[modelo])})`);
  if (!herois.has(modelo)) herois.set(modelo, prepararHeroi(buf(HEROIS[modelo])));
  return herois.get(modelo);
}

const eixos = new Map();
const eixoDoModelo = (res) => {
  if (!eixos.has(res)) {
    const f = path.join(MODELOS, res.replace(/^res:\/\/Assets\/Models\//, ''));
    eixos.set(res, existsSync(f) ? eixoDaLamina(verticesDaArma(new Glb(buf(f)))) : null);
  }
  return eixos.get(res);
};
/**
 * Confere as armas pedidas antes de montar (a página monta qualquer id e cai na espada do arquivo; aqui é erro limpo):
 * a direita tem de ser item WeaponRight com modelo em aparencia.json; a esquerda, arma de mão esquerda com modelo ou escudo.
 */
export function conferirArmas(indice, direita, esquerda) {
  const it = (id) => (Object.hasOwn(indice.itens, String(id)) ? indice.itens[String(id)] : null);
  const temModelo = (id) => Object.hasOwn(indice.aparencia.armas, String(id)) && !!indice.aparencia.armas[String(id)].modelo;
  if (direita !== null) {
    const i = it(direita);
    if (!i) throw new Error(`a arma ${direita} não existe no catálogo (ItemCatalog.cs)`);
    if (i.slot !== 'WeaponRight') throw new Error(`o item ${direita} (${i.nome}) não é arma de mão direita (${i.slot})`);
    if (!temModelo(direita)) throw new Error(`a arma ${direita} (${i.nome}) não tem modelo em aparencia.json: a bancada mediria a espada do arquivo`);
  }
  if (esquerda !== null) {
    const i = it(esquerda);
    if (!i) throw new Error(`o item ${esquerda} não existe no catálogo (ItemCatalog.cs)`);
    const arma = indice.mao_esquerda_armas.includes(esquerda), escudo = Object.hasOwn(indice.aparencia.escudos, String(esquerda));
    if (!arma && !escudo) throw new Error(`o item ${esquerda} (${i.nome}) não vai na mão esquerda (nem arma de duas, nem escudo)`);
    if (arma && !temModelo(esquerda)) throw new Error(`a arma ${esquerda} (${i.nome}) não tem modelo em aparencia.json`);
    if (direita === null && arma) throw new Error('arma na esquerda sem arma na direita');
  }
}

/** As armas montadas como a página monta (montagem.js montar + ancoras.js armasDaMontagem). */
export function armasMontadas(indice, h, direita, esquerda) {
  conferirArmas(indice, direita, esquerda);
  const m = montar(indice, direita, esquerda);
  const ex = {};
  for (const r of [m.direita.modelo, m.esquerdaArma?.modelo]) if (r) ex[r] = eixoDoModelo(r);
  return { m, armas: armasDaMontagem(indice, m, h, ex, eixoDoArquivo(h)) };
}

/** O alvo da composição padrão (Game.cs: 2,0 m), ou com distância e raio trocados. */
export function alvo(distancia = ALVO_JOGO.distancia, raio = ALVO_JOGO.raio) {
  const a = alvoPadrao();
  a.distancia.valor = distancia; a.raio.valor = raio;
  return a;
}

/**
 * Tudo para medir um clipe: { h, ctx, m, armas, postura, nome, acerto (fração da regra), idle: {clip, nome} }.
 * O nome no jogo e a postura vêm de aparencia.json (origemDoClipe, com a postura das armas montadas na frente); o acerto,
 * da regra (impactoDe).
 */
export function golpe(indice, { clipe, direita = null, esquerda = null, modelo = 'jogo' }) {
  const h = heroi(modelo);
  if (!h.clipes[clipe]) throw new Error(`o clipe ${clipe} não existe no modelo ${modelo}`);
  const { m, armas } = armasMontadas(indice, h, direita, esquerda);
  const org = origemDoClipe(indice.aparencia, clipe, m.postura);
  const imp = impactoDe(indice, org.postura, org.nome, clipe);
  const { duracao } = quadrosDo(h, clipe);
  const nomeIdle = idleDaPostura(indice.aparencia, org.postura);
  return {
    h, m, armas, postura: org.postura, nome: org.nome, modelo, clipe, ids: { direita, esquerda },
    toca: clipeTocaNaPostura(indice.aparencia, clipe, m.postura, org),   // o jogo toca este clipe com estas armas?
    acerto: imp ? imp.fracao : null, acertoDe: imp?.de ?? null,
    ctx: contexto(h.sk, h.clipes[clipe], duracao, armas),
    idle: h.clipes[nomeIdle] ? { clip: h.clipes[nomeIdle], nome: nomeIdle } : null,
  };
}

/**
 * Os perfis de movimento de Tools/Bancada/perfis (Map nome -> perfil; sem o arquivo de regras gerais) e as regras gerais
 * (perfis/regras_do_jogo.json). O perfil de um clipe: o que lista o clipe em aplica_a.clipes.
 */
function arquivosDePerfil(formato) {
  const p = path.join(AQUI, 'perfis'), out = new Map();
  if (existsSync(p)) for (const f of readdirSync(p)) if (/^[A-Za-z0-9_-]{1,60}\.json$/.test(f) && f !== REGRAS + '.json') {
    const d = JSON.parse(readFileSync(path.join(p, f), 'utf8'));
    if ((d.formato ?? 'bancada-perfil') === formato) out.set(f.slice(0, -5), d);
  }
  return out;
}
/** Os perfis de MOVIMENTO (formato bancada-perfil). Rodada 8: o perfil de efeito e a tabela de correções ficam de fora. */
export const perfis = () => arquivosDePerfil('bancada-perfil');
/** Os perfis de EFEITO (formato bancada-perfil-efeito; rodada 8). */
export const perfisDeEfeito = () => arquivosDePerfil('bancada-perfil-efeito');
/** A tabela das correções conhecidas do ciclo (perfis/correcoes.json; rodada 8). Só leitura. */
export const correcoes = () => JSON.parse(readFileSync(path.join(AQUI, 'perfis', 'correcoes.json'), 'utf8'));
export const regras = () => JSON.parse(readFileSync(path.join(AQUI, 'perfis', REGRAS + '.json'), 'utf8'));
export const perfilDoClipe = (todos, clipe) => [...todos].find(([, p]) => p.aplica_a?.clipes?.includes(clipe)) || [null, null];
export const hoje = () => new Date().toISOString().slice(0, 10);
/** A pasta das composições (padrão Tools/Bancada/composicoes; --pasta troca, para teste e para ensaiar numa cópia). */
export const COMPOSICOES = path.join(AQUI, 'composicoes');
/** Onde o JOGO lê as composições exportadas (um arquivo por clipe real): o único lugar com este caminho (regra da #207). */
export const COMPOSICOES_DO_JOGO = path.join(RAIZ, 'Client', 'Assets', 'Efeitos', 'Composicoes');
/**
 * Onde o JOGO lê o efeito composto de uma HABILIDADE (F2-E5; um arquivo por habilidade, <id>.json; o jogo só o usa com a
 * chave MU_HABILIDADE_COMPOSTA ligada). O único lugar com este caminho; só a exportação (exportar.mjs) grava aqui.
 */
export const HABILIDADES_DO_JOGO = path.join(RAIZ, 'Client', 'Assets', 'Efeitos', 'Habilidades');
