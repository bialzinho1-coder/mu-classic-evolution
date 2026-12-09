# Zen no chão — revisão independente de QA e segurança

Data: 2026-12-09. Skills lidas: `revisar-codigo`, `revisar-seguranca`, `testes-automatizados`, `server-authority-anticheat`, `database-persistence`.
Escopo: `ZenDropRules.cs` (novo), `ItemCatalog.cs`, `GroundItemRegistry.cs`, `ItemService.cs`, `CombatService.cs`, `SkillService.cs`, `MonsterService.cs`, `Game.Ground.cs` (novo), a parte de Zen do `Game.cs`, `InventoryBackend.cs`, os dois arquivos de teste novos e o modo `zen` da sonda. As mudanças das entregas de Lorencia (#189) e das armas (#190) não foram revisadas.

## Veredito

**Aprovado com ressalvas.** Não achei caminho que duplique Zen, que crie Zen do nada ou que derrube servidor ou cliente. A regra do Diretor está implementada nos cinco pontos de abate (golpe, habilidade única, habilidade em área, corvo, laço dos monstros). As ressalvas são uma janela de perda (não de duplicação) na divisão da party, testes que faltam no serviço que credita, e detalhes de cliente.

## Testes rodados por mim

- `dotnet test Server/MuClassicEvolution.Server.slnx` com o servidor desligado: **Gameplay 468/468** (454 da entrega + 14 meus), **Network 61/61**, 0 falhas.
- `dotnet build` do cliente: 0 erros, 0 avisos (compilação incremental).
- Teste ao vivo (sonda própria, fora do repositório, mesmo `ServerConnection` do cliente), 220 abates em Lorencia com o personagem de teste veterano:
  - classificação pelo valor que o servidor devolve no abate (`ZenGained`) e pelos itens novos no chão: **só item 15, só Zen 99, nada 106, item e Zen 0**; fração de Zen entre os abates sem item = **0,483** (n = 205; intervalo de 95% ≈ ±0,07). Nenhuma divergência entre o Zen do abate e a pilha que apareceu.
  - Zen caído 21.804 = Zen pego 21.804 = diferença do saldo no banco.
  - **Pegada dupla**: duas conexões do mesmo personagem pedindo a mesma pilha ao mesmo tempo → uma aceita, uma recusada, ganho = exatamente a pilha.
- Servidor desligado para os testes e religado em modo de desenvolvimento, janela escondida, porta 55901 conferida.
- O que mudou no banco: o personagem veterano de teste ganhou 21.804 Zen e a XP de 220 abates; voltou à posição de partida. Nenhuma conta, personagem ou item criado.

## Achados

Nenhum grave.

| Gravidade | Onde | Situação | Efeito | Deveria |
|---|---|---|---|---|
| M | `ItemService.cs:146-153` | Party: A pega a pilha e o servidor soma a parte de B na conexão de A; ao mesmo tempo B compra na loja (`ShopService.cs:59`), confirma troca (`TradeService.cs:229-230`), mexe no baú (`VaultService.cs:165`) ou viaja (`WorldService.cs:101`). Esses caminhos leem o Zen de B, calculam e gravam o valor absoluto. | Se a leitura de B veio antes da soma e a gravação depois, a parte de B some (perda, não duplicação). Lido no código, não reproduzido. | Os outros escritores de `Characters.Zen` gravarem por soma relativa ou com token de concorrência (P-02). Antes da entrega não havia crédito de Zen vindo da conexão de outro personagem fora da troca e da loja pessoal; o resto do quadro **melhorou** (o abate deixou de gravar o Zen absoluto). |
| M | testes | Nenhum teste exercita `PickUpZenAsync` (crédito, devolução ao chão quando a gravação falha, reversão da transação da party) nem garante que os cinco pontos de abate deixaram de somar Zen no personagem. | Uma regressão que volte a somar no abate, ou que tire o `Restore`, passa na suíte. | Teste com PostgreSQL de verdade (P-09) ou ao menos um teste de serviço; até lá, a sonda é a única prova. |
| M (não medido) | `GroundItemRegistry.cs:66-80,152-157` | A cada lista do chão (cliente pede a cada 3 s e depois de cada abate com Zen) o servidor percorre **todas** as entradas de **todos** os mapas, sob uma trava única, e a limpeza das vencidas faz o mesmo. Com Zen em ~47% dos abates há ~15× mais entradas que antes. Sem teto por mapa. | Custo O(N) por pedido; com muitos jogadores e habilidades de área pode virar disputa pela trava. | Medir com carga antes do teste com muitos jogadores; índice por mapa se precisar. |
| P | `Game.cs:1199-1201` | Em party, A pega uma pilha de 192 e fica com 96. | O log mostra a mensagem do servidor ("ficou com 96") e, em dourado, "+192 Zen". | Dourado com a parte recebida, ou só a mensagem do servidor. |
| P | `Game.Ground.cs:28-51` | Segurando espaço perto de uma pilha reservada a outro (o cliente não sabe da reserva), o herói anda até ela, é recusado, ignora 3 s e volta. Se `_inventoryBusy` estiver ocupado, a pilha também é marcada como recusada (`Game.cs:1121,1200`). | Herói puxado a cada 3 s em lugar cheio; pilha própria pulada por 3 s. | Mandar a reserva na lista, ou marcar recusa só com resposta do servidor. |
| P | `Game.Ground.cs:19` e `SkillService.cs:51-53` | Habilidade alcança 70 unidades (8,4 m); a barra de espaço procura até 8 m. | Pilha de abate no limite do alcance não é achada pela tecla (o clique funciona). | Igualar ao alcance de habilidade ou documentar. |
| P | `InventoryBackend.cs:146-151` | Offline as pilhas (como os itens, já antes) nunca somem. | Em sessão offline longa acumulam nós na cena. | Prazo também offline. |
| P | `ItemService.cs:152` | Membro com parte calculada cujo registro não existe mais (`updated == 0`) | A parte some em silêncio; o total pago fica menor que a pilha. Caso quase impossível. | Somar a parte a quem pegou. |
| P | `ZenDropTests.cs` (`Roll_SameSeed_SameItemsAsTheOldOrder`) | O nome diz "mesma ordem de antes", mas antes o Zen era sorteado antes dos itens. | O teste prova que `Roll` chama os três sorteios nessa ordem, não que compara com o código antigo. A chance dos itens não mudou (ver c). | Renomear. |

## Respostas, ponto a ponto

**a) Duplicação e perda.** Duas pegadas simultâneas: a retirada é feita sob a trava do registro (`GroundItemRegistry.cs:99-117`), então só uma passa; comprovado ao vivo com duas conexões do mesmo personagem e no teste de 8 linhas de execução. Crédito: `Zen = Zen + parte` numa instrução (`ItemService.cs:150-151`); com party, tudo numa transação: falha em qualquer membro → nada gravado e a pilha volta (`ItemService.cs:156-160`). Os outros caminhos (loja, troca, baú, morte, loja pessoal, viagem, guilda) ainda gravam o valor absoluto lido antes: podem **apagar** um crédito feito entre a leitura e a gravação deles (perda, não duplicação). Em relação a antes **melhorou**: o abate gravava o Zen absoluto e podia apagar o Zen recebido numa troca (duplicação); agora o abate não toca no Zen. Janela nova: a parte da party é creditada pela conexão de outro personagem (achado M). `Restore` devolve o mesmo registro: mesma reserva, mesmo `DroppedAt`, some 2 min depois do abate e não da devolução (teste meu). Desconexão: o cancelamento lança exceção dentro do `try` e a pilha volta; sem party é uma instrução só. Suspeita não reproduzida: se o cancelamento chegar depois de a instrução ter gravado (ou o `Commit` falhar depois de confirmado no banco), o Zen fica creditado e a pilha volta (duplicação de uma pilha). Pede teste com banco de verdade.

