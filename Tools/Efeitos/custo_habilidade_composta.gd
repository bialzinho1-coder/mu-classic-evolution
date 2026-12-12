extends SceneTree
## F2-E5b: MEDE o custo do efeito de habilidade composto (SkillEffectTable.TryPlay, atras da chave MU_HABILIDADE_COMPOSTA)
## ao lado do feito a mao (WeaponStrikeVfx.Play) e da cena sem efeito, com DEZ EFEITOS disparados no mesmo quadro.
## E MEDIDA LADO A LADO, classe "medida sem referencia": nao ha orcamento de quadro escrito no projeto, entao este
## roteiro NAO aprova nem reprova nada. Codigo de saida 0 = mediu tudo o que foi pedido; 1 = faltou medir alguma coisa
## (a condicao composta nao roda com a chave desligada, um disparo nao montou, o tempo-limite, o ajudante ausente).
## Precisa do ajudante Tools/Efeitos/AjudanteCustoHabilidade.cs em Client/Scripts (so na copia de teste, nunca no
## projeto) e da copia compilada. COM JANELA, nunca --headless, e SEM --fixed-fps (a medida e de tempo real).
##
## Uso (da copia de teste, com o jogo do Diretor fechado; a condicao composta so roda se o processo NASCER com a chave):
##   MU_HABILIDADE_COMPOSTA=1 godot --path Client --resolution 1600x900 --script <este> -- <pasta de saida> [chave=valor ...]
## Opcoes (chave=valor): repeticoes (padrao 30), janela_s (0.40), copias (10), raio_m (2.0), niveis (padrao 0,2 = Baixo e
## Alto; 0 Baixo, 1 Medio, 2 Alto, 3 Ultra).
## Sem a chave no ambiente o roteiro roda a base e o feito a mao, RECUSA a condicao composta, diz isso e sai com 1.
## Saida: <pasta>/custo.json e uma tabela curta no log.
##
## O QUE SE MEDE
## A cena: o jogo desconectado (Lorencia, cavaleiro com a espada 903 na mao), num trecho de campo fora da cidade com os
## monstros em volta adormecidos. Os alvos sao DEZ PONTOS no chao, num circulo de 2,0 m em volta do heroi (um a cada
## 36 graus), e nao dez monstros: as duas entradas do efeito recebem so o ponto do alvo, e dez monstros de prova
## acrescentariam o desenho, a animacao e o cerebro deles as tres condicoes (ruido igual nos tres lados, que so
## esconderia a diferenca). O heroi toca o clipe da Estocada (PlaySkill, a funcao do jogo) nas TRES condicoes, e o
## disparo sai no quadro em que o clipe passa do acerto: a mesma entrada do jogo nos tres lados.
## As condicoes: "base" (nada e criado), "a_mao" (dez WeaponStrikeVfx.Play), "composto" (dez SkillEffectTable.TryPlay).
## Por nivel de graficos: um disparo de aquecimento por condicao (fora da medida; dele sai o censo dos nos do efeito),
## depois as repeticoes, com as condicoes intercaladas e a ordem girando a cada repeticao (o que varia devagar na
## maquina cai igual nos tres lados). Entre disparos espera-se tudo sumir e o clipe acabar.
## A janela: 0,40 s a partir do comeco do quadro do disparo (o quadro 0 e o que cria os efeitos).
## O tempo de quadro, tres marcas do mesmo cronometro por quadro (ver o ajudante): intervalo (de um quadro ao seguinte),
## processo (do comeco do passo de processo ao comeco do desenho: inclui a criacao dos efeitos no quadro 0) e desenho
## (o desenho na CPU, com a entrega da imagem). Mais o que o motor informa do desenho (render CPU e GPU do viewport,
## com alguns quadros de atraso). Mediana, percentil 95 e maximo pelo posto mais proximo, com todas as janelas juntas.
## Contadores do motor por quadro: nos (OBJECT_NODE_COUNT), recursos (OBJECT_RESOURCE_COUNT), chamadas de desenho
## (RENDER_TOTAL_DRAW_CALLS_IN_FRAME), objetos e primitivas desenhados. O pico da janela sai em diferenca sobre a leitura
## de antes do disparo; a sobra e a leitura depois de tudo sumir menos a de antes.
## A parte, com cronometro: cada chamada (a primeira de cada disparo e todas), a PRIMEIRA chamada do processo de cada
## entrada (o tranco: compilacao do codigo, materiais, e na composta a leitura da pasta), a releitura da pasta e as
## partes do disparo composto que nao criam no (ler o arquivo, interpretar, montar o CompositionRig, tirar a pose).
##
## SINCRONIA VERTICAL: com ela ligada o intervalo entre quadros e o da tela (16,7 ms a 60 Hz) e nao o custo. A medida
## desliga a sincronia e o limite de quadros pelo caminho do jogo (GraphicsSettings.Apply), SO NA MEMORIA (nunca Save: o
## arquivo de opcoes do jogador nao e gravado), e restaura as duas e o nivel de graficos no fim (tambem no tempo-limite).
## O custo.json diz o que estava e o que ficou.
##
## O QUE ESTA MEDIDA NAO DIZ
## - E uma maquina so (a do custo.json), numa rodada so: outro computador da outros numeros, e ate outra ordem.
## - Sao dez EFEITOS em volta de um heroi, nao dez jogadores: sem dez herois animados, sem dez rastros de arma, sem
##   numeros de dano, sem som e sem rede. O custo de uma luta de verdade e maior dos dois lados.
## - E a janela da copia de teste, no tamanho em que ela abriu, sem limite de quadros: quadros de 1 a 3 ms nao sao o
##   que o jogador ve com a sincronia ligada; servem para comparar os tres lados entre si.
## - Os dez efeitos nascem no MESMO quadro, o pior caso de criacao; espalhados em quadros diferentes o pico e menor.
## - So a Estocada (902), so a composicao de prova, so os niveis de graficos pedidos.
## - Nao ha limite: nenhum numero daqui e "bom" ou "ruim" sozinho. Quem julga e o Diretor, com a tabela na mao.

