namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Random determinístico: devolve sempre os mesmos valores, para testar sorteios sem flakiness.</summary>
internal sealed class FixedRandom(double nextDouble, int? nextInt = null) : Random
{
    public override double NextDouble() => nextDouble;

    public override int Next(int minValue, int maxValue) => nextInt ?? minValue;
}
