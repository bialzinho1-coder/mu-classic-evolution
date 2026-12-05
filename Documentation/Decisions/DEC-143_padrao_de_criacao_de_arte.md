# DEC-143 — Padrão de criação de arte: conceito no ChatGPT, aprovação do Diretor, modelo no Tripo

| Campo | Valor |
|---|---|
| **Identificador** | DEC-143 |
| **Título** | Padrão de criação de arte: conceito no ChatGPT, aprovação do Diretor, modelo no Tripo |
| **Status** | APROVADA |
| **Data** | 2026-12-05 (proposta) · 2026-12-05 (decisão) |
| **Substitui / substituída por** | — |

## Contexto

Em 2026-12-05, junto com a autorização do Tripo ([DEC-142](DEC-142_lorencia_uso_do_tripo.md)), o Diretor pediu: "seria bom usar meu plano no chat gpt pra criar as artes em conjunto pra melhorar o desempenho do projeto e ter uma direção aí o gpt cria as artes eu aprovo se cria s tripo e coloca no projeto tem como executar isso? E como vamos fazer se der pra já começar a rodar assim pra todo projeto seguir esse padrão de criação".

O projeto já diz que o visual que o Diretor aprova vem de folhas de conceito, não de texto (`CLAUDE.md`). Até aqui o plano de Lorencia mandava texto direto ao Tripo, e a "aprovação visual" do passo 4 não tinha imagem para aprovar. O pedido do Diretor resolve isso.

O que foi conferido:

- **O Tripo aceita imagem como entrada** (uma imagem, ou frente e outras vistas) e gera malha de jogo com número de faces limitado. Conferido na descrição das ferramentas do conector; nada foi gerado.
- **O plano do ChatGPT não dá acesso por programa.** A geração automática seria pela API da OpenAI, que é cobrada à parte do plano.
- **Termos do ChatGPT** (para fora da Europa, em vigor desde 1º de janeiro de 2026, lidos em 2026-12-05): o resultado é do usuário, na medida da lei; pode não ser único; é proibido extrair resultado de forma automática ou programada.

O padrão proposto, em sete etapas e com duas aprovações do Diretor por peça, está em [`../Workflows/PIPELINE_DE_ARTE.md`](../Workflows/PIPELINE_DE_ARTE.md). Os pedidos de arte das quatro peças do piloto estão prontos em [`../Lorencia/LORENCIA_CONCEPT_BRIEFS.md`](../Lorencia/LORENCIA_CONCEPT_BRIEFS.md).

## Problema

Adotar ou não esse padrão para toda a arte do projeto, e quem opera o ChatGPT.

## Alternativas

### A — O Diretor gera no ChatGPT, com os pedidos prontos

O Game Director escreve o pedido de cada peça. O Diretor cola no ChatGPT, ajusta até gostar e grava a imagem aprovada na pasta da peça. Daí em diante o Game Director faz tudo: Tripo, Blender, Godot e a foto no jogo.

- **Prós:** funciona hoje, sem custo a mais e dentro dos termos do ChatGPT. O Diretor conversa direto com o gerador, que é o jeito mais rápido de chegar no que ele quer ver. A aprovação da imagem acontece no mesmo lugar em que ela nasce.
- **Contras:** depende do tempo do Diretor para cada peça. Do celular, a imagem precisa chegar à pasta do computador (ou a uma pasta do Drive).

### B — O Game Director opera o ChatGPT pelo navegador do Diretor

O Game Director digita os pedidos no ChatGPT, na sessão aberta do Diretor, baixa as imagens e mostra para aprovar.

- **Prós:** o Diretor só aprova.
- **Contras:** os termos do ChatGPT proíbem extrair resultado de forma automática; um agente operando o site e baixando as imagens fica, no mínimo, numa zona cinzenta, e o risco é da conta do Diretor. É lento e frágil (o site muda, cada download pede permissão). **Não recomendado.**

### C — API da OpenAI

Geração automática de imagem por programa.

- **Prós:** automático e dentro dos termos.
- **Contras:** não usa o plano do ChatGPT: é cobrada à parte, por imagem, e exige uma chave que só o Diretor pode criar e guardar. O preço não foi conferido. Fica como opção para depois, se o volume de peças justificar.

## Recomendação técnica

**A**, do Game Director. É a única que roda hoje, sem custo e sem risco para a conta. O padrão das sete etapas vale igual nas três; o que muda é só quem aperta o botão no ChatGPT.

Quatro coisas que o Diretor precisa saber antes de aprovar, porque o padrão não faz milagre:

1. **Não deixa o jogo mais leve.** O que segura o desempenho são os orçamentos de triângulos e texturas das etapas de modelo e ajuste. O ganho é de direção e de velocidade de aprovação.
2. **A imagem decide a aparência; a planta decide a medida.** Gerador de imagem não respeita metro. O tamanho é acertado no Blender.
3. **Duas IAs em sequência perdem detalhe.** Por isso há a segunda aprovação, com a peça dentro do jogo.
4. **Personagens, sets e monstros continuam esperando a jogabilidade.** O padrão fica definido para todo o projeto, mas hoje só o cenário de Lorencia está liberado. Mudar essa ordem é outra decisão, sua.

## Impactos

- **No jogo:** nenhum direto. Muda como a arte é feita e aprovada.
- **No código:** nenhum.
- **Em decisões aprovadas:** nenhuma é revista. Cumpre a arte própria (só texto no ChatGPT, nenhuma imagem do jogo) e mantém "mecânicas antes do visual". No plano de Lorencia, a entrada do Tripo passa de texto para a imagem aprovada, e o passo 4 ("aprovação visual") passa a ser a aprovação das imagens.
- **Em custo e prazo:** ChatGPT sem custo a mais (plano do Diretor). Tripo dentro do que a DEC-142 autorizou. O prazo de cada peça passa a depender de o Diretor gerar e aprovar a imagem.

## Consequências de não decidir agora

O piloto fica sem imagem para aprovar e não começa. Os pedidos de arte já estão escritos; nada mais do piloto anda sem isto.

## Decisão do Diretor

**Aprovada em 2026-12-05, na alternativa A.** Palavra do Diretor, em resposta à pergunta "Na DEC-143, quem gera as artes no ChatGPT: Eu gero (A), Você opera (B) ou a API (C)?": **"A"**.

O que isso cobre: o padrão de sete etapas de [`../Workflows/PIPELINE_DE_ARTE.md`](../Workflows/PIPELINE_DE_ARTE.md) passa a valer para toda a arte do projeto; o Diretor gera as imagens no ChatGPT com os pedidos prontos e grava a aprovada na pasta da peça; o Game Director faz o resto.

O que isso não muda: personagens, sets, armas, monstros e animações continuam esperando a jogabilidade. A API da OpenAI (alternativa C) fica como opção para depois, se o volume justificar, e depende de nova decisão.
