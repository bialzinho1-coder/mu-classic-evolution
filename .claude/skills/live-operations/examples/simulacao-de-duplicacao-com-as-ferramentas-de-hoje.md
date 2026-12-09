# Exemplo trabalhado — resposta a uma duplicação de item, simulada no papel com o que o projeto tem HOJE

> **Simulação de método, não incidente real.** Nenhuma duplicação foi reproduzida no projeto. O cenário é inventado para percorrer o roteiro de incidente que se repete nas pesquisas 04 e 05 e mostrar, passo a passo, o que o projeto consegue cumprir hoje. Tudo o que é do código tem arquivo:linha conferido em 2026-12-09. Nenhuma das ações destrutivas abaixo pode ser feita sem o "sim" do Diretor.
>
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. O cenário

Servidor aberto para um grupo de testadores. Às 20h um jogador escreve no grupo de conversa: "tem duas Espadas +13 Excelentes iguais à minha à venda em lojas pessoais". As rotas candidatas, pelo que já está registrado como aberto: **P-02** (duas gravações concorrentes, sem transação), **P-03** (largar no chão cria o item antes de gravar a remoção), **P-06** (o mesmo item na vitrine e na troca) — `Documentation/PROJECT_STATUS.md:236-240`. Ninguém sabe qual.

## 2. O roteiro, passo a passo

| Passo | O que a prática manda (fonte) | O que o projeto tem hoje | Cumpre? | O que falta e de quem é |
|---|---|---|---|---|
| **1. Detectar** | Relato de jogador e pico nos dados (R04 [7][8]) | Só o relato. Nenhuma contagem de itens nem painel (auditoria F) | Parcial | Contagem de estoque por tipo e alerta de anomalia — `telemetry-analytics` |
| **2. Conter** | Desligar troca, mercado, correio, tesouro de guilda (R04 [78] (trecho); R05 [26] (trecho)) | Não há chave para troca, loja pessoal, baú nem chão. O único jeito é **parar o servidor**; troca e loja estão em memória e fecham ao parar (#95, #96). Não há modo de manutenção que recuse login; não há comando para anunciar (`P/ChatRules.cs:15-16` só serve aos eventos) | Só parando tudo | Chave por canal; modo de manutenção; anúncio do operador — `software-architect`, `backend-multiplayer-engineer` (B) |
| **3. Preservar a prova** | Guardar o estado e os registros antes de mexer (R04 [7]) | Registros só no destino padrão do .NET (`H/appsettings.json:2-8`); se o console não foi guardado, perdeu-se. Nenhuma cópia do banco (`PROJECT_STATUS.md:154`) | Não | Registro persistido com retenção; cópia antes de mexer — `telemetry-analytics`, `database-persistence` |
| **4. Medir** | Comparar com um banco anterior ao exploit (EVE 2008, R04 [7]) | Sem cópia anterior. Dá para consultar o banco de agora: itens com o mesmo modelo, nível e opções (`P/Item.cs:12-17,41`) | Não | Cópia periódica e restauração ensaiada (R05 [44]) — `database-persistence` |
| **5. Rastrear a origem** | ID que não se recria; registro de cada criação, destruição e mudança de dono (R05 §2(d); [15][27] (trecho)) | O ID existe (`P/Item.cs:6`), mas **é recriado** ao pegar do chão (`H/ItemService.cs:108,129`), ao tirar do baú (`H/VaultService.cs:124`) e na queda do item do PK (`H/WorldPvpService.cs:191-192`). A troca registra **quantos** itens passaram, não quais (`H/TradeService.cs:234-235`); a loja pessoal registra o nome e o preço (`H/PersonalStoreService.cs:164`); baú e chão não registram nada | Não | Livro-razão de itens — `database-persistence` |
| **6. Separar duplicado de legítimo** | Remover só o ganho indevido (R04 [8]) | Três espadas iguais com `CreatedAt` diferentes (`P/Item.cs:43`): uma pode ser drop honesto, outra ter vindo do chão. Sem origem, não há como dizer qual é a original | Não | Depende do passo 5 |
| **7. Remover o ganho** | Tirar o item e o Zen obtidos; devolver o investido a quem reportou (R04 [8]) | Só editando o banco à mão, sem ferramenta e sem registro da ação da equipe | Só com risco | Ferramenta de GM com registro — `software-architect` (B); **ação destrutiva: "sim" do Diretor** |
| **8. Seguir o dinheiro** | Achar quem lavou (comprou ou recebeu) (R04 [7]) | O Zen da venda na loja aparece no registro de texto (`H/PersonalStoreService.cs:164`), se o registro foi guardado; o que passou por troca não diz qual item | Parcial | Livro-razão de Zen e itens — `database-persistence` |
| **9. Punir** | Banir quem duplicou e quem lavou; escada; prova (R04 [7]; R05 [33]) | A conta não tem campo de suspensão nem de banimento (`P/Account.cs:7-26`). Restaria trocar a senha ou apagar a conta no banco: destrutivo e sem volta. Com P-01, a mesma conta pode estar em duas sessões (`PROJECT_STATUS.md:235`) | Não | Suspensão e banimento com registro e reversão — decisão A (política) + B (ferramenta) |
| **10. Comunicar** | Publicar números e punições; não ficar em silêncio (R04 [7][81] (trecho: [81])) | Não há canal oficial definido nem nota de incidente | Não | `templates/relatorio-de-incidente.md` §8; canal — pergunta ao Diretor |
| **11. Corrigir e prevenir** | Corrigir a regra sem abrir outro dupe; premiar quem reporta (R04 [8][78] (trecho: [78])) | P-02, P-03 e P-06 já estão listados; nenhum teste chega aos serviços com banco (P-09, `PROJECT_STATUS.md:243`) | Parcial | Teste que reproduz antes da correção — `testes-automatizados`, `revisar-seguranca`; recompensa a quem reporta — pergunta ao Diretor |
| **12. Voltar ao ar** | Religar canal por canal, medindo (R04 [78] (trecho)) | Tudo volta junto quando o servidor sobe | Não | Chaves por canal (passo 2) |

## 3. O que o exemplo mostra

1. **Hoje o projeto só consegue cumprir, de forma parcial, a detecção por relato e a correção do defeito.** Contenção sem parar tudo, medida, rastreio, remoção seletiva, punição e comunicação não têm ferramenta.
2. **O ponto que trava todos os outros é o rastreio** (passo 5): sem ID estável e sem registro de mudança de dono, cada ação seguinte vira escolha entre reverter tudo, deixar o ganho no jogo ou punir sem prova.
3. **Sem cópia de segurança**, até a reversão total é impossível.
4. A mesma lista é a pré-condição de qualquer ranking ou recompensa de PvP (R05 §5.2 perguntas 25-30; `ranking-matchmaking`).

## 4. O que vai para o Game Director (pendências, não decisões)

| Pendência | Categoria | Dono |
|---|---|---|
| Cópia do banco e restauração ensaiada antes de qualquer teste com gente de fora | B (+ hospedagem: A) | `software-architect`, `database-persistence` |
| Livro-razão de itens e Zen, com ID que não se recria | B | `database-persistence` |
| Chave por canal de transferência e modo de manutenção | B | `software-architect` |
| Registro persistido de troca, loja, baú, chão e máquina do Caos | B | `telemetry-analytics` |
| Suspensão e banimento: política | **A** | Diretor, via `decisao-estrategica` |
| Suspensão e banimento: ferramenta com registro | B | `backend-multiplayer-engineer` |
| Canal oficial e regra de comunicação de incidente | **A** | Diretor |
| Recompensa para quem reporta exploit | **A** | Diretor |
