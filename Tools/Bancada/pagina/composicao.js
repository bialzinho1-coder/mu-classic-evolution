// Bancada de Animação: o ARQUIVO DE COMPOSIÇÃO de um golpe (formato, validação e a composição padrão).
// JavaScript puro (navegador e Node). O servidor (composicoes.py) confere as MESMAS regras antes de gravar;
// testes/casos_composicao.json é lido pelos dois testes (Node e Python) e os dois têm de dar o mesmo veredito.
//
// A composição é a fonte da verdade de tempo, posição, escala e duração de um efeito ligado a um clipe; um adaptador no
// Godot vai lê-la. A aparência final só se aprova no jogo. Formato v1 (ver LEIA.md, "Composição de efeitos"):
//   tempos        = fração do clipe (0 a 1): escalam com a velocidade do golpe, como TrailWindow e ImpactFraction
//   persistência  = segundos de tempo real, como o keep do WeaponTrail: NÃO escala com a velocidade do golpe
//   comprimentos  = metros do jogo (o modelo já na escala 1,8); eixos descritos em "unidades"
//   origem de cada valor: "regra" (o que o jogo usa HOJE neste clipe), "proposta" (regra do jogo de outro contexto ou
//   sugestão da bancada), "manual" (alguém mexeu) ou "ajuste_do_ciclo" (rodada 8: o ciclo controlado mudou, com a rodada)
//   revisao (rodada 8): número da gravação, posto pelo servidor; a anterior vai para composicoes/historico/<nome>/
// À prova de futuro: campo, bloco de trilha, tipo de âncora e tipo de evento desconhecidos são conservados ao abrir e
// ao regravar, não são desenhados e geram aviso; "versao" principal diferente é recusada; "versao_menor" maior avisa.
// v1.1 (rodada 6): o "alvo" de treinamento, as âncoras "alvo" e "mundo" e o bloco "rajada" (partículas de impacto).
// Um arquivo v1.0 continua abrindo; ao usar algo da 1.1 a versao_menor sobe para 1 (normalizar).
// Valor desconhecido numa lista fechada de um tipo conhecido (direção, ponto, lado, forma do "quando"/"onde"): não recusa
// o arquivo; o item é conservado, não é desenhado e gera aviso (precisa ser um nome simples: letras, números, _). Origem
// desconhecida: conservada e tratada como "manual". Uma única "acerto" por composição. Texto com substituto solto
// (UTF-16 quebrado) e número que não cabe num double são recusados em qualquer lugar do arquivo, inclusive nos campos
// desconhecidos.

import { impactoDe, rastroDe, nomeDoTempo, origemDoClipe } from './montagem.js';

export const FORMATO = 'bancada-composicao';
export const VERSAO = 1;
export const VERSAO_MENOR = 1;
export const UNIDADES = {
  tempo: 'fracao do clipe (0 a 1); escala com a velocidade do golpe',
  persistencia: 's de tempo real (como o keep do WeaponTrail); NAO escala com a velocidade do golpe',
  vida: 's de tempo real (a vida das particulas da rajada, como a persistencia); NAO escala com a velocidade do golpe',
  atraso: 'atraso_s da rajada: s do clipe a 1x; escala com a velocidade do golpe (vida e persistencia NAO escalam)',
  comprimento: 'm do jogo (modelo x 1,8)',
  eixos: 'espaco do modelo do heroi (.glb), mao direita como glTF e Godot: +X = frente do heroi, +Y = alto, +Z = lado direito do heroi (esquerda = Z negativo)',
};
// textos curtos e ASCII simples (contam igual no JavaScript e no Python); texto livre conta pontos de código
export const NOME_VALIDO = /^[A-Za-z0-9_-]{1,60}$/;
const ID_VALIDO = /^[A-Za-z0-9_]{1,40}$/;
const CLIPE_VALIDO = /^[A-Za-z0-9_]{1,60}$/;
const POSTURA_VALIDA = /^[A-Za-z0-9_]{0,20}$/;
const COR_VALIDA = /^#[0-9a-fA-F]{6}$/;
export const DISPOSITIVOS = /^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$/i;     // nomes que o Windows não deixa virar arquivo
export const ORIGENS = ['regra', 'proposta', 'manual', 'ajuste_do_ciclo'];   // ajuste_do_ciclo: rodada 8 (cli.mjs ciclo), com { ciclo: { revisao, rodada, correcao } } ao lado
export const BLOCOS = ['rastro', 'rajada'];  // os outros são conservados, não desenhados
export const TIPOS_ANCORA = ['osso', 'mao', 'arma', 'alvo', 'mundo'];
export const PONTOS_ALVO = ['base', 'centro', 'peito', 'cabeca'];
export const TIPOS_ALVO = ['boneco'];
export const DIRECOES = ['normal_do_alvo', 'contra_a_lamina', 'para_cima'];
export const EVENTOS = ['acerto'];
export const LADOS = ['direita', 'esquerda'];
const PONTOS_ARMA = ['base', 'ponta', 'lamina'];
export const MAIOR_INTEIRO = 9007199254740991;           // 2^53 − 1: o maior inteiro exato no JavaScript (e no double)
export const MAX = { ancoras: 16, trilhas: 8, eventos: 8, texto: 400, particulas: 512, semente: 2147483647, revisao: 1000000000 };
const CAMPOS = {
  raiz: ['formato', 'versao', 'versao_menor', 'nome', 'clipe', 'nome_no_jogo', 'postura', 'armas', 'armadura', 'unidades', 'alvo', 'ancoras', 'trilhas', 'eventos', 'nota', 'revisao'],
  alvo: ['tipo', 'ligado', 'distancia', 'lateral', 'altura', 'raio'],
  armas: ['direita', 'esquerda'],
  osso: ['id', 'tipo', 'osso', 'deslocamento'], mao: ['id', 'tipo', 'mao', 'deslocamento'], arma: ['id', 'tipo', 'arma', 'ponto', 'fracao', 'deslocamento'],
  alvo_ancora: ['id', 'tipo', 'ponto', 'deslocamento'], mundo: ['id', 'tipo', 'posicao'],
  rastro: ['id', 'bloco', 'de', 'ate', 'ligado', 'no_jogo_hoje', 'inicio', 'fim', 'persistencia', 'cor', 'opacidade', 'forca', 'nota'],
  rajada: ['id', 'bloco', 'ligado', 'no_jogo_hoje', 'quando', 'onde', 'quantidade', 'vida', 'direcao', 'abertura', 'velocidade_min', 'velocidade_max',
    'gravidade', 'tamanho_min', 'tamanho_max', 'tamanho_fim', 'cor_inicio', 'cor_fim', 'opacidade_inicio', 'opacidade_fim', 'semente', 'nota'],
  quando: ['evento', 'atraso_s', 'em'],
  onde: ['ancora', 'contato', 'desde'],
  acerto: ['id', 'tipo', 'em'],
  valor: ['valor', 'origem', 'ciclo'],
};
const VALORES_RASTRO = ['inicio', 'fim', 'persistencia', 'cor', 'opacidade', 'forca'];
export const VALORES_RAJADA = ['quantidade', 'vida', 'direcao', 'abertura', 'velocidade_min', 'velocidade_max', 'gravidade', 'tamanho_min', 'tamanho_max',
  'tamanho_fim', 'cor_inicio', 'cor_fim', 'opacidade_inicio', 'opacidade_fim', 'semente'];
