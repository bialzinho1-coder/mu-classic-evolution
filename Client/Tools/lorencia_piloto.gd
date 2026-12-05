extends RefCounted
## Decisão #143, etapa 6 (integração): monta a cena de teste do piloto de Lorencia.
## É o bloqueio da planta aprovada, com o fosso rebaixado (decisão #141), sem os volumes das peças que já têm modelo,
## e com os modelos ajustados nos seus lugares. Não é o cenário do jogo: serve para a foto de aprovação.
## Uso: load("res://Tools/lorencia_piloto.gd").build("res://Assets/Environment/Lorencia/piloto.json")

const TILE := 0.96
const HALF := 122.88
const WATER_Y := -1.6
const MIN_WALL := 1.8
const TREE_RANGE := 40.0  # além disto a árvore não é desenhada nem faz sombra: a câmera do jogo não chega a ver tão longe
const BLOCKOUT := "res://Assets/Environment/Lorencia/bloqueio.json"
const COLORS := {
	"grama": Color("4D6B33"), "calcamento": Color("5C574F"), "muralha": Color("787369"), "construcao": Color("CCBDA1"),
	"telhado": Color("A14029"), "peca": Color("6E4729"), "fonte": Color("8A857B"), "agua": Color("264F6B"),
	"parapeito": Color("6B665D"), "margem": Color("5A554C"),
}

static func build(layout_path: String) -> Node3D:
	var layout: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(layout_path))
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(BLOCKOUT))
	var root := Node3D.new()
	root.name = "Lorencia"
	var tools := {}
	var skip_ids: Array = layout.get("sem_volumes", [])
	var holes: Array = layout.get("sem_chao", [])  # retângulos de tiles em que a própria peça traz o piso (a ponte)

	# Onde não há chão: o fosso (a faixa em volta da cidade) e os retângulos que as peças ocupam.
	var open := {}
	for v in data["volumes"]:
		if v["tipo"] == "entorno":
			_mark(open, v["tiles"])
	for r in holes:
		_mark(open, r)
	var paved := {}
	for r in data["chao_cidade"]:
		_mark(paved, r)

	var win: Array = data["janela"]
	for ty in range(int(win[1]), int(win[3]) + 1):
		for tx in range(int(win[0]), int(win[2]) + 1):
			var cell := Vector2i(tx, ty)
			if open.has(cell):
				continue
			var x0 := tx * TILE - HALF
			var x1 := x0 + TILE
			var z1 := -(ty * TILE - HALF)
			var z0 := z1 - TILE
			_quad(tools, "calcamento" if paved.has(cell) else "grama",
				Vector3(x0, 0, z0), Vector3(x1, 0, z0), Vector3(x1, 0, z1), Vector3(x0, 0, z1), Vector3.UP)
			# margem: parede vertical onde o chão encosta no fosso
			if open.has(cell + Vector2i(1, 0)):
				_quad(tools, "margem", Vector3(x1, 0, z0), Vector3(x1, 0, z1), Vector3(x1, WATER_Y, z1), Vector3(x1, WATER_Y, z0), Vector3.RIGHT)
			if open.has(cell + Vector2i(-1, 0)):
				_quad(tools, "margem", Vector3(x0, 0, z0), Vector3(x0, 0, z1), Vector3(x0, WATER_Y, z1), Vector3(x0, WATER_Y, z0), Vector3.LEFT)
			if open.has(cell + Vector2i(0, 1)):
				_quad(tools, "margem", Vector3(x0, 0, z0), Vector3(x1, 0, z0), Vector3(x1, WATER_Y, z0), Vector3(x0, WATER_Y, z0), Vector3.FORWARD)
			if open.has(cell + Vector2i(0, -1)):
				_quad(tools, "margem", Vector3(x0, 0, z1), Vector3(x1, 0, z1), Vector3(x1, WATER_Y, z1), Vector3(x0, WATER_Y, z1), Vector3.BACK)

	# Grama fora da janela e a água por baixo de tudo.
	var wx0 := float(win[0]) * TILE - HALF
	var wx1 := (float(win[2]) + 1.0) * TILE - HALF
	var wz1 := -(float(win[1]) * TILE - HALF)
	var wz0 := -((float(win[3]) + 1.0) * TILE - HALF)
	_quad(tools, "grama", Vector3(-HALF, 0, -HALF), Vector3(wx0, 0, -HALF), Vector3(wx0, 0, HALF), Vector3(-HALF, 0, HALF), Vector3.UP)
	_quad(tools, "grama", Vector3(wx1, 0, -HALF), Vector3(HALF, 0, -HALF), Vector3(HALF, 0, HALF), Vector3(wx1, 0, HALF), Vector3.UP)
	_quad(tools, "grama", Vector3(wx0, 0, -HALF), Vector3(wx1, 0, -HALF), Vector3(wx1, 0, wz0), Vector3(wx0, 0, wz0), Vector3.UP)
	_quad(tools, "grama", Vector3(wx0, 0, wz1), Vector3(wx1, 0, wz1), Vector3(wx1, 0, HALF), Vector3(wx0, 0, HALF), Vector3.UP)
	_quad(tools, "agua", Vector3(wx0, WATER_Y, wz0), Vector3(wx1, WATER_Y, wz0), Vector3(wx1, WATER_Y, wz1), Vector3(wx0, WATER_Y, wz1), Vector3.UP)

	# Volumes do bloqueio que ainda não têm modelo.
	for v in data["volumes"]:
		var kind: String = v["tipo"]
		if kind == "entorno" or skip_ids.has(v["id"]) or _inside_any(holes, v["tiles"]):
			continue
		var a := _corner(v["tiles"][0], v["tiles"][3] + 1)
		var b := _corner(v["tiles"][2] + 1, v["tiles"][1])
		var h: float = v["altura"]
		_box(tools, "fonte" if kind == "fonte" else kind, Vector3(a.x, 0, a.z), Vector3(b.x, h, b.z))
		if kind == "construcao":
			_box(tools, "telhado", Vector3(a.x - 0.2, h, a.z - 0.2), Vector3(b.x + 0.2, h + 0.35, b.z + 0.2))

	for key in tools:
		var st: SurfaceTool = tools[key]
		var mat := StandardMaterial3D.new()
		mat.albedo_color = COLORS[key]
		mat.roughness = 0.2 if key == "agua" else 0.95
		mat.cull_mode = BaseMaterial3D.CULL_DISABLED
		st.set_material(mat)
		var node := MeshInstance3D.new()
		node.name = "Blq" + key.capitalize()
		node.mesh = st.commit()
		root.add_child(node)

	# As peças do piloto, já na medida (Tools/Lorencia/ajustar_prop.py). Posição em tiles contínuos: inteiro = canto do tile.
	for p in layout.get("pecas", []):
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		var err := doc.append_from_file(ProjectSettings.globalize_path(p["arquivo"]), state)
		if err != OK:
			push_error("piloto: não abriu %s (erro %d)" % [p["arquivo"], err])
			continue
		var prop: Node3D = doc.generate_scene(state)
		prop.name = p["nome"]
		prop.position = Vector3(float(p["tile"][0]) * TILE - HALF, float(p.get("y", 0.0)), -(float(p["tile"][1]) * TILE - HALF))
		prop.rotation_degrees = Vector3(0, float(p.get("giro", 0.0)), 0)
		root.add_child(prop)

	# As árvores do mapa (Tools/Lorencia/extrair_arvores.py): um modelo por tipo, repetido em cada lugar.
	# Um nó por árvore, para a câmera descartar as que estão fora da tela.
	if layout.has("arvores"):
		var trees: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(layout["arvores"]))
		var models := []
		for t in trees["tipos"]:
			models.append(_meshes(t["arquivo"]))
		var grove := Node3D.new()
		grove.name = "Arvores"
		root.add_child(grove)
		for a in trees["arvores"]:
			var place := Transform3D(Basis(Vector3.UP, deg_to_rad(float(a[3]))).scaled(Vector3.ONE * float(a[4])),
				Vector3(float(a[1]) * TILE - HALF, 0, -(float(a[2]) * TILE - HALF)))
			for m in models[int(a[0])]:
				var node := MeshInstance3D.new()
				node.mesh = m[0]
				node.transform = place * m[1]
				node.visibility_range_end = TREE_RANGE
				grove.add_child(node)
	return root

