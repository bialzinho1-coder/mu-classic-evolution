# Protocolo de Rede (Aprovado)

> ✅ Especificação aprovada (decisão #21 em [`DECISIONS.md`](DECISIONS.md)), substituindo [`PROTOCOL_DRAFT.md`](PROTOCOL_DRAFT.md) (mantido só como histórico). Protocolo próprio (decisão #3) — baseado na recomendação de segurança de [`../Research/ReverseEngineering/NETWORK_PROTOCOL_RESEARCH.md`](ReverseEngineering/NETWORK_PROTOCOL_RESEARCH.md), sem copiar o formato de pacote literal do OpenMU ou do Mu-Linux.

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

Os opcodes estão no enum de `Server/src/MuClassicEvolution.Server.Network/LoginMessages.cs`. Mudanças de significado sem opcode novo:

- **Zen no chão (decisão #191, 2026-12-09):** na lista do chão (`GetGroundItemsResponse`, 1131), a entrada com modelo **−1** (`ItemCatalog.ZenTemplateId`) é uma pilha de Zen: o nome vem pronto ("1.234 Zen") e a quantia vai no campo de quantidade. A lista leva só o mapa do personagem, até 450 unidades dele, no máximo 300 entradas, das mais perto para as mais longe. A pilha é pega pelo mesmo pedido do item (`PickUpItemRequest`, 1128), só com o id da pilha. Na resposta de ataque (`AttackResult.ZenGained`, `CombatMessages.cs`), o campo passou a significar **o Zen que caiu no chão** nesse abate, não o Zen somado ao personagem.

- **Selecionar personagem (decisão #192, 2026-12-09):** `LeaveWorldRequest` (1194, sem campos) tira o personagem da conexão sem fechá-la; `LeaveWorldResponse` (1195) tem o formato do `LoginResponse` (sucesso, mensagem, lista de personagens da conta da conexão). Sem personagem ativo, a resposta é recusa, mas ainda com a lista da conta (lista vazia só sem login). Depois disso a conexão volta a "autenticada, sem personagem" e `EnterWorldRequest` (1020) entra de novo; com personagem no mundo, o 1020 e o `LoginRequest` (1000) passaram a ser recusados. O servidor trata o 1194 e o fim da conexão pela mesma função (`GameTcpListener.LeaveWorld`): só solta o personagem da conexão, e o resto (presença, troca, loja, party) vence em 6 s, como numa desconexão. A contagem de 5 s é só do cliente; o servidor aceita a saída a qualquer momento, sem bloqueio de combate. Sem limite de taxa (P-10).

- **Duas armas na mão (decisão #194, 2026-12-09):** sem opcode novo. Uma arma vai para a mão esquerda pelo `MoveItemRequest` (1124) com o espaço de destino 8 (`EquipmentSlot.WeaponLeft`), que antes só aceitava escudo, flechas e o Corvo; o servidor confere classe (Dark Knight e Magic Gladiator), a lista de armas da esquerda, o par com a direita e o requisito (`DualWieldRules`, `InventoryRules`) e recusa com mensagem o resto.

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
| 2026-12-09 | Zen no chão (#191): modelo −1 na lista do chão (1131), coleta pelo 1128, `ZenGained` = Zen que caiu. |
| 2026-12-09 | Selecionar personagem (#192): 1194/1195 (sair do mundo sem fechar a conexão); 1020 e 1000 recusam quem já está no mundo. |
| 2026-12-09 | Duas armas (#194): o 1124 com o espaço 8 aceita arma para o Dark Knight e o Magic Gladiator. |
