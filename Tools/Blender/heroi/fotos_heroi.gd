extends SceneTree
## Rodada 168: fotografa e filma um heroi (.glb lido direto do arquivo, sem importar) em varias vistas de uma vez:
## frente, costas, perfil (lado da arma), perfil_esq, tras34 e tras34_esq (tres quartos de tras), cima, a camera do
## jogo (jogo, jogo_perto) e a mao da arma de perto (mao, mao2, mao3, mao4).
## O modelo recebe o mesmo ajuste do jogo (gira -90 graus, escala 1,8). Nao abre a cena do jogo nem liga no servidor:
## serve para conferir pose e movimento rapido. A prova DENTRO do jogo e outro script (jogo_heroi.gd).
## Uso (a partir da copia de teste, sempre com timeout):
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- <pedido.json>
## pedido.json: {"glb": caminho, "saida": pasta, "armadura": true|false, "arma": true|false, "vistas": [...],
##   "azimute_jogo": graus (0 = heroi de frente para a camera do jogo), "tomadas": [ ... ]}
## tomada de fotos : {"nome": "idle", "clipe": "Idle", "tempos": [0, 0.5, ...]}
## tomada de filme : {"nome": "walk", "seq": [{"clipe": "Walk", "dur": 2.0, "vel": 1.257, "chao": 2.2, "mistura": 0.22}, ...], "fps": 30}
##   vel = velocidade do clipe (a mesma conta do jogo); chao = m/s com que o chao corre para tras (o heroi fica no centro).
## Cada quadro sai como <saida>/<nome>_<nnn>.png (1600x900, as vistas lado a lado); os videos e folhas sao montados
## depois por montar_provas.py.
## Armas por tipo (2026-12-07): "arma_direita": .glb de arma pronta (quadro da espada do heroi) no lugar da malha da
## espada; "arma_direita_matriz": matriz local 4x4 (linhas) que troca o encaixe do no Weapon_* (espadao: pegadas.json,
## duas_maos_direita); "arma_esquerda" + "arma_esquerda_matriz": arma presa ao osso LeftHand (pegadas.json,
## uma_mao_esquerda). Vistas novas: mao_esq, mao_esq2 (a mao esquerda de perto).

const LOOPS := ["Idle", "Walk", "Run", "IdleDual", "WalkDual", "RunDual", "Idle2H", "Walk2H", "Run2H"]

var req := {}
var hero: Node3D
var anim: AnimationPlayer
var skel: Skeleton3D
var hand_bone := -1
var hand_bone_l := -1
var floor_mat: ShaderMaterial
var cams := {}
var views: Array = []
var ground_shift := 0.0

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() < 1:
		print("uso: -- <pedido.json>")
		quit(1)
		return
	req = JSON.parse_string(FileAccess.get_file_as_string(args[0]))
	DirAccess.make_dir_recursive_absolute(req["saida"])
	views = req.get("vistas", ["frente", "perfil", "jogo", "mao"])
	_build_world()
	if not _load_hero():
		quit(1)
		return
	_build_views()
	for i in 6:
		await process_frame
	for take in req["tomadas"]:
		if take.has("tempos"):
			await _stills(take)
		else:
			await _film(take)
	print("FIM")
	quit()

func _build_world() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.30, 0.34, 0.40)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.75, 0.78, 0.85)
	env.ambient_light_energy = 0.4
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	var we := WorldEnvironment.new()
	we.environment = env
	root.add_child(we)
	var sun := DirectionalLight3D.new()
	sun.transform = Transform3D(Basis(Vector3(0.866, 0, -0.5), Vector3(-0.383, 0.643, -0.663), Vector3(0.321, 0.766, 0.556)), Vector3(0, 30, 0))
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 30.0
	root.add_child(sun)
	var fill := DirectionalLight3D.new()
	fill.rotation_degrees = Vector3(-25, 160, 0)
	fill.light_energy = 0.35
	root.add_child(fill)
	var plane := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = Vector2(60, 60)
	plane.mesh = pm
	floor_mat = ShaderMaterial.new()
	var sh := Shader.new()
	sh.code = """shader_type spatial;
uniform float shift = 0.0;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec2 p = vec2(wp.x, wp.z + shift) * 2.0;
	float c = mod(floor(p.x) + floor(p.y), 2.0);
	vec2 q = vec2(wp.x, wp.z + shift);
	float line = step(0.985, fract(q.x)) + step(0.985, fract(q.y));
	ALBEDO = mix(vec3(0.20, 0.24, 0.18), vec3(0.27, 0.31, 0.24), c) + vec3(0.08) * clamp(line, 0.0, 1.0);
	ROUGHNESS = 1.0;
}"""
	floor_mat.shader = sh
	plane.material_override = floor_mat
	root.add_child(plane)

