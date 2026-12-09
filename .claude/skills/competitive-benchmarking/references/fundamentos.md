# competitive-benchmarking — fundamentos

> Método de estudo comparativo. Regras de fonte e de manutenção vêm de `Documentation/Skills/MANUTENCAO.md` §6 e de `Documentation/Skills/MODELO_DE_SKILL.md` §4; os exemplos de caso vêm dos relatórios de `Documentation/Research/Competitivo/` (**R01** a **R05**, [n] = bibliografia de cada um). Nada aqui é regra de jogo.

## 1. Vocabulário com definição operacional

| Termo | Definição | Como se confere |
|---|---|---|
| **Pergunta de estudo** | Uma frase com o problema do projeto e o que se quer saber dos outros jogos | Tem um "por quê" no projeto (arquivo, decisão, proposta) |
| **Clássico** | Regra da época original do jogo (ex.: UO 1997–2000, L2 C4/Interlude, WoW Classic) | Ano e versão citados |
| **Moderno** | Regra atual ou de remasterização recente | Ano e versão citados |
| **Fonte A** | Oficial: nota de atualização, blog do estúdio, palestra do autor, documentação, regulador, estudo do autor | Domínio e autor |
| **Fonte B** | Wiki mantida, imprensa especializada, espelho de post de desenvolvedor | Autor ou mantenedor identificável |
| **Fonte C** | Fórum, relato de jogador, guia de fã, servidor privado | — |
| **Lida × trecho** | Página aberta e lida × dado visto só no trecho do buscador (página bloqueada) | Marcar na bibliografia |
| **Fato** | O que o jogo fez (regra, data, número publicado) | Nota de atualização (A) ou imprensa com data (B) |
| **Declaração** | O que o estúdio disse que aconteceu ou por que fez | Fonte A, mas não é medida independente |
| **Medida** | Número antes e depois, com definição | Série publicada; raro (ver índice §3) |
| **Opinião** | Leitura de jogador ou jornalista | C, ou B de opinião |
| **Hipótese** | Inferência sem fonte que a afirme | Marcar sempre |

## 2. Hierarquia de fontes e o que cada uma sustenta

| Grau | Sustenta sozinha | Não sustenta |
|---|---|---|
| A lida | O que o estúdio fez, quando, e o que declarou sobre motivo e resultado | Que o resultado declarado é causal ou se manteve |
| A trecho | Que existe a nota e o seu título ou dado principal | Detalhe de regra; recomendação sem outra fonte (MANUTENCAO §6) |
| B lida | Datas, números publicados, reação registrada | Motivo interno do estúdio |
| B trecho | Indício a confirmar | Recomendação |
| C | Que alguém relatou; serve para levantar Hipótese e pergunta | Fato de regra; número; efeito |

Servidor privado de MU é sempre C e aparece como "prática de servidores privados" (R01 e R04, cabeçalho). Para o MU original, a referência de leitura é o OpenMU e o procedimento é `pesquisar-mecanica-mu`.

## 3. Ler notas de atualização e postmortems

1. **Ler a sequência**: a nota que criou o sistema, as que o ajustaram e a que o tirou. Um sistema mantido por anos diz mais que o anúncio; um sistema revertido diz o que falhou (ex.: taxa de ouro do Albion, 30 → 10 → 0 em 2023, R04 [30][31]).
2. **Separar o que a nota diz de três coisas**: o que mudou (fato), por que (declaração), o que aconteceu (só com dado ou com a nota seguinte).
3. **Procurar a reação** em B com data (imprensa) e só depois em C.
4. **Postmortem** (palestra, blog técnico) é A sobre o que a equipe viu; ainda assim é relato de quem fez, sem grupo de controle.
5. **Desconfiar de número sem base**: o "+800%" do Lineage II gratuito é dado da empresa sem base declarada (R04 §7 item 11); os 85,5% / 13,5% / 1% de retenção da EVE circulam sem fonte primária (R04 [19] (C, trecho)).
6. **Época e região**: o BDO coreano de 2023 não é o global (R02 [45]); a regra do L2 mudou por crônica (R02 §6).

## 4. Fez × deu certo × por quê

| Pergunta | Evidência mínima | Exemplo |
|---|---|---|
| O jogo fez X? | A ou B lida, com data | EVE Retribution 2012: recompensa paga 20% do prejuízo (R02 [9], A) |
| X durou? | Nota posterior ou estado atual | Recompensa desligada em 13/10/2020 "temporariamente"; volta não confirmada (R02 [14]) |
| X teve o efeito pretendido? | Medida ou declaração do estúdio com dado | Taxa de ouro do Albion: o estúdio declarou que não baixou o preço do Premium (R04 [31], B) |
| Por quê? | Declaração (A), marcada como tal | — |
| Vale para o MU Classic Evolution? | Comparar contexto: população, monetização, tipo de combate, canais | Sempre Hipótese até medir aqui |

