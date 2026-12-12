// Bancada de Animação: o PEDIDO ao Godot e a COMPARAÇÃO com o que ele mediu (Entrega 4), na linha de comando.
// As contas são de pagina/esperado.js e pagina/comparar_godot.js (puras); aqui só ler, conferir e escrever arquivos.
//
//   node Tools/Bancada/cli.mjs godot-pedido --composicao AttackDual_903_903 [--quadros 0,6,8,9,14,24] [--saida <pasta>] [--json]
//        → <saida>/pedido.json e esperado.json (padrão: Tools/Bancada/saida/godot/<composição>/)
//        (--quadros todos: todos os quadros do clipe, de 0 ao último; F2-E4, para cobrir a vida inteira de um efeito)
//   node Tools/Bancada/cli.mjs comparar-godot <pasta> [--json]
//        → lê esperado.json e medido.json da pasta; escreve comparacao.json, comparacao.md e comparacao.html
//   node Tools/Bancada/cli.mjs comparar-a-mao <pasta> [--pasta <composições>] [--json]
//        → lê esperado.json, medido.json (composto) e medido_a_mao.json (o efeito feito à mão, medido no Godot); escreve
//          comparacao_a_mao.json e comparacao_a_mao.md com C1, C2 e C3 (F2-E4), cada uma com a sua contagem
// O contrato, campo a campo, está no LEIA.md ("Contrato bancada × Godot").

import { readFileSync, writeFileSync, mkdirSync, existsSync, statSync } from 'node:fs';
import { createHash } from 'node:crypto';
import path from 'node:path';
import * as L from './carregar.mjs';
import { lerComposicao, PASTA_REAL } from './composicoes.mjs';
import { FPS } from './pagina/golpe.js';
import * as E from './pagina/esperado.js';
import * as CG from './pagina/comparar_godot.js';
import { confereChaves, compararChaves } from './pagina/chaves_godot.js';

export const TOLERANCIAS = path.join(L.AQUI, 'perfis', 'tolerancias_godot.json');
const MAX_QUADROS = 24;
const escreve = (f, d) => writeFileSync(f, JSON.stringify(d, null, 1) + '\n');

/** A palavra que pede TODOS os quadros do clipe em --quadros (F2-E4). */
export const TODOS_OS_QUADROS = 'todos';
/**
 * "0,6,8" → [0, 6, 8], conferidos contra o número de quadros do clipe (n). Sem o texto: os quadros padrão (como sempre).
 * "todos" (F2-E4): os n quadros do clipe, de 0 a n − 1; é o único caso que passa do máximo da lista escrita à mão.
 */
export function lerQuadros(txt, n) {
  if (txt === undefined) return E.QUADROS_PADRAO.filter((k) => k < n);
  if (txt === TODOS_OS_QUADROS) return Array.from({ length: n }, (_, k) => k);
  if (typeof txt !== 'string' || !/^[0-9]{1,4}(,[0-9]{1,4})*$/.test(txt)) throw new Error('--quadros: números de quadro separados por vírgula (ex. 0,6,8,9,14,24), ou "todos"');
  const q = txt.split(',').map(Number);
  if (q.length > MAX_QUADROS) throw new Error(`--quadros: no máximo ${MAX_QUADROS}`);
  if (new Set(q).size !== q.length) throw new Error('--quadros: quadro repetido');
  const fora = q.filter((k) => k >= n);
  if (fora.length) throw new Error(`--quadros: o clipe tem os quadros 0 a ${n - 1} (fora: ${fora.join(', ')})`);
  return q;
}

/**
 * Gera o pedido e o esperado. op: { composicao, quadros (texto), saida, pasta (das composições, teste) }.
 * Devolve { pasta, pedido, esperado, arquivos, avisos }.
 */
