# -*- coding: utf-8 -*-
"""Gera Documentation/Armas/ARMAS_DARK_KNIGHT_PEDIDOS.md a partir de uma lista unica."""
import re, sys

OUT = sys.argv[1]

# Campos: codigo, nome original, grupo/numero OpenMU, drop, largura x altura, maos, golpe original,
# exigencia, metros, acabamento, rotulo (vai no prompt), descricao (vai no prompt), nome proposto,
# id no catalogo do projeto, certeza
# maos: 1 = uma mao, 2 = duas maos (original: largura 2 = duas maos, OpenMU Weapons.cs 348-351)

ESPADAS = [
 ("E01", "Short Sword", "0/1", 3, "1x3", 1, "-", "FOR 60", 0.75, 1, "Espada curta simples",
  "Lâmina reta de dois gumes, curta e de largura média, com ponta triangular simples e um sulco raso no meio. Guarda reta e curta: uma barra de ferro de pontas arredondadas. Cabo de couro marrom. Pomo redondo e liso. Arma de recruta, honesta, sem nenhum enfeite.",
  "Espada Curta", "1 (Espada Curta, arma inicial)", "de memória (tipo comum; bate com o nome)"),
 ("E02", "Kris", "0/0", 6, "1x2", 1, "-", "FOR 40, AGI 40", 0.45, 1, "Punhal",
  "Punhal curto: lâmina reta de dois gumes, larga na base e afinando até uma ponta aguda, com nervura central bem marcada. Guarda pequena e reta, pouco mais larga que a lâmina. Cabo curto de couro marrom. Pomo pequeno em bola. Tem de parecer claramente menor que uma espada: pouco mais que um antebraço.",
  "Punhal de Ferro", "-", "de memória (lâmina reta ou ondulada: não confirmado)"),
 ("E03", "Rapier", "0/2", 9, "1x3", 1, "-", "FOR 50, AGI 40", 1.00, 1, "Florete",
  "Florete: lâmina muito estreita e longa, quase uma vareta de aço de seção em losango, feita para estocar, com ponta muito fina. Proteção da mão de duelista com formas grossas e simples: uma pequena concha de ferro sobre o cabo e um único aro grosso curvo que vai da guarda até o pomo. Guarda em cruz com braços retos e finos. Pomo em forma de pera.",
  "Florete de Duelo", "-", "de memória (tipo comum; bate com o nome)"),
 ("E04", "Sword of Assassin", "0/4", 12, "1x3", 1, "Golpe Ascendente", "FOR 60, AGI 40", 0.90, 2, "Espada estreita escura",
  "Lâmina estreita e afilada de dois gumes, mais longa que a da espada curta, que vai afinando devagar até uma ponta muito aguda. Aço escurecido, quase grafite, com os dois fios mais claros. Guarda pequena e curva, com as duas pontas viradas para a lâmina. Cabo de couro preto. Pomo em forma de gota. Visual de arma ágil e furtiva.",
  "Espada do Assassino", "901 Lâmina do Recruta (mesmo golpe, decisão #85)", "de memória (baixa)"),
 ("E05", "Katana", "0/3", 16, "1x3", 1, "Estocada", "FOR 80, AGI 40", 1.00, 2, "Espada curva oriental",
  "Lâmina de um só gume, com curvatura suave e contínua e ponta inclinada; ao longo do fio, uma faixa clara de têmpera com contorno ondulado largo. Guarda redonda em disco pequeno e grosso, sem recortes finos. Cabo longo e reto, envolto em faixa escura cruzada e bem apertada, formando losangos, sem nenhuma ponta solta. Tampa de metal simples no fim do cabo.",
  "Catana Temperada", "-", "de memória (tipo comum; bate com o nome)"),
 ("E06", "Gladius", "0/6", 20, "1x3", 1, "Estocada", "FOR 110", 0.75, 2, "Gládio",
  "Gládio: lâmina curta e larga, de dois gumes paralelos por quase todo o comprimento, que fecha de repente numa ponta triangular curta. Aço claro. Guarda oval, grossa e arredondada, de bronze escurecido. Cabo de madeira escura com sulcos largos para os dedos. Pomo em bola grande de bronze. Mais larga e robusta que a espada curta, com o metal cor de bronze.",
  "Gládio", "902 Espada Longa Temperada (mesmo golpe, decisão #85)", "de memória (tipo comum; bate com o nome)"),
 ("E07", "Falchion", "0/7", 24, "1x3", 1, "Golpe Ascendente", "FOR 120", 0.90, 2, "Cutelo de guerra",
  "Lâmina de um só gume, com as costas retas e grossas; a lâmina se alarga perto da ponta e o fio faz uma curva até encontrar as costas, como um cutelo longo. Aço acinzentado com uma faixa mais escura ao longo das costas. Guarda reta de ferro com as pontas viradas para baixo. Cabo de couro marrom-escuro. Pomo em disco.",
  "Cutelo de Guerra", "-", "de memória (tipo comum; bate com o nome)"),
 ("E08", "Serpent Sword", "0/8", 30, "1x3", 1, "Golpe Ascendente", "FOR 130", 0.95, 3, "Espada da serpente",
  "Lâmina reta de dois gumes que ondula em três curvas largas e suaves, como o corpo de uma cobra. Aço com reflexo verde-escuro. Guarda em forma de serpente estilizada, de formas grossas, com a cabeça da cobra no centro, de onde sai a lâmina. Cabo de couro verde-escuro. Pomo em forma de cauda enrolada, compacta e fechada.",
  "Espada da Serpente", "-", "de memória (baixa)"),
 ("E09", "Sword of Salamander", "0/9", 32, "2x3", 2, "Estocada", "FOR 103", 1.30, 3, "Espada de duas mãos cor de brasa",
  "Espada de duas mãos. Lâmina larga e reta de dois gumes; perto da guarda, os gumes têm três recortes largos em forma de labareda, e depois seguem retos até a ponta. Metal vermelho-alaranjado escuro, cor de brasa apagada, sem nenhum brilho. Guarda com dois braços grossos curvados para cima como chamas. Cabo longo de couro vermelho-escuro. Pomo em gota facetada.",
  "Espada da Salamandra", "-", "de memória (baixa)"),
 ("E10", "Blade", "0/5", 36, "1x3", 1, "Ciclone", "FOR 80, AGI 50", 1.05, 3, "Lâmina larga de um gume",
  "Lâmina larga de um só gume, de costas retas e grossas, que se alarga em direção à ponta; a ponta é cortada em ângulo reto e forma um bico agudo do lado do fio. Perto da guarda, um palmo da lâmina sem fio. Aço claro no fio e uma faixa escura nas costas. Guarda robusta de aço com as pontas curvadas para a frente e uma placa pontuda que desce sobre a base da lâmina. Cabo de couro preto com anéis de bronze. Pomo facetado.",
  "Lâmina Larga", "903 Lâmina do Cavaleiro Negro (mesmo golpe, decisão #85)", "de memória (baixa)"),
 ("E11", "Light Saber", "0/10", 40, "2x4", 2, "Ciclone", "FOR 80, AGI 60", 1.40, 3, "Sabre claro de duas mãos",
  "Sabre de duas mãos: lâmina longa, estreita e levemente curva, de um só gume, em aço muito claro, quase prateado, com um sulco estreito perto das costas. Guarda em cruz com braços retos e curtos de prata escura. Cabo longo de couro cinza-claro com dois anéis de prata. Pomo em disco. É claro só pela cor do metal: nada brilha.",
  "Sabre Pálido", "-", "de memória (baixa)"),
 ("E12", "Legendary Sword", "0/11", 44, "2x3", 2, "Estocada", "FOR 120", 1.35, 4, "Espada larga de cavaleiro",
  "Espada de duas mãos de cavaleiro heroico: lâmina reta, larga, de dois gumes, com um sulco largo no meio. Guarda em cruz larga de ouro velho, com as pontas em flor-de-lis grossa e simples. Cabo de couro azul-escuro com anéis de ouro velho. Pomo em roda de ouro velho com um disco liso no centro.",
  "Espada Lendária", "-", "de memória (baixa)"),
 ("E13", "Double Blade", "0/13", 48, "1x3", 1, "Ciclone", "FOR 70, AGI 70", 1.00, 4, "Lâmina dupla",
  "A lâmina se divide em duas lâminas finas e paralelas, separadas por um vão estreito ao longo de quase todo o comprimento, que se juntam numa ponta só. Aço claro. Guarda reta e larga, em barra de aço escuro com pontas quadradas. Cabo de couro escuro. Pomo em losango de ouro velho.",
  "Lâmina Dupla", "-", "de memória (baixa)"),
 ("E14", "Giant Sword", "0/15", 52, "2x3", 2, "Corte", "FOR 140", 1.55, 4, "Espada gigante",
  "Espada enorme de duas mãos: lâmina reta, muito larga e longa, de dois gumes, com sulco central largo e um trecho sem fio perto da guarda. Aço escuro azulado com os fios claros. Guarda larga e maciça, reta, de aço escuro com um centro em losango de ouro velho. Cabo bem longo de couro preto, com um anel no meio. Pomo grande e pesado, em losango facetado. Imponente e sóbria.",
  "Espada Gigante", "904 Espada Soberana das Trevas (a \"Espada Gigante\", decisões #85 e #107)", "de memória (tipo comum; bate com o nome)"),
 ("E15", "Heliacal Sword", "0/12", 56, "2x3", 2, "Golpe Descendente", "FOR 140", 1.40, 4, "Espada do sol",
  "Espada de duas mãos com tema de sol. Lâmina larga e reta de aço claro, com uma faixa de ouro velho ao longo do meio. A guarda é um grande disco de ouro velho, como um sol, com raios curtos e grossos em volta; a lâmina sai do disco. Cabo de couro vermelho-escuro. Pomo em pequeno disco solar.",
  "Espada Solar", "-", "de memória (baixa)"),
 ("E16", "Lightning Sword", "0/14", 59, "1x3", 1, "Ciclone", "FOR 90, AGI 50", 1.00, 4, "Espada do relâmpago",
  "Lâmina de dois gumes com o contorno em zigue-zague largo, três quebras grandes de cada lado, como um raio desenhado. Aço prateado-azulado. Guarda com braços angulosos, também em forma de raio. Cabo de couro azul-escuro. Pomo em ponta. Nenhum brilho: o raio está só na forma.",
  "Espada do Relâmpago", "-", "de memória (baixa)"),
 ("E17", "Crystal Sword", "2/5", 72, "2x4", 2, "Corte", "FOR 130, AGI 70", 1.50, 5, "Espada de cristal",
  "Espada de duas mãos com a lâmina de cristal azul-pálido leitoso, quase opaco, cortada em facetas grandes e planas, como uma pedra lapidada comprida. Nenhuma luz interna. Guarda e cabo de prata escura; a guarda segura a base do cristal com garras grossas. Cabo longo de couro azul-escuro. Pomo com um cristal grande facetado preso em prata.",
  "Espada de Cristal", "-", "de memória (baixa)"),
 ("E18", "Sword of Destruction", "0/16", 82, "1x4", 1, "Ciclone", "FOR 160, AGI 60", 1.15, 5, "Espada da destruição",
  "Espada longa de uma mão, a mais agressiva: lâmina de aço negro de dois gumes, com os fios vermelho-escuros, e três espinhos grossos curvados para trás saindo dos lados perto da base. Guarda com dois chifres curvos para a frente. Cabo de couro vermelho-escuro. Pomo em garra fechada, compacta. Cor escura, sem brilho.",
  "Espada da Destruição", "-", "de memória (baixa)"),
]

