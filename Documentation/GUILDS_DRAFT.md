# Sistema de Guildas — Rascunho (APROVADO → ver GUILDS.md)

> ✅ **Status: APROVADO.** Promovido para [`GUILDS.md`](GUILDS.md) (decisão #18). Mantido aqui só como histórico.

## Criação de Guilda

| Parâmetro | Proposta |
|---|---|
| Requisito de nível | Personagem nível ≥ 100 |
| Onde criar | NPC "Guild Master" em uma cidade inicial |
| Custo | 1.000.000 Zen |
| Nome da guilda | Único no servidor, até 8 caracteres |
| Marca da guilda (emblema) | Ícone pequeno (ex.: 16×16) desenhado pelo fundador — funcionalidade de cliente, a detalhar na Etapa 5 (Fundação do Cliente) |
| Limite de membros | 100 |

## Hierarquia

- **Guild Master** (1 por guilda, fundador — pode convidar, expulsar, promover, declarar guerra, dissolver a guilda)
- **Membro** (padrão — sem permissões administrativas)

*(Simplificado de propósito — sem rank intermediário por ora; pode ser adicionado depois se fizer falta.)*

## Guild Alliance

- Até 4 guildas podem formar uma aliança.
- Membros de guildas aliadas não podem se atacar (PvP) entre si.
- Aliança é a unidade que participa do Castle Siege (decisão #17) — ataque e defesa são por aliança, não por guilda isolada.

## Guild War (guerra entre guildas)

| Parâmetro | Proposta |
|---|---|
| Quem declara | Guild Master |
| Duração | 60 minutos |
| Efeito | Membros das guildas em guerra podem se atacar livremente, em qualquer mapa, sem penalidade de PK |
| Vitória | Guilda com mais abates da guilda rival ao final vence |
| Cooldown | 24h entre guerras contra a mesma guilda |

## Outras funcionalidades

- Canal de chat exclusivo da guilda.
- Emblema da guilda exibido sob o nome do personagem.
- Aviso/mensagem do dia, editável pelo Guild Master.
- Guild Master pode dissolver a guilda (com confirmação, dado o impacto).

## Dependência para Castle Siege (decisão #17)

O Castle Siege precisa, além do sistema de guildas acima:
- Um período de **inscrição de alianças** antes da janela do siege.
- Um sistema de **pontuação/ranking de guilda** vinculado à posse do castelo.
- Essas duas peças ainda não têm design — ficam como pendência adicional, não coberta por este rascunho.

## Pendências que isso revela

- ⬜ Pontuação/ranking de guilda para o Castle Siege.
- ⬜ Período de inscrição de alianças antes do siege.
- ⬜ Se haverá algum benefício passivo de guilda além do Castle Siege (ex.: bônus de XP, loja de guilda) — não incluí nada disso por padrão, para não inventar escopo extra.
