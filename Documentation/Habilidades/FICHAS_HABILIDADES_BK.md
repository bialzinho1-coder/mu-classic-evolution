# Habilidades do Dark Knight: ficha por habilidade (regra, golpe e efeito)

Proposta do MU Online Game Designer, 2026-12-08. **Rascunho para o Game Director. Nada aqui foi aprovado.**

O pedido do Diretor, em 2026-12-08, foi: "Tem alguém que é responsável pela parte de efeito vfx pra usar nas magias? Quero já deixar as magias do BK pronta com animação e efeitos".

## Como ler

- **Confirmado (fonte):** o número ou a frase está na fonte citada.
- **Hipótese:** não há fonte. Pode ser memória de quem jogou, um palpite a partir de um vídeo, ou uma proposta.
- **Visto no vídeo:** está num vídeo do Diretor, em `Research/VideosMU/2026-12-07/`.
  - "q" é o número do quadro; os vídeos têm cerca de 30 quadros por segundo.
  - Ver um efeito no vídeo **não diz qual é a habilidade**: o nome da habilidade não aparece na tela.

O que este documento não repete, porque já está escrito em outro lugar:

| Assunto | Onde está |
|---|---|
| O movimento do corpo em cada golpe e a duração estimada | [`../Armas/REFERENCIA_POSTURAS_E_GOLPES_BK.md`](../Armas/REFERENCIA_POSTURAS_E_GOLPES_BK.md), seção 3 |
| O conjunto mínimo de clipes (25 a 36) | Mesmo arquivo, seção "Conjunto mínimo de animações" |
| Qual golpe cada uma das 51 armas dá | [`../Armas/ARMAS_BK_MAOS_E_NIVEIS.md`](../Armas/ARMAS_BK_MAOS_E_NIVEIS.md) e a decisão DEC-172 |
| As regras em vigor | Decisões #85 (golpes e orbes), #87 (Combo), #107 (opção Skill, Empalar, Defesa), #126 (clipes e ponto de impacto), #172 (golpe de cada arma) |

Limites:
- A aparência do original serve só como referência de forma, cor e ritmo.
- Nenhum arquivo, textura, modelo ou som do jogo original; nada gerado a partir de quadro de vídeo.
- O OpenMU (`Research/OpenMU`, licença MIT) foi usado só como leitura.

### O que o jogo tem hoje, igual para todas as fichas

