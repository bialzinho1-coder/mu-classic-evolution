# Conferência do Crítico: rosto do Dark Knight (2026-12-08)

Candidato: `C:\tmp\heroi_hab\hero_knight_rosto.glb` (md5 `4a1d87d69f7fbe45d050644d37aca663`). Modelo do projeto: `Client/Assets/Models/hero_knight.glb` (md5 `d1f5f6e25739f8598114448c9aab3d97`).
Sem Godot e sem Blender. Li os dois glb em Python (`C:\tmp\critico_rosto\cmp.py`), olhei as folhas e os quadros do filme em `C:\tmp\rosto\jogo_final\` e li o código do cliente.

Palavras do Diretor: "tentar melhorar o rosto do personagem que ficou muito bagunçado quando trouxe ele pra dentro do jogo a referência do tripo tava bem melhor".

## Veredito: APROVADO COM RESSALVAS

O rosto novo é melhor que o antigo e pode ser mostrado ao Diretor, mas não resolve sozinho o "bagunçado" na câmera do jogo. O ajuste de sombra proposto não é o melhor e nem limpa tudo. Há dois caminhos de uso que ninguém conferiu: o jogo lendo o glb sem mipmaps e o herói com elmo de set.

## 1. O rosto novo comparado com o antigo e com o retrato (folha `1_antes_depois_tripo_perto.jpg`)

- **De frente: claramente melhor.**
  - Olhos, sobrancelhas, nariz e boca passam a existir e estão no lugar; os olhos estão alinhados e do mesmo tamanho, na textura (`4_textura_atlas_x_ilha_nova.jpg`) e na foto.
  - Some a cunha cor de pele que o atlas do Tripo pintava numa mecha de cabelo na testa (linhas "antes" e "tripo").
  - Lê como o retrato da folha: sobrancelha grossa, olhar fechado, boca reta.
- **De 3/4 e de perfil: melhor, mas com emenda de tom.**
  - A bochecha perto da orelha tem uma mancha avermelhada, e o nariz no perfil fica mais rosado que o resto (linha "depois", colunas do meio e da direita).
  - As ilhas laterais têm menos definição (43–46 texels/cm contra 59 na frente) e se veem borradas de perto.
  - A própria medida do especialista dá diferença de cor de p95 = 45 (de 0 a 255) na borda da ilha. A hipótese dele (costura do atlas antigo) não foi provada.
- **Máscara colada:** não aparece de frente; de perfil, a mancha do lado lembra um pouco.
- **Brilho:** o material novo tem rugosidade 0,80 contra 0,62 da pele em volta. O rosto fica mais fosco que pescoço e orelhas, uma diferença pequena de brilho e não de cor.

## 2. Na câmera do jogo (folhas 2 e 3)

- **Melhorou o bastante para o Diretor notar?** Sim, na aproximação: aparecem olhos e boca onde antes havia uma mancha e a cunha rosa na testa. Na distância padrão a cabeça tem poucas dezenas de pixels e o ganho é menor.
- **O pontilhado:** concordo que, em Médio e Alto, ele é o que mais parece bagunça. Na folha 3, a linha "depois_semsombra" limpa bem o Idle.
- **Mas o pontilhado não some de todo.** Na `folha_idle_andar_golpe.jpg`, que segundo o próprio rótulo é com a cabeça sem jogar sombra, ele continua na bochecha e em volta dos olhos nos quadros 0044_Walk e 0065 a 0095_SkillSlash. A sombra vem também de outra coisa, como o corpo, o braço ou a espada.
- **Efeito colateral da "cabeça sem sombra":** desligar a sombra da `Body_Helm` tira também a cabeça e o cabelo da sombra do herói no chão, que vira uma sombra sem cabeça. Não conferi isso em foto (os quadros do filme são recortes da cabeça), é suposição pela forma como o Godot trata `cast_shadow`.
- **Ideia:** em vez de tirar a sombra da cabeça, ligar no material do rosto (`DK2_Face_Mat`) a opção de não receber sombra (`disable_receive_shadows` do StandardMaterial3D). O rosto fica limpo de qualquer sombra, inclusive em movimento, e a sombra no chão continua inteira. Também é um ajuste de uma linha. Precisa ser filmado antes de valer.

## 3. Deformação e clipes (conferido por mim)

- **Clipes:** `iguais.py` contra o modelo do projeto dá os 30 clipes iguais, diferença 0.
- **Malha e pesos** (`cmp.py`):
  - os 77 nós são iguais;
  - o esqueleto e as matrizes de ligação dão diferença 0;
  - Armor, Boots, Gloves, Pants, a espada e as cinco peças `Set1_*` dão diferença 0 em posição, normal, juntas, pesos e UV;
  - na `Body_Helm`, a primitiva antiga tem os vértices idênticos (só saíram triângulos);
  - os 591 vértices novos estão exatamente sobre vértices antigos (distância 0), com as mesmas juntas e pesos (diferença 0).
- Logo o rosto deforma junto com a cabeça, sem rachar na emenda. Na folha de movimento não vejo deformação.

## 4. O que ele não conferiu e pode dar errado

- **Elmo de set (Bronze e acima): médio, não conferido.**
  - O cliente esconde a `Body_Helm` e mostra a `Set1_Helm` quando o elmo equipado é de tier 1 ou mais (`ArmorSetRules.ShownTier`, `Game.Armor.cs`). O modelo só tem o Set1, então "Ultra" também cai nele.
  - A `Set1_Helm` (852 vértices, material Bronze) envolve a região do rosto: o vértice dela mais próximo de cada vértice do rosto novo fica a cerca de 3 cm.
  - Se ela tiver rosto próprio, o herói de elmo (nível 20 em diante) mostra o rosto antigo do atlas. Com o elmo inicial (tier 0) e com o elmo oculto aparece a `Body_Helm`, o rosto novo.
- **O jogo lendo o glb direto, sem mipmaps: médio, não conferido.**
  - `Game.Models.LoadModelScene` lê o glb pelo `GltfDocument` quando a importação do editor está velha ou não existe. Nesse caminho as texturas chegam sem mipmaps: o relato mostra "ao abrir: ImageTexture Rgb8 mipmaps=False", que é o que o Diretor vê hoje.
  - As fotos "depois" foram tiradas em "modo 1", com mipmaps e DXT1, e o "antes" pela importação do editor. Falta o "depois" sem mipmaps.
  - Sem mipmaps, uma textura de 43–100 texels/cm vista de longe tende a cintilar. Pode ser parte do "bagunçado" que o Diretor viu, e o rosto novo, mais denso, pode cintilar mais.
- **A importação real do editor** (DXT1 e mipmaps do `.import`) também não foi vista.
- **Borda das ilhas:** o fundo da textura nova é marrom (sem sangria de cor de pele). Nos mipmaps menores a borda do rosto pode escurecer, como um contorno. Não vi isso nas folhas, mas elas são ampliadas de uma câmera próxima.

## 5. "O Tripo dentro do jogo não fica melhor que o nosso": verdade nas folhas

Nas linhas "tripo" das folhas 1 e 2, o modelo do Tripo dentro do jogo tem a mesma cunha rosa na testa, olhos apagados e textura em retalhos. Fica pior que o "depois" e igual ou pior que o "antes".
O que o Diretor viu "bem melhor" foi, muito provavelmente, a prévia do site do Tripo, com outra luz, sem sombra e sem a câmera de cima. Uma geração nova traria outro atlas em retalhos da mesma densidade (cerca de 13 texels/cm), então não gerar foi certo.

## Defeitos

**Graves:** nenhum.

**Médios:**
1. **O pontilhado da sombra continua em movimento mesmo com a cabeça sem sombra.** Arquivo `folha_idle_andar_golpe.jpg`, quadros 0044_Walk e 0065 a 0095_SkillSlash. A proposta de tirar a sombra da cabeça não resolve tudo e cria a sombra sem cabeça no chão (suposição, não filmada). Sugestão: o rosto não receber sombra, filmado em Idle, andar e golpe.
2. **Não foi conferido o caminho real do jogo hoje** (glb lido direto, sem mipmaps), na câmera do jogo.
3. **Não foi conferido o herói de elmo de set** (a `Set1_Helm` aparece do nível 20 em diante e pode trazer o rosto antigo).
4. **Emenda de tom no lado do rosto:** mancha avermelhada na bochecha e nariz rosado no perfil. Arquivo `1_antes_depois_tripo_perto.jpg`, linha "depois", colunas 2 e 3.

**Leves:**
- As ilhas laterais ficaram borradas de perto (43–46 texels/cm).
- O rosto fica mais fosco que o pescoço (rugosidade 0,80 contra 0,62).
- As fotos "antes" e "depois" não usam o mesmo caminho de carga (modo 3 contra modo 1), então a comparação é justa entre elas, mas não com o que o Diretor viu.

## Não conferi

- A sombra do herói no chão com a cabeça sem sombra.
- O rosto com elmo Bronze.
- O rosto sem mipmaps.
- A importação do editor.
- A câmera na distância padrão, sem zoom.

Tudo isso pede o jogo rodando, que estava proibido.

## Só melhora com crédito

Nada de imediato. Uma cabeça nova no Tripo (cerca de 15 créditos) não resolve o atlas em retalhos nem a sombra.

## Decisão do Diretor necessária

Nenhuma de identidade. Ele só precisa dizer se o rosto da folha `1_antes_depois_tripo_perto.jpg`, linha "depois", é o que ele esperava do retrato.

---

# Rodada 2 (2026-12-09)

Candidato: `C:\tmp\heroi_hab\hero_knight_rosto2.glb` (md5 `7e92d2ebcf74e915cb6f648c7f2ef57b`). Modelo do projeto: md5 `d1f5f6e2...`.
Sem Godot e sem Blender. Medi os glb com `C:\tmp\critico_rosto\cmp.py` e `iguais.py`, olhei as folhas 1 a 5 e 8 a 12 e li `GraphicsSettings.cs`.

## Veredito da rodada 2: APROVADO COM RESSALVAS

O rosto2 pode ser mostrado ao Diretor como está. A escolha do pontilhado ainda não pode ser aceita: falta filmar o TAA e testar antes o filtro de sombra mais alto.

## O rosto2 contra o rosto1 e o do projeto (folhas 1, 3 e 12)

- **De frente: o melhor dos três.** Olhos, sobrancelhas, nariz e boca estão no lugar, a pele está mais uniforme que no rosto1 e a cunha rosa da testa sumiu (folha 1, linha "depois sem ajuste").
- **3/4 e perfil: melhor que o rosto1, mas não limpo.**
  - Ainda há uma faixa mais escura e arroxeada do lado do nariz até o canto da boca, em "baixo tres_quartos" e "medio tres_quartos".
  - A linha do maxilar continua quebrada no perfil, um contorno serrilhado do queixo à orelha. Isso já estava no projeto: é geometria, não textura.
  - O nariz fica mais vermelho que a bochecha no perfil.
  - Na folha 12, sem luz, a mancha da bochecha do perfil direito diminuiu, mas não sumiu.
- **Números do tom** (`medidas_rodada2.txt`):
  - vermelho p95 de perfil: 0,0224 (rosto1) → 0,0198 (rosto2), contra 0,0132 no projeto;
  - o desvio de cor de frente caiu de 0,0092 para 0,0070 (projeto 0,0055).
  - Melhorou, mas o rosto2 ainda é mais manchado que a pele antiga.
- **A emenda entre a ilha nova e a pele antiga não mudou:** pele contra pele p95 = 34,7 → 35,2. A correção de tom agiu dentro das ilhas, não na borda.
- **Lascas:** há uma mecha clara e rosada sobre a sobrancelha direita (a esquerda de quem olha), em todas as fotos de frente: o cabelo pintado na textura não bate com a mecha em 3D. Não vejo lascas no canto do olho nem na boca. A têmpora tem o mesmo recorte de cabelo do projeto.
- **O que o Diretor chamaria de "bagunçado":**
  - de frente, nada mais;
  - de 3/4 e perfil de perto, a faixa escura e o maxilar quebrado;
  - na câmera do jogo, o pontilhado (abaixo).
- **Clipes, nós e pesos: idênticos ao projeto**, conferido por mim. Os 30 clipes dão 0; os 77 nós são iguais; esqueleto e matrizes dão 0; todas as malhas dão 0. Os 591 vértices novos estão exatamente sobre os antigos, com as mesmas juntas e pesos.

## Ressalvas da rodada 1: o que fechou

- **Elmo (fechado).** A folha 4 mostra a `Set1_Helm` fechada, sem rosto; o rosto novo não aparece com ela. Nada a tratar.
- **Caminho real do jogo (fechado).** A folha 3, lida direto como o jogo faz e sem mipmaps:
  - na distância padrão (zoom 1,0), o rosto não aparece, só o alto do cabelo;
  - no zoom 0,3, o rosto2 sem mipmaps fica igual ao com mipmaps.
  - A medida de cintilação não decide nada, como ele mesmo admite. Concordo em não gerar mipmaps na leitura direta e em reimportar no editor.
- **Lados e rugosidade (fechado).** Lados com 66–72 texels/cm, rugosidade 0,70, antes e depois pelo mesmo caminho de carga.
- **Emenda de tom (pela metade).** Ver acima.
- **Pontilhado (aberto).** Ver abaixo.

## As quatro saídas para o pontilhado

Do menor defeito para o maior, aos olhos de um jogador:

1. **(b) Cabeça sem projetar sombra.** Na distância padrão (folha 8), a sombra no chão perde a cabeça, mas o corpo e o braço dominam a forma. Só nota quem procura, e o rosto fica limpo de perto (folhas 1 e 2). É o defeito menos visível hoje. Ainda assim é um truque que pode aparecer em outros mapas e com o sol mais baixo.
2. **(d) TAA.** O rosto fica limpo (folhas 10 e 11, linha "Alto TAA"), mas o risco é de tela inteira (abaixo) e a prova é fraca: só o Alto foi filmado em movimento, e as corridas do "filtro do jogo" saíram vazias na folha 11.
3. **(c) Filtro Hard.** As manchas duras do cabelo sobre olhos e bochecha (folha 10) parecem sujeira. Pior que o pontilhado.
4. **(a) Rosto sem receber sombra.** Rejeito, como ele: dentro da sombra de parede ou árvore o rosto fica aceso como máscara (folha 5), e Lorencia é cheia de parede. Foi ideia minha e está descartada pela prova dele.

## Riscos do TAA (tela inteira)

- **Borrão geral.** No Médio a cena já é desenhada a 85% e ampliada, com FXAA (`GraphicsSettings.cs`). TAA por cima disso amolece o mato, os textos pintados no chão e as bordas. No Alto já há MSAA 4x.
- **Fantasma no que não tem vetor de movimento.** Rastros de lâmina e efeitos da #186 (partículas e transparências aditivas) e os nomes sobre as cabeças (`Label3D`, em `Game.Players.cs` e outros) são transparentes e podem deixar rastro ou tremer com o jitter. A interface 2D não é afetada.
- **Custo.** Uma passada a mais com vetores de movimento. Não foi medido, nem num computador fraco.
- **Câmera que segue o herói.** Com o fundo sempre deslizando, o TAA tende a manchar o mato em movimento.

## O que precisa ser filmado antes de aceitar o TAA

- Médio e Alto, com TAA e sem TAA.
- O herói correndo na câmera do jogo, em zoom 1,0 e 0,3.
- Um golpe com rastro e uma habilidade com efeito da #186.
- Outro jogador ou NPC com nome sobre a cabeça, andando.
- Grama balançando.
- Quadros por segundo nos dois casos, com o jogo do Diretor fechado.

## Testar SoftHigh e SoftUltra primeiro? Sim

- O pontilhado é o ruído do filtro SoftLow (poucas amostras com rotação aleatória), que o Godot espera que o TAA "resolva".
- Subir o filtro (SoftMedium ou SoftHigh) só no Médio e no Alto mexe apenas na sombra e não borra o resto da tela.
- O Ultra já usa SoftHigh (`GraphicsSettings.cs`), e nenhuma folha mostra o rosto no Ultra: a prova está a uma troca de nível.
- Se o SoftHigh limpar o rosto a um custo aceitável, é melhor que o TAA. O custo da sombra mais alta também precisa ser medido.

## Defeitos da rodada 2

**Graves:** nenhum.

**Médios:**
1. **O pontilhado ainda não tem solução aceitável provada.** O TAA está sem prova de riscos e o SoftHigh/SoftUltra não foi testado (folhas 10 e 11).
2. **Faixa escura do lado do nariz e mancha avermelhada no perfil**, menor mas não zerada. Folha 1, colunas "tres_quartos" e "perfil"; folha 12, perfil direito.
3. **As folhas 6 e 7 continuam com os quadros de corrida vazios** (arquivos de 07:42; na folha 6, quadros 0054 a 0096 de todas as linhas; na folha 11, as linhas "filtro do jogo"). Não há prova do rosto2 correndo sem ajuste. Desconsiderei as duas.

**Leves:**
- A mecha clara e rosada sobre a sobrancelha direita (folha 1, todas as fotos de frente do rosto2).
- O maxilar quebrado no perfil. Já estava no projeto e é da malha; só melhora com uma geração nova da cabeça (cerca de 15 créditos), que eu não recomendo por isso.

## O rosto2 pode ir ao Diretor?

Sim, como está, apresentado como "rosto novo; o pontilhado da sombra é outra decisão, ainda em teste". O defeito que ele chamou de "bagunçado", o rosto em retalhos, melhorou de forma visível de perto. Na distância padrão o rosto não aparece de qualquer jeito.

## Não conferi

- As folhas 6 e 7 remontadas (ainda não estavam prontas).
- O TAA em movimento no Médio.
- O custo do TAA e da sombra mais alta.
- O Ultra.
- A sombra sem cabeça com o sol baixo.
- Tudo o que pede o jogo rodando, que estava proibido.

---

## Rodada 3 (2026-12-09) — rosto3 e filtro de sombra SoftHigh

VEREDITO GERAL: APROVADO COM RESSALVAS. O rosto3 pode ir ao Diretor, e a troca SoftLow -> SoftHigh no Médio e no Alto também. O rosto3 só entra no jogo com o sim do Diretor, porque o rosto é identidade visual (categoria A). O rosto3 é melhor que o rosto2, mas pouco: a melhora é na emenda, e os dois defeitos de cor que apontei na rodada 2 continuam.

### O que conferi
- **Modelo.** O md5 completo do rosto3 é 6358ecad1641d9292b1d6e0988b9f72c.
  - O meu cmp.py, comparando projeto × rosto3:
    - nós: 77/77 iguais;
    - skin: juntas iguais, diferença nas matrizes inversas 0,0;
    - malhas: todas com diferença 0, salvo a Body_Helm, que tem 1 -> 2 primitivas;
    - primitiva nova: 591 vértices, todos cópias exatas de vértices antigos (distância 0), juntas iguais, diferença de peso 0.
  - O iguais.py dá "clipes antigos: iguais".
  - Conclusão: fora do rosto, o rosto3 é idêntico ao projeto.
- **Medidas** (medidas_rodada3.txt):
  - emenda pele×pele, p95: 35,2 -> 24,4;
  - vermelho p95 de frente: 0,0134 (rosto2 0,0129; projeto 0,0085);
  - vermelho p95 de perfil: 0,0192 (rosto2 0,0198; projeto 0,0132).
- **Folhas.** Abri as folhas 1, 2, 4, 6, 7 e 8. Fiz recortes ampliados meus:
  - C:/tmp/critico_rosto/r3/s1_medio_low_x_high.png
  - C:/tmp/critico_rosto/r3/s7_alto_r2_r3.png
- **Código.** Li GraphicsSettings.cs (linhas 47-59 e 141-143) e a cena Game.tscn.

### Pontilhado com SoftHigh
- **Resolve, inclusive no Médio.** No recorte ampliado da folha 1, o Médio com SoftLow mostra a grade de pontos na testa, na bochecha e no pescoço, nas três vistas. Com SoftHigh a grade some nas três vistas.
- **Por que o Médio não chega a 2,26.** A diferença entre 3,9 e 2,26 não é pontilhado: o Médio desenha a 85% e amplia com FSR (linha 133), além do FXAA. Isso dá grão de ampliação uniforme, não grade. A referência certa para o Médio seria o próprio Médio sem sombra, e essa medida não existe.
- **Folhas 4 e 8 (correndo e golpe).** Não há grade visível em nenhum quadro com SoftHigh.
- **Folha 2 (câmera do jogo).** A diferença quase não se vê nessa distância, como já se sabia.

### Riscos da troca
1. **Custo não provado.** O "+0,9 a +1,5 ms" está dentro do ruído da própria medição: o mesmo Médio com SoftLow e zoom 1,0 deu 6,57 ms de GPU numa execução e 11,62 ms em outra. A ordem de grandeza é plausível, porque o filtro só pesa nos pixels que recebem sombra do sol. Mesmo assim, o número não vale como prova. Isso é médio, não grave, e se resolve medindo de novo com o jogo do Diretor fechado.
2. **Só o sol sofre a mudança.** As linhas 142-143 trocam também o filtro das luzes pontuais, mas a única luz com sombra é o Sun de Game.tscn. As luzes de efeito (Vfx.cs:176) têm ShadowEnabled = false. Por isso não há custo escondido em tochas ou magias.
3. **Sombra do cenário: não vi.** Nenhuma folha mostra sombra de parede, árvore ou casa: as fotos de perto e da câmera são todas no gramado. Pelo que sei do motor, o filtro mais alto usa mais amostras com o mesmo raio, então a borda fica menos granulada sem ficar mais larga. Isso é suposição, não visto.
4. **O Ultra já usa SoftHigh.** A troca só iguala Médio e Alto ao que o Ultra já faz, sem efeito novo.

### Defeitos graves
Nenhum.

### Defeitos médios
- **M1. Mancha vermelha da bochecha de perfil não corrigida** (está desde a rodada 2).
  - Prova: vermelho p95 de perfil 0,0192, contra 0,0198 no rosto2 e 0,0132 no projeto; na folha 6, a linha rosto3 em perfil direito ainda mostra a mancha marrom-avermelhada; na folha 7 (Alto, perfil), ela aparece igual ao rosto2.
  - Sugestão: puxar o vermelho dessa região para o tom do projeto.
- **M2. Faixa escura ao lado do nariz em 3/4: corrigida pela metade.**
  - Prova: no meu recorte s7, ela está mais suave no rosto3, mas continua visível.
  - Parte dela é sombra da mecha, como diz o especialista, e essa parte vai ficar.
- **M3. Custo de GPU sem prova limpa.** Ver o risco 1.

### Defeitos leves
- **L1. Quadros não pareados na folha 8.**
  - SoftLow usa os quadros 0023/0033 e SoftHigh usa 0024/0034.
  - No 0033 do SoftLow a cabeça inteira fica escura, e no 0034 do SoftHigh fica clara. A folha 4 mostra a mesma escuridão no 0034 do Médio e no 0033 do Alto com SoftHigh, então a escuridão vem do ângulo e não do filtro.
  - Mesmo assim, quem olhar a folha 8 pode achar que o SoftHigh "clareou" o rosto. Ao mostrar ao Diretor, avisar ou parear os quadros.
- **L2. Linha do maxilar serrilhada de perfil.** Continua; vem da malha, como na rodada 2.

### Da rodada anterior
| Defeito | Estado |
|---|---|
| Pontilhado | Corrigido com SoftHigh, pendente do código |
| Emenda pele×pele (p95 35,2) | Corrigido (24,4) |
| Mecha rosada da sobrancelha | Corrigido (folha 6, ampliação: agora é cabelo) |
| Faixa escura em 3/4 | Pela metade |
| Vermelho de perfil | Não corrigido |
| Maxilar | Não (é da malha) |
| TAA | Descartado com razão (fantasma e nomes borrados) |

### O que está bom e não deve ser mexido
- O olhar e a sobrancelha de frente.
- O esqueleto, os pesos e os clipes intactos.
- A recusa do teste D: piorou a emenda de 2,3 para 5,7 e criou triângulos no maxilar.

### Ideias
- (Ideia) Medir o pontilhado do Médio contra o Médio com a sombra desligada, que é o piso real dele, em vez do Ultra.
- (Ideia) Uma foto só de sombra de parede e árvore em Lorencia, com SoftLow × SoftHigh, para fechar o risco 3.

### Não conferi
- Não rodei o jogo nem medi o custo eu mesmo (proibido nesta rodada).
- Não vi a sombra do cenário (falta foto).
- Não olhei as folhas 3, 5 e 9 a fundo: são de TAA, que foi descartado.
- Não testei máquina fraca.

### Só melhora com crédito
Nada; o maxilar serrilhado pediria uma malha nova da cabeça, o que está fora do escopo.

### Decisão do Diretor necessária
- Se o rosto3 entra no jogo (identidade visual).
- Se aceita sombra SoftHigh no Médio, ou prefere esse nível mais leve para máquina média.