const VALORES_ALVO = ['distancia', 'lateral', 'altura', 'raio'];
const camposDaAncora = (tipo) => CAMPOS[tipo === 'alvo' ? 'alvo_ancora' : tipo];

// ==== a regra do jogo (só leitura do código do cliente; testes/validar_composicao.mjs confere contra os .cs) ============
/** Game.Skills.cs TrailWindow(clip): trecho do rastro em fração do clipe, pelo nome de base do tempo. */
export const TRAIL_WINDOW = {
  SkillSpin: [0.15, 0.72], SkillDown: [0.22, 0.40], SkillThrust: [0.18, 0.40], SkillUp: [0.15, 0.45],
  SkillSlash: [0.18, 0.40], SkillRage: [0.31, 0.49], SkillDeathStab: [0.18, 0.40], SkillImpale: [0.17, 0.40],
  SkillCyclone: [0.17, 0.44], _: [0.12, 0.50],
};
/**
 * WeaponTrail.Follow: keep 0,14 s, from 0,35 da lâmina (a partir do cabo). Cor: SkillTrailColor sem estilo
 * (0,8; 0,9; 1; 0,85); força 1,6 (1,0 nos golpes de estilo, "saturated"). A bancada não sabe a cor do golpe: cor e
 * força entram como "proposta".
 */
export const RASTRO_JOGO = { keep: 0.14, from: 0.35, cor: '#cce6ff', opacidade: 0.85, forca: 1.6 };
/** Game.Skills.cs StartSkillTrail: o jogo liga o rastro só nos golpes "Skill…" (não na guarda), só na arma da mão direita. */
export const jogoLigaRastro = (nomeNoJogo) => /^Skill/.test(nomeNoJogo || '') && nomeNoJogo !== 'SkillDefense';

/**
 * O alvo de treinamento. distância: Game.cs, AttackRange 2,4 − ChaseSlack 0,4: o herói que persegue para a 2,0 m do
 * monstro (centro a centro, no chão) e bate dali; o servidor aceita até PlayerReach.Melee 35 × 0,12 = 4,2 m. lateral 0:
 * o herói vira para o alvo (FaceTowards). Altura e raio: proposta (o Skeleton Warrior do cliente tem cápsula de clique
 * 1,8 × 0,5, mais larga que o corpo; o boneco usa 0,3 de raio para o corpo).
 */
export const ALVO_JOGO = { distancia: 2.0, lateral: 0, altura: 1.8, raio: 0.3 };
/**
 * Rajada de impacto: o ataque normal do jogo hoje NÃO solta partícula no acerto (só o número de dano). Os valores vêm da
 * regra de outro contexto, SkillEffects.Burst do cliente (golpes de habilidade): 18 partículas e 0,35 s (Slash), velocidade
 * 1,5×–3× do espalhamento 1,5 (2,25–4,5 m/s), gravidade 4, esfera de 0,1 m × 0,6–1,4. Direção, abertura, curva de
 * tamanho, rampa de cor e semente são da bancada.
 */
export const RAJADA_PADRAO = {
  quantidade: 18, vida: 0.35, direcao: 'normal_do_alvo', abertura: 60, velocidade_min: 2.25, velocidade_max: 4.5, gravidade: 4,
  tamanho_min: 0.06, tamanho_max: 0.14, tamanho_fim: 1, cor_inicio: '#ffffff', cor_fim: '#cce6ff', opacidade_inicio: 1, opacidade_fim: 0,
};
const v = (valor, origem) => ({ valor, origem });
/** O alvo padrão (com a origem de cada valor). */
export const alvoPadrao = () => ({
  tipo: 'boneco', ligado: true, distancia: v(ALVO_JOGO.distancia, 'regra'), lateral: v(ALVO_JOGO.lateral, 'regra'),
  altura: v(ALVO_JOGO.altura, 'proposta'), raio: v(ALVO_JOGO.raio, 'proposta'),
});
/**
 * Uma rajada padrão (tudo proposta). onde: { contato: lado, desde? } ou { ancora: id }; atraso em s depois do acerto.
 * Contato: só a parte que corta conta, de "desde" (fração da lâmina, 0 cabo, 1 ponta) até a ponta; padrão 0,35, o mesmo
 * início do rastro do jogo (WeaponTrail.Follow from 0,35), por isso "proposta".
 */
