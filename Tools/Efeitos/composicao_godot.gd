extends SceneTree
## VFX, 2026-12-10 (Entrega 4 da Bancada de Animacao): mede e fotografa NO GODOT uma composicao de efeitos da bancada
## (rastro de espada + rajada de particulas no acerto), para a bancada comparar em numeros com o que ela calculou.
## Contrato dos arquivos: Tools/Bancada/LEIA.md, secao "Contrato bancada x Godot".
## Nao abre a cena do jogo nem liga no servidor: uma cena so com o heroi (mesmo modelo, giro e escala do jogo), as armas
## pelo HeroGearView, a camera do pedido e o alvo de treino. Quem monta e mede e o ajudante de teste
## Tools/Efeitos/AjudanteComposicao.cs, que so e copiado para Client/Scripts na copia de teste (e compilado la); os
## efeitos sao desenhados pelas classes de Client/Scripts/Effects/Composicao. Sem mistura de clipes; a velocidade do
## golpe e a do pedido (campo opcional "velocidade_do_golpe"; sem ele, 1x).
## Desde a F2-E2 o medido traz, em cada quadro, "claroes" (a luz de cada clarao da composicao: disparo, ponto, aceso,
## energia calculada e o que o OmniLight3D tem de fato), e o "nos_de_efeito_no_fim" conta tambem os claroes e as luzes.
## Desde a F2-E3 o medido traz tambem, em cada quadro de composicao com peca ligada, "pecas" (o que o NO de cada peca
## tem: visivel, origem e colunas do GlobalTransform, opacidade, revelar, tint, ponta e malha_da_arma), e o
## "nos_de_efeito_no_fim" conta os nos de peca, inclusive as copias da arma.
## Uso (sempre com timeout, a partir da copia de teste, nunca no jogo aberto):
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- <pedido.json> [<catalogo_pecas.json>]
## <catalogo_pecas.json> = Tools/Bancada/perfis/catalogo_pecas.json. So e preciso quando uma peca da composicao deixa
## parametro da malha ou material para o padrao do catalogo: o jogo nao le esse arquivo, e sem ele essa peca sai com
## "erro" no medido (e um aviso). O pedido nao muda.
## O pedido (formato "bancada-pedido-godot", versao 1) sai de: node Tools/Bancada/cli.mjs godot-pedido --composicao <nome>
## Saida, na pasta "saida" do pedido: godot_q<k>.png (um por quadro), folha_godot.png (os quadros lado a lado, com
## rotulo) e medido.json (formato "godot-medido", versao 1). Erro: medido.json = { ok: false, erro } e codigo de saida 1.
## Nunca fica aberto: passa do tempo-limite, grava o erro e sai.
##
## SEGUNDO USO, sem pedido e sem montar o heroi (F2-E1 e F2-E2, o formato 1.2 da composicao):
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- --formato-1.2 <esperado.json> <pasta de saida>
## <esperado.json> = Tools/Efeitos/TesteComposicao/esperado.json (o grupo "cor_viva" dele). Confere, dentro do Godot:
##   - a cor viva: o WeaponTrail.Vivid do jogo contra cada cor do grupo, ate 1e-6 por canal;
##   - o arquivo 1.2 contra o 1.1: cada composicao exportada do jogo e a versao 1.2 dela (versao_menor 2, habilidade,
##     saturar e miolo nos rastros e um clarao a mais), lidas pela tabela do jogo, dao os mesmos rastros, os mesmos
##     avisos e nenhuma "composicao invalida"; e as formas reservadas do clarao sao lidas sem erro, com aviso;
##   - o clarao com os graficos no Baixo (sem luz) e no Alto (com luz), e depois do fim nenhum no nem luz sobrando.
## Saida: uma linha por conferencia terminando em "ok" ou "FALHA", e <pasta de saida>/formato_1_2.json (formato
## "godot-formato-1-2", versao 1), com as pastas composicoes_1_1 e composicoes_1_2 ao lado. Codigo de saida 0 = tudo ok.
##
## TERCEIRO USO, sem pedido (F2-E3, o formato 1.3 da composicao: o bloco "peca"). COM JANELA, nunca --headless (tira fotos):
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- --formato-1.3 <catalogo_pecas.json> <pasta de saida>
## Confere, dentro do Godot:
##   - o catalogo: os nomes e os parametros sao os do adaptador, e cada nome monta a mesma malha da fabrica do Vfx que o
##     catalogo aponta (a caixa e os triangulos de cada uma ficam anotados);
##   - o arquivo 1.3 contra o do jogo: cada composicao exportada do jogo e a versao 1.3 dela (versao_menor 3, a ancora
##     "heroi", um anel do catalogo e a copia da arma), lidas pela tabela do jogo, dao os mesmos rastros, com as pecas
##     anotadas de fora e sem aviso de versao mais nova (o leitor conhece ate a versao_menor 4; com 5 o aviso sai); e
##     com a peca escrita de um jeito errado o rastro do clipe continua la;
##   - material_parametros (formato 1.4, F2-E5): borda, miolo e ponta lidos de volta do arquivo; o que nao vale para o
##     material (com "proprio"; miolo na sombra) sai com aviso e a peca fica; mal escrito, a peca e recusada sem erro;
##     e no no os tres chegam ao material (lidos de volta do MaterialOverride), nos tres materiais;
##   - a peca no no (brilho, brilho_frente, sombra): transformacao, fade, reveal e tint lidos de volta batem com a conta;
##   - a copia da arma: a mesma Mesh da arma da mao, no lugar, no quadro e no tamanho da conta;
##   - a Transparency na copia da arma: quatro fotos (sem a copia, opacidade 1, 0,5 e 0) e quanto da copia sobra em cada;
##   - depois do fim nenhum no de efeito sobrando.
## Saida: uma linha por conferencia terminando em "ok" ou "FALHA", <pasta de saida>/formato_1_3.json (formato
## "godot-formato-1-3", versao 1), as fotos formato_1_3_<nome>.png e as pastas composicoes_do_jogo, composicoes_1_3 e
## composicoes_1_3_peca_mal_escrita ao lado (e composicoes_versao_menor_mais_nova). Codigo de saida 0 = tudo ok. Nada disso e efeito de habilidade: sao valores
## de teste, que nunca sao gravados no jogo nem na bancada.
##
## QUARTO USO (F2-E4, a Estocada feita a mao como prova de ferramenta). COM JANELA, nunca --headless (tira fotos):
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- --a-mao <pedido.json> <catalogo_pecas.json>
## O MESMO pedido do primeiro uso (o da composicao de prova, com todos os quadros do clipe). Em vez de desenhar a
## composicao, monta o heroi do pedido com os graficos no Alto e chama o efeito REAL do jogo,
## WeaponStrikeVfx.Play(pai, pes, frente, alvo, WeaponStrikeVfx.Lunge, view: null), com os pes na origem dos eixos da
## composicao, a frente em +X e o alvo a 2,0 m. O relogio do no fica parado (ProcessMode = Disabled) e, em cada quadro
## do pedido, o Tick da raiz e chamado com t_real = (s - acerto) / velocidade do golpe; antes do acerto e depois da
## vida do efeito a raiz fica escondida (no jogo o no nao existe) e as pecas saem com visivel: false.
## Os filhos da raiz sao mapeados pela ordem de AddChild (0 lanca, 1 pulso, 2 sulco escuro, 3 sulco de luz, 4 marca,
## 5 halo, 6 luz, 7 faiscas; o filho "Xray" de cada um e o id com _xray) e o tipo, a malha e o material de cada
## posicao sao conferidos: se nao baterem, o medido sai com ok: false, erro: "mapeamento" e o que foi achado em cada
## posicao, e nada e medido. No fim o relogio e religado, o efeito se apaga sozinho e os nos que sobraram sao contados.
## Saida, na pasta "saida" do pedido: medido_a_mao.json (formato "godot-medido-a-mao", versao 1), a_mao_q<k>.png (um
## por quadro) e folha_a_mao.png (os quadros com rotulo, na mesma grade da folha_godot.png). Uma linha por conferencia
## terminando em "ok" ou "FALHA"; codigo de saida 0 = tudo ok. Nao le a posicao das particulas em voo nem o rastro (o
## rastro nasce no Game): a lista esta em "nao_lido", na raiz do medido. O catalogo so serve para anotar a caixa da
## malha que o lado composto usa em cada peca ("malhas_da_composicao").