export function gerarPedido(indice, op) {
  const comp = lerComposicao(op.composicao, { pasta: op.pasta });          // confere com composicao.js validar
  const caminho = path.resolve(op.pasta || PASTA_REAL, comp.nome + '.json');
  const bytes = readFileSync(caminho);
  const g = L.golpe(indice, { clipe: comp.clipe, direita: comp.armas.direita ?? null, esquerda: comp.armas.esquerda ?? null, modelo: 'jogo' });
  if (!g.toca) throw new Error(`${comp.clipe} é da postura "${g.postura || 'de base'}", as armas ${comp.armas.direita ?? '–'}/${comp.armas.esquerda ?? '–'} dão a postura "${g.m.postura || 'de base'}"`);
  const n = Math.round(g.ctx.duracao * FPS) + 1;
  const quadros = lerQuadros(op.quadros, n);
  const saida = path.resolve(op.saida || path.join(L.AQUI, 'saida', 'godot', comp.nome));
  const avisos = [];
  if (g.nome !== comp.nome_no_jogo) avisos.push(`a composição diz nome_no_jogo "${comp.nome_no_jogo}", o índice do jogo dá "${g.nome}" para ${comp.clipe}`);
  const ped = E.pedido(comp, { arquivo: { caminho, sha256: createHash('sha256').update(bytes).digest('hex') }, saida, quadros, fps: FPS, armas: comp.armas });
  const esp = E.esperado(g.ctx, comp, ped);
  mkdirSync(saida, { recursive: true });
  const arquivos = { pedido: path.join(saida, 'pedido.json'), esperado: path.join(saida, 'esperado.json') };
  escreve(arquivos.pedido, ped);
  escreve(arquivos.esperado, esp);
  return { pasta: saida, pedido: ped, esperado: esp, arquivos, avisos };
}

function lerJson(f, nome) {
  if (!existsSync(f)) throw new Error(`não há ${nome} em ${path.dirname(f)}`);
  try { return JSON.parse(readFileSync(f, 'utf8').replace(/^﻿/, '')); } catch (e) { throw new Error(`${nome} não é JSON: ${e.message}`); }
}
const IMAGEM = /^[A-Za-z0-9_.-]{1,120}\.png$/;

/** As trilhas do clipe no .glb do herói do jogo (pelo carregador da bancada): [{ osso, canal, tempos }]. */
export function trilhasDoGlb(clipe, modelo = 'jogo') {
  const h = L.heroi(modelo), c = h.clipes[clipe];
  if (!c) throw new Error(`o clipe ${clipe} não existe no modelo ${modelo}`);
  const out = [];
  for (const [no, canais] of c.canais) for (const [canal, [tempos]] of Object.entries(canais)) out.push({ osso: h.g.doc.nodes[no].name, canal, tempos: Array.from(tempos) });
  return out;
}
/** O chaves.json da pasta (opcional): { cmp, godot } ou { nota } sem o arquivo. Arquivo ruim → erro limpo. */
function chavesDaPasta(pasta, clipe) {
  const f = path.join(pasta, 'chaves.json');
  if (!existsSync(f)) return { nota: 'não há chaves.json na pasta' };
  const d = lerJson(f, 'chaves.json');
  const erro = confereChaves(d, clipe);
  if (erro) throw new Error(erro);
  const base = path.basename(String(d.modelo || ''));
  if (base !== path.basename(L.HEROIS.jogo)) throw new Error(`chaves.json: é do modelo "${d.modelo}", a bancada compara com ${path.basename(L.HEROIS.jogo)}`);
  return { cmp: compararChaves(trilhasDoGlb(clipe), d, FPS), godot: d };
}

