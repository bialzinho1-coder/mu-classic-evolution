# Economia de MMORPG — fundamentos

Leia ao medir inflação ou concentração, ao avaliar um mercado novo ou ao responder a duplicação. Métodos e casos da pesquisa `Documentation/Research/Competitivo/04_economia_monetizacao_retencao` (citada como 04 [n]); o que é do projeto foi conferido em 2026-12-09.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir |
|---|---|---|
| Torneira | Fluxo que cria Zen ou item | Soma por origem por dia (04, 3a) |
| Sumidouro | Fluxo que destrói Zen ou item | Soma por destino por dia |
| Transferência | Fluxo que só muda de dono (troca, loja, imposto, cofre) | Não muda a massa; muda a distribuição |
| Massa monetária ativa | Zen em personagens e baús de contas ativas | Soma diária (04 [2]) |
| Moeda por jogador por dia | Zen criado por jogador ativo por dia | Por faixa de nível (04 [54]) |
| Índice de preços | Preço mediano de uma cesta (Bless, Soul, Chaos, item +9) entre jogadores | Exige registro de troca e loja com valor (04 [2][79]) |
| Concentração | Gini do Zen e dos itens valiosos | Gini semanal (04 [79]) |
| Velocidade | Quantas vezes o Zen troca de mão por período | Volume de troca ÷ massa |
| Anomalia | Fluxo fora do padrão (Zen sem origem, item repetido, conta nova rica) | Regras de alerta (04 [8][59]) |

## 2. Sinais de inflação

Massa crescendo mais rápido que jogadores ativos; preço de joia entre jogadores acima do piso de NPC e subindo por semanas; novatos sem conseguir comprar itens de entrada; recompensas de Zen perdendo valor percebido (04, 3a).

## 3. Mercados (04, 2b)

