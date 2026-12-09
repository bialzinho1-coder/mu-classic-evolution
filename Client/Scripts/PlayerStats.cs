using System;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Ficha do personagem que o HUD e a janela de Personagem mostram. Online vem do servidor
/// (GetCharacterStats/AllocatePoints); offline é simulada com as mesmas fórmulas do servidor
/// (CombatFormulas/LevelProgression), com os atributos iniciais da classe escolhida.
/// </summary>
public sealed class PlayerStats
{
    // Espelha o servidor: ClassBaseStatsTable e CombatFormulas.
    /// <summary>Pontos por nível da classe (5; 7 no Magic Gladiator e no Dark Lord) — o offline usa a mesma tabela do servidor.</summary>
    public int PointsPerLevel { get; private set; } = 5;
    public const int PlaceholderWeaponDamage = 10; // CombatFormulas.PlaceholderWeaponDamage (era 15 aqui por engano até a decisão #64)

    // Personagem vivo (decisão #64) — mesmas regras de CombatFormulas no servidor.
    public const double HpRegenFractionPerSecond = 0.01;
    public const double HpRegenDelaySeconds = 5;
    public const double MpRegenFractionPerSecond = 0.02;
    public static int MonsterDamage(int monsterLevel, int defense) => Math.Max(1, 30 + monsterLevel * 6 - defense);
    public double EvasionChance => Math.Min(0.30, ClassFormulas.EvasionAgility(Class, TotalAgility) / 500.0);

    // Decisão #93: atributos com os bônus dos itens Ancient (a ficha mostra o "+N" do lado).
    public int TotalStrength => Strength + Gear.Strength;
    public int TotalAgility => Agility + Gear.Agility;
    public int TotalVitality => Vitality + Gear.Vitality;
    public int TotalEnergy => Energy + Gear.Energy;
    public int TotalCommand => Command + Gear.Command;
    public const int MaxLevel = 400;
    public const int AbilityGaugePerHit = 2;

    public string Name { get; set; } = "Offline";
    public string ClassName { get; set; } = "Dark Knight";

    /// <summary>Classe do personagem (a ficha mostra o Comando só no Dark Lord).</summary>
    public CharacterClass Class { get; set; } = CharacterClass.DarkKnight;

    /// <summary>Offline: atributos iniciais e pontos por nível da classe, da mesma tabela do servidor (ClassBaseStatsTable).</summary>
    public void ApplyClassBase(MuClassicEvolution.Server.Persistence.CharacterClass characterClass)
    {
        Class = characterClass;
        var b = MuClassicEvolution.Server.Persistence.ClassBaseStatsTable.Values[characterClass];
        (Strength, Agility, Vitality, Energy, Command, PointsPerLevel) = (b.Strength, b.Agility, b.Vitality, b.Energy, b.Command, b.PointsPerLevel);
        RecomputeVitals(fill: true);
    }
    public int Level { get; private set; } = 1;
    public long Experience { get; private set; }
    public long ExperienceToNext { get; private set; } = ExpNeeded(1);
    public int Strength { get; private set; } = 28;
    public int Agility { get; private set; } = 20;
    public int Vitality { get; private set; } = 25;
    public int Energy { get; private set; } = 10;
    public int Command { get; private set; }
    public int FreePoints { get; private set; }
    public int CurrentHp { get; private set; }
    public int MaxHp { get; private set; }
    public int CurrentMp { get; private set; }
    public int MaxMp { get; private set; }
    public int CurrentAg { get; private set; }
    public int MaxAg { get; private set; }
    public int CurrentSd { get; private set; }
    public int MaxSd { get; private set; }

    // Equipamento (decisão #63): sem arma, o servidor usa o dano provisório de 15 (CombatFormulas.PlaceholderWeaponDamage).
    public int WeaponMin { get; private set; } = PlaceholderWeaponDamage;
    public int WeaponMax { get; private set; } = PlaceholderWeaponDamage;
    public int ArmorDefense { get; private set; }

    /// <summary>A elfa com arco tira o dano da Agilidade (decisão #83).</summary>
    public bool WithBow { get; private set; }

