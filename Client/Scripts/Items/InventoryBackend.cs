using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Items;

/// <summary>
/// De onde vem o inventário: do servidor (online) ou de uma simulação local com as mesmas regras
/// (offline, F5 direto no Godot). O Game e as janelas não precisam saber qual é qual.
/// </summary>
public interface IInventoryBackend
{
    Task<(bool Success, string Message, InventoryData Inventory)> GetAsync();
    Task<(bool Success, string Message, InventoryData Inventory)> MoveToGridAsync(Guid itemId, int x, int y);
    Task<(bool Success, string Message, InventoryData Inventory)> EquipAsync(Guid itemId, int slot);
    Task<(bool Success, string Message, InventoryData Inventory)> DropAsync(Guid itemId);
    Task<(bool Success, string Message, InventoryData Inventory)> PickUpAsync(Guid groundId);
    Task<(bool Success, string Message, List<GroundItemData> Items)> GroundItemsAsync();

    // Decisão #68 — lojas e consumíveis.
    Task<(bool Success, string Message, List<(InventoryItemData Item, long Price)> Items)> GetShopAsync(int npcId);
    Task<(bool Success, string Message, InventoryData Inventory)> BuyAsync(int npcId, int templateId, int quantity);
    Task<(bool Success, string Message, InventoryData Inventory)> SellAsync(int npcId, Guid itemId);
    Task<(bool Success, string Message, InventoryData Inventory)> UseAsync(Guid itemId);

    // Decisão #70 — joia solta num equipamento da mochila.
    Task<(bool Success, string Message, InventoryData Inventory)> ApplyJewelAsync(Guid jewelId, Guid targetId);

    // Decisão #71 — máquina do Caos.
    Task<(bool Success, string Message, InventoryData Inventory)> ChaosMixAsync(int npcId, IReadOnlyList<Guid> itemIds);

    /// <summary>Decisão #82 — Treinador: 1 criar corvo, 2 criar cavalo, 3 curar os pets.</summary>
    Task<(bool Success, string Message, InventoryData Inventory)> TrainerAsync(int npcId, byte action);

    /// <summary>Decisão #89: consertar (npcId 0 = na mochila; itemId vazio = todos os equipados).</summary>
    Task<(bool Success, string Message, InventoryData Inventory)> RepairAsync(int npcId, Guid itemId);

    /// <summary>Decisão #87: aceitar (1) ou entregar (2) a missão de classe.</summary>
    Task<(bool Success, string Message, InventoryData Inventory)> QuestAsync(int npcId, byte action);

    // Decisão #69 — baú da conta. x = -1: primeiro lugar livre.
    Task<(bool Success, string Message, InventoryData Inventory, VaultData Vault)> VaultAsync(VaultAction action, int npcId, Guid itemId = default, int x = -1, int y = -1, long zenAmount = 0);
}

/// <summary>Ações do baú — os números são os opcodes do pedido no servidor.</summary>
public enum VaultAction : ushort
{
    Open = 1142,
    Deposit = 1144,
    Withdraw = 1146,
    Move = 1148,
    Zen = 1150,
}

public sealed class OnlineInventoryBackend(ServerConnection connection) : IInventoryBackend
{
    public Task<(bool Success, string Message, InventoryData Inventory)> GetAsync() => connection.SendGetInventoryAsync();
    public Task<(bool Success, string Message, InventoryData Inventory)> MoveToGridAsync(Guid itemId, int x, int y) => connection.SendMoveItemAsync(itemId, 0, x, y, 0);
    public Task<(bool Success, string Message, InventoryData Inventory)> EquipAsync(Guid itemId, int slot) => connection.SendMoveItemAsync(itemId, 1, 0, 0, slot);
    public Task<(bool Success, string Message, InventoryData Inventory)> DropAsync(Guid itemId) => connection.SendDropItemAsync(itemId);
    public Task<(bool Success, string Message, InventoryData Inventory)> PickUpAsync(Guid groundId) => connection.SendPickUpItemAsync(groundId);
    public Task<(bool Success, string Message, List<GroundItemData> Items)> GroundItemsAsync() => connection.SendGetGroundItemsAsync();
    public Task<(bool Success, string Message, List<(InventoryItemData Item, long Price)> Items)> GetShopAsync(int npcId) => connection.SendGetShopAsync(npcId);
    public Task<(bool Success, string Message, InventoryData Inventory)> BuyAsync(int npcId, int templateId, int quantity) => connection.SendBuyAsync(npcId, templateId, quantity);
    public Task<(bool Success, string Message, InventoryData Inventory)> SellAsync(int npcId, Guid itemId) => connection.SendSellAsync(npcId, itemId);
    public Task<(bool Success, string Message, InventoryData Inventory)> UseAsync(Guid itemId) => connection.SendUseItemAsync(itemId);
    public Task<(bool Success, string Message, InventoryData Inventory)> ApplyJewelAsync(Guid jewelId, Guid targetId) => connection.SendApplyJewelAsync(jewelId, targetId);
    public Task<(bool Success, string Message, InventoryData Inventory)> ChaosMixAsync(int npcId, IReadOnlyList<Guid> itemIds) => connection.SendChaosMixAsync(npcId, itemIds);
    public Task<(bool Success, string Message, InventoryData Inventory)> QuestAsync(int npcId, byte action) => connection.SendQuestAsync(npcId, action);