/** Compara a pasta: { pasta, resultado, arquivos }. Erro de arquivo, formato ou versão → lança com o texto. */
export function compararPasta(pastaTxt, op = {}) {
  if (!pastaTxt) throw new Error('uso: comparar-godot <pasta com esperado.json e medido.json>');
  const pasta = path.resolve(pastaTxt);
  if (!existsSync(pasta) || !statSync(pasta).isDirectory()) throw new Error(`a pasta ${pasta} não existe`);
  const esp = lerJson(path.join(pasta, 'esperado.json'), 'esperado.json');
  let erro = CG.confereEsperado(esp);
  if (erro) throw new Error(erro);
  const med = lerJson(path.join(pasta, 'medido.json'), 'medido.json');
  erro = CG.confereMedido(med) || CG.confereMesmaGeracao(esp, med);
  if (erro) throw new Error(erro);
  const tol = lerJson(op.tolerancias || TOLERANCIAS, 'tolerancias_godot.json');
  erro = CG.confereTolerancias(tol);
  if (erro) throw new Error(erro);
  const chaves = chavesDaPasta(pasta, esp.clipe?.nome);
  const res = CG.comparar(esp, med, tol, { chaves });
  const porK = new Map(med.quadros.filter((q) => q && Number.isInteger(q.k)).map((q) => [q.k, q]));
  const imagens = esp.quadros.map((q) => {
    const b = `bancada_q${q.k}.png`, gm = porK.get(q.k)?.imagem;
    return { k: q.k, s: q.s, bancada: existsSync(path.join(pasta, b)) ? b : null, godot: typeof gm === 'string' && IMAGEM.test(gm) && existsSync(path.join(pasta, gm)) ? gm : null };
  });
  const info = { composicao: esp.composicao, esperado: 'esperado.json', medido: 'medido.json', versao_tolerancias: tol.versao };
  const corpo = { formato: CG.FORMATO_COMPARACAO, versao: CG.VERSAO_COMPARACAO, ok: true, composicao: esp.composicao, composicao_revisao: esp.composicao_revisao,
    tolerancias: { formato: tol.formato, versao: tol.versao }, contagem: res.contagem, texto_contagem: res.texto_contagem, registros: res.registros, imagens,
    nao_comparado: ['a mistura de clipes do jogo ao entrar no golpe', 'velocidade de ataque diferente de 1×', 'a alternância AttackDual/AttackDual2', 'o histórico vivo do rastro no jogo', 'a aparência (só o Diretor)'] };
  const arquivos = { json: path.join(pasta, 'comparacao.json'), md: path.join(pasta, 'comparacao.md'), html: path.join(pasta, 'comparacao.html') };
  escreve(arquivos.json, corpo);
  writeFileSync(arquivos.md, CG.textoDaComparacao(res, info));
  writeFileSync(arquivos.html, CG.paginaDaComparacao(res, info, imagens));
  return { pasta, resultado: corpo, arquivos };
}

// ==== F2-E4: as três comparações com o efeito feito à mão (comparar-a-mao) ====================================================
/**
 * Compara a pasta com o efeito FEITO À MÃO: { pasta, resultado, arquivos }. Lê esperado.json, medido.json (o modo composto)
 * e medido_a_mao.json, mais a composição gravada (pelo nome do esperado; op.pasta troca a pasta das composições), que tem
 * de ser a MESMA do pedido (sha256 dos bytes). Grava comparacao_a_mao.json e comparacao_a_mao.md com C1 (bancada ×
 * composto, a conta de sempre), C2 (composto × feito à mão) e C3 (bancada × feito à mão). Erro de arquivo, de formato,
 * de versão ou de geração → lança com o texto. Sem nota agregada: cada comparação tem a sua contagem.
 */
