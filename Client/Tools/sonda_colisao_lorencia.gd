extends SceneTree
## Sonda da colisão de Lorencia (decisão #155): monta a cena do piloto e pergunta se o corpo do herói cabe em alguns pontos conhecidos.
## Não abre janela nem muda nada. Sai dizendo quantos pontos ficaram fora do esperado.
## Uso: godot --path Client --headless --script res://Tools/sonda_colisao_lorencia.gd
const TILE := 0.96
const HALF := 122.88
var n := 0
var root3: Node3D
func _initialize() -> void:
	root3 = load("res://Tools/lorencia_piloto.gd").build("res://Assets/Environment/Lorencia/piloto.json", false)
	root.add_child(root3)
func _physics_process(_d: float) -> bool:
	n += 1
	if n < 4:
		return false
	var probe := PhysicsShapeQueryParameters3D.new()
	var c := CylinderShape3D.new()
	c.radius = 0.3
	c.height = 1.0
	probe.shape = c
	probe.collide_with_areas = false
	var pts := [["patio da loja (119.5,112.5)", 119.5, 112.5, true], ["abertura da grade (121.5,113.0)", 121.5, 113.0, true],
		["torre da loja (115.5,112.5)", 115.5, 112.5, false], ["muro leste (121.5,110.5)", 121.5, 110.5, false],
		["rua a leste (123.5,113.0)", 123.5, 113.0, true], ["meio da ponte sul (134.0,97.0)", 134.0, 97.0, true],
		["parapeito da ponte (131.5,97.0)", 131.5, 97.0, false], ["fosso ao lado da ponte (128.5,97.0)", 128.5, 97.0, false],
		["dentro da fonte (141.0,128.0)", 141.0, 128.0, false], ["ao lado da fonte (144.5,128.0)", 144.5, 128.0, true],
		# Lugares da decisão #165 (pedido do crítico): os móveis não têm colisão própria, vale a grade.
		["patio do bar (124.5,126.5)", 124.5, 126.5, true], ["mesa do patio do bar (125.0,122.5)", 125.0, 122.5, false],
		["balcao do bar (124.5,134.5)", 124.5, 134.5, false], ["passagem da porta do bar (128.5,134.5)", 128.5, 134.5, true],
		["mureta do bar onde fica o Treinador (128.5,120.5)", 128.5, 120.5, false],
		["patio do bau sul (148.5,112.5)", 148.5, 112.5, true], ["estrado do bau sul (152.0,113.5)", 152.0, 113.5, false],
		["nicho do guardiao norte (148.0,145.5)", 148.0, 145.5, true], ["bancada do bau norte (143.0,141.5)", 143.0, 141.5, false],
		["banca norte da praca (148.0,131.0)", 148.0, 131.0, false], ["rua entre as bancas (148.0,128.0)", 148.0, 128.0, true],
		["carga da praca (136.0,122.5)", 136.0, 122.5, false]]
	var trees: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://Assets/Environment/Lorencia/arvores.json"))
	for k in [0, 200, 500]:
		var t: Array = trees["arvores"][k]
		pts.append(["tronco da arvore %d (%.2f,%.2f)" % [k, t[1], t[2]], float(t[1]), float(t[2]), false])
	var space := root3.get_world_3d().direct_space_state
	var bad := 0
	for p in pts:
		probe.transform = Transform3D(Basis(), Vector3(p[1] * TILE - HALF, 0.9, -(p[2] * TILE - HALF)))
		var free := space.intersect_shape(probe, 1).is_empty()
		if free != p[3]:
			bad += 1
		print("%-42s %s%s" % [p[0], "livre" if free else "PAREDE", "" if free == p[3] else "   <-- ERRADO"])
	print("sonda: %d ponto(s) fora do esperado" % bad)
	quit()
	return true
