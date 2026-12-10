# Exemplo trabalhado — o Combo do Blade Knight (#87) passado pelo filtro

> Mostra o **método** sobre uma mecânica que já existe e está aprovada (#87). **Não é veredito novo nem proposta de mudança.** O Combo é "como no original" (categoria B); o exemplo serve para treinar a leitura das dez perguntas com dados reais. Código conferido em 2026-12-09; `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `Host/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. O que existe

| Peça | Onde |
|---|---|
| Só o Dark Knight, depois da 4ª missão (Segredo da Pedra Escura, nível 220, 2.000.000 Zen) | `Persistence/QuestRules.cs:31-35,67` |
| Sequência: um golpe de arma (901–905), depois dois golpes de orbe diferentes (906–908), em 3 s | `QuestRules.cs:116-147` |
| Dano a mais no 3º golpe: `(Força × 1,5 + Agilidade + Energia) × 9,6` | `QuestRules.cs:149-154`; escala `ClassFormulas.cs:26` |
| O comentário do código diz que a fórmula é "conhecida da comunidade, não está na referência" | `QuestRules.cs:150` |
| Entra no ataque da habilidade, contra monstro **e** contra jogador | `Host/SkillService.cs:182-184`; alvo jogador `SkillService.cs:502-505` |
| No PvP, depois vêm SD (90%) e o teto de 40% do HP por golpe | `Host/WorldPvpService.cs:121-123`; `CombatFormulas.cs:202-205` |
| Estado do Combo em memória, por personagem | `Host/ComboRegistry.cs:5-18` |

## 2. Passos 1 a 3 (pesquisa, sistema, problema)

- **Original**: o Combo existe no MU clássico para o Blade Knight (decisão #87, referência OpenMU). A fórmula de dano é **Hipótese** no projeto (o próprio código avisa). Encaminhamento: `pesquisar-mecanica-mu` para confirmar a fórmula.
- **Problema que a mecânica resolve** (leitura, não decisão): dar ao DK uma recompensa de habilidade — acertar a ordem certa no tempo certo — depois da missão de nível 220.

## 3. Filtro

| # | Resposta | Evidência / o que falta |
|---|---|---|
| 1 Melhora o PvP? | **Não sei** | O Combo soma um termo grande ao golpe. Com símbolos: golpe de habilidade do DK ≈ (2F + W) × m, onde m é o multiplicador da habilidade (`SkillService.cs:180`); o Combo soma (1,5F + A + E) × 9,6. Para F na casa das centenas, o termo do Combo é várias vezes o golpe. No PvP, o SD e o teto de 40% cortam o excesso. Medir em `pvp-balancing`: quantos golpes de Combo batem no teto e quanto o TTK cai. |
| 2 Interação? | **Não** (neutro) | É mecânica individual. Justificativa possível: não precisa criar interação; é profundidade de classe. |
| 3 Competição significativa? | **Sim, indireta** | Dá ao DK uma janela de dano que o adversário pode punir (3 s com sequência previsível). Medir: confrontos DK × outros com e sem Combo. |
| 4 Simplicidade da progressão? | **Sim** | Vem de missão que já existe; não cria barra nem moeda (`QuestRules.cs:29-35`). |
| 5 Habilidade do jogador? | **Sim** | O resultado depende de ordem e tempo (`QuestRules.cs:131-147`). |
| 6 Equipamentos relevantes? | **Não sei** | O termo do Combo não usa a arma, só atributos. Um DK com Combo e arma fraca pode render mais que um sem Combo e +15. Ver `itemization-design` (curva de poder do item). |
| 7 Concentração de poder? | **Não sei** | O Combo é de uma classe só; se ele decidir o 1x1, vira concentração por classe. Métrica: taxa de vitória do DK por faixa (`pvp-balancing`). |
| 8 Sustentável tecnicamente? | **Sim, com ressalva** | Regra pura testada (`QuestTests`), estado em memória; a recarga não é atômica (auditoria F, `SkillCooldownRegistry.cs:19-24`), o que afeta quem encadeia golpes depressa → `server-authority-anticheat`. |
| 9 É divertida? | **Hipótese** | Momento de jogo: "acertar a sequência e ver o número grande". Confirmar em playtest (`pvp-playtesting`). |
| 10 Identidade original? | **Sim** | Existe no original (#87). A fórmula é Hipótese até `pesquisar-mecanica-mu`. |

## 4. O que o método mostrou (sem veredito)

- Nenhum **Não** desqualifica: o 2 é neutro e se justifica como profundidade de classe.
- Três **Não sei** viram medida: tamanho do Combo no PvP (1, 7) e relação com o equipamento (6).
- Uma **Hipótese** de origem: a fórmula de dano.

## 5. O que medir e perguntas para o Diretor

| Medida | Para responder |
|---|---|
| Fração de golpes de Combo que batem no teto de 40% | Pergunta 1 |
| TTK de DK × cada classe, com e sem Combo, equipamento parecido | 1 e 7 |
| Dano do Combo ÷ dano do mesmo golpe sem Combo, por faixa de atributo | 6 |

Perguntas (se a medida mostrar desequilíbrio, nunca antes):
1. A fórmula do Combo deve seguir a do original confirmada, mesmo que mude o PvP? (Hoje é Hipótese no código.)
2. O teto de 40% é a contenção desejada para o Combo, ou o Combo deve ter tratamento próprio no PvP? (Qualquer mudança é A.)
