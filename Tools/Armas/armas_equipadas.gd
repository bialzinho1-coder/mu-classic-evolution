extends SceneTree
## Armas equipadas (2026-12-08): confere DENTRO do jogo (Game.tscn, offline, cavaleiro, pela camera do jogo) o modelo
## da arma na mao, o escudo no antebraco e a postura pelo tipo de arma. Os itens entram pelo caminho normal do jogo:
## inventario offline -> RunInventoryActionAsync -> ApplyInventory -> ApplyEquipmentVisuals (ajudante de teste
## AjudanteArmas.cs, que fica em Tools/Armas/ e so e copiado para Client/Scripts na copia de teste C:\tmp\mu178).
## Uso (sempre com timeout, a partir da copia de teste, com MU_GRAFICOS_ARQUIVO apontando para fora):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este arquivo> -- <pasta de saida> <modo> [classe]
## Modos (um por execucao): sondagem, armas, escudos, filme904, golpes904, lanca_machado, embalo, escudo_mov, troca,
## custo (SEM --fixed-fps: tempo de quadro no relogio de verdade), classe (com o numero da classe: 2 mago, 3 elfa).
## Saida: <pasta>/<modo>/... (fotos .jpg, tomadas NNNN.jpg), quadros.csv e relato.txt.

const HELPER_HERO := "res://Scripts/AjudanteHeroi.cs"
const HELPER_ARMS := "res://Scripts/AjudanteArmas.cs"
const WEAPON := 7
const SHIELD := 8
const WEAPONS := [1, 101, 901, 902, 903, 904, 25, 26, 27, 45]
const SHIELDS := [15, 3000, 3001, 3002, 3004, 3005, 3006, 3007, 3008, 3009, 3010, 3011, 3012, 3013]
const SKILLS := ["SkillDown", "SkillUp", "SkillSpin", "SkillSlash", "SkillThrust", "SkillCyclone", "SkillRage", "SkillDeathStab", "SkillImpale", "SkillDefense", "Buff"]
const CROP := Vector2i(640, 480)

var out_dir := ""
var mode := ""
var hero: Node
var arm: Node
var game: Node
var player: Node3D
var model: Node3D
var camera: Camera3D
var sk: Skeleton3D
var csv: FileAccess
var log_lines: PackedStringArray = []
var zoom := 1.0
var home := Vector3.ZERO
var field := Vector3.ZERO
var target := -1
var last_pose: Array = []
var last_usec := 0
var variant := ""
var r2: FileAccess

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

func bone_world(i: int) -> Vector3:
	return sk.global_transform * sk.get_bone_global_pose(i).origin

func toward_camera() -> Vector3:
	var b := camera.global_transform.basis.z
	return Vector3(b.x, 0, b.z).normalized()

func across() -> Vector3:
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func yaw_of(d: Vector3) -> float:
	return atan2(d.x, d.z)

func face(d: Vector3) -> void:
	model.rotation = Vector3(0, yaw_of(d), 0)

func wait(frames: int) -> void:
	for f in frames:
		hero.Zoom(game, zoom)
		await process_frame
		if f % 30 == 0:
			hero.HealHero(game)

func place(at: Vector3) -> void:
	hero.Stop(game)
	player.global_position = Vector3(at.x, 0.1, at.z)

func equip(id: int, slot := WEAPON) -> Dictionary:
	var r: Dictionary = arm.Equip(game, id, slot)
	var g: Dictionary = arm.Gear(game)
	say("   equipa %d: ok=%s %.1f ms %s | mao=%s visivel=%s postura='%s' escudo=%s(%s) clipes=%s" % [id, r["ok"], r["ms"], r["msg"],
		g.get("sword_mesh", ""), g.get("sword_visible", false), g.get("posture", ""), g.get("shield_mesh", ""), g.get("shield_visible", false), str(g.get("clips", {}))])
	return r

func unequip(slot := WEAPON) -> Dictionary:
	var r: Dictionary = arm.Unequip(game, slot)
	var g: Dictionary = arm.Gear(game)
	say("   desequipa %d: ok=%s %.1f ms | mao=%s visivel=%s postura='%s' escudo=%s(%s)" % [slot, r["ok"], r["ms"], g.get("sword_mesh", ""), g.get("sword_visible", false), g.get("posture", ""), g.get("shield_mesh", ""), g.get("shield_visible", false)])
	return r

func grab_at(path: String, crop: Vector2i, world: Vector3) -> void:
	await RenderingServer.frame_post_draw
	var img := root.get_texture().get_image()
	var c := camera.unproject_position(world)
	var x := clampi(int(c.x) - crop.x / 2, 0, img.get_width() - crop.x)
	var y := clampi(int(c.y) - crop.y / 2, 0, img.get_height() - crop.y)
	img.get_region(Rect2i(x, y, crop.x, crop.y)).save_jpg(path, 0.92)

func grab(path: String, crop: Vector2i, height := 0.95) -> void:
	await grab_at(path, crop, player.global_position + Vector3(0, height, 0))

## maior giro (graus) de um osso entre este quadro e o anterior: salto de pose (troca de clipe, pose de repouso)
func pose_jump() -> float:
	var pose: Array = arm.Pose(game)
	var worst := 0.0
	if last_pose.size() == pose.size():
		for i in pose.size():
			worst = max(worst, rad_to_deg((pose[i] as Quaternion).angle_to(last_pose[i] as Quaternion)))
	last_pose = pose
	return worst

func record(take: String, f: int) -> void:
	var info: Dictionary = hero.Info(game)
	var b: Dictionary = arm.Blade(game)
	var l := bone_world(bone("LeftToeBase"))
	var r := bone_world(bone("RightToeBase"))
	var p := player.global_position
	var now := Time.get_ticks_usec()
	var ms := (now - last_usec) / 1000.0 if last_usec > 0 else 0.0
	last_usec = now
	csv.store_line("%s;%d;%s;%.4f;%.3f;%s;%.3f;%.3f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.2f;%.2f" % [
		take, f, info["clip"], info["pos"], info["scale"], "cidade" if info["in_town"] else "campo", info["walk_speed"], info["velocity"],
		p.x, p.z, l.x, l.y, l.z, r.x, r.y, r.z, b.get("tip_y", 9.0), b.get("butt_y", 9.0), b.get("left_dist", 9.0), b.get("left_t", 9.0),
		b.get("right_dist", 9.0), b.get("right_t", 9.0), pose_jump(), ms])

## uma tomada filmada: <pasta>/<take>/NNNN.jpg a cada `every` quadros; `each` roda antes de cada quadro (ordens)
func film(take: String, frames: int, crop := CROP, every := 2, each := Callable()) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, take])
	var n := 0
	last_pose = []
	last_usec = 0
	for f in frames:
		if each.is_valid():
			each.call(f)
		hero.Zoom(game, zoom)
		await process_frame
		record(take, f)
		if f % 30 == 0:
			hero.HealHero(game)
		if f % every == 0:
			await grab("%s/%s/%04d.jpg" % [out_dir, take, n], crop)
			n += 1

