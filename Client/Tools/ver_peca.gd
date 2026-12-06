extends SceneTree
## Fotografa uma peça sozinha, antes de entrar no cenário: quatro vistas numa folha só (de sudeste, como a câmera do
## jogo; de noroeste; de cima, com o norte para cima; de frente, olhando do sul). Serve para ver a qualidade do modelo
## gerado e para que lado ele precisa ser girado. Um boneco de 1,75 m fica ao lado, para a escala.
## Uso: godot --path Client --resolution 1600x900 --script res://Tools/ver_peca.gd -- <pasta de saída> <peça.glb> [...]
##      (caminhos do sistema; grava <pasta>/peca_<nome do arquivo>.jpg)

const VIEW := Vector2i(800, 450)

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() < 2:
		print("uso: -- <pasta> <peça.glb> ...")
		quit(1)
		return
	DirAccess.make_dir_recursive_absolute(args[0])
	for i in range(1, args.size()):
		await _shoot(args[0], args[i])
	quit()

func _shoot(out_dir: String, path: String) -> void:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(path, state) != OK:
		push_error("ver_peca: não abriu %s" % path)
		return
	var prop: Node3D = doc.generate_scene(state)
	var lo := Vector3(1e9, 1e9, 1e9)
	var hi := Vector3(-1e9, -1e9, -1e9)
	var stack: Array = [[prop, Transform3D()]]
	while not stack.is_empty():
		var item: Array = stack.pop_back()
		var xf: Transform3D = item[1]
		if item[0] is Node3D:
			xf = xf * (item[0] as Node3D).transform
		if item[0] is MeshInstance3D:
			var box: AABB = xf * (item[0] as MeshInstance3D).get_aabb()
			lo = lo.min(box.position)
			hi = hi.max(box.end)
		for child in (item[0] as Node).get_children():
			stack.append([child, xf])
	var size := hi - lo
	var mid := (lo + hi) / 2.0
	var reach: float = max(size.x, max(size.y, size.z))
	print("ver_peca: %s  x=%.2f (leste-oeste)  z=%.2f (norte-sul)  altura=%.2f" % [path.get_file(), size.x, size.z, size.y])

	var sheet := Image.create(VIEW.x * 2, VIEW.y * 2, false, Image.FORMAT_RGB8)
	# de onde a câmera olha (direção a partir do meio da peça), e se é vista de cima
	var views := [
		[Vector3(1, 1.3, 1), false],    # de sudeste, como no jogo
		[Vector3(-1, 1.3, -1), false],  # de noroeste
		[Vector3(0, 1, 0), true],       # de cima
		[Vector3(0, 0.25, 1), false],   # de frente, olhando do sul
	]
	for i in views.size():
		var vp := SubViewport.new()
		vp.size = VIEW
		vp.own_world_3d = true
		vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
		root.add_child(vp)
		var env := Environment.new()
		env.background_mode = Environment.BG_COLOR
		env.background_color = Color(0.62, 0.64, 0.66)
		env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
		env.ambient_light_color = Color(1, 1, 1)
		env.ambient_light_energy = 0.55
		env.tonemap_mode = Environment.TONE_MAPPER_ACES
		var we := WorldEnvironment.new()
		we.environment = env
		vp.add_child(we)
		var sun := DirectionalLight3D.new()
		sun.transform = Transform3D(Basis(Vector3(0.866, 0, -0.5), Vector3(-0.383, 0.643, -0.663), Vector3(0.321, 0.766, 0.556)), Vector3.ZERO)
		sun.shadow_enabled = true
		vp.add_child(sun)
		var floor_mesh := PlaneMesh.new()
		floor_mesh.size = Vector2(reach * 4.0, reach * 4.0)
		var floor_mat := StandardMaterial3D.new()
		floor_mat.albedo_color = Color(0.42, 0.45, 0.4)
		floor_mesh.material = floor_mat
		var ground := MeshInstance3D.new()
		ground.mesh = floor_mesh
		ground.position = Vector3(mid.x, lo.y - 0.005, mid.z)
		vp.add_child(ground)
		vp.add_child(prop.duplicate())
		# boneco de 1,75 m a sudeste da peça
		var capsule := CapsuleMesh.new()
		capsule.radius = 0.3
		capsule.height = 1.75
		var hero_mat := StandardMaterial3D.new()
		hero_mat.albedo_color = Color(0.9, 0.15, 0.55)
		capsule.material = hero_mat
		var hero := MeshInstance3D.new()
		hero.mesh = capsule
		hero.position = Vector3(hi.x + 0.8, lo.y + 0.875, hi.z + 0.8)
		vp.add_child(hero)
		var cam := Camera3D.new()
		vp.add_child(cam)
		var dir: Vector3 = (views[i][0] as Vector3).normalized()
		if views[i][1]:
			cam.projection = Camera3D.PROJECTION_ORTHOGONAL
			cam.size = reach * 1.5
			cam.position = mid + Vector3(0, reach * 3.0, 0)
			cam.rotation_degrees = Vector3(-90, 0, 0)   # norte (-z) para cima na foto
		else:
			cam.fov = 40.0
			cam.position = mid + dir * reach * 2.3
			cam.look_at(mid)
		cam.current = true
		await process_frame
		await process_frame
		await RenderingServer.frame_post_draw
		var shot := vp.get_texture().get_image()
		shot.convert(Image.FORMAT_RGB8)
		sheet.blit_rect(shot, Rect2i(Vector2i.ZERO, VIEW), Vector2i((i % 2) * VIEW.x, (i / 2) * VIEW.y))
		vp.queue_free()
	prop.free()
	var out := out_dir.path_join("peca_%s.jpg" % path.get_file().get_basename())
	sheet.save_jpg(out, 0.9)
	print("ver_peca: %s" % out)
