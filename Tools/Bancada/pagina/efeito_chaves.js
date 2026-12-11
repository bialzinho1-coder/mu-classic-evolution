// Bancada de Animação: o EFEITO DAS CHAVES que o Godot retirou na importação, em todos os clipes do herói (JavaScript puro).
//
// Recebe o esqueleto e o clipe do .glb (glb.js, já carregados) e as chaves do clipe como o Godot o importou
// ("godot-chaves-do-clipe" v1, com "valores"), e devolve medidas, sem julgamento:
//   a. chaves do .glb × do Godot por trilha (chaves_godot.js);
//   b. os VALORES das chaves que ficaram contra os do .glb (ângulo em graus com |q·q'|, para q e −q darem 0; posição em mm);
//   c. o afastamento de pontos-chave (punhos, pés, cabeça, quadril e a ponta da lâmina nos golpes), em m do jogo, entre o
//      movimento reconstruído "como o Godot toca" e o do .glb pela conta da bancada, na grade de 1/120 s.
// SUPOSIÇÃO sobre o tocador do Godot (declarada, não conferida no código do Godot): a MESMA lei de glb.js (slerp na
// rotação, linear na posição e na escala, a chave da ponta fora do intervalo) sobre as chaves dele; trilha que o Godot não
// tem = a pose de descanso do osso (o TRS do nó no .glb). O .glb vai pela conta da bancada (glb.js sample, a mesma lei).
// TEMPO: tudo aqui é tempo do CLIPE a 1× (instantes "s", quadros, "tempo acima de 1 cm"); a velocidade do golpe não entra
// na conta. O resultado declara isso em "velocidade_do_golpe": 1. Com o golpe a v×, um tempo daqui dura ÷ v em tempo real.

import { trs, slerp, valorNaTrilha } from './glb.js';
import { nomeNoGodot, ossoDoCaminho, TIPOS, compararChaves, confereChaves } from './chaves_godot.js';
import { posicao, ESCALA } from './ancoras.js';

export const FORMATO_LISTA = 'godot-chaves-lista';
export const FORMATO_EFEITO = 'bancada-efeito-chaves';
export const VERSAO_EFEITO = 1;
/** Os pontos-chave: nome → osso do esqueleto (sem o prefixo). Punho = a junta da mão. */
export const PONTOS = { punho_direito: 'RightHand', punho_esquerdo: 'LeftHand', pe_direito: 'RightFoot', pe_esquerdo: 'LeftFoot', cabeca: 'Head', quadril: 'Hips' };
/** Limiar do "tempo acima de" (m do jogo): pedido do coordenador, não é limite de qualidade. */
export const LIMIAR_M = 0.01;
export const PASSO = 1 / 120;
/** A velocidade do golpe em que este módulo mede: sempre o clipe a 1× (declarada no resultado, não é entrada). */
export const VELOCIDADE_MEDIDA = 1;

/** O formato da lista: null ou o erro. */
export function confereLista(d) {
  if (!d || typeof d !== 'object' || Array.isArray(d)) return '_lista.json: não é um objeto JSON';
  if (d.formato !== FORMATO_LISTA) return `_lista.json: formato "${d.formato}" (esperado "${FORMATO_LISTA}")`;
  if (d.versao !== 1) return `_lista.json: versão ${JSON.stringify(d.versao)} desconhecida (esta bancada lê a 1)`;
  if (d.ok !== true || !Array.isArray(d.clipes) || !d.clipes.every((c) => typeof c === 'string' && /^[A-Za-z0-9_-]{1,60}$/.test(c))) return '_lista.json: falta "ok": true ou a lista "clipes" (nomes simples)';
  return null;
}
/** O formato de um clipe COM valores: null ou o erro. */
export function confereClipeComValores(d, clipe) {
  const e = confereChaves(d, clipe);
  if (e) return e.replace(/^chaves\.json/, `${clipe}.json`);
  for (const t of d.trilhas) {
    const n = t.tipo === 2 ? 4 : 3;
    if (!Array.isArray(t.valores) || t.valores.length !== t.tempos_s.length || !t.valores.every((v) => Array.isArray(v) && v.length === n && v.every(Number.isFinite)))
      return `${clipe}.json: a trilha ${t.caminho} (tipo ${t.tipo}) sem "valores" (um [${n}] por chave)`;
  }
  return null;
}