## golpes pela funcao do jogo (PlayAction), um depois do outro, filmados numa tomada so
func film_actions(take: String, clips: Array, crop := CROP, after := 24, lead := 6) -> void:
	var plan := {}
	var f := lead
	for c in clips:
		plan[f] = String(c)
		f += int(round(float(hero.ClipLength(game, String(c))) * 60.0)) + after
	var fn := func(k: int) -> void:
		if plan.has(k):
			hero.HealHero(game)
			hero.PlayAction(game, plan[k], hero.ClipLength(game, plan[k]))
	await film(take, f, crop, 2, fn)

## campo: monstro acordado fora da cidade, os outros dormindo, o alvo longe
func find_field() -> bool:
	var side := across()
	for m in hero.List(game):
		if not m["alive"] or m["dormant"]:
			continue
		var at: Vector3 = m["at"]
		place(at - side * 8.0)
		await wait(3)
		if not hero.Info(game)["in_town"]:
			target = int(m["id"])
			field = Vector3(at.x, 0, at.z)
			break
	if target < 0:
		return false
	for m in hero.List(game):
		if int(m["id"]) != target and m["alive"] and (m["at"] as Vector3).distance_to(field) < 50.0:
			hero.Sleep(game, int(m["id"]))
	hero.Place(game, target, hero.ToLogical(field + across() * 40.0))
	say("campo: %s (monstro %d longe)" % [str(field), target])
	return true

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	out_dir = "%s/%s" % [args[0], args[1] + (args[2] if args.size() > 2 else "")]
	mode = args[1]
	variant = String(args[2]) if args.size() > 2 else ""
	DirAccess.make_dir_recursive_absolute(out_dir)
	var t0 := Time.get_ticks_msec()
	hero = load(HELPER_HERO).new()
	root.add_child(hero)
	arm = load(HELPER_ARMS).new()
	root.add_child(arm)
	hero.SetMap(1)
	if args.size() > 2 and args[1] == "classe":
		hero.SetClass(int(args[2]))
	if mode.begins_with("r3a"):
		say("arquivos de teste (antes de abrir o jogo): %s" % arm.UseTestFiles())
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	await wait(200)
	if mode.begins_with("r3a"):
		say("tabela de teste (jogo ja aberto): %s" % arm.LoadTestTable(game))
		await wait(10)
	player = game.get_node("Player")
	model = game.get_node("Player/Model")
	camera = game.get_node("Camera3D")
	for s in game.get_node("Player/Model/Hero").find_children("*", "Skeleton3D", true, false):
		if sk == null and bone_name_like(s, "RightHand"):
			sk = s
	home = player.global_position
	csv = FileAccess.open("%s/quadros.csv" % out_dir, FileAccess.WRITE)
	csv.store_line("tomada;quadro;clipe;posicao;velocidade_clipe;zona;velocidade_andar;velocidade_corpo;x;z;pe_e_x;pe_e_y;pe_e_z;pe_d_x;pe_d_y;pe_d_z;ponta_y;pe_arma_y;esq_dist;esq_t;dir_dist;dir_t;salto_pose;ms")
	say("modo %s: jogo aberto em %.1f s; heroi em %s; clipes: %d" % [mode, (Time.get_ticks_msec() - t0) / 1000.0, str(home), (hero.Clips(game) as Array).size()])
	if mode != "classe":
		arm.Strong(game, 400, 2000)
	if mode != "lugar":
		home = home - across() * 3.0 + toward_camera() * 4.0   # lugar limpo na praca (modo lugar)
	match mode:
		"sondagem": await _probe()
		"armas": await _weapons()
		"escudos": await _shields()
		"filme904": await _film904()
		"golpes904": await _skills904()
		"lanca_machado": await _spear_axe()
		"embalo": await _gait()
		"escudo_mov": await _shield_moving()
		"troca": await _swap_walking()
		"custo": await _cost()
		"classe": await _class()
		"lugar": await _spots()
		"lanca_A": await _spears("A")
		"lanca_B": await _spears("B")
		"r2_golpes": await _r2_skills()
		"r2_escudo_busca": await _r2_shield_search()
		"r2_escudo": await _r2_shield()
		"r2_corrida": await _r2_run()
		"r3_golpes": await _r3_skills()
		"r3_escudo": await _r3_shield()
		"r3a_golpes": await _r3a_skills()
		"r3a_escudo": await _r3a_shield()
		"aplicado": await _applied()
	_end(0)

## lugar limpo na cidade para as fotos paradas: deslocamento de home em [para o lado da tela, para a camera] (metros)
var studio_offset := Vector2(0, 0)

func studio() -> Vector3:
	return home + across() * studio_offset.x + toward_camera() * studio_offset.y

## lancas: (A) postura 2H com a pegada duas_maos_direita; (B) base de uma mao (como esta na tabela)
func _spears(variant: String) -> void:
	var models := {25: "res://Assets/Models/Armas/lote2_15.glb", 27: "res://Assets/Models/Armas/lote2_09.glb"}
	for id in models:
		if variant == "A":
			arm.SetLook(id, models[id], "haste", "duas_maos_direita", "2H")
		else:
			arm.SetLook(id, models[id], "haste", "uma_mao_direita", "")
	var cam := toward_camera()
	var a := deg_to_rad(40.0)
	var three := (cam * cos(a) + across() * sin(a)).normalized()
	for id in [25, 27]:
		equip(id)
		place(home)
		face(cam)
		zoom = 0.6
		await wait(60)
		await grab("%s/%s_%d_frente.jpg" % [out_dir, variant, id], Vector2i(560, 700), 1.0)
		face(three)
		await wait(20)
		await grab("%s/%s_%d_tres_quartos.jpg" % [out_dir, variant, id], Vector2i(560, 700), 1.0)
		await film("%s_%d_parado" % [variant, id], 60, CROP, 3)
		place(home - across() * 5.0)
		await wait(10)
		hero.WalkTo(game, home + across() * 9.0)
		await wait(15)
		await film("%s_%d_andando" % [variant, id], 90)
		hero.Stop(game)
	equip(25)
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	var lane := toward_camera() * 6.0
	place(field + lane - across() * 9.0)
	await wait(30)
	hero.WalkTo(game, field + lane + across() * 12.0)
	await film("%s_25_correndo" % variant, 130)
	hero.Stop(game)
	place(field)
	face(three)
	zoom = 0.6
	await wait(40)
	await film_actions("%s_25_golpes" % variant, ["Attack", "Attack2", "SkillImpale"])

func _spots() -> void:
	for o in [Vector2(0, 0), Vector2(3, 3), Vector2(-3, 4), Vector2(5, -2), Vector2(0, 6), Vector2(6, 4)]:
		studio_offset = o
		place(studio())
		face(toward_camera())
		zoom = 0.55
		await wait(40)
		await grab("%s/lugar_%d_%d.jpg" % [out_dir, int(o.x), int(o.y)], Vector2i(560, 620), 1.0)
		zoom = 0.3
		await wait(50)
		await grab_at("%s/lugar_%d_%d_mao.jpg" % [out_dir, int(o.x), int(o.y)], Vector2i(520, 420), bone_world(bone("RightHand")))

func bone_name_like(s: Skeleton3D, part: String) -> bool:
	for i in s.get_bone_count():
		if s.get_bone_name(i).ends_with(part):
			return true
	return false

# ---------------------------------------------------------------- sondagem: as tres duvidas e a tabela inteira

