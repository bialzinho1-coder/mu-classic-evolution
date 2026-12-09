# ip-independence — fundamentos

Leia ao classificar um recurso ou uma semelhança. **Nada aqui é parecer jurídico**: é o mínimo para reconhecer o risco e saber quando parar. Fontes externas na §6 (pesquisa de 2026-12-09, grau A oficial, B resumo mantido ou imprensa, C relato; "lida" ou "trecho"). As buscas não citaram o projeto.

## 1. Ideia × expressão (o que se pode estudar e o que não se copia)

- A Lei 9.610/98 protege "as criações do espírito, expressas por qualquer meio", inclusive obras audiovisuais e programas de computador (art. 7º; o programa tem lei própria, §1º) e diz que **não** são objeto de proteção "as idéias, procedimentos normativos, sistemas, métodos, projetos ou conceitos matemáticos como tais" (art. 8º, I) [I1].
- Leitura de trabalho (não parecer): estudar e reimplementar uma **mecânica** (ciclo semanal de cerco, joia que sobe item, evento em horário fixo) é trabalhar com ideia e sistema; reproduzir **expressão** (código, arte, textura, modelo, som, música, texto, mapa desenhado, interface, logotipo) não é permitido sem licença.
- **Nomes e marcas** são outro regime (propriedade industrial, marca registrada). Se um nome de classe, mapa, item, evento ou do próprio jogo é marca de alguém, e o que isso implica, só um especialista responde. Esta skill registra onde os nomes estão e prepara a pergunta de identidade.
- **Fórmulas e tabelas**: números de regra são próximos de "sistema"; uma tabela inteira copiada de um arquivo é próxima de "expressão" ou de base de dados. Caso a caso, com especialista (Hipótese de trabalho).

| Situação | Classe | O que fazer |
|---|---|---|
| Descrever em texto próprio como o Blood Castle funciona e implementar | Ideia | Pode; citar fonte (`pesquisar-mecanica-mu`) |
| Usar o nome "Blood Castle" no jogo | Nome do original | Risco registrado; decisão de identidade (A) |
| Desenhar o Dark Knight "como no original, no nosso estilo" a partir de conceito gerado por texto | Referência | Pipeline #143, sem imagem do jogo |
| Gerar imagem a partir de captura do MU | Cópia | Proibido |
| Ler o código do OpenMU e escrever o nosso | Referência de leitura | Pode; não colar trechos |
| Colar trecho do OpenMU no servidor | Cópia sob licença MIT | Obrigação de aviso; decisão do Game Director com registro; evitar |
| Usar `.bmd`, `.ozj`, texturas, sons do cliente original | Expressão do original | Proibido, sem exceção |

## 2. Licenças em linguagem simples

Resumo conferido em choosealicense.com [I2] e nos textos da Creative Commons [I3][I5]. Obrigação vale sobretudo quando o material é **distribuído** (no cliente, num pacote, num site).

| Licença | Pode usar comercialmente? | O que obriga | Atenção no projeto |
|---|---|---|---|
| **CC0 1.0** | Sim | Nada: renúncia de direitos autorais e conexos; sem garantia [I3] | Não renuncia **marca nem patente** (§4(a)); não garante que o autor tinha o direito (§4(c)) [I3]. Condições da #165, que aguarda a confirmação do Diretor |
| **Domínio público** | Sim | Nada | Conferir se é mesmo (data, país) |
| **CC-BY 4.0** | Sim | Manter autor, aviso de direitos, aviso da licença, aviso de garantia e link; **dizer se modificou**; pode ser feito "de maneira razoável" (ex.: página de créditos) [I5] | Pede o "sim" do Diretor (`TERCEIROS.md:14`) |
| **MIT** | Sim | Manter o aviso de copyright e a licença nas cópias [I2] | OpenMU (leitura); three.js |
| **BSD-3-Clause** | Sim | Aviso e licença; não usar o nome dos autores para promover [I2] | — |
| **Apache-2.0** | Sim | Aviso, licença, **dizer o que mudou**; concede patente; não concede marca [I2] | Quartz.NET, gltf-validator |
| **MPL-2.0** | Sim | Arquivos modificados continuam abertos sob MPL [I2] | Copyleft por arquivo |
| **LGPL-3.0** | Sim | Código-fonte da biblioteca e mesma licença para ela; quem usa precisa poder trocar a biblioteca [I2] | Hangfire (núcleo); exige cuidado ao distribuir; dependência é A |
| **GPL-3.0** | Sim | Ao distribuir o programa que a inclui: código-fonte e mesma licença [I2] | Complemento do Blender em quarentena (`TERCEIROS.md:39`): ferramenta interna, não entra no jogo |
| **"Grátis", "uso pessoal", "não comercial", licença própria do site, sem licença** | Não presumir | — | Não baixa; relata (`github-scout`) |

