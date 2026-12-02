extends SceneTree
## Decisão #109: gera o mapa de obstáculos que o servidor usa pros monstros não atravessarem paredes,
## casas, troncos e cercas. Carrega o cenário de cada mapa, consulta a física numa grade (célula de
## 4 unidades lógicas = 0,48 m) e grava um arquivo C# com os bits (1 = bloqueado) em base64.
## Uso: godot --headless --path Client --script res://Tools/export_obstacles.gd

const SCALE := 0.12
const CELL := 4
const SIZE := 250 # 1000 / CELL
# Decisão #118: Lorencia saiu (o mapa agora tem o tamanho do original; a grade nova vem com o cenário novo, na #119).
const MAPS := {2: "res://Assets/Environment/noria.glb", 3: "res://Assets/Environment/devias.glb"}
const OUT := "../Server/src/MuClassicEvolution.Server.Persistence/MapObstacles.Data.cs"

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	var lines := PackedStringArray()
	for map_id in MAPS.keys():
		var scene: Node3D = load(MAPS[map_id]).instantiate()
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
		bits.resize(SIZE * SIZE / 8 + 1)
		var blocked := 0
		for gy in SIZE:
			for gx in SIZE:
				var lx := gx * CELL + CELL / 2.0
				var ly := gy * CELL + CELL / 2.0
				query.transform = Transform3D(Basis(), Vector3((lx - 500) * SCALE, 1.1, (ly - 500) * SCALE))
				if space.intersect_shape(query, 1).size() > 0:
					var i := gy * SIZE + gx
					bits[i >> 3] |= 1 << (i & 7)
					blocked += 1
		print("mapa %d: %d células bloqueadas de %d" % [map_id, blocked, SIZE * SIZE])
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