func _probe() -> void:
	say("inicio: %s" % str(arm.Gear(game)))
	say("(a) biblioteca: %s" % str(arm.LibraryCheck(game)))
	arm.Other(game, home + across() * 2.5)
	await wait(30)
	say("(c) outro jogador, heroi na base: %s" % str(arm.OtherInfo(game)))
	equip(904)
	await wait(40)
	say("   904 parado: clipe %s; giro do antebraco esquerdo contra cada clipe (graus): %s" % [arm.Anim(game)["clip"], str(arm.PoseSource(game, "LeftForeArm", ["Idle", "Idle2H"]))])
	arm.Other(game, home + across() * 2.5)
	await wait(10)
	say("(c) outro jogador, heroi em 2H: %s" % str(arm.OtherInfo(game)))
	say("(a) depois da troca: %s" % str(arm.LibraryCheck(game)))
	unequip()
	equip(1)
	# (b) troca crua do clipe que toca (sem o 'tocar de novo')
	hero.WalkTo(game, home + across() * 12.0)
	await wait(40)
	say("(b) andando: %s" % str(arm.Anim(game)))
	say("(b) troca crua Walk -> recurso Walk2H: %s" % str(arm.RawSwap(game, "Walk", "Walk2H")))
	for k in 4:
		await process_frame
		say("(b)   quadro %d: %s | giro: %s" % [k + 1, str(arm.Anim(game)), str(arm.PoseSource(game, "LeftForeArm", ["Walk", "Walk2H"]))])
	await wait(20)
	say("(b)   20 quadros depois: %s | giro: %s" % [str(arm.Anim(game)), str(arm.PoseSource(game, "LeftForeArm", ["Walk", "Walk2H"]))])
	say("(b) volta crua: %s" % str(arm.RawSwap(game, "Walk", "Walk")))
	await wait(10)
	# a troca do jogo (HeroGearView) andando
	hero.WalkTo(game, home - across() * 12.0)
	await wait(40)
	say("(b) pelo jogo: antes %s" % str(arm.Anim(game)))
	equip(904)
	for k in 3:
		await process_frame
		say("(b)   quadro %d: %s | giro: %s" % [k + 1, str(arm.Anim(game)), str(arm.PoseSource(game, "LeftForeArm", ["Walk", "Walk2H"]))])
	hero.Stop(game)
	await wait(30)
	# a tabela inteira (criterio 1)
	for id in WEAPONS:
		equip(id)
		await wait(2)
	unequip()
	for id in SHIELDS:
		equip(id, SHIELD)
		await wait(2)
	unequip(SHIELD)
	say("item fora da tabela no braco (3003 da elfa nao entra no cavaleiro; Flechas 9):")
	equip(9, SHIELD)
	unequip(SHIELD)
	say("criterio 5: 904 e depois escudo pelo inventario offline (a regra de maos e do servidor):")
	equip(904)
	equip(15, SHIELD)
	say("atualizacao sem mudanca: %.2f ms; %.2f ms" % [arm.Refresh(game), arm.Refresh(game)])

# ---------------------------------------------------------------- folha das armas

func _weapons() -> void:
	place(home)
	var cam := toward_camera()
	var a := deg_to_rad(40.0)
	var three := (cam * cos(a) + across() * sin(a)).normalized()
	for id in WEAPONS:
		if id == 101:
			continue
		equip(id)
		face(cam)
		zoom = 0.55
		await wait(70)
		await grab("%s/%d_frente.jpg" % [out_dir, id], Vector2i(560, 620), 1.0)
		face(three)
		await wait(20)
		await grab("%s/%d_tres_quartos.jpg" % [out_dir, id], Vector2i(560, 620), 1.0)
		zoom = 0.35
		await wait(60)
		await grab_at("%s/%d_mao.jpg" % [out_dir, id], Vector2i(520, 420), bone_world(bone("RightHand")))
		var b: Dictionary = arm.Blade(game)
		say("   %d parado: ponta %.2f m, pe da arma %.2f m do chao; punho direito a %.3f m do eixo (t %.2f), esquerdo %.3f (t %.2f); comprimento %.2f m" % [id,
			b["tip_y"], b["butt_y"], b["right_dist"], b["right_t"], b["left_dist"], b["left_t"], b["length"]])
	unequip()
	face(cam)
	zoom = 0.55
	await wait(50)
	await grab("%s/sem_arma.jpg" % out_dir, Vector2i(560, 620), 1.0)

# ---------------------------------------------------------------- folha dos escudos

func _shields() -> void:
	place(home)
	equip(903)
	var cam := toward_camera()
	var a := deg_to_rad(-50.0)
	var three := (cam * cos(a) + across() * sin(a)).normalized()
	for id in SHIELDS:
		equip(id, SHIELD)
		face(three)
		zoom = 0.45
		await wait(50)
		await grab("%s/%d.jpg" % [out_dir, id], Vector2i(560, 620), 1.0)
	unequip(SHIELD)
	await wait(20)
	await grab("%s/sem_escudo.jpg" % out_dir, Vector2i(560, 620), 1.0)

# ---------------------------------------------------------------- 904: parado, andando, correndo, batendo

func _film904() -> void:
	equip(904)
	place(home)
	face(toward_camera())
	zoom = 0.6
	await wait(40)
	await film("904_parado", 90, CROP, 3)
	place(home - across() * 5.0)
	await wait(10)
	hero.WalkTo(game, home + across() * 9.0)
	await wait(20)
	await film("904_andando", 100)
	hero.Stop(game)
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	var lane := toward_camera() * 6.0
	place(field + lane - across() * 9.0)
	await wait(30)
	hero.WalkTo(game, field + lane + across() * 12.0)
	await film("904_correndo", 150)
	hero.Stop(game)
	place(field)
	var a := deg_to_rad(40.0)
	face((toward_camera() * cos(a) + across() * sin(a)).normalized())
	zoom = 0.55
	await wait(40)
	await film_actions("904_golpes", ["Attack", "Attack2", "Attack", "Attack2"])

func _skills904() -> void:
	equip(904)
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	place(field)
	var a := deg_to_rad(40.0)
	face((toward_camera() * cos(a) + across() * sin(a)).normalized())
	zoom = 0.6
	await wait(40)
	for c in ["Attack", "Attack2"] + SKILLS:
		await film_actions("904_%s" % c, [c], CROP, 18, 4)

# ---------------------------------------------------------------- lanca e machado: golpe e Golpe Furioso

func _spear_axe() -> void:
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	var a := deg_to_rad(40.0)
	var dir := (toward_camera() * cos(a) + across() * sin(a)).normalized()
	for id in [25, 45, 904]:
		equip(id)
		place(field)
		hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
		arm.Tough(game, target)
		face(dir)
		zoom = 0.6
		await wait(40)
		var fn := func(k: int) -> void:
			if k == 4:
				arm.AttackWithTrail(game, "Attack", 0.8)
			if k == 60:
				arm.AttackWithTrail(game, "Attack2", 0.8)
			if k in [20, 30, 76, 86]:
				say("   %d golpe quadro %d: rastro (ponta do rastro x ponta da malha, m) %s" % [id, k, str(arm.TrailTips(game))])
		await film("%d_golpes" % id, 110, CROP, 2, fn)
		face(dir)
		hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
		arm.Tough(game, target)
		await wait(20)
		var rage := func(k: int) -> void:
			if k == 4:
				arm.CastArea(game, 907)
			if k > 4 and k % 6 == 0:
				var s: Dictionary = arm.Strike(game)
				say("   %d Furioso quadro %d: clipe %s; ponto do golpe a %.2f m dos pes; ponta da arma a %.2f m (rastros %s)" % [id, k, arm.Anim(game)["clip"], s["flat"], s["tip_flat"], str(arm.TrailTips(game))])
		await film("%d_furioso" % id, 120, CROP, 2, rage)
		hero.Place(game, target, hero.ToLogical(field + across() * 40.0))
		await wait(30)

