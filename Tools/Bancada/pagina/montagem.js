// Bancada de Animação: as regras do JOGO para montar o herói armado (JavaScript puro, navegador e Node).
//
// Tradução de Client/Scripts/Game.Weapons.cs (HeroGearView.Show, UsePosture, TimingClip, MountShield) e de
// Client/Scripts/Items/WeaponLooks.cs (tabela aparencia.json, pegadas.json). Se o jogo mudar a regra, mude aqui também.

/** Item que é arma (DualWieldRules.IsWeapon: o modelo do catálogo é de WeaponRight). */
export const ehArma = (indice, id) => id !== null && indice.itens[id]?.slot === 'WeaponRight';
/** ItemCatalog.IsTwoHanded (lida pelo servidor da bancada do próprio ItemCatalog.cs). */
export const ehDuasMaos = (indice, id) => id !== null && indice.duas_maos.includes(Number(id));
/** DualWieldRules.IsPairableWeapon: as armas que vão na mão esquerda. */
export const vaiNaEsquerda = (indice, id) => id !== null && indice.mao_esquerda_armas.includes(Number(id));

// As posturas que o jogo escolhe pelo que está nas mãos, e não pela linha da arma (WeaponLooks.cs, constantes):
/** WeaponLooks.FistPosture: as duas mãos vazias (os socos). */
export const POSTURA_PUNHO = 'Punho';
/** WeaponLooks.ShieldPosture: escudo na esquerda e a mão direita vazia (só o soco de direita). */
export const POSTURA_ESCUDO = 'Escudo';
/**
 * WeaponLooks.CityLayer: NÃO é postura. É a camada que cobre a postura da arma enquanto ela está guardada na cidade
 * (parado, andar e correr de mãos vazias). Na camada, um nome que aponta para ele mesmo ("Hit": "Hit") é o clipe de base.
 */
export const CAMADA_CIDADE = 'Cidade';

/**
 * O que o jogo põe no herói para (direita, esquerda) — HeroGearView.Show. Ids numéricos ou nulo.
 * Devolve { direita: {modelo|null, pegada (chave de pegadas.json)|null(=a do arquivo), visivel},
 *           esquerdaArma: {modelo|null, pegada} | null, escudo: {modelo, inclinacao, visivel} | null, postura }
 */
export function montar(indice, direita, esquerda) {
  const ap = indice.aparencia;
  const look = direita !== null ? ap.armas[String(direita)] : undefined;
  const modelo = look ? look.modelo : null;
  // item sem linha na tabela (ou modelo que não abre): a espada e o encaixe do arquivo
  const dir = { visivel: direita !== null, modelo, pegada: modelo && look && indice.pegadas[look.pegada] ? look.pegada : null };
  // Duas armas (Diretor, 2026-12-09): arma na esquerda vai na mão esquerda (o espelho da pegada de uma mão)
  const leftWeapon = esquerda !== null && ehArma(indice, esquerda) ? esquerda : null;
  const pegadaEsq = ap.duas_armas?.pegada_esquerda || 'uma_mao_esquerda';
  const posturaDual = ap.duas_armas?.postura || 'Dual';
  let esquerdaArma = null;
  if (leftWeapon !== null) {
    const ll = ap.armas[String(leftWeapon)];
    esquerdaArma = { modelo: ll ? ll.modelo : null, pegada: pegadaEsq };
  }
  // A mesma ordem de HeroGearView.Show: nada nas duas mãos = "Punho"; direita vazia e a esquerda sem arma (um escudo) =
  // "Escudo"; arma nas duas = a de duas armas; senão a da linha da arma (só arma na esquerda: a de base)
  const postura = direita === null && esquerda === null ? POSTURA_PUNHO
    : direita === null && leftWeapon === null ? POSTURA_ESCUDO
    : leftWeapon !== null && direita !== null && ehArma(indice, direita) ? posturaDual
    : modelo && look ? look.postura : '';
  let escudo = null;
  if (esquerda !== null && leftWeapon === null) {
    const s = ap.escudos[String(esquerda)];
    if (s) escudo = {
      modelo: s.modelo,
      inclinacao: typeof s.inclinacao === 'number' ? s.inclinacao : ESCUDO.inclinacao,
      // a visão não mostra o que a regra proíbe: arma de duas mãos não vai com escudo
      visivel: !ehDuasMaos(indice, direita),
    };
  }
  return { direita: dir, esquerdaArma, escudo, postura };
}

