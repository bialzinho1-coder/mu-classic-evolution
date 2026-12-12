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
// v1.2 (F2-E1 e F2-E2; LEIA.md, "Formato 1.2"): no rastro, "saturar" e "miolo" (opcionais); na raiz, "habilidade"
// (opcional); o bloco "clarao" (a luz: quando, onde, cor, alcance e a energia numa CURVA em s de tempo real). A
// versao_menor do arquivo só passa a 2 quando ele usa uma dessas coisas: arquivo 1.0 ou 1.1 regravado continua igual.
// Formas reservadas do clarão (aceitas, conservadas no arquivo e ainda não desenhadas, com aviso): onde.seguir true,
// onde.contato e a curva com tempo "fracao_clipe".
// v1.3 (F2-E3; LEIA.md, "Formato 1.3"): o bloco "peca" (uma malha do catálogo ou a cópia da arma equipada, que orbita,
// gira, muda de escala e apaga por curvas), a âncora "heroi" (o chão sob a raiz do herói), "repetir" numa curva (laço) e o
// relógio "fracao_clipe". A versao_menor só passa a 3 quando o arquivo usa uma dessas coisas. Teto de trilhas: 16.
// No clarão nada mudou: "repetir" continua campo desconhecido e "fracao_clipe" continua reservado (conservados).
// v1.4 (F2-E5; LEIA.md, "Formato 1.4"): na peça, "material_parametros" (opcional, irmão de "material"):
// { borda?, miolo?, ponta? }, cada um { valor, origem } de 0 a 1. São os três números do material do jogo (edge_soft,
// core_white e tip_boost do Vfx.Glow; na "sombra" só a borda, a do Vfx.Dark). O que falta vale o padrão do material
// (MATERIAL_PADRAO). Com material "proprio" o campo é recusado. A versao_menor só passa a 4 quando o arquivo usa o campo.
// Chave desconhecida dentro de material_parametros é ERRO (o único desconhecido do formato que não é conservado): o
// leitor do jogo recusa a peça por ela e, com a peça, a composição inteira da habilidade.

import { impactoDe, rastroDe, nomeDoTempo, origemDoClipe } from './montagem.js';
import { FORMAS, TEMPOS, TEMPOS_RESERVADOS, FAIXA_DA_CURVA, RELOGIOS, FAIXA_DA_FRACAO } from './curvas.js';
import { rgbParaHex } from './cores.js';
import { CATALOGO } from './catalogo.js';

export const FORMATO = 'bancada-composicao';
export const VERSAO = 1;
export const VERSAO_MENOR = 4;
export const UNIDADES = {
  tempo: 'fracao do clipe (0 a 1); escala com a velocidade do golpe',
  persistencia: 's de tempo real (como o keep do WeaponTrail); NAO escala com a velocidade do golpe',
  vida: 's de tempo real (a vida das particulas da rajada, como a persistencia); NAO escala com a velocidade do golpe',
  atraso: 'atraso_s da rajada: s do clipe a 1x; escala com a velocidade do golpe (vida e persistencia NAO escalam)',
  comprimento: 'm do jogo (modelo x 1,8)',
  eixos: 'espaco do modelo do heroi (.glb), mao direita como glTF e Godot: +X = frente do heroi, +Y = alto, +Z = lado direito do heroi (esquerda = Z negativo)',
};
/** As unidades que só entram no arquivo que tem um bloco "clarao" (o arquivo sem clarão fica com as de sempre). */
export const UNIDADES_CLARAO = {
  curva: 'chaves [t, v, forma?]: t em s de tempo real desde o disparo; NAO escala com a velocidade do golpe; forma do trecho que comeca na chave: linear (padrao) ou sai_cubica',
  energia: 'energia da luz do clarao (light_energy do OmniLight3D do jogo); alcance em m do jogo',
};
/** As unidades que só entram no arquivo que tem um bloco "peca" (depois das do clarão, se houver). */
export const UNIDADES_PECA = {
  peca: 'raio e altura em m do jogo; angulo, giro e base em graus (angulo: em volta do eixo vertical do heroi, 0 = frente (+X), positivo vai para a direita (+Z); base: [rx, ry, rz] na ordem YXZ); escala: fator; opacidade de 0 a 1',
  relogio_da_peca: 'o campo tempo da peca vale para duracao e para o t das chaves de todas as curvas dela: real_s = s de tempo real desde o disparo (NAO escala com a velocidade do golpe); fracao_clipe = fracao do clipe desde o disparo (escala com o golpe)',
};
/** A unidade que só entra no arquivo em que alguma peça traz "material_parametros" (depois das da peça). */
export const UNIDADES_MATERIAL = {
  material_parametros: 'borda, miolo e ponta do material da peca, cada um de 0 a 1 (edge_soft, core_white e tip_boost do shader do jogo; na sombra so a borda); o que falta vale o padrao do material: brilho e brilho_frente 0,6; 0,6; 0; sombra borda 0,5',
};
// textos curtos e ASCII simples (contam igual no JavaScript e no Python); texto livre conta pontos de código
export const NOME_VALIDO = /^[A-Za-z0-9_-]{1,60}$/;
const ID_VALIDO = /^[A-Za-z0-9_]{1,40}$/;
const CLIPE_VALIDO = /^[A-Za-z0-9_]{1,60}$/;
const POSTURA_VALIDA = /^[A-Za-z0-9_]{0,20}$/;
const COR_VALIDA = /^#[0-9a-fA-F]{6}$/;
export const DISPOSITIVOS = /^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$/i;     // nomes que o Windows não deixa virar arquivo
export const ORIGENS = ['regra', 'proposta', 'manual', 'ajuste_do_ciclo'];   // ajuste_do_ciclo: rodada 8 (cli.mjs ciclo), com { ciclo: { revisao, rodada, correcao } } ao lado
export const BLOCOS = ['rastro', 'rajada', 'clarao', 'peca'];  // os outros são conservados, não desenhados
export const TIPOS_ANCORA = ['osso', 'mao', 'arma', 'alvo', 'mundo', 'heroi'];
export const PONTOS_ALVO = ['base', 'centro', 'peito', 'cabeca'];
export const TIPOS_ALVO = ['boneco'];
export const DIRECOES = ['normal_do_alvo', 'contra_a_lamina', 'para_cima'];
export const EVENTOS = ['acerto'];
export const LADOS = ['direita', 'esquerda'];
const PONTOS_ARMA = ['base', 'ponta', 'lamina'];
export const MAIOR_INTEIRO = 9007199254740991;           // 2^53 − 1: o maior inteiro exato no JavaScript (e no double)
export const MAX = { ancoras: 16, trilhas: 16, eventos: 8, texto: 400, particulas: 512, semente: 2147483647, revisao: 1000000000, habilidade: 999999 };
/**
 * Faixas de FORMATO da v1.2 (o que o arquivo aceita; NÃO são limites de qualidade): miolo = o hint_range de core_white
 * no shader vfx_brilho; alcance em m do jogo; energia = cada valor da curva. O que vale quando o rastro não traz o campo.
 */
export const FAIXA_V12 = { miolo: [0, 2], alcance_max: 20, energia: [0, 16] };
export const RASTRO_SEM_CAMPO = { saturar: false, miolo: 0.3 };
/**
 * Faixas de FORMATO da v1.3 (o bloco "peca"; NÃO são limites de qualidade). duracao: no relógio da peça (s reais ou
 * fração do clipe). Cada curva: [mínimo, máximo] do valor das chaves. base: cada ângulo em graus.
 */
export const FAIXA_V13 = { duracao: { real_s: 10, fracao_clipe: 2 }, pivo: [0, 1], base: 360,
  curvas: { raio: [-10, 10], altura: [-10, 10], angulo: [-36000, 36000], giro: [-36000, 36000], escala: [0, 10], opacidade: [0, 1], forca: [0, 4], revelar: [0, 2] } };
