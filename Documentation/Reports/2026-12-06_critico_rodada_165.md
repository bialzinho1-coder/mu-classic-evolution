# Parecer do crítico — rodada #165 de Lorencia (2026-12-06)

> Feito pelo agente `project-critic`. Não corrigi nada: conferi, medi e fotografei. Nenhum arquivo do projeto foi alterado além deste relatório. Nenhum processo foi fechado, nada foi compilado, nenhum crédito foi gasto, nada foi baixado.
> Minhas fotos: `C:\tmp\lorencia_tripo\critico165\` (58 imagens). Meus programas de medição (só leitura) ficaram fora do projeto, na pasta temporária da sessão.

## VEREDITO GERAL

**REPROVADO — não mostrar ao Diretor como está.**

Um defeito grave (o Treinador enterrado na mureta do bar) e um conjunto de defeitos médios que batem direto nas palavras do Diretor: o arranjo de baús que ele pediu só existe espremido num canto da ferraria, a "casa do baú" continua com um baú pequeno sozinho num pátio vazio, o baú não se parece com a imagem que ele aprovou, e o herói some atrás das construções novas em 68 tiles de rua. A base técnica (um arquivo por lugar, arranjos montados a partir de objetos soltos, orçamento de desempenho) está boa e não deve ser refeita. Com as correções 1 a 5 abaixo, nenhuma delas com crédito, a rodada passa a "aprovado com ressalvas".

## O QUE CONFERI

| O quê | Como | Resultado |
|---|---|---|
| Peças novas | `conferir_prop.py` | 0 peça fora. Alvenaria: bar 6.088 triângulos, casa sul 3.626, casa norte 5.699. Baú aberto e fechado 3.002 cada, com a mesma textura (arquivo idêntico). Moedas 1.486, espada 1.500. |
| Colisão | `sonda_colisao_lorencia.gd` | "0 ponto fora do esperado" — **mas a sonda não tem nenhum ponto no bar, nas casas do baú nem na praça** (ver defeito M-8). |
| Andar como jogador | `medir_jogo_lorencia.gd` com `anda:` (clique), jogo real offline, `--lorencia-nova` | 6 de 6 certos: entra no bar pelo sul e pelo norte, não passa para trás do balcão, entra nas duas casas do baú, passa entre as bancas. |
| Objeto com altura fora de tile bloqueado (DEC-156, limite 0,10 m) | leitura minha dos `.glb` e dos `lugares/*.json` contra `bloqueio.json` | Fora do limite: placa do bar 0,92 m; tochas de parede 0,14 a 0,23 m; pés da banca 0,13 m; cavaletes e carroça da ferraria 0,31 a 0,33 m (estes já aceitos na #164). Todo o resto: 0. |
| NPC escondido | 15 raios da câmera do jogo até o corpo de cada NPC | Lumen, os dois guardiões, Marlon, Guarda do Caos, Hanzo e Pasi: 0 de 15 tapados. **Treinador: 9 de 15 tapados.** |
| Herói escondido | mapa de todos os tiles livres em volta das três construções, 3 alturas do corpo | **68 tiles onde o herói some inteiro**, mais 25 onde some em parte. |
| Parede dobrada | área de parede das casas encostada ou dentro dos tiles da muralha | Não aparece na câmera do jogo. Existe por trás: 27,8 m² (sul) e 70,2 m² (norte) de parede que ninguém vê. |
| Orçamento | ferramenta de foto e jogo real | Desenhos 157 a 213 por quadro (teto 220 a 258): dentro. Vídeo 327 a 329 MB (teto 409 a 425): dentro. No jogo, com o jogo do Diretor aberto: 42 a 51 quadros por segundo, 304 a 352 desenhos, vídeo 1.142 MB (era 1.100 na #159). |
| Reuso de objetos | contagem nos `lugares/*.json` | Confirmado: baú aberto (ferraria, casa sul), baú fechado (ferraria, casa norte), moedas e espada (ferraria, casa sul), barril (bar ×3, sul, norte), caixotes (sul, norte), móveis do kit em bar, praça e casas. Dos 31 móveis do kit só o `banquinho` não é usado. |
| Arte de terceiros | `Documentation/TERCEIROS.md`, `Research/CC0/`, `Kit/texturas/kit.json` | Só duas texturas de terceiros entraram no jogo (madeira Poly Haven, ferro ambientCG, ambas CC0), registradas. Nada extraído do jogo original. 8 conjuntos baixados ficaram na quarentena, sem uso. |
| Documentos | linha #165 de `DECISIONS.md`, `Decisions/INDEX.md`, `conceitos/LEIA-ME.md`, `Props/LICENCAS.md`, `CLAUDE.md` | A linha #165 é honesta sobre as fraquezas. Três divergências (ver M-9 e L-7). |
| Fotos da equipe | `C:\tmp\lorencia_tripo\fotos165\` comparadas com as minhas | Duas enganam (ver "Só parece bom na foto da equipe"). |

## DEFEITOS GRAVES

### G-1. O Treinador está enterrado na mureta do bar

- **Onde:** tile (128,120). A `mureta_sul` do bar (`lugares/bar.json`, de (120,120) a (129,120), 1,1 m de altura) passa por cima do NPC.
- **Prova:** `jogo_nova_treinador.jpg` (jogo real: o NPC aparece da cintura para cima saindo da pedra) e `piloto_npc_treinador.jpg`. Raios: 9 de 15 pontos do corpo tapados.
- **Causa:** o tile (128,120) é bloqueado na planta do original (volume E2). O NPC do projeto está no lugar errado, não a mureta. A equipe sabe e deixou como decisão pendente (mudar para (122,110) no servidor, com o jogo do Diretor fechado).
- **Por que é grave:** é a primeira coisa que qualquer pessoa vê ao andar ao sul do bar. Não é "pendência": é um NPC dentro de uma parede.
- **Correção sugerida, sem servidor e sem fechar o jogo:** encurtar a `mureta_sul` para terminar no tile 126 e fechar a ponta com um pilar baixo; o trecho 127–129 fica sem desenho (a colisão da grade continua valendo, ninguém atravessa). O Treinador passa a ficar numa abertura da mureta, como num balcão. Quando o Diretor fechar o jogo, mover o NPC para (122,110) e voltar a mureta inteira.

## DEFEITOS MÉDIOS

### M-1. O arranjo de baús que o Diretor pediu só existe num canto da ferraria

- **Palavra do Diretor:** "criar um baú depois colocar um em cima do outro e deixar um aberto com objetos dentro".
- **O que foi feito de certo:** um modelo de baú só (aberto e fechado dividem a textura), moedas e espada soltas, e o arranjo `baus_empilhados` montado em `arranjos.json`. A forma de criar está como ele pediu.
- **O defeito:** `baus_empilhados` é usado **uma vez**, em (119.6,143.45), escala 0,8, espremido entre a caixa de espadas, um bloco de pedra e a carroça. Na câmera do jogo o baú de baixo quase não aparece (`piloto_baus_empilhados_perto.jpg`, `jogo_nova_ferraria.jpg`). Os dois lugares que se chamam "casa do baú" não têm o arranjo.
- **Correção:** pôr `baus_empilhados` no estrado da casa do baú sul (tiles 151–152,113, que já é de dois tiles) em escala 1,0, e na casa norte no lugar do baú fechado sozinho. Na ferraria, afastar a carroça 0,5 tile ou tirar o arranjo de lá.

### M-2. A casa do baú sul é um pátio vazio

- **Prova:** `jogo_nova_bausul.jpg`, `piloto_bausul_patio.jpg`. Pátio de 9 × 9 tiles com um baú de 0,81 m. A fileira de caixotes em y=108 fica atrás e na sombra da muralha sul: da câmera do jogo não se vê (`piloto_bausul_caixotes_perto.jpg`).
- **Correção:** além de M-1, trazer os caixotes para a parede norte ou oeste (onde a câmera enxerga), e encher com o que já existe e não custa nada: `pilha_barris`, `sacos_empilhados`, `prateleira_cheia`, um braseiro e um estandarte como os da casa norte. A casa norte prova que a equipe sabe fazer: é só repetir o nível.

### M-3. O baú não se parece com a imagem aprovada, e foi gerado sem imagem

- **Régua:** `Documentation/Lorencia/conceitos/lor_bau/conceito_01.png` — madeira quase preta, latão envelhecido e pálido, pés de garra, fechadura grande com argola, corrente.
- **Entregue:** tábua marrom, ouro amarelo brilhante, sem pés, sem fechadura, cantoneiras menores, outra espada (`peca_lor_bau_fechado.jpg`, `peca_lor_bau_aberto.jpg`). No jogo o amarelo salta contra o cinza do galpão (`jogo_nova_ferraria.jpg`).
- **Regra quebrada:** baú e espada saíram do Tripo por **texto**, sem imagem aprovada de um baú sozinho (CLAUDE.md: "Sem imagem aprovada não se gera modelo"). A equipe registrou isso na linha #165; registrar não desfaz.
- **Correção sem crédito:** escurecer a madeira e tirar saturação e brilho do metal com `afinar_cor_glb.py` (uma textura só, vale para os dois baús). **Com crédito:** ver "Só melhora com crédito".

### M-4. O herói some em 68 tiles de rua atrás das construções novas

- **Régua:** `LORENCIA_ART_DIRECTION.md`, "Nada pode esconder o herói. Parede de construção com até 3,6 m".
- **Medido:** bar 40 tiles — a coluna x=119 de y=122 a 138 (atrás do `muro_oeste`), a linha y=138 de x=118 a 125, e a rua para o Hanzo em y=140–141, x=123–129. Casa sul 18 tiles — lado leste da rua do portão sul: (134,112), (135,110–112), (136,109–116), (137–139,116). Casa norte 10 tiles — x=137 de y=142 a 148, na passagem do portão norte.
- **Prova:** `piloto_some_portao_sul.jpg`, `piloto_some_atras_do_bar.jpg`, `piloto_some_bau_norte.jpg` (só telhado na tela, herói invisível), `piloto_some_muro_oeste.jpg` (só o topo da cabeça). A parede `anexo` do bar tem 4,0 m (passa do limite de 3,6), cumeeiras de 5,0 a 5,8 m, chaminé 6,4 m. O jogo não tem silhueta nem parede que fica transparente (procurei em `Client/Scripts`).
- **Correção:** `anexo` para 3,4 m; baixar a cumeeira (telhado de quatro águas ou menos inclinado) na ponta oeste da casa sul e na casa do bar; `muro_oeste` do bar de 2,5 para 1,6 m. O que sobrar só se resolve com silhueta do herói atrás de parede (ver ideias). A designer já tinha avisado da casa sul em `LORENCIA_OBJETOS_POR_LUGAR.md`, linha 160.

### M-5. `lor_caixotes.glb` não é objeto unitário

- **Palavra do Diretor:** objeto separado, para montar depois e reaproveitar.
- **Prova:** `peca_lor_caixotes.jpg` — o arquivo é um caixote aberto, um barril e uma tábua recortados juntos do modelo pago. É um arranjo pronto, o mesmo erro do baú da rodada anterior em tamanho menor. Além disso está borrado (textura de 316 px) ao lado dos caixotes nítidos do kit.
- **Correção:** separar com `separar_partes_glb.py` em caixote e barril e montar o grupo em `arranjos.json`; ou trocar pelos `caixotes_empilhados` do kit, que já existem.

### M-6. A placa do bar atravessa um tile livre na altura da cabeça

- **Medido:** `bar_placa` em (129.958,133.85), giro 90: avança 0,92 m sobre o tile livre (130,133), entre 1,87 e 2,65 m de altura. O herói tem 1,75 m. É a letra da DEC-156 (só chão cobre tile livre). E da câmera do jogo a placa aparece de canto, não se lê (`piloto_bar_placa.jpg`).
- **Correção:** deitar a placa na parede (giro 0), ou subir para 2,6 m com braço curto de até 0,10 m para fora. Virada para sudeste ela também passa a ser lida.

### M-7. Repetição e trechos sem graça

- Quatro mesas de piquenique iguais na mesma tela (duas no bar, duas na praça). As variações `mesa_posta` e `mesa_posta_b` não se distinguem na distância do jogo (`piloto_praca_longe.jpg`).
- A banca sul é uma tábua comprida quase nua (`piloto_banca_sul_perto.jpg`).
- O pátio do bar é grande e ralo: duas mesas, dois bancos, barris (`jogo_nova_bar_patio.jpg`).
- **Correção:** na praça, trocar as mesas por coisa de praça (carroça, `sacos_empilhados`, `pilha_barris`, o `banquinho` que ninguém usou); encher a banca sul com o que a `banca_cheia` norte tem; no bar, uma terceira mesa girada, barris junto ao muro e um varal.
- **Aviso:** as mesas e bancas da praça (O1, O2) são proposta da equipe sem fonte no original. Vai para a decisão do Diretor.

### M-8. A prova de colisão da equipe não cobre os lugares novos

- A sonda diz "0 ponto fora", mas não tem ponto no bar, nas casas nem na praça. Nenhuma ferramenta confere os **objetos** contra a grade (só a alvenaria). A pasta `dentro_do_jogo/` não tem foto da #165: a equipe não fotografou a rodada dentro do jogo.
- Meus testes de clique passaram, então não achei defeito de jogo aqui. O defeito é a rodada afirmar uma conferência que não foi feita.
- **Correção:** acrescentar à sonda os 6 percursos que usei e uma conferência de objetos contra `bloqueio.json`; tirar as fotos dentro do jogo antes de mostrar.

### M-9. A #165 está marcada "✅ Aprovado" sem o Diretor ter aprovado

- `Decisions/INDEX.md` marca aprovado; o corpo da linha diz que as interpretações não foram confirmadas e ainda tem o texto "[PARECER DO CRÍTICO: a preencher pelo Game Director]".
- **Correção:** estado "Aguardando o Diretor" até ele ver.

## DEFEITOS LEVES

- **L-1.** Tochas de parede 0,14 m (muro do bar) e 0,23 m (casa sul, casa norte ×2) para fora do tile, entre 1,45 e 2,04 m de altura. Pés da banca 0,13 m. Encostar 0,13 m na parede resolve.
- **L-2.** Em cima do balcão, ao sul de Lumen: garrafas 1,43 m, cesto 1,41, barrilete 1,41, canecas 1,28 — passam de 1,2 m. Não tapam ninguém (0 de 15), é só a letra da regra. O braseiro de 1,87 m fica 2,5 tiles ao sul do Treinador. A mureta norte da casa sul tem 1,21 m.
- **L-3.** 98 m² de parede de casa encostada na muralha que a câmera nunca vê (contra a regra da #164: onde já há muralha, a peça entra sem a parede dela). Triângulo desperdiçado; tirar no gerador.
- **L-4.** Tile (140,112) é livre na grade mas fica fechado dentro da casa sul; o gerador trata como exceção ("cercado"). Anotar no documento.
- **L-5.** Parede invisível na entrada do corredor do bar (128,134–135): o herói bate em nada. Um portãozinho baixo explica o bloqueio.
- **L-6.** O telhado do bar entra na parte de baixo da tela quando se está na ferraria (`jogo_nova_ferraria.jpg`). Melhora junto com M-4.
- **L-7.** `CLAUDE.md` e `Props/LICENCAS.md` ainda dizem que a única exceção de terceiros são as folhas; as duas texturas CC0 do kit não estão lá. `TERCEIROS.md` está certo; os outros dois ficaram para trás.
- **L-8.** Sobras: arranjo `bau_aberto_com_moedas` e móvel `banquinho` sem uso.

## DA RODADA ANTERIOR

Primeira rodada com crítico: não há parecer anterior meu. Das reclamações do Diretor que originaram a rodada:

| Reclamação | Estado |
|---|---|
| Baú "esquisito", devia ser um baú, empilhado, um aberto com objetos | **Resolvido pela metade.** A forma de criar está certa; o resultado não está onde importa (M-1, M-2) nem parece a imagem dele (M-3). |
| Criar objeto separado para reaproveitar | **Resolvido**, com uma exceção: `lor_caixotes.glb` (M-5). |
| Tripo para objetos separados | Cada geração foi um objeto só: certo. Mas por texto, sem imagem aprovada (M-3). |
| Agente que procura no GitHub | Criado (`.claude/agents/github-scout.md`), com quarentena. Não usado nesta rodada: não há como eu julgar o resultado dele. |
| Baixar arte sem restrição de uso | Feito com cuidado: só CC0, registrado. 8 conjuntos baixados e nenhum usado ainda. |
| Parede dobrada (#164) | Não aparece na tela. Existe por trás (L-3). |

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- O balcão do bar com prateleira, porta e a Lumen inteira à vista (`jogo_anda_anda_entra_bar_norte.jpg`). É o melhor canto da rodada.
- O nicho da casa do baú norte: porta de ferro, duas tochas, estandarte, guardião visível (`jogo_anda_anda_entra_bau_norte.jpg`, `piloto_baunorte_leste.jpg`).
- A pedra e a telha das construções novas combinam com a muralha e com a loja da Pasi. A alvenaria feita no Blender, não no Tripo, foi a decisão certa.
- Um arquivo por lugar, `arranjos.json`, o kit num arquivo só com um atlas, e o carregador recusando `sem_volumes` em arquivo de lugar.
- Orçamento de desenho e de vídeo com folga.
- A franqueza da linha #165 e do `TERCEIROS.md` sobre o que ficou fraco.

## SÓ PARECE BOM NA FOTO DA EQUIPE

- `fotos165\piloto_baus_ferreiro.jpg`: câmera baixa e de perto, com o herói ao lado; os dois baús aparecem inteiros. Na câmera do jogo o de baixo fica tapado pela carroça e o conjunto vira uma mancha amarela pequena.
- `fotos165\piloto_perto_sul_caixotes.jpg` e `piloto_sul_patio.jpg`: enquadram o canto que tem coisa. Em quadro aberto o pátio é vazio.
- As vistas de cima da ferramenta não mostram móvel nenhum (câmera a 60 m, móvel some a 45 m): não servem de prova de mobília, nem a favor nem contra.

## IDEIAS PARA MELHORAR

1. Silhueta do herói atrás de parede (um material só, sem arte nova): resolve de vez o que sobrar de M-4, em todas as cidades.
2. Fazer da casa do baú sul o "cofre da cidade": pilha de dois e de três baús, moedas no chão, grade de ferro do kit, braseiros. Tudo com peça que já existe.
3. Dar ao Treinador um canto dele quando mudar para (122,110): poleiro, gaiola, cocho.
4. Placa do bar pendurada sobre a entrada sul, de frente para a câmera.
5. Um teste automático que rode os percursos de clique e a conferência de objetos a cada rodada, para o crítico não ser o único a medir.

## NÃO CONFERI

- Jogo online com servidor, e o jogo do próprio Diretor (estava aberto; não toquei).
- Quadros por segundo sem o jogo dele aberto: os 42 a 51 valem só como piso.
- Piso das lajes contra o terreno de verdade: neste modo o chão é cinza liso, não dá para ver se pisca.
- No modo "ponto" da ferramenta de medição o herói andou sozinho em três pontos do bar (posto em (125,127), parou em (127.1,124.9), e outros dois). Não achei a causa. Os testes de clique passaram, então não classifiquei como defeito de cenário; fica o aviso.
- Quanto crédito do Tripo foi gasto de fato (a linha #165 fala em cerca de 30, por referência).
- As páginas de licença das texturas CC0: sem internet, li só os `ORIGEM.txt`.
- A cidade vista de noroeste (a câmera do jogo é fixa).

## SÓ MELHORA COM CRÉDITO

- Baú igual à imagem aprovada (pés de garra, fechadura com argola, corrente): uma geração nova a partir de uma imagem de **um baú só**, fechado, aprovada pelo Diretor. Cerca de 15 créditos por referência, mais a variante aberta. Antes disso, a correção de cor de M-3 não custa nada.
- Espada do tesouro igual à da imagem: outra geração, mesma condição.

## DECISÃO DO DIRETOR NECESSÁRIA

1. Mover o Treinador para (122,110) no servidor (precisa do jogo dele fechado). Enquanto não, vale a abertura na mureta de G-1.
2. O baú: aceitar o atual com a cor corrigida, ou aprovar uma imagem de um baú só para gerar de novo.
3. Geração por texto no Tripo sem imagem aprovada: foi exceção desta rodada ou passa a valer para objeto pequeno?
4. Mesas e bancas da praça: não existem no original; ficam?
5. Altura das construções: baixar os telhados (perde o desenho de casa alta) ou aceitar a silhueta do herói atrás da parede.
6. Atualizar `CLAUDE.md` para a regra nova de arte de terceiros CC0.

---

# Segunda rodada (2026-12-06, depois das correções do Game Director)

> Conferência curta, com provas minhas: 6 fotos e 3 percursos de clique dentro do jogo (modo offline, `--lorencia-nova`), 8 fotos de perto, as duas ferramentas novas da equipe e os meus três programas de medição da primeira rodada, rodados de novo. Nada do projeto foi alterado além deste relatório. Fotos novas: `C:\tmp\lorencia_tripo\critico165\jogo_r2_*.jpg` e `piloto_r2_*.jpg`.

## VEREDITO DA SEGUNDA RODADA

**APROVADO COM RESSALVAS — pode ser mostrado ao Diretor.**

O defeito grave acabou. Dos nove médios, cinco estão resolvidos de verdade, três pela metade e um (M-4, herói escondido) continua médio. Nenhuma correção criou defeito novo de jogo.

## O que conferi nesta rodada

| O quê | Resultado meu |
|---|---|
| `conferir_objetos.py` (novo) | 66 objetos, 0 fora da grade, 6 avisos de altura. Bate com a minha medida independente: só as 6 tochas de parede saem do tile (0,14 a 0,23 m, todas acima de 1,42 m). Carroça, cavaletes e placa: 0. |
| `conferir_prop.py` | 0 peça fora. |
| Sonda de colisão | 0 ponto fora, agora com pontos no bar, nas duas casas e na praça. O trecho sem desenho da mureta (128.5,120.5) responde PAREDE. |
| Percursos de clique no jogo | 3 de 3: contorna a mureta do Treinador, entra no bar pelo sul, chega ao lado do estrado da casa sul. |
| NPC escondido (raios) | 0 de 15 em todos, **Treinador incluído** (era 9 de 15). |
| Herói escondido | **44 tiles** todo escondido (eram 68) e 45 em parte. Bar 19 (eram 40), casa sul 17 (eram 18), casa norte 8 (eram 10). |
| Orçamento | Ferramenta de foto: 174 a 213 desenhos, 327 a 328 MB. Jogo: 327 a 373 desenhos, 48 a 52 quadros por segundo, vídeo 1.141 MB. Dentro. |
| `lor_caixotes.glb` | Saiu de `Props/` e de todos os arquivos de lugar. |

## Corrigido de verdade

- **G-1 (Treinador).** Inteiro e à vista, numa abertura entre a ponta da mureta e o pilar baixo (`jogo_r2_treinador.jpg`, `jogo_r2_anda_pela_mureta.jpg`). A colisão do trecho continua.
- **M-1 (arranjo de baús).** Está no estrado da casa sul e na bancada da casa norte, e lê-se como o Diretor pediu: fechado embaixo, aberto em cima com moedas e espada (`jogo_r2_bausul.jpg`, `jogo_r2_baunorte.jpg`, `piloto_r2_bausul_baus_perto.jpg`). Na ferraria o baú de baixo agora aparece (`jogo_r2_ferraria.jpg`).
- **M-5 (caixotes não unitários).** Peça retirada; no lugar, arranjo do kit e barril solto.
- **M-6 (placa).** Não sai mais da grade pela minha medida.
- **M-7 (repetição).** A praça não tem mais mesa de bar: carga de mercado e carroça carregada, variadas (`jogo_r2_praca.jpg`). A banca sul está cheia (`piloto_r2_banca_sul.jpg`).
- **M-8 (prova de colisão).** A sonda cobre os lugares novos e existe conferência de objeto contra a grade.

## Continua de pé

### MÉDIO

- **M-4 — o herói ainda some em 44 tiles.** A rua do portão sul não mudou na prática: 17 tiles, de (135,110) a (136,116) e (137–139,116) (`piloto_r2_some_portao_sul.jpg`: só telhado na tela). Atrás do bar, a linha y=138 de x=118 a 125 e a rua y=140 de x=124 a 129 (`piloto_r2_some_atras_do_bar.jpg`). Na passagem do portão norte, x=137 de y=142 a 148. Baixar mais os telhados descaracteriza as casas; o que resolve é a silhueta do herói atrás de parede, que é código do cliente e precisa do jogo do Diretor fechado. Vai para a decisão dele.

### Pela metade (LEVE cada, com decisão do Diretor)

- **M-3 — baú.** A cor melhorou muito: madeira quase preta, metal claro e fosco, sem o amarelo que gritava. Ressalvas: o metal ficou cor de osso, não de latão envelhecido, e a madeira puxa para o azul. Pés de garra, fechadura com argola e corrente continuam faltando (só com geração a partir de imagem do Diretor). A geração por texto sem imagem aprovada continua sendo decisão dele.
- **M-2 — pátio da casa sul.** Aceito a explicação: o meio do pátio é tile livre e a DEC-156 não deixa pôr objeto ali; mureta, pilar e fachada ganharam vida. Mas a fileira da linha 108 (caixotes, barril, baú fechado, sacos) continua na sombra da muralha sul e debaixo da barra do jogo: não aparece em `jogo_r2_bausul.jpg`. O que foi posto ali o jogador não vê.
- **M-1 — tamanho.** O arranjo do estrado sul está em 0,75: a pilha tem cerca de 1,2 m, pequena para o lugar que leva o nome dela. Ideia sem crédito: uma variante do arranjo com o baú de cima reto (sem os 28 graus) cabe maior no estrado de 2 × 1.
- **M-9.** Quando olhei, `Decisions/INDEX.md` ainda marcava a #165 "✅ Aprovado". O Game Director avisou que corrige; não conferi depois.

### LEVE

- **Trecho de parede invisível** junto ao Treinador: tiles (127,120) e (129,120) bloqueiam sem desenho. Some quando o NPC for para (122,110).
- **Tochas de parede** 0,14 a 0,23 m para fora (ver regra abaixo).
- **Carroça da ferraria em escala 0,5:** roda na altura do joelho do herói, parece carrinho de brinquedo (`jogo_r2_ferraria.jpg`). Melhor um carrinho de mão do kit ou tirar.
- **Telhado do bar** ainda entra no canto de baixo da tela na ferraria (menos que antes).
- **Placa do bar:** dentro da grade, mas não consegui uma foto em que ela se leia da câmera do jogo; em `piloto_r2_some_atras_do_bar.jpg` aparece pequena e vista de cima.
- **L-2, L-3, L-7 da primeira rodada sem mudança:** objetos do balcão a 1,26–1,43 m ao sul de Lumen (não tapam); 27,8 + 68,9 m² de parede de casa encostada na muralha que a câmera não vê; `CLAUDE.md` e `Props/LICENCAS.md` sem a regra CC0 (este último não reconferi).

## Sobre a regra nova do `conferir_objetos.py` (item de parede acima de 1,4 m pode sair 0,25 m)

Concordo com o princípio: tocha, placa e estandarte presos na parede não são obstáculo. Discordo de dois pontos:

1. **O número.** 1,4 m fica abaixo da cabeça do herói (1,75 m). As tochas têm base em 1,42 a 1,50 m e saem 0,23 m: o herói andando rente à parede passa com a cabeça por dentro da chama. Ou o limite sobe para 1,9 m (subir as tochas 0,4 m resolve), ou a saliência admitida abaixo de 1,9 m cai para 0,15 m.
2. **Onde está escrita.** É uma exceção à DEC-156, que é regra do Diretor, e hoje só existe dentro da ferramenta. Precisa ir para a linha da decisão e ser mostrada a ele.

## Fora desta rodada, mas o Diretor vai ver

- Com o herói em (138,127), Marlon fica com o corpo atrás da asa da estátua da fonte; só a cabeça e o nome aparecem (`jogo_r2_praca.jpg`). A fonte é de rodada anterior e o meu teste de raios só olha as peças novas. Vale conferir a regra de 1,2 m contra a fonte.
- Treinador, Marlon, Guarda do Caos e o Guardião do Baú norte são cápsulas brancas (sem modelo). Não é cenário, mas é o que mais chama a atenção nas fotos.

## Não conferi nesta rodada

- Jogo online e o jogo do Diretor; quadros por segundo sem o jogo dele aberto.
- Se a placa do bar se lê do pátio.
- A bancada e o estrado leste da casa norte de perto (só a foto geral do jogo).
- `envelhecer_bau_glb.py` por dentro (julguei só o resultado na tela).
- Piso contra o terreno de verdade (chão cinza neste modo), `Props/LICENCAS.md`, e o estado final da #165 no índice.
- A causa de o herói andar sozinho no modo "ponto" (primeira rodada): nesta rodada não se repetiu em 5 de 6 pontos; na praça ele saiu de (139,127) para (138.1,127).

## Decisão do Diretor necessária (atualizada)

1. Silhueta do herói atrás de parede, ou aceitar os 44 tiles (M-4).
2. Baú: aceitar o atual envelhecido ou aprovar a imagem de um baú só para gerar de novo (cerca de 15 créditos por referência).
3. Geração por texto no Tripo sem imagem aprovada: exceção ou regra para objeto pequeno?
4. Exceção da DEC-156 para item de parede, e com que altura.
5. Mover o Treinador para (122,110) no servidor.
6. Carga e carroça na praça (não existem no original): ficam?
