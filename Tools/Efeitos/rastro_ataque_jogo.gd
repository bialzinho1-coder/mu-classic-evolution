extends SceneTree
## VFX, 2026-12-10: confere, DENTRO do jogo desconectado, o rastro da arma no ataque normal do heroi.
## O golpe sai pelo caminho do jogo (clique no monstro -> TryAttack -> PlayAttack -> StartAttackTrails); aqui so se poe
## o que esta nas maos, onde esta o monstro e o clique, e se le o que ficou em cena.
## Precisa do ajudante de teste Tools/Efeitos/AjudanteRastroAtaque.cs em Client/Scripts (so na copia de teste, nunca no
## projeto) e da copia compilada.
##
## Casos (tres golpes seguidos em cada um; fitas esperadas por golpe): duas espadas 903 (2), uma espada de uma mao (1),
## espada e escudo (1), espadao de duas maos (1), arco com flechas (0), sem arma (0). Em cada caso: conta as fitas que o
## golpe ligou, tira uma foto do meio do golpe (camera do jogo), manda andar depois do ponto de corte do terceiro golpe e
## confere que nenhuma fita passa de fim + persistencia nem sobra em cena.
## Com a chave ligada faz mais dois: "janela_longa" (so com composicoes de teste: janela ate 95% do clipe, para o andar
## cortar a fita de verdade) e "apanha_e_morre" (levar um golpe no meio nao muda nada; morrer corta a fita).
## Com MU_RASTRO_ATAQUE=0 no ambiente: os mesmos casos, e todos tem de dar zero fitas.
##
## Uso (da copia de teste, com timeout; nunca no jogo aberto):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este> -- <pasta de saida> [composicao da bancada]
## Sem o segundo argumento vale o que o jogo tem em res://Assets/Efeitos/Composicoes. Com ele (o caminho de uma
## composicao da bancada, por exemplo a do AttackDual), o teste deriva dela uma composicao DE TESTE para cada clipe de
## ataque do cavaleiro, na pasta de saida, e manda o jogo ler de la: nada e gravado em Client/Assets.
## Saida: resultado.json (ou resultado_desligado.json) e fotos/ (ou fotos_desligado/). Codigo de saida 0 = tudo conferiu.

const HELPER := "res://Scripts/AjudanteRastroAtaque.cs"
const FORMAT := "rastro-ataque-jogo"
const VERSION := 1
const TIME_LIMIT_S := 270.0
const SWINGS := 3
const ARROWS := 9          # o item "Flechas" (ArcheryRules.Arrows), na mao esquerda
const OVERSTAY_S := 0.05   # quanto uma fita pode passar de fim + persistencia antes de sumir (um quadro lento)
const CUT_KEEP_S := 0.0601 # a persistencia de uma fita cortada (WeaponTrail.Cut: no maximo 0,06 s)
const CASES := [
	{"nome": "duas_espadas", "direita": 903, "esquerda": 903, "quantidade": 1, "fitas": 2, "distancia": 1.6},
	{"nome": "uma_mao", "direita": 903, "esquerda": 0, "quantidade": 1, "fitas": 1, "distancia": 1.6},
	{"nome": "espada_e_escudo", "direita": 903, "esquerda": 15, "quantidade": 1, "fitas": 1, "distancia": 1.6},
	{"nome": "duas_maos", "direita": 904, "esquerda": 0, "quantidade": 1, "fitas": 1, "distancia": 1.6},
	{"nome": "arco", "direita": 8, "esquerda": ARROWS, "quantidade": 100, "fitas": 0, "distancia": 5.0},
	{"nome": "sem_arma", "direita": 0, "esquerda": 0, "quantidade": 1, "fitas": 0, "distancia": 1.6},
]

var out_dir := ""
var photo_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var target := -1
var hero_at := Vector3.ZERO
var side := Vector3.ZERO
var started := 0
var done := false
var enabled := true
var test_folder := ""
var failures: Array = []
var result := {}
# F2-E0: o maior numero de desenhos de composicao (rajada/fita compostas) visto em cena em qualquer quadro; tem de ser 0
var composed_max := 0
# o golpe neste quadro e no anterior (para ver quando um golpe comeca)
var st: Dictionary = {}
var prev_attack := false
var prev_clip := ""
var prev_pos := 0.0
var frame_no := 0

