# Pesquisa competitiva 05 — Engenharia de MMORPG competitivo: rede, autoridade do servidor, anti-trapaça, desempenho em massa, persistência, agendamento, telemetria e testes

Data da pesquisa e de todos os acessos: 2026-12-09. Estudo de práticas documentadas, não proposta de arquitetura: nada aqui recomenda trocar a tecnologia do projeto. A escolha é do arquiteto e, quando mexe em arquitetura aprovada, do proprietário.

Convenções:
- **[n]** remete à bibliografia (seção 7).
- **Confirmado** = a fonte citada diz isso e a página foi lida. **Confirmado (trecho)** = o dado veio só do trecho exibido pela busca, porque a página bloqueou o acesso (403/500/504) ou veio truncada; confiança menor. **Hipótese** = inferência minha, sem fonte que a afirme.
- Grau da fonte: **A** documentação oficial, artigo ou palestra do engenheiro/estúdio que construiu o sistema, artigo acadêmico revisado; **B** imprensa técnica ou wiki mantida; **C** fórum, relato, resposta de comunidade.
- **Época:** quase tudo de rede vem de jogos de tiro ou de MMOs de 2008–2026. Cada dado diz a época. O que vale para FPS foi marcado quando não se transfere direto a um MMORPG de clique em alvo.
- Pontos legais (LGPD, Marco Civil) são itens a levar a um especialista, não orientação jurídica.

---

## 1. Resumo executivo

1. **O modelo de pedido e resposta em ciclo é o oposto do que os estúdios documentam.** Albion (2016) não tem laço por objeto: o servidor processa eventos e só envia a cada jogador o que está na área de interesse dele, em grade de células de 10 m [17]. A Riot trocou variáveis replicadas por consulta por mensagens disparadas na mudança de estado e mediu ganhos de 100× a 10.000× em alguns casos [30]. Confirmado.
2. **Batalha grande quebra primeiro no servidor, por fila de trabalho, e não por banda.** A EVE chegou a ter 1–2 min de atraso de pedido no nó de Jita antes do StacklessIO (2008) [12] e atrasos de módulo de 20 a 600 s antes da dilatação de tempo; com TiDi, ficou abaixo de 1 s em lutas de ~1.300–1.400 pilotos (2012) [10]. Em 2026 um nó reforçado caiu com 10.253 pilotos num sistema [13]. Confirmado.
3. **Reduzir a carga por tempo, e não por conteúdo, foi a saída da EVE:** o relógio do jogo desacelera até um piso de 10% [9][11]; cronômetros que os jogadores vigiam (reforço de estrutura) não são dilatados [9]. Confirmado.
4. **Teto de população por mapa é a ferramenta de último recurso que todos usaram:** GW2 testou reduzir o teto do WvW em 2020 por causa de "skill lag" [20]; New World testou 40×40 contra 50×50 na guerra [24]; Albion fala em até 300 jogadores por cluster (2016) [17]. Confirmado (parte trecho).
5. **No cliente, o gargalo de multidão foi resolvido por níveis de exibição, não por esconder gente.** GW2 removeu o "culling" do WvW em 2013 e passou a usar modelo completo, modelo reduzido e só a placa de nome, com limites configuráveis [19]. Confirmado.
6. **TCP funciona para MMORPG de ritmo lento, mas cobra caro na perda de pacote.** Fiedler (2008) desaconselha TCP para jogos de ação por bloqueio de cabeça de fila [4]; um estudo de 1,36 bilhão de pacotes de um MMORPG em TCP concluiu que o protocolo se adapta mal a esse tráfego (2006) [41]; Albion usa UDP para o jogo e TCP para chat e entre servidores [17]. Confirmado ([41] só pelo resumo).
7. **Compensação de latência é ferramenta de FPS.** Ela troca "errei um tiro que acertou" por "fui atingido depois de me esconder" [2][7]. Em jogo de alvo por clique a decisão de justiça é outra (fila de ações, janela de tolerância, ordem de processamento) e não achei fonte A que a resolva para MMORPG. Confirmado o conceito; a transposição é Hipótese.
8. **Nunca confiar no cliente é a lição número um de quem foi atacado.** A única trapaça séria do Albion explorou um dado do cliente aceito sem conferência [17]; o New World (2021) teve invencibilidade ao arrastar a janela, que a Amazon atribuiu a um defeito combinado a um efeito de arma [25]. Confirmado (trecho no segundo).
9. **Duplicação de item é o pior incidente de economia e quase sempre nasce de concorrência ou de falha no meio de uma transferência.** New World desligou toda transferência de riqueza em 01/11/2021, removeu mais de 80% do valor duplicado e baniu mais de 1.200 contas [26]; o Ultima Online achou duplicadores por um registro de hash em itens raros [27]. Confirmado (trecho).
10. **O PostgreSQL só impede corrida de dados se a transação pedir:** o padrão é Read Committed; Repeatable Read e Serializable exigem repetir a transação ao receber o erro SQLSTATE 40001 [43]. O EF Core oferece concorrência otimista por token, e no PostgreSQL o token usual é a coluna de sistema `xmin` [45][46]. Confirmado.
11. **Banir em ondas é a prática declarada** de Riot e Blizzard: detectar já e punir depois, para não ensinar ao autor do programa de trapaça o que foi detectado [31][32]; a Roblox recomenda escada de resposta e corrigir a posição antes de punir [33]. Confirmado (trecho nos dois primeiros).
12. **Evento agendado deve viver em UTC e em estado persistido.** A documentação .NET separa horário inválido e ambíguo na troca de horário de verão [56]; o Brasil extinguiu o horário de verão em 2019 [57], mas a regra pode voltar por decreto. Quartz.NET (Apache-2.0) e Hangfire (LGPL-3.0, com Pro proprietário) existem; não há recomendação aqui [54][55]. Confirmado.
13. **Métrica de servidor se mede por percentil, não por média.** A documentação .NET recomenda histograma e olhar p90/p95/p99 para tempo [51]; o .NET 9+ publica o tempo total de pausa do coletor de lixo como métrica [50]. A Riot media o tempo de quadro por subsistema e só achou contenção de cache testando 100+ instâncias juntas [30]. Confirmado.
14. **Teste de carga com robô tem limite conhecido.** Patrick Wyatt (Guild Wars) rejeitou robôs e preferiu reproduzir partidas gravadas (2012) [22]; Albion (2016 e 2026) roda servidor e cliente sem a engine para usar robôs de estresse [17][18]; EVE faz testes em massa com jogadores convidados em servidor de teste desde pelo menos 2015 [16]. Confirmado.
15. **Para este projeto,** a seção 5 lista as perguntas e métricas que precisam de resposta antes de juntar dezenas de jogadores e antes de pagar recompensa por PvP. O ponto mais urgente, pelas fontes, é a combinação "movimento validado só por distância + recarga sem atomicidade + banco sem transação": é exatamente o terreno dos casos de [17], [25] e [26].

---

## 2. Temas

### 2(a) Rede

#### Conceitos (definição operacional)

| Conceito | Definição operacional | Fonte |
|---|---|---|
| Tick do servidor | Número de vezes por segundo que o servidor avança a simulação e decide o estado. Orçamento por tick = 1000 ms ÷ taxa. A 10 Hz (100 ms), o orçamento é 100 ms; a 128 Hz, 7,8125 ms | [30] Confirmado |
| Envio pelo servidor (push / snapshot) | O servidor manda estado ou eventos sem o cliente pedir, numa taxa própria ou quando algo muda | [5][30] Confirmado |
| Consulta periódica (polling) | O cliente pergunta em intervalo fixo. O dado chega com atraso de até um intervalo inteiro mais a viagem de ida e volta, e a carga cresce com o número de clientes × frequência, mesmo sem mudança | Hipótese (dedução do modelo; nenhuma fonte A de MMO descreve uso de polling para mundo) |
| Interpolação de entidade | O cliente mostra os outros jogadores um pouco no passado, entre dois estados recebidos, para o movimento ficar contínuo. Custa latência visível: a Valve usa 100 ms por padrão e diz que o valor foi pensado para a época do modem discado | [3][8] Confirmado (trecho) |
| Predição no cliente + reconciliação | O cliente aplica a própria ação na hora; cada entrada leva número de sequência; o servidor devolve o último número processado e o cliente reaplica as entradas ainda não confirmadas por cima do estado oficial | [1] Confirmado (trecho) |
| Compensação de latência | O servidor "volta no tempo" pela latência do atirador para decidir o acerto. Na Source há histórico padrão de 1 s (`sv_maxunlag`) | [2][7] Confirmado (parte trecho) |
| Gestão de interesse (AoI) | Cada jogador só recebe o que está perto dele. Albion: grade de células 10×10 m; o objeto entra na assinatura ao cruzar a área interna e sai ao deixar a área externa (histerese) | [17] Confirmado |
| Delta / envio na mudança | Mandar só o que mudou. No Godot 4, `MultiplayerSynchronizer` tem modo "sempre" (`replication_interval`) e modo "na mudança" (`delta_interval`) e filtro de visibilidade por par | [39] Confirmado (trecho) |
| Bloqueio de cabeça de fila | No TCP, um pacote perdido segura todos os seguintes até ser reenviado; o dado novo chega velho e em rajada | [4] Confirmado |

#### O que jogos reais fizeram

