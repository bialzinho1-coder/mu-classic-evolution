// Bancada de Animação: a COMPARAÇÃO do esperado (bancada) com o medido (Godot), Entrega 4, em JavaScript puro.
//
// Recebe os dois corpos já lidos (esperado.json, medido.json) e as tolerâncias (perfis/tolerancias_godot.json) e devolve
// registros no formato da bancada: { metrica, nome, valor, unidade, esperado, tolerancia, classe, gravidade, estado,
// evidencia, sugestao, origem }. Uma linha por métrica e por id (âncora, trilha, rajada, lado), com o PIOR quadro como
// evidência. Igualdade exata do contrato = "erro objetivo"; distância contra tolerância proposta = "aviso técnico". A
// aparência entra como um registro "avaliação artística", sem número. Sem nota agregada.

import { contagem, textoContagem } from './perfis.js';
import { FORMATO_ESPERADO, FORMATO_MEDIDO, VERSAO_CONTRATO } from './esperado.js';
import { registrosDasChaves, chaveMaisPerto, textoDaChave, SUGESTAO_CHAVES } from './chaves_godot.js';

export const FORMATO_TOLERANCIAS = 'bancada-tolerancias-godot';
export const VERSAO_TOLERANCIAS = 1;
export const FORMATO_COMPARACAO = 'bancada-comparacao-godot';
export const VERSAO_COMPARACAO = 1;
const CLASSES = ['erro objetivo', 'aviso técnico'];

