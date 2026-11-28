# Pesquisa de Rede e Protocolo — Referência para o Protocolo Próprio

> Consolidado a partir de [`OPENMU_AUDIT.md`](OPENMU_AUDIT.md) (seção B) e [`MULINUX_AUDIT.md`](MULINUX_AUDIT.md) (seção B). Decisão já aprovada do projeto: protocolo próprio, não reaproveitado ([`DECISIONS.md`](../DECISIONS.md) #3) — este documento informa escolhas de design, não fornece um protocolo para copiar.

## Estrutura de pacotes nos dois projetos

Ambos implementam o protocolo clássico do MU Online (não é uma invenção de nenhum dos dois — é o formato histórico da Webzen que ambos escolheram reproduzir para compatibilidade com clientes/ferramentas existentes):

- 1º byte = tipo (`0xC1`/`0xC2` sem criptografia forte, `0xC3`/`0xC4` criptografado), seguido de 1 ou 2 bytes de tamanho conforme o tipo.
- Mu-Linux nomeia isso de forma mais explícita em código (`PBMSG_HEAD`, `PSBMSG_HEAD`, `PWMSG_HEAD`, `PSWMSG_HEAD` em `ProtocolDefines.h`), com um subcabeçalho opcional para famílias de pacotes.
- **Para o MU Classic Evolution**: como não precisamos de compatibilidade com o protocolo original, **não há razão para herdar esse formato de cabeçalho** — é literalmente a convenção da Webzen. Podemos desenhar um cabeçalho próprio (ex.: tipo + tamanho + versão de protocolo), mantendo apenas a ideia geral (separar metadado de payload, suportar pacotes grandes e pequenos).

## Criptografia — a diferença mais relevante encontrada

| | OpenMU | Mu-Linux 97k |
|---|---|---|
| Troca de chave | Nenhuma — chaves estáticas (SimpleModulus/Xor32) | X25519 (ECDH) efêmero por sessão |
| Assinatura/identidade | Nenhuma | Ed25519/EdDSA, com rotação de chave sem quebrar clientes |
| Derivação de chave | N/A | BLAKE2b (KDF) |
| Cifra de tráfego | SimpleModulus + Xor32 + PacketTwister | XChaCha20-Poly1305 (AEAD) |
| Anti-replay | Contador de 1 byte no payload | Nonce por contador em cada sentido, dentro do AEAD |
| Avaliação | O próprio OpenMU documenta que é publicamente quebrável há mais de 10 anos (`src/Network/Readme.md`) | Esquema moderno, com biblioteca de criptografia auditável (Monocypher) e proteção documentada contra MITM (ainda que com limitação conhecida no modo "trust on first use" sem chave compilada) |

**Recomendação para o protocolo próprio:** usar o **modelo de segurança do Mu-Linux como referência conceitual** (troca de chave efêmera + assinatura de identidade do servidor + AEAD moderno), implementado com nossa própria biblioteca/formato — não reaproveitando código C++ nem o formato de mensagens `ServerHello`/`ClientHello` literal. O esquema do OpenMU não deve ser usado nem como inspiração de segurança (é conhecido como fraco), só como exemplo do que **não** fazer.

## Autenticação e sessões

- **OpenMU**: `LoginServer` central em memória controla qual conta está logada em qual game server, com reservas temporárias de 5 min para evitar race conditions (`LoginServer.cs`, ver `OPENMU_AUDIT.md`).
- **Mu-Linux**: autenticação é responsabilidade do `JoinServer` dedicado, com protocolo próprio (`JoinServerProtocol.cpp`) entre ele e o GameServer; senhas em bcrypt com migração automática de formatos antigos.
- **Para nosso projeto**: o padrão "serviço de autenticação dedicado + reserva temporária para evitar dupla sessão" (combinação dos dois) é uma referência arquitetural sólida — hashing bcrypt também é prática padrão recomendável independentemente da origem.

## Transporte

- Ambos usam TCP para o tráfego de jogo cliente-servidor. Mu-Linux usa UDP apenas internamente (processos do servidor anunciando presença entre si), nunca para o cliente.
- **Para nosso projeto**: TCP para o protocolo de jogo é a escolha consistente nos dois projetos de referência e não há motivo identificado nos audits para desviar disso.

## Comunicação entre serviços internos

- OpenMU: interfaces compartilhadas + opcionalmente Dapr pub/sub para deployment distribuído.
- Mu-Linux: protocolos de aplicação dedicados por par de serviços (`DSProtocol`, `JSProtocol`) + listas de IP confiável (`AllowableIpList`) restringindo quem pode falar com DataServer/JoinServer.
- **Para nosso projeto**: a ideia de restringir por IP quais serviços internos podem se conectar a serviços sensíveis (dados de conta/personagem) é uma boa prática arquitetural independente da linguagem/stack escolhida.

## Pendência que esta pesquisa não resolve

A especificação completa do nosso protocolo próprio (formato exato de pacotes, versionamento, biblioteca de criptografia a adotar em C#/.NET) continua **pendente** — ver `DECISIONS.md` e Etapa 3 do `ROADMAP.md`. Este documento dá direção de design, não a especificação final.