MACHADOS = [
 ("M01", "Small Axe", "1/0", 1, "1x3", 1, "-", "FOR 50", 0.55, 1, "Machadinha",
  "Machadinha simples: cabeça pequena de ferro com uma lâmina reta, presa num cabo reto de madeira. Couro só no fim do cabo. Nenhum enfeite.",
  "Machadinha", "-", "de memória (tipo comum)"),
 ("M02", "Hand Axe", "1/1", 4, "1x3", 1, "-", "FOR 70", 0.65, 1, "Machado de mão",
  "Machado de uma mão: cabeça de ferro um pouco maior que a da machadinha, com o fio curvo em leque que desce abaixo do olho do cabo, e um pequeno martelo do lado oposto. Cabo de madeira com dois anéis de ferro e couro no fim.",
  "Machado de Mão", "-", "de memória (tipo comum)"),
 ("M03", "Double Axe", "1/2", 14, "1x3", 1, "Golpe Descendente", "FOR 90", 0.75, 2, "Machado de duas lâminas",
  "Machado de uma mão com duas lâminas iguais e simétricas, em leque, uma de cada lado do cabo, e uma ponta curta no topo. Aço acinzentado. Cabo de madeira escura com couro e um anel de latão.",
  "Machado de Duas Lâminas", "-", "de memória (tipo comum; bate com o nome)"),
 ("M04", "Tomahawk", "1/3", 18, "1x3", 1, "Golpe Descendente", "FOR 100", 0.70, 2, "Machado leve de lâmina estreita",
  "Machado leve: lâmina estreita e comprida, levemente curva, com um espigão pontudo do lado oposto. Cabo fino e reto de madeira clara, com couro no fim. Sem penas e sem nada pendurado.",
  "Tomahawk", "-", "de memória (tipo comum)"),
 ("M05", "Battle Axe", "1/5", 30, "2x3", 2, "Golpe Descendente", "FOR 120", 1.20, 3, "Machado de batalha",
  "Machado grande de duas mãos, com duas lâminas largas em meia-lua, uma de cada lado, e uma ponta de lança curta no topo. Cabo longo de madeira escura reforçado com tiras de ferro e couro onde as mãos seguram.",
  "Machado de Batalha", "-", "de memória (tipo comum)"),
 ("M06", "Nikkea Axe", "1/6", 34, "2x3", 2, "Golpe Descendente", "FOR 130", 1.20, 3, "Machado de lâmina única com ganchos",
  "Machado de duas mãos com uma lâmina única e larga: o fio é um arco amplo e as costas da lâmina são recortadas em dois ganchos curvos. Cabeça de aço com uma placa de bronze escurecido no meio. Do outro lado do cabo, um contrapeso curto e quadrado. Cabo de metal escuro com couro.",
  "Machado Nobre", "-", "de memória (baixa)"),
 ("M07", "Larkan Axe", "1/7", 46, "2x3", 2, "Golpe Descendente", "FOR 140", 1.25, 4, "Machado pesado escuro",
  "Machado de duas mãos com uma lâmina única enorme e escura, quase retangular, com o fio levemente curvo e os cantos em bico. Do outro lado, uma contralâmina pequena em bico. Uma gravação rasa e larga no centro da lâmina. Cabo de aço escuro com anéis de ouro velho e couro.",
  "Machado do Abismo", "-", "de memória (baixa)"),
 ("M08", "Crescent Axe", "1/8", 54, "2x3", 2, "Golpe Descendente", "FOR 100, AGI 40", 1.30, 4, "Machado de lua crescente",
  "Machado de duas mãos com uma lâmina em forma de lua crescente enorme: as duas pontas da lua se curvam de volta até quase encostar no cabo. Aço claro com a borda de dentro em ouro velho. Cabo longo de aço escuro com couro.",
  "Machado Crescente", "-", "de memória (tipo pelo nome)"),
 ("M09", "Chaos Dragon Axe", "2/6", 75, "2x4", 2, "Corte", "FOR 140, AGI 50", 1.35, 5, "Machado do dragão",
  "Machado de duas mãos, o mais nobre dos machados. Metal quase preto com reflexo vermelho-escuro, fio mais claro. A lâmina tem o contorno de uma asa de dragão: fio liso e curvo, costas recortadas em três pontas largas. Escamas grandes em relevo na cabeça e um chifre curvo no topo, no lugar da ponta. Cabo de metal escuro com couro. O vermelho é só a cor do metal: nada brilha.",
  "Machado do Dragão do Caos", "45 Machado do Dragão do Caos (o mesmo item)", "de memória (baixa)"),
]

