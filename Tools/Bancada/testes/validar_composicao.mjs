// Confere a COMPOSIÇÃO DE EFEITOS da Bancada (rodada 5): formato, ida e volta, regra do jogo, âncoras, rastro e
// diagnóstico, com as mesmas contas que a página usa (pagina/composicao.js, ancoras.js, rastro.js) contra conta à parte.
//
//   node Tools/Bancada/testes/validar_composicao.mjs
//
// 1. a composição de exemplo (composicoes/AttackDual_903_903.json) valida, com os valores escritos aqui: as duas fitas
//    "proposta" (o campo no_jogo_hoje gravado diz false, de antes do rastro do ataque normal; o estado de hoje é calculado), o acerto 0,32 "regra";
// 2. ida e volta do formato (texto -> objeto -> texto), também com valores manuais;
// 3. a regra: TrailWindow, WeaponTrail.Follow (keep, from, força), SkillTrailColor e StartSkillTrail lidos dos .cs do
//    cliente (só leitura), ImpactFraction do servidor; um golpe Skill… sai com o rastro da direita "regra";
// 4. em vários instantes do AttackDual (903 + 903) as pontas da fita batem com as âncoras calculadas à parte
//    (caixa da malha da arma, pegada, mão), e o resultado não depende da ordem (determinístico);
// 5. testes/casos_composicao.json: a página e o servidor (testes/validar_composicao.py) dão o veredito escrito em
//    todos os casos; o desconhecido é conservado e os dois normalizam igual;
// 6. o diagnóstico acha a janela invertida, o acerto fora, a âncora que não resolve e o rastro que sobra;
// 7. (rodada 6) alvo e rajada: a distância do alvo e os valores da rajada lidos dos .cs; posições das partículas contra
//    conta à parte; mesma semente = mesmo resultado; ponto de contato contra busca à parte; arquivo v1.0 abre; arrastar
//    o acerto leva as rajadas; diagnóstico do alvo e das rajadas.
// 8. (correções da rodada 6) ida e volta no tempo no MESMO contexto; propriedades das partículas que não dependem do
//    sorteio copiado (cone, faixas de velocidade e tamanho, todas no ponto no disparo, queda ½·g·t²); contato só na parte
//    que corta; alvo desligado; teto do desenho; valor desconhecido conservado e não desenhado; tempo de saída do corpo.
// Grava Tools/Bancada/saida/validacao_composicao.txt. Sai com código 1 se algo falhar.

import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { Glb } from '../pagina/glb.js';
import { prepararHeroi, verticesDaArma, quadrosDo } from '../pagina/contas.js';
import { montar } from '../pagina/montagem.js';
import * as C from '../pagina/composicao.js';
import * as A from '../pagina/ancoras.js';
import * as Rt from '../pagina/rastro.js';
import * as Rj from '../pagina/rajada.js';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const raiz = path.resolve(aqui, '..', '..', '..');
const modelos = path.join(raiz, 'Client', 'Assets', 'Models');
const buf = (f) => { const b = readFileSync(f); return b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength); };
const linhas = [];
let falhou = 0;
const confere = (nome, ok, det = '') => { if (!ok) falhou++; linhas.push(`  ${ok ? 'ok    ' : 'FALHOU'} ${nome}${det ? ' — ' + det : ''}`); };

const indice = {
  aparencia: JSON.parse(readFileSync(path.join(modelos, 'Armas', 'aparencia.json'), 'utf8')),
  pegadas: JSON.parse(readFileSync(path.join(modelos, 'hero_knight.pegadas.json'), 'utf8')),
  itens: { 1: { slot: 'WeaponRight' }, 901: { slot: 'WeaponRight' }, 902: { slot: 'WeaponRight' }, 903: { slot: 'WeaponRight' }, 904: { slot: 'WeaponRight' } },
  duas_maos: [904, 25, 26, 27], mao_esquerda_armas: [1, 901, 902, 903], impacto: { padrao: 0.32 },
};
const h = prepararHeroi(buf(path.join(modelos, 'hero_knight.glb')));
const m = montar(indice, 903, 903);
const res = m.direita.modelo;
const vertsArma = verticesDaArma(new Glb(buf(path.join(modelos, res.replace('res://Assets/Models/', '')))));
const armas = A.armasDaMontagem(indice, m, h, { [res]: A.eixoDaLamina(vertsArma) }, A.eixoDoArquivo(h));
const regra = C.regraDe(indice, m, { nome: 'Attack', clipe: 'AttackDual' }, { direita: 903, esquerda: 903 }, { direita: !!armas.direita, esquerda: !!armas.esquerda }, false);
const { duracao } = quadrosDo(h, 'AttackDual');
regra.toques = Rj.toques(Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armas), C.composicaoPadrao(regra));
const padrao = C.composicaoPadrao(regra);

// ---- 1. o exemplo gravado --------------------------------------------------------------------------------------------
linhas.push('== 1. composição de exemplo');
const txtEx = readFileSync(path.join(raiz, 'Tools', 'Bancada', 'composicoes', 'AttackDual_903_903.json'), 'utf8');
const ex = C.deTexto(txtEx);
confere('composicoes/AttackDual_903_903.json valida', ex.erros.length === 0, ex.erros.join('; '));
// valores escritos aqui (conferidos contra os .cs na parte 3), não a própria função que gerou o exemplo
const exc = ex.composicao;
const TR = (lado) => exc?.trilhas.find((t) => t.id === `rastro_${lado}`);
const valOri = (o, valor, origem) => o && o.valor === valor && o.origem === origem;
// o campo gravado é de antes do rastro do ataque normal (2026-12-10) e NÃO foi regravado: continua false no arquivo; o que o
// jogo faz hoje é calculado (parte 3, rastroNoJogoHoje) e a diferença é informação (sev 0), sem pesar no estado técnico
confere('exemplo: nenhum valor manual; o campo no_jogo_hoje GRAVADO diz false nas duas fitas (conservado, não regravado)', exc && !txtEx.includes('"manual"') && TR('dir').no_jogo_hoje === false && TR('esq').no_jogo_hoje === false);
for (const lado of ['dir', 'esq']) {
  const t = TR(lado);
  confere(`exemplo rastro_${lado}: janela 0,12–0,50, persistência 0,14, começo 0,35 da lâmina, tudo "proposta"`,
    valOri(t?.inicio, 0.12, 'proposta') && valOri(t?.fim, 0.5, 'proposta') && valOri(t?.persistencia, 0.14, 'proposta') && valOri(C.ancora(exc, t?.de)?.fracao, 0.35, 'proposta'));
  confere(`exemplo rastro_${lado}: cor #cce6ff, opacidade 0,85, força 1,6, "proposta"`, valOri(t?.cor, '#cce6ff', 'proposta') && valOri(t?.opacidade, 0.85, 'proposta') && valOri(t?.forca, 1.6, 'proposta'));
}
confere('exemplo: acerto 0,32 "regra"', valOri(C.acerto(exc)?.em, 0.32, 'regra'));
confere('exemplo: unidades com eixos e persistência em tempo real', /\+X = frente/.test(exc?.unidades.eixos || '') && /NAO escala/.test(exc?.unidades.persistencia || ''));
const al = exc?.alvo, RJ = (lado) => exc?.trilhas.find((t) => t.id === `rajada_${lado}`);
confere('exemplo v1.1: versao_menor 1; alvo boneco ligado a 2,0 m "regra", lateral 0 "regra", altura 1,8 e raio 0,3 "proposta"', exc?.versao_menor === 1 &&
  al?.tipo === 'boneco' && al.ligado === true && valOri(al.distancia, 2, 'regra') && valOri(al.lateral, 0, 'regra') && valOri(al.altura, 1.8, 'proposta') && valOri(al.raio, 0.3, 'proposta'));
