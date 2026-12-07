extends RefCounted
## Decisão #143, etapa 6 (integração): monta a cena de teste do piloto de Lorencia.
## É o bloqueio da planta aprovada, com o fosso rebaixado (decisão #141), sem os volumes das peças que já têm modelo,
## e com os modelos ajustados nos seus lugares. Não é o cenário do jogo: serve para a foto de aprovação.
## Uso: load("res://Tools/lorencia_piloto.gd").build("res://Assets/Environment/Lorencia/piloto.json")

const TILE := 0.96
const HALF := 122.88
const WATER_Y := -1.6
const GRASS_TONE := 1.7   # a grama pintada sai mais escura que a cor aprovada (#121); isto traz de volta (crítico, #167)
const TUFT_TONE := 1.45
const MIN_WALL := 1.8
const WALL := 1.8   # altura da colisão: a faixa que o gerador da grade de paredes do servidor testa
const TREE_RANGE := 40.0  # além disto a árvore não é desenhada nem faz sombra: a câmera do jogo não chega a ver tão longe
const THING_RANGE := 45.0  # o mesmo para móveis e objetos soltos (decisão #165)
const BLOCKOUT := "res://Assets/Environment/Lorencia/bloqueio.json"
const COLORS := {
	"grama": Color("4D6B33"), "calcamento": Color("5C574F"), "muralha": Color("787369"), "construcao": Color("CCBDA1"),
	"telhado": Color("A14029"), "peca": Color("6E4729"), "fonte": Color("8A857B"), "agua": Color("264F6B"),
	"parapeito": Color("6B665D"), "margem": Color("5A554C"), "sapata": Color("56524A"),
}

