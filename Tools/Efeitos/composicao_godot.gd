extends SceneTree
## VFX, 2026-12-10 (Entrega 4 da Bancada de Animacao): mede e fotografa NO GODOT uma composicao de efeitos da bancada
## (rastro de espada + rajada de particulas no acerto), para a bancada comparar em numeros com o que ela calculou.
## Contrato dos arquivos: Tools/Bancada/LEIA.md, secao "Contrato bancada x Godot".
## Nao abre a cena do jogo nem liga no servidor: uma cena so com o heroi (mesmo modelo, giro e escala do jogo), as armas
## pelo HeroGearView, a camera do pedido e o alvo de treino. Quem monta e mede e o ajudante de teste
## Tools/Efeitos/AjudanteComposicao.cs, que so e copiado para Client/Scripts na copia de teste (e compilado la); os
## efeitos sao desenhados pelas classes de Client/Scripts/Effects/Composicao. Tudo a 1x, sem mistura de clipes.
## Uso (sempre com timeout, a partir da copia de teste, nunca no jogo aberto):
##   godot --path Client --resolution 1600x900 --script <este arquivo> -- <pedido.json>
## O pedido (formato "bancada-pedido-godot", versao 1) sai de: node Tools/Bancada/cli.mjs godot-pedido --composicao <nome>
## Saida, na pasta "saida" do pedido: godot_q<k>.png (um por quadro), folha_godot.png (os quadros lado a lado, com
## rotulo) e medido.json (formato "godot-medido", versao 1). Erro: medido.json = { ok: false, erro } e codigo de saida 1.
## Nunca fica aberto: passa do tempo-limite, grava o erro e sai.

const HELPER := "res://Scripts/AjudanteComposicao.cs"
const REQUEST_FORMAT := "bancada-pedido-godot"
const REPORT_FORMAT := "godot-medido"
const VERSION := 1
const TIME_LIMIT_S := 150.0
const SHEET_COLUMNS := 3

var out_dir := ""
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
		write("%s/medido.json" % out_dir, JSON.stringify({"formato": REPORT_FORMAT, "versao": VERSION, "ok": false, "erro": message}, " ", false))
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

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() < 1:
		printerr("uso: -- <pedido.json>")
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
	var missing := "falta o ajudante na copia de teste: copie Tools/Efeitos/AjudanteComposicao.cs para Client/Scripts e compile la"
	if not FileAccess.file_exists(HELPER):
		fail(missing)
		return
	var helper_script: Variant = load(HELPER)
	if helper_script == null:
		fail(missing)
		return
	helper = helper_script.new()
	if helper == null or not helper.has_method("Prepare"):
		fail("o ajudante nao esta compilado na copia de teste (dotnet build na pasta Client da copia)")
		return
	root.add_child(helper)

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
			cells.append(labeled)
		print("quadro ", info["k"], " (", snappedf(float(info["s"]), 0.001), " s): ", file_name, " ", photo.get_width(), "x", photo.get_height())
	save_sheet(cells)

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
	print("nos de efeito no fim: ", left)
	print("FIM: ", out_dir, "/medido.json")
	done = true
	quit(0)

## a folha de quadros: as fotos com rotulo, reduzidas a metade, lado a lado
func save_sheet(cells: Array[Image]) -> void:
	if cells.is_empty():
		return
	var cw := int(cells[0].get_width() / 2.0)
	var ch := int(cells[0].get_height() / 2.0)
	var columns := mini(SHEET_COLUMNS, cells.size())
	var rows := int(ceil(float(cells.size()) / columns))
	var sheet := Image.create_empty(columns * cw, rows * ch, false, Image.FORMAT_RGB8)
	sheet.fill(Color(0.08, 0.08, 0.1))
	for i in cells.size():
		var cell: Image = cells[i]
		cell.convert(Image.FORMAT_RGB8)
		cell.resize(cw, ch, Image.INTERPOLATE_LANCZOS)
		sheet.blit_rect(cell, Rect2i(0, 0, cw, ch), Vector2i((i % columns) * cw, int(i / float(columns)) * ch))
	if sheet.save_png("%s/folha_godot.png" % out_dir) != OK:
		printerr("ERRO: nao gravei a folha de quadros")
