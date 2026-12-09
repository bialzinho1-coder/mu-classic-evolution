# Validação da biblioteca de skills de conhecimento

> Catálogo: [`CATALOGO.md`](CATALOGO.md) · Formato: [`MODELO_DE_SKILL.md`](MODELO_DE_SKILL.md) · Manutenção: [`MANUTENCAO.md`](MANUTENCAO.md) · Matriz: [`MATRIZ_AGENTES_SKILLS.md`](MATRIZ_AGENTES_SKILLS.md)
>
> Cada revisão periódica acrescenta uma seção datada no fim. Nada aqui é apagado.

## Validação de 2026-12-09 (criação da biblioteca)

### Resumo

| Conferência | Quem | Resultado |
|---|---|---|
| Cabeçalho, seções, arquivos de apoio, links, existência de cada `arquivo:linha` e de cada decisão citada | Script `python Tools/Docs/validar_skills.py` | **0 erros** nas 23 skills depois das correções; saída final na seção "Fechamento" |
| Formato de skill do Claude Code | `claude plugin validate .claude/skills` (Claude Code 2.1.332) | **Passou** |
| Verdade das citações e das afirmações, skills de engenharia (6) | `qa-security-engineer` | 77 citações abertas: 69 batem, 4 em parte, 4 não batem. 1 grave, 7 médios, 14 leves: **todos corrigidos**. [Relatório](../Reports/2026-12-09_biblioteca_skills/REVISAO_ENGENHARIA.md) |
| Conferência contra as palavras do Diretor, skills de design e produto (17) e a integração | `project-critic` | Cerca de 45 citações abertas, nenhuma errada; 3 contas refeitas, certas. Veredito **REPROVADO** na primeira leitura por dois graves de integração; 6 médios e 6 leves. Situação de cada um abaixo. [Relatório](../Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md) |
| Teste de uso por um agente sem contexto | `mu-game-designer` | Executou a avaliação de uma ideia só com a biblioteca; apontou dois passos ambíguos, corrigidos. Detalhe abaixo |
| Amostra do Game Director durante a escrita | Conversa principal | Lotes A, B, C e D: duas a quatro afirmações por lote abertas no código, todas bateram |

### O que o script confere e o que não confere

Confere: `name` igual à pasta; `description` presente e dentro do limite da listagem; ausência de `context: fork` e de `disable-model-invocation`; as 13 seções na ordem; `SKILL.md` com até 200 linhas; `references/fundamentos.md`, pelo menos um exemplo e a lista de conferência; todo arquivo de apoio citado no `SKILL.md`; todo link relativo; todo `arquivo.ext:linha` apontando para arquivo que existe e que tem aquela linha; toda decisão `#N` presente no índice; toda skill citada existente.

**Não confere:** se a linha citada diz o que a skill afirma; se a afirmação sobre outro jogo está no relatório de pesquisa; se o procedimento é executável. Isso foi conferido por amostra pelas revisões abaixo, não por inteiro.

### Revisão das skills de engenharia (`qa-security-engineer`)

Vereditos: `event-scheduling` aprovada; `multiplayer-netcode-performance`, `server-authority-anticheat`, `database-persistence`, `telemetry-analytics` e `pvp-playtesting` aprovadas com ressalvas. Nenhuma decide pelo Diretor; nenhum defeito inventado.

| Achado | Correção |
|---|---|
| G1: exemplo de `telemetry-analytics` com 60% na máquina do Caos de +10 para +11 (o código tem 55%) | Corrigido; as outras chances do exemplo foram conferidas |
| M1: resposta acima de 65.535 bytes descrita como pacote corrompido | Reescrito: o servidor lança exceção e encerra a conexão |
| M2: sequência de pacotes não conferida tratada como brecha para o jogador trapaceiro | Separadas as duas ameaças: repetição pela rede × idempotência |
| M3 e M4: corridas da troca (J1 e J3) mal descritas | Corrigidas; J3 pode criar ou destruir Zen conforme o lado; seguem "a confirmar com teste" |
| M5: sessão única (P-01) com duas categorias de decisão | Uma só: categoria A enquanto a regra do original não for confirmada |
| M6: IP do jogador no log em mais pontos do que a skill dizia | Listados os 12 registros; segue "levar a especialista" |
| M7: frase entre aspas de fonte não lida | Parafraseada e marcada |
| 14 leves | Corrigidos |

