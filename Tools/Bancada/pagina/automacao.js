// Bancada de Animação: os comandos da RODADA 8 em window.bancada (registro de golpe + efeitos, captura de quadros, folha de
// quadros, versões da composição, estado derivado e o ciclo em ensaio). Fora de app.js para não engordá-lo; nada aqui roda
// por quadro: só quando um comando é chamado.
//
// O que a captura NÃO prova: a aparência final só se aprova no jogo (outra luz, outro desenho de partícula, a mistura entre
// clipes do Godot, a câmera real com o mapa atrás). A captura é da vista 3D da bancada, com as contas da bancada.

import * as C from './composicao.js';
import { FPS } from './golpe.js';
import { registrosDeEfeito, perfilDeEfeito, juntar } from './efeitos_registro.js';
import { ciclo as cicloPuro, textoDoCiclo } from './ciclo.js';
import { diferenca, textoDaDiferenca, estadoDaComposicao, revisaoAprovada, versaoDasRegras } from './versoes.js';
import { vistaDoLado } from './vista.js';

export const NAO_PROVA = 'a aparência final só se aprova no jogo: outra luz, outro desenho de partícula, a mistura de clipes do Godot e a câmera com o mapa atrás. A captura é a vista 3D da bancada.';
export const VISTAS = ['atual', 'livre', 'jogo', 'perto', 'frente', 'lado', 'esq', 'dir', 'costas'];
const NOME = /^[A-Za-z0-9_-]{1,80}$/;
/** pasta de gravação a mais (Entrega 4): só saida/godot/<nome da composição>/ */
const PASTA = /^godot\/[A-Za-z0-9_-]{1,60}$/;
/** uma câmera dada (a do pedido ao Godot): { posicao, alvo, fov_vertical_graus } nos eixos da composição, m do jogo */
const ehCamera = (v) => !!v && typeof v === 'object' && [v.posicao, v.alvo].every((x) => Array.isArray(x) && x.length === 3 && x.every(Number.isFinite))
  && Number.isFinite(v.fov_vertical_graus) && v.fov_vertical_graus > 1 && v.fov_vertical_graus < 179;
const hoje = () => new Date().toISOString().slice(0, 10);
const json = async (url) => { const r = await fetch(url, { cache: 'no-store' }); const d = await r.json().catch(() => ({})); if (!r.ok) throw new Error(d.erro || `erro ${r.status}`); return d; };
const post = async (url, corpo) => {
  const r = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) });
  const d = await r.json().catch(() => ({}));
  if (!r.ok) return { ok: false, erro: d.erro || `erro ${r.status}`, ...(r.status === 423 ? { travada: true } : {}) };
  return { ok: true, ...d };
};

/**
 * A: { renderer, camera, controls, canvas, scene, giro, Box3, estado() -> { n, quadro, duracao, t, tocando }, irPara(k), pausa(), tocar(),
 *      esconderDiagnostico() -> volta(), poeCamera(modo),
 *      vista(qual), modo() -> 'livre'|'jogo'|'perto', desenharAgora() (render síncrono), redimensiona(), F, Gp }
 */