## 5. Transformar achado em pergunta (nunca em "copiar")

Molde: **"No jogo X (época), Y foi feito para Z; a fonte A/B diz que W aconteceu. No projeto, [arquivo:linha ou decisão] tem o mesmo problema? O que mediria isso aqui? Que skill decide?"**

- Ruim: "vamos fazer recompensa por cabeça como a EVE".
- Bom: "a EVE de 2012 pagou só parte do prejuízo para impedir autocobrança, e mesmo assim a crítica de autocobrança voltou em 2026 (R02 [9][17] (C: [17])). Uma proposta de recompensa por PK no projeto impede que o PK cobre a própria cabeça com outra conta, dado que não há limite de contas (`H/LoginService.cs:38-57`)? → `competitive-pvp`, categoria A."

## 6. Limite de propriedade intelectual

Estudar regra e resultado é livre; copiar nome próprio, texto, ícone, interface, mapa, arte ou modelo de outro jogo, não. O MU original é a base aprovada pelo "como no original", com arte própria e OpenMU só como leitura; MuMain e `Research/Mu-LinuxMUClassicEvolution` não se usam (`CLAUDE.md`). Dúvida sobre nome, marca, licença ou semelhança: `ip-independence`. Não reproduzir texto de fonte (parafrasear; citação curta, entre aspas, com a fonte).

## 7. Busca e registro

- Nas buscas, não citar o projeto, o Diretor nem dado dele (MANUTENCAO §6).
- Registrar URL, autor, data de acesso, época coberta, grau, lida/trecho, o que a fonte sustenta.
- Fonte nova usada por uma skill entra no `references/fundamentos.md` dela; estudo que muda o conhecimento vira relatório novo ou "Atualização" datada, sem reescrever o antigo; desmentido fica riscado com data e fonte nova (MANUTENCAO §6).
- Revisão periódica confere links e graus (MANUTENCAO §4).

## 8. Referências de mercado (casos de método)

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Caso | Época | Premissa comum | O que a fonte mostra | Lição de método | Fonte |
|---|---|---|---|---|---|
| Taxa de compra de ouro do Albion | Moderno (2023) | Taxa combate venda de moeda e barateia o Premium | Não baixou o preço; só alargou a margem; reduzida e zerada no mesmo ano | Procurar a nota seguinte | R04 [30][31] B |
| Recompensa por cabeça na EVE | Moderno (2012–2020) | Recompensa cria profissão de caçador | Autocobrança antes de 2012; refeita; desligada em 2020; profissão nunca se firmou (relatos C) | Separar "fez" de "funcionou" | R02 [9][13][14] |
| Trammel no UO | Clássico (2000) | Tirar o PvP salvou o jogo | Números de memória de Koster e Walton; sem série publicada | Declaração ≠ medida | R04 [83][84]; §7 item 14 |
| Retenção de novatos da EVE | Moderno (2015) | "Quem morre cedo fica mais" | Números sem fonte primária; interpretação disputada | Número famoso pode não ter origem | R04 [19] (C, trecho); §7 item 6 |
| Lineage II gratuito | Moderno (2011) | Gratuito aumentou a população em 800% | Dado da empresa sem base | Dado do interessado | R04 §7 item 11 |
| Unholy Rage (EVE) | Moderno (2009) | Banir robôs derruba o mercado | Mercado caiu só ~10%; CPU por usuário −30% | Medida do estúdio, com definição | R04 [6] A |

## 9. Padrões e antipadrões de estudo

**Padrões:** começar pela pergunta e pelo índice; pelo menos um clássico e um moderno; ler a sequência de notas; marcar lida/trecho; escrever lacunas; terminar em pergunta e medida.

**Antipadrões:** citar o jogo sem época; recomendar com C ou trecho; tratar declaração como efeito; trazer o sistema sem o que deu errado nele; reescrever relatório antigo; usar servidor privado de MU como regra.

## 10. Fontes

`Documentation/Skills/MANUTENCAO.md` §4 e §6; `Documentation/Skills/MODELO_DE_SKILL.md` §4; `CLAUDE.md`; R01 a R05 (cabeçalhos, seções de lacunas, bibliografias). Casos: R02 [9][13][14][17][45] (C: [17]); R04 [6][19][30][31][83][84] (C: [19]; trecho: [19]), §7 itens 6, 11, 14. Nenhuma fonte externa nova foi acrescentada.
