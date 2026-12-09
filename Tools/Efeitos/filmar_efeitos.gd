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

## ---- lote 1: golpes de arma de alvo unico (CastSingleAsync), um monstro a 2 m na frente do heroi ----
const STRIKES := {"ascendente": 903, "estocada": 902, "ciclone": 904, "corte": 905, "descendente": 901, "empalar": 910, "mortal": 908}
const STRIKE_CLIPS := ["SkillUp", "SkillThrust", "SkillSpin", "SkillSlash", "SkillDown", "SkillThrust"]

func strike_take(name: String, skill: int, spot: Vector3, facing: Vector3, opts := {}) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	say("   %s: %s" % [name, vfx.WeaponFor(skill)])
	monsters_away(spot)
	var dist: float = float(opts.get("dist", 2.0))
	var target_at := spot + facing * dist
	hero_helper.Place(game, int(monsters[0]), hero_helper.ToLogical(target_at))
	vfx.Tough(game, int(monsters[0]))
	# lote 2: vizinhos colados ao alvo (1 casa = 1,2 m), um de cada lado da linha do golpe
	var near := []
	for i in int(opts.get("vizinhos", 0)):
		var at: Vector3 = target_at + facing.cross(Vector3.UP).normalized() * (1.2 if i == 0 else -1.2)
		hero_helper.Place(game, int(monsters[i + 1]), hero_helper.ToLogical(at))
		vfx.Tough(game, int(monsters[i + 1]))
		near.append(Vector3(at.x, player.global_position.y, at.z))
	var spread := 0.0
	var helix := 0.0
	hero_helper.Stop(game)
	player.global_position = Vector3(spot.x, player.global_position.y, spot.z)
	vfx.Face(game, yaw_of(facing))
	await wait(40)
	hero_helper.HealHero(game)
	var cast_at := 6
	var born := -1
	var n := 0
	var len := 0.0
	var top := 0.0
	var far := 0.0
	var low := 99.0
	var gone := -1
	for f in 100:
		if f == cast_at:
			if not vfx.CastSingle(game, skill, int(monsters[0])):
				say("   %s: ERRO monstro de prova sumiu" % name)
		if opts.has("kill") and f == cast_at + int(opts["kill"]):
			hero_helper.Kill(game)
			say("   %s: heroi morto no quadro %d (antes do golpe)" % [name, f])
		if not opts.has("kill"):
			hero_helper.HealHero(game)
		vfx.HideLabels(game) # so no teste: o nome/vida do monstro cobria o efeito nas tomadas de frente
		await process_frame
		vfx.HideLabels(game)
		var info: Dictionary = hero_helper.Info(game)
		var c: Dictionary = vfx.Count(game)
		var st: Dictionary = vfx.StrikeInfo(game, player)
		if String(info["clip"]).begins_with("Skill"):
			len = hero_helper.ClipLength(game, String(info["clip"]))
		if String(st["name"]) != "":
			top = max(top, float(st["top"]))
			low = min(low, float(st["low"]))
			far = max(far, float(st["far"]))
		if born < 0 and String(st["name"]) != "":
			born = f
			if near.size() > 0:
				var arr: Array[Vector3] = []
				for p in near:
					arr.append(p)
				var tgt := Vector3(target_at.x, player.global_position.y, target_at.z)
				say("   %s: SIMULACAO da D3 (a regra de hoje e alvo unico): vento ate %d vizinho(s) a 1,2 m do alvo acrescentado no quadro do golpe: %s" % [
					name, near.size(), str(vfx.SimulateNeighbors(game, tgt, arr))])
			say("   %s: %s nasce no quadro %d (%.3f s depois do clique), clipe %s na posicao %.3f s de %.3f s = %.1f%% (velocidade %.2f)" % [
				name, st["name"], f, (f - cast_at) / 60.0, info["clip"], info["pos"], len, 100.0 * float(info["pos"]) / max(len, 0.001), info["scale"]])
		if born >= 0 and gone < 0 and int(c["roots"]) == 0:
			gone = f
		if skill == 908:
			var sp: Dictionary = vfx.DeathStabSpread(game, Vector3(target_at.x, player.global_position.y, target_at.z))
			spread = max(spread, float(sp["spread"]))
			helix = max(helix, float(sp["helix"]))
		csv.store_line("%s;%d;%s;%.4f;%.3f;%d;%d;%d;%d;%d;%.3f;0;0" % [name, f, info["clip"], info["pos"], info["scale"], c["roots"], c["trails"], c["nodes"], c["particles"], c["lights"], float(st["far"]) if st.has("far") else 0.0])
		if f >= cast_at and f < cast_at + 80:
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n])
			if born >= 0 and f == born + 4:
				await grab("%s/%s/impacto.jpg" % [out_dir, name])
			n += 1
	if born >= 0:
		say("   %s: forma do golpe: alcance a frente %.2f m dos pes do heroi, de %.2f a %.2f m de altura; alvo a %.2f m; efeito todo some no quadro %d (%.2f s depois de nascer)" % [
			name, far, low, top, dist, gone, (gone - born) / 60.0 if gone > 0 else -1.0])
		if skill == 908:
			say("   %s: em volta do alvo o efeito chega a %.2f m dele (vizinhos a 1,2 m: %d); espiral com ate %.2f m de largura" % [name, spread, near.size(), helix])
	else:
		say("   %s: nenhum golpe de arma nasceu" % name)
	await wait(30)
	say("   %s: depois: %s" % [name, str(vfx.Count(game))])