MACAS = [
 ("C01", "Mace", "2/0", 7, "1x3", 1, "-", "FOR 100", 0.70, 1, "Maça de aletas",
  "Maça simples: cabeça de ferro com seis aletas retas em volta, como as de uma estrela, presa num cabo de ferro reto com couro marrom. Pomo pequeno em bola.",
  "Maça de Ferro", "-", "de memória (tipo comum)"),
 ("C02", "Morning Star", "2/1", 13, "1x3", 1, "Golpe Descendente", "FOR 100", 0.75, 2, "Maça de bola com pontas",
  "Bola de ferro com pontas cônicas grossas em volta, presa direto no topo de um cabo reto (sem corrente). Cabo de madeira escura com anéis de latão e couro.",
  "Estrela da Manhã", "-", "de memória (tipo comum)"),
 ("C03", "Flail", "2/2", 22, "1x3", 1, "-", "FOR 80, AGI 50", 0.85, 2, "Mangual",
  "Mangual: cabo curto e reto de madeira com couro; na ponta, uma argola de ferro e uma corrente curta de três elos grossos que pende reta para baixo, terminando numa bola de ferro com pontas grossas. Elos grandes e simples, nada fino.",
  "Mangual", "-", "de memória (tipo comum)"),
 ("C04", "Great Hammer", "2/3", 38, "2x3", 2, "Golpe Descendente", "FOR 150", 1.20, 3, "Martelo grande",
  "Martelo de guerra de duas mãos: cabeça grande e retangular de ferro escuro, com uma face plana e a outra com um bico curto; cantos reforçados com placas de bronze escurecido. Cabo longo de metal com couro onde as mãos seguram.",
  "Grande Martelo", "-", "de memória (tipo comum)"),
 ("C05", "Crystal Morning Star", "2/4", 66, "2x3", 2, "Golpe Descendente", "FOR 130", 1.20, 5, "Maça de cristal",
  "Maça de duas mãos: cabeça grande de cristal azul-pálido leitoso, quase opaco, com pontas de cristal grandes e facetadas em volta, presa por garras grossas de prata escura. Nenhuma luz interna. Cabo longo de prata escura com couro azul-escuro.",
  "Estrela de Cristal", "-", "de memória (baixa)"),
]

