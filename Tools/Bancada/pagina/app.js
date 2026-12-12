// Bancada de Animação: a tela (three.js 0.170.0 pela rede, como o visualizador de Lorencia).
// As contas ficam em contas.js e as regras do jogo em montagem.js; aqui só se monta a cena, a interface e o registro.

import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { Glb, mul, inv, fromRows, poseNosOssos } from './glb.js';
import { FPS, prepararHeroi, formaDaArma, verticesDaArma, medirQuadro, poseNo, quadrosDo, analisarClipe, pontoDa, fmt,
  tipoDeMarcha, analisarMarcha, LINHAS_MARCHA, REF_JOELHO, refJoelho } from './contas.js';
import * as R from './montagem.js';
import { criarPainelVideo } from './video.js';
import { criarVistaMalha } from './malha.js';
import { criarEfeitos } from './trilhas.js';
import { criarGolpe } from './golpe_tela.js';
import { criarAutomacao } from './automacao.js';
import { eixoDaLamina } from './ancoras.js';
import { validar as validarComposicao } from './composicao.js';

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
  const r = $('vista').getBoundingClientRect();    // a vista 3D (com o vídeo lado a lado, só a metade dela)
  renderer.setSize(Math.max(1, r.width), Math.max(1, r.height), false);
  camera.aspect = Math.max(1, r.width) / Math.max(1, r.height);
  camera.updateProjectionMatrix();
  redesenha();
  desenhaMarcas();
  if (typeof desenhaJoelho === 'function' && E.analise) desenhaJoelho();
}
window.addEventListener('resize', tamanho);
if (self.ResizeObserver) new ResizeObserver(() => tamanho()).observe(document.getElementById('vista'));

// o herói: giro (rumo para onde olha) -> modelo na escala do jogo. O modelo olha para +X; o giro de base o põe para +Z.
const giro = new THREE.Group();
giro.rotation.y = -Math.PI / 2;
scene.add(giro);
const heroi = new THREE.Group();
heroi.scale.setScalar(ESCALA);
giro.add(heroi);

// ---- estado -------------------------------------------------------------------------------------------------------------
const E = {
  indice: null, aprov: null, h: null, gltf: null, ossos: null, acao: null,
  arquivo: null, maoDir: null, maoEsq: null, escudo: null, suporteEscudo: null,
  armas: new Map(), formas: {}, eixos: {}, direita: null, esquerda: null, m: null, contas: null,
  modoLista: 'postura', lista: [], atual: null, analise: null, cache: new Map(),
  t: 0, quadro: 0, tocando: false, vel: 1, n: 1, duracao: 1, impacto: null, rastro: null,
  // antes e depois: cada modelo carregado (jogo, candidato) com o herói, a cena, os ossos e os suportes dele
  modelos: {}, modelo: 'jogo', marcha: null, cacheMarcha: new Map(), armaduraCom: false,
};
var V = null;
var M = null;            // esqueleto, pesos e deformação (malha.js); criado na partida
var F = null;            // composição de efeitos (trilhas.js); criado na partida
var Gp = null;           // medidas do golpe (golpe_tela.js, rodada 7); criado na partida, desligado até G
var R8 = null;           // rodada 8 (automacao.js): golpe + efeitos, captura, versões, estado, ciclo; só roda quando chamado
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
  const verts = verticesDaArma(new Glb(buf));
  const forma = formaDaArma(verts);
  E.eixos[res] = eixoDaLamina(verts);       // a lâmina como o jogo a vê (WeaponTrail.BladeAxis), para as âncoras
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

