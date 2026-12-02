using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// O que os itens equipados dão ao personagem (decisão #91): as opções Excelentes e a Sorte (<see cref="ItemOptions.Gear"/>)
/// e o HP/MP máximo com elas (e com a Fortaleza Maior do DK). Item quebrado não conta.
/// </summary>
public static class PlayerGear
{
    public static GearBonuses Of(IEnumerable<Item> items) => ItemOptions.Gear(items
        .Where(i => i.EquippedSlot != null)
        .Select(i => new GearPiece(i.TemplateId, i.Options, i.IsExcellent, DurabilityRules.Max(i) > 0 && DurabilityRules.Current(i) <= 0, i.UpgradeLevel)));

    public static async Task<GearBonuses> LoadAsync(MuDbContext db, Guid characterId, CancellationToken cancellationToken) =>
        Of(await db.Items.Where(i => i.CharacterId == characterId && i.EquippedSlot != null).ToListAsync(cancellationToken));

    /// <summary>Carrega e guarda no personagem (decisão #93: os atributos "Total" passam a somar os bônus Ancient).</summary>
    public static async Task<GearBonuses> LoadAsync(MuDbContext db, Character character, CancellationToken cancellationToken) =>
        character.Gear = await LoadAsync(db, character.Id, cancellationToken);

    /// <summary>HP máximo com a Fortaleza Maior (decisão #85), o "HP máximo +4%" das peças e a Vitalidade/HP dos itens Ancient (#93).</summary>
    public static int MaxHp(Character c, GearBonuses gear, ActiveBuffRegistry buffs) =>
        ClassicSkills.WithHpBonus(CombatFormulas.CharacterMaxHp(c.Class, c.Level, c.Vitality + gear.Vitality),
            buffs.GetMagnitude(c.Id, BuffEffectType.MaxHpPercent) + gear.HpPercent) + gear.HpFlat;

    /// <summary>Decisão #105: SD máximo (atributos com os itens, defesa com as peças e o nível).</summary>
    public static int MaxSd(Character c, GearBonuses gear, int armorDefense) =>
        VitalsRules.MaxSd(c.Class, c.Level, c.Strength + gear.Strength, c.Agility + gear.Agility, c.Vitality + gear.Vitality,
            c.Energy + gear.Energy, c.Command + gear.Command,
            CombatFormulas.CharacterPhysicalDefense(c.Class, c.Agility + gear.Agility, armorDefense + ItemOptions.ExtraDefense(armorDefense, gear)));

    /// <summary>Decisão #105: AG máxima pela fórmula da classe (com os atributos dos itens).</summary>
    public static int MaxAg(Character c, GearBonuses gear) =>
        VitalsRules.MaxAg(c.Class, c.Strength + gear.Strength, c.Agility + gear.Agility, c.Vitality + gear.Vitality, c.Energy + gear.Energy, c.Command + gear.Command)
        + gear.AgMax; // decisão #107: "AG máximo +N" do Ancient

    /// <summary>MP máximo com o "MP máximo +4%" das peças e a Energia/MP dos itens Ancient (#93).</summary>
    public static int MaxMp(Character c, GearBonuses gear) =>
        (int)(CombatFormulas.MP(c.Class, c.Level, c.Energy + gear.Energy) * (1 + gear.MpPercent)) + gear.MpFlat;
}
