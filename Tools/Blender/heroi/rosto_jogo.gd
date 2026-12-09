extends SceneTree
## 2026-12-08: fotografa e filma o ROSTO do herói DENTRO do jogo (Game.tscn offline, com o C# do cliente), pela
## câmera do jogo e por uma câmera bem de perto, para comparar modelos e ajustes de sombra.
## Precisa do ajudante de teste (AjudanteHeroi.cs) na cópia de teste, compilado. Nunca rodar no jogo aberto do Diretor.
## Uso (sempre com timeout, a partir da cópia de teste):
##   godot --path Client --resolution 1920x1080 --script <este arquivo> -- <pasta de saída> <pedido.json>
## pedido.json:
##   {"variantes": [{"nome": "antes", "glb": "res://Assets/Models/hero_knight.glb", "modo": 0},
##                  {"nome": "depois", "glb": "C:/tmp/.../novo.glb", "modo": 0, "sombra_rosto": false},
##                  {"nome": "tripo", "estatico": "C:/tmp/.../tripo.glb", "subir": 0.5, "modo": 1}],
##    "qualidades": [0, 1, 2], "vistas": ["frente", "tres_quartos", "perfil"], "zooms": [0.3], "perto": true,
##    "filmes": [...]}
## Cada variante pode trazer (senão vale o do pedido): "qualidades", "vistas", "zooms" (1,0 = distância padrão do jogo;
## 0,3 = o mais perto), "perto"; e o ajuste: "sombra_cabeca": false (a cabeça não joga sombra), "sombra_rosto": false
## (o material do rosto não recebe sombra), "elmo": degrau só do elmo, "set": degrau do set inteiro, "parede": true (uma
## placa que só faz sombra, entre o sol e o herói, como a sombra de uma parede ou árvore); "filtro_sombra": 0 Hard,
## 1 SoftVeryLow, 2 SoftLow (por cima do nível gráfico) e "taa": true (teste de alternativas ao pontilhado).
## modo: 0 = textura como o GltfDocument entrega (o jogo lendo o .glb direto do arquivo, o caso de hoje), 1 = mipmaps +
## S3TC como a importação do editor, 2 = sem mipmaps, 3 = cena importada pelo editor (res://), 4 = só mipmaps (sem
## comprimir: o que a correção proposta no Game.ReadModelFile faria).
## Filme: {"rotulo": "...", "variante": "depois", "qualidade": 1, "zoom": 0.3, "perto": true, + os ajustes acima,
##   "passos": [["Idle", 30], ["AndarNoLugar", 30], ["Andar", 120], ["Golpe", 60]]}: Andar = andar longe (o jogo
##   passa a correr sozinho; o nome do quadro diz o clipe); AndarNoLugar = o clipe Walk parado no lugar; "perto" filma ao
##   mesmo tempo uma câmera 0,75 m à frente do rosto numa segunda tela. Todo quadro é gravado.
##   No começo do filme sai uma foto larga do herói inteiro com a sombra dele no chão (..._chao.png).
## Saída: <pasta>/<variante>_<qualidade>_z<zoom>_<vista>_jogo.png, ..._perto.png, filme_<rotulo>/ e relato.txt.

const HELPER := "res://Scripts/AjudanteHeroi.cs"
const VIEW_YAW := {"frente": 0.0, "tres_quartos": 40.0, "perfil": 85.0}
const QNAME := ["baixo", "medio", "alto", "ultra"]

var out_dir := ""
var helper: Node
var game: Node
var player: Node3D
var model: Node3D
var camera: Camera3D
var close_cam: Camera3D
var sub: SubViewport
var sub_cam: Camera3D
var sk: Skeleton3D
var head := -1
var anim: AnimationPlayer
var log_lines: PackedStringArray = []
var yaw_lock := INF
var zoom := 0.3
var follow_close := false
var near_monster := -1
var tag_walk: Label3D = null
var tag_side := Vector3.ZERO

func _initialize() -> void:
	_run.call_deferred()

func say(text: String) -> void:
	print(text)
	log_lines.append(text)

