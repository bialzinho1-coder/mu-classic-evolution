extends SceneTree
## VFX, 2026-12-08: filma os efeitos das habilidades do Dark Knight DENTRO do jogo (Game.tscn, offline, com o C# do
## cliente) pela camera do jogo, e mede tempo, tamanho e custo. A habilidade sai pelo caminho normal do jogo
## (CastAreaAsync: clipe, rastro da arma, espera do golpe, efeito, dano offline) pelo ajudante de teste
## AjudanteEfeitos.cs, que fica em Tools/Efeitos/ e so e copiado para Client/Scripts na copia de teste.
## Uso (sempre com timeout, a partir da copia de teste C:\tmp\mu178, com MU_GRAFICOS_ARQUIVO apontando para fora):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este arquivo> -- <pasta de saida> <tomada>
## Uma tomada por execucao (a maquina tem pouca memoria). Tomadas: giratorio_frente, giratorio_lado, giratorio_costas,
## furioso_frente, furioso_lado, furioso_costas, giratorio_andando, giratorio_de_novo, rastro_habilidade,
## golpe_e_ataque_auto, custo (este SEM --fixed-fps: mede o tempo de cada quadro no relogio de verdade).
## Saida: <pasta>/<tomada>/NNNN.jpg, quadros.csv (por quadro), custo.csv e relato.txt.

const HELPER_HERO := "res://Scripts/AjudanteHeroi.cs"
const HELPER_VFX := "res://Scripts/AjudanteEfeitos.cs"

var out_dir := ""
var hero_helper: Node
var vfx: Node
var game: Node
var player: Node3D
var camera: Camera3D
var csv: FileAccess
var log_lines: PackedStringArray = []
var monsters: Array = []
var zoom := 1.0

func _initialize() -> void:
	_run.call_deferred()

func say(text: String) -> void:
	print(text)
	log_lines.append(text)

func toward_camera() -> Vector3:
	var b := camera.global_transform.basis.z
	return Vector3(b.x, 0, b.z).normalized()

func across() -> Vector3:
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func yaw_of(d: Vector3) -> float:
	return atan2(d.x, d.z)

func wait(frames: int) -> void:
	for f in frames:
		hero_helper.Zoom(game, zoom)
		await process_frame

func grab(path: String) -> void:
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_jpg(path, 0.9)

## monstros de prova: dentro da area (2,5 / 4,8 / 6,7 m) e um de fora (8,6 m), todos do lado de la do heroi visto
## pela camera (angulos contados a partir da direcao que se afasta da camera): nenhum fica entre a camera e o heroi
func place_monsters(spot: Vector3) -> void:
	var rings := [[2.5, -55.0], [4.8, 35.0], [6.7, 95.0], [8.6, -110.0]]
	var away := -toward_camera()
	var base := atan2(away.z, away.x)
	for i in monsters.size():
		var r: float = rings[i][0]
		var a := base + deg_to_rad(float(rings[i][1]))
		var at := spot + Vector3(cos(a) * r, 0, sin(a) * r)
		hero_helper.Place(game, int(monsters[i]), hero_helper.ToLogical(at))
		vfx.Tough(game, int(monsters[i]))

