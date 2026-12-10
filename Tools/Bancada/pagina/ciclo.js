// Bancada de Animação: o CICLO CONTROLADO DE CORREÇÃO (rodada 8), em JavaScript puro (navegador e Node).
//
// Cada rodada: mede → lista os registros fora → para cada um procura uma CORREÇÃO CONHECIDA (perfis/correcoes.json + a
// função de mesmo id em CORRECOES) → aplica → mede de novo → compara métrica a métrica. Travas (AI_PRODUCTION_PIPELINE.md §2):
//   - rodadas: padrão 3, teto absoluto TETO_RODADAS (5), diga a tabela o que disser;
//   - para se nada fora tem correção conhecida, ou se nada melhorou;
//   - a rodada só fica se a métrica-alvo melhorou E nenhuma outra métrica com referência piorou. Piorar: dentro → fora (ou
//     sumiu); já fora e mais longe do esperado (além da folga_piora da tabela); ou apareceu nova já fora. Qualquer um desses
//     DESFAZ a rodada inteira (com o antes/depois de cada métrica que piorou) e o ciclo para;
//   - só muda valor de origem "proposta" ou "ajuste_do_ciclo"; nunca "regra" nem "manual", nunca o acerto (eventos), nunca
//     perfil, limite, regra do jogo ou referência (aqui não há escrita nenhuma: quem grava é cli.mjs, só a composição);
//   - composição com revisão aprovada pelo Diretor: recusa, salvo autorização explícita (autorizadoPeloDiretor).
// O valor mudado ganha origem "ajuste_do_ciclo" e { ciclo: { revisao, rodada, correcao } }. O resultado nunca diz
// "aprovado": diz "x de n dentro; fora: …; sem correção conhecida: …; artístico: espera o Diretor".

import { chaveDoRegistro, excesso } from './efeitos_registro.js';
import { MEDIDA } from './perfis.js';

export const TETO_RODADAS = 5;
export const RODADAS_PADRAO = 3;
const ORIGENS_PADRAO = ['proposta', 'ajuste_do_ciclo'];
const copia = (x) => JSON.parse(JSON.stringify(x));
const arred = (x, passo) => Math.round(x / passo) * passo;

/** O { valor, origem } de um campo de trilha ("inicio", "vida", "quando.atraso_s"...) ou null. */
export function campoDe(trilha, campo) {
  let o = trilha;
  for (const k of campo.split('.')) { o = o && typeof o === 'object' ? o[k] : undefined; }
  return o && typeof o === 'object' && 'valor' in o ? o : null;
}
/** O ciclo pode mexer neste valor? (origem permitida; nunca evento) Devolve null (pode) ou o motivo. */
export function travaDoCampo(trilha, campo, origens = ORIGENS_PADRAO) {
  if (!trilha) return 'trilha que não existe';
  const o = campoDe(trilha, campo);
  if (!o) return `o campo ${campo} não existe`;
  if (!origens.includes(o.origem)) return `origem "${o.origem}": o ciclo só muda ${origens.map((x) => `"${x}"`).join(' ou ')}`;
  return null;
}

/**
 * As correções conhecidas: (comp, registro, contexto, definição da tabela) → { mudancas: [{ trilha, campo, depois }] } ou
 * { motivo } (por que não há o que fazer). contexto: { duracao, porArma: { lado: { inicio, fim } (s) }, origens }.
 */