for (const [lado, nome, atraso, semente] of [['dir', 'direita', 0, 1], ['esq', 'esquerda', 0.017, 2]]) {
  const r = RJ(lado);
  confere(`exemplo rajada_${lado}: contato com a lâmina ${nome}, presa ao acerto com atraso ${atraso * 1000} ms, no_jogo_hoje false`,
    r?.no_jogo_hoje === false && r.onde.contato === nome && r.quando.evento === 'acerto' && valOri(r.quando.atraso_s, atraso, 'proposta'));
  confere(`exemplo rajada_${lado}: 18 partículas, vida 0,35 s, 2,25–4,5 m/s, gravidade 4, tamanho 0,06–0,14 m, semente ${semente}, tudo "proposta"`,
    valOri(r?.quantidade, 18, 'proposta') && valOri(r.vida, 0.35, 'proposta') && valOri(r.velocidade_min, 2.25, 'proposta') && valOri(r.velocidade_max, 4.5, 'proposta') &&
    valOri(r.gravidade, 4, 'proposta') && valOri(r.tamanho_min, 0.06, 'proposta') && valOri(r.tamanho_max, 0.14, 'proposta') && valOri(r.semente, semente, 'proposta') &&
    valOri(r.direcao, 'normal_do_alvo', 'proposta'));
}
// o exemplo gravado guarda a nota de quando foi feito ("só nos golpes Skill…": vencida, e conservada: o arquivo não se regrava
// sozinho); a padrão de agora diz o estado verdadeiro. Fora a nota dos dois rastros, as duas são iguais campo a campo.
const semNotaDoRastro = (c) => ({ ...c, trilhas: c.trilhas.map((t) => (t.bloco === 'rastro' ? { ...t, nota: '' } : t)) });
confere('a padrão gerada agora é igual ao exemplo gravado, fora a nota dos dois rastros', exc && JSON.stringify(semNotaDoRastro(exc)) === JSON.stringify(semNotaDoRastro(C.normalizar(padrao))));
confere('a nota de rastro da padrão de agora não diz mais que o jogo só liga rastro em habilidade (a do exemplo gravado dizia)',
  exc && /só nos golpes Skill/.test(TR('dir').nota) && padrao.trilhas.filter((t) => t.bloco === 'rastro').every((t) => !/só nos golpes Skill|NÃO liga rastro/.test(t.nota) && /arquivo exportado/.test(t.nota)));
confere('postura Dual, armas 903 + 903, nome no jogo Attack', padrao.postura === 'Dual' && padrao.armas.direita === 903 && padrao.armas.esquerda === 903 && padrao.nome_no_jogo === 'Attack');
confere('duas espadas: dois pontos em cada (lâmina 0,35 e ponta) e um rastro por espada',
  ['espada_dir_base', 'espada_dir_ponta', 'espada_esq_base', 'espada_esq_ponta'].every((id) => C.ancora(padrao, id)) && padrao.trilhas.filter((t) => t.bloco === 'rastro').length === 2);

// ---- 2. ida e volta -----------------------------------------------------------------------------------------------------
linhas.push('== 2. ida e volta do formato');
const ida = C.deTexto(C.paraTexto(padrao));
confere('padrão: texto -> objeto -> texto igual', ida.erros.length === 0 && C.paraTexto(ida.composicao) === C.paraTexto(padrao));
const mexida = JSON.parse(JSON.stringify(padrao));
mexida.trilhas[0].inicio = { valor: 0.2, origem: 'manual' };
mexida.trilhas[1].cor = { valor: '#ff8800', origem: 'manual' };
mexida.ancoras.push({ id: 'cabeca', tipo: 'osso', osso: 'Head', deslocamento: [0, 0.1, 0] });
mexida.nota = 'teste';
const volta = C.deTexto(C.paraTexto(mexida));
confere('com valores manuais, osso com deslocamento e nota: volta igual', volta.erros.length === 0 && JSON.stringify(volta.composicao) === JSON.stringify(C.normalizar(mexida)));
confere('a origem "manual" sobrevive à ida e volta', volta.composicao?.trilhas[0].inicio.origem === 'manual' && volta.composicao?.trilhas[1].cor.valor === '#ff8800');

// ---- 3. a regra do jogo, lida dos .cs ----------------------------------------------------------------------------------
linhas.push('== 3. regra do jogo (código do cliente, só leitura)');
const skills = readFileSync(path.join(raiz, 'Client', 'Scripts', 'Game.Skills.cs'), 'utf8');
const corpoTW = skills.slice(skills.indexOf('TrailWindow(string clip)'), skills.indexOf('};', skills.indexOf('TrailWindow(string clip)')));
const tw = {};
for (const mm of corpoTW.matchAll(/(?:"(\w+)"|(_))\s*=>\s*\(([0-9.]+)f,\s*([0-9.]+)f\)/g)) tw[mm[1] || '_'] = [+mm[3], +mm[4]];
confere('TrailWindow: a tabela da bancada é a do Game.Skills.cs', Object.keys(tw).length >= 2 && JSON.stringify(Object.fromEntries(Object.entries(tw).sort())) === JSON.stringify(Object.fromEntries(Object.entries(C.TRAIL_WINDOW).sort())), JSON.stringify(tw));
const trail = readFileSync(path.join(raiz, 'Client', 'Scripts', 'Effects', 'WeaponTrail.cs'), 'utf8');
const fol = trail.match(/Follow\([^)]*double keep = ([0-9.]+), float from = ([0-9.]+)f/);
confere('WeaponTrail.Follow: keep e from', fol && +fol[1] === C.RASTRO_JOGO.keep && +fol[2] === C.RASTRO_JOGO.from, fol ? `keep ${fol[1]}, from ${fol[2]}` : 'não achei');
const ar = readFileSync(path.join(raiz, 'Server', 'src', 'MuClassicEvolution.Server.Persistence', 'AnimationRules.cs'), 'utf8');
const imp = +(ar.match(/const double ImpactFraction\s*=\s*([0-9.]+)/) || [])[1];
confere('acerto do AttackDual = AnimationRules.ImpactFraction', C.acerto(padrao).em.valor === imp && C.acerto(padrao).em.origem === 'regra', `${imp}`);
confere('janela padrão do AttackDual = TrailWindow do nome de base (Attack → padrão 0,12–0,50)', regra.nomeDoTempo === 'Attack' &&
  padrao.trilhas.filter((t) => t.bloco === 'rastro').every((t) => t.inicio.valor === tw._[0] && t.fim.valor === tw._[1] && t.persistencia.valor === +fol[1]));