/** As métricas: [chave da tolerância, nome, sugestão quando fora]. */
export const METRICAS_GODOT = {
  'godot.duracao': ['duracao', 'Duração do clipe', 'o Godot leu outro clipe, ou outra versão do .glb'],
  'godot.acerto_composicao': ['acerto_composicao', 'Acerto lido da composição', 'o adaptador não leu o evento "acerto" (campo em) da composição'],
  'godot.acerto_regra': ['acerto_regra', 'Acerto da composição × regra do jogo', 'a composição e AnimationRules.ImpactFraction discordam: decidir qual vale (Diretor) antes de mexer'],
  'godot.sorteio': ['sorteio', 'Sorteio mulberry32 (semente 1)', 'conferir a aritmética de 32 bits sem sinal (imul, >>>) no Godot'],
  'godot.eixo_lamina': ['eixo_lamina', 'Eixo da lâmina (BladeAxis)', 'outra malha de arma, ou outra regra de eixo mais comprido'],
  'godot.quadros': ['quadros', 'Quadros do pedido no medido', 'o roteiro do Godot não mediu todos os quadros do pedido'],
  'godot.ancora': ['ancora', 'Âncora (m do jogo)', 'conferir os eixos (+X frente, +Z direita), a escala 1,8 e a pegada da arma'],
  'godot.tela': ['tela', 'Âncora projetada na tela', 'conferir a câmera do pedido (fov vertical, KEEP_HEIGHT, 1600 × 900, cima +Y)'],
  'godot.fita_amostras': ['fita_amostras', 'Amostras da fita', 'a grade de instantes() (passo 1/120, as duas pontas, 1e-9) ou a janela da trilha'],
  'godot.fita_ponto': ['fita_ponto', 'Base e ponta das amostras da fita', 'conferir as âncoras da trilha (de, ate) e a pose no instante da amostra'],
  'godot.fita_s': ['fita_s', 'Instante das amostras da fita', 'a grade de instantes() ou a persistência lida'],
  'godot.fita_alfa': ['fita_alfa', 'Alfa das amostras da fita', 'alfa = vida², vida = 1 − (t − s)/persistência (s do clipe, a 1×)'],
  'godot.rajada_instante': ['rajada_instante', 'Instante do disparo', 'acerto × duração + atraso_s (ou em × duração)'],
  'godot.rajada_ponto': ['rajada_ponto', 'Ponto do disparo', 'contato: o ponto do cilindro do alvo mais perto da lâmina de "desde" à ponta'],
  'godot.rajada_direcao': ['rajada_direcao', 'Direção do disparo', 'normal_do_alvo, contra_a_lamina, para_cima ou o vetor normalizado'],
  'godot.particulas_vivas': ['particulas_vivas', 'Partículas vivas', 'viva se 0 ≤ idade ≤ vida (s do clipe, a 1×)'],
  'godot.particula_posicao': ['particula_posicao', 'Posição das partículas (além do erro do ponto)', 'a ordem dos 4 sorteios, a base do cone (ref, u, w) ou a gravidade'],
  'godot.particula_tamanho': ['particula_tamanho', 'Tamanho das partículas', 'tam₀ × (1 + (tamanho_fim − 1) × idade/vida), diâmetro em m'],
  // F2-E2: só aparecem quando o esperado traz "claroes" (composição com clarão ligado)
  'godot.clarao_instante': ['clarao_instante', 'Instante do clarão', 'acerto × duração + atraso_s (ou em × duração), em s do clipe'],
  'godot.clarao_ponto': ['clarao_ponto', 'Ponto do clarão', 'a âncora no instante do disparo; depois a luz fica parada no mundo (não segue o herói); com luz no quadro, a pior entre a conta do adaptador e a posição do OmniLight3D'],
  'godot.clarao_aceso': ['clarao_aceso', 'Clarão aceso ou apagado', 'aceso se 0 ≤ idade ≤ t da última chave, com idade = (s − disparo) ÷ velocidade do golpe (s reais)'],
  'godot.clarao_energia': ['clarao_energia', 'Energia da luz do clarão', 'a curva na idade real (trecho linear ou sai_cubica: 1 − (1 − x)·(1 − x)·(1 − x)) quando aceso; 0 quando apagado; com luz no quadro, a pior entre a conta do adaptador (double) e a energia do OmniLight3D (float32)'],
  'godot.nos_no_fim': ['nos_no_fim', 'Nós de efeito depois do fim', 'o adaptador não libera os nós que criou (as luzes dos clarões contam)'],
  'godot.chaves_retiradas': ['chaves_retiradas', 'Chaves do clipe que faltam no Godot (total)', SUGESTAO_CHAVES],
  'godot.chaves_do_osso': ['chaves_do_osso', 'Chaves que faltam no Godot, por osso', SUGESTAO_CHAVES],
};
/** As métricas de posição que dependem da pose do braço: a sugestão aponta a chave retirada mais perto (se houver). */
const DA_POSE = new Set(['godot.ancora', 'godot.tela', 'godot.fita_amostras', 'godot.fita_ponto', 'godot.fita_s', 'godot.fita_alfa', 'godot.rajada_instante', 'godot.rajada_ponto', 'godot.rajada_direcao', 'godot.particulas_vivas', 'godot.particula_posicao', 'godot.clarao_ponto']);

/**
 * O medido é da MESMA geração do esperado? Composição (nome, revisão, sha256 dos bytes) e clipe. null ou o texto do erro.
 */
export function confereMesmaGeracao(esp, med) {
  if (typeof esp.composicao_sha256 !== 'string') return 'esperado.json sem composicao_sha256 (gerado antes da correção): gere de novo com godot-pedido e rode o Godot de novo';
  const campos = [['composicao', esp.composicao, med.composicao], ['composicao_revisao', esp.composicao_revisao, med.composicao_revisao],
    ['composicao_sha256', esp.composicao_sha256, med.composicao_sha256], ['clipe.nome', esp.clipe?.nome, med.clipe?.nome]];
  for (const [c, e, m] of campos) if (e !== m) return `o medido é de outra geração: ${c} ${JSON.stringify(m ?? null)} no medido, ${JSON.stringify(e ?? null)} no esperado (rode o Godot de novo com este pedido)`;
  return null;
}

