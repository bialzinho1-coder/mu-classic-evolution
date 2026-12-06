extends SceneTree
## Exporta a Lorencia nova, montada pelo mesmo carregador do jogo (lorencia_piloto.gd), para um único .glb que o
## visualizador em three.js abre (Tools/Visualizador, decisão #166). O que sai é o que o jogo mostra, menos o que o
## formato não leva: fogo, água animada e partículas.
##
## Uso: godot --path Client -s Tools/exportar_lorencia_glb.gd -- <saida.glb> [qualidade 0..1] [tudo]
## Sem "tudo", fica só o que está dentro da janela da cidade (bloqueio.json, "janela") mais uma folga.

const LAYOUT := "res://Assets/Environment/Lorencia/piloto.json"
const BLOCKOUT := "res://Assets/Environment/Lorencia/bloqueio.json"
const TILE := 0.96
const HALF := 122.88
const MARGIN := 6.0  # tiles de folga em volta da janela da cidade

func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.is_empty():
		push_error("exportar: falta o caminho de saída")
		quit(1)
		return
	var out: String = args[0]
	var quality := 0.8
	var everything := false
	for i in range(1, args.size()):
		if args[i] == "tudo":
			everything = true
		elif String(args[i]).is_valid_float():
			quality = float(args[i])
	var scenery: Node3D = load("res://Tools/lorencia_piloto.gd").build(LAYOUT, false, true)  # chão liso: o .glb não leva shader
	root.add_child(scenery)
	var removed := 0
	if not everything:
		var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(BLOCKOUT))
		var w: Array = data["janela"]
		var x0 := (float(w[0]) - MARGIN) * TILE - HALF
		var x1 := (float(w[2]) + 1.0 + MARGIN) * TILE - HALF
		var z0 := -((float(w[3]) + 1.0 + MARGIN) * TILE - HALF)
		var z1 := -((float(w[1]) - MARGIN) * TILE - HALF)
		for group in scenery.get_children():
			for node in group.get_children():
				if node is Node3D:
					var p: Vector3 = (group as Node3D).transform * (node as Node3D).position if group is Node3D else (node as Node3D).position
					if p.x < x0 or p.x > x1 or p.z < z0 or p.z > z1:
						node.free()
						removed += 1
	var kept := 0
	for group in scenery.get_children():
		print("grupo=%s tipo=%s filhos=%d" % [group.name, group.get_class(), group.get_child_count()])
		kept += group.get_child_count()
	var doc := GLTFDocument.new()
	doc.image_format = "Lossy WebP"
	doc.lossy_quality = quality
	var state := GLTFState.new()
	var err := doc.append_from_scene(scenery, state)
	if err == OK:
		err = doc.write_to_filesystem(state, out)
	print("exportar: erro=%d fora_da_janela=%d nos=%d arquivo=%s" % [err, removed, kept, out])
	quit(0 if err == OK else 1)
