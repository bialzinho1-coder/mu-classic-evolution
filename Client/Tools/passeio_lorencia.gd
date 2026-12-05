extends SceneTree
## Passeio de teste pela Lorencia nova (decisões #144 a #155): abre a cena de teste do piloto numa janela, com um herói
## de teste e a câmera do jogo, para o Diretor andar e ver as peças antes de elas entrarem no jogo.
## Não é o jogo: não liga no servidor, não tem monstros e não usa nenhum código do jogo. A colisão é a do cenário
## novo (decisão #155): o herói de teste para onde há parede, e a tecla C mostra as formas em vermelho.
## Uso: godot --path Client --script res://Tools/passeio_lorencia.gd            (ou dois cliques em VER_LORENCIA_NOVA.bat)
##      godot --path Client --script res://Tools/passeio_lorencia.gd -- teste <foto.jpg> [lugar 1-8] [colisao]
##                                                                             (abre, fotografa e fecha)

const LAYOUT := "res://Assets/Environment/Lorencia/piloto.json"

func _initialize() -> void:
	var walk := Passeio.new()
	walk.name = "Passeio"
	var args := OS.get_cmdline_user_args()
	if args.size() >= 2 and args[0] == "teste":
		walk.test_photo = args[1]
		walk.test_place = int(args[2]) - 1 if args.size() >= 3 else 0
		walk.test_collision = args.size() >= 4 and args[3] == "colisao"
	root.add_child.call_deferred(walk)