func cost_strike(style: int, copies: int, spot: Vector3) -> void:
	var at := Vector3(spot.x, player.global_position.y, spot.z)
	hero_helper.Stop(game)
	await wait(30)
	var res_before := int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))
	var label := "%s_%dx" % [vfx.StyleName(style), copies]
	var before := await series(label + "_antes", 1.0)
	var spawn := func() -> float:
		var ms: float = vfx.SpawnStrikes(game, style, at, copies)
		hero_helper.PlayAction(game, STRIKE_CLIPS[style], 0.8)
		for i in copies:
			vfx.StartTrail(game, vfx.StyleColor(style))
		return ms
	var during := await series(label + "_durante", 0.9, spawn)
	await wait(30)
	var left: Dictionary = vfx.Count(game)
	say("   %s com %d copia(s): quadro antes %.2f ms (p95 %.2f) | quadro do golpe %.2f ms (criar: %.2f ms) | durante %.2f ms (p95 %.2f, pior %.2f, %d quadros) | depois: raizes %d, rastros %d, vivas %d | recursos %d -> %d" % [
		vfx.StyleName(style), copies, before["avg"], before["p95"], during["spawn_frame"], during["spawn_ms"],
		during["avg"], during["p95"], during["max"], during["frames"], left["roots"], left["trails"], left["live"],
		res_before, int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))])

func cost_mortal(copies: int, nb: int, spot: Vector3) -> void:
	var at := Vector3(spot.x, player.global_position.y, spot.z)
	hero_helper.Stop(game)
	await wait(30)
	var res_before := int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))
	var label := "Mortal_%dviz_%dx" % [nb, copies]
	var before := await series(label + "_antes", 1.0)
	var spawn := func() -> float:
		var ms: float = vfx.SpawnDeathStabs(game, at, copies, nb)
		hero_helper.PlayAction(game, "SkillThrust", 0.8)
		for i in copies:
			vfx.StartTrail(game, Color(0.55, 0.28, 1.0))
		return ms
	var during := await series(label + "_durante", 0.9, spawn)
	await wait(30)
	var left: Dictionary = vfx.Count(game)
	say("   %s: quadro antes %.2f ms (p95 %.2f) | quadro do golpe %.2f ms (criar: %.2f ms) | durante %.2f ms (p95 %.2f, pior %.2f, %d quadros) | depois: raizes %d, rastros %d, vivas %d | recursos %d -> %d" % [
		label, before["avg"], before["p95"], during["spawn_frame"], during["spawn_ms"],
		during["avg"], during["p95"], during["max"], during["frames"], left["roots"], left["trails"], left["live"],
		res_before, int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))])

## ---- lote 3: Defesa (911) e Fortaleza Maior (909) no proprio heroi (CastBuffAsync) ----
const BUFFS := {"defesa": 911, "fortaleza": 909}