const HELPER := "res://Scripts/AjudanteCustoHabilidade.cs"
const FORMAT := "custo-habilidade-composta"
const VERSION := 1
const TIME_LIMIT_S := 1500.0
const SKILL := 902   # Estocada
const SWORD := 903   # a espada da mao direita (a da composicao de prova)
const KINDS := ["base", "a_mao", "composto"]
const LEVEL_NAMES := ["Baixo", "Medio", "Alto", "Ultra"]
const QUIET_S := 0.25        # espera minima antes de cada disparo, com tudo ja sumido e o clipe acabado
const SETTLE_S := 0.10       # espera depois de tudo sumir, antes de ler os contadores de sobra
const QUIET_LIMIT_S := 4.0   # ate quando se espera tudo sumir
const IMPACT_LIMIT_S := 3.0  # ate quando se espera o clipe chegar ao acerto

var out_dir := ""
var helper: Node
var game: Node
var player: Node3D
var camera: Camera3D
var started := 0
var done := false
var enabled := false
var problems: Array = []
var result := {}
var repetitions := 30
var window_s := 0.40
var copies := 10
var radius_m := 2.0
var levels: Array = [0, 2]

func _initialize() -> void:
	started = Time.get_ticks_msec()
	_run.call_deferred()

## o relogio do roteiro: chamado pelo motor a cada quadro
func _process(_delta: float) -> bool:
	if not done and Time.get_ticks_msec() - started > TIME_LIMIT_S * 1000.0:
		problem("tempo-limite: passou de %d s" % int(TIME_LIMIT_S))
		finish()
	return false

## O que impediu de medir alguma coisa (nao e reprovacao do efeito: e medida que faltou).
func problem(text: String) -> void:
	problems.append(text)
	printerr("NAO MEDIDO: ", text)

