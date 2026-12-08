# Crítica — DEC-182, começar andando e embalar na corrida (cópia de teste `C:\tmp\mu178`)

Crítico do projeto, 2026-12-08. Só leitura e medição: não rodei Godot nem compilei. Trabalho em `C:\tmp\critico_embalo\`.

## VEREDITO GERAL: REPROVADO (para entrar no cliente agora)

A regra programada é, no essencial, a da proposta, e o embalo funciona nas tomadas filmadas:
- anda 0,80 s e 1,63 m antes de correr;
- o clique perto chega andando;
- parar 0,5 s zera;
- clique novo não zera;
- golpe zera;
- na cidade anda.

Ainda não pode entrar por três motivos:
1. **Falta o teste automatizado** da regra nova em `MovementRules`, contra a regra do projeto (`CLAUDE.md`, linha 105: "Regra de jogo vai no servidor, com teste automatizado"). A proposta também diz "com teste". Não existe teste do `Momentum` em lugar nenhum.
2. **A decisão não está registrada.** `DEC-182` continua "AGUARDANDO APROVAÇÃO", com a seção "Decisão do Diretor" vazia. A resposta "8" precisa entrar ali com as palavras dele. Como ele escreveu "8" e não "0,8", vale confirmar em uma linha ao mostrar (CLAUDE.md 35: nunca transformar proposta em decisão sem o sim explícito).
3. **Dois desvios do que a proposta manda zerar:** travar na parede (#133) e morrer (detalhes no G2).

Os médios (troca de passo, entrada na cidade, outros jogadores) não impedem mostrar ao Diretor, mas ele precisa ser avisado.

## O QUE CONFERI

- **Os diffs** de `Game.cs`, `Game.Players.cs` e `MovementRules.cs` (cópia contra projeto, sem diferença de fim de linha):
  - a DLL da cópia (13:03:50) é posterior ao `Game.cs` (13:03:44) e contém `Momentum`;
  - `r2/quadros.csv` é das 13:04:52, gravado com esse código.
- **O `quadros.csv` de r1 e r2, com scripts meus:**
  - `C:\tmp\critico_embalo\troca_passo.py`: escorrego do pé de apoio em cada troca Walk↔Run, com o chão local de cada pé (a menor altura do pé num raio de ±30 quadros, mais 2 cm);
  - sequência de clipes por tomada;
  - quadro a quadro em volta de cada troca.
- **Os quadros da câmera do jogo**, em recortes:
  - `C:\tmp\critico_embalo\folha_troca_24_47.jpg` e `folha_troca_28_37.jpg` (arrancada, imagens 24 a 47);
  - `folha_cidade_92_101.jpg` (entrada na cidade).
  
  Os .mp4 eu não consigo assistir em movimento; olhei as imagens quadro a quadro (30 por segundo).
- **Pelo código**, cada caso que você pediu (tabela abaixo).

| Caso | O que o código faz | Bate com a proposta? |
|---|---|---|
| Perseguir monstro que anda | continua contando; o golpe zera | sim |
| Travar na parede (#133) | conta como movimento enquanto trava; não zera ao largar a ordem | **não** (G2) |
| Levar dano correndo | "Hit" só toca parado; não zera | sim |
| Lento (#106, × 0,5) | 1,1 → 2,25 m/s; o clipe acompanha | sim |
| Congelado (#106) | velocidade 0, então "parou": zera depois de 0,15 s | a proposta diz "não zera" (leve; com o congelamento parando o herói, zerar faz sentido; anotar a mudança no texto) |
| Cavalo (#82) | +25% por cima (2,75 → 5,6 m/s) | sim |
| Sair da cidade andando | o relógio começa na borda | sim |
| Morrer e renascer | o `_dead` da linha nova nunca é lido (a função sai antes, na linha 647); zera só porque o herói fica parado mais de 0,15 s depois de renascer | por acaso (G2) |
| Trocar de mapa | a cena recarrega e o embalo começa zerado | sim |
| Investida e Teleporte | zeram pelo clipe de habilidade; se o modelo não tiver nenhum clipe da cadeia de reserva, não zeram | quase (leve) |
| Modelo sem clipe Run | fica no Walk e acelera até 2,05× depois de 0,8 s (igual a antes da DEC-182) | não piora |

## DEFEITOS GRAVES

**G1. Regra compartilhada sem teste automatizado.**
- **Onde:** `Server/src/MuClassicEvolution.Server.Persistence/MovementRules.cs`, struct `Momentum`.
- **Prova:** nenhum arquivo em `Server/tests` menciona `Momentum`.
- **Sugestão:** testar os casos de borda da proposta 4.6:
  - clique perto não corre;
  - parada de um quadro não zera, parada de 0,16 s zera;
  - entrar na cidade zera e a velocidade cai em 0,25 s;
  - corre em exatamente 0,8 s.

**G2. O que zera o embalo não é o que a proposta manda** (4.2, "Travado na parede (#133): parou, então zera"; "morrer e voltar" zera).
- **Travar na parede:**
  - **Onde:** `Game.cs` (cópia), linhas 774–788. O `Advance` recebe `moving` = velocidade pedida maior que 0,1 m/s, não "o corpo saiu do lugar", como diz o comentário do próprio `Advance`.
  - **O que acontece:** travado na parede, o relógio continua correndo. Se ele já vinha andando, passa a tocar o Run no lugar, em câmera lenta (0,3×). Quando o `BlockedLimit` larga a ordem, o embalo não zera: só depois de 0,15 s parado. Um clique logo em seguida, e o Diretor clica seguido, sai correndo.
  - **Sugestão:** zerar no `BlockedLimit` e passar ao `Advance` o deslocamento real.
- **Morrer:**
  - **Onde:** a condição `_dead` na linha 787 nunca é avaliada, porque `TickMovement` retorna na linha 647 quando o herói está morto.
  - **O que acontece:** funciona por acaso.
  - **Sugestão:** `Reset()` na morte (linha ~479) e na volta à vida.

Classifiquei o G2 como grave porque desmente a regra escrita na proposta. O efeito visível do caso da morte é pequeno.

## DEFEITOS MÉDIOS

**M1. O pé de apoio escorrega na troca Walk→Run.**
- **Medida (r2):** 21 cm em cerca de 0,27 s, em todas as trocas a partir do parado (era 29 cm em r1). O pé esquerdo corre de 0,9 a 1,45 m/s por 11 quadros (sim 58–68), enquanto andando o pé fica em 0,01.
- **Nas imagens:** de 32 a 35 aparece uma pose intermediária, com as pernas juntas e a espada girando de baixa para em pé em cerca de 0,13 s.
- **Na câmera do jogo:** pela pose e pelos números, deve dar uma "patinada" curta, mais pulinho que tranco. Não assisti em movimento.
- **Causa** (pelo código e pelos números; não conferi no código do Godot):
  1. O `SpeedScale` do `AnimationPlayer` é um só para os dois clipes que se misturam. Durante a mistura, o Walk que sai toca à velocidade do Run (escala 0,52–0,93, ou seja, a 1,1–2 m/s) enquanto o corpo já anda a 2,35–4,3 m/s, e o pé dele é arrastado.
  2. A mistura de 0,22 conta no tempo do clipe: com escala de cerca de 0,6, ela dura cerca de 0,35 s de relógio. É a janela que você mediu.
- **"Esperar o pé"** (o pedido do designer) não melhora: a troca já acontece com o mesmo pé no chão nos dois clipes (pé esquerdo plantado no Walk em 0,17 do ciclo e no Run em 0,0). O seu desvio não é pior.
- **O que melhora:**
  - encurtar a mistura só na troca de passo, para algo como 0,08–0,1 no tempo do clipe, e conferir se o tronco não pula;
  - ou só começar a subir a velocidade depois que a mistura acaba.

**M2. Entrar na cidade correndo dá tranco e pernas aceleradas.**
- **Medida:** na borda (sim 190, imagem 94→95) o clipe troca do Run para o Walk na hora, mas o corpo ainda está a 4,5 m/s. O Walk toca a 1,98×, o pé do balanço passa de 13 a 16 m/s, e o pé de apoio escorrega 29 cm em 10 quadros.
- **Nas imagens:** a pose muda de corrida (joelho alto) para andar (pernas juntas, tronco reto) entre duas imagens seguidas, ou seja, em 1/30 s.
- **Por que importa:** é exatamente o que a proposta pediu ("passa a andar na hora"), mas fica feio, e o Diretor já reclamou de pernas "muito rápido" (#178).
- **Sugestão:** manter o Run até a velocidade cair (trocar com o `Run` abaixo de cerca de 0,5, ou a velocidade abaixo de cerca de 3 m/s), ou fazer a queda bem mais curta.

**M3. Outros jogadores.**
- **Onde:** `Game.Players.cs`, linhas ~199 e ~226–231.
- **O problema:** o clipe é escolhido pelo embalo contado no cliente, mas a velocidade do boneco vem do servidor (`_speed` = distância ÷ 0,25 s), e a velocidade do clipe é fixa por clipe. Quando o cliente vê o outro "começar", mas ele já vinha correndo, ou quando a atualização de rede atrasa mais de 0,15 s e o embalo zera, o boneco desliza a até 4,5 m/s com o clipe Walk a 1,0×.
- **Não medido:** só um jogador no teste.
- **Sugestão:** escolher Walk ou Run pela `_speed` real (por exemplo, acima de cerca de 3,3 m/s corre) e dar ao clipe a escala `_speed` ÷ velocidade do clipe.

**M4. A saída depois de um golpe não usa a entrada curta.**
- **Medida:** 45 cm de arrasto contra 17 cm saindo do parado (`golpe`, sim 231–254 contra `arrancada` 11–34).
- **Causa:** `starting` só vale saindo de "Idle" ou "Hit", e sair de "Attack"/"Attack2" usa a mistura de 0,22 desde o começo do clipe. Não é a DEC-182 que causa isso, mas com ela toda arrancada em combate começa andando, então aparece mais.

## DEFEITOS LEVES

- **L1.** "Sem medida" em `medidas.txt` não é chão desnivelado. Na parada que sai da corrida (`para_e_volta`, sim 110–122), o pé esquerdo desce a −0,027 m e corre de 1,2 a 4,5 m/s, mexendo na referência de "ponto mais baixo da tomada". Com o chão local, a segunda troca do `para_e_volta` também dá 21 cm.
- **L2.** A parada vindo da corrida (o corpo para na hora e a mistura de 0,22 vai para o Idle) arrasta o pé cerca de 0,5 m e afunda o pé no chão. É anterior à DEC-182, mas agora existe toda vez que se para correndo.
- **L3.** No primeiro quadro da troca, o `Play` prende a escala do Run em 0,6 (no mínimo), quando ela devia ser 0,52. É um quadro só.
- **L4.** Durante a troca, `_groundSpeed` usa a velocidade real quadro a quadro, sem amortecer. A 144 Hz, com o tempo de quadro variando, a escala do clipe pode tremer. Não medido.
- **L5.** `using System;` repete o `ImplicitUsings` do servidor. É só um aviso oculto, sem `TreatWarningsAsErrors`, então não quebra o servidor. **Não compilei o servidor**; o arquivo compila no cliente (a DLL da cópia tem o `Momentum`).
- **L6.** A struct mutável é segura enquanto for um campo. Se algum dia for exposta por propriedade, `Advance` passa a mexer numa cópia e não faz nada. Vale um comentário.

## Respostas diretas

1. **A regra programada é a da proposta?** Sim no essencial; não em "travar na parede zera" e "morrer zera" (G2), nem no congelado (leve). Os casos que você pediu estão na tabela.
2. **O escorrego se vê? É tranco?** Pela pose (imagens 32–35) e pelos números (21 cm), deve aparecer como uma patinada curta, mais que como um tranco; não assisti em movimento. Esperar o pé não resolve (o pé já é o mesmo). Encurtar a troca só na passagem de passo, ou subir a velocidade só depois dela, deve melhorar. Precisa de uma tomada nova para provar.
3. **Entrando na cidade:** não está boa (M2).
4. **O código:** a precedência do `gaitSwap` está certa: `!restart && (name is Walk or Run) && (atual is Walk or Run) && atual != name && comprimento > 0`. Os problemas estão em G2, M3, L3, L4, L5 e L6. O servidor muito provavelmente compila (L5), mas não foi construído.
5. **O golpe (opinião):** no corpo a corpo, quase todo passo entre golpes é menor que 1,8 m e seria andado de qualquer jeito, como nos vídeos. O custo aparece ao perseguir um monstro que foge e ao ir de um grupo a outro: cerca de 0,45 s por arrancada. Com o M4 corrigido, acho aceitável. Quem decide é o Diretor, depois de caçar alguns minutos.
6. **Pode entrar?** Depois de G1 e G2 corrigidos e da DEC-182 preenchida com as palavras do Diretor. Pode ir a ele com M1–M4 avisados.

## DA RODADA ANTERIOR

Não se aplica: é a primeira conferência da DEC-182. Da #178, continuam valendo as ressalvas do relatório anterior (salto dos pés na virada de uma vez e escorrego nas curvas do caminho). O salto da virada aparece aqui também: no primeiro quadro da `arrancada`, os dois pés andam cerca de 48 cm.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- A conta do embalo, com a parada de 0,15 s que perdoa o quadro entre dois cliques.
- A troca no mesmo ponto do passo, que é melhor que esperar o pé.
- O ajuste do ritmo do clipe durante a passagem (29 → 21 cm).
- O clique perto chegar andando.

## IDEIAS PARA MELHORAR (ideias)

- Trocar o `AnimationPlayer` por um `AnimationTree` com `BlendSpace1D` (Walk a 2,2, Run a 4,5, sincronizado), com a posição do blend sendo a velocidade. Assim cada clipe toca no próprio ritmo e a passagem fica sem patinada, em qualquer sentido (inclusive na entrada da cidade). É uma mudança maior; fica como ideia.
- Mostrar ao Diretor as duas pontas lado a lado (0,8 s e 0,35 s) num filme curto antes de fechar o número.

## NÃO CONFERI

- O movimento nos .mp4 (só imagens paradas).
- A compilação do servidor.
- 144 Hz.
- Outros jogadores e rede.
- Cavalo, lento e congelado no jogo (só pelo código).
- As outras classes.
- O tronco nas misturas: as planilhas só têm as pontas dos pés.

## SÓ MELHORA COM CRÉDITO

Nada.

## DECISÃO DO DIRETOR NECESSÁRIA

- Registrar a resposta "8" na DEC-182 e confirmar que quer dizer 0,8 s.
- Dizer se entrar na cidade deve trocar para o andar na hora (como está na proposta) ou só depois de a corrida perder velocidade (M2).
- Depois de jogar: se o andar depois de cada golpe incomoda (pergunta 5).