export const CORRECOES = {
  /** (a) janela do rastro → execução da arma da ponta */
  janela_na_execucao(comp, r, cx) {
    const t = comp.trilhas.find((x) => x.id === r.evidencia?.trilha && x.bloco === 'rastro');
    if (!t) return { motivo: 'o rastro do registro não está na composição' };
    const a = comp.ancoras.find((x) => x.id === t.ate);
    if (a?.tipo !== 'arma') return { motivo: `a ponta do rastro (${t.ate}) não é ponto de arma: não há execução de arma para seguir` };
    const ex = cx.porArma?.[a.arma];
    if (!ex || ex.inicio === null || ex.inicio === undefined) return { motivo: `a arma da ${a.arma} não tem execução medida${ex?.motivo ? ` (${ex.motivo})` : ''}` };
    const T = cx.duracao, ini = arred(ex.inicio / T, 0.001), fim = arred(ex.fim / T, 0.001);
    if (!(fim > ini)) return { motivo: 'a execução da arma é curta demais para virar janela' };
    return { mudancas: [{ trilha: t.id, campo: 'inicio', depois: ini }, { trilha: t.id, campo: 'fim', depois: fim }] };
  },
  /** (b) rajada solta do acerto → presa no acerto */
  rajada_no_acerto(comp, r) {
    const t = comp.trilhas.find((x) => x.id === r.evidencia?.trilha && x.bloco === 'rajada');
    if (!t) return { motivo: 'a rajada do registro não está na composição' };
    if (!t.quando || !('evento' in t.quando)) return { motivo: 'rajada solta ({ em }): trocar a forma do "quando" é escolha de quem compôs' };
    if (t.quando.evento !== 'acerto') return { motivo: `a rajada é presa ao evento ${t.quando.evento}, não ao acerto` };
    return { mudancas: [{ trilha: t.id, campo: 'quando.atraso_s', depois: 0 }] };
  },
  /** (c) partículas vivas depois do fim → vida que cabe, com piso */
  vida_cabe_no_clipe(comp, r, cx, def) {
    const t = comp.trilhas.find((x) => x.id === r.evidencia?.trilha && x.bloco === 'rajada');
    if (!t) return { motivo: 'a rajada do registro não está na composição' };
    const s = r.evidencia?.disparo_s;
    if (typeof s !== 'number') return { motivo: 'sem o instante do disparo' };
    if (typeof def.piso !== 'number') return { motivo: 'a tabela não diz o piso da vida (perfis/correcoes.json)' };
    const depois = Math.max(def.piso, Math.floor((cx.duracao - s) * 1000) / 1000);
    if (!(depois < t.vida.valor)) return { motivo: `no piso (${def.piso} s) a vida não diminui mais` };
    return { mudancas: [{ trilha: t.id, campo: 'vida', depois }] };
  },
  /** (d) soma acima do teto → quantidades na proporção */
  soma_no_teto(comp, r, cx) {
    const teto = r.esperado?.max;
    if (typeof teto !== 'number') return { motivo: 'sem o teto no registro' };
    const rjs = comp.trilhas.filter((t) => t.bloco === 'rajada' && t.ligado);
    const pode = rjs.filter((t) => !travaDoCampo(t, 'quantidade', cx.origens)), fixas = rjs.filter((t) => travaDoCampo(t, 'quantidade', cx.origens));
    const F = fixas.reduce((u, t) => u + t.quantidade.valor, 0), M = pode.reduce((u, t) => u + t.quantidade.valor, 0);
    if (!M) return { motivo: 'nenhuma quantidade com origem que o ciclo pode mudar' };
    if (F >= teto) return { motivo: `as quantidades que o ciclo não pode mudar já somam ${F} (teto ${teto})` };
    const f = (teto - F) / M;
    return { mudancas: pode.map((t) => ({ trilha: t.id, campo: 'quantidade', depois: Math.max(1, Math.floor(t.quantidade.valor * f)) })) };
  },
};

/** O passo da tabela aplicado: anda no máximo passo_max (ou passo_relativo_max × |antes|) na direção do valor pedido. */
export function limitarPasso(antes, depois, def) {
  let d = depois - antes;
  if (typeof def.passo_max === 'number') d = Math.max(-def.passo_max, Math.min(def.passo_max, d));
  if (typeof def.passo_relativo_max === 'number') { const m = def.passo_relativo_max * Math.abs(antes); d = Math.max(-m, Math.min(m, d)); }
  let v = antes + d;
  if (Number.isInteger(antes) && Number.isInteger(depois)) v = d < 0 ? Math.ceil(v) : Math.floor(v);
  return Math.round(v * 1e9) / 1e9;
}

/** Por que não há correção automática para esta métrica (tabela sem_correcao; por id ou por prefixo "grupo."). */
export function semCorrecao(tabela, metrica) {
  const s = tabela.sem_correcao || {};
  if (Object.hasOwn(s, metrica)) return s[metrica];
  const p = Object.keys(s).find((k) => k.endsWith('.') && metrica.startsWith(k));
  return p ? s[p] : 'sem correção conhecida nesta rodada';
}

/** Aplica as mudanças numa cópia: valor novo, origem "ajuste_do_ciclo" e a referência à rodada. */
export function aplicar(comp, mudancas, rodada, revisao) {
  const c = copia(comp);
  for (const m of mudancas) {
    const o = campoDe(c.trilhas.find((t) => t.id === m.trilha), m.campo);
    o.valor = m.depois; o.origem = 'ajuste_do_ciclo'; o.ciclo = { revisao: revisao ?? null, rodada, correcao: m.correcao };
  }
  return c;
}