/** O que vale quando a peça não traz o campo: o relógio, o pivô da arma, a base e o eixo do giro; e o valor de cada curva. */
export const PECA_SEM_CAMPO = { tempo: 'real_s', pivo: 0, base: [0, 0, 0], eixo_do_giro: 'y', cor: '#ffffff' };
export const CURVAS_DA_PECA = { raio: 0, altura: 0, angulo: 0, giro: 0, escala: 1, opacidade: 1, forca: 1, revelar: 2 };
export const MATERIAIS = ['brilho', 'brilho_frente', 'sombra', 'proprio'];
/**
 * v1.4: os parâmetros do material da peça, na ordem do formato, e o que cada material tem. MATERIAL_PADRAO é o que vale
 * sem o campo: os padrões das fábricas do jogo (Vfx.cs: Glow(edgeSoft 0,6; core 0,6; tipBoost 0) e Dark(borda 0,5)), que
 * são os que o adaptador já usava. O material "proprio" (o da arma) não tem nenhum. Faixa de FORMATO: 0 a 1.
 */
export const PARAMETROS_DO_MATERIAL = ['borda', 'miolo', 'ponta'];
export const MATERIAL_PADRAO = { brilho: { borda: 0.6, miolo: 0.6, ponta: 0 }, brilho_frente: { borda: 0.6, miolo: 0.6, ponta: 0 }, sombra: { borda: 0.5 } };
export const FAIXA_V14 = { material_parametros: [0, 1] };
export const EIXOS = ['x', 'y', 'z'];
/** A entrada do catálogo de peças (perfis/catalogo_pecas.json) com esse nome, ou null. */
export const entradaDoCatalogo = (nome) => CATALOGO.pecas.find((p) => p.nome === nome) || null;
export const NOMES_DO_CATALOGO = CATALOGO.pecas.map((p) => p.nome);
export const CAMPOS = {
  raiz: ['formato', 'versao', 'versao_menor', 'nome', 'clipe', 'nome_no_jogo', 'habilidade', 'postura', 'armas', 'armadura', 'unidades', 'alvo', 'ancoras', 'trilhas', 'eventos', 'nota', 'revisao'],
  alvo: ['tipo', 'ligado', 'distancia', 'lateral', 'altura', 'raio'],
  armas: ['direita', 'esquerda'],
  osso: ['id', 'tipo', 'osso', 'deslocamento'], mao: ['id', 'tipo', 'mao', 'deslocamento'], arma: ['id', 'tipo', 'arma', 'ponto', 'fracao', 'deslocamento'],
  alvo_ancora: ['id', 'tipo', 'ponto', 'deslocamento'], mundo: ['id', 'tipo', 'posicao'], heroi: ['id', 'tipo', 'deslocamento'],
  peca: ['id', 'bloco', 'ligado', 'no_jogo_hoje', 'fonte', 'quando', 'duracao', 'tempo', 'onde', 'raio', 'altura', 'angulo', 'base', 'eixo_do_giro', 'giro', 'escala',
    'opacidade', 'material', 'material_parametros', 'cor', 'forca', 'revelar', 'esconder_original', 'nota'],
  fonte_catalogo: ['catalogo', 'parametros'], fonte_arma: ['arma', 'pivo'], onde_peca: ['ancora', 'seguir'], curva_peca: ['tempo', 'chaves', 'repetir'],
  rastro: ['id', 'bloco', 'de', 'ate', 'ligado', 'no_jogo_hoje', 'inicio', 'fim', 'persistencia', 'cor', 'opacidade', 'forca', 'saturar', 'miolo', 'nota'],
  clarao: ['id', 'bloco', 'ligado', 'no_jogo_hoje', 'quando', 'onde', 'cor', 'alcance', 'energia', 'nota'],
  onde_clarao: ['ancora', 'seguir', 'contato'],
  curva: ['tempo', 'chaves'],
  rajada: ['id', 'bloco', 'ligado', 'no_jogo_hoje', 'quando', 'onde', 'quantidade', 'vida', 'direcao', 'abertura', 'velocidade_min', 'velocidade_max',
    'gravidade', 'tamanho_min', 'tamanho_max', 'tamanho_fim', 'cor_inicio', 'cor_fim', 'opacidade_inicio', 'opacidade_fim', 'semente', 'nota'],
  quando: ['evento', 'atraso_s', 'em'],
  onde: ['ancora', 'contato', 'desde'],
  acerto: ['id', 'tipo', 'em'],
  valor: ['valor', 'origem', 'ciclo'],
};
const VALORES_RASTRO = ['inicio', 'fim', 'persistencia', 'cor', 'opacidade', 'forca'];
const VALORES_RASTRO_V12 = ['saturar', 'miolo'];            // opcionais: sem eles vale RASTRO_SEM_CAMPO
export const VALORES_CLARAO = ['cor', 'alcance', 'energia'];
/** Os { valor, origem } da peça: os simples, e os que guardam uma CURVA (o gradiente "cor" tem a mesma forma, com cor no lugar do número). */
export const VALORES_PECA = ['duracao', 'base', 'eixo_do_giro', 'material', 'esconder_original'];
export const CURVAS_PECA = ['raio', 'altura', 'angulo', 'giro', 'escala', 'opacidade', 'cor', 'forca', 'revelar'];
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
/**
 * O caminho das HABILIDADES (Game.Skills.cs StartSkillTrail): o jogo liga o rastro nos golpes "Skill…" (não na guarda),
 * só na arma da mão direita, com a janela à mão de TrailWindow. NÃO é o único caminho: desde 2026-12-10 o ataque normal
 * também liga rastro quando existe o arquivo exportado do clipe (StartAttackTrails; ver rastroNoJogoHoje abaixo).
 */
export const jogoLigaRastro = (nomeNoJogo) => /^Skill/.test(nomeNoJogo || '') && nomeNoJogo !== 'SkillDefense';

/** O que o cálculo do "no jogo hoje" NÃO vê (vale para todo resultado de rastroNoJogoHoje). */
export const NO_JOGO_HOJE_NAO_VE = 'o cálculo não vê: a chave que desliga o rastro do ataque (MU_RASTRO_ATAQUE=0 ou --sem-rastro-ataque), arco ou besta na mão, '
  + 'o modelo do herói, se a arma está visível, e as recusas do leitor do jogo que a bancada não refaz (AttackTrailTable.Convert: o "de" fora da lâmina, deslocamento, janela vazia; a persistência fora da faixa o jogo recusa pela mesma regra do validar daqui)';
/**
 * P-24: o jogo liga HOJE o rastro desta mão neste clipe? CALCULADO, não lido do arquivo da composição.
 * regraJogo: indice.rastro_no_jogo (servir.py rastro_no_jogo: as duas condições lidas de Game.Skills.cs por expressão
 * regular e os arquivos exportados da pasta de AttackTrailTable.Folder). clipe: o clipe real (AttackDual…); nome: o nome
 * no jogo (Attack, SkillSlash…); lado: 'direita' | 'esquerda'.
 *   (a) habilidade: nome começa com o prefixo e não é a exceção (StartSkillTrail) → liga só na mão direita;
 *   (b) ataque normal: nome está na lista de StartAttackTrails E há arquivo exportado cujo "clipe" é este, com um rastro
 *       ligado que vai até a ponta da arma desta mão → liga.
 * Devolve { liga: true | false | null (não deu para calcular), como: 'habilidade' | 'ataque_normal' | null, motivo,
 * arquivo?, composicao?, revisao? }.
 */
