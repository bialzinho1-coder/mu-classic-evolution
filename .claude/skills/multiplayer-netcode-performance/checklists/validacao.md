# multiplayer-netcode-performance — checklist de validação

Responda sim ou não.

## Estimativa
- [ ] Se a estimativa mede o custo técnico de uma proposta de mecânica ou de evento, a proposta passou pelo filtro de `mmorpg-game-design`?
- [ ] O cenário declara N, P, M e as taxas por jogador, com arquivo:linha ou "suposto"?
- [ ] Cada fórmula usa os intervalos reais do código (consulta 0,2 s, posição 0,25 s, um pedido por vez no cliente)?
- [ ] O que depende de medida ficou como símbolo, sem número inventado?
- [ ] Cada custo está marcado como linear ou quadrático em N?
- [ ] A maior resposta foi comparada com o teto de 65.535 bytes?
- [ ] As operações de banco por mensagem foram contadas no código, com arquivo:linha?

## Medição
- [ ] O teste rodou fora do servidor ligado do Diretor, com porta e banco próprios?
- [ ] Os tempos estão em p50/p95/p99 e máximo, não só média?
- [ ] Há pelo menos três degraus de N (ex.: 3, 10, 30)?
- [ ] As métricas não usam identificador de jogador como etiqueta?
- [ ] O roteiro e o registro foram combinados com `pvp-playtesting` e `telemetry-analytics` em vez de repetidos aqui?

## Parecer
- [ ] Os gargalos estão ordenados, cada um com o sinal que o confirma?
- [ ] Cada alternativa tem custo, risco e categoria (B ou A)?
- [ ] Nenhuma troca de transporte, de modelo de rede ou teto de população foi recomendada sem curva medida?
- [ ] Mudança que toca #21 ou #72 foi encaminhada como decisão A (`decisao-estrategica`)?
- [ ] Divergências entre documento e código (ex.: `PROTOCOL.md:36` × sequência não conferida) foram registradas sem serem corrigidas?
- [ ] O que não foi verificado está escrito?
- [ ] Fonte lida só pelo trecho leva `(trecho)`, relato ou fórum leva `(C)`, e nenhuma conclusão se apoia só nelas?