# ---------------------------------------------------------------- embalo (andar -> correr) com 1, 904 e 25

func _gait() -> void:
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	for id in [1, 904, 25]:
		equip(id)
		var lane := toward_camera() * 6.0
		place(field + lane - across() * 12.0)
		await wait(40)
		hero.WalkTo(game, field + lane + across() * 14.0)
		await film("embalo_%d" % id, 200, CROP, 2)
		hero.Stop(game)
		await wait(30)

# ---------------------------------------------------------------- escudo andando e batendo; outros jogadores

func _shield_moving() -> void:
	equip(903)
	equip(3013, SHIELD)
	place(home - across() * 5.0)
	zoom = 0.6
	await wait(20)
	hero.WalkTo(game, home + across() * 9.0)
	await wait(15)
	await film("escudo_andando", 100)
	hero.Stop(game)
	var a := deg_to_rad(-45.0)
	face((toward_camera() * cos(a) + across() * sin(a)).normalized())
	await wait(30)
	await film_actions("escudo_golpes", ["Attack", "Attack2", "SkillDefense"])
	var ok: bool = await find_field()
	if ok:
		var lane := toward_camera() * 6.0
		place(field + lane - across() * 9.0)
		await wait(30)
		hero.WalkTo(game, field + lane + across() * 12.0)
		await film("escudo_correndo", 140)
		hero.Stop(game)
	# outros jogadores com o heroi em 2H (criterio 7)
	place(home)
	unequip(SHIELD)
	equip(904)
	arm.Other(game, home + across() * 2.2)
	face(toward_camera())
	zoom = 0.9
	await wait(60)
	say("(c) outro jogador com o heroi em 2H: %s" % str(arm.OtherInfo(game)))
	await grab("%s/outro_jogador_parado.jpg" % out_dir, Vector2i(900, 640), 1.0)
	arm.Other(game, home + across() * 2.2 - toward_camera() * 4.0)
	await wait(12)
	say("(c) outro jogador andando: %s" % str(arm.OtherInfo(game)))
	await grab("%s/outro_jogador_andando.jpg" % out_dir, Vector2i(900, 640), 1.0)

# ---------------------------------------------------------------- troca de arma andando (criterio 8)

func _swap_walking() -> void:
	equip(1)
	place(home - across() * 8.0)
	zoom = 0.7
	await wait(20)
	hero.WalkTo(game, home + across() * 10.0)
	var order := {30: 904, 80: 903, 130: 25, 180: -1, 210: 904}
	var fn := func(k: int) -> void:
		if order.has(k):
			if order[k] < 0:
				unequip()
			else:
				equip(order[k])
			say("   troca no quadro %d: %s" % [k, str(arm.Anim(game))])
	await film("troca_andando", 250, CROP, 2, fn)
	hero.Stop(game)
	# andando e golpe: troca no meio do golpe
	equip(903)
	await wait(30)
	var fn2 := func(k: int) -> void:
		if k == 4:
			hero.PlayAction(game, "Attack", 0.8)
		if k == 16:
			equip(904)
			say("   troca no meio do golpe: %s" % str(arm.Anim(game)))
	await film("troca_no_golpe", 80, CROP, 2, fn2)

# ---------------------------------------------------------------- custo (sem --fixed-fps)

func frames_ms(n: int) -> Array:
	var walls := []
	var procs := []
	var last := Time.get_ticks_usec()
	for f in n:
		hero.Zoom(game, zoom)
		await process_frame
		var now := Time.get_ticks_usec()
		walls.append((now - last) / 1000.0)
		procs.append(Performance.get_monitor(Performance.TIME_PROCESS) * 1000.0)
		last = now
	walls.sort()
	procs.sort()
	var avg := 0.0
	for w in walls:
		avg += w
	var pavg := 0.0
	for p in procs:
		pavg += p
	return [avg / n, walls[n / 2], walls[int(n * 0.95)], pavg / n]

func _cost() -> void:
	place(home)
	face(toward_camera())
	zoom = 1.0
	await wait(120)
	RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), true)
	var rows := []
	for pass_n in 2:
		for id in [1, 903, 904]:
			equip(id)
			await wait(30)
			var m: Array = await frames_ms(300)
			var r: float = RenderingServer.viewport_get_measured_render_time_cpu(root.get_viewport_rid()) + RenderingServer.get_frame_setup_time_cpu()
			var g: float = RenderingServer.viewport_get_measured_render_time_gpu(root.get_viewport_rid())
			say("   parado com %d (volta %d): quadro medio %.3f ms, mediana %.3f, p95 %.3f; processo %.3f ms; render cpu %.3f gpu %.3f ms" % [id, pass_n + 1, m[0], m[1], m[2], m[3], r, g])
	# custo da troca: primeira vez de cada modelo e as seguintes (a chamada inteira do inventario, e o quadro seguinte)
	for id in [902, 902, 27, 27, 3013, 3013, 902, 26, 25]:
		var slot := SHIELD if id == 3013 else WEAPON
		if slot == SHIELD:
			unequip(SHIELD)
		else:
			unequip()
		await wait(5)
		var before := Time.get_ticks_usec()
		var r: Dictionary = equip(id, slot)
		await process_frame
		var spent := (Time.get_ticks_usec() - before) / 1000.0
		say("   troca para %d: chamada do inventario %.2f ms; ate o fim do quadro seguinte %.2f ms" % [id, r["ms"], spent])
	unequip(SHIELD)
	for path in ["res://Assets/Models/Armas/lote2_01.glb", "res://Assets/Models/Armas/lote2_14.glb", "res://Assets/Models/Escudos/escudo_11.glb"]:
		say("   o que pesa na leitura de %s (ms): %s" % [path, str(arm.ProfileLoad(path))])
	# de novo, do zero: a primeira troca depois de esquecer as malhas lidas (com o pre-carregamento, se houver)
	arm.ForgetMeshes()
	unequip()
	say("   itens na mochila (inventario reaplicado): %.2f ms" % arm.Give(game, PackedInt32Array([902, 27, 45])))
	await wait(90)
	for id in [902, 27, 45]:
		unequip()
		await wait(5)
		var r2: Dictionary = equip(id)
		say("   troca (malhas esquecidas e inventario reaplicado 90 quadros antes) para %d: %.2f ms" % [id, r2["ms"]])
	var base: float = arm.Refresh(game)
	say("   atualizacao do inventario sem mudanca (Show sai cedo): %.2f ms, %.2f ms" % [base, arm.Refresh(game)])

# ---------------------------------------------------------------- mago e elfa (criterio 9)

func _class() -> void:
	say("classe: %s" % str(arm.ClassCheck(game)))
	place(home)
	face(toward_camera())
	zoom = 0.6
	await wait(60)
	await grab("%s/classe_parado.jpg" % out_dir, Vector2i(560, 620), 1.0)
	hero.WalkTo(game, home + across() * 6.0)
	await wait(30)
	await grab("%s/classe_andando.jpg" % out_dir, Vector2i(560, 620), 1.0)
	hero.Stop(game)
	say("classe depois: %s" % str(arm.ClassCheck(game)))

