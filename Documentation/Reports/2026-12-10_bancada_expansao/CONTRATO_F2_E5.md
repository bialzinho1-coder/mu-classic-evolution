# Contrato da F2-E5: a composição de habilidade ligada no jogo atrás de uma chave desligada

**Data:** 2026-12-11. **Plano:** #204, Fase 2 (última entrega). **Rumo:** #217. **Anterior:** F2-E4 (#221, `CONTRATO_F2_E4.md`).
Escrito pelo Game Director a partir do relatório do arquiteto. Vale para os dois lados (bancada e cliente).

## 0. O que é e o que não é

A F2-E5 prova o **caminho** bancada → jogo para um efeito de habilidade: uma composição exportada, lida pelo jogo e desenhada pelo adaptador **no lugar** do efeito feito à mão, com alvo e acerto reais, **atrás de uma chave que nasce desligada e fica desligada**.

- A composição usada é a prova da Estocada (`Prova_Estocada_902_903`). **Não é a Estocada nova** (#217): o veredito do Diretor, no fim, é sobre o caminho funcionar, não sobre arte.
- Com a chave desligada, o jogo é o de hoje: o único código novo que roda é a leitura de um booleano antes da mesma chamada de sempre (na primeira vez, o inicializador desse booleano lê o ambiente e a linha de comando, uma vez; não lê disco).
- **Cobertura:** o plano #204, aprovado, já diz que "o efeito composto de habilidade entra no jogo atrás de uma chave, desligado por padrão" e que os efeitos aprovados (#185, #186) não são trocados nem apagados sem a palavra do Diretor. **Viraria decisão de categoria A:** deixar a chave ligada para o jogador, ou trocar de verdade um efeito aprovado pelo composto. Nenhuma das duas está nesta entrega.
- Só aparência, no cliente. Autoridade do servidor intocada.
- As seis composições de ataque e as seis exportadas não são regravadas. `Vfx.cs`, `WeaponTrail.cs`, `WeaponStrikeVfx.cs`, `HeroGearView.cs` não são tocados. Em `Game*.cs`, só o ponto único da seção 1.

Em duas partes: **E5a** (o caminho ligado e conferido: seções 1 a 6) e **E5b** (custo com dez cópias e apresentação ao Diretor: seção 7).

## 1. O ponto de entrada no jogo (lado do cliente)

Um ponto só, em `Game.Skills.cs`, no ramo `StrikeStyleOf` de `ShowSkillEffect` (alcançado pelo PvE e pelo PvP):

```csharp
if (StrikeStyleOf(s.SkillId) is { } strike)
{
    if (!SkillEffectTable.TryPlay(this, s.SkillId, _model, _anim, target))   // desligada: devolve falso sem ler nada
        WeaponStrikeVfx.Play(this, _player.GlobalPosition, HeroForward, target, strike, -_camera.GlobalTransform.Basis.Z);
    return;
}
```

**`SkillEffectTable`** (novo, `Effects/Composicao/SkillEffectTable.cs`), no molde do `AttackTrailTable`. `TryPlay` devolve **falso**, e sai o efeito feito à mão de sempre, quando:

| Situação | Aviso no log |
|---|---|
| chave desligada | nenhum; a pasta nem é lida |
| não há arquivo para a habilidade | nenhum |
| a pasta ou o arquivo não leem | um por arquivo |
| a composição não serve (sem evento de acerto; clipe diferente do da habilidade; `habilidade` diferente do nome do arquivo) | um por arquivo |
| algo falha ao montar (disparo com erro, peça que não pode aparecer, exceção) | um por habilidade; os nós já criados são apagados antes |

Nenhuma exceção sai do `TryPlay`. Se um quadro falhar no meio do efeito, o condutor apaga os nós, avisa uma vez e marca a habilidade como quebrada até o fim da sessão: dali em diante sai o feito à mão. **Nunca um golpe sem efeito, nunca uma exceção.** Limitação aceita: no golpe em que a falha acontece no meio, o resto do efeito daquele golpe é cortado (ele já tinha aparecido; não se recomeça o feito à mão no meio).

**Falha passageira não quebra a habilidade** (correção da revisão): o modelo fora da cena, sem o nó do herói, sem o player de animação ou sem o clipe não são defeito da composição; nesses casos sai o feito à mão, com um aviso por habilidade e motivo, e o golpe seguinte tenta de novo.

**De onde vem:** `res://Assets/Efeitos/Habilidades/<id>.json`, um arquivo por habilidade (`902.json`). Não é a pasta `Composicoes`: o `AttackTrailTable` lê todo `.json` de lá e indexa por clipe. A tabela lê a pasta uma vez, na primeira consulta **com a chave ligada**. Não escolhe por arma.

**Alvo real:** no disparo, a posição do alvo é levada aos eixos do herói (`CompositionSpace`), e a composição recebe uma cópia com o alvo trocado (`WithTarget`: distância e lateral reais; altura e raio os da composição). Encanamento, não conta nova: as âncoras de alvo continuam em `CompositionMath.TargetPoint`.

**Acerto real:** o efeito nasce na mesma chamada do feito à mão. O condutor associa o "agora" a `t0 = acerto · T` e, a cada quadro, `t = t0 + e · v`, com `e` o tempo real somado e `v` a velocidade do golpe (`_anim.SpeedScale` no acerto; o que não for válido usa 1).

**Condutor:** `ComposedSkillEffect : Node` (novo): dispara clarões, rajadas e peças ligadas, chama `Show(t)` no `_Process` e sai da cena quando tudo acabou. A quantidade de partículas segue `Vfx.Amount`; o clarão some abaixo do Alto por conta própria. **Ignora o bloco `rastro`** e anota isso: o rastro da habilidade continua o do jogo (`StartSkillTrail`, que liga no lançamento, antes do acerto). Prova: exatamente 1 `WeaponTrail` por golpe nas duas posições da chave e nenhum `ComposedTrailMesh`. Ficam dois condutores (o do jogo e o do ajudante de teste); unificar fica fora.

## 2. A chave

`MU_HABILIDADE_COMPOSTA=1` no ambiente, ou `-- --habilidade-composta` na linha de comando. **Ligar pede `=1`**; qualquer outro valor, ou a variável ausente, deixa desligada (o inverso da `MU_RASTRO_ATAQUE`, que nasce ligada). Lida uma vez. Uma chave geral: quais habilidades mudam é decidido pelos arquivos da pasta, e só existirá o `902.json`.

**Prova de que desligada nada muda:** (1) `git diff` em `Game*.cs` mostra só o ramo da seção 1; (2) no jogo, com a chave desligada: a tabela não leu nada (`LoadCount == 0`), nenhum nó composto, a árvore do efeito da Estocada igual à de referência (o `WeaponStrikeVfx.Play` chamado direto na mesma rodada; o arquivo dele não mudou), 1 `WeaponTrail` por golpe; (3) o `rastro_ataque_jogo.gd`, com a chave do rastro ligada e desligada, dá o mesmo resultado de antes.

## 3. A composição de prova regravada (lado da bancada)

Uma regravação só, que serve a três coisas. Como o sha muda, **as três comparações da F2-E4 a 2,0 m são refeitas**, e a expectativa são os mesmos números (com a L1 passando a "dentro").

1. **Três âncoras passam do herói para o alvo.** Na F2-E4 a lança e os sulcos ficaram presos ao herói: a qualquer distância diferente de 2,0 m a lança não chegaria ao alvo, e isso se vê. Pelo código do efeito, para alcance a partir de 1,45 m a cauda da lança fica a uma distância fixa **antes do alvo**, com comprimento constante. Âncoras do tipo `alvo`, na base, com deslocamento nos eixos do herói:

| Âncora | Deslocamento |
|---|---|
| `lanca_cauda` | [−1,05; 1,15; 0,15] |
| `lanca_xray_cauda` | [−1,00; 1,15; 0,15] |
| `sulco` | [−1,15; 0; 0] |

A 2,0 m os pontos são idênticos aos da F2-E4. Com isso a lacuna L6 fecha para alcance ≥ 1,45 m **na lança, no sulco e no pulso. Não fecha no raio-x da lança** (achado da construção, confirmado pela revisão): no jogo ele começa a 1,00 m do herói e a malha encurta, para não riscar as costas do herói; na composição ele fica a distância fixa do alvo, com 1,2 m. A 1,6 m o composto começa a 0,60 m do herói com 1,2 m (o jogo: 1,00 m, com 0,8 m); a 2,0 m são iguais; acima de 2,05 m o composto passa 5 cm da ponta. Fica na lacuna L2, **à vista com a chave ligada**, e o teste no jogo escreve os números.

2. **A nota** passa a dizer "L1 fechada; lacunas L2 a L12; exportada para o jogo atrás de `MU_HABILIDADE_COMPOSTA`, desligada; prova do caminho, não é arte (#217)".

3. **A lacuna L1 fecha (formato 1.4):** campo novo e opcional na peça, irmão de `material`: `material_parametros: { borda, miolo, ponta }`, cada um de 0 a 1 (na `sombra`, só `borda`). `material` continua um texto. Quem usa o campo grava `versao_menor` 4; o leitor do jogo passa a conhecer a 4. No C#, são três números lidos e passados ao `Vfx.Glow(borda, miolo, ponta, por cima)` que já existe (com cache por parâmetro) e à borda da sombra. Motivo: sem isso a lança composta sai sem a ponta acesa e com outras bordas, e o Diretor não conseguiria separar "o caminho funciona" de "o efeito mudou". Valores da prova, do código: lança (0,4; 0,5; 0,9); pulso (0,8; 0,6; 0); marca (0,8; 0,8; 0); sulco de luz (0,7; 0,6; padrão); halo (0; 0,6; padrão); sulco escuro borda 0,6. Na C2, o material do lado composto passa a ser **lido do nó** que o adaptador montou.

**Ficam como lacuna, com legenda nas fotos:** L3 (anel com 32 fatias no jogo), L2 (raio-x), L5 (faíscas: sorteio próprio, sem amortecimento, outra malha), L4 (ordem de desenho do sulco), L7 (a 1,8× o pulso sai 13 ms antes). **Lacuna nova L12:** alvo em outro nível (o alvo da composição não tem altura de centro; o feito à mão usa o desnível real). **Limitação escrita:** alcance menor que 1,45 m (o feito à mão encurta a lança; a composta passaria por trás dos pés do herói).

## 4. Exportação (lado da bancada)

- **Chave desconhecida em `material_parametros` é erro na bancada** (correção da revisão: o jogo recusa a peça e, com ela, a composição inteira). A exportação com `--habilidade` aplica as recusas do jogo que consegue saber sem rodá-lo; **ela não garante que o jogo aceite: o teste no jogo é que prova.**
- `exportar.mjs`: a recusa de composição de habilidade vale **só sem `--habilidade`**. Com `--habilidade`, aceita a composição que tiver `habilidade` inteira, evento de acerto e clipe igual ao da habilidade (lido do código do jogo). Destino: `Client/Assets/Efeitos/Habilidades/<habilidade>.json`. Igual ao que já existe: medir e recusar com erro objetivo, não gravar por cima sem `--substituir`, gravar a origem.
- `oJogoIgnoraHabilidade(comp)`, devolvida no resultado: as trilhas `rastro`, a `distancia` e a `lateral` do alvo (trocadas pelo alvo real) e blocos desconhecidos.
- O arquivo `Habilidades/902.json` é **produzido pela bancada** (pela exportação) e **consumido pelo cliente**. Ninguém o escreve à mão.

## 5. Teste dentro do jogo (lado do cliente)

`Tools/Efeitos/habilidade_composta_jogo.gd` com `AjudanteHabilidadeComposta.cs` (só na cópia de teste), no molde do `rastro_ataque_jogo.gd`: jogo desconectado, `--fixed-fps 60`, pasta de teste por `SkillEffectTable.Reload(pasta)`. Saída: `resultado.json` (chave ligada) e `resultado_desligado.json`.

**Chave ligada** (Estocada contra alvo a 1,6, 2,0 e 3,0 m): o composto montado (9 peças, 1 rajada, 1 clarão), nenhuma raiz do feito à mão, 1 `WeaponTrail` e nenhum `ComposedTrailMesh`; o primeiro nó composto nasce no mesmo quadro em que o feito à mão nasce na rodada desligada; tudo some até acerto + 0,40 s + 1 quadro; nada sobra. Posições (cauda e ponta da lança, centro da marca, centro do pulso) no acerto + 3, 9 e 15 quadros, compostas contra as do feito à mão da rodada desligada, com 5 mm (aviso técnico; **a rodada só sai com código 0 com zero falhas e zero avisos**): a 1,6 e a 3,0 m isso prova a L6 fechada nesses pontos. O raio-x da lança é medido à parte, como medida sem referência (L2). O golpe do teste roda a 1,25× (a velocidade real no jogo); nenhuma outra velocidade é exercitada.

**Quedas** (em cada uma: o golpe sai, o efeito sai feito à mão, nenhuma exceção): arquivo corrompido (1 aviso); arquivo ausente (0); âncora que não resolve (1); habilidade sem arquivo, Golpe Ascendente (0).

**Chave desligada:** os mesmos casos; `LoadCount == 0`; nenhum nó composto; a árvore do feito à mão igual à de referência.

**Fotos:** câmera do jogo, a 2,0 e a 3,0 m, no acerto + 0; 0,05; 0,15 e 0,30 s, ligada e desligada, e uma `folha_lado_a_lado.png` com a legenda das lacunas que se veem.

## 6. Quem faz o quê e pronto quando (E5a)

**B (bancada):** `exportar.mjs`, `carregar.mjs`, `cli.mjs` (`--habilidade`); a regravação da prova; o formato 1.4 em `pagina/composicao.js` e `composicoes.py` (validar e normalizar iguais), o painel da peça, `pagina/comparar_godot.js` (a L1 passa a comparar o material lido do nó); `testes/validar_f2e5.mjs` (novo) e o acerto do `validar_f2e4.mjs`; `gerar_esperado.mjs`/`esperado.json` só se houver caso de leitura a acrescentar; `LEIA.md`, `VALIDACAO.md`; o pedido e o esperado novos da prova (todos os quadros).

**G (cliente):** o ponto único de `Game.Skills.cs`; `SkillEffectTable.cs` e `ComposedSkillEffect.cs` (novos); `EffectComposition.cs` (`WithTarget`; leitura de `material_parametros`; versão menor 4); `ComposedPieceView.cs` (os parâmetros do material); `AjudanteComposicao.cs` (o medido do composto passa a trazer o material lido do nó; `material_parametros` no modo 1.3/1.4); o teste no jogo e o ajudante dele; `Tools/Efeitos/composicao_godot.gd` se precisar.

**Interfaces fechadas:** o caminho `res://Assets/Efeitos/Habilidades/<id>.json`; a chave; o que o jogo ignora; os 12 ids da F2-E4; `material_parametros { borda, miolo, ponta }` (ausente = os padrões de hoje: 0,6; 0,6; 0, e 0,5 na sombra); no medido do composto, por peça, `material: { shader, edge_soft, core_white, tip_boost, cor? }` lido do nó, na mesma forma do `medido_a_mao.json`.

| Comando | Saída esperada |
|---|---|
| `habilidade_composta_jogo.gd` com `MU_HABILIDADE_COMPOSTA=1` | código 0; todas as conferências "ok" |
| o mesmo sem a variável | código 0; nenhum composto; `LoadCount` 0 |
| `rastro_ataque_jogo.gd`, chave do rastro ligada e desligada | o mesmo de antes |
| `cli.mjs exportar --composicao Prova_Estocada_902_903 --habilidade` | grava `Habilidades/902.json`; diz o que o jogo ignora |
| exportar composição de habilidade sem `--habilidade` | recusa, como hoje |
| `validar_f2e5.mjs` e as 15 suítes; teste de conta em C# | 0 falhas |
| rodada da F2-E4 com o sha novo (C1, C2, C3 a 2,0 m) | os mesmos números; a L1 "dentro" nas 9 peças |
| `git status --porcelain` nas 6 composições de ataque e nas 6 exportadas | vazio |
| `git diff --stat Client/Scripts/Game*.cs` | só `Game.Skills.cs`, o ramo da seção 1 |

**Riscos:** dois condutores que podem divergir; um `CompositionRig` novo a cada golpe e um material por sombra a cada golpe (medidos na E5b); a exportação do jogo filtrar `.json` (não verificado); PvP e jogo conectado não exercitados pelo teste (o caminho é o mesmo); L12; alcance menor que 1,45 m.

**Fica fora:** ligar a chave por padrão; qualquer outra habilidade; a Estocada nova; o composto controlando o rastro; unificar os condutores; L2, L3, L4, L5; som, tremor e pausa.

## 7. E5b: custo com dez cópias e apresentação

Não há orçamento de quadro escrito no projeto: a medida é **lado a lado, classe "medida sem referência"**, sem limite inventado.

- **Dez efeitos disparados no mesmo quadro** (não dez heróis: a animação custa igual nos dois lados), na cópia de teste, com janela, herói montado e dez alvos a 2,0 m em volta.
- Três condições: sem efeito; dez `WeaponStrikeVfx.Play`; dez `SkillEffectTable.TryPlay`. Gráficos Baixo e Alto, 30 repetições, janela de 0,40 s.
- Medir: tempo de quadro (mediana, percentil 95, máximo), pico de nós, luzes, chamadas de desenho, recursos criados, o custo do `CompositionRig` por disparo e a primeira leitura da pasta; nós no fim: zero.
- Apresentação ao Diretor: folha lado a lado (ligada e desligada), o resultado do teste no jogo e o custo. **O veredito é sobre o caminho.**

## 8. Categoria A

Nenhuma antes de construir (seção 0). No fim, o veredito do Diretor sobre o caminho. A chave continua desligada depois dele, qualquer que seja.
