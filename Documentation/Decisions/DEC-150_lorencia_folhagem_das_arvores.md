# DEC-150 — Lorencia: como refazer a folhagem das duas árvores com folhas

| Campo | Valor |
|---|---|
| **Identificador** | DEC-150 |
| **Título** | Lorencia: como refazer a folhagem da árvore de folha larga e do pinheiro, e se entra material grátis de terceiros |
| **Status** | APROVADA |
| **Data** | 2026-12-05 (da proposta) · 2026-12-05 (da decisão) |
| **Substitui / substituída por** | — |

## Contexto

As três árvores foram geradas no Tripo a partir das imagens do Diretor (decisão #145). No passeio de teste, o Diretor aprovou a árvore seca e recusou as outras duas (decisão #149): "não gostei do estilo delas", "tem que refazer as folhagens, tá muito estranhas, não ficou nada parecida com as referências". Pediu também que se pesquisasse onde baixar modelos grátis que possam ser usados no projeto.

O defeito tem causa conhecida: o Tripo gera malha fechada. Folhagem fina (milhares de folhas pequenas) vira meia dúzia de folhas grandes e chapadas. Os troncos e as raízes saíram bons. Nos jogos, folhagem assim é feita de outro jeito: placas finas com a imagem de um galho com folhas e fundo transparente, espalhadas pela copa.

A regra do projeto é "arte 100% própria" (`CLAUDE.md`), escrita para proibir material da Webzen. Ela não fala de material grátis de terceiros com licença livre; por isso esta decisão é do Diretor.

**Os modelos do próprio jogo não podem ser usados**, de graça ou não: são da Webzen. Sites que oferecem "árvore do MU" para baixar distribuem arquivo tirado do jogo.

## Problema

Como refazer a folhagem das duas árvores, e se o projeto aceita material grátis de terceiros com licença CC0 (domínio público: uso comercial liberado, sem obrigação de crédito).

## Alternativas

### A — Refazer a copa aqui, com placas de folhas, usando imagens de folha CC0

Mantém o tronco e a raiz já gerados. A copa é refeita no Blender com placas de galho com folhas, como nas referências. A imagem das folhas vem do Poly Haven (galho de folha larga do `island_tree_02`, ramo de pinheiro do `fir_tree_01`), que publica tudo em CC0.

- **Prós:** é o jeito que dá folhagem densa e fina como a das referências; não gasta crédito do Tripo; a árvore fica leve (meta: até 3.000 triângulos); só a imagem da folha é de terceiros, o desenho da árvore continua nosso.
- **Contras:** entra no projeto, pela primeira vez, um arquivo que não foi feito por nós (a imagem da folha); o resultado depende de montagem manual e pode precisar de mais de uma rodada até você aprovar.

### B — Mesma montagem, mas com a imagem das folhas feita por você no ChatGPT

Igual à A, trocando a origem da imagem: você gera no ChatGPT um galho com folhas (e um ramo de pinheiro) em fundo liso, a partir de texto.

- **Prós:** arte 100% própria, sem exceção à regra; mesmo ganho de leveza e de aparência.
- **Contras:** depende de você gerar e enviar duas imagens; imagem gerada costuma vir com fundo que precisa ser recortado, e o recorte de folha fina pode ficar serrilhado.

### C — Baixar árvores prontas e grátis

Duas fontes com licença CC0 conferida:

- **Poly Haven** (`island_tree_02`, `tree_small_02`, `fir_tree_01`): fotografadas de árvores reais, as mais parecidas com as referências (a `island_tree_02` tem até o tronco torcido). Feitas para cinema: de 1,7 a 7,8 milhões de polígonos e de 32 a 250 MB cada uma.
- **Quaternius, Stylized Nature MegaKit**: 40 árvores leves, prontas para jogo, 99 MB o pacote. Estilo de desenho animado, colorido e arredondado.

- **Prós:** nenhum trabalho de modelagem na Quaternius; aparência realista no Poly Haven.
- **Contras:** as do Poly Haven precisam perder mais de 99% dos polígonos para caber no jogo (são 549 árvores com folhas no mapa), com resultado incerto; as da Quaternius não se parecem com as referências nem com o resto do cenário; nos dois casos a árvore inteira deixa de ser nossa.

### D — Gerar de novo no Tripo

- **Prós:** nenhum.
- **Contras:** gasta crédito (estimativa de referência: 15 a 45 por geração, duas gerações) e o defeito tende a se repetir, porque vem do tipo de malha que o Tripo faz.

## Recomendação técnica

**A.** É a que resolve a causa do defeito, não gasta crédito e mantém o tronco que já ficou bom. A exceção à regra de arte própria é pequena e delimitada: só imagens de folha, só CC0, com a origem e a licença anotadas num arquivo junto da peça. Se você preferir não abrir exceção nenhuma, a **B** dá o mesmo resultado com um passo a mais seu.

Recomendação do Game Director; nenhum especialista foi consultado (a escolha é de direção de arte e de regra do projeto, não de técnica).

Não verificado: nada foi baixado; a quantidade de polígonos da versão mais leve dos modelos do Poly Haven não foi medida; não testei a montagem em placas nestas árvores.

## Impactos

- **No jogo:** nenhum agora (o piloto ainda não está no jogo). Quando entrar, as árvores com folhas ficam mais leves e com copa que deixa ver através.
- **No código:** nenhum no jogo. No piloto, dois arquivos de árvore trocados e, na A, um arquivo de origem e licença.
- **Em decisões aprovadas:** a A e a C abrem exceção à regra "arte 100% própria" do `CLAUDE.md` para material CC0; a regra passaria a dizer isso. A #143 (conceito no ChatGPT, depois Tripo) continua valendo para o resto.
- **Em custo e prazo:** A, B e C sem crédito do Tripo; D gasta.

## Consequências de não decidir agora

As duas árvores recusadas continuam no passeio de teste como estão. As outras peças aprovadas seguem normalmente; a etapa de levar o piloto para o jogo pode começar sem as árvores com folhas.

## Decisão do Diretor

**Aprovada a alternativa A em 2026-12-05.** Palavras do Diretor, à pergunta "como refaço a folhagem: com folhas grátis CC0 do Poly Haven (minha recomendação) ou com imagens que você faz no ChatGPT?": "Pode ser a opção A".

O que fica valendo: a copa da árvore de folha larga e do pinheiro é refeita com placas de folhas sobre o tronco já gerado; as imagens de folha vêm do Poly Haven (CC0). A regra "arte 100% própria" passa a aceitar **imagens de folha com licença CC0**, com a origem e a licença anotadas junto da peça. A exceção não vale para modelos inteiros, nem para outro tipo de material, nem para outra licença: qualquer ampliação é decisão nova.
