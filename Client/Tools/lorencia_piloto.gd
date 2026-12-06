extends RefCounted
## Decisão #143, etapa 6 (integração): monta a cena de teste do piloto de Lorencia.
## É o bloqueio da planta aprovada, com o fosso rebaixado (decisão #141), sem os volumes das peças que já têm modelo,
## e com os modelos ajustados nos seus lugares. Não é o cenário do jogo: serve para a foto de aprovação.
## Uso: load("res://Tools/lorencia_piloto.gd").build("res://Assets/Environment/Lorencia/piloto.json")

const TILE := 0.96
const HALF := 122.88
const WATER_Y := -1.6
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
static func build(layout_path: String, show_collision := false) -> Node3D:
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
				thing = Node3D.new()
				for part in arrangements[o["arranjo"]]["partes"]:
					var child := _thing(part, opened, kit, shared)
					if child == null:
						continue
					var at: Array = part.get("pos", [0.0, 0.0, 0.0])
					var turn: Array = part.get("rot", [0.0, 0.0, 0.0])
					child.position = Vector3(float(at[0]), float(at[1]), float(at[2]))
					child.rotation_degrees = Vector3(float(turn[0]), float(turn[1]), float(turn[2]))
					child.scale = Vector3.ONE * float(part.get("escala", 1.0))
					thing.add_child(child)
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
			models.append(_meshes(t["arquivo"]))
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