func take(name: String, skill: int, spot: Vector3, facing: Vector3, frames := 156, opts := {}) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	hero_helper.Stop(game)
	player.global_position = Vector3(spot.x, player.global_position.y, spot.z)
	if opts.has("no_monsters"):
		monsters_away(spot)
	else:
		place_monsters(spot)
	if opts.has("near"):
		hero_helper.Place(game, int(monsters[0]), hero_helper.ToLogical(spot + opts["near"]))
	vfx.Face(game, yaw_of(facing))
	await wait(30)
	hero_helper.HealHero(game)
	vfx.Face(game, yaw_of(facing))
	var n := 0
	var born := -1
	var cast_at := 6
	var len := 0.0
	var max_reach := 0.0
	var last_clip := ""
	for f in frames:
		if f == cast_at:
			vfx.CastArea(game, skill)
		if opts.has("walk") and f == cast_at + 1:
			vfx.WalkTo(game, spot + opts["walk"])
		if opts.has("recast") and f == cast_at + int(opts["recast"]):
			vfx.CastArea(game, skill)
			say("   %s: golpe de novo no quadro %d" % [name, f])
		if opts.has("kill") and f == cast_at + int(opts["kill"]):
			hero_helper.Kill(game)
			say("   %s: heroi morto no quadro %d (antes do golpe)" % [name, f])
		if opts.has("auto") and f >= cast_at:
			vfx.TryAutoAttack(game, int(opts["auto"]), f == cast_at) # pronto no lancamento; depois o intervalo corre como no jogo
		if not opts.has("kill"):
			hero_helper.HealHero(game)
		await process_frame
		var info: Dictionary = hero_helper.Info(game)
		var c: Dictionary = vfx.Count(game)
		if String(info["clip"]).begins_with("Skill"):
			len = hero_helper.ClipLength(game, String(info["clip"]))
		var reach: float = vfx.BladeReach(game) if skill == 906 else vfx.CrackReach(game)
		max_reach = max(max_reach, reach)
		if born < 0 and int(c["roots"]) > 0:
			born = f
			say("   %s: efeito nasce no quadro %d (%.3f s depois do clique), clipe %s na posicao %.3f s de %.3f s = %.1f%% (velocidade %.2f)" % [
				name, f, (f - cast_at) / 60.0, info["clip"], info["pos"], len, 100.0 * float(info["pos"]) / max(len, 0.001), info["scale"]])
		var ring: float = vfx.RootOffset(game, player)
		csv.store_line("%s;%d;%s;%.4f;%.3f;%d;%d;%d;%d;%d;%.3f;%.3f;%.3f" % [name, f, info["clip"], info["pos"], info["scale"], c["roots"], c["trails"], c["nodes"], c["particles"], c["lights"], reach, ring, player.global_position.distance_to(Vector3(spot.x, player.global_position.y, spot.z))])
		if opts.has("auto") and String(info["clip"]) != last_clip:
			say("   %s: quadro %d clipe %s (posicao %.3f s)" % [name, f, info["clip"], info["pos"]])
		last_clip = String(info["clip"])
		if f % 2 == 0:
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n])
			n += 1
	say("   %s: maior alcance medido do efeito %.2f m (raio da regra %.2f m)" % [name, max_reach, vfx.AreaRadiusMeters()])
	await wait(40)

func monsters_away(spot: Vector3) -> void:
	for id in monsters:
		hero_helper.Place(game, int(id), hero_helper.ToLogical(spot + across() * 60.0))
		hero_helper.Sleep(game, int(id))

## rastro no golpe de habilidade, sem monstro, zoom normal do jogo, foto em todo quadro na parte do golpe
func trail_take(name: String, spot: Vector3, facing: Vector3) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	monsters_away(spot)
	# a habilidade so sai com alguem no alcance: um monstro a 6 m, do lado de la (longe do heroi e do rastro)
	hero_helper.Place(game, int(monsters[0]), hero_helper.ToLogical(spot - toward_camera() * 6.0))
	vfx.Tough(game, int(monsters[0]))
	hero_helper.Stop(game)
	player.global_position = Vector3(spot.x, player.global_position.y, spot.z)
	vfx.Face(game, yaw_of(facing))
	await wait(40)
	var n := 0
	for skill in [907, 906]:
		vfx.Face(game, yaw_of(facing))
		hero_helper.HealHero(game)
		vfx.CastArea(game, skill)
		for k in 70:
			hero_helper.HealHero(game)
			await process_frame
			var info: Dictionary = hero_helper.Info(game)
			var c: Dictionary = vfx.Count(game)
			csv.store_line("%s;%d;%s;%.4f;%.3f;%d;%d;%d;%d;%d;0;0;0" % [name, n, info["clip"], info["pos"], info["scale"], c["roots"], c["trails"], c["nodes"], c["particles"], c["lights"]])
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n])
			n += 1
		await wait(70)

## ---- custo: tempo de cada quadro no relogio de verdade (sem --fixed-fps, sem vsync, sem limite de quadros), com o
## desenho da cpu e da gpu medidos pelo Godot no mesmo quadro. Nada de foto nem contagem durante a medida.
var cost: FileAccess

