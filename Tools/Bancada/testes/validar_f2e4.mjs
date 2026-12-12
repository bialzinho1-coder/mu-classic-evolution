// Bancada de Animação, F2-E4: a Estocada (habilidade 902) como PROVA DE FERRAMENTA.
//
//   node Tools/Bancada/testes/validar_f2e4.mjs
//
// A composição composicoes/Prova_Estocada_902_903.json descreve, no formato 1.4 (1.3 na F2-E4; a F2-E5 a regravou com as
// âncoras da lança e do sulco no alvo e com material_parametros: ver validar_f2e5.mjs), o efeito que o jogo já faz à mão em
// Client/Scripts/Effects/WeaponStrikeVfx.cs (estilo Lunge), para alvo a 2,0 m, golpe a 1× e gráficos no Alto. Não é arte
// nem efeito aprovado: reproduzir em números não é aprovação.
//
// A. O CÓDIGO DO JOGO: cada número usado aqui está ESCRITO neste teste, com o arquivo e a linha do .cs; o teste abre o .cs
//    e confere que a linha ainda diz aquilo (se o jogo mudar, falha aqui, e não em silêncio).
// B. A COMPOSIÇÃO contra esses números: 12 trilhas com os 12 ids do contrato, versão menor 4, âncoras, valores e origens.
// C. O RASTRO igual ao que o criar-composicao --habilidade 902 --direita 903 gera (o comando de verdade, em pasta temporária).
// D. MEDIR: 0 erro objetivo; "peca.aparece" dentro nas 9 peças.
// E. O PEDIDO com todos os quadros do clipe (--quadros todos); o padrão não muda.
// F. AS COMPARAÇÕES com o feito à mão (C2 e C3), com um medido FABRICADO aqui pelas contas do jogo (Ramp, EaseOut, Lerp em
//    float32, escritas neste teste: não usa as curvas da composição): igual; fora explicado por lacuna; fora sem lacuna;
//    mapeamento errado, quadro faltando e sha diferente (os únicos erros objetivos).
//    F2-E5: o material do lado composto vem do NÓ (medido.json) e a L1 sai "dentro"; sem material_parametros continua lacuna.
// G. O COMANDO comparar-a-mao: grava comparacao_a_mao.json e .md com C1, C2 e C3, sem nota agregada.
// H. AS TOLERÂNCIAS do bloco "a_mao": todas "proposta", com motivo; as 34 de antes continuam lá.
// Tudo o que este teste grava vai para pasta temporária: as pastas de composições são conferidas antes e depois.
// Para olhar os arquivos do caso "igual" (pedido, esperado, medido e medido_a_mao fabricados, comparacao_a_mao.json e .md),
// rode com a variável de ambiente BANCADA_F2E4_GUARDAR=<pasta fora do repositório>: a pasta do caso é copiada para lá.