export function rajadaPadrao(id, onde, atraso = 0, semente = 1, nota) {
  if (onde.contato && !onde.desde) onde = { ...onde, desde: v(RASTRO_JOGO.from, 'proposta') };
  const r = { id, bloco: 'rajada', ligado: true, no_jogo_hoje: false, quando: { evento: 'acerto', atraso_s: v(atraso, 'proposta') }, onde };
  for (const k of VALORES_RAJADA) if (k !== 'semente') r[k] = v(RAJADA_PADRAO[k], 'proposta');
  r.semente = v(semente, 'proposta');
  if (nota) r.nota = nota;
  return r;
}

/**
 * A regra do jogo para o clipe montado (o que composicaoPadrao recebe). c: item da lista do app ({ nome, clipe, todos });
 * m: montagem.js montar(); ids: { direita, esquerda } (ids dos itens); temArma: { direita, esquerda } (há lâmina na mão).
 */
export function regraDe(indice, m, c, ids, temArma, armadura) {
  const org = c.todos ? origemDoClipe(indice.aparencia, c.clipe) : { postura: m.postura, nome: c.nome };
  return {
    clipe: c.clipe, nome: org.nome || c.clipe, postura: org.postura || '',
    nomeDoTempo: nomeDoTempo(org.postura, org.nome || c.clipe, c.clipe),
    impacto: impactoDe(indice, org.postura, org.nome || c.clipe, c.clipe)?.fracao ?? null,
    rastroTabela: rastroDe(indice, org.postura, org.nome || c.clipe, c.clipe),
    armas: { direita: ids.direita ?? null, esquerda: ids.esquerda ?? null }, temArma, armadura,
  };
}

/**
 * A composição padrão de um clipe de golpe: proposta a partir das regras do jogo. Cada valor diz de onde veio: "regra"
 * só quando o jogo usa esse valor HOJE neste clipe (rastro da mão direita nos golpes Skill…, acerto de todo golpe);
 * "proposta" no resto (o ataque normal e a mão esquerda, onde o jogo não liga rastro; a cor e a força do golpe).
 */
export function composicaoPadrao(regra) {
  const janela = regra.rastroTabela || TRAIL_WINDOW[regra.nomeDoTempo] || TRAIL_WINDOW._;
  const ancoras = [], trilhas = [];
  const lados = [['direita', 'dir'], ['esquerda', 'esq']].filter(([l]) => regra.temArma[l]);
  const liga = jogoLigaRastro(regra.nome);
  for (const [lado, s] of lados) {
    const hoje = liga && lado === 'direita';
    ancoras.push({ id: `espada_${s}_base`, tipo: 'arma', arma: lado, ponto: 'lamina', fracao: v(RASTRO_JOGO.from, hoje ? 'regra' : 'proposta') });
    ancoras.push({ id: `espada_${s}_ponta`, tipo: 'arma', arma: lado, ponto: 'ponta' });
  }
  ancoras.push({ id: 'mao_dir', tipo: 'mao', mao: 'direita' }, { id: 'mao_esq', tipo: 'mao', mao: 'esquerda' });
  for (const [lado, s] of lados) {
    const hoje = liga && lado === 'direita', o = hoje ? 'regra' : 'proposta';
    trilhas.push({
      id: `rastro_${s}`, bloco: 'rastro', de: `espada_${s}_base`, ate: `espada_${s}_ponta`, ligado: true, no_jogo_hoje: hoje,
      inicio: v(janela[0], o), fim: v(janela[1], o), persistencia: v(RASTRO_JOGO.keep, o),
      cor: v(RASTRO_JOGO.cor, 'proposta'), opacidade: v(RASTRO_JOGO.opacidade, 'proposta'), forca: v(RASTRO_JOGO.forca, 'proposta'),
      nota: hoje
        ? 'O jogo liga este rastro hoje (StartSkillTrail, mão direita). Janela, persistência e início na lâmina são os dele; cor e força dependem do golpe e são proposta.'
        : lado === 'direita'
          ? 'O jogo hoje NÃO liga rastro neste clipe (só nos golpes Skill…). Valores propostos a partir de TrailWindow e WeaponTrail.Follow.'
          : 'O jogo hoje NÃO liga rastro na arma da mão esquerda. Mesmos valores propostos da direita.',
    });
  }
  const eventos = regra.impacto === null || regra.impacto === undefined ? [] : [{ id: 'acerto', tipo: 'acerto', em: v(regra.impacto, 'regra') }];
  ancoras.push({ id: 'alvo_peito', tipo: 'alvo', ponto: 'peito' });
  // uma rajada por lâmina, no ponto do alvo mais perto dela, presa ao acerto (UM acerto "regra" por golpe, como o jogo);
  // regra.toques (opcional, das contas: rajada.js toques) dá quanto cada lâmina chega antes ou depois do acerto
  if (eventos.length) for (const [lado, s] of lados) {
    const atraso = Math.round((regra.toques?.[lado] ?? 0) * 1000) / 1000;
    trilhas.push(rajadaPadrao(`rajada_${s}`, { contato: lado }, atraso, s === 'dir' ? 1 : 2,
      'O ataque normal do jogo hoje não solta partícula no acerto. Proposta: valores de SkillEffects.Burst; sai do ponto do alvo mais perto da parte que corta da lâmina (de 0,35 à ponta), para fora do alvo.' +
      (atraso ? ` A lâmina ${lado === 'direita' ? 'direita' : 'esquerda'} chega mais adiante (na linha herói → alvo) ${Math.round(Math.abs(atraso) * 1000)} ms ${atraso > 0 ? 'depois' : 'antes'} da direita: daí o atraso.` : '')));
  }
  return {
    formato: FORMATO, versao: VERSAO, versao_menor: VERSAO_MENOR, nome: nomePadrao(regra), clipe: regra.clipe, nome_no_jogo: regra.nome || regra.clipe,
    postura: regra.postura || '', armas: { direita: regra.armas.direita ?? null, esquerda: regra.armas.esquerda ?? null },
    armadura: !!regra.armadura, unidades: { ...UNIDADES }, alvo: alvoPadrao(), ancoras, trilhas, eventos,
  };
}
export function nomePadrao(regra) {
  const a = [regra.armas.direita, regra.armas.esquerda].filter((x) => x !== null && x !== undefined).join('_');
  return `${regra.clipe}${a ? '_' + a : ''}`.replace(/[^A-Za-z0-9_-]/g, '_').slice(0, 60);
}

