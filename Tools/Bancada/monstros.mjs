// Bancada de Animação: A CÁPSULA DO CLIQUE E O CORPO DOS MONSTROS DE LORENCIA (rodada 8), lidos do cliente (SÓ LEITURA).
//
// Client/Scripts/Game.cs, classe Monster: Looks[nome] = (arquivo, altura do rótulo, Radius, Height); Variants[nome] =
// (base, cor, Scale, ouro): a variação multiplica Radius e Height pela escala; Flyers[nome] = altura do voo (o corpo sobe,
// a cápsula não). A cápsula vai num StaticBody3D na ClickLayer: é a forma do CLIQUE (decisão #132), não a do corpo.
// Quem fica em Lorencia: Server/.../MonsterCatalog.cs LorenciaAreas. O corpo: a malha do .glb com a pele no 1º quadro do
// Idle, resumida num cilindro (raio = percentil 90 da distância dos vértices ao eixo; altura = a faixa real da malha).
// As distâncias (AttackRange, ChaseSlack) e a altura mínima da cápsula (raio × fator) vêm de perfis/regras_do_jogo.json.
//
// lerCliente(texto) e lerCena(texto) recebem o TEXTO do .cs/.tscn (o teste passa um falso); só arquivosDoCliente() lê disco.
// Valor que não é literal, ou monstro sem Looks: erro alto ("não consegui ler X em Game.cs"), nunca uma cápsula padrão.
//
// NÃO conferido: a escala com que o Godot importa o .glb do monstro (o .import); a conta usa as unidades do arquivo × Scale.

import { readFileSync, existsSync } from 'node:fs';
import path from 'node:path';
import * as L from './carregar.mjs';
import { Glb, Skeleton, skinVerts, apply } from './pagina/glb.js';
import { corpo, maisPerto } from './pagina/alvo.js';

export const GAME_CS = path.join(L.RAIZ, 'Client', 'Scripts', 'Game.cs');
export const GAME_TSCN = path.join(L.RAIZ, 'Client', 'Scenes', 'Game.tscn');
export const CATALOGO_CS = path.join(L.RAIZ, 'Server', 'src', 'MuClassicEvolution.Server.Persistence', 'MonsterCatalog.cs');
export const FORMATO = 'bancada-monstros';
const num = (x, d = 2) => (x === null || x === undefined ? '–' : x.toFixed(d).replace('.', ','));
const LIT = String.raw`([0-9]+(?:\.[0-9]+)?)f?`;
const linhaDe = (txt, i) => txt.slice(0, i).split('\n').length;

/** Os arquivos do cliente, como texto (a única leitura de disco do jogo aqui). */
export const arquivosDoCliente = () => ({ game: readFileSync(GAME_CS, 'utf8'), cena: readFileSync(GAME_TSCN, 'utf8'), catalogo: readFileSync(CATALOGO_CS, 'utf8') });

/**
 * Os números do cliente a partir do TEXTO de Game.cs: { looks, variantes, voo, click_layer: { valor, linha }, corpo_clique:
 * { linha, mascara } }. Toda entrada de Looks/Variants/Flyers tem de ser literal: senão, erro com o nome e a linha.
 */
