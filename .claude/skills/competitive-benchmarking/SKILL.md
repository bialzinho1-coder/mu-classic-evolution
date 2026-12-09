---
name: competitive-benchmarking
description: Estudar outro jogo com método para o MU Classic Evolution - formular a pergunta, escolher jogos e época (clássico × moderno), fontes A/B/C, ler notas de atualização e postmortems, separar o que o jogo fez do que deu certo, registrar o que não se confirmou e transformar o achado em pergunta para o projeto. Porta da biblioteca de pesquisa competitiva. Use antes de citar outro jogo numa proposta.
user-invocable: false
---

# competitive-benchmarking — estudar outro jogo com método

## Identificação

| Campo | Valor |
|---|---|
| Nome | `competitive-benchmarking` |
| O que é | Método de estudo comparativo de jogos e a porta de entrada da biblioteca `Documentation/Research/Competitivo/` |
| Agentes responsáveis | `documentation-research-specialist` (pesquisa e registro), `mu-game-designer` (leitura de design e tradução em pergunta), `project-critic` (confere fonte e conclusão), qualquer agente que cite outro jogo |
| Última revisão | 2026-12-09 |
| Versão | 1.2 |

## Finalidade

A metodologia do Diretor começa por "pesquisa" e manda: "Nenhuma funcionalidade deverá ser implementada apenas porque existe em outro MMORPG" (diretriz de 2026-12-09, oficialização pendente). Outros jogos são estudo, não fonte de conteúdo. Esta skill ensina a fazer a pergunta certa, achar a resposta na pesquisa que já existe (o índice está em `references/`), estudar o que falta com fonte e grau, e devolver ao projeto uma **pergunta medível**, nunca um "copiar". Sem método, o agente traz o que o jogo fez como se fosse o que funcionou.

## Use quando / Não use quando

**Use quando:** uma proposta, análise ou skill for citar outro jogo; alguém disser "no jogo X é assim"; for preciso saber o que já foi pesquisado sobre um assunto; a pesquisa existente não cobrir a pergunta e for preciso estudar mais; for preciso conferir o grau de uma fonte antes de uma recomendação.

**Não use quando:**
- a pergunta for como uma mecânica funciona no **MU Online original**: `pesquisar-mecanica-mu` (com OpenMU como referência de leitura, MIT);
- for o limite entre referência e cópia, nomes, marcas, arte, licença: `ip-independence`;
- for pesquisa técnica de ferramenta, biblioteca ou motor: `documentation-research-specialist`; repositório pronto para usar: agente `github-scout`;
- já houver skill de design do tema: ela usa esta para a parte de mercado e decide o resto (`competitive-pvp`, `castle-siege`, `ranking-matchmaking`, `mmorpg-economy`, `game-monetization`, `player-retention`, `live-operations` e as demais);
- for transformar o achado em proposta: `mmorpg-game-design` (filtro) e `decisao-estrategica`.

## Estado no projeto

Conferido em 2026-12-09.

**A biblioteca de pesquisa existe:** cinco relatórios em `Documentation/Research/Competitivo/` (01 cercos e guildas; 02 PvP aberto, PK, spots, bosses; 03 arenas, rankings, balanceamento; 04 economia, monetização, retenção, operação; 05 engenharia multijogador), todos com acesso em 2026-12-09, convenção Confirmado / Confirmado (trecho ou resumo) / Hipótese e bibliografia com grau. **370 fontes** no total: A 167, B 171, C 32 (contagens declaradas no fim de cada relatório). Mapa por assunto, jogos e lacunas: `references/indice-da-pesquisa.md`.

**Regras que já valem:**
- Afirmação sem fonte é Hipótese; fonte lida só pelo trecho da busca não sustenta sozinha uma recomendação; pesquisa nova não reescreve relatório antigo (ganha número novo ou seção datada "Atualização"); o desmentido fica riscado com data e fonte nova (`Documentation/Skills/MANUTENCAO.md` §6).
- Nas buscas não se cita o projeto, o Diretor nem dado dele (MANUTENCAO §6).
- MU original: "Como no original" é o padrão; OpenMU é referência de leitura; MuMain e `Research/Mu-LinuxMUClassicEvolution` não se usam (`CLAUDE.md`, decisões fixas).
- Material de servidor privado de MU entra só como "prática de servidores privados", grau C (R04 cabeçalho; R01 cabeçalho).
- Arte, nomes, interfaces e mapas de outros jogos não se copiam (`CLAUDE.md`; `ip-independence`).

**Não aprovado:** nada nesta skill é sistema de jogo. A diretriz "o PvE é o meio, o PvP é a finalidade" e o filtro das dez perguntas são diretriz do Diretor, com oficialização pendente.

## Fundamentos

- **Pergunta antes de jogo.** "Como evitar que uma guilda segure o castelo para sempre?" orienta a busca; "como é o cerco do Lineage II?" não.
- **Época importa:** clássico (regra da época original) × moderno (regra atual); cada dado diz a versão e a região (o BDO coreano de 2023 não é o global, R02 [45]).
- **Grau da fonte define o que ela sustenta:** A diz o que o estúdio fez e declarou; B confirma datas, números publicados e reação; C só levanta hipótese. "Trecho" vale menos que "lida".
- **Fez × deu certo × por quê:** a nota de atualização prova que algo foi feito; o efeito precisa de dado ou de reversão posterior; o motivo declarado é do estúdio, não fato medido.
- **O que não se confirmou também é resultado** e fica escrito.
- **Achado vira pergunta para o projeto**, com a medida que a responderia aqui.
- Método completo: `references/fundamentos.md`.

## Procedimento

