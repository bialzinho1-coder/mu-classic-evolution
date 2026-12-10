// Bancada de Animação: a tela (three.js 0.170.0 pela rede, como o visualizador de Lorencia).
// As contas ficam em contas.js e as regras do jogo em montagem.js; aqui só se monta a cena, a interface e o registro.

import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { Glb, mul, inv, fromRows } from './glb.js';
import { FPS, prepararHeroi, formaDaArma, verticesDaArma, medirQuadro, poseNo, quadrosDo, analisarClipe, pontoDa, fmt } from './contas.js';
import * as R from './montagem.js';

const $ = (id) => document.getElementById(id);
const ESCALA = 1.8;                              // Game.cs: hero.Scale = 1,8
// A câmera do jogo (Game.cs UpdateCamera): CameraOffset = (6,5/√2; 8,5; 6,5/√2), mirando 1 m acima do herói,
// abertura de 45° (Game.tscn). De perto (zoom 0,3): 12° acima do chão, mirando 0,45 m mais alto.
const ARM = new THREE.Vector3(6.5 / Math.SQRT2, 7.5, 6.5 / Math.SQRT2);
const CAM_JOGO = { polar: Math.atan2(Math.hypot(ARM.x, ARM.z), ARM.y), azimute: Math.atan2(ARM.x, ARM.z), dist: ARM.length(), alvo: 1.0 };
const CAM_PERTO = { polar: Math.PI / 2 - (12 * Math.PI) / 180, azimute: CAM_JOGO.azimute, dist: ARM.length() * 0.3, alvo: 1.45 };

// ---- cena ---------------------------------------------------------------------------------------------------------------
const canvas = $('tela');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'default' });
renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.5));
renderer.outputColorSpace = THREE.SRGBColorSpace;
const scene = new THREE.Scene();
scene.background = new THREE.Color(0x1d2128);
const camera = new THREE.PerspectiveCamera(45, 1, 0.05, 200);
scene.add(new THREE.HemisphereLight(0xe8eef8, 0x3a352c, 1.6));
const sol = new THREE.DirectionalLight(0xfff3df, 2.0);
sol.position.set(3, 6, 4);
scene.add(sol);
const chao = new THREE.Mesh(new THREE.CircleGeometry(4, 48), new THREE.MeshBasicMaterial({ color: 0x262b33 }));
chao.rotation.x = -Math.PI / 2;
chao.position.y = -0.002;
scene.add(chao);
const grade = new THREE.GridHelper(8, 32, 0x59606c, 0x3a404a);
scene.add(grade);

const controls = new OrbitControls(camera, canvas);
controls.target.set(0, 1, 0);
camera.position.set(2.6, 1.9, 3.4);
controls.minDistance = 0.6;
controls.maxDistance = 20;
controls.update();

let sujo = true;
const redesenha = () => { sujo = true; };
controls.addEventListener('change', () => { if (typeof rotulosPelaDistancia === 'function') rotulosPelaDistancia(); redesenha(); });
function tamanho() {
  const r = $('cena').getBoundingClientRect();
  renderer.setSize(Math.max(1, r.width), Math.max(1, r.height), false);
  camera.aspect = Math.max(1, r.width) / Math.max(1, r.height);
  camera.updateProjectionMatrix();
  redesenha();
  desenhaMarcas();
}
window.addEventListener('resize', tamanho);
if (self.ResizeObserver) new ResizeObserver(() => tamanho()).observe(document.getElementById('cena'));

// o herói: giro (rumo para onde olha) -> modelo na escala do jogo. O modelo olha para +X; o giro de base o põe para +Z.
const giro = new THREE.Group();
giro.rotation.y = -Math.PI / 2;
scene.add(giro);
const heroi = new THREE.Group();
heroi.scale.setScalar(ESCALA);
giro.add(heroi);

// ---- estado -------------------------------------------------------------------------------------------------------------
const E = {
  indice: null, aprov: null, h: null, gltf: null, ossos: null, mixer: null, acao: null,
  arquivo: null, maoDir: null, maoEsq: null, escudo: null, suporteEscudo: null,
  armas: new Map(), formas: {}, direita: null, esquerda: null, m: null, contas: null,
  modoLista: 'postura', lista: [], atual: null, analise: null, cache: new Map(),
  t: 0, quadro: 0, tocando: false, vel: 1, n: 1, duracao: 1, impacto: null, rastro: null,
};
const carregando = (txt) => { $('estado').textContent = txt; $('carregando').hidden = !txt; };

