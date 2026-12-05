# Fluxo de desenvolvimento

> Aprovado na decisão #135; quem decide o quê em cada fase segue a governança da decisão #136 ([`GOVERNANCA.md`](GOVERNANCA.md)). Vale para toda tarefa do projeto. O resumo fica no [`CLAUDE.md`](../../CLAUDE.md); a equipe e as regras de coordenação, em [`EQUIPE.md`](EQUIPE.md).
>
> Este fluxo absorve o "Como cada etapa funciona" do [`PLANO_DE_CRIACAO.md`](../PLANO_DE_CRIACAO.md) (desenho → servidor com testes → cliente → teste de verdade → registro e commit depois da aprovação), que continua valendo dentro das fases 3 a 8.

## Tamanho da tarefa

O fluxo inteiro só se aplica às tarefas médias e grandes. Medir o tamanho é o primeiro passo.

| Tamanho | Exemplo | Fases | Quem trabalha |
|---|---|---|---|
| Pequeno | Corrigir um defeito, ajustar um número ou um texto | 1, 4, 5, 7, 8 | Só o Game Director |
| Médio | Mecânica nova dentro de um sistema que já existe | Todas; a 3 é curta | Director + 1 ou 2 especialistas + QA |
| Grande | Sistema novo, mudança de arquitetura, de protocolo ou de banco | Todas, com autorização na 3 | Arquiteto e Designer primeiro; depois implementação, QA e documentação |

## Os dez passos da central de comando

Quando o pedido entra por `/mu` (decisão #137), o Game Director trabalha em dez passos. Eles são as mesmas 8 fases, vistas do lado de quem coordena:

| Passo do Director | Fase |
|---|---|
| 1. Receber a solicitação · 2. Consultar o contexto | 1. Planejamento |
| 3. Identificar especialistas · 4. Delegar | 2. Análise técnica (e 4, na implementação) |
| 5. Consolidar · 6. Aprovar | 3. Proposta |
| 7. Implementar | 4. Implementação |
| 8. Validar | 5. Testes e 6. Revisão independente |
| 9. Documentar | 7. Documentação |
| 10. Entregar | 8. Entrega |

## As 8 fases

### 1. Planejamento

Entender o pedido, consultar a documentação e definir o escopo.

- Escrever em uma frase o que o jogador passa a poder fazer.
- Consultar o painel ([`PROJECT_STATUS.md`](../PROJECT_STATUS.md)), o índice de decisões, o mapa do código, o roadmap e as pendências. No começo da sessão, o painel é conferido contra o repositório (skill `mu-retomar`, decisão #138).
- Verificar se o pedido entra em conflito com alguma decisão aprovada, ou se alguma precisa ser revista.
- Saída: escopo, tamanho da tarefa, o que já existe e os conflitos encontrados.

### 2. Análise técnica

Consultar só os especialistas necessários e levantar dependências.

- `mu-game-designer`: como é no original e quais números.
- `software-architect`: onde mora, contrato de rede, impacto no banco.
- As duas consultas são independentes e podem rodar juntas.
- Saída: regra de jogo e desenho técnico.

### 3. Proposta

Apresentar a solução, os arquivos envolvidos, os riscos e os critérios de aceitação.

Cada escolha da proposta é classificada pelas categorias de [`GOVERNANCA.md`](GOVERNANCA.md):

- **Categoria A (estratégica):** a proposta para e espera a aprovação explícita do Diretor. A decisão é apresentada em sete pontos, uma por vez, e registrada como `DEC` com o estado AGUARDANDO APROVAÇÃO.
- **Categoria B (técnica):** o Game Director decide, sem contrariar decisão aprovada, e segue.
- **Categoria C (operacional):** segue sem perguntar.

Gasto de créditos pagos espera o "sim" do Diretor em qualquer categoria. Se a proposta só tem escolhas B e C, o Director segue para a implementação e apresenta tudo no fim.

### 4. Implementação

- Ordem: regra no servidor com teste → dados → serviço → mensagens → rede do cliente → tela do cliente → visual.
- Um dono por arquivo. Servidor e cliente só em paralelo com o contrato de mensagens fechado por escrito.
- Cada agente recebe: objetivo, arquivos que pode tocar, o que já se sabe e o que conta como pronto.

### 5. Testes

- Suíte automatizada inteira (`dotnet test Server/MuClassicEvolution.Server.slnx`), com os números.
- Teste ao vivo, com o jogo e o servidor reais, imagem da tela e conferência no banco.
- Falha não se ignora: conserta-se a causa ou reporta-se com a saída.

### 6. Revisão independente

- O `qa-security-engineer` revisa o diff sem ter participado da implementação.
- Ele não corrige: devolve os achados ao Director, que decide quem corrige.
- Achado que bloqueia volta para a fase 4.
- Tarefa pequena dispensa esta fase; mexeu em rede, login, itens, troca, loja ou banco, ela é obrigatória.

### 7. Documentação

- Linha nova em `DECISIONS.md`, `ROADMAP.md` e, em etapa de jogo, `PLANO_DE_CRIACAO.md`.
- Índice de decisões regerado; pendências resolvidas saem da lista; mapa do código atualizado se surgiu sistema novo.
- Painel atualizado: o sistema que mudou, os problemas abertos ou corrigidos e a etapa do roadmap. A continuidade é escrita no encerramento da sessão (skill `mu-encerrar`).
- Um agente só escreve esses arquivos, no fim.

### 8. Entrega

O Director apresenta ao Diretor do Projeto o **relatório de gestão** (modelo em [`GOVERNANCA.md`](GOVERNANCA.md), seção 7):

- **concluído**: o que foi feito, o que mudou para o jogador e os testes realizados, com números e imagens;
- **em desenvolvimento** e **pendente**: o que não foi feito ou não foi verificado;
- **problemas encontrados**;
- **decisões necessárias**: as de categoria A, apresentadas uma por vez;
- **riscos**;
- **próxima etapa recomendada**.

Tarefa pequena dispensa o relatório completo: basta dizer o que mudou e o que ficou de fora.

Toda entrega feita pela central de comando lista também: arquivos criados ou modificados, testes executados e o resultado deles, e a documentação atualizada (formato na skill `mu`).

**Commit e push só depois do "sim" do usuário.** Um commit por etapa, direto no `main`, com mensagem em inglês.

## O que conta como pronto

- Compila, a suíte inteira passa e o teste ao vivo foi feito.
- A regra está no servidor e tem teste automatizado.
- A revisão independente não deixou achado que bloqueia.
- A documentação registra a entrega e o que ficou de fora.
- Os dados de teste foram apagados e nenhum processo sobrou ligado.
