# DEC-209 — Alcance dos golpes: o que fazer quando a lâmina não chega ao corpo do monstro

| Campo | Valor |
|---|---|
| **Identificador** | DEC-209 |
| **Título** | Golpes corpo a corpo cuja lâmina não chega ao corpo do monstro: aceitar, aproximar o herói ou alongar o golpe |
| **Status** | APROVADA (alternativa A, por enquanto) |
| **Data** | 2026-12-10 (da proposta) · 2026-12-10 (da decisão) |
| **Substitui / substituída por** | — |

## Contexto

A Bancada de Animação (#204, entregas #205, #206 e #208) passou a medir a trajetória da lâmina e a distância dela ao alvo no instante do acerto. O jogo decide o acerto pela **distância do herói ao centro do monstro**, no servidor; a lâmina não participa da regra.

O que o código do jogo diz hoje:

- O herói que persegue para a **2,0 m do centro** do monstro (`AttackRange` 2,4 − `ChaseSlack` 0,4, `Client/Scripts/Game.cs`). Se o monstro já está dentro de 2,4 m, bate dali mesmo.
- O servidor aceita o golpe até 4,2 m (`PlayerReach.Melee` 35 × 0,12 m).
- A cápsula do monstro serve só para o clique; o herói não colide com ela (#132).
- No acerto do ataque normal aparecem o número do dano e um leve tremor do monstro; não há efeito de impacto.

O que a bancada mediu (herói do jogo, armas 903 e 904, herói de frente para o alvo):

- Com o herói a 2,0 m, a ponta da lâmina avança de 1,34 a 1,73 m conforme o golpe.
- Contra o **corpo** de cada monstro de Lorencia (cilindro tirado da malha: raio que contém 90% dos vértices, altura real, voo somado no voador), de 19 golpes medidos encostam: 1 (Lich, Hound), 2 (Spider), 4 (Skeleton Warrior), 5 (Bull Fighter, Elite Bull Fighter), 9 (Budge Dragon), 14 (Giant).
- Os golpes básicos de uma mão e de duas armas só encostam no corpo do Budge Dragon e do Giant: 75 dos 290 monstros de Lorencia.
- Os casos mais distantes: a espada esquerda do golpe de duas armas (0,44 a 0,76 m de um alvo de raio 0,5) e o primeiro golpe de duas mãos (0,29 m). Os básicos de uma mão passam a cerca de 0,08 m de um alvo de raio 0,5.
- A 2,4 m quase nada encosta, fora do Giant.

Limites da medida: é só da bancada; **nada foi visto dentro do jogo**. O corpo é um cilindro aproximado, no primeiro quadro do Idle do monstro. Não foi conferida a escala com que o Godot importa o modelo do monstro. Na câmera do jogo, alta e afastada, a folga pode não ser perceptível: isso não foi medido.

Como é no original: **Hipótese**, sem fonte conferida — o acerto também é por distância e a lâmina não precisa tocar o monstro.

## Problema

A lâmina, na maioria dos golpes e contra a maioria dos monstros, não chega ao corpo do alvo no instante do acerto. Isso deve ser aceito, ou o jogo deve mudar para a lâmina chegar?

## Alternativas

### A — Aceitar como está e pôr o efeito de impacto no corpo do monstro

Nada muda na distância nem na animação. Quando o efeito de impacto entrar no jogo, ele nasce no corpo do monstro, no ponto mais próximo da lâmina.

- **Prós:** nenhuma mudança de jogabilidade; nenhum código de combate tocado; o olho lê o impacto onde ele aparece; é como a regra do jogo já funciona.
- **Contras:** de lado e de perto a lâmina passa no ar; a bancada continua marcando as duas lâminas como "fora" em todo golpe, até o valor esperado do perfil ser revisto.

### B — O herói para mais perto

Mudar os números do cliente para o herói parar a menos de 2,0 m.

- **Prós:** uma mudança pequena de código; vale para todos os golpes de uma vez; o servidor já aceita.
- **Contras:** muda o posicionamento do combate para todas as classes corpo a corpo e o PvP; com monstro largo (Giant, Spider) o herói entra no corpo; um número só não serve para monstro fino e largo ao mesmo tempo; precisa de teste no jogo.

### C — Medir a distância até a borda do monstro

O herói para a uma distância fixa da borda (centro − raio do monstro), não do centro.

- **Prós:** serve para monstro fino e largo; é a solução mais coerente com o que se vê.
- **Contras:** mexe na perseguição do cliente e pede conferir a regra do servidor por monstro; precisa de um raio de corpo confiável por monstro (o de hoje é o do clique); mais código e mais teste que a B.

### D — Alongar os golpes na animação

Refazer os golpes com passo ou inclinação à frente, para a lâmina chegar a 2,0 m.

- **Prós:** não muda regra nem distância.
- **Contras:** cerca de vinte clipes a refazer; trabalho de arte antes de terminar as mecânicas (contra a ordem combinada); o herói vai ser refeito; a espada esquerda do golpe duplo continuaria sendo o caso mais difícil.

## Recomendação técnica

O Game Director recomenda **A, por enquanto**, e reavaliar depois de ver o golpe dentro do jogo (validação no Godot, Entrega 4 do plano #204). Motivo: a medida é só da bancada, com um cilindro aproximado; mudar a distância do combate de todas as classes com base nisso seria decidir sem ver. Os dois casos mais distantes (espada esquerda do golpe duplo e primeiro golpe de duas mãos) ficam anotados como itens de animação para quando o herói for refeito.

O QA não opinou sobre a escolha; conferiu a tabela de monstros e pediu a separação entre cápsula do clique e corpo, que foi feita. Recomendação não é aprovação.

## Impactos

- **No jogo** (o que muda para o jogador): na A, nada agora; o efeito de impacto, quando entrar, aparece no corpo do monstro. Na B e na C, o herói luta mais perto. Na D, os golpes mudam de desenho.
- **No código** (sistemas e arquivos): A — nenhum. B — constantes em `Client/Scripts/Game.cs`. C — perseguição do cliente, tabela de raio por monstro e conferência no servidor. D — clipes do herói.
- **Em decisões aprovadas** (quais são revistas, ou nenhuma): A — nenhuma. B e C — tocam a #132 (folga da perseguição). D — nenhuma, mas adianta trabalho visual.
- **Em custo e prazo:** A — zero. B — pequeno, mais teste ao vivo. C — médio. D — grande. Nenhuma usa crédito pago.

## Consequências de não decidir agora

Nada fica parado: a validação no Godot segue. A bancada continua marcando duas medidas "fora" em cada golpe, e o ciclo de melhoria não tenta corrigi-las, porque não são dele. Por padrão, vale o que o jogo já faz (equivalente à A, sem o efeito de impacto).

## Decisão do Diretor

> 2026-12-10, perguntado "Aceitas a alternativa A (manter o alcance dos golpes como está) por enquanto?" (opções "Sim, A por enquanto", "Decido depois de ver no jogo", ou B, C, D): "Sim, A por enquanto". Aprovada a alternativa **A**, por enquanto: nada muda na distância do combate nem nas animações; o efeito de impacto, quando entrar no jogo, nasce no corpo do monstro. A escolha será reavaliada depois de o golpe ser visto dentro do jogo.
