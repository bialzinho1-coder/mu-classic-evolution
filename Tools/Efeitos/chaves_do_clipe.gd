extends SceneTree
# Diagnóstico (só leitura): lista as chaves de um clipe como o Godot o IMPORTOU, para comparar com as chaves do .glb.
# Nasceu na Entrega 4 da bancada: a comparação bancada × Godot acusou diferença na espada direita do AttackDual.
#
# Uso (sem tela; não desenha nada):
#   um clipe:   godot --headless --path <projeto> --script <este arquivo> -- <clipe> <saida.json> [res://modelo.glb]
#   todos:      godot --headless --path <projeto> --script <este arquivo> -- "*" <pasta de saida> [res://modelo.glb]
#               (grava <pasta>/<clipe>.json para cada clipe e <pasta>/_lista.json com os nomes)
# Saída por clipe: {formato: "godot-chaves-do-clipe", versao: 1, ok, modelo, clipe, duracao_s, passo_s, versao_godot,
#   trilhas: [{caminho, tipo (1 posição, 2 rotação, 3 escala), interpolacao, comprimida, chaves, tempos_s,
#              valores (posição/escala [x,y,z]; rotação [x,y,z,w]; uma por chave)}]}
# No erro: {ok: false, erro} e código de saída 1.

const MODELO_PADRAO := "res://Assets/Models/hero_knight.glb"


func _init() -> void:
	var a := OS.get_cmdline_user_args()
	if a.size() < 2:
		printerr("uso: -- <clipe | \"*\"> <saida.json | pasta> [res://modelo.glb]")
		quit(1)
		return
	var modelo: String = a[2] if a.size() > 2 else MODELO_PADRAO
	var saida: String = a[1]
	var todos: bool = a[0] == "*"
	var erro_em: String = saida.path_join("_lista.json") if todos else saida
	var cena = load(modelo)
	if cena == null or not (cena is PackedScene):
		_fim(erro_em, {"ok": false, "erro": "não consegui carregar a cena importada de %s" % modelo}, 1)
		return
	var raiz: Node = cena.instantiate()
	var tocador := _tocador(raiz)
	if tocador == null:
		raiz.free()
		_fim(erro_em, {"ok": false, "erro": "a cena não tem AnimationPlayer"}, 1)
		return
	var nomes := Array(tocador.get_animation_list())
	if todos:
		DirAccess.make_dir_recursive_absolute(saida)
		var gravados := []
		for nome in nomes:
			if _grava(saida.path_join("%s.json" % nome), _clipe(tocador, nome, modelo)):
				gravados.append(nome)
		raiz.free()
		_fim(erro_em, {
			"formato": "godot-chaves-lista", "versao": 1, "ok": gravados.size() == nomes.size(),
			"modelo": modelo, "versao_godot": Engine.get_version_info().string, "clipes": gravados,
		}, 0 if gravados.size() == nomes.size() else 1)
		return
	if not tocador.has_animation(a[0]):
		raiz.free()
		_fim(saida, {"ok": false, "erro": "clipe %s não existe; há: %s" % [a[0], ", ".join(nomes)]}, 1)
		return
	var dados := _clipe(tocador, a[0], modelo)
	raiz.free()
	_fim(saida, dados, 0)


func _clipe(tocador: AnimationPlayer, nome: String, modelo: String) -> Dictionary:
	var clipe := tocador.get_animation(nome)
	var trilhas := []
	for i in clipe.get_track_count():
		var tempos := []
		var valores := []
		for k in clipe.track_get_key_count(i):
			tempos.append(clipe.track_get_key_time(i, k))
			valores.append(_lista(clipe.track_get_key_value(i, k)))
		trilhas.append({
			"caminho": str(clipe.track_get_path(i)),
			"tipo": clipe.track_get_type(i),
			"interpolacao": clipe.track_get_interpolation_type(i),
			"comprimida": clipe.track_is_compressed(i),
			"chaves": tempos.size(),
			"tempos_s": tempos,
			"valores": valores,
		})
	return {
		"formato": "godot-chaves-do-clipe", "versao": 1, "ok": true,
		"modelo": modelo, "clipe": nome, "duracao_s": clipe.length, "passo_s": clipe.step,
		"versao_godot": Engine.get_version_info().string, "trilhas": trilhas,
	}


func _lista(v) -> Variant:
	if v is Quaternion:
		return [v.x, v.y, v.z, v.w]
	if v is Vector3:
		return [v.x, v.y, v.z]
	if v is float or v is int:
		return v
	return null


func _tocador(no: Node) -> AnimationPlayer:
	if no is AnimationPlayer:
		return no
	for filho in no.get_children():
		var achado := _tocador(filho)
		if achado != null:
			return achado
	return null


func _grava(caminho: String, dados: Dictionary) -> bool:
	var arquivo := FileAccess.open(caminho, FileAccess.WRITE)
	if arquivo == null:
		printerr("não consegui gravar %s" % caminho)
		return false
	arquivo.store_string(JSON.stringify(dados, " ", false, true))
	arquivo.close()
	return true


func _fim(saida: String, dados: Dictionary, codigo: int) -> void:
	if not _grava(saida, dados):
		quit(1)
		return
	print("FIM: %s (ok: %s)" % [saida, dados.get("ok", false)])
	quit(codigo)
