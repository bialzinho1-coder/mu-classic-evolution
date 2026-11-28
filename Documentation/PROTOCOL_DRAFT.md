# Protocolo de Rede — Rascunho (APROVADO → ver PROTOCOL.md)

> ✅ **Status: APROVADO.** Promovido para [`PROTOCOL.md`](PROTOCOL.md) (decisão #21). Mantido aqui só como histórico.

## Objetivos

- Protocolo **próprio**, desenhado do zero (decisão #3) — não reaproveita o formato C1-C4 do OpenMU (cujas chaves são publicamente quebráveis há +10 anos, segundo o próprio projeto) nem o formato binário exato do Mu-Linux.
- Segurança moderna desde o início: toda comunicação pós-handshake é cifrada e autenticada — sem "modo texto claro" em nenhuma fase após o handshake.
- Resistente a impersonação de servidor (o problema que o changelog do Mu-Linux mostrou ter corrigido tardiamente com "ServerPublicKey").

## Transporte

**TCP.** Confirmado como único transporte (decisão a formalizar) — ambos os projetos auditados usam só TCP; não há necessidade identificada de UDP para este tipo de jogo (sem exigência de baixíssima latência tipo FPS).

## Handshake (troca de chaves)

1. **ClientHello:** cliente envia versão do protocolo + chave pública efêmera X25519.
2. **ServerHello:** servidor responde com sua chave pública efêmera X25519 **assinada** (Ed25519) usando a chave de identidade estática do servidor.
3. **Verificação:** o cliente verifica a assinatura usando a chave pública de identidade do servidor, que vem **fixada (pinned) no build do cliente** — inspirado diretamente no mecanismo "ServerPublicKey" do Mu-Linux, que evita que um proxy no meio do caminho se passe pelo servidor.
4. **Derivação de chave:** ambos calculam o segredo compartilhado via ECDH (X25519) e derivam duas chaves de sessão simétricas (uma para cada direção, cliente→servidor e servidor→cliente) usando HKDF.

## Cifra dos pacotes

- **AEAD** (cifra autenticada): XChaCha20-Poly1305 ou AES-256-GCM (a decidir conforme suporte nativo do .NET — ver pendências).
- **Nonce implícito:** derivado do número de sequência do pacote, não enviado por extenso em cada pacote (economiza bytes).
- Toda mensagem pós-handshake é cifrada E autenticada — nunca só uma das duas.

## Formato do pacote

```
[2 bytes] Tamanho total do pacote
[2 bytes] Opcode (tipo da mensagem)
[4 bytes] Número de sequência (anti-replay / ordenação)
[N bytes] Payload cifrado + tag de autenticação (AEAD)
```

- Pacotes com número de sequência repetido ou fora de ordem são descartados (proteção contra replay).
- Opcodes serão definidos incrementalmente, conforme cada sistema (login, movimento, chat, combate, etc.) for especificado — não há uma lista fechada ainda.

## Versionamento

- Campo de versão do protocolo no handshake inicial — permite ao servidor rejeitar clientes desatualizados/incompatíveis de forma explícita (mensagem de erro clara, não desconexão silenciosa).

## O que deliberadamente NÃO estamos copiando

- Formato de cabeçalho C1/C2/C3/C4 do OpenMU/MU clássico.
- SimpleModulus, Xor32, PacketTwister (criptografia legada, publicamente quebrada).
- Qualquer estrutura binária exata do Mu-Linux (seu código de rede, mesmo que a filosofia de segurança sirva de inspiração, não foi copiado).

## Pendências

- ⬜ Escolher a biblioteca/API criptográfica em C#/.NET (ex.: `System.Security.Cryptography` nativo vs. bindings de libsodium) — requer pesquisa de suporte a X25519/Ed25519/XChaCha20-Poly1305 no .NET 10.
- ⬜ Lista de opcodes — será construída conforme cada sistema de gameplay for especificado.
- ⬜ Reconexão/sessões longas (o que acontece se o cliente cair e reconectar) — não definido ainda.
- ⬜ Rate limiting / proteção contra flood de pacotes (Mu-Linux tem validação de "taxa de pacotes" — avaliar algo equivalente).