export function compararAMao(pastaTxt, op = {}) {
  if (!pastaTxt) throw new Error('uso: comparar-a-mao <pasta com esperado.json, medido.json e medido_a_mao.json>');
  const pasta = path.resolve(pastaTxt);
  if (!existsSync(pasta) || !statSync(pasta).isDirectory()) throw new Error(`a pasta ${pasta} não existe`);
  const esp = lerJson(path.join(pasta, 'esperado.json'), 'esperado.json');
  let erro = CG.confereEsperado(esp);
  if (erro) throw new Error(erro);
  const med = lerJson(path.join(pasta, 'medido.json'), 'medido.json');
  erro = CG.confereMedido(med) || CG.confereMesmaGeracao(esp, med);
  if (erro) throw new Error(erro);
  const mao = lerJson(path.join(pasta, 'medido_a_mao.json'), 'medido_a_mao.json');
  erro = CG.confereMedidoAMao(mao);
  if (erro) throw new Error(erro);
  const tol = lerJson(op.tolerancias || TOLERANCIAS, 'tolerancias_godot.json');
  erro = CG.confereTolerancias(tol) || CG.confereToleranciasAMao(tol);
  if (erro) throw new Error(erro);
  // a composição: o que os arquivos por quadro não trazem (malha do catálogo, material, alcance da luz, faíscas)
  const comp = lerComposicao(esp.composicao, { pasta: op.pasta });
  const sha = createHash('sha256').update(readFileSync(path.resolve(op.pasta || PASTA_REAL, comp.nome + '.json'))).digest('hex');
  if (sha !== esp.composicao_sha256) throw new Error(`a composição ${comp.nome} gravada não é a do esperado.json (sha256 ${sha.slice(0, 12)}… no disco, ${String(esp.composicao_sha256).slice(0, 12)}… no esperado): gere o pedido de novo e rode o Godot de novo`);
  const ac = esp.clipe?.acerto_fracao, T = esp.clipe?.duracao_s;
  const ctx = CG.contextoDaComposicao(comp, { acerto_s: typeof ac === 'number' && typeof T === 'number' ? ac * T : null });
  const c1 = CG.comparar(esp, med, tol, { chaves: chavesDaPasta(pasta, esp.clipe?.nome) });
  const B = CG.ladoAMao(mao);
  const malhas = mao.malhas_da_composicao && typeof mao.malhas_da_composicao === 'object' ? mao.malhas_da_composicao : null;
  const ladoC = CG.ladoComposto(med, ctx, malhas), ladoB = CG.ladoDaBancada(esp, ctx);
  const c2 = CG.compararLados(ladoC, B, tol.a_mao, ctx);
  const c3 = CG.compararLados(ladoB, B, tol.a_mao, ctx);
  // F2-E5: de onde veio o material de cada lado da composição, dito na saída (nó, composição ou padrões do material)
  const materialDe = (lado) => {
    const m = CG.materialDoLado(lado), partes = Object.entries(m).filter(([, ids]) => ids.length).map(([de, ids]) => `${ids.length} peça(s) com ${CG.MATERIAL_DE[de]} (${ids.join(', ')})`);
    return { ...m, texto: partes.length ? partes.join('; ') + '.' : 'nenhuma peça com material.' };
  };
  const corpo = { formato: CG.FORMATO_COMPARACAO_A_MAO, versao: CG.VERSAO_COMPARACAO_A_MAO, ok: true, composicao: esp.composicao, composicao_revisao: esp.composicao_revisao,
    composicao_sha256: esp.composicao_sha256, tolerancias: { formato: tol.formato, versao: tol.versao, bloco: 'a_mao' },
    condicoes: { alvo_m: ctx.alvo_m, velocidade_do_golpe: 1, qualidade: 'Alto', feito_a_mao: B.declarado },
    caixa_da_malha_do_lado_composto: malhas ? 'a da malha que o adaptador monta no Godot (malhas_da_composicao do medido_a_mao.json)' : 'a do catálogo da bancada (o medido_a_mao.json não traz malhas_da_composicao)',
    material_do_lado_composto: materialDe(ladoC), material_do_lado_da_bancada: materialDe(ladoB),
    C1: { lados: ['bancada', 'composto no Godot'], contagem: c1.contagem, texto_contagem: c1.texto_contagem, registros: c1.registros },
    C2: c2, C3: c3,
    lacunas: CG.lacunasDasComparacoes({ C2: c2, C3: c3 }),
    nao_prova: ['a aparência (material, raio-x, partícula em voo): só o Diretor', 'outra distância de alvo (vale para a da composição)', 'outra velocidade do golpe (vale a 1×)',
      'que o jogo toque o efeito composto (essa é a prova da chave MU_HABILIDADE_COMPOSTA, no teste dentro do jogo; sem a chave o efeito do jogo continua o feito à mão)', 'que o efeito esteja aprovado: reproduzir em números não é aprovação',
      ...(CG.materialDoLado(ladoC).catalogo.length
        ? ['os parâmetros do material que o adaptador montou, nas peças em que o medido.json não traz o material lido do nó: aí o material do lado composto na C2 vem dos padrões do material (MATERIAL_DO_CATALOGO), e a grandeza mede "padrões × jogo"'] : []),
      'alvo em outro nível (L12) e alcance menor que 1,45 m (o feito à mão encurta a lança; a composta não)',
      'as fotos do feito à mão (a_mao_q*.png, folha_a_mao.png) saem sem faíscas (o relógio do efeito fica parado para medir; no jogo elas existem) e sem rastro (L10): a diferença a olho entre as folhas não é do efeito'] };
  const arquivos = { json: path.join(pasta, 'comparacao_a_mao.json'), md: path.join(pasta, 'comparacao_a_mao.md') };
  escreve(arquivos.json, corpo);
  writeFileSync(arquivos.md, CG.textoDaComparacaoAMao(corpo));
  return { pasta, resultado: corpo, arquivos };
}

// ==== o efeito das chaves retiradas em todos os clipes do herói (chaves-heroi) ==================================================
import * as EC from './pagina/efeito_chaves.js';
import { golpesDoModelo } from './pagina/perfis.js';