func wait(frames: int) -> void:
	for f in frames:
		helper.Zoom(game, zoom)
		if yaw_lock != INF:
			model.rotation = Vector3(0, yaw_lock, 0)
		await process_frame

func _pre_draw() -> void:
	# a câmera de perto acompanha o rosto já na pose deste quadro (com o jogo lento, um quadro de atraso tirava o
	# herói correndo da imagem)
	if follow_close:
		place_close(sub_cam)
	if tag_walk != null:
		tag_walk.global_position = player.global_position + tag_side * 2.5 + Vector3.UP * 2.2

func face_world() -> Vector3:
	# o rosto (entre os olhos e o nariz): 9 cm acima do osso da cabeça e 7 cm à frente do herói
	var t := sk.global_transform * sk.get_bone_global_pose(head)
	var fwd := Vector3(sin(model.rotation.y), 0, cos(model.rotation.y))
	return t.origin + Vector3.UP * 0.09 + fwd * 0.07

func place_close(cam: Camera3D) -> void:
	# 0,75 m na frente do rosto, na direção da câmera do jogo, na altura dos olhos
	var face := face_world()
	var cy := toward_camera_yaw()
	cam.global_position = face + Vector3(sin(cy), 0, cos(cy)) * 0.75
	cam.look_at(face)
	cam.force_update_transform()

func head_pitch() -> float:
	var fwd := Vector3(sin(model.rotation.y), 0, cos(model.rotation.y))
	var now := sk.global_transform.basis * sk.get_bone_global_pose(head).basis
	var rest := sk.global_transform.basis * sk.get_bone_global_rest(head).basis
	var best := 0
	for k in 3:
		if absf(rest[k].normalized().dot(fwd)) > absf(rest[best].normalized().dot(fwd)):
			best = k
	var sgn := signf(rest[best].dot(fwd))
	var a_now := rad_to_deg(asin(clampf(-(now[best].normalized() * sgn).y, -1.0, 1.0)))
	var a_rest := rad_to_deg(asin(clampf(-(rest[best].normalized() * sgn).y, -1.0, 1.0)))
	return a_now - a_rest

func toward_camera_yaw() -> float:
	var d := camera.global_position - player.global_position
	return atan2(d.x, d.z)

func crop_of(img: Image, cam: Camera3D, at: Vector3, crop: Vector2i) -> Image:
	var c := cam.unproject_position(at)
	var x := clampi(int(c.x) - crop.x / 2, 0, img.get_width() - crop.x)
	var y := clampi(int(c.y) - crop.y / 2, 0, img.get_height() - crop.y)
	return img.get_region(Rect2i(x, y, crop.x, crop.y))

func grab(path: String, cam: Camera3D, at: Vector3, crop: Vector2i) -> void:
	await RenderingServer.frame_post_draw
	crop_of(root.get_texture().get_image(), cam, at, crop).save_png(path)

func dress(v: Dictionary) -> void:
	if v.has("set"):
		helper.Wear(game, int(v["set"]), false)
	elif v.has("elmo"):
		helper.WearHelm(game, int(v["elmo"]), false)
	else:
		helper.Wear(game, -1, false)
	helper.HeadCastsShadow(game, bool(v.get("sombra_cabeca", true)))
	var n: int = helper.FaceReceivesShadow(game, bool(v.get("sombra_rosto", true)))
	helper.ShadeHero(game, bool(v.get("parede", false)), 3.0)
	say("   ajuste: set %s elmo %s | cabeça joga sombra %s | rosto recebe sombra %s (%d materiais) | parede %s" % [
		str(v.get("set", "-")), str(v.get("elmo", "-")), str(v.get("sombra_cabeca", true)), str(v.get("sombra_rosto", true)), n,
		str(v.get("parede", false))])

