# Lorencia nova promovida: teste ao vivo pelo protocolo (sem tela)

> 2026-12-09, feito pelo `qa-security-engineer`. **Segunda rodada, das 13:09 às 13:37.** O servidor foi religado em modo de desenvolvimento (PID 10540, porta 55901, "Hosting environment: Development").
>
> - **Feito pela rede**, sem o Godot: a sonda fala com o servidor pelo mesmo `ServerConnection.cs` do cliente, com a chave do servidor fixada.
> - **Sem Godot:** a memória livre ficou entre 551 e 735 MB nas quatro medições da manhã, e a regra pede 2,5 GB. Por isso não há foto nem item de tela.
> - **Nada alterado:** nenhum arquivo do projeto e nada no banco à mão.
>
> **Rodada 1 (13:00 às 13:08):** o servidor estava sem o modo de desenvolvimento e recusava qualquer cliente ("Assinatura do servidor inválida"). Resolvido pelo coordenador.

## Ferramenta

- **Fontes:** `Tools/Lorencia/sonda_ao_vivo/` (`Program.cs`, `sonda.csproj`). O programa compila o código de rede do cliente e os 51 arquivos que o cliente vincula do servidor, com `GODOT` definido.
- **Modos:**

  | Modo | O que faz |
  |---|---|
  | `tudo` | O roteiro com o TesteNovato. |
  | `morte` | Morrer e renascer. |
  | `monstros <personagem> <s>` | Observa a lista de monstros que o servidor manda. |
  | `pvp` | Ataques entre jogadores dentro e fora da zona. |
  | `emendas` / `offline` | Sem servidor. |
  | `posicoes` | Onde os personagens estão salvos. |

- **Caminhada:** os deslocamentos andam pela grade do servidor (busca de caminho em células de 4), em passos de no máximo 40 unidades, como um jogador a pé.
- **Senha:** é lida do `DevelopmentSeed.cs` na hora e não é impressa.
- **Saídas** (texto, no lugar de foto): `ao_vivo/sonda_tudo.txt`, `sonda_morte.txt`, `sonda_monstros.txt`, `sonda_pvp.txt`, `sonda_offline.txt`.

## Itens

