# Validação das contas da Bancada (2026-12-09)

**Pergunta:** os avisos da bancada (`pagina/contas.js`) dão os mesmos números dos scripts de medição da equipe?

**Como foi conferido.** Os scripts de `Tools/Blender/heroi/` (`medir.py`, `bracos.py`, `medir2.py`, `medir_armas.py`) são numpy puro: não precisam do Blender, então rodaram direto no Python (o Blender não foi aberto). `testes/referencia.py` roda esses scripts; `testes/validar.mjs` roda no Node (v24) **o mesmo `contas.js` que a página usa**, com a arma montada pela regra do jogo (`montagem.js`). Os dois leem o mesmo `hero_knight.glb` e as mesmas armas de `Client/Assets/Models/Armas/` (iguais byte a byte às de `Documentation/Armas/producao/prontas/`, que `medir_armas.py` usa). Quadros: 30 por segundo, `round(duração × 30) + 1`, como `medir.py`.

```
python Tools/Bancada/testes/referencia.py Tools/Bancada/saida/referencia.json
node   Tools/Bancada/testes/validar.mjs
```

**Resultado: maior diferença 0,0000 em todas as medidas dos 4 casos** (tolerância 0,05). A tabela completa fica em `saida/validacao.txt` (fora do git).

## Lado a lado (mínimo .. máximo no clipe; bancada = scripts nos dois casos)

| Caso | Medida | Bancada | Scripts | Dif. |
|---|---|---|---|---|
| **Idle** (parado), 903 na direita | punho direito (°) | 15,52 .. 22,33 | 15,52 .. 22,33 | 0 |
| | cotovelo direito, flexão (°) | 8,00 .. 14,63 | 8,00 .. 14,63 | 0 |
| | joelho esquerdo, para a frente (cm) | 2,69 .. 5,68 | 2,69 .. 5,68 | 0 |
| | sola esquerda (cm) | -0,02 .. 0,02 | -0,02 .. 0,02 | 0 |
| | quadril de lado, amplitude (cm) | 6,43 | 6,43 (o crítico registrou 6,4 em 2026-12-07) | 0 |
| | lâmina ao corpo (cm) | 9,10 .. 15,00 | 9,10 .. 15,00 | 0 |
| **Attack** (golpe de uma mão), 903 | punho direito (°) | 0,56 .. 24,00 | 0,56 .. 24,00 | 0 |
| | cotovelo direito (°) | 11,40 .. 90,53 | 11,40 .. 90,53 | 0 |
| | joelho esquerdo, ângulo (°) | 138,64 .. 168,55 | 138,64 .. 168,55 | 0 |
| | ponta da arma ao chão (cm) | 19,42 .. 214,86 | 19,42 .. 214,86 | 0 |
| | palma direita ao cabo (cm) | 5,06 | 5,06 | 0 |
| **AttackDual**, 903 + 903 | punho esquerdo (°) | 2,37 .. 24,00 | 2,37 .. 24,00 | 0 |
| | palma direita / esquerda ao cabo (cm) | 5,06 / 4,84 | 5,06 / 4,84 | 0 |
| | pele da mão dentro do cabo D / E (cm) | 2,10 / 2,37 | 2,10 / 2,37 | 0 |
| | lâmina D / E ao corpo, mínimo (cm) | 14,96 / 16,20 | 14,96 / 16,20 | 0 |
| | ponta D / E, máximo (cm) | 257,14 / 256,75 | 257,14 / 256,75 | 0 |
| | quadros com a palma fora do cabo | 0 | 0 | 0 |
| **Attack2H**, 904 (a mais) | punho esquerdo (°) | 0,51 .. 40,16 | 0,51 .. 40,16 | 0 |
| | palma esquerda no cabo do espadão (cm) | 6,00 .. 6,14 | 6,00 .. 6,14 | 0 |
| | ponta ao chão, mínimo (cm) | 1,33 | 1,33 | 0 |

Os números do AttackDual e do Attack2H também batem com o que já estava gravado em `Documentation/Reports/2026-12-09_duas_armas/cliente/medir_dual_903.txt` (por exemplo punho_E 2,37..24,0; cabo_palma 4,84 e 5,06; lâmina ao corpo 14,96 e 16,2; punho_E do Attack2H 0,51..40,16).

Também conferido, para cada arma: o trecho do cabo, o raio do cabo e a guarda achados pela bancada são os de `medir_armas.Weapon` (diferença 0).

## O que pode não bater, e por quê

- **Nada não bateu nos casos conferidos.** As contas foram traduzidas linha a linha e a amostragem do clipe é a mesma de `glb.py` (rotação por lerp normalizado).
- **O boneco que aparece na tela** é animado pelo three.js, que interpola a rotação por *slerp*. Nos quadros exatos (k/30 s, onde estão as chaves dos clipes) a pose é a mesma; entre chaves pode haver diferença de décimos de grau. As medidas sempre vêm do quadro exato, não da tela.
- **Cotovelo de lado** dá 0,0 em todos os clipes: o gerador faz o cotovelo como dobradiça exata. A medida fica para quando entrar animação feita de outro jeito.
- **Avisos que a bancada já mostra nesses casos** (não são erro de conta): no Attack2H o punho esquerdo chega a 40,16° (passa de 40: vermelho num quadro, amarelo em outros) e a ponta do espadão desce a 1,33 cm do chão (amarelo, provisório). Com o 904, os clipes sem versão 2H (SkillDown etc.) deixam a mão esquerda fora do cabo em todos os quadros — o mesmo "esq. solta" do relato de 2026-12-08 (`medidas.txt`).
- **Não conferido:** a pose da tela contra o jogo rodando (Godot), e o escudo no antebraço (a regra de `MountShield` foi traduzida, mas não foi fotografada lado a lado com o jogo).
