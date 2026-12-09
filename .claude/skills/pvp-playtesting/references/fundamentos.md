# pvp-playtesting — fundamentos

> Conhecimento extenso da skill. Código conferido em 2026-12-09 (`P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `H/` = `Server/src/MuClassicEvolution.Server.Host/`). Referências: `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (**R05 [n]**) e `03_arenas_rankings_temporadas_balanceamento.md` (**R03 [n]**). As regras de teste automatizado e de teste ao vivo estão na skill `testes-automatizados` e não são repetidas aqui.

Marcas nas citações: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

## 1. Os quatro tipos de teste de PvP

| Tipo | Responde | Não responde | Custo | Referência |
|---|---|---|---|---|
| **Simulação teórica** (conta fechada) | Valor esperado: TTK, golpes, janela de controle | Variação, ritmo real, diversão | Minutos | Exemplo de `pvp-balancing` |
| **Monte Carlo** | Distribuição: TTK p10/p50/p90, taxa de vitória esperada por par | Comportamento humano, rede, diversão | Horas (precisa de ferramenta) | R05 [64][65] (trecho) |
| **Playtest com pessoas** | Ritmo real do cliente, leitura do efeito, percepção, caso estranho | Taxa de vitória (amostra pequena) | Sessão com 2-5 pessoas | R05 §2(g) "Playtest estruturado" |
| **Ensaio de evento / carga** | Se o servidor aguenta N jogadores; latência; o que quebra primeiro | Balanceamento | Alto: coordenação ou ferramenta | R05 [16][17][18][21][22][30][62] (trecho: [16][62]) |

Simulação não substitui teste com muitos jogadores reais: é o que diz o trecho de busca de R05 [61] (artigo da McGill de 2010, PDF ilegível, não lido, autores não confirmados), e uma simulação também não diz se o jogo é divertido (R05 [64], grau B, trecho). A conclusão é razoável, mas nenhuma das duas fontes foi lida inteira: trate como Hipótese.

## 2. Simulação de combate a partir das fórmulas

### 2.1 Regra de ouro
Não reescrever fórmula. As funções de `P/` são estáticas e chamáveis (`CombatFormulas`, `ClassFormulas`, `VitalsRules`, `ItemOptions`, `ClassicSkills`). A **ordem** do golpe mora em `H/WorldPvpService.cs:81-125` e mistura serviços em memória; o simulador segue essa ordem passo a passo e é conferido contra uma luta ao vivo. Criar a ferramenta é trabalho técnico (categoria B, do Game Director); extrair a ordem do golpe para uma função testável também ajudaria a fechar P-09 — sugestão, não decisão.

### 2.2 Um golpe, na ordem do servidor
1. Atordoado? não age (`H/WorldPvpService.cs:58`).
2. Recarga: ataque normal `max(300, AttackCooldownMs − velocidade do item)`, × (1 + lentidão) (`:66-67`); habilidade `SkillCooldownMs` (`P/CombatFormulas.cs:212-213`).
3. Ataque: `PhysicalAttack`/`MagicAttack` + arma sorteada + buffs + opções (`H/WorldPvpService.cs:70-75`; habilidade: `H/SkillService.cs:175-205`).
4. Erro: `RollsMiss` (`P/CombatFormulas.cs:117-123`); bloqueio do escudo (`H/WorldPvpService.cs:101-102`).
5. Dano: `ComputeDamage` (crítico, Excelente) e `AfterHit` (`P/CombatFormulas.cs:160-174`; `P/ItemOptions.cs:251-257`).
6. Redutores do alvo, na ordem: asas, cavalo, −4%, Defesa, Barreira de Alma (`H/WorldPvpService.cs:107-118`).
7. SD: `VitalsRules.Split` (`P/VitalsRules.cs:25-31`); teto `ApplyPvpDamageCap` na parte do HP (`P/CombatFormulas.cs:204-205`).
8. Reflexo volta para quem bateu, sem matar (`H/WorldPvpService.cs:119,132-137`).
9. Controle, se for Gelo/Flecha de Gelo e o golpe tirou dano (`H/SkillService.cs:507,512-520`), respeitando `ActiveControlRegistry`.

### 2.3 Monte Carlo
1. Declarar as fichas (como em `pvp-balancing`), o formato e a política de cada lado (ex.: "ataque normal sempre que a recarga deixa; Golpe Mortal quando disponível").
2. Relógio discreto (ex.: passos de 10 ms); a cada passo, cada lado age se a recarga permite e se não está atordoado.
3. Gerador com semente fixa; registrar a semente no relatório.
4. Rodar milhares de lutas por par (R05 [64] (trecho) fala em "milhares"; o exemplo da skill usa 10.000); guardar TTK, vencedor, golpes, dano no SD e no HP, golpes no teto, tempo sob controle.
5. Saída: p10/p50/p90 do TTK, taxa de vitória com intervalo de confiança, fração do dano no SD.
6. **Validação:** uma luta ao vivo com as mesmas fichas tem de cair dentro da distribuição; se não cair, o simulador está errado ou o cliente limita o ritmo.
7. Ajuste num par muda outros pares: rodar a matriz inteira de novo (R05 [64] (trecho)).

### 2.4 Testes de propriedade (opção, não decisão)
Gerar muitas entradas e conferir invariantes (ex.: "o HP perdido por golpe nunca passa de 40% do máximo"; "nenhuma sequência de pedidos aplica o mesmo tipo de controle duas vezes em 4,5 s"). FsCheck tem licença BSD-3 (R05 [60] (trecho)); adotar biblioteca nova é decisão (CLAUDE.md, governança).

## 3. Ensaio de evento em massa

1. **Escalar aos poucos:** 3 → 10 → 30 → o máximo do evento (Chaos Castle 70, `P/ChaosCastleRules.cs:19`). Nunca o primeiro teste no número final.
2. **Declarar o modo:** `MU_EVENTS_DEBUG=1` abre na hora; no cerco pula fases, dura 10 min e as estruturas têm 1/50 do HP (`P/CastleSiegeRules.cs:136-139`); no Devil Square o tempo anda 6×. O que depende de tempo ou de HP de estrutura fica "não verificado" nesse modo.
3. **Avisar o objetivo** aos participantes (WoW Classic e GW2 fizeram assim, R05 [21][62] (trecho: [62])); definir lados e horário (EVE, R05 [16] (trecho)).
4. **Perguntas a responder** (escolher do R05 §5.1): tempo do laço de 100 ms com N clientes; consultas por segundo (hoje 5/s de monstros e jogadores + 4/s de posição por cliente, `Client/Scripts/Game.cs:55,62`); latência de gravação no banco; o que acontece com o N+1; ordem de dois ataques no mesmo instante; o que se perde se o servidor cair no meio.
5. **Coletar no servidor** por subsistema e por percentil (Riot, R05 [30]). Hoje só há `ILogger`: combinar com `telemetry-analytics` o que instrumentar antes.
6. **Ambiente:** nunca o servidor ligado do Diretor; porta e banco próprios; cópia de segurança antes; limpeza depois (`testes-automatizados`).

## 4. Teste de carga — opções (R05 §2(g) "Opções")

| Opção | Custo | Risco | Serve para |
|---|---|---|---|
| Robôs sem interface (cliente sintético falando o protocolo) | Médio a alto, manutenção contínua | Comportamento irreal; não acha combinação rara | Rede, laço, banco |
| Reprodução de sessões gravadas | Médio; exige gravar entradas | Só cobre o que já aconteceu | Carga realista; reproduzir defeito (Wyatt, R05 [22]) |
| Carga sintética de infraestrutura | Baixo | Não acha gargalo do jogo | Rede, disco, banco |
| Teste em massa com pessoas | Coordenação | Ruim se for o público pagante | Validar antes de abrir (R05 [16][21][62] (trecho: [16][62])) |

Nenhuma existe no projeto. Escolher uma é decisão técnica do Game Director (B), salvo se for paga ou trocar tecnologia aprovada (A).

## 5. Classificar e converter achados

| Achado | Exemplo | Vai para | Categoria |
|---|---|---|---|
| Defeito: código diferente da regra aprovada | Buff que não vale no PvP apesar da #106 (H-10) | Registro; correção espera o Diretor quando toca decisão (H-7, H-9, H-10) | A ou B conforme o caso |
| Defeito técnico sem regra em jogo | Mensagem errada, contagem duplicada | `testes-automatizados` (teste que falha antes) + correção | B |
| Número a ajustar | TTK curto demais num par | Ficha de opções em `pvp-balancing` | A (mexe em combate) |
| Regra nova | Retorno decrescente entre tipos de controle | `combat-design` → `decisao-estrategica` | A |
| Furo de autoridade | Movimento durante congelamento (H-11) | `server-authority-anticheat` | A/B |
| Capacidade | Laço passa de 100 ms com 30 | `multiplayer-netcode-performance` | B (ou A se mudar arquitetura) |

## 6. Referências de mercado

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| Guild Wars | Clássico (2005–2012) | Rejeitou robôs (custo, comportamento irreal, 600 → 1.500 habilidades) e testes com público | — | Reproduziu centenas de partidas gravadas; usou as gravações para achar defeitos | R05 [22] |
| Albion Online | Moderno (2016, 2026) | Servidor e cliente sem a engine para rodar robôs de estresse; robôs locais para batalhas grandes | — | — | R05 [17][18] |
| EVE Online | Moderno (2015–2026) | Testes em massa no servidor de teste com convidados, frota e horário | — | — | R05 [16] (trecho) |
| WoW Classic | Moderno (2019) | Testes de estresse públicos | O 1º não testou tudo; um foi adiado | — | R05 [62] (trecho) |
| Guild Wars 2 | Moderno (2012) | Convidou pré-compradores para "estressar até a ruptura" | — | Dobrou servidores antes | R05 [21] |
| VALORANT | Moderno (2020) | Mediu por subsistema; teste com 100+ instâncias | Contenção só apareceu em escala | — | R05 [30] |
| Acadêmico | 2010, 2015 | Limites da simulação; agentes de habilidade variada para medir equilíbrio | Simulação não substitui gente | — | R05 [61][65] (trecho; [61] é PDF não lido) |

Não há fonte A com roteiro publicado de playtest estruturado de PvP em massa (R05 §6); os modelos desta skill são construção própria a partir do que as fontes sustentam (Hipótese de estrutura).

## 7. Padrões e antipadrões (R05 §4)

- **Padrões:** medir por subsistema e por percentil; testar muitas instâncias juntas; reproduzir partidas gravadas; avisar o objetivo; uma variável por vez (prática geral de experimento).
- **Antipadrões:** usar o público pagante como teste de carga (R05 [22]); confiar em simulação que reescreve a regra; tirar conclusão de taxa de vitória com amostra de playtest (R03 §4.3).

## 8. Fontes

R05 §1 item 14, §2(g), §3, §4, §5.1, §5.3, §6 e bibliografia [16][17][18][21][22][30][60][61][62][64][65]; R03 §4.3, §4.4 e [70]. Nenhuma fonte externa nova foi acrescentada.