    public Task<(bool Success, string Message, InventoryData Inventory)> RepairAsync(int npcId, Guid itemId) => connection.SendRepairAsync(npcId, itemId);

    public Task<(bool Success, string Message, InventoryData Inventory)> TrainerAsync(int npcId, byte action) => connection.SendTrainerAsync(npcId, action);
    public Task<(bool Success, string Message, InventoryData Inventory, VaultData Vault)> VaultAsync(VaultAction action, int npcId, Guid itemId = default, int x = -1, int y = -1, long zenAmount = 0) =>
        connection.SendVaultAsync((ushort)action, npcId, itemId, x, y, zenAmount);
}

/// <summary>
/// Inventário simulado do modo offline — mesma grade (InventoryGrid), mesmo catálogo de itens,
/// preços e NPCs (ItemCatalog/ShopCatalog, arquivos compartilhados com o servidor), mesmas regras
/// de troca, requisitos, pilhas e venda. O efeito dos consumíveis (curar, voltar pra cidade) é
/// aplicado pelo Game, que conhece a ficha e a posição do herói.
/// </summary>
public sealed class OfflineInventory(PlayerStats stats, Func<(int X, int Y)> playerLogicalPosition) : IInventoryBackend
{
    // Decisão #77: o inventário offline sobrevive à troca de mapa (a cena é recarregada) — a nova
    // cena religa a ficha e a posição do herói novo.
    private PlayerStats stats = stats;
    private Func<(int X, int Y)> playerLogicalPosition = playerLogicalPosition;

    public void Rebind(PlayerStats newStats, Func<(int X, int Y)> newPosition) => (stats, playerLogicalPosition) = (newStats, newPosition);

    private const int GroundPickUpRange = 25;
    private readonly List<InventoryItemData> _items = new();
    private readonly List<GroundItemData> _ground = new();
    private readonly List<InventoryItemData> _vault = new();
    private long _vaultZen;
    private readonly Random _random = new();
    public long Zen { get; set; }

    /// <summary>Habilidades aprendidas offline (decisão #79) — sobrevivem à troca de mapa junto com a mochila.</summary>
    public List<int> LearnedSkills { get; } = new();

    public void GiveStarterKit()
    {
        // Arma da classe (decisão #78): espada, cajado ou arco com 100 flechas na mão esquerda.
        var characterClass = (CharacterClass)GameSession.ActiveCharacterClass;
        var weapon = characterClass switch { CharacterClass.DarkWizard => 7, CharacterClass.FairyElf => 8, _ => 1 };
        _items.Add(Make(weapon, Slots.Weapon, -1, -1));
        foreach (var (id, slot) in ArmorSetRules.StarterSet(characterClass)) // set inicial da classe (decisão #80)
            _items.Add(Make(id, (int)slot, -1, -1));
        if (characterClass == CharacterClass.FairyElf) _items.Add(Make(ArcheryRules.Arrows, Slots.Shield, -1, -1, ArcheryRules.ArrowStack));
        LearnedSkills.AddRange(SkillLearningRules.StarterSkills(characterClass));
        // Pra testar o aprender (decisão #79): a elfa ganha o orbe do Disparo Élfico; o mago, o pergaminho da Nova Gélida (nível 60).
        if (characterClass == CharacterClass.FairyElf) _items.Add(Make(SkillLearningRules.FirstOrb, 0, 2, 1));
        if (characterClass == CharacterClass.DarkWizard) _items.Add(Make(SkillLearningRules.FirstScroll + 1, 0, 2, 1));
        // Na mochila, pra testar arrastar/equipar, requisitos em vermelho e as poções (Q/W).
        _items.Add(Make(901, 0, 0, 0));
        _items.Add(Make(15, 0, 1, 0));
        _items.Add(Make(6, 0, 3, 0));
        _items.Add(Make(31, 0, 4, 0, quantity: 5));
        _items.Add(Make(33, 0, 5, 0, quantity: 3));
        _items.Add(Make(JewelRules.Bless, 0, 6, 0));
        _items.Add(Make(JewelRules.Soul, 0, 7, 0));
        _items.Add(Make(ChaosMixRules.Chaos, 0, 3, 1));
        _items.Add(Make(ChaosMixRules.DevilEye, 0, 4, 1));
        _items.Add(Make(ChaosMixRules.DevilKey, 0, 5, 1));
        Zen = 200_000; // dá pra testar a máquina do Caos offline (decisão #71)
    }