const corJogo = skills.match(/_ => new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)/);
const hex = corJogo ? '#' + [1, 2, 3].map((i) => Math.round(+corJogo[i] * 255).toString(16).padStart(2, '0')).join('') : null;
confere('cor padrão = SkillTrailColor sem estilo do Game.Skills.cs (e opacidade = o alfa dela)', hex === C.RASTRO_JOGO.cor && +corJogo[4] === C.RASTRO_JOGO.opacidade, `${hex}, ${corJogo?.[4]}`);
const forca = trail.match(/= (?:power \?\? \()?saturated \? ([0-9.]+)f : ([0-9.]+)f\)?;/); // desde o rastro do ataque normal a força pode vir de fora: `power ?? (saturated ? … : …)`
confere('força padrão = a do WeaponTrail sem "saturated"', forca && +forca[2] === C.RASTRO_JOGO.forca, forca ? `${forca[2]} (saturado ${forca[1]})` : 'não achei');
const liga = skills.match(/clip\.StartsWith\("Skill", StringComparison\.Ordinal\) && clip != "(\w+)"/);
confere('caminho das habilidades: o jogo liga rastro em "Skill…" menos a guarda (StartSkillTrail); jogoLigaRastro é só este caminho', liga && liga[1] === 'SkillDefense' && C.jogoLigaRastro('SkillSlash') && !C.jogoLigaRastro('SkillDefense') && !C.jogoLigaRastro('Attack'));
// o outro caminho (2026-12-10): o ataque normal liga rastro quando há composição exportada para o clipe real
const ligaAtaque = skills.match(/played is not \(("\w+"(?: or "\w+")*)\)/);
confere('caminho do ataque normal: StartAttackTrails só em "Attack"/"Attack2" e só com AttackTrailTable.For(clipe real)',
  ligaAtaque && JSON.stringify(ligaAtaque[1].match(/\w+/g).filter((x) => x !== 'or')) === '["Attack","Attack2"]' && /AttackTrailTable\.For\(_gear\.SourceClip\(played\)\)/.test(skills));
// o "no jogo hoje" CALCULADO, com a regra escrita aqui (a lida do código pelo servidor é conferida em validar_f2e0.mjs)
const RJ0 = { habilidade: { prefixo: 'Skill', excecao: 'SkillDefense', mao: 'direita', origem: 'teste' }, ataque_normal: { nomes: ['Attack', 'Attack2'], pasta: 'P', origem: 'teste' },
  exportados: [{ arquivo: 'AttackDual.json', clipe: 'AttackDual', rastros: ['direita', 'esquerda'] }, { arquivo: 'Attack.json', clipe: 'Attack', rastros: ['direita'] }], nao_lido: [] };
const nj = (clipe, nome, lado, r = RJ0) => C.rastroNoJogoHoje(r, { clipe, nome, lado }).liga;
confere('calculado: ataque normal com arquivo exportado liga (as duas mãos do AttackDual; só a direita do Attack); sem arquivo não liga',
  nj('AttackDual', 'Attack', 'direita') === true && nj('AttackDual', 'Attack', 'esquerda') === true && nj('Attack', 'Attack', 'direita') === true && nj('Attack', 'Attack', 'esquerda') === false &&
  nj('Attack2H', 'Attack', 'direita') === false && nj('AttackDual', 'Attack', 'direita', { ...RJ0, exportados: [] }) === false);
confere('calculado: habilidade liga só na mão direita, a guarda não; clipe que não é golpe não liga; sem a regra lida = null (não calculado)',
  nj('SkillSlash', 'SkillSlash', 'direita') === true && nj('SkillSlash', 'SkillSlash', 'esquerda') === false && nj('SkillDefense', 'SkillDefense', 'direita') === false &&
  nj('Walk', 'Walk', 'direita') === false && nj('AttackDual', 'Attack', 'direita', null) === null && nj('AttackDual', 'Attack', 'direita', { ...RJ0, ataque_normal: null }) === null);
const cnj = exc ? C.conferirNoJogoHoje(RJ0, exc) : [];
confere('exemplo gravado × calculado: campo false, calculado true nas duas fitas: divergência 1 com a nota (aviso de sev 0: informação, nunca erro nem fora); o arquivo não muda',
  cnj.length === 2 && cnj.every((x) => x.campo === false && x.calculado === true && x.valor === 1 && x.aviso?.sev === 0 && x.aviso.tipo === 'no_jogo_hoje') && JSON.stringify(exc) === JSON.stringify(C.deTexto(txtEx).composicao));
confere('sem arquivo exportado o campo false bate com o calculado: divergência 0, sem aviso; sem a regra: sem valor',
  exc && C.conferirNoJogoHoje({ ...RJ0, exportados: [] }, exc).every((x) => x.valor === 0 && x.aviso === null) && C.conferirNoJogoHoje(null, exc).every((x) => x.valor === null && x.aviso === null));
const padraoHoje = C.composicaoPadrao({ ...regra, rastroNoJogo: RJ0 });
confere('padrão com a regra lida: rastros do AttackDual no_jogo_hoje true; os valores seguem "proposta" (o jogo usa os do arquivo exportado); rajadas false',
  padraoHoje.trilhas.filter((t) => t.bloco === 'rastro').every((t) => t.no_jogo_hoje === true && t.inicio.origem === 'proposta' && t.persistencia.origem === 'proposta' && /arquivo exportado/.test(t.nota)) &&
  padraoHoje.trilhas.filter((t) => t.bloco === 'rajada').every((t) => t.no_jogo_hoje === false) && C.validar(padraoHoje).length === 0);
// um golpe que o jogo faz hoje: SkillSlash com a 903 só na direita
const m1 = montar(indice, 903, null);
const skill = C.composicaoPadrao(C.regraDe(indice, m1, { nome: 'SkillSlash', clipe: 'SkillSlash' }, { direita: 903, esquerda: null }, { direita: true, esquerda: false }, false));
const ts = skill.trilhas[0], twS = indice.aparencia.tempos?.SkillSlash?.rastro || tw.SkillSlash;
confere('SkillSlash: um rastro, no_jogo_hoje true, janela/persistência/lâmina "regra", cor e força "proposta"', skill.trilhas.filter((t) => t.bloco === 'rastro').length === 1 && ts.no_jogo_hoje === true &&
  valOri(ts.inicio, twS[0], 'regra') && valOri(ts.fim, twS[1], 'regra') && valOri(ts.persistencia, 0.14, 'regra') && valOri(C.ancora(skill, ts.de).fracao, 0.35, 'regra') &&
  ts.cor.origem === 'proposta' && ts.forca.origem === 'proposta', `${twS}`);