- **Clipe:** cada habilidade toca o clipe de `AnimationRules.SkillClip`, no arquivo `Server/src/MuClassicEvolution.Server.Persistence/AnimationRules.cs`.
  - Os clipes estão definidos em `Tools/Blender/heroi/movimentos.py`, linhas 988-993:

    | Clipe | Duração |
    |---|---|
    | SkillDown | 0,87 s |
    | SkillThrust | 0,8 s |
    | SkillUp | 1,0 s |
    | SkillSpin | 0,93 s |
    | SkillSlash | 0,8 s |
    | Buff | 0,93 s |

  - **Não conferido:** se o DK que está sendo refeito do zero já tem esses clipes.
  - A velocidade do clipe se ajusta à recarga, entre 0,85x e 1,8x. O dano aparece a 32% do clipe (#126).
- **Efeito:** só há três efeitos genéricos, em `Client/Scripts/Effects/SkillEffects.cs` e `Client/Scripts/Game.Skills.cs`, linhas 595-618 e 556-593. São feitos com malhas simples, brilho aditivo e partículas, sem textura (#66).

  | Efeito | Usado por | Aparência | Duração |
  |---|---|---|---|
  | `Slash` | todo golpe de alvo único | arco azul-claro (0,75; 0,85; 1) mais faíscas, no alvo | 0,35 s |
  | `Ring` | todo golpe em volta do herói | anel laranja (1; 0,55; 0,15) no chão, com raio de 6,8 m | 0,7 s |
  | `Aura` | buffs | coluna dourada mais anel de 2,2 m | 1,1 s |

- **O que falta em todas:**
  1. **Efeito próprio para cada habilidade.**
  2. **Efeito no tempo do golpe.** Hoje o efeito sai quando o servidor responde (`Game.Skills.cs:292` e `:308`), não no impacto aos 32% do clipe.
  3. **Rastro na arma durante o golpe.**
  4. **Sinal visual que dure enquanto o buff está ativo.**

  **Não conferido:** se os outros jogadores veem o efeito.

---

## Ordem em que o jogador aprende

| # | Habilidade | Como vem | Nível |
|---|---|---|---|
| 1 | Defesa (911) | escudo do Broquel para cima, com a opção Skill | 1 |
| 2 | Golpes da arma (901-905) | a arma equipada, com a opção Skill. Ordem provável: Golpe Ascendente, Golpe Descendente, Estocada, Ciclone, Corte (**Hipótese**; depende da exigência de cada arma, que está em `ARMAS_BK_MAOS_E_NIVEIS.md`) | o da arma |
| 3 | Empalar (910) | qualquer haste na mão (#172) | 28 |
| 4 | Golpe Giratório (906) | orbe, comprado com o Hanzo | 80 |
| 5 | Fortaleza Maior (909) | orbe | 120 |
| 6 | Golpe Mortal (908) | orbe | 160 |
| 7 | Golpe Furioso (907) | orbe | 170 |
| extra | Combo (#87) | missão do Blade Knight | — |

---

## Ficha 1 — Defesa (Defense, id 911)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| De onde vem | escudo com a opção Skill | Confirmado (#107; OpenMU) |
| Nível | nenhum | Confirmado (OpenMU `Version075/SkillsInitializer.cs:59`) |
| Mana | 30 | Confirmado (mesma linha) |
| Alvo | o próprio herói | Confirmado (mesma linha) |
| Efeito | 50% menos dano recebido, por 4 s | Confirmado (OpenMU `Skills/DefenseEffectInitializer.cs`: `Duration = 4`, `DamageReceiveDecrement 0.50`) |
| Termina com a morte | sim | Confirmado (mesmo arquivo) |

- "Reduce the damage taken from enemy strikes by 50%": Confirmado (guia Webzen, https://muonline.webzen.com/en/gameinfo/guide/detail/5).
- **Aparência (Hipótese, de memória):**
  - O herói ergue o escudo à frente do corpo e fica nessa pose.
  - O escudo brilha.
  - O guia descreve só "postura defensiva".
  - Nenhuma fonte descreve a cor nem o som.

**2. Nos vídeos:** não filmada. Na leva 2, o golpe com escudo (G8) também não foi filmado.

**3. No jogo hoje**
- A regra está completa (#107: MP 30, 50% por 4 s, contra monstro e no PvP).
- O clipe é `Buff`, porque não existe um clipe de escudo; a REFERENCIA aponta isso como divergência.
- O efeito é a `Aura` dourada genérica.
- **Falta:**
  - um clipe "escudo à frente";
  - um brilho no escudo que dure os 4 s;
  - o efeito sumir quando a Defesa acaba ou o herói morre.

**4. Muda com a arma?** Só existe com escudo, então só há a pose de espada e escudo. Uma variante basta.

**5. Prioridade:** média. É fácil de fazer e o jogador vê desde o nível 1.

**Proposta de efeito (Hipótese)**
- Um brilho branco-azulado no escudo, que acende em 0,15 s e fica por 4 s.
- Uma placa translúcida curva à frente do herói, com cerca de 1,2 m de altura e opacidade de 25%, que pulsa a cada golpe absorvido.
- Some em 0,2 s quando o buff acaba.

---

## Ficha 2 — Golpe Ascendente (Uppercut, id 903)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| De onde vem | 3 espadas de uma mão (Espada do Assassino, Cutelo de Guerra, Espada da Serpente) | Confirmado (DEC-172; OpenMU `VersionSeasonSix/Items/Weapons.cs`) |
| Mana | 8 | Confirmado (OpenMU `Version075/SkillsInitializer.cs:62`) |
| Alcance | 2 | Confirmado (mesma linha) |
| Alvo | um só | Confirmado (mesma linha) |
| Deslocamento | o herói vai até o alvo e o empurra | Confirmado (`movesToTarget` e `movesTarget`) |

- O movimento é "cleaves into an enemy through an upward slashing motion": Confirmado (guia Webzen).
- **Aparência (Hipótese):** um rastro claro na lâmina, em arco de baixo para cima, e um clarão pequeno no alvo.

**2. Nos vídeos:** não identificada.

**3. No jogo hoje**
- A regra existe: MP 8, multiplicador 2 + Energia/1000 (#85).
- O clipe é `SkillUp`, com 1,0 s.
- O efeito é o `Slash` genérico, um arco que **não segue a direção do golpe**.
- **Falta:**
  - o rastro na arma seguindo o arco;
  - o efeito no impacto;
  - "ir até o alvo e empurrar" (já apontado na REFERENCIA).

**4. Muda com a arma?** Não. Só existe com espada de uma mão; serve com ou sem escudo.

**5. Prioridade:** baixa. Só 3 armas dão este golpe.

---

## Ficha 3 — Golpe Descendente (Falling Slash, id 901)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| De onde vem | 10 armas: machados, maças e a Espada Solar | Confirmado (DEC-172) |
| Mana | 9 | Confirmado (OpenMU `Version075/SkillsInitializer.cs:60`) |
| Alcance | 3 | Confirmado (mesma linha) |
| Alvo | um só | Confirmado (mesma linha) |
| Deslocamento | vai até o alvo e o empurra | Confirmado (mesma linha) |

- O guia Webzen confirma o golpe de cima para baixo usando o corpo todo e o dano em dobro.
- **Aparência (Hipótese):** um rastro vertical da arma e um impacto com poeira no chão, na frente do alvo.

**2. Nos vídeos:** não identificada.

**3. No jogo hoje**
- A regra existe.
- O clipe é `SkillDown`, com 0,87 s.
- O efeito é o `Slash` genérico.
- **Falta:** o rastro vertical e a poeira no chão no impacto.

**4. Muda com a arma?** Sim. Há machado de uma mão, machado e maça de duas mãos e a Espada Solar. A segunda mão entra no cabo nas armas de duas mãos. São duas variantes: uma mão e duas mãos.

**5. Prioridade:** média. São 10 armas.

---

## Ficha 4 — Estocada (Lunge, id 902)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| De onde vem | 5 armas: quatro espadas e a Lança da Serpente | Confirmado (DEC-172) |
| Mana | 9 | Confirmado (OpenMU `Version075/SkillsInitializer.cs:61`) |
| Alcance | 2 | Confirmado (mesma linha) |
| Deslocamento | vai até o alvo e o empurra | Confirmado (mesma linha) |

- Os "quick stab attacks": Confirmado (guia Webzen).
- **Aparência (Hipótese):** um rastro reto e curto à frente e um clarão pontual no alvo.

**2. Nos vídeos:** não identificada.

**3. No jogo hoje**
- A regra existe.
- O clipe é `SkillThrust`, com 0,8 s.
- O efeito é o `Slash` genérico, que tem a forma errada: um arco num golpe reto.

**4. Muda com a arma?** Sim. Há três variantes: espada de uma mão, espada de duas mãos e haste com as duas mãos.

**5. Prioridade:** média.

---

## Ficha 5 — Ciclone (Cyclone, id 904)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| De onde vem | 17 armas, as espadas e hastes mais fortes | Confirmado (DEC-172) |
| Mana | 9 | Confirmado (OpenMU `Version075/SkillsInitializer.cs:63`) |
| Alcance | 2 | Confirmado (mesma linha) |
| Alvo | **um só**, apesar do nome | Confirmado (mesma linha: `DirectHit`) |
| Deslocamento | vai até o alvo e o empurra | Confirmado (mesma linha) |

- "Swinging a sword in a wide arc": Confirmado (guia Webzen).
- **Aparência (Hipótese):** o corpo dá um giro com a arma esticada, deixando um rastro horizontal em círculo.

**2. Nos vídeos**
- **F15** é um giro com rastro azul e as duas espadas abertas na horizontal.
  - Vídeos 182416 (q30-36 e q88-94) e 182439 (q12-16).
  - O giro dura cerca de 0,2 s.
- **Hipótese:** F15 é o Ciclone das duplas e não o Golpe Giratório, porque é curto e não deixa nada em volta depois.

**3. No jogo hoje**
- A regra existe, com alvo único, como no original.
- O clipe é `SkillSpin`, **o mesmo do Golpe Giratório**. A REFERENCIA já aponta isso.
- O efeito é o `Slash` genérico.

**4. Muda com a arma?** Sim. Há quatro variantes: uma mão, duas espadas, duas mãos e haste.

**5. Prioridade:** **alta.** São 17 armas, as de meio e fim de jogo.

**Proposta de efeito (Hipótese)**

| Parte | Proposta |
|---|---|
| Rastro | rastro azul-claro na lâmina durante o giro, com 0,25 s |
| Anel | anel horizontal na altura da cintura, raio de cerca de 1,5 m, que some em 0,3 s |
| No alvo | faíscas brancas no impacto |

O rastro segue a arma, não o alvo.

---

## Ficha 6 — Corte (Slash, id 905)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| De onde vem | 4 armas pesadas: Espada Gigante, Espada de Cristal, Quebra-Trevas e Machado do Dragão do Caos | Confirmado (DEC-172) |
| Mana | 10 | Confirmado (OpenMU `Version075/SkillsInitializer.cs:64`) |
| Alcance | 2 | Confirmado (mesma linha) |
| Deslocamento | vai até o alvo e o empurra | Confirmado (mesma linha) |

- "Uses both blades of a sword to cut an enemy": Confirmado (guia Webzen).
- **Aparência (Hipótese):** um corte diagonal largo com rastro grosso.

**2. Nos vídeos:** não identificada. As tiras `d900_golpe` da leva 2 são de duplas; não dá para afirmar que golpe é.

**3. No jogo hoje**
- A regra existe.
- O clipe é `SkillSlash`, com 0,8 s.
- O efeito é o `Slash` genérico, o mais próximo do certo entre os golpes.
- **Falta:** o rastro na arma.

**4. Muda com a arma?** Sim. Três armas são de duas mãos e uma é machado de duas mãos, então é uma variante de duas mãos.

**5. Prioridade:** baixa. São só 4 armas, todas de fim de jogo.

---

## Ficha 7 — Empalar (Impale, id 910)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| Nível | 28 | Confirmado (OpenMU `Version095d/SkillsInitializer.cs:80`) |
| Mana | 8 | Confirmado (mesma linha) |
| Dano próprio | 15 | Confirmado (mesma linha) |
| Alcance | 3 | Confirmado (mesma linha) |
| Como se aprende | **orbe**: Orbe do Empalar, nível 28, 10.000 Zen | Confirmado (OpenMU `VersionSeasonSix/Items/Orbs.cs:48`) |

- No 0.95d do OpenMU a habilidade existe, mas o orbe não.
- "The knight wielding a spear weapon": Confirmado (guia Webzen).
- Que precise de montaria: não conferido.
- **Aparência (Hipótese):** uma estocada com as duas mãos na haste e um rastro reto mais longo que o da Estocada.

**2. Nos vídeos**
- O golpe com haste não foi filmado (G12).
- A leva 2 só mostra a foice parada e correndo.

**3. No jogo hoje**
- Hoje o Empalar é o golpe da arma das três lanças (`ClassicSkills.WeaponSkill` 25-27), com MP 8 e dano 15.
- O clipe é `SkillThrust`, com uma mão, sem pegada de haste.
- O efeito é o `Slash` genérico.
- A DEC-172, aprovada, muda isso: o Empalar passa a valer com qualquer haste, ao lado do golpe da arma. **Ainda não está no código.**

**4. Muda com a arma?** Só existe com haste, então é uma variante: haste com as duas mãos.

**5. Prioridade:** baixa. Depende de haver modelo de haste e pegada de duas mãos.

---

## Ficha 8 — Golpe Giratório (Twisting Slash, id 906)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| Orbe | Orbe do Golpe Giratório, nível 80, 29.000 Zen | Confirmado (OpenMU `Version095d/Items/Orbs.cs:34`) |
| Mana | 10 | Confirmado (OpenMU `VersionSeasonSix/SkillsInitializer.cs:161`) |
| AG | 10 | Confirmado (mesma linha) |
| Distância | 2 | Confirmado (mesma linha) |
| Elemento | vento | Confirmado (mesma linha) |
| Tipo | área com acerto automático | Confirmado (mesma linha) |

- "Whirl his weapon around him to attack all adjacent targets": Confirmado (guia Webzen).
- **Aparência (Hipótese):** o herói gira no lugar e um redemoinho de lâminas gira em volta dele.

**2. Nos vídeos**
- **G5, o anel de espadas azuis.** Está em 233913 q135-196, na tira `tiras_leva2/d913.jpg`.
  - O herói fica parado no centro.
  - Dezenas de espadas azul-claras, deitadas no chão e apontando para fora, giram em anel largo.
  - O raio é de cerca de 2 alturas do herói na tela, uns 3,5 m. **Hipótese:** a medida foi feita na tela, sem escala.
  - Dura pelo menos 2 s; o vídeo acaba antes do fim.
  - Em q129-132, logo antes, o herói faz um golpe que não dá para ler.
- **Identificação (Hipótese forte):** G5 é o Golpe Giratório.
  - Bate com "em volta de si", com o elemento vento e com a arma de duplas.
  - É o único golpe de área do cavaleiro antes do nível 170.
  - **Não se pode descartar** que seja uma versão de temporada posterior, porque o cliente filmado é de outra versão (v3.4.73). O Diretor confirma.

**3. No jogo hoje**
- A regra existe: nível 80, MP 10, AG 10, recarga de 1 s, "em volta".
  - O raio é o mesmo de todo golpe em volta: 60 unidades, cerca de 7,2 m (`PlayerReach.AreaRadius`).
- O clipe é `SkillSpin`, dividido com o Ciclone.
- O efeito é o `Ring` laranja genérico, com a cor errada (no original o elemento é vento).
- **Falta:** o efeito do anel de espadas e um clipe próprio.

**4. Muda com a arma?** O guia diz "com qualquer arma". O giro com o braço esticado muda de pegada. Há quatro variantes: uma mão, duplas, duas mãos e haste. **Hipótese:** o efeito é o mesmo para todas as armas.

**5. Prioridade:** **a mais alta.** É a habilidade mais usada do cavaleiro, entra no Combo e é o único efeito com vídeo limpo.

**Proposta de efeito (Hipótese, a partir de G5; arte própria)**

| Parte | Proposta |
|---|---|
| Lâminas | 16 a 24 lâminas azul-claras, translúcidas e brilhantes, com o desenho genérico nosso, não a arma do herói |
| Posição | deitadas a 0,3-0,5 m do chão, apontando para fora |
| Abertura | o anel abre de 0,5 m até o raio da área em 0,3 s |
| Giro | cerca de 1 volta por segundo, por 1,2 s |
| Fim | some em 0,3 s |
| No alvo | um corte azul pequeno em cada monstro atingido, no instante do dano |
| Duração total | cerca de 1,8 s |

- No vídeo durou 2 s ou mais. A duração fica para o Diretor (pergunta 3).
- O raio do efeito deve ser **o mesmo da área que acerta**. O raio está na divergência D4.

---

## Ficha 9 — Fortaleza Maior (Greater Fortitude, id 909)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| Orbe | nível 120, 43.000 Zen | Confirmado (OpenMU `VersionSeasonSix/Items/Orbs.cs:49`) |
| Mana | 22 | Confirmado (OpenMU `VersionSeasonSix/SkillsInitializer.cs:168`) |
| AG | 24 | Confirmado (mesma linha) |
| Alvo | a party | Confirmado (mesma linha: `ImplicitParty`) |
| Bônus de HP | +12% + Energia/20 % + Vitalidade/100 % + 1% por membro da party perto, até 200% | Confirmado (OpenMU `Skills/LifeSwellEffectInitializer.cs`) |
| Duração | 60 s + 1 s para cada 180 de Energia, até 180 s | Confirmado (mesmo arquivo) |

- **Aparência (Hipótese):** o herói para e ergue a arma; uma aura em volta dele e de cada membro da party.

**2. Nos vídeos:** não identificada. O brilho branco em anel na cintura da primeira leva (q67-77) não pode ser atribuído a ela.

**3. No jogo hoje**
- A regra existe (#85, marcada como "valor próprio"): +12% + Vitalidade/100 % + Energia/20 %, até 60%, por 60 s + Energia/10 s, com MP 22 e AG 24.
  - **Diferenças do OpenMU:** sem o +1% por membro da party, com teto de 60% e não de 200%, e com duração muito maior.
  - Com 1.000 de Energia, a duração fica 160 s aqui e 65 s no OpenMU. Ver divergência D2.
- O clipe é `Buff`.
- O efeito é a `Aura` dourada, só em quem lançou.
- **Falta:**
  - a aura nos membros da party;
  - um sinal que dure enquanto o buff está ativo.

**4. Muda com a arma?** Hipótese: uma variante por pegada, ou uma só com a arma abaixada.

**5. Prioridade:** média.

---

## Ficha 10 — Golpe Mortal (Death Stab, id 908)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| Orbe | nível 160, 85.000 Zen | Confirmado (OpenMU `VersionSeasonSix/Items/Orbs.cs:53`) |
| Dano próprio | 70 | Confirmado (OpenMU `VersionSeasonSix/SkillsInitializer.cs:163`) |
| Distância | 2 | Confirmado (mesma linha) |
| AG | 12 | Confirmado (mesma linha) |
| Mana | **15** | Confirmado (mesma linha) |
| Elemento | vento | Confirmado (mesma linha) |
| Alvo | o escolhido **mais os vizinhos a 1 de distância** | Confirmado (mesma linha: `ExplicitWithImplicitInRange`, `implicitTargetRange: 1`) |

- "Similar to the lunge skill but is enhanced by the elemental power of wind": Confirmado (guia Webzen).
- **Aparência (Hipótese):** uma estocada funda e uma espiral de vento que sai da ponta da arma até o alvo.

**2. Nos vídeos:** não identificada. F16 (braço para cima) e F17 (rastro vermelho) não batem com uma estocada.

**3. No jogo hoje**
- A regra existe (#85): nível 160, **MP 12**, AG 12, dano 70, recarga de 1 s, **alvo único**.
- O clipe é `SkillThrust`.
- O efeito é o `Slash` genérico.
- **Falta:**
  - a espiral de vento;
  - acertar os vizinhos (divergência D3);
  - o MP do original (divergência D1).

**4. Muda com a arma?** Como na Estocada: três variantes (uma mão, duas mãos e haste), mais as duplas.

**5. Prioridade:** alta. É o principal golpe de alvo único do fim de jogo e entra no Combo.

**Proposta de efeito (Hipótese)**
- Uma espiral branco-esverdeada, cor de vento, que sai da ponta da arma no impacto.
- Ela percorre até o alvo em 0,15 s, com 0,4 m de diâmetro.
- Um estouro em leque no alvo, com faíscas que também caem nos vizinhos atingidos.

---

## Ficha 11 — Golpe Furioso (Rageful Blow, id 907)

**1. O original**

| Item | Valor | Marcação |
|---|---|---|
| Orbe | nível 170, 150.000 Zen | Confirmado (OpenMU `VersionSeasonSix/Items/Orbs.cs:47`) |
| Dano próprio | 60 | Confirmado (OpenMU `VersionSeasonSix/SkillsInitializer.cs:162`) |
| Distância | 3 | Confirmado (mesma linha) |
| AG | 20 | Confirmado (mesma linha) |
| Mana | **25** | Confirmado (mesma linha) |
| Elemento | terra | Confirmado (mesma linha) |
| Tipo | área com acerto automático | Confirmado (mesma linha) |

- O guia Webzen não cita "Rageful Blow". Ele traz "Earth Break: an area attack that unleashes shockwaves with the elemental power of the earth".
- **Hipótese:** é o mesmo golpe com outro nome, porque bate com o elemento terra e a área.

**2. Nos vídeos**
- **F13, "rachaduras de fogo"**:
  - Espadão em 184331 e 184338.
  - Duplas em 184407.
  - Com o espadão, um braço sobe acima da cabeça (q5-10), o herói agacha e golpeia o chão (q15-20), depois vêm rachaduras vermelhas e explosão espalhada (q25-40).
  - Em 184338 o golpe se repete a cada 45-50 quadros, cerca de 1,5 s.
- **Identificação (Hipótese forte):** F13 é o Golpe Furioso.
  - Bate com o golpe no chão, as ondas de choque e o elemento terra.
  - Aparece com espadão e com duplas, o que bate com "qualquer arma".

**3. No jogo hoje**
- A regra existe (#85): nível 170, **MP 20**, AG 20, dano 60, recarga de 1,5 s, em volta.
- O clipe é `SkillDown`, dividido com o Golpe Descendente.
- O efeito é o `Ring` laranja genérico.
- **Falta:**
  - as rachaduras e a explosão;
  - o MP do original (divergência D1).

**4. Muda com a arma?** Visto no vídeo: com o espadão, o herói golpeia o chão; com duplas, faz uma estocada para a frente com as duas espadas. São variantes por pegada.

**5. Prioridade:** **alta.** Tem vídeo, entra no Combo e é a área do fim de jogo.

**Proposta de efeito (Hipótese, a partir de F13; arte própria)**

| Momento | O que acontece |
|---|---|
| No impacto | clarão laranja no ponto onde a arma bate, à frente do herói |
| 0 a 0,3 s | 6 a 8 rachaduras vermelho-alaranjadas brilhantes saem desse ponto e correm pelo chão até o raio da área |
| 0,3 a 0,8 s | estouros de fogo e pedaços de pedra ao longo das rachaduras |
| 0,8 a 1,3 s | as rachaduras apagam |
| Nos monstros | um estouro pequeno em cada atingido, no instante do dano |

Duração total: cerca de 1,3 s.

---

## Extra — Combo (#87)

- **No original:** um golpe de arma, depois o Golpe Giratório, o Golpe Furioso ou o Golpe Mortal, e um terceiro desses fecha o Combo.
  - Confirmado (OpenMU `VersionSeasonSix/SkillsInitializer.cs:588-600`).
- **No jogo hoje:** a regra existe (#87). O efeito é um estouro e um anel dourados (`Game.Skills.cs:426-427`).
- **Nos vídeos:** F11, as colunas de luz amarelas com o espadão (184050), pode ser o Combo.
  - É uma **Hipótese fraca**: pode ser uma habilidade de temporada posterior.
  - F12 (lâminas do chão) e F14 (gelo, "Slow") não batem com nenhuma habilidade do cavaleiro clássico.
  - **Hipótese:** F12 e F14 são habilidades de versões posteriores ao 97d/99i. Não entram.

---

## Divergências da regra de hoje com o original (proposta; não mudam nada sozinhas)

| # | O quê | Hoje | Original (OpenMU) | Proposta |
|---|---|---|---|---|
| D1 | MP do Golpe Furioso e do Golpe Mortal | 20 e 12 (#85 diz "MP fixo do original") | 25 e 15 (Season 6; o 0.95d não tem esses golpes) | Corrigir para 25 e 15. Parece que o MP foi copiado do AG. |
| D2 | Fortaleza Maior | teto de 60%, 60 + Energia/10 s, sem bônus por membro da party | teto de 200%, 60 + Energia/180 s (até 180 s), +1% por membro perto | Diretor escolhe: manter o valor próprio da #85 ou seguir o original |
| D3 | Alvo do Golpe Mortal | alvo único | alvo mais os vizinhos a 1 de distância | Seguir o original (formato novo: o alvo mais um raio pequeno em volta dele) |
| D4 | Raio do "em volta" do Giratório e do Furioso | 7,2 m para todos | distância 2 e 3 | **Hipótese:** distância em casas, o que daria raios bem menores. Não conferi como o OpenMU usa esse número em área; conferir antes de propor. |
| D5 | Como se aprende o Empalar | golpe da arma (lanças) | orbe do nível 28 (Season 6) | Junto com a DEC-172 (pergunta 5) |
| D6 | Preço do orbe | fórmula própria (`ClassicSkills.Price`): 19.200 / 43.200 / 76.800 / 86.700 | 29.000 / 43.000 / 85.000 / 150.000 | Baixa prioridade; seguir o original se o Diretor quiser |

---

## Tabela-resumo

| Habilidade | Regra pronta? | Clipe hoje | Efeito hoje | O que falta |
|---|---|---|---|---|
| Defesa | sim | `Buff` (errado) | Aura genérica | clipe de escudo, brilho de 4 s |
| Golpe Ascendente | sim | `SkillUp` | Slash genérico | rastro de baixo para cima, ir até o alvo |
| Golpe Descendente | sim | `SkillDown` | Slash genérico | rastro vertical, poeira, variante de duas mãos |
| Estocada | sim | `SkillThrust` | Slash genérico (forma errada) | rastro reto, 3 variantes |
| Ciclone | sim | `SkillSpin` (dividido) | Slash genérico | rastro em giro, clipe separado do Giratório, 4 variantes |
| Corte | sim | `SkillSlash` | Slash genérico | rastro grosso, variante de duas mãos |
| Empalar | em mudança (DEC-172, fora do código) | `SkillThrust` com uma mão | Slash genérico | pegada de haste, D5 |
| Golpe Giratório | sim (D4 em aberto) | `SkillSpin` (dividido) | Ring laranja (cor errada) | anel de espadas azuis (G5), clipe próprio |
| Fortaleza Maior | sim (D2) | `Buff` | Aura dourada | aura na party, sinal enquanto durar |
| Golpe Mortal | parcial (D1, D3) | `SkillThrust` | Slash genérico | espiral de vento, acerto nos vizinhos |
| Golpe Furioso | parcial (D1, D4) | `SkillDown` (dividido) | Ring laranja | rachaduras e explosão (F13) |

**Em todas falta:**
- o efeito no instante do impacto, e não na resposta do servidor;
- o rastro na arma.

---

## O que o Diretor precisa filmar

Cada vídeo deve ter de 3 a 5 s, com a câmera parada e o personagem sozinho, sem monstros na frente. **Diga em voz alta ou anote o nome da habilidade antes de usá-la.**

1. Golpe Giratório com duplas e depois com uma mão. Serve para confirmar G5.
2. Golpe Furioso com espada e escudo. Serve para confirmar F13 e ver a pose com escudo.
3. Golpe Mortal com qualquer arma.
4. Fortaleza Maior, se possível com alguém na party.
5. Defesa com escudo.
6. Ciclone com espada de uma mão. Serve para confirmar F15.
7. Golpe Descendente com machado.
8. Estocada.
9. Golpe Ascendente.
10. Corte.
11. Empalar com haste.

---

## Categoria A (decide o Diretor) e categoria B (só seguir o original)

**Categoria A**

- **A1. Quem faz os efeitos e com que acabamento.** Hoje o jogo não tem papel nem ferramenta própria para efeito visual. Os efeitos são formas simples feitas em código (#66, sem textura de terceiros). O Tripo não faz efeito. É identidade visual.
  - (a) Seguir com efeitos em código: formas, brilho e partículas, com textura desenhada por nós quando precisar, como lâmina, rachadura ou faísca.
  - (b) Criar o papel de quem faz efeito visual, com ferramenta de partículas e texturas próprias desenhadas.
  - **Recomendação:** (a) agora, com as fichas acima como especificação. Rever depois do Giratório e do Furioso prontos.
- **A2. D1 a D4**, que mudam números de combate aprovados na #85. Combate é categoria A.
  - **Recomendação:** D1 e D3 como no original. D2 fica para o Diretor. D4 só depois de conferir o raio.
- **A3. D5**, como se aprende o Empalar, junto com a DEC-172.
- **A4.** Se os efeitos dos vídeos de outra versão (G5, F13) valem como referência do 97d/99i.

**Categoria B (seguir o original, sem pedir)**
- Cada habilidade com o seu efeito, na cor do elemento: vento azul-claro ou branco-esverdeado, terra laranja e vermelha.
- O efeito sai no instante do impacto (32% do clipe, #126).
- O Ciclone e o Golpe Giratório com clipes separados.
- A Defesa com um clipe de escudo.
- O rastro na arma.
- Os buffs com um sinal visual enquanto duram.
- As variantes de pegada do conjunto mínimo da REFERENCIA.

## Perguntas ao Diretor

1. O anel de espadas azuis (G5, vídeo 233913) é o Golpe Giratório?
2. As rachaduras de fogo (F13) são o Golpe Furioso?
3. Quanto tempo o anel do Golpe Giratório deve ficar na tela: cerca de 1,8 s, ou 2 s ou mais, como no vídeo?
4. Os efeitos do cliente filmado (v3.4.73) valem como referência, ou só o que for do 97d/99i?
5. O Empalar: aprendido por orbe no nível 28, como no original, ou automático com qualquer haste, como a DEC-172 deixou?

## Prioridade sugerida

1. **Golpe Giratório**: o efeito G5 e um clipe próprio.
2. **Golpe Furioso**: o efeito F13.
3. **O que vale para todas**: o efeito no impacto e o rastro na arma.
4. **Ciclone.**
5. **Golpe Mortal.**
6. **Defesa.**
7. **Fortaleza Maior.**
8. **Golpe Descendente, Estocada, Corte, Golpe Ascendente e Empalar.**