func load_variant(v: Dictionary) -> void:
	var name: String = v["nome"]
	if v.has("estatico"):
		helper.SwapBody(game, "", 0)
		var ok: bool = helper.ShowStatic(game, v["estatico"], float(v.get("subir", 0.5)), int(v.get("modo", 1)))
		say("%s: modelo parado %s (%s)" % [name, v["estatico"], "ok" if ok else "ERRO"])
	else:
		helper.ShowStatic(game, "", 0.0, 0)
		var info: String = helper.SwapBody(game, String(v.get("glb", "")), int(v.get("modo", 0)))
		say("%s: %s modo %d -> %s" % [name, v.get("glb", "(o do jogo)"), int(v.get("modo", 0)), info])

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	if args.size() < 2:
		print("uso: -- <pasta de saída> <pedido.json>")
		quit(1)
		return
	out_dir = args[0]
	DirAccess.make_dir_recursive_absolute(out_dir)
	var req: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(args[1]))
	helper = load(HELPER).new()
	root.add_child(helper)
	helper.SetMap(1)
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	# sem vsync: o limite de 60 Hz não esconde a diferença de custo entre os ajustes
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	await wait(200)
	player = game.get_node("Player")
	model = game.get_node("Player/Model")
	camera = game.get_node("Camera3D")
	var hero: Node3D = game.get_node("Player/Model/Hero")
	sk = hero.find_child("Skeleton3D", true, false)
	anim = hero.find_child("AnimationPlayer", true, false)
	for i in sk.get_bone_count():
		if sk.get_bone_name(i).ends_with("Head"):
			head = i
			break
	close_cam = Camera3D.new()
	close_cam.fov = camera.fov
	game.add_child(close_cam)
	# segunda tela (mesmo mundo) para filmar de perto junto com a câmera do jogo
	sub = SubViewport.new()
	sub.size = Vector2i(1280, 1280)
	sub.render_target_update_mode = SubViewport.UPDATE_DISABLED
	sub.world_3d = root.find_world_3d()
	sub_cam = Camera3D.new()
	sub_cam.fov = camera.fov
	sub.add_child(sub_cam)
	game.add_child(sub)
	RenderingServer.frame_pre_draw.connect(_pre_draw)
	# campo aberto, ao sol, longe dos NPCs: perto do primeiro monstro acordado fora da cidade, com os monstros em volta
	# adormecidos e esse levado para longe
	var cb := camera.global_transform.basis
	var side := Vector3(cb.x.x, 0, cb.x.z).normalized()
	var spot := Vector3.INF
	for m in helper.List(game):
		if not m["alive"] or m["dormant"]:
			continue
		var at: Vector3 = m["at"]
		helper.Stop(game)
		player.global_position = Vector3(at.x, 0.1, at.z) - side * 8.0
		await wait(3)
		if not helper.Info(game)["in_town"]:
			spot = Vector3(at.x, 0, at.z) + side * float(req.get("lugar", [8, 0])[0])
			for o in helper.List(game):
				if o["alive"] and (o["at"] as Vector3).distance_to(spot) < 60.0:
					helper.Sleep(game, int(o["id"]))
					if near_monster < 0 and int(o["id"]) != int(m["id"]):
						near_monster = int(o["id"])
			helper.Place(game, int(m["id"]), helper.ToLogical(spot + side * 40.0))
			break
	if spot != Vector3.INF:
		helper.Stop(game)
		player.global_position = Vector3(spot.x, 0.1, spot.z)
		await wait(60)
		say("lugar: campo em %s" % str(player.global_position))
	else:
		say("lugar: nao achei campo, fica na cidade")
	say("heroi: %s | camera do jogo fov %.0f | ao abrir: %s" % [hero.scene_file_path, camera.fov, helper.BodyTextureInfo(game)])
	for path in req.get("custo_mipmaps", []):
		for k in 2:
			say("custo de ler %s direto (como ReadModelFile) e gerar os mipmaps, vez %d: %s" % [path, k + 1, helper.MipmapCost(path)])
	var cam_yaw := toward_camera_yaw()
	var home := player.global_position
	if req.has("custo"):
		await _cost(req, cam_yaw)
	for v in req.get("variantes", []):
		var name: String = v["nome"]
		load_variant(v)
		dress(v)
		for q in v.get("qualidades", req.get("qualidades", [2])):
			helper.SetQuality(game, int(q))
			helper.ShadowFilter(game, int(v.get("filtro_sombra", -1)), bool(v.get("taa", false)))
			for z in v.get("zooms", req.get("zooms", [0.3])):
				zoom = float(z)
				for view in v.get("vistas", req.get("vistas", ["frente", "tres_quartos", "perfil"])):
					await still(v, name, int(q), view, cam_yaw)
		anim.play("Idle")
	yaw_lock = INF
	zoom = 0.3
	for f in req.get("filmes", []):
		helper.Stop(game)
		player.global_position = home
		await wait(10)
		await _film(f, req)
	_end(0)