const game = readFileSync(path.join(raiz, 'Client', 'Scripts', 'Game.cs'), 'utf8');
const ar24 = +(game.match(/const float AttackRange = ([0-9.]+)f/) || [])[1], folga = +(game.match(/const float ChaseSlack = ([0-9.]+)f/) || [])[1];
confere('distância do alvo = AttackRange − ChaseSlack do Game.cs (onde o herói para ao chegar no monstro)', Math.abs(ar24 - folga - C.ALVO_JOGO.distancia) < 1e-9, `${ar24} − ${folga}`);
const mw = readFileSync(path.join(raiz, 'Server', 'src', 'MuClassicEvolution.Server.Host', 'MonsterWorld.cs'), 'utf8');
const melee = +(mw.match(/public const float Melee = ([0-9.]+)f/) || [])[1], escalaMundo = +(game.match(/const float WorldScale = ([0-9.]+)f/) || [])[1];
confere('o servidor aceita o golpe de mais longe (PlayerReach.Melee × WorldScale) que a distância padrão', melee * escalaMundo >= C.ALVO_JOGO.distancia, `${melee} × ${escalaMundo} = ${(melee * escalaMundo).toFixed(2)} m`);
const sfx = readFileSync(path.join(raiz, 'Client', 'Scripts', 'Effects', 'SkillEffects.cs'), 'utf8');
const slash = sfx.match(/Burst\(parent, at \+ Vector3\.Up \* 1\.1f, color, (\d+), ([0-9.]+)f\);/);
const espalha = +(sfx.match(/float spread = ([0-9.]+)f\)/) || [])[1];
const vel = sfx.match(/InitialVelocityMin = spread \* ([0-9.]+)f, InitialVelocityMax = spread \* ([0-9.]+)f/);
const grav = +(sfx.match(/Gravity = new Vector3\(0, -([0-9.]+), 0\)/) || [])[1];
const esc2 = sfx.match(/ScaleAmountMin = ([0-9.]+)f, ScaleAmountMax = ([0-9.]+)f/), raioEsf = +(sfx.match(/Mesh = new SphereMesh \{ Radius = ([0-9.]+)f, Height = [0-9.]+f, RadialSegments = 6, Rings = 3 \},\s*MaterialOverride = Glow\(color\)/) || [])[1];
const R = C.RAJADA_PADRAO, perto = (a, b) => Math.abs(a - b) < 1e-9;
confere('rajada padrão = SkillEffects.Burst do Slash: quantidade e vida', slash && +slash[1] === R.quantidade && +slash[2] === R.vida, slash ? `${slash[1]}, ${slash[2]}` : 'não achei');
confere('rajada padrão = Burst: velocidade (espalhamento × mín/máx), gravidade, tamanho (esfera × escala)', vel && perto(espalha * vel[1], R.velocidade_min) && perto(espalha * vel[2], R.velocidade_max) &&
  grav === R.gravidade && esc2 && perto(2 * raioEsf * esc2[1], R.tamanho_min) && perto(2 * raioEsf * esc2[2], R.tamanho_max), `${espalha}×${vel?.[1]}/${vel?.[2]}, g ${grav}, ${raioEsf}×2×${esc2?.[1]}/${esc2?.[2]}`);
const golpe = game.slice(game.indexOf('private async System.Threading.Tasks.Task ApplyOnlineHitAsync'), game.indexOf('private async System.Threading.Tasks.Task ApplyOnlineHitAsync') + 2500);
confere('o acerto do ataque normal no jogo não solta partícula (ApplyOnlineHitAsync sem Burst): rajada no_jogo_hoje false', golpe.length > 100 && !/Burst|Particles/.test(golpe) && padrao.trilhas.filter((t) => t.bloco === 'rajada').every((t) => t.no_jogo_hoje === false));

// ---- 4. âncoras e fita contra a conta à parte ----------------------------------------------------------------------------
linhas.push('== 4. âncoras e fita no AttackDual (903 + 903) contra conta à parte');
// caixa da malha (BladeAxis) à parte
let lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
for (let i = 0; i < vertsArma.length; i += 3) for (let k = 0; k < 3; k++) { lo[k] = Math.min(lo[k], vertsArma[i + k]); hi[k] = Math.max(hi[k], vertsArma[i + k]); }
const ex3 = hi.map((x, k) => x - lo[k]);
const eixoK = ex3[1] >= ex3[0] && ex3[1] >= ex3[2] ? 1 : ex3[0] >= ex3[2] ? 0 : 2;
const naLamina = (f) => { const c = hi.map((x, k) => (x + lo[k]) / 2); c[eixoK] = lo[eixoK] + (hi[eixoK] - lo[eixoK]) * f; return c; };
const pegada = (nome) => { const M = indice.pegadas[nome].matriz; return M.length === 4 ? M.flat() : M; };
const mulRows = (a, b) => { const o = new Array(16).fill(0); for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) for (let k = 0; k < 4; k++) o[r * 4 + c] += a[r * 4 + k] * b[k * 4 + c]; return o; };
const aplica = (M, p) => [0, 1, 2].map((r) => M[r * 4] * p[0] + M[r * 4 + 1] * p[1] + M[r * 4 + 2] * p[2] + M[r * 4 + 3]);
const aParte = (s, lado, f) => {
  const w = h.sk.fk(h.sk.sample(h.clipes.AttackDual, s));
  const mao = lado === 'direita' ? 'RightHand' : 'LeftHand';
  const peg = lado === 'direita' ? pegada(m.direita.pegada) : pegada(m.esquerdaArma.pegada);
  return aplica(mulRows(Array.from(w[h.sk.index[mao]]), peg), naLamina(f));
};
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]) * A.ESCALA * 100;    // cm do jogo
const ctx = Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armas);
let pior = 0, n = 0, piorMeio = 0;
for (const fr of [0.15, 0.25, 0.32, 0.40, 0.50, 0.55]) {
  const t = fr * duracao;
  for (const f of Rt.fitas(ctx, padrao, t)) {
    const lado = f.id === 'rastro_dir' ? 'direita' : 'esquerda';
    const ult = f.pontos[f.pontos.length - 1];
    if (!ult) continue;
    pior = Math.max(pior, dist(ult.base, aParte(ult.s, lado, C.RASTRO_JOGO.from)), dist(ult.ponta, aParte(ult.s, lado, 1)));
    const meio = f.pontos[f.pontos.length >> 1];
    piorMeio = Math.max(piorMeio, dist(meio.ponta, aParte(meio.s, lado, 1)));
    confere(`${f.id} em ${Math.round(fr * 100)}%: alfa = (1 − idade/persistência)² na amostra do meio`, Math.abs(meio.alfa - Math.max(0, 1 - (t - meio.s) / 0.14) ** 2) < 1e-12);
    n++;
  }
}
confere(`pontas da fita (no instante e numa amostra do meio) = âncoras à parte, ${n} fitas`, n >= 8 && pior < 1e-4 && piorMeio < 1e-4, `maior diferença ${pior.toExponential(1)} / ${piorMeio.toExponential(1)} cm`);
const ini = 0.12 * duracao, fim = 0.50 * duracao;
const f0 = Rt.fita(ctx, padrao, padrao.trilhas[0], ini - 0.01), fFim = Rt.fita(ctx, padrao, padrao.trilhas[0], fim + 0.14 + 0.001), fDepois = Rt.fita(ctx, padrao, padrao.trilhas[0], fim + 0.05);
confere('antes da janela não há fita; depois de fim + persistência também não', f0.pontos.length < 2 && fFim.pontos.length < 2);
confere('depois do fim da janela a fita só some (última amostra no fim da janela)', fDepois.pontos.length >= 2 && Math.abs(fDepois.pontos[fDepois.pontos.length - 1].s - fim) < 1e-12);
// determinístico: para trás, fora de ordem, com contexto novo
const ordem = [0.45, 0.2, 0.33, 0.2, 0.45].map((fr) => JSON.stringify(Rt.fitas(ctx, padrao, fr * duracao)));
const ctx2 = Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armas);
confere('a fita no instante t não depende do caminho (ida, volta, contexto novo)', ordem[1] === ordem[3] && ordem[0] === ordem[4] && JSON.stringify(Rt.fitas(ctx2, padrao, 0.33 * duracao)) === ordem[2]);
const amostras = Rt.instantes(ctx, padrao.trilhas[0], 0.3 * duracao);
confere(`passo fixo de ${(Rt.PASSO * 1000).toFixed(2)} ms entre amostras (grade k·passo)`, amostras.slice(1, -1).every((s) => Math.abs(s / Rt.PASSO - Math.round(s / Rt.PASSO)) < 1e-6));

