// Bancada de Animação: o DESENHO dos efeitos da composição no three.js (as contas ficam em rastro.js e ancoras.js).
//
// O rastro é uma fita (tira de triângulos) por trilha, aditiva, sem escrever profundidade, com a cor por vértice e a
// opacidade da vida de cada amostra (rastro.js fita). As âncoras são pontos por cima de tudo, com o nome ao lado.
// Tudo fica dentro do grupo do herói (espaço do modelo; o grupo já tem a escala 1,8 e o giro).
// Rodada 6: o boneco de treino (formas simples feitas aqui, arte própria) com o contorno do corpo usado nas contas, e as
// partículas das rajadas (cubinhos aditivos, um por partícula, no tamanho da conta). A aparência não imita o jogo.
// F2-E1: a cor da fita vem de cores.js corDaFita (saturar, força e miolo: branco só para o lado da ponta, como o material
// do jogo). F2-E2: o MARCADOR do clarão, uma esfera do raio do alcance no ponto do disparo, na cor da luz, com a
// opacidade proporcional à energia. É um marcador: a bancada não ilumina a cena e não imita a luz do jogo.
// F2-E3: as peças (vfx_pecas.js): o substituto de cada malha do catálogo e o clone da arma montada, com a matriz de peca.js.

import { MAX_DESENHO } from './rajada.js';
import { corDaFita } from './cores.js';
import { criarDesenhoPecas } from './vfx_pecas.js';

/** O marcador do clarão: opacidade = energia × por_energia, presa a "max" (para a esfera não esconder o golpe). */
export const MARCADOR_DO_CLARAO = { por_energia: 0.12, max: 0.5 };

const hexRgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16) / 255);