    /// <summary>Drop de monstro no modo offline (chance maior que a do servidor, só pra dar pra testar sem caçar muito).</summary>
    public GroundItemData? RollOfflineDrop(int monsterLevel, int x, int y)
    {
        var roll = _random.NextDouble();
        if (roll >= 0.35) return null;
        var pool = ItemCatalog.Templates.Values.Where(t => t.LevelRequirement <= monsterLevel + ItemCatalog.DropLevelMargin && !ItemCatalog.IsSpecialOrCrafted(t.TemplateId)).ToArray();
        var t = roll < 0.05 ? ItemCatalog.Templates[ItemCatalog.SpecialDrops[_random.Next(ItemCatalog.SpecialDrops.Length)].TemplateId] : pool[_random.Next(pool.Length)];
        var drop = new GroundItemData(Guid.NewGuid(), t.TemplateId, t.Name, 0, _random.NextDouble() < 0.1, x + _random.Next(-4, 5), y + _random.Next(-4, 5), (int)t.Slot);
        _ground.Add(drop);
        return drop;
    }

    /// <summary>Drop de Zen offline (Diretor, 2026-12-09): a pilha cai no chão com o modelo -1, como a do servidor.</summary>
    public void DropZen(long amount, int x, int y)
    {
        if (amount <= 0) return;
        _ground.Add(new GroundItemData(Guid.NewGuid(), ItemCatalog.ZenTemplateId, ItemCatalog.ZenName(amount), 0, false, x, y, 0, (int)Math.Min(amount, int.MaxValue)));
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> GetAsync() => Done(true, "Inventário carregado.");

    public Task<(bool Success, string Message, InventoryData Inventory)> MoveToGridAsync(Guid itemId, int x, int y)
    {
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0) return Done(false, "Item não encontrado.");
        var item = _items[index];
        if (!InventoryGrid.Fits(Bag(), item.Width, item.Height, x, y, item.ItemId)) return Done(false, "O item não cabe nesse lugar da mochila.");
        _items[index] = item with { EquippedSlot = 0, GridX = x, GridY = y };
        return Done(true, item.IsEquipped ? $"Desequipou: {item.Name}." : "Item movido.");
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> EquipAsync(Guid itemId, int slot)
    {
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0) return Done(false, "Item não encontrado.");
        var item = _items[index];
        if (item.ItemSlot == Slots.Consumable) return Done(false, "Esse item é consumível — não pode ser equipado.");
        var wearer = (CharacterClass)GameSession.ActiveCharacterClass;
        if (!Slots.Accepts(slot, item.ItemSlot, item.TemplateId, wearer)) // duas armas: a esquerda também aceita a arma que faz par
            return Done(false, slot == Slots.Shield && ItemCatalog.Templates.TryGetValue(item.TemplateId, out var leftTemplate)
                && DualWieldRules.LeftHandProblem(leftTemplate, wearer) is { } leftProblem ? leftProblem : "Esse item não vai nesse espaço de equipamento.");
        if (stats.Level < item.LevelRequirement) return Done(false, $"Requer nível {item.LevelRequirement} para equipar.");
        if (ItemCatalog.Templates.TryGetValue(item.TemplateId, out var template) && ItemClassRules.Problem(template, wearer) is { } classProblem)
            return Done(false, classProblem); // decisão #92: asas e escudos de mais de uma classe
        if (item.ItemSlot == Slots.Helm && !ArmorSetRules.UsesHelm(wearer)) return Done(false, "O Magic Gladiator não usa elmo."); // decisão #81
        if (item.RequiredAttribute == 1 && stats.Strength < item.RequiredAttributeAmount) return Done(false, $"Requer {item.RequiredAttributeAmount} de Força para equipar.");
        if (item.EquippedSlot == slot) return Done(true, $"Já está equipado: {item.Name}.");
        int? InHand(int hand) => _items.FirstOrDefault(i => i.EquippedSlot == hand && i.ItemId != itemId) is { IsEquipped: true } h ? h.TemplateId : null;
        if (HandRules.Problem(item.TemplateId, slot, InHand(Slots.Weapon), InHand(Slots.Shield), wearer) is { } handProblem)
            return Done(false, handProblem); // decisão #107 e duas armas: as mesmas recusas do servidor

        var occupantIndex = _items.FindIndex(i => i.EquippedSlot == slot && i.ItemId != itemId);
        if (occupantIndex >= 0)
        {
            var occupant = _items[occupantIndex];
            if (item.IsEquipped)
            {
                if (HandRules.OccupantSwapProblem(item.EquippedSlot, occupant.ItemSlot, occupant.TemplateId, wearer) is { } swapProblem) return Done(false, swapProblem);
                _items[occupantIndex] = occupant with { EquippedSlot = item.EquippedSlot };
            }
            else
            {
                var bag = Bag().Where(g => g.Id != itemId).ToList();
                (int X, int Y)? spot = InventoryGrid.Fits(bag, occupant.Width, occupant.Height, item.GridX, item.GridY)
                    ? (item.GridX, item.GridY)
                    : InventoryGrid.FindFreeSpot(bag, occupant.Width, occupant.Height);
                if (spot is not { } s) return Done(false, "Sem espaço na mochila pra guardar a peça que você está trocando.");
                _items[occupantIndex] = occupant with { EquippedSlot = 0, GridX = s.X, GridY = s.Y };
            }
        }

        _items[index] = item with { EquippedSlot = slot, GridX = -1, GridY = -1 };
        return Done(true, $"Equipou: {item.Name}.");
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> DropAsync(Guid itemId)
    {
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0) return Done(false, "Item não encontrado.");
        var item = _items[index];
        if (item.IsEquipped) return Done(false, "Desequipe o item antes de largar no chão.");
        var (px, py) = playerLogicalPosition();
        _ground.Add(new GroundItemData(Guid.NewGuid(), item.TemplateId, item.Name, item.UpgradeLevel, item.IsExcellent,
            px + _random.Next(-3, 4), py + _random.Next(-3, 4), item.ItemSlot, item.Quantity));
        _items.RemoveAt(index);
        return Done(true, $"{item.Name} largado no chão.");
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> PickUpAsync(Guid groundId)
    {
        var index = _ground.FindIndex(g => g.GroundId == groundId);
        if (index < 0) return Done(false, "Esse item não está mais no chão.");
        var ground = _ground[index];
        var (px, py) = playerLogicalPosition();
        if ((ground.X - px) * (ground.X - px) + (ground.Y - py) * (ground.Y - py) > GroundPickUpRange * GroundPickUpRange)
            return Done(false, "Chegue mais perto do item pra pegar.");
        if (ground.TemplateId == ItemCatalog.ZenTemplateId) // pilha de Zen: soma, não ocupa a mochila
        {
            _ground.RemoveAt(index);
            Zen += ground.Quantity;
            return Done(true, $"Você pegou {ItemCatalog.ZenName(ground.Quantity)}.");
        }
        if (!TryAdd(ground.TemplateId, ground.Quantity, ground.IsExcellent)) return Done(false, "Inventário cheio — não cabe esse item.");
        _ground.RemoveAt(index);
        return Done(true, $"Você pegou {ground.Name}{(ground.Quantity > 1 ? $" ×{ground.Quantity}" : "")}{(ground.IsExcellent ? " (Excelente)" : "")}.");
    }

    public Task<(bool Success, string Message, List<GroundItemData> Items)> GroundItemsAsync() =>
        Task.FromResult((true, "OK", _ground.ToList()));

    // --- loja (mesmas regras do ShopService) ------------------------------------------------------

    public Task<(bool Success, string Message, List<(InventoryItemData Item, long Price)> Items)> GetShopAsync(int npcId)
    {
        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Shop) return Task.FromResult((false, "Esse NPC não tem loja.", new List<(InventoryItemData, long)>()));
        var list = npc.Stock.Where(ItemCatalog.Templates.ContainsKey).Select(id => (Make(id, 0, -1, -1) with { ItemId = Guid.Empty }, ShopCatalog.PriceOf(id))).ToList();
        return Task.FromResult((true, $"{npc.Name}, {npc.Title}", list));
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> BuyAsync(int npcId, int templateId, int quantity)
    {
        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Shop || !npc.Stock.Contains(templateId)) return Done(false, "Esse item não está à venda aqui.");
        var (px, py) = playerLogicalPosition();
        if (!ShopCatalog.IsNear(npc, GameSession.MapId, px, py)) return Done(false, $"Chegue mais perto de {npc.Name}.");
        quantity = Math.Clamp(quantity, 1, ConsumableCatalog.MaxStackOf(templateId));
        var cost = ShopCatalog.PriceOf(templateId) * quantity;
        if (Zen < cost) return Done(false, $"Zen insuficiente: custa {cost:N0}.");
        if (!TryAdd(templateId, quantity, false)) return Done(false, "Sem espaço na mochila.");
        Zen -= cost;
        return Done(true, $"Comprou {(quantity > 1 ? $"{quantity}× " : "")}{ItemCatalog.Templates[templateId].Name} por {cost:N0} Zen.");
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> SellAsync(int npcId, Guid itemId)
    {
        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Shop) return Done(false, "Esse NPC não compra itens.");
        var (px, py) = playerLogicalPosition();
        if (!ShopCatalog.IsNear(npc, GameSession.MapId, px, py)) return Done(false, $"Chegue mais perto de {npc.Name}.");
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0) return Done(false, "Item não encontrado.");
        var item = _items[index];
        if (item.IsEquipped) return Done(false, "Desequipe o item antes de vender.");
        var price = ShopCatalog.SellPriceOf(item.TemplateId, item.UpgradeLevel, item.IsExcellent, item.Quantity);
        Zen += price;
        _items.RemoveAt(index);
        return Done(true, $"Vendeu {item.Name}{(item.Quantity > 1 ? $" ×{item.Quantity}" : "")} por {price:N0} Zen.");
    }

    /// <summary>Joia num equipamento (mesmas regras de InventoryRules.ApplyJewel do servidor).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> ApplyJewelAsync(Guid jewelId, Guid targetId)
    {
        var jewelIndex = _items.FindIndex(i => i.ItemId == jewelId);
        var targetIndex = _items.FindIndex(i => i.ItemId == targetId);
        if (jewelIndex < 0 || !JewelRules.IsJewel(_items[jewelIndex].TemplateId)) return Done(false, "Joia não encontrada na sua mochila.");
        if (targetIndex < 0 || targetIndex == jewelIndex) return Done(false, "Solte a joia em cima de um equipamento da mochila.");
        var (jewel, target) = (_items[jewelIndex], _items[targetIndex]);
        if (jewel.IsEquipped || target.IsEquipped) return Done(false, "Desequipe o item antes — joias só funcionam em itens da mochila.");
        var template = ItemCatalog.Templates[target.TemplateId];
        if (JewelRules.Problem(jewel.TemplateId, template, target.UpgradeLevel, ItemOptions.Life(target.Options)) is { } problem) return Done(false, problem);

        if (jewel.TemplateId == JewelRules.Life) // decisão #90: opção adicional; errar tira a opção
        {
            var up = _random.NextDouble() < ItemOptions.LifeChance;
            _items[targetIndex] = target with { Options = ItemOptions.WithLife(target.Options, up ? ItemOptions.Life(target.Options) + 1 : 0) };
            _items.RemoveAt(jewelIndex);
            return Done(true, up ? $"{jewel.Name}: sucesso! {template.Name} agora tem +{ItemOptions.LifeBonus(_items[targetIndex > jewelIndex ? targetIndex - 1 : targetIndex].Options)} adicional."
                                 : $"{jewel.Name} falhou — {template.Name} perdeu a opção adicional.");
        }

        var (outcome, level) = JewelRules.Roll(jewel.TemplateId, target.UpgradeLevel, _random, ItemOptions.HasLuck(target.Options));
        _items[targetIndex] = WithLevel(target, level);
        _items.RemoveAt(jewelIndex);
        return Done(true, outcome == JewelOutcome.Upgraded
            ? $"{jewel.Name}: sucesso! {template.Name} agora é +{level}."
            : $"{jewel.Name} falhou — {template.Name} voltou pra +0.");
    }

    /// <summary>Máquina do Caos (mesmas regras de InventoryRules.ChaosMix do servidor).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> ChaosMixAsync(int npcId, IReadOnlyList<Guid> itemIds)
    {
        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.ChaosMachine) return Done(false, "Esse NPC não tem máquina do Caos.");
        var (px, py) = playerLogicalPosition();
        if (!ShopCatalog.IsNear(npc, GameSession.MapId, px, py)) return Done(false, $"Chegue mais perto do {npc.Name}.");
        if (itemIds.Count == 0 || itemIds.Distinct().Count() != itemIds.Count) return Done(false, "Coloque os itens na máquina.");
        var inputs = new List<InventoryItemData>();
        foreach (var id in itemIds)
        {
            var index = _items.FindIndex(i => i.ItemId == id);
            if (index < 0) return Done(false, "Item não encontrado na sua mochila.");
            if (_items[index].IsEquipped) return Done(false, "Desequipe o item antes de colocar na máquina.");
            inputs.Add(_items[index]);
        }

        var plan = ChaosMixRules.Evaluate(inputs.Select(i => new MixInput(i.TemplateId, i.UpgradeLevel, i.IsExcellent)).ToList());
        if (!plan.Valid) return Done(false, plan.Error ?? "Combinação inválida.");
        if (Zen < plan.Zen) return Done(false, $"Zen insuficiente: a combinação custa {plan.Zen:N0}.");

        var upgraded = plan.Recipe == ChaosRecipe.ItemUpgrade ? inputs.Single(i => i.ItemSlot != Slots.Consumable) : (InventoryItemData?)null;
        if (upgraded is null)
        {
            var (w, h) = ChaosMixRules.LargestResult(plan.Recipe);
            var bag = Bag().Where(g => !itemIds.Contains(g.Id)).ToList();
            if (InventoryGrid.FindFreeSpot(bag, w, h) is null) return Done(false, "Sem espaço na mochila pro resultado da combinação.");
        }

        Zen -= plan.Zen;
        var succeeded = ChaosMixRules.Roll(plan, _random);
        _items.RemoveAll(i => itemIds.Contains(i.ItemId) && (!succeeded || upgraded is null || i.ItemId != upgraded.Value.ItemId));
        if (!succeeded) return Done(true, $"A combinação falhou ({plan.ChancePercent}%) — os itens colocados na máquina se perderam.");

        if (upgraded is { } up)
        {
            var index = _items.FindIndex(i => i.ItemId == up.ItemId);
            _items[index] = WithLevel(up, up.UpgradeLevel + 1);
            return Done(true, $"Sucesso! {up.Name} agora é +{up.UpgradeLevel + 1}.");
        }

        var resultId = ChaosMixRules.ResultTemplate(plan.Recipe, _random);
        var template = ItemCatalog.Templates[resultId];
        var (rw, rh) = ItemCatalog.SizeOf(template);
        var spot = InventoryGrid.FindFreeSpot(Bag(), rw, rh)!.Value;
        _items.Add(Make(resultId, 0, spot.X, spot.Y));
        return Done(true, $"Sucesso! A máquina do Caos criou: {template.Name}.");
    }

    /// <summary>Mesmo item com outro nível de upgrade (dano/defesa recalculados como no ItemService.ToInfo).</summary>
    private static InventoryItemData WithLevel(InventoryItemData item, int level)
    {
        var t = ItemCatalog.Templates[item.TemplateId];
        return item with
        {
            UpgradeLevel = level,
            MinDamage = t.MaxDamage > 0 ? t.MinDamage + level * ItemCatalog.DamageBonusPerUpgrade : 0,
            MaxDamage = t.MaxDamage > 0 ? t.MaxDamage + level * ItemCatalog.DamageBonusPerUpgrade : 0,
            Defense = t.BaseDefense > 0 ? ItemCatalog.EffectiveDefense(t, level) : 0,
        };
    }

    /// <summary>Offline: gasta uma unidade (o efeito é aplicado pelo Game).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> UseAsync(Guid itemId)
    {
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0 || !ConsumableCatalog.Definitions.ContainsKey(_items[index].TemplateId)) return Done(false, "Esse item não pode ser usado.");
        var item = _items[index];
        var message = item.Name;
        if (ConsumableCatalog.Definitions[item.TemplateId] is { Effect: ConsumableEffect.LearnSkill } learn)
        {
            // Pergaminho/orbe (decisão #79): mesmas recusas do servidor.
            var skillId = (int)learn.Amount;
            if (SkillLearningRules.LearnProblem((CharacterClass)GameSession.ActiveCharacterClass, stats.Level, stats.Strength, stats.Agility,
                    stats.Vitality, stats.Energy, LearnedSkills, skillId) is { } problem)
                return Done(false, problem);
            LearnedSkills.Add(skillId);
            message = $"Você aprendeu {SkillLearningRules.SkillName(skillId)}!";
        }
        if (item.Quantity > 1) _items[index] = item with { Quantity = item.Quantity - 1 };
        else _items.RemoveAt(index);
        return Done(true, message);
    }

    // --- baú (mesmas regras do VaultService; offline o baú dura só enquanto o jogo estiver aberto) ---

    public Task<(bool Success, string Message, InventoryData Inventory, VaultData Vault)> VaultAsync(VaultAction action, int npcId, Guid itemId = default, int x = -1, int y = -1, long zenAmount = 0)
    {
        (bool, string, InventoryData, VaultData) Result(bool ok, string message) =>
            (ok, message, new InventoryData(Zen, _items.ToList()), new VaultData(_vaultZen, _vault.ToList()));

        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Vault) return Task.FromResult(Result(false, "Esse NPC não guarda itens."));
        var (px, py) = playerLogicalPosition();
        if (!ShopCatalog.IsNear(npc, GameSession.MapId, px, py)) return Task.FromResult(Result(false, $"Chegue mais perto do {npc.Name}."));

        switch (action)
        {
            case VaultAction.Open:
                return Task.FromResult(Result(true, $"{npc.Name}: baú da conta aberto."));
            case VaultAction.Deposit:
            {
                var index = _items.FindIndex(i => i.ItemId == itemId);
                if (index < 0) return Task.FromResult(Result(false, "Item não encontrado na sua mochila."));
                var item = _items[index];
                if (item.IsEquipped) return Task.FromResult(Result(false, "Desequipe o item antes de guardar."));
                if (VaultSpot(item.Width, item.Height, x, y, null) is not { } spot) return Task.FromResult(Result(false, "Não cabe nesse lugar do baú."));
                _items.RemoveAt(index);
                _vault.Add(item with { EquippedSlot = 0, GridX = spot.X, GridY = spot.Y });
                return Task.FromResult(Result(true, $"{item.Name}{(item.Quantity > 1 ? $" ×{item.Quantity}" : "")} guardado no baú."));
            }
            case VaultAction.Withdraw:
            {
                var index = _vault.FindIndex(i => i.ItemId == itemId);
                if (index < 0) return Task.FromResult(Result(false, "Esse item não está no baú."));
                var item = _vault[index];
                (int X, int Y)? spot = x < 0 ? InventoryGrid.FindFreeSpot(Bag(), item.Width, item.Height)
                    : InventoryGrid.Fits(Bag(), item.Width, item.Height, x, y) ? (x, y) : null;
                if (spot is not { } s) return Task.FromResult(Result(false, x < 0 ? "Sem espaço na mochila." : "Não cabe nesse lugar da mochila."));
                var fee = VaultRules.WithdrawFee(stats.Level);
                if (Zen < fee) return Task.FromResult(Result(false, $"Retirar custa {fee:N0} Zen e você não tem."));
                Zen -= fee;
                _vault.RemoveAt(index);
                _items.Add(item with { GridX = s.X, GridY = s.Y });
                return Task.FromResult(Result(true, $"{item.Name}{(item.Quantity > 1 ? $" ×{item.Quantity}" : "")} retirado do baú (taxa {fee:N0} Zen)."));
            }
            case VaultAction.Move:
            {
                var index = _vault.FindIndex(i => i.ItemId == itemId);
                if (index < 0) return Task.FromResult(Result(false, "Esse item não está no baú."));
                var item = _vault[index];
                if (VaultSpot(item.Width, item.Height, x, y, item.ItemId) is not { } spot) return Task.FromResult(Result(false, "Não cabe nesse lugar do baú."));
                _vault[index] = item with { GridX = spot.X, GridY = spot.Y };
                return Task.FromResult(Result(true, "Item movido no baú."));
            }
            default:
            {
                var (moved, error) = VaultRules.ZenTransfer(zenAmount, Zen, _vaultZen);
                if (error is not null) return Task.FromResult(Result(false, error));
                Zen -= moved;
                _vaultZen += moved;
                return Task.FromResult(Result(true, moved > 0 ? $"Guardou {moved:N0} Zen no baú." : $"Retirou {-moved:N0} Zen do baú."));
            }
        }
    }

    private (int X, int Y)? VaultSpot(int w, int h, int x, int y, Guid? ignore)
    {
        var grid = _vault.Select(v => new GridItem(v.ItemId, v.GridX, v.GridY, v.Width, v.Height)).ToList();
        if (x < 0) return InventoryGrid.FindFreeSpot(grid, w, h, ignore, VaultRules.Columns, VaultRules.Rows);
        return InventoryGrid.Fits(grid, w, h, x, y, ignore, VaultRules.Columns, VaultRules.Rows) ? (x, y) : null;
    }

    /// <summary>Completa pilhas iguais e abre novas (mesma regra de InventoryRules.PlanAdd do servidor).</summary>
    private bool TryAdd(int templateId, int quantity, bool excellent)
    {
        var stackable = ConsumableCatalog.IsStackable(templateId);
        var max = ConsumableCatalog.MaxStackOf(templateId);
        var bag = Bag();
        var fills = new List<(int Index, int Add)>();
        var created = new List<InventoryItemData>();
        var remaining = quantity;
        if (stackable)
        {
            for (var i = 0; i < _items.Count && remaining > 0; i++)
            {
                var s = _items[i];
                var quiver = s.EquippedSlot == Slots.Shield && s.TemplateId == ArcheryRules.Arrows; // flechas enchem a aljava equipada primeiro
                if (s.IsEquipped && !quiver || s.TemplateId != templateId || s.IsExcellent != excellent || s.UpgradeLevel != 0 || s.Quantity >= max) continue;
                var add = Math.Min(max - s.Quantity, remaining);
                fills.Add((i, add));
                remaining -= add;
            }
        }
        var (w, h) = ItemCatalog.SizeOf(ItemCatalog.Templates[templateId]);
        while (remaining > 0)
        {
            if (InventoryGrid.FindFreeSpot(bag, w, h) is not { } spot) return false;
            var amount = Math.Min(max, remaining);
            var item = Make(templateId, 0, spot.X, spot.Y, amount) with { IsExcellent = excellent };
            created.Add(item);
            bag.Add(new GridItem(item.ItemId, spot.X, spot.Y, w, h));
            remaining -= amount;
        }
        foreach (var (i, add) in fills) _items[i] = _items[i] with { Quantity = _items[i].Quantity + add };
        _items.AddRange(created);
        return true;
    }

    /// <summary>Tiro de arco offline (mesma regra de InventoryRules.ShootArrow): gasta uma flecha; nulo = pode atirar (ou não é arco).</summary>
    public string? ShootArrow()
    {
        if (!_items.Any(i => i.EquippedSlot == Slots.Weapon && ArcheryRules.IsBow(i.TemplateId))) return null;
        var index = _items.FindIndex(i => i.EquippedSlot == Slots.Shield && i.TemplateId == ArcheryRules.Arrows);
        if (index < 0 || _items[index].Quantity < 1) return ArcheryRules.NoArrows;
        if (_items[index].Quantity == 1) _items.RemoveAt(index);
        else _items[index] = _items[index] with { Quantity = _items[index].Quantity - 1 };
        return null;
    }

    // --- Treinador e pets do Dark Lord (decisão #82): mesmas regras do servidor (InventoryRules.CraftPet/HealPets) ---

    /// <summary>Offline os itens não gastam (a durabilidade fica no servidor), então não há o que consertar.</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> RepairAsync(int npcId, Guid itemId) => Done(false, "Offline os itens não gastam.");

    /// <summary>Offline as missões não existem (o Zen e o progresso ficam no servidor).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> QuestAsync(int npcId, byte action) => Done(false, "As missões de classe são só online.");

    public Task<(bool Success, string Message, InventoryData Inventory)> TrainerAsync(int npcId, byte action)
    {
        if (npcId != PetRules.TrainerNpcId || !ShopCatalog.Npcs.TryGetValue(npcId, out var npc)) return Done(false, "Só o Treinador cuida dos pets.");
        var (px, py) = playerLogicalPosition();
        if (!ShopCatalog.IsNear(npc, GameSession.MapId, px, py)) return Done(false, $"Chegue mais perto do {npc.Name}.");
        if (action == 3)
        {
            var hurt = _items.Select((item, index) => (item, index)).Where(x => PetRules.IsPet(x.item.TemplateId) && x.item.PetLife < PetRules.MaxLife).ToList();
            if (hurt.Count == 0) return Done(false, "Seus pets estão com a vida cheia.");
            var cost = hurt.Sum(x => PetRules.HealCost(x.item.PetLevel, x.item.PetLife));
            if (Zen < cost) return Done(false, $"Curar os pets custa {cost:N0} Zen.");
            Zen -= cost;
            foreach (var (item, index) in hurt) _items[index] = item with { PetLife = PetRules.MaxLife };
            return Done(true, $"O Treinador curou {(hurt.Count == 1 ? "seu pet" : "seus pets")} por {cost:N0} Zen.");
        }
        var recipe = action == 1 ? PetRules.RavenRecipe : action == 2 ? PetRules.HorseRecipe : (PetRules.PetRecipe?)null;
        if (recipe is not { } r) return Done(false, "Ação do Treinador inválida.");
        var petName = ItemCatalog.Templates[r.Pet].Name;
        var spirit = _items.FindIndex(i => !i.IsEquipped && i.TemplateId == r.Spirit);
        if (spirit < 0) return Done(false, $"Pra criar o {petName}, traga o {ItemCatalog.Templates[r.Spirit].Name}.");
        var bless = _items.Where(i => !i.IsEquipped && i.TemplateId == JewelRules.Bless).Take(r.Bless).ToList();
        var soul = _items.Where(i => !i.IsEquipped && i.TemplateId == JewelRules.Soul).Take(r.Soul).ToList();
        var chaos = _items.Where(i => !i.IsEquipped && i.TemplateId == ChaosMixRules.Chaos).Take(r.Chaos).ToList();
        if (bless.Count < r.Bless || soul.Count < r.Soul || chaos.Count < r.Chaos)
            return Done(false, $"O {petName} pede {r.Bless} Joias da Bênção, {r.Soul} da Alma e {r.Chaos} do Caos.");
        if (Zen < r.Zen) return Done(false, $"A criação custa {r.Zen:N0} Zen.");
        Zen -= r.Zen;
        var spiritItem = _items[spirit];
        foreach (var jewel in bless.Concat(soul).Concat(chaos)) _items.Remove(jewel);
        if (_random.NextDouble() >= r.Chance) return Done(true, $"A criação do {petName} falhou — as joias e o Zen se perderam, o espírito ficou.");
        _items.Remove(spiritItem);
        _items.Add(Make(r.Pet, 0, spiritItem.GridX, spiritItem.GridY) with { PetLevel = 1, PetLife = PetRules.MaxLife });
        return Done(true, $"O Treinador criou o {petName}!");
    }

    /// <summary>Offline: o corvo pode perder 1 de vida a cada ataque (mesma chance do servidor). Devolve o aviso se morreu.</summary>
    public string? WearRaven(Random random)
    {
        var index = _items.FindIndex(i => i.EquippedSlot == Slots.Shield && i.TemplateId == PetRules.Raven);
        if (index < 0 || random.NextDouble() >= PetRules.WearChance) return null;
        var raven = _items[index];
        var (life, xp, died) = PetRules.Wear(raven.PetLife, Math.Max(1, raven.PetLevel), raven.PetExperience);
        _items[index] = raven with { PetLife = life, PetExperience = xp };
        return died ? "O corvo ficou sem vida e perdeu experiência — leve-o ao Treinador." : null;
    }

    /// <summary>Offline: os pets equipados ganham a mesma experiência do Dark Lord.</summary>
    public void FeedPets(long xp, int command)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            var pet = _items[i];
            if (!pet.IsEquipped || !PetRules.IsPet(pet.TemplateId) || pet.PetLife <= 0) continue;
            var (level, exp, _) = PetRules.GainExperience(pet.TemplateId, Math.Max(1, pet.PetLevel), pet.PetExperience, xp, command);
            _items[i] = pet with { PetLevel = level, PetExperience = exp };
        }
    }

    private List<GridItem> Bag() => _items.Where(i => !i.IsEquipped).Select(i => new GridItem(i.ItemId, i.GridX, i.GridY, i.Width, i.Height)).ToList();

    private Task<(bool, string, InventoryData)> Done(bool success, string message) =>
        Task.FromResult((success, message, new InventoryData(Zen, _items.ToList())));

    private static InventoryItemData Make(int templateId, int equippedSlot, int x, int y, int quantity = 1)
    {
        var t = ItemCatalog.Templates[templateId];
        var (w, h) = ItemCatalog.SizeOf(t);
        var defense = t.BaseDefense > 0 ? ItemCatalog.EffectiveDefense(t, 0) : 0;
        return new InventoryItemData(Guid.NewGuid(), t.TemplateId, t.Name, 0, false, equippedSlot, x, y, w, h, (int)t.Slot,
            t.MinDamage, t.MaxDamage, defense, t.LevelRequirement, (int)t.RequiredAttribute, t.RequiredAttributeAmount, quantity);
    }
}