Troca direta e loja pessoal (o que o projeto tem, #95 e #96), mercado central e leilão (não aprovados). Mercado central aumenta a velocidade e a transparência de preço, e também a eficiência de quem lucra com revenda e bot. Qualquer um deles é **categoria A**.

## 4. Roteiro de resposta a duplicação (04, 4b)

| Etapa | O que fazer | Skill |
|---|---|---|
| 1 Conter | Fechar o caminho (desligar troca ou loja, se preciso) e preservar registros | `live-operations` |
| 2 Medir | Rastrear itens e Zen criados; quem recebeu, em quantos saltos | `database-persistence`, `telemetry-analytics` |
| 3 Remover | Apagar o que foi criado e o que dele derivou; decidir sobre quem recebeu de boa-fé | `live-operations` (decisão do Diretor) |
| 4 Comunicar | Dizer o que houve e o que foi feito | `live-operations` |
| 5 Prevenir | Corrigir a causa (transação, concorrência), teste que reproduz | `database-persistence`, `revisar-seguranca` |

Hoje o passo 2 é quase impossível: não há identificador único de item com histórico nem registro de troca em banco (só `ILogger`).

## 5. Bots e venda por dinheiro real (04, 2d e 4c)

Bot gera Zen e itens pelas torneiras automáticas (abate) e os escoa pela troca. Restringir a troca para todos tende a ser antipadrão (**Hipótese**: o único caso, RuneScape 2007–2011, vem de fontes lidas só pelo trecho: troca livre removida e devolvida por referendo, 04 [61][62] (trecho)). Preferir detecção (padrão de abate, contas que só entregam), punição gradual e transparência.

## 6. Padrões e antipadrões

- **Padrão — par torneira/sumidouro em toda recompensa nova** (04, 5).
- **Padrão — sumidouro desejável** (aprimoramento, conserto, cosmético de Zen) em vez de taxa punitiva (04, 2a).
- **Antipadrão — moeda paga trocável por moeda do jogo**: vira venda de poder (04 [54][55] (trecho: [55])); ver `game-monetization`.
- **Antipadrão — restrição dura de troca contra bot** (**Hipótese**; 04 [61][62] (trecho)).
- **Antipadrão — staff com acesso de criar item sem registro** (04, 4e).

## 7. Recompensas competitivas: valor e concentração

**Definição operacional:** tudo o que um jogador ou guilda recebe **por vencer outro jogador ou guilda** (ou por ficar à frente num placar), em Zen, item, joia, XP ou direito. Diferente da recompensa de PvE: aqui o ganho de um é, direta ou indiretamente, a perda do outro, e por isso pode se concentrar.

**Como medir (nada disso é medido hoje: só `ILogger`):**
- **Valor por evento**: Zen + itens e joias convertidos pelo piso de NPC (`ShopCatalog.cs:191-193,213-218`) + XP, por ocorrência; e por hora de participação.
- **Valor por guilda e por jogador**: soma por semana; separar o que é **torneira** (criado do nada: joia, XP, Zen do prêmio) do que é **transferência** (imposto que vai ao cofre, item que cai do PK).
- **Concentração**: parcela do valor total da semana que vai às N maiores guildas ou jogadores (ex.: 1, 3, 10); Gini das recompensas competitivas; donos distintos por mês (mesmos métodos da §1).
- **Inflação**: recompensa competitiva que é torneira soma na massa (§2); medir a fração dela na criação total de Zen e de joias.
- **Monopólio**: a mesma guilda recebendo a maior parcela por muitos ciclos; a recompensa que vira poder de combate (joia de aprimoramento, Zen) realimenta a vitória seguinte (antipadrão A4 da pesquisa 01, em `castle-siege`).

**O que existe hoje (conferido em 2026-12-09):**

| Recompensa | Quem recebe | Tipo | Onde |
|---|---|---|---|
| Imposto de 0 a 3% nas lojas de NPC e na máquina do Caos, para o cofre do castelo (zero durante o cerco) | Aliança dona, pelo lorde | Transferência | `CastleSiegeRules.cs:48-56`; `ShopService.cs:60`; `ItemService.cs:166`; `CastleSiegeService.cs:328-335` |
| Saque do cofre, até 50 milhões por vez | Lorde | Transferência (sai do cofre) | `CastleSiegeService.cs:358-364` |
| Lord Mix: 3 joias sorteadas por dia | Lorde | Torneira (joia) | `CastleSiegeRules.cs:51-53`; `CastleSiegeService.cs:365` em diante |
| Chaos Castle: vencedor leva XP, 2× a taxa de entrada e 90% de chance de uma joia | Último vivo | Zen: parte das taxas volta (sumidouro líquido); joia e XP: torneira | `ChaosCastleRules.cs:26,37-41`; `ChaosCastleService.cs:226-237` |
| Blood Castle: XP e Zen de vencedor (party de quem entrega a arma) e de perdedor; sem PvP | Grupo vencedor | Torneira | `BloodCastleRules.cs:8,42`; `BloodCastleService.cs:280-298` |
| Devil Square: XP e Zen por faixa do ranking; sem PvP | Melhores do placar | Torneira | `DevilSquareRules.cs:33,65-71`; `DevilSquareService.cs:182` |
| Item que cai do PK (20% ou 40% de chance por degrau) | Quem pega no chão | Transferência | `PkRules.cs:85`; `WorldPvpService.cs:187-196` |
| Guerra de guildas e pontuação de guilda | — | Sem prêmio: só placar; a pontuação #19 nunca é escrita | `GuildWarService.cs` (sem Zen nem item); `guild-territorial-warfare` |

Invasões e loot de boss ficam em `world-bosses-events` (último golpe, sem PvP obrigatório); o cerco em `castle-siege`; status e título (não aprovados) em `ranking-matchmaking`. Esta seção só mede; valor e regra de prêmio são do Diretor (categoria A).

## 8. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| MU Online | Clássico e moderno | Zen como moeda; joias como moeda informal | Inflação do Zen; joias viram a moeda de fato (Hipótese) | — | 04 [43][45][46] (C: [46]; trecho: [46]) |
| RuneScape | Clássico (2007–2011) | Fim da troca livre contra bots | Comunidade rejeitou | Referendo, troca voltou | 04 [61][62] (trecho) |
| Black Desert | Moderno | Itens de loja vendáveis no mercado | Pay-to-win percebido | Mantido | 04 [54][55][56] (trecho: [55][56]) |
| EVE Online | Moderno | Relatório econômico com torneiras e sumidouros; perda de nave como sumidouro de item, não de moeda | Seguro pago na perda vira torneira | Padrão de medida | 04 [1][2] |

## 9. Fontes

Pesquisa 04 inteira (números citados acima). Código: serviços e regras listados no `SKILL.md` e no exemplo. Nenhuma fonte externa nova.
