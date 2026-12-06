extends SceneTree
## Rodada 167: confere e fotografa os monstros DENTRO do jogo (a cena Game.tscn, offline, com o C# do cliente), pela
## câmera do jogo. Prova das animações novas da Aranha e do Budge Dragon e dos monstros dourados.
## Não liga no servidor. Precisa do ajudante de teste (Tools/Blender/monstros/AjudanteDeTeste.cs) copiado para
## Client/Scripts da CÓPIA DE TESTE e compilado lá. Nunca rodar no jogo aberto do Diretor.
## Uso (sempre com timeout, a partir da cópia de teste):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este arquivo> -- <pasta das fotos> <modo> --lorencia-nova
## Modos:
##   medir   Lorencia, só as medidas do modo folhas, sem fotos.
##   folhas  Lorencia, monstro parado no quadro pedido de cada clipe (o jogo fica em pausa; a pose vem do clipe):
##           Aranha e Budge Dragon, Idle/Walk/Attack/Death; e os dourados de Lorencia ao lado do comum.
##   noria   Golden Goblin ao lado do Goblin.
##   devias  Golden Soldier e Golden Titan (provisórios).
##   vivo    Lorencia, o jogo rodando: o monstro persegue o herói, bate e é derrubado. Mede o pé no chão da aranha,
##           o ritmo do andar, o instante do golpe e a queda do voador, quadro a quadro (arquivo vivo_<nome>.csv).
## As fotos saem inteiras (1600x900); as folhas são montadas depois (Tools/Blender/monstros/folha_jogo.py).

const HELPER := "res://Scripts/AjudanteDeTeste.cs"
const FLYER_FALL := 0.6

var out_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var cam_offset := Vector3.ZERO
var log_lines: PackedStringArray = []

func _initialize() -> void:
	_run.call_deferred()

func say(text: String) -> void:
	print(text)
	log_lines.append(text)

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	if args.size() < 2:
		print("uso: -- <pasta das fotos> <folhas|noria|devias|vivo> --lorencia-nova")
		quit(1)
		return
	out_dir = args[0]
	var mode: String = args[1]
	DirAccess.make_dir_recursive_absolute(out_dir)
	if not ResourceLoader.exists(HELPER):
		print("ERRO: falta o ajudante de teste em %s (copie Tools/Blender/monstros/AjudanteDeTeste.cs para Client/Scripts da cópia de teste e compile)" % HELPER)
		quit(1)
		return
	helper = load(HELPER).new()
	root.add_child(helper)
	helper.SetMap({"noria": 2, "devias": 3}.get(mode, 1))
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	for f in 240:
		await process_frame
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	cam_offset = camera.global_position - player.global_position
	say("mapa=%d camera-heroi=%s fov=%.1f monstros=%d" % [helper.Map(), str(cam_offset), camera.fov, helper.List(game).size()])
	match mode:
		"folhas": await _folhas(false)
		"medir": await _folhas(true)
		"noria": await _pares([["Goblin", "Golden Goblin"]], "Goblin", ["Golden Goblin"])
		"devias": await _pares([["Golden Soldier", "Golden Titan"]], "", ["Golden Soldier", "Golden Titan"])
		"vivo": await _vivo(args.slice(2))
	var f := FileAccess.open("%s/registro_%s.txt" % [out_dir, mode], FileAccess.WRITE)
	f.store_string("\n".join(log_lines) + "\n")
	f.close()
	quit()

# ---------------------------------------------------------------- achados

func first_id(monster_name: String, awake_only := false) -> int:
	var best := -1
	for m in helper.List(game):
		if m["name"] == monster_name and (not awake_only or m["alive"]):
			if best < 0 or int(m["id"]) < best:
				best = int(m["id"])
	return best

func node_of(id: int) -> Node3D:
	return game.get_node_or_null("Monster_%d" % id)

func anim_of(id: int) -> AnimationPlayer:
	return node_of(id).find_child("AnimationPlayer", true, false)

func across() -> Vector3:
	# a direção que atravessa a tela, da esquerda para a direita, no chão
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func toward_camera() -> Vector3:
	return Vector3(cam_offset.x, 0, cam_offset.z).normalized()

func place_hero(at: Vector3) -> void:
	player.global_position = Vector3(at.x, 0.1, at.z)

func place(id: int, at: Vector3) -> void:
	helper.Place(game, id, helper.ToLogical(at))

