extends RefCounted
## O objeto que dá sentido a um NPC e fica colado nele: os baús do Guardião do Baú, como no MU. Lá o conjunto de baús
## faz parte do próprio Guardião; aqui é um arranjo de objetos soltos (Assets/Environment/Lorencia/arranjos.json),
## ligado ao NPC pelo id em Assets/Models/Npcs/companheiros.json. Vale em qualquer mapa: quem chama é o jogo, antes de
## gerar a malha de navegação (Game.Economy.cs, SpawnNpcCompanions), e põe o resultado no pé do NPC. Não gira com ele.
## A colisão é o jogo que cria (clique e barreira): o herói não atravessa o conjunto (decisão do Diretor, #167).
##
## As peças são abertas pelo mesmo montador de Lorencia (lorencia_piloto.gd), direto do .glb.

const Piloto := preload("res://Tools/lorencia_piloto.gd")
const DATA := "res://Assets/Models/Npcs/companheiros.json"

## O conjunto do NPC, já com o deslocamento e o giro dele, ou null se esse NPC não tem nenhum.
static func build(npc_id: int) -> Node3D:
	if not FileAccess.file_exists(DATA):
		return null
	var data = JSON.parse_string(FileAccess.get_file_as_string(DATA))
	if not (data is Dictionary):
		push_error("companheiros: %s não é um JSON válido" % DATA)
		return null
	var entry = (data.get("npcs", {}) as Dictionary).get(str(npc_id))
	if not (entry is Dictionary):
		return null
	var arrangements = JSON.parse_string(FileAccess.get_file_as_string(String(data.get("arranjos", ""))))
	if not (arrangements is Dictionary) or not arrangements.has(entry.get("arranjo", "")):
		push_error("companheiros: não existe o arranjo %s (NPC %d)" % [entry.get("arranjo", ""), npc_id])
		return null
	var opened := {}
	var group: Node3D = Piloto._arrangement(entry["arranjo"], arrangements, opened, {}, {})
	for file in opened:
		(opened[file] as Node).free()
	group.name = "Companheiro_%d" % npc_id
	var at: Array = entry.get("pos", [0.0, 0.0, 0.0])
	group.position = Vector3(float(at[0]), float(at[1]), float(at[2]))
	group.rotation_degrees = Vector3(0, float(entry.get("giro", 0.0)), 0)
	group.scale = Vector3.ONE * float(entry.get("escala", 1.0))
	return group