func _initialize() -> void:
	started = Time.get_ticks_msec()
	_run.call_deferred()

## o relogio do roteiro: chamado pelo motor a cada quadro
func _process(_delta: float) -> bool:
	if not done and Time.get_ticks_msec() - started > TIME_LIMIT_S * 1000.0:
		failures.append("tempo-limite de %d s do roteiro" % int(TIME_LIMIT_S))
		finish()
	return false

func finish() -> void:
	if done:
		return
	done = true
	result["compostos_em_cena_max"] = composed_max
	if composed_max > 0:
		failures.append("apareceu desenho de composicao (rajada ou fita composta) em cena: %d; o jogo so pode ligar o rastro da arma" % composed_max)
	result["falhas"] = failures
	result["ok"] = failures.is_empty()
	if out_dir != "":
		var path := "%s/%s" % [out_dir, "resultado.json" if enabled else "resultado_desligado.json"]
		var f := FileAccess.open(path, FileAccess.WRITE)
		if f != null:
			f.store_string(JSON.stringify(result, " ", false))
			f.close()
		else:
			printerr("ERRO: nao consegui gravar ", path)
	for line in failures:
		printerr("FALHA: ", line)
	print("rastro do ataque: %s (%d falhas)" % ["tudo conferiu" if failures.is_empty() else "NAO conferiu", failures.size()])
	quit(0 if failures.is_empty() else 1)

func wait_f(count: int) -> void:
	for i in count:
		await process_frame

func across() -> Vector3:
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func put(at: Vector3) -> void:
	helper.Stop(game)
	player.global_position = Vector3(at.x, 0.1, at.z)

func photo(file: String) -> void:
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_jpg("%s/%s" % [photo_dir, file], 0.9)

## Um quadro do jogo. Devolve true se um golpe normal comecou nele (o clipe Attack/Attack2 entrou, trocou ou voltou ao comeco).
func tick() -> bool:
	await process_frame
	frame_no += 1
	if frame_no % 30 == 0 and not bool(st.get("morto", false)):
		helper.Heal(game)
	st = helper.State(game)
	var clip := str(st["clipe"])
	var attack: bool = bool(st["tocando"]) and (clip == "Attack" or clip == "Attack2")
	var pos := float(st["ponto_s"])
	var began: bool = attack and (not prev_attack or clip != prev_clip or pos < prev_pos - 0.02)
	prev_attack = attack
	prev_clip = clip
	prev_pos = pos
	return began

## Em que fracao do clipe o golpe esta (0 fora de um golpe normal).
func phase() -> float:
	if not prev_attack or float(st["duracao_s"]) <= 0.0:
		return 0.0
	return float(st["ponto_s"]) / float(st["duracao_s"])

## O quanto alguma fita ja passou de fim + persistencia (s); negativo = nenhuma passou.
func overstay(trails: Dictionary) -> float:
	var worst := -1.0
	for t in trails["fitas"]:
		worst = maxf(worst, float(t["idade_s"]) - float(t["fim_s"]) - float(t["persistencia_s"]))
	return worst

## Alguma fita foi cortada (WeaponTrail.Cut encurta a persistencia para 0,06 s)?
func any_cut(trails: Dictionary) -> bool:
	for t in trails["fitas"]:
		if float(t["persistencia_s"]) <= CUT_KEEP_S:
			return true
	return false

## Heroi no lugar, o que o caso manda nas maos, monstro ao alcance. Devolve o que o jogo mostra nas maos.
func prepare(c: Dictionary) -> Dictionary:
	put(hero_at)
	var hands: Dictionary = helper.Hands(game, int(c["direita"]), int(c["esquerda"]), int(c["quantidade"]))
	helper.Place(game, target, hero_at + side * float(c["distancia"]))
	helper.Heal(game)
	await wait_f(50)
	prev_attack = false
	prev_clip = ""
	prev_pos = 0.0
	return hands

