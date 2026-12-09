# pvp-playtesting — checklist de validação

Responda sim ou não.

## Plano
- [ ] Se o teste valida uma mudança de combate ou de mecânica, a proposta que a originou passou pelo filtro de `mmorpg-game-design`?
- [ ] Há uma pergunta, uma hipótese mensurável e um critério de confirmado/refutado?
- [ ] A previsão foi feita antes do teste, com arquivo:linha das fórmulas?
- [ ] As fichas dos personagens estão declaradas (medidas ou hipótese)?
- [ ] Cada rodada muda uma variável só?
- [ ] O modo do servidor está declarado e, se for `MU_EVENTS_DEBUG=1`, o que deixa de valer está escrito?
- [ ] O ambiente é separado do servidor ligado do Diretor, com cópia de segurança quando há risco ao banco?
- [ ] As regras de `testes-automatizados` para teste ao vivo foram seguidas (sem repeti-las no plano)?

## Simulação
- [ ] O simulador usa as funções de `Server/src/MuClassicEvolution.Server.Persistence/` e a ordem de `WorldPvpService.HitAsync`, sem reescrever fórmula?
- [ ] A semente e o número de lutas estão registrados?
- [ ] A simulação foi conferida contra pelo menos uma luta ao vivo?

## Execução e relatório
- [ ] Os números medidos vêm com n e ao lado dos previstos?
- [ ] Percepção está separada de medida?
- [ ] Nenhuma taxa de vitória foi concluída só com a amostra do playtest?
- [ ] Cada achado tem gravidade, evidência, reprodução e encaminhamento?
- [ ] Achados sobre H-9, H-10, H-11, H-12, P-09 ou P-11 foram registrados sem "corrigir" regra aprovada?
- [ ] O que não foi verificado está escrito?
- [ ] Fonte lida só pelo trecho leva `(trecho)`, relato ou fórum leva `(C)`, e nenhuma conclusão se apoia só nelas?
- [ ] Nenhuma senha ou dado pessoal entrou no relatório?
- [ ] A limpeza foi feita e registrada?

## Encaminhamento
- [ ] Defeito virou correção com teste que falha antes; número virou ficha de opções; regra nova virou decisão A?
- [ ] Nenhum valor de balanceamento foi alterado como resultado direto do playtest, sem passar pelo Diretor?
