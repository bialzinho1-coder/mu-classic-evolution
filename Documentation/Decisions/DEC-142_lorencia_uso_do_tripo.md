# DEC-142 — Lorencia: uso do Tripo e teto de créditos

| Campo | Valor |
|---|---|
| **Identificador** | DEC-142 |
| **Título** | Lorencia: uso do Tripo e teto de créditos |
| **Status** | APROVADA |
| **Data** | 2026-12-05 (proposta) · 2026-12-05 (decisão) |
| **Substitui / substituída por** | — |

## Contexto

O pedido da reconstrução de Lorencia indicou o Tripo como ferramenta de geração dos modelos e pediu a conferência de disponibilidade, limites e termos de uso comercial. A regra de custo do projeto é: antes de gastar crédito pago, explicar o motivo, dar a estimativa e esperar o "sim" do Diretor.

Em 2026-12-05 o Diretor informou que **a conta dele é do plano Pro**. O saldo de créditos e a data de renovação não são conhecidos: nenhuma ferramenta do conector mostra isso, e a conta não foi consultada.

O que os termos de uso dizem (página oficial `tripo3d.ai/terms`, "Last updated: November 13, 2026", lida em 2026-12-05; seções 5.2, 5.3 e 6.4):

| Pergunta | Resposta dos termos |
|---|---|
| De quem é o modelo gerado com assinatura paga? | Do assinante. Pode usar, modificar, distribuir e licenciar, inclusive para fins comerciais, e manter privado |
| E se a assinatura for cancelada depois? | O conteúdo pago **continua** do assinante e continua sendo conteúdo pago |
| O Tripo treina modelos com o que o assinante envia ou gera? | Não, para conteúdo pago |
| E o que foi gerado sem assinatura? | É público por padrão, e o usuário abre mão dos direitos: qualquer pessoa pode usar, inclusive comercialmente. **Assinar depois não muda isso** |
| Créditos da assinatura | 3.000 por mês no Pro; **o que sobra expira no fim do mês, não acumula**. Pacote avulso (US$ 10 por 1.000) não expira |
| Reembolso | Não há, salvo o que a lei obrigar |

Três ressalvas, para não vender certeza que não existe:

1. Os termos dão ao assinante "os direitos que ele legalmente tiver". Se um modelo feito por IA tem proteção de direito autoral é questão de lei, que varia por país e não está resolvida. Para **usar** os modelos no jogo isso não atrapalha; atrapalharia para **impedir outra pessoa de copiá-los**.
2. Os termos não garantem que o resultado não se pareça com obra de terceiros. A nossa proteção é a regra de arte própria: os prompts não citam o MU nem a Webzen (conferido no catálogo em 2026-12-05), e nenhuma imagem do jogo entra como referência.
3. Isto é leitura do Game Director, não parecer jurídico.

Estimativa de créditos (do catálogo; a página oficial dá a média de 15 por modelo, o custo real só aparece ao gerar): piloto de quatro peças, 60 se cada uma sair de primeira e até 180 com três tentativas; cidade inteira, 240 a 900.

## Problema

Autorizar ou não o uso do Tripo, na conta Pro do Diretor, para gerar os modelos de Lorencia, e com qual teto de créditos.

## Alternativas

### A — Autorizar só o piloto, com teto de 180 créditos

Quatro peças (loja da Pasi, fonte, parapeito de 4 tiles, árvore), até três tentativas por peça. O resto da cidade volta para um novo "sim", com o custo real por peça medido no piloto.

- **Prós:** gasta o mínimo para descobrir o custo real e a qualidade real. Segue o seu pedido ("valide esses quatro elementos no jogo antes de expandir a produção"). 180 créditos são 6% do mês do plano Pro.
- **Contras:** um pedido de autorização a mais antes da cidade inteira.

### B — Autorizar o piloto e a cidade inteira de uma vez, com teto de 1.100 créditos

- **Prós:** nenhuma parada entre o piloto e a produção.
- **Contras:** autoriza a produção antes de saber se o resultado do Tripo serve. Contraria a trava do seu pedido (piloto aprovado antes de expandir).

### C — Não usar o Tripo: modelar tudo à mão no Blender

- **Prós:** nenhum crédito. Medidas exatas em toda peça.
- **Contras:** foi assim que o cenário atual foi feito, e ele é o que você pediu para substituir. Construções e árvores feitas por script saem geométricas e pobres.

## Recomendação técnica

**A**, do Game Director, com um acréscimo que não custa crédito: **o parapeito será feito também à mão no Blender**, para comparar com o do Tripo dentro do jogo.

O motivo do acréscimo é uma dúvida técnica real, que digo antes de gastar: peça modular (muralha, parapeito, ponte) precisa ter a medida exata de 4 tiles e emendar na vizinha sem degrau. Gerador por IA costuma errar nisso. A minha expectativa é que o Tripo sirva bem para as peças únicas (construções, fonte, árvores) e mal para as modulares. O piloto responde com evidência em vez de opinião, e a resposta define quantas peças da cidade vão para o Tripo.

Travas que valem em qualquer alternativa: nenhuma geração antes da aprovação visual do passo 4; antes do primeiro pedido eu digo o lote exato; se uma peça custar mais que o dobro da estimativa, paro e aviso.

Nenhum especialista foi consultado: a conferência foi de termos e de preço, feita na página oficial.

## Impactos

- **No jogo:** nenhum até a promoção do cenário novo. Os modelos do piloto entram numa cena separada.
- **No código:** nenhum no servidor nem no jogo. Os modelos ficam em `Client/Assets/Environment/Lorencia/Props/`.
- **Em decisões aprovadas:** nenhuma é revista. Cumpre a regra de arte própria e a regra de custo.
- **Em custo e prazo:** A até 180 créditos; B até 1.100. Os dois cabem no mês do plano Pro (3.000). Não exige compra de pacote avulso. **Não sei quantos créditos restam na conta neste mês.**

## Consequências de não decidir agora

O piloto não começa. O que não depende disto segue: a chave de cenário, o passeio no jogo e a folha de estilo.

## Decisão do Diretor

**Uso do Tripo autorizado em 2026-12-05.** Palavras do Diretor, em resposta à pergunta "Na DEC-142, qual teto você autoriza: Aprovo a A (piloto, 180 créditos), Aprovo a B (piloto e cidade, 1.100) ou C (não usar o Tripo)?": **"Pode utilizar tenho no momento mais ou menos 18 mil crédito e renova todo mês pode usar"**.

O que isso cobre: o Tripo pode ser usado, na conta do Diretor, para gerar os modelos do projeto. O saldo informado por ele é de cerca de 18 mil créditos, com renovação mensal.

O que o Diretor **não** disse: se o teto é o da alternativa A ou o da B. O Game Director trabalha com o da **A** (o piloto, até 180 créditos), que é o menor dos dois e é o que a resposta cobre com certeza; o teto da cidade inteira é pedido depois do piloto, com o custo real por peça. Se o Diretor quis dizer B, basta dizer.

Continuam valendo as travas da recomendação: nenhuma geração antes da imagem de conceito aprovada (ver [DEC-143](DEC-143_padrao_de_criacao_de_arte.md)), aviso do lote antes do primeiro pedido, e parada se uma peça passar do dobro da estimativa. O parapeito é feito também à mão, para comparar.
