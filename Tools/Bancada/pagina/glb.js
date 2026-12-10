// Bancada de Animação: leitura de .glb e esqueleto em JavaScript puro (sem three.js), para as contas.
//
// É a tradução de Tools/Blender/heroi/glb.py (classes Glb e Skeleton): as mesmas convenções, para as medidas da
// bancada darem os mesmos números dos scripts de medição. Matrizes 4x4 em LINHAS (m[r*4+c]), como no numpy.
// Eixos do glTF: +Y para cima; os heróis olham para +X e a direita deles é +Z.
// Roda no navegador e no Node (Tools/Bancada/testes/validar.mjs).

const COMP = { 5120: [1, 'getInt8'], 5121: [1, 'getUint8'], 5122: [2, 'getInt16'], 5123: [2, 'getUint16'], 5125: [4, 'getUint32'], 5126: [4, 'getFloat32'] };
const NCOMP = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 };
const NORM = { 5120: 127, 5121: 255, 5122: 32767, 5123: 65535 };

// ---- matrizes (linhas) --------------------------------------------------------------------------------------------
export const eye = () => { const m = new Float64Array(16); m[0] = m[5] = m[10] = m[15] = 1; return m; };
export function mul(a, b) {
  const o = new Float64Array(16);
  for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) {
    o[r * 4 + c] = a[r * 4] * b[c] + a[r * 4 + 1] * b[4 + c] + a[r * 4 + 2] * b[8 + c] + a[r * 4 + 3] * b[12 + c];
  }
  return o;
}
export function inv(m) {
  // inversa geral 4x4 (cofatores)
  const a = m, o = new Float64Array(16);
  const a00 = a[0], a01 = a[1], a02 = a[2], a03 = a[3], a10 = a[4], a11 = a[5], a12 = a[6], a13 = a[7];
  const a20 = a[8], a21 = a[9], a22 = a[10], a23 = a[11], a30 = a[12], a31 = a[13], a32 = a[14], a33 = a[15];
  const b00 = a00 * a11 - a01 * a10, b01 = a00 * a12 - a02 * a10, b02 = a00 * a13 - a03 * a10, b03 = a01 * a12 - a02 * a11;
  const b04 = a01 * a13 - a03 * a11, b05 = a02 * a13 - a03 * a12, b06 = a20 * a31 - a21 * a30, b07 = a20 * a32 - a22 * a30;
  const b08 = a20 * a33 - a23 * a30, b09 = a21 * a32 - a22 * a31, b10 = a21 * a33 - a23 * a31, b11 = a22 * a33 - a23 * a32;
  const det = b00 * b11 - b01 * b10 + b02 * b09 + b03 * b08 - b04 * b07 + b05 * b06;
  const d = 1 / det;
  o[0] = (a11 * b11 - a12 * b10 + a13 * b09) * d; o[1] = (a02 * b10 - a01 * b11 - a03 * b09) * d;
  o[2] = (a31 * b05 - a32 * b04 + a33 * b03) * d; o[3] = (a22 * b04 - a21 * b05 - a23 * b03) * d;
  o[4] = (a12 * b08 - a10 * b11 - a13 * b07) * d; o[5] = (a00 * b11 - a02 * b08 + a03 * b07) * d;
  o[6] = (a32 * b02 - a30 * b05 - a33 * b01) * d; o[7] = (a20 * b05 - a22 * b02 + a23 * b01) * d;
  o[8] = (a10 * b10 - a11 * b08 + a13 * b06) * d; o[9] = (a01 * b08 - a00 * b10 - a03 * b06) * d;
  o[10] = (a30 * b04 - a31 * b02 + a33 * b00) * d; o[11] = (a21 * b02 - a20 * b04 - a23 * b00) * d;
  o[12] = (a11 * b07 - a10 * b09 - a12 * b06) * d; o[13] = (a00 * b09 - a01 * b07 + a02 * b06) * d;
  o[14] = (a31 * b01 - a30 * b03 - a32 * b00) * d; o[15] = (a20 * b03 - a21 * b01 + a22 * b00) * d;
  return o;
}
export function quatToMat3(q) {
  const n = Math.hypot(q[0], q[1], q[2], q[3]);
  const x = q[0] / n, y = q[1] / n, z = q[2] / n, w = q[3] / n;
  return [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w),
    2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w),
    2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)];
}
export function trs(t, r, s) {
  const m = eye();
  if (r) { const R = quatToMat3(r); for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) m[i * 4 + j] = R[i * 3 + j]; }
  if (s) for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) m[i * 4 + j] *= s[j];
  if (t) { m[3] = t[0]; m[7] = t[1]; m[11] = t[2]; }
  return m;
}
/** Matriz 4x4 de pegadas.json ("matriz", lista de 4 linhas) para o formato daqui. */
export function fromRows(rows) { const m = new Float64Array(16); for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) m[r * 4 + c] = rows[r][c]; return m; }
export const pos = (m) => [m[3], m[7], m[11]];
export const apply = (m, p) => [m[0] * p[0] + m[1] * p[1] + m[2] * p[2] + m[3], m[4] * p[0] + m[5] * p[1] + m[6] * p[2] + m[7], m[8] * p[0] + m[9] * p[1] + m[10] * p[2] + m[11]];
export const applyR = (m, p) => [m[0] * p[0] + m[1] * p[1] + m[2] * p[2], m[4] * p[0] + m[5] * p[1] + m[6] * p[2], m[8] * p[0] + m[9] * p[1] + m[10] * p[2]];
/** Bloco 3x3 transposto aplicado a p (R^T p). */
export const applyRT = (m, p) => [m[0] * p[0] + m[4] * p[1] + m[8] * p[2], m[1] * p[0] + m[5] * p[1] + m[9] * p[2], m[2] * p[0] + m[6] * p[1] + m[10] * p[2]];