export function rastroNoJogoHoje(regraJogo, { clipe, nome, lado }) {
  if (!regraJogo) return { liga: null, como: null, motivo: 'a regra do jogo não foi lida (índice sem rastro_no_jogo)' };
  const h = regraJogo.habilidade, a = regraJogo.ataque_normal, n = nome || clipe || '';
  if (h && n.startsWith(h.prefixo) && n !== h.excecao)
    return lado === h.mao
      ? { liga: true, como: 'habilidade', motivo: `habilidade: o jogo liga o rastro nos golpes "${h.prefixo}…" (menos ${h.excecao}) na mão ${h.mao} (${h.origem})` }
      : { liga: false, como: 'habilidade', motivo: `habilidade: o jogo só liga o rastro na mão ${h.mao} (${h.origem})` };
  if (a && a.nomes.includes(n)) {
    const x = (regraJogo.exportados || []).find((f) => f.clipe === clipe && !f.erro);
    if (!x) return { liga: false, como: 'ataque_normal', motivo: `ataque normal: não há arquivo exportado para o clipe ${clipe} em ${a.pasta} (${a.origem})` };
    const base = { como: 'ataque_normal', arquivo: x.arquivo, composicao: x.composicao ?? null, revisao: x.revisao ?? null };
    return x.rastros.includes(lado)
      ? { ...base, liga: true, motivo: `ataque normal: existe ${a.pasta}/${x.arquivo} com rastro ligado na arma da ${lado} (${a.origem})` }
      : { ...base, liga: false, motivo: `ataque normal: ${a.pasta}/${x.arquivo} não tem rastro ligado até a ponta da arma da ${lado}` };
  }
  if (!h || !a) return { liga: null, como: null, motivo: `não deu para ler a condição do jogo (${(regraJogo.nao_lido || []).join('; ') || 'sem detalhe'})` };
  return { liga: false, como: null, motivo: `o jogo não liga rastro em "${n}": não é habilidade "${h.prefixo}…" nem ataque normal (${a.nomes.join(', ')})` };
}
/** A mão da arma de um rastro (pela âncora "ate"), ou null. */
export const ladoDoRastro = (comp, t) => { const p = ancora(comp, t.ate); return p?.tipo === 'arma' && LADOS.includes(p.arma) ? p.arma : null; };
/**
 * Confere o campo no_jogo_hoje de cada RASTRO da composição contra o estado calculado. O campo do arquivo é conservado
 * como está (ninguém o regrava aqui). A diferença é um campo de registro vencido, não uma medida do efeito: vira
 * INFORMAÇÃO (aviso de sev 0) e uma medida sem referência no registro; nunca conta como "fora" nem muda o estado técnico.
 * Devolve, por rastro:
 * { trilha, lado, campo, calculado, valor (1 diverge, 0 bate, null não calculado), evidencia, aviso (sev 0, ou null) }.
 * As rajadas ficam de fora: o jogo não lê rajada de composição, e isso a bancada não tem como calcular do código.
 */
export function conferirNoJogoHoje(regraJogo, comp) {
  const out = [];
  for (const t of comp?.trilhas || []) {
    if (t.bloco !== 'rastro') continue;
    const lado = ladoDoRastro(comp, t);
    const r = lado ? rastroNoJogoHoje(regraJogo, { clipe: comp.clipe, nome: comp.nome_no_jogo, lado }) : { liga: null, como: null, motivo: 'o rastro não termina numa âncora de arma: não dá para saber a mão' };
    const valor = r.liga === null || typeof t.no_jogo_hoje !== 'boolean' ? null : r.liga === t.no_jogo_hoje ? 0 : 1;
    out.push({ trilha: t.id, lado, campo: t.no_jogo_hoje, calculado: r.liga, valor,
      evidencia: { trilha: t.id, quadro: null, pct: null, s: null, no_arquivo: t.no_jogo_hoje, calculado: r.liga, como: r.como, motivo: r.motivo, arquivo_exportado: r.arquivo ?? null, nao_ve: NO_JOGO_HOJE_NAO_VE },
      aviso: valor === 1 ? { sev: 0, tipo: 'no_jogo_hoje', trilha: t.id, valor: 1,
        texto: `Rastro ${t.id}: o arquivo diz no_jogo_hoje ${t.no_jogo_hoje}, mas pelo jogo de hoje o certo é ${r.liga} (${r.motivo}). O campo do arquivo fica como está; vale o calculado.` } : null });
  }
  return out;
}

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
 * O clarão padrão (F2-E2), tudo "proposta": alcance e energia são os da luz dos golpes de alvo do jogo (WeaponStrikeVfx:
 * Vfx.Flash com alcance 3, energia 1,6 caindo em linha reta a 0 em 0,2 s de tempo real); a cor é a do rastro padrão.
 * O ataque normal do jogo hoje NÃO acende luz: pôr um clarão nele é decisão do Diretor, por isso nada aqui é "regra".
 */
export const CLARAO_PADRAO = { cor: RASTRO_JOGO.cor, alcance: 3, chaves: [[0, 1.6], [0.2, 0]] };
/** Um clarão padrão numa âncora, preso ao acerto (ou solto em "em", fração do clipe, se não há acerto). */
export function claraoPadrao(id, ancora, evento = 'acerto', em = null, nota) {
  const r = { id, bloco: 'clarao', ligado: true, no_jogo_hoje: false,
    quando: em === null ? { evento, atraso_s: v(0, 'proposta') } : { em: v(em, 'manual') }, onde: { ancora },
    cor: v(CLARAO_PADRAO.cor, 'proposta'), alcance: v(CLARAO_PADRAO.alcance, 'proposta'),
    energia: v({ tempo: 'real_s', chaves: CLARAO_PADRAO.chaves.map((k) => [...k]) }, 'proposta') };
  if (nota) r.nota = nota;
  return r;
}

/** O padrão de uma peça nova (F2-E3), todo "proposta": parada à frente do herói, sem órbita e sem giro. */
export const PECA_PADRAO = { duracao: 0.3, raio: 0.8, altura: 1.0 };
/**
 * Uma peça nova: fonte = { catalogo: nome } ou { arma: lado }; presa ao evento (ou solta em "em", fração do clipe); âncora
 * no herói. Só o que não é o valor "sem campo": duração, raio e altura (para a peça não nascer dentro do corpo).
 */
export function pecaPadrao(id, fonte, ancora, evento = 'acerto', em = null, nota) {
  const r = { id, bloco: 'peca', ligado: true, no_jogo_hoje: false, fonte: JSON.parse(JSON.stringify(fonte)),
    quando: em === null ? { evento, atraso_s: v(0, 'proposta') } : { em: v(em, 'manual') },
    duracao: v(PECA_PADRAO.duracao, 'proposta'), tempo: 'real_s', onde: { ancora },
    raio: v({ chaves: [[0, PECA_PADRAO.raio]] }, 'proposta'), altura: v({ chaves: [[0, PECA_PADRAO.altura]] }, 'proposta') };
  if (nota) r.nota = nota;
  return r;
}

/**
 * O que o jogo faz no rastro de uma habilidade (F2-E1), tirado da tabela que o servidor da bancada lê dos .cs do jogo
 * (servir.py habilidades(): ClassicSkills, AnimationRules.SkillClip, Game.Skills.cs StrikeStyleOf, SkillTrailColor e
 * StartSkillTrail, WeaponTrail.Follow). Nada aqui é escrito à mão: sem a tabela no índice, ou sem a habilidade nela, lança.
 * Devolve { id, nome, clipe (o nome que o jogo pede: "SkillThrust"), liga (o jogo liga rastro neste clipe?), cor [r, g, b]
 * de 0 a 1 (a da habilidade, SEM saturar), alfa, cor_de (de onde veio), saturar, miolo, forca }.
 * A regra "rastro saturado": saturar true, miolo e força do saturado; as outras, os valores do rastro comum.
 */
export function habilidadeDe(indice, id) {
  const H = indice?.habilidades, r = H?.rastro;
  if (!H || !r || !r.padrao || !r.saturado || !r.comum || !Array.isArray(r.saturadas)) throw new Error(`a tabela das habilidades não foi lida do jogo${H?.nao_lido?.length ? ` (${H.nao_lido.join('; ')})` : ''}`);
  const clipe = H.clipes?.[id];
  if (!clipe) throw new Error(`a habilidade ${id} não tem clipe próprio em AnimationRules.SkillClip (as que têm: ${Object.keys(H.clipes || {}).join(', ') || 'nenhuma lida'})`);
  const cor = r.cores?.[id] || r.padrao, saturar = r.saturadas.includes(Number(id)), q = saturar ? r.saturado : r.comum;
  const lig = indice.rastro_no_jogo?.habilidade;
  return { id: Number(id), nome: H.nomes?.[id] ?? null, clipe, liga: lig ? clipe.startsWith(lig.prefixo) && clipe !== lig.excecao : null,
    cor: cor.cor, alfa: cor.alfa, cor_de: cor.de, saturar, miolo: q.miolo, forca: q.forca };
}