func _cost(req: Dictionary, cam_yaw: float) -> void:
	# custo por quadro de cada ajuste: herói parado de frente, tempo de desenho do RenderingServer (CPU e GPU) e o
	# tempo real do quadro, sem vsync, média de 120 quadros depois de 40 de assentar
	for v in req.get("so_filme", req.get("variantes", [])):
		if v["nome"] == req.get("custo_variante", "depois"):
			load_variant(v)
	helper.Wear(game, -1, true)
	helper.MeasureRender(game, true)
	yaw_lock = cam_yaw
	anim.play("Idle")
	for c in req["custo"]:
		helper.SetQuality(game, int(c.get("qualidade", 2)))
		helper.ShadowFilter(game, int(c.get("filtro_sombra", -1)), bool(c.get("taa", false)))
		zoom = float(c.get("zoom", 1.0))
		await wait(40)
		var cpu := 0.0
		var gpu := 0.0
		var t0 := Time.get_ticks_usec()
		for k in 120:
			await wait(1)
			var r: Vector2 = helper.RenderTimes(game)
			cpu += r.x
			gpu += r.y
		var frame := (Time.get_ticks_usec() - t0) / 120000.0
		say("custo %s: %s z%.1f filtro %d taa %s -> render CPU %.2f ms, GPU %.2f ms, quadro inteiro %.2f ms (%.0f qps)" % [
			c.get("rotulo", ""), QNAME[int(c.get("qualidade", 2))], zoom, int(c.get("filtro_sombra", -1)), str(c.get("taa", false)),
			cpu / 120.0, gpu / 120.0, frame, 1000.0 / frame])
	helper.ShadowFilter(game, -1, false)
	helper.MeasureRender(game, false)
	yaw_lock = INF
	helper.Wear(game, -1, false)

func still(v: Dictionary, name: String, q: int, view: String, cam_yaw: float) -> void:
	yaw_lock = cam_yaw + deg_to_rad(VIEW_YAW[view])
	anim.play("Idle")
	anim.seek(0.0, true)
	anim.pause()
	camera.make_current()
	await wait(45)
	var base := "%s/%s_%s_z%s_%s" % [out_dir, name, QNAME[q], str(zoom).replace(".", ""), view]
	var face := face_world()
	if v.has("estatico"):
		face = player.global_position + Vector3.UP * 1.66
	if not v.has("estatico") and view == "frente":
		say("   %s %s z%.1f: cabeça olhando %.1f graus para baixo (Idle, quadro 0)" % [name, QNAME[q], zoom, head_pitch()])
	await grab(base + "_jogo.png", camera, face, Vector2i(360, 360))
	if zoom >= 0.99:
		# na distância padrão, o herói inteiro com a sombra no chão
		await grab(base + "_inteiro.png", camera, player.global_position + Vector3.UP * 0.5, Vector2i(700, 560))
	if v.get("perto", true) and zoom < 0.99:
		place_close(close_cam)
		close_cam.make_current()
		await wait(6)
		await grab(base + "_perto.png", close_cam, face, Vector2i(720, 720))
		camera.make_current()