// ---- leitura do .glb ----------------------------------------------------------------------------------------------
export class Glb {
  constructor(buffer) {
    const dv = new DataView(buffer);
    if (dv.getUint32(0, true) !== 0x46546C67 || dv.getUint32(4, true) !== 2) throw new Error('não é um .glb 2.0');
    const n = dv.getUint32(12, true);
    this.doc = JSON.parse(new TextDecoder().decode(new Uint8Array(buffer, 20, n)));
    const off = 20 + n;
    const m = dv.getUint32(off, true);
    this.bin = new DataView(buffer, off + 8, m);
    this._acc = new Map();
  }

  /** {data: Float64Array(count*nc), count, nc} */
  accessor(i) {
    if (this._acc.has(i)) return this._acc.get(i);
    const a = this.doc.accessors[i];
    if (a.sparse) throw new Error('accessor esparso não tratado');
    const v = this.doc.bufferViews[a.bufferView];
    const [size, get] = COMP[a.componentType];
    const nc = NCOMP[a.type];
    const start = (v.byteOffset || 0) + (a.byteOffset || 0);
    const stride = v.byteStride || size * nc;
    const data = new Float64Array(a.count * nc);
    const norm = a.normalized ? NORM[a.componentType] : 0;
    for (let k = 0; k < a.count; k++) {
      for (let j = 0; j < nc; j++) {
        let x = this.bin[get](start + k * stride + j * size, true);
        if (norm) x /= norm;
        data[k * nc + j] = x;
      }
    }
    const out = { data, count: a.count, nc };
    this._acc.set(i, out);
    return out;
  }

  parents() {
    if (!this._par) {
      this._par = new Map();
      this.doc.nodes.forEach((nd, i) => (nd.children || []).forEach((c) => this._par.set(c, i)));
    }
    return this._par;
  }