/**
 * A regra do jogo para o clipe montado (o que composicaoPadrao recebe). habilidade (opcional): o id da habilidade do
 * golpe; a regra passa a trazer o que o jogo faz no rastro dela (habilidadeDe). c: item da lista do app ({ nome, clipe, todos });
 * m: montagem.js montar(); ids: { direita, esquerda } (ids dos itens); temArma: { direita, esquerda } (há lâmina na mão).
 */
export function regraDe(indice, m, c, ids, temArma, armadura, habilidade = null) {
  const org = c.todos ? origemDoClipe(indice.aparencia, c.clipe, m.postura) : { postura: m.postura, nome: c.nome };
  return {
    habilidade: habilidade === null || habilidade === undefined ? null : habilidadeDe(indice, habilidade),
    clipe: c.clipe, nome: org.nome || c.clipe, postura: org.postura || '',
    nomeDoTempo: nomeDoTempo(org.postura, org.nome || c.clipe, c.clipe),
    impacto: impactoDe(indice, org.postura, org.nome || c.clipe, c.clipe)?.fracao ?? null,
    rastroTabela: rastroDe(indice, org.postura, org.nome || c.clipe, c.clipe),
    rastroNoJogo: indice.rastro_no_jogo ?? null,
    armas: { direita: ids.direita ?? null, esquerda: ids.esquerda ?? null }, temArma, armadura,
  };
}

/**
 * A composição padrão de um clipe de golpe: proposta a partir das regras do jogo. Cada valor diz de onde veio: "regra"
 * só quando o valor escrito aqui é o que o jogo usa HOJE neste clipe (rastro da mão direita nos golpes Skill…, que usa
 * TrailWindow e WeaponTrail.Follow; acerto de todo golpe); "proposta" no resto (a cor e a força do golpe; a mão esquerda;
 * e o ataque normal, onde o jogo liga o rastro com os valores do ARQUIVO EXPORTADO do clipe, não com estes).
 * no_jogo_hoje de cada rastro: o estado calculado (rastroNoJogoHoje) quando a regra traz regra.rastroNoJogo (do índice);
 * sem ela, só o caminho das habilidades é conhecido (jogoLigaRastro) e a nota diz isso.
 */
