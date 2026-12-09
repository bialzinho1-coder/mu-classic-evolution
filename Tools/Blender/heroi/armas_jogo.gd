extends SceneTree
## 2026-12-07: filma o Dark Knight DENTRO do jogo (Game.tscn, offline, com o C# do cliente) com os conjuntos de clipes
## por tipo de arma: Dual (uma espada em cada mao) e 2H (espadao com as duas maos). Pela camera do jogo: parado,
## andando na cidade, correndo no campo, batendo num monstro (o jogo alterna Attack e Attack2) e closes das maos.
## O jogo ainda nao sabe trocar de conjunto: o ajudante de teste (AjudanteHeroi.cs) poe os clipes IdleX/WalkX/RunX/
## AttackX/AttackX2 no lugar de Idle/Walk/Run/Attack/Attack2, troca a malha da espada pela arma pronta, poe o encaixe
## do pegadas.json e prende a segunda arma na mao esquerda. Nada disso muda o jogo: so a copia de teste.
## Uso (sempre com timeout, a partir da copia de teste C:\tmp\mu167, com MU_GRAFICOS_ARQUIVO apontando para fora):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este arquivo> -- <pasta de saida> <pedido.json>
## pedido.json: {"pegadas": arq, "conjuntos": [{"nome": "Dual", "sufixo": "Dual", "direita": glb, "direita_pegada":
##   "uma_mao_direita", "esquerda": glb ou "", "esquerda_pegada": "uma_mao_esquerda"}, ...]}
## Saida: <pasta>/<conjunto>_<tomada>/NNNN.jpg, <pasta>/<conjunto>_*.jpg (fotos), quadros.csv e relato.txt
## (mesmo formato de jogo_heroi.gd: montar_provas.py faz os filmes, as folhas e a conta do deslize).

const HELPER := "res://Scripts/AjudanteHeroi.cs"
const CROP := Vector2i(640, 480)

var out_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var sk: Skeleton3D
var toe_l := -1
var toe_r := -1
var hand_r := -1
var hand_l := -1
var csv: FileAccess
var log_lines: PackedStringArray = []
var last_clip := ""
var zoom := 1.0
var keep_tier := -2
var set_name := ""
var cur_set: Dictionary = {}
var peg: Dictionary = {}

func _initialize() -> void:
	_run.call_deferred()

func say(text: String) -> void:
	print(text)
	log_lines.append(text)

func bone(part: String) -> int:
	for i in sk.get_bone_count():
		if sk.get_bone_name(i).ends_with(part):
			return i
	return -1

func across() -> Vector3:
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func toward_camera() -> Vector3:
	var b := camera.global_transform.basis.z
	return Vector3(b.x, 0, b.z).normalized()

func place_hero(at: Vector3) -> void:
	helper.Stop(game)
	player.global_position = Vector3(at.x, 0.1, at.z)

func wait(frames: int) -> void:
	for f in frames:
		helper.Zoom(game, zoom)
		await process_frame

func bone_world(i: int) -> Vector3:
	return sk.global_transform * sk.get_bone_global_pose(i).origin

func matrix(key: String) -> PackedFloat32Array:
	var out := PackedFloat32Array()
	for row in peg[key]["matriz"]:
		for v in row:
			out.append(float(v))
	return out

## o jogo reveste o heroi (e mostra a espada do arquivo) depois de alguns golpes: repoe as armas do conjunto
func arm_set() -> void:
	if keep_tier >= -1:
		helper.Wear(game, keep_tier, true)

func record(take: String, f: int) -> void:
	helper.Zoom(game, zoom)
	var info: Dictionary = helper.Info(game)
	var l := bone_world(toe_l)
	var r := bone_world(toe_r)
	var h := bone_world(hand_r)
	var p := player.global_position
	csv.store_line("%s;%d;%s;%.4f;%.3f;%s;%.3f;%.3f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f" % [take, f, info["clip"], info["pos"], info["scale"],
		"cidade" if info["in_town"] else "campo", info["walk_speed"], info["velocity"], p.x, p.z, l.x, l.y, l.z, r.x, r.y, r.z, h.x, h.y, h.z])
	if String(info["clip"]) != last_clip:
		say("   %s quadro %d: clipe %s (velocidade do clipe %.3f)" % [take, f, info["clip"], info["scale"]])
		last_clip = String(info["clip"])

func grab_at(path: String, crop: Vector2i, world: Vector3) -> void:
	await RenderingServer.frame_post_draw
	var img := root.get_texture().get_image()
	var c := camera.unproject_position(world)
	var x := clampi(int(c.x) - crop.x / 2, 0, img.get_width() - crop.x)
	var y := clampi(int(c.y) - crop.y / 2, 0, img.get_height() - crop.y)
	img.get_region(Rect2i(x, y, crop.x, crop.y)).save_jpg(path, 0.92)

