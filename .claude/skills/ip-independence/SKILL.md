---
name: ip-independence
description: Sinalizar riscos de propriedade intelectual no MU Classic Evolution - ideia e mecânica (livres para estudar) × expressão (código, arte, texto, som, mapa, nome, interface, marca), referência × cópia, procedência e licença de recurso (CC0, CC-BY, MIT, Apache, GPL/LGPL), arte gerada por IA e quando pedir advogado. Use antes de um recurso entrar no repositório e ao estudar ou citar outro jogo. Não é parecer jurídico.
user-invocable: false
---

# ip-independence — referência sem cópia, procedência sempre

## Identificação

| Campo | Valor |
|---|---|
| Nome | `ip-independence` |
| O que é | Como conferir a procedência e a licença de um recurso, separar referência de cópia e reconhecer quando um assunto precisa de especialista; a skill sinaliza risco, nunca dá parecer |
| Agentes responsáveis | `github-scout` (licença e quarentena), `character-3d-specialist` e `vfx-specialist` (arte, efeito, animação), `documentation-research-specialist` (registro em `TERCEIROS.md`, pesquisa de licença), `project-critic` (conferência), Game Director (leva ao Diretor) |
| Última revisão | 2026-12-09 |
| Versão | 1.4 |

## Finalidade

O projeto é um jogo próprio "no estilo do MU" e já tem regras firmes contra cópia (arte 100% própria, nada da Webzen, OpenMU só leitura). O risco que sobra não é a cópia escancarada: é a procedência que ninguém anotou, a licença lida na etiqueta e não no arquivo, a ferramenta GPL que vira dependência, o texto ou o nome que vem do original sem ninguém decidir, e o serviço de IA cujos termos mudam. Esta skill ensina a conferir cada recurso antes de entrar, a escrever a ficha de procedência e a parar no ponto em que só um advogado responde. Diretriz do Diretor de 2026-12-09 (oficialização pendente): "outros jogos são referência de estudo, não fonte de conteúdo para reproduzir".

## Use quando / Não use quando

Use quando:
- um arquivo de fora (textura, modelo, som, fonte tipográfica, animação, código, biblioteca, dado) vai entrar no repositório ou no jogo;
- uma arte, efeito ou animação foi feita "olhando" o original ou outro jogo;
- for usar serviço de geração (ChatGPT, Tripo ou outro) ou mudar de serviço;
- alguém propuser um nome, um texto, um mapa ou uma interface "igual ao do MU";
- for publicar algo fora da máquina (site, vídeo, loja, servidor aberto).

Não use quando (vá para):
- método de estudo de outro jogo (fonte, época, grau) → `competitive-benchmarking`; mecânica do original → `pesquisar-mecanica-mu`;
- pipeline de arte em si → `Documentation/Workflows/PIPELINE_DE_ARTE.md` e `personagem-3d`;
- busca e quarentena de repositório → agente `github-scout`;
- loja, loot box e riscos legais de venda → `game-monetization`; dados pessoais → `telemetry-analytics` (ponto de especialista);
- mudar nome do projeto, de classe, mapa, item ou evento → é **identidade, categoria A**: `decisao-estrategica` (aqui só se prepara a pergunta).

## Estado no projeto