/** As trilhas do clipe do .glb: [{ no, osso (nome do .glb), canal, tempos, valores (lista de listas), interp }]. */
export function trilhasDoClipe(glb, clip) {
  const out = [];
  for (const [no, canais] of clip.canais) for (const [canal, [tempos, valores, nc, interp]] of Object.entries(canais)) {
    const vs = [];
    for (let k = 0; k < tempos.length; k++) vs.push(Array.from(valores.subarray(k * nc, k * nc + nc)));
    out.push({ no, osso: glb.doc.nodes[no].name, canal, tempos: Array.from(tempos), valores: vs, interp });
  }
  return out;
}

const dot4 = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3];
/** Ângulo (graus) entre duas rotações, sem ligar para o sinal (q e −q são a mesma rotação). */
export const anguloQ = (a, b) => (2 * Math.acos(Math.min(1, Math.abs(dot4(a, b)) / (Math.hypot(...a) * Math.hypot(...b)))) * 180) / Math.PI;
/** slerp: a lei única de glb.js (reexportada para quem já importava daqui). */
export { slerp };

/**
 * b. Os valores das chaves que ficaram no Godot contra as do .glb no mesmo tempo:
 * { rotacao_max_graus, posicao_max_mm, escala_max, com_sinal_trocado (q·q' < 0, contadas e ignoradas), comparadas, onde }.
 */
export function compararValores(trilhasGlb, godot) {
  const porChave = new Map(godot.trilhas.map((t) => [ossoDoCaminho(t.caminho) + '|' + TIPOS[t.tipo], t]));
  const out = { rotacao_max_graus: 0, posicao_max_mm: 0, escala_max: 0, com_sinal_trocado: 0, comparadas: 0, onde: {} };
  for (const g of trilhasGlb) {
    const t = porChave.get(nomeNoGodot(g.osso) + '|' + g.canal);
    if (!t) continue;
    t.tempos_s.forEach((s, i) => {
      const k = g.tempos.findIndex((x) => Math.abs(x - s) < 1e-4);
      if (k < 0) return;
      const a = g.valores[k], b = t.valores[i];
      out.comparadas++;
      if (g.canal === 'rotation') {
        if (dot4(a, b) < 0) out.com_sinal_trocado++;
        const ang = anguloQ(a, b);
        if (ang > out.rotacao_max_graus) { out.rotacao_max_graus = ang; out.onde.rotacao = { osso: g.osso, s }; }
      } else {
        const d = Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
        if (g.canal === 'translation' && d * 1000 > out.posicao_max_mm) { out.posicao_max_mm = d * 1000; out.onde.posicao = { osso: g.osso, s }; }
        if (g.canal === 'scale' && d > out.escala_max) { out.escala_max = d; out.onde.escala = { osso: g.osso, s }; }
      }
    });
  }
  return out;
}

/**
 * b2. As chaves "a mais" do Godot (instantes onde o .glb não tem chave, ex. todos os quadros gravados com o otimizador
 * desligado): o valor que o Godot gravou × a interpolação do .glb naquele instante (glb.js valorNaTrilha, a lei única).
 * { chaves, entre_chaves (dentro do intervalo das chaves do .glb: testa a interpolação), na_ponta (antes da primeira ou
 * depois da última chave do .glb, ex. trilha de uma chave só: testa o "segura a chave da ponta"), rotacao_max_graus,
 * posicao_max_mm, escala_max, onde }.
 */
