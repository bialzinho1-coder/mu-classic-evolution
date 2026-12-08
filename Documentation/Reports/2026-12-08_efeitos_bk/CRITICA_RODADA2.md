# Crítica, 2ª rodada: efeitos do Dark Knight (2026-12-08)

Crítico do Projeto. Só leitura e medição. A única escrita fora deste arquivo foi um `dotnet build` da cópia, que regravou a DLL dela com o mesmo código. Arquivos de trabalho em `C:\tmp\critico_efeitos\`: quadros extraídos em `r2_*`, recortes `r2_*_zoom*.jpg`, `r2_build.txt` e os patches.

```
VEREDITO GERAL: APROVADO COM RESSALVAS

  Base e rastro ........ APROVADO COM RESSALVAS
  Golpe Giratório (906)  APROVADO COM RESSALVAS (a cor e a clareza devem ser ajustadas antes de mostrar; ver R2-M1)
  Golpe Furioso (907) .. APROVADO COM RESSALVAS
```

"Aprovado" aqui quer dizer que pode ser mostrado ao Diretor. Não quer dizer "decidido": a aparência é decisão dele.

## O QUE CONFERI (medidas minhas)

- **Compilação:** rodei `dotnet build --no-incremental` na cópia. Saíram 0 erros e 5 avisos, os mesmos 5 da 1ª rodada, todos em arquivos fora da entrega (`Game.cs:487/553`, `Game.CastleSiege.cs:142-143`, `MapObstacles.cs:21`). Nenhum aviso novo. A reserva livre era de 12,4 GB virtual e não havia outro Godot de teste aberto.
- **Diferença para o projeto:** comparei `Client/Scripts` inteiro (`diff -rq`). Só diferem `Game.Skills.cs` (7 trechos, todos de efeito ou do golpe) e `Game.cs` (1 linha, a 900). O resto são os arquivos novos de `Effects/` e os ajudantes de teste. Os dois patches passam em `git apply --check` no projeto de hoje:
  - `C:\tmp\critico_efeitos\skills.diff` (o da 1ª rodada ficou em `skills_rodada1.diff`);
  - `C:\tmp\critico_efeitos\game_ataque_auto.diff`.
- **Código:**
  - Li `TwistingSlashVfx.cs`, `RagefulBlowVfx.cs`, `VfxNode.cs`, `Vfx.cs` (o pré-aquecimento) e os shaders novos `vfx_chama` e `vfx_fenda`.
  - Os shaders não têm textura nem sampler: o ruído é calculado no próprio shader. O único `GD.Load` dos efeitos carrega os quatro shaders do projeto. Arte própria confirmada.
- **Filmes:** extraí todos os quadros dos 11 filmes da `rodada2\` e abri as folhas. Olhei de perto, em tamanho real:
  - Giratório de costas `f012-f019` e de frente `f035`;
  - Furioso de lado `f024` e de costas `f011-f018`;
  - Giratório de novo, `f031-f038`;
  - as fotos das dez cópias vivas;
  - a folha do rastro.
- **Custo:** reli o `custo.csv` quadro a quadro. Desta vez é o relógio real, por quadro: a correção do M6 se confirma.

## 1. Cada item da 1ª rodada

| Item | Situação | Prova |
|---|---|---|
| **G1** Giratório não lia como G5 | **Resolvido**, mas passou do ponto (ver R2-M1) | Lâminas densas e grandes em volta do herói, sem círculo no chão: `folha_giratorio_costas.jpg`, `r2_giratorio_frente/f035.jpg`. `TwistingSlashVfx.cs:26,182-219` |
| **M1** véu cobria o herói e o número | **Resolvido para o herói, em parte para os números** | Herói visível do 1º quadro em diante (`r2_gir_costas_zoom12a19.jpg`) e o "134" legível. As lâminas em pé ainda cortam o "-18" do herói (`f035`: só aparece "13") e o crítico "2321" em `folha_giratorio_de_novo.jpg` +0,75 s |
| **M2** clarão do Furioso cobria o herói | **Resolvido** | Herói visível em todo o golpe de costas (`r2_fur_costas_zoom11a18.jpg`) |
| **M3** fogo em palitos, pedras em cubo | **Resolvido em parte** | O fogo agora é chama com forma (`r2_furioso_lado/f024.jpg`), mas todas as labaredas são a mesma gota do mesmo tamanho, como velas. As lascas são marrons, mas ainda quase cúbicas |
| **M4** rachaduras como neon rosa | **Resolvido** | Fenda preta quebrada com brasa no fundo (`f024`). Lê como chão rachado |
| **M5** anel parado no lugar e empilhando | **Resolvido** | Segue o herói (`folha_giratorio_andando.jpg`, distância anel-herói 0,000 m em `medidas.txt`) e um golpe novo substitui o anterior (`VfxNode.cs:32-48`). Se o anel deve seguir o herói continua decisão do Diretor |
| **M6** custo mal lido | **Resolvido** | `custo.csv` com o tempo real de cada quadro |
| **M7** prova do rastro no golpe comum | **Resolvido** | A prova agora é `rastro_habilidade`, na câmera do jogo. O ataque normal continua sem rastro, e isso é coerente. Cor certa no Furioso (âmbar); no Giratório ainda quase branca |
| **M8** ataque automático adiantava o efeito | **Resolvido** | `ReachImpactAsync` guarda o clipe e o instante no lançamento e espera o relógio se o clipe trocar (`Game.Skills.cs` da cópia, 129-143). A linha do `Game.cs` segura o golpe até 55%: no `golpe_e_ataque_auto` o primeiro `Attack` sai no quadro 33. Restos: PvP sem a proteção (R2-L2) e o rastro do Giratório por cima do golpe normal (R2-L3) |
| **M9** a entrega muda comportamento | **Continua; só informar** | Agora também a linha do `Game.cs`, que mexe no ataque automático. Isso é regra de jogo, fora do limite do papel de efeitos. Precisa da ciência do Director |
| **L1** aquecimento com o raio errado | **Resolvido em parte** | Agora usa o raio real (`Vfx.cs:140-162`). O primeiro Giratório da sessão ainda custa 46-55 ms (R2-M3) |
| **L2** `CpuTicks` dentro do jogo | **Resolvido** | Não há `Stopwatch` nem `CpuTicks` em `Effects/` |
| **L3** rastro quase branco | **Resolvido em parte** | O Furioso ficou âmbar. O Giratório continua um leque branco (`folha_rastro_habilidade.jpg`, Giratório +0,18 s) |
| **L4** três raios | **Resolvido em parte** | As marcas agora seguem a lista do dano: offline `inRange` (6,8 m), online 7,2 m. O cliente ainda só deixa usar com monstro a 6,8 m |
| **L5** marcas pela posição do cliente | **Não resolvido** (precisa de protocolo) | Igual à 1ª rodada |
| **L6** efeito no herói caído | **Resolvido** | `_dead` faz voltar sem efeito; log de `morto_antes_do_golpe` com zero efeitos criados |
| **L7** chão inclinado | **Não conferido** | Efeito ainda num plano na altura dos pés. Ninguém filmou em ladeira |
| **L8** filmes com MP 0/20 | **Não resolvido** | `folha_furioso_frente.jpg`: MP 0/20. O ajudante ainda pula as checagens (só afeta a prova) |
| **L9** `.uid` dos shaders | **Não resolvido** | `Client/Shaders` tem 4 `.gdshader` novos e nenhum `.uid` (ele admite) |

## 2. O Giratório agora parece o anel de espadas azuis?

**Na forma, sim.** É um redemoinho denso de espadas grandes apontando para fora, girando em volta de um herói parado no meio. É o que a G5 mostra (`d913.jpg`, q135-q192), e quem viu o vídeo reconhece.

**Passou do ponto em duas coisas, não na quantidade de lâminas:**

1. **Cor e clareza.**
   - A G5 tem espadas azul-ciano saturadas com o miolo branco. As nossas são azul muito claro, quase brancas, e com 72 delas o chão em volta do herói vira um tapete esbranquiçado por 1,8 s (`folha_giratorio_costas.jpg`, de +0,28 a +1,32 s).
   - O `Tint(bladeView, tint * 1.15f)` mais as cores por instância de até 1,5 (`TwistingSlashVfx.cs:55-57,119`) passam de 1,0 e saturam para branco.
   - A versão anterior era rala demais; esta é clara demais.
2. **Lâminas em pé subindo até a altura dos números.**
   - Cerca de 1/3 das lâminas fica meio em pé (`Roll` de 0,75 a 1,15), a até 0,75 m de altura e com 2,3 m de comprimento.
   - Na câmera alta, as que estão atrás do herói se projetam sobre a cabeça dele e sobre os números (o "-18" vira "13" em `f035`).
   - O herói em si fica visível: o miolo de 0,8 m funciona.

**Densidade e tamanho estão certos.** O que está alto demais é a clareza.

**O que eu mudaria (sugestões; quem decide é o Director):**
- Cor base mais saturada, por exemplo (0,25; 0,6; 1,0), sem o `* 1.15`. Cor por instância no máximo 1,0 no corpo, e acima de 1 só na ponta das lâminas de fora.
- Lâminas do miolo (1,6 a 4 m) com transparência de 0,45 a 0,6, para o chão e os monstros aparecerem através delas.
- Em pé: cerca de 15% das lâminas em vez de 1/3, ou limitar a ponta a uns 1,2 m de altura. Assim nada chega à faixa dos números.
- **Ideia:** depois de 0,8 s, ir tirando primeiro as lâminas de dentro, para o herói "sair" do redemoinho antes do fim.

**Dez Giratórios juntos** (`custo_dez_vivos_906.jpg`): a tela inteira vira branca e nada se lê. Hoje isso não acontece no jogo, porque os outros jogadores ainda não veem os efeitos uns dos outros (`Game.Players.cs`). Quando passarem a ver, o efeito dos outros precisa de uma versão mais fraca. A cor mais saturada já ajuda.

## 3. O Furioso lê como chão rachado com fogo?

**Sim.** As fendas pretas e quebradas, com brasa laranja no fundo que pulsa e esfria, mais as labaredas saindo delas, leem como "a terra se abriu e pegou fogo" (`r2_furioso_lado/f024.jpg`, `folha_furioso_frente.jpg` +0,28 e +0,75 s). O que ainda denuncia "feito por código":
- **Labaredas:** todas com a mesma gota, o mesmo tamanho e a mesma inclinação, uma ao lado da outra como velas (`f024`; nas dez cópias vira um campo de velas). Variar a altura (0,5 a 1,6 vez), juntar duas ou três numa mesma labareda e soltar umas faíscas por cima resolve. Isso é **médio**.
- **Brasas:** pontinhos brancos ao longo da fenda, que parecem contas de colar (`r2_fur_costas_zoom11a18.jpg`). Alaranjadas e menores, sumiriam no fundo. Isso é **leve**.
- **Lascas:** marrons e girando, mas ainda quase cubos. Isso é **leve**.
- **Linha fina laranja no raio de 7,2 m:** continua no Furioso (`RagefulBlowVfx.cs:189`, opacidade 0,3). No Giratório o círculo saiu; aqui é discreto e não incomoda. Isso é **leve**.

## 4. Os dois se distinguem pela forma?

**Sim, claramente.** O Giratório é azul, com espadas radiais girando, tudo acima do chão. O Furioso é preto e laranja, com linhas quebradas no chão e chamas subindo, nada girando. Mesmo sem cor, um é estrela de lâminas e o outro é teia de fendas.

## 5. A linha do Game.cs e o SkillSwingUncut

- **É a menor mudança certa.** É uma condição a mais no mesmo `if` de saída do `TryAttack`, usando o mesmo ponto de corte (`ActionCutPoint` 0,55) que já segura o andar (`ActionLocksMovement`, decisão #132). É coerente com o que existe.
- **Não trava o ataque para sempre.** `SkillSwingUncut` (`Game.Skills.cs` da cópia, 119-120) só é verdadeiro se o clipe guardado **estiver tocando** e estiver antes de 55%.
  - Os golpes não repetem (`Game.cs:163`). Quando o clipe acaba, `IsPlaying()` fica falso.
  - Morte troca o clipe para `Death`.
  - Troca de mapa recarrega a cena e zera o campo.
  - Habilidade recusada pelo servidor: o clipe toca até o fim e solta.
  - Um caso de canto que conferi: se uma habilidade usa o clipe `Attack` (tiros da elfa, por exemplo), `_skillClip` fica "Attack" para sempre e passa a segurar os golpes normais desse clipe até 55%. Não faz efeito porque o intervalo mínimo de ataque é 0,9 s (`OfflineAttackCooldown`, `Game.cs:55,908`) e o clipe acelerado acaba antes disso. Mesmo assim, vale zerar `_skillClip` quando o clipe acabar.
- **Atraso que o jogador sente:** no máximo 0,44 s (55% do `SkillSpin` de 0,8 s) e só uma vez, quando o intervalo do ataque normal acaba no meio do giro. Antes, nesse caso, o golpe normal cortava o giro no meio. Parece o comportamento certo, como no MU: a habilidade termina e depois vem o golpe. Não acho que o jogador perceba como atraso.
- **PvP sem a proteção (R2-L2):** `TryAttackPlayer` (`Game.Pvp.cs:~28-33`) ainda pode cortar o clipe da habilidade. O efeito **não** sai adiantado, porque `ReachImpactAsync` espera o relógio guardado; só a animação é cortada. É leve, mas recomendo a mesma condição lá, por coerência.
- **Ressalva de processo:** o filme `golpe_e_ataque_auto` força `_attackCooldown = 0` todo quadro (`AjudanteEfeitos.cs:69`). Depois do quadro 33 o golpe normal reinicia a cada quadro e os números se empilham (`folha_golpe_e_ataque_auto.jpg`, +0,75 s). Isso é artefato do teste, não do jogo. A tomada prova a proteção até 55% e nada depois disso.

## 6. O pico do quadro do golpe

`custo.csv`, relógio real, na máquina do Diretor e com os programas dele abertos:
- **O jogo, sem efeito nenhum, já tem um engasgo próprio** de 26 a 37 ms mais ou menos a cada 30 quadros (meio segundo). Aparece em todas as janelas "antes" (por exemplo `906_1x_antes` nos quadros 17 e 49, `907_10x_antes` nos quadros 21 e 53). Não é do efeito, mas o Director deve saber.
- **Primeiro Giratório da sessão:** 55 ms (46 ms na repetição). São 2 a 3 quadros perdidos de uma vez, e numa máquina fraca isso se vê como um tranco curto. Só acontece uma vez por sessão.
- **Giratórios seguintes:** cerca de 30 ms no quadro do golpe, da mesma ordem do engasgo que o jogo já tem. Durante o efeito a mediana vai de 15,5 para 15,3 ms com um herói e de 13,6 para 16,4 ms com dez.
- **Furioso:** 20 a 26 ms no golpe e mediana igual à de antes.
- **Veredito do custo:** **aceitável para entrar.** O tranco do primeiro Giratório é ressalva, não bloqueio. Para tirá-lo, o aquecimento precisa desenhar uma vez a MultiMesh de lâminas com o mesmo número de instâncias. Ele admite que ainda sobra um custo do primeiro desenho.

## DEFEITOS GRAVES

Nenhum.

## DEFEITOS MÉDIOS

- **R2-M1. Giratório claro demais e lâminas em pé por cima dos números.**
  - Onde: `TwistingSlashVfx.cs:55-57,119,210-216`.
  - Prova: `folha_giratorio_costas.jpg` de +0,28 a +1,32 s; `r2_giratorio_frente/f035.jpg` (o "-18" do herói cortado); `folha_giratorio_de_novo.jpg` +0,75 s (o crítico "2321" atrás das lâminas).
  - Sugestão: a da seção 2.
- **R2-M2. Labaredas do Furioso iguais entre si, parecendo velas.**
  - Onde: `RagefulBlowVfx.cs` (desenho das labaredas) e `vfx_chama.gdshader`.
  - Prova: `r2_furioso_lado/f024.jpg` e `custo_dez_vivos_907.jpg`.
- **R2-M3. Tranco de 46-55 ms no primeiro Giratório da sessão** (`relato_custo_primeiro_golpe.txt`).
- **R2-M4. A linha do `Game.cs` muda o ataque automático.** É regra de jogo, fora do limite do papel de efeitos. O Director decide se fica e avisa o Diretor (continuação do M9).

## DEFEITOS LEVES

- **R2-L1.** Brasas como contas brancas, lascas quase cúbicas e a linha laranja de 7,2 m no Furioso.
- **R2-L2.** `TryAttackPlayer` (PvP) sem a mesma proteção.
- **R2-L3.** O rastro do Giratório continua uns 0,2 s sobre o golpe normal quando o ataque automático entra aos 55%: a janela do rastro vai até 72% do `SkillSpin`, `Game.Skills.cs` da cópia, 148.
- **R2-L4.** `_skillClip` nunca é zerado. Hoje não faz efeito (seção 5), mas é estado que fica.
- **R2-L5.** Continuam da 1ª rodada: L5 (precisa de protocolo), L7 (não conferido), L8 (MP nos filmes), L9 (`.uid` dos shaders, conferir no commit), e o cliente só deixa usar com monstro a 6,8 m.
- **R2-L6.** No filme de frente, o monstro de prova esconde o herói. Ele admite. É defeito da prova, não do efeito.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- O tempo do golpe: nasce no 1º quadro depois de 32%, nunca adiantado, e sem efeito se o herói morreu.
- O Giratório: miolo livre de 0,8 m, densidade e tamanho das lâminas, sem círculo no chão, seguindo o herói e reiniciando em vez de empilhar.
- O Furioso: fendas pretas quebradas com brasa (`vfx_fenda`), clarão pequeno e baixo, onda fina e rápida.
- A biblioteca: `VfxNode` com `Follow`/`Claim`, materiais divididos e nada vivo depois (recursos 173 -> 173).

## IDEIAS (são ideias)

- **Ideia:** efeito dos outros jogadores (quando existir) com metade das lâminas e das labaredas e 60% da força. Resolve os dez heróis lavando a tela.
- **Ideia:** no Giratório, alguns riscos ciano saturados atrás das lâminas de fora, para a borda se ler pela cor e não pela clareza.
- **Ideia:** um quadro de prova no Baixo das duas habilidades. A máquina do Diretor é fraca, e o Baixo (36 lâminas) nunca foi visto.

## NÃO CONFERI

- **Online:** os efeitos com servidor, inclusive a resposta chegando depois do golpe. Não rodo contra o servidor do Diretor.
- **Baixo e Médio rodando:** não filmei e não rodei. Li o código: 36 e 54 lâminas, 6 fendas no Baixo, sem luz. As labaredas do Furioso não diminuem com a qualidade; só o número de fendas muda (`RagefulBlowVfx.cs:231`).
- **Chão inclinado** (L7).
- **Se a lâmina encosta no chão no Furioso:** de costas, o rastro continua uma linha vertical no quadro do efeito (`r2_fur_costas_zoom11a18.jpg` `f014`). A perspectiva não deixa concluir. Igual à 1ª rodada.
- **O filme `morto_antes_do_golpe` quadro a quadro:** conferi pelo log e pelo código.
- **Rodar a cópia eu mesmo:** compilei, mas não rodei o Godot. Os filmes e o custo são dele; reli quadro a quadro, mas não refiz a medida.

## SÓ MELHORA COM CRÉDITO

Nada.

## DECISÃO DO DIRETOR NECESSÁRIA

1. O raio de 7,2 m (D4 da ficha). Continua valendo o que disse na 1ª rodada.
2. O Giratório seguir o herói e durar 1,8 s (pergunta 3 da ficha).
3. A cor do Giratório: azul saturado como na G5 ou o azul-gelo claro de agora. É identidade visual e decide o Diretor. Eu recomendo o saturado.
4. Informar: a habilidade agora não é cortada pelo ataque automático até 55% do golpe, e offline o dano sai no golpe.

## Para entrar no cliente de verdade

- **Aplicar como patch:**
  - `C:\tmp\critico_efeitos\skills.diff` (`Game.Skills.cs`);
  - `C:\tmp\critico_efeitos\game_ataque_auto.diff` (a linha do `Game.cs`, separada, para o Director poder decidir sobre ela à parte).
- **Copiar:**
  - os 5 arquivos de `Effects/`;
  - os 4 shaders, gerando os `.uid`.
- **Não entram em `Client/Scripts`:** `AjudanteEfeitos.cs`, `AjudanteHeroi.cs` e `AjudanteDeTeste.cs`.
- **Compilar só quando o jogo do Diretor estiver fechado.**
