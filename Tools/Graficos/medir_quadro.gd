extends SceneTree
## Onde vai o tempo de cada quadro do jogo (Game.tscn, offline): mede o jogo inteiro e depois desliga uma parte por vez
## (a lógica do Game, o HUD, tudo menos o desenho) para ver qual delas segura os quadros por segundo.
## Rodar só na CÓPIA DE TESTE (C:\tmp\mu167). Não grava opções (aponte MU_GRAFICOS_ARQUIVO para um arquivo que não existe).
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- <pasta de saída>

var game: Node
var report := {}

func _initialize() -> void:
	_run.call_deferred()

func measure(label: String) -> void:
	for f in 40:
		await process_frame
	var t0 := Time.get_ticks_usec()
	var frames := 0
	var sums := {"logica_ms": 0.0, "fisica_ms": 0.0, "navegacao_ms": 0.0}
	while Time.get_ticks_usec() - t0 < 3_000_000:
		await process_frame
		frames += 1
		sums["logica_ms"] += Performance.get_monitor(Performance.TIME_PROCESS) * 1000.0
		sums["fisica_ms"] += Performance.get_monitor(Performance.TIME_PHYSICS_PROCESS) * 1000.0
		sums["navegacao_ms"] += Performance.get_monitor(Performance.TIME_NAVIGATION_PROCESS) * 1000.0
	var seconds := (Time.get_ticks_usec() - t0) / 1_000_000.0
	var entry := {
		"quadros_por_segundo": snappedf(frames / seconds, 0.1),
		"ms_por_quadro": snappedf(1000.0 * seconds / frames, 0.01),
		"chamadas_de_desenho": Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME),
		"objetos_desenhados": Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME),
		"triangulos": Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME),
		"nos_na_cena": Performance.get_monitor(Performance.OBJECT_NODE_COUNT),
	}
	for k in sums:
		entry[k] = snappedf(sums[k] / frames, 0.01)
	report[label] = entry
	print("%s: %s" % [label, JSON.stringify(entry)])

func _run() -> void:
	var out_dir := OS.get_cmdline_user_args()[0]
	DirAccess.make_dir_recursive_absolute(out_dir)
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	for f in 240:
		await process_frame
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	Engine.max_fps = 0
	await measure("1_jogo_inteiro")
	var hud := game.find_child("Hud", true, false) as CanvasLayer
	hud.visible = false
	await measure("2_sem_hud")
	hud.visible = true
	game.set_process(false)
	game.set_physics_process(false)
	await measure("3_sem_logica_do_game")
	game.process_mode = Node.PROCESS_MODE_DISABLED
	await measure("4_so_desenho")
	hud.visible = false
	await measure("5_so_desenho_sem_hud")
	var f := FileAccess.open("%s/perfil.json" % out_dir, FileAccess.WRITE)
	f.store_string(JSON.stringify(report, "  ", false))
	f.close()
	print("FIM")
	quit(0)
