// Bancada de Animação: VERSÕES DA COMPOSIÇÃO e ESTADO DERIVADO (rodada 8), em JavaScript puro (navegador e Node).
//
// Diferença campo a campo entre duas revisões (antes → depois), e o estado de uma composição, sempre DERIVADO (nunca
// gravado pela máquina como aprovado): "medida", "passou nos testes técnicos (regras versão X)", "aprovada pelo Diretor"
// ou "reprovada pelo Diretor". Só o veredito em aprovacoes.json (botão Aprovar/Reprovar, gravado pelo servidor) diz
// aprovada ou reprovada; os testes técnicos nunca dizem "aprovada" (QUALITY_STANDARDS.md §4).

const ehObj = (x) => x !== null && typeof x === 'object' && !Array.isArray(x);
/** As folhas da composição: Map(caminho → valor). { valor, origem } é uma folha só; listas com id viram [id]. */
export function folhas(c) {
  const out = new Map();
  const visita = (x, onde) => {
    if (ehObj(x) && 'valor' in x && 'origem' in x) { out.set(onde, { valor: x.valor, origem: x.origem, ...(x.ciclo ? { ciclo: x.ciclo } : {}) }); return; }
    if (Array.isArray(x)) {
      const comId = x.every((y) => ehObj(y) && typeof y.id === 'string');
      x.forEach((y, i) => visita(y, `${onde}[${comId ? y.id : i}]`));
      return;
    }
    if (ehObj(x)) { for (const [k, y] of Object.entries(x)) if (!(onde === '' && (k === 'unidades' || k === 'revisao'))) visita(y, onde ? `${onde}.${k}` : k); return; }
    out.set(onde, x);
  };
  visita(c, '');
  return out;
}
const igual = (a, b) => JSON.stringify(a) === JSON.stringify(b);
/** Diferença campo a campo: [{ campo, antes, depois }] (undefined = não havia). A revisão e as unidades ficam de fora. */
export function diferenca(a, b) {
  const A = folhas(a), B = folhas(b), out = [];
  for (const [k, x] of A) if (!B.has(k)) out.push({ campo: k, antes: x, depois: undefined });
    else if (!igual(x, B.get(k))) out.push({ campo: k, antes: x, depois: B.get(k) });
  for (const [k, y] of B) if (!A.has(k)) out.push({ campo: k, antes: undefined, depois: y });
  return out;
}
const txt = (v) => (v === undefined ? '(não havia)' : ehObj(v) && 'valor' in v ? `${JSON.stringify(v.valor)} (${v.origem}${v.ciclo ? `, ciclo rodada ${v.ciclo.rodada}` : ''})` : JSON.stringify(v));
/** A diferença em texto, uma linha por campo. */
export const textoDaDiferenca = (d) => (d.length ? d.map((x) => `${x.campo}: ${txt(x.antes)} → ${txt(x.depois)}`).join('\n') : '(iguais)');

/** Os vereditos desta composição em aprovacoes.json, do mais velho ao mais novo. */
export const vereditosDa = (aprov, nome) => (aprov?.registros || []).filter((r) => r.tipo === 'composicao' && typeof r.composicao === 'string' && r.composicao.toLowerCase() === String(nome).toLowerCase());
/** A revisão aprovada que ainda vale (o último veredito de cada revisão; a mais nova aprovada) ou null. */
export function revisaoAprovada(aprov, nome) {
  const ultimo = new Map();
  for (const r of vereditosDa(aprov, nome)) ultimo.set(r.revisao, r);
  const ok = [...ultimo.values()].filter((r) => r.veredito === 'aprovado').sort((x, y) => y.revisao - x.revisao);
  return ok[0] || null;
}

/** A versão das regras com que se mediu: os arquivos que dão esperado (cada um com a sua versão). */
export const versaoDasRegras = (r) => Object.entries(r).filter(([, v]) => v).map(([k, v]) => `${k} v${v}`).join(', ');

/**
 * O estado da composição (derivado): { estado, texto, revisao, aprovada, ... }. contagem: a de golpe + efeitos (ou null se
 * não medida); regras: o texto de versaoDasRegras.
 */
export function estadoDaComposicao(nome, revisao, aprov, contagem, regras) {
  const doMesmo = vereditosDa(aprov, nome).filter((r) => r.revisao === revisao);
  const ultimo = doMesmo[doMesmo.length - 1] || null;
  const ap = revisaoAprovada(aprov, nome);
  const base = { nome, revisao, revisao_aprovada: ap ? ap.revisao : null, travada: !!ap };
  if (ultimo?.veredito === 'aprovado') return { ...base, estado: 'aprovada pelo Diretor', texto: `aprovada pelo Diretor (revisão ${revisao}, ${ultimo.data})`, veredito: ultimo };
  if (ultimo?.veredito === 'reprovado') return { ...base, estado: 'reprovada pelo Diretor', texto: `reprovada pelo Diretor (revisão ${revisao}, ${ultimo.data}${ultimo.nota ? `: ${ultimo.nota}` : ''})`, veredito: ultimo };
  const outra = ap ? ` A revisão ${ap.revisao} foi aprovada pelo Diretor; esta (${revisao}) espera o veredito dele.` : '';
  if (!contagem) return { ...base, estado: 'medida', texto: `ainda não medida${outra}` };
  // o texto diz quanto tem referência: "passou" com 2 de 2 e 48 sem referência não pode soar como "tudo certo" (nunca "aprovado")
  const n = contagem.dentro + contagem.fora, semRef = contagem.medidas ?? 0, art = contagem.artistico ?? 0;
  const conta = `${contagem.dentro} de ${n} métricas com referência dentro${contagem.fora ? ` (${contagem.fora} fora, ${contagem.erros_objetivos} erro objetivo)` : ''}; ${semRef} medidas sem referência; artístico${art ? ` (${art})` : ''} espera o Diretor`;
  if (contagem.fora === 0 && contagem.erros_objetivos === 0 && contagem.dentro > 0)
    return { ...base, estado: 'passou nos testes técnicos', texto: `${conta} (testes técnicos com as regras versão ${regras}).${outra}` };
  return { ...base, estado: 'medida', texto: `${conta} (regras versão ${regras}).${outra}` };
}