/** res://Assets/Models/... -> endereço do servidor da bancada (/modelos/...). */
export const endereco = (res) => '/modelos/' + res.replace(/^res:\/\/Assets\/Models\//, '');

/**
 * Os clipes de postura nunca são pedidos pelo nome: são os valores das tabelas de "posturas". Um nome que aponta para ele
 * mesmo ("Hit": "Hit" na camada "Cidade") é o clipe de base e continua na lista dos nomes de sempre.
 */
export function clipesDePostura(aparencia) {
  const s = new Set();
  for (const tabela of Object.values(aparencia.posturas || {})) for (const [nome, v] of Object.entries(tabela)) for (const c of [].concat(v)) if (c !== nome) s.add(c);
  return s;
}

/**
 * A lista que a bancada mostra para uma postura: cada nome de sempre (os clipes que o jogo pede: Idle, Walk, Attack,
 * SkillSlash...) com o clipe que toca por trás dele — o primeiro candidato da tabela que o modelo tem, senão o de base
 * (HeroGearView.UsePosture). [{ nome, clipe }]
 * cidade (a arma guardada nas costas): a camada "Cidade" cobre a postura nos nomes que ela traz, como no jogo; os golpes,
 * habilidades e buffs seguem os da postura. A página não usa: ela não mostra a arma nas costas (ver LEIA.md).
 */
export function clipesDaPostura(aparencia, postura, clipesDoModelo, cidade = false) {
  const tem = new Set(clipesDoModelo);
  const dePostura = clipesDePostura(aparencia);
  const tabela = { ...((aparencia.posturas || {})[postura] || {}), ...(cidade ? (aparencia.posturas || {})[CAMADA_CIDADE] || {} : {}) };
  return clipesDoModelo.filter((c) => !dePostura.has(c)).map((nome) => {
    const cand = [].concat(tabela[nome] || []);
    const clipe = cand.find((c) => tem.has(c)) || nome;
    return { nome, clipe };
  });
}

/**
 * De que postura e por trás de que nome de sempre um clipe toca (para a lista "todos os clipes" e as medidas sem tela).
 * Um clipe pode estar em mais de uma tabela (AttackFist: "Punho" e "Escudo"; IdleFist: "Punho", "Escudo" e a camada
 * "Cidade"): vale a postura MONTADA (posturaMontada, de montar()) se ela traz o clipe; senão a primeira postura da
 * tabela; a camada "Cidade" só por último (não é postura). Nome que aponta para ele mesmo é o clipe de base, não conta.
 */
export function origemDoClipe(aparencia, clipe, posturaMontada = null) {
  const posturas = aparencia.posturas || {};
  const ordem = Object.keys(posturas).filter((p) => p !== CAMADA_CIDADE && p !== posturaMontada);
  if (posturaMontada && posturaMontada !== CAMADA_CIDADE && posturas[posturaMontada]) ordem.unshift(posturaMontada);
  if (posturas[CAMADA_CIDADE]) ordem.push(CAMADA_CIDADE);
  for (const postura of ordem) {
    for (const [nome, v] of Object.entries(posturas[postura])) if (nome !== clipe && [].concat(v)[0] === clipe) return { postura, nome };
  }
  return { postura: '', nome: clipe };
}

/**
 * O jogo toca este clipe com esta postura montada? Sim se o clipe é da própria postura; e sim também se é um clipe de base
 * (origem sem postura) cujo nome a postura montada NÃO troca: de mãos vazias a tabela "Punho" só troca Idle, Walk, Run,
 * Attack e Attack2, então Hit, Death e os golpes de habilidade tocam os de base. Attack de mãos vazias não: o jogo toca o
 * AttackFist. `origem` é o que origemDoClipe devolveu para a mesma postura montada.
 */
export function clipeTocaNaPostura(aparencia, clipe, posturaMontada, origem) {
  if ((origem.postura || '') === (posturaMontada || '')) return true;
  if (origem.postura) return false;
  const troca = ((aparencia.posturas || {})[posturaMontada] || {})[clipe];
  return troca === undefined || [].concat(troca)[0] === clipe;
}

/**
 * HeroGearView.TimingClip: o nome pelo qual o jogo pede o instante do golpe — o clipe de verdade, sem o sufixo da
 * postura (Attack2H -> Attack, Attack2H2 -> Attack2, Buff2H -> Buff). Fora da postura: o próprio nome.
 */
export function nomeDoTempo(postura, nome, clipe) {
  if (!postura || clipe === nome) return nome;
  if (clipe.endsWith(postura + '2')) return clipe.slice(0, -(postura.length + 1)) + '2';
  return clipe.endsWith(postura) ? clipe.slice(0, -postura.length) : clipe;
}

/**
 * Fração do clipe em que a arma acerta (Game.ImpactFraction): a própria do clipe de postura (seção "tempos"), senão a
 * regra compartilhada AnimationRules.ImpactFractionOf pelo nome do tempo (0,32; Golpe Furioso 0,50/1,2). Só para golpes,
 * habilidades e buff (os clipes que o jogo marca); nulo nos outros.
 */
export function impactoDe(indice, postura, nome, clipe) {
  if (!/^(Attack|Skill|Buff)/.test(nome)) return null;
  const proprio = postura && clipe !== nome ? indice.aparencia.tempos?.[clipe]?.impacto : undefined;
  if (typeof proprio === 'number') return { fracao: proprio, de: `tempos de aparencia.json (${clipe})` };
  const t = nomeDoTempo(postura, nome, clipe);
  const padrao = indice.impacto?.padrao ?? 0.32;
  return t === 'SkillRage' ? { fracao: 0.50 / 1.2, de: 'AnimationRules.ImpactFractionOf (SkillRage)' }
    : { fracao: padrao, de: 'AnimationRules.ImpactFraction' };
}

/** Trecho do rastro, só quando a tabela dá ("tempos" de aparencia.json). */
export function rastroDe(indice, postura, nome, clipe) {
  const r = postura && clipe !== nome ? indice.aparencia.tempos?.[clipe]?.rastro : undefined;
  return Array.isArray(r) && r.length === 2 ? r : null;
}

// Escudo no antebraço esquerdo (HeroGearView, constantes e MountShield)
export const ESCUDO = { ao_longo: 0.55, folga: 0.055, giro: 0, inclinacao: 45 };

/**
 * Suporte do escudo (HeroGearView.MountShield), em matrizes de linhas 4x4: calculado uma vez com o esqueleto em
 * repouso — centro do verso a 55% do cotovelo ao punho, 5,5 cm para fora do braço, o alto do escudo para o cotovelo e a
 * frente para fora do corpo. restWorld: mundo das juntas no repouso (rest dos nós); idx: nome -> junta; escala: a do
 * herói no jogo (1,8). Devolve a matriz local do escudo no osso LeftForeArm, SEM a inclinação no plano.
 */
export function suporteDoEscudo(restWorld, idx, escala, invFn, mulFn) {
  const at = (n) => { const m = restWorld[idx[n]]; return [m[3], m[7], m[11]]; };
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const unit = (a) => { const l = Math.hypot(...a); return a.map((x) => x / l); };
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const elbow = at('LeftForeArm'), wrist = at('LeftHand');
  const axis = unit(sub(elbow, wrist));
  const left = unit(sub(at('LeftArm'), at('RightArm')));
  const outward = unit(sub(left, axis.map((x) => x * dot(left, axis))));     // giro em volta do antebraço = 0 (ShieldRoll)
  const bx = cross(axis, outward).map((x) => x / escala), by = axis.map((x) => x / escala), bz = outward.map((x) => x / escala);
  const o = elbow.map((e, i) => e + (wrist[i] - e) * ESCUDO.ao_longo + outward[i] * (ESCUDO.folga / escala));
  // Basis(x, y, z) do Godot recebe COLUNAS
  const place = new Float64Array([bx[0], by[0], bz[0], o[0], bx[1], by[1], bz[1], o[1], bx[2], by[2], bz[2], o[2], 0, 0, 0, 1]);
  return mulFn(invFn(restWorld[idx.LeftForeArm]), place);
}

/** Giro do escudo no próprio plano (em volta de +Z, Vector3.Back do Godot), em graus. */
export function inclinacao(graus) {
  const r = (graus * Math.PI) / 180, c = Math.cos(r), s = Math.sin(r);
  return new Float64Array([c, -s, 0, 0, s, c, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);
}

/**
 * O que as contas da bancada medem para essa montagem: as armas (mão, pegada, forma) e que mão confere qual cabo.
 * Arma de duas mãos (pegada "duas_maos_*"): a mão esquerda é conferida no cabo da arma da direita, como medir_armas.py.
 * formas: { modelo -> forma da arma (contas.formaDaArma) }; arquivo: { local, forma } da espada do arquivo.
 */
export function montagemDasContas(indice, m, formas, arquivo, fromRows) {
  const armas = [], maos = [];
  if (m.direita.visivel) {
    const forma = m.direita.modelo ? formas[m.direita.modelo] : arquivo?.forma;
    const pegada = m.direita.pegada ? fromRows(indice.pegadas[m.direita.pegada].matriz) : arquivo?.local;
    if (forma && pegada) {
      armas.push({ mao: 'Right', pegada, forma });
      maos.push({ mao: 'Right', arma: 0 });
      if ((m.direita.pegada || '').startsWith('duas_maos')) maos.push({ mao: 'Left', arma: 0 });
    }
  }
  if (m.esquerdaArma) {
    const forma = m.esquerdaArma.modelo ? formas[m.esquerdaArma.modelo] : arquivo?.forma;
    const peg = indice.pegadas[m.esquerdaArma.pegada];
    if (forma && peg) {
      armas.push({ mao: 'Left', pegada: fromRows(peg.matriz), forma });
      maos.push({ mao: 'Left', arma: armas.length - 1 });
    }
  }
  return { armas, maos };
}
