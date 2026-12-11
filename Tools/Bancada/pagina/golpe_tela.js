// Bancada de Animação: MEDIDAS DO GOLPE NA TELA (rodada 7): trajetória da arma na vista 3D, curva de velocidade da ponta
// (clique vai ao quadro), fases na linha do tempo, tabela de registros, referência e comparação.
// As contas são de golpe.js e perfis.js. DESLIGADO (o padrão) nada disto calcula: nem ao trocar de clipe, nem por quadro.
// Ligado, mede uma vez por clipe/armas/modelo (cache) e, por quadro, só move o ponto da ponta e o cursor do gráfico.

import * as G from './golpe.js';
import * as P from './perfis.js';
import { esc } from './editores.js';
import { origemDoClipe, impactoDe } from './montagem.js';

const $ = (id) => document.getElementById(id);
const COR = { direita: '#e59a4b', esquerda: '#7aa7d9', ref: '#d8d0bf' };
const FASES = [['antecipacao', 'antecipação', 'rgba(122,167,217,.28)'], ['execucao', 'execução', 'rgba(229,83,75,.38)'], ['recuperacao', 'recuperação', 'rgba(95,179,107,.25)']];
const num = (x, d = 2) => (x === null || x === undefined || Number.isNaN(x) ? '–' : x.toFixed(d).replace('.', ','));
const hoje = () => new Date().toISOString().slice(0, 10);

/**
 * A: { THREE, heroi (grupo do herói), redesenha, irParaFracao(f), estado() -> { h, indice, m, atual, modelo, duracao, n, t, ids },
 *      contexto() -> { ctx, alvo, clipe } | null (o contexto do clipe montado, de trilhas.js) }
 */
