using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Serviço de rede do servidor: aceita conexões TCP, executa o handshake do protocolo
/// (ClientHello/ServerHello, ver Documentation/PROTOCOL.md) e, após estabelecido o canal
/// seguro, apenas lê e decifra pacotes genericamente (sem agir sobre o conteúdo).
///
/// Esqueleto da Etapa 4 — nenhuma regra de gameplay é processada aqui. Os opcodes reais
/// (login, movimento, chat, etc.) serão adicionados conforme cada sistema for especificado.
/// </summary>
public sealed class GameTcpListener(
    ILogger<GameTcpListener> logger,
    IOptions<NetworkOptions> options,
    ILoginService loginService,
    ICharacterService characterService,
    IWorldService worldService,
    ICombatService combatService,
    IItemService itemService,
    IGuildService guildService,
    IEventService eventService,
    ISkillService skillService,
    IMonsterService monsterService,
    IShopService shopService,
    IVaultService vaultService,
    IChatService chatService,
    IPartyService partyService,
    ITradeService tradeService,
    IPersonalStoreService storeService,
    IGuildWorldService guildWorldService,
    ISocialService socialService,
    IBloodCastleService bloodCastle,
    IDevilSquareService devilSquare,
    IChaosCastleService chaosCastle,
    ICastleSiegeService castleSiege) : BackgroundService
{
    /// <summary>Decisão #134: quantas vezes uma mesma conexão pode pedir "Criar conta".</summary>
    private const int MaxRegisterAttemptsPerConnection = 5;

    // ClientHello: [2 bytes versão do protocolo][32 bytes chave pública efêmera X25519]
    private const int ClientHelloSize = 2 + SecureChannel.X25519PublicKeySize;

    // ServerHello: [32 bytes chave pública efêmera][64 bytes assinatura Ed25519][8 bytes salt de sessão]
    private const int ServerHelloSize = SecureChannel.X25519PublicKeySize + SecureChannel.Ed25519SignatureSize + SecureChannel.SessionSaltSize;

    // Decisão #134: no desenvolvimento a identidade fica guardada (o cliente local lê a chave pública do arquivo).
    private readonly ServerIdentity _identity = options.Value.PersistIdentity
        ? ServerIdentity.LoadOrCreate(ServerIdentity.DefaultKeyFile)
        : ServerIdentity.CreateEphemeralForDevelopment();

    public ServerIdentity Identity => _identity;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var listener = new TcpListener(IPAddress.Any, options.Value.Port);
        listener.Start();
        logger.LogInformation(
            "Servidor ouvindo conexões na porta {Port} (identidade: {PublicKey}).",
            options.Value.Port,
            Convert.ToHexString(_identity.PublicKey.GetEncoded()));

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(stoppingToken);
                _ = HandleClientAsync(client, stoppingToken);
            }
        }
        finally
        {
            listener.Stop();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        var endpoint = client.Client.RemoteEndPoint;
        logger.LogInformation("Conexão recebida de {Endpoint}.", endpoint);

        try
        {
            using (client)
            {
                await using var stream = client.GetStream();

                var clientHello = await ReadExactAsync(stream, ClientHelloSize, cancellationToken);
                var clientVersion = BinaryPrimitives.ReadUInt16LittleEndian(clientHello.AsSpan(0, 2));
                var clientEphemeralPublicKey = clientHello[2..];

                if (clientVersion != options.Value.ProtocolVersion)
                {
                    logger.LogWarning(
                        "Cliente {Endpoint} com versão de protocolo incompatível ({ClientVersion} != {ServerVersion}); conexão encerrada.",
                        endpoint, clientVersion, options.Value.ProtocolVersion);
                    return;
                }

                var channel = new SecureChannel();
                var (serverEphemeralPublicKey, signature, sessionSalt) =
                    channel.PerformServerHandshake(clientEphemeralPublicKey, _identity);

                var serverHello = new byte[ServerHelloSize];
                serverEphemeralPublicKey.CopyTo(serverHello, 0);
                signature.CopyTo(serverHello, SecureChannel.X25519PublicKeySize);
                sessionSalt.CopyTo(serverHello, SecureChannel.X25519PublicKeySize + SecureChannel.Ed25519SignatureSize);
                await stream.WriteAsync(serverHello, cancellationToken);

                logger.LogInformation("Canal seguro estabelecido com {Endpoint}.", endpoint);

                // Esqueleto: só lê e decifra pacotes genericamente, sem processar nenhum opcode
                // de gameplay ainda — isso será adicionado conforme cada sistema for especificado.
                await ReadFramedPacketsAsync(stream, channel, endpoint, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Encerramento normal do servidor.
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Conexão com {Endpoint} encerrada com erro.", endpoint);
        }
    }

    private async Task ReadFramedPacketsAsync(NetworkStream stream, SecureChannel channel, System.Net.EndPoint? endpoint, CancellationToken cancellationToken)
    {
        var session = new ConnectionSession();
        try
        {
            await ReadPacketsLoopAsync(stream, channel, endpoint, session, cancellationToken);
        }
        finally
        {
            // Fim da conexão (fechou, caiu, pacote inválido ou servidor desligando): o mesmo caminho do "sair do mundo".
            LeaveWorld(session, endpoint, "conexão encerrada");
        }
    }

    /// <summary>
    /// Selecionar personagem (Diretor, 2026-12-09): o ÚNICO jeito de largar o personagem da conexão — usado pelo
    /// pedido de sair do mundo (<see cref="GameOpcode.LeaveWorldRequest"/>) e pelo fim da conexão, pra sair pelo
    /// menu nunca valer mais (nem menos) que fechar o jogo. Hoje a desconexão não avisa o mundo de nada: a posição
    /// já está gravada a cada passo, e o resto (presença, visibilidade, invocação, evento, troca, loja, party)
    /// reage sozinho quando a presença vence em <c>MonsterWorld.PresenceTimeout</c> (6 s sem andar nem consultar).
    /// Mudar isso (tirar o personagem na hora, fechar troca/loja) mudaria a fuga por desconexão e é decisão do Diretor.
    /// </summary>
    private Guid? LeaveWorld(ConnectionSession session, System.Net.EndPoint? endpoint, string reason)
    {
        var released = session.ReleaseCharacter();
        if (released is { } characterId)
            logger.LogInformation("Personagem {CharacterId} saiu do mundo pela conexão {Endpoint} ({Reason}).", characterId, endpoint, reason);
        return released;
    }

    private async Task ReadPacketsLoopAsync(NetworkStream stream, SecureChannel channel, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            byte[] headerBytes;
            try
            {
                headerBytes = await ReadExactAsync(stream, PacketHeader.Size, cancellationToken);
            }
            catch (EndOfStreamException)
            {
                logger.LogInformation("Conexão com {Endpoint} fechada pelo cliente.", endpoint);
                return;
            }

            var header = PacketHeader.ReadFrom(headerBytes);
            var payloadSize = header.TotalLength - PacketHeader.Size;
            var encryptedPayload = await ReadExactAsync(stream, payloadSize, cancellationToken);
            var plaintext = channel.Decrypt(header.SequenceNumber, encryptedPayload);

            // Debug (não Information): desde a decisão #65 o cliente consulta os monstros ~5×/s.
            logger.LogDebug(
                "Pacote recebido de {Endpoint}: opcode={Opcode}, seq={Sequence}, {Bytes} bytes decifrados.",
                endpoint, header.Opcode, header.SequenceNumber, plaintext.Length);

            if (header.Opcode == (ushort)GameOpcode.LoginRequest)
            {
                await HandleLoginRequestAsync(stream, channel, plaintext, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.RegisterAccountRequest)
            {
                await HandleRegisterAccountRequestAsync(stream, channel, plaintext, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.CharacterCreateRequest)
            {
                await HandleCharacterCreateRequestAsync(stream, channel, plaintext, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.EnterWorldRequest)
            {
                await HandleEnterWorldRequestAsync(stream, channel, plaintext, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.LeaveWorldRequest)
            {
                await HandleLeaveWorldRequestAsync(stream, channel, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.GetCharacterStatsRequest)
            {
                await HandleCharacterStatsRequestAsync(stream, channel, session, GameOpcode.GetCharacterStatsResponse,
                    id => characterService.GetStatsAsync(id, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.AllocatePointsRequest)
            {
                var (attribute, amount) = AllocatePointsRequestMessage.Read(plaintext);
                await HandleCharacterStatsRequestAsync(stream, channel, session, GameOpcode.AllocatePointsResponse,
                    id => characterService.AllocatePointsAsync(id, attribute, amount, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.MoveRequest)
            {
                await HandleMoveRequestAsync(stream, channel, plaintext, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.AttackMonsterRequest)
            {
                await HandleAttackMonsterRequestAsync(stream, channel, plaintext, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.GetInventoryRequest)
            {
                await HandleGetInventoryRequestAsync(stream, channel, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.EquipItemRequest)
            {
                await HandleEquipItemRequestAsync(stream, channel, plaintext, endpoint, session, equip: true, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.UnequipItemRequest)
            {
                await HandleEquipItemRequestAsync(stream, channel, plaintext, endpoint, session, equip: false, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.MoveItemRequest)
            {
                var (itemId, target, x, y, slot) = MoveItemRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.MoveItemResponse,
                    id => itemService.MoveItemAsync(id, itemId, target, x, y, slot, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.DropItemRequest)
            {
                var itemId = ItemIdRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.DropItemResponse,
                    id => itemService.DropItemAsync(id, itemId, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.PickUpItemRequest)
            {
                var groundId = ItemIdRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.PickUpItemResponse,
                    id => itemService.PickUpItemAsync(id, groundId, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.GetShopRequest)
            {
                var npcId = ShopRequestMessage.ReadNpc(plaintext);
                var (success, message, items) = session.ActiveCharacterId is { } characterId
                    ? await shopService.GetShopAsync(characterId, npcId, cancellationToken)
                    : (false, "Nenhum personagem ativo.", new List<ShopItemInfo>());
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.GetShopResponse, session.SendSequence++,
                    ShopResponseMessage.Write(success, message, npcId, items), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.BuyItemRequest)
            {
                var (npcId, templateId, quantity) = ShopRequestMessage.ReadBuy(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.BuyItemResponse,
                    id => shopService.BuyAsync(id, npcId, templateId, quantity, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.SellItemRequest)
            {
                var (npcId, itemId) = ShopRequestMessage.ReadSell(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.SellItemResponse,
                    id => shopService.SellAsync(id, npcId, itemId, cancellationToken), cancellationToken);
            }
            else if (header.Opcode is >= (ushort)GameOpcode.OpenVaultRequest and <= (ushort)GameOpcode.VaultZenRequest && header.Opcode % 2 == 0)
            {
                var (npcId, itemId, x, y, zen) = VaultRequestMessage.Read(plaintext);
                var opcode = (GameOpcode)header.Opcode;
                var (success, message, inventory, vault) = session.ActiveCharacterId is not { } characterId
                    ? (false, "Nenhum personagem ativo.", InventorySnapshot.Empty, VaultSnapshot.Empty)
                    : opcode switch
                    {
                        GameOpcode.OpenVaultRequest => await vaultService.OpenAsync(characterId, npcId, cancellationToken),
                        GameOpcode.VaultDepositRequest => await vaultService.DepositAsync(characterId, npcId, itemId, x, y, cancellationToken),
                        GameOpcode.VaultWithdrawRequest => await vaultService.WithdrawAsync(characterId, npcId, itemId, x, y, cancellationToken),
                        GameOpcode.VaultMoveRequest => await vaultService.MoveAsync(characterId, npcId, itemId, x, y, cancellationToken),
                        _ => await vaultService.TransferZenAsync(characterId, npcId, zen, cancellationToken),
                    };
                await SendPacketAsync(stream, channel, (ushort)(header.Opcode + 1), session.SendSequence++,
                    VaultResponseMessage.Write(success, message, inventory, vault), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.VaultLockRequest) // decisão #110
            {
                var (npcId, action, pin, password) = VaultLockRequestMessage.Read(plaintext);
                var (success, message, inventory, vault) = session.ActiveCharacterId is not { } characterId
                    ? (false, "Nenhum personagem ativo.", InventorySnapshot.Empty, VaultSnapshot.Empty)
                    : await vaultService.LockAsync(characterId, npcId, action, pin, password, cancellationToken);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.VaultLockResponse, session.SendSequence++,
                    VaultResponseMessage.Write(success, message, inventory, vault), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.ApplyJewelRequest)
            {
                var (jewelId, targetId) = ApplyJewelRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.ApplyJewelResponse,
                    id => itemService.ApplyJewelAsync(id, jewelId, targetId, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.TravelRequest)
            {
                var (kind, targetMapId) = TravelMessage.ReadRequest(plaintext);
                var result = session.ActiveCharacterId is { } characterId
                    ? await worldService.TravelAsync(characterId, kind, targetMapId, cancellationToken)
                    : (false, "Nenhum personagem ativo.", 0, "", 0, 0);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.TravelResponse, session.SendSequence++,
                    TravelMessage.WriteResponse(result.Item1, result.Item2, result.Item3, result.Item4, result.Item5, result.Item6), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.PartyRequest)
            {
                var (action, name, otherId) = PartyRequestMessage.Read(plaintext);
                var (success, message) = session.ActiveCharacterId is { } characterId
                    ? await partyService.ActAsync(characterId, action, name, otherId, cancellationToken)
                    : (false, "Nenhum personagem ativo.");
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.PartyResponse, session.SendSequence++,
                    ItemActionResponseMessage.Write(success, message), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.ChatRequest)
            {
                var text = ChatRequestMessage.Read(plaintext);
                var (success, message) = session.ActiveCharacterId is { } characterId
                    ? await chatService.SendAsync(characterId, text, cancellationToken)
                    : (false, "Nenhum personagem ativo.");
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.ChatResponse, session.SendSequence++,
                    ItemActionResponseMessage.Write(success, message), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.TrainerRequest)
            {
                var (npcId, action) = TrainerRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.TrainerResponse,
                    id => itemService.TrainerAsync(id, npcId, action, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.CastleSiegeRequest) // decisão #103
            {
                var csRequest = plaintext.Length > 0 ? CastleSiegeRequestMessage.Read(plaintext) : default;
                var csResult = session.ActiveCharacterId is { } csPlayer && plaintext.Length > 0
                    ? await castleSiege.HandleAsync(csPlayer, csRequest.Action, csRequest.Value, cancellationToken)
                    : (false, "Nenhum personagem ativo.", default(CastleSiegeView));
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.CastleSiegeResponse, session.SendSequence++,
                    CastleSiegeResponseMessage.Write(csResult.Item1, csResult.Item2, csResult.Item3), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.ChaosCastleRequest) // decisão #102
            {
                var ccResult = session.ActiveCharacterId is { } ccPlayer && plaintext.Length > 0
                    ? await chaosCastle.HandleAsync(ccPlayer, plaintext[0], cancellationToken)
                    : (false, "Nenhum personagem ativo.", default(BloodCastleView));
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.ChaosCastleResponse, session.SendSequence++,
                    BloodCastleResponseMessage.Write(ccResult.Item1, ccResult.Item2, ccResult.Item3), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.DevilSquareRequest) // decisão #101
            {
                var dsResult = session.ActiveCharacterId is { } dsPlayer && plaintext.Length > 0
                    ? await devilSquare.HandleAsync(dsPlayer, plaintext[0], cancellationToken)
                    : (false, "Nenhum personagem ativo.", default(BloodCastleView));
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.DevilSquareResponse, session.SendSequence++,
                    BloodCastleResponseMessage.Write(dsResult.Item1, dsResult.Item2, dsResult.Item3), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.BloodCastleRequest) // decisão #100
            {
                var bcResult = session.ActiveCharacterId is { } bcPlayer && plaintext.Length > 0
                    ? await bloodCastle.HandleAsync(bcPlayer, plaintext[0], cancellationToken)
                    : (false, "Nenhum personagem ativo.", default(BloodCastleView));
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.BloodCastleResponse, session.SendSequence++,
                    BloodCastleResponseMessage.Write(bcResult.Item1, bcResult.Item2, bcResult.Item3), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.SocialRequest) // decisão #99
            {
                var (socialAction, socialText, socialText2, socialId) = SocialRequestMessage.Read(plaintext);
                var socialResult = session.ActiveCharacterId is { } person
                    ? await socialService.HandleAsync(person, socialAction, socialText, socialText2, socialId, cancellationToken)
                    : (false, "Nenhum personagem ativo.", SocialView.Empty);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.SocialResponse, session.SendSequence++,
                    SocialResponseMessage.Write(socialResult.Item1, socialResult.Item2, socialResult.Item3), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.GuildRequest) // decisão #97
            {
                var (guildAction, guildText, guildText2, guildId) = GuildRequestMessage.Read(plaintext);
                var guildResult = session.ActiveCharacterId is { } member
                    ? await guildWorldService.HandleAsync(member, guildAction, guildText, guildText2, guildId, cancellationToken)
                    : (false, "Nenhum personagem ativo.", GuildView.None);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.GuildResponse, session.SendSequence++,
                    GuildResponseMessage.Write(guildResult.Item1, guildResult.Item2, guildResult.Item3), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.StoreRequest) // decisão #96
            {
                var (storeAction, storeText, storeId, storePrice) = StoreRequestMessage.Read(plaintext);
                var storeResult = session.ActiveCharacterId is { } shopper
                    ? await storeService.HandleAsync(shopper, storeAction, storeText, storeId, storePrice, cancellationToken)
                    : (false, "Nenhum personagem ativo.", StoreView.Empty, InventorySnapshot.Empty);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.StoreResponse, session.SendSequence++,
                    StoreResponseMessage.Write(storeResult.Item1, storeResult.Item2, storeResult.Item3, storeResult.Item4), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.TradeRequest) // decisão #95
            {
                var (tradeAction, tradeName, tradeId, tradeAmount) = TradeRequestMessage.Read(plaintext);
                var tradeResult = session.ActiveCharacterId is { } trader
                    ? await tradeService.HandleAsync(trader, tradeAction, tradeName, tradeId, tradeAmount, cancellationToken)
                    : (false, "Nenhum personagem ativo.", TradeView.Closed, InventorySnapshot.Empty);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.TradeResponse, session.SendSequence++,
                    TradeResponseMessage.Write(tradeResult.Item1, tradeResult.Item2, tradeResult.Item3, tradeResult.Item4), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.RepairRequest)
            {
                var (repairNpc, repairItem) = RepairRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.RepairResponse,
                    id => itemService.RepairAsync(id, repairNpc, repairItem, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.QuestRequest)
            {
                var (questNpc, questAction) = QuestRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.QuestResponse,
                    id => itemService.QuestAsync(id, questNpc, questAction, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.RavenAttackRequest)
            {
                var ravenTarget = AttackMonsterRequestMessage.Read(plaintext);
                var ravenResult = session.ActiveCharacterId is { } ravenOwner
                    ? await combatService.RavenAttackAsync(ravenOwner, ravenTarget, cancellationToken)
                    : new AttackResult(false, "Nenhum personagem ativo.", 0, false, false, false, 0, 0, 0, 0, false, 0);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.RavenAttackResponse, session.SendSequence++,
                    AttackMonsterResponseMessage.Write(ravenResult), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.ChaosMixRequest)
            {
                var (npcId, itemIds) = ChaosMixRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.ChaosMixResponse,
                    id => itemService.ChaosMixAsync(id, npcId, itemIds, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.UseItemRequest)
            {
                var itemId = ItemIdRequestMessage.Read(plaintext);
                await HandleInventoryActionAsync(stream, channel, session, GameOpcode.UseItemResponse,
                    id => shopService.UseItemAsync(id, itemId, cancellationToken), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.GetMonstersRequest)
            {
                byte[] payload;
                if (session.ActiveCharacterId is { } characterId)
                {
                    var (snapshot, hp, maxHp) = await monsterService.PollAsync(characterId, cancellationToken);
                    payload = MonstersResponseMessage.Write(true, "OK", snapshot, hp, maxHp);
                }
                else
                {
                    payload = MonstersResponseMessage.Write(false, "Nenhum personagem ativo.", new MonstersSnapshot([], [], null), 0, 0);
                }
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.GetMonstersResponse, session.SendSequence++, payload, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.GetGroundItemsRequest)
            {
                var (success, message, items) = session.ActiveCharacterId is { } characterId
                    ? await itemService.GetGroundItemsAsync(characterId, cancellationToken)
                    : (false, "Nenhum personagem ativo.", Array.Empty<GroundItemInfo>());
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.GetGroundItemsResponse, session.SendSequence++,
                    GroundItemsResponseMessage.Write(success, message, items), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.CreateGuildRequest)
            {
                await HandleCreateGuildRequestAsync(stream, channel, plaintext, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.GetGuildInfoRequest)
            {
                await HandleGetGuildInfoRequestAsync(stream, channel, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.InviteToGuildRequest)
            {
                await HandleGuildNameActionAsync(stream, channel, plaintext, session, GameOpcode.InviteToGuildResponse, guildService.InviteToGuildAsync, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.KickFromGuildRequest)
            {
                await HandleGuildNameActionAsync(stream, channel, plaintext, session, GameOpcode.KickFromGuildResponse, guildService.KickFromGuildAsync, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.LeaveGuildRequest)
            {
                await HandleLeaveGuildRequestAsync(stream, channel, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.EnterEventRequest)
            {
                await HandleEnterEventRequestAsync(stream, channel, plaintext, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.ExitEventRequest)
            {
                await HandleExitEventRequestAsync(stream, channel, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.AttackPlayerRequest)
            {
                await HandleAttackPlayerRequestAsync(stream, channel, plaintext, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.UseSkillOnMonsterRequest)
            {
                await HandleUseSkillOnMonsterRequestAsync(stream, channel, plaintext, endpoint, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.UseSkillOnPlayerRequest)
            {
                await HandleUseSkillOnPlayerRequestAsync(stream, channel, plaintext, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.UseBuffSkillRequest)
            {
                await HandleUseBuffSkillRequestAsync(stream, channel, plaintext, session, cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.UseAllySkillRequest)
            {
                var (skillId, targetName) = UseAllySkillRequestMessage.Read(plaintext);
                var (success, message) = session.ActiveCharacterId is null
                    ? (false, "Nenhum personagem ativo.")
                    : await skillService.UseAllySkillAsync(session.ActiveCharacterId.Value, skillId, targetName, cancellationToken);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.UseAllySkillResponse, session.SendSequence++,
                    SimpleResponseMessage.Write(success, message), cancellationToken);
            }
            else if (header.Opcode == (ushort)GameOpcode.TeleportSkillRequest)
            {
                var (skillId, x, y) = TeleportSkillRequestMessage.Read(plaintext);
                var (success, message, toX, toY) = session.ActiveCharacterId is null
                    ? (false, "Nenhum personagem ativo.", 0, 0)
                    : await skillService.TeleportAsync(session.ActiveCharacterId.Value, skillId, x, y, cancellationToken);
                await SendPacketAsync(stream, channel, (ushort)GameOpcode.TeleportSkillResponse, session.SendSequence++,
                    MoveResponseMessage.Write(success, message, toX, toY), cancellationToken);
            }
        }
    }

    private async Task HandleSimpleActionAsync(
        NetworkStream stream, SecureChannel channel, ConnectionSession session, GameOpcode responseOpcode,
        Func<Guid, CancellationToken, Task<(bool Success, string Message)>> action, CancellationToken cancellationToken)
    {
        var (success, message) = session.ActiveCharacterId is null
            ? (false, "Nenhum personagem ativo.")
            : await action(session.ActiveCharacterId.Value, cancellationToken);

        var responsePayload = SimpleResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)responseOpcode, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleEnterEventRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, ConnectionSession session, CancellationToken cancellationToken)
    {
        var eventType = EnterEventRequestMessage.Read(plaintext);

        bool success;
        string message;
        var mapId = 0;

        if (session.ActiveCharacterId is null)
        {
            (success, message) = (false, "Nenhum personagem ativo.");
        }
        else
        {
            (success, message, mapId) = await eventService.EnterEventAsync(session.ActiveCharacterId.Value, eventType, cancellationToken);
        }

        var responsePayload = EnterEventResponseMessage.Write(success, message, mapId);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.EnterEventResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleExitEventRequestAsync(NetworkStream stream, SecureChannel channel, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (success, message) = session.ActiveCharacterId is null
            ? (false, "Nenhum personagem ativo.")
            : await eventService.ExitEventAsync(session.ActiveCharacterId.Value, cancellationToken);

        var responsePayload = SimpleResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.ExitEventResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleAttackPlayerRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, ConnectionSession session, CancellationToken cancellationToken)
    {
        var targetName = NameRequestMessage.Read(plaintext);

        bool success;
        string message;
        var damageDealt = 0;
        var targetEliminated = false;

        if (session.ActiveCharacterId is null)
        {
            (success, message) = (false, "Nenhum personagem ativo.");
        }
        else
        {
            (success, message, damageDealt, targetEliminated) = await eventService.AttackPlayerAsync(session.ActiveCharacterId.Value, targetName, cancellationToken);
        }

        var responsePayload = AttackPlayerResponseMessage.Write(success, message, damageDealt, targetEliminated);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.AttackPlayerResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleCreateGuildRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, ConnectionSession session, CancellationToken cancellationToken)
    {
        var guildName = NameRequestMessage.Read(plaintext);

        var (success, message) = session.ActiveCharacterId is null
            ? (false, "Nenhum personagem ativo.")
            : await guildService.CreateGuildAsync(session.ActiveCharacterId.Value, guildName, cancellationToken);

        var responsePayload = SimpleResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.CreateGuildResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleGetGuildInfoRequestAsync(NetworkStream stream, SecureChannel channel, ConnectionSession session, CancellationToken cancellationToken)
    {
        bool success;
        string message;
        bool inGuild = false;
        string guildName = "";
        string notice = "";
        IReadOnlyList<GuildMemberInfo> members = Array.Empty<GuildMemberInfo>();

        if (session.ActiveCharacterId is null)
        {
            (success, message) = (false, "Nenhum personagem ativo.");
        }
        else
        {
            (success, message, inGuild, guildName, notice, members) = await guildService.GetGuildInfoAsync(session.ActiveCharacterId.Value, cancellationToken);
        }

        var responsePayload = GetGuildInfoResponseMessage.Write(success, message, inGuild, guildName, notice, members);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.GetGuildInfoResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleGuildNameActionAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, ConnectionSession session, GameOpcode responseOpcode,
        Func<Guid, string, CancellationToken, Task<(bool Success, string Message)>> action, CancellationToken cancellationToken)
    {
        var targetName = NameRequestMessage.Read(plaintext);

        var (success, message) = session.ActiveCharacterId is null
            ? (false, "Nenhum personagem ativo.")
            : await action(session.ActiveCharacterId.Value, targetName, cancellationToken);

        var responsePayload = SimpleResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)responseOpcode, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleLeaveGuildRequestAsync(NetworkStream stream, SecureChannel channel, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (success, message) = session.ActiveCharacterId is null
            ? (false, "Nenhum personagem ativo.")
            : await guildService.LeaveGuildAsync(session.ActiveCharacterId.Value, cancellationToken);

        var responsePayload = SimpleResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.LeaveGuildResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private Task HandleGetInventoryRequestAsync(
        NetworkStream stream, SecureChannel channel, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken) =>
        HandleInventoryActionAsync(stream, channel, session, GameOpcode.GetInventoryResponse,
            id => itemService.GetInventoryAsync(id, cancellationToken), cancellationToken);

    /// <summary>Ações de inventário (decisão #63): todas respondem com o inventário inteiro atualizado.</summary>
    private async Task HandleInventoryActionAsync(
        NetworkStream stream, SecureChannel channel, ConnectionSession session, GameOpcode responseOpcode,
        Func<Guid, Task<(bool Success, string Message, InventorySnapshot Inventory)>> action, CancellationToken cancellationToken)
    {
        var (success, message, inventory) = session.ActiveCharacterId is { } characterId
            ? await action(characterId)
            : (false, "Nenhum personagem ativo — entre no mundo antes de mexer no inventário.", InventorySnapshot.Empty);

        await SendPacketAsync(stream, channel, (ushort)responseOpcode, session.SendSequence++,
            GetInventoryResponseMessage.Write(success, message, inventory), cancellationToken);
    }

    private async Task HandleEquipItemRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, bool equip, CancellationToken cancellationToken)
    {
        var itemId = ItemIdRequestMessage.Read(plaintext);

        bool success;
        string message;

        if (session.ActiveCharacterId is null)
        {
            (success, message) = (false, "Nenhum personagem ativo.");
        }
        else
        {
            (success, message) = equip
                ? await itemService.EquipItemAsync(session.ActiveCharacterId.Value, itemId, cancellationToken)
                : await itemService.UnequipItemAsync(session.ActiveCharacterId.Value, itemId, cancellationToken);
        }

        var responseOpcode = equip ? GameOpcode.EquipItemResponse : GameOpcode.UnequipItemResponse;
        var responsePayload = ItemActionResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)responseOpcode, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleAttackMonsterRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var spawnId = AttackMonsterRequestMessage.Read(plaintext);

        AttackResult result;
        if (session.ActiveCharacterId is null)
        {
            result = new AttackResult(false, "Nenhum personagem ativo — entre no mundo antes de atacar.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }
        else
        {
            result = await combatService.AttackMonsterAsync(session.ActiveCharacterId.Value, spawnId, cancellationToken);
        }

        logger.LogInformation(
            "Ataque de {Endpoint}: spawn={SpawnId}, sucesso={Success}, dano={Damage}, morto={Killed}.",
            endpoint, spawnId, result.Success, result.DamageDealt, result.MonsterKilled);

        var responsePayload = AttackMonsterResponseMessage.Write(result);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.AttackMonsterResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleUseSkillOnMonsterRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (skillId, spawnId, forcePvp) = UseSkillOnMonsterRequestMessage.Read(plaintext);

        AttackResult result;
        if (session.ActiveCharacterId is null)
        {
            result = new AttackResult(false, "Nenhum personagem ativo — entre no mundo antes de usar uma habilidade.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }
        else
        {
            result = await skillService.UseSkillOnMonsterAsync(session.ActiveCharacterId.Value, skillId, spawnId, cancellationToken, forcePvp);
        }

        logger.LogInformation(
            "Uso de habilidade de {Endpoint}: skill={SkillId}, spawn={SpawnId}, sucesso={Success}, dano={Damage}, morto={Killed}.",
            endpoint, skillId, spawnId, result.Success, result.DamageDealt, result.MonsterKilled);

        var responsePayload = AttackMonsterResponseMessage.Write(result);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.UseSkillOnMonsterResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleUseSkillOnPlayerRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (skillId, targetName) = UseSkillOnPlayerRequestMessage.Read(plaintext);

        bool success;
        string message;
        var damageDealt = 0;
        var targetEliminated = false;

        if (session.ActiveCharacterId is null)
        {
            (success, message) = (false, "Nenhum personagem ativo.");
        }
        else
        {
            (success, message, damageDealt, targetEliminated) = await skillService.UseSkillOnPlayerAsync(session.ActiveCharacterId.Value, skillId, targetName, cancellationToken);
        }

        var responsePayload = AttackPlayerResponseMessage.Write(success, message, damageDealt, targetEliminated);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.UseSkillOnPlayerResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleUseBuffSkillRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, ConnectionSession session, CancellationToken cancellationToken)
    {
        var skillId = UseBuffSkillRequestMessage.Read(plaintext);

        var (success, message) = session.ActiveCharacterId is null
            ? (false, "Nenhum personagem ativo.")
            : await skillService.UseBuffSkillAsync(session.ActiveCharacterId.Value, skillId, cancellationToken);

        var responsePayload = SimpleResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.UseBuffSkillResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleEnterWorldRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var characterName = EnterWorldRequestMessage.Read(plaintext);

        bool success;
        string message;
        int mapId = 0;
        string mapName = "";
        int positionX = 0, positionY = 0;

        if (session.EnterProblem() is { } problem)
        {
            // Sem login, ou já no mundo: trocar de personagem passa antes pelo "sair do mundo" (Diretor, 2026-12-09).
            (success, message) = (false, problem);
        }
        else
        {
            var result = await worldService.EnterWorldAsync(session.AccountId!.Value, characterName, cancellationToken);
            (success, message, mapId, mapName, positionX, positionY) = (result.Success, result.Message, result.MapId, result.MapName, result.PositionX, result.PositionY);
            if (success && result.CharacterId is { } enteredId)
            {
                session.Enter(enteredId);
            }
            else if (success)
            {
                (success, message) = (false, "Personagem não encontrado nesta conta.");
            }
        }

        logger.LogInformation(
            "Entrada no mundo de {Endpoint}: personagem={CharacterName}, sucesso={Success}.", endpoint, characterName, success);

        var responsePayload = EnterWorldResponseMessage.Write(success, message, mapId, mapName, positionX, positionY);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.EnterWorldResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    /// <summary>
    /// Selecionar personagem (Diretor, 2026-12-09): sai do mundo sem fechar a conexão e devolve a lista de
    /// personagens da conta da conexão, no formato do <see cref="LoginResponseMessage"/>. A contagem de 5 s é do
    /// cliente (cosmética, como no original); o servidor não cria bloqueio "em combate".
    /// </summary>
    private async Task HandleLeaveWorldRequestAsync(
        NetworkStream stream, SecureChannel channel, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var released = LeaveWorld(session, endpoint, "selecionar personagem");
        // Já fora do mundo (pedido repetido, ou o cliente se perdeu numa troca de mapa): recusa, mas com a lista da conta
        // pra o cliente ir pra seleção em vez de ficar preso (revisão de QA, 2026-12-09). Sem login, lista vazia.
        var characters = session.AccountId is { } accountId
            ? await loginService.ListCharactersAsync(accountId, cancellationToken)
            : Array.Empty<LoginCharacterInfo>();
        var (success, message) = released is not null ? (true, "Você saiu do mundo.") : (false, ConnectionSession.NotInWorld);

        await SendPacketAsync(stream, channel, (ushort)GameOpcode.LeaveWorldResponse, session.SendSequence++,
            LoginResponseMessage.Write(success, message, characters), cancellationToken);
    }

    private async Task HandleMoveRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (targetX, targetY) = MoveRequestMessage.Read(plaintext);

        bool success;
        string message;
        int actualX = 0, actualY = 0;

        if (session.ActiveCharacterId is null)
        {
            (success, message) = (false, "Nenhum personagem ativo — entre no mundo antes de se mover.");
        }
        else
        {
            (success, message, actualX, actualY) = await worldService.MoveAsync(session.ActiveCharacterId.Value, targetX, targetY, cancellationToken);
        }

        var responsePayload = MoveResponseMessage.Write(success, message, actualX, actualY);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.MoveResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private static async Task HandleCharacterStatsRequestAsync(
        NetworkStream stream, SecureChannel channel, ConnectionSession session, GameOpcode responseOpcode,
        Func<Guid, Task<(bool Success, string Message, CharacterStats? Stats)>> action, CancellationToken cancellationToken)
    {
        var (success, message, stats) = session.ActiveCharacterId is null
            ? (false, "Nenhum personagem ativo — entre no mundo primeiro.", (CharacterStats?)null)
            : await action(session.ActiveCharacterId.Value);

        var responsePayload = CharacterStatsResponseMessage.Write(success, message, stats);
        await SendPacketAsync(stream, channel, (ushort)responseOpcode, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleLoginRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (username, password) = LoginRequestMessage.Read(plaintext);
        // Revisão de QA (2026-12-09): com personagem no mundo, a conta da conexão não troca (o cliente sempre loga numa conexão nova).
        var (success, message, accountId, characters) = session.LoginProblem() is { } problem
            ? (false, problem, (Guid?)null, (IReadOnlyList<LoginCharacterInfo>)Array.Empty<LoginCharacterInfo>())
            : await loginService.AuthenticateAsync(username, password, cancellationToken);

        logger.LogInformation(
            "Tentativa de login de {Endpoint}: usuário={Username}, sucesso={Success}.", endpoint, username, success);

        if (success)
        {
            session.AccountId = accountId;
        }

        var responsePayload = LoginResponseMessage.Write(success, message, characters);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.LoginResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    /// <summary>Decisão #134: "Criar conta" da tela de entrada. Não autentica — o cliente manda o login em seguida.</summary>
    private async Task HandleRegisterAccountRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (username, password) = LoginRequestMessage.Read(plaintext);
        var (success, message) = ++session.RegisterAttempts > MaxRegisterAttemptsPerConnection
            ? (false, "Muitas tentativas de criar conta — feche o jogo e abra de novo.")
            : await loginService.RegisterAsync(username, password, cancellationToken);

        logger.LogInformation(
            "Criação de conta de {Endpoint}: usuário={Username}, sucesso={Success}.", endpoint, username, success);

        var responsePayload = RegisterAccountResponseMessage.Write(success, message);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.RegisterAccountResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private async Task HandleCharacterCreateRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, ConnectionSession session, CancellationToken cancellationToken)
    {
        var (name, classId) = CharacterCreateRequestMessage.Read(plaintext);

        bool success;
        string message;
        LoginCharacterInfo? character;

        if (session.AccountId is null)
        {
            (success, message, character) = (false, "Não autenticado — faça login antes de criar um personagem.", null);
        }
        else
        {
            (success, message, character) = await characterService.CreateCharacterAsync(session.AccountId.Value, name, classId, cancellationToken);
        }

        logger.LogInformation(
            "Criação de personagem de {Endpoint}: nome={Name}, sucesso={Success}.", endpoint, name, success);

        var responsePayload = CharacterCreateResponseMessage.Write(success, message, character);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.CharacterCreateResponse, session.SendSequence++, responsePayload, cancellationToken);
    }

    private static async Task SendPacketAsync(
        NetworkStream stream, SecureChannel channel, ushort opcode, uint sequenceNumber, byte[] plaintext, CancellationToken cancellationToken)
    {
        var encryptedPayload = channel.Encrypt(sequenceNumber, plaintext);
        var totalLength = (ushort)(PacketHeader.Size + encryptedPayload.Length);
        var packet = new byte[totalLength];
        new PacketHeader(totalLength, opcode, sequenceNumber).WriteTo(packet);
        encryptedPayload.CopyTo(packet, PacketHeader.Size);
        await stream.WriteAsync(packet, cancellationToken);
    }

    private static async Task<byte[]> ReadExactAsync(NetworkStream stream, int count, CancellationToken cancellationToken)
    {
        var buffer = new byte[count];
        var offset = 0;
        while (offset < count)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), cancellationToken);
            if (read == 0)
                throw new EndOfStreamException();
            offset += read;
        }
        return buffer;
    }
}