## show_collision: desenha a colisão em vermelho transparente (o nó "ColisaoVisivel" existe sempre; só muda se aparece).
## plain: o chão antigo, de cor lisa e água parada (para o exportador do visualizador, que não leva shader).
static func build(layout_path: String, show_collision := false, plain := false) -> Node3D:
	var layout: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(layout_path))
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(BLOCKOUT))
	var root := Node3D.new()
	root.name = "Lorencia"
	var tools := {}
	var skip_ids: Array = layout.get("sem_volumes", [])
	var holes: Array = layout.get("sem_chao", [])  # retângulos de tiles em que a própria peça traz o piso (a ponte)
	# Tipos de volume que já têm modelo por cima mas continuam valendo como colisão (a muralha: decisão #159).
	var no_draw: Array = layout.get("sem_desenho_tipos", [])
	# Volumes que têm objetos soltos por cima (decisão #164): o bloco não é desenhado, a colisão dele continua valendo.
	var no_draw_ids: Array = layout.get("sem_desenho", []).duplicate()
	# Os lugares (decisão #165): um arquivo por lugar (bar, casas do baú, ferraria), com a alvenaria dele em "pecas"
	# e os móveis e objetos em "objetos". Um lugar só esconde o DESENHO de um volume ("sem_desenho"); a colisão é
	# sempre a da grade (DEC-156), por isso "sem_volumes" e "sem_chao" são recusados em arquivo de lugar.
	var place_pieces: Array = []
	var place_things: Array = []
	for place_path in layout.get("lugares", []):
		var place: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(place_path))
		var place_name: String = place.get("lugar", String(place_path).get_file().get_basename())
		if place.has("sem_volumes") or place.has("sem_chao"):
			push_error("piloto: %s não pode ter sem_volumes nem sem_chao (apagariam a colisão da grade)" % place_path)
		for id in place.get("sem_desenho", []):
			if not no_draw_ids.has(id):
				no_draw_ids.append(id)
		for pp in place.get("pecas", []):
			place_pieces.append(pp)
		var count := 0
		for o in place.get("objetos", []):
			var entry: Dictionary = o.duplicate()
			if not entry.has("nome"):
				var model: String = entry["kit"] if entry.has("kit") else String(entry["arquivo"]).get_file().get_basename()
				entry["nome"] = "%s_%s_%d" % [place_name, model, count]
			count += 1
			entry["lugar"] = place_name
			place_things.append(entry)
	# Materiais do kit (nome começando por "lor_kit_"): o mesmo nome em arquivos diferentes vira um material só,
	# para as texturas de azulejo não subirem uma vez por lugar.
	var shared := {}
	var ring := {}
	if layout.has("muralha"):
		ring = JSON.parse_string(FileAccess.get_file_as_string(layout["muralha"]))
	# Onde o piso é o de uma ponte do anel (decisão #161): o chão não é desenhado e os volumes de dentro também não,
	# mas a colisão deles continua valendo (a colisão segue a grade).
	var ring_holes: Array = ring.get("sem_chao", [])

	# Onde não há chão: o fosso (a faixa em volta da cidade) e os retângulos que as peças ocupam.
	var open := {}
	for v in data["volumes"]:
		if v["tipo"] == "entorno":
			_mark(open, v["tiles"])
	for r in holes:
		_mark(open, r)
	for r in ring_holes:
		_mark(open, r)
	var paved := {}
	for r in data["chao_cidade"]:
		_mark(paved, r)

	# O terreno gerado (decisão #167, Tools/Lorencia/gerar_terreno.py): chão texturizado, fosso em rampa, água, mato.
	# Sem ele (ou com plain), fica o chão antigo de cor lisa, tile a tile.
	# MU_LORENCIA_CHAO_LISO=1 no ambiente: o chão antigo, para comparar o custo do terreno na mesma máquina.
	if OS.get_environment("MU_LORENCIA_CHAO_LISO") == "1":
		plain = true
	var terrain_path: String = "" if plain else String(layout.get("terreno", ""))
	var win: Array = data["janela"]
	for ty in range(int(win[1]), (int(win[3]) + 1) if terrain_path == "" else int(win[1])):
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
	if terrain_path == "":
		_quad(tools, "grama", Vector3(-HALF, 0, -HALF), Vector3(wx0, 0, -HALF), Vector3(wx0, 0, HALF), Vector3(-HALF, 0, HALF), Vector3.UP)
		_quad(tools, "grama", Vector3(wx1, 0, -HALF), Vector3(HALF, 0, -HALF), Vector3(HALF, 0, HALF), Vector3(wx1, 0, HALF), Vector3.UP)
		_quad(tools, "grama", Vector3(wx0, 0, -HALF), Vector3(wx1, 0, -HALF), Vector3(wx1, 0, wz0), Vector3(wx0, 0, wz0), Vector3.UP)
		_quad(tools, "grama", Vector3(wx0, 0, wz1), Vector3(wx1, 0, wz1), Vector3(wx1, 0, HALF), Vector3(wx0, 0, HALF), Vector3.UP)
		_quad(tools, "agua", Vector3(wx0, WATER_Y, wz0), Vector3(wx1, WATER_Y, wz0), Vector3(wx1, WATER_Y, wz1), Vector3(wx0, WATER_Y, wz1), Vector3.UP)
	else:
		_terrain(root, terrain_path)

	# Volumes do bloqueio que ainda não têm modelo.
	for v in data["volumes"]:
		var kind: String = v["tipo"]
		if kind == "entorno" or skip_ids.has(v["id"]) or no_draw.has(kind) or no_draw_ids.has(v["id"]) or _inside_any(holes, v["tiles"]) or _inside_any(ring_holes, v["tiles"]):
			continue
		var a := _corner(v["tiles"][0], v["tiles"][3] + 1)
		var b := _corner(v["tiles"][2] + 1, v["tiles"][1])
		var h: float = v["altura"]
		_box(tools, "fonte" if kind == "fonte" else kind, Vector3(a.x, 0, a.z), Vector3(b.x, h, b.z))
		if kind == "construcao":
			_box(tools, "telhado", Vector3(a.x - 0.2, h, a.z - 0.2), Vector3(b.x + 0.2, h + 0.35, b.z + 0.2))

	# Sapatas: a base de pedra de cada torre de portão, do fundo do fosso até o chão, para a torre não ficar no ar.
	# Cada uma é o contorno do pé da torre (pontos em tiles), um pouco encolhido: fica escondida debaixo dele.
	for s in ring.get("sapatas", []):
		var top: Array[Vector3] = []
		var mid := Vector3.ZERO
		for p in s:
			var c := _corner(p[0], p[1])
			top.append(Vector3(c.x, -0.04, c.z))
			mid += top[-1] / float(s.size())
		var down := Vector3(0, WATER_Y - 0.3 + 0.04, 0)
		for i in top.size():
			var a := top[i]
			var b := top[(i + 1) % top.size()]
			var n := (b - a).cross(Vector3.UP).normalized()
			if n.dot(a - mid) < 0.0:
				n = -n
			_quad(tools, "sapata", a, b, b + down, a + down, n)
			_quad(tools, "sapata", mid, a, b, b, Vector3.UP)

	for key in tools:
		var st: SurfaceTool = tools[key]
		var mat := StandardMaterial3D.new()
		mat.albedo_color = COLORS[key]
		mat.roughness = 0.2 if key == "agua" else 0.95
		mat.cull_mode = BaseMaterial3D.CULL_DISABLED
		if not plain and (key == "sapata" or key == "margem"):
			_stone(mat, Color(0.62, 0.6, 0.56))
		st.set_material(mat)
		var node := MeshInstance3D.new()
		node.name = "Blq" + key.capitalize()
		node.mesh = st.commit()
		root.add_child(node)

	# Colisão (decisão #155): formas cheias, do chão a WALL, seguindo a grade do mapa e não a casca dos modelos.
	# Chão; volumes do bloqueio que ainda não têm modelo; o fosso; as caixas de cada peça; um cilindro por tronco.
	var body := StaticBody3D.new()
	body.name = "Colisao"
	root.add_child(body)
	var red := SurfaceTool.new()
	red.begin(Mesh.PRIMITIVE_TRIANGLES)
	_solid(body, null, Vector3(-HALF, -0.2, -HALF), Vector3(HALF, 0.0, HALF))
	for v in data["volumes"]:
		var moat: bool = v["tipo"] == "entorno"
		if not moat and (skip_ids.has(v["id"]) or _inside_any(holes, v["tiles"])):
			continue
		var a := _corner(v["tiles"][0], v["tiles"][3] + 1)
		var b := _corner(v["tiles"][2] + 1, v["tiles"][1])
		_solid(body, red, Vector3(a.x, WATER_Y if moat else 0.0, a.z), Vector3(b.x, max(float(v["altura"]), WALL), b.z))

	# As peças do piloto, já na medida (Tools/Lorencia/ajustar_prop.py). Posição em tiles contínuos: inteiro = canto do tile.
	for p in layout.get("pecas", []) + place_pieces:
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		var err := doc.append_from_file(ProjectSettings.globalize_path(p["arquivo"]), state)
		if err != OK:
			push_error("piloto: não abriu %s (erro %d)" % [p["arquivo"], err])
			continue
		var prop: Node3D = doc.generate_scene(state)
		_share(prop, shared)
		prop.name = p["nome"]
		prop.position = Vector3(float(p["tile"][0]) * TILE - HALF, float(p.get("y", 0.0)), -(float(p["tile"][1]) * TILE - HALF))
		prop.rotation_degrees = Vector3(0, float(p.get("giro", 0.0)), 0)
		root.add_child(prop)
		_effects(prop, p["arquivo"])
		# as caixas da peça (<peça>.colisao.json, de Tools/Lorencia/gerar_colisao.py), no espaço dela
		var side: String = String(p["arquivo"]).get_basename() + ".colisao.json"
		if FileAccess.file_exists(side):
			if float(p.get("giro", 0.0)) != 0.0:
				push_error("piloto: %s está girada e a colisão em caixas não gira" % p["nome"])
			var col: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(side))
			var base: float = prop.position.y + float(col.get("piso", 0.0))
			for c in col.get("caixas", []):
				_solid(body, red, Vector3(prop.position.x + float(c[0]), base, prop.position.z + float(c[1])),
					Vector3(prop.position.x + float(c[2]), base + float(col.get("altura", WALL)), prop.position.z + float(c[3])))

	# Os objetos soltos (decisão #164): baú, carroça, cavalete. Um modelo por objeto, sem piso e sem parede, posto no
	# lugar em tiles contínuos, girado e com escala à vontade. Não têm colisão própria: a colisão é a da grade
	# (DEC-156), então cada um fica em tile que a grade bloqueia. Cada arquivo é aberto uma vez e repetido.
	# Móveis do kit (decisão #165): um arquivo só ("kit" em piloto.json) com um nó por móvel, feito no Blender com as
	# texturas das peças pagas. A entrada do objeto traz "kit": "<nome do nó>" no lugar de "arquivo".
	var all_things: Array = layout.get("objetos", []) + place_things
	if not all_things.is_empty():
		var things := Node3D.new()
		things.name = "Objetos"
		root.add_child(things)
		var opened := {}
		var kit: Dictionary = layout.get("kit", {})
		# Arranjos (decisão #165): o objeto é criado sozinho (um baú, um monte de moedas) e o arranjo (baú fechado embaixo,
		# aberto em cima, moedas dentro) é uma lista de partes com posição e giro próprios, reaproveitada em vários lugares.
		var arrangements: Dictionary = {}
		if layout.has("arranjos"):
			arrangements = JSON.parse_string(FileAccess.get_file_as_string(layout["arranjos"]))
		var by_place := {}
		for o in all_things:
			var thing: Node3D = null
			if o.has("arranjo"):
				if not arrangements.has(o["arranjo"]):
					push_error("piloto: não existe o arranjo %s (%s)" % [o["arranjo"], o["nome"]])
					continue
				thing = _arrangement(o["arranjo"], arrangements, opened, kit, shared)
			else:
				thing = _thing(o, opened, kit, shared)
			if thing == null:
				continue
			thing.name = o["nome"]
			thing.position = Vector3(float(o["tile"][0]) * TILE - HALF, float(o.get("y", 0.0)), -(float(o["tile"][1]) * TILE - HALF))
			var lean: Array = o.get("inclina", [0.0, 0.0])
			thing.rotation_degrees = Vector3(float(lean[0]), float(o.get("giro", 0.0)), float(lean[1]))
			thing.scale = Vector3.ONE * float(o.get("escala", 1.0))
			things.add_child(thing)
			var place_key: String = o.get("lugar", "soltos")
			if not by_place.has(place_key):
				by_place[place_key] = []
			by_place[place_key].append(thing)
		for place_key in by_place:
			_merge(things, place_key, by_place[place_key])
		for ofile in opened:
			(opened[ofile] as Node3D).free()

	# O anel da muralha (Tools/Lorencia/gerar_muralha.py): trechos, cantos, portões e pontes. Cada arquivo é aberto
	# uma vez e repetido; a colisão é a dos volumes do bloqueio, que continuam valendo (a colisão segue a grade).
	if not ring.is_empty():
		var wall := Node3D.new()
		wall.name = "Muralha"
		root.add_child(wall)
		var originals := {}
		for p in ring["pecas"]:
			var file: String = ring["arquivos"][int(p["arquivo"])]
			if not originals.has(file):
				var wdoc := GLTFDocument.new()
				var wstate := GLTFState.new()
				if wdoc.append_from_file(ProjectSettings.globalize_path(file), wstate) != OK:
					push_error("piloto: não abriu %s" % file)
					continue
				originals[file] = wdoc.generate_scene(wstate)
			var piece: Node3D = (originals[file] as Node3D).duplicate()
			piece.name = p["nome"]
			piece.position = Vector3(float(p["tile"][0]) * TILE - HALF, float(p.get("y", 0.0)), -(float(p["tile"][1]) * TILE - HALF))
			piece.rotation_degrees = Vector3(0, float(p.get("giro", 0.0)), 0)
			var sc: Array = p.get("escala", [1.0, 1.0, 1.0])
			piece.scale = Vector3(float(sc[0]), float(sc[1]), float(sc[2]))
			wall.add_child(piece)
			_effects(piece, file)
		for file in originals:
			(originals[file] as Node3D).free()

	# As árvores do mapa (Tools/Lorencia/extrair_arvores.py): um modelo por tipo, repetido em cada lugar.
	# Um nó por árvore, para a câmera descartar as que estão fora da tela.
	if layout.has("arvores"):
		var trees: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(layout["arvores"]))
		var models := []
		var sink := []   # quanto a base do tipo entra no chão (m): raiz que nasce de dentro da terra, não pousada nela
		var trunk := []  # raio do cilindro de colisão do tronco (m); a copa não tem colisão
		for t in trees["tipos"]:
			var tree_meshes := _meshes(t["arquivo"])
			if not plain:
				for m in tree_meshes:
					_sway(m[0])
			models.append(tree_meshes)
			sink.append(float(t.get("afundar", 0.0)))
			trunk.append(float(t.get("colisao_raio", 0.0)))
		var grove := Node3D.new()
		grove.name = "Arvores"
		root.add_child(grove)
		for a in trees["arvores"]:
			var place := Transform3D(Basis(Vector3.UP, deg_to_rad(float(a[3]))).scaled(Vector3.ONE * float(a[4])),
				Vector3(float(a[1]) * TILE - HALF, -sink[int(a[0])] * float(a[4]), -(float(a[2]) * TILE - HALF)))
			for m in models[int(a[0])]:
				var node := MeshInstance3D.new()
				node.mesh = m[0]
				node.transform = place * m[1]
				node.visibility_range_end = TREE_RANGE
				if not plain:
					node.extra_cull_margin = 0.4  # o vento leva a copa até uns 25 cm para fora da caixa da malha
				grove.add_child(node)
			var r: float = trunk[int(a[0])] * float(a[4])
			if r > 0.0:
				var cyl := CylinderShape3D.new()
				cyl.radius = r
				cyl.height = WALL
				var shape := CollisionShape3D.new()
				shape.shape = cyl
				shape.position = Vector3(place.origin.x, WALL / 2.0, place.origin.z)
				body.add_child(shape)
				var drawn := CylinderMesh.new()
				drawn.top_radius = r
				drawn.bottom_radius = r
				drawn.height = WALL
				drawn.radial_segments = 8
				drawn.rings = 1
				red.append_from(drawn, 0, Transform3D(Basis(), shape.position))

	var red_mat := StandardMaterial3D.new()
	red_mat.albedo_color = Color(0.9, 0.12, 0.1, 0.4)
	red_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	red_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	red_mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	red.set_material(red_mat)
	var seen := MeshInstance3D.new()
	seen.name = "ColisaoVisivel"
	seen.mesh = red.commit()
	seen.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	seen.visible = show_collision
	root.add_child(seen)
	return root

