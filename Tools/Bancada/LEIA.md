# Bancada de Animação

Página para **ver, medir e aprovar** as animações do herói (Dark Knight, `hero_knight.glb`) sem abrir o jogo nem o Blender. Usa o three.js como ferramenta, não como motor (decisão #166); ele é carregado da rede (jsDelivr, 0.170.0), então a página precisa de internet.

## Como abrir

Dois cliques em `BANCADA_DE_ANIMACAO.bat` (na raiz). Ele liga `servir.py` em `http://127.0.0.1:8766/` e abre o navegador. Fechar a janela preta desliga. Pela linha de comando: `python Tools/Bancada/servir.py --porta 8766 --abrir`.

O servidor só escuta no próprio computador e lê o herói, as armas, `aparencia.json` e `pegadas.json` **direto** de `Client/Assets/Models/` (nada é copiado). Os nomes dos itens e as regras de mão (`ItemCatalog.IsTwoHanded`, `DualWieldRules`) ele lê do código do servidor do jogo, a cada abertura.

## Na tela

- **Esquerda:** arma da mão direita e o que vai na esquerda (escudo, segunda arma ou nada). A bancada monta como o jogo (`montagem.js`, traduzido de `Game.Weapons.cs` e `WeaponLooks.cs`): mesmos ossos, mesmas pegadas, mesma escolha de postura e de clipe por trás de cada nome. A lista mostra cada nome que o jogo pede (Idle, Attack...) com o clipe que toca de fato (→ Idle2H) e o veredito gravado. "Todos os clipes" lista os 34 do arquivo.
- **Centro:** câmera livre, câmera do jogo (ângulo e distância de `Game.cs`, abertura de 45°) e câmera do jogo no zoom mais perto. "Girar herói 45°" vira o herói para ver de outros lados com a câmera do jogo. **Medidor de ângulos:** transferidor no chão (0° = frente do herói, + = para a direita dele) e arco em pé (0° = horizontal, + = para cima), de lado ou de frente. "Armadura 1" troca o corpo-base pelo set 1 (as medidas são sempre do corpo-base).
- **Embaixo:** tocar/pausar (espaço), quadro a quadro (← →), velocidade de 0,25× a 1×, quadro e tempo. A faixa acima da barra marca os quadros com aviso (vermelho/amarelo), o acerto do golpe (dourado, regra do jogo: 32% do clipe, Golpe Furioso 0,50/1,2, ou o "tempos" de `aparencia.json`) e o rastro quando a tabela dá. Clicar na faixa vai ao quadro.
- **Direita:** cada medida com o valor do quadro atual e o **pior quadro do clipe** (clicar leva até ele); a junta com problema ganha uma bola vermelha ou amarela no boneco. Embaixo, **Aprovar / Reprovar** com nota: grava em `aprovacoes.json` (data, clipe, nome, postura, itens, veredito, nota e o resumo dos avisos; sem nome de usuário).

## O que cada aviso mede (todos em medidas do jogo: modelo × 1,8)

Os números ficam em um só lugar, `LIMITES` no topo de `pagina/contas.js`, com o motivo de cada um. "Provisório" = proposto pela bancada, sem regra escrita na equipe.

| Aviso | Conta (de onde veio) | Amarelo | Vermelho |
|---|---|---|---|
| Punho (mão × antebraço) | `medir.py` punho_ | > 24° (rig.py WRIST_LIMIT; crítico 2026-12-07) | > 40° (provisório) |
| Cotovelo | `bracos.py` cotovelo e lado | < 5° ou > 150° ou de lado > 12° (bracos.py LIMITS) | < 0° (dobrou ao contrário) |
| Joelho para a frente | `medir.py` joelho_frente_ | < 0 cm | < -1 cm (provisório) |
| Palma ao cabo / fora do cabo | `medir_armas.py` hand_on | > mão direita + 3 cm (provisório) | fora do cabo ou > mão direita + 6 cm (relato 2026-12-08) |
| Ponta da arma ao chão | `medir_armas.py` blade | < 2 cm (provisório) | < 0 cm (relato 2026-12-08) |
| Lâmina ao corpo | `medir_armas.py` blade_gap | < 5 cm (provisório) | < 2 cm (provisório) |
| Pé afunda | `medir.py` sola_ | < -1 cm | < -2,5 cm (provisórios) |
| Pés flutuam (os dois no ar) | `medir.py` sola_ | > 1,5 cm (folga de stance_stats) | > 5 cm (provisório); não conta em Run e Death |
| Quadril de lado (só parado) | `medir2.py` quadril_lado | amplitude < 3 cm (estátua) ou > 12 cm (provisórios; aprovado: 6,4) | – |

A conferência contra os scripts está em `VALIDACAO.md` (diferença 0 nos casos medidos). Para repetir: `python testes/referencia.py saida/referencia.json` e `node testes/validar.mjs`.

## O que a bancada NÃO faz

- Não cria nem corrige animação; não grava nada no modelo.
- Não julga beleza, ritmo nem se o golpe "pesa": só mede o corpo. Quem aprova é o Diretor.
- Não mede o rosto para a câmera, o pé deslizando no chão (precisa da velocidade do jogo; `medir.py` faz), nem a mistura entre clipes que o jogo faz ao trocar de postura.

## Limites conhecidos

- Só o `hero_knight.glb` (Dark Knight). Outra classe precisa de outro arquivo e das pegadas dela.
- A tela anima pelo three.js (rotação por slerp); as medidas vêm do quadro exato por `glb.js` (lerp normalizado, igual aos scripts). Entre chaves pode haver décimos de grau de diferença entre o que se vê e o número.
- O escudo segue a regra de `MountShield`, mas não foi comparado lado a lado com o jogo.
- O herói inteiro com as texturas pesa algumas centenas de MB no navegador; sem sombras e com no máximo 1,5× de resolução.
- `saida/` fica fora do git (referência e tabela da validação). `aprovacoes.json` vai para o git.