// ---- 5. casos: aceita e recusa iguais na página e no servidor --------------------------------------------------------------
linhas.push('== 5. casos (testes/casos_composicao.json): página e servidor dão o mesmo veredito');
const casos = JSON.parse(readFileSync(path.join(aqui, 'casos_composicao.json'), 'utf8'));
const aplicaCaso = (base, trocas) => {
  let c = JSON.parse(JSON.stringify(base));
  for (const [caminho, valor] of trocas) {
    if (!caminho.length) { c = valor; continue; }
    let o = c;
    for (const k of caminho.slice(0, -1)) o = o[k];
    const k = caminho[caminho.length - 1];
    if (valor === '@apagar') delete o[k]; else o[k] = valor;
  }
  return c;
};
let bateu = 0;
for (const caso of casos.casos) {
  const c = aplicaCaso(casos.base, caso.trocas);
  let ver, extra = '';
  try { const e = C.validar(c); ver = e.length ? 'recusa' : 'aceita'; extra = e[0] || ''; } catch (err) { ver = 'QUEBROU'; extra = err.message; }
  let ok = ver === caso.veredito;
  if (ok && ver === 'aceita') {             // o desconhecido sobrevive: normalizar não perde nada
    const n = C.normalizar(c);
    ok = Object.keys(c).every((k) => k in n) && (c.trilhas || []).every((t) => n.trilhas.some((x) => JSON.stringify(x) === JSON.stringify(t)) || C.BLOCOS.includes(t.bloco)) &&
      JSON.stringify(C.normalizar(n)) === JSON.stringify(n) && C.validar(n).length === 0;
  }
  if (ok) bateu++; else confere(`${caso.veredito}: ${caso.motivo}`, false, `deu ${ver} ${extra}`);
}
confere(`página: ${bateu} de ${casos.casos.length} casos com o veredito escrito`, bateu === casos.casos.length);
const r = spawnSync('python', ['-B', path.join(aqui, 'validar_composicao.py')], { encoding: 'utf8' });
confere('servidor (testes/validar_composicao.py): os mesmos casos com o mesmo veredito', r.status === 0, (r.stdout || r.stderr || '').trim().split('\n').pop());
const comNovo = aplicaCaso(casos.base, [[['versao_menor'], C.VERSAO_MENOR + 1],     // uma versão menor que esta bancada ainda não lê
  [['trilhas', 2], { id: 'faiscas', bloco: 'particulas' }], [['autor'], 'x']]);
const av = C.avisosDoFormato(comNovo);
confere('desconhecido gera aviso (versao_menor, bloco, campo) e é conservado ao regravar', av.length === 3 && C.deTexto(C.paraTexto(comNovo)).composicao?.trilhas[2].bloco === 'particulas' && C.normalizar(comNovo).autor === 'x', av.join(' | '));
const pyNorm = spawnSync('python', ['-I', '-B', '-c', 'import json,sys; sys.path.insert(0, sys.argv[1]); import composicoes as K; print(json.dumps(K.normalizar(json.loads(sys.stdin.buffer.read().decode("utf-8")))))', path.join(raiz, 'Tools', 'Bancada')],
  { input: JSON.stringify(comNovo), encoding: 'utf8' });
confere('servidor normaliza igual à página (com desconhecidos)', pyNorm.status === 0 && JSON.stringify(JSON.parse(pyNorm.stdout)) === JSON.stringify(C.normalizar(comNovo)));
const pyM = spawnSync('python', ['-I', '-B', '-c', 'import json,sys; sys.path.insert(0, sys.argv[1]); import composicoes as K; print(json.dumps(K.normalizar(json.loads(sys.stdin.buffer.read().decode("utf-8")))))', path.join(raiz, 'Tools', 'Bancada')],
  { input: JSON.stringify(mexida), encoding: 'utf8' });
confere('servidor normaliza igual à página (valores manuais e nota)', pyM.status === 0 && JSON.stringify(JSON.parse(pyM.stdout)) === JSON.stringify(C.normalizar(mexida)));

// ---- 6. diagnóstico --------------------------------------------------------------------------------------------------------
linhas.push('== 6. diagnóstico');
const diag = (f) => { const c = JSON.parse(JSON.stringify(padrao)); f(c); return Rt.diagnosticar(Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armas), c); };
const tem = (d, tipo, sev) => d.some((x) => x.tipo === tipo && (sev === undefined || x.sev === sev));
const d0 = Rt.diagnosticar(ctx, padrao);
for (const x of d0) linhas.push(`  (padrão) sev ${x.sev}: ${x.texto}`);
confere('padrão: nenhuma âncora sem resolver nem janela errada', !tem(d0, 'ancora') && !tem(d0, 'janela_fora') && !tem(d0, 'janela_invertida') && !tem(d0, 'acerto_fora'));
confere('janela invertida -> vermelho', tem(diag((c) => { c.trilhas[0].inicio.valor = 0.6; }), 'janela_invertida', 2));
confere('janela fora do clipe -> vermelho', tem(diag((c) => { c.trilhas[0].fim.valor = 1.2; }), 'janela_fora', 2));
confere('acerto fora da janela -> amarelo', tem(diag((c) => { c.eventos[0].em.valor = 0.7; }), 'acerto_fora', 1));
confere('âncora em osso que não existe -> vermelho', tem(diag((c) => { c.ancoras.push({ id: 'x', tipo: 'osso', osso: 'Rabo' }); }), 'ancora', 2));
confere('rastro que ainda some no fim do clipe -> amarelo com a sobra', (() => { const d = diag((c) => { c.trilhas[0].fim.valor = 0.95; }).find((x) => x.tipo === 'sobra'); return d && Math.abs(d.valor - (0.95 * duracao + 0.14 - duracao)) < 1e-9; })());
confere('velocidade da ponta medida nas duas trilhas', d0.filter((x) => x.tipo === 'ponta_lenta').length === 2);
const semEsq = C.composicaoPadrao({ ...regra, temArma: { direita: true, esquerda: false } });
const armasSo = { direita: armas.direita, esquerda: null };
confere('âncora na arma da esquerda sem arma -> não resolve', tem(Rt.diagnosticar(Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armasSo), padrao), 'ancora', 2) && semEsq.trilhas.filter((t) => t.bloco === 'rastro').length === 1);