/** Confere formato e versão de um arquivo lido: null ou o texto do erro. */
export function confereArquivo(d, formato, nome) {
  if (!d || typeof d !== 'object' || Array.isArray(d)) return `${nome}: não é um objeto JSON`;
  if (d.formato !== formato) return `${nome}: formato "${d.formato}" (esperado "${formato}")`;
  if (d.versao !== VERSAO_CONTRATO) return `${nome}: versão ${JSON.stringify(d.versao)} desconhecida (esta bancada lê a ${VERSAO_CONTRATO})`;
  if (d.ok === false) return `${nome}: o outro lado devolveu erro: ${d.erro || '(sem texto)'}`;
  if (d.ok !== true) return `${nome}: falta "ok": true`;
  if (!Array.isArray(d.quadros)) return `${nome}: falta a lista "quadros"`;
  return null;
}
export const confereEsperado = (d) => confereArquivo(d, FORMATO_ESPERADO, 'esperado.json');
export const confereMedido = (d) => confereArquivo(d, FORMATO_MEDIDO, 'medido.json');

/** Confere as tolerâncias: null ou o texto do erro. Toda métrica precisa da sua tolerância. */
export function confereTolerancias(t) {
  if (!t || t.formato !== FORMATO_TOLERANCIAS) return `tolerâncias: formato "${t?.formato}" (esperado "${FORMATO_TOLERANCIAS}")`;
  if (t.versao !== VERSAO_TOLERANCIAS) return `tolerâncias: versão ${JSON.stringify(t.versao)} desconhecida`;
  for (const [, [chave]] of Object.entries(METRICAS_GODOT)) {
    const x = t.tolerancias?.[chave];
    if (!x || typeof x.valor !== 'number' || !Number.isFinite(x.valor) || x.valor < 0) return `tolerâncias: "${chave}" sem valor (número ≥ 0)`;
    if (!CLASSES.includes(x.classe)) return `tolerâncias: "${chave}" com classe "${x.classe}" (${CLASSES.join(' ou ')})`;
    if (typeof x.origem !== 'string' || !x.origem) return `tolerâncias: "${chave}" sem origem`;
  }
  return null;
}

const ehNum = (x) => typeof x === 'number' && Number.isFinite(x);
const ehV3 = (v) => Array.isArray(v) && v.length >= 3 && ehNum(v[0]) && ehNum(v[1]) && ehNum(v[2]);
const dist = (a, b) => (ehV3(a) && ehV3(b) ? Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]) : null);
const dif = (a, b) => (ehNum(a) && ehNum(b) ? Math.abs(a - b) : null);
const angulo = (a, b) => {
  if (!ehV3(a) || !ehV3(b)) return null;
  const la = Math.hypot(a[0], a[1], a[2]), lb = Math.hypot(b[0], b[1], b[2]);
  if (!(la > 0 && lb > 0)) return null;
  const c = (a[0] * b[0] + a[1] * b[1] + a[2] * b[2]) / (la * lb);
  return (Math.acos(Math.max(-1, Math.min(1, c))) * 180) / Math.PI;
};

/**
 * Compara. esp, med: os corpos já conferidos (confereEsperado/confereMedido); tol: as tolerâncias conferidas.
 * Devolve { registros, contagem, texto_contagem }.
 */