**b) Validações do 1128.** O personagem vem da conexão; posição, mapa e distância (25 unidades) vêm do banco; a reserva é conferida no servidor; o cliente manda só o id da pilha, sem quantia. Morto: não há checagem (igual ao item; ao morrer o personagem vai para a cidade, longe da pilha). Zona segura, troca ou loja aberta: pega, e só aumenta o Zen, então não quebra a troca. Zero ou negativo: `DropZen` não cria. Acima de `int`: a quantidade é limitada e o pagamento usa o `long` (teste meu). Modelo −1: nenhum pedido do cliente leva modelo de item, salvo a compra na loja do NPC, que procura no catálogo do NPC; pegar uma pilha nunca cria item no banco, então largar, mover, vender, baú, troca e loja pessoal nunca veem −1. Não achei como o cliente quebrar algo ou ganhar com −1.

**c) O sorteio.** A ordem mudou (antes: Zen, depois invasão, missão, drop comum; agora os itens e depois o Zen), mas cada chamada a `Random` é independente: **a chance dos itens não mudou**. Medido ao vivo: 15 de 220 com item (6,8%, esperado ~6–7%). Item de missão: 0,1% por abate (`QuestRules.cs:38`); quem está em missão perde Zen em 0,05% dos abates: desprezível. Os 65% do implementador são acaso (24 de 37: p ≈ 0,07; contando pela lista nova do chão). Ao vivo, contando pelo `ZenGained` do servidor: **48,3% em 205 abates sem item**, zero divergências. Os cinco pontos chamam o mesmo `ZenDropRules.Roll`, e meu teste com 20 mil sementes por nível dá 48–52% em todos os níveis.

