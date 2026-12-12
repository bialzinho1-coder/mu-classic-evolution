// Bancada de Animação: os EFEITOS NO MESMO REGISTRO das medidas do golpe (rodada 8), em JavaScript puro (navegador e Node).
//
// O diagnóstico do rastro (rastro.js diagnosticar), do alvo e da rajada (rajada.js diagnosticarRajadas) continua dando os
// textos da tela; com a lista "med" ele também entrega as medidas cruas, dentro ou fora, na mesma passada (nenhuma conta a
// mais). Aqui elas viram registros no formato de perfis.js registros() (QUALITY_STANDARDS.md §1):
//   { metrica, nome, alvo, valor, unidade, esperado, tolerancia, classe, gravidade, estado, evidencia, sugestao,
//     origem_do_limite, provisorio, conta, nao_prova, data, ferramenta, grupo: 'efeito' }
// esperado e tolerância vêm SÓ do perfil de efeito (perfis/efeito_ataque_fisico.json), cada um com a fonte. "erro objetivo"
// só nos itens de CONTRATO (CONTRATO abaixo); em qualquer outro item o código rebaixa para "aviso técnico", diga o perfil o
// que disser: limite proposto pela bancada nunca é erro objetivo.
// F2-E0: cada registro de efeito declara a VELOCIDADE DO GOLPE em que foi medido (velocidade_do_golpe; tempo.js) e, nas
// medidas de tempo, em que tempo o valor está ("tempo": real na velocidade do golpe, ou do clipe a 1×). E o registro
// "rastro.no_jogo_hoje" confere o campo no_jogo_hoje do arquivo contra o estado do jogo CALCULADO (composicao.js
// rastroNoJogoHoje), quando quem mede passa a regra lida do código (op.rastroNoJogo: indice.rastro_no_jogo). É um campo
// de registro vencido, não uma medida do efeito: o perfil NÃO lhe dá valor esperado, então ele sai como "medida" (sem
// referência): mostra 1 ou 0 com a evidência, não conta como dentro nem fora e não muda o estado técnico da composição.

import { MEDIDA, dentro, contagem } from './perfis.js';
import { FPS } from './golpe.js';
import { diagnosticar } from './rastro.js';
import { diagnosticarRajadas } from './rajada.js';
import { diagnosticarClaroes } from './clarao.js';
import { diagnosticarPecas } from './peca.js';
import { conferirNoJogoHoje } from './composicao.js';
import { velocidadeDe } from './tempo.js';

export const FERRAMENTA_EFEITO = 'Tools/Bancada rodada 8 (pagina/efeitos_registro.js, rastro.js, rajada.js)';   // o clarão (clarao.js) entra pela mesma passada
/** Em que tempo está o valor de uma medida de tempo (o campo "tempo" do registro). */
export const TEMPO = { real: 'tempo real na velocidade do golpe', clipe: 'tempo do clipe a 1× (não usa a velocidade do golpe)',
  // F2-E3: a sobra da peça é contada na régua do clipe (como o fim_s do esperado), mas a peça de relógio "real_s" estica com o golpe
  clipe_v: 's do clipe com o golpe na velocidade do contexto (÷ v = s de tempo real); a peça de relógio "real_s" ocupa mais clipe quanto mais rápido o golpe' };
export const FORMATO_PERFIL_EFEITO = 'bancada-perfil-efeito';
/** Itens de contrato da composição: os únicos que podem ser "erro objetivo". */
export const CONTRATO = new Set(['efeito.ancoras_resolvem', 'efeito.janela_no_clipe', 'rajada.dispara', 'clarao.dispara', 'peca.aparece']);

