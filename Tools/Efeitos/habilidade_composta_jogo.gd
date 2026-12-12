extends SceneTree
## F2-E5a: confere, DENTRO do jogo desconectado, a composicao de habilidade ligada no jogo atras da chave
## MU_HABILIDADE_COMPOSTA (que nasce DESLIGADA). O golpe sai pelo caminho do jogo (CastSingleAsync -> PlaySkill ->
## StartSkillTrail -> ReachImpactAsync -> ShowSkillEffect); aqui so se poe a arma na mao, o monstro no lugar e o uso da
## habilidade, e se le o que ficou em cena (sempre do NO).
## Precisa do ajudante Tools/Efeitos/AjudanteHabilidadeComposta.cs em Client/Scripts (so na copia de teste, nunca no
## projeto) e da copia compilada. COM JANELA (tira fotos), nunca --headless.
##
## DUAS EXECUCOES, NA MESMA PASTA DE SAIDA, NESTA ORDEM:
##   1) sem a variavel (chave desligada): grava resultado_desligado.json e fotos_desligado/. E o efeito feito a mao de
##      sempre: a arvore dele e comparada, no a no, com a de referencia (o WeaponStrikeVfx.Play chamado direto);
##   2) com MU_HABILIDADE_COMPOSTA=1 (chave ligada): grava resultado.json e fotos/, LE o resultado_desligado.json da
##      mesma pasta e compara com ele o quadro em que o efeito nasce e as posicoes (cauda e ponta da lanca, centro da
##      marca, centro do pulso) no acerto + 3, 9 e 15 quadros; e monta a folha_lado_a_lado.png com as fotos das duas.
##      Sem o resultado_desligado.json na pasta, essas conferencias saem como FALHA (rode a 1 antes).
##
## Uso (da copia de teste, com timeout; nunca no jogo aberto):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este> -- <pasta de saida> [composicao] [chave=valor ...]
## [composicao]: o caminho de um 902.json de teste. Sem ele (ou "-") vale o do jogo, res://Assets/Efeitos/Habilidades/902.json.
## Dele o teste deriva, na pasta de saida, as pastas de teste (boa, corrompida, sem arquivo, ancora que nao resolve: um
## osso que o heroi nao tem) e manda o jogo ler de la (SkillEffectTable.Reload): nada e gravado em Client/Assets.
## Use uma pasta de saida nova a cada par de rodadas (a desligada e a ligada dividem a mesma).
## Tolerancias (opcionais, chave=valor): posicao_m (padrao 0.005), quadros_do_nascimento (padrao 0), vida_s (padrao 0.40),
## alvo_m (padrao 0.01: quanto o alvo MEDIDO no acerto, do no do monstro nos eixos do heroi, pode fugir da distancia
## pedida) e alvo_do_condutor_m (padrao 0.001: quanto o alvo que o condutor recebeu pode fugir do medido).
##
## Casos: a Estocada (902) contra o alvo a 1,6, 2,0 e 3,0 m; e as quedas (o golpe sai, o efeito sai feito a mao):
## arquivo corrompido, arquivo ausente, ancora que nao resolve (dois golpes: um aviso so), habilidade sem arquivo
## (Golpe Ascendente, 903); e a falha passageira (TryPlay chamado direto sem AnimationPlayer: devolve falso, um aviso
## so, a habilidade NAO fica quebrada, e o golpe seguinte sai composto). Com a chave desligada, os mesmos casos, e a
## tabela nao pode ter lido nada.
## Cada linha termina em "ok", "FALHA" (erro objetivo), "AVISO" (aviso tecnico: a tolerancia e proposta, nao regra; e a
## classe das posicoes acima da tolerancia) ou "MEDIDA" (medida sem referencia: so escreve os numeros, nao conta).
## CODIGO DE SAIDA: 0 so com 0 falhas E 0 avisos tecnicos; 1 com alguma falha; 2 sem falha mas com aviso tecnico. A
## ultima linha do log diz qual foi.
## O raio-x da lanca (lacuna L2) e MEDIDA: a cauda e a ponta dele dos dois lados, a cada distancia. No feito a mao ele
## comeca a 1,0 m do heroi; no composto, a 1,0 m antes do alvo: so coincidem com o alvo a 2,0 m, e so ali uma
## diferenca acima da tolerancia de posicao vira aviso tecnico.
##
## O QUE ESTE TESTE NAO EXERCITA
## - A velocidade do golpe e a do jogo para a Estocada (1,25x neste heroi); nenhuma outra foi exercitada aqui.
## - A referencia da arvore do feito a mao e o WeaponStrikeVfx.Play chamado direto NA MESMA RODADA (o arquivo nao e
##   tocado pela F2-E5), nao uma arvore gravada antes da mudanca.
## - A falha passageira e provocada pela entrada do jogo chamada direto (TryPlay), nao por um golpe do jogo sem clipe.

const HELPER := "res://Scripts/AjudanteHabilidadeComposta.cs"
const FORMAT := "habilidade-composta-jogo"
const VERSION := 1
const TIME_LIMIT_S := 320.0
const SKILL := 902            # Estocada
const SKILL_NO_FILE := 903    # Golpe Ascendente: nao tem arquivo na pasta
const SWORD := 903            # o item da mao direita (a espada da composicao de prova)
const DISTANCES := [1.6, 2.0, 3.0]
const PHOTO_DISTANCES := [2.0, 3.0]
const PHOTO_FRAMES := [0, 3, 9, 18]                       # quadros depois do acerto: 0; 0,05; 0,15 e 0,30 s
const PHOTO_NAMES := ["0_00", "0_05", "0_15", "0_30"]
const POINT_FRAMES := [3, 9, 15]
const POINTS := ["lanca_cauda", "lanca_ponta", "marca_centro", "pulso_centro"]
const POINT_PIECE := {"lanca_cauda": "lanca", "lanca_ponta": "lanca", "marca_centro": "marca", "pulso_centro": "pulso"}
const EXPECT_PIECES := 9      # a composicao de prova: 9 pecas, 1 rajada, 1 clarao (contrato da F2-E5, secao 5)
const EXPECT_BURSTS := 1
const EXPECT_FLASHES := 1
const FRAME_S := 1.0 / 60.0
const XRAY_EQUAL_AT_M := 2.0  # a distancia em que o raio-x da lanca dos dois lados tem de coincidir (lacuna L2)
const SETTLE_FRAMES_MIN := 50 # quadros de espera antes de cada golpe; depois, ate o alvo parar e o clipe do golpe anterior acabar
const SETTLE_FRAMES_MAX := 300
const AGE_TOLERANCE_S := 1e-6 # a idade do efeito tem de ser a mesma nas duas rodadas para as posicoes serem comparaveis
const LEGEND := "ESQUERDA: chave DESLIGADA (o efeito feito a mao de sempre).   DIREITA: chave LIGADA (a composicao da bancada).\nProva do caminho bancada -> jogo; nao e arte (#217). A chave nasce e fica desligada.\nLinhas: alvo a 2,0 m e a 3,0 m; acerto + 0; 0,05; 0,15 e 0,30 s. Camera do jogo.\nLacunas que se veem: L3 (anel de 32 fatias no feito a mao); L2 (raio-x); L5 (faiscas: sorteio proprio, sem amortecimento,\noutra malha); L4 (ordem de desenho do sulco); L7 (com o golpe acima de 1x o pulso composto sai antes)."

