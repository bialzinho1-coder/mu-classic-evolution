# Arte de terceiros usada no projeto

> Registro de tudo o que veio de fora e está no jogo. Criado na decisão #165 (2026-12-06). Quem usa arte de terceiros anota a linha aqui **antes** de a peça entrar no jogo.

## A regra

O Diretor disse, em 2026-12-06 (decisão #165): "Sempre que quiser baixar artes de outros lugares e utilizar pode baixar vai facilitar a contrução do cenário se tiver na regra de uso não tiver nenhuma restrição de uso".

As condições abaixo são a **leitura do Game Director**, ainda não confirmada pelo Diretor:

1. Só arte **CC0 ou domínio público**, sem nenhuma restrição de uso, de fonte estabelecida (Poly Haven, ambientCG, Kenney).
2. A licença é lida na **página do arquivo** (e na página de licença da fonte) antes de baixar. Não basta a fama do site.
3. O arquivo baixado fica em **quarentena** em `Research/CC0/<fonte>/<nome>/`, fora do controle de versão (`.gitignore`), com um `ORIGEM.txt`: fonte, endereço da página, autor, licença, data, o que foi mantido. Só o que o agente 3D integra sai da quarentena, e só entra no projeto depois de ter uma linha na tabela abaixo.
4. **CC-BY** (atribuição), qualquer outra condição, ou licença que a página não deixe clara: pede o "sim" do Diretor.
5. **Arte extraída de jogo continua proibida** (regra do projeto, `CLAUDE.md`): nada do jogo da Webzen, de MuMain nem de `Research/Mu-LinuxMUClassicEvolution`.
6. Modelo inteiro de terceiros ainda não foi liberado nesta rodada: o que entrou são **texturas** (material de superfície). Peça de terceiros em malha pede a palavra do Diretor.

Relação com regras anteriores: a decisão #150 liberou só imagens de folha CC0 para a copa das árvores (linhas na tabela abaixo, "anteriores"). `CLAUDE.md` ainda descreve essa como a única exceção; a mensagem do Diretor da #165 foi lida como a decisão nova que amplia a regra, e o arquivo precisa ser atualizado pelo Game Director.

## O que está em uso

| Material | Endereço | Autor | Licença | Baixado em | O que foi usado | Onde está no projeto |
|---|---|---|---|---|---|---|
| `dark_wooden_planks` (tábuas escuras) | https://polyhaven.com/a/dark_wooden_planks | Amal Kumar (Poly Haven) | CC0, lida na página do arquivo; licença da fonte em https://polyhaven.com/license (sem atribuição obrigatória) | 2026-12-06 | Cor, normal (padrão OpenGL) e rugosidade em 1K, reduzidas de 1.024 para 512 px, com a cor acertada para a da madeira do caixote do galpão do ferreiro | Material `lor_kit_madeira`: `Client/Assets/Environment/Lorencia/Kit/texturas/lor_kit_madeira_{cor,normal,orm}`, feito por `Tools/Lorencia/gerar_texturas_kit.py`; usado pela alvenaria dos lugares (`Props/lor_*_alvenaria.glb`) e pela bigorna do ferreiro (`Props/lor_bigorna.glb`, rodada #167). Original em `Research/CC0/polyhaven/dark_wooden_planks` |
| `Metal046B` (metal) | https://ambientcg.com/view?id=Metal046B | não informado na página (ambientCG) | CC0 1.0 Universal, lida em https://docs.ambientcg.com/license/ (sem condições, sem atribuição obrigatória); a página do arquivo traz a frase "todos os assets em CC0" e o link da licença | 2026-12-06 | Cor, normal (OpenGL), rugosidade e metalness em 1K, reduzidas de 1.024 para 256 px e escurecidas para o ferro do portão da loja da Pasi | Material `lor_kit_ferro`: `Kit/texturas/lor_kit_ferro_{cor,normal,orm}`, feito por `gerar_texturas_kit.py`; usado pela alvenaria dos lugares e pela bigorna do ferreiro (`Props/lor_bigorna.glb`, rodada #167). Original em `Research/CC0/ambientcg/Metal046B` |

Anteriores à #165, de outra decisão: as imagens de folha e de raminho CC0 da copa das árvores (decisão #150), em `Tools/Lorencia/folhas_cc0/`, com a origem anotada junto da peça.

## Ferramentas de terceiros (código, não arte)

| Nome | Endereço | Licença | Versão | Uso |
|---|---|---|---|---|
| three.js | https://threejs.org (código em https://github.com/mrdoob/three.js) | MIT | 0.170.0 | **Só as páginas de ferramenta**: o visualizador de Lorencia (`Tools/Visualizador/pagina/index.html`, decisão #166) e a Bancada de Animação (`Tools/Bancada/pagina/`, 2026-12-09; usa também `GLTFLoader` e `OrbitControls` do mesmo pacote). As páginas carregam o three.js da rede (jsDelivr); nenhum arquivo dele entra no repositório nem no jogo. O cliente do jogo continua em Godot |

## Baixado e não usado

Em `Research/CC0/` (quarentena, não entram no projeto): `medieval_blocks_03`, `rustic_stone_wall`, `monastery_stone_floor`, `grey_stone_path`, `roof_slates_03`, `red_slate_roof_tiles_01`, `dark_planks` e `grey_plaster_03` (todas Poly Haven, CC0, lidas na página; 1K). Se algum entrar, vira linha da tabela acima. A lista de candidatos do batedor, com riscos (são fotografia, não pintura: ao lado das peças estilizadas parecem foto), está em [`Reports/2026-12-06_batedor_cenario.md`](Reports/2026-12-06_batedor_cenario.md).

Em `Research/GitHub/` (quarentena de código, decisão #180, baixados em 2026-12-08 com o "sim" do Diretor e **não executados**): `Mwni__blender-animation-retargeting` (https://github.com/Mwni/blender-animation-retargeting, commit `424f08b`, versão 2.4.0, GPL-3.0-or-later: complemento do Blender para adaptar animação pronta ao nosso esqueleto; é ferramenta, não entra no jogo) e `npm__gltf` (arquivos `.tgz` do npm: `gltf-validator` 2.0.0-dev.3.10, Apache-2.0, e `@gltf-transform/core`, `extensions`, `functions` e `cli` 4.5.1, MIT: conferência do `.glb` que o `gerar.py` grava). Cada pasta tem um `ORIGEM.txt` com endereço, versão, licença e somas. Se algum passar a ser usado, vira linha da tabela de ferramentas acima. As animações da Quaternius ficaram fora dessa leva por causa da licença (ver abaixo).

Em `Research/SoEstudo/` (decisão #181, **só para estudo: não entra no jogo nem no repositório**): `quaternius/ual1` e `quaternius/ual2`, as bibliotecas Universal Animation Library 1 e 2 da Quaternius, edição grátis, baixadas em 2026-12-08 de https://quaternius.itch.io/universal-animation-library e https://quaternius.itch.io/universal-animation-library-2 com o "sim" do Diretor. O `License.txt` dentro dos zips e as páginas dos pacotes dizem CC0 1.0; a página de licença do autor (https://quaternius.com/license.html) traz desde 28/08/2026 a Quaternius Asset License v1.0, que proíbe redistribuir os arquivos como arquivos e diz valer para o que for obtido a partir dela. As duas informações não batem e isso não foi resolvido; enquanto não for, vale a mais restrita. O `ORIGEM.txt` da pasta traz endereço, tamanho, sha256 e essa ressalva.

## O que não é arte de terceiros

- **OpenMU** (licença MIT, em `Research/OpenMU`) é **referência de leitura de código e de dados** (por exemplo `Terrain1.att`). Nada dele é arte e nada dele entra no jogo como arquivo.
- Os recortes da pintura das peças que o projeto já pagou (Tripo) e as texturas desenhadas por `gerar_texturas_kit.py` (a telha) são arte própria; a origem de cada uma está em `Kit/texturas/kit.json`.
- **Rodada #167:** as texturas do terreno (`Terreno/lor_chao_*`, `lor_mato_*`, `lor_agua_*`) são desenhadas por `Tools/Lorencia/gerar_texturas_chao.py` só com numpy e PIL: o gerador não abre imagem nenhuma. Os NPCs `trainer.glb`, `marlon.glb` e `chaos_guard.glb` foram gerados no Tripo Studio pela conta do Diretor a partir de texto escrito pelo projeto (sem imagem de entrada e sem nome de marca no texto): saída de serviço pago, uso do projeto. As duas fotos do MU Online que o Diretor mandou para os baús do Guardião serviram só de referência visual; nada foi gerado a partir delas.
