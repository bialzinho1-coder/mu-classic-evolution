// Bancada de Animação: a CURVA de um valor no tempo (F2-E2), em JavaScript puro (navegador e Node). Só conta: sem tela,
// sem three.js, sem arquivo. O adaptador do jogo repete esta conta em CompositionMath.cs (Curve) e o teste em C# confere
// os dois pelo grupo "curvas" de Tools/Efeitos/TesteComposicao/esperado.json.
//
// A forma no arquivo da composição (LEIA.md, "A CURVA"):
//     { "tempo": "real_s", "chaves": [[t, v], [t, v, "sai_cubica"], …] }
//   t      s de TEMPO REAL desde o disparo (não anda com a velocidade do golpe); estritamente crescente
//   v      o valor naquele instante (a unidade é de quem usa a curva: no clarão, a energia da luz)
//   forma  terceiro elemento, opcional: vale para o trecho que COMEÇA naquela chave; "linear" (padrão) ou "sai_cubica"
// Antes da primeira chave vale o valor dela; depois da última, o da última (a curva não extrapola).
// A peça da F2-E3 usa a mesma forma, com mais um campo ("repetir": laço) e dois relógios; por isso o módulo não sabe nada
// de clarão nem de peça. O relógio é de quem usa a curva: aqui u é só um número na mesma unidade do t das chaves.

/** As formas de trecho que esta bancada desenha. Outro nome: a trilha é conservada e não desenhada (composicao.js). */
export const FORMAS = ['linear', 'sai_cubica'];
/** O relógio da curva que esta bancada desenha. No clarão, "fracao_clipe" é forma reservada (conservada no arquivo e ainda não desenhada); na peça é relógio (RELOGIOS). */
export const TEMPOS = ['real_s'];
export const TEMPO_PADRAO = 'real_s';
export const TEMPOS_RESERVADOS = ['fracao_clipe'];
/** Faixas de FORMATO da curva (o que o arquivo aceita; não são limites de qualidade): t em s reais e quantas chaves. */
export const FAIXA_DA_CURVA = { t_min: 0, t_max: 5, chaves_min: 1, chaves_max: 32 };

/**
 * O valor da curva em u (s de tempo real desde o disparo). chaves: [[t, v, forma?], …] com t estritamente crescente e
 * pelo menos uma chave (quem chama já conferiu: composicao.js validar).
 *   u ≤ t da primeira → v da primeira;   u ≥ t da última → v da última;
 *   senão, no trecho i (tᵢ ≤ u < tᵢ₊₁):  x = (u − tᵢ) ÷ (tᵢ₊₁ − tᵢ)
 *       f = x                                    ("linear")
 *       f = 1 − (1 − x)·(1 − x)·(1 − x)          ("sai_cubica": o produto nessa ordem, sem potência)
 *       valor = vᵢ + (vᵢ₊₁ − vᵢ)·f
 * Forma que não é "sai_cubica" conta como linear aqui (a trilha com forma desconhecida nem chega a ser desenhada).
 */
export function curva(chaves, u) {
  if (!Array.isArray(chaves) || chaves.length === 0) throw new Error('a curva pede pelo menos uma chave');
  const n = chaves.length - 1;
  if (u <= chaves[0][0]) return chaves[0][1];
  if (u >= chaves[n][0]) return chaves[n][1];
  let i = 0;
  while (i < n - 1 && u >= chaves[i + 1][0]) i++;
  const a = chaves[i], b = chaves[i + 1];
  const x = (u - a[0]) / (b[0] - a[0]);
  const f = a[2] === 'sai_cubica' ? 1 - (1 - x) * (1 - x) * (1 - x) : x;
  return a[1] + (b[1] - a[1]) * f;
}

/** O t da última chave (s de tempo real): quanto a curva dura desde o disparo. */
export const duracaoDaCurva = (chaves) => chaves[chaves.length - 1][0];
/**
 * O maior valor da curva. Os dois trechos conhecidos são monótonos (f vai de 0 a 1 sem voltar), então o máximo está numa
 * chave: basta olhar as chaves.
 */
export const maximoDaCurva = (chaves) => chaves.reduce((m, k) => Math.max(m, k[1]), -Infinity);
/** O valor na última chave: com o que a curva termina (no clarão, a energia com que a luz some). */
export const valorFinal = (chaves) => chaves[chaves.length - 1][1];
// ==== F2-E3 (formato 1.3): o laço ("repetir") e o gradiente de cor ==========================================================
/** Os relógios que a PEÇA usa (peca.js): "real_s" como o clarão, ou "fracao_clipe" (fração do clipe desde o disparo). */
export const RELOGIOS = ['real_s', 'fracao_clipe'];
/** Faixa de FORMATO do t das chaves no relógio "fracao_clipe" (no "real_s" vale FAIXA_DA_CURVA: 0 a 5 s). */
export const FAIXA_DA_FRACAO = { t_min: 0, t_max: 2 };
/** O período do laço: t da última chave − t da primeira (tem de ser maior que 0 para a curva poder repetir). */
export const periodo = (chaves) => chaves[chaves.length - 1][0] - chaves[0][0];
/**
 * O u dentro da curva com laço (contrato F2-E3, conta 3). Com P = tₙ − t₀:
 *     se u > tₙ:   k = floor((u − t₀) ÷ P)   e   u' = u − k·P
 *     senão        u' = u
 * Antes da primeira chave não há laço para trás (vale a primeira chave, como sempre). Em u = tₙ exato vale a última
 * chave; logo depois a curva recomeça da primeira.
 */
export function uNoLaco(chaves, u) {
  const n = chaves.length - 1, t0 = chaves[0][0], tn = chaves[n][0];
  if (!(u > tn)) return u;
  const P = tn - t0;
  if (!(P > 0)) throw new Error('a curva com "repetir" pede período maior que 0 (pelo menos duas chaves)');
  const k = Math.floor((u - t0) / P);
  return u - k * P;
}
/** O valor da curva em u, com ou sem laço: curva(chaves, u') com o u' de uNoLaco quando repetir é true. */
export const curvaEm = (chaves, u, repetir = false) => curva(chaves, repetir === true ? uNoLaco(chaves, u) : u);
/** "#rrggbb" → [r, g, b] de 0 a 1, cada canal byte ÷ 255 (a leitura do gradiente). */
export const canaisDoHex = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16) / 255);
/**
 * O GRADIENTE em u (contrato F2-E3, conta 4): chaves [[t, "#rrggbb", forma?], …]; a curva aplicada a cada canal com as
 * mesmas chaves, formas e laço. Devolve [r, g, b] de 0 a 1.
 */
export function gradiente(chaves, u, repetir = false) {
  const cor = chaves.map((k) => canaisDoHex(k[1]));
  return [0, 1, 2].map((c) => curvaEm(chaves.map((k, i) => (k.length === 3 ? [k[0], cor[i][c], k[2]] : [k[0], cor[i][c]])), u, repetir));
}

/** As chaves de uma CURVA do arquivo ({ tempo?, chaves }), ou null se não é uma lista. */
export const chavesDe = (c) => (c && Array.isArray(c.chaves) ? c.chaves : null);