const HELPER := "res://Scripts/AjudanteComposicao.cs"
const REQUEST_FORMAT := "bancada-pedido-godot"
const REPORT_FORMAT := "godot-medido"
const FORMAT_12_FLAG := "--formato-1.2"
const FORMAT_12_REPORT := "godot-formato-1-2"
const FORMAT_13_FLAG := "--formato-1.3"
const FORMAT_13_REPORT := "godot-formato-1-3"
const BY_HAND_FLAG := "--a-mao"
const BY_HAND_REPORT := "godot-medido-a-mao"
const BY_HAND_MARGIN_S := 0.6  # espera alem da vida do efeito, para ele se apagar sozinho antes da contagem
const VERSION := 1
const TIME_LIMIT_S := 150.0
const SHEET_COLUMNS := 3

var out_dir := ""
var report_name := "medido.json"
var report_format := REPORT_FORMAT
var helper: Node
var started := 0
var done := false

func _initialize() -> void:
	started = Time.get_ticks_msec()
	_run.call_deferred()

## o relogio do roteiro: chamado pelo motor a cada quadro
func _process(_delta: float) -> bool:
	if not done and Time.get_ticks_msec() - started > TIME_LIMIT_S * 1000.0:
		fail("tempo-limite de %d s do roteiro" % int(TIME_LIMIT_S))
	return false

