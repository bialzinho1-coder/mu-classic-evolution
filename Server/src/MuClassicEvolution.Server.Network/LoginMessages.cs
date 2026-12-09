namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Primeiros opcodes do protocolo (ver pendência "lista de opcodes" em Documentation/PROTOCOL.md).
/// Novos opcodes serão adicionados conforme cada sistema for implementado.
/// </summary>
public enum GameOpcode : ushort
{
    LoginRequest = 1000,
    LoginResponse = 1001,
    CharacterCreateRequest = 1010,
    CharacterCreateResponse = 1011,
    EnterWorldRequest = 1020,
    EnterWorldResponse = 1021,
    MoveRequest = 1030,
    MoveResponse = 1031,
    AttackMonsterRequest = 1040,
    AttackMonsterResponse = 1041,
    GetInventoryRequest = 1050,
    GetInventoryResponse = 1051,
    EquipItemRequest = 1060,
    EquipItemResponse = 1061,
    UnequipItemRequest = 1062,
    UnequipItemResponse = 1063,
    CreateGuildRequest = 1070,
    CreateGuildResponse = 1071,
    GetGuildInfoRequest = 1072,
    GetGuildInfoResponse = 1073,
    InviteToGuildRequest = 1074,
    InviteToGuildResponse = 1075,
    KickFromGuildRequest = 1076,
    KickFromGuildResponse = 1077,
    LeaveGuildRequest = 1078,
    LeaveGuildResponse = 1079,
    EnterEventRequest = 1080,
    EnterEventResponse = 1081,
    ExitEventRequest = 1082,
    ExitEventResponse = 1083,
    AttackPlayerRequest = 1090,
    AttackPlayerResponse = 1091,
    // 1100–1113: cerco antigo e aliança sem consentimento (decisões #33) — substituídos pela #103 (opcode 1188 e a janela da guilda).
    RegisterForSiegeRequest = 1100,
    RegisterForSiegeResponse = 1101,
    EnterSiegeRequest = 1102,
    EnterSiegeResponse = 1103,
    AttackInSiegeRequest = 1104,
    AttackInSiegeResponse = 1105,
    ClaimCastleRequest = 1106,
    ClaimCastleResponse = 1107,
    GetCastleInfoRequest = 1108,
    GetCastleInfoResponse = 1109,
    JoinAllianceRequest = 1110,
    JoinAllianceResponse = 1111,
    LeaveAllianceRequest = 1112,
    LeaveAllianceResponse = 1113,

    /// <summary>Etapa 4e (decisão #45) — só habilidades de dano single-target (Básico/Avançado/Assinatura) contra monstro.</summary>
    UseSkillOnMonsterRequest = 1114,
    UseSkillOnMonsterResponse = 1115,

    /// <summary>Etapa 4f (decisão #46) — idem, contra jogador (Chaos Castle ou Castle Siege).</summary>
    UseSkillOnPlayerRequest = 1116,
    UseSkillOnPlayerResponse = 1117,

    /// <summary>Decisão #47 — habilidade de tipo Buff (sem alvo: afeta o próprio e, quando de grupo, aliados).</summary>
    UseBuffSkillRequest = 1118,
    UseBuffSkillResponse = 1119,

    /// <summary>Decisão #59 — consulta nível, XP, atributos e pontos livres do personagem ativo.</summary>
    GetCharacterStatsRequest = 1120,
    GetCharacterStatsResponse = 1121,

    /// <summary>Decisão #59 — distribui pontos livres num atributo (resposta traz os atributos atualizados).</summary>
    AllocatePointsRequest = 1122,
    AllocatePointsResponse = 1123,

    /// <summary>Decisão #63 — move item na mochila 8×8 ou pra/de um espaço de equipamento (resposta traz o inventário inteiro).</summary>
    MoveItemRequest = 1124,
    MoveItemResponse = 1125,

    /// <summary>Decisão #63 — larga um item da mochila no chão, na posição do personagem.</summary>
    DropItemRequest = 1126,
    DropItemResponse = 1127,

    /// <summary>Decisão #63 — pega um item do chão (precisa estar perto e sem reserva de outro jogador).</summary>
    PickUpItemRequest = 1128,
    PickUpItemResponse = 1129,

    /// <summary>Decisão #63 — lista os itens no chão do mapa atual.</summary>
    GetGroundItemsRequest = 1130,
    GetGroundItemsResponse = 1131,

    /// <summary>Decisão #65 — monstros do mapa (posição, HP, se estão te mirando) + golpes que você levou + morte.</summary>
    GetMonstersRequest = 1132,
    GetMonstersResponse = 1133,

    /// <summary>Decisão #68 — estoque de um NPC de loja (itens + preços).</summary>
    GetShopRequest = 1134,
    GetShopResponse = 1135,

    /// <summary>Decisão #68 — comprar de um NPC (resposta: inventário inteiro + Zen).</summary>
    BuyItemRequest = 1136,
    BuyItemResponse = 1137,

    /// <summary>Decisão #68 — vender a um NPC (resposta: inventário inteiro + Zen).</summary>
    SellItemRequest = 1138,
    SellItemResponse = 1139,

    /// <summary>Decisão #68 — usar consumível (poção, pergaminho).</summary>
    UseItemRequest = 1140,
    UseItemResponse = 1141,

