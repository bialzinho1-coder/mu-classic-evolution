# Revisão de QA — "Selecionar personagem" (2026-12-09)

Revisão independente da entrega pedida pelo Diretor em 2026-12-09 ("trocar de personagem na mesma conta sem sair do jogo, como o select char do MU"). Sem commit; lida pelo `git diff` e pelos arquivos novos.

Skills lidas: `revisar-codigo`, `revisar-seguranca`, `testes-automatizados`, `server-authority-anticheat` (com `checklists/mensagem-nova.md`).

## Veredito

**Corrigir antes** — um defeito Importante no cliente (estado "fantasma" quando uma troca de mapa cruza o pedido de saída). O servidor está correto: não achei brecha nova de autoridade. Os demais achados são Menores.

## Testes

| Onde | Resultado |
|---|---|
| Cópia do servidor (`C:\tmp\selchar\Server`, conferida com `diff -rq` igual ao projeto, sem `bin`/`obj`) | Gameplay 464/464; Rede 69/69 |
| A mesma cópia com os 4 testes de QA adicionados | Rede 73/73 |
| Cópia do cliente (`C:\tmp\mu178\Client`, `Scripts` igual ao projeto, mais 5 ajudantes de teste próprios da cópia) | 0 erros (compilação incremental) |
| Sonda ao vivo | **Não rodada por mim**: no meio da revisão havia um Godot e um servidor do MU abertos; não toquei neles. Uma sonda de QA própria ficou compilada fora do projeto e não foi executada. |

## Achados

**[Importante — suspeita, lida no código, não reproduzida] `Client/Scripts/Game.SystemMenu.cs:113-114` (com `Game.Travel.cs:120`).**
Situação: o herói pisa num portão (ou usa `/move`, entra no Blood Castle/Devil Square, é puxado pelo Dark Lord) no fim da contagem. A contagem não trava nada; o pedido de viagem pega a vez na conexão antes do 1194. A resposta da viagem chama `ChangeMap`, que agenda `ReloadCurrentScene`; o 1194 sai em seguida e a resposta 1195 chega depois da recarga. Aí `!IsInstanceValid(this) || !IsInsideTree()` é verdadeiro e o método volta sem ir para a seleção.
Efeito: o servidor já largou o personagem, mas o cliente está numa cena de jogo nova, com o mesmo herói no mapa novo. Todo pedido é recusado com "Nenhum personagem ativo". Pedir "Selecionar personagem" de novo recebe a recusa "Nenhum personagem ativo" e volta a mostrar as escolhas, então só fechar o jogo resolve. Não há ganho para trapaça, só um cliente travado. A janela é de um vaivém de rede: curta no servidor local e maior pela internet.
O que deveria acontecer: com a saída aceita, ir para a seleção mesmo que a cena tenha mudado (trocar de cena pela árvore guardada antes do `await`, ou por um estático), e/ou recusar viagem e troca de mapa depois que a contagem acaba. Também convém tratar a recusa "sem personagem ativo" do 1195 como "já fora do mundo". Hoje ela vem com lista vazia: o servidor poderia mandar a lista da conta mesmo nesse caso.

**[Menor] `Tools/Lorencia/sonda_ao_vivo/Program.cs:507`.** No modo padrão ("tudo"), quando o `/move lorencia` falha, a sonda manda um 1020 de novo para repor a posição, com o personagem já no mundo. Agora esse 1020 é recusado, e `at` vira (0, 0) e estraga o resto do roteiro. Deveria sair (1194) antes, ou não depender desse atalho.

**[Menor] `Client/Scripts/Game.SystemMenu.cs:91-103` com `Game.cs:511` e `Game.Travel.cs:120`.** Uma troca de mapa durante a contagem (renascer em outro mapa, viagem) cria uma cena nova e a contagem some em silêncio, sem a linha "Seleção de personagem cancelada". O efeito é só visual: o jogador clica de novo.

**[Menor — anterior a esta entrega] `Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs:878-881`.** O `LoginRequest` é aceito com personagem no mundo e troca `session.AccountId`. Depois disso, o 1195 lista os personagens da outra conta, e o personagem ativo deixa de ser da conta da sessão. Exige as credenciais das duas contas, então não vaza nada. Mesmo assim contraria o que o comentário novo de `ConnectionSession.cs` promete ("a conta é a do login desta conexão e o personagem é o que entrou por ela"). Sugestão: recusar o login quando a conexão já está autenticada, ou pelo menos quando há personagem ativo.

**[Menor — anterior a esta entrega] `Client/Scripts/Game.cs:555-571` com `Game.SystemMenu.cs:48-55`.** Com uma janela de troca, guilda, amigos, loja pessoal ou castelo aberta, o Esc não fecha essa janela e também não abre o menu: ela conta como "aberta", mas o Esc só fecha loja, baú, Caos, mapa, opções, ficha e mochila. Só o botão "Menu" abre o menu nesse caso.

