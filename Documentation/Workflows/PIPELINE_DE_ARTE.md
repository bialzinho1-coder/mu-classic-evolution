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

**Cenário se monta com objetos separados (decisão #164).** Uma construção não é um modelo só, com parede, piso e objetos juntos: cada objeto (baú, bigorna, carroça, cavalete) é um modelo próprio, sem piso e sem parede de fundo, posto no lugar pela grade (lista `objetos` de `piloto.json`: tile, giro, escala). Quando a imagem aprovada mostra o objeto dentro de um cenário, o cenário é recortado antes do Tripo e só o objeto é gerado. Quando o Diretor não disser de que lugar é a imagem, pergunta-se antes de gastar crédito. O modelo é criado pelo agente `character-3d-specialist`, uma geração por vez, e conferido pelo Game Director, ao lado da imagem, antes de ir ao Diretor. O primeiro jeito (a imagem inteira num modelo só) foi reprovado: deu parede em dobro com a muralha e objeto no lugar errado.

**Antes de gerar, reaproveitar (decisão #164).** O que os modelos já pagos têm se tira solto e se remonta (`separar_partes_glb.py`). Parede, piso, mureta e outras formas simples se fazem no Blender, com a pintura recortada das peças que já existem: não se gasta Tripo com isso. Onde a cidade já tem parede (a muralha), a peça entra sem a parede dela. Objeto solto não tem colisão própria: fica em tile que a grade bloqueia (DEC-156); o volume que ele cobre entra em `sem_desenho`.

**Objeto unitário, depois compor (decisão #165).** Palavra do Diretor: o objeto se cria sozinho e o arranjo se monta na cena, "pra depois aproveitar os objetos em outras partes do projeto". Um baú, um baú aberto, as moedas e a espada são quatro modelos (`Props/lor_bau_fechado.glb`, `lor_bau_aberto.glb`, `lor_moedas.glb`, `lor_espada_tesouro.glb`); "baús empilhados", "baú aberto com tesouro" e "mesa posta" são **arranjos** em `Client/Assets/Environment/Lorencia/arranjos.json` (cada parte: arquivo, posição, giro; o lugar chama `{"arranjo", "tile", "giro", "escala"}` e o mesmo arranjo se repete). O `lor_bau.glb` de #164 (o arranjo inteiro num modelo só) foi reprovado e retirado: não existe mais no projeto. Todo objeto novo segue este modelo.

**Alvenaria gerada da grade, kit de móveis e um arquivo por lugar (decisão #165).** Parede, mureta, balcão, pilar, pedestal, canteiro, piso, telhado e chaminé saem de `Tools/Lorencia/gerar_alvenaria.py`, que lê os retângulos de tiles do arquivo do lugar e grava um `.glb` por lugar; o gerador recusa o que passa 0,10 m de tile bloqueado e pinta com as texturas de azulejo de `Kit/texturas/` (`kit.json` diz a origem de cada uma). Móveis soltos (mesa, banco, prateleira, banca, barrilete, caixote, saco, braseiro, tocha, porta, cerca e as miudezas de mesa: caneca, prato, pão, garrafa, cesto, pote) vêm do kit `Kit/lor_kit_moveis.glb`: um arquivo, 31 nós, um atlas de 1.024 pontos, feito por `gerar_moveis.py`. Cada lugar tem o seu `lugares/<lugar>.json` (alvenaria e objetos), ligado em `piloto.json`; o arquivo de lugar não pode ter `sem_volumes` nem `sem_chao` (apagariam a colisão). O carregador junta por lugar os objetos de mesmo material numa malha só, para segurar as chamadas de desenho. Nenhuma parede foi ao Tripo.

**Tripo e arte de terceiros (decisão #165, leitura do Game Director das mensagens do Diretor; ele ainda não confirmou).** O Tripo está liberado para **objeto separado**: uma geração por vez, tentando antes o que já está pago, e dizendo no fim quantas foram e quanto custaram pela referência (cenário inteiro, parede e piso continuam fora). Arte de terceiros só se for CC0 ou domínio público, de fonte estabelecida, com a licença lida na página do arquivo; entra pela quarentena `Research/CC0/` e é registrada em [`../TERCEIROS.md`](../TERCEIROS.md); CC-BY ou qualquer condição pede o "sim"; arte extraída de jogo é proibida. **Ponto aberto:** o baú e a espada de #165 saíram do Tripo por texto, sem imagem aprovada, e a regra desta página diz que sem imagem aprovada não se gera modelo; o Diretor precisa dizer se a liberação do Tripo para objeto separado dispensa a imagem. **Resposta parcial (2026-12-09, decisão #195):** para o búfalo de carga e o mercador da vendinha ele dispensou ("Pode criar na mesma pegada dos outros modelos que já tinhas criado conseguir o mesmo conceito pode criar na tripo"); vale para essas peças, não como regra geral para heróis, sets e monstros.

**Quem faz o quê na rodada (decisão #165).** O batedor `github-scout` procura repositórios e arte CC0 e entrega o parecer, sem integrar; o agente 3D integra; o `project-critic` confere no fim, pelas palavras do Diretor, pelas imagens aprovadas e por estas regras, sem corrigir. Ver [`EQUIPE.md`](EQUIPE.md).

**Visualizador em three.js (decisão #166).** Para conferir o cenário sem abrir o jogo: `python Tools/Visualizador/montar.py` pede ao Godot que monte a cidade com o mesmo carregador do jogo (`Client/Tools/exportar_lorencia_glb.gd`), reduz as texturas para 512 px e grava a página e a cena em `Tools/Visualizador/saida/` (fora do controle de versão). A página tem botões por lugar, câmera do jogo ou livre, a grade bloqueada pintada no chão, bonecos de 1,75 m nos NPCs e um toque que diz o tile, a altura e o objeto mais perto. Use **depois de montar um lugar e antes de mostrar ao Diretor**: a grade pintada mostra de imediato o objeto fora de tile bloqueado. Limites: fogo, água e partículas não vão para a página; não é o jogo (sem herói andando nem colisão). three.js é só ferramenta de conferência, não motor do jogo ([`../TERCEIROS.md`](../TERCEIROS.md)).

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
| Objeto do modelo que cai em tile livre, ou lugar bloqueado em que o modelo não tem nada | `python Tools/Lorencia/mover_partes_glb.py <peça.glb> --listar x0,z0,x1,z1` mostra as partes soltas dentro da caixa; `--op "x0,z0,x1,z1:dx,dz[:giro[:copia]]"` muda de lugar (ou copia) as que ficam inteiras dentro dela, em metros, no espaço da peça. Não cria desenho. Uma vez por peça, **depois** de reduzir os triângulos e **antes** de `tirar_fogo_glb.py`. Conferir o resultado no desenho de `gerar_colisao.py`. Com objetos soltos em `piloto.json` quase não é mais preciso: muda-se o tile do objeto (decisão #164) |
| Sombra pintada que ficou no piso depois de mudar um objeto de lugar | `python Tools/Lorencia/limpar_piso_glb.py <peça.glb> --caixa x0,z0,x1,z1 --de dx,dz [--borda M]`: o piso dentro da caixa recebe a pintura de um pedaço limpo do mesmo piso, `dx,dz` adiante. Só a imagem de cor muda (decisão #164) |
| Tirar um objeto solto de um modelo que já existe, sem crédito | `python Tools/Lorencia/separar_partes_glb.py <peça.glb> <objeto.glb> --caixa x0,z0,x1,z1[,y0,y1] [--caixa ...] [--menos ...] [--textura PX]`: grava só as partes soltas que ficam inteiras dentro da caixa (metros, no espaço da peça), com o objeto centrado, a base no chão e a pintura recortada numa imagem própria. As caixas se acham com `mover_partes_glb.py --listar`. A pintura sai com a nitidez que tinha na peça: objeto que precisa ficar nítido se gera sozinho (decisão #164) |
| Tirar de uma peça a parede que repete a muralha (ou outra parte que sobra) | O mesmo comando com `--no-lugar --caixa` da peça inteira e um `--menos` por parte a tirar: o resto fica onde estava, com a imagem inteira. Foi assim que `lor_galpao_ferreiro` saiu do modelo da ferraria (decisão #164) |
| Pôr um objeto solto na cena | Uma linha em `objetos` de `piloto.json`: `{"nome", "arquivo", "tile": [x, y], "giro", "escala"}`, em tile bloqueado pela grade; se o objeto cobre um volume inteiro do bloqueio, o id do volume entra em `sem_desenho`. O tipo do arquivo entra em `conferir_prop.py` como `objeto` (decisão #164) |
| Gerar a alvenaria de um lugar | `python Tools/Lorencia/gerar_alvenaria.py Client/Assets/Environment/Lorencia/lugares/<lugar>.json` (ou `gerar_alvenaria.ps1`): lê os retângulos de tiles do arquivo do lugar e grava `Props/lor_<lugar>_alvenaria.glb`, uma peça só, sem colisão própria; recusa o que passa 0,10 m de tile bloqueado. Roda o Blender em segundo plano. Sem crédito (decisão #165) |
| Fazer as texturas de azulejo | `python Tools/Lorencia/gerar_texturas_kit.py` grava `Kit/texturas/` e `kit.json` a partir de recortes das peças pagas (`projetar_textura_glb.py` fotografa uma face da peça, de frente) e das duas texturas CC0 de `Research/CC0/` (madeira e ferro; ver [`../TERCEIROS.md`](../TERCEIROS.md)). Sem crédito (decisão #165) |
| Fazer o kit de móveis | `powershell -File Tools\Lorencia\gerar_moveis.ps1` roda `gerar_moveis.py` em quatro etapas (recortes, atlas, malha no Blender, fechar o atlas dentro do GLB) e grava `Kit/lor_kit_moveis.glb` + `.json`: 31 nós, um atlas de 1.024 pontos. Os 22 recortes das peças pagas ficam em `Tools/Lorencia/moveis_recortes/`. Sem crédito (decisão #165) |
| Montar um arranjo | Uma parte por linha em `arranjos.json` (arquivo, `pos`, `rot`); o lugar usa `{"arranjo", "tile", "giro", "escala"}` na lista `objetos` do `lugares/<lugar>.json`. Móvel do kit: nome do nó em `lor_kit_moveis.json` (decisão #165) |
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