// ---- leitura do .glb pelo three (as imagens entram por <img>, como no visualizador de Lorencia) ----------------------
function lerGltf(buffer, pasta) {
  const keep = self.createImageBitmap;
  try { self.createImageBitmap = undefined; } catch (e) { /* fica como está */ }
  const volta = () => { try { self.createImageBitmap = keep; } catch (e) { /* idem */ } };
  return new Promise((ok, erro) => new GLTFLoader().parse(buffer, pasta, (g) => { volta(); ok(g); }, (e) => { volta(); erro(e); }));
}
async function baixar(url) {
  const r = await fetch(url);
  if (!r.ok) throw new Error(`${url}: ${r.status}`);
  return r.arrayBuffer();
}
const m4 = (rows16) => new THREE.Matrix4().set(...rows16);      // matriz de linhas (glb.js) -> three

// ---- armas e escudos (Game.Weapons.cs: a malha do primeiro nó do .glb, sem o giro do nó) -------------------------------
async function modeloDe(res) {
  if (!res) return null;
  if (E.armas.has(res)) return E.armas.get(res);
  const url = R.endereco(res);
  const buf = await baixar(url);
  const forma = formaDaArma(verticesDaArma(new Glb(buf)));
  const g = await lerGltf(buf, url.slice(0, url.lastIndexOf('/') + 1));
  const no = g.scene.children[0];
  no.position.set(0, 0, 0); no.quaternion.identity(); no.scale.set(1, 1, 1);
  const item = { obj: no, copia: no.clone(), forma };   // a cópia vai na mão esquerda (duas armas iguais)
  E.armas.set(res, item);
  E.formas[res] = forma;
  return item;
}
function encaixa(suporte, obj, matriz) {
  suporte.clear();
  if (obj) suporte.add(obj);
  if (matriz) suporte.matrix.copy(matriz);
  suporte.matrixWorldNeedsUpdate = true;
}

async function aplicarMontagem() {
  const I = E.indice;
  const m = R.montar(I, E.direita, E.esquerda);
  carregando('Carregando a arma…');
  const [md, me, ms] = await Promise.all([modeloDe(m.direita.modelo), modeloDe(m.esquerdaArma?.modelo), modeloDe(m.escudo?.modelo)]);
  // direita: a arma da tabela com a pegada dela, ou a espada e o encaixe do arquivo
  E.maoDir.visible = m.direita.visivel;
  encaixa(E.maoDir, md ? md.obj : E.arquivo.obj,
    md && m.direita.pegada ? m4(fromRows(I.pegadas[m.direita.pegada].matriz)) : E.arquivo.encaixe);
  // esquerda: segunda arma (sem linha na tabela: a espada do arquivo)
  E.maoEsq.visible = !!m.esquerdaArma;
  encaixa(E.maoEsq, m.esquerdaArma ? (me ? me.copia : E.arquivo.copia) : null,
    m4(fromRows(I.pegadas[m.esquerdaArma?.pegada || I.aparencia.duas_armas?.pegada_esquerda || 'uma_mao_esquerda'].matriz)));
  // escudo no antebraço
  E.escudo.visible = !!(m.escudo && ms && m.escudo.visivel);
  encaixa(E.escudo, ms ? ms.obj : null, m4(mul(E.suporteEscudo, R.inclinacao(m.escudo?.inclinacao ?? R.ESCUDO.inclinacao))));
  E.m = m;
  E.contas = R.montagemDasContas(I, m, E.formas, E.h.arquivo, fromRows);
  const notas = [];
  if (m.escudo && !m.escudo.visivel) notas.push('o escudo some: arma de duas mãos não vai com escudo (o jogo também não mostra).');
  $('postura').innerHTML = `Postura: <b>${m.postura || 'de base'}</b>` +
    (m.direita.visivel && !m.direita.modelo ? ' · sem linha na tabela: a espada e o encaixe do arquivo' : '') +
    (notas.length ? '<br>' + notas.join('<br>') : '');
  E.cache.clear();
  montaLista();
  const manter = E.atual && E.lista.find((c) => c.nome === E.atual.nome);
  await escolherClipe(manter || E.lista.find((c) => c.nome === 'Idle') || E.lista[0]);
}

