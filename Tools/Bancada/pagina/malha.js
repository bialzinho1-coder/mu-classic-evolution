// Bancada de Animação: vista de ESQUELETO, de PESOS e de DEFORMAÇÃO da malha (a tela; as contas ficam em esqueleto.js).
//
// Tudo desligado, nada disto roda: a página fica como antes. Esqueleto: linhas e juntas por cima do herói, sempre
// visíveis (sem teste de profundidade), perna esquerda azul e direita laranja. Pesos e deformação trocam o material das
// malhas visíveis por um de cores por vértice (a pele continua animada pela placa de vídeo); desligar devolve o original.
// A deformação é calculada na CPU (glb.js, a mesma conta do teste) só quando o quadro muda.

import { skinVerts } from './glb.js';
import * as K from './esqueleto.js';

const $ = (id) => document.getElementById(id);
const fmt = (v, d = 1) => (v === null || v === undefined || Number.isNaN(v) ? '–' : v.toFixed(d).replace('.', ','));
const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const sanitiza = (n) => n.replace(/\s/g, '_').replace(/[[\].:/]/g, '');   // o GLTFLoader limpa assim os nomes dos nós

/**
 * A: { THREE, scene, camera, canvas, modelo() -> {nome, md}, clipe() -> {nome, t} | null, modelos() -> {jogo, candidato},
 *      redesenha() }
 */