  nodeLocal(i) {
    const nd = this.doc.nodes[i];
    if (nd.matrix) { const m = new Float64Array(16); for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) m[r * 4 + c] = nd.matrix[c * 4 + r]; return m; }
    return trs(nd.translation, nd.rotation, nd.scale);
  }

  nodeWorld(i) {
    const par = this.parents();
    let m = this.nodeLocal(i);
    while (par.has(i)) { i = par.get(i); m = mul(this.nodeLocal(i), m); }
    return m;
  }

  findNodes(prefix) { return this.doc.nodes.map((nd, i) => [nd, i]).filter(([nd]) => (nd.name || '').startsWith(prefix)).map(([, i]) => i); }

  /** {nome: {canais: Map(nó -> {translation|rotation|scale: [tempos, valores, nc, interp]}), duracao}} */
  clips() {
    if (this._clips) return this._clips;
    const out = {};
    for (const a of this.doc.animations || []) {
      const canais = new Map();
      let dur = 0;
      for (const c of a.channels) {
        const s = a.samplers[c.sampler];
        const tin = this.accessor(s.input).data, tout = this.accessor(s.output);
        if (!canais.has(c.target.node)) canais.set(c.target.node, {});
        canais.get(c.target.node)[c.target.path] = [tin, tout.data, tout.nc, s.interpolation || 'LINEAR'];
        dur = Math.max(dur, tin[tin.length - 1]);
      }
      out[a.name] = { canais, duracao: dur };
    }
    return (this._clips = out);
  }

  /** Vértices de um nó com malha: {P: Float64Array(n*3), J: Int32Array(n*4)|null, W: Float64Array(n*4)|null, n} (pesos normalizados). */
  meshData(node) {
    const nd = this.doc.nodes[node];
    const P = [], J = [], W = [];
    for (const prim of this.doc.meshes[nd.mesh].primitives) {
      const at = prim.attributes;
      P.push(this.accessor(at.POSITION).data);
      if (at.JOINTS_0 !== undefined) { J.push(this.accessor(at.JOINTS_0).data); W.push(this.accessor(at.WEIGHTS_0).data); }
    }
    const cat = (arrs, T) => { const o = new T(arrs.reduce((s, a) => s + a.length, 0)); let k = 0; for (const a of arrs) { o.set(a, k); k += a.length; } return o; };
    const p = cat(P, Float64Array), n = p.length / 3;
    if (!J.length) return { P: p, J: null, W: null, n };
    const j = cat(J, Int32Array), w = cat(W, Float64Array);
    for (let v = 0; v < n; v++) {
      const s = Math.max(w[v * 4] + w[v * 4 + 1] + w[v * 4 + 2] + w[v * 4 + 3], 1e-9);
      for (let k = 0; k < 4; k++) w[v * 4 + k] /= s;
    }
    return { P: p, J: j, W: w, n };
  }
}

// ---- a LEI DE INTERPOLAÇÃO (uma só: Node, página e a reconstrução do Godot) ---------------------------------------
// Como a especificação do glTF (LINEAR) e o tocador do Godot: rotação por slerp pelo caminho curto (q e −q são a mesma
// rotação), posição e escala lineares; STEP = a chave anterior; fora do intervalo, a chave da ponta.
// Até a correção de fidelidade da E4 a conta daqui fazia lerp normalizado na rotação (igual nos quadros inteiros, onde há
// chave; entre quadros chegava a 3 cm na ponta da lâmina dos golpes rápidos).

/** slerp de dois quatérnios [x, y, z, w] pelo caminho curto; perto de paralelos, lerp normalizado (erro < 1e-9). */
export function slerp(a, b, f) {
  let d = a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3], s = 1;
  if (d < 0) { d = -d; s = -1; }
  if (d > 0.9999999) {
    const v = [0, 1, 2, 3].map((i) => a[i] + (s * b[i] - a[i]) * f), n = Math.hypot(v[0], v[1], v[2], v[3]);
    return v.map((x) => x / n);
  }
  const th = Math.acos(d), sn = Math.sin(th), wa = Math.sin((1 - f) * th) / sn, wb = (s * Math.sin(f * th)) / sn;
  return [0, 1, 2, 3].map((i) => wa * a[i] + wb * b[i]);
}
/**
 * O valor de uma trilha no instante t. tempos: lista crescente; at(k): o valor da chave k; canal: 'rotation' |
 * 'translation' | 'scale'; interp: 'LINEAR' | 'STEP' (glTF) ou 0 (anterior) / 1 (linear) do Godot.
 */
export function valorNaTrilha(tempos, at, canal, interp, t) {
  const n = tempos.length;
  if (n === 1 || t <= tempos[0]) return at(0);
  if (t >= tempos[n - 1]) return at(n - 1);
  let lo = 0, hi = n - 1;                              // maior k com tempos[k] <= t
  while (hi - lo > 1) { const mid = (lo + hi) >> 1; if (tempos[mid] <= t) lo = mid; else hi = mid; }
  if (interp === 'STEP' || interp === 0) return at(lo);
  const f = (t - tempos[lo]) / (tempos[lo + 1] - tempos[lo]), a = at(lo), b = at(lo + 1);
  return canal === 'rotation' ? slerp(a, b, f) : a.map((x, i) => x + (b[i] - x) * f);
}

