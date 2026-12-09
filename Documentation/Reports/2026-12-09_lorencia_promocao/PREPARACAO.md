# Lorencia nova — preparação da promoção (DEC-139, etapa 4, fase A)

> **Estado: preparado, nada aplicado.** Pedido do Diretor em 2026-12-09: "Sim pode executar lorencia", em resposta à proposta de "começar pela parte que não mexe no jogo (gerar e comparar a grade) e trazer os conflitos antes de trocar qualquer coisa". Nenhum arquivo existente do projeto foi alterado. Feito pelo `backend-multiplayer-engineer`. Recomendação não é aprovação.

## 1. Resumo

- A promoção **não é só um arquivo de dados** no servidor. É a grade (`MapObstacles.Data.cs`) **mais** uma linha de nascimento (C-1), uma linha do Treinador (C-2), a troca de um arquivo de teste e, no cliente, a chave que vira padrão e o exportador da grade. A zona segura nova (C-3, decidida) é código: cinco retângulos em `MapCatalog`, lidos por `PkRules.IsSafe` (seção 5).
- A grade nova foi gerada **sem o Godot**, por um script novo que repete a colisão da cena nova. Na janela da cidade ela é **idêntica, célula por célula, à grade do original** (DEC-156). Muda **24.388 de 262.144 células** (18.357 passam a bloquear, 6.031 deixam).
- **Pontos em conflito:** o nascimento (cai na fonte), a Lumen e o Treinador (em célula bloqueada), os personagens de teste do `DevelopmentSeed` (dentro da casa do baú norte). Os 3 portões, as 2 chegadas e os outros 6 NPCs ficam em chão livre.
- **Monstros:** **209 dos 290 mudam de lugar**. Nenhum nasce em parede nem na cidade. Eles mudam porque o sorteio é em cadeia: um ponto recusado desloca todos os seguintes. Só 5 lugares de hoje cairiam em parede.
- **Testes, numa cópia isolada:** com a grade nova e sem decisões, falham 4 de 429. Com o pacote final aplicado (as decisões da seção 11, a zona segura nova e o Treinador mantido), passam **434 de 434 de jogo e 59 de 59 de rede**, e o cliente compila sem erro. Depois das correções da revisão do QA (seção 12): **435 de 435 e 59 de 59** nas duas variantes do guarda norte.
- **Minimapa:** já existe e está atual. Gerado de novo numa cópia, sai igual pixel a pixel. Não precisa do Godot.

## 2. Mapa da troca

### Servidor

| Arquivo:linha | Hoje | Na promoção | Depende de |
|---|---|---|---|
| `Server/src/MuClassicEvolution.Server.Persistence/MapObstacles.Data.cs:10` | Grade de Lorencia do cenário antigo (6.546 células) | Grade nova (`[1]`); Noria e Devias ficam iguais (conferido byte a byte) | C-4 (qual grade fora da cidade) |
| `MapCatalog.cs:71` `LorenciaSpawn = (FromTile(142), FromTile(126))` | Dentro da fonte nova | Uma linha, se o Diretor decidir | **C-1** |
| `ShopCatalog.cs:151` Treinador `1028, 964` = tile (128, 120) | Dentro da parede do bar | Uma linha, se o Diretor decidir | **C-2** |
| `MapCatalog.cs:77-81` `TownArea` e `PkRules.cs:34-41` `IsSafe` | Retângulo 95–172 × 89–147 | **Nada** neste pacote; outra forma pede código | **C-3** |
| `DevelopmentSeed.cs:92` e `:101` (nascimento + 120 em y) | Cai dentro da casa do baú norte (E5), com o nascimento de hoje ou com o proposto | Uma troca em duas linhas, opcional | C-7 |
| `Server/tests/.../LorenciaSceneryTests119.cs` | 3 testes do cenário antigo | Reescrito para a planta nova (seção 6) | — |

**Quem usa o nascimento** (tudo pela mesma constante; muda junto com a linha 71): renascer ao morrer (`MapCatalog.cs:94`, `MonsterWorld.cs:71` e `:186`), Pergaminho de Retorno (`ShopService.cs:138`), `/move lorencia` (`WorldService.cs:129`), a volta do Vale de Loren (`MapTravelRules.cs:40`), o personagem novo (`CharacterService.cs:90`), a volta dos eventos (`BloodCastleService.cs:338`, `ChaosCastleService.cs:266`, `DevilSquareService.cs:208`), a migração já aplicada `20261202142642_MoveCharactersToRealLorencia.cs:14` (não roda de novo) e, no cliente, `Game.Map.cs:262`, `Game.cs:472` e `:864`, `Game.Economy.cs:444` e `:466`, `Game.Travel.cs:97`.

**O que usa a grade e muda sozinho, sem editar código:**

- o sorteio dos 290 monstros (`MonsterCatalog.cs:56-75`);
- o das 35 invasões de Lorencia (`InvasionRules.cs:37-67`);
- o andar dos monstros (`MonsterWorld.cs:541`);
- os monstros do modo offline: o cliente compila o mesmo arquivo pelo vínculo `Client/MUClassicEvolution.Client.csproj:19`, usado em `Game.cs:436` e `:439`.

O servidor **não** confere o movimento do jogador pela grade (só os monstros a usam).

**Sem mudança e sem conflito:**

- os 3 portões de saída (`MapTravelRules.cs:34-36`);
- as chegadas de Noria e de Devias (`:37-38`);
- os 5 guardas (`MonsterCatalog.cs:80`);
- os outros 6 NPCs.

Todos ficam em chão livre e alcançável a pé na grade nova.

### Cliente