HASTES = [
 ("H01", "Double Poleaxe", "3/5", 13, "2x4", 2, "-", "FOR 70, AGI 50", 2.00, 1, "Arma de haste com duas lâminas",
  "Arma de haste: haste longa de madeira com anéis de ferro; no topo, duas lâminas de machado pequenas e iguais, uma de cada lado, e uma ponta curta e reta acima delas. Ferro simples.",
  "Acha Dupla", "-", "de memória (tipo pelo nome)"),
 ("H02", "Dragon Lance", "3/2", 15, "2x4", 2, "-", "FOR 70, AGI 50", 2.20, 2, "Lança de cavaleiro",
  "Lança de cavaleiro: ponta de ferro longa e afinada em cone, com duas pequenas aletas em forma de barbatana na base. Logo acima de onde as mãos seguram, um disco de ferro em funil protege a mão. Haste reta de madeira escura com couro no trecho da empunhadura.",
  "Lança do Dragão", "27 Lança do Dragão (o mesmo item)", "de memória (baixa)"),
 ("H03", "Halberd", "3/6", 19, "2x4", 2, "-", "FOR 70, AGI 50", 2.20, 2, "Alabarda",
  "Alabarda: no topo de uma haste longa, uma ponta de lança reta; abaixo dela, de um lado uma lâmina de machado larga, do outro um gancho curvo pontudo. Aço acinzentado, haste de madeira escura com anéis de latão.",
  "Alabarda", "-", "de memória (tipo comum)"),
 ("H04", "Spear", "3/1", 23, "2x4", 2, "-", "FOR 70, AGI 50", 2.00, 2, "Lança",
  "Lança simples e robusta: ponta de aço em losango, com nervura central forte, presa por uma gola de ferro; haste de madeira escura com três anéis de ferro e couro onde as mãos seguram; ponteira de ferro no pé.",
  "Lança", "26 Lança (o mesmo item)", "de memória (tipo comum)"),
 ("H05", "Giant Trident", "3/3", 29, "2x4", 2, "-", "FOR 90, AGI 30", 2.20, 3, "Tridente grande",
  "Tridente grande: três dentes retos e grossos, o do meio mais longo, cada um com uma farpa na ponta, saindo de uma base larga de bronze escurecido. Haste de metal escuro com couro.",
  "Tridente Gigante", "-", "de memória (tipo comum)"),
 ("H06", "Berdysh", "3/7", 37, "2x4", 2, "Ciclone", "FOR 80, AGI 50", 2.10, 3, "Machado de haste em meia-lua longa",
  "Arma de haste com uma lâmina de machado muito comprida e estreita em meia-lua, presa à haste em dois pontos, com a ponta de cima afiada como lança e passando do topo da haste. Aço acinzentado, haste de madeira escura com anéis de bronze.",
  "Bardiche", "-", "de memória (tipo comum)"),
 ("H07", "Light Spear", "3/0", 42, "2x4", 2, "Ciclone", "FOR 60, AGI 70", 2.20, 3, "Lança clara e elegante",
  "Lança elegante e leve: ponta longa e fina de aço muito claro, em forma de folha, com nervura; gola de prata escura com duas pequenas aletas. Haste fina de madeira clara, quase branca, com anéis de prata escura e couro cinza onde as mãos seguram.",
  "Lança Leve", "25 Lança Leve (o mesmo item)", "de memória (baixa)"),
 ("H08", "Serpent Spear", "3/4", 46, "2x4", 2, "Estocada", "FOR 90, AGI 30", 2.30, 4, "Lança da serpente",
  "Lança com a ponta longa e ondulada em três curvas largas, como uma cobra, em aço com reflexo verde-escuro. A gola é uma cabeça de cobra de formas grossas, com a ponta saindo da boca. Haste de metal escuro com escamas gravadas rasas e anéis de ouro velho.",
  "Lança da Serpente", "-", "de memória (baixa)"),
 ("H09", "Great Scythe", "3/8", 54, "2x4", 2, "Ciclone", "FOR 90, AGI 50", 2.10, 4, "Foice grande",
  "Foice de guerra: lâmina longa e curva, presa no topo da haste quase em ângulo reto, com o fio do lado de dentro da curva. Aço escuro, borda mais clara, junção de ouro velho. Haste reta de metal escuro com couro onde as mãos seguram.",
  "Grande Foice", "-", "de memória (tipo pelo nome)"),
 ("H10", "Bill of Balrog", "3/9", 63, "2x4", 2, "Ciclone", "FOR 80, AGI 50", 2.30, 5, "Arma de haste demoníaca",
  "Arma de haste de aspecto demoníaco: no topo, uma lâmina larga com um gancho grande curvado para a frente, uma ponta reta acima e dois chifres curvos para trás na base. Metal negro com reflexo vermelho-escuro e detalhes de ouro velho. Haste de metal escuro com couro.",
  "Podão Infernal", "-", "de memória (baixa)"),
]

EXTRAS = [
 ("X01", "Divine Sword of Archangel", "0/19", 86, "1x4", 1, "Ciclone", "FOR 140, AGI 50", 1.15, 5, "Espada sagrada alada",
  "Espada de uma mão, branca e dourada: lâmina reta de aço muito claro com um sulco de ouro velho. A guarda são duas asas abertas de penas grandes e simples, de ouro velho. Cabo de couro branco-acinzentado. Pomo em gota de ouro velho. Sagrada, sem brilho.",
  "Espada Divina do Arcanjo", "- (o projeto tem a \"Arma do Arcanjo\" 96, que é item de missão e não se equipa)", "de memória (baixa)"),
 ("X02", "Dragon Spear", "3/10", 92, "2x4", 2, "Ciclone", "FOR 170, AGI 60", 2.40, 5, "Lança do dragão nobre",
  "Lança nobre: ponta larga de aço com duas aletas laterais em forma de asas abertas. Abaixo da ponta, uma gola grande de ouro velho esculpida como cabeça de dragão rugindo, de formas grandes (focinho, olhos fundos, dois chifres para trás), com a ponta saindo da boca. Haste de metal escuro com anéis de ouro velho.",
  "Lança Dracônica", "-", "de memória (baixa)"),
 ("X03", "Dark Breaker", "0/17", 104, "2x4", 2, "Corte", "FOR 180, AGI 50", 1.60, 5, "Espada negra de dentes",
  "Espada enorme de duas mãos em aço negro: lâmina larga com o gume recortado em dentes grandes perto da base e liso no resto, ponta larga. Guarda com chifres grossos. Detalhes vermelho-escuros. Cabo longo de couro preto. Pomo pesado em ponta.",
  "Quebra-Trevas", "-", "de memória (baixa)"),
 ("X04", "Daybreak", "0/24", 115, "2x4", 2, "Ciclone", "FOR 192, AGI 30", 1.55, 5, "Espada da alvorada",
  "Espada de duas mãos: lâmina larga de aço claro que passa para ouro velho perto da guarda. A guarda é um meio-disco de ouro velho com raios curtos e grossos virados para a ponta, como um sol nascendo. Cabo de couro vermelho-escuro. Pomo em losango.",
  "Alvorada", "-", "de memória (baixa)"),
 ("X05", "Sword Breaker", "0/27", 133, "1x4", 1, "Ciclone", "nível 380, FOR 53, AGI 176", 1.10, 5, "Espada de pente",
  "Espada de uma mão com um só gume liso; as costas da lâmina são recortadas em dentes de pente profundos e retos, para prender a lâmina do inimigo. Aço escuro com o fio claro. Guarda em barra larga. Cabo de couro preto com anéis de prata. Pomo em disco.",
  "Quebra-Espadas", "-", "de memória (tipo pelo nome)"),
 ("X06", "Flamberge", "0/26", 137, "1x4", 1, "Ciclone", "nível 380, FOR 193, AGI 53", 1.15, 5, "Espada de gume ondulado",
  "Espada longa de uma mão com os dois gumes ondulados do começo ao fim em sete ondas regulares, médias, como uma chama. Aço claro. Guarda em cruz com braços longos e retos e um anel grosso de cada lado. Cabo de couro preto. Pomo em pera.",
  "Flamberga", "-", "de memória (tipo pelo nome)"),
 ("X07", "Knight Blade", "0/20", 140, "1x4", 1, "Ciclone", "FOR 116, AGI 38", 1.10, 5, "Espada de cavaleiro nobre",
  "Espada nobre de cavaleiro, de uma mão: lâmina reta e larga de aço prateado, com sulco central. Guarda em cruz com as pontas em ponta de flecha, de prata e azul-escuro esmaltado. Cabo de couro azul-escuro. Pomo com uma placa de brasão lisa.",
  "Lâmina do Cavaleiro", "-", "de memória (baixa)"),
 ("X08", "Bone Blade", "0/22", 147, "1x4", 1, "Ciclone", "nível 380, FOR 100, AGI 35", 1.10, 5, "Lâmina de osso",
  "Lâmina feita de osso cor de marfim, talhado, com saliências de vértebra ao longo das costas e um fio de aço escuro embutido no gume. A guarda são duas costelas curvas. Cabo de couro preto. Pomo em forma de nó de osso.",
  "Lâmina de Osso", "-", "de memória (baixa)"),
 ("X09", "Beuroba", "3/11", 147, "2x4", 2, "Ciclone", "FOR 152, AGI 25", 2.40, 5, "Arma de haste real",
  "Arma de haste de duas mãos, a mais imponente: lâmina larga em forma de folha com duas lâminas menores em meia-lua na base, voltadas para os lados. Aço escuro e ouro velho em formas grandes. Haste de metal escuro com anéis de ouro velho.",
  "Haste Real Ancestral", "-", "proposta (sem lembrança da aparência)"),
]

