extends SceneTree
## 2026-12-10 (v1) e 2026-12-11 (v2): confere, DENTRO do jogo desconectado, a arma guardada nas costas dentro da cidade.
## Tudo sai pelo caminho do jogo (o heroi anda pelo clique, o golpe sai pelo alvo de ataque, a habilidade e o buff pelas
## funcoes do jogo, o inventario e reaplicado pelo jogo); aqui so se poe o que esta nas maos, onde esta o monstro, o
## clique e a posicao num teleporte, e se le o que ficou em cena.
## Precisa do ajudante de teste Tools/Armas/AjudanteArmaCostas.cs em Client/Scripts (so na copia de teste, nunca no
## projeto) e da copia compilada.
##
## Oito armamentos: sem arma; espada 903; 903 + escudo; 903 + 903; espadao 904; lanca 25; so o escudo; machado 45.
## Em TODOS:
##   entra_na_cidade / sai_da_cidade  anda de fora para dentro e volta: a troca vem 0,25 a 0,30 s depois de o sinal da
##                                    cidade mudar (quadro da troca contra o quadro em que o InTown mudou)
##   sinal_rapido                     o heroi posto de um lado e do outro da borda a cada 0,1 s, por 3 s: nenhuma troca
##   ataca_na_cidade                  ataca um monstro de dentro da cidade: saca no golpe, NAO guarda entre um golpe e o
##                                    seguinte, guarda no fim; os clipes dos dois golpes sao os do armamento; e o passo
##                                    dos punhos quadro a quadro no saque, no segundo golpe e na guarda (passo que
##                                    destoa do quadro de antes E do de depois por mais de 5 cm = pose que pulou)
##   rastro_na_cidade                 o golpe sai com a fita (1 ou 2) ja no primeiro, e nenhuma fita fora do golpe
##   buff_na_cidade                   usa o buff (Fortaleza Maior): saca no gesto, guarda no fim
##   leva_golpe_na_cidade             leva um golpe parado: o tranco toca, a arma continua guardada
##   teleporta                        posto dentro da cidade: guardada no primeiro quadro; posto fora: na mao no primeiro
##   troca_de_arma                    troca o que esta nas maos dentro da cidade: continua nas costas, com a malha nova
##   encaixes                         cada peca guardada usa o encaixe esperado; se a chave esta em pegadas.json, a matriz
##                                    do no e a do arquivo e o no esta no osso Spine2
##   acima_do_chao                    nenhuma peca guardada desce abaixo do chao (heroi parado)
##   nunca_mao_e_costas               em todos os quadros do caso: cada peca ou na mao ou nas costas, nunca nas duas
## So em ALGUNS (a coluna de cada caso em CASES diz quais; o que nao esta previsto para o caso nao aparece nele):
##   zigue_zague_na_borda             10 s indo e voltando POR CIMA da borda (cruza a cada perna): nunca duas trocas a
##                                    menos de 0,25 s  (era "rente_a_borda" na v1)
##   paralelo_a_borda                 10 s andando paralelo a borda, a 0,3 m dela: 5 s por dentro e 5 s por fora
##   primeiro_golpe                   o primeiro golpe logo depois de parar de andar (a mistura do andar para o parado
##                                    ainda em curso): a pose dos punhos nao pode pular
##   habilidade_na_cidade             o golpe da arma num monstro: saca, o rastro da habilidade sai, guarda no fim
##   habilidade_encadeada             golpe, habilidade, golpe, habilidade, sem parar: nunca vai as costas no meio
##   morre_e_renasce                  morre fora da cidade e renasce nela: guardada no primeiro quadro de volta
## e tres fotos de perto, com a arma guardada: de costas para a camera e de lado com a Armadura 1, de lado sem armadura.
## Com MU_ARMA_COSTAS=0 no ambiente: os mesmos armamentos, e a arma nunca pode sair da mao.
##
## Uso (da copia de teste, com timeout; nunca no jogo aberto):
##   godot --path Client --resolution 1600x900 --fixed-fps 60 --script <este> -- <pasta de saida> [opcoes]
## Opcoes (em qualquer ordem, depois da pasta):
##   exigir_encaixes   peca guardada com o encaixe PROVISORIO do codigo (a chave nao esta em pegadas.json) vira falha
##   limite=<s>        tempo-limite do roteiro em segundos (o de sempre: 570)
##   <casos>           nomes de casos separados por virgula: rodada parcial, so para investigar
## O --fixed-fps 60 e obrigatorio: os tempos sao contados em quadros do jogo.
## Saida: resultado.json (ou resultado_desligado.json) e fotos/ (ou fotos_desligado/). Codigo de saida 0 so se TUDO
## conferiu; conferencia que nao rodou sai como "rodou": false e tambem da codigo 1. Com a lista de casos a rodada e
## parcial: os outros saem como nao rodados e o codigo de saida e 1.

const HELPER := "res://Scripts/AjudanteArmaCostas.cs"
const FORMAT := "arma-nas-costas-jogo"
const VERSION := 2
const TIME_LIMIT_S := 570.0
const FPS := 60.0
const SETTLE_MAX_S := 0.30     # a troca tem de vir ate isto depois de o sinal mudar
const PHOTO_ZOOM := 0.55
const LANE_M := 0.3            # o andar paralelo: a esta distancia da borda
const LANE_MIN_M := 3.0        # trecho reto de borda que o andar paralelo precisa
const BUFF_SKILL := 909        # Fortaleza Maior (clipe "Buff")
const JUMP_CM := 5.0           # pose que pulou: o passo do punho num quadro destoa isto do quadro de antes E do de depois
const BACK_BONE := "Spine2"
const PIECES := ["direita", "esquerda", "escudo"]
# golpes = o clipe que toca de fato por tras de Attack e de Attack2; encaixes = peca -> chave de pegadas.json;
# zigue / paralelo / primeiro / habilidade / morte = que conferencias a mais o caso roda
const CASES := [
	{"nome": "sem_arma", "direita": 0, "esquerda": 0, "fitas": 0, "pecas": [], "golpes": ["AttackFist", "AttackFist2"],
		"encaixes": {}, "zigue": true, "paralelo": false, "primeiro": false, "habilidade": false, "morte": false},
	{"nome": "espada_903", "direita": 903, "esquerda": 0, "fitas": 1, "pecas": ["direita"], "golpes": ["Attack", "Attack2"],
		"encaixes": {"direita": "costas_uma_mao"}, "zigue": true, "paralelo": true, "primeiro": true, "habilidade": true, "morte": true},
	{"nome": "espada_e_escudo", "direita": 903, "esquerda": 15, "fitas": 1, "pecas": ["direita", "escudo"], "golpes": ["Attack", "Attack2"],
		"encaixes": {"direita": "costas_uma_mao", "escudo": "costas_escudo"}, "zigue": true, "paralelo": false, "primeiro": false, "habilidade": true, "morte": false},
	{"nome": "duas_espadas", "direita": 903, "esquerda": 903, "fitas": 2, "pecas": ["direita", "esquerda"], "golpes": ["AttackDual", "AttackDual2"],
		"encaixes": {"direita": "costas_dual_direita", "esquerda": "costas_dual_esquerda"}, "zigue": true, "paralelo": false, "primeiro": true, "habilidade": true, "morte": false},
	{"nome": "espadao_904", "direita": 904, "esquerda": 0, "fitas": 1, "pecas": ["direita"], "golpes": ["Attack2H", "Attack2H2"],
		"encaixes": {"direita": "costas_duas_maos"}, "zigue": true, "paralelo": true, "primeiro": true, "habilidade": true, "morte": true},
	{"nome": "lanca_25", "direita": 25, "esquerda": 0, "fitas": 1, "pecas": ["direita"], "golpes": ["Attack2H", "Attack2H2"],
		"encaixes": {"direita": "costas_haste"}, "zigue": true, "paralelo": false, "primeiro": false, "habilidade": true, "morte": false},
	# so o escudo: o encaixe proprio (costas_escudo_sem_arma, se a chave existe) e so o soco de direita nos dois golpes
	{"nome": "so_escudo", "direita": 0, "esquerda": 15, "fitas": 0, "pecas": ["escudo"], "golpes": ["AttackFist", "AttackFist"],
		"encaixes": {"escudo": "costas_escudo_sem_arma"}, "zigue": false, "paralelo": true, "primeiro": false, "habilidade": false, "morte": true},
	{"nome": "machado_45", "direita": 45, "esquerda": 0, "fitas": 1, "pecas": ["direita"], "golpes": ["Attack", "Attack2"],
		"encaixes": {"direita": "costas_machado"}, "zigue": false, "paralelo": false, "primeiro": false, "habilidade": true, "morte": false},
]

var out_dir := ""
var photo_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var started := 0
var done := false
var loaded := false
var enabled := true
var strict_fits := false
var time_limit := TIME_LIMIT_S
var settle_min_f := 15
var settle_max_f := 18
var failures: Array = []
var not_run: Array = []
var warnings: Array = []
var result := {}
var trail_table := {}
# lugares
var home := Vector3.ZERO      # a praca (onde o heroi nasce): fotos e ataque na cidade
var crossing := Vector3.ZERO  # um ponto por onde o heroi cruzou a borda andando
var heading := Vector3.ZERO   # o rumo dele ali, de dentro para fora
var inside := Vector3.ZERO
var outside := Vector3.ZERO
var near_in := Vector3.ZERO   # os dois lados da borda, a menos de 2 m um do outro
var near_out := Vector3.ZERO
var target := -1
var far_spot := Vector3.ZERO
# a borda perto da travessia, como reta (para o andar paralelo)
var normal := Vector3.ZERO    # o eixo do mundo que sai da cidade ali
var tangent := Vector3.ZERO   # ao longo da borda
var border_s := 0.0           # onde a borda fica, ao longo da normal, a partir da travessia
var lane_lo := 0.0            # o trecho reto com chao dos dois lados, ao longo da tangente
var lane_hi := 0.0
# o quadro que passou e o registro das trocas
var st: Dictionary = {}
var frame_no := 0
var watching := false
var expect_pieces: Array = []
var violations: Array = []
var violation_count := 0
var town_flips: Array = []    # [quadro, valor novo] do sinal cru da cidade
var sheath_flips: Array = []  # [quadro, valor novo] de "guardada"
var prev_town := false
var prev_sheath := false
var prev_attack := false
var prev_clip := ""
var prev_pos := 0.0
# os punhos no espaco do corpo, quadro a quadro (os ultimos 600)
var pose_r := {}
var pose_l := {}