export function comparar(esp, med, tol, extra = {}) {
  const T = tol.tolerancias, acc = new Map(), naoComp = new Map();
  /** trilha com erro dos dois lados: não some, vira "não comparado" (uma vez por id) */
  const naoComparado = (metrica, id, ee, em) => { const k = metrica + '|' + id; if (!naoComp.has(k)) naoComp.set(k, { metrica, id, erro_esperado: ee, erro_medido: em }); };
  /** guarda o pior valor de (métrica, id); valor null = faltou no medido (conta como fora) */
  const pior = (metrica, id, valor, evid = {}) => {
    const k = metrica + '|' + (id ?? '');
    let a = acc.get(k);
    if (!a) { a = { metrica, id, valor: undefined, evidencia: null, faltas: [] }; acc.set(k, a); }
    if (valor === null) { a.faltas.push(evid); return; }
    if (a.valor === undefined || valor > a.valor) { a.valor = valor; a.evidencia = evid; }
  };
  const dur = esp.clipe?.duracao_s;
  // clipe
  pior('godot.duracao', null, dif(med.clipe?.duracao_s, dur), { campo: 'clipe.duracao_s', medido: med.clipe?.duracao_s ?? null, esperado: dur });
  const ac = esp.clipe?.acerto_fracao;
  if (ehNum(ac)) {
    const d1 = dif(med.clipe?.acerto_fracao, ac), d2 = dif(med.clipe?.acerto_regra, ac);
    pior('godot.acerto_composicao', null, d1 === null ? null : d1 * dur, { campo: 'clipe.acerto_fracao', medido: med.clipe?.acerto_fracao ?? null, esperado: ac });
    pior('godot.acerto_regra', null, d2 === null ? null : d2 * dur, { campo: 'clipe.acerto_regra', medido: med.clipe?.acerto_regra ?? null, esperado: ac });
  }
  // sorteio: valor × 2^32 inteiro igual
  const sE = esp.sorteio_semente_1 || [], sM = Array.isArray(med.sorteio_semente_1) ? med.sorteio_semente_1 : null;
  if (!sM) pior('godot.sorteio', null, null, { campo: 'sorteio_semente_1' });
  else {
    let n = Math.abs(sE.length - sM.length);
    for (let i = 0; i < Math.min(sE.length, sM.length); i++) if (!ehNum(sM[i]) || Math.round(sE[i] * 4294967296) !== Math.round(sM[i] * 4294967296)) n++;
    pior('godot.sorteio', null, n, { campo: 'sorteio_semente_1', medido: sM, esperado: sE });
  }
  // eixos da lâmina
  for (const lado of ['direita', 'esquerda']) {
    const e = esp.eixos?.[lado], m = med.eixos?.[lado];
    if (!e && !m) continue;
    if (!e || !m) { pior('godot.eixo_lamina', lado, null, { lado, campo: `eixos.${lado}`, nota: e ? 'faltou no medido' : 'o medido tem eixo e o esperado não' }); continue; }
    const d = [dist(e.base, m.base), dist(e.ponta, m.ponta)];
    pior('godot.eixo_lamina', lado, d.includes(null) ? null : Math.max(...d), { lado, campo: `eixos.${lado}` });
  }
  // quadros
  const porK = new Map((med.quadros || []).filter((q) => q && Number.isInteger(q.k)).map((q) => [q.k, q]));
  let faltando = 0;
  for (const qe of esp.quadros) {
    const qm = porK.get(qe.k);
    if (!qm) { faltando++; continue; }
    const ev = (extra) => ({ quadro: qe.k, s: qe.s, ...extra });
    for (const [id, pe] of Object.entries(qe.ancoras || {})) {
      const pm = qm.ancoras?.[id];
      if (pe === null && (pm === null || pm === undefined)) continue;
      pior('godot.ancora', id, pe === null || pm === null ? null : dist(pe, pm), ev({ ancora: id }));
    }
    for (const [id, te] of Object.entries(qe.tela || {})) {
      const tm = qm.tela?.[id];
      if (te === null && (tm === null || tm === undefined)) continue;
      const d = Array.isArray(te) && Array.isArray(tm) && ehNum(tm[0]) && ehNum(tm[1]) ? Math.hypot(te[0] - tm[0], te[1] - tm[1]) : null;
      pior('godot.tela', id, d, ev({ ancora: id, medido: tm ?? null, esperado: te }));
    }
    for (const [id, fe] of Object.entries(qe.fitas || {})) {
      const fm = qm.fitas?.[id];
      if (!Array.isArray(fe)) { if (fm?.erro) naoComparado('godot.fita_amostras', id, fe?.erro ?? null, fm.erro); else pior('godot.fita_amostras', id, null, ev({ trilha: id, nota: `o esperado tem erro: ${fe?.erro}` })); continue; }
      if (!Array.isArray(fm)) { pior('godot.fita_amostras', id, null, ev({ trilha: id, nota: fm?.erro ? `o Godot deu erro: ${fm.erro}` : 'faltou no medido' })); continue; }
      pior('godot.fita_amostras', id, Math.abs(fe.length - fm.length), ev({ trilha: id, medido: fm.length, esperado: fe.length }));
      for (let i = 0; i < Math.min(fe.length, fm.length); i++) {
        const a = fe[i], b = fm[i] || {}, am = { trilha: id, amostra: i, s_amostra: a.s };
        const db = dist(a.base, b.base), dpt = dist(a.ponta, b.ponta);
        if (db === null || dpt === null) pior('godot.fita_ponto', id, null, ev({ ...am, faltou_campo: db === null && dpt === null ? 'base e ponta' : db === null ? 'base' : 'ponta', medido: { base: b.base ?? null, ponta: b.ponta ?? null } }));
        else pior('godot.fita_ponto', id, Math.max(db, dpt), ev(am));
        const ds = dif(b.s, a.s), da = dif(b.alfa, a.alfa);
        pior('godot.fita_s', id, ds, ev(ds === null ? { ...am, faltou_campo: 's', medido: b.s ?? null } : am));
        pior('godot.fita_alfa', id, da, ev(da === null ? { ...am, faltou_campo: 'alfa', medido: b.alfa ?? null } : am));
      }
    }
    for (const [id, re] of Object.entries(qe.rajadas || {})) {
      const rm = qm.rajadas?.[id];
      if (re?.erro) { if (rm?.erro) naoComparado('godot.rajada_instante', id, re.erro, rm.erro); else pior('godot.rajada_instante', id, null, ev({ trilha: id, nota: `o esperado não dispara (${re.erro}); o medido sim` })); continue; }
      if (!rm || rm.erro) { pior('godot.rajada_instante', id, null, ev({ trilha: id, nota: rm?.erro ? `o Godot deu erro: ${rm.erro}` : 'faltou no medido' })); continue; }
      const rj = { trilha: id, disparo_s: re.disparo_s };
      pior('godot.rajada_instante', id, dif(rm.disparo_s, re.disparo_s), ev(rj));
      const erroPonto = dist(re.p, rm.p);
      pior('godot.rajada_ponto', id, erroPonto, ev(rj));
      pior('godot.rajada_direcao', id, angulo(re.dir, rm.dir), ev(rj));
      const pm = Array.isArray(rm.particulas) ? rm.particulas : null;
      pior('godot.particulas_vivas', id, pm && ehNum(rm.vivas) ? Math.max(Math.abs(re.vivas - rm.vivas), Math.abs(re.particulas.length - pm.length)) : null, ev({ ...rj, medido: rm.vivas ?? null, esperado: re.vivas }));
      if (!pm) continue;
      for (let i = 0; i < Math.min(re.particulas.length, pm.length); i++) {
        const a = re.particulas[i], b = pm[i];
        const d = Array.isArray(b) ? dist(a, b) : null;
        pior('godot.particula_posicao', id, d === null || erroPonto === null ? null : Math.max(0, d - erroPonto), ev({ ...rj, particula: i, distancia_m: d, erro_do_ponto_m: erroPonto }));
        pior('godot.particula_tamanho', id, Array.isArray(b) ? dif(b[3], a[3]) : null, ev({ ...rj, particula: i }));
      }
    }
    // F2-E2: os clarões (só quando o esperado os traz); aceso é igualdade exata, o resto distância
    for (const [id, ce] of Object.entries(qe.claroes || {})) {
      const cm = qm.claroes?.[id];
      if (ce?.erro) { if (cm?.erro) naoComparado('godot.clarao_instante', id, ce.erro, cm.erro); else pior('godot.clarao_instante', id, null, ev({ trilha: id, nota: `o esperado não acende (${ce.erro}); o medido sim` })); continue; }
      if (!cm || cm.erro) { pior('godot.clarao_instante', id, null, ev({ trilha: id, nota: cm?.erro ? `o Godot deu erro: ${cm.erro}` : 'faltou no medido' })); continue; }
      const cl = { trilha: id, disparo_s: ce.disparo_s };
      pior('godot.clarao_instante', id, dif(cm.disparo_s, ce.disparo_s), ev(cl));
      // "energia" e "p" do medido são a conta do adaptador (double); "luz" é o que o OmniLight3D tem de fato (float32).
      // Com luz no quadro, vale a pior das duas diferenças. Sem luz: só a conta, e se a rodada tem luz (claroes_com_luz)
      // e o clarão devia estar aceso, a luz que falta conta como falta.
      const luz = cm.luz && typeof cm.luz === 'object' ? cm.luz : null;
      const faltaLuz = !luz && med.claroes_com_luz === true && ce.aceso === true;
      const maior = (a, b) => (a === null || b === null ? null : Math.max(a, b));
      pior('godot.clarao_ponto', id, luz ? maior(dist(ce.p, cm.p), dist(ce.p, luz.p)) : dist(ce.p, cm.p), ev({ ...cl, ...(luz ? { ponto_da_luz: luz.p ?? null } : {}) }));
      pior('godot.clarao_aceso', id, typeof cm.aceso === 'boolean' ? (cm.aceso === ce.aceso ? 0 : 1) : null, ev({ ...cl, medido: cm.aceso ?? null, esperado: ce.aceso }));
      pior('godot.clarao_energia', id, faltaLuz ? null : luz ? maior(dif(cm.energia, ce.energia), dif(luz.energia, ce.energia)) : dif(cm.energia, ce.energia),
        ev({ ...cl, medido: cm.energia ?? null, esperado: ce.energia, energia_da_luz: luz ? luz.energia ?? null : null,
          ...(faltaLuz ? { nota: 'a rodada tem luz (claroes_com_luz), mas neste quadro o clarão devia estar aceso e não há luz no medido' }
            : !luz && ce.aceso ? { nota: 'sem luz neste quadro (qualidade sem luz, ou medido sem o campo "luz"): só a conta foi comparada' } : {}) }));
    }
  }
  const kRuins = (med.quadros || []).filter((q) => !(q && Number.isInteger(q.k))).map((q) => (q && 'k' in q ? q.k : null));
  pior('godot.quadros', null, faltando, { pedidos: esp.quadros.map((q) => q.k), medidos: [...porK.keys()], ...(kRuins.length ? { k_invalidos: kRuins, nota: `quadro com k que não é inteiro: ${JSON.stringify(kRuins)}` } : {}) });
  pior('godot.nos_no_fim', null, ehNum(med.nos_de_efeito_no_fim) ? Math.abs(med.nos_de_efeito_no_fim - 0) : null, { campo: 'nos_de_efeito_no_fim', medido: med.nos_de_efeito_no_fim ?? null });

  // chaves do clipe importado (chaves.json): fatos por osso; sem o arquivo, "não comparado"
  const ch = extra.chaves || null;
  let textosChaves = new Map();
  if (ch?.cmp) for (const r of registrosDasChaves(ch.cmp, ch.godot)) {
    if (r.medida) { textosChaves.set(r.metrica, r); continue; }
    pior(r.metrica, r.id, r.valor, r.evidencia);
    textosChaves.set(r.metrica + '|' + (r.id ?? ''), r.texto);
  }
  const lados = esp.lados || {};
  const ladoDe = (a) => (a.metrica === 'godot.ancora' || a.metrica === 'godot.tela' ? lados.ancoras?.[a.id] : lados.trilhas?.[a.id]) ?? null;
  const tempoDe = (e) => e?.s_amostra ?? e?.disparo_s ?? e?.s ?? null;

  const registros = [];
  for (const a of acc.values()) {
    const [chave, nome, sugestao] = METRICAS_GODOT[a.metrica];
    const t = T[chave], falta = a.faltas.length > 0;
    const dentro = !falta && a.valor !== undefined && a.valor <= t.valor + 1e-12;
    // com falta, a evidência é a PRIMEIRA falta (qual amostra/campo), não o maior dos outros pontos
    const evidencia = falta
      ? { ...a.faltas[0], faltou: a.faltas.length, ...(a.valor !== undefined ? { pior_dos_outros: a.valor, pior_dos_outros_em: a.evidencia } : {}), ...(a.id ? { id: a.id } : {}) }
      : { ...(a.evidencia || {}), ...(a.id ? { id: a.id } : {}) };
    let sug = dentro ? null : (falta ? 'faltou no medido (ou um lado deu erro): ' : '') + sugestao;
    if (!dentro && ch?.cmp && DA_POSE.has(a.metrica)) {
      const c = chaveMaisPerto(ch.cmp, ladoDe(a), tempoDe(evidencia));
      if (c) { sug += ' ' + textoDaChave(c); evidencia.chave_retirada_mais_perto = c; }
    }
    const texto = textosChaves.get(a.metrica + '|' + (a.id ?? ''));
    registros.push({
      metrica: a.metrica, nome, id: a.id, valor: a.valor === undefined ? null : a.valor, unidade: t.unidade,
      esperado: { valor: 0 }, tolerancia: t.valor, classe: t.classe,
      gravidade: dentro ? 0 : t.classe === 'erro objetivo' ? 2 : 1, estado: dentro ? 'dentro' : 'fora',
      ...(texto ? { texto } : {}), evidencia, sugestao: sug, origem: t.origem,
    });
  }
  const ausentes = textosChaves.get('godot.trilhas_ausentes');
  if (ausentes) registros.push({ metrica: 'godot.trilhas_ausentes', nome: 'Trilhas do .glb que não existem no clipe importado', id: null, valor: ausentes.valor, unidade: 'trilhas',
    esperado: null, tolerancia: null, classe: 'medida', gravidade: null, estado: 'sem referência', texto: ausentes.texto, evidencia: ausentes.evidencia, sugestao: null, origem: 'medida' });
  const NC = (metrica, nome, id, evidencia, sugestao) => registros.push({ metrica, nome, id, valor: null, unidade: '', esperado: null, tolerancia: null,
    classe: 'aviso técnico', gravidade: null, estado: 'não comparado', evidencia, sugestao, origem: 'contrato' });
  for (const n of naoComp.values()) NC(n.metrica, `Não comparado: ${METRICAS_GODOT[n.metrica][1]} (erro nos dois lados)`, n.id,
    { trilha: n.id, erro_esperado: n.erro_esperado, erro_medido: n.erro_medido }, 'os dois lados não calcularam esta trilha: corrigir a composição (a bancada e o Godot dizem o mesmo erro?)');
  if (!ch?.cmp) NC('godot.chaves', 'Não comparado: chaves do clipe importado', null, { nota: ch?.nota || 'não há chaves.json na pasta' },
    'rode Tools/Efeitos/chaves_do_clipe.gd (godot --headless --path <projeto> --script Tools/Efeitos/chaves_do_clipe.gd -- <clipe> <pasta>/chaves.json)');
  registros.push({
    metrica: 'artistico.godot', nome: 'Aparência no jogo (luz, mistura, brilho, tamanho na tela)', id: null, valor: null, unidade: '',
    esperado: 'veredito do Diretor', tolerancia: null, classe: 'avaliação artística', gravidade: null, estado: 'só o Diretor',
    evidencia: { imagens: 'bancada_q<k>.png e as imagens do medido, lado a lado em comparacao.html' }, sugestao: null, origem: 'Diretor',
  });
  const c = contagem(registros);
  c.nao_comparadas = registros.filter((r) => r.estado === 'não comparado').length;
  c.sem_valor -= c.nao_comparadas;                       // contadas à parte: nunca dentro, nunca "sem valor"
  return { registros, contagem: c, texto_contagem: textoContagem(c).replace(/\. Sem nota agregada\.$/, `, ${c.nao_comparadas} não comparada(s). Sem nota agregada.`) };
}