    // Decisão #83: cada classe tira o dano, a defesa, a esquiva e a velocidade dos atributos do jeito dela (ClassFormulas, compartilhado com o servidor).
    public int AttributeAttack => ClassFormulas.AttributeAttack(Class, TotalStrength, TotalAgility, TotalEnergy, WithBow);
    // Decisão #91: "Dano +nível/20" e "Dano +2%" da arma Excelente entram no ataque, como no servidor.
    // Duas armas (Diretor, 2026-12-09): a parte dos atributos + a média das armas, × DualWieldRules.DualMultiplier, antes
    // das opções Excelentes — a mesma ordem do servidor (DualWieldRules.PhysicalAttack, depois ItemOptions.ApplyDamage).
    public int PhysicalAttackMin => ItemOptions.ApplyDamage((int)((AttributeAttack + WeaponMin) * WeaponMultiplier), Gear, Level);
    public int PhysicalAttackMax => ItemOptions.ApplyDamage((int)((AttributeAttack + WeaponMax) * WeaponMultiplier), Gear, Level);

    /// <summary>1 com uma arma ou nenhuma; <see cref="DualWieldRules.DualMultiplier"/> com duas.</summary>
    public double WeaponMultiplier { get; private set; } = 1;
    public int PhysicalAttack => (PhysicalAttackMin + PhysicalAttackMax) / 2;

    /// <summary>Dano mágico (habilidades de Energia): a parte da Energia + o cajado.</summary>
    public int MagicAttackMin => ItemOptions.ApplyDamage(ClassFormulas.AttributeMagic(Class, TotalEnergy) + WeaponMin, Gear, Level);
    public int MagicAttackMax => ItemOptions.ApplyDamage(ClassFormulas.AttributeMagic(Class, TotalEnergy) + WeaponMax, Gear, Level);

    /// <summary>Classes que lutam com magia no original (a ficha mostra o dano mágico).</summary>
    public bool UsesMagic => Class is CharacterClass.DarkWizard or CharacterClass.MagicGladiator;

    public int AgilityDefense => ClassFormulas.AgilityDefense(Class, TotalAgility);
    public int Defense => AgilityDefense + ArmorDefense + ItemOptions.ExtraDefense(ArmorDefense, Gear); // #93: defesa dos sets Ancient

    /// <summary>Arma na mão direita (0/0 = sem arma), soma da defesa das peças equipadas e se a arma é um arco.</summary>
    public void SetEquipment(int weaponMin, int weaponMax, int armorDefense, bool withBow = false, double weaponMultiplier = 1)
    {
        WeaponMultiplier = weaponMultiplier;
        (WeaponMin, WeaponMax) = weaponMax > 0 ? (weaponMin, weaponMax) : (PlaceholderWeaponDamage, PlaceholderWeaponDamage);
        ArmorDefense = armorDefense;
        WithBow = withBow;
    }

    public int RollPhysicalAttack(Random random) => random.Next(PhysicalAttackMin, PhysicalAttackMax + 1);
    public int RollMagicAttack(Random random) => random.Next(MagicAttackMin, MagicAttackMax + 1);
    /// <summary>Decisões #90/#91: o que a Sorte e as opções Excelentes dos itens equipados dão (ItemOptions.Gear).</summary>
    public GearBonuses Gear { get; private set; }

    public void SetGear(GearBonuses gear)
    {
        Gear = gear;
        RecomputeVitals(fill: false);
    }

    public double CriticalChance => Math.Min(0.30, TotalAgility / 500.0) + Gear.CriticalBonus;
    public int AttackCooldownMs => Math.Max(300, 1000 - (int)(ClassFormulas.SpeedAgility(Class, TotalAgility) * 1.5) - Gear.SpeedMs);

    public PlayerStats() => RecomputeVitals(fill: true);

    /// <summary>Decisão #112: a curva do original (a mesma de CombatFormulas.ExpNeeded no servidor).</summary>
    public static long ExpNeeded(int level) => Total(level + 1) - Total(level);

    private static long Total(int level)
    {
        if (level <= 1) return 0;
        long l = level;
        return 10 * (l + 8) * (l - 1) * (l - 1) + (l >= 256 ? 1000 * (l - 247) * (l - 256) * (l - 256) : 0);
    }

    /// <summary>Habilidades aprendidas com pergaminho/orbe (decisão #79) — offline, é a lista do inventário offline.</summary>
    public System.Collections.Generic.List<int> LearnedSkills { get; set; } = new();