As seis skills estão na versão 1.1. A marca `(trecho)` ou `(C)` foi posta em 65 citações de fonte.

### Conferência das skills de design e produto (`project-critic`)

O que o crítico confirmou: nenhuma skill trata como aprovado território, fortaleza, caravana, recompensa por cabeça, ranking, temporada, arena, duelo, campeão por classe, boss de mundo, monetização, portal ou ferramenta de GM; nenhum valor de balanceamento fixado; a frase "O PvE é o meio. O PvP é a finalidade." aparece como diretriz com oficialização pendente; os agentes só ganharam seções novas.

| Achado | Situação |
|---|---|
| G1: `ip-independence` citada por vários arquivos e ainda não entregue no momento da leitura | Resolvido: a skill foi entregue no mesmo dia; o script deixou de acusar skill inexistente |
| G2: este arquivo não existia; o teste de uso do item 9 do modelo não estava registrado | Resolvido por este documento. O teste de uso foi feito para a porta de entrada (`mmorpg-game-design` + `competitive-pvp`), **não** para cada skill: ver "O que não foi validado" |
| M1: a ressalva "fonte lida só pelo trecho da busca" não era repassada | Ver "Fechamento" |
| M2: frase atribuída ao Diretor que ele não escreveu (`player-retention`) | Ver "Fechamento" |
| M3: filtro das dez perguntas ausente em duas skills e em seis listas | Ver "Fechamento" |
| M4: passos 12 a 14 fora da ordem do Diretor em `mmorpg-game-design` | Ver "Fechamento" |
| M5: fichas de domínio sem dizer que são anexo da ficha principal | Ver "Fechamento" |
| M6: "contra-ataques" e "recompensas competitivas" sem skill dona | Ver "Fechamento" |
| Leves L1 a L6 | Ver "Fechamento" |

### Teste de uso

Tarefa dada ao `mu-game-designer`, sem dizer que skill usar: avaliar a ideia de "caçadores de recompensa" pelo método do projeto, sem propor regra.

- **Funcionou:** entregou o problema como Hipótese, o estado real do PK com decisão e arquivo:linha, o que a pesquisa diz com fonte e grau, as dez perguntas respondidas uma a uma, riscos, o que medir e o que depende do Diretor. Pelo relato dele, cerca de 85% do conteúdo veio dos arquivos da biblioteca, do código e da pesquisa.
- **Não fez:** não abriu a ficha de proposta, o exemplo nem as skills dos passos 8 a 10 (`pvp-balancing`, `mmorpg-economy`).
- **Defeitos que apontou, corrigidos em `mmorpg-game-design` 1.1:** o passo "pedir as análises às skills" era inexecutável por um especialista (que não aciona outro agente) e passou a "abra e aplique você mesmo, ou registre como pendente"; faltava dizer que numa avaliação a entrega é a ficha e não a "regra proposta" da skill `pesquisar-mecanica-mu`; faltava o caminho do `DECISIONS.md` e o significado da coluna do índice.
- **Limite do teste:** o agente rodou com a definição antiga. O Claude Code lê `.claude/agents/*.md` ao abrir a sessão; as seções "Biblioteca de conhecimento" e a pré-carga de `mmorpg-game-design`, gravadas no meio da sessão, **não chegaram a ele**. Ele achou as skills procurando no repositório.

### O que não foi validado

- **A pré-carga e as tabelas dos agentes em uso real.** Conferir na próxima sessão aberta em `C:\MUClassicEvolution`: pedir ao `mu-game-designer` uma avaliação e perguntar se o filtro já estava no contexto; pedir ao `backend-multiplayer-engineer` uma mensagem nova e ver se ele abre `server-authority-anticheat`.
- **O custo de contexto das descrições na listagem** (comando `/context` numa sessão nova). As 36 descrições somam cerca de 13 mil caracteres.
- **Teste de uso skill por skill.** Só a porta de entrada foi exercitada por um agente. As outras 21 foram lidas por revisor, não usadas numa tarefa.
- **As referências de mercado por inteiro.** O crítico não tirou amostra de mercado em `classic-progression`, `itemization-design`, `mmorpg-economy`, `live-operations`, `game-feel-juice` e `competitive-benchmarking`. Mais da metade das 370 fontes da pesquisa foi lida só pelo trecho da busca.
- **Nenhuma corrida, duplicação ou falha descrita nas skills foi reproduzida.** Nenhum teste rodou nesta missão (o servidor do Diretor estava ligado). Tudo isso está marcado "a confirmar com teste".
- **Nenhum playtest alimentou as skills.** Os exemplos são cálculos sobre o código, não medidas de jogo.