1. **Formular a pergunta** em uma frase, com o problema do projeto que a motiva (arquivo, decisão ou proposta). Produz: campo 1 de `templates/ficha-de-estudo.md`.
2. **Procurar na biblioteca** pelo índice (`references/indice-da-pesquisa.md`): assunto → relatório e seção → números da bibliografia. Produz: lista do que já existe, com grau e "lida/trecho".
3. **Decidir se precisa estudar mais.** Só se a pergunta não estiver coberta ou se a recomendação depender de fonte C ou de trecho. Produz: lacuna declarada.
4. **Escolher jogos e época:** pelo menos um clássico e um moderno quando houver; jogos com o mesmo tipo de problema (PvP aberto, aprimoramento com falha, população pequena), não só os famosos. Produz: tabela jogo × época × por quê.
5. **Buscar e graduar fontes** (A/B/C, lida/trecho, data de acesso, época coberta); preferir nota oficial, postmortem e dado do estúdio. Produz: bibliografia da ficha.
6. **Ler a sequência**, não só a nota: o que veio antes, o que foi revertido depois, a reação. Produz: linha do tempo do sistema.
7. **Separar** o que o jogo fez, o que o estúdio disse que aconteceu, o que foi medido e o que é opinião. Produz: tabela "fato / declaração / medida / opinião".
8. **Registrar o que não se confirmou.** Produz: seção de lacunas.
9. **Traduzir em pergunta para o projeto** e na medida que a responderia aqui; apontar a skill dona. Produz: perguntas, nunca "copiar X".
10. **Guardar o resultado:** estudo pequeno fica na ficha anexada à proposta; estudo que muda o conhecimento vira relatório novo ou "Atualização" datada (MANUTENCAO §6), por `documentation-research-specialist`.

## Como analisar

- **O que a fonte sustenta:** A lida → "o estúdio fez e declarou"; B lida → "foi publicado que"; C ou trecho → "há relato de" (Hipótese).
- **Efeito:** procure dado antes e depois, reversão, mudança seguinte no mesmo sistema. Sem isso, "efeito não medido".
- **Transferência:** o contexto do outro jogo (população, monetização, tipo de combate, mundo por canais) vale aqui? Diga o que muda.
- **Viés:** dado da empresa sobre si mesma (ex.: "+800%" do Lineage II sem base, R04 [48] (trecho)) não prova efeito; relato de fórum tende ao extremo.
- **Saída:** perguntas e medidas; nunca valor, regra ou "fazer como X".

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| "No jogo X funciona, vamos fazer" | Atalho | Pergunta para o projeto + filtro (`mmorpg-game-design`) |
| Citar sem época | A regra mudou muitas vezes | Versão, ano e região em todo dado |
| Recomendação apoiada só em C ou trecho | É o que a busca mostra | Marcar Hipótese; buscar A ou B lida |
| Tratar declaração do estúdio como efeito | Fonte oficial parece prova | Separar "disse" de "mediu" |
| Repetir pesquisa que já existe | Não abriu o índice | Começar por `references/indice-da-pesquisa.md` |
| Apagar o que foi desmentido | Parece limpeza | Riscar com data e fonte nova |
| Usar servidor privado de MU como regra | Fácil de achar | Grau C, "prática de servidores privados" |
| Copiar nome, tela ou arte de referência | Referência visual | `ip-independence` |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Decisão baseada em premissa falsa (técnico) | A conclusão não aparece na fonte citada; só há trecho |
| Funcionalidade "porque existe em outro jogo" (técnico) | A proposta não tem problema do projeto na origem |
| Importar o problema junto com o sistema (técnico e comercial) | Ignorou o que deu errado no jogo de origem |
| Risco de propriedade intelectual (comercial e legal) | Nome, ícone, interface ou texto parecidos com o original de outro jogo |
| Imitar a loja ou a política de outro jogo e herdar a revolta dos jogadores de lá (comercial) | O estudo omite a coluna "reação"; a única fonte é o próprio estúdio falando de si |
| Fonte perdida (técnico) | Link fora do ar na revisão periódica (MANUTENCAO §4) |
| Pesquisa citando o projeto (comercial) | Busca com nome do projeto ou do Diretor |

## Qualidade, aceitação e métricas

- **Bom trabalho:** pergunta clara; biblioteca consultada antes; jogos com época; cada afirmação com fonte, grau e "lida/trecho"; fato, declaração, medida e opinião separados; lacunas escritas; saída em perguntas e medidas.
- **Pronto quando:** `checklists/validacao.md` todo "sim".
- **Medir depois:** quantas propostas citam outro jogo com fonte A/B lida; quantas afirmações de mercado foram corrigidas na revisão; fontes perdidas por revisão periódica.

## Arquivos de apoio

- `references/indice-da-pesquisa.md` — **leia primeiro**: o mapa dos cinco relatórios (assuntos, jogos, fontes por grau, lacunas) e o índice por assunto.
- `references/fundamentos.md` — leia ao fazer um estudo novo: hierarquia de fontes, leitura de notas e postmortems, tradução em pergunta, limite de propriedade intelectual.
- `examples/taxa-de-ouro-do-albion-e-recompensa-da-eve.md` — leia antes do primeiro estudo: duas premissas comuns corrigidas pela fonte.
- `templates/ficha-de-estudo.md` — use para cada estudo de jogo ou sistema.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/01` a `05`: resumo executivo (§1), seção de lacunas e bibliografia de cada um.
- `Documentation/Skills/MANUTENCAO.md` §4 e §6; `Documentation/Skills/MODELO_DE_SKILL.md` §4 regras 5 e 6; `CLAUDE.md` (decisões fixas e regras de qualidade).

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; porta da pesquisa competitiva |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; item de encaminhamento ao filtro na checklist; risco comercial; riscos marcados por tipo; descrição encurtada | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit; nenhum texto mudou | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