func hide_others(keep: Array) -> void:
	for m in helper.List(game):
		var n := node_of(int(m["id"]))
		if n != null and not keep.has(int(m["id"])):
			n.visible = false

func sleep_near(center: Vector3, radius: float, keep: Array) -> int:
	var count := 0
	for m in helper.List(game):
		var n := node_of(int(m["id"]))
		if n == null or keep.has(int(m["id"])) or not m["alive"]:
			continue
		if n.global_position.distance_to(center) < radius:
			helper.Sleep(game, int(m["id"]))
			count += 1
	return count

func show_solid(id: int) -> void:
	var n := node_of(id)
	n.visible = true
	for g in n.find_children("*", "GeometryInstance3D", true, false):
		(g as GeometryInstance3D).transparency = 0.0
	var visual: Node3D = n.get_node("Visual")
	visual.position = Vector3.ZERO
	visual.rotation = Vector3.ZERO
	visual.scale = Vector3.ONE

func aim(at: Vector3, height: float, closer: float) -> void:
	# a câmera do jogo olha para 1 m acima do pé do herói; aqui olha para <height> acima de <at>, de mais perto
	var forward := -camera.global_transform.basis.z
	camera.global_position = at + cam_offset + Vector3(0, height - 1.0, 0) + forward * closer

func labels(ids: Array, on: bool) -> void:
	for id in ids:
		for c in node_of(id).get_children():
			if c is Label3D:
				(c as Label3D).visible = on

func shot(file: String) -> void:
	await process_frame
	await process_frame
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_jpg("%s/%s.jpg" % [out_dir, file], 0.92)

func pose(id: int, clip: String, t: float) -> void:
	var n := node_of(id)
	var a := anim_of(id)
	var body: Node3D = n.get_node("Visual/Body")
	var fly: float = helper.Info(game, id)["fly_height"]
	a.process_mode = Node.PROCESS_MODE_ALWAYS
	a.play(clip, 0.0)
	a.speed_scale = 0.0
	a.seek(t, true)
	body.rotation = Vector3.ZERO
	# o voador cai enquanto o clipe de morte toca: a mesma conta do jogo (Monster.PlayDeath, queda em FlyerFallSeconds)
	body.position = Vector3(0, fly * (1.0 - pow(min(t / FLYER_FALL, 1.0), 2.0)) if clip == "Death" else fly, 0)

func describe(id: int) -> void:
	var n := node_of(id)
	var a := anim_of(id)
	var info: Dictionary = helper.Info(game, id)
	var clips := []
	if a != null:
		for c in a.get_animation_list():
			clips.append("%s %.3f s" % [c, a.get_animation(c).length])
	var sk: Skeleton3D = n.find_child("Skeleton3D", true, false)
	var meshes := n.find_children("*", "MeshInstance3D", true, false)
	var mat := "-"
	if meshes.size() > 0:
		var m: Material = (meshes[0] as MeshInstance3D).get_active_material(0)
		mat = m.get_class() + ("(" + (m as ShaderMaterial).shader.resource_path.get_file() + ")" if m is ShaderMaterial else "")
	say("%s (id %d, nv %d): clipes=[%s]; ossos=%d; escala do esqueleto=%.3f; malhas=%d; material=%s; andar do clipe=%.3f m/s; golpe aos %.3f s; voo=%.2f m; rótulo a %.2f m" % [
		info["name"], id, info["level"], ", ".join(clips), sk.get_bone_count() if sk != null else 0, sk.global_basis.get_scale().x if sk != null else 0.0, meshes.size(), mat,
		info["walk_clip_speed"], info["strike_at"], info["fly_height"], _label_height(n)])

func _label_height(n: Node3D) -> float:
	for c in n.get_children():
		if c is Label3D:
			return (c as Label3D).position.y
	return 0.0

# ---------------------------------------------------------------- medidas

func feet_of(id: int) -> Array:
	# [nome da perna, osso, ponto do pé no espaço do osso] (gravado por aranha.py)
	var path := String((get_script() as Script).resource_path).get_base_dir().path_join("aranha_medidas.json")
	if not FileAccess.file_exists(path):
		say("AVISO: sem %s (rode aranha.py)" % path)
		return []
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(path))
	var sk: Skeleton3D = node_of(id).find_child("Skeleton3D", true, false)
	var feet := []
	for leg in data["legs"]:
		var bone_name: String = data["legs"][leg]["bone"]
		var bone := sk.find_bone(bone_name)
		if bone < 0:
			bone = sk.find_bone(bone_name.replace(":", "_"))
		if bone < 0:
			say("AVISO: osso %s não achado no esqueleto do jogo" % bone_name)
			continue
		var l: Array = data["legs"][leg]["local"]
		feet.append([leg, bone, Vector3(l[0], l[1], l[2])])
	return feet