- **Valve / Source (época 2004–2013):** tick 66 em CS:S, DoD:S e TF2; 30 em L4D; interpolação padrão de 100 ms; compensação de latência com histórico de até 1 s [6][7][8]. Confirmado (trecho; o wiki devolveu 403).
- **Riot / VALORANT (2020):** 128 ticks, orçamento real de 2,34 ms por quadro após reservar 10% para o sistema e para caber 3 partidas por núcleo; partiram de 50 ms por quadro [30]. Ganho de 100× a 10.000× ao trocar variáveis replicadas por consulta por mensagens de evento [30]. Confirmado. **Época/gênero: FPS 5×5; não é MMO.**
- **Albion Online (2016):** cliente fala UDP via Photon com canal confiável e não confiável; TCP só para chat e entre servidores; mensagens simples, JSON raro; reconexão segura própria [17]. Sem laço de jogo por objeto: cada cluster tem uma linha de execução que processa eventos em ordem de chegada (rede, temporizador, resultado assíncrono de banco, rota) [17]. Confirmado.
- **New World (2021):** o blog da AWS em japonês diz que MMOs tradicionais atualizam o estado do jogador cerca de 5 vezes por segundo e o New World 30 vezes [23]. Confirmado (trecho; a página em inglês veio truncada).
- **World of Warcraft:** usa TCP (porta 3724) segundo catálogo de protocolo de terceiros e comparação acadêmica [41][42]. Sobre "spell batching", postagens de funcionários da Blizzard citadas em fórum dizem que o jogo original agrupava ações em janelas de 400 ms e que o Classic processa "o mais rápido possível", entre 1 e 10 ms depois [42]. Confirmado (trecho, grau C). Não achei documento oficial que explique a escolha do TCP.
- **Godot 4.7 (documentação atual):** a API de alto nível usa ENet (UDP), WebRTC ou WebSocket; a página diz, na parte de segurança, que toda entrada do cliente deve ser tratada como não confiável, que os argumentos de RPC devem ser validados e que ações frequentes devem ter limite de taxa [38]. Confirmado.

#### O que deu errado

- **EVE, 2008:** sob carga, pedidos ao nó de Jita levavam 1–2 min e chegavam fora de ordem; o StacklessIO reduziu o ping médio interno de 0,020–0,068 s para 0,009–0,014 s e permitiu pico de 1.400 pilotos, quando então o nó ficou sem memória e caiu [12]. Confirmado. Lição: resolver um gargalo expõe o seguinte.
- **TCP em MMORPG:** o estudo de Chen et al. (ACM ACE 2006) sobre um MMORPG comercial em TCP aponta pacotes minúsculos, taxa baixa e tráfego limitado pela aplicação como pior caso para o controle de congestionamento do TCP, e relaciona piora de rede com abandono [41]. Confirmado (trecho).
- **Compensação de latência:** o alvo que se escondeu ainda pode ser atingido por alguns milissegundos; Gambetta chama de "um pouco injusto" e aceita a troca [2]. Confirmado.

#### Latência e justiça no PvP de alvo por clique (sem achado A específico)

Hipótese, construída sobre [2][4][9][42]: em MMORPG clássico a disputa é "quem agiu primeiro" e "a ação ainda era válida quando chegou". As práticas que aparecem nas fontes e que se aplicam a esse caso são (1) carimbar no servidor a hora de chegada de cada ação e processar em ordem dentro do tick; (2) agrupar ações num lote por tick, como o WoW original fazia com janelas maiores [42]; (3) decidir alcance e linha de visão com o estado do servidor na hora do processamento, aceitando uma pequena tolerância de distância que cubra o atraso de rede; (4) não dilatar nem estender cronômetros que os jogadores vigiam [9]. Não achei palestra de MMO que meça o efeito disso sobre a vitória.

#### Como se mede

- Latência de ida e volta por jogador (p50, p95, p99), perda de pacote e retransmissões (no TCP).
- Idade do dado mostrado: hora no servidor do estado que o cliente está desenhando versus a hora atual.
- Mensagens e bytes por segundo por jogador e no total, separados por tipo.
- Correções que o servidor impõe ao cliente (quantas vezes por minuto a posição é desfeita).

#### Opções

| Opção | Custo | Risco | Quando serve |
|---|---|---|---|
| Manter consulta periódica do cliente | Nenhum agora | Carga cresce com clientes × frequência mesmo sem mudança; atraso de até 1 intervalo + RTT; cada cliente pede a lista inteira (Hipótese) | Poucos jogadores, poucos objetos, teste interno |
| Envio pelo servidor por tick, só o que está na área de interesse | Reescrever o laço de envio e o cliente para receber sem pedir | Mudança de protocolo; precisa de AoI bem testada | Dezenas a centenas de jogadores num mapa [17][30] |
| Envio só na mudança (evento) + estado completo raro para recuperar | Dois caminhos (evento e "foto" de recuperação) | Perder um evento sem foto de recuperação deixa o cliente errado | Quando a maioria dos objetos fica parada [30][39] |
| Continuar em TCP | Nenhum | Rajadas e travadas quando há perda; piora em rede móvel/Wi-Fi [4][41] | Ritmo de clique, tick de 100 ms, tolerância a 200–300 ms (Hipótese) |
| UDP com confiabilidade própria (ou ENet) | Alto: conexão, cifra, reenvio, ordem e NAT por conta própria [4] | Bug de protocolo novo; dois protocolos se o chat ficar em TCP [4] | Quando a medição mostrar que perda de pacote em TCP é o problema |
| Predição de movimento no cliente | Médio | Correções visíveis ("puxão") quando o servidor discorda | Sempre que o jogador anda por clique e espera resposta imediata [1] |
| Compensação de latência (rebobinar) | Alto: histórico de posições por tick | Injustiça para quem se esconde; abre espaço para quem forja latência [2][7] | FPS; em MMORPG de alvo travado tende a ser desnecessária (Hipótese) |

---

### 2(b) Desempenho em massa

#### O que quebra

| Ponto de quebra | Mecanismo | Evidência |
|---|---|---|
| Custo N² de visibilidade | Cada jogador que se move precisa ser avisado a todos os que o veem: N jogadores juntos geram ~N² notificações por tick | Boulanger et al. (2006) comparam 8 algoritmos de interesse com dados reais; os que consideram obstáculos cortaram até 6× as mensagens [40] Confirmado (trecho) |
| Área de efeito | Um golpe em área testa todos os alvos próximos; N atacantes × N alvos | Hipótese (dedução); sem número de fonte |
| Fila de trabalho num laço único | Tarefas esperam a vez; ações de jogador atrasam segundos ou minutos | EVE: fila de "tasklets" esperando 5 s ou mais; destruição de nave exigindo muitas idas ao banco se estica por minutos [9] Confirmado |
| Banco no caminho do golpe | Cada ação espera disco/rede do banco dentro do tick | EVE cita as idas ao banco como parte do atraso [9]; Albion põe banco, rede e log em linhas de execução separadas [17] Confirmado |
| Coleta de lixo do .NET | Pausas do coletor param as linhas gerenciadas; alocação por mensagem aumenta a frequência | Documentação .NET: modo `SustainedLowLatency` tenta evitar coleta bloqueante de geração 2 e não funciona com coleta em segundo plano desligada [49]; um engenheiro da Microsoft relatou coletas bloqueantes mesmo nesse modo (era .NET Framework) [49] Confirmado (trecho) |
| Serialização | Montar mensagens por jogador custa CPU e memória | Riot: replicação por consulta era um dos maiores custos [30] Confirmado |
| Saltos e trocas de sessão | Entrar todos ao mesmo tempo num sistema/mapa | EVE: carga de salto continuou visível no fim de lutas com TiDi [10] Confirmado |
| Cliente | Desenhar centenas de personagens e efeitos | GW2 [19]; Albion funde personagem e equipamento numa malha com um material, alvo de uma chamada de desenho por personagem [17] Confirmado |

#### O que jogos reais fizeram (com números e data)

- **EVE — Dilatação de tempo (TiDi), anunciada em 22/04/2011 por CCP Veritas:** o fator é ajustado em passos finos conforme a carga; desacelera módulos, física, viagem, drones e recarga de escudo; não dilata os cronômetros de reforço [9]. Exemplo de luta de ~1.600 naves no protótipo: relógio a ~5% na chegada, ~30% no começo, ~60% com ~1.200 naves em combate, ~10% na retirada [9]. Piso de 10% segundo a EVE University [11]. Funciona por nó (máquina que hospeda vários sistemas), o que desacelera sistemas longe da luta; a CCP considerou isso aceitável [10][11]. Confirmado.
- **EVE — resultado (10/02/2012):** lutas com mais de 1.300 e 1.350 pilotos; resposta de módulo abaixo de 1 s na maior parte; antes, atrasos de 20, 40 ou 600 s; 12,87 h de tempo dilatado no mês [10]. Confirmado.
- **EVE — reforço de nó por aviso prévio:** os jogadores pedem reforço de um sistema antes do "downtime"; regra de 24 h em 2016, pelo menos 1 h antes do downtime em 2018, "pelo menos um downtime antes" em 2026 [13][14]. Confirmado (2026 lido; anteriores trecho).
- **EVE — Atioth, 06/04/2026:** pico de 10.253 pilotos num sistema; o nó reforçado e isolado parou de responder (último sinal 18:26, encerrado 18:29), clientes caíram a partir de 18:35, o sistema foi remapeado automaticamente; a soberania voltou brevemente a um estado anterior [13]. Confirmado. Lição: mesmo com TiDi e nó dedicado há um teto.
- **Albion (2016):** clusters de ~1 km², ~600 no mundo; até 300 jogadores, ~500 monstros e >10.000 objetos interativos por cluster; objetos "dormem" quando possível; servidor de 8×10 núcleos/32 GB estimado em ~15 mil usuários simultâneos [17]. Confirmado.
- **GW2 (2013):** o "culling" mandava ao cliente só os personagens mais próximos; acabou no WvW em 26/03/2013; entraram três modos de exibição (alta, reduzida, só placa de nome) e duas opções para o jogador limitar quantos aparecem com modelo [19]. Confirmado. **GW2 (2020):** teste de teto menor de mapa no WvW contra "skill lag", com plano declarado de devolver o teto aos poucos [20]. Confirmado (trecho).
- **New World (2021):** guerras de 50×50; a Amazon testou 40×40 internamente, achou que jogava melhor, mas manteve 50 após retorno dos jogadores; a imprensa registra que 100 jogadores numa área pequena pesam no servidor [24]. Confirmado (trecho).
- **PlanetSide 2 (2012):** até 2.000 jogadores por servidor segundo declarações de desenvolvedores relatadas por enciclopédia [66]. Confirmado (trecho, grau B). Arquitetura não encontrada em fonte A.

