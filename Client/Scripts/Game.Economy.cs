using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Economia da Era 5a (decisão #68): NPCs de loja de Lorencia (Hanzo, o Armeiro e Lumen), janela de loja,
/// venda soltando o item na janela, e consumíveis — poções em Q/W ou botão direito na mochila,
/// pergaminho de retorno. As regras e preços são os do ShopCatalog/ConsumableCatalog (mesmos
/// arquivos do servidor); online quem decide é o servidor.
/// </summary>
public partial class Game
{
    private const float NpcTalkDistance = 3.2f;          // o herói anda até aqui antes de abrir a loja
    private const float NpcLeaveDistance = ShopCatalog.InteractRange * WorldScale; // longe disso a loja fecha (6 m)
    private const double PotionCooldown = 0.35;
    private static readonly Color HealColor = new(0.35f, 0.95f, 0.35f);

    private readonly Dictionary<int, Npc> _npcs = new();
    private ShopWindow _shopWindow = null!;
    private VaultWindow _vaultWindow = null!;
    private Npc? _vaultNpc;
    private ChaosMachineWindow? _chaosWindow;
    private Npc? _chaosNpc;
    private Npc? _npcTarget;
    private Npc? _shopNpc;
    private double _potionCooldown;

    private void BuildEconomy()
    {
        _shopWindow = new ShopWindow(new Vector2(GetViewport().GetVisibleRect().Size.X - 300 - 8 - 300 - 8, 40), _hud);
        _shopWindow.BuyRequested += (npcId, templateId, quantity) => _ = ShopActionAsync(() => _inventory.BuyAsync(npcId, templateId, quantity));
        _shopWindow.HoldingItem = () => _inventoryWindow.Held is not null;
        _shopWindow.TrainerRequested += (npcId, action) => _ = ShopActionAsync(() => _inventory.TrainerAsync(npcId, action)); // decisão #82
        _shopWindow.RepairRequested += npcId => _ = ShopActionAsync(() => _inventory.RepairAsync(npcId, Guid.Empty)); // decisão #89
        _inventoryWindow.RepairRequested += () => _ = RunInventoryActionAsync(() => _inventory.RepairAsync(0, Guid.Empty));
        _shopWindow.QuestRequested += async (npcId, action) => // decisão #87: missões de classe — a ficha muda (pontos, 2ª classe)
        {
            await ShopActionAsync(() => _inventory.QuestAsync(npcId, action));
            await RefreshStatsAsync();
        };
        _shopWindow.SellHeldRequested += () =>
        {
            if (_inventoryWindow.Held is not { } held || _shopNpc is null) return;
            if (held.IsEquipped)
            {
                _hud.Log("Desequipe o item antes de vender.", UiStyle.TextDim);
                _inventoryWindow.CancelHold();
                return;
            }
            var npcId = _shopNpc.Template.NpcId;
            _ = ShopActionAsync(() => _inventory.SellAsync(npcId, held.ItemId));
        };
        _shopWindow.Closed += () =>
        {
            _shopNpc = null;
            _inventoryWindow.ShopOpen = false;
        };
        _hud.AddWindow(_shopWindow);

        // Baú da conta (decisão #69).
        _vaultWindow = new VaultWindow(new Vector2(GetViewport().GetVisibleRect().Size.X - 300 - 8 - (VaultRules.Columns * 27 + 24) - 8, 40), _hud);
        _vaultWindow.BagHeld = () => _inventoryWindow.Held;
        _vaultWindow.Tooltip = _inventoryWindow.TooltipLines;
        _vaultWindow.DepositRequested += (id, x, y) => _ = VaultActionAsync(VaultAction.Deposit, id, x, y);
        _vaultWindow.MoveRequested += (id, x, y) => _ = VaultActionAsync(VaultAction.Move, id, x, y);
        _vaultWindow.WithdrawRequested += (id, x, y) => _ = VaultActionAsync(VaultAction.Withdraw, id, x, y);
        _vaultWindow.ZenRequested += amount => _ = VaultActionAsync(VaultAction.Zen, zenAmount: amount);
        _vaultWindow.LockRequested += (action, pin, password) => _ = VaultLockAsync(action, pin, password); // decisão #110
        _vaultWindow.Closed += () =>
        {
            _vaultNpc = null;
            _inventoryWindow.VaultOpen = false;
        };
        _hud.AddWindow(_vaultWindow);
        _inventoryWindow.ExternalHeld = () => _vaultWindow.Held;
        _inventoryWindow.ExternalDropRequested += (x, y) =>
        {
            if (_vaultWindow.Held is { } held) _ = VaultActionAsync(VaultAction.Withdraw, held.ItemId, x, y);
        };
        _inventoryWindow.DepositRequested += id => _ = VaultActionAsync(VaultAction.Deposit, id);

        // Máquina do Caos (decisão #71): mesma posição do baú, à esquerda da mochila.
        var chaos = new ChaosMachineWindow(new Vector2(GetViewport().GetVisibleRect().Size.X - 300 - 8 - (ChaosMixRules.Columns * ChaosMachineWindow.Cell + 24) - 8, 40), _hud);
        _chaosWindow = chaos;
        chaos.BagHeld = () => _inventoryWindow.Held;
        chaos.Tooltip = _inventoryWindow.TooltipLines;
        chaos.CharacterZen = () => _inventoryWindow.Data.Zen;
        chaos.AddRequested += (item, x, y) =>
        {
            if (item.IsEquipped) _hud.Log("Desequipe o item antes de colocar na máquina.", UiStyle.TextDim);
            else if (!chaos.Add(item, x, y)) _hud.Log("Não cabe nesse lugar da máquina.", UiStyle.TextDim);
            _inventoryWindow.CancelHold();
        };
        chaos.RemoveRequested += chaos.Remove;
        chaos.Changed += () => _inventoryWindow.RefreshMachineMarks();
        chaos.MixRequested += (npcId, ids) => _ = ChaosMixAsync(npcId, ids);
        chaos.Closed += () =>
        {
            _chaosNpc = null;
            _inventoryWindow.ChaosOpen = false;
            _inventoryWindow.RefreshMachineMarks();
        };
        _hud.AddWindow(chaos);
        _inventoryWindow.InMachine = chaos.Contains;
        _inventoryWindow.MachineAddRequested += id =>
        {
            var item = _inventoryWindow.Data.Items.FirstOrDefault(i => i.ItemId == id);
            if (item.ItemId != Guid.Empty && !chaos.Add(item)) _hud.Log("A máquina do Caos está cheia.", UiStyle.TextDim);
        };
        _inventoryWindow.MachineRemoveRequested += chaos.Remove;

        _inventoryWindow.UseRequested += id => _ = UseItemAsync(id);
        _inventoryWindow.JewelRequested += (jewel, target) => _ = ApplyJewelAsync(jewel, target);
        _hud.PotionPressed += UsePotion;
        UpdatePotionSlots();
    }

    private void SpawnNpcs(int mapId)
    {
        foreach (var npc in ShopCatalog.Npcs.Values.Where(n => n.MapId == mapId))
            _npcs[npc.NpcId] = new Npc(this, npc);
    }

    private const string NpcCompanionBuilder = "res://Tools/npc_companheiros.gd";
    private const float CompanionWallHeight = 1.8f; // a mesma altura das caixas da grade (decisão #157)

    /// <summary>As barreiras dos objetos de NPC: seguram o herói, mas o raio do mouse não as vê (ver SkipNewScenery).</summary>
    private readonly Godot.Collections.Array<Rid> _companionWalls = new();

    /// <summary>
    /// O objeto que dá sentido ao NPC, colado nele: os baús do Guardião do Baú, como no MU (lá fazem parte do próprio
    /// NPC). Quem tem o quê está em Assets/Models/Npcs/companheiros.json. Fica no pé do NPC e não gira com ele.
    /// Decisão do Diretor (#167, "Barrar o herói"): o herói não atravessa esses objetos, embora a grade do original
    /// deixe os tiles livres. Por isso eles entram ANTES de a malha de navegação ser gerada, dentro da região: o caminho
    /// já sai contornando. Cada peça ganha duas caixas: a do clique (justa, com o id do NPC: clicar no baú é clicar no
    /// Guardião) e a da barreira (até 1,8 m, invisível para o mouse, para o clique no chão atrás dela não parar no ar).
    /// </summary>
    private void SpawnNpcCompanions(NavigationRegion3D navRegion, int mapId)
    {
        _companionWalls.Clear();
        if (!ResourceLoader.Exists(NpcCompanionBuilder)) return;
        var builder = GD.Load<GDScript>(NpcCompanionBuilder);
        foreach (var npc in ShopCatalog.Npcs.Values.Where(n => n.MapId == mapId))
        {
            var companion = builder.Call("build", npc.NpcId).As<Node3D>();
            if (companion is null) continue;
            var offset = companion.Position;
            navRegion.AddChild(companion);
            companion.GlobalPosition = (LogicalToWorld(npc.X, npc.Y) with { Y = 0 }) + offset;

            var click = new StaticBody3D { Name = "Clique", CollisionLayer = ClickLayer, CollisionMask = 0 };
            click.SetMeta("npc", npc.NpcId);
            var wall = new StaticBody3D { Name = "Barreira", CollisionMask = 0 };
            var toCompanion = companion.GlobalTransform.AffineInverse();
            foreach (var part in companion.GetChildren().OfType<Node3D>())
            {
                Aabb? box = null;
                foreach (var mesh in part.FindChildren("*", "MeshInstance3D", true, false).Append(part).OfType<MeshInstance3D>())
                {
                    var local = toCompanion * mesh.GlobalTransform * mesh.GetAabb();
                    box = box is { } known ? known.Merge(local) : local;
                }
                if (box is not { } found || found.Size.Y < 0.3f) continue; // moedas no chão: nem clique, nem barreira
                click.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = found.Size }, Position = found.GetCenter() });
                wall.AddChild(new CollisionShape3D
                {
                    Shape = new BoxShape3D { Size = new Vector3(found.Size.X, CompanionWallHeight, found.Size.Z) },
                    Position = new Vector3(found.GetCenter().X, CompanionWallHeight / 2f, found.GetCenter().Z),
                });
            }
            companion.AddChild(click);
            companion.AddChild(wall);
            _companionWalls.Add(wall.GetRid());
        }
    }

    /// <summary>Clique num NPC: anda até ele; perto, abre a loja (ver <see cref="TickNpcInteraction"/>).</summary>
    private bool TryClickNpc(Node? collider)
    {
        if (collider is null || !collider.HasMeta("npc")) return false;
        if (!_npcs.TryGetValue(collider.GetMeta("npc").AsInt32(), out var npc)) return false;
        _npcTarget = npc;
        _attackTarget = null;
        _pickupTarget = null;
        _moveTarget = null;
        return true;
    }

    /// <summary>Todo quadro de física: destino até o NPC clicado (ou null quando chegou e a loja abriu).</summary>
    private Vector3? TickNpcInteraction()
    {
        if (_npcTarget is not { } npc) return null;
        if (Flat(_player.GlobalPosition).DistanceTo(Flat(npc.Position)) > NpcTalkDistance) return npc.Position;
        _npcTarget = null;
        FaceTowards(npc.Position);
        npc.FaceTowards(_player.GlobalPosition);
        if (npc.Template.Kind == NpcKind.Vault) _ = OpenVaultAsync(npc);
        else if (npc.Template.Kind == NpcKind.ChaosMachine) OpenChaosMachine(npc);
        else if (npc.Template.Kind == NpcKind.GuildMaster) OpenGuildMaster(); // decisão #97
        else if (npc.Template.Kind is NpcKind.BloodCastle or NpcKind.Archangel) TalkBloodCastleNpc(npc.Template.Kind); // decisão #100
        else if (npc.Template.Kind == NpcKind.DevilSquare) TalkCharon(); // decisão #101
        else if (npc.Template.Kind == NpcKind.ChaosCastle) TalkChaosGuard(); // decisão #102
        else if (npc.Template.Kind == NpcKind.CastleSiege) TalkSiegeGuard(); // decisão #103
        else if (npc.Template.Kind == NpcKind.CastleLord) TalkCastleLord(); // decisão #104
        else if (npc.Template.Kind == NpcKind.GoldenArcher) _ = ShopActionAsync(() => _inventory.QuestAsync(npc.Template.NpcId, 0)); // decisão #115: entrega as Renas
        else _ = OpenShopAsync(npc);
        return null;
    }

    private void TickEconomy(double delta)
    {
        _potionCooldown -= delta;
        foreach (var npc in _npcs.Values) npc.Tick(delta);
        if (_shopWindow.IsQuestNpc) // decisão #87: o texto da missão segue a ficha
            _shopWindow.SetQuestText(QuestRules.Describe((CharacterClass)GameSession.ActiveCharacterClass, _stats.QuestState, _shopWindow.NpcId));
        _vaultWindow.Tick();
        _chaosWindow!.Tick();
        if (_chaosNpc is { } chaosNpc && Flat(_player.GlobalPosition).DistanceTo(Flat(chaosNpc.Position)) > NpcLeaveDistance)
            _chaosWindow.Close();
        if (_vaultNpc is { } vaultNpc && Flat(_player.GlobalPosition).DistanceTo(Flat(vaultNpc.Position)) > NpcLeaveDistance)
            _vaultWindow.Close();
        // Afastou da loja (andou, morreu, voltou pra cidade de pergaminho): fecha, como no MU.
        if (_shopNpc is { } open && Flat(_player.GlobalPosition).DistanceTo(Flat(open.Position)) > NpcLeaveDistance)
            _shopWindow.Close();
    }

    private async System.Threading.Tasks.Task OpenShopAsync(Npc npc)
    {
        await SyncPositionAsync();
        var (success, message, stock) = await _inventory.GetShopAsync(npc.Template.NpcId);
        if (!success)
        {
            _hud.Log(message, UiStyle.TextDim);
            return;
        }
        _shopNpc = npc;
        _inventoryWindow.ShopOpen = true;
        _shopWindow.Open(npc.Template.NpcId, message, stock);
        if (!_inventoryWindow.Visible) _inventoryWindow.Toggle(); // a mochila abre junto, pra vender arrastando
        npc.Greet();
    }

    /// <summary>Chaos Goblin (decisão #71): abre a máquina e a mochila; nada vai pro servidor até "Combinar".</summary>
    private void OpenChaosMachine(Npc npc)
    {
        _shopWindow.Close();
        _vaultWindow.Close();
        _inventoryWindow.CancelHold();
        _chaosNpc = npc;
        _inventoryWindow.ChaosOpen = true;
        _chaosWindow!.Open(npc.Template.NpcId);
        if (!_inventoryWindow.Visible) _inventoryWindow.Toggle();
        npc.Greet();
    }

    /// <summary>
    /// "Combinar": o servidor (ou a simulação offline) sorteia. Deu certo se apareceu item novo na
    /// mochila ou se o item do upgrade subiu de nível; senão, falhou (os itens se perderam).
    /// </summary>
    private async System.Threading.Tasks.Task ChaosMixAsync(int npcId, List<Guid> itemIds)
    {
        if (_dead) return;
        await SyncPositionAsync();
        var before = _inventoryWindow.Data.Items.ToDictionary(i => i.ItemId, i => i.UpgradeLevel);
        var message = "";
        var ok = await RunInventoryActionAsync(async () =>
        {
            var result = await _inventory.ChaosMixAsync(npcId, itemIds);
            message = result.Message;
            return result;
        }, logSuccess: false);
        if (!ok) return;

        var after = _inventoryWindow.Data.Items;
        var succeeded = after.Any(i => !before.ContainsKey(i.ItemId) || (itemIds.Contains(i.ItemId) && i.UpgradeLevel > before[i.ItemId]));
        _chaosWindow!.Clear();
        _hud.HideTooltip(); // a dica do item que estava na máquina não fica presa
        _hud.Log(message, succeeded ? UiStyle.Gold : JewelFailColor);
        ShowHeal(succeeded ? "Sucesso!" : "Falhou", succeeded ? UiStyle.Gold : JewelFailColor);
    }

    private async System.Threading.Tasks.Task OpenVaultAsync(Npc npc)
    {
        _shopWindow.Close();
        await SyncPositionAsync();
        var (success, message, inventory, vault) = await _inventory.VaultAsync(VaultAction.Open, npc.Template.NpcId);
        if (!success)
        {
            _hud.Log(message, UiStyle.TextDim);
            return;
        }
        _vaultNpc = npc;
        _inventoryWindow.VaultOpen = true;
        ApplyInventory(inventory);
        _vaultWindow.Open(npc.Template.NpcId, vault, VaultRules.WithdrawFee(_stats.Level));
        if (!_inventoryWindow.Visible) _inventoryWindow.Toggle();
        npc.Greet();
    }

    /// <summary>Ação de baú: o servidor responde com mochila e baú inteiros.</summary>
    private async System.Threading.Tasks.Task VaultActionAsync(VaultAction action, Guid itemId = default, int x = -1, int y = -1, long zenAmount = 0)
    {
        if (_vaultNpc is not { } npc || _inventoryBusy) return;
        _inventoryBusy = true;
        try
        {
            await SyncPositionAsync();
            var (success, message, inventory, vault) = await _inventory.VaultAsync(action, npc.Template.NpcId, itemId, x, y, zenAmount);
            if (!success) _hud.Log(message, UiStyle.TextDim);
            else if (action != VaultAction.Move) _hud.Log(message);
            if (success || inventory.Items.Count > 0) ApplyInventory(inventory);
            else _inventoryWindow.CancelHold();
            if (success || vault.Items.Count > 0 || vault.Zen > 0) _vaultWindow.SetVault(vault);
            else _vaultWindow.CancelHold();
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no baú: {e.Message}", UiStyle.TextDim);
            _inventoryWindow.CancelHold();
            _vaultWindow.CancelHold();
        }
        finally
        {
            _inventoryBusy = false;
        }
    }

    /// <summary>Decisão #110: senha do baú (só online — o baú offline não tem senha).</summary>
    private async System.Threading.Tasks.Task VaultLockAsync(byte action, string pin, string password)
    {
        if (_vaultNpc is not { } npc || _inventoryBusy) return;
        if (GameSession.Connection is not { } connection)
        {
            _hud.Log("A senha do baú só existe no jogo online.", UiStyle.TextDim);
            return;
        }
        _inventoryBusy = true;
        try
        {
            await SyncPositionAsync();
            var (success, message, inventory, vault) = await connection.SendVaultLockAsync(npc.Template.NpcId, action, pin, password);
            _hud.Log(message, success ? UiStyle.Text : UiStyle.TextDim);
            if (success)
            {
                ApplyInventory(inventory);
                _vaultWindow.SetVault(vault);
            }
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no baú: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _inventoryBusy = false;
        }
    }

    /// <summary>Compra/venda: o servidor confere a distância pela posição que ele conhece — manda a atual antes.</summary>
    private async System.Threading.Tasks.Task ShopActionAsync(
        Func<System.Threading.Tasks.Task<(bool Success, string Message, InventoryData Inventory)>> action)
    {
        await SyncPositionAsync();
        await RunInventoryActionAsync(action);
    }

    private async System.Threading.Tasks.Task SyncPositionAsync()
    {
        if (!Online) return;
        var logical = WorldToLogical(_player.GlobalPosition);
        if (logical != _lastSentLogical) await SendMoveAsync(logical);
    }

    // --- consumíveis ----------------------------------------------------------------------------

    /// <summary>Q (0) usa a primeira poção de vida da mochila; W (1), a primeira de mana.</summary>
    private void UsePotion(int index)
    {
        if (_dead || _potionCooldown > 0) return;
        if (PotionStack(index) is not { } stack)
        {
            _hud.Log(index == 0 ? "Sem poção de vida na mochila (Lumen vende, perto da fonte)." : "Sem poção de mana na mochila (Lumen vende, perto da fonte).", UiStyle.TextDim);
            return;
        }
        _ = UseItemAsync(stack.ItemId);
    }

    /// <summary>Pilha que o atalho usa: a poção mais fraca primeiro (guarda as grandes), maçã por último.</summary>
    private InventoryItemData? PotionStack(int index)
    {
        var effect = index == 0 ? ConsumableEffect.HealHpPercent : ConsumableEffect.HealMpPercent;
        var candidates = _inventoryWindow.Data.Items
            .Where(i => !i.IsEquipped && ConsumableCatalog.Definitions.TryGetValue(i.TemplateId, out var c) && c.Effect == effect)
            .OrderBy(i => i.TemplateId == 30 ? 1 : 0).ThenBy(i => i.TemplateId).ThenBy(i => i.GridY).ThenBy(i => i.GridX)
            .ToList();
        return candidates.Count > 0 ? candidates[0] : null;
    }

    private void UpdatePotionSlots()
    {
        for (var index = 0; index < 2; index++)
        {
            var effect = index == 0 ? ConsumableEffect.HealHpPercent : ConsumableEffect.HealMpPercent;
            var total = _inventoryWindow.Data.Items
                .Where(i => !i.IsEquipped && ConsumableCatalog.Definitions.TryGetValue(i.TemplateId, out var c) && c.Effect == effect)
                .Sum(i => i.Quantity);
            var next = PotionStack(index);
            var icon = ItemVisuals.Icon(Items.Slots.Consumable, next?.TemplateId ?? (index == 0 ? 31 : 33));
            var name = index == 0 ? "Poção de vida" : "Poção de mana";
            _hud.SetPotionSlot(index, icon, total, $"{(index == 0 ? "Q" : "W")} — {name}: {total} na mochila{(next is { } n ? $"\nPróxima: {n.Name}" : "")}");
        }
    }

    private async System.Threading.Tasks.Task UseItemAsync(Guid itemId)
    {
        if (_dead) return;
        var item = _inventoryWindow.Data.Items.FirstOrDefault(i => i.ItemId == itemId);
        if (item.ItemId == Guid.Empty || !ConsumableCatalog.Definitions.TryGetValue(item.TemplateId, out var definition)) return;
        _potionCooldown = PotionCooldown;

        if (!Online)
        {
            // Offline: mesmas recusas do servidor (HP/MP cheio), depois gasta 1 e aplica o efeito aqui.
            if (definition.Effect == ConsumableEffect.HealHpPercent && _stats.CurrentHp >= _stats.MaxHp) { _hud.Log("Seu HP já está cheio.", UiStyle.TextDim); return; }
            if (definition.Effect == ConsumableEffect.HealMpPercent && _stats.CurrentMp >= _stats.MaxMp) { _hud.Log("Seu MP já está cheio.", UiStyle.TextDim); return; }
            if (!await RunInventoryActionAsync(() => _inventory.UseAsync(itemId), logSuccess: definition.Effect == ConsumableEffect.LearnSkill)) return;
            if (definition.Effect == ConsumableEffect.LearnSkill) _hud.HideTooltip(); // o pergaminho/orbe sumiu (decisão #79)
            switch (definition.Effect)
            {
                case ConsumableEffect.HealHpPercent:
                    ShowHeal($"+{_stats.HealHpFraction(definition.Amount)}", HealColor);
                    break;
                case ConsumableEffect.HealMpPercent:
                    ShowHeal($"+{_stats.HealMpFraction(definition.Amount)}", UiStyle.Mp);
                    break;
                case ConsumableEffect.ReturnToTown:
                    var (_, x, y) = MapCatalog.RespawnPoint(GameSession.MapId);
                    ReturnToTown(new Vector2I(x, y));
                    break;
            }
            RefreshStatsUi();
            return;
        }

        var ok = await RunInventoryActionAsync(() => _inventory.UseAsync(itemId),
            logSuccess: definition.Effect is ConsumableEffect.LearnSkill or ConsumableEffect.StatFruit or ConsumableEffect.Antidote or ConsumableEffect.Ale
                or ConsumableEffect.OpenBox); // #110/#114/#115
        if (!ok) return;
        if (definition.Effect == ConsumableEffect.LearnSkill) _hud.HideTooltip();
        switch (definition.Effect)
        {
            case ConsumableEffect.HealHpPercent:
                ShowHeal("+HP", HealColor);
                break;
            case ConsumableEffect.HealMpPercent:
                ShowHeal("+MP", UiStyle.Mp);
                break;
            case ConsumableEffect.ReturnToTown:
                var (_, x, y) = MapCatalog.RespawnPoint(GameSession.MapId);
                ReturnToTown(new Vector2I(x, y));
                break;
        }
        await RefreshStatsAsync();
    }

    /// <summary>
    /// Joia solta num item (decisão #70). Quem sorteia é o servidor (ou a simulação offline); aqui
    /// só comparamos o nível antes/depois pra mostrar sucesso (dourado) ou falha (vermelho).
    /// </summary>
    private async System.Threading.Tasks.Task ApplyJewelAsync(Guid jewelId, Guid targetId)
    {
        if (_dead) return;
        var before = _inventoryWindow.Data.Items.FirstOrDefault(i => i.ItemId == targetId).UpgradeLevel;
        var message = "";
        var ok = await RunInventoryActionAsync(async () =>
        {
            var result = await _inventory.ApplyJewelAsync(jewelId, targetId);
            message = result.Message;
            return result;
        }, logSuccess: false);
        if (!ok) return;

        var after = _inventoryWindow.Data.Items.FirstOrDefault(i => i.ItemId == targetId).UpgradeLevel;
        if (after > before)
        {
            _hud.Log(message, UiStyle.Gold);
            ShowHeal($"+{after}!", UiStyle.Gold);
        }
        else
        {
            _hud.Log(message, JewelFailColor);
            ShowHeal("Falhou", JewelFailColor);
        }
    }

    private static readonly Color JewelFailColor = new(0.95f, 0.3f, 0.25f);

    /// <summary>Pergaminho de retorno: o servidor já mudou a posição; aqui o herói "teleporta" e para tudo.</summary>
    private void ReturnToTown(Vector2I logical)
    {
        _attackTarget = null;
        _pickupTarget = null;
        _npcTarget = null;
        _moveTarget = null;
        _player.Velocity = Vector3.Zero;
        _player.GlobalPosition = LogicalToWorld(logical.X, logical.Y);
        _spawnSnapped = false; // reencaixa na malha de navegação
        _spawnWaitFrames = 0;
        GameSession.PositionX = logical.X;
        GameSession.PositionY = logical.Y;
        _lastSentLogical = logical;
        UpdateCamera(0);
        Play("Idle", restart: true);
        _hud.Log($"Você voltou pra cidade de {CurrentMapName}.", UiStyle.Gold);
        ShowHeal("Retorno", UiStyle.Gold);
    }

    /// <summary>Número verde/azul subindo sobre o herói (cura) — o mesmo estilo do número de dano.</summary>
    private void ShowHeal(string text, Color color)
    {
        var label = new Label3D
        {
            Text = text, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 52, OutlineSize = 12,
            Modulate = color.Lightened(0.25f), NoDepthTest = true,
        };
        AddChild(label);
        label.GlobalPosition = _player.GlobalPosition + new Vector3(-0.4f, 2.3f, 0);
        var tween = label.CreateTween();
        tween.TweenProperty(label, "global_position", label.GlobalPosition + new Vector3(0, 1.1f, 0), 0.9);
        tween.Parallel().TweenProperty(label, "modulate:a", 0f, 0.9);
        tween.TweenCallback(Callable.From(label.QueueFree));
    }

    /// <summary>
    /// NPC fixo de Lorencia (decisão #68). Modelo 3D animado em Assets/Models/Npcs/{arquivo}.glb
    /// (gerado na Tripo seguindo a aparência do NPC original, só no nosso estilo — decisão #67),
    /// nome e função em cima, clicável. Sem o arquivo, um boneco provisório colorido.
    /// </summary>
    private sealed class Npc
    {
        private static readonly Dictionary<int, (string File, Color Placeholder)> Looks = new()
        {
            [1] = ("hanzo", new Color(0.45f, 0.28f, 0.16f)),
            [2] = ("lumen", new Color(0.70f, 0.14f, 0.14f)),
            [3] = ("vault_guardian", new Color(0.25f, 0.32f, 0.55f)),
            // Noria (decisão #76).
            [4] = ("chaos_goblin", new Color(0.30f, 0.55f, 0.25f)),
            [5] = ("elf_lala", new Color(0.35f, 0.65f, 0.35f)),
            [6] = ("eo", new Color(0.25f, 0.45f, 0.25f)),
            [7] = ("vault_guardian", new Color(0.25f, 0.32f, 0.55f)),
            [8] = ("caren", new Color(0.25f, 0.35f, 0.65f)), // Devias (decisão #77)
            [9] = ("pasi", new Color(0.7f, 0.15f, 0.15f)),   // Lorencia, a maga (decisão #79)
            // Rodada #167: os NPCs de Lorencia que ainda eram boneco provisório.
            [10] = ("trainer", new Color(0.55f, 0.25f, 0.20f)),      // Treinador (PetRules.TrainerNpcId)
            [12] = ("marlon", new Color(0.75f, 0.75f, 0.80f)),       // Marlon (QuestRules.MarlonNpcId)
            [13] = ("vault_guardian", new Color(0.25f, 0.32f, 0.55f)), // o segundo baú de Lorencia (decisão #118)
            [41] = ("chaos_guard", new Color(0.35f, 0.12f, 0.12f)),  // Guarda do Caos
            // O Armeiro de Lorencia (pedido do Diretor, 2026-12-09): o mercador viajante da vendinha, arte nova do Tripo por
            // texto (rig e Idle do Tripo, montado por Tools/Blender/npcs/montar_npc.py, 1,89 m como o Eo), com o búfalo de carga atrás.
            [ShopCatalog.ArmorerNpcId] = ("mercador", new Color(0.40f, 0.40f, 0.48f)),
        };

        /// <summary>
        /// Para onde o NPC olha parado (ponto lógico do mapa); quem não está aqui olha para o sul (+Z), para a praça. O Armeiro
        /// (2026-12-09) fica fora da cidade e olha para a cabeceira de fora da ponte leste, de frente para quem sai.
        /// </summary>
        private static readonly Dictionary<int, (int X, int Y)> LooksAt = new()
        {
            [ShopCatalog.ArmorerNpcId] = (MapCatalog.FromTile(172), MapCatalog.FromTile(128)),
        };

        /// <summary>
        /// NPC que trabalha no lugar em vez de ficar parado (rodada #167): o Hanzo forjando na bigorna, como o
        /// ferreiro do MU. Tudo o que é dele fica aqui, no espaço do modelo (frente = +Z, metros): a animação que
        /// roda sem parar, para onde o modelo olha e quanto ele sai do centro do tile (só o desenho e o corpo de
        /// clique; a posição lógica não muda), o ponto da batida, os instantes das batidas dentro do ciclo e a malha
        /// que só aparece no trabalho. Os números vêm de Tools/Blender/hanzo_forja.py (STRIKE, HIT_FRAMES) e da
        /// posição da bigorna, que é o objeto do NPC em Assets/Models/Npcs/companheiros.json (decisão #176); mudar um
        /// sem o outro tira o martelo de cima da peça.
        /// Quem trabalha não se vira para o herói nem cumprimenta: no MU o ferreiro continua batendo.
        /// </summary>
        private sealed record WorkLook(string Animation, float YawDegrees, Vector3 Offset, Vector3 Strike, float[] Hits, string OnlyAtWork);

        private static readonly Dictionary<int, WorkLook> Works = new()
        {
            // Hanzo (decisão #176, pedido do Diretor: de frente, como o ferreiro do MU, e não de costas para a câmera):
            // olha para leste, 14 graus para o norte, 0,27 m a oeste e 0,06 m ao sul do centro do tile; a bigorna é o
            // objeto dele (companheiros.json, NPC 1), 0,51 m à frente, e o martelo bate 0,43 m à frente.
            [1] = new WorkLook("Work", 104f, new Vector3(-0.27f, 0f, 0.06f), new Vector3(0f, 0.964f, 0.43f),
                               new[] { 0.25f, 1.00f, 1.75f }, "Lamina"),
        };

        /// <summary>
        /// Abre o modelo do NPC. O normal é a cena já importada pelo editor; um .glb novo, que o editor ainda não
        /// importou (o jogo aberto pelo .bat não importa nada), é lido direto do arquivo, com a animação dele.
        /// O mesmo vale para um .glb regravado depois da última importação: se a cena importada não tem a
        /// animação pedida em <paramref name="needs"/>, o arquivo é lido direto.
        /// </summary>
        private static Node3D? LoadModel(string path, string? needs = null)
        {
            // Rodada 167: o carregador único já lê o arquivo direto quando a importação está mais velha que ele.
            Node3D? imported = LoadModelScene(path);
            if (imported is not null && (needs is null || HasAnimation(imported, needs))) return imported;
            var fromFile = ReadGlb(path);
            if (fromFile is null) return imported;
            imported?.Free();
            return fromFile;
        }

        private static Node3D? ReadGlb(string path)
        {
            if (!Godot.FileAccess.FileExists(path)) return null;
            var document = new GltfDocument();
            var state = new GltfState();
            if (document.AppendFromFile(ProjectSettings.GlobalizePath(path), state) != Error.Ok) return null;
            return document.GenerateScene(state) as Node3D;
        }

        private static bool HasAnimation(Node model, string name) =>
            model.FindChild("AnimationPlayer", true, false) is AnimationPlayer player && player.HasAnimation(name);

        private readonly StaticBody3D _root;
        private readonly Node3D _visual;
        private readonly AnimationPlayer? _anim;
        private readonly WorkLook? _work;          // preenchido só quando a animação de trabalho existe no modelo
        private CpuParticles3D? _sparks;
        private OmniLight3D? _flash;
        private double _workTime;
        private float _targetYaw;

        public NpcTemplate Template { get; }
        public Vector3 Position => _root.GlobalPosition;

        public Npc(Game game, NpcTemplate template)
        {
            Template = template;
            (string File, Color Placeholder) look = Looks.TryGetValue(template.NpcId, out var l) ? l : ("", new Color(0.5f, 0.5f, 0.5f));
            _root = new StaticBody3D { Name = $"Npc_{template.Name}" };
            _root.SetMeta("npc", template.NpcId);
            var shape = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.45f, Height = 1.9f }, Position = new Vector3(0, 0.95f, 0) };
            _root.AddChild(shape);

            Works.TryGetValue(template.NpcId, out var work);
            var model = look.File == "" ? null : LoadModel($"res://Assets/Models/Npcs/{look.File}.glb", work?.Animation);
            if (model is not null)
            {
                _visual = model;
                _anim = _visual.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
                if (work is not null && _anim is not null && _anim.HasAnimation(work.Animation)) _work = work;
                foreach (var hidden in Works.Values.Select(w => w.OnlyAtWork).Distinct())
                    foreach (var mesh in _visual.FindChildren($"{hidden}*", "MeshInstance3D", true, false))
                        ((MeshInstance3D)mesh).Visible = _work is not null && _work.OnlyAtWork == hidden;
                if (_work is not null)
                {
                    _anim!.GetAnimation(_work.Animation).LoopMode = Animation.LoopModeEnum.Linear;
                    _anim.Play(_work.Animation);
                    _workTime = _anim.CurrentAnimationPosition;
                }
                else if (_anim is not null && _anim.HasAnimation("Idle"))
                {
                    _anim.GetAnimation("Idle").LoopMode = Animation.LoopModeEnum.Linear;
                    _anim.Play("Idle");
                    _anim.Seek(template.NpcId * 0.7, true); // os dois não respiram em sincronia
                }
            }
            else
            {
                _visual = new Node3D();
                var material = new StandardMaterial3D { AlbedoColor = look.Placeholder, Roughness = 0.8f };
                _visual.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.5f }, Position = new Vector3(0, 0.75f, 0), MaterialOverride = material });
                _visual.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f }, Position = new Vector3(0, 1.65f, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.75f, 0.6f) } });
            }
            _visual.Name = "Visual";
            _root.AddChild(_visual);

            // Quem trabalha fica virado para o serviço e um pouco fora do centro do tile: o corpo de clique e o nome
            // acompanham o desenho; a posição lógica (a que o servidor conhece e a que abre a loja) é a do tile.
            var offset = _work?.Offset ?? Vector3.Zero;
            if (_work is not null)
            {
                _visual.Position = offset;
                _visual.Rotation = new Vector3(0, Mathf.DegToRad(_work.YawDegrees), 0);
                shape.Position += offset;
                BuildSparks(offset + new Basis(Vector3.Up, Mathf.DegToRad(_work.YawDegrees)) * _work.Strike);
            }

            var label = new Label3D
            {
                Text = $"{template.Name}\n<{template.Title}>", Position = offset + new Vector3(0, 2.25f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 36, OutlineSize = 9,
                Modulate = new Color(0.55f, 0.85f, 1f), NoDepthTest = true,
            };
            _root.AddChild(label);

            game.AddChild(_root);
            _root.GlobalPosition = LogicalToWorld(template.X, template.Y) with { Y = 0 };
            // Olham pra praça (sul, +Z), onde o herói nasce; quem tem um ponto em LooksAt olha para ele.
            _targetYaw = 0;
            if (LooksAt.TryGetValue(template.NpcId, out var at)) FaceTowards(LogicalToWorld(at.X, at.Y));
            _root.Rotation = new Vector3(0, _targetYaw, 0);
        }

        public void FaceTowards(Vector3 point)
        {
            if (_work is not null) return; // continua no serviço
            var d = new Vector2(point.X - _root.GlobalPosition.X, point.Z - _root.GlobalPosition.Z);
            if (d.LengthSquared() > 0.0001f) _targetYaw = Mathf.Atan2(d.X, d.Y);
        }

        public void Greet()
        {
            if (_work is not null) return;
            if (_anim is not null && _anim.HasAnimation("Greet"))
            {
                _anim.Play("Greet", customBlend: 0.2);
                _anim.Queue("Idle");
            }
        }

        public void Tick(double delta)
        {
            if (_work is not null)
            {
                TickWork();
                return;
            }
            var yaw = Mathf.LerpAngle(_root.Rotation.Y, _targetYaw, (float)Math.Min(1, delta * 6));
            _root.Rotation = new Vector3(0, yaw, 0);
        }

        /// <summary>Faíscas e clarão quente na peça, prontos uma vez e disparados a cada batida (nada é criado por batida).</summary>
        private void BuildSparks(Vector3 at)
        {
            var hot = new Color(1f, 0.62f, 0.2f);
            _sparks = new CpuParticles3D
            {
                Name = "Faiscas", Position = at, Emitting = false, OneShot = true, Explosiveness = 1f, Amount = 28, Lifetime = 0.45f,
                Mesh = new SphereMesh { Radius = 0.022f, Height = 0.044f, RadialSegments = 4, Rings = 2 },
                MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = hot,
                },
                EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.09f,
                Direction = Vector3.Up, Spread = 78f, InitialVelocityMin = 1.5f, InitialVelocityMax = 3.8f,
                Gravity = new Vector3(0, -9.8f, 0), ScaleAmountMin = 0.6f, ScaleAmountMax = 1.5f,
            };
            _root.AddChild(_sparks);
            _flash = new OmniLight3D
            {
                Name = "Clarao", Position = at + new Vector3(0, 0.12f, 0), LightColor = hot, LightEnergy = 0f, OmniRange = 2.4f,
                ShadowEnabled = false,
            };
            _root.AddChild(_flash);
        }

        /// <summary>Dispara as faíscas quando a animação passa por um instante de batida (o ciclo dá a volta: trata a emenda).</summary>
        private void TickWork()
        {
            if (_anim is null || _work is null || _sparks is null || _flash is null) return;
            var now = _anim.CurrentAnimationPosition;
            var before = _workTime;
            _workTime = now;
            if (now == before) return;
            foreach (var hit in _work.Hits)
            {
                var crossed = now > before ? before < hit && hit <= now : hit > before || hit <= now;
                if (!crossed) continue;
                _sparks.Restart();
                _sparks.Emitting = true;
                _flash.LightEnergy = 2.6f;
                _flash.CreateTween().TweenProperty(_flash, "light_energy", 0f, 0.16);
                break;
            }
        }
    }
}
