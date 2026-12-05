---
name: implementar-funcionalidade
description: Implementa uma funcionalidade já planejada no MU Classic Evolution, na ordem do projeto - regra e teste no servidor, mensagens, cliente, teste ao vivo. Use depois que a proposta estiver definida (e autorizada, quando for o caso).
argument-hint: "[funcionalidade]"
---

# Implementar uma funcionalidade

Fases 4 e 5 do fluxo. Pressupõe a proposta da skill `planejar-funcionalidade`.

## Ordem

1. **Regra no servidor.** Lógica pura em `Server/src/MuClassicEvolution.Server.Persistence/<Tema>Rules.cs`, com teste em `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/`.
2. **Dados.** Se muda entidade, crie a migração do Entity Framework. Nunca edite migração já aplicada.
3. **Serviço.** Orquestração em `Server/src/MuClassicEvolution.Server.Host/<Tema>Service.cs`. Valide tudo que vem do cliente.
4. **Mensagens.** Opcode novo no `enum GameOpcode` (todos ficam juntos em `Server.Network/LoginMessages.cs`); leitura e escrita em `Server.Network/<Tema>Messages.cs`; despacho em `GameTcpListener.cs`; teste de ida e volta em `Server.Network.Tests`.
5. **Cliente, rede.** Método em `Client/Scripts/Network/ServerConnection.cs`. Arquivo de regra ou mensagem que o cliente precisa enxergar entra por vínculo no `Client/MUClassicEvolution.Client.csproj`.
6. **Cliente, tela.** Janela em `Client/Scripts/Ui/`, lógica de cena em um `Client/Scripts/Game.<Tema>.cs`. O cliente mostra; não decide.
7. **Teste ao vivo.** Jogo e servidor reais, com imagem e conferência no banco.

## Regras

- Antes de escrever, leia o sistema vizinho mais parecido e siga o padrão dele.
- Um dono por arquivo. Os disputados (`Game.cs`, `ServerConnection.cs`, `GameTcpListener.cs`, `LoginMessages.cs`, os outros `*Messages.cs`, o `.csproj` do cliente) nunca ficam com dois agentes.
- Servidor e cliente só em paralelo depois que opcodes e campos estiverem escritos.
- Novo opcode: confira no `enum GameOpcode` que o número está livre e siga a numeração do bloco do sistema.
- Novo script do cliente: rode a importação do Godot para gerar o `.uid` e inclua-o no commit.
- Texto para o jogador em português. Comentário de código cita a decisão quando explica um porquê.

## Verificar

```
dotnet build Client/MUClassicEvolution.Client.csproj
dotnet test Server/MuClassicEvolution.Server.slnx
```

- Não rode os testes com o servidor ligado.
- Falhou: conserte a causa. Não desligue o teste.
- No teste ao vivo, confira também as recusas (valor inválido, sem permissão, fora de alcance).
- Apague do banco as contas e personagens criados para o teste.

## Saída

Diff pronto, testes passando com os números, imagens do teste ao vivo e a lista do que não foi feito. Depois: revisão do `qa-security-engineer` (tarefa média ou grande) e a skill `atualizar-documentacao`.