#### Como se mede

- **Tempo de tick:** duração de cada passo do laço; p50/p95/p99 e o máximo por minuto. Tick acima do orçamento = atraso acumulado. A Riot mediu por subsistema com marcação no código [30].
- **Atraso de fila:** quanto tempo uma ação espera entre chegar e ser processada (a EVE descreveu exatamente isso [9][12]).
- **Mensagens/s e bytes/s** de entrada e saída; por tipo de mensagem.
- **Alocações e pausas do coletor:** `dotnet.gc.pause.time` (soma das pausas, .NET 9+) e `dotnet.gc.collections` por geração [50].
- **Teste com várias instâncias juntas:** a Riot só viu contenção de cache com 100+ instâncias no mesmo hospedeiro [30].

#### Orçamentos típicos com fonte

| Jogo | Taxa | Orçamento por tick | Fonte |
|---|---|---|---|
| VALORANT (2020) | 128 Hz | 2,34 ms de CPU por partida (meta) | [30] |
| CS:S / TF2 (Source) | 66 Hz | ~15 ms (cálculo meu: 1000/66) | [6] (trecho) |
| L4D (Source) | 30 Hz | ~33 ms (cálculo) | [6] (trecho) |
| New World (2021) | 30 atualizações/s | não publicado | [23] (trecho) |
| "MMO tradicional" segundo a AWS | ~5 atualizações/s | não publicado | [23] (trecho) |
| Este projeto | 10 Hz | 100 ms | dado do pedido |

Não encontrei orçamento publicado de tick para MMORPG de batalha em massa (EVE, Albion, GW2).

#### Opções

| Opção | Custo | Risco | Quando serve |
|---|---|---|---|
| Teto de população por mapa/evento | Baixo | Fila, guildas separadas, reclamação [20][24] | Sempre como rede de segurança |
| Instâncias / canais de um mesmo mapa | Médio | Divide a comunidade; Albion notou fragmentação ao abrir servidores por continente [18] | Abertura, picos; não serve para cerco único |
| Desacelerar o relógio do evento (estilo TiDi) | Alto: todo cronômetro precisa ler o relógio do mapa | Afeta o que estiver no mesmo processo; jogadores reclamam da lentidão [10] | Quando o teto não pode ser baixado (luta "única") |
| Tirar banco e log do laço do jogo | Médio | Precisa de política para falha de gravação (seção 2d) | Antes de qualquer teste grande [9][17] |
| Gestão de interesse por grade | Médio | Borda de célula mal tratada faz objetos "piscarem"; usar histerese [17] | Mapas com mais de algumas dezenas de jogadores |
| Exibição em níveis no cliente | Médio (arte de modelo reduzido) | Jogador perde informação se o limite for baixo demais [19] | Cerco, guerra de guilda |
| Reduzir alocação por mensagem / pausas do coletor | Médio | Código mais difícil de ler | Quando `gc.pause.time` aparecer no p99 do tick [49][50] |

---

### 2(c) Autoridade do servidor e anti-trapaça

#### Princípios documentados

- **Autoridade absoluta do servidor, incluindo o que ele manda ao cliente** (Albion 2016) [17]; a Riot tira do cliente a posição do inimigo até pouco antes de ela ficar visível, por tabela de visibilidade pré-calculada, com folga de previsão maior que o ping; o sistema custa menos de 2% do tempo de quadro [29]. Confirmado.
- **Cliente em .NET é fácil de analisar:** o Albion relata robôs embutidos no próprio cliente; ofuscação ajudou pouco; adicionaram verificação de integridade e consideraram IL2CPP [17]. Confirmado. O cliente deste projeto também é C# (Godot): o mesmo vale (Hipótese por analogia).
- **Detectar no servidor, não no cliente:** a Roblox orienta não banir por verificação feita no cliente; primeiro impedir o dano (devolver à última posição válida), depois acumular suspeita, com escada: registrar em silêncio → mitigar em silêncio → restrição temporária → expulsão/banimento; atrasar a ação visível; limitar taxa e validar cada chamada como defesa principal; usar "iscas" (chamadas que o cliente legítimo nunca faz) [33]. Confirmado.
- **Validação de movimento por tempo:** o Unreal tem detecção de discrepância de tempo (desligada por padrão) que compara a soma dos intervalos informados pelo cliente com o tempo do servidor, com folga para perda de pacote [34]. Confirmado (trecho, grau C). Prática repetida em fóruns: medir velocidade pelo tempo de chegada no servidor, não pela hora enviada pelo cliente, e tirar média de várias amostras [34]. Grau C.
- **Ondas de banimento:** a Riot detecta muitas vezes na hora, mas espera para banir, para não permitir que o autor da trapaça teste a detecção [31]; a Blizzard (Overwatch) faz ondas grandes, de dezenas de milhares de contas, a cada critério novo [32]. Confirmado (trecho).
- **Detecção por comportamento:** o BotWatch da Jagex (2012–2013) observa as ações da conta em vez de quebrar o programa-robô; houve banimento de 20.000 contas de "gold farm" numa noite e, em 27/09/2012, um erro humano numa atualização baniu milhares de inocentes, revertidos depois [35]. Confirmado (trecho, grau B).
- **OWASP GameSec Framework (v0.5.1):** projeto para definir e verificar requisitos de segurança de jogos (servidor autoritativo, fronteira de confiança do cliente, manipulação de jogabilidade, abuso de economia, robôs, adulteração em tempo de execução, justiça no multijogador), alinhado ao ASVS [36]. Confirmado (trecho). Não li a lista de requisitos.

#### Anti-trapaça de cliente

| Produto | O que resolve | O que não resolve | Custo/limites num projeto pequeno |
|---|---|---|---|
| Easy Anti-Cheat (Epic Online Services) | Dificulta leitura/escrita de memória, injeção, depurador no cliente | Nada do que é decidido no servidor: dupe, corrida, pacote forjado por proxy, robô que só manda pacotes | Gratuito para jogos Windows desde 2021, depois Linux/Mac [37] Confirmado (trecho). **Não achei integração oficial com Godot**: a integração seria manual (Confirmado que não achei; viabilidade = Hipótese) |
| BattlEye | Idem (proteção em nível de núcleo) | Idem | Licença comercial; preço não encontrado |
| Plugins de comunidade Godot | Proteção de valores em memória | Atacante que lê o código C# | Não avaliados; grau C |
| Verificação de integridade / ofuscação própria | Atrasa o atacante casual | Atacante determinado [17] | Baixo custo; benefício pequeno segundo o Albion |

Conclusão das fontes: o cliente protegido reduz uma classe de trapaça; tudo o que altera estado do jogo precisa ser impedido no servidor [17][33][38].

#### Política de resposta e reversão

- **Congelar a economia:** New World desligou moeda, tesouraria de guilda, casa de leilão e troca em 01/11/2021; removeu >80% do valor duplicado em 02/11; baniu >1.200 contas; ficou ~3 h fora do ar em 16/11 para corrigir [26]. Confirmado (trecho).
- **Reversão do servidor inteiro:** a CCP, em 2010, recusou reverter ("coisas muito desagradáveis") ao perder itens por um script que reciclava identificadores de item; preferiu corrigir com o servidor parado e atender pedidos; deixou de reciclar identificadores [15]. Confirmado (trecho).
- **Marcação de itens:** o Ultima Online rastreou duplicadores com um registro global de hash em itens raros e destruiu as posses deles [27]. Confirmado (trecho, grau B).

#### Como se mede

- Rejeições do servidor por tipo (movimento, alcance, recarga, taxa) por jogador por hora.
- Correções de posição impostas por jogador.
- Pedidos repetidos com o mesmo identificador.
- Taxas fora do limite teórico (abates/min, ouro/h, intervalo entre ações com variância baixa demais) [33].
- Falsos positivos: casos revertidos depois de revisão humana [35].

---

### 2(d) Persistência

#### Conceitos

