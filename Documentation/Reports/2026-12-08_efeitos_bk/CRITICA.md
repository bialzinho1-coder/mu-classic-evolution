# Crítica: efeitos do Dark Knight, 1ª entrega (2026-12-08)

Crítico do Projeto. Só leitura e medição; nada foi alterado no projeto nem na cópia (a única escrita fora deste arquivo foi o `dotnet build` da cópia, que regravou a DLL dela com o mesmo código). Fotos e recortes da conferência em `C:\tmp\critico_efeitos\`.

Régua 1, as palavras do Diretor (2026-12-08): "Quero já deixar as magias do BK pronta com animação e efeitos". Ele julga comparando com os vídeos do MU dele.

```
VEREDITO GERAL: REPROVADO (volta só o Golpe Giratório; a base e o Golpe Furioso passam com ressalvas)

  Base e rastro ........ APROVADO COM RESSALVAS
  Golpe Giratório (906)  REPROVADO
  Golpe Furioso (907) .. APROVADO COM RESSALVAS
```

## O QUE CONFERI (com medidas minhas)

- **Compilação.** Rodei um `dotnet build --no-incremental` na cópia `C:\tmp\mu178\Client`: 0 erros e 5 avisos, todos em arquivos que a entrega não mexeu (`Game.CastleSiege.cs:142-143`, `Game.cs:487`, `Game.cs:553`, `MapObstacles.cs:21`). Nenhum aviso nos arquivos novos nem no `Game.Skills.cs`. **Confirmado.** Log: `C:\tmp\critico_efeitos\build.txt`.
- **O que a cópia tem de diferente do projeto.** Comparei `Client/Scripts` inteiro (`diff -rq`). Só difere o `Game.Skills.cs` (7 trechos), mais os 5 arquivos novos de `Effects/` e os ajudantes de teste. O `Game.Skills.cs` do projeto não muda desde 06/12 18:34. Diff: `C:\tmp\critico_efeitos\skills.diff`.
- **Tempo do golpe.** Pelo `quadros.csv` da rodada final (`C:\tmp\efeitos\r4`):
  - Giratório: no quadro 20 o clipe está em 31,3%, e o efeito nasce no quadro 21 (33,3%), que é o primeiro quadro depois de 32%.
  - Furioso: no quadro 24 o clipe está em 31,1%, e o efeito nasce no quadro 25 (32,7%).
  - Nos filmes, o primeiro quadro com efeito é o `f012` nas seis tomadas. Bate com o quadro de jogo 21 a 22 (o filme grava um quadro de jogo em cada dois). **Confirmado no caminho filmado.**
- **Duração.** Pelo código, `Total` = 1,8 s e 1,3 s, e o `VfxNode` se apaga em `Life`. Nos filmes, o Giratório some entre `f064` e `f066` e o Furioso apaga sem estalo. **Confirmado.**
- **Raio.** `AreaRadiusMeters = 60 x 0,12 = 7,2 m`. O anel e as pontas ficam no raio pelo código (`TwistingSlashVfx.cs:54`, `RagefulBlowVfx.cs:166`). A brasa da rachadura vai até 7,47 m porque a fita mais larga (x2,6) passa da linha. **Confirmado.**
- **Vazamento.** Li o código procurando nó sem dono, timer, sinal ligado e material criado a cada golpe. Não achei nenhum:
  - `VfxNode` zera o `Tick` e se apaga.
  - O `WeaponTrail` se apaga se a arma some.
  - Materiais, malhas e gradientes ficam guardados (estáticos e com limite).
  - O `MultiMesh` e o `ImmediateMesh` de cada efeito saem junto com o nó.
  - Troca de mapa recarrega a cena (`Game.Travel.cs:120`), e o `ReachImpactAsync` devolve falso.
  - O log da rodada final (`r4_saida.txt`) não tem erro de efeito nem aviso de vazamento. **Confirmado.**
- **Opções de gráficos.** `Vfx.Amount`: Baixo 0,5, Médio 0,75, Alto e Ultra 1. Luz só do Alto para cima. No Baixo, 6 rachaduras em vez de 8. **Confirmado no código, não visto rodando:** todos os filmes são no Alto. Não existe `graficos.cfg` na pasta do usuário do Diretor, então ele joga no padrão Alto, com as luzes ligadas.
- **Arte própria.** Os efeitos carregam só os dois shaders novos (`Vfx.cs:41,52`). Não há textura, som nem malha de fora: tudo é montado no código, e os shaders não têm sampler. **Confirmado.**
- **Filmes e folhas.** Abri as sete folhas e extraí todos os quadros dos sete filmes. Olhei de perto:
  - Giratório de frente: `f008-f019`, `f014`, `f035`.
  - Giratório de costas: `f012-f019`, recorte no herói.
  - Giratório de lado: `f056-f067`.
  - Furioso de frente e de lado: `f008-f019`, `f036`, recortes `f009-f018`.
  - Furioso de costas: recorte `f009-f018`.
  - Rastro: `f002-f013`.
  - Comparei com a tira `Research/VideosMU/2026-12-07/tiras_leva2/d913.jpg` (G5), que não saiu da pasta.

## DEFEITOS GRAVES

**G1. O Golpe Giratório não lê como o anel de espadas do vídeo do Diretor.**

- **Onde:** `TwistingSlashVfx.cs:24-29` (24 lâminas em 3 anéis) e `:117` (anel branco no chão).
- **Prova:**
  - A G5 (`d913.jpg`, q135-q192) mostra várias dezenas de espadas azuis grandes e muito juntas, uma por cima da outra. Contei por volta de 30 a 40 pela tira; a contagem é aproximada. O anel fica a umas 2 alturas do herói (ficha 8: cerca de 3,5 m), com brilho forte e miolo branco.
  - O nosso tem 24 lâminas finas e claras, deitadas e soltas num disco de 7,2 m. Isso dá 24 lâminas em cerca de 163 m², umas 0,15 por m². A G5, pela medida da ficha, tem umas 35 em cerca de 38 m², perto de 0,9 por m². **É mais ou menos seis vezes mais rala.**
  - Na câmera do jogo (`giratorio_frente/f035.jpg`, `folha_giratorio_lado.jpg` em +0,75 s), o que se vê é grama com adesivos de espada espalhados até a borda da tela, mais um círculo branco fino de indicador de área, como em jogo de arena. O vídeo não tem esse círculo.
  - Quem põe o filme ao lado do vídeo vê a diferença na hora.
- **Por que é grave:** é o julgamento que o Diretor vai fazer ("ele julga comparando com os vídeos"), e é a habilidade mais usada do cavaleiro.
- **Sugestão (decide o Director):**
  - Mantendo os 7,2 m, levar a massa do efeito para perto do herói: 50 a 80 lâminas no mesmo MultiMesh (continua uma chamada de desenho só), 1,3 a 1,6 vez o comprimento, a maioria entre 1,5 e 4 m, com ângulos e alturas variados e algumas meio em pé.
  - Na borda de 7,2 m, deixar só umas poucas lâminas, sem o círculo branco.
  - Se o Diretor reduzir o raio (D4), a mesma receita fica ainda mais perto da G5.

## DEFEITOS MÉDIOS

**M1. O véu do Giratório esconde o herói e lava o número de dano no instante do dano.**

- **Onde:** `TwistingSlashVfx.cs:95-97` (esfera de clarão a 0,9 m, crescendo até 1 m de raio, opacidade 0,7) e `:87-93` (duas faixas de vento na cintura até 0,55 s).
- **Prova:** recorte `C:\tmp\critico_efeitos\giratorio_costas_zoom12a19.jpg`, quadros `f013-f015`. O "130" amarelo fica sobre branco-azulado e quase some, e o herói fica apagado.
- **Gravidade:** contraria o critério escrito do papel ("não esconde o herói, o alvo nem o número de dano"). Deixei em médio porque dura uns 0,15 s e o número ainda se lê de frente (`f014`). Se o Diretor achar que é desmentir a regra, sobe para grave.
- **Sugestão:** clarão no chão em vez de no peito, ou esfera bem menor e com metade da força. As faixas de vento ficam abaixo de 0,6 m.

**M2. O clarão do Furioso cobre o herói quando ele está de costas para a câmera.**

- **Onde:** `RagefulBlowVfx.cs:70-72,96`: esfera de raio 0,5, crescendo até 0,9 m, no ponto do golpe.
- **Prova:** `folha_furioso_costas.jpg` em +0,08 s e recorte `furioso_costas_zoom9a18.jpg`, `f014-f016`. O tronco do herói e o "-18" ficam dentro da bola branca.
- **Sugestão:** a mesma do M1 (achatar no chão).

**M3. O fogo e as pedras do Furioso parecem marcação provisória.**

- **Onde:** `RagefulBlowVfx.cs:218-233` (fogo: risco fino `Vfx.Streak` esticado 1,4 a 2,6 vezes, ponta de cor clara) e `:102-112` (pedras: cubo cinza `Vfx.Chip`).
- **Prova:** `furioso_frente/f036.jpg` e `folha_furioso_costas.jpg` em +0,75 s. O fogo sai como feixes de palitos amarelo-claros. As pedras são quadradinhos cinza parados no ar.
- **Gravidade:** é o que mais denuncia "feito por código" nas duas habilidades.
- **Sugestão:**
  - Fogo: chama em forma de gota ou lâmina, larga embaixo e fina em cima, do laranja ao vermelho-escuro, com miolo mais quente que 1,0 para o brilho do Alto pegar.
  - Pedras: lascas irregulares em tom de terra, poucas e grandes, que caem e somem.

**M4. As rachaduras do Furioso parecem tubos de neon rosados, não chão rachado.**

- **Onde:** `RagefulBlowVfx.cs:175-178`: largura que só afina, bordas macias, fenda escura fina demais para aparecer.
- **Prova:** `furioso_frente/f036.jpg`, `furioso_lado_q40a51.jpg`. Linhas lisas, de largura quase igual, rosa-salmão, saindo de um ponto como teia ou raiz.
- **Sugestão:**
  - Borda escura bem mais larga e visível (`fissure`), para ler "buraco no chão".
  - Linha mais quebrada, com segmentos curtos e ângulos duros.
  - Cor mais laranja-vermelha, menos rosa.
  - Brasas pequenas paradas ao longo da fenda.

**M5. Golpe Giratório repetido.** A recarga é de 1 s e o efeito dura 1,8 s, então usando sem parar há sempre dois anéis de 7,2 m vivos.

- **Onde:** `TwistingSlashVfx.cs:21`.
- **Leitura do código:** o anel fica no lugar onde nasceu (`Vfx.Spawn` no ponto dos pés). Se o herói anda depois do golpe, as lâminas continuam girando onde ele estava por mais 1,2 s. O dano é de uma vez só, então o anel parado sugere uma área que continua ferindo.
- **Não filmado:** isto vem da leitura do código. Com dez heróis seriam até 20 discos de 14 m na tela.
- **Sugestão:** o anel acompanha o herói, ou dura cerca de 1 s.
- **Decisão do Diretor:** a duração é a pergunta 3 da ficha.

**M6. Os números de custo estão mal lidos, e "dez heróis" não foi visto.**

- **Prova:** `custo.csv`. A coluna `processo_ms` sobe em degraus que ficam iguais por cerca de 60 quadros (por exemplo, 906 de 29,0 para 61,8 e depois 33,1). O monitor `TIME_PROCESS` do Godot dá o **pior quadro do último segundo**, atualizado uma vez por segundo.
- **O que isso muda:**
  - O "processo 46,26 ms (pior 61,77)" não é média. É o quadro em que as dez cópias nasceram juntas.
  - Depois disso o pior quadro volta a 33,1 e 32,4 ms. A linha de base oscila de 28,3 a 34,5 ms, então não dá para separar o custo contínuo do ruído.
  - O custo de desenho medido por quadro, esse sim, sobe de cerca de 9,3 para 13,5-14,5 ms (+45%) com dez cópias e volta a 9,2 ms.
  - O "animar 0,46 ms por quadro" conta só o `Tick` em C#. Ficam de fora a simulação das partículas, que é do motor, e o envio dos MultiMesh.
  - A foto `custo_dez_906.jpg` foi tirada depois que os efeitos acabaram. Ninguém viu dez efeitos juntos na câmera.
- **Minha leitura:** o custo de um herói é aceitável (cerca de 1,2 a 2,7 ms ao nascer, pela conta das dez). O engasgo de 27 ms só acontece se dez heróis baterem no mesmo quadro, o que é raro. Dez luzes sem sombra no Forward+ (o projeto não troca o renderizador) não preocupam, e o jogo já usa `OmniLight3D` em outros efeitos.
- **O defeito é o relato:** ele não pode ir ao Diretor dizendo "processo 28 para 46 ms".

**M7. O filme `rastro_golpe_comum.mp4` mostra uma coisa que o jogo não faz.**

- **Prova:** `StartWeaponTrail` só é chamado no jogo por `StartSkillTrail` (`Game.Skills.cs` da cópia, linhas 282, 346 e 681). O ataque normal (`Game.cs:909`, `PlayAttack`) não chama nada. No filme, quem liga o rastro é o ajudante de teste (`AjudanteEfeitos.cs:38`).
- **Além disso:** a tomada foi feita com zoom 0,45 e câmera baixa, com três Bull Fighter em cima do herói (folha, 0,07 a 0,47 s). Não dá para julgar o rastro na câmera do jogo por ela.
- **Sugestão:** ou ligar o rastro no ataque normal, com decisão do Diretor (ver a regra "brilho entra com a evolução do item"), ou renomear a prova e dizer claramente que o ataque normal fica sem rastro.

**M8. Há um caminho em que o efeito sai antes do golpe.** É uma suposição pela leitura do código, que não filmei.

- **Onde:** `Game.cs:686-702` e `:898-909`. O ataque automático (`TryAttack`) não olha `_skillInFlight` nem o clipe em andamento, e `PlayAction` chama `Play(..., restart: true)`, que corta qualquer golpe.
- **O caso:** o jogador está batendo num monstro (`_attackTarget` definido) e aperta o Giratório. Quando `_attackCooldown` zera durante o clipe, o `Attack` substitui o `SkillSpin`. Aí `ReachImpactAsync` vê o clipe trocar (`Game.Skills.cs:648-650`) e solta o efeito na hora, possivelmente antes dos 32%. O rastro segue a espada do golpe normal.
- **De quem é:** o corte do clipe já existia antes. O efeito só herda o problema, mas a afirmação "nunca antes do golpe" não vale nesse caso.
- **Sugestão:** quem cuida do jogo (não o VFX) faz o ataque automático esperar `_skillInFlight` ou o ponto de corte do golpe. Depois, filmar com o ataque automático ligado.

**M9. A entrega mexe em comportamento, não só em chamadas.**

- **Onde:** os 4 `await ReachImpactAsync()` do diff.
- **O que muda:**
  - Atrasam o efeito e também o dano (`OfflineSkillHit`, `ApplyOnlineHitAsync`) de **todas** as habilidades com clipe `Skill*`: Dark Knight e Magic Gladiator, offline e online. Online, o efeito de outras habilidades (por exemplo o Golpe Mortal) também passa a sair no golpe.
  - Isso combina com a decisão #126 e para mim é melhora. Mas vai além de "pontos de chamada" (limite do papel) e muda o que o jogador sente offline: o dano aparece 0,25 a 0,3 s depois.
  - Efeito colateral pequeno: `inRange` é calculado no clique e o dano sai no golpe. Um monstro que morreu no meio recebe o número de dano em cima do corpo. Não há morte dupla: `MonsterBrain.ApplyDamage` devolve falso se ele já morreu.
- **Ação:** o Director registra a mudança e avisa o Diretor. Não precisa desfazer.

## DEFEITOS LEVES

- **L1.** O aquecimento usa raio 7, mas o jogo usa 7,2 (`Vfx.cs:123`). As malhas guardadas por raio (`Ring(7.2…)`, padrão de rachaduras com chave `(7.2, alcance, variante, quantidade)`) não ficam prontas. O primeiro Giratório e o primeiro Furioso de cada alcance e variante montam a malha no quadro do golpe. O shader e os materiais ficam aquecidos. Sugestão: chamar com `AreaRadiusMeters` e com os alcances mais comuns.
- **L2.** `VfxNode.CpuTicks` e os `Stopwatch` em cada `_Process` (`VfxNode.cs:16,28-30`, `WeaponTrail.cs:78-80`) são medição de teste dentro do jogo. O custo é desprezível, mas o contador fica somando para sempre. Sugestão: tirar, ou deixar só em `#if DEBUG`.
- **L3.** O rastro sai quase branco nas duas habilidades. `Vfx.Glow(1f, 0.9f)` com `core_white` 0,9 lava a cor: o azul do Giratório e o laranja do Furioso viram uma folha creme (`giratorio_frente_q8a19.jpg` `f009-f011`, `furioso_lado_zoom9a16.jpg` `f012-f014`). Parece leque de papel. Sugestão: miolo mais fraco e cor mais saturada na ponta.
- **L4.** O raio do cliente aparece em três números:
  - O cliente só deixa usar a habilidade se houver monstro a até 6,8 m (`AreaReach`, `Game.Skills.cs:21,331`).
  - O offline aplica o dano até 6,8 m.
  - O efeito e as marcas nos monstros vão até 7,2 m (`MonsterFeetWithin(AreaRadiusMeters)`).
  - Resultado offline: um monstro entre 6,8 e 7,2 m recebe a marca de corte e não recebe dano. Online o servidor acerta até 7,2 m e isso não acontece.
  - O jogador quase não percebe: só se o único monstro estiver nessa faixa ("Ninguém perto o bastante" com o monstro dentro de onde o anel passaria).
