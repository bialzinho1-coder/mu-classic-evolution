// Bancada de Animação, F2-E5a (lado da bancada): o caminho bancada → jogo para o efeito composto de uma HABILIDADE.
//
//   node Tools/Bancada/testes/validar_f2e5.mjs
//
// A. FORMATO 1.4: "material_parametros" na peça ({ borda?, miolo?, ponta? }, cada um { valor, origem } de 0 a 1; na sombra só
//    a borda; nunca com "proprio"). Página (composicao.js) e servidor (composicoes.py) iguais: constantes, padrões (os das
//    fábricas do jogo, lidos de Vfx.cs), validar, normalizar e a versão menor (4 só no arquivo que usa o campo).
// B. O PAINEL da peça: os campos de borda, miolo e ponta (os que o material tem), o campo vazio e a troca de material.
// C. A PROVA REGRAVADA (Prova_Estocada_902_903; a revisão 3 mudou âncoras e material, a 4 só a nota): as três âncoras no alvo com os deslocamentos do contrato, os
//    pontos a 2,0 m iguais aos da revisão 2 (o esperado de TODOS os quadros, revisão guardada no histórico × a de agora), e
//    o que acontece a outras distâncias contra as contas do WeaponStrikeVfx.cs (lança, sulco e pulso acompanham o alvo para
//    alcance a partir de 1,45 m; o raio-x da lança NÃO: fica escrito aqui com os números, lacuna L2).
// D. A EXPORTAÇÃO da habilidade: exportar --habilidade → <destino>/<id>.json; sem --habilidade continua recusando; as
//    recusas, com o que o jogo recusaria inteiro (oJogoRecusaria: SkillEffectTable.Unfit e o leitor, lidos do código);
//    oJogoIgnoraHabilidade; e o arquivo de verdade em Client/Assets/Efeitos/Habilidades (só a 902, em dia com a
//    composição gravada).
// As comparações com o feito à mão (material do lado composto lido do NÓ, L1 "dentro", L12) estão em validar_f2e4.mjs.
// Tudo o que este teste grava vai para pasta temporária: as pastas de composições e as do jogo são conferidas antes e depois.