func _end(code: int) -> void:
	if csv != null:
		csv.close()
	var f := FileAccess.open("%s/relato.txt" % out_dir, FileAccess.WRITE)
	f.store_string("\n".join(log_lines) + "\n")
	f.close()
	print("FIM")
	quit(code)

# ================================================================ rodada 2 (2026-12-09): correcoes do critico

const BASE_2H := ["Idle", "Idle2H", "Walk", "Walk2H", "Run", "Run2H", "Attack", "Attack2H", "Attack2", "Attack2H2", "SkillSlash", "SkillSlash2H", "SkillImpale", "SkillImpale2H"]

func r2_open(name: String) -> void:
	r2 = FileAccess.open("%s/%s" % [out_dir, name], FileAccess.WRITE)

## uma linha por quadro: o estado do quadro que acabou de ser desenhado (o mesmo atraso para lamina e dano)
func r2_line(take: String, k: int, mon: int, at: Vector3) -> void:
	var info: Dictionary = hero.Info(game)
	var b: Dictionary = arm.Blade(game)
	var clip := String(info["clip"])
	var tip: Vector3 = b.get("tip", Vector3.ZERO)
	r2.store_line("%s;%d;%s;%s;%.4f;%.3f;%.4f;%.4f;%.4f;%.4f;%.1f;%.4f;%.4f;%.4f;%d" % [take, k, clip, arm.TimingClip(game, clip), info["pos"], info["scale"],
		b.get("tip_y", 9.0), b.get("left_dist", 9.0), b.get("right_dist", 9.0), arm.BladeTo(game, at) if mon >= 0 else 9.0,
		arm.MonsterHp(game, mon) if mon >= 0 else -1.0, tip.x, tip.y, tip.z, Time.get_ticks_usec()])

func _r2_skills() -> void:
	if variant.begins_with("antes"):
		arm.SetPosture(game, "2H", BASE_2H)
	var ids := [904] if variant.ends_with("904") else ([25] if variant.ends_with("25") else [904, 25])
	r2_open("golpes_r2.csv")
	r2.store_line("tomada;quadro;clipe;tempo_por;posicao;velocidade;ponta_y;esq_dist;dir_dist;lamina_alvo;hp_alvo;px;py;pz;us")
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	var a := deg_to_rad(40.0)
	var dir := (toward_camera() * cos(a) + across() * sin(a)).normalized()
	zoom = 0.6
	for id in ids:
		equip(id)
		var casts := [["furioso", 907], ["mortal", 908], ["giratorio", 906], ["fortaleza", 909]]
		if variant.begins_with("depois"):
			casts.append(["mortal_empalar", 908])
			casts.append(["fortaleza_idle", 909])
		for c in casts:
			var take := "%d_%s" % [id, c[0]]
			if take.ends_with("mortal_empalar"):
				arm.SetPosture(game, "2H", BASE_2H + ["SkillRage", "Attack2H", "SkillDeathStab", "SkillImpale2H", "Hit", "Idle2H"])
			if take.ends_with("fortaleza_idle"):
				arm.SetPosture(game, "2H", BASE_2H + ["SkillRage", "Attack2H", "SkillDeathStab", "Attack2H2", "Hit", "Idle2H", "Buff", "Idle2H"])
			place(field)
			hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
			arm.Tough(game, target)
			face(dir)
			await wait(40)
			hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
			arm.Tough(game, target)
			await wait(4)
			var at: Vector3 = arm.MonsterAt(game, target)
			var skill: int = c[1]
			var lens := {}
			for nm in ["SkillRage", "SkillDeathStab", "SkillSpin", "Buff", "Hit", "Idle"]:
				lens[nm] = "%s %.3f s" % [str(arm.Behind(game).get(nm, "?")), float(hero.ClipLength(game, nm))]
			say("   %s: por tras dos nomes %s" % [take, str(lens)])
			var fn := func(k: int) -> void:
				r2_line(take, k, target, at)
				if k == 4:
					if skill == 908:
						arm.CastSingle(game, skill, target)
					elif skill == 909:
						arm.CastBuff(game, skill)
					else:
						arm.CastArea(game, skill)
			await film(take, 110, CROP, 2, fn)
		if variant.begins_with("depois"):
			arm.SetPosture(game, "2H", BASE_2H + ["SkillRage", "Attack2H", "SkillDeathStab", "Attack2H2", "Hit", "Idle2H"])
		# Hit: apanha parado (a mesma funcao do revide do servidor)
		place(field)
		hero.Place(game, target, hero.ToLogical(field + across() * 40.0))
		face(dir)
		await wait(60)
		var hit_len := float(hero.ClipLength(game, "Hit"))
		say("   %d Hit: clipe por tras %s, %.2f s" % [id, str(arm.Behind(game).get("Hit", "?")), hit_len])
		var hurt := func(k: int) -> void:
			r2_line("%d_hit" % id, k, -1, Vector3.ZERO)
			if k == 10:
				hero.Hurt(game, 25)
		await film("%d_hit" % id, int(hit_len * 60.0) + 70, CROP, 2, hurt)
		# Death (so registrar)
		var death_len := float(hero.ClipLength(game, "Death"))
		var die := func(k: int) -> void:
			r2_line("%d_morte" % id, k, -1, Vector3.ZERO)
			if k == 4:
				hero.PlayAction(game, "Death", death_len)
		await film("%d_morte" % id, int(death_len * 60.0) + 40, CROP, 2, die)
		hero.PlayAction(game, "Idle", 1.0)
		await wait(20)
	r2.close()

## escudo: os encaixes candidatos, medidos (sem filmar) nos clipes de base, um clipe por vez no lugar
const SHIELD_CLIPS := ["Idle", "Walk", "Run", "Attack", "Attack2", "SkillDefense"]

func shield_stats(tag: String) -> void:
	# parado e golpes no lugar (os golpes nao sao cortados); andar e correr de verdade no campo: parado, o jogo volta o
	# Walk/Run para o Idle no quadro seguinte
	var acc := {}
	place(field if field != Vector3.ZERO else home)
	await wait(20)
	for clip in ["Idle", "Attack", "Attack2", "SkillDefense"]:
		var n := mini(int(float(hero.ClipLength(game, clip)) * 60.0), 120)
		if clip != "Idle":
			hero.PlayAction(game, clip, hero.ClipLength(game, clip))
		for k in n:
			await process_frame
			shield_sample(acc, tag, String(hero.Info(game)["clip"]), k)
	if field != Vector3.ZERO:
		var lane := toward_camera() * 6.0
		place(field + lane - across() * 12.0)
		await wait(20)
		hero.WalkTo(game, field + lane + across() * 14.0)
		for k in 170:
			await process_frame
			shield_sample(acc, tag, String(hero.Info(game)["clip"]), k)
		hero.Stop(game)
	for clip in ["Idle", "Walk", "Run", "Attack", "Attack2", "SkillDefense"]:
		if not acc.has(clip):
			continue
		var v: Array = acc[clip]
		var n := v.size()
		var uy := 0.0
		var lying := 0
		var ny := 0.0
		var nf := 0.0
		var nl := 0.0
		var h_max := -9.0
		for s in v:
			uy += float(s["uy"])
			if float(s["uy"]) < 0.5:
				lying += 1
			ny += float(s["ny"])
			nf += float(s["nf"])
			nl += float(s["nl"])
			h_max = max(h_max, float(s["h"]))
		say("   %-26s %-13s alto em pe |u.y| med %.2f, comprido deitado (<0,5) %3d/%3d q; face: |n.y| med %.2f, p/ frente %+.2f, p/ fora %+.2f; centro max %.2f m" % [tag, clip, uy / n, lying, n, ny / n, nf / n, nl / n, h_max])