## Uma caixa cheia de colisão; com tool, também entra no desenho da colisão (um nada maior, para não brigar com o modelo).
static func _solid(body: StaticBody3D, tool: SurfaceTool, lo: Vector3, hi: Vector3) -> void:
	var mn := Vector3(min(lo.x, hi.x), min(lo.y, hi.y), min(lo.z, hi.z))
	var mx := Vector3(max(lo.x, hi.x), max(lo.y, hi.y), max(lo.z, hi.z))
	var box := BoxShape3D.new()
	box.size = mx - mn
	var shape := CollisionShape3D.new()
	shape.shape = box
	shape.position = (mn + mx) / 2.0
	body.add_child(shape)
	if tool != null:
		var drawn := BoxMesh.new()
		drawn.size = mx - mn + Vector3(0.02, 0.02, 0.02)
		tool.append_from(drawn, 0, Transform3D(Basis(), shape.position))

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

# ---------------------------------------------------------------------------------------------------------------------
# Efeitos (decisão #148): o que no modelo veio parado e precisa se mexer. Os pontos ficam em <peça>.efeitos.json,
# ao lado do GLB, no espaço da peça: "fogo" (tochas), "agua" (espelho d'água) e "queda" (jato caindo).

const WATER_SHADER := """
shader_type spatial;
render_mode blend_mix, cull_back, depth_draw_opaque, specular_schlick_ggx;
uniform sampler2D ondas_a : repeat_enable, hint_normal;
uniform sampler2D ondas_b : repeat_enable, hint_normal;
uniform sampler2D brilho : repeat_enable;
uniform vec4 cor : source_color = vec4(0.16, 0.42, 0.58, 0.22);
void fragment() {
	vec2 uv = UV * 1.2;
	vec3 a = texture(ondas_a, uv + TIME * vec2(0.035, 0.02)).rgb;
	vec3 b = texture(ondas_b, uv * 1.6 - TIME * vec2(0.02, 0.04)).rgb;
	NORMAL_MAP = mix(a, b, 0.5);
	NORMAL_MAP_DEPTH = 1.3;
	float f = texture(brilho, uv * 1.3 + TIME * vec2(0.05, -0.03)).r * texture(brilho, uv * 1.9 - TIME * vec2(0.04, 0.05)).r;
	float luz = smoothstep(0.34, 0.75, f);
	ALBEDO = cor.rgb + vec3(0.5, 0.6, 0.65) * luz;
	ALPHA = clamp(cor.a + luz * 0.3, 0.0, 1.0);
	ROUGHNESS = 0.08;
	SPECULAR = 0.7;
}
"""

## Uma cópia de um objeto solto ("arquivo") ou de um móvel do kit ("kit"), já com a distância de desenho, a sombra e
## o fogo dele. Cada arquivo é aberto uma vez (opened) e repetido.
static func _thing(entry: Dictionary, opened: Dictionary, kit: Dictionary, shared: Dictionary) -> Node3D:
	var file: String = kit.get("arquivo", "") if entry.has("kit") else entry.get("arquivo", "")
	if file == "":
		push_error("piloto: objeto sem arquivo, ou pede o kit e piloto.json não tem \"kit\": %s" % str(entry))
		return null
	if not opened.has(file):
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(ProjectSettings.globalize_path(file), state) != OK:
			push_error("piloto: não abriu %s" % file)
			return null
		opened[file] = doc.generate_scene(state)
		_share(opened[file], shared)
	var source: Node = opened[file]
	if entry.has("kit"):
		source = (opened[file] as Node).find_child(entry["kit"], true, false)
		if source == null:
			push_error("piloto: o kit não tem o móvel %s" % entry["kit"])
			return null
	var thing: Node3D = (source as Node3D).duplicate()
	thing.transform = Transform3D.IDENTITY
	_far(thing, THING_RANGE)
	_joinable(thing)
	if entry.has("kit"):
		var module: Dictionary = kit.get("modulos", {}).get(entry["kit"], {})
		if not bool(module.get("sombra", true)):
			_no_shadow(thing)
		if not bool(entry.get("apagado", false)):
			for f in module.get("fogo", []):
				thing.add_child(_fire(Vector3(f[0], f[1], f[2])))
	else:
		_effects(thing, file)
	return thing

## As partes de um arranjo, cada uma na posição e no giro dela. Uma parte pode ser outro arranjo ("arranjo"): o baú
## aberto com o tesouro entra inteiro no conjunto do Guardião, sem repetir a lista de peças dele.
static func _arrangement(arrangement: String, arrangements: Dictionary, opened: Dictionary, kit: Dictionary, shared: Dictionary, depth := 0) -> Node3D:
	var group := Node3D.new()
	if not arrangements.has(arrangement) or depth > 4:
		push_error("piloto: não existe o arranjo %s (ou um arranjo chama a si mesmo)" % arrangement)
		return group
	for part in arrangements[arrangement]["partes"]:
		var child: Node3D = null
		if part.has("arranjo"):
			child = _arrangement(part["arranjo"], arrangements, opened, kit, shared, depth + 1)
		else:
			child = _thing(part, opened, kit, shared)
		if child == null:
			continue
		var at: Array = part.get("pos", [0.0, 0.0, 0.0])
		var turn: Array = part.get("rot", [0.0, 0.0, 0.0])
		child.position = Vector3(float(at[0]), float(at[1]), float(at[2]))
		child.rotation_degrees = Vector3(float(turn[0]), float(turn[1]), float(turn[2]))
		child.scale = Vector3.ONE * float(part.get("escala", 1.0))
		group.add_child(child)
	return group