// ---- 7. alvo e rajada ---------------------------------------------------------------------------------------------------------
linhas.push('== 7. alvo e rajada (rodada 6)');
const rjD = padrao.trilhas.find((t) => t.id === 'rajada_dir'), rjE = padrao.trilhas.find((t) => t.id === 'rajada_esq');
const dD = Rj.disparo(ctx, padrao, rjD), dE = Rj.disparo(ctx, padrao, rjE);
const s0 = 0.32 * duracao;
confere('rajada_dir dispara no acerto; rajada_esq 17 ms depois', Math.abs(dD.s - s0) < 1e-12 && Math.abs(dE.s - (s0 + 0.017)) < 1e-12, `${dD.s} / ${dE.s}`);
// contato à parte: lâmina amostrada em 4001 pontos, cilindro conferido por conta própria
const cil = { x: 2, z: 0, r: 0.3, h: 1.8 };
const sdf = (q) => { const rad = Math.hypot(q[0] - cil.x, q[2] - cil.z) - cil.r, alt = Math.max(-q[1], q[1] - cil.h); return Math.min(Math.max(rad, alt), 0) + Math.hypot(Math.max(rad, 0), Math.max(alt, 0)); };
const contatoAParte = (lado, s) => {
  const a = aParte(s, lado, 0.35).map((x) => x * A.ESCALA), b = aParte(s, lado, 1).map((x) => x * A.ESCALA);   // a parte que corta: de 0,35 (WeaponTrail from) à ponta
  let best = null;
  for (let i = 0; i <= 4000; i++) { const q = a.map((x, k) => x + (b[k] - x) * (i / 4000)), d = sdf(q); if (!best || d < best.d) best = { q, d }; }
  const q = best.q, rh = Math.hypot(q[0] - cil.x, q[2] - cil.z), f = Math.min(1, cil.r / rh);
  return { d: best.d, p: [cil.x + (q[0] - cil.x) * f, Math.min(cil.h, Math.max(0, q[1])), cil.z + (q[2] - cil.z) * f] };
};
for (const [nome, d, lado] of [['rajada_dir', dD, 'direita'], ['rajada_esq', dE, 'esquerda']]) {
  const ap = contatoAParte(lado, d.s), L = Rj.lamina(ctx, lado, d.s);
  const dist2 = Math.hypot(...d.p.map((x, k) => x - ap.p[k]));
  confere(`${nome}: ponto de contato = busca à parte na parte que corta (0,35 a 1; 4001 pontos)`, dist2 < 2e-3, `${(dist2 * 1000).toFixed(2)} mm; a lâmina passa a ${ap.d.toFixed(3)} m do corpo`);
  confere(`${nome}: o ponto está na superfície do alvo`, Math.abs(sdf(d.p)) < 1e-9 && L !== null);
}
// partículas à parte: o mesmo sorteio (mulberry32) e o mesmo cone escritos aqui de novo
const mb = (seed) => { let a = seed >>> 0; return () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; };
const particulasAParte = (d, rj, t) => {
  const idade = t - d.s;
  if (idade < 0 || idade > rj.vida.valor) return [];
  const rnd = mb(rj.semente.valor), dir = d.dir, ab = (rj.abertura.valor * Math.PI) / 180;
  const ref = Math.abs(dir[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0];
  let u = [dir[1] * ref[2] - dir[2] * ref[1], dir[2] * ref[0] - dir[0] * ref[2], dir[0] * ref[1] - dir[1] * ref[0]];
  const lu = Math.hypot(...u); u = u.map((x) => x / lu);
  const w = [dir[1] * u[2] - dir[2] * u[1], dir[2] * u[0] - dir[0] * u[2], dir[0] * u[1] - dir[1] * u[0]];
  const out = [];
  for (let i = 0; i < rj.quantidade.valor; i++) {
    const c = 1 - rnd() * (1 - Math.cos(ab)), sn = Math.sqrt(1 - c * c), f = 2 * Math.PI * rnd();
    const v = rj.velocidade_min.valor + (rj.velocidade_max.valor - rj.velocidade_min.valor) * rnd(); rnd();
    const dd = [0, 1, 2].map((k) => dir[k] * c + (u[k] * Math.cos(f) + w[k] * Math.sin(f)) * sn);
    out.push([0, 1, 2].map((k) => d.p[k] + dd[k] * v * idade - (k === 1 ? 0.5 * rj.gravidade.valor * idade * idade : 0)));
  }
  return out;
};
let piorP = 0, nP = 0;
for (const [d, rj] of [[dD, rjD], [dE, rjE]]) for (const idade of [0, 0.05, 0.2, 0.34]) {
  const a = Rj.particulas(d, rj, d.s + idade), b = particulasAParte(d, rj, d.s + idade);
  if (a.length !== b.length) { piorP = Infinity; break; }
  a.forEach((q, i) => { piorP = Math.max(piorP, Math.hypot(...q.p.map((x, k) => x - b[i][k]))); nP++; });
}
confere(`posição das partículas = conta à parte (p0 + d·v·idade − ½·g·idade²), ${nP} partículas em 8 instantes`, nP === 144 && piorP < 1e-12, `maior diferença ${piorP.toExponential(1)} m`);
const cone = Rj.nascimentos(rjD, dD.dir).every((q) => (q.d[0] * dD.dir[0] + q.d[1] * dD.dir[1] + q.d[2] * dD.dir[2]) >= Math.cos((rjD.abertura.valor * Math.PI) / 180) - 1e-12);
confere('toda partícula nasce dentro do cone (abertura = meio ângulo)', cone);
const tA = dD.s + 0.1;
const outraVez = JSON.stringify(Rj.particulas(Rj.disparo(Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armas), padrao, rjD), rjD, tA));
confere('mesma semente = mesmo resultado (contexto novo)', JSON.stringify(Rj.particulas(dD, rjD, tA)) === outraVez);
// ida e volta no tempo no MESMO contexto: t1, t2, t0 e t1 de novo; em cada instante a pose, o disparo e as partículas são
// recalculados (o contexto guarda as poses amostradas), e t1 tem de dar exatamente o mesmo das duas vezes
const ctxIV = Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armas);
const naHora = (t) => { Rj.lamina(ctxIV, 'direita', t); Rj.lamina(ctxIV, 'esquerda', t); const d = Rj.disparo(ctxIV, padrao, rjD); return JSON.stringify({ d, p: Rj.particulas(d, rjD, t) }); };
const t1 = dD.s + 0.1, t2 = 0.7 * duracao, t0 = 0;
const idaVolta = [t1, t2, t0, t1].map(naHora);
confere('ida e volta no tempo no mesmo contexto (t1, t2, t0, t1): t1 igual nas duas vezes e igual ao de outro contexto', idaVolta[0] === idaVolta[3] &&
  JSON.parse(idaVolta[0]).p.length === 18 && JSON.stringify(JSON.parse(idaVolta[0]).p) === outraVez, `t1 ${t1.toFixed(3)} s, t2 ${t2.toFixed(3)} s, t0 0`);
const outra = { ...rjD, semente: { valor: 7, origem: 'manual' } };
confere('semente diferente = outras partículas', JSON.stringify(Rj.particulas(dD, outra, tA)) !== outraVez);
confere('antes do disparo e depois da vida não há partícula', Rj.particulas(dD, rjD, dD.s - 0.001).length === 0 && Rj.particulas(dD, rjD, dD.s + 0.351).length === 0);
const vivas = Rj.particulas(dD, rjD, dD.s + 0.35 - 1e-9);
confere('no fim da vida: opacidade do fim e cor do fim', vivas.length === 18 && Math.abs(vivas[0].alfa) < 1e-6 && Math.abs(vivas[0].cor[0] - 0xcc / 255) < 1e-6);
const arrastada = JSON.parse(JSON.stringify(padrao));
arrastada.eventos[0].em = { valor: 0.4, origem: 'manual' };
confere('arrastar o acerto leva as rajadas presas a ele (as duas andam 0,08 do clipe)', arrastada.trilhas.filter((t) => t.bloco === 'rajada').every((t, i) =>
  Math.abs(Rj.instante(arrastada, t, duracao) - [dD, dE][i].s - 0.08 * duracao) < 1e-12));
