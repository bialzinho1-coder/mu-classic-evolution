# DEC-182 (embalo): conferência, rodada 2

Crítico do Projeto, 2026-12-08. Conferi só as correções, na cópia de teste (C:\tmp\mu178, DLL de 14:49:42) e em C:\tmp\mu182srv. Não compilei nem rodei nada no projeto real.

VEREDITO GERAL: **APROVADO COM RESSALVAS.** Pode entrar no cliente de verdade e ser mostrado ao Diretor, desde que a regra entre junto com o teste dela (ver G1).

## O QUE CONFERI (tudo medido ou visto por mim)
- Rodei de novo `dotnet test` na cópia isolada C:\tmp\mu182srv\Server (filtro MovementTests): **12 aprovados, 0 falhas**. Os 9 casos da DEC-182 cobrem: arrancada, velocidade sem salto, parada curta e longa, cidade, entrada na cidade, clique curto, parede, outro jogador e Reset.
- O `MovementRules.cs` é idêntico em mu182srv e em mu178.
- Planilhas r5/quadros.csv e r5b/quadros.csv, gravadas depois da DLL final. Medi o escorregão do pé de apoio na troca de passo com o meu script (`C:\tmp\critico_embalo\troca_passo.py`, chão local).
- Abri e olhei as folhas troca_r5.jpg (quadros 54–76), cidade_r5.jpg (224–246) e golpe_r5.jpg (226–248).

## DA RODADA ANTERIOR
| Defeito | Situação | Prova |
|---|---|---|
| G1 regra sem teste no servidor | **Corrigido** (na cópia) | 12/12 aprovados. O `MovementTests182.cs` precisa entrar no projeto **no mesmo commit** do `MovementRules.cs`. Sem isso, o defeito volta. |
| G2 parede e morte mantinham o embalo | **Corrigido** | Na tomada da parede o herói trava no quadro 102, fica parado 0,15 s, vai para Idle no 126, volta a andar com o novo clique no 130 e só corre no quadro 178 (0,80 s depois). Na morte, conferi pelo código: Reset em Die e Respawn. |
| M1 escorregão Walk→Run (21 cm) | **Melhorou: 11 cm** | Escala do clipe 1,00 na troca, máximo de 1,07. Nas folhas não vi salto de pose. |
| M2 entrada na cidade (29 cm, clipe a 1,98×) | **Melhorou: 8/19/4/22 cm, escala 1,00** | cidade_r5: a passada encurta sem tropeço visível. |
| M3 outro jogador | **Melhorou** (pelo código e pelas tomadas locais) | Quem já chega correndo é mostrado correndo. Não foi medido em rede de verdade. |
| M4 saída do golpe | **Melhorou** | golpe_r5: sai do golpe para a caminhada sem pose quebrada. |

## DEFEITOS GRAVES
Nenhum.

## DEFEITOS MÉDIOS
- **M5 (novo): pé afunda e pisca enquanto o herói está preso na parede.** Tomada "parede", quadros 102–110. O pé esquerdo alterna entre −0,070 m e +0,026 m de um quadro para o outro, ou seja, enfia 7–8 cm no chão e pisca. Além disso o clipe troca de Run para Walk parado no lugar (quadros 111–125) antes de ir para Idle. Dura cerca de 0,4 s, mas é exatamente a hora em que o jogador está olhando para o herói travado. Sugestão: quando `stuck` virar verdadeiro, ir direto para Idle, ou congelar o clipe, em vez de deixar o passo rodar a 0,3×.

## DEFEITOS LEVES
- Na troca de passo ainda sobra escorregão de 4–22 cm. Para um passo só, é aceitável.
- O desconto do blend supõe que o Godot conta o tempo de blend no tempo do clipe (`_gaitBlendLeft -= delta * SpeedScale`). Ninguém conferiu isso. Se a suposição estiver errada, a mistura só termina mais cedo ou mais tarde; nada quebra.
- Outro jogador: o clipe de caminhada continua até 0,15 s depois que ele para de verdade. Pacotes que chegam juntos podem empurrar `_speed` para 3,6 ou mais e fazer correr antes da hora. A escala do clipe remoto é fixa (Walk a 4,75 m/s por cerca de 0,17 s).
- Quadro 130 da parede: pulo do pé na virada. É o giro seco da #178, já conhecido.
- L2 (arrasto ao parar depois de correr) e L4 continuam como estavam, porque não foram mexidos.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO
- A troca com fase casada mais a velocidade do clipe ponderada pelo blend: foi isso que tirou o 1,98× e o escorregão de 21 cm.
- `_momentum` declarado como campo, nunca como propriedade, porque é struct. Se virar propriedade, o Advance passa a agir numa cópia.

## IDEIAS PARA MELHORAR (ideias)
- Um pó leve no chão no quadro em que o herói passa de andar para correr. Marca o "embalo" para o jogador sem mexer na animação.

## NÃO CONFERI
- Rede real com dois clientes, porque não rodei servidor nem Godot nesta rodada, como foi pedido.
- A morte dentro do jogo. Só li o código.
- FPS.

## SÓ MELHORA COM CRÉDITO
Nada.

## DECISÃO DO DIRETOR NECESSÁRIA
- **"8".** Registrar a DEC-182 como APROVADA com base nisso só basta se o registro citar a palavra exata dele, a pergunta e as opções que ele tinha na tela, e disser que a leitura foi "0,8 s". Na entrega, uma linha para ele confirmar: "Usei 0,8 s antes de correr (você respondeu '8'); confere?". Se ele quis dizer 8 s, a regra muda inteira, e por isso a confirmação vale o custo.