    public void Apply(CharacterStatsInfo s)
    {
        LearnedSkills = MuClassicEvolution.Server.Persistence.SkillLearningRules.Parse(s.LearnedSkills);
        QuestState = s.QuestState; // decisão #87: missões de classe (2ª classe muda o nome)
        (PkLevel, PkSecondsLeft) = (s.PkLevel, s.PkSecondsLeft); // decisão #94
        if (QuestRules.EvolvedName(Class, QuestState) is { } evolved) ClassName = evolved;
        (Level, Experience, ExperienceToNext) = (s.Level, s.Experience, Math.Max(0, s.ExperienceToNextLevel));
        (Strength, Agility, Vitality, Energy, Command, FreePoints) = (s.Strength, s.Agility, s.Vitality, s.Energy, s.Command, s.FreePoints);
        if (s.MaxHp > 0)
        {
            (CurrentHp, MaxHp, CurrentMp, MaxMp, CurrentAg, MaxAg) = (s.CurrentHp, s.MaxHp, s.CurrentMp, s.MaxMp, s.CurrentAg, s.MaxAg);
            (CurrentSd, MaxSd) = (s.CurrentSd, s.MaxSd); // decisão #105
        }
        else
        {
            RecomputeVitals(fill: true); // servidor antigo, sem vitais na resposta
        }
    }

    /// <summary>Offline: XP de monstro morto, com os mesmos pontos por nível do servidor. Devolve os níveis ganhos.</summary>
    public int GainExperienceOffline(long amount)
    {
        Experience += amount;
        var gained = 0;
        while (Level < MaxLevel && Experience >= ExperienceToNext)
        {
            Experience -= ExperienceToNext;
            Level++;
            gained++;
            ExperienceToNext = ExpNeeded(Level);
        }
        if (Level >= MaxLevel) ExperienceToNext = 0;
        FreePoints += gained * PointsPerLevel;
        RecomputeVitals(fill: gained > 0); // subir de nível enche HP/MP, como no MU
        return gained;
    }

    /// <summary>Offline: mesmo comportamento de LevelProgression.AllocatePoints (1=STR, 2=AGI, 3=VIT, 4=ENE, 5=Comando).</summary>
    public (bool Success, string Message) AllocateOffline(byte attribute, int amount)
    {
        if (amount <= 0) return (false, "Quantidade inválida.");
        if (amount > FreePoints) return (false, "Pontos livres insuficientes.");
        switch (attribute)
        {
            case 1: Strength += amount; break;
            case 2: Agility += amount; break;
            case 3: Vitality += amount; break;
            case 4: Energy += amount; break;
            case 5 when Class == MuClassicEvolution.Server.Persistence.CharacterClass.DarkLord: Command += amount; break;
            case 5: return (false, "Só o Dark Lord tem o atributo Comando.");
            default: return (false, "Atributo inválido.");
        }
        FreePoints -= amount;
        RecomputeVitals(fill: false);
        return (true, "Pontos distribuídos.");
    }


    public bool HpOrMpMissing => CurrentHp < MaxHp || CurrentMp < MaxMp;

    /// <summary>Gasto de habilidade (decisão #66): desconta MP/AG na hora; online a ficha do servidor corrige em seguida.</summary>
    public void SpendOffline(int mana, int abilityGauge)
    {
        CurrentMp = Math.Max(0, CurrentMp - mana);
        CurrentAg = Math.Max(0, CurrentAg - abilityGauge);
    }

    /// <summary>HP vindo do servidor no revide de um monstro.</summary>
    public void SetHp(int hp, int maxHp) => (CurrentHp, MaxHp) = (Math.Clamp(hp, 0, maxHp), maxHp);

    // Frações acumuladas da regeneração offline (o HP/MP inteiro só sobe quando junta 1 ponto).
    private double _hpRegenAccum, _mpRegenAccum, _sinceDamage = 999, _agRegenAccum;

    /// <summary>Offline: dano de monstro. Devolve true se morreu.</summary>
    public bool TakeDamageOffline(int damage)
    {
        _sinceDamage = 0;
        _hpRegenAccum = 0;
        CurrentHp = Math.Max(0, CurrentHp - damage);
        return CurrentHp <= 0;
    }