func foot_world(sk: Skeleton3D, foot: Array) -> Vector3:
	return sk.global_transform * (sk.get_bone_global_pose(foot[1]) * (foot[2] as Vector3))

func measure_spider_in_place(id: int) -> void:
	# O clipe Walk, já sem o avanço (o jogo tira no WalkInPlace e guarda a velocidade): com o pé apoiado, o pé tem de
	# recuar na mesma velocidade em que o corpo avança. O que sobrar é deslize.
	var feet := feet_of(id)
	if feet.is_empty():
		return
	var n := node_of(id)
	var sk: Skeleton3D = n.find_child("Skeleton3D", true, false)
	var a := anim_of(id)
	var info: Dictionary = helper.Info(game, id)
	var speed: float = info["walk_clip_speed"]
	var front := n.global_transform.basis.z.normalized()
	var length := a.get_animation("Walk").length
	var steps := 160
	a.process_mode = Node.PROCESS_MODE_ALWAYS
	a.play("Walk", 0.0)
	a.speed_scale = 0.0
	say("Aranha, clipe Walk dentro do jogo: %.4f s, velocidade do passo %.4f m/s (o jogo toca a %.2fx passeando a 1,08 m/s e a %.2fx perseguindo a 3,0 m/s)" % [
		length, speed, clamp(1.08 / speed, 0.5, 2.4), clamp(3.0 / speed, 0.5, 2.4)])
	var worst := 0.0
	for foot in feet:
		var lowest := 1e9
		var samples := []
		for i in steps:
			var t := length * i / steps
			a.seek(t, true)
			var p := foot_world(sk, foot)
			samples.append([t, p + front * speed * t])   # onde o pé estaria no chão com o corpo andando
			lowest = min(lowest, p.y)
		var slip := 0.0
		var lift := 0.0
		var planted := 0
		var anchor = null
		var first_run := true
		var first_anchor = null
		for s in samples:
			var p: Vector3 = s[1]
			lift = max(lift, p.y - lowest)
			if p.y - lowest < 0.008:
				planted += 1
				if anchor == null:
					anchor = p
					if first_anchor == null:
						first_anchor = p
				slip = max(slip, Vector2(p.x - anchor.x, p.z - anchor.z).length())
			else:
				anchor = null
		worst = max(worst, slip)
		say("  perna %s: pé no chão em %d%% do ciclo; sobe %.3f m no passo; desliza no apoio %.4f m; ponto mais baixo a %.4f m do chão" % [
			foot[0], int(round(100.0 * planted / steps)), lift, slip, lowest - n.global_position.y])
	say("  pior deslize de pé apoiado no clipe Walk (dentro do jogo): %.4f m" % worst)

func stance_error(id: int) -> float:
	var sk: Skeleton3D = node_of(id).find_child("Skeleton3D", true, false)
	var path := String((get_script() as Script).resource_path).get_base_dir().path_join("aranha_medidas.json")
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(path))
	var worst := 0.0
	for foot in feet_of(id):
		var h: Array = data["legs"][foot[0]]["home"]
		var want: Vector3 = node_of(id).global_transform * Vector3(h[0], h[2], -h[1])
		worst = max(worst, (foot_world(sk, foot) - want).length())
	return worst

func check_stance(id: int) -> void:
	# o primeiro quadro de cada clipe tem de ser a mesma pose em pé: pés nos lugares gravados pelo Blender
	var feet := feet_of(id)
	var sk: Skeleton3D = node_of(id).find_child("Skeleton3D", true, false)
	var a := anim_of(id)
	var path := String((get_script() as Script).resource_path).get_base_dir().path_join("aranha_medidas.json")
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(path))
	for clip in ["Idle", "Walk", "Attack", "Death"]:
		pose(id, clip, 0.0)
		for f in 3:
			await process_frame
		var worst := 0.0
		var text := ""
		for foot in feet:
			var p: Vector3 = sk.get_bone_global_pose(foot[1]) * (foot[2] as Vector3)
			var h: Array = data["legs"][foot[0]]["home"]
			var want: Vector3 = sk.global_transform.affine_inverse() * (node_of(id).global_transform * Vector3(h[0], h[2], -h[1]))
			worst = max(worst, (p - want).length())
			if foot[0] == "E1":
				text = "pé E1 em %s (Blender: %s)" % [str(p), str(want)]
		say("  %s, quadro 0 (três quadros de jogo depois): pé mais longe do lugar gravado no Blender: %.4f m; %s; clipe=%s pos=%.3f tocando=%s" % [clip, worst, text, a.current_animation, a.current_animation_position, str(a.is_playing())])

