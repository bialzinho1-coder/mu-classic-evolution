namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Personagem de uma conta. Esqueleto da Etapa 4 — evolução de classe, habilidades,
/// inventário/equipamentos e guilda ainda não têm modelo de dados (serão adicionados
/// conforme cada sistema for especificado; ver Documentation/ROADMAP.md, Etapa 6+).
/// </summary>
public sealed class Character
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Account? Account { get; set; }

    public required string Name { get; set; }

    public CharacterClass Class { get; set; }

    /// <summary>1 a 400 (decisão #5) — sem sistema de Reset (decisão #14, revertida).</summary>
    public int Level { get; set; } = 1;

    public long Experience { get; set; }

    public int Strength { get; set; }

    public int Agility { get; set; }

    public int Vitality { get; set; }

    public int Energy { get; set; }

    /// <summary>Só relevante para Dark Lord (decisão #23) — 0 para as demais classes.</summary>
    public int Command { get; set; }

    /// <summary>Decisão #110: pontos já ganhos com frutas (o teto é <see cref="FruitRules.MaxPoints"/>).</summary>
    public int UsedFruitPoints { get; set; }

    /// <summary>Decisão #115: Renas já entregues ao Golden Archer (a cada 10, um prêmio).</summary>
    public int RenasRegistered { get; set; }

    /// <summary>
    /// Decisão #93: o que os itens equipados dão (opções, asas, escudo e os bônus Ancient) — não vai pro banco;
    /// quem calcula combate carrega com <c>PlayerGear.LoadAsync</c>. Os atributos "Total" somam os bônus Ancient.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public GearBonuses Gear { get; set; }

    /// <summary>Decisão #94: degrau de PK (<see cref="PkRules"/>: 0 normal, 1 aviso, 2 PK 1, 3 PK 2), o tempo que falta no degrau (s, jogando) e as mortes.</summary>
    public int PkLevel { get; set; }
    public int PkSecondsLeft { get; set; }
    public int PkKills { get; set; }

    public int TotalStrength => Strength + Gear.Strength;
    public int TotalAgility => Agility + Gear.Agility;
    public int TotalVitality => Vitality + Gear.Vitality;
    public int TotalEnergy => Energy + Gear.Energy;
    public int TotalCommand => Command + Gear.Command;

    /// <summary>Pontos de atributo ganhos ao subir de nível e ainda não distribuídos (decisão #59).</summary>
    public int FreePoints { get; set; }

    /// <summary>Mapa atual (ver Documentation/WORLD_CONTENT.md — 1 = Lorencia, mapa inicial padrão).</summary>
    public int MapId { get; set; } = 1;

    public int PositionX { get; set; } = 100;

    public int PositionY { get; set; } = 100;

    /// <summary>Moeda única do jogo (decisão #24, ver Documentation/WORLD_CONTENT.md).</summary>
    public long Zen { get; set; }

    /// <summary>Guilda atual (decisão #18) — nulo se não estiver em nenhuma.</summary>
    public Guid? GuildId { get; set; }

    public GuildRank? GuildRank { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Habilidades aprendidas com pergaminho/orbe (decisão #79) — só o Dark Wizard e a Fairy Elf usam.</summary>
    public List<int> LearnedSkills { get; set; } = new();

    /// <summary>Decisão #111: quem esse personagem bloqueou (fala, sussurro e convites dessas pessoas não chegam).</summary>
    public List<string> BlockedNames { get; set; } = new();

    /// <summary>Missões de classe (decisão #87, <see cref="QuestRules"/>): feitas × 2 + 1 se a próxima está aceita.</summary>
    public int QuestState { get; set; }
}