export function valoresAMais(trilhasGlb, godot) {
  const porChave = new Map(godot.trilhas.map((t) => [ossoDoCaminho(t.caminho) + '|' + TIPOS[t.tipo], t]));
  const out = { chaves: 0, entre_chaves: 0, na_ponta: 0, rotacao_max_graus: 0, posicao_max_mm: 0, escala_max: 0, onde: {} };
  for (const g of trilhasGlb) {
    const t = porChave.get(nomeNoGodot(g.osso) + '|' + g.canal);
    if (!t) continue;
    t.tempos_s.forEach((s, i) => {
      if (g.tempos.some((x) => Math.abs(x - s) < 1e-4)) return;
      if (s < g.tempos[0] || s > g.tempos[g.tempos.length - 1]) out.na_ponta++; else out.entre_chaves++;
      const a = valorNaTrilha(g.tempos, (k) => g.valores[k], g.canal, g.interp, s), b = t.valores[i];
      out.chaves++;
      if (g.canal === 'rotation') {
        const ang = anguloQ(a, b);
        if (ang > out.rotacao_max_graus) { out.rotacao_max_graus = ang; out.onde.rotacao = { osso: g.osso, s, quadro: Math.round(s * 30) }; }
      } else {
        const d = Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
        if (g.canal === 'translation' && d * 1000 > out.posicao_max_mm) { out.posicao_max_mm = d * 1000; out.onde.posicao = { osso: g.osso, s, quadro: Math.round(s * 30) }; }
        if (g.canal === 'scale' && d > out.escala_max) { out.escala_max = d; out.onde.escala = { osso: g.osso, s }; }
      }
    });
  }
  return out;
}

/** Valor de uma trilha do Godot no instante t: a lei única de glb.js (valorNaTrilha). */
const valorEm = (tempos, valores, canal, t, interp) => valorNaTrilha(tempos, (k) => valores[k], canal, interp, t);

/** A pose local "como o Godot toca" no instante t: (t) → matrizes locais das juntas (a mesma forma de Skeleton.sample). */
export function tocadorGodot(sk, godot) {
  const porChave = new Map(godot.trilhas.map((t) => [ossoDoCaminho(t.caminho) + '|' + TIPOS[t.tipo], t]));
  const juntas = sk.nodes.map((no) => {
    const nd = sk.glb.doc.nodes[no], nome = nomeNoGodot(nd.name);
    const tr = {};
    for (const canal of ['translation', 'rotation', 'scale']) { const t = porChave.get(nome + '|' + canal); if (t) tr[canal] = t; }
    return { nd, tr, vazio: !Object.keys(tr).length };
  });
  return (t) => juntas.map((j, i) => {
    if (j.vazio) return sk.restLocal[i];
    const v = { translation: j.nd.translation, rotation: j.nd.rotation, scale: j.nd.scale };
    for (const [canal, x] of Object.entries(j.tr)) v[canal] = valorEm(x.tempos_s, x.valores, canal, t, x.interpolacao);
    return trs(v.translation, v.rotation, v.scale);
  });
}

/** O que o tocador reconstruído usou: interpolações que aparecem nas trilhas do Godot (1 = linear) e se há comprimida. */
const tocadorInfo = (godot) => ({ interpolacoes: [...new Set(godot.trilhas.map((t) => t.interpolacao))].sort(), comprimidas: godot.trilhas.filter((t) => t.comprimida).length });

/** A grade: 0, 1/120, ... até a duração (com a duração no fim). */
export function grade(T) {
  const n = Math.floor(T / PASSO + 1e-9), g = [];
  for (let i = 0; i <= n; i++) g.push(i * PASSO);
  if (T - g[g.length - 1] > 1e-9) g.push(T);
  return g;
}

/**
 * c. O efeito num clipe. op: { sk, clip (do .glb), godot (o <clipe>.json conferido), armas (ou null), fps }.
 * Devolve { chaves, valores, pontos: { nome: { max_m, s, quadro, max_quadros_m, quadro_max_quadros, acima_s } }, maior }.
 */
