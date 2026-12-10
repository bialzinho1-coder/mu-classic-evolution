# Biblioteca de referências (primeira versão, 2026-12-10)

**Estado:** o que existe hoje e a estrutura proposta do catálogo. Nada aprovado. Revisto no mesmo dia: a rodada 7 criou a pasta de referências de medidas (seção 1), que cobre o tipo `curva`/`trajetoria` da proposta para golpes; o catálogo geral (seção 3) continua proposta.

## 1. O que já existe

| Peça | Onde | No git? | O que guarda | Estado em 2026-12-10 |
|---|---|---|---|---|
| Vídeos do MU gravados pelo Diretor | `Research/VideosMU/<data>/` | não | vídeos de celular filmando o monitor, catálogo `CATALOGO*.md`, fichas por trecho, `PLANO_ANIMACOES.md` | só para olhar (`REFERENCIA_POSTURAS_E_GOLPES_BK.md` §0) |
| Painel de vídeo da bancada | `Tools/Bancada/pagina/video.js`; servido por `servir.py` | código sim | lado a lado, sobreposto, trecho, "juntos", marca de impacto | funciona (`Tools/Bancada/LEIA.md`) |
| Pares vídeo ↔ clipe | `Tools/Bancada/referencias.json` | sim | vídeo (relativo à pasta), entrada, saída, impacto, clipe, postura, arma, sobreposição, nota, data | **vazio** |
| Vereditos do Diretor | `Tools/Bancada/aprovacoes.json` | sim | data, clipe, postura, itens, veredito, nota, resumo dos avisos, modelo (jogo ou candidato); desde a rodada 8, para composição: a revisão gravada, o conteúdo e a versão das regras (o servidor confere que o conteúdo é igual ao arquivo) | **nenhum veredito** |
| Modelo candidato | `Tools/Bancada/saida/candidatos/hero_knight.glb` | não | herói com clipes novos em teste (hoje a caminhada da #202) | esperando o Diretor |
| Composições de efeito | `Tools/Bancada/composicoes/` | sim | `AttackDual_903_903.json`: rastros, alvo e rajadas (formato 1.1 desde a rodada 6; o acerto é "regra", o resto "proposta") | exemplo das Entregas 1 e 2. **Versões (rodada 8):** campo `revisao`; cada gravação por cima, restauração ou apagamento manda a anterior para `composicoes/historico/<nome>/` (formato `bancada-historico`, teto de 50) com o registro de alterações; **o histórico fica fora do git: a volta só existe nesta máquina**. Revisão aprovada pelo Diretor fica travada contra gravação, ciclo e restaurar (HTTP 423): **proteção contra acidente, não controle de acesso** (qualquer processo local passa; só a aprovada mais nova é protegida pelo teto) |
| **Referências de medidas** (rodada 7) | `Tools/Bancada/referencias/medidas/<nome>.json` | sim | formato `bancada-medidas` **versão 2**: só números (as medidas com valor e as curvas da ponta, da base e da velocidade), data, modelo, clipe, armas, perfil, **origem** (texto obrigatório: de onde vem e se o Diretor aprovou), **alvo usado** (ligado, distância, lateral, altura, raio) e **parâmetros** (α, β, mínimo segurado). Conferida igual na página (`perfis.js`) e no servidor (`medidas.py`), 56 casos; gravar por cima só com "substituir" | uma: `AttackDual_903_903_jogo`, **referência de partida, não aprovada pelo Diretor** |
| Perfis de movimento (rodada 7) | `Tools/Bancada/perfis/` | sim | `ataque_duplo.json` (provisório) e `regras_do_jogo.json` (regra lida do código) | ver `MOTION_PROFILES.md` |
| Descrição de posturas e golpes | `Documentation/Armas/REFERENCIA_POSTURAS_E_GOLPES_BK.md` | sim | o que os vídeos mostraram, em texto; o que é hipótese | referência escrita |
| Material de estudo de terceiros | `Research/SoEstudo/quaternius/` (#181); `Research/GitHub/` (#180) | não | bibliotecas de animação e ferramentas em quarentena | **só estudo**; licença da Quaternius não resolvida, vale a mais restrita (`Documentation/TERCEIROS.md`) |

## 2. Regras do catálogo

1. **Vídeos ficam fora do git.** O catálogo guarda o nome relativo e os trechos, nunca o arquivo (como `referencias.json` já faz).
2. **De vídeo de jogo não se extrai pose, quadro, tempo nem esqueleto.** Só se olha e se descreve em texto (`CLAUDE.md`, "Arte 100% própria"; `Tools/Bancada/LEIA.md`, "O que o painel NÃO faz"; `.claude/skills/ip-independence/SKILL.md`, erro comum "gerar arte a partir de captura do MU").
3. **Vídeo comum não dá 3D confiável.** Reconstruir pose 3D de uma câmera só tem ambiguidade de profundidade e sofre com oclusão [P18]; os vídeos do projeto, além disso, tremem, cortam o herói e têm o ângulo do celular (`Tools/Bancada/LEIA.md`, Limites). Mesmo de vídeo próprio (um ator filmado pela equipe), o que se tira com confiança é proporção de tempo e direção do golpe, não ângulo de junta.
4. **Arquivo de animação de fora** (GLB, glTF, FBX, BVH) só entra no projeto com a licença lida no arquivo e na página, a ficha de procedência, a linha em `Documentation/TERCEIROS.md` e o **sim do Diretor item por item** (`.claude/skills/ip-independence/`; condições ainda não confirmadas pelo Diretor em #165). Para arte, só CC0 ou domínio público (`TERCEIROS.md`). Material "só estudo" não vira referência de produção.
5. **Formatos "conforme suporte":** a bancada lê GLB (`pagina/glb.js`); outros formatos não são lidos hoje. Ler FBX ou BVH na bancada é trabalho novo.
6. **Resultado aprovado vira referência** com: versão (arquivo e clipe), parâmetros (perfil, armas, composição), os testes e seus valores no dia, o veredito em `aprovacoes.json` e o número da decisão. Sem decisão registrada, não é referência aprovada: é candidato.
7. **Outro jogo é estudo, não modelo a copiar** (`ip-independence`): de outro jogo entra a ideia descrita em texto, nunca o recurso.

## 3. Estrutura proposta do catálogo

Uma entrada por referência, num arquivo de catálogo da bancada (nome e lugar a decidir na implementação):

| Campo | O que é |
|---|---|
| `id` | nome curto, ASCII |
| `tipo` | `video`, `imagem`, `animacao` (GLB/glTF), `pose`, `curva` (ex.: dobra do joelho no ciclo), `trajetoria` (ponta da arma), `aprovado_animacao`, `aprovado_vfx`, `aprovado_habilidade`, `jogabilidade` |
| `origem` | `propria` (feita pela equipe), `gerada` (serviço e conta), `terceiro` (fonte e licença), `jogo_mu_video` (só olhar) |
| `licenca` | texto lido e onde foi lido, com data; vazio para própria |
| `onde` | caminho no repositório, ou "fora do git" com o caminho relativo à pasta de pesquisa |
| `uso_permitido` | `so_olhar`, `medir` (só o que é nosso ou licenciado), `usar` |
| `ligado_a` | perfil (`MOTION_PROFILES.md`), clipe, habilidade |
| `versao` | do arquivo e do clipe (data e soma, como os `ORIGEM.txt`) |
| `parametros` | perfil, armas, composição usada |
| `testes` | ids das métricas e valores no dia da aprovação |
| `decisao` | número no `DECISIONS.md`, ou vazio (= candidato) |
| `nota` | o que vale aproveitar (ex.: "proporção preparar : segurar : voltar") |

**Regra de uso por origem:**

| Origem | Pode olhar | Pode medir na bancada | Pode virar alvo numérico |
|---|---|---|---|
| `jogo_mu_video` | sim | não (só marcar entrada, saída e impacto para comparar a proporção, como o painel faz) | não |
| `terceiro` (licença conferida, sim do Diretor) | sim | sim | só com o sim do Diretor |
| `propria` / `gerada` | sim | sim | sim, depois de aprovada |
| `aprovado_*` | sim | sim | sim: é o padrão; só muda com nova decisão |

## 4. O que falta

- O arquivo do catálogo e a tela para ele (não existem).
- Curvas e trajetórias de clipes **aprovados**: o formato existe (`referencias/medidas/`, versão 2), mas a única referência gravada é de partida, não aprovada. Falta também o campo `decisao` (número da aprovação) nesse formato.
- O primeiro par vídeo ↔ clipe gravado e o primeiro veredito do Diretor (os dois arquivos estão vazios).
