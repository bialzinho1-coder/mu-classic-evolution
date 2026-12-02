using System;
using System.IO;

namespace MuClassicEvolution.Server.Network;

/// <summary>Blood Castle como o cliente vê (decisão #100): fase (0 fechado, 1 entrada, 2 em jogo, 3 saindo), o castelo de quem pede,
/// os segundos até a próxima virada, a fase do castelo, se o servidor deixa abrir na hora (teste) e o horário do próximo.</summary>
public readonly record struct BloodCastleView(byte Phase, int Tier, int Seconds, string Status, bool DebugAllowed, string NextStart);

#if !GODOT
public interface IBloodCastleService
{
    /// <summary>Ação: 0 consultar, 1 entrar (no Mensageiro), 2 entregar a arma (no Arcanjo), 3 abrir já (teste).</summary>
    System.Threading.Tasks.Task<(bool Success, string Message, BloodCastleView View)> HandleAsync(Guid characterId, byte action, System.Threading.CancellationToken cancellationToken);
}

/// <summary>Decisão #102: Chaos Castle — mesma visão; ações 0 consultar, 1 entrar, 3 abrir já (teste).</summary>
public interface IChaosCastleService
{
    System.Threading.Tasks.Task<(bool Success, string Message, BloodCastleView View)> HandleAsync(Guid characterId, byte action, System.Threading.CancellationToken cancellationToken);
}

/// <summary>Decisão #101: Devil Square — mesma visão (fase, praça, segundos, pontos/colocação, teste, próximo horário). Ações: 0 consultar, 1 entrar, 3 abrir já (teste).</summary>
public interface IDevilSquareService
{
    System.Threading.Tasks.Task<(bool Success, string Message, BloodCastleView View)> HandleAsync(Guid characterId, byte action, System.Threading.CancellationToken cancellationToken);
}
#endif

public static class BloodCastleResponseMessage
{
    public static byte[] Write(bool success, string message, BloodCastleView view)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(view.Phase);
        writer.Write(view.Tier);
        writer.Write(view.Seconds);
        writer.Write(view.Status);
        writer.Write(view.DebugAllowed);
        writer.Write(view.NextStart);
        return stream.ToArray();
    }

    public static (bool Success, string Message, BloodCastleView View) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString(),
            new BloodCastleView(reader.ReadByte(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadString(), reader.ReadBoolean(), reader.ReadString()));
    }
}
