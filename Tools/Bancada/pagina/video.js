// Bancada de Animação: painel de VÍDEO DE REFERÊNCIA (os vídeos do MU original gravados pelo Diretor, fora do git).
//
// Só se OLHA: o vídeo toca ao lado do herói ou por cima da vista 3D. Nada é tirado das imagens (sem pose estimada,
// sem quadro recortado, sem cópia para o repositório). O servidor lê os vídeos de Research/VideosMU e a descrição de
// cada um dos catálogos da pasta; os pares vídeo ↔ clipe ficam em Tools/Bancada/referencias.json.
//
// O vídeo não expõe "quadros": o quadro a quadro anda 1/30 s (os vídeos são de 30 quadros por segundo).

const $ = (id) => document.getElementById(id);
const PASSO = 1 / 30;
const fmt = (v, d = 2) => (v === null || v === undefined || Number.isNaN(v) ? '–' : v.toFixed(d).replace('.', ','));
const semAcento = (s) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

/**
 * H: o que o painel precisa do herói (app.js):
 *   estado() -> { clipe, nome, postura, arma, mao_esquerda, duracao, t, tocando, vel, impacto (fração do clipe ou nulo) }
 *   irParaFracao(f), tocar(), pausar(), quadroAntes(), quadroDepois(), cameraJogo(), listaMudou(), redimensiona(), marcasMudaram()
 */