// ---- texto e página ------------------------------------------------------------------------------------------------------
const num = (x, d = 4) => (x === null || x === undefined ? '–' : typeof x === 'number' ? x.toFixed(d).replace('.', ',') : String(x));
const onde = (r) => {
  const e = r.evidencia || {};
  return [e.quadro !== undefined ? `quadro ${e.quadro}` : '', e.amostra !== undefined ? `amostra ${e.amostra}` : '', e.particula !== undefined ? `partícula ${e.particula}` : '',
    e.faltou_campo ? `sem ${e.faltou_campo} no medido` : '', e.faltou ? `faltou em ${e.faltou}` : '', e.quadros_faltando ? `quadros ${e.quadros_faltando.join(', ')}` : '',
    e.erro_esperado !== undefined ? `erro na bancada: ${e.erro_esperado}; no Godot: ${e.erro_medido}` : '', r.texto && !e.quadros_faltando ? r.texto : '', e.nota || ''].filter(Boolean).join(' · ');
};
/** A tabela em Markdown (comparacao.md). */
export function textoDaComparacao(res, info) {
  const lin = [`# Comparação bancada × Godot: ${info.composicao}`, '', `Esperado: ${info.esperado} · medido: ${info.medido} · tolerâncias: perfis/tolerancias_godot.json (versão ${info.versao_tolerancias}, todas "proposta").`, '',
    `**${res.texto_contagem}**`, '', 'Só a 1×, sem mistura de clipes. Teste técnico não é aprovação artística: a aparência é do Diretor.', '',
    '| Estado | Classe | Métrica | Id | Valor | Tolerância | Unidade | Onde | Sugestão |', '|---|---|---|---|---|---|---|---|---|'];
  for (const r of res.registros) lin.push(`| ${r.estado} | ${r.classe} | ${r.nome} | ${r.id ?? ''} | ${num(r.valor, 6)} | ${num(r.tolerancia, 6)} | ${r.unidade} | ${onde(r)} | ${r.sugestao ?? ''} |`);
  return lin.join('\n') + '\n';
}
const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
/**
 * A página (comparacao.html), sem nada de fora: as duas folhas lado a lado (bancada e Godot, um quadro por linha) e a
 * tabela. imagens: [{ k, s, bancada: nome|null, godot: nome|null }] (nomes de arquivo na mesma pasta).
 */