import { readFileSync, writeFileSync, existsSync, readdirSync, mkdtempSync, rmSync, mkdirSync, cpSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import os from 'node:os';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as C from '../pagina/composicao.js';
import * as K8 from '../composicoes.mjs';
import * as EX from '../exportar.mjs';
import * as Ed from '../pagina/editores.js';
import * as CG from '../pagina/comparar_godot.js';
import { gerarPedido } from '../godot.mjs';

const AQUI = path.dirname(fileURLToPath(import.meta.url)), BANCADA = path.join(AQUI, '..'), RAIZ = path.join(BANCADA, '..', '..');
const CLI = path.join(BANCADA, 'cli.mjs');
const NOME = 'Prova_Estocada_902_903';
let falhas = 0, oks = 0;
const confere = (nome, ok, det = '') => { console.log(`${ok ? 'OK    ' : 'FALHOU'} ${nome}${!ok && det ? ' — ' + String(det).replace(/\s+/g, ' ') : ''}`); if (ok) oks++; else falhas++; };
const perto = (a, b, tol = 1e-12) => typeof a === 'number' && typeof b === 'number' && Math.abs(a - b) <= tol;
const pertoV = (a, b, tol = 1e-12) => Array.isArray(a) && Array.isArray(b) && a.length === b.length && a.every((x, i) => perto(x, b[i], tol));
const igual = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const copia = (o) => JSON.parse(JSON.stringify(o));
const lanca = (f) => { try { f(); return null; } catch (e) { return e.message; } };
const sha = (p) => createHash('sha256').update(readFileSync(p)).digest('hex');
const foto = (d) => (existsSync(d) ? readdirSync(d, { withFileTypes: true }).filter((e) => e.isFile()).map((e) => e.name).sort().map((f) => `${f}:${sha(path.join(d, f))}`).join('|') : '(não existe)');
const cli = (...a) => spawnSync(process.execPath, [CLI, ...a], { encoding: 'utf8', timeout: 300000, maxBuffer: 256 * 1024 * 1024 });
const cliJson = (...a) => { const r = cli(...a, '--json'); try { return JSON.parse(r.stdout); } catch { return { ok: false, erro: (r.stdout || r.stderr || '').slice(0, 400) }; } };
const PASTAS = [K8.PASTA_REAL, path.join(K8.PASTA_REAL, 'historico', NOME), L.COMPOSICOES_DO_JOGO, L.HABILIDADES_DO_JOGO];
const antes = PASTAS.map(foto);
const tmp = mkdtempSync(path.join(os.tmpdir(), 'bancada_f2e5_'));
const texto = (arq) => readFileSync(path.join(RAIZ, arq), 'utf8');
const semEspaco = (s) => s.replace(/\s+/g, '');
const temNoCs = (arq, ...trechos) => { const t = semEspaco(texto(arq)); return trechos.every((x) => t.includes(semEspaco(x))); };

try {
  const indice = L.lerIndice();
  const VF = 'Client/Scripts/Effects/Vfx.cs', WS = 'Client/Scripts/Effects/WeaponStrikeVfx.cs';

  // ==== A. o formato 1.4 =====================================================================================================
  const consts = K8.py('print(json.dumps({"vm": K.VERSAO_MENOR, "par": list(K.PARAMETROS_DO_MATERIAL), "padrao": K.MATERIAL_PADRAO, "faixa": list(K.FAIXA_V14["material_parametros"]), "peca": K.CAMPOS["peca"], "un": K.UNIDADES_MATERIAL}))');
  confere('página e servidor leem a versão menor 4, com os mesmos parâmetros do material (borda, miolo, ponta), a mesma faixa (0 a 1) e os mesmos padrões',
    C.VERSAO_MENOR === 4 && consts.vm === 4 && igual(C.PARAMETROS_DO_MATERIAL, ['borda', 'miolo', 'ponta']) && igual(consts.par, C.PARAMETROS_DO_MATERIAL) && igual(consts.padrao, C.MATERIAL_PADRAO) &&
    igual(consts.faixa, C.FAIXA_V14.material_parametros) && igual(consts.faixa, [0, 1]) && igual(consts.un, C.UNIDADES_MATERIAL));
  confere('"material_parametros" é campo da peça, logo depois de "material", nos dois lados (a ordem gravada)',
    igual(consts.peca, C.CAMPOS.peca) && C.CAMPOS.peca.indexOf('material_parametros') === C.CAMPOS.peca.indexOf('material') + 1);
  confere('os padrões são os das fábricas do jogo, lidos de Vfx.cs: Glow(edgeSoft = 0,6; core = 0,6; tipBoost = 0) e Dark(cor, edgeSoft = 0,5); o raio-x usa o mesmo Glow por cima de tudo',
    temNoCs(VF, 'public static ShaderMaterial Glow(float edgeSoft = 0.6f, float core = 0.6f, float tipBoost = 0f, bool onTop = false)', 'public static ShaderMaterial Dark(Color color, float edgeSoft = 0.5f)',
      'MaterialOverride = Glow(edgeSoft, core, tipBoost, onTop: true)') &&
    igual(C.MATERIAL_PADRAO, { brilho: { borda: 0.6, miolo: 0.6, ponta: 0 }, brilho_frente: { borda: 0.6, miolo: 0.6, ponta: 0 }, sombra: { borda: 0.5 } }) && !('proprio' in C.MATERIAL_PADRAO));
  confere('o comparador usa os mesmos padrões, com os nomes do shader (borda → edge_soft, miolo → core_white, ponta → tip_boost)',
    igual(CG.NOME_NO_SHADER, { borda: 'edge_soft', miolo: 'core_white', ponta: 'tip_boost' }) &&
    Object.entries(C.MATERIAL_PADRAO).every(([m, p]) => igual(CG.MATERIAL_DO_CATALOGO[m], Object.fromEntries(Object.entries(p).map(([k, x]) => [CG.NOME_NO_SHADER[k], x])))));

  // uma composição 1.3 de verdade (a revisão 2 da prova, do histórico) e a mesma com o campo numa peça
  const hist2 = JSON.parse(readFileSync(path.join(K8.PASTA_REAL, 'historico', NOME, '2.json'), 'utf8'));
  const rev2 = hist2.composicao;
  const v = (valor, origem = 'regra') => ({ valor, origem });
  const com = (f) => { const c = copia(rev2); f(c, Object.fromEntries(c.trilhas.map((t) => [t.id, t]))); return c; };
  const nosDois = (c) => ({ js: C.normalizar(c), py: K8.py('print(json.dumps(K.normalizar(d["c"])))', { c }) });
  const validaNosDois = (c) => ({ js: C.validar(c), py: K8.py('print(json.dumps(K.validar(d["c"])))', { c }) });
  confere('a revisão 2 da prova (guardada no histórico) é formato 1.3 sem o campo: válida nos dois, versão menor 3, e normalizar não muda nada (o arquivo antigo continua na versão que tinha)',
    hist2.revisao === 2 && rev2.versao_menor === 3 && !C.usaV14(rev2) && validaNosDois(rev2).js.length === 0 && validaNosDois(rev2).py.length === 0 && igual(nosDois(rev2).js, rev2) && igual(nosDois(rev2).py, rev2) && !('material_parametros' in rev2.unidades));
  const umCampo = com((c, t) => { t.lanca.material_parametros = { ponta: v(0.9), borda: v(0.4), miolo: v(0.5) }; });
  const n1 = nosDois(umCampo);
  confere('com o campo numa peça: válida nos dois; normalizada igual nos dois; versão menor 4; a unidade "material_parametros" entra depois das da peça; as chaves ficam na ordem borda, miolo, ponta',
    validaNosDois(umCampo).js.length === 0 && validaNosDois(umCampo).py.length === 0 && igual(n1.js, n1.py) && n1.js.versao_menor === 4 && C.usaV14(n1.js) &&
    igual(Object.keys(n1.js.unidades).slice(-3), ['peca', 'relogio_da_peca', 'material_parametros']) && n1.js.unidades.material_parametros === C.UNIDADES_MATERIAL.material_parametros &&
    igual(Object.keys(n1.js.trilhas.find((t) => t.id === 'lanca').material_parametros), ['borda', 'miolo', 'ponta']));
  confere('a forma gravada de cada parâmetro é { valor, origem } (como o resto da peça), e o campo fica logo depois de "material" na trilha',
    (() => { const t = n1.js.trilhas.find((x) => x.id === 'lanca'), k = Object.keys(t); return igual(t.material_parametros.borda, { valor: 0.4, origem: 'regra' }) && k.indexOf('material_parametros') === k.indexOf('material') + 1; })());
  const recusa = (f, re) => { const r = validaNosDois(com(f)); return r.js.length > 0 && r.py.length > 0 && re.test(r.js.join(' | ')); };
  const LEITOR = 'Client/Scripts/Effects/Composicao/EffectComposition.cs', TABELA_HAB = 'Client/Scripts/Effects/Composicao/SkillEffectTable.cs';
  confere('chave desconhecida em material_parametros é ERRO na página e no servidor (sozinha, como "brilho", ou ao lado das conhecidas): não é conservada nem vira aviso, porque o leitor do jogo recusa a peça por ela e, com a peça, a composição inteira',
    recusa((c, t) => { t.lanca.material_parametros = { brilho: v(0.3) }; }, /material_parametros\.brilho: parâmetro desconhecido/) &&
    recusa((c, t) => { t.lanca.material_parametros = { ponta: v(0.9), borda: v(0.4), zzz: v(1), miolo: v(0.5) }; }, /material_parametros\.zzz: parâmetro desconhecido/) &&
    (() => { const r = validaNosDois(com((c, t) => { t.lanca.material_parametros = { brilho: v(0.3) }; })); return r.js.length === 1 && r.py.length === 1; })() &&
    !C.avisosDoFormato(umCampo).some((a) => /material_parametros/.test(a)));
  if (existsSync(path.join(RAIZ, LEITOR)) && existsSync(path.join(RAIZ, TABELA_HAB)))
    confere('é a regra do jogo, lida do código: o ReadPiece recusa a peça com chave desconhecida em material_parametros, e o Unfit recusa a composição que tem peça recusada',
      temNoCs(LEITOR, 'if (p.Name is not ("borda" or "miolo" or "ponta")) { problem = $"material_parametros não tem o parâmetro \\"{p.Name}\\" (só borda, miolo e ponta)"; return null; }') &&
      temNoCs(TABELA_HAB, 'if (c.RefusedPieces.Count > 0) return "peça ligada que o leitor não desenha: "'));
  else console.log('      (não conferido: o cliente não tem o leitor ou a tabela das habilidades)');
  confere('recusas (página e servidor): fora de 0 a 1; número puro no lugar de { valor, origem }; a sombra com miolo ou ponta; o campo com material "proprio"; o campo que não é objeto',
    recusa((c, t) => { t.lanca.material_parametros = { borda: v(1.2) }; }, /material_parametros\.borda\.valor: de 0 a 1/) &&
    recusa((c, t) => { t.lanca.material_parametros = { ponta: v(-0.01) }; }, /material_parametros\.ponta\.valor: de 0 a 1/) &&
    recusa((c, t) => { t.lanca.material_parametros = { miolo: 0.5 }; }, /material_parametros\.miolo: \{ valor, origem \}/) &&
    recusa((c, t) => { t.sulco_escuro.material_parametros = { borda: v(0.6), miolo: v(0.6) }; }, /a "sombra" só tem "borda"/) &&
    recusa((c, t) => { t.sulco_escuro.material_parametros = { ponta: v(0) }; }, /a "sombra" só tem "borda"/) &&
    recusa((c, t) => { t.lanca.fonte = { arma: 'direita' }; t.lanca.material = v('proprio'); delete t.lanca.cor; delete t.lanca.revelar; t.lanca.material_parametros = { borda: v(0.4) }; }, /não pode existir com material "proprio"/) &&
    recusa((c, t) => { t.lanca.material_parametros = [0.4, 0.5, 0.9]; }, /material_parametros: objeto/));
  confere('a sombra só com a borda e o campo vazio ({}) são aceitos nos dois; o campo vazio também faz a versão menor 4 (o arquivo usa o campo)',
    (() => { const a = com((c, t) => { t.sulco_escuro.material_parametros = { borda: v(0.6) }; }), b = com((c, t) => { t.halo.material_parametros = {}; });
      return [a, b].every((c) => validaNosDois(c).js.length === 0 && validaNosDois(c).py.length === 0) && nosDois(b).js.versao_menor === 4 && nosDois(b).py.versao_menor === 4; })());
  confere('parametrosDoMaterial: o que o arquivo traz e, no que falta, o padrão; a sombra só a borda; "proprio" e material desconhecido: nada',
    (() => { const t = Object.fromEntries(rev2.trilhas.map((x) => [x.id, x]));
      return igual(C.parametrosDoMaterial(t.lanca), { borda: 0.6, miolo: 0.6, ponta: 0 }) && igual(C.parametrosDoMaterial({ ...t.lanca, material_parametros: { ponta: v(0.9) } }), { borda: 0.6, miolo: 0.6, ponta: 0.9 }) &&
        igual(C.parametrosDoMaterial(t.sulco_escuro), { borda: 0.5 }) && igual(C.parametrosDoMaterial({ ...t.sulco_escuro, material_parametros: { borda: v(0.6) } }), { borda: 0.6 }) &&
        C.parametrosDoMaterial({ fonte: { arma: 'direita' } }) === null && C.parametrosDoMaterial({ ...t.lanca, material: v('outro') }) === null; })());
  // a gravação: um roteiro que chame gravar_revisao direto, sem normalizar, não grava arquivo 1.4 dizendo que é 1.3
  const pastaF = path.join(tmp, 'formato');
  mkdirSync(pastaF, { recursive: true });
  const direto = com((c, t) => { c.nome = 'Teste_Material'; delete c.revisao; t.pulso.material_parametros = { borda: v(0.8) }; });
  const gd = K8.py('r = K.gravar_revisao(d["c"]["nome"], d["c"], False, "teste", None, None, "cli")\nprint(json.dumps({"revisao": r["revisao"]}))', { c: direto }, { pasta: pastaF });
  confere('gravar_revisao chamado direto (sem normalizar) com o campo: o arquivo sai com versão menor 4; e a composição lida de volta é válida',
    gd.revisao === 1 && JSON.parse(readFileSync(path.join(pastaF, 'Teste_Material.json'), 'utf8')).versao_menor === 4 && K8.lerComposicao('Teste_Material', { pasta: pastaF }).trilhas.find((t) => t.id === 'pulso').material_parametros.borda.valor === 0.8);
  const casos = JSON.parse(readFileSync(path.join(AQUI, 'casos_composicao.json'), 'utf8')).casos.filter((c) => c.motivo.startsWith('v1.4: '));
  confere('casos_composicao.json tem os casos "v1.4:" (aceitas e recusas), lidos pelos dois validadores (validar_composicao.py e .mjs dão o veredito de cada um)',
    casos.length >= 17 && casos.some((c) => c.veredito === 'aceita') && casos.some((c) => c.veredito === 'recusa') && casos.filter((c) => c.veredito === 'recusa').length >= 10, `casos v1.4: ${casos.length}`);
  const ataques = readdirSync(K8.PASTA_REAL).filter((f) => f.endsWith('.json') && !f.startsWith('Prova_'));
  confere('as seis composições de ataque não usam o campo e continuam na versão que tinham (normalizar não muda nenhuma)',
    ataques.length === 6 && ataques.every((f) => { const c = JSON.parse(readFileSync(path.join(K8.PASTA_REAL, f), 'utf8')); return !C.usaV14(c) && c.versao_menor < 4 && igual(C.normalizar(c), c); }));

  // ==== B. o painel da peça ==================================================================================================
  const compP = { ancoras: rev2.ancoras, trilhas: rev2.trilhas, eventos: rev2.eventos };
  const pc = (id) => copia(rev2.trilhas.find((t) => t.id === id));
  const camposMat = (t) => [...Ed.htmlPeca(t, compP).matchAll(/data-k="mat:([a-z]+)"/g)].map((m) => m[1]);
  confere('o painel mostra borda, miolo e ponta no brilho e no brilho_frente, só a borda na sombra, e nenhum na cópia da arma com o material dela; e diz que a página não desenha esses três',
    igual(camposMat(pc('lanca')), ['borda', 'miolo', 'ponta']) && igual(camposMat(pc('lanca_xray')), ['borda', 'miolo', 'ponta']) && igual(camposMat(pc('sulco_escuro')), ['borda']) &&
    igual(camposMat({ ...pc('lanca'), fonte: { arma: 'direita' }, material: v('proprio') }), []) && /a página não os desenha/.test(Ed.htmlPeca(pc('lanca'), compP)));
  confere('o campo vazio mostra o padrão do material em cinza (0,6; 0,6; 0; na sombra 0,5) e vale "" (o arquivo não traz o parâmetro)',
    /data-k="mat:borda"[^>]*placeholder="0,6"/.test(Ed.htmlPeca(pc('lanca'), compP)) && /data-k="mat:ponta"[^>]*placeholder="0"/.test(Ed.htmlPeca(pc('lanca'), compP)) &&
    /data-k="mat:borda"[^>]*placeholder="0,5"/.test(Ed.htmlPeca(pc('sulco_escuro'), compP)) && Ed.valorDoCampoDaPeca(pc('lanca'), 'mat:borda') === '');
  confere('escrever no campo grava { valor, origem: "manual" } (vírgula ou ponto); texto que não é número devolve o que falta e não muda nada; a composição continua válida e o painel mostra a origem',
    (() => { const c = copia(rev2), t = c.trilhas.find((x) => x.id === 'lanca');
      const a = Ed.aplicarCampoDaPeca(t, 'mat:borda', '0,4'), b = Ed.aplicarCampoDaPeca(t, 'mat:ponta', '0.9'), e = Ed.aplicarCampoDaPeca(t, 'mat:miolo', 'muito');
      return a === null && b === null && typeof e === 'string' && igual(t.material_parametros, { borda: v(0.4, 'manual'), ponta: v(0.9, 'manual') }) && Ed.valorDoCampoDaPeca(t, 'mat:borda') === '0.4' &&
        C.validar(c).length === 0 && igual(Ed.objetoDo(c, 'lanca', 'mat:borda'), v(0.4, 'manual')) && Ed.objetoDo(c, 'lanca', 'mat:miolo') === null && C.normalizar(c).versao_menor === 4; })());
  confere('valor fora de 0 a 1 escrito no campo: quem recusa é o validador (a página não grava composição inválida)',
    (() => { const c = copia(rev2), t = c.trilhas.find((x) => x.id === 'lanca'); Ed.aplicarCampoDaPeca(t, 'mat:borda', '1,5'); return C.validar(c).some((e) => /material_parametros\.borda\.valor: de 0 a 1/.test(e)); })());
  confere('apagar o campo tira o parâmetro (e o bloco, quando fica vazio); trocar o material para a sombra deixa só a borda, e para "proprio" tira tudo (a composição não fica inválida por isso)',
    (() => { const t = pc('lanca'); t.material_parametros = { borda: v(0.4), miolo: v(0.5), ponta: v(0.9) };
      Ed.aplicarCampoDaPeca(t, 'mat:miolo', ''); const semMiolo = igual(Object.keys(t.material_parametros), ['borda', 'ponta']);
      Ed.aplicarCampoDaPeca(t, 'material', 'sombra'); const naSombra = igual(t.material_parametros, { borda: v(0.4) });
      Ed.aplicarCampoDaPeca(t, 'mat:borda', ' '); const vazio = !('material_parametros' in t);
      const a = { ...pc('lanca'), fonte: { arma: 'direita' }, material: v('brilho'), material_parametros: { borda: v(0.4) } }; Ed.aplicarCampoDaPeca(a, 'material', 'proprio');
      return semMiolo && naSombra && vazio && !('material_parametros' in a); })());

  // ==== C. a prova regravada =================================================================================================
  const ARQ = path.join(K8.PASTA_REAL, NOME + '.json');
  const bruto = JSON.parse(readFileSync(ARQ, 'utf8')), comp = K8.lerComposicao(NOME);
  const an = Object.fromEntries(comp.ancoras.map((a) => [a.id, a])), tr = Object.fromEntries(comp.trilhas.map((t) => [t.id, t]));
  const PECAS = ['lanca', 'lanca_xray', 'pulso', 'pulso_xray', 'sulco_escuro', 'sulco_luz', 'marca', 'marca_xray', 'halo'];
  confere('a prova é a revisão 4, formato 1.4 (versão menor 4), válida e normalizada nos dois (gravar de novo não muda nada), com as mesmas 12 trilhas da F2-E4',
    bruto.revisao === 4 && bruto.versao_menor === 4 && bruto.habilidade === 902 && C.validar(bruto).length === 0 && igual(C.normalizar(bruto), bruto) && igual(K8.py('print(json.dumps(K.normalizar(d["c"])))', { c: bruto }), bruto) &&
    igual(bruto.trilhas.map((t) => t.id), rev2.trilhas.map((t) => t.id)) && bruto.trilhas.length === 12);
  const alt = JSON.parse(readFileSync(path.join(K8.PASTA_REAL, 'historico', NOME, 'alteracoes.json'), 'utf8')).alteracoes.filter((a) => a.revisao_nova === 3);
  confere('foi regravada pelo caminho normal: a revisão 2 ficou guardada no histórico e o registro de alterações tem a passagem 2 → 3 (origem "cli", com motivo), campo a campo',
    hist2.formato === 'bancada-historico' && rev2.revisao === 2 && alt.length > 0 && alt.every((a) => a.origem === 'cli' && a.revisao_anterior === 2 && /F2-E5/.test(a.motivo || '')) &&
    alt.some((a) => a.campo === 'trilhas[lanca].material_parametros.ponta' && a.antes === null && igual(a.depois, v(0.9))) && alt.some((a) => /^ancoras\[sulco\]/.test(a.campo)), `alterações: ${alt.length}`);
  confere('A REVISÃO 4 SÓ MUDOU A NOTA: a revisão 3 (guardada no histórico) e a de hoje são iguais em tudo, fora a nota e o número da revisão; o registro de alterações tem a passagem 3 → 4 com um campo só, a nota',
    (() => { const h3 = JSON.parse(readFileSync(path.join(K8.PASTA_REAL, 'historico', NOME, '3.json'), 'utf8')), r3 = h3.composicao, tira = ({ nota, revisao, ...resto }) => resto;
      const a4 = JSON.parse(readFileSync(path.join(K8.PASTA_REAL, 'historico', NOME, 'alteracoes.json'), 'utf8')).alteracoes.filter((a) => a.revisao_nova === 4);
      return h3.revisao === 3 && r3.revisao === 3 && igual(tira(r3), tira(bruto)) && r3.nota !== bruto.nota && a4.length === 1 && a4[0].campo === 'nota' && a4[0].revisao_anterior === 3 && a4[0].origem === 'cli'; })());
  confere('as três âncoras passaram do herói para o alvo (base), com os deslocamentos do contrato: lanca_cauda [−1,05; 1,15; 0,15], lanca_xray_cauda [−1,00; 1,15; 0,15], sulco [−1,15; 0; 0]; nenhuma âncora "heroi" sobrou',
    igual(an.lanca_cauda, { id: 'lanca_cauda', tipo: 'alvo', ponto: 'base', deslocamento: [-1.05, 1.15, 0.15] }) && igual(an.lanca_xray_cauda, { id: 'lanca_xray_cauda', tipo: 'alvo', ponto: 'base', deslocamento: [-1, 1.15, 0.15] }) &&
    igual(an.sulco, { id: 'sulco', tipo: 'alvo', ponto: 'base', deslocamento: [-1.15, 0, 0] }) && !comp.ancoras.some((a) => a.tipo === 'heroi') &&
    ['lanca_cauda', 'lanca_xray_cauda', 'sulco'].every((id) => rev2.ancoras.find((a) => a.id === id).tipo === 'heroi'));
  confere('fora as três âncoras, o material_parametros, as notas e a versão, nada mudou da revisão 2 para a 3 (curvas, cores, parâmetros, tempos, alvo, rastro, luz e faíscas iguais)',
    (() => { const limpa = (c) => { const x = copia(c); delete x.revisao; delete x.versao_menor; delete x.nota; delete x.unidades.material_parametros; x.ancoras = x.ancoras.filter((a) => !['lanca_cauda', 'lanca_xray_cauda', 'sulco'].includes(a.id));
      x.trilhas.forEach((t) => { delete t.material_parametros; delete t.nota; }); return x; }; return igual(limpa(bruto), limpa(rev2)); })());
  confere('a nota (revisão 4): L1 fechada (material_parametros); L2 a L12 abertas; o raio-x da lança só é o do jogo com o alvo a 2,0 m (L2); exportada para o jogo atrás de MU_HABILIDADE_COMPOSTA, desligada; prova do caminho, não é arte (#217); as notas das trilhas cabem no teto e nenhuma diz mais "Lacunas L1"',
    !bruto.nota.includes('L1 a L12') && [...bruto.nota].length <= C.MAX.texto &&
    ['L1 fechada (material_parametros)', 'L2 a L12 abertas', 'O raio-x da lança só é o do jogo com o alvo a 2,0 m (L2)', 'exportada para o jogo atrás de MU_HABILIDADE_COMPOSTA, desligada', 'prova do caminho, não é arte', '(#217)'].every((t) => bruto.nota.includes(t)) &&
    bruto.trilhas.every((t) => [...(t.nota || '')].length <= C.MAX.texto && !/Lacunas? L1\b/.test(t.nota || '')) && PECAS.filter((id) => !id.endsWith('_xray')).every((id) => /L1 fechada \(material_parametros\)/.test(tr[id].nota)));
  // os números do material no código do jogo (procurados pelo texto, não pela linha)
  confere('os material_parametros são os do WeaponStrikeVfx.cs: lança Glow 0,4; 0,5; 0,9 · pulso 0,8; 0,6; 0 · marca 0,8; 0,8; 0 · sulco de luz Glow(0,7; 0,6) · halo Glow(0; 0,6) · sulco escuro Dark(…, 0,6)',
    temNoCs(WS, 'Vfx.XrayPiece(root, Vfx.Lance(length, style.Width), color, start, 0.4f, 0.5f, 0.9f, XrayStrength', 'Vfx.XrayPiece(root, Vfx.Ring(0.26f, 0.09f, 32), color, hit - f * 0.35f, 0.8f, 0.6f, 0f, XrayStrength)',
      'Vfx.XrayPiece(root, Vfx.Ring(0.22f, 0.06f, 32), color.Lerp(Colors.White, 0.3f), hit, 0.8f, 0.8f, 0f, XrayStrength)', 'Vfx.GroundStreak(groove, 0.12f), color with { A = 0.8f }, f * grooveFrom + u * 0.04f, Vfx.Glow(0.7f, 0.6f))',
      'Vfx.Sphere(0.15f), color.Lerp(Colors.White, 0.3f) with { A = 0.8f }, hit, Vfx.Glow(0f, 0.6f))', 'Vfx.Dark(new Color(0.06f, 0.05f, 0.04f, 0.55f), 0.6f)') &&
    igual(PECAS.map((id) => C.parametrosDoMaterial(tr[id])), [{ borda: 0.4, miolo: 0.5, ponta: 0.9 }, { borda: 0.4, miolo: 0.5, ponta: 0.9 }, { borda: 0.8, miolo: 0.6, ponta: 0 }, { borda: 0.8, miolo: 0.6, ponta: 0 },
      { borda: 0.6 }, { borda: 0.7, miolo: 0.6, ponta: 0 }, { borda: 0.8, miolo: 0.8, ponta: 0 }, { borda: 0.8, miolo: 0.8, ponta: 0 }, { borda: 0, miolo: 0.6, ponta: 0 }]) &&
    PECAS.every((id) => Object.values(tr[id].material_parametros).every((o) => o.origem === 'regra')));

  // os pontos a 2,0 m: o esperado de TODOS os quadros da revisão 2 (do histórico, em pasta temporária) × o da revisão de hoje
  const pasta2 = path.join(tmp, 'rev2');
  mkdirSync(pasta2, { recursive: true });
  writeFileSync(path.join(pasta2, NOME + '.json'), JSON.stringify(rev2, null, 1) + '\n');
  const e2 = gerarPedido(indice, { composicao: NOME, pasta: pasta2, quadros: 'todos', saida: path.join(tmp, 'godot2') }).esperado;
  const ped3 = gerarPedido(indice, { composicao: NOME, quadros: 'todos', saida: path.join(tmp, 'godot3') }), e3 = ped3.esperado;
  let maior = 0, ondeMaior = '', estrutura = true, difs = 0, maior32 = 0;
  const anda = (a, b, onde) => {
    if (typeof a === 'number' && typeof b === 'number') { const d = Math.abs(a - b); if (d > 0) difs++; if (d > maior) { maior = d; ondeMaior = onde; } maior32 = Math.max(maior32, Math.abs(Math.fround(a) - Math.fround(b))); return; }
    if (a === null || b === null || typeof a !== 'object' || typeof b !== 'object') { if (a !== b) estrutura = false; return; }
    const ka = Object.keys(a), kb = Object.keys(b);
    if (!igual(ka, kb)) { estrutura = false; return; }
    for (const k of ka) anda(a[k], b[k], onde + '/' + k);
  };
  anda(e2.quadros, e3.quadros, 'quadros');
  confere('A 2,0 m OS PONTOS NÃO MUDAM: o esperado dos 25 quadros da revisão 2 e o da revisão de hoje têm a mesma estrutura e os mesmos números (âncoras, peças, luz, faíscas, tela); a maior diferença é de arredondamento do double (≤ 1e-12), e em float32, a conta do Godot, é zero',
    e2.quadros.length === 25 && e3.quadros.length === 25 && estrutura && maior <= 1e-12 && maior32 === 0, `maior ${maior} em ${ondeMaior}; em float32 ${maior32}`);
  console.log(`      (medido: ${difs} número(s) diferem entre os dois esperados, o maior por ${maior.toExponential(2)}${ondeMaior ? ' em ' + ondeMaior : ''}: 2,0 + (−1,15) no double dá 0,8500000000000002)`);
  confere('o resto do esperado é o mesmo (clipe, eixos, lados, fim), e a revisão e o sha256 dizem a composição nova',
    igual({ ...e2, quadros: 0, composicao_revisao: 0, composicao_sha256: 0 }, { ...e3, quadros: 0, composicao_revisao: 0, composicao_sha256: 0 }) && e3.composicao_revisao === 4 && e3.composicao_sha256 === sha(ARQ) && ped3.pedido.quadros.length === 25);

  // outras distâncias: a composição com o alvo de treino a d metros (cópia em pasta temporária) contra as contas do jogo
  const f32 = Math.fround, snap = (x, p) => f32(Math.floor(f32(f32(x / f32(p)) + f32(0.5))) * f32(p));
  const J = { raio: 1.2, passa: 0.15, raioXDesde: 1.0, sweep: 0.05, altura: 1.15 };      // WeaponStrikeVfx.cs: Lunge (raio 1,2; sweep 0,05), Overshoot 0,15, XrayFrom 1,0 (linhas conferidas em validar_f2e4.mjs)
  confere('as constantes das contas abaixo estão no WeaponStrikeVfx.cs: Lunge com raio 1,2 e sweep 0,05, Overshoot 0,15, XrayFrom 1,0, e as contas da cauda, do comprimento, do pulso e do sulco',
    temNoCs(WS, 'Lunge = new("Lunge", StrikeForm.Thrust, new Color(0.45f, 0.75f, 1f), 1.2f, 0.42f, 0f, 0.05, 0.08, 0.28, Sparks: 8)', 'style.Pulses >= 2 ? 0.45f : 0.15f', 'public const float XrayFrom = 1.0f;',
      'var from = Math.Max(0.35f, tip - style.Radius);', 'var length = Mathf.Snapped(Math.Max(0.6f, tip - from), 0.1f);', 'skip: Math.Max(0f, XrayFrom - from)',
      'style.Sweep * Math.Clamp((reach - 0.35f - from) / length, 0f, 1f)', 'var grooveFrom = Math.Max(0.3f, from - 0.1f);', 'var groove = Mathf.Snapped(Math.Max(0.5f, tip - grooveFrom), 0.25f);'));
  const jogoA = (d) => { const ponta = f32(f32(d) + f32(J.passa)), cauda = Math.max(f32(0.35), f32(ponta - f32(J.raio))), comprimento = snap(Math.max(f32(0.6), f32(ponta - cauda)), 0.1);
    const pular = Math.max(0, f32(f32(J.raioXDesde) - cauda)), sulcoDe = Math.max(f32(0.3), f32(cauda - f32(0.1)));
    return { cauda, comprimento, pular, raioX: pular > 0 ? (f32(comprimento - pular) > f32(0.2) ? snap(f32(comprimento - pular), 0.1) : null) : comprimento, sulcoDe, sulco: snap(Math.max(f32(0.5), f32(ponta - sulcoDe)), 0.25),
      nasce: J.sweep * Math.min(1, Math.max(0, f32(f32(f32(f32(d) - f32(0.35)) - cauda) / comprimento))) }; };
  const pastaD = path.join(tmp, 'dist');
  mkdirSync(pastaD, { recursive: true });
  const naDistancia = (d) => { const c = copia(bruto); c.alvo.distancia = { valor: d, origem: 'manual' }; writeFileSync(path.join(pastaD, NOME + '.json'), JSON.stringify(c, null, 1) + '\n');
    return gerarPedido(indice, { composicao: NOME, pasta: pastaD, quadros: '8', saida: path.join(tmp, 'godot_d') }).esperado.quadros[0].ancoras; };
  const DIST = [1.45, 1.6, 2.0, 3.0, 5.0];
  const porD = DIST.map((d) => ({ d, a: naDistancia(d), j: jogoA(d) }));
  confere('ALVO A OUTRA DISTÂNCIA (1,45; 1,6; 2,0; 3,0 e 5,0 m): a cauda da lança, o começo do sulco, o centro do pulso e o ponto do acerto da composição são os do jogo (a lança e o sulco acompanham o alvo); comprimento da lança 1,2, sulco 1,25 e o atraso do pulso 0,029167 s não mudam no jogo',
    porD.every(({ d, a, j }) => pertoV(a.lanca_cauda, [j.cauda, J.altura, 0.15], 1e-6) && pertoV(a.sulco, [j.sulcoDe, 0, 0], 1e-6) && pertoV(a.alvo_pulso, [d - 0.35, 1, 0], 1e-6) && pertoV(a.alvo_golpe, [d, 1, 0], 1e-6) &&
      perto(j.comprimento, 1.2, 1e-6) && j.sulco === 1.25 && perto(j.nasce, 0.05 * 0.7 / 1.2, 1e-6)),
    JSON.stringify(porD.map(({ d, a, j }) => [d, a.lanca_cauda, j.cauda, a.sulco, j.sulcoDe])));
  confere('ABAIXO DE 1,45 m (limitação escrita no contrato): a 1,2 m o jogo encurta a lança (cauda presa em 0,35; comprimento 1,0) e segura o sulco em 0,30; a composição põe a cauda a 0,15 e o sulco a 0,05 do herói',
    (() => { const a = naDistancia(1.2), j = jogoA(1.2); return perto(j.cauda, 0.35, 1e-6) && perto(j.comprimento, 1.0, 1e-6) && perto(j.sulcoDe, 0.3, 1e-6) && perto(a.lanca_cauda[0], 0.15, 1e-6) && perto(a.sulco[0], 0.05, 1e-6); })());
  // O RAIO-X DA LANÇA não acompanha o alvo como o resto: no jogo ele começa a XrayFrom (1,0 m) do HERÓI, não a uma distância
  // fixa do alvo, e a malha dele encurta. A âncora lanca_xray_cauda (1,00 antes do alvo) só é igual ao jogo a 2,0 m. Fica
  // escrito com os números (lacuna L2, que o contrato mantém): não é erro desta entrega, é o que a tabela do contrato dá.
  const rx = porD.map(({ d, a, j }) => ({ d, composta: a.lanca_xray_cauda[0], jogo: j.cauda + j.pular, comprimento_no_jogo: j.raioX }));
  confere('O RAIO-X DA LANÇA só é o do jogo a 2,0 m (L2): no jogo ele começa a 1,0 m do herói quando a cauda fica antes disso (alvo a menos de 2,05 m) e na cauda quando fica depois; a composição o põe sempre 1,00 antes do alvo, com 1,2 de comprimento',
    rx.every((x) => perto(x.composta, x.d - 1.0, 1e-6)) && perto(rx.find((x) => x.d === 2.0).jogo, 1.0, 1e-6) && perto(rx.find((x) => x.d === 2.0).composta, 1.0, 1e-6) && perto(rx.find((x) => x.d === 2.0).comprimento_no_jogo, 1.2, 1e-6) &&
    perto(rx.find((x) => x.d === 1.6).jogo, 1.0, 1e-6) && perto(rx.find((x) => x.d === 1.6).composta, 0.6, 1e-6) && rx.find((x) => x.d === 1.6).comprimento_no_jogo < 1.0 &&
    perto(rx.find((x) => x.d === 3.0).jogo, 1.95, 1e-6) && perto(rx.find((x) => x.d === 3.0).composta, 2.0, 1e-6) && perto(rx.find((x) => x.d === 3.0).comprimento_no_jogo, 1.2, 1e-6), JSON.stringify(rx));
  console.log('      (medido, raio-x da lança, começo em m à frente do herói: ' + rx.map((x) => `alvo a ${String(x.d).replace('.', ',')} m: composta ${x.composta.toFixed(2).replace('.', ',')}, jogo ${x.jogo.toFixed(2).replace('.', ',')} com ${x.comprimento_no_jogo.toFixed(1).replace('.', ',')} m`).join('; ') + ')');

  // ==== D. a exportação da habilidade ========================================================================================
  const destino = path.join(tmp, 'jogo_hab');
  const semFlag = cliJson('exportar', '--composicao', NOME, '--destino', destino);
  confere('exportar SEM --habilidade continua recusando a composição de habilidade (e diz o caminho certo); nada é criado',
    semFlag.ok === false && /é de habilidade \(902\)/.test(semFlag.erro) && /--habilidade/.test(semFlag.erro) && !existsSync(destino));
  confere('carregar.mjs HABILIDADES_DO_JOGO é Client/Assets/Efeitos/Habilidades, e o arquivo de uma habilidade é <id>.json',
    path.resolve(L.HABILIDADES_DO_JOGO) === path.resolve(RAIZ, 'Client', 'Assets', 'Efeitos', 'Habilidades') && EX.arquivoDaHabilidade(902) === path.join(L.HABILIDADES_DO_JOGO, '902.json') && EX.arquivoDaHabilidade(902, destino) === path.join(destino, '902.json'));
  const TABELA = 'Client/Scripts/Effects/Composicao/SkillEffectTable.cs';
  if (existsSync(path.join(RAIZ, TABELA))) confere('a pasta é a que o jogo lê (SkillEffectTable.cs: res://Assets/Efeitos/Habilidades) e a chave é a do contrato (MU_HABILIDADE_COMPOSTA)', temNoCs(TABELA, '"res://Assets/Efeitos/Habilidades"', '"MU_HABILIDADE_COMPOSTA"'));
  else console.log('      (não conferido: o cliente ainda não tem Client/Scripts/Effects/Composicao/SkillEffectTable.cs; a pasta e a chave são as do contrato)');
  const ex = cliJson('exportar', '--composicao', NOME, '--habilidade', '--destino', destino);
  const arq = path.join(destino, '902.json'), gravado = ex.ok ? JSON.parse(readFileSync(arq, 'utf8')) : null;
  confere('exportar --habilidade grava <destino>/902.json (o id da habilidade, não o clipe) e diz a habilidade e o clipe que o jogo pede', ex.ok === true && path.resolve(ex.arquivo) === path.resolve(arq) && existsSync(arq) && ex.habilidade === 902 && ex.clipe_no_jogo === 'SkillThrust' &&
    ex.substituiu === false && igual(readdirSync(destino), ['902.json']) && ex.sha256 === sha(arq) && ex.contagem.erros_objetivos === 0, ex.erro);
  if (gravado) {
    const { origem_bancada: ob, ...semOrigem } = gravado;
    confere('o arquivo exportado é a composição como está gravada (formato 1.4, com material_parametros em { valor, origem }) mais "origem_bancada": composição, revisão 4, sha256 dos bytes da origem, data, habilidade 902',
      igual(semOrigem, bruto) && ob.composicao === NOME && ob.revisao === 4 && ob.sha256 === sha(ARQ) && ob.habilidade === 902 && ob.clipe_no_jogo === 'SkillThrust' && /^\d{4}-\d{2}-\d{2}$/.test(ob.exportado_em) && ob.contagem.erros_objetivos === 0 &&
      igual(gravado.trilhas.find((t) => t.id === 'lanca').material_parametros, { borda: v(0.4), miolo: v(0.5), ponta: v(0.9) }) && igual(gravado.trilhas.find((t) => t.id === 'sulco_escuro').material_parametros, { borda: v(0.6) }));
    confere('oJogoIgnoraHabilidade (no resultado): o rastro (continua o do jogo, StartSkillTrail) e a distância e a lateral do alvo de treino (valem as do alvo real); nada mais',
      ex.o_jogo_ignora.length === 2 && /1 rastro\(s\) \(rastro_dir\)/.test(ex.o_jogo_ignora[0]) && /StartSkillTrail/.test(ex.o_jogo_ignora[0]) && /distância e a lateral do alvo de treino \(2 m; 0 m\)/.test(ex.o_jogo_ignora[1]) && /alvo real/.test(ex.o_jogo_ignora[1]) &&
      igual(EX.oJogoIgnoraHabilidade(bruto), ex.o_jogo_ignora));
  }
  confere('oJogoIgnoraHabilidade: trilha de bloco desconhecido entra na lista com o id e o bloco; composição sem rastro e sem alvo: lista vazia',
    (() => { const c = copia(bruto); c.trilhas.push({ id: 'fumaca1', bloco: 'fumaca', ligado: true }); const l = EX.oJogoIgnoraHabilidade(c);
      const limpa = copia(bruto); limpa.trilhas = limpa.trilhas.filter((t) => t.bloco !== 'rastro'); delete limpa.alvo;
      return l.length === 3 && /1 trilha\(s\) de bloco desconhecido \(fumaca1: fumaca\)/.test(l[2]) && EX.oJogoIgnoraHabilidade(limpa).length === 0; })());
  const denovo = cliJson('exportar', '--composicao', NOME, '--habilidade', '--destino', destino);
  const porCima = cliJson('exportar', '--composicao', NOME, '--habilidade', '902', '--destino', destino, '--substituir');
  confere('já existe: recusa sem --substituir (um arquivo por habilidade) e o arquivo fica como estava; com --substituir grava por cima; --habilidade 902 (com o id) também vale',
    denovo.ok === false && /já existe/.test(denovo.erro) && /um arquivo por habilidade: 902/.test(denovo.erro) && porCima.ok === true && porCima.substituiu === true && porCima.sha256 === sha(arq));
  const outraId = cliJson('exportar', '--composicao', NOME, '--habilidade', '903', '--destino', destino, '--substituir');
  const naoInteiro = cliJson('exportar', '--composicao', NOME, '--habilidade', 'abc', '--destino', destino, '--substituir');
  const ataque = cliJson('exportar', '--composicao', 'Attack_903', '--habilidade', '--destino', destino);
  confere('recusas: --habilidade com outro id (903); --habilidade que não é inteiro; composição de ataque normal com --habilidade (sem o campo "habilidade"); nada novo na pasta',
    outraId.ok === false && /é da habilidade 902/.test(outraId.erro) && naoInteiro.ok === false && /id inteiro/.test(naoInteiro.erro) && ataque.ok === false && /não é de habilidade/.test(ataque.erro) && igual(readdirSync(destino), ['902.json']));
  // composições de teste em pasta temporária: só o rastro; outra habilidade no mesmo clipe; erro objetivo; sem o acerto
  const pastaE = path.join(tmp, 'comp_e');
  mkdirSync(pastaE, { recursive: true });
  const gravaE = (c) => writeFileSync(path.join(pastaE, c.nome + '.json'), JSON.stringify(c, null, 1) + '\n');
  const soRastro = cli('criar-composicao', '--habilidade', '902', '--direita', '903', '--pasta', pastaE, '--json');
  const nomeRastro = soRastro.status === 0 ? JSON.parse(soRastro.stdout).nome : null;
  const exRastro = nomeRastro ? cliJson('exportar', '--composicao', nomeRastro, '--habilidade', '--pasta', pastaE, '--destino', path.join(tmp, 'jogo_r')) : { ok: null };
  confere('recusa: composição de habilidade só com o rastro (a do criar-composicao --habilidade): o jogo ignora os rastros e não teria o que desenhar; nada é criado',
    exRastro.ok === false && /não tem peça, rajada nem clarão ligados/.test(exRastro.erro) && !existsSync(path.join(tmp, 'jogo_r')), exRastro.erro);
  gravaE({ ...copia(bruto), nome: 'Prova_Outra', habilidade: 905 });
  const exOutra = cliJson('exportar', '--composicao', 'Prova_Outra', '--habilidade', '--pasta', pastaE, '--destino', path.join(tmp, 'jogo_o'));
  confere('recusa: o clipe da composição (SkillThrust) não é o que a habilidade dela (905) toca, lido do código do jogo (AnimationRules.SkillClip: SkillSlash); nada é criado',
    exOutra.ok === false && /é do clipe SkillThrust, e a habilidade 905 toca SkillSlash/.test(exOutra.erro) && !existsSync(path.join(tmp, 'jogo_o')), exOutra.erro);
  gravaE({ ...copia(bruto), nome: 'Prova_SemClipe', habilidade: 909 });
  const exSem = cliJson('exportar', '--composicao', 'Prova_SemClipe', '--habilidade', '--pasta', pastaE, '--destino', path.join(tmp, 'jogo_o'));
  confere('recusa: habilidade sem clipe próprio no jogo (909)', exSem.ok === false && /não tem clipe próprio/.test(exSem.erro), exSem.erro);
  const ruim = copia(bruto); ruim.nome = 'Prova_Ruim'; ruim.ancoras.push({ id: 'esq_ponta', tipo: 'arma', arma: 'esquerda', ponto: 'ponta' }); ruim.trilhas.find((t) => t.id === 'halo').onde.ancora = 'esq_ponta';
  gravaE(ruim);
  const exRuim = cliJson('exportar', '--composicao', 'Prova_Ruim', '--habilidade', '--pasta', pastaE, '--destino', path.join(tmp, 'jogo_x'));
  confere('recusa: composição com erro objetivo na medida (a peça numa âncora que não resolve: a arma esquerda, que o golpe não tem); nada é criado',
    exRuim.ok === false && /erro\(s\) objetivo\(s\)/.test(exRuim.erro) && !existsSync(path.join(tmp, 'jogo_x')), exRuim.erro);
  confere('recusa: composição sem o evento de acerto (o jogo dispara o efeito da habilidade no acerto)',
    /não tem o evento de acerto/.test(lanca(() => EX.conferirHabilidade(indice, { ...copia(bruto), eventos: [] })) || '') && EX.conferirHabilidade(indice, bruto).id === 902 && EX.conferirHabilidade(indice, bruto, 902).clipe === 'SkillThrust');
  // ---- o que o jogo recusaria (correção da revisão independente): a exportação recusa antes de gravar -------------------------
  const T = (c, id) => c.trilhas.find((t) => t.id === id);
  const regras = (f) => { const c = copia(bruto); f(c); const e = C.validar(c); return e.length ? ['INVÁLIDA: ' + e[0]] : EX.oJogoRecusaria(C.normalizar(c), 'SkillThrust').map((r) => r.regra); };
  confere('oJogoRecusaria: a prova não tem nada que o jogo recuse (lista vazia)', igual(EX.oJogoRecusaria(bruto, 'SkillThrust'), []));
  const CASOS = [
    ['nome desconhecido em fonte.parametros', 'parametro', (c) => { T(c, 'lanca').fonte.parametros.espessura = v(0.1, 'manual'); }],
    ['esconder_original: true (reservado)', 'peca', (c) => { T(c, 'lanca').esconder_original = v(true, 'manual'); }],
    ['relógio da peça desconhecido', 'peca', (c) => { const t = T(c, 'halo'); t.tempo = 'batidas'; for (const k of Object.keys(t)) if (t[k]?.valor?.tempo) t[k].valor.tempo = 'batidas'; }],
    ['eixo do giro desconhecido', 'peca', (c) => { T(c, 'marca').eixo_do_giro = v('w', 'manual'); }],
    ['material desconhecido', 'peca', (c) => { T(c, 'halo').material = v('fumaca', 'manual'); }],
    ['forma de trecho desconhecida numa curva', 'peca', (c) => { const k = T(c, 'halo').escala.valor.chaves; k[0] = [k[0][0], k[0][1], 'entra_cubica']; }],
    ['nome fora do catálogo', 'peca', (c) => { T(c, 'halo').fonte = { catalogo: 'estrela' }; }],
    ['forma do "quando" desconhecida', 'peca', (c) => { T(c, 'halo').quando = { depois_de: 'x' }; }],
    ['direção da rajada desconhecida', 'rajada', (c) => { T(c, 'faiscas').direcao = v('para_baixo', 'manual'); }],
    ['clarão com onde.seguir true (reservado)', 'clarao', (c) => { T(c, 'clarao').onde.seguir = v(true, 'manual'); }],
    ['clarão com onde.contato (reservado)', 'clarao', (c) => { T(c, 'clarao').onde = { contato: 'direita' }; }],
    ['clarão com relógio fracao_clipe na curva (reservado)', 'clarao', (c) => { T(c, 'clarao').energia.valor.tempo = 'fracao_clipe'; }],
    ['acerto fora de 0 a 1 (o validador aceita de -1 a 2)', 'acerto_fora', (c) => { c.eventos.find((e) => e.tipo === 'acerto').em.valor = 1.2; }],
    ['nome_no_jogo que não é o clipe da habilidade', 'clipe', (c) => { c.nome_no_jogo = 'OutroNome'; }],
    ['evento de tipo desconhecido com "em" que não é número', 'leitura', (c) => { c.eventos.push({ id: 'som', tipo: 'som', em: { valor: 'x' } }); }],
    ['âncora de tipo desconhecido com deslocamento que não é [x, y, z]', 'leitura', (c) => { c.ancoras.push({ id: 'nuvem', tipo: 'nuvem', deslocamento: 'x' }); }],
  ];
  const saidas = CASOS.map(([nome, esperada, f]) => [nome, esperada, regras(f)]);
  confere(`oJogoRecusaria: cada forma que o validador da bancada ACEITA (conserva) e o leitor do jogo recusa vira recusa, com a regra dela (${CASOS.length} formas: ${CASOS.map((x) => x[0]).join('; ')})`,
    saidas.every(([, e, r]) => igual(r, [e])), JSON.stringify(saidas.filter(([, e, r]) => !igual(r, [e]))));
  confere('oJogoRecusaria: trilha DESLIGADA com forma reservada não recusa (o jogo pula a trilha desligada); sem o acerto: "acerto"; só o rastro ligado: "vazio"; arquivo sem validar com material_parametros.brilho: "material"; duas recusas de uma vez saem as duas',
    igual(regras((c) => { const t = T(c, 'halo'); t.esconder_original = v(true, 'manual'); t.ligado = false; }), []) &&
    igual(EX.oJogoRecusaria({ ...copia(bruto), eventos: [] }, 'SkillThrust').map((r) => r.regra), ['acerto']) &&
    igual(EX.oJogoRecusaria({ ...copia(bruto), trilhas: bruto.trilhas.map((t) => (t.bloco === 'rastro' ? t : { ...t, ligado: false })) }, 'SkillThrust').map((r) => r.regra), ['vazio']) &&
    (() => { const c = copia(bruto); T(c, 'lanca').material_parametros.brilho = v(0.3); return igual(EX.oJogoRecusaria(c, 'SkillThrust').map((r) => r.regra), ['material']); })() &&
    igual(regras((c) => { T(c, 'lanca').fonte.parametros.espessura = v(0.1, 'manual'); T(c, 'clarao').onde.seguir = v(true, 'manual'); }), ['clarao', 'parametro']));   // na ordem das trilhas do arquivo
  const exportaE = (nome, f) => { const c = copia(bruto); c.nome = nome; f(c); gravaE(c); const d = path.join(tmp, 'jogo_' + nome); return { r: cliJson('exportar', '--composicao', nome, '--habilidade', '--pasta', pastaE, '--destino', d), d }; };
  const qa = exportaE('Prova_Brilho', (c) => { T(c, 'lanca').material_parametros.brilho = v(0.3); });
  confere('A REPRODUÇÃO DA REVISÃO: material_parametros.brilho na lança → exportar --habilidade recusa (a composição não é válida) e nada é criado',
    qa.r.ok === false && qa.r.erro.includes('não é válida') && qa.r.erro.includes('material_parametros.brilho') && !existsSync(qa.d), qa.r.erro);
  const pe = exportaE('Prova_Param', (c) => { T(c, 'lanca').fonte.parametros.espessura = v(0.1, 'manual'); });
  confere('válida para a bancada e recusada pelo jogo (nome desconhecido em fonte.parametros): exportar --habilidade recusa dizendo a peça, o motivo e a regra; nada é criado',
    pe.r.ok === false && pe.r.erro.includes('o jogo recusaria a composição Prova_Param inteira') && pe.r.erro.includes('peça lanca') && pe.r.erro.includes('"espessura"') && pe.r.erro.includes('[parametro]') && !existsSync(pe.d), pe.r.erro);
  const rs = exportaE('Prova_Seguir', (c) => { T(c, 'clarao').onde.seguir = v(true, 'manual'); });
  confere('forma reservada num clarão ligado (onde.seguir true): exportar --habilidade recusa; nada é criado',
    rs.r.ok === false && rs.r.erro.includes('o jogo recusaria') && rs.r.erro.includes('clarão clarao') && rs.r.erro.includes('[clarao]') && !existsSync(rs.d), rs.r.erro);
  const dl = exportaE('Prova_Desligada', (c) => { const t = T(c, 'halo'); t.esconder_original = v(true, 'manual'); t.ligado = false; });
  confere('a forma reservada numa peça DESLIGADA não impede: exporta (o jogo não lê a trilha desligada)', dl.r.ok === true && existsSync(path.join(dl.d, '902.json')), dl.r.erro);
  const COMP_MATH = 'Client/Scripts/Effects/Composicao/CompositionMath.cs';
  if (existsSync(path.join(RAIZ, LEITOR)) && existsSync(path.join(RAIZ, TABELA_HAB)) && existsSync(path.join(RAIZ, COMP_MATH))) {
    confere('as regras do jogo que a exportação espelha são as do código (SkillEffectTable.Unfit lido): habilidade = nome do arquivo; acerto que existe e é de 0 a 1; clipe = nome_no_jogo; peça recusada; rajada ou clarão recusado; nada ligado. E o leitor só lê trilha com "ligado": true',
      temNoCs(TABELA_HAB, 'if (c.Skill != id) return', 'if (c.Impact is not { } impact) return "não tem evento de acerto";', 'if (!(impact >= 0 && impact <= 1)) return', 'if (c.GameName != clip) return',
        'if (c.RefusedPieces.Count > 0) return', 'if (c.RefusedBlocks.Count > 0) return', 'if (c.Pieces.Count + c.Bursts.Count + c.Flashes.Count == 0) return') &&
      temNoCs(LEITOR, 'GameName = Text(root, "nome_no_jogo") is { Length: > 0 } game ? game : clip', 'if (!(t.TryGetProperty("ligado", out var on) && on.ValueKind == JsonValueKind.True)) continue;',
        'public double? Impact => Events.FirstOrDefault(e => e.Kind == "acerto")?.At;'));
    confere('cada recusa espelhada existe no leitor do jogo (EffectComposition.cs lido): relógio, nome do catálogo, parâmetro da peça, esconder_original, material, eixo, quando e onde da peça; seguir e contato do clarão; onde e direção da rajada',
      temNoCs(LEITOR, 'if (CompositionMath.ClockOf(clockName) is not { } clock) { problem =', 'if (!PieceCatalog.TryGetValue(name, out var known)) { problem =', 'if (Array.IndexOf(known, p.Name) < 0) { problem =',
        'if (t.TryGetProperty("esconder_original", out _) && Flag(t, "esconder_original", where))', 'if (MaterialOf(name) is not { } named) { problem =', 'if (CompositionMath.AxisOf(name) is not { } known) { problem =',
        'if (!hasAt && !hasEvent) { problem =', 'if (anchor.Length == 0) { problem =', 'else if (place.TryGetProperty("seguir", out _) && Flag(place, "seguir", where)) problem =',
        'problem = place.TryGetProperty("contato", out _) ?', 'else if (!hasAnchor && !hasContact) problem =', 'default: problem ??= $"direção'));
    const cs = texto(LEITOR), bloco = cs.slice(cs.indexOf('PieceCatalog { get; }'), cs.indexOf('};', cs.indexOf('PieceCatalog { get; }')));
    const doJogo = bloco.split('\n').filter((l) => l.includes('] = [')).map((l) => [l.slice(l.indexOf('["') + 2, l.indexOf('"]')), l.slice(l.indexOf('= [') + 3, l.lastIndexOf(']')).split(',').map((x) => x.trim().replaceAll('"', ''))]);
    confere('os nomes que o leitor do jogo conhece são os da bancada (lidos do código): o catálogo de peças com os parâmetros de cada uma, na ordem; os materiais; os relógios da peça; os eixos; as formas de trecho; as direções da rajada; e a versão menor (4)',
      doJogo.length === C.NOMES_DO_CATALOGO.length && doJogo.length >= 8 && doJogo.every(([n, ps]) => igual(C.entradaDoCatalogo(n)?.parametros.map((p) => p.nome), ps)) &&
      temNoCs(LEITOR, '"brilho" => PieceMaterial.Glow, "brilho_frente" => PieceMaterial.GlowOnTop, "sombra" => PieceMaterial.Dark, "proprio" => PieceMaterial.Own, _ => null') && igual(C.MATERIAIS, ['brilho', 'brilho_frente', 'sombra', 'proprio']) &&
      temNoCs(COMP_MATH, 'name switch { "real_s" => PieceClock.RealSeconds, "fracao_clipe" => PieceClock.ClipFraction, _ => null }', 'name switch { "x" => 0, "y" => 1, "z" => 2, _ => null }') && igual(C.EIXOS, ['x', 'y', 'z']) &&
      temNoCs(LEITOR, 'case "linear": break;', 'case "sai_cubica": shape = CurveShape.EaseOutCubic; break;', 'case "normal_do_alvo":', 'case "contra_a_lamina":', 'case "para_cima":', 'public const int MinorVersion = 4;') &&
      igual(C.DIRECOES, ['normal_do_alvo', 'contra_a_lamina', 'para_cima']) && C.VERSAO_MENOR === 4, JSON.stringify(doJogo));
  } else console.log('      (não conferido: o cliente não tem o leitor, a tabela das habilidades ou as contas da composição)');
  confere('criar-composicao --habilidade sem o id continua recusando (o --habilidade sozinho só vale no exportar)',
    (() => { const r = cliJson('criar-composicao', '--habilidade', '--direita', '903', '--pasta', pastaE); return r.ok === false && /faltou o id/.test(r.erro); })());

  // o arquivo de verdade
  const REAL = path.join(L.HABILIDADES_DO_JOGO, '902.json');
  confere('Client/Assets/Efeitos/Habilidades tem um arquivo só, 902.json, e ele é a prova como está gravada hoje (revisão 4; o sha256 da origem é o do arquivo da composição) mais "origem_bancada"',
    (() => { if (!existsSync(REAL)) return false; const g = JSON.parse(readFileSync(REAL, 'utf8')), { origem_bancada: ob, ...resto } = g;
      return igual(readdirSync(L.HABILIDADES_DO_JOGO).filter((f) => !f.endsWith('.import') && !f.endsWith('.uid')), ['902.json']) && igual(resto, bruto) && ob.sha256 === sha(ARQ) && ob.revisao === 4 && ob.habilidade === 902 && ob.composicao === NOME; })());
  confere('o arquivo de verdade é o que a exportação gera hoje (exportar de novo em pasta temporária dá o mesmo conteúdo, fora a data)',
    (() => { if (!existsSync(REAL) || !gravado) return false; const a = JSON.parse(readFileSync(REAL, 'utf8')), b = copia(gravado); a.origem_bancada.exportado_em = b.origem_bancada.exportado_em = '-'; return igual(a, b); })());
  confere('a pasta dos rastros de ataque (Client/Assets/Efeitos/Composicoes) continua com os seis arquivos de clipe, nenhum de habilidade',
    (() => { const fs = readdirSync(L.COMPOSICOES_DO_JOGO).filter((f) => f.endsWith('.json')); return fs.length === 6 && fs.every((f) => !('habilidade' in JSON.parse(readFileSync(path.join(L.COMPOSICOES_DO_JOGO, f), 'utf8')))); })());
} catch (e) {
  confere('o teste rodou até o fim', false, e.stack || e.message);
} finally {
  if (process.env.BANCADA_F2E5_GUARDAR) { try { cpSync(tmp, path.resolve(process.env.BANCADA_F2E5_GUARDAR), { recursive: true }); } catch { /* nada */ } }
  rmSync(tmp, { recursive: true, force: true });
}
const depois = PASTAS.map(foto);
confere('nada foi gravado nas pastas de verdade (composições, histórico da prova, as duas pastas do jogo): sha256 de cada arquivo igual antes e depois', igual(antes, depois));
console.log(`\n${oks} conferência(s) OK, ${falhas} falha(s).`);
process.exit(falhas ? 1 : 0);