func grab(path: String, crop: Vector2i, height := 0.9) -> void:
	await grab_at(path, crop, player.global_position + Vector3(0, height, 0))

func film(take: String, frames: int, crop := CROP, every := 2) -> void:
	var name := "%s_%s" % [set_name, take]
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	var n := 0
	for f in frames:
		arm_set()
		await process_frame
		record(name, f)
		if f % 30 == 0:
			helper.HealHero(game)
		if f % every == 0:
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n], crop)
			n += 1

## golpes tocados um depois do outro pela funcao do jogo, filmados numa tomada so (quadro a quadro)
func film_actions(take: String, clips: Array, frames_each: int, crop := CROP, every := 2, lead := 0) -> void:
	var name := "%s_%s" % [set_name, take]
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	var n := 0
	var f := 0
	# lead: quadros parados no Idle ANTES do golpe (o filme mostra a entrada inteira)
	for k in lead:
		arm_set()
		await process_frame
		record(name, f)
		if f % every == 0:
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n], crop)
			n += 1
		f += 1
	for c in clips:
		helper.HealHero(game)
		helper.PlayAction(game, String(c), helper.ClipLength(game, String(c)))
		for k in frames_each:
			arm_set()
			await process_frame
			record(name, f)
			if f % every == 0:
				await grab("%s/%s/%04d.jpg" % [out_dir, name, n], crop)
				n += 1
			f += 1

func shot(file: String, crop := Vector2i(1600, 900)) -> void:
	await process_frame
	await process_frame
	await grab("%s/%s_%s.jpg" % [out_dir, set_name, file], crop)

## closes das duas maos pela camera do jogo (zoom de perto), parado
func hands(tag: String) -> void:
	zoom = 0.3
	await wait(90)
	await shot(tag + "_perto")
	await grab_at("%s/%s_%s_mao_direita.jpg" % [out_dir, set_name, tag], Vector2i(520, 400), bone_world(hand_r))
	await grab_at("%s/%s_%s_mao_esquerda.jpg" % [out_dir, set_name, tag], Vector2i(520, 400), bone_world(hand_l))
	zoom = 1.0
	await wait(60)