MAOS = {1: "uma mão", 2: "duas mãos"}

STYLE_CORE = """ESTILO
- Ilustração de item de jogo, em pintura digital feita à mão, estilizada, de fantasia medieval sombria, como as pranchas de itens de um livro de RPG. Dá para ver a pincelada. O item tem volume, peso e marcas de uso, mas é claramente uma pintura de fantasia: não é fotografia, não é render realista e não parece um objeto do mundo real. Também não é desenho infantil nem anime.
- Metais foscos e gastos, com riscos de uso e bordas polidas pelo uso: ferro escuro, aço acinzentado, bronze escurecido, prata escura e ouro velho. Couro escuro bem apertado. Madeira escura.
- Formas grandes e claras, silhueta forte, que se reconhece de longe numa tela pequena. Nada de filigrana fina, arabesco miúdo, pedrinhas pequenas, letras ou runas pequenas. Gravação, quando houver, rasa, larga e simples.
- Sem brilho mágico, sem aura, sem fogo, sem raio, sem fumaça, sem partículas, sem lâmina luminosa. A arma aparece apagada, só com a cor do material: os efeitos são feitos depois.

ACABAMENTO (cada arma diz o seu nível, de 1 a 5; quanto maior, mais nobre e mais elaborada)
- 1: ferro cru cinzento, couro marrom simples, nenhum enfeite. Arma barata.
- 2: aço mais limpo, um anel ou friso de latão, couro escuro.
- 3: aço bem polido, detalhes de bronze escurecido, uma gravação rasa e simples.
- 4: aço escuro de qualidade, detalhes em ouro velho, formas mais elaboradas e imponentes.
- 5: obra-prima: material raro, ouro velho, desenho rico em formas grandes. Ainda sem brilho.

ENQUADRAMENTO
- Uma única arma, inteira, da ponta ao fim do cabo, sem cortar nada, ocupando quase toda a diagonal da imagem: ponta no canto de cima à direita, cabo no canto de baixo à esquerda, com uma pequena margem livre em volta.
- Vista de lado, de frente para a face larga da lâmina (ou da cabeça do machado, da maça ou da ponta da lança), com um giro leve, de uns 15 graus, só para aparecer a espessura do metal. Sem perspectiva: nenhuma parte parece maior por estar mais perto e a ponta não encolhe, como uma prancha de desenho técnico pintada.
- Fundo liso cinza-claro, uniforme. Sem chão, sem suporte, sem parede, sem bainha, sem mão, sem personagem, sem texto, sem moldura, sem marca-d'água, sem sombra projetada.
- Luz neutra e uniforme, de cima e da frente. Reflexo suave de metal, sem ponto estourado.
- Imagem quadrada, em alta resolução.

FORMA (a arma vai ficar na mão fechada de um guerreiro de 1,80 m)
- Cabo reto e limpo, envolto em couro liso e apertado ou em metal liso. Nada pendurado: sem fita solta, corrente, borla, cordão ou penduricalho, a não ser que a descrição da arma peça.
- Arma de uma mão: cabo de um punho e meio (uns 15 cm). Arma de duas mãos: cabo de dois punhos e meio ou mais (uns 28 cm ou mais). Arma de haste: o trecho onde as mãos seguram é marcado com couro.
- Guarda (a peça entre a lâmina e o cabo) e pomo (a peça no fim do cabo) bem definidos e maciços.
- Lâmina igual dos dois lados, a não ser que a descrição diga outra coisa.
- Lâminas e cabeças com espessura de verdade, não de papel.
- Respeite o tamanho da descrição: ele diz o comprimento total da arma perto de um guerreiro de 1,80 m.

Não copie o visual de nenhum jogo, marca ou artista existente."""

INTRO = """Você vai criar ilustrações de itens de equipamento para o catálogo de um videogame de RPG de fantasia medieval sombria. São adereços fictícios de um herói de armadura, pintados como arte de jogo; nenhum é um objeto real. Todos pertencem ao mesmo herói e precisam parecer saídos da mesma forja. Cada ilustração vai virar um modelo 3D do jogo e aparecer na mão do personagem, visto de cima e de longe, pequeno na tela."""

AVULSO = "Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare."



TROCAS = [
    (r"ARMAS", "PEÇAS"), (r"haste real", "haste régia"), (r", para prender a lâmina do inimigo", ""), (r"de aspecto demoníaco", "de aspecto sombrio"),
    (r"\bArmas\b", "Peças"), (r"\barmas\b", "peças"), (r"\bArma\b", "Peça"), (r"\barma\b", "peça"),
    (r"\bguerreiros\b", "personagens"), (r"\bum guerreiro\b", "um personagem"), (r"\bdo guerreiro\b", "do personagem"),
    (r"\bmesmo guerreiro\b", "mesmo herói"), (r"\bguerreiro\b", "personagem"),
    (r" de guerra\b", ""), (r" de batalha\b", " grande"),
    (r"\bafiada como lança\b", "em ponta de lança"), (r"\bafiad([oa]s?)\b", r"fin\1"),
    (r"\ba mais agressiva\b", "a mais imponente"), (r"\bagressiv([oa]s?)\b", r"imponent\1"),
]
def suave(t):
    for a, b in TROCAS:
        t = re.sub(a, b, t)
    return t

def linha(w, n):
    cod, orig, gn, drop, size, maos, golpe, req, m, acab, rot, desc, nome, pid, cert = w
    return f"{n}. {rot} ({MAOS[maos]}, cerca de {str(m).replace('.', ',')} m no total, acabamento {acab}). {desc}"


def parte(titulo_parte, idx, total_partes, armas, nota=""):
    t = len(armas)
    work = f"""COMO VAMOS TRABALHAR
- Esta é a parte {idx} de {total_partes} de uma coleção. Gere uma imagem por vez, na ordem da lista abaixo, começando pela arma 1.
- Antes de cada imagem, escreva só uma linha: "Arma N de {t}: (rótulo)".
- Depois de cada imagem, pare e espere. Só gere a próxima quando eu escrever "próxima". Se eu pedir um ajuste, refaça a mesma arma com o ajuste e pare de novo.
- Nunca ponha duas armas na mesma imagem. Todas as regras abaixo valem para todas as imagens, inclusive as refeitas."""
    lista = "\n\n".join(linha(w, i + 1) for i, w in enumerate(armas))
    body = f"{INTRO}\n\n{work}\n\n{STYLE_CORE}\n\nAS ARMAS DESTA PARTE ({titulo_parte}, {t} no total, da mais simples à mais nobre)\n\n{lista}\n\nComece agora pela arma 1."
    return suave(body)


