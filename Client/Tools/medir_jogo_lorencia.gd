extends SceneTree
## Decisão #157: abre o jogo de verdade (a cena Game.tscn, em modo offline) em Lorencia, leva o herói a alguns pontos,
## mede os quadros por segundo e o que é desenhado, e grava uma foto de cada ponto. Serve para comparar o cenário atual
## com a Lorencia nova dentro do jogo. Não liga no servidor e não muda nada.
## Uso: godot --path Client --resolution 1600x900 --script res://Tools/medir_jogo_lorencia.gd -- <pasta> <rótulo> <x,y,nome> [...] [--lorencia-nova]
##      (x, y em tiles do mapa; com --lorencia-nova a chave de cenário fica ligada, como no JOGAR_LORENCIA_NOVA.bat)
##      mapa:x,y,nome          põe o herói no tile e fotografa com o mapa grande (Tab) aberto
##      caminho:ax,ay,bx,by,nome  só pergunta à malha de navegação se há caminho de A a B e quantos metros tem
##      anda:ax,ay,bx,by,nome  em vez de um ponto: põe o herói em A, clica no chão em B como o jogador faria e diz onde
##                             ele parou (prova que o clique-para-andar contorna a colisão do cenário)
##      nasce:sx,sy,bx,by,nome  como se o servidor tivesse salvo o herói em S (tiles, pode ter fração; canto do tile =
##                             inteiro): põe ele lá, refaz o encaixe do nascimento, fotografa onde ficou e clica no
##                             chão em B para ver se ele sai do lugar (decisão #160)