## opts: frames (quantos quadros filmar), andar (anda e ataca no meio), encurtar (s, so a Fortaleza), matar (quadro),
## comparar (as auras que ja existem ao lado, no quadro do lancamento)
func buff_take(name: String, skill: int, spot: Vector3, facing: Vector3, opts := {}) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	monsters_away(spot)
	hero_helper.Stop(game)
	player.global_position = Vector3(spot.x, player.global_position.y, spot.z)
	vfx.Face(game, yaw_of(facing))
	await wait(40)
	hero_helper.HealHero(game)
	var frames: int = int(opts.get("frames", 70))
	var cast_at := 6
	var launch_name := "Vfx_BuffDefenseLaunch" if skill == 911 else "Vfx_BuffFortitudeLaunch"
	var hold_name := "Vfx_BuffDefense" if skill == 911 else "Vfx_BuffFortitude"
	var launch := -1
	var hold := -1
	var hold_gone := -1
	var buff_end := -1
	var n := 0
	var alphas := []
	var died := -1
	var reborn := -1
	var was_dead := false
	for f in frames + cast_at:
		if f == cast_at:
			vfx.CastBuff(game, skill)
		if f == cast_at + 2 and opts.has("encurtar"):
			vfx.ShortenFortitude(game, float(opts["encurtar"]))
			say("   %s: SO NO TESTE a Fortaleza foi encurtada para acabar %.1f s depois do clique (para filmar o fim)" % [name, float(opts["encurtar"])])
		if opts.has("renascer") and f == cast_at + int(opts["renascer"]):
			hero_helper.Kill(game)
			say("   %s: heroi morto no quadro %d (%.2f s depois do clique), com o buff ativo; o jogo o faz renascer 3,5 s depois (RespawnDelay)" % [name, f, (f - cast_at) / 60.0])
		if opts.has("matar") and f == cast_at + int(opts["matar"]):
			hero_helper.Kill(game)
			say("   %s: heroi morto no quadro %d (%.2f s depois do clique), com o buff ativo" % [name, f, (f - cast_at) / 60.0])
		if opts.has("andar"):
			if f == cast_at + 90:
				hero_helper.WalkTo(game, Vector3(spot.x, player.global_position.y, spot.z) + facing * 3.5)
			if f == cast_at + 180:
				hero_helper.Place(game, int(monsters[0]), hero_helper.ToLogical(player.global_position + facing * 1.6))
				vfx.Tough(game, int(monsters[0]))
				hero_helper.Attack(game, int(monsters[0]))
		if not opts.has("matar") and not opts.has("renascer"):
			hero_helper.HealHero(game)
		vfx.HideLabels(game)
		await process_frame
		vfx.HideLabels(game)
		var info: Dictionary = hero_helper.Info(game)
		var c: Dictionary = vfx.Count(game)
		var roots: PackedStringArray = vfx.Roots(game)
		var left: Dictionary = vfx.BuffLeft(game)
		var key := "defesa" if skill == 911 else "fortaleza"
		if launch < 0 and roots.has(launch_name):
			launch = f
			var len: float = hero_helper.ClipLength(game, String(info["clip"])) if String(info["clip"]) != "" else 0.0
			say("   %s: lancamento nasce no quadro %d (%.3f s depois do clique), clipe %s na posicao %.3f s de %.3f s = %.1f%% (velocidade %.2f)" % [
				name, f, (f - cast_at) / 60.0, info["clip"], info["pos"], len, 100.0 * float(info["pos"]) / max(len, 0.001), info["scale"]])
			if opts.has("comparar"):
				var side := across()
				var p := Vector3(spot.x, player.global_position.y, spot.z)
				vfx.OldAuras(game, p - side * 2.6, p + side * 2.6, p + side * 5.2)
				say("   %s: ao lado, as auras que ja existem: Dano/Defesa Maior (dourada, a esquerda), Barreira de Alma (dourada + anel azul, a direita), Cura (verde, mais a direita)" % name)
		if hold < 0 and roots.has(hold_name):
			hold = f
		if f > cast_at + 2 and buff_end < 0 and (float(left[key]) <= 0.0 or bool(left["morto"])):
			buff_end = f
		if hold >= 0 and hold_gone < 0 and not roots.has(hold_name):
			hold_gone = f
		alphas.append(vfx.HoldAlpha(game, hold_name))
		var dead_now: bool = vfx.Dead(game)
		if dead_now and not was_dead and died < 0:
			died = f
		if was_dead and not dead_now and reborn < 0:
			reborn = f
		was_dead = dead_now
		csv.store_line("%s;%d;%s;%.4f;%.3f;%d;%d;%d;%d;%d;%.3f;0;0" % [name, f, info["clip"], info["pos"], info["scale"], c["roots"], c["trails"], c["nodes"], c["particles"], c["lights"], float(left[key])])
		if f >= cast_at:
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n])
			n += 1
	say("   %s: sinal continuo de %d a %s; o buff acabou (relogio do cliente ou morte) no quadro %s; o sinal sumiu no quadro %s%s" % [
		name, hold, "o fim da tomada" if hold_gone < 0 else str(hold_gone), str(buff_end), str(hold_gone),
		"" if hold_gone < 0 or buff_end < 0 else " (%.2f s depois)" % ((hold_gone - buff_end) / 60.0)])
	var show := func(label: String, at: int) -> void:
		if at < 0:
			return
		var seq := []
		for i in range(max(0, at - 2), min(alphas.size(), at + 16)):
			seq.append("%.2f" % float(alphas[i]))
		say("   %s: forca do sinal quadro a quadro a partir de %s (quadro %d - 2): %s" % [name, label, at, " ".join(seq)])
	if died >= 0 and not opts.has("matar"):
		show.call("a morte", died)
	if reborn >= 0:
		say("   %s: renasceu no quadro %d (%.2f s depois da morte); relogio dos buffs no fim da tomada: %s" % [name, reborn, (reborn - died) / 60.0, str(vfx.BuffLeft(game))])
		show.call("o renascer", reborn)
	if buff_end >= 0 and not opts.has("matar") and died < 0:
		show.call("o fim pelo relogio", buff_end)
	await wait(30)
	say("   %s: depois: %s" % [name, str(vfx.Count(game))])

