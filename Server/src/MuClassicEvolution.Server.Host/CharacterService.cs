using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ICharacterService"/>. Regras de validação (nome, limite por
/// conta) são decisões de design feitas aqui, não cobertas por nenhum documento aprovado
/// ainda — ajustáveis.
/// </summary>
public sealed partial class CharacterService(
    IDbContextFactory<MuDbContext> dbContextFactory, ManaRegistry manaRegistry, AbilityGaugeRegistry abilityGaugeRegistry,
    PlayerHealthRegistry healthRegistry, ActiveBuffRegistry activeBuffs, ShieldRegistry shieldRegistry) : ICharacterService
{
    private const int MaxCharactersPerAccount = 5;

    /// <summary>Espada Curta + Armadura/Elmo/Botas/Luvas de Couro (ItemCatalog 1-5): o kit do Dark Knight (e das classes sem kit próprio ainda).</summary>
    public static readonly (int TemplateId, EquipmentSlot Slot)[] StarterKit =
    [
        (1, EquipmentSlot.WeaponRight),
        (2, EquipmentSlot.Armor),
        (3, EquipmentSlot.Helm),
        (4, EquipmentSlot.Boots),
        (5, EquipmentSlot.Gloves),
    ];

    /// <summary>
    /// Kit inicial por classe (decisão #78, Era 7a), como no MU original: o Dark Wizard troca a espada
    /// por um cajado; a Fairy Elf, por um arco curto e 100 flechas na mão esquerda. Couro pra todos.
    /// </summary>
    public static (int TemplateId, EquipmentSlot Slot, int Quantity)[] StarterKitFor(CharacterClass characterClass)
    {
        // Decisão #80: o set inicial da própria classe (couro, Pad ou de vinha), com as 5 peças.
        var armor = ArmorSetRules.StarterSet(characterClass).Select(k => (k.TemplateId, k.Slot, 1));
        (int, EquipmentSlot, int)[] weapons = characterClass switch
        {
            CharacterClass.DarkWizard => [(7, EquipmentSlot.WeaponRight, 1)],
            CharacterClass.FairyElf => [(8, EquipmentSlot.WeaponRight, 1), (ArcheryRules.Arrows, EquipmentSlot.WeaponLeft, ArcheryRules.ArrowStack)],
            CharacterClass.DarkLord => [(10, EquipmentSlot.WeaponRight, 1)], // cetro (decisão #81)
            _ => [(1, EquipmentSlot.WeaponRight, 1)],
        };
        return weapons.Concat(armor).ToArray();
    }

    /// <summary>Onde a classe nasce: a elfa em Noria, as outras em Lorencia (como no original).</summary>
    public static int StartMap(CharacterClass characterClass) => characterClass == CharacterClass.FairyElf ? 2 : 1;

    [GeneratedRegex("^[A-Za-z0-9]{4,10}$")]
    private static partial Regex NamePattern();

    public async Task<(bool Success, string Message, LoginCharacterInfo? Character)> CreateCharacterAsync(
        Guid accountId, string name, byte classId, CancellationToken cancellationToken)
    {
        if (!NamePattern().IsMatch(name))
        {
            return (false, "Nome inválido: use 4 a 10 letras/números, sem espaços ou símbolos.", null);
        }

        if (!Enum.IsDefined(typeof(CharacterClass), (int)classId))
        {
            return (false, "Classe inválida.", null);
        }

        var characterClass = (CharacterClass)classId;

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var accountCharacterCount = await db.Characters.CountAsync(c => c.AccountId == accountId, cancellationToken);
        if (accountCharacterCount >= MaxCharactersPerAccount)
        {
            return (false, $"Limite de {MaxCharactersPerAccount} personagens por conta atingido.", null);
        }

        // Decisão #81: MG e DL se liberam com um personagem de nível alto na conta.
        if (ClassUnlockRules.RequiredLevel(characterClass) is not null)
        {
            var highest = await db.Characters.Where(c => c.AccountId == accountId).Select(c => (int?)c.Level).MaxAsync(cancellationToken) ?? 0;
            if (ClassUnlockRules.Problem(characterClass, highest) is { } locked) return (false, locked, null);
        }

        var nameTaken = await db.Characters.AnyAsync(c => c.Name == name, cancellationToken);
        if (nameTaken)
        {
            return (false, "Esse nome de personagem já está em uso.", null);
        }

        var baseStats = ClassBaseStatsTable.Values[characterClass];
        var (startMap, startX, startY) = MapCatalog.RespawnPoint(StartMap(characterClass));

        var character = new Character
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Name = name,
            Class = characterClass,
            Level = 1,
            Experience = 0,
            Strength = baseStats.Strength,
            Agility = baseStats.Agility,
            Vitality = baseStats.Vitality,
            Energy = baseStats.Energy,
            Command = baseStats.Command,
            MapId = startMap,
            LearnedSkills = SkillLearningRules.StarterSkills(characterClass).ToList(), // decisão #79: o mago já sabe a Bola de Energia
            PositionX = startX,
            PositionY = startY,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        db.Characters.Add(character);

        // Kit inicial (decisões #63/#78): arma da classe e conjunto de couro já equipados, todos de nível 1.
        foreach (var (templateId, slot, quantity) in StarterKitFor(characterClass))
        {
            db.Items.Add(new Item
            {
                Id = Guid.NewGuid(),
                CharacterId = character.Id,
                TemplateId = templateId,
                EquippedSlot = slot,
                Quantity = quantity,
                CreatedAt = DateTimeOffset.UtcNow,
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        return (true, "Personagem criado com sucesso.", new LoginCharacterInfo(character.Name, classId, character.Level));
    }

    public async Task<(bool Success, string Message, CharacterStats? Stats)> GetStatsAsync(
        Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FindAsync([characterId], cancellationToken);
        return character is null
            ? (false, "Personagem não encontrado.", null)
            : (true, "OK", await ToStatsAsync(db, character, cancellationToken));
    }

    public async Task<(bool Success, string Message, CharacterStats? Stats)> AllocatePointsAsync(
        Guid characterId, byte attribute, int amount, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FindAsync([characterId], cancellationToken);
        if (character is null)
        {
            return (false, "Personagem não encontrado.", null);
        }

        var (success, message) = Enum.IsDefined(typeof(AttributeType), (int)attribute) && attribute != (byte)AttributeType.None
            ? LevelProgression.AllocatePoints(character, (AttributeType)attribute, amount)
            : (false, "Atributo inválido.");

        if (success)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return (success, message, await ToStatsAsync(db, character, cancellationToken));
    }

    private async Task<CharacterStats> ToStatsAsync(MuDbContext db, Character c, CancellationToken cancellationToken)
    {
        var equipped = await db.Items.Where(i => i.CharacterId == c.Id && i.EquippedSlot != null).ToListAsync(cancellationToken);
        return ToStats(c, PlayerGear.Of(equipped), InventoryRules.EquippedArmorDefense(equipped));
    }

    private CharacterStats ToStats(Character c, GearBonuses gear, int armorDefense)
    {
        var maxHp = PlayerGear.MaxHp(c, gear, activeBuffs); // decisão #85 (Fortaleza Maior) e #91 (HP +4% das peças)
        var maxMp = PlayerGear.MaxMp(c, gear);
        var maxAg = PlayerGear.MaxAg(c, gear); // decisão #105: pela fórmula da classe
        var maxSd = PlayerGear.MaxSd(c, gear, armorDefense);
        return new CharacterStats(
            c.Level, c.Experience, c.Level < LevelProgression.MaxLevel ? CombatFormulas.ExpNeeded(c.Level) : 0,
            c.Strength, c.Agility, c.Vitality, c.Energy, c.Command, c.FreePoints,
            CurrentHp: Math.Min(maxHp, healthRegistry.GetCurrentHp(c.Id, maxHp)), MaxHp: maxHp,
            CurrentMp: Math.Min(maxMp, manaRegistry.GetCurrentMana(c.Id, maxMp)), MaxMp: maxMp,
            CurrentAg: abilityGaugeRegistry.GetCurrentAg(c.Id, maxAg, c.Class, gear.AgRecovery), MaxAg: maxAg, // #107: recuperação de AG do Ancient
            LearnedSkills: SkillLearningRules.Format(c.LearnedSkills), QuestState: c.QuestState,
            PkLevel: c.PkLevel, PkSecondsLeft: c.PkSecondsLeft, // decisão #94
            CurrentSd: shieldRegistry.GetCurrentSd(c.Id, maxSd), MaxSd: maxSd); // decisão #105
    }
}