// ==== validação ===========================================================================================================
const ehNum = (x) => typeof x === 'number' && Number.isFinite(x);
const ehObj = (x) => !!x && typeof x === 'object' && !Array.isArray(x);
const ehTexto = (x, re) => typeof x === 'string' && re.test(x);
export const tamanho = (s) => [...s].length;            // pontos de código (o len do Python)
const ehInteiro = (x) => ehNum(x) && Number.isInteger(x) && Math.abs(x) <= MAIOR_INTEIRO;  // 903 e 903.0 valem (o JSON não distingue)
const ehNome = (x) => ehTexto(x, ID_VALIDO);             // valor desconhecido de lista fechada: só nome simples
const SUBSTITUTO_SOLTO = /[\uD800-\uDFFF]/u;              // com /u, par certo vira um ponto de código: só o solto casa
/**
 * Todo texto e todo número do arquivo, inclusive dos campos desconhecidos (que são conservados e regravados): texto com
 * substituto solto não se grava em UTF-8; número infinito (1e400, inteiro de 400 dígitos) não volta como JSON.
 * Devolve a primeira falha (ou null). Sem recursão (o arquivo pode ser fundo).
 */
export function textoENumeros(c) {
  const pilha = [[c, 'raiz']];
  while (pilha.length) {
    const [x, onde] = pilha.pop();
    if (typeof x === 'string') { if (SUBSTITUTO_SOLTO.test(x)) return `${onde}: texto com caractere inválido (substituto UTF-16 solto)`; }
    else if (typeof x === 'number') { if (!Number.isFinite(x)) return `${onde}: número grande demais (não cabe num double)`; }
    else if (Array.isArray(x)) x.forEach((y, i) => pilha.push([y, `${onde}[${i}]`]));
    else if (x && typeof x === 'object') for (const [k, y] of Object.entries(x)) {
      if (SUBSTITUTO_SOLTO.test(k)) return `${onde}: nome de campo com caractere inválido (substituto UTF-16 solto)`;
      pilha.push([y, `${onde}.${k}`]);
    }
  }
  return null;
}
/** Confere a composição. Devolve a lista de erros (vazia = válida). Não julga se o efeito está bom: isso é o diagnóstico. */
export function validar(c) {
  const e = [];
  const ok = (cond, msg) => { if (!cond) e.push(msg); return cond; };
  if (!ok(ehObj(c), 'a composição tem de ser um objeto')) return e;
  const ruim = textoENumeros(c);
  if (ruim) e.push(ruim);
  ok(c.formato === FORMATO, `formato tem de ser "${FORMATO}"`);
  if (!ok(ehInteiro(c.versao) && c.versao === VERSAO, `versão principal ${JSON.stringify(c.versao)} não suportada: esta bancada lê a versao ${VERSAO}`)) return e;
  if ('versao_menor' in c) ok(ehInteiro(c.versao_menor) && c.versao_menor >= 0, 'versao_menor: inteiro de 0 para cima');
  ok(ehTexto(c.nome, NOME_VALIDO) && !DISPOSITIVOS.test(c.nome), 'nome: 1 a 60 letras sem acento, números, _ ou - (e não um nome reservado do Windows)');
  ok(ehTexto(c.clipe, CLIPE_VALIDO), 'clipe: 1 a 60 letras sem acento, números ou _');
  if ('nome_no_jogo' in c) ok(ehTexto(c.nome_no_jogo, CLIPE_VALIDO), 'nome_no_jogo: 1 a 60 letras sem acento, números ou _');
  ok(ehTexto(c.postura, POSTURA_VALIDA), 'postura: até 20 letras sem acento, números ou _ (vazio = de base)');
  if (ok(ehObj(c.armas), 'armas: { direita, esquerda }'))
    for (const l of ['direita', 'esquerda']) ok(c.armas[l] === null || (ehInteiro(c.armas[l]) && c.armas[l] >= 0 && c.armas[l] < 1e6), `armas.${l}: id do item ou null`);
  ok(typeof c.armadura === 'boolean', 'armadura: true ou false');
  if ('unidades' in c) ok(ehObj(c.unidades), 'unidades: objeto');
  if ('nota' in c) ok(typeof c.nota === 'string' && tamanho(c.nota) <= MAX.texto, `nota: texto até ${MAX.texto}`);
  if ('revisao' in c) ok(ehInteiro(c.revisao) && c.revisao >= 1 && c.revisao <= MAX.revisao, `revisao: inteiro de 1 a ${MAX.revisao} (o servidor numera)`);
  const valor = (o, nome, teste, msg) => {
    if (!ok(ehObj(o) && 'valor' in o, `${nome}: { valor, origem }`)) return false;
    ok(ORIGENS.includes(o.origem) || ehNome(o.origem), `${nome}.origem: "regra", "proposta", "manual" ou "ajuste_do_ciclo" (outro nome simples: tratado como "manual")`);
    return ok(teste(o.valor), `${nome}.valor: ${msg}`);
  };
  const entre = (a, b) => (x) => ehNum(x) && x >= a && x <= b;
  const fechado = (x, lista, msg) => ok(lista.includes(x) || ehNome(x), msg) && lista.includes(x);   // desconhecido: conservado
  if ('alvo' in c && ok(ehObj(c.alvo), 'alvo: objeto') && ok(typeof c.alvo.tipo === 'string', 'alvo.tipo: texto') && TIPOS_ALVO.includes(c.alvo.tipo)) {
    ok(typeof c.alvo.ligado === 'boolean', 'alvo.ligado: true ou false');
    valor(c.alvo.distancia, 'alvo.distancia', entre(0.3, 20), 'm do jogo, de 0,3 a 20');
    valor(c.alvo.lateral, 'alvo.lateral', entre(-10, 10), 'm do jogo, de -10 a 10');
    valor(c.alvo.altura, 'alvo.altura', entre(0.3, 5), 'm do jogo, de 0,3 a 5');
    valor(c.alvo.raio, 'alvo.raio', entre(0.05, 2), 'm do jogo, de 0,05 a 2');
  }
  const evIds = new Set(Array.isArray(c.eventos) ? c.eventos.filter((ev) => ehObj(ev) && typeof ev.id === 'string').map((ev) => ev.id) : []);
  const ids = new Set();
  const novoId = (id, onde) => {
    if (!ok(ehTexto(id, ID_VALIDO), `${onde}.id: letras, números ou _ (até 40)`)) return;
    const k = id.toLowerCase();
    ok(!ids.has(k), `${onde}.id repetido: ${id}`);
    ids.add(k);
  };
  const anc = new Set();
  if (ok(Array.isArray(c.ancoras) && c.ancoras.length <= MAX.ancoras, `ancoras: lista de até ${MAX.ancoras}`)) c.ancoras.forEach((a, i) => {
    const onde = `ancoras[${i}]`;
    if (!ok(ehObj(a), `${onde}: objeto`)) return;
    novoId(a.id, onde);
    if (typeof a.id === 'string') anc.add(a.id);
    if (!ok(typeof a.tipo === 'string', `${onde}.tipo: texto`) || !TIPOS_ANCORA.includes(a.tipo)) return;      // tipo desconhecido: conservado
    if ('deslocamento' in a) ok(Array.isArray(a.deslocamento) && a.deslocamento.length === 3 && a.deslocamento.every((x) => ehNum(x) && Math.abs(x) <= 5), `${onde}.deslocamento: [x, y, z] em m do jogo (até 5)`);
    if (a.tipo === 'osso') ok(ehTexto(a.osso, ID_VALIDO), `${onde}.osso: nome do osso (sem o prefixo mixamorig:)`);
    else if (a.tipo === 'mao') fechado(a.mao, LADOS, `${onde}.mao: "direita" ou "esquerda"`);
    else if (a.tipo === 'alvo') fechado(a.ponto, PONTOS_ALVO, `${onde}.ponto: "base", "centro", "peito" ou "cabeca"`);
    else if (a.tipo === 'mundo') ok(Array.isArray(a.posicao) && a.posicao.length === 3 && a.posicao.every((x) => ehNum(x) && Math.abs(x) <= 50), `${onde}.posicao: [x, y, z] em m do jogo (até 50)`);
    else {
      fechado(a.arma, LADOS, `${onde}.arma: "direita" ou "esquerda"`);
      if (fechado(a.ponto, PONTOS_ARMA, `${onde}.ponto: "base", "ponta" ou "lamina"`) && a.ponto === 'lamina')
        valor(a.fracao, `${onde}.fracao`, (x) => ehNum(x) && x >= 0 && x <= 1, 'de 0 (cabo) a 1 (ponta)');
    }
  });
  const fr = (x) => ehNum(x) && x >= -1 && x <= 2;     // fora de 0..1 passa aqui e o diagnóstico avisa
  if (ok(Array.isArray(c.trilhas) && c.trilhas.length <= MAX.trilhas, `trilhas: lista de até ${MAX.trilhas}`)) c.trilhas.forEach((t, i) => {
    const onde = `trilhas[${i}]`;
    if (!ok(ehObj(t), `${onde}: objeto`)) return;
    novoId(t.id, onde);
    if (!ok(typeof t.bloco === 'string', `${onde}.bloco: texto`) || !BLOCOS.includes(t.bloco)) return;        // bloco desconhecido: conservado
    ok(typeof t.ligado === 'boolean', `${onde}.ligado: true ou false`);
    ok(typeof t.no_jogo_hoje === 'boolean', `${onde}.no_jogo_hoje: true ou false (o jogo faz isto hoje?)`);
    if ('nota' in t) ok(typeof t.nota === 'string' && tamanho(t.nota) <= MAX.texto, `${onde}.nota: texto até ${MAX.texto}`);
    if (t.bloco === 'rajada') return validarRajada(t, onde);
    for (const k of ['de', 'ate']) ok(typeof t[k] === 'string' && anc.has(t[k]), `${onde}.${k}: âncora que não existe`);
    valor(t.inicio, `${onde}.inicio`, fr, 'fração do clipe (número)');
    valor(t.fim, `${onde}.fim`, fr, 'fração do clipe (número)');
    valor(t.persistencia, `${onde}.persistencia`, (x) => ehNum(x) && x > 0 && x <= 2, 'segundos, mais de 0 e até 2');
    valor(t.cor, `${onde}.cor`, (x) => ehTexto(x, COR_VALIDA), '"#rrggbb"');
    valor(t.opacidade, `${onde}.opacidade`, (x) => ehNum(x) && x >= 0 && x <= 1, 'de 0 a 1');
    valor(t.forca, `${onde}.forca`, (x) => ehNum(x) && x >= 0 && x <= 4, 'de 0 a 4');
  });
  function validarRajada(t, onde) {
    const q = t.quando, w = t.onde;
    // forma desconhecida (nenhuma das chaves conhecidas): conservada, não desenhada; as duas formas juntas: erro
    if (ok(ehObj(q) && !('evento' in q && 'em' in q), `${onde}.quando: { evento, atraso_s } ou { em }`)) {
      if ('evento' in q) {
        ok(typeof q.evento === 'string' && evIds.has(q.evento), `${onde}.quando.evento: evento que não existe`);
        valor(q.atraso_s, `${onde}.quando.atraso_s`, entre(-2, 2), 's do clipe a 1×, de -2 a 2');
      } else if ('em' in q) valor(q.em, `${onde}.quando.em`, fr, 'fração do clipe (número)');
    }
    if (ok(ehObj(w) && !('ancora' in w && 'contato' in w), `${onde}.onde: { ancora } ou { contato, desde? }`)) {
      if ('ancora' in w) {
        ok(typeof w.ancora === 'string' && anc.has(w.ancora), `${onde}.onde.ancora: âncora que não existe`);
        ok(!('desde' in w), `${onde}.onde.desde: só com contato`);
      } else if ('contato' in w) {
        fechado(w.contato, LADOS, `${onde}.onde.contato: "direita" ou "esquerda" (a lâmina)`);
        if ('desde' in w) valor(w.desde, `${onde}.onde.desde`, entre(0, 1), 'fração da lâmina, de 0 (cabo) a 1 (ponta)');
      }
    }
    valor(t.quantidade, `${onde}.quantidade`, (x) => ehInteiro(x) && x >= 1 && x <= MAX.particulas, `inteiro de 1 a ${MAX.particulas}`);
    valor(t.vida, `${onde}.vida`, (x) => ehNum(x) && x > 0 && x <= 5, 's, mais de 0 e até 5');
    valor(t.direcao, `${onde}.direcao`, (x) => DIRECOES.includes(x) || ehNome(x) ||
      (Array.isArray(x) && x.length === 3 && x.every((y) => ehNum(y) && Math.abs(y) <= 1) && x.some((y) => y !== 0)), `${DIRECOES.join(', ')} ou [x, y, z] (cada um de -1 a 1, não nulo)`);
    valor(t.abertura, `${onde}.abertura`, entre(0, 180), 'graus, de 0 a 180');
    const vmin = valor(t.velocidade_min, `${onde}.velocidade_min`, entre(0, 50), 'm/s, de 0 a 50');
    const vmax = valor(t.velocidade_max, `${onde}.velocidade_max`, entre(0, 50), 'm/s, de 0 a 50');
    if (vmin && vmax) ok(t.velocidade_min.valor <= t.velocidade_max.valor, `${onde}: velocidade_min maior que velocidade_max`);
    valor(t.gravidade, `${onde}.gravidade`, entre(-50, 50), 'm/s², de -50 a 50 (positivo puxa para baixo)');
    const tmin = valor(t.tamanho_min, `${onde}.tamanho_min`, (x) => ehNum(x) && x > 0 && x <= 2, 'm do jogo, mais de 0 e até 2');
    const tmax = valor(t.tamanho_max, `${onde}.tamanho_max`, (x) => ehNum(x) && x > 0 && x <= 2, 'm do jogo, mais de 0 e até 2');
    if (tmin && tmax) ok(t.tamanho_min.valor <= t.tamanho_max.valor, `${onde}: tamanho_min maior que tamanho_max`);
    valor(t.tamanho_fim, `${onde}.tamanho_fim`, entre(0, 10), 'fator no fim da vida, de 0 a 10 (1 = igual)');
    valor(t.cor_inicio, `${onde}.cor_inicio`, (x) => ehTexto(x, COR_VALIDA), '"#rrggbb"');
    valor(t.cor_fim, `${onde}.cor_fim`, (x) => ehTexto(x, COR_VALIDA), '"#rrggbb"');
    valor(t.opacidade_inicio, `${onde}.opacidade_inicio`, entre(0, 1), 'de 0 a 1');
    valor(t.opacidade_fim, `${onde}.opacidade_fim`, entre(0, 1), 'de 0 a 1');
    valor(t.semente, `${onde}.semente`, (x) => ehInteiro(x) && x >= 0 && x <= MAX.semente, `inteiro de 0 a ${MAX.semente}`);
  }
  let acertos = 0;
  if (ok(Array.isArray(c.eventos) && c.eventos.length <= MAX.eventos, `eventos: lista de até ${MAX.eventos}`)) c.eventos.forEach((ev, i) => {
    const onde = `eventos[${i}]`;
    if (!ok(ehObj(ev), `${onde}: objeto`)) return;
    novoId(ev.id, onde);
    if (!ok(typeof ev.tipo === 'string', `${onde}.tipo: texto`) || !EVENTOS.includes(ev.tipo)) return;        // tipo desconhecido: conservado
    valor(ev.em, `${onde}.em`, fr, 'fração do clipe (número)');
    if (ev.tipo === 'acerto') ok(++acertos === 1, `${onde}: só um evento "acerto" por composição (o golpe tem um acerto)`);
  });
  return e;
}

