using System;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Decisão #126: as animações dos heróis no ritmo do MU. Aqui fica o que não depende do motor —
/// que clipe cada golpe toca e em que velocidade — pra o cliente (e os testes) usarem a mesma regra.
/// Os clipes são curtos (preparação, golpe, recuperação) e se ajustam ao intervalo do ataque:
/// quem ataca mais rápido vê o golpe mais rápido, como no original.
/// </summary>
public static class AnimationRules
{
    /// <summary>Quanto chão a corrida e o andar dos clipes cobrem por segundo, no tamanho do herói (30 quadros/s).</summary>
    public const float RunClipSpeed = 3.5f, WalkClipSpeed = 1.75f;

    /// <summary>Em que ponto do clipe a arma acerta: o número de dano aparece aí, não no clique.</summary>
    public const double ImpactFraction = 0.32;

    /// <summary>Limites da velocidade do golpe: nem câmera lenta numa recarga longa, nem um borrão numa recarga curta
    /// (aí o golpe seguinte corta a recuperação do anterior, que é a parte que pode ser cortada).</summary>
    public const float MinActionSpeed = 0.85f, MaxActionSpeed = 1.8f;

    /// <summary>Golpes, magias e buffs: tocam uma vez só, do começo, e não são cortados pelo andar.</summary>
    public static bool IsAction(string clip) =>
        clip is "Attack" or "Attack2" or "Cast" or "Cast2" or "Buff" || clip.StartsWith("Skill", StringComparison.Ordinal);

    /// <summary>O ataque normal alterna dois cortes, como no original.</summary>
    public static string AttackClip(int swing) => swing % 2 == 0 ? "Attack" : "Attack2";

    /// <summary>Velocidade do clipe pra ele caber no intervalo até o próximo golpe.</summary>
    public static float ActionSpeed(double clipSeconds, double windowSeconds)
    {
        if (clipSeconds <= 0 || windowSeconds <= 0) return 1f;
        return (float)Math.Clamp(clipSeconds / windowSeconds, MinActionSpeed, MaxActionSpeed);
    }

    /// <summary>Segundos entre o começo do clipe e a arma acertar.</summary>
    public static double ImpactDelay(double clipSeconds, float speed) =>
        speed <= 0 ? 0 : clipSeconds * ImpactFraction / speed;

    /// <summary>O clipe de cada habilidade (quem não tem o clipe cai no <see cref="Fallback"/>).</summary>
    public static string SkillClip(SkillTemplate s) => s.SkillId switch
    {
        901 or 907 or 1202 or 1305 => "SkillDown",          // Golpe Descendente, Golpe Furioso, Golpe Flamejante, Terremoto
        902 or 908 or 910 or 1301 or 1306 => "SkillThrust", // Estocada, Golpe Mortal, Empalar, Força, Lança Elétrica
        903 => "SkillUp",                                   // Golpe Ascendente
        904 or 906 => "SkillSpin",                          // Ciclone, Golpe Giratório
        905 or 1201 or 1302 => "SkillSlash",                // Corte, Golpe de Poder, Explosão de Fogo
        1104 or 1105 or 1106 => "Attack",                   // os tiros da elfa são o próprio arco
        _ => s.Class switch
        {
            CharacterClass.DarkWizard => s.Type switch
            {
                SkillType.Buff => "Buff",
                SkillType.Aoe => "Cast2",
                _ => "Cast",
            },
            CharacterClass.FairyElf => "Cast", // cura, buffs e invocação
            _ => s.Type is SkillType.Buff or SkillType.Mobility ? "Buff" : "Attack",
        },
    };

    /// <summary>O clipe seguinte a tentar quando o modelo não tem o pedido; nulo = não há mais.</summary>
    public static string? Fallback(string clip) => clip switch
    {
        "Cast2" => "Cast",
        "Buff" => "Cast",
        "Attack" => null,
        _ => "Attack",
    };
}