/** O catálogo das medidas de efeito: nome, unidade, a conta e o que ela NÃO prova. */
export const METRICAS_EFEITO = {
  'efeito.ancoras_resolvem': { nome: 'Âncoras que não resolvem', unidade: 'âncoras', conta: 'quantas âncoras de tipo conhecido não dão ponto no herói montado (quadro 0), mais as de tipo desconhecido com efeito dependendo delas', naoProva: 'que a âncora está no lugar bonito' },
  'efeito.janela_no_clipe': { nome: 'Janela do rastro fora do clipe ou invertida', unidade: 'problemas', conta: '1 se início ou fim fora de 0–100%, mais 1 se o fim não vem depois do início', naoProva: 'que a janela é a certa para o golpe' },
  'rajada.dispara': { nome: 'Rajada que não dispara', unidade: 'problemas', conta: '1 se o evento não existe, o contato ou a âncora no alvo pedem o alvo ligado, falta a arma do contato, ou o disparo cai fora do clipe', naoProva: 'que a rajada aparece bem' },
  'efeito.lamina_da_arma': { nome: 'Armas na lâmina padrão', unidade: 'armas', conta: 'quantas armas das âncoras não têm malha e caíram no BladeAxis do jogo (0,1 a 1,0)', naoProva: 'que a lâmina padrão está errada' },
  'rastro.acerto_na_janela': { nome: 'Acerto fora da janela do rastro', unidade: '% do clipe', conta: 'quanto o acerto (fração do evento) fica antes do início ou depois do fim da janela; 0 = dentro', naoProva: 'que o rastro lê no acerto pela câmera do jogo' },
  'rastro.ponta_lenta': { nome: 'Ponta quase parada na janela', unidade: '% da janela', tempo: 'clipe', conta: 'parte da janela do rastro com a ponta da lâmina abaixo de LIMITES_EFEITO.ponta_lenta (m/s do jogo com o clipe a 1×, amostras de 1/120 s do clipe); o limiar é definido a 1×, por isso a velocidade do golpe não entra', naoProva: 'que o rastro é bonito; só que há trecho de fita quase parada' },
  'rastro.sobra': { nome: 'Rastro depois do fim do clipe', unidade: 's', tempo: 'real', conta: 'fim × duração ÷ v + persistência − duração ÷ v, em s de tempo real com o golpe a v× (0 se cabe); a 1×: fim × duração + persistência − duração', naoProva: 'como o jogo emenda o próximo golpe' },
  'rastro.no_jogo_hoje': { nome: 'Campo no_jogo_hoje diferente do jogo de hoje', unidade: 'divergências', conta: '1 se o no_jogo_hoje gravado na trilha difere do estado calculado (composicao.js rastroNoJogoHoje: habilidade pela regra de Game.Skills.cs StartSkillTrail; ataque normal pela regra de StartAttackTrails + o arquivo exportado do clipe); 0 se bate; sem valor se o estado não pôde ser calculado', naoProva: 'que o rastro aparece bem no jogo, nem que os valores do arquivo exportado são os desta composição (compare o sha256 em origem_bancada)' },
  'alvo.atravessa_antes': { nome: 'Lâmina entra no alvo antes do acerto', unidade: 'ms', tempo: 'clipe', conta: 'acerto − primeiro instante em que a parte que corta (0,35 à ponta) fica dentro do cilindro do alvo (0 se não entra antes); ms do clipe a 1×, como as medidas do golpe', naoProva: 'que o jogo mostra a lâmina dentro do monstro: o corpo do alvo é um cilindro' },
  'rajada.atraso': { nome: 'Rajada longe do acerto', unidade: 'ms', tempo: 'real', conta: '|disparo − acerto| ÷ v (ms de tempo real com o golpe a v×; a 1× = ms do clipe)', naoProva: 'que o impacto "sente" no quadro certo' },
  'rajada.longe_da_lamina': { nome: 'Rajada longe da lâmina', unidade: 'm', conta: 'menor distância do ponto de disparo à lâmina inteira (cabo à ponta) das armas do lado, no disparo', naoProva: 'que a rajada parece sair do golpe' },
  'rajada.fora_do_alvo': { nome: 'Rajada longe da superfície do alvo', unidade: 'm', conta: 'distância com sinal do ponto de disparo ao cilindro do alvo (negativo = dentro)', naoProva: 'que as partículas são vistas: ver o texto "sai do corpo"' },
  'rajada.sobra': { nome: 'Partículas depois do fim do clipe', unidade: 's', tempo: 'real', conta: 'disparo ÷ v + vida − duração ÷ v, em s de tempo real com o golpe a v× (0 se cabe); a 1×: disparo + vida − duração', naoProva: 'como fica a emenda com o próximo golpe no jogo' },
  'rajada.quantidade': { nome: 'Partículas da rajada', unidade: 'partículas', conta: 'quantidade da rajada', naoProva: 'o custo no jogo (o Godot desenha diferente)' },
  'rajada.tamanho_max': { nome: 'Maior partícula', unidade: 'm', conta: 'tamanho_max × max(1, tamanho_fim)', naoProva: 'que a partícula é grande demais para o olho' },
  'rajada.tamanho_min': { nome: 'Menor partícula', unidade: 'm', conta: 'tamanho_min', naoProva: 'que a partícula some no jogo (depende da câmera)' },
  // F2-E2: o clarão (só a luz). Saem só quando a composição tem um clarão ligado.
  'clarao.dispara': { nome: 'Clarão que não acende', unidade: 'problemas', conta: '1 se o evento não existe, a âncora não existe ou não resolve, a âncora no alvo pede o alvo ligado, ou o instante cai fora do clipe', naoProva: 'que a luz aparece bem (no jogo ela só existe nas qualidades Alto e Ultra)' },
  'clarao.atraso': { nome: 'Clarão longe do acerto', unidade: 'ms', tempo: 'real', conta: '|disparo − acerto| ÷ v (ms de tempo real com o golpe a v×; a 1× = ms do clipe)', naoProva: 'que o impacto "sente" no quadro certo' },
  'clarao.sobra': { nome: 'Luz acesa depois do fim do clipe', unidade: 's', tempo: 'real', conta: 'disparo ÷ v + t da última chave − duração ÷ v, em s de tempo real com o golpe a v× (0 se cabe)', naoProva: 'como fica a emenda com o próximo golpe no jogo' },
  'clarao.apaga_de_repente': { nome: 'Energia com que a luz some', unidade: 'energia', conta: 'o valor da última chave da curva de energia: depois dela a luz apaga de um quadro para o outro (0 = apagou aos poucos)', naoProva: 'que um corte seco é feio: pode ser a intenção' },
  'clarao.energia_max': { nome: 'Maior energia da luz', unidade: 'energia', conta: 'o maior valor das chaves da curva (os trechos linear e sai_cubica não passam das chaves)', naoProva: 'quanto a luz clareia a cena no jogo (depende do chão, da qualidade e do brilho de tela)' },
  'clarao.duracao_s': { nome: 'Duração da luz', unidade: 's', tempo: 'real', conta: 't da última chave da curva (s de tempo real desde o disparo; não muda com a velocidade do golpe)', naoProva: 'que a duração é a certa para o golpe' },
  // F2-E3: a peça (peca.js). A grade é a do rastro (1/120 s do clipe) dentro da vida da peça que cabe no clipe.
  'peca.aparece': { nome: 'Peça que não aparece', unidade: 'problemas', conta: '1 se a fonte não resolve (nome fora do catálogo, mão sem arma), a âncora não resolve, o disparo cai fora do clipe, uma curva tem relógio diferente do da peça, ou a peça tem algo que esta bancada conserva sem desenhar', naoProva: 'que a peça aparece bem: a malha da bancada é um substituto com as medidas nominais' },
  'peca.sobra': { nome: 'Peça na tela depois do fim do clipe', unidade: 's', tempo: 'clipe_v', conta: 'fim − duração do clipe, em s do clipe (0 se cabe); fim = disparo + duracao × v ("real_s") ou disparo + duracao × T ("fracao_clipe")', naoProva: 'como fica a emenda com o próximo golpe no jogo' },
  'peca.atravessa_heroi': { nome: 'Peça dentro do corpo do herói (aproximada)', unidade: 'fração da vida', conta: 'APROXIMADA: amostras da grade em que a lâmina da cópia (base a ponta) ou a esfera nominal da peça do catálogo entra no cilindro do herói (LIMITES_EFEITO.heroi_raio × heroi_altura de pagina/rastro.js, em pé na origem; números do código, não do perfil) ÷ amostras', naoProva: 'que a malha de verdade encosta no corpo: o herói é um cilindro e a peça do catálogo é uma esfera que cobre o miolo vazio; erra para mais em anel, arco e faixa centrados no herói (acusa sem a malha tocar o corpo)' },
  'peca.salto_no_laco': { nome: 'Curva que salta ao repetir', unidade: 'curvas', conta: 'quantas curvas com "repetir" têm o último valor diferente do primeiro; em angulo e giro só conta a diferença que não é múltipla de 360; no gradiente, a diferença de cor', naoProva: 'que o salto se vê: depende da velocidade e do que a curva controla' },
  'peca.velocidade_ponta_max': { nome: 'Maior velocidade da ponta da peça', unidade: 'm/s', tempo: 'real', conta: 'maior |Δ ponto| ÷ (Δt do clipe ÷ v) entre amostras vizinhas da grade, em m/s de tempo real; o ponto é a ponta da lâmina na cópia da arma e o pivô na peça do catálogo', naoProva: 'que a velocidade é a certa para o golpe' },
  'peca.voltas': { nome: 'Voltas da peça em órbita', unidade: 'voltas', conta: 'o ângulo da órbita desenrolado na grade (a soma das diferenças entre amostras vizinhas, cada uma levada para −180 a 180 graus), do início ao fim, ÷ 360', naoProva: 'voltas com mais de meia volta por amostra da grade (1/120 s do clipe) saem contadas a menos' },
  'peca.giro_voltas': { nome: 'Voltas da peça sobre si', unidade: 'voltas', conta: 'o mesmo com a curva do giro', naoProva: 'o mesmo limite da grade' },
  'peca.passa_na_camera': { nome: 'Peça entre a câmera e o herói (aproximada)', unidade: 'fração da vida', conta: 'APROXIMADA: amostras da grade em que a esfera nominal da peça (na cópia da arma, a esfera que tem a lâmina por diâmetro) corta o trecho da câmera do jogo ao peito do herói ÷ amostras; a câmera é a de Game.cs com o herói no rumo de base da bancada (peca.js CAMERA_DO_JOGO)', naoProva: 'o que tapa o herói no jogo: lá a câmera não gira com o herói e o rumo muda; a esfera nominal cobre o miolo vazio de anel, arco e faixa e erra para mais' },
  'peca.escala_arma': { nome: 'Tamanho da arma copiada', unidade: 'm por unidade da malha', conta: 'k = a média dos comprimentos das 3 colunas de mão × pegada, em m do jogo; a evidência traz as 3 colunas e a diferença entre a maior e a menor (0 = escala uniforme)', naoProva: 'que a cópia tem o tamanho da arma na mão no jogo (lá vale o nó da arma do CompositionRig)' },
  'efeito.soma_particulas': { nome: 'Soma das partículas', unidade: 'partículas', conta: 'soma das quantidades das rajadas ligadas contra o teto do desenho da bancada', naoProva: 'nada sobre o jogo: o teto é da bancada' },
  'artistico.efeito': { nome: 'Beleza e leitura do efeito', unidade: '', conta: 'só o olho do Diretor (aprovar, reprovar, nota em texto); a aparência final só no jogo', naoProva: '—' },
};