func _load_hero() -> bool:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(req["glb"], state) != OK:
		print("ERRO: nao li ", req["glb"])
		return false
	hero = doc.generate_scene(state) as Node3D
	hero.rotation_degrees = Vector3(0, -90, 0)
	hero.scale = Vector3.ONE * 1.8
	root.add_child(hero)
	anim = hero.find_child("AnimationPlayer", true, false) as AnimationPlayer
	skel = hero.find_children("*", "Skeleton3D", true, false)[0] as Skeleton3D
	hand_bone = skel.find_bone("mixamorig_RightHand")
	if hand_bone < 0:
		hand_bone = skel.find_bone("mixamorig:RightHand")
	hand_bone_l = skel.find_bone("mixamorig_LeftHand")
	if hand_bone_l < 0:
		hand_bone_l = skel.find_bone("mixamorig:LeftHand")
	anim.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	for n in anim.get_animation_list():
		anim.get_animation(n).loop_mode = Animation.LOOP_LINEAR if n in LOOPS else Animation.LOOP_NONE
	var armor: bool = req.get("armadura", false)
	var has_body := false
	for n in hero.find_children("Body_*", "", true, false):
		has_body = true
	for n in hero.find_children("*", "MeshInstance3D", true, false):
		var nm := String(n.name)
		if nm.begins_with("Body_"):
			n.visible = not armor
		elif nm.begins_with("Set"):
			var tier := nm.substr(3, 1)
			n.visible = (armor and tier == "1") if has_body else (tier == ("1" if armor else "0"))
		elif nm.begins_with("Weapon_"):
			n.visible = req.get("arma", true)
	_weapons()
	print("clipes: ", anim.get_animation_list(), " mao=", hand_bone)
	return true

func _xform(m: Array) -> Transform3D:
	return Transform3D(Basis(Vector3(m[0][0], m[1][0], m[2][0]), Vector3(m[0][1], m[1][1], m[2][1]), Vector3(m[0][2], m[1][2], m[2][2])), Vector3(m[0][3], m[1][3], m[2][3]))

func _load_weapon(path: String) -> Node3D:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(path, state) != OK:
		print("ERRO: nao li a arma ", path)
		return null
	return doc.generate_scene(state) as Node3D

func _weapons() -> void:
	var sword: Node3D = null
	for n in hero.find_children("Weapon_*", "", true, false):
		sword = n as Node3D
		break
	if sword == null:
		return
	print("espada do arquivo: ", sword.name, " pai ", sword.get_parent().get_class(), " encaixe ", sword.transform)
	if req.has("arma_direita_matriz"):
		sword.transform = _xform(req["arma_direita_matriz"])
	if req.has("arma_direita"):
		var w := _load_weapon(req["arma_direita"])
		if w != null and sword is MeshInstance3D:
			(sword as MeshInstance3D).mesh = null
			sword.add_child(w)
	if req.has("arma_esquerda"):
		var att := BoneAttachment3D.new()
		skel.add_child(att)
		att.bone_name = skel.get_bone_name(hand_bone_l)
		var holder := Node3D.new()
		holder.name = "Weapon_Esquerda"
		holder.transform = _xform(req["arma_esquerda_matriz"])
		att.add_child(holder)
		var wl := _load_weapon(req["arma_esquerda"])
		if wl != null:
			holder.add_child(wl)
		holder.visible = req.get("arma", true)

func _build_views() -> void:
	var n := views.size()
	var cols := 2 if n > 1 else 1
	if n > 4:
		cols = 3
	var rows := int(ceil(float(n) / cols))
	var size := Vector2i(root.size.x / cols, root.size.y / rows)
	for i in n:
		var c := SubViewportContainer.new()
		c.position = Vector2((i % cols) * size.x, (i / cols) * size.y)
		c.size = size
		var vp := SubViewport.new()
		vp.size = size
		vp.msaa_3d = Viewport.MSAA_4X
		vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
		c.add_child(vp)
		var cam := Camera3D.new()
		vp.add_child(cam)
		cam.current = true
		root.add_child(c)
		cams[views[i]] = cam
		var lab := Label.new()
		lab.text = views[i]
		lab.position = c.position + Vector2(8, 4)
		lab.add_theme_color_override("font_color", Color(1, 0.92, 0.6))
		root.add_child(lab)
	_place_cameras()

