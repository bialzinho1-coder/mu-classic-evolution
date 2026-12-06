extends SceneTree
## Rodada #167: fotografa o Hanzo forjando DENTRO do jogo (a cena Game.tscn, offline, com o C# do cliente), pela
## câmera do jogo, em instantes escolhidos do ciclo "Work". Serve de prova da animação, da posição da bigorna e das
## faíscas. Não liga no servidor e não muda nada.
## Uso (sempre com timeout, a partir de uma cópia compilada do cliente, nunca do jogo aberto do Diretor):
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- <pasta das fotos> [x,y do herói em tiles] --lorencia-nova
## Cada foto sai inteira (hanzo_forja_jogo_<nome>.jpg); o recorte ampliado é feito depois, da mesma foto.

const TILE := 0.96
const HALF := 122.88
const HANZO := 1
# (nome, instante da animação, batida, quadros de espera), em segundos do ciclo de 4,0 s. Sem batida (-1) a animação
# é parada no instante pedido. Com batida, ela roda desde um pouco antes até passar da batida (é o C# do jogo que
# solta as faíscas nessa passagem), para ali e a foto espera alguns quadros com as faíscas no ar.
const SHOTS := [
	["1_alto", 0.73, -1.0, 3],           # martelo no alto (quadro 17,5)
	["2_descendo", 0.95, -1.0, 3],       # no meio da descida (quadro 22,8)
	["3_batida", 0.985, 1.0, 2],         # batida do quadro 24 (1,00 s): martelo na peça, faíscas saindo
	["4_faiscas", 1.735, 1.75, 5],       # terceira batida (1,75 s): faíscas no ar
	["5_pausa_levanta", 2.46, -1.0, 3],  # levanta a peça para olhar
	["6_pausa_vira", 2.75, -1.0, 3],     # vira a peça
]

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	if args.is_empty():
		print("uso: -- <pasta das fotos> [x,y do herói] --lorencia-nova")
		quit(1)
		return
	var out_dir: String = args[0]
	var hero: PackedStringArray = (String(args[1]) if args.size() > 1 else "118.6,140.9").split(",")
	DirAccess.make_dir_recursive_absolute(out_dir)
	Engine.max_fps = 60
	var game: Node = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	for f in 240:
		await process_frame
	var player: Node3D = game.get_node("Player")
	player.global_position = Vector3(float(hero[0]) * TILE - HALF, 0.1, -(float(hero[1]) * TILE - HALF))
	for f in 120:
		await process_frame
	var npc: Node3D = null
	for c in game.get_children():
		if c.has_meta("npc") and int(c.get_meta("npc")) == HANZO:
			npc = c
	if npc == null:
		print("ERRO: o Hanzo não está na cena")
		quit(1)
		return
	var visual: Node3D = npc.get_node("Visual")
	var anim: AnimationPlayer = npc.find_child("AnimationPlayer", true, false)
	var blade := npc.find_children("Lamina*", "MeshInstance3D", true, false)
	print("hanzo: raiz=%s desenho=%s giro=%.1f animacoes=%s tocando=%s duracao=%.3f laminas=%d visivel=%s faiscas=%s clarao=%s" % [
		str(npc.global_position), str(visual.global_position), rad_to_deg(visual.rotation.y), str(anim.get_animation_list()),
		anim.current_animation, anim.current_animation_length, blade.size(), str(blade[0].visible) if blade.size() > 0 else "-",
		str(npc.get_node_or_null("Faiscas") != null), str(npc.get_node_or_null("Clarao") != null)])
	var shape: CollisionShape3D = null
	for c in npc.get_children():
		if c is CollisionShape3D:
			shape = c
	print("hanzo: corpo de clique em %s" % str(shape.global_position))
	# a bigorna do cenário e o ponto da batida, no mundo: a mesa fica em y = 0,95 m no centro da peça
	var anvil: Node3D = null
	for n in game.find_children("*bigorna_trabalho*", "Node3D", true, false):
		anvil = n
	var sparks: Node3D = npc.get_node_or_null("Faiscas")
	if anvil != null and sparks != null:
		var d: Vector3 = sparks.global_position - anvil.global_position
		print("bigorna em %s; ponto da batida em %s; do centro da mesa: %.3f m no chão, %.3f m acima da mesa (a mesa tem 0,16 x 0,36 m; a lâmina tem 0,014 m)" % [
			str(anvil.global_position), str(sparks.global_position), Vector2(d.x, d.z).length(), d.y - 0.95])
	else:
		print("bigorna do cenário não achada pelo nome (o cenário pode juntar as malhas); ponto da batida em %s" % (str(sparks.global_position) if sparks != null else "-"))
	# o osso da mão direita no instante da batida, para conferir com o Blender (pulso a 1,15 m, 0,26 m à frente)
	var skeleton: Skeleton3D = npc.find_child("Skeleton3D", true, false)
	var hand := -1
	for i in skeleton.get_bone_count():
		if skeleton.get_bone_name(i).ends_with("RightHand"):
			hand = i
	# pular para trás no ciclo conta como dar a volta e solta faíscas: o primeiro pulo é feito antes, e elas somem
	anim.speed_scale = 0.0
	anim.seek(SHOTS[0][1] - 0.02, true)
	for f in 45:
		await process_frame
	for shot in SHOTS:
		for f in 40:        # as faíscas da foto anterior somem antes da próxima
			await process_frame
		anim.speed_scale = 0.0 if shot[2] < 0.0 else 1.0
		anim.seek(shot[1], true)
		var guard := 0
		while shot[2] >= 0.0 and anim.current_animation_position < shot[2] and guard < 60:
			await process_frame
			guard += 1
		anim.speed_scale = 0.0
		for f in int(shot[3]):
			await process_frame
		await RenderingServer.frame_post_draw
		var path := "%s/hanzo_forja_jogo_%s.jpg" % [out_dir, shot[0]]
		root.get_texture().get_image().save_jpg(path, 0.9)
		var wrist: Vector3 = visual.global_transform.affine_inverse() * (skeleton.global_transform * skeleton.get_bone_global_pose(hand).origin)
		var p := (sparks as CPUParticles3D)
		print("foto=%s instante=%.3f pulso_direito_no_modelo=(%.3f, %.3f, %.3f) faiscas_emitindo=%s clarao=%.2f" % [
			path, anim.current_animation_position, wrist.x, wrist.y, wrist.z, str(p.emitting) if p != null else "-",
			(npc.get_node("Clarao") as OmniLight3D).light_energy if npc.get_node_or_null("Clarao") != null else -1.0])
	anim.speed_scale = 1.0
	# o Hanzo na tela, para o recorte
	var camera: Camera3D = game.get_node("Camera3D")
	var c2 := camera.unproject_position(visual.global_position + Vector3(0, 1.0, 0))
	print("recorte: hanzo_na_tela=(%.0f, %.0f) camera=%s fov=%.1f" % [c2.x, c2.y, str(camera.global_position - player.global_position), camera.fov])
	quit()