| # | Item | Resultado | Evidência |
|---|---|---|---|
| 1 | Entrar com o personagem do seed | **Passou pelo servidor; a tela não foi testada.** | O login e a entrada no mundo funcionam. Os personagens de teste **já existiam**, então o seed não os moveu para (133, 92): ele só cria quem falta. O TesteNovato entra em (141, 119), chão livre na cidade. O TesteVeterano e um personagem da conta de teste entram em **(142, 126), dentro da fonte**: o servidor devolve a posição salva sem corrigir. Minimapa e cenário na tela: não testados. |
| 2a | `/move lorencia` | **Passou** | "Teleportado pra Lorencia (2.000 Zen)" leva a (144, 127) [1156, 1020]: livre, dentro da zona, fora da fonte. |
| 2b | Pergaminho de Retorno | **Passou** | Comprado na Lumen por 750 Zen e usado fora da cidade, em (133, 84): "Você voltou pra praça da cidade". O pedido de movimento seguinte, vindo do lugar antigo, foi recusado ("Você foi levado pra cidade"), e o servidor devolveu (1156, 1020), que é (144, 127). |
| 2c | Renascer | **Passou** | O TesteNovato (nível 5, sem perda abaixo do nível 10) morreu para um Skeleton Warrior em (123, 170), ao norte. O servidor mandou renascer em (144, 127) [1156, 1020], com HP 185/185, e o movimento seguinte foi aceito a partir de lá. |
| 3 | Andar pela cidade, pelas 4 pontes e além das cabeceiras | **Passou** | A pé desde o nascimento até a cabeceira de fora de cada ponte (sul, norte, oeste, leste), um tile além e de volta: todos os movimentos aceitos. A cabeceira está dentro da zona e o tile seguinte fora, nas 4 pontes. Nas emendas ponte/cidade, varrendo em passos de 0,05 unidade, nenhuma troca de andar para correr. **O servidor não aplica velocidade:** ele confere só a distância por pedido (50). Andar × correr é regra do cliente, e a troca na tela não foi vista. |
| 3b | Movimento para dentro de parede | **Aceito pelo servidor** (comprovado) | Um passo de 18 unidades para dentro da fonte, (142, 126), dá "Movimento aplicado". O servidor não confere a grade para o jogador. É a pendência já registrada (o movimento é validado só por distância), e não vem desta promoção. Um salto de 120 foi recusado. |
| 4 | Lumen, Treinador, Hanzo, Pasi | **Passou pelo servidor; a tela não foi testada.** | De longe (181 unidades), a compra na Lumen é recusada ("Chegue mais perto de Lumen"). A pé, até o ponto livre mais próximo, as quatro lojas abrem: Lumen a 45,3 unidades (13 itens), Treinador a 45,7 (6 itens), Hanzo a 43,2 (48 itens), Pasi a 43,2 (28 itens). Não conferi se o clique do cliente leva o herói até eles nem se a janela abre. |
| 5 | Guarda norte em (130, 167) | **Passou** | Está na lista do servidor: 9005 em (130, 167–168), fora da zona. Os outros quatro também aparecem perto das suas casas. Os guardas passeiam: o 9001 chegou a (132, 89), já dentro da zona; ele só persegue PK fora da zona, então isso não muda nada. |
| 6 | Monstros em 120 s de observação no servidor (119 amostras, 1 por segundo) | **Passou, com uma observação** | Monstros em parede: 0. Na cidade: só o **Budge Dragon #130** (casa em (136, 88)), que entra 1 tile na cabeceira sul, (134–135, 89–90), em 8 amostras. Os "cruzou parede" do registro são passos diagonais entre duas amostras, de 1 s, que raspam o canto de uma célula. Nenhum monstro passou de um lado do fosso ou da muralha para o outro, e na simulação de 120 s em passos de 0,1 s houve 0 cruzamentos. Perto das cabeceiras: sul 3, norte 3, leste 9, oeste 0. O servidor só manda os monstros perto do personagem (23 na lista), então as cabeceiras longe dele aparecem incompletas. |
| 7 | Personagem salvo em tile que virou parede | **Servidor: comprovado. Cliente: não testado.** | O TesteVeterano e um personagem da conta de teste estão salvos em (142, 126), dentro da fonte. O servidor os coloca lá no login. Quem tira o herói de lá é o cliente (#160), e isso não foi visto. **Esse é o caso que o Diretor vai encontrar** se entrar com um deles. |
| 8 | `--lorencia-antiga` | **Não testado** | Sem Godot. |
| 9 | PvP pela zona | **Passou** | Os dois personagens dentro da cidade: recusado, "Não dá pra lutar dentro da cidade". A na cabeceira sul (dentro) contra B um tile além da ponte (fora): recusado nas duas direções. Ataque com os dois fora **não feito**: o golpe dá legítima defesa e mexe no HP, e matar deixaria PK gravado. |
| — | Exportador `export_obstacles.gd` | **Não rodado** | Pede o Godot. |

## Estado dos personagens de teste depois

- **TesteNovato:** de volta a (141, 119), HP 185/185, os mesmos 10 itens. **Zen de 15.380 para 12.630** (−2.000 do `/move`, −750 do pergaminho, que foi usado). Não devolvi o Zen: isso exigiria mexer no banco.
- **TesteVeterano:** não se moveu. Continua em (142, 126), na fonte, como estava.
- **Personagem da conta de teste** (usado no PvP): voltou a (142, 126), onde estava. Não levou dano, porque todos os ataques foram recusados.
- Nada novo ficou na bolsa: o pergaminho comprado foi usado.

## Defeitos

- **Nenhum defeito novo comprovado.**
- **Menor** (comportamento, não regressão): a zona segura não barra monstro. O Budge Dragon #130 entra 1 tile na cabeceira sul e pode atacar quem está ali, protegido de PvP. Com o retângulo antigo, na simulação, eram 3 monstros entrando.
- **Pendência já registrada:** o servidor aceita movimento do jogador para dentro de parede, porque valida só a distância.

## Veredito

**Pode ir ao Diretor para ele abrir o jogo.** Pelo protocolo funcionam:

- o nascimento, o `/move`, o Pergaminho e o renascer, todos em (144, 127);
- as 4 pontes e a zona segura;
- as lojas da Lumen, do Treinador, do Hanzo e da Pasi;
- o guarda norte;
- os monstros fora das paredes;
- o PvP barrado na cidade.

Ele precisa saber duas coisas:

1. Nada de tela foi testado: cenário, minimapa, clique até o NPC, janela e `--lorencia-antiga`.
2. O TesteVeterano e personagens da conta de teste estão salvos dentro da fonte. Ao entrar com eles, o que vai valer é o empurrão do cliente (#160), que ninguém viu funcionar online.

Skills lidas: `testes-automatizados`, `revisar-codigo`, `revisar-seguranca`; de `competitive-pvp`, a seção "Estado no projeto".