func measure_loop(id: int, clip: String) -> void:
	var sk: Skeleton3D = node_of(id).find_child("Skeleton3D", true, false)
	var a := anim_of(id)
	a.process_mode = Node.PROCESS_MODE_ALWAYS
	a.play(clip, 0.0)
	a.speed_scale = 0.0
	var length := a.get_animation(clip).length
	a.seek(0.0, true)
	var first := []
	for b in sk.get_bone_count():
		first.append(sk.get_bone_global_pose(b).origin)
	a.seek(length - 0.0001, true)
	var gap := 0.0
	for b in sk.get_bone_count():
		gap = max(gap, (sk.get_bone_global_pose(b).origin - first[b]).length())
	say("  %s: %.4f s; último quadro contra o primeiro, pior osso: %.5f m (unidades do esqueleto)" % [clip, length, gap])

# ---------------------------------------------------------------- folhas (jogo em pausa)

const SPIDER_SHOTS := {
	"Idle": [0.0, 0.5, 1.0, 1.5],
	"Walk": [0.0, 0.111, 0.222, 0.333, 0.444, 0.556],
	"Attack": [0.0, 0.133, 0.233, 0.333, 0.467, 0.6, 0.8, 1.0],
	"Death": [0.0, 0.2, 0.4, 0.6, 0.9, 1.3],
}
const DRAGON_SHOTS := {
	"Idle": [0.0, 0.125, 0.25, 0.375],
	"Walk": [0.0, 0.1, 0.2, 0.3],
	"Attack": [0.0, 0.167, 0.267, 0.367, 0.5, 0.633, 0.8, 1.0],
	"Death": [0.0, 0.2, 0.4, 0.6, 0.8, 1.3],
}