func cost_buffs(copies: int, seconds: float, spot: Vector3) -> void:
	var at := Vector3(spot.x, player.global_position.y, spot.z)
	hero_helper.Stop(game)
	await wait(30)
	var res_before := int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))
	var label := "sinais_%dx" % copies
	var before := await series(label + "_antes", 2.0)
	var spawn := func() -> float:
		return vfx.SpawnBuffHolds(game, at, copies, seconds)
	var during := await series(label + "_durante", seconds - 0.2, spawn)
	var mid: Dictionary = vfx.Count(game)
	await wait(90)
	var left: Dictionary = vfx.Count(game)
	say("   %s (Defesa + Fortaleza em cada um, %.0f s): quadro antes %.2f ms (p95 %.2f) | criar %.2f ms, quadro da criacao %.2f ms | durante %.2f ms (p95 %.2f, pior %.2f, %d quadros) | no fim da medida: %s | depois: raizes %d, vivas %d, nos %d | recursos %d -> %d" % [
		label, seconds, before["avg"], before["p95"], during["spawn_ms"], during["spawn_frame"], during["avg"], during["p95"], during["max"], during["frames"],
		str(mid), left["roots"], left["live"], left["nodes"], res_before, int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))])

## ---- integracao: o movimento proprio de cada habilidade (glb aprovado, so no teste) + o efeito ----
const HAB_GLB := "C:/tmp/heroi_hab/hero_knight_hab8.glb"
const HAB_CLIPS := ["SkillRage", "SkillDeathStab", "SkillImpale", "SkillCyclone", "SkillDefense", "SkillSlash"]
const JUNTO := {"ascendente": 903, "estocada": 902, "ciclone": 904, "corte": 905, "descendente": 901, "empalar": 910, "mortal": 908,
	"giratorio": 906, "furioso": 907, "defesa": 911, "fortaleza": 909}

func load_hab_clips() -> void:
	var got := []
	for c in HAB_CLIPS:
		got.append("%s %s" % [c, "ok" if hero_helper.ReplaceClip(game, HAB_GLB, c) else "FALHOU"])
	say("clipes novos carregados de %s (so no teste, o glb do projeto nao muda): %s" % [HAB_GLB, ", ".join(got)])

