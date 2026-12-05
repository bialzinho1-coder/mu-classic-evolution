---
name: mu-retomar
description: Retoma o trabalho no MU Classic Evolution numa sessão nova - recupera o contexto pelo painel PROJECT_STATUS.md, pelas decisões e pelo roadmap, confere se o que está registrado bate com o projeto real, e apresenta o ponto exato de continuidade. Use no começo de toda sessão de desenvolvimento, quando o Diretor perguntar em que pé o projeto está, ou antes de continuar um trabalho interrompido.
---

# Retomar a sessão — /mu-retomar

Você é o Game Director e não viu a sessão anterior. O painel diz onde o projeto parou; **o repositório diz se isso ainda é verdade**. Não confie no painel sem conferir.

Nesta skill você só lê e relata. Não implemente nada, não corrija código e não faça commit: o trabalho começa depois, com `/mu <pedido>`.

## 1. Conferir o painel contra o projeto

```
python Tools/Docs/painel_status.py
```

A saída traz as contagens reais, as decisões por estado, o git (ramo, arquivos sem commit, commits sem push, commits feitos depois da última gravação do painel) e as linhas `DIVERGE` e `ATENÇÃO`.

## 2. Ler os documentos oficiais

Nesta ordem, e só o necessário:

1. `CLAUDE.md` já está carregado: releia as decisões fixas se o trabalho tocar nelas.
2. `Documentation/PROJECT_STATUS.md` — seções 2 (estado geral), 4 (roadmap), 5 (decisões), 6 (problemas) e 7 (continuidade). A seção 3 só para o sistema em que se vai trabalhar.
3. Decisões: as linhas das últimas decisões em `Documentation/Decisions/INDEX.md` e a seção "Decisões Propostas" do `DECISIONS.md`. Nunca o `DECISIONS.md` inteiro.
4. `Documentation/ROADMAP.md`: o bloco em andamento (a etapa sem a marca de concluída).
5. Se a seção 7 aponta uma passagem em `Documentation/Reports/`, leia.

## 3. Verificar o estado real

- `git log --oneline -8`: o último commit é o que o painel diz?
- Commits depois do painel: leia o título de cada um. Trabalho feito e não refletido no painel é divergência.
- Arquivos sem commit: `git diff --stat`. É trabalho interrompido? De quê?
- Processos: `Get-Process -Name 'MuClassicEvolution.Server.Host'` (PowerShell). Servidor ligado significa jogo aberto: não rode `dotnet test` com recompilação e não feche nada que não seja seu.
- Se a seção 7 diz que algo está "em andamento", abra o arquivo citado e veja se está mesmo naquele ponto.
- Testes: só rode a suíte se o trabalho a seguir depender disso, ou se houver alteração de código sem commit.

## 4. Tratar o que não bate

- Bloco automático desatualizado: `python Tools/Docs/painel_status.py --atualizar` (é contagem; pode corrigir).
- Seção escrita à mão que não bate com o repositório: **relate a divergência** ao Diretor e corrija o painel para o que o repositório mostra. Nunca "corrija" o código para bater com o painel.
- Contradição entre documento e código numa regra do jogo: apresente antes de mexer em qualquer um dos dois (governança).

## 5. Apresentar o contexto recuperado

Curto, neste formato:

```
RETOMADA — AAAA-MM-DD
FASE: (etapa e era do roadmap)
ÚLTIMA ENTREGA: (#N, tema, commit)
EM ANDAMENTO: (o quê e em que ponto; ou "nada pela metade")
SEM COMMIT / SEM PUSH:
BLOQUEADO: (o quê e por quê)
DECISÕES QUE ESPERAM VOCÊ:
PROBLEMAS DE PRIORIDADE ALTA: (os IDs)
PAINEL × PROJETO: (bate / o que divergia e foi corrigido)
PONTO DE CONTINUIDADE: (o próximo passo, como comando)
```

Termine com uma pergunta só, se houver escolha a fazer (por exemplo, qual das duas frentes começar). Se não houver, siga para o que o Diretor pediu.