func _folhas(measure_only: bool) -> void:
	var spider := first_id("Spider")
	var dragon := first_id("Budge Dragon")
	var golden := first_id("Golden Budge Dragon")
	var big := first_id("Golden Dragon")
	var red := first_id("Red Dragon")
	var spot := node_of(spider).global_position
	spot.y = 0
	say("lugar das fotos: %s (casa da aranha %d); lógico %s" % [str(spot), spider, str(helper.ToLogical(spot))])
	var side := across()
	var back := -toward_camera()
	# fora da vista dos monstros das fotos (o que enxerga mais longe vê a 8,4 m) e dentro da área adormecida
	place_hero(spot + back * 14.0 - side * 10.0)
	for id in [golden, big, red]:
		helper.Wake(game, id)
	sleep_near(spot, 30.0, [spider, dragon, golden, big, red])
	place(spider, spot)
	place(dragon, spot + side * 6.0)
	place(golden, spot + side * 12.0)
	place(big, spot + side * 18.0)
	place(red, spot + side * 24.0)
	for f in 200:
		await process_frame
	for id in [spider, dragon, golden, big, red]:
		describe(id)
	for id in [spider, dragon, golden]:
		say("  %s: PlayAttack devolve %.3f s (instante em que o golpe acerta; online o dano sai nessa hora)" % [helper.Info(game, id)["name"], helper.Strike(game, id, player.global_position)])
	for f in 90:
		await process_frame
	helper.HealHero(game)
	game.process_mode = Node.PROCESS_MODE_DISABLED
	place_hero(spot + back * 2.2 - side * 2.4)     # o herói entra na foto com o jogo já em pausa, pra dar a escala
	var all := [spider, dragon, golden, big, red]
	for id in all:
		show_solid(id)
		node_of(id).rotation = Vector3.ZERO
		node_of(id).global_position = spot
		node_of(id).visible = false

	say("medidas da Aranha dentro do jogo")
	node_of(spider).visible = true
	await check_stance(spider)
	measure_spider_in_place(spider)
	for clip in ["Idle", "Walk", "Attack", "Death"]:
		measure_loop(spider, clip)
	say("medidas do Budge Dragon dentro do jogo")
	for clip in ["Idle", "Walk", "Attack", "Death"]:
		measure_loop(dragon, clip)

	# Depois de morrer, a aranha tem de voltar à pose de parada: as pontas das pernas só têm faixa no clipe Death
	# (o Godot tira as faixas paradas no repouso) e ficavam encolhidas sem o "Deterministic" do Monster.
	pose(spider, "Death", 1.3)
	for f in 3:
		await process_frame
	pose(spider, "Idle", 0.0)
	for f in 3:
		await process_frame
	say("  depois do Death inteiro, de volta ao Idle: pé mais longe do lugar de parado %.4f m (0 = as pernas desencolheram)" % stance_error(spider))
	if measure_only:
		return
	# cada monstro sozinho, de frente em 3/4 (como o herói o vê chegando) e de perfil (andando para a direita da tela)
	for entry in [[spider, "aranha", SPIDER_SHOTS, 0.55, 5.2], [dragon, "dragao", DRAGON_SHOTS, 1.75, 4.2]]:
		var id: int = entry[0]
		hide_all(all)
		node_of(id).visible = true
		labels(all, false)
		for view in [["frente", 10.0], ["perfil", 135.0]]:
			node_of(id).rotation_degrees = Vector3(0, view[1], 0)
			for clip in entry[2]:
				var k := 0
				for t in entry[2][clip]:
					pose(id, clip, t)
					aim(spot, entry[3], entry[4])
					await shot("folha_%s_%s_%s_%d_%04d" % [entry[1], view[0], clip, k, int(round(t * 1000))])
					if id == spider and t == 0.0:
						say("  conferência na hora da foto (%s, %s): pé mais longe do lugar de parado %.4f m" % [view[0], clip, stance_error(id)])
					k += 1
		# a tela inteira do jogo, na distância normal da câmera
		labels(all, true)
		node_of(id).rotation_degrees = Vector3(0, 10.0, 0)
		pose(id, "Idle", 0.25)
		aim(spot - back * 0.0, 1.0, 0.0)
		await shot("tela_%s_idle" % entry[1])
		pose(id, "Attack", 0.367)
		await shot("tela_%s_attack" % entry[1])

	# dourados de Lorencia ao lado do comum
	hide_all(all)
	labels(all, true)
	for pair in [["ouro_budge", [dragon, golden], 3.0, 1.9, 3.2], ["ouro_dragoes", [golden, big, red], 4.6, 2.6, 1.0]]:
		hide_all(all)
		var ids: Array = pair[1]
		for i in ids.size():
			var n := node_of(ids[i])
			n.visible = true
			n.rotation_degrees = Vector3(0, 20.0, 0)
			n.global_position = spot + side * (pair[2] * (i - (ids.size() - 1) / 2.0))
			pose(ids[i], "Idle", 0.2)
		for k in 6:
			aim(spot, pair[3], pair[4])
			await shot("%s_perto_%d" % [pair[0], k])
			for f in 24:
				await process_frame
		aim(spot, 1.0, 0.0)
		await shot("%s_tela" % pair[0])
		# o dourado se mexendo: três instantes do ataque
		for i in ids.size():
			pose(ids[i], "Attack", 0.367)
		aim(spot, pair[3], pair[4])
		await shot("%s_attack" % pair[0])
		for i in ids.size():
			pose(ids[i], "Walk", 0.2)
		await shot("%s_walk" % pair[0])
		# o corpo sumindo depois da morte (meio transparente): o material de ouro tem de sumir junto
		for i in ids.size():
			pose(ids[i], "Death", 1.3)
			for g in node_of(ids[i]).find_children("*", "GeometryInstance3D", true, false):
				(g as GeometryInstance3D).transparency = 0.5
		await shot("%s_death_meio_sumido" % pair[0])
		for i in ids.size():
			show_solid(ids[i])

func hide_all(ids: Array) -> void:
	for id in ids:
		node_of(id).visible = false

# ---------------------------------------------------------------- pares (Noria e Devias)