const avaliados = (regs) => regs.filter((r) => r.classe !== MEDIDA && r.classe !== 'avaliação artística' && (r.estado === 'dentro' || r.estado === 'fora'));
const porChave = (regs) => new Map(regs.map((r) => [chaveDoRegistro(r), r]));

/**
 * Compara dois conjuntos de registros métrica a métrica: [{ chave, metrica, antes, depois, estado_antes, estado_depois,
 * excesso_antes, excesso_depois, mudou }] (só as avaliadas: dentro/fora).
 */
export function comparar(antes, depois) {
  const A = porChave(avaliados(antes)), D = porChave(avaliados(depois)), out = [];
  for (const [k, a] of A) {
    const d = D.get(k);
    if (!d) { out.push({ chave: k, metrica: a.metrica, antes: a.valor, depois: null, estado_antes: a.estado, estado_depois: 'sumiu', excesso_antes: excesso(a), excesso_depois: null, mudou: true }); continue; }
    out.push({ chave: k, metrica: a.metrica, antes: a.valor, depois: d.valor, estado_antes: a.estado, estado_depois: d.estado, excesso_antes: excesso(a), excesso_depois: excesso(d),
      mudou: a.valor !== d.valor || a.estado !== d.estado });
  }
  for (const [k, d] of D) if (!A.has(k)) out.push({ chave: k, metrica: d.metrica, antes: null, depois: d.valor, estado_antes: 'não havia', estado_depois: d.estado, excesso_antes: null, excesso_depois: excesso(d), mudou: true });
  return out;
}
const melhorou = (c) => c && c.excesso_antes !== null && c.excesso_depois !== null && c.excesso_depois < c.excesso_antes - 1e-9;
/** A folga de "ficou mais longe" (tabela.folga_piora: { relativa, absoluta }); sem número na tabela, 1% e 1e-6. */
export function folgaDe(tabela) {
  const f = tabela?.folga_piora || {}, ok = (x) => typeof x === 'number' && Number.isFinite(x) && x >= 0;
  return { relativa: ok(f.relativa) ? f.relativa : 0.01, absoluta: ok(f.absoluta) ? f.absoluta : 1e-6 };
}
/** Por que esta comparação é piora (ou null): dentro → fora/sumiu; fora e mais longe além da folga; nova já fora. */
export function piora(c, folga = folgaDe({})) {
  if (c.estado_antes === 'dentro' && (c.estado_depois === 'fora' || c.estado_depois === 'sumiu')) return `estava dentro e ${c.estado_depois === 'sumiu' ? 'sumiu' : 'saiu'}`;
  if (c.estado_antes === 'não havia' && c.estado_depois === 'fora') return 'apareceu nova já fora';
  if (c.estado_antes === 'fora' && c.estado_depois === 'fora' && c.excesso_antes !== null && c.excesso_depois !== null &&
      c.excesso_depois > c.excesso_antes + Math.max(folga.absoluta, folga.relativa * Math.abs(c.excesso_antes))) return 'já estava fora e ficou mais longe do esperado';
  return null;
}
/** A chave EXATA da métrica-alvo de uma proposta: a métrica deve_melhorar com a mesma trilha/lado/arma do registro. */
export const chaveDoAlvo = (p) => (p.deve_melhorar ? p.deve_melhorar + p.chave.slice(p.metrica.length) : p.chave);

/** "x de n dentro; fora: …; sem correção conhecida: …; artístico: espera o Diretor" (nunca "aprovado"). */
export function resumo(regs, tabela) {
  const av = avaliados(regs), fora = av.filter((r) => r.estado === 'fora');
  const nomes = (l) => l.map((r) => chaveDoRegistro(r)).join(', ') || 'nenhum';
  const conhecidas = new Set((tabela.correcoes || []).map((c) => c.metrica));
  const sem = fora.filter((r) => !conhecidas.has(r.metrica));
  const art = regs.filter((r) => r.classe === 'avaliação artística').length;
  return {
    dentro: av.length - fora.length, n: av.length, fora: fora.map(chaveDoRegistro), sem_correcao: sem.map((r) => ({ chave: chaveDoRegistro(r), motivo: semCorrecao(tabela, r.metrica) })),
    artistico: art,
    texto: `${av.length - fora.length} de ${av.length} dentro; fora: ${nomes(fora)}; sem correção conhecida: ${nomes(sem)}; artístico (${art}): espera o Diretor.`,
  };
}