const TILE := 0.96
const HALF := 122.88
const WARM := 240     # quadros até a malha de navegação e o herói assentarem
const SETTLE := 90    # quadros parados em cada ponto antes de medir
const MEASURE := 180  # quadros medidos

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	if args.size() < 3:
		print("uso: -- <pasta> <rótulo> <x,y,nome> ... [--lorencia-nova]")
		quit(1)
		return
	var out_dir: String = args[0]
	var label: String = args[1]
	DirAccess.make_dir_recursive_absolute(out_dir)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)   # sem o limite da tela, para a medida valer
	Engine.max_fps = 0

	var t0 := Time.get_ticks_msec()
	var game: Node = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	var load_ms := Time.get_ticks_msec() - t0
	for f in WARM:
		await process_frame
	var player: Node3D = game.get_node("Player")
	var scenery: Node = game.get_node_or_null("Navigation/Lorencia")
	print("jogo=%s carga_ms=%d cenario_filhos=%d placa=\"%s\" cpu=\"%s\" janela=%s" % [
		label, load_ms, scenery.get_child_count() if scenery != null else -1,
		RenderingServer.get_video_adapter_name(), OS.get_processor_name(), str(root.size)])
	for i in range(2, args.size()):
		if String(args[i]).begins_with("nasce:"):
			# como se o servidor tivesse salvo o herói em S: põe ele lá, refaz o encaixe do nascimento e clica em B
			var s: PackedStringArray = String(args[i]).substr(6).split(",")
			player.global_position = Vector3(float(s[0]) * TILE - HALF, 0.1, -(float(s[1]) * TILE - HALF))
			game.set("_spawnSnapped", false)
			game.set("_spawnWaitFrames", 0)
			for f in 30:
				await process_frame
			var born := player.global_position
			await RenderingServer.frame_post_draw
			var shot := "%s/jogo_%s_nasce_%s.jpg" % [out_dir, label, s[4]]
			root.get_texture().get_image().save_jpg(shot, 0.88)
			print("nasce=%s salvo=(%s,%s) ficou=(%.2f,%.2f) altura=%.2f foto=%s" % [s[4], s[0], s[1], (born.x + HALF) / TILE, (-born.z + HALF) / TILE, born.y, shot])
			await _walk(game, player, PackedStringArray(["", "", s[2], s[3], s[4]]))
			continue
		if String(args[i]).begins_with("mapa:"):
			# põe o herói no tile e fotografa com o mapa grande (Tab) aberto
			var w: PackedStringArray = String(args[i]).substr(5).split(",")
			player.global_position = Vector3((float(w[0]) + 0.5) * TILE - HALF, 0.1, -((float(w[1]) + 0.5) * TILE - HALF))
			var world_map: CanvasItem = game.find_child("WorldMap", true, false)
			if world_map != null:
				world_map.visible = true
			for f in 40:
				await process_frame
			await RenderingServer.frame_post_draw
			var map_shot := "%s/jogo_%s_mapa_%s.jpg" % [out_dir, label, w[2]]
			root.get_texture().get_image().save_jpg(map_shot, 0.9)
			print("mapa=%s tile=(%s,%s) achou_o_mapa=%s foto=%s" % [w[2], w[0], w[1], str(world_map != null), map_shot])
			if world_map != null:
				world_map.visible = false
			continue
		if String(args[i]).begins_with("caminho:"):
			# existe caminho andando de A até B? Pergunta à malha de navegação do jogo (serve para trechos longos)
			var c: PackedStringArray = String(args[i]).substr(8).split(",")
			var ca := Vector3((float(c[0]) + 0.5) * TILE - HALF, 0.0, -((float(c[1]) + 0.5) * TILE - HALF))
			var cb := Vector3((float(c[2]) + 0.5) * TILE - HALF, 0.0, -((float(c[3]) + 0.5) * TILE - HALF))
			var map_rid: RID = game.get_world_3d().navigation_map
			var route := NavigationServer3D.map_get_path(map_rid, ca, cb, true)
			var meters := 0.0
			for k in range(1, route.size()):
				meters += route[k - 1].distance_to(route[k])
			var miss := -1.0 if route.is_empty() else Vector2(route[route.size() - 1].x - cb.x, route[route.size() - 1].z - cb.z).length() / TILE
			print("caminho=%s de=(%s,%s) ate=(%s,%s) pontos=%d metros=%.0f reta_metros=%.0f faltou_tiles=%.1f" % [
				c[4], c[0], c[1], c[2], c[3], route.size(), meters, ca.distance_to(cb), miss])
			continue
		if String(args[i]).begins_with("anda:"):
			await _walk(game, player, String(args[i]).substr(5).split(","))
			continue
		var parts: PackedStringArray = String(args[i]).split(",")
		var name: String = parts[2] if parts.size() > 2 else "ponto%d" % i
		var want := Vector3((float(parts[0]) + 0.5) * TILE - HALF, 0.1, -((float(parts[1]) + 0.5) * TILE - HALF))
		player.global_position = want
		for f in SETTLE:
			await process_frame
		var start := Time.get_ticks_usec()
		var worst := 0
		var last := start
		for f in MEASURE:
			await process_frame
			var now := Time.get_ticks_usec()
			worst = max(worst, now - last)
			last = now
		var avg_ms := float(last - start) / MEASURE / 1000.0
		await RenderingServer.frame_post_draw
		var tris := int(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME))
		var draws := int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
		var objects := int(Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME))
		var vram := Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) / 1048576.0
		var path := "%s/jogo_%s_%s.jpg" % [out_dir, label, name]
		root.get_texture().get_image().save_jpg(path, 0.88)
		var at := player.global_position
		print("ponto=%s tile=(%.1f,%.1f) heroi_ficou=(%.1f,%.1f) quadro_ms=%.2f fps=%.0f pior_quadro_ms=%.1f primitivas=%d desenhos=%d objetos=%d video_mb=%.0f foto=%s" % [
			name, float(parts[0]), float(parts[1]), (at.x + HALF) / TILE - 0.5, (-at.z + HALF) / TILE - 0.5,
			avg_ms, 1000.0 / avg_ms, worst / 1000.0, tris, draws, objects, vram, path])
	quit()