// ---- seletores ------------------------------------------------------------------------------------------------------------
function opcoes() {
  const I = E.indice, ap = I.aparencia;
  const nome = (id) => I.itens[id]?.nome || `item ${id}`;
  const arma = $('arma'), esq = $('esquerda');
  const dir = [['', 'Sem arma']];
  const ids = Object.keys(ap.armas).map(Number);
  if (!ids.includes(1) && I.itens[1]) ids.unshift(1);      // a arma inicial não tem linha: mostra a espada do arquivo
  for (const id of ids) dir.push([String(id), `${nome(id)} (${id})${R.ehDuasMaos(I, id) ? ' · duas mãos' : ''}${ap.armas[id] ? '' : ' · espada do arquivo'}`]);
  arma.innerHTML = dir.map(([v, t]) => `<option value="${v}">${t}</option>`).join('');
  arma.value = ap.armas['903'] ? '903' : ids[0] ? String(ids[0]) : '';
  esqOpcoes();
}
function esqOpcoes() {
  const I = E.indice, ap = I.aparencia;
  const nome = (id) => I.itens[id]?.nome || `item ${id}`;
  const dir = $('arma').value === '' ? null : Number($('arma').value);
  const duas = R.ehDuasMaos(I, dir);
  const par = dir === null || R.vaiNaEsquerda(I, dir);
  const linhas = ['<option value="">Vazia</option>'];
  const esc = Object.keys(ap.escudos).map(Number);
  linhas.push(`<optgroup label="Escudo">${esc.map((id) => `<option value="${id}" ${duas ? 'disabled' : ''}>${nome(id)} (${id})</option>`).join('')}</optgroup>`);
  const segundas = I.mao_esquerda_armas.filter((id) => I.itens[id] && (ap.armas[id] || id === 1));
  linhas.push(`<optgroup label="Segunda arma (duas armas)">${segundas.map((id) => `<option value="${id}" ${duas || !par ? 'disabled' : ''}>${nome(id)} (${id})</option>`).join('')}</optgroup>`);
  const antes = $('esquerda').value;
  $('esquerda').innerHTML = linhas.join('');
  const opt = [...$('esquerda').options].find((o) => o.value === antes && !o.disabled);
  $('esquerda').value = opt ? antes : '';
}
$('arma').addEventListener('change', () => { esqOpcoes(); lerSeletores(); });
$('esquerda').addEventListener('change', lerSeletores);
function lerSeletores() {
  E.direita = $('arma').value === '' ? null : Number($('arma').value);
  E.esquerda = $('esquerda').value === '' ? null : Number($('esquerda').value);
  aplicarMontagem().catch(falha);
}

// ---- lista de clipes -------------------------------------------------------------------------------------------------------
function estadoDe(clipe) {
  const regs = (E.aprov?.registros || []).filter((r) => r.clipe === clipe);
  return regs.length ? regs[regs.length - 1] : null;
}
function montaLista() {
  const nomes = E.indice.clipes.map((c) => c.nome).filter((n) => E.h.clipes[n]);
  E.lista = E.modoLista === 'todos' ? nomes.map((c) => ({ nome: c, clipe: c, todos: true }))
    : R.clipesDaPostura(E.indice.aparencia, E.m.postura, nomes);
  const ul = $('clipes');
  ul.innerHTML = '';
  for (const c of E.lista) {
    const li = document.createElement('li');
    const b = document.createElement('button');
    const st = estadoDe(c.clipe);
    b.innerHTML = `<span class="nome">${c.nome}${c.clipe !== c.nome ? ` <small>→ ${c.clipe}</small>` : ''}</span>` +
      `<span class="estado ${st ? st.veredito : ''}">${st ? st.veredito : 'sem veredito'}</span>`;
    b.setAttribute('aria-current', String(!!E.atual && E.atual.clipe === c.clipe && E.atual.nome === c.nome));
    b.addEventListener('click', () => { escolherClipe(c).catch(falha); fecharGavetas(); });
    li.appendChild(b);
    ul.appendChild(li);
  }
}
for (const [id, modo] of [['lista-postura', 'postura'], ['lista-todos', 'todos']]) {
  $(id).addEventListener('click', () => {
    E.modoLista = modo;
    $('lista-postura').setAttribute('aria-pressed', String(modo === 'postura'));
    $('lista-todos').setAttribute('aria-pressed', String(modo === 'todos'));
    montaLista();
  });
}

