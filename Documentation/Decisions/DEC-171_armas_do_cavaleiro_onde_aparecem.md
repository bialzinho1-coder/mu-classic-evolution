# DEC-171 — Armas do cavaleiro: onde cada arma aparece

| Campo | Valor |
|---|---|
| **Identificador** | DEC-171 |
| **Título** | De onde o jogador tira cada arma do cavaleiro: loja, monstro, evento ou máquina do Caos |
| **Status** | APROVADA (alternativa A, com os cinco ajustes do especialista) |
| **Data** | 2026-12-07 (da proposta; reapresentada no mesmo dia, com o parecer do `mu-game-designer`) · 2026-12-07 (da decisão) |
| **Substitui / substituída por** | — (é a condição apontada na #170) |

## Contexto

A #170 (aprovada em 2026-12-07) tirou o nível exigido das armas do cavaleiro: elas passam a exigir pontos de Força e de Agilidade como no original, e só três exigem nível. Na recomendação da #170 ficou a condição: como os pontos quase não seguram a arma, é preciso decidir onde cada uma aparece.

Como o nosso jogo funciona hoje (`ItemCatalog.cs`, `ShopCatalog.cs`):

- O monstro solta qualquer item cujo **nível exigido** seja até 15 acima do nível do monstro.
- O preço na loja sai do **nível exigido**: 200 + nível × nível × 3.
- O Hanzo vende, do cavaleiro: a Espada Curta, as armas 901 e 902 e as três lanças.
- O Machado do Dragão do Caos só sai da máquina do Caos.

Sem nível exigido, estas duas contas quebram para as armas do cavaleiro: qualquer monstro soltaria qualquer uma, e todas custariam 203 Zen. Então, seja qual for a escolha abaixo, cada arma precisa ganhar o seu **nível de item** (o "nível de queda" do original), que já está levantado para as 51.

## O que o original faz (pesquisa de 2026-12-07)

Fonte: `Research/OpenMU`, arquivos `MerchantStores.cs` (versão 0.75 e Season Six) e `GameLogic/DefaultDropGenerator.cs`. Números guardados em `Documentation/Armas/original_lojas_openmu.json`. Tabela arma por arma em [`../Armas/ARMAS_BK_MAOS_E_NIVEIS.md`](../Armas/ARMAS_BK_MAOS_E_NIVEIS.md).

- **Lojas vendem 31 das 51.** Desde a primeira versão: o Hanzo, em Lorencia, vende 13 (da Espada Curta até a Lâmina Larga) e a Zienna, em Devias, vende 8 (Salamandra, Lendária, Lâmina Dupla, Relâmpago, Gigante, Solar, Podão Infernal e Grande Foice). Em versões posteriores: o Alex, em Lorencia, vende 8 (seis lanças, o Sabre Pálido e o Grande Martelo) e duas cidades que o nosso jogo não tem vendem mais 2.
- **A arma de loja vem melhorada** (+0 a +3, com sorte e, em várias, com habilidade), e o preço sai do nível de item, não de um nível exigido.
- **As outras 20 não estão em loja nenhuma**, entre elas todas as mais fortes: vêm de monstro, da máquina do Caos (Machado do Dragão do Caos) ou de evento.
- **Monstro:** solta armas com nível de item do nível dele até 11 abaixo. A arma vem com +1 a cada 3 níveis que o monstro tem a mais. Arma excelente só de monstro 25 níveis acima do nível de item.
- **Não conferido:** de onde vem a Haste Real Ancestral (não cai de monstro); a origem da Espada Divina do Arcanjo está de memória (Castelo de Sangue); a Maça de Ferro no Hanzo é duvidosa na fonte (o comentário do arquivo diz Maça, o número aponta para a Estrela da Manhã).

## Problema

De onde o jogador tira cada arma do cavaleiro, e com base em quê o monstro a solta e a loja a cobra.

## Alternativas

### A — Como no original

Cada arma ganha o nível de item do original. O monstro solta as armas do nível dele até 11 abaixo. O Hanzo vende as 13 dele; entra uma vendedora de armas em Devias (a Zienna) com as 8 dela; as lanças ficam com o Hanzo, que já vende lança hoje (no original posterior quem vende é o Alex). O preço usa a conta de hoje com o nível de item no lugar do nível exigido. As 20 restantes só de monstro, evento ou máquina.

- **Prós:** é o padrão do projeto; dá ao jogador dois caminhos (juntar Zen ou caçar); as armas do topo continuam raras; cada mapa novo traz armas novas sozinho.
- **Contras:** pede um NPC novo em Devias; a Espada Gigante fica à venda em Devias, e o que a segura é o preço, que precisa ser acertado; com os mapas de hoje nem todas caem (ver o parecer: 30 nos monstros de campo, 43 contando os eventos).

### B — Loja só com as iniciais; o resto só de monstro

O Hanzo vende só as primeiras (por exemplo, as cinco mais fracas). Todo o resto vem só de monstro, evento ou máquina.

- **Prós:** caçar passa a valer muito; nenhum NPC novo; não depende de acertar preço.
- **Contras:** foge do original; a arma depende só de sorte; com a chance de queda de hoje (3% por monstro, sorteada entre todos os itens), conseguir uma arma certa pode demorar demais.

### C — Tudo na loja

O Hanzo vende as 51.

- **Prós:** simples; o jogador sempre acha a arma que quer.
- **Contras:** foge do original; tira o valor de caçar e dos eventos; um cavaleiro de nível 150 compra a melhor espada.

## Recomendação técnica

**A.** É "como no original", que é o padrão aprovado do projeto, e resolve a condição da #170 sem inventar regra. Recomendação do Game Director; nenhum especialista foi consultado nesta rodada.

Dois avisos francos: o preço é o ponto fraco da A, porque a conta de hoje (200 + nível × nível × 3) daria cerca de 8 mil Zen na Espada Gigante, e eu não medi quanto Zen um jogador junta por hora no nosso jogo; e as armas de nível de item acima de 52 ficam sem monstro que as solte até existirem os mapas seguintes (Era 15).

## Resposta do Diretor e parecer do especialista (2026-12-07)

O Diretor respondeu à primeira apresentação: "Pode ser A a mais consulta o especialista pra não ter dúvida do que cai ficar melhor". O `mu-game-designer` foi consultado com o pedido de testar a recomendação, não de confirmá-la. Veredito dele: **a A é a melhor, mas do jeito que estava escrita não fecha; precisa de ajustes.** O Game Director conferiu no código os pontos marcados com (conferido).

**Por que não a B nem a C.** No clássico a loja é o caminho normal e o monstro é a sorte. Com a queda de hoje (3% por monstro, sorteio entre cerca de 125 itens), uma arma específica sai em cerca de 1 a cada 4.200 mortes: a B ficaria impraticável. A C acaba com a caça e com os eventos. (A contagem de 125 itens e o ritmo de caça são estimativas do especialista; não há medição no projeto.)

**Ajustes na A:**

1. **Campo próprio para o nível de item.** Não pode ir no nível exigido, porque isso desfaria a #170. O campo novo vale na queda, no sorteio das caixas (`InvasionRules.RandomEquipment`, que hoje também usa o nível exigido; conferido) e no preço.
2. **Preço pela conta do original** (`ItemPriceCalculator.cs`; conferido): com d = nível de item + 3 × (+nível), preço = (d + 40) × d² ÷ 8 + 100; com habilidade × 2,5; com sorte × 1,25. A conta de hoje não segura nada (a Espada Gigante sairia por 8.312 Zen, cerca de 3 Rainhas do Gelo, porque o monstro solta nível × 50 de Zen; conferido) e ainda inverte a ordem (o Gládio custa 80.000 e a Espada Gigante 8.312).
3. **A arma que cai vem melhorada**, +1 a cada 3 níveis que o monstro tem acima do nível de item (no máximo +3 dentro da janela), e **a exigência de pontos cresce com o +1**, como no original. Isto fecha o ponto que a #170 deixou aberto.
4. **Lanças.** Na era do projeto nenhuma loja vende lança, fora a Grande Foice e o Podão Infernal na vendedora de Devias; a loja do Alex só existe nos dados de versão posterior. As três lanças que o Hanzo vende hoje vêm da #107 e são um desvio já aprovado: ficam como estão, registradas como desvio. As outras lanças só de monstro.
5. **Máquina do Caos (#71).** A chance das combinações usa o preço como valor (`ChaosMixRules.ValueOf`; conferido). Ao mudar o preço das armas, a máquina passa a usar um valor de referência próprio, para as chances continuarem as de hoje.

**Preços que saem da conta do original** (contas do especialista; a da Espada Gigante foi refeita e bate):

| Arma | Como a loja do original vende (+N, sorte, habilidade, +4) | Como a nossa loja vende hoje (+0, com habilidade) | Hoje no jogo |
|---|---|---|---|
| Espada Curta | 290 | cerca de 140 (sem habilidade) | 800 |
| Gládio | 36.700 | 7.700 | 80.000 |
| Lâmina Larga | 108.000 | cerca de 31.000 | (não vendida) |
| Espada Gigante | 235.300 | 77.900 | (não vendida) |
| Espada Solar | 277.700 | cerca de 94.000 | (não vendida) |

Proposta: a nossa loja vende como vende hoje (+0, com habilidade, #107) e cobra pela conta do original. A Espada Gigante a 77.900 Zen custa cerca de 30 Rainhas do Gelo. É um freio mais curto que o do original, porque os nossos monstros soltam de 4 a 10 vezes mais Zen (no original, Zen só em metade das mortes e em valor menor).

**Correções de fatos desta proposta:**

- A Rainha do Gelo (52) é o monstro de campo mais forte, não o mais forte do jogo: os eventos têm monstros até o nível 210 (conferido em `DevilSquareRules.cs`).
- Das 48 armas que caem, 30 têm monstro de campo hoje (não 33); contando eventos e invasões, 43. Do nível 37 ao 41 não há monstro de campo. Cinco não caem em lugar nenhum hoje: Podão Infernal (vendido em Devias), Estrela de Cristal, Lança Dracônica, Quebra-Espadas e Flamberga. Os buracos fecham com os mapas da Era 15.
- A Espada Divina do Arcanjo, como arma equipável, sai da Caixa de Kundun +4 nos dados de versão posterior; no Castelo de Sangue ela é item de missão. A Haste Real Ancestral não tem origem em nenhuma fonte consultada e é de fora da era.
- A Maça de Ferro no Hanzo: o especialista considera erro de digitação da fonte e que o Hanzo vende a Maça (hipótese forte, sem segunda fonte).
- A vendedora de Devias do original também vende o set do Dragão +3. Não faz parte desta decisão.
- Pelas datas do OpenMU, a Quebra-Trevas, a Espada Divina e a Lança Dracônica são anteriores à era do projeto, e não posteriores; isto muda a conta de "42 ou 51" e fica para essa decisão.

**O que o especialista não conseguiu verificar:** quantas mortes por minuto o jogador faz (logo, o Zen por hora); a chance de queda dos servidores oficiais da época; os preços da época numa segunda fonte.

**Duas decisões que ele recomenda abrir depois, separadas desta:** (1) a economia de Zen (manter o Zen de hoje com o preço do original, ou voltar o Zen dos monstros ao do original); (2) a chance de queda de 3% da #25 (manter até medir).

## O que o Diretor aprova se disser sim

A alternativa **A com os cinco ajustes acima**: nível de item próprio em cada arma; monstro solta as armas do nível dele até 11 abaixo, melhoradas como no original; Hanzo com as 13 armas dele e as três lanças de hoje; vendedora nova em Devias com as 8 dela; preço pela conta do original; exigência de pontos que cresce com o +1; máquina do Caos com as chances de hoje.

## Impactos

- **No jogo:** o cavaleiro compra as armas fracas em Lorencia e as médias em Devias, e caça as fortes. Das nove armas de hoje: a 901, a 902 e a Espada Curta continuam no Hanzo; a 903 (Lâmina Larga) entra no Hanzo; a 904 (Espada Gigante) entra em Devias; a Lança do Dragão sai da loja (no original só cai de monstro); o Machado do Dragão do Caos continua só na máquina.
- **No código:** `ItemCatalog.cs` (campo de nível de item; a queda passa a usá-lo e a devolver o +nível), `InvasionRules.cs` (caixas), `ShopCatalog.cs` (preço e os estoques; NPC novo em Devias; venda e conserto acompanham o preço), `ChaosMixRules.cs` (valor de referência), `InventoryRules.cs` (exigência que cresce com o +1), testes de tudo isso, e a posição do NPC no cenário de Devias. Fica para a hora do código: se a regra do nível de item vale só para as armas do cavaleiro ou para todos os itens.
- **Em decisões aprovadas:** ajusta a #68 (lojas e preços) e a #63 (margem da queda) para as armas do cavaleiro; mexe no valor usado pela #71 sem mudar as chances; mantém a #107; depende da #170. A loja do Hanzo passa a ter dois tipos de preço: armas do cavaleiro pela conta do original, o resto pela conta de hoje.
- **Em custo e prazo:** dados, testes e um NPC a mais; nenhum crédito pago.

## Consequências de não decidir agora

A #170 não pode entrar no jogo: sem esta regra, tirar o nível exigido faria qualquer monstro soltar qualquer arma do cavaleiro e deixaria todas a 203 Zen. O desenho das armas não depende disto e pode seguir.

## Decisão do Diretor

**Aprovada em 2026-12-07: alternativa A, com os cinco ajustes do especialista.** À pergunta "Você aprova a alternativa A com os cinco ajustes?", o Diretor respondeu: "Sim". Antes, no mesmo dia, ele tinha dito: "Pode ser A a mais consulta o especialista pra não ter dúvida do que cai ficar melhor".

O que fica valendo para as armas do cavaleiro: (1) cada arma tem um nível de item próprio, separado da exigência de uso; (2) o monstro solta as armas do nível dele até 11 abaixo, e a arma vem com +1 a cada 3 níveis do monstro acima do nível dela, até +3; (3) a exigência de pontos cresce com o +N da arma, como no original; (4) o preço segue a conta do original; (5) o Hanzo vende as 13 armas dele e continua com as três lanças de hoje (#107), e uma vendedora nova em Devias vende as 8 dela; as outras só de monstro, evento ou máquina; (6) a Máquina do Caos ganha um valor de referência próprio, para as chances ficarem como hoje. Recusadas: B (loja só com as iniciais) e C (tudo na loja).

**Não decidido aqui:** 42 ou 51 armas (três delas são anteriores à era do projeto); o dano; a economia de Zen e a chance de queda de 3% da #25 (o especialista recomenda abrir as duas depois); os nomes em português; se o nível de item vale só para as armas do cavaleiro ou para todos os itens (fica para a hora do código). **Não implementado:** o servidor do Diretor estava aberto; nenhum código mudou.
