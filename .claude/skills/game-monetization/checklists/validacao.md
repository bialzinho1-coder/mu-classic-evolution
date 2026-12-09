# game-monetization — checklist de validação

Responda sim ou não.

## Estado e aprovação
- [ ] A entrega diz que **não existe monetização aprovada nem implementada** e que a oferta é categoria A?
- [ ] O Zen aparece como moeda única (#24) e a ausência de moeda paga e de conta premium está apoiada em arquivo conferido?
- [ ] Cada sistema tocado pela oferta tem arquivo:linha aberto e conferido?

## Classificação
- [ ] O nível na escala 0-5 foi dado **com a ressalva de que a escala é método do relatório 04, Hipótese**?
- [ ] Os três agravantes (trocável, sorteio pago, efeito em PvP) foram respondidos um a um?
- [ ] Foi dito se o item passa por troca e loja pessoal, sabendo que hoje não há vínculo de item?
- [ ] Um visual foi checado quanto a esconder informação de combate (asa, nível, arma)?

## Efeito
- [ ] O efeito no aprimoramento foi calculado com as chances do código (ou marcado "depende de medida")?
- [ ] O efeito na economia foi pedido a `mmorpg-economy` e o efeito em PvP a `pvp-balancing`?
- [ ] O efeito na retenção de quem não paga foi pedido a `player-retention`?

## Riscos
- [ ] Todo ponto legal está escrito como pergunta e com "levar a advogado", sem conclusão jurídica?
- [ ] Aleatoriedade paga, venda a menores e divulgação de probabilidade foram respondidos?
- [ ] Há pelo menos um caso de mercado com fonte (R04 [n]) e o sinal que o anteciparia aqui?
- [ ] P-01 e P-02 aparecem como pré-condição de qualquer compra paga?

## Saída
- [ ] As alternativas incluem "não vender" e uma versão de nível 0-1?
- [ ] Nenhum preço, pacote ou valor foi apresentado como decidido?
- [ ] O filtro das dez perguntas foi aplicado?
- [ ] A ficha `templates/ficha-avaliacao-item-pago.md` está completa e segue para `decisao-estrategica`?
