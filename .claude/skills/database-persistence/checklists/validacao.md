# database-persistence — checklist de validação

Responda sim ou não.

## Análise do fluxo
- [ ] Todos os escritores das mesmas colunas (ex.: `Characters.Zen`, `Items.CharacterId`, `Accounts.VaultZen`) foram listados — o EF Core grava só a coluna que mudou —, inclusive os de outra conexão e os do laço do mundo?
- [ ] Cada passo tem arquivo:linha e diz se é leitura, decisão, efeito em memória ou gravação, e se está sob lock?
- [ ] Ficou claro quantos `SaveChangesAsync` o fluxo tem (um só é atômico; dois não)?
- [ ] Efeitos em memória feitos antes da gravação foram marcados (padrão do chão, P-03)?
- [ ] O caso "o mesmo pedido duas vezes", "duas conexões do mesmo personagem" (P-01) e "queda no meio" foi considerado?
- [ ] A invariante de soma (Zen e itens) está escrita?

## Afirmações
- [ ] Toda janela não reproduzida está como "a confirmar com teste"?
- [ ] Cada janela tem um teste descrito, com banco PostgreSQL de teste (nunca o do Diretor) e repetições?
- [ ] Nenhuma correção foi escrita nem aplicada?
- [ ] Problemas já registrados (P-01 a P-07, P-09) aparecem como tal, não como achado novo?
- [ ] O teste de cada janela muda de fato a coluna disputada (ex.: troca com Zen para a corrida do Zen) e confere a soma total, não só o saldo de um lado?
- [ ] Fonte lida só pelo trecho leva `(trecho)`, relato ou fórum leva `(C)`, e nenhuma conclusão se apoia só nelas?

## Opções e encaminhamento
- [ ] Cada opção (isolamento, `xmin`, trava, atualização relativa, idempotência, livro-razão) tem custo e risco?
- [ ] Adoção ficou com o arquiteto, e com o Diretor se muda arquitetura aprovada?
- [ ] Mudança na política de gravação (diferida × a cada ação) foi apontada como decisão, não como ajuste?

## Reinício, migração e cópia
- [ ] O que o fluxo mantém só em memória e perde num reinício foi listado?
- [ ] Migração nova que mexe em dado tem cópia e restauração ensaiada antes?
- [ ] Estado de evento ficou com `event-scheduling`, resposta a incidente com `live-operations`, registro com `telemetry-analytics`?