var out_dir := ""
var photo_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var caption: Label
var target := -1
var hero_at := Vector3.ZERO
var side := Vector3.ZERO
var started := 0
var done := false
var enabled := false
var folders: Dictionary = {}
var skill_clips: Array = []
var failures: Array = []
var warnings: Array = []
var measures: Array = []
var lines: Array = []
var result := {}
var off_result: Dictionary = {}
var position_tolerance_m := 0.005
var birth_frame_tolerance := 0
var life_s := 0.40
var target_tolerance_m := 0.01
var conductor_tolerance_m := 0.001

func _initialize() -> void:
	started = Time.get_ticks_msec()
	_run.call_deferred()

## o relogio do roteiro: chamado pelo motor a cada quadro
func _process(_delta: float) -> bool:
	if not done and Time.get_ticks_msec() - started > TIME_LIMIT_S * 1000.0:
		check("roteiro", "tempo-limite", "FALHA", "passou de %d s" % int(TIME_LIMIT_S))
		finish()
	return false

## Uma linha terminada em ok, FALHA (erro objetivo), AVISO (aviso tecnico) ou MEDIDA (medida sem referencia: nao conta).
func check(case_name: String, what: String, state: String, detail: String) -> void:
	var line := "%s: %s: %s: %s" % [case_name, what, detail, state]
	lines.append(line)
	print("   ", line)
	if state == "FALHA":
		failures.append(line)
	elif state == "AVISO":
		warnings.append(line)
	elif state == "MEDIDA":
		measures.append(line)

func verdict(good: bool) -> String:
	return "ok" if good else "FALHA"

func finish() -> void:
	if done:
		return
	done = true
	result["linhas"] = lines
	result["falhas"] = failures
	result["avisos_tecnicos"] = warnings
	result["medidas_sem_referencia"] = measures
	result["ok"] = failures.is_empty()
	# 0 so com 0 falhas E 0 avisos tecnicos; 1 com falha; 2 sem falha mas com aviso tecnico
	var code := 1 if not failures.is_empty() else (2 if not warnings.is_empty() else 0)
	result["codigo_de_saida"] = code
	if out_dir != "":
		var path := "%s/%s" % [out_dir, "resultado.json" if enabled else "resultado_desligado.json"]
		var f := FileAccess.open(path, FileAccess.WRITE)
		if f != null:
			f.store_string(JSON.stringify(result, " ", false))
			f.close()
		else:
			printerr("ERRO: nao consegui gravar ", path)
	if not failures.is_empty():
		printerr("RESUMO DAS FALHAS (as mesmas linhas de cima, repetidas aqui; nao sao outras):")
	for line in failures:
		printerr("FALHA: ", line)
	for line in warnings:
		printerr("AVISO TECNICO: ", line)
	var how := "tudo conferiu" if code == 0 else ("NAO conferiu" if code == 1 else "sem falha, mas COM AVISO TECNICO (leia as linhas AVISO)")
	print("habilidade composta (chave %s): %s: %d linhas, %d falhas, %d avisos tecnicos, %d medidas sem referencia. Codigo de saida %d (0 = sem falha e sem aviso; 1 = falha; 2 = so aviso tecnico)" % [
		"LIGADA" if enabled else "desligada", how, lines.size(), failures.size(), warnings.size(), measures.size(), code])
	quit(code)

func wait_f(count: int) -> void:
	for i in count:
		await process_frame

func across() -> Vector3:
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func put(at: Vector3) -> void:
	helper.Stop(game)
	player.global_position = Vector3(at.x, 0.1, at.z)

func meters(v: float) -> String:
	return ("%.1f" % v).replace(".", "_")

## A foto do quadro (camera do jogo), com a legenda dentro do recorte central que vai para a folha. Devolve o nome, ou "" sem imagem.
func photo(file: String, text: String) -> String:
	caption.text = text
	caption.visible = true
	await RenderingServer.frame_post_draw
	var image: Image = root.get_texture().get_image()
	caption.visible = false
	if image == null or image.is_empty():
		return ""
	if image.save_png("%s/%s" % [photo_dir, file]) != OK:
		return ""
	return file

func distance3(a: Array, b: Array) -> float:
	return Vector3(float(a[0]) - float(b[0]), float(a[1]) - float(b[1]), float(a[2]) - float(b[2])).length()