    /// <summary>Offline: regeneração (HP 1%/s depois de 5 s sem dano, MP 2%/s), igual ao servidor.</summary>
    public void RegenOffline(double delta)
    {
        _sinceDamage += delta;
        // Decisão #105: AG a cada 3 s (5% no DK, 3% nas outras, +2), como no servidor.
        _agRegenAccum += delta;
        if (_agRegenAccum >= VitalsRules.AgTickSeconds)
        {
            _agRegenAccum -= VitalsRules.AgTickSeconds;
            CurrentAg = Math.Min(MaxAg, CurrentAg + VitalsRules.AgPerTick(Class, MaxAg, inSafeZone: false));
        }
        if (_sinceDamage >= HpRegenDelaySeconds && CurrentHp < MaxHp)
        {
            _hpRegenAccum += MaxHp * HpRegenFractionPerSecond * delta;
            var whole = (int)_hpRegenAccum;
            _hpRegenAccum -= whole;
            CurrentHp = Math.Min(MaxHp, CurrentHp + whole);
        }
        if (CurrentMp < MaxMp)
        {
            _mpRegenAccum += MaxMp * MpRegenFractionPerSecond * delta;
            var whole = (int)_mpRegenAccum;
            _mpRegenAccum -= whole;
            CurrentMp = Math.Min(MaxMp, CurrentMp + whole);
        }
    }

    /// <summary>Poção (decisão #68): cura uma fração do máximo, arredondada pra cima como no servidor. Devolve quanto subiu.</summary>
    public int HealHpFraction(double fraction)
    {
        var before = CurrentHp;
        CurrentHp = Math.Min(MaxHp, CurrentHp + (int)Math.Ceiling(MaxHp * fraction));
        return CurrentHp - before;
    }

    /// <summary>Decisão #94: degrau de PK (PkRules) e quanto falta pra baixar (segundos jogando).</summary>
    public int PkLevel { get; private set; }
    public int PkSecondsLeft { get; private set; }

    /// <summary>Missões de classe (decisão #87, QuestRules).</summary>
    public int QuestState { get; private set; }

    /// <summary>Fortaleza Maior do DK (decisão #85): % a mais no HP máximo (offline; online vem do servidor).</summary>
    public double HpBonus { get; private set; }

    public void SetHpBonus(double bonus)
    {
        HpBonus = bonus;
        RecomputeVitals(fill: false);
    }

    /// <summary>Cura da elfa (decisão #84): um tanto fixo de HP. Devolve quanto subiu.</summary>
    public int HealHpAmount(int amount)
    {
        var before = CurrentHp;
        CurrentHp = Math.Min(MaxHp, CurrentHp + Math.Max(0, amount));
        return CurrentHp - before;
    }

    public int HealMpFraction(double fraction)
    {
        var before = CurrentMp;
        CurrentMp = Math.Min(MaxMp, CurrentMp + (int)Math.Ceiling(MaxMp * fraction));
        return CurrentMp - before;
    }

    /// <summary>Renascer: HP e MP cheios.</summary>
    public void Revive()
    {
        (CurrentHp, CurrentMp) = (MaxHp, MaxMp);
        (_hpRegenAccum, _mpRegenAccum, _sinceDamage) = (0, 0, 999);
    }

    private void RecomputeVitals(bool fill)
    {
        MaxHp = ClassicSkills.WithHpBonus(ClassFormulas.MaxHp(Class, Level, TotalVitality), HpBonus + Gear.HpPercent) + Gear.HpFlat;
        MaxMp = (int)(ClassFormulas.MaxMp(Class, Level, TotalEnergy) * (1 + Gear.MpPercent)) + Gear.MpFlat; // decisões #91/#93
        MaxAg = VitalsRules.MaxAg(Class, TotalStrength, TotalAgility, TotalVitality, TotalEnergy, TotalCommand); // decisão #105
        CurrentHp = fill ? MaxHp : Math.Min(CurrentHp, MaxHp);
        CurrentMp = fill ? MaxMp : Math.Min(CurrentMp, MaxMp);
        CurrentAg = fill ? MaxAg : Math.Min(CurrentAg, MaxAg);
    }
}