func shield_sample(acc: Dictionary, tag: String, clip: String, k: int) -> void:
	var s: Dictionary = arm.ShieldInfo(game)
	if s.is_empty():
		return
	if not acc.has(clip):
		acc[clip] = []
	acc[clip].append(s)
	r2.store_line("%s;%s;%d;%.3f;%.3f;%.3f;%.3f;%.3f;%.3f;%.3f" % [tag, clip, k, s["ny"], s["nf"], s["nl"], s["h"], s["fwd"], s["side"], s["uy"]])

func _r2_shield_search() -> void:
	r2_open("escudo_busca.csv")
	r2.store_line("encaixe;clipe;quadro;ny;nf;nl;altura;frente;lado;uy")
	equip(903)
	var ok: bool = await find_field()
	await wait(10)
	for sid in [3008]:
		equip(sid, SHIELD)
		await wait(10)
		for cfg in [[0, 0.0, 0], [0, 0.0, 45], [0, 0.0, -45], [0, 0.0, 90], [45, 0.0, 0], [-45, 0.0, 0], [0, 0.06, 0]]:
			arm.ShieldTry2(game, float(cfg[0]), float(cfg[1]), float(cfg[2]))
			await shield_stats("%d giro%+d cot%.2f plano%+d" % [sid, cfg[0], cfg[1], cfg[2]])
		arm.ShieldTry(game, 0.0, 0.0)
	r2.close()

## escudo: antes x depois (variante = rotulo; o encaixe e o do codigo compilado), 3 formas
func _r2_shield() -> void:
	r2_open("escudo_r2.csv")
	r2.store_line("encaixe;clipe;quadro;ny;nf;nl;altura;frente;lado;uy")
	equip(903)
	var ok: bool = await find_field()
	for sid in [3000, 3001, 3008]:
		equip(sid, SHIELD)
		place(home)
		var a := deg_to_rad(-45.0)
		face((toward_camera() * cos(a) + across() * sin(a)).normalized())
		zoom = 0.6
		await wait(40)
		await grab("%s/%s_%d_parado.jpg" % [out_dir, variant, sid], Vector2i(520, 600))
		face(toward_camera())
		await wait(10)
		await grab("%s/%s_%d_frente.jpg" % [out_dir, variant, sid], Vector2i(520, 600))
		await shield_stats("%s %d" % [variant, sid])
		place(home)
		face((toward_camera() * cos(a) + across() * sin(a)).normalized())
		await wait(20)
		await film_actions("%s_%d_golpes" % [variant, sid], ["Attack", "Attack2", "SkillDefense"])
		if ok:
			var lane := toward_camera() * 6.0
			place(field + lane - across() * 9.0)
			await wait(30)
			hero.WalkTo(game, field + lane + across() * 12.0)
			await film("%s_%d_correndo" % [variant, sid], 140)
			hero.Stop(game)
			await wait(20)
	r2.close()

## corrida com 901 e 902 (ponta x chao e x tornozelo); lanca com as habilidades ja vai no r2_golpes
func _r2_run() -> void:
	r2_open("corrida_r2.csv")
	r2.store_line("tomada;quadro;clipe;ponta_y;ponta_x_tornozelo_e;ponta_x_tornozelo_d")
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	for id in [901, 902, 903]:
		equip(id)
		var lane := toward_camera() * 6.0
		place(field + lane - across() * 12.0)
		zoom = 0.6
		await wait(40)
		hero.WalkTo(game, field + lane + across() * 14.0)
		var take := "corrida_%d" % id
		var fn := func(k: int) -> void:
			var b: Dictionary = arm.Blade(game)
			var tip: Vector3 = b.get("tip", Vector3.ZERO)
			var la := bone_world(bone("LeftFoot"))
			var ra := bone_world(bone("RightFoot"))
			r2.store_line("%s;%d;%s;%.4f;%.4f;%.4f" % [take, k, hero.Info(game)["clip"], b.get("tip_y", 9.0), tip.distance_to(la), tip.distance_to(ra)])
		await film(take, 200, CROP, 2, fn)
		hero.Stop(game)
		await wait(30)
	r2.close()

# ================================================================ rodada 3 (2026-12-09): clipes 2H que faltavam, Empalar, escudo
## o heroi com os clipes novos: so na memoria desta execucao (o glb do projeto nao muda)
const R3_GLB := "C:/tmp/heroi_hab/hero_knight_2h.glb"
const R3_NEW := ["Buff2H", "SkillSpin2H", "Hit2H", "Death2H"]
## a postura 2H da rodada 2 (o "antes" desta rodada)
const R3_BEFORE := ["SkillRage", "Attack2H", "SkillDeathStab", "Attack2H2", "Hit", "Idle2H"]

func r3_line(take: String, k: int, mon: int, at: Vector3) -> void:
	var info: Dictionary = hero.Info(game)
	var b: Dictionary = arm.Blade(game)
	var clip := String(info["clip"])
	var tip: Vector3 = b.get("tip", Vector3.ZERO)
	var butt: float = b.get("butt_y", 9.0)
	var flat := 9.0
	if mon >= 0:
		flat = Vector2(tip.x - at.x, tip.z - at.z).length()
	r2.store_line("%s;%d;%s;%s;%.4f;%.4f;%.3f;%.4f;%.4f;%.4f;%.4f;%.4f;%.1f;%.4f;%.4f;%.4f;%.4f;%d" % [take, k, clip, arm.TimingClip(game, clip),
		float(arm.ImpactFractionNow(game, clip)) if clip != "" else -1.0, info["pos"], info["scale"], b.get("tip_y", 9.0), butt,
		b.get("left_dist", 9.0), b.get("right_dist", 9.0), arm.BladeTo(game, at) if mon >= 0 else 9.0,
		arm.MonsterHp(game, mon) if mon >= 0 else -1.0, flat, tip.x, tip.y, tip.z, Time.get_ticks_usec()])

