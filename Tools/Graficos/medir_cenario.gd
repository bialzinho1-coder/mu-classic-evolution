extends SceneTree
## Quanto custa o cenário em cada lugar do mapa (Game.tscn, offline): põe o herói em cada ponto pedido, espera a cena
## assentar e mede ~4 s de quadros por segundo e os milissegundos de CPU e de placa de vídeo que o motor conta.
## Serve para comparar antes e depois de uma mudança no cenário (água, árvores, mato), rodando o mesmo comando duas vezes.
## Rodar só na CÓPIA DE TESTE (C:\tmp\mu167), com MU_GRAFICOS_ARQUIVO apontando um arquivo de teste (o nível vem dele).
##   MU_LORENCIA_NOVA=1 MU_GRAFICOS_ARQUIVO=<arquivo.cfg> godot --path Client --resolution 1600x900 --script <este arquivo> -- <saida.json> <nome:tile_x:tile_y> ...

const TILE := 0.96
const HALF := 122.88

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	var game: Node = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	for f in 240:
		await process_frame
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	Engine.max_fps = 0
	var rid := root.get_viewport_rid()
	RenderingServer.viewport_set_measure_render_time(rid, true)
	var player: Node3D = game.get_node("Player")
	var report := {"escala_da_imagem": snappedf(root.scaling_3d_scale, 0.01), "msaa": root.msaa_3d, "tela": [root.size.x, root.size.y]}
	for i in range(1, args.size()):
		var p: PackedStringArray = args[i].split(":")
		player.global_position = Vector3(float(p[1]) * TILE - HALF, 0.0, -(float(p[2]) * TILE - HALF))
		for f in 180:
			await process_frame
		var t0 := Time.get_ticks_usec()
		var frames := 0
		var cpu := 0.0
		var gpu := 0.0
		while Time.get_ticks_usec() - t0 < 4_000_000:
			await process_frame
			frames += 1
			cpu += RenderingServer.viewport_get_measured_render_time_cpu(rid) + RenderingServer.get_frame_setup_time_cpu()
			gpu += RenderingServer.viewport_get_measured_render_time_gpu(rid)
		var seconds := (Time.get_ticks_usec() - t0) / 1_000_000.0
		report[p[0]] = {
			"quadros_por_segundo": snappedf(frames / seconds, 0.1),
			"cpu_ms_por_quadro": snappedf(cpu / frames, 0.01),
			"placa_ms_por_quadro": snappedf(gpu / frames, 0.01),
			"chamadas_de_desenho": Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME),
			"triangulos": Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME),
		}
		print("%s: %s" % [p[0], JSON.stringify(report[p[0]])])
	var f := FileAccess.open(args[0], FileAccess.WRITE)
	f.store_string(JSON.stringify(report, "  ", false))
	f.close()
	print("FIM")
	quit(0)
