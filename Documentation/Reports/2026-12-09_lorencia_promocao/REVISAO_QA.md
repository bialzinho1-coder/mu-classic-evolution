# Lorencia nova, promoção (DEC-139, etapa 4): revisão do QA

> Revisão independente e só de leitura do pacote `C:\tmp\lorencia_promocao\pacote\`, ainda não aplicado. Feita em 2026-12-09 pelo `qa-security-engineer`. Nenhum arquivo do projeto nem do pacote foi alterado. O servidor do Diretor ficou ligado; `dotnet test` não foi rodado. Recomendação não é aprovação.

## Veredito

**Pode aplicar, com ressalvas.** Nenhum achado bloqueia. Dois achados importantes precisam ser conhecidos antes do sim:

- o guarda do portão norte deixa de agir;
- a trava do `--testar` não detecta o servidor ligado.

## Achados

| Gravidade | Onde | Situação → efeito → o que deveria ser |
|---|---|---|
| **Importante** (comprovado em Python, sobre a grade "cena") | `MonsterCatalog.cs:79` guarda 5 em (131, 148) + `pacote/arquivos/zona/MapCatalog.cs` (ponte norte segura até y 166) + `MonsterBrain.cs:105` (`LeashRadius` = 110) | O guarda só persegue PK fora da zona (`MonsterWorld.cs:524`) e a até 110 unidades da casa. Com a zona nova, **0 células livres e não seguras** ficam ao alcance dele; com o retângulo antigo eram 258. Os guardas 1 a 4 seguem cobrindo de 1.147 a 1.383 células cada. **Efeito:** a saída norte fica sem guarda. Um PK pode ficar na cabeceira de fora da ponte norte (y 167) e entrar na ponte, onde é seguro, sem que nenhum guarda reaja. Isso contraria a #108 ("guardas nas saídas"). O relatório diz que "o comportamento do guarda não muda": o código não muda, mas o guarda fica inerte. **Deveria:** o Diretor decidir (ver o fim do relatório). |
| **Importante** (comprovado) | `aplicar.sh:180` | `tasklist` corta o nome da imagem em 25 caracteres e mostra `MuClassicEvolution.Server`. O `grep -qi "MuClassicEvolution.Server.Host"` não casa. Com o servidor do Diretor ligado agora, a trava respondeu "não detecta". **Efeito:** o comando recomendado (`--testar`) roda `dotnet test` com o servidor ligado. Os arquivos ficam presos e a compilação falha, contra a regra. **Deveria:** usar `tasklist //FI "IMAGENAME eq MuClassicEvolution.Server.Host.exe"` ou `grep -qi "MuClassicEvolution.Server"`. Até lá: desligar o servidor antes, ou rodar sem `--testar`. |
| **Menor** | `aplicar.sh:111-175` | Se qualquer passo falhar depois do passo 3 (`troca`, o Python do seed, a conferência do passo 8), o `set -e` para com o projeto pela metade. O `aplicado.txt` não foi gravado, e o `desfazer.sh:20` se recusa a restaurar. A volta tem de ser manual, a partir de `pacote/guardado/<data-hora>/`. Com os hashes conferidos a chance é baixa. Note que `Tools/Lorencia/comparar_grade_lorencia.py` está **fora do git** (untracked), e o passo 8 o importa. **Deveria:** gravar o `aplicado.txt` (ou uma lista dos alvos) antes de copiar, ou restaurar sozinho em caso de erro (`trap`). |
| **Menor** | `aplicar.sh:155-172` | A conferência do passo 8 imprime os problemas, mas não muda o código de saída. O script termina dizendo "aplicado" mesmo com nascimento em parede ou NPC fora de alcance. **Deveria:** falhar (`sys.exit(1)`) quando houver problema. |
| **Menor** (cobertura) | `pacote/arquivos/LorenciaSceneryTests119.cs` (teste `SpawnNpcsExitsAndArrivals_AreReachableOnFoot`) | O teste antigo exigia chão livre num raio de 4 unidades em volta de **todo** NPC. O novo exige só alcance de fala (50 unidades = 6 tiles) para **todos os 8**, e não só para a Lumen e o Treinador. Um NPC que um dia for parar dentro de uma parede, a até 6 tiles da rua, passa no teste. **Deveria:** manter `FreeAround(…, 4)` para os outros 6 e abrir a exceção só pelos ids da Lumen e do Treinador. A exceção do guarda em `LorenciaTests118`/`TownAndPartyTests108` é estreita: coordenada exata, e o 118 ainda exige que **só** ele seja seguro. |
| **Menor** (comprovado por leitura; só no cliente) | `pacote/arquivos/zona/MapCatalog.cs` (`ToUnits` + `IsInTown`) | Cada retângulo vai de `Min*8` a `Max*8+7`, com as pontas incluídas. Para inteiros fecha sem buraco. Para `float`, porém, há uma faixa aberta de 1 unidade entre o interior e cada ponte: por exemplo, x em (887, 888) na ponte oeste e y em (839, 840) na ponte sul. Nela, `IsSafe` = falso. **No servidor não pega:** as posições dos jogadores e dos guardas são `int` (`WorldService.cs:67-77`). No cliente, `Game.cs:41` e `Game.Players.cs:234` passam a posição em `float`: ao cruzar a junção, o herói fica "fora da cidade" por um quadro. É só visual, porque o `RunAfter` de 0,8 s impede a corrida. **Deveria:** comparar com `x < (Max+1)*8`. |
| **Menor** (já registrado no relatório) | `WorldService.cs:17-39` | No login o servidor não corrige personagem salvo em tile que virou parede. Quem corrige é o cliente (#160, `Game.cs:839-911`), que leva o herói ao chão ligado à cidade em passos de 40 unidades. Quem estava salvo no campo junto ao fosso, dentro do retângulo antigo, passa a entrar no jogo em zona de PvP. |

## Segurança

- **PvP:** a regra é simétrica e por posição do servidor. `WorldPvpService.Problem`, linha 39, recusa se o atacante **ou** o alvo está seguro. A área (`SkillService.cs:539`) e a invocação (`MonsterService.cs:146`) passam pela mesma checagem. Quem está na ponte, dentro da zona, não é alvo de área lançada de fora, e quem está dentro não ataca quem está fora, nem à distância. A mudança não piora isso.
- **"Dança na borda"** (bater de fora e dar um passo para dentro): existia em toda a borda do retângulo antigo. Agora fica restrita às 4 cabeceiras de 4 tiles. Nas cabeceiras sul, leste e oeste há guarda ao lado; na norte não há (ver o primeiro achado).
- **O que o servidor aceita sem validar:** o movimento do jogador não é conferido contra a grade, só a distância por pedido. É pendência registrada. Um cliente adulterado pode ficar no fosso ou na mureta, mas isso não cria brecha nova de zona segura: o fosso está fora da zona e o parapeito também (o teste confere).

## O que conferi abrindo o código ou os dados

- **Hashes:** os 10 hashes de `hashes_esperados.txt` batem com o projeto hoje (`sha256sum -c`: todos OK).
- **Grade:**
  - o `MapObstacles.Data.cena.cs` só difere na linha `[1]`; as linhas de Noria e Devias são idênticas;
  - a linha decodifica para 32.769 bytes, o tamanho que `MapObstacles.cs` espera;
  - tem 18.872 células bloqueadas;
  - (144, 127) e (133, 92) estão livres num raio de 12; (142, 126), a Lumen e o Treinador estão bloqueados.
- **Zona:**
  - os 5 retângulos não se sobrepõem;
  - recalculei por conta própria (Python, por células de 4 unidades) os pontos em que o chão seguro encosta no campo: são exatamente os 16 tiles das 4 cabeceiras.
- **Consumidores** de `TownArea`, `TownAreas`, `IsInTown`, `IsSafe` e `InTown`, no servidor e no cliente: `WorldPvpService:39`, `MovementRules:17/20`, `Game.cs:41`, `Game.Players.cs:234`, `AbilityGaugeRegistry:127`, `MonsterWorld:524`, `MonsterCatalog:69`, `InvasionRules:62`. Todos leem `IsSafe`. Nenhum trata como cidade o campo que fica dentro da caixa. Só `Game.Map.cs:222` usa `TownArea` (a caixa), e ele roda só no chão provisório; Lorencia sai antes, em `Game.Map.cs:131-151`.
- **Coordenadas fixas:** não há coordenada do nascimento antigo escrita à mão (a busca por 1140/1012 só achou ids sem relação). Todos os caminhos de chegada passam por `LorenciaSpawn`/`RespawnPoint`.
- **Cliente:**
  - `Game.Map.cs` só inverte a chave;
  - `export_obstacles.gd` chama `lorencia_piloto.gd::build(layout, false)`, que existe com essa assinatura;
  - a diferença do arquivo inteiro é só de fim de linha (o índice do git guarda LF);
  - o terreno da cena nova é lido direto do arquivo (`lorencia_piloto.gd:1062,1096`), sem importação; os `.glb`, `piloto.json`, o montador e `lorencia_nova_map.png` estão no git.
- **Scripts:** li `aplicar.sh` e `desfazer.sh` inteiros. Eles não tocam em `.import`/`.uid`, não fazem commit e não apagam nada fora dos alvos (o `rm` é só do `SafeZoneTests139.cs`, listado em `novos.txt`). O `aplicar.sh` recusa rodar de novo se o arquivo de teste novo já existir.
- **Testes:** a saída do ensaio (`C:\tmp\lorencia_promocao\testes_ensaio2_pacote.txt`) mostra 434 de 434 testes de jogo e 59 de 59 de rede.

## O que não conferi

- Não rodei `dotnet test`. Aplicar numa cópia gravaria em `pacote/guardado/`, e o pacote não podia ser alterado. O número 434/434 é do ensaio do autor.
- Não fiz teste ao vivo nem abri o Godot. Ficaram sem conferir:
  - o exportador com o patch;
  - o clique levando o herói até a Lumen e o Treinador;
  - o `Jogar.bat` abrindo a cidade nova.
- Não conferi o banco (quantos personagens estão em tile que virou parede).
- Não fiz carga nem medi desempenho (a cena antiga ainda carrega antes, de 5,8 para 7,4 s).

## Outros pontos para o Diretor

- **Arquivos fora do git:** há arquivos fora do git que o jogo novo carrega:
  - os `.import` do terreno, de `lorencia_nova_map.png`, da bigorna e dos braseiros (`??`);
  - texturas modificadas dos baús (`lor_bau_*.jpg`, `M`).

  Na máquina do Diretor o cache já existe, e o `Jogar.bat` deve abrir normalmente. Num clone novo, o editor precisa importar os arquivos antes. Isso não entra pelo pacote, e o commit da promoção não leva esses arquivos.
- **Ferramentas que trocam de cenário:** `medir_jogo_lorencia.gd`, `fotos_monstros.gd`, `medir_cenario.gd` e `fotos_hanzo_forja.gd` passam a medir a cidade nova sem a chave `--lorencia-nova`. Para medir a antiga, agora é preciso `--lorencia-antiga`. A documentação (#157, `MAPA_DO_CODIGO.md:60,64`) ainda diz que o `Jogar.bat` abre a antiga.
- **Falha silenciosa:** se `BuildNewLorencia` falhar (`Game.Map.cs:88-98`), o cliente volta em silêncio para o cenário antigo, só com um aviso no console, enquanto o servidor já usa a grade nova.

## Decisão estratégica necessária (categoria A: guarda da saída norte, #108)

- (a) Mover o guarda 5 para a cabeceira de fora da ponte norte, (131, 167), simétrico ao guarda 1 em (131, 88). Mexe numa posição do original.
- (b) Manter em (131, 148), sem guarda na saída norte.
- (c) Encolher a zona na ponte norte, para que o guarda volte a alcançar parte dela. Contraria a decisão C-3 ("pontes inteiras").

**Recomendo (a).** Pede trocar uma linha em `MonsterCatalog.cs:79`, retirar as duas exceções de teste e rodar de novo o sorteio das invasões e dos monstros perto dali.

Skills lidas: `revisar-codigo`, `revisar-seguranca`, `testes-automatizados` (carregadas no pedido); `competitive-pvp`, só a seção "Estado no projeto".