// ---- escolher e medir um clipe ---------------------------------------------------------------------------------------------
async function escolherClipe(c) {
  if (!c) return;
  E.atual = c;
  const clip = E.gltf.animations.find((a) => a.name === c.clipe);
  if (E.acao) E.acao.stop();
  E.acao = E.mixer.clipAction(clip);
  // uma vez só e parado no fim: a bancada põe o tempo à mão (no laço, o último quadro voltaria ao primeiro)
  E.acao.setLoop(THREE.LoopOnce, 1);
  E.acao.clampWhenFinished = true;
  E.acao.play();
  E.acao.paused = true;
  const { duracao, n } = quadrosDo(E.h, c.clipe);
  E.duracao = duracao; E.n = n;
  $('quadro').max = String(n - 1);
  // instante do acerto e rastro pela regra do jogo (na lista "todos", pela postura de onde o clipe vem)
  const org = c.todos ? R.origemDoClipe(E.indice.aparencia, c.clipe) : { postura: E.m.postura, nome: c.nome };
  E.impacto = R.impactoDe(E.indice, org.postura, org.nome, c.clipe);
  E.rastro = R.rastroDe(E.indice, org.postura, org.nome, c.clipe);
  montaLista();
  // medir (em pedaços, para a tela não travar), com cache por clipe e montagem
  const chave = `${c.clipe}|${E.direita}|${E.esquerda}`;
  let an = E.cache.get(chave);
  if (!an) {
    const quadros = [];
    for (let k = 0; k < n; k++) {
      quadros.push(medirQuadro(E.h, poseNo(E.h, c.clipe, k), E.contas));
      if (k % 12 === 11) { carregando(`Medindo ${c.clipe}… quadro ${k + 1} de ${n}`); await new Promise((r) => setTimeout(r, 0)); }
      if (E.atual !== c) return;              // trocou de clipe no meio
    }
    an = analisarClipe(E.h, c.clipe, E.contas, quadros);
    E.cache.set(chave, an);
  }
  E.analise = an;
  carregando('');
  montaPainel();
  irPara(0);
  $('gravado').textContent = '';
}

// ---- painel de avisos --------------------------------------------------------------------------------------------------------
const SEV = ['', 's1', 's2'];
function montaPainel() {
  const an = E.analise, box = $('medidas');
  box.innerHTML = '';
  const v = an.marcas.filter((s) => s === 2).length, a = an.marcas.filter((s) => s === 1).length;
  $('resumo').innerHTML = `${E.atual.clipe}: ${E.n} quadros · ${fmt(E.duracao, 3)} s<br>` +
    `<span style="color:var(--vermelho)">${v} com aviso vermelho</span> · <span style="color:var(--amarelo)">${a} com amarelo</span>` +
    (E.impacto ? `<br>Acerto do golpe: ${Math.round(E.impacto.fracao * 100)}% do clipe (quadro ${Math.round(E.impacto.fracao * E.duracao * FPS)})` : '');
  for (const m of an.medidas) {
    const d = document.createElement('div');
    d.className = 'medida';
    d.innerHTML = `<div class="linha1"><span>${m.nome}</span><span class="valor"></span></div><div class="extra"></div>` +
      `<button class="pior ${SEV[m.pior.sev]}">Pior: quadro ${m.pior.k} · ${fmt(m.pior.v)} ${m.un}${m.foraQuadros ? ` · ${m.foraQuadros} quadros com aviso` : ''}</button>` +
      `<details><summary>limite e origem</summary>${m.limite}.<br>Conta: ${m.origem}.</details>`;
    d.querySelector('.pior').addEventListener('click', () => { pausa(); irPara(m.pior.k); });
    m.el = d;
    box.appendChild(d);
  }
  desenhaMarcas();
}
function atualizaPainel() {
  const an = E.analise, k = E.quadro, q = an.quadros[k];
  for (const m of an.medidas) {
    const v = m.valores[k], s = m.sev[k];
    m.el.className = 'medida ' + SEV[s];
    const val = m.el.querySelector('.valor');
    val.className = 'valor ' + SEV[s];
    val.textContent = v === null || v === undefined ? '–' : `${fmt(v)} ${m.un}`;
    m.el.querySelector('.extra').textContent = m.extra ? m.extra(q) : '';
  }
}

