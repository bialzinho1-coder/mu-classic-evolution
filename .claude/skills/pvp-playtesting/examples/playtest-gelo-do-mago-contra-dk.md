# Exemplo trabalhado — plano de playtest: o Gelo do mago contra o Dark Knight

> **Plano de exemplo, não executado.** Mostra o método com dados reais do código (arquivo:linha conferido em 2026-12-09). As fichas dos personagens são **hipótese de exemplo**. Nenhum resultado abaixo foi medido; as previsões existem para serem conferidas.
>
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. Pergunta e hipótese

**Pergunta:** quanto o Gelo (1005) do Dark Wizard reduz o ritmo de ataque de um Dark Knight numa luta 1x1 no mundo aberto?

**O que o código diz:**
- Gelo: Energia 120, MP 38, dano próprio 10, recarga base 1.000 ms → 500 ms com Agilidade ≥ 50 (`P/SkillCatalog.cs:151`; `P/CombatFormulas.cs:212-213`).
- Em jogador, se o golpe tirou dano e não matou, e o alvo não resistiu pelo anel, aplica lentidão de 0,5 (`H/SkillService.cs:507,516`).
- A lentidão dura 1,5 s e não se reaplica antes de 4,5 s da anterior (`H/ActiveControlRegistry.cs:16-17,28-45`).
- Ela só aumenta a recarga do **ataque normal**: `recarga × 1,5` (`H/WorldPvpService.cs:66-67`); a validação de habilidade não lê lentidão (`H/SkillService.cs:63-165`). O movimento lento é só do cliente (H-11).
- Em monstro, o mesmo Gelo deixa lento por 10 s (`P/ClassicSkills.cs:131`): o PvP usa o teto de 1,5 s (#106).

**Previsão (cálculo, ficha do DK do exemplo de `pvp-balancing`: recarga 400 ms):**
- Sem Gelo: 2,5 ataques normais por segundo.
- Com Gelo acertando sempre que pode: a cada 4,5 s, 1,5 s a 600 ms e 3 s a 400 ms → `(1,5/0,6 + 3/0,4) / 4,5 ≈ 2,22` por segundo → **cerca de 11% menos ataques normais**.
- O Golpe Mortal e outras habilidades do DK **não** são afetados (previsão: 0% de mudança).
- Com o mago acertando o Gelo só parte das vezes (acerto PvP do mago: `3 × nível + 4 × Agi` contra a defesa PvP do DK, `P/ClassFormulas.cs:165-179`), a redução cai na mesma proporção.

**Critério:** a hipótese "o Gelo reduz ~11% dos ataques normais e 0% das habilidades" se confirma se a medida ficar dentro da margem das contagens (ver §5).

## 2. Tipo de teste

1. **Simulação** (antes): Monte Carlo de 10.000 lutas com as funções de `P/` e a ordem de `HitAsync` (`references/fundamentos.md` §2), para ter a distribuição de TTK com e sem Gelo.
2. **Playtest com pessoas** (2 clientes, mais 1 observador): confere o ritmo real do cliente, a leitura do efeito ("Lento" no HUD, mensagem no chat) e a percepção.
3. Não é teste de carga.

## 3. Composição e cenário (hipótese de exemplo)

| Papel | Classe | Ficha |
|---|---|---|
| Atacante controlado | Dark Knight nível 200 | For 800 / Agi 400 / Vit 500 / Ene 100; arma de dano médio 150; peças com 300 de defesa |
| Lançador | Dark Wizard nível 200 | Energia suficiente para o Gelo; Agilidade ≥ 50; ficha declarada no plano |
| Observador | qualquer | cronômetro, contagem de mensagens |

Mapa: campo de Lorencia fora da área segura (`P/PkRules.cs:27,34-41`). Distância inicial: dentro do alcance do DK (35) e do Gelo (70) (`H/MonsterWorld.cs:9-10`). Contas e personagens de teste conforme `testes-automatizados`.

## 4. Roteiro de rodadas (uma variável por vez)

| Rodada | DK faz | DW faz | Lutas | O que muda |
|---|---|---|---|---|
| R1 base | Só ataque normal, sem parar | Fica parado, sem Gelo | 5 | — |
| R2 | Só ataque normal | Gelo sempre que a recarga deixa | 5 | Gelo |
| R3 | Só Golpe Mortal | Gelo sempre que pode | 5 | Habilidade em vez do ataque |
| R4 | Só ataque normal | Gelo; DK com Anel de Gelo (#114) | 5 | Resistência |

Cada luta: 30 s cronometrados ou até cair; renascer e repor SD na cidade entre lutas (o SD só recarrega lá, #105).

## 5. O que observar e coletar

| Medida | Como | Fonte no jogo |
|---|---|---|
| Ataques normais aceitos por segundo | Contar as linhas "acertou/esquivou" do DK em 30 s | Resposta do servidor (`H/WorldPvpService.cs:100,141`) |
| Ataques recusados por recarga | Contar "Aguarde o cooldown de ataque." | `H/WorldPvpService.cs:68` |
| Gelos que aplicaram lentidão | Contar "O Gelo te deixou lento!" no DK | `H/SkillService.cs:517` |
| Tempo com "Lento" no HUD | Observador, cronômetro | `H/MonsterService.cs:74` |
| Dano no SD e no HP | Mensagens "−N SD, −N HP" | `H/WorldPvpService.cs:128-130` |
| Percepção | Uma frase de cada jogador por rodada | — |

Margem: em 5 lutas de 30 s há cerca de 375 ataques normais na R1; uma diferença de 11% (~40 ataques) é maior que o ruído de contagem esperado, mas a leitura só vale se o ritmo do cliente não for o gargalo (comparar R1 com os 2,5/s teóricos primeiro).

## 6. Como o resultado vira encaminhamento

| Resultado possível | Leitura | Encaminhamento |
|---|---|---|
| R1 bem abaixo de 2,5/s | O cliente, não o servidor, limita o ritmo | Registrar; refazer previsões com o ritmo medido (`pvp-balancing`) |
| R2 ≈ −11% e R3 ≈ 0% | Código conforme a regra | Nada a corrigir; o efeito é dado para `pvp-balancing` |
| R3 mostra redução | Comportamento diferente do código lido | Investigar como defeito, com teste que falha antes (`testes-automatizados`) |
| Jogadores dizem que o DK "fica preso" | Travamento só no cliente (H-11) | Achado de autoridade para `server-authority-anticheat`; decisão do Diretor |
| R4 sem diferença de R2 | Anel de Gelo não resistiu | Conferir `H/SkillService.cs:516` e a resistência do anel; se o código diverge do aprovado (#114), defeito |
| Equipe acha o Gelo fraco ou forte | Percepção | Ficha de opções em `pvp-balancing` → `decisao-estrategica`; nunca mudar número direto |

## 7. O que o plano não verifica

Massa (o Gelo é de alvo único no PvP), latência acima da rede local, lentidão de movimento no servidor (não existe, H-11), interação com Flecha de Gelo (tipo diferente: se soma).
