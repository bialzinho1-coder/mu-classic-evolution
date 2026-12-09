# Manutenção da biblioteca de skills de conhecimento

> Formato de cada skill: [`MODELO_DE_SKILL.md`](MODELO_DE_SKILL.md) · Catálogo: [`CATALOGO.md`](CATALOGO.md) · Quem usa o quê: [`MATRIZ_AGENTES_SKILLS.md`](MATRIZ_AGENTES_SKILLS.md) · Última validação: [`VALIDACAO.md`](VALIDACAO.md)
>
> Criado em 2026-12-09, a pedido do Diretor ("uma biblioteca profissional, modular, reutilizável e continuamente aprimorável").

Uma skill envelhece de três jeitos: o **projeto** muda (código, decisão nova), o **mundo** muda (um jogo de referência muda de regra, uma lei entra em vigor, uma fonte sai do ar) e o **uso** ensina (um playtest ou uma revisão mostra que o procedimento falha). Este documento diz quem atualiza o quê, quando, e o que nunca se atualiza sem o Diretor.

## 1. A regra que vem antes de todas

**Uma skill descreve; não decide.** A seção "Estado no projeto" de cada skill é um retrato do que o Diretor aprovou e do que o código faz. Ela é atualizada para **acompanhar** uma decisão, nunca para **antecipar** uma.

- Decisão oficial não é modificada por atualização de skill. Se a revisão de uma skill mostrar que uma regra aprovada parece errada, desatualizada ou em conflito com outra, isso vira **pendência para o Diretor** (skill `decisao-estrategica`, categoria A quando for regra do jogo), e a skill passa a registrar a divergência em "Estado no projeto", sem corrigir nada.
- Sistema sem decisão aprovada continua marcado **não aprovado**, por mais que a pesquisa o recomende.
- Número de balanceamento, taxa, prêmio ou preço só entra numa skill se já estiver no código ou numa decisão, citado com arquivo:linha ou número.
- Divergência entre documento e código: a skill aponta para o código e para a decisão, registra a divergência e não "conserta" o documento (correção de documento de design é do `documentation-research-specialist`, com o caminho da governança).

## 2. Gatilhos de revisão

| Gatilho | O que rever | Quem | Prazo |
|---|---|---|---|
| Decisão nova ou substituída que toca um sistema coberto | "Estado no projeto" das skills que citam o sistema (buscar o número e o nome do sistema em `.claude/skills/`) | Quem registra a decisão (skill `atualizar-documentacao`) | Na mesma entrega |
| Código de um arquivo citado mudou | As linhas `arquivo:linha` das skills que citam o arquivo | Quem fez a mudança; o QA confere na revisão | Na mesma entrega |
| Playtest, teste de carga ou incidente trouxe aprendizado | Procedimento, erros comuns e checklist da skill usada; exemplo novo se o caso ensinar | O agente que conduziu, com o relatório do playtest como fonte | Até fechar o relatório |
| Um agente usou a skill e ela o levou a erro, ou faltou algo | O trecho que falhou; registrar no histórico o que aconteceu | O agente relata ao Game Director, que manda corrigir | Na mesma rodada |
| Fonte externa mudou, saiu do ar ou foi desmentida | `references/fundamentos.md` e a bibliografia da pesquisa | `documentation-research-specialist` | Na revisão periódica |
| Lei ou termo de plataforma mudou (loot box, dados pessoais, loja) | `game-monetization`, `telemetry-analytics`, `ip-independence`, `live-operations` | `documentation-research-specialist`; o ponto jurídico vai ao Diretor como "levar a especialista" | Quando souber |
| Versão nova do Claude Code muda como skills e agentes funcionam | `MODELO_DE_SKILL.md`, os cabeçalhos das skills e dos agentes | Game Director | Antes de mexer em agente |
| Revisão periódica | A biblioteca inteira, pela lista da seção 4 | Game Director coordena; `project-critic` confere | A cada fechamento de era do roadmap, ou a cada três meses, o que vier antes |

## 3. Como atualizar uma skill

1. Leia a skill inteira e o que motivou a mudança (a decisão, o diff, o relatório).
2. Altere o mínimo. Conhecimento extenso vai para `references/`; o `SKILL.md` continua curto.
3. Confira de novo no código cada `arquivo:linha` do trecho alterado. Linha que você não abriu não é citada como conferida.
4. Atualize "Última revisão" e "Versão" na tabela de identificação e acrescente uma linha no "Histórico": data, o que mudou, por quê (com o número da decisão, o commit ou o relatório).
5. Passe a conferência do [`MODELO_DE_SKILL.md`](MODELO_DE_SKILL.md) (os nove itens).
6. Se a mudança altera para que a skill serve, atualize a `description` do cabeçalho, a linha dela no [`CATALOGO.md`](CATALOGO.md) e, se mudou quem a usa, a [`MATRIZ_AGENTES_SKILLS.md`](MATRIZ_AGENTES_SKILLS.md).
7. Entregue no relatório da rodada: skill, versão antiga e nova, motivo.

