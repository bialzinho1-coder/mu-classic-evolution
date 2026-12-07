# Armas do cavaleiro: mãos e exigência de uso

**Estado: MÃOS APROVADAS pelo Diretor em 2026-12-07 ("Sim como o original"). EXIGÊNCIA DE USO APROVADA no mesmo dia, como no original ("Sim confirmado", decisão #170).** Nada aqui está no jogo ainda: falta o código e faltam as decisões de onde cada arma aparece, de 42 ou 51 armas e do dano.

## O que a pesquisa mostrou

Você lembrou certo. No original:

- **A arma exige pontos**, de Força e, em muitas, também de Agilidade. Não exige nível.
- **Só três armas desta lista exigem nível**, e é o nível 380: a Quebra-Espadas, a Flamberga e a Lâmina de Osso. Elas exigem o nível e os pontos.
- **A conta dos pontos** é: 20 + (número da arma × nível do monstro que a solta × 3 ÷ 100). O "número da arma" é o que as tabelas de item mostram (Espada Gigante: 140). A exigência de verdade sai da conta (Espada Gigante: 238 de Força).
- **Arma melhorada exige mais:** cada +1 conta como 3 níveis de queda a mais; a excelente, 25 a mais; cada nível da opção de dano adicional, 4 de Força a mais.
- **O que segura a arma forte no original não é o nível nem os pontos:** um cavaleiro que põe os pontos só no que a arma pede alcança 39 das 51 até o nível 51, e todas as que não pedem nível até o 156. O que segura é onde ela cai: só monstros de nível alto soltam as armas fortes.

Fonte: `Research/OpenMU` (código aberto, licença MIT), arquivos `VersionSeasonSix/Items/Weapons.cs` (os números de cada arma), `Initialization/Items/BuiltInItemStatProfiles.cs` e `GameLogic/ItemExtensions.cs` (a conta). As 51 armas foram conferidas uma a uma contra essa tabela (nível de queda, mãos e classe). Procurei uma segunda fonte na internet para a conta e **não achei**; ela está confirmada só pelo OpenMU.

**Correção:** na versão anterior deste arquivo a coluna "Exige no original" mostrava o número da tabela (por exemplo "FOR 140"), não a exigência de verdade. Agora mostra a exigência de verdade.

## Como ler

- **Mãos (aprovado):** como no original. Arma de duas mãos não deixa usar escudo.
- **Golpe (aprovado em 2026-12-07, #172; ainda não está no código):** a habilidade que a arma dá a quem a equipa. A arma só dá o golpe se vier com a opção Skill (#107). Conferido arma por arma contra o OpenMU.
- **Força / Agilidade:** os pontos que a arma +0 comum exige. Traço = não exige.
- **Nível:** o nível que a arma exige. Traço = não exige nível.
- **Mais cedo:** o nível em que um cavaleiro alcança a exigência se puser todos os pontos só nela (ele começa com 28 de Força e 20 de Agilidade e ganha 5 pontos por nível, igual ao original). É o piso; na prática vem depois, porque o jogador também põe pontos em Vitalidade e Energia.
- **Dano no original:** só para comparar a força entre as armas. Os números de dano do nosso jogo são outra escala e ainda não foram decididos.
- **Loja no original / Cai de:** onde a arma aparece no original. O monstro solta armas do nível dele até 11 níveis abaixo; a arma vem com +1 a cada 3 níveis que o monstro tem a mais. Traço na loja = nenhuma loja vende. **Aprovado para o nosso jogo em 2026-12-07 (#171), com cinco ajustes: nível de item próprio, +N na arma que cai (até +3), preço pela conta do original, as três lanças do Hanzo mantidas e valor próprio para a Máquina do Caos. Ainda não está no código.**
- **Imagem:** `L2 nº 6` = lote 2, imagem 6 da folha numerada; `L3` = lote 3. `?` = encaixe sugerido por mim; troque à vontade.
- **Hoje no jogo:** a arma do catálogo atual que corresponde, com o que ela exige hoje.

## Resumo

- 51 armas: **24 de uma mão, 27 de duas mãos**.
- **19 exigem só Força; 32 exigem Força e Agilidade.** 3 exigem também o nível 380.
- 3 não caem de monstro no original (vêm de evento ou da máquina do Caos): Machado do Dragão do Caos, Espada Divina do Arcanjo, Haste Real Ancestral.
- Com imagem ou encaixe sugerido: **32**. Sem imagem: **19**.

## Espadas

| Código | Nome proposto | Original | Mãos | Golpe | Força | Agilidade | Nível | Mais cedo | Dano no original | Loja no original | Cai de | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| E01 | Espada Curta | Short Sword | uma | sem golpe | 25 | - | - | 1 | 3-7 | Hanzo (Lorencia); Rhea (Elbeland, versão posterior) | monstro de nível 3 a 14 | falta | 1 Espada Curta (nível 1) |
| E02 | Punhal de Ferro | Kris | uma | sem golpe | 27 | 27 | - | 3 | 6-11 | Hanzo (Lorencia); Rhea (Elbeland, versão posterior) | monstro de nível 6 a 17 | falta | - |
| E03 | Florete de Duelo | Rapier | uma | sem golpe | 33 | 30 | - | 4 | 9-15 | Hanzo (Lorencia); Rhea (Elbeland, versão posterior) | monstro de nível 9 a 20 | L3 nº 8? | - |
| E04 | Espada do Assassino | Sword of Assassin | uma | Golpe Ascendente | 41 | 34 | - | 7 | 12-18 | Hanzo (Lorencia) | monstro de nível 12 a 23 | falta | 901 (nível 20, FOR 24) |
| E05 | Catana Temperada | Katana | uma | Estocada | 58 | 39 | - | 11 | 16-26 | - | monstro de nível 16 a 27 | falta | - |
| E06 | Gládio | Gladius | uma | Estocada | 86 | - | - | 13 | 20-30 | Hanzo (Lorencia) | monstro de nível 20 a 31 | L3 nº 2? | 902 (nível 120, FOR 187) |
| E07 | Cutelo de Guerra | Falchion | uma | Golpe Ascendente | 106 | - | - | 17 | 24-34 | Hanzo (Lorencia) | monstro de nível 24 a 35 | falta | - |
| E08 | Espada da Serpente | Serpent Sword | uma | Golpe Ascendente | 137 | - | - | 23 | 30-40 | Hanzo (Lorencia) | monstro de nível 30 a 41 | L3 nº 6? | - |
| E09 | Espada da Salamandra | Sword of Salamander | **duas** | Estocada | 118 | - | - | 19 | 32-46 | Zienna (Devias) | monstro de nível 32 a 43 | L3 nº 10? | - |
| E10 | Lâmina Larga | Blade | uma | Ciclone | 106 | 74 | - | 28 | 36-47 | Hanzo (Lorencia) | monstro de nível 36 a 47 | L2 nº 1 | 903 (nível 220, FOR 422) |
| E11 | Sabre Pálido | Light Saber | **duas** | Ciclone | 116 | 92 | - | 33 | 47-61 | Alex (Lorencia, versão posterior) | monstro de nível 40 a 51 | falta | - |
| E12 | Espada Lendária | Legendary Sword | **duas** | Estocada | 178 | - | - | 31 | 56-72 | Zienna (Devias) | monstro de nível 44 a 55 | L3 nº 11? | - |
| E13 | Lâmina Dupla | Double Blade | uma | Ciclone | 120 | 120 | - | 40 | 48-56 | Zienna (Devias) | monstro de nível 48 a 59 | falta | - |
| E14 | Espada Gigante | Giant Sword | **duas** | Corte | 238 | - | - | 43 | 60-85 | Zienna (Devias) | monstro de nível 52 a 63 | L3 nº 12? | 904 (nível 380, FOR 912) |
| E15 | Espada Solar | Heliacal Sword | **duas** | Golpe Descendente | 255 | - | - | 47 | 73-98 | Zienna (Devias) | monstro de nível 56 a 67 | L3 nº 7? | - |
| E16 | Espada do Relâmpago | Lightning Sword | uma | Ciclone | 179 | 108 | - | 49 | 59-67 | Zienna (Devias) | monstro de nível 59 a 70 | L3 nº 3? | - |
| E17 | Espada de Cristal | Crystal Sword | **duas** | Corte | 300 | 171 | - | 86 | 89-120 | - | monstro de nível 72 a 83 | L3 nº 15? | - |
| E18 | Espada da Destruição | Sword of Destruction | uma | Ciclone | 413 | 167 | - | 108 | 82-90 | Bolo (Karutan, versão posterior) | monstro de nível 82 a 93 | L2 nº 18 | - |

## Machados

| Código | Nome proposto | Original | Mãos | Golpe | Força | Agilidade | Nível | Mais cedo | Dano no original | Loja no original | Cai de | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| M01 | Machadinha | Small Axe | uma | sem golpe | 21 | - | - | 1 | 1-6 | Rhea (Elbeland, versão posterior) | monstro de nível 1 a 12 | falta | - |
| M02 | Machado de Mão | Hand Axe | uma | sem golpe | 28 | - | - | 1 | 4-9 | Hanzo (Lorencia); Rhea (Elbeland, versão posterior) | monstro de nível 4 a 15 | falta | - |
| M03 | Machado de Duas Lâminas | Double Axe | uma | Golpe Descendente | 57 | - | - | 7 | 14-24 | Hanzo (Lorencia) | monstro de nível 14 a 25 | falta | - |
| M04 | Tomahawk | Tomahawk | uma | Golpe Descendente | 74 | - | - | 11 | 18-28 | Hanzo (Lorencia) | monstro de nível 18 a 29 | L2 nº 2? | - |
| M05 | Machado de Batalha | Battle Axe | **duas** | Golpe Descendente | 128 | - | - | 21 | 36-44 | - | monstro de nível 30 a 41 | L2 nº 4? | - |
| M06 | Machado Nobre | Nikkea Axe | **duas** | Golpe Descendente | 152 | - | - | 26 | 38-50 | - | monstro de nível 34 a 45 | L3 nº 4? | - |
| M07 | Machado do Abismo | Larkan Axe | **duas** | Golpe Descendente | 213 | - | - | 38 | 54-67 | - | monstro de nível 46 a 57 | L2 nº 3 | - |
| M08 | Machado Crescente | Crescent Axe | **duas** | Golpe Descendente | 182 | 84 | - | 45 | 69-89 | - | monstro de nível 54 a 65 | L2 nº 17? | - |
| M09 | Machado do Dragão do Caos | Chaos Dragon Axe | **duas** | Corte | 335 | 132 | - | 85 | 102-130 | - | não cai: máquina do Caos | L2 nº 14 | 45 (nível 70, FOR 110) |

## Maças e martelos

| Código | Nome proposto | Original | Mãos | Golpe | Força | Agilidade | Nível | Mais cedo | Dano no original | Loja no original | Cai de | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C01 | Maça de Ferro | Mace | uma | sem golpe | 41 | - | - | 4 | 7-13 | Hanzo (Lorencia) | monstro de nível 7 a 18 | falta | - |
| C02 | Estrela da Manhã | Morning Star | uma | Golpe Descendente | 59 | - | - | 8 | 13-22 | Hanzo (Lorencia) | monstro de nível 13 a 24 | L2 nº 20 | - |
| C03 | Mangual | Flail | uma | sem golpe | 72 | 53 | - | 17 | 22-32 | - | monstro de nível 22 a 33 | falta | - |
| C04 | Grande Martelo | Great Hammer | **duas** | Golpe Descendente | 191 | - | - | 34 | 45-56 | Alex (Lorencia, versão posterior) | monstro de nível 38 a 49 | L3 nº 14? | - |
| C05 | Estrela de Cristal | Crystal Morning Star | **duas** | Golpe Descendente | 277 | - | - | 51 | 78-107 | - | monstro de nível 66 a 77 | falta | - |

## Lanças e armas de haste

| Código | Nome proposto | Original | Mãos | Golpe | Força | Agilidade | Nível | Mais cedo | Dano no original | Loja no original | Cai de | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| H01 | Acha Dupla | Double Poleaxe | **duas** | sem golpe | 47 | 39 | - | 9 | 19-31 | Alex (Lorencia, versão posterior) | monstro de nível 13 a 24 | falta | - |
| H02 | Lança do Dragão | Dragon Lance | **duas** | sem golpe | 51 | 42 | - | 10 | 21-33 | - | monstro de nível 15 a 26 | falta | 27 (nível 300, FOR 620) |
| H03 | Alabarda | Halberd | **duas** | sem golpe | 59 | 48 | - | 13 | 25-35 | - | monstro de nível 19 a 30 | falta | - |
| H04 | Lança | Spear | **duas** | sem golpe | 68 | 54 | - | 16 | 30-41 | Alex (Lorencia, versão posterior) | monstro de nível 23 a 34 | falta | 26 (nível 150, FOR 300) |
| H05 | Tridente Gigante | Giant Trident | **duas** | sem golpe | 98 | 46 | - | 21 | 35-43 | Alex (Lorencia, versão posterior) | monstro de nível 29 a 40 | falta | - |
| H06 | Bardiche | Berdysh | **duas** | Ciclone | 108 | 75 | - | 28 | 42-54 | Alex (Lorencia, versão posterior) | monstro de nível 37 a 48 | falta | - |
| H07 | Lança Leve | Light Spear | **duas** | Ciclone | 95 | 108 | - | 32 | 50-63 | Alex (Lorencia, versão posterior) | monstro de nível 42 a 53 | L2 nº 15 | 25 (nível 50, FOR 150) |
| H08 | Lança da Serpente | Serpent Spear | **duas** | Estocada | 144 | 61 | - | 33 | 58-80 | Alex (Lorencia, versão posterior) | monstro de nível 46 a 57 | L3 nº 9? | - |
| H09 | Grande Foice | Great Scythe | **duas** | Ciclone | 165 | 101 | - | 45 | 71-92 | Zienna (Devias) | monstro de nível 54 a 65 | L2 nº 16, L3 nº 13? | - |
| H10 | Podão Infernal | Bill of Balrog | **duas** | Ciclone | 171 | 114 | - | 49 | 76-102 | Zienna (Devias) | monstro de nível 63 a 74 | L2 nº 13 | - |

## Posteriores (Parte 5)

| Código | Nome proposto | Original | Mãos | Golpe | Força | Agilidade | Nível | Mais cedo | Dano no original | Loja no original | Cai de | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| X01 | Espada Divina do Arcanjo | Divine Sword of Archangel | uma | Ciclone | 381 | 149 | - | 98 | 220-230 | - | não cai: arma do Arcanjo, do Castelo de Sangue (de memória) | L2 nº 5?, L2 nº 19 | - |
| X02 | Lança Dracônica | Dragon Spear | **duas** | Ciclone | 489 | 185 | - | 127 | 112-140 | - | monstro de nível 92 a 103 | L2 nº 9 | - |
| X03 | Quebra-Trevas | Dark Breaker | **duas** | Corte | 581 | 176 | - | 143 | 128-153 | - | monstro de nível 104 a 115 | L2 nº 10, L3 nº 1? | - |
| X04 | Alvorada | Daybreak | **duas** | Ciclone | 682 | 123 | - | 153 | 182-218 | - | monstro de nível 115 a 126 | L2 nº 12? | - |
| X05 | Quebra-Espadas | Sword Breaker | uma | Ciclone | 231 | 722 | **380** | 380 | 91-99 | - | monstro de nível 133 a 144 | L2 nº 7 | - |
| X06 | Flamberga | Flamberge | uma | Ciclone | 813 | 237 | **380** | 380 | 115-126 | - | monstro de nível 137 a 148 | L2 nº 6 | - |
| X07 | Lâmina do Cavaleiro | Knight Blade | uma | Ciclone | 507 | 179 | - | 129 | 107-115 | - | monstro de nível 140 a 151 | L3 nº 5? | - |
| X08 | Lâmina de Osso | Bone Blade | uma | Ciclone | 461 | 174 | **380** | 380 | 122-135 | - | monstro de nível 147 a 158 | L2 nº 8 | - |
| X09 | Haste Real Ancestral | Beuroba | **duas** | Ciclone | 690 | 130 | - | 156 | 190-226 | - | não cai: origem não pesquisada | L2 nº 11 | - |

## Todas, da que se alcança mais cedo à mais tarde

| Mais cedo | Código | Nome proposto | Família | Mãos | Força | Agilidade | Nível |
|---|---|---|---|---|---|---|---|
| 1 | M01 | Machadinha | Machados | uma | 21 | - | - |
| 1 | E01 | Espada Curta | Espadas | uma | 25 | - | - |
| 1 | M02 | Machado de Mão | Machados | uma | 28 | - | - |
| 3 | E02 | Punhal de Ferro | Espadas | uma | 27 | 27 | - |
| 4 | C01 | Maça de Ferro | Maças | uma | 41 | - | - |
| 4 | E03 | Florete de Duelo | Espadas | uma | 33 | 30 | - |
| 7 | E04 | Espada do Assassino | Espadas | uma | 41 | 34 | - |
| 7 | M03 | Machado de Duas Lâminas | Machados | uma | 57 | - | - |
| 8 | C02 | Estrela da Manhã | Maças | uma | 59 | - | - |
| 9 | H01 | Acha Dupla | Lanças | duas | 47 | 39 | - |
| 10 | H02 | Lança do Dragão | Lanças | duas | 51 | 42 | - |
| 11 | E05 | Catana Temperada | Espadas | uma | 58 | 39 | - |
| 11 | M04 | Tomahawk | Machados | uma | 74 | - | - |
| 13 | H03 | Alabarda | Lanças | duas | 59 | 48 | - |
| 13 | E06 | Gládio | Espadas | uma | 86 | - | - |
| 16 | H04 | Lança | Lanças | duas | 68 | 54 | - |
| 17 | C03 | Mangual | Maças | uma | 72 | 53 | - |
| 17 | E07 | Cutelo de Guerra | Espadas | uma | 106 | - | - |
| 19 | E09 | Espada da Salamandra | Espadas | duas | 118 | - | - |
| 21 | H05 | Tridente Gigante | Lanças | duas | 98 | 46 | - |
| 21 | M05 | Machado de Batalha | Machados | duas | 128 | - | - |
| 23 | E08 | Espada da Serpente | Espadas | uma | 137 | - | - |
| 26 | M06 | Machado Nobre | Machados | duas | 152 | - | - |
| 28 | E10 | Lâmina Larga | Espadas | uma | 106 | 74 | - |
| 28 | H06 | Bardiche | Lanças | duas | 108 | 75 | - |
| 31 | E12 | Espada Lendária | Espadas | duas | 178 | - | - |
| 32 | H07 | Lança Leve | Lanças | duas | 95 | 108 | - |
| 33 | E11 | Sabre Pálido | Espadas | duas | 116 | 92 | - |
| 33 | H08 | Lança da Serpente | Lanças | duas | 144 | 61 | - |
| 34 | C04 | Grande Martelo | Maças | duas | 191 | - | - |
| 38 | M07 | Machado do Abismo | Machados | duas | 213 | - | - |
| 40 | E13 | Lâmina Dupla | Espadas | uma | 120 | 120 | - |
| 43 | E14 | Espada Gigante | Espadas | duas | 238 | - | - |
| 45 | H09 | Grande Foice | Lanças | duas | 165 | 101 | - |
| 45 | M08 | Machado Crescente | Machados | duas | 182 | 84 | - |
| 47 | E15 | Espada Solar | Espadas | duas | 255 | - | - |
| 49 | E16 | Espada do Relâmpago | Espadas | uma | 179 | 108 | - |
| 49 | H10 | Podão Infernal | Lanças | duas | 171 | 114 | - |
| 51 | C05 | Estrela de Cristal | Maças | duas | 277 | - | - |
| 85 | M09 | Machado do Dragão do Caos | Machados | duas | 335 | 132 | - |
| 86 | E17 | Espada de Cristal | Espadas | duas | 300 | 171 | - |
| 98 | X01 | Espada Divina do Arcanjo | Posteriores | uma | 381 | 149 | - |
| 108 | E18 | Espada da Destruição | Espadas | uma | 413 | 167 | - |
| 127 | X02 | Lança Dracônica | Posteriores | duas | 489 | 185 | - |
| 129 | X07 | Lâmina do Cavaleiro | Posteriores | uma | 507 | 179 | - |
| 143 | X03 | Quebra-Trevas | Posteriores | duas | 581 | 176 | - |
| 153 | X04 | Alvorada | Posteriores | duas | 682 | 123 | - |
| 156 | X09 | Haste Real Ancestral | Posteriores | duas | 690 | 130 | - |
| 380 | X05 | Quebra-Espadas | Posteriores | uma | 231 | 722 | 380 |
| 380 | X06 | Flamberga | Posteriores | uma | 813 | 237 | 380 |
| 380 | X08 | Lâmina de Osso | Posteriores | uma | 461 | 174 | 380 |

## Onde cada arma aparece no original

- **Lojas:** 31 das 51 são vendidas em loja. 21 delas desde a primeira versão do jogo: o Hanzo, em Lorencia, vende 13 (as mais fracas, até a Lâmina Larga) e a Zienna, em Devias, vende 8 (até a Espada Gigante e a Espada Solar). As outras 10 entraram em lojas de versões posteriores (as lanças do Alex e duas de cidades que o nosso jogo não tem).
- **Só de monstro, evento ou máquina:** as outras 20, entre elas todas as mais fortes.
- **Monstros:** cada monstro solta armas do nível dele até 11 abaixo. Pela conta do especialista, 30 das 48 que caem têm hoje um monstro de campo que as solte (o mais forte é a Rainha do Gelo, nível 52, e não há monstro de campo do nível 37 ao 41); contando os eventos e as invasões, 43. As outras esperam os mapas que ainda não existem.
- **Correção:** eu tinha dito que, no original, a arma forte só vem de monstro forte. Não é bem assim: a loja de Devias vende até a Espada Gigante. O que segura a arma de loja é o preço em Zen e os pontos; só as do topo vêm apenas de monstro, evento ou máquina.

## Dois desenhos para a mesma arma

- **H09**: L2 nº 16 e L3 nº 13?.
- **X01**: L2 nº 5? e L2 nº 19.
- **X03**: L2 nº 10 e L3 nº 1?.

Em cada caso fica um só, ou o segundo vira outra arma (o que aumenta a contagem acima de 51).

## Golpe de cada arma (como no original)

| Golpe | Quantas | Armas |
|---|---|---|
| Golpe Descendente | 10 | Espada Solar (E15), Machado de Duas Lâminas (M03), Tomahawk (M04), Machado de Batalha (M05), Machado Nobre (M06), Machado do Abismo (M07), Machado Crescente (M08), Estrela da Manhã (C02), Grande Martelo (C04), Estrela de Cristal (C05) |
| Estocada | 5 | Catana Temperada (E05), Gládio (E06), Espada da Salamandra (E09), Espada Lendária (E12), Lança da Serpente (H08) |
| Golpe Ascendente | 3 | Espada do Assassino (E04), Cutelo de Guerra (E07), Espada da Serpente (E08) |
| Ciclone | 17 | Lâmina Larga (E10), Sabre Pálido (E11), Lâmina Dupla (E13), Espada do Relâmpago (E16), Espada da Destruição (E18), Bardiche (H06), Lança Leve (H07), Grande Foice (H09), Podão Infernal (H10), Espada Divina do Arcanjo (X01), Lança Dracônica (X02), Alvorada (X04), Quebra-Espadas (X05), Flamberga (X06), Lâmina do Cavaleiro (X07), Lâmina de Osso (X08), Haste Real Ancestral (X09) |
| Corte | 4 | Espada Gigante (E14), Espada de Cristal (E17), Machado do Dragão do Caos (M09), Quebra-Trevas (X03) |
| Sem golpe | 12 | Espada Curta (E01), Punhal de Ferro (E02), Florete de Duelo (E03), Machadinha (M01), Machado de Mão (M02), Maça de Ferro (C01), Mangual (C03), Acha Dupla (H01), Lança do Dragão (H02), Alabarda (H03), Lança (H04), Tridente Gigante (H05) |

No original o golpe acompanha o tipo e o peso da arma: machados, maças e a Espada Solar dão o Golpe Descendente; as espadas leves dão Estocada ou Golpe Ascendente; as espadas e hastes mais fortes dão o Ciclone; as quatro mais pesadas (Espada Gigante, Espada de Cristal, Quebra-Trevas e o Machado do Dragão do Caos) dão o Corte. As doze sem golpe são as armas de começo e cinco hastes simples.

**O que muda nas armas de hoje:** o Machado do Dragão do Caos passa do Golpe Descendente para o Corte. O Empalar continua no jogo, valendo com qualquer haste na mão, ao lado do golpe próprio da arma (#172). As três lanças de hoje dão o Empalar (#107); no original a Lança Leve dá o Ciclone, e a Lança e a Lança do Dragão não dão golpe nenhum, e o Empalar é um golpe à parte do cavaleiro, do nível 28 (OpenMU; de memória, no original ele pede lança e montaria, e isso não foi conferido). As outras cinco armas de hoje já estão com o golpe do original.

## O que falta desenhar

E01 (Espada Curta), E02 (Punhal de Ferro), E04 (Espada do Assassino), E05 (Catana Temperada), E07 (Cutelo de Guerra), E11 (Sabre Pálido), E13 (Lâmina Dupla), M01 (Machadinha), M02 (Machado de Mão), M03 (Machado de Duas Lâminas), C01 (Maça de Ferro), C03 (Mangual), C05 (Estrela de Cristal), H01 (Acha Dupla), H02 (Lança do Dragão), H03 (Alabarda), H04 (Lança), H05 (Tridente Gigante), H06 (Bardiche).

Do lote 1 ainda dá para refazer em tamanho grande, com `prompts/refazer_lote1.txt`: a nº 1 (serve de E01, Espada Curta), a nº 5 (E05, espada curva) e a nº 7 (E07, cutelo).

## O que muda no jogo se for assim

1. **As nove armas de hoje mudam de exigência.** Hoje cada uma exige um nível e uma Força da curva das decisões #41 e #52. Como no original: 901 (Espada do Assassino) passa de nível 20 e FOR 24 para FOR 41 e AGI 34, sem nível; 902 (Gládio) de nível 120 e FOR 187 para FOR 86; 903 (Lâmina Larga) de nível 220 e FOR 422 para FOR 106 e AGI 74; 904 (Espada Gigante) de nível 380 e FOR 912 para FOR 238; Lança do Dragão de nível 300 e FOR 620 para FOR 51 e AGI 42; Machado do Dragão do Caos de nível 70 e FOR 110 para FOR 335 e AGI 132.
2. **O jogo hoje só sabe exigir um atributo por item.** Para Força e Agilidade juntas é preciso mudar o catálogo, a regra de equipar, a mensagem de rede e a tela do item (servidor e cliente).
3. **Onde cada arma aparece e quanto custa passam a ser o que segura a progressão** (#171, aprovada em 2026-12-07; ainda não está no código). Hoje o jogo usa o nível exigido para escolher o que o monstro solta e para calcular o preço; sem nível exigido, qualquer monstro soltaria qualquer arma do cavaleiro e todas custariam 203 Zen. Por isso cada arma precisa ter o seu nível de item, como no original.
4. **Só o cavaleiro muda.** As outras sete classes clássicas continuam nos quatro degraus da #52 até decisão própria.
5. **Dano:** não está decidido aqui. A coluna "Dano no original" é só referência.

**Não conferido:** a conta contra o jogo original rodando (só contra o código do OpenMU); as animações do herói são de uma mão, sem pegada de duas mãos nem pose de lança.