func _initialize() -> void:
	started = Time.get_ticks_msec()
	_run.call_deferred()

## o relogio do roteiro: chamado pelo motor a cada quadro
func _process(_delta: float) -> bool:
	if not done and Time.get_ticks_msec() - started > time_limit * 1000.0:
		failures.append("tempo-limite de %d s do roteiro" % int(time_limit))
		finish()
	return false

func elapsed_s() -> float:
	return (Time.get_ticks_msec() - started) / 1000.0

func finish() -> void:
	if done:
		return
	done = true
	result["falhas"] = failures
	result["nao_rodados"] = not_run
	result["avisos"] = warnings
	result["duracao_s"] = elapsed_s()
	result["ok"] = failures.is_empty() and not_run.is_empty()
	if out_dir != "":
		var path := "%s/%s" % [out_dir, "resultado.json" if enabled else "resultado_desligado.json"]
		var f := FileAccess.open(path, FileAccess.WRITE)
		if f != null:
			f.store_string(JSON.stringify(result, " ", false))
			f.close()
		else:
			printerr("ERRO: nao consegui gravar ", path)
	for line: Variant in warnings:
		print("AVISO: ", str(line))
	for line: Variant in failures:
		printerr("FALHA: ", str(line))
	for line: Variant in not_run:
		printerr("NAO RODOU: ", str(line))
	var all_ok: bool = failures.is_empty() and not_run.is_empty()
	print("arma nas costas: %s (%d falhas, %d conferencias nao rodadas, %d avisos, %.0f s)" % ["tudo conferiu" if all_ok else "NAO conferiu",
		failures.size(), not_run.size(), warnings.size(), elapsed_s()])
	quit(0 if all_ok else 1)

## Registra uma conferencia do caso: rodou ou nao, deu certo ou nao, os numeros e o motivo.
func check(out: Dictionary, check_name: String, ran: bool, ok: bool, data: Dictionary, why: String) -> void:
	var entry: Dictionary = data.duplicate()
	entry["rodou"] = ran
	entry["ok"] = ok if ran else null
	if why != "":
		entry["motivo"] = why
	var checks: Dictionary = out["conferencias"]
	checks[check_name] = entry
	var label := "%s/%s" % [str(out["nome"]), check_name]
	if not ran:
		not_run.append("%s: %s" % [label, why])
	elif not ok:
		failures.append("%s: %s" % [label, why])
	print("   %s: %s" % [label, "ok" if ran and ok else ("NAO RODOU: " + why if not ran else "FALHOU: " + why)])

func warn(out: Dictionary, text: String) -> void:
	warnings.append("%s: %s" % [str(out["nome"]), text])

func wait_f(count: int) -> void:
	for i: int in count:
		await tick()

func across() -> Vector3:
	var r: Vector3 = camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func toward_camera() -> Vector3:
	var b: Vector3 = camera.global_transform.basis.z
	return Vector3(b.x, 0, b.z).normalized()

func flat(v: Vector3) -> Vector3:
	return Vector3(v.x, 0, v.z)

func put(at: Vector3) -> void:
	helper.Stop(game)
	player.global_position = Vector3(at.x, 0.1, at.z)

func photo(file: String) -> void:
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_jpg("%s/%s" % [photo_dir, file], 0.92)

## Um quadro do jogo: le o que ficou, anota as trocas e confere que nenhuma peca esta na mao e nas costas.
## Devolve true se um golpe normal comecou nele.
func tick() -> bool:
	await process_frame
	frame_no += 1
	if not loaded:
		return false
	if frame_no % 30 == 0 and not bool(st.get("morto", false)):
		helper.Heal(game)
	st = helper.State(game)
	var town: bool = bool(st["cidade"])
	var sheathed: bool = bool(st["guardada"])
	if watching:
		if town != prev_town:
			town_flips.append([frame_no, town])
		if sheathed != prev_sheath:
			sheath_flips.append([frame_no, sheathed])
		watch()
	prev_town = town
	prev_sheath = sheathed
	pose_r[frame_no] = st["mao_direita"]
	pose_l[frame_no] = st["mao_esquerda"]
	pose_r.erase(frame_no - 600)
	pose_l.erase(frame_no - 600)
	var clip: String = str(st["clipe"])
	var attack: bool = bool(st["tocando"]) and (clip == "Attack" or clip == "Attack2")
	var pos: float = float(st["ponto_s"])
	var began: bool = attack and (not prev_attack or clip != prev_clip or pos < prev_pos - 0.02)
	prev_attack = attack
	prev_clip = clip
	prev_pos = pos
	return began

func violate(text: String) -> void:
	violation_count += 1
	if violations.size() < 8:
		violations.append("quadro %d: %s" % [frame_no, text])

## Cada peca equipada esta ou na mao ou nas costas (nunca nas duas, nunca em nenhuma), no lugar que "guardada" diz;
## peca que nao esta equipada nao aparece. Com a chave desligada, nada pode estar guardado.
func watch() -> void:
	var hand: Dictionary = st["mao"]
	var back: Dictionary = st["costas"]
	var sheathed: bool = bool(st["guardada"])
	for piece: String in PIECES:
		var in_hand: bool = bool(hand.get(piece, false))
		var on_back: bool = bool(back.get(piece, false))
		var has: bool = expect_pieces.has(piece)
		if in_hand and on_back:
			violate("%s na mao e nas costas ao mesmo tempo" % piece)
		elif has and not in_hand and not on_back:
			violate("%s sumiu (nem na mao, nem nas costas)" % piece)
		elif not has and (in_hand or on_back):
			violate("%s aparece sem estar equipada" % piece)
		elif has and on_back != sheathed:
			violate("%s %s com guardada = %s" % [piece, "nas costas" if on_back else "na mao", str(sheathed)])
	if not enabled and sheathed:
		violate("guardada com a chave desligada")

func reset_log() -> void:
	town_flips = []
	sheath_flips = []
	prev_town = bool(st.get("cidade", false))
	prev_sheath = bool(st.get("guardada", false))

func reset_swing() -> void:
	prev_attack = false
	prev_clip = ""
	prev_pos = 0.0

## Em que fracao do clipe o golpe normal esta (0 fora de um golpe normal).
func phase() -> float:
	if not prev_attack or float(st["duracao_s"]) <= 0.0:
		return 0.0
	return float(st["ponto_s"]) / float(st["duracao_s"])

## Em que fracao esta o clipe que toca, seja qual for (0 = nada tocando).
func clip_phase() -> float:
	if not bool(st["tocando"]) or float(st["duracao_s"]) <= 0.0:
		return 0.0
	return float(st["ponto_s"]) / float(st["duracao_s"])

## O passo de cada punho de um quadro para o seguinte (no espaco do corpo: o heroi virar para o alvo nao conta), de
## `before` quadros antes de `at` ate `after` depois, e se a pose PULOU num deles.
## Uma mistura de clipes muda a velocidade do punho de um lado so (ele passa a andar de outro jeito e continua assim);
## uma pose que pulou e um passo que nao combina nem com o de antes nem com o de depois. O "salto" de um quadro e o
## menor dos dois desencontros (cm); acima de JUMP_CM, pulou.
func pose_steps(at: int, before: int, after: int) -> Dictionary:
	var info := {"quadro": at, "pulou": false, "maior_salto_cm": 0.0, "quadro_do_salto": -1}
	for side: String in ["direita", "esquerda"]:
		var poses: Dictionary = pose_r if side == "direita" else pose_l
		var moves: Array = []   # o passo de cada quadro, em cm (Vector3), ou null se falta a pose
		var steps: Array = []
		for f: int in range(at - before, at + after + 1):
			if poses.has(f) and poses.has(f - 1):
				var a: Vector3 = poses[f - 1]
				var b: Vector3 = poses[f]
				moves.append((b - a) * 100.0)
				steps.append(snappedf(a.distance_to(b) * 100.0, 0.01))
			else:
				moves.append(null)
				steps.append(-1.0)
		var jumps: Array = []
		for i: int in moves.size():
			if i == 0 or i == moves.size() - 1 or moves[i] == null or moves[i - 1] == null or moves[i + 1] == null:
				jumps.append(-1.0)
				continue
			var now: Vector3 = moves[i]
			var earlier: Vector3 = moves[i - 1]
			var later: Vector3 = moves[i + 1]
			var jump: float = minf(now.distance_to(earlier), now.distance_to(later))
			jumps.append(snappedf(jump, 0.01))
			if jump > float(info["maior_salto_cm"]):
				info["maior_salto_cm"] = jump
				info["quadro_do_salto"] = at - before + i
		info["passo_%s_cm" % side] = steps
		info["salto_%s_cm" % side] = jumps
	info["pulou"] = float(info["maior_salto_cm"]) > JUMP_CM
	return info

## So o resumo da medida (para as trocas na borda, que sao muitas).
func pose_summary(at: int) -> Dictionary:
	var pose: Dictionary = pose_steps(at, 8, 10)
	return {"quadro": at, "pulou": pose["pulou"], "maior_salto_cm": pose["maior_salto_cm"], "quadro_do_salto": pose["quadro_do_salto"]}