Regras práticas: ler a licença no arquivo e na página da fonte, anotar a data e guardar cópia se possível; quando duas informações não batem, vale a mais restrita (`TERCEIROS.md:41`).

## 3. Arte gerada por IA e termos de serviço

- Os termos do ChatGPT e do Tripo foram lidos em 2026-12-05 e estão em `Documentation/Workflows/PIPELINE_DE_ARTE.md:113-120` (ChatGPT: resultado do usuário, pode não ser único, proibido extrair de forma automatizada; Tripo com assinatura: modelo do assinante, uso comercial, continua após cancelar). "Leitura do Game Director, não parecer jurídico."
- O U.S. Copyright Office (Parte 2 do relatório sobre IA, 29/01/2025) concluiu que saída de IA só tem proteção onde uma pessoa determinou os elementos expressivos; escolher entre opções geradas não é autoria [I4] (trecho). Lei brasileira e aplicação ao projeto: especialista.
- Consequências de trabalho: (a) o que dá autoria ao projeto é o trabalho humano em cima (Blender, ajuste, montagem) — registrar o que foi feito à mão; (b) nunca usar imagem, nome de marca ou personagem de terceiro no pedido ao gerador (o projeto já pede "só texto, nunca imagem do jogo"); (c) reconferir os termos a cada troca de plano ou de serviço; (d) saída parecida demais com obra conhecida não entra.

## 4. Quando parar e pedir revisão especializada (advogado)

Pare, registre e leve ao Diretor como "levar a especialista" quando:
1. for **publicar** algo fora da máquina: servidor aberto, site, loja, vídeo promocional, nome registrado de domínio ou de empresa;
2. o recurso ou a ideia em causa usa **nome, logotipo ou marca** de terceiro (inclui o nome do jogo e dos elementos do original);
3. uma licença tem **condição** (atribuição, copyleft, não comercial, licença própria) ou duas informações de licença **não batem**;
4. houver **dúvida se algo é ideia ou expressão** (tabela inteira de dados, mapa com o mesmo traçado, interface com a mesma disposição);
5. chegar **notificação**, reclamação ou pedido de retirada;
6. houver **venda** ou monetização (`game-monetization`);
7. houver **dado pessoal** (`telemetry-analytics`).

A skill nunca responde "pode" ou "não pode" nesses casos: descreve o fato, mostra o arquivo:linha e formula a pergunta.

## 5. Referências de mercado

Esta skill não traz casos de disputa de outros jogos: a pesquisa competitiva do projeto não cobriu PI, e casos judiciais exigem leitura especializada para não induzir conclusão errada. Se um caso for necessário, pesquisar com `competitive-benchmarking`, grau A (decisão publicada) e marcar o país e a data.

## 6. Fontes externas (2026-12-09)

| Nº | Título | Organização | URL | Época | Grau | Leitura | Usada para |
|---|---|---|---|---|---|---|---|
| I1 | Lei nº 9.610, de 19 de fevereiro de 1998 (direitos autorais), arts. 7º e 8º | Presidência da República | https://www.planalto.gov.br/ccivil_03/leis/l9610.htm | 1998, texto compilado | A | lida (arts. 7º e 8º) | Ideia × expressão; programa de computador |
| I2 | Appendix (tabela de licenças) | choosealicense.com (GitHub) | https://choosealicense.com/appendix/ | Atual | B (resumo mantido, não é o texto da licença) | lida | Condições de MIT, BSD, Apache, MPL, LGPL, GPL, CC0, CC-BY |
| I3 | CC0 1.0 Universal — Legal Code | Creative Commons | https://creativecommons.org/publicdomain/zero/1.0/legalcode.en | 1.0 | A | lida | O que a renúncia cobre; marca e patente fora; sem garantia |
| I4 | Copyright Office Releases Part 2 of Artificial Intelligence Report | U.S. Copyright Office | https://copyright.gov/newsnet/2025/1060.html | 29/01/2025 | A | trecho | Autoria humana em saída de IA (EUA) |
| I5 | Attribution 4.0 International — Legal Code | Creative Commons | https://creativecommons.org/licenses/by/4.0/legalcode.en | 4.0 | A | lida (§2 e §3) | O que a atribuição exige |

Textos integrais das licenças MIT, Apache, GPL e LGPL ficam em https://opensource.org/licenses e https://www.gnu.org/licenses/ (não lidos nesta pesquisa; o resumo acima vem de [I2]).
