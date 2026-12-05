# Lorencia — pipeline de produção 3D e integração (Fase F, parte técnica)

> **Estado: em uso desde a aprovação da planta** (2026-12-05). Nenhum modelo foi gerado e nenhum crédito foi gasto. Faz parte da decisão [DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md). O roteiro com as etapas e as aprovações está em [`LORENCIA_PRODUCTION_ROADMAP.md`](LORENCIA_PRODUCTION_ROADMAP.md); a lista de assets, em [`LORENCIA_ASSET_CATALOG.md`](LORENCIA_ASSET_CATALOG.md).

## 1. O Tripo: o que foi verificado em 2026-12-05

| Pergunta do Diretor | Resposta | Como foi verificado |
|---|---|---|
| Está disponível? | Sim | Páginas oficiais abertas: [preços](https://www.tripo3d.ai/pricing) e [desenvolvimento de jogos](https://www.tripo3d.ai/game-development) |
| Dá para usar pelo navegador? | Sim, pelo Tripo Studio, com o login do dono da conta | Página oficial. **Não entrei na conta pelo navegador** |
| Tem integração com o Claude? | Sim. O conector "Tripo Studio" está ligado nesta sessão à sua conta pessoal | Fiz **uma** chamada de leitura (lista de modelos). Nenhuma geração |
| Tem API? | Sim, de dois tipos: o conector (usa os créditos da conta do Studio) e a API de plataforma, com chave própria e cobrança separada | Página de preços ("créditos compartilhados entre Studio e MCP"); a API de plataforma não foi usada |
| Formatos de exportação | GLB (nativo), FBX, OBJ e USDZ | Descrição das ferramentas do conector; a página oficial cita FBX e GLB |
| Compatibilidade | GLB entra no Blender e no Godot 4. A página lista ponte direta para Blender e Godot nos planos pagos | Página oficial. **Confirmado no piloto (decisão #144):** o GLB nativo vem com compressão meshopt e o Blender 5.3 lê. O JPEG que o Blender grava na exportação não abre no Godot 4.7; as texturas são regravadas por `Tools/Lorencia/regravar_texturas_glb.py` |
| Malha para jogo | "Smart Mesh": malha em quadrados ou triângulos com quantidade de polígonos ajustável | Página oficial. Não testado |

### Limites e uso comercial, por plano (página oficial de preços, 2026-12-05)

| | Free | Pro | Max |
|---|---|---|---|
| Preço | US$ 0 | US$ 20 por mês | US$ 90 por mês |
| Créditos por mês | 200 (cerca de 13 modelos) | 3.000 (cerca de 200 modelos) | 25.000 (cerca de 1.660 modelos) |
| Tarefas ao mesmo tempo | 1 | 10 | 100 |
| Modelos | **Públicos, uso não comercial** | Privados, uso comercial | Privados, uso comercial |
| Exportações | 15, só de um modelo antigo | Sem limite | Sem limite |
| Multi-vista para 3D, Smart Mesh completo | Não | Sim | Sim |

Créditos avulsos: US$ 10 por 1.000 créditos. Os preços estavam em promoção no dia da consulta e podem mudar.

**O que mudou depois da consulta:**

- **O plano da conta é Pro**, informado por você em 2026-12-05.
- **Os termos de uso foram lidos** (`tripo3d.ai/terms`, atualizados em 13 de novembro de 2026): o modelo gerado com assinatura paga é do assinante, com uso comercial, e continua sendo depois de cancelar; conteúdo pago não é usado para treinar modelos; os créditos mensais que sobram expiram no fim do mês. O resumo e as ressalvas estão na [DEC-142](../Decisions/DEC-142_lorencia_uso_do_tripo.md).
- **Os termos e a página de preços não dizem a mesma coisa sobre o plano gratuito.** A página de preços fala em uso não comercial; os termos dizem que o resultado gratuito é público e que qualquer pessoa pode usá-lo, inclusive comercialmente. Nos dois casos a conclusão para o projeto é a mesma: nada gerado sem assinatura entra no jogo.

**O que eu continuo sem saber e não presumo:**

- **Quantos créditos restam neste mês e quando a conta renova.** Nenhuma ferramenta do conector mostra isso.
- **O custo exato de cada geração.** A página dá uma média (15 créditos por modelo). O custo real muda com a qualidade, a textura, a malha de jogo e as repetições.

### De onde vem a imagem que alimenta o Tripo

Regra do projeto (arte própria): **nunca** uma captura de tela, um arquivo ou um modelo do MU.

Desde 2026-12-05 (decisão [DEC-143](../Decisions/DEC-143_padrao_de_criacao_de_arte.md)), a entrada do Tripo é a **imagem de conceito aprovada pelo Diretor**, feita no ChatGPT a partir dos [pedidos de arte](LORENCIA_CONCEPT_BRIEFS.md), só com texto. O padrão completo está em [`../Workflows/PIPELINE_DE_ARTE.md`](../Workflows/PIPELINE_DE_ARTE.md). Os prompts em inglês do catálogo ficam como reserva, para o caso de uma peça ser gerada direto de texto.

## 2. O fluxo de 12 etapas

É o fluxo que você definiu. A coluna "Trava" diz o que precisa acontecer para passar à etapa seguinte.

| # | Etapa | Quem faz | O que sai | Trava |
|---|---|---|---|---|
| 1 | Pesquisa e referências | Designer de MU | [`LORENCIA_REFERENCE_RESEARCH.md`](LORENCIA_REFERENCE_RESEARCH.md) | — |
| 2 | Projeto arquitetônico | Game Director | Plantas e [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md) | **Sua aprovação da planta** |
| 3 | Bloqueio espacial | Especialista de cenário | A cidade montada só com volumes simples, nas medidas da planta, dentro do jogo | Conferência de escala ao lado do herói |
| 4 | Aprovação visual | Você | Folha de estilo: uma imagem por tipo de asset | **Sua aprovação do estilo** |
| 5 | Geração dos modelos | Tripo, pelo conector ou por você | Modelo bruto de cada asset | **Seu "sim" para o gasto de créditos**, com a estimativa na frente |
| 6 | Refinamento no Blender | Especialista de cenário | Modelo limpo (lista da seção 3) | — |
| 7 | Otimização | Especialista de cenário | Polígonos e texturas dentro do orçamento, LOD, colisão simples | Ficha do asset preenchida |
| 8 | Exportação | Especialista de cenário | Um `.glb` por asset | Conferência automática (seção 4) |
| 9 | Integração com o Godot | Game Director, com o desenho do arquiteto | Cena do asset e posição no arquivo de planta | — |
| 10 | Testes dentro do jogo | QA | Medição e passeio pela cidade | Metas da seção 7 |
| 11 | Ajustes de escala e posição | Especialista de cenário | Correções | — |
| 12 | Aprovação final | Você | — | **Seu "sim"** |

As etapas 5 a 12 rodam primeiro para o **piloto de quatro assets**. Só depois da sua aprovação do piloto elas se repetem para o resto do catálogo, em lotes.

## 3. Refinamento e otimização no Blender

O que o Tripo entrega costuma vir pesado, com a escala errada e com a luz "pintada" na textura. Cada modelo passa por esta lista:

1. **Escala em metros**, conferida ao lado do boneco do herói (1,75 m). Uma porta tem cerca de 2,2 m.
2. **Origem no chão**, no centro da base. Frente virada para o −Y do Blender.
3. **Limpeza:** uma malha fechada, sem faces soltas, sem peças escondidas dentro de outras, normais para fora.
4. **Redução de polígonos** até o orçamento do tipo (seção 7). A silhueta vista da câmera do jogo manda: detalhe que a câmera não vê sai.
5. **Materiais:** no máximo dois por asset. Texturas no tamanho do orçamento.
6. **Luz pintada removida:** sombra forte ou brilho gravado na textura é corrigido, porque a luz do jogo já faz isso.
7. **Acerto de cor** para a paleta da direção de arte, para o asset não destoar dos outros.
8. **Colisão:** objetos à parte, com formas simples (caixa ou cilindro), do chão até pelo menos 1,6 m, só onde o asset deve bloquear. Telhado, copa de árvore e arco ficam sem colisão.
9. **LOD:** uma versão leve para longe nos assets que se repetem muito (árvores, pedras).
10. **Nome** no padrão `lor_<tipo>_<variação>`, por exemplo `lor_casa_a`.

O arquivo de trabalho do Blender fica fora do jogo, em `Client/ArtSource/Lorencia/`. O modelo bruto do Tripo não entra no repositório: só o resultado limpo.

## 4. Exportação

- Formato **GLB**, em metros, um arquivo por asset, com as texturas dentro.
- Antes de entrar no jogo, um script confere cada arquivo: triângulos, materiais, tamanho das texturas, dimensões, origem no chão e presença da colisão. Fora do orçamento, não entra.
- O script é `Tools/Lorencia/conferir_prop.py` (decisão #155). Exceção de orçamento só com o motivo escrito nele: hoje, a loja da Pasi (10 mil triângulos).

## 5. Integração com o Godot

Desenho proposto pelo arquiteto de software, depois de ler o código. Os pontos conferidos por mim estão marcados.

### O que não muda

| Contrato | Por quê |
|---|---|
| Mapa de 256 × 256 tiles, centro na origem, 0,12 m por unidade, y do mapa no −Z | O cliente e o servidor convertem posição assim |
| **Chão plano na altura zero** | O clique no chão, o início offline e a grade de paredes supõem isso. Relevo acima de 0,6 m viraria parede |
| Posição dos NPCs, das saídas, do nascimento e dos guardas | São do servidor (`ShopCatalog`, `MapTravelRules`, `MapCatalog`, `MonsterCatalog`) |
| O nome `Lorencia` do nó do cenário | Seis pontos do cliente procuram esse nome (conferido em `Game.Map.cs`) |
| Os testes da decisão #119 | NPCs, saídas e nascimento em chão livre, quatro portões abertos, ruas livres |
| A foto do minimapa | 1024 px, vista de cima |
| Movimento, câmera, inventário e servidor | Nenhum código deles é tocado |

### Organização

- `Client/Assets/Environment/Lorencia/Props/<asset>.glb`, e uma cena por asset com o visual, a colisão e o LOD.
- `Client/Assets/Environment/Lorencia/layout.json`: a planta. Uma linha por objeto colocado: qual asset, tile, giro e escala. É o mesmo formato de coordenadas das plantas desta pasta.
- `Client/Tools/build_lorencia.gd`: lê a planta e monta a cena pronta `lorencia_v2.tscn`. Os NPCs e as saídas são lidos dos catálogos do servidor, não copiados à mão.
- **Construções únicas:** uma instância cada, para o motor deixar de desenhar o que está fora da tela.
- **Árvores, pedras, cercas e lápides:** desenho em lote (MultiMesh) por tipo e por bloco de 32 × 32 tiles.
- **Terreno:** continua plano. A variação vem de textura e de objetos baixos.
- **Oclusão:** não recomendada. A câmera fica no alto, a 49°, e quase nada fica escondido atrás de outra coisa.
- **Iluminação:** o sol e o sombreamento de contato atuais ficam. A distância da sombra pode cair de 60 m para perto de 35 m (a medir). Sem luz pré-calculada nesta etapa.
- **Multiplayer:** o cenário não troca nenhuma mensagem com o servidor. A meta é ele usar no máximo metade do tempo de cada quadro, para sobrar a outra metade para os personagens.

### Como o novo convive com o atual

Uma chave do cliente escolhe entre o cenário atual e o novo, que entra **com o mesmo nome de nó**. O cenário atual não é apagado nem alterado. Para voltar atrás, desliga-se a chave. O servidor continua com a grade de paredes atual até a promoção do cenário novo.

**Feito na decisão #157.** A chave é `Game.NewLorencia` (`Client/Scripts/Game.Map.cs`): liga com `-- --lorencia-nova` na linha de comando (`JOGAR_LORENCIA_NOVA.bat`) ou com `MU_LORENCIA_NOVA=1`. Por enquanto a cena nova é montada na hora por `Client/Tools/lorencia_piloto.gd` a partir de `piloto.json`, e não pela cena pronta `lorencia_v2.tscn` prevista acima: isso só funciona rodando do projeto, não num jogo exportado. Com a chave ligada, a malha de navegação usa folga de 0,25 m, o raio do mouse ignora o corpo de colisão do cenário e o clique no chão vale no plano do chão.

## 6. A grade de paredes do servidor

O servidor usa uma grade de 512 × 512 células para os monstros não atravessarem paredes. Ela é gerada a partir das colisões do cenário e também decide onde os monstros de Lorencia nascem.

### Defeito encontrado na auditoria

**A grade atual não enxerga as casas.** Das 144 células sob uma casa de 6 × 6 tiles, só 4 estão marcadas como parede, e são as da porta. Isso vale para as 14 casas.

- **Causa:** o gerador testa uma caixa menor que a célula (80% do tamanho) contra a casca da casa. As paredes das casas caem exatamente na divisa entre duas células, no vão que nenhuma caixa cobre. A muralha aparece porque não está alinhada às células.
- **Efeito:** para o servidor, um monstro pode atravessar uma casa. O herói não atravessa, porque o caminho dele é calculado no cliente por outro método.
- **Conferido** nos dados (`python Tools/Lorencia/auditar_mapa.py`). **Não conferido** ao vivo com um monstro dentro da cidade.
- **Não foi corrigido:** corrigir muda a grade, e mudar a grade desloca o sorteio de nascimento dos monstros. Fica registrado como problema no painel, para decisão.

### Regras para o cenário novo

1. Colisão em formas cheias (caixa, cilindro), não na casca do modelo.
2. O gerador passa a testar a célula inteira e a aceitar a cena nova e um arquivo de saída à parte.
3. A grade nova é comparada célula por célula com a atual, com a lista dos monstros cujo ponto de nascimento mudou.
4. Rodam os testes das decisões #109, #115, #117 e #119, e um teste novo: toda casa da planta bloqueia.
5. Conferência ao vivo.
6. Só então a grade nova substitui a atual. Para voltar, desfaz-se esse único arquivo.

## 7. Metas de desempenho

### Linha de base medida hoje (cenário atual)

| Medida | Valor | Como |
|---|---|---|
| Arquivo do cenário | 2,90 MB | `auditar_mapa.py` |
| Triângulos no arquivo inteiro | 51.396 | `auditar_mapa.py` |
| Objetos e materiais | 24 e 24 | `auditar_mapa.py` |
| Texturas | 11 imagens de 512 px, aplicadas por projeção | Decisão #121 |
| Quadros por segundo | 126 a 141 | Decisão #119. **Não serve de base:** o jogo não desliga o sincronismo com a tela, então o número pode estar preso à taxa do monitor |

**Por quadro, medido em 2026-12-05** (decisão #140) com `Client/Tools/preview_lorencia.gd`: mesma câmera e luz do jogo, sem personagens, GTX 1650 Ti, Ryzen 7 4800H, janela de 1600 × 700.

| Ponto | Cenário atual: primitivas | Cenário atual: chamadas de desenho | Bloqueio da planta nova: primitivas | Bloqueio: chamadas |
|---|---|---|---|---|
| Praça | 267.928 | 116 | 28.536 | 52 |
| Portão sul | 262.368 | 108 | 28.380 | 48 |
| Floresta (atual) / corredor sul (bloqueio) | 255.540 | 89 | 27.096 | 44 |

- O cenário atual desenha cerca de cinco vezes os triângulos do arquivo a cada quadro. É coerente com cada material ser um único objeto do tamanho do mapa: nada fica de fora da tela, e a sombra repete tudo. O cenário novo, em peças separadas, deve desenhar só o que está perto.
- **A meta de 300 mil primitivas para o cenário inclui as passadas de sombra**, porque é assim que o contador do motor conta.
- **Não medido ainda:** o tempo de quadro (a leitura não foi confiável, com a janela sem foco e o sincronismo ligado), a memória de vídeo só do cenário, o tempo de carga com o cálculo do caminho do herói, e tudo isso dentro do jogo com personagens.

### Metas propostas (a confirmar com a medição da linha de base)

| Meta | Valor |
|---|---|
| Triângulos por quadro | até 500 mil no total; até 300 mil do cenário |
| Chamadas de desenho por quadro | até 1.000 no total; até 400 do cenário |
| Materiais únicos em Lorencia | até 40 |
| Memória de vídeo das texturas do cenário | até 256 MB |
| Carga do mapa | até 3 segundos |
| Quadros por segundo | 60 nos piores momentos, na máquina mínima |
| Com 50 jogadores na praça | o cenário usa no máximo metade do tempo do quadro |

Medição sempre em três pontos (praça, portão e floresta), a 1080p, com o sincronismo desligado, gravando o nome da placa de vídeo e do processador.

**A máquina mínima não está definida.** É decisão sua (seção de decisões da DEC-139).

### Orçamento por tipo de asset

| Tipo | Triângulos | Textura |
|---|---|---|
| Casa | 3 a 6 mil | 1024 px |
| Construção grande (trecho de muralha, portão, cripta) | 8 a 15 mil | 2048 px |
| Fonte | 4 a 8 mil | 1024 px |
| Árvore | 1,5 a 3 mil (versão de longe com cerca de 600) | 1024 px |
| Pedra | 300 a 1.000 | 512 px, compartilhada |
| Trecho de cerca | 100 a 400 | 512 px, compartilhada |
| Objeto pequeno | 100 a 500 | 256 a 512 px |

## 8. O que ainda não foi verificado

- O custo real em créditos de cada tipo de geração.
- Se o GLB do Tripo abre direto no Blender ou precisa da exportação convertida.
- Quanto o Smart Mesh do Tripo já entrega dentro do orçamento, ou quanto precisa de redução.
- O comportamento do desenho em lote e do LOD automático nesta versão do Godot.
- O tempo de cálculo do caminho do herói com centenas de colisões novas.
- De onde sai a foto do minimapa quando o cenário passa a ser montado no Godot (hoje ela é tirada no Blender).
