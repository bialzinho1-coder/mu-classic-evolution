# Ferreiro só com armas e escudos; NPC novo para as armaduras — decisões do Diretor

Pedido (2026-12-09), depois de abrir a loja do Hanzo com o personagem de teste:

> "No ferreiro tem como colocar pra vender só itens de Dk só o escudo e as armas aí nos vamos criar outro npc só pra vender os itens dele a parte de armaduras fica mais fácil de visualizar uma arma e escudo do lado do outro"

A equipe mostrou o que o Hanzo vende hoje (armas e escudos do Dark Knight; armaduras do Dark Knight, do Magic Gladiator e do Dark Lord; cinco orbes de habilidade do Dark Knight; Cajado Curto, Arco Curto, Flechas e Cetro Simples) e perguntou para onde iam os orbes e as armas das outras classes: NPC novo (recomendado, para nada sumir da venda em Lorencia) ou Hanzo. Ele respondeu (2026-12-09):

> "Npc no novo"

Fica valendo:
- **Hanzo (Ferreiro)**: só as armas e os escudos do Dark Knight que ele já vende.
- **NPC novo, em Lorencia**: as armaduras que o Hanzo vende hoje, os orbes do Dark Knight e as armas das outras classes (Cajado Curto, Arco Curto, Flechas, Cetro Simples).
- Preços, itens à venda e o resto das lojas: não mudam. Nenhum item novo entra à venda por esta decisão.

Em aberto, por conta da equipe salvo se ele opinar: o lugar (perto do Hanzo, em chão livre), a aparência (um modelo de NPC que já existe, sem arte nova) e o nome (provisório até ele dar um).

Pergunta separada, ainda não feita: se o Hanzo passa a vender também as armas e os escudos que hoje só vêm por drop.

## Ajuste no mesmo dia: itens de elfa e de mago

Com a divisão em andamento, o Diretor acrescentou (2026-12-09):

> "As coisas de elfa vai ficar em noria e a do SM vai ficar  no local do sm depois decidimos sobre as outras classes"

Fica valendo (como a equipe leu, a confirmar por ele no jogo):
- **Itens de elfa (Arco Curto e Flechas)**: saem da venda em Lorencia; ficam só em Noria, com o NPC que já os vende (Eo, o Artesão).
- **Itens de mago (Cajado Curto)**: ficam só com a NPC do mago que já o vende (Pasi, a maga de Lorencia); não vão para o NPC novo.
- **Outras classes** (sets do Magic Gladiator e do Dark Lord, Cetro Simples): seguem por enquanto no NPC novo, até ele decidir.
- Isto revê em parte a resposta anterior ("Npc no novo") só nesses três itens.

## Segundo ajuste no mesmo dia: flechas no bar, sets do Dark Knight fora da cidade

Depois de saber que a elfa que renasce em Lorencia ficaria sem ter onde comprar flechas, o Diretor respondeu (2026-12-09):

> "Pode colocar as flechas no bar de lorencia  e as coisas do mago em Pasi o sets do Dk vai ficar em npc que vou criar do lado de fora da cidade como e no mu online original"

Fica valendo (como a equipe leu, a confirmar por ele no jogo):
- **Flechas**: voltam a ser vendidas em Lorencia, no bar (Lumen), além de Noria. O Arco Curto segue só em Noria.
- **Itens de mago**: com a Pasi (o Cajado Curto já está lá; nada a mudar).
- **Sets do Dark Knight**: vão ficar num NPC do lado de fora da cidade, que o Diretor vai criar (a aparência é dele, pelo fluxo de arte do projeto). Até ele criar, o NPC provisório segue com modelo reaproveitado.
- Em aberto: em qual saída da cidade fica esse NPC; e onde ficam, até a decisão sobre as outras classes, os sets do Magic Gladiator e do Dark Lord, os orbes e o Cetro Simples.

## Terceiro ajuste no mesmo dia: o lugar do Armeiro

O Diretor levou o herói ao ponto, mandou o print e disse (2026-12-09):

> "ficara aqui  viu criar uma vendinha aqui vou mandar ja a referencia de como vvai ser"

Feito (registrado na decisão #195):
- **Lugar**: o NPC provisório (14, "Tobias", "Armeiro") foi para (1436, 1076), tile (179, 134), a 1,3 m do ponto marcado: o ponto exato, (1434, 1065), encostava nas pedras (tile 178, 132, bloqueado). Fica logo depois da cabeceira de fora da ponte leste, fora da ponte e fora da zona segura, olhando para a ponte. É o único NPC de Lorencia fora da cidade, por pedido dele.
- **A vendinha e a aparência do NPC** esperam a referência que ele vai mandar, pelo fluxo de arte do projeto; crédito de geração só com o sim dele. Até lá, nome e modelo seguem provisórios.
- A revisão do QA foi feita com o NPC ainda na posição antiga, dentro da cidade, perto da forja; a posição nova foi coberta só pelos testes automatizados. Nada visto na tela.
- Em aberto: monstros de nível 2 e 4 vagam até o Armeiro (ninguém mexeu); o Armeiro não conserta; onde ficam os itens das outras classes.

## A referência da vendinha

No mesmo dia o Diretor mandou a referência prometida: uma imagem do mercador viajante do MU original — um animal de carga carregado de baús e fardos, barris no chão ao lado e o mercador na frente, na grama. A imagem fica fora do repositório e vale só como ideia do arranjo: nada é gerado a partir dela (regra do projeto).

O que a equipe fez em seguida, sem arte nova e sem crédito: uma vendinha **provisória**, o arranjo `vendinha_do_armeiro` (`Client/Assets/Environment/Lorencia/arranjos.json`), ligado ao NPC 14 em `Client/Assets/Models/Npcs/companheiros.json` — a carroça atrás do NPC no lugar do animal de carga, dois barris de um lado, um baú fechado e um aberto do outro, o conjunto virado para a ponte leste. Posicionado por medidas (caixas dos modelos contra a grade do servidor: nenhuma peça nas pedras, no pinheiro nem entre o NPC e a ponte); **não visto na tela**.

Em aberto: o animal de carga e o mercador são arte nova (conceito do Diretor, aprovação dele, geração só com o sim para o crédito); e as peças dos NPCs barram o herói só no cliente — a grade do servidor não as conhece (vale também para os baús do Guardião), então monstros as atravessam.
