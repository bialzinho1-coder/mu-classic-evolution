# Exemplo trabalhado — dois recursos de `TERCEIROS.md` pela checklist

> Conferência feita com esta skill em 2026-12-09, só lendo o repositório (`Documentation/TERCEIROS.md`, `Research/CC0/.../ORIGEM.txt`, `kit.json`, `.gitignore`, a página do visualizador). Nada foi baixado nem aberto na rede para este exemplo. **Não é parecer jurídico.** Os recursos já entraram por decisão (#165, #166, #167); o exemplo mostra o que a ficha cobre e o que falta, sem reabrir a decisão.

## Recurso 1 — textura `dark_wooden_planks` (Poly Haven)

Registro: `Documentation/TERCEIROS.md:24`; quarentena `Research/CC0/polyhaven/dark_wooden_planks/ORIGEM.txt`; derivado em `Client/Assets/Environment/Lorencia/Kit/texturas/kit.json:60-62`.

| Item da checklist `recurso-novo.md` | Resposta | Onde se vê |
|---|---|---|
| Nada vem do original ou de jogo comercial | sim | Fonte Poly Haven |
| Classe de origem escrita | sim (terceiro) | `TERCEIROS.md:24` |
| Endereço exato da página do arquivo, autor, data | sim (página, Amal Kumar, 2026-12-06) | `ORIGEM.txt` linhas 1-5 |
| Versão ou soma de conferência | **parcial**: o `ORIGEM.txt` diz "md5 conferido" e dá os tamanhos, mas **não guarda o valor do md5** | `ORIGEM.txt` linhas 7-10 |
| Licença lida na página do arquivo, com data | sim (CC0, lida na página e na página de licença da fonte) | `ORIGEM.txt` linha 4 |
| Página e fonte batem | sim | idem |
| Obrigações escritas | sim: nenhuma (sem atribuição obrigatória) | `TERCEIROS.md:24` |
| Arte CC0 (condições da #165, que aguarda a confirmação do Diretor) | sim | — |
| Marca, patente, imagem | n/a (textura de madeira); a CC0 não cobre marca nem patente (`references/fundamentos.md` §2) | — |
| Quarentena fora do git | sim (`.gitignore:31` `/Research/CC0/`) | — |
| Nada executado | sim (imagens) | — |
| Linha em `TERCEIROS.md` e origem do derivado | sim; `kit.json` diz como foi reduzida e recolorida | `kit.json:60` |
| Semelhança com outro jogo | n/a | — |
| Casos de "levar a especialista" | nenhum hoje; passa a valer se o jogo for publicado (§4 item 1) | — |

Falta, para a ficha ficar completa: o valor da soma de conferência; uma cópia (ou captura em texto) da página de licença na data, porque a quarentena está fora do git e a página da fonte pode mudar; a confirmação pelo Diretor das condições da #165 (`TERCEIROS.md:9` diz que são "leitura do Game Director, ainda não confirmada").

## Recurso 2 — three.js 0.170.0 (ferramenta do visualizador)

Registro: `Documentation/TERCEIROS.md:33`; uso em `Tools/Visualizador/pagina/index.html:10,42-46` (mapa de importação aponta para `cdn.jsdelivr.net/npm/three@0.170.0`); decisão #166.

| Item da checklist | Resposta | Onde se vê |
|---|---|---|
| Nada vem do original | sim | — |
| Classe de origem | sim (terceiro, biblioteca) | `TERCEIROS.md:33` |
| Endereço, autor, versão | sim: threejs.org e o repositório; versão 0.170.0 | idem |
| Soma de conferência | **não**: a página carrega da rede a cada abertura; não há integridade (`integrity`) no mapa de importação nem cópia local | `index.html:42-46` |
| Licença lida no `LICENSE`, com data | **parcial**: "MIT" está escrito, mas não onde nem quando foi lida | `TERCEIROS.md:33` |
| Obrigações escritas | **não**: o MIT pede manter o aviso de copyright em cópias; como nenhum arquivo do three.js está no repositório, hoje não há cópia a acompanhar — isso não está escrito | — |
| Copyleft ou condição | não (MIT) | — |
| Quarentena | n/a (não baixado; carregado por CDN) | — |
| Nada executado da quarentena | n/a; mas o código **é executado** no navegador de quem abre a página, vindo de terceiro (CDN) — risco de cadeia de fornecimento, não de licença; levar ao `software-architect` se a página sair da máquina | `index.html:42-46` |
| Linha em `TERCEIROS.md` | sim | — |
| Entra no jogo distribuído | não ("o cliente do jogo continua em Godot") | `TERCEIROS.md:33` |

Falta: anotar onde e quando a licença foi lida; escrever a obrigação do MIT para o dia em que alguém copiar o arquivo para o repositório; registrar que a CDN é uma dependência de rede.

## O que o exemplo mostra para além dos dois recursos

- O registro do projeto é bom no essencial (página, autor, licença, data, uso, quarentena). O que costuma faltar é a **prova congelada**: soma, cópia da licença na data, local da leitura.
- O que está fora de `TERCEIROS.md` pesa mais que os detalhes acima: as animações do **Mixamo** citadas na #126 não têm linha (não conferi se ainda estão nos modelos dos heróis além do Dark Knight, refeito na #168); a licença do **Quaternius** em `Research/SoEstudo/` não bate (`TERCEIROS.md:41`); `CLAUDE.md:16` está desatualizado em relação à #165 (`TERCEIROS.md:18`).

## Perguntas ao Diretor (uma por vez, pela `decisao-estrategica` quando for A)

1. Confirma as condições da #165 como escritas em `TERCEIROS.md:7-16`?
2. As animações do Mixamo ainda usadas (se houver) devem ser registradas ou trocadas? (Antes: inventário pelo `character-3d-specialist`.)
3. Quando o projeto for mostrado fora da máquina, haverá revisão por especialista em PI (nome do jogo e nomes do original)?
