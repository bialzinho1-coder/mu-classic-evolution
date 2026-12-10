using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit.Abstractions;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Pedido do Diretor (2026-12-09): "As habilidades de skill como golpe giratório e golpe furioso possa ser usado mesmo sem
/// bicho próximo". A habilidade "em volta de quem lança" sai no ar sem ninguém na área (gasta, entra em recarga, não acerta,
/// não conta no Combo, não gasta arma nem flecha); as que precisam de alvo continuam pedindo alvo.
/// </summary>
public class AreaSkillEmptyCastTests(ITestOutputHelper output)
{
    private static SkillTemplate S(int id) => SkillCatalog.Templates[id];

    private static bool IntoAir(int id, int monsters = 0, int players = 0) => ClassicSkills.CastsIntoAir(id, S(id).Type, monsters, players);

    [Fact]
    public void AroundCasterSkills_CastIntoTheAir_WhenNobodyIsInTheArea()
    {
        foreach (var id in new[] { ClassicSkills.TwistingSlash, ClassicSkills.RagefulBlow, ClassicSkills.EvilSpirit, ClassicSkills.Hellfire, ClassicSkills.Inferno, DarkLordSkills.Earthquake })
        {
            Assert.True(IntoAir(id), $"{id} sem ninguém");
            Assert.False(IntoAir(id, monsters: 1), $"{id} com monstro: igual a antes");
            Assert.False(IntoAir(id, players: 1), $"{id} com jogador: igual a antes");
        }

        var around = SkillCatalog.Templates.Values.Where(s => !ClassicSkills.NeedsTarget(s.SkillId, s.Type)).OrderBy(s => s.SkillId).ToList();
        output.WriteLine("Saem no ar: " + string.Join(", ", around.Select(s => $"{s.SkillId} {s.Name}")));
        Assert.All(around, s => Assert.True(IntoAir(s.SkillId)));
    }

    [Fact]
    public void SkillsThatNeedATarget_StillNeedOne()
    {
        // Golpe Mortal (alvo), Chama e Cometa (na área do alvo), Tornado e Raio Aquático (linha), Tiro Triplo (leque),
        // Golpe Flamejante e Golpe de Poder do MG, golpes da arma e a Bola de Fogo (alvo único).
        foreach (var id in new[] { ClassicSkills.DeathStab, ClassicSkills.Flame, ClassicSkills.Cometfall, ClassicSkills.Twister, ClassicSkills.AquaBeam,
                     ClassicSkills.TripleShot, ClassicSkills.FireSlash, ClassicSkills.PowerSlash, ClassicSkills.Cyclone, ClassicSkills.FireBall })
        {
            Assert.True(ClassicSkills.NeedsTarget(id, S(id).Type), $"{id} pede alvo");
            Assert.False(IntoAir(id), $"{id} não sai no ar");
        }
    }

    [Fact]
    public void IntoTheAir_DoesNotCountForCombo_NorWearTheWeapon_NorSpendArrows()
    {
        Assert.Equal(new ClassicSkills.CastSideEffects(false, false, false), ClassicSkills.SideEffects(intoAir: true));
        Assert.Equal(new ClassicSkills.CastSideEffects(true, true, true), ClassicSkills.SideEffects(intoAir: false)); // com alvo: igual a antes
    }

    [Fact]
    public void Combo_AirCastBetweenSteps_NeitherAdvancesNorClosesIt()
    {
        // O serviço só registra o golpe no Combo quando SideEffects(...).CountsForCombo; aqui a mesma sequência, golpe a golpe.
        var now = DateTimeOffset.UtcNow;
        var state = new QuestRules.ComboState();
        bool Use(int skill, bool intoAir) => ClassicSkills.SideEffects(intoAir).CountsForCombo && QuestRules.RegisterCombo(state, skill, now);

        Assert.False(Use(ClassicSkills.Cyclone, intoAir: false));        // 1º: golpe da arma
        Assert.False(Use(ClassicSkills.TwistingSlash, intoAir: true));   // no ar: não conta
        Assert.Equal((1, ClassicSkills.Cyclone), (state.Step, state.LastSkill));
        Assert.False(Use(ClassicSkills.RagefulBlow, intoAir: true));     // no ar de novo: não fecha
        Assert.Equal(1, state.Step);
        Assert.False(Use(ClassicSkills.TwistingSlash, intoAir: false));  // 2º de verdade
        Assert.True(Use(ClassicSkills.RagefulBlow, intoAir: false));     // 3º de verdade: fecha
    }

