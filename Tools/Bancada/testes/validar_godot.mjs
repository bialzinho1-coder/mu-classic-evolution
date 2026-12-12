// Bancada de Animação, Entrega 4: o PEDIDO ao Godot, os NÚMEROS ESPERADOS e a COMPARAÇÃO com o medido. Não precisa do
// Godot: o "medido" é o esperado copiado (e perturbado). Nada é gravado no repositório (pasta temporária).
//
//   node Tools/Bancada/testes/validar_godot.mjs

import { mkdtempSync, rmSync, readFileSync, writeFileSync, readdirSync, statSync, existsSync, unlinkSync, mkdirSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import os from 'node:os';
import path from 'node:path';
import * as L from '../carregar.mjs';
import { gerarPedido, compararPasta, lerQuadros, TOLERANCIAS, trilhasDoGlb, efeitoHeroi, julgarValidacao, validarReconstrucao, TOLERANCIA_VALIDACAO_M } from '../godot.mjs';
import * as EC from '../pagina/efeito_chaves.js';
import { ESCALA } from '../pagina/ancoras.js';
import { nomeNoGodot, ossoDoCaminho, compararChaves, confereChaves, TIPOS, textoDasContagens } from '../pagina/chaves_godot.js';
import * as E from '../pagina/esperado.js';
import * as CG from '../pagina/comparar_godot.js';
import { vistaDoLado, projetar, caixaDoBoneco, VISTA_PADRAO } from '../pagina/vista.js';
import { sorteio } from '../pagina/rajada.js';
import { slerp, valorNaTrilha, poseNosOssos, trs } from '../pagina/glb.js';

let falhas = 0;
const confere = (nome, ok, det = '') => { console.log(`${ok ? 'OK  ' : 'FALHOU'} ${nome}${!ok && det ? ' — ' + det : ''}`); if (!ok) falhas++; };
const copia = (x) => JSON.parse(JSON.stringify(x));
const hashPasta = (p) => {
  const h = createHash('sha256');
  const visita = (d) => { if (!existsSync(d)) return; for (const f of readdirSync(d).sort()) { const q = path.join(d, f); if (statSync(q).isDirectory()) visita(q); else { h.update(path.relative(p, q)); h.update(readFileSync(q)); } } };
  if (existsSync(p) && statSync(p).isFile()) h.update(readFileSync(p)); else visita(p);
  return h.digest('hex');
};
const cli = (args) => { const r = spawnSync('node', [path.join(L.AQUI, 'cli.mjs'), ...args], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }); return { code: r.status, out: r.stdout, err: r.stderr }; };
const reais = Object.fromEntries(['composicoes', 'perfis', 'referencias', 'aprovacoes.json'].map((x) => [x, hashPasta(path.join(L.AQUI, x))]));
const tmp = mkdtempSync(path.join(os.tmpdir(), 'bancada_godot_'));
const NOME = 'AttackDual_903_903';
const indice = L.lerIndice();