**[Menor] Testes.** Os 8 testes novos cobrem o `ConnectionSession` e o formato da resposta, e provam o que dizem. Faltam testes automatizados para o despacho: depois do 1194 as mensagens de jogo são recusadas; o 1020 é recusado com personagem no mundo; o 1195 traz só os personagens da conta da sessão (`LoginService.ListCharactersAsync` não tem teste nenhum). Hoje isso só é coberto pela sonda ao vivo. O projeto não tem teste de `GameTcpListener` nem de serviço com banco, uma limitação já registrada.

## Respostas pedidas

**a) Estado da conexão.** Comprovado pela leitura. O laço `ReadPacketsLoopAsync` lê um pacote, espera o manipulador terminar e só então lê o próximo: o processamento é **sequencial por conexão**, e o 1194 nunca corre junto com outro pedido da mesma conexão. Todos os ramos de jogo leem `session.ActiveCharacterId` no momento do despacho, e as variáveis (`characterId`, `trader`, `shopper`…) são locais a cada volta do laço. O `GameTcpListener` não tem campo por conexão além do `ConnectionSession`, e os serviços são indexados pelo id do personagem, sem cache por conexão. Só aceitam pedido sem personagem o login, a criação de conta, a criação de personagem, o 1020 e o 1194. Não há corrida entre `LeaveWorld` e um manipulador na mesma conexão. Entre conexões diferentes do mesmo personagem continua a P-01, que já existia.

**b) Duas presenças.** A entrega não piorou nada. Antes dela, um 1020 mandado com personagem no mundo **trocava o personagem ativo na hora** (o código antigo só conferia `AccountId`), e com duas conexões da mesma conta (P-01) as duas presenças já eram possíveis. Durante os ≤ 6 s, A não tem conexão: não aceita troca, party nem convite, então "party consigo mesmo" e "troca entre os dois" não acontecem. A loja pessoal de A segue visível até a presença vencer, e B poderia comprar dela; mover itens entre personagens da mesma conta o baú já permite. A continua atacável e ganha XP de party por até 6 s, exatamente como numa desconexão. Pior caso concreto: A, com PK, sai e B entra no mesmo lugar; A continua "presente" e atacável por até 6 s e depois some, o mesmo que fechar o jogo.

**c) Vazamento de estado.** No servidor, o baú volta a trancar: `WorldService.EnterWorldAsync` chama `vaultLocks.Lock(accountId)` a cada entrada (`WorldService.cs:33`), e a loja do personagem que entra é fechada. Recargas, buffs, HP, bloqueios e PK são por personagem; convites e sussurros são endereçados ao id do personagem, e B não aceita nada endereçado a A. No cliente, os avisos do `ServerConnection` são zerados no 1194 e `ForgetCharacterState` limpa os estáticos de mapa. Ficam `_siegeDefenders`/`_siegeAttackers`/`_csBarriers`, mas a próxima consulta do cerco os refaz e eles já sobreviviam a viagem e logout. **Pedido atrasado da cena antiga agindo pelo personagem NOVO: descartado pela leitura, não pela execução.** `_Process` e `_UnhandledInput` param com `_leavingWorld`, e os laços de consulta do mundo, chão, troca, guilda e eventos são contadores dentro do `_Process`. As continuações longas (`ReachImpactAsync`, até 2,5 s, e `ApplyOnlineHitAsync`) conferem `IsInstanceValid && IsInsideTree` antes de mandar algo, e os `CreateTimer` de dano só fazem efeito visual ou passam pelo `After`, que confere a cena. Um pedido disparado depois do 1194 (clique em janela no meio do vaivém) entra na fila depois dele e é recusado por falta de personagem. Para chegar depois do 1020 de B, ele precisaria esperar o jogador clicar na seleção, e não achei caminho assim.

**d) Fuga.** Sair pelo menu é igual a cair a conexão: a mesma função `LeaveWorld`, e o fim da conexão também não avisa o mundo. A contagem de 5 s existe só no cliente: um cliente alterado manda o 1194 na hora, o que equivale a fechar o jogo. Em nenhum dos casos listados (PK, legítima defesa, eventos, cerco, troca, loja, Caos, morto, invocação) o menu ficou melhor do que fechar o jogo, salvo na **velocidade de voltar**: sem reconectar nem digitar a senha, outro personagem entra em cerca de 1 s no ponto gravado dele. Isso é regra de jogo, listada abaixo para o Diretor.

**e) 1020 recusando quem está no mundo.** O cliente só chama o 1020 pela seleção e pela criação, sempre fora do mundo. A reconexão abre uma sessão nova. Nenhum teste dependia disso. Quebra apenas o modo "tudo" da sonda (achado Menor acima). E a recusa fecha a troca instantânea pelo 1020, que antes existia.

**f) `ListCharactersAsync`.** Filtra por `session.AccountId` e lê só nome, classe e nível, sem campo de outra conta. O pedido sem personagem não consulta o banco: o operador condicional só chama o serviço quando algo foi solto. Cada consulta ao banco exige antes um 1020, que também vai ao banco, então o par sair/entrar custa duas consultas e entra na falta de limite geral de taxa já registrada (P-10). A resposta tem no máximo 5 personagens.

