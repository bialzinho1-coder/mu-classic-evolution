# -*- coding: utf-8 -*-
"""Leitura e regravacao de .glb de heroi sem passar pelo Blender (rodada 168).

So as animacoes (e, se pedido, a posicao de um no solto como a arma) sao trocadas: malhas, pele, materiais e texturas
ficam byte a byte como estavam. Eixos do glTF: +Y para cima; os herois olham para +X e a direita deles e +Z.
"""
import json
import struct

import numpy as np

COMP = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NCOMP = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def trs_matrix(t=None, r=None, s=None):
    m = np.eye(4)
    if r is not None:
        m[:3, :3] = quat_to_mat(np.asarray(r, float))
    if s is not None:
        m[:3, :3] = m[:3, :3] * np.asarray(s, float)[None, :]
    if t is not None:
        m[:3, 3] = t
    return m


def quat_to_mat(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def mat_to_quat(m):
    m = np.asarray(m)[:3, :3]
    t = m[0, 0] + m[1, 1] + m[2, 2]
    if t > 0:
        s = np.sqrt(t + 1.0) * 2
        q = [(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, 0.25 * s]
    elif m[0, 0] > m[1, 1] and m[0, 0] > m[2, 2]:
        s = np.sqrt(1.0 + m[0, 0] - m[1, 1] - m[2, 2]) * 2
        q = [0.25 * s, (m[0, 1] + m[1, 0]) / s, (m[0, 2] + m[2, 0]) / s, (m[2, 1] - m[1, 2]) / s]
    elif m[1, 1] > m[2, 2]:
        s = np.sqrt(1.0 + m[1, 1] - m[0, 0] - m[2, 2]) * 2
        q = [(m[0, 1] + m[1, 0]) / s, 0.25 * s, (m[1, 2] + m[2, 1]) / s, (m[0, 2] - m[2, 0]) / s]
    else:
        s = np.sqrt(1.0 + m[2, 2] - m[0, 0] - m[1, 1]) * 2
        q = [(m[0, 2] + m[2, 0]) / s, (m[1, 2] + m[2, 1]) / s, 0.25 * s, (m[1, 0] - m[0, 1]) / s]
    q = np.array(q)
    return q / np.linalg.norm(q)


class Glb:
    def __init__(self, path):
        raw = open(path, "rb").read()
        magic, version, _ = struct.unpack("<III", raw[:12])
        assert magic == 0x46546C67 and version == 2, "nao e um .glb 2.0: %s" % path
        n = struct.unpack("<I", raw[12:16])[0]
        self.doc = json.loads(raw[20:20 + n])
        off = 20 + n
        m, kind = struct.unpack("<II", raw[off:off + 8])
        assert kind == 0x004E4942
        self.bin = raw[off + 8:off + 8 + m]
        self.path = path

    # ------------------------------------------------------------------ leitura
    def accessor(self, i):
        a = self.doc["accessors"][i]
        assert "sparse" not in a, "accessor esparso nao tratado"
        v = self.doc["bufferViews"][a["bufferView"]]
        dt = np.dtype(COMP[a["componentType"]])
        nc = NCOMP[a["type"]]
        start = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        stride = v.get("byteStride", 0)
        if stride and stride != dt.itemsize * nc:
            rows = [np.frombuffer(self.bin, dt, nc, start + k * stride) for k in range(a["count"])]
            arr = np.array(rows)
        else:
            arr = np.frombuffer(self.bin, dt, a["count"] * nc, start).reshape(a["count"], nc)
        arr = arr.astype(np.float64) if dt == np.float32 else arr
        if a.get("normalized"):
            arr = arr.astype(np.float64) / {np.uint8: 255.0, np.uint16: 65535.0, np.int8: 127.0, np.int16: 32767.0}[COMP[a["componentType"]]]
        return arr

    def node_index(self, name):
        for i, nd in enumerate(self.doc["nodes"]):
            if nd.get("name") == name:
                return i
        return None

    def find_nodes(self, prefix):
        return [i for i, nd in enumerate(self.doc["nodes"]) if nd.get("name", "").startswith(prefix)]

    def node_local(self, i):
        nd = self.doc["nodes"][i]
        if "matrix" in nd:
            return np.array(nd["matrix"], float).reshape(4, 4).T
        return trs_matrix(nd.get("translation"), nd.get("rotation"), nd.get("scale"))

    def parents(self):
        par = {}
        for i, nd in enumerate(self.doc["nodes"]):
            for c in nd.get("children", []):
                par[c] = i
        return par

    def node_world(self, i, par=None):
        par = par or self.parents()
        m = self.node_local(i)
        while i in par:
            i = par[i]
            m = self.node_local(i) @ m
        return m

    def clips(self):
        """{nome: {no: {'translation'|'rotation'|'scale': (tempos, valores, interpolacao)}}}"""
        out = {}
        for a in self.doc.get("animations", []):
            d = {}
            for c in a["channels"]:
                s = a["samplers"][c["sampler"]]
                d.setdefault(c["target"]["node"], {})[c["target"]["path"]] = (
                    self.accessor(s["input"])[:, 0], self.accessor(s["output"]), s.get("interpolation", "LINEAR"))
            out[a["name"]] = d
        return out

    def mesh_data(self, node):
        """Vertices da malha de um no: (posicoes, juntas, pesos) somando as primitivas; juntas/pesos None se nao tem pele."""
        nd = self.doc["nodes"][node]
        P, J, W = [], [], []
        for prim in self.doc["meshes"][nd["mesh"]]["primitives"]:
            at = prim["attributes"]
            P.append(self.accessor(at["POSITION"]))
            if "JOINTS_0" in at:
                J.append(self.accessor(at["JOINTS_0"]).astype(int))
                W.append(self.accessor(at["WEIGHTS_0"]).astype(float))
        P = np.concatenate(P)
        if not J:
            return P, None, None
        W = np.concatenate(W)
        W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
        return P, np.concatenate(J), W

    def mesh_normals(self, node):
        """Normais dos vertices da malha de um no, na mesma ordem de mesh_data (None se a malha nao as traz)."""
        nd = self.doc["nodes"][node]
        N = []
        for prim in self.doc["meshes"][nd["mesh"]]["primitives"]:
            if "NORMAL" not in prim["attributes"]:
                return None
            N.append(self.accessor(prim["attributes"]["NORMAL"]).astype(float))
        return np.concatenate(N)

    # ------------------------------------------------------------------ gravacao
    def replace_animations(self, clips):
        """clips: lista de (nome, tempos[T], {no: {'translation': [T,3], 'rotation': [T,4]}}). Refaz o buffer sem os
        dados das animacoes antigas; todo o resto e copiado sem mexer."""
        doc = self.doc
        used = set()
        for m in doc.get("meshes", []):
            for p in m["primitives"]:
                used.update(p["attributes"].values())
                if "indices" in p:
                    used.add(p["indices"])
                for tg in p.get("targets", []):
                    used.update(tg.values())
        for s in doc.get("skins", []):
            if "inverseBindMatrices" in s:
                used.add(s["inverseBindMatrices"])
        keep_acc = sorted(used)
        acc_map = {old: new for new, old in enumerate(keep_acc)}
        keep_view = sorted({doc["accessors"][i]["bufferView"] for i in keep_acc} | {im["bufferView"] for im in doc.get("images", []) if "bufferView" in im})
        view_map = {old: new for new, old in enumerate(keep_view)}
        blob = bytearray()
        views = []
        for old in keep_view:
            v = dict(doc["bufferViews"][old])
            while len(blob) % 4:
                blob.append(0)
            start = v.get("byteOffset", 0)
            data = self.bin[start:start + v["byteLength"]]
            v["byteOffset"] = len(blob)
            blob += data
            views.append(v)
        accs = []
        for old in keep_acc:
            a = dict(doc["accessors"][old])
            a["bufferView"] = view_map[a["bufferView"]]
            accs.append(a)
        for m in doc.get("meshes", []):
            for p in m["primitives"]:
                p["attributes"] = {k: acc_map[v] for k, v in p["attributes"].items()}
                if "indices" in p:
                    p["indices"] = acc_map[p["indices"]]
                for tg in p.get("targets", []):
                    for k in tg:
                        tg[k] = acc_map[tg[k]]
        for s in doc.get("skins", []):
            if "inverseBindMatrices" in s:
                s["inverseBindMatrices"] = acc_map[s["inverseBindMatrices"]]
        for im in doc.get("images", []):
            if "bufferView" in im:
                im["bufferView"] = view_map[im["bufferView"]]

        def add(arr, kind):
            arr = np.ascontiguousarray(arr, dtype=np.float32)
            while len(blob) % 4:
                blob.append(0)
            views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": arr.nbytes})
            blob.extend(arr.tobytes())
            a = {"bufferView": len(views) - 1, "componentType": 5126, "count": int(arr.shape[0]), "type": kind}
            if kind == "SCALAR":
                a["min"] = [float(arr.min())]
                a["max"] = [float(arr.max())]
            accs.append(a)
            return len(accs) - 1

        anims = []
        for name, times, tracks in clips:
            tin = add(np.asarray(times, np.float32), "SCALAR")
            samplers, channels = [], []
            for node, paths in tracks.items():
                for path, values in paths.items():
                    values = np.asarray(values, np.float32)
                    if np.abs(values - values[0]).max() < 1e-7:        # parado o clipe todo: uma chave so
                        t1 = add(np.asarray(times[:1], np.float32), "SCALAR")
                        out = add(values[:1], "VEC4" if path == "rotation" else "VEC3")
                        samplers.append({"input": t1, "output": out, "interpolation": "STEP"})
                    else:
                        out = add(values, "VEC4" if path == "rotation" else "VEC3")
                        samplers.append({"input": tin, "output": out, "interpolation": "LINEAR"})
                    channels.append({"sampler": len(samplers) - 1, "target": {"node": int(node), "path": path}})
            anims.append({"name": name, "samplers": samplers, "channels": channels})
        doc["animations"] = anims
        doc["accessors"] = accs
        doc["bufferViews"] = views
        while len(blob) % 4:
            blob.append(0)
        doc["buffers"] = [{"byteLength": len(blob)}]
        self.bin = bytes(blob)

    def save(self, path):
        js = json.dumps(self.doc, separators=(",", ":")).encode("utf-8")
        js += b" " * ((4 - len(js) % 4) % 4)
        body = self.bin + b"\0" * ((4 - len(self.bin) % 4) % 4)
        total = 12 + 8 + len(js) + 8 + len(body)
        with open(path, "wb") as f:
            f.write(struct.pack("<III", 0x46546C67, 2, total))
            f.write(struct.pack("<II", len(js), 0x4E4F534A))
            f.write(js)
            f.write(struct.pack("<II", len(body), 0x004E4942))
            f.write(body)


class Skeleton:
    """As juntas da pele do heroi, com a pose de descanso no mundo (inversa da matriz de ligacao)."""

    def __init__(self, glb, skin=0):
        doc = glb.doc
        sk = doc["skins"][skin]
        self.glb = glb
        self.nodes = list(sk["joints"])
        self.names = [doc["nodes"][n]["name"].split(":")[-1] for n in self.nodes]
        self.index = {n: i for i, n in enumerate(self.names)}
        par = glb.parents()
        of_node = {n: i for i, n in enumerate(self.nodes)}
        self.parent = [of_node.get(par.get(n), -1) for n in self.nodes]
        self.rest_local = np.array([glb.node_local(n) for n in self.nodes])
        ibm = glb.accessor(sk["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
        self.ibm = ibm
        self.bind_world = np.linalg.inv(ibm)                # onde cada junta esta quando a malha nao deforma
        roots = [i for i, p in enumerate(self.parent) if p < 0]
        self.root = roots[0]
        rn = self.nodes[self.root]
        self.above = glb.node_world(par[rn], par) if rn in par else np.eye(4)   # nos acima do esqueleto
        self.order = self._order()
        self.rest_world = self.fk(self.rest_local)
        self.children = [[] for _ in self.nodes]
        for i, p in enumerate(self.parent):
            if p >= 0:
                self.children[p].append(i)

    def _order(self):
        done, order = set(), []
        while len(order) < len(self.nodes):
            for i, p in enumerate(self.parent):
                if i not in done and (p < 0 or p in done):
                    done.add(i)
                    order.append(i)
        return order

    def fk(self, local):
        world = np.zeros_like(local)
        for i in self.order:
            p = self.parent[i]
            world[i] = (self.above if p < 0 else world[p]) @ local[i]
        return world

    def pos(self, world, name):
        return world[self.index[name], :3, 3]

    def sample(self, clip, t):
        """Matrizes locais das juntas no instante t de um clipe lido por Glb.clips()."""
        local = self.rest_local.copy()
        for j, node in enumerate(self.nodes):
            tr = clip.get(node)
            if not tr:
                continue
            nd = self.glb.doc["nodes"][node]
            T, R, S = nd.get("translation"), nd.get("rotation"), nd.get("scale")
            vals = {}
            for path, (times, values, interp) in tr.items():
                if len(times) == 1 or t <= times[0]:
                    vals[path] = values[0]
                elif t >= times[-1]:
                    vals[path] = values[-1]
                else:
                    k = int(np.searchsorted(times, t, side="right") - 1)
                    f = 0.0 if interp == "STEP" else (t - times[k]) / (times[k + 1] - times[k])
                    a, b = values[k], values[k + 1]
                    if path == "rotation":
                        if np.dot(a, b) < 0:
                            b = -b
                        v = a + (b - a) * f
                        vals[path] = v / np.linalg.norm(v)
                    else:
                        vals[path] = a + (b - a) * f
            local[j] = trs_matrix(vals.get("translation", T), vals.get("rotation", R), vals.get("scale", S))
        return local

    def skin(self, world, P, J, W):
        """Posicoes dos vertices com a pose dada (matrizes das juntas no mundo)."""
        M = world @ self.ibm                                 # [N,4,4]
        Ph = np.concatenate([P, np.ones((len(P), 1))], 1)
        out = np.zeros((len(P), 3))
        for k in range(J.shape[1]):
            m = M[J[:, k]]                                   # [V,4,4]
            out += W[:, k:k + 1] * np.einsum("vij,vj->vi", m, Ph)[:, :3]
        return out