## Marca as malhas do próprio modelo (antes de entrarem fogo e efeitos) como as que podem ser juntadas por lugar.
static func _joinable(node: Node) -> void:
	if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
		node.set_meta("junta", true)
	for child in node.get_children():
		_joinable(child)

static func _joinables(node: Node, found: Array) -> void:
	if node is MeshInstance3D and node.has_meta("junta") and (node as MeshInstance3D).mesh != null:
		found.append(node)
	for child in node.get_children():
		_joinables(child, found)

## Junta os objetos de um lugar que usam o mesmo material numa malha só (decisão #165). Cada caneca e cada prato é um
## objeto solto no arquivo do lugar, mas desenhar um por um dobrava os desenhos por quadro: aqui o lugar inteiro vira
## um desenho por material. O nó de cada objeto continua na cena (nome, posição, fogo), só fica sem malha própria.
static func _merge(things: Node3D, place: String, list: Array) -> void:
	var found: Array = []
	for thing in list:
		_joinables(thing, found)
	if found.size() < 2:
		return
	var places: Array = []
	var box := AABB()
	for i in found.size():
		var mi: MeshInstance3D = found[i]
		var xf := Transform3D.IDENTITY
		var walk: Node = mi
		while walk != things and walk != null:
			xf = (walk as Node3D).transform * xf
			walk = walk.get_parent()
		places.append(xf)
		var part: AABB = xf * mi.get_aabb()
		box = part if i == 0 else box.merge(part)
	var centre := box.get_center()
	var tools := {}
	for i in found.size():
		var mi: MeshInstance3D = found[i]
		var xf: Transform3D = (places[i] as Transform3D).translated(-centre)
		for s in mi.mesh.get_surface_count():
			var mat: Material = mi.get_active_material(s)
			var key := "%d_%d" % [mat.get_instance_id() if mat != null else 0, mi.cast_shadow]
			if not tools.has(key):
				var st := SurfaceTool.new()
				st.begin(Mesh.PRIMITIVE_TRIANGLES)
				tools[key] = {"tool": st, "material": mat, "sombra": mi.cast_shadow}
			(tools[key]["tool"] as SurfaceTool).append_from(mi.mesh, s, xf)
		mi.mesh = null
	var reach := THING_RANGE + Vector2(box.size.x, box.size.z).length() * 0.5
	var n := 0
	for key in tools:
		var joined := MeshInstance3D.new()
		joined.name = "junto_%s_%d" % [place, n]
		n += 1
		joined.mesh = (tools[key]["tool"] as SurfaceTool).commit()
		joined.mesh.surface_set_material(0, tools[key]["material"])
		joined.cast_shadow = tools[key]["sombra"]
		joined.position = centre
		joined.visibility_range_end = reach
		things.add_child(joined)

## Troca os materiais do kit pelo primeiro de mesmo nome que já foi aberto (um material e um jogo de texturas por nome).
static func _share(node: Node, shared: Dictionary) -> void:
	if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
		var mesh: Mesh = (node as MeshInstance3D).mesh
		for s in mesh.get_surface_count():
			var mat: Material = mesh.surface_get_material(s)
			if mat == null or not String(mat.resource_name).begins_with("lor_kit_"):
				continue
			if shared.has(mat.resource_name):
				mesh.surface_set_material(s, shared[mat.resource_name])
			else:
				shared[mat.resource_name] = mat
	for child in node.get_children():
		_share(child, shared)

## Deixa de desenhar o objeto além de uma distância (a câmera do jogo vê uns 30 m).
static func _far(node: Node, distance: float) -> void:
	if node is GeometryInstance3D:
		(node as GeometryInstance3D).visibility_range_end = distance
	for child in node.get_children():
		_far(child, distance)

static func _no_shadow(node: Node) -> void:
	if node is GeometryInstance3D:
		(node as GeometryInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for child in node.get_children():
		_no_shadow(child)

static func _effects(prop: Node3D, glb_path: String) -> void:
	var side := glb_path.get_basename() + ".efeitos.json"
	if not FileAccess.file_exists(side):
		return
	var fx: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(side))
	for f in fx.get("fogo", []):
		prop.add_child(_fire(Vector3(f[0], f[1], f[2])))
	if fx.has("agua"):
		prop.add_child(_water(fx["agua"]))
	for q in fx.get("queda", []):
		var from := Vector3(q["de"][0], q["de"][1], q["de"][2])
		var to := Vector3(q["para"][0], q["para"][1], q["para"][2])
		prop.add_child(_fall(from, to, float(q.get("largura", 0.2))))
		prop.add_child(_splash(to))

## Mancha redonda e macia, para as partículas.
static func _blob() -> GradientTexture2D:
	var g := Gradient.new()
	g.offsets = PackedFloat32Array([0.0, 0.45, 1.0])
	g.colors = PackedColorArray([Color(1, 1, 1, 1), Color(1, 1, 1, 0.55), Color(1, 1, 1, 0)])
	var tex := GradientTexture2D.new()
	tex.gradient = g
	tex.width = 64
	tex.height = 64
	tex.fill = GradientTexture2D.FILL_RADIAL
	tex.fill_from = Vector2(0.5, 0.5)
	tex.fill_to = Vector2(0.5, 0.0)
	return tex

static func _particle_quad(additive: bool) -> QuadMesh:
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD if additive else BaseMaterial3D.BLEND_MODE_MIX
	mat.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	mat.billboard_keep_scale = true
	mat.vertex_color_use_as_albedo = true
	mat.albedo_texture = _blob()
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	var quad := QuadMesh.new()
	quad.size = Vector2(1, 1)
	quad.material = mat
	return quad

static func _ramp(offsets: Array, colors: Array) -> GradientTexture1D:
	var g := Gradient.new()
	g.offsets = PackedFloat32Array(offsets)
	g.colors = PackedColorArray(colors)
	var tex := GradientTexture1D.new()
	tex.gradient = g
	return tex

static func _curve(points: Array) -> CurveTexture:
	var c := Curve.new()
	for p in points:
		c.add_point(p)
	var tex := CurveTexture.new()
	tex.curve = c
	return tex

## Fogo de tocha: partículas que sobem e uma luz quente que tremula.
static func _fire(at: Vector3) -> Node3D:
	var node := Node3D.new()
	node.name = "Fogo"
	node.position = at
	var m := ParticleProcessMaterial.new()
	m.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE
	m.emission_sphere_radius = 0.13
	m.direction = Vector3.UP
	m.spread = 9.0
	m.initial_velocity_min = 1.0
	m.initial_velocity_max = 1.7
	m.gravity = Vector3(0, 0.8, 0)
	m.scale_min = 0.36
	m.scale_max = 0.52
	# larga embaixo e fina em cima: a forma de língua de fogo
	m.scale_curve = _curve([Vector2(0, 0.75), Vector2(0.2, 1.0), Vector2(1, 0.08)])
	m.color_ramp = _ramp([0.0, 0.12, 0.5, 1.0],
		[Color(1, 0.72, 0.25, 0), Color(1, 0.55, 0.14, 0.7), Color(1, 0.26, 0.03, 0.55), Color(0.45, 0.05, 0, 0)])
	var p := GPUParticles3D.new()
	p.amount = 26
	p.lifetime = 0.75
	p.preprocess = 1.0
	p.randomness = 0.4
	p.process_material = m
	p.draw_pass_1 = _particle_quad(true)
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	p.visibility_aabb = AABB(Vector3(-0.8, -0.3, -0.8), Vector3(1.6, 2.2, 1.6))
	node.add_child(p)
	var light := Tocha.new()
	light.position = Vector3(0, 0.35, 0)
	light.light_color = Color(1.0, 0.62, 0.28)
	light.omni_range = 6.0
	light.omni_attenuation = 1.4
	# sem reflexo: no chão liso ele vira uma bolinha de luz solta, longe da tocha
	light.light_specular = 0.0
	light.shadow_enabled = false
	node.add_child(light)
	return node

