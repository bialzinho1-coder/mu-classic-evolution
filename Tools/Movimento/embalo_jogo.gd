extends SceneTree
## DEC-182: filma e mede, DENTRO do jogo, o herói começando andando e embalando na corrida fora da cidade.
## Cada tomada grava um quadro sim, um não (30 por segundo) e uma linha por quadro no CSV: clipe, ponto do clipe,
## velocidade, lugar (cidade ou campo), corpo e pontas dos pés no mundo.
## Precisa dos ajudantes de teste AjudanteHeroi.cs (Tools/Blender/heroi) e AjudanteEmbalo.cs (Tools/Movimento) em
## Client/Scripts (só na cópia de teste, nunca no projeto).
## Tomadas: arrancada, clique_perto, para_e_volta, clique_seguido, golpe, entra_na_cidade, parede (um muro posto no
## caminho, que a malha de navegação não conhece: o caso da #133), outro_jogador e outro_ja_correndo (um outro jogador de
## mentira que recebe a posição do herói a cada 0,25 s, como viria do servidor), morte (só no texto: o embalo zera),
## passarela (2026-12-10: o herói com a Armadura 1 vestida anda DENTRO da cidade num quadrado, dois ciclos de andar por
## lado, câmera mais perto: visto de lado, de frente, do outro lado e de costas; para mostrar o andar ao Diretor).
## Uso (da cópia de teste, com timeout):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este> -- <pasta de saída> [tomadas separadas por vírgula]
const HELPER := "res://Scripts/AjudanteHeroi.cs"
const HELPER2 := "res://Scripts/AjudanteEmbalo.cs"
var helper: Node
var helper2: Node
var csv_shadow: FileAccess
var each_frame := Callable()  # roda a cada quadro da tomada, antes de gravar (ordens que dependem do que aconteceu)
var shadow_from := -1         # quadro em que o outro jogador de mentira começa a receber posição (-1 = sem ele)
var game: Node
var player: Node3D
var camera: Camera3D
var sk: Skeleton3D
var toe_l := -1
var toe_r := -1
var csv: FileAccess
var out_dir := ""
var last_clip := ""

func _initialize() -> void:
	_run.call_deferred()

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

func bw(i: int) -> Vector3:
	return sk.global_transform * sk.get_bone_global_pose(i).origin

func wait_f(frames: int) -> void:
	for i in frames:
		await process_frame

func put(at: Vector3) -> void:
	helper.Stop(game)
	player.global_position = Vector3(at.x, 0.1, at.z)

func record(take: String, f: int) -> void:
	var info: Dictionary = helper.Info(game)
	var l := bw(toe_l)
	var r := bw(toe_r)
	var p := player.global_position
	csv.store_line("%s;%d;%s;%.4f;%.3f;%s;%.3f;%.3f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f;%.4f" % [take, f, info["clip"], info["pos"], info["scale"],
		"cidade" if info["in_town"] else "campo", info["walk_speed"], info["velocity"], p.x, p.z, l.x, l.y, l.z, r.x, r.y, r.z])
	if String(info["clip"]) != last_clip:
		print("   %s quadro %d (%.2f s): clipe %s, velocidade pedida %.2f, %s" % [take, f, f / 60.0, info["clip"], info["walk_speed"], "cidade" if info["in_town"] else "campo"])
		last_clip = String(info["clip"])