/** O que o arquivo tem e esta bancada não conhece (conservado, não desenhado): avisos de texto. */
export function avisosDoFormato(c) {
  const out = [];
  const extras = (o, conhecidos, onde) => { for (const k of Object.keys(o)) if (!conhecidos.includes(k)) out.push(`campo "${k}" desconhecido em ${onde}, conservado`); };
  if ((c.versao_menor ?? 0) > VERSAO_MENOR) out.push(`versao_menor ${c.versao_menor} é mais nova que a desta bancada (${VERSAO_MENOR}): o que ela não conhece é conservado, não desenhado`);
  extras(c, CAMPOS.raiz, 'raiz');
  extras(c.armas, CAMPOS.armas, 'armas');
  if (c.alvo) {
    if (!TIPOS_ALVO.includes(c.alvo.tipo)) out.push(`alvo de tipo "${c.alvo.tipo}" desconhecido, conservado, não desenhado`);
    else { extras(c.alvo, CAMPOS.alvo, 'alvo'); for (const k of VALORES_ALVO) extras(c.alvo[k], CAMPOS.valor, `alvo.${k}`); }
  }
  for (const a of c.ancoras) {
    if (!TIPOS_ANCORA.includes(a.tipo)) { out.push(`âncora "${a.id}" de tipo "${a.tipo}" desconhecido, conservada`); continue; }
    const dv = desconhecidoNaAncora(a);
    if (dv) out.push(`âncora "${a.id}": ${dv}; conservada, não resolvida`);
    extras(a, camposDaAncora(a.tipo), `âncora ${a.id}`);
    if (a.fracao) extras(a.fracao, CAMPOS.valor, `âncora ${a.id}.fracao`);
  }
  for (const t of c.trilhas) {
    if (!BLOCOS.includes(t.bloco)) { out.push(`bloco "${t.bloco}" desconhecido (trilha ${t.id}), conservado`); continue; }
    if (t.bloco === 'rajada') {
      const dv = desconhecidoNaTrilha(t);
      if (dv) out.push(`rajada "${t.id}": ${dv}; conservada, não desenhada`);
      extras(t, CAMPOS.rajada, `rajada ${t.id}`);
      extras(t.quando, CAMPOS.quando, `rajada ${t.id}.quando`);
      extras(t.onde, CAMPOS.onde, `rajada ${t.id}.onde`);
      for (const k of VALORES_RAJADA) extras(t[k], CAMPOS.valor, `rajada ${t.id}.${k}`);
      for (const k of ['atraso_s', 'em']) if (t.quando[k]) extras(t.quando[k], CAMPOS.valor, `rajada ${t.id}.quando.${k}`);
      if (t.onde.desde) extras(t.onde.desde, CAMPOS.valor, `rajada ${t.id}.onde.desde`);
      continue;
    }
    extras(t, CAMPOS.rastro, `trilha ${t.id}`);
    for (const k of VALORES_RASTRO) extras(t[k], CAMPOS.valor, `trilha ${t.id}.${k}`);
  }
  for (const ev of c.eventos) {
    if (!EVENTOS.includes(ev.tipo)) { out.push(`evento "${ev.id}" de tipo "${ev.tipo}" desconhecido, conservado`); continue; }
    extras(ev, CAMPOS.acerto, `evento ${ev.id}`);
    extras(ev.em, CAMPOS.valor, `evento ${ev.id}.em`);
  }
  for (const [onde, o] of valoresComOrigem(c)) if (!ORIGENS.includes(o.origem)) out.push(`origem "${o.origem}" desconhecida em ${onde}: tratada como "manual"`);
  return out;
}