## do Idle ao Idle, foto em todo quadro; mede o clipe, a fracao no nascimento e a ponta da espada contra a forma
func junto_take(name: String, skill: int, spot: Vector3, facing: Vector3) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	monsters_away(spot)
	hero_helper.Stop(game)
	player.global_position = Vector3(spot.x, player.global_position.y, spot.z)
	var area := skill == 906 or skill == 907
	var buff := skill == 909 or skill == 911
	var dist := 2.4 if skill in [902, 908, 904, 905, 903] else 3.6
	if not buff:
		hero_helper.Place(game, int(monsters[0]), hero_helper.ToLogical(spot + facing * (2.0 if area else dist)))
		vfx.Tough(game, int(monsters[0]))
	vfx.Face(game, yaw_of(facing))
	await wait(40)
	hero_helper.HealHero(game)
	var cast_at := 6
	var born := -1
	var n := 0
	var prev_tip := Vector3.ZERO
	var tips := {}
	var clips := []
	var back_idle := -1
	for f in 200:
		if f == cast_at:
			if buff:
				vfx.CastBuff(game, skill)
			elif area:
				vfx.CastArea(game, skill)
			else:
				vfx.CastSingle(game, skill, int(monsters[0]))
		hero_helper.HealHero(game)
		vfx.HideLabels(game)
		await process_frame
		vfx.HideLabels(game)
		var info: Dictionary = hero_helper.Info(game)
		var clip := String(info["clip"])
		if clips.is_empty() or clips[-1] != clip:
			clips.append(clip)
		var bl: Dictionary = vfx.Blade(game)
		var tip: Vector3 = bl["tip"] if bl.has("tip") else Vector3.ZERO
		var roots: PackedStringArray = vfx.Roots(game)
		var any := false
		for r in roots:
			if not String(r).begins_with("Vfx_Prewarm"):
				any = true
		if born < 0 and f > cast_at and any:
			born = f
			var len: float = hero_helper.ClipLength(game, clip) if clip != "" else 0.0
			say("   %s: efeito %s nasce no quadro %d (%.3f s depois do clique), clipe %s na posicao %.3f s de %.3f s = fracao %.3f (velocidade %.2f)" % [
				name, ", ".join(roots), f, (f - cast_at) / 60.0, clip, info["pos"], len, float(info["pos"]) / max(len, 0.001), info["scale"]])
		if born >= 0 and f - born in [0, 3] and bl.has("tip") and not buff:
			var fw: Vector3 = vfx.HeroForward(game)
			var rt := fw.cross(Vector3.UP)
			var v := tip - prev_tip
			var hv := Vector3(v.dot(fw), v.y, v.dot(rt))
			var near: Dictionary = vfx.NearestShape(game, tip, player)
			var grip: Vector3 = bl["grip"]
			var ax := (tip - grip).normalized()
			say("   %s: +%d quadros: ponta da espada a %.2f m de altura, %.2f m a frente; a ponta anda (frente %+.2f, cima %+.2f, direita %+.2f) m/quadro; lamina aponta (frente %+.2f, cima %+.2f, direita %+.2f); forma mais perto da ponta: %.2f m (vertice a %.2f m de altura, %s)" % [
				name, f - born, tip.y - player.global_position.y, (tip - player.global_position).dot(fw), hv.x, hv.y, hv.z,
				ax.dot(fw), ax.y, ax.dot(rt), float(near["dist"]), float(near["height"]), near["name"]])
		prev_tip = tip
		if born >= 0 and back_idle < 0 and clip.begins_with("Idle") and f > born + 10:
			back_idle = f
		csv.store_line("%s;%d;%s;%.4f;%.3f;%d;0;0;0;0;0;0;0" % [name, f, clip, info["pos"], info["scale"], roots.size()])
		if f >= cast_at - 3:
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n])
			n += 1
		if back_idle >= 0 and f > back_idle + 12:
			break
	say("   %s: clipes que tocaram: %s; de volta ao Idle no quadro %d" % [name, " -> ".join(clips), back_idle])
	await wait(20)
	say("   %s: depois: %s" % [name, str(vfx.Count(game))])

## ---- lote 4: Combo (#87): golpe de arma -> orbe -> outro orbe que fecha, pelo caminho normal (CastSingle/CastArea) ----
const COMBO_SEQ := {"giratorio": [902, 908, 906], "furioso": [902, 906, 907], "mortal": [902, 906, 908]}
const COMBO_GAP := 54 # quadros entre um golpe e o proximo (0,9 s): os tres cabem na janela de 3 s