- **L5.** A marca em cada monstro atingido usa a posição que o cliente vê. Resposta à pergunta (g), em suposição pela leitura do código:
  - Online, a área não mostra número por monstro (`ApplyOnlineHitAsync(null, …)`, `Game.Skills.cs:363`), então essa marca é o único sinal por monstro.
  - Quando a marca erra, o jogador vê um corte num monstro que o servidor não acertou (na borda, ou com o herói adiantado em relação à posição lógica), ou um monstro acertado sem corte.
  - O número da barra de HP corrige na consulta seguinte.
  - Isso só se resolve com a lista de alvos vinda do servidor, o que é pedido de protocolo.
- **L6.** Se o herói morre entre o clique e o golpe, o clipe vira `Death`, o laço sai e o efeito toca no corpo caído. O servidor já tinha aceitado, então é coerente, mas fica estranho.
- **L7.** Os efeitos ficam num plano na altura dos pés do herói. Em ladeira ou degrau, as rachaduras e o anel entram no chão ou flutuam. Não vi relevo no ponto filmado (y = 0,0), e não conferi em escada nem em ponte.
- **L8.** Nos filmes o herói usa as habilidades com MP 0/20 a 2/20, porque o ajudante chama `CastAreaAsync` direto e pula as checagens de `UseSkillSlot`. Isso não afeta o efeito, mas a prova mostra uma situação impossível no jogo.
- **L9.** Os shaders novos estão em `Client/Shaders` sem `.uid`, enquanto os outros shaders têm. O editor deve gerar o arquivo ao abrir, mas vale conferir no commit.