/** O valor desconhecido (de lista fechada) de uma âncora de tipo conhecido, em texto, ou null. */
export function desconhecidoNaAncora(a) {
  if (a.tipo === 'mao' && !LADOS.includes(a.mao)) return `mão "${a.mao}" desconhecida`;
  if (a.tipo === 'alvo' && !PONTOS_ALVO.includes(a.ponto)) return `ponto do alvo "${a.ponto}" desconhecido`;
  if (a.tipo === 'arma' && !LADOS.includes(a.arma)) return `arma "${a.arma}" desconhecida`;
  if (a.tipo === 'arma' && !PONTOS_ARMA.includes(a.ponto)) return `ponto da arma "${a.ponto}" desconhecido`;
  return null;
}
/** O valor desconhecido de uma trilha de bloco conhecido (a rajada: direção, lado do contato, forma do quando/onde), ou null. */
export function desconhecidoNaTrilha(t) {
  if (t.bloco !== 'rajada') return null;
  const q = t.quando, w = t.onde, d = t.direcao?.valor;
  if (!('evento' in q) && !('em' in q)) return `forma do "quando" desconhecida (${Object.keys(q).join(', ') || 'vazia'})`;
  if (!('ancora' in w) && !('contato' in w)) return `forma do "onde" desconhecida (${Object.keys(w).join(', ') || 'vazia'})`;
  if ('contato' in w && !LADOS.includes(w.contato)) return `lado do contato "${w.contato}" desconhecido`;
  if (typeof d === 'string' && !DIRECOES.includes(d)) return `direção "${d}" desconhecida`;
  return null;
}
/** A trilha é desenhada por esta bancada? (bloco conhecido e nenhum valor desconhecido) */
export const trilhaConhecida = (t) => BLOCOS.includes(t.bloco) && !desconhecidoNaTrilha(t);
/** Todos os { valor, origem } das partes conhecidas: [[onde, objeto]]. */
function valoresComOrigem(c) {
  const out = [];
  const visita = (x, onde) => {
    if (Array.isArray(x)) x.forEach((y, i) => visita(y, `${onde}[${i}]`));
    else if (ehObj(x)) { if ('valor' in x && 'origem' in x) out.push([onde, x]); else for (const [k, y] of Object.entries(x)) visita(y, `${onde}.${k}`); }
  };
  if (c.alvo) visita(c.alvo, 'alvo');
  visita(c.ancoras, 'ancoras'); visita(c.trilhas, 'trilhas'); visita(c.eventos, 'eventos');
  return out;
}