func write(path: String, text: String) -> bool:
	var f := FileAccess.open(path, FileAccess.WRITE)
	if f == null:
		printerr("ERRO: nao consegui gravar ", path)
		return false
	f.store_string(text)
	f.close()
	return true

func fail(message: String) -> void:
	if done:
		return
	done = true
	printerr("ERRO: ", message)
	if out_dir != "":
		write("%s/%s" % [out_dir, report_name], JSON.stringify({"formato": report_format, "versao": VERSION, "ok": false, "erro": message}, " ", false))
	quit(1)

## a resposta do ajudante deu certo? (sem resposta = o C# falhou: o erro esta na saida do Godot)
func good(result: Variant, step: String) -> bool:
	if typeof(result) == TYPE_DICTIONARY and result.get("ok", false):
		return true
	var why := "sem resposta do ajudante (erro no C#: veja a saida do Godot)"
	if typeof(result) == TYPE_DICTIONARY:
		why = str(result.get("erro", why))
	fail("%s: %s" % [step, why])
	return false

func frames(count: int) -> void:
	for f in count:
		await process_frame

func capture() -> Image:
	await process_frame
	await RenderingServer.frame_post_draw
	return root.get_texture().get_image()

## poe o ajudante de teste na arvore; falso = nao deu (o erro ja foi gravado)
func load_helper() -> bool:
	var missing := "falta o ajudante na copia de teste: copie Tools/Efeitos/AjudanteComposicao.cs para Client/Scripts e compile la"
	if not FileAccess.file_exists(HELPER):
		fail(missing)
		return false
	var helper_script: Variant = load(HELPER)
	if helper_script == null:
		fail(missing)
		return false
	helper = helper_script.new()
	if helper == null or not helper.has_method("Prepare") or not helper.has_method("Format12") or not helper.has_method("Format13") or not helper.has_method("AMao"):
		fail("o ajudante nao esta compilado na copia de teste, ou e o de antes da F2-E4 (copie o de hoje e rode dotnet build na pasta Client da copia)")
		return false
	root.add_child(helper)
	return true

## o segundo uso: o formato 1.2 da composicao, sem pedido e sem heroi
func run_format_12(args: PackedStringArray) -> void:
	if args.size() < 3:
		printerr("uso: -- %s <esperado.json do teste de conta> <pasta de saida>" % FORMAT_12_FLAG)
		done = true
		quit(1)
		return
	report_name = "formato_1_2.json"
	report_format = FORMAT_12_REPORT
	out_dir = str(args[2]).replace("\\", "/").trim_suffix("/")
	DirAccess.make_dir_recursive_absolute(out_dir)
	if not FileAccess.file_exists(args[1]):
		fail("nao achei o esperado.json: %s" % args[1])
		return
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)  # nao rouba o foco de quem esta jogando
	if not load_helper():
		return
	await frames(2)
	if not good(helper.Format12(args[1], out_dir), "formato 1.2"):
		return
	await frames(3)  # os nos que sairam da cena somem de vez
	var close: Variant = helper.Format12Close()
	if not good(close, "formato 1.2, fim"):
		return
	if not write("%s/%s" % [out_dir, report_name], str(close["texto"])):
		fail("nao gravei o %s" % report_name)
		return
	for line in close["linhas"]:
		print(line)
	var all_ok: bool = close.get("tudo_ok", false)
	print("formato 1.2: ", "tudo ok" if all_ok else "HA FALHA")
	print("FIM: ", out_dir, "/", report_name)
	done = true
	quit(0 if all_ok else 1)

