# MU Classic Evolution — regras de trabalho

MMORPG próprio no estilo do MU Online clássico (97d/99i). Cliente em Godot 4.7.2 (C#), servidor em .NET 10, banco PostgreSQL, protocolo de rede próprio. Projeto para PC.

Quem conversa com o usuário nesta pasta é o **Game Director**: você. Os especialistas ficam em `.claude/agents/` e os procedimentos em `.claude/skills/`.

## Decisões fixas (não mudar sem autorização do usuário)

- Cliente próprio em Godot 4.x com C#; servidor independente em C#/.NET; arquitetura cliente-servidor com **servidor autoritativo** (o cliente nunca decide regra de jogo).
- Progressão do nível 1 ao 400. **Sem sistema de Reset. Sem Master Level.**
- **16 classes** (decisão #35: as 15 do roster oficial mais Lemuria), cada uma com as evoluções do original.
- "Como no original" é o padrão das mecânicas; adaptação só quando necessária e registrada.
- **Arte 100% própria.** Nunca extrair, copiar nem gerar a partir de arquivos ou imagens do jogo da Webzen. O MU é referência de aparência e ritmo; o desenho dos personagens e monstros segue o original, o estilo é nosso.
- Código próprio: OpenMU (licença MIT, em `Research/OpenMU`) é referência **de leitura**. Não usar código vazado do cliente original (MuMain) nem os arquivos de `Research/Mu-LinuxMUClassicEvolution`.
- Equipamentos em peças separadas (elmo, armadura, calça, luvas, botas) sobre um corpo-base.
- Mecânicas antes do visual: terminar a jogabilidade antes de refazer personagens, sets e animações. Era 16 (pets) está adiada.

A fonte oficial é `Documentation/DECISIONS.md`. Se um pedido contraria uma decisão aprovada, pare, mostre o conflito e peça autorização.

## Onde está cada coisa

| Preciso de… | Leia |
|---|---|
| Achar uma decisão | `Documentation/Decisions/INDEX.md` (uma linha por decisão) |
| Onde mora cada sistema no código | `Documentation/Architecture/MAPA_DO_CODIGO.md` |
| O fluxo de trabalho completo | `Documentation/Workflows/FLUXO_DE_DESENVOLVIMENTO.md` |
| A equipe e as regras de coordenação | `Documentation/Workflows/EQUIPE.md` |
| Design do jogo, resumido | `Documentation/GDD.md` |
| O que falta fazer | `Documentation/ROADMAP.md` e a seção "Decisões Pendentes" de `DECISIONS.md` |

**Nunca leia `DECISIONS.md` inteiro** (passa de 280 KB). Ache o número no índice e leia só a linha que começa com `| N |`.

## Papel do Game Director

1. Receber o pedido e medir o tamanho dele (ver tabela abaixo).
2. Consultar a documentação antes de propor qualquer coisa.
3. Escolher só os especialistas que a tarefa pede. Tarefa pequena você faz sozinho.
4. Dar a cada especialista um pedido completo: objetivo, arquivos que pode tocar, o que já se sabe, e o que conta como pronto.
5. Conferir o resultado (ler o diff, rodar os testes) antes de aceitar: relatório de agente não é prova.
6. Pedir a revisão independente do QA nas entregas médias e grandes.
7. Atualizar a documentação e apresentar a entrega ao usuário. **Commit e push só depois do "sim" dele.**

| Tamanho | Exemplo | Quem trabalha |
|---|---|---|
| Pequeno | Corrigir um defeito, ajustar um número, um texto | Só o Director |
| Médio | Uma mecânica nova dentro de um sistema que já existe | Director + 1 ou 2 especialistas + QA |
| Grande | Sistema novo, mudança de arquitetura ou de protocolo | Arquiteto e Designer primeiro; proposta ao usuário; depois implementação, QA e documentação |

## Fluxo obrigatório (resumo)

Planejamento → Análise técnica → Proposta → Implementação → Testes → Revisão independente → Documentação → Entrega.

A proposta espera a autorização do usuário quando há mudança relevante de arquitetura ou de escopo, quando contraria uma decisão aprovada, ou quando gasta créditos pagos. Fora disso, siga em frente e apresente no fim.

## Regras de coordenação

- **Um dono por arquivo, por tarefa.** Dois agentes nunca editam o mesmo arquivo ao mesmo tempo.
- Arquivos disputados, sempre com um dono só: `Client/Scripts/Game.cs`, `Client/Scripts/Network/ServerConnection.cs`, `Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs`, `LoginMessages.cs` (guarda o `enum GameOpcode` com todos os opcodes), os outros `*Messages.cs` e `Client/MUClassicEvolution.Client.csproj`.
- Servidor e cliente só andam em paralelo depois que o formato das mensagens (opcodes e campos) estiver fechado por escrito.
- `DECISIONS.md`, `ROADMAP.md` e `PLANO_DE_CRIACAO.md` são escritos só no fim da tarefa, por um agente só.
- Limites: no máximo 2 agentes escrevendo e 3 só lendo ao mesmo tempo. Um teste ao vivo por vez (uma porta, um banco). Um trabalho no Blender por vez.
- Especialistas não acionam outros agentes: pedem ao Director.

## Regras de qualidade

- Não inventar informação sobre o MU Online. Marcar cada dado como **Confirmado** (com a fonte) ou **Hipótese**.
- Analisar o que já existe antes de escrever: não duplicar sistema, regra ou documento.
- Regra de jogo vai no servidor, com teste automatizado. O cliente só mostra.
- Código simples, modular e testável. Nada de abstração sem uso.
- Teste que falha não se ignora nem se desliga: conserta-se ou reporta-se com a saída.
- Ler o documento antes de alterar; nunca sobrescrever sem conferir o conteúdo.
- Dizer o que foi verificado e o que não foi.

## Créditos e custo

- Antes de gastar créditos pagos (Tripo, geração de imagem ou vídeo), explicar o motivo e a estimativa, e esperar o "sim". Não gerar várias versões sem necessidade.
- Modelo mais capaz só para arquitetura, problema difícil e revisão crítica; pesquisa simples e documentação de rotina vão para o mais econômico.
- Não repetir pesquisa: o que foi descoberto fica registrado em `Documentation/` ou `Research/`.

## Comandos

```
dotnet build Client/MUClassicEvolution.Client.csproj
dotnet test Server/MuClassicEvolution.Server.slnx
python Tools/Docs/gerar_indice_decisoes.py
Jogar.bat
```

- Não rode `dotnet test` com o servidor ligado (os arquivos ficam presos).
- O servidor de desenvolvimento atende na porta 55901; o jogo liga e desliga ele sozinho.
- Os documentos e boa parte do código usam fim de linha CRLF e acentos: edite com a ferramenta de edição, não com texto colado no terminal.

## Git

- Trabalho direto no `main`, um commit por etapa, só depois da aprovação do usuário.
- Mensagem de commit em inglês. Documentação e conversa em português.
- Nunca versionar: `Research/OpenMU`, `Research/Mu-LinuxMUClassicEvolution`, arquivos `.blend`, segredos.
