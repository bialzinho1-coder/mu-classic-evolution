# Painel de controle — MU Classic Evolution

> Referência central de acompanhamento e continuidade (decisão #138). Diz **em que pé o projeto está de fato**, para o Game Director retomar o trabalho em qualquer sessão.
>
> Este painel **não substitui** os documentos oficiais: o planejamento é o [`ROADMAP.md`](ROADMAP.md), as decisões são o [`DECISIONS.md`](DECISIONS.md) e o código está descrito em [`Architecture/MAPA_DO_CODIGO.md`](Architecture/MAPA_DO_CODIGO.md). Ele resume o estado deles e aponta para lá.
>
> **Regra de escrita:** nada entra como funcionando sem evidência no código, numa decisão registrada ou num teste. O que foi lido e não reproduzido é dito assim.
>
> **Como é mantido:** os blocos entre `<!-- AUTO -->` são contados pelo script `python Tools/Docs/painel_status.py --atualizar`; o resto é escrito pelo Game Director nas skills `mu-encerrar` e `atualizar-documentacao`. Para conferir se o painel bate com o projeto: `python Tools/Docs/painel_status.py`.

**Última atualização:** 2026-12-06 — rodada #167: chão pintado e fosso em rampa com água nova e mato no campo de Lorencia; baús no pé do Guardião do Baú como no MU, nos três Guardiões do jogo (o Diretor rejeitou os nichos na parede); Treinador, Marlon e Guarda do Caos com modelo; Hanzo forjando na bigorna. O crítico reprovou o terreno por uma parede invisível (67 tiles bloqueados desenhados como grama) e os baús por ficarem em tile livre: o primeiro foi corrigido (pedras e cercas, com trava no gerador) e no segundo o clique no baú passou a abrir o Baú. O Diretor decidiu **"Barrar o herói"**: os baús agora seguram o herói e o caminho contorna a pilha, nos três Guardiões. Na reconferência o crítico não deixou defeito grave; os 2 tiles de parede invisível que ele ainda achou (96,117 e 174,121) foram corrigidos. Depois de testar, o Diretor não achou a saída de Devias nem os Gigantes: nada tinha mudado de lugar, mas o minimapa da Lorencia nova estava preto; agora ele tem a planta do mapa, setas com o nome das saídas, e o mapa grande (Tab) mostra saídas e áreas de caça. Aranha e dragãozinho com Idle, Walk, Attack e Death novos, e os seis dourados deixaram de ser cápsula (quatro com corpo provisório). Conferido numa cópia de teste do jogo; ele reabriu o jogo às 20:05 e viu a Lorencia nova, os baús e o mapa. No fim do dia ele pediu para refazer as animações do Dark Knight (braços, pegada da arma, parado, andar, correr, ataque), que passa a ser a base de movimento de todas as classes: em andamento com o agente de personagens (rodada #168, ainda sem linha no DECISIONS). Antes, no mesmo dia: visualizador 3D em three.js (#166): uma página com a cidade, a grade bloqueada, os lugares e as câmeras, como ferramenta de conferência (não é o motor do jogo); conferido só em servidor local, a página publicada e o celular não. Antes, no mesmo dia, a rodada em equipe sem revisão no meio (#165): o Diretor mandou usar todos os agentes, com um crítico só para conferir, e disse que o baú de #164 ficou esquisito (o certo é um objeto, depois o arranjo na cena). O baú virou objeto solto (fechado, aberto, moedas, espada) e o bar, as duas casas do baú e a praça foram montados com alvenaria gerada da grade, um kit de 31 móveis e um arquivo por lugar; duas texturas CC0 entraram (`TERCEIROS.md`); conferido fora do jogo, **ele ainda não viu** e nada disso tem imagem de conceito dele. Antes, no mesmo dia: o Diretor reprovou a ferraria e o pátio gerados como cena inteira e mudou o jeito de criar cenário (#164): cada objeto é um modelo separado, encaixado no lugar, reaproveitando as peças já geradas, com a criação pelo agente 3D. A cena do ferreiro foi remontada assim (galpão sem a parede em dobro, baú novo, carroça, caixa de balas e quatro cavaletes); conferido em fotos e na cena do jogo em modo offline, ele ainda não viu. No mesmo dia: os pedidos de arte das construções (#163), a casa do mago encostada na muralha (#162, confirmada por ele no jogo) e a confirmação dele dos encontros da muralha e das quatro pontes (#161). Antes: o herói que nascia preso na Lorencia nova (#160), o anel da muralha em arte nova (#159), a chave de cenário (`JOGAR_LORENCIA_NOVA.bat`, #157), a colisão segue sempre a grade original (DEC-156).

## 1. Identificação

| | |
|---|---|
| **Projeto** | MU Classic Evolution |
| **Objetivo** | MMORPG próprio para PC no estilo do MU Online clássico (97d/99i): mecânicas "como no original", arte e código 100% próprios, nível 1 a 400, sem Reset e sem Master Level |
| **Tecnologias** | Cliente em Godot 4.7.2 (C#); servidor em .NET 10 (C#); banco PostgreSQL 17 com Entity Framework; protocolo de rede próprio sobre TCP, com canal cifrado; Blender e Tripo para arte |
| **Arquitetura aprovada** | Cliente-servidor com **servidor autoritativo** (o cliente nunca decide regra de jogo); cliente próprio e protocolo próprio (decisão #3, restaurada pela #56) — detalhes em [`ARCHITECTURE.md`](ARCHITECTURE.md) |
| **Versão** | **Não há número de versão definido** (nenhuma marca no git, nada no `project.godot` nem nos projetos .NET). A referência é o commit e o número da última decisão |

## 2. Estado geral

- **Fase atual:** Etapa 9 do roadmap ("Polimento e Testes"), dentro do **Plano de mecânicas**: terminar toda a jogabilidade antes do visual (escolha do Diretor em 2026-12-01). As Eras 10 a 14 estão fechadas; a próxima era de jogo é a 15 (mapas novos). A Era 16 (pets) está adiada.
- **Última funcionalidade de jogo concluída:** conta, criação de personagem e progresso salvo (decisão #134, 2026-12-05), testada ao vivo.
- **Últimas etapas de organização:** equipe de agentes (#135), governança (#136), central de comando `/mu` (#137) e este painel (#138). Não mudaram o jogo.
- **Progresso:** não há percentual geral, porque os itens do roadmap têm tamanhos muito diferentes. O que dá para medir está abaixo.

<!-- AUTO:fatos -->
| Fato contado no repositório | Valor |
|---|---|
| Roadmap: itens marcados / em aberto | 137 / 34 |
| Classes no servidor / com criação liberada no jogo | 16 / 5 |
| Opcodes do protocolo | 126 |
| Migrações do banco | 25 |
| Serviços / registros em memória (`Server.Host`) | 24 / 13 |
| Arquivos de regras (`*Rules.cs`, `*Formulas.cs`) | 32 |
| Arquivos de teste: jogo / rede | 60 / 9 |
| Arquivos de áudio no cliente | 0 |
| Último commit que mexeu no código do jogo | a1a3f50 (2026-12-06) Lorencia round #167: painted ground, moat and water, Guardian chests, new NPCs, forging smith, monsters and map |
<!-- /AUTO:fatos -->

Medidas escritas à mão, com a origem:

| Medida | Valor | Origem |
|---|---|---|
| Testes automatizados | 457 passando (398 de jogo, 59 de rede), 0 falhando | Execução de 2026-12-05 (ver seção 7) |
| Mapas jogáveis, com cenário 3D e monstros | 3 de 12 (Lorencia, Noria, Devias) | Decisões #24, #76, #77, #119; pendências do `DECISIONS.md` |
| Classes com boneco próprio | 5 de 16 | `Client/Assets/Models/hero_*.glb`; decisões #78 e #81 |

## 3. Sistemas do jogo

Legenda: **✅ Funcionando** (código, teste automatizado ou ao vivo registrado, sem pendência que impeça o uso) · **🟡 Parcial** (funciona em parte; o que falta está listado) · **⬜ Não iniciado** · **⏸ Adiado**.

"Suíte" é a execução automatizada de 2026-12-05. "Ao vivo" é o teste com o jogo e o servidor reais, registrado na decisão citada.

| Sistema | Status | Última validação |
|---|---|---|
| Cliente Godot | 🟡 Parcial | Ao vivo: #134 (2026-12-05) |
| Servidor C#/.NET | ✅ Funcionando | Suíte: 2026-12-05 |
| Comunicação de rede | ✅ Funcionando | Suíte (59 de rede): 2026-12-05 · Ao vivo: #134 |
| Login e autenticação | 🟡 Parcial | Ao vivo: #134 (2026-12-05) |
| Sistema de personagens | ✅ Funcionando | Ao vivo: #134 (2026-12-05) |
| 16 classes | 🟡 Parcial | Suíte · Ao vivo: #78, #81, #82 (cinco classes) |
| Evoluções | 🟡 Parcial | Ao vivo: #87 (2026-12-01) |
| Atributos e habilidades | 🟡 Parcial | Suíte · Ao vivo: #83 a #86, #113 |
| Inventário | 🟡 Parcial | Suíte (só as regras) · Ao vivo: #110, #133 |
| Equipamentos | 🟡 Parcial | Suíte · Ao vivo: #89 a #93, #114 |
| Combate | ✅ Funcionando | Suíte · Ao vivo: #94, #105, #106, #109 |
| Monstros | 🟡 Parcial | Suíte · Ao vivo: #112, #118, #120 |
| Mapas | 🟡 Parcial | Ao vivo: #117 a #119 (2026-12-02) |
| Experiência e progressão | ✅ Funcionando | Suíte · Ao vivo: #112; #134 (nível salvo) |
| Banco de dados | 🟡 Parcial | Ao vivo: #134 (progresso salvo depois de encerrar o processo à força) |
| Multiplayer | 🟡 Parcial | Ao vivo: #72 a #74, #95 a #99 |
| Interface | 🟡 Parcial | Ao vivo: #134 (telas de entrada); janelas a cada decisão |
| Áudio | ⬜ Não iniciado | — |
| Animações | 🟡 Parcial | Ao vivo: #123 a #132 |
| Segurança | 🟡 Parcial | Leitura do QA em 2026-12-05 (nada reproduzido) |
| Testes | 🟡 Parcial | Suíte: 2026-12-05 |

### Cliente Godot
- **Implementado:** telas de entrada (`Login`, `CharacterSelect`, `CharacterCreate`), cena do jogo (`Game.cs` e um arquivo `Game.<Tema>.cs` por sistema), HUD e uma janela por sistema em `Scripts/Ui/`, `Jogar.bat` que abre o jogo e liga o servidor sozinho (#134).
- **Pendente:** áudio; visual definitivo de heróis e sets; cenas antigas de depuração (`World`, `DarkKnightDemo`) ainda no projeto; telas e jogabilidade do cliente não têm especialista próprio na equipe.
- **Depende de:** servidor e protocolo.

### Servidor C#/.NET
- **Implementado:** três projetos (`Persistence` com as regras e o banco, `Network` com o protocolo, `Host` com os serviços e o estado em memória); atende na porta 55901.
- **Pendente:** controle de concorrência e sessão única (problemas P-01 e P-02); estratégia de hospedagem.
- **Depende de:** banco de dados.

### Comunicação de rede
- **Implementado:** protocolo próprio (#21), handshake com identidade do servidor e canal cifrado, despacho por opcode num único `enum GameOpcode`.
- **Pendente:** limite de taxa, reconexão e token de sessão; identidade do servidor em produção; lista de opcodes no documento do protocolo (pendência da decisão #21).
- **Depende de:** —.

### Login e autenticação
- **Implementado:** criar conta e entrar (#26, #134), senha com PBKDF2, sessão ligada à conexão.
- **Pendente:** o servidor **não recusa** a segunda conexão da mesma conta ou personagem (P-01); sessão vive só enquanto o socket está aberto; senha do baú sem limite de tentativas.
- **Depende de:** rede, banco.

### Sistema de personagens
- **Implementado:** criar com nome e classe, escolher, até 5 por conta, posição, nível e itens salvos (#27, #28, #134).
- **Pendente:** apagar personagem; gênero por classe (fica para a fase de arte).
- **Depende de:** login.

### 16 classes
- **Implementado:** as 16 (decisão #35) existem no servidor com ficha e habilidades. **Cinco** podem ser criadas no jogo e têm boneco: Dark Knight, Dark Wizard, Fairy Elf, Magic Gladiator e Dark Lord (os dois últimos liberam com nível 220 e 250 na conta).
- **Pendente:** Summoner, Rage Fighter, Crusader, Lemuria e as modernas não aparecem na criação nem têm boneco; evoluções do Alchemist e 2ª evolução do Grow Lancer sem fonte confiável.
- **Depende de:** fase de visual (depois das mecânicas); decisões do Diretor.

### Evoluções
- **Implementado:** missões de 2ª classe do original com Sebina e Marlon (Blade Knight, Soul Master, Muse Elf) e o Combo (#87); 2ª classe visível para os outros (#108).
- **Pendente:** missões de evolução das demais classes.
- **Depende de:** classes.

### Atributos e habilidades
- **Implementado:** fórmulas por classe como no original (#83), pontos por nível, frutas (#110); habilidades das classes clássicas como no original (#84 a #86, #107, #113); catálogos das 8 modernas e das 8 clássicas no servidor (#42 a #50).
- **Pendente:** deslocamento das habilidades de Mobilidade (#48); ícones das habilidades fora das cinco classes jogáveis; alcance de grupo dos buffs fora do Castle Siege.
- **Depende de:** combate.

### Inventário
- **Implementado:** grade 8×8 com tamanho por item, 12 slots, mover, largar, pegar (#63, #133); lojas (#68); baú com senha e pilhas (#69, #110); troca (#95); loja pessoal (#96).
- **Pendente:** integridade (P-01 a P-07) antes de crescer; plano em seis frentes no [relatório de 2026-12-05](Reports/2026-12-05_teste_central_de_comando.md), ainda **proposta**.
- **Depende de:** cinco decisões do Diretor (seção 5).

### Equipamentos
- **Implementado:** armas das 16 classes (#41, #52), sets de armadura em três níveis para cinco classes (#80, #81), asas, capa e escudos (#92), anéis e colares (#114), +0 a +15 com joias e máquina do Caos (#70, #71), durabilidade (#89), Sorte e Excelentes (#90, #91), Ancient (#93).
- **Pendente:** sets das outras classes com bônus de 5 peças (#38); valores das Esferas de socket; equipamento aparecendo no boneco dos outros jogadores; peças trocando no modelo 3D.
- **Depende de:** estrutura do catálogo (P-08); decisões do Diretor.

### Combate
- **Implementado:** contra monstros e contra jogadores, PK e legítima defesa (#94), SD e AG (#105), taxa de ataque e defesa (#109), teto de 40% por golpe em PvP (#40).
- **Pendente:** ajuste fino dos números com jogadores reais.
- **Depende de:** —.

### Monstros
- **Implementado:** posição e comportamento no servidor (#65), respeitam paredes (#109), ficha e XP do original (#112); Lorencia com 290 monstros (#118), Noria e Devias povoadas; invasões (#115); 14 modelos de monstro.
- **Pendente:** monstros e chefes dos outros 9 mapas (Era 15); algumas animações de ataque e queda.
- **Depende de:** mapas.

### Mapas
- **Implementado:** Lorencia em tamanho real (#118, #119), Noria (#76), Devias (#77), viagem entre eles, minimapa.
- **Pendente:** Dungeon, Lost Tower, Atlans, Tarkan, Icarus e os demais (Era 15).
- **Depende de:** —. É a próxima era de jogo no roadmap.

### Experiência e progressão
- **Implementado:** nível 1 a 400, curva e XP por monstro do original (#112), divisão em party (#74), perda ao morrer (#94). Sem Reset, sem Master Level.
- **Pendente:** balanceamento com jogadores reais.
- **Depende de:** —.

### Banco de dados
- **Implementado:** PostgreSQL com migrações do Entity Framework; tabelas de conta, personagem, itens, baú, guilda, castelo, amigos, cartas, inscrições e hostilidades.
- **Pendente:** nenhum controle de concorrência nas gravações (P-02); pasta `Database/` vazia; cópia de segurança e hospedagem sem definição.
- **Depende de:** —.

### Multiplayer
- **Implementado:** ver os outros jogadores (#72), chat (#73), party (#74), amigos e correio (#99), guildas e guerra (#97, #98), troca e loja pessoal, eventos em horário fixo e Castle Siege (#100 a #104).
- **Pendente:** equipamento dos outros no boneco; instâncias de evento isoladas; **nunca testado com muitos jogadores reais ao mesmo tempo**.
- **Depende de:** rede, integridade do inventário.

### Interface
- **Implementado:** HUD no estilo do MU (#62), inventário, janelas de cada sistema, minimapa e mapa grande (#75), telas de entrada (#134).
- **Pendente:** ícones próprios para arcos, cajados e orbes; janela de teleporte; histórico e abas do chat.
- **Depende de:** —.

### Áudio
- **Implementado:** nada. Não há arquivo de som nem código de áudio no cliente, e nenhuma decisão registrada sobre o assunto.
- **Pendente:** tudo (música, efeitos, vozes), a começar pela decisão de como produzir.
- **Depende de:** decisão do Diretor (identidade e custo).

### Animações
- **Implementado:** cinco heróis animados (#123) no ritmo do MU (#126); Dark Knight refeito do zero em corpo e peças (#127 a #132); monstros de Lorencia animados.
- **Pendente:** refazer os outros heróis e sets no padrão das decisões #88 e #127.
- **Depende de:** fim das mecânicas (decisão fixa: mecânicas antes do visual).

### Segurança
- **Implementado:** servidor autoritativo, canal cifrado, senha com PBKDF2, toda consulta de item filtrada pelo personagem da sessão.
- **Pendente:** P-01 a P-07; limite de taxa; validação de movimento por tempo.
- **Depende de:** Frente 0 do plano do inventário.

### Testes
- **Implementado:** 457 testes automatizados das regras e das mensagens; teste ao vivo a cada etapa, com imagem e conferência no banco.
- **Pendente:** nenhum teste chega aos serviços com banco de verdade (P-09); não há teste de ponta a ponta automatizado; o roteiro do teste ao vivo não está versionado.
- **Depende de:** —.

## 4. Roadmap

O planejamento oficial é o [`ROADMAP.md`](ROADMAP.md). Aqui fica só o estado dele.

- **Concluídas:** Etapas 1 a 8. Na Etapa 9: Eras 1 a 9 do plano de criação e Eras 10 a 14 do plano de mecânicas.
- **Em andamento:** a reconstrução 3D de Lorencia ([`Lorencia/`](Lorencia/LORENCIA_PRODUCTION_ROADMAP.md)): planta aprovada (#139), bloqueio em volumes feito fora do jogo (#140); falta a chave de cenário e o passeio no jogo, a folha de estilo e o piloto. Há uma **proposta** parada: o plano do inventário.
- **Próximas, na ordem do roadmap:** Era 15 (mapas novos, monstros, chefes e invasões); depois Era 7e (Summoner e Rage Fighter), classes modernas e o visual.
- **Recomendação do Game Director ainda não aprovada como prioridade:** fazer a Frente 0 do inventário (integridade) antes da Era 15, porque cada item e mapa novo aumenta o valor do que pode ser duplicado.
- **Adiada:** Era 16 (pets e montarias).
- **Pausada:** Etapa 10 (compatibilidade com o cliente oficial), descontinuada pela decisão #56.
- **Bloqueadas:** as Frentes 3 e 5 do plano do inventário, até as decisões da seção 5.
- **Dependências:** catálogo completo depende da estrutura do catálogo (P-08); visual depende do fim das mecânicas.
- **Riscos:** ver seção 6 e "Riscos" no fim dela.

## 5. Decisões

A fonte oficial é o [`DECISIONS.md`](DECISIONS.md); a numeração é a dele. Registros `DEC` existem a partir da #136.

<!-- AUTO:decisoes -->
| Estado | Quantas | Quais |
|---|---|---|
| APROVADA | 161 | #1 a #167, menos as listadas abaixo — ver o [índice](Decisions/INDEX.md) |
| EM ANÁLISE | 0 | nenhuma |
| AGUARDANDO APROVAÇÃO | 0 | nenhuma |
| PROPOSTA | 3 | #165 Lorencia, etapa 3, lote (b): rodada em equipe sem revisão no meio; regra "objeto…; #166 Visualizador 3D em three.js: a cidade de Lorencia numa página, para conferir e apoiar…; #167 Lorencia: chão pintado, fosso em rampa, água nova e mato no campo; baús no pé do… |
| REJEITADA | 0 | nenhuma |
| SUBSTITUÍDA | 3 | #10 Base das 16 classes: apenas as 3 clássicas + 13 criações próprias, sem copiar o roster…; #14 Sistema de Reset incluído; #16 Parâmetros do sistema de Reset aprovados |

- **Última decisão registrada:** #167 — Lorencia: chão pintado, fosso em rampa, água nova e mato no campo; baús no pé do….
- **Pendências sem definição** (seção "Decisões Pendentes" do `DECISIONS.md`): 28.
<!-- /AUTO:decisoes -->

**Identificadas, ainda não apresentadas ao Diretor** (não têm número nem registro `DEC`; nasceram do plano do inventário e serão apresentadas uma por vez quando o trabalho começar):

1. Arma presa à classe, como no original, ou livre pelo atributo, como está hoje.
2. Armadura das classes sem catálogo aprovado.
3. Sockets ficam no escopo ou não (não existem no 97d/99i).
4. Expansão da mochila e do baú.
5. Zen direto no personagem ou caindo no chão.

**Identificadas no planejamento de Lorencia**, a apresentar uma por vez (a planta, DEC-139, o entorno da cidade, DEC-141, e o uso do Tripo, DEC-142, e o padrão de criação de arte, DEC-143, já foram aprovados) (lista em [`Lorencia/LORENCIA_PRODUCTION_ROADMAP.md`](Lorencia/LORENCIA_PRODUCTION_ROADMAP.md)): ponto de nascimento, Treinador e forma da zona segura; máquina mínima e meta de quadros; agente de cenário 3D; prioridade em relação ao inventário e à Era 15.

## 6. Problemas

Prioridade: **Alta** (impede crescer ou ameaça a economia) · **Média** · **Baixa**. O responsável é o papel da equipe que corrige; quem decide a ordem é o Game Director.

| ID | Tipo | Problema | Prioridade | Responsável | Situação |
|---|---|---|---|---|---|
| P-01 | Segurança | O servidor não recusa a segunda conexão da mesma conta ou personagem | Alta | Backend | Aberto — confirmado no código, exploração não reproduzida |
| P-02 | Arquitetura | Nenhum controle de concorrência nas gravações: duas operações podem sobrescrever Zen ou duplicar item | Alta | Backend | Aberto — lido no código, não reproduzido |
| P-03 | Bug | Largar no chão cria o item antes de gravar a remoção; pegar tira do chão antes de gravar | Alta | Backend | Aberto — confirmado no código |
| P-04 | Bug | Pets do Dark Lord perdem nível, experiência e vida ao ir para o baú ou para o chão | Alta | Backend | Aberto — confirmado no código |
| P-05 | Integração | A troca não fecha quando o jogador sai ou morre, e confere distância só depois de executar | Média | Backend | Aberto — confirmado no código |
| P-06 | Segurança | O mesmo item pode estar na vitrine da loja pessoal e na troca; comprador não confirma preço visto | Média | Backend | Aberto — brecha confirmada, efeito não reproduzido |
| P-07 | Bug | Sacar Zen do baú com o menor número possível estoura a conta | Baixa | Backend | Aberto — confirmado na regra |
| P-08 | Arquitetura | Propriedades do item espalhadas em listas de ID; a fórmula de ID dos sets não comporta 16 classes e o catálogo sobrescreve ID repetido sem erro | Alta | Arquiteto e Backend | Aberto — confirmado no código |
| P-09 | Testes | Nenhum teste automatizado chega aos serviços com banco de verdade | Alta | QA | Aberto |
| P-10 | Segurança | Sem limite de taxa no protocolo; senha do baú sem limite de tentativas | Média | Backend | Aberto — pendência antiga (#21) |
| P-11 | Segurança | Movimento validado só por distância, sem tempo decorrido | Média | Backend | Aberto — pendência antiga (#28) |
| P-12 | Integração | O modo offline do cliente reimplementa regras e já diverge do servidor (equipar confere só Força) | Média | Game Director | Aberto — confirmado no código |
| P-13 | Desempenho | O sorteio de drop é uniforme sobre o catálogo inteiro: cada item novo dilui a chance dos outros | Média | Designer e Backend | Aberto — confirmado no código |
| P-14 | Desempenho | O cliente pede os itens do chão do mapa inteiro a cada 3 s, sem limite de alcance; nunca medido com muitos jogadores | Baixa | Arquiteto | Aberto — não medido |
| P-15 | Arquitetura | Código parado no repositório: `Server.Network/Original` (Etapa 10 pausada), `Database/` vazia, documentos `*_DRAFT.md` | Baixa | Diretor decide | Aberto — aguardando escolha |
| P-16 | Testes | O roteiro do teste ao vivo não está versionado no repositório | Baixa | QA | Aberto |
| P-17 | Bug | A grade de paredes do servidor não enxerga as 14 casas de Lorencia (só as portas): para o servidor, um monstro pode atravessá-las. O gerador testa uma caixa menor que a célula, e as paredes das casas caem na divisa entre células | Média | Arquiteto e Backend | Aberto — confirmado nos dados (`python Tools/Lorencia/auditar_mapa.py`), não conferido ao vivo; some se o cenário novo for promovido (DEC-139) |
| P-18 | Arquitetura | O cenário de Lorencia não tem a forma da cidade original (muralha 16 tiles além do anel real, 14 casas sem correspondência, fonte fora do lugar) | Média | Game Director | Em correção — planta do original aprovada (#139); o cenário atual segue no jogo até a promoção do novo |

A origem dos itens P-01 a P-09 e P-12 a P-14 é o [relatório de 2026-12-05](Reports/2026-12-05_teste_central_de_comando.md); a de P-15 e P-16, a [auditoria inicial](Reports/2026-12-05_auditoria_inicial.md); a de P-17 e P-18, a [auditoria de Lorencia](Lorencia/LORENCIA_MAP_LAYOUT.md).

**Riscos principais:**

- **Economia:** duplicação de item e Zen (P-01, P-02) fica mais cara a cada conteúdo novo.
- **Escala:** o jogo nunca foi testado com muitos jogadores ao mesmo tempo.
- **Balanceamento:** os números de AG, do teto de 40% e das armas nunca foram ajustados com jogadores reais.
- **Custo de arte:** 11 classes e 9 mapas ainda sem modelo; cada geração consome créditos pagos.
- **Fontes:** o que está marcado como Hipótese sobre o original precisa de fonte antes de virar regra.

## 7. Continuidade

Esta seção é reescrita a cada encerramento de sessão (`/mu-encerrar`) e lida a cada retomada (`/mu-retomar`).

- **Última gravação:** 2026-12-05, na entrega do bloqueio de Lorencia (a sessão seguiu aberta).
- **Concluído e validado na sessão:** #134 a #138 e o planejamento de Lorencia, com commit e push. **DEC-139 aprovada** pelo Diretor ("Aprovo a A"): a cidade será construída sobre a planta do original.
- **Feito e conferido fora do jogo:** #140, a cidade em volumes simples e a linha de base; **#144 a #153**, as seis peças do piloto: loja da Pasi, fonte com água animada, ponte de dois módulos com fogo animado e as três árvores, 606 no mapa (379 de folha larga no cerco, 170 pinheiros no campo, 57 secas). **Todas aprovadas pelo Diretor no passeio de teste (#149 e #154).** **#155:** colisão das seis peças (caixas pela grade, cilindro nos troncos), piso plano na ponte e no pátio da loja, fonte com 8.000 e loja com 9.999 triângulos. **#157, dentro do jogo, atrás da chave de cenário:** `JOGAR_LORENCIA_NOVA.bat` abre o jogo com a Lorencia nova; medida em modo offline, ficou com os mesmos quadros por segundo do cenário atual (39 a 41 contra 40 a 42), e o herói entra e sai do pátio da loja, atravessa a ponte e para na fonte e no fosso. O Diretor ainda não viu a Lorencia nova dentro do jogo. O jogo online com a chave ligada não foi testado. **#159, o anel da muralha em arte nova:** 16 trechos, 4 cantos e 4 portões com arco e fogo aceso; colisão igual (a da grade); dentro do jogo em modo offline o herói atravessa andando os portões sul e leste, e o anel custa de 1 a 3 quadros por segundo (44 a 46 contra 46 a 47). O Diretor ainda não viu. **#161, emendas do anel e as quatro pontes:** a muralha entra na torre do portão e no canto, um trecho entra no outro, as quatro entradas têm ponte passando por baixo do arco e cada torre tem base de pedra até o fosso; dentro do jogo em modo offline o herói atravessou andando as quatro pontes. O Diretor ainda não viu. **#162, casa do mago:** a cerca ao sul do portão da loja foi esticada até a muralha sul (havia 53 cm de vão) e a loja foi 0,25 tile para oeste (havia 15 cm de vão no fundo); a colisão continua a da grade e o herói entrou andando pelo portão na cena do jogo em modo offline. Confirmado pelo Diretor no jogo dele em 2026-12-06. **#164, cenário em objetos separados:** os dois modelos de cena inteira foram reprovados pelo Diretor. A cena do ferreiro foi remontada com as peças: `lor_galpao_ferreiro` sem a parede que repetia a muralha, o baú (uma geração no Tripo, 15 créditos pela referência; 6.154 triângulos, pintura de 1.024 pontos), a carroça, a caixa de balas e quatro cavaletes tirados soltos do modelo do pátio, sem crédito. `conferir_prop.py` e a sonda de colisão com 0 fora; na cena do jogo em modo offline o herói parou diante dos cavaletes e ao lado da carroça. O Diretor ainda não viu. **#165, rodada em equipe:** baú fechado e aberto (3.002 triângulos), moedas, espada e barril como objetos soltos (`lor_caixotes` foi retirado por não ser objeto unitário) e arranjos em `arranjos.json`; alvenaria gerada por lugar (`gerar_alvenaria.py`: bar, casa do baú sul, casa do baú norte); kit de 31 móveis (17.276 triângulos, um atlas de 1.024); um arquivo por lugar em `lugares/` (ferraria, bar, casas do baú, praça); carregador junta por lugar o que tem o mesmo material, e os desenhos por quadro baixaram de 255 a 334 para 161 a 199. Conferido fora do jogo (o do Diretor estava aberto): sonda de colisão com "0 ponto(s) fora do esperado"; `conferir_prop.py` com todas as peças "ok"; memória de vídeo 328 MB (antes 309 a 325). **Depois do crítico, conferido dentro do jogo em modo offline** (o jogo do Diretor estava fechado): 6 pontos, 50 a 53 quadros por segundo, 322 a 372 desenhos, 1.141 MB de vídeo; `conferir_objetos.py` com 66 objetos, 0 fora da grade, 6 avisos de altura de objetos pequenos; sonda de colisão com 12 pontos novos, 0 fora. **Não conferido:** o jogo online, o servidor e o jogo aberto pelo Diretor. Fraquezas que a equipe aponta: parede é pano plano, beiral quase ausente, telha mais limpa que a pintura das peças pagas, baú novo diferente da imagem do Diretor (sem pés de garra e cadeado). **Parecer do crítico** (`Reports/2026-12-06_critico_rodada_165.md`): primeira rodada REPROVADA (1 defeito grave, o Treinador enterrado na mureta do bar, e 9 médios); depois das correções, segunda rodada **APROVADA COM RESSALVAS**. Segue de pé: o herói some inteiro atrás das construções em 44 tiles de rua (pendência de código do cliente: silhueta atrás de parede), baú sem pés de garra, fechadura e corrente, pilha de baús pequena no estrado sul, carroça da ferraria pequena, quatro NPCs ainda cápsulas brancas, terreno cinza liso. **#167:** terreno de Lorencia (chão pintado, fosso em rampa, água, mato, pedras e cercas nos tiles bloqueados do campo), baús do Guardião ligados ao NPC, três NPCs novos e o ferreiro forjando: conferidos em fotos dentro do jogo numa cópia de teste (`C:\tmp\mu167`), com a sonda de colisão em 0 e `conferir_objetos.py` em 0 fora da grade. **Não aprovado pelo Diretor ainda.**
- **Em andamento:** Lorencia, etapa 1. Falta: a chave do cliente que troca o cenário (em `Game.Map.cs`, `LoadScenery`, mantendo o nome de nó `Lorencia`), o campo do cenário atual sem a cidade antiga, o passeio do Diretor dentro do jogo e a folha de estilo. As duas primeiras pedem recompilar o cliente: só com o jogo fechado.
- **Sem commit no momento desta gravação:** só o que o agente de personagens está fazendo no herói (`Tools/Blender/heroi/` e, quando ele entregar, `hero_knight.glb` e o código do herói): é a rodada #168, em andamento. A rodada #167 inteira está no commit `a1a3f50` (terreno, baús do Guardião, NPCs, ferreiro, monstros e dourados, mapa e minimapa), enviado ao `main` remoto com o "Sim" do Diretor em 2026-12-06.
- **Testes (2026-12-05):** 59 de rede e 398 de jogo passando, medidos no encerramento do #138. Não foram rodados de novo: nenhum código do jogo mudou desde o #134 (a #140 só acrescenta ferramentas e uma cena que o jogo não carrega) e o jogo estava aberto pelo Diretor.
- **Decisões que esperam o Diretor:** **da #165, uma por vez, nada aprovado:** (1) a Lorencia nova passa a ser a única (servidor na planta nova; alternativas: trocar de vez, manter as duas atrás da chave, ou esperar as construções ficarem prontas; o servidor recomenda trocar de vez, o arquiteto promover só depois da medição de desempenho e da grade do servidor); (2) ponto de entrada em (144, 127); (3) Treinador em (122, 110); (4) o que as peças O1, O2 e O3 devem ser (as bancas e mesas postas lá são proposta da equipe); (5) permitir beiral de 0,30 m acima de 2,5 m; (6) uma imagem de conceito de UM baú fechado; (7) se a liberação do Tripo para objeto separado dispensa a imagem aprovada (o baú e a espada saíram por texto); (8) a exceção à DEC-156 para item de parede todo acima de 1,9 m (tocha, placa, estandarte) poder sair até 0,25 m do tile bloqueado (hoje só na ferramenta `conferir_objetos.py`); (9) silhueta do herói atrás de parede ou aceitar os 44 tiles em que ele some; (10) o baú envelhecido atual ou uma imagem de um baú só para gerar de novo; (11) a carga de mercado e a carroça carregada da praça (sem fonte no original) ficam?; (12) confirmar a leitura que o Game Director fez das três mensagens (crédito do Tripo só para objeto separado; arte de terceiros só CC0 ou domínio público) e atualizar a exceção de arte de terceiros do `CLAUDE.md`. Já aprovadas: **DEC-142** (uso do Tripo) e **DEC-143** (padrão de criação de arte, com ele gerando as imagens no ChatGPT) aprovadas. Identificadas, a apresentar uma por vez: quatro de Lorencia (ponto de nascimento, Treinador e zona segura; máquina mínima e meta de quadros; agente de cenário 3D; prioridade em relação ao inventário e à Era 15) e cinco do inventário (seção 5). **Da #167:** (a) **decidida pelo Diretor em 2026-12-06: "Barrar o herói"** (os baús do Guardião seguram o herói; feito e conferido na cópia de teste); as demais seguem sem aprovação: (b) se o Guarda do Caos é refeito (cerca de 65 créditos) e se a espada do Marlon fica; (c) se o mato alto (tufos de até 0,5 m, 2,2 por m²) e as flores ficam nessa quantidade; (d) cerca e pedra como desenho dos tiles bloqueados do campo; (e) o Hanzo de costas para a câmera (ou um tile bloqueado novo, ou mudar o tile dele); (f) a bigorna grande do galpão, que agora sobra ao lado da nova; (g) os NPCs e o visual do terreno entraram sem imagem de conceito aprovada: o crítico registrou; (j) os quatro dourados com corpo provisório (Golden Soldier, Golden Titan, Golden Dragon e Red Dragon): manter provisório e fazer os corpos pelo fluxo normal (cerca de 195 créditos para três corpos), voltar à cápsula até existirem, ou aceitar como definitivos; e a pose nova de voo do dragãozinho; (i) se as estradas de terra devem ir até as saídas de Devias, Noria e Dungeon (hoje acabam antes; no original a grade não marca estrada); (h) da reconferência do crítico: o que fazer com os pedaços curtos de cerca do campo (3 a 7 tiles, não cercam nada) e se o baú com ouro que já existia dentro da ferraria, igual ao do Guardião, fica.
- **Créditos do Tripo:** seis gerações feitas em 2026-12-05 (loja, fonte, ponte e três árvores). **O custo real não foi medido**: o conector não informa o gasto nem o saldo; só o Diretor vê isso, no Tripo Studio. Pela estimativa de 15 a 45 por geração, o piloto pode ter passado do teto de trabalho de 180 créditos (DEC-142); as três últimas foram pedidas pelo Diretor. **#164:** três gerações, 45 créditos pela referência (duas cenas inteiras, reprovadas, e o baú). **#165:** duas gerações de texto para modelo (o baú e a espada), cerca de 30 pela referência; o conector não mostra o gasto real. **#167:** três NPCs (Treinador, Marlon, Guarda do Caos), cada um com modelo por texto, rig e Idle: cerca de 195 créditos pela referência; nenhuma geração refeita. Terreno, baús, bigorna e ferreiro: zero.
- **Para ver as peças novas na prática:** dois cliques em `VER_LORENCIA_NOVA.bat`, na raiz do projeto (passeio de teste, não é o jogo; #146).
- **Ponto exato de continuidade:** o Diretor entrou na Lorencia nova pelo jogo online (`JOGAR_LORENCIA_NOVA.bat`) e o herói aparece e anda (#160). Ele andou pela cidade e pediu para fechar as aberturas nos encontros das peças e pôr as duas pontes que faltavam: feito no #161. Em 2026-12-06 ele abriu o jogo e disse que os encontros e as pontes ficaram bons; só a casa do mago tinha a cerca do portão afastada da muralha e a mureta do outro lado um pouco afastada: acertado no #162. Ele reabriu o jogo e confirmou: "Ficou boa". Não há acerto de Lorencia pendente. Ele escolheu as construções de Lorencia como a próxima frente (#163) e mandou duas imagens; os dois modelos de cena inteira feitos delas foram reprovados (#164, 30 créditos pela referência). A regra agora é dele: cada objeto é um modelo separado, encaixado no lugar; reaproveitar as peças e a pintura já geradas; parede se faz no Blender, não no Tripo; a criação passa pelo agente 3D. A cena do ferreiro foi remontada assim, com o baú novo (15 créditos pela referência). **Falta ele fechar o jogo, abrir de novo com `JOGAR_LORENCIA_NOVA.bat` e dizer se a cena do ferreiro ficou boa e o que muda de lugar** (cada objeto é uma linha em `objetos` de `Client/Assets/Environment/Lorencia/piloto.json`). Escolhas minhas que esperam a palavra dele: o lugar do baú, da carroça e da caixa de balas (diante das salas do galpão) e dos quatro cavaletes (fileira de 4 tiles a leste); a parede do fundo e as salas do galpão, que continuam as do modelo; a tocha e a bandeira, que saíram com a parede em dobro; as tábuas do baú, que não aparecem. Guardados sem uso em `C:\tmp\lorencia_tripo\objetos\`: forja, bigorna, cavalete de lanças, barril e caixotes soltos. As outras construções do lote (bar, casas do baú) seguem pelo mesmo método, com a estimativa e o "sim" dele antes de qualquer crédito e sem gerar em cima de suposição. Quando andar mais pela cidade, ele diz o que aprova e o que achou feio: o piloto (trava da etapa 1) e a muralha (#159 e #161). Pontos que ele decide ao ver: o portão com 70% da altura, o topo das torres na parte de baixo da tela, e o herói que some encostado na muralha sul e na leste (mesma questão da copa que cobre o herói). Lote em andamento: as construções (3b), agora objeto por objeto; depois, as cinco peças pequenas (3c); comando: `/mu Lorencia, lote 3b: acertos da cena do ferreiro`. Em aberto com a chave ligada: monstros pela grade antiga, ponto de nascimento dentro da fonte (C-1, contornado pelo encaixe), Treinador dentro do bar (C-2), NPCs que ficaram dentro de blocos da planta nova (um Guardião do Baú aparece colado num bloco, visto na foto `11`), minimapa liso. Também espera por ele: quanto o Tripo descontou (cinco gerações no #159, 75 créditos pela referência) e a escolha entre a **Frente 0 do inventário** e a **Era 15**. **Atualização da #165:** a equipe montou o resto da cidade (bar, casas do baú, praça) sem a revisão dele. **Falta ele abrir o link do visualizador (https://claude.ai/artifact/42HUSeLyyLfvHdwXDnwfm8, página privada dele; no computador, `VER_LORENCIA_3D.bat`) (#166) no celular e dizer se carregou, ver as fotos** (`Documentation/Lorencia/conceitos/lor_bau/` e `dentro_do_jogo/`) e, fechando o jogo e abrindo de novo com `JOGAR_LORENCIA_NOVA.bat`, a cidade; **e responder ao commit** de #164, #165 e #166 (nada foi commitado). Depois, as decisões da lista acima, uma por vez, começando pela Lorencia nova ser a única (a promoção no servidor só pode ser feita com o jogo dele fechado). O que está nos lugares vem da planta e da pesquisa do designer, **sem imagem de conceito dele**: se ele quiser outra coisa, manda a imagem e o lugar é refeito por objeto. Comando: `/mu Lorencia: acertos da rodada 165`. **Depois (#167, 2026-12-06):** o jogo dele ficou aberto no computador enquanto a rodada corria; para ver o resultado ele precisa fechar e abrir de novo pelo `JOGAR_LORENCIA_NOVA.bat` (o .bat recompila o cliente; os modelos novos entram mesmo sem importação do editor). Próximo passo: receber o agente de personagens com as animações do Dark Knight (vídeos em `Documentation/Reports/2026-12-06_heroi_animacao/`), passar herói e monstros pelo crítico, medir o desempenho com o jogo dele fechado e levar as perguntas da #167 uma por vez (a primeira: os quatro dourados com corpo provisório).
- **Avisos:** os agentes `backend-multiplayer-engineer`, `character-3d-specialist` e `documentation-research-specialist` ainda não foram usados numa tarefa real; as skills `mu-retomar` e `mu-encerrar` ainda não rodaram numa sessão nova aberta em `C:\MUClassicEvolution`; não existe agente de cenário 3D; um agente pode ficar parado esperando permissão para rodar um comando.

## 8. Quando atualizar este painel

Atualiza-se quando: uma funcionalidade é concluída; uma tarefa muda de situação; uma decisão é aprovada, rejeitada ou substituída; um problema é encontrado ou corrigido; uma etapa do roadmap fecha; uma mudança de arquitetura é aprovada; uma sessão encerra um ciclo de trabalho.

Não se atualiza a cada alteração pequena de código.

| O que mudou | O que mexer |
|---|---|
| Contagens, decisões, último commit de código | `python Tools/Docs/painel_status.py --atualizar` |
| Um sistema ganhou ou perdeu algo | A linha dele na tabela e o bloco dele na seção 3, com a decisão ou o teste que prova |
| Problema novo ou resolvido | Seção 6: linha nova com o próximo `P-nn`, ou a situação "Corrigido (#N)". Problema corrigido fica na tabela até o encerramento seguinte e depois sai |
| Fim de sessão | Seção 7 inteira e a data no topo |