// ---- esqueleto ----------------------------------------------------------------------------------------------------
export class Skeleton {
  constructor(glb, skin = 0) {
    const doc = glb.doc, sk = doc.skins[skin];
    this.glb = glb;
    this.nodes = sk.joints.slice();
    this.names = this.nodes.map((n) => doc.nodes[n].name.split(':').pop());
    this.index = Object.fromEntries(this.names.map((n, i) => [n, i]));
    const par = glb.parents();
    const ofNode = new Map(this.nodes.map((n, i) => [n, i]));
    this.parent = this.nodes.map((n) => (par.has(n) && ofNode.has(par.get(n)) ? ofNode.get(par.get(n)) : -1));
    this.restLocal = this.nodes.map((n) => glb.nodeLocal(n));
    const ibm = glb.accessor(sk.inverseBindMatrices).data;
    this.ibm = this.nodes.map((_, i) => { const m = new Float64Array(16); for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) m[r * 4 + c] = ibm[i * 16 + c * 4 + r]; return m; });
    this.bindWorld = this.ibm.map(inv);            // onde cada junta está quando a malha não deforma
    this.root = this.parent.indexOf(-1);
    const rn = this.nodes[this.root];
    this.above = par.has(rn) ? glb.nodeWorld(par.get(rn)) : eye();   // nós acima do esqueleto
    this.order = [];
    const done = new Set();
    while (this.order.length < this.nodes.length) {
      this.parent.forEach((p, i) => { if (!done.has(i) && (p < 0 || done.has(p))) { done.add(i); this.order.push(i); } });
    }
    this.restWorld = this.fk(this.restLocal);
  }

  fk(local) {
    const world = new Array(local.length);
    for (const i of this.order) { const p = this.parent[i]; world[i] = mul(p < 0 ? this.above : world[p], local[i]); }
    return world;
  }

  pos(world, name) { return pos(world[this.index[name]]); }

  /**
   * TRS locais das juntas no instante t: [{ translation, rotation, scale }] (undefined = o do nó), pela lei de interpolação
   * acima (valorNaTrilha). A página põe estes valores nos ossos do three.js (poseNosOssos): o mesmo número na tela e na conta.
   */
  sampleTRS(clip, t) {
    return this.nodes.map((node) => {
      const nd = this.glb.doc.nodes[node];
      const vals = { translation: nd.translation, rotation: nd.rotation, scale: nd.scale };
      const tr = clip.canais.get(node);
      if (tr) for (const path of Object.keys(tr)) {
        const [times, values, nc, interp] = tr[path];
        vals[path] = valorNaTrilha(times, (k) => Array.from(values.subarray(k * nc, k * nc + nc)), path, interp, t);
      }
      return vals;
    });
  }
  /** Matrizes locais das juntas no instante t (a mesma lei; nos quadros inteiros, igual à de glb.py). */
  sample(clip, t) {
    return this.sampleTRS(clip, t).map((v, j) => (clip.canais.has(this.nodes[j]) ? trs(v.translation, v.rotation, v.scale) : this.restLocal[j]));
  }

  /** Matrizes de pele (mundo da junta × inversa da ligação) de uma pose. */
  skinMats(world) { return world.map((w, i) => mul(w, this.ibm[i])); }
}

/**
 * Põe a pose do instante t nos ossos da página (objetos com position/quaternion/scale.fromArray, os do three.js), pela
 * MESMA conta do Node (Skeleton.sampleTRS). ossos: { nome da junta (Skeleton.names) -> osso }.
 */
export function poseNosOssos(sk, clip, t, ossos) {
  const L = sk.sampleTRS(clip, t);
  sk.names.forEach((nm, i) => {
    const o = ossos[nm], v = L[i];
    if (!o) return;
    o.position.fromArray(v.translation || [0, 0, 0]);
    o.quaternion.fromArray(v.rotation || [0, 0, 0, 1]);
    o.scale.fromArray(v.scale || [1, 1, 1]);
  });
}

/** Posições (Float64Array n*3) dos vértices escolhidos (idx) com a pose dada. */
export function skinVerts(skinM, P, J, W, idx) {
  const out = new Float64Array(idx.length * 3);
  for (let q = 0; q < idx.length; q++) {
    const v = idx[q], x = P[v * 3], y = P[v * 3 + 1], z = P[v * 3 + 2];
    let ox = 0, oy = 0, oz = 0;
    for (let k = 0; k < 4; k++) {
      const w = W[v * 4 + k];
      if (w === 0) continue;
      const m = skinM[J[v * 4 + k]];
      ox += w * (m[0] * x + m[1] * y + m[2] * z + m[3]);
      oy += w * (m[4] * x + m[5] * y + m[6] * z + m[7]);
      oz += w * (m[8] * x + m[9] * y + m[10] * z + m[11]);
    }
    out[q * 3] = ox; out[q * 3 + 1] = oy; out[q * 3 + 2] = oz;
  }
  return out;
}