/**
 * Mede os efeitos da composição no clipe montado: { avisos (os textos de sempre), medidas: [{ metrica, valor, evidencia,
 * velocidade }], velocidade (a do golpe no contexto) }.
 * A mesma passada dos diagnósticos (diagnosticar + diagnosticarRajadas); mais o item artístico.
 * op.rastroNoJogo (opcional): a regra de quando o jogo liga rastro, como o servidor a leu (indice.rastro_no_jogo). Com
 * ela entra a conferência do campo no_jogo_hoje de cada rastro contra o estado calculado (medida sem referência + um aviso
 * de sev 0, informação, quando diverge); sem ela essa medida não sai.
 */
export function medirEfeitos(ctx, comp, op = {}) {
  const medidas = [], velocidade = velocidadeDe(ctx);
  const avisos = [...diagnosticar(ctx, comp, medidas), ...diagnosticarRajadas(ctx, comp, medidas), ...diagnosticarClaroes(ctx, comp, medidas), ...diagnosticarPecas(ctx, comp, medidas)];
  if (op.rastroNoJogo) for (const x of conferirNoJogoHoje(op.rastroNoJogo, comp)) {
    if (x.aviso) avisos.push(x.aviso);
    medidas.push({ metrica: 'rastro.no_jogo_hoje', valor: x.valor, evidencia: x.evidencia, velocidade });
  }
  medidas.push({ metrica: 'artistico.efeito', valor: null, evidencia: { quadro: null, pct: null, s: null }, velocidade });
  return { avisos, medidas, velocidade };
}

