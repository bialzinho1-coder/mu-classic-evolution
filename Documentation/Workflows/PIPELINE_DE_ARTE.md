# Padrão de criação de arte — do conceito ao jogo

> **Estado: regra do projeto** desde 2026-12-05 ([DEC-143](../Decisions/DEC-143_padrao_de_criacao_de_arte.md), aprovada na alternativa A: o Diretor gera as imagens no ChatGPT). Primeiro uso: o piloto de Lorencia.

O Diretor dá a direção e aprova o visual. A arte de conceito sai do ChatGPT, na conta dele. O modelo 3D sai do Tripo, na conta dele. O Game Director prepara os pedidos, opera o Tripo, o Blender e o Godot, e mostra o resultado dentro do jogo.

## 1. As sete etapas

| # | Etapa | Quem faz | O que sai | Trava |
|---|---|---|---|---|
| 1 | **Pedido de arte** | Game Director | Um texto por peça, pronto para colar no ChatGPT, com medidas, materiais e o que a planta ou a mecânica exigem | — |
| 2 | **Arte de conceito** | Diretor, no ChatGPT | Uma imagem da peça. O Diretor pede ajustes ao ChatGPT até gostar | — |
| 3 | **Aprovação do conceito** | Diretor | A imagem aprovada, gravada na pasta da peça | **Sem imagem aprovada não há modelo** |
| 4 | **Modelo 3D** | Game Director, no Tripo | Modelo com textura, em GLB | Créditos dentro do teto autorizado; aviso antes de cada lote |
| 5 | **Ajuste** | Game Director, no Blender | Medida exata, origem no chão, limpeza, materiais dentro do orçamento, colisão simples | Confere contra as medidas do pedido |
| 6 | **Integração** | Game Director, no Godot | A peça numa cena de teste, com foto pela câmera do jogo ao lado do herói | Triângulos e chamadas de desenho dentro da meta |
| 7 | **Aprovação no jogo** | Diretor | "Aprovado" ou o que mudar | **Só peça aprovada entra no cenário ou no personagem do jogo** |

São duas aprovações do Diretor por peça: a imagem (etapa 3) e a peça no jogo (etapa 7). A primeira decide o visual; a segunda decide se o modelo fez jus à imagem.

## 2. Regras

**Arte própria.** O desenho segue o MU original (a loja é aquela loja, o monstro é aquele monstro); o estilo é nosso.

- No ChatGPT, só texto. **Nenhuma captura de tela, arquivo ou modelo do jogo** entra como referência.
- Os pedidos não citam o nome de nenhum jogo, empresa ou artista.
- No Tripo entra só a imagem aprovada, feita na etapa 2.

**A imagem decide a aparência; a planta decide a medida.** Gerador de imagem não respeita metro nem tile. Largura, altura, vão de porta e encaixe vêm do pedido e são acertados no Blender. Se a imagem e a planta brigarem, vale a planta, e o Diretor é avisado.

**Uma peça por imagem.** Objeto inteiro, sozinho, fundo liso, vista de três quartos de cima, luz neutra. É o que o Tripo lê melhor e é o ângulo em que o jogador vai ver.

**Uma direção só.** Toda arte de uma frente usa o mesmo bloco de estilo. O ideal é um Projeto no ChatGPT por frente (Lorencia, personagens, monstros), com o bloco de estilo nas instruções, para as peças combinarem entre si.

**Peça modular também é feita à mão.** Muralha, parapeito e ponte precisam emendar sem degrau. Enquanto o piloto não provar que o Tripo acerta isso, a peça modular é modelada no Blender seguindo a imagem aprovada, e também gerada no Tripo, para comparar.

**Custo.** O ChatGPT usa o plano do Diretor, sem custo a mais. O Tripo gasta créditos da conta dele: antes de cada lote o Game Director diz quantas peças e a estimativa, e para se uma peça passar do dobro. O conector do Tripo não mostra o saldo; a conta é feita pelo que cada operação custa na tabela oficial.