/**
 * Cópia normalizada: os campos conhecidos na ordem do formato e, depois, os desconhecidos como vieram (nada se perde).
 * Itens de bloco ou tipo desconhecido vão inteiros. É o que se grava e o que a ida e volta compara.
 */
export function normalizar(c) {
  const cp = (x) => JSON.parse(JSON.stringify(x));
  const ordena = (o, campos, conserta = {}) => {
    const out = {};
    for (const k of campos) if (k in o) out[k] = k in conserta ? conserta[k](o[k]) : cp(o[k]);
    for (const k of Object.keys(o)) if (!campos.includes(k)) out[k] = cp(o[k]);
    return out;
  };
  const val = (o) => ordena(o, CAMPOS.valor);
  const int = (x) => (x === null ? null : Math.round(x));
  const out = ordena(c, CAMPOS.raiz, {
    armas: (a) => ordena(a, CAMPOS.armas, { direita: int, esquerda: int }),
    unidades: (u) => ({ ...UNIDADES, ...Object.fromEntries(Object.entries(u).filter(([k]) => !(k in UNIDADES))) }),
    alvo: (a) => (TIPOS_ALVO.includes(a.tipo) ? ordena(a, CAMPOS.alvo, Object.fromEntries(VALORES_ALVO.map((k) => [k, val]))) : cp(a)),
    ancoras: (l) => l.map((a) => (TIPOS_ANCORA.includes(a.tipo) ? ordena(a, camposDaAncora(a.tipo), { fracao: val }) : cp(a))),
    trilhas: (l) => l.map((t) => (t.bloco === 'rastro' ? ordena(t, CAMPOS.rastro, Object.fromEntries(VALORES_RASTRO.map((k) => [k, val])))
      : t.bloco === 'rajada' ? ordena(t, CAMPOS.rajada, {
        quando: (q) => ordena(q, CAMPOS.quando, { atraso_s: val, em: val }), onde: (w) => ordena(w, CAMPOS.onde, { desde: val }),
        ...Object.fromEntries(VALORES_RAJADA.map((k) => [k, (o) => (k === 'quantidade' || k === 'semente' ? { ...val(o), valor: Math.round(o.valor) } : val(o))])),
      }) : cp(t))),
    eventos: (l) => l.map((ev) => (EVENTOS.includes(ev.tipo) ? ordena(ev, CAMPOS.acerto, { em: val }) : cp(ev))),
  });
  out.unidades = out.unidades || { ...UNIDADES };
  if (!('nome_no_jogo' in out)) out.nome_no_jogo = out.clipe;
  if (usaV11(out)) out.versao_menor = Math.max(out.versao_menor ?? 0, 1);
  return ordena(out, CAMPOS.raiz);
}