const caso10 = casos.casos.find((c) => c.motivo.startsWith('arquivo v1.0'));
const v10 = aplicaCaso(casos.base, caso10.trocas), lido = C.deTexto(JSON.stringify(v10));
confere('arquivo v1.0 abre: valida, sem alvo nem rajada, e continua versao_menor 0 ao regravar', lido.erros.length === 0 && !lido.composicao.alvo && C.normalizar(v10).versao_menor === 0 &&
  Rt.diagnosticar(ctx, lido.composicao).every((x) => x.tipo !== 'ancora'));
{ const c0 = performance.now(); for (let i = 0; i < 30; i++) for (const [d, rj] of [[dD, rjD], [dE, rjE]]) Rj.particulas(d, rj, dD.s + i / 100);
  linhas.push(`  (medida, não é conferência) partículas das 2 rajadas: ${((performance.now() - c0) / 30).toFixed(3)} ms por quadro nesta máquina`); }
// diagnóstico do alvo e das rajadas
const dr = (f) => { const c = JSON.parse(JSON.stringify(padrao)); f(c); return Rj.diagnosticarRajadas(Rt.contexto(h.sk, h.clipes.AttackDual, duracao, armas), c); };
const dr0 = Rj.diagnosticarRajadas(ctx, padrao);
for (const x of dr0) linhas.push(`  (padrão) sev ${x.sev}: ${x.texto}`);
const naoChega = (d, lado) => d.find((x) => x.tipo === 'lamina_nao_chega' && x.lado === lado);
confere('alvo a 2,0 m: o diagnóstico diz quanto falta para cada lâmina (comparado com a busca à parte)', ['direita', 'esquerda'].every((l) => naoChega(dr0, l) &&
  Math.abs(naoChega(dr0, l).valor - contatoAParte(l, s0).d) < 2e-3));
confere('alvo a 1,5 m e 0,4 m para a direita (onde a espada direita corta): a lâmina direita chega no acerto', !naoChega(dr((c) => { c.alvo.distancia.valor = 1.5; c.alvo.lateral.valor = 0.4; }), 'direita'));
confere('alvo a 1,0 m e 0,4 m para a direita: a lâmina entra no corpo ~200 ms antes do acerto -> amarelo', tem(dr((c) => { c.alvo.distancia.valor = 1.0; c.alvo.lateral.valor = 0.4; }), 'atravessa_antes', 1));
confere('rajada 100 ms depois do acerto -> amarelo com o atraso', (() => { const d = dr((c) => { c.trilhas[2].quando.atraso_s.valor = 0.1; }).find((x) => x.tipo === 'atraso' && x.trilha === 'rajada_dir'); return d?.sev === 1 && Math.abs(d.valor - 0.1) < 1e-12; })());
const dentro = dr((c) => { c.ancoras.push({ id: 'alvo_meio', tipo: 'alvo', ponto: 'centro' }); c.trilhas[2].onde = { ancora: 'alvo_meio' }; }).find((x) => x.tipo === 'dentro_do_alvo');
// à parte: o centro do alvo está a 0,30 m da superfície (o raio); a partícula sai quando anda 0,30 m na horizontal
confere('rajada no centro do alvo -> informativo com o tempo de saída do corpo (sem "invisível")', dentro?.sev === 0 && !/invis/i.test(dentro.texto) &&
  Math.abs(dentro.valor.dentro - 0.3) < 1e-9 && dentro.valor.presas === 0 && dentro.valor.max > 0 && dentro.valor.max < 0.35, dentro?.texto);
confere('rajada solta em 90% com vida 0,35 s -> sobra no fim do clipe, com o valor', (() => { const d = dr((c) => { c.trilhas[2].quando = { em: { valor: 0.9, origem: 'manual' } }; }).find((x) => x.tipo === 'rajada_sobra'); return d && Math.abs(d.valor - (0.9 * duracao + 0.35 - duracao)) < 1e-9; })());
confere('100 partículas -> acima do teto', tem(dr((c) => { c.trilhas[2].quantidade.valor = 100; }), 'quantidade', 1));
confere('partícula de 0,5 m -> desproporcional', tem(dr((c) => { c.trilhas[2].tamanho_max.valor = 0.5; }), 'tamanho', 1));
confere('rajada numa âncora no mundo longe -> longe da lâmina e fora do alvo', (() => { const d = dr((c) => { c.ancoras.push({ id: 'longe', tipo: 'mundo', posicao: [4, 1, 0] }); c.trilhas[2].onde = { ancora: 'longe' }; }); return tem(d, 'longe_da_lamina', 1) && tem(d, 'fora_do_alvo', 1); })());
confere('contato sem alvo -> vermelho (não dispara)', tem(dr((c) => { delete c.alvo; }), 'rajada_erro', 2));

// ---- 8. correções da rodada 6 ---------------------------------------------------------------------------------------------
linhas.push('== 8. correções da rodada 6');
const erroDe = (d, id) => d.find((x) => x.tipo === 'rajada_erro' && x.trilha === id)?.texto || '';
const desl = dr((c) => { c.alvo.ligado = false; });
confere('alvo desligado: rajada de contato não dispara, vermelho "contato pede o alvo ligado"', /pede o alvo ligado/.test(erroDe(desl, 'rajada_dir')) && /pede o alvo ligado/.test(erroDe(desl, 'rajada_esq')) &&
  !tem(desl, 'lamina_nao_chega') && Rj.disparo(ctx, { ...padrao, alvo: { ...padrao.alvo, ligado: false } }, rjD).erro === 'contato pede o alvo ligado');