## Espelho d'água com ondas e brilho que andam, por cima da água pintada do modelo.
static func _water(w: Dictionary) -> MeshInstance3D:
	var plane := PlaneMesh.new()
	plane.size = Vector2(float(w["lado"]), float(w["lado"]))
	var shader := Shader.new()
	shader.code = WATER_SHADER
	var mat := ShaderMaterial.new()
	mat.shader = shader
	mat.set_shader_parameter("ondas_a", _noise(3, true))
	mat.set_shader_parameter("ondas_b", _noise(7, true))
	mat.set_shader_parameter("brilho", _noise(11, false))
	plane.material = mat
	var node := MeshInstance3D.new()
	node.name = "Agua"
	node.mesh = plane
	node.position = Vector3(float(w["meio"][0]), float(w["nivel"]), float(w["meio"][1]))
	node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return node

static func _noise(seed_value: int, normal: bool) -> NoiseTexture2D:
	var n := FastNoiseLite.new()
	n.seed = seed_value
	n.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
	n.frequency = 0.022
	var tex := NoiseTexture2D.new()
	tex.width = 256
	tex.height = 256
	tex.seamless = true
	tex.as_normal_map = normal
	tex.bump_strength = 5.0
	tex.noise = n
	return tex

## Jato de água caindo de um ponto a outro, em arco.
static func _fall(from: Vector3, to: Vector3, width: float) -> GPUParticles3D:
	var time := sqrt(2.0 * max(0.1, from.y - to.y) / 9.8)
	var flat := Vector3(to.x - from.x, 0, to.z - from.z) / time
	var m := ParticleProcessMaterial.new()
	m.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	m.emission_box_extents = Vector3(0.03, 0.02, width / 2.0) if abs(flat.x) >= abs(flat.z) else Vector3(width / 2.0, 0.02, 0.03)
	m.direction = flat.normalized() if flat.length() > 0.01 else Vector3.DOWN
	m.spread = 5.0
	m.initial_velocity_min = flat.length() * 0.9
	m.initial_velocity_max = flat.length() * 1.1
	m.gravity = Vector3(0, -9.8, 0)
	m.scale_min = 0.12
	m.scale_max = 0.2
	m.color_ramp = _ramp([0.0, 0.1, 0.8, 1.0],
		[Color(0.85, 0.95, 1, 0), Color(0.85, 0.95, 1, 0.9), Color(0.7, 0.88, 1, 0.7), Color(0.7, 0.88, 1, 0)])
	var p := GPUParticles3D.new()
	p.name = "Queda"
	p.position = from
	p.amount = 80
	p.lifetime = time
	p.preprocess = 1.0
	p.process_material = m
	p.draw_pass_1 = _particle_quad(false)
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	p.visibility_aabb = AABB(Vector3(-1.5, -(from.y - to.y) - 0.5, -1.5), Vector3(3.0, from.y - to.y + 1.0, 3.0))
	return p

## Respingo onde o jato bate na água.
static func _splash(at: Vector3) -> GPUParticles3D:
	var m := ParticleProcessMaterial.new()
	m.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE
	m.emission_sphere_radius = 0.12
	m.direction = Vector3.UP
	m.spread = 60.0
	m.initial_velocity_min = 0.7
	m.initial_velocity_max = 1.5
	m.gravity = Vector3(0, -6.0, 0)
	m.scale_min = 0.07
	m.scale_max = 0.14
	m.color_ramp = _ramp([0.0, 0.15, 1.0], [Color(1, 1, 1, 0), Color(0.95, 0.98, 1, 0.9), Color(0.9, 0.96, 1, 0)])
	var p := GPUParticles3D.new()
	p.name = "Respingo"
	p.position = at
	p.amount = 28
	p.lifetime = 0.45
	p.preprocess = 0.5
	p.process_material = m
	p.draw_pass_1 = _particle_quad(false)
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	p.visibility_aabb = AABB(Vector3(-1, -0.3, -1), Vector3(2, 1.5, 2))
	return p


# ---------------------------------------------------------------------------------------------------------------------
# O terreno (decisão #167). Os arquivos saem de Tools/Lorencia/gerar_terreno.py e gerar_texturas_chao.py.
# Nada aqui tem colisão: a colisão continua sendo a da grade (DEC-156).

const GROUND_SHADER := """
shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;
uniform sampler2D mascara : repeat_disable, filter_linear_mipmap;
uniform sampler2D ruido : repeat_enable, filter_linear_mipmap;
uniform sampler2D grama : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D grama_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D terra : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D terra_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D laje : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D laje_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D pedra : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D rocha : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D rocha_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform float meio = 122.88;
uniform float nivel_agua = -1.6;
uniform float tom_grama = 1.0;
varying vec3 wp;
varying vec3 wn;
void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	TANGENT = vec3(1.0, 0.0, 0.0);
	BINORMAL = vec3(0.0, 0.0, -1.0);
}
void fragment() {
	vec2 uv = wp.xz;
	vec4 m = texture(mascara, vec2(wp.x + meio, meio - wp.z) / (2.0 * meio));
	float n = texture(ruido, uv * 0.21).r;
	float macro = mix(0.8, 1.16, m.b);
	// grama: duas escalas da mesma pintura, para a repetição não aparecer de cima
	vec3 cg = mix(texture(grama, uv * 0.43).rgb, texture(grama, uv * 0.097 + vec2(0.37, 0.11)).rgb, 0.42) * macro * tom_grama;
	vec3 ng = texture(grama_n, uv * 0.43).rgb;
	// terra: também em duas escalas (sozinha, repetia a cada 2,7 m)
	vec3 ct = mix(texture(terra, uv * 0.37).rgb, texture(terra, uv * 0.083 + vec2(0.21, 0.4)).rgb, 0.4) * mix(0.86, 1.1, m.b);
	vec3 nt = texture(terra_n, uv * 0.37).rgb;
	float t = smoothstep(0.34, 0.66, m.g + (n - 0.45) * 0.55);
	vec3 col = mix(cg, ct, t);
	vec3 nor = mix(ng, nt, t);
	float rough = 0.96;
	// calçamento: a laje entra inteira e a grama fica nas juntas da borda (mistura pela altura da própria pedra)
	vec3 cl = texture(laje, uv * 0.3).rgb;
	float lum = dot(cl, vec3(0.33));
	float p = smoothstep(0.42, 0.58, m.r + (lum - 0.3) * 0.9 * (1.0 - m.r));
	cl *= mix(0.9, 1.12, m.b);
	// manchas largas de tom e de umidade, para a laje (que repete a cada 3,3 m) não se ler como azulejo de cima
	float largo = texture(ruido, uv * 0.043 + vec2(0.31, 0.17)).r;
	float mancha = texture(ruido, uv.yx * 0.019 + vec2(0.63, 0.05)).r;
	cl *= mix(0.84, 1.1, smoothstep(0.2, 0.8, largo));
	cl = mix(cl, cl * vec3(0.82, 0.86, 0.8), smoothstep(0.5, 0.78, mancha) * 0.7);
	// desgaste e musgo no pé das paredes e da muralha
	cl = mix(cl, cl * vec3(0.66, 0.76, 0.56), m.a * 0.55 * smoothstep(0.25, 0.75, n + m.a * 0.4));
	col = mix(col, cl, p);
	nor = mix(nor, texture(laje_n, uv * 0.3).rgb, p);
	rough = mix(rough, 0.88, p);
	// a margem do fosso: terra que vira pedra onde é íngreme, molhada perto da água e escura debaixo dela
	float desce = smoothstep(-0.03, -0.45, wp.y);
	float ingreme = smoothstep(0.93, 0.74, wn.y);
	// perto da muralha a margem é de alvenaria (a base dela); longe, rocha natural
	float obra = smoothstep(0.3, 0.55, m.a);
	// a rampa passa de 50 graus: a pedra é projetada pelos três lados (de cima ela esticava em riscos)
	vec3 peso = pow(abs(wn), vec3(4.0));
	peso /= (peso.x + peso.y + peso.z);
	vec2 ruv = uv * 0.42;
	vec3 natural = texture(rocha, wp.zy * 0.3).rgb * peso.x + texture(rocha, ruv * 0.7).rgb * peso.y + texture(rocha, wp.xy * 0.3).rgb * peso.z;
	vec3 muro = texture(pedra, wp.zy * 0.42).rgb * peso.x + texture(pedra, ruv).rgb * peso.y + texture(pedra, wp.xy * 0.42).rgb * peso.z;
	vec3 crua = mix(natural, muro * vec3(0.8, 0.8, 0.78), obra);
	float vira = clamp(ingreme + (n - 0.5) * 0.5, 0.0, 1.0);
	col = mix(col, mix(ct * 0.82, crua, vira), desce);
	nor = mix(nor, mix(nt, texture(rocha_n, ruv * 0.7).rgb, vira * (1.0 - obra)), desce);
	float molhado = smoothstep(nivel_agua + 0.45, nivel_agua + 0.05, wp.y);
	col *= mix(1.0, 0.62, molhado);
	rough = mix(rough, 0.45, molhado * 0.8);
	float fundo = smoothstep(nivel_agua, nivel_agua - 0.9, wp.y);
	col = mix(col, col * vec3(0.55, 0.72, 0.6), fundo);
	ALBEDO = col;
	NORMAL_MAP = nor;
	NORMAL_MAP_DEPTH = mix(0.9, 0.25, desce * ingreme);
	ROUGHNESS = rough;
	SPECULAR = 0.25;
}
"""