**Aprovado e em vigor** (conferido em 2026-12-09):
- `CLAUDE.md:15-18`: arte 100% própria; nunca extrair, copiar nem gerar a partir de arquivos ou imagens da Webzen; MU é referência de aparência e ritmo; exceção de folhas CC0 (#150); arte pelo padrão da **#143** (conceito no ChatGPT só com texto, aprovação, Tripo, Blender, Godot); OpenMU (MIT) é referência **de leitura**; proibido usar MuMain e `Research/Mu-LinuxMUClassicEvolution`.
- **#180, #181**: quarentena de código `Research/GitHub/` e "só estudo" `Research/SoEstudo/`; nada executado (`TERCEIROS.md:39-41`).
- Crivo do batedor: licença lida no `LICENSE`; para arte só CC0/domínio público; GPL, LGPL, AGPL, não comercial ou sem licença não baixa; nada de conteúdo de jogo comercial (`.claude/agents/github-scout.md:21-27`).
- Termos de serviço conferidos em 2026-12-05: ChatGPT (resultado do usuário, pode não ser único, proibido extrair de forma automatizada) e Tripo com assinatura (modelo do assinante, uso comercial) (`Documentation/Workflows/PIPELINE_DE_ARTE.md:113-120`).
- `.gitignore:23-28`: `Research/OpenMU` e `Research/Mu-LinuxMUClassicEvolution` nunca versionados ("contém assets copyright Webzen").

**Registrado e aguardando o Diretor** (conferido em 2026-12-09):
- **#165** (estado no índice: "Aguardando o Diretor"): o Diretor escreveu que arte de outros lugares pode ser baixada "se tiver na regra de uso não tiver nenhuma restrição de uso". As condições de `TERCEIROS.md:7-16` (só CC0 ou domínio público de fonte estabelecida, licença lida na página do arquivo, quarentena `Research/CC0/` com `ORIGEM.txt`, registro em `Documentation/TERCEIROS.md`) são "leitura do Game Director, ainda não confirmada pelo Diretor" (`TERCEIROS.md:9`). Enquanto ele não confirmar, **cada download pede o "sim" dele, item por item**; CC-BY ou qualquer condição pede o "sim" de qualquer forma.

**Riscos que existem hoje** (registro, sem juízo jurídico):

| Risco | Exemplo com arquivo:linha |
|---|---|
| O nome do projeto contém "MU" | `CLAUDE.md:1`; `Client/project.godot:13` (`config/name="MU Classic Evolution"`) |
| Nomes de classe do original no jogo e no GDD | `Client/Scripts/ClassInfo.cs:23` ("Dark Knight"); `Server/src/MuClassicEvolution.Server.Persistence/WingShieldRules.cs:166`; `Documentation/GDD.md:34` |
| Nomes de mapa | `Server/src/MuClassicEvolution.Server.Persistence/MapCatalog.cs:11` ("Lorencia") |
| Nomes de evento e NPC | `.../ShopCatalog.cs:187,200` ("Blood Castle", "Devil Square", "Charon"); `Documentation/GDD.md:128-130` |
| Nomes de item (traduzidos) e de monstro (em inglês, do original) | `.../ItemCatalog.cs:77` ("Joia da Bênção"), `:104` ("Caixa de Kundun"); `.../InvasionRules.cs:42` ("Golden Budge Dragon") |
| Dados tirados de tabelas do OpenMU (MIT) que espelham o original | `Documentation/Armas/original_armas_openmu.json`, `original_lojas_openmu.json`; #100–#102 citam "tabela do OpenMU" |
| Material com direito da Webzen no disco da equipe | `Research/Mu-LinuxMUClassicEvolution` (`.gitignore:24`); vídeos do Diretor em `Research/VideosMU/` (fora do git, só referência, #179) |
| Animações do Mixamo nos heróis sem linha em `TERCEIROS.md` | #126 registra clipes do Mixamo; #168 refez os do Dark Knight por código; não conferi se os outros modelos ainda trazem clipes do Mixamo; nenhuma menção em `TERCEIROS.md` |
| Licença conflitante em material de estudo | Quaternius: CC0 no zip × licença própria do autor desde 28/08/2026; vale a mais restrita (`TERCEIROS.md:41`) |
| Regra escrita em dois lugares, desatualizada num | `CLAUDE.md:16` ainda diz que a #150 é a "única exceção"; `TERCEIROS.md:18` registra que a #165 ampliou |
| Modelos gerados sem imagem aprovada | `PIPELINE_DE_ARTE.md:41` ("ponto aberto": baú e espada da #165 saíram do Tripo por texto) |

**Não existe:** parecer jurídico de nenhum tipo; busca de marca registrada; registro de procedência de nomes e textos; ficha de procedência por recurso fora de `TERCEIROS.md` e dos `ORIGEM.txt`.

**Espera decisão do Diretor:** confirmar as condições de `TERCEIROS.md`; se o projeto mantém nomes do original (categoria A, identidade); som e música (origem); levar a advogado antes de publicar ou abrir servidor.

## Fundamentos

- **Ideia × expressão.** A lei brasileira não protege ideias, sistemas e métodos "como tais" (Lei 9.610/98, art. 8º, I) e protege a criação expressa, inclusive programa de computador (art. 7º) [I1]. Mecânica estudada é ideia; código, arte, texto, música, mapa desenhado, interface e nome/marca são expressão ou sinal distintivo. Onde a linha passa num caso concreto é pergunta para advogado.
- **Referência × cópia.** Referência: olhar, medir ritmo, descrever com palavras próprias, refazer do zero. Cópia: extrair, traçar por cima, converter, gerar a partir da imagem do original, reproduzir texto ou nome.
- **Licença se lê no arquivo**, não na etiqueta da página (`github-scout`); a mais restrita vale quando duas não batem.
- **Saída de IA**: os termos do serviço dizem de quem é o resultado; se há proteção autoral depende de quanto a pessoa decidiu a expressão (U.S. Copyright Office, 2025 [I4]); no Brasil, ponto de especialista.
- Detalhe e licenças: `references/fundamentos.md`.

## Procedimento

1. **Identificar o recurso**: o que é, para que serve, onde vai morar. Produz: uma linha.
2. **Classificar a origem**: próprio (feito pela equipe), gerado (serviço e conta), terceiro (fonte e licença), derivado do original (proibido). Produz: a classe.
3. **Ler a licença no lugar certo** (página do arquivo, `LICENSE`, termos do serviço na data) e anotar o que ela obriga (§2 de `references/fundamentos.md`). Produz: obrigações.
4. **Quarentena e registro**: `Research/CC0/` ou `Research/GitHub/` com `ORIGEM.txt`; linha em `TERCEIROS.md` antes de entrar no jogo. Produz: ficha (`templates/ficha-de-procedencia.md`).
5. **Passar a checklist** `checklists/recurso-novo.md`.
6. **Parar e levar ao Diretor** quando a checklist der "precisa de sim" ou "levar a especialista" (§4 de `references/fundamentos.md`). Produz: pergunta curta, sem parecer.
7. **Nomes e textos**: se o recurso é nome, texto ou interface do original, registrar como risco e preparar a pergunta de identidade (A); nunca trocar nome por conta própria.

## Como analisar

- **De onde veio cada pedaço?** Um modelo pode ter malha própria, textura CC0 e animação de terceiro: cada parte tem procedência.
- **Que obrigação a licença cria se o jogo for distribuído?** Aviso, atribuição, código aberto, mesma licença.
- **O que mudou na fonte desde a leitura?** Licenças e termos mudam (Quaternius, termos de IA): guardar data e, se possível, cópia da licença.
- **A semelhança é de ideia ou de expressão?** Descrever o que é igual (forma, cor, nome, texto, traço) e o que é próprio.
- **Quem decide**: recurso CC0 de fonte estabelecida → condições da #165 **e o "sim" do Diretor para o download** (a #165 aguarda a confirmação dele); qualquer condição, dependência nova, nome, publicação → Diretor; dúvida jurídica → especialista.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Confiar na etiqueta "free" do site | Pressa | Ler a licença da página do arquivo e a da fonte; anotar data |
| Achar que MIT é "sem obrigação" | Licença curta | MIT exige manter o aviso de copyright em cópias substanciais |
| Usar ferramenta GPL como biblioteca do jogo | Funciona | GPL/LGPL criam obrigações ao distribuir; dependência nova é A |
| Gerar arte a partir de captura do MU | "É só referência" | Proibido (`CLAUDE.md:15`); vídeo do Diretor só para ritmo e aparência descritos em texto |
| Copiar texto de guia ou wiki para o jogo | Economia de tempo | Parafrasear; texto de jogo é expressão |
| Trocar o nome de uma classe "para evitar problema" | Boa intenção | É identidade (A); preparar a pergunta |
| Dizer "isso é permitido por lei" | Querer ajudar | A skill sinaliza; quem afirma é advogado |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Notificação por nome ou marca ao publicar | Nome do original em título, loja, site ou vídeo público |
| Recurso sem procedência descoberto tarde | Arquivo em `Client/Assets/` sem linha em `TERCEIROS.md` nem `kit.json` |
| Licença que muda depois do download | Página da fonte com data de atualização recente |
| Obrigação de licença copyleft ao distribuir | Pacote GPL/LGPL referenciado pelo cliente ou servidor |
| Saída de IA parecida com obra de outro | Imagem gerada com estilo ou personagem reconhecível |
| Comercial: o servidor ou a loja não pode abrir por pendência de PI | Nenhum parecer antes de "abrir para fora" (`live-operations`) |

## Qualidade, aceitação e métricas

Pronto quando: cada recurso tem ficha com origem, licença lida (onde e quando), obrigações, quarentena e linha em `TERCEIROS.md`; riscos de nome ou expressão registrados com arquivo:linha; o que vai ao Diretor e ao especialista está escrito como pergunta; nenhum parecer foi dado. Métricas: recursos no jogo sem linha de procedência (meta de processo: zero); pendências "levar a especialista" abertas; licenças reconferidas na revisão periódica.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao classificar um recurso: ideia × expressão, licenças em linguagem simples, IA e termos, quando parar, fontes.
- `templates/ficha-de-procedencia.md` — use para cada recurso que entra.
- `checklists/recurso-novo.md` — passe antes de um recurso entrar no repositório.
- `examples/dois-recursos-registrados.md` — leia antes da primeira conferência: a textura `dark_wooden_planks` e o three.js passados pela checklist.
- `checklists/validacao.md` — confira a entrega feita com a skill.

## Fontes

- `CLAUDE.md` (decisões fixas); decisões #143, #150, #165, #179, #180, #181, #126, #168; `Documentation/TERCEIROS.md`; `Documentation/Workflows/PIPELINE_DE_ARTE.md` §6; `.claude/agents/github-scout.md`.
- Fontes externas (2026-12-09) em `references/fundamentos.md` §6. As pesquisas competitivas não têm relatório de PI; `competitive-benchmarking` trata o método de estudo.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; diretriz do Diretor sobre propriedade intelectual |
| 2026-12-09 | Versão 1.1: Descrição encurtada para até 420 caracteres | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: a #165 saiu de "Aprovado e em vigor" para "Registrado e aguardando o Diretor"; download de arte CC0 pede o "sim" dele por item | Reconferência do `project-critic` de 2026-12-09 (achado G3) |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