func use_set(s: Dictionary) -> bool:
	set_name = String(s["nome"])
	cur_set = s
	# "direita": "" = a espada do proprio jogo, presa como o jogo prende (sem trocar a malha nem o encaixe)
	var ok: bool = helper.SwapSword(game, String(s["direita"]))
	var grip := String(s.get("direita_pegada", ""))
	ok = ok and helper.SetSwordGrip(game, matrix(grip) if grip != "" else PackedFloat32Array())
	if String(s.get("esquerda", "")) != "":
		ok = ok and helper.HoldLeft(game, String(s["esquerda"]), matrix(String(s["esquerda_pegada"])))
	else:
		helper.HoldLeft(game, "", PackedFloat32Array())
	# rodada 4: "clipe_de" {"RunDual": glb} troca um clipe pelo de outro arquivo (alternativas para o Diretor ver)
	var swaps: Dictionary = s.get("clipe_de", {})
	for c in ["Walk", "Run", "WalkDual", "RunDual"]:
		ok = ok and helper.ReplaceClip(game, String(swaps.get(c, "")), c)
	# 2026-12-08: "golpes_de": glb, "golpes": [clipes] poe os golpes de outro arquivo no heroi (inclusive os que ele nao tem)
	for c in s.get("golpes", []):
		ok = ok and helper.ReplaceClip(game, String(s.get("golpes_de", "")), String(c))
	ok = ok and helper.UseClipSet(game, String(s["sufixo"]))
	say("== conjunto %s: arma direita %s (%s), esquerda %s; clipes %s -> %s" % [set_name, s["direita"], s["direita_pegada"], s.get("esquerda", ""), s["sufixo"], "ok" if ok else "ERRO"])
	return ok

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	if args.size() < 2:
		print("uso: -- <pasta de saida> <pedido.json>")
		quit(1)
		return
	out_dir = args[0]
	DirAccess.make_dir_recursive_absolute(out_dir)
	var req: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(args[1]))
	peg = JSON.parse_string(FileAccess.get_file_as_string(String(req["pegadas"])))
	if not ResourceLoader.exists(HELPER):
		print("ERRO: falta o ajudante de teste em %s" % HELPER)
		quit(1)
		return
	helper = load(HELPER).new()
	root.add_child(helper)
	helper.SetMap(1)
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	await wait(240)
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	var hero: Node3D = game.get_node("Player/Model/Hero")
	sk = hero.find_child("Skeleton3D", true, false)
	toe_l = bone("LeftToeBase")
	toe_r = bone("RightToeBase")
	hand_r = bone("RightHand")
	hand_l = bone("LeftHand")
	csv = FileAccess.open("%s/quadros.csv" % out_dir, FileAccess.WRITE)
	csv.store_line("tomada;quadro;clipe;posicao;velocidade_clipe;zona;velocidade_andar;velocidade_corpo;x;z;pe_e_x;pe_e_y;pe_e_z;pe_d_x;pe_d_y;pe_d_z;mao_x;mao_y;mao_z")
	var names := []
	for c in helper.Clips(game):
		names.append("%s %.3f s" % [c, helper.ClipLength(game, c)])
	say("heroi: %s | clipes no jogo: %s" % [hero.scene_file_path, ", ".join(names)])
	var home := player.global_position
	# monstro para correr e bater: o primeiro acordado fora da cidade
	var side := across()
	var target := -1
	var spot := Vector3.ZERO
	for m in helper.List(game):
		if not m["alive"] or m["dormant"]:
			continue
		var at: Vector3 = m["at"]
		place_hero(at - side * 8.0)
		await wait(3)
		if not helper.Info(game)["in_town"]:
			target = int(m["id"])
			spot = Vector3(at.x, 0, at.z)
			say("campo: perto de %s (id %d) em %s" % [m["name"], target, str(spot)])
			break
	if target < 0:
		say("ERRO: nao achei monstro acordado fora da cidade")
		_end(1)
		return
	for m in helper.List(game):
		if int(m["id"]) != target and m["alive"] and (m["at"] as Vector3).distance_to(spot) < 45.0:
			helper.Sleep(game, int(m["id"]))
	helper.Place(game, target, helper.ToLogical(spot + side * 40.0))

	for s in req["conjuntos"]:
		keep_tier = -1
		helper.Wear(game, -1, true)
		if not use_set(s):
			_end(1)
			return
		# ---- golpes de habilidade (2026-12-08): um por um, pela funcao do jogo, em cada vista pedida
		if s.has("golpes"):
			await _skills(s, spot, side)
			continue
		# ---- andando de costas na cidade (o jogo anda na cidade e corre no campo)
		var tk: Array = s.get("tomadas", [])
		if tk.has("andando_costas"):
			place_hero(home + toward_camera() * 4.0)
			await wait(30)
			helper.WalkTo(game, home - toward_camera() * 9.0)
			await wait(20)
			await film("andando_costas", 90)
			helper.Stop(game)
			await wait(30)
		if tk.has("andando_lado"):
			place_hero(home - side * 6.0)
			await wait(30)
			helper.WalkTo(game, home + side * 9.0)
			await wait(20)
			await film("andando_lado", 90)
			helper.Stop(game)
			await wait(30)
		# ---- parado e andando na cidade (fora nas tomadas so da corrida)
		if not s.get("so_corrida", false):
			place_hero(home)
			await wait(60)
			await shot("parado")
			await film("parado", 120)
			await hands("parado")
			helper.WalkTo(game, home + side * 9.0)
			await wait(24)
			await film("andando", 120)
			helper.Stop(game)
			await wait(40)
		# ---- correndo no campo (de lado e de frente para a camera)
		var lane := toward_camera() * 7.0
		var base_spot := spot
		if s.has("lugar"):                   # deslocamento do trecho (m: [para o lado da tela, para a camera])
			spot = spot + side * float(s["lugar"][0]) + toward_camera() * float(s["lugar"][1])
		var takes: Array = s.get("tomadas", ["lado", "frente", "costas"])
		if not takes.has("lado"):
			if takes.has("costas") or takes.has("costas_diag") or takes.has("frente"):
				await _run_only(s, takes, spot, side)
			spot = base_spot
			continue
		place_hero(spot + lane - side * 9.0)
		await wait(60)
		helper.WalkTo(game, spot + lane + side * 9.0)
		await wait(20)
		await film("correndo", 120)
		helper.Stop(game)
		await film("correndo_para", 40)
		place_hero(spot - toward_camera() * 8.0)
		await wait(30)
		helper.WalkTo(game, spot + toward_camera() * 5.0)
		await wait(20)
		await film("correndo_frente", 90)
		helper.Stop(game)
		await wait(40)
		if s.get("so_corrida", false):        # rodada 4: alternativas da corrida, so as tomadas correndo
			await _run_only(s, takes, spot, side, true)
			spot = base_spot
			continue
		# ---- batendo no monstro (o jogo alterna Attack e Attack2), de longe e de perto
		place_hero(spot)
		helper.Place(game, target, helper.ToLogical(spot + side * 1.7))
		await wait(60)
		helper.HealHero(game)
		helper.Attack(game, target)
		await film("batendo", 240)
		# de perto: o monstro da primeira tomada ja pode ter morrido, entao os golpes saem pela funcao do jogo
		# (PlayAction, o mesmo caminho do ataque), alternando Attack e Attack2, com o heroi virado para onde batia
		helper.Stop(game)
		zoom = 0.45
		await wait(30)
		await film_actions("batendo_perto", ["Attack", "Attack2", "Attack", "Attack2"], 62, Vector2i(800, 600))
		zoom = 1.0
		helper.Place(game, target, helper.ToLogical(spot + side * 40.0))
		await wait(60)
		# ---- com armadura (degrau 1): parado e closes
		keep_tier = 1
		helper.Wear(game, 1, true)
		place_hero(spot - side * 6.0)
		await wait(40)
		await hands("armadura")
		keep_tier = -1
		helper.Wear(game, -1, true)
	# volta ao normal (nao importa para a copia de teste, mas deixa o estado limpo)
	helper.UseClipSet(game, "")
	helper.HoldLeft(game, "", PackedFloat32Array())
	helper.SetSwordGrip(game, PackedFloat32Array())
	helper.SwapSword(game, "")
	_end(0)