    [Fact]
    public void Cooldown_StillApplies_SecondImmediateUseIsRefused()
    {
        var cooldowns = new SkillCooldownRegistry();
        var id = Guid.NewGuid();
        var ms = CombatFormulas.SkillCooldownMs(S(ClassicSkills.TwistingSlash).CooldownBaseMs, 20);
        Assert.True(cooldowns.TryConsumeSkill(id, ClassicSkills.TwistingSlash, ms));
        Assert.False(cooldowns.TryConsumeSkill(id, ClassicSkills.TwistingSlash, ms));
    }

    // --- Diretor, 2026-12-09: "Só fora" — o golpe no ar não sai dentro da cidade ---------------------------------------

    private static readonly (float X, float Y) Town = (MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y);
    private static readonly (float X, float Y) Field = (5, 5);

    [Fact]
    public void AirCastInTown_IsRefused_OutsideItCastsIntoTheAir()
    {
        Assert.True(PkRules.IsSafe(1, Town.X, Town.Y));
        Assert.False(PkRules.IsSafe(1, Field.X, Field.Y));
        foreach (var id in new[] { ClassicSkills.TwistingSlash, ClassicSkills.RagefulBlow, ClassicSkills.Inferno })
        {
            Assert.Equal(ClassicSkills.TownAirCastRefusal, ClassicSkills.AirCastProblem(IntoAir(id), 1, Town.X, Town.Y));
            Assert.Null(ClassicSkills.AirCastProblem(IntoAir(id), 1, Field.X, Field.Y)); // fora: sai no ar, como antes
        }
    }

    [Fact]
    public void AreaInTown_WithSomeoneInReach_KeepsTheOldBehaviour()
    {
        // Borda da cidade com monstro (ou jogador) de fora ao alcance: não é golpe no ar, segue o caminho de antes (acerta).
        Assert.Null(ClassicSkills.AirCastProblem(IntoAir(ClassicSkills.TwistingSlash, monsters: 1), 1, Town.X, Town.Y));
        Assert.Null(ClassicSkills.AirCastProblem(IntoAir(ClassicSkills.TwistingSlash, players: 1), 1, Town.X, Town.Y));
        // Habilidade de alvo nunca é "no ar": a cidade não muda nada nela.
        Assert.Null(ClassicSkills.AirCastProblem(IntoAir(ClassicSkills.DeathStab), 1, Town.X, Town.Y));
    }

    [Fact]
    public void MapsWithoutTown_NeverRefuse()
    {
        // Chaos Castle, cerco e eventos não têm cidade: sem mudança.
        foreach (var map in new[] { CastleSiegeRules.MapId, 110, 120 })
            Assert.Null(ClassicSkills.AirCastProblem(true, map, Town.X, Town.Y));
    }

    [Fact]
    public void RefusalInTown_HappensBeforeAnyCharge_MpAgAndCooldownUntouched()
    {
        // A mesma ordem do SkillService.UseSkillOnMonsterAsync: a recusa sai antes de ValidateAndConsumeAsync (MP/AG/recarga).
        var cooldowns = new SkillCooldownRegistry();
        var who = Guid.NewGuid();
        var (mp, ag) = (100, 50);
        var skill = S(ClassicSkills.TwistingSlash);
        var ms = CombatFormulas.SkillCooldownMs(skill.CooldownBaseMs, 20);

        bool Cast(float x, float y)
        {
            if (ClassicSkills.AirCastProblem(IntoAir(skill.SkillId), 1, x, y) is not null) return false;
            if (!cooldowns.TryConsumeSkill(who, skill.SkillId, ms)) return false;
            mp -= skill.ManaCost; ag -= skill.AgCost;
            return true;
        }

        Assert.False(Cast(Town.X, Town.Y));
        Assert.Equal((100, 50), (mp, ag));
        Assert.True(Cast(Field.X, Field.Y)); // sem recarga marcada pela recusa: o primeiro uso fora da cidade passa
        Assert.Equal((100 - skill.ManaCost, 50 - skill.AgCost), (mp, ag));
    }
}
