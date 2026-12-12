// Bancada de Animação, F2-E1 e F2-E2: o formato 1.2 da composição (rastro de habilidade e bloco clarão).
//
//   node Tools/Bancada/testes/validar_f2e1e2.mjs
//
// A. CONTAS PURAS, refeitas aqui à mão e conferidas contra os módulos:
//      curva (pagina/curvas.js)   antes da primeira chave vale a primeira; depois da última, a última; no trecho,
//                                 x = (u − tᵢ) ÷ (tᵢ₊₁ − tᵢ), f = x ou 1 − (1 − x)·(1 − x)·(1 − x), v = vᵢ + (vᵢ₊₁ − vᵢ)·f
//      clarão (pagina/clarao.js)  disparo = acerto × duração + atraso_s (ou em × duração); idade = (t − disparo) ÷ v;
//                                 aceso = 0 ≤ idade ≤ t da última chave; energia = curva(idade) ou 0; fim = disparo + t_última × v
//      cor viva (pagina/cores.js) a mesma matiz e o mesmo valor, saturação min(1, s × 1,6 + 0,1)
//    e o esperado.json do adaptador (Tools/Efeitos/TesteComposicao) traz os três grupos novos em dia com essas contas.
// B. A TABELA DAS HABILIDADES vem dos .cs do jogo pelo índice (servir.py habilidades()): o teste quebra se a leitura não
//    achar nada, e confere alguns valores com uma leitura própria do .cs, feita aqui de outro jeito.
// C. FORMATO: o que usa algo novo grava versao_menor 2; o que não usa continua como estava (as seis composições gravadas e
//    as seis exportadas regravam iguais); a forma reservada do clarão é conservada, não desenhada, com aviso; página e
//    servidor normalizam igual. (Os casos de aceita/recusa estão em casos_composicao.json, lidos pelos dois validadores.)
// D. criar-composicao --habilidade: o rastro que o jogo liga na habilidade, com os valores lidos do jogo, tudo "regra".
// E. O CLARÃO no registro (classes e contas), no desenho da fita (cores.js corDaFita) e no esperado para o Godot.
// Tudo em pasta temporária: as pastas de composições (a da bancada e a do jogo) são conferidas antes e depois.

