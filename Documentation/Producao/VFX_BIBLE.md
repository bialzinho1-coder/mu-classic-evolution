# Bíblia de efeitos visuais (primeira versão, 2026-12-10)

**Estado:** primeira versão; nada aqui é regra aprovada. Números novos: **provisório: espera o Diretor**. Fontes `[Pn]` em `LEIA.md`. Quem faz efeito no projeto é o `vfx-specialist` (`.claude/agents/vfx-specialist.md`), com as regras dele (teto de partículas e de vida, some sozinho, medir com dez cópias, respeitar as opções de gráficos). A sensação do golpe (pausa, tremor, clarão) está em `COMBAT_FEEL_BIBLE.md`.

## 1. O que o jogo já tem (lido em `Client/Scripts/Effects/`, só leitura)

| Peça | Como é feita | Onde |
|---|---|---|
| Biblioteca | malhas simples próprias, dois shaders (brilho aditivo e escuro), partículas de CPU, sem textura; cada efeito nasce num nó que se apaga sozinho | `Vfx.cs:7-13`, `VfxNode.cs` |
| Quantidade pelas opções de gráficos | Baixo 0,5; Médio 0,75; Alto e Ultra 1,0 das partículas | `Vfx.cs:19-24` |
| Luz de clarão | só no Alto e no Ultra ("cada luz pesa no desenho de tudo em volta") | `Vfx.cs:26-27` |
| Partículas | `CpuParticles3D` (buff, Combo, Golpe Mortal, efeitos de outras classes) | `HeroBuffVfx.cs`, `ComboVfx.cs`, `DeathStabVfx.cs`, `ClassSkillEffects.cs` |
| Muitas peças iguais | `MultiMesh` (uma chamada de desenho): lâminas do Golpe Giratório, chamas e lascas do Golpe Furioso | `TwistingSlashVfx.cs:53-125`, `RagefulBlowVfx.cs:56-201` |
| Rastro da lâmina | fita em `ImmediateMesh`, no mundo, cada pedaço some em `keep` = 0,14 s, começa a 0,35 da lâmina | `WeaponTrail.cs:7-40` |
| Janela do rastro por golpe | Attack 0,12–0,50; SkillSpin 0,15–0,72; SkillRage 0,31–0,49; outros 0,15–0,22 até 0,40–0,45 | `Game.Skills.cs:990-1002` |
| Medidas já feitas | efeito nasce entre 32,6% e 43,1% do clipe; dez heróis com buff: quadro de 9,56 para 9,89 ms; dez Combos: 9,77 para 10,33 ms | citado em `.claude/skills/game-feel-juice/SKILL.md` (#186) |

## 2. Princípios (com fonte)

| Princípio | O que a fonte diz (resumo) | Fonte | Aplicação no projeto |
|---|---|---|---|
| Tempo em estágios | todo efeito tem entrada (antecipação), clímax (impacto) e dissipação; o tempo da entrada é dado pelo design do jogo; o clímax tem mais elementos, maior contraste e saturação; a dissipação é baixa em contraste e opacidade e não fica na tela depois de acabar | [P20] | Antecipação do efeito = antecipação do golpe (o efeito não adianta o acerto). Clímax no quadro do acerto. Dissipação curta, sem sobrar no fim do clipe (aviso `sobra` e `rajada_sobra` da bancada) |
| Sincronia com o dano | em jogo de luta o efeito tem de aparecer exatamente quando o dano acontece | [P21] | Já é regra no projeto (#126): efeito e número no quadro do acerto ou na resposta do servidor, o que vier depois |
| Ritmo | entrada que cresce até o clímax e queda gradual; as curvas não devem mandar no tempo | [P21] | Artístico; a bancada mostra a curva, não julga |
| Hierarquia | a atenção que uma habilidade pede deve corresponder à importância dela | [P19] | Ataque normal menor e mais curto que habilidade forte (checklist da `game-feel-juice`) |
| Área honesta | efeito que não bate com a área de acerto é grande fonte de frustração | [P19] | O tamanho desenhado bate com a área da regra do servidor |
| Forma antes de cor | forma e perfil identificam o efeito; cor não é prescritiva sozinha | [P22][P19] | Distinguir habilidades pela forma e pelo movimento, não só pela cor (daltonismo, multidão) |
| Direção | projétil mostra para onde vai mesmo parado, por exemplo com a cauda borrada | [P19] | Projéteis de outras classes (`ClassSkillEffects.cs`) |
| Escala | o tamanho pode marcar a área de influência e a leitura à distância | [P22] | Câmera alta, herói pequeno: escala mínima legível (seção 4) |
| Contraste | o efeito de mecânica central deve ser inequívoco em qualquer cenário | [P22] | Testar em Lorencia de dia e em mapa escuro (só no jogo) |
| Poluição | com centenas de efeitos na tela ao mesmo tempo, o desafio é manter só o que serve ao jogo | página de um estúdio vista só pelo trecho da busca (não aberta; não sustenta regra sozinha) | Cerco e multidão: `game-feel-juice` §3 e a fonte F7 dela |
| Desempenho | medir antes de otimizar; transparência pesa no preenchimento da tela; sobreposição de pixels custa | [P33][P34] | Detalhe em `GODOT_COMPATIBILITY.md` §3 |

## 3. Categorias

| Categoria | No jogo hoje | O que se mede | O que é artístico |
|---|---|---|---|
| Ataque físico (rastro, faísca no acerto) | rastro nas habilidades "Skill…" (mão direita, janela escrita à mão) e, desde a #213, no ataque normal do Dark Knight quando existe o arquivo exportado do clipe em `Client/Assets/Efeitos/Composicoes` (cada mão com arma); sem faísca no acerto do ataque normal (`Tools/Bancada/VALIDACAO.md`) | janela × execução do golpe; ponta parada dentro da janela; instante da rajada × acerto; ponto da rajada × lâmina e alvo | cor, brilho, largura, se "corta" |
| Magia | efeitos de outras classes em `ClassSkillEffects.cs`; buffs em `HeroBuffVfx.cs` | duração, instante, quantidade, tamanho, custo | forma, cor, leitura |
| Projétil | `ClassSkillEffects.cs` (flecha, raio) | tempo de voo × distância, instante de chegada × dano do servidor | cauda, direção legível |
| Aura | buff do herói (`HeroBuffVfx.cs`) | duração, custo com dez heróis (#186) | intensidade, se tapa o herói |
| Equipamento (brilho do item) | não existe no código de efeitos (busca em `Client/Scripts/Effects/`); quando e como entra não achei escrito em decisão nesta leva | custo por herói | tudo |
| Ambiente | braseiros e luzes de mapa (decisões de cenário) | custo, quantidade de luzes | tudo |

A bancada, no plano aprovado, só compõe ataque físico agora (rastro, rajada, clarão, tremor, pausa: `Documentation/Reports/2026-12-10_bancada_expansao/PLANO.md`, princípio 2). Projétil, aura e marca no chão são da fase 2 (VFX Lab).

## 4. O que dá para medir e o que é olho

**Desde a rodada 8**, estas medidas saem como registros de avaliação (`Tools/Bancada/pagina/efeitos_registro.js`) com o perfil `Tools/Bancada/perfis/efeito_ataque_fisico.json` (formato `bancada-perfil-efeito` v1, **provisório, nada aprovado**; vale para toda composição de clipe `Attack…` ou `Skill…`). **Erro objetivo só no contrato da composição**: âncora que resolve, janela dentro do clipe e não invertida, rajada que dispara. Todo o resto (ponta lenta, atraso, longe da lâmina, fora do alvo, quantidade, tamanho, soma de partículas) é **aviso técnico**, porque a única fonte é "proposta da bancada"; um perfil que pedir erro objetivo para esses itens é rebaixado pelo código. A beleza do efeito é `artistico.efeito`: só o veredito do Diretor. O ciclo controlado nunca escreve no perfil. No AttackDual: fora a ponta quase parada no rastro direito (39,7%, limite 30%) e as duas rajadas longe da lâmina (0,35 e 0,41 m, limite 0,30).

| Medida | Como medir | Existe? | Limite atual e origem | O que não prova |
|---|---|---|---|---|
| Instante relativo ao acerto | disparo − acerto (s) | sim, rajada (`pagina/rajada.js`, rodada 6, Entrega 2) | > 0,05 s = amarelo (`LIMITES_EFEITO.atraso_max`, proposto pela bancada; "≈ 1,5 quadro a 30 qps") | que o atraso "sente" certo |
| Janela do efeito × golpe | início, fim, fração da janela com a ponta quase parada | sim, rastro (`pagina/rastro.js`) | ponta < 1,5 m/s em > 30% da janela = amarelo (proposto) | que o rastro é bonito |
| Duração e sobra | vida, persistência; quanto passa do fim do clipe | sim | qualquer sobra = amarelo (proposto) | — |
| Quantidade de partículas | por rajada | sim | > 64 = amarelo (`particulas_max`, "teto provisório de custo e de leitura") | o custo real no jogo (só medido no Godot) |
| Tamanho relativo ao herói | maior partícula ÷ 1,8 m | sim | > 0,27 m (15% da altura) = amarelo; < 0,01 m = amarelo ("some na tela") | que lê pela câmera do jogo |
| Posição | ponto da rajada × lâmina e × superfície do alvo | sim | > 0,30 m da lâmina; > 0,15 m do alvo; dentro do alvo (amarelos, propostos) | — |
| Área de tela | fração de pixels do efeito pela câmera do jogo, no zoom padrão e no mais perto | não | sem dado: a definir (exige captura, E3) | que o efeito é legível |
| Contraste e luminância | diferença de luminância efeito × fundo na captura | não | sem dado: a definir; só vale no jogo (a bancada não imita o brilho, `PLANO.md` princípio 3) | — |
| Custo | ms de quadro com dez cópias, partículas e luzes vivas | só no jogo (procedimento do `vfx-specialist`) | sem teto escrito no projeto (orçamento de quadro "não definido", `game-feel-juice` §5) | — |

Todos os limites de `LIMITES_EFEITO` são declarados "propostos pela bancada (rodadas 5 e 6). Nenhum vem do jogo" (`pagina/rastro.js`). Lista completa em `VALIDATION_RULES.md`.

**Câmera alta e herói pequeno (Hipótese):** um efeito que lê bem de perto pode sumir no zoom padrão. O tamanho mínimo em metros só vira regra depois de medir quantos pixels o herói ocupa na câmera do jogo (a medir na E3/E4).

**No Godot (E4, #210).** O efeito composto foi desenhado no Godot uma vez, na cópia de teste, por um adaptador que na época o jogo não chamava (desde a #213 o `AttackTrailTable` lê as composições exportadas e o rastro do ataque normal sai pelo `WeaponTrail` de sempre): partículas num MultiMesh com a mesma fórmula fechada e o mesmo sorteio da bancada (não `CPUParticles3D`: sorteio diferente e sem volta no tempo), rastro em segmentos retos pela lei da bancada. Em números: sorteio igual bit a bit, partículas vivas e tamanho dentro, nós de efeito no fim = 0; a rajada e o rastro da espada direita ficaram fora (1,33 cm, 1,56°, 6,33 cm) por chaves que a importação retirou do clipe (`GODOT_COMPATIBILITY.md` §0). **A aparência (luz, brilho, mistura, tamanho na tela) não foi julgada**: é do Diretor, no jogo. Desde a #213 o ataque normal tem rastro; a rajada composta continua sem ser chamada pelo jogo.

**Rastro de habilidade e clarão na composição (F2-E1 e F2-E2, #219).** A bancada passou a descrever o rastro que o jogo liga nas habilidades (`criar-composicao --habilidade N`: valores lidos do código do jogo, todos com origem "regra") e a luz de um clarão (quando, onde, cor, alcance e a energia por uma curva em tempo real). É ferramenta: nada mudou no jogo e nada aqui é arte aprovada. O que se mede do clarão: se acende (erro objetivo), a distância do acerto, a luz acesa depois do fim do clipe e a curva que termina com energia (avisos técnicos, limites propostos e configuráveis). Quanto a luz brilha e quanto dura saem como medida sem referência: é olho do Diretor. Pelo rumo da #217 (o Dark Knight usa pouquíssimo efeito; a arma é o efeito), o clarão fica disponível e só entra num golpe quando o Diretor pedir, com a referência dele.

**Peça na composição, com a cópia da arma (F2-E3, #220).** A bancada passou a descrever uma peça: uma forma do catálogo (as oito que o `Vfx.cs` já tem) ou uma cópia da arma equipada, que nasce num instante, dura um tempo e se move por curvas (órbita em volta de uma âncora, giro próprio, escala, opacidade, cor por gradiente, com laço). É a peça de ferramenta que o rumo da #217 pede: o efeito do Dark Knight é a arma dele. A bancada mede o que é objetivo (a peça aparece; sobra depois do clipe; atravessa o herói, de forma aproximada; salta no laço) e deixa como medida sem referência o que é olho do Diretor (quantas voltas, com que velocidade, de que tamanho). **Nenhum golpe foi criado com ela**: o Giratório e os outros entram um por um, com a referência do Diretor. Se a arma sai da mão enquanto a cópia gira é decisão dele, na hora do golpe.

**Um efeito que já existe, escrito e medido (F2-E4, #221).** A Estocada atual foi escrita como composição (rastro, clarão, faíscas e nove peças) e comparada em números com o efeito real rodando no Godot. Serviu para provar a ferramenta e para listar o que o formato ainda não descreve (onze lacunas, com medida). **Não é a Estocada nova**: pelo rumo da #217 ela será refeita com a referência do Diretor, e o que ele vê na imagem lado a lado não é pedido de aprovação.

**Uma habilidade composta pode entrar no jogo (F2-E5, #222).** Existe agora o caminho completo: compor na bancada, medir, exportar e ver desenhado no jogo no lugar do efeito de sempre, atrás da chave `MU_HABILIDADE_COMPOSTA` (desligada por padrão). Foi provado com a Estocada atual, só para mostrar que o caminho funciona. **Não é a Estocada nova**: pelo rumo da #217 cada golpe será criado com a referência do Diretor, e o BK usa pouquíssimo efeito, a própria arma como efeito.

## 5. Áreas para a próxima leva

| Área | Achado curto | Marca |
|---|---|---|
| Arte técnica (Technical Art) | o jogo usa um material por muitos efeitos e cor por instância (`Vfx.cs:9-12`), o que a doc do Godot recomenda (reusar materiais e shaders) [P34] | a aprofundar na próxima leva |
| Otimização gráfica | transparência e sobreposição de pixels são o custo típico de efeito; `MultiMesh` desenha tudo numa chamada, mas sem descarte por instância [P34][P35] | ver `GODOT_COMPATIBILITY.md`; o resto a aprofundar |
| Guia de estilo de efeitos | o guia público da Riot (2017) está em PDF; não foi aberto por ser download (só o artigo [P19]) | a aprofundar na próxima leva |