## DA RODADA ANTERIOR

Primeira rodada desta entrega; nada a conferir.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- A espera pelo golpe olhando a posição do próprio clipe (`ReachImpactAsync`): sai no primeiro quadro depois de 32% e nunca antes de o servidor aceitar no caminho normal.
- A biblioteca `Vfx`/`VfxNode`: materiais divididos, cor e apagamento por instância, autolimpeza.
- O Furioso como forma: linhas no chão saindo de onde a arma bate, nada girando. Ele se distingue do Giratório pela forma, não só pela cor. Isso eu vi nos filmes.
- O rastro some limpo no fim da janela (`WeaponTrail.cs:86-89`).
- O ritmo do Furioso (rachadura corre em 0,3 s, fogo, apaga até 1,3 s) bate com a ficha e com a descrição da F13.

## IDEIAS PARA MELHORAR (são ideias)

- **Ideia:** usar o brilho do Alto. O shader limita a cor a 1,0 e o limiar do brilho é 1,0 (`GraphicsSettings.cs:157`), então quase nada brilha. Um `tint` com força 2 a 3 no miolo das lâminas, das fendas e do fogo dá o halo que se vê na G5, sem custo de partícula.
- **Ideia:** no Giratório, trocar o círculo de 7,2 m por algumas lâminas de fora com ponta mais clara. A borda fica legível sem parecer indicador de área.
- **Ideia:** no Furioso, um anel de poeira marrom baixo e curto no lugar do anel laranja largo de onda de choque. "Terra" lê melhor que "laranja brilhante".
- **Ideia:** um quadro de prova com dez efeitos ao mesmo tempo na câmera do jogo, para o Diretor julgar a poluição. Hoje ninguém viu isso.
- **Ideia:** filmar uma vez no Baixo, já que a máquina do Diretor é fraca e o Baixo é o que salva quadros.