## Um golpe pela funcao do jogo, quadro a quadro. Devolve o que ficou em cena: de que lado saiu o efeito, quando nasceu
## e sumiu, os nos compostos, as raizes feitas a mao, os rastros, os pontos e (no feito a mao) a arvore contra a referencia.
func strike(case_name: String, skill: int, dist: float, take_photos: bool) -> Dictionary:
	var clip: String = str(helper.SkillClip(game, skill))
	var target_at := hero_at + side * dist
	put(hero_at)
	helper.Place(game, target, target_at)
	helper.Heal(game)
	# espera o jogo acabar de levar o monstro ate o ponto (ele anda ate la; acima de 4 m, pula): parado ha 2 quadros
	var last_at := Vector3.INF
	var settled := 0
	for i in SETTLE_FRAMES_MAX:
		helper.Hold(game, target, target_at)
		await process_frame
		var now_at: Vector3 = (helper.Monster(game, target) as Dictionary).get("at", Vector3.INF)
		settled = settled + 1 if now_at.distance_to(last_at) < 0.000001 else 0
		last_at = now_at
		var before: Dictionary = helper.State(game)
		var busy := bool(before["em_voo"]) or (bool(before["tocando"]) and skill_clips.has(str(before["clipe"])))
		if i >= SETTLE_FRAMES_MIN and settled >= 2 and not busy:
			break
	var hp_before := int((helper.Monster(game, target) as Dictionary).get("hp", 0))
	var out := {"nome": case_name, "habilidade": skill, "clipe_esperado": clip, "distancia_pedida_m": dist, "lado": "", "nasce_no_quadro": -1, "some_no_quadro": -1,
		"pontos": {}, "fotos": [], "arvore": {}, "alvo_parado": settled >= 2}
	var cast: Dictionary = helper.Cast(game, skill, target)
	if not bool(cast.get("ok", false)):
		out["erro"] = str(cast.get("erro", "?"))
		return out
	var born := -1
	var gone := -1
	var clip_seen := false
	var composed_max := 0
	var composed_trails_max := 0
	var hand_roots_max := 0
	var last_clock := -1.0
	var trail_ids := {}
	var mounted := {}
	for f in 320:
		helper.Hold(game, target, target_at)
		await process_frame
		if f % 30 == 0:
			helper.Heal(game)
		var st: Dictionary = helper.State(game)
		if bool(st["tocando"]) and str(st["clipe"]) == clip:
			clip_seen = true
		var sc: Dictionary = helper.Scene(game)
		var comp: Dictionary = sc["compostos"]
		composed_max = maxi(composed_max, int(comp["total"]))
		composed_trails_max = maxi(composed_trails_max, int(comp["fitas_compostas"]))
		hand_roots_max = maxi(hand_roots_max, (sc["raizes_a_mao"] as Array).size())
		for id in sc["rastros"]:
			trail_ids[str(id)] = true
		var has_composed := sc.has("condutor")
		var has_hand := sc.has("raiz_a_mao")
		if born < 0 and (has_composed or has_hand):
			born = f
			out["lado"] = "composto" if has_composed else "a_mao"
			out["nasce_no_quadro"] = f
			out["nasce"] = {"clipe": st["clipe"], "ponto_s": st["ponto_s"], "duracao_s": st["duracao_s"], "velocidade": st["velocidade"],
				"fracao_do_clipe": float(st["ponto_s"]) / maxf(float(st["duracao_s"]), 0.0001)}
			var seen: Dictionary = helper.Points(game, target)
			if seen.has("alvo"):
				out["alvo_medido"] = {"frente_m": seen["alvo"][0], "lateral_m": seen["alvo"][2], "distancia_m": seen["distancia_do_alvo_m"]}
			if has_composed:
				mounted = (sc["condutor"] as Dictionary).duplicate(true)
				out["condutor"] = mounted
			else:
				out["raiz_a_mao"] = (sc["raiz_a_mao"] as Dictionary).duplicate(true)
		if born >= 0:
			var k := f - born
			if has_composed:
				last_clock = float(sc["condutor"]["tempo_real_s"])
			elif has_hand:
				last_clock = float(sc["raiz_a_mao"]["idade_s"])
			if POINT_FRAMES.has(k) and (has_composed or has_hand):
				(out["pontos"] as Dictionary)[str(k)] = helper.Points(game, target)
			if k == POINT_FRAMES[0] and has_hand and not has_composed:
				out["arvore"] = helper.Tree(game, skill, target)
			if take_photos and PHOTO_FRAMES.has(k):
				var i := PHOTO_FRAMES.find(k)
				var file := "%s_%sm_t%s.png" % ["ligada" if enabled else "desligada", meters(dist), PHOTO_NAMES[i]]
				var text := "%s  alvo a %s m  acerto + %s s" % ["LIGADA (composta)" if enabled else "DESLIGADA (feita a mao)", ("%.1f" % dist).replace(".", ","), str(PHOTO_NAMES[i]).replace("_", ",")]
				var saved: String = await photo(file, text)
				(out["fotos"] as Array).append({"quadro": k, "arquivo": saved, "ok": saved != ""})
			if gone < 0 and k > 0 and not has_composed and not has_hand:
				gone = f
				out["some_no_quadro"] = f
		if gone >= 0 and (sc["rastros"] as Array).is_empty() and f - gone >= 6:
			break
		if born < 0 and f > 240:
			break
	await wait_f(12)
	var left: Dictionary = helper.Scene(game)
	var end: Dictionary = helper.State(game)
	var hp_after := int((helper.Monster(game, target) as Dictionary).get("hp", 0))
	out["golpe_tocou"] = clip_seen
	out["compostos_max"] = composed_max
	out["fitas_compostas_max"] = composed_trails_max
	out["raizes_a_mao_max"] = hand_roots_max
	out["rastros_do_jogo"] = trail_ids.size()
	out["ultimo_relogio_s"] = last_clock
	out["quadros_de_vida"] = gone - born if gone >= 0 and born >= 0 else -1
	out["vida_do_monstro"] = [hp_before, hp_after]
	out["dano_saiu"] = hp_after < hp_before
	out["em_voo_no_fim"] = end["em_voo"]
	out["sobrou"] = {"compostos": int(left["compostos"]["total"]), "raizes_a_mao": (left["raizes_a_mao"] as Array).size(), "rastros": (left["rastros"] as Array).size(),
		"condutores_vivos": left["condutores_vivos"]}
	return out

## O que vale para todo golpe, nas duas posicoes da chave: o golpe tocou, o dano saiu (nenhuma excecao cortou o golpe
## entre o efeito e o dano), exatamente 1 rastro do jogo, nenhuma fita composta, e nada sobrou em cena.
func common_checks(c: Dictionary) -> void:
	var n := str(c["nome"])
	if c.has("erro"):
		check(n, "o golpe", "FALHA", "nao saiu: %s" % str(c["erro"]))
		return
	if not bool(c["alvo_parado"]):
		check(n, "alvo parado antes do golpe", "FALHA", "o monstro de prova nao parou no ponto em %d quadros" % SETTLE_FRAMES_MAX)
	check(n, "o golpe sai", verdict(bool(c["golpe_tocou"]) and bool(c["dano_saiu"]) and not bool(c["em_voo_no_fim"])),
		"clipe %s %s; vida do monstro de %d para %d (o dano vem depois do efeito: se caiu, nenhuma excecao cortou o golpe); habilidade em voo no fim: %s" % [
			str(c["clipe_esperado"]), "tocou" if bool(c["golpe_tocou"]) else "NAO TOCOU", int(c["vida_do_monstro"][0]), int(c["vida_do_monstro"][1]), "sim" if bool(c["em_voo_no_fim"]) else "nao"])
	var seen: Dictionary = c.get("alvo_medido", {})
	if seen.is_empty():
		check(n, "alvo no lugar", "FALHA", "nao medi o alvo no acerto (o efeito nao nasceu)")
	else:
		check(n, "alvo no lugar", verdict(absf(float(seen["frente_m"]) - float(c["distancia_pedida_m"])) <= target_tolerance_m and absf(float(seen["lateral_m"])) <= target_tolerance_m),
			"no acerto o monstro estava a %.4f m a frente e %.4f m de lado do heroi (medido do no; pedido %.1f e 0; diferenca aceita %.3f m)" % [
				float(seen["frente_m"]), float(seen["lateral_m"]), float(c["distancia_pedida_m"]), target_tolerance_m])
	check(n, "o rastro e o do jogo", verdict(int(c["rastros_do_jogo"]) == 1 and int(c["fitas_compostas_max"]) == 0),
		"%d WeaponTrail no golpe (esperado 1), %d ComposedTrailMesh (esperado 0)" % [int(c["rastros_do_jogo"]), int(c["fitas_compostas_max"])])
	var left: Dictionary = c["sobrou"]
	check(n, "nada sobra", verdict(int(left["compostos"]) == 0 and int(left["raizes_a_mao"]) == 0 and int(left["rastros"]) == 0 and int(left["condutores_vivos"]) == 0),
		"no fim: %d nos compostos, %d raizes feitas a mao, %d rastros, %d condutores vivos" % [int(left["compostos"]), int(left["raizes_a_mao"]), int(left["rastros"]), int(left["condutores_vivos"])])