## tomadas de costas da corrida: reta para o fundo da tela e na diagonal (22 graus para a esquerda da tela)
func _run_only(s: Dictionary, takes: Array, spot: Vector3, side: Vector3, skip_front := false) -> void:
	if takes.has("frente") and not skip_front:
		place_hero(spot - toward_camera() * 8.0)
		await wait(30)
		helper.WalkTo(game, spot + toward_camera() * 5.0)
		await wait(20)
		await film("correndo_frente", 90)
		helper.Stop(game)
		await wait(40)
	var dirs := {}
	if takes.has("costas"):
		dirs["correndo_costas"] = -toward_camera()
	if takes.has("costas_diag"):
		var a := deg_to_rad(22.0)
		dirs["correndo_costas_diag"] = (-toward_camera() * cos(a) - side * sin(a)).normalized()
	for take in dirs:
		var d: Vector3 = dirs[take]
		place_hero(spot - d * 5.0)
		await wait(30)
		helper.WalkTo(game, spot + d * 9.0)
		await wait(20)
		await film(take, 90)
		helper.Stop(game)
		await wait(40)

## golpes tocados pela funcao do jogo (PlayAction) com o heroi parado no campo, virado de lado na tela ("lado") ou
## de tres quartos para a camera ("frente"); uma pasta por golpe e vista: <conjunto>_<clipe>_<vista>/NNNN.jpg, 30 q/s
func _skills(s: Dictionary, spot: Vector3, side: Vector3) -> void:
	var a := deg_to_rad(40.0)
	var views := {"lado": side, "frente": (toward_camera() * cos(a) + side * sin(a)).normalized()}
	var at: Vector3 = spot + side * float(s.get("lugar", [0, 0])[0]) + toward_camera() * float(s.get("lugar", [0, 0])[1])
	for v in s.get("vistas", ["lado", "frente"]):
		var d: Vector3 = views[v]
		# o heroi chega ao lugar andando no rumo da vista (e assim fica virado para ele); se algo no caminho o parou,
		# tenta de novo de mais perto e de lado (2026-12-08: uma tomada de frente saiu com o heroi parado e virado de lado)
		for k in 4:
			var from: Vector3 = at - d * (3.0 - 0.6 * k) + Vector3(d.z, 0, -d.x) * (0.0 if k < 2 else (0.8 if k == 2 else -0.8))
			place_hero(from)
			await wait(30)
			helper.WalkTo(game, at)
			await wait(90)
			helper.Stop(game)
			await wait(45)
			var p := player.global_position
			var gap := Vector2(p.x - at.x, p.z - at.z).length()
			say("   vista %s: tentativa %d, chegou a %.2f m do lugar" % [v, k + 1, gap])
			if gap < 0.6:
				break
		for c in s["golpes"]:
			var n := int(round(helper.ClipLength(game, String(c)) * 60.0)) + int(s.get("depois", 30))
			await film_actions("%s_%s" % [c, v], [c], n, CROP, 2, int(s.get("antes", 0)))
			await wait(30)

func _end(code: int) -> void:
	if csv != null:
		csv.close()
	var f := FileAccess.open("%s/relato.txt" % out_dir, FileAccess.WRITE)
	f.store_string("\n".join(log_lines) + "\n")
	f.close()
	print("FIM")
	quit(code)