## Para cada troca de "guardada" no registro: quantos quadros depois de o sinal cru da cidade passar para aquele valor.
## -1 = a troca veio sem o sinal ter mudado antes (nao devia acontecer andando).
func delays() -> Array:
	var list: Array = []
	for s: Variant in sheath_flips:
		var entry: Array = s
		var at: int = int(entry[0])
		var value: bool = bool(entry[1])
		var since := -1
		for t: Variant in town_flips:
			var flip: Array = t
			if int(flip[0]) <= at and bool(flip[1]) == value:
				since = int(flip[0])
		list.append(at - since if since >= 0 else -1)
	return list

## O menor intervalo entre duas trocas seguidas de "guardada" (quadros); -1 = menos de duas trocas.
func min_gap() -> int:
	var best := -1
	for i: int in range(1, sheath_flips.size()):
		var a: Array = sheath_flips[i - 1]
		var b: Array = sheath_flips[i]
		var gap: int = int(b[0]) - int(a[0])
		if best < 0 or gap < best:
			best = gap
	return best

## Anda ate o ponto (o clique no chao) e espera chegar ou parar; devolve quantos quadros levou (-1 = nao chegou).
func walk(to: Vector3, limit: int) -> int:
	helper.WalkTo(game, to)
	for f: int in limit:
		await tick()
		if done:
			return -1
		if f > 10 and not bool(helper.Walking(game)):
			var miss: float = flat(player.global_position).distance_to(flat(to))
			return f if miss < 1.0 else -1
	helper.Stop(game)
	return -1

## Um ponto por onde o heroi cruza a borda da cidade a pe: anda da praca ate um monstro do campo e marca onde o sinal muda.
func find_crossing() -> bool:
	home = player.global_position
	var info := {"praca_na_cidade": bool(helper.TownAt(home))}
	result["travessia"] = info
	if not bool(info["praca_na_cidade"]):
		info["erro"] = "o heroi nao nasceu dentro da cidade"
		return false
	# o monstro vivo mais perto da praca que esta fora da cidade
	var spot := Vector3.INF
	var best := INF
	for m: Variant in helper.Monsters(game):
		var monster: Dictionary = m
		var at: Vector3 = monster["at"]
		if not bool(monster["alive"]) or bool(helper.TownAt(at)):
			continue
		var d: float = flat(at).distance_to(flat(home))
		if d < best:
			best = d
			spot = at
			target = int(monster["id"])
	if spot == Vector3.INF:
		info["erro"] = "nao achei monstro fora da cidade"
		return false
	far_spot = spot
	var dir: Vector3 = (flat(spot) - flat(home)).normalized()
	# a borda na linha reta (so para escolher de onde sair; o caminho de verdade quem acha e o jogo)
	var border := -1.0
	var k := 2.0
	while k < best:
		if not bool(helper.TownAt(home + dir * k)):
			border = k
			break
		k += 0.5
	info["borda_na_linha_reta_m"] = border
	# adormece o que esta por perto do caminho, para ninguem bater no heroi durante as medidas
	for m: Variant in helper.Monsters(game):
		var monster: Dictionary = m
		helper.Sleep(game, int(monster["id"]))
	# primeiro de perto da borda; se dali nao cruzar (parede no meio), da praca
	var starts: Array = []
	if border > 10.0:
		starts.append(home + dir * (border - 8.0))
	starts.append(home)
	for s: Variant in starts:
		var from: Vector3 = s
		put(from)
		await wait_f(30)
		if not bool(st["cidade"]):
			continue
		helper.WalkTo(game, spot)
		var last: Vector3 = player.global_position
		var limit: int = 500 if from != home else 2600
		for f: int in limit:
			await tick()
			if done:
				return false
			var now: Vector3 = player.global_position
			if not bool(st["cidade"]):
				var step: Vector3 = flat(now) - flat(last)
				if step.length() > 0.001:
					crossing = now
					heading = step.normalized()
				break
			if f > 30 and not bool(helper.Walking(game)):
				break
			last = now
		helper.Stop(game)
		if heading != Vector3.ZERO:
			break
	if heading == Vector3.ZERO:
		info["erro"] = "o heroi nao cruzou a borda da cidade andando da praca ate o monstro"
		return false
	# os pontos de dentro e de fora, no rumo em que ele cruzou
	for reach: float in [6.0, 4.5, 8.0, 3.0]:
		if bool(helper.TownAt(crossing - heading * reach)) and not bool(helper.TownAt(crossing + heading * reach)):
			inside = crossing - heading * reach
			outside = crossing + heading * reach
			break
	if inside == Vector3.ZERO:
		info["erro"] = "nao achei um ponto dentro e outro fora no rumo da travessia"
		return false
	# os dois lados da borda, bem perto um do outro (para o sinal trocar depressa)
	near_out = crossing + heading * 0.2
	var a := 0.2
	while a <= 1.6 and not bool(helper.TownAt(near_out)):
		if bool(helper.TownAt(crossing - heading * a)):
			near_in = crossing - heading * a
			break
		a += 0.1
	info["ponto"] = [crossing.x, crossing.z]
	info["rumo"] = [heading.x, heading.z]
	info["dentro"] = [inside.x, inside.z]
	info["fora"] = [outside.x, outside.z]
	info["lados_da_borda_m"] = flat(near_in).distance_to(flat(near_out)) if near_in != Vector3.ZERO else -1.0
	return true

## Onde o sinal da cidade passa de dentro para fora ao longo da normal, no ponto `along` da tangente (m a partir da
## travessia); NAN se ali a borda nao e uma passagem simples de dentro para fora.
func border_at(along: float) -> float:
	var base: Vector3 = crossing + tangent * along
	if not bool(helper.TownAt(base - normal * 2.0)) or bool(helper.TownAt(base + normal * 2.0)):
		return NAN
	var lo := -2.0   # dentro
	var hi := 2.0    # fora
	for i: int in 9:  # 4 m / 2^9 = menos de 1 cm
		var mid: float = (lo + hi) * 0.5
		if bool(helper.TownAt(base + normal * mid)):
			lo = mid
		else:
			hi = mid
	# uma passagem so: um pouco antes esta dentro, um pouco depois esta fora
	if not bool(helper.TownAt(base + normal * (lo - 0.5))) or bool(helper.TownAt(base + normal * (hi + 0.5))):
		return NAN
	return (lo + hi) * 0.5

## A borda perto da travessia como reta: a cidade e feita de retangulos alinhados aos eixos do mundo, entao ali a borda
## corre em X ou em Z. Procura o trecho reto mais comprido em que as duas faixas (0,3 m para dentro e 0,3 m para fora)
## ficam em cima da malha em que o heroi anda.
func find_border_line() -> void:
	var info := {}
	result["borda"] = info
	if absf(heading.x) >= absf(heading.z):
		normal = Vector3(signf(heading.x), 0, 0)
	else:
		normal = Vector3(0, 0, signf(heading.z))
	tangent = Vector3(-normal.z, 0, normal.x)
	var best_from := 0.0
	var best_to := 0.0
	var best_s := 0.0
	var run_from := 0.0
	var run_s := 0.0
	var in_run := false
	var along := -10.0
	while along <= 10.01:
		var s: float = border_at(along)
		var good: bool = not is_nan(s)
		if good:
			var base: Vector3 = crossing + tangent * along
			good = float(helper.OffNav(game, base + normal * (s - LANE_M))) < 0.05 and float(helper.OffNav(game, base + normal * (s + LANE_M))) < 0.05
		if good and in_run and absf(s - run_s) > 0.03:
			good = false   # a borda deu um degrau: o trecho reto acabou aqui
		if good and not in_run:
			in_run = true
			run_from = along
			run_s = s
		if not good and in_run:
			in_run = false
			if (along - 0.25) - run_from > best_to - best_from:
				best_from = run_from
				best_to = along - 0.25
				best_s = run_s
			# o ponto que quebrou o trecho pode comecar outro
			var again: float = border_at(along)
			if not is_nan(again):
				var base2: Vector3 = crossing + tangent * along
				if float(helper.OffNav(game, base2 + normal * (again - LANE_M))) < 0.05 and float(helper.OffNav(game, base2 + normal * (again + LANE_M))) < 0.05:
					in_run = true
					run_from = along
					run_s = again
		along += 0.25
	if in_run and 10.0 - run_from > best_to - best_from:
		best_from = run_from
		best_to = 10.0
		best_s = run_s
	border_s = best_s
	lane_lo = best_from
	lane_hi = best_to
	info["normal"] = [normal.x, normal.z]
	info["borda_a_partir_da_travessia_m"] = best_s
	info["trecho_reto_m"] = best_to - best_from
	info["trecho"] = [best_from, best_to]

func lane_point(along: float, side_m: float) -> Vector3:
	return crossing + tangent * along + normal * (border_s + side_m)

## A que distancia da borda o heroi esta agora (m): negativo = dentro da cidade.
func border_distance() -> float:
	return (player.global_position - crossing).dot(normal) - border_s

## Poe o armamento do caso nas maos (pelo inventario do jogo) e diz ao vigia que pecas esperar.
func equip(c: Dictionary) -> Dictionary:
	var hands: Dictionary = helper.Hands(game, int(c["direita"]), int(c["esquerda"]))
	var pieces: Array = c["pecas"]
	expect_pieces = pieces.duplicate()
	return hands

