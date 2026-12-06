# Rodada #165 — pareceres do arquiteto e do backend (2026-12-06)

> Resumo, feito pelo Game Director, dos dois relatórios de leitura pedidos na rodada em equipe da decisão #165. Nenhum dos dois agentes alterou arquivo, compilou ou rodou teste: o jogo e o servidor do Diretor estavam abertos. O que está marcado "não verificado" foi dito assim por eles. A pesquisa do designer está em [`../Lorencia/LORENCIA_OBJETOS_POR_LUGAR.md`](../Lorencia/LORENCIA_OBJETOS_POR_LUGAR.md).

## 1. Software Architect — a cidade montada em módulos

**Conclusão:** o carregador (`Client/Tools/lorencia_piloto.gd`) aguenta 200 a 400 instâncias. Cópia de um mesmo arquivo divide malha e material; o que cresce é o número de chamadas de desenho e o tempo de carga por arquivo diferente.

| Ponto | Parecer | O que foi feito na rodada |
|---|---|---|
| Arquivo por lugar | Recomendado (`lugares/<lugar>.json`), como já se faz com `muralha.json` e `arvores.json` | Aplicado: lista `lugares` em `piloto.json` |
| `sem_volumes` e `sem_chao` | **Apagam a colisão do volume** (linha 139). Um lugar só pode esconder o desenho, por `sem_desenho` | Aplicado: o carregador recusa as duas chaves em arquivo de lugar |
| Atlas | Um atlas só vale se estiver num arquivo só; espalhado em N arquivos vira N cópias | Aplicado em parte: móveis num `lor_kit_moveis.glb` único; materiais `lor_kit_*` de arquivos diferentes viram um só no carregador |
| MultiMesh | Agora não. Se os desenhos passarem do teto, juntar por lugar com `SurfaceTool.append_from` | Não foi preciso decidir: a alvenaria já sai uma peça por lugar |
| Distância de desenho e sombra | `visibility_range_end` nos objetos; laje sem sombra | Aplicado (45 m; `sombra: false` por móvel do kit) |
| Piso | Laje a y = 0,02 para não piscar com o chão (y = 0) | Passado ao agente da alvenaria |
| Medição | `medir_jogo_lorencia.gd` imprime `desenhos`, `primitivas`, `objetos`, `video_mb`; valem com o jogo do Diretor aberto (quadros por segundo e carga em ms, não). Teto proposto: desenhos até 1,5 vez o atual, vídeo até +100 MB | A conferir na rodada |
| Luzes | Cada fogo cria uma luz com processamento; dezenas pesam | Fogo só nos braseiros e tochas dos lugares (poucos) |

**Riscos que ficam para a promoção da cidade nova** (não desta rodada): o carregador lê o `.glb` cru com `globalize_path` (ignora as opções de importação do Godot e não funciona em jogo exportado); o nome "piloto" e o script em `Client/Tools/` estão escritos no C# (`Game.Map.cs:76-77`); na promoção, gravar a cena pronta em `.scn` a partir dos `.glb` importados, renomear `piloto.json`, refazer a foto do minimapa e a grade do servidor. `Architecture/MAPA_DO_CODIGO.md` não diz que o jogo executa um script de `Client/Tools`: divergência entre documento e código, a corrigir.

**Não verificado por ele:** se o `GLTFDocument` gera mipmaps e deixa as texturas sem compressão; se o renderizador junta instâncias repetidas sozinho.

## 2. Backend & Multiplayer — o que o servidor precisa para a Lorencia nova

**Conclusão:** três mudanças de dados, nenhum opcode novo, nenhuma migração de banco, nenhum arquivo disputado.

**Onde ele discordou das premissas do Director:**

1. Os NPCs **já estão** nas posições do original (`ShopCatalog.cs:142-152`): Hanzo (116,141), Lumen (123,135), Pasi (118,113), Guardiões do Baú (146,110) e (147,145). O que ficou antigo é o cenário em volta.
2. O servidor **não valida parede para jogador**: `MapObstacles` só é lido pelos monstros, pelos sorteios de nascimento e pelo modo offline do cliente. É o problema P-11, e a promoção não o muda.
3. Lumen em tile bloqueado não é defeito: no original ela fica atrás do balcão; há tile livre a 2 tiles dela.
4. A grade do servidor vem do cenário antigo (`lorencia.glb`): só 1.836 tiles bloqueados em comum com a planta nova; 1.925 só na antiga, 15.905 só na do original.
5. `bloqueio.json` cobre só a janela 90–178 × 84–170; fora dela o cliente só tem os troncos das árvores, e o jogador anda por onde o servidor bloqueia monstro.

**Plano, para quando o Diretor fechar o jogo:**

| # | Passo | Tamanho |
|---|---|---|
| 1 | `Tools/Lorencia/gerar_grade_servidor.py` regrava a entrada do mapa 1 em `MapObstacles.Data.cs` a partir de `Terrain1.att` do OpenMU (MIT); `export_obstacles.gd` deixa de regravar o mapa 1 | Pequeno |
| 2 | Testes da grade (igual a `bloqueio.json` na janela; NPCs, saídas, pontes e nascimentos alcançáveis) e reescrita dos testes do cenário antigo (`LorenciaSceneryTests119`, `CombatAndWallsTests109`) | Médio |
| 3 | Ponto de nascimento (C-1): de (142,126), dentro da fonte, para (144,127) | Pequeno |
| 4 | Treinador (C-2): para (122,110); semente de desenvolvimento em tile livre | Pequeno |
| 5 | Posição salva em tile bloqueado vai para o tile livre mais próximo ao entrar no mundo | Médio |
| 6 | Suíte inteira e teste ao vivo | Médio |
| 7 | (Opcional, decisão do Diretor) zona segura do original | Pequeno |
| 8 | (Director) tirar a chave `--lorencia-nova`, minimapa do terreno, modo offline | Médio |

**Testes que ele prevê quebrando:** os 3 de `LorenciaSceneryTests119` e `CombatAndWallsTests109.Obstacles_CoverTheTownBuildings`; podem oscilar `MonsterAiTests` (2) e `WizardPoisonTests113`.

**Não verificado por ele:** se o NPC 226 do OpenMU é o Treinador (só a posição); quantos personagens salvos estão em tile bloqueado (não consultou o banco).

**Decisão de categoria A que ele formulou (é do Diretor):** a Lorencia nova passa a ser a única, e a antiga e a chave `--lorencia-nova` saem? Alternativas: (A) trocar de vez, com o servidor na planta nova; (B) manter as duas atrás da chave (exigiria duas grades no servidor; ele não recomenda); (C) esperar as construções ficarem prontas antes de promover. Recomendação dele: A, junto com os passos 1 a 6. O arquiteto recomenda promover só depois da medição de desempenho e da grade do servidor. **Recomendação não é aprovação.** Decisões menores ligadas: nascimento fixo em (144,127) ou sorteado; Treinador em (122,110); zona segura.
