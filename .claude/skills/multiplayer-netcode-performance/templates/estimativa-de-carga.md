# Estimativa (ou medição) de carga — <evento ou cenário>

> Modelo da skill `multiplayer-netcode-performance`. Toda linha com número leva arquivo:linha do código ou a fonte da medida. O que não foi medido fica como símbolo.

## 1. Cenário
- Evento / mapa: 
- N (no mesmo mapa e se vendo): · P (no servidor): · M (monstros/estruturas visíveis): 
- Taxas por jogador (código ou suposição declarada): r_c = · r_m = · r_a = · r_A = · K = 
- RTT dos participantes (medido ou suposto): 

## 2. Estimativa pelas fórmulas (`references/fundamentos.md` §3)

| Custo | Fórmula | Valor | Ordem (N ou N²) | Arquivo:linha |
|---|---|---|---|---|
| Teto de pedidos do cliente | 1/(RTT + t_s) | | | |
| Pedidos/s no servidor | | | | |
| Comparações de visibilidade/s | | | | |
| Bytes por resposta / teto 65.535 | | | | |
| Banda por cliente e total | | | | |
| Operações de banco/s | | | | |
| Golpes de área/s | | | | |

## 3. Gargalos prováveis (ordem de suspeita)
| # | Gargalo | Sinal que confirma | Medida necessária |
|---|---|---|---|

## 4. Medição (se houve)
- Ambiente (nunca o servidor do Diretor), versão, degraus de N:
- Tick p50/p95/p99/máx por N:
- Tempo por opcode p95:
- Latência de banco p99 e espera por conexão:
- `dotnet.gc.pause.time` por minuto:
- Mensagens e bytes por segundo por tipo:
- N em que passou do orçamento:

## 5. Alternativas preparadas (não aplicadas)
| Opção | Ataca | Custo | Risco | Categoria (B/A) |
|---|---|---|---|---|

## 6. O que não foi verificado
