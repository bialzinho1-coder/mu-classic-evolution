// Bancada de Animação: as CHAVES DO CLIPE no .glb × as chaves que o Godot IMPORTOU (Entrega 4, correções), JavaScript puro.
//
// O Godot grava as chaves do clipe importado (Tools/Efeitos/chaves_do_clipe.gd, formato "godot-chaves-do-clipe" v1); a
// bancada lê as do .glb pelo carregador dela e compara trilha a trilha. Aqui só a conta: recebe as duas listas já lidas.
// O registro diz o FATO (quais chaves faltam); a causa provável fica na sugestão, marcada como dedução.

export const FORMATO_CHAVES = 'godot-chaves-do-clipe';
export const VERSAO_CHAVES = 1;
/** tipo da trilha no Godot (Animation.TrackType) ↔ caminho do canal no glTF */
export const TIPOS = { 1: 'translation', 2: 'rotation', 3: 'scale' };
const NOME_DO_TIPO = { translation: 'posição', rotation: 'rotação', scale: 'escala' };
/** A cadeia da arma de cada lado (ombro, braço, antebraço, mão), nos nomes do .glb. */
export const CADEIA_DA_ARMA = {
  direita: ['mixamorig:RightShoulder', 'mixamorig:RightArm', 'mixamorig:RightForeArm', 'mixamorig:RightHand'],
  esquerda: ['mixamorig:LeftShoulder', 'mixamorig:LeftArm', 'mixamorig:LeftForeArm', 'mixamorig:LeftHand'],
};

/**
 * A ÚNICA correspondência de nomes de osso: o Godot troca ":" por "_" no nome do osso ao importar
 * (mixamorig:RightShoulder ↔ mixamorig_RightShoulder) e o caminho da trilha é "<nó>/Skeleton3D:<osso>".
 * Devolve o nome do osso no Godot para um nome do .glb.
 */
export const nomeNoGodot = (nomeGlb) => String(nomeGlb).replace(/:/g, '_');
/** O osso de um caminho de trilha do Godot (o que vem depois do último ":"). */
export const ossoDoCaminho = (caminho) => { const s = String(caminho); const i = s.lastIndexOf(':'); return i < 0 ? null : s.slice(i + 1); };

/** Confere o chaves.json: null ou o texto do erro. */
export function confereChaves(d, clipe) {
  if (!d || typeof d !== 'object' || Array.isArray(d)) return 'chaves.json: não é um objeto JSON';
  if (d.formato !== FORMATO_CHAVES) return `chaves.json: formato "${d.formato}" (esperado "${FORMATO_CHAVES}")`;
  if (d.versao !== VERSAO_CHAVES) return `chaves.json: versão ${JSON.stringify(d.versao)} desconhecida (esta bancada lê a ${VERSAO_CHAVES})`;
  if (d.ok === false) return `chaves.json: o Godot devolveu erro: ${d.erro || '(sem texto)'}`;
  if (d.ok !== true || !Array.isArray(d.trilhas)) return 'chaves.json: falta "ok": true ou a lista "trilhas"';
  if (clipe && d.clipe !== clipe) return `chaves.json: é do clipe "${d.clipe}", o esperado é do "${clipe}" (rode o roteiro de novo com o clipe certo)`;
  for (const t of d.trilhas) if (!t || typeof t.caminho !== 'string' || !TIPOS[t.tipo] || !Array.isArray(t.tempos_s) || !t.tempos_s.every((x) => Number.isFinite(x)))
    return `chaves.json: trilha mal formada (${JSON.stringify(t)?.slice(0, 80)})`;
  return null;
}

/**
 * Compara. glb: [{ osso (nome do .glb), canal ('translation'|'rotation'|'scale'), tempos: [s] }]; godot: o chaves.json
 * conferido; fps: para dar o quadro de cada tempo. Devolve { trilhas: [{ osso, canal, glb, godot, faltam: [{ quadro, s }] }],
 * ausentes: [{ osso, canal, chaves }], total_glb, total_godot, retiradas, glb_no_godot (chaves do .glb que existem no Godot),
 * a_mais (chaves do Godot em instantes onde o .glb não tem chave) }. Tudo só nas trilhas que existem nos dois.
 */
