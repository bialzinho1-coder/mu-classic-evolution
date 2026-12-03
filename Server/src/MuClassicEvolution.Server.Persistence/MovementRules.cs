namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Decisão #124: como no original, dentro da cidade (a zona segura) o personagem anda; fora dela, corre.
/// Velocidades do cliente em metros por segundo. O servidor só limita a distância de cada pedido de
/// movimento, então andar mais devagar na cidade não muda nada do lado dele.
/// </summary>
public static class MovementRules
{
    /// <summary>A pé, fora da cidade.</summary>
    public const float RunSpeed = 4.5f;

    /// <summary>A pé, dentro da cidade (próprio: ~metade da corrida, num passo apressado).</summary>
    public const float TownWalkSpeed = 2.2f;

    /// <summary>Anda (em vez de correr) nesse ponto do mapa — a zona segura de <see cref="PkRules.IsSafe"/>.</summary>
    public static bool WalksAt(int mapId, float x, float y) => PkRules.IsSafe(mapId, x, y);

    /// <summary>Velocidade a pé nesse ponto do mapa (antes de cavalo, lentidão e congelamento).</summary>
    public static float SpeedAt(int mapId, float x, float y) => WalksAt(mapId, x, y) ? TownWalkSpeed : RunSpeed;
}