// ---- destaque da junta com problema -------------------------------------------------------------------------------------
const bolas = [];
const bolaGeo = new THREE.SphereGeometry(0.045, 16, 12);
const corDe = { 1: new THREE.Color(0xe5c04a), 2: new THREE.Color(0xe5534b) };
function destaques() {
  for (const b of bolas) b.visible = false;
  if (!E.analise) return;
  const q = E.analise.quadros[E.quadro];
  heroi.updateMatrixWorld(true);
  let i = 0;
  for (const m of E.analise.medidas) {
    const s = m.sev[E.quadro];
    if (!s) continue;
    const p = pontoDa(m, q);
    if (!p) continue;
    if (!bolas[i]) {
      const b = new THREE.Mesh(bolaGeo, new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.85, depthTest: false }));
      b.renderOrder = 10; scene.add(b); bolas.push(b);
    }
    const b = bolas[i++];
    b.material.color.copy(corDe[s]);
    b.position.set(p[0], p[1], p[2]).applyMatrix4(heroi.matrixWorld);
    b.visible = true;
  }
}

// ---- tempo, quadros, teclas ------------------------------------------------------------------------------------------------
function irPara(k) {
  E.quadro = Math.max(0, Math.min(E.n - 1, k));
  E.t = Math.min(E.quadro / FPS, E.duracao);
  mostraQuadro();
}
function mostraQuadro() {
  if (E.acao) { E.acao.time = E.t; E.mixer.update(0); }
  $('quadro').value = String(E.quadro);
  $('onde').textContent = `quadro ${E.quadro} de ${E.n - 1} · ${fmt(E.t, 3)} s · ${Math.round((E.t / E.duracao) * 100)}%`;
  if (E.analise) { atualizaPainel(); destaques(); desenhaMarcas(); }
  redesenha();
}
function tocar() { E.tocando = true; $('tocar').textContent = 'Pausar'; relogio.getDelta(); }
function pausa() { E.tocando = false; $('tocar').textContent = 'Tocar'; irPara(Math.round(E.t * FPS)); }
$('tocar').addEventListener('click', () => (E.tocando ? pausa() : tocar()));
$('antes').addEventListener('click', () => { pausa(); irPara(E.quadro - 1); });
$('depois').addEventListener('click', () => { pausa(); irPara(E.quadro + 1); });
$('quadro').addEventListener('input', () => { pausa(); irPara(Number($('quadro').value)); });
for (const b of document.querySelectorAll('[data-vel]')) {
  b.addEventListener('click', () => {
    E.vel = Number(b.dataset.vel);
    document.querySelectorAll('[data-vel]').forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
  });
}
window.addEventListener('keydown', (e) => {
  if (e.target.closest && e.target.closest('textarea, select, input[type=text]')) return;
  if (e.key === 'ArrowLeft') { e.preventDefault(); pausa(); irPara(E.quadro - 1); }
  else if (e.key === 'ArrowRight') { e.preventDefault(); pausa(); irPara(E.quadro + 1); }
  else if (e.key === ' ') { e.preventDefault(); E.tocando ? pausa() : tocar(); }
});

// barra de marcas: aviso por quadro, acerto do golpe, rastro
function desenhaMarcas() {
  const c = $('marcas'), r = c.getBoundingClientRect(), dpr = Math.min(window.devicePixelRatio || 1, 2);
  c.width = Math.max(1, Math.round(r.width * dpr)); c.height = Math.round(22 * dpr);
  const g = c.getContext('2d');
  g.clearRect(0, 0, c.width, c.height);
  if (!E.analise) return;
  const n = E.n, w = c.width / n, x = (k) => (k + 0.5) * w;
  if (E.rastro) { g.fillStyle = 'rgba(122,167,217,.35)'; g.fillRect(E.rastro[0] * (n - 1) * w + w / 2, 0, (E.rastro[1] - E.rastro[0]) * (n - 1) * w, c.height); }
  E.analise.marcas.forEach((s, k) => {
    if (!s) return;
    g.fillStyle = s === 2 ? '#e5534b' : '#e5c04a';
    g.fillRect(k * w + 0.5, c.height * 0.3, Math.max(1.5 * dpr, w - 1), c.height * 0.7);
  });
  if (E.impacto) {
    g.fillStyle = '#d9a441';
    const xi = x(E.impacto.fracao * E.duracao * FPS);
    g.fillRect(xi - 1.5 * dpr, 0, 3 * dpr, c.height);
  }
  g.fillStyle = 'rgba(236,230,216,.9)';
  g.fillRect(x(E.quadro) - 1 * dpr, 0, 2 * dpr, c.height * 0.3);
}
$('marcas').addEventListener('click', (e) => {
  const r = $('marcas').getBoundingClientRect();
  pausa();
  irPara(Math.floor(((e.clientX - r.left) / r.width) * E.n));
});

