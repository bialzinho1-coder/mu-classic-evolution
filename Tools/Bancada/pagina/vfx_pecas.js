// Bancada de Animação: o DESENHO das PEÇAS (F2-E3) no three.js. As contas são de peca.js; aqui só a malha e a matriz.
//
// Duas fontes, como no formato:
//   catálogo  um SUBSTITUTO de cada malha do catálogo (perfis/catalogo_pecas.json), feito com as mesmas medidas, os mesmos
//             eixos e a mesma divisão das fábricas de Vfx.cs (lidas, não copiadas em arquivo: a conta dos vértices está
//             repetida aqui e conferida em testes/validar_f2e3.mjs contra a esfera nominal e contra os números do .cs).
//             É um substituto: a bancada não tem os shaders do jogo (borda macia, miolo, frente do revelar).
//   arma      um clone() da arma montada na mão (a mesma malha e o mesmo material que a página já mostra), com a matriz da
//             conta: M·q = A + p + R_o·R_base·R_giro·(s·k·Pc·(q − pivô)).
// A primeira parte (substituto) é pura: roda no Node, sem three. A segunda (criarDesenhoPecas) recebe o THREE.
// O que o desenho NÃO imita: a mistura do jogo, o brilho (HDR), a borda e o miolo dos shaders vfx_brilho. O "revelar" é
// cortado por vértice (some o vértice cujo UV.y passa do valor); no jogo a frente é suave.

/** Em quantas fatias cada malha é dividida (os padrões das fábricas de Vfx.cs: segments = 64, 24, 24, 28; esfera 12 × 6). */
export const FATIAS = { anel: 64, faixa: 24, arco: 24, meia_lua: 28, esfera: { volta: 12, aneis: 6 } };
/** As tabelas das fábricas que não são parâmetro (Vfx.cs Lance, GroundStreak, Blade): onde, que largura e que alfa. */
export const TABELAS = {
  lanca: { ao_longo: [0, 0.3, 0.72, 0.88, 1], largura: [0.06, 0.5, 1, 0.62, 0.02], alfa: [0.15, 0.55, 1, 1, 1], altura: 0.55 },
  risco_chao: { ao_longo: [0, 0.15, 0.6, 0.9, 1], largura: [0.1, 0.7, 1, 0.6, 0.05] },
  // [x0, x1, largura em x0, largura em x1, alfa em x0, alfa em x1]: cabo, guarda, lâmina, ponta
  lamina: [[0, 0.16, 0.32, 0.32, 0.35, 0.45], [0.16, 0.21, 1, 1, 0.75, 0.75], [0.21, 0.84, 0.5, 0.42, 0.85, 1], [0.84, 1, 0.42, 0.02, 1, 1]],
  // a largura da meia-lua ao longo do arco (u de 0, cauda, a 1, cabeça): largura × sen(π·(0,92u + 0,04))^0,7 × (0,55 + 0,45u)
  meia_lua: { a: 0.92, b: 0.04, expoente: 0.7, c: 0.55, d: 0.45, alfa_base: 0.25, alfa_dentro: 0.08 },
};
/** A largura da meia-lua no ponto u do arco (para DENTRO do raio). */
export const larguraDaMeiaLua = (largura, u) => {
  const m = TABELAS.meia_lua;
  return largura * Math.pow(Math.sin(Math.PI * Math.min(1, Math.max(0, u * m.a + m.b))), m.expoente) * (m.c + m.d * u);
};

/**
 * O substituto de uma entrada do catálogo: triângulos soltos no espaço da malha (m, eixos da composição: a malha do jogo
 * usa os mesmos eixos locais). Devolve { p: [x, y, z, …] (3 por vértice), alfa: [a, …], v: [UV.y, …] } ou null (nome que
 * o catálogo não tem). par: { nome do parâmetro: valor } (peca.js parametrosDa).
 */