export function criarAutomacao(A) {
  const cache = {};
  const perfil = async (nome) => { if (!(nome in cache)) cache[nome] = await json('/perfil/' + encodeURIComponent(nome)); return cache[nome]; };
  async function perfilEfeito(clipe) {
    const l = await json('/perfis.json');
    const todos = [];
    for (const n of l.perfis) { const p = await perfil(n); if (p.formato === 'bancada-perfil-efeito') todos.push([n, p]); }
    return perfilDeEfeito(todos, clipe);
  }
  async function regrasDe(nomePerfil, nomeEf) {
    const v = { regras_do_jogo: (await perfil('regras_do_jogo')).versao ?? 1 };
    if (nomePerfil) v[nomePerfil] = (await perfil(nomePerfil)).versao ?? 1;
    if (nomeEf) v[nomeEf] = (await perfil(nomeEf)).versao ?? 1;
    return versaoDasRegras(v);
  }

  /** golpe + efeitos (a composição ativa) numa lista, com a mesma contagem e o estado derivado. */
  async function medidas() {
    const g = await A.Gp.medidas();
    if (!g.ok) return g;
    const c = A.F.atual();
    if (!c || !A.F.ativa()) return { ...g, perfil_efeito: null, nota: 'sem composição ativa neste clipe: só o golpe' };
    const [nomeEf, pEf] = await perfilEfeito(c.clipe);
    const extra = { composicao: c.nome, revisao: c.revisao ?? null };
    const golpe = g.registros.map((r) => ({ ...r, alvo: { ...r.alvo, ...extra } }));
    const ef = registrosDeEfeito(A.F.medidasEfeito() || [], pEf, { ...golpe[0]?.alvo }, hoje());
    const j = juntar(golpe, ef);
    const regras = await regrasDe(g.perfil, nomeEf);
    const aprov = await json('/aprovacoes.json');
    // a velocidade do golpe em que os EFEITOS foram medidos (o golpe é sempre do clipe a 1×); fora de 1× o estado diz
    const v = A.F.velocidadeDoGolpe();
    const estado = estadoDaComposicao(c.nome, c.revisao ?? 1, aprov, j.contagem, regras);
    if (v !== 1) estado.texto += ` Efeitos medidos com o golpe a ${String(v).replace('.', ',')}× (o golpe, a 1×).`;
    return { ok: true, composicao: c.nome, revisao: c.revisao ?? null, velocidade_do_golpe: v, perfil: g.perfil, perfil_efeito: nomeEf, regras, contagem: j.contagem, fases: g.fases, registros: j.registros,
      estado };
  }

  // ---- captura -------------------------------------------------------------------------------------------------------------
  /** o que a captura muda e tem de voltar: câmera, quadro, tocando/pausado, densidade de pixels (o VALOR de antes) */
  function guardaCamera() {
    return { modo: A.modo(), pos: A.camera.position.clone(), alvo: A.controls.target.clone(), quadro: A.estado().quadro,
      tocando: !!A.estado().tocando, pixel: A.renderer.getPixelRatio(), fov: A.camera.fov };
  }
  function repoe(g) {
    if (A.camera.fov !== g.fov) { A.camera.fov = g.fov; A.camera.updateProjectionMatrix(); }
    if (g.modo === 'livre') { A.poeCamera('livre'); A.camera.position.copy(g.pos); A.controls.target.copy(g.alvo); A.camera.lookAt(g.alvo); A.controls.update(); }
    else A.poeCamera(g.modo);
    A.irPara(g.quadro);
    if (g.tocando) A.tocar();
  }
  const V3 = (p) => new A.camera.position.constructor(p[0], p[1], p[2]).applyQuaternion(A.giro.quaternion);   // eixos da composição → mundo
  /** põe uma câmera { posicao, alvo, fov_vertical_graus } dos eixos da composição no mundo da página (desfaz nada: só gira) */
  function poeCameraDada(cam) {
    A.poeCamera('livre');
    A.giro.updateMatrixWorld(true);
    if (A.camera.fov !== cam.fov_vertical_graus) { A.camera.fov = cam.fov_vertical_graus; A.camera.updateProjectionMatrix(); }
    A.controls.target.copy(V3(cam.alvo));
    A.camera.position.copy(V3(cam.posicao));
    A.camera.lookAt(A.controls.target); A.controls.update();
  }
  /** "lado" com composição ativa e alvo na tela: enquadra herói + alvo + o caminho do rastro e da rajada (vista.js vistaDoLado) */
  function enquadraLado() {
    A.vista('dir');
    const boneco = A.scene.getObjectByName('Bancada_Alvo');
    if (!A.F.ativa() || !boneco?.visible) return 'lado (sem alvo na tela: vista do lado direito padrão)';
    const v = vistaDoLado({ fov: A.camera.fov, aspecto: A.camera.aspect, alvo: A.F.atual()?.alvo });
    poeCameraDada(v);
    return v.como;
  }
  function poeVista(v) {
    if (ehCamera(v)) { poeCameraDada(v); return 'câmera dada (eixos da composição, m do jogo)'; }
    if (v === 'atual') return 'atual';
    if (v === 'livre' || v === 'jogo' || v === 'perto') { A.poeCamera(v); return v; }
    if (v === 'lado') return enquadraLado();
    A.vista(v);
    const boneco = A.scene.getObjectByName('Bancada_Alvo');
    if (v === 'frente' && boneco?.visible) {             // de frente, o alvo tapa o herói: sobe a câmera por cima dele (40°)
      const V = A.camera.position.constructor, alvo = A.controls.target, off = A.camera.position.clone().sub(alvo);
      const L = off.length() * 1.6, frente = off.clone().setY(0).normalize(), el = (40 * Math.PI) / 180;
      A.camera.position.copy(alvo).addScaledVector(frente, L * Math.cos(el)).add(new V(0, L * Math.sin(el), 0));
      A.camera.lookAt(alvo); A.controls.update();
      return 'frente (do alto, 40°, por cima do alvo)';
    }
    return v;
  }
  const confere = (quadro, vista) => {
    const n = A.estado().n;
    if (!n) return 'nenhum clipe na tela';
    if (quadro !== undefined && !(Number.isInteger(quadro) && quadro >= 0 && quadro < n)) return `quadro: inteiro de 0 a ${n - 1}`;
    if (!VISTAS.includes(vista) && !ehCamera(vista)) return `vista: ${VISTAS.join(', ')} (lado = do lado direito do herói) ou { posicao, alvo, fov_vertical_graus }`;
    return null;
  };
  /** desenha o quadro k na vista e devolve o canvas 3D (já desenhado, no mesmo passo: sem preserveDrawingBuffer) */
  async function desenha(k) {
    A.irPara(k);
    await Promise.resolve();               // os microtasks do quadro (malha, vídeo) antes do desenho
    A.desenharAgora();
    return A.canvas;
  }
  async function gravarPng(nome, png, pasta) {
    if (!NOME.test(nome || '')) return { ok: false, erro: 'nome: 1 a 80 letras sem acento, números, _ ou -' };
    if (pasta !== undefined && !PASTA.test(pasta)) return { ok: false, erro: 'pasta: só "godot/<nome da composição>"' };
    return post('/captura', pasta === undefined ? { nome, png } : { nome, png, pasta });
  }
  /** largura e altura pedidas (px; de 120 a 1600) ou o erro */
  const tamanhoPedido = (op, w0, h0) => {
    const w = Math.round(op.largura ?? w0), h = Math.round(op.altura ?? h0);
    return w >= 120 && w <= 1600 && h >= 120 && h <= 1600 ? { w, h } : null;
  };

  /**
   * { quadro, vista (nome ou { posicao, alvo, fov_vertical_graus } nos eixos da composição), largura?, altura?, gravar, nome,
   *   pasta? ("godot/<composição>"), pontos? ({ id: [x,y,z] } eixos da composição) } → { ok, quadro, vista, largura, altura,
   *   tela? (os pontos projetados pela câmera real), png | arquivo, nao_prova }
   */
  async function capturar(op = {}) {
    const vista = op.vista ?? 'atual', erro = confere(op.quadro, vista);
    if (erro) return { ok: false, erro };
    if (op.gravar && !NOME.test(op.nome || '')) return { ok: false, erro: 'gravar pede nome: 1 a 80 letras sem acento, números, _ ou -' };
    const tam = op.largura !== undefined || op.altura !== undefined ? tamanhoPedido(op, A.canvas.width, A.canvas.height) : 'tela';
    if (!tam) return { ok: false, erro: 'largura e altura: de 120 a 1600 px' };
    const g = guardaCamera(), k = op.quadro ?? g.quadro;
    A.pausa();
    const volta = op.diagnostico ? () => {} : A.esconderDiagnostico();       // padrão: sem medidor de ângulos nem linhas do golpe
    let png, como, largura, altura, tela;
    try {
      if (tam !== 'tela') { A.renderer.setPixelRatio(1); A.renderer.setSize(tam.w, tam.h, false); A.camera.aspect = tam.w / tam.h; A.camera.updateProjectionMatrix(); }
      como = poeVista(vista); png = (await desenha(k)).toDataURL('image/png'); largura = A.canvas.width; altura = A.canvas.height;
      if (op.pontos && typeof op.pontos === 'object') {          // a projeção pela câmera REAL do three.js (prova que é a do pedido)
        tela = {};
        for (const [id, p] of Object.entries(op.pontos)) {
          if (!(Array.isArray(p) && p.length === 3 && p.every(Number.isFinite))) { tela[id] = null; continue; }
          const v = V3(p).project(A.camera);
          tela[id] = v.z > 1 ? null : [(v.x * 0.5 + 0.5) * largura, (-v.y * 0.5 + 0.5) * altura];
        }
      }
    } finally {
      volta();
      if (tam !== 'tela') { A.renderer.setPixelRatio(g.pixel); A.redimensiona(); }
      repoe(g);
    }
    const out = { ok: true, quadro: k, vista, enquadramento: como, diagnostico: !!op.diagnostico, largura, altura, ...(tela ? { tela } : {}), nao_prova: NAO_PROVA };
    if (!op.gravar) return { ...out, png };
    const r = await gravarPng(op.nome, png, op.pasta);
    return r.ok ? { ...out, arquivo: r.arquivo, bytes: r.bytes } : r;
  }

  /** Os quadros padrão da folha: início, início da execução, acerto, fim da execução, pose segurada (meio), fim. */
  async function quadrosPadrao() {
    const g = await A.Gp.medidas(), n = A.estado().n, T = A.estado().duracao, Q = (s) => Math.max(0, Math.min(n - 1, Math.round(s * FPS)));
    const F = g.ok ? g.fases : null, ac = g.ok ? g.registros.find((r) => r.metrica === 'regra.acerto_antes_do_corte')?.evidencia?.s ?? null : null;
    const out = [{ quadro: 0, rotulo: 'início' }];
    if (F?.ok) out.push({ quadro: Q(F.inicio), rotulo: 'início da execução' });
    if (ac !== null) out.push({ quadro: Q(ac), rotulo: 'acerto' });
    if (F?.ok) out.push({ quadro: Q(F.fim), rotulo: 'fim da execução' });
    if (F?.segurada) out.push({ quadro: Q((F.segurada.inicio + F.segurada.fim) / 2), rotulo: 'pose segurada' });
    out.push({ quadro: n - 1, rotulo: 'fim' });
    return { quadros: out, fases: F, acerto: ac, T };
  }
  function faseDo(k, F, ac) {
    const s = k / FPS;
    if (!F?.ok) return 'sem fases';
    if (s < F.inicio - 1e-6) return 'antecipação';
    if (s <= F.fim + 1e-6) return 'execução';
    if (F.segurada && s >= F.segurada.inicio - 1e-6 && s <= F.segurada.fim + 1e-6) return 'recuperação (pose segurada)';
    return 'recuperação';
  }
  const pctTxt = (x) => `${(Math.round(x * 10) / 10).toFixed(1).replace('.', ',')}%`;
  /** "quadro 8 (33,3%) · acerto em 32,0%": o quadro mais perto do acerto, sem dizer que o acerto é o % do quadro */
  function rotuloDo(q, pd) {
    const pct = (Math.min(q.quadro / FPS, pd.T) / pd.T) * 100;
    const doAcerto = pd.acerto !== null && Math.round(pd.acerto * FPS) === q.quadro;
    const r = q.rotulo && q.rotulo !== 'acerto' ? ' · ' + q.rotulo : '';
    return `quadro ${q.quadro} (${pctTxt(pct)})${r}${doAcerto ? ` · acerto em ${pctTxt((pd.acerto / pd.T) * 100)}` : ''}`;
  }

  /** { quadros?: [k...], vista, largura, altura, gravar, nome } → uma imagem com os quadros lado a lado, número e fase em cada. */
  async function folhaDeQuadros(op = {}) {
    const vista = op.vista ?? 'lado';                         // na vista do jogo o herói tem ~40 px: o padrão é o lado
    if (!VISTAS.includes(vista) && !ehCamera(vista)) return { ok: false, erro: `vista: ${VISTAS.join(', ')} ou { posicao, alvo, fov_vertical_graus }` };
    if (!A.estado().n) return { ok: false, erro: 'nenhum clipe na tela' };
    const pd = await quadrosPadrao();
    let lista = pd.quadros;
    if (op.quadros !== undefined) {
      if (!Array.isArray(op.quadros) || !op.quadros.length || op.quadros.length > 12) return { ok: false, erro: 'quadros: lista de 1 a 12 números de quadro' };
      for (const k of op.quadros) { const e = confere(k, vista); if (e) return { ok: false, erro: e }; }
      lista = op.quadros.map((k) => ({ quadro: k, rotulo: '' }));
    }
    if (op.gravar && !NOME.test(op.nome || '')) return { ok: false, erro: 'gravar pede nome: 1 a 80 letras sem acento, números, _ ou -' };
    const tam = tamanhoPedido(op, 420, 420);
    if (!tam) return { ok: false, erro: 'largura e altura: de 120 a 1600 px por quadro' };
    const { w, h } = tam;
    const g = guardaCamera();
    A.pausa();
    const volta = op.diagnostico ? () => {} : A.esconderDiagnostico();
    let como;
    const folha = document.createElement('canvas'), faixa = 46;
    folha.width = w * lista.length; folha.height = h + faixa;
    const ctx = folha.getContext('2d');
    ctx.fillStyle = '#121418'; ctx.fillRect(0, 0, folha.width, folha.height);
    try {
      A.renderer.setPixelRatio(1); A.renderer.setSize(w, h, false); A.camera.aspect = w / h; A.camera.updateProjectionMatrix();
      como = poeVista(vista);
      for (const [i, q] of lista.entries()) {
        ctx.drawImage(await desenha(q.quadro), 0, 0, w, h, i * w, faixa, w, h);
        ctx.fillStyle = '#ece6d8'; ctx.font = '600 15px system-ui, sans-serif';
        ctx.fillText(rotuloDo(q, pd), i * w + 8, 19);
        ctx.fillStyle = '#d9a441'; ctx.font = '13px system-ui, sans-serif';
        ctx.fillText(faseDo(q.quadro, pd.fases, pd.acerto), i * w + 8, 38);
        if (i) { ctx.fillStyle = '#3a3f48'; ctx.fillRect(i * w, 0, 1, folha.height); }
      }
    } finally {
      volta();
      A.renderer.setPixelRatio(g.pixel);                         // o valor que havia antes
      A.redimensiona();
      repoe(g);
    }
    const png = folha.toDataURL('image/png');
    const out = { ok: true, vista, enquadramento: como, diagnostico: !!op.diagnostico, quadros: lista.map((q) => ({ ...q, texto: rotuloDo(q, pd), fase: faseDo(q.quadro, pd.fases, pd.acerto) })),
      largura: folha.width, altura: folha.height, nao_prova: NAO_PROVA };
    if (!op.gravar) return { ...out, png };
    const r = await gravarPng(op.nome, png, op.pasta);
    return r.ok ? { ...out, arquivo: r.arquivo, bytes: r.bytes } : r;
  }

  // ---- versões e estado -------------------------------------------------------------------------------------------------------
  const nomeOk = (n) => (typeof n === 'string' && C.NOME_VALIDO.test(n) ? null : 'nome da composição: 1 a 60 letras sem acento, números, _ ou -');
  async function versoes(nome) { const e = nomeOk(nome); if (e) return { ok: false, erro: e }; try { return { ok: true, ...(await json('/composicao-versoes/' + encodeURIComponent(nome))) }; } catch (err) { return { ok: false, erro: err.message }; } }
  async function versao(nome, n) { return json(`/composicao-versao/${encodeURIComponent(nome)}/${n}`); }
  async function diferencaVersoes(nome, a, b) {
    const e = nomeOk(nome); if (e) return { ok: false, erro: e };
    if (!Number.isInteger(a) || a < 1) return { ok: false, erro: 'a: número da revisão' };
    if (b === undefined) { const v = await versoes(nome); if (!v.ok || !v.atual) return { ok: false, erro: 'sem revisão atual' }; b = v.atual.revisao; }
    if (!Number.isInteger(b) || b < 1) return { ok: false, erro: 'b: número da revisão' };
    try { const d = diferenca(await versao(nome, a), await versao(nome, b)); return { ok: true, de: a, para: b, diferenca: d, texto: textoDaDiferenca(d) }; } catch (err) { return { ok: false, erro: err.message }; }
  }
  async function restaurarVersao(nome, n, op = {}) {
    const e = nomeOk(nome); if (e) return { ok: false, erro: e };
    if (!Number.isInteger(n) || n < 1) return { ok: false, erro: 'revisão: número' };
    return post('/composicao-restaurar', { nome, revisao: n, ...(op.motivo ? { motivo: op.motivo } : {}), ...(op.autorizado ? { autorizado_pelo_diretor: op.autorizado } : {}) });
  }
  async function estadoComposicao() {
    const m = await medidas();
    if (!m.ok) return m;
    if (!m.estado) return { ok: false, erro: m.nota || 'sem composição ativa' };
    return { ok: true, ...m.estado };
  }

  // ---- ciclo (ENSAIO: nunca grava) -------------------------------------------------------------------------------------------------
  async function ciclo(op = {}) {
    if (op.aplicar) return { ok: false, erro: 'na página o ciclo só ensaia; para gravar: node Tools/Bancada/cli.mjs ciclo --composicao <nome> --aplicar (revisão nova, com volta)' };
    const g = await A.Gp.medidas();
    if (!g.ok) return g;
    const c = A.F.atual();
    if (!c || !A.F.ativa()) return { ok: false, erro: 'sem composição ativa neste clipe' };
    const [, pEf] = await perfilEfeito(c.clipe);
    const tabela = await perfil('correcoes');
    const aprov = await json('/aprovacoes.json');
    const golpe = g.registros.map((r) => ({ ...r, alvo: { ...r.alvo, composicao: c.nome, revisao: c.revisao ?? null } }));
    const r = cicloPuro({
      comp: c, tabela, max: op.max, aprovada: !!revisaoAprovada(aprov, c.nome), autorizadoPeloDiretor: op.autorizado,
      contexto: { duracao: A.estado().duracao, porArma: g.fases?.porArma || {} },
      medir: (x) => { const m = A.F.medirEfeitosDe(x); return juntar(golpe, registrosDeEfeito(m ? m.medidas : [], pEf, { ...golpe[0]?.alvo }, hoje())).registros; },
    });
    if (!r.ok) return r;
    const { regsInicio, regsFim, ...resto } = r;
    return { ...resto, ensaio: true, texto: textoDoCiclo(r) };
  }

  /**
   * Para o botão Aprovar/Reprovar (o ÚNICO caminho de aprovação): se há composição GRAVADA ativa, o veredito leva o nome, a
   * revisão, o conteúdo (o servidor confere que é igual ao arquivo) e o resumo dos registros do momento. Nada aqui aprova.
   */
  async function dadosDoVeredito() {
    const c = A.F.atual();
    if (!c || !A.F.ativa() || !c.revisao) return {};
    const m = await medidas().catch(() => null);
    const fora = m?.ok ? m.registros.filter((r) => r.estado === 'fora').map((r) => `${r.metrica}${r.evidencia?.trilha ? ' ' + r.evidencia.trilha : ''}${r.evidencia?.arma ? ' ' + r.evidencia.arma : ''}`) : [];
    const k = m?.contagem;
    return { composicao: c.nome, revisao: c.revisao, conteudo: c, regras: m?.regras || '',
      resumo: k ? `${k.dentro} dentro, ${k.fora} fora (${k.erros_objetivos} erro objetivo), ${k.medidas} medidas, ${k.artistico} artístico; fora: ${fora.join(', ') || 'nenhum'}`
        + (m.velocidade_do_golpe && m.velocidade_do_golpe !== 1 ? `; efeitos medidos com o golpe a ${String(m.velocidade_do_golpe).replace('.', ',')}×` : '') : 'não medida' };
  }

  return { dadosDoVeredito, medidas, capturar, folhaDeQuadros, quadrosPadrao, versoes, diferencaVersoes, restaurarVersao, estadoComposicao, ciclo };
}