// ---- veredito ------------------------------------------------------------------------------------------------------------
async function veredito(v) {
  if (!E.atual) return;
  const I = E.indice, nome = (id) => (id === null ? 'nada' : `${I.itens[id]?.nome || 'item'} (${id})`);
  const an = E.analise;
  const corpo = {
    clipe: E.atual.clipe, nome: E.atual.nome, postura: E.atual.todos ? R.origemDoClipe(I.aparencia, E.atual.clipe).postura : E.m.postura,
    arma: nome(E.direita), mao_esquerda: nome(E.esquerda), veredito: v, nota: $('nota').value,
    avisos: an.medidas.filter((m) => m.foraQuadros).map((m) => `${m.nome}: pior ${fmt(m.pior.v)} ${m.un} (q ${m.pior.k})`).join('; ') || 'nenhum',
  };
  $('gravado').textContent = 'Gravando…';
  try {
    const r = await fetch('/aprovar', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) });
    const d = await r.json();
    if (!r.ok) throw new Error(d.erro || r.status);
    E.aprov = await (await fetch('/aprovacoes.json', { cache: 'no-store' })).json();
    $('gravado').textContent = `${v === 'aprovado' ? 'Aprovado' : 'Reprovado'} e gravado (${d.registro.data}).`;
    $('nota').value = '';
    montaLista();
  } catch (err) {
    $('gravado').textContent = 'Não gravou: ' + (err.message || err);
  }
}
$('aprovar').addEventListener('click', () => veredito('aprovado'));
$('reprovar').addEventListener('click', () => veredito('reprovado'));

// ---- câmeras ---------------------------------------------------------------------------------------------------------------
function camera_(modo) {
  for (const [id, m] of [['cam-livre', 'livre'], ['cam-jogo', 'jogo'], ['cam-perto', 'perto']]) $(id).setAttribute('aria-pressed', String(m === modo));
  controls.enabled = modo === 'livre';
  if (modo !== 'livre') {
    const c = modo === 'jogo' ? CAM_JOGO : CAM_PERTO;
    controls.target.set(0, c.alvo, 0);
    camera.position.copy(controls.target).add(new THREE.Vector3().setFromSphericalCoords(c.dist, c.polar, c.azimute));
    camera.lookAt(controls.target);
  }
  controls.update();
  rotulosPelaDistancia();
  $('aviso-tela').textContent = modo === 'livre' ? 'Arraste para girar · roda/pinça para aproximar · botão direito para mover'
    : modo === 'jogo' ? 'Câmera do jogo: ângulo e distância de Game.cs (zoom normal)' : 'Câmera do jogo no zoom mais perto (0,3)';
  redesenha();
}
$('cam-livre').addEventListener('click', () => camera_('livre'));
$('cam-jogo').addEventListener('click', () => camera_('jogo'));
$('cam-perto').addEventListener('click', () => camera_('perto'));
$('girar').addEventListener('click', () => { giro.rotation.y += Math.PI / 4; destaques(); redesenha(); });