## As malhas de um GLB, cada uma com a sua posição dentro do modelo.
static func _meshes(path: String) -> Array:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(ProjectSettings.globalize_path(path), state) != OK:
		push_error("piloto: não abriu %s" % path)
		return []
	var scene: Node3D = doc.generate_scene(state)
	var found := []
	var stack: Array = [[scene, Transform3D()]]
	while not stack.is_empty():
		var item: Array = stack.pop_back()
		var node: Node = item[0]
		var xf: Transform3D = item[1]
		if node is Node3D:
			xf = xf * (node as Node3D).transform
		if node is MeshInstance3D:
			found.append([(node as MeshInstance3D).mesh, xf])
		for child in node.get_children():
			stack.append([child, xf])
	scene.free()
	return found

static func _mark(cells: Dictionary, r: Array) -> void:
	for ty in range(int(r[1]), int(r[3]) + 1):
		for tx in range(int(r[0]), int(r[2]) + 1):
			cells[Vector2i(tx, ty)] = true

static func _inside_any(rects: Array, t: Array) -> bool:
	for r in rects:
		if t[0] >= r[0] and t[2] <= r[2] and t[1] >= r[1] and t[3] <= r[3]:
			return true
	return false

static func _corner(tx: float, ty: float) -> Vector3:
	return Vector3(tx * TILE - HALF, 0, -(ty * TILE - HALF))

static func _tool(tools: Dictionary, key: String) -> SurfaceTool:
	if not tools.has(key):
		var st := SurfaceTool.new()
		st.begin(Mesh.PRIMITIVE_TRIANGLES)
		tools[key] = st
	return tools[key]

static func _quad(tools: Dictionary, key: String, a: Vector3, b: Vector3, c: Vector3, d: Vector3, n: Vector3) -> void:
	var st := _tool(tools, key)
	for v in [a, b, c, a, c, d]:
		st.set_normal(n)
		st.add_vertex(v)

static func _box(tools: Dictionary, key: String, lo: Vector3, hi: Vector3) -> void:
	var mn := Vector3(min(lo.x, hi.x), min(lo.y, hi.y), min(lo.z, hi.z))
	var mx := Vector3(max(lo.x, hi.x), max(lo.y, hi.y), max(lo.z, hi.z))
	var box := BoxMesh.new()
	box.size = mx - mn
	_tool(tools, key).append_from(box, 0, Transform3D(Basis(), (mn + mx) / 2.0))
