# Análise de fluxo de valor — <nome do fluxo>

> Modelo da skill `database-persistence`. Toda linha leva arquivo:linha. Janela não reproduzida fica "a confirmar com teste". Não escrever a correção aqui.

## 1. O fluxo
- O que move (item, Zen, Zen da conta, pilha): 
- Quem dispara e por qual mensagem: 
- Decisões aprovadas envolvidas (#): 

## 2. Escritores concorrentes das mesmas colunas
| Coluna (tabela.coluna) — o EF Core grava só a coluna que mudou | Outros fluxos que gravam nela | Arquivo:linha | Rodam em outra conexão ou no laço do mundo? |
|---|---|---|---|

## 3. Passo a passo
| # | Arquivo:linha | O que acontece | Leitura / decisão / efeito em memória / gravação | Sob lock? |
|---|---|---|---|---|

## 4. Janelas
| Id | Entre os passos | Como abrir (pedido repetido, duas conexões, fluxo paralelo, queda) | Efeito (duplica / some / transfere a mais / corrompe) | Precisa de P-01? |
|---|---|---|---|---|

## 5. Invariante
- Soma que deve se conservar: 

## 6. Testes que reproduziriam (não escritos)
| Janela | Montagem (banco de teste, contextos paralelos, barreira, repetições) | Falha esperada hoje |
|---|---|---|

## 7. Opções para o arquiteto (não aplicadas)
| Janela | Opção | Custo | Risco | Categoria |
|---|---|---|---|---|

## 8. O que se perde num reinício neste fluxo

## 9. O que não foi verificado