export const PASTA_VALIDACAO = path.join(L.AQUI, 'saida', 'godot', 'AttackDual_903_903');
export const TOLERANCIA_VALIDACAO_M = 0.002;          // ~2 mm: pedido do coordenador para aceitar a reconstrução

/**
 * Valida a reconstrução contra a execução REAL da Entrega 4 (AttackDual 903/903): nos mesmos instantes das amostras da fita,
 * o afastamento reconstruído (base e ponta de cada espada) contra a diferença medida no Godot (medido − esperado).
 */
/**
 * O critério da validação (puro): cada lado { reconstruido_m, real_m, diferenca_m, quadro_reconstruido, quadro_real } bate
 * se a diferença ≤ tolerância E, quando o maior dos dois passa do piso (a própria tolerância), o quadro do máximo é o mesmo;
 * abaixo do piso os dois já batem em valor e o quadro de um afastamento ~0 é arbitrário. Marca quadro_conta em cada lado.
 */
export function julgarValidacao(lados, tol = TOLERANCIA_VALIDACAO_M) {
  for (const x of Object.values(lados)) x.quadro_conta = Math.max(x.reconstruido_m, x.real_m) > tol;
  return Object.values(lados).every((x) => x.diferenca_m <= tol && (!x.quadro_conta || x.quadro_reconstruido === x.quadro_real));
}
export function validarReconstrucao(indice, godotAttackDual, pasta = PASTA_VALIDACAO) {
  const fe = path.join(pasta, 'esperado.json'), fm = path.join(pasta, 'medido.json');
  if (!godotAttackDual) return { ok: false, conferida: false, texto: 'NÃO conferida: o AttackDual não está na lista de clipes.' };
  if (!existsSync(fe) || !existsSync(fm)) return { ok: false, conferida: false, texto: `NÃO conferida: falta esperado.json ou medido.json em ${pasta}.` };
  const esp = lerJson(fe, 'esperado.json'), med = lerJson(fm, 'medido.json');
  const erro = CG.confereEsperado(esp) || CG.confereMedido(med) || CG.confereMesmaGeracao(esp, med);
  if (erro) return { ok: false, conferida: false, texto: 'NÃO conferida: ' + erro };
  const g = L.golpe(indice, { clipe: 'AttackDual', direita: 903, esquerda: 903 });
  const sk = g.h.sk, clip = g.h.clipes.AttackDual, toca = EC.tocadorGodot(sk, godotAttackDual);
  const pt = (w, l, p) => posicaoArma(sk, w, g.armas, l, p);
  const d = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
  const lados = {};
  for (const [id, l] of [['rastro_dir', 'direita'], ['rastro_esq', 'esquerda']]) {
    const rec = { m: 0 }, real = { m: 0 };
    for (const q of esp.quadros) {
      const mq = med.quadros.find((x) => x.k === q.k), fs = q.fitas[id], fmq = mq?.fitas?.[id];
      if (!Array.isArray(fs) || !Array.isArray(fmq)) continue;
      fs.forEach((a, i) => {
        const wg = sk.fk(toca(a.s)), wb = sk.fk(sk.sample(clip, a.s));
        const v = Math.max(d(pt(wg, l, 'base'), pt(wb, l, 'base')), d(pt(wg, l, 'ponta'), pt(wb, l, 'ponta')));
        if (v > rec.m) Object.assign(rec, { m: v, s: a.s, quadro: Math.round(a.s * FPS) });
        const b = fmq[i];
        if (b) { const r = Math.max(d(a.base, b.base), d(a.ponta, b.ponta)); if (r > real.m) Object.assign(real, { m: r, s: a.s, quadro: Math.round(a.s * FPS) }); }
      });
    }
    lados[l] = { reconstruido_m: rec.m, real_m: real.m, diferenca_m: Math.abs(rec.m - real.m), quadro_reconstruido: rec.quadro, quadro_real: real.quadro };
  }
  // o quadro do máximo só conta quando o máximo passa da tolerância: abaixo dela os dois lados já batem em valor, e o
  // quadro onde fica um afastamento ~0 é arbitrário (ruído de float). O piso é a própria tolerância, um número só.
  const ok = julgarValidacao(lados);
  const bytes = readFileSync(fm);
  const medido = { arquivo: (path.resolve(fm).startsWith(L.AQUI + path.sep) ? path.relative(L.AQUI, fm) : path.resolve(fm)).split(path.sep).join('/'), sha256: createHash('sha256').update(bytes).digest('hex'),
    modificado: statSync(fm).mtime.toISOString(), versao_godot: med.versao_godot ?? null };
  const cm = (x) => (x * 100).toFixed(3).replace('.', ',');
  const q = (x) => (x.quadro_conta ? `quadro ${x.quadro_reconstruido} × ${x.quadro_real}` : `quadro não comparado: abaixo de ${TOLERANCIA_VALIDACAO_M * 1000} mm o quadro do máximo é arbitrário`);
  const texto = `${ok ? 'CONFERIDA' : 'NÃO BATE — a tabela NÃO é confiável'}: espada direita ${cm(lados.direita.reconstruido_m)} cm reconstruído × ${cm(lados.direita.real_m)} cm medido no Godot (${q(lados.direita)}); esquerda ${cm(lados.esquerda.reconstruido_m)} × ${cm(lados.esquerda.real_m)} cm (${q(lados.esquerda)}); tolerância ${TOLERANCIA_VALIDACAO_M * 1000} mm, nos instantes das amostras da fita da execução real. Medido: ${medido.arquivo}, sha256 ${medido.sha256.slice(0, 12)}…, gravado em ${medido.modificado}${medido.versao_godot ? `, Godot ${medido.versao_godot}` : ''}.`;
  return { ok, conferida: true, lados, tolerancia_m: TOLERANCIA_VALIDACAO_M, piso_do_quadro_m: TOLERANCIA_VALIDACAO_M, medido, pasta, texto };
}
const posicaoArma = (sk, w, armas, lado, ponto) => EC_posicao({ tipo: 'arma', arma: lado, ponto }, sk, w, armas).p.map((x) => x * EC_ESCALA);
import { posicao as EC_posicao, ESCALA as EC_ESCALA } from './pagina/ancoras.js';

