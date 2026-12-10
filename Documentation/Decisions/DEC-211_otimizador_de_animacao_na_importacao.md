# DEC-211 — Otimizador de animação na importação do herói: desligar ou manter

| Campo | Valor |
|---|---|
| **Identificador** | DEC-211 |
| **Título** | O Godot retira chaves das animações do herói ao importar: desligar o otimizador ou manter |
| **Status** | APROVADA (alternativa A) |
| **Data** | 2026-12-10 (da proposta) · 2026-12-10 (da decisão) |
| **Substitui / substituída por** | — |

## Contexto

A Entrega 4 da Bancada de Animação (#210, plano #204) comparou em números o golpe de duas armas (`AttackDual`) na bancada e no Godot, numa cena de teste. Nos quadros inteiros conferidos as âncoras da lâmina bateram em até 1,2 mm. Quatro medidas da espada direita ficaram fora das tolerâncias propostas: amostras do rastro (6,3 cm, no quadro 7), ponto do disparo da rajada (1,3 cm), direção do disparo (1,56°) e posição de uma partícula (1,7 cm).

O que foi apurado:

- A revisão do QA mostrou que o erro é zero nos quadros 6 e 8 e máximo exatamente no quadro 7, e que retirar do cálculo a chave de rotação do ombro direito nesse quadro reduz o maior erro de 63,3 mm para 1,8 mm.
- Um roteiro de diagnóstico sem tela (`Tools/Efeitos/chaves_do_clipe.gd`) leu o clipe como o Godot o guardou: das 557 chaves do arquivo de animação nas trilhas comuns, o clipe importado tem 535. Faltam 22, em 10 trilhas. O ombro direito não tem os quadros 7, 14, 22 e 23.
- As opções de importação do modelo do herói não trazem nenhum ajuste por animação (`_subresources={}`).

O que é dedução e o que não foi conferido:

- **Dedução:** quem retira as chaves é o otimizador de animação do importador do Godot, ligado por padrão. Não foi visto agindo.
- Só o `AttackDual` foi lido. Os outros clipes do herói, e os modelos de monstros e das outras classes, não foram.
- O que foi lido é a importação da cópia de teste, que usa o mesmo arquivo de opções do jogo; o cache de importação do jogo em si não foi lido.
- Não foi verificado se a diferença é perceptível a olho no jogo. São centímetros na ponta da espada, durante cerca de um quadro, no trecho mais rápido do golpe.
- A opção exata do Godot 4.7 que desliga o otimizador (e se vale por modelo ou por animação) não foi conferida na documentação.

## Problema

O jogo toca as animações do herói com menos chaves do que o arquivo de animação tem. Isso deve ser corrigido na importação, ou aceito?

## Alternativas

### A — Desligar o otimizador na importação do herói

Mudar as opções de importação do modelo do herói para o Godot guardar todas as chaves, e reimportar.

- **Prós:** o jogo passa a tocar exatamente o que foi feito e medido na bancada; a comparação bancada × Godot fecha sem ressalva; vale para todos os clipes do herói de uma vez.
- **Contras:** mexe no arquivo de opções de importação, que é reescrito pelo editor do Diretor, e pede uma reimportação pelo editor; o movimento de todos os clipes do herói muda um pouco (para o que está no arquivo); mais chaves guardadas: o herói passaria de 27 076 para 38 943 chaves (medido em 2026-12-10).

### B — Manter como está e registrar a diferença

Nada muda no jogo. A bancada continua acusando as chaves retiradas como aviso técnico.

- **Prós:** nenhuma mudança no jogo nem em arquivo do editor.
- **Contras:** o que se aprova na bancada não é exatamente o que o jogo toca; efeitos ancorados na lâmina (rastro, impacto) nascem alguns centímetros fora no trecho mais rápido; a comparação fica sempre com medidas fora.

### C — Manter o otimizador e apertar a tolerância dele

Deixar o otimizador ligado, com erro permitido menor.

- **Prós:** meio-termo entre tamanho e fidelidade.
- **Contras:** pede experimentar valores e medir de novo a cada um; continua não sendo exatamente o arquivo; mesmo custo de reimportar da alternativa A.

## Recomendação técnica

O Game Director e o QA recomendam **A**, em dois passos: primeiro ler os outros clipes do herói com o mesmo diagnóstico, para saber o tamanho do efeito; depois desligar o otimizador só no modelo do herói, reimportar e repetir a comparação. Motivo: a bancada existe para mostrar o que o jogo toca; com a importação retirando chaves, as duas coisas divergem sem ninguém ter escolhido. Recomendação não é aprovação.

## Impactos

- **No jogo** (o que muda para o jogador): na A e na C, os movimentos do herói passam a seguir o arquivo de animação; a diferença esperada é de centímetros em trechos rápidos. Na B, nada.
- **No código** (sistemas e arquivos): nenhum código. A e C mudam as opções de importação do modelo do herói e o cache de importação.
- **Em decisões aprovadas** (quais são revistas, ou nenhuma): nenhuma.
- **Em custo e prazo:** A — pequeno: uma mudança de opção, uma reimportação pelo editor e uma nova rodada de comparação com o jogo fechado. C — médio. B — zero. Nenhuma usa crédito pago.

## Consequências de não decidir agora

Nada fica parado. Por padrão vale a B: a comparação bancada × Godot continua com quatro medidas da espada direita fora e os avisos de chaves retiradas, e qualquer efeito ancorado na lâmina, quando for ligado no jogo, herda essa diferença.

## Andamento

- 2026-12-10: apresentada ao Diretor no formato de sete pontos. Perguntado "Autorizas o primeiro passo, ler os outros clipes do herói antes de decidir?" (opções "Sim, mede primeiro", "Manter como está", ou A direto, ou C), ele respondeu: "Sim, mede primeiro". Autorizada **só a medida**; a escolha entre A, B e C continua em aberto.

- 2026-12-10: **medida feita nos 34 clipes do herói** (`node Tools/Bancada/cli.mjs chaves-heroi`, a partir das chaves lidas do clipe importado, sem tela). A reconstrução foi validada contra a execução real do `AttackDual` no Godot: espada direita 6,332 cm reconstruído × 6,332 cm medido (quadro 7); esquerda 0,152 × 0,152 cm.
  - No herói inteiro o Godot guardou 27 076 das 38 943 chaves do arquivo: retirou 11 867 (30%). As chaves que ficaram têm os mesmos valores do arquivo (maior diferença 0,000005°).
  - Cinco clipes se afastam mais de 1 cm do arquivo por causa das chaves retiradas: `SkillSlash2H` (ponta da espada, 10,7 cm, 75 ms acima de 1 cm), `AttackDual` (ponta direita, 6,3 cm, 50 ms), `SkillSpin2H` (punho esquerdo, 5,2 cm, 208 ms), `SkillSpin` (punho esquerdo, 5,1 cm, 175 ms) e `SkillDefense` (ponta direita, 4,4 cm, 50 ms).
  - Os outros 29 ficam abaixo de 1 cm pelas chaves retiradas: andar 0,4 cm, correr até 0,9 cm, parado 0,2 cm, mortes até 0,35 cm, demais golpes e habilidades até 0,9 cm.
  - Achado à parte: em três golpes muito rápidos (`Attack2H` 3,0 cm, `SkillRage` 2,1 cm, `SkillSlash` 1,8 cm) a diferença vem do jeito de interpolar entre quadros (a bancada usa interpolação linear normalizada; o Godot, esférica), não das chaves. Isso é da bancada, não do jogo, e não depende desta decisão.
  - Suposições: o Godot interpola entre as chaves dele com interpolação esférica na rotação e linear na posição (tirado da concordância com a execução real, não lido no código do Godot); só o `AttackDual` foi tocado de verdade no Godot; os valores vêm da importação da cópia de teste (mesmo arquivo de opções do jogo); "1 cm" é um limiar de leitura, não um limite de qualidade.
  - Documentação oficial do Godot (página de configuração de importação de cenas 3D, lida em 2026-12-10; a página "stable" é da versão 4.8, o projeto usa a 4.7.2): na importação roda um otimizador que reduz o tamanho da animação, e a recomendação é mantê-lo ligado a menos que se suspeite de animação quebrada; ele é ajustado nas opções avançadas de importação, por animação. A página não diz como ele reduz nem os valores padrão: que ele retire chaves continua sendo dedução.

- 2026-12-10, depois do "entao desliga": **otimizador desligado e herói reimportado.**
  - O que mudou no projeto: em `Client/Assets/Models/hero_knight.glb.import`, `_subresources` passou de `{}` para `nodes` → `PATH:AnimationPlayer` → `optimizer/enabled: false`. Nenhum outro modelo foi alterado.
  - O Godot não reimporta por mudança feita à mão no arquivo de opções; foi preciso afastar o arquivo importado antigo do herói (guardado fora do repositório) e rodar a importação sem tela.
  - **Correção de um número dito ao Diretor antes da decisão:** eu disse que o custo seria "guardar de volta 11.867 poses". Errado. Com o otimizador desligado o Godot guarda **todos os quadros de todas as trilhas**: 78 493 chaves, contra 27 076 antes (o arquivo de animação tem 38 943). A cena importada do herói passou de 2 248 193 para 2 492 116 bytes (+11%). O custo em memória e em tempo de quadro no jogo não foi medido.
  - Conta refeita com as chaves novas (`chaves-heroi`): 0 chave retirada e afastamento de 0,00 cm nos 34 clipes.
  - **Achado sobre a cópia de teste:** a pasta de importação da cópia de teste é a mesma do jogo (junção). Então (a) o que foi lido antes como "importação da cópia" já era a importação do próprio jogo, e a ressalva "o cache do jogo não foi lido" deixa de valer; (b) a reimportação foi feita direto no projeto do jogo, com o jogo do Diretor aberto, o que não era a intenção (o plano dito a ele era fechar o jogo antes). O jogo aberto seguiu rodando; ele passa a usar o herói novo quando for reaberto.
  - Efeito colateral da importação, em arquivos que o Godot escreve (não mexer, não entram no commit sem ordem): 9 arquivos de opções de ícones tiveram o identificador regravado na forma canônica (mesmo número, outra grafia) e dois modelos que ainda não tinham sido importados (`lor_bufalo_carga.glb`, `mercador.glb`) ganharam arquivo de opções e texturas extraídas.

## Decisão do Diretor

> 2026-12-10, depois de ver a medida dos 34 clipes. Perguntado "Desligo o otimizador de importação no modelo do herói?" (opções "Sim, desliga no herói", "Manter como está", "Só nos cinco clipes", "Apertar a tolerância"), o Diretor perguntou "o que voce recomenda desligar ou deixar ligado?"; recebida a recomendação de desligar só no modelo do herói, com os prós e os contras, respondeu: "entao desliga". Aprovada a alternativa **A**: desligar o otimizador de animação na importação do modelo do herói, reimportar e medir de novo.