## NÃO CONFERI

- **O caminho online inteiro** (servidor aceitando, recusando, atrasando). O servidor e o jogo do Diretor estão abertos e eu não rodo contra eles. A lógica eu li.
- **O Baixo e o Médio rodando.** Não rodei o Godot por causa da memória: 627 MB livres.
- **A F13 em imagem.** Não há tira do 184331/184338, e eu não tiro quadro de vídeo do MU para fora da pasta. Comparei só com a descrição do catálogo e da ficha.
- **O rastro do ataque normal na câmera do jogo.** A tomada foi poluída por monstros e feita com zoom 0,45.
- **Se a lâmina encosta no chão no quadro do Furioso.** De lado parece bater perto do clarão (`furioso_lado_zoom9a16.jpg` `f014`). De frente e de costas a perspectiva e o corpo escondem.
- **Dez efeitos ao mesmo tempo na tela.** Não existe foto disso.
- **Outros jogadores vendo o efeito.** `Game.Players.cs` não chama nada, e o protocolo não avisa quando outro jogador usa uma habilidade. É pendência de servidor e protocolo, não da entrega.

## SÓ MELHORA COM CRÉDITO

Nada. Tudo o que listei se faz por código e shader, sem geração paga.

## DECISÃO DO DIRETOR NECESSÁRIA

