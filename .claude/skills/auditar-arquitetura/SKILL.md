---
name: auditar-arquitetura
description: Audita a arquitetura do MU Classic Evolution ou de um sistema dele - camadas, dependências, regra de jogo fora do servidor, duplicação, arquivos grandes demais e divergência entre documentos e código. Use antes de um sistema grande, quando algo parecer fora do lugar, ou periodicamente.
argument-hint: "[sistema ou vazio para o projeto todo]"
---

# Auditar a arquitetura

Só leitura. O resultado é um relatório; nenhuma mudança é feita por esta skill.

## Roteiro

1. **Mapa.** Leia `Documentation/Architecture/MAPA_DO_CODIGO.md` e confira se ainda bate com as pastas e os `.csproj`.
2. **Dependências.** `Host` depende de `Network` e `Persistence`; `Network` não deve conhecer serviços concretos (só as interfaces `I*Service`); o cliente só enxerga o servidor pelos arquivos vinculados no `.csproj` dele.
3. **Autoridade.** Procure no cliente decisão de regra (dano, drop, preço, chance, requisito) que não seja só exibição de um valor calculado pelas mesmas regras compartilhadas.
4. **Validação.** Para cada mensagem recebida em `GameTcpListener.cs`, o serviço confere dono, distância, estado e limites?
5. **Duplicação.** A mesma fórmula ou tabela em dois lugares.
6. **Tamanho.** Arquivos acima de ~800 linhas e métodos longos: são candidatos a divisão só se a divisão resolver um problema real.
7. **Banco.** Migrações em ordem, índices nas buscas frequentes, nada de dado de sessão persistido sem necessidade.
8. **Código parado.** Código sem uso ou de etapa pausada (ex.: `Server.Network/Original`, Etapa 10).
9. **Documentos.** Cada divergência entre documento e código vira um item.

## Relatório

```
ESCOPO: (o que foi lido)
ESTÁ BEM: (o que não precisa mexer)
ACHADOS: (gravidade — arquivo:linha — problema — efeito prático)
DIVERGÊNCIAS DOCUMENTO × CÓDIGO:
RECOMENDAÇÕES: (em ordem de valor, com o custo aproximado de cada uma)
NÃO VERIFICADO:
```

- Cada achado cita arquivo e linha.
- Recomendação sem problema concreto não entra.
- Mudança de arquitetura é sempre proposta ao usuário, nunca aplicada direto.
- Auditoria completa vai para `Documentation/Reports/AAAA-MM-DD_auditoria_<tema>.md`.