func _place_cameras() -> void:
	var base := hero.global_position
	for v in views:
		var cam: Camera3D = cams[v]
		match v:
			"frente":
				cam.fov = 26
				cam.global_position = base + Vector3(0, 1.0, 5.6)
				cam.look_at(base + Vector3(0, 0.95, 0))
			"costas":
				cam.fov = 26
				cam.global_position = base + Vector3(0, 1.0, -5.6)
				cam.look_at(base + Vector3(0, 0.95, 0))
			"tras34":                     # tres quartos de tras, do lado da arma
				cam.fov = 26
				cam.global_position = base + Vector3(-3.6, 1.5, -4.3)
				cam.look_at(base + Vector3(0, 0.95, 0))
			"tras34_esq":                 # tres quartos de tras, do lado do braco livre
				cam.fov = 26
				cam.global_position = base + Vector3(3.6, 1.5, -4.3)
				cam.look_at(base + Vector3(0, 0.95, 0))
			"perfil":
				cam.fov = 26
				cam.global_position = base + Vector3(-5.6, 1.0, 0)
				cam.look_at(base + Vector3(0, 0.95, 0))
			"perfil_esq":
				cam.fov = 26
				cam.global_position = base + Vector3(5.6, 1.0, 0)
				cam.look_at(base + Vector3(0, 0.95, 0))
			"cima":
				cam.fov = 26
				cam.global_position = base + Vector3(0, 6.5, 0.01)
				cam.look_at(base + Vector3(0, 0.9, 0))
			"jogo":
				var az := deg_to_rad(float(req.get("azimute_jogo", 25.0)))
				var flat := Vector3(sin(az), 0, cos(az))
				cam.fov = 45
				cam.global_position = base + Vector3(0, 1.0, 0) + flat * 6.5 + Vector3(0, 7.5, 0)
				cam.look_at(base + Vector3(0, 1.0, 0))
			"jogo_perto":
				var az2 := deg_to_rad(float(req.get("azimute_jogo", 25.0)))
				var flat2 := Vector3(sin(az2), 0, cos(az2))
				var pitch := deg_to_rad(12.0)
				var target := base + Vector3(0, 1.45, 0)
				cam.fov = 45
				cam.global_position = target + (flat2 * cos(pitch) + Vector3.UP * sin(pitch)) * (9.925 * 0.3)
				cam.look_at(target)
			"mao_esq", "mao_esq2":
				var hl := skel.global_transform * skel.get_bone_global_pose(hand_bone_l).origin
				cam.fov = float(req.get("fov_mao", 22))
				var offl := Vector3(0.75, 0.25, 0.95) if v == "mao_esq" else Vector3(0.95, 0.1, -0.55)
				cam.global_position = hl + offl
				cam.look_at(hl + Vector3(0, -0.05, 0))
			"mao", "mao2", "mao3", "mao4":
				var h := skel.global_transform * skel.get_bone_global_pose(hand_bone).origin
				cam.fov = float(req.get("fov_mao", 22))
				var off := Vector3(-0.75, 0.25, 0.95)
				if v == "mao2":
					off = Vector3(-0.95, 0.1, -0.55)
				elif v == "mao3":
					off = Vector3(0.25, -0.75, 0.9)
				elif v == "mao4":
					off = Vector3(0.9, 0.35, 0.5)
				cam.global_position = h + off
				cam.look_at(h + Vector3(0, -0.05, 0))

func _shot(path: String) -> void:
	floor_mat.set_shader_parameter("shift", ground_shift)
	_place_cameras()
	await process_frame
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(path)

func _stills(take: Dictionary) -> void:
	var clip: String = take["clipe"]
	if clip == "":                      # pose de descanso do esqueleto, sem animacao
		anim.stop()
		skel.reset_bone_poses()
	elif not anim.has_animation(clip):
		print("sem clipe ", clip)
		return
	else:
		anim.play(clip, 0.0)
	var k := 0
	for t in take["tempos"]:
		if clip != "":
			anim.seek(float(t), true)
		await _shot("%s/%s_%03d.png" % [req["saida"], take["nome"], k])
		k += 1
	print("fotos ", take["nome"], " ", k)

func _film(take: Dictionary) -> void:
	var fps := float(take.get("fps", 30))
	var k := 0
	ground_shift = 0.0
	var first := true
	for seg in take["seq"]:
		var clip: String = seg["clipe"]
		if not anim.has_animation(clip):
			print("sem clipe ", clip)
			continue
		var speed := float(seg.get("vel", 1.0))
		anim.play(clip, 0.0 if first else float(seg.get("mistura", 0.22)), speed)
		if seg.get("reinicia", true):
			anim.seek(0.0, true)
		first = false
		var frames := int(round(float(seg["dur"]) * fps))
		for i in frames:
			await _shot("%s/%s_%03d.png" % [req["saida"], take["nome"], k])
			k += 1
			anim.advance(1.0 / fps)
			ground_shift += float(seg.get("chao", 0.0)) / fps
	print("filme ", take["nome"], " ", k)