export function paginaDaComparacao(res, info, imagens) {
  const img = (n, quem) => (n ? `<img src="${esc(n)}" alt="${esc(quem)}">` : `<div class="falta">sem imagem (${esc(quem)})</div>`);
  const linhas = res.registros.map((r) => `<tr class="${r.estado === 'dentro' ? 'ok' : r.estado === 'fora' ? 'fora' : r.estado === 'não comparado' ? 'nc' : 'art'}"><td>${esc(r.estado)}</td><td>${esc(r.classe)}</td><td>${esc(r.nome)}</td><td>${esc(r.id ?? '')}</td><td>${esc(num(r.valor, 6))}</td><td>${esc(num(r.tolerancia, 6))}</td><td>${esc(r.unidade)}</td><td>${esc(onde(r))}</td><td>${esc(r.sugestao ?? '')}</td></tr>`).join('\n');
  const quadros = imagens.map((q) => `<tr><th>quadro ${esc(q.k)}<br><small>${esc(num(q.s, 3))} s</small></th><td>${img(q.bancada, 'bancada')}</td><td>${img(q.godot, 'Godot')}</td></tr>`).join('\n');
  return `<!DOCTYPE html>
<html lang="pt-BR"><head><meta charset="utf-8"><title>Comparação bancada × Godot: ${esc(info.composicao)}</title>
<style>
body{font:14px system-ui,sans-serif;background:#121418;color:#ece6d8;margin:16px}
h1{font-size:18px}table{border-collapse:collapse;margin:12px 0}td,th{border:1px solid #3a3f48;padding:4px 6px;vertical-align:top}
.folhas img{width:100%;max-width:760px;display:block}.folhas td{width:48%}.falta{color:#d9a441;padding:24px}
tr.fora td:first-child{color:#ff7a6b;font-weight:600}tr.ok td:first-child{color:#7ef0c8}tr.art td:first-child{color:#d9a441}tr.nc td:first-child{color:#9aa3b0}
</style></head><body>
<h1>Comparação bancada × Godot: ${esc(info.composicao)}</h1>
<p>${esc(res.texto_contagem)}</p>
<p>Só a 1×, sem mistura de clipes. As imagens são da mesma câmera (a do pedido). Teste técnico não é aprovação artística: a aparência é do Diretor.</p>
<table class="folhas"><tr><th></th><th>Bancada</th><th>Godot</th></tr>
${quadros}
</table>
<table><tr><th>Estado</th><th>Classe</th><th>Métrica</th><th>Id</th><th>Valor</th><th>Tolerância</th><th>Unidade</th><th>Onde</th><th>Sugestão</th></tr>
${linhas}
</table></body></html>
`;
}