export function efeitoNoClipe({ sk, clip, godot, armas = null, fps = 30, base = true }) {
  const trilhas = trilhasDoClipe(sk.glb, clip);
  const chaves = compararChaves(trilhas.map((t) => ({ osso: t.osso, canal: t.canal, tempos: t.tempos })), godot, fps);
  const valores = compararValores(trilhas, godot), a_mais = valoresAMais(trilhas, godot);
  const toca = tocadorGodot(sk, godot);
  // o mesmo tocador com TODAS as chaves do .glb: separa o que vem das chaves retiradas do que vem do jeito de interpolar
  const todas = { trilhas: trilhas.map((t) => ({ caminho: 'Skeleton3D:' + nomeNoGodot(t.osso), tipo: { translation: 1, rotation: 2, scale: 3 }[t.canal], interpolacao: 1, tempos_s: t.tempos, valores: t.valores })) };
  const tocaTodas = base ? tocadorGodot(sk, todas) : null;
  const nomes = Object.keys(PONTOS).filter((n) => sk.index[PONTOS[n]] !== undefined);
  const laminas = armas ? ['direita', 'esquerda'].filter((l) => armas[l]) : [];
  const onde = (w) => {
    const o = {};
    for (const n of nomes) { const M = w[sk.index[PONTOS[n]]]; o[n] = [M[3], M[7], M[11]]; }
    for (const l of laminas) o['ponta_' + l] = posicao({ tipo: 'arma', arma: l, ponto: 'ponta' }, sk, w, armas).p;
    return o;
  };
  const dist = (x, y) => Math.hypot(x[0] - y[0], x[1] - y[1], x[2] - y[2]) * ESCALA;
  /** estatística por ponto: máximo (instante e quadro), máximo só nos quadros inteiros, tempo acima de 1 cm */
  const novo = () => ({ pontos: {}, acima_1cm_s: 0 });
  const conta = (E, n, d, s, quadro, inteiro) => {
    const p = (E.pontos[n] ??= { max_m: 0, s: 0, quadro: 0, max_quadros_m: 0, quadro_max_quadros: 0, acima_s: 0 });
    if (d > p.max_m) Object.assign(p, { max_m: d, s, quadro });
    if (inteiro && d > p.max_quadros_m) Object.assign(p, { max_quadros_m: d, quadro_max_quadros: quadro });
    if (d > LIMIAR_M) p.acima_s += PASSO;
    return d > LIMIAR_M;
  };
  const tot = novo(), soCh = novo(), soIn = novo();
  const T = clip.duracao;
  for (const s of grade(T)) {
    const a = onde(sk.fk(toca(s))), b = onde(sk.fk(sk.sample(clip, s))), c = tocaTodas ? onde(sk.fk(tocaTodas(s))) : null;
    const quadro = Math.round(s * fps), inteiro = Math.abs(s * fps - quadro) < 1e-6;
    let k1 = false, k2 = false;
    for (const n of Object.keys(a)) {
      if (conta(tot, n, dist(a[n], b[n]), s, quadro, inteiro)) k1 = true;
      if (c) { if (conta(soCh, n, dist(a[n], c[n]), s, quadro, inteiro)) k2 = true; conta(soIn, n, dist(c[n], b[n]), s, quadro, inteiro); }
    }
    if (k1) tot.acima_1cm_s += PASSO;
    if (k2) soCh.acima_1cm_s += PASSO;
  }
  const maiorDe = (E) => { let m = null; for (const [n, p] of Object.entries(E.pontos)) if (!m || p.max_m > m.max_m) m = { ponto: n, ...p }; return m; };
  const resumo = (E) => ({ maior: maiorDe(E), acima_1cm_s: E.acima_1cm_s, max_quadros_inteiros_m: Math.max(0, ...Object.values(E.pontos).map((p) => p.max_quadros_m)) });
  return {
    duracao_s: T, velocidade_do_golpe: VELOCIDADE_MEDIDA, chaves, valores, a_mais, pontos: tot.pontos, maior: maiorDe(tot), acima_1cm_s: tot.acima_1cm_s,
    so_chaves: base ? { ...resumo(soCh), pontos: soCh.pontos } : null,
    so_interpolacao: base ? (({ maior, ...r }) => ({ max_m: maior?.max_m ?? 0, ponto: maior?.ponto ?? null, s: maior?.s ?? null, ...r }))(resumo(soIn)) : null,
    tocador: tocadorInfo(godot),
  };
}