export function substituto(nome, par) {
  const p = [], alfa = [], v = [];
  const V = (q, a, vv) => { p.push(q[0], q[1], q[2]); alfa.push(a); v.push(vv); };
  // Vfx.cs Quad(a0, a1, b0, b1, v0, v1, c0, c1): (a0, a1, b0) e (a1, b1, b0); a cor e o UV.y são do lado (0 ou 1)
  const quad = (a0, a1, b0, b1, v0, v1, c0 = 1, c1 = 1) => { V(a0, c0, v0); V(a1, c0, v0); V(b0, c1, v1); V(a1, c0, v0); V(b1, c1, v1); V(b0, c1, v1); };
  const P = (r, a, y = 0) => [Math.cos(a) * r, y, Math.sin(a) * r];
  const arcoDe = (n, graus, f) => { const arc = graus * Math.PI / 180; for (let i = 0; i < n; i++) f(i / n, (i + 1) / n, (i / n) * arc, ((i + 1) / n) * arc); };
  switch (nome) {
    case 'esfera': {
      const { volta, aneis } = FATIAS.esfera, r = par.raio;
      const S = (i, j) => { const la = (j / (aneis + 1)) * Math.PI, lo = (i / volta) * 2 * Math.PI; return [r * Math.sin(la) * Math.cos(lo), r * Math.cos(la), r * Math.sin(la) * Math.sin(lo)]; };
      for (let j = 0; j <= aneis; j++) for (let i = 0; i < volta; i++) quad(S(i, j), S(i + 1, j), S(i, j + 1), S(i + 1, j + 1), j / (aneis + 1), (j + 1) / (aneis + 1));
      break;
    }
    case 'anel': {
      const r0 = par.raio - par.largura / 2, r1 = par.raio + par.largura / 2;
      arcoDe(FATIAS.anel, 360, (u0, u1, a0, a1) => quad(P(r0, a0), P(r1, a0), P(r0, a1), P(r1, a1), u0, u1));
      break;
    }
    case 'faixa':
      arcoDe(FATIAS.faixa, par.graus, (u0, u1, a0, a1) => quad(P(par.raio, a0), P(par.raio, a0, par.altura), P(par.raio, a1), P(par.raio, a1, par.altura), u0, u1, 1 - u0, 1 - u1));
      break;
    case 'arco': {
      const r0 = par.raio - par.largura / 2, r1 = par.raio + par.largura / 2;
      arcoDe(FATIAS.arco, par.graus, (u0, u1, a0, a1) => quad(P(r0, a0), P(r1, a0), P(r0, a1), P(r1, a1), u0, u1, 1 - u0, 1 - u1));
      break;
    }
    case 'meia_lua': {
      const m = TABELAS.meia_lua, W = (u) => larguraDaMeiaLua(par.largura, u);
      arcoDe(FATIAS.meia_lua, par.graus, (u0, u1, a0, a1) => {
        const h0 = m.alfa_base + (1 - m.alfa_base) * u0, h1 = m.alfa_base + (1 - m.alfa_base) * u1;
        V(P(par.raio - W(u0), a0), h0 * m.alfa_dentro, u0); V(P(par.raio, a0), h0, u0); V(P(par.raio - W(u1), a1), h1 * m.alfa_dentro, u1);
        V(P(par.raio, a0), h0, u0); V(P(par.raio, a1), h1, u1); V(P(par.raio - W(u1), a1), h1 * m.alfa_dentro, u1);
      });
      break;
    }
    case 'lanca': {
      const t = TABELAS.lanca, L = par.comprimento, w = par.largura;
      // as quatro quinas do losango: lado direito (+Z), cima, lado esquerdo, baixo; a altura é 0,55 da largura
      const quina = [[0, 0, 0.5], [0, t.altura / 2, 0], [0, 0, -0.5], [0, -t.altura / 2, 0]];
      const Q = (s, c) => [t.ao_longo[s] * L, quina[c][1] * t.largura[s] * w, quina[c][2] * t.largura[s] * w];
      for (let i = 0; i + 1 < t.ao_longo.length; i++) for (let k = 0; k < 4; k++) {
        const n = (k + 1) % 4;
        quad(Q(i, k), Q(i, n), Q(i + 1, k), Q(i + 1, n), t.ao_longo[i], t.ao_longo[i + 1], t.alfa[i], t.alfa[i + 1]);
      }
      break;
    }
    case 'lamina':
      for (const [x0, x1, w0, w1, a0, a1] of TABELAS.lamina) {
        const L = par.comprimento, w = par.largura;
        quad([x0 * L, 0, -w0 * w / 2], [x0 * L, 0, w0 * w / 2], [x1 * L, 0, -w1 * w / 2], [x1 * L, 0, w1 * w / 2], x0, x1, a0, a1);
      }
      break;
    case 'risco_chao': {
      const t = TABELAS.risco_chao, S = (k, lado) => [t.ao_longo[k] * par.comprimento, 0, lado * t.largura[k] * par.largura / 2];
      for (let i = 0; i + 1 < t.ao_longo.length; i++) quad(S(i, -1), S(i, 1), S(i + 1, -1), S(i + 1, 1), t.ao_longo[i], t.ao_longo[i + 1]);
      break;
    }
    default: return null;
  }
  return { p, alfa, v };
}

/**
 * A matriz do nó no espaço do MODELO da página (o grupo do herói, que já tem a escala 1,8): as 16 casas em LINHAS, como
 * o Matrix4.set do three. origem e colunas vêm de peca.js (m do jogo); escala = m do jogo por unidade do modelo.
 */
export const matrizDoNo = (origem, colunas, escala) => [
  colunas[0][0] / escala, colunas[1][0] / escala, colunas[2][0] / escala, origem[0] / escala,
  colunas[0][1] / escala, colunas[1][1] / escala, colunas[2][1] / escala, origem[1] / escala,
  colunas[0][2] / escala, colunas[1][2] / escala, colunas[2][2] / escala, origem[2] / escala,
  0, 0, 0, 1];

/** Como cada material do formato é desenhado aqui (o jogo: Vfx.Glow, Vfx.Glow(onTop: true), Vfx.Dark, o da arma). */
export const DESENHO_DO_MATERIAL = {
  brilho: { aditivo: true, por_cima: false },
  brilho_frente: { aditivo: true, por_cima: true },
  sombra: { aditivo: false, por_cima: false },
};