| Arquivo:linha | Hoje | Na promoção |
|---|---|---|
| `Client/Scripts/Game.Map.cs:73-74` `NewLorencia` | Desligada por padrão; liga com `--lorencia-nova` | Ligada por padrão; a antiga abre com `--lorencia-antiga` ou `MU_LORENCIA_NOVA=0`. Quem lê a chave (`Game.cs:141`, `Game.Map.cs:134` e `:283`) e o corpo de colisão novo (`Game.cs:604`, `:841`, `:1404`, `Game.Skills.cs:985`) seguem sozinhos |
| `Client/Tools/export_obstacles.gd:10` | Gera a grade de Lorencia de `lorencia.glb` | Passa a montar a cena nova com `lorencia_piloto.gd`. **Sem isto, rodar o exportador de novo (para Noria ou Devias) gravaria a grade antiga por cima** |
| `Game.Map.cs:19`, `:283`, `:295` (minimapa) | A foto antiga para o cenário antigo; `lorencia_nova_map.png` para o novo | Nada |
| `Jogar.bat` / `JOGAR_LORENCIA_NOVA.bat` | Antiga / nova | Os dois abrem a nova (o segundo fica redundante, sem efeito colateral) |

**Fora da minha área**, para o dono do cliente e o agente 3D: a troca em `Game.Map.cs` (vai pronta no pacote, mas é tela, não rede). Se o Treinador mudar de lugar, também:

- o vão do bar em `lugares/bar.json` ("bloqueando sem desenho até ele mudar de lugar", #165);
- o ponto do Treinador em `Client/Tools/sonda_colisao_lorencia.gd:30`.

### O que fica guardado e como se volta atrás

- **O cenário antigo não é apagado:** `Client/Assets/Environment/lorencia.glb`, `Client/Assets/Maps/lorencia_map.png`, o nó em `Game.tscn` e `Tools/Blender/lorencia_scene.py` continuam no projeto e abrem com `--lorencia-antiga`. Nesse modo os monstros seguem a grade nova: serve para comparar, não para jogar.
- **Voltar atrás:** `aplicar.sh` guarda cada arquivo trocado em `pacote/guardado/<data-hora>/`, e `desfazer.sh` restaura servidor e cliente juntos. O script se recusa a restaurar se algum arquivo foi editado depois. Depois de um commit, o caminho é `git revert`.
- Ensaiado numa cópia: aplicar, testar, desfazer. Os 7 arquivos voltaram idênticos (hash conferido).

## 3. A grade nova

**Como foi gerada.** `Tools/Lorencia/gerar_grade_servidor.py` (novo) repete em Python o que `export_obstacles.gd` faria com a cena nova:

- a mesma célula (4 unidades = 0,48 m);
- a mesma caixa de consulta (80% da célula, de 0,6 a 1,6 m);
- as mesmas formas de `lorencia_piloto.gd`: 175 volumes de `bloqueio.json`, 14 caixas de peça (`.colisao.json` da loja, da fonte e do galpão) e 606 cilindros de tronco.

O script recusa gravar dentro de `Server/` ou `Client/`. O Godot não foi aberto: havia 617 a 752 MB livres, e a regra pede 4 GB.

**Conferências:**

1. Na janela da cidade (tiles 90–178 × 84–170), a grade da cena é **idêntica à do original** (`Terrain1.att`, bit 4): 15.776 células bloqueadas nas duas, 0 diferenças. As caixas das peças reproduzem os volumes que substituem (DEC-156 confirmada nos dados).
2. Fora da janela, a cena nova só tem troncos. **648 células de tronco** ficam a menos de 5 cm do limite da consulta: nelas o Godot pode decidir diferente do Python.
3. O sorteio dos monstros e das invasões refeito em Python (o `System.Random` do .NET, sementes 118 e 977) bate com o do servidor compilado: 325 de 325 pontos iguais, nas quatro grades (atual e três candidatas).

**Três candidatas**, porque fora da cidade a cena nova ainda não tem campo (etapa 5):

| Grade | Bloqueadas | Mudam | Passam a bloquear | Deixam de bloquear | Na janela da cidade | Fora dela | Monstros que mudam | Invasões que mudam |
|---|---|---|---|---|---|---|---|---|
| Atual | 6.546 | — | — | — | — | — | — | — |
| **cena** (o que o herói sente) | 18.872 | **24.388** | 18.357 | 6.031 | 16.302 | 8.086 | **209** | 11 de 35 |
| original (OpenMU no mapa todo) | 70.964 | 71.364 | 67.891 | 3.473 | 16.302 | 55.062 | 284 | 34 de 35 |
| cena + campo atual | 20.890 | 16.302 | 15.323 | 979 | 16.302 | 0 | 156 | 11 de 35 |

Na zona segura (retângulo de 18.408 células), as bloqueadas vão de 858 para 10.552 nas três: o fosso fica quase todo dentro do retângulo.

![Cidade: atual × nova × diferença](comparacao_cena_cidade.png)

*Cidade (tiles 90–178 × 84–170), norte em cima. Na diferença: vermelho passa a bloquear, azul deixa de bloquear, cinza bloqueia nas duas. Ponto vermelho: cai em célula bloqueada. Laranja: encosta numa parede (não passa no teste de raio 4 do #119). Amarelo: livre. Retângulo verde: a zona segura do servidor.*

![Mapa inteiro: atual × nova (cena) × diferença](comparacao_cena_mapa.png)

*Mapa inteiro. Roxo: os monstros (no painel atual, onde nascem hoje; nos outros, onde nasceriam). As outras duas candidatas: [original](comparacao_original_mapa.png), [cena + campo atual](comparacao_cena_campo_atual_mapa.png).*

## 4. Pontos fixos, na grade "cena"

"Alcance" é a menor distância (em unidades; 8 = 1 tile) de uma célula livre ligada à rua até o ponto. O servidor deixa falar com NPC a até 50 (`ShopCatalog.InteractRange`).

| Ponto | Tile | Bloqueado hoje → nova | Livre a 4 unidades (teste #119) | Alcance na nova | Na planta nova |
|---|---|---|---|---|---|
| **Nascimento** (e renascer, Pergaminho, /move, volta do Vale) | (142, 126) | não → **sim** | não | 6,3 | fonte F1 |
| **Personagens de teste do DevelopmentSeed** | (142, 141) | não → **sim** | não | 8,5 | casa do baú norte (E5) |
| **Lumen** | (123, 135) | não → **sim** | não | 14,1 (fala) | bar E2, atrás do balcão; **tile bloqueado no próprio original** |
| **Treinador** | (128, 120) | não → **sim** | não | 6,3 (fala) | bar E2 (mureta) |
| Hanzo, Pasi, Marlon, Guarda do Caos, Guardião do Baú sul | — | não → não | sim | 2,8 | rua |
| Guardião do Baú norte | (147, 145) | não → não | não (encosta) | 2,8 | rua |
| Guardas 1, 3, 4, 5 | (131, 88), (94, 125), (94, 130), (131, 148) | não → não | não (encostam) | 2,8 | margem do fosso; o 5 fica **dentro** do portão norte |
| Guarda 2 | (173, 125) | não → não | sim | 2,8 | margem |
| Saídas para Devias, Noria e Dungeon; chegadas de Noria e de Devias | — | não → não | sim | 1,4 a 2,8 | campo |
| Opção C-1: (144, 127), proposta da #165 | | → livre | sim; livre também a 12 (o teste do nascimento) | 2,8 | rua |
| Opção C-1: (143, 130), do LAYOUT | | → livre | sim; **não** a 12 | 2,8 | rua |
| Opção C-2: (122, 110), Season 6 | | → livre | sim | 2,8 | rua, ao lado da loja da Pasi |

Tabela completa: `C:\tmp\lorencia_promocao\comparacao\pontos_cena.md` (e `pontos_original.md`, `pontos_cena_campo_atual.md`).

**Monstros e invasões na grade "cena":**

- **Nenhum** monstro nem invasão nasceria em parede, na zona segura ou no fosso.
- 5 monstros nascem na margem do fosso fora da zona segura, entre o fosso e o campo: os tiles (166, 87), (136, 88), (145, 85), (124, 170) e (91, 163). Hoje são 4.
- 5 lugares de hoje cairiam em parede: Spider 81, Budge Dragon 115 e 126, Hound 186 e Elite Bull Fighter 266.
- 26 dos lugares novos ficam em tile que o original bloqueia (montanha no original; grama ou pinheiro na cena nova). Hoje são 30.
- Mudam de lugar, por espécie:

| Espécie | Mudam |
|---|---|
| Bull Fighter | 0 de 45 |
| Spider | 9 de 45 |
| Budge Dragon | 60 de 60 |
| Lich | 20 de 20 |
| Skeleton Warrior | 15 de 15 |
| Hound | 45 de 45 |
| Elite Bull Fighter | 45 de 45 |
| Giant | 15 de 15 |

## 5. Conflitos para o Diretor

**Estado em 2026-12-09:** C-1, C-2 e C-3 foram decididos pelo Diretor (seção 11). C-4 a C-7 foram decididos pelo Game Director como técnicos: C-4 grade "cena"; C-5 aceitar o sorteio novo; C-6 a Lumen fica; C-7 personagens de teste em (133, 92). O pacote (seção 8) já leva essas escolhas. O texto abaixo é o da proposta, mantido para registro.

**C-1 — Ponto de nascimento** (`MapCatalog.cs:71`). Hoje fica em (142, 126), dentro da fonte. O cliente empurra o herói para o lado (#160), mas o servidor renasce e teleporta para dentro dela.

- (a) **(144, 127)**, a proposta da #165: chão livre a 12 unidades em volta, ao lado da fonte, dentro da área de chegada do original.
- (b) (143, 130): livre, mas encosta numa parede a 12 unidades; o teste do nascimento teria de afrouxar.
- (c) Sortear um tile livre da área 133–151 × 118–135, como no original. Pede código: hoje todo caminho espera um ponto fixo.
- (d) Manter e contar com o empurrão do cliente. Falham 2 testes, e quem renasce cai dentro da fonte.
- **Recomendo (a).**

**C-2 — Treinador** (`ShopCatalog.cs:151`). Hoje fica em (128, 120), dentro da mureta do bar. Dá para falar com ele (6,3 unidades), mas ele fica em célula bloqueada e o bar tem um vão sem desenho esperando por ele.

- (a) **(122, 110)**, onde fica no Season 6: rua livre, ao lado da loja da Pasi.
- (b) Manter.
- (c) Outro tile, à escolha.
- **Recomendo (a).** O pacote só aceita a coordenada; o ajuste de arte é do agente 3D.

**C-3 — Forma da zona segura** (`MapCatalog.cs:77-81`, `PkRules.cs:34-41`). É regra de jogo; categoria A pela skill `competitive-pvp`. Com o retângulo atual na cidade nova:

- **85 tiles** livres da cidade ficam **fora** da zona segura: a fileira y 148, o portão norte e a ponte norte até y 166. Lá há PvP, e o Guarda 5 fica dentro do portão.
- **524 tiles** de campo alcançáveis em volta do fosso ficam **dentro** dela. Lá não há PvP, o herói anda em vez de correr (`MovementRules.cs:17`) e recupera AG e SD como na cidade.

As opções:

- (a) Manter o retângulo: nada muda no código.
- (b) A forma do original (bit 1 do terreno): 1.552 tiles andáveis, 130 deles fora do retângulo atual, incluindo uma ilha em x 75–81 × y 146–157. Pede uma grade de zona segura no código, e mexe no sorteio de monstros e invasões de novo.
- (c) A cidade nova como soma de retângulos: anel e interior 111–156 × 105–150, mais as quatro pontes. É pouco código; o sorteio dos monstros não muda (nenhuma área de monstro toca a cidade); as invasões mudam.
- **Recomendação técnica: (c).** O jogador fica seguro onde vê a cidade e não no campo.

**C-3 implementada no pacote (opção c, decidida pelo Diretor).** São cinco retângulos em tiles, com as pontas incluídas. Saem do chão da cidade da planta (`bloqueio.json`, `chao_cidade`) e foram conferidos na grade "cena":

| Retângulo | Tiles |
|---|---|
| Interior da muralha, com o anel e os vãos dos portões | 111–156 × 105–150 |
| Ponte sul | 132–135 × 89–104 |
| Ponte norte | 132–135 × 151–166 |
| Ponte oeste | 96–110 × 126–129 |
| Ponte leste | 157–172 × 126–129 |

![Zona segura nova sobre a grade](zona_segura_nova.png)

*Verde: a zona nova. Contorno vermelho: o retângulo antigo. Amarelo: ponto dentro. Azul: ponto fora.*

**O que a conferência mostrou** (`Tools/Lorencia/zona_segura_lorencia.py`; a cidade é o chão livre ligado ao nascimento, sem passar da cabeceira de fora de uma ponte):

- **Cidade fora da zona: 0 tiles.** Com o retângulo antigo eram 85.
- **Campo dentro da zona: 0 tiles.** Com o retângulo antigo eram 544, contando os tiles em parte livres.
- Sobram **2 tiles** livres dentro da zona que não se ligam à cidade: (113, 141) e (140, 112). São bolsões de um tile fechados pelos quatro lados dentro de construções (como o da #160). Ninguém chega neles; não é campo.
- O chão livre de dentro só encosta no de fora nas quatro cabeceiras: 16 tiles, 4 por ponte, em y 88 (sul), y 167 (norte), x 95 (oeste) e x 173 (leste).
- **Dentro:** o nascimento (144, 127), os 8 NPCs e os personagens de teste em (133, 92), na ponte sul.
- **Fora:** os guardas 1 a 4, logo depois da cabeceira de cada ponte. As chegadas de Noria e de Devias ficam no campo, como hoje.
- A volta de evento, o renascer, o Pergaminho e /move levam ao nascimento, que fica dentro.
- **Monstros:** nenhuma área de monstro toca a zona, nenhum monstro nasce dentro, e a zona nova não muda nenhum lugar de monstro além dos 209 que a grade já muda.
- **Invasões:** nenhuma cai dentro. Em relação a hoje, 1 de 35 muda de lugar com a grade e a zona juntas (com a grade sozinha eram 11).

**Escolhas que o jogador vê, para levar ao Diretor** (o pacote seguiu a leitura literal "ponte inteira"):

1. **A ponte é segura inteira, até a cabeceira de fora** (o tile y 89 no sul, y 166 no norte, x 96 no oeste, x 172 no leste). O tile seguinte já é campo, com PvP e corrida. Na ponte norte, os postes da cerca continuam de y 167 a 170; esse trecho fica fora, por ser campo e não ponte.
2. **O guarda do portão norte (131, 148) fica dentro da zona**, na fileira de dentro da muralha. No original esse tile também é seguro (bit 1 do terreno). O comportamento do guarda não muda: ele persegue PK que esteja fora da zona, olhando a posição do PK e não a dele (`MonsterWorld.cs:524`). Por isso dois testes que exigiam "todo guarda fora da zona" passam a abrir essa exceção, explicitamente. A alternativa seria mover o guarda, o que mexe em posição do original e não foi feito.
3. **O anel e os vãos dos portões entram na zona.** O anel é parede; os vãos são passagem, como no original.

**C-4 (novo) — Que grade usar fora da cidade.**

- (a) **"cena"**: o servidor bloqueia o que o herói sente. O campo fica aberto como na cena nova (as montanhas de borda do cenário antigo somem para os monstros).
- (b) "original": paredes invisíveis para os monstros onde o herói passa. Mexe em 284 monstros e quebra 2 testes a mais (`CombatAndWallsTests109`, teto de 20 mil; `SummonTests.World_KillsReachTheOwner`).
- (c) "cena + campo atual": paredes do cenário antigo, que não é mais desenhado.
- **Recomendo (a).** O campo vem na etapa 5, e a grade se gera de novo então.

**C-5 (novo) — Monstros que mudam de lugar.** Com (a) da C-4, 209 de 290 mudam de lugar. As áreas, as quantidades e a semente são as mesmas.

- (a) Aceitar o sorteio novo: nenhum código.
- (b) Fixar os 285 de hoje e sortear só os 5 que caem em parede: uma tabela no código.
- (c) Uma semente por monstro: muda todos agora, mas uma grade futura só move os afetados.
- **Recomendo (a) agora**, e (c) como melhoria técnica antes da etapa 5. Quem conhece os pontos de caça vai notar.

**C-6 (novo) — Lumen em tile bloqueado** (`ShopCatalog.cs:145`). O tile (123, 135) é bloqueado **no próprio original**: ela fica atrás do balcão. Dá para falar com ela (14,1 unidades).

- (a) Manter, como no original. O teste novo confere o alcance para falar, e não "chão livre em volta".
- (b) Mover um tile para a frente do balcão.
- **Recomendo (a).** Não conferi se o clique no cliente leva o herói até ela.

**C-7 (novo, menor) — Personagens de teste do DevelopmentSeed** (só na máquina de desenvolvimento). "Nascimento + 120 em y" cai dentro da casa do baú norte, com o nascimento de hoje ou com o proposto.

- (a) **(133, 92)**: ponte sul, perto dos Bull Fighters, como pedia a #64.
- (b) Manter: o cliente empurra o herói (#160).
- **Recomendo (a).**

**P-17.** Na Lorencia nova as construções são blocos cheios na grade, e as casas que vazavam não existem mais: o P-17 fecha **para Lorencia**. A causa (o exportador testa uma caixa menor que a célula, e parede fina cai entre duas células) continua em `export_obstacles.gd` para Noria e Devias. Não conferi se as casas de lá vazam.

## 6. Testes

**Dependem da grade ou das coordenadas de Lorencia:**

- `CombatAndWallsTests109.Obstacles_CoverTheTownBuildings_ButNotTheSpawns`: nascimento livre, monstros fora de parede, de 500 a 20 mil células;
- os 3 de `LorenciaSceneryTests119`;
- `LorenciaTests118`: zona segura, 290 monstros, NPCs na cidade, monstros perto do nascimento;
- `InvasionTests115:28`;
- `TownAndPartyTests108`, `PkTests` e `TravelTests`, pelas coordenadas;
- `SummonTests.World_KillsReachTheOwner`: **frágil**, depende de haver monstro perto de (433, 870).

**Consumidores da zona segura**, todos pela mesma regra (`MapCatalog.IsInTown`, lida por `PkRules.IsSafe`). Nenhum precisou de mudança própria:

- **PvP:** `WorldPvpService.cs:39`.
- **Andar em vez de correr:** `MovementRules.cs:17` e `:20`. No cliente, pelo mesmo arquivo vinculado: `Game.cs:41` e `Game.Players.cs:234`.
- **AG e SD da cidade:** `AbilityGaugeRegistry.cs:127`.
- **Guardas:** `MonsterWorld.cs:524`.
- **Sorteio dos monstros:** `MonsterCatalog.cs:69`.
- **Sorteio das invasões:** `InvasionRules.cs:62`.
- **Desenho do chão provisório:** `TownArea` passou a ser a caixa que envolve a cidade. Quem o usa é `Game.Map.cs:222`, que nunca roda para Lorencia, e o teste `LorenciaTests118:51`, a beirada dos guardas.
- **O que fica igual:** `MonsterCatalog.cs:92` e o raio de Noria e Devias (`PkRules.SafeRadius`).

O cliente não tem cópia própria da regra: compila `MapCatalog.cs` e `PkRules.cs` por vínculo. Não há mudança de tela por causa da zona. Nenhum aviso na tela nem o minimapa a desenham.

**Rodado numa cópia isolada** (`C:\tmp\lorencia_promocao\srv`, `ensaio` e `ensaio2`; cópia de `Server/` sem `bin/obj`; pacotes do cache local, sem download):

| Grade e decisões | Jogo | Rede | Falham |
|---|---|---|---|
| Atual (linha de base) | 429 de 429 | não rodado na linha de base | — |
| cena, sem decisões | 425 de 429 | — | `CombatAndWallsTests109`, linha 60 (nascimento em parede); `LorenciaSceneryTests119` ×3 (a Lumen "encostada", o portão (131, 89) "fechado", a rua no tile (119, 127)) |
| original, sem decisões | 424 de 429 | — | as 4 acima (a 109 já na linha 56, o teto de 20 mil) e `SummonTests.World_KillsReachTheOwner` |
| cena + campo atual, sem decisões | 425 de 429 | — | as mesmas 4 da "cena" (a 109 na linha 56) |
| **Pacote aplicado**: cena, (144, 127), (122, 110), seed (133, 92) | **429 de 429** | **59 de 59** | nenhuma |
| Teste novo do #119 com a grade **atual** | 427 de 429 | — | 2 (anel sul "aberto" etc.): o teste novo distingue as plantas |
| **Pacote final** (`ensaio2`): cena, nascimento (144, 127), Treinador mantido, seed (133, 92), zona cidade-nova | **434 de 434** | **59 de 59** | nenhuma; o cliente compila com 0 erros |

**Testes novos da zona** (`SafeZoneTests139.cs`, 5 testes):

- a cabeceira de cada ponte fica dentro e o tile seguinte fora, com a borda exata em unidades na ponte sul;
- o parapeito da ponte fica fora;
- o vão e a fileira de dentro do portão norte ficam dentro, junto com os cantos do interior;
- quatro tiles de campo entre o fosso e o retângulo antigo, e o próprio fosso, ficam fora;
- anda-se na ponte e corre-se depois dela;
- o chão seguro só encosta no campo nas quatro cabeceiras (falha se a grade mudar e a zona não acompanhar);
- `TownArea` é a caixa 96–172 × 89–166.

**Testes ajustados:** `LorenciaTests118.cs:50` e `TownAndPartyTests108.cs:18` abrem a exceção do guarda do portão norte (seção 5, escolha 2). No `LorenciaSceneryTests119` novo, o Treinador entra como a Lumen: NPC em tile bloqueado, com alcance de fala. Os outros critérios não afrouxaram: nascimento livre a 12, saídas e chegadas livres e alcançáveis.

**PvP no serviço:** não há teste que chame `WorldPvpService` (P-09). O que os testes conferem é `PkRules.IsSafe`, que é o que o serviço chama na linha 39.

Os 3 testes do #119 descrevem o cenário antigo, que a DEC-139 substitui. Não foram desligados: o pacote os troca por 3 equivalentes na planta nova, todos sem coordenada fixa de NPC ou nascimento.

- O nascimento fica livre a 12 unidades.
- Todo NPC fica ao alcance de fala a pé.
- As saídas e as chegadas ficam livres e alcançáveis.
- Os 4 portões do anel ficam abertos e o anel fechado no resto.
- As 4 pontes chegam ao campo e o fosso bloqueia.

O cliente da cópia, com o pacote aplicado, compila com 0 erros (5 avisos, os de sempre). **Não rodado:** o `dotnet test` no projeto de verdade (o servidor do Diretor estava ligado) e o teste ao vivo.

## 7. Minimapa

`Client/Assets/Maps/lorencia_nova_map.png` (1024 × 1024, 4 px por tile) existe desde a #167. Não é foto do Godot: é a planta colorida que `Tools/Lorencia/gerar_terreno.py:602-638` desenha dos mesmos dados do chão (`bloqueio.json`, `muralha.json`, `arvores.json`). Rodei o gerador numa cópia (`C:\tmp\lorencia_promocao\terreno_copia`): a imagem saiu **idêntica pixel a pixel** à do projeto, e `campo.json` e os arquivos do terreno saíram iguais byte a byte. Está atual.

O cliente já usa essa imagem quando a chave está ligada (`Game.Map.cs:283`), então nada falta para a promoção. O roteiro (seção 5, "tirar a foto no Godot") ficou superado pela #167, que ainda espera o Diretor.

## 8. O pacote

Em `C:\tmp\lorencia_promocao\pacote\`:

- `aplicar.sh`, comentado. Exige as decisões como parâmetro (`--grade`, `--nascimento`, `--treinador`, `--seed`, `--zona-segura manter|cidade-nova`, `--guarda-norte manter|X,Y`; esta última desde a revisão do QA, seção 12). Com `cidade-nova`, troca `MapCatalog.cs` e `PkRules.cs`, ajusta `LorenciaTests118.cs` e `TownAndPartyTests108.cs` e cria `SafeZoneTests139.cs`. Arquivo novo: o `desfazer.sh` o apaga, e o `aplicar.sh` se recusa a rodar se ele já existir. Confere os hashes de 2026-12-09 dos 11 arquivos-alvo (com `MonsterCatalog.cs`, seção 12) em `hashes_esperados.txt` e para se algo mudou. Guarda os originais, aplica, confere os pontos com o comparador e só roda testes com `--testar` e o servidor desligado.
- `desfazer.sh`.
- `arquivos/`: as três grades, o teste novo do #119, `zona/` (os 5 arquivos da zona segura) e `cliente/` com `Game.Map.cs`, `export_obstacles.gd` e os `.patch` para leitura.

**Ensaio final** (`C:\tmp\lorencia_promocao\ensaio2`, réplica do projeto): aplicar com as decisões, `dotnet test` (434 de 434 e 59 de 59), compilar o cliente (0 erros) e desfazer. Os 10 arquivos voltaram idênticos (hash), e `SafeZoneTests139.cs` foi apagado.

Os comandos finais (seção 12) estão no fim da seção 12; o comando acima desta revisão não vale mais, porque falta `--guarda-norte`.

## 9. Pendente e não conferido

- **Conferir o exportador do Godot com o patch.** Não abri o Godot: tinha 617 a 752 MB livres, abaixo dos 4 GB da regra. O que falta: numa cópia de teste do cliente com o patch, rodar `godot --headless --path <cópia>/Client --script res://Tools/export_obstacles.gd`. Depois extrair o `[1]` do `MapObstacles.Data.cs` da cópia e rodar `python Tools/Lorencia/comparar_grade_lorencia.py --nova <bin> --saida <pasta>`. O esperado é igual à "cena", salvo até 648 células de tronco no limite.
- O teste ao vivo online, depois de aplicar: nascer, renascer, Pergaminho, /move, voltar do Vale, falar com os 8 NPCs (a Lumen e o Treinador pelo clique), monstros sem cruzar o fosso, invasão dourada.
- Os personagens salvos no banco em tile que virou parede: não contei, porque não acessei o banco. O cliente os tira dali (#160), e o servidor não bloqueia o jogador.
- O desempenho: a cena antiga continua carregando em `Game.tscn` antes de ser trocada. É a carga de 5,8 para 7,4 s medida na #157; fica para depois.
- A documentação: `DECISIONS.md`, P-17 e P-18, o roteiro e o `MAPA_DO_CODIGO.md` ficam para depois do sim.

## 10. Arquivos criados

- `Tools/Lorencia/gerar_grade_servidor.py`: gera a grade nova; três modos; não grava no projeto.
- `Tools/Lorencia/comparar_grade_lorencia.py`: comparação célula a célula, as imagens, os pontos e o sorteio dos monstros e das invasões.
- `Tools/Lorencia/zona_segura_lorencia.py`: confere a zona segura nova contra a grade (cidade fora, campo dentro, cabeceiras, pontos, sorteios) e desenha `zona_segura_nova.png`.
- Esta pasta: este relatório e as cinco imagens.
- Fora do projeto, em `C:\tmp\lorencia_promocao\`:
  - `grade\`: as candidatas;
  - `comparacao\`: as imagens, os pontos `.md` e `.json`, a saída;
  - `pacote\`;
  - `zona\`: a conferência da zona segura;
  - `srv\`, `ensaio\` e `ensaio2\`: as cópias de teste;
  - `testes_*.txt` e `.trx`;
  - `terreno_copia\`.

Skills lidas: `competitive-pvp` (só a seção "Estado no projeto") e `world-bosses-events` (só os trechos sobre invasões), além de `implementar-funcionalidade` e `testes-automatizados`. As listas de validação dessas skills não foram passadas por inteiro.

## 11. Decisões do Diretor

| Conflito | Decisão | Palavras dele | Data |
|---|---|---|---|
| C-1, ponto de nascimento | **(144, 127)**, ao lado da fonte (opção a) | Pergunta: "O herói passa a nascer em (144, 127), ao lado da fonte?" Resposta: "Sim" | 2026-12-09 |
| C-2, Treinador | **Manter** em (128, 120), no bar (opção b); o vão sem desenho da mureta continua | Pergunta: "O Treinador vai para (122, 110), na rua ao lado da loja da Pasi? Sim, manter no bar, ou outro ponto." Resposta: "Pode manter" | 2026-12-09 |
| C-3, forma da zona segura | **Seguir o desenho da cidade nova**: interior da muralha mais as quatro pontes (opção c do relatório, apresentada a ele como opção A) | Pergunta: "A zona segura passa a seguir o desenho da cidade nova (muralha e as quatro pontes)? Sim, manter o retângulo, ou a forma do original." Resposta: "Sim pode seguir" | 2026-12-09 |
| Guarda da saída norte (achado do QA, decisão #108) | **Mover** para a ponta de fora da ponte norte, em (130, 167); o ponto (131, 167) proposto primeiro cai no poste da cabeceira | Pergunta: "o guarda da saída norte vai para a ponta de fora da ponte, em (130, 167)? Sim, ou manter no portão." Resposta: "Sim" | 2026-12-09 |

## 12. Correções da revisão do QA (`REVISAO_QA.md`)

Tudo no pacote; no projeto só mudaram os scripts meus em `Tools/Lorencia/` (o regex do Treinador no comparador e o meio-aberto em `zona_segura_lorencia.py`). O `hashes_esperados.txt` ganhou `MonsterCatalog.cs` (11 alvos; os 11 batem com o projeto hoje).

| Achado | Correção | Prova |
|---|---|---|
| Trava do `--testar` não via o servidor (`tasklist` corta o nome em 25 caracteres) | `servidor_ligado()` pergunta ao PowerShell `Get-Process -Name 'MuClassicEvolution.Server.Host'`; sem PowerShell, `tasklist //FI "IMAGENAME eq …exe"` casando o prefixo. A trava roda **antes** de mexer em arquivo. `aplicar.sh --checar-servidor` só faz a detecção. | Com o servidor do Diretor ligado (PID 27424): `--checar-servidor` → "servidor ligado", código 0; controle com nome inexistente → código 1. O comando completo com `--testar` numa cópia parou com "servidor ligado… Nada foi alterado": nenhuma pasta em `guardado/`, manifesto da cópia igual. |
| Falha no meio deixava o projeto pela metade | `inicio.txt` (alvos, arquivos novos) e `originais.txt` (hashes) gravados **antes** da 1ª troca; `trap` na saída restaura sozinho e confere os hashes; `desfazer.sh` restaura também uma aplicação interrompida (sem `aplicado.txt`) e grava `desfeito.txt`. | Numa cópia: falha forçada depois das coordenadas → restaurado sozinho, manifesto de todos os arquivos da cópia igual ao de antes (`7c5a6978…`). Processo "morto" depois da zona (sem trap) → manifesto diferente; `desfazer.sh` → igual ao de antes e `SafeZoneTests139.cs` apagado. |
| Passo 8 não parava | A conferência sai com erro; o trap desfaz. Confere também chão livre em volta dos NPCs, zona dos NPCs e do nascimento, e o guarda norte. | `--guarda-norte 131,167` → "PROBLEMA: guarda norte (131, 167) em parede", restaurado, manifesto igual. `--nascimento manter` → recusado (fonte), restaurado. |
| `LorenciaSceneryTests119` frouxo | Volta a exigir `FreeAround(…, 4)` de todo NPC. Exceções pela coordenada exata, com o motivo no comentário: Lumen (123, 135) e Treinador (128, 120) só alcance de fala. | Controle: a Pasi movida para (924, 1132), com parede a 4 unidades, faz o teste falhar ("encosta numa parede"). |
| Fresta de 1 unidade nas junções (float) | `IsInTown` compara `x >= Min && x < Max + 1` (semiaberto: o fim de um tile é o começo do seguinte). `TownArea`/`TownAreas` não mudam. Teste novo `FractionalPositions_OnEachBridgeSeam_StaySafe`: dois pontos fracionários em cada uma das 4 junções, as bordas de fora em float e o parapeito. | Controle: com a comparação antiga o teste falha em (887,5; 1024), na ponte oeste. |
| Guarda norte inerte | `--guarda-norte` (`manter` ou `X,Y`) troca a linha de `MonsterCatalog.cs:79`. Com X,Y as duas exceções de teste somem (os testes 118 e 108 ficam os originais, que exigem os 5 guardas fora da zona); com `manter` e `cidade-nova` elas entram. | Ver abaixo. |
| Arquivos fora do git | Só listados (abaixo). | — |

**Discordância com a revisão, no teste 119:** a revisão diz que os outros 6 NPCs passam com raio 4. Não passam todos: o **Guardião do Baú (147, 145)** (id 13, #118) tem raio livre de só **3** na grade nova, de costas para a parede da casa, que começa 4 unidades ao norte dele. Deixei uma terceira exceção, também pela coordenada exata e mais estreita (exige raio 3, não só alcance). A alternativa é mover o Guardião 1 unidade para o sul, o que muda o jogo e cabe ao Diretor.

**O guarda norte (achado 6).** Células livres fora da zona a até 110 unidades (`MonsterBrain.LeashRadius`) da casa, na grade "cena":

| Guarda | Zona nova | Retângulo antigo |
|---|---|---|
| 1 (131, 88) | 1.308 | 1.172 |
| 2 (173, 125) | 1.147 | 1.075 |
| 3 (94, 125) | 1.383 | 1.228 |
| 4 (94, 130) | 1.338 | 1.228 |
| 5 hoje (131, 148) | **0** | 258 |
| (131, 167), o simétrico do guarda 1 | 1.187, mas **está em parede** | — |
| (130, 167), 1 tile a oeste | 1.192, raio livre 3 (igual aos guardas 1, 3, 4), fora da zona | — |
| (133, 167), em frente à ponte | 1.176, raio livre 12, fora da zona | — |
| (131, 171), além do poste | 1.609, raio livre 4, fora da zona | — |

**(131, 167) não serve:** na grade nova a coluna 131 é o poste da cabeceira norte, bloqueado de y 167 a 170 (no sul, o mesmo poste vai de 89 a 92, e o guarda 1 fica em 88, fora dele). O pacote recusa esse valor. O ensaio usou **(130, 167)**, o tile livre mais perto do pedido. A escolha é do Diretor (categoria A, #108). O guarda não entra no sorteio dos monstros nem no das invasões (`MonsterCatalog.cs:87`, lista fixa), então mudá-lo não mexe em nenhum outro ponto.

**Ensaios finais** (cópias novas `ensaio4` e `ensaio5`, tiradas do projeto agora; decisões cena, 144,127, Treinador mantido, seed 133,92, cidade-nova):

| Guarda norte | Conferência | Jogo | Rede | Cliente | Desfazer |
|---|---|---|---|---|---|
| `130,167` | ok; guarda 5 = 1.192 células | **435 de 435** | **59 de 59** | 0 erros, 5 avisos | 11 alvos idênticos ao projeto (cmp), teste novo apagado |
| `manter` | ok, com aviso; guarda 5 = 0 células | **435 de 435** | **59 de 59** | 0 erros, 5 avisos | idem |

Os `guardado/` dos ensaios foram movidos para `C:\tmp\lorencia_promocao\ensaio_guardado_do_teste\qa\`; o `pacote/` está limpo.

**Comandos finais**, só depois do sim e com o servidor desligado (senão, sem `--testar`):

```
bash /c/tmp/lorencia_promocao/pacote/aplicar.sh --grade cena --nascimento 144,127 --treinador manter --seed 133,92 --zona-segura cidade-nova --guarda-norte 130,167 --testar
bash /c/tmp/lorencia_promocao/pacote/aplicar.sh --grade cena --nascimento 144,127 --treinador manter --seed 133,92 --zona-segura cidade-nova --guarda-norte manter --testar
```

(`130,167` pode ser trocado por outro tile que o Diretor escolher; o passo 8 recusa parede, zona segura e alcance vazio.)

**Arquivos que a cidade nova usa e não estão no git** (vieram do editor do Godot do Diretor; não toquei; o commit da promoção não os leva; num clone novo o editor precisa importar antes):

- Terreno, sem rastreio (`??`): `Client/Assets/Environment/Lorencia/Terreno/` `lor_terreno.glb.import`, `lor_terreno_mascara.png.import`, `lor_chao_{grama,rocha,terra}_{cor.jpg,normal.png}.import`, `lor_agua_{espuma,ondas,plantas}.png.import`, `lor_mato_{folhas,tufos}.png.import`.
- Minimapa novo: `Client/Assets/Maps/lorencia_nova_map.png.import` (`??`).
- Bigorna: `Props/lor_bigorna.glb.import` e as texturas que o Godot extraiu do `.glb` com os `.import` delas, `lor_bigorna_lor_bigorna_ferro_cor.png`, `lor_bigorna_lor_kit_ferro_{normal,orm}.png`, `lor_bigorna_lor_kit_madeira_{cor.jpg,normal.png,orm.jpg}` (`??`; o `.glb` está no git).
- Braseiros da ponte: `Props/lor_ponte_braseiros_oeste.glb.import` e as texturas extraídas `…_Color_01a247a4-….jpg`, `…_NormalGL_….png`, `…_ORM_….jpg`, com os `.import` (`??`; o `.glb` e o `.efeitos.json` estão no git).
- Modificados (`M`): os baús `Props/lor_bau_{aberto,fechado}_{cor,orm}.jpg` (a imagem mudou, não só o `.import`) e os `.import` dos baús e das 18 texturas `Kit/texturas/lor_kit_*`.
- Não são da cidade, mas o jogo carrega em Lorencia: `Client/Assets/Models/Npcs/{chaos_guard,marlon,trainer}.glb.import` e as texturas `_Color.webp` deles (`??`; os `.glb` estão no git).

**Não conferido nesta revisão:** o Godot (memória livre 0,8 GB; exportador com o patch, clique até a Lumen e o Treinador, `Jogar.bat`); o guarda norte ao vivo indo atrás de um PK na cabeceira; o banco (personagens em tile que virou parede).
