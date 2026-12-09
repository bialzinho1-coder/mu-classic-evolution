# Conferência do Crítico: armas e escudos equipados no Dark Knight (2026-12-09)

Material conferido:
- `C:\tmp\armas_jogo\DESENHO.md` e `C:\tmp\armas_jogo\diff.txt`;
- `Client\Assets\Models\Armas\aparencia.json`;
- as provas desta pasta (`medidas.txt`, `folha_armas.jpg`, `folha_escudos.jpg`, `lancas_A_B.jpg`, as tiras em `filmes\`, `classes\`, `relato_*.txt`);
- `ClassicSkills.cs` (quais habilidades o cavaleiro tem com cada arma).

Sem Godot e sem Blender. Os números abaixo são do `medidas.txt` do implementador, que reli contra as tiras. Não refiz as medidas no jogo.

Palavras do Diretor: "E a parte de colocar os novos armas no jogo já foi feito?". Regras que valem: em pé, normal como no MU; arma para o chão com uma mão ou com escudo; espadão de duas mãos em pé; braço perto do corpo; conferir punho, pegada e mãos no cabo.

## Veredito

- **(a) Entrar no cliente real como etapa provisória: REPROVADO como está.** Passa a APROVADO COM RESSALVAS se três coisas mudarem antes:
  - o golpe ao ser atingido (Hit) e as habilidades de uma mão deixarem de tocar o clipe de uma mão com o espadão e com as lanças;
  - o escudo parar de virar tábua na corrida e nos golpes;
  - um filme do Golpe Furioso com o 904 e com a lança provar a troca.
  Parado, andando e correndo, com as 8 armas, a ideia está boa e funciona.
- **(b) Mostrar ao Diretor:** só como consulta, não como entrega. Dá para mostrar `folha_armas.jpg`, `lancas_A_B.jpg` (para ele escolher A ou B) e `folha_escudos.jpg` (parado). Os filmes de corrida com escudo e de habilidade com o 904 não devem ir antes da correção.

## 1. Parado, andando e correndo

- **Espadas de uma mão (901, 902, 903) e o machado (45):** parece gente segurando a arma. A lâmina fica para o chão, à frente e de lado, com o braço perto do corpo, como mandam as regras (`folha_armas.jpg`). Com o 903 andando e correndo, a ponta fica no mínimo a 4,8 cm do chão (`escudo_correndo`) e não atravessa a perna.
  - Não há medida de corrida do 901 nem do 902: o 902 é mais longo, e na foto de perto a ponta chega ao tornozelo.
- **Espadão 904:** a postura 2H aprovada continua certa (`folha_armas.jpg`; `904_parado`, `904_andando` e `embalo_904` sem a mão esquerda solta e com a ponta a +2,5 m).
  - O cabo curto põe a guarda na altura do queixo. De perto ela tapa o queixo; na câmera do jogo passa.
- **Lanças em A (2H):** a ponta fica no alto, a mão esquerda no cabo em 100% dos quadros e o pé da haste a 0,32–0,48 m do chão. Ver o item 3.
- **Escudo parado:** crível nos 14 (`folha_escudos.jpg`), em pé no antebraço e sem atravessar o corpo.
- **Escudo correndo: deitado como tábua.** Em `filmes\escudo_correndo.jpg`, quadros 0,30, 0,93, 1,07, 1,23, 1,70 e 1,83 s, o escudo do Dragão fica na horizontal, à frente do peito, batendo junto com o antebraço. É a postura de uma mão sem escudo: o antebraço dobra a 90° na corrida e o escudo vai junto.
- **Escudo nos golpes:** em `filmes\escudo_golpes.jpg`, aos 0,27 s (Attack), o escudo vira uma bandeja na horizontal acima da cabeça. De 2,83 a 3,10 s (Defesa) ele fica de lado, como uma lâmina fina ao lado da cabeça: a habilidade de escudo não põe o escudo na frente do corpo.

## 2. O espadão 904 nos golpes e nas habilidades

- **Golpes normais (Attack2H e Attack2H2):** convencem (`filmes\904_golpes.jpg`). O Attack desce até 1,4 cm do chão sem atravessar, e o Attack2 varre na horizontal com as duas mãos.
- **Hit (receber golpe): grave e não listado pelo implementador.**
  - O Hit fica sempre no clipe de base. Em `medidas.txt` (`lanca_machado/904_golpes`), o Hit põe a ponta a -0,157 m e solta a mão esquerda em 80% dos quadros. O Attack seguinte começa com a ponta a -0,145 m.
  - Em combate o herói apanha toda hora: com o espadão, cada pancada que ele leva vira uma lâmina enfiada no chão.
- **Quais habilidades o cavaleiro realmente tem com o 904** (`ClassicSkills.cs`, linhas 222–223): o Corte (golpe da arma, com versão 2H, bom) e as quatro da classe, Golpe Giratório (SkillSpin), Fortaleza (Buff), Golpe Mortal (SkillDeathStab) e Golpe Furioso (SkillRage). A Defesa pede escudo, que o 904 não deixa usar.
  - SkillUp, SkillDown, SkillThrust e SkillCyclone não aparecem com o 904: são golpes de outras armas. A pior medida (SkillUp, -0,26 m) não chega ao jogador.
- **Das que aparecem, da pior para a menos ruim:**
  1. **Golpe Furioso.** Ponta a -0,167 m e mão esquerda solta em 99% dos quadros. Em `filmes\904_SkillRage.jpg`, de 0,60 a 1,23 s o espadão fica cravado no chão, segurado por uma mão só. Com a lança é igual (`25_furioso.jpg`, 0,93 a 1,30 s; -0,16 m). É a habilidade-assinatura do cavaleiro.
  2. **Fortaleza (Buff).** -0,105 m, 98% solta, com o espadão girado numa mão.
  3. **Golpe Mortal.** -0,094 m, 98% solta.
  4. **Golpe Giratório.** -0,073 m, 98% solta. O giro de uma mão com o espadão lê quase como o MU; é o menos ruim.
- **Entrar assim provisoriamente? Não para as quatro.**
  - O Furioso e o Hit precisam ser trocados antes. A troca é só de dados: no `aparencia.json`, na postura "2H", mandar SkillRage e SkillDeathStab para Attack2H e Attack2H2, Hit para Idle2H, e SkillSpin e Buff para o que for menos ruim, até existirem as versões 2H.
  - Vale para as lanças, que usam a mesma postura.
  - Com isso, entrar é aceitável.

## 3. Lanças: A (2H) contra B (uma mão)

- **A é muito melhor.**
  - Em B a ponta fica enterrada parado (-0,20 a -0,31 m), andando (até -0,40 m) e em todos os golpes, e a mão esquerda solta em 100% (`lancas_A_B.jpg`, linha B).
  - Em A não há nada no chão, menos o Furioso.
- **A lê como lança?**
  - **Parado e correndo:** sim. Lança em pé na frente do corpo, como guarda de portão, e na diagonal correndo.
  - **Empalar 2H:** a estocada na horizontal lê muito bem como lança.
  - **Attack e Attack2 (cortes de espadão):** um corte de cima para baixo e uma varrida com a lança ficam estranhos, mas não quebrados. Serve como provisório.
- **Ressalvas:**
  - a Lança Leve (25) e a Lança (26) usam o mesmo modelo;
  - Giratório, Fortaleza e Mortal com a lança não foram filmados.

## 4. Troca de arma andando, com mistura de 0,15 s

- **Não há salto de pose:** o maior salto caiu de 102° para 34°, igual aos passos normais.
- **Mas a arma passa pelo caminho, e isso se vê:**
  - em `filmes\troca_andando.jpg`, aos 1,37 s o 903 aparece na horizontal à frente;
  - aos 2,20 s a lança atravessa na horizontal;
  - aos 3,57 s o 904 também atravessa na horizontal;
  - nesse trecho a ponta chegou a -0,236 m, com a mão esquerda solta em 53%.
- É rápido (cerca de 0,15 s) e só acontece na troca de arma, que é rara. Leve.
- **Troca no meio do golpe:** salto de 59°. Aceitável.

## 5. Ligação provisória item → modelo

- **Arma inicial mais vistosa que a de tier mais alto.** A Lâmina do Recruta (901) tem guarda vermelha e dourada, com joia; a Lâmina do Cavaleiro Negro (903) é cinza e simples (`folha_armas.jpg`). O Diretor deve estranhar.
- **Escudos repetidos com nomes que pedem formas diferentes:**
  - Escudo Pequeno (3000) e Escudo Redondo Grande (3010) usam o mesmo modelo e o mesmo tamanho;
  - Escudo Pipa (3002) e Escudo Torre (3008) também, e a pipa aparece como torre.
- **Nomes que não batem com o desenho:**
  - o Escudo de Ferro (15) é de madeira com cruz;
  - o Broquel (3004), escudo pequeno, aparece como um medalhão de leão grande.
- Para uma ligação provisória serve, mas vale avisar o Diretor.

## 6. O que não foi provado e pode dar errado

- **Online:** tudo foi filmado offline.
- **Outros jogadores:** o servidor não manda o equipamento deles, então seguem com a espada do arquivo e os clipes de base. No PvP o adversário de espadão aparece com a espada curta. Não é regressão, mas o Diretor deve saber.
- **Corrida com o 901 e o 902:** não medida.
- **Lança com Giratório, Fortaleza e Mortal:** não filmada.
- **Death com o 904 e com a lança:** fica na base, então espadão de uma mão caindo. Não filmado.
- **Elmo e sets:** nenhum filme com o set Bronze e escudo ou espadão; pode haver ombreira ou manopla atravessando o cabo e o escudo.
- **Custo:** sem pré-carga, a primeira troca para cada modelo engasga 86–130 ms (alvo de 50 ms). Com a pré-carga ao entrar na mochila fica em 4–30 ms, mas o item entrar na mochila custa um quadro de 37 ms. Numa máquina fraca não foi medido.
- **Mago e elfa:** iguais (`classes\`). Magic Gladiator e Dark Lord não foram vistos (usam outros modelos, fora do caminho).

## Defeitos

**Graves:**
1. **O Golpe Furioso (e o Mortal e a Fortaleza) com o espadão e com a lança põe a lâmina no chão, segurada por uma mão.** `filmes\904_SkillRage.jpg` de 0,60 a 1,23 s; `filmes\25_furioso.jpg` de 0,93 a 1,30 s; `medidas.txt`. Sugestão: trocar os clipes na postura "2H" do `aparencia.json`.
2. **O Hit com o espadão e com a lança põe a ponta a -0,157 m e solta a mão esquerda**, a cada pancada recebida. `medidas.txt`, linha `lanca_machado/904_golpes Hit`. Não está na lista do implementador. Sugestão: na postura 2H, Hit → Idle2H até existir um Hit2H.
3. **O escudo vira tábua na corrida e bandeja no Attack.** `filmes\escudo_correndo.jpg` (0,30, 0,93, 1,07, 1,23, 1,70, 1,83 s) e `filmes\escudo_golpes.jpg` (0,27 s). Ideia: virar o encaixe para que a face do escudo aponte para fora do antebraço (normal no eixo lateral, comprimento ao longo do antebraço). Assim ele fica de pé ao lado do corpo quando o antebraço dobra. Precisa ser filmado. A solução certa é uma postura de escudo.

**Médios:**
- A Defesa com escudo deixa o escudo de lado, sem proteger nada (`escudo_golpes.jpg`, 2,83–3,10 s).
- Arma inicial (901) mais vistosa que a 903.
- Escudos repetidos com nomes de forma diferente (3000/3010, 3002/3008).
- Sem medida de corrida do 901 e do 902.
- Lança com Giratório, Fortaleza e Mortal não filmada.

**Leves:**
- A arma passa na horizontal durante a troca andando (`troca_andando.jpg`, 1,37, 2,20 e 3,57 s).
- O cabo curto do 904 põe a guarda no queixo de perto.
- Engasgo da primeira troca sem pré-carga (86–130 ms).
- 25 e 26 com o mesmo modelo.
- A Lança Leve e a Lança com Attack e Attack2 de espadão.

## O que está bom e não deve ser mexido

- Trocar a malha do próprio nó `_sword`, o que mantém o rastro e o ponto do golpe exatos (0,0 m).
- A biblioteca de animação própria do herói: os outros jogadores seguem na base.
- As lanças em 2H (opção A).
- O 904 parado, andando, correndo e nos dois golpes normais.
- O glb e o `pegadas.json` intactos.

## Não conferi

Não abri o jogo nem refiz as medidas. Também não vi o online, os sets, a máquina fraca, a Death com 2H, as lanças com as habilidades da classe nem a corrida do 901 e do 902.

## Decisão do Diretor necessária

- Lança em A (2H, em pé) ou B.
- Se aceita o provisório com os clipes de espadão para as habilidades e para o Hit.
- A ligação dos escudos repetidos e da arma inicial vistosa.

---

## Rodada 2 (2026-12-09): reconferência dos três graves

**VEREDITO GERAL: REPROVADO para entrar no cliente sem o Diretor saber; pode ir a ele como pedido de aceite.**
- O código está pronto e não mexe em quem não usa arma de duas mãos.
- Sobra um grave: Fortaleza e Giratório com espadão/lança 2H, em clipe de uma mão. Ele não se resolve com dados nem com código; só com clipe novo.
- Pela régua do projeto, grave volta para a equipe. Aceitar esse grave como pendência de animação é decisão que só o Diretor pode tomar.
- Se ele aceitar, o resto entra com ressalvas. Nada mais bloqueia.

### O que conferi
- **Medidas e relatos:** medidas_rodada2.txt e relato_r2_golpesdepois904.txt.
- **Folhas:** golpes_904_antes_depois.jpg (todas as linhas) e escudo_antes_depois.jpg (3000, 3001 e 3008, antes e depois).
- **Código:** o diff inteiro (C:\tmp\armas_jogo\diff.txt, 5 arquivos) e o aparencia.json da cópia de teste C:\tmp\mu178 (posturas "2H" e "Dual").
- **Chamadas de Hit e IsAction:** Game.cs:164, 350, 1490 e 1526.

### 1. Estado de cada grave
- **G1 (habilidades de uma mão com 2H): pela metade.**
  - **Furioso, corrigido.** Ponta −0,167 → +0,016 m, mão esquerda solta 100% → 0%. Na folha, o golpe é feito por cima com as duas mãos. O efeito ficou +17 ms após o pico.
  - **Mortal, corrigido.** Ponta +0,761 m, mão solta 0%.
  - **Fortaleza, não corrigido.** Continua no Buff de uma mão: ponta −0,079 m (8 cm dentro do chão no início), mão solta 100%. Na folha 904 fortaleza depois, o espadão sobe numa mão só.
  - **Giratório, não corrigido.** Ponta −0,026 m (raspa, quase não se vê na grama), mão solta 100%.
  - A recusa do Idle2H na Fortaleza foi correta: na folha "alternativa", não se lê como habilidade.
- **G2 (Hit em 2H): corrigido na arma, mas com defeito novo.**
  - A ponta foi para +2,6 m e a mão para 0% solta.
  - Na folha 904 hit depois, porém, o herói não reage ao dano: é o parado (0,99°), e fica só o número vermelho.
  - Classifico como **médio**: ninguém vê erro, vê falta. O grave antigo (lâmina no chão) era pior.
  - A Morte com 2H não atravessa o chão (+0,23 m); a arma vai numa mão na queda. **Médio.**
- **G3 (escudo deitado): corrigido na corrida, pela metade no conjunto.**
  - Escudo deitado na corrida: 58/122 → 0/122. Vi na folha: os três escudos ficam em pé correndo.
  - Attack2 piorou: deitado 5 → 19/47. Na folha 3008, coluna Attack2, o escudo torre aparece atravessado.
  - Defesa continua de lado (9/59).
  - A explicação do especialista confere: a face já apontava para fora; o comprimento seguia o antebraço.

### 2. O que bloqueia e o que é ressalva
- **Bloqueia, salvo aceite explícito do Diretor:**
  - Fortaleza e Giratório com 2H, numa mão e com a ponta no chão. Isso contraria a postura de espadão aprovada por ele em 07/12 ("em pé, duas mãos").
  - Só sai com clipes novos (Buff2H, SkillSpin2H).
- **Ressalvas, com aviso ao Diretor:**
  - Hit sem reação;
  - Morte numa mão;
  - escudo parado inclinado;
  - Attack2 com escudo atravessado;
  - Defesa de lado;
  - Empalar 130 ms atrasado.
- **No código:** nada bloqueia (item 4).

### 3. ShieldTilt 45 contra 0
**Melhor no conjunto, mas não para todo escudo.**
- **A favor do 45:**
  - Correndo é onde o herói passa o tempo em movimento, e lá o 45 tira 48% de quadros feios.
  - No redondo 3000 a inclinação parada não se vê, porque ele é simétrico.
  - No pipa 3001 parado, a inclinação se lê como escudo pendurado, aceitável.
- **Contra o 45:**
  - No torre 3008 parado, o escudo fica na diagonal, de quina. É a pose que mais aparece na cidade e na tela de personagem.
  - O Attack2 piora.
- **Sugestões (o Director decide):**
  - (a) inclinação por escudo no aparencia.json: redondo 45, pipa 45, torre menor;
  - (b) medir 20° e 30°, porque a busca só testou 0, ±45 e 90.
- Com 45 ou com 0, a Defesa só se resolve com pose própria de braço.

### 4. Revisão do diff
- **TimingClip preserva o comportamento da #186 fora da postura 2H.**
  - Com postura vazia (espada comum, as 4 armas sem postura), devolve o próprio nome: as 4 chamadas ficam idênticas às de antes (Game.Skills.cs:465, 782 e 834; Game.cs:1463).
  - Na postura Dual, todo nome é igual ao clipe de origem sem o sufixo (AttackDual2 → Attack2): também idêntico ao de antes.
  - Na postura 2H, só SkillRage e SkillDeathStab mudam de nome de tempo. O Hit vira "Idle", mas o Hit não passa por essas chamadas.
- **Mago e elfa:** o _gear só nasce para o modelo do cavaleiro (Game.cs:256). Para os outros, TimingClip devolve o nome, e ApplyWeaponVisuals faz o mesmo que a linha antiga. Sem mudança.
- **Outros jogadores:** o OtherPlayer não está no diff. A troca de clipes é feita numa biblioteca própria do herói.
  - Risco leve: a linha 156 muda o LoopMode no recurso compartilhado (por exemplo, Attack2H → None). Hoje grava o valor que ele já tem, mas uma postura futura que ponha um clipe de laço atrás de um nome de uma vez só, sem passar pela cópia, mudaria os outros jogadores.
  - Sugestão: sempre trabalhar numa cópia quando o modo muda.
- **Leve, Hit de 6 s:** o Hit fica 6 s como "Hit"; nesse tempo a linha 350 não toca outro Hit. Hoje não trava nada (confere com Game.cs:1526), mas qualquer regra futura que espere "Idle" fica cega por 6 s. Sugestão: Hit 2H com o comprimento do Hit de base.
- **Leve, relato:** o relato das rodadas mostra "?" no clipe por trás de SkillDeathStab e Hit. É do ajudante de teste (o Hit é cópia); as medidas do Mortal confirmam o Attack2H2. Não é defeito do cliente.

### Defeitos
- **GRAVE**
  - **G1-resto:** Fortaleza e Giratório com espadão/lança. Prova: 904 −0,079 / −0,026 m, mão solta 100%; folha 904 fortaleza depois. Sugestão: clipes Buff2H e SkillSpin2H, que é animação nova. Até lá, só com aceite do Diretor.
- **MÉDIOS**
  - **M1, Hit sem reação em 2H.** Sugestão: um Hit2H curto, que é animação nova.
  - **M2, Morte numa mão.**
  - **M3, escudo torre parado na diagonal e Attack2 atravessado (19/47).** Sugestão: item 3.
  - **M4, Empalar 2H com o efeito ~130 ms depois de a estocada parar.** Vem da rodada 1. Sugestão: dar ao SkillImpale2H o próprio instante e não o do SkillImpale. O TimingClip de hoje devolve SkillImpale para ele.
  - **M5, Defesa com o escudo de lado.** Pede pose própria de braço.
- **LEVES**
  - LoopMode no recurso compartilhado (item 4);
  - Hit de 6 s;
  - ponta −0,236 m no 1º quadro da troca para o 904 (um quadro, dentro da mistura).

### Da rodada anterior
| Defeito | Estado |
|---|---|
| G1 | Pela metade (Furioso e Mortal sim; Fortaleza e Giratório não) |
| G2 | Corrigido na arma; virou M1 |
| G3 | Corrigido na corrida; pela metade no Attack2 e na Defesa |
| Mistura da troca | Corrigida (0,10 s, 1 quadro deitado por troca) |
| Primeiro uso lento | Corrigido com a pré-carga (3–23 ms) |
| Corrida 901/902 | Sem contato com o chão nem com o pé: corrigido |

### O que está bom e não deve ser mexido
- Furioso e Mortal em 2H.
- O TimingClip: a ideia de pedir o tempo pelo clipe de origem está certa e é segura.
- A pré-carga.
- A mistura de 0,10 s.
- O escudo na corrida.

### Ideias
- (Ideia) Enquanto não há Buff2H, a Fortaleza com espadão poderia tocar o SkillSlash2H só até o alto do arco, segurando a pose, como "erguer a arma", que é o gesto do MU. Precisa ser medido.
- (Ideia) Inclinação do escudo como dado por modelo de escudo, junto da tabela.

### Não conferi
- Não rodei o jogo (proibido) nem os filmes mp4. Vi as tiras.
- Não vi as folhas das lanças (golpes_25) nem as de troca.
- Não medi eu mesmo a ponta e a mão: são números do especialista, conferidos contra as folhas.

### Só melhora com crédito
Nada. Os clipes que faltam (Buff2H, SkillSpin2H, Hit2H, Death2H, Defesa com escudo) são trabalho de animação no Blender, sem gasto de crédito.

### Decisão do Diretor necessária
1. Se aceita o espadão/lança entrar com Fortaleza e Giratório numa mão até virem os clipes 2H.
2. Se aceita o Hit sem reação até vir um Hit2H.
3. Se aceita o escudo inclinado parado, em especial o torre.

---

## Rodada 3 (2026-12-09): clipes 2H novos, tempo do Empalar e inclinação do escudo

**VEREDITO GERAL: APROVADO COM RESSALVAS.** Pode ir ao Diretor e entrar no jogo dele, com três condições:
- **(a)** Código e hero_knight_2h.glb entram juntos. Sem o glb, a tabela cai limpa nos clipes de base, mas os graves da rodada 2 voltam: Fortaleza e Giratório numa mão, Hit sem reação (tomada projeto904).
- **(b)** Uma tomada na cópia de teste com o glb novo no lugar do glb, lido como o jogo lê, antes de copiar para o projeto. Nesta rodada os clipes entraram só na memória (AjudanteArmas.AddClipsFrom).
- **(c)** O glb 2H foi feito sobre o glb com o rosto3 (6358ecad). Se o Diretor recusar o rosto3, o glb 2H tem de ser refeito sobre o rosto escolhido. O gerar_2h.py só acrescenta, então isso é barato.

### O que conferi com as minhas ferramentas
- **glb novo:**
  - md5 ca03aa6152ca086e2c5ca574775ea1a4. O do projeto continua 6358ecad1641d9292b1d6e0988b9f72c e o pegadas.json continua ecbbf852…, intocados.
  - O meu cmp.py, projeto × glb 2H, deu nós 77/77, skin igual (diferença 0) e todas as malhas com diferença 0, inclusive as 2 primitivas do rosto.
  - O iguais.py deu os 30 clipes antigos "iguais".
- **bracos.py nos 4 clipes novos** (minha saída: C:\tmp\critico_rosto\r3\bracos_2h_meu.txt):
  - Confere o que o especialista declarou: SkillSpin2H com o antebraço esquerdo entrando até 5,3 cm (3,3 além do limite) nos quadros 19-24; o direito, 0,8 cm além nos quadros 6-9; Death2H com torção de −95,7 no quadro 21.
  - "Armadura 1 entra até 5,3 cm": rodei o Idle2H e o Attack2H do projeto e deram 5,4 cm. Igual ao já aprovado.
- **Servidor:** AnimationRules.cs e o Server/src da cópia de teste são idênticos aos do projeto (diff vazio, fora bin/obj).
- **Folhas e números:** golpes_904 e golpes_25 (todas as linhas), escudo_por_inclinacao.jpg, empalar2h_ponta_por_quadro.txt, contas_rodada3.txt. Recortei o Hit2H em resolução cheia (C:\tmp\critico_rosto\r3\hit2h_904.png).
- **Código:** o diff inteiro (Game.Weapons.cs, WeaponLooks.cs, Game.cs e Game.Skills.cs), comparado com AnimationRules.ImpactDelay e com o uso de _impactAtMs (Game.cs:969 e 1476).

### 1. Achados da rodada 2
| Achado | Estado | Prova |
|---|---|---|
| G1 Fortaleza com 2H | Resolvido | Folha 904/25: arma em pé, duas mãos, efeito com a arma no alto; ponta +2,56 m, solta 0% |
| G1 Giratório com 2H | Resolvido | Varrida baixa com as duas mãos; ponta +0,975 m; efeito +50 ms do pico (era −283 ms) |
| M1 Hit sem reação | Resolvido, reação discreta | Recorte hit2h_904: cabeça e tronco recuam e a lâmina balança entre 0,07 e 0,37 s. Dura 0,733 s, então o risco do "Hit de 6 s" deixou de existir com o glb novo (sem ele, volta) |
| M2 Morte numa mão | Resolvido | Death2H com as duas mãos até o fim; o espadão deita atravessado; o pé da lança fica +0,15 m acima do chão (era −0,04) |
| M4 Empalar 2H | Resolvido; o meu número da rodada 2 herdou o erro do especialista | Por quadro fora do jogo, a estocada vai de 0,233 a 0,300 s do clipe e fica parada até 0,6 s. O tempo antigo (0,32 × 0,9 = 0,288 s) caía no meio da estocada; o novo (0,37 → 0,333 s) cai com a ponta já à frente. No jogo, 0 ms da chegada. Na folha 904, o efeito aos 0,34 s com a lâmina estendida lê melhor que o de antes, aos 0,26 s, com a lâmina a meio caminho |
| Leve: LoopMode no recurso compartilhado | Resolvido | Agora usa uma cópia por (clipe, laço) (_copies); o recurso compartilhado nunca é escrito |
| M3 Escudo inclinado parado / Attack2 | Em parte, depende da escolha | Ver item 5 |
| M5 Defesa de lado | Não resolvido | Pede pose de braço própria; continua de lado nas 4 inclinações da folha |

### 2. Defeitos novos da rodada 3
- **Médio: SkillSpin2H com o antebraço dentro do corpo, 5,3 cm, nos quadros 19-24** (0,2 s, na aterrissagem do giro).
  - Na folha, o efeito azul cobre esse trecho (0,66 s), por isso não vi o braço atravessando.
  - Sugestão: abrir o cotovelo esquerdo nesses quadros, no gerador.
- **Leve:** Death2H com torção de −95,7 num quadro só.
- **Leve:** no Buff2H, a lâmina passa na frente do rosto no início (quadro 0,03 s).
- **Leve:** Game.cs:1463 agora repete a conta de AnimationRules.ImpactDelay em linha, em vez de chamá-la.
  - Conferi: é a mesma expressão (speed <= 0 ? 0 : len × fração / speed).
  - Mas, se a regra mudar em AnimationRules, esta linha não acompanha.
  - Sugestão: um ImpactDelay(len, speed, fração) no cliente, ou um comentário apontando a regra.

### 3. Segurança do código
- **Nenhuma regra de jogo no cliente.**
  - O único "IsTwoHanded" esconde o escudo na tela; quem recusa o equipamento continua sendo o servidor.
  - O servidor e o AnimationRules.cs estão intocados (conferido por diff).
- **O instante do dano não muda.** O _impactAtMs só segura a exibição do número e da barra de vida que o servidor já mandou (Game.cs:969, decisão #126).
  - Para quem não tem postura (espada comum, mago, elfa, outros jogadores), as 4 chamadas dão o mesmo valor de antes. Sem _gear ou sem troca, TimingOf é nulo, TimingClip devolve o nome e ImpactFraction é igual a AnimationRules.ImpactFractionOf(nome).
  - Na postura 2H, só os nomes trocados mudam: Furioso, Mortal, Fortaleza, Giratório e Empalar. E mudam para alinhar o número ao golpe visível.
- **Queda limpa:** para cada nome, o código pega o primeiro candidato que o modelo tem; se nenhum existe, fica o clipe de base, e o nome sai de _swapped e _sources. Sem os clipes, TimingClip devolve o próprio nome e o "tempos" não se aplica.
  - O Hit tem a lista ["Hit2H", "Idle2H"].
  - A tomada projeto904 confirma no jogo.
  - Única ressalva: cair limpo aqui quer dizer voltar aos graves da rodada 2 (condição a).
- **Outros jogadores:** o OtherPlayer não está no diff, a biblioteca do herói é própria e não há escrita em recurso compartilhado.

### 4. Veredito
- **Pode entrar no jogo do Diretor com ressalvas,** cumpridas as condições (a), (b) e (c).
- **Ressalvas a dizer a ele:**
  - Defesa com o escudo de lado;
  - Giratório 2H com o braço entrando no corpo 0,2 s, coberto pelo efeito;
  - Hit 2H discreto;
  - a inclinação do escudo, ainda sem valor gravado (fica 45 até ele escolher).

### 5. O que dizer e perguntar ao Diretor
- **Inclinação do escudo.** Na folha:
  - **30** tira o Attack2 atravessado (0%), deixa o parado quase reto (|u.y| 0,92) e devolve 22% de quadros deitados na corrida;
  - **45** zera a corrida, mas inclina o parado e atravessa o Attack2 (40%).
  - **Concordo com 30 para os três.** No redondo a diferença nem se vê. No torre, 20 fica mais alinhado parado, ao custo de 31% deitado correndo.
  - Pergunta a ele: "30 para todos, ou o torre mais reto?"
- **Lança A × B:** a A (2H, em pé) já está em uso e agora ganhou Fortaleza, Giratório, Hit e Morte de duas mãos. Isso só faz sentido se ele confirmar a A.
  - A B (uma mão) segue com ponta enterrada (rodada 1).
  - Pergunta: "a lança fica em duas mãos, em pé?"
- **Ligação item → modelo:** continua provisória e com os mesmos pontos da rodada 1:
  - Lâmina do Recruta (901) mais vistosa que a do Cavaleiro Negro (903);
  - 3000/3010 e 3002/3008 com o mesmo modelo;
  - Escudo de Ferro (15) de madeira;
  - Broquel (3004) grande.
  - Pergunta: "aceita assim até a lista final das armas?"
- **Rosto:** o glb 2H está apoiado no rosto3. A decisão do rosto vem antes (condição c).

### Não conferi
- Não rodei o jogo (proibido); não vi os mp4, só as tiras.
- Não vi a leitura de "inclinacao" direto do JSON: o código lê um número e cai em 45 se faltar, mas isso não foi filmado.
- Não vi o glb 2H carregado como arquivo.
- Não vi andar ou correr logo depois dos clipes novos.

### Só melhora com crédito
Nada. A Defesa com o escudo é pose de braço no gerador, sem crédito.

### Decisão do Diretor necessária
1. A inclinação do escudo.
2. A lança A.
3. A ligação item → modelo provisória.
4. O rosto3, do qual o glb 2H depende.