export function compararChaves(glb, godot, fps) {
  const porChave = new Map();
  for (const t of godot.trilhas) porChave.set(ossoDoCaminho(t.caminho) + '|' + TIPOS[t.tipo], t);
  const trilhas = [], ausentes = [];
  let total_glb = 0, total_godot = 0, retiradas = 0, a_mais = 0;
  for (const g of glb) {
    const t = porChave.get(nomeNoGodot(g.osso) + '|' + g.canal);
    if (!t) { ausentes.push({ osso: g.osso, canal: g.canal, chaves: g.tempos.length }); continue; }
    total_glb += g.tempos.length;                       // só as trilhas que existem nos dois (as ausentes vão à parte)
    total_godot += t.tempos_s.length;
    const faltam = g.tempos.filter((s) => !t.tempos_s.some((x) => Math.abs(x - s) < 1e-4)).map((s) => ({ quadro: Math.round(s * fps), s }));
    retiradas += faltam.length;
    a_mais += t.tempos_s.filter((x) => !g.tempos.some((s) => Math.abs(x - s) < 1e-4)).length;
    if (faltam.length) trilhas.push({ osso: g.osso, canal: g.canal, glb: g.tempos.length, godot: t.tempos_s.length, faltam });
  }
  return { trilhas, ausentes, total_glb, total_godot, retiradas, glb_no_godot: total_glb - retiradas, a_mais };
}

/** As contagens em palavras, separadas: quantas chaves do .glb existem no Godot, e quantas o Godot tem ao todo. */
export function textoDasContagens(c) {
  const falta = c.retiradas ? `faltam ${c.retiradas}, em ${c.trilhas.length} trilha(s)` : 'não falta nenhuma';
  const total = `o Godot tem ${c.total_godot} chaves nessas trilhas` + (c.a_mais ? `, ${c.a_mais} delas em instantes onde o .glb não tem chave` : ', todas em instantes onde o .glb também tem');
  return `Nas trilhas que existem nos dois: das ${c.total_glb} chaves do .glb, ${c.glb_no_godot} existem no Godot (${falta}); ${total}.`;
}

const ms = (s) => `${(s * 1000).toFixed(0)} ms`;
/** A chave retirada mais perto do instante s na cadeia da arma do lado, ou null. */
export function chaveMaisPerto(cmp, lado, s) {
  if (!cmp || !CADEIA_DA_ARMA[lado] || !Number.isFinite(s)) return null;
  let melhor = null;
  for (const t of cmp.trilhas) if (CADEIA_DA_ARMA[lado].includes(t.osso)) for (const f of t.faltam) {
    const d = Math.abs(f.s - s);
    if (!melhor || d < melhor.distancia_s) melhor = { osso: t.osso, canal: t.canal, quadro: f.quadro, s: f.s, distancia_s: d };
  }
  return melhor;
}
/** O texto da sugestão a mais para um registro fora (dedução, não prova). */
export const textoDaChave = (c) => `Dedução (não provada pela comparação): falta no clipe importado a chave do quadro ${c.quadro} (${ms(c.s)}) da ${NOME_DO_TIPO[c.canal]} de ${c.osso}, a ${ms(c.distancia_s)} deste instante; ali o Godot interpola entre as vizinhas.`;

/** Os registros das chaves: { chaves_retiradas (total), chaves_do_osso (um por trilha com falta), trilhas_ausentes (medida) }. */
export function registrosDasChaves(cmp, godot) {
  const out = [];
  const origem = { modelo: godot.modelo ?? null, versao_godot: godot.versao_godot ?? null };
  out.push({ metrica: 'godot.chaves_retiradas', id: null, valor: cmp.retiradas,
    evidencia: { chaves_no_glb: cmp.total_glb, chaves_do_glb_no_godot: cmp.glb_no_godot, chaves_no_godot: cmp.total_godot, chaves_a_mais_no_godot: cmp.a_mais, trilhas_com_falta: cmp.trilhas.length, ...origem },
    texto: textoDasContagens(cmp) });
  for (const t of cmp.trilhas) {
    const q = t.faltam.map((f) => f.quadro);
    out.push({ metrica: 'godot.chaves_do_osso', id: `${t.osso} (${NOME_DO_TIPO[t.canal]})`, valor: t.faltam.length,
      evidencia: { osso: t.osso, osso_no_godot: nomeNoGodot(t.osso), canal: t.canal, chaves_no_glb: t.glb, chaves_no_godot: t.godot, quadros_faltando: q, tempos_s: t.faltam.map((f) => f.s) },
      texto: `${t.osso} (${NOME_DO_TIPO[t.canal]}): o Godot tem ${t.godot} de ${t.glb} chaves; faltam os quadros ${q.join(', ')}.` });
  }
  out.push({ metrica: 'godot.trilhas_ausentes', id: null, valor: cmp.ausentes.length, medida: true,
    evidencia: { trilhas: cmp.ausentes.map((a) => `${a.osso} (${NOME_DO_TIPO[a.canal]}, ${a.chaves} chave(s))`) },
    texto: `${cmp.ausentes.length} trilha(s) do .glb não existem no clipe importado (${cmp.ausentes.every((a) => a.chaves === 1) ? 'todas de 1 chave só, sem movimento' : 'há trilhas com movimento entre elas'}).` });
  return out;
}
export const SUGESTAO_CHAVES = 'Dedução (não provada pela bancada): o importador do Godot simplificou as trilhas do clipe (o otimizador de animação da importação do .glb). Conferir as opções de importação do hero_knight.glb antes de mexer na composição.';