const MOAT_SHADER := """
shader_type spatial;
render_mode blend_mix, cull_back, depth_draw_never, specular_schlick_ggx;
uniform sampler2D ondas : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D espuma : repeat_enable, filter_linear_mipmap;
uniform sampler2D profundidade : hint_depth_texture, repeat_disable, filter_nearest;
uniform sampler2D tela : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform vec3 cor_raso : source_color = vec3(0.26, 0.5, 0.5);
uniform vec3 cor_fundo : source_color = vec3(0.075, 0.22, 0.28);
uniform vec3 cor_espuma : source_color = vec3(0.82, 0.87, 0.84);
uniform vec3 cor_brilho : source_color = vec3(0.3, 0.42, 0.4);
varying vec3 wp;
float espessura(vec2 suv, float aqui, mat4 inv) {
	float bruto = texture(profundidade, suv).r;
	vec4 v = inv * vec4(suv * 2.0 - 1.0, bruto, 1.0);
	return -v.z / v.w - aqui;
}
void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	TANGENT = vec3(1.0, 0.0, 0.0);
	BINORMAL = vec3(0.0, 0.0, -1.0);
}
void fragment() {
	vec2 uv = wp.xz;
	// duas camadas de onda que se cruzam, cada uma para um lado (decisão #174: mais ligeiras, para a água não parecer parada)
	vec3 a = texture(ondas, uv * 0.15 + TIME * vec2(0.036, 0.022)).rgb;
	vec3 b = texture(ondas, uv * 0.29 - TIME * vec2(0.027, 0.043)).rgb;
	vec3 nm = mix(a, b, 0.5);
	// a face da onda virada para o sol clareia e a outra escurece: é o que faz a ondulação aparecer vista de cima
	float onda = dot(a.rg + b.rg - 1.0, vec2(0.62, 0.78));
	// rede de luz na superfície: a mesma trama da espuma, duas vezes, uma contra a outra, torta pelas ondas
	vec2 puxa = (nm.rg - 0.5) * 0.14;
	float rede = min(texture(espuma, uv * 0.21 + puxa + TIME * vec2(0.021, 0.013)).r, texture(espuma, uv * 0.33 - puxa - TIME * vec2(0.017, 0.026)).r);
	float luz = smoothstep(0.38, 0.85, rede) * 0.45 + smoothstep(0.16, 0.4, onda) * 0.4;
	float aqui = -VERTEX.z;
	float esp = max(0.0, espessura(SCREEN_UV, aqui, INV_PROJECTION_MATRIX)) * 0.72;   // metros de água, mais ou menos
	// o que está debaixo d'água aparece torto pelas ondas (só onde o ponto torto também está debaixo d'água)
	vec2 torto = SCREEN_UV + (nm.rg * 2.0 - 1.0) * 0.016 * clamp(esp, 0.0, 1.0);
	if (espessura(torto, aqui, INV_PROJECTION_MATRIX) < 0.0) {
		torto = SCREEN_UV;
	}
	vec3 atras = textureLod(tela, torto, 0.0).rgb;
	float fundo = 1.0 - exp(-esp * 1.05);
	vec3 tinta = mix(cor_raso, cor_fundo, smoothstep(0.1, 0.95, fundo)) * (1.0 + onda * 0.8) + cor_brilho * luz * smoothstep(0.05, 0.5, esp);
	// espuma: renda parada na margem, marolas que chegam nela e manchas soltas que passam devagar
	float renda = texture(espuma, uv * 0.5 + (nm.rg - 0.5) * 0.08 + TIME * vec2(0.03, 0.018)).r;
	float beira = 1.0 - smoothstep(0.0, 0.42, esp);
	float marola = smoothstep(0.72, 1.0, sin(esp * 11.0 - TIME * 1.25) * 0.5 + 0.5) * (1.0 - smoothstep(0.08, 0.95, esp));
	float solta = smoothstep(0.55, 0.95, renda * texture(espuma, uv * 0.07 - TIME * vec2(0.006, 0.004)).r * 1.25) * 0.1;
	float branco = clamp(smoothstep(0.55, 0.95, beira * 0.7 + renda * beira) * 0.8 + marola * renda * 0.55 + solta, 0.0, 1.0) * 0.8;
	float cobre = max(clamp(fundo * 1.02, 0.0, 0.94), branco);
	ALBEDO = mix(tinta, cor_espuma, branco) * cobre;
	EMISSION = atras * mix(vec3(1.0), cor_raso * 1.7, 0.4) * (1.0 - cobre);
	ALPHA = smoothstep(0.0, 0.05, esp);
	NORMAL_MAP = nm;
	NORMAL_MAP_DEPTH = 0.75;
	ROUGHNESS = mix(0.2, 0.7, branco);
	SPECULAR = 0.5;
}
"""

const PLANT_SHADER := """
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, diffuse_burley, specular_disabled;
uniform sampler2D recortes : source_color, repeat_disable, filter_linear_mipmap;
uniform float vento = 1.0;
uniform float some_de = 27.0;
uniform float some_em = 35.0;
uniform float brilho = 1.0;
varying float tom;
varying float alto;
void vertex() {
	vec3 pe = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	// longe da câmera a planta encolhe para dentro do chão, em vez de sumir de uma vez
	VERTEX *= 1.0 - smoothstep(some_de, some_em, distance(pe, CAMERA_POSITION_WORLD));
	alto = 1.0 - UV.y;
	float w = sin(TIME * 1.7 + pe.x * 0.9 + pe.z * 0.7 + INSTANCE_CUSTOM.z) * 0.03 + sin(TIME * 0.55 + pe.x * 0.21 + pe.z * 0.13) * 0.045;
	VERTEX.x += w * alto * alto * vento;
	UV = (UV + vec2(mod(INSTANCE_CUSTOM.x, 2.0), floor(INSTANCE_CUSTOM.x / 2.0))) * 0.5;
	tom = INSTANCE_CUSTOM.y;
}
void fragment() {
	vec4 c = texture(recortes, UV);
	ALBEDO = c.rgb * tom * mix(0.5, 0.9, alto) * brilho;
	ALPHA = c.a;
	ALPHA_SCISSOR_THRESHOLD = 0.42;
	NORMAL = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz;   // iluminada como o chão, dos dois lados
	ROUGHNESS = 1.0;
}
"""