**d) Eventos.** Devil Square (mapas 120–125): monstro não deixa Zen, os itens continuam e o prêmio do fim (`DevilSquareService.cs:184`) não mudou. Blood Castle: monstros, portão e estátua seguem a regra geral (Zen ou item); a Arma do Arcanjo sai pela regra do evento (`BloodCastleService.cs:247`), fora do sorteio. Chaos Castle: regra geral, e a joia da contagem de abates sai pela regra do evento (`ChaosCastleService.cs:193`); nesses abates o Zen também pode cair.

**e) Party.** Quem conta é `MonsterWorld.PartyEligible`, a mesma função da XP: conectado, vivo, no mapa e a até 300 unidades de **quem pegou**. A zona segura não é considerada (nem na XP). A proporção é por nível, como a XP (`PartyRegistry.cs:132-139`), sem o bônus de party. A reserva estendida vale só para Zen (teste da entrega e teste meu). Entrar na party depois do abate abre a reserva: é o que "à party dele" diz; quem matou recebe a parte se estiver a até 300 unidades de quem pegou, senão fica sem nada. Convite forçado não existe: o convite precisa ser aceito. Caso com números: nível 10 + nível 400, pilha de 1000 → o de nível 10 fica com 25, o de nível 400 com 975, quem quer que pegue. A XP faz o mesmo. Não é furo técnico; é regra para o Diretor (abaixo).

**f) Lista do chão.** A lista é ordenada pela distância, depois pela hora; vai até 450 unidades e no máximo 300 entradas. O custo é O(todas as entradas do servidor) por pedido (achado M). As vencidas são removidas em qualquer lista ou pegada de **qualquer** mapa (limpeza global; teste meu), então não vaza se um mapa ficar vazio, desde que alguém no servidor liste. Não há teto por mapa. Pacote: 41 bytes + nome por entrada; com 300 nomes de 60 caracteres acentuados ≈ 49 KB, abaixo de 65.535 (teste da entrega).

**g) Cliente.** O item comum ficou igual ao trecho removido (só o `_icon` passou a aceitar nulo). Espaço: não age com chat aberto, com campo de texto em foco nem com o herói morto; age com janela aberta (loja, troca, baú). Botões criados por `UiStyle.Button` não recebem foco; os únicos focáveis no jogo são os quadrados de cor do emblema, onde repetir o clique não faz mal. A tela de seleção é outra cena. Um pedido por vez: sim (`_pickupInFlight` e `_pickupTarget`). Texto do abate: "+N XP. 1.234 Zen no chão." no servidor e no cliente. Offline: Zen só se não saiu item, 50%, e a pegada tira a pilha antes de somar, então não cria Zen do nada; a chance de item offline (35%) já era diferente.

**h) Fora do pedido.** Os monstros andam pela grade de obstáculos, então o ponto da morte é livre. Os itens se espalham até ±4 unidades (0,5 m) e a pegada alcança 25 unidades (3 m): dá para pegar de uma célula livre ao lado. O servidor não usa parede para o jogador (H-12), então nada fica inalcançável para ele. No cliente, o herói precisa contornar o obstáculo, e a pilha de um abate a 8,4 m fica fora da barra de espaço (P). Não achei pilha em lugar onde ninguém chega.

**i) Testes.** Os 21 da entrega passam e a maioria falharia com a regra errada: a fração de 50% com 40 mil abates, nunca os dois, Devil Square, reserva de party só para Zen, pegada concorrente no registro, divisão somando exatamente a pilha, 450/300. Fracos: o de "mesma ordem" (P) e nenhum no serviço que credita (M). Acrescentei 14 em `ZenDropQaTests.cs`: devolução com reserva e prazo, devolução de pilha vencida, teto de `int`, posição presa ao mapa, reserva com a party de quem pegou, limpeza global, divisão 10 × 400, divisão com lista duplicada ou sem quem pegou, pilha enorme sem estouro, Red Dragon nunca deixa Zen, fração 50% em cinco níveis com missão ativa.

