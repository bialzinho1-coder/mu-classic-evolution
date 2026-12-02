using System;
using System.IO;

namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Castle Siege (decisão #103): ações 0 consultar, 1 inscrever a guilda (mestre, perto do Guarda do Cerco), 2 entregar as Marcas
/// do Lorde da mochila, 4 registrar o selo (mestre atacante no pedestal), 9 pular pra próxima fase (só em teste).
/// </summary>
public enum CastleSiegeAction : byte
{
    Get = 0,
    Register = 1,
    DeliverMarks = 2,
    Seal = 4,
    DebugNextPhase = 9,
}

/// <summary>
/// O que o jogador vê do cerco. <see cref="Structures"/>: bit N ligado = estrutura N de pé (1–3 portões, 4–7 estátuas).
/// <see cref="Side"/>: 0 de fora, 1 ataca, 2 defende. <see cref="Defenders"/>/<see cref="Attackers"/>: nomes das guildas, por vírgula.
/// </summary>
public readonly record struct CastleSiegeView(
    byte Phase, int SecondsLeft, string Owner, string Holder, bool MyGuildRegistered, int MyGuildMarks, string Ranking,
    byte Side, int Structures, int SealSeconds, string Defenders, string Attackers, bool DebugAllowed, string NextBattle);

#if !GODOT
public interface ICastleSiegeService
{
    System.Threading.Tasks.Task<(bool Success, string Message, CastleSiegeView View)> HandleAsync(Guid characterId, CastleSiegeAction action, System.Threading.CancellationToken cancellationToken);
}
#endif

public static class CastleSiegeResponseMessage
{
    public static byte[] Write(bool success, string message, CastleSiegeView v)
    {
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write(success);
        w.Write(message ?? "");
        w.Write(v.Phase);
        w.Write(v.SecondsLeft);
        w.Write(v.Owner ?? "");
        w.Write(v.Holder ?? "");
        w.Write(v.MyGuildRegistered);
        w.Write(v.MyGuildMarks);
        w.Write(v.Ranking ?? "");
        w.Write(v.Side);
        w.Write(v.Structures);
        w.Write(v.SealSeconds);
        w.Write(v.Defenders ?? "");
        w.Write(v.Attackers ?? "");
        w.Write(v.DebugAllowed);
        w.Write(v.NextBattle ?? "");
        return stream.ToArray();
    }

    public static (bool Success, string Message, CastleSiegeView View) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var r = new BinaryReader(stream);
        var success = r.ReadBoolean();
        var message = r.ReadString();
        var view = new CastleSiegeView(r.ReadByte(), r.ReadInt32(), r.ReadString(), r.ReadString(), r.ReadBoolean(), r.ReadInt32(), r.ReadString(),
            r.ReadByte(), r.ReadInt32(), r.ReadInt32(), r.ReadString(), r.ReadString(), r.ReadBoolean(), r.ReadString());
        return (success, message, view);
    }
}