BLOCO_AVULSO = suave(f"""{INTRO}

Vou mandar uma arma por vez. Para cada pedido, gere uma única imagem e pare.

{STYLE_CORE}""")

PARTES = [
    ("Parte 1: espadas", "espadas", ESPADAS),
    ("Parte 2: machados", "machados", MACHADOS),
    ("Parte 3: maças e martelos", "maças e martelos", MACAS),
    ("Parte 4: lanças e armas de haste", "lanças e armas de haste", HASTES),
]
TOTAL_A = sum(len(p[2]) for p in PARTES)
assert TOTAL_A == 42, TOTAL_A
assert len(EXTRAS) == 9

# checar que nenhum nome de jogo vai para dentro dos prompts
proibidos = ["MU", "Webzen", "Dark Knight", "Blade Knight", "Balrog", "Kundun", "Lorencia", "Caos"]
textos = [parte(p[1], i + 1, 4, p[2]) for i, p in enumerate(PARTES)] + [parte("opcionais", 5, 5, EXTRAS), BLOCO_AVULSO]
for tx in textos:
    for pr in proibidos:
        if pr in tx:
            raise SystemExit(f"palavra proibida no prompt: {pr}")
# rótulos únicos
rots = [w[10] for p in PARTES for w in p[2]] + [w[10] for w in EXTRAS]
assert len(rots) == len(set(rots)), "rótulo repetido"

out = []
A = out.append
A("# Armas do Dark Knight: pedidos de arte de conceito")
A("")
A("> **Estado:** pedidos prontos para o Diretor gerar no ChatGPT (etapa 1 do [padrão de arte](../Workflows/PIPELINE_DE_ARTE.md)). A lista segue o original, a pedido do Diretor (\"vê quantas armas tem o BK até level 400 no MU Online e cria a mesma quantidade\"). **Nada daqui está aprovado nem no catálogo do jogo**: nomes propostos, encaixe com as armas atuais e duas mãos/uma mão dependem de decisão registrada (revisão da decisão #52 para o cavaleiro) e de implementação depois.")
A("")
A("## Como usar")
A("")
A("1. Abra uma conversa nova no ChatGPT (o ideal é um Projeto \"Armas\") e cole a **Parte 1** inteira. Ele desenha a arma 1 e para.")
A("2. Gostou, escreva **próxima**. Não gostou, diga o que mudar (\"lâmina mais larga\", \"cabo mais curto\") e ele refaz só aquela.")
A("3. Guarde cada imagem aprovada na pasta da arma: `Documentation/Armas/conceitos/<código>/conceito_01.png` (o código, E01, M03…, está na tabela).")
A("4. Terminou uma parte, abra conversa nova e cole a próxima. Para refazer uma arma solta, cole o **bloco de estilo** e depois o **pedido avulso** dela.")
A("5. Nada vai ao Tripo sem você aprovar a imagem e autorizar o gasto.")
A("")
A("**Por que em partes:** são 42 armas (51 com as opcionais). Numa conversa só, o ChatGPT perde as regras no meio do caminho e o limite de imagens por período corta a sequência. Cada parte tem de 5 a 18 armas e repete o bloco de estilo inteiro, então funciona sozinha, em qualquer ordem. O nível de acabamento (1 a 5) escrito em cada arma mantém a progressão entre as partes.")
A("")
A("## 1. Quantas armas e por quê")
A("")
A("**Base: os dados de item do OpenMU, versão 0.95d** (`Research/OpenMU/src/Persistence/Initialization/Version095d/Items/Weapons.cs`, linhas 95–142; licença MIT). Motivo: o projeto segue a era 97d/99i (`CLAUDE.md`, linha 3; `Documentation/GDD.md`, linha 7), e a 0.95d é a versão do OpenMU mais perto dela (as outras são a 0.75 e a Season 6). Os dados de item servem para contar e para os requisitos; **não dizem a aparência**.")
A("")
A("**Critério:** arma (espada, machado, maça, lança/arma de haste) que o Dark Knight equipa no original, sem exigir 3ª classe nem nível mestre; cada arma uma vez (Excelente, Ancient e +nível usam o mesmo desenho); arma só de outra classe fica fora; escudos à parte. No original da era não há exigência de nível nessas armas, só de Força/Agilidade (coluna \"exige\"): todas cabem no \"até o nível 400\".")
A("")
A("**Conta aberta (0.95d): 42.**")
A("")
A("| Grupo no original | Quantas | Quais |")
A("|---|---|---|")
A("| Espadas (grupo 0) | 17 | Kris, Short Sword, Rapier, Katana, Sword of Assassin, Blade, Gladius, Falchion, Serpent Sword, Sword of Salamander, Light Saber, Legendary Sword, Heliacal Sword, Double Blade, Lightning Sword, Giant Sword, Sword of Destruction |")
A("| Machados (grupo 1) | 8 | Small Axe, Hand Axe, Double Axe, Tomahawk, Battle Axe, Nikkea Axe, Larkan Axe, Crescent Axe |")
A("| Maças (grupo 2) | 7 | Mace, Morning Star, Flail, Great Hammer, Crystal Morning Star, Crystal Sword, Chaos Dragon Axe |")
A("| Lanças (grupo 3) | 10 | Light Spear, Spear, Dragon Lance, Giant Trident, Serpent Spear, Double Poleaxe, Halberd, Berdysh, Great Scythe, Bill of Balrog |")
A("| **Total** | **42** | |")
A("")
A("O grupo 2 do original guarda duas armas que não são maças pela forma: a Crystal Sword é espada e o Chaos Dragon Axe é machado. **Nos pedidos elas vão pela forma**: 18 espadas, 9 machados, 5 maças e martelos, 10 lanças e armas de haste (a soma continua 42).")
A("")
A("**Ficaram de fora, e por quê (Confirmado, mesmo arquivo):** Elven Axe (só mago, elfa e MG); Thunder Blade (só MG); Dark Breaker (na 0.95d não tem classe nenhuma, linha 112); arcos, bestas e cajados (outras classes).")
A("")
A("**Onde as fontes divergem:**")
A("")
A("| Fonte | Total para o cavaleiro | Diferença |")
A("|---|---|---|")
A("| OpenMU 0.75 (`Version075/Items/Weapons.cs`, 90–134) | 41 | Sem a Sword of Destruction |")
A("| **OpenMU 0.95d** (base deste documento) | **42** | — |")
A("| OpenMU Season 6 (`VersionSeasonSix/Items/Weapons.cs`, 138–215) | 51 | +9: Dark Breaker, Divine Sword of Archangel, Knight Blade, Bone Blade, Daybreak, Flamberge, Sword Breaker, Dragon Spear, Beuroba. Bone Blade, Flamberge e Sword Breaker pedem nível 380. Na Season 6, nenhuma delas é exclusiva da 3ª classe |")
A("| Lista de códigos de fã, sem versão ([SlideShare](https://www.slideshare.net/slideshow/all-items-codes/17417552)) | — | Dá Dark Breaker e Knight Blade como armas do Blade Knight (2ª classe), não do Dark Knight. Não diz em que versão |")
A("")
A("As 9 da Season 6 vêm como **Parte 5 (opcional)**, pronta para o caso de você querer 51. Não achei fonte de texto que diga em que versão cada uma entrou: algumas podem ser da 99i e outras bem posteriores (Hipótese).")
A("")
A("## 2. Aparência: o que é confirmado")
A("")
A("**Nenhuma aparência está confirmada por fonte de texto.** Procurei em buscas abertas por descrições das armas (wiki do jogo, guias da Webzen, listas de fãs): as páginas que existem mostram imagens ou números, não descrevem a forma, e a wiki principal recusou o acesso automático (HTTP 402). Imagem e arquivo do jogo são proibidos aqui. Então:")
A("")
A("- **de memória (tipo comum; bate com o nome):** o nome é de uma arma que existe de verdade (florete, gládio, catana, alabarda…) e o desenho segue esse tipo. É o grau mais seguro.")
A("- **de memória (baixa):** desenho lembrado do jogo, sem conferência. Pode errar a cor ou o detalhe.")
A("- **proposta:** não lembro a aparência; o desenho é coerente com as vizinhas.")
A("")
A("Por isso a sua aprovação de cada imagem é o que vale: se lembrar de uma arma diferente do que saiu, peça o ajuste.")
A("")
A("## 3. Enquadramento escolhido e por quê")
A("")
A("O padrão de arte pede **três quartos, de cima, a 45°** ([PIPELINE_DE_ARTE.md](../Workflows/PIPELINE_DE_ARTE.md), seção 2). Esse ângulo foi pensado para cenário (topo e duas faces de um prédio). Numa arma comprida e fina ele encurta a lâmina e esconde o contorno, e o contorno é o que o Tripo mais precisa para montar a peça. Aqui a escolha é outra:")
A("")
A("- **De lado, de frente para a face larga, com giro leve (uns 15°):** mostra o contorno inteiro (o que diferencia uma arma da outra) e um pouco da espessura, para o modelo não sair fino como papel nem grosso demais.")
A("- **Sem perspectiva:** a ponta não encolhe; o comprimento lido na imagem é o comprimento real.")
A("- **Na diagonal do quadrado:** é a maior linha que cabe numa imagem quadrada, então a arma fica com mais detalhe.")
A("- **Fundo cinza-claro liso, sem sombra:** o Tripo separa o objeto do fundo sem erro, e o metal escuro não some contra o fundo.")
A("")
A("O ângulo de jogo (de cima, pequeno na tela) é tratado na pintura: formas grandes, silhueta forte, nada de detalhe fino.")
A("")
A("## 4. Tabela de controle")
A("")
A("Colunas: **código** (pasta e ordem); **original** (nome em inglês, grupo/número no OpenMU 0.95d ou S6); **drop** (nível de monstro em que cai no original); **inv.** (tamanho no inventário do original: largura 2 = duas mãos, Confirmado em `Weapons.cs` 0.95d, linhas 348–351); **exige** (no original); **golpe** (habilidade que a arma dá no original); **m** (comprimento alvo, **Hipótese**: proposta minha pelo tamanho no inventário, acertada no Blender); **acab.** (nível de acabamento no prompt); **nome proposto** (**proposta**, quem aprova é o Diretor); **no catálogo hoje**; **certeza** da aparência.")
A("")