func finish() -> void:
	if done:
		return
	done = true
	if helper != null and game != null:
		var back: Dictionary = helper.RestoreGraphics(game)
		result["graficos_restaurados"] = back
		if not bool(back.get("ok", false)):
			problem("nao restaurei as opcoes de grafico: %s" % str(back.get("erro", "?")))
	result["nao_medido"] = problems
	result["mediu_tudo"] = problems.is_empty()
	if out_dir != "":
		var path := "%s/custo.json" % out_dir
		var f := FileAccess.open(path, FileAccess.WRITE)
		if f != null:
			f.store_string(JSON.stringify(result, " ", false))
			f.close()
		else:
			printerr("ERRO: nao consegui gravar ", path)
	print("custo da habilidade composta (chave %s): %s" % ["LIGADA" if enabled else "desligada",
		"mediu tudo (medida sem referencia: nada e aprovado nem reprovado aqui)" if problems.is_empty() else "FALTOU MEDIR %d coisa(s)" % problems.size()])
	quit(0 if problems.is_empty() else 1)

func wait_s(seconds: float) -> void:
	var until := Time.get_ticks_usec() + int(seconds * 1000000.0)
	await process_frame
	while Time.get_ticks_usec() < until:
		await process_frame

func across() -> Vector3:
	var r := camera.global_transform.basis.x
	return Vector3(r.x, 0, r.z).normalized()

func put(at: Vector3) -> void:
	helper.Stop(game)
	player.global_position = Vector3(at.x, 0.1, at.z)

## Espera tudo sumir e o clipe do golpe acabar. Devolve falso se nao sumiu no prazo.
func quiet() -> bool:
	var until := Time.get_ticks_usec() + int(QUIET_LIMIT_S * 1000000.0)
	while int(helper.Alive(game)) > 0 or bool(helper.ClipBusy(game, SKILL)):
		await process_frame
		if Time.get_ticks_usec() > until:
			return false
	return true

## UM DISPARO: espera a cena quieta, toca o clipe, dispara "amount" efeitos no quadro do acerto, espera a janela e a
## limpeza, e devolve o resumo da janela com os contadores de antes e de depois. "store": a janela entra na condicao.
func shot(kind: String, key: String, store: bool, census: bool, amount: int) -> Dictionary:
	var out := {"condicao": kind, "ok": false}
	var calm: bool = await quiet()
	if not calm:
		out["erro"] = "a cena nao ficou quieta antes do disparo"
		return out
	await wait_s(QUIET_S)
	var before: Dictionary = helper.Counts()
	var played: Dictionary = helper.PlayClip(game, SKILL)
	if not bool(played.get("ok", false)):
		out["erro"] = "o clipe nao tocou: %s" % str(played.get("erro", "?"))
		return out
	var fired := {}
	var until := Time.get_ticks_usec() + int(IMPACT_LIMIT_S * 1000000.0)
	while true:
		await process_frame
		if bool(helper.AtImpact(game, SKILL)):
			fired = helper.Fire(game, kind, SKILL, amount, radius_m, window_s)
			break
		if Time.get_ticks_usec() > until:
			out["erro"] = "o clipe nao chegou ao acerto em %.1f s" % IMPACT_LIMIT_S
			return out
	if not bool(fired.get("ok", false)):
		out["erro"] = str(fired.get("erro", "?"))
		return out
	if census:
		out["censo"] = helper.Census(game)
	until = Time.get_ticks_usec() + int((window_s + 5.0) * 1000000.0)
	while not bool(helper.WindowDone()):
		await process_frame
		if Time.get_ticks_usec() > until:
			out["erro"] = "a janela nao fechou"
			return out
	var window: Dictionary = helper.Collect(key, store, int(before["nos"]), int(before["recursos"]))
	if not bool(window.get("ok", false)):
		out["erro"] = str(window.get("erro", "?"))
		return out
	var cleared: bool = await quiet()
	await wait_s(SETTLE_S)
	var after: Dictionary = helper.Counts()
	out["ok"] = true
	out["feitos"] = int(fired["feitos"])
	out["falhas"] = int(fired["falhas"])
	out["por_chamada_ms"] = fired["por_chamada_ms"]
	out["juntas_ms"] = fired["juntas_ms"]
	out["marca_do_quadro_0"] = fired["marca_do_quadro_0"]
	out["janela"] = window
	out["sumiu_no_prazo"] = cleared
	out["sobra"] = {"nos": int(after["nos"]) - int(before["nos"]), "recursos": int(after["recursos"]) - int(before["recursos"]),
		"nos_orfaos": int(after["nos_orfaos"]) - int(before["nos_orfaos"]), "vfx_vivos": int(after["vfx_vivos"]) - int(before["vfx_vivos"]),
		"condutores_vivos": int(after["condutores_vivos"])}
	var expected := 0 if kind == "base" else amount
	if int(fired["feitos"]) != expected or int(fired["falhas"]) != 0:
		out["ok"] = false
		out["erro"] = "%d de %d efeitos montados (%d chamadas devolveram falso)" % [int(fired["feitos"]), expected, int(fired["falhas"])]
	elif bool(window["estourou"]):
		out["ok"] = false
		out["erro"] = "a janela teve mais quadros do que o ajudante guarda"
	return out

