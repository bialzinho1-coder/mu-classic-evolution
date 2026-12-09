extends SceneTree
## Decisão #109: gera o mapa de obstáculos que o servidor usa pros monstros não atravessarem paredes,
## casas, troncos e cercas. Carrega o cenário de cada mapa, consulta a física numa grade (célula de
## 4 unidades lógicas = 0,48 m) e grava um arquivo C# com os bits (1 = bloqueado) em base64.
## Uso: godot --headless --path Client --script res://Tools/export_obstacles.gd

const SCALE := 0.12
const CELL := 4
# Decisão #119: cada mapa com o seu tamanho (unidades lógicas) e, nos fiéis ao original, o y do mapa no −Z (decisão #117).
# DEC-139, etapa 4: Lorencia é a cena nova, montada pelo mesmo montador do jogo (Tools/lorencia_piloto.gd, sem o desenho
# da colisão). O cenário antigo (lorencia.glb) não gera mais a grade. Conferência sem o Godot:
# python Tools/Lorencia/gerar_grade_servidor.py --saida <pasta> (deve dar a mesma grade, salvo células de tronco no limite).
const LORENCIA_BUILDER := "res://Tools/lorencia_piloto.gd"
const LORENCIA_LAYOUT := "res://Assets/Environment/Lorencia/piloto.json"
const MAPS := {
	1: [LORENCIA_LAYOUT, 2048, true],
	2: ["res://Assets/Environment/noria.glb", 1000, false],
	3: ["res://Assets/Environment/devias.glb", 1000, false],
}
const OUT := "../Server/src/MuClassicEvolution.Server.Persistence/MapObstacles.Data.cs"

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var lines := PackedStringArray()
	for map_id in MAPS.keys():
		var scene: Node3D
		if map_id == 1:
			scene = load(LORENCIA_BUILDER).build(LORENCIA_LAYOUT, false)
		else:
			scene = load(MAPS[map_id][0]).instantiate()
		var map_size: int = MAPS[map_id][1]
		var y_sign := -1.0 if MAPS[map_id][2] else 1.0
		var center := map_size / 2.0
		var grid: int = map_size / CELL
		root.add_child(scene)
		for i in 3:
			await physics_frame
		var space := scene.get_world_3d().direct_space_state
		var box := BoxShape3D.new()
		box.size = Vector3(CELL * SCALE * 0.8, 1.0, CELL * SCALE * 0.8)
		var query := PhysicsShapeQueryParameters3D.new()
		query.shape = box
		query.collide_with_areas = false
		var bits := PackedByteArray()
		bits.resize(grid * grid / 8 + 1)
		var blocked := 0
		for gy in grid:
			for gx in grid:
				var lx := gx * CELL + CELL / 2.0
				var ly := gy * CELL + CELL / 2.0
				query.transform = Transform3D(Basis(), Vector3((lx - center) * SCALE, 1.1, (ly - center) * SCALE * y_sign))
				if space.intersect_shape(query, 1).size() > 0:
					var i := gy * grid + gx
					bits[i >> 3] |= 1 << (i & 7)
					blocked += 1
		print("mapa %d: %d células bloqueadas de %d" % [map_id, blocked, grid * grid])
		lines.append("        [%d] = \"%s\"," % [map_id, Marshalls.raw_to_base64(bits)])
		scene.queue_free()
		await process_frame
	var f := FileAccess.open(OUT, FileAccess.WRITE)
	f.store_string("// Gerado por Client/Tools/export_obstacles.gd (decisão #109) — não editar à mão.\n")
	f.store_string("using System.Collections.Generic;\n\nnamespace MuClassicEvolution.Server.Persistence;\n\npublic static partial class MapObstacles\n{\n")
	f.store_string("    private static readonly Dictionary<int, string> Data = new()\n    {\n")
	f.store_string("\n".join(lines))
	f.store_string("\n    };\n}\n")
	f.close()
	quit()