func series(label: String, seconds: float, spawn := Callable()) -> Dictionary:
	var vp := root.get_viewport_rid()
	var frames: Array = []
	var spawn_ms := 0.0
	var spawn_frame := -1.0
	var last := Time.get_ticks_usec()
	var end := last + int(seconds * 1000000.0)
	var f := 0
	while Time.get_ticks_usec() < end:
		if f == 0 and spawn.is_valid():
			spawn_ms = spawn.call()
		await process_frame
		var now := Time.get_ticks_usec()
		var ms := (now - last) / 1000.0
		last = now
		var cpu := RenderingServer.viewport_get_measured_render_time_cpu(vp)
		var gpu := RenderingServer.viewport_get_measured_render_time_gpu(vp)
		if f == 0 and spawn.is_valid():
			spawn_frame = ms
		frames.append(ms)
		cost.store_line("%s;%d;%.3f;%.3f;%.3f" % [label, f, ms, cpu, gpu])
		f += 1
	var sorted := frames.duplicate()
	sorted.sort()
	var sum := 0.0
	for x in frames:
		sum += x
	var res := {"frames": frames.size(), "avg": sum / max(frames.size(), 1), "p95": sorted[int(sorted.size() * 0.95)] if sorted.size() > 0 else 0.0,
		"max": sorted[-1] if sorted.size() > 0 else 0.0, "spawn_ms": spawn_ms, "spawn_frame": spawn_frame}
	return res

func cost_case(skill: int, copies: int, spot: Vector3) -> void:
	var r: float = vfx.AreaRadiusMeters()
	var at := Vector3(spot.x, player.global_position.y, spot.z)
	hero_helper.Stop(game)
	await wait(30)
	var obj_before := int(Performance.get_monitor(Performance.OBJECT_COUNT))
	var res_before := int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))
	var before := await series("%d_%dx_antes" % [skill, copies], 1.0)
	var spawn := func() -> float:
		var ms: float = vfx.SpawnMany(game, skill, at, r, copies)
		hero_helper.PlayAction(game, "SkillSpin" if skill == 906 else "SkillDown", 0.9)
		for i in copies:
			vfx.StartTrail(game, Color(0.42, 0.76, 1.0) if skill == 906 else Color(1.0, 0.36, 0.05))
		return ms
	var during := await series("%d_%dx_durante" % [skill, copies], 1.9, spawn)
	var c: Dictionary = vfx.Count(game)
	await wait(30)
	var after := await series("%d_%dx_depois" % [skill, copies], 0.6)
	var left: Dictionary = vfx.Count(game)
	say("   %d com %d copia(s): quadro antes %.2f ms (p95 %.2f, pior %.2f, %d quadros) | quadro do golpe %.2f ms (criar: %.2f ms) | durante %.2f ms (p95 %.2f, pior %.2f, %d quadros) | depois %.2f ms" % [
		skill, copies, before["avg"], before["p95"], before["max"], before["frames"], during["spawn_frame"], during["spawn_ms"],
		during["avg"], during["p95"], during["max"], during["frames"], after["avg"]])
	say("      no fim da medida ainda vivos: %s | depois: raizes %d, vivas %d, rastros %d, nos %d | objetos %d -> %d, recursos %d -> %d" % [
		str(c), left["roots"], left["live"], left["trails"], left["nodes"], obj_before, int(Performance.get_monitor(Performance.OBJECT_COUNT)),
		res_before, int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))])

func cost_photo(skill: int, spot: Vector3) -> void:
	var at := Vector3(spot.x, player.global_position.y, spot.z)
	vfx.SpawnMany(game, skill, at, vfx.AreaRadiusMeters(), 10)
	var t0 := Time.get_ticks_msec()
	while Time.get_ticks_msec() - t0 < (450 if skill == 906 else 520):
		await process_frame
	var c: Dictionary = vfx.Count(game)
	await grab("%s/custo_dez_vivos_%d.jpg" % [out_dir, skill])
	say("   foto com as dez copias vivas (%d): %s" % [skill, str(c)])
	await wait(150)