func series(values: Array) -> Dictionary:
	if values.is_empty():
		return {"amostras": 0}
	var sorted := values.duplicate()
	sorted.sort()
	var total := 0.0
	for v in sorted:
		total += float(v)
	return {"amostras": sorted.size(), "primeira": values[0], "mediana": sorted[int(ceil(0.5 * sorted.size())) - 1], "maximo": sorted[sorted.size() - 1],
		"minimo": sorted[0], "soma": total}

func ms(stats: Dictionary, field: String) -> String:
	return "%7.3f" % float((stats.get(field, 0.0)))

## A primeira chamada do processo de cada entrada (o tranco) e a releitura da pasta. Um efeito por disparo, fora da medida.
func cold() -> Dictionary:
	var out := {"como_se_mede": "um efeito por disparo, antes de qualquer outro da rodada, cronometro em volta da chamada; a ordem e: feito a mao, composto (primeira consulta: le a pasta), composto depois de a tabela esquecer (rele a pasta, ja com o codigo compilado), composto com a pasta ja lida. leitura_da_pasta_estimada_ms = releitura - ja_lida",
		"unidade": "ms"}
	var hand: Dictionary = await shot("a_mao", "", false, false, 1)
	if bool(hand["ok"]):
		out["primeira_play_ms"] = hand["por_chamada_ms"][0]
	else:
		problem("primeira WeaponStrikeVfx.Play: %s" % str(hand.get("erro", "?")))
	if not enabled:
		out["composto"] = "nao medido: a chave esta desligada neste processo"
		return out
	var before: Dictionary = helper.Table()
	out["leituras_antes"] = before["leituras"]
	out["montados_antes"] = before["montados"]
	var first: Dictionary = await shot("composto", "", false, false, 1)
	if not bool(first["ok"]):
		problem("primeira consulta composta: %s" % str(first.get("erro", "?")))
		return out
	out["primeira_consulta_ms"] = first["por_chamada_ms"][0]
	out["leituras_depois_da_primeira"] = (helper.Table() as Dictionary)["leituras"]
	out["primeira_consulta_foi_a_primeira_do_processo"] = int(before["leituras"]) == 0 and int(before["montados"]) == 0
	helper.ForgetTable()
	var again: Dictionary = await shot("composto", "", false, false, 1)
	var warm: Dictionary = await shot("composto", "", false, false, 1)
	if bool(again["ok"]) and bool(warm["ok"]):
		out["releitura_ms"] = again["por_chamada_ms"][0]
		out["ja_lida_ms"] = warm["por_chamada_ms"][0]
		out["leitura_da_pasta_estimada_ms"] = float(again["por_chamada_ms"][0]) - float(warm["por_chamada_ms"][0])
	else:
		problem("releitura da pasta: %s" % str(again.get("erro", warm.get("erro", "?"))))
	var after: Dictionary = helper.Table()
	out["leituras_no_fim"] = after["leituras"]
	out["avisos_da_tabela"] = after["avisos"]
	return out