| Conceito | Definição operacional | Fonte |
|---|---|---|
| Transação | Conjunto de gravações que entra inteiro ou não entra | [43] |
| Read Committed (padrão do PostgreSQL) | Cada comando vê o que já estava confirmado quando ele começou; dois SELECT da mesma transação podem ver dados diferentes | [43] Confirmado |
| Repeatable Read | Vê uma foto do início da transação; se outra transação mudou a mesma linha, dá erro "could not serialize access due to concurrent update" e a aplicação precisa repetir a transação inteira; ainda permite anomalia de serialização | [43] Confirmado |
| Serializable | Detecta dependências leitura/escrita e desfaz uma das transações com SQLSTATE 40001; recomendações: transações curtas, marcar leitura como READ ONLY, evitar sessão "idle in transaction" | [43] Confirmado |
| SELECT … FOR UPDATE | Trava explícita de linha; em Read Committed/Repeatable Read pode ser necessária para regra de negócio | [43] Confirmado |
| Concorrência otimista (EF Core) | Uma coluna-token entra no WHERE do UPDATE; se zero linhas forem afetadas, `DbUpdateConcurrencyException`; a aplicação decide repetir, avisar ou mesclar | [45] Confirmado |
| Token no PostgreSQL | Não há coluna que se atualiza sozinha; o Npgsql mapeia a coluna de sistema `xmin` como token (propriedade `uint`) | [46] Confirmado (trecho). Há ressalva em lista de discussão sobre volta do contador e tabelas particionadas (grau C) |
| Chave de idempotência | O cliente gera um identificador único por pedido; o servidor guarda o resultado do primeiro e devolve o mesmo nas repetições; parâmetros diferentes com a mesma chave = erro | [48] Confirmado (padrão da API Stripe, usado aqui só como referência de técnica) |
| Recuperação a um ponto no tempo (PITR) | Cópia-base + arquivo contínuo de WAL; restaura até `recovery_target_time`; `pg_dump` não serve para PITR; restaura o cluster todo | [44] Confirmado |

#### O que jogos reais fizeram

- **Albion (2016):** jogo em Cassandra (resolve conflito por carimbo de tempo, exige NTP preciso); contas e mercados em PostgreSQL; banco fora da linha do jogo; troca de cluster passa pelo banco [17]. Um defeito do Cassandra fez todas as construções sumirem num teste alfa: "cuidado com tecnologia de ponta" [17]. Confirmado.
- **Ultima Online (1997+):** salvar o mundo inteiro levava de 30 a 45 min, por isso queda de servidor significava personagem voltando no tempo [28]. Confirmado (trecho; Raph Koster, designer do UO).
- **EVE (2010):** script de reciclagem de identificador de item sumiu com itens em produção depois de funcionar no servidor de teste [15]. Confirmado (trecho).
- **New World (2021):** a AWS descreve telemetria de 23 milhões de eventos/min (via Kinesis) [23]. Não achei descrição oficial de como e quando o New World grava o personagem. Confirmado (trecho) / não encontrado.

#### Gravação a cada passo × gravação diferida

| Opção | Custo | Risco | Quando serve |
|---|---|---|---|
| Gravar a cada ação, dentro do tick | Simples | Banco no caminho do golpe; tick refém da latência do banco [9][17]; sem transação, gravações parciais | Poucos jogadores |
| Gravar a cada ação, fora do tick (fila assíncrona) | Médio | Fila cresce na batalha; ordem das gravações precisa ser preservada | Intermediário |
| Gravação diferida (write-behind) com intervalo | Médio | O intervalo é a perda máxima numa queda [28] (prática citada em guias, grau C) | Posição, HP, experiência |
| Gravação imediata e transacional só para valor (item, moeda, troca, loja) + diferida para o resto | Médio | Duas políticas a manter | Recomendação recorrente em guias (grau C); a separação "o que vale dinheiro" × "o que é estado de jogo" é Hipótese minha |
| Registro de eventos (event sourcing) | Alto | Complexidade de reconstrução | Auditoria completa [C] |

#### Registro de auditoria de itens (item ledger)

- Prática descrita: identificador único e não reciclado por item [15], marca de rastreio em itens valiosos [27], e um registro de cada criação, destruição e mudança de dono, que permite somar quanto de cada item existe e achar a origem de um excedente. Confirmado nos casos [15][27]; o desenho do registro é Hipótese (não achei documento A que descreva o "ledger" de um MMO).
- O New World conseguiu remover >80% do valor duplicado no dia seguinte [26], o que indica rastreio por transação; o mecanismo não foi publicado. Hipótese.

#### Migrações e cópias

- **EF Core:** para produção, preferir pacote de migração ("bundle") ou script SQL revisado; script idempotente aplica só o que falta; a partir do EF Core 9 há trava de migração no banco; aplicar na inicialização do programa tem riscos (várias instâncias, permissão elevada, sem revisão); a identidade de implantação deve ser diferente da identidade da aplicação [47]. Confirmado.
- **Sem parada:** a técnica de "expandir, migrar, contrair" (acrescentar primeiro, migrar dados, remover depois) é prática conhecida; **não li fonte A nesta pesquisa** (acesso negado). Hipótese de prática.
- **PostgreSQL:** testar a restauração inteira em outra máquina antes de precisar; monitorar o arquivamento de WAL (se falhar, o disco enche e o servidor para); `archive_timeout` limita quanto dado recente fica fora do arquivo [44]. Confirmado.

#### Estado em memória × banco num reinício

Fatos: com gravação a cada passo, um reinício perde pouco estado, mas tudo o que estiver só em memória (cronômetros de recarga, estado de evento, posição entre gravações) se perde ou volta ao padrão. Com gravação diferida, perde-se até um intervalo [28]. Hipótese sobre o projeto: a recarga de habilidade "conferida e gravada sem atomicidade" permite que dois pedidos quase simultâneos passem pela conferência antes da gravação de qualquer um (corrida clássica de "conferir-depois-gravar"); isso é exatamente o que transação com nível adequado ou token de concorrência impedem [43][45].

---

### 2(e) Agendamento de eventos

#### Conceitos

- **UTC × hora local:** um `DateTimeOffset` identifica um instante único; horário local tem horas **inválidas** (que não existem quando o relógio adianta) e **ambíguas** (que existem duas vezes quando atrasa); UTC não tem nenhuma das duas [56]. Confirmado (trecho).
- **Brasil:** o horário de verão foi encerrado pelo Decreto 9.772, de 25/04/2019 [57]. Confirmado (trecho). Ele pode ser reinstituído por novo decreto; a base de fusos (tz) é atualizada nesses casos, e a lista de discussão da tz registrou a mudança de 2019 no mesmo dia [57]. Hipótese: servidor com horário fixo no código em hora local depende do sistema operacional estar com a base de fusos atualizada.
- **Relógio testável:** `PeriodicTimer` (.NET 6+) aceita um `TimeProvider`, o que permite testar agenda com relógio falso; só um consumidor pode aguardar o próximo tique por vez [53]. Confirmado.
- **EVE:** cronômetros que os jogadores vigiam não são dilatados [9]; o tempo de servidor da EVE é único e não sofre TiDi [11]. Confirmado.
- **Anúncio antecipado e janela fixa:** a EVE pede aviso de luta grande pelo menos um "downtime" antes para remapear o sistema [13][14]. Para regras de janela de cerco ver a pesquisa 01. Confirmado.

#### Máquina de estado persistida e idempotência

Não achei fonte A de MMO que descreva a máquina de estado de evento. O que as fontes oferecem:
- Quartz.NET tem armazenamento persistente por ADO.NET (`AdoJobStore`), um pouco mais lento que o em memória, e tratamento de disparo perdido ("misfire") com limiar padrão de 1 min [54]. Confirmado (trecho).
- A chave de idempotência [48] é a técnica genérica para "iniciar o evento X da data D" não acontecer duas vezes.
- Hipótese de requisito (não de desenho): o evento precisa saber em que fase está depois de um reinício, e iniciar/encerrar precisa ser seguro se executado duas vezes.

#### Bibliotecas .NET (só para saber que existem; sem recomendação)

| Biblioteca | Licença | O que faz | Fonte |
|---|---|---|---|
| `BackgroundService` / `PeriodicTimer` | Parte do .NET (licença do runtime não conferida aqui) | Serviço de fundo e temporizador assíncrono | [53] |
| Quartz.NET | Apache-2.0 | Agenda com gatilhos tipo cron, armazenamento em banco, recuperação de disparo perdido | [54] |
| Hangfire | Núcleo LGPL-3.0; pacotes Pro proprietários por assinatura anual | Fila de tarefas e tarefas recorrentes persistidas; há pacote comunitário para PostgreSQL | [55] |

---

### 2(f) Telemetria

#### Conceitos

- **Log × evento estruturado × métrica:** log é texto para pessoa ler; evento estruturado tem campos fixos para consulta (quem, onde, quando, o quê); métrica é número agregado no tempo. A documentação .NET diz que, se houver combinações enormes de etiquetas (ex.: identificador de cliente), logs, banco transacional ou processamento de grandes dados são mais apropriados que métrica; acima de ~1.000 combinações por instrumento a ferramenta precisa filtrar [51]. Confirmado.
- **Instrumentos .NET** (`System.Diagnostics.Metrics`, .NET 6+): contador, contador que sobe e desce, medidor, histograma; para tempo, histograma e percentis 90/95/99; registrar uma medida custa <10 ns sem coletor e dezenas a centenas de ns com coletor; até 3 etiquetas sem alocação [51]. Confirmado.
- **Métricas embutidas do runtime** (.NET 9+): `dotnet.gc.pause.time`, `dotnet.gc.collections` por geração [50]. Confirmado (trecho).
- **OpenTelemetry .NET:** rastreamento, métricas e logs marcados como estáveis; licença Apache-2.0; alguns componentes ainda pré-lançamento [52]. Confirmado (trecho).

#### O que jogos registram