## O efeito saiu feito a mao, sem nenhum no composto em nenhum quadro, e a arvore dele e a de referencia.
func hand_checks(c: Dictionary) -> void:
	var n := str(c["nome"])
	if c.has("erro"):
		return
	check(n, "o efeito sai feito a mao", verdict(str(c["lado"]) == "a_mao" and int(c["compostos_max"]) == 0),
		"lado \"%s\"; %d nos compostos no pior quadro (esperado 0); nasce no quadro %d depois do lancamento" % [str(c["lado"]), int(c["compostos_max"]), int(c["nasce_no_quadro"])])
	var tree: Dictionary = c["arvore"]
	if tree.is_empty() or not bool(tree.get("ok", false)):
		check(n, "arvore do feito a mao x referencia", "FALHA", "nao comparei: %s" % str(tree.get("erro", "o efeito feito a mao nao estava em cena no quadro da comparacao")))
		return
	var diffs: Array = tree["diferencas"]
	check(n, "arvore do feito a mao x referencia", verdict(bool(tree["igual"])),
		"%d nos comparados com a arvore do WeaponStrikeVfx.Play chamado direto (idade %.4f s, tolerancia %s), %d diferencas%s; nomes: %d comparados (dados pelo codigo) e %d NAO comparados (gerados pelo motor, comecam com @: vale a classe do no); %d parametros por instancia sem comparar (o no nao os definiu)" % [
			int(tree["nos"]), float(tree["idade_s"]), str(tree["tolerancia"]), diffs.size(), "" if diffs.is_empty() else " (a primeira: %s)" % str(diffs[0]),
			int(tree["nomes_comparados"]), int(tree["nomes_gerados_pelo_motor"]), int(tree["sem_comparar_por_instancia"])])

## O efeito saiu composto: montado inteiro, nenhuma raiz feita a mao, e some no prazo.
func composed_checks(c: Dictionary) -> void:
	var n := str(c["nome"])
	if c.has("erro"):
		return
	var m: Dictionary = (c.get("condutor", {}) as Dictionary).get("montado", {})
	check(n, "o composto montado", verdict(str(c["lado"]) == "composto" and int(m.get("pecas", -1)) == EXPECT_PIECES and int(m.get("rajadas", -1)) == EXPECT_BURSTS and int(m.get("claroes", -1)) == EXPECT_FLASHES),
		"lado \"%s\"; %d pecas, %d rajadas, %d claroes (esperado %d, %d, %d)" % [str(c["lado"]), int(m.get("pecas", -1)), int(m.get("rajadas", -1)), int(m.get("claroes", -1)), EXPECT_PIECES, EXPECT_BURSTS, EXPECT_FLASHES])
	check(n, "nenhuma raiz do feito a mao", verdict(int(c["raizes_a_mao_max"]) == 0), "%d no pior quadro" % int(c["raizes_a_mao_max"]))
	if c.has("condutor"):
		var k: Dictionary = c["condutor"]
		var real: Array = k["alvo"]
		var seen: Dictionary = c.get("alvo_medido", {})
		if seen.is_empty():
			check(n, "alvo real", "FALHA", "nao medi o alvo no acerto")
		else:
			check(n, "alvo real", verdict(absf(float(real[0]) - float(seen["frente_m"])) <= conductor_tolerance_m and absf(float(real[1]) - float(seen["lateral_m"])) <= conductor_tolerance_m),
				"o condutor recebeu o alvo a %.4f m a frente e %.4f m de lado; medido do no no acerto: %.4f e %.4f (diferenca aceita %.4f m)" % [
					float(real[0]), float(real[1]), float(seen["frente_m"]), float(seen["lateral_m"]), conductor_tolerance_m])
	# o prazo: o relogio do condutor (tempo real desde o acerto) no ultimo quadro em que ele ainda estava em cena
	var limit := life_s + FRAME_S + AGE_TOLERANCE_S
	check(n, "some no prazo", verdict(int(c["some_no_quadro"]) >= 0 and float(c["ultimo_relogio_s"]) <= limit),
		"ultimo quadro em cena com %.4f s de tempo real desde o acerto (limite %.2f s + 1 quadro = %.4f s); %d quadros entre nascer e sumir" % [float(c["ultimo_relogio_s"]), life_s, limit, int(c["quadros_de_vida"])])

func find_case(list: Array, case_name: String) -> Dictionary:
	for c in list:
		if str((c as Dictionary).get("nome", "")) == case_name:
			return c
	return {}