// ---- medidor de ângulos: transferidor no chão e arco em pé, presos ao rumo do herói ---------------------------------------------
// 0° = frente do herói; no chão, + = para a direita dele (como o "rumo" de medir_armas.py); no arco, + = para cima.
const medidor = new THREE.Group();
giro.add(medidor);
const RAIO = 1.3;
var rotulos = [];   // var: o laço da câmera pode chamar antes desta linha
// de longe (câmera do jogo) os números de 30 em 30 se amontoam: ficam só os de 90 em 90
function rotulosPelaDistancia() {
  const longe = camera.position.distanceTo(controls.target) > 5;
  for (const r of rotulos || []) r.visible = !longe || r.userData.graus % 90 === 0;
}
function rotulo(txt) {
  const c = document.createElement('canvas'); c.width = 128; c.height = 48;
  const g = c.getContext('2d');
  g.font = '600 30px system-ui, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle';
  g.lineWidth = 6; g.strokeStyle = 'rgba(18,20,24,.9)'; g.strokeText(txt, 64, 24);
  g.fillStyle = '#f1d38c'; g.fillText(txt, 64, 24);
  // tamanho fixo na tela (sizeAttenuation falso): o número se lê de perto e pela câmera do jogo
  const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c), depthTest: false, transparent: true, sizeAttenuation: false }));
  s.scale.set(0.1, 0.0375, 1); s.renderOrder = 6;
  return s;
}
function escala(dir, centro, passo, de, ate, nomeDe) {
  // dir(a) -> vetor unitário no ângulo a (graus); marcas a cada 5°, maiores a cada 15°, números a cada 30°
  const g = new THREE.Group(), pts = [];
  for (let a = de; a <= ate; a += 1) { const p = dir(a); pts.push(centro.clone().addScaledVector(p, RAIO)); }
  g.add(new THREE.Line(new THREE.BufferGeometry().setFromPoints(pts), new THREE.LineBasicMaterial({ color: 0xd9a441, transparent: true, opacity: 0.75 })));
  const marcas = [];
  for (let a = de; a <= ate; a += passo) {
    if (a === ate && ate - de === 360) continue;
    const p = dir(a), l = a % 15 === 0 ? 0.11 : 0.05;
    marcas.push(centro.clone().addScaledVector(p, RAIO), centro.clone().addScaledVector(p, RAIO - l));
    if (a % 30 === 0) { const r = rotulo(nomeDe(a)); r.position.copy(centro).addScaledVector(p, RAIO + 0.17); r.userData.graus = a; rotulos.push(r); g.add(r); }
  }
  g.add(new THREE.LineSegments(new THREE.BufferGeometry().setFromPoints(marcas), new THREE.LineBasicMaterial({ color: 0xd9a441, transparent: true, opacity: 0.75 })));
  return g;
}
const rad = (a) => (a * Math.PI) / 180;
// no espaço do giro o herói olha para +X e a direita dele é +Z (como no modelo)
const noChao = escala((a) => new THREE.Vector3(Math.cos(rad(a)), 0, Math.sin(rad(a))), new THREE.Vector3(0, 0.01, 0), 5, -180, 180,
  (a) => (a === 0 ? '0° frente' : a === 180 || a === -180 ? '180°' : `${a > 0 ? '+' : ''}${a}°`));
const deLado = escala((a) => new THREE.Vector3(Math.cos(rad(a)), Math.sin(rad(a)), 0), new THREE.Vector3(0, 1, 0), 5, -180, 180,
  (a) => (a === 0 ? '0°' : a === 90 ? '+90° cima' : a === -90 ? '-90° baixo' : a === 180 || a === -180 ? '180°' : `${a > 0 ? '+' : ''}${a}°`));
const deFrente = escala((a) => new THREE.Vector3(0, Math.sin(rad(a)), Math.cos(rad(a))), new THREE.Vector3(0, 1, 0), 5, -180, 180,
  (a) => (a === 0 ? '0° direita' : a === 90 ? '+90° cima' : a === -90 ? '-90° baixo' : a === 180 || a === -180 ? 'esquerda' : `${a > 0 ? '+' : ''}${a}°`));
deFrente.visible = false;
medidor.add(noChao, deLado, deFrente);
$('medidor').addEventListener('click', () => {
  medidor.visible = !medidor.visible;
  $('medidor').setAttribute('aria-pressed', String(medidor.visible));
  redesenha();
});
$('arco').addEventListener('click', () => {
  const lado = !deLado.visible;
  deLado.visible = lado; deFrente.visible = !lado;
  $('arco').textContent = lado ? 'Arco: de lado' : 'Arco: de frente';
  redesenha();
});

