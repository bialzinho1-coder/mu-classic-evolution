extends SceneTree
## Rodada 168: confere e filma o herói DENTRO do jogo (a cena Game.tscn, offline, com o C# do cliente), pela câmera
## do jogo: parado, andando na cidade, correndo no campo, batendo num monstro, com e sem armadura.
## Não liga no servidor. Precisa do ajudante de teste (Tools/Blender/heroi/AjudanteHeroi.cs) copiado para
## Client/Scripts da CÓPIA DE TESTE (C:\tmp\mu167) e compilado lá. Nunca rodar no jogo aberto do Diretor.
## Uso (sempre com timeout, a partir da cópia de teste):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este arquivo> -- <pasta de saída> [classe] [rapido|habilidades]
##   (rapido: só o campo; habilidades: só os golpes, um atrás do outro)
## Saída: <pasta>/<tomada>/NNNN.jpg (recorte em volta do herói, 30 quadros/s), <pasta>/quadros.csv (uma linha por
## quadro do jogo: clipe, posição no clipe, velocidade, pontas dos pés no mundo) e <pasta>/relato.txt.
## Os filmes e as contas de deslize saem de montar_provas.py.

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
var csv: FileAccess
var log_lines: PackedStringArray = []
var last_clip := ""
var keep_tier := -2    # >= -1: a filmagem mantem esse degrau de armadura vestido (o jogo reveste o heroi entre golpes)
var zoom := 1.0        # o zoom que a filmagem quer: reposto a cada quadro (a roda do mouse do usuario chega na janela de teste)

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

func grab(path: String, crop: Vector2i, height := 0.9) -> void:
	await RenderingServer.frame_post_draw
	var img := root.get_texture().get_image()
	var c := camera.unproject_position(player.global_position + Vector3(0, height, 0))
	var x := clampi(int(c.x) - crop.x / 2, 0, img.get_width() - crop.x)
	var y := clampi(int(c.y) - crop.y / 2, 0, img.get_height() - crop.y)
	img.get_region(Rect2i(x, y, crop.x, crop.y)).save_jpg(path, 0.92)

func film(take: String, frames: int, crop := CROP, every := 2) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, take])
	var i0: Dictionary = helper.Info(game)
	say("   %s: camera a %.2f m do heroi, zoom %.2f (alvo %.2f), heroi em %s" % [take, camera.global_position.distance_to(player.global_position + Vector3(0, 1, 0)), i0["zoom"], i0["zoom_target"], str(player.global_position)])
	var n := 0
	for f in frames:
		if keep_tier >= -1:
			helper.Wear(game, keep_tier, true)
		await process_frame
		record(take, f)
		if f % 30 == 0:
			helper.HealHero(game)
		if f % every == 0:
			await grab("%s/%s/%04d.jpg" % [out_dir, take, n], crop)
			n += 1

func shot(file: String, crop := Vector2i(1600, 900)) -> void:
	await process_frame
	await process_frame
	await grab("%s/%s.jpg" % [out_dir, file], crop)

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	if args.size() < 1:
		print("uso: -- <pasta de saída> [classe 0..]")
		quit(1)
		return
	out_dir = args[0]
	DirAccess.make_dir_recursive_absolute(out_dir)
	if not ResourceLoader.exists(HELPER):
		print("ERRO: falta o ajudante de teste em %s (copie Tools/Blender/heroi/AjudanteHeroi.cs para Client/Scripts da cópia de teste e compile)" % HELPER)
		quit(1)
		return
	helper = load(HELPER).new()
	root.add_child(helper)
	helper.SetMap(1)
	if args.size() > 1 and String(args[1]).is_valid_int():
		helper.SetClass(int(args[1]))
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	# a janela de teste abre na tela do usuario: ela nao pega o foco e o jogo nao escuta mouse nem teclado dele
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
	csv = FileAccess.open("%s/quadros.csv" % out_dir, FileAccess.WRITE)
	csv.store_line("tomada;quadro;clipe;posicao;velocidade_clipe;zona;velocidade_andar;velocidade_corpo;x;z;pe_e_x;pe_e_y;pe_e_z;pe_d_x;pe_d_y;pe_d_z;mao_x;mao_y;mao_z")
	var names := []
	for c in helper.Clips(game):
		names.append("%s %.3f s" % [c, helper.ClipLength(game, c)])
	say("heroi: %s | escala %s | giro %s | camera-heroi %s fov %.0f" % [hero.scene_file_path, str(hero.scale), str(hero.rotation_degrees), str(camera.global_position - player.global_position), camera.fov])
	say("clipes no jogo: " + ", ".join(names))
	var seen := []
	for n in hero.find_children("*", "MeshInstance3D", true, false):
		if (n as Node3D).is_visible_in_tree():
			seen.append(String(n.name))
	say("pecas visiveis ao abrir: " + ", ".join(seen))
	var info: Dictionary = helper.Info(game)
	say("ao abrir: clipe %s, zona %s, velocidade de andar %.2f m/s (clipe de andar conta com %.2f, de correr com %.2f)" % [info["clip"], "cidade" if info["in_town"] else "campo", info["walk_speed"], info["walk_clip_speed"], info["run_clip_speed"]])
	var home := player.global_position

	var quick := args.has("rapido")
	# ---- 1. parado, na cidade
	await shot("abre_jogo")
	if args.has("habilidades"):
		await _habilidades()
		_end(0)
		return
	if quick:
		await _campo(home)
		return
	await _cidade(home)
	await _campo(home)