/**
 * O desenho. pai: o grupo dos efeitos (vfx.js). poe(lista, escala): lista de peças VISÍVEIS neste quadro,
 * { id, material, origem, colunas, opacidade, tint?: [r, g, b, 1], revelar?, catalogo?: { nome, par }, arma?: { objeto } }
 * (objeto: o Object3D da arma montada, que é clonado; null = não há o que desenhar).
 */
export function criarDesenhoPecas(THREE, pai) {
  const nos = new Map();               // id -> { chave, obj, mats: [materiais próprios], sub?: { alfa, v, cor } }
  function tira(id) {
    const n = nos.get(id);
    if (!n) return;
    pai.remove(n.obj);
    if (n.sub) n.obj.geometry.dispose();
    for (const m of n.mats) m.dispose();
    nos.delete(id);
  }
  function materialDoEfeito(material, comCorDoVertice) {
    const d = DESENHO_DO_MATERIAL[material] ?? DESENHO_DO_MATERIAL.brilho;
    return new THREE.MeshBasicMaterial({ vertexColors: comCorDoVertice, transparent: true, depthWrite: false, depthTest: !d.por_cima, side: THREE.DoubleSide,
      blending: d.aditivo ? THREE.AdditiveBlending : THREE.NormalBlending, toneMapped: false });
  }
  function fazCatalogo(pc) {
    const s = substituto(pc.catalogo.nome, pc.catalogo.par);
    if (!s) return null;
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(s.p), 3));
    g.setAttribute('color', new THREE.BufferAttribute(new Float32Array(s.alfa.length * 4).fill(1), 4).setUsage(THREE.DynamicDrawUsage));
    const mat = materialDoEfeito(pc.material, true), obj = new THREE.Mesh(g, mat);
    return { obj, mats: [mat], sub: { alfa: s.alfa, v: s.v, revelar: null } };
  }
  function fazArma(pc) {
    if (!pc.arma.objeto) return null;
    const obj = pc.arma.objeto.clone(true), mats = [];
    // cada cópia tem os SEUS materiais (a opacidade da cópia não mexe na arma da mão); a malha é a mesma (compartilhada)
    obj.traverse((o) => {
      if (!o.isMesh) return;
      const um = (m) => { const c = pc.material === 'proprio' ? m.clone() : materialDoEfeito(pc.material, false); c.transparent = true; mats.push(c); return c; };
      o.material = Array.isArray(o.material) ? o.material.map(um) : um(o.material);
      o.frustumCulled = false;
    });
    return { obj, mats, opacidades: pc.material === 'proprio' ? mats.map((m) => m.opacity) : null };
  }
  /** desenha as peças visíveis do quadro; as outras somem */
  function poe(lista, escala) {
    const vivos = new Set();
    for (const pc of lista) {
      const chave = pc.catalogo ? `c|${pc.material}|${pc.catalogo.nome}|${JSON.stringify(pc.catalogo.par)}` : `a|${pc.material}|${pc.arma.objeto?.uuid}`;
      let n = nos.get(pc.id);
      if (n && n.chave !== chave) { tira(pc.id); n = null; }
      if (!n) {
        n = pc.catalogo ? fazCatalogo(pc) : fazArma(pc);
        if (!n) continue;
        n.chave = chave;
        n.obj.name = 'Bancada_Peca_' + pc.id;
        n.obj.matrixAutoUpdate = false;
        n.obj.frustumCulled = false;
        n.obj.renderOrder = 13;
        pai.add(n.obj);
        nos.set(pc.id, n);
      }
      vivos.add(pc.id);
      n.obj.visible = true;
      n.obj.matrix.set(...matrizDoNo(pc.origem, pc.colunas, escala));
      n.obj.matrixWorldNeedsUpdate = true;
      const t = pc.tint ?? [1, 1, 1, 1];
      if (n.opacidades) n.mats.forEach((m, i) => { m.opacity = n.opacidades[i] * pc.opacidade; });
      else for (const m of n.mats) { m.color.setRGB(t[0], t[1], t[2]); m.opacity = pc.opacidade; }
      if (n.sub) {
        const rv = pc.revelar ?? 2;
        if (rv !== n.sub.revelar) {
          const C = n.obj.geometry.attributes.color;
          for (let i = 0; i < n.sub.alfa.length; i++) C.setW(i, n.sub.v[i] <= rv ? n.sub.alfa[i] : 0);
          C.needsUpdate = true;
          n.sub.revelar = rv;
        }
      }
    }
    for (const [id, n] of nos) if (!vivos.has(id)) n.obj.visible = false;
  }
  function esconder() { for (const n of nos.values()) n.obj.visible = false; }
  /** o que está desenhado agora (para a automação e os testes): [{ id, visivel, matriz (16, em linhas), opacidade }] */
  const estado = () => [...nos].map(([id, n]) => ({ id, visivel: n.obj.visible, chave: n.chave, matriz: [...n.obj.matrix.clone().transpose().elements], opacidade: n.mats[0]?.opacity ?? null }));
  return { poe, esconder, estado, tira };
}
