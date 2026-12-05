# Plano de Criação — Eras até o Jogo Jogável

> Aprovado pelo usuário em 2026-11-30 (decisão #62). Sequência de construção do jogo de verdade, uma camada por vez. Ao fim de cada era o jogo continua jogável, com uma camada a mais. O Dark Knight atual (decisões #60/#61) é o personagem de referência: tudo é feito primeiro pra ele e depois adaptado pras outras classes (Era 7).

## Como cada etapa funciona

> Desde a decisão #135 estes passos fazem parte do fluxo de 8 fases descrito em [`Workflows/FLUXO_DE_DESENVOLVIMENTO.md`](Workflows/FLUXO_DE_DESENVOLVIMENTO.md), que acrescenta a análise técnica e a revisão independente.

1. **Desenho curto** do que vai ser feito, com números e regras.
2. **Servidor primeiro**, com testes automatizados — ele é a autoridade das regras.
3. **Cliente** (Godot): interface e visual.
4. **Teste de verdade**, offline e online contra o servidor real, com prints.
5. **Registro** em `DECISIONS.md` / `ROADMAP.md` e **commit** depois da aprovação.

## As eras

| Era | Tema | Conteúdo |
|---|---|---|
| 1 ✅ | **HUD de jogo** — concluída (decisão #62) | Barra inferior estilo MU: esfera de HP (esquerda), esfera de MP (direita), barras de AG e SD, barra de XP, barra de atalhos (1-0), botões de janela; barra do monstro-alvo no topo; mensagens do sistema; gerenciador de janelas (abrir/fechar por tecla, arrastar); janela de Personagem (C). |
| 2 ✅ | **Inventário estilo MU** — concluída (decisão #63) | Grade 8×8 com tamanho por item (espada 1×3, armadura 2×3, anel 1×1…) validada no servidor; janela com ícones, arrastar e soltar, dicas (dano, requisitos, +nível, Excellent em verde), Zen; os 12 espaços de equipamento em volta do boneco; equipar muda o modelo 3D; itens caem no chão e se pega com clique; ícones gerados renderizando os modelos no Blender. |
| 3 ✅ | **Personagem vivo** — concluída (decisão #64) | Atributos (C) completos, regeneração de HP/MP/SD no servidor, morte e renascimento na cidade. |
| 4 ✅ | **Combate de verdade** — concluída: 4a monstros vivos (decisão #65), 4b habilidades (decisão #66), 4c modelos dos monstros (decisão #67) | Monstros com modelo 3D, posição no servidor, que andam e atacam; habilidades na barra de atalhos (as 96 já existem no servidor); efeitos visuais; animações de dano e morte em uso. |
| 5 | **Economia** ✅ — 5a lojas e consumíveis (decisão #68), 5b baú da conta (decisão #69), 5c joias de Bless/Soul (decisão #70), 5d máquina do Caos (decisão #71) | NPCs de loja e baú, comprar/vender, joias de Bless/Soul (+0 a +15 com chance de falha, regras do original). |
| 6 | **Mundo e multiplayer** ✅ — 6a outros jogadores (decisão #72), 6b chat (#73), 6c party (#74), 6d minimapa (#75), 6e Noria (#76), 6f Devias e viagem entre mapas (#77) | Ver outros jogadores, chat, party, minimapa, Noria e Devias, teleporte entre mapas. |
| 7 | **Outras classes** — em andamento: 7a Dark Wizard e Fairy Elf ✅ (decisão #78), 7b pergaminhos/orbes, Pasi e efeitos das magias ✅ (#79), 7c sets de armadura por classe ✅ (#80), 7d Magic Gladiator e Dark Lord ✅ (#81), mecânicas das classes e Dark Lord completo (corvo, cavalo, Treinador, Comando) ✅ (#82); 8a fórmulas do original por classe ✅ (#83), 8b mago e elfa com as habilidades do original ✅ (#84), 8c DK e MG como no original ✅ (#85), 8d invocações da elfa ✅ (#86), 8e missões de classe e Combo ✅ (#87); 9a padrão visual e ícones das habilidades ✅ (#88); 10a durabilidade e conserto ✅ (#89); 10b Sorte, Joia da Vida e opções no item ✅ (#90); 10c efeitos das opções Excelentes ✅ (#91); 10d asas, capa e escudos ✅ (#92); 10e itens e sets Ancient ✅ (#93); 11 morte e PK ✅ (#94); 12a troca entre jogadores ✅ (#95); 12b loja pessoal ✅ (#96); 13a guilda no jogo ✅ (#97); 13b guerra de guildas ✅ (#98); 13c amigos e correio ✅ (#99); 14a Blood Castle ✅ (#100); 14b Devil Square ✅ (#101); 14c Chaos Castle ✅ (#102); 14d Castle Siege ✅ (#103); 14e o dono do castelo ✅ (#104); SD e AG como no original ✅ (#105); PvP completo ✅ (#106); habilidades e bônus que faltavam ✅ (#107); guardas da cidade e set party ✅ (#108); taxa de ataque/defesa e paredes ✅ (#109); frutas, senha do baú e trava da troca ✅ (#110); social, hostilidade e limpeza dos eventos ✅ (#111); monstros e XP do original ✅ (#112); magias do mago e veneno ✅ (#113); anéis, colares e poções ✅ (#114); invasões e Golden Archer ✅ (#115); câmera sem trancos ✅ (#116); tamanho por mapa e câmera diagonal ✅ (#117); Lorencia no tamanho do original ✅ (#118); cenário 3D de Lorencia ✅ (#119); monstros de Lorencia em 3D ✅ (#120); texturas de Lorencia ✅ (#121); pose das armas ✅ (#122); animações do Mixamo nos heróis ✅ (#123); anda na cidade, corre fora ✅ (#124); ataque e queda do Budge Dragon ✅ (#125); golpes dos heróis no ritmo do MU ✅ (#126); Dark Knight novo com corpo-base e set de Bronze em cinco peças ✅ (#127); Dark Knight em pé como no MU ✅ (#128); olhar erguido e pés firmes no chão ✅ (#129); em pé de verdade, mão fechada na espada e rosto visível ao aproximar ✅ (#130); movimentos como no vídeo de referência (parado, andar, golpe, corrida) ✅ (#131); sem deslizes no golpe, nos monstros e na aparição deles ✅ (#132); itens no chão sem colisão e herói que não corre no lugar ✅ (#133); conta, criar personagem com nome e progresso salvo, servidor que liga sozinho e `Jogar.bat` ✅ (#134) | Repetir o pipeline do herói (Dark Wizard e Fairy Elf primeiro), sets de armadura por classe e tier. |
| 8 | **Eventos, guildas e acabamento** | Interface dos eventos e guildas (já existem no servidor), som, polimento. |

## Padrões combinados

- Grade de inventário **8×8**, tamanhos de item no estilo do MU clássico.
- Atalhos: **V**/**I** inventário, **C** personagem, **1-0** habilidades, **H** capacete.
- Visual do HUD **autoral**, inspirado no MU (esferas, moldura em pedra e ouro) — sem copiar arte original.
