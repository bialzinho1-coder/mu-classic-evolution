# server-authority-anticheat — checklist de validação

Responda sim ou não.

## Análise
- [ ] O caminho foi percorrido do pacote ao efeito, com arquivo:linha de cada checagem?
- [ ] "O servidor confere" e "o servidor acredita no cliente" estão separados?
- [ ] Cada linha aplicável do catálogo (`references/fundamentos.md` §2) foi marcada com o estado no projeto?
- [ ] Constantes de regra foram procuradas no cliente e no servidor (nenhuma regra só no cliente passou despercebida)?
- [ ] A corrida de "conferir e depois gravar" foi avaliada considerando que uma conexão é processada em série e que duas conexões do mesmo personagem são aceitas (P-01)?

## Afirmações
- [ ] Todo furo novo foi reproduzido em teste ou está marcado "a confirmar com teste"?
- [ ] Furos já registrados (H-11, H-12, P-01, P-10, P-11, #186, `PROTOCOL.md:36`) estão numa lista à parte, não como achado novo?
- [ ] Dado de outro jogo vem com a fonte do R05 ou marcado como Hipótese?

## Proposta
- [ ] Cada furo tem resposta escolhida (bloqueio, correção silenciosa, detecção ou isca) com o motivo?
- [ ] Cada proposta tem categoria: B se só faz valer regra aprovada sem mudar o que o jogador sente; A se muda regra, sensação ou adota produto pago/restritivo?
- [ ] Nenhuma correção foi aplicada a um furo ligado a decisão aprovada sem o Diretor?
- [ ] Há teste que falha antes da correção para cada furo que será corrigido?
- [ ] Punição e comunicação ficaram para `live-operations`, e registro e painel para `telemetry-analytics`?
- [ ] Mensagens novas passaram `checklists/mensagem-nova.md`?