func basic_case(c: Dictionary) -> Dictionary:
	var case_name := str(c["nome"])
	var expected := int(c["fitas"]) if enabled else 0
	var hands: Dictionary = await prepare(c)
	var out := {"nome": case_name, "fitas_esperadas_por_golpe": expected, "maos": hands, "golpes": [], "ok": false}
	if not bool(hands.get("ok", false)):
		out["motivo"] = "nao consegui por os itens nas maos: %s" % str(hands.get("erro", "?"))
		failures.append("%s: %s" % [case_name, out["motivo"]])
		return out
	var swings: Array = out["golpes"]
	var cur := {}
	var walked_at := -1
	var third_at := -1
	var gone_at := -1
	var worst := -1.0
	helper.Attack(game, target)
	for f in 900:
		var began: bool = await tick()
		var tr: Dictionary = helper.Trails(game)
		composed_max = maxi(composed_max, int(tr.get("compostos", 0)))
		worst = maxf(worst, overstay(tr))
		if began and swings.size() < SWINGS:
			cur = {"n": swings.size() + 1, "clipe": st["clipe"], "clipe_real": st["clipe_real"], "velocidade": st["velocidade"],
				"duracao_s": st["duracao_s"], "fitas": tr["do_ataque"], "nos_em_cena_max": tr["nos"], "criadas": tr["fitas"], "foto": ""}
			swings.append(cur)
			if swings.size() == SWINGS:
				third_at = f
		if not cur.is_empty():
			cur["nos_em_cena_max"] = maxi(int(cur["nos_em_cena_max"]), int(tr["nos"]))
			if str(cur["foto"]) == "" and phase() >= 0.40:
				cur["foto"] = "%s_golpe%d.jpg" % [case_name, int(cur["n"])]
				await photo(str(cur["foto"]))
		# terceiro golpe: depois do ponto de corte, o clique no chao (andar pode interromper a recuperacao do golpe)
		if third_at >= 0 and walked_at < 0 and (phase() >= maxf(0.6, float(st["corte"]) + 0.03) or f - third_at > 120):
			helper.WalkTo(game, hero_at - side * 5.0)
			walked_at = f
		if walked_at >= 0 and int(tr["nos"]) == 0 and f - walked_at >= 6:
			gone_at = f
			break
		if walked_at >= 0 and f - walked_at > 180:
			break
	await wait_f(30)
	helper.Stop(game)
	var left: Dictionary = helper.Trails(game)
	out["sobra_maxima_s"] = worst
	out["fitas_em_cena_no_fim"] = left["nos"]
	out["quadros_do_terceiro_golpe_ate_sumir"] = gone_at - third_at if gone_at >= 0 and third_at >= 0 else -1
	var why: Array = []
	if swings.size() < SWINGS:
		why.append("so vi %d de %d golpes" % [swings.size(), SWINGS])
	for s in swings:
		if int(s["fitas"]) != expected:
			var extra := ""
			if enabled and expected > 0 and not (result["tabela"]["clipes"] as Dictionary).has(str(s["clipe_real"])):
				extra = " (nao ha composicao para o clipe %s)" % str(s["clipe_real"])
			why.append("golpe %d (%s): %d fitas, esperava %d%s" % [int(s["n"]), str(s["clipe_real"]), int(s["fitas"]), expected, extra])
	if worst > OVERSTAY_S:
		why.append("uma fita passou %.3f s de fim + persistencia" % worst)
	if int(left["nos"]) != 0:
		why.append("%d fitas ficaram em cena" % int(left["nos"]))
	out["ok"] = why.is_empty()
	if not why.is_empty():
		out["motivo"] = "; ".join(PackedStringArray(why))
		failures.append("%s: %s" % [case_name, out["motivo"]])
	print("   %s: %s" % [case_name, "ok" if why.is_empty() else out["motivo"]])
	return out

