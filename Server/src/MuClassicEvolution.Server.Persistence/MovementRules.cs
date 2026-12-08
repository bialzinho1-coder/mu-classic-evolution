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

    /// <summary>DEC-182: fora da cidade o personagem anda esse tempo, sem parar, antes de correr (cerca de dois passos).</summary>
    public const float RunAfter = 0.8f;

    /// <summary>DEC-182: em quanto tempo a velocidade passa do andar para a corrida (e de volta, ao entrar na cidade).</summary>
    public const float GaitBlend = 0.25f;

    /// <summary>DEC-182: parado por mais que isso, o embalo zera; a parada de um quadro entre dois cliques não conta.</summary>
    public const float MomentumStopGrace = 0.15f;

    /// <summary>DEC-182, outros jogadores: visto a mais que isso (m/s, amortecido), já vinha correndo.</summary>
    public const float SeenRunningAbove = 3.6f;

    /// <summary>
    /// DEC-182: o embalo de um personagem a pé. Fora da cidade ele começa andando e, depois de <see cref="RunAfter"/>
    /// segundos de movimento contínuo, corre. Parar (mais que <see cref="MomentumStopGrace"/>), atacar, usar habilidade
    /// ou entrar na cidade zera; virar, clicar de novo e levar dano não zeram. Travado numa parede ou congelado o corpo
    /// não sai do lugar: é parado. É só do cliente: o servidor limita a distância de cada pedido e o andar inicial só
    /// deixa o personagem mais devagar.
    /// É uma struct que muda a si mesma: guarde num campo. Numa propriedade, cada chamada mexeria numa cópia.
    /// </summary>
    public struct Momentum
    {
        /// <summary>Há quanto tempo anda sem parar, fora da cidade.</summary>
        public float MovingFor;

        /// <summary>Há quanto tempo está parado.</summary>
        public float StoppedFor;

        /// <summary>Passagem de velocidade: 0 andando, 1 correndo.</summary>
        public float Run;

        /// <summary>Já embalou: o clipe é o de correr.</summary>
        public readonly bool Running => MovingFor >= RunAfter;

        /// <summary>Velocidade a pé agora (antes de cavalo, lentidão e congelamento).</summary>
        public readonly float Speed => TownWalkSpeed + (RunSpeed - TownWalkSpeed) * Run;

        /// <summary>Golpe, habilidade, morte, teleporte: recomeça andando.</summary>
        public void Reset() => this = default;

        /// <summary>Um quadro: <paramref name="moving"/> = o corpo saiu do lugar; <paramref name="inTown"/> = zona segura.</summary>
        public void Advance(float delta, bool moving, bool inTown)
        {
            StoppedFor = moving ? 0f : StoppedFor + delta;
            if (inTown) MovingFor = 0f;
            else if (moving) MovingFor += delta;
            else if (StoppedFor > MomentumStopGrace) MovingFor = 0f;

            if (!moving && StoppedFor > MomentumStopGrace) { Run = 0f; return; } // parou de vez: sai do zero na próxima
            var step = delta / GaitBlend;
            Run = Running ? System.Math.Min(1f, Run + step) : System.Math.Max(0f, Run - step);
        }

        /// <summary>
        /// Outro jogador: o embalo é contado aqui, mas a velocidade dele vem do servidor. Se ele já é visto correndo
        /// (apareceu na tela correndo, ou a rede atrasou e o relógio zerou), não espera o tempo de embalo de novo.
        /// </summary>
        public void Advance(float delta, bool moving, bool inTown, float seenSpeed)
        {
            Advance(delta, moving, inTown);
            if (moving && !inTown && seenSpeed >= SeenRunningAbove && MovingFor < RunAfter) MovingFor = RunAfter;
        }
    }
}