1. **Raio do "em volta" (D4 da ficha):** fica 7,2 m ou passa para perto do original? Com 7,2 m o efeito, para ser fiel, passa da borda da tela. Isso é da regra, não do efeito, mas o G1 fica mais fácil de resolver com raio menor.
2. **Duração e comportamento do Giratório:** 1,8 s parado no lugar, ou acompanhando o herói e mais curto (M5)?
3. **Rastro no ataque normal:** sim ou não (M7), à luz da regra "brilho entra com a evolução do item".
4. **Informar:** offline, o dano das habilidades `Skill*` agora aparece no golpe e não no clique (M9, ligado à #126).

## Copiar o `Game.Skills.cs` da cópia por cima do projeto

Hoje é seguro: os dois arquivos diferem só nos 7 trechos de efeito, e o do projeto não muda desde 06/12. Mesmo assim, recomendo aplicar como **patch** (`C:\tmp\critico_efeitos\skills.diff`), não como cópia de arquivo inteiro. Se alguém mexer no arquivo do projeto antes da entrada, a cópia inteira apagaria a mudança em silêncio. `AjudanteEfeitos.cs` e `AjudanteHeroi.cs` não entram em `Client/Scripts`.

## O que precisa mudar antes de ir ao Diretor

1. G1: densidade e tamanho das lâminas do Giratório, perto do herói, sem o círculo branco.
2. M1 e M2: o clarão não cobre o herói nem o número.
3. M3 e M4: fogo, pedras e rachaduras com cara de efeito pronto.
4. M6 e M7: corrigir o relato de custo e a prova do rastro.
5. M8: pedir ao Director que o ataque automático não corte o golpe da habilidade, e filmar com ele ligado.
6. L1 e L2, que são baratos.