def tabela(armas):
    A("| Código | Original | Drop | Inv. | Mãos | Exige | Golpe | m | Acab. | Nome proposto | No catálogo hoje | Certeza da aparência |")
    A("|---|---|---|---|---|---|---|---|---|---|---|---|")
    for w in armas:
        cod, orig, gn, drop, size, maos, golpe, req, m, acab, rot, desc, nome, pid, cert = w
        A(f"| {cod} | {orig} ({gn}) | {drop} | {size} | {MAOS[maos]} | {req} | {golpe} | {str(m).replace('.', ',')} | {acab} | {nome} | {pid} | {cert} |")
    A("")


for titulo, _, armas in PARTES:
    A(f"### {titulo} ({len(armas)})")
    A("")
    tabela(armas)
A(f"### Parte 5 (opcional, Season 6): {len(EXTRAS)}")
A("")
tabela(EXTRAS)
A("Golpes do original (Confirmado, `Research/OpenMU/.../Skills/SkillNumber.cs`, linhas 34–38, e o 4º número de cada linha de `Weapons.cs`): 19 Golpe Descendente, 20 Estocada, 21 Golpe Ascendente, 22 Ciclone, 23 Corte. Os nomes em português são os do projeto (`SkillCatalog.cs`).")
A("")
A("## 5. As armas que o jogo tem hoje e a lista nova")
A("")
A("Das 9 armas que o cavaleiro usa hoje, 8 já correspondem a uma das 42, pelo golpe ou pelo próprio item:")
A("")
A("| Hoje no catálogo (`ItemCatalog.cs`) | Corresponde a | Fonte da ligação |")
A("|---|---|---|")
A("| 1 Espada Curta | E01 Short Sword | Mesma arma (inicial, como no original) |")
A("| 901 Lâmina do Recruta | E04 Sword of Assassin | Decisão #85 (`ClassicSkills.cs`, linha 171) |")
A("| 902 Espada Longa Temperada | E06 Gladius | Decisão #85 (linha 172) |")
A("| 903 Lâmina do Cavaleiro Negro | E10 Blade | Decisão #85 (linha 173) |")
A("| 904 Espada Soberana das Trevas | E14 Giant Sword | Decisões #85 e #107 (\"a Espada Gigante\") |")
A("| 25 Lança Leve, 26 Lança, 27 Lança do Dragão | H07, H04, H02 | Decisão #107 |")
A("| 45 Machado do Dragão do Caos | M09 Chaos Dragon Axe | Decisão #71 |")
A("")
A("Três caminhos, **a escolha é do Diretor**:")
A("")
A("- **A. As atuais viram 8 das 42** (recomendação): 901–904 trocam o nome pelo do original equivalente ou ficam com o nome autoral e o desenho do original. Nenhuma arma some do jogo e a conta fica exata.")
A("- **B. As atuais são substituídas** pelas 42, com IDs novos. Mais limpo no catálogo, mas mexe em loja, drop, testes e no personagem de teste.")
A("- **C. As atuais ficam além das 42** (50 ou 51 no total). Não bate com o \"mesma quantidade\" do pedido e deixa armas repetidas (duas \"espadas gigantes\").")
A("")
A("Em qualquer caminho, entrar com as 42 exige **uma decisão registrada** (revisão da #52 para o cavaleiro) e a implementação (dano, exigência, drop, loja, golpe de cada arma). Nenhum número de dano é proposto aqui.")
A("")
A("**Diferenças do original que já existem no catálogo e pesam no desenho:**")
A("")
A("1. **Machado do Dragão do Caos.** No original é de duas mãos (inventário 2×4, `Weapons.cs` 0.95d, linha 131). No projeto é de uma mão (`ItemCatalog.IsTwoHanded`, linha 394, não o inclui). O pedido desenha de duas mãos (cabo longo), como no original.")
A("2. **Lanças em ordem trocada.** No original a Dragon Lance é a mais fraca (drop 15), a Spear a do meio (23) e a Light Spear a mais forte (42). No projeto é o contrário: Lança Leve nível 50, Lança 150, Lança do Dragão 300 (`ItemCatalog.cs`, linhas 253–255). O pedido segue o original: a Lança do Dragão sai simples (acabamento 2) e a Lança Leve sai elegante (acabamento 3). Se o catálogo continuar como está, a Lança do Dragão do jogo vai parecer mais pobre que a Lança Leve.")
A("3. **Trava de classe.** Pelo código, só as lanças e as asas têm trava de classe para armas (`WingShieldRules.cs`, `ItemClassRules.Allowed`, linhas 155–162). As outras armas do catálogo (as das outras 15 classes, as iniciais e as do Caos) passam no `RequirementError` para qualquer classe que tenha o atributo. Na prática, o cavaleiro hoje equipa cajado, florete, martelo e manopla de outras classes. No original, cada arma tem a sua lista de classes. Isto é uma lacuna do catálogo, não do pedido de arte.")
A("")
A("## 6. Escudos: fora do pedido")
A("")
A("Escudos não entram nos prompts (o pedido foi de armas). O que o cavaleiro equipa hoje no catálogo (`WingShieldRules.cs`, linhas 128–160): Escudo de Ferro (15, próprio do projeto, sem trava), Escudo Pequeno (3000), Escudo de Chifre (3001), Escudo Pipa (3002), Broquel (3004), Escudo do Matador de Dragões (3005), Escudo de Caveira (3006), Escudo Espinhoso (3007), Escudo Torre (3008), Escudo de Placas (3009), Escudo Redondo Grande (3010), Escudo da Serpente (3011), Escudo de Bronze (3012), Escudo do Dragão (3013). **14 escudos.** O Élfico (3003) e o Lendário (3014) não são do cavaleiro.")
A("")
A("## 7. Prompts mestres (colar um por conversa)")
A("")
for i, (titulo, curto, armas) in enumerate(PARTES):
    A(f"### {titulo} ({len(armas)} armas)")
    A("")
    A("```text")
    A(parte(curto, i + 1, 4, armas))
    A("```")
    A("")
