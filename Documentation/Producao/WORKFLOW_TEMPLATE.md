# Modelo de documentação de workflow (2026-12-10)

**Estado:** modelo pedido pelo Diretor (hipótese estratégica #207, `PRODUCT_EVOLUTION.md` §4). Um workflow documentado aqui só vira Skill (formato de `Documentation/Skills/MODELO_DE_SKILL.md`) quando tiver registro de produção que prove que funciona (`PRODUCTION_LOG.md`) e a aprovação do Diretor. **Hoje nenhum workflow da bancada está aprovado.**

## Cabeçalho

| Campo | Instrução |
|---|---|
| Nome | verbo + objeto ("medir um golpe e comparar com a referência") |
| Versão | 0.x enquanto não aprovado; 1.0 na aprovação do Diretor |
| Estado | **rascunho** (escrito, não usado) / **em teste** (usado, sem registro completo) / **comprovado** (registro de produção mostra que funciona) / **aprovado pelo Diretor** (com a decisão) |
| Data | da última revisão |
| Registros de produção | entradas do `PRODUCTION_LOG.md` e decisões que sustentam o estado; sem registro, o estado não passa de "em teste" |

## Os doze campos (na ordem do Diretor)

1. **Objetivo:** o problema real do jogo que o workflow resolve, em uma frase.
2. **Pré-requisitos:** o que precisa existir antes (modelo, clipe, perfil, servidor da bancada, jogo fechado ou não).
3. **Referências:** documentos, decisões, vídeos (só para olhar) e referências de medidas usadas, com o estado de aprovação de cada uma.
4. **Etapas de execução:** passos numerados, cada um com o comando ou a ação exata.
5. **Ferramentas utilizadas:** comandos, arquivos e versões (bancada, gerador, Blender, Godot), com o que cada uma faz no workflow.
6. **Parâmetros técnicos:** os valores usados (α, β, alvo, armas…), de onde vêm e se são regra, proposta ou aprovados.
7. **Critérios de qualidade:** as métricas e a classe de cada uma (erro objetivo, aviso técnico, medida, avaliação artística; `QUALITY_STANDARDS.md`).
8. **Testes obrigatórios:** os testes de linha de comando que precisam passar e o que cada um prova.
9. **Erros conhecidos:** o que já deu errado ao usar, com o registro onde aconteceu.
10. **Estratégias de correção:** o que fazer em cada erro conhecido, e o limite de tentativas (`AI_PRODUCTION_PIPELINE.md` §2).
11. **Critérios de aprovação:** quem aprova o quê (a máquina não aprova estética; o Diretor aprova o resultado).
12. **Exemplos funcionais:** uma execução real, com a saída e a data; nunca um exemplo inventado.

## Workflows candidatos (estado real em 2026-12-10)

| Workflow | Ferramenta | Uso real | Estado | Registro |
|---|---|---|---|---|
| Medir um golpe e comparar com a referência | `cli.mjs medir` / `comparar`; `window.bancada.medidas()` / `compararCom()` | uma vez (AttackDual; referência de partida gravada e comparada com diferença 0) | **em teste**; não aprovado | #206; `PRODUCTION_LOG.md` |
| Compor rastro + partículas de impacto | composição 1.1 na página; `window.bancada.aplicarComposicao`; desde a rodada 8, medida com `cli.mjs medir --composicao` e a folha de quadros | uma composição (AttackDual 903 + 903; 28 de 33 dentro) | **em teste**; nada visto no Godot | #204, #205, #208 |
| Corrigir caminhada pelo diagnóstico da marcha | bancada (marcha) + gerador `Tools/Blender/heroi/` + `trocar_clipes.py` | uma vez (Walk, Walk2H, WalkDual) | **em teste**; candidato aguardando o Diretor | #201, #202 |
| Corrigir pesos de malha por script | bancada (deformação) + `corrigir_calca.py` / `medir_calca.py` | uma vez (calça do conjunto 1; primeira tentativa reprovada pelas medidas, segunda num candidato) | **em teste**; candidato aguardando o Diretor | #203 |
| Validar composição no Godot | `cli.mjs godot-pedido` → roteiro de teste no Godot (`Tools/Efeitos/composicao_godot.gd`, cópia de teste, jogo do Diretor fechado) → `cli.mjs comparar-godot`; `Tools/Efeitos/chaves_do_clipe.gd` | uma execução (AttackDual, 1×; 38 dentro, 15 fora; funcionou na primeira) | **em teste**; tolerâncias e aparência aguardam o Diretor | #210 |
| Ciclo controlado de correção de composição (rodada 8) | `cli.mjs ciclo`, `versoes`, `diferenca`, `restaurar`; `perfis/correcoes.json` | um ensaio no AttackDual (rodada 1 aplicada, parou na 2, 29 de 33); `--aplicar` só numa cópia, nunca na pasta real | **em teste**; não aprovado | #208 |

## Exemplo (rascunho, não aprovado): medir um golpe e comparar com a referência

| Campo | Conteúdo |
|---|---|
| Cabeçalho | versão 0.1; **rascunho, não aprovado**; 2026-12-10; registros: #206, `PRODUCTION_LOG.md` (medidas do golpe) |
| 1. Objetivo | saber, por número, o que mudou num golpe entre duas versões do clipe, antes de mostrar ao Diretor |
| 2. Pré-requisitos | Node e Python; o herói em `Client/Assets/Models/` (ou um candidato em `Tools/Bancada/saida/candidatos/`); uma referência em `Tools/Bancada/referencias/medidas/`; perfil do golpe em `Tools/Bancada/perfis/` (sem perfil, as fases de segurar não são medidas) |
| 3. Referências | `AttackDual_903_903_jogo` (referência de partida, **não aprovada pelo Diretor**); `ANIMATION_BIBLE.md` §4; `VALIDATION_RULES.md` §1.7 |
| 4. Etapas | (1) `node Tools/Bancada/cli.mjs medir --clipe AttackDual --direita 903 --esquerda 903 --modelo candidato --json`; (2) `node Tools/Bancada/cli.mjs comparar AttackDual_903_903_jogo --modelo candidato --json`; (3) ler a contagem e as medidas que mudaram; (4) se o alvo ou os parâmetros diferem da referência, a comparação avisa e não dá diferença nessas medidas; (5) levar ao Diretor os números com a captura ou a bancada aberta |
| 5. Ferramentas | `cli.mjs` (mesmas contas da página: `pagina/golpe.js`, `pagina/perfis.js`); na página, botão Medir (tecla G) |
| 6. Parâmetros | α 0,25, β 1,5 m/s, segurar ≥ 2 quadros (proposta, `perfis/ataque_duplo.json`); alvo 2,0 m (regra) e raio 0,30 (proposta); amostragem 1/120 s (pico até ~2% abaixo) |
| 7. Qualidade | corte por andar ≤ 55% (erro objetivo); lâmina ao alvo ≤ 0,10 m (aviso técnico, provisório); o resto é "medida" sem esperado; peso e leitura: avaliação artística |
| 8. Testes | `node Tools/Bancada/testes/validar_golpe.mjs` (77 conferências), `python -B Tools/Bancada/testes/validar_medidas.py` (56 casos) |
| 9. Erros conhecidos | comparar com referência de outro alvo ou outros parâmetros (a ferramenta avisa); arma que não é da postura do clipe (sai com código 1) |
| 10. Correção | regravar a referência só com "substituir" e com o motivo; nunca trocar parâmetro para "passar" |
| 11. Aprovação | o Diretor aprova o golpe; o número só informa |
| 12. Exemplo | 2026-12-10, herói do jogo: contagem 2 dentro, 2 fora, 48 medidas, 1 artístico; referência regravada, 52 medidas, diferença 0 (`Tools/Bancada/VALIDACAO.md`, rodada 7) |
