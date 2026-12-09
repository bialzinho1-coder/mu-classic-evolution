# Checklist — toda mensagem nova ou alterada do protocolo

Responda sim ou não para cada mensagem (opcode). "Não" exige justificativa escrita ou correção antes de entregar. As regras de onde a mensagem mora (`GameOpcode` em `LoginMessages.cs`, `GameTcpListener.cs` com dono único) estão em `CLAUDE.md`.

## Entrada
- [ ] O personagem e a conta vêm da sessão da conexão, nunca de um campo do pacote?
- [ ] Cada campo tem tipo, faixa e tamanho conferidos (negativo, zero, estouro, texto longo, lista longa)?
- [ ] Ids recebidos (item, alvo, guilda, NPC) são conferidos quanto a dono e existência no servidor?
- [ ] O cliente manda só a **intenção** (alvo, habilidade, item), nunca o resultado (dano, preço, chance, posição final, tempo)?

## Estado e regra
- [ ] O estado do personagem é conferido (vivo, não atordoado, fora de troca/loja quando importa, no mapa certo, fora de evento que proíbe)?
- [ ] Distância e alcance são conferidos com a posição do servidor, no momento do processamento?
- [ ] Toda regra que o cliente mostra para esta ação também é aplicada no servidor (procurar a constante nos dois lados)?
- [ ] Limite de tempo (recarga, intervalo) é conferido e marcado numa operação só?

## Repetição e ritmo
- [ ] Repetir a mensagem 2 vezes, ou 1.000 vezes, não dá ganho duplicado?
- [ ] Se a ação muda valor (item, Zen, ponto, ranking), há proteção contra pedido repetido e contra duas conexões do mesmo personagem?
- [ ] A frequência máxima legítima é conhecida e, se a mensagem for cara, há limite de taxa (ou a ausência foi registrada como P-10)?

## Saída
- [ ] A resposta não revela o que o jogador não deveria saber (posição de quem está longe, dado de outra conta, se um usuário existe)?
- [ ] O tamanho da resposta tem teto conhecido abaixo de 65.535 bytes?

## Persistência (ver `database-persistence`)
- [ ] Se a ação move item ou Zen entre dois donos, a gravação é uma só e a leitura que decide não pode estar velha?

## Teste
- [ ] Há teste automatizado para o caminho normal e para cada recusa (`testes-automatizados`)?
- [ ] Há pelo menos um caso de pacote forjado (campo de outro jogador, valor fora da faixa) no teste ou no roteiro?