func _r3_skills() -> void:
	var loops0: Dictionary = arm.SharedLoops(game)
	if variant.begins_with("antes"):
		arm.SetPosture(game, "2H", BASE_2H + R3_BEFORE)
		arm.SetTiming("SkillImpale2H", -1.0, -1.0, -1.0)
	elif variant.begins_with("projeto"):
		say("   so o glb do projeto (sem os clipes novos): a tabela de hoje tem de cair nos candidatos seguintes")
	else:
		say("   clipes novos postos na biblioteca (so memoria): %d de %s" % [arm.AddClipsFrom(game, R3_GLB, R3_NEW), R3_GLB])
	var ids := [904] if variant.ends_with("904") else [25]
	r2_open("golpes_r3.csv")
	r2.store_line("tomada;quadro;clipe;tempo_por;impacto;posicao;velocidade;ponta_y;pomo_y;esq_dist;dir_dist;lamina_alvo;hp_alvo;ponta_alvo_h;px;py;pz;us")
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	var a := deg_to_rad(40.0)
	var dir := (toward_camera() * cos(a) + across() * sin(a)).normalized()
	zoom = 0.6
	for id in ids:
		equip(id)
		var names := {}
		for nm in ["Buff", "SkillSpin", "SkillImpale", "Hit", "Death", "Idle"]:
			names[nm] = "%s tempo_por=%s impacto=%.4f %.3f s" % [str(arm.Behind(game).get(nm, "?")), arm.TimingClip(game, nm), float(arm.ImpactFractionNow(game, nm)), float(hero.ClipLength(game, nm))]
		say("   %d por tras dos nomes: %s" % [id, str(names)])
		for c in [["fortaleza", 909], ["giratorio", 906], ["empalar", 910]]:
			var take := "%d_%s" % [id, c[0]]
			place(field)
			hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
			arm.Tough(game, target)
			face(dir)
			await wait(40)
			hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
			arm.Tough(game, target)
			await wait(4)
			var at: Vector3 = arm.MonsterAt(game, target)
			var skill: int = c[1]
			var fn := func(k: int) -> void:
				r3_line(take, k, target, at)
				if k == 4:
					if skill == 910:
						arm.CastSingle(game, skill, target)
					elif skill == 909:
						arm.CastBuff(game, skill)
					else:
						arm.CastArea(game, skill)
			await film(take, 110, CROP, 2, fn)
		place(field)
		hero.Place(game, target, hero.ToLogical(field + across() * 40.0))
		face(dir)
		await wait(60)
		var hit_len := float(hero.ClipLength(game, "Hit"))
		var hurt := func(k: int) -> void:
			r3_line("%d_hit" % id, k, -1, Vector3.ZERO)
			if k == 10:
				hero.Hurt(game, 25)
		await film("%d_hit" % id, mini(int(hit_len * 60.0), 120) + 50, CROP, 2, hurt)
		hero.PlayAction(game, "Idle", 1.0)
		await wait(20)
		var death_len := float(hero.ClipLength(game, "Death"))
		var die := func(k: int) -> void:
			r3_line("%d_morte" % id, k, -1, Vector3.ZERO)
			if k == 4:
				hero.PlayAction(game, "Death", death_len)
		await film("%d_morte" % id, int(death_len * 60.0) + 40, CROP, 2, die)
		hero.PlayAction(game, "Idle", 1.0)
		await wait(20)
	unequip()
	await wait(10)
	var loops1: Dictionary = arm.SharedLoops(game)
	var changed := []
	for n in loops0:
		if loops1.get(n, -1) != loops0[n]:
			changed.append("%s %s->%s" % [n, loops0[n], loops1.get(n, -1)])
	say("   modo de laco na biblioteca compartilhada: %d clipes, mudaram %d %s" % [loops0.size(), changed.size(), str(changed)])
	r2.close()

## escudo por inclinacao: um escudo por execucao (variante = id), 0/20/30/45 graus; numeros + fotos de cada clipe
func _r3_shield() -> void:
	var sid := int(variant)
	r2_open("escudo_r3.csv")
	r2.store_line("encaixe;clipe;quadro;ny;nf;nl;altura;frente;lado;uy")
	equip(903)
	var ok: bool = await find_field()
	equip(sid, SHIELD)
	await wait(10)
	var a := deg_to_rad(-45.0)
	var side_view := (toward_camera() * cos(a) + across() * sin(a)).normalized()
	zoom = 0.6
	for tilt in [0, 20, 30, 45]:
		arm.SetShieldTilt(game, sid, float(tilt))
		var tag := "%d_inc%02d" % [sid, tilt]
		place(home)
		face(side_view)
		await wait(30)
		await grab("%s/%s_parado.jpg" % [out_dir, tag], Vector2i(520, 600))
		for clip in ["Attack", "Attack2", "SkillDefense"]:
			hero.PlayAction(game, clip, hero.ClipLength(game, clip))
			var n := int(float(hero.ClipLength(game, clip)) * 60.0)
			for k in n:
				await process_frame
				if k == int(n * 0.40):
					await grab("%s/%s_%s.jpg" % [out_dir, tag, clip], Vector2i(520, 600))
			await wait(10)
		await shield_stats(tag)
		if ok:
			var lane := toward_camera() * 6.0
			place(field + lane - across() * 9.0)
			await wait(20)
			hero.WalkTo(game, field + lane + across() * 12.0)
			for k in 60:
				await process_frame
				if k == 45:
					await grab("%s/%s_correndo.jpg" % [out_dir, tag], Vector2i(520, 600))
			hero.Stop(game)
	arm.SetShieldTilt(game, sid, -999.0)
	r2.close()

# ================================================================ rodada 3 do arquivo (2026-12-09): o glb novo e a tabela lidos
# pelo caminho normal do jogo (MU_TESTE_HEROI_GLB / MU_TESTE_APARENCIA, so no ajudante de teste), nada posto na memoria depois
const DELAY_NAMES := ["Attack", "Attack2", "Buff", "SkillSpin", "SkillImpale", "SkillDeathStab", "SkillRage", "Hit", "Death"]
const DELAY_SPEEDS := [0.0, 0.85, 1.0, 1.125, 1.8]

## volta a locomocao logo depois do golpe: anda (e o jogo passa a correr no embalo) por 2 s, filmado e medido
func back_to_moving(take: String) -> void:
	var to := player.global_position + across() * 14.0
	hero.WalkTo(game, to)
	var fn := func(k: int) -> void:
		r3_line(take, k, -1, Vector3.ZERO)
	await film(take, 120, CROP, 2, fn)
	hero.Stop(game)
	await wait(10)

