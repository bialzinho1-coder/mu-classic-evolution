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
// A mesma forma vai servir à peça da F2-E3; por isso o módulo não sabe nada de clarão.

/** As formas de trecho que esta bancada desenha. Outro nome: a trilha é conservada e não desenhada (composicao.js). */
export const FORMAS = ['linear', 'sai_cubica'];
/** O relógio da curva que esta bancada desenha. "fracao_clipe" é nome reservado para a F2-E3 (conservado, não desenhado). */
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
/** As chaves de uma CURVA do arquivo ({ tempo?, chaves }), ou null se não é uma lista. */
export const chavesDe = (c) => (c && Array.isArray(c.chaves) ? c.chaves : null);