## o terceiro uso: o formato 1.3 da composicao (a peca), sem pedido; monta o heroi e tira fotos
func run_format_13(args: PackedStringArray) -> void:
	if args.size() < 3:
		printerr("uso: -- %s <catalogo_pecas.json da bancada> <pasta de saida>" % FORMAT_13_FLAG)
		done = true
		quit(1)
		return
	report_name = "formato_1_3.json"
	report_format = FORMAT_13_REPORT
	out_dir = str(args[2]).replace("\\", "/").trim_suffix("/")
	DirAccess.make_dir_recursive_absolute(out_dir)
	if not FileAccess.file_exists(args[1]):
		fail("nao achei o catalogo_pecas.json: %s" % args[1])
		return
	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)  # nao rouba o foco de quem esta jogando
	if not load_helper():
		return
	await frames(2)
	# 1. o catalogo, o leitor e a tabela do jogo; no fim a cena com o heroi e a arma
	if not good(helper.Format13(args[1], out_dir), "formato 1.3"):
		return
	await frames(8)  # a pose do heroi assenta
	# 2. a peca no no, o que nao pode aparecer e a copia da arma
	var fired: Variant = helper.Format13Fire()
	if not good(fired, "formato 1.3, pecas"):
		return
	# 3. as fotos da Transparency (sem tela o Godot nao da imagem: o ajudante registra a falta)
	for i in int(fired.get("fotos", 0)):
		var photo_name := str(helper.Format13Pose(i))
		await frames(2)
		var photo: Image = await capture()
		if photo != null and not photo.is_empty():
			if photo.save_png("%s/formato_1_3_%s.png" % [out_dir, photo_name]) != OK:
				printerr("ERRO: nao gravei a foto ", photo_name)
			helper.Format13Photo(i, photo)
	# 4. depois do fim a copia sai da cena sozinha
	helper.Format13Finish()
	await frames(3)
	var close: Variant = helper.Format13Close()
	if not good(close, "formato 1.3, fim"):
		return
	if not write("%s/%s" % [out_dir, report_name], str(close["texto"])):
		fail("nao gravei o %s" % report_name)
		return
	for line in close["linhas"]:
		print(line)
	var all_ok: bool = close.get("tudo_ok", false)
	print("formato 1.3: ", "tudo ok" if all_ok else "HA FALHA")
	print("FIM: ", out_dir, "/", report_name)
	done = true
	quit(0 if all_ok else 1)