/** O perfil de efeito de um clipe: [nome, perfil] do primeiro perfil de efeito cujo clipes_padrao casa, ou [null, null]. */
export function perfilDeEfeito(todos, clipe) {
  for (const [nome, p] of todos) {
    if (p?.formato !== FORMATO_PERFIL_EFEITO) continue;
    try { if (new RegExp(p.aplica_a?.clipes_padrao ?? '$^').test(clipe)) return [nome, p]; } catch { /* padrão ruim: não casa */ }
  }
  return [null, null];
}

/** A entrada do perfil para uma medida (a mais específica: com trilha/lado igual, depois a geral) ou null. */
function entrada(perfil, m) {
  const metricas = perfil?.metricas;
  const lista = metricas && Object.hasOwn(metricas, m.metrica) ? metricas[m.metrica] : null;
  if (!lista) return null;
  const itens = Array.isArray(lista) ? lista : [lista];
  return itens.find((e) => ['trilha', 'lado'].every((k) => e[k] === undefined || e[k] === m.evidencia?.[k])) || null;
}

/**
 * Os registros dos efeitos (mesmo formato do golpe). alvo: { clipe, ..., composicao, revisao }. Classe: a do perfil, com a
 * trava do contrato (só CONTRATO pode ser "erro objetivo"); sem entrada com fonte: "medida" (só o valor).
 */
