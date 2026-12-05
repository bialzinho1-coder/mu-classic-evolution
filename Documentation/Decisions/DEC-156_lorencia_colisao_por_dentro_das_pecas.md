# DEC-156 — Lorencia: por dentro de uma peça aprovada, a colisão segue a grade original ou o modelo?

| Campo | Valor |
|---|---|
| **Identificador** | DEC-156 |
| **Título** | Lorencia: por dentro de uma peça aprovada (pátio da loja, boca da ponte), a colisão segue a grade do mapa original ou o modelo que o Diretor aprovou |
| **Status** | APROVADA |
| **Data** | 2026-12-05 (da proposta) · 2026-12-05 (da decisão) |
| **Substitui / substituída por** | — |

## Contexto

A regra do projeto é "como no original": as paredes do mapa vêm da grade de terreno do OpenMU (decisões #139 e #140), e a colisão do cenário novo segue essa grade, não a casca do modelo (pipeline, seção 3, item 8). As peças novas nascem de imagens de conceito do Diretor (DEC-143), e o gerador não segue a planta ao centímetro.

Na decisão #155 a colisão das seis peças do piloto foi feita pela grade e medida contra os modelos. Fonte e árvores batem. Na loja da Pasi e na ponte, não por inteiro (desenhos em [`../Lorencia/conceitos/colisao/`](../Lorencia/conceitos/colisao/), fotos `no_jogo_07_colisao` e `no_jogo_08_colisao_de_cima` em [`../Lorencia/conceitos/lor_loja_pasi/`](../Lorencia/conceitos/lor_loja_pasi/)):

- **Loja, por fora:** a quadra do modelo ocupa a mesma área da quadra original (9 × 8 tiles). Nada muda nas ruas.
- **Loja, portão:** o vão do portão no modelo fica cerca de 0,7 tile ao sul do vão da grade. Hoje o herói passa só pela parte norte do portão (0,9 tile de largura), é barrado na parte sul do vão aberto e atravessa a folha norte do portão.
- **Loja, pátio:** o pátio do modelo é maior que o do original. A grade bloqueia a faixa sul (duas fileiras) e a coluna ao lado da torre, onde o modelo mostra piso livre: parede invisível em cerca de 8 a 10 tiles de piso (estimativa pelo desenho).
- **Loja, banca:** a mesa da banca avança uns 0,7 tile sobre uma fileira livre: o herói entra na mesa.
- **Ponte:** os postes da ponta de fora ficam sobre a margem, em tiles livres (até 1,4 m): o herói atravessa o poste. O piso e os parapeitos batem.

## Problema

Quando o modelo aprovado e a grade original discordam **por dentro** de uma peça, quem manda na colisão: a grade (como está hoje) ou o modelo?

## Alternativas

### A — A grade original manda sempre (como está hoje)

A colisão fica exatamente a do original. O que o modelo mostra de diferente continua diferente.

- **Prós:** fiel ao original tile por tile; nada a fazer; nenhuma regra nova.
- **Contras:** o jogador vê portão aberto e bate em parede; vê piso livre e não pisa; atravessa a banca, uma folha do portão e os postes da ponte. Vale para toda peça futura que nascer de imagem de conceito.

### B — Por fora, a grade original; por dentro, o modelo aprovado

O contorno de fora de cada peça continua o do original (ruas e passagens não mudam). Por dentro do contorno, a colisão acompanha o que o modelo mostra, sempre em tiles inteiros: o vão fica onde está o portão, a banca e a torre bloqueiam, o piso que aparece livre é livre. Os postes da ponte ganham colisão. O NPC continua no tile do original.

- **Prós:** o jogador para onde vê parede e passa onde vê passagem; não gasta crédito; a mesma regra serve para as próximas casas.
- **Contras:** desvio do original por dentro das peças (na loja, o vão anda cerca de 1 tile e o pátio ganha uns 8 a 10 tiles andáveis); a grade de paredes do servidor passa a sair do cenário novo, não mais só da grade do OpenMU; cada peça nova pede uma conferência de planta.

### C — Refazer o modelo até bater com a planta original

Nova imagem de conceito da loja, com a planta do original desenhada (portão no meio do muro leste, pátio de 3 × 5 tiles), nova geração no Tripo e novo ajuste.

- **Prós:** fiel ao original e sem diferença entre o que se vê e o que bloqueia.
- **Contras:** perde a loja que o Diretor já aprovou; gasta créditos do Tripo (quanto, não foi medido: o conector não informa); o gerador não garante a planta, então pode precisar de mais de uma tentativa; repete-se em cada peça.

## Recomendação técnica

**Alternativa B**, do Game Director. Motivo: o defeito que o jogador percebe é ver uma coisa e bater em outra; um vão de portão um tile ao lado, dentro de um pátio de zona segura, ele não percebe. O contorno de fora, que é o que define ruas, rotas e o que o monstro alcança, continua o do original. Não houve consulta a outros especialistas nesta proposta.

Ponto contra a própria recomendação: ela abre uma exceção permanente ao "como no original", e a soma de pequenas diferenças em 14 casas pode afastar a cidade do mapa de referência. Por isso a regra proposta limita o desvio ao lado de dentro do contorno e pede o desenho de conferência de cada peça.

## Impactos

- **No jogo** (o que muda para o jogador): com B, o pátio da loja e a boca da ponte bloqueiam o que se vê. Com A, ficam as paredes invisíveis descritas acima. Com C, a loja muda de aparência.
- **No código** (sistemas e arquivos): com B, `Tools/Lorencia/gerar_colisao.py` passa a aceitar caixas próprias por peça, e os arquivos `<peça>.colisao.json` da loja e da ponte são refeitos; a grade de paredes do servidor (512 × 512) sai dessas colisões quando o cenário entrar no jogo. Com A, nada. Com C, nova peça pelo padrão de arte.
- **Em decisões aprovadas** (quais são revistas, ou nenhuma): B limita o alcance da regra "a colisão segue a grade" (pipeline da #139/#140) ao contorno de fora. A #149 (aprovação da loja) só é afetada por C.
- **Em custo e prazo:** A, nada. B, trabalho de uma sessão curta, sem crédito. C, créditos do Tripo não medidos e uma rodada de conceito e aprovação.

## Consequências de não decidir agora

Vale a alternativa A, que é o que está na cena de teste desde a #155. O piloto pode entrar no jogo assim; as diferenças ficam visíveis para o jogador até haver decisão. As próximas casas seriam feitas sem regra para o mesmo problema.

## Decisão do Diretor

**Aprovada a alternativa A em 2026-12-05.** Palavras do Diretor, à pergunta "qual você aprova para a DEC-156: A (a grade manda sempre), B (por dentro, o modelo) ou C (refazer a loja)?": "A".

O que fica valendo: a colisão do cenário novo segue sempre a grade do mapa original, por fora e por dentro das peças. A colisão feita na #155 fica como está. As diferenças entre o que o modelo mostra e o que bloqueia (portão, pátio e banca da loja; postes da ponta da ponte) ficam aceitas. A recomendação da equipe era a alternativa B; o Diretor escolheu a A.

Nota da equipe, que não faz parte da decisão: para as próximas peças, a diferença só diminui se o modelo já nascer com a planta do original; isso depende da imagem de conceito e do ajuste de cada peça.
