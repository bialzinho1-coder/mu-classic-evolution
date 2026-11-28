# Resumo Executivo — Engenharia Reversa (Fases 1-4)

> Documento final da investigação técnica de [OpenMU](https://github.com/MUnique/OpenMU) e Mu-Linux 97k (EmanuelCatania), clonados em `Research/` por decisão do usuário. Objetivo: entender arquitetura/sistemas de dois projetos de referência para informar o design próprio do MU Classic Evolution — nunca copiar código, assets ou conteúdo. Ver [`DECISIONS.md`](../DECISIONS.md) decisão #9 (revisada) para o histórico desta autorização.

## Visão geral do que foi investigado

Dois repositórios foram clonados localmente e auditados só por leitura (nenhum arquivo modificado, nada executado):

- **OpenMU** (`Research/OpenMU`) — emulador open-source (MIT) em C#/.NET, mirando Season 6. Auditoria completa em [`OPENMU_AUDIT.md`](OPENMU_AUDIT.md).
- **Mu-Linux 97k** (`Research/Mu-LinuxMUClassicEvolution`) — servidor+cliente em C++, mirando a era clássica 0.97k (mais próxima da nossa referência 97d/99i). Auditoria completa em [`MULINUX_AUDIT.md`](MULINUX_AUDIT.md).

As duas auditorias (Fase 1) seguiram a mesma estrutura: Arquitetura, Rede/Protocolos, Sistemas de Gameplay, Persistência, Segurança — cada conclusão citando arquivo e, quando possível, classe/método. A comparação (Fase 2) está em [`SYSTEM_COMPARISON.md`](SYSTEM_COMPARISON.md), com aprofundamento temático em [`NETWORK_PROTOCOL_RESEARCH.md`](NETWORK_PROTOCOL_RESEARCH.md) e [`GAMEPLAY_SYSTEMS_RESEARCH.md`](GAMEPLAY_SYSTEMS_RESEARCH.md).

## ⚠️ Licenças e Restrições — Consolidado

| Repositório | Licença do código | Assets | Risco |
|---|---|---|---|
| **OpenMU** | MIT confirmada (`LICENSE`, copyright MUnique 2017) | Não inclui assets de jogo (imagens/sons/modelos). Arquivos `.att` de terreno (colisão de mapas) têm **origem não confirmada** — podem ou não derivar do cliente original da Webzen; não têm cabeçalho de licença próprio | Baixo para o código; indeterminado (tratar com cautela) para os `.att` |
| **Mu-Linux 97k** | MIT declarada (`LICENSE`, copyright Emanuel B. Catania, 2026) para o código em `src/`/`Source/` | **O próprio projeto admite por escrito** que os assets em `bin/Client/Data/` (~498 MB: modelos, texturas, mapas, nomes de monstros/NPCs) são copyright da WebZen Inc. e **não** cobertos pela licença MIT — mas os redistribui mesmo assim | **Confirmado, não hipotético.** Cliente é descrito como reconstrução via engenharia reversa do binário original; origem do código do servidor ("Kayito's sources") não confirmada |

**Regra vigente (decisão #9 revisada em `DECISIONS.md`): nenhum asset do Mu-Linux (textura, modelo, mapa, nome de monstro/NPC/item original) será usado, referenciado ou copiado em qualquer forma, nem como inspiração visual direta.** Apenas código/arquitetura/protocolo de ambos os repositórios seguem como referência de leitura — e mesmo assim, os `.att` do OpenMU e a proveniência do servidor do Mu-Linux têm origem não totalmente esclarecida, então tratamos qualquer dado de mapa/colisão herdado de qualquer um dos dois com a mesma cautela.

## FASE 3 — Classificação de Compatibilidade

| Sistema | Classificação | Justificativa |
|---|---|---|
| Arquitetura geral (separação em serviços/plugins) | **1. Referência arquitetural** | Plugin system do OpenMU e separação em 4 processos do Mu-Linux são bons modelos para decidir nossa própria divisão de serviços |
| Protocolo de rede (formato de pacote) | **4. Implementar do zero** | Decisão já aprovada: protocolo próprio; o formato `C1`-`C4` é convenção da Webzen que ambos reproduzem por compatibilidade — não precisamos herdar |
| Criptografia/segurança de transporte | **1. Referência arquitetural** | O modelo do Mu-Linux (ECDH + assinatura + AEAD) é um bom *padrão de qualidade* a seguir conceitualmente; o do OpenMU é referência do que **não** fazer (admitidamente quebrado) |
| Autoridade do servidor / validação de ações | **1. Referência arquitetural** | Confirma e reforça nossa própria decisão já tomada em `ARCHITECTURE.md` — servidor deve ser a fonte de verdade |
| Anti-cheat (velocidade, movimento, taxa de pacotes) | **1. Referência arquitetural** | Os valores de configuração do Mu-Linux (`AttackCheckScale`, `MoveCheckBudget` etc.) mostram *que tipo* de checagem é necessária; os valores numéricos exatos são deles, não nossos |
| Persistência / modelagem de banco | **3. Precisa ser adaptado** | Conceitos de modelagem (ex.: separar config de jogo de dados de conta) são úteis, mas nosso banco é Postgres (proposto) com schema próprio — nem o EF Core do OpenMU nem o SQL nativo do Mu-Linux serão usados diretamente |
| Classes/atributos (as 3 clássicas já definidas) | **2. Referência de gameplay** | Confirma o padrão de 4 atributos já conhecido; não traz dados novos |
| Classes/atributos (as 12 restantes do roster de 15) | **5. Não se aplica** | Mu-Linux não as implementa (roadmap próprio as marca como futuro); OpenMU não foi auditado em profundidade suficiente nessa área nesta passada — ver pendência em `GAMEPLAY_SYSTEMS_RESEARCH.md` |
| Sistema de "Reset"/evolução de nível | **3. Precisa ser adaptado** *(ou 5, pendente decisão)* | Presente nos dois, mas **ainda não é uma decisão aprovada** do nosso projeto se queremos esse sistema — ver pendência nova |
| Combate (existência do sistema) | **1. Referência arquitetural** | Confirma separação ação-cliente vs. cálculo-servidor |
| Combate (fórmulas/valores) | **4. Implementar do zero** | Números e fórmulas são autorais de cada projeto |
| Itens/inventário/drops (estrutura) | **2. Referência de gameplay** | Útil como checklist de subsistemas (opções de item, gerador de drop plugável) |
| Itens/inventário/drops (dados/balanceamento) | **4. Implementar do zero** | — |
| Mapas/movimentação (mecanismo) | **1. Referência arquitetural** | "Area of interest" (OpenMU) e "orçamento de movimento" (Mu-Linux) são padrões de engenharia válidos |
| Mapas (dados/colisão/arte) | **5. Não se aplica** | Nosso cliente é em Godot; dados de mapa são nossos, nunca herdados (e os de ambos os repos têm proveniência incerta ou confirmadamente proibida) |
| Eventos de mapa específicos (Blood Castle, Castle Siege, etc.) | **2. Referência de gameplay** *(como opções, não decisão)* | Nenhum evento específico foi aprovado — esta pesquisa só apresenta o cardápio de opções históricas |
| Party/Guildas/Comércio/Quests (existência) | **2. Referência de gameplay** | Confirma que são sistemas esperados em um MMORPG deste gênero |
| Deploy/Docker/Pterodactyl | **1. Referência arquitetural** | Útil independentemente do conteúdo de jogo, para quando chegarmos à fase de infraestrutura |
| Assets visuais/sonoros/mapas do Mu-Linux | **5. Não se aplica** | Proibido pela decisão #9 revisada — risco legal confirmado |
| Qualquer dado do cliente original da Webzen (via qualquer um dos dois repos) | **5. Não se aplica** | Nosso cliente é 100% original em Godot 4.x |

## Recomendação de próxima fase técnica

1. **Resolver as duas pendências de design que esta pesquisa revelou** (sistema de Reset; quais eventos clássicos incluir) — decisões do usuário, não technical.
2. **Avançar para a Etapa 3 do `ROADMAP.md` (Especificação do Protocolo)**, agora informada pelo `NETWORK_PROTOCOL_RESEARCH.md`: definir formato de pacote próprio e escolher biblioteca de criptografia em C#/.NET equivalente em qualidade ao modelo X25519/EdDSA/XChaCha20-Poly1305 do Mu-Linux (ex.: `libsodium`/`NSec` para .NET).
3. Manter os dois repositórios em `Research/` apenas como referência de leitura contínua (nunca copiar código/assets) enquanto a Etapa 4 (Fundação do Servidor) avança.
4. Se o roster completo de 15 classes precisar de mais referência de atributos/habilidades, considerar uma auditoria complementar focada especificamente na pasta `src/DataModel/Configuration/` do OpenMU (não coberta em profundidade nesta passada).