/**
 * O ciclo. op: { comp, medir(comp) → registros (golpe + efeitos), tabela (perfis/correcoes.json), contexto: { duracao,
 * porArma }, max, aprovada (a composição tem revisão aprovada), autorizadoPeloDiretor (texto), revisaoNova (número
 * que a gravação vai receber, para marcar os valores) }.
 * Devolve { ok, rodadas, parou, final (composição), mudancas (as que ficaram), regsInicio, regsFim, resumo } ou
 * { ok: false, erro }. Não grava nada.
 */
export function ciclo(op) {
  const tabela = op.tabela || {};
  const inteiroOk = (x) => Number.isInteger(x) && x >= 1;
  const teto = Math.min(TETO_RODADAS, inteiroOk(tabela.teto_rodadas) ? tabela.teto_rodadas : TETO_RODADAS);   // tabela ruim nunca desliga o teto
  const pedido = op.max ?? (inteiroOk(tabela.rodadas_padrao) ? tabela.rodadas_padrao : RODADAS_PADRAO);
  const folga = folgaDe(tabela);
  if (!Number.isInteger(pedido) || pedido < 1) return { ok: false, erro: `rodadas: inteiro de 1 a ${teto}` };
  if (pedido > teto) return { ok: false, erro: `rodadas: no máximo ${teto} (teto absoluto do ciclo)` };
  if (op.aprovada && !(typeof op.autorizadoPeloDiretor === 'string' && op.autorizadoPeloDiretor.trim()))
    return { ok: false, erro: 'a composição tem revisão aprovada pelo Diretor: o ciclo recusa sem a autorização explícita (--autorizado-pelo-diretor "onde/quando ele autorizou")', travada: true };
  const origens = (tabela.origens_que_o_ciclo_muda || ORIGENS_PADRAO).filter((x) => x !== 'regra' && x !== 'manual');
  const cx = { ...op.contexto, origens };
  let atual = copia(op.comp), regs = op.medir(atual);
  const regsInicio = regs, rodadas = [], ficaram = [];
  let parou = null;
  for (let n = 1; n <= pedido; n++) {
    const fora = avaliados(regs).filter((r) => r.estado === 'fora');
    const R = { rodada: n, fora: fora.map(chaveDoRegistro), propostas: [], bloqueadas: [], sem_correcao: [], comparacao: [], desfeita: false, motivo: '' };
    rodadas.push(R);
    if (!fora.length) { parou = 'nada fora'; R.motivo = parou; break; }
    const vistos = new Set();
    for (const r of fora) {
      const def = (tabela.correcoes || []).find((c) => c.metrica === r.metrica);
      const chave = chaveDoRegistro(r);
      if (!def || !CORRECOES[def.id]) { R.sem_correcao.push({ chave, motivo: semCorrecao(tabela, r.metrica) }); continue; }
      const res = CORRECOES[def.id](atual, r, cx, def);
      if (res.motivo) { R.sem_correcao.push({ chave, correcao: def.id, motivo: res.motivo }); continue; }
      for (const m of res.mudancas) {
        const t = atual.trilhas.find((x) => x.id === m.trilha), k = `${m.trilha}.${m.campo}`;
        if (vistos.has(k)) continue;
        vistos.add(k);
        const trava = /^eventos|^acerto/.test(m.campo) ? 'o acerto nunca muda pelo ciclo' : travaDoCampo(t, m.campo, origens);
        const antes = campoDe(t, m.campo)?.valor;
        if (trava) { R.bloqueadas.push({ chave, correcao: def.id, trilha: m.trilha, campo: m.campo, antes, pedido: m.depois, motivo: trava }); continue; }
        const depois = limitarPasso(antes, m.depois, def);
        if (Math.abs(depois - antes) < 1e-12) continue;
        R.propostas.push({ chave, metrica: r.metrica, correcao: def.id, deve_melhorar: def.deve_melhorar, trilha: m.trilha, campo: m.campo, antes, depois,
          ...(depois !== m.depois ? { pedido: m.depois, limitado_pelo_passo: true } : {}) });
      }
    }
    if (!R.propostas.length) { parou = R.bloqueadas.length ? 'o que está fora com correção conhecida está em campo travado' : 'nada fora tem correção conhecida'; R.motivo = parou; break; }
    let novo = aplicar(atual, R.propostas, n, op.revisaoNova), regs2 = op.medir(novo);
    let comp = comparar(regs, regs2);
    const alvoDe = (p) => comp.find((c) => c.chave === chaveDoAlvo(p)) || null;   // chave exata (rajada_dir ≠ rajada_dir_2)
    // a mudança cujo alvo não melhorou sai (nada de mexer à toa); mede de novo sem ela
    const semMelhora = R.propostas.filter((p) => !melhorou(alvoDe(p)));
    if (semMelhora.length === R.propostas.length) {
      R.comparacao = comp.filter((c) => c.mudou); R.desfeita = true; parou = 'nada melhorou'; R.motivo = 'nada melhorou: a rodada foi desfeita'; break;
    }
    if (semMelhora.length) {
      for (const p of semMelhora) p.retirada = 'o alvo não melhorou';
      novo = aplicar(atual, R.propostas.filter((p) => !p.retirada), n, op.revisaoNova); regs2 = op.medir(novo); comp = comparar(regs, regs2);
    }
    R.comparacao = comp.filter((c) => c.mudou);
    const pioraram = comp.map((c) => ({ ...c, porque: piora(c, folga) })).filter((c) => c.porque);
    if (pioraram.length) {
      R.desfeita = true; parou = 'rodada desfeita (uma métrica piorou)';
      R.pioraram = pioraram.map((c) => ({ chave: c.chave, antes: c.antes, depois: c.depois, estado_antes: c.estado_antes, estado_depois: c.estado_depois, porque: c.porque }));
      R.motivo = `desfeita: ${pioraram.map((c) => `${c.chave} ${c.antes ?? '–'} → ${c.depois ?? '–'} (${c.porque})`).join('; ')}`; break;
    }
    for (const p of R.propostas) if (!p.retirada) { const c = alvoDe(p); p.alvo_antes = c?.antes ?? null; p.alvo_depois = c?.depois ?? null; ficaram.push({ ...p, rodada: n }); }
    atual = novo; regs = regs2;
    R.motivo = 'aplicada';
    if (n === pedido) parou = avaliados(regs).some((r) => r.estado === 'fora') ? `teto de ${pedido} rodada(s)` : 'nada fora';
  }
  return { ok: true, rodadas, parou, final: atual, mudancas: ficaram, regsInicio, regsFim: regs, resumo: resumo(regs, tabela), rodadas_pedidas: pedido, teto };
}