func _run() -> void:
	var plain: Array = []
	for a in OS.get_cmdline_user_args():
		var text := str(a)
		if text.begins_with("--"):
			continue # a propria chave (--habilidade-composta) vem junto nos argumentos do usuario
		if text.contains("="):
			var pair := text.split("=", true, 1)
			match pair[0]:
				"repeticoes": repetitions = maxi(1, int(pair[1]))
				"janela_s": window_s = maxf(0.05, float(pair[1]))
				"copias": copies = maxi(1, int(pair[1]))
				"raio_m": radius_m = float(pair[1])
				"niveis":
					levels = []
					for part in pair[1].split(","):
						levels.append(clampi(int(part), 0, LEVEL_NAMES.size() - 1))
				_: printerr("aviso: opcao desconhecida ignorada: ", text)
			continue
		plain.append(text)
	if plain.size() < 1:
		printerr("uso: -- <pasta de saida> [repeticoes=30] [janela_s=0.40] [copias=10] [raio_m=2.0] [niveis=0,2]")
		done = true
		quit(1)
		return
	out_dir = str(plain[0]).replace("\\", "/").trim_suffix("/")
	DirAccess.make_dir_recursive_absolute(out_dir)
	result = {"formato": FORMAT, "versao": VERSION, "classe": "medida sem referencia (nao ha orcamento de quadro no projeto: nada aqui aprova ou reprova)",
		"mediu_tudo": false, "niveis": [],
		"parametros": {"habilidade": SKILL, "copias_por_disparo": copies, "raio_dos_alvos_m": radius_m, "janela_s": window_s, "repeticoes_por_condicao": repetitions,
			"espera_antes_do_disparo_s": QUIET_S, "espera_depois_de_sumir_s": SETTLE_S},
		"alvos": "%d pontos no chao, num circulo de %.1f m em volta do heroi (um a cada %.0f graus, a partir de para onde ele olha), e nao monstros: as duas entradas do efeito recebem so o ponto, e monstros de prova somariam desenho, animacao e cerebro iguais as tres condicoes" % [copies, radius_m, 360.0 / copies],
		"o_que_nao_diz": [
			"uma maquina so, numa rodada so",
			"dez efeitos em volta de um heroi, nao dez jogadores: sem dez herois animados, sem dez rastros de arma, sem numeros de dano, sem som, sem rede",
			"a janela da copia de teste, sem sincronia vertical e sem limite de quadros: serve para comparar os tres lados, nao e o tempo de quadro que o jogador ve",
			"os dez nascem no mesmo quadro (o pior caso de criacao)",
			"so a Estocada (902) com a composicao de prova, so os niveis de graficos pedidos",
			"nao ha limite: nenhum numero e bom ou ruim sozinho",
		],
		"como_se_mede": {
			"intervalo_ms": "ms entre o sinal process_frame de um quadro e o do seguinte (cronometro do ajudante): o quadro inteiro, com o que o laco do motor faz fora do processo e do desenho",
			"processo_ms": "ms do sinal process_frame ao sinal frame_pre_draw do mesmo quadro: o processo de todos os nos; no quadro 0 inclui a criacao dos efeitos (se o sinal ainda nao tinha chegado ao ajudante quando o roteiro disparou, o comeco do quadro 0 e a entrada do disparo: marca_do_quadro_0 no aquecimento diz qual foi)",
			"desenho_ms": "ms do sinal frame_pre_draw ao frame_post_draw: o desenho do quadro na CPU, com a entrega da imagem",
			"render_cpu_do_motor_ms e render_gpu_do_motor_ms": "o que o RenderingServer informa para o viewport da janela (viewport_get_measured_render_time_cpu/gpu), lido a cada quadro; refere-se a um quadro ja medido, alguns quadros atras",
			"mediana, p95, maximo": "posto mais proximo: ordena as amostras e toma a da posicao teto(q x n); todas as janelas da condicao juntas (um quadro = uma amostra)",
			"quadro_do_disparo": "o quadro 0 de cada janela (o que cria os efeitos): uma amostra por janela",
			"nos_pico_sobre_antes": "o maior OBJECT_NODE_COUNT da janela menos o lido antes de tocar o clipe; uma amostra por janela",
			"recursos_pico_sobre_antes": "o mesmo com OBJECT_RESOURCE_COUNT",
			"chamadas_de_desenho_pico": "o maior RENDER_TOTAL_DRAW_CALLS_IN_FRAME da janela (numero absoluto da cena inteira; compare com a base)",
			"sobra": "contadores lidos depois de tudo sumir e do clipe acabar, menos os de antes do disparo: nos (esperado 0), recursos (materiais e malhas que o jogo guarda em cache ficam: a primeira repeticao pode deixar recursos, as seguintes dizem se cresce)",
			"cronometro": "Stopwatch em volta de cada chamada de WeaponStrikeVfx.Play ou SkillEffectTable.TryPlay; virar o modelo para o alvo fica fora",
			"censo": "do disparo de aquecimento, lido dos nos no quadro do disparo: raizes, nos debaixo delas, luzes, emissores, malhas",
			"condicoes_intercaladas": "em cada repeticao as condicoes rodam uma depois da outra, e a que comeca gira a cada repeticao",
		}}
	if not FileAccess.file_exists(HELPER):
		problem("falta %s na copia (copie Tools/Efeitos/AjudanteCustoHabilidade.cs e compile)" % HELPER)
		finish()
		return
	var helper_script: Variant = load(HELPER)
	helper = helper_script.new() if helper_script != null else null
	if helper == null or not helper.has_method("RigCost"):
		helper = null
		problem("o ajudante de teste nao carregou (a copia foi compilada com ele?)")
		finish()
		return
	root.add_child(helper)
	enabled = bool(helper.Enabled())
	result["chave_ligada"] = enabled

	helper.Setup()
	game = load("res://Scenes/Game.tscn").instantiate()
	root.add_child(game)
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)  # nao rouba o foco de quem esta usando o computador
	game.set_process_input(false)
	game.set_process_unhandled_input(false)
	root.gui_disable_input = true
	await wait_s(8.0)
	player = game.get_node("Player")
	camera = game.get_node("Camera3D")
	var window_size := DisplayServer.window_get_size()
	result["maquina"] = {"adaptador_de_video": RenderingServer.get_video_adapter_name(), "fabricante_do_adaptador": RenderingServer.get_video_adapter_vendor(),
		"api_de_video": RenderingServer.get_video_adapter_api_version(), "metodo_de_desenho": str(ProjectSettings.get_setting("rendering/renderer/rendering_method", "?")),
		"processador": OS.get_processor_name(), "nucleos": OS.get_processor_count(), "sistema": OS.get_name(),
		"janela_px": [window_size.x, window_size.y], "tela_hz": DisplayServer.screen_get_refresh_rate(), "motor": str(Engine.get_version_info().get("string", "?"))}

	# um trecho de campo livre: ao lado de um monstro fora da cidade, e todos os monstros em volta adormecidos
	var side := across()
	var field := Vector3.INF
	for m in helper.Monsters(game):
		if not m["alive"] or m["dormant"]:
			continue
		var at: Vector3 = m["at"]
		put(Vector3(at.x - side.x * 8.0, 0.1, at.z - side.z * 8.0))
		await wait_s(0.15)
		if not helper.InTown(game):
			field = Vector3(at.x - side.x * 8.0, 0.1, at.z - side.z * 8.0)
			break
	if field == Vector3.INF:
		problem("nao achei um trecho de campo fora da cidade")
		finish()
		return
	var slept := 0
	for m in helper.Monsters(game):
		if m["alive"] and (m["at"] as Vector3).distance_to(field) < 45.0:
			helper.Sleep(game, int(m["id"]))
			slept += 1
	result["cena"] = {"mapa": "Lorencia, desconectado, fora da cidade", "monstros_adormecidos_em_volta": slept, "arma": SWORD}
	put(field)
	var hands: Dictionary = helper.Hands(game, SWORD)
	if not bool(hands.get("ok", false)):
		problem("nao pus a espada %d na mao direita: %s" % [SWORD, str(hands.get("erro", "?"))])
		finish()
		return
	await wait_s(4.0)

	var kinds: Array = ["base", "a_mao"]
	if enabled:
		kinds.append("composto")
	else:
		problem("a condicao composta NAO rodou: a chave MU_HABILIDADE_COMPOSTA esta desligada neste processo (ela e lida uma vez, no nascimento; rode de novo com MU_HABILIDADE_COMPOSTA=1 no ambiente)")
	result["condicoes"] = kinds

	var first_level := true
	for level in levels:
		var level_name := str(LEVEL_NAMES[int(level)])
		var applied: Dictionary = helper.SetGraphics(game, int(level))
		if not bool(applied.get("ok", false)):
			problem("graficos %s: %s" % [level_name, str(applied.get("erro", "?"))])
			continue
		await wait_s(2.5)
		var level_out := {"nivel": level_name, "graficos": applied, "aquecimento": {}, "condicoes": {}, "repeticoes": {}}
		(result["niveis"] as Array).append(level_out)
		print("graficos %s (sincronia vertical %s, limite de quadros %s)" % [level_name, str(applied["agora"]["sincronia_vertical_da_janela"]), str(applied["agora"]["limite_de_quadros_do_motor"])])
		if first_level:
			first_level = false
			result["primeira_chamada_e_pasta"] = await cold()
			result["primeira_chamada_e_pasta"]["nivel"] = level_name
			result["partes_do_disparo_composto"] = helper.RigCost(game, SKILL, repetitions, radius_m)
			if not bool(result["partes_do_disparo_composto"].get("ok", false)):
				problem("partes do disparo composto: %s" % str(result["partes_do_disparo_composto"].get("erro", "?")))
			if done:
				return
		# aquecimento (fora da medida) e censo
		for kind in kinds:
			var warm: Dictionary = await shot(str(kind), "", false, true, copies)
			(level_out["aquecimento"] as Dictionary)[kind] = warm
			if not bool(warm["ok"]):
				problem("%s, %s, aquecimento: %s" % [level_name, str(kind), str(warm.get("erro", "?"))])
			if done:
				return
		# as repeticoes, com as condicoes intercaladas e a ordem girando
		var leftovers := {}
		var failed := {}
		for kind in kinds:
			leftovers[kind] = {"nos": [], "recursos": [], "nos_orfaos": [], "vfx_vivos": []}
			failed[kind] = 0
			(level_out["repeticoes"] as Dictionary)[kind] = []
		for rep in repetitions:
			for j in kinds.size():
				var kind := str(kinds[(rep + j) % kinds.size()])
				var one: Dictionary = await shot(kind, "%s/%s" % [level_name, kind], true, false, copies)
				if done:
					return
				if not bool(one["ok"]):
					failed[kind] = int(failed[kind]) + 1
					if int(failed[kind]) == 1:
						problem("%s, %s, repeticao %d: %s" % [level_name, kind, rep + 1, str(one.get("erro", "?"))])
				if one.has("sobra"):
					for what in ["nos", "recursos", "nos_orfaos", "vfx_vivos"]:
						(leftovers[kind][what] as Array).append(int(one["sobra"][what]))
					((level_out["repeticoes"] as Dictionary)[kind] as Array).append({"quadros": one["janela"]["quadros"], "intervalo_ms": one["janela"]["intervalo_ms"],
						"processo_ms": one["janela"]["processo_ms"], "quadro_do_disparo": one["janela"]["quadro_do_disparo"], "juntas_ms": one["juntas_ms"],
						"nos_pico_sobre_antes": one["janela"]["nos_pico_sobre_antes"], "recursos_pico_sobre_antes": one["janela"]["recursos_pico_sobre_antes"],
						"sobra": one["sobra"], "sumiu_no_prazo": one["sumiu_no_prazo"], "coletas_de_lixo_gen0": one["janela"]["coletas_de_lixo_gen0"]})
			if rep % 10 == 9:
				print("   %s: %d de %d repeticoes" % [level_name, rep + 1, repetitions])
		for kind in kinds:
			var pooled: Dictionary = helper.Pooled("%s/%s" % [level_name, kind])
			if not bool(pooled.get("ok", false)):
				problem("%s, %s: %s" % [level_name, str(kind), str(pooled.get("erro", "?"))])
				continue
			pooled["repeticoes_com_problema"] = failed[kind]
			pooled["sobra_por_repeticao"] = {"nos": series(leftovers[kind]["nos"]), "recursos": series(leftovers[kind]["recursos"]),
				"nos_orfaos": series(leftovers[kind]["nos_orfaos"]), "vfx_vivos": series(leftovers[kind]["vfx_vivos"])}
			pooled["censo_do_aquecimento"] = (level_out["aquecimento"] as Dictionary).get(kind, {}).get("censo", {})
			pooled["unidades"] = "tempos em ms; contadores em unidades; sobra = soma e mediana das diferencas (depois - antes) de cada repeticao"
			(level_out["condicoes"] as Dictionary)[kind] = pooled
		# a tabela curta
		print("")
		print("== graficos %s: %d efeitos por disparo, janela de %.2f s, %d repeticoes (tempos em ms; sem sincronia vertical) ==" % [level_name, copies, window_s, repetitions])
		print("condicao   | intervalo med    p95     max | processo med    p95     max | desenho med | disparo: processo med     max | nos pico | luzes | chamadas pico | recursos pico | sobra de nos | cada chamada media     max")
		for kind in kinds:
			var p: Dictionary = (level_out["condicoes"] as Dictionary).get(kind, {})
			if p.is_empty():
				continue
			var census: Dictionary = p["censo_do_aquecimento"]
			print("%-10s | %s %s %s | %s %s %s | %s | %s %s | %8d | %5d | %13d | %13d | %12d | %s %s" % [str(kind),
				ms(p["intervalo_ms"], "mediana"), ms(p["intervalo_ms"], "p95"), ms(p["intervalo_ms"], "maximo"),
				ms(p["processo_ms"], "mediana"), ms(p["processo_ms"], "p95"), ms(p["processo_ms"], "maximo"),
				ms(p["desenho_ms"], "mediana"),
				ms(p["quadro_do_disparo"]["processo_ms"], "mediana"), ms(p["quadro_do_disparo"]["processo_ms"], "maximo"),
				int(p["nos_pico_sobre_antes"]["mediana"]), int(census.get("luzes", 0)), int(p["chamadas_de_desenho_pico"]["mediana"]),
				int(p["recursos_pico_sobre_antes"]["mediana"]), int(p["sobra_por_repeticao"]["nos"].get("soma", 0)),
				ms(p["cronometro_cada_chamada_ms"], "media"), ms(p["cronometro_cada_chamada_ms"], "maximo")])
		print("")

	var cold_out: Dictionary = result.get("primeira_chamada_e_pasta", {})
	if not cold_out.is_empty():
		print("primeira chamada do processo (ms): WeaponStrikeVfx.Play %s; TryPlay %s (com a leitura da pasta); releitura %s; pasta ja lida %s" % [
			str(cold_out.get("primeira_play_ms", "-")), str(cold_out.get("primeira_consulta_ms", "-")), str(cold_out.get("releitura_ms", "-")), str(cold_out.get("ja_lida_ms", "-"))])
	result["tabela_no_fim"] = helper.Table()
	finish()
