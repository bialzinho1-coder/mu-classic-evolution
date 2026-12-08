# DEC-182 — Começar andando e embalar na corrida

| Campo | Valor |
|---|---|
| **Identificador** | DEC-182 |
| **Título** | Começar andando e embalar na corrida, fora da cidade |
| **Status** | APROVADA (alternativa A, 0,8 s) e implementada |
| **Data** | 2026-12-08 (proposta, resposta do Diretor e implementação) |
| **Substitui / substituída por** | Revê parte da #124 ("fora da cidade corre") |

## Contexto

Pela decisão #124 o personagem anda na cidade (zona segura) a 2,2 m/s e corre fora dela a 4,5 m/s. Não existe passagem de andar para correr no meio de um deslocamento: fora da cidade ele já sai correndo. A #178 pôs uma rampa curta na saída do parado, que só tira o arrasto do pé.

Em 2026-12-08 o Diretor apontou o vídeo `VID_20261207_233848.mp4` e disse: "Tipo nesse vídeo e o personagem começa andando depois ele pega embalo e começa a correr".

O designer mediu os vídeos do Diretor e leu o OpenMU (MIT); o estudo completo está em [`../Movimento/ANDAR_E_CORRER.md`](../Movimento/ANDAR_E_CORRER.md):

- **Nos vídeos**, todo começo de movimento da segunda leva tem uma fase de andar, com as lâminas baixas, de 0,2 a 1,25 s. Quando o herói parte de uma parada que aparece no vídeo, a fase dura de 0,6 a 1,25 s (mediana ~0,8 s). Os começos de ~0,35 s são de vídeos que já começam com ele em movimento, então ele podia vir andando de antes (hipótese).
- **No original**, a fase existe ("running starts automatically after few seconds", guia de 2008, fonte única e fraca) e é do cliente: o servidor do OpenMU marca o passo na velocidade cheia desde o primeiro passo. O tempo exato até correr não foi encontrado em fonte permitida.
- **Na cidade**, o original sempre anda, como o projeto já faz.

## Problema

O personagem passa a começar andando e embalar na corrida fora da cidade? Se sim, quanto tempo ele anda antes de correr?

## Alternativas

### A — 0,8 s andando, depois corre

Fora da cidade, 0,8 s de movimento contínuo andando (cerca de dois passos), depois corre. A troca espera o pé de apoio e a velocidade sobe de 2,2 para 4,5 m/s em 0,25 s. Parar por mais de 0,15 s, atacar ou usar habilidade zera o embalo; virar, clicar de novo e levar dano não zeram. Clique perto (menos de ~1,8 m) chega andando.

- **Prós:** é o número medido nos vídeos quando a parada aparece; dá para ver a espada subir da pose de andar para a de correr; não muda nada no servidor.
- **Contras:** o herói perde cerca de 0,45 s em cada arrancada (anda ~1,8 m onde correria ~3,6 m); em combate com muitas paradas isso soma.

### B — 0,35 s andando, depois corre

A mesma regra com a fase curta do começo do vídeo que o Diretor apontou.

- **Prós:** quase não atrasa o combate; parecido com o trecho que o Diretor mostrou.
- **Contras:** é a leitura mais fraca (o vídeo começa com ele já em movimento); em 0,35 s não cabe nem um passo inteiro da caminhada, e a troca de clipe fica com cara de tranco.

### C — não fazer

Mantém a #124: fora da cidade já sai correndo.

- **Prós:** nenhum trabalho; nenhum atraso.
- **Contras:** contraria o pedido do Diretor e o que os vídeos mostram.

## Recomendação técnica

**A (0,8 s)**, recomendada pelo designer do MU e pelo Game Director. É a medida mais confiável e cabe dois passos, o que deixa a passagem entre os clipes limpa. O número fica numa constante só, fácil de encurtar depois de ver no jogo. Não houve discordância entre especialistas; o arquiteto e o engenheiro de servidor ainda não foram consultados, porque a proposta não muda o servidor.

## Impactos

- **No jogo:** fora da cidade o herói dá dois passos andando, com a arma baixa, e então corre. Cada arrancada custa cerca de 0,45 s. Na cidade nada muda.
- **No código:** só o cliente (`Client/Scripts/Game.cs`, `Game.Players.cs`) e a regra compartilhada em `MovementRules` com teste. O servidor não muda: ele só limita a distância de cada pedido de movimento.
- **Em decisões aprovadas:** revê o texto da #124 ("fora dela corre"). Toca a #178 (rampa de saída), a #168 (clipes) e a #82 (cavalo do Dark Lord, que segue a mesma regra com +25%).
- **Em custo e prazo:** uma rodada de cliente, com teste na cópia de trabalho. Sem crédito pago.

## Consequências de não decidir agora

O jogo continua saindo correndo fora da cidade (#124). As animações de andar e de correr por arma ficam prontas, mas a passagem entre elas não aparece no jogo.

Ficam para depois desta, uma por vez: a velocidade do andar (2,2 m/s hoje, contra 0,8 da corrida no original) e se correr passa a exigir botas +5 como no original.

## Decisão do Diretor

**2026-12-08.** A pergunta feita ao Diretor, como apareceu para ele:

> A proposta DEC-182 está pronta para a tua decisão. Quanto tempo o herói anda antes de correr? 0,8 s (recomendado, cerca de dois passos) / 0,35 s / Não fazer

**Resposta do Diretor, com as palavras dele:** "8".

**Leitura do Game Director:** a alternativa A, 0,8 s. Das três opções na tela, é a única com esse número. A leitura foi dita ao Diretor na entrega, para ele corrigir se não era isso. O número é uma constante só (`MovementRules.RunAfter`); se ele quis dizer outra coisa, troca-se ali e esta seção é corrigida.

## Como foi implementado

- **A regra** é a struct `MovementRules.Momentum` (`Server/src/MuClassicEvolution.Server.Persistence/MovementRules.cs`, compilada também no cliente), com 9 testes em `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/MovementTests182.cs`. Constantes: `RunAfter` 0,8 s, `GaitBlend` 0,25 s, `MomentumStopGrace` 0,15 s.
- **No cliente:** `Game.cs` conta o embalo do herói, escolhe o clipe e acerta o ritmo do passo; `Game.Players.cs` faz o mesmo para os outros jogadores, que ainda correm logo se forem vistos a mais de 3,6 m/s.
- **O que zera, além do que a proposta lista:** travar numa parede (#133) e morrer zeram; congelado, o corpo não sai do lugar e conta como parado (a proposta dizia que não zerava).
- **Desvio da alternativa A:** a troca não espera o pé de apoio. O clipe novo entra na hora, no mesmo ponto do passo e com o mesmo pé no chão; o crítico conferiu que esperar não ajudaria.
- **Entrar na cidade** continua trocando para o andar na borda, como na proposta; a velocidade cai em 0,25 s e a mistura dos clipes dura o mesmo tempo.
- **Conferência:** duas rodadas com o crítico, a primeira reprovada e a segunda aprovada com ressalvas. Medidas, filmes e os dois relatórios em [`../Reports/2026-12-08_embalo/`](../Reports/2026-12-08_embalo/). O resumo, as ressalvas e o que não foi conferido estão na linha 182 de [`../DECISIONS.md`](../DECISIONS.md).
