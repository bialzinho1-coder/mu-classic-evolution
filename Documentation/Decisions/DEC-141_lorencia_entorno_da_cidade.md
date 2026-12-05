# DEC-141 — Lorencia: o que há em volta da cidade

| Campo | Valor |
|---|---|
| **Identificador** | DEC-141 |
| **Título** | Lorencia: o que há em volta da cidade |
| **Status** | APROVADA |
| **Data** | 2026-12-05 (proposta) · 2026-12-05 (decisão) |
| **Substitui / substituída por** | — |

## Contexto

A decisão #139 aprovou construir a cidade sobre a planta do original. A planta diz **onde** não se anda; não diz **o que** está ali.

Em volta da muralha há uma faixa onde não se anda e que não é zona segura. Ela tem de 12 a 16 tiles de largura (11 a 15 m), contorno arredondado, e vai de x 96 a 172 e de y 90 a 166. Os quatro corredores de entrada (4 tiles de largura, 15 a 16 de comprimento) cortam a faixa em quatro pedaços, um em cada canto da cidade. De cada lado de cada corredor há uma fileira de 1 tile onde não se anda e que **é** zona segura, o que combina com um parapeito. Tudo isso foi conferido de novo na grade em 2026-12-05.

A pesquisa ([`LORENCIA_REFERENCE_RESEARCH.md`](../Lorencia/LORENCIA_REFERENCE_RESEARCH.md)) não achou nenhuma fonte de texto confiável que diga o que é a faixa. A única menção ("rios em volta", fonte S11) vem do resumo de busca de uma wiki de servidor privado e não pôde ser lida. O projeto não baixa nem copia imagens do jogo. A grade não tem marca de água nem de altura.

No bloqueio da decisão #140 a faixa foi pintada de azul-esverdeado, plana, só para marcar o lugar.

## Problema

O que o jogador vê na faixa em volta da cidade, e portanto o que são os quatro corredores: pontes sobre água, ou caminhos entre outra coisa.

## Alternativas

### A — Fosso com água e quatro pontes de pedra

A faixa é água, com a margem em talude de pedra e grama. Os corredores são pontes de pedra com parapeito baixo dos dois lados. A água fica um pouco abaixo do chão; ninguém anda ali, então o chão onde se anda continua plano na altura zero.

- **Prós:** explica as três coisas que a planta mostra (a faixa larga, o corte pelos corredores e a fileira de parapeito). Água é plana: **nunca esconde o herói** da câmera. Dá à cidade uma silhueta própria, de longe. O material de água já está na paleta.
- **Contras:** é **hipótese**, sem fonte que se possa citar. Um fosso de 11 a 15 m é largo; se no original for outra coisa, a ponte e o parapeito do piloto são refeitos. Pede um material de água feito com cuidado para não pesar.

### B — Mata fechada e rochedo, com os corredores como estradas muradas

A faixa é vegetação densa e pedra, que não se atravessa. Os corredores são estradas com mureta dos dois lados.

- **Prós:** usa o que o projeto já tem (árvores, pedras). Não precisa de água. É o mais barato.
- **Contras:** também é hipótese. **Árvore alta a leste e ao sul de um corredor esconde o herói**, pelo mesmo motivo que escondeu a Pasi no bloqueio (a câmera olha de sudeste); a mata teria de ser baixa, e mata baixa não explica por que não se atravessa. Muralha encostada em mata se lê como vila genérica, que é o que você pediu para evitar.

### C — Vala seca: a cidade num platô, com a faixa rebaixada e gramada

Como a A, sem água: um fosso seco com pontes.

- **Prós:** mantém as pontes e a silhueta; não precisa de material de água.
- **Contras:** hipótese, e a menos provável: nada na pesquisa aponta para isso. Um rebaixo vazio de 11 a 15 m chama atenção sem dar nada em troca.

### D — Você descreve

Se você lembra como é (ou tem capturas suas), a sua descrição vale mais que qualquer uma das três e encerra a hipótese.

## Recomendação técnica

**A, como hipótese declarada**, do Game Director. Motivos: é a única que explica o parapeito dos corredores; é a única que não cria problema de câmera; e dá identidade à cidade. A lembrança do Game Director também é de água e pontes em Lorencia, mas lembrança não é fonte e não entra como prova.

Se a sua memória disser outra coisa, vale a sua (alternativa D), e a recomendação cai.

Nenhum especialista foi consultado de novo: a pesquisa do `mu-game-designer` já tinha esgotado as fontes de texto, e a conferência nova foi feita direto na grade.

## Impactos

- **No jogo:** nenhum na jogabilidade. A faixa continua intransitável em qualquer alternativa; nenhuma coordenada muda. Muda só o que se vê.
- **No código:** nenhum no servidor. No cenário novo, a faixa vira um plano de água com margem (A), ou um lote de vegetação e pedra (B), ou terreno rebaixado (C). A colisão continua em caixas cheias, como no bloqueio.
- **Em decisões aprovadas:** nenhuma é revista. Continua valendo o chão plano na altura zero para tudo onde se anda.
- **Em custo e prazo:** a água não vai para o Tripo (é plano e material feitos à mão). Na A e na C entram a ponte (`lor_ponte_4`) e o parapeito de pedra (`lor_parapeito_4`, que já é uma das quatro peças do piloto). Na B o parapeito vira mureta de estrada, e entram mais árvores e pedras. Diferença de créditos pequena, dentro da estimativa já dada (240 a 900 para a cidade inteira).

## Consequências de não decidir agora

O piloto não pode fechar a peça do parapeito (a terceira das quatro), porque a forma dela depende de ser ponte ou estrada. A folha de estilo sai sem o entorno da cidade. O resto da etapa 1 (chave de cenário e passeio no jogo) não depende desta decisão e segue.

## Fora desta decisão

- **A altura dos obstáculos de dentro da cidade** não é decisão sua: é regra técnica da câmera, registrada na [direção de arte](../Lorencia/LORENCIA_ART_DIRECTION.md) (seção 3). O que fica entre um NPC e a câmera é baixo.
- **O que são as cinco peças pequenas** (bancas, bancos, postes) você decide olhando, na folha de estilo (passo 4, aprovação visual).

## Decisão do Diretor

**Aprovada em 2026-12-05, na alternativa A.** Palavras do Diretor, em resposta à pergunta "Na DEC-141, o que há em volta da cidade: Aprovo a A, B, C, ou Vou descrever (D)?": **"Aprovo a A"**.

O que isso cobre: a faixa em volta da muralha é um **fosso com água**, com margem em talude de pedra e grama; os quatro corredores de entrada são **pontes de pedra com parapeito baixo** dos dois lados.

O que isso não cobre: a aparência exata da ponte, do parapeito e da água, que o Diretor aprova olhando, na folha de estilo e no piloto. A escolha continua sem fonte que se possa citar: é decisão do projeto, não fato confirmado do original. Se o Diretor trouxer uma descrição ou captura que diga outra coisa, esta decisão é revista.
