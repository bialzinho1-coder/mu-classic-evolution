extends SceneTree
## Decisão #139, etapa 1: mostra um cenário de Lorencia pela câmera do jogo, sem abrir o jogo, mede o que é desenhado
## e grava uma foto de cada ponto. Não liga no servidor e não usa nenhum código do jogo.
## Uso: godot --path Client --script res://Tools/preview_lorencia.gd -- <atual|bloqueio|piloto|piloto_colisao> <pasta de saída> <x,y,nome[,zoom[,topo]]> [...]
##      (piloto_colisao: o piloto com a colisão desenhada em vermelho)
##      (x, y em tiles do mapa; a pasta de saída é um caminho do sistema; com "topo", vista de cima com o norte para cima
##       e o zoom passa a ser a altura da faixa vista, em tiles)

const TILE := 0.96
const HALF := 122.88
const SCENES := {
	"atual": "res://Assets/Environment/lorencia.glb",
	"bloqueio": "res://Assets/Environment/Lorencia/lorencia_bloqueio.scn",
	"piloto": "res://Assets/Environment/Lorencia/piloto.json",  # montado na hora por Tools/lorencia_piloto.gd
	"piloto_colisao": "res://Assets/Environment/Lorencia/piloto.json",
}
# A mesma câmera do jogo (Game.cs, CameraOffset; Game.tscn, Camera3D).
const CAMERA_OFFSET := Vector3(4.596, 8.5, 4.596)
const HERO_HEIGHT := 1.75

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() < 3 or not SCENES.has(args[0]):
		print("uso: -- <atual|bloqueio|piloto|piloto_colisao> <pasta> <x,y,nome> ...")
		quit(1)
		return
	var which: String = args[0]
	var out_dir: String = args[1]
	DirAccess.make_dir_recursive_absolute(out_dir)

	var world := Node3D.new()
	root.add_child(world)

	# Céu, luz ambiente, neblina e sol iguais aos de Game.tscn.
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.3, 0.48, 0.76)
	sky_mat.sky_horizon_color = Color(0.72, 0.78, 0.86)
	sky_mat.ground_bottom_color = Color(0.2, 0.18, 0.15)
	sky_mat.ground_horizon_color = Color(0.6, 0.62, 0.58)
	var sky := Sky.new()
	sky.sky_material = sky_mat
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.35
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 0.9
	env.ssao_enabled = true
	env.fog_enabled = true
	env.fog_light_color = Color(0.72, 0.77, 0.84)
	env.fog_density = 0.0012
	var we := WorldEnvironment.new()
	we.environment = env
	world.add_child(we)
	var sun := DirectionalLight3D.new()
	sun.transform = Transform3D(Basis(Vector3(0.866, 0, -0.5), Vector3(-0.383, 0.643, -0.663), Vector3(0.321, 0.766, 0.556)), Vector3(0, 30, 0))
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 60.0
	world.add_child(sun)

	var t0 := Time.get_ticks_msec()
	var scenery: Node3D
	if which.begins_with("piloto"):
		scenery = load("res://Tools/lorencia_piloto.gd").build(SCENES[which], which == "piloto_colisao")
	else:
		scenery = load(SCENES[which]).instantiate()
	world.add_child(scenery)
	var load_ms := Time.get_ticks_msec() - t0

	var hero := MeshInstance3D.new()
	var capsule := CapsuleMesh.new()
	capsule.radius = 0.3
	capsule.height = HERO_HEIGHT
	var hero_mat := StandardMaterial3D.new()
	hero_mat.albedo_color = Color(0.9, 0.15, 0.55)
	capsule.material = hero_mat
	hero.mesh = capsule
	world.add_child(hero)

	var camera := Camera3D.new()
	camera.fov = 45.0
	camera.far = 250.0
	world.add_child(camera)
	camera.make_current()

	print("cenario=%s carga_ms=%d placa=\"%s\" cpu=\"%s\" janela=%s" % [
		which, load_ms, RenderingServer.get_video_adapter_name(), OS.get_processor_name(), str(root.size)])
	for i in range(2, args.size()):
		var parts := args[i].split(",")
		var tx := float(parts[0])
		var ty := float(parts[1])
		var label: String = parts[2] if parts.size() > 2 else "ponto%d" % i
		var zoom := float(parts[3]) if parts.size() > 3 else 1.0  # 1 = a camera do jogo; maior = vista de cima, mais longe
		var pos := Vector3((tx + 0.5) * TILE - HALF, 0, -((ty + 0.5) * TILE - HALF))
		hero.position = pos + Vector3(0, HERO_HEIGHT / 2.0, 0)
		if parts.size() > 4 and parts[4] == "topo":
			# vista de cima, norte para cima; o zoom é a altura da faixa vista, em tiles
			camera.projection = Camera3D.PROJECTION_ORTHOGONAL
			camera.size = zoom * TILE
			camera.position = pos + Vector3(0, 60, 0)
			camera.rotation_degrees = Vector3(-90, 0, 0)
		else:
			camera.projection = Camera3D.PROJECTION_PERSPECTIVE
			camera.position = pos + CAMERA_OFFSET * zoom
			camera.look_at(pos + Vector3(0, 1.0, 0))
		for f in 40:
			await process_frame
		await RenderingServer.frame_post_draw
		var tris := int(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME))
		var draws := int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
		var objects := int(Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME))
		var vram := Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) / 1048576.0
		var ms := Performance.get_monitor(Performance.TIME_PROCESS) * 1000.0
		var path := "%s/%s_%s.jpg" % [out_dir, which, label]
		root.get_texture().get_image().save_jpg(path, 0.88)
		print("ponto=%s tile=(%d,%d) primitivas=%d desenhos=%d objetos=%d video_mb=%.0f quadro_ms=%.2f foto=%s" % [
			label, int(tx), int(ty), tris, draws, objects, vram, ms, path])
	quit()