const deslAnc = dr((c) => { c.alvo.ligado = false; c.trilhas[2].onde = { ancora: 'alvo_peito' }; });
confere('alvo desligado: rajada numa âncora do alvo também não dispara (vermelho)', /pede o alvo ligado/.test(erroDe(deslAnc, 'rajada_dir')));
confere('teto do desenho: soma das quantidades acima de 1024 -> amarelo', (() => {
  const d = dr((c) => { c.trilhas[2].quantidade.valor = 512; c.trilhas[3].quantidade.valor = 512; c.trilhas.push({ ...JSON.parse(JSON.stringify(c.trilhas[2])), id: 'rajada_3', quantidade: { valor: 1, origem: 'manual' } }); });
  const sem = dr((c) => { c.trilhas[2].quantidade.valor = 512; c.trilhas[3].quantidade.valor = 512; });
  return tem(d, 'teto_desenho', 1) && d.find((x) => x.tipo === 'teto_desenho').valor === 1025 && !tem(sem, 'teto_desenho') && Rj.MAX_DESENHO === 1024;
})());
// contato só na parte que corta: com "desde" 0,9 o ponto vem da ponta (busca à parte de 0,9 a 1)
{
  const c = JSON.parse(JSON.stringify(padrao)); c.trilhas[2].onde.desde = { valor: 0.9, origem: 'manual' };
  const d = Rj.disparo(ctx, c, c.trilhas[2]);
  const a = aParte(d.s, 'direita', 0.9).map((x) => x * A.ESCALA), b = aParte(d.s, 'direita', 1).map((x) => x * A.ESCALA);
  let best = null;
  for (let i = 0; i <= 4000; i++) { const q = a.map((x, k) => x + (b[k] - x) * (i / 4000)), dd = sdf(q); if (!best || dd < best.d) best = { q, d: dd }; }
  const rh = Math.hypot(best.q[0] - cil.x, best.q[2] - cil.z), f = Math.min(1, cil.r / rh);
  const ap = [cil.x + (best.q[0] - cil.x) * f, Math.min(cil.h, Math.max(0, best.q[1])), cil.z + (best.q[2] - cil.z) * f];
  const dist = Math.hypot(...d.p.map((x, k) => x - ap[k]));
  confere('contato com "desde" 0,9: ponto = busca à parte de 0,9 à ponta', dist < 2e-3 && padrao.trilhas[2].onde.desde.valor === 0.35 && padrao.trilhas[2].onde.desde.origem === 'proposta', `${(dist * 1000).toFixed(2)} mm`);
}
// valor desconhecido de lista fechada: conservado, não desenhado, com aviso
{
  const c = JSON.parse(JSON.stringify(padrao)); c.trilhas[2].direcao.valor = 'em_espiral'; c.trilhas[3].quando = { fase: 'execucao' }; c.trilhas[0].fim.origem = 'achismo';
  const av = C.avisosDoFormato(c), lido = C.deTexto(C.paraTexto(c));
  confere('direção e forma do "quando" desconhecidas: aceitas, avisadas, conservadas, não desenhadas; origem desconhecida conta como manual',
    C.validar(c).length === 0 && av.some((x) => /em_espiral/.test(x)) && av.some((x) => /forma do "quando"/.test(x)) && av.some((x) => /achismo.*manual/.test(x)) &&
    lido.composicao.trilhas[2].direcao.valor === 'em_espiral' && lido.composicao.trilhas[3].quando.fase === 'execucao' && lido.composicao.trilhas[0].fim.origem === 'achismo' &&
    !C.trilhaConhecida(c.trilhas[2]) && !C.trilhaConhecida(c.trilhas[3]) && C.trilhaConhecida(c.trilhas[0]) &&
    !Rj.diagnosticarRajadas(ctx, c).some((x) => x.trilha === 'rajada_dir' || x.trilha === 'rajada_esq') && C.contarOrigens(c).manual === 1, av.join(' | '));
  const a = JSON.parse(JSON.stringify(padrao)); a.ancoras.find((x) => x.id === 'alvo_peito').ponto = 'umbigo';
  const r = A.posicao(a.ancoras.find((x) => x.id === 'alvo_peito'), ctx.sk, Rt.poseEm(ctx, s0), ctx.armas, a.alvo);
  confere('ponto do alvo desconhecido: âncora conservada e não resolvida (erro na âncora, não no arquivo)', C.validar(a).length === 0 && r.p === null && /umbigo/.test(r.erro));
}
confere('dois acertos recusados; atraso_s explicado nas unidades (s do clipe a 1×, escala com a velocidade)', C.validar({ ...padrao, eventos: [...padrao.eventos, { id: 'acerto_2', tipo: 'acerto', em: { valor: 0.5, origem: 'manual' } }] }).length === 1 &&
  /clipe a 1x; escala com a velocidade/.test(C.UNIDADES.atraso));
// propriedades das partículas que não dependem do sorteio copiado: muitas sementes, quantidade 512
{
  const base8 = JSON.parse(JSON.stringify(rjD));
  let foraCone = 0, foraV = 0, foraT = 0, foraP = 0, foraQ = 0, n = 0;
  for (const [semente, abertura, dir] of [[1, 60, dD.dir], [99, 0, [0, 1, 0]], [12345, 180, [1, 0, 0]], [7, 15, [0, 0, -1]], [2147483647, 90, [0.6, 0.8, 0]]]) {
    const rj = { ...base8, quantidade: { valor: 512, origem: 'manual' }, semente: { valor: semente, origem: 'manual' }, abertura: { valor: abertura, origem: 'manual' },
      velocidade_min: { valor: 1, origem: 'manual' }, velocidade_max: { valor: 3, origem: 'manual' }, tamanho_min: { valor: 0.02, origem: 'manual' }, tamanho_max: { valor: 0.2, origem: 'manual' } };
    const nasc = Rj.nascimentos(rj, dir), cosAb = Math.cos((abertura * Math.PI) / 180);
    for (const q of nasc) {
      n++;
      if (q.d[0] * dir[0] + q.d[1] * dir[1] + q.d[2] * dir[2] < cosAb - 1e-9 || Math.abs(Math.hypot(...q.d) - 1) > 1e-9) foraCone++;
      if (q.v < 1 || q.v > 3) foraV++;
      if (q.tam < 0.02 || q.tam > 0.2) foraT++;
    }
    const disp = { s: 0.3, p: [1.5, 1.2, 0.1], dir };
    const t0p = Rj.particulas(disp, rj, 0.3, nasc);
    foraP += t0p.filter((q) => Math.hypot(q.p[0] - 1.5, q.p[1] - 1.2, q.p[2] - 0.1) > 1e-12).length;
  }
  confere(`propriedades em ${n} partículas (5 sementes, aberturas 0 a 180): direção unitária dentro do cone; velocidade e tamanho dentro de mín.–máx.; todas no ponto no disparo`,
    foraCone === 0 && foraV === 0 && foraT === 0 && foraP === 0 && n === 2560, `fora: cone ${foraCone}, velocidade ${foraV}, tamanho ${foraT}, ponto ${foraP}`);
  // abertura 0 e direção horizontal: a altura só cai por ½·g·t², qualquer que seja a velocidade sorteada
  const rj = { ...base8, abertura: { valor: 0, origem: 'manual' }, gravidade: { valor: 9.81, origem: 'manual' }, vida: { valor: 1, origem: 'manual' } };
  const disp = { s: 0.2, p: [1, 1.5, 0], dir: [1, 0, 0] };
  for (const idade of [0.1, 0.25, 0.5, 0.9]) for (const q of Rj.particulas(disp, rj, 0.2 + idade)) if (Math.abs(1.5 - q.p[1] - 0.5 * 9.81 * idade * idade) > 1e-12 || Math.abs(q.p[2]) > 1e-12) foraQ++;
  confere('abertura 0, direção horizontal: queda = ½·g·t² em todas as partículas (4 instantes)', foraQ === 0, `fora ${foraQ}`);
}

linhas.push(`\n${falhou ? `FALHOU: ${falhou} conferência(s)` : 'OK: todas as conferências passaram'}`);
const txt = 'Composição de efeitos (rodadas 5 e 6): bancada × conta à parte, AttackDual 903 + 903\n' + linhas.join('\n');
console.log(txt);
mkdirSync(path.join(raiz, 'Tools', 'Bancada', 'saida'), { recursive: true });
writeFileSync(path.join(raiz, 'Tools', 'Bancada', 'saida', 'validacao_composicao.txt'), txt + '\n');
process.exit(falhou ? 1 : 0);