## Vento nas árvores (decisão #174): o tronco verga de leve a partir do chão e as folhas tremem um pouco, tudo na
## placa de vídeo (conta feita por vértice, no desenho e na sombra), sem esqueleto nem código por quadro.
## A altura é a do mundo (o chão das árvores é 0) e o passo de cada árvore sai do lugar dela, para não balançarem juntas.
## O material do modelo é refeito aqui com as mesmas texturas e os mesmos valores (o motor não entrega o código do
## material padrão para acrescentar o vento nele); o que este código não sabe refazer fica como está, sem vento.
const SWAY_SHADER := """
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, %s;
uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D texture_albedo : source_color, %s;
uniform sampler2D texture_normal : hint_roughness_normal, %s;
uniform sampler2D texture_roughness : hint_default_white, %s;
uniform sampler2D texture_metallic : hint_default_white, %s;
uniform vec4 canal_rugosidade = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 canal_metal = vec4(0.0, 0.0, 1.0, 0.0);
uniform float roughness = 1.0;
uniform float metallic = 0.0;
uniform float specular = 0.5;
uniform float normal_scale = 1.0;
uniform float corte = 0.5;
uniform float vento_forca = 1.0;
uniform float vento_folha = 0.0;
void vertex() {
%s	vec3 pe = MODEL_MATRIX[3].xyz;
	vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float alto = clamp(w.y / 8.0, 0.0, 1.3);
	float passo = pe.x * 0.37 + pe.z * 0.29;
	float verga = sin(TIME * 1.15 + passo) * 0.085 + sin(TIME * 0.43 + passo * 0.6) * 0.06;
	vec3 d = vec3(0.8, 0.0, 0.6) * verga * alto * alto;
	float treme = sin(TIME * 2.9 + w.x * 1.7 + w.z * 1.3 + w.y * 0.9);
	d += vec3(treme * 0.6, sin(TIME * 2.3 + w.x * 1.1 - w.z * 1.9) * 0.5, treme * -0.5) * 0.035 * vento_folha * alto;
	// o deslocamento é no mundo; volta para o espaço do modelo (giro e escala igual nos três eixos)
	VERTEX += (vec4(d * vento_forca, 0.0) * MODEL_MATRIX).xyz / dot(MODEL_MATRIX[0].xyz, MODEL_MATRIX[0].xyz);
}
void fragment() {
	vec4 cor = texture(texture_albedo, UV);
%s	ALBEDO = albedo.rgb * cor.rgb;
	METALLIC = dot(texture(texture_metallic, UV), canal_metal) * metallic;
	ROUGHNESS = dot(texture(texture_roughness, UV), canal_rugosidade) * roughness;
	SPECULAR = specular;
%s}
"""
const SWAY_SRGB := "	if (!OUTPUT_IS_SRGB) {\n		COLOR.rgb = mix(pow((COLOR.rgb + vec3(0.055)) * (1.0 / 1.055), vec3(2.4)), COLOR.rgb * (1.0 / 12.92), lessThan(COLOR.rgb, vec3(0.04045)));\n	}\n"
const SWAY_CHANNELS := [Vector4(1, 0, 0, 0), Vector4(0, 1, 0, 0), Vector4(0, 0, 1, 0), Vector4(0, 0, 0, 1), Vector4(0.333333, 0.333333, 0.333333, 0)]
static var _sway_shaders := {}

## Troca cada material da malha por um igual, com vento.
static func _sway(mesh: Mesh) -> void:
	for s in mesh.get_surface_count():
		var mat := mesh.surface_get_material(s) as BaseMaterial3D
		if mat == null:
			continue
		var cut := mat.transparency == BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
		var unknown := ((mat.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED and not cut) or mat.emission_enabled
			or mat.ao_enabled or mat.rim_enabled or mat.clearcoat_enabled or mat.anisotropy_enabled or mat.heightmap_enabled
			or mat.subsurf_scatter_enabled or mat.backlight_enabled or mat.refraction_enabled or mat.detail_enabled
			or mat.uv1_triplanar or mat.uv1_scale != Vector3.ONE or mat.uv1_offset != Vector3.ZERO
			or mat.billboard_mode != BaseMaterial3D.BILLBOARD_DISABLED or mat.blend_mode != BaseMaterial3D.BLEND_MODE_MIX
			or mat.shading_mode != BaseMaterial3D.SHADING_MODE_PER_PIXEL or mat.albedo_texture == null
			or mat.grow or mat.distance_fade_mode != BaseMaterial3D.DISTANCE_FADE_DISABLED
			or mat.alpha_antialiasing_mode != BaseMaterial3D.ALPHA_ANTIALIASING_OFF)
		if unknown:
			push_warning("piloto: árvore sem vento no material %s (tem algo que o material com vento não refaz)" % mat.resource_name)
			continue
		var modes := "%s, %s, %s" % [["cull_back", "cull_front", "cull_disabled"][mat.cull_mode],
			["diffuse_burley", "diffuse_lambert", "diffuse_lambert_wrap", "diffuse_toon"][mat.diffuse_mode],
			["specular_schlick_ggx", "specular_toon", "specular_disabled"][mat.specular_mode]]
		var sampler := "%s, %s" % [["filter_nearest", "filter_linear", "filter_nearest_mipmap", "filter_linear_mipmap",
			"filter_nearest_mipmap_anisotropic", "filter_linear_mipmap_anisotropic"][mat.texture_filter],
			"repeat_enable" if mat.texture_repeat else "repeat_disable"]
		var tail := ""
		if mat.normal_enabled and mat.normal_texture != null:
			tail += "	NORMAL_MAP = texture(texture_normal, UV).rgb;\n	NORMAL_MAP_DEPTH = normal_scale;\n"
		if cut:
			tail += "	ALPHA *= albedo.a * cor.a;\n	ALPHA_SCISSOR_THRESHOLD = corte;\n"
		var code := SWAY_SHADER % [modes, sampler, sampler, sampler, sampler,
			SWAY_SRGB if mat.vertex_color_use_as_albedo and mat.vertex_color_is_srgb else "",
			"	cor *= COLOR;\n" if mat.vertex_color_use_as_albedo else "", tail]
		if not _sway_shaders.has(code):
			var shader := Shader.new()
			shader.code = code
			_sway_shaders[code] = shader
		var windy := ShaderMaterial.new()
		windy.shader = _sway_shaders[code]
		windy.resource_name = mat.resource_name
		windy.render_priority = mat.render_priority
		windy.set_shader_parameter("albedo", mat.albedo_color)
		windy.set_shader_parameter("texture_albedo", mat.albedo_texture)
		windy.set_shader_parameter("texture_normal", mat.normal_texture)
		windy.set_shader_parameter("texture_roughness", mat.roughness_texture)
		windy.set_shader_parameter("texture_metallic", mat.metallic_texture)
		windy.set_shader_parameter("canal_rugosidade", SWAY_CHANNELS[mat.roughness_texture_channel])
		windy.set_shader_parameter("canal_metal", SWAY_CHANNELS[mat.metallic_texture_channel])
		windy.set_shader_parameter("roughness", mat.roughness)
		windy.set_shader_parameter("metallic", mat.metallic)
		windy.set_shader_parameter("specular", mat.metallic_specular)
		windy.set_shader_parameter("normal_scale", mat.normal_scale)
		windy.set_shader_parameter("corte", mat.alpha_scissor_threshold)
		# folha é o que vem recortado (cartão com transparência): só ela treme; tronco e galho só vergam
		windy.set_shader_parameter("vento_folha", 1.0 if cut else 0.0)
		if OS.get_environment("MU_VENTO_CONFERIR") == "1":
			print("VENTO %s: recorte=%s cor_vertice=%s srgb=%s relevo=%s filtro=%d repete=%s %s" % [mat.resource_name, cut,
				mat.vertex_color_use_as_albedo, mat.vertex_color_is_srgb, mat.normal_enabled, mat.texture_filter, mat.texture_repeat, modes])
		mesh.surface_set_material(s, windy)