try {
  // ==== 1. pedido e esperado ================================================================================================
  console.log('== 1. pedido e esperado');
  const pasta = path.join(tmp, 'g');
  const r1 = gerarPedido(indice, { composicao: NOME, saida: pasta });
  const b1 = { p: readFileSync(r1.arquivos.pedido), e: readFileSync(r1.arquivos.esperado) };
  const r2 = gerarPedido(indice, { composicao: NOME, saida: pasta });
  const b2 = { p: readFileSync(r2.arquivos.pedido), e: readFileSync(r2.arquivos.esperado) };
  confere('determinismo: duas gerações dão pedido.json igual byte a byte', b1.p.equals(b2.p));
  confere('determinismo: duas gerações dão esperado.json igual byte a byte', b1.e.equals(b2.e));
  const ped = JSON.parse(b1.p), esp = JSON.parse(b1.e);
  confere('pedido: formato e versão', ped.formato === 'bancada-pedido-godot' && ped.versao === 1 && ped.ok === true);
  confere('pedido: clipe AttackDual, nome no jogo Attack, armas 903/903', ped.clipe === 'AttackDual' && ped.nome_no_jogo === 'Attack' && ped.armas.direita === 903 && ped.armas.esquerda === 903);
  confere('pedido: quadros padrão [0,6,8,9,14,24], fps 30, passo 1/120', JSON.stringify(ped.quadros) === '[0,6,8,9,14,24]' && ped.fps === 30 && ped.passo === 1 / 120);
  confere('pedido: composição por caminho absoluto, com o hash dos bytes', path.isAbsolute(ped.composicao) && ped.composicao_sha256 === createHash('sha256').update(readFileSync(ped.composicao)).digest('hex'));
  confere('pedido: saída absoluta', path.isAbsolute(ped.saida) && path.resolve(ped.saida) === path.resolve(pasta));
  confere('pedido: câmera 1600 × 900, fov vertical 45', ped.camera.largura === 1600 && ped.camera.altura === 900 && ped.camera.fov_vertical_graus === 45);
  confere('esperado: formato e versão; nós no fim 0; imagem null', esp.formato === 'bancada-esperado' && esp.versao === 1 && esp.nos_de_efeito_no_fim === 0 && esp.quadros.every((q) => q.imagem === null));
  const s1 = sorteio(1), oito = Array.from({ length: 8 }, () => s1());
  confere('esperado: os 8 primeiros valores do mulberry32 (semente 1)', JSON.stringify(esp.sorteio_semente_1) === JSON.stringify(oito) && oito.every((x) => Number.isInteger(x * 4294967296)));
  confere('esperado: s = min(k/30, duração) em cada quadro', esp.quadros.every((q) => q.s === Math.min(q.k / 30, esp.clipe.duracao_s)));
  confere('esperado: acerto da composição 0,32', esp.clipe.acerto_fracao === 0.32);
  const q8 = esp.quadros.find((q) => q.k === 8), q9 = esp.quadros.find((q) => q.k === 9);
  confere('esperado: no quadro 8 a rajada da direita já disparou e a da esquerda não', q8.rajadas.rajada_dir.vivas > 0 && q8.rajadas.rajada_esq.vivas === 0);
  confere('esperado: as partículas vivas = a lista, [x, y, z, tam]', esp.quadros.every((q) => Object.values(q.rajadas).every((r) => r.erro || (r.vivas === r.particulas.length && r.particulas.every((p) => p.length === 4)))));
  confere('esperado: fitas com amostras em ordem de s e alfa em [0, 1]', esp.quadros.every((q) => Object.values(q.fitas).every((f) => Array.isArray(f) && f.every((a, i) => a.alfa >= 0 && a.alfa <= 1 && (i === 0 || a.s > f[i - 1].s)))));
  confere('esperado: âncoras e tela de todas as âncoras da composição', esp.quadros.every((q) => Object.keys(q.ancoras).length === 7 && Object.keys(q.tela).length === 7));
  // a tela prova a câmera: o alvo da câmera cai no meio da imagem; o peito do boneco não se mexe entre quadros
  const meio = projetar(ped.camera, ped.camera.alvo);
  confere('projeção: o alvo da câmera cai no meio da imagem (800, 450)', Math.abs(meio[0] - 800) < 1e-9 && Math.abs(meio[1] - 450) < 1e-9);
  confere('projeção: ponto atrás da câmera dá null', projetar(ped.camera, [ped.camera.posicao[0], ped.camera.posicao[1], ped.camera.posicao[2] + 1]) === null);
  confere('projeção: +X (frente) vai para a direita da imagem na vista do lado direito', projetar(ped.camera, [2, 1, 0])[0] > projetar(ped.camera, [0, 1, 0])[0]);
  confere('esperado: o peito do alvo fica no mesmo px em todos os quadros', esp.quadros.every((q) => JSON.stringify(q.tela.alvo_peito) === JSON.stringify(esp.quadros[0].tela.alvo_peito)));

  // ==== 2. vista.js ==========================================================================================================
  console.log('== 2. vista.js');
  const vp = vistaDoLado({ fov: 45, aspecto: 1, alvo: null });
  confere('vista sem alvo = a vista padrão da página (alvo 0,95; 3,6 m; +0,15)', JSON.stringify(vp.alvo) === JSON.stringify([0, VISTA_PADRAO.alvo_y, 0]) && vp.posicao[2] === 3.6 && vp.posicao[1] === 0.95 + 0.15);
  const alvo = { tipo: 'boneco', ligado: true, distancia: { valor: 2 }, lateral: { valor: 0 }, altura: { valor: 1.8 }, raio: { valor: 0.3 } };
  const cx = caixaDoBoneco(alvo);
  confere('caixa do boneco: ±1,05 × raio, do chão à altura', Math.abs(cx.min[0] - 1.685) < 1e-12 && Math.abs(cx.max[0] - 2.315) < 1e-12 && cx.max[1] === 1.8);
  confere('caixa do boneco desligado: null', caixaDoBoneco({ ...alvo, ligado: false }) === null);
  const vl = vistaDoLado({ fov: 45, aspecto: 16 / 9, alvo });
  confere('vista com alvo: a câmera olha para -Z (do lado direito), na altura do centro', vl.posicao[0] === vl.alvo[0] && vl.posicao[1] === vl.alvo[1] && vl.posicao[2] > 0 && vl.alvo[2] === 0);
  confere('o pedido usa a vista com o alvo da composição', JSON.stringify([ped.camera.posicao, ped.camera.alvo]) === JSON.stringify([vl.posicao, vl.alvo]));

  // ==== 3. comparação ========================================================================================================
  console.log('== 3. comparação');
  const tol = JSON.parse(readFileSync(TOLERANCIAS, 'utf8'));
  confere('tolerâncias: formato, versão e todas com origem "proposta"', CG.confereTolerancias(tol) === null && Object.values(tol.tolerancias).every((t) => t.origem === 'proposta'));
  const semUma = copia(tol); delete semUma.tolerancias.tela;
  confere('tolerâncias sem uma métrica: erro claro', /"tela" sem valor/.test(CG.confereTolerancias(semUma) || ''));
  const medidoDe = (e) => { const m = copia(e); m.formato = 'godot-medido'; m.clipe.acerto_regra = m.clipe.acerto_fracao; delete m.fim_s; m.quadros.forEach((q) => { q.imagem = `godot_q${q.k}.png`; }); return m; };
  const base = medidoDe(esp);
  const r0 = CG.comparar(esp, base, tol);
  const nArt = r0.registros.filter((r) => r.classe === 'avaliação artística').length;
  confere('medido igual ao esperado: tudo dentro, só 1 artístico e as chaves "não comparado"', r0.contagem.fora === 0 && r0.contagem.dentro === r0.registros.length - 2 && nArt === 1 && r0.contagem.nao_comparadas === 1 && r0.contagem.sem_valor === 0, JSON.stringify(r0.contagem));
  confere('sem chaves.json: registro "não comparado: chaves do clipe importado"', r0.registros.some((r) => r.metrica === 'godot.chaves' && r.estado === 'não comparado' && /chaves_do_clipe\.gd/.test(r.sugestao)));
  // as do clarão (F2-E2) só aparecem com clarão na composição: testes/validar_f2e1e2.mjs
  confere('todas as métricas do catálogo aparecem (fora as de chaves, as do clarão e as da peça, que esta composição não tem)', Object.keys(CG.METRICAS_GODOT).filter((k) => !/chaves|clarao|peca/.test(k)).every((k) => r0.registros.some((r) => r.metrica === k)) && !r0.registros.some((r) => /clarao|peca/.test(r.metrica)));
  confere('esperado traz o sha256 da composição e os lados', esp.composicao_sha256 === ped.composicao_sha256 && esp.lados.trilhas.rastro_dir === 'direita' && esp.lados.trilhas.rajada_esq === 'esquerda' && esp.lados.ancoras.alvo_peito === null);
  confere('registro no formato da bancada', r0.registros.every((r) => ['metrica', 'valor', 'esperado', 'tolerancia', 'gravidade', 'classe', 'evidencia', 'sugestao', 'origem', 'estado'].every((c) => c in r)));
  confere('sem nota agregada', !('nota' in r0) && !JSON.stringify(r0.contagem).includes('nota'));
  const art = r0.registros.find((r) => r.classe === 'avaliação artística');
  confere('aparência: um registro artístico, sem número, só o Diretor', art.valor === null && art.estado === 'só o Diretor');

  const dir = (v, d) => { const x = [v[0], v[1] + d, v[2]], l = Math.hypot(...x); return x.map((y) => y / l); };
  const qd = (m, k) => m.quadros.find((q) => q.k === k);
  const casos = [
    ['godot.duracao', (m) => { m.clipe.duracao_s += 0.002; }],
    ['godot.acerto_composicao', (m) => { m.clipe.acerto_fracao += 0.01; }],
    ['godot.acerto_regra', (m) => { m.clipe.acerto_regra += 0.01; }],
    ['godot.sorteio', (m) => { m.sorteio_semente_1[3] += 1 / 4294967296; }],
    ['godot.eixo_lamina', (m) => { m.eixos.direita.ponta[1] += 0.002; }],
    ['godot.ancora', (m) => { qd(m, 8).ancoras.mao_dir[0] += 0.006; }],
    ['godot.tela', (m) => { qd(m, 8).tela.mao_dir[0] += 3; }],
    ['godot.fita_amostras', (m) => { qd(m, 8).fitas.rastro_dir.pop(); }],
    ['godot.fita_ponto', (m) => { qd(m, 8).fitas.rastro_dir[3].ponta[2] += 0.02; }],
    ['godot.fita_s', (m) => { qd(m, 8).fitas.rastro_dir[3].s += 0.001; }],
    ['godot.fita_alfa', (m) => { qd(m, 8).fitas.rastro_dir[3].alfa += 0.002; }],
    ['godot.rajada_instante', (m) => { qd(m, 9).rajadas.rajada_dir.disparo_s += 0.001; }],
    ['godot.rajada_ponto', (m) => { qd(m, 9).rajadas.rajada_dir.p[0] += 0.02; }],
    ['godot.rajada_direcao', (m) => { const r = qd(m, 9).rajadas.rajada_dir; r.dir = dir(r.dir, 0.05); }],
    ['godot.particulas_vivas', (m) => { const r = qd(m, 9).rajadas.rajada_dir; r.vivas -= 1; r.particulas.pop(); }],
    ['godot.particula_posicao', (m) => { qd(m, 9).rajadas.rajada_dir.particulas[2][0] += 0.02; }],
    ['godot.particula_tamanho', (m) => { qd(m, 9).rajadas.rajada_dir.particulas[2][3] += 0.002; }],
    ['godot.quadros', (m) => { m.quadros = m.quadros.filter((q) => q.k !== 14); }],
    ['godot.nos_no_fim', (m) => { m.nos_de_efeito_no_fim = 1; }],
  ];
  for (const [metrica, mexe] of casos) {
    const m = copia(base); mexe(m);
    const r = CG.comparar(esp, m, tol);
    const fora = r.registros.filter((x) => x.estado === 'fora');
    const certo = fora.length > 0 && fora.every((x) => x.metrica === metrica);
    confere(`acima da tolerância: "fora" só em ${metrica}`, certo, fora.map((x) => x.metrica + '|' + x.id).join(', ') || 'nada fora');
  }
  confere('a métrica fora traz sugestão e a classe da tolerância', (() => { const m = copia(base); m.nos_de_efeito_no_fim = 2; const x = CG.comparar(esp, m, tol).registros.find((y) => y.metrica === 'godot.nos_no_fim'); return x.estado === 'fora' && x.classe === 'erro objetivo' && x.gravidade === 2 && !!x.sugestao; })());
  // abaixo da tolerância continua dentro (o ponto do disparo puxa as partículas junto: só o excesso conta)
  const abaixo = [
    (m) => { qd(m, 8).ancoras.mao_dir[0] += 0.004; },
    (m) => { qd(m, 8).tela.mao_dir[0] += 1.5; },
    (m) => { const r = qd(m, 9).rajadas.rajada_dir; r.p[0] += 0.005; r.particulas.forEach((p) => { p[0] += 0.005; }); },
    (m) => { const r = qd(m, 9).rajadas.rajada_dir; r.p[0] += 0.009; r.particulas[1][0] += 0.018; },
  ];
  confere('abaixo da tolerância: continua tudo dentro', abaixo.every((mexe) => { const m = copia(base); mexe(m); return CG.comparar(esp, m, tol).contagem.fora === 0; }));
  // ---- correções do QA: geração, erro nos dois lados, NaN, k como texto ----
  for (const [campo, mexe] of [['composicao_sha256', (m) => { m.composicao_sha256 = 'f'.repeat(64); }], ['composicao_revisao', (m) => { m.composicao_revisao = 2; }],
    ['composicao', (m) => { m.composicao = 'Outra'; }], ['clipe.nome', (m) => { m.clipe.nome = 'AttackDual2'; }]]) {
    const m = copia(base); mexe(m);
    confere(`medido de outra geração (${campo}): recusa dizendo o campo`, new RegExp(`outra geração: ${campo.replace('.', '\\.')} `).test(CG.confereMesmaGeracao(esp, m) || ''));
  }
  confere('esperado sem sha256: recusa (gerar de novo)', /sem composicao_sha256/.test(CG.confereMesmaGeracao({ ...esp, composicao_sha256: undefined }, base) || ''));
  {
    const e2 = copia(esp), m2 = copia(base);
    qd(e2, 8).fitas.rastro_dir = { erro: 'âncora que não resolve' }; qd(m2, 8).fitas.rastro_dir = { erro: 'osso não achado' };
    qd(e2, 9).rajadas.rajada_esq = { erro: 'contato pede o alvo ligado' }; qd(m2, 9).rajadas.rajada_esq = { erro: 'sem alvo' };
    const r = CG.comparar(e2, m2, tol);
    const nf = r.registros.find((x) => x.metrica === 'godot.fita_amostras' && x.id === 'rastro_dir' && x.estado === 'não comparado');
    const nr = r.registros.find((x) => x.metrica === 'godot.rajada_instante' && x.id === 'rajada_esq' && x.estado === 'não comparado');
    confere('{erro} nos dois lados: vira "não comparado" com o erro de cada lado', !!nf && nf.evidencia.erro_esperado === 'âncora que não resolve' && nf.evidencia.erro_medido === 'osso não achado' && !!nr);
    confere('"não comparado" contado à parte, nunca dentro', r.contagem.nao_comparadas === 3 && /3 não comparada\(s\)/.test(r.texto_contagem) && r.contagem.fora === 0);
  }
  {
    const m = copia(base); qd(m, 8).ancoras.mao_dir[1] = NaN;
    const x = CG.comparar(esp, m, tol).registros.find((y) => y.metrica === 'godot.ancora' && y.id === 'mao_dir');
    confere('âncora NaN: fora, a evidência é o quadro que faltou', x.estado === 'fora' && x.evidencia.faltou === 1 && x.evidencia.quadro === 8 && x.valor !== null);
    const m2 = copia(base); qd(m2, 8).fitas.rastro_dir[5].ponta = [NaN, 0, 0]; qd(m2, 9).fitas.rastro_dir[2].base[0] += 0.003;
    const f = CG.comparar(esp, m2, tol).registros.find((y) => y.metrica === 'godot.fita_ponto' && y.id === 'rastro_dir');
    confere('ponto da fita NaN: a evidência diz a amostra e o campo que faltou (não o maior dos outros)', f.estado === 'fora' && f.evidencia.quadro === 8 && f.evidencia.amostra === 5 && f.evidencia.faltou_campo === 'ponta' && f.evidencia.pior_dos_outros_em.quadro === 9);
    const m3 = copia(base); qd(m3, 8).k = '8';
    const q = CG.comparar(esp, m3, tol).registros.find((y) => y.metrica === 'godot.quadros');
    confere('k como texto: o quadro conta como faltando, com o k na evidência', q.estado === 'fora' && q.valor === 1 && JSON.stringify(q.evidencia.k_invalidos) === '["8"]');
  }
  // ---- chaves do clipe importado ----
  confere('nomes de osso: mixamorig:RightShoulder ↔ mixamorig_RightShoulder', nomeNoGodot('mixamorig:RightShoulder') === 'mixamorig_RightShoulder' && ossoDoCaminho('DK2Skeleton/Skeleton3D:mixamorig_RightShoulder') === 'mixamorig_RightShoulder');
  const glb = trilhasDoGlb('AttackDual');
  const TIPO = Object.fromEntries(Object.entries(TIPOS).map(([k, v]) => [v, Number(k)]));
  const chavesDe = (tira) => ({ formato: 'godot-chaves-do-clipe', versao: 1, ok: true, modelo: 'res://Assets/Models/hero_knight.glb', clipe: 'AttackDual', duracao_s: esp.clipe.duracao_s, passo_s: 1 / 30, versao_godot: 'teste',
    trilhas: glb.map((g) => ({ caminho: 'DK2Skeleton/Skeleton3D:' + nomeNoGodot(g.osso), tipo: TIPO[g.canal], interpolacao: 1, comprimida: false, tempos_s: g.tempos.filter((t) => !tira(g, t)) })).map((t) => ({ ...t, chaves: t.tempos_s.length })) });
  const inteiro = chavesDe(() => false);
  confere('chaves.json bem formado passa na conferência; de outro clipe não', confereChaves(inteiro, 'AttackDual') === null && /outro|"AttackDual2"/.test(confereChaves({ ...inteiro, clipe: 'AttackDual2' }, 'AttackDual') || ''));
  const ci = compararChaves(glb, inteiro, 30);
  confere('chaves iguais: nada retirado', ci.retiradas === 0 && ci.trilhas.length === 0 && ci.ausentes.length === 0);
  const tirado = chavesDe((g, t) => g.osso === 'mixamorig:RightShoulder' && g.canal === 'rotation' && [7, 14].includes(Math.round(t * 30)));
  const ct = compararChaves(glb, tirado, 30);
  confere('chaves a menos: acusa o osso e os quadros certos', ct.retiradas === 2 && ct.trilhas.length === 1 && ct.trilhas[0].osso === 'mixamorig:RightShoulder' && JSON.stringify(ct.trilhas[0].faltam.map((f) => f.quadro)) === '[7,14]');
  {
    const m = copia(base); qd(m, 8).fitas.rastro_dir[3].ponta[2] += 0.02;
    const r = CG.comparar(esp, m, tol, { chaves: { cmp: ct, godot: tirado } });
    const osso = r.registros.find((x) => x.metrica === 'godot.chaves_do_osso');
    const tot = r.registros.find((x) => x.metrica === 'godot.chaves_retiradas');
    const fp = r.registros.find((x) => x.metrica === 'godot.fita_ponto' && x.id === 'rastro_dir');
    confere('registros de chaves: aviso técnico, o fato no texto, a causa só como dedução na sugestão', osso.classe === 'aviso técnico' && osso.estado === 'fora' && /faltam os quadros 7, 14/.test(osso.texto) && !/otimizador/.test(osso.texto) && /^Dedução/.test(osso.sugestao) && tot.valor === 2);
    confere('fora na fita da direita: a sugestão aponta a chave retirada mais perto do ombro direito', /quadro 7 .*mixamorig:RightShoulder/.test(fp.sugestao) && fp.evidencia.chave_retirada_mais_perto?.quadro === 7);
    const fe = CG.comparar(esp, (() => { const x = copia(base); qd(x, 8).fitas.rastro_esq[3].ponta[2] += 0.02; return x; })(), tol, { chaves: { cmp: ct, godot: tirado } }).registros.find((x) => x.metrica === 'godot.fita_ponto' && x.id === 'rastro_esq');
    confere('fora na fita da esquerda: não aponta chave do braço direito', fe.estado === 'fora' && !/RightShoulder/.test(fe.sugestao));
    confere('com chaves.json não há "não comparado" de chaves', !r.registros.some((x) => x.metrica === 'godot.chaves'));
  }

  const sem = copia(base); delete qd(sem, 8).ancoras.mao_dir;
  confere('âncora que faltou no medido: fora, com a falta na evidência', (() => { const x = CG.comparar(esp, sem, tol).registros.find((y) => y.metrica === 'godot.ancora' && y.id === 'mao_dir'); return x.estado === 'fora' && x.evidencia.faltou === 1; })());

  // ==== 4. comparar-godot na pasta (arquivos e erros) =========================================================================
  console.log('== 4. comparar-godot na pasta');
  writeFileSync(path.join(pasta, 'medido.json'), JSON.stringify(base));
  const c = cli(['comparar-godot', pasta, '--json']);
  const cj = (() => { try { return JSON.parse(c.out); } catch { return null; } })();
  confere('comparar-godot --json: ok, tudo dentro', c.code === 0 && cj?.ok === true && cj.contagem.fora === 0, c.err || c.out.slice(0, 200));
  confere('escreve comparacao.json, .md e .html', ['comparacao.json', 'comparacao.md', 'comparacao.html'].every((f) => existsSync(path.join(pasta, f))));
  const html = readFileSync(path.join(pasta, 'comparacao.html'), 'utf8');
  confere('a página não usa nada de fora (sem http, sem script)', !/https?:\/\//.test(html) && !/<script/i.test(html) && html.includes('Bancada') && html.includes('Godot'));
  const comp = JSON.parse(readFileSync(path.join(pasta, 'comparacao.json'), 'utf8'));
  confere('comparacao.json: formato e versão', comp.formato === 'bancada-comparacao-godot' && comp.versao === 1);
  writeFileSync(path.join(pasta, 'chaves.json'), JSON.stringify(tirado));
  const cc = JSON.parse(cli(['comparar-godot', pasta, '--json']).out);
  confere('comparar-godot com chaves.json na pasta: registros do osso e dos quadros', cc.ok && cc.registros.some((x) => x.metrica === 'godot.chaves_do_osso' && JSON.stringify(x.evidencia.quadros_faltando) === '[7,14]'));
  writeFileSync(path.join(pasta, 'chaves.json'), JSON.stringify({ ...tirado, versao: 9 }));
  confere('chaves.json de versão desconhecida: erro limpo', /chaves\.json: versão 9/.test(JSON.parse(cli(['comparar-godot', pasta, '--json']).out).erro || ''));
  unlinkSync(path.join(pasta, 'chaves.json'));
  const erroCli = (args) => { const r = cli([...args, '--json']); try { const j = JSON.parse(r.out); return r.code === 1 && j.ok === false && typeof j.erro === 'string' ? j.erro : null; } catch { return null; } };
  const vazio = path.join(tmp, 'vazio'); gerarPedido(indice, { composicao: NOME, saida: vazio });
  confere('erro limpo: falta medido.json', /não há medido\.json/.test(erroCli(['comparar-godot', vazio]) || ''));
  const mexeArq = (f, d) => { const p = path.join(tmp, f); gerarPedido(indice, { composicao: NOME, saida: p }); writeFileSync(path.join(p, 'medido.json'), typeof d === 'string' ? d : JSON.stringify(d)); return p; };
  confere('erro limpo: medido de outra geração pela linha de comando', /outra geração: composicao_sha256/.test(erroCli(['comparar-godot', mexeArq('f6', { ...base, composicao_sha256: '0'.repeat(64) })]) || ''));
  confere('erro limpo: formato errado', /formato "outro"/.test(erroCli(['comparar-godot', mexeArq('f1', { ...base, formato: 'outro' })]) || ''));
  confere('erro limpo: versão desconhecida', /versão 2 desconhecida/.test(erroCli(['comparar-godot', mexeArq('f2', { ...base, versao: 2 })]) || ''));
  confere('erro limpo: o Godot devolveu { ok: false, erro }', /devolveu erro: não achei o clipe/.test(erroCli(['comparar-godot', mexeArq('f3', { formato: 'godot-medido', versao: 1, ok: false, erro: 'não achei o clipe' })]) || ''));
  confere('erro limpo: medido.json que não é JSON', /não é JSON/.test(erroCli(['comparar-godot', mexeArq('f4', '{ quebrado')]) || ''));
  const f5 = mexeArq('f5', base); unlinkSync(path.join(f5, 'esperado.json'));
  confere('erro limpo: falta esperado.json', /não há esperado\.json/.test(erroCli(['comparar-godot', f5]) || ''));
  confere('erro limpo: pasta que não existe', /não existe/.test(erroCli(['comparar-godot', path.join(tmp, 'nada')]) || ''));
  confere('erro limpo: godot-pedido de composição que não existe', /não há a composição/.test(erroCli(['godot-pedido', '--composicao', 'NaoExiste', '--saida', path.join(tmp, 'x')]) || ''));
  confere('erro limpo: --quadros fora do clipe', /fora: 99/.test(erroCli(['godot-pedido', '--composicao', NOME, '--quadros', '0,99', '--saida', path.join(tmp, 'x')]) || ''));
  confere('erro limpo: --quadros mal escrito', /separados por vírgula/.test(erroCli(['godot-pedido', '--composicao', NOME, '--quadros', '1.5', '--saida', path.join(tmp, 'x')]) || ''));
  confere('lerQuadros: repetido é erro', (() => { try { lerQuadros('1,1', 25); return false; } catch (e) { return /repetido/.test(e.message); } })());
  const pj = cli(['godot-pedido', '--composicao', NOME, '--quadros', '0,8', '--saida', path.join(tmp, 'q'), '--json']);
  confere('godot-pedido --json com --quadros: ok', pj.code === 0 && JSON.parse(pj.out).ok === true && JSON.stringify(JSON.parse(pj.out).quadros) === '[0,8]');
  confere('confereArquivo: lista de quadros obrigatória', /falta a lista "quadros"/.test(CG.confereMedido({ formato: 'godot-medido', versao: 1, ok: true }) || ''));

  // ==== 5. efeito das chaves retiradas (chaves-heroi), com chaves sintéticas tiradas do próprio .glb ============================
  console.log('== 5. efeito das chaves retiradas');
  const h = L.heroi('jogo'), sk = h.sk, clip = h.clipes.AttackDual;
  const TIPO2 = { translation: 1, rotation: 2, scale: 3 };
  const sintetico = (mexe = () => true, valor = (t, v) => v) => ({ formato: 'godot-chaves-do-clipe', versao: 1, ok: true, modelo: 'res://Assets/Models/hero_knight.glb', clipe: 'AttackDual',
    duracao_s: clip.duracao, passo_s: 1 / 30, versao_godot: 'teste',
    trilhas: EC.trilhasDoClipe(sk.glb, clip).map((t) => {
      const ks = t.tempos.map((s, k) => k).filter((k) => mexe(t, Math.round(t.tempos[k] * 30)));
      return { caminho: 'DK2Skeleton/Skeleton3D:' + nomeNoGodot(t.osso), tipo: TIPO2[t.canal], interpolacao: 1, comprimida: false, chaves: ks.length, tempos_s: ks.map((k) => t.tempos[k]), valores: ks.map((k) => valor(t, t.valores[k])) };
    }) });
  const igual = EC.efeitoNoClipe({ sk, clip, godot: sintetico(), fps: 30 });
  const maxQ = Math.max(...Object.values(igual.pontos).map((p) => p.max_quadros_m)), maxG = Math.max(...Object.values(igual.pontos).map((p) => p.max_m));
  confere('chaves iguais: afastamento 0 em toda a grade (quadros inteiros e entre eles)', maxQ < 1e-9 && maxG < 1e-9 && igual.chaves.retiradas === 0, `${maxQ} / ${maxG}`);
  confere('"só da interpolação" é 0: o tocador reconstruído e a bancada usam a mesma lei (glb.js valorNaTrilha)', igual.so_interpolacao.max_m === 0, String(igual.so_interpolacao.max_m));
  confere('chaves iguais: "só das chaves retiradas" é 0', igual.so_chaves.maior.max_m === 0);
  confere('chaves iguais: valores iguais (0°, 0 mm)', igual.valores.rotacao_max_graus < 1e-5 && igual.valores.posicao_max_mm === 0 && igual.valores.comparadas > 0);
  const neg = EC.efeitoNoClipe({ sk, clip, godot: sintetico(() => true, (t, v) => (t.canal === 'rotation' ? v.map((x) => -x) : v)), fps: 30, base: false });
  confere('q e −q: não vira diferença (contadas à parte; o mesmo afastamento das chaves iguais)', neg.valores.rotacao_max_graus < 1e-5 && neg.valores.com_sinal_trocado > 0 && Object.keys(igual.pontos).every((n) => Math.abs(neg.pontos[n].max_m - igual.pontos[n].max_m) < 1e-9));
  // tirar a chave do quadro 10 da POSIÇÃO do Hips: o Godot passa em linha reta entre 9 e 11; no quadro 10 o corpo todo
  // se desloca de (p10 − (p9 + p11)/2), girado/escalado pelos nós acima do esqueleto, × 1,8 (conta à mão abaixo)
  const hips = EC.trilhasDoClipe(sk.glb, clip).find((t) => t.osso === 'mixamorig:Hips' && t.canal === 'translation');
  const k10 = hips.tempos.findIndex((x) => Math.round(x * 30) === 10);
  const f = (hips.tempos[k10] - hips.tempos[k10 - 1]) / (hips.tempos[k10 + 1] - hips.tempos[k10 - 1]);
  const dl = [0, 1, 2].map((i) => hips.valores[k10][i] - (hips.valores[k10 - 1][i] + (hips.valores[k10 + 1][i] - hips.valores[k10 - 1][i]) * f));
  const A = sk.above, dw = [0, 1, 2].map((r) => A[r * 4] * dl[0] + A[r * 4 + 1] * dl[1] + A[r * 4 + 2] * dl[2]);
  const mao = Math.hypot(...dw) * ESCALA;
  const tira = EC.efeitoNoClipe({ sk, clip, godot: sintetico((t, q) => !(t.osso === 'mixamorig:Hips' && t.canal === 'translation' && q === 10)), fps: 30 });
  confere('tirar uma chave (Hips posição, quadro 10): o afastamento do quadril é o calculado à mão, no quadro 10', Math.abs(tira.pontos.quadril.max_m - mao) < 1e-9 && tira.pontos.quadril.quadro === 10 && tira.chaves.retiradas === 1 && mao > 0, `${tira.pontos.quadril.max_m} × ${mao}`);
  confere('tirar uma chave: "só das chaves retiradas" também dá o valor à mão no quadro 10', Math.abs(tira.so_chaves.pontos.quadril.max_m - mao) < 1e-9 && tira.so_chaves.pontos.quadril.quadro === 10);
  confere('tirar uma chave de posição do quadril: nos quadros inteiros todos os pontos andam junto (mesmo afastamento)', Object.values(tira.pontos).every((p) => Math.abs(p.max_quadros_m - mao) < 1e-9));
  // validação: o quadro do máximo só conta acima do piso (a tolerância); e o texto diz contra qual medido comparou
  const lado = (r, m, qr, qm) => ({ reconstruido_m: r, real_m: m, diferenca_m: Math.abs(r - m), quadro_reconstruido: qr, quadro_real: qm });
  confere('validação: afastamento ~0 nos dois lados em quadros diferentes (7 × 6) BATE (abaixo do piso o quadro é arbitrário)', julgarValidacao({ direita: lado(1e-7, 1.2e-7, 7, 6), esquerda: lado(0, 0, 1, 20) }) === true);
  confere('validação: acima do piso, quadro diferente NÃO bate; mesmo quadro bate', julgarValidacao({ direita: lado(0.0633, 0.0633, 7, 6) }) === false && julgarValidacao({ direita: lado(0.0633, 0.0633, 7, 7) }) === true);
  confere('validação: o piso é a tolerância (2 mm): 1,9 mm em quadros diferentes bate, 2,1 mm não', julgarValidacao({ d: lado(0.0019, 0.0019, 3, 4) }) && !julgarValidacao({ d: lado(0.0021, 0.0021, 3, 4) }) && TOLERANCIA_VALIDACAO_M === 0.002);
  confere('validação: valor fora da tolerância não bate, qualquer quadro', julgarValidacao({ d: lado(0.01, 0.005, 3, 3) }) === false);
  {
    const pv = path.join(tmp, 'val');
    mkdirSync(pv);
    const espV = JSON.parse(readFileSync(path.join(pasta, 'esperado.json'), 'utf8'));
    writeFileSync(path.join(pv, 'esperado.json'), JSON.stringify(espV));
    const medV = copia(espV); medV.formato = 'godot-medido'; medV.clipe.acerto_regra = medV.clipe.acerto_fracao; delete medV.fim_s; medV.quadros.forEach((q) => { q.imagem = `godot_q${q.k}.png`; });
    const txtV = JSON.stringify(medV);
    writeFileSync(path.join(pv, 'medido.json'), txtV);
    const v = validarReconstrucao(indice, sintetico(), pv);
    const sha = createHash('sha256').update(txtV).digest('hex');
    confere('validação com todas as chaves e o medido = esperado: CONFERIDA, quadro não comparado, e diz o sha256 do medido', v.ok && /^CONFERIDA/.test(v.texto) && /quadro não comparado/.test(v.texto) && v.medido.sha256 === sha && v.texto.includes(sha.slice(0, 12)), v.texto);
  }
  // as chaves "a mais" (todos os quadros gravados): no meio do intervalo testam a interpolação, fora dele a chave da ponta
  {
    const trs2 = EC.trilhasDoClipe(sk.glb, clip);
    // a trilha de rotação e o par de chaves vizinhas com o maior giro entre elas (para o valor errado aparecer)
    let r0 = null, i0 = 0, giro = 0;
    for (const t of trs2) if (t.canal === 'rotation') for (let i = 0; i + 1 < t.tempos.length; i++) { const a = EC.anguloQ(t.valores[i], t.valores[i + 1]); if (a > giro) { giro = a; r0 = t; i0 = i; } }
    const s1 = (r0.tempos[i0] + r0.tempos[i0 + 1]) / 2, um = trs2.find((t) => t.tempos.length === 1);
    const g = { trilhas: [
      { caminho: 'Skeleton3D:' + nomeNoGodot(r0.osso), tipo: 2, interpolacao: 1, tempos_s: [...r0.tempos, s1].sort((a, b) => a - b), valores: null },
      { caminho: 'Skeleton3D:' + nomeNoGodot(um.osso), tipo: TIPO2[um.canal], interpolacao: 1, tempos_s: [um.tempos[0], 0.1, 0.2], valores: [um.valores[0], um.valores[0], um.valores[0]] } ] };
    const ord = g.trilhas[0].tempos_s;
    g.trilhas[0].valores = ord.map((s) => (s === s1 ? slerp(r0.valores[i0], r0.valores[i0 + 1], 0.5) : r0.valores[r0.tempos.indexOf(s)]));
    const am = EC.valoresAMais(trs2, g);
    confere('chaves a mais: 1 entre chaves (valor = slerp do .glb) e 2 na ponta de uma trilha de uma chave só (mesmo valor): diferença só de ruído (< 1e-5°, o piso do acos)', am.chaves === 3 && am.entre_chaves === 1 && am.na_ponta === 2 && am.rotacao_max_graus < 1e-5 && am.posicao_max_mm < 1e-6, JSON.stringify(am));
    g.trilhas[0].valores = ord.map((s) => (s === s1 ? slerp(r0.valores[i0], r0.valores[i0 + 1], 0.75) : r0.valores[r0.tempos.indexOf(s)]));
    const ang = EC.anguloQ(slerp(r0.valores[i0], r0.valores[i0 + 1], 0.75), slerp(r0.valores[i0], r0.valores[i0 + 1], 0.5));
    const am2 = EC.valoresAMais(trs2, g);
    confere('chaves a mais: um valor errado no meio aparece com o ângulo calculado à mão', Math.abs(am2.rotacao_max_graus - ang) < 1e-5 && ang > 1, `${am2.rotacao_max_graus} × ${ang}`);
    const cmp = compararChaves(trs2.map((t) => ({ osso: t.osso, canal: t.canal, tempos: t.tempos })), { trilhas: g.trilhas }, 30);
    confere('contagens separadas: chaves do .glb que existem no Godot, e as que o Godot tem a mais', cmp.a_mais === 3 && cmp.glb_no_godot === r0.tempos.length + 1 && cmp.total_godot === r0.tempos.length + 4
      && /das \d+ chaves do \.glb, \d+ existem no Godot .*; o Godot tem \d+ chaves nessas trilhas, 3 delas em instantes onde o \.glb não tem chave/.test(textoDasContagens(cmp)), textoDasContagens(cmp));
  }
  // arquivos: pasta sintética (nada de saida/)
  const pc = path.join(tmp, 'chaves');
  mkdirSync(pc);
  writeFileSync(path.join(pc, '_lista.json'), JSON.stringify({ formato: 'godot-chaves-lista', versao: 1, ok: true, modelo: 'res://Assets/Models/hero_knight.glb', versao_godot: 'teste', clipes: ['AttackDual'] }));
  writeFileSync(path.join(pc, 'AttackDual.json'), JSON.stringify(sintetico((t, q) => !(t.osso === 'mixamorig:Hips' && t.canal === 'translation' && q === 10))));
  const rh = efeitoHeroi(indice, pc, { validacao: path.join(tmp, 'sem_validacao') });
  confere('chaves-heroi numa pasta sintética: efeito.json (formato, versão) e efeito.md', rh.efeito.formato === 'bancada-efeito-chaves' && rh.efeito.versao === 1 && existsSync(rh.arquivos.md) && rh.efeito.clipes[0].registros.every((r) => r.classe === 'medida'));
  confere('sem a execução real para validar: "NÃO conferida" e a tabela marcada como não confiável', rh.efeito.confiavel === false && /NÃO conferida/.test(rh.efeito.validacao.texto) && /NÃO validada/.test(readFileSync(rh.arquivos.md, 'utf8')));
  const md = readFileSync(rh.arquivos.md, 'utf8');
  confere('efeito.md sem julgamento ("aceitável" só na frase que diz que é do Diretor)', !/inaceit/i.test(md) && (md.match(/aceitável/g) || []).length === 1);
  writeFileSync(path.join(pc, '_lista.json'), JSON.stringify({ formato: 'godot-chaves-lista', versao: 1, ok: true, modelo: 'res://Assets/Models/hero_knight.glb', clipes: ['AttackDual', 'Attack'] }));
  const errH = (p) => { try { efeitoHeroi(indice, p); return null; } catch (e) { return e.message; } };
  confere('erro limpo: arquivo de clipe faltando', /não há Attack\.json/.test(errH(pc) || ''));
  writeFileSync(path.join(pc, 'Attack.json'), JSON.stringify({ ...sintetico(), formato: 'outro' }));
  confere('erro limpo: formato errado do clipe', /formato "outro"/.test(errH(pc) || ''));
  const semValores = sintetico(); semValores.clipe = 'Attack'; delete semValores.trilhas[0].valores;
  writeFileSync(path.join(pc, 'Attack.json'), JSON.stringify(semValores));
  confere('erro limpo: trilha sem "valores"', /sem "valores"/.test(errH(pc) || ''));
  writeFileSync(path.join(pc, '_lista.json'), JSON.stringify({ formato: 'godot-chaves-lista', versao: 3, ok: true, clipes: [] }));
  confere('erro limpo: lista de versão desconhecida', /versão 3/.test(errH(pc) || ''));
  const rc = cli(['chaves-heroi', path.join(tmp, 'nao_existe'), '--json']);
  confere('chaves-heroi --json com pasta que não existe: { ok: false, erro }', rc.code === 1 && JSON.parse(rc.out).ok === false);

  // ==== 6. a lei de interpolação (uma só: glb.js) e a página pela mesma conta =================================================
  console.log('== 6. lei de interpolação');
  const graus = (q) => (2 * Math.acos(Math.min(1, Math.abs(q[3]))) * 180) / Math.PI;
  const rq = Math.SQRT1_2, ID = [0, 0, 0, 1], Z90 = [0, 0, rq, rq], X90 = [rq, 0, 0, rq], Y90 = [0, rq, 0, rq];
  const perto = (a, b, e = 1e-12) => a.every((x, i) => Math.abs(x - b[i]) < e);
  const z45 = [0, 0, Math.sin(Math.PI / 8), Math.cos(Math.PI / 8)], z225 = [0, 0, Math.sin(Math.PI / 16), Math.cos(Math.PI / 16)];
  confere('slerp à mão: meio entre 0° e 90° em Z = 45° em Z', perto(slerp(ID, Z90, 0.5), z45));
  confere('slerp à mão: um quarto entre 0° e 90° em Z = 22,5° (o lerp normalizado daria 21,6°)', perto(slerp(ID, Z90, 0.25), z225) && Math.abs(graus(slerp(ID, Z90, 0.25)) - 22.5) < 1e-9);
  // 90° em X e 90° em Y: cos θ = ½ (θ = 60° entre os quatérnios); o meio = (a + b) / (2 cos 30°) = (½, ½, 0, 1)·√⅔ … à mão: (rq, rq, 0, 2·rq)/√3
  const meioXY = [rq / Math.sqrt(3), rq / Math.sqrt(3), 0, (2 * rq) / Math.sqrt(3)];
  confere('slerp à mão: meio entre 90° em X e 90° em Y = (√⅙, √⅙, 0, √⅔)', perto(slerp(X90, Y90, 0.5), meioXY));
  const negY = Y90.map((x) => -x);
  confere('q e −q: slerp(a, −b) = slerp(a, b) (caminho curto), em f = 0,25, 0,5 e 0,9', [0.25, 0.5, 0.9].every((f) => perto(slerp(X90, negY, f), slerp(X90, Y90, f))));
  confere('slerp nas pontas: f = 0 dá a, f = 1 dá b', perto(slerp(X90, Y90, 0), X90) && perto(slerp(X90, Y90, 1), Y90));
  const tempos = [0, 1, 2], vals = [[0, 0, 0], [2, 4, 6], [3, 3, 3]], at = (k) => vals[k];
  confere('posição linear; fora do intervalo, a chave da ponta; STEP = a anterior',
    perto(valorNaTrilha(tempos, at, 'translation', 'LINEAR', 0.5), [1, 2, 3]) && perto(valorNaTrilha(tempos, at, 'translation', 'LINEAR', -1), [0, 0, 0])
    && perto(valorNaTrilha(tempos, at, 'translation', 'LINEAR', 9), [3, 3, 3]) && perto(valorNaTrilha(tempos, at, 'translation', 'STEP', 1.7), [2, 4, 6])
    && perto(valorNaTrilha(tempos, at, 'translation', 0, 1.7), [2, 4, 6]));
  confere('rotação por valorNaTrilha = slerp entre as duas chaves', perto(valorNaTrilha([0, 1], (k) => [ID, Z90][k], 'rotation', 'LINEAR', 0.25), z225));
  // a página põe a pose nos ossos por poseNosOssos (glb.js): aqui, ossos de mentira com a mesma interface do three.js
  // (position/quaternion/scale.fromArray); a pose montada deles tem de ser a de sk.sample, ENTRE os quadros
  const vet = () => ({ v: null, fromArray(a) { this.v = Array.from(a); return this; } });
  const ossos = Object.fromEntries(sk.names.map((nm) => [nm, { position: vet(), quaternion: vet(), scale: vet() }]));
  let difPag = 0, nPag = 0;
  for (const [nome, c] of Object.entries(h.clipes)) for (let k = 0; k / 30 < c.duracao; k++) for (const fr of [0.25, 0.5, 0.75]) {
    const t = (k + fr) / 30;
    poseNosOssos(sk, c, t, ossos);
    const Wp = sk.fk(sk.names.map((nm) => { const o = ossos[nm]; return trs(o.position.v, o.quaternion.v, o.scale.v); })), Wn = sk.fk(sk.sample(c, t));
    for (let j = 0; j < Wp.length; j++) for (let q = 0; q < 16; q++) difPag = Math.max(difPag, Math.abs(Wp[j][q] - Wn[j][q]));
    nPag++;
  }
  confere(`página × Node ENTRE os quadros: a mesma pose em todos os clipes (${nPag} instantes a ¼, ½ e ¾ de quadro)`, difPag < 1e-12, String(difPag));
  const app = readFileSync(path.join(L.AQUI, 'pagina', 'app.js'), 'utf8');
  confere('app.js: o laço só atualiza o painel com a análise do clipe atual (tocando enquanto o clipe novo é medido)', /E\.analise = null;/.test(app) && /if \(E\.analise\) \{ atualizaPainel\(\); destaques\(\); desenhaMarcas\(\); \}/.test(app) && /if \(E\.analise\) desenhaJoelho\(\);/.test(app));
  confere('app.js põe a pose por poseNosOssos e não usa o AnimationMixer do three (que tem conta própria)', /poseNosOssos\(/.test(app) && !/AnimationMixer|clipAction|mixer\.update/.test(app));
} finally {
  rmSync(tmp, { recursive: true, force: true });
}

// ==== 7. arquivos reais intactos ==============================================================================================
const depois = Object.fromEntries(Object.keys(reais).map((x) => [x, hashPasta(path.join(L.AQUI, x))]));
confere('composições, perfis, referências e aprovações reais intactos (hash)', Object.keys(reais).every((x) => reais[x] === depois[x]));
console.log(falhas ? `\n${falhas} FALHA(S)` : '\nTudo certo.');
process.exit(falhas ? 1 : 0);
