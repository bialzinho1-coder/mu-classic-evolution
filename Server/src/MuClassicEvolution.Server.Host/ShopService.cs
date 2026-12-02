using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Lojas de NPC e consumíveis (decisão #68, Era 5a). Comprar e vender exigem estar perto do NPC
/// (<see cref="ShopCatalog.InteractRange"/>); a compra é tudo-ou-nada (Zen e espaço conferidos
/// antes de mexer em qualquer coisa); vender paga 1/3 do preço. Usar poção cura pelo
/// <see cref="PlayerHealthRegistry"/>/<see cref="ManaRegistry"/>; o Pergaminho de Retorno leva pra
/// praça da cidade, como a morte, mas sem perder nada.
/// </summary>
public sealed class ShopService(
    IDbContextFactory<MuDbContext> dbContextFactory, PlayerHealthRegistry health, ManaRegistry mana, MonsterWorld monsterWorld,
    ActiveBuffRegistry activeBuffs, CastleSiegeService siege, ShieldRegistry shield, TradeService? trades = null,
    ActiveControlRegistry? controls = null) : IShopService
{
    public const int MaxBuyQuantity = ConsumableCatalog.MaxStack;
    private readonly Random _random = new(); // decisão #110: frutas

    public async Task<(bool Success, string Message, List<ShopItemInfo> Items)> GetShopAsync(Guid characterId, int npcId, CancellationToken cancellationToken)
    {
        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Shop)
            return (false, "Esse NPC não tem loja.", new List<ShopItemInfo>());

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var (_, tax) = await siege.TaxAsync(db, chaos: false, cancellationToken); // decisão #104: preço com a taxa do castelo
        var items = npc.Stock
            .Where(ItemCatalog.Templates.ContainsKey)
            .Select(id => new ShopItemInfo(ItemService.ToInfo(new Item { Id = Guid.Empty, TemplateId = id }), CastleSiegeRules.WithTax(ShopCatalog.PriceOf(id), tax)))
            .ToList();
        return (true, $"{npc.Name}, {npc.Title}{(tax > 0 ? $" · taxa do castelo {tax}%" : "")}", items);
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> BuyAsync(
        Guid characterId, int npcId, int templateId, int quantity, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var snapshot = () => ItemService.Snapshot(character, items);

        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Shop || !npc.Stock.Contains(templateId))
            return (false, "Esse item não está à venda aqui.", snapshot());
        if (PkRules.IsOutlaw(character.PkLevel)) return (false, $"{npc.Name} não negocia com assassinos.", snapshot()); // decisão #94
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto de {npc.Name}.", snapshot());

        quantity = Math.Clamp(quantity, 1, ConsumableCatalog.MaxStackOf(templateId));
        var (castle, tax) = await siege.TaxAsync(db, chaos: false, cancellationToken); // decisão #104
        var cost = CastleSiegeRules.WithTax(ShopCatalog.PriceOf(templateId), tax) * quantity;
        if (character.Zen < cost) return (false, $"Zen insuficiente: custa {cost:N0}.", snapshot());

        if (InventoryRules.PlanAdd(items, templateId, quantity) is not { } plan)
            return (false, "Sem espaço na mochila.", snapshot());

        character.Zen -= cost;
        if (castle is not null) castle.Treasury += CastleSiegeRules.Tax(ShopCatalog.PriceOf(templateId), tax) * quantity; // a taxa vai pro cofre
        foreach (var created in InventoryRules.ApplyAdd(items, plan, characterId, templateId)) db.Items.Add(created);
        await db.SaveChangesAsync(cancellationToken);
        var name = ItemCatalog.Templates[templateId].Name;
        return (true, $"Comprou {(quantity > 1 ? $"{quantity}× " : "")}{name} por {cost:N0} Zen.", snapshot());
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> SellAsync(
        Guid characterId, int npcId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);
        if (trades?.IsOffered(itemId) == true) return (false, TradeRules.OfferedLock, InventorySnapshot.Empty); // decisão #110: está na troca
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);

        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Shop)
            return (false, "Esse NPC não compra itens.", ItemService.Snapshot(character, items));
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto de {npc.Name}.", ItemService.Snapshot(character, items));

        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.", ItemService.Snapshot(character, items));
        if (item.EquippedSlot is not null) return (false, "Desequipe o item antes de vender.", ItemService.Snapshot(character, items));

        var price = ShopCatalog.SellPriceOf(item.TemplateId, item.UpgradeLevel, item.IsExcellent, item.Quantity);
        character.Zen += price;
        db.Items.Remove(item);
        items.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"Vendeu {InventoryRules.NameOf(item.TemplateId)}{(item.Quantity > 1 ? $" ×{item.Quantity}" : "")} por {price:N0} Zen.", ItemService.Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> UseItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);

        var item = items.Find(i => i.Id == itemId);
        if (item is null || !ConsumableCatalog.Definitions.TryGetValue(item.TemplateId, out var effect))
            return (false, "Esse item não pode ser usado.", ItemService.Snapshot(character, items));
        if (trades?.IsOffered(itemId) == true) return (false, TradeRules.OfferedLock, ItemService.Snapshot(character, items)); // decisão #110

        string message;
        switch (effect.Effect)
        {
            case ConsumableEffect.HealHpPercent:
            {
                var maxHp = PlayerGear.MaxHp(character, PlayerGear.Of(items), activeBuffs); // decisão #85/#91
                var before = health.GetCurrentHp(characterId, maxHp);
                if (before >= maxHp) return (false, "Seu HP já está cheio.", ItemService.Snapshot(character, items));
                var after = health.Heal(characterId, maxHp, (int)Math.Ceiling(maxHp * effect.Amount));
                message = $"+{after - before} HP";
                break;
            }
            case ConsumableEffect.HealMpPercent:
            {
                var maxMp = PlayerGear.MaxMp(character, PlayerGear.Of(items)); // decisão #91
                var before = mana.GetCurrentMana(characterId, maxMp);
                if (before >= maxMp) return (false, "Seu MP já está cheio.", ItemService.Snapshot(character, items));
                mana.Restore(characterId, maxMp, (int)Math.Ceiling(maxMp * effect.Amount));
                message = $"+{mana.GetCurrentMana(characterId, maxMp) - before} MP";
                break;
            }
            case ConsumableEffect.HealSdPercent: // decisão #105
            {
                var equipped = items.Where(i => i.EquippedSlot != null).ToList();
                var maxSd = PlayerGear.MaxSd(character, PlayerGear.Of(equipped), InventoryRules.EquippedArmorDefense(equipped));
                var before = shield.GetCurrentSd(characterId, maxSd);
                if (before >= maxSd) return (false, "Seu SD já está cheio.", ItemService.Snapshot(character, items));
                var after = shield.Restore(characterId, maxSd, (int)Math.Ceiling(maxSd * effect.Amount));
                message = $"+{after - before} SD";
                break;
            }
            case ConsumableEffect.ReturnToTown:
            {
                var (mapId, x, y) = MapCatalog.RespawnPoint(character.MapId);
                (character.MapId, character.PositionX, character.PositionY) = (mapId, x, y);
                monsterWorld.Relocate(characterId, mapId, x, y);
                message = "Você voltou pra praça da cidade.";
                break;
            }
            case ConsumableEffect.LearnSkill: // decisão #79: pergaminho do mago / orbe da elfa
            {
                var skillId = (int)effect.Amount;
                if (SkillLearningRules.LearnProblem(character.Class, character.Level, character.Strength, character.Agility,
                        character.Vitality, character.Energy, character.LearnedSkills, skillId) is { } problem)
                    return (false, problem, ItemService.Snapshot(character, items));
                character.LearnedSkills = [.. character.LearnedSkills, skillId];
                message = $"Você aprendeu {SkillLearningRules.SkillName(skillId)}!";
                break;
            }
            case ConsumableEffect.Antidote: // decisão #114: tira o veneno ou o gelo
            {
                var cured = monsterWorld.CurePoison(characterId) | (controls?.ClearIce(characterId) == true);
                if (!cured) return (false, "Você não está envenenado nem gelado.", ItemService.Snapshot(character, items));
                message = "O Antídoto fez efeito.";
                break;
            }
            case ConsumableEffect.OpenBox: // decisão #115: Caixa da Sorte / de Kundun
            {
                var (zen, prize, excellent) = InvasionRules.OpenBox(item.TemplateId, item.UpgradeLevel, _random);
                var boxName = item.TemplateId == InvasionRules.BoxOfKundun ? $"Caixa de Kundun +{item.UpgradeLevel}" : "Caixa da Sorte";
                var parts = new List<string>();
                if (prize is { } prizeId)
                {
                    var (pw, ph) = ItemCatalog.SizeOf(ItemCatalog.Templates[prizeId]);
                    var bag = InventoryRules.BagItems(items.Where(i => i.Id != item.Id || item.Quantity > 1));
                    if (InventoryGrid.FindFreeSpot(bag, pw, ph) is not { } spot)
                        return (false, $"Abra espaço na mochila antes de abrir a {boxName}.", ItemService.Snapshot(character, items));
                    var created = new Item
                    {
                        Id = Guid.NewGuid(), CharacterId = character.Id, TemplateId = prizeId, GridX = spot.X, GridY = spot.Y, Quantity = 1,
                        CreatedAt = DateTimeOffset.UtcNow, IsExcellent = excellent, Options = ItemOptions.RollDrop(prizeId, excellent, _random),
                    };
                    db.Items.Add(created);
                    items.Add(created);
                    parts.Add(AncientRules.Name(ItemCatalog.Templates[prizeId].Name, created.Options) + (excellent ? " (Excelente)" : ""));
                }
                if (zen > 0)
                {
                    character.Zen += zen;
                    parts.Add($"{zen:N0} Zen");
                }
                message = $"{boxName}: {string.Join(" e ", parts)}!";
                break;
            }
            case ConsumableEffect.Ale: // decisão #114: Cerveja — ataque mais rápido por 60 s
                activeBuffs.Apply(characterId, item.TemplateId, BuffEffectType.AttackCooldownReductionPercent, effect.Amount, 60);
                message = "Cerveja! Ataque mais rápido por 60 s.";
                break;
            case ConsumableEffect.StatFruit: // decisão #110
            {
                var fruit = (int)effect.Amount;
                if (FruitRules.Problem(character.Class, character.Level, character.UsedFruitPoints, fruit, items.Any(i => i.EquippedSlot is not null)) is { } problem)
                    return (false, problem, ItemService.Snapshot(character, items));
                var gained = FruitRules.Eat(character, fruit, _random);
                var max = FruitRules.MaxPoints(character.Class, character.Level);
                message = gained > 0
                    ? $"{FruitRules.StatName(fruit)} +{gained}! (frutas: {character.UsedFruitPoints}/{max} pontos)"
                    : $"A fruta não fez efeito. (frutas: {character.UsedFruitPoints}/{max} pontos)";
                break;
            }
            default:
                return (false, "Esse item não pode ser usado.", ItemService.Snapshot(character, items));
        }

        item.Quantity--;
        if (item.Quantity <= 0)
        {
            db.Items.Remove(item);
            items.Remove(item);
        }
        await db.SaveChangesAsync(cancellationToken);
        return (true, message, ItemService.Snapshot(character, items));
    }
}
