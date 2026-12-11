// Bancada de Animação: TEMPO REAL × TEMPO DO CLIPE (F2-E0), em JavaScript puro (navegador e Node).
//
// O jogo toca o golpe mais depressa ou mais devagar conforme a velocidade de ataque (AnimationRules.ActionSpeed, de
// MinActionSpeed a MaxActionSpeed; no cliente é o SpeedScale do AnimationPlayer). A VELOCIDADE DO GOLPE v é esse fator:
// em 1 s de tempo real passam v segundos do clipe.
//     s_real = s_clipe ÷ v            s_clipe = s_real × v
//
// O que a composição dá em FRAÇÃO DO CLIPE (janela do rastro, acerto, "em" da rajada) e o atraso_s da rajada (s do clipe
// a 1×) ANDAM com o clipe: no tempo do clipe não mudam; no tempo real ficam ÷ v.
// O que ela dá em SEGUNDOS DE TEMPO REAL (persistência do rastro, vida das partículas) NÃO anda com o clipe: no tempo real
// não muda; no tempo do clipe fica × v. As partículas voam no tempo real (velocidade em m/s, gravidade em m/s²).
//
// As contas da bancada continuam todas função do tempo do clipe (determinísticas): a velocidade só entra nestas duas
// conversões. v = 1 (o padrão) dá exatamente os números de antes: x × 1 e x ÷ 1 são exatos em ponto flutuante.
// Não há limite de faixa aqui: a conta vale para qualquer v > 0. A faixa que o JOGO usa vem do índice do servidor
// (servir.py velocidade_do_golpe, lida de AnimationRules.cs) e só serve para avisar quando v fica fora dela.

/** Sem velocidade dita, o golpe está a 1× (tempo do clipe = tempo real). */
export const VELOCIDADE_PADRAO = 1;

/** null se v serve como velocidade do golpe (número finito maior que 0); senão o texto do erro. */
export const erroDeVelocidade = (v) => (typeof v === 'number' && Number.isFinite(v) && v > 0 ? null : 'velocidade do golpe: número maior que 0 (1 = o clipe a 1×)');

/** v conferida (lança se não serve); undefined ou null = a padrão. */
export function conferirVelocidade(v) {
  if (v === undefined || v === null) return VELOCIDADE_PADRAO;
  const erro = erroDeVelocidade(v);
  if (erro) throw new Error(erro);
  return v;
}

/** A velocidade do golpe de um contexto de clipe montado (rastro.js contexto); contexto sem o campo = 1. */
export const velocidadeDe = (ctx) => (typeof ctx?.velocidade === 'number' ? ctx.velocidade : VELOCIDADE_PADRAO);

/** Quantos segundos do CLIPE passam em sReal segundos de tempo real, com o golpe a v×. */
export const paraClipe = (sReal, v = VELOCIDADE_PADRAO) => sReal * v;
/** Quantos segundos de TEMPO REAL dura um trecho de sClipe segundos do clipe, com o golpe a v×. */
export const paraReal = (sClipe, v = VELOCIDADE_PADRAO) => sClipe / v;

/** "1×", "1,8×", "0,85×". */
export const textoDaVelocidade = (v) => `${String(Math.round(v * 1000) / 1000).replace('.', ',')}×`;

/**
 * A faixa de velocidade do golpe que o jogo usa, como o servidor a leu do código (indice.velocidade_do_golpe:
 * { min, max, origem }), ou null se o índice não a traz.
 */
export function faixaDoJogo(indice) {
  const f = indice?.velocidade_do_golpe;
  return f && erroDeVelocidade(f.min) === null && erroDeVelocidade(f.max) === null && f.min <= f.max ? { min: f.min, max: f.max, origem: f.origem || '' } : null;
}
/** O aviso (texto) quando v fica fora da faixa do jogo; null se está dentro ou se a faixa não é conhecida. */
export function foraDaFaixa(v, faixa) {
  if (!faixa || (v >= faixa.min && v <= faixa.max)) return null;
  return `a velocidade ${textoDaVelocidade(v)} fica fora da faixa que o jogo usa (${textoDaVelocidade(faixa.min)} a ${textoDaVelocidade(faixa.max)}${faixa.origem ? '; ' + faixa.origem : ''})`;
}