import { readFileSync, writeFileSync, existsSync, readdirSync, mkdtempSync, rmSync, cpSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import os from 'node:os';
import path from 'node:path';
import * as L from '../carregar.mjs';
import * as C from '../pagina/composicao.js';
import * as K8 from '../composicoes.mjs';
import * as CG from '../pagina/comparar_godot.js';
import * as VP from '../pagina/vfx_pecas.js';
import * as Pe from '../pagina/peca.js';
import { curva } from '../pagina/curvas.js';
import { gerarPedido, lerQuadros, compararAMao, TOLERANCIAS, TODOS_OS_QUADROS } from '../godot.mjs';
import { QUADROS_PADRAO } from '../pagina/esperado.js';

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
const PASTAS = [K8.PASTA_REAL, L.COMPOSICOES_DO_JOGO];
const antes = PASTAS.map(foto);
const tmp = mkdtempSync(path.join(os.tmpdir(), 'bancada_f2e4_'));

try {
  // ==== A. o código do jogo: os números deste teste, cada um com a linha do .cs =============================================
  const WS = 'Client/Scripts/Effects/WeaponStrikeVfx.cs', VF = 'Client/Scripts/Effects/Vfx.cs', GS = 'Client/Scripts/Game.Skills.cs';
  const fontes = {};
  const linhaDe = (arq, n) => { fontes[arq] ??= readFileSync(path.join(RAIZ, arq), 'utf8').split(/\r?\n/); return fontes[arq][n - 1] ?? ''; };
  const semEspaco = (s) => s.replace(/\s+/g, '');
  /** a linha n do arquivo tem de conter cada trecho (sem contar espaços) */
  const cs = (arq, n, ...trechos) => trechos.every((t) => semEspaco(linhaDe(arq, n)).includes(semEspaco(t)));
  const J = {                                                                     // o estilo Lunge e as constantes
    cor: [0.45, 0.75, 1], raio: 1.2, largura: 0.42, sweep: 0.05, hold: 0.08, out: 0.28, faiscas: 8, altura: 1.15,          // WS:50 e WS:30 (Height = 1.15f)
    alturaDoAcerto: 1.0, contato: 2.0, passaDoAlvo: 0.15, raioX: 0.25, raioXDesde: 1.0,                                  // WS:59, :74, :80, :83, :86
  };
  confere('WS:50 o estilo Lunge: Thrust, cor (0,45; 0,75; 1), raio 1,2, largura 0,42, varredura 0,05, segura 0,08, some 0,28, 8 faíscas',
    cs(WS, 50, 'Lunge = new("Lunge", StrikeForm.Thrust, new Color(0.45f, 0.75f, 1f), 1.2f, 0.42f, 0f, 0.05, 0.08, 0.28, Sparks: 8)'));
  confere('WS:30 a altura padrão da lança 1,15 e 1 pulso', cs(WS, 30, 'int Pulses = 1', 'float Height = 1.15f'));
  confere('WS:59 altura do acerto 1,0; :74 contato 2,0; :80 passa 0,15 do alvo; :83 raio-x × 0,25; :86 raio-x desde 1,0 m',
    cs(WS, 59, 'HitHeight = 1.0f') && cs(WS, 74, ': 2.0f') && cs(WS, 80, ': 0.15f') && cs(WS, 83, 'XrayStrength = 0.25f') && cs(WS, 86, 'XrayFrom = 1.0f'));
  confere('WS:109-110 a vida max(some; 0,35) + 0,05 e o ponto do acerto (alvo − pés + cima × altura)',
    cs(WS, 109, 'Math.Max(style.Out, style.Dust ? 0.7 : 0.35) + 0.05') && cs(WS, 110, 'target - feet + u * HitHeight'));
  confere('WS:128-131 a lança: ponta = alcance + passa; cauda = max(0,35; ponta − raio); comprimento snapped(max(0,6; ponta − cauda); 0,1); começo = cima × altura + frente × cauda + direita × 0,15',
    cs(WS, 128, 'reach + Overshoot(style)') && cs(WS, 129, 'Math.Max(0.35f, tip - style.Radius)') && cs(WS, 130, 'Mathf.Snapped(Math.Max(0.6f, tip - from), 0.1f)') && cs(WS, 131, 'u * style.Height + f * from + r * 0.15f'));
  confere('WS:134-136 a lança é Lance(comprimento, largura) com Glow (0,4; 0,5; 0,9), raio-x, base (frente, cima, direita); as faíscas vão para (−frente + 0,5·cima)',
    cs(WS, 134, 'Vfx.XrayPiece(root, Vfx.Lance(length, style.Width), color, start, 0.4f, 0.5f, 0.9f, XrayStrength, skip: Math.Max(0f, XrayFrom - from)') && cs(WS, 135, 'new Basis(f, u, r)') && cs(WS, 136, '(-f + u * 0.5f).Normalized()'));
  confere('WS:138-140 o pulso: Ring(0,26; 0,09; 32) a 0,35 antes do acerto, Glow (0,8; 0,6; 0), base (direita, frente, cima); nasce em varredura × clamp((alcance − 0,35 − cauda) ÷ comprimento)',
    cs(WS, 138, 'Vfx.XrayPiece(root, Vfx.Ring(0.26f, 0.09f, 32), color, hit - f * 0.35f, 0.8f, 0.6f, 0f, XrayStrength)') && cs(WS, 139, 'new Basis(r, f, u)') && cs(WS, 140, 'style.Sweep * Math.Clamp((reach - 0.35f - from) / length, 0f, 1f)'));
  confere('WS:143-147 os sulcos: de max(0,3; cauda − 0,1), comprimento snapped(max(0,5; ponta − começo); 0,25); escuro 0,34 de largura, Dark (0,06; 0,05; 0,04; 0,55) borda 0,6, altura 0,03; luz 0,12, alfa 0,8, Glow (0,7; 0,6), altura 0,04',
    cs(WS, 143, 'Math.Max(0.3f, from - 0.1f)') && cs(WS, 144, 'Mathf.Snapped(Math.Max(0.5f, tip - grooveFrom), 0.25f)') &&
    cs(WS, 145, 'Vfx.GroundStreak(groove, 0.34f), Vfx.Dark(new Color(0.06f, 0.05f, 0.04f, 0.55f), 0.6f), f * grooveFrom + u * 0.03f') &&
    cs(WS, 147, 'Vfx.GroundStreak(groove, 0.12f), color with { A = 0.8f }, f * grooveFrom + u * 0.04f, Vfx.Glow(0.7f, 0.6f)'));
  confere('WS:153-155 a marca: Ring(0,22; 0,06; 32) no acerto, cor a 30% do branco, Glow (0,8; 0,8; 0), escala 0,6 → 1,8 com EaseOut em 0,2 s',
    cs(WS, 153, 'Vfx.XrayPiece(root, Vfx.Ring(0.22f, 0.06f, 32), color.Lerp(Colors.White, 0.3f), hit, 0.8f, 0.8f, 0f, XrayStrength)') && cs(WS, 154, 'new Basis(r, f, u)') && cs(WS, 155, 'Mathf.Lerp(0.6f, 1.8f, Vfx.EaseOut(Vfx.Ramp(t, 0, 0.2)))'));
  confere('WS:258-259 o halo: Sphere(0,15), cor a 30% do branco com alfa 0,8, Glow (0; 0,6); a luz: Flash no acerto, cor do estilo, alcance 3',
    cs(WS, 258, 'Vfx.Sphere(0.15f), color.Lerp(Colors.White, 0.3f) with { A = 0.8f }, hit, Vfx.Glow(0f, 0.6f)') && cs(WS, 259, 'Vfx.Flash(root, hit, color, 3f)'));
  confere('WS:261-269 as faíscas: style.Sparks, vida 0,3, Streak, rampa branco → cor a 40% do branco → cor com alfa 0; abertura 45; velocidade 4 a 7; amortecimento 4 a 6; gravidade −5',
    cs(WS, 261, 'Vfx.Particles(root, style.Sparks, 0.3f, Vfx.Streak, Vfx.Glow(0f, 0.8f)') && cs(WS, 262, '(0f, Colors.White), (0.5f, color.Lerp(Colors.White, 0.4f)), (1f, color with { A = 0f })') &&
    cs(WS, 264, 'StrikeForm.Thrust => 45') && cs(WS, 265, 'InitialVelocityMin = 4f') && cs(WS, 266, 'InitialVelocityMax = 7f') && cs(WS, 267, 'DampingMin = 4f') && cs(WS, 268, 'DampingMax = 6f') && cs(WS, 269, '? -2 : -5'));
  confere('WS:299-304 o Tick da lança: revelar 1,05 × EaseOut(varredura), 2 no fim; opacidade 1 − Ramp(t; segura; some); escala 1 + 0,08 × Ramp(t; 0; some)',
    cs(WS, 299, 'Vfx.Ramp(t, 0, style.Sweep)') && cs(WS, 300, 'Vfx.Ramp(t, style.Hold, style.Out)') && cs(WS, 301, 'sweep >= 1f ? 2f : 1.05f * Vfx.EaseOut(sweep)') && cs(WS, 302, 'Vfx.FadeAll(shape, 1f - gone)') &&
    cs(WS, 303, '1f + 0.08f * Vfx.Ramp(t, 0, style.Out)') && cs(WS, 304, '.Scaled(Vector3.One * grow)'));
  confere('WS:309-312 o Tick do pulso: k = Ramp(t; nasce; nasce + 0,2); visível com t ≥ nasce; escala 0,5 → 2,2 com EaseOut; opacidade 1 − k',
    cs(WS, 309, 'Vfx.Ramp(t, at, at + 0.2)') && cs(WS, 310, 'ring.Visible = t >= at') && cs(WS, 311, 'Mathf.Lerp(0.5f, 2.2f, Vfx.EaseOut(k))') && cs(WS, 312, 'Vfx.FadeAll(ring, 1f - k)'));
  confere('WS:316-320 marca 1 − Ramp(t; 0,06; 0,24); halo 0,5 → 1,1 com EaseOut em 0,12 s e 1 − Ramp(t; 0,02; 0,12); luz 1,6 × (1 − Ramp(t; 0; 0,2))',
    cs(WS, 316, 'Vfx.FadeAll(mark, 1f - Vfx.Ramp(t, 0.06, 0.24))') && cs(WS, 318, 'Mathf.Lerp(0.5f, 1.1f, Vfx.EaseOut(Vfx.Ramp(t, 0, 0.12)))') && cs(WS, 319, 'Vfx.Fade(flash, 1f - Vfx.Ramp(t, 0.02, 0.12))') && cs(WS, 320, '1.6f * (1f - Vfx.Ramp(t, 0, 0.2))'));
  confere('WS:324-325 o Tick dos sulcos: o revelar da lança; opacidade 1 − Ramp(t; segura; some + 0,08). WS:362 o sulco escuro tem SortingOffset −1 (lacuna L4)',
    cs(WS, 324, 'sweep >= 1f ? 2f : 1.05f * Vfx.EaseOut(sweep)') && cs(WS, 325, 'Vfx.Ramp(t, style.Hold, style.Out + 0.08)') && cs(WS, 362, 'SortingOffset = -1'));
  confere('Vfx.cs:27-29 luz só no Alto e no Ultra; no Alto a quantidade de partículas é a cheia. :108 Ramp, :114 EaseOut = 1 − (1 − x)³',
    cs(VF, 27, 'GraphicsSettings.Quality >= GraphicsQuality.High') && cs(VF, 29, 'Math.Max(1, (int)MathF.Round(full * Amount))') && cs(VF, 108, '(float)Math.Clamp((t - a) / (b - a), 0, 1)') && cs(VF, 114, '1f - MathF.Pow(1f - Math.Clamp(x, 0f, 1f), 3f)'));
  confere('Vfx.cs:143-156 o raio-x: filho "Xray" com Glow por cima (onTop), alfa × xray, deslocado skip ao longo do X; a malha é Lance(snapped(tamanho − skip; 0,1), largura)',
    cs(VF, 149, 'Lance(Mathf.Snapped(box.Size.X - skip, 0.1f), box.Size.Z)') && cs(VF, 151, 'Name = "Xray"', 'Glow(edgeSoft, core, tipBoost, onTop: true)') && cs(VF, 152, 'new Vector3(Math.Max(0f, skip), 0, 0)') && cs(VF, 154, 'color with { A = color.A * xray }'));
  confere('Vfx.cs:42 e :59 os padrões dos materiais (Glow 0,6; 0,6; 0 e Dark borda 0,5) são os de MATERIAL_DO_CATALOGO; :313 o anel tem 64 fatias por padrão, as do catálogo (FATIAS.anel)',
    cs(VF, 42, 'Glow(float edgeSoft = 0.6f, float core = 0.6f, float tipBoost = 0f, bool onTop = false)') && cs(VF, 59, 'Dark(Color color, float edgeSoft = 0.5f)') && cs(VF, 313, 'int segments = 64') &&
    igual(CG.MATERIAL_DO_CATALOGO, { brilho: { edge_soft: 0.6, core_white: 0.6, tip_boost: 0 }, brilho_frente: { edge_soft: 0.6, core_white: 0.6, tip_boost: 0 }, sombra: { edge_soft: 0.5 } }) && VP.FATIAS.anel === 64);
  // (o Game.Skills.cs muda de tamanho a cada entrega do cliente: a linha é procurada pelo texto, dentro do TrailWindow)
  const linhasGS = readFileSync(path.join(RAIZ, GS), 'utf8').split(/\r?\n/), iTW = linhasGS.findIndex((l) => /\bTrailWindow\(string clip\)/.test(l));
  const iJanela = iTW < 0 ? -1 : linhasGS.findIndex((l, i) => i > iTW && i < iTW + 30 && semEspaco(l).includes(semEspaco('"SkillThrust" => (0.18f, 0.40f)')));
  confere(`Game.Skills.cs (TrailWindow${iJanela >= 0 ? ', linha ' + (iJanela + 1) : ''}) a janela do rastro da Estocada: 0,18 a 0,40 do clipe`, iJanela >= 0);

  // as contas do jogo para alvo a 2,0 m, refeitas aqui com os números de cima (float32, como o C#)
  const f32 = Math.fround;
  const snap = (x, p) => f32(Math.floor(f32(f32(x / f32(p)) + f32(0.5))) * f32(p));
  const alcance = 2.0;
  const ponta = f32(f32(alcance) + f32(J.passaDoAlvo)), cauda = Math.max(f32(0.35), f32(ponta - f32(J.raio)));
  const comprimento = snap(Math.max(f32(0.6), f32(ponta - cauda)), 0.1);
  const pular = Math.max(0, f32(f32(J.raioXDesde) - cauda));
  const comprimentoRaioX = snap(f32(f32(J.raio) - pular), 0.1);                 // a caixa da lança tem o comprimento dela (x de 0 a comprimento)
  const nasce = J.sweep * Math.min(1, Math.max(0, f32(f32(f32(f32(alcance) - f32(0.35)) - cauda) / comprimento)));
  const sulcoDe = Math.max(f32(0.3), f32(cauda - f32(0.1))), sulco = snap(Math.max(f32(0.5), f32(ponta - sulcoDe)), 0.25);
  const vida = Math.max(J.out, 0.35) + 0.05;
  confere('as contas do jogo para alvo a 2,0 m: ponta 2,15; cauda 0,95; comprimento 1,2; raio-x pula 0,05; pulso nasce em 0,029167 s; sulco de 0,85 com 1,25; vida 0,40 s',
    perto(ponta, 2.15, 1e-6) && perto(cauda, 0.95, 1e-6) && perto(comprimento, 1.2, 1e-6) && perto(pular, 0.05, 1e-6) && perto(nasce, 0.05 * 0.7 / 1.2, 1e-6) && perto(sulcoDe, 0.85, 1e-6) && sulco === 1.25 && perto(vida, 0.4, 1e-12));
  confere('o comprimento do raio-x da lança em float32 com alcance 2,0 exato: snapped(1,2 − 0,05; 0,1) = 1,2 (fica a 1e-6 da fronteira com 1,1: lacuna L2)',
    perto(comprimentoRaioX, 1.2, 1e-6), `float32: ${comprimentoRaioX}`);

  // ==== B. a composição contra os números de cima ===========================================================================
  const ARQ = path.join(K8.PASTA_REAL, NOME + '.json');
  const bruto = JSON.parse(readFileSync(ARQ, 'utf8'));
  const comp = K8.lerComposicao(NOME);
  const IDS = ['rastro_dir', 'clarao', 'faiscas', 'lanca', 'lanca_xray', 'pulso', 'pulso_xray', 'sulco_escuro', 'sulco_luz', 'marca', 'marca_xray', 'halo'];
  const tr = Object.fromEntries(comp.trilhas.map((t) => [t.id, t])), an = Object.fromEntries(comp.ancoras.map((a) => [a.id, a]));
  const PECAS = IDS.slice(3);
  confere('a composição existe, é válida e está normalizada (gravar de novo não muda nada)', C.validar(bruto).length === 0 && igual(C.normalizar(bruto), bruto) && igual(K8.py('print(json.dumps(K.normalizar(d["c"])))', { c: bruto }), bruto));
  confere('formato 1.4 (F2-E5: material_parametros): versão 1, versão menor 4; habilidade 902; arma 903 na direita e nada na esquerda; clipe SkillThrust',
    bruto.versao === 1 && bruto.versao_menor === 4 && bruto.habilidade === 902 && bruto.armas.direita === 903 && bruto.armas.esquerda === null && bruto.clipe === 'SkillThrust' && bruto.nome === NOME);
  confere('12 trilhas (teto 16) com os 12 ids do contrato, nessa ordem: 1 rastro, 1 clarão, 1 rajada e 9 peças, todas ligadas',
    igual(bruto.trilhas.map((t) => t.id), IDS) && bruto.trilhas.length <= C.MAX.trilhas && igual(bruto.trilhas.map((t) => t.bloco), ['rastro', 'clarao', 'rajada', ...PECAS.map(() => 'peca')]) && bruto.trilhas.every((t) => t.ligado === true));
  confere('a nota diz o que é (revisão 4): prova de ferramenta; L1 fechada (material_parametros); L2 a L12 abertas; o raio-x da lança só é o do jogo com o alvo a 2,0 m (L2); exportada para o jogo atrás de MU_HABILIDADE_COMPOSTA, desligada; prova do caminho, não é arte (#217)',
    typeof bruto.nota === 'string' && bruto.nota.startsWith('prova de ferramenta') && ['L1 fechada (material_parametros)', 'L2 a L12 abertas', 'O raio-x da lança só é o do jogo com o alvo a 2,0 m (L2)', 'exportada para o jogo atrás de MU_HABILIDADE_COMPOSTA, desligada', 'prova do caminho, não é arte', '(#217)'].every((t) => bruto.nota.includes(t)) &&
    !/L1 a L10|L1 a L11|L1 a L12/.test(bruto.nota) && [...bruto.nota].length <= C.MAX.texto);
  confere('alvo boneco a 2,0 m, lateral 0 (o contato do golpe: WS:74)', bruto.alvo.tipo === 'boneco' && bruto.alvo.distancia.valor === J.contato && bruto.alvo.lateral.valor === 0);
  // F2-E5: as três âncoras da lança e do sulco passaram do herói para o ALVO (base), com o deslocamento nos eixos do herói:
  // a 2,0 m o ponto é o mesmo (alcance + deslocamento), e a outra distância a lança e o sulco acompanham o alvo
  const noAlvo = (a, ponto) => a.tipo === 'alvo' && a.ponto === 'base' && pertoV(a.deslocamento, [ponto[0] - alcance, ponto[1], ponto[2]], 1e-6);
  confere('âncoras (no alvo, base): cauda da lança 1,05 antes do alvo = [0,95; 1,15; 0,15] a 2,0 m (WS:129,131), a do raio-x 0,05 adiante (Vfx.cs:152), o sulco 1,15 antes = [0,85; 0; 0] (WS:143), o acerto no alvo a 1,0 de altura (WS:59,110) e o pulso 0,35 antes (WS:138)',
    noAlvo(an.lanca_cauda, [cauda, J.altura, 0.15]) && igual(an.lanca_cauda.deslocamento, [-1.05, 1.15, 0.15]) && noAlvo(an.lanca_xray_cauda, [cauda + pular, J.altura, 0.15]) && igual(an.lanca_xray_cauda.deslocamento, [-1, 1.15, 0.15]) &&
    noAlvo(an.sulco, [sulcoDe, 0, 0]) && igual(an.sulco.deslocamento, [-1.15, 0, 0]) && !comp.ancoras.some((a) => a.tipo === 'heroi') && an.alvo_golpe.tipo === 'alvo' && an.alvo_golpe.ponto === 'base' && pertoV(an.alvo_golpe.deslocamento, [0, J.alturaDoAcerto, 0]) &&
    an.alvo_pulso.tipo === 'alvo' && an.alvo_pulso.ponto === 'base' && pertoV(an.alvo_pulso.deslocamento, [-0.35, J.alturaDoAcerto, 0]));
  const hex = (c) => '#' + c.map((x) => Math.round(x * 255).toString(16).padStart(2, '0')).join('');
  const aoBranco = (c, k) => c.map((x) => x + (1 - x) * k);
  const AZUL = hex(J.cor), CLARO = hex(aoBranco(J.cor, 0.3)), ESCURO = hex([0.06, 0.05, 0.04]);
  confere('as cores em "#rrggbb": o estilo #73bfff (WS:50), a 30% do branco #9dd2ff (WS:153,258), o escuro #0f0d0a (WS:145)', AZUL === '#73bfff' && CLARO === '#9dd2ff' && ESCURO === '#0f0d0a');
  const v = (o) => o?.valor, regra = (...os) => os.every((o) => o?.origem === 'regra');
  const cl = tr.clarao;
  confere('clarao: no acerto, cor do estilo, alcance 3, energia 1,6 → 0 em 0,2 s em linha reta (WS:259,320); tudo "regra"',
    cl.onde.ancora === 'alvo_golpe' && cl.quando.evento === 'acerto' && v(cl.quando.atraso_s) === 0 && v(cl.cor) === AZUL && v(cl.alcance) === 3 && igual(v(cl.energia).chaves, [[0, 1.6], [0.2, 0]]) && regra(cl.cor, cl.alcance, cl.energia));
  const fa = tr.faiscas, dirJogo = [-1 / Math.hypot(1, 0.5), 0.5 / Math.hypot(1, 0.5), 0];
  confere('faiscas: no acerto, 8, vida 0,3, direção (−1; 0,5; 0) normalizada com 4 casas, abertura 45, velocidade 4 a 7, gravidade 5, branco → cor do estilo, opacidade 1 → 0 (WS:50,136,261-269); tudo "regra"',
    fa.onde.ancora === 'alvo_golpe' && v(fa.quantidade) === J.faiscas && v(fa.vida) === 0.3 && pertoV(v(fa.direcao), dirJogo, 5e-5) && v(fa.abertura) === 45 && v(fa.velocidade_min) === 4 && v(fa.velocidade_max) === 7 && v(fa.gravidade) === 5 &&
    v(fa.cor_inicio) === '#ffffff' && v(fa.cor_fim) === AZUL && v(fa.opacidade_inicio) === 1 && v(fa.opacidade_fim) === 0 &&
    regra(fa.quantidade, fa.vida, fa.direcao, fa.abertura, fa.velocidade_min, fa.velocidade_max, fa.gravidade, fa.cor_inicio, fa.cor_fim, fa.opacidade_inicio, fa.opacidade_fim));
  confere('faiscas: tamanho e semente são "proposta" (a malha Streak e o sorteio do jogo não cabem na rajada: lacuna L5)', ['tamanho_min', 'tamanho_max', 'tamanho_fim', 'semente'].every((k) => fa[k].origem === 'proposta'));
  const chaves = (t, k) => v(t[k])?.chaves, par = (t) => Object.fromEntries(Object.entries(t.fonte.parametros).map(([k, o]) => [k, o.valor]));
  const comum = (t, cat, p, mat, anc, atraso = 0, dur = vida) => t.fonte.catalogo === cat && igual(par(t), p) && v(t.material) === mat && t.onde.ancora === anc && v(t.onde.seguir) === false && t.tempo === 'real_s' &&
    t.quando.evento === 'acerto' && perto(v(t.quando.atraso_s), atraso, 1e-6) && perto(v(t.duracao), dur, 1e-6) && !('raio' in t) && !('angulo' in t) && !('giro' in t) && !('forca' in t) && t.no_jogo_hoje === true;
  const REV = [[0, 0, 'sai_cubica'], [J.sweep, 1.05], [0.050001, 2]];
  for (const [id, k, anc, comp_] of [['lanca', 1, 'lanca_cauda', comprimento], ['lanca_xray', J.raioX, 'lanca_xray_cauda', comprimentoRaioX]]) {
    const t = tr[id];
    confere(`${id}: lanca {${comp_.toFixed(1)}; 0,42}, ${id === 'lanca' ? 'brilho' : 'brilho_frente'}, 0,40 s; escala 1 → 1,08 em 0,28 s; opacidade ${k} até 0,08 s e 0 em 0,28 s; revelar 0 → 1,05 (sai_cubica) em 0,05 s e 2 logo depois; cor do estilo (WS:128-135,299-304)`,
      comum(t, 'lanca', { comprimento: f32(comp_) === f32(1.2) ? 1.2 : comp_, largura: J.largura }, id === 'lanca' ? 'brilho' : 'brilho_frente', anc) && igual(chaves(t, 'escala'), [[0, 1], [J.out, 1.08]]) &&
      igual(chaves(t, 'opacidade'), [[0, k], [J.hold, k], [J.out, 0]]) && igual(chaves(t, 'revelar'), REV) && igual(chaves(t, 'cor'), [[0, AZUL]]) && !('base' in t) && !('altura' in t));
  }
  confere('lanca: tudo "regra"; lanca_xray: o comprimento é "proposta" até a medida no Godot (lacuna L2) e o resto "regra"',
    regra(tr.lanca.fonte.parametros.comprimento, tr.lanca.fonte.parametros.largura, tr.lanca.duracao, tr.lanca.escala, tr.lanca.opacidade, tr.lanca.revelar, tr.lanca.cor, tr.lanca.material) &&
    tr.lanca_xray.fonte.parametros.comprimento.origem === 'proposta' && regra(tr.lanca_xray.fonte.parametros.largura, tr.lanca_xray.opacidade, tr.lanca_xray.material));
  const ANEL = [-90, 0, -90];
  for (const [id, k] of [['pulso', 1], ['pulso_xray', J.raioX]]) {
    const t = tr[id];
    confere(`${id}: anel {0,26; 0,09} 0,35 antes do acerto, de pé; nasce 0,029167 s depois do acerto e dura o resto da vida; escala 0,5 → 2,2 (sai_cubica) e opacidade ${k} → 0 em 0,2 s; cor do estilo (WS:138-140,307-313)`,
      comum(t, 'anel', { raio: 0.26, largura: 0.09 }, id === 'pulso' ? 'brilho' : 'brilho_frente', 'alvo_pulso', nasce, vida - nasce) && igual(v(t.base), ANEL) && igual(chaves(t, 'escala'), [[0, 0.5, 'sai_cubica'], [0.2, 2.2]]) &&
      igual(chaves(t, 'opacidade'), [[0, k], [0.2, 0]]) && igual(chaves(t, 'cor'), [[0, AZUL]]) && !('revelar' in t) && regra(t.base, t.escala, t.opacidade, t.cor, t.material, t.duracao, t.quando.atraso_s));
  }
  for (const [id, k] of [['marca', 1], ['marca_xray', J.raioX]]) {
    const t = tr[id];
    confere(`${id}: anel {0,22; 0,06} no acerto, de pé; escala 0,6 → 1,8 (sai_cubica) em 0,2 s; opacidade ${k} até 0,06 s e 0 em 0,24 s; cor a 30% do branco (WS:153-155,316)`,
      comum(t, 'anel', { raio: 0.22, largura: 0.06 }, id === 'marca' ? 'brilho' : 'brilho_frente', 'alvo_golpe') && igual(v(t.base), ANEL) && igual(chaves(t, 'escala'), [[0, 0.6, 'sai_cubica'], [0.2, 1.8]]) &&
      igual(chaves(t, 'opacidade'), [[0, k], [0.06, k], [0.24, 0]]) && igual(chaves(t, 'cor'), [[0, CLARO]]) && !('revelar' in t) && regra(t.base, t.escala, t.opacidade, t.cor, t.material));
  }
  for (const [id, larg, mat, h, k, c] of [['sulco_escuro', 0.34, 'sombra', 0.03, 0.55, ESCURO], ['sulco_luz', 0.12, 'brilho', 0.04, 0.8, AZUL]]) {
    const t = tr[id];
    confere(`${id}: risco_chao {1,25; ${String(larg).replace('.', ',')}}, ${mat}, altura ${String(h).replace('.', ',')}; opacidade ${String(k).replace('.', ',')} até 0,08 s e 0 em 0,36 s; revelar como a lança; cor ${c} (WS:143-147,322-326)`,
      comum(t, 'risco_chao', { comprimento: sulco, largura: larg }, mat, 'sulco') && igual(chaves(t, 'altura'), [[0, h]]) && igual(chaves(t, 'opacidade'), [[0, k], [J.hold, k], [0.36, 0]]) && perto(J.out + 0.08, 0.36, 1e-12) && igual(chaves(t, 'revelar'), REV) &&
      igual(chaves(t, 'cor'), [[0, c]]) && !('escala' in t) && !('base' in t) && regra(t.altura, t.opacidade, t.revelar, t.cor, t.material));
  }
  confere('halo: esfera {0,15} no acerto; escala 0,5 → 1,1 (sai_cubica) em 0,12 s; opacidade 0,8 até 0,02 s e 0 em 0,12 s; cor a 30% do branco (WS:258,318-319)',
    comum(tr.halo, 'esfera', { raio: 0.15 }, 'brilho', 'alvo_golpe') && igual(chaves(tr.halo, 'escala'), [[0, 0.5, 'sai_cubica'], [0.12, 1.1]]) && igual(chaves(tr.halo, 'opacidade'), [[0, 0.8], [0.02, 0.8], [0.12, 0]]) &&
    igual(chaves(tr.halo, 'cor'), [[0, CLARO]]) && !('revelar' in tr.halo) && !('base' in tr.halo) && regra(tr.halo.escala, tr.halo.opacidade, tr.halo.cor, tr.halo.material));
  // F2-E5 (formato 1.4): os parâmetros do material de cada peça são os do código (linhas conferidas na parte A); o raio-x
  // herda os do pai (Vfx.XrayPiece: Glow(edgeSoft, core, tipBoost, onTop: true)); o que o código deixa no padrão não é escrito
  const MAT = { lanca: [0.4, 0.5, 0.9], lanca_xray: [0.4, 0.5, 0.9], pulso: [0.8, 0.6, 0], pulso_xray: [0.8, 0.6, 0], marca: [0.8, 0.8, 0], marca_xray: [0.8, 0.8, 0], sulco_luz: [0.7, 0.6], halo: [0, 0.6], sulco_escuro: [0.6] };
  confere('material_parametros nas 9 peças, tudo "regra": lança 0,4; 0,5; 0,9 · pulso 0,8; 0,6; 0 · marca 0,8; 0,8; 0 · sulco de luz 0,7; 0,6 · halo 0; 0,6 · sulco escuro borda 0,6; cada raio-x igual ao pai; a ponta que o código deixa no padrão não é escrita',
    PECAS.every((id) => { const mp = tr[id].material_parametros, n = MAT[id]; return !!mp && igual(Object.keys(mp), C.PARAMETROS_DO_MATERIAL.slice(0, n.length)) && Object.values(mp).every((o, i) => o.valor === n[i] && o.origem === 'regra'); }) &&
    igual(Object.keys(MAT).sort(), [...PECAS].sort()));
  confere('os parâmetros resolvidos (o que falta vale o padrão do material): sulco de luz e halo com ponta 0 (Vfx.Glow tipBoost = 0); a sombra só tem borda',
    igual(C.parametrosDoMaterial(tr.sulco_luz), { borda: 0.7, miolo: 0.6, ponta: 0 }) && igual(C.parametrosDoMaterial(tr.halo), { borda: 0, miolo: 0.6, ponta: 0 }) && igual(C.parametrosDoMaterial(tr.sulco_escuro), { borda: 0.6 }) &&
    igual(C.parametrosDoMaterial(tr.lanca_xray), C.parametrosDoMaterial(tr.lanca)) && igual(C.parametrosDoMaterial(tr.pulso_xray), C.parametrosDoMaterial(tr.pulso)) && igual(C.parametrosDoMaterial(tr.marca_xray), C.parametrosDoMaterial(tr.marca)));
  confere('a base [−90; 0; −90] (ordem YXZ) é a Basis(direita, frente, cima) do anel do jogo: X da malha → direita (+Z), Y → frente (+X), Z → cima (+Y) (WS:139,154)',
    (() => { const R = Pe.rotBase(ANEL), col = (k) => R.map((l) => l[k]); return pertoV(col(0), [0, 0, 1], 1e-12) && pertoV(col(1), [1, 0, 0], 1e-12) && pertoV(col(2), [0, 1, 0], 1e-12); })());
  confere('cada peça é completa sozinha (todos os parâmetros do catálogo e o material no arquivo) e cada trilha tem a nota com o arquivo e a linha do .cs',
    PECAS.every((id) => { const t = bruto.trilhas.find((x) => x.id === id), e = C.entradaDoCatalogo(t.fonte.catalogo); return e.parametros.every((p) => typeof t.fonte.parametros[p.nome]?.valor === 'number') && typeof t.material?.valor === 'string'; }) &&
    bruto.trilhas.every((t) => /(WeaponStrikeVfx\.cs|Vfx\.cs):\d+|StartSkillTrail/.test(t.nota || '')));

  // ==== C. o rastro igual ao do criar-composicao =============================================================================
  const pastaCriar = path.join(tmp, 'criar');
  const rc = cli('criar-composicao', '--habilidade', '902', '--direita', '903', '--pasta', pastaCriar, '--json');
  const criada = rc.status === 0 ? JSON.parse(rc.stdout).composicao : null;
  confere('criar-composicao --habilidade 902 --direita 903 (em pasta temporária) cria a composição do rastro da habilidade', rc.status === 0 && criada?.trilhas?.length === 1 && criada.habilidade === 902, (rc.stderr || '').trim().split('\n').pop());
  if (criada) {
    const nc = C.normalizar(criada);
    confere('o rastro_dir da prova é igual, campo a campo, ao que o criar-composicao gera (janela 0,18 a 0,40 do TrailWindow de Game.Skills.cs, saturado, tudo "regra")',
      igual(bruto.trilhas[0], nc.trilhas[0]) && v(bruto.trilhas[0].inicio) === 0.18 && v(bruto.trilhas[0].fim) === 0.4 && bruto.trilhas[0].no_jogo_hoje === true);
    confere('as âncoras do rastro, o evento do acerto, o clipe, a postura e as unidades também são os do criar-composicao',
      igual(bruto.ancoras.slice(0, nc.ancoras.length), nc.ancoras) && igual(bruto.eventos, nc.eventos) && bruto.clipe === nc.clipe && bruto.nome_no_jogo === nc.nome_no_jogo && bruto.postura === nc.postura && Object.entries(nc.unidades).every(([k, x]) => bruto.unidades[k] === x));
  }

  // ==== D. medir ===========================================================================================================
  const rm = cli('medir', '--composicao', NOME, '--json');
  const medir = rm.status === 0 ? JSON.parse(rm.stdout) : null;
  confere('medir --composicao Prova_Estocada_902_903 --json: 0 erro objetivo', rm.status === 0 && medir.contagem.erros_objetivos === 0, medir ? JSON.stringify(medir.contagem) : (rm.stderr || '').trim().split('\n').pop());
  if (medir) {
    const ap = medir.registros.filter((r) => r.metrica === 'peca.aparece');
    confere('"peca.aparece" dentro nas 9 peças (erro objetivo, 0 problemas em cada uma)', ap.length === 9 && igual(ap.map((r) => r.evidencia.trilha), PECAS) && ap.every((r) => r.estado === 'dentro' && r.classe === 'erro objetivo' && r.valor === 0));
    confere('nenhum registro de classe "erro objetivo" está fora (golpe e efeitos)', !medir.registros.some((r) => r.classe === 'erro objetivo' && r.estado === 'fora'));
  }

  // ==== E. o pedido com todos os quadros do clipe ============================================================================
  confere('lerQuadros: sem o texto, os quadros padrão de sempre; "todos", os n quadros de 0 a n − 1 (passa do máximo de 24 da lista escrita); lista de 25 continua recusada',
    igual(lerQuadros(undefined, 25), QUADROS_PADRAO) && igual(lerQuadros(undefined, 10), QUADROS_PADRAO.filter((k) => k < 10)) && TODOS_OS_QUADROS === 'todos' && igual(lerQuadros('todos', 25), Array.from({ length: 25 }, (_, k) => k)) &&
    igual(lerQuadros('0,6', 25), [0, 6]) && /no máximo 24/.test(lanca(() => lerQuadros(Array.from({ length: 25 }, (_, k) => k).join(','), 30)) || '') && /vírgula/.test(lanca(() => lerQuadros('tudo', 25)) || ''));
  const indice = L.lerIndice();
  const pastaG = path.join(tmp, 'godot');
  const ped = gerarPedido(indice, { composicao: NOME, quadros: 'todos', saida: pastaG });
  const esp = ped.esperado, T = esp.clipe.duracao_s, acertoS = esp.clipe.acerto_fracao * T;
  confere('godot-pedido --quadros todos: os 25 quadros do clipe de 0,8 s (0 a 24), com o sha256 da composição gravada', igual(ped.pedido.quadros, Array.from({ length: 25 }, (_, k) => k)) && esp.quadros.length === 25 && ped.pedido.composicao_sha256 === sha(ARQ));
  const pedPadrao = gerarPedido(indice, { composicao: NOME, saida: path.join(tmp, 'padrao') });
  confere('sem a opção o pedido é o de sempre (quadros 0, 6, 8, 9, 14, 24) e o esperado desses quadros é igual ao dos mesmos quadros do pedido completo',
    igual(pedPadrao.pedido.quadros, QUADROS_PADRAO) && pedPadrao.esperado.quadros.every((q) => igual(q, esp.quadros.find((x) => x.k === q.k))));
  confere('os 25 quadros cobrem a vida inteira do efeito: antes do acerto, os 0,40 s e depois (as 9 peças visíveis de 8 ou 9 a 19; nenhuma antes de 8 nem depois de 19)',
    esp.quadros.every((q) => PECAS.every((id) => q.pecas[id].visivel === (q.k >= (id.startsWith('pulso') ? 9 : 8) && q.k <= 19))));

  // ==== F. as comparações com o feito à mão, com um medido fabricado pelas contas do jogo ====================================
  const tol = JSON.parse(readFileSync(TOLERANCIAS, 'utf8'));
  // o jogo, pelas contas escritas aqui (Vfx.cs:108 e :114; WS:299-326), em float32 onde o C# usa float
  const Ramp = (t, a, b) => (b <= a ? (t >= a ? 1 : 0) : f32(Math.min(1, Math.max(0, (t - a) / (b - a)))));
  const EaseOut = (x) => f32(1 - Math.pow(f32(1 - Math.min(1, Math.max(0, x))), 3));
  const Lerp = (a, b, k) => f32(f32(a) + f32(f32(f32(b) - f32(a)) * k));
  const c4 = (c, a = 1) => [f32(c[0]), f32(c[1]), f32(c[2]), f32(a)];
  const corJ = J.cor, claroJ = aoBranco(J.cor.map(f32), f32(0.3)).map(f32);
  const cxLanca = (Lc, W) => ({ aabb: [[0, -0.275 * W, -0.5 * W], [Lc, 0.55 * W, W]], vertices: 4 * 4 * 6 });          // Vfx.cs:411-436: 4 trechos × 4 faces, losango 0,5 e 0,275
  const cxAnel = (r, w, n) => ({ aabb: [[-(r + w / 2), 0, -(r + w / 2)], [2 * r + w, 0, 2 * r + w]], vertices: n * 6 });   // Vfx.cs:313-330
  const cxRisco = (Lc, W) => ({ aabb: [[0, 0, -W / 2], [Lc, 0, W]], vertices: 4 * 6 });                                 // Vfx.cs:556-568: largura cheia a 60%
  const cxEsfera = (r) => { const e = r * Math.sin(3 * Math.PI / 7); return { aabb: [[-e, -r, -e], [2 * e, 2 * r, 2 * e]], vertices: (6 + 2) * (12 + 1) }; }; // Vfx.cs:304 SphereMesh 12 × 6
  const glow = (shader, e, c, t) => ({ shader, nome: shader.replace('vfx_', ''), edge_soft: f32(e), core_white: f32(c), tip_boost: f32(t) });
  // O que a rodada REAL no Godot (4.7.2, 2026-12-11) mostrou, e que o medido fabricado aqui passou a imitar:
  // (1) a caixa das malhas PLANAS (anel, risco) tem espessura no Godot, nas do jogo e nas que o adaptador monta;
  const ESPESSURA_PLANA = 9.999999747378752e-06;                                 // o tamanho Y lido do medido real (o float32 de 0,00001)
  const noGodot = (m) => ({ classe: 'ArrayMesh', aabb: [m.aabb[0], m.aabb[1].map((x) => (x === 0 ? ESPESSURA_PLANA : x))], vertices: m.vertices });
  // (2) o halo não tem orientação própria (Vfx.Piece sem base, WS:258) e a raiz do efeito não gira: fica nos eixos do MUNDO.
  //     efeito.colunas do medido real, os eixos do mundo nos da composição (no ajudante o herói olha para o +Z do mundo):
  const RAIZ_DO_EFEITO = [[-4.371139183945161e-8, 0, -1], [0, 1, 0], [1, 0, -4.371139183945161e-8]];
  const naRaiz = (s) => RAIZ_DO_EFEITO.map((c) => c.map((x) => x * s));
  // (3) com o efeito morto, a luz vem só com { aceso: false, energia: 0 }; o material traz também o nome; a sombra traz core_white e tip_boost nulos.
  const I3 = (s) => [[s, 0, 0], [0, s, 0], [0, 0, s]], PE = (s) => [[0, 0, s], [s, 0, 0], [0, s, 0]];                 // Basis(f, u, r) e Basis(r, f, u), × escala
  const acertoV = [alcance, J.alturaDoAcerto, 0];
  /** O medido_a_mao.json que o jogo daria, pelas contas de cima. op: { raioX: comprimento do raio-x da lança } */
  function fabricaAMao(op = {}) {
    const Lx = op.raioX ?? 1.2;
    const quadros = esp.quadros.map((q) => {
      const t = q.s - acertoS, vivo = t >= 0 && t < vida;
      const pecas = {}, some = (id) => { pecas[id] = { visivel: false }; };
      if (!vivo) { PECAS.forEach(some); return { k: q.k, s: q.s, t_real: t, efeito_vivo: false, pecas, claroes: { clarao: { aceso: false, energia: 0 } } }; }
      const varre = Ramp(t, 0, J.sweep), rev = varre >= 1 ? 2 : f32(f32(1.05) * EaseOut(varre));
      const cresce = f32(1 + f32(f32(0.08) * Ramp(t, 0, J.out))), fLanca = f32(1 - Ramp(t, J.hold, J.out));
      const poe = (id, origem, colunas, tint, fade, revelar, material, malha, extra = {}) => { pecas[id] = { visivel: true, origem, colunas, tint, fade, alfa_efetivo: tint[3] * fade, revelar, material, malha, ...extra }; };
      poe('lanca', [cauda, f32(J.altura), f32(0.15)], I3(cresce), c4(corJ), fLanca, rev, glow('vfx_brilho', 0.4, 0.5, 0.9), cxLanca(comprimento, f32(J.largura)));
      poe('lanca_xray', [cauda + pular * cresce, f32(J.altura), f32(0.15)], I3(cresce), c4(corJ, J.raioX), fLanca, rev, glow('vfx_brilho_frente', 0.4, 0.5, 0.9), cxLanca(Lx, f32(J.largura)));
      if (t >= nasce) {
        const k = Ramp(t, nasce, nasce + 0.2), s = Lerp(0.5, 2.2, EaseOut(k)), o = [f32(alcance - 0.35), J.alturaDoAcerto, 0];
        poe('pulso', o, PE(s), c4(corJ), f32(1 - k), 2, glow('vfx_brilho', 0.8, 0.6, 0), noGodot(cxAnel(0.26, 0.09, 32)));
        poe('pulso_xray', o, PE(s), c4(corJ, J.raioX), f32(1 - k), 2, glow('vfx_brilho_frente', 0.8, 0.6, 0), noGodot(cxAnel(0.26, 0.09, 32)));
      } else { some('pulso'); some('pulso_xray'); }
      const fSulco = f32(1 - Ramp(t, J.hold, J.out + 0.08));
      poe('sulco_escuro', [sulcoDe, f32(0.03), 0], I3(1), c4([0.06, 0.05, 0.04], 0.55), fSulco, rev, { shader: 'vfx_sombra', nome: 'sombra', edge_soft: f32(0.6), core_white: null, tip_boost: null, cor: c4([0.06, 0.05, 0.04], 0.55) }, noGodot(cxRisco(sulco, f32(0.34))), { tint_vem_de: 'material' });
      poe('sulco_luz', [sulcoDe, f32(0.04), 0], I3(1), c4(corJ, 0.8), fSulco, rev, glow('vfx_brilho', 0.7, 0.6, 0), noGodot(cxRisco(sulco, f32(0.12))));
      const sM = Lerp(0.6, 1.8, EaseOut(Ramp(t, 0, 0.2))), fM = f32(1 - Ramp(t, 0.06, 0.24));
      poe('marca', acertoV, PE(sM), c4(claroJ), fM, 2, glow('vfx_brilho', 0.8, 0.8, 0), noGodot(cxAnel(0.22, 0.06, 32)));
      poe('marca_xray', acertoV, PE(sM), c4(claroJ, J.raioX), fM, 2, glow('vfx_brilho_frente', 0.8, 0.8, 0), noGodot(cxAnel(0.22, 0.06, 32)));
      poe('halo', acertoV, (op.haloNosEixosDoHeroi ? I3 : naRaiz)(Lerp(0.5, 1.1, EaseOut(Ramp(t, 0, 0.12)))), c4(claroJ, 0.8), f32(1 - Ramp(t, 0.02, 0.12)), 2, glow('vfx_brilho', 0, 0.6, 0), cxEsfera(f32(0.15)));
      const energia = f32(f32(1.6) * f32(1 - Ramp(t, 0, 0.2)));
      return { k: q.k, s: q.s, t_real: t, efeito_vivo: true, pecas, claroes: { clarao: { aceso: energia > 0, energia, alcance: 3, cor: corJ.map(f32), ponto: acertoV } } };
    });
    return { formato: 'godot-medido-a-mao', versao: 1, ok: true, estilo: 'Lunge', alcance_m: 2.0, qualidade: 'Alto', velocidade_do_golpe: 1, composicao_sha256: esp.composicao_sha256, nos_de_efeito_no_fim: 0,
      efeito: { raiz: 'Vfx_StrikeLunge', origem: [0, 0, 0], colunas: RAIZ_DO_EFEITO },
      malhas_da_composicao: { lanca: cxLanca(1.2, 0.42), lanca_xray: cxLanca(1.2, 0.42), pulso: noGodot(cxAnel(0.26, 0.09, 64)), pulso_xray: noGodot(cxAnel(0.26, 0.09, 64)), sulco_escuro: noGodot(cxRisco(1.25, 0.34)), sulco_luz: noGodot(cxRisco(1.25, 0.12)),
        marca: noGodot(cxAnel(0.22, 0.06, 64)), marca_xray: noGodot(cxAnel(0.22, 0.06, 64)), halo: cxEsfera(0.15) },
      quadros,
      faiscas: { quantidade: J.faiscas, vida: f32(0.3), direcao: dirJogo.map(f32), abertura: 45, vel_min: 4, vel_max: 7, gravidade: 5, gravidade_vetor: [0, -5, 0], amortecimento: [4, 6], malha: { tipo: 'BoxMesh', tamanho: [0.035, 0.42, 0.035] } } };
  }
  /** O medido.json do modo composto que concorda com a bancada (o esperado com a etiqueta do Godot), como em validar_f2e3. */
  const medidoDe = (e, op = {}) => { const m = copia(e); m.formato = 'godot-medido'; m.clipe.acerto_regra = m.clipe.acerto_fracao; delete m.fim_s; m.quadros.forEach((q) => { q.imagem = `godot_q${q.k}.png`; for (const id of Object.keys(q.pecas)) if (q.pecas[id].visivel) q.pecas[id].material = (op.materialDe ?? materialDoNo)(id); }); return m; };
  // F2-E5: o adaptador aplica os material_parametros e o medido do composto traz, por peça, o material LIDO DO NÓ na forma do
  // medido_a_mao.json: { shader, nome, edge_soft, core_white, tip_boost, cor? } (float32; a sombra só tem edge_soft e traz a cor)
  const materialDoNo = (id) => { const t = tr[id], tipo = t.material.valor, p = C.parametrosDoMaterial(t), n = (x) => (typeof x === 'number' ? f32(x) : null);
    return { shader: 'vfx_' + tipo, nome: tipo, edge_soft: n(p.borda), core_white: n(p.miolo), tip_boost: n(p.ponta), ...(tipo === 'sombra' ? { cor: c4([0.06, 0.05, 0.04], 1) } : {}) }; };
  /** A forma ANTIGA (F2-E4): o medido do composto só diz o nome do material; o comparador cai nos padrões do material e diz. */
  const materialSoNome = (id) => tr[id].material.valor;
  const med = medidoDe(esp);
  const ctx = CG.contextoDaComposicao(comp, { acerto_s: acertoS });
  const roda = (mao, t = tol, e = esp, m = med) => { const B = CG.ladoAMao(mao); return { C2: CG.compararLados(CG.ladoComposto(m, ctx, mao.malhas_da_composicao ?? null), B, t.a_mao, ctx), C3: CG.compararLados(CG.ladoDaBancada(e, ctx), B, t.a_mao, ctx) }; };
  const reg = (res, metrica, id = null) => res.registros.find((r) => r.metrica === metrica && (r.id ?? null) === id);
  const nasDuas = (r, f) => f(r.C2) && f(r.C3);
  const quadroDe = (mao, k) => mao.quadros.find((q) => q.k === k);
  const muda = (f, t = tol) => { const m = fabricaAMao(); f(m); return roda(m, t); };
  const fora = (r, metrica, id, k = null) => nasDuas(r, (c) => { const x = reg(c, metrica, id); return x?.estado === 'fora' && x.classe === 'aviso técnico' && x.gravidade === 1 && !x.lacuna && (k === null || x.evidencia.quadro === k) && c.achados.some((a) => a.metrica === metrica && a.id === id && Number.isInteger(a.numero)); });

  confere('o contexto da composição: caixa e vértices do catálogo (lança 96, anel 384, risco 24), material, o degrau do revelar (0,05 a 0,050001 s) nas 4 peças que o têm, a luz e as faíscas',
    ctx.pecas.lanca.vertices === 96 && ctx.pecas.pulso.vertices === 384 && ctx.pecas.sulco_luz.vertices === 24 && igual(ctx.pecas.lanca.caixa, [[0, -0.275 * 0.42, -0.21], [1.2, 0.55 * 0.42, 0.42]]) &&
    ['lanca', 'lanca_xray', 'sulco_escuro', 'sulco_luz'].every((id) => igual(ctx.pecas[id].degraus, [[0.05, 0.050001]])) && ['pulso', 'marca', 'halo'].every((id) => ctx.pecas[id].degraus.length === 0) &&
    ctx.pecas.sulco_escuro.material === 'sombra' && ctx.pecas.marca_xray.material === 'brilho_frente' && perto(ctx.pecas.pulso.disparo_s, acertoS + 0.029167, 1e-12) && ctx.luzes.clarao.alcance === 3 && ctx.faiscas.faiscas.quantidade === 8 && ctx.alvo_m === 2);
  confere('a caixa do catálogo bate com a caixa escrita aqui a partir do .cs, nas 4 malhas (1e-9 m)', ['lanca', 'pulso', 'sulco_escuro', 'halo'].every((id) => {
    const e = { lanca: cxLanca(1.2, 0.42), pulso: cxAnel(0.26, 0.09, 64), sulco_escuro: cxRisco(1.25, 0.34), halo: cxEsfera(0.15) }[id];
    return pertoV(ctx.pecas[id].caixa[0], e.aabb[0], 1e-9) && pertoV(ctx.pecas[id].caixa[1], e.aabb[1], 1e-9);
  }));

  // ---- caso 1: igual (o jogo pelas contas daqui × a composição)
  const mao0 = fabricaAMao(), r0 = roda(mao0);
  confere('IGUAL: nas duas comparações (C2 e C3) nenhuma métrica fora e nenhum erro objetivo', nasDuas(r0, (c) => c.contagem.fora === 0 && c.contagem.erros_objetivos === 0 && c.achados.length === 0),
    JSON.stringify([r0.C2, r0.C3].flatMap((c) => c.registros.filter((r) => r.estado === 'fora').map((r) => [r.metrica, r.id, r.valor, r.evidencia?.quadro]))).slice(0, 600));
  confere('IGUAL: os lados têm os nomes certos (C2: composto no Godot × feito à mão; C3: bancada × feito à mão)', igual(r0.C2.lados, ['composto no Godot', 'feito à mão no Godot']) && igual(r0.C3.lados, ['bancada', 'feito à mão no Godot']));
  confere('IGUAL: nas 9 peças, visível, origem, escala, alfa efetivo, cor, revelar e caixa da malha saem "dentro" (as curvas da composição dão o que o Tick do jogo dá, quadro a quadro); a orientação, em 8 (a do halo é a lacuna L11)',
    nasDuas(r0, (c) => PECAS.filter((id) => id !== 'halo').every((id) => reg(c, 'a_mao.peca_giro', id)?.estado === 'dentro')) &&
    nasDuas(r0, (c) => PECAS.every((id) => ['a_mao.peca_visivel', 'a_mao.peca_origem', 'a_mao.peca_escala', 'a_mao.peca_alfa', 'a_mao.peca_cor', 'a_mao.peca_revelar', 'a_mao.peca_malha'].every((k) => reg(c, k, id)?.estado === 'dentro'))));
  confere('IGUAL: a maior diferença de alfa efetivo fica abaixo de 1e-7 (2e-6 no pulso, que nasce em 0,029167 s na composição e em 0,0291667 s no jogo) e a de cor abaixo de 0,0025 (o arredondamento do "#rrggbb")',
    nasDuas(r0, (c) => PECAS.every((id) => reg(c, 'a_mao.peca_alfa', id).valor < (id.startsWith('pulso') ? 2e-6 : 1e-7) && reg(c, 'a_mao.peca_cor', id).valor < 0.0025 && reg(c, 'a_mao.peca_cor', id).valor > 0)),
    JSON.stringify(PECAS.map((id) => [id, reg(r0.C3, 'a_mao.peca_alfa', id).valor, reg(r0.C3, 'a_mao.peca_cor', id).valor])));
  confere('IGUAL: a luz (aceso, energia, alcance, ponto, cor) e as faíscas (quantidade, vida, direção, abertura, velocidade, gravidade) saem "dentro"',
    nasDuas(r0, (c) => ['a_mao.luz_aceso', 'a_mao.luz_energia', 'a_mao.luz_alcance', 'a_mao.luz_ponto', 'a_mao.luz_cor'].every((k) => reg(c, k, 'clarao')?.estado === 'dentro') &&
      ['a_mao.faiscas_quantidade', 'a_mao.faiscas_vida', 'a_mao.faiscas_direcao', 'a_mao.faiscas_abertura', 'a_mao.faiscas_velocidade', 'a_mao.faiscas_gravidade'].every((k) => reg(c, k, 'faiscas')?.estado === 'dentro')));
  confere('IGUAL: mapeamento, quadros, sha, condições e nós no fim saem "dentro"; os três primeiros são erro objetivo, os outros dois aviso técnico',
    nasDuas(r0, (c) => ['a_mao.mapeamento', 'a_mao.quadros', 'a_mao.sha'].every((k) => reg(c, k)?.estado === 'dentro' && reg(c, k).classe === 'erro objetivo') && ['a_mao.condicoes', 'a_mao.nos_no_fim'].every((k) => reg(c, k)?.estado === 'dentro' && reg(c, k).classe === 'aviso técnico')));
  const daLacuna = (c, l) => c.registros.filter((r) => (r.lacuna || '').split(', ').includes(l));
  confere('IGUAL, L1 FECHADA (F2-E5): o material das 9 peças sai "dentro" nas duas comparações (os material_parametros da composição, e os do nó do composto, são os do feito à mão a menos do float32); nenhum registro na L1',
    nasDuas(r0, (c) => PECAS.every((id) => { const r = reg(c, 'a_mao.peca_material', id); return r?.estado === 'dentro' && r.classe === 'aviso técnico' && !r.lacuna && r.valor < 1e-7; }) && daLacuna(c, 'L1').length === 0));
  confere('de onde vem o material de cada lado: na C2 do NÓ do composto (as 9 peças); na C3 dos material_parametros da composição',
    (() => { const mc = CG.materialDoLado(CG.ladoComposto(med, ctx, null)), mb = CG.materialDoLado(CG.ladoDaBancada(esp, ctx));
      return igual(mc.no, [...PECAS].sort()) && mc.catalogo.length === 0 && mc.composicao.length === 0 && igual(mb.composicao, [...PECAS].sort()) && mb.no.length === 0 && mb.catalogo.length === 0; })());
  // a composição SEM material_parametros (como a revisão 2, formato 1.3): a L1 continua lacuna, com os números da rodada real da F2-E4
  const compSem = copia(comp); compSem.trilhas.forEach((t) => { delete t.material_parametros; });
  const ctxSem = CG.contextoDaComposicao(compSem, { acerto_s: acertoS });
  const rSem = (() => { const mao = fabricaAMao(), B = CG.ladoAMao(mao), m = medidoDe(esp, { materialDe: materialSoNome });
    return { C2: CG.compararLados(CG.ladoComposto(m, ctxSem, mao.malhas_da_composicao), B, tol.a_mao, ctxSem), C3: CG.compararLados(CG.ladoDaBancada(esp, ctxSem), B, tol.a_mao, ctxSem) }; })();
  confere('SEM material_parametros na composição (formato 1.3) a L1 continua lacuna: as 9 peças saem como medida "L1", nunca como fora, e a contagem é a da rodada real da F2-E4 (95 e 21 na C2; 94 e 22 na C3)',
    nasDuas(rSem, (c) => PECAS.every((id) => { const r = reg(c, 'a_mao.peca_material', id); return r?.classe === 'medida' && r.estado === 'sem referência' && r.lacuna === 'L1' && r.gravidade === null && r.valor > 0; }) && daLacuna(c, 'L1').length === 9 && c.contagem.fora === 0) &&
    rSem.C2.contagem.dentro === 95 && rSem.C2.contagem.medidas === 21 && rSem.C3.contagem.dentro === 94 && rSem.C3.contagem.medidas === 22, JSON.stringify([rSem.C2.contagem, rSem.C3.contagem]));
  // a composição COM material_parametros e o medido do composto na forma antiga (só o nome): o lado composto cai nos padrões
  // do material, e a diferença para o feito à mão é ACHADO (o formato tem onde escrever: não é mais lacuna)
  const rVelho = roda(fabricaAMao(), tol, esp, medidoDe(esp, { materialDe: materialSoNome }));
  confere('medido do composto SEM o material do nó (forma antiga): na C2 as 9 peças caem nos padrões do material, e o que difere do feito à mão sai FORA (aviso técnico, sem lacuna: achado); a C3 não muda',
    PECAS.every((id) => { const r = reg(rVelho.C2, 'a_mao.peca_material', id); return r?.estado === 'fora' && r.classe === 'aviso técnico' && !r.lacuna; }) && rVelho.C2.achados.length === 9 && daLacuna(rVelho.C2, 'L1').length === 0 &&
    rVelho.C3.contagem.fora === 0 && igual(CG.materialDoLado(CG.ladoComposto(medidoDe(esp, { materialDe: materialSoNome }), ctx, null)).catalogo, [...PECAS].sort()), JSON.stringify(rVelho.C2.contagem));
  confere('SEM LACUNA: o nó do composto com outra borda na lança (0,6 no lugar de 0,4): a_mao.peca_material fora só na C2 (achado), e só na lança; a C3 continua dentro',
    (() => { const m = medidoDe(esp, { materialDe: (id) => (id === 'lanca' ? { ...materialDoNo(id), edge_soft: f32(0.6) } : materialDoNo(id)) }), r = roda(fabricaAMao(), tol, esp, m), x = reg(r.C2, 'a_mao.peca_material', 'lanca');
      return x?.estado === 'fora' && x.classe === 'aviso técnico' && !x.lacuna && perto(x.valor, 0.2, 1e-6) && r.C2.achados.length === 1 && reg(r.C2, 'a_mao.peca_material', 'pulso').estado === 'dentro' && r.C3.contagem.fora === 0; })());
  confere('SEM LACUNA: os três parâmetros contam, um a um: o nó do composto com outra PONTA na lança (0 no lugar de 0,9) sai fora por 0,9; com outro MIOLO na marca (0,6 no lugar de 0,8) sai fora por 0,2; as outras peças continuam dentro',
    (() => { const troca = (peca, campo, x) => roda(fabricaAMao(), tol, esp, medidoDe(esp, { materialDe: (id) => (id === peca ? { ...materialDoNo(id), [campo]: f32(x) } : materialDoNo(id)) })).C2;
      const a = troca('lanca', 'tip_boost', 0), b = troca('marca', 'core_white', 0.6), ra = reg(a, 'a_mao.peca_material', 'lanca'), rb = reg(b, 'a_mao.peca_material', 'marca');
      return ra?.estado === 'fora' && !ra.lacuna && perto(ra.valor, 0.9, 1e-6) && a.achados.length === 1 && rb?.estado === 'fora' && !rb.lacuna && perto(rb.valor, 0.2, 1e-6) && b.achados.length === 1 && reg(b, 'a_mao.peca_material', 'lanca').estado === 'dentro'; })());
  confere('parâmetro que falta de um lado (o nó do composto sem tip_boost na lança, que o feito à mão tem): conta como falta (fora), não como igual',
    (() => { const m = medidoDe(esp, { materialDe: (id) => (id === 'lanca' ? { ...materialDoNo(id), tip_boost: null } : materialDoNo(id)) }), x = reg(roda(fabricaAMao(), tol, esp, m).C2, 'a_mao.peca_material', 'lanca');
      return x?.estado === 'fora' && x.valor === null && x.evidencia?.faltou > 0; })());
  confere('SEM LACUNA: o nó do composto com OUTRO shader na marca (brilho_frente no lugar de brilho): a_mao.peca_material = 1, fora, na C2',
    (() => { const m = medidoDe(esp, { materialDe: (id) => (id === 'marca' ? { ...materialDoNo(id), shader: 'vfx_brilho_frente', nome: 'brilho_frente' } : materialDoNo(id)) }), x = reg(roda(fabricaAMao(), tol, esp, m).C2, 'a_mao.peca_material', 'marca');
      return x?.estado === 'fora' && x.valor === 1 && !x.lacuna; })());
  confere('a sombra: o nó traz edge_soft e os outros dois nulos dos dois lados: compara só a borda (dentro); a borda no padrão 0,5 no nó do composto sai fora (0,1)',
    reg(r0.C2, 'a_mao.peca_material', 'sulco_escuro').estado === 'dentro' &&
    (() => { const m = medidoDe(esp, { materialDe: (id) => (id === 'sulco_escuro' ? { ...materialDoNo(id), edge_soft: f32(0.5) } : materialDoNo(id)) }), x = reg(roda(fabricaAMao(), tol, esp, m).C2, 'a_mao.peca_material', 'sulco_escuro');
      return x?.estado === 'fora' && perto(x.valor, 0.1, 1e-6) && !x.lacuna; })());
  confere('IGUAL, lacuna L3: os vértices dos 4 anéis (192 no jogo, 384 no catálogo) saem como medida "L3"; lança e sulcos têm os mesmos vértices (dentro)',
    nasDuas(r0, (c) => ['pulso', 'pulso_xray', 'marca', 'marca_xray'].every((id) => { const r = reg(c, 'a_mao.peca_vertices', id); return r?.classe === 'medida' && r.lacuna === 'L3' && r.valor === 192; }) &&
      ['lanca', 'lanca_xray', 'sulco_escuro', 'sulco_luz'].every((id) => reg(c, 'a_mao.peca_vertices', id)?.estado === 'dentro') && daLacuna(c, 'L3').length === 4));
  confere('IGUAL: os vértices da esfera são comparados na C2 (a malha que o adaptador monta é a mesma do jogo: dentro) e ficam como medida sem lacuna na C3 (o substituto da bancada conta de outro jeito)',
    reg(r0.C2, 'a_mao.peca_vertices', 'halo')?.estado === 'dentro' && reg(r0.C3, 'a_mao.peca_vertices', 'halo')?.classe === 'medida' && !reg(r0.C3, 'a_mao.peca_vertices', 'halo').lacuna && reg(r0.C3, 'a_mao.peca_vertices', 'halo').valor === 104);
  confere('IGUAL, lacuna L9: onde o jogo guarda alfa na cor (os 3 raio-x × 0,25, o sulco escuro 0,55, o sulco de luz e o halo 0,8) o fade cru difere e sai como medida "L9"; lança, pulso e marca saem dentro',
    nasDuas(r0, (c) => ['lanca_xray', 'pulso_xray', 'marca_xray', 'sulco_escuro', 'sulco_luz', 'halo'].every((id) => { const r = reg(c, 'a_mao.peca_fade_cru', id); return r?.classe === 'medida' && r.lacuna === 'L9'; }) &&
      ['lanca', 'pulso', 'marca'].every((id) => reg(c, 'a_mao.peca_fade_cru', id)?.estado === 'dentro') && daLacuna(c, 'L9').length === 6));
  confere('IGUAL, lacuna L5: o amortecimento (4 a 6) e a malha das faíscas, que a rajada não tem, saem numa medida sem referência "L5", com os valores na evidência',
    nasDuas(r0, (c) => { const r = reg(c, 'a_mao.faiscas_sem_par', 'faiscas'); return r?.classe === 'medida' && r.lacuna === 'L5' && igual(r.evidencia['feito à mão no Godot'].amortecimento, [4, 6]); }));
  // ---- os três ajustes da rodada real no Godot (2026-12-11)
  confere('RODADA REAL, lacuna L11: o halo nos eixos do mundo (90 graus dos eixos do herói) sai como medida "L11" na orientação, na C2 e na C3, nos 12 quadros; origem, escala e o resto do halo continuam dentro',
    nasDuas(r0, (c) => { const r = reg(c, 'a_mao.peca_giro', 'halo'); return r?.classe === 'medida' && r.estado === 'sem referência' && r.lacuna === 'L11' && perto(r.valor, 90, 1e-4) && /12 quadro/.test(r.texto) &&
      reg(c, 'a_mao.peca_origem', 'halo').estado === 'dentro' && reg(c, 'a_mao.peca_escala', 'halo').estado === 'dentro' && daLacuna(c, 'L11').length === 1; }));
  confere('L11 não é "qualquer orientação fora": o halo nos eixos do HERÓI sai dentro; a 45 graus da raiz do efeito, fora; sem efeito.colunas no medido, fora; a MARCA (anel) e a LANÇA nos eixos do mundo, fora (a regra é só da esfera)',
    nasDuas(roda(fabricaAMao({ haloNosEixosDoHeroi: true })), (c) => reg(c, 'a_mao.peca_giro', 'halo').estado === 'dentro' && daLacuna(c, 'L11').length === 0) &&
    fora(muda((m) => { const p = quadroDe(m, 10).pecas.halo, s = Math.hypot(...p.colunas[0]), k = Math.SQRT1_2 * s; p.colunas = [[k, 0, -k], [0, s, 0], [k, 0, k]]; }), 'a_mao.peca_giro', 'halo', 10) &&
    fora(muda((m) => { delete m.efeito; }), 'a_mao.peca_giro', 'halo', 8) &&
    fora(muda((m) => { for (const q of m.quadros) { const p = q.pecas.marca; if (p.visivel) p.colunas = naRaiz(Math.hypot(...p.colunas[0])); } }), 'a_mao.peca_giro', 'marca', 8) &&
    // a lança está nos eixos do herói na composição, como o halo: nos eixos do mundo no feito à mão, só não é L11 por não ser esfera
    (() => { const r = muda((m) => { for (const q of m.quadros) { const p = q.pecas.lanca; if (p.visivel) p.colunas = naRaiz(Math.hypot(...p.colunas[0])); } }); return fora(r, 'a_mao.peca_giro', 'lanca', 8) && nasDuas(r, (c) => daLacuna(c, 'L11').length === 1 && perto(reg(c, 'a_mao.peca_giro', 'lanca').valor, 90, 1e-4)); })());
  // revisão independente (M1): a L11 confere os DOIS lados. O halo do lado da composição fora dos eixos do herói não é a lacuna.
  const giraHalo = (colunasDe) => { const e = copia(esp), m = copia(med); for (const d of [e, m]) for (const q of d.quadros) { const p = q.pecas.halo; if (p.visivel) p.colunas = colunasDe(Math.hypot(...p.colunas[0])); } return roda(mao0, tol, e, m); };
  const c45 = Math.SQRT1_2;
  confere('L11 confere os dois lados: o halo da COMPOSIÇÃO (composto e bancada) girado 45 graus em volta de Y sai FORA na orientação, na C2 e na C3 (45 graus até o feito à mão), e não como L11',
    (() => { const r = giraHalo((s) => [[c45 * s, 0, -c45 * s], [0, s, 0], [c45 * s, 0, c45 * s]]); return fora(r, 'a_mao.peca_giro', 'halo') && nasDuas(r, (c) => daLacuna(c, 'L11').length === 0 && [45, 135].some((g) => perto(reg(c, 'a_mao.peca_giro', 'halo').valor, g, 1e-4))); })());
  confere('L11 confere os dois lados: o halo da composição girado 90 graus em volta de X (outro eixo) sai FORA, e não como L11',
    (() => { const r = giraHalo((s) => [[s, 0, 0], [0, 0, s], [0, -s, 0]]); return fora(r, 'a_mao.peca_giro', 'halo') && nasDuas(r, (c) => daLacuna(c, 'L11').length === 0 && reg(c, 'a_mao.peca_giro', 'halo').valor > 89); })());
  confere('L11, o caso real: a evidência traz os dois giros da regra (o do feito à mão até a raiz do efeito e o do lado da composição até os eixos do herói), os dois perto de 0',
    nasDuas(r0, (c) => { const e = reg(c, 'a_mao.peca_giro', 'halo').evidencia; return e.giro_do_feito_a_mao_ate_a_raiz_do_efeito < 1e-3 && e.giro_do_lado_da_composicao_ate_os_eixos_do_heroi < 1e-3; }));
  // revisão independente (B1): a L3 é a dos 32 segmentos do jogo contra os 64 do catálogo, e só essa
  confere('L3 é só 32 fatias contra 64: um anel do feito à mão com 48 fatias (288 vértices), com a mesma caixa, sai FORA; a evidência do caso real traz 6 vértices por fatia, 64 fatias no lado da composição e 32 no feito à mão',
    CG.FATIAS_DO_ANEL_NO_JOGO === 32 && cs(WS, 138, 'Vfx.Ring(0.26f, 0.09f, 32)') && cs(WS, 153, 'Vfx.Ring(0.22f, 0.06f, 32)') &&
    (() => { const r = muda((m) => { for (const q of m.quadros) if (q.pecas.marca.visivel) q.pecas.marca.malha.vertices = 48 * 6; }); return fora(r, 'a_mao.peca_vertices', 'marca') && nasDuas(r, (c) => reg(c, 'a_mao.peca_vertices', 'marca').valor === 96 && reg(c, 'a_mao.peca_malha', 'marca').estado === 'dentro' && daLacuna(c, 'L3').length === 3); })() &&
    nasDuas(r0, (c) => ['pulso', 'pulso_xray', 'marca', 'marca_xray'].every((id) => { const e = reg(c, 'a_mao.peca_vertices', id).evidencia; return e.vertices_por_fatia === 6 && e.fatias_no_lado_da_composicao === 64 && e.fatias_no_feito_a_mao === 32; })));
  confere('RODADA REAL, vértices na C3: os 4 anéis (192 no jogo, 384 no catálogo) saem como medida "L3" também contra a bancada, com a caixa do Godot (espessura 0,00001 m) nos dois arquivos',
    ['pulso', 'pulso_xray', 'marca', 'marca_xray'].every((id) => { const r = reg(r0.C3, 'a_mao.peca_vertices', id); return r?.classe === 'medida' && r.lacuna === 'L3' && r.valor === 192 && r.evidencia['feito à mão no Godot'] === 192; }) &&
    quadroDe(mao0, 9).pecas.marca.malha.aabb[1][1] === ESPESSURA_PLANA && mao0.malhas_da_composicao.marca.aabb[1][1] === ESPESSURA_PLANA);
  confere('RODADA REAL, caixa da malha na C3: o Godot dá 0,00001 m de espessura à caixa de malha plana e a do catálogo tem 0; a bancada compara com a espessura do Godot nesse eixo, e as 6 peças planas saem dentro de 0,000001 m (lança e esfera não mudam)',
    CG.ESPESSURA_DA_CAIXA_PLANA_NO_GODOT_M === ESPESSURA_PLANA && ctx.pecas.marca.caixa[1][1] === 0 && igual(CG.caixaComoNoGodot([[0, 0, -1], [2, 0, 2]]), [[0, 0, -1], [2, ESPESSURA_PLANA, 2]]) && igual(CG.caixaComoNoGodot(ctx.pecas.lanca.caixa), ctx.pecas.lanca.caixa) &&
    ['pulso', 'pulso_xray', 'marca', 'marca_xray', 'sulco_escuro', 'sulco_luz', 'lanca', 'lanca_xray', 'halo'].every((id) => { const r = reg(r0.C3, 'a_mao.peca_malha', id); return r.estado === 'dentro' && r.valor < 1e-6 && r.tolerancia === 1e-6; }) &&
    reg(r0.C3, 'a_mao.peca_malha', 'marca').evidencia.bancada[1][1] === ESPESSURA_PLANA);
  confere('a espessura não é folga: malha plana do feito à mão com espessura 0, ou com 1 mm, sai fora na C3 (e os vértices do anel, sem a mesma caixa, deixam de ser L3)',
    [0, 0.001].every((e) => { const r = muda((m) => { for (const q of m.quadros) for (const id of ['marca', 'sulco_luz']) if (q.pecas[id].visivel) q.pecas[id].malha.aabb[1][1] = e; }).C3;
      return ['marca', 'sulco_luz'].every((id) => reg(r, 'a_mao.peca_malha', id).estado === 'fora') && reg(r, 'a_mao.peca_vertices', 'marca').estado === 'fora' && reg(r, 'a_mao.peca_malha', 'pulso').estado === 'dentro'; }));
  confere('a C2 não afrouxou: as duas caixas vêm do Godot e têm de bater em 0,000001 m; a malha do adaptador com espessura 0 contra a do jogo com 0,00001 sai fora na C2 (e dentro na C3, que não usa a malha do adaptador)',
    (() => { const r = muda((m) => { m.malhas_da_composicao.sulco_escuro.aabb[1][1] = 0; }); const x = reg(r.C2, 'a_mao.peca_malha', 'sulco_escuro');
      return x.estado === 'fora' && perto(x.valor, ESPESSURA_PLANA, 1e-12) && x.tolerancia === 1e-6 && reg(r.C3, 'a_mao.peca_malha', 'sulco_escuro').estado === 'dentro' && reg(r0.C2, 'a_mao.peca_malha', 'sulco_escuro').valor < 1e-7; })());
  confere('sem malhas_da_composicao no medido, a C2 usa a caixa do catálogo (com a espessura do Godot) e continua sem fora',
    (() => { const m = fabricaAMao(); delete m.malhas_da_composicao; const c = roda(m).C2; return c.contagem.fora === 0 && reg(c, 'a_mao.peca_malha', 'marca').estado === 'dentro' && reg(c, 'a_mao.peca_vertices', 'marca').lacuna === 'L3'; })());
  confere('IGUAL, lacuna L2: com a tolerância de 5 mm o raio-x da lança sai dentro (o filho anda no máximo 0,05 × 0,08 = 4 mm), e o valor medido é esse',
    nasDuas(r0, (c) => { const r = reg(c, 'a_mao.peca_origem', 'lanca_xray'); return r.estado === 'dentro' && r.valor > 0.003 && r.valor <= 0.004 + 1e-6; }) && nasDuas(r0, (c) => reg(c, 'a_mao.peca_origem', 'lanca').valor < 1e-6));
  confere('IGUAL: a contagem não soma lacuna como "dentro" nem como "fora" (104 dentro e 12 medidas sem referência na C2; 103 e 13 na C3: os números da rodada real da F2-E4, com as 9 da L1 passando a "dentro") e não há nota agregada',
    r0.C2.contagem.medidas === 12 && r0.C3.contagem.medidas === 13 && r0.C2.contagem.dentro === 104 && r0.C3.contagem.dentro === 103 && nasDuas(r0, (c) => /Sem nota agregada\.$/.test(c.texto_contagem) && !('nota' in c) && !('pontuacao' in c)), JSON.stringify([r0.C2.contagem, r0.C3.contagem]));

  // ---- caso 2: fora explicado por lacuna
  const maoCurta = fabricaAMao({ raioX: 1.1 }), r2 = roda(maoCurta);
  confere('LACUNA L2 (malha): o raio-x da lança com 1,1 m no jogo (a composição diz 1,2) sai como medida "L2" na caixa da malha, sem achado; a lança continua dentro',
    nasDuas(r2, (c) => { const r = reg(c, 'a_mao.peca_malha', 'lanca_xray'); return r.classe === 'medida' && r.estado === 'sem referência' && r.lacuna === 'L2' && perto(r.valor, 0.1, 1e-6) && reg(c, 'a_mao.peca_malha', 'lanca').estado === 'dentro' && c.contagem.fora === 0 && c.achados.length === 0; }));
  const tolFina = copia(tol); tolFina.a_mao.tolerancias.peca_origem.valor = 0.001;
  const r2b = roda(mao0, tolFina);
  confere('LACUNA L2 (origem): com a tolerância de 1 mm, o deslocamento do raio-x da lança (até 4 mm, ao longo dela, proporcional à escala do pai) sai como medida "L2"; as outras 8 peças continuam dentro',
    nasDuas(r2b, (c) => { const r = reg(c, 'a_mao.peca_origem', 'lanca_xray'); return r.classe === 'medida' && r.lacuna === 'L2' && r.valor > 0.003 && PECAS.filter((id) => id !== 'lanca_xray').every((id) => reg(c, 'a_mao.peca_origem', id).estado === 'dentro') && c.contagem.fora === 0; }));
  // L8: um quadro que cai DENTRO do degrau (0,05 a 0,050001 s depois do acerto): a bancada dá um valor no meio da rampa, o jogo dá 2
  const noDegrau = (dentroDoDegrau) => {
    const e = copia(esp), m = fabricaAMao(), q = e.quadros.find((x) => x.k === 9);
    if (dentroDoDegrau) q.s = acertoS + 0.0500005;
    for (const id of ['lanca', 'lanca_xray', 'sulco_escuro', 'sulco_luz']) { q.pecas[id].revelar = 1.5; quadroDe(m, 9).pecas[id].revelar = 2; }
    return CG.compararLados(CG.ladoDaBancada(e, ctx), CG.ladoAMao(m), tol.a_mao, ctx);
  };
  const r8 = noDegrau(true), r8f = noDegrau(false);
  confere('LACUNA L8: a diferença de revelar no quadro que cai dentro do degrau da curva sai como medida "L8" nas 4 peças que têm o degrau',
    ['lanca', 'lanca_xray', 'sulco_escuro', 'sulco_luz'].every((id) => { const r = reg(r8, 'a_mao.peca_revelar', id); return r.classe === 'medida' && r.lacuna === 'L8' && perto(r.valor, 0.5, 1e-9) && r.evidencia.quadro === 9; }));
  confere('SEM LACUNA: a mesma diferença de revelar num quadro FORA do degrau (0,044 s) é aviso técnico fora (a L8 não explica qualquer fora de revelar)',
    ['lanca', 'lanca_xray', 'sulco_escuro', 'sulco_luz'].every((id) => { const r = reg(r8f, 'a_mao.peca_revelar', id); return r.estado === 'fora' && r.classe === 'aviso técnico' && !r.lacuna; }) && r8f.achados.length === 4);

  // ---- caso 3: fora sem lacuna (aviso técnico, com número de achado)
  const r3 = muda((m) => { quadroDe(m, 10).pecas.lanca.origem[2] += 0.02; });
  confere('SEM LACUNA: a lança 2 cm fora num quadro: a_mao.peca_origem fora, aviso técnico, com o quadro; vira o achado A1 (único) e nada é erro objetivo',
    fora(r3, 'a_mao.peca_origem', 'lanca', 10) && nasDuas(r3, (c) => c.achados.length === 1 && c.achados[0].numero === 1 && perto(c.achados[0].valor, 0.02, 1e-6) && c.contagem.fora === 1 && c.contagem.erros_objetivos === 0));
  confere('SEM LACUNA: o raio-x da lança 2 cm para o LADO, com tolerância de 1 mm: a L2 não explica (ela só explica o deslocamento ao longo da lança); fora, com a conta dos quadros que a L2 explicou (9: dos 12 visíveis, 1 é este e 2 ainda estão a menos de 1 mm)',
    (() => { const r = muda((m) => { quadroDe(m, 12).pecas.lanca_xray.origem[2] += 0.02; }, tolFina); return fora(r, 'a_mao.peca_origem', 'lanca_xray', 12) && nasDuas(r, (c) => reg(c, 'a_mao.peca_origem', 'lanca_xray').evidencia.quadros_explicados_por_lacuna === 9); })());
  confere('SEM LACUNA: o raio-x da lança com 1,0 m (não é 0,1 acima nem abaixo de 1,2) e a LANÇA com 1,1 m (a L2 é só do raio-x): caixa da malha fora',
    fora(roda(fabricaAMao({ raioX: 1.0 })), 'a_mao.peca_malha', 'lanca_xray') && fora(muda((m) => { for (const q of m.quadros) if (q.pecas.lanca.visivel) q.pecas.lanca.malha = cxLanca(1.1, 0.42); }), 'a_mao.peca_malha', 'lanca'));
  confere('SEM LACUNA: anel com 100 vértices (não são os de 32 fatias), ou anel de outro tamanho com 32 fatias (a L3 pede a mesma caixa): vértices fora',
    fora(muda((m) => { for (const q of m.quadros) if (q.pecas.marca.visivel) q.pecas.marca.malha.vertices = 100; }), 'a_mao.peca_vertices', 'marca') &&
    (() => { const r = muda((m) => { for (const q of m.quadros) if (q.pecas.pulso.visivel) q.pecas.pulso.malha = noGodot(cxAnel(0.3, 0.09, 32)); }); return fora(r, 'a_mao.peca_vertices', 'pulso') && fora(r, 'a_mao.peca_malha', 'pulso'); })() &&
    fora(muda((m) => { for (const q of m.quadros) if (q.pecas.sulco_luz.visivel) q.pecas.sulco_luz.malha.vertices = 48; }), 'a_mao.peca_vertices', 'sulco_luz'));
  confere('SEM LACUNA: material de OUTRO tipo (a marca com o shader da sombra; o raio-x sem ser "por cima"): fora (a L1 só explica parâmetro, não o tipo)',
    fora(muda((m) => { for (const q of m.quadros) if (q.pecas.marca.visivel) q.pecas.marca.material.shader = 'res://Shaders/vfx_sombra.gdshader'; }), 'a_mao.peca_material', 'marca') &&
    fora(muda((m) => { for (const q of m.quadros) if (q.pecas.lanca_xray.visivel) q.pecas.lanca_xray.material.shader = 'vfx_brilho'; }), 'a_mao.peca_material', 'lanca_xray'));
  confere('o shader pode vir como caminho, com ou sem "vfx_": "res://Shaders/vfx_brilho_frente.gdshader", "vfx_brilho_frente" e "brilho_frente" são o mesmo tipo',
    ['res://Shaders/vfx_brilho_frente.gdshader', 'vfx_brilho_frente', 'brilho_frente'].every((s) => CG.tipoDoShader(s) === 'brilho_frente') && CG.tipoDoShader('vfx_sombra') === 'sombra' && CG.tipoDoShader(null) === null);
  confere('SEM LACUNA: o halo com alfa 0,5 na cor (o alfa efetivo muda): alfa efetivo fora E fade cru fora (a L9 só explica quando o produto é igual)',
    (() => { const r = muda((m) => { const p = quadroDe(m, 9).pecas.halo; p.tint[3] = 0.5; p.alfa_efetivo = 0.5 * p.fade; }); return fora(r, 'a_mao.peca_alfa', 'halo', 9) && fora(r, 'a_mao.peca_fade_cru', 'halo', 9); })());
  confere('alfa efetivo: sem o campo alfa_efetivo vale tint.a × fade; a sombra sem tint de instância usa a cor do material',
    (() => { const m = fabricaAMao(); for (const q of m.quadros) for (const p of Object.values(q.pecas)) { delete p.alfa_efetivo; } for (const q of m.quadros) if (q.pecas.sulco_escuro.visivel) delete q.pecas.sulco_escuro.tint; const r = roda(m); return nasDuas(r, (c) => c.contagem.fora === 0 && reg(c, 'a_mao.peca_alfa', 'sulco_escuro').estado === 'dentro' && reg(c, 'a_mao.peca_cor', 'sulco_escuro').estado === 'dentro'); })());
  confere('alfa efetivo do lado composto = alfa do tint × opacidade: o medido composto com o alfa 0,5 no tint e o dobro na opacidade dá o mesmo alfa efetivo (dentro); só com o alfa 0,5 no tint, a metade (fora)',
    (() => { const m1 = copia(med), m2 = copia(med); for (const m of [m1, m2]) for (const q of m.quadros) { const p = q.pecas.sulco_luz; if (p.visivel) { p.tint[3] = 0.5; if (m === m1) p.opacidade *= 2; } }
      const a = roda(mao0, tol, esp, m1).C2, b = roda(mao0, tol, esp, m2).C2, x = reg(b, 'a_mao.peca_alfa', 'sulco_luz');
      return reg(a, 'a_mao.peca_alfa', 'sulco_luz').estado === 'dentro' && x.estado === 'fora' && perto(x.valor, 0.4, 1e-6) && x.evidencia.quadro === 8; })());
  confere('SEM LACUNA: o pulso visível um quadro antes de nascer: a_mao.peca_visivel fora, AVISO TÉCNICO (não erro objetivo), com o quadro',
    fora(muda((m) => { quadroDe(m, 8).pecas.pulso = copia(quadroDe(m, 9).pecas.pulso); }), 'a_mao.peca_visivel', 'pulso', 8));
  confere('SEM LACUNA: cor 0,01 fora num canal, giro de 1 grau, escala 1% maior: cada uma fora na sua métrica',
    fora(muda((m) => { quadroDe(m, 9).pecas.marca.tint[1] += 0.01; }), 'a_mao.peca_cor', 'marca', 9) &&
    fora(muda((m) => { const p = quadroDe(m, 9).pecas.lanca, a = Math.PI / 180, s = Math.hypot(...p.colunas[0]); p.colunas = [[s * Math.cos(a), s * Math.sin(a), 0], [-s * Math.sin(a), s * Math.cos(a), 0], [0, 0, s]]; }), 'a_mao.peca_giro', 'lanca', 9) &&
    fora(muda((m) => { const p = quadroDe(m, 11).pecas.halo; p.colunas = p.colunas.map((c) => c.map((x) => x * 1.01)); }), 'a_mao.peca_escala', 'halo', 11));
  confere('SEM LACUNA, luz: energia 0,1 a mais, alcance 4, apagada num quadro em que devia estar acesa: fora, aviso técnico',
    fora(muda((m) => { quadroDe(m, 9).claroes.clarao.energia += 0.1; }), 'a_mao.luz_energia', 'clarao', 9) && fora(muda((m) => { for (const q of m.quadros) q.claroes.clarao.alcance = 4; }), 'a_mao.luz_alcance', 'clarao') &&
    fora(muda((m) => { Object.assign(quadroDe(m, 9).claroes.clarao, { aceso: false, energia: 0 }); }), 'a_mao.luz_aceso', 'clarao', 9));
  confere('luz com energia 0 que continua "acesa" no nó (depois de 0,2 s o jogo guarda a luz apagada até o efeito morrer): não é diferença (acesa = aceso e energia > 0)',
    nasDuas(muda((m) => { for (const q of m.quadros) if (q.efeito_vivo) q.claroes.clarao.aceso = true; }), (c) => reg(c, 'a_mao.luz_aceso', 'clarao').estado === 'dentro' && c.contagem.fora === 0));
  confere('SEM LACUNA, faíscas: 6 em vez de 8, direção 1 grau fora, gravidade 4: cada uma fora; a gravidade como vetor do Godot [0; −5; 0] vale 5 para baixo (dentro)',
    fora(muda((m) => { m.faiscas.quantidade = 6; }), 'a_mao.faiscas_quantidade', 'faiscas') &&
    fora(muda((m) => { const a = Math.PI / 180, [x, y] = m.faiscas.direcao; m.faiscas.direcao = [x * Math.cos(a) - y * Math.sin(a), x * Math.sin(a) + y * Math.cos(a), 0]; }), 'a_mao.faiscas_direcao', 'faiscas') &&
    fora(muda((m) => { m.faiscas.gravidade = 4; }), 'a_mao.faiscas_gravidade', 'faiscas') && nasDuas(muda((m) => { m.faiscas.gravidade = [0, -5, 0]; }), (c) => reg(c, 'a_mao.faiscas_gravidade', 'faiscas').estado === 'dentro'));
  confere('SEM LACUNA: gráficos no Médio, alvo a 3 m ou velocidade 1,5 no medido: a_mao.condicoes fora (aviso técnico); 2 nós no fim: a_mao.nos_no_fim fora (aviso técnico)',
    ['qualidade', 'alcance_m', 'velocidade_do_golpe'].every((k) => nasDuas(muda((m) => { m[k] = { qualidade: 'Medio', alcance_m: 3, velocidade_do_golpe: 1.5 }[k]; }), (c) => { const x = reg(c, 'a_mao.condicoes'); return x.estado === 'fora' && x.classe === 'aviso técnico' && x.valor === 1; })) &&
    nasDuas(muda((m) => { m.nos_de_efeito_no_fim = 2; }), (c) => { const x = reg(c, 'a_mao.nos_no_fim'); return x.estado === 'fora' && x.classe === 'aviso técnico' && x.valor === 2; }));
  confere('campo que falta no feito à mão (a origem de uma peça visível): conta como fora ("faltou"), não some',
    nasDuas(muda((m) => { delete quadroDe(m, 9).pecas.marca.origem; }), (c) => { const x = reg(c, 'a_mao.peca_origem', 'marca'); return x.estado === 'fora' && x.evidencia.faltou === 1 && x.evidencia.quadro === 9; }));

  // ---- caso 4: os três erros objetivos (mapeamento, quadro faltando, sha diferente)
  const objetivo = (r, metrica) => nasDuas(r, (c) => { const x = reg(c, metrica); return x?.estado === 'fora' && x.classe === 'erro objetivo' && x.gravidade === 2 && c.contagem.erros_objetivos >= 1; });
  const rMapa = roda({ formato: 'godot-medido-a-mao', versao: 1, ok: false, erro: 'mapeamento', posicoes: [{ posicao: 0, esperado: 'lanca', achou: 'MeshInstance3D sem filho Xray' }], composicao_sha256: esp.composicao_sha256 });
  confere('MAPEAMENTO ERRADO (ok: false, erro "mapeamento", posicoes): a_mao.mapeamento fora, ERRO OBJETIVO, com o que o ajudante achou; nenhuma medida de peça é inventada',
    objetivo(rMapa, 'a_mao.mapeamento') && nasDuas(rMapa, (c) => reg(c, 'a_mao.mapeamento').evidencia.erro === 'mapeamento' && reg(c, 'a_mao.mapeamento').evidencia.posicoes?.[0]?.esperado === 'lanca' && !c.registros.some((r) => /a_mao\.(peca|luz|faiscas)/.test(r.metrica)) && c.contagem.erros_objetivos === 1));
  confere('MAPEAMENTO: uma peça da composição que não existe no feito à mão, uma peça a mais no feito à mão, ou a falta das faíscas: a_mao.mapeamento fora, erro objetivo, com o id',
    (() => { const a = muda((m) => { for (const q of m.quadros) delete q.pecas.marca_xray; }), b = muda((m) => { for (const q of m.quadros) q.pecas.fantasma = { visivel: false }; }), c = muda((m) => { delete m.faiscas; });
      return objetivo(a, 'a_mao.mapeamento') && nasDuas(a, (x) => reg(x, 'a_mao.mapeamento').valor === 1 && reg(x, 'a_mao.mapeamento').evidencia.errados[0].id === 'marca_xray') &&
        objetivo(b, 'a_mao.mapeamento') && nasDuas(b, (x) => reg(x, 'a_mao.mapeamento').evidencia.errados[0].id === 'fantasma') && objetivo(c, 'a_mao.mapeamento'); })());
  confere('QUADRO FALTANDO: o feito à mão sem o quadro 12: a_mao.quadros fora, erro objetivo, com a lista', (() => { const r = muda((m) => { m.quadros = m.quadros.filter((q) => q.k !== 12); }); return objetivo(r, 'a_mao.quadros') && nasDuas(r, (c) => igual(reg(c, 'a_mao.quadros').evidencia.quadros_faltando, [12]) && reg(c, 'a_mao.quadros').valor === 1); })());
  confere('SHA DIFERENTE: o feito à mão medido com outro arquivo de composição: a_mao.sha fora, erro objetivo', objetivo(muda((m) => { m.composicao_sha256 = 'f'.repeat(64); }), 'a_mao.sha') && objetivo(muda((m) => { delete m.composicao_sha256; }), 'a_mao.sha'));
  const todos = [r0, r2, r2b, r3, rMapa, muda((m) => { m.qualidade = 'Baixo'; m.nos_de_efeito_no_fim = 3; quadroDe(m, 9).pecas.halo.visivel = false; })].flatMap((r) => [r.C2, r.C3]).flatMap((c) => c.registros);
  confere('em todas as rodadas de cima, só mapeamento, quadros e sha têm a classe "erro objetivo"; lacuna é sempre "medida"; nenhum registro tem nota ou pontuação',
    todos.every((r) => (r.classe === 'erro objetivo') === CG.ERROS_OBJETIVOS_A_MAO.includes(r.metrica)) && todos.filter((r) => r.lacuna).every((r) => r.classe === 'medida' && r.estado === 'sem referência' && r.gravidade === null) &&
    igual([...CG.ERROS_OBJETIVOS_A_MAO].sort(), ['a_mao.mapeamento', 'a_mao.quadros', 'a_mao.sha']) && todos.every((r) => !('nota' in r) && !('pontuacao' in r)));
  confere('as regras das lacunas estão escritas por grandeza e por peça: cada uma tem lacuna, métrica, peças, o texto da regra e a condição; as lacunas vão de L1 a L12; L4, L6, L7, L10 e L12 dizem por que não têm número',
    igual(Object.keys(CG.LACUNAS), ['L1', 'L2', 'L3', 'L4', 'L5', 'L6', 'L7', 'L8', 'L9', 'L10', 'L11', 'L12']) && CG.REGRAS_DE_LACUNA.every((r) => r.lacuna in CG.LACUNAS && r.metrica in CG.METRICAS_A_MAO && typeof r.pecas === 'string' && typeof r.regra === 'string' && typeof r.vale === 'function') &&
    igual([...new Set(CG.REGRAS_DE_LACUNA.map((r) => r.lacuna))], ['L1', 'L2', 'L3', 'L8', 'L9', 'L11']) && Object.entries(CG.LACUNAS).every(([id, l]) => (l.medida === null) === (id in CG.LACUNA_SEM_NUMERO)) && igual(Object.keys(CG.LACUNA_SEM_NUMERO), ['L4', 'L6', 'L7', 'L10', 'L12']) &&
    /material_parametros/.test(CG.LACUNAS.L1.o_que) && /1,45 m/.test(CG.LACUNAS.L6.o_que) && /não para o raio-x da lança \(L2\)/.test(CG.LACUNAS.L6.o_que) && /Fora de 2,0 m o raio-x da lança/.test(CG.LACUNAS.L2.o_que) && /outro nível/.test(CG.LACUNAS.L12.o_que));
  confere('medido_a_mao.json de outro formato, de outra versão ou sem "ok": recusado com o motivo; com ok: false é aceito (vira o erro de mapeamento)',
    /formato/.test(CG.confereMedidoAMao({ formato: 'godot-medido', versao: 1, ok: true, quadros: [] }) || '') && /versão/.test(CG.confereMedidoAMao({ formato: 'godot-medido-a-mao', versao: 2, ok: true, quadros: [] }) || '') &&
    /"ok"/.test(CG.confereMedidoAMao({ formato: 'godot-medido-a-mao', versao: 1 }) || '') && /quadros/.test(CG.confereMedidoAMao({ formato: 'godot-medido-a-mao', versao: 1, ok: true }) || '') &&
    CG.confereMedidoAMao({ formato: 'godot-medido-a-mao', versao: 1, ok: false, erro: 'mapeamento' }) === null && CG.confereMedidoAMao(mao0) === null);

  // ==== G. o comando comparar-a-mao ==========================================================================================
  const grava = (f, d) => writeFileSync(path.join(pastaG, f), JSON.stringify(d, null, 1) + '\n');
  grava('medido.json', med);
  grava('medido_a_mao.json', mao0);
  const rg = cli('comparar-a-mao', pastaG, '--json');
  const cmp = rg.status === 0 ? JSON.parse(rg.stdout) : null;
  confere('comparar-a-mao <pasta> --json: sai 0 e grava comparacao_a_mao.json e comparacao_a_mao.md', rg.status === 0 && existsSync(path.join(pastaG, 'comparacao_a_mao.json')) && existsSync(path.join(pastaG, 'comparacao_a_mao.md')), (rg.stderr || '').trim().split('\n').pop());
  if (cmp) {
    const noDisco = JSON.parse(readFileSync(path.join(pastaG, 'comparacao_a_mao.json'), 'utf8')), md = readFileSync(path.join(pastaG, 'comparacao_a_mao.md'), 'utf8');
    confere('o arquivo traz C1, C2 e C3, cada uma com os lados, a contagem e os registros; C2 e C3 são as mesmas da conta direta; C1 é a comparação de sempre (nenhuma fora)',
      noDisco.formato === 'bancada-comparacao-a-mao' && noDisco.versao === 1 && ['C1', 'C2', 'C3'].every((n) => Array.isArray(noDisco[n].registros) && noDisco[n].contagem && noDisco[n].lados.length === 2) &&
      igual(noDisco.C2.registros, copia(r0.C2.registros)) && igual(noDisco.C3.registros, copia(r0.C3.registros)) && noDisco.C1.contagem.fora === 0 && noDisco.C1.registros.some((r) => r.metrica === 'godot.peca_origem') && igual(noDisco.C1.lados, ['bancada', 'composto no Godot']));
    confere('sem nota agregada: no arquivo não há contagem nem nota fora de C1, C2 e C3 (cada comparação tem a sua), e o texto diz isso',
      !('contagem' in noDisco) && !('texto_contagem' in noDisco) && !('nota' in noDisco) && !('pontuacao' in noDisco) && /Sem nota agregada/.test(md) && !/nota final|pontuação/i.test(md));
    confere('as lacunas L1 a L12 vão listadas com o que cada comparação registrou (L1: 0 e 0, fechada; L3: 4 e 4; L9: 6 e 6; L5: 1 e 1; L11: 1 e 1; L2 e L8: 0) e as sem número dizem por quê',
      igual(noDisco.lacunas.map((l) => l.id), Object.keys(CG.LACUNAS)) && igual(noDisco.lacunas.map((l) => [l.registros.C2, l.registros.C3]), [[0, 0], [0, 0], [4, 4], [0, 0], [1, 1], [0, 0], [0, 0], [0, 0], [6, 6], [0, 0], [1, 1], [0, 0]]) &&
      noDisco.lacunas.filter((l) => l.medida === null).every((l) => typeof l.sem_numero === 'string') && noDisco.lacunas.find((l) => l.id === 'L2').regras.length === 2);
    confere('o texto tem as três seções (C1, C2, C3), de onde veio o material de cada lado (C2: do nó; C3: da composição), a tabela das lacunas e o que nenhuma das três prova (a chave do jogo, a L12 e o alcance menor que 1,45 m, e as fotos do feito à mão, sem faíscas e sem rastro)',
      ['## C1: bancada × composto no Godot', '## C2: composto no Godot × feito à mão no Godot', '## C3: bancada × feito à mão no Godot', '## Lacunas do formato (contrato da F2-E4, seção 3; F2-E5, seção 3)', '## O que nenhuma das três prova', 'Nenhum fora sem lacuna.', 'Material do lado composto (C2): 9 peça(s) com o nó que o adaptador montou no Godot', 'Material do lado da bancada (C3): 9 peça(s) com os material_parametros da composição'].every((t) => md.includes(t)) &&
      noDisco.nao_prova.length === 7 && !noDisco.nao_prova.some((t) => /MATERIAL_DO_CATALOGO/.test(t)) && igual(noDisco.material_do_lado_composto.no, [...PECAS].sort()) && noDisco.material_do_lado_composto.catalogo.length === 0 &&
      noDisco.nao_prova.some((t) => /MU_HABILIDADE_COMPOSTA/.test(t) && md.includes(t)) && noDisco.nao_prova.some((t) => /L12/.test(t) && /1,45 m/.test(t) && md.includes(t)) && noDisco.nao_prova.some((t) => /sem faíscas/.test(t) && /sem rastro/.test(t) && md.includes(t)));
    confere('o arquivo diz de onde veio a caixa da malha do lado composto (a malha que o adaptador monta, quando o medido feito à mão a traz)', /adaptador/.test(noDisco.caixa_da_malha_do_lado_composto));
  }
  const maoRuim = fabricaAMao(); quadroDe(maoRuim, 10).pecas.lanca.origem[2] += 0.02;
  grava('medido_a_mao.json', maoRuim);
  const rg2 = cli('comparar-a-mao', pastaG);
  confere('comparar-a-mao com um fora sem lacuna: sai 0 (fora é informação) e o texto lista o achado A1 com o número, o quadro e a tolerância',
    rg2.status === 0 && /\[fora\] aviso técnico · Origem da peça · lanca/.test(rg2.stdout) && /Achados \(fora sem lacuna que o explique\): A1 Origem da peça · lanca = 0,020000 m \(tolerância 0,005000, quadro 10\)/.test(readFileSync(path.join(pastaG, 'comparacao_a_mao.md'), 'utf8')), rg2.stdout.slice(0, 300));
  grava('medido_a_mao.json', { formato: 'godot-medido-a-mao', versao: 1, ok: false, erro: 'mapeamento', posicoes: [] });
  const rg3 = cli('comparar-a-mao', pastaG, '--json');
  confere('comparar-a-mao com o mapeamento errado: sai 0, C2 e C3 com 2 erros objetivos cada (o mapeamento e o sha, que não veio), sem nenhuma medida de peça; C1 intacta', rg3.status === 0 && (() => { const d = JSON.parse(rg3.stdout); return d.C2.contagem.erros_objetivos === 2 && d.C3.contagem.erros_objetivos === 2 && d.C1.contagem.fora === 0 && !d.C2.registros.some((r) => /a_mao\.(peca|luz|faiscas|quadros)/.test(r.metrica)); })(), rg3.stdout.slice(0, 200));
  rmSync(path.join(pastaG, 'medido_a_mao.json'));
  const rg4 = cli('comparar-a-mao', pastaG);
  confere('comparar-a-mao sem o medido_a_mao.json, ou sem pasta: sai 1 com o motivo', rg4.status === 1 && /medido_a_mao\.json/.test(rg4.stderr + rg4.stdout) && cli('comparar-a-mao').status === 1);
  // a composição gravada tem de ser a do pedido: uma cópia com um byte a mais, noutra pasta, é recusada
  const pastaC = path.join(tmp, 'outra');
  K8.py('K.PASTA.mkdir(parents=True, exist_ok=True)\nprint("null")', {}, { pasta: pastaC });
  writeFileSync(path.join(pastaC, NOME + '.json'), readFileSync(ARQ, 'utf8') + '\n');
  grava('medido_a_mao.json', mao0);
  confere('comparar-a-mao com a composição gravada diferente da do esperado (sha256): recusa com o motivo, sem gravar comparação pela metade',
    /não é a do esperado/.test(lanca(() => compararAMao(pastaG, { pasta: pastaC })) || '') && lanca(() => compararAMao(pastaG)) === null);
  if (process.env.BANCADA_F2E4_GUARDAR) cpSync(pastaG, path.resolve(process.env.BANCADA_F2E4_GUARDAR), { recursive: true });   // o caso "igual", para olhar

  // ==== H. as tolerâncias ===================================================================================================
  const TA = tol.a_mao.tolerancias;
  confere('tolerancias_godot.json: as 34 de antes continuam (C1 não muda) e o bloco "a_mao" tem uma por métrica das comparações com o feito à mão',
    Object.keys(tol.tolerancias).length === 34 && CG.confereTolerancias(tol) === null && CG.confereToleranciasAMao(tol) === null && igual(Object.keys(TA).sort(), Object.values(CG.METRICAS_A_MAO).map((m) => m[0]).sort()));
  confere('bloco "a_mao": todas "proposta", com motivo; erro objetivo só em mapeamento, quadros e sha; o resto aviso técnico',
    Object.entries(TA).every(([k, t]) => t.origem === 'proposta' && typeof t.motivo === 'string' && t.motivo.length > 10 && t.classe === (['mapeamento', 'quadros', 'sha'].includes(k) ? 'erro objetivo' : 'aviso técnico')));
  confere('os valores do contrato (seção 5): origem 5 mm, giro 0,5 grau, escala 1e-4, alfa efetivo 1e-5, cor 0,0025, revelar 1e-5, caixa da malha 1e-6 m, energia 1e-5; visível, aceso e alcance iguais (0)',
    TA.peca_origem.valor === 0.005 && TA.peca_giro.valor === 0.5 && TA.peca_escala.valor === 1e-4 && TA.peca_alfa.valor === 1e-5 && TA.peca_cor.valor === 0.0025 && TA.peca_revelar.valor === 1e-5 && TA.peca_malha.valor === 1e-6 &&
    TA.luz_energia.valor === 1e-5 && TA.peca_visivel.valor === 0 && TA.luz_aceso.valor === 0 && TA.luz_alcance.valor === 0);
  confere('tolerâncias sem o bloco "a_mao", com classe trocada ou com origem que não é "proposta": recusadas com o motivo',
    /falta o bloco/.test(CG.confereToleranciasAMao({ ...tol, a_mao: undefined }) || '') && /classe/.test(CG.confereToleranciasAMao((() => { const t = copia(tol); t.a_mao.tolerancias.peca_origem.classe = 'erro objetivo'; return t; })()) || '') &&
    /proposta/.test(CG.confereToleranciasAMao((() => { const t = copia(tol); t.a_mao.tolerancias.peca_giro.origem = 'regra'; return t; })()) || '') && /sem motivo/.test(CG.confereToleranciasAMao((() => { const t = copia(tol); delete t.a_mao.tolerancias.sha.motivo; return t; })()) || ''));

  // ==== a composição da prova não tem caminho de máquina nem nome de conta ==================================================
  const proibido = new RegExp(['[A-Za-z]:' + '\\\\', '[A-Za-z]:' + '/', 'Us' + 'ers', '/t' + 'mp/', 'App' + 'Data'].join('|'));
  confere('a composição gravada e o bloco das tolerâncias não trazem caminho de máquina (e a varredura acusa um caminho de teste)',
    !proibido.test(readFileSync(ARQ, 'utf8')) && !proibido.test(JSON.stringify(tol.a_mao)) && proibido.test('D:' + '\\pasta') && proibido.test('/t' + 'mp/x'));
} finally {
  rmSync(tmp, { recursive: true, force: true });
}

const depois = PASTAS.map(foto);
confere('as pastas de composições (a da bancada e a do jogo) ficaram como estavam: este teste só grava em pasta temporária', igual(antes, depois));
console.log(`\n${oks} conferência(s) OK, ${falhas} falha(s).`);
process.exit(falhas ? 1 : 0);
