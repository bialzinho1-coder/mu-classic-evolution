---
name: revisar-seguranca
description: Revisão de segurança do servidor e do protocolo do MU Classic Evolution - trapaça pelo cliente, autenticação, validação de mensagens, limites, dados sensíveis e duplicação de itens. Use ao mexer em rede, login, itens, troca, loja ou banco, e antes de expor o servidor para fora da máquina.
argument-hint: "[sistema ou vazio para o diff atual]"
---

# Revisar a segurança

Escopo: só o código, o servidor e os binários do próprio projeto.

## O princípio

O cliente é hostil. Tudo que chega pela rede pode ter sido escrito à mão por um trapaceiro. Para cada mensagem, a pergunta é: **o que acontece se eu mandar isto fora de hora, com outro dono, com um número absurdo, ou mil vezes?**

## Roteiro

1. **Autoridade.** O servidor recalcula dano, preço, chance e resultado, ou aceita o que o cliente mandou?
2. **Dono.** Toda ação confere que o personagem, o item ou a guilda pertencem a quem está pedindo?
3. **Estado.** A ação é aceita só no estado certo (vivo, no mapa certo, perto do alvo, fora de troca, janela aberta)?
4. **Limites numéricos.** Quantidade negativa, zero, estouro de inteiro, índice fora da grade, texto acima do tamanho.
5. **Duplicação de item e de Zen.** Troca, loja pessoal, baú, máquina do Caos e chão: a operação é atômica? Dá para repetir a mensagem e ganhar duas vezes? E desconectar no meio?
6. **Repetição e ritmo.** Há limite de tentativas e de frequência (login, registro, ataque, chat)? Hoje não há limite geral de taxa nem reconexão de sessão: é pendência registrada.
7. **Autenticação.** Senha com hash e sal (PBKDF2), mensagens de erro que não revelam se o usuário existe, sessão presa à conexão.
8. **Canal.** Handshake e cifra em `SecureChannel`; a chave pública do servidor é fixada no cliente. Chave fixa de produção ainda é pendência.
9. **Dados sensíveis.** Senha, chave ou token em registro, em mensagem de erro ou no repositório. Arquivos `*.local.json` e `.env` fora do git.
10. **Banco.** Consultas parametrizadas pelo Entity Framework; nada de SQL montado com texto do cliente.
11. **Movimento.** A validação é por distância por pedido, sem checar o tempo decorrido: é pendência registrada, cuidado ao depender dela.

## Relatar

```
[Crítico | Alto | Médio | Baixo] arquivo:linha — o que o atacante manda → o que ele ganha → correção sugerida
```

- Só relate o que tem um caminho de ataque concreto.
- Separe **comprovado** (reproduzido em teste) de **suspeita**.
- Pendência já registrada em `DECISIONS.md` entra em uma lista à parte, não como achado novo.
- Quem revisa não corrige: devolve ao Director. Brecha comprovada vira teste automatizado junto com a correção.