async function aplicarMontagem(fracao = null) {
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
  if (E.cache.size > 40) E.cache.clear();     // a chave já traz modelo, clipe e as duas mãos: só limpa para não crescer sem fim
  montaLista();
  const manter = E.atual && E.lista.find((c) => c.nome === E.atual.nome);
  await escolherClipe(manter || E.lista.find((c) => c.nome === 'Idle') || E.lista[0], manter ? fracao : null);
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
    const refs = V ? V.paresDo(c.clipe) : 0;
    b.innerHTML = `<span class="nome">${c.nome}${c.clipe !== c.nome ? ` <small>→ ${c.clipe}</small>` : ''}${refs ? `<span class="refv" title="tem vídeo de referência ligado">▶ vídeo${refs > 1 ? ' ×' + refs : ''}</span>` : ''}</span>` +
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
async function escolherClipe(c, fracao = null) {
  if (!c) return;
  const outroClipe = !E.atual || E.atual.clipe !== c.clipe;
  E.atual = c;
  // o clipe em cena: a pose vem de poeOssos (glb.js, a mesma conta do Node); a animação do three (mixer) não é usada: ela tem conta própria
  E.acao = E.h.clipes[c.clipe];
  const { duracao, n } = quadrosDo(E.h, c.clipe);
  E.duracao = duracao; E.n = n;
  $('quadro').max = String(n - 1);
  // instante do acerto e rastro pela regra do jogo (na lista "todos", pela postura de onde o clipe vem)
  const org = c.todos ? R.origemDoClipe(E.indice.aparencia, c.clipe, E.m.postura) : { postura: E.m.postura, nome: c.nome };
  E.impacto = R.impactoDe(E.indice, org.postura, org.nome, c.clipe);
  E.rastro = R.rastroDe(E.indice, org.postura, org.nome, c.clipe);
  montaLista();
  // medir (em pedaços, para a tela não travar), com cache por clipe e montagem
  const chave = `${E.modelo}|${c.clipe}|${E.direita}|${E.esquerda}`;
  let an = E.cache.get(chave);
  if (!an) {
    // a análise que está aí é de outro clipe ou montagem: tocando, o laço leria quadros que ela não tem (E.n já é o novo)
    E.analise = null;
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
  E.marcha = marchaDoClipe(c.clipe);
  carregando('');
  montaPainel();
  if (fracao === null) irPara(0);
  else { E.t = Math.min(fracao * E.duracao, E.duracao); E.quadro = Math.min(E.n - 1, Math.round(E.t * FPS)); mostraQuadro(); }
  $('gravado').textContent = '';
  botaoModelo();
  if (V && outroClipe) V.aoTrocarClipe();
  if (F) F.aoMontar();
  if (Gp) Gp.aoMontar().catch(falha);
}

// ---- marcha (Walk*, Run*): as contas de contas.js para o jogo e, se houver, para o candidato --------------------------------
function velocidadeDo(tipo) {
  const v = E.indice.velocidades?.[tipo];
  return v ? (v.jogo ?? v.gerador ?? null) : null;
}
function marchaDe(modelo, clipe) {
  const md = E.modelos[modelo];
  if (!md || !md.h.clipes[clipe]) return null;
  const chave = `${modelo}|${clipe}`;
  if (!E.cacheMarcha.has(chave)) E.cacheMarcha.set(chave, analisarMarcha(md.h, clipe, velocidadeDo(tipoDeMarcha(clipe))));
  return E.cacheMarcha.get(chave);
}
function marchaDoClipe(clipe) {
  if (!tipoDeMarcha(clipe)) return null;
  return { jogo: marchaDe('jogo', clipe), candidato: marchaDe('candidato', clipe) };
}
const marchaAtiva = () => (E.marcha ? E.marcha[E.modelo] : null);

const COR_PERNA = { Left: '#7aa7d9', Right: '#e59a4b' };
function montaMarcha() {
  const box = $('marcha'), mm = E.marcha;
  box.hidden = !mm;
  if (!mm) return;
  const tipo = tipoDeMarcha(E.atual.clipe), base = mm.jogo || mm.candidato;
  const temCand = !!mm.candidato && !!mm.jogo;
  const vv = E.indice.velocidades?.[tipo];
  const difere = vv && vv.jogo !== null && vv.gerador !== null && vv.jogo !== vv.gerador;
  $('marcha-nota').innerHTML = `${tipo === 'Walk' ? 'Andar' : 'Corrida'}: ${base.M} amostras por ciclo (entre as chaves). ` +
    `Chão a ${vv ? fmt(velocidadeDo(tipo), 1) : '?'} m/s (MovementRules)` + (difere ? ` <b style="color:var(--amarelo)">o gerador usa ${fmt(vv.gerador, 1)} m/s</b>` : '') +
    '. "Gente (fonte)" = marcha humana com fonte escrita (P9, P10 de Documentation/Producao/LEIA.md); "proposta da bancada (sem fonte)" = valor da bancada. Nada disso é regra do projeto; todos os limites de marcha são provisórios.';
  $('joelho-legenda').innerHTML = `<span><i class="linha" style="border-color:${COR_PERNA.Left}"></i>esquerdo</span>` +
    `<span><i class="linha" style="border-color:${COR_PERNA.Right}"></i>direito</span>` +
    (temCand ? '<span><i class="trac" style="border-color:#a59d8c"></i>jogo</span><span><i class="linha" style="border-color:#a59d8c"></i>candidato</span>' : '') +
    `<span><i style="background:rgba(165,157,140,.35)"></i>${REF_JOELHO[tipo].fonte ? `gente (${REF_JOELHO[tipo].fonte})` : 'proposta da bancada (sem fonte)'}</span>`;
  const tab = $('marcha-tab');
  const modelos = temCand ? ['jogo', 'candidato'] : [mm.jogo ? 'jogo' : 'candidato'];
  tab.className = '';
  let html = '';
  for (const lin of LINHAS_MARCHA) {
    const lim = base.limites[lin.id];
    const cel = (modelo, perna) => {
      const m = mm[modelo];
      const r = perna ? m.valores[lin.id][perna] : m.valores[lin.id];
      const txt = r.v === null || r.v === undefined ? '–' : lin.id === 'impar' ? `${r.v} (${r.txt})` : `${fmt(r.v, lin.id === 'tranco' ? 0 : 1)}${lin.un}`;
      const q = r.k === null || r.k === undefined ? '' : ` · q${r.k}`;
      const tit = `${modelo}${perna ? (perna === 'Left' ? ', esquerda' : ', direita') : ''}${r.txt && lin.id !== 'impar' ? ': ' + r.txt : ''}`;
      return `<button class="s${r.sev} m-${modelo}${r.k === null || r.k === undefined ? ' so' : ''}" data-modelo="${modelo}" data-k="${r.k ?? ''}" title="${tit}">` +
        (temCand ? `<span class="qual">${modelo === 'jogo' ? 'jogo' : 'cand.'}</span>` : '') + `${txt}${q}</button>`;
    };
    const det = `<details><summary><span>${lin.nome}</span><small>${lim.gente ? (lim.fonte ? `gente (${lim.fonte}): ${lim.gente}` : `proposta da bancada (sem fonte): ${lim.gente}`) : '–'}</small></summary>${lim.texto}. ${lim.motivo || ''} Conta: ${lin.conta}.</details>`;
    if (lin.porPerna) html += `<div class="mlin ativo-${E.modelo}">${det}<div class="cels"><div><span class="perna">esq.</span>${modelos.map((m) => cel(m, 'Left')).join('')}</div><div><span class="perna">dir.</span>${modelos.map((m) => cel(m, 'Right')).join('')}</div></div></div>`;
    else html += `<div class="mlin ativo-${E.modelo}">${det}<div class="cels um"><div>${modelos.map((m) => cel(m, null)).join('')}</div></div></div>`;
  }
  tab.innerHTML = html;
  for (const b of tab.querySelectorAll('button[data-k]')) {
    if (b.dataset.k === '') continue;
    b.addEventListener('click', async () => {
      pausa();
      if (b.dataset.modelo !== E.modelo) await trocarModelo(b.dataset.modelo);
      irPara(Number(b.dataset.k));
    });
  }
  desenhaJoelho();
}

// gráfico: dobra do joelho esquerdo e direito no clipe, a faixa de gente, o quadro atual
function desenhaJoelho() {
  const c = $('joelho');
  const mm = E.marcha;
  if (!mm || $('marcha').hidden) return;
  const r = c.getBoundingClientRect(), dpr = Math.min(window.devicePixelRatio || 1, 2);
  if (r.width < 2) return;
  c.width = Math.round(r.width * dpr); c.height = Math.round(r.height * dpr);
  const g = c.getContext('2d'), W = c.width, H = c.height;
  g.clearRect(0, 0, W, H);
  const tipo = tipoDeMarcha(E.atual.clipe), ativa = marchaAtiva() || mm.jogo || mm.candidato;
  const todas = [mm.jogo, mm.candidato].filter(Boolean);
  let topo = Math.max(...todas.flatMap((m) => [...m.curva.Left, ...m.curva.Right]), ...REF_MAX(tipo));
  topo = Math.ceil((topo + 5) / 20) * 20;
  const esq = 26 * dpr, bx = (W - esq - 4 * dpr), base = H - 12 * dpr, alto = base - 6 * dpr;
  const X = (f) => esq + f * bx, Y = (v) => base - (v / topo) * alto;
  // grade
  g.font = `${10 * dpr}px system-ui, sans-serif`; g.fillStyle = '#7d7768'; g.strokeStyle = 'rgba(255,255,255,.07)'; g.lineWidth = 1;
  for (let v = 0; v <= topo; v += topo > 100 ? 40 : 20) { g.beginPath(); g.moveTo(esq, Y(v)); g.lineTo(W, Y(v)); g.stroke(); g.fillText(`${v}°`, 2 * dpr, Y(v) + 3 * dpr); }
  // apoio (pé no chão) do modelo ativo: tracinhos embaixo
  for (const [s, y] of [['Left', base + 4 * dpr], ['Right', base + 8 * dpr]]) {
    const a = ativa.apoio[s]; g.fillStyle = COR_PERNA[s];
    for (let j = 0; j < a.n; j++) { const i = (a.ini + j) % ativa.M; g.fillRect(X(i / ativa.M), y, Math.max(1, bx / ativa.M + 0.5), 2 * dpr); }
  }
  // faixa de gente, alinhada no contato de cada perna do modelo ativo
  for (const s of ['Left', 'Right']) {
    const a = ativa.apoio[s], f0 = a.ini / ativa.M, fx = REF_JOELHO_FAIXA(tipo);
    g.fillStyle = s === 'Left' ? 'rgba(122,167,217,.13)' : 'rgba(229,154,75,.13)';
    g.beginPath();
    for (let x = 0; x <= 100; x += 1) g.lineTo(X(x / 100), Y(refJoelho(tipo, (x / 100 - f0) * 100) + fx));
    for (let x = 100; x >= 0; x -= 1) g.lineTo(X(x / 100), Y(Math.max(0, refJoelho(tipo, (x / 100 - f0) * 100) - fx)));
    g.closePath(); g.fill();
  }
  // curvas: jogo tracejada e candidato cheia (sem candidato: jogo cheia)
  const temCand = !!(mm.jogo && mm.candidato);
  for (const modelo of ['jogo', 'candidato']) {
    const m = mm[modelo]; if (!m) continue;
    for (const s of ['Left', 'Right']) {
      g.strokeStyle = COR_PERNA[s]; g.lineWidth = (modelo === E.modelo ? 2 : 1.3) * dpr;
      g.setLineDash(temCand && modelo === 'jogo' ? [5 * dpr, 4 * dpr] : []);
      g.globalAlpha = modelo === E.modelo || !temCand ? 1 : 0.75;
      g.beginPath();
      for (let i = 0; i <= m.M; i++) g.lineTo(X(i / m.M), Y(m.curva[s][i % m.M]));
      g.stroke();
    }
  }
  g.setLineDash([]); g.globalAlpha = 1;
  // quadro atual
  g.fillStyle = 'rgba(236,230,216,.9)';
  g.fillRect(X(E.t / E.duracao) - 1 * dpr, 0, 2 * dpr, base);
}
// a gaveta abre e fecha (tela pequena): o gráfico redesenha quando ganha tamanho
if (self.ResizeObserver) new ResizeObserver(() => { if (E.analise) desenhaJoelho(); }).observe(document.getElementById('joelho'));
const REF_JOELHO_FAIXA = (tipo) => REF_JOELHO[tipo].faixa;
const REF_MAX = (tipo) => REF_JOELHO[tipo].pontos.map(([, v]) => v + REF_JOELHO_FAIXA(tipo));
$('joelho').addEventListener('click', (e) => {
  const r = $('joelho').getBoundingClientRect();
  const esq = 26, f = Math.max(0, Math.min(1, (e.clientX - r.left - esq) / (r.width - esq - 4)));
  pausa();
  irPara(Math.round(f * E.duracao * FPS));
});

// ---- antes e depois: jogo × candidato (troca rápida; os dois ficam carregados) -------------------------------------------------
function botaoModelo() {
  const b = $('modelo'), cand = E.modelos.candidato;
  b.hidden = !E.indice?.candidato;
  if (b.hidden) return;
  const tem = cand && E.atual && cand.h.clipes[E.atual.clipe];
  b.disabled = !cand || (!tem && E.modelo === 'jogo');
  b.textContent = !cand ? 'Candidato: carregando…' : `Modelo: ${E.modelo === 'jogo' ? 'jogo' : 'candidato'}` + (tem ? '' : ' (o candidato não tem este clipe)');
  b.setAttribute('aria-pressed', String(E.modelo === 'candidato'));
}
async function trocarModelo(para) {
  const alvo = para || (E.modelo === 'jogo' ? 'candidato' : 'jogo');
  const md = E.modelos[alvo];
  if (!md || alvo === E.modelo || !E.atual) return;
  if (!md.h.clipes[E.atual.clipe]) return;
  const fracao = E.duracao ? E.t / E.duracao : 0, tocando = E.tocando;
  usarModelo(alvo);
  await aplicarMontagem(fracao);
  if (tocando) tocar();
}
$('modelo').addEventListener('click', () => trocarModelo().catch(falha));

// ---- painel de avisos --------------------------------------------------------------------------------------------------------
const SEV = ['', 's1', 's2'];
function montaPainel() {
  const an = E.analise, box = $('medidas');
  box.innerHTML = '';
  const v = an.marcas.filter((s) => s === 2).length, a = an.marcas.filter((s) => s === 1).length;
  $('resumo').innerHTML = `${E.atual.clipe}: ${E.n} quadros · ${fmt(E.duracao, 3)} s<br>` +
    `<span style="color:var(--vermelho)">${v} com aviso vermelho</span> · <span style="color:var(--amarelo)">${a} com amarelo</span>` +
    (E.impacto ? `<br>Acerto do golpe: ${Math.round(E.impacto.fracao * 100)}% do clipe (quadro ${Math.round(E.impacto.fracao * E.duracao * FPS)})` : '') +
    (marchaAtiva() ? (() => { const s = avisosDaMarcha(marchaAtiva()); return `<br>Marcha: <span style="color:var(--vermelho)">${s.filter((x) => x.sev === 2).length} vermelhos</span> · <span style="color:var(--amarelo)">${s.filter((x) => x.sev === 1).length} amarelos</span>`; })() : '') +
    (E.indice.candidato ? `<br>Modelo: <b>${E.modelo === 'jogo' ? 'o do jogo' : 'o candidato'}</b>` : '');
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
  montaMarcha();
  desenhaMarcas();
}
/** Os valores de marcha com aviso: [{nome, perna, v, k, sev, un}] */
function avisosDaMarcha(m) {
  const out = [];
  for (const lin of LINHAS_MARCHA) {
    const vals = lin.porPerna ? [['esq', m.valores[lin.id].Left], ['dir', m.valores[lin.id].Right]] : [['', m.valores[lin.id]]];
    for (const [perna, r] of vals) if (r.sev) out.push({ nome: lin.nome, perna, v: r.v, k: r.k, sev: r.sev, un: lin.un, id: lin.id });
  }
  return out;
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
  if (!Number.isFinite(k)) return;
  E.quadro = Math.max(0, Math.min(E.n - 1, k));
  E.t = Math.min(E.quadro / FPS, E.duracao);
  mostraQuadro();
}
/** a pose do instante t nos ossos, pela MESMA conta do Node (glb.js: slerp na rotação); o mixer do three não toca o herói */
function poeOssos(t) { if (E.acao) poseNosOssos(E.h.sk, E.acao, t, E.ossos); }
function mostraQuadro() {
  if (M) queueMicrotask(() => M.aoMudarQuadro());
  if (V) queueMicrotask(() => V.aoMostrarQuadro());
  if (E.acao) { poeOssos(E.t); }
  $('quadro').value = String(E.quadro);
  $('onde').textContent = `quadro ${E.quadro} de ${E.n - 1} · ${fmt(E.t, 3)} s · ${Math.round((E.t / E.duracao) * 100)}%`;
  if (E.analise) { atualizaPainel(); destaques(); desenhaMarcas(); desenhaJoelho(); }
  if (F) F.aoQuadro();
  if (Gp) Gp.aoQuadro();
  redesenha();
}
function tocar() { E.tocando = true; $('tocar').textContent = 'Pausar'; relogio.getDelta(); }
function pausa() { E.tocando = false; $('tocar').textContent = 'Tocar'; irPara(Math.round(E.t * FPS)); }
$('tocar').addEventListener('click', () => (E.tocando ? pausa() : tocar()));
$('antes').addEventListener('click', () => { pausa(); irPara(E.quadro - 1); });
$('depois').addEventListener('click', () => { pausa(); irPara(E.quadro + 1); });
$('quadro').addEventListener('input', () => { const k = Number($('quadro').value); pausa(); irPara(k); });   // lê antes: pausa() repõe a barra
for (const b of document.querySelectorAll('[data-vel]')) {
  b.addEventListener('click', () => {
    E.vel = Number(b.dataset.vel);
    document.querySelectorAll('[data-vel]').forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
  });
}
window.addEventListener('keydown', (e) => {
  if (e.target.closest && e.target.closest('textarea, select, input[type=text], input[type=search], input[type=number], input[type=color]')) return;
  // controle deslizante ou caixa de marcar em foco: setas e espaço agem nele, não na linha do tempo
  if (e.target.matches && e.target.matches('input[type=range], input[type=checkbox]') && ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', ' '].includes(e.key)) return;
  if (e.key === 'ArrowLeft') { e.preventDefault(); pausa(); irPara(E.quadro - 1); }
  else if (e.key === 'ArrowRight') { e.preventDefault(); pausa(); irPara(E.quadro + 1); }
  else if (e.key === ' ') { e.preventDefault(); E.tocando ? pausa() : tocar(); }
  else if (e.ctrlKey || e.metaKey || e.altKey) return;
  else if (e.key === 'c' || e.key === 'C') { e.preventDefault(); trocarModelo().catch(falha); }
  else if ((e.key === 'a' || e.key === 'A') && F) { e.preventDefault(); F.ancoras(); }
  else if ((e.key === 'g' || e.key === 'G') && Gp) { e.preventDefault(); Gp.ligar().catch(falha); }
  else if (!M) return;
  else if (e.key === 'e' || e.key === 'E') { e.preventDefault(); M.esqueleto(); }
  else if (e.key === 'x' || e.key === 'X') { e.preventDefault(); M.raiox(); }
  else if (e.key === 'p' || e.key === 'P') { e.preventDefault(); M.cicloPesos(); }
  else if (e.key === 'd' || e.key === 'D') { e.preventDefault(); M.deformacao(); }
  else if (['1', '2', '3', '4'].includes(e.key)) { e.preventDefault(); vistaRapida(['frente', 'esq', 'dir', 'costas'][+e.key - 1]); }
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
  const mg = marchaAtiva()?.marcas || [];
  E.analise.marcas.forEach((s0, k) => {
    const s = Math.max(s0, mg[k] || 0);
    if (!s) return;
    g.fillStyle = s === 2 ? '#e5534b' : '#e5c04a';
    g.fillRect(k * w + 0.5, c.height * 0.3, Math.max(1.5 * dpr, w - 1), c.height * 0.7);
    if (mg[k]) { g.fillStyle = '#c77dd9'; g.fillRect(k * w + 0.5, c.height * 0.3, Math.max(1.5 * dpr, w - 1), 3 * dpr); }
  });
  if (E.impacto) {
    g.fillStyle = '#d9a441';
    const xi = x(E.impacto.fracao * E.duracao * FPS);
    g.fillRect(xi - 1.5 * dpr, 0, 3 * dpr, c.height);
  }
  const iv = V ? V.impactoNoClipe() : null;       // o impacto marcado no vídeo de referência, levado ao clipe
  if (iv !== null) {
    g.fillStyle = '#4fd1d9';
    g.fillRect(x(iv * E.duracao * FPS) - 1.5 * dpr, 0, 3 * dpr, c.height * 0.55);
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
    clipe: E.atual.clipe, nome: E.atual.nome, postura: E.atual.todos ? R.origemDoClipe(I.aparencia, E.atual.clipe, E.m.postura).postura : E.m.postura,
    arma: nome(E.direita), mao_esquerda: nome(E.esquerda), veredito: v, nota: $('nota').value,
    avisos: [...(marchaAtiva() ? avisosDaMarcha(marchaAtiva()).sort((a, b) => b.sev - a.sev).map((x) => `${x.nome}${x.perna ? ' ' + x.perna : ''}: ${fmt(x.v)}${x.un}${x.k === null ? '' : ` (q ${x.k})`}`) : []),
      ...an.medidas.filter((m) => m.foraQuadros).map((m) => `${m.nome}: pior ${fmt(m.pior.v)} ${m.un} (q ${m.pior.k})`)].join('; ') || 'nenhum',
    modelo: E.modelo,
    ...(R8 ? await R8.dadosDoVeredito() : {}),     // rodada 8: composição gravada ativa → o veredito vale para a revisão dela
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
// vistas rápidas: a câmera livre posta de frente, de um lado ou de costas para o herói (segue o "Girar herói 45°")
function vistaRapida(qual) {
  camera_('livre');
  giro.updateMatrixWorld(true);
  const frente = new THREE.Vector3(1, 0, 0).applyQuaternion(giro.quaternion), direita = new THREE.Vector3(0, 0, 1).applyQuaternion(giro.quaternion);
  const dir = { frente, costas: frente.clone().negate(), esq: direita.clone().negate(), dir: direita }[qual];
  controls.target.set(0, 0.95, 0);
  camera.position.copy(controls.target).addScaledVector(dir, 3.6).add(new THREE.Vector3(0, 0.15, 0));
  camera.lookAt(controls.target);
  controls.update();
  rotulosPelaDistancia();
  $('aviso-tela').textContent = { frente: 'De frente', costas: 'De costas', esq: 'Do lado esquerdo do herói', dir: 'Do lado direito do herói' }[qual] + ' · arraste para girar';
  redesenha();
}
for (const [id, q] of [['vista-frente', 'frente'], ['vista-esq', 'esq'], ['vista-dir', 'dir'], ['vista-costas', 'costas']]) $(id).addEventListener('click', () => vistaRapida(q));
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
  E.armaduraCom = com;
  E.gltf.scene.traverse((o) => {
    if (o.name.startsWith('Body_')) o.visible = !com;
    else if (o.name.startsWith('Set1_')) o.visible = com;
  });
  $('armadura').setAttribute('aria-pressed', String(com));
  if (M) M.refaz();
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
  V.tick();
  const dt = relogio.getDelta();
  if (E.tocando && E.acao) {
    E.t += dt * E.vel;
    if (E.t > E.duracao) E.t %= E.duracao;
    const k = Math.min(E.n - 1, Math.round(E.t * FPS));
    poeOssos(E.t);
    if (k !== E.quadro) {
      E.quadro = k;
      $('quadro').value = String(k);
      $('onde').textContent = `quadro ${k} de ${E.n - 1} · ${fmt(E.t, 3)} s · ${Math.round((E.t / E.duracao) * 100)}%`;
      if (E.analise) { atualizaPainel(); destaques(); desenhaMarcas(); }   // sem análise: o clipe novo ainda está sendo medido
      if (M) M.aoMudarQuadro();
    }
    if (E.analise) desenhaJoelho();
    if (F) F.aoQuadro();
    if (Gp) Gp.aoQuadro();
    sujo = true;
  }
  if (!sujo) return;
  sujo = false;
  if (M) M.antesDeDesenhar();
  if (F) F.antesDeDesenhar();
  if (Gp) Gp.antesDeDesenhar();
  renderer.render(scene, camera);
}

function falha(err) {
  console.error(err);
  carregando('Não consegui: ' + (err && err.message ? err.message : err));
}

// ---- partida ---------------------------------------------------------------------------------------------------------------
// o que o painel de vídeo vê e mexe do herói
const nomeItem = (id) => (id === null ? 'nada' : `${E.indice.itens[id]?.nome || 'item'} (${id})`);
const H = {
  estado: () => ({
    clipe: E.atual?.clipe || null, nome: E.atual?.nome || null,
    postura: E.atual ? (E.atual.todos ? R.origemDoClipe(E.indice.aparencia, E.atual.clipe, E.m?.postura).postura : E.m?.postura) || '' : '',
    arma: E.indice ? nomeItem(E.direita) : '', mao_esquerda: E.indice ? nomeItem(E.esquerda) : '',
    duracao: E.duracao, t: E.t, tocando: E.tocando, vel: E.vel, impacto: E.impacto ? E.impacto.fracao : null,
  }),
  irParaFracao: (f) => { pausa(); irPara(Math.round(f * E.duracao * FPS)); },
  tocar: () => tocar(), pausar: () => pausa(),
  quadroAntes: () => { pausa(); irPara(E.quadro - 1); }, quadroDepois: () => { pausa(); irPara(E.quadro + 1); },
  cameraJogo: () => camera_('jogo'),
  listaMudou: () => { if (E.m) montaLista(); },
  redimensiona: () => tamanho(),
  marcasMudaram: () => desenhaMarcas(),
};

async function partida() {
  V = criarPainelVideo(H);
  M = criarVistaMalha({
    THREE, scene, camera, canvas,
    modelo: () => (E.modelos[E.modelo] ? { nome: E.modelo, md: E.modelos[E.modelo] } : null),
    clipe: () => (E.atual ? { nome: E.atual.clipe, t: E.t } : null),
    modelos: () => E.modelos,
    redesenha,
  });
  F = criarEfeitos({
    THREE, camera, canvas, heroi, redesenha,
    estado: () => ({ h: E.h, indice: E.indice, m: E.m, atual: E.atual, ids: { direita: E.direita, esquerda: E.esquerda },
      duracao: E.duracao, n: E.n, t: E.t, quadro: E.quadro, armadura: E.armaduraCom, modelo: E.modelo }),
    eixos: () => E.eixos,
    // F2-E3: a arma montada naquela mão, como está na cena (a peça "cópia da arma" clona este objeto)
    objetoDaArma: (lado) => ((lado === 'esquerda' ? E.maoEsq : E.maoDir)?.children[0] ?? null),
    irParaFracao: (f) => { pausa(); irPara(Math.round(f * E.duracao * FPS)); },
    aplicarComposicao: (obj) => bancada.aplicarComposicao(obj),
    aoMudar: () => { if (Gp) Gp.aoMontar().catch(falha); },
  });
  Gp = criarGolpe({ THREE, heroi, redesenha, contexto: () => F.contexto(),
    estado: () => ({ h: E.h, indice: E.indice, m: E.m, atual: E.atual, modelo: E.modelo, duracao: E.duracao, n: E.n, t: E.t, ids: { direita: E.direita, esquerda: E.esquerda } }),
    irParaFracao: (f) => { pausa(); irPara(Math.round(f * E.duracao * FPS)); } });
  R8 = criarAutomacao({ renderer, camera, controls, canvas, scene, giro, Box3: THREE.Box3, F, Gp, irPara, pausa, tocar, poeCamera: camera_, vista: vistaRapida, redimensiona: tamanho,
    estado: () => ({ n: E.n, quadro: E.quadro, duracao: E.duracao, t: E.t, tocando: E.tocando }),
    esconderDiagnostico: () => { const m = medidor.visible; medidor.visible = false; Gp.esconder(true); return () => { medidor.visible = m; Gp.esconder(false); }; },
    modo: () => ['livre', 'jogo', 'perto'].find((m) => $('cam-' + m).getAttribute('aria-pressed') === 'true') || 'livre',
    desenharAgora: () => { if (M) M.antesDeDesenhar(); if (F) F.antesDeDesenhar(); if (Gp) Gp.antesDeDesenhar(); renderer.render(scene, camera); sujo = true; } });
  F.listar().catch(falha);
  tamanho();
  carregando('Lendo o índice…');
  const [indice, aprov] = await Promise.all([fetch('/indice.json').then((r) => r.json()), fetch('/aprovacoes.json', { cache: 'no-store' }).then((r) => r.json())]);
  E.indice = indice; E.aprov = aprov;
  carregando('Carregando o herói…');
  E.modelos.jogo = await montarModelo(await baixar('/modelos/' + indice.heroi), '/modelos/');
  usarModelo('jogo');
  armadura(false);
  opcoes();
  camera_('livre');
  E.direita = $('arma').value === '' ? null : Number($('arma').value);
  E.esquerda = null;
  await aplicarMontagem();
  M.refaz();
  laco();
  V.iniciar().catch(falha);
  // o candidato (antes e depois) carrega depois, sem segurar a página; o botão acende quando ele chega
  if (indice.candidato) {
    botaoModelo();
    try {
      E.modelos.candidato = await montarModelo(await baixar('/candidato/' + encodeURIComponent(indice.candidato.nome)), '/modelos/');
    } catch (err) {
      console.error(err);
      $('modelo').textContent = 'Candidato: não carregou';
      return;
    }
    if (E.atual && E.analise) { E.marcha = marchaDoClipe(E.atual.clipe); montaPainel(); mostraQuadro(); }   // sem análise ainda: escolherClipe monta
    M.montaBloco();
    botaoModelo();
  }
}

/** Lê um herói (.glb) e prepara tudo dele: contas, cena do three, ossos, a espada do arquivo e os suportes. */
async function montarModelo(buf, pasta) {
  const md = { h: prepararHeroi(buf), gltf: await lerGltf(buf, pasta) };
  let pele = null;
  md.gltf.scene.traverse((o) => { if (o.isSkinnedMesh && !pele) pele = o; o.frustumCulled = false; });
  // os ossos na ordem das juntas da pele, a mesma de glb.js (Skeleton.names)
  md.ossos = Object.fromEntries(md.h.sk.names.map((nm, i) => [nm, pele.skeleton.bones[i]]));
  // a espada do arquivo (nó Weapon_*): vira o conteúdo do suporte da mão direita, com o encaixe dela guardado
  let arq = null;
  md.gltf.scene.traverse((o) => { if (!arq && o.name.startsWith('Weapon_')) arq = o; });
  arq.updateMatrix();
  const encaixe = arq.matrix.clone();
  arq.removeFromParent();
  arq.position.set(0, 0, 0); arq.quaternion.identity(); arq.scale.set(1, 1, 1);
  md.arquivo = { obj: arq, copia: arq.clone(), encaixe };
  const suporte = (osso, nome) => { const s = new THREE.Group(); s.name = nome; s.matrixAutoUpdate = false; md.ossos[osso].add(s); return s; };
  md.maoDir = suporte('RightHand', 'Bancada_MaoDireita');
  md.maoEsq = suporte('LeftHand', 'Bancada_MaoEsquerda');
  md.escudo = suporte('LeftForeArm', 'Bancada_Escudo');
  md.suporteEscudo = R.suporteDoEscudo(md.h.sk.restWorld, md.h.sk.index, ESCALA, inv, mul);
  return md;
}
/** Põe um modelo carregado em cena (o outro sai) e aponta o estado para ele. */
function usarModelo(nome) {
  const md = E.modelos[nome];
  if (E.gltf) heroi.remove(E.gltf.scene);
  E.modelo = nome;
  Object.assign(E, { h: md.h, gltf: md.gltf, ossos: md.ossos, arquivo: md.arquivo, maoDir: md.maoDir,
    maoEsq: md.maoEsq, escudo: md.escudo, suporteEscudo: md.suporteEscudo, acao: null });
  heroi.add(md.gltf.scene);
  if (E.indice && E.atual) armadura(E.armaduraCom);
  else if (M) M.refaz();
}

// ---- comandos para automação (window.bancada) --------------------------------------------------------------------------------
// Contrato único: todo comando devolve { ok: true, ... } ou { ok: false, erro: "..." } e nunca rejeita a promessa.
// O que muda a montagem confere tudo ANTES de mexer em qualquer coisa (nada fica pela metade).
const idOuVazio = (x) => (x === null || x === undefined ? '' : String(x));
/** Por que essas armas não podem ser montadas (ou null), sem deixar nada mudado nos seletores. */
function conferirArmas(direita, esquerda) {
  for (const [l, x] of [['direita', direita], ['esquerda', esquerda]])
    if (!(x === null || x === undefined || (Number.isInteger(x) && x >= 0))) return `arma da ${l}: id do item (inteiro) ou null`;
  const d = idOuVazio(direita), e = idOuVazio(esquerda);
  const antes = { a: $('arma').value, e: $('esquerda').value };
  let erro = null;
  $('arma').value = d;
  if ($('arma').value !== d) erro = `a arma ${d} não está na lista da mão direita`;
  else {
    esqOpcoes();
    if (![...$('esquerda').options].some((o) => o.value === e && !o.disabled)) erro = `o item ${e} não pode ir na mão esquerda com a arma ${d || 'nenhuma'}`;
  }
  $('arma').value = antes.a; esqOpcoes(); $('esquerda').value = antes.e;
  return erro;
}
async function montarArmas(direita, esquerda) {
  $('arma').value = idOuVazio(direita); esqOpcoes(); $('esquerda').value = idOuVazio(esquerda);
  E.direita = direita ?? null; E.esquerda = esquerda ?? null;
  await aplicarMontagem();
}
function acharClipe(clipe, nome) {
  return E.lista.find((x) => x.clipe === clipe && (!nome || x.nome === nome)) || E.lista.find((x) => x.clipe === clipe || x.nome === clipe) || null;
}
const existeClipe = (clipe) => !!acharClipe(clipe) || !!E.h?.clipes[clipe];
async function escolherClipePorNome(clipe, nome) {
  let c = acharClipe(clipe, nome);
  if (!c && E.h.clipes[clipe]) { $('lista-todos').click(); c = acharClipe(clipe, nome); }
  if (!c) return false;
  await escolherClipe(c);
  return true;
}
const comando = (fn) => async (...a) => { try { return await fn(...a); } catch (err) { return { ok: false, erro: err?.message || String(err) }; } };
const comandoJa = (fn) => (...a) => { try { return fn(...a); } catch (err) { return { ok: false, erro: err?.message || String(err) }; } };
const estadoAgora = () => ({
  modelo: E.modelo, clipe: E.atual?.clipe ?? null, nome: E.atual?.nome ?? null, postura: E.m?.postura ?? '',
  armas: { direita: E.direita, esquerda: E.esquerda }, armadura: E.armaduraCom, quadro: E.quadro, quadros: E.n,
  t: E.t, duracao: E.duracao, fracao: E.duracao ? E.t / E.duracao : 0, tocando: E.tocando, vel: E.vel,
  composicao: F?.atual()?.nome ?? null, ...(F ? F.resumo() : { alvo: null, rajadas: [], claroes: [], pecas: [] }),
  velocidade_do_golpe: F ? F.velocidadeDoGolpe() : 1,     // a das contas dos efeitos (tempo.js); "vel" é só a lente de reprodução
});
const bancada = {
  estado: comandoJa(() => ({ ok: true, ...estadoAgora() })),
  escolherClipe: comando(async (nome) => {
    if (typeof nome !== 'string' || !existeClipe(nome)) return { ok: false, erro: `não achei o clipe ${nome}` };
    await escolherClipePorNome(nome);
    return { ok: true, ...estadoAgora() };
  }),
  escolherArmas: comando(async (direita, esquerda = null) => {
    const erro = conferirArmas(direita, esquerda);
    if (erro) return { ok: false, erro };
    await montarArmas(direita, esquerda);
    return { ok: true, ...estadoAgora() };
  }),
  irParaQuadro: comandoJa((q) => {
    if (typeof q !== 'number' || !Number.isFinite(q)) return { ok: false, erro: 'quadro: número' };
    pausa(); irPara(Math.round(q));
    return { ok: true, quadro: E.quadro };
  }),
  tocar: comandoJa(() => { tocar(); return { ok: true }; }),
  parar: comandoJa(() => { pausa(); return { ok: true, quadro: E.quadro }; }),
  /** confere tudo antes; depois monta as armas, a armadura e o clipe da composição e a deixa ativa */
  aplicarComposicao: comando(async (obj) => {
    const erros = validarComposicao(obj);
    if (erros.length) return { ok: false, erro: erros.join('; '), erros };
    const erro = conferirArmas(obj.armas.direita, obj.armas.esquerda);
    if (erro) return { ok: false, erro };
    if (!E.h.clipes[obj.clipe]) return { ok: false, erro: `o clipe ${obj.clipe} não existe neste modelo` };
    await montarArmas(obj.armas.direita, obj.armas.esquerda);
    if (E.armaduraCom !== obj.armadura) armadura(obj.armadura);
    if (!(await escolherClipePorNome(obj.clipe, obj.nome_no_jogo))) return { ok: false, erro: `o clipe ${obj.clipe} não existe neste modelo` };
    F.ativar(obj);
    return { ok: true, avisos: F.avisos() };
  }),
  composicaoAtual: comandoJa(() => ({ ok: true, composicao: F.atual() })),
  /**
   * F2-E0: a velocidade do golpe das contas dos efeitos (a do jogo; 1 = os números de sempre). Sem argumento só lê.
   * Número maior que 0; fora da faixa do jogo (índice) aceita e devolve o aviso. Não muda a reprodução (isso é "vel").
   */
  velocidadeDoGolpe: comandoJa((v) => {
    if (v === undefined) return { ok: true, velocidade_do_golpe: F.velocidadeDoGolpe(), faixa_do_jogo: E.indice?.velocidade_do_golpe ?? null };
    const r = F.velocidadeDoGolpe(v);
    return r.ok ? { ...r, avisos: F.avisos() } : r;
  }),
  /** P-24: o jogo liga hoje cada rastro da composição ativa? Calculado (código do jogo + arquivo exportado), ao lado do campo do arquivo */
  rastroNoJogoHoje: comandoJa(() => ({ ok: true, rastros: F.noJogoHoje(), regra: E.indice?.rastro_no_jogo ?? null })),
  /** rodada 7: os registros das medidas do golpe na tela (liga as medidas se preciso); o mesmo de cli.mjs medir --json */
  medidas: comando(() => Gp.medidas()),
  /** rodada 7: compara o clipe na tela com uma referência de referencias/medidas/ (tabela, curvas e trajetória na tela) */
  compararCom: comando((nome) => Gp.compararCom(nome)),
  /** todos os avisos do clipe na tela: corpo (medidas), marcha e efeitos; sev 1 amarelo, 2 vermelho (0 = informação) */
  avisos: comandoJa(() => {
    const out = [];
    for (const m of E.analise?.medidas || []) if (m.pior.sev) out.push({ origem: 'corpo', sev: m.pior.sev, medida: m.nome, quadro: m.pior.k, valor: m.pior.v, texto: `${m.nome}: pior no quadro ${m.pior.k} (${fmt(m.pior.v)} ${m.un})` });
    const mg = marchaAtiva();
    if (mg) for (const a of avisosDaMarcha(mg)) out.push({ origem: 'marcha', sev: a.sev, medida: a.nome, quadro: a.k, valor: a.v, texto: `${a.nome}${a.perna ? ' (' + a.perna + ')' : ''}: ${fmt(a.v)} ${a.un}` });
    for (const a of F?.avisos() || []) out.push({ origem: 'efeito', ...a });
    return { ok: true, avisos: out };
  }),
};
// rodada 8 (automacao.js): medidas = golpe + efeitos; captura e folha de quadros; versões; estado derivado; ciclo (ensaio)
for (const k of ['medidas', 'capturar', 'folhaDeQuadros', 'versoes', 'diferencaVersoes', 'restaurarVersao', 'estadoComposicao', 'ciclo']) bancada[k] = comando((...a) => R8[k](...a));
window.bancada = bancada;
partida().catch(falha);