- **Riot (2020):** tempo de CPU por subsistema publicado num armazém de dados, painéis por rodada e por subsistema [30]; o sistema de neblina é acompanhado por painel de relevância por mapa e personagem, e testes automáticos com robôs a cada versão [29]. Confirmado.
- **New World (2021):** 23 milhões de eventos/min via Kinesis → S3 → Athena [23]. Confirmado (trecho).
- **Albion (2016):** logs do servidor → Logstash → Redis → Elasticsearch → Kibana, que chamaram de "meio pouco confiável", com ferramentas próprias ao lado [17]. Confirmado.
- **Halo 3 (2007):** mapas de calor públicos de abates e mortes; a Bungie os lançou como "beta" por não saber o efeito na carga do banco [63]. Confirmado (trecho, B). Ensaio de 2015 citado na busca: para "mapa de onde se mata bem" é preciso a posição do matador e da vítima em cada abate, o que aumenta o volume [63]. Trecho.
- **Abate com contexto, dano por habilidade, economia, sessão:** é o conjunto que as fontes acima sugerem; não achei lista oficial de campos de um MMO. Hipótese.

#### Amostragem, privacidade e retenção

- Amostragem: guardar todos os eventos de valor (item, moeda, abate em PvP ranqueado) e amostrar os de alta frequência (movimento) é prática comum; não li fonte A específica. Hipótese.
- **Levar a especialista:** endereço IP e data/hora de acesso aparecem como dado pessoal em material acadêmico sobre a LGPD [59] (grau B, trecho); o Marco Civil da Internet (Lei 12.965/2014, art. 15) obriga o provedor de aplicação constituído como pessoa jurídica com fins econômicos a guardar registros de acesso (data, hora, IP) por 6 meses [58]. Confirmado (trecho, fontes secundárias). Como conciliar essa guarda com minimização e eliminação da LGPD, e por quanto tempo guardar telemetria de jogo, **não foi pesquisado a fundo e é ponto para especialista**.

---

### 2(g) Testes de carga e playtest

#### O que jogos reais fizeram

- **Guild Wars (Patrick Wyatt, 24/07/2012):** rejeitou testar com jogadores ao vivo (dano à reputação) e com robôs (custo de manutenção, comportamento irreal, explosão combinatória: 600 habilidades no lançamento, 1.500 depois); usou carga sintética só para infraestrutura; escolheu **reproduzir centenas de partidas gravadas** de bons jogadores para simular carga, e usou as gravações para reproduzir falhas e comparar processadores [22]. Confirmado.
- **Albion:** desde 2016 o servidor e, de preferência, o cliente rodam sem a Unity, o que permite robôs de teste de estresse [17]; em 2026 os engenheiros dizem que rodam robôs próprios localmente para simular batalhas grandes [18]. Confirmado.
- **EVE:** "testes em massa" no servidor de teste Singularity com jogadores convidados, frota marcada, horário em UTC e, em várias edições, recompensa no servidor de teste (2015–2026) [16]. Confirmado (trecho).
- **WoW Classic (2019):** testes de estresse públicos para testar reinos e o sistema de "camadas"; o primeiro (22/05) não conseguiu testar tudo por problemas; um teste de julho foi adiado por não estarem prontos [62]. Confirmado (trecho).
- **GW2 (21/06/2012):** convidou pré-compradores para "estressar os servidores até o ponto de ruptura" antes do lançamento, depois de dobrar o número de servidores [21]. Confirmado.
- **Riot (2020):** teste com 100+ instâncias num hospedeiro revelou contenção que teste isolado não mostrava [30]. Confirmado.
- **Estudo acadêmico (McGill, 2010):** experimentos simulados não substituem testes com muitos jogadores reais [61]. Confirmado (trecho).

#### Simulador de combate e testes de propriedade

- **Monte Carlo de confrontos:** repetir milhares de lutas com sorteio para estimar taxa de vitória por par de classes; ajuste num par muda os outros pares, então a matriz inteira precisa ser conferida [64]; pesquisas acadêmicas usam agentes de habilidade variada para medir equilíbrio [65]. Confirmado (trecho). Uma simulação não diz se o jogo é divertido [64] (trecho).
- **Determinismo:** para repetir um resultado é preciso semente de sorteio fixa e a mesma ordem de processamento. Hipótese técnica (sem fonte de jogo lida).
- **Testes de propriedade:** FsCheck (BSD-3-Clause, versão 3.6.0) gera entradas e reduz o contraexemplo ao mínimo [60]. Confirmado (trecho). Exemplos de propriedade para MMO (o total de moeda não muda numa troca; nenhuma sequência de pedidos dá recarga negativa) são Hipótese.

#### Playtest estruturado de PvP

Não achei fonte A com roteiro de playtest de PvP em massa de MMO. O que as fontes sustentam: definir horário e frota/lado (EVE [16]); avisar o objetivo do teste (WoW Classic [62], GW2 [21]); medir no servidor por subsistema (Riot [30]); manter gravações para reproduzir falhas (Wyatt [22]). Estrutura de relatório = Hipótese.

#### Opções

| Opção | Custo | Risco | Quando serve |
|---|---|---|---|
| Robôs sem interface (cliente sintético) | Médio a alto; manutenção contínua [22] | Comportamento irreal; não acham combinações raras [22] | Carga de rede, AoI, banco, tick |
| Reprodução de sessões gravadas | Médio; exige gravar entradas | Só cobre o que já aconteceu | Carga realista e reprodução de bug [22] |
| Carga sintética de infraestrutura | Baixo | Não acha gargalo do código do jogo [22] | Rede, disco, banco |
| Teste em massa com pessoas | Coordenação, recompensa | Ruim para reputação se for o público pagante [22] | Validar antes de abrir [16][21][62] |
| Simulador de combate determinístico | Médio | Diverge do servidor se o código não for o mesmo | Balanceamento por matriz de confrontos [64] |

---

## 3. Catálogo de trapaças × validação do servidor × como testar

| Trapaça | Como funciona | Validação no servidor (fontes) | Como testar |
|---|---|---|---|
| Speedhack | Cliente acelera o próprio relógio ou envia passos maiores/mais frequentes | Medir velocidade pelo tempo de chegada no servidor, não pelo tempo do cliente; tolerância e média de várias amostras; comparar soma de intervalos do cliente com o tempo do servidor [33][34] | Cliente de teste que envia posições válidas com intervalo encurtado; checar se a soma de distância ÷ tempo do servidor é barrada |
| Teleporte | Posição salta para longe | Distância máxima por intervalo **de tempo**, não por pedido; devolver à última posição válida [33] | Enviar muitos pedidos curtos seguidos (cada um "dentro do limite") e medir a distância total em 1 s |
| Atravessar parede | Caminho passa por obstáculo | Conferir o segmento entre posições contra a grade de colisão do mapa no servidor; Albion exporta colisão para servidor e cliente [17] | Rota de teste que cruza uma parede conhecida |
| Alcance | Atacar/abrir/pegar de longe | Distância e linha de visão calculadas com a posição do servidor na hora do processamento [17][29] | Pedido de ataque com alvo fora do alcance por 1 unidade |
| Recarga / velocidade de ataque | Mandar a habilidade antes da hora | Conferir e marcar a recarga numa única operação (atômica) no servidor; rejeitar pedido adiantado [43][45] (técnica) | Dois pedidos da mesma habilidade com poucos ms de diferença, em paralelo, repetido milhares de vezes |
| Pacote repetido | Reenviar uma ação válida (ex.: "usar poção") | Número de sequência por sessão; chave de idempotência por pedido que altera estado [1][48] | Reenviar o mesmo pacote cifrado capturado |
| Pacote forjado | Montar mensagem que o cliente oficial nunca mandaria | Validar cada argumento (tipo, faixa, posse do item, estado do personagem) [33][38]; "iscas" [33] | Teste de fuzzing do protocolo (campos fora de faixa, ids de outros jogadores) |
| Estado proibido | Agir morto, atordoado, em zona segura, durante troca | Máquina de estado do personagem conferida a cada ação | Matriz estado × ação em teste automatizado |
| Robôs e macros | Programa joga sozinho | Heurística de comportamento (taxa acima do limite teórico, ritmo regular demais) com pontuação de suspeita [33][35]; integridade de cliente ajuda pouco [17] | Rodar um robô próprio e ver se a heurística o pega; medir falsos positivos com jogadores reais |
| Multicliente | Várias contas na mesma máquina para vantagem | Regra de design + detecção por máquina/IP (ponto LGPD) | Abrir N clientes e conferir o que a regra decide |
| Sessão duplicada | Mesmo personagem logado duas vezes | Sessão única por conta; nova entrada derruba a antiga antes de carregar o personagem | Entrar com a mesma conta em dois clientes ao mesmo tempo |
| Corrida (race condition) | Duas operações simultâneas leem o mesmo saldo | Transação com isolamento adequado ou token de concorrência; repetir em 40001 [43][45][46] | Dois pedidos paralelos de gasto do mesmo saldo/item |
| Dupe por desconexão | Cair no meio de troca/transferência | Toda transferência numa transação: sai de um e entra no outro juntos; identificador único de item; registro de auditoria [15][26][27] | Matar o processo do cliente e do servidor em pontos diferentes da troca e somar itens antes/depois |
| Dupe por reinício | Estado em memória não gravado, item já entregue | Gravar valor de forma imediata e transacional; conciliar no reinício (Hipótese) | Derrubar o servidor durante drop, loja e troca |
| Explorar defeito do cliente para ficar invulnerável | Cliente congela e o servidor espera | Servidor não espera o cliente para aplicar dano; New World 2021 [25] | Pausar o processo do cliente durante combate e conferir se o dano é aplicado |
| Informação demais (wallhack/radar) | Ler do cliente o que ele não deveria saber | Não enviar o que está fora da área de interesse [17][29] | Inspecionar o tráfego: o que chega de jogadores invisíveis/distantes |

