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
import { substituto, FATIAS } from './vfx_pecas.js';
import { pecasLigadas, parametrosDa } from './peca.js';
import { claroesLigados } from './clarao.js';
import { materialDaPeca, parametrosDoMaterial } from './composicao.js';
import { canaisDoHex } from './curvas.js';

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
  // F2-E3: só aparecem quando o esperado traz "pecas" (composição com peça ligada). O medido é o que o NÓ tem de fato.
  'godot.peca_visivel': ['peca_visivel', 'Peça visível ou não', 'visível se 0 ≤ u ≤ duracao, com u = (s − disparo) ÷ velocidade do golpe ("real_s") ou (s − disparo) ÷ duração do clipe ("fracao_clipe"); peça que o medido traz e o esperado não tem conta como diferente'],
  'godot.peca_malha_da_arma': ['peca_malha_da_arma', 'A cópia usa a malha da arma', 'a Mesh do nó da cópia tem de ser o mesmo recurso da arma do CompositionRig (e peça do catálogo não pode ser a arma)'],
  'godot.peca_origem': ['peca_origem', 'Origem da peça (M·0)', 'A + [r·cos θ, h, r·sin θ]; na cópia da arma, menos a parte linear × pivô; conferir a âncora e os eixos (+X frente, +Z direita)'],
  'godot.peca_giro': ['peca_giro', 'Orientação da peça', 'R = Ry(−θ) · Ry(ry)·Rx(rx)·Rz(rz) · giro no eixo_do_giro (graus; ordem YXZ da base); na cópia, × a permutação Pc da lâmina'],
  'godot.peca_escala': ['peca_escala', 'Tamanho da peça (comprimento das colunas)', 'a curva de escala; na cópia da arma, × k (a média dos comprimentos das colunas de mão × pegada, em m do jogo)'],
  'godot.peca_ponta': ['peca_ponta', 'Ponta da lâmina da cópia', 'GlobalTransform × a ponta da arma no espaço da malha; conferir o pivô e o eixo da lâmina'],
  'godot.peca_opacidade': ['peca_opacidade', 'Opacidade da peça', 'a curva de opacidade em u (o parâmetro "fade" da instância, ou 1 − Transparency com material "proprio")'],
  'godot.peca_revelar': ['peca_revelar', 'Revelar da peça', 'a curva de revelar em u (o parâmetro "reveal" da instância); sem a curva vale 2'],
  'godot.peca_tint': ['peca_tint', 'Cor da peça (tint)', 'o gradiente em u (por canal, byte ÷ 255) × forca, com alfa 1 (o parâmetro "tint" da instância)'],
  'godot.nos_no_fim': ['nos_no_fim', 'Nós de efeito depois do fim', 'o adaptador não libera os nós que criou (as luzes dos clarões e os nós das peças, inclusive as cópias da arma, contam)'],
  'godot.chaves_retiradas': ['chaves_retiradas', 'Chaves do clipe que faltam no Godot (total)', SUGESTAO_CHAVES],
  'godot.chaves_do_osso': ['chaves_do_osso', 'Chaves que faltam no Godot, por osso', SUGESTAO_CHAVES],
};
/** As métricas de posição que dependem da pose do braço: a sugestão aponta a chave retirada mais perto (se houver). */
const DA_POSE = new Set(['godot.ancora', 'godot.tela', 'godot.fita_amostras', 'godot.fita_ponto', 'godot.fita_s', 'godot.fita_alfa', 'godot.rajada_instante', 'godot.rajada_ponto', 'godot.rajada_direcao', 'godot.particulas_vivas', 'godot.particula_posicao', 'godot.clarao_ponto', 'godot.peca_origem', 'godot.peca_giro', 'godot.peca_ponta']);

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
const ehM3 = (m) => Array.isArray(m) && m.length === 3 && m.every(ehV3);
const norma = (v) => Math.hypot(v[0], v[1], v[2]);
/**
 * O ângulo (graus) entre duas orientações dadas pelas três COLUNAS de cada parte linear: acos((traço(Rb·Rgᵀ) − 1) ÷ 2), com
 * as colunas normalizadas; o traço de Rb·Rgᵀ é a soma dos produtos escalares das colunas de mesmo índice. null se alguma
 * coluna tem comprimento 0 (escala 0: não há orientação para comparar) ou se o medido não tem a forma.
 */
export function giroEntre(colE, colM) {
  if (!ehM3(colE) || !ehM3(colM)) return null;
  let tr = 0;
  for (let k = 0; k < 3; k++) {
    const a = norma(colE[k]), b = norma(colM[k]);
    if (!(a > 0) || !(b > 0)) return null;
    tr += (colE[k][0] * colM[k][0] + colE[k][1] * colM[k][1] + colE[k][2] * colM[k][2]) / (a * b);
  }
  return Math.acos(Math.min(1, Math.max(-1, (tr - 1) / 2))) * 180 / Math.PI;
}
/**
 * A maior diferença RELATIVA de comprimento entre as colunas: max |‖g‖ − ‖b‖| ÷ ‖b‖. Coluna esperada de comprimento 0
 * (escala 0): vale a diferença absoluta (o comprimento medido). null se o medido não tem a forma.
 */