func _run() -> void:
	var args := []
	for a in OS.get_cmdline_user_args():
		if not String(a).begins_with("--"):
			args.append(a)
	if args.size() < 1:
		print("uso: -- <pasta de saida> [so_custo]")
		quit(1)
		return
	out_dir = args[0]
	var mode: String = args[1] if args.size() > 1 else "custo"
	DirAccess.make_dir_recursive_absolute(out_dir)
	for h in [HELPER_HERO, HELPER_VFX]:
		if not ResourceLoader.exists(h):
			print("ERRO: falta o ajudante de teste %s" % h)
			quit(1)
			return
	hero_helper = load(HELPER_HERO).new()
	root.add_child(hero_helper)
	vfx = load(HELPER_VFX).new()
	root.add_child(vfx)
	hero_helper.SetMap(1)
	hero_helper.SetClass(1)
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), true)
	await wait(240)
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	csv = FileAccess.open("%s/quadros.csv" % out_dir, FileAccess.WRITE)
	csv.store_line("tomada;quadro;clipe;posicao;velocidade;raizes;rastros;nos;particulas;luzes;alcance_m;anel_ao_heroi_m;heroi_andou_m")
	cost = FileAccess.open("%s/custo.csv" % out_dir, FileAccess.WRITE)
	cost.store_line("fase;quadro;quadro_ms;desenho_cpu_ms;desenho_gpu_ms")
	var names := []
	for c in hero_helper.Clips(game):
		names.append("%s %.3f s" % [c, hero_helper.ClipLength(game, c)])
	say("clipes do heroi no jogo: %s" % ", ".join(names))
	say("raio da area: %.2f m (AreaRadiusUnits 60 x WorldScale %.2f)" % [vfx.AreaRadiusMeters(), vfx.WorldScale()])

	# um lugar no campo, com quatro monstros acordados
	var spot := Vector3.ZERO
	for m in hero_helper.List(game):
		if not m["alive"] or m["dormant"]:
			continue
		var at: Vector3 = m["at"]
		player.global_position = Vector3(at.x, player.global_position.y, at.z) - across() * 10.0
		await wait(3)
		if not hero_helper.Info(game)["in_town"]:
			spot = player.global_position
			break
	for m in hero_helper.List(game):
		if m["alive"] and not m["dormant"] and monsters.size() < 4:
			monsters.append(int(m["id"]))
		elif (m["at"] as Vector3).distance_to(spot) < 40.0:
			hero_helper.Sleep(game, int(m["id"]))
	say("lugar no campo %s; monstros de prova %s" % [str(spot), str(monsters)])
	hero_helper.Wear(game, -1, true)

	var front := toward_camera()
	var side := across()
	say("tomada: %s" % mode)
	match mode:
		"giratorio_frente": await take(mode, 906, spot, front)
		"giratorio_lado": await take(mode, 906, spot, side)
		"giratorio_costas": await take(mode, 906, spot, -front)
		"furioso_frente": await take(mode, 907, spot, front)
		"furioso_lado": await take(mode, 907, spot, side)
		"furioso_costas": await take(mode, 907, spot, -front)
		"giratorio_andando":
			await take(mode, 906, spot, side, 150, {"walk": side * 6.0})
		"giratorio_de_novo":
			await take(mode, 906, spot, side, 170, {"recast": 60})
		"golpe_e_ataque_auto":
			# um monstro colado na frente do heroi: o ataque automatico tenta bater todo quadro durante o golpe
			await take(mode, 906, spot, side, 90, {"auto": int(monsters[0]), "near": side * 1.4})
		"rastro_habilidade": await trail_take(mode, spot, side)
		"baixo_giratorio", "baixo_furioso":
			vfx.SetQuality(game, 0)
			await wait(30)
			say("qualidade de graficos: Baixo")
			await take(mode, 906 if mode == "baixo_giratorio" else 907, spot, side, 120)
		"morto_antes_do_golpe":
			await take(mode, 907, spot, side, 60, {"kill": 3})
			say("   %s: efeitos criados depois da morte: %s" % [mode, str(vfx.Count(game))])
		"custo":
			monsters_away(spot)
			DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
			Engine.max_fps = 0
			await wait(60)
			say("medida sem vsync e sem limite de quadros; qualidade de graficos padrao do jogo")
			for skill in [906, 907]:
				await cost_case(skill, 1, spot)
				await cost_case(skill, 10, spot)
			for skill in [906, 907]:
				await cost_photo(skill, spot)
		"custo_repete":
			# o mesmo golpe de um heroi tres vezes: o primeiro paga a preparacao do desenho, os outros nao?
			monsters_away(spot)
			DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
			Engine.max_fps = 0
			await wait(60)
			for skill in [906, 906, 906, 907, 907, 907]:
				await cost_case(skill, 1, spot)
	_end(0)

func _end(code: int) -> void:
	if csv != null:
		csv.close()
	if cost != null:
		cost.close()
	var f := FileAccess.open("%s/relato.txt" % out_dir, FileAccess.WRITE)
	f.store_string("\n".join(log_lines) + "\n")
	f.close()
	print("FIM")
	quit(code)
