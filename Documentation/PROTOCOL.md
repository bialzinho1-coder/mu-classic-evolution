# Protocolo de Rede (Aprovado)

> ✅ Especificação aprovada (decisão #21 em [`DECISIONS.md`](DECISIONS.md)), substituindo [`PROTOCOL_DRAFT.md`](PROTOCOL_DRAFT.md) (mantido só como histórico). Protocolo próprio (decisão #3) — baseado na recomendação de segurança de [`../Research/ReverseEngineering/NETWORK_PROTOCOL_RESEARCH.md`](../Research/ReverseEngineering/NETWORK_PROTOCOL_RESEARCH.md), sem copiar o formato de pacote literal do OpenMU ou do Mu-Linux.

## Transporte

**TCP.**

## Handshake (troca de chaves)

1. **ClientHello:** cliente envia versão do protocolo + chave pública efêmera X25519.
2. **ServerHello:** servidor responde com sua chave pública efêmera X25519, assinada (Ed25519) com a chave de identidade estática do servidor.
3. **Verificação:** cliente verifica a assinatura usando a chave pública de identidade do servidor, fixada (pinned) no build do cliente — previne impersonação de servidor (proxy no meio do caminho).
4. **Derivação de chave:** segredo compartilhado via ECDH (X25519); HKDF deriva duas chaves de sessão simétricas (uma por direção).

## Cifra dos pacotes

- **AEAD: AES-256-GCM**, usando a classe nativa `System.Security.Cryptography.AesGcm` do .NET (decisão #22) — sem dependência externa no caminho de tráfego contínuo.
- Nonce de 96 bits (12 bytes, exigido pelo `AesGcm`), implícito: derivado do número de sequência do pacote (4 bytes) + um salt de sessão de 8 bytes gerado no handshake.
- Toda mensagem pós-handshake é cifrada e autenticada.

## Biblioteca criptográfica (decisão #22)

- **Handshake (X25519 + Ed25519):** `BouncyCastle.Cryptography` (NuGet) — .NET 10 não tem suporte nativo a essas curvas. Roda só 1x por conexão (handshake), então o custo de uma lib externa aqui é irrelevante.
- **Tráfego contínuo (AEAD):** `System.Security.Cryptography.AesGcm`, nativo do .NET — evita dependência externa no caminho crítico de performance (todo pacote do jogo).

## Formato do pacote

```
[2 bytes] Tamanho total do pacote
[2 bytes] Opcode (tipo da mensagem)
[4 bytes] Número de sequência (anti-replay / ordenação)
[N bytes] Payload cifrado + tag de autenticação (AEAD)
```

Pacotes com sequência repetida ou fora de ordem são descartados. Opcodes serão definidos incrementalmente conforme cada sistema for especificado.

## Versionamento

Campo de versão do protocolo no handshake — permite rejeitar clientes incompatíveis com mensagem de erro explícita.

## O que deliberadamente NÃO foi copiado

- Cabeçalhos C1/C2/C3/C4 do OpenMU/MU clássico.
- SimpleModulus, Xor32, PacketTwister (criptografia legada, publicamente quebrada).
- Qualquer estrutura binária exata do Mu-Linux.

## Pendências

- ⬜ Lista de opcodes (crescerá conforme cada sistema for especificado).
- ⬜ Reconexão/sessões longas.
- ⬜ Rate limiting / proteção contra flood de pacotes.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-27 | Documento criado com a especificação aprovada, substituindo `PROTOCOL_DRAFT.md`. |