---

## 4. Padrões e antipadrões

### Padrões

| Padrão | O que é | Fonte |
|---|---|---|
| Servidor como única verdade, inclusive do que o cliente sabe | Nada do cliente é aceito sem conferência; o cliente só recebe o necessário | [17][29][38] |
| Laço de jogo sem espera de E/S | Banco, rede, log e rota em outras linhas; o jogo processa eventos e resultados | [17] |
| Objetos dormem | Monstro parado não gasta tick; temporizador só quando precisa | [17] |
| Interesse por grade com histerese | Área interna para entrar, externa para sair | [17][40] |
| Evento em vez de consulta | Mandar quando muda, não perguntar sempre | [30] |
| Degradar por tempo sob carga | TiDi: manter a fila perto de zero desacelerando o relógio | [9][10] |
| Não dilatar o que o jogador vigia | Cronômetros públicos ficam no tempo real | [9][11] |
| Aviso prévio de luta grande | Jogadores avisam, operação prepara o hardware | [13][14] |
| Exibição em níveis no cliente | Modelo completo, reduzido e só nome | [19] |
| Medir por subsistema e por percentil | Histograma, p95/p99, painel | [30][51] |
| Testar muitas instâncias juntas | Contenção só aparece em escala | [30] |
| Reproduzir partidas gravadas | Carga realista e bug reproduzível | [22] |
| Banir em ondas, escada de resposta | Detectar já, agir depois; começar reversível | [31][32][33] |
| Congelar a economia no incidente | Desligar transferências até entender | [26] |
| Identificador de item nunca reciclado | Rastreio e auditoria | [15] |
| Transação curta e repetível | Em 40001, repetir inteira | [43][45] |
| Migração revisada e separada da aplicação | Script/bundle, identidade própria | [47] |
| Restauração testada | PITR ensaiado em outra máquina | [44] |
| Tempo em UTC | Converter só para exibir | [56] |

### Antipadrões

| Antipadrão | Por que é ruim | Fonte |
|---|---|---|
| Confiar num dado do cliente sem checar | A única trapaça séria do Albion | [17] |
| Esperar o cliente para aplicar efeito | Invencibilidade do New World | [25] |
| Tecnologia nova no caminho crítico sem teste | Construções sumiram no Albion | [17] |
| Script em produção que só passou no servidor de teste | Itens sumiram na EVE | [15] |
| Hospedar um mundo em dois centros de dados | Quedas e latência entre servidores no Albion | [17] |
| Salvar o mundo inteiro de uma vez | 30–45 min no UO; reversão em queda | [28] |
| Esconder jogadores (culling) para aliviar | Inimigos invisíveis em batalha | [19] |
| Banir na hora, por verificação no cliente | Ensina o atacante; contornável | [31][33] |
| Banimento automático sem revisão | Milhares de inocentes banidos (Jagex 2012) | [35] |
| Usar o público pagante como teste de carga | Dano à reputação | [22] |
| TCP para dado de tempo real sem medir perda | Travadas por bloqueio de cabeça de fila | [4][41] |
| Etiqueta de métrica com cardinalidade ilimitada | Memória/custo explodem | [51] |
| Aplicar migração na inicialização com várias instâncias (EF < 9) | Corrida e corrupção | [47] |

---

## 5. Perguntas antes do primeiro teste com muitos jogadores e antes de abrir ranking ou recompensa de PvP

Só perguntas e métricas; nenhuma solução desenhada.

### 5.1 Antes do primeiro teste com muitos jogadores (dezenas)

**Capacidade e laço**
1. Qual é o tempo do laço de 100 ms (p50, p95, p99, máximo) com 3, 10, 30 e 60 clientes no mesmo mapa? Em que número ele passa de 100 ms?
2. Quantas consultas por segundo o servidor recebe com N clientes (hoje: 5 consultas/s de monstros e jogadores + 4 envios/s de posição por cliente)? Quanto cada resposta pesa em bytes com N jogadores visíveis?
3. A resposta à consulta inclui todos do mapa ou só os próximos? Qual o custo de montá-la quando N cresce (linear ou quadrático)?
4. Quanto do tempo do laço é banco? Quantas gravações por segundo o PostgreSQL recebe com N clientes, e qual a latência p99 de cada uma?
5. Quanto tempo o coletor de lixo pausa por minuto (`dotnet.gc.pause.time`) e quantas coletas de geração 2 acontecem durante o teste?
6. O que acontece quando o banco fica lento por 2 s: o laço espera, a fila cresce, ou ações se perdem?
7. Qual é o teto de jogadores por mapa e por evento, e o que o servidor faz com o N+1?

**Justiça e rede**
8. Qual o RTT p50/p95 de cada testador, e qual a idade média do estado que cada cliente está desenhando (até 200 ms de consulta + RTT + 100 ms de laço)?
9. Quando dois jogadores atacam o mesmo alvo no mesmo tick, qual chega primeiro e por quê? A ordem é reprodutível?
10. O alcance de um ataque é conferido com a posição do servidor de quando o pedido chegou ou de quando foi processado? Quantos ataques "válidos na tela" são rejeitados por esse atraso?
11. Quanto a perda de pacote de 1–2% (Wi-Fi) piora o atraso no TCP cifrado em uso?

**Autoridade e integridade**
12. Quantos pedidos de movimento um cliente pode mandar por segundo? Qual a distância máxima percorrível em 1 s somando pedidos?
13. A posição é conferida contra parede e contra o estado do personagem (morto, atordoado, em troca)?
14. Dois pedidos da mesma habilidade enviados com 1 ms de diferença passam os dois? Em 10.000 tentativas, quantos passam?
15. Pedidos repetidos (mesmo pacote reenviado) são aceitos?
16. A mesma conta pode estar em dois clientes ao mesmo tempo? O que acontece com o personagem nesse caso?
17. Quais rejeições do servidor ficam registradas por jogador, e alguém consegue consultá-las depois do teste?

**Persistência e reinício**
18. Se o servidor for encerrado à força no meio do teste, o que se perde (posição, recarga, item recém-caído, estado do evento)? Quanto tempo leva para voltar?
19. Existe cópia do banco anterior ao teste e a restauração foi ensaiada?
20. Quantos itens e quanta moeda existem antes e depois do teste, e a diferença é explicável pelas ações registradas?

**Evento**
21. Em que fuso o servidor do teste roda, e o horário do evento no código bate com o horário anunciado aos testadores?
22. Se o servidor reiniciar durante o evento, o evento retoma, recomeça ou some?

**Coleta**
23. Que dados serão coletados durante o teste (tick, mensagens, rejeições, abates, dano por habilidade, sessão), em que formato, e quem analisa?
24. Os testadores foram avisados do que é coletado (ponto LGPD)?

### 5.2 Antes de abrir ranking ou recompensa de PvP

25. Há registro de auditoria de cada item e moeda (criação, destruição, troca) com identificador único que permita achar a origem de um excedente?
26. Toda troca, loja, correio e drop de valor é atômica? Qual teste prova que derrubar cliente ou servidor no meio não duplica nem some?
27. Qual é a taxa de rejeição por trapaça (movimento, alcance, recarga, taxa) num teste normal, para servir de linha de base?
28. Como um abate em PvP é registrado (quem, onde, quando, com quê, latência dos dois, dano por habilidade) e por quanto tempo esse registro fica?
29. Qual o processo para reverter pontos de ranking e recompensas de uma conta, e para reverter uma economia inteira? Alguém já ensaiou?
30. Qual a política de resposta (registrar, mitigar, suspender, banir), quem decide, e qual a taxa de falso positivo aceitável?
31. Quantos abates por hora, pontos por hora e moeda por hora um jogador legítimo forte consegue? Qual valor acima disso dispara revisão?
32. Como se detecta troca combinada de vitórias (dois jogadores ou contas trocando abates)? (Ver pesquisa 03.)
33. O resultado de confrontos entre classes foi medido por simulação (taxa de vitória por par, com N lutas e intervalo de confiança) antes de premiar?
34. Os horários do evento ranqueado ficam em configuração externa e em UTC? O anúncio antecipado sai do mesmo dado que o servidor usa?
35. O cliente envia ao servidor algum dado que decide resultado (dano, acerto, posição final, tempo de recarga)? Qual?
36. Quantos clientes simultâneos já foram testados com a recompensa ativa? Qual o maior evento ensaiado contra o maior evento previsto?
37. Quais dados pessoais (IP, identificador de máquina) são guardados para anti-trapaça, por quanto tempo, e o especialista em LGPD/Marco Civil revisou?

### 5.3 Métricas mínimas a existir (nomes ilustrativos)

| Métrica | Tipo | Leitura |
|---|---|---|
| Duração do tick | Histograma (s) | p50/p95/p99 e máximo por minuto |
| Atraso de fila de ação | Histograma (s) | Chegada → processamento |
| Mensagens recebidas/enviadas por tipo | Contador | Por segundo |
| Bytes por jogador | Contador | Por segundo |
| Jogadores por mapa | Medidor | Instantâneo |
| Latência de gravação no banco | Histograma (s) | p99 |
| Pausa do coletor | `dotnet.gc.pause.time` | Por minuto [50] |
| Rejeições por motivo | Contador com etiqueta de motivo (sem id de jogador) | Por minuto [51] |
| Total de moeda e itens raros | Medidor | Antes/depois de cada evento |
| RTT por cliente | Histograma | p50/p95 |

---