### Fechamento

Correções dos achados do crítico nas 17 skills de design e produto (todas subiram a versão menor, com linha no Histórico):

| Achado | O que foi feito |
|---|---|
| M1 | 198 grupos de citação marcados com `(trecho)` ou `(C)` conforme a bibliografia dos relatórios 01 a 05, com legenda nos `references/fundamentos.md`; cinco afirmações rebaixadas a Hipótese (restrição de troca como antipadrão, em `mmorpg-economy`; título de campeão por classe, em `ranking-matchmaking`; gatilho de revolta, em `game-monetization`) |
| M2 | "o Diretor quer mundo perigoso" trocado pelas palavras dele, entre aspas, em `player-retention` |
| M3 | Filtro citado em `live-operations` e `game-feel-juice`; item nas listas de `classic-progression`, `itemization-design`, `mmorpg-economy`, `live-operations` e `game-feel-juice`; em `competitive-benchmarking` como encaminhamento; `ip-independence` sem o item, por não produzir proposta de mecânica |
| M4 | `mmorpg-game-design` 1.2: passo 12 protótipo, 13 playtest do protótipo, 14 implementação; o teste ao vivo da funcionalidade inteira fica no 15 |
| M5 | Linha de anexo da ficha principal em 11 fichas de domínio |
| M6 | Contra-ataques definidos em `pvp-balancing/references/fundamentos.md`; recompensas competitivas em `mmorpg-economy/references/fundamentos.md` §7, com o inventário conferido no código |
| L1, L2, L4, L5 | Corrigidos |
| L3 | Em parte: cinco descrições encurtadas; o custo real da listagem segue sem medida |
| L6 | Em parte: `combat-design` e `competitive-pvp` apontam `pvp-balancing` como fonte de verdade do caminho do golpe em PvP; o texto continua nas três |

**Reconferência do `project-critic`** (seção "Reconferência" do [relatório](../Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md)): G1, G2, M1 a M6, L1, L2 e L5 resolvidos, conferidos por amostra (marcas de trecho de três skills contra a bibliografia; a tabela dos 16 passos; as duas definições novas com as citações de código); L3 e L6 em parte; L4 não aberto. As 16 skills de design e produto e a integração: **APROVADO COM RESSALVAS**. A `ip-independence`, lida pela primeira vez, foi **reprovada por um ponto (G3)**: tratava a decisão #165 como "aprovada e em vigor" e aceitava arte CC0 sem o "sim" do Diretor, quando a #165 está "Aguardando o Diretor". O crítico escreveu que, com o G3 corrigido e o validador rodado, a biblioteca pode ir ao Diretor como aprovada com ressalvas, sem nova rodada dele.

**G3 corrigido** (`ip-independence` 1.2): a #165 passou para "Registrado e aguardando o Diretor"; o procedimento e a lista de recurso novo exigem o "sim" do Diretor para cada download. **Esta correção não foi relida pelo crítico.**

Saída final dos validadores, depois de todas as correções:

```
36 skills (23 de conhecimento, 13 de procedimento); descrições somam 13004 caracteres; citações arquivo:linha 1190 de 1190 apontam para arquivo e linha que existem.
ERROS: 0   AVISOS: 0
claude plugin validate .claude/skills: Validation passed
```

**Ressalvas que seguem de pé:** as listadas em "O que não foi validado"; o texto do caminho do golpe em PvP repetido em três skills; o orçamento das descrições sem medida; e o fato de que mais da metade das fontes de mercado foi lida só pelo trecho da busca (agora marcado citação por citação).
