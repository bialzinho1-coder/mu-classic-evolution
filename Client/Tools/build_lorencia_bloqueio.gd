extends SceneTree
## Decisão #139, etapa 1 (bloqueio espacial): monta a cidade de Lorencia da planta aprovada só com volumes simples,
## a partir de Assets/Environment/Lorencia/bloqueio.json (gerado por Tools/Lorencia/extrair_bloqueio.py).
## Não é o cenário do jogo: serve para conferir medidas e leitura na câmera antes de modelar qualquer coisa.
## Uso: godot --headless --path Client --script res://Tools/build_lorencia_bloqueio.gd

const TILE := 0.96
const HALF := 122.88  # metade do mapa (128 tiles)
const SRC := "res://Assets/Environment/Lorencia/bloqueio.json"
const OUT := "res://Assets/Environment/Lorencia/lorencia_bloqueio.scn"
const MIN_WALL := 1.8  # colisão do chão até aqui, no mínimo: é a faixa que o gerador da grade de paredes testa

# Cores da paleta da direção de arte (LORENCIA_ART_DIRECTION.md, seção 6).
const COLORS := {
	"grama": Color("4D6B33"), "calcamento": Color("5C574F"), "muralha": Color("787369"), "construcao": Color("CCBDA1"),
	"telhado": Color("A14029"), "peca": Color("6E4729"), "fonte": Color("8A857B"), "agua": Color("264F6B"),
	"parapeito": Color("6B665D"), "entorno": Color("2F5560"),
}

var _tools := {}

func _initialize() -> void:
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(SRC))
	var root := Node3D.new()
	root.name = "Lorencia"
	var body := StaticBody3D.new()
	body.name = "Colisao"
	root.add_child(body)
	body.owner = root

	# Chão: o mapa inteiro em grama, plano, na altura zero (contrato do jogo), com uma caixa de colisão por baixo.
	_box("grama", Vector3(-HALF, -0.2, -HALF), Vector3(HALF, 0.0, HALF))
	_collider(body, root, Vector3(-HALF, -0.2, -HALF), Vector3(HALF, 0.0, HALF))
	for r in data["chao_cidade"]:
		_flat("calcamento", r, 0.02)

	var count := 0
	for v in data["volumes"]:
		var kind: String = v["tipo"]
		var a := _corner(v["tiles"][0], v["tiles"][3] + 1)
		var b := _corner(v["tiles"][2] + 1, v["tiles"][1])
		var h: float = v["altura"]
		if kind == "entorno":
			_flat("entorno", v["tiles"], 0.03)
		elif kind == "fonte":
			_box("fonte", Vector3(a.x, 0, a.z), Vector3(b.x, h, b.z))
			_box("agua", Vector3(a.x + 0.4, h, a.z + 0.4), Vector3(b.x - 0.4, h + 0.03, b.z - 0.4))
			var c := (a + b) / 2.0
			_box("fonte", Vector3(c.x - 0.35, 0, c.z - 0.35), Vector3(c.x + 0.35, 2.2, c.z + 0.35))
			_box("fonte", Vector3(c.x - 0.9, 1.5, c.z - 0.9), Vector3(c.x + 0.9, 1.7, c.z + 0.9))
		else:
			_box(kind, Vector3(a.x, 0, a.z), Vector3(b.x, h, b.z))
			if kind == "construcao":  # tampa na cor da telha, para o volume se ler como prédio na câmera do jogo
				_box("telhado", Vector3(a.x - 0.2, h, a.z - 0.2), Vector3(b.x + 0.2, h + 0.35, b.z + 0.2))
		_collider(body, root, Vector3(a.x, 0, a.z), Vector3(b.x, max(h, MIN_WALL), b.z))
		count += 1

	for key in _tools:
		var st: SurfaceTool = _tools[key]
		var mat := StandardMaterial3D.new()
		mat.albedo_color = COLORS[key]
		mat.roughness = 0.95
		st.set_material(mat)
		var node := MeshInstance3D.new()
		node.name = "Blq" + key.capitalize()
		node.mesh = st.commit()
		root.add_child(node)
		node.owner = root

	var packed := PackedScene.new()
	packed.pack(root)
	var err := ResourceSaver.save(packed, OUT)
	print("bloqueio: %d volumes, %d malhas, erro %d -> %s" % [count, _tools.size(), err, OUT])
	root.free()
	quit()

## Canto de um tile no mundo: x do mapa no +X, y do mapa no -Z (decisão #117).
func _corner(tx: float, ty: float) -> Vector3:
	return Vector3(tx * TILE - HALF, 0, -(ty * TILE - HALF))

func _tool(key: String) -> SurfaceTool:
	if not _tools.has(key):
		var st := SurfaceTool.new()
		st.begin(Mesh.PRIMITIVE_TRIANGLES)
		_tools[key] = st
	return _tools[key]

func _box(key: String, lo: Vector3, hi: Vector3) -> void:
	var mn := Vector3(min(lo.x, hi.x), min(lo.y, hi.y), min(lo.z, hi.z))
	var mx := Vector3(max(lo.x, hi.x), max(lo.y, hi.y), max(lo.z, hi.z))
	var box := BoxMesh.new()
	box.size = mx - mn
	_tool(key).append_from(box, 0, Transform3D(Basis(), (mn + mx) / 2.0))

func _flat(key: String, tiles: Array, y: float) -> void:
	var a := _corner(tiles[0], tiles[3] + 1)
	var b := _corner(tiles[2] + 1, tiles[1])
	_box(key, Vector3(a.x, y - 0.02, a.z), Vector3(b.x, y, b.z))

func _collider(body: StaticBody3D, root: Node, lo: Vector3, hi: Vector3) -> void:
	var mn := Vector3(min(lo.x, hi.x), min(lo.y, hi.y), min(lo.z, hi.z))
	var mx := Vector3(max(lo.x, hi.x), max(lo.y, hi.y), max(lo.z, hi.z))
	var shape := BoxShape3D.new()
	shape.size = mx - mn
	var node := CollisionShape3D.new()
	node.shape = shape
	node.position = (mn + mx) / 2.0
	body.add_child(node)
	node.owner = root