func combo_take(name: String, closer: String, spot: Vector3, facing: Vector3, opts := {}) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	monsters_away(spot)
	hero_helper.Stop(game)
	player.global_position = Vector3(spot.x, player.global_position.y, spot.z)
	var seq: Array = COMBO_SEQ[closer]
	var side := facing.cross(Vector3.UP)
	# o alvo a 2 m na frente; mais dois em volta (dentro da area) para o fechamento com area mostrar varios atingidos
	hero_helper.Place(game, int(monsters[0]), hero_helper.ToLogical(spot + facing * 2.0))
	hero_helper.Place(game, int(monsters[1]), hero_helper.ToLogical(spot + side * 2.2 + facing * 0.4))
	hero_helper.Place(game, int(monsters[2]), hero_helper.ToLogical(spot - side * 2.0 + facing * 0.8))
	for i in 3:
		vfx.Tough(game, int(monsters[i]))
	vfx.Face(game, yaw_of(facing))
	await wait(40)
	hero_helper.HealHero(game)
	var force: bool = not opts.get("sem", false)
	say("   %s: sequencia %s; Combo %s" % [name, str(seq), "forcado pelo ajudante (estado local, mesma regra QuestRules.RegisterCombo, no relogio do jogo)" if force else "DESLIGADO (o mesmo 3o golpe sem Combo)"])
	var casts := [6, 6 + COMBO_GAP, 6 + 2 * COMBO_GAP]
	var n := 0
	var combo_born := -1
	var combo_gone := -1
	var strike_born := -1
	var last_roots := 0
	var frames: int = opts.get("frames", 6 + 2 * COMBO_GAP + 80)
	for f in frames:
		var k := casts.find(f)
		if k >= 0:
			var sk: int = seq[k]
			var closed: bool = vfx.ComboStep(game, sk, f / 60.0) if force else false
			if sk == 906 or sk == 907:
				vfx.CastArea(game, sk)
			else:
				vfx.CastSingle(game, sk, int(monsters[0]))
			say("   %s: golpe %d (%d de 3) no quadro %d%s" % [name, sk, k + 1, f, "; fechou o Combo pela regra" if closed else ""])
		hero_helper.HealHero(game)
		vfx.HideLabels(game)
		await process_frame
		vfx.HideLabels(game)
		var roots: PackedStringArray = vfx.Roots(game)
		var has_combo := false
		var closing := false
		for r in roots:
			if String(r) == "Vfx_Combo":
				has_combo = true
			elif f > casts[2] and not String(r).begins_with("Vfx_Prewarm") and String(r) != "Vfx_Combo":
				closing = true
		if f > casts[2] and strike_born < 0 and closing and roots.size() > last_roots:
			strike_born = f
		last_roots = roots.size()
		if has_combo and combo_born < 0:
			combo_born = f
			var info: Dictionary = hero_helper.Info(game)
			var clip := String(info["clip"])
			var len: float = hero_helper.ClipLength(game, clip) if clip != "" else 0.0
			say("   %s: Combo nasce no quadro %d (%.3f s depois do 3o clique), clipe %s na posicao %.3f s de %.3f s = fracao %.3f; efeito do golpe que fechou nasceu no quadro %d; raizes: %s" % [
				name, f, (f - casts[2]) / 60.0, clip, info["pos"], len, float(info["pos"]) / max(len, 0.001), strike_born, ", ".join(roots)])
		if combo_born >= 0 and combo_gone < 0 and not has_combo:
			combo_gone = f
			say("   %s: Combo some no quadro %d (%.2f s depois de nascer)" % [name, f, (f - combo_born) / 60.0])
		if true: # a sequencia inteira dos tres golpes (foto n = quadro f)
			await grab("%s/%s/%04d.jpg" % [out_dir, name, n])
			n += 1
	if combo_born < 0:
		say("   %s: nenhum Combo nasceu%s" % [name, "" if force else " (esperado: Combo desligado)"])
	await wait(90) # o Giratorio que fechou vive ~1,6 s: espera tudo acabar antes de contar as sobras
	say("   %s: depois: %s" % [name, str(vfx.Count(game))])

func cost_combo(copies: int, area: bool, spot: Vector3) -> void:
	var at := Vector3(spot.x, player.global_position.y, spot.z)
	hero_helper.Stop(game)
	await wait(30)
	var res_before := int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))
	var label := "Combo_%s_%dx" % ["area" if area else "mortal", copies]
	var before := await series(label + "_antes", 1.0)
	var spawn := func() -> float:
		return vfx.SpawnCombos(game, at, copies, area)
	var during := await series(label + "_durante", 0.9, spawn)
	await wait(30)
	var left: Dictionary = vfx.Count(game)
	say("   %s: quadro antes %.2f ms (p95 %.2f) | quadro da criacao %.2f ms (criar: %.2f ms) | durante %.2f ms (p95 %.2f, pior %.2f, %d quadros) | depois: raizes %d, vivas %d, nos %d | recursos %d -> %d" % [
		label, before["avg"], before["p95"], during["spawn_frame"], during["spawn_ms"],
		during["avg"], during["p95"], during["max"], during["frames"], left["roots"], left["live"], left["nodes"],
		res_before, int(Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT))])