## 6. O que não foi possível confirmar

- **Palestras GDC de MMO sobre rede** (WoW, PlanetSide 2, New World, Albion na GDC): não encontrei gravação ou texto acessível; usei a palestra do Albion na Quo Vadis 2016 [17] e blogs oficiais.
- **Por que o WoW usa TCP** e como trata perda: não há documento oficial; só fontes de terceiros e fórum [41][42].
- **Arquitetura de servidor do PlanetSide 2 e do New World** (como dividem a carga numa batalha): só números gerais [23][66].
- **Piso oficial da TiDi** na fonte primária: o artigo de 2011 diz apenas que haveria um limite; o 10% vem da EVE University [11].
- **Detalhes do teste de teto de mapa do GW2 (2020)** e resultado final: o fórum oficial devolveu 403 [20].
- **Causa técnica das duplicações do New World**: não publicada; só a resposta (congelamento, remoção, banimentos) [26].
- **Página da Valve** (Source Multiplayer Networking, Lag Compensation, Interpolation): 403; números só pelo trecho [6][7][8].
- **Texto integral do artigo de Chen et al. (2006)** sobre TCP em MMORPG: só o resumo [41].
- **Fonte A sobre "expandir, migrar, contrair"** (migração sem parada): acesso negado à página; fica como prática não confirmada.
- **Fonte A sobre registro de auditoria de itens (item ledger) de um MMO real** e sobre a máquina de estado de evento persistida: não encontrada.
- **Orçamento de tick publicado para MMORPG de batalha em massa**: não encontrado.
- **Integração do Easy Anti-Cheat com Godot**: não encontrada documentação; preço do BattlEye não encontrado.
- **Roteiro publicado de playtest estruturado de PvP em massa**: não encontrado.
- **Retenção de telemetria sob LGPD**: não pesquisado a fundo; ponto para especialista.
- **Licença do runtime .NET** (para `BackgroundService`/`PeriodicTimer`): não conferida nesta pesquisa.
- **Dev talk do Albion de dezembro de 2025** sobre desempenho em ZvZ: apareceu só em resumo de busca sem URL primária confiável; não usado.

---

## 7. Bibliografia

Todas acessadas em 2026-12-09. "Lida" = página aberta e lida (inteira ou na parte usada). "Trecho" = só pelo trecho exibido pela busca.