// ---- armadura, gavetas ------------------------------------------------------------------------------------------------------
function armadura(com) {
  E.gltf.scene.traverse((o) => {
    if (o.name.startsWith('Body_')) o.visible = !com;
    else if (o.name.startsWith('Set1_')) o.visible = com;
  });
  $('armadura').setAttribute('aria-pressed', String(com));
  redesenha();
}
$('armadura').addEventListener('click', () => armadura($('armadura').getAttribute('aria-pressed') !== 'true'));
function fecharGavetas() { for (const id of ['esq', 'dir']) $(id).classList.remove('aberto'); $('abre-esq').setAttribute('aria-expanded', 'false'); $('abre-dir').setAttribute('aria-expanded', 'false'); }
for (const [b, a, outro] of [['abre-esq', 'esq', 'dir'], ['abre-dir', 'dir', 'esq']]) {
  $(b).addEventListener('click', () => {
    const abrir = !$(a).classList.contains('aberto');
    $(outro).classList.remove('aberto');
    $(a).classList.toggle('aberto', abrir);
    $(b).setAttribute('aria-expanded', String(abrir));
  });
}

// ---- quadro a quadro ---------------------------------------------------------------------------------------------------------
const relogio = new THREE.Clock();
function laco() {
  requestAnimationFrame(laco);
  const dt = relogio.getDelta();
  if (E.tocando && E.acao) {
    E.t += dt * E.vel;
    if (E.t > E.duracao) E.t %= E.duracao;
    const k = Math.min(E.n - 1, Math.round(E.t * FPS));
    E.acao.time = E.t; E.mixer.update(0);
    if (k !== E.quadro) {
      E.quadro = k;
      $('quadro').value = String(k);
      $('onde').textContent = `quadro ${k} de ${E.n - 1} · ${fmt(E.t, 3)} s · ${Math.round((E.t / E.duracao) * 100)}%`;
      atualizaPainel(); destaques(); desenhaMarcas();
    }
    sujo = true;
  }
  if (!sujo) return;
  sujo = false;
  renderer.render(scene, camera);
}

function falha(err) {
  console.error(err);
  carregando('Não consegui: ' + (err && err.message ? err.message : err));
}

// ---- partida ---------------------------------------------------------------------------------------------------------------
async function partida() {
  tamanho();
  carregando('Lendo o índice…');
  const [indice, aprov] = await Promise.all([fetch('/indice.json').then((r) => r.json()), fetch('/aprovacoes.json', { cache: 'no-store' }).then((r) => r.json())]);
  E.indice = indice; E.aprov = aprov;
  carregando('Carregando o herói…');
  const buf = await baixar('/modelos/' + indice.heroi);
  E.h = prepararHeroi(buf);
  E.gltf = await lerGltf(buf, '/modelos/');
  heroi.add(E.gltf.scene);
  let pele = null;
  E.gltf.scene.traverse((o) => { if (o.isSkinnedMesh && !pele) pele = o; o.frustumCulled = false; });
  // os ossos na ordem das juntas da pele, a mesma de glb.js (Skeleton.names)
  E.ossos = Object.fromEntries(E.h.sk.names.map((nm, i) => [nm, pele.skeleton.bones[i]]));
  E.mixer = new THREE.AnimationMixer(E.gltf.scene);
  // a espada do arquivo (nó Weapon_*): vira o conteúdo do suporte da mão direita, com o encaixe dela guardado
  let arq = null;
  E.gltf.scene.traverse((o) => { if (!arq && o.name.startsWith('Weapon_')) arq = o; });
  arq.updateMatrix();
  const encaixe = arq.matrix.clone();
  arq.removeFromParent();
  arq.position.set(0, 0, 0); arq.quaternion.identity(); arq.scale.set(1, 1, 1);
  E.arquivo = { obj: arq, copia: arq.clone(), encaixe };
  const suporte = (osso, nome) => { const s = new THREE.Group(); s.name = nome; s.matrixAutoUpdate = false; E.ossos[osso].add(s); return s; };
  E.maoDir = suporte('RightHand', 'Bancada_MaoDireita');
  E.maoEsq = suporte('LeftHand', 'Bancada_MaoEsquerda');
  E.escudo = suporte('LeftForeArm', 'Bancada_Escudo');
  E.suporteEscudo = R.suporteDoEscudo(E.h.sk.restWorld, E.h.sk.index, ESCALA, inv, mul);
  armadura(false);
  opcoes();
  camera_('livre');
  E.direita = $('arma').value === '' ? null : Number($('arma').value);
  E.esquerda = null;
  await aplicarMontagem();
  laco();
}
partida().catch(falha);
