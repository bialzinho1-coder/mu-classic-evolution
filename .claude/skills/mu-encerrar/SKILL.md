---
name: mu-encerrar
description: Encerra uma sessão de trabalho do MU Classic Evolution - confere o que foi feito, o git e os testes, registra o que ficou incompleto e as decisões pendentes, atualiza o painel PROJECT_STATUS.md e o roadmap, e deixa escrito o ponto exato de continuidade. Use quando o Diretor disser que vai parar, quando a conversa estiver longa demais, ou ao fechar um ciclo importante de trabalho.
---

# Encerrar a sessão — /mu-encerrar

O objetivo é que a próxima sessão, que não verá esta conversa, saiba exatamente onde o projeto está. O que vale é o que está escrito no repositório.

Duas regras acima de todas:

- **Não descarte trabalho não concluído.** Nada de `git checkout`, `git stash`, `git reset` nem apagar arquivo para "deixar limpo". O que está pela metade fica onde está e é descrito.
- **Não declare pronto o que não foi validado.** Sem teste, a situação é "feito, não testado".

## 1. O que foi feito nesta sessão

- Liste as entregas pela conversa e por `git log --oneline` desde o começo da sessão: número da decisão, tema, commit.
- Separe em três grupos: **concluído e validado**, **feito e não validado**, **começado e não terminado**.

## 2. Conferir o git

- `git status --short` e `git log origin/main..HEAD`: há algo sem commit ou sem push?
- **Não faça commit nem push por conta própria.** Diga o que está pendente e pergunte.
- Arquivos temporários de teste dentro do repositório: tire só os que você mesmo criou nesta sessão.

## 3. Conferir os testes

- Veja se o servidor está ligado (`Get-Process -Name 'MuClassicEvolution.Server.Host'`, no PowerShell).
  - Desligado: rode `dotnet test Server/MuClassicEvolution.Server.slnx` e anote os números.
  - Ligado pelo Diretor (jogo aberto): **não feche**. Rode os de rede normalmente e os de jogo com `--no-build` no projeto `Server/tests/MuClassicEvolution.Server.Gameplay.Tests`, e registre que rodaram sobre os binários já compilados. Se o código mudou depois da última compilação, registre que a suíte de jogo **não foi conferida**.
- Teste que falha é registrado como problema no painel, com a saída. Não se ignora nem se desliga.

## 4. Processos e dados de teste

- Processos que **você** abriu: servidor, janelas do jogo de teste. O editor do Godot e o jogo abertos pelo Diretor não são seus.
- Dados de teste: contas, personagens e itens criados para teste apagados do banco; lembrança de login de teste removida.

## 5. Atualizar o painel

Em `Documentation/PROJECT_STATUS.md` (leia o trecho antes de alterar):

1. `python Tools/Docs/painel_status.py --atualizar` regrava as contagens e as decisões.
2. **Seção 3 (sistemas):** só os sistemas que mudaram nesta sessão — status, o que entrou, o que ficou pendente, última validação com a decisão ou o teste que prova.
3. **Seção 4 (roadmap):** concluídas, em andamento, próximas, bloqueadas.
4. **Seção 5 (decisões):** as identificadas e ainda não apresentadas; as que esperam o Diretor.
5. **Seção 6 (problemas):** defeito novo ganha o próximo `P-nn`, com prioridade, responsável e situação; o corrigido recebe "Corrigido (#N)"; o que já estava marcado como corrigido no encerramento anterior sai da tabela.
6. **Seção 7 (continuidade):** reescreva inteira — data, feito, em andamento com o ponto exato da parada, o que está sem commit, os testes, as decisões que esperam o Diretor, o próximo passo como comando e os avisos.
7. A data em "Última atualização", no topo.

Se o trabalho em andamento precisa de mais do que cabe na seção 7 (mais de umas dez linhas), escreva a passagem em `Documentation/Reports/AAAA-MM-DD_passagem.md` e aponte para ela da seção 7. Só o que não está no código nem no git: o porquê, o ponto da parada, o que o Diretor decidiu. Nada de senha, chave ou credencial de teste.

## 6. Atualizar o roadmap, se for o caso

- Etapa fechada nesta sessão e ainda sem linha no `ROADMAP.md`: skill `atualizar-documentacao`.
- Pendência do roadmap resolvida por uma decisão: marque, citando o número.
- Não crie etapa nova no roadmap sem pedido do Diretor.

## 7. O que é permanente

- Decisão tomada vai para o `DECISIONS.md` (skill `atualizar-documentacao`; categoria A, skill `decisao-estrategica`), não só para o painel.
- Preferência do Diretor que vale para as próximas sessões vai para a memória do Claude.

## 8. Conferir e avisar o Diretor

Rode `python Tools/Docs/painel_status.py` e confirme que os blocos automáticos batem.

Depois diga, curto:

```
ENCERRAMENTO — AAAA-MM-DD
CONCLUÍDO E VALIDADO:
FEITO, NÃO VALIDADO:
INCOMPLETO: (o quê, em que ponto parou)
SEM COMMIT / SEM PUSH:
TESTES: (números, e o que não foi rodado)
DECISÕES PENDENTES:
PRÓXIMO PASSO: (o comando exato para retomar)
```

Se o painel ou o roadmap mudaram, isso também é alteração sem commit: pergunte se faz o commit.
