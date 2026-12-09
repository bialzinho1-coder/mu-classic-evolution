# game-monetization — fundamentos

> Conhecimento extenso da skill. Referências do relatório `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (**R04 [n]** = bibliografia §8; **R04 §x** = seção). Nada aqui é modelo, preço ou item aprovado para o projeto: **não existe monetização aprovada**. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.
>
> **Não é aconselhamento jurídico nem financeiro.** Os pontos legais são perguntas para especialista.

## 1. Vocabulário com definição operacional

| Termo | Definição | Como se reconhece / mede |
|---|---|---|
| **Pay-to-win (P2W)** | Quem paga supera o tempo ou o progresso que o jogo exige de quem não paga (Shokrizade, R04 [106] (trecho)) | Pergunta de Bycer (R04 [105] (C)): pressão para gastar? vantagem exclusiva? ritmo comparável para quem não paga? |
| **Cosmético** | Muda só a aparência | Nenhum atributo, nenhuma regra muda; conferir se esconde informação de combate |
| **Serviço de conta** | Nome, aparência do personagem, transferência | Não muda atributo nem economia |
| **Conveniência** | Poupa tempo ou atrito sem dar atributo | Espaço, armazenamento, taxa menor; mede-se pelo efeito no sumidouro |
| **Acelerador** | Mais XP, mais drop, buffs de tempo | Horas a menos até um nível ou item; afeta a corrida competitiva |
| **Mitigação de risco** | Protege da perda ou aumenta a chance | Probabilidade acumulada com e sem o item |
| **Poder direto** | Atributo, equipamento ou chance paga de obtê-los | Diferença de dano, defesa, TTK |
| **Token de tempo de jogo** | Item comprado com dinheiro que dá tempo de assinatura e pode ser vendido por moeda do jogo | Cria cotação pública dinheiro × moeda (R04 §2b) |
| **Caixa de recompensa** | Compra de conteúdo sorteado sem saber o que vem | Definição legal brasileira cobre "vantagens aleatórias" (R04 [102]) |
| **Câmbio implícito** | Preço em moeda do jogo de algo comprado com dinheiro | Preço em Zen do item pago na troca e na loja pessoal |

## 2. A escala de classificação (R04 §3b) — Hipótese de método

"Não existe escala padrão do setor" (R04 §3b). A escala é uma **proposta de método do pesquisador**, montada com quatro critérios: O'Brien/ArenaNet (pode vender visual, serviço e conveniência; nunca vantagem injusta, R04 [58]), Shokrizade (R04 [106] (trecho)), Bycer (R04 [105] (C)) e o estudo de 2021 do Journal of Business Ethics (35 técnicas em 8 domínios, lido só pelo trecho, R04 [107] (trecho)). Use para organizar a análise, nunca como regra.

| Nível | Descrição | Exemplos documentados | Reação documentada |
|---|---|---|---|
| 0 | Cosmético sem efeito e **não negociável** | PoE [74]; vaidade do Albion [28] (trecho) | Aceito |
| 1 | Serviço de conta | GW2 [58] | Aceito nas fontes lidas |
| 2 | Conveniência que toca a economia | Abas de baú do PoE [75] (trecho); Value Pack do BDO, que reduz o imposto do mercado [57] (C, trecho) | Dividida ("opcional, mas necessária", C) |
| 3 | Acelerador de tempo | Loja do L2 pós-F2P [47] (trecho); XP direto no RS3 [67] | RS3: removido após voto de 120 mil (2025) |
| 4 | Mitigação de risco | Talismãs do MU [43][44] (trecho: [44]); Cron e Valks do BDO [55] (trecho) | BDO: acusação recorrente; MU: não encontrada |
| 5 | Poder direto ou chance paga de poder | Cubes do MapleStory [98] | Protestos, multa, regulação |

**Agravantes (sobem um nível; Hipótese do relatório):**
1. Item pago vendável por moeda do jogo (gatilho dos protestos do BDO em 2016, R04 [56] (trecho)).
2. Aleatoriedade paga (alcance de leis de caixa de recompensa, R04 [97][101][102] (trecho: [97][101])).
3. Efeito direto em PvP num jogo cuja finalidade é o PvP — a tolerância parece menor, mas "não achei estudo que meça isso" (R04 §3b).

**Como aplicar aqui:** nível base pelo que o item faz; +1 se passa por `P/TradeRules.cs:29-32` (hoje todo item na mochila passa); +1 se há sorteio pago; +1 se muda dano, defesa, chance de vitória ou risco em PvP. O nível final serve para ordenar ofertas e para o Diretor dizer onde fica a linha, não para aprovar.

## 3. Os modelos e o que cada um pede

| Modelo | O que vende | Onde a pesquisa mostra | Risco típico | Pergunta para o projeto |
|---|---|---|---|---|
| **Assinatura** | Acesso ao jogo por período | EVE, WoW, Tibia Premium, Lineage Classic (R04 §2c) | Não impede bots (Lineage Classic: 1,38 mi contas restritas, R04 [51]); acusação de tolerar bots por receita | O que a conta sem assinatura faz? Assinatura dá vantagem (nível 3) ou só acesso? |
| **Cosmético** | Visual | PoE, Albion, GW2 [74][28][58] (trecho: [28]) | Visual cara + percepção de descaso (Monoclegate, R04 [15][16][17] (trecho)); visual que esconde equipamento afeta a leitura no PvP (Hipótese) | O visual cobre asa, arma ou o brilho do nível? É trocável? |
| **Conveniência** | Espaço, armazenamento, taxas | PoE (abas), BDO (Value Pack) [75][57] (C: [57]; trecho: [75][57]) | "Opcional, mas necessária"; reduz sumidouro | Toca algum sumidouro do projeto (baú, reparo, teleporte)? |
| **Token de tempo de jogo** | Tempo de assinatura revendável por moeda | PLEX 2008, WoW Token 2015, Bonds 2014/2015 [5][20][63] (trecho: [63]) | Criado contra venda por terceiros e ninguém diz que resolveu (Blizzard, 2023: "nunca" vencerá totalmente, R04 [22]); vira "RMT oficial" num servidor clássico [22][23] (trecho: [23]) | Só faz sentido se houver assinatura; cria câmbio público dinheiro × Zen |
| **Passe (de temporada)** | Trilha de recompensas por período, liberada por pagamento | **Não levantado na pesquisa 04** | Hipótese: pressão de tempo (obrigação diária, contra a diretriz do Diretor) e recompensa de poder | Antes de avaliar, estudar com `competitive-benchmarking` e registrar fonte nova |
| **Caixa paga / sorteio pago** | Conteúdo aleatório | Cubes (MapleStory), Treasure Hunter (RS3) [98][67] | Lei 15.211 art. 20; PEGI 16; multa coreana; FTC [102][101][98][100] (trecho: [101][100]) | O projeto já tem caixas sorteadas por drop (#115): vendê-las muda a natureza delas |

## 4. Onde a loja vira poder num jogo de aprimoramento com falha

O aprimoramento com falha é "o sumidouro mais eficiente do levantamento" e "o ponto onde a loja de dinheiro real mais vira pay-to-win" (R04 §1 item 3).

| Ponto do projeto | Regra no código | Oferta que o tocaria | Nível base |
|---|---|---|---|
| Joia da Alma +6→+9 | 50% (75% com Sorte), falha volta a +0 (`P/JewelRules.cs:41,68-71`) | Proteção que mantém o nível; chance maior | 4 |
| Máquina do Caos +10→+15 | 60/55/50/45/40/35%; N Bênçãos + N Almas + 1 Caos + 2 mi Zen × N; falha **destrói** o item (`P/ChaosMixRules.cs:29-33,53-54,153-163`) | Proteção contra destruição (o que o MU vendeu em 2009, R04 [43]); +10% de chance (R04 [44] (trecho)) | 4 |
| Bônus do nível | +2 de dano na arma e +3 de defesa na peça por nível (`P/ItemCatalog.cs:319-332`) | Item já aprimorado à venda | 5 |
| Asas e Armas do Caos | Chance pelo valor dos itens, até 90% nas asas (`P/ChaosMixRules.cs:56-64`) | Ingrediente pago que aumenta valor/chance | 4-5 |
| Frutas de atributo | Resultado sorteado (#110) | Fruta à venda | 5 com sorteio |
| Morte e PK | Perda de XP e Zen; PK perde item (`P/PkRules.cs:74-85`) | Proteção de perda; "limpar PK" | 4 |
| Caixas de invasão | Conteúdo sorteado (#115) | Caixa à venda | 5 + agravante de sorteio |

**Por que o nível 4 pesa tanto aqui:** proteger a falha tira do jogo o item que seria destruído (sumidouro de itens, R04 §2a) e encurta a distância entre quem paga e quem não paga exatamente nos itens que decidem o PvP. O efeito no preço vai para `mmorpg-economy`; o efeito no TTK, para `pvp-balancing`.

## 5. Item de loja trocável por moeda do jogo

- **Gatilho de revolta mais forte do levantamento** (**Hipótese**: a fonte do caso foi lida só pelo trecho): protestos do BDO em 2016 contra vender itens da loja por prata (R04 [56] (trecho)); o antipadrão é "deixar item da loja virar moeda do jogo sem declarar isso como token" (R04 §5).
- **Tokens fazem o mesmo de forma declarada** (R04 [5][20]); a Cipsoft diz que as Tibia Coins transferíveis não criam ouro novo, só mudam de mão (R04 [38] (trecho), grau C).
- **No projeto:** não há vínculo de item (`P/Item.cs` sem campo; `P/TradeRules.cs:29-32` só exige que esteja fora do corpo e na mochila). Troca e loja pessoal não cobram taxa (auditoria D). Um item pago entregue como `Item` passa, sem mudança nenhuma de código, a ter preço em Zen. Impedir isso é regra nova (categoria A) e código novo.
- **Conta nova é canal de fraude**: bloqueio de transferência por até 6 meses em certos pagamentos (Tibia, R04 [38] (C, trecho)); 90 dias sem impulso nem transferência nos reinos novos do WoW Classic (R04 [27] (trecho)). O projeto não tem limite para conta nova.

## 6. Riscos legais e de classificação (levar a especialista)

| Jurisdição | O que decidiu | Data | Fonte |
|---|---|---|---|
| **Brasil, Lei 15.211/2025 (ECA Digital), art. 20** | Caixas de recompensa vedadas em jogos direcionados a crianças e adolescentes ou de acesso provável por eles, conforme a classificação indicativa; a definição cobre "vantagens aleatórias" | Sancionada 17/09/2025; vigência 17/03/2026 | R04 [102] A, lida |
| Brasil, MJSP → ANPD | Nota técnica pede fiscalização de 6 jogos com caixas e sem verificação de idade | out/2026 | R04 [103] B, trecho |
| Coreia | Divulgação obrigatória de probabilidades; multa de 11,6 bi de wons à Nexon por alterar e ocultar chances | 22/03/2024; jan/2024 | R04 [97][98] (trecho: [97]) B |
| EUA, FTC | HoYoverse: US$ 20 mi; proibição de vender caixas a menores de 16 sem consentimento dos pais | 17/01/2025 | R04 [100] A, trecho |
| Europa, PEGI | Itens aleatórios pagos: mínimo PEGI 16 para jogos submetidos a partir de jun/2026 | 2026 | R04 [101] (trecho) B |
| Bélgica / Países Baixos / China / Japão | Enquadramento como jogo de azar (BE 2018); anulação da multa (NL 2022); divulgação obrigatória (CN 2017); "kompu gacha" ilegal (JP 2012) | — | R04 [93][94][95][96] (trecho) |

**Perguntas abertas, sem resposta nesta skill:**
1. Aprimoramento pago com chance (ou proteção paga da falha) cabe em "vantagens aleatórias"? A própria pesquisa registra divergência entre fonte universitária e imprensa sobre a lei proibir ou só exigir transparência; o texto lido usa "vedadas" (R04 §7 item 16).
2. Qual a classificação indicativa provável do jogo e isso o torna "de acesso provável" por menores?
3. Haverá verificação de idade e consentimento dos pais?
4. Que dados de pagamento e de idade o projeto guardaria (LGPD, `telemetry-analytics`)?

Escrever sempre: **"Levar a advogado."** Nunca: "é permitido" ou "é proibido".

## 7. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| MU Online (global) | Moderno (2009→) | Loja com talismã que impede a destruição na falha (volta a +0) e talismã de +10% | — | Reação não encontrada em fonte oficial | R04 [43][44] (trecho: [44]) A |
| Black Desert | Moderno (2016→) | Pearl Shop; Value Pack com bônus no imposto; Cron e Valks; fantasias que viram Cron | Itens da loja vendidos por prata | Protesto com placas (2016); acusações recorrentes; estúdio admite "mais P2W" (2023) | R04 [54][55][56] (trecho: [55][56]) B |
| MapleStory | Moderno (2010–2021) | Cubes pagos para sortear atributo | Probabilidade alterada e oculta | Protestos com caminhões (2021); multa recorde (2024); Cubes = 30% da receita | R04 [98][99] (trecho: [99]) B |
| EVE Online | Moderno (2008, 2011) | PLEX; loja de vaidade (Incarna) | Vaidade cara + percepção de descaso | ~8% saindo (estimativa da imprensa); ~20% da equipe demitida; carta do CEO | R04 [5][15][16][17] (trecho: [15][16][17]) |
| WoW Classic | Moderno (2023) | Token no servidor "clássico" | Chegou "sem aviso" (manchete, trecho) | Visto como RMT oficial; Blizzard manteve citando 73 mil contas fechadas em 2 semanas | R04 [22][23] (trecho: [23]) |
| RuneScape 3 | Moderno (2024–2026) | Treasure Hunter (sorteio pago) e XP direto | 42% sentem que as microtransações pioram a experiência (trecho) | Votação com mínimo de 100 mil; remoção em 19/01/2026; impacto em receita não divulgado | R04 [67][68] A |
| Old School RuneScape | Moderno (2015) | Bonds aprovados por votação (85,9%) | — | Aceito pela comunidade | R04 [63] (trecho) A |
| Path of Exile | Moderno (2014→) | Só cosmético e abas de baú | Abas vistas como "opcionais, mas necessárias" | Estúdio: basta para manter a empresa | R04 [74][75] (trecho: [75]) |
| Guild Wars 2 | Moderno (2012→) | Visual, serviços, conveniência; câmbio gema↔ouro | — | Princípio: quem paga nunca tem vantagem injusta | R04 [58] A |
| Lineage II | Clássico → F2P (2011) | Loja de potes, buffs, XP | Programa de recompensa sob críticas (trecho) | +800% de simultâneos (dado da empresa, sem base) | R04 [47][48] (trecho) B |
| Albion | Moderno (2019) | Premium comprável com prata via ouro; vaidade | — | Sem reação de P2W nas fontes lidas | R04 [28] (trecho) B |

## 8. Padrões e antipadrões (R04 §5)

**Padrões:** monetização separada da mecânica (PoE, GW2); canal oficial de troca dinheiro↔moeda para tirar mercado de terceiros, quando declarado (PLEX, Token, Bonds); mudança gradual e medida (Albion); consulta antes de mudar monetização (RS3, OSRS).

**Antipadrões:** vender proteção ou chance de aprimoramento em jogo de equipamento valioso (MU, BDO, MapleStory); mudar probabilidade paga sem avisar (MapleStory); item de loja que vira moeda sem ser token declarado (BDO 2016); monetização em servidor "clássico" sem diálogo (WoW Classic 2023); vaidade cara com percepção de descaso (EVE 2011).

## 9. O que a pesquisa não confirmou (não use como fato)

Reação ao talismã do MU e receita da loja (R04 §7 item 2); receita ou população antes e depois de qualquer mudança de monetização — nenhum estúdio publicou (item 11); alcance do art. 20 sobre aprimoramento pago (item 16); reclassificação PEGI de jogos já lançados (item 17); passe de temporada em MMORPG — não pesquisado.

## 10. Fontes

R04 §1 itens 3-6, 10, 11; §2b; §2c (tabelas de monetização e jurídica); §3b; §5; §6 perguntas 9, 19-24; §7; bibliografia [5][15][16][17][20][22][23][27][28][38][43][44][47][48][54][55][56][57][58][63][67][68][74][75][98]-[107] (C: [38][57][105]; trecho: [15][16][17][23][27][28][38][44][47][48][55][56][57][63][75][99][100][101][103][104][106][107]). Nenhuma fonte externa nova foi acrescentada.