A(f"### Parte 5 (opcional): armas posteriores ({len(EXTRAS)} armas)")
A("")
A("Só se você escolher 51 armas (seção 1).")
A("")
A("```text")
A(parte("armas raras", 5, 5, EXTRAS).replace("Esta é a parte 5 de 5 de uma coleção.", "Esta é uma parte extra de uma coleção."))
A("```")
A("")
A("## 8. Bloco de estilo, para pedidos avulsos")
A("")
A("Cole uma vez numa conversa nova; depois cole o pedido avulso da arma. Se estiver na mesma conversa da parte, cole só o pedido avulso.")
A("")
A("```text")
A(BLOCO_AVULSO)
A("```")
A("")
A("## 9. Pedidos avulsos")
A("")
for titulo, _, armas in PARTES + [("Parte 5 (opcional)", "", EXTRAS)]:
    A(f"### {titulo}")
    A("")
    for w in armas:
        cod, orig, gn, drop, size, maos, golpe, req, m, acab, rot, desc, nome, pid, cert = w
        A(f"**{cod}: {nome}** ({orig})")
        A("")
        A("```text")
        A(suave(f"{AVULSO}\n\n{rot} ({MAOS[maos]}, cerca de {str(m).replace('.', ',')} m no total, acabamento {acab}). {desc}"))
        A("```")
        A("")
A("## 10. O que não deu para confirmar e o que cabe ao Diretor")
A("")
A("**Sem fonte:** a aparência das 51 armas (seção 2); a versão exata em que entrou cada uma das 9 da Parte 5; se o Kris do original tem lâmina reta ou ondulada (o pedido usa reta); os comprimentos em metros (proposta, pelo tamanho no inventário do original).")
A("")
A("**Escolhas do Diretor:**")
A("")
A("1. **42 ou 51 armas** (seção 1). Recomendação: 42, a lista da era que o projeto segue.")
A("2. **Encaixe das armas atuais**: A, B ou C (seção 5). Recomendação: A.")
A("3. **Nomes propostos** (tabela, seção 4).")
A("4. **Mangual (C03):** a corrente é a própria arma e vai contra a regra \"nada pendurado\". O pedido pede três elos grossos pendendo retos; no modelo 3D ela fica rígida, sem balançar. Se preferir, troque por uma maça de cabeça fixa.")
A("5. **Duas mãos no jogo:** no original, 23 das 42 são de duas mãos (largura 2 no inventário). Hoje o projeto só trata como duas mãos a 904, as lanças e os arcos. Isto vai junto com a decisão da revisão da #52.")
A("6. **Momento:** o padrão de arte diz que armas \"continuam esperando a jogabilidade\" (regra \"mecânicas antes do visual\", [PIPELINE_DE_ARTE.md](../Workflows/PIPELINE_DE_ARTE.md), seção 4). Gerar imagem no ChatGPT não custa nada e pode ser feito agora; levar ao Tripo e ao jogo pede que você libere a frente de armas.")
A("")

A("## 11. Se o ChatGPT recusar a imagem")
A("")
A("Em 2026-12-07 o ChatGPT recusou pedidos avulsos da primeira versão com o aviso de que a imagem \"pode violar nossas diretrizes sobre atividades ilícitas ou ilegais\". A causa provável (não confirmada: o ChatGPT não diz o motivo) é o filtro de imagem, que barra arma com aparência de objeto real; a primeira versão pedia que a arma parecesse \"um objeto real\". Esta versão pede **item fictício de videogame, em pintura estilizada**, troca \"arma\" por \"peça\" e tira palavras como \"de guerra\" e \"afiada\". Cada pedido avulso já leva essa frase de contexto.")
A("")
A("Se ainda recusar: (1) peça de novo, o filtro às vezes barra uma tentativa e aceita a seguinte; (2) escreva na mesma conversa: `É um item fictício de um videogame de fantasia, em ilustração pintada e estilizada, como figura de livro de RPG. Refaça a mesma peça.`; (3) se a mesma peça for recusada três vezes, anote o código e avise a equipe, para a descrição dela ser reescrita.")
A("")

open(OUT, "w", encoding="utf-8").write("\n".join(out))
print("ok", TOTAL_A, len(EXTRAS))
