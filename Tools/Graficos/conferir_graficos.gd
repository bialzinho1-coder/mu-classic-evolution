extends SceneTree
## Conferência das opções de gráfico (janela de Opções, GraphicsSettings.cs) DENTRO do jogo (Game.tscn, offline),
## clicando nos mesmos botões que o jogador clica. Rodar só na CÓPIA DE TESTE (C:\tmp\mu167), nunca no jogo aberto do Diretor.
## Precisa do ajudante de teste Tools/Blender/heroi/AjudanteHeroi.cs compilado na cópia (só para o zoom da câmera).
## Uso (com timeout; a variável MU_GRAFICOS_ARQUIVO aponta um arquivo de teste, para não mexer nas opções de quem joga):
##   MU_GRAFICOS_ARQUIVO=<arquivo.cfg> godot --path Client --resolution 1600x900 --script <este arquivo> -- <pasta de saída> [ler]
## Sem "ler": abre a janela, passa pelos quatro níveis, lê de volta o que ficou em vigor, fotografa e mede o tempo de quadro.
## Com "ler": só entra no jogo e grava o que ficou em vigor (prova de que o arquivo salvo é lido na entrada).

const HELPER := "res://Scripts/AjudanteHeroi.cs"
const LEVELS := ["Baixo", "Médio", "Alto", "Ultra"]

var out_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var zoom := 1.0
var report := {}

func _initialize() -> void:
	_run.call_deferred()

func tick() -> void:
	helper.Zoom(game, zoom)
	await process_frame

func wait(frames: int) -> void:
	for f in frames:
		await tick()

func press(node_name: String) -> bool:
	var button := game.find_child(node_name, true, false) as Button
	if button == null:
		return false
	button.emit_signal("pressed")
	return true

func in_force() -> Dictionary:
	var env_node := game.find_children("*", "WorldEnvironment", true, false)[0] as WorldEnvironment
	var sun := game.find_children("*", "DirectionalLight3D", true, false)[0] as DirectionalLight3D
	var env := env_node.environment
	return {
		"escala_da_imagem": snappedf(root.scaling_3d_scale, 0.01),
		"modo_de_ampliacao": root.scaling_3d_mode,
		"msaa": root.msaa_3d,
		"suavizacao_de_tela": root.screen_space_aa,
		"limiar_de_detalhe": root.mesh_lod_threshold,
		"ssao": env.ssao_enabled,
		"luz_rebatida": env.ssil_enabled,
		"brilho": env.glow_enabled,
		"sombra_divisoes": sun.directional_shadow_mode,
		"sombra_distancia_m": sun.directional_shadow_max_distance,
		"sincronia_vertical": DisplayServer.window_get_vsync_mode(),
		"limite_de_quadros": Engine.max_fps,
		"modo_da_janela": DisplayServer.window_get_mode(),
	}

func shot(path: String, crop := Vector2i.ZERO, height := 0.9) -> void:
	await RenderingServer.frame_post_draw
	var img := root.get_texture().get_image()
	if crop != Vector2i.ZERO:
		var c := camera.unproject_position(player.global_position + Vector3(0, height, 0))
		var x := clampi(int(c.x) - crop.x / 2, 0, img.get_width() - crop.x)
		var y := clampi(int(c.y) - crop.y / 2, 0, img.get_height() - crop.y)
		img = img.get_region(Rect2i(x, y, crop.x, crop.y))
	img.save_png(path)

## Tempo médio de quadro em ~4 s, com a sincronia vertical desligada e sem limite: quadros por segundo do relógio
## e os milissegundos de CPU e de placa de vídeo que o próprio motor mede para desenhar a tela do jogo.
func measure() -> Dictionary:
	var rid := root.get_viewport_rid()
	var t0 := Time.get_ticks_usec()
	var frames := 0
	var cpu := 0.0
	var gpu := 0.0
	while Time.get_ticks_usec() - t0 < 4_000_000:
		await tick()
		frames += 1
		cpu += RenderingServer.viewport_get_measured_render_time_cpu(rid) + RenderingServer.get_frame_setup_time_cpu()
		gpu += RenderingServer.viewport_get_measured_render_time_gpu(rid)
	var seconds := (Time.get_ticks_usec() - t0) / 1_000_000.0
	return {
		"quadros_por_segundo": snappedf(frames / seconds, 0.1),
		"cpu_ms_por_quadro": snappedf(cpu / frames, 0.01),
		"placa_ms_por_quadro": snappedf(gpu / frames, 0.01),
	}

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	out_dir = args[0]
	var only_read := args.size() > 1 and args[1] == "ler"
	DirAccess.make_dir_recursive_absolute(out_dir)
	helper = load(HELPER).new()
	root.add_child(helper)
	helper.SetMap(1)
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	for f in 240:
		await tick()
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	report["placa_de_video"] = RenderingServer.get_video_adapter_name()
	report["tipo_da_placa"] = RenderingServer.get_video_adapter_type()
	report["renderizador"] = RenderingServer.get_current_rendering_method()
	report["tela"] = [root.size.x, root.size.y]
	report["arquivo_de_opcoes"] = OS.get_environment("MU_GRAFICOS_ARQUIVO")
	report["na_entrada"] = in_force()

	if only_read:
		_save("lido_na_entrada.json")
		quit(0)
		return

	RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), true)
	report["botao_opcoes_achado"] = press("OptionsButton")
	await wait(20)
	report["janela_abriu"] = (game.find_child("Opções", true, false) as Control).visible
	await shot("%s/janela_opcoes.png" % out_dir)
	# Sincronia desligada e contador ligado: é assim que o tempo de quadro aparece sem o teto do monitor.
	report["sincronia_desligada"] = press("Choice_Desligada")
	report["contador_ligado"] = press("Choice_Sim")
	await wait(20)
	report["contador_visivel"] = (game.find_child("Fps", true, false) as Control).visible

	report["niveis"] = {}
	for level in LEVELS:
		var entry := {}
		entry["botao_achado"] = press("Choice_%s" % level)
		await wait(60)
		await shot("%s/%s_0_janela.png" % [out_dir, level])
		press("OptionsButton")  # fecha a janela para as fotos da cena
		zoom = 1.0
		await wait(120)
		entry["em_vigor"] = in_force()
		await shot("%s/%s_1_tela.png" % [out_dir, level])
		zoom = 0.3
		await wait(150)
		await shot("%s/%s_2_perto.png" % [out_dir, level], Vector2i(900, 700), 1.1)
		zoom = 1.0
		await wait(150)
		entry["medida"] = await measure()
		report["niveis"][level] = entry
		print("%s: %s" % [level, JSON.stringify(entry["medida"])])
		press("OptionsButton")  # abre de novo para o próximo nível
		await wait(20)

	# Limite de quadros: 30 tem de segurar o jogo perto de 30.
	press("Choice_Alto")
	report["limite_30_achado"] = press("Choice_30")
	press("OptionsButton")
	await wait(90)
	report["com_limite_30"] = {"em_vigor": in_force(), "medida": await measure()}
	press("OptionsButton")
	await wait(10)
	press("Choice_Sem limite")
	# Deixa salvo um nível diferente do padrão, para a segunda passada ("ler") provar que o arquivo é lido.
	press("Choice_Baixo")
	press("Choice_Ligada")
	await wait(30)
	report["no_fim"] = in_force()
	_save("relatorio.json")
	print("FIM")
	quit(0)

func _save(name: String) -> void:
	var f := FileAccess.open("%s/%s" % [out_dir, name], FileAccess.WRITE)
	f.store_string(JSON.stringify(report, "  ", false))
	f.close()