## Chave ligada: o composto contra o feito a mao da rodada desligada (o resultado_desligado.json da mesma pasta).
func compare_with_off(c: Dictionary) -> void:
	var n := str(c["nome"])
	if c.has("erro"):
		return
	var off: Dictionary = find_case(off_result.get("casos", []), n)
	if off.is_empty():
		check(n, "nasce no quadro do feito a mao", "FALHA", "nao ha resultado_desligado.json desta pasta com este caso: rode antes a rodada desligada")
		check(n, "posicoes x o feito a mao", "FALHA", "nao ha resultado_desligado.json desta pasta com este caso: rode antes a rodada desligada")
		return
	var gap := absi(int(c["nasce_no_quadro"]) - int(off["nasce_no_quadro"]))
	check(n, "nasce no quadro do feito a mao", verdict(int(c["nasce_no_quadro"]) >= 0 and gap <= birth_frame_tolerance),
		"composto no quadro %d depois do lancamento, feito a mao no quadro %d (diferenca aceita: %d quadros)" % [int(c["nasce_no_quadro"]), int(off["nasce_no_quadro"]), birth_frame_tolerance])
	var worst := 0.0
	var where := ""
	var compared := 0
	var problems: Array = []
	var table := {}
	for k in POINT_FRAMES:
		var mine: Dictionary = (c["pontos"] as Dictionary).get(str(k), {})
		var theirs: Dictionary = (off["pontos"] as Dictionary).get(str(k), {})
		if mine.is_empty() or theirs.is_empty() or str(mine.get("lado", "")) != "composto" or str(theirs.get("lado", "")) != "a_mao":
			problems.append("acerto + %d quadros: falta um dos lados" % k)
			continue
		if absf(float(mine["idade_s"]) - float(theirs["idade_s"])) > AGE_TOLERANCE_S:
			problems.append("acerto + %d quadros: idades diferentes (%.6f s x %.6f s)" % [k, float(mine["idade_s"]), float(theirs["idade_s"])])
			continue
		var row := {}
		for p in POINTS:
			if not mine.has(p) or not theirs.has(p):
				problems.append("acerto + %d quadros: falta o ponto %s" % [k, p])
				continue
			var piece: String = POINT_PIECE[p]
			var seen_mine := bool((mine["visivel"] as Dictionary).get(piece, false))
			var seen_theirs := bool((theirs["visivel"] as Dictionary).get(piece, false))
			var d := distance3(mine[p], theirs[p])
			row[p] = {"composto": mine[p], "a_mao": theirs[p], "diferenca_m": d, "visivel_composto": seen_mine, "visivel_a_mao": seen_theirs}
			if seen_mine != seen_theirs:
				problems.append("acerto + %d quadros: %s visivel so de um lado (composto %s, a mao %s)" % [k, piece, str(seen_mine), str(seen_theirs)])
			compared += 1
			if d > worst:
				worst = d
				where = "%s no acerto + %d quadros" % [p, k]
		table[str(k)] = row
	c["posicoes_x_a_mao"] = {"tolerancia_m": position_tolerance_m, "maior_diferenca_m": worst, "onde": where, "comparados": compared, "problemas": problems, "quadros": table,
		"distancia_do_alvo_m": [(c["pontos"] as Dictionary).get(str(POINT_FRAMES[0]), {}).get("distancia_do_alvo_m", -1.0), (off["pontos"] as Dictionary).get(str(POINT_FRAMES[0]), {}).get("distancia_do_alvo_m", -1.0)]}
	var expected := POINT_FRAMES.size() * POINTS.size()
	if compared < expected or not problems.is_empty():
		check(n, "posicoes x o feito a mao", "FALHA", "%d de %d pontos comparados; %s" % [compared, expected, "; ".join(PackedStringArray(problems))])
	else:
		# aviso tecnico (contrato, secao 5): acima da tolerancia a linha sai como AVISO, com o numero, e nao como erro objetivo
		check(n, "posicoes x o feito a mao", "ok" if worst <= position_tolerance_m else "AVISO",
			"%d pontos (cauda e ponta da lanca, centro da marca, centro do pulso, no acerto + 3, 9 e 15 quadros), nos eixos do heroi: maior diferenca %.5f m em %s (tolerancia %.4f m)" % [
				compared, worst, where, position_tolerance_m])

## O raio-x da lanca num quadro: onde comeca (a frente do heroi), o comprimento, a cauda e a ponta, lidos do no.
func xray_span(points: Dictionary) -> Dictionary:
	if points.is_empty() or not points.has("lanca_xray_cauda") or not points.has("lanca_xray_ponta"):
		return {"existe": false}
	var tail: Array = points["lanca_xray_cauda"]
	var tip: Array = points["lanca_xray_ponta"]
	return {"existe": true, "cauda": tail, "ponta": tip, "comeca_a_m": float(tail[0]), "comprimento_m": distance3(tail, tip),
		"visivel": bool((points.get("visivel", {}) as Dictionary).get("lanca_xray", false))}

func xray_text(span: Dictionary) -> String:
	if not bool(span["existe"]):
		return "sem raio-x"
	return "comeca a %.4f m do heroi com %.4f m" % [float(span["comeca_a_m"]), float(span["comprimento_m"])]

## MEDIDA SEM REFERENCIA (lacuna L2): o raio-x da lanca dos dois lados, no acerto + 3 quadros. Nao conta como falha nem
## como aviso: escreve os numeros. So a 2,0 m, onde os dois tem de coincidir, uma diferenca acima da tolerancia de
## posicao (ou o raio-x faltar de um lado) vira aviso tecnico.
func xray_measure(c: Dictionary) -> void:
	var n := str(c["nome"])
	if c.has("erro"):
		return
	var off: Dictionary = find_case(off_result.get("casos", []), n)
	var k := str(POINT_FRAMES[0])
	var mine: Dictionary = (c["pontos"] as Dictionary).get(k, {})
	var theirs: Dictionary = {}
	if not off.is_empty():
		theirs = (off["pontos"] as Dictionary).get(k, {})
	var composed := xray_span(mine)
	var hand := xray_span(theirs)
	var both := bool(composed["existe"]) and bool(hand["existe"])
	var text := "acerto + %d quadros, nos eixos do heroi: feito a mao %s; composto %s" % [int(POINT_FRAMES[0]), xray_text(hand), xray_text(composed)]
	var worst := 0.0
	if both:
		var tail_gap := distance3(composed["cauda"], hand["cauda"])
		var tip_gap := distance3(composed["ponta"], hand["ponta"])
		worst = maxf(tail_gap, tip_gap)
		text += "; diferenca: cauda %.4f m, ponta %.4f m" % [tail_gap, tip_gap]
	c["raio_x_da_lanca"] = {"classe": "medida sem referencia (lacuna L2)", "quadro": POINT_FRAMES[0], "composto": composed, "a_mao": hand, "maior_diferenca_m": worst,
		"tem_de_coincidir": absf(float(c["distancia_pedida_m"]) - XRAY_EQUAL_AT_M) < 0.001}
	if bool(c["raio_x_da_lanca"]["tem_de_coincidir"]) and (not both or worst > position_tolerance_m):
		check(n, "raio-x da lanca (lacuna L2)", "AVISO", "%s; a %.1f m os dois tinham de coincidir dentro de %.4f m" % [text, XRAY_EQUAL_AT_M, position_tolerance_m])
	else:
		check(n, "raio-x da lanca (lacuna L2)", "MEDIDA", "%s%s" % [text, "; coincidem dentro de %.4f m" % position_tolerance_m if bool(c["raio_x_da_lanca"]["tem_de_coincidir"]) else "; medida sem referencia: nao conta como falha nem como aviso"])

