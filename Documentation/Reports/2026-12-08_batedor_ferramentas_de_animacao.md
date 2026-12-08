# Parecer do batedor: ferramentas e repositórios para animação e criação

**Data:** 2026-12-08. **Rodada só de pesquisa: nada foi baixado, clonado nem instalado.** Resumo, feito pelo Game Director, do parecer do agente `github-scout`. Estrelas, licença e última atividade vieram da API do GitHub no dia; o que não foi conferido está marcado.

**Pergunta do Diretor (literal):** "Tem alguma ferramenta algum repositório no Github que possa ser baixado pra ajudar no processo de animação pra ajudar os processos de criacao"

## Conclusão em uma frase

O que mais rende não precisa de download: o Godot 4.7.2 que já usamos traz cinemática inversa pronta e gravação de vídeo quadro a quadro, e o cliente hoje não usa nenhuma das duas. Fora isso, pouca coisa vale a pena: um complemento de retarget para o Blender, o validador de glTF e a biblioteca de animações CC0 da Quaternius.

## Regra que vale para tudo aqui

Estimador de pose só em vídeo de **pessoa de verdade** (o Diretor se filmando). Em cima dos vídeos do MU continua proibido: nada é extraído nem gerado a partir do jogo original.

## A. Dentro do Godot

| Candidato | O que faz | Licença | Veredito |
|---|---|---|---|
| Nós embutidos do Godot 4.6+ (`TwoBoneIK3D`, `LookAtModifier3D`, `CopyTransformModifier3D`, `RetargetModifier3D`, `LimitAngularVelocityModifier3D`) | Perna com alvo no chão (base para travar o pé), segunda mão seguindo o cabo da arma, cabeça olhando o alvo, suavizar trancos | MIT (o motor) | **Usar** — é mudança no cliente; quem desenha é o `software-architect`. Não existe "trava de pé" pronta: a lógica de quando travar é nossa |
| Movie Maker do Godot (`--write-movie`, `--fixed-fps`, `--quit-after`) | Grava a prova de cada clipe sempre igual, sem filmar à mão | MIT | **Usar** |
| `GuilhermeGSousa/godot-motion-matching` | Motion matching (C++) | MIT | Descartar por ora: ~205 MB, exige compilar e banco grande de clipes; o andar do MU é de clique |
| `monxa/GodotIK` | IK FABRIK | MIT | Descartar: o motor já traz |

## B. Criação fora do jogo

| Candidato | O que faz | Licença | Veredito |
|---|---|---|---|
| `Mwni/blender-animation-retargeting` (~64 KB) | Adapta animação pronta ao nosso esqueleto no Blender, com correção de pé e mão | GPL-3 (ferramenta dentro do Blender; a animação que sai não herda) | **Testar** — compatibilidade com o nosso Blender não confirmada |
| `pKrime/Expy-Kit` (~544 KB) | Converte e casa esqueletos (Mixamo, Rigify) | GPL-3 | Testar só se o anterior falhar |
| `donmccurdy/glTF-Transform` + `KhronosGroup/glTF-Validator` | Confere o `.glb` que o `gerar.py` grava à mão (erro de dado, quaternion, tempo) e lista clipes e durações | MIT / Apache-2.0 | **Usar** como ferramenta interna (dependência npm de ferramenta) |
| `mikedh/trimesh` (pip) | Medir por malha a arma e o braço entrando no corpo em todos os quadros | MIT | Testar |
| `google-ai-edge/mediapipe` (pip, não clonar) | Pontos do corpo a partir de vídeo de pessoa | Código Apache-2.0; licença do arquivo do modelo não conferida | Testar, só com vídeo de pessoa |
| `Phylliade/ikpy`, `open-mmlab/mmpose`, `freemocap`, `EasyMocap`, pygltflib | — | várias | Descartar (o nosso `rig.py` já faz mais, dependência pesada, AGPL ou registro exigido) |
| GVHMR, WHAM, 4D-Humans | Corpo 3D a partir de vídeo | Modelo de corpo SMPL: uso comercial proibido | **Descartar** |
| Cascadeur (programa, fora do GitHub) | Animação com física | Plano grátis não é comercial e não exporta glTF; Indie ~US$ 19/mês | Só com o "sim" do Diretor (pago) |
| Rokoko Vision (serviço) | Vídeo vira captura | Envia vídeo para fora | Só com o "sim" do Diretor |

## C. Bancos de movimento

| Banco | Licença | Pode ir no jogo? | Veredito |
|---|---|---|---|
| Quaternius Universal Animation Library 1 e 2 (edição grátis) | CC0 | Sim, sem atribuição | **Usar** — combos de golpe "armados"; esqueleto diferente do nosso, precisa de retarget; lista de clipes e nomes de osso não conferidos |
| CMU Mocap | "Free for all uses" (lido por busca; o site deu erro de certificado) | Sim | Testar — pouca espada; bom para andar, virar, cair |
| Mixamo (Adobe) | "Royalty free" em jogos; texto das restrições não abriu | Sim, embutido (não conferido no texto oficial) | Testar — exige conta Adobe; quem baixa é o Diretor |
| 100STYLE | CC BY 4.0 | Sim, com atribuição | Só com o "sim" do Diretor |
| LAFAN1, Bandai-Namco, AMASS e afins | Não comerciais | Não | Descartar |

Não foi achado banco livre com espada e escudo, lança ou duas armas, fora os combos genéricos da Quaternius.

## D. Criação em geral

`HungryProton/scatter` (MIT, espalhar capim e pedra) fica para testar depois. `Terrain3D` e `meshoptimizer`: só leitura. `gdquest-demos/godot-shaders`: não baixar antes de ler a licença.

## Ordem sugerida, com o "sim" do Diretor

1. Sem download: IK do Godot no herói (pés e mão de apoio) e Movie Maker para as provas.
2. Quaternius UAL2 e UAL1, edição grátis, para `Research/CC0/quaternius/` com `ORIGEM.txt`.
3. `Mwni/blender-animation-retargeting` para `Research/GitHub/`.
4. glTF-Transform e glTF-Validator como ferramenta de conferência depois do `gerar.py`.
5. Expy-Kit, só se o item 3 falhar.

## Observações do batedor sobre o que já temos

- O pé escorrega quando a velocidade do herói não bate com a passada do clipe; casar as duas resolve antes de qualquer biblioteca (parte disso entrou na decisão #178).
- O tranco entre clipes vem da troca de tempo fixo entre poses muito diferentes; uma árvore de animação com troca por par de clipes custa menos que um complemento.
- A conta do Tripo tem rig e movimentos prontos com retarget: vale um teste com créditos para monstros e NPCs, pelo padrão do projeto.

## Não conferido

Licença do arquivo de modelo do MediaPipe; texto oficial das restrições do Mixamo; FAQ da CMU no próprio site; lista de animações e nomes de osso da Quaternius; compatibilidade dos complementos com o nosso Blender; licença do godot-shaders.