/** O relatório em texto (comando e página). */
export function textoDoCiclo(r, num = (x) => (typeof x === 'number' ? (Math.round(x * 1000) / 1000).toString().replace('.', ',') : String(x))) {
  if (!r.ok) return `Ciclo recusado: ${r.erro}`;
  const L = [`Ciclo: ${r.rodadas.length} rodada(s) de no máximo ${r.rodadas_pedidas} (teto ${r.teto}); parou: ${r.parou}.`];
  L.push(`Início: ${resumo(r.regsInicio, { correcoes: [] }).texto.split(';')[0]}.`);
  for (const R of r.rodadas) {
    L.push(`Rodada ${R.rodada}: ${R.fora.length} fora (${R.fora.join(', ') || '–'}) → ${R.motivo}`);
    for (const p of R.propostas) L.push(`  ${R.desfeita ? 'desfeita' : p.retirada ? 'retirada' : 'muda'} ${p.trilha}.${p.campo}: ${num(p.antes)} → ${num(p.depois)}${p.limitado_pelo_passo ? ` (pedia ${num(p.pedido)}; passo)` : ''} · correção ${p.correcao} · alvo ${p.deve_melhorar}${p.retirada ? ` (${p.retirada})` : ''}`);
    for (const b of R.bloqueadas) L.push(`  travada ${b.trilha}.${b.campo} (${b.correcao}): ${b.motivo}`);
    for (const s of R.sem_correcao) L.push(`  sem correção: ${s.chave}: ${s.motivo}`);
    for (const c of R.comparacao) L.push(`  ${c.chave}: ${num(c.antes)} → ${num(c.depois)} (${c.estado_antes} → ${c.estado_depois})`);
  }
  L.push('Resultado: ' + r.resumo.texto);
  return L.join('\n');
}