func _pares(groups: Array, anchor_name: String, wake: Array) -> void:
	var anchor := -1
	if anchor_name != "":
		anchor = first_id(anchor_name, true)
	else:
		for m in helper.List(game):
			if m["alive"] and (anchor < 0 or int(m["id"]) < anchor):
				anchor = int(m["id"])
	var spot := node_of(anchor).global_position
	spot.y = 0
	say("lugar das fotos: %s (casa de %s, id %d)" % [str(spot), helper.Info(game, anchor)["name"], anchor])
	var side := across()
	var back := -toward_camera()
	var ids := {}
	for group in groups:
		for monster_name in group:
			ids[monster_name] = anchor if monster_name == anchor_name else first_id(monster_name)
	for monster_name in wake:
		helper.Wake(game, ids[monster_name])
	sleep_near(spot, 30.0, ids.values())
	var k := 0
	for monster_name in ids:
		place(ids[monster_name], spot + side * 6.0 * k)
		k += 1
	place_hero(spot + back * 14.0 - side * 10.0)
	for f in 200:
		await process_frame
	for monster_name in ids:
		describe(ids[monster_name])
	helper.HealHero(game)
	game.process_mode = Node.PROCESS_MODE_DISABLED
	place_hero(spot + back * 2.6 - side * 3.2)
	for monster_name in ids:
		show_solid(ids[monster_name])
		node_of(ids[monster_name]).visible = false
	var number := 0
	for group in groups:
		for i in group.size():
			var n := node_of(ids[group[i]])
			n.visible = true
			n.rotation_degrees = Vector3(0, 20.0, 0)
			n.global_position = spot + side * (2.6 * (i - (group.size() - 1) / 2.0))
			pose(ids[group[i]], "Idle", 0.2)
		var tag := "ouro_%s" % String(group[group.size() - 1]).to_lower().replace(" ", "_")
		for shot_number in 6:
			aim(spot, 1.5, 3.4)
			await shot("%s_perto_%d" % [tag, shot_number])
			for f in 24:
				await process_frame
		aim(spot, 1.0, 0.0)
		await shot("%s_tela" % tag)
		for clip_time in [["Walk", 0.4], ["Attack", 2.05], ["Death", 1.2]]:
			for i in group.size():
				var a := anim_of(ids[group[i]])
				if a != null and a.has_animation(clip_time[0]):
					pose(ids[group[i]], clip_time[0], min(clip_time[1], a.get_animation(clip_time[0]).length - 0.01))
			aim(spot, 1.5, 3.4)
			await shot("%s_%s" % [tag, String(clip_time[0]).to_lower()])
		for i in group.size():
			node_of(ids[group[i]]).visible = false
		number += 1

# ---------------------------------------------------------------- vivo (o jogo rodando)

func _vivo(which: Array) -> void:
	var spider := first_id("Spider")
	var spot := node_of(spider).global_position
	spot.y = 0
	var side := across()
	var subjects := [["aranha", spider, true], ["dragao", first_id("Budge Dragon"), false], ["dourado", first_id("Golden Budge Dragon"), false]]
	var keep := []
	for s in subjects:
		keep.append(s[1])
	place_hero(spot)
	for s in subjects:
		place(s[1], spot + side * 60.0 + Vector3(0, 0, 8.0 * keep.find(s[1])))   # longe, esperando a vez
	sleep_near(spot, 40.0, keep)
	for f in 240:
		await process_frame
	for s in subjects:
		if which.is_empty() or which.has(s[0]):
			await _vivo_one(s[0], s[1], s[2], spot, side)