## Não verificado

- Crédito e transação com o banco falhando de verdade (sem teste de banco); cancelamento depois do `Commit`.
- Corrida real entre a divisão da party e a loja ou troca do membro: lida, não reproduzida.
- Carga: lista do chão com milhares de pilhas e muitos jogadores.
- Cliente na tela: espaço, moedas, rótulo (o Godot não foi aberto, por instrução).
- Devil Square, Blood Castle e Chaos Castle ao vivo: só leitura de código e teste de regra.
- Fora do escopo: o personagem veterano de teste entra numa célula marcada como parede na Lorencia nova. É posição salva por roteiros anteriores; vale a equipe de Lorencia conferir.

## Para o Diretor (regra de jogo, não defeito)

1. **Divisão por nível ou por igual.** Ele disse "dividir"; a equipe escolheu a proporção da XP. Com níveis muito diferentes o de nível baixo fica com quase nada (10 + 400: 25 de 1000). Alternativas: (a) por nível, como está; (b) por igual entre quem está perto; (c) cada um fica com o que pega, sem divisão. Recomendo **(b)**: Zen é moeda, não progresso, e dividir por igual é o que o jogador entende como "dividir". Recomendação não é aprovação.
2. **Reserva aberta para quem entra na party depois do abate**, e o membro que pegou fica com tudo se quem matou estiver a mais de 36 m. Alternativa: congelar a party no momento do abate. Recomendo deixar como está e observar.
3. **Membro na zona segura recebe a parte** (a XP faz o mesmo). Recomendo manter igual à XP.
4. Informativo: monstros que sempre deixam item (invasão dourada, Red Dragon) **deixaram de dar Zen** por causa de "Zen ou item"; a renda de Zen por abate caiu para ~47% da anterior (50% de ~93%).

## Depois da revisão

Acrescentado pelo registro da decisão #191, em 2026-12-09. O texto acima é do QA e não foi alterado; ele foi escrito antes das correções e antes de a divisão em grupo sair.

- **Divisão em grupo retirada pelo Diretor:** "Não precisa colocar pra dividir não na parte fica com que pegar o zen" (`DECISOES_DO_DIRETOR.md`). A pilha fica inteira com quem pegar, e a reserva de 15 s volta a ser só de quem matou, igual ao item. Com isso deixam de existir o achado M da party (crédito da parte de outro membro pela conexão de quem pegou), o achado P do log "+192" contra "ficou com 96", o P da parte perdida com `updated == 0` e as perguntas 1 a 3 "Para o Diretor".
- **Pagamento em dobro por cancelamento:** a suspeita do item a) procedia e foi corrigida. `PickUpZenAsync` não usa mais o cancelamento da conexão; a pilha só volta ao chão se a gravação não foi confirmada (`ItemService.cs:140`).
- **Lista do chão (achado M de desempenho):** o registro passou a guardar o chão por mapa; cada pedido olha só o mapa do personagem, até 450 unidades e no máximo 300 entradas (`GroundItemRegistry.ListNear`), e a limpeza de todos os mapas roda no máximo uma vez por segundo (o mapa pedido é limpo sempre); teto de 2.000 pilhas de Zen por mapa (`MaxZenPilesPerMap`), que nunca descarta item. A trava continua única e a carga continua não medida.
- **Barra de espaço:** alcance de 8,4 m, igual ao da habilidade (`Game.Ground.cs:22`), como o achado P pedia.
- **Testes depois das correções:** 456 de 456 de jogo e 61 de 61 de rede; cliente com 0 erros e os 5 avisos antigos.
- **Sonda depois das correções** (40 abates): 3 com item, 17 com Zen, 20 sem nada, 0 com os dois; a reserva recusou outra conta e o colega de party antes dos 15 s; a pilha sumiu em 121 s; em party, quem pegou ficou com tudo (333) e o outro com 0.
- **Continua aberto:** o teste de serviço de `PickUpZenAsync` e dos cinco pontos de abate (P-09); os outros caminhos que gravam Zen com valor lido antes (P-02); nada de tela foi visto.