## Janela ate 95% do clipe (composicoes de teste): andar depois do ponto de corte tem de cortar a fita que ainda desenha.
func long_window_case(source: String) -> Dictionary:
	var out := {"nome": "janela_longa", "ok": false}
	var folder := "%s/composicoes_janela_longa" % out_dir
	var made: Dictionary = helper.DeriveCompositions(source, folder, 0.95)
	if not bool(made.get("ok", false)):
		out["motivo"] = "nao derivei as composicoes de teste: %s" % str(made.get("erro", "?"))
		failures.append("janela_longa: %s" % out["motivo"])
		return out
	helper.UseFolder(folder)
	await prepare(CASES[0])
	helper.Attack(game, target)
	var began_at := -1
	var walked_at := -1
	var gone_at := -1
	var cut_seen := false
	for f in 600:
		var began: bool = await tick()
		var tr: Dictionary = helper.Trails(game)
		composed_max = maxi(composed_max, int(tr.get("compostos", 0)))
		if began and began_at < 0:
			began_at = f
			out["fitas"] = tr["do_ataque"]
			out["criadas"] = tr["fitas"]
		if began_at >= 0 and walked_at < 0 and phase() >= maxf(0.62, float(st["corte"]) + 0.05):
			out["fitas_desenhando_na_ordem"] = tr["do_ataque"]
			out["fracao_do_clipe_na_ordem"] = phase()
			helper.WalkTo(game, hero_at - side * 5.0)
			walked_at = f
		if walked_at >= 0:
			cut_seen = cut_seen or any_cut(tr)
			if int(tr["nos"]) == 0:
				gone_at = f
				break
			if f - walked_at > 120:
				break
	out["clipe_depois"] = st["clipe"]
	out["cortou"] = cut_seen
	out["quadros_da_ordem_ate_sumir"] = gone_at - walked_at if gone_at >= 0 else -1
	helper.Stop(game)
	helper.UseFolder(test_folder)
	var why: Array = []
	if int(out.get("fitas_desenhando_na_ordem", 0)) != 2:
		why.append("na hora da ordem de andar havia %d fitas do golpe (esperava 2)" % int(out.get("fitas_desenhando_na_ordem", 0)))
	if not cut_seen and gone_at < 0:
		why.append("o andar nao cortou a fita")
	if gone_at < 0 or gone_at - walked_at > 20:
		why.append("as fitas nao sumiram em 20 quadros depois da ordem de andar")
	out["ok"] = why.is_empty()
	if not why.is_empty():
		out["motivo"] = "; ".join(PackedStringArray(why))
		failures.append("janela_longa: %s" % out["motivo"])
	print("   janela_longa: %s" % ["ok" if why.is_empty() else out["motivo"]])
	return out