func _film(f: Dictionary, req: Dictionary) -> void:
	for v in req.get("variantes", []) + req.get("so_filme", []):
		if v["nome"] == f["variante"]:
			load_variant(v)
	var setup := f.duplicate()
	dress(setup)
	helper.SetQuality(game, int(f.get("qualidade", 2)))
	helper.ShadowFilter(game, int(f.get("filtro_sombra", -1)), bool(f.get("taa", false)))
	zoom = float(f.get("zoom", 0.3))
	var label: String = f.get("rotulo", f["variante"])
	if f.get("arma", false):
		helper.Wear(game, -1, true)
	var dir_out := "%s/filme_%s" % [out_dir, label]
	DirAccess.make_dir_recursive_absolute(dir_out)
	var close: bool = f.get("perto", false)
	follow_close = close
	if close:
		sub.render_target_update_mode = SubViewport.UPDATE_ALWAYS
		place_close(sub_cam)
	var cam_dir := Vector3(sin(toward_camera_yaw()), 0, cos(toward_camera_yaw()))
	var side := cam_dir.cross(Vector3.UP).normalized()
	var home := player.global_position
	var tags: Array[Label3D] = []
	if f.get("monstro", false):
		# nomes sobre a cabeca com o Label3D do jogo (Billboard, 38, contorno 9): um anda junto do heroi (outro
		# jogador andando) e um fica parado no mundo (NPC); so no teste, para ver rastro e tremida com o TAA
		for k in 2:
			var t := Label3D.new()
			t.text = "Viajante" if k == 0 else "Guarda de Lorencia"
			t.billboard = BaseMaterial3D.BILLBOARD_ENABLED
			t.font_size = 38
			t.outline_size = 9
			game.add_child(t)
			tags.append(t)
		tag_side = side
		tag_walk = tags[0]
		tags[1].global_position = home + side * 4.0 + Vector3.UP * 2.2
	model.rotation = Vector3(0, toward_camera_yaw() + deg_to_rad(30), 0)
	anim.play("Idle")
	await wait(40)
	# o herói inteiro e a sombra dele no chão, pela câmera do jogo
	await grab("%s/0000_chao.png" % dir_out, camera, player.global_position + Vector3.UP * 0.6, Vector2i(820, 640))
	var n := 1
	var clips := {}
	for step in f.get("passos", [["Idle", 30], ["Andar", 120], ["Golpe", 60]]):
		var what: String = step[0]
		if what == "Andar":
			# longe, de lado e na direção da câmera: o rosto fica à vista; o jogo passa de andar a correr sozinho
			helper.WalkTo(game, home + cam_dir * 8.0 + side * 40.0)
		elif what == "AndarNoLugar":
			# o clipe Walk no lugar (a cabeça mexe como andando): fora da cidade o jogo já sai correndo
			helper.Stop(game)
			model.rotation = Vector3(0, toward_camera_yaw() + deg_to_rad(30), 0)
			anim.play("Walk")
		elif what == "Slash" or what == "Cyclone":
			helper.Stop(game)
			await wait(20)
			model.rotation = Vector3(0, toward_camera_yaw() + deg_to_rad(60), 0)
			helper.SkillVfx(game, what)
		elif what == "Golpe":
			helper.Stop(game)
			await wait(20)
			model.rotation = Vector3(0, toward_camera_yaw() + deg_to_rad(30), 0)
			helper.PlayAction(game, "SkillSlash", 1.0)
		for k in int(step[1]):
			await wait(1)
			if true:
				await RenderingServer.frame_post_draw
				var clip: String = anim.current_animation
				clips[clip] = int(clips.get(clip, 0)) + 1
				var face := face_world()
				crop_of(root.get_texture().get_image(), camera, face, Vector2i(360, 360)).save_png(
					"%s/%04d_%s_jogo.png" % [dir_out, n, clip])
				if f.get("largo", false):
					var shot := root.get_texture().get_image()
					crop_of(shot, camera, player.global_position + Vector3.UP * 0.8, Vector2i(900, 640)).save_png(
						"%s/%04d_%s_tela.png" % [dir_out, n, clip])
				if close:
					var simg := sub.get_texture().get_image()
					simg.resize(640, 640)
					simg.save_png("%s/%04d_%s_perto.png" % [dir_out, n, clip])
				n += 1
		helper.Stop(game)
	follow_close = false
	sub.render_target_update_mode = SubViewport.UPDATE_DISABLED
	tag_walk = null
	for t in tags:
		t.queue_free()
	say("filme %s: %d quadros em %s; clipes %s" % [label, n, dir_out, str(clips)])

func _end(code: int) -> void:
	var fl := FileAccess.open("%s/relato.txt" % out_dir, FileAccess.WRITE)
	fl.store_string("\n".join(log_lines) + "\n")
	fl.close()
	print("FIM")
	quit(code)