**g) Cliente.** O Esc no chat é consumido pela caixa de texto (`Hud.cs:277-281`) e não abre o menu. Com item preso ao mouse, o Esc solta o item; com o mapa aberto, fecha o mapa; com o menu aberto, fecha o menu e cancela a contagem. Abrir o menu duas vezes e clicar duas vezes em "Selecionar personagem" não fazem nada a mais (há guardas). Com o herói morto, a contagem segue. Andar, atacar e levar golpe **não cancelam** a contagem (o jogo segue normal), mas uma troca de mapa a perde (Menor) ou deixa o cliente fantasma (Importante). Se a conexão cair, a resposta lança exceção e o cliente vai para o login. `GameSession.Characters` recebe a lista nova do servidor, com nível atual. Na seleção, "Criar" e "Voltar" da criação funcionam, porque `Connection` não é nulo (`CharacterCreate.cs:63`). Offline, o botão fica escondido e a contagem nem começa.

**h) Testes.** Os 8 testes provam o que dizem sobre `ConnectionSession` e o formato da resposta. Faltam os de despacho e o de `ListCharactersAsync` (achado Menor acima).

## Segurança

Nada novo que o servidor aceite sem validar. O 1194 não tem campos; personagem e conta vêm da sessão. Pendências já registradas, fora dos achados: P-01 (sessão única), P-10 (sem limite geral de taxa) e a fuga por desconexão de 6 s.

## Testes adicionados

`Server/tests/MuClassicEvolution.Server.Network.Tests/SelectCharacterQaTests.cs`, com 4 testes:
- sair não zera o limite de criação de conta (#134);
- sair não mexe na sequência de envio;
- 50 ciclos de entrar e sair mantêm um personagem por vez;
- sem conta, nem depois de sair dá para entrar.

## Não coberto

- A sonda ao vivo (havia jogo e servidor do MU abertos).
- O cliente rodando, incluindo a reprodução do estado fantasma.
- A ordem real da fila do `SemaphoreSlim` sob carga.
- O comportamento do `ToSignal` com a cena já liberada.
- A troca e a loja de A quando a presença vence (conferido só que a loja exige o dono presente).

## Decisão para o Diretor (regra de jogo, não defeito)

Hoje a contagem de 5 s é só visual: o servidor aceita a saída a qualquer momento, inclusive em luta, com PK, em evento ou no cerco, e o personagem que saiu fica atacável por até 6 s, como numa desconexão. Alternativas:

1. **Manter assim**, igual a fechar o jogo.
2. **O servidor recusar a saída em combate**: por exemplo, até N s depois de atacar ou ser atacado por jogador, ou durante legítima defesa ou cerco. Muda o que o jogador sente e não impede fechar o jogo.
3. **Tirar o personagem do mundo na hora** (presença, troca, loja) na saída e na desconexão. Isso muda a fuga por desconexão.

Recomendação de QA: manter a opção 1 agora. A opção 2 só faz sentido junto com uma regra para a desconexão em combate, senão basta fechar o jogo. Também falta confirmar se o original cancela a contagem ao andar ou atacar: hoje ela não cancela. Recomendação não é aprovação.

## Depois da revisão

Acrescentado pelo registro da decisão #192, em 2026-12-09. O texto acima é do QA e não foi alterado.

- **Importante (estado "fantasma"), corrigido:** a ida para a seleção usa a árvore de cenas guardada antes do pedido (`Game.SystemMenu.cs`, `LeaveToCharacterSelectAsync`), então acontece mesmo que a cena tenha sido recriada no meio. Rede de segurança: o 1195 traz a lista da conta também na recusa "Nenhum personagem ativo" (`GameTcpListener.HandleLeaveWorldRequestAsync`); sem lista, o cliente volta ao login. Durante a contagem e com a saída em voo, portão, `/move` e entrada em Blood Castle, Devil Square e Chaos Castle ficam bloqueados com aviso.
- **Menor, contagem perdida numa troca de mapa:** se o servidor troca o mapa no meio, a contagem é cancelada com aviso.
- **Menor, login com personagem no mundo:** o login passou a ser recusado nesse caso (`ConnectionSession.LoginProblem`).
- **Menor, testes de despacho:** entrou `SelectCharacterDispatchTests.cs`.
- **Testes depois das correções** (cópias fora do projeto, o jogo do Diretor estava aberto): 464 de 464 de jogo e 75 de 75 de rede; cliente com 0 erros e os 5 avisos antigos.
- **Sonda ao vivo:** o modo `selchar` passou inteiro ANTES das correções; **depois das correções não rodou**. Nada de tela foi visto, e a corrida entre troca de mapa e saída não foi reproduzida.
- **Continua aberto:** o Esc com as janelas de troca, guilda, amigos, loja pessoal e castelo; P-10; a regra da saída em combate, para o Diretor.
