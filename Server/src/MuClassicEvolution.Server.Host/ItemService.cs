using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="IItemService"/> — mochila 8×8 com posição e tamanho por item,
/// equipar/desequipar (com troca quando o espaço está ocupado), largar no chão e pegar do chão
/// (decisão #63, Era 2). O servidor é a autoridade: o cliente só pede, e toda regra de espaço,
/// requisito e distância é conferida aqui.
/// </summary>
public sealed class ItemService(IDbContextFactory<MuDbContext> dbContextFactory, GroundItemRegistry groundItems, CastleSiegeService siege,
    TradeService? trades = null) : IItemService
{
    private readonly Random _random = new();

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> GetInventoryAsync(
        Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        if (InventoryRules.PlaceUnplacedItems(items)) await db.SaveChangesAsync(cancellationToken);
        return (true, "Inventário carregado.", Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> MoveItemAsync(
        Guid characterId, Guid itemId, byte target, int x, int y, int equipmentSlot, CancellationToken cancellationToken)
    {
        if (trades?.IsOffered(itemId) == true) return (false, TradeRules.OfferedLock, InventorySnapshot.Empty); // decisão #110
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (success, message) = target switch
        {
            MoveItemRequestMessage.TargetGrid => InventoryRules.MoveToGrid(items, itemId, x, y),
            MoveItemRequestMessage.TargetEquipment => Enum.IsDefined(typeof(EquipmentSlot), equipmentSlot) && equipmentSlot != (int)EquipmentSlot.Consumable
                ? InventoryRules.Equip(character, items, itemId, (EquipmentSlot)equipmentSlot)
                : (false, "Espaço de equipamento inválido."),
            _ => (false, "Destino inválido."),
        };

        if (success) await db.SaveChangesAsync(cancellationToken);
        return (success, message, Snapshot(character, items));
    }

    public async Task<(bool Success, string Message)> EquipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        if (trades?.IsOffered(itemId) == true) return (false, TradeRules.OfferedLock); // decisão #110
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.");

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var item = items.Find(i => i.Id == itemId);
        if (item is null || !ItemCatalog.Templates.TryGetValue(item.TemplateId, out var template))
            return (false, "Item não encontrado no seu inventário.");

        // Duas armas (Diretor, 2026-12-09): "usar" a arma escolhe a mão (InventoryRules.DefaultSlotFor).
        var (success, message) = InventoryRules.Equip(character, items, itemId, InventoryRules.DefaultSlotFor(item, template, items, character.Class));
        if (success) await db.SaveChangesAsync(cancellationToken);
        return (success, message);
    }

    public async Task<(bool Success, string Message)> UnequipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.");
        if (item.EquippedSlot is null) return (false, "Esse item já não está equipado.");

        var (w, h) = InventoryRules.SizeOf(item);
        if (InventoryGrid.FindFreeSpot(InventoryRules.BagItems(items), w, h) is not { } spot)
            return (false, "Inventário cheio — libere espaço antes de desequipar.");

        (item.EquippedSlot, item.GridX, item.GridY) = (null, spot.X, spot.Y);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "Item desequipado.");
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> DropItemAsync(
        Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        if (trades?.IsOffered(itemId) == true) return (false, TradeRules.OfferedLock, InventorySnapshot.Empty); // decisão #110
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.", Snapshot(character, items));
        if (item.EquippedSlot is not null) return (false, "Desequipe o item antes de largar no chão.", Snapshot(character, items));

        groundItems.Drop(character.MapId, character.PositionX + _random.Next(-3, 4), character.PositionY + _random.Next(-3, 4),
            item.TemplateId, item.UpgradeLevel, item.IsExcellent, quantity: item.Quantity, options: item.Options, durability: item.Durability);
        db.Items.Remove(item);
        items.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"{InventoryRules.NameOf(item.TemplateId)} largado no chão.", Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> PickUpItemAsync(
        Guid characterId, Guid groundId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (taken, message, ground) = groundItems.TryTake(groundId, characterId, character.MapId, character.PositionX, character.PositionY);
        if (!taken || ground is null) return (false, message, Snapshot(character, items));
        if (ground.IsZen) return await PickUpZenAsync(db, character, items, ground);

        var template = ItemCatalog.Templates[ground.TemplateId];
        // Decisão #68: poção pega do chão completa pilhas que já existem na mochila.
        if (InventoryRules.PlanAdd(items, ground.TemplateId, ground.Quantity, ground.UpgradeLevel, ground.IsExcellent) is not { } plan)
        {
            groundItems.Restore(ground);
            return (false, "Inventário cheio — não cabe esse item.", Snapshot(character, items));
        }

        foreach (var created in InventoryRules.ApplyAdd(items, plan, characterId, ground.TemplateId, ground.UpgradeLevel, ground.IsExcellent, ground.Options, ground.Durability))
            db.Items.Add(created);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"Você pegou {template.Name}{(ground.Quantity > 1 ? $" ×{ground.Quantity}" : "")}{(ground.IsExcellent ? " (Excelente)" : "")}.", Snapshot(character, items));
    }

    /// <summary>
    /// Pilha de Zen pega (Diretor, 2026-12-09): já saiu do chão sob a trava do registro, então paga uma vez só; quem pega fica
    /// com tudo, com ou sem party. O crédito é uma soma no banco numa instrução só (Zen = Zen + pilha), sem regravar o valor
    /// lido antes, para não apagar uma compra ou troca ao mesmo tempo. Não usa o cancelamento da conexão (revisão de QA): um
    /// cancelamento que chegasse depois de o banco gravar devolveria ao chão uma pilha já paga. A pilha só volta ao chão
    /// se a gravação NÃO foi confirmada.
    /// </summary>
    private async Task<(bool Success, string Message, InventorySnapshot Inventory)> PickUpZenAsync(MuDbContext db, Character character,
        List<Item> items, GroundItem pile)
    {
        var committed = false;
        try
        {
            var updated = await db.Characters.Where(c => c.Id == character.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(c => c.Zen, c => c.Zen + pile.Zen), CancellationToken.None);
            if (updated == 0) throw new InvalidOperationException("Personagem sumiu do banco ao pegar Zen.");
            committed = true;
        }
        catch when (!committed)
        {
            groundItems.Restore(pile);
            throw;
        }

        character.Zen = await db.Characters.Where(c => c.Id == character.Id).Select(c => c.Zen).FirstAsync(CancellationToken.None); // só para a resposta
        return (true, $"Você pegou {ItemCatalog.ZenName(pile.Zen)}.", Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> ApplyJewelAsync(
        Guid characterId, Guid jewelId, Guid targetId, CancellationToken cancellationToken)
    {
        if (trades is not null && (trades.IsOffered(jewelId) || trades.IsOffered(targetId))) return (false, TradeRules.OfferedLock, InventorySnapshot.Empty); // #110
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (success, message, _, consumed) = InventoryRules.ApplyJewel(items, jewelId, targetId, _random);
        if (success)
        {
            if (consumed is not null) db.Items.Remove(consumed);
            await db.SaveChangesAsync(cancellationToken);
        }
        return (success, message, Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> ChaosMixAsync(
        Guid characterId, int npcId, IReadOnlyList<Guid> itemIds, CancellationToken cancellationToken)
    {
        if (trades is not null && itemIds.Any(trades.IsOffered)) return (false, TradeRules.OfferedLock, InventorySnapshot.Empty); // decisão #110
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.ChaosMachine)
            return (false, "Esse NPC não tem máquina do Caos.", Snapshot(character, items));
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto do {npc.Name}.", Snapshot(character, items));

        var (castle, tax) = await siege.TaxAsync(db, chaos: true, cancellationToken); // decisão #104
        var result = InventoryRules.ChaosMix(character, items, itemIds, _random, tax);
        if (castle is not null) castle.Treasury += result.TaxPaid;
        if (result.Success)
        {
            db.Items.RemoveRange(result.Removed);
            db.Items.AddRange(result.Created);
            await db.SaveChangesAsync(cancellationToken);
        }
        return (result.Success, result.Message, Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, IReadOnlyList<GroundItemInfo> Items)> GetGroundItemsAsync(
        Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", Array.Empty<GroundItemInfo>());

        // Só o que está perto (o raio dos monstros, #118) e no máximo as 300 entradas mais próximas: o pacote cabe nos 65.535 bytes.
        // A pilha de Zen vai com o modelo -1, o nome "1.234 Zen" e a quantia na quantidade (sem opcode novo).
        var list = groundItems.ListNear(character.MapId, character.PositionX, character.PositionY)
            .Where(g => g.IsZen || ItemCatalog.Templates.ContainsKey(g.TemplateId))
            .Select(g => g.IsZen
                ? new GroundItemInfo(g.GroundId, ItemCatalog.ZenTemplateId, ItemCatalog.ZenName(g.Zen), 0, false, g.X, g.Y, 0, g.Quantity)
                : new GroundItemInfo(g.GroundId, g.TemplateId, AncientRules.Name(ItemCatalog.Templates[g.TemplateId].Name, g.Options), g.UpgradeLevel, g.IsExcellent,
                    g.X, g.Y, (int)ItemCatalog.Templates[g.TemplateId].Slot, g.Quantity))
            .ToList();
        return (true, "OK", list);
    }

    private static readonly Random PetRandom = new();

    /// <summary>Decisão #82 — Treinador (perto dele): criar o corvo/cavalo ou curar os pets.</summary>
    /// <summary>
    /// Decisão #89 — conserto: no NPC que vende equipamento (perto dele) ou na mochila (2,5× mais caro). Um item ou,
    /// com itemId vazio, todos os equipados (para no primeiro que o Zen não paga, como no original).
    /// </summary>
    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> RepairAsync(Guid characterId, int npcId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var atNpc = npcId != 0;
        if (atNpc)
        {
            if (!DurabilityRules.RepairNpcs.Contains(npcId) || !ShopCatalog.Npcs.TryGetValue(npcId, out var npc))
                return (false, "Esse NPC não conserta itens.", Snapshot(character, items));
            if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
                return (false, $"Chegue mais perto de {npc.Name}.", Snapshot(character, items));
        }

        var targets = itemId == Guid.Empty
            ? items.Where(i => i.EquippedSlot is not null && DurabilityRules.Current(i) < DurabilityRules.Max(i)).ToList()
            : items.Where(i => i.Id == itemId && DurabilityRules.Current(i) < DurabilityRules.Max(i)).ToList();
        if (targets.Count == 0) return (false, "Nada pra consertar.", Snapshot(character, items));

        long spent = 0;
        var repaired = 0;
        foreach (var item in targets)
        {
            var price = DurabilityRules.RepairPrice(item, atNpc);
            if (character.Zen < price) break;
            character.Zen -= price;
            spent += price;
            item.Durability = DurabilityRules.Max(item);
            repaired++;
        }
        if (repaired == 0) return (false, $"Zen insuficiente pro conserto ({DurabilityRules.RepairPrice(targets[0], atNpc):N0}).", Snapshot(character, items));
        await db.SaveChangesAsync(cancellationToken);
        var note = repaired < targets.Count ? $" Faltou Zen pra {targets.Count - repaired}." : "";
        return (true, $"Consertado{(repaired > 1 ? $"s {repaired} itens" : "")} por {spent:N0} Zen.{note}", Snapshot(character, items));
    }

    /// <summary>
    /// Decisão #87 — missões de classe: aceitar paga o Zen e liga a missão (o item passa a poder cair); entregar tira o
    /// item da mochila e dá a recompensa (pontos, 2ª classe, Status de Herói, Flecha Infinita da Muse Elf, Combo).
    /// </summary>
    /// <summary>Decisão #115: entrega todas as Renas da mochila ao Golden Archer; a cada 10, um prêmio sorteado (próprio).</summary>
    private async Task<(bool, string, InventorySnapshot)> RegisterRenasAsync(MuDbContext db, Character character, List<Item> items, CancellationToken cancellationToken)
    {
        var archer = ShopCatalog.Npcs[InvasionRules.GoldenArcherNpcId];
        if (!ShopCatalog.IsNear(archer, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto do {archer.Name}.", Snapshot(character, items));
        var renas = items.Where(i => i.TemplateId == InvasionRules.Rena && i.EquippedSlot is null).ToList();
        var count = renas.Sum(i => i.Quantity);
        if (count == 0)
            return (true, $"{archer.Name}: traga Renas — os monstros dourados das invasões deixam cair. Você já entregou {character.RenasRegistered} (a cada {InvasionRules.RenasPerPrize}, um prêmio).", Snapshot(character, items));
        foreach (var r in renas) { db.Items.Remove(r); items.Remove(r); }
        var before = character.RenasRegistered;
        character.RenasRegistered += count;
        var prizes = new List<string>();
        for (var i = 0; i < InvasionRules.PrizesFor(before, character.RenasRegistered); i++)
        {
            var prizeId = InvasionRules.ArcherPrizes[_random.Next(InvasionRules.ArcherPrizes.Length)];
            if (InventoryGrid.FindFreeSpot(InventoryRules.BagItems(items), 1, 1) is not { } spot)
            {
                groundItems.Drop(character.MapId, character.PositionX, character.PositionY, prizeId, 0, false, reservedFor: character.Id); // sem espaço: no chão
            }
            else
            {
                var created = new Item { Id = Guid.NewGuid(), CharacterId = character.Id, TemplateId = prizeId, GridX = spot.X, GridY = spot.Y, Quantity = 1, CreatedAt = DateTimeOffset.UtcNow };
                db.Items.Add(created);
                items.Add(created);
            }
            prizes.Add(ItemCatalog.Templates[prizeId].Name);
        }
        await db.SaveChangesAsync(cancellationToken);
        var total = $"{count} Rena(s) entregue(s) — total {character.RenasRegistered}.";
        return (true, prizes.Count > 0 ? $"{archer.Name}: {total} Prêmio: {string.Join(", ", prizes)}!" : $"{archer.Name}: {total} Faltam {InvasionRules.RenasPerPrize - character.RenasRegistered % InvasionRules.RenasPerPrize} pro próximo prêmio.",
            Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> QuestAsync(Guid characterId, int npcId, byte action, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        if (npcId == InvasionRules.GoldenArcherNpcId) return await RegisterRenasAsync(db, character, items, cancellationToken); // decisão #115
        if (npcId is not (QuestRules.SebinaNpcId or QuestRules.MarlonNpcId) || !ShopCatalog.Npcs.TryGetValue(npcId, out var npc))
            return (false, "Esse NPC não dá missão.", Snapshot(character, items));
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto de {npc.Name}.", Snapshot(character, items));

        if (action == QuestRequestMessage.Accept)
        {
            if (QuestRules.AcceptProblem(character.Class, character.Level, character.Zen, character.QuestState, npcId) is { } problem)
                return (false, problem, Snapshot(character, items));
            var accepted = QuestRules.Next(character.Class, character.QuestState)!.Value;
            character.Zen -= accepted.Zen;
            character.QuestState += 1;
            await db.SaveChangesAsync(cancellationToken);
            return (true, $"Missão \"{accepted.Name}\" aceita: traga {ItemCatalog.Templates[QuestRules.ItemFor(accepted, character.Class)].Name}.", Snapshot(character, items));
        }

        if (QuestRules.Next(character.Class, character.QuestState) is not { } quest)
            return (false, QuestRules.Describe(character.Class, character.QuestState, npcId), Snapshot(character, items));
        if (quest.NpcId != npcId || !QuestRules.Active(character.QuestState))
            return (false, quest.NpcId != npcId ? QuestRules.Describe(character.Class, character.QuestState, npcId) : "Aceite a missão primeiro.", Snapshot(character, items));
        var itemId = QuestRules.ItemFor(quest, character.Class);
        var item = items.Find(i => i.TemplateId == itemId && i.EquippedSlot is null);
        if (item is null) return (false, $"Traga {ItemCatalog.Templates[itemId].Name}.", Snapshot(character, items));
        if (item.Quantity > 1) item.Quantity--;
        else
        {
            db.Items.Remove(item);
            items.Remove(item);
        }

        character.QuestState = (QuestRules.Completed(character.QuestState) + 1) * 2;
        var reward = quest.Index switch
        {
            0 => "+10 pontos.",
            1 => $"+10 pontos. Agora você é {QuestRules.EvolvedName(character.Class, character.QuestState)}!",
            2 => "+1 ponto por nível depois do 220." + (character.Class == CharacterClass.FairyElf ? " Você aprendeu a Flecha Infinita!" : ""),
            _ => "Você aprendeu o Combo!",
        };
        if (quest.Index <= 1) character.FreePoints += 10;
        if (quest.Index == 2 && character.Class == CharacterClass.FairyElf && !character.LearnedSkills.Contains(QuestRules.InfinityArrow))
            character.LearnedSkills = [.. character.LearnedSkills, QuestRules.InfinityArrow];
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"Missão \"{quest.Name}\" concluída! {reward}", Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> TrainerAsync(Guid characterId, int npcId, byte action, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        if (npcId != PetRules.TrainerNpcId || !ShopCatalog.Npcs.TryGetValue(npcId, out var npc))
            return (false, "Só o Treinador cuida dos pets.", Snapshot(character, items));
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto do {npc.Name}.", Snapshot(character, items));

        if (action == TrainerRequestMessage.Heal)
        {
            var (healed, message) = InventoryRules.HealPets(character, items);
            if (healed) await db.SaveChangesAsync(cancellationToken);
            return (healed, message, Snapshot(character, items));
        }

        var recipe = action switch
        {
            TrainerRequestMessage.CraftRaven => PetRules.RavenRecipe,
            TrainerRequestMessage.CraftHorse => PetRules.HorseRecipe,
            _ => (PetRules.PetRecipe?)null,
        };
        if (recipe is not { } r) return (false, "Ação do Treinador inválida.", Snapshot(character, items));
        PetRules.PetRecipe chosen = r;
        InventoryRules.PetCraftResult result;
        lock (PetRandom) result = InventoryRules.CraftPet(character, items, chosen, PetRandom);
        if (result.Removed.Count > 0 || result.Created is not null)
        {
            db.Items.RemoveRange(result.Removed);
            if (result.Created is { } created) db.Items.Add(created);
            await db.SaveChangesAsync(cancellationToken);
        }
        return (result.Success, result.Message, Snapshot(character, items));
    }

    public static InventorySnapshot Snapshot(Character character, IEnumerable<Item> items) => new(
        character.Zen,
        items.Where(i => i.EquippedSlot is not null || (i.GridX is not null && i.GridY is not null)).Select(ToInfo).ToList());

    public static InventoryItemInfo ToInfo(Item i)
    {
        if (!ItemCatalog.Templates.TryGetValue(i.TemplateId, out var t))
            return new InventoryItemInfo(i.Id, i.TemplateId, "Item desconhecido", i.UpgradeLevel, i.IsExcellent, (int?)i.EquippedSlot ?? 0, i.GridX ?? -1, i.GridY ?? -1);

        var (w, h) = ItemCatalog.SizeOf(t);
        var hasDamage = t.MaxDamage > 0;
        var options = ItemOptions.Effective(i.Options, i.IsExcellent); // decisão #90
        var life = ItemOptions.LifeBonus(options);
        return new InventoryItemInfo(
            i.Id, i.TemplateId, AncientRules.Name(t.Name, i.Options), i.UpgradeLevel, i.IsExcellent, (int?)i.EquippedSlot ?? 0, // #93: nome do set Ancient
            i.GridX ?? -1, i.GridY ?? -1, w, h, (int)t.Slot,
            hasDamage ? t.MinDamage + i.UpgradeLevel * ItemCatalog.DamageBonusPerUpgrade + life : 0,
            hasDamage ? t.MaxDamage + i.UpgradeLevel * ItemCatalog.DamageBonusPerUpgrade + life : 0,
            t.BaseDefense > 0 ? ItemCatalog.EffectiveDefense(t, i.UpgradeLevel) + life : 0,
            t.LevelRequirement, (int)t.RequiredAttribute, t.RequiredAttributeAmount, Math.Max(1, i.Quantity),
            i.PetLevel, i.PetExperience, i.PetLife,
            DurabilityRules.Current(i), DurabilityRules.Max(i), options); // decisão #89/#90
    }
}