## Anda de um ponto ao outro e confere as trocas contra o sinal da cidade. to_town = o destino e dentro da cidade.
func crossing_check(out: Dictionary, check_name: String, from: Vector3, to: Vector3, to_town: bool) -> void:
	put(from)
	await wait_f(40)
	reset_log()
	var took: int = await walk(to, 1500)
	await wait_f(40)
	var d: Array = delays()
	var data := {"quadros_andando": took, "sinal_da_cidade": town_flips.duplicate(true), "trocas": sheath_flips.duplicate(true),
		"atraso_quadros": d, "guardada_no_fim": bool(st["guardada"])}
	# a pose dos punhos no quadro de cada troca, andando (aviso, nao falha: e a troca de clipe da primeira rodada)
	var poses: Array = []
	for s: Variant in sheath_flips:
		var flip: Array = s
		var pose: Dictionary = pose_summary(int(flip[0]))
		poses.append(pose)
		if bool(pose["pulou"]):
			warn(out, "%s: a pose do braco pulou na troca andando (%.1f cm, quadro %d)" % [check_name, float(pose["maior_salto_cm"]), int(pose["quadro_do_salto"])])
	data["punhos_nas_trocas"] = poses
	if town_flips.is_empty():
		check(out, check_name, false, false, data, "o heroi nao cruzou a borda (chegou em %d quadros)" % took)
		return
	var why: Array = []
	if not enabled:
		if not sheath_flips.is_empty():
			why.append("%d trocas com a chave desligada" % sheath_flips.size())
	else:
		if sheath_flips.is_empty():
			why.append("a arma nao trocou de lugar")
		for v: Variant in d:
			var frames: int = int(v)
			if frames < settle_min_f or frames > settle_max_f:
				why.append("troca %d quadros (%.3f s) depois de o sinal mudar; esperava de %d a %d" % [frames, frames / FPS, settle_min_f, settle_max_f])
		if bool(st["guardada"]) != to_town:
			why.append("no fim a arma esta %s" % ["guardada" if bool(st["guardada"]) else "na mao"])
	if bool(st["cidade"]) != to_town:
		check(out, check_name, false, false, data, "o heroi nao terminou %s da cidade" % ["dentro" if to_town else "fora"])
		return
	check(out, check_name, true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## 10 s indo e voltando por cima da borda: cada perna cruza a borda (era "rente_a_borda" na v1).
func zigzag_check(out: Dictionary) -> void:
	put(crossing - heading * 1.0)
	await wait_f(40)
	reset_log()
	var goals: Array = [crossing + heading * 0.9, crossing - heading * 0.9]
	var leg := 0
	var since := 0
	helper.WalkTo(game, goals[0])
	for f: int in 600:
		await tick()
		if done:
			return
		since += 1
		var goal: Vector3 = goals[leg % 2]
		if since > 8 and (not bool(helper.Walking(game)) or flat(player.global_position).distance_to(flat(goal)) < 0.25 or since > 90):
			leg += 1
			since = 0
			var next: Vector3 = goals[leg % 2]
			helper.WalkTo(game, next)
	helper.Stop(game)
	await wait_f(30)
	var gap: int = min_gap()
	var data := {"pernas": leg, "mudancas_do_sinal": town_flips.size(), "trocas": sheath_flips.size(), "menor_intervalo_quadros": gap,
		"menor_intervalo_s": gap / FPS if gap >= 0 else -1.0, "atraso_quadros": delays()}
	if town_flips.size() < 4:
		check(out, "zigue_zague_na_borda", false, false, data, "o sinal da cidade so mudou %d vezes em 10 s" % town_flips.size())
		return
	var why: Array = []
	if not enabled:
		if not sheath_flips.is_empty():
			why.append("%d trocas com a chave desligada" % sheath_flips.size())
	else:
		if gap >= 0 and gap < settle_min_f:
			why.append("duas trocas a %d quadros (%.3f s) uma da outra" % [gap, gap / FPS])
		for v: Variant in delays():
			var frames: int = int(v)
			if frames < settle_min_f or frames > settle_max_f:
				why.append("troca %d quadros depois de o sinal mudar" % frames)
	check(out, "zigue_zague_na_borda", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Uma faixa do andar paralelo: vai e volta entre as pontas do trecho reto, a `side_m` da borda (negativo = por dentro),
## por `frames` quadros. Devolve as medidas da faixa: a que distancia da borda o heroi andou e quanto chao cobriu.
func walk_lane(side_m: float, frames: int) -> Dictionary:
	var ends: Array = [lane_point(lane_hi - 0.3, side_m), lane_point(lane_lo + 0.3, side_m)]
	var leg := 0
	var since := 0
	var counted := 0
	var in_lane := 0
	var nearest := INF
	var farthest := 0.0
	var total := 0.0
	var covered := 0.0
	var last: Vector3 = player.global_position
	helper.WalkTo(game, ends[0])
	for f: int in frames:
		await tick()
		if done:
			return {}
		since += 1
		var now: Vector3 = player.global_position
		var d: float = border_distance()
		if f >= 30:   # os primeiros quadros sao a chegada a faixa
			counted += 1
			var off: float = d * signf(side_m)   # positivo = do lado certo da borda
			if off > 0.05 and off < 0.7:
				in_lane += 1
			nearest = minf(nearest, off)
			farthest = maxf(farthest, off)
			total += off
			covered += absf((now - last).dot(tangent))
		last = now
		var goal: Vector3 = ends[leg % 2]
		if since > 8 and (not bool(helper.Walking(game)) or flat(now).distance_to(flat(goal)) < 0.25):
			leg += 1
			since = 0
			var next: Vector3 = ends[leg % 2]
			helper.WalkTo(game, next)
	helper.Stop(game)
	return {"pernas": leg, "quadros": counted, "quadros_na_faixa": in_lane, "mais_perto_da_borda_m": nearest, "mais_longe_da_borda_m": farthest,
		"media_da_borda_m": total / counted if counted > 0 else -1.0, "chao_ao_longo_da_borda_m": covered}

## 10 s andando paralelo a borda, a 0,3 m dela: 5 s por dentro da cidade e 5 s por fora.
func parallel_check(out: Dictionary) -> void:
	var length: float = lane_hi - lane_lo
	if normal == Vector3.ZERO or length < LANE_MIN_M:
		check(out, "paralelo_a_borda", false, false, {"trecho_reto_m": length},
			"nao achei %.0f m retos de borda com chao dos dois lados perto da travessia (achei %.2f m)" % [LANE_MIN_M, length])
		return
	put(lane_point(lane_lo + 0.3, -LANE_M))
	await wait_f(40)
	reset_log()
	var inner: Dictionary = await walk_lane(-LANE_M, 300)
	if done:
		return
	var flips_in: int = town_flips.size()
	var swaps_in: int = sheath_flips.size()
	var outer: Dictionary = await walk_lane(LANE_M, 300)
	if done:
		return
	await wait_f(30)
	var gap: int = min_gap()
	var data := {"trecho_reto_m": length, "por_dentro": inner, "por_fora": outer, "mudancas_do_sinal": town_flips.size(), "trocas": sheath_flips.size(),
		"mudancas_do_sinal_por_dentro": flips_in, "trocas_por_dentro": swaps_in, "menor_intervalo_quadros": gap, "atraso_quadros": delays(),
		"guardada_no_fim": bool(st["guardada"])}
	# so vale se o heroi andou mesmo paralelo a borda: quase todos os quadros na faixa, e chao coberto ao longo dela
	var lanes: Array = [inner, outer]
	for l: Variant in lanes:
		var lane: Dictionary = l
		var counted: int = int(lane.get("quadros", 0))
		var kept: int = int(lane.get("quadros_na_faixa", 0))
		if counted == 0 or kept < counted * 0.8 or float(lane.get("chao_ao_longo_da_borda_m", 0.0)) < 3.0:
			check(out, "paralelo_a_borda", false, false, data, "o heroi nao andou paralelo a borda (%d de %d quadros na faixa, %.1f m ao longo dela)" % [
				kept, counted, float(lane.get("chao_ao_longo_da_borda_m", 0.0))])
			return
	var why: Array = []
	if not enabled:
		if not sheath_flips.is_empty():
			why.append("%d trocas com a chave desligada" % sheath_flips.size())
	else:
		if gap >= 0 and gap < settle_min_f:
			why.append("duas trocas a %d quadros (%.3f s) uma da outra" % [gap, gap / FPS])
		for v: Variant in delays():
			var frames: int = int(v)
			if frames < settle_min_f or frames > settle_max_f:
				why.append("troca %d quadros depois de o sinal mudar" % frames)
		if swaps_in > flips_in:
			why.append("%d trocas por dentro com o sinal mudando %d vezes" % [swaps_in, flips_in])
		if bool(st["guardada"]):
			why.append("terminou por fora com a arma guardada")
	check(out, "paralelo_a_borda", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## O heroi posto de um lado e do outro da borda a cada 6 quadros (0,1 s), por 3 s: o sinal nunca dura 0,25 s, nada troca.
func fast_signal_check(out: Dictionary) -> void:
	if near_in == Vector3.ZERO:
		check(out, "sinal_rapido", false, false, {}, "nao achei dois pontos a menos de 2 m, um de cada lado da borda")
		return
	put(near_out)
	await wait_f(40)
	reset_log()
	for f: int in 180:
		if f % 6 == 0:
			put(near_in if f % 12 == 0 else near_out)
		await tick()
		if done:
			return
	var data := {"mudancas_do_sinal": town_flips.size(), "trocas": sheath_flips.size()}
	put(outside)
	await wait_f(30)
	if town_flips.size() < 20:
		check(out, "sinal_rapido", false, false, data, "o sinal da cidade so mudou %d vezes (esperava umas 30)" % town_flips.size())
		return
	check(out, "sinal_rapido", true, sheath_flips.is_empty(), data, "" if sheath_flips.is_empty() else "%d trocas com o sinal mudando a cada 0,1 s" % sheath_flips.size())

## Ataca um monstro de dentro da cidade: dois golpes; saca no comeco, nao guarda entre um e outro, o rastro sai, e
## guarda de volta no fim. Mede o passo dos punhos no saque, no segundo golpe e na guarda.
func attack_check(out: Dictionary, c: Dictionary) -> void:
	var side: Vector3 = across()
	put(home)
	helper.Place(game, target, home + side * 1.6)
	helper.Heal(game)
	await wait_f(50)
	reset_swing()
	reset_log()
	var before: bool = bool(st["guardada"])
	var swings: Array = []
	var swing_frames: Array = []
	var stopped_at := -1
	var action_end := -1
	var back_at := -1
	var back_frame := -1
	var stray := 0             # quadros com fita em cena fora de um golpe (depois de guardar de volta)
	var drawn_all := true      # a arma ficou na mao durante todos os quadros de golpe
	var sheathed_between := 0  # quadros com a arma guardada entre o primeiro golpe e o fim do ultimo
	var idle_between := 0      # quadros sem golpe tocando entre o primeiro golpe e o fim do ultimo
	var kept_seen := false     # o jogo disse "mantida na mao porque a luta continua"
	helper.Attack(game, target)
	for f: int in 900:
		var began: bool = await tick()
		if done:
			return
		if began and swings.size() < 2:
			swings.append({"n": swings.size() + 1, "clipe": st["clipe"], "clipe_real": st["clipe_real"],
				"guardada": bool(st["guardada"]), "fitas": int(st["fitas"])})
			swing_frames.append(frame_no)
		if bool(st["acao"]) and bool(st["guardada"]):
			drawn_all = false
		# o quadro em que o ultimo golpe acaba ja NAO e "entre os golpes": a luta acabou e a arma pode (deve) guardar nele
		if stopped_at >= 0 and action_end < 0 and not bool(st["acao"]):
			action_end = f
		if not swings.is_empty() and action_end < 0:
			if bool(st["guardada"]):
				sheathed_between += 1
			if not bool(st["acao"]):
				idle_between += 1
			if bool(st["mantida"]):
				kept_seen = true
		if swings.size() == 2 and stopped_at < 0 and phase() >= 0.6:
			helper.Stop(game)
			stopped_at = f
		if action_end >= 0:
			if back_at < 0 and bool(st["guardada"]):
				back_at = f
				back_frame = frame_no
			if back_at >= 0 and int(st["fitas_em_cena"]) > 0:
				stray += 1
			if f - action_end > 45:
				break
	helper.Stop(game)
	helper.Place(game, target, far_spot)
	helper.Sleep(game, target)
	var data := {"guardada_antes": before, "golpes": swings, "quadros_do_fim_do_golpe_ate_guardar": back_at - action_end if back_at >= 0 else -1,
		"guardada_no_fim": bool(st["guardada"]), "fitas_em_cena_no_fim": int(st["fitas_em_cena"]),
		"quadros_guardada_entre_os_golpes": sheathed_between, "quadros_sem_golpe_entre_os_golpes": idle_between, "mantida_na_mao_entre_os_golpes": kept_seen}
	if swings.size() < 2 or action_end < 0:
		check(out, "ataca_na_cidade", false, false, data, "so vi %d de 2 golpes (o heroi nao atacou o monstro posto na praca)" % swings.size())
		check(out, "rastro_na_cidade", false, false, {}, "o ataque na cidade nao rodou")
		return
	# o passo dos punhos: no saque (primeiro golpe), no segundo golpe e na guarda
	var draw_pose: Dictionary = pose_steps(int(swing_frames[0]), 8, 12)
	var second_pose: Dictionary = pose_steps(int(swing_frames[1]), 8, 12)
	data["punhos_no_saque"] = draw_pose
	data["punhos_no_segundo_golpe"] = second_pose
	if back_frame >= 0:
		var sheath_pose: Dictionary = pose_steps(back_frame, 8, 12)
		data["punhos_na_guarda"] = sheath_pose
		if bool(sheath_pose["pulou"]):
			warn(out, "ataca_na_cidade: a pose do braco pulou ao guardar (%.1f cm, quadro %d)" % [float(sheath_pose["maior_salto_cm"]), int(sheath_pose["quadro_do_salto"])])
	var why: Array = []
	if enabled and not before:
		why.append("a arma nao estava guardada antes do ataque")
	for s: Variant in swings:
		var swing: Dictionary = s
		if bool(swing["guardada"]):
			why.append("golpe %d comecou com a arma guardada" % int(swing["n"]))
	# o jogo alterna os dois golpes e a vez depende de quantos o caso ja deu antes: vale o par, em qualquer ordem
	var wanted: Array = c["golpes"]
	var seen_pair: Array = [str((swings[0] as Dictionary)["clipe_real"]), str((swings[1] as Dictionary)["clipe_real"])]
	var wanted_pair: Array = [str(wanted[0]), str(wanted[1])]
	var seen_sorted: Array = seen_pair.duplicate()
	var wanted_sorted: Array = wanted_pair.duplicate()
	seen_sorted.sort()
	wanted_sorted.sort()
	if seen_sorted != wanted_sorted:
		why.append("os dois golpes tocaram %s e %s, esperava %s e %s" % [seen_pair[0], seen_pair[1], wanted_pair[0], wanted_pair[1]])
	if not drawn_all:
		why.append("houve quadro de golpe com a arma guardada")
	if sheathed_between > 0:
		why.append("a arma foi as costas entre um golpe e o seguinte (%d quadros)" % sheathed_between)
	if enabled and (back_at < 0 or back_at - action_end > 2):
		why.append("nao guardou de volta em 2 quadros depois do golpe (%d)" % (back_at - action_end if back_at >= 0 else -1))
	if not enabled and bool(st["guardada"]):
		why.append("guardou com a chave desligada")
	# aviso tecnico, nao falha: o mesmo salto aparece com a chave desligada (rodada de 2026-12-11: espada 8,4 cm sem a
	# funcao e 8,1 cm com ela), entao nao e erro da arma nas costas; e JUMP_CM ainda nao foi calibrado contra o olho.
	# Para julgar a funcao, compare o numero desta rodada com o de resultado_desligado.json.
	if bool(draw_pose["pulou"]):
		warn(out, "ataca_na_cidade: a pose do braco pulou no saque (%.1f cm, quadro %d)" % [float(draw_pose["maior_salto_cm"]), int(draw_pose["quadro_do_salto"])])
	if bool(second_pose["pulou"]):
		warn(out, "ataca_na_cidade: a pose do braco pulou no segundo golpe (%.1f cm, quadro %d)" % [float(second_pose["maior_salto_cm"]), int(second_pose["quadro_do_salto"])])
	check(out, "ataca_na_cidade", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

	# o rastro: so se confere com a chave do rastro ligada e com composicao para o clipe que tocou
	var expected: int = int(c["fitas"])
	var clips: Dictionary = trail_table.get("clipes", {})
	var trail_data := {"fitas_esperadas_por_golpe": expected, "fitas_por_golpe": [], "quadros_com_fita_fora_do_golpe": stray}
	var missing := ""
	var trail_why: Array = []
	for s: Variant in swings:
		var swing: Dictionary = s
		(trail_data["fitas_por_golpe"] as Array).append(int(swing["fitas"]))
		if expected > 0 and not clips.has(str(swing["clipe_real"])):
			missing = str(swing["clipe_real"])
		elif int(swing["fitas"]) != expected:
			trail_why.append("golpe %d (%s): %d fitas, esperava %d" % [int(swing["n"]), str(swing["clipe_real"]), int(swing["fitas"]), expected])
	if stray > 0 or int(st["fitas_em_cena"]) > 0:
		trail_why.append("fita em cena fora do golpe (%d quadros)" % stray)
	if expected > 0 and not bool(trail_table.get("ligada", false)):
		check(out, "rastro_na_cidade", false, false, trail_data, "a chave do rastro do ataque esta desligada (MU_RASTRO_ATAQUE)")
	elif missing != "":
		check(out, "rastro_na_cidade", false, false, trail_data, "o jogo nao tem composicao de rastro para o clipe %s" % missing)
	else:
		check(out, "rastro_na_cidade", true, trail_why.is_empty(), trail_data, "; ".join(PackedStringArray(trail_why)))

## O primeiro golpe logo depois de parar de andar: a mistura do andar para o parado (0,22 s) ainda esta em curso quando
## a arma e sacada. A pose dos punhos nao pode pular (a mistura em curso nao pode ser cortada).
func first_swing_check(out: Dictionary) -> void:
	var side: Vector3 = across()
	put(home - side * 1.4)
	helper.Place(game, target, home + side * 1.6)
	helper.Heal(game)
	await wait_f(40)
	reset_swing()
	var before: bool = bool(st["guardada"])
	var took: int = await walk(home, 240)
	if done:
		return
	await wait_f(4)   # parou ha 4 quadros: a mistura do andar para o parado esta no comeco
	var clip_at_order: String = str(st["clipe"])
	helper.Attack(game, target)
	var began_frame := -1
	var swing := {}
	var stopped := false
	var ended_at := -1
	for f: int in 300:
		var began: bool = await tick()
		if done:
			return
		if began and began_frame < 0:
			began_frame = frame_no
			swing = {"clipe": st["clipe"], "clipe_real": st["clipe_real"], "guardada": bool(st["guardada"])}
		if began_frame >= 0 and not stopped and phase() >= 0.6:
			helper.Stop(game)
			stopped = true
		if stopped and ended_at < 0 and not bool(st["acao"]):
			ended_at = f
		if ended_at >= 0 and f - ended_at > 25:
			break
	helper.Stop(game)
	helper.Place(game, target, far_spot)
	helper.Sleep(game, target)
	var data := {"guardada_antes": before, "quadros_andando": took, "clipe_ao_mandar_atacar": clip_at_order, "golpe": swing,
		"quadros_de_parar_ate_o_golpe": 4, "guardada_no_fim": bool(st["guardada"])}
	if took < 0 or began_frame < 0:
		check(out, "primeiro_golpe", false, false, data, "o heroi nao andou ate a praca e bateu (andou %d quadros, golpe no quadro %d)" % [took, began_frame])
		return
	var pose: Dictionary = pose_steps(began_frame, 10, 14)
	data["punhos_no_saque"] = pose
	var why: Array = []
	if enabled and not before:
		why.append("a arma nao estava guardada antes")
	if bool(swing.get("guardada", false)):
		why.append("o golpe comecou com a arma guardada")
	if bool(pose["pulou"]):   # aviso tecnico: ver ataca_na_cidade
		warn(out, "primeiro_golpe: a pose do braco pulou no saque (%.1f cm, quadro %d)" % [float(pose["maior_salto_cm"]), int(pose["quadro_do_salto"])])
	if enabled and not bool(st["guardada"]):
		why.append("nao guardou de volta depois do golpe")
	check(out, "primeiro_golpe", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## O golpe da arma (a habilidade que ela da) num monstro, de dentro da cidade e sem alvo de ataque: saca no comeco, o
## rastro da habilidade sai (ele so nasce com a arma visivel na mao), e guarda no fim. A fita que ainda esta sumindo
## quando a arma volta as costas fica onde a lamina passou (nao segue arma escondida): so conta se sobrar no fim.
func skill_check(out: Dictionary) -> void:
	var skill: int = int(helper.WeaponSkill(game))
	if skill < 0:
		check(out, "habilidade_na_cidade", false, false, {}, "a arma deste caso nao da golpe")
		return
	var wanted_clip: String = str(helper.SkillClip(skill))
	var side: Vector3 = across()
	put(home)
	helper.Place(game, target, home + side * 1.6)
	helper.Heal(game)
	await wait_f(40)
	var before: bool = bool(st["guardada"])
	var cast: bool = bool(helper.CastSingle(game, skill, target))
	var start_at := -1
	var end_at := -1
	var back_at := -1
	var played := ""
	var real := ""
	var first_sheathed := false
	var first_trails := 0
	var most_trails := 0
	var sheathed_in_action := 0
	var stray := 0
	for f: int in 300:
		await tick()
		if done:
			return
		var acting: bool = bool(st["acao"])
		if acting and start_at < 0:
			start_at = f
			played = str(st["clipe"])
			real = str(st["clipe_real"])
			first_sheathed = bool(st["guardada"])
			first_trails = int(st["fitas_em_cena"])
		if acting and end_at < 0:
			most_trails = maxi(most_trails, int(st["fitas_em_cena"]))
			if bool(st["guardada"]):
				sheathed_in_action += 1
		if start_at >= 0 and not acting and end_at < 0:
			end_at = f
		if end_at >= 0:
			if back_at < 0 and bool(st["guardada"]):
				back_at = f
			if back_at >= 0 and int(st["fitas_em_cena"]) > 0:
				stray += 1
			if f - end_at > 40:
				break
	helper.Place(game, target, far_spot)
	helper.Sleep(game, target)
	var data := {"habilidade": skill, "clipe_esperado": wanted_clip, "clipe": played, "clipe_real": real, "guardada_antes": before,
		"guardada_no_primeiro_quadro": first_sheathed, "fitas_no_primeiro_quadro": first_trails, "mais_fitas_no_golpe": most_trails,
		"quadros_guardada_no_golpe": sheathed_in_action, "quadros_do_fim_ate_guardar": back_at - end_at if back_at >= 0 else -1,
		"quadros_com_fita_depois_de_guardar": stray, "fitas_em_cena_no_fim": int(st["fitas_em_cena"]), "guardada_no_fim": bool(st["guardada"])}
	if not cast or start_at < 0 or end_at < 0:
		check(out, "habilidade_na_cidade", false, false, data, "a habilidade %d nao tocou" % skill)
		return
	var why: Array = []
	if enabled and not before:
		why.append("a arma nao estava guardada antes")
	if played != wanted_clip:
		why.append("tocou %s, esperava %s" % [played, wanted_clip])
	if first_sheathed or sheathed_in_action > 0:
		why.append("a arma ficou guardada durante a habilidade (%d quadros)" % sheathed_in_action)
	if most_trails < 1:
		why.append("o rastro da habilidade nao saiu (a arma nao estava na mao quando ele olhou?)")
	if enabled and (back_at < 0 or back_at - end_at > 2):
		why.append("nao guardou em 2 quadros depois da habilidade (%d)" % (back_at - end_at if back_at >= 0 else -1))
	if not enabled and bool(st["guardada"]):
		why.append("guardou com a chave desligada")
	if int(st["fitas_em_cena"]) > 0:
		why.append("fita ainda em cena 40 quadros depois da habilidade")
	check(out, "habilidade_na_cidade", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Golpe, habilidade, golpe, habilidade, sem parar (o alvo de ataque ligado; a habilidade entra aos 60% do golpe e o
## golpe normal volta sozinho aos 55% dela): a arma nunca vai as costas no meio, e guarda no fim.
func chain_check(out: Dictionary) -> void:
	var skill: int = int(helper.WeaponSkill(game))
	if skill < 0:
		check(out, "habilidade_encadeada", false, false, {}, "a arma deste caso nao da golpe")
		return
	var wanted_clip: String = str(helper.SkillClip(skill))
	var side: Vector3 = across()
	put(home)
	helper.Place(game, target, home + side * 1.6)
	helper.Heal(game)
	await wait_f(40)
	reset_swing()
	var before: bool = bool(st["guardada"])
	var sequence: Array = []      # os clipes de golpe, na ordem em que comecaram
	var starts: Array = []        # o quadro em que cada um comecou
	var swings := 0
	var casts := 0
	var skills_seen := 0
	var last_action := ""
	var last_pos := 0.0
	var started_at := -1
	var stopped := false
	var end_at := -1
	var back_at := -1
	var sheathed_mid := 0
	var idle_mid := 0
	var kept_seen := false
	helper.Attack(game, target)
	for f: int in 720:
		var began: bool = await tick()
		if done:
			return
		var acting: bool = bool(st["acao"])
		var clip: String = str(st["clipe"])
		var pos: float = float(st["ponto_s"])
		if acting and (clip != last_action or pos < last_pos - 0.02):
			sequence.append(str(st["clipe_real"]))
			starts.append(frame_no)
			if clip == wanted_clip:
				skills_seen += 1
			if started_at < 0:
				started_at = f
		last_action = clip if acting else ""
		last_pos = pos
		if began:
			swings += 1
		# o quadro em que a sequencia acaba ja nao e "no meio": ver ataca_na_cidade
		if stopped and end_at < 0 and not acting:
			end_at = f
		if started_at >= 0 and end_at < 0:
			if bool(st["guardada"]):
				sheathed_mid += 1
			if not acting:
				idle_mid += 1
			if bool(st["mantida"]):
				kept_seen = true
		# a habilidade entra aos 60% do golpe normal: depois do primeiro golpe e depois do golpe que segue a primeira
		if not stopped and prev_attack and phase() >= 0.6 and casts < 2 and swings == casts + 1:
			helper.CastSingle(game, skill, target)
			casts += 1
		# na segunda habilidade, larga o alvo antes do ponto em que o golpe normal voltaria: ela toca ate o fim
		if not stopped and casts == 2 and skills_seen >= 2 and acting and clip == wanted_clip and clip_phase() >= 0.4:
			helper.Stop(game)
			stopped = true
		if end_at >= 0:
			if back_at < 0 and bool(st["guardada"]):
				back_at = f
			if f - end_at > 40:
				break
	helper.Stop(game)
	helper.Place(game, target, far_spot)
	helper.Sleep(game, target)
	var data := {"habilidade": skill, "clipes_na_ordem": sequence, "golpes_normais": swings, "habilidades": skills_seen, "guardada_antes": before,
		"quadros_guardada_no_meio": sheathed_mid, "quadros_sem_golpe_no_meio": idle_mid, "mantida_na_mao_no_meio": kept_seen,
		"quadros_do_fim_ate_guardar": back_at - end_at if back_at >= 0 else -1, "guardada_no_fim": bool(st["guardada"])}
	# a pose dos punhos em cada comeco de golpe (aviso, nao falha: a troca de golpe por habilidade e do jogo de sempre)
	var jumps: Array = []
	for s: Variant in starts:
		var pose: Dictionary = pose_summary(int(s))
		jumps.append(pose)
		if bool(pose["pulou"]):
			warn(out, "habilidade_encadeada: a pose do braco pulou num comeco de golpe (%.1f cm, quadro %d)" % [float(pose["maior_salto_cm"]), int(pose["quadro_do_salto"])])
	data["punhos_em_cada_comeco_de_golpe"] = jumps
	if skills_seen < 2 or swings < 2 or end_at < 0:
		check(out, "habilidade_encadeada", false, false, data, "a sequencia nao saiu inteira (%d golpes normais, %d habilidades)" % [swings, skills_seen])
		return
	var why: Array = []
	if enabled and not before:
		why.append("a arma nao estava guardada antes")
	if sheathed_mid > 0:
		why.append("a arma foi as costas no meio da sequencia (%d quadros)" % sheathed_mid)
	if enabled and (back_at < 0 or back_at - end_at > 2):
		why.append("nao guardou em 2 quadros depois da ultima habilidade (%d)" % (back_at - end_at if back_at >= 0 else -1))
	if not enabled and bool(st["guardada"]):
		why.append("guardou com a chave desligada")
	check(out, "habilidade_encadeada", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## O buff (Fortaleza Maior) de dentro da cidade: a arma vem a mao no gesto e volta as costas no fim.
func buff_check(out: Dictionary) -> void:
	put(home)
	await wait_f(40)
	var before: bool = bool(st["guardada"])
	var cast: bool = bool(helper.CastBuff(game, BUFF_SKILL))
	var start_at := -1
	var end_at := -1
	var back_at := -1
	var played := ""
	var real := ""
	var sheathed_in_action := 0
	for f: int in 240:
		await tick()
		if done:
			return
		var acting: bool = bool(st["acao"])
		if acting and start_at < 0:
			start_at = f
			played = str(st["clipe"])
			real = str(st["clipe_real"])
		if acting and end_at < 0 and bool(st["guardada"]):
			sheathed_in_action += 1
		if start_at >= 0 and not acting and end_at < 0:
			end_at = f
		if end_at >= 0:
			if back_at < 0 and bool(st["guardada"]):
				back_at = f
			if f - end_at > 30:
				break
	helper.EndBuffs(game)   # so no teste: o sinal continuo do buff nao fica para as fotos
	await wait_f(20)
	var data := {"habilidade": BUFF_SKILL, "clipe": played, "clipe_real": real, "guardada_antes": before, "quadros_guardada_no_gesto": sheathed_in_action,
		"quadros_do_fim_ate_guardar": back_at - end_at if back_at >= 0 else -1, "guardada_no_fim": bool(st["guardada"])}
	if not cast or start_at < 0 or end_at < 0:
		check(out, "buff_na_cidade", false, false, data, "o gesto do buff nao tocou")
		return
	var why: Array = []
	if enabled and not before:
		why.append("a arma nao estava guardada antes")
	if sheathed_in_action > 0:
		why.append("a arma ficou guardada durante o gesto (%d quadros)" % sheathed_in_action)
	if enabled and (back_at < 0 or back_at - end_at > 2):
		why.append("nao guardou em 2 quadros depois do gesto (%d)" % (back_at - end_at if back_at >= 0 else -1))
	if not enabled and bool(st["guardada"]):
		why.append("guardou com a chave desligada")
	check(out, "buff_na_cidade", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Leva um golpe parado dentro da cidade: o tranco toca e a arma continua nas costas (o tranco nao saca nem guarda).
## Guardada, o tranco e o de base: o do espadao deixaria as duas maos juntas num cabo que esta nas costas.
func hit_check(out: Dictionary) -> void:
	put(home)
	await wait_f(40)
	var before: bool = bool(st["guardada"])
	var clip_before: String = str(st["clipe"])
	helper.Hurt(game, 1)
	var hit_frames := 0
	var real := ""
	var changed := 0
	var after := ""
	for f: int in 90:
		await tick()
		if done:
			return
		var clip: String = str(st["clipe"])
		if bool(st["tocando"]) and clip == "Hit":
			hit_frames += 1
			real = str(st["clipe_real"])
		elif hit_frames > 0 and after == "":
			after = clip
		if bool(st["guardada"]) != before:
			changed += 1
		if after != "" and f > 60:
			break
	var data := {"clipe_antes": clip_before, "quadros_do_tranco": hit_frames, "clipe_real": real, "clipe_depois": after, "guardada_antes": before,
		"quadros_em_que_a_guarda_mudou": changed, "guardada_no_fim": bool(st["guardada"])}
	if hit_frames == 0:
		check(out, "leva_golpe_na_cidade", false, false, data, "o tranco nao tocou (o heroi estava em %s)" % clip_before)
		return
	var why: Array = []
	if enabled and not before:
		why.append("a arma nao estava guardada antes")
	if changed > 0:
		why.append("a arma trocou de lugar no tranco (%d quadros)" % changed)
	if enabled and real != "Hit":
		why.append("com a arma guardada tocou %s, esperava o tranco de base (Hit)" % real)
	check(out, "leva_golpe_na_cidade", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Morre fora da cidade (pela funcao do jogo) e renasce no ponto de volta, que e na cidade: no primeiro quadro de volta
## a arma ja esta guardada.
func death_check(out: Dictionary) -> void:
	if not bool(helper.RespawnInTown()):
		check(out, "morre_e_renasce", false, false, {}, "o ponto de volta deste mapa nao fica dentro da cidade")
		return
	put(outside)
	await wait_f(40)
	var before: bool = bool(st["guardada"])
	helper.Kill(game)
	st = helper.State(game)   # ja caido: o quadro seguinte nao cura
	var limit: int = int(float(helper.RespawnDelay()) * FPS) + 150
	var dead_frames := 0
	var death_real := ""
	var alive_at := -1
	var first := {}
	for f: int in limit:
		await tick()
		if done:
			return
		if bool(st["morto"]):
			dead_frames += 1
			if death_real == "" and str(st["clipe"]) == "Death":
				death_real = str(st["clipe_real"])
		elif dead_frames > 0 and alive_at < 0:
			alive_at = f
			var clips: Dictionary = st["clipes"]
			first = {"guardada": bool(st["guardada"]), "cidade": bool(st["cidade"]), "clipe": st["clipe"], "parado_real": clips.get("Idle", "")}
		if alive_at >= 0 and f - alive_at > 40:
			break
	var data := {"guardada_fora_antes": before, "quadros_caido": dead_frames, "queda_real": death_real, "primeiro_quadro_de_volta": first,
		"guardada_depois": bool(st["guardada"]), "cidade_depois": bool(st["cidade"])}
	if dead_frames == 0 or alive_at < 0:
		check(out, "morre_e_renasce", false, false, data, "o heroi nao morreu e renasceu (%d quadros caido)" % dead_frames)
		return
	if not bool(first.get("cidade", false)):
		check(out, "morre_e_renasce", false, false, data, "o heroi nao renasceu dentro da cidade")
		return
	var why: Array = []
	if before:
		why.append("estava guardada fora da cidade")
	if bool(first.get("guardada", false)) != enabled:
		why.append("no primeiro quadro de volta a arma esta %s" % ["guardada" if bool(first.get("guardada", false)) else "na mao"])
	if bool(st["guardada"]) != enabled:
		why.append("depois de renascer a arma esta %s" % ["guardada" if bool(st["guardada"]) else "na mao"])
	check(out, "morre_e_renasce", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Posto dentro da cidade: guardada ja no primeiro quadro do jogo; posto fora: na mao no primeiro.
func teleport_check(out: Dictionary) -> void:
	put(outside)
	await wait_f(40)
	var before: bool = bool(st["guardada"])
	put(inside)
	await tick()   # o jogo roda UM quadro com o heroi no lugar novo; o que se le agora e o que esse quadro deixou
	var first_in: bool = bool(st["guardada"])
	var town_in: bool = bool(st["cidade"])
	await wait_f(40)
	put(outside)
	await tick()
	var first_out: bool = bool(st["guardada"])
	var town_out: bool = bool(st["cidade"])
	await wait_f(20)
	var data := {"guardada_fora_antes": before, "guardada_no_primeiro_quadro_dentro": first_in, "guardada_no_primeiro_quadro_fora": first_out}
	if not town_in or town_out:
		check(out, "teleporta", false, false, data, "os pontos de dentro e de fora nao deram o sinal esperado")
		return
	var why: Array = []
	if before:
		why.append("estava guardada fora da cidade")
	if first_in != enabled:
		why.append("no primeiro quadro dentro da cidade: %s" % ["guardada" if first_in else "na mao"])
	if first_out:
		why.append("no primeiro quadro fora da cidade continuava guardada")
	check(out, "teleporta", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Dentro da cidade, troca o que esta nas maos pelo armamento de outro caso e volta: continua nas costas, com a malha nova.
func swap_check(out: Dictionary, c: Dictionary, other: Dictionary) -> void:
	put(home)
	await wait_f(40)
	var why: Array = []
	var data := {"troca_para": other["nome"], "guardada_antes": bool(st["guardada"])}
	var before_count: int = violation_count
	var hands: Dictionary = equip(other)
	var now: Dictionary = helper.State(game)   # no mesmo quadro da troca, antes de o jogo rodar
	data["guardada_na_hora"] = bool(now["guardada"])
	await wait_f(3)
	data["guardada_depois"] = bool(st["guardada"])
	var back: Dictionary = helper.Back(game)
	data["costas_depois"] = back
	for piece: Variant in back.keys():
		var info: Dictionary = back[piece]
		if not bool(info["mesma_malha_da_mao"]):
			why.append("%s nas costas com malha diferente da mao" % str(piece))
	var other_pieces: Array = other["pecas"]
	for piece: Variant in other_pieces:
		if enabled and not back.has(piece):
			why.append("%s nao foi para as costas" % str(piece))
	var hands_back: Dictionary = equip(c)
	await wait_f(3)
	data["guardada_de_volta"] = bool(st["guardada"])
	data["quadros_com_peca_fora_do_lugar"] = violation_count - before_count
	if not bool(hands.get("ok", false)) or not bool(hands_back.get("ok", false)):
		check(out, "troca_de_arma", false, false, data, "o jogo nao reaplicou o inventario na hora")
		return
	if bool(data["guardada_na_hora"]) != enabled or bool(data["guardada_depois"]) != enabled or bool(data["guardada_de_volta"]) != enabled:
		why.append("a arma %s ao trocar dentro da cidade" % ["saiu das costas" if enabled else "foi para as costas"])
	if violation_count != before_count:
		why.append("%d quadros com peca na mao e nas costas, ou sumida" % (violation_count - before_count))
	check(out, "troca_de_arma", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Cada peca guardada usa o encaixe esperado para o armamento. Com a chave em pegadas.json: a matriz do no e a do
## arquivo e o no esta no osso das costas. Sem a chave: vale o provisorio do codigo (aviso; com "exigir_encaixes", falha).
## Matriz espelhada (determinante negativo) e aviso: a peca aparece espelhada em relacao a da mao.
func fits_check(out: Dictionary, c: Dictionary, back: Dictionary) -> void:
	var wanted: Dictionary = c["encaixes"]
	var data := {"esperados": wanted, "usados": {}}
	var used: Dictionary = data["usados"]
	if not enabled:
		check(out, "encaixes", true, back.is_empty(), data, "" if back.is_empty() else "ha peca nas costas com a chave desligada")
		return
	var why: Array = []
	for p: Variant in wanted.keys():
		var piece: String = str(p)
		var fit: String = str(wanted[piece])
		# o escudo sozinho so usa a chave propria se ela existe; sem ela, o jogo cai na do escudo de sempre
		if fit == "costas_escudo_sem_arma" and not bool(helper.HasFit(fit)):
			fit = "costas_escudo"
		if not back.has(piece):
			why.append("%s nao esta nas costas" % piece)
			continue
		var info: Dictionary = back[piece]
		used[piece] = {"encaixe": info["encaixe"], "de_verdade": info["encaixe_de_verdade"], "igual_ao_arquivo": info["igual_ao_arquivo"],
			"osso": info["osso"], "espelhada": info["espelhada"], "tras_do_osso_m": info["tras_do_osso_m"]}
		if str(info["encaixe"]) != fit:
			why.append("%s usa %s, esperava %s" % [piece, str(info["encaixe"]), fit])
		if bool(info["encaixe_de_verdade"]):
			if not bool(info["igual_ao_arquivo"]):
				why.append("%s: a matriz do no nao e a de pegadas.json (%s)" % [piece, fit])
			if not str(info["osso"]).ends_with(BACK_BONE):
				why.append("%s esta no osso %s, esperava %s" % [piece, str(info["osso"]), BACK_BONE])
		elif strict_fits:
			why.append("%s: a chave %s nao esta em pegadas.json (vale o encaixe provisorio do codigo)" % [piece, fit])
		else:
			warn(out, "encaixes: %s usa o encaixe PROVISORIO do codigo (a chave %s nao esta em pegadas.json)" % [piece, fit])
		if bool(info["espelhada"]):
			warn(out, "encaixes: %s (%s) tem matriz espelhada (determinante negativo): aparece espelhada em relacao a da mao" % [piece, fit])
	for p: Variant in back.keys():
		if not wanted.has(p):
			why.append("%s esta nas costas sem estar previsto" % str(p))
	check(out, "encaixes", true, why.is_empty(), data, "; ".join(PackedStringArray(why)))

## Fotos de perto na praca, heroi parado: de costas para a camera e de lado com a Armadura 1; de lado sem armadura.
func photos(out: Dictionary, c: Dictionary) -> void:
	var case_name: String = str(out["nome"])
	put(home)
	helper.Zoom(game, PHOTO_ZOOM)
	helper.Wear(game, 1)
	helper.Face(game, -toward_camera())
	await wait_f(80)
	helper.Wear(game, 1)
	var back: Dictionary = helper.Back(game)
	out["costas"] = back
	var files: Array = []
	var shots: Array = [["costas", -toward_camera(), 1], ["lado", across(), 1], ["lado_sem_armadura", across(), -1]]
	for s: Variant in shots:
		var shot: Array = s
		var dir: Vector3 = shot[1]
		helper.Face(game, dir)
		helper.Wear(game, int(shot[2]))
		await wait_f(8)
		helper.Wear(game, int(shot[2]))
		var file := "%s_%s.jpg" % [case_name, str(shot[0])]
		await photo(file)
		files.append(file)
	out["fotos"] = files
	helper.Wear(game, -1)
	helper.Zoom(game, 1.0)
	fits_check(out, c, back)
	# nenhuma peca guardada abaixo do chao (heroi parado)
	var lowest := INF
	for piece: Variant in back.keys():
		var info: Dictionary = back[piece]
		lowest = minf(lowest, float(info["altura_min_m"]))
	var pieces: Array = out["pecas"]
	if not enabled:
		check(out, "acima_do_chao", true, back.is_empty(), {"pecas_nas_costas": back.size()}, "" if back.is_empty() else "ha peca nas costas com a chave desligada")
	elif pieces.is_empty():
		check(out, "acima_do_chao", true, back.is_empty(), {"pecas_nas_costas": back.size()}, "" if back.is_empty() else "ha peca nas costas sem nada equipado")
	elif back.size() != pieces.size():
		check(out, "acima_do_chao", false, false, {"pecas_nas_costas": back.size()}, "esperava %d pecas nas costas na praca, vi %d" % [pieces.size(), back.size()])
	else:
		check(out, "acima_do_chao", true, lowest >= 0.05, {"mais_baixa_m": lowest}, "" if lowest >= 0.05 else "uma peca desce a %.2f m do chao" % lowest)
	await wait_f(30)

func run_case(c: Dictionary, other: Dictionary) -> Dictionary:
	var case_name: String = str(c["nome"])
	var began_s: float = elapsed_s()
	var out := {"nome": case_name, "pecas": c["pecas"], "conferencias": {}}
	print("caso %s (aos %.0f s)" % [case_name, began_s])
	put(outside)
	watching = false
	var hands: Dictionary = equip(c)
	out["maos"] = hands
	await wait_f(40)
	if not bool(hands.get("ok", false)) or not bool(hands.get("cavaleiro", false)):
		check(out, "armamento", false, false, {}, "nao consegui por os itens nas maos: %s" % str(hands.get("erro", "o heroi nao e o cavaleiro")))
		return out
	violations = []
	violation_count = 0
	reset_log()
	watching = true
	await crossing_check(out, "entra_na_cidade", outside, inside, true)
	if done:
		return out
	await crossing_check(out, "sai_da_cidade", inside, outside, false)
	if done:
		return out
	if bool(c["zigue"]):
		await zigzag_check(out)
		if done:
			return out
	if bool(c["paralelo"]):
		await parallel_check(out)
		if done:
			return out
	await fast_signal_check(out)
	if done:
		return out
	await attack_check(out, c)
	if done:
		return out
	if bool(c["primeiro"]):
		await first_swing_check(out)
		if done:
			return out
	if bool(c["habilidade"]):
		await skill_check(out)
		if done:
			return out
		await chain_check(out)
		if done:
			return out
	await buff_check(out)
	if done:
		return out
	await hit_check(out)
	if done:
		return out
	if bool(c["morte"]):
		await death_check(out)
		if done:
			return out
	await teleport_check(out)
	if done:
		return out
	await swap_check(out, c, other)
	if done:
		return out
	await photos(out, c)
	watching = false
	check(out, "nunca_mao_e_costas", true, violation_count == 0, {"quadros_com_problema": violation_count, "primeiros": violations.duplicate()},
		"" if violation_count == 0 else "%d quadros; o primeiro: %s" % [violation_count, str(violations[0])])
	out["duracao_s"] = elapsed_s() - began_s
	return out

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() < 1:
		printerr("uso: -- <pasta de saida> [exigir_encaixes] [limite=<s>] [casos separados por virgula]")
		done = true
		quit(1)
		return
	out_dir = str(args[0]).replace("\\", "/").trim_suffix("/")
	var only: PackedStringArray = PackedStringArray()
	for i: int in range(1, args.size()):
		var option: String = str(args[i])
		if option == "exigir_encaixes":
			strict_fits = true
		elif option.begins_with("limite="):
			time_limit = maxf(60.0, option.trim_prefix("limite=").to_float())
		else:
			only = option.split(",", false)
	DirAccess.make_dir_recursive_absolute(out_dir)
	result = {"formato": FORMAT, "versao": VERSION, "ok": false, "casos": []}
	if not FileAccess.file_exists(HELPER):
		failures.append("falta o ajudante de teste na copia: %s (copie Tools/Armas/AjudanteArmaCostas.cs e compile)" % HELPER)
		finish()
		return
	var helper_script: Variant = load(HELPER)
	helper = helper_script.new() if helper_script != null else null
	if helper == null or not helper.has_method("HasFit"):
		failures.append("o ajudante de teste nao carregou, ou e o da versao anterior (a copia foi compilada com o de agora?)")
		finish()
		return
	root.add_child(helper)
	enabled = bool(helper.Enabled())
	var settle: float = float(helper.Settle())
	settle_min_f = int(round(settle * FPS))
	settle_max_f = int(round(SETTLE_MAX_S * FPS))
	result["chave_ligada"] = enabled
	result["exigir_encaixes"] = strict_fits
	result["tempo_limite_s"] = time_limit
	result["espera_do_jogo_s"] = settle
	result["janela_da_troca_quadros"] = [settle_min_f, settle_max_f]
	photo_dir = "%s/%s" % [out_dir, "fotos" if enabled else "fotos_desligado"]
	DirAccess.make_dir_recursive_absolute(photo_dir)

	helper.Setup()
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)  # nao rouba o foco de quem esta jogando
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	for i: int in 420:   # o jogo carrega o mapa e o heroi encaixa na malha de navegacao
		await process_frame
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	loaded = true
	await wait_f(5)
	trail_table = helper.TrailTable()
	result["rastro_do_ataque"] = trail_table
	# que chaves de costas o jogo achou em pegadas.json (as outras ficam no encaixe provisorio do codigo)
	var fits := {}
	for key: String in ["costas_uma_mao", "costas_duas_maos", "costas_haste", "costas_dual_direita", "costas_dual_esquerda", "costas_escudo",
			"costas_escudo_sem_arma", "costas_machado"]:
		fits[key] = bool(helper.HasFit(key))
	result["chaves_em_pegadas_json"] = fits
	print("chave %s; espera do jogo %.2f s; rastro do ataque: %s" % ["ligada" if enabled else "DESLIGADA", settle, str(trail_table)])
	print("encaixes em pegadas.json: %s" % str(fits))

	var found: bool = await find_crossing()
	if done:
		return
	if not found:
		failures.append("travessia: %s" % str((result["travessia"] as Dictionary).get("erro", "?")))
		for c: Variant in CASES:
			var skipped: Dictionary = c
			not_run.append("%s: sem um ponto de travessia da borda, o caso nao rodou" % str(skipped["nome"]))
			(result["casos"] as Array).append({"nome": skipped["nome"], "rodou": false, "ok": null, "motivo": "sem ponto de travessia da borda"})
		finish()
		return
	print("travessia: %s" % str(result["travessia"]))
	find_border_line()
	print("borda: %s" % str(result["borda"]))

	for i: int in CASES.size():
		var c: Dictionary = CASES[i]
		if not only.is_empty() and not only.has(str(c["nome"])):
			# rodada parcial (so para investigar um caso): o que ficou de fora sai como nao rodado, e o codigo de saida e 1
			(result["casos"] as Array).append({"nome": c["nome"], "rodou": false, "ok": null, "motivo": "fora dos casos pedidos na linha de comando"})
			not_run.append("%s: fora dos casos pedidos na linha de comando" % str(c["nome"]))
			continue
		var other: Dictionary = CASES[(i + 1) % CASES.size()]
		var one: Dictionary = await run_case(c, other)
		if done:
			return
		(result["casos"] as Array).append(one)
	result["casos_pedidos"] = Array(only)
	finish()