    /// <summary>Decisão #69 — baú da conta. Todas as respostas: inventário + baú inteiros.</summary>
    OpenVaultRequest = 1142,
    OpenVaultResponse = 1143,
    VaultDepositRequest = 1144,
    VaultDepositResponse = 1145,
    VaultWithdrawRequest = 1146,
    VaultWithdrawResponse = 1147,
    VaultMoveRequest = 1148,
    VaultMoveResponse = 1149,
    VaultZenRequest = 1150,
    VaultZenResponse = 1151,

    // Decisão #70 (Era 5c) — joias de upgrade.
    ApplyJewelRequest = 1152,
    ApplyJewelResponse = 1153,

    // Decisão #71 (Era 5d) — máquina do Caos.
    ChaosMixRequest = 1154,
    ChaosMixResponse = 1155,

    // Decisão #73 (Era 6b) — chat.
    ChatRequest = 1156,
    ChatResponse = 1157,

    // Decisão #74 (Era 6c) — party.
    PartyRequest = 1158,
    PartyResponse = 1159,

    // Decisão #77 (Era 6f) — viagem entre mapas (portões e /move).
    TravelRequest = 1160,
    TravelResponse = 1161,

    // Decisão #82 — Dark Lord: ataque do Corvo Sombrio (resposta = AttackResult) e o Treinador (resposta = inventário).
    RavenAttackRequest = 1162,
    RavenAttackResponse = 1163,
    TrainerRequest = 1164,
    TrainerResponse = 1165,

    // Decisão #84: cura/buffs da elfa em outro jogador e o Teleporte do mago.
    UseAllySkillRequest = 1166,
    UseAllySkillResponse = 1167,
    TeleportSkillRequest = 1168,
    TeleportSkillResponse = 1169,

    // Decisão #87: missões de classe (Sebina e Marlon).
    QuestRequest = 1170,
    QuestResponse = 1171,

    // Decisão #89: conserto de itens.
    RepairRequest = 1172,
    RepairResponse = 1173,
    // Decisão #95: troca entre jogadores.
    TradeRequest = 1174,
    TradeResponse = 1175,
    // Decisão #96: loja pessoal.
    StoreRequest = 1176,
    StoreResponse = 1177,
    // Decisão #97: guilda no jogo.
    GuildRequest = 1178,
    GuildResponse = 1179,
    // Decisão #99: amigos e correio.
    SocialRequest = 1180,
    SocialResponse = 1181,
    // Decisão #100: Blood Castle.
    BloodCastleRequest = 1182,
    BloodCastleResponse = 1183,
    // Decisão #101: Devil Square.
    DevilSquareRequest = 1184,
    DevilSquareResponse = 1185,
    // Decisão #102: Chaos Castle.
    ChaosCastleRequest = 1186,
    ChaosCastleResponse = 1187,
    // Decisão #103: Castle Siege.
    CastleSiegeRequest = 1188,
    CastleSiegeResponse = 1189,
    VaultLockRequest = 1190, // decisão #110: senha do baú
    VaultLockResponse = 1191,
    // Decisão #134: criar conta pela tela de entrada (o pedido tem o formato do LoginRequest).
    RegisterAccountRequest = 1192,
    RegisterAccountResponse = 1193,
    // Selecionar personagem (Diretor, 2026-12-09): sai do mundo sem fechar a conexão. Pedido sem campos;
    // resposta no formato do LoginResponse (sucesso, mensagem e a lista de personagens da conta da conexão).
    LeaveWorldRequest = 1194,
    LeaveWorldResponse = 1195,
}

/// <summary>Eventos clássicos aprovados (decisões #15/#17/#19/#32/#33, ver Documentation/RESET_AND_EVENTS.md).</summary>
public enum EventType : byte
{
    BloodCastle = 1,
    DevilSquare = 2,
    ChaosCastle = 3,
    CastleSiege = 4,
}

/// <summary>Informação de um personagem na resposta de login (lista de seleção de personagem).</summary>
public readonly record struct LoginCharacterInfo(string Name, byte ClassId, int Level);

/// <summary>Decisão #134: resposta do "Criar conta" — deu certo ou não, e a mensagem pra mostrar.</summary>
public static class RegisterAccountResponseMessage
{
    public static byte[] Write(bool success, string message)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        return stream.ToArray();
    }

    public static (bool Success, string Message) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString());
    }
}

public static class LoginRequestMessage
{
    public static byte[] Write(string username, string password)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(username);
        writer.Write(password);
        return stream.ToArray();
    }

    public static (string Username, string Password) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadString(), reader.ReadString());
    }
}

public static class LoginResponseMessage
{
    public static byte[] Write(bool success, string message, IReadOnlyList<LoginCharacterInfo> characters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(characters.Count);
        foreach (var character in characters)
        {
            writer.Write(character.Name);
            writer.Write(character.ClassId);
            writer.Write(character.Level);
        }

        return stream.ToArray();
    }

    public static (bool Success, string Message, List<LoginCharacterInfo> Characters) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var count = reader.ReadInt32();
        var characters = new List<LoginCharacterInfo>(count);
        for (var i = 0; i < count; i++)
        {
            var name = reader.ReadString();
            var classId = reader.ReadByte();
            var level = reader.ReadInt32();
            characters.Add(new LoginCharacterInfo(name, classId, level));
        }

        return (success, message, characters);
    }
}
