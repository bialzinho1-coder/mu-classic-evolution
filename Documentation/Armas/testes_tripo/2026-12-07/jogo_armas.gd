extends SceneTree
## Teste de conceito de arma (#169): mostra espadas soltas (.glb) na mão do herói DENTRO do jogo (Game.tscn, offline),
## pela câmera do jogo. Precisa do ajudante de teste (Tools/Blender/heroi/AjudanteHeroi.cs, com SwapSword) compilado
## na CÓPIA DE TESTE (C:\tmp\mu167). Nunca rodar no jogo aberto do Diretor.
## Uso (com timeout, a partir da cópia de teste):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este arquivo> -- <pasta de saída> nome=caminho.glb [nome=caminho.glb ...]
## Saída por espada (e pela "original"): fotos <nome>_1_tela.jpg, _2_parado.jpg, _3_perto.jpg e as tomadas
## <nome>_andando/, <nome>_golpe/, <nome>_golpe_perto/ (quadros a 30 por segundo).

const HELPER := "res://Scripts/AjudanteHeroi.cs"

var out_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var zoom := 1.0
var log_lines: PackedStringArray = []

func _initialize() -> void:
	_run.call_deferred()

func say(text: String) -> void:
	print(text)
	log_lines.append(text)

func across() -> Vector3:
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func tick() -> void:
	helper.Zoom(game, zoom)
	helper.Wear(game, 1, true)
	await process_frame

func wait(frames: int) -> void:
	for f in frames:
		await tick()

func grab(path: String, crop: Vector2i, height := 0.9) -> void:
	await RenderingServer.frame_post_draw
	var img := root.get_texture().get_image()
	var c := camera.unproject_position(player.global_position + Vector3(0, height, 0))
	var x := clampi(int(c.x) - crop.x / 2, 0, img.get_width() - crop.x)
	var y := clampi(int(c.y) - crop.y / 2, 0, img.get_height() - crop.y)
	img.get_region(Rect2i(x, y, crop.x, crop.y)).save_jpg(path, 0.93)

func film(take: String, frames: int, crop: Vector2i) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, take])
	var n := 0
	for f in frames:
		await tick()
		if f % 30 == 0:
			helper.HealHero(game)
		if f % 2 == 0:
			await grab("%s/%s/%04d.jpg" % [out_dir, take, n], crop)
			n += 1

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	out_dir = args[0]
	DirAccess.make_dir_recursive_absolute(out_dir)
	var swords := [["original", ""]]
	for i in range(1, args.size()):
		var kv := String(args[i]).split("=", true, 1)
		if kv.size() == 2:
			swords.append([kv[0], kv[1]])
	helper = load(HELPER).new()
	root.add_child(helper)
	helper.SetMap(1)
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	for f in 240:
		helper.Zoom(game, zoom)
		await process_frame
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	var home := player.global_position
	var side := across()
	for s in swords:
		var nome: String = s[0]
		var ok: bool = helper.SwapSword(game, s[1])
		say("%s: troca = %s (%s)" % [nome, str(ok), s[1]])
		helper.Stop(game)
		player.global_position = Vector3(home.x, 0.1, home.z)
		zoom = 1.0
		await wait(100)
		await grab("%s/%s_1_tela.jpg" % [out_dir, nome], Vector2i(1600, 900))
		await grab("%s/%s_2_parado.jpg" % [out_dir, nome], Vector2i(520, 440))
		zoom = 0.3
		await wait(150)
		await grab("%s/%s_3_perto.jpg" % [out_dir, nome], Vector2i(900, 800), 1.1)
		helper.PlayAction(game, "Attack", 1.0)
		await film("%s_golpe_perto" % nome, 80, Vector2i(900, 800))
		zoom = 1.0
		await wait(150)
		helper.WalkTo(game, home + side * 7.0)
		await film("%s_andando" % nome, 150, Vector2i(640, 480))
		helper.Stop(game)
		await wait(40)
		helper.PlayAction(game, "Attack", 1.0)
		await film("%s_golpe" % nome, 80, Vector2i(640, 480))
		helper.WalkTo(game, home)
		await wait(260)
	var f := FileAccess.open("%s/relato.txt" % out_dir, FileAccess.WRITE)
	f.store_string("\n".join(log_lines) + "\n")
	f.close()
	print("FIM")
	quit(0)
