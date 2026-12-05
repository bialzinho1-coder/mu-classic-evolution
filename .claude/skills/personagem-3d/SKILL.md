---
name: personagem-3d
description: Cria e integra personagens 3D no MU Classic Evolution - corpo-base, rig, animações, armadura em peças, armas, monstros e a ligação com o Godot, com as regras de pose e movimento do MU. Use para qualquer trabalho de modelo ou animação de herói, monstro ou equipamento.
argument-hint: "[personagem, monstro ou peça]"
---

# Criar e integrar um personagem 3D

## Regras que não se negociam

- Arte 100% própria. Nada extraído, importado ou gerado a partir de arquivo ou imagem do jogo original.
- O desenho segue o MU original (o monstro é aquele monstro, o set é aquele set); só o estilo muda. As folhas de conceito e os vídeos do usuário são a referência do visual que ele aprova.
- A arte nasce pelo padrão da decisão #143 (`Documentation/Workflows/PIPELINE_DE_ARTE.md`): pedido de arte, imagem de conceito gerada e aprovada pelo usuário, e só então o modelo. As regras de corpo, rig e pose desta skill valem a partir do modelo.
- **Créditos pagos** (Tripo, imagem, vídeo): motivo e estimativa antes, "sim" do usuário, uma geração por vez. Referência medida no projeto: cerca de 65 créditos por personagem completo no Tripo.
- Um trabalho no Blender por vez.
- Mecânicas antes do visual: confirme com o Director que este trabalho visual está liberado.

## Ordem do trabalho

1. **Referência.** Reúna o que o usuário forneceu e o que os documentos dizem (`Documentation/EQUIPAMENTOS_*`, decisões #88 e #127 em diante para o padrão do Dark Knight).
2. **Corpo-base** sem armadura, em proporção de gente.
3. **Peças separadas**: elmo, armadura, calça, luvas e botas, cada uma um objeto independente que veste o corpo-base.
4. **Rig** com esqueleto compatível com o dos outros heróis, para reaproveitar animações.
5. **Animações** no ritmo do MU: parado, andar, correr, golpe, levar dano, morrer.
6. **Exportar** e ligar no Godot: peças trocando com o inventário, arma na mão, troca de animação.
7. **Conferir dentro do jogo**, pela câmera do jogo.

## Pose e movimento (como no MU)

- Em pé, ereto e simples. Sem guarda de combate agachada.
- Braços em A no repouso; arma apontada para o chão.
- O golpe segura a pose no fim.
- A corrida inclina o corpo para a frente.
- O pé não desliza: o passo da animação bate com a velocidade com que o servidor move o personagem.

## Medir antes de mostrar

Meça, não confie no olho de uma vista só:

- Joelho: dobra para a frente, sem hiperextensão.
- Punho e pegada: mão fechada na arma, sem atravessar o cabo.
- Pés: no chão em todos os quadros de apoio.
- Rosto: visível e inteiro ao aproximar a câmera.
- Peças: sem buraco nem sobreposição nas emendas.

## Cuidados no Blender

- As cenas dos heróis dividem nomes de objeto. Nunca apague por nome fora da cena de trabalho.
- Os `.blend` não são versionados (ficam em `Tools/Blender/`, só na máquina). Os scripts `.py` e os arquivos exportados para `Client/Assets/` são.
- Ao rodar script no Blender, procure nós de material pelo tipo, não pelo nome.

## Entrega

Imagens da câmera do jogo (parado, andando, golpeando), as medições, os créditos gastos e o que ficou de fora.