## Levar um golpe no meio do ataque nao troca o clipe nem mexe na fita; morrer no meio corta a fita na hora.
func hurt_and_die_case() -> Dictionary:
	var out := {"nome": "apanha_e_morre", "ok": false}
	await prepare(CASES[0])
	helper.Attack(game, target)
	var stage := 0
	var mark := -1
	var before := 0
	var gone_at := -1
	var cut_seen := false
	for f in 700:
		var began: bool = await tick()
		var tr: Dictionary = helper.Trails(game)
		composed_max = maxi(composed_max, int(tr.get("compostos", 0)))
		if stage == 0 and began:
			stage = 1
		elif stage == 1 and phase() >= 0.22 and int(tr["do_ataque"]) > 0:
			before = int(tr["do_ataque"])
			helper.Hurt(game, 1)
			mark = f
			stage = 2
		elif stage == 2 and f >= mark + 3:
			out["apanhou"] = {"fitas_antes": before, "fitas_depois": tr["do_ataque"], "clipe_depois": st["clipe"], "cortou": any_cut(tr)}
			stage = 3
		elif stage == 3 and began:
			stage = 4
		elif stage == 4 and phase() >= 0.25:
			out["fitas_ao_morrer"] = tr["do_ataque"]
			helper.Kill(game)
			mark = f
			stage = 5
		elif stage == 5:
			cut_seen = cut_seen or any_cut(tr)
			if int(tr["nos"]) == 0:
				gone_at = f
				break
			if f - mark > 120:
				break
	out["morreu"] = {"cortou": cut_seen, "quadros_ate_sumir": gone_at - mark if gone_at >= 0 else -1, "clipe_depois": st.get("clipe", "")}
	var why: Array = []
	if stage < 5:
		why.append("o caso parou na etapa %d (o golpe nao saiu como esperado)" % stage)
	else:
		var hurt: Dictionary = out.get("apanhou", {})
		if int(hurt.get("fitas_depois", -1)) != before or bool(hurt.get("cortou", true)):
			why.append("levar um golpe mexeu na fita (%d -> %d)" % [before, int(hurt.get("fitas_depois", -1))])
		if int(out.get("fitas_ao_morrer", 0)) < 1:
			why.append("nao havia fita na hora da morte")
		if gone_at < 0 or gone_at - mark > 20:
			why.append("as fitas nao sumiram em 20 quadros depois da morte")
	out["ok"] = why.is_empty()
	if not why.is_empty():
		out["motivo"] = "; ".join(PackedStringArray(why))
		failures.append("apanha_e_morre: %s" % out["motivo"])
	print("   apanha_e_morre: %s" % ["ok" if why.is_empty() else out["motivo"]])
	return out

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() < 1:
		printerr("uso: -- <pasta de saida> [composicao da bancada para derivar as de teste]")
		done = true
		quit(1)
		return
	out_dir = str(args[0]).replace("\\", "/").trim_suffix("/")
	var source := str(args[1]).replace("\\", "/") if args.size() > 1 else ""
	DirAccess.make_dir_recursive_absolute(out_dir)
	result = {"formato": FORMAT, "versao": VERSION, "ok": false, "casos": [], "extras": []}
	if not FileAccess.file_exists(HELPER):
		failures.append("falta o ajudante de teste na copia: %s (copie Tools/Efeitos/AjudanteRastroAtaque.cs e compile)" % HELPER)
		finish()
		return
	var helper_script: Variant = load(HELPER)
	helper = helper_script.new() if helper_script != null else null
	if helper == null or not helper.has_method("Trails"):
		failures.append("o ajudante de teste nao carregou (a copia foi compilada com ele?)")
		finish()
		return
	root.add_child(helper)
	enabled = bool(helper.Enabled())
	result["chave_ligada"] = enabled
	photo_dir = "%s/%s" % [out_dir, "fotos" if enabled else "fotos_desligado"]
	DirAccess.make_dir_recursive_absolute(photo_dir)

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

	# composicoes: as de teste (derivadas da que veio no segundo argumento) ou as que o jogo tem
	if source != "":
		test_folder = "%s/composicoes_de_teste" % out_dir
		var made: Dictionary = helper.DeriveCompositions(source, test_folder, 0.0)
		if not bool(made.get("ok", false)):
			failures.append("nao derivei as composicoes de teste de %s: %s" % [source, str(made.get("erro", "?"))])
			finish()
			return
		helper.UseFolder(test_folder)
	result["composicoes_de_teste"] = source != ""
	result["tabela"] = helper.Table()
	# F2-E0: com as composicoes do proprio jogo, o AttackDual.json traz 2 rajadas e o alvo, e o leitor anota que ficaram
	# de fora. A linha descreve o ARQUIVO, nao o que o leitor usa: se ela sumir, o arquivo exportado mudou e isso pede
	# olhar. Quem prova que nenhuma rajada de composicao nasce no golpe e a contagem "compostos" (tem de ser 0 em todo
	# quadro); ela so ve os desenhos de composicao (ComposedBurstView, ComposedTrailMesh), nao um efeito ligado a mao.
	if source == "":
		var dual_left := ""
		for line in result["tabela"].get("de_fora", []):
			if str(line).begins_with("AttackDual.json:"):
				dual_left = str(line)
		if not dual_left.contains("2 rajada"):
			failures.append("o leitor do jogo nao anotou as 2 rajadas do AttackDual.json como deixadas de fora (anotado: '%s')" % dual_left)
	print("chave %s; clipes com fita: %s" % ["ligada" if enabled else "DESLIGADA", str(result["tabela"]["clipes"])])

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
		failures.append("nao achei monstro fora da cidade")
		finish()
		return
	hero_at = monster_at - side * 8.0
	for m in helper.Monsters(game):
		if int(m["id"]) != target and m["alive"] and (m["at"] as Vector3).distance_to(monster_at) < 45.0:
			helper.Sleep(game, int(m["id"]))

	for c in CASES:
		var one: Dictionary = await basic_case(c)
		(result["casos"] as Array).append(one)
		if done:
			return
	if enabled:
		if source != "":
			var long_window: Dictionary = await long_window_case(source)
			(result["extras"] as Array).append(long_window)
		else:
			(result["extras"] as Array).append({"nome": "janela_longa", "ok": null, "rodou": false, "pulado": "so roda com composicoes de teste (segundo argumento)"})
		if done:
			return
		var hurt_and_die: Dictionary = await hurt_and_die_case()
		(result["extras"] as Array).append(hurt_and_die)
	finish()