## Põe o herói em A, clica com o mouse no chão em B e espera ele andar.
func _walk(game: Node, player: Node3D, parts: PackedStringArray) -> void:
	var a := Vector3((float(parts[0]) + 0.5) * TILE - HALF, 0.1, -((float(parts[1]) + 0.5) * TILE - HALF))
	var b := Vector3((float(parts[2]) + 0.5) * TILE - HALF, 0.0, -((float(parts[3]) + 0.5) * TILE - HALF))
	if parts[0] != "":
		player.global_position = a
	for f in 60:
		await process_frame
	var camera: Camera3D = game.get_node("Camera3D")
	var screen := camera.unproject_position(b)
	# o que o raio do mouse acha no caminho, fora o cenário novo (o jogo faz a mesma conta em HandleClick)
	var ray := PhysicsRayQueryParameters3D.create(camera.project_ray_origin(screen), camera.project_ray_origin(screen) + camera.project_ray_normal(screen) * 300.0)
	var body := game.get_node_or_null("Navigation/Lorencia/Colisao")
	var blind: Array[RID] = []
	if body != null:
		blind.append(body.get_rid())
	# as barreiras dos objetos de NPC (os baús do Guardião) seguram o herói, mas o mouse não as vê
	var walls := game.find_children("Barreira", "StaticBody3D", true, false)
	for wall in walls:
		blind.append(wall.get_rid())
	ray.exclude = blind
	var found: Dictionary = game.get_world_3d().direct_space_state.intersect_ray(ray)
	var seen := "nada" if found.is_empty() else "%s %s" % [found["collider"].get_path(), str(found["collider"].get_meta_list())]
	for pressed in [true, false]:
		var click := InputEventMouseButton.new()
		click.button_index = MOUSE_BUTTON_LEFT
		click.pressed = pressed
		click.position = screen
		click.global_position = screen
		Input.parse_input_event(click)
		await process_frame
	var still := 0
	var last := player.global_position
	var inside := 0 # quadros em que o centro do herói esteve dentro de uma barreira
	var trail := PackedStringArray()
	for f in 900:
		await process_frame
		still = still + 1 if player.global_position.distance_to(last) < 0.002 else 0
		last = player.global_position
		if _inside_wall(walls, last):
			inside += 1
		if f % 20 == 0 and still < 20:
			trail.append("%.1f,%.1f" % [(last.x + HALF) / TILE - 0.5, (-last.z + HALF) / TILE - 0.5])
		if still > 60:
			break
	var at := player.global_position
	var left := Vector2(at.x - b.x, at.z - b.z).length() / TILE
	var path := "%s/jogo_%s_anda_%s.jpg" % [OS.get_cmdline_user_args()[0], OS.get_cmdline_user_args()[1], parts[4]]
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_jpg(path, 0.88)
	print("anda=%s de=(%s,%s) clique=(%s,%s) na_tela=(%d,%d) raio_achou=[%s] parou=(%.1f,%.1f) faltou_tiles=%.1f barreiras=%d quadros_dentro_de_barreira=%d trilha=[%s] foto=%s" % [
		parts[4], parts[0], parts[1], parts[2], parts[3], int(screen.x), int(screen.y), seen,
		(at.x + HALF) / TILE - 0.5, (-at.z + HALF) / TILE - 0.5, left, walls.size(), inside, " ".join(trail), path])

## O ponto está dentro da pegada de alguma caixa de barreira (conta só o chão: X e Z)?
func _inside_wall(walls: Array, at: Vector3) -> bool:
	for wall in walls:
		for shape in wall.get_children():
			if shape is CollisionShape3D and shape.shape is BoxShape3D:
				var local: Vector3 = shape.global_transform.affine_inverse() * Vector3(at.x, shape.global_position.y, at.z)
				var half: Vector3 = shape.shape.size / 2.0
				if absf(local.x) < half.x and absf(local.z) < half.z:
					return true
	return false