## o quarto uso: o efeito feito a mao (a Estocada do WeaponStrikeVfx) medido no no, com o pedido da composicao de prova
func run_by_hand(args: PackedStringArray) -> void:
	if args.size() < 3:
		printerr("uso: -- %s <pedido.json> <catalogo_pecas.json da bancada>" % BY_HAND_FLAG)
		done = true
		quit(1)
		return
	var request: Variant = JSON.parse_string(FileAccess.get_file_as_string(args[1]))
	if typeof(request) != TYPE_DICTIONARY or typeof(request.get("saida")) != TYPE_STRING or request["saida"] == "":
		printerr("ERRO: nao li o pedido (ou ele nao diz a pasta de saida): ", args[1])
		done = true
		quit(1)
		return
	report_name = "medido_a_mao.json"
	report_format = BY_HAND_REPORT
	out_dir = str(request["saida"]).replace("\\", "/").trim_suffix("/")
	DirAccess.make_dir_recursive_absolute(out_dir)
	if str(request.get("formato", "")) != REQUEST_FORMAT or str(request.get("versao", "")).to_float() != float(VERSION):
		fail("pedido: esperava o formato \"%s\", versao %d" % [REQUEST_FORMAT, VERSION])
		return
	if not FileAccess.file_exists(args[2]):
		fail("nao achei o catalogo_pecas.json: %s" % args[2])
		return

	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)  # nao rouba o foco de quem esta jogando
	root.msaa_3d = Viewport.MSAA_4X
	if not load_helper():
		return
	if not good(helper.UseCatalog(args[2]), "catalogo de pecas"):
		return

	# 1. o pedido, a composicao e a cena (o heroi, as armas, a camera e o alvo), como no primeiro uso
	var prep: Variant = helper.Prepare(args[1])
	if not good(prep, "preparar"):
		return
	var wait_frames := int(prep["espera"])
	await frames(8)

	# 2. o efeito real do jogo, com o relogio do no parado, e o mapa no -> id conferido
	var start: Variant = helper.AMao()
	if typeof(start) == TYPE_DICTIONARY and not start.get("ok", false) and start.has("texto"):
		# o mapeamento nao bateu: grava o que foi achado em cada posicao e sai (nada e medido)
		write("%s/%s" % [out_dir, report_name], str(start["texto"]))
		for line in start.get("linhas", []):
			print(line)
		printerr("ERRO: ", start.get("erro", "mapeamento"), " (o que foi achado em cada posicao esta em ", out_dir, "/", report_name, ")")
		done = true
		quit(1)
		return
	if not good(start, "a mao"):
		return

	# 3. cada quadro: o clipe no instante, o Tick do efeito, a medida e a foto (a limpa; a da folha com o rotulo)
	var cells: Array[Image] = []
	var missing := 0
	var count: int = prep["quadros"].size()
	for i in count:
		helper.Seek(float(helper.FrameTime(i)))
		await frames(wait_frames)
		var info: Variant = helper.AMaoFrame(i)
		if not good(info, "a mao, quadro %d" % i):
			return
		var file_name := "a_mao_q%d.png" % int(info["k"])
		var photo: Image = await capture()
		if photo == null or photo.is_empty() or photo.save_png("%s/%s" % [out_dir, file_name]) != OK:
			missing += 1  # sem tela nao ha imagem: os numeros nao dependem dela
			continue
		helper.AMaoImage(i, file_name)
		helper.ShowLabel(str(info["rotulo"]))
		var labeled: Image = await capture()
		helper.ShowLabel("")
		if labeled != null and not labeled.is_empty():
			cells.append(small(labeled))
		print("quadro ", info["k"], " (", snappedf(float(info["s"]), 0.001), " s, t ", snappedf(float(info["t_real"]), 0.001), " s): ", file_name)
	save_sheet(cells, "folha_a_mao.png")

	# 4. o relogio volta: o efeito toca e se apaga sozinho; depois conta o que sobrou
	var life := float(helper.AMaoFinish())
	await create_timer(life + BY_HAND_MARGIN_S).timeout
	await frames(3)
	var close: Variant = helper.AMaoClose(missing)
	if not good(close, "a mao, fim"):
		return
	if not write("%s/%s" % [out_dir, report_name], str(close["texto"])):
		fail("nao gravei o %s" % report_name)
		return
	for line in close["linhas"]:
		print(line)
	var all_ok: bool = close.get("tudo_ok", false)
	print("a mao: ", "tudo ok" if all_ok else "HA FALHA")
	print("FIM: ", out_dir, "/", report_name)
	done = true
	quit(0 if all_ok else 1)

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() >= 1 and args[0] == FORMAT_12_FLAG:
		await run_format_12(args)
		return
	if args.size() >= 1 and args[0] == FORMAT_13_FLAG:
		await run_format_13(args)
		return
	if args.size() >= 1 and args[0] == BY_HAND_FLAG:
		await run_by_hand(args)
		return
	if args.size() < 1:
		printerr("uso: -- <pedido.json> [<catalogo_pecas.json>]   ou   -- %s <esperado.json> <pasta de saida>   ou   -- %s <catalogo_pecas.json> <pasta de saida>   ou   -- %s <pedido.json> <catalogo_pecas.json>" % [FORMAT_12_FLAG, FORMAT_13_FLAG, BY_HAND_FLAG])
		done = true
		quit(1)
		return
	var request: Variant = JSON.parse_string(FileAccess.get_file_as_string(args[0]))
	if typeof(request) != TYPE_DICTIONARY or typeof(request.get("saida")) != TYPE_STRING or request["saida"] == "":
		printerr("ERRO: nao li o pedido (ou ele nao diz a pasta de saida): ", args[0])
		done = true
		quit(1)
		return
	out_dir = str(request["saida"]).replace("\\", "/").trim_suffix("/")
	DirAccess.make_dir_recursive_absolute(out_dir)
	if str(request.get("formato", "")) != REQUEST_FORMAT or str(request.get("versao", "")).to_float() != float(VERSION):
		fail("pedido: esperava o formato \"%s\", versao %d" % [REQUEST_FORMAT, VERSION])
		return

	DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS, true)  # nao rouba o foco de quem esta jogando
	root.msaa_3d = Viewport.MSAA_4X
	if not load_helper():
		return

	# o catalogo de pecas da bancada, se veio: os padroes que a composicao nao escreve (o jogo nao le esse arquivo)
	if args.size() >= 2:
		if not good(helper.UseCatalog(args[1]), "catalogo de pecas"):
			return

	# 1. o pedido, a composicao e a cena
	var prep: Variant = helper.Prepare(args[0])
	if not good(prep, "preparar"):
		return
	var wait_frames := int(prep["espera"])
	await frames(8)

	# 2. a prova do salto: o mesmo instante duas vezes, com outro no meio (se o no da arma nao repetir, o ajudante
	#    passa a usar a pose do osso e registra isso no medido)
	for s in prep["prova"]:
		helper.Seek(float(s))
		await frames(wait_frames)
		helper.ProofStep()
	var proof: Variant = helper.ProofClose()
	if typeof(proof) != TYPE_DICTIONARY:
		fail("prova do salto: sem resposta do ajudante")
		return
	print("prova do salto: ", "repetiu" if proof.get("ok", false) else "NAO repetiu", " (caminho pelo osso: ", proof.get("pelo_osso", false), ")")

	# 3. as poses de todos os instantes que as contas pedem (quadros, amostras das fitas, disparos)
	for s in prep["instantes"]:
		helper.Seek(float(s))
		await frames(wait_frames)
		helper.Sample(float(s))
	if not good(helper.Assemble(), "montar os efeitos"):
		return

	# 4. cada quadro: medir, desenhar, fotografar (a foto limpa; a da folha com o rotulo)
	var cells: Array[Image] = []
	var count: int = prep["quadros"].size()
	for i in count:
		helper.Seek(float(helper.FrameTime(i)))
		await frames(wait_frames)
		var info: Variant = helper.Frame(i)
		if not good(info, "quadro %d" % i):
			return
		var file_name := "godot_q%d.png" % int(info["k"])
		var photo: Image = await capture()
		if photo == null or photo.save_png("%s/%s" % [out_dir, file_name]) != OK:
			fail("nao gravei a imagem %s" % file_name)
			return
		helper.SetImage(i, file_name)
		helper.ShowLabel(str(info["rotulo"]))
		var labeled: Image = await capture()
		helper.ShowLabel("")
		if labeled != null:
			cells.append(small(labeled))
		print("quadro ", info["k"], " (", snappedf(float(info["s"]), 0.001), " s): ", file_name, " ", photo.get_width(), "x", photo.get_height())
	save_sheet(cells, "folha_godot.png")

	# 5. depois do fim cada efeito sai da cena sozinho: conta o que sobrou
	helper.Finish()
	await frames(3)
	var left: Variant = helper.CountEffectNodes()
	var report: Variant = helper.Report()
	if typeof(report) != TYPE_STRING or report == "":
		fail("o ajudante nao devolveu o medido")
		return
	if not write("%s/medido.json" % out_dir, report):
		fail("nao gravei o medido.json")
		return
	print("nos de efeito no fim: ", left, " (fitas, rajadas, claroes, pecas e luzes a mais)")
	print("FIM: ", out_dir, "/medido.json")
	done = true
	quit(0)

