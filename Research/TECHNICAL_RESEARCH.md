# Pesquisa Técnica — MU Classic Evolution

Este documento registra pesquisas sobre projetos de referência que ajudam a embasar decisões técnicas do MU Classic Evolution.

> ⚠️ Importante: este documento é para **referência de comportamento e conteúdo**, não para reaproveitamento de código-fonte de terceiros (ver decisão aprovada de servidor independente em [`DECISIONS.md`](../Documentation/DECISIONS.md)). Nenhum repositório externo foi clonado e nenhuma dependência foi instalada a partir desta pesquisa — tudo abaixo vem de busca na web (pesquisa de leitura, não execução).

## OpenMU

- **O que é:** [MUnique/OpenMU](https://github.com/MUnique/OpenMU) — emulador de servidor **open-source** para MU Online, escrito do zero em C#.
- **Licença:** MIT (permite consulta livre como referência; ainda assim, nossa decisão é não reaproveitar código-fonte dele — ver [`DECISIONS.md`](../Documentation/DECISIONS.md)).
- **Stack técnica:** C#, alvo **.NET 10.0** (mesma geração do nosso `.NET SDK 10.0` já instalado).
- **Arquitetura:** dividido em módulos (ex.: `GameServer`, `GameLogic`, `Network`, camada de persistência), podendo rodar como monólito ou em microsserviços (usando Dapr para comunicação entre serviços).
- **Persistência:** Entity Framework Core + **PostgreSQL** como banco padrão (também suporta um modo não-persistente em memória, útil para testes).
- **Protocolo:** reimplementação do protocolo proprietário do MU — múltiplos formatos de cabeçalho de pacote (`C1`, `C2`, `C3`, `C4`) e esquemas de criptografia/ofuscação legados (ex.: *SimpleModulus*).
- **Escopo/versão alvo:** o projeto mira **Season 6 Episode 3** (protocolo inglês), e explicitamente **não busca paridade exata** com o comportamento do servidor original.
- **Comunidade:** projeto ativo, com centenas de estrelas no GitHub (número exato variou entre fontes consultadas, ~700–1000+).

**Relevância para o MU Classic Evolution:** boa referência de **arquitetura de servidor em C#** e de como o protocolo clássico do MU é estruturado (cabeçalhos de pacote, criptografia). Baixa relevância direta de **conteúdo/balanceamento clássico**, já que o foco do OpenMU é Season 6 — nosso projeto referencia 97d/99i, uma era bem anterior.

## MU Linux 97K — ⛔ DESCARTADO COMO FONTE (decisão aprovada, ver `DECISIONS.md` #9)

> Após análise de risco jurídico (histórico de processos contra servidores privados de outros MMORPGs + natureza do material), decidimos **não baixar, executar ou usar este material em nenhuma etapa do projeto**, nem como referência observacional. A pesquisa abaixo documenta por quê.

- **O que é:** não é um projeto de código aberto como o OpenMU. Encontrei referências a uma imagem Docker ([`emapupi/mu-linux-97k`](https://hub.docker.com/r/emapupi/mu-linux-97k)) descrita como um build para Linux dos **binários de servidor compilados** da versão **0.97k** do MU Online (uma era bem próxima da referência clássica 97d/99i que o projeto usa), com base em um pacote conhecido na comunidade como "Kayito's 97k".
- **Banco de dados:** a imagem complementar usa **MySQL** (schema e scripts de inicialização próprios), diferente do PostgreSQL usado pelo OpenMU.
- **Natureza do material:** ao que tudo indica, são **binários compilados e fechados** (GameServer/DataServer/JoinServer/ConnectServer) derivados do servidor comercial original da Webzen, distribuídos de forma não-oficial pela comunidade de servidores privados — **não há código-fonte público verificável** para inspecionar.
- **⚠️ Alerta de origem e legalidade:** diferente do OpenMU (open-source, auditável, licença MIT clara), este material tem procedência incerta: provável engenharia reversa/vazamento de software comercial de terceiros, sem licença de uso conhecida. **Não executei, baixei nem inspecionei esse pacote** — apenas identifiquei sua existência via busca na web. Qualquer uso dele (mesmo como referência de comportamento) deveria ser avaliado com cautela quanto a direitos autorais antes de prosseguir.

**Relevância para o MU Classic Evolution:** poderia servir como referência de **comportamento/conteúdo** mais próxima da era 97d/99i do que o OpenMU, mas por ser binário fechado de origem incerta, não dá para estudar sua implementação (só observar comportamento em um ambiente isolado, se um dia optarmos por isso) — e há uma questão legal pendente antes de qualquer uso.

## Classes, Evoluções e Progressão — Fontes Públicas

Pesquisa inicial usando apenas fontes públicas (sem nenhum arquivo de servidor/cliente da Webzen), conforme decidido em [`DECISIONS.md`](../Documentation/DECISIONS.md) (#9). Fontes consultadas: [Wikipédia (EN) — MU Online](https://en.wikipedia.org/wiki/MU_Online) (acessada com sucesso) e [StrategyWiki — Mu Online](https://strategywiki.org/wiki/Mu_Online/Table_of_Contents) (bloqueou o acesso automatizado, HTTP 403 — não lida).

### A) Classes e evoluções

- A Wikipédia lista o **roster completo atual** (acumulado ao longo de ~22 temporadas) com **16 classes**: Dark Wizard, Dark Knight, Fairy Elf, Magic Gladiator, Dark Lord, Summoner, Rage Fighter, Grow Lancer, Rune Mage, Slayer, Gun Crusher, White Wizard, Mage, Illusion Knight, Alchemist, Crusader — cada uma com uma cadeia de evolução de até 5 estágios (ex.: Dark Knight → Blade Knight → Blade Master → Dragon Knight → Ignition Knight).
- **⚠️ Ponto importante:** esse total de 16 é o roster **moderno acumulado**, não o roster da era clássica 97d/99i. Segundo as mesmas fontes, o lançamento original trazia **apenas 3 classes**: Dark Knight, Dark Wizard e Fairy Elf. Magic Gladiator e Dark Lord vieram depois (desbloqueáveis a partir de um personagem existente); Summoner, Rage Fighter, Grow Lancer e todas as demais vieram em temporadas bem posteriores (uma linha do tempo de fã não-oficial sugere Summoner na Season 4/2008, Rage Fighter na Season 6 — datas não confirmadas por fonte oficial).
- **Coincidência a esclarecer:** nossa decisão já aprovada de "16 classes planejadas" bate com o número do roster *moderno* completo, não com o roster *clássico*. Isso é uma pendência de design, não uma pesquisa técnica — ver abaixo.

### B) Nível máximo / progressão

- As fontes consultadas **não confirmam** oficialmente um cap histórico de nível 400 para a era de lançamento — isso aparece de forma recorrente em guias de **servidores privados** (ex.: sistemas de "Reset" a partir do nível 400), não em fonte primária da Webzen sobre o lançamento original. É um número amplamente repetido pela comunidade, mas que ainda não consegui cravar com uma fonte primária e oficial da era 97d/99i.
- Isso **não conflita** com nossa decisão já aprovada de progressão 1–400 — é uma meta de design nossa, independente de ser ou não o cap exato do servidor oficial original.
- Mecânica confirmada pela Wikipédia: a maioria das classes ganha 5 pontos de atributo por nível; Magic Gladiator e Dark Lord ganham 7.

### C) Outros fatos estruturais (contexto, não decisão)

- Desenvolvido/publicado pela Webzen (Coreia do Sul); lançamento na Coreia em 19/11/2001; inspirado em *Diablo*.
- 4 atributos centrais: Força, Agilidade, Vitalidade, Energia (Dark Lord tem um quinto, Comando).
- Mapas iniciais: Lorencia (maioria das classes), Noria (Fairy Elf), Elveland (Summoner).
- Eventos clássicos citados: Blood Castle, Devil Square, Chaos Castle, Castle Siege.

### Resolução (decisão aprovada #10 em `DECISIONS.md`)

Optamos pela opção **(a)**: as 3 classes clássicas originais (Dark Knight, Dark Wizard, Fairy Elf) como base, com as 13 classes/evoluções restantes até completar 16 sendo **criações próprias e originais** do projeto — sem copiar nomes/conceitos do roster moderno do MU oficial. Os nomes e árvores de evolução específicos dessas 13 classes ainda estão pendentes de design (não são uma pesquisa técnica, e sim trabalho de game design a fazer).

## Comparação

| | OpenMU | MU Linux 97K |
|---|---|---|
| Natureza | Código aberto (MIT) | Binário fechado, origem incerta |
| Linguagem/Stack | C#, .NET 10 | Binários nativos legados (origem comercial) |
| Banco de dados | PostgreSQL (EF Core) | MySQL |
| Era de referência | Season 6 Episode 3 | ~0.97k (próxima da referência 97d/99i do projeto) |
| Uso recomendado | Referência de **arquitetura e protocolo** | Referência de **comportamento/conteúdo** — ⚠️ pendente avaliação legal |

## Decisões Impactadas

Itens em [`../Documentation/DECISIONS.md`](../Documentation/DECISIONS.md) que esta pesquisa informa:

- ✅ **"MU Linux 97K" descartado como fonte** (decisão #9) — resolvido após análise de risco jurídico: é material de origem incerta (provável cópia não autorizada do servidor comercial da Webzen), sem o amparo legal mais ambíguo que a engenharia reversa pode ter, e o histórico de outras publicadoras (Blizzard/WoW, Gravity/Ragnarok, Gameforge/Metin2) mostra que ação legal contra servidores privados — mesmo não monetizados — é uma prática recorrente na indústria. A ausência de casos documentados contra MU especificamente não é garantia de legalidade.
- 🟡 **PostgreSQL (proposto):** o uso de PostgreSQL no OpenMU é um precedente a favor, mas não é motivo suficiente por si só para aprovar a decisão — MU Linux 97K usava MySQL, mas essa fonte foi descartada, então deixa de ser um contraponto relevante.
- ⬜ **Especificação do protocolo próprio:** o detalhamento de cabeçalhos (`C1`–`C4`) e criptografia do OpenMU é uma referência útil de *como um protocolo MU costuma ser estruturado*, não uma decisão de adotar o mesmo formato.
- ⬜ **Lista nominal das 16 classes e evoluções clássicas / curva 1–400:** requer pesquisa adicional dedicada a **fontes públicas e legítimas** (wikis, guias de fãs, notas de patch arquivadas, vídeos de gameplay da era 97d/99i) — nova pendência aberta em `DECISIONS.md`, já que "MU Linux 97K" não pode mais ser usado para isso.

## Fontes

- [MUnique/OpenMU (GitHub)](https://github.com/MUnique/OpenMU)
- [MUnique/OpenMU — QuickStart](https://www.github.com/MUnique/OpenMU/blob/master/QuickStart.md)
- [DeepWiki — MUnique/OpenMU](https://deepwiki.com/MUnique/OpenMU)
- [Docker Hub — emapupi/mu-linux-97k](https://hub.docker.com/r/emapupi/mu-linux-97k) *(identificado, não acessado/baixado)*
- [The Lawbringer: A primer on private servers (Engadget)](https://www.engadget.com/2011/01/28/the-lawbringer-a-primer-on-private-servers/)
- [Blizzard sues private World of Warcraft server (GameDev.net)](https://gamedev.net/news/blizzard-sues-private-world-of-warcraft-server-for-large-scale-egregious-and-ongoing-infringement-of-blizzards-intellectual-property-r3941/)
- [Gravity takes legal action against Ragnarok Online rogue servers](https://mmos.com/news/gravity-is-taking-legal-action-against-ragnarok-online-rogue-servers)
- [Gameforge closes large private server for Metin2 (mein-mmo.de)](https://mein-mmo.de/en/gameforge-privat-server-metin2,367497)
- [Wikipédia (EN) — MU Online](https://en.wikipedia.org/wiki/MU_Online)

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-27 | Documento criado como template, na Etapa 1 (Estruturação Oficial). |
| 2026-11-27 | Preenchido com pesquisa inicial sobre OpenMU e MU Linux 97K (Etapa 2, via busca na web — nenhum download/execução realizado). |
| 2026-11-27 | Pesquisa de risco jurídico concluída; "MU Linux 97K" descartado como fonte (decisão aprovada em `DECISIONS.md` #9). |
| 2026-11-27 | Pesquisa inicial sobre classes/evoluções/progressão usando apenas fontes públicas (Wikipédia). Identificada pendência de design: roster clássico (3 classes) vs. roster moderno completo (16 classes). |
| 2026-11-27 | Pendência resolvida: 3 classes clássicas + evoluções próprias originais até completar 16 (decisão #10 em `DECISIONS.md`). |