| Nº | Título | Autor / organização | URL | Época / versão | Grau | Leitura | Usada para |
|---|---|---|---|---|---|---|---|
| 1 | Fast-Paced Multiplayer (Part II): Client-Side Prediction and Server Reconciliation | Gabriel Gambetta | https://gabrielgambetta.com/client-side-prediction-server-reconciliation.html | Série clássica, sem data visível | A | trecho | Predição e reconciliação |
| 2 | Fast-Paced Multiplayer (Part IV): Lag Compensation | Gabriel Gambetta | https://gabrielgambetta.com/lag-compensation.html | Sem data visível | A | lida | Compensação de latência e sua injustiça |
| 3 | Fast-Paced Multiplayer (Part III): Entity Interpolation | Gabriel Gambetta | https://gabrielgambetta.com/entity-interpolation.html | Sem data visível | A | trecho | Interpolação |
| 4 | UDP vs. TCP | Glenn Fiedler (Gaffer on Games) | https://gafferongames.com/post/udp_vs_tcp/ | 01/10/2008 | A | lida | TCP × UDP, cabeça de fila, mistura de protocolos |
| 5 | Snapshot Interpolation / State Synchronization (série Networked Physics) | Glenn Fiedler | https://gafferongames.com/post/snapshot_interpolation | c. 2014–2015 | A | trecho | Snapshot × lockstep × sincronização de estado |
| 6 | Source Multiplayer Networking | Valve Developer Community | https://developer.valvesoftware.com/wiki/Source_Multiplayer_Networking | Source 2004–2013 | A | trecho (403) | Tick 66/30 |
| 7 | Lag Compensation | Valve Developer Community | https://developer.valvesoftware.com/wiki/Lag_Compensation | Source | A | trecho | `sv_maxunlag` 1 s |
| 8 | Interpolation | Valve Developer Community | https://developer.valvesoftware.com/wiki/Interpolation | Source | A | trecho | Interpolação 100 ms |
| 9 | Introducing Time Dilation (TiDi) | CCP Veritas / CCP Games | https://eveonline.com/article/introducing-time-dilation-tidi | 22/04/2011 | A | lida | TiDi: causa, mecanismo, números, o que não dilata |
| 10 | Time Dilation – How's That Going? | CCP Veritas / CCP Games | https://www.eveonline.com/article/time-dilation-hows-that-going | 10/02/2012 | A | lida | Resultado da TiDi, efeito por nó |
| 11 | Time Dilation | EVE University Wiki | https://wiki.eveuniversity.org/Time_Dilation | Atual | B | lida | Piso de 10%, o que não dilata |
| 12 | StacklessIO or: How We Reduced Lag | CCP Explorer / CCP Games | https://www.eveonline.com/news/view/stacklessio-or-how-we-reduced-lag | 26/09/2008 | A | lida | Atraso de fila 1–2 min, ping interno, 1.400 pilotos, falta de memória |
| 13 | Clash at Atioth | CCP Games | https://www.eveonline.com/news/view/clash-at-atioth | 16/04/2026 (luta 06/04) | A | lida | 10.253 pilotos, queda de nó, aviso prévio |
| 14 | Fleet fight notifications (2016, 2018, 2020) | CCP Games | https://www.eveonline.com/article/fleet-fight-notifications-you | 2016–2020 | A | trecho | Evolução do aviso prévio |
| 15 | The Day the Items Disappeared | CCP Games | https://www.eveonline.com/de/news/view/the-day-the-items-disappeared | 2010 | A | trecho | Reciclagem de id de item, recusa de reversão |
| 16 | Mass tests on Singularity (vários) | CCP Games | https://www.eveonline.com/news/view/mass-test-on-december-3 | 2015–2026 | A | trecho | Testes em massa com jogadores |
| 17 | Albion Online – Software Architecture of an MMO (Quo Vadis 2016) | David Salz, CTO Sandbox Interactive | https://www.slideshare.net/slideshow/albion-online-software-architecture-of-an-mmo-talk-at-quo-vadis-2016-berlin/62724504 | 2016 | A | lida | Arquitetura, AoI 10 m, linha única por cluster, UDP/TCP, banco, anti-trapaça, lições |
| 18 | Architecting Albion Online | Unity (citando engenheiros da Sandbox) | https://unity.com/blog/albion-online-cross-platform-pvp-mmo-architecture | 12/05/2026 | B | lida | Robôs locais, predição, fragmentação por região |
| 19 | World vs. World: The End of Culling | Habib Loew / ArenaNet | https://guildwars2.com/en/news/world-vs-worldthe-end-of-culling | 13/03/2013 | A | lida | Fim do culling, exibição em níveis |
| 20 | WvW Performance and Map Cap Testing (+ cobertura MassivelyOP) | ArenaNet (fórum oficial) / MassivelyOP | https://en-forum.guildwars2.com/topic/78431-wvw-performance-and-map-cap-testing/ | 2020 | A (fórum oficial) / B | trecho (403) | Teto de mapa contra skill lag |
| 21 | Help Us Stress Out Our Servers on June 27 | ArenaNet | https://guildwars2.com/en/news/help-us-stress-out-our-servers-on-june-27 | 21/06/2012 | A | lida | Teste de estresse pré-lançamento |
| 22 | Scaling Guild Wars for massive concurrency | Patrick Wyatt (Code of Honor) | https://www.codeofhonor.com/blog/scaling-guild-wars-for-massive-concurrency/ | 24/07/2012 | A | lida | Robôs × reprodução de partidas gravadas |
| 23 | The unique architecture behind Amazon Games' seamless MMO New World | AWS for Games Blog | https://aws.amazon.com/blogs/gametech/the-unique-architecture-behind-amazon-games-seamless-mmo-new-world | 2022 | A | trecho (página truncada; versão japonesa via busca) | 30 atualizações/s, 5/s "tradicional", 23 M eventos/min |
| 24 | Amazon Won't Reduce New World War Player Count Following Feedback | GameSpot | https://gamespot.com/articles/amazon-wont-reduce-new-world-war-player-count-following-feedback/1100-6501591/ | 2021–2022 | B | trecho | 50×50 × 40×40 |
| 25 | New World is not 'client authoritative,' says Amazon / invincibility exploit | PC Gamer | https://pcgamer.com/new-world-is-not-client-authoritative-amazon-says | Out/2021 | B | trecho | Invencibilidade ao arrastar janela |
| 26 | Amazon disables New World wealth transfers / >1.200 banidos | PC Gamer; GameSpot; MassivelyOP | https://www.pcgamer.com/amazon-disables-new-world-wealth-transfers-to-fight-gold-dupe-exploit | Nov/2021 | B | trecho | Congelamento da economia, remoção >80%, banimentos |
| 27 | The day MMO devs identified item-dupers and burned everything they owned | PC Gamer | https://www.pcgamer.com/ultima-onlines-devs-once-identified-item-dupers-en-masse-and-burned-all-their-houses-to-rubble | UO, anos 1990 | B | trecho | Registro de hash em itens raros |
| 28 | Post de Raph Koster sobre persistência (salvamento do UO) | Raph Koster | https://www.raphkoster.com/author/raph/page/170/ | UO, anos 1990 | A | trecho | Salvamento de 30–45 min e reversões |
| 29 | Demolishing Wallhacks with VALORANT's Fog of War | Paul Chamberlain / Riot Games | https://www.riotgames.com/en/news/demolishing-wallhacks-valorants-fog-war | 14/04/2020 | A | lida | Não enviar informação, PVS, <2% do quadro |
| 30 | VALORANT's 128-Tick Servers | Brent Randall / Riot Games | https://www.riotgames.com/en/news/valorants-128-tick-servers | 31/08/2020 | A | lida | Orçamento de tick, medição por subsistema, evento × consulta, teste com 100+ instâncias |
| 31 | Vanguard x VALORANT | Riot Games | https://playvalorant.com/en-us/news/game-updates/vanguard-x-valorant/ | c. 2023–2024 | A | trecho | Atrasar o banimento |
| 32 | Ondas de banimento do Overwatch (post oficial em fórum) | Blizzard | https://us.forums.blizzard.com/en/overwatch/t/612730/1 | c. 2020 | A (post de funcionário) | trecho | Ondas de dezenas de milhares |
| 33 | Server-side detection and consequences | Roblox Creator Hub | https://create.roblox.com/docs/scripting/security/server-side-detection | Atual | A | lida | Escada de resposta, correção de posição, limite de taxa, iscas |
| 34 | Verificação de velocidade no servidor (Unreal answers; GameDev.net) | Comunidade Unreal / GameDev.net | https://gamedev.net/forums/topic/673279-verifying-movement-speed-server-side | 2015–2016 | C | trecho | Discrepância de tempo, tempo de chegada |
| 35 | BotWatch | RuneScape Wiki (+ notícias Jagex) | https://runescape.wiki/w/Botwatch | 2012–2013 | B | trecho | Detecção por comportamento, banimento errado em massa |
| 36 | OWASP GameSec Framework | OWASP | https://owasp.org/projects/gamesec-framework | v0.5.1 | A | trecho | Escopo de requisitos de segurança de jogos |
| 37 | EOS launches Anti-Cheat support for Linux, Mac and Steam Deck | Epic Online Services | https://onlineservices.epicgames.com/en-US/news/epic-online-services-launches-anti-cheat-support-for-linux-mac-and-steam-deck | 2021 | A | trecho | EAC gratuito, plataformas |
| 38 | High-level multiplayer | Godot Engine docs | https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html | Godot 4.7 | A | lida | Transportes, TCP×UDP, validar entrada do cliente |
| 39 | MultiplayerSynchronizer | Godot Engine docs | https://docs.godotengine.org/en/stable/classes/class_multiplayersynchronizer.html | Godot 4.x | A | trecho | Intervalo, delta, visibilidade por par |
| 40 | Comparing interest management algorithms for massively multiplayer games | Boulanger, Kienzle, Verbrugge (ACM NetGames) | https://www.sable.mcgill.ca/~clump/papers/boulanger-06-comparing.pdf | 2006 | A | trecho | Algoritmos de AoI, até 6× menos mensagens |
| 41 | An Empirical Evaluation of TCP Performance in Online Games | Chen, Huang, Huang, Lei (ACM ACE) | https://homepage.iis.sinica.edu.tw/~swc/pub/tcp_in_games.html | 2006 | A | trecho (500) | TCP em MMORPG, 1,36 bi pacotes |
| 42 | Spell batching in classic (posts de fórum) / catálogo de protocolo WoW | Fóruns Blizzard; Netify | https://us.forums.blizzard.com/en/wow/t/spell-batching-in-classic/377383 | Vanilla 2004–2006 e Classic 2019 | C | trecho | Janelas de 400 ms e 1–10 ms; WoW em TCP |
| 43 | Transaction Isolation | PostgreSQL Global Development Group | https://www.postgresql.org/docs/current/transaction-iso.html | PostgreSQL 19 | A | lida | Níveis de isolamento, 40001, travas |
| 44 | Continuous Archiving and Point-in-Time Recovery | PostgreSQL Global Development Group | https://www.postgresql.org/docs/current/continuous-archiving.html | PostgreSQL 19 | A | lida | PITR, cuidados, teste de restauração |
| 45 | Handling Concurrency Conflicts | Microsoft Learn (EF Core) | https://learn.microsoft.com/en-us/ef/core/saving/concurrency | Atualizada 30/10/2025 | A | lida | Concorrência otimista, isolamento |
| 46 | Concurrency Tokens (Npgsql EF Core provider) | Npgsql | https://www.npgsql.org/efcore/modeling/concurrency.html | Atual | A | trecho | `xmin` como token |
| 47 | Applying Migrations | Microsoft Learn (EF Core) | https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying | Atualizada 11/08/2026 | A | lida | Bundles, scripts idempotentes, trava de migração |
| 48 | Idempotent requests | Stripe API docs | https://docs.stripe.com/api/idempotent_requests | Atual | A | lida | Técnica de chave de idempotência |
| 49 | Latency modes (garbage collection) + blog de J. Krivanek | Microsoft Learn | https://learn.microsoft.com/dotnet/standard/garbage-collection/latency | .NET atual; blog era .NET Framework | A | trecho | `SustainedLowLatency` e limites |
| 50 | .NET runtime metrics | Microsoft Learn | https://learn.microsoft.com/en-ca/dotnet/core/diagnostics/built-in-metrics-runtime | .NET 9+ | A | trecho | `dotnet.gc.pause.time`, `dotnet.gc.collections` |
| 51 | Creating Metrics | Microsoft Learn | https://learn.microsoft.com/en-us/dotnet/core/diagnostics/metrics-instrumentation | Atualizada 26/06/2026 | A | lida | Instrumentos, percentis, cardinalidade, custo |
| 52 | OpenTelemetry .NET | OpenTelemetry | https://opentelemetry.io/docs/languages/dotnet/ | Atual | A | trecho | Estabilidade dos sinais, licença Apache-2.0 |
| 53 | PeriodicTimer Class | Microsoft Learn | https://learn.microsoft.com/en-us/dotnet/api/system.threading.periodictimer | .NET 6–11 | A | lida | Temporizador, `TimeProvider`, consumidor único |
| 54 | Quartz.NET license / job stores / troubleshooting | Quartz.NET | https://www.quartz-scheduler.net/license.html | 3.x–4.x | A | trecho | Apache-2.0, AdoJobStore, misfire |
| 55 | Hangfire pricing / Pro licenses | Hangfire | https://www.hangfire.io/pricing/ | 1.8.x | A | trecho | LGPL-3.0 e Pro proprietário |
| 56 | Time zone overview / IsAmbiguousTime | Microsoft Learn | https://learn.microsoft.com/dotnet/standard/datetime/time-zone-overview | Atual | A | trecho | Horas inválidas e ambíguas |
| 57 | Decreto nº 9.772, de 25 de abril de 2019 (+ lista tz) | Presidência da República; IANA tz | https://planalto.gov.br/ccivil_03/_ato2019-2022/2019/decreto/d9772.htm | 2019 | A | trecho | Fim do horário de verão |
| 58 | Lei 12.965/2014 (Marco Civil), art. 15 — fontes secundárias | Diversos (sites jurídicos) | https://modeloinicial.com.br/lei/L-12965-2014/array-0x55e12e1eb2e8/art-15 | 2014 | B | trecho | Guarda de registros de acesso por 6 meses |
| 59 | Privacidade em Logs de Autenticação (material acadêmico sobre LGPD) | Universidade de Brasília (PPEE) | https://ppee.unb.br/wp-content/uploads/2026/08/Versao_Final_Privacidade_em_Logs_de_Autenticacao-1.pdf | 2026 | B | trecho | IP e data/hora de acesso como dado pessoal em logs |
| 60 | FsCheck | NuGet / FsCheck | https://www.nuget.org/packages/FsCheck | 3.6.0 | A | trecho | Testes de propriedade, licença BSD-3 |
| 61 | Artigo McGill sobre limites de experimentos simulados em jogos em rede | McGill University (autores não confirmados) | https://www.cs.mcgill.ca/~adenau/pub/perils2010.pdf | 2010 | A | trecho (PDF ilegível) | Simulação não substitui jogadores reais |
| 62 | WoW Classic Stress Test (posts e cobertura) | Blizzard (fórum oficial); Wowhead; Blizzard Watch | https://us.forums.blizzard.com/en/wow/t/wow-classic-stress-test-1/178282 | 2019 | A / B | trecho | Testes de estresse e camadas |
| 63 | Bungie launches Halo 3 heatmaps / Balance and flow maps | GamesRadar; Game Developer | https://gamesradar.com/where-not-to-stand-in-halo-3 | 2007; c. 2015 | B | trecho | Telemetria de abates com posição |
| 64 | Decision Modeling and Optimization in Game Design, Part 4 | Game Developer | https://gamedeveloper.com/design/decision-modeling-and-optimization-in-game-design-part-4-competitive-balancing-problems | c. 2014 | B | trecho | Balanceamento por matriz de confrontos |
| 65 | Monte-Carlo tree search for simulation-based strategy analysis (FDG 2015) | Zook, Harrison, Riedl | https://faculty.cc.gatech.edu/~riedl/pubs/zook-fdg15.pdf | 2015 | A | trecho | Agentes de habilidade variada para equilíbrio |
| 66 | PlanetSide 2 | Wikipedia | https://en.wikipedia.org/wiki/PlanetSide_2 | 2012 | B | trecho | 2.000 jogadores por servidor |

Contagem por grau: **A = 52**, **B = 12**, **C = 2** (total 66). Entradas de grau misto (20 e 62) contadas como A. Lidas: 23; só pelo trecho da busca: 43.