## Filma `frames` quadros; `events` = {quadro: função} roda a ordem daquele quadro antes de gravá-lo.
func film(take: String, frames: int, events: Dictionary) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, take])
	last_clip = ""
	var n := 0
	for f in frames:
		if events.has(f):
			(events[f] as Callable).call()
		if each_frame.is_valid():
			each_frame.call(f)
		if shadow_from >= 0 and f >= shadow_from and (f - shadow_from) % 15 == 0:
			helper2.Shadow(game, player.global_position - toward_camera() * 2.5)
		await process_frame
		record(take, f)
		if shadow_from >= 0:
			var sh: Dictionary = helper2.ShadowInfo(game)
			if not sh.is_empty():
				var at: Vector3 = sh["at"]
				csv_shadow.store_line("%s;%d;%s;%.3f;%.4f;%.4f" % [take, f, sh["clip"], sh["scale"], at.x, at.z])
		if f % 30 == 0:
			helper.HealHero(game)
		if f % 2 == 0:
			await RenderingServer.frame_post_draw
			root.get_texture().get_image().save_jpg("%s/%s/%04d.jpg" % [out_dir, take, n], 0.9)
			n += 1

## Passarela: um quadrado dentro da cidade perto da praça, lados no rumo da câmera e de través. Cada lado tem dois ciclos
## de andar (2 x 0,733 s x 2,2 m/s = 3,2 m) mais a saída do parado e a curva: 4,5 m. Procura, a partir da praça, um
## quadrado com os quatro cantos na cidade; veste a Armadura 1 e põe a câmera mais perto em todo quadro (o jogo reveste o
## herói e a roda do mouse da janela de teste mexe no zoom); a cada canto, manda para o próximo.
const PASSARELA_LADO := 4.5
const PASSARELA_ZOOM := 0.55
func passarela(home: Vector3) -> void:
	var a := across()
	var c := toward_camera()
	var start := Vector3.INF
	for k: float in [3.0, 6.0, 0.0, 9.0, -3.0]:
		for sx: float in [-1.0, 1.0]:
			var base: Vector3 = home + c * k - a * (PASSARELA_LADO * 0.5 * sx)
			var corners: Array[Vector3] = [base, base + a * PASSARELA_LADO * sx, base + a * PASSARELA_LADO * sx + c * PASSARELA_LADO, base + c * PASSARELA_LADO]
			var ok := true
			for q: Vector3 in corners:
				put(q)
				await wait_f(3)
				if not helper.Info(game)["in_town"]:
					ok = false
					break
			if ok:
				start = base
				a = a * sx
				break
		if start != Vector3.INF:
			break
	if start == Vector3.INF:
		print("passarela: nenhum quadrado de %.1f m inteiro na cidade perto da praca: nao filmada" % PASSARELA_LADO)
		return
	# de lado (de través), de frente (vindo para a câmera), do outro lado, de costas (indo embora)
	var path := [start + a * PASSARELA_LADO, start + a * PASSARELA_LADO + c * PASSARELA_LADO, start + c * PASSARELA_LADO, start]
	put(start)
	helper.Wear(game, 1, true)
	helper.Zoom(game, PASSARELA_ZOOM)
	await wait_f(90)
	var state := {"leg": -1, "since": 0}
	each_frame = func(f: int):
		helper.Wear(game, 1, true)
		helper.Zoom(game, PASSARELA_ZOOM)
		state["since"] = int(state["since"]) + 1
		var leg: int = state["leg"]
		var next := leg < 0 and f >= 10
		if leg >= 0 and leg < path.size() and not helper.Walking(game) and int(state["since"]) > 20:
			var at: Vector3 = path[leg]
			var miss := Vector2(player.global_position.x - at.x, player.global_position.z - at.z).length()
			print("   passarela: canto %d no quadro %d, a %.2f m do alvo%s" % [leg + 1, f, miss, "" if miss < 0.5 else "  <-- NAO CHEGOU (obstaculo?)"])
			next = true
		if next and leg + 1 < path.size():
			state["leg"] = leg + 1
			state["since"] = 0
			helper.WalkTo(game, path[leg + 1])
	await film("passarela", 780, {})
	each_frame = Callable()
	helper.Wear(game, -1, true)
	helper.Zoom(game, 1.0)
	await wait_f(30)

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	out_dir = String(args[0])
	var only: PackedStringArray = String(args[1]).split(",") if args.size() > 1 else PackedStringArray()
	DirAccess.make_dir_recursive_absolute(out_dir)
	helper = load(HELPER).new()
	root.add_child(helper)
	helper2 = load(HELPER2).new()
	root.add_child(helper2)
	helper.SetMap(1)
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	await wait_f(420)
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	var hero: Node3D = game.get_node("Player/Model/Hero")
	sk = hero.find_child("Skeleton3D", true, false)
	toe_l = bone("LeftToeBase")
	toe_r = bone("RightToeBase")
	csv = FileAccess.open("%s/quadros.csv" % out_dir, FileAccess.WRITE)
	csv.store_line("tomada;quadro;clipe;posicao;escala;lugar;velocidade_pedida;velocidade_corpo;x;z;pe_e_x;pe_e_y;pe_e_z;pe_d_x;pe_d_y;pe_d_z")
	csv_shadow = FileAccess.open("%s/sombra.csv" % out_dir, FileAccess.WRITE)
	csv_shadow.store_line("tomada;quadro;clipe;escala;x;z")
	var home := player.global_position
	var side := across()

	# um trecho de campo livre: perto de um monstro fora da cidade, com os vizinhos adormecidos e ele posto de lado
	var target := -1
	var spot := Vector3.ZERO
	for m in helper.List(game):
		if not m["alive"] or m["dormant"]:
			continue
		var at: Vector3 = m["at"]
		put(Vector3(at.x - side.x * 8.0, 0.1, at.z - side.z * 8.0))
		await wait_f(6)
		if not helper.Info(game)["in_town"]:
			target = int(m["id"])
			spot = Vector3(at.x, 0, at.z)
			break
	if target < 0:
		print("sem monstro fora da cidade: nada filmado")
		quit(1)
		return
	for m in helper.List(game):
		if int(m["id"]) != target and m["alive"] and (m["at"] as Vector3).distance_to(spot) < 45.0:
			helper.Sleep(game, int(m["id"]))
	helper.Place(game, target, helper.ToLogical(spot + side * 40.0))
	var lane := toward_camera() * 7.0
	var from := spot + lane - side * 9.0
	var far := spot + lane + side * 9.0

	if only.is_empty() or "passarela" in only:
		await passarela(home)

	if only.is_empty() or "arrancada" in only:
		put(from)
		await wait_f(60)
		await film("arrancada", 170, {10: func(): helper.WalkTo(game, far)})

	if only.is_empty() or "clique_perto" in only:
		put(from)
		await wait_f(60)
		await film("clique_perto", 100, {10: func(): helper.WalkTo(game, from + side * 1.6)})

	if only.is_empty() or "para_e_volta" in only:
		put(from)
		await wait_f(60)
		await film("para_e_volta", 260, {
			10: func(): helper.WalkTo(game, far),
			110: func(): helper.Stop(game),
			140: func(): helper.WalkTo(game, far),
		})

	if only.is_empty() or "clique_seguido" in only:
		put(from)
		await wait_f(60)
		await film("clique_seguido", 200, {
			10: func(): helper.WalkTo(game, far),
			95: func(): helper.WalkTo(game, from + side * 9.0 - toward_camera() * 9.0),
		})

	if only.is_empty() or "golpe" in only:
		# corre até um monstro, bate, e sai andando de novo
		put(from)
		helper.Place(game, target, helper.ToLogical(from + side * 9.0))
		await wait_f(60)
		await film("golpe", 330, {
			10: func(): helper.Attack(game, target),
			230: func(): helper.WalkTo(game, from),
		})
		helper.Place(game, target, helper.ToLogical(spot + side * 40.0))
		helper.Sleep(game, target)

	if only.is_empty() or "parede" in only:
		# um muro atravessado no caminho, 5 m à frente: o herói chega correndo, trava, larga a ordem (#133) e recebe
		# outro clique logo em seguida, ao longo do muro. Tem de sair andando.
		put(from)
		var wall := StaticBody3D.new()
		wall.collision_layer = (player as CollisionObject3D).collision_mask
		wall.collision_mask = 0
		var shape := CollisionShape3D.new()
		var box := BoxShape3D.new()
		box.size = Vector3(0.5, 3.0, 10.0)
		shape.shape = box
		wall.add_child(shape)
		var seen := MeshInstance3D.new()
		var mesh := BoxMesh.new()
		mesh.size = box.size
		seen.mesh = mesh
		wall.add_child(seen)
		game.add_child(wall)
		var wall_at := from + side * 5.0
		wall.global_transform = Transform3D(Basis(side, Vector3.UP, side.cross(Vector3.UP)), Vector3(wall_at.x, 1.5, wall_at.z))
		await wait_f(60)
		var state := {"ordered": false, "dropped": -1}
		each_frame = func(f: int):
			if f == 10:
				helper.WalkTo(game, far)
				state["ordered"] = true
			elif state["ordered"] and state["dropped"] < 0 and not helper.Walking(game):
				state["dropped"] = f
				print("   parede: ordem largada no quadro %d, embalo %s" % [f, helper2.Embalo(game)])
			elif state["dropped"] >= 0 and f == state["dropped"] + 2:
				helper.WalkTo(game, player.global_position + toward_camera() * 7.0)
				print("   parede: clique novo no quadro %d, embalo %s" % [f, helper2.Embalo(game)])
		await film("parede", 260, {})
		each_frame = Callable()
		wall.queue_free()
		await wait_f(3)

	if only.is_empty() or "outro_jogador" in only:
		# o outro jogador sai do parado junto com o herói
		put(from)
		await wait_f(60)
		shadow_from = 0
		await film("outro_jogador", 200, {10: func(): helper.WalkTo(game, far)})
		shadow_from = -1
		helper2.ClearShadow(game)
		await wait_f(40)

	if only.is_empty() or "outro_ja_correndo" in only:
		# o outro jogador entra na tela com o herói já correndo
		put(from)
		await wait_f(60)
		shadow_from = 90
		await film("outro_ja_correndo", 200, {10: func(): helper.WalkTo(game, far)})
		shadow_from = -1
		helper2.ClearShadow(game)
		await wait_f(40)

	if only.is_empty() or "entra_na_cidade" in only:
		# acha a borda da cidade na linha entre a praça e o campo e corre de fora para dentro
		var d := (spot - home)
		d.y = 0
		var total := d.length()
		d = d.normalized()
		var border := -1.0
		var k := 2.0
		while k < total:
			put(home + d * k)
			await wait_f(3)
			if not helper.Info(game)["in_town"]:
				border = k
				break
			k += 1.0
		if border < 0:
			print("borda da cidade nao encontrada nessa linha: entra_na_cidade nao filmada")
		else:
			print("borda da cidade a %.0f m da praca" % border)
			put(home + d * (border + 11.0))
			await wait_f(60)
			await film("entra_na_cidade", 330, {10: func(): helper.WalkTo(game, home + d * (border - 7.0))})
			# a mesma entrada saindo de mais longe: o herói cruza a borda em outro ponto do passo da corrida
			for extra in [0.8, 1.6, 2.4]:
				if only.is_empty() or "entra_na_cidade_fases" in only:
					put(home + d * (border + 11.0 + extra))
					await wait_f(60)
					await film("entra_na_cidade_%d" % int(extra * 10), 280, {10: func(): helper.WalkTo(game, home + d * (border - 4.0))})

	if only.is_empty() or "morte" in only:
		# morre correndo: o embalo zera na hora (não é filmado; vale a linha abaixo)
		put(from)
		await wait_f(60)
		helper.WalkTo(game, far)
		await wait_f(90)
		print("   morte: antes, embalo %s" % [helper2.Embalo(game)])
		helper.Kill(game)
		await wait_f(2)
		print("   morte: dois quadros depois, embalo %s" % [helper2.Embalo(game)])

	csv = null
	csv_shadow = null
	print("fim")
	quit(0)