/** O comando chaves-heroi: lê a pasta (lista + um json por clipe), mede e grava efeito.json e efeito.md nela. */
export function efeitoHeroi(indice, pastaTxt, op = {}) {
  if (!pastaTxt) throw new Error('uso: chaves-heroi <pasta com _lista.json e um <clipe>.json por clipe>');
  const pasta = path.resolve(pastaTxt);
  if (!existsSync(pasta) || !statSync(pasta).isDirectory()) throw new Error(`a pasta ${pasta} não existe`);
  const lista = lerJson(path.join(pasta, '_lista.json'), '_lista.json');
  let erro = EC.confereLista(lista);
  if (erro) throw new Error(erro);
  if (path.basename(String(lista.modelo || '')) !== path.basename(L.HEROIS.jogo)) throw new Error(`_lista.json: é do modelo "${lista.modelo}", a bancada mede ${path.basename(L.HEROIS.jogo)}`);
  const h = L.heroi('jogo');
  const golpes = new Map(golpesDoModelo(indice.aparencia, Object.keys(h.clipes)).map((x) => [x.clipe, x.postura]));
  const lidos = new Map();
  for (const c of lista.clipes) {                           // confere tudo antes de medir: erro limpo, nada gravado
    if (!h.clipes[c]) throw new Error(`o clipe ${c} da lista não existe no ${path.basename(L.HEROIS.jogo)}`);
    const d = lerJson(path.join(pasta, c + '.json'), c + '.json');
    erro = EC.confereClipeComValores(d, c);
    if (erro) throw new Error(erro);
    lidos.set(c, d);
  }
  const clipes = [];
  for (const [c, d] of lidos) {
    let armas = null, ids = null;
    if (golpes.has(c)) {
      const postura = golpes.get(c), [dir, esq] = L.ARMAS_DA_POSTURA[postura] ?? L.ARMAS_DA_POSTURA[''];
      const g = L.golpe(indice, { clipe: c, direita: dir, esquerda: esq });
      if (g.m.postura !== postura) throw new Error(`${c}: as armas ${dir}/${esq} dão a postura "${g.m.postura}", o clipe é de "${postura}"`);
      armas = g.armas; ids = { direita: dir, esquerda: esq };
    }
    const e = EC.efeitoNoClipe({ sk: h.sk, clip: h.clipes[c], godot: d, armas, fps: FPS });
    const registros = Object.entries(e.pontos).map(([p, x]) => ({ metrica: 'chaves.afastamento', id: p, valor: x.max_m, unidade: 'm', esperado: null, tolerancia: null,
      classe: 'medida', gravidade: null, estado: 'sem referência', velocidade_do_golpe: e.velocidade_do_golpe, evidencia: { s: x.s, quadro: x.quadro, max_nos_quadros_inteiros_m: x.max_quadros_m, quadro_inteiro: x.quadro_max_quadros, acima_1cm_s: x.acima_s }, sugestao: null, origem: 'medida' }));
    clipes.push({ clipe: c, golpe: golpes.has(c), armas: ids, duracao_s: e.duracao_s,
      chaves: { total_glb: e.chaves.total_glb, total_godot: e.chaves.total_godot, retiradas: e.chaves.retiradas, a_mais: e.chaves.a_mais, trilhas_afetadas: e.chaves.trilhas.length,
        por_trilha: e.chaves.trilhas.map((t) => ({ osso: t.osso, canal: t.canal, quadros: t.faltam.map((f) => f.quadro) })), trilhas_ausentes: e.chaves.ausentes.length },
      valores: e.valores, a_mais: e.a_mais, tocador: e.tocador, pontos: e.pontos, maior: e.maior, acima_1cm_s: e.acima_1cm_s, so_chaves: e.so_chaves, so_interpolacao: e.so_interpolacao, registros });
  }
  const validacao = validarReconstrucao(indice, lidos.get('AttackDual') || null, op.validacao || PASTA_VALIDACAO);
  const V = clipes.reduce((a, c) => {
    if (c.valores.rotacao_max_graus > a.rotacao_max_graus) { a.rotacao_max_graus = c.valores.rotacao_max_graus; a.onde_rotacao = `${c.clipe}, ${c.valores.onde.rotacao?.osso}`; }
    a.posicao_max_mm = Math.max(a.posicao_max_mm, c.valores.posicao_max_mm); a.escala_max = Math.max(a.escala_max, c.valores.escala_max);
    a.com_sinal_trocado += c.valores.com_sinal_trocado; a.comparadas += c.valores.comparadas; return a;
  }, { rotacao_max_graus: 0, onde_rotacao: '–', posicao_max_mm: 0, escala_max: 0, com_sinal_trocado: 0, comparadas: 0 });
  const ef = {
    formato: EC.FORMATO_EFEITO, versao: EC.VERSAO_EFEITO, ok: true, modelo: lista.modelo, versao_godot: lista.versao_godot ?? null, data: L.hoje(),
    velocidade_do_golpe: EC.VELOCIDADE_MEDIDA,
    confiavel: validacao.ok, validacao, valores: V, resumo: EC.resumoDoEfeito(clipes),
    suposicoes: [
      'tocador do Godot reconstruído: entre as chaves que ele guardou, rotação por slerp e posição/escala linear (interpolacao 1); 0 = a chave anterior; antes da primeira e depois da última, a chave da ponta (sugerido pela execução real da E4, não lido no código do Godot)',
      'trilha que o Godot não tem = a pose de descanso do osso (o TRS do nó no .glb)',
      'o .glb pela conta da bancada (glb.js sample: a mesma lei, slerp na rotação, desde a correção de fidelidade)',
      'os valores do Godot são os da importação do jogo: a pasta .godot/imported da cópia de teste é uma junção para a do jogo (conferido pelo coordenador)',
      'pontos: juntas RightHand/LeftHand (punhos), RightFoot/LeftFoot, Head, Hips; nos golpes, a ponta da lâmina com a arma padrão da postura (uma mão e duas armas 903, duas mãos 904)',
      'grade de 1/120 s; "tempo acima de 1 cm" é contado na grade (resolução 8,3 ms); 1 cm é o limiar pedido, não um limite de qualidade',
      'tempos em s do clipe a 1× (velocidade_do_golpe: 1): com o golpe a v×, cada tempo daqui dura ÷ v em tempo real; a distância não muda',
    ],
    clipes,
  };
  const arquivos = { json: path.join(pasta, 'efeito.json'), md: path.join(pasta, 'efeito.md') };
  escreve(arquivos.json, ef);
  let md = EC.textoDoEfeito(ef);
  if (!validacao.ok) md = md.replace('# Efeito das chaves', '# ATENÇÃO: reconstrução NÃO validada — tabela não confiável\n\n# Efeito das chaves');
  writeFileSync(arquivos.md, md);
  return { pasta, efeito: ef, arquivos };
}