## A FALHA PASSAGEIRA: a entrada do jogo chamada direto sem AnimationPlayer (falta algo do heroi, nao da composicao).
## Chave ligada: devolve falso, UM aviso para as duas chamadas, a habilidade NAO fica quebrada, e o golpe seguinte (pelo
## jogo, com tudo no lugar) sai composto. Chave desligada: devolve falso sem ler nada, e o golpe sai feito a mao.
func transient_case() -> Dictionary:
	var n := "queda: falha passageira (sem AnimationPlayer)"
	helper.UseFolder(str(folders["boa"]))
	var out := {"nome": n, "pasta": folders["boa"], "habilidade": SKILL, "golpes": []}
	var probe: Dictionary = helper.TransientProbe(game, SKILL, target, 2)
	out["consulta_direta"] = probe
	if not bool(probe.get("ok", false)):
		check(n, "consulta direta", "FALHA", "nao consultei: %s" % str(probe.get("erro", "?")))
	elif enabled:
		var texts: Array = probe["textos"]
		var good := not bool(probe["algum_verdadeiro"]) and bool(probe["aceita"]) and int(probe["avisos"]) == 1 and not bool(probe["quebrada"]) and int(probe["condutores_vivos"]) == 0
		check(n, "a falha passageira nao quebra a habilidade", verdict(good),
			"TryPlay chamado direto 2 vezes sem AnimationPlayer: devolveu %s (esperado falso); composicao aceita pela tabela: %s; %d aviso(s) (esperado 1: um por habilidade e por motivo, nao um por chamada); quebrada: %s (esperado nao); %d condutor(es) em cena (esperado 0)%s" % [
				str(probe["devolveu"]), "sim" if bool(probe["aceita"]) else "NAO", int(probe["avisos"]), "SIM" if bool(probe["quebrada"]) else "nao", int(probe["condutores_vivos"]),
				"" if texts.is_empty() else ": " + str(texts[0])])
	else:
		var quiet := not bool(probe["algum_verdadeiro"]) and int(probe["leituras"]) == 0 and int(probe["avisos"]) == 0 and not bool(probe["quebrada"])
		check(n, "chave desligada: a consulta direta nao faz nada", verdict(quiet),
			"TryPlay chamado direto 2 vezes: devolveu %s (esperado falso); LoadCount %d e %d aviso(s) (esperado 0 e 0)" % [str(probe["devolveu"]), int(probe["leituras"]), int(probe["avisos"])])
	var c: Dictionary = await strike("%s (golpe seguinte)" % n, SKILL, 2.0, false)
	(out["golpes"] as Array).append(c)
	common_checks(c)
	if enabled:
		composed_checks(c)
	else:
		hand_checks(c)
	out["tabela"] = helper.Table()
	return out

## Uma queda: a tabela le da pasta dada e o golpe tem de sair com o efeito feito a mao; "notes" = quantos avisos a tabela tem de ter no fim.
func fall(case_name: String, folder: String, skill: int, strikes: int, notes: int, why: String) -> Dictionary:
	helper.UseFolder(folder)
	var out := {"nome": case_name, "pasta": folder, "habilidade": skill, "golpes": [], "avisos_esperados": notes if enabled else 0}
	for i in strikes:
		var c: Dictionary = await strike("%s%s" % [case_name, "" if strikes == 1 else " (golpe %d)" % (i + 1)], skill, 2.0, false)
		(out["golpes"] as Array).append(c)
		common_checks(c)
		hand_checks(c)
		if done:
			return out
	var t: Dictionary = helper.Table()
	out["tabela"] = t
	var got := (t["avisos"] as Array).size()
	var want := int(out["avisos_esperados"])
	check(case_name, "avisos", verdict(got == want), "%d aviso(s) da tabela depois de %d golpe(s), esperado %d (%s)%s" % [got, strikes, want, why, "" if got == 0 else ": " + str(t["avisos"][0])])
	return out

func load_off_result() -> void:
	var path := "%s/resultado_desligado.json" % out_dir
	if not FileAccess.file_exists(path):
		return
	var parsed: Variant = JSON.parse_string(FileAccess.get_file_as_string(path))
	if parsed is Dictionary:
		off_result = parsed