## herói a 6 m usa o golpe pelo atalho (UseSkillSlot): anda ate o alcance e solta; mede a distancia no lancamento
func approach_take(name: String, skill: int, spot: Vector3, facing: Vector3) -> void:
	DirAccess.make_dir_recursive_absolute("%s/%s" % [out_dir, name])
	monsters_away(spot)
	hero_helper.Stop(game)
	player.global_position = Vector3(spot.x, player.global_position.y, spot.z)
	var target_at := spot + facing * 6.0
	hero_helper.Place(game, int(monsters[0]), hero_helper.ToLogical(target_at))
	vfx.Tough(game, int(monsters[0]))
	vfx.Face(game, yaw_of(facing))
	await wait(40)
	hero_helper.HealHero(game)
	say("   %s: nivel do heroi so no teste (estado local): %d" % [name, vfx.SetLevel(game, 30)])
	var slot: int = vfx.PutInSlot(game, skill, int(monsters[0]))
	say("   %s: golpe no atalho %d; alcance pela regra (ReachOf) %.2f m" % [name, slot, vfx.ReachOf(game, skill)])
	var n := 0
	var cast := -1
	var born := -1
	for f in 300:
		if f == 6:
			say("   %s: antes do atalho: %s" % [name, vfx.WhyNot(game, skill)])
			vfx.UseSlot(game, slot)
		hero_helper.HealHero(game)
		vfx.HideLabels(game)
		await process_frame
		vfx.HideLabels(game)
		var info: Dictionary = hero_helper.Info(game)
		var d := Vector2(player.global_position.x - target_at.x, player.global_position.z - target_at.z).length()
		if cast < 0 and String(info["clip"]).begins_with("Skill"):
			cast = f
			say("   %s: lancou no quadro %d (%.2f s depois do clique no atalho) com o heroi a %.2f m do alvo (%.2f casas)" % [name, f, (f - 6) / 60.0, d, d / 1.2])
		if born < 0 and vfx.Roots(game).size() > 0 and cast >= 0:
			born = f
		await grab("%s/%s/%04d.jpg" % [out_dir, name, n])
		n += 1
		if cast >= 0 and f > cast + 60:
			break
	if cast < 0:
		say("   %s: o golpe nao saiu em 5 s (%s)" % [name, vfx.WhyNot(game, skill)])
	say("   %s: depois: %s" % [name, str(vfx.Count(game))])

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
	if mode.begins_with("golpe_"):
		if OS.get_environment("MU_HAB") == "1":
			load_hab_clips() # o movimento proprio aprovado (so no teste)
			await wait(10)
		var parts := mode.split("_")
		var view := {"frente": front, "lado": side, "costas": -front}
		if parts.size() == 3 and STRIKES.has(parts[1]) and view.has(parts[2]):
			await strike_take(mode, int(STRIKES[parts[1]]), spot, view[parts[2]])
		elif parts.size() == 3 and STRIKES.has(parts[1]) and parts[2] in ["perto", "tres"]:
			# alvo a 2,4 m (2 casas) ou 3,6 m (3 casas): a forma tem de cair no alvo e nao passar dele
			await strike_take(mode, int(STRIKES[parts[1]]), spot, side, {"dist": 2.4 if parts[2] == "perto" else 3.6})
		elif parts.size() == 3 and STRIKES.has(parts[1]) and parts[2] == "longe":
			# alvo a 6 m (o heroi golpeia de ate 7 m sem andar): a forma tem de ir ate o alvo, junto da marca
			await strike_take(mode, int(STRIKES[parts[1]]), spot, side, {"dist": 6.0})
		elif parts.size() == 4 and STRIKES.has(parts[1]) and parts[2] == "lado" and parts[3] in ["baixo", "medio"]:
			vfx.SetQuality(game, 0 if parts[3] == "baixo" else 1)
			await wait(30)
			say("qualidade de graficos: %s" % ("Baixo" if parts[3] == "baixo" else "Medio"))
			await strike_take(mode, int(STRIKES[parts[1]]), spot, side)
		elif mode == "golpe_morto":
			await strike_take(mode, 902, spot, side, {"kill": 3})
		elif parts.size() == 3 and STRIKES.has(parts[1]) and parts[2] == "morto":
			await strike_take(mode, int(STRIKES[parts[1]]), spot, side, {"kill": 3})
		elif parts.size() == 4 and STRIKES.has(parts[1]) and view.has(parts[2]) and parts[3] == "vizinhos":
			await strike_take(mode, int(STRIKES[parts[1]]), spot, view[parts[2]], {"vizinhos": 2})
		else:
			say("tomada desconhecida: %s" % mode)
		_end(0)
		return
	if mode.begins_with("junto_"):
		var jp := mode.split("_")
		load_hab_clips()
		await wait(10)
		if jp.size() == 3 and jp[1] == "aproximar" and JUNTO.has(jp[2]):
			await approach_take(mode, int(JUNTO[jp[2]]), spot, side)
		elif jp.size() == 3 and JUNTO.has(jp[1]) and jp[2] in ["lado", "frente"]:
			await junto_take(mode, int(JUNTO[jp[1]]), spot, side if jp[2] == "lado" else front)
		else:
			say("tomada desconhecida: %s" % mode)
		_end(0)
		return
	if mode.begins_with("buff_"):
		if OS.get_environment("MU_HAB") == "1":
			load_hab_clips() # o movimento proprio aprovado (so no teste): a Defesa toca o SkillDefense
			await wait(10)
		var bp := mode.split("_")
		var bview := {"frente": front, "lado": side, "costas": -front}
		var skill: int = int(BUFFS.get(bp[1], 0))
		if skill == 0:
			say("tomada desconhecida: %s" % mode)
		elif bp.size() == 3 and bview.has(bp[2]):
			await buff_take(mode, skill, spot, bview[bp[2]])
		elif bp.size() == 4 and bp[2] == "lado" and bp[3] in ["baixo", "medio"]:
			vfx.SetQuality(game, 0 if bp[3] == "baixo" else 1)
			await wait(30)
			say("qualidade de graficos: %s" % ("Baixo" if bp[3] == "baixo" else "Medio"))
			await buff_take(mode, skill, spot, side, {"frames": 150})
		elif bp[2] == "ativo":
			await buff_take(mode, skill, spot, side, {"frames": 230 if skill == 911 else 420, "andar": true})
		elif bp[2] == "fim":
			await buff_take(mode, skill, spot, side, {"frames": 300} if skill == 911 else {"frames": 260, "encurtar": 3.5})
		elif bp[2] == "renascer":
			await buff_take(mode, skill, spot, side, {"frames": 400, "renascer": 60})
		elif bp[2] == "morto":
			await buff_take(mode, skill, spot, side, {"frames": 200, "matar": 60})
		elif bp[2] == "comparar":
			await buff_take(mode, skill, spot, front, {"frames": 90, "comparar": true})
		else:
			say("tomada desconhecida: %s" % mode)
		_end(0)
		return
	if mode.begins_with("combo_"):
		# combo_<giratorio|furioso|mortal>_<lado|frente>[_sem|_baixo|_medio]
		var cp := mode.split("_")
		load_hab_clips() # o movimento proprio aprovado (so no teste)
		await wait(10)
		var cview := {"frente": front, "lado": side, "costas": -front}
		if cp.size() >= 3 and COMBO_SEQ.has(cp[1]) and cview.has(cp[2]):
			var copts := {}
			if cp.size() == 4 and cp[3] == "sem":
				copts["sem"] = true
			elif cp.size() == 4 and cp[3] in ["baixo", "medio"]:
				vfx.SetQuality(game, 0 if cp[3] == "baixo" else 1)
				await wait(30)
				say("qualidade de graficos: %s" % ("Baixo" if cp[3] == "baixo" else "Medio"))
			await combo_take(mode, cp[1], spot, cview[cp[2]], copts)
		else:
			say("tomada desconhecida: %s" % mode)
		_end(0)
		return
	if mode == "custo_lote4":
		monsters_away(spot)
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
		Engine.max_fps = 0
		await wait(300)
		say("medida sem vsync e sem limite de quadros; qualidade de graficos padrao do jogo; so o efeito do Combo (sem o golpe que fechou)")
		for area in [false, true]:
			await cost_combo(1, area, spot)
			await cost_combo(10, area, spot)
		_end(0)
		return
	if mode == "custo_lote3":
		monsters_away(spot)
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
		Engine.max_fps = 0
		await wait(300)
		say("medida sem vsync e sem limite de quadros; qualidade de graficos padrao do jogo")
		await cost_buffs(1, 10.0, spot)
		await cost_buffs(10, 10.0, spot)
		_end(0)
		return
	if mode == "custo_lote2":
		monsters_away(spot)
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
		Engine.max_fps = 0
		await wait(300)
		say("medida sem vsync e sem limite de quadros; qualidade de graficos padrao do jogo")
		for nb in [0, 2]:
			await cost_mortal(1, nb, spot)
			await cost_mortal(10, nb, spot)
		await cost_strike(1, 10, spot) # a Estocada de novo na mesma execucao, para comparar
		_end(0)
		return
	if mode == "custo_lote1":
		monsters_away(spot)
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
		Engine.max_fps = 0
		await wait(300) # o jogo acabou de abrir: espera assentar (os primeiros casos saiam com o quadro base alto)
		say("medida sem vsync e sem limite de quadros; qualidade de graficos padrao do jogo")
		for style in 6:
			await cost_strike(style, 1, spot)
			await cost_strike(style, 10, spot)
		_end(0)
		return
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
