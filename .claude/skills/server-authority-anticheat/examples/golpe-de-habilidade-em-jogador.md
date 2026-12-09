# Exemplo — uma habilidade em outro jogador, do pacote ao dano

> Caso trabalhado com o código conferido em 2026-12-09. Objetivo: listar cada coisa que o servidor confere e cada coisa em que ele ainda acredita no cliente. O que foi lido e não reproduzido está marcado **a confirmar**. Não é proposta de correção: os furos ligados a decisões aprovadas (H-11, H-12, #186) esperam o Diretor. Caminhos: `H/` = `Server/src/MuClassicEvolution.Server.Host/`, `N/` = `Server/src/MuClassicEvolution.Server.Network/`, `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `C/` = `Client/Scripts/`.

Cenário: um Dark Knight usa um golpe de arma (ex.: Estocada) num jogador fora da cidade, no mundo aberto.

## Passo a passo

| # | Onde | O que acontece | Confere | Acredita no cliente |
|---|---|---|---|---|
| 1 | `C/Network/ServerConnection.cs:597` | O cliente manda `UseSkillOnPlayerRequest` com **só** o id da habilidade e o nome do alvo | — | — |
| 2 | `N/GameTcpListener.cs:169-180` | Lê o cabeçalho, decifra com a sequência do próprio pacote. **Sequência não conferida**, apesar de `Documentation/PROTOCOL.md:36`: divergência do protocolo, que serve a quem está na rede (ver abaixo), não ao jogador | Autenticidade da cifra | **Sem limite de taxa** (P-10) |
| 3 | `N/GameTcpListener.cs:502-505,745-761` | Roteia; o personagem vem da sessão (`ActiveCharacterId`, definido no `EnterWorld`, `:803`, e solto só por `LeaveWorld`, `:154`, #192) | Identidade pela conexão, nunca pelo pacote | **Mesma conta/personagem em duas conexões** é aceita (P-01; `H/WorldService.cs:17-39` não confere se já está no mundo) |
| 4 | `H/SkillService.cs:539-541,485-487` | Habilidade existe; não é buff, de aliado nem de área (área em jogador vai por outro caminho, com Ctrl, `N/GameTcpListener.cs:725,734`) | Tipo de habilidade | — |
| 5 | `H/SkillService.cs:488-491` | Lê atacante (pela sessão) e alvo (pelo nome) no banco | Alvo existe | — |
| 6 | `H/SkillService.cs:492` → `H/WorldPvpService.cs:33-48` | `Problem`: não é ele mesmo; os dois presentes; nenhum caído; mesmo mapa; nenhum na cidade; Chaos Castle começado; não é da party; não é Blood Castle/Devil Square; não é aliado no cerco; **distância ≤ 70 unidades (8,4 m)** (`H/MonsterWorld.cs:10`) | Estado e regras de onde há PvP; distância com a posição em memória | **As duas posições** vêm do movimento, validado só por 50 unidades por pedido, sem tempo, parede, portão nem controle (`H/WorldService.cs:15,65-74`; P-11, H-11, H-12). **Alcance do golpe de arma**: o servidor aceita 70; o de 2–3 casas (2,4–3,6 m) está só no cliente (`P/ClassicSkills.cs:58-63` usado só em `C/Game.Skills.cs:25`; #186). **Linha de visão**: não conferida |
| 7 | `H/SkillService.cs:68` | Atordoado ou confuso não age | Controle no atacante | — |
| 8 | `H/SkillService.cs:73-108` | Habilidade da classe, aprendida, golpe de arma só com a arma certa e com a opção Skill, Defesa só com escudo, tipo implementado | Requisitos | — |
| 9 | `H/SkillService.cs:110-145` | Nível, atributo, arco e flecha (elfa), cavalo (Terremoto) | Requisitos | — |
| 10 | `H/SkillService.cs:147-161` | Mana e AG suficientes (lidos dos registros em memória) | Recurso | — |
| 11 | `H/SkillService.cs:165` → `H/SkillCooldownRegistry.cs:15-26` | Recarga da habilidade: confere e grava em dois passos | Tempo desde o último uso desta habilidade | **Não atômico**: duas conexões com o mesmo personagem podem passar juntas (a confirmar). Uma conexão só é processada em série, então o cliente normal não consegue |
| 12 | `H/SkillService.cs:170-206` | Ataque calculado no servidor (arma sorteada, físico/mágico, multiplicador, Combo, opções); gasta a arma e a flecha; consome mana e AG | Todo número do golpe | Nada. Observação: o retorno de `manaRegistry.TryConsume` é ignorado (`:188`) — sob duas conexões, a mana pode não bastar para os dois (a confirmar) |
| 13 | `H/SkillService.cs:495` | + dano fixo de buff | — | — (falta de buffs de dano no PvP é H-10, divergência de regra, fora deste exemplo) |
| 14 | `H/WorldPvpService.cs:82-125` | Defesa do alvo, esquiva, bloqueio, dano, crítico, Excelente, asas, cavalo, −4%, Defesa, Barreira de Alma, reflexo, SD, teto de 40%, HP | Tudo | Nada: o servidor não espera o cliente do alvo para aplicar o dano (`:127`) |
| 15 | `H/WorldPvpService.cs:127-169` | Aviso ao alvo; reflexo; se morreu: renascer, penalidade, PK, guerra, hostilidade; grava | Tudo | — (corrida na gravação do alvo: `database-persistence`) |
| 16 | `H/SkillService.cs:497,502-510` | Gelo deixa lento; Flecha de Gelo congela; Veneno | Teto e imunidade do controle (`H/ActiveControlRegistry.cs:28-45`) | **O alvo controlado continua andando para o servidor** (H-11: `H/WorldService.cs:42-83` não olha controle) — o cliente do alvo é quem decide parar |
| 17 | `N/GameTcpListener.cs:764-765` | Resposta com sucesso, mensagem, dano e se derrubou | — | — |

## O que o servidor confere (resumo)

Identidade pela conexão; onde há PvP; estado (caído, atordoado, cidade, evento, party, aliança); requisitos da habilidade; recurso; recarga por habilidade; todo o cálculo de dano, defesa, SD, morte e PK.

## Em que ele acredita no cliente (resumo)

1. **Posição** dos dois (sem tempo, parede, portão, controle) — P-11, H-11, H-12.
2. **Alcance curto do golpe de arma** — #186.
3. **Que haverá uma só conexão por personagem** — P-01 (e daí a recarga e a mana não atômicas).
4. **Ritmo de pedidos** — sem limite de taxa (P-10); só a recarga limita.
5. **Trava de animação**: o dano sai na chegada do pedido; o tempo do golpe é do cliente (Hipótese de impacto: um cliente alterado encadeia habilidades diferentes sem esperar a animação, limitado só pelas recargas de cada uma; a confirmar).

Fora desta lista, porque não é confiança no cliente: a **sequência não conferida** (divergência com `PROTOCOL.md:36`) só ajuda quem está no meio da rede e repete um pacote capturado na mesma sessão. O jogador trapaceiro já tem as chaves e pode mandar um pedido novo quando quiser; contra ele, o que protege é a idempotência das operações de valor (`database-persistence`) — neste caminho, um golpe repetido continua limitado pela recarga.

Observação para conferir com a #106 antes de chamar de defeito: a lentidão aumenta a recarga do ataque normal (`H/WorldPvpService.cs:66`), mas não entra na recarga da habilidade (`H/SkillService.cs:165`).

## Testes que provariam cada item (nenhum foi rodado)

| Item | Teste | Resultado esperado hoje (a confirmar) |
|---|---|---|
| 1 | Cliente de teste manda 20 movimentos de 50 unidades em 1 s | Todos aceitos (1.000 unidades/s contra ~37,5 legítimas) |
| 1 | Movimento do alvo durante congelamento | Aceito |
| 2 | Estocada a 60 unidades | Aceita, com dano |
| 3 | Duas conexões, mesmo personagem, mesma habilidade em paralelo × 10.000 | Algumas passam as duas |
| 4 | 100 pedidos de habilidade por segundo de habilidades diferentes | Só as recargas recusam; nenhum limite de taxa |
| Protocolo (rede) | Reenviar o mesmo pacote cifrado na mesma sessão, como faria quem está no meio da rede | Processado de novo |

Os testes de regra entram em `Server/tests/MuClassicEvolution.Server.Gameplay.Tests` (`testes-automatizados`); os de pacote forjado precisam de um cliente de teste que fale o protocolo, fora do servidor do Diretor (`pvp-playtesting` para o ambiente).

## Encaminhamento

- Itens 1 e 2 tocam decisões aprovadas (#28 com pendência, #103, #106, #186): **decisão do Diretor** sobre como fazer valer (correção de posição muda a sensação do jogo).
- Item 3 (sessão única, P-01): **categoria A hoje**. Recusar o segundo login como no original seria B (`Documentation/Reports/2026-12-05_teste_central_de_comando.md:70`), mas a regra do original não foi confirmada e a escolha (recusar o novo × derrubar o antigo) muda o que o jogador sente; na dúvida entre duas categorias vale a mais alta (`Documentation/Workflows/GOVERNANCA.md` §2). Vira B quando a recusa como no original for confirmada.
- Item 4 e a divergência do protocolo (P-10, `PROTOCOL.md:36`) são integridade técnica: **B** do Game Director, com teste que falha antes.
- Item 5: pergunta de design (o golpe tem duração no servidor?) → `combat-design`.