## A folha lado a lado: de cada foto o recorte central (metade da largura e da altura), desligada a esquerda e ligada a
## direita, uma linha por distancia e instante, e a legenda embaixo. So sai quando as fotos das duas rodadas estao na pasta.
func side_by_side() -> void:
	var cells: Array = []
	var missing: Array = []
	for dist in PHOTO_DISTANCES:
		for stamp in PHOTO_NAMES:
			for state in ["desligada", "ligada"]:
				var path := "%s/%s/%s_%sm_t%s.png" % [out_dir, "fotos" if state == "ligada" else "fotos_desligado", state, meters(dist), stamp]
				var image: Image = null
				if FileAccess.file_exists(path):
					image = Image.load_from_file(path)
				if image == null or image.is_empty():
					missing.append(path.get_file())
				cells.append(image)
	if not missing.is_empty():
		result["folha"] = {"arquivo": "", "faltam": missing}
		if enabled:
			check("folha", "folha_lado_a_lado.png", "FALHA", "faltam %d fotos (%s): rode antes a rodada desligada, com janela" % [missing.size(), ", ".join(PackedStringArray(missing))])
		return
	var first: Image = cells[0]
	var cw := int(first.get_width() / 2.0)
	var ch := int(first.get_height() / 2.0)
	var rows := int(cells.size() / 2.0)
	# a legenda: escrita na tela, por cima de um fundo, e fotografada
	var layer := CanvasLayer.new()
	layer.layer = 120
	var back := ColorRect.new()
	back.color = Color(0.06, 0.06, 0.08)
	back.size = Vector2(first.get_width(), first.get_height())
	layer.add_child(back)
	var text := Label.new()
	text.text = LEGEND
	text.position = Vector2(24, 20)
	text.add_theme_font_size_override("font_size", 22)
	layer.add_child(text)
	root.add_child(layer)
	await process_frame
	await RenderingServer.frame_post_draw
	var legend: Image = root.get_texture().get_image()
	layer.queue_free()
	var legend_h := mini(220, first.get_height())
	var sheet := Image.create_empty(cw * 2, ch * rows + legend_h, false, Image.FORMAT_RGB8)
	sheet.fill(Color(0.06, 0.06, 0.08))
	for i in cells.size():
		var cell: Image = cells[i]
		cell.convert(Image.FORMAT_RGB8)
		var from := Rect2i(int((cell.get_width() - cw) / 2.0), int((cell.get_height() - ch) / 2.0), cw, ch)
		sheet.blit_rect(cell, from, Vector2i((i % 2) * cw, int(i / 2.0) * ch))
	if legend != null and not legend.is_empty():
		legend.convert(Image.FORMAT_RGB8)
		sheet.blit_rect(legend, Rect2i(0, 0, mini(cw * 2, legend.get_width()), legend_h), Vector2i(0, ch * rows))
	var saved := sheet.save_png("%s/folha_lado_a_lado.png" % out_dir) == OK
	result["folha"] = {"arquivo": "folha_lado_a_lado.png" if saved else "", "linhas": rows, "recorte_px": [cw, ch], "legenda": LEGEND}
	check("folha", "folha_lado_a_lado.png", verdict(saved), "%d linhas (2 distancias x 4 instantes), desligada a esquerda e ligada a direita, recorte central de %d x %d, com a legenda das lacunas" % [rows, cw, ch])

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	var plain: Array = []
	for a in args:
		var text := str(a)
		if text.begins_with("--"):
			continue # a propria chave (--habilidade-composta) vem junto nos argumentos do usuario
		if text.contains("="):
			var pair := text.split("=", true, 1)
			match pair[0]:
				"posicao_m": position_tolerance_m = float(pair[1])
				"quadros_do_nascimento": birth_frame_tolerance = int(pair[1])
				"vida_s": life_s = float(pair[1])
				"alvo_m": target_tolerance_m = float(pair[1])
				"alvo_do_condutor_m": conductor_tolerance_m = float(pair[1])
				_: printerr("aviso: tolerancia desconhecida ignorada: ", text)
			continue
		plain.append(text)
	if plain.size() < 1:
		printerr("uso: -- <pasta de saida> [composicao 902.json de teste, ou -] [posicao_m=0.005] [quadros_do_nascimento=0] [vida_s=0.40] [alvo_m=0.01] [alvo_do_condutor_m=0.001]")
		done = true
		quit(1)
		return
	out_dir = str(plain[0]).replace("\\", "/").trim_suffix("/")
	var source := str(plain[1]).replace("\\", "/") if plain.size() > 1 and str(plain[1]) != "-" else ""
	DirAccess.make_dir_recursive_absolute(out_dir)
	result = {"formato": FORMAT, "versao": VERSION, "ok": false, "casos": [], "quedas": [],
		"tolerancias": {"posicao_m": position_tolerance_m, "quadros_do_nascimento": birth_frame_tolerance, "vida_s": life_s, "alvo_m": target_tolerance_m, "alvo_do_condutor_m": conductor_tolerance_m, "idade_s": AGE_TOLERANCE_S},
		"como_se_mede": {
			"nasce_no_quadro": "quadros entre o uso da habilidade (CastSingleAsync) e o primeiro quadro em que ha em cena um condutor composto ou uma raiz Vfx_Strike* feita a mao",
			"pontos": "lidos do GlobalTransform dos nos e levados aos eixos do heroi (+X frente, +Y alto, +Z direita, origem nos pes): cauda e ponta da lanca = os extremos da caixa da malha no eixo mais comprido; centros = a origem do no",
			"posicoes_x_a_mao": "distancia em m entre o ponto do composto (rodada ligada) e o do feito a mao (rodada desligada), na mesma idade do efeito; acima da tolerancia e AVISO tecnico, nao FALHA",
			"some_no_prazo": "o tempo real do condutor no ultimo quadro em que ele esta em cena tem de ser no maximo vida_s + 1 quadro",
			"arvore": "o efeito feito a mao que o jogo pos em cena contra o que o WeaponStrikeVfx.Play monta chamado direto com os mesmos argumentos, na mesma idade, no a no",
			"raio_x_da_lanca": "medida sem referencia (lacuna L2): a cauda e a ponta do raio-x da lanca, lidas do no como as da lanca (no feito a mao, a filha Xray da lanca; no composto, a peca lanca_xray), no acerto + 3 quadros; comeca_a_m = a cauda a frente do heroi; so a 2,0 m a diferenca conta, como aviso tecnico",
			"codigo_de_saida": "0 so com 0 falhas e 0 avisos tecnicos; 1 com falha; 2 sem falha mas com aviso tecnico",
			"alvo_medido": "a posicao do no do monstro (os pes: o ponto que o jogo passa ao efeito) nos eixos do heroi, lida no quadro em que o efeito nasce; o monstro de prova fica congelado no ponto (nao persegue o heroi)",
			"fotos": "o quadro desenhado logo depois da leitura da cena (o efeito ja andou mais um quadro; a mesma defasagem nas duas rodadas); os instantes sao quadros contados do nascimento do efeito, a 60 por segundo",
		}}
	if not FileAccess.file_exists(HELPER):
		check("roteiro", "ajudante", "FALHA", "falta %s na copia (copie Tools/Efeitos/AjudanteHabilidadeComposta.cs e compile)" % HELPER)
		finish()
		return
	var helper_script: Variant = load(HELPER)
	helper = helper_script.new() if helper_script != null else null
	if helper == null or not helper.has_method("Tree"):
		check("roteiro", "ajudante", "FALHA", "o ajudante de teste nao carregou (a copia foi compilada com ele?)")
		finish()
		return
	root.add_child(helper)
	enabled = bool(helper.Enabled())
	result["chave_ligada"] = enabled
	photo_dir = "%s/%s" % [out_dir, "fotos" if enabled else "fotos_desligado"]
	DirAccess.make_dir_recursive_absolute(photo_dir)
	if enabled:
		load_off_result()
	result["rodada_desligada_encontrada"] = not off_result.is_empty()

	helper.Setup()
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)  # nao rouba o foco de quem esta jogando
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	await wait_f(420)
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	side = across()
	result["graficos"] = helper.Quality()
	var size := root.get_visible_rect().size
	var layer := CanvasLayer.new()
	layer.layer = 110
	caption = Label.new()
	caption.position = Vector2(size.x * 0.25 + 12.0, size.y * 0.25 + 8.0)  # dentro do recorte central que vai para a folha
	caption.add_theme_font_size_override("font_size", 20)
	caption.visible = false
	layer.add_child(caption)
	root.add_child(layer)

	# as pastas de teste, derivadas da composicao (a do segundo argumento, ou a do jogo)
	var made: Dictionary = helper.Derive(source, SKILL, "%s/%s" % [out_dir, "pastas_de_teste" if enabled else "pastas_de_teste_desligado"])
	if not bool(made.get("ok", false)):
		check("roteiro", "pastas de teste", "FALHA", "nao derivei as pastas de teste: %s" % str(made.get("erro", "?")))
		finish()
		return
	folders = made["pastas"]
	result["composicao"] = {"origem": made["origem"], "sha256": made["sha256"], "ancora_quebrada_na_queda": made["ancora_quebrada"], "de_teste": source != ""}
	print("chave %s; graficos %s; composicao %s" % ["LIGADA" if enabled else "desligada", str(result["graficos"]), str(made["origem"])])

	# um trecho de campo livre: ao lado de um monstro fora da cidade, com os vizinhos adormecidos
	var monster_at := Vector3.ZERO
	for m in helper.Monsters(game):
		if not m["alive"] or m["dormant"]:
			continue
		var at: Vector3 = m["at"]
		put(Vector3(at.x - side.x * 8.0, 0.1, at.z - side.z * 8.0))
		await wait_f(6)
		if not helper.InTown(game):
			target = int(m["id"])
			monster_at = Vector3(at.x, 0, at.z)
			break
	if target < 0:
		check("roteiro", "campo de prova", "FALHA", "nao achei monstro fora da cidade")
		finish()
		return
	hero_at = monster_at - side * 8.0
	for m in helper.Monsters(game):
		if int(m["id"]) != target and m["alive"] and (m["at"] as Vector3).distance_to(monster_at) < 45.0:
			helper.Sleep(game, int(m["id"]))
	put(hero_at)
	var hands: Dictionary = helper.Hands(game, SWORD, 0)
	result["maos"] = hands
	if not bool(hands.get("ok", false)):
		check("roteiro", "arma na mao", "FALHA", "nao pus a espada %d na mao direita: %s" % [SWORD, str(hands.get("erro", "?"))])
		finish()
		return
	skill_clips = [str(helper.SkillClip(game, SKILL)), str(helper.SkillClip(game, SKILL_NO_FILE))]
	result["clipes"] = {str(SKILL): skill_clips[0], str(SKILL_NO_FILE): skill_clips[1]}
	await wait_f(30)

	# a Estocada contra o alvo a 1,6, 2,0 e 3,0 m, com a composicao boa
	helper.UseFolder(str(folders["boa"]))
	var reads_before := int((helper.Table() as Dictionary)["leituras"])
	for dist in DISTANCES:
		var c: Dictionary = await strike("estocada a %s m" % ("%.1f" % dist).replace(".", ","), SKILL, dist, PHOTO_DISTANCES.has(dist))
		(result["casos"] as Array).append(c)
		common_checks(c)
		if enabled:
			composed_checks(c)
			compare_with_off(c)
			xray_measure(c)
		else:
			hand_checks(c)
		for p in c["fotos"]:
			if not bool(p["ok"]):
				check(str(c["nome"]), "foto", "FALHA", "sem imagem no acerto + %d quadros (rode com janela, sem --headless)" % int(p["quadro"]))
		if PHOTO_DISTANCES.has(dist) and (c["fotos"] as Array).size() != PHOTO_FRAMES.size():
			check(str(c["nome"]), "fotos", "FALHA", "%d de %d fotos tiradas" % [(c["fotos"] as Array).size(), PHOTO_FRAMES.size()])
		if done:
			return
	var t: Dictionary = helper.Table()
	result["tabela"] = t
	if enabled:
		var left_out: Array = t["de_fora"]
		var noted := not left_out.is_empty() and str(left_out[0]).contains("rastro(s) ligado(s)") and str(left_out[0]).contains("trocadas pelo alvo real")
		check("tabela", "leu uma vez e anotou o que ficou de fora", verdict(int(t["leituras"]) - reads_before == 1 and (t["avisos"] as Array).is_empty() and (t["habilidades"] as Dictionary).size() == 1 and noted),
			"%d leitura(s) da pasta para %d golpes (esperado 1); %d aviso(s); %d habilidade(s) aceita(s); de fora: %s" % [
				int(t["leituras"]) - reads_before, DISTANCES.size(), (t["avisos"] as Array).size(), (t["habilidades"] as Dictionary).size(), "nada anotado" if left_out.is_empty() else str(left_out[0])])

	# as quedas: o golpe sai e o efeito sai feito a mao
	var falls := [
		["queda: arquivo corrompido", str(folders["corrompido"]), SKILL, 1, 1, "composicao invalida: um aviso por arquivo"],
		["queda: arquivo ausente", str(folders["sem_arquivo"]), SKILL, 1, 0, "sem arquivo para a habilidade: sem aviso"],
		["queda: ancora que nao resolve", str(folders["ancora"]), SKILL, 2, 1, "o efeito nao monta: um aviso por habilidade, mesmo em dois golpes"],
		["queda: habilidade sem arquivo (Golpe Ascendente)", str(folders["boa"]), SKILL_NO_FILE, 1, 0, "a pasta so tem o 902.json: sem aviso"],
	]
	for q in falls:
		var one: Dictionary = await fall(str(q[0]), str(q[1]), int(q[2]), int(q[3]), int(q[4]), str(q[5]))
		(result["quedas"] as Array).append(one)
		if done:
			return
	var passing: Dictionary = await transient_case()
	(result["quedas"] as Array).append(passing)
	if done:
		return
	helper.UseFolder("")

	# a chave desligada nao le nada, nunca; ligada, cada pasta de teste foi lida uma vez
	var end_table: Dictionary = helper.Table()
	result["tabela_no_fim"] = end_table
	if enabled:
		check("tabela", "leituras", verdict(int(end_table["leituras"]) - reads_before == 6), "%d leituras de pasta (esperado 6: a boa, as tres das quedas, a boa de novo e a boa da falha passageira)" % (int(end_table["leituras"]) - reads_before))
	else:
		check("tabela", "chave desligada nao le nada", verdict(int(end_table["leituras"]) == 0 and int(end_table["montados"]) == 0 and (end_table["avisos"] as Array).is_empty() and (end_table["habilidades"] as Dictionary).is_empty()),
			"LoadCount %d, efeitos compostos montados %d, avisos %d, habilidades na tabela %d (esperado 0 em tudo), depois de %d golpes" % [
				int(end_table["leituras"]), int(end_table["montados"]), (end_table["avisos"] as Array).size(), (end_table["habilidades"] as Dictionary).size(), DISTANCES.size() + 6])

	await side_by_side()
	finish()