/** A composição usa algo da v1.1 (alvo, âncora alvo/mundo, rajada)? Então a versao_menor gravada é pelo menos 1. */
const usaV11 = (c) => 'alvo' in c || c.ancoras.some((a) => a.tipo === 'alvo' || a.tipo === 'mundo') || c.trilhas.some((t) => t.bloco === 'rajada');
/** Texto JSON (o mesmo que o servidor grava: 1 espaço de recuo, chaves na ordem do formato). */
export const paraTexto = (c) => JSON.stringify(normalizar(c), null, 1);
/** Lê um texto JSON e confere. Devolve { composicao, erros, avisos }. */
export function deTexto(txt) {
  let c;
  try { c = JSON.parse(txt); } catch (err) { return { composicao: null, erros: ['JSON inválido: ' + err.message], avisos: [] }; }
  const erros = validar(c);
  return erros.length ? { composicao: null, erros, avisos: [] } : { composicao: normalizar(c), erros, avisos: avisosDoFormato(c) };
}
/** Quantos valores de cada origem: { regra, proposta, manual, ajuste_do_ciclo } (origem desconhecida conta como manual) */
export function contarOrigens(c) {
  const n = { regra: 0, proposta: 0, manual: 0, ajuste_do_ciclo: 0 };
  const visita = (x) => {
    if (Array.isArray(x)) x.forEach(visita);
    else if (ehObj(x)) { if ('valor' in x && 'origem' in x) n[ORIGENS.includes(x.origem) ? x.origem : 'manual']++; else Object.values(x).forEach(visita); }
  };
  visita([c.alvo || {}, c.ancoras, c.trilhas, c.eventos]);
  return n;
}

export const acerto = (c) => c?.eventos.find((e) => e.tipo === 'acerto') || null;
export const ancora = (c, id) => c?.ancoras.find((a) => a.id === id) || null;