### Versão

`MAIOR.MENOR`, por skill.

- **MENOR** (1.0 → 1.1): correção de linha citada, fonte nova, exemplo novo, texto mais claro, "Estado no projeto" acompanhando uma decisão.
- **MAIOR** (1.x → 2.0): mudou o procedimento, o escopo ou a fronteira com outra skill. Exige revisão independente (seção 5) antes de valer.

### Criar, juntar ou aposentar uma skill

- **Criar:** só quando houver uso real que nenhuma skill cobre e que não cabe como arquivo de `references/` de uma existente. Justificar no catálogo (por que não é parte de outra). Skill genérica, rasa ou redundante não entra.
- **Juntar:** quando duas skills são sempre lidas juntas ou repetem conteúdo. A que sai deixa uma linha no catálogo dizendo para onde foi.
- **Aposentar:** quando o sistema deixa de existir por decisão do Diretor. A pasta sai, o catálogo guarda a linha com a data e o motivo.
- Criar, juntar ou aposentar skill é decisão do Game Director (categoria C: organização da equipe), relatada ao Diretor. **Criar, trocar ou excluir agente** não é: espera o "sim" do Diretor.

## 4. Revisão periódica (lista)

Para cada skill:

- [ ] Os arquivos e linhas citados em "Estado no projeto" ainda existem e dizem o que a skill diz (amostra de pelo menos cinco citações por skill; todas, se alguma falhar).
- [ ] As decisões citadas continuam valendo (não foram substituídas: conferir no `Documentation/Decisions/INDEX.md`).
- [ ] O que está marcado "não aprovado" continua sem decisão; o que ganhou decisão foi atualizado.
- [ ] As divergências registradas (documento × código) continuam abertas; as resolvidas saíram.
- [ ] As fontes de grau A e B citadas continuam no ar; fonte perdida é marcada, não apagada.
- [ ] Há aprendizado de playtest, teste de carga ou incidente desde a última revisão que ainda não entrou.
- [ ] A skill foi usada desde a última revisão? Skill que ninguém usa em duas revisões seguidas é candidata a juntar ou aposentar.
- [ ] `SKILL.md` segue curto (até cerca de 200 linhas) e sem repetir outra skill.

Para a biblioteca:

- [ ] `claude plugin validate .claude/skills` (ou a conferência de cabeçalho equivalente) passa em todas.
- [ ] O catálogo lista exatamente as pastas que existem.
- [ ] A matriz cita só skills e agentes que existem.
- [ ] O custo de contexto das descrições está dentro do orçamento da listagem (comando `/context` numa sessão do projeto).
- [ ] O resultado da revisão foi acrescentado ao [`VALIDACAO.md`](VALIDACAO.md) com data.

## 5. Quem revisa quem

- Skill de design: escrita ou alterada por um agente, revista pelo `mu-game-designer` (fidelidade ao jogo) e pelo `project-critic` (contra as palavras do Diretor).
- Skill de engenharia: revista pelo `software-architect` (estado do código) e pelo `qa-security-engineer` (risco e teste).
- Ninguém revisa a própria alteração. Mudança de versão MAIOR passa pelos dois revisores da família.
- O detalhe por skill está na [`MATRIZ_AGENTES_SKILLS.md`](MATRIZ_AGENTES_SKILLS.md).

## 6. Pesquisa e fontes

- A biblioteca de referências é `Documentation/Research/Competitivo/` (relatórios numerados, cada um com bibliografia em tabela: URL, data de acesso, época coberta, grau A, B ou C, e se foi lida inteira ou só pelo trecho da busca). A porta de entrada é a skill `competitive-benchmarking`.
- Pesquisa nova não reescreve relatório antigo: ganha número novo ou uma seção datada de "Atualização" no fim do relatório do tema. O que foi desmentido fica riscado com a data e a fonte nova.
- Afirmação sem fonte entra como **Hipótese**; fonte lida só pelo trecho da busca não sustenta sozinha uma recomendação.
- Outro jogo é estudo, não conteúdo: nada de código, arte, texto, mapa, nome ou interface copiados (skill `ip-independence`).
- Nas buscas não se cita o projeto, o Diretor nem dado dele.

## 7. O que sempre espera o Diretor

- Mudar a visão oficial do jogo, ou oficializar uma diretriz (por exemplo, "o PvE é o meio, o PvP é a finalidade").
- Criar ou mudar mecânica, regra aprovada ou valor de balanceamento.
- Aprovar qualquer sistema hoje marcado "não aprovado" nas skills.
- Corrigir uma divergência entre regra aprovada e código quando a correção muda o jogo para o jogador.
- Criar, trocar ou excluir agente.
- Dependência nova, serviço pago, download, commit e push.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação | Missão da biblioteca central de skills |