export function lerCliente(cs) {
  const ini = cs.indexOf('private sealed class Monster'), fim = cs.indexOf('ShortStrikes', ini);
  if (ini < 0 || fim < 0) throw new Error('não consegui ler a classe Monster em Game.cs');
  const bloco = cs.slice(ini, fim);
  const pedaco = (nome) => { const a = bloco.indexOf(nome + ' = new()'); const b = bloco.indexOf('};', a); if (a < 0 || b < 0) throw new Error(`não consegui ler ${nome} em Game.cs`); return [bloco.slice(a, b), ini + a]; };
  const ler = (nome, re, faz) => {
    const [cru, base] = pedaco(nome), out = {};
    const txt = cru.replace(/\/\/[^\n]*/g, (x) => ' '.repeat(x.length));            // comentários fora, mesmas posições
    const ini = [...txt.matchAll(/\["([^"]+)"\]\s*=/g)];
    ini.forEach((e, i) => {
      const fimLinha = txt.indexOf('\n', e.index), prox = i + 1 < ini.length ? ini[i + 1].index : txt.length;
      const m = re.exec(txt.slice(e.index, Math.min(prox, fimLinha < 0 ? txt.length : fimLinha)).trim());
      if (!m) throw new Error(`não consegui ler ${nome}["${e[1]}"] em Game.cs:${linhaDe(cs, base + e.index)} (valor que não é literal)`);
      out[e[1]] = faz(m);
    });
    if (!Object.keys(out).length) throw new Error(`não consegui ler nenhuma entrada de ${nome} em Game.cs`);
    return out;
  };
  const looks = ler('Looks', new RegExp(String.raw`^\["[^"]+"\]\s*=\s*\("([a-z_0-9]*)",\s*${LIT},\s*${LIT},\s*${LIT}\)`), (m) => ({ arquivo: m[1], rotulo: +m[2], raio: +m[3], altura: +m[4] }));
  const variantes = ler('Variants', new RegExp(String.raw`^\["[^"]+"\]\s*=\s*\("([^"]+)",\s*(?:new Color\([^)]*\)|Colors\.\w+),\s*${LIT},\s*(true|false)\)`), (m) => ({ base: m[1], escala: +m[2], ouro: m[3] === 'true' }));
  const voo = ler('Flyers', new RegExp(String.raw`^\["[^"]+"\]\s*=\s*${LIT}\s*,?$`), (m) => +m[1]);
  const cl = /const\s+uint\s+ClickLayer\s*=\s*([0-9]+)\s*;/.exec(cs);
  if (!cl) throw new Error('não consegui ler ClickLayer em Game.cs');
  const corpoM = /new StaticBody3D \{ Name = owner is null[^\n]*CollisionLayer = ClickLayer, CollisionMask = ([0-9]+)/.exec(cs);
  if (!corpoM) throw new Error('não consegui ler o StaticBody3D do monstro (CollisionLayer = ClickLayer) em Game.cs');
  return { looks, variantes, voo, click_layer: { valor: Number(cl[1]), linha: linhaDe(cs, cl.index) }, corpo_clique: { linha: linhaDe(cs, corpoM.index), mascara: Number(corpoM[1]) } };
}

/** O nó Player de Game.tscn: { linha, collision_mask (null se a cena não diz: vale o padrão do Godot) }. */
export function lerCena(tscn) {
  const i = tscn.indexOf('[node name="Player" type="CharacterBody3D"');
  if (i < 0) throw new Error('não consegui ler o nó Player (CharacterBody3D) em Game.tscn');
  const j = tscn.indexOf('\n[', i + 1), corpoNo = tscn.slice(i, j < 0 ? undefined : j);
  const m = /collision_mask\s*=\s*([0-9]+)/.exec(corpoNo);
  return { linha: linhaDe(tscn, i), collision_mask: m ? Number(m[1]) : null };
}

/**
 * O que a leitura diz sobre herói × cápsula: texto com as linhas lidas (sem booleano). A máscara que importa é a do Player
 * (quem se move) contra a camada do monstro (ClickLayer).
 */
export function colisaoLida(cli, cena) {
  const mascara = cena.collision_mask, padrao = mascara === null;
  const m = padrao ? 1 : mascara, bate = (m & cli.click_layer.valor) !== 0;
  return `lido em Game.tscn:${cena.linha} (Player ${padrao ? 'sem collision_mask: vale o padrão do Godot, 1 — não está em arquivo do projeto' : `collision_mask = ${mascara}`}) ` +
    `e Game.cs:${cli.click_layer.linha} (ClickLayer = ${cli.click_layer.valor}) e Game.cs:${cli.corpo_clique.linha} (o corpo do monstro na ClickLayer): ` +
    `${m} & ${cli.click_layer.valor} = ${m & cli.click_layer.valor}, ${bate ? 'o herói BATE na cápsula' : 'o herói não bate na cápsula'}${padrao ? ' (se o padrão do Godot for 1)' : ''}; nenhum script muda a máscara do Player (procurado por CollisionMask/collision_mask no Client).`;
}

/** Os monstros de Lorencia (LorenciaAreas), do TEXTO de MonsterCatalog.cs: [{ nome, quantidade }] somados por nome. */
export function lorencia(cs) {
  const a = cs.indexOf('LorenciaAreas'), b = cs.indexOf('];', a);
  if (a < 0 || b < 0) throw new Error('não consegui ler LorenciaAreas em MonsterCatalog.cs');
  const out = new Map();
  for (const m of cs.slice(a, b).matchAll(/\("([^"]+)",\s*\d+,\s*\d+,\s*\d+,\s*\d+,\s*(\d+)\)/g)) out.set(m[1], (out.get(m[1]) || 0) + Number(m[2]));
  if (!out.size) throw new Error('não consegui ler nenhuma área de LorenciaAreas em MonsterCatalog.cs');
  return [...out].map(([nome, quantidade]) => ({ nome, quantidade }));
}

const percentil = (ordenado, p) => ordenado[Math.min(ordenado.length - 1, Math.max(0, Math.round(p * (ordenado.length - 1))))];
/**
 * O corpo da malha no 1º quadro do Idle (ou em descanso), com a pele como o jogo: distância dos vértices ao eixo vertical
 * (mediana, p90, máximo) e a faixa de altura (base, topo), nas unidades do arquivo.
 */
export function corpoDaMalha(arquivo) {
  const p = path.join(L.MODELOS, 'Monsters', arquivo + '.glb');
  if (!existsSync(p)) return null;
  const b = readFileSync(p), g = new Glb(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength));
  const pts = [];
  let pose = 'descanso';
  const sks = new Map();
  g.doc.nodes.forEach((nd, i) => {
    if (nd.mesh === undefined) return;
    const md = g.meshData(i);
    if (nd.skin !== undefined && md.J && md.W) {
      if (!sks.has(nd.skin)) {
        const sk = new Skeleton(g, nd.skin), clipes = g.clips(), idle = Object.keys(clipes).find((k) => /idle/i.test(k));
        if (idle) pose = `1º quadro de ${idle}`;
        sks.set(nd.skin, sk.skinMats(idle ? sk.fk(sk.sample(clipes[idle], 0)) : sk.restWorld));
      }
      pts.push(skinVerts(sks.get(nd.skin), md.P, md.J, md.W, Array.from({ length: md.n }, (_, k) => k)));
    } else {
      const M = g.nodeWorld(i), out = new Float64Array(md.P.length);
      for (let v = 0; v < md.P.length / 3; v++) out.set(apply(M, [md.P[v * 3], md.P[v * 3 + 1], md.P[v * 3 + 2]]), v * 3);
      pts.push(out);
    }
  });
  const rs = [];
  let ya = Infinity, yb = -Infinity;
  for (const v of pts) for (let i = 0; i < v.length; i += 3) { rs.push(Math.hypot(v[i], v[i + 2])); ya = Math.min(ya, v[i + 1]); yb = Math.max(yb, v[i + 1]); }
  rs.sort((x, y) => x - y);
  return { raio_mediana: percentil(rs, 0.5), raio_p90: percentil(rs, 0.9), raio_max: rs[rs.length - 1], base: ya, topo: yb, vertices: rs.length, pose };
}

/** Quais clipes encostam num cilindro (raio r, de y0 a y1, a dist m à frente): a parte que corta de alguma lâmina ≤ 0. */
function encostam(segs, clipes, dist, r, y0, y1) {
  const a = L.alvo(dist, r); a.altura.valor = y1 - y0;
  const k = corpo(a), baixa = (q) => [q[0], q[1] - y0, q[2]];
  return clipes.filter((c) => segs.some((s) => s.clipe === c && maisPerto(baixa(s.base), baixa(s.ponta), k).d <= 0));
}

/**
 * A tabela: por monstro de Lorencia, a cápsula do CLIQUE e o cilindro do CORPO (malha), e quantos golpes encostam em cada um
 * com o herói parado às distâncias das regras (do centro do monstro, como Game.cs mede). segs: [{ clipe, lado, base, ponta }]
 * = a parte que corta (0,35 à ponta) de cada lâmina no acerto da regra (cli.mjs alcance). regras: perfis/regras_do_jogo.json.
 * textos: arquivosDoCliente() (ou textos falsos no teste).
 */
export function tabelaMonstros(segs, regras = L.regras(), textos = arquivosDoCliente()) {
  const al = regras.alcance;
  if (!al || ![al.attack_range_m, al.chase_slack_m, al.capsula_altura_min_fator_raio].every((x) => typeof x === 'number' && x > 0)) throw new Error('perfis/regras_do_jogo.json sem o bloco alcance (attack_range_m, chase_slack_m, capsula_altura_min_fator_raio)');
  const dists = [Math.round((al.attack_range_m - al.chase_slack_m) * 1000) / 1000, al.attack_range_m];
  const chave = (d) => d.toFixed(1);
  const cli = lerCliente(textos.game), cena = lerCena(textos.cena), clipes = [...new Set(segs.map((s) => s.clipe))];
  const linhas = [];
  for (const { nome, quantidade } of lorencia(textos.catalogo)) {
    const vr = cli.variantes[nome], lk = cli.looks[vr ? vr.base : nome];
    if (!lk) throw new Error(`não consegui ler Looks["${vr ? vr.base : nome}"] em Game.cs (monstro ${nome} de Lorencia)`);
    const esc = vr ? vr.escala : 1, raio = lk.raio * esc, altura = Math.max(lk.altura * esc, raio * al.capsula_altura_min_fator_raio);
    const voo = cli.voo[nome] ?? cli.voo[vr?.base] ?? 0;
    const malha = corpoDaMalha(lk.arquivo);
    const capsula = {}, corpoT = {};
    const cil = malha && { raio_m: malha.raio_p90 * esc, base_m: malha.base * esc + voo, topo_m: malha.topo * esc + voo };
    for (const d of dists) {
      capsula[chave(d)] = encostam(segs, clipes, d, raio, 0, altura);
      if (cil) corpoT[chave(d)] = encostam(segs, clipes, d, cil.raio_m, cil.base_m, cil.topo_m);
    }
    linhas.push({ nome, quantidade, arquivo: lk.arquivo, escala: esc, voo_m: voo,
      capsula_do_clique: { raio_m: raio, altura_m: altura, de_m: 0, ate_m: altura },
      corpo: malha ? { ...cil, raio_mediana_m: malha.raio_mediana * esc, raio_p90_m: malha.raio_p90 * esc, raio_max_m: malha.raio_max * esc, vertices: malha.vertices, pose: malha.pose } : null,
      encostam_na_capsula: Object.fromEntries(dists.map((d) => [chave(d), capsula[chave(d)].length])),
      encostam_no_corpo: malha ? Object.fromEntries(dists.map((d) => [chave(d), corpoT[chave(d)].length])) : null,
      clipes: { capsula, corpo: corpoT } });
  }
  return {
    formato: FORMATO, versao: 1, total_golpes: clipes.length, distancias_m: dists, linhas,
    colisao_com_o_heroi: colisaoLida(cli, cena),
    nota: `Cápsula do clique: Game.cs Monster.Looks (× Scale da variação; altura ≥ raio × ${num(al.capsula_altura_min_fator_raio, 1)}), na ClickLayer (decisão #132): é a forma do CLIQUE. ` +
      'A bancada mede contra um cilindro com o raio e a altura da cápsula (a cápsula do jogo arredonda as pontas: perto do chão e do topo o cilindro é mais largo). ' +
      'Corpo: um cilindro tirado da malha com a pele no 1º quadro do Idle do .glb: raio = percentil 90 da distância dos vértices ao eixo vertical (a tabela mostra também a mediana e o máximo; o máximo mistura asa, braço e arma), altura = a faixa real da malha; no voador, a malha sobe o voo (a cápsula fica no chão). ' +
      `Distância do herói ao CENTRO do monstro (Game.cs: Flat(player).DistanceTo(Flat(target))): ${dists.map((d) => num(d, 1)).join(' e ')} m (perfis/regras_do_jogo.json alcance). ` +
      'Não conferido: a escala com que o Godot importa o .glb do monstro (a conta usa as unidades do arquivo × Scale); o balanço e o voo animados do jogo.',
  };
}
export function textoMonstros(t) {
  const [a, b] = t.distancias_m.map((d) => d.toFixed(1)), n = t.total_golpes;
  const L2 = [`| Monstro (Lorencia) | Qtd. | Cápsula do clique: raio × altura | Corpo (malha): raio p90 (mediana / máx.) · de–até | Voo | Encostam na cápsula a ${num(+a, 1)} m | a ${num(+b, 1)} m | Encostam no corpo a ${num(+a, 1)} m | a ${num(+b, 1)} m |`, '|---|---|---|---|---|---|---|---|---|'];
  for (const l of t.linhas) {
    const c = l.corpo ? `${num(l.corpo.raio_p90_m)} m (${num(l.corpo.raio_mediana_m)} / ${num(l.corpo.raio_max_m)}) · ${num(l.corpo.base_m)}–${num(l.corpo.topo_m)} m` : 'sem .glb';
    const k = l.encostam_na_capsula, o = l.encostam_no_corpo;
    L2.push(`| ${l.nome}${l.escala !== 1 ? ` (×${num(l.escala)})` : ''} | ${l.quantidade} | ${num(l.capsula_do_clique.raio_m)} × ${num(l.capsula_do_clique.altura_m)} m | ${c} | ${l.voo_m ? num(l.voo_m, 1) + ' m' : '–'} | ${k[a]} de ${n} | ${k[b]} de ${n} | ${o ? o[a] + ' de ' + n : '–'} | ${o ? o[b] + ' de ' + n : '–'} |`);
  }
  return `## Monstros de Lorencia: cápsula do clique × corpo, e golpes que encostam\n\n${t.nota}\n\nHerói × cápsula: ${t.colisao_com_o_heroi}\n\n${L2.join('\n')}\n`;
}