class Passeio extends Node3D:
	const TILE := 0.96
	const HALF := 122.88
	# A mesma câmera do jogo (Game.cs, CameraOffset; Game.tscn, Camera3D).
	const CAMERA_OFFSET := Vector3(4.596, 8.5, 4.596)
	const HERO_HEIGHT := 1.75
	const WALK := 4.5
	const RUN := 14.0
	# Tecla, nome, tile x, tile y
	const PLACES := [
		[KEY_1, "Loja da Pasi", 118.0, 113.0],
		[KEY_2, "Fonte", 144.0, 124.0],
		[KEY_3, "Ponte sul", 134.0, 97.0],
		[KEY_4, "Árvores secas (esqueletos)", 140.0, 209.0],
		[KEY_5, "Cerco do mapa (folha larga)", 8.0, 65.0],
		[KEY_6, "Pinheiros do campo", 43.0, 104.0],
		[KEY_7, "Debaixo dos pinheiros", 43.0, 112.0],
		[KEY_8, "Ponte norte", 134.0, 159.0],
	]

	var test_photo := ""
	var test_place := 0
	var test_collision := false
	var seen: Node3D           # a colisão desenhada em vermelho (tecla C)
	var probe := PhysicsShapeQueryParameters3D.new()
	var bumped := false
	var hero: MeshInstance3D
	var camera: Camera3D
	var label: Label
	var target := Vector3.ZERO
	var has_target := false
	var zoom := 1.0
	var place_name := ""
	var frames := 0

	func _ready() -> void:
		DisplayServer.window_set_title("Lorencia nova - passeio de teste (não é o jogo)")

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
		add_child(we)
		var sun := DirectionalLight3D.new()
		sun.transform = Transform3D(Basis(Vector3(0.866, 0, -0.5), Vector3(-0.383, 0.643, -0.663), Vector3(0.321, 0.766, 0.556)), Vector3(0, 30, 0))
		sun.shadow_enabled = true
		sun.directional_shadow_max_distance = 60.0
		add_child(sun)

		var scenery: Node3D = load("res://Tools/lorencia_piloto.gd").build(LAYOUT, test_collision)
		add_child(scenery)
		seen = scenery.get_node("ColisaoVisivel")
		# o corpo do herói para a colisão: um cilindro de 0,3 m de raio, da canela ao peito (não toca o chão)
		var feeler := CylinderShape3D.new()
		feeler.radius = 0.3
		feeler.height = 1.0
		probe.shape = feeler
		probe.collide_with_areas = false

		hero = MeshInstance3D.new()
		var capsule := CapsuleMesh.new()
		capsule.radius = 0.3
		capsule.height = HERO_HEIGHT
		var hero_mat := StandardMaterial3D.new()
		hero_mat.albedo_color = Color(0.9, 0.15, 0.55)
		capsule.material = hero_mat
		hero.mesh = capsule
		add_child(hero)

		camera = Camera3D.new()
		camera.fov = 45.0
		camera.far = 250.0
		add_child(camera)
		camera.make_current()

		var layer := CanvasLayer.new()
		add_child(layer)
		var panel := PanelContainer.new()
		panel.position = Vector2(12, 12)
		var style := StyleBoxFlat.new()
		style.bg_color = Color(0, 0, 0, 0.6)
		style.set_content_margin_all(10)
		panel.add_theme_stylebox_override("panel", style)
		layer.add_child(panel)
		label = Label.new()
		label.add_theme_font_size_override("font_size", 15)
		panel.add_child(label)

		_go(test_place)

	## Dá para ficar neste ponto? (Fora de qualquer forma de colisão.)
	func _free(at: Vector3) -> bool:
		probe.transform = Transform3D(Basis(), Vector3(at.x, 0.9, at.z))
		return get_world_3d().direct_space_state.intersect_shape(probe, 1).is_empty()

	func _go(index: int) -> void:
		var p: Array = PLACES[index]
		place_name = p[1]
		hero.position = Vector3((float(p[2]) + 0.5) * TILE - HALF, HERO_HEIGHT / 2.0, -((float(p[3]) + 0.5) * TILE - HALF))
		has_target = false

	func _unhandled_input(event: InputEvent) -> void:
		if event is InputEventKey and event.pressed and not event.echo:
			if event.keycode == KEY_ESCAPE:
				get_tree().quit()
			if event.keycode == KEY_C:
				seen.visible = not seen.visible
			for i in PLACES.size():
				if event.keycode == PLACES[i][0]:
					_go(i)
		elif event is InputEventMouseButton and event.pressed:
			if event.button_index == MOUSE_BUTTON_WHEEL_UP:
				zoom = max(0.6, zoom - 0.1)
			elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
				zoom = min(4.0, zoom + 0.1)
			elif event.button_index == MOUSE_BUTTON_LEFT:
				_click(event.position)
		elif event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
			_click(event.position)

	## Clique no chão, como no jogo: o herói anda até o ponto.
	func _click(screen: Vector2) -> void:
		var from := camera.project_ray_origin(screen)
		var dir := camera.project_ray_normal(screen)
		if dir.y >= -0.01:
			return
		target = from + dir * (-from.y / dir.y)
		has_target = true

	func _process(delta: float) -> void:
		var speed := RUN if Input.is_key_pressed(KEY_SHIFT) else WALK
		# Teclado: para cima na tela é para onde a câmera olha (noroeste do mapa).
		var move := Vector3.ZERO
		if Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
			move += Vector3(-1, 0, -1)
		if Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN):
			move += Vector3(1, 0, 1)
		if Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT):
			move += Vector3(-1, 0, 1)
		if Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT):
			move += Vector3(1, 0, -1)
		var ground := Vector3(hero.position.x, 0, hero.position.z)
		var before := ground
		if move != Vector3.ZERO:
			has_target = false
			ground += move.normalized() * speed * delta
		elif has_target:
			var to := target - ground
			to.y = 0
			var step := speed * delta
			if to.length() <= step:
				ground = Vector3(target.x, 0, target.z)
				has_target = false
			else:
				ground += to.normalized() * step
		ground.x = clamp(ground.x, -HALF + 1.0, HALF - 1.0)
		ground.z = clamp(ground.z, -HALF + 1.0, HALF - 1.0)
		# Colisão: se o passo entra numa parede, tenta escorregar por um dos eixos; se não dá, para (como no jogo, #133).
		# Quem já está dentro de uma forma (chegou pelo atalho de teclado) pode sair andando.
		bumped = false
		if ground != before and _free(before) and not _free(ground):
			if _free(Vector3(ground.x, 0, before.z)):
				ground = Vector3(ground.x, 0, before.z)
			elif _free(Vector3(before.x, 0, ground.z)):
				ground = Vector3(before.x, 0, ground.z)
			else:
				ground = before
				has_target = false
			bumped = true
		hero.position = ground + Vector3(0, HERO_HEIGHT / 2.0, 0)
		camera.position = ground + CAMERA_OFFSET * zoom
		camera.look_at(ground + Vector3(0, 1.0, 0))

		var tx := int(floor((ground.x + HALF) / TILE))
		var ty := int(floor((-ground.z + HALF) / TILE))
		var text := "LORENCIA NOVA - passeio de teste (não é o jogo: sem monstros; o herói de teste para nas paredes)\n"
		text += "Andar: clique no chão ou W A S D      Correr: segure Shift      Zoom: roda do mouse      Ver a colisão: C      Sair: Esc\n"
		text += "Ir direto:  "
		for i in PLACES.size():
			text += "%d %s   " % [i + 1, PLACES[i][1]]
			if i == 3:
				text += "
                 "
		text += "\nPosição no mapa: (%d, %d)      %d quadros por segundo%s" % [tx, ty, int(Engine.get_frames_per_second()),
			"      PAREDE" if bumped else ""]
		label.text = text

		if test_photo != "":
			frames += 1
			if frames == 60:
				await RenderingServer.frame_post_draw
				get_viewport().get_texture().get_image().save_jpg(test_photo, 0.88)
				print("passeio: foto gravada em %s, %d quadros por segundo" % [test_photo, int(Engine.get_frames_per_second())])
				get_tree().quit()