export function criarPainelVideo(H) {
  const video = $('video');
  const S = {
    lista: [], pasta: null, pares: [], atual: null,           // atual = item de /videos.json
    entrada: null, saida: null, impacto: null, laco: true, juntos: false, modo: 'lado',
    sob: { opacidade: 0.5, x: 0.5, y: 0.5, escala: 1, espelhar: false }, vel: 1,
  };

  // ---- lista de vídeos com a descrição dos catálogos ----------------------------------------------------------------
  const descricao = (v) => {
    const l = v.linhas[v.linhas.length - 1];      // a segunda leva tem a linha mais detalhada
    if (!l) return '';
    const c = l.colunas;
    return [c['O que faz'] || c['O que acontece (quadros)'], c['Onde'] || c['Lugar'], c['O que carrega'] || c['Arma'], c['Duração'], c['Qualidade']]
      .filter(Boolean).join(' · ');
  };
  const textoBusca = (v) => semAcento([v.arquivo, descricao(v), ...v.linhas.flatMap((l) => Object.values(l.colunas)), ...v.fichas.map((f) => f.titulo)].join(' '));
  function montaLista() {
    const q = semAcento($('v-busca').value.trim()).split(/\s+/).filter(Boolean);
    const sel = $('v-lista');
    const vistos = S.lista.filter((v) => q.every((p) => v._busca.includes(p)));
    sel.innerHTML = vistos.map((v) => `<option value="${esc(v.arquivo)}" title="${esc(descricao(v))}">${esc(v.id || v.arquivo)} · ${esc(descricao(v) || v.arquivo)}</option>`).join('');
    if (S.atual) sel.value = S.atual.arquivo;
    $('v-contagem').textContent = S.lista.length ? `${vistos.length} de ${S.lista.length} vídeos` : '';
  }
  $('v-busca').addEventListener('input', montaLista);
  $('v-lista').addEventListener('change', () => abrir($('v-lista').value));

  // ---- abrir / soltar o vídeo (um por vez) ---------------------------------------------------------------------------
  function soltar() {
    video.pause();
    video.removeAttribute('src');
    video.load();                                     // solta o arquivo e a memória do anterior
  }
  async function abrir(arquivo, par = null) {
    const v = S.lista.find((x) => x.arquivo === arquivo);
    if (!v) return false;
    S.atual = v;
    S.entrada = par?.entrada ?? null; S.saida = par?.saida ?? null; S.impacto = par?.impacto ?? null;
    if (par?.sobreposicao) Object.assign(S.sob, par.sobreposicao);
    S.juntos = false;
    soltar();
    $('v-erro').textContent = '';
    video.src = '/video/' + v.arquivo.split('/').map(encodeURIComponent).join('/');
    video.playbackRate = S.vel;                       // carregar outro vídeo devolve a velocidade a 1×: repõe a escolhida
    $('v-lista').value = arquivo;
    $('v-desc').innerHTML = `<b>${esc(v.id || v.arquivo)}</b> ${esc(descricao(v))}` +
      (v.linhas.length ? ` <small>(${esc(v.linhas.map((l) => l.catalogo).join(', '))})</small>` : ' <small>(sem linha no catálogo)</small>');
    // trechos citados nas fichas do catálogo: um clique marca entrada e saída (q = quadro a 30 por segundo)
    $('v-trechos').innerHTML = v.fichas.map((f, i) => `<div class="ficha"><span>${esc(f.titulo)}</span>` +
      f.trechos.map(([a, b], j) => `<button data-f="${i}" data-j="${j}">q${a}${b !== a ? '–' + b : ''}</button>`).join('') + '</div>').join('');
    for (const b of $('v-trechos').querySelectorAll('button')) {
      b.addEventListener('click', () => {
        const [a, c] = v.fichas[+b.dataset.f].trechos[+b.dataset.j];
        if (c > a) { S.entrada = a * PASSO; S.saida = (c + 1) * PASSO; S.impacto = null; }
        irVideo(a * PASSO);
        atualiza();
      });
    }
    modo(S.modo === 'esconder' ? 'lado' : S.modo);
    atualiza();
    return true;
  }
  video.addEventListener('loadedmetadata', () => { if (!S.juntos) video.playbackRate = S.vel; if (S.entrada !== null) irVideo(S.entrada); atualiza(); H.redimensiona(); });
  video.addEventListener('error', () => {
    const e = video.error;
    if (!video.getAttribute('src')) return;
    $('v-erro').textContent = `Este vídeo não tocou no navegador (${e ? ['', 'interrompido', 'rede', 'decodificação', 'formato não suportado'][e.code] || e.code : '?'}).`;
  });

  // ---- tocar, velocidade, quadro a quadro -----------------------------------------------------------------------------
  const temTrecho = () => S.entrada !== null && S.saida !== null && S.saida > S.entrada;
  function irVideo(t) {
    if (!video.duration && video.readyState < 1) return;
    video.currentTime = Math.max(0, Math.min(t, (video.duration || t) - 0.001));
  }
  $('v-tocar').addEventListener('click', () => {
    if (S.juntos) { H.estado().tocando ? H.pausar() : H.tocar(); return; }
    if (video.paused) {
      if (S.laco && temTrecho() && (video.currentTime < S.entrada || video.currentTime >= S.saida)) irVideo(S.entrada);
      video.play().catch(() => {});
    } else video.pause();
  });
  for (const b of document.querySelectorAll('[data-vvel]')) {
    b.addEventListener('click', () => {
      S.vel = Number(b.dataset.vvel);
      document.querySelectorAll('[data-vvel]').forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
      if (!S.juntos) video.playbackRate = S.vel;
    });
  }
  $('v-antes').addEventListener('click', () => { if (S.juntos) return H.quadroAntes(); video.pause(); irVideo(video.currentTime - PASSO); });
  $('v-depois').addEventListener('click', () => { if (S.juntos) return H.quadroDepois(); video.pause(); irVideo(video.currentTime + PASSO); });
  $('v-entrada').addEventListener('click', () => { S.entrada = video.currentTime; if (S.saida !== null && S.saida <= S.entrada) S.saida = null; atualiza(); });
  $('v-saida').addEventListener('click', () => { S.saida = video.currentTime; if (S.entrada !== null && S.entrada >= S.saida) S.entrada = null; atualiza(); });
  $('v-impacto').addEventListener('click', () => {
    const t = video.currentTime;
    S.impacto = temTrecho() && t >= S.entrada && t <= S.saida ? t : null;
    if (S.impacto === null) $('v-erro').textContent = 'O impacto tem de ficar entre a entrada e a saída.';
    atualiza();
  });
  $('v-limpa-impacto').addEventListener('click', () => { S.impacto = null; atualiza(); });
  $('v-laco').addEventListener('change', () => { S.laco = $('v-laco').checked; });
  $('v-juntos').addEventListener('click', () => {
    if (!temTrecho() || !H.estado().clipe) return;
    S.juntos = !S.juntos;
    video.pause();
    if (S.juntos) sincroniza(true);
    else video.playbackRate = S.vel;
    atualiza();
  });

  // faixa do vídeo: arrastar para pular; marca entrada, saída, impacto do vídeo e o impacto do clipe levado ao trecho
  const faixa = $('v-faixa');
  let arrastando = false;
  const tempoDoClique = (e) => { const r = faixa.getBoundingClientRect(); return r.width > 0 && video.duration ? Math.max(0, Math.min(1, (e.clientX - r.left) / r.width)) * video.duration : NaN; };
  function pulaPara(e) {
    const t = tempoDoClique(e);
    if (!Number.isFinite(t)) return;
    if (S.juntos && temTrecho()) {      // juntos: o herói manda; o vídeo segue o quadro do herói
      H.irParaFracao(Math.max(0, Math.min(1, (t - S.entrada) / (S.saida - S.entrada))));
    } else { video.pause(); irVideo(t); }
  }
  faixa.addEventListener('pointerdown', (e) => { arrastando = true; faixa.setPointerCapture(e.pointerId); pulaPara(e); });
  faixa.addEventListener('pointermove', (e) => { if (arrastando) pulaPara(e); });
  faixa.addEventListener('pointerup', () => { arrastando = false; });
  function desenhaFaixa() {
    const r = faixa.getBoundingClientRect(), dpr = Math.min(window.devicePixelRatio || 1, 2);
    if (r.width < 2) return;
    faixa.width = Math.round(r.width * dpr); faixa.height = Math.round(r.height * dpr);
    const g = faixa.getContext('2d'), W = faixa.width, Hh = faixa.height, D = video.duration || 0;
    g.clearRect(0, 0, W, Hh);
    if (!D) return;
    const X = (t) => (t / D) * W;
    if (temTrecho()) { g.fillStyle = 'rgba(95,179,107,.35)'; g.fillRect(X(S.entrada), 0, X(S.saida) - X(S.entrada), Hh); }
    g.fillStyle = '#5fb36b';
    if (S.entrada !== null) g.fillRect(X(S.entrada) - dpr, 0, 2 * dpr, Hh);
    if (S.saida !== null) g.fillRect(X(S.saida) - dpr, 0, 2 * dpr, Hh);
    const ci = H.estado().impacto;
    if (temTrecho() && ci !== null && ci !== undefined) { g.fillStyle = '#d9a441'; g.fillRect(X(S.entrada + ci * (S.saida - S.entrada)) - 1.5 * dpr, Hh * 0.5, 3 * dpr, Hh * 0.5); }
    if (S.impacto !== null) { g.fillStyle = '#4fd1d9'; g.fillRect(X(S.impacto) - 1.5 * dpr, 0, 3 * dpr, Hh * 0.5); }
    g.fillStyle = 'rgba(236,230,216,.95)';
    g.fillRect(X(video.currentTime) - dpr, 0, 2 * dpr, Hh);
  }
  if (self.ResizeObserver) new ResizeObserver(desenhaFaixa).observe(faixa);

  // ---- juntos: 0–100% do clipe ↔ entrada–saída do vídeo; o herói manda ------------------------------------------------
  function sincroniza(forca = false) {
    if (!S.juntos || !temTrecho() || !video.duration) return;
    const e = H.estado();
    if (!e.duracao) return;
    const span = S.saida - S.entrada, alvo = S.entrada + Math.min(1, e.t / e.duracao) * span;
    if (e.tocando) {
      const rate = Math.max(0.0625, Math.min(16, (span / e.duracao) * e.vel));
      if (Math.abs(video.playbackRate - rate) > 1e-3) video.playbackRate = rate;
      if (video.paused) { irVideo(alvo); video.play().catch(() => {}); }
      else if (Math.abs(video.currentTime - alvo) > 0.08) irVideo(alvo);   // volta do laço do herói ou atraso
    } else {
      if (!video.paused) video.pause();
      if (forca || Math.abs(video.currentTime - alvo) > 0.004) irVideo(alvo);
    }
  }

  // chamado a cada volta do laço da tela
  let ultimo = -1;
  function tick() {
    if (!S.atual) return;
    if (S.juntos) sincroniza();
    else if (S.laco && temTrecho() && !video.paused && video.currentTime >= S.saida) irVideo(S.entrada);
    if (video.currentTime !== ultimo || arrastando) { ultimo = video.currentTime; desenhaFaixa(); textoTempo(); }
  }
  function textoTempo() {
    const t = video.currentTime || 0;
    $('v-onde').textContent = `${fmt(t)} s · q${Math.round(t * 30)} de ${fmt(video.duration || 0)} s` +
      (temTrecho() && t >= S.entrada && t <= S.saida ? ` · ${Math.round(((t - S.entrada) / (S.saida - S.entrada)) * 100)}% do trecho` : '');
    $('v-tocar').textContent = (S.juntos ? !H.estado().tocando : video.paused) ? 'Tocar' : 'Pausar';
  }

  // ---- ver: lado a lado, sobreposto, esconder ------------------------------------------------------------------------
  function modo(m) {
    S.modo = m;
    const cena = $('cena');
    cena.classList.toggle('lado', m === 'lado' && !!S.atual);
    cena.classList.toggle('sobre', m === 'sobre' && !!S.atual);
    $('vid-caixa').hidden = m === 'esconder' || !S.atual;
    for (const [id, mm] of [['v-lado', 'lado'], ['v-sobre', 'sobre'], ['v-esconder', 'esconder']]) $(id).setAttribute('aria-pressed', String(m === mm));
    $('v-sob').hidden = m !== 'sobre';
    aplicaSob();
    H.redimensiona();
  }
  $('v-lado').addEventListener('click', () => modo('lado'));
  $('v-sobre').addEventListener('click', () => modo('sobre'));
  $('v-esconder').addEventListener('click', () => modo('esconder'));
  $('v-camjogo').addEventListener('click', () => H.cameraJogo());
  function aplicaSob() {
    const s = S.sob, c = $('vid-caixa').style;
    c.setProperty('--vo', S.modo === 'sobre' ? s.opacidade : 1);
    c.setProperty('--vx', `${s.x * 100}%`); c.setProperty('--vy', `${s.y * 100}%`);
    c.setProperty('--vh', `${s.escala * 100}%`); c.setProperty('--vs', s.espelhar ? -1 : 1);
    $('v-opac').value = s.opacidade; $('v-tam').value = s.escala; $('v-x').value = s.x; $('v-y').value = s.y; $('v-espelhar').checked = s.espelhar;
  }
  for (const [id, k] of [['v-opac', 'opacidade'], ['v-tam', 'escala'], ['v-x', 'x'], ['v-y', 'y']]) $(id).addEventListener('input', () => { S.sob[k] = Number($(id).value); aplicaSob(); });
  $('v-espelhar').addEventListener('change', () => { S.sob.espelhar = $('v-espelhar').checked; aplicaSob(); });

  // ---- pares vídeo ↔ clipe (referencias.json) ------------------------------------------------------------------------
  async function lerPares() {
    try { S.pares = (await (await fetch('/referencias.json', { cache: 'no-store' })).json()).pares || []; } catch (e) { S.pares = []; }
    H.listaMudou();
    atualiza();
  }
  async function enviar(corpo) {
    const r = await fetch('/referencia', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) });
    const d = await r.json();
    if (!r.ok) throw new Error(d.erro || r.status);
    await lerPares();
    return d;
  }
  $('v-ligar').addEventListener('click', async () => {
    const e = H.estado();
    if (!S.atual || !temTrecho() || !e.clipe) return;
    $('v-gravado').textContent = 'Gravando…';
    try {
      const d = await enviar({ acao: 'gravar', video: S.atual.arquivo, entrada: S.entrada, saida: S.saida, impacto: S.impacto, clipe: e.clipe,
        nome: e.nome, postura: e.postura || '', arma: e.arma, mao_esquerda: e.mao_esquerda, nota: $('v-nota').value, sobreposicao: S.sob });
      $('v-gravado').textContent = `Par gravado: ${S.atual.id || S.atual.arquivo} ↔ ${e.clipe} (${d.par.data}).`;
      $('v-nota').value = '';
    } catch (err) { $('v-gravado').textContent = 'Não gravou: ' + (err.message || err); }
  });
  function montaPares() {
    const e = H.estado(), box = $('v-pares');
    const meus = S.pares.filter((p) => p.clipe === e.clipe);
    box.innerHTML = meus.length ? meus.map((p, i) => `<div class="par"><span>${esc(p.video.split('/').pop())} · ${fmt(p.entrada)}–${fmt(p.saida)} s` +
      `${p.impacto !== null ? ` · impacto ${fmt(p.impacto)} s` : ''}${p.nota ? ` · ${esc(p.nota)}` : ''}</span>` +
      `<button data-i="${i}" data-a="abrir">Abrir</button><button data-i="${i}" data-a="apagar">Apagar</button></div>`).join('')
      : `<span class="nota-pequena">${e.clipe ? `Nenhum par para ${esc(e.clipe)}.` : ''}</span>`;
    for (const b of box.querySelectorAll('button')) {
      b.addEventListener('click', async () => {
        const p = meus[+b.dataset.i];
        if (b.dataset.a === 'abrir') {
          if (!(await abrir(p.video, p))) { $('v-gravado').textContent = 'O vídeo deste par não está na pasta de vídeos.'; return; }
        } else {
          try { await enviar({ acao: 'apagar', video: p.video, clipe: p.clipe }); $('v-gravado').textContent = 'Par apagado.'; }
          catch (err) { $('v-gravado').textContent = 'Não apagou: ' + (err.message || err); }
        }
      });
    }
  }

  // ---- texto do estado ----------------------------------------------------------------------------------------------------
  function atualiza() {
    const e = H.estado();
    $('v-trecho').textContent = `Entrada ${fmt(S.entrada)} s · saída ${fmt(S.saida)} s` + (temTrecho() ? ` (${fmt(S.saida - S.entrada)} s; clipe ${fmt(e.duracao)} s)` : '') +
      ` · impacto ${S.impacto === null ? '–' : fmt(S.impacto) + ' s'}`;
    $('v-juntos').disabled = !temTrecho() || !e.clipe;
    $('v-juntos').setAttribute('aria-pressed', String(S.juntos));
    $('v-juntos').textContent = S.juntos ? `Juntos: ligado (${e.clipe})` : `Juntos com ${e.clipe || 'o clipe'}`;
    $('v-ligar').disabled = !temTrecho() || !e.clipe || !S.atual;
    $('v-ligar').textContent = `Gravar par com ${e.clipe || 'o clipe'}`;
    // impacto do vídeo × impacto do clipe
    let txt = '';
    if (temTrecho() && S.impacto !== null) {
      const fv = (S.impacto - S.entrada) / (S.saida - S.entrada);
      if (e.impacto !== null && e.impacto !== undefined) {
        const d = fv - e.impacto;
        txt = `Impacto: vídeo em ${Math.round(fv * 100)}% do trecho, clipe em ${Math.round(e.impacto * 100)}%. ` +
          (Math.abs(d) < 0.005 ? 'Iguais.' : `O ${d > 0 ? 'vídeo' : 'clipe'} acerta ${fmt(Math.abs(d) * 100, 1)} pontos depois ` +
          `(${fmt(Math.abs(d) * e.duracao * 1000, 0)} ms no tempo do clipe; ${fmt(Math.abs(d) * (S.saida - S.entrada) * 1000, 0)} ms no do vídeo).`);
      } else txt = `Impacto do vídeo em ${Math.round(fv * 100)}% do trecho; este clipe não tem acerto marcado.`;
    }
    $('v-impacto-dif').textContent = txt;
    montaPares();
    desenhaFaixa(); textoTempo();
    H.marcasMudaram();
  }

  // ---- partida ---------------------------------------------------------------------------------------------------------
  async function iniciar() {
    let d = { pasta: null, videos: [] };
    try { d = await (await fetch('/videos.json', { cache: 'no-store' })).json(); } catch (e) { /* sem vídeos */ }
    S.lista = d.videos.map((v) => ({ ...v, _busca: textoBusca(v) }));
    S.pasta = d.pasta;
    $('v-sem').hidden = S.lista.length > 0;
    $('v-com').hidden = S.lista.length === 0;
    montaLista();
    modo('lado');
    await lerPares();
  }

  return {
    iniciar, tick,
    /** o herói mudou de quadro (parado, quadro a quadro, barra): o vídeo segue se estiver junto */
    aoMostrarQuadro: () => { if (S.juntos) sincroniza(); },
    /** trocou o clipe: desliga o "juntos" (o trecho era de outro movimento) e mostra os pares dele */
    aoTrocarClipe: () => { if (S.juntos) { S.juntos = false; video.pause(); video.playbackRate = S.vel; } atualiza(); },
    paresDo: (clipe) => S.pares.filter((p) => p.clipe === clipe).length,
    /** fração do clipe onde cai o impacto do vídeo (para a faixa do herói), ou nulo */
    impactoNoClipe: () => (temTrecho() && S.impacto !== null ? (S.impacto - S.entrada) / (S.saida - S.entrada) : null),
  };
}