func _r3a_skills() -> void:
	var loops0: Dictionary = arm.SharedLoops(game)
	var has := []
	for c in R3_NEW:
		has.append("%s=%s" % [c, arm.ModelHasClip(game, c)])
	say("   o heroi da cena tem os clipes novos no proprio AnimationPlayer: %s; clipes no modelo: %d" % [", ".join(has), (hero.Clips(game) as Array).size()])
	say("   atraso do impacto sem arma (regra x conta antiga): %s" % arm.ImpactDelayCheck(game, DELAY_NAMES, DELAY_SPEEDS))
	var ids := [904] if variant.ends_with("904") else [25]
	r2_open("golpes_r3.csv")
	r2.store_line("tomada;quadro;clipe;tempo_por;impacto;posicao;velocidade;ponta_y;pomo_y;esq_dist;dir_dist;lamina_alvo;hp_alvo;ponta_alvo_h;px;py;pz;us")
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	var a := deg_to_rad(40.0)
	var dir := (toward_camera() * cos(a) + across() * sin(a)).normalized()
	zoom = 0.6
	for id in ids:
		equip(id)
		var names := {}
		for nm in ["Buff", "SkillSpin", "SkillImpale", "Hit", "Death", "Idle"]:
			names[nm] = "%s tempo_por=%s impacto=%.4f %.3f s" % [str(arm.Behind(game).get(nm, "?")), arm.TimingClip(game, nm), float(arm.ImpactFractionNow(game, nm)), float(hero.ClipLength(game, nm))]
		say("   %d por tras dos nomes: %s" % [id, str(names)])
		say("   %d atraso do impacto (regra x conta antiga): %s" % [id, arm.ImpactDelayCheck(game, DELAY_NAMES, DELAY_SPEEDS)])
		var casts := [["fortaleza", 909], ["giratorio", 906]]
		if id == 25:
			casts.append(["empalar", 910])
		for c in casts:
			var take := "%d_%s" % [id, c[0]]
			place(field)
			hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
			arm.Tough(game, target)
			face(dir)
			await wait(40)
			hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
			arm.Tough(game, target)
			await wait(4)
			var at: Vector3 = arm.MonsterAt(game, target)
			var skill: int = c[1]
			var fn := func(k: int) -> void:
				r3_line(take, k, target, at)
				if k == 4:
					if skill == 910:
						arm.CastSingle(game, skill, target)
					elif skill == 909:
						arm.CastBuff(game, skill)
					else:
						arm.CastArea(game, skill)
			await film(take, 80, CROP, 2, fn)
			await back_to_moving(take + "_volta")
		place(field)
		hero.Place(game, target, hero.ToLogical(field + across() * 40.0))
		face(dir)
		await wait(60)
		var hit_len := float(hero.ClipLength(game, "Hit"))
		var hurt := func(k: int) -> void:
			r3_line("%d_hit" % id, k, -1, Vector3.ZERO)
			if k == 10:
				hero.Hurt(game, 25)
		await film("%d_hit" % id, mini(int(hit_len * 60.0), 120) + 20, CROP, 2, hurt)
		await back_to_moving("%d_hit_volta" % id)
		place(field)
		face(dir)
		hero.PlayAction(game, "Idle", 1.0)
		await wait(20)
		var death_len := float(hero.ClipLength(game, "Death"))
		var die := func(k: int) -> void:
			r3_line("%d_morte" % id, k, -1, Vector3.ZERO)
			if k == 4:
				hero.PlayAction(game, "Death", death_len)
		await film("%d_morte" % id, int(death_len * 60.0) + 20, CROP, 2, die)
		await back_to_moving("%d_morte_volta" % id)
	unequip()
	await wait(10)
	var loops1: Dictionary = arm.SharedLoops(game)
	var changed := []
	for n in loops0:
		if loops1.get(n, -1) != loops0[n]:
			changed.append("%s %s->%s" % [n, loops0[n], loops1.get(n, -1)])
	say("   modo de laco na biblioteca compartilhada: %d clipes, mudaram %d %s" % [loops0.size(), changed.size(), str(changed)])
	r2.close()

## escudo com a inclinacao lida da tabela (nada posto na memoria): parado, correndo, Attack2, Defesa + numeros
func _r3a_shield() -> void:
	var sid := int(variant)
	r2_open("escudo_r3.csv")
	r2.store_line("encaixe;clipe;quadro;ny;nf;nl;altura;frente;lado;uy")
	equip(903)
	var ok: bool = await find_field()
	equip(sid, SHIELD)
	await wait(10)
	say("   inclinacao lida da tabela para %d: %.1f (-1 = sem campo)" % [sid, float(arm.ShieldTiltRead(sid))])
	var a := deg_to_rad(-45.0)
	var side_view := (toward_camera() * cos(a) + across() * sin(a)).normalized()
	zoom = 0.6
	var tag := "%d_arq%02d" % [sid, int(arm.ShieldTiltRead(sid))]
	place(home)
	face(side_view)
	await wait(30)
	await grab("%s/%s_parado.jpg" % [out_dir, tag], Vector2i(520, 600))
	for clip in ["Attack2", "SkillDefense"]:
		hero.PlayAction(game, clip, hero.ClipLength(game, clip))
		var n := int(float(hero.ClipLength(game, clip)) * 60.0)
		for k in n:
			await process_frame
			if k == int(n * 0.40):
				await grab("%s/%s_%s.jpg" % [out_dir, tag, clip], Vector2i(520, 600))
		await wait(10)
	await shield_stats(tag)
	if ok:
		var lane := toward_camera() * 6.0
		place(field + lane - across() * 9.0)
		await wait(20)
		hero.WalkTo(game, field + lane + across() * 12.0)
		for k in 60:
			await process_frame
			if k == 45:
				await grab("%s/%s_correndo.jpg" % [out_dir, tag], Vector2i(520, 600))
		hero.Stop(game)
	r2.close()

# ================================================================ aplicado (2026-12-09): o glb e a tabela DO PROJETO, sem nada de teste
## fotos: espadao 904 parado e Fortaleza, lanca 25 parado e Empalar, escudo 3001 parado e correndo
func shot_at(name: String, frac: float, clip: String, start: Callable) -> void:
	start.call()
	var n := int(float(hero.ClipLength(game, clip)) * 60.0 / maxf(0.5, float(hero.Info(game)["scale"])))
	for k in n + 30:
		await process_frame
		var info: Dictionary = hero.Info(game)
		if String(info["clip"]) == clip and float(info["pos"]) >= frac * float(hero.ClipLength(game, clip)):
			await grab("%s/%s.jpg" % [out_dir, name], Vector2i(560, 640))
			say("   foto %s: clipe %s aos %.3f s" % [name, clip, float(info["pos"])])
			return
	say("   foto %s: o clipe %s nao chegou" % [name, clip])

func _applied() -> void:
	say("   modelo: %d clipes; Buff2H no heroi: %s; inclinacao lida 3001: %.1f" % [(hero.Clips(game) as Array).size(), arm.ModelHasClip(game, "Buff2H"), float(arm.ShieldTiltRead(3001))])
	var ok: bool = await find_field()
	if not ok:
		say("ERRO: sem campo")
		return
	var a := deg_to_rad(40.0)
	var dir := (toward_camera() * cos(a) + across() * sin(a)).normalized()
	zoom = 0.6
	for c in [[904, "Buff", 0.32, 909], [25, "SkillImpale", 0.37, 910]]:
		var id: int = c[0]
		equip(id)
		place(field)
		hero.Place(game, target, hero.ToLogical(field + across() * 40.0))
		face(dir)
		await wait(40)
		await grab("%s/%d_parado.jpg" % [out_dir, id], Vector2i(560, 640))
		hero.Place(game, target, hero.ToLogical(field + dir * 1.8))
		arm.Tough(game, target)
		await wait(30)
		var skill: int = c[3]
		var cast := func() -> void:
			if skill == 909:
				arm.CastBuff(game, skill)
			else:
				arm.CastSingle(game, skill, target)
		await shot_at("%d_%s" % [id, "fortaleza" if skill == 909 else "empalar"], c[2], c[1], cast)
		await wait(60)
	unequip()
	equip(903)
	equip(3001, SHIELD)
	place(home)
	var b := deg_to_rad(-45.0)
	face((toward_camera() * cos(b) + across() * sin(b)).normalized())
	await wait(40)
	await grab("%s/3001_parado.jpg" % out_dir, Vector2i(560, 640))
	var lane := toward_camera() * 6.0
	place(field + lane - across() * 9.0)
	await wait(20)
	hero.WalkTo(game, field + lane + across() * 12.0)
	for k in 70:
		await process_frame
		if k == 60:
			await grab("%s/3001_correndo.jpg" % out_dir, Vector2i(560, 640))
			say("   foto 3001_correndo: clipe %s" % hero.Info(game)["clip"])
	hero.Stop(game)