## uma foto com rotulo reduzida a metade, ja na hora da foto: com todos os quadros do clipe (F2-E4), guardar as fotos
## inteiras ate a folha custava memoria a toa (a folha sai igual: a mesma conversao e a mesma reducao, foto a foto)
func small(cell: Image) -> Image:
	cell.convert(Image.FORMAT_RGB8)
	cell.resize(int(cell.get_width() / 2.0), int(cell.get_height() / 2.0), Image.INTERPOLATE_LANCZOS)
	return cell

## a folha de quadros: as fotos com rotulo (ja reduzidas a metade por small), lado a lado
func save_sheet(cells: Array[Image], file_name: String) -> void:
	if cells.is_empty():
		return
	var cw := cells[0].get_width()
	var ch := cells[0].get_height()
	var columns := mini(SHEET_COLUMNS, cells.size())
	var rows := int(ceil(float(cells.size()) / columns))
	var sheet := Image.create_empty(columns * cw, rows * ch, false, Image.FORMAT_RGB8)
	sheet.fill(Color(0.08, 0.08, 0.1))
	for i in cells.size():
		sheet.blit_rect(cells[i], Rect2i(0, 0, cw, ch), Vector2i((i % columns) * cw, int(i / float(columns)) * ch))
	if sheet.save_png("%s/%s" % [out_dir, file_name]) != OK:
		printerr("ERRO: nao gravei a folha de quadros ", file_name)