## 3. Onde ficam os arquivos

| O quê | Onde |
|---|---|
| Pedidos de arte | Documento da frente. Lorencia: [`../Lorencia/LORENCIA_CONCEPT_BRIEFS.md`](../Lorencia/LORENCIA_CONCEPT_BRIEFS.md) |
| Imagens aprovadas | `Documentation/<frente>/conceitos/<nome_da_peça>/conceito_01.png` (a segunda versão aprovada é `conceito_02.png`) |
| Modelo ajustado | Cenário: `Client/Assets/Environment/<mapa>/Props/`. Personagens: como define a skill `personagem-3d` |
| Fotos da peça no jogo | `Documentation/<frente>/conceitos/<nome_da_peça>/no_jogo_01.jpg` |

Como a imagem chega: o Diretor grava o arquivo na pasta da peça, no computador. Do celular, uma pasta do Google Drive também serve (a ler pelo conector; ainda não testado).

### Ferramentas das etapas 5 e 6 (cenário)

| Passo | Comando |
|---|---|
| Medir ou ajustar um modelo | `powershell -File Tools\Lorencia\ajustar_prop.ps1 <entrada.glb> <saida.glb> --largura M [--fundo M] [--altura M] [--giro GRAUS] [--alinhar] [--cortar-oeste F] [--textura PX]` (com `--so-medir`, só mede). **Antes de escolher o giro, ver a peça de cima** (`preview_lorencia.gd ... x,y,nome,14,topo`) ao lado da imagem de conceito: a loja da Pasi entrou um quarto de volta errada por falta disso. **A largura de uma ponte se mede pelo piso entre os parapeitos**, não pela caixa da peça |
| Regravar as texturas para o Godot | Feito pelo próprio `ajustar_prop.ps1` no fim (`Tools/Lorencia/regravar_texturas_glb.py`) |
| Fogo que veio pintado e parado no modelo (tochas) | `python Tools/Lorencia/tirar_fogo_glb.py <peça.glb>`, **depois** do ajuste: tira a chama pintada e grava os pontos em `<peça>.efeitos.json` (decisão #148) |
| Efeito animado de uma peça (fogo, água) | Arquivo `<peça>.efeitos.json` ao lado do GLB: `fogo` (lista de pontos `[x, y, z]`), `agua` (`nivel`, `meio`, `lado`) e `queda` (`de`, `para`, `largura`), em metros, no espaço da peça. A cena de teste lê e anima (`Client/Tools/lorencia_piloto.gd`) |
| Peça que se repete pelo mapa (árvores) | `--altura M` sozinho dá escala igual nos três eixos; os lugares saem de `python Tools/Lorencia/extrair_arvores.py` |
| Copa de árvore (o gerador faz folha grande e chapada) | Depois do ajuste: `python Tools/Lorencia/folhagem_glb.py <entrada.glb> <saida.glb> --tipo larga\|pinheiro --folhas <imagem.png> --corte M` troca a copa por placas de folhas e mantém o tronco. Opções (#152): `--tronco M` estica o tronco para a copa começar mais alto; `--afinar F` afina tronco e raiz; `--tufos N` e `--copa largura,altura` deixam a copa da folha larga mais rala e menor. As imagens saem de `python Tools/Lorencia/compor_folhas.py <pasta>`, a partir das folhas CC0 de `Tools/Lorencia/folhas_cc0/` (decisões #150 e #151). Usado hoje: folha larga `--corte 2.2 --tronco 5.0 --afinar 0.85 --tufos 45 --copa 0.6,0.7`; pinheiro `--corte 1.5 --tronco 2.8 --afinar 0.6`. No pinheiro a ferramenta guarda só a raiz do modelo e faz o tronco inteiro, fechado, com casca desenhada por ela: o tronco gerado é uma casca aberta e não aguenta ser esticado (#153) |
| O Diretor ver as peças na prática, antes de entrarem no jogo | Dois cliques em `VER_LORENCIA_NOVA.bat`, na raiz do projeto (decisão #146) |
| O Diretor ver a Lorencia nova dentro do jogo | Dois cliques em `JOGAR_LORENCIA_NOVA.bat`, na raiz do projeto: é o `Jogar.bat` com a chave de cenário ligada (decisão #157). O `Jogar.bat` continua abrindo o cenário atual |
| Olhar uma peça sozinha, antes de montar | `godot --path Client --resolution 1600x900 --script res://Tools/ver_peca.gd -- <pasta> <peça.glb> ...`: folha com quatro vistas (de sudeste como no jogo, de noroeste, de cima, de frente) e um boneco de 1,75 m; grava `peca_<nome>.jpg` (decisão #159) |
| Peça nova com a pedra em outro tom que as antigas | `python Tools/Lorencia/afinar_cor_glb.py <peça.glb> --alvo R,G,B [--forca 0.6]` (ou `--so-medir`): puxa a cor média da textura para o alvo; a pedra das peças do piloto mede perto de 90,78,61. Uma vez por peça (decisão #159) |
| Anel da muralha (trechos, cantos, portões e as quatro pontes) | `python Tools/Lorencia/gerar_muralha.py`: lê a grade e mede os quatro modelos (quanto a torre e o canto afinam acima do pé, a espessura do corpo da muralha, o contorno do pé das torres) e grava `Client/Assets/Environment/Lorencia/muralha.json`: peças, bases de pedra das torres (`sapatas`) e onde o piso é o da ponte (`sem_chao`). O `piloto.json` aponta para ele em `muralha` e deixa de desenhar os volumes cinza com `sem_desenho_tipos`. A colisão continua sendo a da grade, também nas pontes (decisões #159 e #161). Depois de rodar: `conferir_prop.py` e fotos com `preview_lorencia.gd` nos quatro portões |
| Medir e fotografar dentro do jogo | `godot --path Client --resolution 1600x900 --script res://Tools/medir_jogo_lorencia.gd -- <pasta> <rótulo> <x,y,nome> ... [anda:ax,ay,bx,by,nome] [nasce:sx,sy,bx,by,nome] [--lorencia-nova]`: abre a cena do jogo em modo offline, mede quadros por segundo e o que é desenhado em cada ponto, e com `anda:` clica no chão como o jogador e diz onde o herói parou. Compilar o cliente antes (`dotnet build Client\MUClassicEvolution.Client.csproj`). **Clique que cai em cima do HUD não anda:** conferir o `na_tela` da saída (#157) |
| Montar a cena de teste e fotografar | `Client/Assets/Environment/Lorencia/piloto.json` diz onde cada peça fica; `godot --path Client --script res://Tools/preview_lorencia.gd -- piloto <pasta> <x,y,nome[,zoom]>`. Com `piloto_colisao` no lugar de `piloto`, a colisão aparece em vermelho (#155) |
| Piso em que o herói anda dentro de uma peça (o chão do jogo é plano) | `python Tools/Lorencia/aplainar_piso_glb.py <entrada.glb> <saida.glb> --faixa X0,X1 --piso H [--ate M] [--teto M] [--medir Z0,Z1]`: mede o piso ao longo da peça e desce o que passa de `--piso`; telhado e topo não saem do lugar. Usado na ponte (`--faixa=-2.2,1.4 --piso 2.56`) e na loja (`--faixa=0.3,3.0 --piso 0.39 --ate 0.4 --teto 3.2 --medir=-2.0,3.0`) (#155) |
| Ponta de cerca ou mureta que para antes da parede em que devia encostar | `python Tools/Lorencia/esticar_glb.py <peça.glb> --x0 X --z0 Z --ate Z2 [--rampa M] [--conferir]`: estica só o trecho a leste de `x0` e ao sul de `z0` até a ponta chegar em `ate` (metros, no espaço da peça); o que está em `z0` não sai do lugar. Não cria malha. Grava o que fez no próprio arquivo e se recusa a esticar duas vezes. Depois: `gerar_colisao.py` se a peça mudou de lugar, e reimportar (decisão #162) |
| Planta de uma construção, para anexar ao pedido de arte | `python Tools/Lorencia/planta_da_peca.py`: lê a grade e grava `conceitos/<peça>/planta.png`, com o que é alto, o que é baixo (regra da câmera), o lugar do NPC e o lado de onde a câmera olha. Peça nova entra na tabela `PIECES` do arquivo (decisão #163) |
| Reduzir triângulos até o orçamento | `powershell -File Tools\Lorencia\reduzir_prop.ps1 <entrada.glb> <saida.glb> --triangulos N`, num Blender à parte. **Fotografar antes e depois, de perto:** peça fina (grade e portão de ferro) se desfaz antes do resto; a loja não aguentou 6 mil (#155) |
| Colisão de uma peça | `python Tools/Lorencia/gerar_colisao.py [pasta dos desenhos]`: tira dos volumes do bloqueio as caixas que cada peça de `piloto.json` substitui, grava `<peça>.colisao.json` ao lado do GLB e desenha onde o modelo e a grade não batem. Árvore: `colisao_raio` do tipo em `extrair_arvores.py`. Não editar o `.colisao.json` à mão (#155) |
| Conferir as peças antes de entrarem no jogo | `python Tools/Lorencia/conferir_prop.py` (triângulos, materiais, imagens, medidas, base, colisão; sai com erro se houver peça fora) e `godot --path Client --headless --script res://Tools/sonda_colisao_lorencia.gd` (pergunta à física se o herói cabe em pontos conhecidos) (#155) |

Cuidados aprendidos no primeiro lote: o Blender da loja do Windows só roda em segundo plano pelo lançador e não enxerga arquivos em AppData (os arquivos de trabalho ficam em `C:\tmp`); o modelo baixado do Tripo é dado de fora e fica numa pasta própria, fora do repositório, até ser ajustado.

## 4. Onde o padrão vale

| Frente | Situação |
|---|---|
| Cenário de Lorencia | Liberado. O piloto de quatro peças é o primeiro uso |
| Outros mapas | Quando a frente de mapas chegar a eles |
| Personagens, sets, armas, monstros, animações | **Continuam esperando a jogabilidade** (regra "mecânicas antes do visual"). Quando forem liberados, seguem este padrão, somado às regras de corpo, rig e pose da skill `personagem-3d` |

## 5. O que este padrão não resolve

- **Não deixa o jogo mais leve.** O que mantém o jogo rodando bem são os orçamentos de triângulos, texturas e chamadas de desenho das etapas 4 a 6. O ganho deste padrão é de direção e de velocidade de aprovação.
- **Duas IAs em sequência perdem detalhe.** O Tripo inventa o lado que a imagem não mostra e simplifica o que é fino. Por isso existe a etapa 7.
- **O ChatGPT não repete o mesmo objeto igual.** Uma segunda imagem "da mesma loja" sai parecida, não idêntica. A imagem aprovada é uma só, e é ela que vai para o Tripo.

## 6. Termos de uso conferidos

| Serviço | O que os termos dizem | Conferido em |
|---|---|---|
| ChatGPT | O que é gerado é do usuário, na medida da lei; pode não ser único (outra pessoa pode receber algo parecido); **é proibido extrair resultado de forma automática ou programada** | Termos de uso para fora da Europa, em vigor desde 1º de janeiro de 2026, lidos em 2026-12-05 |
| Tripo, com assinatura | O modelo é do assinante, com uso comercial; continua sendo depois de cancelar; não é usado para treinar | Termos atualizados em 13 de novembro de 2026, lidos em 2026-12-05 |

Os termos do ChatGPT não falam em "uso comercial" com essas palavras; o uso decorre de o resultado ser do usuário. Isto é leitura do Game Director, não parecer jurídico.
