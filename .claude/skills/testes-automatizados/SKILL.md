---
name: testes-automatizados
description: Escreve e roda os testes automatizados do servidor do MU Classic Evolution (regras de jogo e mensagens de rede) e orienta o teste ao vivo com o jogo aberto. Use ao implementar uma regra, ao corrigir um defeito, ou quando pedirem para testar algo.
argument-hint: "[sistema ou regra]"
---

# Testes automatizados

## Onde ficam

| Projeto | O que testa |
|---|---|
| `Server/tests/MuClassicEvolution.Server.Gameplay.Tests` | Regras, catálogos e serviços |
| `Server/tests/MuClassicEvolution.Server.Network.Tests` | Leitura e escrita das mensagens, canal seguro |

Antes de escrever, abra um teste vizinho do mesmo sistema e siga o padrão dele (nomes, montagem, como o banco é simulado).

## O que todo teste novo cobre

- O caminho normal.
- **As recusas**: sem permissão, valor fora do limite, alvo inexistente, nível ou classe errados, repetição.
- As bordas: zero, um, o máximo, o máximo mais um.
- Para mensagem: escrever e ler de volta dá o mesmo valor, inclusive com texto acentuado e campos vazios.
- Para correção de defeito: um teste que **falha antes** da correção e passa depois.

## Rodar

```
dotnet test Server/MuClassicEvolution.Server.slnx
```

- Não rode com o servidor ligado: os arquivos ficam presos e a compilação falha.
- Relate o total, quantos passaram e quantos falharam, com a saída das falhas.
- Teste que falha é informação: conserte a causa ou reporte. Nunca desligue, apague ou afrouxe a verificação para passar.
- Teste que depende de sorte usa semente ou gerador fixo.

## Teste ao vivo

Para o que só aparece com o jogo aberto (tela, animação, sincronização entre jogadores, gravação no banco):

- Um por vez: o servidor usa uma porta só (55901) e um banco só.
- Conta e personagem próprios do teste, com senha gerada na hora. A senha não entra em relatório nem em arquivo versionado.
- Confira no banco o que deveria ter sido gravado; a tela sozinha não prova.
- Tire imagem da tela do jogo como evidência e **olhe a imagem** antes de aceitar.
- No fim: apague a conta, o personagem e os itens de teste, o arquivo de lembrança de login, e desligue o servidor que sobrou.

## Limite conhecido

Não há teste automático de ponta a ponta (cliente ↔ servidor ↔ banco) versionado no repositório: hoje o teste ao vivo é guiado por roteiro a cada etapa. É uma pendência registrada no `ROADMAP.md`.