func _vivo_one(tag: String, id: int, is_spider: bool, spot: Vector3, side: Vector3) -> void:
	say("---- vivo: %s (id %d)" % [tag, id])
	helper.HealHero(game)
	place_hero(spot)
	helper.Wake(game, id)
	# entra pela esquerda da tela, dentro do que o monstro enxerga (a ficha de cada um: Budge Dragon 4, Spider 5, dourado 7)
	var start := spot - side * (4.2 if tag == "dragao" else 5.6)
	if is_spider:
		start = spot - side * 6.4           # a aranha começa fora do alcance, à vista: primeiro passeia (o andar devagar)
	place(id, start)
	var n := node_of(id)
	var a := anim_of(id)
	var body: Node3D = n.get_node("Visual/Body")
	var sk: Skeleton3D = n.find_child("Skeleton3D", true, false)
	var feet := feet_of(id) if is_spider else []
	var csv := FileAccess.open("%s/vivo_%s.csv" % [out_dir, tag], FileAccess.WRITE)
	var head := "quadro;tempo;clipe;posicao_no_clipe;velocidade_do_clipe;x;z;altura_do_corpo;busy;follow_speed;transparencia;visivel;giro"
	for foot in feet:
		head += ";%s_x;%s_y;%s_z" % [foot[0], foot[0], foot[0]]
	csv.store_line(head)
	for f in 40:
		await process_frame
	var frame := 0
	var attacks := 0
	var last_clip := ""
	var last_pos := 0.0
	var attack_frames := {}      # quadros depois do começo do golpe em que sai foto
	var phase := "passeio" if is_spider else "chegada"
	var phase_start := 0
	var killed_at := -1
	var last_walk_photo := -100
	var photo := 0
	var mesh: GeometryInstance3D = n.find_children("*", "GeometryInstance3D", true, false)[0]
	while frame < 2400:
		await process_frame
		frame += 1
		var clip := a.current_animation
		var pos := a.current_animation_position
		var info: Dictionary = helper.Info(game, id)
		var line := "%d;%.4f;%s;%.4f;%.3f;%.4f;%.4f;%.4f;%.3f;%.3f;%.3f;%s;%.2f" % [frame, frame / 60.0, clip, pos, a.speed_scale, n.global_position.x, n.global_position.z,
			body.position.y, info["busy"], info["follow_speed"], mesh.transparency, str(n.visible), rad_to_deg(n.rotation.y)]
		for foot in feet:
			var p := foot_world(sk, foot)
			line += ";%.4f;%.4f;%.4f" % [p.x, p.y, p.z]
		csv.store_line(line)
		var take := ""
		var started_attack := clip == "Attack" and (last_clip != "Attack" or pos < last_pos - 0.2)
		if started_attack:
			attacks += 1
			say("  quadro %d: golpe %d começou (o jogo marca o acerto %.3f s depois)" % [frame, attacks, info["strike_at"]])
			if attacks == 2:
				for k in [1, 5, 9, 14, 20, 22, 26, 32, 40, 52]:
					attack_frames[frame + k] = k
		last_clip = clip
		last_pos = pos
		match phase:
			"passeio":
				# a aranha passeia sozinha por 14 s; depois o herói chega perto e ela vem
				# o herói acompanha de longe (6,4 m: a aranha enxerga a 6 m), só pra câmera do jogo mostrar o passeio
				place_hero(n.global_position + side * 6.4)
				if clip == "Walk" and frame - last_walk_photo >= 8 and photo < 10 and frame - phase_start > 120:
					take = "passeio"
					last_walk_photo = frame
				if info["chasing"]:
					phase = "chegada"
					phase_start = frame
					say("  quadro %d: a aranha viu o herói sozinha" % frame)
				elif frame - phase_start > 840:
					var here := n.global_position
					place_hero(Vector3(here.x, 0, here.z) + side * 5.6)
					phase = "chegada"
					phase_start = frame
					say("  quadro %d: herói posto a 5,6 m" % frame)
			"chegada":
				if clip == "Walk" and (frame - phase_start) % 9 == 4 and frame - phase_start < 110:
					take = "persegue"
				if attack_frames.has(frame):
					take = "golpe_%02d" % attack_frames[frame]
				if attacks >= 3 and clip == "Attack" and pos > 0.9 or frame - phase_start > 900:
					helper.Kill(game, id)
					killed_at = frame
					phase = "morte"
					phase_start = frame
					say("  quadro %d: derrubado" % frame)
			"morte":
				var k := frame - phase_start
				if [2, 8, 14, 20, 26, 36, 46, 60, 78, 90, 100, 108].has(k):
					take = "morte_%03d" % k
				if k > 130:
					frame = 99999
		if take != "":
			await RenderingServer.frame_post_draw
			var c := camera.unproject_position(n.global_position + Vector3(0, 0.8 + body.position.y, 0))
			var h := camera.unproject_position(player.global_position + Vector3(0, 0.9, 0))
			var file := "vivo_%s_%03d_%s" % [tag, photo, take]
			root.get_texture().get_image().save_jpg("%s/%s.jpg" % [out_dir, file], 0.92)
			say("  foto %s quadro=%d clipe=%s pos=%.3f vel=%.2f monstro_na_tela=(%.0f,%.0f) heroi_na_tela=(%.0f,%.0f) altura=%.2f transp=%.2f" % [
				file, frame, clip, pos, a.speed_scale, c.x, c.y, h.x, h.y, body.position.y, mesh.transparency])
			photo += 1
	csv.close()
	helper.Sleep(game, id)
	for f in 30:
		await process_frame