func _habilidades() -> void:
	# ---- cada golpe do Dark Knight tocado pela funcao do jogo (PlayAction), no intervalo de 1 s
	DirAccess.make_dir_recursive_absolute("%s/habilidades" % out_dir)
	var clips := ["Attack", "Attack2", "SkillSlash", "SkillDown", "SkillThrust", "SkillUp", "SkillSpin", "Buff"]
	var n := 0
	var f := 0
	for c in clips:
		helper.PlayAction(game, c, 1.0)
		for k in 84:
			await process_frame
			record("habilidades", f)
			if f % 2 == 0:
				await grab("%s/habilidades/%04d.jpg" % [out_dir, n], CROP)
				n += 1
			f += 1

func _cidade(home: Vector3) -> void:
	await film("parado", 180)
	zoom = 0.3
	await wait(90)
	await shot("parado_perto")
	zoom = 1.0
	await wait(60)

	# ---- 2. andando na cidade (clique no chao, atravessando a tela)
	var side := across()
	helper.WalkTo(game, home + side * 9.0)
	await wait(24)
	await film("andando", 150)
	say("andando: saiu de %s e esta em %s" % [str(home), str(player.global_position)])
	helper.Stop(game)
	await film("parando", 50)
	helper.WalkTo(game, home)
	await wait(24)
	await film("andando_volta", 120)
	helper.Stop(game)
	await wait(40)


func _campo(home: Vector3) -> void:
	var side := across()
	# ---- 3. correndo no campo: vai para perto de um monstro acordado, fora da cidade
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
	var slept := 0
	for m in helper.List(game):
		if int(m["id"]) != target and m["alive"] and (m["at"] as Vector3).distance_to(spot) < 45.0:
			helper.Sleep(game, int(m["id"]))
			slept += 1
	helper.Place(game, target, helper.ToLogical(spot + side * 40.0))
	say("campo: %d monstros por perto adormecidos para a filmagem" % slept)
	var lane := toward_camera() * 7.0        # uma faixa mais perto da camera, fora da arvore do lugar
	place_hero(spot + lane - side * 9.0)
	await wait(60)
	helper.WalkTo(game, spot + lane + side * 9.0)
	await wait(20)
	await film("correndo", 150)
	helper.Stop(game)
	await film("correndo_para", 50)
	# de frente para a camera e de costas
	place_hero(spot - toward_camera() * 8.0)
	await wait(30)
	helper.WalkTo(game, spot + toward_camera() * 5.0)
	await wait(20)
	await film("correndo_frente", 110)
	helper.Stop(game)
	await wait(40)

	# ---- 4. batendo num monstro (clique nele: o jogo aproxima e bate)
	place_hero(spot)
	helper.Place(game, target, helper.ToLogical(spot + side * 1.7))
	await wait(60)
	helper.HealHero(game)
	helper.Attack(game, target)
	await film("batendo", 300)
	say("batendo: ainda mirando no monstro = %s" % str(helper.Attacking(game)))
	helper.Stop(game)
	await wait(60)

	# ---- 5. com armadura (set do degrau 1) e sem arma
	helper.Place(game, target, helper.ToLogical(spot + side * 40.0))
	place_hero(spot - side * 6.0)
	helper.Wear(game, 1, true)
	keep_tier = 1
	await wait(40)
	await shot("armadura_parado")
	await film("armadura_parado", 60)
	helper.WalkTo(game, spot + side * 8.0)
	await wait(20)
	await film("armadura_correndo", 110)
	helper.Stop(game)
	await wait(40)
	place_hero(spot)
	helper.Place(game, target, helper.ToLogical(spot + side * 1.7))
	await wait(60)
	helper.Attack(game, target)
	await film("armadura_batendo", 150)
	helper.Stop(game)
	helper.Place(game, target, helper.ToLogical(spot + side * 40.0))
	await wait(60)
	zoom = 0.3
	await wait(90)
	helper.Wear(game, 1, true)        # o jogo reveste o heroi com o equipamento dele depois do golpe: veste de novo
	await wait(10)
	await shot("armadura_perto")
	keep_tier = -2
	helper.Wear(game, -1, true)
	await wait(10)
	await shot("sem_armadura_perto")
	helper.Wear(game, -1, false)
	await wait(10)
	await shot("sem_arma_perto")
	zoom = 1.0
	helper.Wear(game, -1, true)
	await wait(60)

	# ---- 6. levando golpe (parado) e morrendo: as mesmas funcoes do jogo
	helper.HealHero(game)
	DirAccess.make_dir_recursive_absolute("%s/apanhando" % out_dir)
	var n := 0
	for f in 150:
		if f == 10 or f == 80:
			helper.Hurt(game, 7)
		await process_frame
		record("apanhando", f)
		if f % 2 == 0:
			await grab("%s/apanhando/%04d.jpg" % [out_dir, n], CROP)
			n += 1
	helper.Kill(game)
	DirAccess.make_dir_recursive_absolute("%s/morrendo" % out_dir)
	n = 0
	for f in 170:
		await process_frame
		record("morrendo", f)
		if f % 2 == 0:
			await grab("%s/morrendo/%04d.jpg" % [out_dir, n], CROP)
			n += 1
	_end(0)

func _end(code: int) -> void:
	if csv != null:
		csv.close()
	var f := FileAccess.open("%s/relato.txt" % out_dir, FileAccess.WRITE)
	f.store_string("\n".join(log_lines) + "\n")
	f.close()
	print("FIM")
	quit(code)
