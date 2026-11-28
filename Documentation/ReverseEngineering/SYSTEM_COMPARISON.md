# Comparação de Sistemas — OpenMU vs. Mu-Linux 97k

> Fase 2 da Engenharia Reversa. Baseado em [`OPENMU_AUDIT.md`](OPENMU_AUDIT.md) e [`MULINUX_AUDIT.md`](MULINUX_AUDIT.md). Nenhum código foi copiado; esta é uma análise comparativa textual.

## Visão geral de stack

| | OpenMU | Mu-Linux 97k |
|---|---|---|
| Linguagem | C#/.NET 10 | C++ (CMake) |
| Processos | 1 host unificado (ou distribuído via Dapr) | 4 processos nativos: ConnectServer, JoinServer, DataServer, GameServer |
| Transporte | Só TCP | TCP (cliente) + UDP interno (anúncio entre processos) |
| Banco de dados | PostgreSQL + Entity Framework Core | MySQL 8.4, acesso via API C nativa (sem ORM) |
| Criptografia | SimpleModulus + Xor32 + PacketTwister (legado, admitidamente quebrável — ver `OPENMU_AUDIT.md` seção B) | X25519 + Ed25519/EdDSA + BLAKE2b + XChaCha20-Poly1305 (moderna, via Monocypher — ver `MULINUX_AUDIT.md` seção B) |
| Era de referência | Season 6 Episode 3 | 0.97k (clássico — mais próximo do nosso 97d/99i) |
| Extensibilidade | Sistema de plugins com compilação Roslyn em runtime | Configuração via TOML + ferramentas CLI (`mu-data`, `mu-trace`) |
| Deploy | Docker, monólito ou Dapr/K8s | Docker, Pterodactyl eggs |

## Sistemas presentes nos dois

Personagem/classe/atributos, experiência/níveis, evoluções (reset), habilidades/skills, combate, itens/inventário/equipamento, drops, monstros/NPCs, mapas/movimentação, comércio NPC e entre jogadores, party, guildas, quests, eventos de mapa (ambos têm múltiplos, mas não os mesmos — ver abaixo), administração/GM.

## Sistemas exclusivos

**Só no OpenMU:** arquitetura de microsserviços via Dapr; Cash Shop; Lucky Coins; bot de auto-ataque ("MU Helper") e bots server-side; login vinculado a conta externa (Discord); Gens (facções/PK) e Guild War como sistemas separados; loja pessoal com moedas alternativas; vault (cofre de conta); painel admin em Blazor; eventos Castle Siege, Crywolf, Chaos Castle, Imperial Guardian.

**Só no Mu-Linux:** identidade de servidor com rotação de chave e proteção anti-MITM; `mu-trace` (inspeção de pacotes em produção) e `mu-data` (validação/import de dados); painel web em Node.js com registro de conta, rankings e CAPTCHA (Turnstile); serviço de editor de dados separado com snapshots/backups; eventos Blood Castle, Devil Square, Golden Archer/Bingo, Battle Soccer, Chaos Box, Invasões; suporte oficial a Pterodactyl.

## Diferenças de arquitetura

- **Granularidade de processos**: OpenMU roda tudo em 1 host (opcionalmente dividido via Dapr); Mu-Linux sempre roda 4 binários nativos separados, mesmo em um único container — é uma arquitetura de processos fixa, não configurável.
- **Persistência**: OpenMU usa um ORM pesado (EF Core) e carrega grafos de configuração inteiros via query dinâmica; Mu-Linux usa SQL nativo direto, com integridade resolvida na aplicação (sem FKs declaradas), estilo típico do MuEmu original.
- **Extensibilidade**: OpenMU é "plugin-first" (até skills são plugins individuais); Mu-Linux é "config-first" (TOML + ferramentas CLI de validação), com código C++ mais monolítico por processo.
- **Segurança de rede**: diferença mais marcante da comparação — o Mu-Linux tem uma camada de segurança de transporte genuinamente moderna (ECDH + assinatura + AEAD), enquanto o OpenMU mantém o esquema clássico do MU Online, que o próprio projeto documenta como publicamente quebrado há mais de uma década.

## Vantagens e desvantagens

| | Vantagens | Desvantagens |
|---|---|---|
| **OpenMU** | Stack igual à nossa (C#/.NET), arquitetura de plugins é uma ótima referência de extensibilidade, cobertura de gameplay muito ampla, Postgres bate com nossa proposta de banco | Criptografia de rede obsoleta; mira Season 6 (muito além da nossa referência 97d/99i); origem dos `.att` de terreno não confirmada |
| **Mu-Linux** | Era de referência (0.97k) muito mais alinhada com a nossa; segurança de rede moderna e bem documentada; anti-cheat com valores de configuração reais e ajustáveis; ferramental de operação maduro (Pterodactyl, mu-data) | Stack em C++ (não transferível diretamente para nosso C#/.NET); MySQL, não Postgres; **risco legal confirmado nos assets do cliente** (decisão #9 revisada); roadmap próprio ainda não cobre classes pós-0.97k (Dark Lord, Summoner etc. — não implementadas, logo não há o que estudar ali para boa parte do nosso roster de 15 classes) |

## O que serve de referência para o MU Classic Evolution

- **Arquitetura de rede/segurança**: adotar a *filosofia* do Mu-Linux (identidade de servidor, troca de chave efêmera, AEAD moderno) para o nosso protocolo próprio — nunca o formato de pacote literal de nenhum dos dois (ambos reproduzem o protocolo clássico `0xC1`-`0xC4` da Webzen, que não precisamos herdar).
- **Modularização de servidor**: a separação em processos do Mu-Linux (Connect/Join/Data/Game) e o sistema de plugins do OpenMU são duas referências arquiteturais válidas e complementares para decidir nossa própria divisão de serviços.
- **Checklist de sistemas de gameplay**: a lista combinada de sistemas (ver [`GAMEPLAY_SYSTEMS_RESEARCH.md`](GAMEPLAY_SYSTEMS_RESEARCH.md)) serve de checklist do que um servidor MU "completo" precisa ter — não como fonte de números/fórmulas/conteúdo.
- **Nunca**: assets, nomes de arquivo de dados originais, ou qualquer conteúdo copiado do Mu-Linux (decisão #9 revisada, risco confirmado).