import { readFileSync, existsSync, readdirSync, mkdtempSync, rmSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import os from 'node:os';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as C from '../pagina/composicao.js';
import * as Cv from '../pagina/curvas.js';
import * as Cl from '../pagina/clarao.js';
import * as Cor from '../pagina/cores.js';
import * as K8 from '../composicoes.mjs';
import * as EX from '../exportar.mjs';
import * as CG from '../pagina/comparar_godot.js';
import { LIMITES_EFEITO } from '../pagina/rastro.js';
import { CONTRATO, METRICAS_EFEITO } from '../pagina/efeitos_registro.js';
import { textoParaCurva, curvaParaTexto } from '../pagina/editores.js';
import { gerarPedido, TOLERANCIAS } from '../godot.mjs';

const AQUI = path.dirname(fileURLToPath(import.meta.url)), BANCADA = path.join(AQUI, '..'), RAIZ = path.join(BANCADA, '..', '..');
const CLI = path.join(BANCADA, 'cli.mjs');
let falhas = 0, oks = 0;
const confere = (nome, ok, det = '') => { console.log(`${ok ? 'OK    ' : 'FALHOU'} ${nome}${det ? ' — ' + det : ''}`); if (ok) oks++; else falhas++; };
const perto = (a, b, tol = 1e-12) => Math.abs(a - b) <= tol;
const pertoV = (a, b, tol = 1e-12) => a.length === b.length && a.every((x, i) => perto(x, b[i], tol));
const igual = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const copia = (o) => JSON.parse(JSON.stringify(o));
const lanca = (f) => { try { f(); return null; } catch (e) { return e.message; } };
const sha = (p) => createHash('sha256').update(readFileSync(p)).digest('hex');
const foto = (d) => (existsSync(d) ? readdirSync(d, { withFileTypes: true }).filter((e) => e.isFile()).map((e) => e.name).sort().map((f) => `${f}:${sha(path.join(d, f))}`).join('|') : '(não existe)');
const cli = (...a) => spawnSync(process.execPath, [CLI, ...a], { encoding: 'utf8', timeout: 300000 });
const ler = (...p) => readFileSync(path.join(RAIZ, ...p), 'utf8');
const pyNormalizar = (c) => K8.py('print(json.dumps(K.normalizar(d["c"])))', { c });
const pyValidar = (c) => K8.py('print(json.dumps(K.validar(d["c"])))', { c });

const PASTA_BANCADA = path.join(BANCADA, 'composicoes'), PASTA_JOGO = L.COMPOSICOES_DO_JOGO;
const antes = { bancada: foto(PASTA_BANCADA), jogo: foto(PASTA_JOGO) };
const indice = L.lerIndice();
const tmp = mkdtempSync(path.join(os.tmpdir(), 'bancada-f2e1e2-'));

try {
  // ==== A. contas puras ======================================================================================================
  console.log('== A. curva, clarão e cor viva (contas refeitas à mão)');
  const GOLPE = [[0, 1.6], [0.2, 0]], GIRO = [[0, 2, 'sai_cubica'], [0.45, 0]];
  confere('curva: uma chave só vale ela antes, nela e depois', Cv.curva([[0.1, 1.6]], 0) === 1.6 && Cv.curva([[0.1, 1.6]], 0.1) === 1.6 && Cv.curva([[0.1, 1.6]], 3) === 1.6);
  confere('curva: antes da primeira chave e u negativo dão a primeira; depois da última, a última', Cv.curva(GOLPE, -0.5) === 1.6 && Cv.curva([[0.1, 2], [0.3, 0.5]], 0.05) === 2 && Cv.curva([[0.1, 2], [0.3, 0.5]], 9) === 0.5);
  confere('curva: exatamente numa chave dá o valor dela', Cv.curva([[0, 0], [0.05, 1.6, 'sai_cubica'], [0.2, 0.4], [0.5, 0]], 0.05) === 1.6 && Cv.curva([[0, 0], [0.05, 1.6, 'sai_cubica'], [0.2, 0.4], [0.5, 0]], 0.2) === 0.4);
  confere('curva linear: no meio de 1,6 → 0 dá 0,8; a um quarto dá 1,2', perto(Cv.curva(GOLPE, 0.1), 0.8) && perto(Cv.curva(GOLPE, 0.05), 1.2));
  // sai_cubica no meio: x = 0,5; f = 1 − 0,5·0,5·0,5 = 0,875; v = 2 + (0 − 2)·0,875 = 0,25
  confere('curva sai_cubica: no meio de 2 → 0 dá 0,25 (f = 1 − 0,5³ = 0,875)', perto(Cv.curva(GIRO, 0.225), 0.25));
  // a um terço: x = 1/3; f = 1 − (2/3)³ = 19/27; v = 2·(1 − 19/27) = 16/27
  confere('curva sai_cubica: a um terço dá 16/27', perto(Cv.curva(GIRO, 0.15), 16 / 27, 1e-12));
  confere('curva: a forma é a da chave que COMEÇA o trecho (o trecho seguinte ao sai_cubica é linear)', perto(Cv.curva([[0, 2, 'sai_cubica'], [1, 1], [2, 0]], 1.5), 0.5) && perto(Cv.curva([[0, 2, 'sai_cubica'], [1, 1], [2, 0]], 0.5), 2 - 0.875));
  confere('curva: sem chave nenhuma lança', /pelo menos uma chave/.test(lanca(() => Cv.curva([], 0)) || ''));
  confere('curva: duração = t da última chave; máximo = maior chave; valor final = a última', Cv.duracaoDaCurva(GIRO) === 0.45 && Cv.maximoDaCurva([[0, 0], [0.05, 1.6], [0.2, 0.4]]) === 1.6 && Cv.valorFinal([[0, 2], [0.45, 0.4]]) === 0.4);
  // o máximo está numa chave: varrendo os dois trechos conhecidos nada passa da maior chave
  let passou = false;
  for (const ch of [GOLPE, GIRO, [[0, 0, 'sai_cubica'], [0.1, 3], [0.4, 1, 'sai_cubica'], [0.9, 2]]]) for (let u = 0; u <= 1; u += 0.001) if (Cv.curva(ch, u) > Cv.maximoDaCurva(ch) + 1e-12) passou = true;
  confere('curva: varrendo de 1 em 1 ms, nenhum valor passa da maior chave (linear e sai_cubica são monótonos)', !passou);

  const T = 0.8, AC = 0.32;
  confere('clarão: disparo = acerto × duração + atraso_s; solto = em × duração', perto(Cl.instanteDoDisparo({ acerto: AC, duracao: T, atraso_s: 0.05 }), 0.306) && perto(Cl.instanteDoDisparo({ acerto: AC, duracao: T, em: 0.5 }), 0.4) && Cl.instanteDoDisparo({ acerto: AC, duracao: T, atraso_s: 0 }) === AC * T);
  for (const v of [0.85, 1, 1.8]) {
    const d = 0.256, fim = d + 0.2 * v;
    const meio = Cl.clarao({ acerto: AC, duracao: T, atraso_s: 0, chaves: GOLPE, velocidade_do_golpe: v, t: d + 0.1 * v });
    const ok = perto(meio.disparo_s, d) && perto(meio.idade_s, 0.1) && meio.aceso === true && perto(meio.energia, 0.8) && perto(meio.fim_s, fim)
      && Cl.aceso(GOLPE, d, d - 0.001, v) === false && Cl.energiaEm(GOLPE, d, d - 0.001, v) === 0
      && Cl.aceso(GOLPE, d, d, v) === true && Cl.energiaEm(GOLPE, d, d, v) === 1.6
      && Cl.aceso(GOLPE, d, fim + 0.001, v) === false && Cl.energiaEm(GOLPE, d, fim + 0.001, v) === 0
      && perto(Cl.idadeReal(d + 0.09, d, v), 0.09 / v);
    confere(`clarão a ${v}×: 0,1 s reais depois do disparo a idade é 0,1 e a energia 0,8; o fim é disparo + 0,2 × ${v}; apagado antes e depois`, ok);
  }
  confere('clarão a 1× com números exatos: no fim exato (0,25 + 0,5 = 0,75) ainda aceso, com a energia da última chave', igual(Cl.clarao({ acerto: 0, duracao: 1, em: 0.25, chaves: [[0, 2, 'sai_cubica'], [0.5, 0.25]], velocidade_do_golpe: 1, t: 0.75 }), { disparo_s: 0.25, idade_s: 0.5, aceso: true, energia: 0.25, fim_s: 0.75 }));
  confere('clarão: a curva que começa depois do disparo vale a primeira chave desde o disparo', Cl.energiaEm([[0.125, 3], [0.5, 0]], 0.25, 0.3125, 1) === 3 && Cl.aceso([[0.125, 3], [0.5, 0]], 0.25, 0.25, 1));
  confere('clarão: velocidade do golpe 0 ou negativa lança', !!lanca(() => Cl.idadeReal(1, 0, 0)) && !!lanca(() => Cl.fimDoClarao(GOLPE, 0, -1)));

  // cor viva: cinza 0,5 → s' = 0,1, matiz 0 → (v, v(1 − s'), v(1 − s')) = (0,5; 0,45; 0,45)
  confere('cor viva: cinza 0,5 vira (0,5; 0,45; 0,45)', pertoV(Cor.corViva(0.5, 0.5, 0.5), [0.5, 0.45, 0.45]));
  confere('cor viva: vermelho puro fica igual; preto fica preto; branco vira (1; 0,9; 0,9)', pertoV(Cor.corViva(1, 0, 0), [1, 0, 0]) && pertoV(Cor.corViva(0, 0, 0), [0, 0, 0]) && pertoV(Cor.corViva(1, 1, 1), [1, 0.9, 0.9]));
  // Lunge (0,45; 0,75; 1): máx azul; d = 0,55; h6 = 4 + (0,45 − 0,75)/0,55; s = 0,55 → s' = 0,98; i = 3, f = h6 − 3
  { const f = 4 + (0.45 - 0.75) / 0.55 - 3; confere('cor viva: a cor da Estocada (0,45; 0,75; 1) vira (0,02; 1 − 0,98·f; 1)', pertoV(Cor.corViva(0.45, 0.75, 1), [0.02, 1 - 0.98 * f, 1], 1e-12)); }
  // matiz que dá a volta (1; 0,2; 0,6): h = (0,2 − 0,6)/0,8 = −0,5 → /6 + 1; s = 0,8 → s' = 1; i = 5, f = 0,5 → (v, p, q) = (1; 0; 0,5)
  confere('cor viva: matiz que dá a volta (1; 0,2; 0,6) vira (1; 0; 0,5)', pertoV(Cor.corViva(1, 0.2, 0.6), [1, 0, 0.5], 1e-12));
  { // propriedade: a matiz e o valor não mudam, a saturação segue a regra
    let ok = true;
    for (const [r, g, b] of [[0.8, 0.9, 1], [1, 0.72, 0.2], [0.2, 1, 0.55], [0.55, 0.28, 1], [0.3, 0.5, 0.7], [0.9, 0.92, 1]]) {
      const [h, s, v] = Cor.paraHsv(r, g, b), [h2, s2, v2] = Cor.paraHsv(...Cor.corViva(r, g, b));
      if (!perto(h, h2, 1e-9) || !perto(v, v2) || !perto(s2, Math.min(1, s * 1.6 + 0.1), 1e-9)) ok = false;
    }
    confere('cor viva: em seis cores a matiz e o valor ficam e a saturação vira min(1, s × 1,6 + 0,1)', ok);
  }
  confere('cor: "#rrggbb" ida e volta; a fração do jogo arredonda para 1/255', Cor.rgbParaHex(Cor.hexParaRgb('#4099ff')) === '#4099ff' && Cor.rgbParaHex([0.25, 0.6, 1]) === '#4099ff' && Cor.rgbParaHex([1, 0.72, 0.2]) === '#ffb833');
  { // a fita: sem os campos vale saturar false e miolo 0,3; a ponta vai 15% para o branco, a base não
    const f0 = Cor.corDaFita({ cor: '#cce6ff', forca: 1.6 }), rgb = Cor.hexParaRgb('#cce6ff');
    const ok0 = pertoV(f0.base, rgb) && pertoV(f0.ponta, rgb.map((x) => x + (1 - x) * 0.15));
    const fs = Cor.corDaFita({ cor: [0.45, 0.75, 1], forca: 1.0, saturar: true, miolo: 0.05 }), viva = Cor.corViva(0.45, 0.75, 1).map((x) => x / 1.6);
    confere('fita: sem saturar e sem miolo no arquivo, a base é a cor e a ponta vai 15% para o branco (miolo 0,3 × 0,5)', ok0);
    confere('fita saturada: a cor passa pelo corViva, força 1,0 desenha a 1/1,6, a ponta vai 2,5% para o branco (miolo 0,05 × 0,5)', pertoV(fs.base, viva) && pertoV(fs.ponta, viva.map((x) => x + (1 - x) * 0.025)));
    confere('fita: miolo 2 leva a ponta ao branco; miolo 0 não muda nada; força acima de 1,6 prende em 1', pertoV(Cor.corDaFita({ cor: '#336699', forca: 1.6, miolo: 2 }).ponta, [1, 1, 1]) && igual(Cor.corDaFita({ cor: '#336699', forca: 1.6, miolo: 0 }).ponta, Cor.corDaFita({ cor: '#336699', forca: 1.6, miolo: 0 }).base) && Cor.corDaFita({ cor: '#ffffff', forca: 4 }).base.every((x) => x === 1));
  }

  // o esperado.json do adaptador: em dia, e os três grupos novos são estas contas
  const gerador = path.join(RAIZ, 'Tools', 'Efeitos', 'TesteComposicao', 'gerar_esperado.mjs');
  const emDia = spawnSync(process.execPath, [gerador, 'conferir'], { encoding: 'utf8', timeout: 120000 });
  confere('esperado.json do adaptador em dia com a bancada (gerar_esperado.mjs conferir)', emDia.status === 0, (emDia.stdout || emDia.stderr || '').trim().split('\n').pop());
  const espAd = JSON.parse(ler('Tools', 'Efeitos', 'TesteComposicao', 'esperado.json'));
  confere('esperado.json do adaptador: grupos "curvas", "clarao" e "cor_viva" como listas de { entrada, saida }', ['curvas', 'clarao', 'cor_viva'].every((g) => Array.isArray(espAd[g]) && espAd[g].length >= 10 && espAd[g].every((x) => x.entrada && x.saida)));
  confere('grupo curvas: saida.v = curva(entrada.chaves, entrada.u) em todos', espAd.curvas.every((x) => x.saida.v === Cv.curva(x.entrada.chaves, x.entrada.u)));
  confere('grupo curvas: tem uma chave só, antes, numa chave, depois, linear, sai_cubica e u negativo', espAd.curvas.some((x) => x.entrada.chaves.length === 1) && espAd.curvas.some((x) => x.entrada.u < 0) && espAd.curvas.some((x) => x.entrada.chaves.some((k) => k[2] === 'sai_cubica')) && espAd.curvas.some((x) => x.entrada.chaves.some((k) => k[0] === x.entrada.u)));
  confere('grupo clarao: saida = clarao(entrada) em todos; velocidades 0,85, 1 e 1,8; aceso e apagado; "em" e "atraso_s"', espAd.clarao.every((x) => igual(x.saida, Cl.clarao(x.entrada)) && ('em' in x.entrada) !== ('atraso_s' in x.entrada)) && [0.85, 1, 1.8].every((v) => espAd.clarao.some((x) => x.entrada.velocidade_do_golpe === v)) && espAd.clarao.some((x) => x.saida.aceso) && espAd.clarao.some((x) => !x.saida.aceso) && espAd.clarao.some((x) => 'em' in x.entrada));
  confere('grupo clarao: apagado tem energia 0; a saída tem só disparo_s, idade_s, aceso, energia, fim_s', espAd.clarao.every((x) => (x.saida.aceso || x.saida.energia === 0) && igual(Object.keys(x.saida), ['disparo_s', 'idade_s', 'aceso', 'energia', 'fim_s'])));
  confere('grupo cor_viva: saida.rgba = corViva(entrada.rgba) com o alfa igual, em todos', espAd.cor_viva.every((x) => igual(x.saida.rgba, [...Cor.corViva(x.entrada.rgba[0], x.entrada.rgba[1], x.entrada.rgba[2]), x.entrada.rgba[3]])));

  // ==== B. a tabela das habilidades lida do jogo ===============================================================================
  console.log('== B. tabela das habilidades (lida dos .cs pelo índice)');
  const H = indice.habilidades, R = H?.rastro;
  confere('o índice traz "habilidades" e a leitura achou tudo (nao_lido vazio)', !!H && Array.isArray(H.nao_lido) && H.nao_lido.length === 0, JSON.stringify(H?.nao_lido));
  confere('leitura não vazia: pelo menos 10 clipes, 9 cores próprias, 7 saturadas, a cor padrão, os dois miolos e o ajuste da saturação', Object.keys(H.clipes).length >= 10 && Object.keys(R.cores).length >= 9 && R.saturadas.length >= 7 && Array.isArray(R.padrao?.cor) && typeof R.saturado?.miolo === 'number' && typeof R.comum?.forca === 'number' && typeof R.viva?.fator === 'number');
  // leitura própria do .cs, de outro jeito (linha a linha), para dois golpes e as constantes
  const skillsCs = ler('Client', 'Scripts', 'Game.Skills.cs'), golpesCs = ler('Client', 'Scripts', 'Effects', 'WeaponStrikeVfx.cs'), fitaCs = ler('Client', 'Scripts', 'Effects', 'WeaponTrail.cs');
  const regrasCs = ler('Server', 'src', 'MuClassicEvolution.Server.Persistence', 'AnimationRules.cs'), idsCs = ler('Server', 'src', 'MuClassicEvolution.Server.Persistence', 'ClassicSkills.cs');
  const tresNumeros = (linha) => { const m = linha.match(/new Color\(([^)]*)\)/) || linha.match(/= new\(([^)]*)\)/); return m ? m[1].split(',').map((x) => Number(x.trim().replace(/f$/, ''))) : null; };
  const linhaCom = (txt, trecho) => txt.split('\n').find((l) => l.includes(trecho)) || '';
  const lungeCs = tresNumeros(linhaCom(golpesCs, 'StrikeStyle Lunge =')), windCs = tresNumeros(linhaCom(ler('Client', 'Scripts', 'Effects', 'TwistingSlashVfx.cs'), 'Color Wind ='));
  const idDe = (nome) => Number((idsCs.match(new RegExp(`\\b${nome} = (\\d+)`)) || [])[1]);
  confere('ids lidos à parte do ClassicSkills.cs: Lunge 902, TwistingSlash 906, DeathStab 908', idDe('Lunge') === 902 && idDe('TwistingSlash') === 906 && idDe('DeathStab') === 908 && H.nomes['902'] === 'Lunge' && H.nomes['906'] === 'TwistingSlash');
  confere('cor da Estocada (902) = a da linha "StrikeStyle Lunge" de WeaponStrikeVfx.cs', Array.isArray(lungeCs) && igual(R.cores['902'].cor, lungeCs.slice(0, 3)) && R.cores['902'].alfa === 1 && R.cores['902'].de === 'WeaponStrikeVfx.Lunge', JSON.stringify(lungeCs));
  confere('cor do Giratório (906) = a da linha "Color Wind" de TwistingSlashVfx.cs', Array.isArray(windCs) && igual(R.cores['906'].cor, windCs.slice(0, 3)) && R.cores['906'].de === 'TwistingSlashVfx.Wind', JSON.stringify(windCs));
  confere('clipes = as linhas de AnimationRules.SkillClip: 902 SkillThrust, 906 SkillSpin, 908 SkillDeathStab', H.clipes['902'] === 'SkillThrust' && H.clipes['906'] === 'SkillSpin' && H.clipes['908'] === 'SkillDeathStab' && /902 => "SkillThrust"/.test(regrasCs) && /906 => "SkillSpin"/.test(regrasCs));
  const estilosCs = [...skillsCs.matchAll(/ClassicSkills\.(\w+) => WeaponStrikeVfx\.\w+/g)].map((m) => idDe(m[1]));
  confere('saturadas = as habilidades de StrikeStyleOf mais o Golpe Mortal (StartSkillTrail)', estilosCs.length === 6 && igual(R.saturadas, [...new Set([...estilosCs, 908])].sort((a, b) => a - b)) && /is not null \|\| s\.SkillId == ClassicSkills\.DeathStab/.test(skillsCs), JSON.stringify(R.saturadas));
  confere('miolo e força de WeaponTrail.Follow: saturado 0,05 e 1,0; comum 0,3 e 1,6', igual(R.saturado, { miolo: 0.05, forca: 1 }) && igual(R.comum, { miolo: 0.3, forca: 1.6 }) && fitaCs.includes('saturated ? 0.05f : 0.3f') && fitaCs.includes('saturated ? 1.0f : 1.6f'));
  confere('o ajuste do WeaponTrail.Vivid (× 1,6 + 0,1) é o de cores.js', igual(R.viva, Cor.VIVA) && fitaCs.includes('sat * 1.6f + 0.1f'));
  confere('a cor padrão (SkillTrailColor) é 0,8; 0,9; 1 com alfa 0,85, a do RASTRO_JOGO da bancada', igual(R.padrao.cor, [0.8, 0.9, 1]) && R.padrao.alfa === 0.85 && Cor.rgbParaHex(R.padrao.cor) === C.RASTRO_JOGO.cor && C.RASTRO_JOGO.opacidade === 0.85);
  confere('RASTRO_SEM_CAMPO da bancada (saturar false, miolo 0,3) = o rastro comum lido do jogo', C.RASTRO_SEM_CAMPO.saturar === false && C.RASTRO_SEM_CAMPO.miolo === R.comum.miolo && C.RASTRO_JOGO.forca === R.comum.forca);
  // as entradas do grupo cor_viva são as cores lidas do jogo
  const entrada = (nome) => espAd.cor_viva.find((x) => x.entrada.nome.startsWith(nome))?.entrada.rgba;
  confere('grupo cor_viva: tem toda cor que o jogo usa no rastro das habilidades (as 9 próprias e a padrão), com os números lidos dos .cs',
    Object.values(R.cores).every((c) => igual(entrada(c.de), [...c.cor, c.alfa])) && igual(entrada('padrão do rastro'), [...R.padrao.cor, R.padrao.alfa]),
    Object.values(R.cores).filter((c) => !igual(entrada(c.de), [...c.cor, c.alfa])).map((c) => c.de).join(', '));
  confere('grupo cor_viva: tem cinza, vermelho puro e um matiz que dá a volta', espAd.cor_viva.some((x) => x.entrada.rgba[0] === x.entrada.rgba[1] && x.entrada.rgba[1] === x.entrada.rgba[2] && x.entrada.rgba[0] > 0 && x.entrada.rgba[0] < 1) && espAd.cor_viva.some((x) => igual(x.entrada.rgba.slice(0, 3), [1, 0, 0])) && espAd.cor_viva.some((x) => x.entrada.rgba[0] === 1 && x.entrada.rgba[2] > x.entrada.rgba[1]));
  // quebra se a leitura não achar nada
  confere('habilidadeDe sem a tabela no índice lança (não inventa)', /não foi lida do jogo/.test(lanca(() => C.habilidadeDe({}, 902)) || '') && /não foi lida do jogo/.test(lanca(() => C.habilidadeDe({ habilidades: { clipes: { 902: 'SkillThrust' }, rastro: { padrao: null, cores: {}, saturadas: [], saturado: null, comum: null }, nao_lido: ['x'] } }, 902)) || ''));
  confere('habilidadeDe com habilidade sem clipe próprio lança', /não tem clipe próprio/.test(lanca(() => C.habilidadeDe(indice, 909)) || ''));
  const h902 = C.habilidadeDe(indice, 902), h906 = C.habilidadeDe(indice, 906), h907 = C.habilidadeDe(indice, 907), h1201 = C.habilidadeDe(indice, 1201);
  confere('habilidadeDe: 902 saturada com miolo 0,05 e força 1,0; 906 e 907 não, com 0,3 e 1,6; 1201 sem cor própria usa a padrão',
    h902.saturar && h902.miolo === 0.05 && h902.forca === 1 && h902.liga === true && !h906.saturar && h906.miolo === 0.3 && h906.forca === 1.6 && !h907.saturar && h907.cor_de === 'RagefulBlowVfx.Ember' && igual(h1201.cor, [0.8, 0.9, 1]) && h1201.alfa === 0.85);
  confere('habilidadeDe: a Defesa (911) toca SkillDefense, onde o jogo não liga rastro', C.habilidadeDe(indice, 911).liga === false);

  // ==== C. formato ===========================================================================================================
  console.log('== C. formato 1.2: versão menor, reservados, página × servidor');
  confere('a bancada lê a versão menor 2 (hoje vai até a 4: F2-E3 e F2-E5) e o bloco clarao', C.VERSAO_MENOR >= 2 && C.BLOCOS.includes('clarao'));
  // as provas de ferramenta ("Prova_*.json", da F2-E4 em diante) são da 1.3 de propósito e têm o teste delas (validar_f2e4.mjs)
  const nomes6 = readdirSync(PASTA_BANCADA).filter((f) => f.endsWith('.json') && !f.startsWith('Prova_')).map((f) => f.slice(0, -5));
  let iguais = 0, menores = [];
  for (const n of nomes6) {
    const c = JSON.parse(readFileSync(path.join(PASTA_BANCADA, n + '.json'), 'utf8'));
    menores.push(c.versao_menor);
    if (igual(C.normalizar(c), c) && igual(pyNormalizar(c), c) && C.validar(c).length === 0 && C.avisosDoFormato(c).length === 0 && !C.usaV12(c)) iguais++;
  }
  confere(`as ${nomes6.length} composições de ataque gravadas: normalizar (página e servidor) devolve o mesmo arquivo, sem aviso; continuam na versão menor ${[...new Set(menores)].join(', ')}`, nomes6.length === 6 && iguais === 6 && menores.every((m) => m < 2));
  const exportadas = existsSync(PASTA_JOGO) ? readdirSync(PASTA_JOGO).filter((f) => f.endsWith('.json')) : [];
  let expOk = 0;
  for (const f of exportadas) {
    const c = JSON.parse(readFileSync(path.join(PASTA_JOGO, f), 'utf8'));
    if (C.validar(c).length === 0 && igual(C.normalizar(c), c) && igual(pyNormalizar(c), c) && c.versao_menor < 2) expOk++;
  }
  confere(`as ${exportadas.length} composições exportadas para o jogo (só lidas): válidas, regravariam iguais, versão menor abaixo de 2`, exportadas.length === 6 && expOk === 6);
  const base = JSON.parse(readFileSync(path.join(PASTA_BANCADA, 'AttackDual_903_903.json'), 'utf8'));
  const com = (muda) => { const c = copia(base); delete c.revisao; muda(c); return c; };
  const clarao = C.claraoPadrao('clarao', 'alvo_peito');
  const usos = {
    saturar: com((c) => { c.trilhas[0].saturar = { valor: true, origem: 'manual' }; }),
    miolo: com((c) => { c.trilhas[0].miolo = { valor: 0.05, origem: 'manual' }; }),
    habilidade: com((c) => { c.habilidade = 903; }),
    clarao: com((c) => { c.trilhas.push(copia(clarao)); }),
  };
  confere('usar saturar, miolo, habilidade ou clarão: válido, e a versão menor gravada passa a 2 (página e servidor)', Object.values(usos).every((c) => C.validar(c).length === 0 && pyValidar(c).length === 0 && C.normalizar(c).versao_menor === 2 && pyNormalizar(c).versao_menor === 2));
  confere('página e servidor normalizam igual os quatro usos (mesmo JSON, mesma ordem dos campos)', Object.values(usos).every((c) => JSON.stringify(C.normalizar(c)) === JSON.stringify(pyNormalizar(c))));
  confere('tirar o que era novo: o arquivo volta a não usar a v1.2 (a versão menor escrita fica, não sobe)', !C.usaV12(base) && C.usaV12(usos.miolo) && C.normalizar(com(() => {})).versao_menor === base.versao_menor);
  const nCl = C.normalizar(usos.clarao);
  confere('arquivo com clarão ganha as unidades "curva" e "energia" (depois das de sempre); sem clarão as unidades não mudam', igual(Object.keys(nCl.unidades), [...Object.keys(C.UNIDADES), ...Object.keys(C.UNIDADES_CLARAO)]) && igual(Object.keys(C.normalizar(usos.saturar).unidades), Object.keys(C.UNIDADES)) && igual(C.normalizar(base).unidades, base.unidades));
  confere('a ordem dos campos no arquivo: habilidade depois de nome_no_jogo; saturar e miolo depois de forca', (() => { const k = Object.keys(C.normalizar(usos.habilidade)); const r = Object.keys(C.normalizar(com((c) => { c.trilhas[0] = { miolo: { valor: 1, origem: 'manual' }, saturar: { valor: true, origem: 'manual' }, ...c.trilhas[0] }; })).trilhas[0]); return k.indexOf('habilidade') === k.indexOf('nome_no_jogo') + 1 && r.indexOf('saturar') === r.indexOf('forca') + 1 && r.indexOf('miolo') === r.indexOf('saturar') + 1; })());
  confere('clarão padrão: válido, sem aviso, desenhado; tudo "proposta"; curva 1,6 → 0 em 0,2 s e alcance 3 (a luz dos golpes de alvo do jogo)', C.avisosDoFormato(nCl).length === 0 && C.trilhaConhecida(clarao) && ['cor', 'alcance', 'energia'].every((k) => clarao[k].origem === 'proposta') && igual(clarao.energia.valor.chaves, [[0, 1.6], [0.2, 0]]) && clarao.alcance.valor === 3 && clarao.no_jogo_hoje === false);
  const reservados = {
    'onde.contato': (t) => { t.onde = { contato: 'direita' }; },
    'onde.seguir true': (t) => { t.onde.seguir = { valor: true, origem: 'manual' }; },
    'tempo "fracao_clipe"': (t) => { t.energia.valor.tempo = 'fracao_clipe'; },
    'forma de trecho desconhecida': (t) => { t.energia.valor.chaves[0] = [0, 1.6, 'degrau']; },
  };
  for (const [nome, muda] of Object.entries(reservados)) {
    const c = com((x) => { const t = copia(clarao); muda(t); x.trilhas.push(t); }), n = C.normalizar(c), t = n.trilhas[n.trilhas.length - 1];
    const av = C.avisosDoFormato(n).filter((a) => a.includes('clarão "clarao"'));
    confere(`reservado (${nome}): válido nos dois, conservado ao regravar, NÃO desenhado, com aviso`, C.validar(c).length === 0 && pyValidar(c).length === 0 && igual(t, C.normalizar(n).trilhas.at(-1)) && JSON.stringify(n) === JSON.stringify(pyNormalizar(c)) && !C.trilhaConhecida(t) && Cl.claroesLigados(n).length === 0 && av.length === 1 && /conservado, não desenhado/.test(av[0]), av.join(' | '));
  }
  confere('seguir false escrito: é o que funciona (desenhado, sem aviso)', (() => { const c = com((x) => { const t = copia(clarao); t.onde.seguir = { valor: false, origem: 'proposta' }; x.trilhas.push(t); }); return C.avisosDoFormato(C.normalizar(c)).length === 0 && Cl.claroesLigados(C.normalizar(c)).length === 1; })());
  confere('campo desconhecido dentro do clarão e da curva: aviso, conservado', (() => { const c = com((x) => { const t = copia(clarao); t.sombra = true; t.energia.valor.repetir = true; x.trilhas.push(t); }); const n = C.normalizar(c); return C.validar(c).length === 0 && C.avisosDoFormato(n).length === 2 && n.trilhas.at(-1).sombra === true && n.trilhas.at(-1).energia.valor.repetir === true && pyNormalizar(c).trilhas.at(-1).energia.valor.repetir === true; })());
  confere('o padrão do clipe (sem habilidade) continua sem nada da v1.2 e na versão menor 1', (() => { const g = L.golpe(indice, { clipe: 'AttackDual', direita: 903, esquerda: 903 }); const p = C.composicaoPadrao(C.regraDe(indice, g.m, { nome: g.nome, clipe: 'AttackDual', todos: true }, { direita: 903, esquerda: 903 }, { direita: true, esquerda: true }, false)); return p.versao_menor === 1 && !C.usaV12(p) && !('habilidade' in p); })());
  confere('o editor da curva: texto → chaves → texto; texto ruim dá null', igual(textoParaCurva('0 1,6; 0,2 0 sai_cubica; 0.5 0'), [[0, 1.6], [0.2, 0, 'sai_cubica'], [0.5, 0]]) && curvaParaTexto([[0, 1.6], [0.2, 0, 'sai_cubica'], [0.5, 0]]) === '0 1,6; 0,2 0 sai_cubica; 0,5 0' && textoParaCurva('0 x') === null && textoParaCurva('') === null && textoParaCurva('0 1 degrau') === null);

  // ==== D. criar-composicao --habilidade =======================================================================================
  console.log('== D. criar-composicao --habilidade (o rastro que o jogo liga, com os valores lidos do jogo)');
  const pastaD = path.join(tmp, 'd');
  const janelaCs = (clipe) => { const m = skillsCs.match(new RegExp(`"${clipe}" => \\(([0-9.]+)f, ([0-9.]+)f\\)`)); return m ? [Number(m[1]), Number(m[2])] : null; };
  const cria = (hab, extra = []) => { const r = cli('criar-composicao', '--habilidade', String(hab), ...extra, '--pasta', pastaD, '--json'); let j = null; try { j = JSON.parse(r.stdout); } catch { /* fica null */ } return { r, j }; };
  const confereHab = (hab, nomeClipe, esperadoH) => {
    const { r, j } = cria(hab, ['--direita', '903']);
    if (!j?.ok) return confere(`--habilidade ${hab} --direita 903: ok`, false, (r.stdout || r.stderr).slice(0, 300));
    const arq = JSON.parse(readFileSync(j.caminho, 'utf8')), t = arq.trilhas[0], cor = R.cores[String(hab)], jan = janelaCs(nomeClipe);
    const origens = C.contarOrigens(arq);
    confere(`--habilidade ${hab}: ok, clipe ${nomeClipe}, habilidade ${hab} na raiz, versao_menor 2, 1 trilha (rastro da direita), sem alvo`,
      r.status === 0 && arq.clipe === nomeClipe && arq.nome_no_jogo === nomeClipe && arq.habilidade === hab && arq.versao_menor === 2 && arq.trilhas.length === 1 && t.bloco === 'rastro' && t.ate === 'espada_dir_ponta' && !('alvo' in arq) && t.no_jogo_hoje === true);
    confere(`--habilidade ${hab}: saturar ${esperadoH.saturar}, miolo ${esperadoH.miolo}, força ${esperadoH.forca} = os de WeaponTrail.Follow lidos do .cs`,
      t.saturar.valor === esperadoH.saturar && t.miolo.valor === esperadoH.miolo && t.forca.valor === esperadoH.forca && t.miolo.valor === (esperadoH.saturar ? R.saturado : R.comum).miolo && t.forca.valor === (esperadoH.saturar ? R.saturado : R.comum).forca && R.saturadas.includes(hab) === esperadoH.saturar);
    confere(`--habilidade ${hab}: cor ${t.cor.valor} = ${cor.de} do .cs arredondada para 1/255, opacidade = o alfa dela (${cor.alfa})`, t.cor.valor === Cor.rgbParaHex(cor.cor) && t.opacidade.valor === cor.alfa && pertoV(Cor.hexParaRgb(t.cor.valor), cor.cor, 0.5 / 255 + 1e-12));
    confere(`--habilidade ${hab}: janela ${t.inicio.valor}–${t.fim.valor} = TrailWindow("${nomeClipe}") lido do Game.Skills.cs; persistência 0,14 e início na lâmina 0,35 do WeaponTrail`,
      !!jan && t.inicio.valor === jan[0] && t.fim.valor === jan[1] && t.persistencia.valor === 0.14 && arq.ancoras.find((a) => a.id === t.de).fracao.valor === 0.35 && /double keep = 0\.14, float from = 0\.35f/.test(fitaCs), JSON.stringify(jan));
    confere(`--habilidade ${hab}: todo valor com origem "regra" (${origens.regra} regra, ${origens.proposta} proposta, ${origens.manual} manual)`, origens.proposta === 0 && origens.manual === 0 && origens.regra >= 10 && ['inicio', 'fim', 'persistencia', 'cor', 'opacidade', 'forca', 'saturar', 'miolo'].every((k) => t[k].origem === 'regra'));
    confere(`--habilidade ${hab}: o arquivo é válido na página e no servidor, já normalizado nos dois, sem aviso de formato`, C.validar(arq).length === 0 && pyValidar(arq).length === 0 && igual(C.normalizar(arq), arq) && igual(pyNormalizar(arq), arq) && C.avisosDoFormato(arq).length === 0);
    return arq;
  };
  const a902 = confereHab(902, 'SkillThrust', { saturar: true, miolo: 0.05, forca: 1 });
  const a906 = confereHab(906, 'SkillSpin', { saturar: false, miolo: 0.3, forca: 1.6 });
  confere('902 × 906: a cor da Estocada (#73bfff) e a do vento do Giratório (#4099ff)', a902?.trilhas[0].cor.valor === '#73bfff' && a906?.trilhas[0].cor.valor === '#4099ff');
  confere('criar de novo sem substituir recusa (nunca por cima)', cria(902, ['--direita', '903']).j?.ok === false);
  confere('habilidade sem clipe próprio (909) recusa com erro claro', /não tem clipe próprio/.test(cria(909, ['--direita', '903']).j?.erro || ''));
  confere('a Defesa (911) recusa: o jogo não liga rastro em SkillDefense', /não liga rastro/.test(cria(911, ['--direita', '903']).j?.erro || ''));
  confere('habilidade sem arma na direita recusa', /sem arma na mão direita/.test(cria(902).j?.erro || ''));
  confere('--clipe diferente do clipe da habilidade recusa', /não é o clipe da habilidade/.test(cria(902, ['--direita', '903', '--clipe', 'Attack']).j?.erro || ''));
  confere('--habilidade que não é inteiro recusa', cria('abc', ['--direita', '903']).j?.ok === false);
  // arma de duas mãos: o clipe é o da postura 2H e a janela vem do TrailFor (os "tempos" de aparencia.json quando o clipe tem)
  const duas = indice.duas_maos.find((id) => indice.itens[id]?.slot === 'WeaponRight');
  if (duas === undefined) confere('há uma arma de duas mãos no índice para o teste da postura 2H', false);
  else {
    const m2 = EX.composicaoDaHabilidade(indice, { habilidade: 910, direita: duas }), t2 = m2.comp.trilhas[0], tab = indice.aparencia.tempos?.[m2.comp.clipe]?.rastro;
    confere(`habilidade 910 com arma de duas mãos (${duas}): clipe ${m2.comp.clipe} da postura 2H; a janela "regra" é a dos tempos de aparencia.json (${JSON.stringify(tab)}), como o TrailFor do jogo`,
      m2.comp.clipe === indice.aparencia.posturas['2H'].SkillImpale && m2.comp.nome_no_jogo === 'SkillImpale' && m2.comp.postura === '2H' && Array.isArray(tab) && t2.inicio.valor === tab[0] && t2.fim.valor === tab[1] && t2.inicio.origem === 'regra');
    const m3 = EX.composicaoDaHabilidade(indice, { habilidade: 905, direita: duas }), jan = janelaCs('SkillSlash');
    confere(`habilidade 905 com arma de duas mãos: clipe ${m3.comp.clipe}, sem tempos próprios → a janela do TrailWindow("SkillSlash")`, m3.comp.clipe === indice.aparencia.posturas['2H'].SkillSlash && !indice.aparencia.tempos?.[m3.comp.clipe]?.rastro && m3.comp.trilhas[0].inicio.valor === jan[0] && m3.comp.trilhas[0].fim.valor === jan[1]);
  }
  { // medir a composição da habilidade: o campo no_jogo_hoje bate com o calculado, nenhum erro objetivo
    const r = cli('medir', '--composicao', 'SkillThrust_903', '--pasta', pastaD, '--json'); let j = null; try { j = JSON.parse(r.stdout); } catch { /* null */ }
    const nj = j?.registros.find((x) => x.metrica === 'rastro.no_jogo_hoje');
    confere('medir --composicao SkillThrust_903: mede, 0 erro objetivo, o no_jogo_hoje do arquivo bate com o calculado (0 divergência)', r.status === 0 && j?.ok && j.contagem.erros_objetivos === 0 && nj?.valor === 0 && nj.evidencia.calculado === true, (r.stderr || '').slice(0, 200));
  }

  // ==== E. o clarão: registro, esperado para o Godot ==============================================================================
  console.log('== E. clarão: registros, classes e o esperado para o Godot');
  const pastaE = path.join(tmp, 'e');
  const grava = (c) => K8.py('r = K.gravar_revisao(d["nome"], d["c"], True, "teste F2-E2", None, None, "cli")\nprint(json.dumps({"revisao": r["revisao"]}))', { nome: c.nome, c: C.normalizar(c) }, { pasta: pastaE });
  const tarde = { ...C.claraoPadrao('clarao_tarde', 'espada_dir_ponta', 'acerto', 0.9), energia: { valor: { chaves: [[0, 2, 'sai_cubica'], [0.45, 0.4]] }, origem: 'manual' } };
  const teste = com((c) => { c.nome = 'Teste_Clarao'; c.trilhas.push(copia(clarao), tarde); });
  grava(teste);
  // depois da revisão independente: gravação direta sem normalizar, e o que o exportar faz com o que o jogo não usa
  confere('gravar_revisao chamado direto, sem normalizar, com clarão: o arquivo sai com versão menor 2 (não fica 1.1 por engano)', (() => {
    const c = copia(teste); c.nome = 'Teste_Clarao_Direto'; c.versao_menor = 1;
    K8.py(['r = K.gravar_revisao(d["nome"], d["c"], True, "teste F2-E2", None, None, "cli")', 'print(json.dumps({"revisao": r["revisao"]}))'].join(String.fromCharCode(10)), { nome: c.nome, c }, { pasta: pastaE });
    return JSON.parse(readFileSync(path.join(pastaE, 'Teste_Clarao_Direto.json'), 'utf8')).versao_menor === 2; })());
  confere('exportar composição de ataque com clarão, rajada e alvo: exporta e diz o que o jogo de hoje ignora (os mesmos itens do AttackTrailTable.Rest)', (() => {
    const r = EX.exportar(indice, 'Teste_Clarao', { pasta: pastaE, destino: path.join(tmp, 'jogo_e') }), t = r.o_jogo_ignora.join(' | ');
    return /2 clarão\(ões\) ligado\(s\) \(clarao, clarao_tarde\)/.test(t) && /2 rajada\(s\) ligada\(s\)/.test(t) && /o alvo de treino/.test(t) && !/saturar/.test(t); })());
  confere('exportar composição de HABILIDADE: recusada (o jogo só lê o rastro do ataque normal), nenhum arquivo criado', (() => {
    const destino = path.join(tmp, 'jogo_d'); let erro = '';
    try { EX.exportar(indice, 'SkillThrust_903', { pasta: pastaD, destino }); } catch (e) { erro = e.message; }
    return /é de habilidade \(902\)/.test(erro) && !existsSync(path.join(destino, 'SkillThrust.json')); })());
  const semAlvo = com((c) => { c.nome = 'Teste_Clarao_SemAlvo'; c.alvo.ligado = false; c.trilhas = c.trilhas.filter((t) => t.bloco === 'rastro'); c.trilhas.push(copia(clarao)); });
  grava(semAlvo);
  confere('a composição de teste gravada tem versão menor 2 e as unidades do clarão', (() => { const a = JSON.parse(readFileSync(path.join(pastaE, 'Teste_Clarao.json'), 'utf8')); return a.versao_menor === 2 && 'curva' in a.unidades && a.trilhas.filter((t) => t.bloco === 'clarao').length === 2; })());
  const mede = (nome, ...extra) => { const r = cli('medir', '--composicao', nome, '--pasta', pastaE, ...extra, '--json'); try { return JSON.parse(r.stdout); } catch { return { ok: false, erro: (r.stdout || r.stderr).slice(0, 300) }; } };
  const m1 = mede('Teste_Clarao');
  const reg = (m, metrica, trilha) => m.registros?.find((r) => r.metrica === metrica && r.evidencia?.trilha === trilha);
  const CLAROES = ['clarao.dispara', 'clarao.atraso', 'clarao.sobra', 'clarao.apaga_de_repente', 'clarao.energia_max', 'clarao.duracao_s'];
  confere('medir --composicao com clarão: os seis registros de cada clarão', m1.ok === true && ['clarao', 'clarao_tarde'].every((t) => CLAROES.every((k) => reg(m1, k, t))), m1.erro || '');
  if (m1.ok) {
    const perfil = L.perfisDeEfeito().get('efeito_ataque_fisico');
    const classes = (t) => CLAROES.map((k) => reg(m1, k, t).classe);
    confere('classes: dispara = erro objetivo (contrato); atraso, sobra e apaga_de_repente = aviso técnico PROVISÓRIO; energia_max e duracao_s = medida sem referência',
      ['clarao', 'clarao_tarde'].every((t) => igual(classes(t), ['erro objetivo', 'aviso técnico', 'aviso técnico', 'aviso técnico', 'medida', 'medida']))
      && ['clarao.atraso', 'clarao.sobra', 'clarao.apaga_de_repente'].every((k) => reg(m1, k, 'clarao').provisorio === true && /proposta/.test(reg(m1, k, 'clarao').origem_do_limite))
      && reg(m1, 'clarao.dispara', 'clarao').provisorio === false && ['clarao.energia_max', 'clarao.duracao_s'].every((k) => reg(m1, k, 'clarao').esperado === null && reg(m1, k, 'clarao').estado === 'sem referência'));
    confere('só clarao.dispara é item de contrato; as outras métricas do clarão não podem ser "erro objetivo"', CONTRATO.has('clarao.dispara') && CLAROES.slice(1).every((k) => !CONTRATO.has(k)) && CLAROES.every((k) => METRICAS_EFEITO[k]?.conta && METRICAS_EFEITO[k].naoProva));
    confere('clarão no acerto (padrão): dispara, atraso 0 ms, cabe no clipe, termina em 0: os quatro dentro; energia máx 1,6 e duração 0,2 s',
      ['clarao.dispara', 'clarao.atraso', 'clarao.sobra', 'clarao.apaga_de_repente'].every((k) => reg(m1, k, 'clarao').valor === 0 && reg(m1, k, 'clarao').estado === 'dentro') && reg(m1, 'clarao.energia_max', 'clarao').valor === 1.6 && reg(m1, 'clarao.duracao_s', 'clarao').valor === 0.2);
    // o segundo: solto em 90% do clipe, curva de 0,45 s que termina em 0,4
    const Tc = m1.registros.find((r) => r.metrica === 'clarao.atraso' && r.evidencia.trilha === 'clarao_tarde').evidencia.s / 0.9, acF = base.eventos[0].em.valor;
    confere('clarão solto em 90%: atraso = (0,9 − acerto) × duração em ms; sobra = 0,9 × duração + 0,45 − duração; some com energia 0,4: os três fora (aviso técnico), dispara dentro',
      perto(reg(m1, 'clarao.atraso', 'clarao_tarde').valor, (0.9 - acF) * Tc * 1000, 1e-6) && perto(reg(m1, 'clarao.sobra', 'clarao_tarde').valor, 0.9 * Tc + 0.45 - Tc, 1e-9) && reg(m1, 'clarao.apaga_de_repente', 'clarao_tarde').valor === 0.4
      && ['clarao.atraso', 'clarao.sobra', 'clarao.apaga_de_repente'].every((k) => reg(m1, k, 'clarao_tarde').estado === 'fora' && reg(m1, k, 'clarao_tarde').gravidade === 1) && reg(m1, 'clarao.dispara', 'clarao_tarde').estado === 'dentro' && m1.contagem.erros_objetivos === 0);
    const m18 = mede('Teste_Clarao', '--velocidade', '1.8');
    confere('a 1,8×: o atraso divide por 1,8 e a sobra vira 0,9 × duração ÷ 1,8 + 0,45 − duração ÷ 1,8 (a curva é tempo real); duração e energia não mudam',
      m18.ok && perto(reg(m18, 'clarao.atraso', 'clarao_tarde').valor, ((0.9 - acF) * Tc * 1000) / 1.8, 1e-6) && perto(reg(m18, 'clarao.sobra', 'clarao_tarde').valor, (0.9 * Tc) / 1.8 + 0.45 - Tc / 1.8, 1e-9)
      && reg(m18, 'clarao.duracao_s', 'clarao_tarde').valor === 0.45 && reg(m18, 'clarao.energia_max', 'clarao_tarde').valor === 2 && reg(m18, 'clarao.atraso', 'clarao_tarde').velocidade_do_golpe === 1.8);
    confere('o limite do atraso no perfil (50 ms) é o LIMITES_EFEITO.atraso_max da bancada, o mesmo da rajada', perfil.metricas['clarao.atraso'].esperado.max === LIMITES_EFEITO.atraso_max * 1000 && perfil.metricas['clarao.atraso'].esperado.max === perfil.metricas['rajada.atraso'].esperado.max);
    confere('perfil de efeito: continua na versão 2 (composição sem clarão mede igual), com o acréscimo do clarão escrito; os limites que já existiam não mudaram', perfil.versao === 2 && /clarão/.test(Object.values(perfil.acrescimos || {}).join(' ')) && perfil.metricas['rajada.atraso'].esperado.max === 50 && perfil.metricas['rastro.ponta_lenta'].esperado.max === 30 && perfil.metricas['rajada.quantidade'].esperado.max === 64);
    const textos = m1.avisos.join(' | ');
    confere('os avisos em texto dizem o clarão tarde: longe do acerto, luz acesa no fim do clipe, some de repente', /Clarão clarao_tarde: acende \d+ ms depois do acerto/.test(textos) && /Clarão clarao_tarde: a luz ainda está acesa quando o clipe acaba/.test(textos) && /Clarão clarao_tarde: a curva termina com energia 0,40/.test(textos) && !/Clarão clarao:/.test(textos), textos.slice(0, 300));
  }
  const m2 = mede('Teste_Clarao_SemAlvo');
  confere('clarão numa âncora do alvo com o alvo desligado: clarao.dispara = 1, FORA, erro objetivo (e só ele sai para esse clarão)', m2.ok && reg(m2, 'clarao.dispara', 'clarao')?.valor === 1 && reg(m2, 'clarao.dispara', 'clarao').estado === 'fora' && reg(m2, 'clarao.dispara', 'clarao').classe === 'erro objetivo' && m2.contagem.erros_objetivos >= 1 && !reg(m2, 'clarao.atraso', 'clarao'), m2.erro || '');
  const m0 = mede('AttackDual_903_903', '--pasta', PASTA_BANCADA);
  confere('composição sem clarão: nenhum registro de clarão', m0.ok && !m0.registros.some((r) => r.metrica.startsWith('clarao.')));

  // o esperado para o Godot
  const ped = gerarPedido(indice, { composicao: 'Teste_Clarao', pasta: pastaE, saida: path.join(tmp, 'g') }), esp = ped.esperado;
  confere('esperado: cada quadro traz "claroes" (entre "rajadas" e "imagem") com os dois ids e os campos disparo_s, p, aceso, energia', esp.quadros.every((q) => igual(Object.keys(q), ['k', 's', 'ancoras', 'tela', 'fitas', 'rajadas', 'claroes', 'imagem']) && igual(Object.keys(q.claroes), ['clarao', 'clarao_tarde']) && Object.values(q.claroes).every((c) => igual(Object.keys(c), ['disparo_s', 'p', 'aceso', 'energia']))));
  { const Tq = esp.clipe.duracao_s, acq = esp.clipe.acerto_fracao;
    const ok = esp.quadros.every((q) => { const c = q.claroes.clarao, x = Cl.clarao({ acerto: acq, duracao: Tq, atraso_s: 0, chaves: [[0, 1.6], [0.2, 0]], velocidade_do_golpe: 1, t: q.s }); return c.disparo_s === x.disparo_s && c.aceso === x.aceso && c.energia === x.energia && igual(c.p, q.ancoras.alvo_peito); });
    confere('esperado: o clarão do acerto é a conta pura em cada quadro, e o ponto é o peito do alvo', ok);
    const qd = esp.quadros.filter((q) => q.claroes.clarao.aceso);
    confere('esperado: nos quadros padrão o clarão do acerto aparece aceso (com energia) e apagado (energia 0)', qd.length >= 1 && qd.length < esp.quadros.length && qd.some((q) => q.claroes.clarao.energia > 0) && esp.quadros.filter((q) => !q.claroes.clarao.aceso).every((q) => q.claroes.clarao.energia === 0), `acesos nos quadros ${qd.map((q) => q.k).join(', ')}`);
    confere('esperado: o ponto do clarão solto é a ponta da espada NO DISPARO (igual em todos os quadros), não a ponta de cada quadro', esp.quadros.every((q) => igual(q.claroes.clarao_tarde.p, esp.quadros[0].claroes.clarao_tarde.p)) && esp.quadros.some((q) => !igual(q.claroes.clarao_tarde.p, q.ancoras.espada_dir_ponta)));
    confere('esperado: fim_s conta a luz (0,9 × duração + 0,45 s) e os lados dizem de que braço é cada clarão', perto(esp.fim_s, 0.9 * Tq + 0.45, 1e-12) && esp.lados.trilhas.clarao === null && esp.lados.trilhas.clarao_tarde === 'direita' && esp.nos_de_efeito_no_fim === 0);
  }
  const semCl = gerarPedido(indice, { composicao: 'AttackDual_903_903', saida: path.join(tmp, 'g0') }).esperado;
  confere('esperado de composição SEM clarão: os quadros não ganham o campo (as chaves de antes, na ordem de antes)', semCl.quadros.every((q) => igual(Object.keys(q), ['k', 's', 'ancoras', 'tela', 'fitas', 'rajadas', 'imagem'])) && !('clarao' in semCl.lados.trilhas));
  const tol = JSON.parse(readFileSync(TOLERANCIAS, 'utf8'));
  confere('tolerâncias do clarão: instante 0,5 ms, ponto 1 cm, energia 1e-5 (aviso técnico), aceso igual (erro objetivo), todas "proposta"', CG.confereTolerancias(tol) === null && tol.tolerancias.clarao_instante.valor === 0.0005 && tol.tolerancias.clarao_ponto.valor === 0.01 && tol.tolerancias.clarao_energia.valor === 1e-5 && tol.tolerancias.clarao_aceso.valor === 0 && tol.tolerancias.clarao_aceso.classe === 'erro objetivo' && ['clarao_instante', 'clarao_ponto', 'clarao_energia', 'clarao_aceso'].every((k) => tol.tolerancias[k].origem === 'proposta'));
  const medidoDe = (e) => { const m = copia(e); m.formato = 'godot-medido'; m.clipe.acerto_regra = m.clipe.acerto_fracao; delete m.fim_s; m.quadros.forEach((q) => { q.imagem = `godot_q${q.k}.png`; }); return m; };
  const r0 = CG.comparar(esp, medidoDe(esp), tol);
  const G = ['godot.clarao_instante', 'godot.clarao_ponto', 'godot.clarao_aceso', 'godot.clarao_energia'];
  confere('comparação com o medido igual: as quatro métricas do clarão aparecem para os dois clarões, todas dentro', G.every((k) => ['clarao', 'clarao_tarde'].every((id) => r0.registros.some((r) => r.metrica === k && r.evidencia?.id === id && r.estado === 'dentro'))) && r0.contagem.fora === 0, JSON.stringify(r0.contagem));
  const r00 = CG.comparar(semCl, medidoDe(semCl), tol);
  confere('comparação de composição sem clarão: nenhuma métrica de clarão aparece', !r00.registros.some((r) => /clarao/.test(r.metrica)) && r00.contagem.fora === 0);
  const acesoK = esp.quadros.find((q) => q.claroes.clarao.aceso && q.claroes.clarao.energia > 0).k;
  const muda = (f) => { const m = medidoDe(esp); f(m.quadros.find((q) => q.k === acesoK).claroes.clarao, m); return CG.comparar(esp, m, tol); };
  const achado = (r, k) => r.registros.find((x) => x.metrica === k && x.evidencia?.id === 'clarao');
  confere('energia 2e-5 diferente: godot.clarao_energia fora (aviso técnico), com o quadro na evidência; 5e-6 fica dentro', (() => { const a = achado(muda((c) => { c.energia += 2e-5; }), 'godot.clarao_energia'), b = achado(muda((c) => { c.energia += 5e-6; }), 'godot.clarao_energia'); return a.estado === 'fora' && a.classe === 'aviso técnico' && a.evidencia.quadro === acesoK && b.estado === 'dentro'; })());
  confere('aceso trocado: godot.clarao_aceso fora, erro objetivo', (() => { const a = achado(muda((c) => { c.aceso = !c.aceso; }), 'godot.clarao_aceso'); return a.estado === 'fora' && a.classe === 'erro objetivo'; })());
  confere('ponto 2 cm fora e instante 1 ms fora: fora; 5 mm e 0,2 ms: dentro', (() => { const a = muda((c) => { c.p = [c.p[0] + 0.02, c.p[1], c.p[2]]; c.disparo_s += 0.001; }), b = muda((c) => { c.p = [c.p[0] + 0.005, c.p[1], c.p[2]]; c.disparo_s += 0.0002; }); return achado(a, 'godot.clarao_ponto').estado === 'fora' && achado(a, 'godot.clarao_instante').estado === 'fora' && achado(b, 'godot.clarao_ponto').estado === 'dentro' && achado(b, 'godot.clarao_instante').estado === 'dentro'; })());
  // a luz de fato (o campo "luz" do medido: o que o OmniLight3D tem), não só a conta do adaptador
  const comLuz = (f) => muda((c) => { c.luz = { energia: c.energia, p: [...c.p], alcance: 3, cor: [0.8, 0.9, 1] }; f(c); });
  confere('com a luz igual à conta: energia e ponto dentro', (() => { const r = comLuz(() => {}); return achado(r, 'godot.clarao_energia').estado === 'dentro' && achado(r, 'godot.clarao_ponto').estado === 'dentro'; })());
  confere('conta certa e LUZ errada (energia 2e-5, ponto 2 cm): as duas métricas ficam fora, com a energia da luz e o quadro na evidência (a comparação olha a luz, não só a conta)', (() => { const r = comLuz((c) => { c.luz.energia += 2e-5; c.luz.p = [c.luz.p[0] + 0.02, c.luz.p[1], c.luz.p[2]]; }); const e = achado(r, 'godot.clarao_energia'); return e.estado === 'fora' && e.evidencia.quadro === acesoK && typeof e.evidencia.energia_da_luz === 'number' && achado(r, 'godot.clarao_ponto').estado === 'fora'; })());
  confere('rodada com luz (claroes_com_luz) e clarão aceso sem luz no quadro: a energia conta como falta, não passa; rodada sem luz (qualidade baixa): só a conta é comparada, e passa', (() => { const a = achado(muda((c, m) => { m.claroes_com_luz = true; c.luz = null; }), 'godot.clarao_energia'), b = achado(muda((c, m) => { m.claroes_com_luz = false; c.luz = null; }), 'godot.clarao_energia'); return a.estado !== 'dentro' && /não há luz/.test(a.evidencia?.nota || '') && b.estado === 'dentro'; })());
  confere('medido sem "claroes": conta como falta (fora), não some', (() => { const m = medidoDe(esp); m.quadros.forEach((q) => { delete q.claroes; }); const r = CG.comparar(esp, m, tol); return r.registros.some((x) => x.metrica === 'godot.clarao_instante' && x.estado !== 'dentro') && r.contagem.fora > 0; })());
  confere('medido sem o campo "aceso" ou "energia": falta, não passa', (() => { const r = muda((c) => { delete c.aceso; delete c.energia; }); return achado(r, 'godot.clarao_aceso').estado !== 'dentro' && achado(r, 'godot.clarao_energia').estado !== 'dentro'; })());
} finally {
  rmSync(tmp, { recursive: true, force: true });
}

// ==== nada foi gravado nas pastas reais =======================================================================================
confere('a pasta de composições da bancada não mudou (mesmos arquivos, mesmos bytes)', foto(PASTA_BANCADA) === antes.bancada);
confere('a pasta de composições do jogo não mudou (mesmos arquivos, mesmos bytes)', foto(PASTA_JOGO) === antes.jogo);

console.log(`\n${falhas ? `FALHOU: ${falhas} conferência(s)` : `OK: ${oks} conferências`}`);
process.exit(falhas ? 1 : 0);