export function criarDesenhoVfx(THREE, pai) {
  const grupo = new THREE.Group();
  grupo.name = 'Bancada_Efeitos';
  pai.add(grupo);
  const fitas = new Map();            // id -> Mesh
  const MAXP = 512;                    // pontos por fita (bem mais que persistência / PASSO)
  function malhaDaFita(id) {
    if (fitas.has(id)) return fitas.get(id);
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(MAXP * 2 * 3), 3).setUsage(THREE.DynamicDrawUsage));
    g.setAttribute('color', new THREE.BufferAttribute(new Float32Array(MAXP * 2 * 4), 4).setUsage(THREE.DynamicDrawUsage));
    const idx = [];
    for (let i = 0; i + 1 < MAXP; i++) { const a = i * 2; idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); }
    g.setIndex(idx);
    g.setDrawRange(0, 0);
    const mat = new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending, toneMapped: false });
    const m = new THREE.Mesh(g, mat);
    m.frustumCulled = false;
    m.renderOrder = 15;
    grupo.add(m);
    fitas.set(id, m);
    return m;
  }
  /** desenha as fitas: lista de { id, pontos }, com a trilha (cor, opacidade, força) por id. */
  function poeFitas(lista, trilhaDe) {
    const vivos = new Set();
    for (const f of lista) {
      const tr = trilhaDe(f.id), m = malhaDaFita(f.id);
      vivos.add(f.id);
      const P = m.geometry.attributes.position, C = m.geometry.attributes.color;
      const n = Math.min(MAXP, f.pontos.length);
      const { base: rgb, ponta: rgp } = corDaFita({ cor: tr.cor.valor, forca: tr.forca.valor, saturar: tr.saturar?.valor ?? false, miolo: tr.miolo?.valor ?? 0.3 });
      const op = tr.opacidade.valor;
      for (let i = 0; i < n; i++) {
        const p = f.pontos[f.pontos.length - n + i];
        P.setXYZ(i * 2, p.base[0], p.base[1], p.base[2]);
        P.setXYZ(i * 2 + 1, p.ponta[0], p.ponta[1], p.ponta[2]);
        C.setXYZW(i * 2, rgb[0], rgb[1], rgb[2], op * p.alfa * 0.25);
        C.setXYZW(i * 2 + 1, rgp[0], rgp[1], rgp[2], op * p.alfa);
      }
      P.needsUpdate = C.needsUpdate = true;
      m.geometry.setDrawRange(0, n >= 2 ? (n - 1) * 6 : 0);
      m.visible = n >= 2;
    }
    for (const [id, m] of fitas) if (!vivos.has(id)) m.visible = false;
  }

  // âncoras: pontos por cima de tudo, com o nome numa etiqueta da página
  const pg = new THREE.BufferGeometry();
  pg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(32 * 3), 3));
  const pontos = new THREE.Points(pg, new THREE.PointsMaterial({ size: 8, sizeAttenuation: false, color: 0x7ef0c8, depthTest: false, depthWrite: false, transparent: true }));
  pontos.renderOrder = 25;
  pontos.frustumCulled = false;
  pontos.visible = false;
  grupo.add(pontos);
  function poeAncoras(lista) {           // [{ id, p }] (p no espaço do modelo) ou nulo para esconder
    if (!lista) { pontos.visible = false; return; }
    const P = pg.attributes.position;
    const ok = lista.filter((a) => a.p).slice(0, 32);
    ok.forEach((a, i) => P.setXYZ(i, a.p[0], a.p[1], a.p[2]));
    P.needsUpdate = true;
    pg.setDrawRange(0, ok.length);
    pontos.visible = ok.length > 0;
  }
  /** o ponto do modelo na tela (px dentro do canvas) */
  const v = new THREE.Vector3();
  function naTela(p, camera, w, h) {
    v.set(p[0], p[1], p[2]);
    grupo.localToWorld(v);
    v.project(camera);
    return v.z > 1 ? null : [(v.x * 0.5 + 0.5) * w, (-v.y * 0.5 + 0.5) * h];
  }
  // ---- o boneco de treino (m do jogo ÷ escala = espaço do modelo) ------------------------------------------------------------
  const boneco = new THREE.Group();
  boneco.name = 'Bancada_Alvo';
  boneco.visible = false;
  grupo.add(boneco);
  let chaveBoneco = '';
  const palha = new THREE.MeshLambertMaterial({ color: 0xb89a5e }), madeira = new THREE.MeshLambertMaterial({ color: 0x6b4a2b });
  const contorno = new THREE.MeshBasicMaterial({ color: 0x7ef0c8, wireframe: true, transparent: true, opacity: 0.18, depthWrite: false });
  function limpaBoneco() { for (const c of [...boneco.children]) { boneco.remove(c); c.geometry?.dispose(); } }
  /** alvo da composição (ou null = esconder); escala: m do jogo por unidade do modelo */
  function poeAlvo(alvo, escala) {
    if (!alvo || alvo.tipo !== 'boneco' || !alvo.ligado) { boneco.visible = false; return; }
    const d = alvo.distancia.valor, l = alvo.lateral.valor, h = alvo.altura.valor, r = alvo.raio.valor;
    const chave = [d, l, h, r, escala].join('|');
    boneco.visible = true;
    if (chave === chaveBoneco) return;
    chaveBoneco = chave;
    limpaBoneco();
    const k = 1 / escala;
    const peca = (geo, mat, y) => { const m = new THREE.Mesh(geo, mat); m.position.set(0, y * k, 0); boneco.add(m); return m; };
    peca(new THREE.CylinderGeometry(r * 0.9 * k, r * 1.05 * k, 0.06 * k, 20), madeira, 0.03);                      // base no chão
    peca(new THREE.CylinderGeometry(r * 0.18 * k, r * 0.18 * k, h * 0.42 * k, 10), madeira, h * 0.21);             // poste
    peca(new THREE.CylinderGeometry(r * 0.92 * k, r * k, h * 0.42 * k, 20), palha, h * 0.63);                      // tronco
    peca(new THREE.CylinderGeometry(r * 1.02 * k, r * 1.02 * k, h * 0.04 * k, 20), madeira, h * 0.7);              // cinta no peito
    peca(new THREE.SphereGeometry(Math.min(r, h * 0.08) * k, 16, 10), palha, h * 0.92);                             // cabeça
    peca(new THREE.CylinderGeometry(r * k, r * k, h * k, 24, 1, true), contorno, h / 2);                            // o corpo das contas
    boneco.position.set(d * k, 0, l * k);
  }

  // ---- partículas: cubinhos instanciados, cor × opacidade (aditivo) ---------------------------------------------------------------
  const MAXI = MAX_DESENHO;           // o diagnóstico avisa quando a soma das quantidades passa disto (rajada.js)
  const cubo = new THREE.InstancedMesh(new THREE.BoxGeometry(1, 1, 1),
    new THREE.MeshBasicMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, toneMapped: false }), MAXI);
  cubo.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
  cubo.setColorAt(0, new THREE.Color(0, 0, 0));
  cubo.count = 0;
  cubo.frustumCulled = false;
  cubo.renderOrder = 16;
  grupo.add(cubo);
  const mat4 = new THREE.Matrix4(), cor = new THREE.Color();
  /** lista de { p (m do jogo), tam (m), cor [r,g,b], alfa }; escala: m do jogo por unidade do modelo */
  function poeParticulas(lista, escala) {
    const n = Math.min(MAXI, lista.length);
    for (let i = 0; i < n; i++) {
      const q = lista[i], t = Math.max(1e-4, q.tam / escala);
      mat4.makeScale(t, t, t).setPosition(q.p[0] / escala, q.p[1] / escala, q.p[2] / escala);
      cubo.setMatrixAt(i, mat4);
      cubo.setColorAt(i, cor.setRGB(q.cor[0] * q.alfa, q.cor[1] * q.alfa, q.cor[2] * q.alfa));
    }
    cubo.count = n;
    cubo.instanceMatrix.needsUpdate = true;
    if (cubo.instanceColor) cubo.instanceColor.needsUpdate = true;
  }

  // ---- clarões: o marcador (esfera do alcance, aditiva; a opacidade segue a energia) -------------------------------------------
  const luzes = [];                    // uma esfera por clarão desenhado, reaproveitadas
  const geoLuz = new THREE.SphereGeometry(1, 24, 12);
  /** lista de { p (m do jogo), alcance (m), cor [r,g,b], energia, aceso }; escala: m do jogo por unidade do modelo */
  function poeClaroes(lista, escala) {
    const acesos = lista.filter((c) => c && c.aceso && c.energia > 0);
    while (luzes.length < acesos.length) {
      const m = new THREE.Mesh(geoLuz, new THREE.MeshBasicMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, toneMapped: false, side: THREE.BackSide }));
      m.frustumCulled = false;
      m.renderOrder = 14;
      grupo.add(m);
      luzes.push(m);
    }
    luzes.forEach((m, i) => {
      const c = acesos[i];
      m.visible = !!c;
      if (!c) return;
      m.position.set(c.p[0] / escala, c.p[1] / escala, c.p[2] / escala);
      m.scale.setScalar(c.alcance / escala);
      m.material.color.setRGB(c.cor[0], c.cor[1], c.cor[2]);
      m.material.opacity = Math.min(MARCADOR_DO_CLARAO.max, c.energia * MARCADOR_DO_CLARAO.por_energia);
    });
  }

  // ---- peças (F2-E3): vfx_pecas.js ------------------------------------------------------------------------------------------
  const pecas = criarDesenhoPecas(THREE, grupo);

  function esconder() { for (const m of fitas.values()) m.visible = false; pontos.visible = false; boneco.visible = false; cubo.count = 0; for (const m of luzes) m.visible = false; pecas.esconder(); }
  return { grupo, poeFitas, poeAncoras, poeAlvo, poeParticulas, poeClaroes, poePecas: pecas.poe, pecasDesenhadas: pecas.estado, naTela, esconder };
}