export function composicaoPadrao(regra) {
  const janela = regra.rastroTabela || TRAIL_WINDOW[regra.nomeDoTempo] || TRAIL_WINDOW._;
  const ancoras = [], trilhas = [];
  const hab = regra.habilidade || null;   // F2-E1: o rastro que o jogo liga nesta habilidade (uma fita só, na mão direita)
  const lados = [['direita', 'dir'], ['esquerda', 'esq']].filter(([l]) => regra.temArma[l] && (!hab || l === 'direita'));
  const liga = jogoLigaRastro(regra.nome);
  const calc = (lado) => (regra.rastroNoJogo ? rastroNoJogoHoje(regra.rastroNoJogo, { clipe: regra.clipe, nome: regra.nome, lado }) : null);
  for (const [lado, s] of lados) {
    const hoje = liga && lado === 'direita';
    ancoras.push({ id: `espada_${s}_base`, tipo: 'arma', arma: lado, ponto: 'lamina', fracao: v(RASTRO_JOGO.from, hoje ? 'regra' : 'proposta') });
    ancoras.push({ id: `espada_${s}_ponta`, tipo: 'arma', arma: lado, ponto: 'ponta' });
  }
  ancoras.push({ id: 'mao_dir', tipo: 'mao', mao: 'direita' }, { id: 'mao_esq', tipo: 'mao', mao: 'esquerda' });
  for (const [lado, s] of lados) {
    const hoje = liga && lado === 'direita', o = hoje ? 'regra' : 'proposta';
    const c = hoje ? null : calc(lado);     // habilidade na mão direita: já respondido; o resto, pelo cálculo (se há regra lida)
    if (hab && hoje) {
      // a habilidade: tudo é o que o jogo faz hoje ("regra"); a cor é a da habilidade, quem satura é quem desenha
      trilhas.push({
        id: `rastro_${s}`, bloco: 'rastro', de: `espada_${s}_base`, ate: `espada_${s}_ponta`, ligado: true, no_jogo_hoje: true,
        inicio: v(janela[0], 'regra'), fim: v(janela[1], 'regra'), persistencia: v(RASTRO_JOGO.keep, 'regra'),
        cor: v(rgbParaHex(hab.cor), 'regra'), opacidade: v(hab.alfa, 'regra'), forca: v(hab.forca, 'regra'),
        saturar: v(hab.saturar, 'regra'), miolo: v(hab.miolo, 'regra'),
        nota: `O rastro que o jogo liga na habilidade ${hab.id}${hab.nome ? ` (${hab.nome})` : ''}: StartSkillTrail, só a mão direita. Cor de ${hab.cor_de}, arredondada para 1/255; `
          + (hab.saturar ? 'o jogo a satura ao desenhar (WeaponTrail.Vivid), com o miolo e a força do rastro saturado.' : 'sem saturar, com o miolo e a força do rastro comum.'),
      });
      continue;
    }
    trilhas.push({
      id: `rastro_${s}`, bloco: 'rastro', de: `espada_${s}_base`, ate: `espada_${s}_ponta`, ligado: true, no_jogo_hoje: hoje || c?.liga === true,
      inicio: v(janela[0], o), fim: v(janela[1], o), persistencia: v(RASTRO_JOGO.keep, o),
      cor: v(RASTRO_JOGO.cor, 'proposta'), opacidade: v(RASTRO_JOGO.opacidade, 'proposta'), forca: v(RASTRO_JOGO.forca, 'proposta'),
      nota: hoje
        ? 'O jogo liga este rastro hoje (StartSkillTrail, mão direita). Janela, persistência e início na lâmina são os dele; cor e força dependem do golpe e são proposta.'
        : c?.liga === true
          ? `O jogo liga rastro nesta arma hoje (${c.motivo}), com os valores do arquivo exportado, não com estes. Valores daqui: proposta a partir de TrailWindow e WeaponTrail.Follow.`
          : c
            ? `O jogo hoje não liga rastro nesta arma (${c.motivo}). Valores propostos a partir de TrailWindow e WeaponTrail.Follow.`
            : 'Não calculado aqui se o jogo liga este rastro (falta a regra lida do jogo): nas habilidades "Skill…" ele liga só na mão direita; no ataque normal, quando existe o arquivo exportado do clipe (StartAttackTrails). Valores propostos a partir de TrailWindow e WeaponTrail.Follow.',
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
  // versao_menor: 1 (alvo e rajada); só a composição de habilidade usa algo da 1.2 e sobe para 2
  return {
    formato: FORMATO, versao: VERSAO, versao_menor: hab ? 2 : 1, nome: nomePadrao(regra), clipe: regra.clipe, nome_no_jogo: regra.nome || regra.clipe,
    ...(hab ? { habilidade: hab.id } : {}),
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
  if ('habilidade' in c) ok(ehInteiro(c.habilidade) && c.habilidade >= 1 && c.habilidade <= MAX.habilidade, `habilidade: id da habilidade, inteiro de 1 a ${MAX.habilidade}`);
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
    else if (a.tipo === 'heroi') { /* o chão sob a raiz do herói: só o deslocamento opcional, já conferido */ }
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
    if (t.bloco === 'clarao') return validarClarao(t, onde);
    if (t.bloco === 'peca') return validarPeca(t, onde);
    for (const k of ['de', 'ate']) ok(typeof t[k] === 'string' && anc.has(t[k]), `${onde}.${k}: âncora que não existe`);
    valor(t.inicio, `${onde}.inicio`, fr, 'fração do clipe (número)');
    valor(t.fim, `${onde}.fim`, fr, 'fração do clipe (número)');
    valor(t.persistencia, `${onde}.persistencia`, (x) => ehNum(x) && x > 0 && x <= 2, 'segundos, mais de 0 e até 2');
    valor(t.cor, `${onde}.cor`, (x) => ehTexto(x, COR_VALIDA), '"#rrggbb"');
    valor(t.opacidade, `${onde}.opacidade`, (x) => ehNum(x) && x >= 0 && x <= 1, 'de 0 a 1');
    valor(t.forca, `${onde}.forca`, (x) => ehNum(x) && x >= 0 && x <= 4, 'de 0 a 4');
    if ('saturar' in t) valor(t.saturar, `${onde}.saturar`, (x) => typeof x === 'boolean', 'true ou false');
    if ('miolo' in t) valor(t.miolo, `${onde}.miolo`, entre(FAIXA_V12.miolo[0], FAIXA_V12.miolo[1]), `de ${FAIXA_V12.miolo[0]} a ${FAIXA_V12.miolo[1]}`);
  });
  function validarQuando(q, onde) {
    // forma desconhecida (nenhuma das chaves conhecidas): conservada, não desenhada; as duas formas juntas: erro
    if (ok(ehObj(q) && !('evento' in q && 'em' in q), `${onde}.quando: { evento, atraso_s } ou { em }`)) {
      if ('evento' in q) {
        ok(typeof q.evento === 'string' && evIds.has(q.evento), `${onde}.quando.evento: evento que não existe`);
        valor(q.atraso_s, `${onde}.quando.atraso_s`, entre(-2, 2), 's do clipe a 1×, de -2 a 2');
      } else if ('em' in q) valor(q.em, `${onde}.quando.em`, fr, 'fração do clipe (número)');
    }
  }
  /** Uma CURVA (curvas.js): { tempo?, chaves: [[t, v, forma?]] }, t estritamente crescente; v entre vmin e vmax. */
  function validarCurva(cv, onde, vmin, vmax) {
    const F = FAIXA_DA_CURVA;
    if ('tempo' in cv) fechado(cv.tempo, TEMPOS, `${onde}.tempo: "real_s" (outro nome simples é conservado e não desenhado)`);
    if (!ok(Array.isArray(cv.chaves) && cv.chaves.length >= F.chaves_min && cv.chaves.length <= F.chaves_max, `${onde}.chaves: lista de ${F.chaves_min} a ${F.chaves_max} chaves [t, valor] ou [t, valor, forma]`)) return;
    let antes = null;
    cv.chaves.forEach((k, i) => {
      if (!ok(Array.isArray(k) && (k.length === 2 || k.length === 3) && ehNum(k[0]) && k[0] >= F.t_min && k[0] <= F.t_max && ehNum(k[1]) && k[1] >= vmin && k[1] <= vmax,
        `${onde}.chaves[${i}]: [t, valor] ou [t, valor, forma], t em s de ${F.t_min} a ${F.t_max}, valor de ${vmin} a ${vmax}`)) { antes = null; return; }
      if (k.length === 3) fechado(k[2], FORMAS, `${onde}.chaves[${i}]: forma "linear" ou "sai_cubica" (outro nome simples é conservado e não desenhado)`);
      if (antes !== null) ok(k[0] > antes, `${onde}.chaves[${i}]: o t de cada chave tem de ser maior que o da anterior`);
      antes = k[0];
    });
  }
  function validarClarao(t, onde) {
    const w = t.onde;
    validarQuando(t.quando, onde);
    // { ancora, seguir? }; "contato" é forma reservada (conservada no arquivo e ainda não desenhada); os dois juntos: erro
    if (ok(ehObj(w) && !('ancora' in w && 'contato' in w), `${onde}.onde: { ancora, seguir? } (contato: reservado, sozinho)`)) {
      if ('ancora' in w) ok(typeof w.ancora === 'string' && anc.has(w.ancora), `${onde}.onde.ancora: âncora que não existe`);
      else if ('contato' in w) fechado(w.contato, LADOS, `${onde}.onde.contato: "direita" ou "esquerda" (reservado)`);
      if ('seguir' in w) valor(w.seguir, `${onde}.onde.seguir`, (x) => typeof x === 'boolean', 'true ou false (true: reservado)');
    }
    valor(t.cor, `${onde}.cor`, (x) => ehTexto(x, COR_VALIDA), '"#rrggbb"');
    valor(t.alcance, `${onde}.alcance`, (x) => ehNum(x) && x > 0 && x <= FAIXA_V12.alcance_max, `m do jogo, mais de 0 e até ${FAIXA_V12.alcance_max}`);
    if (valor(t.energia, `${onde}.energia`, ehObj, 'uma curva { tempo?, chaves }')) validarCurva(t.energia.valor, `${onde}.energia.valor`, FAIXA_V12.energia[0], FAIXA_V12.energia[1]);
  }
  /**
   * Uma CURVA da peça: { tempo?, chaves, repetir? }. O "tempo", quando escrito, tem de ser o relógio da peça. O t das
   * chaves vai de 0 a 5 ("real_s") ou de 0 a 2 ("fracao_clipe"). chave: confere o valor da chave (número na faixa, ou cor).
   */
  function validarCurvaDaPeca(cv, onde, relogio, chave, msgValor) {
    const F = FAIXA_DA_CURVA, tmax = relogio === 'fracao_clipe' ? FAIXA_DA_FRACAO.t_max : F.t_max;
    if ('tempo' in cv) ok(cv.tempo === relogio, `${onde}.tempo: tem de ser o relógio da peça ("${relogio}"): a peça tem um relógio só`);
    if ('repetir' in cv) ok(typeof cv.repetir === 'boolean', `${onde}.repetir: true ou false`);
    if (!ok(Array.isArray(cv.chaves) && cv.chaves.length >= F.chaves_min && cv.chaves.length <= F.chaves_max, `${onde}.chaves: lista de ${F.chaves_min} a ${F.chaves_max} chaves [t, valor] ou [t, valor, forma]`)) return;
    let antes = null, inteira = true;
    cv.chaves.forEach((k, i) => {
      if (!ok(Array.isArray(k) && (k.length === 2 || k.length === 3) && ehNum(k[0]) && k[0] >= 0 && k[0] <= tmax && chave(k[1]),
        `${onde}.chaves[${i}]: [t, valor] ou [t, valor, forma], t de 0 a ${tmax} no relógio da peça, valor ${msgValor}`)) { antes = null; inteira = false; return; }
      if (k.length === 3) fechado(k[2], FORMAS, `${onde}.chaves[${i}]: forma "linear" ou "sai_cubica" (outro nome simples é conservado e não desenhado)`);
      if (antes !== null) ok(k[0] > antes, `${onde}.chaves[${i}]: o t de cada chave tem de ser maior que o da anterior`);
      antes = k[0];
    });
    if (inteira && cv.repetir === true) ok(cv.chaves.length >= 2, `${onde}.repetir: o laço pede pelo menos duas chaves (período maior que 0)`);
  }
  function validarPeca(t, onde) {
    const f = t.fonte, w = t.onde;
    let entrada = null, arma = false;
    // { catalogo, parametros? } ou { arma, pivo? }; as duas formas juntas: erro; nenhuma: conservada, não desenhada
    if (ok(ehObj(f) && !('catalogo' in f && 'arma' in f), `${onde}.fonte: { catalogo, parametros? } ou { arma, pivo? }`)) {
      if ('catalogo' in f) {
        ok(!('pivo' in f), `${onde}.fonte.pivo: só com arma`);
        if (fechado(f.catalogo, NOMES_DO_CATALOGO, `${onde}.fonte.catalogo: nome do catálogo de peças (${NOMES_DO_CATALOGO.join(', ')}; outro nome simples é conservado e não desenhado)`)) entrada = entradaDoCatalogo(f.catalogo);
        if ('parametros' in f && ok(ehObj(f.parametros), `${onde}.fonte.parametros: objeto { nome: { valor, origem } }`) && entrada)
          for (const p of entrada.parametros) if (p.nome in f.parametros)
            valor(f.parametros[p.nome], `${onde}.fonte.parametros.${p.nome}`, (x) => ehNum(x) && x > p.maior_que && x <= p.ate, `${p.unidade}, mais de ${p.maior_que} e até ${p.ate}`);
      } else if ('arma' in f) {
        arma = true;
        ok(!('parametros' in f), `${onde}.fonte.parametros: só com catalogo`);
        fechado(f.arma, LADOS, `${onde}.fonte.arma: "direita" ou "esquerda"`);
        if ('pivo' in f) valor(f.pivo, `${onde}.fonte.pivo`, entre(FAIXA_V13.pivo[0], FAIXA_V13.pivo[1]), 'fração da lâmina, de 0 (base) a 1 (ponta)');
      }
    }
    validarQuando(t.quando, onde);
    let relogio = PECA_SEM_CAMPO.tempo;
    if ('tempo' in t) { if (ok(typeof t.tempo === 'string' && (RELOGIOS.includes(t.tempo) || ehNome(t.tempo)), `${onde}.tempo: "real_s" ou "fracao_clipe" (outro nome simples é conservado e não desenhado)`)) relogio = t.tempo; }
    const dmax = FAIXA_V13.duracao[relogio] ?? FAIXA_V13.duracao.real_s;
    valor(t.duracao, `${onde}.duracao`, (x) => ehNum(x) && x > 0 && x <= dmax, `no relógio da peça, mais de 0 e até ${dmax}`);
    if (ok(ehObj(w), `${onde}.onde: { ancora, seguir? }`)) {
      if ('ancora' in w) ok(typeof w.ancora === 'string' && anc.has(w.ancora), `${onde}.onde.ancora: âncora que não existe`);
      if ('seguir' in w) valor(w.seguir, `${onde}.onde.seguir`, (x) => typeof x === 'boolean', 'true ou false');
    }
    if ('base' in t) valor(t.base, `${onde}.base`, (x) => Array.isArray(x) && x.length === 3 && x.every((y) => ehNum(y) && Math.abs(y) <= FAIXA_V13.base), `[rx, ry, rz] em graus, cada um de -${FAIXA_V13.base} a ${FAIXA_V13.base}`);
    if ('eixo_do_giro' in t) valor(t.eixo_do_giro, `${onde}.eixo_do_giro`, (x) => EIXOS.includes(x) || ehNome(x), '"x", "y" ou "z"');
    let material = arma ? 'proprio' : entrada ? entrada.material_padrao : null;
    if ('material' in t && valor(t.material, `${onde}.material`, (x) => MATERIAIS.includes(x) || ehNome(x), '"brilho", "brilho_frente", "sombra" ou "proprio"')) {
      material = t.material.valor;
      if (material === 'proprio') ok(arma || !ehObj(f) || !('catalogo' in f), `${onde}.material: "proprio" só com a cópia da arma`);
      else if (entrada && MATERIAIS.includes(material)) ok(entrada.materiais.includes(material), `${onde}.material: "${material}" não é material da peça "${entrada.nome}" no catálogo`);
    }
    // v1.4: { borda?, miolo?, ponta? }, cada um { valor, origem } de 0 a 1; na sombra só a borda; nunca com "proprio"
    if ('material_parametros' in t) {
      const mp = t.material_parametros, [a, b] = FAIXA_V14.material_parametros;
      ok(material !== 'proprio', `${onde}.material_parametros: não pode existir com material "proprio" (o material da arma não tem esses parâmetros)`);
      if (ok(ehObj(mp), `${onde}.material_parametros: objeto { borda?, miolo?, ponta? }, cada um { valor, origem }`)) {
        // chave desconhecida é ERRO (não é conservada): o leitor do jogo recusa a peça por ela, e com a peça a composição inteira
        for (const k of Object.keys(mp)) ok(PARAMETROS_DO_MATERIAL.includes(k), `${onde}.material_parametros.${k}: parâmetro desconhecido (só borda, miolo e ponta)`);
        for (const k of PARAMETROS_DO_MATERIAL) if (k in mp) {
          if (material === 'sombra') ok(k === 'borda', `${onde}.material_parametros.${k}: a "sombra" só tem "borda"`);
          valor(mp[k], `${onde}.material_parametros.${k}`, entre(a, b), `de ${a} a ${b}`);
        }
      }
    }
    for (const k of Object.keys(FAIXA_V13.curvas)) if (k in t) {
      const [a, b] = FAIXA_V13.curvas[k];
      if (k === 'forca') ok(material !== 'proprio', `${onde}.forca: não pode existir com material "proprio"`);
      if (valor(t[k], `${onde}.${k}`, ehObj, 'uma curva { tempo?, chaves, repetir? }')) validarCurvaDaPeca(t[k].valor, `${onde}.${k}.valor`, relogio, entre(a, b), `de ${a} a ${b}`);
    }
    if ('cor' in t) {
      ok(material !== 'proprio', `${onde}.cor: não pode existir com material "proprio"`);
      if (valor(t.cor, `${onde}.cor`, ehObj, 'um gradiente { tempo?, chaves: [[t, "#rrggbb", forma?]], repetir? }')) validarCurvaDaPeca(t.cor.valor, `${onde}.cor.valor`, relogio, (x) => ehTexto(x, COR_VALIDA), '"#rrggbb"');
    }
    if ('esconder_original' in t) valor(t.esconder_original, `${onde}.esconder_original`, (x) => typeof x === 'boolean', 'true ou false (reservado)');
  }
  function validarRajada(t, onde) {
    const w = t.onde;
    validarQuando(t.quando, onde);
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
    if (t.bloco === 'clarao') {
      const dv = desconhecidoNaTrilha(t);
      if (dv) out.push(`clarão "${t.id}": ${dv}; conservado, não desenhado`);
      extras(t, CAMPOS.clarao, `clarão ${t.id}`);
      extras(t.quando, CAMPOS.quando, `clarão ${t.id}.quando`);
      extras(t.onde, CAMPOS.onde_clarao, `clarão ${t.id}.onde`);
      for (const k of VALORES_CLARAO) extras(t[k], CAMPOS.valor, `clarão ${t.id}.${k}`);
      for (const k of ['atraso_s', 'em']) if (t.quando[k]) extras(t.quando[k], CAMPOS.valor, `clarão ${t.id}.quando.${k}`);
      if (t.onde.seguir) extras(t.onde.seguir, CAMPOS.valor, `clarão ${t.id}.onde.seguir`);
      extras(t.energia.valor, CAMPOS.curva, `clarão ${t.id}.energia.valor`);
      continue;
    }
    if (t.bloco === 'peca') {
      const dv = desconhecidoNaTrilha(t);
      if (dv) out.push(`peça "${t.id}": ${dv}; conservada, não desenhada`);
      extras(t, CAMPOS.peca, `peça ${t.id}`);
      extras(t.quando, CAMPOS.quando, `peça ${t.id}.quando`);
      for (const k of ['atraso_s', 'em']) if (t.quando[k]) extras(t.quando[k], CAMPOS.valor, `peça ${t.id}.quando.${k}`);
      extras(t.onde, CAMPOS.onde_peca, `peça ${t.id}.onde`);
      if (t.onde.seguir) extras(t.onde.seguir, CAMPOS.valor, `peça ${t.id}.onde.seguir`);
      if ('catalogo' in t.fonte) {
        extras(t.fonte, CAMPOS.fonte_catalogo, `peça ${t.id}.fonte`);
        const e = entradaDoCatalogo(t.fonte.catalogo);
        if (e && t.fonte.parametros) {
          extras(t.fonte.parametros, e.parametros.map((p) => p.nome), `peça ${t.id}.fonte.parametros`);
          for (const p of e.parametros) if (t.fonte.parametros[p.nome]) extras(t.fonte.parametros[p.nome], CAMPOS.valor, `peça ${t.id}.fonte.parametros.${p.nome}`);
        }
      } else if ('arma' in t.fonte) { extras(t.fonte, CAMPOS.fonte_arma, `peça ${t.id}.fonte`); if (t.fonte.pivo) extras(t.fonte.pivo, CAMPOS.valor, `peça ${t.id}.fonte.pivo`); }
      for (const k of VALORES_PECA) if (k in t) extras(t[k], CAMPOS.valor, `peça ${t.id}.${k}`);
      if ('material_parametros' in t) {   // chave desconhecida aqui é erro do validador, não aviso
        for (const k of PARAMETROS_DO_MATERIAL) if (k in t.material_parametros) extras(t.material_parametros[k], CAMPOS.valor, `peça ${t.id}.material_parametros.${k}`);
      }
      for (const k of CURVAS_PECA) if (k in t) { extras(t[k], CAMPOS.valor, `peça ${t.id}.${k}`); extras(t[k].valor, CAMPOS.curva_peca, `peça ${t.id}.${k}.valor`); }
      if (!dv && 'revelar' in t && materialDaPeca(t) === 'proprio') out.push(`peça "${t.id}": "revelar" não tem efeito com material "proprio" (o material da arma não tem esse parâmetro); o campo é conservado`);
      continue;
    }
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
    for (const k of VALORES_RASTRO_V12) if (k in t) extras(t[k], CAMPOS.valor, `trilha ${t.id}.${k}`);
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
/**
 * O que impede esta bancada de desenhar uma trilha de bloco conhecido, em texto, ou null. Rajada: direção, lado do
 * contato, forma do quando/onde desconhecidos. Clarão: o mesmo "quando", mais as formas RESERVADAS
 * (onde.contato, onde.seguir true, tempo "fracao_clipe") e forma de trecho ou relógio de curva desconhecidos.
 */
export function desconhecidoNaTrilha(t) {
  if (t.bloco === 'peca') {
    const q = t.quando, w = t.onde, f = t.fonte;
    if (!('catalogo' in f) && !('arma' in f)) return `forma da "fonte" desconhecida (${Object.keys(f).join(', ') || 'vazia'})`;
    if ('catalogo' in f && !entradaDoCatalogo(f.catalogo)) return `"${f.catalogo}" não está no catálogo de peças`;
    if ('arma' in f && !LADOS.includes(f.arma)) return `arma "${f.arma}" desconhecida`;
    if (!('evento' in q) && !('em' in q)) return `forma do "quando" desconhecida (${Object.keys(q).join(', ') || 'vazia'})`;
    if (!('ancora' in w)) return `forma do "onde" desconhecida (${Object.keys(w).join(', ') || 'vazia'})`;
    if ('tempo' in t && !RELOGIOS.includes(t.tempo)) return `relógio "${t.tempo}" desconhecido`;
    if (t.eixo_do_giro && !EIXOS.includes(t.eixo_do_giro.valor)) return `eixo do giro "${t.eixo_do_giro.valor}" desconhecido`;
    if (t.material && !MATERIAIS.includes(t.material.valor)) return `material "${t.material.valor}" desconhecido`;
    for (const k of CURVAS_PECA) if (k in t) {
      const forma = t[k].valor.chaves.find((x) => x.length === 3 && !FORMAS.includes(x[2]));
      if (forma) return `forma de trecho "${forma[2]}" desconhecida na curva "${k}"`;
    }
    if (t.esconder_original?.valor === true) return '"esconder_original: true" está reservado (tirar a arma da mão enquanto a cópia gira é decisão do Diretor, na hora do golpe)';
    return null;
  }
  if (t.bloco === 'clarao') {
    const q = t.quando, w = t.onde, cv = t.energia.valor;
    if (!('evento' in q) && !('em' in q)) return `forma do "quando" desconhecida (${Object.keys(q).join(', ') || 'vazia'})`;
    if (!('ancora' in w)) return 'contato' in w ? '"onde.contato" é forma reservada: conservada no arquivo e ainda não desenhada (o clarão só nasce numa âncora)' : `forma do "onde" desconhecida (${Object.keys(w).join(', ') || 'vazia'})`;
    if (w.seguir?.valor === true) return '"onde.seguir: true" é forma reservada: conservada no arquivo e ainda não desenhada (a luz fica parada no ponto do disparo)';
    if ('tempo' in cv && !TEMPOS.includes(cv.tempo)) return TEMPOS_RESERVADOS.includes(cv.tempo) ? `o relógio "${cv.tempo}" na curva do clarão é forma reservada: conservada no arquivo e ainda não desenhada (a luz só usa "real_s")` : `relógio "${cv.tempo}" da curva desconhecido`;
    const forma = cv.chaves.find((k) => k.length === 3 && !FORMAS.includes(k[2]));
    return forma ? `forma de trecho "${forma[2]}" desconhecida na curva` : null;
  }
  if (t.bloco !== 'rajada') return null;
  const q = t.quando, w = t.onde, d = t.direcao?.valor;
  if (!('evento' in q) && !('em' in q)) return `forma do "quando" desconhecida (${Object.keys(q).join(', ') || 'vazia'})`;
  if (!('ancora' in w) && !('contato' in w)) return `forma do "onde" desconhecida (${Object.keys(w).join(', ') || 'vazia'})`;
  if ('contato' in w && !LADOS.includes(w.contato)) return `lado do contato "${w.contato}" desconhecido`;
  if (typeof d === 'string' && !DIRECOES.includes(d)) return `direção "${d}" desconhecida`;
  return null;
}
/** O material da peça: o do arquivo; sem o campo, "proprio" na cópia da arma e o material_padrao da entrada do catálogo. */
export const materialDaPeca = (t) => t.material?.valor ?? ('arma' in t.fonte ? 'proprio' : entradaDoCatalogo(t.fonte.catalogo)?.material_padrao ?? null);
/**
 * v1.4: os parâmetros do material da peça, resolvidos: { borda, miolo, ponta } no brilho e no brilho_frente, { borda } na
 * sombra, null no "proprio" ou em material desconhecido. O que o arquivo traz em material_parametros; o que falta, o padrão.
 */
export function parametrosDoMaterial(t) {
  const padrao = MATERIAL_PADRAO[materialDaPeca(t)];
  if (!padrao) return null;
  const mp = ehObj(t.material_parametros) ? t.material_parametros : {};
  return Object.fromEntries(Object.keys(padrao).map((k) => [k, typeof mp[k]?.valor === 'number' ? mp[k].valor : padrao[k]]));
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
/**
 * A peça COMPLETA SOZINHA (F2-E3): o jogo não lê o catálogo da bancada, então o arquivo gravado traz sempre
 *   - na peça do catálogo, fonte.parametros com TODOS os parâmetros da entrada (o que falta entra com o padrão do
 *     catálogo, origem "proposta") e material (o material_padrao da entrada, origem "proposta");
 *   - na cópia da arma, material "proprio" (origem "proposta").
 * O que o arquivo já diz fica como está. Nome fora do catálogo (peça conservada): nada a completar. Devolve outra trilha.
 * Nenhum padrão do catálogo é arte aprovada: é só o valor que vale quando ninguém escolheu outro.
 */
export function completarPeca(t) {
  const f = t.fonte, proposta = (valor) => ({ valor, origem: 'proposta' });
  if (!f || typeof f !== 'object' || Array.isArray(f)) return t;
  // os campos na ordem do formato (os desconhecidos depois, como vieram): o material novo não vai para o fim
  const naOrdem = (o) => Object.fromEntries([...CAMPOS.peca.filter((k) => k in o), ...Object.keys(o).filter((k) => !CAMPOS.peca.includes(k))].map((k) => [k, o[k]]));
  if ('catalogo' in f) {
    const e = entradaDoCatalogo(f.catalogo);
    if (!e) return t;
    const p = f.parametros && typeof f.parametros === 'object' && !Array.isArray(f.parametros) ? f.parametros : {}, nomes = e.parametros.map((x) => x.nome);
    const par = { ...Object.fromEntries(e.parametros.map((x) => [x.nome, p[x.nome] ?? proposta(x.padrao)])), ...Object.fromEntries(Object.entries(p).filter(([k]) => !nomes.includes(k))) };
    const fonte = Object.fromEntries([...CAMPOS.fonte_catalogo, ...Object.keys(f).filter((k) => !CAMPOS.fonte_catalogo.includes(k))].filter((k) => k in f || k === 'parametros').map((k) => [k, k === 'parametros' ? par : f[k]]));
    return naOrdem({ ...t, fonte, ...('material' in t ? {} : { material: proposta(e.material_padrao) }) });
  }
  return 'arma' in f && !('material' in t) ? naOrdem({ ...t, material: proposta('proprio') }) : t;
}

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
  const quando = (q) => ordena(q, CAMPOS.quando, { atraso_s: val, em: val });
  const curvaDaPeca = (o) => ({ ...val(o), valor: ordena(o.valor, CAMPOS.curva_peca) });
  const fonte = (f) => ('catalogo' in f ? ordena(f, CAMPOS.fonte_catalogo, { parametros: (p) => {
    const e = entradaDoCatalogo(f.catalogo);
    return e ? ordena(p, e.parametros.map((x) => x.nome), Object.fromEntries(e.parametros.map((x) => [x.nome, val]))) : cp(p);
  } }) : 'arma' in f ? ordena(f, CAMPOS.fonte_arma, { pivo: val }) : cp(f));
  const out = ordena(c, CAMPOS.raiz, {
    habilidade: int,
    armas: (a) => ordena(a, CAMPOS.armas, { direita: int, esquerda: int }),
    unidades: (u) => ({ ...UNIDADES, ...Object.fromEntries(Object.entries(u).filter(([k]) => !(k in UNIDADES))) }),
    alvo: (a) => (TIPOS_ALVO.includes(a.tipo) ? ordena(a, CAMPOS.alvo, Object.fromEntries(VALORES_ALVO.map((k) => [k, val]))) : cp(a)),
    ancoras: (l) => l.map((a) => (TIPOS_ANCORA.includes(a.tipo) ? ordena(a, camposDaAncora(a.tipo), { fracao: val }) : cp(a))),
    trilhas: (l) => l.map((t) => (t.bloco === 'rastro' ? ordena(t, CAMPOS.rastro, Object.fromEntries([...VALORES_RASTRO, ...VALORES_RASTRO_V12].map((k) => [k, val])))
      : t.bloco === 'clarao' ? ordena(t, CAMPOS.clarao, {
        quando, onde: (w) => ordena(w, CAMPOS.onde_clarao, { seguir: val }), cor: val, alcance: val,
        energia: (o) => ({ ...val(o), valor: ordena(o.valor, CAMPOS.curva) }),
      })
      : t.bloco === 'peca' ? ordena(completarPeca(t), CAMPOS.peca, {
        fonte, quando, onde: (w) => ordena(w, CAMPOS.onde_peca, { seguir: val }),
        ...Object.fromEntries(VALORES_PECA.map((k) => [k, val])), ...Object.fromEntries(CURVAS_PECA.map((k) => [k, curvaDaPeca])),
        material_parametros: (mp) => ordena(mp, PARAMETROS_DO_MATERIAL, Object.fromEntries(PARAMETROS_DO_MATERIAL.map((k) => [k, val]))),
      })
      : t.bloco === 'rajada' ? ordena(t, CAMPOS.rajada, {
        quando, onde: (w) => ordena(w, CAMPOS.onde, { desde: val }),
        ...Object.fromEntries(VALORES_RAJADA.map((k) => [k, (o) => (k === 'quantidade' || k === 'semente' ? { ...val(o), valor: Math.round(o.valor) } : val(o))])),
      }) : cp(t))),
    eventos: (l) => l.map((ev) => (EVENTOS.includes(ev.tipo) ? ordena(ev, CAMPOS.acerto, { em: val }) : cp(ev))),
  });
  out.unidades = out.unidades || { ...UNIDADES };
  if (!('nome_no_jogo' in out)) out.nome_no_jogo = out.clipe;
  // as unidades do clarão só entram no arquivo que tem um clarão (depois das de sempre, antes das desconhecidas)
  if (out.trilhas.some((t) => t.bloco === 'clarao')) {
    const fora = Object.fromEntries(Object.entries(out.unidades).filter(([k]) => !(k in UNIDADES) && !(k in UNIDADES_CLARAO)));
    out.unidades = { ...UNIDADES, ...UNIDADES_CLARAO, ...fora };
  }
  // as da peça, do mesmo jeito: só no arquivo que tem uma peça (depois das do clarão, antes das desconhecidas)
  if (out.trilhas.some((t) => t.bloco === 'peca')) {
    const temClarao = out.trilhas.some((t) => t.bloco === 'clarao');
    const fora = Object.fromEntries(Object.entries(out.unidades).filter(([k]) => !(k in UNIDADES) && !(k in UNIDADES_CLARAO) && !(k in UNIDADES_PECA)));
    out.unidades = { ...UNIDADES, ...(temClarao ? UNIDADES_CLARAO : {}), ...UNIDADES_PECA, ...fora };
  }
  // a do material, do mesmo jeito: só no arquivo em que alguma peça traz material_parametros (depois das da peça)
  if (usaV14(out)) {
    const temClarao = out.trilhas.some((t) => t.bloco === 'clarao');
    const fora = Object.fromEntries(Object.entries(out.unidades).filter(([k]) => !(k in UNIDADES) && !(k in UNIDADES_CLARAO) && !(k in UNIDADES_PECA) && !(k in UNIDADES_MATERIAL)));
    out.unidades = { ...UNIDADES, ...(temClarao ? UNIDADES_CLARAO : {}), ...UNIDADES_PECA, ...UNIDADES_MATERIAL, ...fora };
  }
  if (usaV14(out)) out.versao_menor = Math.max(out.versao_menor ?? 0, 4);
  else if (usaV13(out)) out.versao_menor = Math.max(out.versao_menor ?? 0, 3);
  else if (usaV12(out)) out.versao_menor = Math.max(out.versao_menor ?? 0, 2);
  else if (usaV11(out)) out.versao_menor = Math.max(out.versao_menor ?? 0, 1);
  return ordena(out, CAMPOS.raiz);
}

/** A composição usa algo da v1.1 (alvo, âncora alvo/mundo, rajada)? Então a versao_menor gravada é pelo menos 1. */
const usaV11 = (c) => 'alvo' in c || c.ancoras.some((a) => a.tipo === 'alvo' || a.tipo === 'mundo') || c.trilhas.some((t) => t.bloco === 'rajada');
/**
 * A composição usa algo da v1.2 (habilidade na raiz, saturar ou miolo num rastro, bloco clarao)? Então a versao_menor
 * gravada é pelo menos 2. Sem nada disso o arquivo continua na versão que tinha.
 */
export const usaV12 = (c) => 'habilidade' in c || c.trilhas.some((t) => t.bloco === 'clarao' || (t.bloco === 'rastro' && VALORES_RASTRO_V12.some((k) => k in t)));
/**
 * A composição usa algo da v1.3? Bloco "peca", âncora "heroi", o campo "repetir" numa curva ou o relógio "fracao_clipe"
 * (em qualquer curva de clarão ou de peça, ou no "tempo" da peça). Então a versao_menor gravada é pelo menos 3.
 */
export const usaV13 = (c) => c.ancoras.some((a) => a.tipo === 'heroi') || c.trilhas.some((t) => t.bloco === 'peca' || (t.bloco === 'clarao' && curvaNova(t.energia?.valor)));
const curvaNova = (cv) => ehObj(cv) && ('repetir' in cv || cv.tempo === 'fracao_clipe');
/** A composição usa algo da v1.4? Alguma peça com "material_parametros". Então a versao_menor gravada é pelo menos 4. */
export const usaV14 = (c) => c.trilhas.some((t) => t.bloco === 'peca' && 'material_parametros' in t);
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
