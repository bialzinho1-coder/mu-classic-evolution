extends SceneTree
## Escudos (#175): mostra cada escudo pronto (.glb) no antebraço esquerdo do herói DENTRO do jogo (Game.tscn, offline),
## pela câmera do jogo. É só teste: o jogo ainda não mostra escudo no herói; aqui o escudo é pendurado no osso por este
## script, sem mexer no código do cliente. Precisa do ajudante de teste (Tools/Blender/heroi/AjudanteHeroi.cs) compilado
## na CÓPIA DE TESTE (C:\tmp\mu167). Nunca rodar no jogo aberto do Diretor; sempre com MU_GRAFICOS_ARQUIVO num arquivo de teste.
## Uso (com timeout, a partir da cópia de teste):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este arquivo> -- <pasta de saída> nome=caminho.glb [...]
## O .glb vem no quadro do preparo: altura em +Y, largura em X, frente para +Z, origem no centro do verso, em metros.
## Onde fica: centro do verso a 55% do caminho do cotovelo ao punho, encostado por fora do antebraço (FOLGA), o alto do
## escudo para o cotovelo e a frente para fora do corpo. A conta é feita uma vez, com o herói parado, e fica presa ao osso.
## Saída por escudo: <nome>_1_parado.jpg, _2_perto_a.jpg, _3_perto_b.jpg (o herói virado para um lado e para o outro),
## _4_andando.jpg, _5_golpe.jpg; e relato.txt com as medidas.

const HELPER := "res://Scripts/AjudanteHeroi.cs"
const AO_LONGO := 0.55   # 0 = cotovelo, 1 = punho
const FOLGA := 0.055     # do eixo do antebraço até o verso do escudo, em metros

var out_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var sk: Skeleton3D
var zoom := 1.0
var log_lines: PackedStringArray = []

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

func at(b: int) -> Vector3:
	return sk.global_transform * sk.get_bone_global_pose(b).origin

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
		if f % 30 == 0:
			helper.HealHero(game)

func grab(path: String, crop: Vector2i, height := 0.9) -> void:
	await RenderingServer.frame_post_draw
	var img := root.get_texture().get_image()
	var c := camera.unproject_position(player.global_position + Vector3(0, height, 0))
	var x := clampi(int(c.x) - crop.x / 2, 0, img.get_width() - crop.x)
	var y := clampi(int(c.y) - crop.y / 2, 0, img.get_height() - crop.y)
	img.get_region(Rect2i(x, y, crop.x, crop.y)).save_jpg(path, 0.93)

## Carrega o .glb e devolve a cena com malhas de jogo (em modo de script o gerador pode devolver malha de importação).
func load_shield(path: String) -> Node3D:
	var doc := GLTFDocument.new()
	var st := GLTFState.new()
	if doc.append_from_file(path, st) != OK:
		return null
	var scene := doc.generate_scene(st) as Node3D
	if scene == null:
		return null
	for n in scene.find_children("*", "ImporterMeshInstance3D", true, false):
		var real := MeshInstance3D.new()
		real.mesh = n.mesh.get_mesh()
		real.transform = n.transform
		n.get_parent().add_child(real)
		n.queue_free()
	return scene

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	out_dir = args[0]
	DirAccess.make_dir_recursive_absolute(out_dir)
	var shields := []
	for i in range(1, args.size()):
		var kv := String(args[i]).split("=", true, 1)
		if kv.size() == 2:
			shields.append([kv[0], kv[1]])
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
	sk = player.find_children("*", "Skeleton3D", true, false)[0]
	var fore := bone("LeftForeArm")
	var hand := bone("LeftHand")
	var arm_l := bone("LeftArm")
	var arm_r := bone("RightArm")
	var head := bone("Head")
	say("ossos: antebraço %d, mão %d, braços %d e %d, cabeça %d" % [fore, hand, arm_l, arm_r, head])
	var home := player.global_position
	var side := across()
	helper.Stop(game)
	await wait(120)
	# o lugar do escudo, medido com o herói parado
	var e := at(fore)
	var h := at(hand)
	var axis := (e - h).normalized()
	var left := (at(arm_l) - at(arm_r)).normalized()
	var out := (left - axis * left.dot(axis)).normalized()
	var world := Transform3D(Basis(axis.cross(out), axis, out), e.lerp(h, AO_LONGO) + out * FOLGA)
	var att := BoneAttachment3D.new()
	sk.add_child(att)
	att.bone_name = sk.get_bone_name(fore)
	await process_frame
	var holder := Node3D.new()
	att.add_child(holder)
	holder.global_transform = world
	say("herói: cabeça a %.2f m do chão; antebraço com %.3f m; escala do esqueleto %.3f; escala que o suporte ficou no osso %.3f" % [
		at(head).y - player.global_position.y, e.distance_to(h), sk.global_transform.basis.get_scale().x, holder.transform.basis.get_scale().x])
	for s in shields:
		var nome: String = s[0]
		for c in holder.get_children():
			holder.remove_child(c)
			c.queue_free()
		var scene := load_shield(s[1])
		if scene == null:
			say("%s: NÃO ABRIU (%s)" % [nome, s[1]])
			continue
		holder.add_child(scene)
		var box := AABB()
		var first := true
		for m in scene.find_children("*", "MeshInstance3D", true, false):
			var b: AABB = m.transform * m.get_aabb()
			box = b if first else box.merge(b)
			first = false
		say("%s: largura %.3f, altura %.3f, fundo %.3f m; verso em z = %.3f" % [nome, box.size.x, box.size.y, box.size.z, box.position.z])
		helper.Stop(game)
		player.global_position = Vector3(home.x, 0.1, home.z)
		zoom = 1.0
		await wait(110)
		await grab("%s/%s_1_parado.jpg" % [out_dir, nome], Vector2i(520, 440))
		helper.WalkTo(game, home + side * 3.0)
		await wait(55)
		await grab("%s/%s_4_andando.jpg" % [out_dir, nome], Vector2i(520, 440))
		zoom = 0.3
		await wait(170)
		await grab("%s/%s_2_perto_a.jpg" % [out_dir, nome], Vector2i(900, 800), 1.1)
		helper.WalkTo(game, home)
		await wait(170)
		await grab("%s/%s_3_perto_b.jpg" % [out_dir, nome], Vector2i(900, 800), 1.1)
		helper.PlayAction(game, "Attack", 1.0)
		await wait(22)
		await grab("%s/%s_5_golpe.jpg" % [out_dir, nome], Vector2i(900, 800), 1.1)
		await wait(60)
	var f := FileAccess.open("%s/relato.txt" % out_dir, FileAccess.WRITE)
	f.store_string("\n".join(log_lines) + "\n")
	f.close()
	print("FIM")
	quit(0)