## Textura lida do arquivo na hora (com mipmaps), sem depender da importação do editor.
static func _texture(path: String) -> ImageTexture:
	var img := Image.load_from_file(ProjectSettings.globalize_path(path))
	if img == null:
		push_error("piloto: não abriu a textura %s" % path)
		return null
	img.generate_mipmaps()
	return ImageTexture.create_from_image(img)

## Pedra do kit projetada pelos três lados (para o que não tem UV: margem, sapatas, pedras do campo).
static func _stone(mat: StandardMaterial3D, tint: Color) -> void:
	var dir := "res://Assets/Environment/Lorencia/Kit/texturas/"
	mat.albedo_color = tint
	mat.albedo_texture = _texture(dir + "lor_kit_pedra_cor.jpg")
	mat.normal_enabled = true
	mat.normal_texture = _texture(dir + "lor_kit_pedra_normal.png")
	mat.uv1_triplanar = true
	mat.uv1_world_triplanar = true
	mat.uv1_scale = Vector3.ONE * 0.42
	mat.roughness = 0.95

static func _shader_material(code: String, params: Dictionary) -> ShaderMaterial:
	var shader := Shader.new()
	shader.code = code
	var mat := ShaderMaterial.new()
	mat.shader = shader
	for key in params:
		mat.set_shader_parameter(key, params[key])
	return mat

static func _terrain(root: Node3D, meta_path: String) -> void:
	var dir := meta_path.get_base_dir() + "/"
	var kit := "res://Assets/Environment/Lorencia/Kit/texturas/"
	var meta: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(meta_path))
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(ProjectSettings.globalize_path(dir + "lor_terreno.glb"), state) != OK:
		push_error("piloto: não abriu o terreno em %s" % dir)
		return
	var source: Node = doc.generate_scene(state)
	var foam := _texture(dir + "lor_agua_espuma.png")

	# o chão e o fosso
	var ground: MeshInstance3D = source.find_child("terreno", true, false)
	var ground_mesh: Mesh = ground.mesh
	ground_mesh.surface_set_material(0, _shader_material(GROUND_SHADER, {
		"mascara": _texture(dir + "lor_terreno_mascara.png"), "ruido": foam,
		"grama": _texture(dir + "lor_chao_grama_cor.jpg"), "grama_n": _texture(dir + "lor_chao_grama_normal.png"),
		"terra": _texture(dir + "lor_chao_terra_cor.jpg"), "terra_n": _texture(dir + "lor_chao_terra_normal.png"),
		"laje": _texture(kit + "lor_kit_laje_cor.jpg"), "laje_n": _texture(kit + "lor_kit_laje_normal.png"),
		"pedra": _texture(kit + "lor_kit_pedra_cor.jpg"), "nivel_agua": WATER_Y, "tom_grama": GRASS_TONE,
		"rocha": _texture(dir + "lor_chao_rocha_cor.jpg"), "rocha_n": _texture(dir + "lor_chao_rocha_normal.png"),
	}))
	var floor_node := MeshInstance3D.new()
	floor_node.name = "Terreno"
	floor_node.mesh = ground_mesh
	floor_node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	root.add_child(floor_node)

	# a água do fosso: um plano só, na região da planta
	var r: Array = meta["regiao_tiles"]
	var a := _corner(float(r[0]), float(r[3]))
	var b := _corner(float(r[2]), float(r[1]))
	var plane := PlaneMesh.new()
	plane.size = Vector2(b.x - a.x, b.z - a.z)
	plane.material = _shader_material(MOAT_SHADER, {"ondas": _texture(dir + "lor_agua_ondas.png"), "espuma": foam})
	var water := MeshInstance3D.new()
	water.name = "AguaDoFosso"
	water.mesh = plane
	water.position = Vector3((a.x + b.x) / 2.0, WATER_Y, (a.z + b.z) / 2.0)
	water.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	root.add_child(water)

	# mato, folhas caídas e pedras: um lote (MultiMesh) por quadrado do mapa, que some quando a câmera está longe
	var raw := FileAccess.get_file_as_bytes(dir + "lor_terreno_mato.bin").to_float32_array()
	var per: int = int(meta["floats_por_copia"])
	var half_chunk: float = float(meta["lado_do_lote_m"]) * 0.7072
	var plants := Node3D.new()
	plants.name = "Mato"
	root.add_child(plants)
	var rock_mat := StandardMaterial3D.new()
	_stone(rock_mat, Color(0.9, 0.9, 0.88))
	rock_mat.albedo_texture = _texture(dir + "lor_chao_rocha_cor.jpg")
	rock_mat.normal_texture = _texture(dir + "lor_chao_rocha_normal.png")
	rock_mat.uv1_scale = Vector3.ONE * 0.55
	var rock_mesh: Mesh = (source.find_child("rocha", true, false) as MeshInstance3D).mesh
	rock_mesh.surface_set_material(0, rock_mat)
	var kinds := {
		"tufos": [_card(0.7, 0.4, false, _shader_material(PLANT_SHADER, {"recortes": _texture(dir + "lor_mato_tufos.png"), "brilho": TUFT_TONE})), 35.0, false],
		"folhas": [_card(0.5, 0.5, true, _shader_material(PLANT_SHADER, {"recortes": _texture(dir + "lor_mato_folhas.png"), "vento": 0.0})), 35.0, false],
		"boiando": [_card(0.6, 0.6, true, _shader_material(PLANT_SHADER, {"recortes": _texture(dir + "lor_agua_plantas.png"), "vento": 0.0, "some_de": 40.0, "some_em": 48.0})), 48.0, false],
		"rochas": [rock_mesh, 60.0, true],
	}
	for kind in kinds:
		for lot in meta["lotes"].get(kind, []):
			var count := int(lot["n"])
			var mm := MultiMesh.new()
			mm.transform_format = MultiMesh.TRANSFORM_3D
			mm.use_custom_data = true
			mm.mesh = kinds[kind][0]
			mm.instance_count = count
			mm.buffer = raw.slice(int(lot["inicio"]), int(lot["inicio"]) + count * per)
			var node := MultiMeshInstance3D.new()
			node.name = "%s_%d_%d" % [kind, int(lot["centro"][0]), int(lot["centro"][1])]
			node.multimesh = mm
			node.position = Vector3(float(lot["centro"][0]), 0, float(lot["centro"][1]))
			node.visibility_range_end = float(kinds[kind][1]) + half_chunk
			if not bool(kinds[kind][2]):
				node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			plants.add_child(node)
	source.free()

## Recorte de planta: dois planos em pé cruzados (tufo) ou um plano deitado no chão (folhas caídas).
static func _card(width: float, height: float, flat: bool, mat: Material) -> ArrayMesh:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var h := width / 2.0
	var quads := []
	if flat:
		quads.append([Vector3(-h, 0, h), Vector3(h, 0, h), Vector3(h, 0, -h), Vector3(-h, 0, -h)])
	else:
		for k in 3:
			var turn := k * TAU / 3.0
			var side := Vector3(cos(turn), 0, sin(turn)) * h
			var out := Vector3(-sin(turn), 0, cos(turn))
			var top := Vector3(0, height, 0) + out * height * 0.55
			quads.append([-side - out * 0.06, side - out * 0.06, side + top, -side + top])
	for q in quads:
		var uvs := [Vector2(0, 1), Vector2(1, 1), Vector2(1, 0), Vector2(0, 0)]
		for i in [0, 1, 2, 0, 2, 3]:
			st.set_normal(Vector3.UP)
			st.set_uv(uvs[i])
			st.add_vertex(q[i])
	st.set_material(mat)
	return st.commit()


## Luz de tocha: a força tremula sozinha.
class Tocha extends OmniLight3D:
	var base := 2.2
	var t := 0.0
	var phase := 0.0

	func _ready() -> void:
		phase = randf() * 100.0

	func _process(delta: float) -> void:
		t += delta
		light_energy = base * (0.8 + 0.13 * sin(t * 11.0 + phase) + 0.07 * sin(t * 23.7 + phase * 1.7))