export function registrosDeEfeito(medidas, perfil, alvo, data) {
  return medidas.map((m) => {
    const cat = METRICAS_EFEITO[m.metrica] || { nome: m.metrica, unidade: '', conta: '—', naoProva: '—' };
    const e = entrada(perfil, m);
    const temFonte = !!(e && typeof e.fonte === 'string' && e.fonte);
    let classe = m.metrica.startsWith('artistico.') ? 'avaliação artística' : temFonte ? (e.classe || 'aviso técnico') : MEDIDA;
    let notaClasse = null;
    if (classe === 'erro objetivo' && !CONTRATO.has(m.metrica)) { classe = 'aviso técnico'; notaClasse = 'o perfil pedia "erro objetivo", mas só item de contrato pode ser: rebaixado para aviso técnico'; }
    const r = { metrica: m.metrica, nome: cat.nome, alvo, valor: m.valor, unidade: cat.unidade,
      esperado: classe === MEDIDA ? null : e?.esperado ?? null, tolerancia: classe === MEDIDA || !e ? null : (e.tolerancia ?? 0), classe, gravidade: null, estado: 'sem referência',
      evidencia: { ...m.evidencia, quadro: typeof m.evidencia?.s === 'number' ? Math.round(m.evidencia.s * FPS) : null }, sugestao: '', origem_do_limite: classe === MEDIDA ? null : e?.fonte ?? null, provisorio: classe === MEDIDA || !e ? null : e.provisorio === true,
      conta: cat.conta, nao_prova: cat.naoProva, data, ferramenta: FERRAMENTA_EFEITO, grupo: 'efeito',
      velocidade_do_golpe: m.velocidade ?? 1, tempo: cat.tempo ? TEMPO[cat.tempo] : null, ...(notaClasse ? { nota_classe: notaClasse } : {}) };
    if (classe === 'avaliação artística') { r.estado = 'só o Diretor'; r.esperado = e?.esperado ?? 'veredito do Diretor (aprovacoes.json)'; return r; }
    if (m.valor === null || m.valor === undefined) { r.estado = classe === MEDIDA ? 'sem referência' : 'sem valor'; return r; }
    if (classe === MEDIDA) return r;
    const d = dentro(m.valor, e.esperado, e.tolerancia);
    if (d === null) return r;
    r.estado = d ? 'dentro' : 'fora';
    r.gravidade = d ? 0 : classe === 'erro objetivo' ? 2 : 1;
    if (!d) r.sugestao = e.sugestao || '';
    return r;
  });
}

/** Golpe + efeitos numa lista só, com a mesma contagem (perfis.js contagem). */
export function juntar(golpe, efeito) {
  const registros = [...golpe.map((r) => ({ ...r, grupo: r.grupo || 'golpe' })), ...efeito];
  return { registros, contagem: contagem(registros) };
}

/** A chave de um registro para comparar versões: métrica + trilha/lado/arma/junta. */
export const chaveDoRegistro = (r) => [r.metrica, r.evidencia?.trilha, r.evidencia?.lado, r.evidencia?.arma, r.evidencia?.junta].filter((x) => x !== undefined && x !== null).join('|');
/** Quanto o valor passa do esperado (0 = dentro; null = sem como dizer). */
export function excesso(r) {
  if (typeof r.valor !== 'number' || !r.esperado || typeof r.esperado !== 'object') return null;
  const tol = typeof r.tolerancia === 'number' ? r.tolerancia : 0;
  if (typeof r.esperado.valor === 'number') return Math.max(0, Math.abs(r.valor - r.esperado.valor) - tol);
  let x = 0;
  if (typeof r.esperado.min === 'number') x = Math.max(x, r.esperado.min - tol - r.valor);
  if (typeof r.esperado.max === 'number') x = Math.max(x, r.valor - r.esperado.max - tol);
  return Math.max(0, x);
}