export function criarGolpe(A) {
  const { THREE } = A;
  const S = { ligado: false, med: null, regs: null, perfil: null, perfis: null, chave: '', ref: null, comp: null, curvasComp: null };
  const grupo = new THREE.Group();
  grupo.name = 'Bancada_Golpe';
  grupo.visible = false;
  A.heroi.add(grupo);
  const linhas = [];
  const bolas = {};
  const bolaGeo = new THREE.SphereGeometry(0.012, 10, 8);

  // ---- perfil ---------------------------------------------------------------------------------------------------------------
  async function lerPerfis() {
    if (S.perfis) return S.perfis;
    const l = await fetch('/perfis.json', { cache: 'no-store' }).then((r) => r.json());
    const todos = new Map();
    for (const nome of l.perfis) todos.set(nome, await fetch('/perfil/' + encodeURIComponent(nome), { cache: 'no-store' }).then((r) => r.json()));
    S.regras = todos.get(P.REGRAS) || null;          // regras gerais do jogo (valem para todo golpe)
    todos.delete(P.REGRAS);
    S.perfis = todos;
    return S.perfis;
  }
  const perfilDo = (clipe) => [...(S.perfis || [])].find(([, p]) => p.aplica_a?.clipes?.includes(clipe)) || [null, null];

  // ---- medir (uma vez por clipe, armas, modelo e alvo) ---------------------------------------------------------------------
  function medir() {
    const e = A.estado(), cx = A.contexto();
    if (!S.ligado || !e.atual || !cx || cx.clipe !== e.atual.clipe) { S.med = null; S.regs = null; return false; }
    const clipe = e.atual.clipe, alvo = cx.alvo;
    const chave = `${e.modelo}|${clipe}|${e.ids.direita}|${e.ids.esquerda}|${alvo ? `${alvo.distancia.valor}/${alvo.lateral.valor}/${alvo.raio.valor}/${alvo.altura.valor}` : '-'}`;
    if (chave === S.chave && S.med) return false;
    S.chave = chave;
    const org = e.atual.todos ? origem(e, clipe) : { postura: e.m?.postura || '', nome: e.atual.nome };
    const imp = impacto(e, org, clipe);
    const nomeIdle = P.idleDaPostura(e.indice.aparencia, org.postura), idleClip = e.h.clipes[nomeIdle];
    const [nomePerfil, perfil] = perfilDo(clipe);
    S.perfil = nomePerfil;
    S.med = G.medirGolpe(cx.ctx, { acerto: imp, alvo, idle: idleClip ? { clip: idleClip, nome: nomeIdle } : null, clipe, parametros: P.parametrosDoPerfil(perfil) });
    S.regs = P.registros(S.med, perfil, { clipe, nome_no_jogo: org.nome, postura: org.postura, armas: { ...e.ids }, modelo: e.modelo,
      alvo: P.alvoDaReferencia(alvo) }, hoje(), S.regras);
    S.info = { clipe, nome_no_jogo: org.nome, postura: org.postura, armas: { ...e.ids }, modelo: e.modelo, perfil: nomePerfil, alvo };
    return true;
  }
  const origem = (e, clipe) => origemDoClipe(e.indice.aparencia, clipe, e.m?.postura);
  const impacto = (e, org, clipe) => impactoDe(e.indice, org.postura, org.nome, clipe)?.fracao ?? null;

  // ---- 3D: trajetória da ponta e da base, a da referência e o ponto da ponta agora ----------------------------------------
  function linha(pontos, cor, tracejada) {
    const g = new THREE.BufferGeometry().setFromPoints(pontos.map((p) => new THREE.Vector3(p[0] / G.ESCALA, p[1] / G.ESCALA, p[2] / G.ESCALA)));
    const mat = tracejada ? new THREE.LineDashedMaterial({ color: cor, dashSize: 0.02, gapSize: 0.015, depthTest: false, transparent: true, opacity: 0.85 })
      : new THREE.LineBasicMaterial({ color: cor, depthTest: false, transparent: true, opacity: 0.95 });
    const l = new THREE.Line(g, mat);
    if (tracejada) l.computeLineDistances();
    l.renderOrder = 9;
    return l;
  }
  function refazLinhas() {
    for (const l of linhas.splice(0)) { grupo.remove(l); l.geometry.dispose(); l.material.dispose(); }
    if (!S.med) return;
    for (const [lado, a] of Object.entries(S.med.trajetoria.armas)) {
      linhas.push(linha(a.ponta, COR[lado], false), linha(a.base, COR[lado], true));
      if (!bolas[lado]) { bolas[lado] = new THREE.Mesh(bolaGeo, new THREE.MeshBasicMaterial({ color: COR[lado], depthTest: false })); bolas[lado].renderOrder = 10; grupo.add(bolas[lado]); }
    }
    for (const [lado, a] of Object.entries(S.ref?.curvas.armas || {})) if (S.ref.clipe === S.info?.clipe) linhas.push(linha(a.ponta, COR.ref, true));
    for (const l of linhas) grupo.add(l);
  }
  function antesDeDesenhar() {
    if (!S.ligado || !S.med || S.esconder) { grupo.visible = false; return; }
    grupo.visible = true;
    const t = Math.min(A.estado().t, S.med.duracao), tr = S.med.trajetoria;
    for (const lado of G.LADOS) {
      const b = bolas[lado];
      if (!b) continue;
      const a = tr.armas[lado];
      b.visible = !!a;
      if (a) { const p = G.naCurva(tr.t, a.ponta, t); b.position.set(p[0] / G.ESCALA, p[1] / G.ESCALA, p[2] / G.ESCALA); }
    }
  }

  // ---- gráfico: velocidade da ponta (as duas armas; a referência tracejada), fases, acerto, quadro atual ---------------
  const tela = $('golpe-vel');
  function desenhaGrafico() {
    if (!S.ligado || !S.med || $('golpe-corpo').hidden) return;
    const r = tela.getBoundingClientRect(), dpr = Math.min(window.devicePixelRatio || 1, 2);
    if (r.width < 2) return;
    tela.width = Math.round(r.width * dpr); tela.height = Math.round(r.height * dpr);
    const g = tela.getContext('2d'), W = tela.width, H = tela.height, T = S.med.duracao, tr = S.med.trajetoria;
    g.clearRect(0, 0, W, H);
    const refArmas = S.ref && S.ref.clipe === S.info?.clipe ? S.ref.curvas.armas : {};
    const todas = [...Object.values(tr.armas), ...Object.values(refArmas)].flatMap((a) => a.vel);
    if (!todas.length) { g.fillStyle = '#7d7768'; g.font = `${11 * dpr}px system-ui`; g.fillText('sem arma: sem velocidade da ponta', 8 * dpr, 20 * dpr); return; }
    const topo = Math.ceil((Math.max(...todas) + 2) / 10) * 10;
    const esq = 30 * dpr, bx = W - esq - 4 * dpr, base = H - 12 * dpr, alto = base - 6 * dpr;
    const X = (s) => esq + (s / T) * bx, Y = (v) => base - (v / topo) * alto;
    const F = S.med.fases?.ok ? S.med.fases : null;
    if (F) for (const [k, , cor] of FASES) {
      const a = k === 'antecipacao' ? 0 : k === 'execucao' ? F.inicio : F.fim, b = k === 'antecipacao' ? F.inicio : k === 'execucao' ? F.fim : T;
      g.fillStyle = cor; g.fillRect(X(a), base + 2 * dpr, X(b) - X(a), 6 * dpr);
    }
    if (F?.segurada) { g.fillStyle = 'rgba(236,230,216,.10)'; g.fillRect(X(F.segurada.inicio), 0, X(F.segurada.fim) - X(F.segurada.inicio), base); }
    g.font = `${10 * dpr}px system-ui, sans-serif`; g.fillStyle = '#7d7768'; g.strokeStyle = 'rgba(255,255,255,.07)'; g.lineWidth = 1;
    const passo = topo > 40 ? 20 : 10;
    for (let v = 0; v <= topo; v += passo) { g.beginPath(); g.moveTo(esq, Y(v)); g.lineTo(W, Y(v)); g.stroke(); g.fillText(`${v}`, 2 * dpr, Y(v) + 3 * dpr); }
    g.fillText('m/s', 2 * dpr, 9 * dpr);
    const curva = (t, vel, cor, tracejada, largura) => {
      g.strokeStyle = cor; g.lineWidth = largura * dpr; g.setLineDash(tracejada ? [5 * dpr, 4 * dpr] : []);
      g.beginPath(); vel.forEach((v, k) => g.lineTo(X(t[k]), Y(v))); g.stroke();
    };
    for (const [lado, a] of Object.entries(refArmas)) curva(S.ref.curvas.t, a.vel, COR[lado], true, 1.3);
    for (const [lado, a] of Object.entries(tr.armas)) curva(tr.t, a.vel, COR[lado], false, 2);
    g.setLineDash([]);
    if (S.med.acerto !== null) { g.fillStyle = '#d9a441'; g.fillRect(X(S.med.acerto) - 1 * dpr, 0, 2 * dpr, base); }
    g.fillStyle = 'rgba(236,230,216,.9)';
    g.fillRect(X(Math.min(A.estado().t, T)) - 1 * dpr, 0, 2 * dpr, base);
  }
  tela.addEventListener('click', (ev) => {
    if (!S.med) return;
    const r = tela.getBoundingClientRect(), esq = 30;
    A.irParaFracao(Math.max(0, Math.min(1, (ev.clientX - r.left - esq) / (r.width - esq - 4))));
  });
  if (self.ResizeObserver) new ResizeObserver(() => desenhaGrafico()).observe(tela);

  // ---- fases na linha do tempo ------------------------------------------------------------------------------------------------
  const faixa = $('fases');
  function montaFases() {
    const F = S.ligado && S.med?.fases?.ok ? S.med.fases : null;
    faixa.hidden = !F;
    if (!F) { faixa.innerHTML = ''; return; }
    const n = Math.max(2, A.estado().n), T = S.med.duracao;
    const xDe = (s) => (((s / T) * (n - 1) + 0.5) / n) * 100;
    const seg = (a, b, cor, rot, tit) => `<div class="fase" style="left:${xDe(a)}%;width:${Math.max(0, xDe(b) - xDe(a))}%;background:${cor}" title="${esc(tit)}">${esc(rot)}</div>`;
    const ms = (s) => `${num(s * 1000, 0)} ms (${num((s / T) * 100, 1)}%)`;
    faixa.innerHTML = seg(0, F.inicio, FASES[0][2], 'antecipação', `antecipação: ${ms(F.antecipacao)}`) +
      seg(F.inicio, F.fim, FASES[1][2], 'execução', `execução (união das armas): ${ms(F.execucao)}`) +
      seg(F.fim, T, FASES[2][2], 'recuperação', `recuperação: ${ms(F.recuperacao)}`) +
      `<div class="acerto-f" style="left:${xDe(F.acerto)}%" title="acerto da regra (um instante): ${esc(ms(F.acerto))}"></div>` +
      (F.segurada ? `<div class="segura" style="left:${xDe(F.segurada.inicio)}%;width:${xDe(F.segurada.fim) - xDe(F.segurada.inicio)}%" title="pose segurada: ${esc(ms(F.segurada.duracao))}"></div>` : '');
  }

  // ---- painel: fases em texto, registros, referência ------------------------------------------------------------------------
  function montaPainel() {
    const e = A.estado(), clipe = e.atual?.clipe;
    const mostra = !!clipe && (G.ehGolpe(clipe) || G.ehLaco(clipe));
    $('golpe').hidden = !mostra;
    $('golpe-ligar').setAttribute('aria-pressed', String(S.ligado));
    $('golpe-corpo').hidden = !S.ligado || !mostra;
    montaFases();
    if (!S.ligado || !mostra) return;
    if (!S.med) { $('golpe-fases').textContent = 'Esperando o clipe montar…'; $('golpe-tab').innerHTML = ''; return; }
    const T = S.med.duracao, F = S.med.fases, ms = (s) => `${num(s * 1000, 0)} ms (${num((s / T) * 100, 1)}%)`;
    $('golpe-legenda').innerHTML = Object.keys(S.med.trajetoria.armas).map((l) => `<span><i style="background:${COR[l]}"></i>ponta ${l}</span>`).join('') +
      (S.ref ? `<span><i style="background:${COR.ref}"></i>referência (tracejada)</span>` : '') + '<span><i style="background:var(--ouro)"></i>acerto</span>';
    const pc = (s) => num((s / T) * 100, 1);
    $('golpe-fases').innerHTML = F.ok
      ? `Antecipação <b>${ms(F.antecipacao)}</b> · execução <b>${ms(F.execucao)}</b> (${pc(F.inicio)}–${pc(F.fim)}%) · recuperação <b>${ms(F.recuperacao)}</b> · acerto (instante) ${pc(F.acerto)}%. ` +
        'Por arma: ' + Object.entries(F.porArma).map(([l, a]) => (a.inicio === null ? `${l} sem execução (${esc(a.motivo)})` : `${l} ${pc(a.inicio)}–${pc(a.fim)}%`)).join('; ') + '. ' +
        (F.segurada ? `Pose segurada ${ms(F.segurada.duracao)} (de ${pc(F.segurada.inicio)}% a ${pc(F.segurada.fim)}%, abaixo de ${num(S.med.parametros.beta_segurar_ms, 1)} m/s). ` : `Pose segurada: ${esc(F.motivoSegurada)}. `) +
        `alfa ${num(S.med.parametros.alfa_corte, 2)}${S.perfil ? ` (perfil ${esc(S.perfil)})` : ' (padrão, sem perfil)'}. Descritivo: não é nota. Velocidade e alcance máximos: grade de 1/120 s, até ~2% abaixo do real.`
      : `Sem fases: ${esc(F.motivo)}.`;
    const c = P.contagem(S.regs);
    const linhasTab = S.regs.map((r, i) => {
      const quem = [r.evidencia?.arma, r.evidencia?.junta, r.evidencia?.lado].filter(Boolean).join(' ');
      const v = typeof r.valor === 'number' ? `${num(r.valor, r.unidade === 'graus/s' || r.unidade === 'ms' ? 0 : 2)} ${r.unidade}` : '–';
      const esp = r.esperado && typeof r.esperado === 'object' ? [r.esperado.min !== undefined ? `≥ ${num(r.esperado.min)}` : '', r.esperado.max !== undefined ? `≤ ${num(r.esperado.max)}` : '', r.esperado.valor !== undefined ? `= ${num(r.esperado.valor)}` : ''].join(' ') : (r.esperado || '–');
      const q = r.evidencia?.quadro;
      const cls = r.gravidade ? ` s${r.gravidade}` : r.estado === 'dentro' ? ' ok' : '';
      return `<tr class="${cls}" ${q !== null && q !== undefined ? `data-k="${q}"` : ''} title="${esc(`${r.conta}. Não prova: ${r.nao_prova}.${r.origem_do_limite ? ' Fonte: ' + r.origem_do_limite : ''}${r.sugestao ? ' Sugestão: ' + r.sugestao : ''}`)}">` +
        `<td><span class="classe c${P.CLASSES.indexOf(r.classe)}">${esc(P.etiqueta(r.classe))}</span></td>` +
        `<td>${esc(r.nome)}${quem ? ` <small>${esc(quem)}</small>` : ''}</td><td class="num">${esc(v)}</td><td>${esc(esp)}</td><td>${esc(r.estado)}${q !== null && q !== undefined ? ` <small>q${q}</small>` : ''}</td></tr>`;
    });
    $('golpe-tab').innerHTML = `<p class="nota-pequena">${esc(P.textoContagem(c))} Passe o mouse para a conta e a fonte; clique para ir ao quadro.</p>` +
      `<table><thead><tr><th>classe</th><th>medida</th><th>valor</th><th>esperado</th><th>estado</th></tr></thead><tbody>${linhasTab.join('')}</tbody></table>`;
    $('golpe-ref-nome').value = $('golpe-ref-nome').value || nomePadrao();
    montaComparacao();
    desenhaGrafico();
  }
  const nomePadrao = () => (S.info ? `${S.info.clipe}_${S.info.armas.direita ?? 'x'}_${S.info.armas.esquerda ?? 'x'}_${S.info.modelo}`.replace(/[^A-Za-z0-9_-]/g, '_').slice(0, 60) : '');
  $('golpe-tab').addEventListener('click', (ev) => {
    const tr = ev.target.closest('tr[data-k]');
    if (tr && S.med) A.irParaFracao(Math.min(1, (Number(tr.dataset.k) / G.FPS) / S.med.duracao));
  });
  function montaComparacao() {
    const box = $('golpe-comp');
    if (!S.ref || !S.med) { box.innerHTML = ''; return; }
    if (S.ref.clipe !== S.info.clipe) { box.innerHTML = `<p class="nota-pequena">A referência ${esc(S.ref.nome)} é do clipe ${esc(S.ref.clipe)}; o da tela é ${esc(S.info.clipe)}.</p>`; return; }
    const atual = P.referenciaDe(S.med, { ...S.info, nome: 'agora', data: hoje(), origem: 'tela' });
    S.cmp = P.compararReferencias(atual, S.ref);
    if (!S.cmp.ok) { S.comp = null; S.curvasComp = null; box.innerHTML = `<p class="nota-pequena">${esc(S.cmp.erro)}</p>`; return; }
    S.comp = S.cmp.linhas; S.curvasComp = S.cmp.curvas;
    const zeros = S.comp.filter((l) => l.diferenca === 0).length;
    box.innerHTML = `<p class="nota-pequena">Agora (${esc(S.info.modelo)}, armas ${S.info.armas.direita ?? '–'}/${S.info.armas.esquerda ?? '–'}) × <b>${esc(S.ref.nome)}</b> (${esc(S.ref.modelo)}, ${esc(S.ref.data)}; ${esc(S.ref.origem || '')}). ${zeros} de ${S.comp.length} medidas iguais. ` +
      S.cmp.avisos.map((a) => `<br><b style="color:var(--amarelo)">Aviso:</b> ${esc(a)}.`).join('') + ' ' +
      Object.entries(S.curvasComp).map(([l, x]) => x.ponta_m !== undefined ? `Curva ${l}: ponta até ${num(x.ponta_m * 100, 2)} cm, velocidade até ${num(x.velocidade_ms, 3)} m/s.` : `Curva ${l}: ${esc(JSON.stringify(x))}.`).join(' ') + '</p>' +
      `<table><thead><tr><th>medida</th><th>atual</th><th>ref.</th><th>diferença</th></tr></thead><tbody>${S.comp.map((l) =>
        `<tr class="${l.diferenca ? 's1' : ''}"><td>${esc(l.nome)} <small>${esc(l.chave.split('|').slice(1).join(' '))}</small></td><td class="num">${num(l.atual, 2)}</td><td class="num">${num(l.referencia, 2)}</td><td class="num">${l.motivo ? `<small>${esc(l.motivo)}</small>` : `${num(l.diferenca, 3)} ${esc(l.unidade)}`}</td></tr>`).join('')}</tbody></table>`;
  }

  async function listarRefs() {
    const r = await fetch('/referencias-medidas.json', { cache: 'no-store' }).then((x) => x.json());
    const sel = $('golpe-refs'), atual = sel.value;
    sel.innerHTML = '<option value="">(referência)</option>' + r.referencias.map((x) => `<option value="${esc(x.nome)}"${x.valida ? '' : ' disabled'}>${esc(x.nome)} · ${esc(x.clipe || '')} · ${esc(x.modelo || '')}${x.valida ? '' : ' (inválida)'}</option>`).join('');
    sel.value = atual;
    return r.referencias;
  }
  async function lerRef(nome) {
    const r = await fetch('/referencia-medidas/' + encodeURIComponent(nome), { cache: 'no-store' });
    if (!r.ok) throw new Error(`não achei a referência ${nome}`);
    const ref = await r.json(), erros = P.validarReferencia(ref);
    if (erros.length) throw new Error('referência inválida: ' + erros.join('; '));
    return ref;
  }
  const msg = (t) => { $('golpe-msg').textContent = t; };
  async function gravarRef(nome, origem, substituir = false) {
    if (!S.med) throw new Error('ligue as medidas do golpe antes');
    if (!P.NOME_REF.test(nome || '')) throw new Error('nome: 1 a 60 letras sem acento, números, _ ou -');
    if (!origem) throw new Error('diga a origem (de onde vem esta referência)');
    const ref = P.referenciaDe(S.med, { ...S.info, nome, data: hoje(), origem });
    const r = await fetch('/referencia-medidas', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ acao: 'gravar', referencia: ref, substituir }) });
    const d = await r.json().catch(() => ({}));
    if (!r.ok) { const e = new Error(d.erro || `erro ${r.status}`); e.conflito = r.status === 409; throw e; }
    await listarRefs();
    return d;
  }
  $('golpe-gravar').addEventListener('click', async () => {
    const nome = $('golpe-ref-nome').value.trim(), origem = $('golpe-ref-origem').value.trim();
    try {
      const lista = await listarRefs();
      const igual = lista.find((x) => x.nome.toLowerCase() === nome.toLowerCase());
      if (igual && !window.confirm(`Já existe a referência ${igual.nome}. Gravar por cima?`)) return msg('Não gravou (já existe).');
      await gravarRef(nome, origem, !!igual);
      msg(`Gravada: referencias/medidas/${nome}.json`);
    } catch (e) { msg('Não gravou: ' + e.message); }
  });
  $('golpe-comparar').addEventListener('click', () => { const n = $('golpe-refs').value; if (n) api.compararCom(n).then((r) => msg(r.ok ? '' : r.erro)); });
  $('golpe-limpar').addEventListener('click', () => { S.ref = null; S.comp = null; refazLinhas(); montaPainel(); A.redesenha(); });
  $('golpe-ligar').addEventListener('click', () => api.ligar());

  // ---- ganchos do app -----------------------------------------------------------------------------------------------------
  async function aoMontar() {
    if (!S.ligado) { montaPainel(); return; }
    await lerPerfis();
    if (medir()) refazLinhas();
    montaPainel();
    A.redesenha();
  }
  function aoQuadro() { if (S.ligado && S.med) desenhaGrafico(); }

  const api = {
    aoMontar, aoQuadro, antesDeDesenhar,
    /** a captura (automacao.js) esconde as linhas do golpe só enquanto desenha */
    esconder(x) { S.esconder = !!x; },
    /** liga e desliga (tecla G) */
    async ligar(on = !S.ligado) {
      S.ligado = on;
      if (on) { await lerPerfis(); listarRefs().catch(() => {}); S.chave = ''; if (medir()) refazLinhas(); }
      else { grupo.visible = false; }
      montaPainel(); A.redesenha();
      return { ok: true, ligado: S.ligado };
    },
    /** os registros do clipe na tela (o mesmo formato de cli.mjs medir --json) */
    async medidas() {
      if (!S.ligado) await api.ligar(true);
      else { await lerPerfis(); if (medir()) { refazLinhas(); montaPainel(); } }
      if (!S.med) return { ok: false, erro: 'nada medido: o clipe na tela não é golpe nem laço, ou ainda está montando' };
      return { ok: true, perfil: S.perfil, contagem: P.contagem(S.regs), fases: S.med.fases, registros: S.regs };
    },
    /** compara o clipe na tela com uma referência gravada (tabela e curvas na tela) */
    async compararCom(nome) {
      if (typeof nome !== 'string' || !P.NOME_REF.test(nome)) return { ok: false, erro: 'nome da referência inválido' };
      try {
        const r = await api.medidas();
        if (!r.ok) return r;
        S.ref = await lerRef(nome);
        $('golpe-refs').value = nome;
        refazLinhas(); montaPainel(); A.redesenha();
        if (S.ref.clipe !== S.info.clipe) return { ok: false, erro: `a referência é do clipe ${S.ref.clipe}; o da tela é ${S.info.clipe}` };
        if (!S.cmp?.ok) return { ok: false, erro: S.cmp?.erro || 'não comparou' };
        return { ok: true, referencia: nome, avisos: S.cmp.avisos, linhas: S.comp, curvas: S.curvasComp };
      } catch (e) { S.ref = null; return { ok: false, erro: e.message }; }
    },
    gravarReferencia: gravarRef,
    ligado: () => S.ligado,
  };
  return api;
}
