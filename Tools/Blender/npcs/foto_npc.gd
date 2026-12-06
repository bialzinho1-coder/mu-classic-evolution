extends SceneTree
## Abre cada .glb pelo GLTFDocument (sem depender da importação do editor), lista animações e ossos, e tira duas fotos:
## npc_<nome>_perto.jpg (três-quartos de frente, de perto) e npc_<nome>_jogo.jpg (câmera do jogo: de sudeste, 8,5 m
## acima e 6,5 m no chão, fov 45, olhando 1 m acima dos pés). O NPC fica com rotação zero (frente esperada = +Z).
## Uso: godot --path Client --resolution 1280x720 -s <este arquivo> -- <pasta de saída> <tempo do Idle em s> <a.glb> ...



func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() < 3:
		print("uso: -- <pasta> <tempo> <a.glb> ...")
		quit(1)
		return
	DirAccess.make_dir_recursive_absolute(args[0])
	for i in range(2, args.size()):
		await _shoot(args[0], float(args[1]), args[i])
	quit()

func _find(node: Node, type: String) -> Node:
	if node.is_class(type):
		return node
	for c in node.get_children():
		var r := _find(c, type)
		if r != null:
			return r
	return null

func _shoot(out_dir: String, t: float, path: String) -> void:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	var err := doc.append_from_file(path, state)
	if err != OK:
		print("NPC %s: ERRO ao abrir (%d)" % [path.get_file(), err])
		return
	var npc: Node3D = doc.generate_scene(state)
	if npc == null:
		print("NPC %s: ERRO generate_scene nulo" % path.get_file())
		return
	var name := path.get_file().get_basename()
	var anim := _find(npc, "AnimationPlayer") as AnimationPlayer
	var skel := _find(npc, "Skeleton3D") as Skeleton3D
	var lines: Array[String] = []
	if anim != null:
		for a in anim.get_animation_list():
			lines.append("%s %.2fs" % [a, anim.get_animation(a).length])
	var mixamo := 0
	var bones := 0
	var first := ""
	if skel != null:
		bones = skel.get_bone_count()
		first = skel.get_bone_name(0)
		for b in bones:
			if skel.get_bone_name(b).begins_with("mixamorig"):
				mixamo += 1
	print("NPC %s: abriu OK  animações [%s]  ossos %d (mixamorig %d, primeiro '%s')" % [name, ", ".join(lines), bones, mixamo, first])

	# perto: retrato 960x1200. jogo: quadro do jogo 1600x700 e, à direita, o mesmo ponto de vista com lente 4x.
	var perto := await _render(npc, t, Vector2i(960, 1200), 30.0, Vector3(1.65, 1.5, 3.95), Vector3(0, 0.95, 0))
	var out1 := out_dir.path_join("npc_%s_perto.jpg" % name)
	perto.save_jpg(out1, 0.92)
	print("  foto %s" % out1)
	var cam_pos := Vector3(6.5 / sqrt(2.0), 8.5, 6.5 / sqrt(2.0))
	var jogo := await _render(npc, t, Vector2i(1600, 700), 45.0, cam_pos, Vector3(0, 1.0, 0))
	var lente := await _render(npc, t, Vector2i(520, 700), rad_to_deg(2.0 * atan(tan(deg_to_rad(22.5)) / 4.0)), cam_pos, Vector3(0, 1.0, 0))
	jogo.blit_rect(lente, Rect2i(Vector2i.ZERO, Vector2i(520, 700)), Vector2i(1600 - 520, 0))
	var out2 := out_dir.path_join("npc_%s_jogo.jpg" % name)
	jogo.save_jpg(out2, 0.92)
	print("  foto %s" % out2)
	npc.free()

func _render(npc: Node3D, t: float, view: Vector2i, fov: float, cam_pos: Vector3, look: Vector3) -> Image:
	var vp := SubViewport.new()
	vp.size = view
	vp.own_world_3d = true
	vp.msaa_3d = Viewport.MSAA_4X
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
	floor_mesh.size = Vector2(40, 40)
	var floor_mat := StandardMaterial3D.new()
	floor_mat.albedo_color = Color(0.42, 0.45, 0.4)
	floor_mesh.material = floor_mat
	var ground := MeshInstance3D.new()
	ground.mesh = floor_mesh
	ground.position = Vector3(0, -0.003, 0)
	vp.add_child(ground)
	# régua: faixa no chão para o sul (+Z, frente esperada) e poste de 1,75 m a 1 m para leste
	var mmat := StandardMaterial3D.new()
	mmat.albedo_color = Color(0.9, 0.15, 0.55)
	var mark := MeshInstance3D.new()
	var mm := BoxMesh.new()
	mm.size = Vector3(0.06, 0.01, 1.0)
	mm.material = mmat
	mark.mesh = mm
	mark.position = Vector3(0, 0.005, 1.4)
	vp.add_child(mark)
	var pole := MeshInstance3D.new()
	var pm := BoxMesh.new()
	pm.size = Vector3(0.04, 1.75, 0.04)
	pm.material = mmat
	pole.mesh = pm
	pole.position = Vector3(1.0, 0.875, 0)
	vp.add_child(pole)
	var copy: Node3D = npc.duplicate()
	vp.add_child(copy)
	var ap := _find(copy, "AnimationPlayer") as AnimationPlayer
	if ap != null and ap.has_animation("Idle"):
		ap.play("Idle")
		ap.seek(t, true)
		ap.pause()
	var cam := Camera3D.new()
	vp.add_child(cam)
	cam.fov = fov
	cam.position = cam_pos
	cam.look_at(look)
	cam.current = true
	await process_frame
	await process_frame
	await process_frame
	await RenderingServer.frame_post_draw
	var img := vp.get_texture().get_image()
	img.convert(Image.FORMAT_RGB8)
	vp.queue_free()
	return img