export function criarVistaMalha(A) {
  const { THREE } = A;
  const S = { esqueleto: false, raiox: false, pintura: '', junta: null, ultimo: null, custo: null, def: null };

  // ---- dados por modelo (preparados uma vez, só quando um modo pede) -------------------------------------------------------
  function dados(md) {
    if (md._malha) return md._malha;
    const malhas = K.malhasDaPele(md.h.g);
    // a malha do three de cada nó (uma por primitiva, na ordem), com o começo dela nos vértices do nó
    for (const m of malhas) {
      const o = md.gltf.scene.getObjectByName(sanitiza(m.nome)) || md.gltf.scene.getObjectByName(m.nome);
      const partes = [];
      if (o) {
        const lista = o.isSkinnedMesh ? [o] : o.children.filter((c) => c.isSkinnedMesh);
        let off = 0;
        lista.forEach((s, i) => { const n = s.geometry.attributes.position.count; if (n === m.prims[i]) partes.push({ obj: s, off, n }); off += n; });
      }
      m.partes = partes;
      m.raiz = o;
    }
    md._malha = { malhas, relatorio: K.relatorioEsqueleto(md.h.g, md.h.sk) };
    return md._malha;
  }
  const visivel = (o) => { for (let x = o; x; x = x.parent) if (!x.visible) return false; return true; };
  const malhasVisiveis = (md) => dados(md).malhas.filter((m) => m.partes.length && m.raiz && visivel(m.raiz));

  // ---- materiais: original, pintado, raio X ---------------------------------------------------------------------------------
  const pintado = new THREE.MeshLambertMaterial({ vertexColors: true });   // com luz, para a forma continuar legível
  const transp = new WeakMap();
  function comRaioX(mat) {
    if (Array.isArray(mat)) return mat.map(comRaioX);
    if (!transp.has(mat)) { const c = mat.clone(); c.transparent = true; c.opacity = 0.28; c.depthWrite = false; transp.set(mat, c); }
    return transp.get(mat);
  }
  function aplicaMateriais() {
    for (const md of Object.values(A.modelos())) {
      if (!md || !md._malha) continue;
      for (const m of md._malha.malhas) for (const p of m.partes) {
        if (!p.obj.userData.matOriginal) p.obj.userData.matOriginal = p.obj.material;
        const base = S.pintura ? pintado : p.obj.userData.matOriginal;
        p.obj.material = S.raiox ? comRaioX(base) : base;
      }
    }
  }
  function poeCores(m, cores) {
    for (const p of m.partes) {
      const g = p.obj.geometry;
      let at = g.getAttribute('color');
      if (!at || at.count !== p.n || at.itemSize !== 3) { at = new THREE.BufferAttribute(new Float32Array(p.n * 3), 3); g.setAttribute('color', at); }
      at.array.set(cores.subarray(p.off * 3, (p.off + p.n) * 3));
      at.needsUpdate = true;
    }
  }

  // ---- pintura ---------------------------------------------------------------------------------------------------------------
  function pinta() {
    const at = A.modelo();
    if (!at) return;
    aplicaMateriais();
    legenda();
    if (!S.pintura) { painelDeformacao(null); A.redesenha(); return; }
    const md = at.md, sk = md.h.sk;
    if (S.pintura === 'pernas') for (const m of malhasVisiveis(md)) poeCores(m, K.coresPernas(m, sk));
    else if (S.pintura === 'osso') {
      const j = S.junta !== null && sk.index[S.junta] !== undefined ? sk.index[S.junta] : sk.index.LeftUpLeg;
      for (const m of malhasVisiveis(md)) poeCores(m, K.coresOsso(m, j));
    } else if (S.pintura === 'deform') { S.ultimo = null; deforma(); }
    if (S.pintura !== 'deform') painelDeformacao(null);
    A.redesenha();
  }
  /** Deformação do quadro atual (só se o quadro mudou). */
  function deforma() {
    if (S.pintura !== 'deform') return;
    const at = A.modelo(), cl = A.clipe();
    if (!at || !cl || !at.md.h.clipes[cl.nome]) return;
    const chave = `${at.nome}|${cl.nome}|${cl.t.toFixed(5)}|${malhasVisiveis(at.md).map((m) => m.nome).join(',')}`;
    if (chave === S.ultimo) return;
    S.ultimo = chave;
    const t0 = performance.now();
    const md = at.md, sk = md.h.sk;
    const mats = sk.skinMats(sk.fk(sk.sample(md.h.clipes[cl.nome], cl.t)));
    const soma = { E: 0, D: 0, max: 1, min: 1, porMalha: [] };
    for (const m of malhasVisiveis(md)) {
      if (!m.arestas) { m.arestas = K.arestasDe(m); m.todos = Uint32Array.from({ length: m.n }, (_, k) => k); }
      const P = skinVerts(mats, m.P, m.J, m.W, m.todos);
      const d = K.deformacao(m, m.arestas, P);
      soma.E += d.E.fora; soma.D += d.D.fora; soma.max = Math.max(soma.max, d.todas.max); soma.min = Math.min(soma.min, d.todas.min);
      soma.porMalha.push({ nome: m.nome, E: d.E, D: d.D });
      m._cores = K.coresDeformacao(d.porVertice, m._cores);
      poeCores(m, m._cores);
    }
    S.custo = performance.now() - t0;
    painelDeformacao(soma);
    A.redesenha();
  }
  function painelDeformacao(s) {
    const box = $('deform-quadro');
    if (!s) { box.hidden = true; return; }
    box.hidden = false;
    const L = K.LIMITES_MALHA.deformacao;
    const cel = (n) => `<span class="s${K.sevDeformacao(n)}">${n}</span>`;
    box.innerHTML = `<b>Deformação neste quadro</b> (arestas &gt; ${fmt(L.estica)}× ou &lt; ${fmt(L.encolhe)}×, provisório): ` +
      `esquerda ${cel(s.E)} · direita ${cel(s.D)}; estica até ${fmt(s.max, 2)}×, encolhe até ${fmt(s.min, 2)}×.` +
      `<br><small>${s.porMalha.map((p) => `${esc(p.nome)}: E ${p.E.fora} (até ${fmt(p.E.max, 2)}×) · D ${p.D.fora} (até ${fmt(p.D.max, 2)}×)`).join('<br>')}` +
      `<br>conta: ${fmt(S.custo, 1)} ms por quadro (CPU, só quando o quadro muda)</small>`;
  }
  function legenda() {
    const el = $('legenda-malha');
    const L = K.LIMITES_MALHA.deformacao;
    const css = (c) => `rgb(${c.map((x) => Math.round(x * 255)).join(',')})`;
    if (!S.pintura) { el.hidden = true; return; }
    el.hidden = false;
    if (S.pintura === 'pernas') el.innerHTML = `<b>Pesos das pernas</b><br><i style="background:${css(K.COR.esquerda)}"></i>perna esquerda <i style="background:${css(K.COR.direita)}"></i>perna direita <i style="background:${css(K.COR.neutro)}"></i>resto<br><i style="background:${css(K.COR.alerta)}"></i>peso da perna do OUTRO lado (mais forte = mais peso)`;
    else if (S.pintura === 'osso') el.innerHTML = `<b>Peso de ${esc(S.junta || 'LeftUpLeg')}</b> (clique numa junta para trocar)<br><span class="grad" style="background:linear-gradient(90deg,${[0, 0.25, 0.5, 0.75, 1].map((w) => css(K.calor(w))).join(',')})"></span><br>0% · 50% · 100%`;
    else el.innerHTML = `<b>Deformação</b> (aresta no quadro ÷ no descanso; escala fixa)<br><span class="grad" style="background:linear-gradient(90deg,${[0.5, 0.6, 0.8, 1, 1.25, 1.5, 2].map((x) => css(K.corDeformacao(x))).join(',')})"></span><br>${fmt(L.escala_min)}× · ${fmt(L.encolhe)}× · 1× · ${fmt(L.estica)}× · ${fmt(L.escala_max)}×`;
  }

  // ---- esqueleto ---------------------------------------------------------------------------------------------------------------
  const grupo = new THREE.Group();
  grupo.renderOrder = 20;
  A.scene.add(grupo);
  const linhaMat = new THREE.LineBasicMaterial({ vertexColors: true, depthTest: false, depthWrite: false, transparent: true });
  const pontoMat = new THREE.PointsMaterial({ size: 7, sizeAttenuation: false, vertexColors: true, depthTest: false, depthWrite: false, transparent: true });
  let osso = null;   // { md, nomes, pais, linhas, pontos }
  const corOsso = (nm) => (K.ladoDoOsso(nm) === 'E' ? [0.35, 0.65, 1] : K.ladoDoOsso(nm) === 'D' ? [1, 0.6, 0.15] : [0.92, 0.92, 0.88]);
  function montaEsqueleto(md) {
    grupo.clear();
    const sk = md.h.sk, nomes = sk.names, pais = nomes.map((_, i) => sk.parent[i]);
    const pares = nomes.map((_, i) => i).filter((i) => pais[i] !== undefined && pais[i] !== null && pais[i] >= 0);
    const lg = new THREE.BufferGeometry();
    lg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(pares.length * 6), 3));
    lg.setAttribute('color', new THREE.BufferAttribute(Float32Array.from(pares.flatMap((i) => [...corOsso(nomes[i]), ...corOsso(nomes[i])])), 3));
    const pg = new THREE.BufferGeometry();
    pg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(nomes.length * 3), 3));
    pg.setAttribute('color', new THREE.BufferAttribute(Float32Array.from(nomes.flatMap((nm) => corOsso(nm))), 3));
    const linhas = new THREE.LineSegments(lg, linhaMat), pontos = new THREE.Points(pg, pontoMat);
    linhas.renderOrder = pontos.renderOrder = 20;
    linhas.frustumCulled = pontos.frustumCulled = false;
    grupo.add(linhas, pontos);
    osso = { md, nomes, pais, pares, linhas, pontos, mundo: nomes.map(() => new THREE.Vector3()) };
  }
  /** Antes de cada desenho: as juntas onde os ossos do three estão agora. */
  function antesDeDesenhar() {
    grupo.visible = S.esqueleto;
    if (!S.esqueleto) return;
    const at = A.modelo();
    if (!at) return;
    if (!osso || osso.md !== at.md) montaEsqueleto(at.md);
    at.md.gltf.scene.updateMatrixWorld(true);
    const P = osso.pontos.geometry.attributes.position, L = osso.linhas.geometry.attributes.position, C = osso.pontos.geometry.attributes.color;
    osso.nomes.forEach((nm, i) => { const b = at.md.ossos[nm]; if (b) b.getWorldPosition(osso.mundo[i]); P.setXYZ(i, osso.mundo[i].x, osso.mundo[i].y, osso.mundo[i].z);
      const c = nm === S.junta ? [1, 1, 1] : nm === S.sobre ? [1, 0.95, 0.4] : corOsso(nm); C.setXYZ(i, c[0], c[1], c[2]); });
    osso.pares.forEach((i, k) => { const a = osso.mundo[i], b = osso.mundo[osso.pais[i]]; L.setXYZ(k * 2, a.x, a.y, a.z); L.setXYZ(k * 2 + 1, b.x, b.y, b.z); });
    P.needsUpdate = L.needsUpdate = C.needsUpdate = true;
  }
  // nome da junta sob o mouse; clique escolhe a junta (mapa de calor "osso escolhido")
  const dica = $('dica-junta');
  function juntaEm(ev) {
    if (!S.esqueleto || !osso) return null;
    const r = A.canvas.getBoundingClientRect(), v = new THREE.Vector3();
    let melhor = null, dmin = 12;
    osso.mundo.forEach((p, i) => {
      v.copy(p).project(A.camera);
      if (v.z > 1) return;
      const x = (v.x * 0.5 + 0.5) * r.width, y = (-v.y * 0.5 + 0.5) * r.height;
      const d = Math.hypot(x - (ev.clientX - r.left), y - (ev.clientY - r.top));
      if (d < dmin) { dmin = d; melhor = { nome: osso.nomes[i], x, y }; }
    });
    return melhor;
  }
  let baixou = null;
  A.canvas.addEventListener('pointerdown', (ev) => { baixou = [ev.clientX, ev.clientY]; });
  A.canvas.addEventListener('pointermove', (ev) => {
    const j = juntaEm(ev);
    const antes = S.sobre;
    S.sobre = j ? j.nome : null;
    if (j) { dica.hidden = false; dica.textContent = j.nome + (K.ladoDoOsso(j.nome) ? (K.ladoDoOsso(j.nome) === 'E' ? ' (esquerda)' : ' (direita)') : ''); dica.style.left = `${j.x + 12}px`; dica.style.top = `${j.y - 8}px`; }
    else dica.hidden = true;
    if (antes !== S.sobre) A.redesenha();
  });
  A.canvas.addEventListener('pointerup', (ev) => {
    if (!baixou || Math.hypot(ev.clientX - baixou[0], ev.clientY - baixou[1]) > 4) return;
    const j = juntaEm(ev);
    if (!j) return;
    escolheJunta(j.nome);
  });
  function escolheJunta(nome) {
    S.junta = nome;
    $('junta-escolhida').value = nome;
    if (S.pintura === 'osso') pinta();
    $('junta-info').textContent = `Junta escolhida: ${nome}`;
    A.redesenha();
  }

  // ---- bloco "Esqueleto e malha" no painel (estático por modelo) ------------------------------------------------------------
  function montaBloco() {
    const ms = A.modelos(), nomes = ['jogo', 'candidato'].filter((n) => ms[n]);
    const R = Object.fromEntries(nomes.map((n) => [n, dados(ms[n]).relatorio]));
    const Lm = K.LIMITES_MALHA, dois = nomes.length > 1;
    const s = (sev, txt) => `<span class="s${sev}">${txt}</span>`;
    const linha = (rot, f, det = '') => `<div class="mlin"><details><summary><span>${rot}</span></summary>${det}</details><div class="cels ${dois ? '' : 'um'}">${nomes.map((n) => `<div>${dois ? `<span class="perna">${n}</span>` : ''}${f(R[n], n)}</div>`).join('')}</div></div>`;
    let html = '';
    html += linha('Juntas e peles', (r) => s(r.peles === 1 ? 0 : 1, `${r.juntas} juntas, ${r.peles} pele${r.peles > 1 ? 's' : ''}`));
    html += linha('Nomes repetidos', (r) => s(r.repetidos.length ? 2 : 0, r.repetidos.length ? esc(r.repetidos.join(', ')) : 'nenhum'), 'Dois nós com o mesmo nome confundem o osso que a malha segue.');
    html += linha('Ossos fora da pele', (r) => s(r.fora.length ? 1 : 0, r.fora.length ? esc(r.fora.join(', ')) : 'nenhum') + `<small> (raiz: ${esc(r.raizes.join(', ') || '–')})</small>`,
      'Nó sem malha que não é junta da pele nem pai delas. A raiz do esqueleto (pai das juntas) é normal.');
    html += linha('Descanso × ligação', (r) => s(r.descanso.max > Lm.descanso.vermelho ? 2 : r.descanso.max > Lm.descanso.amarelo ? 1 : 0, `${r.descanso.max.toExponential(1)} (${esc(r.descanso.osso)})`), Lm.descanso.motivo);
    html += linha('Simetria do descanso (pior junta)', (r) => { if (!r.simetria.length) return s(1, 'sem pares Left/Right'); const p = r.simetria.reduce((a, b) => (b.difCm > a.difCm ? b : a)); return s(p.difCm > Lm.simetria.vermelho_cm ? 2 : p.difCm > Lm.simetria.amarelo_cm ? 1 : 0, `${esc(p.osso)} ${fmt(p.difCm, 2)} cm`); },
      `${Lm.simetria.motivo} Amarelo &gt; ${fmt(Lm.simetria.amarelo_cm)} cm, vermelho &gt; ${fmt(Lm.simetria.vermelho_cm)} cm.<br>` +
      nomes.map((n) => `${n}: ` + R[n].simetria.map((x) => `${x.osso} ${fmt(x.difCm, 2)} (x ${fmt(x.dif[0], 2)}, y ${fmt(x.dif[1], 2)}, z ${fmt(x.dif[2], 2)})`).join('; ')).join('<br>'));
    const comPerna = [...new Set(nomes.flatMap((n) => R[n].malhas.filter((m) => m.errada.E.pernas + m.errada.D.pernas > 0).map((m) => m.nome)))];
    for (const nm of comPerna) {
      html += linha(`Perna errada: ${esc(nm)}`, (r) => {
        const m = r.malhas.find((x) => x.nome === nm);
        if (!m) return '–';
        return ['E', 'D'].map((sd) => s(K.sevPernaErrada(m.errada[sd]), `${sd} ${m.errada[sd].c15}/${m.errada[sd].c30}`)).join(' · ');
      }, `Vértices de um lado com peso da perna do outro lado: acima de 15% / acima de 30% (E = lado esquerdo, D = direito; vértice a menos de 1 cm do meio não conta). ` +
        `Amarelo: mais de ${Lm.perna_errada.amarelo_vertices} acima de 15%; vermelho: mais de ${Lm.perna_errada.vermelho_vertices} acima de 30% ou algum acima de 50% (provisório). ${Lm.perna_errada.motivo}<br>` +
        nomes.map((n) => { const m = R[n].malhas.find((x) => x.nome === nm); return m ? `${n}: ` + ['E', 'D'].map((sd) => { const o = m.errada[sd]; return `${sd} ${o.pernas} vértices de perna; >5% ${o.c05}, >15% ${o.c15}, >30% ${o.c30}, >50% ${o.c50}` + (o.faixa ? ` (altura ${fmt(o.faixa.y[0], 0)}–${fmt(o.faixa.y[1], 0)} cm do modelo, até ${fmt(o.faixa.meio, 1)} cm do meio)` : ''); }).join('; ') : ''; }).join('<br>'));
    }
    $('malha-tab').innerHTML = html;
    const at = A.modelo();
    $('malha-nota').textContent = at ? `Malhas visíveis agora: ${malhasVisiveis(at.md).map((m) => m.nome).join(', ') || '–'} ("Armadura 1" troca o corpo-base pelo conjunto 1).` : '';
    // lista das juntas para o "osso escolhido"
    if (at) {
      const sel = $('junta-escolhida');
      if (sel.options.length !== at.md.h.sk.names.length) sel.innerHTML = at.md.h.sk.names.map((n) => `<option>${esc(n)}</option>`).join('');
      sel.value = S.junta || 'LeftUpLeg';
    }
  }
  $('junta-escolhida').addEventListener('change', () => escolheJunta($('junta-escolhida').value));

  // ---- botões ---------------------------------------------------------------------------------------------------------------
  function estadoBotoes() {
    $('esqueleto').setAttribute('aria-pressed', String(S.esqueleto));
    $('raiox').setAttribute('aria-pressed', String(S.raiox));
    $('pintura').value = S.pintura;
  }
  const api = {
    esqueleto(on = !S.esqueleto) { S.esqueleto = on; if (!on) { dica.hidden = true; S.sobre = null; } estadoBotoes(); A.redesenha(); },
    raiox(on = !S.raiox) { S.raiox = on; const at = A.modelo(); if (at) dados(at.md); aplicaMateriais(); estadoBotoes(); A.redesenha(); },
    pintar(m) { S.pintura = m; estadoBotoes(); pinta(); },
    cicloPesos() { api.pintar(S.pintura === '' || S.pintura === 'deform' ? 'pernas' : S.pintura === 'pernas' ? 'osso' : ''); },
    deformacao() { api.pintar(S.pintura === 'deform' ? '' : 'deform'); },
    /** trocou o modelo, a armadura ou o clipe: refaz o que estiver ligado */
    refaz() { if (S.pintura || S.raiox) { const at = A.modelo(); if (at) dados(at.md); aplicaMateriais(); pinta(); } $('malha-bloco').hidden = false; montaBloco(); },
    aoMudarQuadro() { if (S.pintura === 'deform') deforma(); },
    antesDeDesenhar,
    montaBloco,
  };
  $('esqueleto').addEventListener('click', () => api.esqueleto());
  $('raiox').addEventListener('click', () => api.raiox());
  $('pintura').addEventListener('change', () => api.pintar($('pintura').value));
  return api;
}