/** O resumo e a tabela (efeito.md), ordenada do maior afastamento para o menor. */
export function resumoDoEfeito(linhas) {
  const ord = [...linhas].sort((a, b) => (b.maior?.max_m ?? 0) - (a.maior?.max_m ?? 0));
  const acima = (m) => ord.filter((l) => (l.maior?.max_m ?? 0) > m).length;
  const ch = (l) => l.so_chaves?.maior?.max_m ?? 0, ordCh = [...linhas].sort((a, b) => ch(b) - ch(a)), acimaCh = (m) => ordCh.filter((l) => ch(l) > m).length;
  return { ordem: ord.map((l) => l.clipe), clipes: ord.length, acima_1cm: acima(0.01), acima_3cm: acima(0.03), acima_5cm: acima(0.05),
    piores: ord.slice(0, 5).map((l) => ({ clipe: l.clipe, ponto: l.maior?.ponto ?? null, cm: (l.maior?.max_m ?? 0) * 100, quadro: l.maior?.quadro ?? null })),
    chaves_glb: ord.reduce((s, l) => s + l.chaves.total_glb, 0), chaves_retiradas: ord.reduce((s, l) => s + l.chaves.retiradas, 0),
    chaves_glb_no_godot: ord.reduce((s, l) => s + l.chaves.total_glb - l.chaves.retiradas, 0), chaves_godot: ord.reduce((s, l) => s + l.chaves.total_godot, 0),
    chaves_a_mais: ord.reduce((s, l) => s + (l.chaves.a_mais ?? 0), 0),
    a_mais: ord.reduce((a, l) => { const x = l.a_mais; if (!x) return a; a.chaves += x.chaves; a.entre_chaves += x.entre_chaves; a.na_ponta += x.na_ponta;
      if (x.rotacao_max_graus > a.rotacao_max_graus) Object.assign(a, { rotacao_max_graus: x.rotacao_max_graus, onde_rotacao: `${l.clipe}, ${x.onde.rotacao?.osso}, quadro ${x.onde.rotacao?.quadro}` });
      if (x.posicao_max_mm > a.posicao_max_mm) Object.assign(a, { posicao_max_mm: x.posicao_max_mm, onde_posicao: `${l.clipe}, ${x.onde.posicao?.osso}, quadro ${x.onde.posicao?.quadro}` });
      a.escala_max = Math.max(a.escala_max, x.escala_max); return a; }, { chaves: 0, entre_chaves: 0, na_ponta: 0, rotacao_max_graus: 0, onde_rotacao: '–', posicao_max_mm: 0, onde_posicao: '–', escala_max: 0 }),
    so_chaves: { acima_1cm: acimaCh(0.01), acima_3cm: acimaCh(0.03), acima_5cm: acimaCh(0.05),
      piores: ordCh.slice(0, 5).map((l) => ({ clipe: l.clipe, ponto: l.so_chaves?.maior?.ponto ?? null, cm: ch(l) * 100, quadro: l.so_chaves?.maior?.quadro ?? null })) } };
}
const n2 = (x, d = 2) => (x === null || x === undefined ? '–' : x.toFixed(d).replace('.', ','));
/** O quadro de um máximo, só quando o valor passa do piso (a tolerância da validação): abaixo dele o quadro é arbitrário. */
export const quadroSeConta = (m, q, piso) => (m > piso ? String(q) : `– (abaixo de ${n2(piso * 1000, 0)} mm)`);
export function textoDoEfeito(ef) {
  const R = ef.resumo, porNome = new Map(ef.clipes.map((c) => [c.clipe, c])), piso = ef.validacao?.tolerancia_m ?? 0.002, Q = (m, q) => quadroSeConta(m, q, piso);
  const lin = ['# Efeito das chaves retiradas pelo Godot na importação (herói)', '',
    `Modelo ${ef.modelo} · Godot ${ef.versao_godot} · ${ef.data}. Medida, sem valor esperado com fonte: nada aqui diz se é aceitável (é do Diretor).`, '',
    `**Validação contra a execução real (AttackDual, Entrega 4):** ${ef.validacao.texto}`, '',
    `**Resumo:** ${R.clipes} clipes. Nas trilhas que existem nos dois: das ${R.chaves_glb} chaves do .glb, ${R.chaves_glb_no_godot} existem no Godot (${R.chaves_retiradas} retiradas); o Godot tem ${R.chaves_godot} chaves ao todo nessas trilhas, ${R.chaves_a_mais} delas em instantes onde o .glb não tem chave. Maior afastamento acima de 1 cm em ${R.acima_1cm} clipes, de 3 cm em ${R.acima_3cm}, de 5 cm em ${R.acima_5cm}.`,
    `Os cinco piores: ${R.piores.map((p) => `${p.clipe} (${p.ponto}, ${n2(p.cm)} cm, quadro ${Q(p.cm / 100, p.quadro)})`).join('; ')}.`, '',
    `**Só das chaves retiradas** (sem a parte da interpolação): acima de 1 cm em ${R.so_chaves.acima_1cm} clipes, de 3 cm em ${R.so_chaves.acima_3cm}, de 5 cm em ${R.so_chaves.acima_5cm}; os cinco piores: ${R.so_chaves.piores.map((p) => `${p.clipe} (${p.ponto}, ${n2(p.cm)} cm, quadro ${Q(p.cm / 100, p.quadro)})`).join('; ')}.`, '',
    `Valores das chaves que ficaram × .glb: maior diferença de rotação ${n2(ef.valores.rotacao_max_graus, 4)}° (${ef.valores.onde_rotacao}), de posição ${n2(ef.valores.posicao_max_mm, 4)} mm; ${ef.valores.com_sinal_trocado} chave(s) com q e −q (mesma rotação, não contam).`, '',
    `**Chaves a mais do Godot × interpolação do .glb** (o valor que o Godot gravou num instante sem chave no .glb × o .glb interpolado ali, pela lei de glb.js): ${R.a_mais.chaves} chave(s), ${R.a_mais.entre_chaves} entre duas chaves do .glb (testam a interpolação) e ${R.a_mais.na_ponta} fora do intervalo das chaves do .glb (trilhas de uma chave só, por exemplo: testam só o "segura a chave da ponta"); maior diferença de rotação ${n2(R.a_mais.rotacao_max_graus, 6)}° (${R.a_mais.onde_rotacao}), de posição ${n2(R.a_mais.posicao_max_mm, 4)} mm (${R.a_mais.onde_posicao}), de escala ${n2(R.a_mais.escala_max, 6)}.`, '',
    '| Clipe | Chaves do .glb | Retiradas | Chaves no Godot (a mais) | A mais × .glb: rotação, posição | Maior afastamento | Quadro | Tempo acima de 1 cm | Só das chaves retiradas | Só da interpolação |', '|---|---|---|---|---|---|---|---|---|---|'];
  for (const nome of R.ordem) {
    const c = porNome.get(nome), m = c.maior;
    lin.push(`| ${nome} | ${c.chaves.total_glb} | ${c.chaves.retiradas} (${n2((100 * c.chaves.retiradas) / Math.max(1, c.chaves.total_glb), 1)}%) | ${c.chaves.total_godot} (${c.chaves.a_mais ?? 0}) | ${c.a_mais?.chaves ? `${n2(c.a_mais.rotacao_max_graus, 4)}°, ${n2(c.a_mais.posicao_max_mm, 4)} mm` : '–'} | ${m ? `${m.ponto} ${n2(m.max_m * 100)} cm` : '–'} | ${m ? Q(m.max_m, m.quadro) : '–'} | ${m ? `${n2(c.acima_1cm_s * 1000, 0)} ms` : '–'} | ${c.so_chaves?.maior ? `${c.so_chaves.maior.ponto} ${n2(c.so_chaves.maior.max_m * 100)} cm (q ${Q(c.so_chaves.maior.max_m, c.so_chaves.maior.quadro)})` : '–'} | ${c.so_interpolacao ? `${n2(c.so_interpolacao.max_m * 100)} cm` : '–'} |`);
  }
  lin.push('', '"Só das chaves retiradas" = tocador reconstruído com as chaves do Godot × o MESMO tocador com todas as chaves do .glb (os dois por slerp): o que as chaves retiradas mudam. "Só da interpolação" = tocador com todas as chaves × a conta da bancada: desde a correção de fidelidade as duas usam a mesma lei (slerp), e esta coluna deve dar ~0 (ela fica como conferência). As duas partes não somam exatamente o total (são distâncias, não números com sinal).',
    'Afastamento = distância, em m do jogo, entre o ponto no movimento reconstruído "como o Godot toca" (só as chaves que ele guardou) e no do .glb (conta da bancada), na grade de 1/120 s. "Tempo acima de 1 cm" = o tempo, na grade, em que algum ponto do clipe passa de 1 cm.',
    'Suposições: ver LEIA.md (tocador do Godot: slerp/linear entre as chaves dele; trilha ausente = pose de descanso; os valores são os da importação do jogo: a pasta .godot/imported da cópia de teste é uma junção para a do jogo).');
  return lin.join('\n') + '\n';
}
