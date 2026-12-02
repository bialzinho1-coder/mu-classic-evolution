namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Regras de mochila e equipamento (decisão #63, Era 2), sem banco: operam na lista de itens já
/// carregada do personagem e só mudam os objetos em memória — quem chama decide se salva.
/// Separadas do ItemService pra serem testadas direto.
/// </summary>
public static class InventoryRules
{
    /// <summary>Move um item pra célula (x, y) da mochila — vale tanto pra reorganizar quanto pra desequipar.</summary>
    public static (bool Success, string Message) MoveToGrid(List<Item> items, Guid itemId, int x, int y)
    {
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.");

        var (w, h) = SizeOf(item);
        if (!InventoryGrid.Fits(BagItems(items), w, h, x, y, item.Id))
            return (false, "O item não cabe nesse lugar da mochila.");

        var wasEquipped = item.EquippedSlot is not null;
        (item.EquippedSlot, item.GridX, item.GridY) = (null, x, y);
        return (true, wasEquipped ? $"Desequipou: {NameOf(item.TemplateId)}." : "Item movido.");
    }

    /// <summary>
    /// Equipa no espaço pedido. Se o espaço estiver ocupado, troca: a peça que sai vai pro lugar que
    /// o item novo deixou na mochila (ou pro primeiro livre); entre dois espaços (anéis), as peças
    /// trocam de espaço.
    /// </summary>
    public static (bool Success, string Message) Equip(Character character, List<Item> items, Guid itemId, EquipmentSlot slot)
    {
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.");
        if (!ItemCatalog.Templates.TryGetValue(item.TemplateId, out var template)) return (false, "Item com template desconhecido.");
        if (template.Slot == EquipmentSlot.Consumable) return (false, "Esse item é consumível — não pode ser equipado.");
        if (!ItemCatalog.FitsEquipmentSlot(template, slot)) return (false, "Esse item não vai nesse espaço de equipamento.");
        if (RequirementError(character, template) is { } error) return (false, error);
        if (PetProblem(character, item) is { } petError) return (false, petError);
        if (TwoHandProblem(items, item, template, slot) is { } handError) return (false, handError); // decisão #107
        if (item.EquippedSlot == slot) return (true, $"Já está equipado: {template.Name}.");

        var occupant = items.Find(i => i.EquippedSlot == slot && i.Id != item.Id);
        if (occupant is not null)
        {
            if (item.EquippedSlot is { } fromSlot)
            {
                if (!ItemCatalog.FitsEquipmentSlot(ItemCatalog.Templates[occupant.TemplateId], fromSlot))
                    return (false, "Desequipe a peça atual antes.");
                occupant.EquippedSlot = fromSlot;
            }
            else
            {
                var (ow, oh) = SizeOf(occupant);
                var bagWithoutItem = BagItems(items).Where(g => g.Id != item.Id).ToList();
                (int X, int Y)? spot = item.GridX is { } gx && item.GridY is { } gy && InventoryGrid.Fits(bagWithoutItem, ow, oh, gx, gy)
                    ? (gx, gy)
                    : InventoryGrid.FindFreeSpot(bagWithoutItem, ow, oh);
                if (spot is not { } s) return (false, "Sem espaço na mochila pra guardar a peça que você está trocando.");
                (occupant.EquippedSlot, occupant.GridX, occupant.GridY) = (null, s.X, s.Y);
            }
        }

        (item.EquippedSlot, item.GridX, item.GridY) = (slot, null, null);
        return (true, $"Equipou: {template.Name}.");
    }

    /// <summary>Decisão #107: arma de duas mãos não vai com escudo (e vice-versa).</summary>
    public static string? TwoHandProblem(List<Item> items, Item item, ItemTemplate template, EquipmentSlot slot)
    {
        if (slot == EquipmentSlot.WeaponRight && ItemCatalog.IsTwoHanded(template.TemplateId)
            && items.Any(i => i.Id != item.Id && i.EquippedSlot == EquipmentSlot.WeaponLeft && ShieldRules.IsShield(i.TemplateId)))
            return $"{template.Name} usa as duas mãos: tire o escudo antes.";
        if (slot == EquipmentSlot.WeaponLeft && ShieldRules.IsShield(template.TemplateId)
            && items.Find(i => i.Id != item.Id && i.EquippedSlot == EquipmentSlot.WeaponRight) is { } weapon && ItemCatalog.IsTwoHanded(weapon.TemplateId))
            return $"{ItemCatalog.Templates[weapon.TemplateId].Name} usa as duas mãos: não dá pra usar escudo junto.";
        return null;
    }

    public static string? RequirementError(Character character, ItemTemplate template)
    {
        if (character.Level < template.LevelRequirement) return $"Requer nível {template.LevelRequirement} para equipar.";
        // Decisão #85: pergaminho/orbe que ensina uma habilidade que a classe pode usar (o MG usa os do mago e do DK) não é exclusivo.
        // Decisão #92: asas e escudos que mais de uma classe usa (ItemClassRules).
        if (ItemClassRules.Problem(template, character.Class) is { } classProblem
            && !(SkillLearningRules.SkillTaughtBy(template.TemplateId) is { } taught && SkillCatalog.Templates.TryGetValue(taught, out var skill) && ClassicSkills.UsableBy(skill, character.Class)))
            return classProblem;
        if (template.Slot == EquipmentSlot.Helm && !ArmorSetRules.UsesHelm(character.Class)) return "O Magic Gladiator não usa elmo."; // decisão #81
        if (template.RequiredAttribute == AttributeType.None) return null;

        var value = template.RequiredAttribute switch
        {
            AttributeType.Strength => character.Strength,
            AttributeType.Agility => character.Agility,
            AttributeType.Vitality => character.Vitality,
            AttributeType.Energy => character.Energy,
            _ => int.MaxValue,
        };
        return value < template.RequiredAttributeAmount
            ? $"Requer {template.RequiredAttributeAmount} de {AttributeName(template.RequiredAttribute)} para equipar."
            : null;
    }

    public static string AttributeName(AttributeType attribute) => attribute switch
    {
        AttributeType.Strength => "Força",
        AttributeType.Agility => "Agilidade",
        AttributeType.Vitality => "Vitalidade",
        AttributeType.Energy => "Energia",
        _ => attribute.ToString(),
    };

    /// <summary>Espaço padrão de um item (anel: o esquerdo, ou o direito se o esquerdo já estiver ocupado).</summary>
    public static EquipmentSlot DefaultSlotFor(ItemTemplate template, List<Item> items)
    {
        if (template.Slot is not (EquipmentSlot.RingLeft or EquipmentSlot.RingRight)) return template.Slot;
        return items.Exists(i => i.EquippedSlot == EquipmentSlot.RingLeft) ? EquipmentSlot.RingRight : EquipmentSlot.RingLeft;
    }

    /// <summary>Itens sem lugar na mochila (de antes da Era 2) vão pro primeiro espaço livre. Devolve se mudou algo.</summary>
    public static bool PlaceUnplacedItems(List<Item> items)
    {
        var changed = false;
        foreach (var item in items.Where(i => i.EquippedSlot is null && (i.GridX is null || i.GridY is null)).ToList())
        {
            var (w, h) = SizeOf(item);
            if (InventoryGrid.FindFreeSpot(BagItems(items), w, h) is not { } spot) continue; // sem espaço: fica de fora até liberar
            (item.GridX, item.GridY) = (spot.X, spot.Y);
            changed = true;
        }
        return changed;
    }

    /// <summary>
    /// Defesa vinda do equipamento, como a <c>EventService</c> já fazia no PvP: soma das peças
    /// equipadas, menos a arma. Desde a decisão #92 o escudo também conta, como no original (antes só ia pro Shield Defense).
    /// </summary>
    public static int EquippedArmorDefense(IEnumerable<Item> items) => items
        .Where(i => i.EquippedSlot is not null and not EquipmentSlot.WeaponRight)
        .Sum(i => ItemCatalog.Templates.TryGetValue(i.TemplateId, out var t) ? DurabilityRules.Defense(t, i) : 0); // decisão #89: com a durabilidade

    /// <summary>Onde colocar itens que entram na mochila (comprados ou pegos do chão).</summary>
    public readonly record struct AddPlan(List<(Guid ItemId, int Add)> FillStacks, List<(int X, int Y, int Quantity)> NewStacks);

    /// <summary>
    /// Planeja a entrada de <paramref name="quantity"/> unidades de um item na mochila (decisão #68):
    /// consumíveis completam pilhas iguais (sem upgrade/Excelente) até <see cref="ConsumableCatalog.MaxStack"/>
    /// e o resto abre pilhas novas; equipamento ocupa uma célula por unidade. Nulo = não cabe tudo
    /// (nada é aplicado — quem chama recusa a compra inteira).
    /// </summary>
    public static AddPlan? PlanAdd(List<Item> items, int templateId, int quantity, int upgradeLevel = 0, bool isExcellent = false)
    {
        if (quantity < 1 || !ItemCatalog.Templates.TryGetValue(templateId, out var template)) return null;
        var plan = new AddPlan(new List<(Guid, int)>(), new List<(int, int, int)>());
        var remaining = quantity;
        var stackable = ConsumableCatalog.IsStackable(templateId);
        var max = ConsumableCatalog.MaxStackOf(templateId);

        if (stackable)
        {
            // Flechas compradas enchem primeiro a pilha equipada na mão esquerda (decisão #78).
            foreach (var stack in items.Where(i => (i.EquippedSlot is null && i.GridX is not null || IsEquippedArrows(i)) && i.TemplateId == templateId
                                                   && i.UpgradeLevel == upgradeLevel && i.IsExcellent == isExcellent && i.Quantity < max))
            {
                if (remaining == 0) break;
                var add = Math.Min(max - stack.Quantity, remaining);
                plan.FillStacks.Add((stack.Id, add));
                remaining -= add;
            }
        }

        var (w, h) = ItemCatalog.SizeOf(template);
        var bag = BagItems(items);
        while (remaining > 0)
        {
            if (InventoryGrid.FindFreeSpot(bag, w, h) is not { } spot) return null;
            var amount = Math.Min(max, remaining);
            plan.NewStacks.Add((spot.X, spot.Y, amount));
            bag.Add(new GridItem(Guid.NewGuid(), spot.X, spot.Y, w, h));
            remaining -= amount;
        }
        return plan;
    }

    /// <summary>O corvo pede Comando conforme o nível dele (decisão #82); o cavalo pede nível 220 (pelo catálogo).</summary>
    public static string? PetProblem(Character character, Item item) =>
        item.TemplateId == PetRules.Raven && character.Command < PetRules.RavenCommandRequired(item.PetLevel)
            ? $"O corvo nível {Math.Max(1, item.PetLevel)} pede {PetRules.RavenCommandRequired(item.PetLevel)} de Comando."
            : null;

    public readonly record struct PetCraftResult(bool Success, string Message, List<Item> Removed, Item? Created);

    /// <summary>
    /// Treinador (decisão #82): espírito + joias + Zen viram o pet. Dando certo, o espírito vira o pet no
    /// mesmo lugar da mochila; dando errado, as joias e o Zen se perdem e o espírito fica.
    /// </summary>
    public static PetCraftResult CraftPet(Character character, List<Item> items, PetRules.PetRecipe recipe, Random random)
    {
        var bag = items.Where(i => i.EquippedSlot is null && i.GridX is not null).ToList();
        var spirit = bag.Find(i => i.TemplateId == recipe.Spirit);
        var petName = ItemCatalog.Templates[recipe.Pet].Name;
        if (spirit is null) return new(false, $"Pra criar o {petName}, traga o {ItemCatalog.Templates[recipe.Spirit].Name}.", [], null);
        var bless = bag.Where(i => i.TemplateId == JewelRules.Bless).Take(recipe.Bless).ToList();
        var soul = bag.Where(i => i.TemplateId == JewelRules.Soul).Take(recipe.Soul).ToList();
        var chaos = bag.Where(i => i.TemplateId == ChaosMixRules.Chaos).Take(recipe.Chaos).ToList();
        if (bless.Count < recipe.Bless || soul.Count < recipe.Soul || chaos.Count < recipe.Chaos)
            return new(false, $"O {petName} pede {recipe.Bless} Joias da Bênção, {recipe.Soul} da Alma e {recipe.Chaos} do Caos.", [], null);
        if (character.Zen < recipe.Zen) return new(false, $"A criação custa {recipe.Zen:N0} Zen.", [], null);

        character.Zen -= recipe.Zen;
        var removed = bless.Concat(soul).Concat(chaos).ToList();
        foreach (var jewel in removed) items.Remove(jewel);
        if (random.NextDouble() >= recipe.Chance)
            return new(true, $"A criação do {petName} falhou — as joias e o Zen se perderam, o espírito ficou.", removed, null);

        items.Remove(spirit);
        removed.Add(spirit);
        var pet = new Item
        {
            Id = Guid.NewGuid(), CharacterId = character.Id, TemplateId = recipe.Pet, GridX = spirit.GridX, GridY = spirit.GridY,
            Quantity = 1, PetLevel = 1, PetLife = PetRules.MaxLife, CreatedAt = DateTimeOffset.UtcNow,
        };
        items.Add(pet);
        return new(true, $"O Treinador criou o {petName}!", removed, pet);
    }

    /// <summary>Treinador (decisão #82): cura a vida de todos os pets do personagem, cobrando Zen.</summary>
    public static (bool Success, string Message) HealPets(Character character, List<Item> items)
    {
        var hurt = items.Where(i => PetRules.IsPet(i.TemplateId) && i.PetLife < PetRules.MaxLife).ToList();
        if (hurt.Count == 0) return (false, "Seus pets estão com a vida cheia.");
        var cost = hurt.Sum(i => PetRules.HealCost(i.PetLevel, i.PetLife));
        if (character.Zen < cost) return (false, $"Curar os pets custa {cost:N0} Zen.");
        character.Zen -= cost;
        foreach (var pet in hurt) pet.PetLife = PetRules.MaxLife;
        return (true, $"O Treinador curou {(hurt.Count == 1 ? "seu pet" : "seus pets")} por {cost:N0} Zen.");
    }

    private static bool IsEquippedArrows(Item i) => i.TemplateId == ArcheryRules.Arrows && i.EquippedSlot == EquipmentSlot.WeaponLeft;

    /// <summary>
    /// Tiro de arco (decisão #78): com arco na mão direita, gasta uma flecha da pilha equipada na
    /// esquerda. Devolve o motivo de não poder atirar (nulo = pode), se é arco, e a pilha que acabou
    /// (quem chama apaga do banco). Sem arco, nada muda.
    /// </summary>
    /// <param name="consume">Falso com a Flecha Infinita (decisão #87): precisa das flechas, mas não gasta.</param>
    public static (string? Problem, bool IsBow, Item? Emptied) ShootArrow(List<Item> items, bool consume = true)
    {
        var weapon = items.Find(i => i.EquippedSlot == EquipmentSlot.WeaponRight);
        if (weapon is null || !ArcheryRules.IsBow(weapon.TemplateId)) return (null, false, null);
        var arrows = items.Find(IsEquippedArrows);
        if (arrows is null || arrows.Quantity < 1) return (ArcheryRules.NoArrows, true, null);
        if (!consume) return (null, true, null);
        arrows.Quantity--;
        if (arrows.Quantity > 0) return (null, true, null);
        items.Remove(arrows);
        return (null, true, arrows);
    }

    /// <summary>Aplica um <see cref="AddPlan"/>: soma nas pilhas e devolve os itens novos (quem chama adiciona ao banco).</summary>
    public static List<Item> ApplyAdd(List<Item> items, AddPlan plan, Guid characterId, int templateId, int upgradeLevel = 0, bool isExcellent = false,
        int options = 0, int durability = DurabilityRules.Full)
    {
        foreach (var (id, add) in plan.FillStacks)
            items.First(i => i.Id == id).Quantity += add;

        var created = plan.NewStacks.Select(s => new Item
        {
            Id = Guid.NewGuid(), CharacterId = characterId, TemplateId = templateId, UpgradeLevel = upgradeLevel, IsExcellent = isExcellent,
            GridX = s.X, GridY = s.Y, Quantity = s.Quantity, CreatedAt = DateTimeOffset.UtcNow, Options = options, Durability = durability,
        }).ToList();
        items.AddRange(created);
        return created;
    }

    /// <summary>
    /// Usa uma joia num equipamento da mochila (decisão #70): as duas peças precisam estar na
    /// mochila (como no MU, não vale em item equipado). Se a joia serve, ela é gasta sempre — sobe
    /// +1 ou, se a Alma falhar, o item volta pra +0. Devolve o item removido (quem chama apaga do banco).
    /// </summary>
    public static (bool Success, string Message, JewelOutcome? Outcome, Item? Consumed) ApplyJewel(
        List<Item> items, Guid jewelId, Guid targetId, Random random)
    {
        var jewel = items.Find(i => i.Id == jewelId);
        var target = items.Find(i => i.Id == targetId);
        if (jewel is null || !JewelRules.IsJewel(jewel.TemplateId)) return (false, "Joia não encontrada na sua mochila.", null, null);
        if (target is null || target.Id == jewel.Id) return (false, "Solte a joia em cima de um equipamento da mochila.", null, null);
        if (jewel.EquippedSlot is not null || target.EquippedSlot is not null)
            return (false, "Desequipe o item antes — joias só funcionam em itens da mochila.", null, null);
        if (!ItemCatalog.Templates.TryGetValue(target.TemplateId, out var template)) return (false, "Item com template desconhecido.", null, null);
        if (JewelRules.Problem(jewel.TemplateId, template, target.UpgradeLevel, ItemOptions.Life(target.Options)) is { } problem) return (false, problem, null, null);

        var jewelName = NameOf(jewel.TemplateId);
        if (jewel.TemplateId == JewelRules.Life) // decisão #90: opção adicional; errar tira a opção
        {
            var life = ItemOptions.Life(target.Options);
            var up = random.NextDouble() < ItemOptions.LifeChance;
            target.Options = ItemOptions.WithLife(target.Options, up ? life + 1 : 0);
            var consumedLife = ConsumeOne(items, jewel);
            var what = ItemOptions.GroupOf(template) == OptionGroup.Weapon ? "dano" : "defesa";
            if (up && JewelryRules.IsJewelry(template.TemplateId)) // decisão #114
                return (true, $"{jewelName}: sucesso! {template.Name} agora tem recuperação de HP +{ItemOptions.Life(target.Options)}%.", JewelOutcome.Upgraded, consumedLife);
            return up
                ? (true, $"{jewelName}: sucesso! {template.Name} agora tem +{ItemOptions.LifeBonus(target.Options)} de {what} adicional.", JewelOutcome.Upgraded, consumedLife)
                : (true, $"{jewelName} falhou — {template.Name} perdeu a opção adicional.", JewelOutcome.Failed, consumedLife);
        }

        var (outcome, level) = JewelRules.Roll(jewel.TemplateId, target.UpgradeLevel, random, ItemOptions.HasLuck(target.Options)); // decisão #90: Sorte na Alma
        target.UpgradeLevel = level;

        Item? consumed = null;
        if (jewel.Quantity > 1) jewel.Quantity--;
        else
        {
            items.Remove(jewel);
            consumed = jewel;
        }

        return outcome == JewelOutcome.Upgraded
            ? (true, $"{jewelName}: sucesso! {template.Name} agora é +{level}.", outcome, consumed)
            : (true, $"{jewelName} falhou — {template.Name} voltou pra +0.", outcome, consumed);
    }

    private static Item? ConsumeOne(List<Item> items, Item jewel)
    {
        if (jewel.Quantity > 1) { jewel.Quantity--; return null; }
        items.Remove(jewel);
        return jewel;
    }

    /// <summary>Resultado de uma combinação na máquina do Caos.</summary>
    public readonly record struct ChaosMixResult(bool Success, string Message, bool? Succeeded, List<Item> Removed, List<Item> Created, long TaxPaid = 0);

    /// <summary>
    /// Máquina do Caos (decisão #71): combina os itens da mochila pedidos. Confere a receita
    /// (<see cref="ChaosMixRules.Evaluate"/>), o Zen e o espaço pro resultado; cobra o Zen e sorteia.
    /// Deu certo: os ingredientes somem e o resultado entra na mochila (no upgrade, o próprio item
    /// sobe 1). Deu errado: tudo o que foi colocado some — inclusive o item de +10 a +15.
    /// </summary>
    public static ChaosMixResult ChaosMix(Character character, List<Item> items, IReadOnlyList<Guid> itemIds, Random random, int taxPercent = 0)
    {
        var result = ChaosMixCore(character, items, itemIds, random, taxPercent, out var taxPaid);
        return result with { TaxPaid = taxPaid };
    }

    /// <summary>Decisão #104: a taxa do castelo soma ao Zen da combinação (e é cobrada junto, mesmo se a combinação falhar).</summary>
    private static ChaosMixResult ChaosMixCore(Character character, List<Item> items, IReadOnlyList<Guid> itemIds, Random random, int taxPercent, out long taxPaid)
    {
        taxPaid = 0;
        var none = new List<Item>();
        if (itemIds.Count == 0 || itemIds.Distinct().Count() != itemIds.Count) return new(false, "Coloque os itens na máquina.", null, none, none);
        var inputs = new List<Item>();
        foreach (var id in itemIds)
        {
            var item = items.Find(i => i.Id == id);
            if (item is null) return new(false, "Item não encontrado na sua mochila.", null, none, none);
            if (item.EquippedSlot is not null) return new(false, "Desequipe o item antes de colocar na máquina.", null, none, none);
            inputs.Add(item);
        }

        var plan = ChaosMixRules.Evaluate(inputs.Select(i => new MixInput(i.TemplateId, i.UpgradeLevel, i.IsExcellent)).ToList());
        if (!plan.Valid) return new(false, plan.Error ?? "Combinação inválida.", null, none, none);
        var tax = CastleSiegeRules.Tax(plan.Zen, taxPercent);
        if (character.Zen < plan.Zen + tax) return new(false, $"Zen insuficiente: a combinação custa {plan.Zen + tax:N0}{(tax > 0 ? $" (com {taxPercent}% de taxa do castelo)" : "")}.", null, none, none);

        var upgraded = plan.Recipe == ChaosRecipe.ItemUpgrade ? inputs.Single(i => ItemCatalog.Templates[i.TemplateId].Slot != EquipmentSlot.Consumable) : null;
        var bagWithoutInputs = BagItems(items.Where(i => !inputs.Contains(i) || i == upgraded)).ToList();
        if (upgraded is null)
        {
            var (w, h) = ChaosMixRules.LargestResult(plan.Recipe);
            if (InventoryGrid.FindFreeSpot(bagWithoutInputs, w, h) is null)
                return new(false, "Sem espaço na mochila pro resultado da combinação.", null, none, none);
        }

        character.Zen -= plan.Zen + tax;
        taxPaid = tax;
        var succeeded = ChaosMixRules.Roll(plan, random);
        var removed = new List<Item>();
        foreach (var input in inputs.Where(i => i != upgraded || !succeeded))
        {
            items.Remove(input);
            removed.Add(input);
        }

        if (!succeeded)
            return new(true, $"A combinação falhou ({plan.ChancePercent}%) — os itens colocados na máquina se perderam.", false, removed, none);

        if (upgraded is not null)
        {
            upgraded.UpgradeLevel++;
            return new(true, $"Sucesso! {NameOf(upgraded.TemplateId)} agora é +{upgraded.UpgradeLevel}.", true, removed, none);
        }

        var resultId = ChaosMixRules.ResultTemplate(plan.Recipe, random);
        var (rw, rh) = ItemCatalog.SizeOf(ItemCatalog.Templates[resultId]);
        var spot = InventoryGrid.FindFreeSpot(BagItems(items), rw, rh)!.Value;
        var created = new Item
        {
            Id = Guid.NewGuid(), CharacterId = character.Id, TemplateId = resultId, GridX = spot.X, GridY = spot.Y,
            Quantity = 1, CreatedAt = DateTimeOffset.UtcNow, UpgradeLevel = plan.ResultLevel, // decisão #100: capa +1..+7
            Options = WingRules.RollCraftOptions(resultId, random), // decisão #107: asas de 2º nível — tipo da opção e a opção extra
        };
        items.Add(created);
        return new(true, $"Sucesso! A máquina do Caos criou: {NameOf(resultId)}.", true, removed, [created]);
    }

    public static List<GridItem> BagItems(IEnumerable<Item> items) => items
        .Where(i => i.EquippedSlot is null && i.GridX is not null && i.GridY is not null)
        .Select(i =>
        {
            var (w, h) = SizeOf(i);
            return new GridItem(i.Id, i.GridX!.Value, i.GridY!.Value, w, h);
        })
        .ToList();

    public static (int Width, int Height) SizeOf(Item item) =>
        ItemCatalog.Templates.TryGetValue(item.TemplateId, out var t) ? ItemCatalog.SizeOf(t) : (1, 1);

    public static string NameOf(int templateId) =>
        ItemCatalog.Templates.TryGetValue(templateId, out var t) ? t.Name : "Item desconhecido";
}