export function escalaEntre(colE, colM) {
  if (!ehM3(colE) || !ehM3(colM)) return null;
  let pior = 0;
  for (let k = 0; k < 3; k++) { const a = norma(colE[k]), b = norma(colM[k]); pior = Math.max(pior, a > 0 ? Math.abs(b - a) / a : b); }
  return pior;
}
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
  // F2-E3: as peças. visivel e malha_da_arma são igualdade; origem, giro, escala, ponta,
  // opacidade, revelar e tint só são comparados nos quadros em que o esperado diz "visível" (fora da vida o nó pode nem
  // existir, e o medido pode trazer só { visivel: false }).
  for (const qe of esp.quadros) {
    const qm = porK.get(qe.k);
    if (!qm) continue;
    const ev = (extra) => ({ quadro: qe.k, s: qe.s, ...extra });
    for (const [id, pe] of Object.entries(qe.pecas || {})) {
      const pm = qm.pecas?.[id];
      if (pe?.erro) { if (pm?.erro) naoComparado('godot.peca_visivel', id, pe.erro, pm.erro); else pior('godot.peca_visivel', id, null, ev({ trilha: id, nota: `o esperado não desenha (${pe.erro}); o medido sim` })); continue; }
      if (!pm || pm.erro) { pior('godot.peca_visivel', id, null, ev({ trilha: id, nota: pm?.erro ? `o Godot deu erro: ${pm.erro}` : 'faltou no medido' })); continue; }
      const pc = { trilha: id };
      pior('godot.peca_visivel', id, typeof pm.visivel === 'boolean' ? (pm.visivel === pe.visivel ? 0 : 1) : null, ev({ ...pc, medido: pm.visivel ?? null, esperado: pe.visivel }));
      if (!pe.visivel) continue;
      // a cópia tem de ser a malha da arma (campo obrigatório no medido); peça do catálogo não pode dizer que é
      const copia = pe.malha_da_arma === true;
      pior('godot.peca_malha_da_arma', id, copia ? (typeof pm.malha_da_arma === 'boolean' ? (pm.malha_da_arma ? 0 : 1) : null) : pm.malha_da_arma === true ? 1 : 0,
        ev({ ...pc, medido: pm.malha_da_arma ?? null, esperado: copia }));
      pior('godot.peca_origem', id, dist(pe.origem, pm.origem), ev({ ...pc, medido: pm.origem ?? null, esperado: pe.origem }));
      const g = giroEntre(pe.colunas, pm.colunas);
      // escala 0 no esperado: não há orientação; o giro não entra neste quadro (a escala entra)
      if (g !== null || !ehM3(pm.colunas)) pior('godot.peca_giro', id, g, ev({ ...pc, medido: pm.colunas ?? null, esperado: pe.colunas }));
      pior('godot.peca_escala', id, escalaEntre(pe.colunas, pm.colunas), ev({ ...pc, medido: pm.colunas ?? null, esperado: pe.colunas }));
      if (pe.ponta) pior('godot.peca_ponta', id, dist(pe.ponta, pm.ponta), ev({ ...pc, medido: pm.ponta ?? null, esperado: pe.ponta }));
      pior('godot.peca_opacidade', id, dif(pm.opacidade, pe.opacidade), ev({ ...pc, medido: pm.opacidade ?? null, esperado: pe.opacidade }));
      if ('revelar' in pe) pior('godot.peca_revelar', id, dif(pm.revelar, pe.revelar), ev({ ...pc, medido: pm.revelar ?? null, esperado: pe.revelar }));
      if (Array.isArray(pe.tint)) {
        const tm = pm.tint, ok = Array.isArray(tm) && tm.length === 4 && tm.every(ehNum);
        pior('godot.peca_tint', id, ok ? Math.max(...pe.tint.map((x, i) => Math.abs(x - tm[i]))) : null, ev({ ...pc, medido: tm ?? null, esperado: pe.tint }));
      }
    }
    // Peça A MAIS: o medido traz uma peça que o esperado não tem naquele quadro (o jogo desenhou o que a composição não
    // pede). Conta como godot.peca_visivel fora (erro objetivo), com o id e o quadro. Vale também para a composição sem
    // peça nenhuma. Uma exceção só: a peça a mais que vem como { erro } (o contrato, seção 5: o lado que não desenha a peça
    // manda { erro }); aí o jogo diz que NÃO a desenhou, o que concorda com o esperado não a ter (a bancada não põe em
    // "pecas" a peça conservada nem a desligada), e ela fica "não comparada", à vista.
    const pecasDoMedido = qm.pecas && typeof qm.pecas === 'object' && !Array.isArray(qm.pecas) ? qm.pecas : {};
    for (const [id, pm] of Object.entries(pecasDoMedido)) {
      if (qe.pecas && Object.hasOwn(qe.pecas, id)) continue;
      if (pm && typeof pm === 'object' && typeof pm.erro === 'string') { naoComparado('godot.peca_visivel', id, 'o esperado não tem esta peça (a bancada não a desenha: conservada no arquivo ou desligada)', pm.erro); continue; }
      pior('godot.peca_visivel', id, 1, ev({ trilha: id, medido: pm?.visivel ?? null, esperado: null, nota: `peça a mais: "${id}" está no medido e não existe no esperado (a composição não pede esta peça)` }));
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

// ==== F2-E4: a comparação entre DOIS LADOS, com o efeito FEITO À MÃO ========================================================
// Três comparações da mesma composição (contrato da F2-E4, seção 5):
//   C1  bancada × composto no Godot            → comparar() acima, sem mudança
//   C2  composto no Godot × feito à mão        → compararLados(ladoComposto, ladoAMao)
//   C3  bancada × feito à mão                  → compararLados(ladoDaBancada, ladoAMao)
// O "lado" é uma forma só para os três: por quadro, cada peça com visível, origem, colunas, ALFA EFETIVO, cor, revelar,
// caixa e vértices da malha e material; cada luz com aceso, energia, alcance, cor e ponto; e a configuração das faíscas.
//   alfa efetivo   o que o shader usa: tint.a × fade. Do lado da composição (bancada ou composto) é alfa da cor × opacidade
//                  (o tint da peça composta tem alfa 1; a sombra traz a cor do material). O jogo feito à mão guarda parte
//                  do alfa na COR (0,8; 0,55; × 0,25 no raio-x); a composição guarda tudo na opacidade (lacuna L9).
// Classes (contrato, seção 5): cada "fora" é AVISO TÉCNICO; o fora explicado por uma lacuna vira MEDIDA SEM REFERÊNCIA
// com o número da lacuna; ERRO OBJETIVO só para mapeamento, quadro faltando ou sha diferente. A regra de qual fora cada
// lacuna explica está escrita em REGRAS_DE_LACUNA, por grandeza e por peça, com a condição que tem de valer NO QUADRO:
// fora que não passa na condição continua aviso técnico (achado). Sem nota agregada.

export const FORMATO_MEDIDO_A_MAO = 'godot-medido-a-mao';
export const VERSAO_MEDIDO_A_MAO = 1;
export const FORMATO_COMPARACAO_A_MAO = 'bancada-comparacao-a-mao';
export const VERSAO_COMPARACAO_A_MAO = 1;

/**
 * O que o formato não descreve (contrato da F2-E4, seção 3; F2-E5, seção 3). medida: como a lacuna aparece nas comparações.
 * F2-E5: a L1 fecha com o formato 1.4 (material_parametros) e só continua lacuna na peça que não traz o campo; a L6 fecha
 * para alcance a partir de 1,45 m (âncoras no alvo); a L12 é nova.
 */
export const LACUNAS = {
  L1: { o_que: 'Parâmetros do material por peça (edge, core e tip do Glow; borda do Dark): fechada pelo formato 1.4 (material_parametros); continua lacuna só na peça que não traz o campo', medida: 'a_mao.peca_material, só na peça cuja composição não traz material_parametros: os parâmetros do material do feito à mão contra os padrões do material' },
  L2: { o_que: 'O filho do raio-x herda a escala do pai (o deslocamento de 0,05 cresce até 0,054); comprimento da malha do raio-x. Fora de 2,0 m o raio-x da lança começa noutro ponto e não encurta (no jogo, a 1,0 m do herói; na composição, 1,00 m antes do alvo): à vista com a chave ligada, sem número aqui (as comparações são a 2,0 m)', medida: 'a_mao.peca_origem e a_mao.peca_malha, só na peça de raio-x (id terminado em _xray)' },
  L3: { o_que: 'Anel com 32 segmentos no jogo e 64 no catálogo', medida: 'a_mao.peca_vertices, só nas peças "anel", e só com os vértices de 32 fatias contra os de 64' },
  L4: { o_que: 'SortingOffset −1 do sulco escuro', medida: null },
  L5: { o_que: 'Faíscas: sorteio da partícula, amortecimento, malha Streak alinhada, rampa de 3 cores', medida: 'a_mao.faiscas_sem_par: amortecimento e malha do feito à mão, que a rajada não tem' },
  L6: { o_que: 'Comprimento da lança, instante do pulso e sulco dependem da distância do alvo: fechada para a lança, o sulco e o pulso com alcance a partir de 1,45 m pelas âncoras no alvo (F2-E5), não para o raio-x da lança (L2); abaixo disso o feito à mão encurta a lança e a composta não', medida: null },
  L7: { o_que: 'O atraso_s do pulso é contado no clipe; no jogo é tempo real (só é igual a 1×)', medida: null },
  L8: { o_que: 'O degrau do revelar (1,05 → 2) em 0,05 s', medida: 'a_mao.peca_revelar, só no quadro que cai dentro do degrau da curva' },
  L9: { o_que: 'O alfa da cor dobrado na opacidade', medida: 'a_mao.peca_fade_cru: o fade e o alfa da cor, cada um do seu lado, quando o produto (alfa efetivo) é igual' },
  L10: { o_que: 'O rastro nasce no Game, não no efeito (fora das comparações com o feito à mão; a prova dele é a da #219)', medida: null },
  // L11: achada na rodada real da F2-E4 (2026-12-11) e acrescentada por decisão da sessão principal
  L11: { o_que: 'Peça sem orientação própria fica nos eixos do mundo e não nos do herói (na Estocada, só o halo, que é esfera: sem efeito visível)', medida: 'a_mao.peca_giro, só nas peças "esfera", quando a orientação do feito à mão é a da raiz do efeito e a do lado da composição é a dos eixos do herói' },
  // L12: contrato da F2-E5, seção 3
  L12: { o_que: 'Alvo em outro nível: o alvo da composição não tem altura de centro; o feito à mão usa o desnível real entre o herói e o alvo', medida: null },
};
/** Por que a lacuna sem "medida" não tem número aqui (vai escrito no relatório, para ninguém ler "medida" onde não há). */
export const LACUNA_SEM_NUMERO = {
  L4: 'o medido feito à mão não traz o SortingOffset (o contrato não o lê)',
  L6: 'as três comparações são de uma distância só (2,0 m)',
  L7: 'as três comparações são a 1×, onde clipe e tempo real coincidem',
  L10: 'o medido feito à mão não lê o rastro',
  L12: 'as três comparações são em chão plano, com o alvo no nível do herói',
};

/** As métricas das comparações com o feito à mão: [chave da tolerância (bloco a_mao), nome, a conta]. */
export const METRICAS_A_MAO = {
  'a_mao.mapeamento': ['mapeamento', 'Mapeamento das peças do feito à mão', 'cada id da composição (peças, luz, faíscas) tem de existir no feito à mão, e nenhum a mais; ok: false no medido conta como mapeamento errado'],
  'a_mao.quadros': ['quadros', 'Quadros do lado da composição no feito à mão', 'cada quadro do lado da composição tem de existir no feito à mão (mesmo k)'],
  'a_mao.sha': ['sha', 'Mesma composição nos dois lados (sha256)', 'composicao_sha256 igual nos dois lados (os bytes do arquivo do pedido)'],
  'a_mao.condicoes': ['condicoes', 'Condições da medida (alvo, velocidade, gráficos)', 'alvo à distância da composição, golpe a 1× e gráficos no Alto: quantas dessas o feito à mão não declara igual'],
  'a_mao.nos_no_fim': ['nos_no_fim', 'Nós do efeito feito à mão depois do fim', 'nos_de_efeito_no_fim do medido feito à mão, que tem de ser 0'],
  'a_mao.peca_visivel': ['peca_visivel', 'Peça visível ou não', '0 se os dois lados dizem o mesmo, 1 se não'],
  'a_mao.peca_origem': ['peca_origem', 'Origem da peça', 'distância entre as origens (m do jogo, eixos da composição), nos quadros em que os dois lados mostram a peça'],
  'a_mao.peca_giro': ['peca_giro', 'Orientação da peça', 'ângulo entre as orientações (colunas normalizadas): acos((traço − 1) ÷ 2)'],
  'a_mao.peca_escala': ['peca_escala', 'Tamanho da peça', 'maior diferença relativa de comprimento entre as colunas'],
  'a_mao.peca_alfa': ['peca_alfa', 'Alfa efetivo da peça', '|alfa da cor × opacidade (lado da composição) − tint.a × fade (feito à mão)|'],
  'a_mao.peca_fade_cru': ['peca_fade_cru', 'Fade e alfa da cor, um a um', 'max(|opacidade − fade|, |alfa da cor de um lado − do outro|): onde o alfa está guardado, não quanto ele vale'],
  'a_mao.peca_cor': ['peca_cor', 'Cor da peça (r, g, b)', 'a maior diferença entre os três canais (0 a 1); na sombra, a cor do material'],
  'a_mao.peca_revelar': ['peca_revelar', 'Revelar da peça', '|revelar de um lado − do outro|'],
  'a_mao.peca_malha': ['peca_malha', 'Caixa da malha', 'a maior diferença entre os 6 números da caixa [canto mínimo, tamanho] no espaço da malha; do lado da bancada é a caixa da malha do catálogo com os parâmetros do arquivo (vfx_pecas.js substituto), com a espessura de 0,00001 m que o Godot dá à caixa de malha plana no eixo em que a do catálogo tem 0; do lado composto, a da malha que o adaptador monta no Godot (malhas_da_composicao)'],
  'a_mao.peca_vertices': ['peca_vertices', 'Vértices da malha', '|vértices de um lado − do outro| (triângulos soltos: 6 por quadrilátero); do lado da bancada, os do substituto do catálogo; do lado composto, os da malha que o adaptador monta'],
  'a_mao.peca_material': ['peca_material', 'Material da peça', '1 se o tipo (brilho, brilho_frente, sombra) é outro; senão a maior diferença entre os parâmetros (edge_soft, core_white, tip_boost) dos dois lados. Lado da bancada: os material_parametros da composição (o que falta, o padrão do material). Lado composto: os do nó que o adaptador montou (material no medido.json); medido sem isso: os padrões do material. Feito à mão: os do nó. Antes da F2-E5 a conta era contra os padrões do material do catálogo'],
  'a_mao.luz_aceso': ['luz_aceso', 'Luz acesa ou apagada', '0 se os dois lados dizem o mesmo, 1 se não; acesa = aceso e energia > 0 (luz com energia 0 não ilumina)'],
  'a_mao.luz_energia': ['luz_energia', 'Energia da luz', '|energia de um lado − do outro|, nos quadros em que os dois lados têm a luz acesa'],
  'a_mao.luz_alcance': ['luz_alcance', 'Alcance da luz', '|alcance de um lado − do outro| (m)'],
  'a_mao.luz_ponto': ['luz_ponto', 'Ponto da luz', 'distância entre os pontos (m do jogo)'],
  'a_mao.luz_cor': ['luz_cor', 'Cor da luz', 'a maior diferença entre os três canais (0 a 1)'],
  'a_mao.faiscas_quantidade': ['faiscas_quantidade', 'Faíscas: quantidade', '|quantidade da rajada − Amount das partículas|'],
  'a_mao.faiscas_vida': ['faiscas_vida', 'Faíscas: vida', '|vida da rajada − Lifetime| (s)'],
  'a_mao.faiscas_direcao': ['faiscas_direcao', 'Faíscas: direção', 'ângulo (graus) entre a direção da rajada e a Direction das partículas, nos eixos da composição'],
  'a_mao.faiscas_abertura': ['faiscas_abertura', 'Faíscas: abertura', '|abertura da rajada − Spread| (graus)'],
  'a_mao.faiscas_velocidade': ['faiscas_velocidade', 'Faíscas: velocidade inicial', 'max(|velocidade_min − InitialVelocityMin|, |velocidade_max − InitialVelocityMax|) (m/s)'],
  'a_mao.faiscas_gravidade': ['faiscas_gravidade', 'Faíscas: gravidade', '|gravidade da rajada − a gravidade para baixo das partículas| (m/s²)'],
  'a_mao.faiscas_sem_par': ['faiscas_sem_par', 'Faíscas: o que a rajada não descreve', 'o amortecimento e a malha das partículas do feito à mão; a rajada da composição não tem campo para eles'],
};
/** As métricas que são erro objetivo quando fora (as únicas três do contrato). */
export const ERROS_OBJETIVOS_A_MAO = ['a_mao.mapeamento', 'a_mao.quadros', 'a_mao.sha'];

/**
 * Os parâmetros do material de cada nome do catálogo, como o adaptador os cria (os padrões das fábricas do jogo):
 * Vfx.Glow(edgeSoft = 0.6, core = 0.6, tipBoost = 0) e Vfx.Dark(color, edgeSoft = 0.5). testes/validar_f2e4.mjs confere
 * contra o texto de Vfx.cs. São os mesmos de composicao.js MATERIAL_PADRAO (borda, miolo, ponta), com os nomes do shader.
 * F2-E5: o formato 1.4 escreve outro valor por peça (material_parametros); estes valem para o que a peça não traz, e para
 * o lado composto quando o medido.json não traz o material lido do nó.
 */
export const MATERIAL_DO_CATALOGO = {
  brilho: { edge_soft: 0.6, core_white: 0.6, tip_boost: 0 },
  brilho_frente: { edge_soft: 0.6, core_white: 0.6, tip_boost: 0 },
  sombra: { edge_soft: 0.5 },
};
/** Duas chaves do revelar a menos disto uma da outra (s) são um DEGRAU escrito como rampa (lacuna L8). */
export const DEGRAU_MAX_S = 1e-5;
/** O passo do arredondamento do comprimento do raio-x da lança no jogo (Vfx.XrayPiece: snapped(…, 0.1)). */
export const PASSO_DO_RAIO_X_M = 0.1;
/** As fatias do anel no efeito feito à mão: Vfx.Ring(…, 32) em WeaponStrikeVfx.cs:138 e :153 (lacuna L3; o catálogo usa as 64 do padrão da fábrica). */
export const FATIAS_DO_ANEL_NO_JOGO = 32;
const VERTICES_POR_FATIA_DO_ANEL = 6;
const EIXOS_DO_HEROI = [[1, 0, 0], [0, 1, 0], [0, 0, 1]];
const SUFIXO_RAIO_X = '_xray';
/**
 * A espessura que o Godot dá à caixa (AABB) de uma malha PLANA: medida na rodada real da F2-E4 (Godot 4.7.2), nas duas
 * malhas, a do efeito feito à mão e a que o adaptador monta (tamanho Y = 9,999999747378752e-06, o float32 de 0,00001).
 * A caixa geométrica do catálogo da bancada tem espessura 0 nesse eixo. Não é lacuna do formato nem diferença do efeito:
 * é como o motor guarda a caixa. Vale só onde a caixa do lado da composição vem do CATÁLOGO (C3, ou C2 sem
 * malhas_da_composicao); entre duas caixas lidas do Godot (C2) nada é ajustado e a tolerância é a mesma.
 */
export const ESPESSURA_DA_CAIXA_PLANA_NO_GODOT_M = Math.fround(1e-5);
/** A caixa do catálogo como o Godot a guarda: cada eixo de tamanho exatamente 0 passa a ter a espessura de cima. */
export function caixaComoNoGodot(caixa) {
  if (!Array.isArray(caixa) || !Array.isArray(caixa[1])) return caixa ?? null;
  return [[...caixa[0]], caixa[1].map((t) => (t === 0 ? ESPESSURA_DA_CAIXA_PLANA_NO_GODOT_M : t))];
}

/** A caixa [canto mínimo, tamanho] e o número de vértices da malha do catálogo (o substituto: os mesmos vértices da fábrica). */
export function caixaDoCatalogo(nome, par) {
  const s = substituto(nome, par);
  if (!s) return null;
  const mn = [Infinity, Infinity, Infinity], mx = [-Infinity, -Infinity, -Infinity];
  for (let i = 0; i < s.p.length; i += 3) for (let k = 0; k < 3; k++) { mn[k] = Math.min(mn[k], s.p[i + k]); mx[k] = Math.max(mx[k], s.p[i + k]); }
  return { caixa: [mn, mx.map((x, k) => x - mn[k])], vertices: s.p.length / 3 };
}
const unit = (v) => { const n = Math.hypot(v[0], v[1], v[2]); return n > 0 ? v.map((x) => x / n) : null; };
/** "res://Shaders/vfx_brilho_frente.gdshader", "vfx_brilho", "brilho" → "brilho_frente", "brilho", "brilho"; outro texto fica como veio. */
export const tipoDoShader = (x) => (typeof x === 'string' ? x.replace(/^.*[\\/]/, '').replace(/\.gdshader$/, '').replace(/^vfx_/, '') : null);

/**
 * O que a COMPOSIÇÃO diz e os arquivos por quadro não trazem: por peça, a malha do catálogo (caixa e vértices), o material
 * e os degraus do revelar; por luz, alcance e cor; por rajada, a configuração. comp: a composição normalizada;
 * relogio: { acerto_s } (acerto × duração do clipe, do esperado.json). Só serve a 1× (as comparações são a 1×).
 */
export function contextoDaComposicao(comp, relogio) {
  const pecas = {}, luzes = {}, faiscas = {};
  for (const t of pecasLigadas(comp)) {
    const cat = 'catalogo' in t.fonte ? t.fonte.catalogo : null, par = cat ? parametrosDa(t) : null, m = cat ? caixaDoCatalogo(cat, par) : null;
    const rv = t.revelar?.valor?.chaves ?? [], degraus = [];
    for (let i = 0; i + 1 < rv.length; i++) if (rv[i + 1][0] - rv[i][0] <= DEGRAU_MAX_S) degraus.push([rv[i][0], rv[i + 1][0]]);
    const q = t.quando;
    // F2-E5: os parâmetros do material que a composição diz (material_parametros; o que falta, o padrão), com os nomes do shader
    const mp = parametrosDoMaterial(t);
    pecas[t.id] = { catalogo: cat, par, material: materialDaPeca(t), material_escrito: 'material_parametros' in t,
      material_parametros: mp ? Object.fromEntries(Object.entries(mp).map(([k, x]) => [NOME_NO_SHADER[k], x])) : null,
      caixa: m?.caixa ?? null, vertices: m?.vertices ?? null, degraus,
      disparo_s: 'em' in q ? null : relogio.acerto_s + (q.atraso_s?.valor ?? 0) };
  }
  for (const t of claroesLigados(comp)) luzes[t.id] = { alcance: t.alcance.valor, cor: canaisDoHex(t.cor.valor) };
  for (const t of comp.trilhas) if (t.bloco === 'rajada' && t.ligado) {
    const d = t.direcao.valor;
    faiscas[t.id] = { quantidade: t.quantidade.valor, vida: t.vida.valor, direcao: Array.isArray(d) ? unit(d) : null, abertura: t.abertura.valor,
      velocidade_min: t.velocidade_min.valor, velocidade_max: t.velocidade_max.valor, gravidade: t.gravidade.valor };
  }
  return { pecas, luzes, faiscas, alvo_m: comp.alvo?.distancia?.valor ?? null, acerto_s: relogio.acerto_s };
}

const rgbDe = (c) => (Array.isArray(c) && c.length >= 3 && c.slice(0, 3).every(ehNum) ? c.slice(0, 3) : null);
/** material_parametros (formato 1.4) → o nome do parâmetro no shader do jogo. */
export const NOME_NO_SHADER = { borda: 'edge_soft', miolo: 'core_white', ponta: 'tip_boost' };
/** De onde pode vir o material de um lado da composição (o campo "de" do material na forma comum). */
export const MATERIAL_DE = {
  no: 'o nó que o adaptador montou no Godot (material no medido.json)',
  composicao: 'os material_parametros da composição (o que falta, o padrão do material)',
  catalogo: 'os padrões do material (o medido.json não traz o material lido do nó)',
};
/**
 * A peça de um lado da composição (bancada ou composto) na forma comum. lado: 'bancada' ou 'composto'. O material
 * (F2-E5): no lado composto, o do NÓ quando o medido traz material: { shader, edge_soft, core_white, tip_boost, cor? }, a
 * forma do medido_a_mao.json; sem isso, os padrões do material (MATERIAL_DO_CATALOGO), e a saída diz. No lado da bancada,
 * os material_parametros da composição. "escrito": a peça da composição traz material_parametros (regra da lacuna L1).
 */
function pecaDaComposicao(p, c, malha = null, lado = 'bancada') {
  if (!p || typeof p !== 'object') return null;
  if (typeof p.erro === 'string') return { erro: p.erro };
  const ac = Array.isArray(p.tint) && ehNum(p.tint[3]) ? p.tint[3] : 1, escrito = c?.material_escrito === true;
  const doNo = lado === 'composto' && p.material && typeof p.material === 'object' ? p.material : null;
  const tipo = doNo ? tipoDoShader(doNo.shader) : typeof p.material === 'string' ? p.material : c?.material ?? null;
  const material = doNo ? { tipo, edge_soft: doNo.edge_soft ?? null, core_white: doNo.core_white ?? null, tip_boost: doNo.tip_boost ?? null, de: 'no', escrito }
    : !tipo ? null
      : lado === 'composto' ? { tipo, ...(MATERIAL_DO_CATALOGO[tipo] ?? {}), de: 'catalogo', escrito }
        : { tipo, ...(c?.material_parametros ?? MATERIAL_DO_CATALOGO[tipo] ?? {}), de: 'composicao', escrito };
  return { visivel: p.visivel, origem: p.origem ?? null, colunas: p.colunas ?? null, fade: p.opacidade ?? null, alfa_da_cor: ac,
    alfa: ehNum(p.opacidade) ? ac * p.opacidade : null, rgb: rgbDe(p.tint), revelar: p.revelar ?? null,
    caixa: malha ? malha.aabb ?? null : caixaComoNoGodot(c?.caixa), vertices: malha ? malha.vertices ?? null : c?.vertices ?? null, malha_de: malha ? 'godot' : 'catalogo',
    material };
}
/**
 * De onde veio o material de cada peça de um lado da composição: { no: [ids], composicao: [ids], catalogo: [ids] } (uma
 * peça entra em mais de uma lista se mudou de um quadro para outro). Só os quadros em que a peça está visível contam (o
 * medido não traz o material da peça escondida, e o material só é comparado onde os dois lados a mostram). Vai escrito
 * na saída do comparar-a-mao.
 */
export function materialDoLado(lado) {
  const out = { no: new Set(), composicao: new Set(), catalogo: new Set() };
  for (const q of lado.quadros) for (const [id, p] of Object.entries(q.pecas || {})) if (p?.visivel === true && p.material?.de in out) out[p.material.de].add(id);
  return Object.fromEntries(Object.entries(out).map(([k, s]) => [k, [...s].sort()]));
}
/** O lado da BANCADA: o esperado.json mais o contexto da composição. */
export function ladoDaBancada(esp, ctx) {
  return { nome: 'bancada', da_composicao: true, sha: esp.composicao_sha256 ?? null, velocidade: esp.velocidade_do_golpe ?? 1,
    quadros: esp.quadros.map((q) => ({ k: q.k, s: q.s,
      pecas: Object.fromEntries(Object.entries(q.pecas || {}).map(([id, p]) => [id, pecaDaComposicao(p, ctx.pecas[id])])),
      luzes: Object.fromEntries(Object.entries(q.claroes || {}).map(([id, c]) => [id, c?.erro ? { erro: c.erro }
        : { aceso: c.aceso, energia: c.energia, alcance: ctx.luzes[id]?.alcance ?? null, cor: ctx.luzes[id]?.cor ?? null, ponto: c.p ?? null }])),
      direcoes: Object.fromEntries(Object.entries(q.rajadas || {}).filter(([, r]) => r && !r.erro).map(([id, r]) => [id, r.dir])) })),
    faiscas: ctx.faiscas };
}
/**
 * O lado COMPOSTO NO GODOT: o medido.json (o que o nó e a luz têm de fato) mais o contexto da composição. O medido.json do
 * modo composto não traz a caixa da malha; malhas: { id: { aabb: [canto mínimo, tamanho], vertices } } é a malha que o
 * ADAPTADOR monta para cada peça da composição (vem no medido_a_mao.json, em "malhas_da_composicao"). Sem ela, vale a do
 * catálogo (o substituto da bancada), como no lado da bancada.
 */
export function ladoComposto(med, ctx, malhas = null) {
  const malhaDe = (id) => (malhas && malhas[id] && typeof malhas[id] === 'object' && Array.isArray(malhas[id].aabb) ? malhas[id] : null);
  return { nome: 'composto no Godot', da_composicao: true, sha: med.composicao_sha256 ?? null, velocidade: med.velocidade_do_golpe ?? 1,
    quadros: (med.quadros || []).filter((q) => q && Number.isInteger(q.k)).map((q) => ({ k: q.k, s: q.s,
      pecas: Object.fromEntries(Object.entries(q.pecas || {}).map(([id, p]) => [id, pecaDaComposicao(p, ctx.pecas[id], malhaDe(id), 'composto')])),
      luzes: Object.fromEntries(Object.entries(q.claroes || {}).map(([id, c]) => {
        if (!c || c.erro) return [id, { erro: c?.erro ?? 'sem o clarão no medido' }];
        const luz = c.luz && typeof c.luz === 'object' ? c.luz : null;
        return [id, { aceso: c.aceso, energia: luz && ehNum(luz.energia) ? luz.energia : c.energia, alcance: luz && ehNum(luz.alcance) ? luz.alcance : ctx.luzes[id]?.alcance ?? null,
          cor: rgbDe(luz?.cor) ?? ctx.luzes[id]?.cor ?? null, ponto: luz?.p ?? c.p ?? null }];
      })),
      direcoes: Object.fromEntries(Object.entries(q.rajadas || {}).filter(([, r]) => r && !r.erro).map(([id, r]) => [id, r.dir])) })),
    faiscas: ctx.faiscas };
}
/**
 * O lado FEITO À MÃO: o medido_a_mao.json (contrato da F2-E4, seção 4). alfa efetivo = alfa_efetivo do arquivo; sem ele,
 * tint.a × fade (na sombra, sem tint de instância, o alfa e a cor são os de material.cor). Gravidade: número (m/s² para
 * baixo, como na composição) ou o vetor do Godot [x, y, z] (para baixo = −y).
 */
export function ladoAMao(mao) {
  const peca = (p) => {
    if (!p || typeof p !== 'object') return null;
    if (typeof p.erro === 'string') return { erro: p.erro };
    const m = p.material && typeof p.material === 'object' ? p.material : null, cor = Array.isArray(p.tint) ? p.tint : Array.isArray(m?.cor) ? m.cor : null;
    const ac = cor && ehNum(cor[3]) ? cor[3] : cor ? 1 : null;
    return { visivel: p.visivel, origem: p.origem ?? null, colunas: p.colunas ?? null, fade: p.fade ?? null, alfa_da_cor: ac,
      alfa: ehNum(p.alfa_efetivo) ? p.alfa_efetivo : ehNum(ac) && ehNum(p.fade) ? ac * p.fade : null, rgb: rgbDe(cor), revelar: p.revelar ?? null,
      caixa: Array.isArray(p.malha?.aabb) ? p.malha.aabb : null, vertices: p.malha?.vertices ?? null,
      material: m ? { tipo: tipoDoShader(m.shader), edge_soft: m.edge_soft ?? null, core_white: m.core_white ?? null, tip_boost: m.tip_boost ?? null } : null };
  };
  const f = mao.faiscas && typeof mao.faiscas === 'object' ? mao.faiscas : null, g = f?.gravidade;
  return { nome: 'feito à mão no Godot', da_composicao: false, sha: mao.composicao_sha256 ?? null, velocidade: mao.velocidade_do_golpe ?? null,
    quadros: (mao.quadros || []).filter((q) => q && Number.isInteger(q.k)).map((q) => ({ k: q.k, s: q.s, t_real: q.t_real ?? null,
      pecas: Object.fromEntries(Object.entries(q.pecas || {}).map(([id, p]) => [id, peca(p)])),
      luzes: Object.fromEntries(Object.entries(q.claroes || {}).map(([id, c]) => [id, c && !c.erro
        ? { aceso: c.aceso, energia: c.energia ?? null, alcance: c.alcance ?? null, cor: rgbDe(c.cor), ponto: c.ponto ?? c.p ?? null } : { erro: c?.erro ?? 'sem a luz no medido' }])),
      direcoes: {} })),
    faiscas_a_mao: f ? { quantidade: f.quantidade ?? null, vida: f.vida ?? null, direcao: ehV3(f.direcao) ? unit(f.direcao) : null, abertura: f.abertura ?? null,
      velocidade_min: f.vel_min ?? null, velocidade_max: f.vel_max ?? null, gravidade: ehNum(g) ? g : ehV3(g) ? -g[1] : null,
      amortecimento: f.amortecimento ?? null, malha: f.malha ?? null } : null,
    ok: mao.ok === true, erro: mao.erro ?? null, posicoes: mao.posicoes ?? null, declarado: { alcance_m: mao.alcance_m ?? null, velocidade_do_golpe: mao.velocidade_do_golpe ?? null, qualidade: mao.qualidade ?? null, estilo: mao.estilo ?? null },
    nos_de_efeito_no_fim: mao.nos_de_efeito_no_fim ?? null,
    // a orientação da raiz do efeito nos eixos da composição (efeito.colunas): a raiz não gira, são os eixos do MUNDO (lacuna L11)
    raiz_colunas: ehM3(mao.efeito?.colunas) ? mao.efeito.colunas : null };
}

/** Confere o medido_a_mao.json: null ou o texto do erro. ok: false é aceito (vira o registro de mapeamento). */
export function confereMedidoAMao(d) {
  if (!d || typeof d !== 'object' || Array.isArray(d)) return 'medido_a_mao.json: não é um objeto JSON';
  if (d.formato !== FORMATO_MEDIDO_A_MAO) return `medido_a_mao.json: formato "${d.formato}" (esperado "${FORMATO_MEDIDO_A_MAO}")`;
  if (d.versao !== VERSAO_MEDIDO_A_MAO) return `medido_a_mao.json: versão ${JSON.stringify(d.versao)} desconhecida (esta bancada lê a ${VERSAO_MEDIDO_A_MAO})`;
  if (typeof d.ok !== 'boolean') return 'medido_a_mao.json: falta "ok": true ou false';
  if (d.ok && !Array.isArray(d.quadros)) return 'medido_a_mao.json: falta a lista "quadros"';
  return null;
}
/** Confere o bloco "a_mao" das tolerâncias: toda métrica com valor, classe, origem "proposta" e motivo. null ou o erro. */
export function confereToleranciasAMao(t) {
  const b = t?.a_mao?.tolerancias;
  if (!b || typeof b !== 'object') return 'tolerâncias: falta o bloco "a_mao" (comparações com o feito à mão)';
  for (const [metrica, [chave]] of Object.entries(METRICAS_A_MAO)) {
    const x = b[chave];
    if (!x || typeof x.valor !== 'number' || !Number.isFinite(x.valor) || x.valor < 0) return `tolerâncias a_mao: "${chave}" sem valor (número ≥ 0)`;
    const classe = ERROS_OBJETIVOS_A_MAO.includes(metrica) ? 'erro objetivo' : 'aviso técnico';
    if (x.classe !== classe) return `tolerâncias a_mao: "${chave}" com classe "${x.classe}" (tem de ser ${classe}: só mapeamento, quadros e sha são erro objetivo)`;
    if (x.origem !== 'proposta') return `tolerâncias a_mao: "${chave}" com origem "${x.origem}" (todas são "proposta")`;
    if (typeof x.motivo !== 'string' || !x.motivo) return `tolerâncias a_mao: "${chave}" sem motivo`;
  }
  return null;
}

const difCaixa = (a, b) => {
  if (!Array.isArray(a) || !Array.isArray(b) || a.length !== 2 || b.length !== 2 || !ehV3(a[0]) || !ehV3(a[1]) || !ehV3(b[0]) || !ehV3(b[1])) return null;
  let m = 0;
  for (let i = 0; i < 2; i++) for (let k = 0; k < 3; k++) m = Math.max(m, Math.abs(a[i][k] - b[i][k]));
  return m;
};
const difRgb = (a, b) => (a && b ? Math.max(Math.abs(a[0] - b[0]), Math.abs(a[1] - b[1]), Math.abs(a[2] - b[2])) : null);

/**
 * QUAL FORA CADA LACUNA EXPLICA: por métrica (grandeza), por peça e com a condição que tem de valer naquele quadro.
 * x: { id, c (contexto da peça), a, b (a peça de cada lado, na forma comum), q (o quadro do lado da composição),
 * paiA, paiB (a peça "pai" de um raio-x: o id sem _xray, de cada lado), tol (as tolerâncias a_mao), valores (as
 * diferenças já medidas neste quadro) }. Devolve true só quando a diferença é a que a lacuna prevê.
 */
export const REGRAS_DE_LACUNA = [
  // F2-E5: a L1 só explica a peça cuja composição NÃO traz material_parametros (o formato 1.4 tem onde escrever os números:
  // com o campo escrito, material diferente é achado, não lacuna)
  { lacuna: 'L1', metrica: 'a_mao.peca_material', pecas: 'as que não trazem material_parametros na composição',
    regra: 'o tipo do material é o mesmo nos dois lados e a peça da composição não traz material_parametros: só os parâmetros (edge_soft, core_white, tip_boost) diferem dos padrões do material',
    vale: (x) => !!x.a.material && !!x.b.material && x.a.material.tipo === x.b.material.tipo && x.a.material.escrito !== true },
  { lacuna: 'L2', metrica: 'a_mao.peca_origem', pecas: 'as de raio-x (id terminado em _xray, com a peça de mesmo nome sem o sufixo)',
    regra: 'tirando o deslocamento previsto, sobra menos que a tolerância: previsto = (escala do pai no feito à mão − 1) × (origem do raio-x − origem do pai, no lado da composição)',
    vale: (x) => {
      if (!x.id.endsWith(SUFIXO_RAIO_X) || !x.paiA?.visivel || !x.paiB?.visivel || !ehV3(x.paiA.origem) || !ehM3(x.paiB.colunas)) return false;
      const s = norma(x.paiB.colunas[0]), d0 = x.a.origem.map((v, k) => v - x.paiA.origem[k]);
      const resto = Math.hypot(...x.b.origem.map((v, k) => v - x.a.origem[k] - (s - 1) * d0[k]));
      return norma(d0) > 0 && resto <= x.tol.peca_origem.valor + 1e-12;
    } },
  { lacuna: 'L2', metrica: 'a_mao.peca_malha', pecas: 'as de raio-x da "lanca" do catálogo',
    regra: `a caixa do feito à mão é a da mesma lança com a mesma largura e o comprimento ${PASSO_DO_RAIO_X_M} m acima ou abaixo do da composição (o arredondamento do jogo)`,
    vale: (x) => x.id.endsWith(SUFIXO_RAIO_X) && x.c?.catalogo === 'lanca' && [-1, 1].some((sinal) => {
      const cx = caixaDoCatalogo('lanca', { ...x.c.par, comprimento: x.c.par.comprimento + sinal * PASSO_DO_RAIO_X_M });
      const d = cx ? difCaixa(cx.caixa, x.b.caixa) : null;
      return d !== null && d <= x.tol.peca_malha.valor + 1e-12;
    }) },
  { lacuna: 'L3', metrica: 'a_mao.peca_vertices', pecas: 'as de "anel" do catálogo',
    regra: `o feito à mão tem os vértices de ${FATIAS_DO_ANEL_NO_JOGO} fatias (${FATIAS_DO_ANEL_NO_JOGO * VERTICES_POR_FATIA_DO_ANEL}: ${VERTICES_POR_FATIA_DO_ANEL} por fatia), o lado da composição os de ${FATIAS.anel} (${FATIAS.anel * VERTICES_POR_FATIA_DO_ANEL}), e a caixa da malha é igual; outro número de fatias não é esta lacuna`,
    vale: (x) => x.c?.catalogo === 'anel' && x.b.vertices === FATIAS_DO_ANEL_NO_JOGO * VERTICES_POR_FATIA_DO_ANEL && x.a.vertices === FATIAS.anel * VERTICES_POR_FATIA_DO_ANEL
      && x.valores.malha !== null && x.valores.malha <= x.tol.peca_malha.valor + 1e-12,
    evidencia: (x) => ({ vertices_por_fatia: VERTICES_POR_FATIA_DO_ANEL, fatias_no_lado_da_composicao: x.a.vertices / VERTICES_POR_FATIA_DO_ANEL, fatias_no_feito_a_mao: x.b.vertices / VERTICES_POR_FATIA_DO_ANEL }) },
  { lacuna: 'L8', metrica: 'a_mao.peca_revelar', pecas: 'as que têm um degrau na curva de revelar (duas chaves a 0,00001 s ou menos)',
    regra: 'o quadro cai dentro do degrau: o tempo real desde o disparo da peça está entre as duas chaves do degrau',
    vale: (x) => { const u = x.c?.disparo_s === null || x.c?.disparo_s === undefined ? null : x.q.s - x.c.disparo_s; return u !== null && (x.c.degraus || []).some(([t0, t1]) => u >= t0 - 1e-9 && u <= t1 + 1e-9); } },
  { lacuna: 'L9', metrica: 'a_mao.peca_fade_cru', pecas: 'todas',
    regra: 'o alfa efetivo (alfa da cor × fade) é igual dentro da tolerância: só muda onde o alfa está guardado',
    vale: (x) => x.valores.alfa !== null && x.valores.alfa <= x.tol.peca_alfa.valor + 1e-12 },
  { lacuna: 'L11', metrica: 'a_mao.peca_giro', pecas: 'as de "esfera" do catálogo (na Estocada, só o halo)',
    regra: 'as duas coisas, dentro da tolerância de orientação: no feito à mão a orientação da peça é a da raiz do efeito (efeito.colunas do medido: os eixos do mundo vistos nos eixos da composição; a peça não tem orientação própria), E no lado da composição a peça está nos eixos do herói (sem giro)',
    vale: (x) => {
      if (x.c?.catalogo !== 'esfera' || !ehM3(x.raizB) || !ehM3(x.b.colunas) || !ehM3(x.a.colunas)) return false;
      const gB = giroEntre(x.raizB, x.b.colunas), gA = giroEntre(EIXOS_DO_HEROI, x.a.colunas), t = x.tol.peca_giro.valor + 1e-12;
      return gB !== null && gB <= t && gA !== null && gA <= t;
    },
    evidencia: (x) => ({ giro_do_feito_a_mao_ate_a_raiz_do_efeito: giroEntre(x.raizB, x.b.colunas), giro_do_lado_da_composicao_ate_os_eixos_do_heroi: giroEntre(EIXOS_DO_HEROI, x.a.colunas) }) },
];
const regraDe = (metrica, x) => REGRAS_DE_LACUNA.find((r) => r.metrica === metrica && r.vale(x)) || null;

/**
 * Compara DOIS LADOS: A (da composição: bancada ou composto no Godot) × B (o feito à mão). tolAMao: o bloco a_mao das
 * tolerâncias (confereToleranciasAMao); ctx: contextoDaComposicao. Devolve { registros, contagem, texto_contagem, achados }.
 * Um registro por métrica e por id, com o PIOR quadro: fora sem lacuna em algum quadro → "fora" (aviso técnico; erro
 * objetivo só nas três do contrato); senão, fora explicado por lacuna → "sem referência" (medida, com o número da
 * lacuna); senão "dentro". Peça: origem, giro e o resto só nos quadros em que os DOIS lados a mostram.
 */
export function compararLados(A, B, tolAMao, ctx) {
  const T = tolAMao.tolerancias, acc = new Map();
  const tolDe = (metrica) => T[METRICAS_A_MAO[metrica][0]];
  /** valor null = faltou de um lado; lacuna = a regra que explica (só olhada se o valor passa da tolerância) */
  const poe = (metrica, id, valor, evid, x = null) => {
    const k = metrica + '|' + (id ?? '');
    let a = acc.get(k);
    if (!a) { a = { metrica, id, dentro: null, explicado: null, fora: null, faltas: [], lacunas: new Set(), n_explicados: 0 }; acc.set(k, a); }
    if (valor === null) { a.faltas.push(evid); return; }
    const guarda = (campo, extra) => { if (!a[campo] || valor > a[campo].valor) a[campo] = { valor, evidencia: { ...evid, ...extra } }; };
    if (valor <= tolDe(metrica).valor + 1e-12) { guarda('dentro'); return; }
    const r = x ? regraDe(metrica, x) : null;
    if (r) { a.lacunas.add(r.lacuna); a.n_explicados++; guarda('explicado', { lacuna: r.lacuna, regra: r.regra, ...(r.evidencia ? r.evidencia(x) : {}) }); } else guarda('fora');
  };
  const medidas = [];                                        // medidas sem par do outro lado (sempre "sem referência")

  // ---- o que só o feito à mão declara: ok/mapeamento, condições, sha, nós no fim
  const idsA = { pecas: new Set(), luzes: new Set() }, idsB = { pecas: new Set(), luzes: new Set() };
  for (const q of A.quadros) { for (const id of Object.keys(q.pecas)) if (!q.pecas[id]?.erro) idsA.pecas.add(id); for (const id of Object.keys(q.luzes)) if (!q.luzes[id]?.erro) idsA.luzes.add(id); }
  for (const q of B.quadros) { for (const id of Object.keys(q.pecas)) idsB.pecas.add(id); for (const id of Object.keys(q.luzes)) idsB.luzes.add(id); }
  const idsFaiscas = Object.keys(A.faiscas || {});
  const errados = [];
  if (!B.ok) errados.push({ id: null, nota: `o medido feito à mão veio com ok: false (${B.erro ?? 'sem texto'})` });
  else {
    for (const tipo of ['pecas', 'luzes']) {
      for (const id of idsA[tipo]) if (!idsB[tipo].has(id)) errados.push({ id, nota: `"${id}" (${tipo === 'pecas' ? 'peça' : 'luz'}) está na composição e não existe no feito à mão` });
      for (const id of idsB[tipo]) if (!idsA[tipo].has(id)) errados.push({ id, nota: `"${id}" (${tipo === 'pecas' ? 'peça' : 'luz'}) está no feito à mão e não existe na composição` });
    }
    if (idsFaiscas.length !== 1) errados.push({ id: null, nota: `a composição tem ${idsFaiscas.length} rajada(s) ligada(s); o feito à mão tem uma configuração de faíscas só` });
    else if (!B.faiscas_a_mao) errados.push({ id: idsFaiscas[0], nota: 'o feito à mão não traz a configuração das faíscas ("faiscas")' });
  }
  poe('a_mao.mapeamento', null, errados.length, { errados, ...(B.ok ? {} : { erro: B.erro, posicoes: B.posicoes }), nota: errados.map((e) => e.nota).join('; ') || undefined });
  poe('a_mao.sha', null, typeof A.sha === 'string' && A.sha === B.sha ? 0 : 1, { [A.nome]: A.sha, [B.nome]: B.sha });
  if (B.ok) {
    const d = B.declarado, falhas = [];
    if (!(ehNum(d.alcance_m) && ehNum(ctx.alvo_m) && Math.abs(d.alcance_m - ctx.alvo_m) <= 1e-6)) falhas.push(`alvo: ${JSON.stringify(d.alcance_m)} m no feito à mão, ${JSON.stringify(ctx.alvo_m)} m na composição`);
    if (d.velocidade_do_golpe !== 1 || A.velocidade !== 1) falhas.push(`velocidade do golpe: ${JSON.stringify(d.velocidade_do_golpe)} no feito à mão, ${JSON.stringify(A.velocidade)} no outro lado (as duas têm de ser 1)`);
    if (d.qualidade !== 'Alto') falhas.push(`gráficos: ${JSON.stringify(d.qualidade)} (tem de ser "Alto")`);
    poe('a_mao.condicoes', null, falhas.length, { declarado: d, nota: falhas.join('; ') || undefined });
    poe('a_mao.nos_no_fim', null, ehNum(B.nos_de_efeito_no_fim) ? Math.abs(B.nos_de_efeito_no_fim) : null, { campo: 'nos_de_efeito_no_fim', medido: B.nos_de_efeito_no_fim });
  }

  // ---- por quadro
  const porK = new Map(B.quadros.map((q) => [q.k, q]));
  const faltando = [];
  if (B.ok) for (const qa of A.quadros) {
    const qb = porK.get(qa.k);
    if (!qb) { faltando.push(qa.k); continue; }
    const ev = (extra) => ({ quadro: qa.k, s: qa.s, ...extra });
    for (const [id, a] of Object.entries(qa.pecas)) {
      const b = qb.pecas[id];
      if (!a || a.erro || !idsB.pecas.has(id)) continue;                              // peça que o lado A não desenha, ou sem par (já está no mapeamento)
      const pc = { trilha: id };
      if (!b || b.erro) { poe('a_mao.peca_visivel', id, null, ev({ ...pc, nota: b?.erro ? `o feito à mão deu erro: ${b.erro}` : 'faltou neste quadro do feito à mão' })); continue; }
      poe('a_mao.peca_visivel', id, typeof a.visivel === 'boolean' && typeof b.visivel === 'boolean' ? (a.visivel === b.visivel ? 0 : 1) : null, ev({ ...pc, [A.nome]: a.visivel ?? null, [B.nome]: b.visivel ?? null }));
      if (a.visivel !== true || b.visivel !== true) continue;
      const c = ctx.pecas[id] ?? null, pai = id.endsWith(SUFIXO_RAIO_X) ? id.slice(0, -SUFIXO_RAIO_X.length) : null;
      const valores = { alfa: dif(a.alfa, b.alfa), malha: difCaixa(a.caixa, b.caixa) };
      const x = { id, c, a, b, q: qa, paiA: pai ? qa.pecas[pai] : null, paiB: pai ? qb.pecas[pai] : null, raizB: B.raiz_colunas ?? null, tol: T, valores };
      const dois = (campo) => ({ ...pc, [A.nome]: a[campo] ?? null, [B.nome]: b[campo] ?? null });
      poe('a_mao.peca_origem', id, dist(a.origem, b.origem), ev(dois('origem')), x);
      const g = giroEntre(a.colunas, b.colunas);
      if (g !== null || !ehM3(b.colunas)) poe('a_mao.peca_giro', id, g, ev(dois('colunas')), x);
      poe('a_mao.peca_escala', id, escalaEntre(a.colunas, b.colunas), ev(dois('colunas')), x);
      poe('a_mao.peca_alfa', id, valores.alfa, ev(dois('alfa')), x);
      const cru = [dif(a.fade, b.fade), dif(a.alfa_da_cor, b.alfa_da_cor)];
      poe('a_mao.peca_fade_cru', id, cru.includes(null) ? null : Math.max(...cru),
        ev({ ...pc, [A.nome]: { fade: a.fade, alfa_da_cor: a.alfa_da_cor, alfa_efetivo: a.alfa }, [B.nome]: { fade: b.fade, alfa_da_cor: b.alfa_da_cor, alfa_efetivo: b.alfa } }), x);
      poe('a_mao.peca_cor', id, difRgb(a.rgb, b.rgb), ev(dois('rgb')), x);
      if (a.revelar !== null || b.revelar !== null) poe('a_mao.peca_revelar', id, dif(a.revelar, b.revelar), ev(dois('revelar')), x);
      poe('a_mao.peca_malha', id, valores.malha, ev(dois('caixa')), x);
      // a esfera do jogo é uma malha primitiva do Godot (SphereMesh, com índice): a bancada não conta os vértices do mesmo
      // jeito (o substituto é de triângulos soltos). Contra o substituto fica como medida, sem lacuna e sem julgamento;
      // contra a malha que o adaptador monta no Godot (a mesma fábrica) os vértices são comparados como nas outras peças.
      if (c?.catalogo === 'esfera' && a.malha_de === 'catalogo') { if (!medidas.some((m) => m.metrica === 'a_mao.peca_vertices' && m.id === id)) medidas.push({ metrica: 'a_mao.peca_vertices', id, valor: b.vertices ?? null, lacuna: null,
        texto: 'malha primitiva do Godot (SphereMesh, com índice): os vértices não se contam como os do substituto de triângulos soltos; só a caixa é comparada', evidencia: ev(dois('vertices')) }); }
      else poe('a_mao.peca_vertices', id, Number.isInteger(a.vertices) && Number.isInteger(b.vertices) ? Math.abs(a.vertices - b.vertices) : null, ev(dois('vertices')), x);
      const ma = a.material, mb = b.material;
      let dm = null;
      if (ma && mb && typeof mb.tipo === 'string') {
        if (ma.tipo !== mb.tipo) dm = 1;
        else {
          // os parâmetros que algum dos dois lados tem (a sombra só tem edge_soft; no medido os outros vêm null)
          const ds = ['edge_soft', 'core_white', 'tip_boost'].filter((k) => ehNum(ma[k]) || ehNum(mb[k])).map((k) => dif(ma[k], mb[k]));
          dm = ds.includes(null) ? null : Math.max(0, ...ds);
        }
      }
      poe('a_mao.peca_material', id, dm, ev(dois('material')), x);
    }
    for (const [id, a] of Object.entries(qa.luzes)) {
      const b = qb.luzes[id];
      if (!a || a.erro || !idsB.luzes.has(id)) continue;
      const lz = { trilha: id };
      if (!b || b.erro) { poe('a_mao.luz_aceso', id, null, ev({ ...lz, nota: b?.erro ? `o feito à mão deu erro: ${b.erro}` : 'faltou neste quadro do feito à mão' })); continue; }
      const acesa = (l) => (typeof l.aceso === 'boolean' && (!l.aceso || ehNum(l.energia)) ? l.aceso && l.energia > 0 : null);
      const la = acesa(a), lb = acesa(b), dois = (campo) => ({ ...lz, [A.nome]: a[campo] ?? null, [B.nome]: b[campo] ?? null });
      poe('a_mao.luz_aceso', id, la === null || lb === null ? null : la === lb ? 0 : 1, ev({ ...lz, [A.nome]: { aceso: a.aceso, energia: a.energia }, [B.nome]: { aceso: b.aceso, energia: b.energia } }));
      if (la !== true || lb !== true) continue;
      poe('a_mao.luz_energia', id, dif(a.energia, b.energia), ev(dois('energia')));
      poe('a_mao.luz_alcance', id, dif(a.alcance, b.alcance), ev(dois('alcance')));
      poe('a_mao.luz_ponto', id, dist(a.ponto, b.ponto), ev(dois('ponto')));
      poe('a_mao.luz_cor', id, difRgb(a.cor, b.cor), ev(dois('cor')));
    }
  }
  // com ok: false não há medida nenhuma: o erro é o do mapeamento, e os quadros não são contados como faltando
  if (B.ok) poe('a_mao.quadros', null, faltando.length, { pedidos: A.quadros.map((q) => q.k), medidos: [...porK.keys()], ...(faltando.length ? { quadros_faltando: faltando } : {}) });

  // ---- a configuração das faíscas (uma vez): a rajada da composição × as partículas do feito à mão
  if (B.ok && idsFaiscas.length === 1 && B.faiscas_a_mao) {
    const id = idsFaiscas[0], a = A.faiscas[id], b = B.faiscas_a_mao;
    // a direção do lado A: a que aquele lado calculou no disparo (esperado ou medido); sem ela, o vetor da composição
    const dirA = A.quadros.map((q) => q.direcoes?.[id]).find(ehV3) ?? a.direcao;
    const fz = { trilha: id }, dois = (campo, va = a[campo], vb = b[campo]) => ({ ...fz, [A.nome]: va ?? null, [B.nome]: vb ?? null });
    poe('a_mao.faiscas_quantidade', id, dif(a.quantidade, b.quantidade), dois('quantidade'));
    poe('a_mao.faiscas_vida', id, dif(a.vida, b.vida), dois('vida'));
    poe('a_mao.faiscas_direcao', id, angulo(dirA, b.direcao), dois('direcao', dirA ?? null));
    poe('a_mao.faiscas_abertura', id, dif(a.abertura, b.abertura), dois('abertura'));
    const dv = [dif(a.velocidade_min, b.velocidade_min), dif(a.velocidade_max, b.velocidade_max)];
    poe('a_mao.faiscas_velocidade', id, dv.includes(null) ? null : Math.max(...dv), dois('velocidade', [a.velocidade_min, a.velocidade_max], [b.velocidade_min, b.velocidade_max]));
    poe('a_mao.faiscas_gravidade', id, dif(a.gravidade, b.gravidade), dois('gravidade'));
    medidas.push({ metrica: 'a_mao.faiscas_sem_par', id, valor: null, lacuna: 'L5',
      texto: 'a rajada da composição não tem amortecimento nem malha de partícula: o sorteio do Godot, a malha alinhada e a rampa de 3 cores ficam de fora',
      evidencia: { ...fz, [B.nome]: { amortecimento: b.amortecimento, malha: b.malha } } });
  }

  // ---- os registros
  const registros = [];
  for (const a of acc.values()) {
    const [chave, nome, conta] = METRICAS_A_MAO[a.metrica], t = T[chave];
    const base = { metrica: a.metrica, nome, id: a.id, unidade: t.unidade, esperado: { valor: 0 }, tolerancia: t.valor };
    const idEv = a.id ? { id: a.id } : {};
    if (a.faltas.length || a.fora) {
      const falta = a.faltas.length > 0 && !a.fora;
      registros.push({ ...base, valor: a.fora ? a.fora.valor : null, classe: t.classe, gravidade: t.classe === 'erro objetivo' ? 2 : 1, estado: 'fora',
        evidencia: { ...(a.fora ? a.fora.evidencia : a.faltas[0]), ...(a.faltas.length ? { faltou: a.faltas.length } : {}), ...(a.n_explicados ? { quadros_explicados_por_lacuna: a.n_explicados, lacunas: [...a.lacunas] } : {}), ...idEv },
        sugestao: (falta ? 'faltou de um dos lados: ' : '') + conta + (ERROS_OBJETIVOS_A_MAO.includes(a.metrica) ? '' : ' · fora sem lacuna que o explique: é um achado'), origem: t.origem });
    } else if (a.explicado) {
      const ls = [...a.lacunas].sort();
      registros.push({ ...base, valor: a.explicado.valor, classe: 'medida', gravidade: null, estado: 'sem referência', lacuna: ls.join(', '),
        texto: `fora da tolerância em ${a.n_explicados} quadro(s), explicado pela lacuna ${ls.join(', ')}: ${a.explicado.evidencia.regra}`,
        evidencia: { ...a.explicado.evidencia, ...idEv }, sugestao: null, origem: 'contrato da F2-E4, seção 3' });
    } else {
      registros.push({ ...base, valor: a.dentro ? a.dentro.valor : null, classe: t.classe, gravidade: a.dentro ? 0 : null, estado: a.dentro ? 'dentro' : 'sem valor',
        evidencia: { ...(a.dentro?.evidencia || {}), ...idEv }, sugestao: null, origem: t.origem });
    }
  }
  for (const m of medidas) {
    const [chave, nome] = METRICAS_A_MAO[m.metrica], t = T[chave];
    registros.push({ metrica: m.metrica, nome, id: m.id, valor: m.valor, unidade: t.unidade, esperado: null, tolerancia: null, classe: 'medida', gravidade: null, estado: 'sem referência',
      ...(m.lacuna ? { lacuna: m.lacuna } : {}), texto: m.texto, evidencia: { ...m.evidencia, id: m.id }, sugestao: null, origem: m.lacuna ? 'contrato da F2-E4, seção 3' : 'medida' });
  }
  const c = contagem(registros);
  const achados = registros.filter((r) => r.estado === 'fora' && r.classe === 'aviso técnico').map((r, i) => ({ numero: i + 1, metrica: r.metrica, nome: r.nome, id: r.id, valor: r.valor, tolerancia: r.tolerancia, unidade: r.unidade, quadro: r.evidencia?.quadro ?? null }));
  return { lados: [A.nome, B.nome], registros, contagem: c, texto_contagem: textoContagem(c), achados };
}

/** As lacunas (L1 a L12) com o que cada comparação registrou nelas: [{ id, o_que, medida, sem_numero?, registros: { C2: n, C3: n } }]. */
export function lacunasDasComparacoes(porNome) {
  return Object.entries(LACUNAS).map(([id, l]) => ({ id, o_que: l.o_que, medida: l.medida, ...(l.medida ? {} : { sem_numero: LACUNA_SEM_NUMERO[id] }),
    regras: REGRAS_DE_LACUNA.filter((r) => r.lacuna === id).map((r) => ({ metrica: r.metrica, pecas: r.pecas, regra: r.regra })),
    registros: Object.fromEntries(Object.entries(porNome).map(([n, res]) => [n, res.registros.filter((r) => (r.lacuna || '').split(', ').includes(id)).length])) }));
}

/** O texto (comparacao_a_mao.md): as três comparações, cada uma com a sua contagem; nenhuma soma entre elas. */
export function textoDaComparacaoAMao(corpo) {
  const lin = [`# Comparações com o efeito feito à mão: ${corpo.composicao}`, '',
    `Composição revisão ${corpo.composicao_revisao} · alvo a ${num(corpo.condicoes.alvo_m, 1)} m · golpe a 1× · gráficos no Alto · tolerâncias: perfis/tolerancias_godot.json, bloco "a_mao" (todas "proposta").`, '',
    'Prova de ferramenta: reproduzir em números não é aprovação. Sem nota agregada: cada comparação tem a sua contagem e nenhuma soma as três.', ''];
  const tabela = (regs) => {
    lin.push('| Estado | Classe | Lacuna | Métrica | Id | Valor | Tolerância | Unidade | Onde | Nota |', '|---|---|---|---|---|---|---|---|---|---|');
    for (const r of regs) lin.push(`| ${r.estado} | ${r.classe} | ${r.lacuna ?? ''} | ${r.nome} | ${r.id ?? ''} | ${num(r.valor, 6)} | ${num(r.tolerancia, 6)} | ${r.unidade ?? ''} | ${onde(r)} | ${r.sugestao ?? ''} |`);
    lin.push('');
  };
  for (const n of ['C1', 'C2', 'C3']) {
    const c = corpo[n];
    lin.push(`## ${n}: ${c.lados[0]} × ${c.lados[1]}`, '', `**${c.texto_contagem}**`, '');
    if (n !== 'C1') {
      lin.push(c.achados.length ? `Achados (fora sem lacuna que o explique): ${c.achados.map((a) => `A${a.numero} ${a.nome}${a.id ? ' · ' + a.id : ''} = ${num(a.valor, 6)} ${a.unidade} (tolerância ${num(a.tolerancia, 6)}${a.quadro !== null ? `, quadro ${a.quadro}` : ''})`).join('; ')}.`
        : 'Nenhum fora sem lacuna.', '');
    }
    tabela(c.registros);
  }
  if (corpo.material_do_lado_composto) lin.push(`Material do lado composto (C2): ${corpo.material_do_lado_composto.texto}`, '', `Material do lado da bancada (C3): ${corpo.material_do_lado_da_bancada.texto}`, '');
  lin.push('## Lacunas do formato (contrato da F2-E4, seção 3; F2-E5, seção 3)', '', '| # | O que o formato não descreve | Como aparece nas comparações | Registros em C2 | Registros em C3 |', '|---|---|---|---|---|');
  for (const l of corpo.lacunas) lin.push(`| ${l.id} | ${l.o_que} | ${l.medida ?? 'sem número aqui: ' + l.sem_numero} | ${l.registros.C2} | ${l.registros.C3} |`);
  lin.push('', '## O que nenhuma das três prova', '');
  for (const x of corpo.nao_prova) lin.push(`- ${x}`);
  return lin.join('\n') + '\n';
}
