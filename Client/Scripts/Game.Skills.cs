using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Effects.Composicao;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Barra de habilidades (decisão #66, Era 4b): as habilidades da classe nos atalhos 1–0, com
/// os mesmos custos, requisitos e recarga do servidor (o catálogo é o mesmo arquivo), efeito
/// visual por tipo e, offline, o mesmo cálculo de dano. Como no MU (Diretor, 2026-12-09): a tecla
/// (ou o clique no atalho) escolhe a habilidade ativa e o botão direito no mundo a usa; segurar
/// repete. Golpe numa habilidade de alvo único vai no monstro sob o mouse (ou no alvo atual);
/// se ele estiver longe, o herói anda até ficar ao alcance e usa.
/// </summary>
public partial class Game
{
    private const float SkillReach = 7.0f;      // m (o servidor aceita até 8,4)

    /// <summary>Até onde o herói solta a habilidade: os golpes de arma de alvo único, de perto (2 ou 3 casas, como no original).</summary>
    private static float ReachOf(SkillTemplate s) =>
        ClassicSkills.WeaponStrikeTiles(s.SkillId) is { } tiles ? tiles * ClassicSkills.TileMeters : SkillReach;
    private const float AreaReach = 6.8f;       // m (o servidor atinge até 7,2)
    private const float AutoTargetRange = 10f;  // m — sem alvo escolhido, pega o monstro vivo mais perto

    /// <summary>Atalhos da barra; nulo = atalho vazio (o golpe da arma, quando a arma não dá golpe — decisão #85).</summary>
    private readonly List<SkillTemplate?> _skills = new();
    private readonly Dictionary<int, (double ReadyAt, double Total)> _skillCooldowns = new();
    private int _pendingSkill = -1;
    private bool _skillInFlight;
    private double _buffUntil;
    private string _buffName = "";
    private double _buffDamagePercent;

    /// <summary>Offline: multiplicador de dano do buff ativo (Grito de Guerra +20%), como o ActiveBuffRegistry do servidor.</summary>
    private double OfflineDamageBuff => _clock < _buffUntil ? 1 + _buffDamagePercent : 1;

    // Decisão #84: Defesa Maior / Dano Maior da elfa e a Barreira de Alma do mago (o que a gente lançou em si mesmo).
    private double _elfDefenseUntil, _elfDamageUntil, _barrierUntil, _barrierReduction;
    private int _elfDefenseBonus, _elfDamageBonus;
    private int ElfDefenseBonus => _clock < _elfDefenseUntil ? _elfDefenseBonus : 0;
    private int ElfDamageBonus => _clock < _elfDamageUntil ? _elfDamageBonus : 0;

    // Decisão #85: Fortaleza Maior do DK.
    private double _fortitudeUntil, _fortitudeBonus;

    /// <summary>Raio do "em volta" em unidades do mapa (o mesmo do servidor, PlayerReach.AreaRadius).</summary>
    private const float AreaRadiusUnits = 60f;

    /// <summary>O mesmo raio em metros (7,2 m): o tamanho dos efeitos de área do Golpe Giratório e do Golpe Furioso.</summary>
    private const float AreaRadiusMeters = AreaRadiusUnits * WorldScale;

    private void SetupSkillBar()
    {
        LoadCustomBar();
        _skillPicker = new PopupMenu { Name = "SkillPicker" };
        _skillPicker.IdPressed += id => AssignSlot(_pickerSlot, (int)id);
        _hud.Overlay.AddChild(_skillPicker);
        RestoreSelectedSkill();
        RebuildSkillBar();
        _hud.HotbarPressed += SelectSkillSlot; // Diretor, 2026-12-09: clicar no atalho escolhe (o botão direito no mundo usa)
        _hud.HotbarRightClicked += OpenSkillPicker;
        Vfx.Prewarm(this, _player.GlobalPosition, AreaRadiusMeters, CommonStrikeReaches); // VFX: o primeiro golpe com efeito não engasga
    }

    // --- Decisão #113: barra escolhida pelo jogador (botão direito no atalho), guardada por personagem neste computador ---
    private PopupMenu _skillPicker = null!;
    private int _pickerSlot;
    private readonly System.Collections.Generic.Dictionary<int, int> _customBar = new();
    private string CustomBarPath => $"user://barra_{GameSession.ActiveCharacterName}.cfg";

    private void LoadCustomBar()
    {
        _customBar.Clear();
        var file = new ConfigFile();
        if (file.Load(CustomBarPath) != Error.Ok) return;
        for (var i = 0; i < Hud.HotbarSlots; i++)
            if (file.HasSectionKey("barra", i.ToString())) _customBar[i] = file.GetValue("barra", i.ToString()).AsInt32();
    }

    private void SaveCustomBar()
    {
        var file = new ConfigFile();
        foreach (var (slot, skill) in _customBar) file.SetValue("barra", slot.ToString(), skill);
        file.Save(CustomBarPath);
    }

    private System.Collections.Generic.List<int> BarCandidates()
    {
        var (weapon, hasSkill, defense, _, left, leftSkill) = _barKey ?? (null, true, false, 0, null, true);
        return ClassicSkills.BarCandidates((CharacterClass)GameSession.ActiveCharacterClass, weapon, hasSkill, defense, _stats.LearnedSkills, left, leftSkill);
    }

    private void OpenSkillPicker(int slot)
    {
        _pickerSlot = slot;
        _skillPicker.Clear();
        foreach (var id in BarCandidates())
        {
            if (!SkillCatalog.Templates.TryGetValue(id, out var s)) continue;
            var learned = _stats.LearnedSkills.Contains(id) || ClassicSkills.IsWeaponSkill(id) || s.UnlockLevel <= 1 && s.RequiredAttributeAmount == 0;
            _skillPicker.AddItem(learned ? s.Name : $"{s.Name} (não aprendida)", id);
        }
        _skillPicker.AddSeparator();
        _skillPicker.AddItem("Voltar ao padrão", -1);
        _skillPicker.Position = (Vector2I)GetViewport().GetMousePosition() - new Vector2I(0, 24 * (_skillPicker.ItemCount + 1));
        _skillPicker.Popup();
    }

    private void AssignSlot(int slot, int skillId)
    {
        if (skillId < 0) _customBar.Clear();
        else
        {
            foreach (var other in _customBar.Where(kv => kv.Value == skillId).Select(kv => kv.Key).ToList()) _customBar.Remove(other);
            _customBar[slot] = skillId;
        }
        SaveCustomBar();
        _barKey = null;
        RebuildSkillBar();
    }

    /// <summary>A barra padrão com as escolhas do jogador por cima (cada habilidade aparece uma vez só).</summary>
    private System.Collections.Generic.List<int?> ApplyCustomBar(System.Collections.Generic.List<int?> bar)
    {
        while (bar.Count < Hud.HotbarSlots) bar.Add(null);
        var candidates = BarCandidates();
        foreach (var (slot, skill) in _customBar.OrderBy(kv => kv.Key))
        {
            if (slot >= Hud.HotbarSlots || !candidates.Contains(skill)) continue;
            var already = bar.IndexOf(skill);
            if (already >= 0 && already != slot) bar[already] = bar[slot];
            bar[slot] = skill;
        }
        return bar;
    }

    // decisão #107: arma, opção Skill e escudo com Defesa; duas armas (2026-12-09): a arma da esquerda e a opção Skill dela
    private (int? Weapon, bool Skill, bool Defense, int Learned, int? Left, bool LeftSkill)? _barKey;

    /// <summary>
    /// Monta a barra (decisão #85): DK e MG têm o golpe da arma equipada no 1º atalho, que muda quando troca de arma;
    /// o MG também tem as magias do mago e o Golpe Giratório do DK. Offline segue a classe escolhida (decisão #78).
    /// </summary>
    private void RebuildSkillBar()
    {
        var weaponItem = _inventoryWindow?.EquippedIn(Items.Slots.Weapon);
        var shieldItem = _inventoryWindow?.EquippedIn(Items.Slots.Shield);
        var weapon = weaponItem?.TemplateId;
        var key = (weapon, weaponItem is not { } w || ItemOptions.HasSkill(w.Options),
            shieldItem is { } sh && ShieldRules.GivesDefense(sh.TemplateId) && ItemOptions.HasSkill(sh.Options),
            _stats.LearnedSkills.Count, // decisão #113: aprendeu uma magia nova — as aprendidas vêm primeiro
            shieldItem is { } lw && DualWieldRules.IsWeapon(lw.TemplateId) ? lw.TemplateId : (int?)null, // duas armas: o golpe da esquerda também
            shieldItem is not { } ls || ItemOptions.HasSkill(ls.Options));
        if (key == _barKey && _skills.Count > 0) return;
        _barKey = key;
        var characterClass = (CharacterClass)GameSession.ActiveCharacterClass;
        _skills.Clear();
        _skills.AddRange(ApplyCustomBar(ClassicSkills.Bar(characterClass, weapon, key.Item2, key.Item3, _stats.LearnedSkills, key.Item5, key.Item6)).Take(Hud.HotbarSlots)
            .Select(id => id is { } skillId && SkillCatalog.Templates.TryGetValue(skillId, out var s) ? s : (SkillTemplate?)null));
        for (var i = 0; i < Hud.HotbarSlots; i++)
        {
            if (i < _skills.Count && _skills[i] is { } s)
                _hud.SetHotbarSlot(i, SkillIcon(s), Abbreviation(s.Name), TypeColor(s.Type), SkillTooltip(s));
            else
            {
                _hud.SetHotbarSlot(i, null, "", new Color(0.3f, 0.3f, 0.3f), i == 0 && _skills.Count > 0
                    ? "Golpe da arma: esta arma não dá golpe. As espadas e os machados dão (como no original)." : "");
                _hud.SetHotbarState(i, false, false, 0, 0);
            }
        }
    }

    // --- custos e estado (mesmas contas de SkillService.ValidateAndConsumeAsync) ------------------

    private int ManaCost(SkillTemplate s) => s.SkillId == SummonRules.SummonSkill
        ? SummonRules.Best(_stats.LearnedSkills, _stats.Energy)?.Mana ?? 0 // decisão #86: o MP da invocação que vai sair
        : s.ManaCostFor(_stats.MaxMp); // decisão #84: MP fixo do original no mago e na elfa
    private int AgCost(SkillTemplate s) => s.AgCostFor(_stats.MaxAg); // decisão #105: AG do original
    private double CooldownSeconds(SkillTemplate s) => s.CooldownBaseMs * Math.Max(0.5, 1 - _stats.Agility / 100.0) / 1000.0; // CombatFormulas.SkillCooldownMs

    private int AttributeValue(AttributeType attribute) => attribute switch
    {
        AttributeType.Strength => _stats.Strength, AttributeType.Agility => _stats.Agility,
        AttributeType.Vitality => _stats.Vitality, AttributeType.Energy => _stats.Energy, _ => int.MaxValue,
    };

    private string? LockReason(SkillTemplate s) =>
        !SkillLearningRules.Knows((CharacterClass)GameSession.ActiveCharacterClass, _stats.LearnedSkills, s.SkillId)
            ? $"{s.Name} ainda não foi aprendida. {SkillLearningRules.WhereToLearn(s.SkillId)}" : // decisão #79
        s.SkillId == DarkLordSkills.Earthquake && !HasHorse ? "O Terremoto só sai montado no Cavalo Sombrio." : // decisão #82
        s.SkillId == SummonRules.SummonSkill && SummonRules.Best(_stats.LearnedSkills, _stats.Energy) is null ? "Falta Energia pras invocações que você sabe." : // #86
        _stats.Level < s.UnlockLevel ? $"{s.Name} libera no nível {s.UnlockLevel}." :
        AttributeValue(s.RequiredAttribute) < s.RequiredAttributeAmount ? $"{s.Name} pede {s.RequiredAttributeAmount} de {AttributeName(s.RequiredAttribute)}." : null;

    private double CooldownLeft(SkillTemplate s) => _skillCooldowns.TryGetValue(s.SkillId, out var c) ? Math.Max(0, c.ReadyAt - _clock) : 0;

    private void TickSkillBar()
    {
        for (var i = 0; i < Hud.HotbarSlots; i++) (_barIds[i], _barUsable[i]) = (null, false);
        for (var i = 0; i < _skills.Count; i++)
        {
            if (_skills[i] is not { } s) continue;
            var left = CooldownLeft(s);
            var total = _skillCooldowns.TryGetValue(s.SkillId, out var c) ? c.Total : 1;
            var lacks = _stats.CurrentMp < ManaCost(s) || (AgCost(s) > 0 && _stats.CurrentAg < AgCost(s));
            var locked = LockReason(s) is not null;
            _hud.SetHotbarState(i, locked, lacks, left / Math.Max(0.01, total), left);
            if (i < Hud.HotbarSlots) (_barIds[i], _barUsable[i]) = (s.SkillId, !locked);
        }
        ReconcileSelectedSkill();
        TickSkillHold();

        var buffs = new List<string>();
        buffs.Add(GuildWarStatus); // decisão #98
        buffs.Add(ControlStatus); // decisão #106
        buffs.Add(MailStatus); // decisão #99
        buffs.Add(BloodCastleStatus); // decisão #100
        buffs.Add(DevilSquareStatus); // decisão #101
        buffs.Add(ChaosCastleStatus); // decisão #102
        buffs.Add(CastleSiegeStatus); // decisão #103
        if (_stats.PkLevel > 0) // decisão #94: o próprio PK e quanto falta pra baixar
            buffs.Add($"{PkRules.Label(_stats.PkLevel)} ({_stats.PkSecondsLeft / 3600}h{_stats.PkSecondsLeft % 3600 / 60:00})");
        if (_clock < _buffUntil) buffs.Add($"{_buffName} {Math.Ceiling(_buffUntil - _clock):0}s");
        if (_clock < _barrierUntil) buffs.Add($"Barreira de Alma {_barrierReduction:P0} {Math.Ceiling(_barrierUntil - _clock):0}s"); // decisão #84
        if (_clock < _elfDefenseUntil) buffs.Add($"Defesa Maior +{_elfDefenseBonus} {Math.Ceiling(_elfDefenseUntil - _clock):0}s");
        if (_clock < _elfDamageUntil) buffs.Add($"Dano Maior +{_elfDamageBonus} {Math.Ceiling(_elfDamageUntil - _clock):0}s");
        if (_clock < _fortitudeUntil) buffs.Add($"Fortaleza Maior +{_fortitudeBonus:P0} HP {Math.Ceiling(_fortitudeUntil - _clock):0}s"); // decisão #85
        else if (_stats.HpBonus > 0) { _stats.SetHpBonus(0); RefreshStatsUi(); } // offline: acabou
        buffs.Add(PetStatus); // decisão #82: corvo e cavalo
        _hud.SetBuffs(string.Join("   ", buffs.Where(t => t.Length > 0)));

        // Habilidade esperando o herói chegar perto do alvo.
        if (_pendingSkill >= 0)
        {
            if (_attackTarget is not { Alive: true } target || _dead) _pendingSkill = -1;
            else if (_pendingSkill >= _skills.Count || _skills[_pendingSkill] is not { } waiting) _pendingSkill = -1;
            else if (Flat(_player.GlobalPosition).DistanceTo(Flat(target.Position)) <= ReachOf(waiting))
            {
                var index = _pendingSkill;
                _pendingSkill = -1;
                UseSkillSlot(index);
            }
        }
    }

    // --- usar ------------------------------------------------------------------------------------

    private void UseSkillSlot(int index)
    {
        if (index < 0 || index >= _skills.Count || _dead || _skillInFlight) return;
        if (_skills[index] is not { } s)
        {
            SkillNotice(NoWeaponStrike);
            return;
        }
        if (LockReason(s) is { } locked) { SkillNotice(locked); return; }
        if (CooldownLeft(s) > 0.05) { SkillNotice($"{s.Name} recarregando ({CooldownLeft(s):0.0}s)."); return; }
        if (_stats.CurrentMp < ManaCost(s)) { SkillNotice($"MP insuficiente pra {s.Name} ({_stats.CurrentMp}/{ManaCost(s)})."); return; }
        if (AgCost(s) > 0 && _stats.CurrentAg < AgCost(s)) { SkillNotice($"AG insuficiente pra {s.Name} ({_stats.CurrentAg}/{AgCost(s)})."); return; }
        if (IsArcherySkill(s) && !HasBow) { SkillNotice($"Equipe um arco pra usar {s.Name}."); return; }
        if (IsArcherySkill(s) && !HasArrows) { SkillNotice(ArcheryRules.NoArrows); return; }

        if (s.SkillId == DarkLordSkills.Summon) { _ = CastSummonAsync(s); return; } // decisão #82
        if (s.SkillId == ClassicSkills.Teleport) { _ = CastTeleportAsync(s); return; } // decisão #84
        if (s.SkillId == SummonRules.SummonSkill) { _ = CastInvokeAsync(s); return; }   // decisão #86
        if (ClassicSkills.TargetsAlly(s.SkillId)) { _ = CastAllyAsync(s); return; }      // cura/buffs da elfa num jogador
        if (s.Type == SkillType.Buff) { _ = CastBuffAsync(s); return; }
        if (!ClassicSkills.NeedsTarget(s.SkillId, s.Type)) { _ = CastAreaAsync(s); return; } // em volta (o Terremoto também)

        if (_pvpTarget is { Dead: false } pvp && Online) { _ = CastOnPlayerAsync(s, pvp); return; } // decisão #94
        var target = _attackTarget is { Alive: true } t ? t : MonsterUnderMouse() ?? NearestMonster(AutoTargetRange);
        if (target is null)
        {
            SkillNotice(NoSkillTarget);
            return;
        }
        _attackTarget = target;
        if (Flat(_player.GlobalPosition).DistanceTo(Flat(target.Position)) > ReachOf(s))
        {
            _pendingSkill = index; // anda até ficar ao alcance (o alvo também vira o ataque normal)
            return;
        }
        _ = CastSingleAsync(s, target);
    }

    // --- Diretor, 2026-12-09: escolher × usar, como no MU ------------------------------------------
    // A tecla 1–0 (ou o clique no atalho) escolhe a habilidade ativa; o botão direito no mundo usa ela (UseSkillSlot, o
    // mesmo caminho de sempre); segurado, repete assim que a recarga, o MP/AG e o pedido em voo deixam. Só controle: o
    // servidor continua validando tudo.

    private const string SkillControlsHint = "1–9 escolhe a habilidade; botão direito usa; segure para repetir.";
    private const string NoWeaponStrike = "Esta arma não dá golpe — as espadas e os machados dão (Golpe Ascendente, Estocada, Ciclone, Corte, Golpe Descendente…).";
    private const string NoSkillTarget = "Nenhum alvo — use o botão direito em cima de um monstro.";

    /// <summary>Segurando: tentativa que não saiu (sem alvo, recusa do servidor) espera isto antes da próxima.</summary>
    private const double HoldRetrySeconds = 0.5;

    private int _selectedSlot = -1;
    /// <summary>A habilidade que o jogador escolheu (-1 = nenhuma: vale a primeira utilizável). Fora da barra (trocou de
    /// arma; online, as aprendidas ainda chegando), a seleção mostra a primeira utilizável e volta quando ela reaparece.</summary>
    private int _wantedSkillId = -1;
    private readonly int?[] _barIds = new int?[Hud.HotbarSlots];
    private readonly bool[] _barUsable = new bool[Hud.HotbarSlots];

    /// <summary>A escolha sobrevive à troca de mapa (a cena é recriada); outro personagem começa do zero.</summary>
    private static (string Character, int SkillId)? _rememberedSkill;

    private bool _skillHeld;
    private double _holdTriedAt = -1, _skillSpentAt = -1;
    private readonly HashSet<string> _holdNotices = new();

    /// <summary>
    /// Qual atalho fica escolhido: a habilidade pedida, se ainda está na barra; senão a primeira utilizável; senão a
    /// primeira que houver; -1 = barra vazia. Lógica pura (dá pra testar sem tela).
    /// </summary>
    /// <param name="bar">id da habilidade de cada atalho (nulo = vazio)</param>
    /// <param name="usable">o atalho pode ser usado agora (aprendida, nível e atributo)</param>
    /// <param name="wantedSkillId">a habilidade que o jogador escolheu; -1 = escolha automática</param>
    internal static int PickSelectedSlot(IReadOnlyList<int?> bar, IReadOnlyList<bool> usable, int wantedSkillId)
    {
        if (wantedSkillId >= 0)
            for (var i = 0; i < bar.Count; i++)
                if (bar[i] == wantedSkillId) return i;
        for (var i = 0; i < bar.Count; i++)
            if (bar[i] is not null && i < usable.Count && usable[i]) return i;
        for (var i = 0; i < bar.Count; i++)
            if (bar[i] is not null) return i;
        return -1;
    }

    /// <summary>A habilidade vai num alvo único (monstro ou jogador do PvP)? A mesma ordem de despacho de UseSkillSlot.</summary>
    private static bool AimsAtSingleTarget(SkillTemplate s) =>
        s.SkillId != DarkLordSkills.Summon && s.SkillId != ClassicSkills.Teleport && s.SkillId != SummonRules.SummonSkill
        && !ClassicSkills.TargetsAlly(s.SkillId) && s.Type != SkillType.Buff && ClassicSkills.NeedsTarget(s.SkillId, s.Type);

    private void RestoreSelectedSkill() =>
        _wantedSkillId = _rememberedSkill is { } r && r.Character == GameSession.ActiveCharacterName ? r.SkillId : -1;

    /// <summary>Tecla 1–0 ou clique no atalho: escolhe a habilidade ativa (não solta).</summary>
    private void SelectSkillSlot(int index)
    {
        if (index < 0 || index >= _skills.Count) return;
        if (_skills[index] is not { } s)
        {
            _hud.Log(NoWeaponStrike, UiStyle.TextDim);
            return;
        }
        _wantedSkillId = s.SkillId;
        _rememberedSkill = (GameSession.ActiveCharacterName, s.SkillId);
        _selectedSlot = index;
        _hud.SetHotbarSelected(index);
        if (LockReason(s) is { } locked) _hud.Log(locked, UiStyle.TextDim);
    }

    /// <summary>A cada quadro: a seleção segue a barra (trocou de arma, aprendeu, liberou pelo nível, mudou o atalho).</summary>
    private void ReconcileSelectedSkill()
    {
        var pick = PickSelectedSlot(_barIds, _barUsable, _wantedSkillId);
        if (pick == _selectedSlot) return;
        _selectedSlot = pick;
        _hud.SetHotbarSelected(pick);
    }

    /// <summary>Aviso da habilidade no log; com o botão direito segurado, cada texto aparece uma vez só.</summary>
    private void SkillNotice(string text)
    {
        if (_skillHeld && !_holdNotices.Add(text)) return;
        _hud.Log(text, UiStyle.TextDim);
    }

    private void PressSkillButton()
    {
        if (_dead) return;
        _skillHeld = true;
        _holdNotices.Clear();
        _holdTriedAt = _clock;
        UseSelectedSkill();
    }

    private void ReleaseSkillButton() => _skillHeld = false;

    /// <summary>Revisão de QA (2026-12-09): a janela do jogo perdeu o foco = o botão direito foi solto (a soltura não chega aqui).</summary>
    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationWMWindowFocusOut) ReleaseSkillButton();
    }

    /// <summary>
    /// O ponteiro está numa janela ou controle da interface que pegaria o clique (ele ou um pai com MouseFilter Stop)?
    /// Os contêineres de tela inteira do HUD são Ignore/Pass e não contam.
    /// </summary>
    private bool PointerOverInterface()
    {
        for (Node? node = GetViewport().GuiGetHoveredControl(); node is not null; node = node.GetParent())
            if (node is Control { MouseFilter: Control.MouseFilterEnum.Stop } control && control.IsVisibleInTree()) return true;
        return false;
    }

    /// <summary>Botão direito segurado: solta de novo quando a recarga, o MP/AG e o pedido em voo deixam (sem avisos a cada quadro).</summary>
    private void TickSkillHold()
    {
        if (!_skillHeld) return;
        if (_dead || !Input.IsMouseButtonPressed(MouseButton.Right)) { _skillHeld = false; return; }
        if (_skillInFlight || _pendingSkill >= 0) return; // um pedido por vez; andando até o alcance
        // Revisão de QA (2026-12-09): pausa com o ponteiro em cima da interface, com o menu do jogo aberto ou na contagem
        // de saída; de volta ao mundo com o botão ainda apertado, retoma.
        if (_leavingWorld || _leaveCountdown >= 0 || _systemMenu.Visible || PointerOverInterface()) return;
        if (_skillSpentAt < _holdTriedAt && _clock - _holdTriedAt < HoldRetrySeconds) return; // a última não saiu
        if (_selectedSlot < 0 || _selectedSlot >= _skills.Count || _skills[_selectedSlot] is not { } s) return;
        if (LockReason(s) is not null || CooldownLeft(s) > 0.05 || _stats.CurrentMp < ManaCost(s)
            || (AgCost(s) > 0 && _stats.CurrentAg < AgCost(s)) || (IsArcherySkill(s) && (!HasBow || !HasArrows))) return;
        _holdTriedAt = _clock;
        UseSelectedSkill();
    }

    /// <summary>
    /// Usa a habilidade ativa pelo cursor: alvo único vai no monstro sob o mouse (ou, com Ctrl, no jogador — decisão #94),
    /// senão no alvo atual; as outras (área, buff, invocação, teleporte, cura/buff da elfa) seguem UseSkillSlot, que já
    /// lê o mouse onde precisa (teleporte pro chão, elfa no jogador sob o mouse).
    /// </summary>
    private void UseSelectedSkill()
    {
        if (_dead) return;
        var index = _selectedSlot;
        if (index < 0 || index >= _skills.Count)
        {
            SkillNotice("Nenhuma habilidade escolhida — tecla 1–9 ou clique na barra.");
            return;
        }
        if (_skills[index] is not { } s || !AimsAtSingleTarget(s))
        {
            UseSkillSlot(index);
            return;
        }
        if (Online && Input.IsKeyPressed(Key.Ctrl) && PvpPlayerUnderMouse() is { } name
            && (_pvpTarget is { Dead: false } current && current.Name == name || StartPvp(name)))
        {
            UseSkillSlot(index);
            return;
        }
        if (MonsterUnderMouse() is { } monster)
        {
            _pvpTarget = null; // como o clique esquerdo num monstro
            _attackTarget = monster;
            _moveTarget = null;
            _pickupTarget = null;
            _npcTarget = null;
            UseSkillSlot(index);
            return;
        }
        if ((Online && _pvpTarget is { Dead: false }) || _attackTarget is { Alive: true })
        {
            UseSkillSlot(index);
            return;
        }
        SkillNotice(NoSkillTarget);
    }

    /// <summary>Decisão #94: o jogador sob o mouse só na camada dos jogadores (o monstro na frente não atrapalha), como o Ctrl+clique.</summary>
    private string? PvpPlayerUnderMouse()
    {
        var mouse = GetViewport().GetMousePosition();
        var from = _camera.ProjectRayOrigin(mouse);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + _camera.ProjectRayNormal(mouse) * 300f, collisionMask: 2));
        return hit.Count > 0 && hit["collider"].As<Node>() is { } p && p.HasMeta("player") ? p.GetMeta("player").AsString() : null;
    }

    private async System.Threading.Tasks.Task CastSingleAsync(SkillTemplate s, Monster target)
    {
        _skillInFlight = true;
        try
        {
            FaceTowards(target.Position);
            PlaySkill(s);
            var swing = StartSkillTrail(s); // VFX: rastro da arma durante o golpe; o golpe fica guardado já no lançamento
            if (s.Type == SkillType.Mobility) Dash(target.Position);

            var many = ClassicSkills.HitsMany(s.SkillId, s.Type); // decisão #84: em volta do alvo, em linha ou em leque
            if (Online)
            {
                var r = await GameSession.Connection!.SendUseSkillOnMonsterAsync(s.SkillId, target.SpawnId);
                if (!r.Success)
                {
                    if (r.Message.StartsWith("Chegue mais perto")) _pendingSkill = _skills.IndexOf(s);
                    else SkillNotice(r.Message);
                    return;
                }
                SpendSkill(s);
                var comboOnline = TakeComboClose();
                ConsumeSkillArrow(s);
                var showOnline = await ReachImpactAsync(swing); // VFX: o efeito sai quando a arma acerta (#126), não na resposta
                if (!IsInstanceValid(this) || !IsInsideTree()) return;
                if (showOnline) ShowStrikeAndCombo(s, target, many, comboOnline);
                if (many)
                {
                    _hud.Log($"{s.Name}: {r.DamageDealt} de dano no total.", UiStyle.Text);
                    await ApplyOnlineHitAsync(null, r.DamageDealt, r.WasCritical, r.WasExcellent, r.MonsterKilled, r.MonsterRemainingHp,
                        r.XpGained, r.ZenGained, r.LeveledUp, r.NewLevel, r.DroppedItemName, r.DroppedItemIsExcellent);
                    _monsterPollTimer = 0; // HP/morte de cada monstro chega na próxima consulta
                    return;
                }
                await ApplyOnlineHitAsync(target, r.DamageDealt, r.WasCritical, r.WasExcellent, r.MonsterKilled, r.MonsterRemainingHp,
                    r.XpGained, r.ZenGained, r.LeveledUp, r.NewLevel, r.DroppedItemName, r.DroppedItemIsExcellent);
                return;
            }

            SpendSkill(s);
            var combo = TakeComboClose();
            ConsumeSkillArrow(s);
            var show = await ReachImpactAsync(swing);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            if (show) ShowStrikeAndCombo(s, target, many, combo);
            if (many) foreach (var m in MonstersInShape(s, target)) OfflineSkillHit(s, m);
            else OfflineSkillHit(s, target);
        }
        catch (Exception e)
        {
            _hud.Log($"Erro na habilidade: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    private async System.Threading.Tasks.Task CastAreaAsync(SkillTemplate s)
    {
        var inRange = _monsters.Values.Where(m => m.Alive && Flat(_player.GlobalPosition).DistanceTo(Flat(m.Position)) <= AreaReach).ToList();
        // Decisão #106: a área também acerta jogadores — com Ctrl no mundo aberto; sozinha no Chaos Castle e no cerco.
        var forcePvp = Online && Input.IsKeyPressed(Key.Ctrl);
        var playersNear = Online && (forcePvp || ChaosCastleRules.IsChaosCastle(GameSession.MapId) || GameSession.MapId == CastleSiegeRules.MapId)
            && _others.Values.Any(o => !o.Dead && Flat(_player.GlobalPosition).DistanceTo(Flat(o.Position)) <= AreaReach);
        // Diretor, 2026-12-09: sem ninguém por perto a habilidade sai no ar, como no original (gasta e entra em recarga, não
        // acerta nada nem conta no Combo) — a mesma regra do servidor (ClassicSkills.CastsIntoAir).
        var intoAir = inRange.Count == 0 && !playersNear;
        // Diretor, 2026-12-09 ("Só fora"): no ar dentro da cidade não sai — sem animação, sem pedido, sem gasto (a mesma
        // regra do servidor). Online e offline. SkillNotice não repete o aviso enquanto o botão fica apertado.
        var here = WorldToLogical(_player.GlobalPosition);
        if (ClassicSkills.AirCastProblem(intoAir, GameSession.MapId, here.X, here.Y) is { } inTown)
        {
            SkillNotice(inTown);
            return;
        }

        _skillInFlight = true;
        try
        {
            PlaySkill(s);
            var swing = StartSkillTrail(s); // VFX
            if (Online)
            {
                var r = await GameSession.Connection!.SendUseSkillOnMonsterAsync(s.SkillId, inRange.Count > 0 ? inRange[0].SpawnId : -1, forcePvp: forcePvp);
                if (!r.Success)
                {
                    SkillNotice(r.Message);
                    return;
                }
                SpendSkill(s, countsForCombo: !intoAir);
                var comboOnline = TakeComboClose();
                if (!intoAir) ConsumeSkillArrow(s);
                var showOnline = await ReachImpactAsync(swing); // VFX: o efeito sai quando a arma acerta (#126), não na resposta
                if (!IsInstanceValid(this) || !IsInsideTree()) return;
                // as marcas nos monstros: o mesmo círculo em que o servidor aplica o dano (PlayerReach.AreaRadius); no ar, nenhuma
                if (showOnline)
                {
                    var struckOnline = intoAir ? new List<Vector3>() : MonsterFeetWithin(AreaRadiusMeters);
                    ShowAreaEffect(s, struckOnline);
                    if (comboOnline) ShowComboClose(struckOnline, area: true); // VFX lote 4: por cima do golpe que fechou
                }
                if (r.DamageDealt > 0) _hud.Log($"{s.Name}: {r.DamageDealt} de dano no total.", UiStyle.Text);
                // Decisão #106: os jogadores que a área acertou vêm no fim da mensagem do servidor.
                var players = r.Message.LastIndexOf($"{s.Name} acertou ", StringComparison.Ordinal);
                if (players >= 0 && r.Message.IndexOf("jogador(es)", players, StringComparison.Ordinal) > 0) _hud.Log(r.Message[players..], UiStyle.Text);
                await ApplyOnlineHitAsync(null, r.DamageDealt, r.WasCritical, r.WasExcellent, r.MonsterKilled, r.MonsterRemainingHp,
                    r.XpGained, r.ZenGained, r.LeveledUp, r.NewLevel, r.DroppedItemName, r.DroppedItemIsExcellent);
                _monsterPollTimer = 0; // HP/morte de cada monstro chega na próxima consulta
                return;
            }

            SpendSkill(s, countsForCombo: !intoAir);
            var combo = TakeComboClose();
            if (!intoAir) ConsumeSkillArrow(s);
            var show = await ReachImpactAsync(swing);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            // offline o dano vai para inRange (AreaReach): as marcas vão nos mesmos monstros (no ar, nenhum)
            if (show)
            {
                var struck = inRange.Where(m => m.Alive).Select(m => m.Position).ToList();
                ShowAreaEffect(s, struck);
                if (combo) ShowComboClose(struck, area: true); // VFX lote 4
            }
            foreach (var m in inRange) OfflineSkillHit(s, m);
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    private async System.Threading.Tasks.Task CastBuffAsync(SkillTemplate s)
    {
        _skillInFlight = true;
        try
        {
            // VFX lote 3: os buffs do DK com o gesto (Fortaleza: Buff; Defesa: SkillDefense, que cai no Buff enquanto o
            // modelo não tem o clipe) e o efeito no quadro do gesto (#126)
            var dkBuff = s.SkillId is ClassicSkills.GreaterFortitude or ClassicSkills.Defense;
            var gesture = dkBuff ? StartBuffGesture(s) : ("", 0UL);
            if (Online)
            {
                var (success, message) = await GameSession.Connection!.SendUseBuffSkillAsync(s.SkillId);
                if (!success)
                {
                    SkillNotice(message);
                    return;
                }
            }
            SpendSkill(s);
            if (!dkBuff) SkillEffects.Aura(this, _player.GlobalPosition, TypeColor(s.Type));
            if (s.SkillId == ClassicSkills.GreaterFortitude) // decisão #85: HP a mais pra você e a party perto
            {
                _fortitudeBonus = ClassicSkills.GreaterFortitudeBonus(_stats.Vitality, _stats.Energy);
                _fortitudeUntil = _clock + ClassicSkills.GreaterFortitudeSeconds(_stats.Energy);
                if (!Online) { _stats.SetHpBonus(_fortitudeBonus); RefreshStatsUi(); }
                _hud.Log($"Fortaleza Maior: +{_fortitudeBonus:P0} de HP por {ClassicSkills.GreaterFortitudeSeconds(_stats.Energy)}s.", UiStyle.Gold);
                await ShowHeroBuffAsync(HeroBuff.Fortitude, gesture);
                return;
            }
            if (s.SkillId == ClassicSkills.SoulBarrier) // decisão #84: força e duração pela Energia/Agilidade
            {
                _barrierReduction = ClassicSkills.SoulBarrierReduction(_stats.Energy, _stats.Agility);
                _barrierUntil = _clock + ClassicSkills.SoulBarrierSeconds(_stats.Energy);
                _hud.Log($"Barreira de Alma: segura {_barrierReduction:P0} do dano por {ClassicSkills.SoulBarrierSeconds(_stats.Energy)}s (gasta MP).", UiStyle.Gold);
                SkillEffects.Ring(this, _player.GlobalPosition, new Color(0.55f, 0.75f, 1f), 1.4f);
                return;
            }
            if (BuffEffectCatalog.Definitions.TryGetValue(s.SkillId, out var effect) && effect.DurationSeconds > 0)
            {
                var seconds = s.SkillId == DarkLordSkills.CriticalDamage ? DarkLordSkills.CriticalDamageSeconds(_stats.Command) : effect.DurationSeconds;
                effect = effect with { DurationSeconds = seconds };
                (_buffUntil, _buffName) = (_clock + effect.DurationSeconds, s.Name);
                _buffDamagePercent = effect.EffectType == BuffEffectType.DamagePercent ? effect.Magnitude : 0;
                _hud.Log($"{s.Name} ativo por {effect.DurationSeconds}s.", UiStyle.Gold);
            }
            if (s.SkillId == ClassicSkills.Defense) await ShowHeroBuffAsync(HeroBuff.Defense, gesture);
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    /// <summary>Gesto do buff (o clipe da habilidade) e quando ele "bate" (#126: ImpactFractionOf do clipe que tocou).</summary>
    private (string Clip, ulong Due) StartBuffGesture(SkillTemplate s)
    {
        PlaySkill(s);
        if (_anim is not { } a || !a.IsPlaying() || !AnimationRules.IsAction(a.CurrentAnimation)) return ("", 0);
        var clip = (string)a.CurrentAnimation;
        var seconds = a.CurrentAnimationLength * ImpactFraction(clip) / Math.Max(0.01f, Math.Abs(a.SpeedScale));
        return (clip, Time.GetTicksMsec() + (ulong)(seconds * 1000));
    }

    /// <summary>
    /// VFX lote 3: no quadro do gesto, o lançamento; depois o sinal contínuo, que acaba pelo relógio do cliente
    /// (_fortitudeUntil; a Defesa usa o _buffUntil genérico); morto, apaga e volta ao renascer se o relógio ainda corre.
    /// </summary>
    private async System.Threading.Tasks.Task ShowHeroBuffAsync(HeroBuff buff, (string Clip, ulong Due) gesture)
    {
        if (!await ReachImpactAsync(gesture)) return;
        Vector3 Forward() => IsInstanceValid(this) ? HeroForward : Vector3.Forward;
        HeroBuffVfx.Launch(this, _player, Forward, buff);
        // o relógio do cliente decide o fim; morto, o sinal apaga e volta ao renascer se o buff ainda vale (o servidor não derruba na morte)
        HeroBuffVfx.Hold(this, _player, Forward, buff, () => buff == HeroBuff.Fortitude ? _fortitudeUntil - _clock : _buffUntil - _clock, () => _dead);
    }

    // Decisão #87: o Combo do Blade Knight (a mesma regra do servidor, só pra mostrar "Combo!").
    private readonly QuestRules.ComboState _combo = new();

    // VFX lote 4: o golpe aceito agora fechou o Combo; o efeito sai no impacto dele (TakeComboClose + ShowComboClose).
    private bool _comboClosing;

    private bool NoteCombo(SkillTemplate s)
    {
        if (!QuestRules.HasCombo((CharacterClass)GameSession.ActiveCharacterClass, _stats.QuestState)) return false;
        if (!QuestRules.RegisterCombo(_combo, s.SkillId, DateTimeOffset.UtcNow)) return false;
        _hud.Log("Combo!", UiStyle.Gold); // o texto sai na hora em que o servidor aceita; o efeito, no impacto
        return true;
    }

    /// <summary>O golpe que acabou de ser aceito fechou o Combo? (lê e zera.)</summary>
    private bool TakeComboClose()
    {
        var closing = _comboClosing;
        _comboClosing = false;
        return closing;
    }

    /// <summary>VFX lote 4: o estouro do Combo onde o dano a mais cai, no quadro do impacto do golpe que fechou.</summary>
    private void ShowComboClose(IReadOnlyList<Vector3> struck, bool area) =>
        ComboVfx.Play(this, _player.GlobalPosition, struck, area, -_camera.GlobalTransform.Basis.Z);

    /// <summary>Começa a recarga e desconta MP/AG na hora (online, a ficha do servidor confirma em seguida).</summary>
    /// <param name="countsForCombo">Falso na área que saiu no ar (Diretor, 2026-12-09): não acertou nada, não conta no Combo.</param>
    private void SpendSkill(SkillTemplate s, bool countsForCombo = true)
    {
        if (Online) _comboClosing = countsForCombo && NoteCombo(s); // só depois do servidor aceitar o golpe
        _skillSpentAt = _clock; // a tentativa do botão direito segurado saiu (TickSkillHold)
        var total = CooldownSeconds(s);
        _skillCooldowns[s.SkillId] = (_clock + total, total);
        _stats.SpendOffline(ManaCost(s), AgCost(s));
        _hud.UpdateStats(_stats);
        _statsPollTimer = 0.5;
    }

    /// <summary>Offline: mesma conta do servidor — (ataque físico, ou mágico nas habilidades de Energia, × multiplicador × buff) − defesa do monstro, com crítico.</summary>
    private void OfflineSkillHit(SkillTemplate s, Monster target)
    {
        var roll = s.RequiredAttribute == AttributeType.Energy ? _stats.RollMagicAttack(_random) : _stats.RollPhysicalAttack(_random);
        var multiplier = ClassicSkills.Multiplier(s, (CharacterClass)GameSession.ActiveCharacterClass, _stats.Energy); // decisão #85: golpes do DK × 2
        var attack = (int)((roll + s.BonusDamage) * multiplier * OfflineDamageBuff) + ElfDamageBonus; // decisão #84
        var damage = Math.Max(1, attack - target.Level * 2);
        var crit = _random.NextDouble() < _stats.CriticalChance;
        if (crit) damage *= 2;
        var excellent = _random.NextDouble() < _stats.Gear.ExcellentChance; // decisão #91
        if (excellent) damage = (int)(damage * 1.3);
        target.ShowDamage(damage, crit, excellent);
        if (MonsterBrain.ApplyDamage(target.State, damage, LocalHeroId)) OfflineMonsterKilled(target);
        else if (s.SkillId == ClassicSkills.Ice) MonsterBrain.Chill(target.State, ClassicSkills.IceSlowSeconds, freeze: false);
        else if (s.SkillId == ClassicSkills.IceArrow) MonsterBrain.Chill(target.State, ClassicSkills.IceArrowFreezeSeconds, freeze: true);
        RefreshStatsUi();
    }

    // --- efeitos ---------------------------------------------------------------------------------

    /// <summary>Tiros da elfa que pedem arco e gastam flecha (decisão #79) — a mesma regra do servidor.</summary>
    private static bool IsArcherySkill(SkillTemplate s) =>
        s.Class == CharacterClass.FairyElf && s.Type is SkillType.Basic or SkillType.Aoe or SkillType.Advanced or SkillType.Signature;

    /// <summary>Gasta a flecha do tiro (offline) e atualiza a mochila (online o servidor já gastou).</summary>
    private void ConsumeSkillArrow(SkillTemplate s)
    {
        if (!IsArcherySkill(s)) return;
        if (!Online) _offlineInventory!.ShootArrow();
        _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);
    }

    private Vector3 HeroForward => new(Mathf.Sin(_model.Rotation.Y), 0, Mathf.Cos(_model.Rotation.Y));

    /// <summary>Efeito próprio das magias do mago e dos tiros da elfa (decisão #79); falso = usa o genérico.</summary>
    private bool ShowClassSkillEffect(SkillTemplate s, Vector3 target)
    {
        var hit = target + Vector3.Up * 1.0f;
        var staff = _player.GlobalPosition + Vector3.Up * 1.55f + HeroForward * 0.5f;
        var bow = _player.GlobalPosition + Vector3.Up * 1.35f + HeroForward * 0.4f;
        const double CastDelay = 0.8, ShotDelay = 0.55;
        var gold = new Color(1f, 0.85f, 0.35f);
        var fire = new Color(1f, 0.5f, 0.15f);
        var ice = new Color(0.55f, 0.9f, 1f);
        switch (s.SkillId) // decisão #84: magias e tiros do original (visual provisório)
        {
            case ClassicSkills.EnergyBall:
                ClassSkillEffects.Orb(this, staff, hit, new Color(0.45f, 0.6f, 1f), 0.2f, CastDelay);
                return true;
            case ClassicSkills.FireBall:
                ClassSkillEffects.Orb(this, staff, hit, fire, 0.26f, CastDelay);
                return true;
            case ClassicSkills.Lightning:
                ClassSkillEffects.Bolt(this, staff, hit, new Color(0.72f, 0.75f, 1f), CastDelay);
                return true;
            case ClassicSkills.Ice:
                ClassSkillEffects.Orb(this, staff, hit, ice, 0.22f, CastDelay);
                GetTree().CreateTimer(CastDelay + 0.3).Timeout += () => SkillEffects.Ring(this, target, ice, 1.2f);
                return true;
            case ClassicSkills.Flame:
                ClassSkillEffects.Orb(this, staff, hit, fire, 0.3f, CastDelay);
                GetTree().CreateTimer(CastDelay + 0.3).Timeout += () =>
                {
                    SkillEffects.Ring(this, target, fire, ClassicSkills.AtTargetRadius * WorldScale);
                    SkillEffects.Burst(this, target + Vector3.Up * 0.5f, fire, 50, 0.7f, 2f);
                };
                return true;
            case ClassicSkills.Twister:
                var dir = (Flat(target) - Flat(_player.GlobalPosition)).Normalized();
                for (var i = 1; i <= 4; i++)
                {
                    var at = _player.GlobalPosition + new Vector3(dir.X, 0, dir.Y) * (i * 2f) + Vector3.Up * 0.8f;
                    GetTree().CreateTimer(CastDelay + i * 0.12).Timeout += () => SkillEffects.Burst(this, at, new Color(0.75f, 0.95f, 0.85f), 30, 0.6f, 1.2f);
                }
                return true;
            // Decisão #113: as magias que faltavam (visual provisório).
            case ClassicSkills.Poison:
                ClassSkillEffects.Orb(this, staff, hit, new Color(0.45f, 1f, 0.35f), 0.22f, CastDelay);
                GetTree().CreateTimer(CastDelay + 0.3).Timeout += () => SkillEffects.Burst(this, hit, new Color(0.4f, 0.95f, 0.3f), 30, 0.6f, 1.2f);
                return true;
            case ClassicSkills.Meteorite: // cai do céu no alvo
                ClassSkillEffects.Orb(this, hit + new Vector3(1.2f, 8f, 0.6f), hit, fire, 0.35f, CastDelay);
                return true;
            case ClassicSkills.PowerWave:
                ClassSkillEffects.Bolt(this, staff, hit, new Color(0.75f, 0.55f, 1f), CastDelay);
                return true;
            case ClassicSkills.AquaBeam:
                var beam = (Flat(target) - Flat(_player.GlobalPosition)).Normalized();
                var end = _player.GlobalPosition + new Vector3(beam.X, 0, beam.Y) * (ClassicSkills.LineLength * WorldScale) + Vector3.Up * 1.0f;
                ClassSkillEffects.Bolt(this, staff, end, new Color(0.3f, 0.65f, 1f), CastDelay);
                return true;
            case ClassicSkills.Cometfall:
                for (var i = 0; i < 3; i++)
                {
                    var spot = target + new Vector3((i - 1) * 0.9f, 0, (i % 2) * 0.7f) + Vector3.Up * 0.5f;
                    ClassSkillEffects.Orb(this, spot + new Vector3(1f, 9f, 0.5f), spot, new Color(0.85f, 0.9f, 1f), 0.3f, CastDelay + i * 0.15);
                }
                GetTree().CreateTimer(CastDelay + 0.6).Timeout += () => SkillEffects.Ring(this, target, new Color(0.85f, 0.9f, 1f), ClassicSkills.AtTargetRadius * WorldScale);
                return true;
            case ClassicSkills.TripleShot:
                var side = HeroForward.Cross(Vector3.Up).Normalized();
                for (var i = -1; i <= 1; i++) ClassSkillEffects.Arrow(this, bow, hit + side * (i * 0.7f), ShotDelay, i == 0 ? gold : null);
                return true;
            case ClassicSkills.Penetration:
                ClassSkillEffects.Arrow(this, bow, hit + (hit - bow).Normalized() * 4f, ShotDelay, new Color(0.5f, 1f, 0.45f));
                return true;
            case ClassicSkills.IceArrow:
                ClassSkillEffects.Arrow(this, bow, hit, ShotDelay, ice);
                GetTree().CreateTimer(ShotDelay + 0.3).Timeout += () => SkillEffects.Ring(this, target, ice, 1.0f);
                return true;
        }
        return false;
    }

    /// <summary>Efeito das habilidades em área: anel de gelo do mago, chuva de flechas da elfa, anel genérico pras outras.</summary>
    private void ShowAreaEffect(SkillTemplate s, List<Vector3> hits)
    {
        switch (s.SkillId)
        {
            case ClassicSkills.TwistingSlash: // VFX, ficha 8: redemoinho de lâminas do tamanho da área
                TwistingSlashVfx.Play(this, _player.GlobalPosition, AreaRadiusMeters, hits, follow: _player);
                break;
            case ClassicSkills.RagefulBlow: // VFX, ficha 11: rachaduras de fogo de onde a arma bate até a borda da área
                RagefulBlowVfx.Play(this, _player.GlobalPosition, WeaponStrikePoint(), AreaRadiusMeters, hits);
                break;
            case ClassicSkills.EvilSpirit: // decisão #84: espíritos girando em volta
                GetTree().CreateTimer(0.6).Timeout += () =>
                {
                    SkillEffects.Ring(this, _player.GlobalPosition, new Color(0.6f, 0.4f, 1f), AreaReach);
                    for (var i = 0; i < 8; i++)
                    {
                        var angle = i * Mathf.Tau / 8;
                        SkillEffects.Burst(this, _player.GlobalPosition + new Vector3(Mathf.Cos(angle), 0.4f, Mathf.Sin(angle)) * AreaReach * 0.6f, new Color(0.6f, 0.4f, 1f), 20, 0.6f, 1f);
                    }
                };
                break;
            case ClassicSkills.Inferno: // decisão #113: anel de fogo maior e mais alto
                GetTree().CreateTimer(0.6).Timeout += () =>
                {
                    SkillEffects.Ring(this, _player.GlobalPosition, new Color(1f, 0.2f, 0.05f), AreaReach);
                    for (var i = 0; i < 10; i++)
                    {
                        var angle = i * Mathf.Tau / 10;
                        SkillEffects.Burst(this, _player.GlobalPosition + new Vector3(Mathf.Cos(angle), 0.3f, Mathf.Sin(angle)) * AreaReach * 0.8f, new Color(1f, 0.35f, 0.05f), 25, 0.8f, 2f);
                    }
                };
                break;
            case ClassicSkills.Hellfire:
                GetTree().CreateTimer(0.6).Timeout += () =>
                {
                    SkillEffects.Ring(this, _player.GlobalPosition, new Color(1f, 0.3f, 0.1f), AreaReach);
                    SkillEffects.Burst(this, _player.GlobalPosition + Vector3.Up * 0.3f, new Color(1f, 0.45f, 0.1f), 90, 0.9f, 5f);
                };
                break;
            default:
                SkillEffects.Ring(this, _player.GlobalPosition, TypeColor(s.Type), AreaReach);
                break;
        }
    }

    /// <summary>Golpe de arma de alvo único com efeito próprio (lote 1, fichas 2 a 7); nulo = os outros.</summary>
    private static StrikeStyle? StrikeStyleOf(int skillId) => skillId switch
    {
        ClassicSkills.Uppercut => WeaponStrikeVfx.Uppercut,
        ClassicSkills.Lunge => WeaponStrikeVfx.Lunge,
        ClassicSkills.Cyclone => WeaponStrikeVfx.Cyclone,
        ClassicSkills.Slash => WeaponStrikeVfx.Slash,
        ClassicSkills.FallingSlash => WeaponStrikeVfx.FallingSlash,
        ClassicSkills.Impale => WeaponStrikeVfx.Impale,
        _ => null,
    };

    /// <summary>O efeito do golpe de alvo no impacto e, se ele fechou o Combo, o estouro do Combo por cima (VFX lote 4).</summary>
    private void ShowStrikeAndCombo(SkillTemplate s, Monster target, bool many, bool combo)
    {
        var neighbors = many ? StruckNeighbors(s, target) : null;
        ShowSkillEffect(s, target.Position, neighbors);
        if (!combo) return;
        var struck = new List<Vector3> { target.Position };
        if (neighbors is not null) struck.AddRange(neighbors);
        ShowComboClose(struck, area: false);
    }

    /// <param name="struck">os pés dos outros monstros que o golpe atingiu além do alvo (só os golpes que atingem vários).</param>
    private void ShowSkillEffect(SkillTemplate s, Vector3 target, IReadOnlyList<Vector3>? struck = null)
    {
        if (s.SkillId == ClassicSkills.DeathStab) // VFX lote 2: broca de vento até o alvo; vento até os vizinhos que a regra atinge
        {
            DeathStabVfx.Play(this, _player.GlobalPosition, HeroForward, target, struck, -_camera.GlobalTransform.Basis.Z);
            return;
        }
        if (StrikeStyleOf(s.SkillId) is { } strike) // VFX lote 1: forma do golpe pela direção do herói + impacto no alvo
        {
            // F2-E5: chave MU_HABILIDADE_COMPOSTA, DESLIGADA por padrão. Desligada, TryPlay devolve falso sem ler disco nem
            // criar nó (a chave é lida do ambiente e da linha de comando uma vez, na primeira chamada; depois é um booleano)
            if (!SkillEffectTable.TryPlay(this, s.SkillId, _model, _anim, target))
                WeaponStrikeVfx.Play(this, _player.GlobalPosition, HeroForward, target, strike, -_camera.GlobalTransform.Basis.Z);
            return;
        }
        if (ShowClassSkillEffect(s, target)) return;
        var color = TypeColor(s.Type);
        switch (s.Type)
        {
            case SkillType.Signature:
                SkillEffects.Burst(this, target + Vector3.Up * 1.1f, color, 70, 0.8f, 3f);
                SkillEffects.Ring(this, target, color, 3.5f);
                SkillEffects.Slash(this, target, _player.GlobalPosition, color, 2.4f);
                break;
            case SkillType.Advanced:
                SkillEffects.Slash(this, target, _player.GlobalPosition, color, 2.0f);
                SkillEffects.Burst(this, target + Vector3.Up * 1.1f, color, 45, 0.6f, 2f);
                break;
            case SkillType.Mobility:
                SkillEffects.Ring(this, target, color, 1.8f);
                SkillEffects.Slash(this, target, _player.GlobalPosition, color, 1.6f);
                break;
            default:
                SkillEffects.Slash(this, target, _player.GlobalPosition, color);
                break;
        }
    }

    // --- VFX: rastro da arma e o instante do golpe ---------------------------------------------------

    // O golpe da habilidade que está no ar: o clipe que tocou e quando a arma bate (#126), guardados no lançamento
    // (o ataque normal regrava _impactAtMs; estes não).
    private string _skillClip = "";
    private ulong _skillImpactAtMs;

    /// <summary>Distâncias do pé do herói até onde a arma bate no chão mais comuns (o Golpe Furioso), para o pré-aquecimento.</summary>
    private static readonly float[] CommonStrikeReaches = { 0.75f, 1.0f, 1.25f, 1.5f, 1.75f, 2.0f }; // 0,75: o SkillRage bate a ~0,8 m

    /// <summary>
    /// O golpe de uma habilidade ainda não passou do ponto em que pode ser cortado (#126/#132: ActionCutPoint).
    /// O ataque automático espera esse ponto em vez de reiniciar o clipe por cima (o golpe e o efeito saíam cortados).
    /// </summary>
    private bool SkillSwingUncut
    {
        get
        {
            if (_skillClip.Length == 0) return false;
            if (_anim is not { } a || !a.IsPlaying() || (string)a.CurrentAnimation != _skillClip)
            {
                _skillClip = ""; // o golpe acabou ou foi trocado: não segura mais nada (R2-L4)
                return false;
            }
            return a.CurrentAnimationPosition < a.CurrentAnimationLength * ActionCutPoint;
        }
    }

    /// <summary>
    /// Espera o instante em que a arma acerta (#126: 32% do clipe), pela posição do próprio clipe: o efeito sai no
    /// quadro em que a animação bate, mesmo se um quadro engasgar. Se o clipe for trocado antes disso, espera o relógio
    /// do #126 marcado no lançamento: nunca sai adiantado. Se a resposta do servidor chegar depois do impacto, sai na
    /// resposta (nunca antes de o servidor aceitar).
    /// Falso = não mostrar o efeito (o herói morreu antes do golpe ou a cena saiu); o dano segue de qualquer jeito.
    /// </summary>
    private async System.Threading.Tasks.Task<bool> ReachImpactAsync((string Clip, ulong Due) swing)
    {
        var (clip, due) = swing;
        if (due == 0 || clip.Length == 0) await WaitForImpactAsync();
        else
            for (var frames = 0; frames < 150; frames++) // teto de 2,5 s a 60 quadros/s
            {
                if (!IsInstanceValid(this) || !IsInsideTree() || _anim is null || _dead) return false;
                var same = _anim.IsPlaying() && (string)_anim.CurrentAnimation == clip;
                if (same ? _anim.CurrentAnimationPosition >= _anim.CurrentAnimationLength * ImpactFraction(clip)
                         : Time.GetTicksMsec() >= due) break;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        return IsInstanceValid(this) && IsInsideTree() && !_dead;
    }

    /// <summary>Parte de cada clipe de golpe em que a lâmina corta (fração do clipe), para o rastro (movimentos.py).</summary>
    private static (float From, float To) TrailWindow(string clip) => clip switch
    {
        "SkillSpin" => (0.15f, 0.72f),   // prepara aos 0,14 s, gira até ~0,69 s
        "SkillDown" => (0.22f, 0.40f),   // sobe aos 0,215 s, bate aos 0,277 s
        "SkillThrust" => (0.18f, 0.40f),
        "SkillUp" => (0.15f, 0.45f),
        "SkillSlash" => (0.18f, 0.40f),     // Corte de uma mão (#186): a diagonal corta dos 0,23 aos 0,33
        "SkillRage" => (0.31f, 0.49f),      // Golpe Furioso: a descida acaba no golpe, aos 0,4167
        "SkillDeathStab" => (0.18f, 0.40f), // Golpe Mortal
        "SkillImpale" => (0.17f, 0.40f),    // Empalar
        "SkillCyclone" => (0.17f, 0.44f),   // Ciclone
        _ => (0.12f, 0.50f),             // ataque normal (Attack, Attack2)
    };

    private static Color SkillTrailColor(SkillTemplate s) => s.SkillId switch
    {
        ClassicSkills.TwistingSlash => TwistingSlashVfx.Wind,
        ClassicSkills.RagefulBlow => RagefulBlowVfx.Ember,
        ClassicSkills.DeathStab => DeathStabVfx.Color,
        _ when StrikeStyleOf(s.SkillId) is { } strike => strike.Color,
        _ => new Color(0.8f, 0.9f, 1f, 0.85f),
    };

    /// <summary>Rastro na arma do golpe da habilidade que acabou de começar (só os golpes de arma, clipes "Skill…").</summary>
    private (string Clip, ulong Due) StartSkillTrail(SkillTemplate s)
    {
        // guarda o golpe que acabou de começar (PlaySkill): ReachImpactAsync recebe isto e SkillSwingUncut segue este clipe
        _skillClip = _anim is { } a && a.IsPlaying() && AnimationRules.IsAction(a.CurrentAnimation) ? (string)a.CurrentAnimation : "";
        _skillImpactAtMs = _skillClip.Length > 0 ? _impactAtMs : 0;
        var clip = AnimationRules.SkillClip(s);
        if (clip.StartsWith("Skill", StringComparison.Ordinal) && clip != "SkillDefense") // a guarda não corta nada
            StartWeaponTrail(SkillTrailColor(s), _skillClip, saturated: StrikeStyleOf(s.SkillId) is not null || s.SkillId == ClassicSkills.DeathStab);
        return (_skillClip, _skillImpactAtMs);
    }


    /// <summary>
    /// Rastro da arma durante o golpe que está tocando agora (na velocidade em que ele toca). Serve também para o ataque
    /// normal: basta chamar depois do PlayAttack.
    /// </summary>
    private void StartWeaponTrail(Color color, string? onlyWhile = null, bool saturated = false)
    {
        if (_sword is not { } sword || !sword.IsVisibleInTree() || _anim is null || !_anim.IsPlaying()) return;
        var seconds = _anim.CurrentAnimationLength / Math.Max(0.01f, _anim.SpeedScale);
        var (from, to) = TrailFor(_anim.CurrentAnimation);
        // o rastro acaba se o clipe for trocado (o golpe normal entrando aos 55%), sem ficar por cima do outro golpe (R2-L3)
        WeaponTrail.Follow(this, sword, color, seconds * from, seconds * to, whileClip: string.IsNullOrEmpty(onlyWhile) ? null : (_anim, onlyWhile), saturated: saturated);
    }

    // Rastro do ataque normal (Diretor, 2026-12-10): as fitas do golpe que está tocando, para cortá-las quando outro começa.
    private readonly List<WeaponTrail> _attackTrails = new();

    /// <summary>
    /// Rastro da arma no ataque normal que acabou de começar (chamar logo depois do PlayAction do golpe). As fitas e os
    /// valores vêm da composição da bancada para o clipe que toca por trás do nome (AttackTrailTable); quem desenha é o
    /// WeaponTrail de sempre, seguindo a arma ao vivo, na velocidade em que o golpe toca. Só aparência: o dano continua
    /// no instante da regra (ImpactDelay). Sem composição para o clipe, com arco ou besta, sem arma, ou num modelo que
    /// não é o do cavaleiro (as composições foram medidas nos clipes dele): nada. Mão esquerda só com arma nela.
    /// Nada roda por quadro aqui: fora do golpe o custo é zero.
    /// </summary>
    private void StartAttackTrails()
    {
        CutAttackTrails(); // o golpe anterior acabou aqui, mesmo que o clipe seja o mesmo
        if (_gear is null || HasBow || _anim is null || !_anim.IsPlaying()) return;
        var played = (string)_anim.CurrentAnimation;
        if (played is not ("Attack" or "Attack2")) return; // o PlayAction não achou o clipe: nenhum golpe começou
        if (AttackTrailTable.For(_gear.SourceClip(played)) is not { } trails) return;
        var seconds = _anim.CurrentAnimationLength / Math.Max(0.01f, _anim.SpeedScale);
        foreach (var t in trails)
        {
            Node3D? weapon = t.Right ? _sword : _gear.LeftWeapon;
            if (weapon is null || !weapon.IsVisibleInTree()) continue; // mão vazia (ou escudo, na esquerda)
            // a janela é fração do clipe (anda com a velocidade do golpe); a persistência é tempo real
            if (WeaponTrail.Follow(this, weapon, t.Color, seconds * t.Start, seconds * t.End, t.Keep, t.From, (_anim, played), power: t.Power) is { } trail)
                _attackTrails.Add(trail);
        }
    }

    /// <summary>
    /// Corta as fitas do ataque normal que ainda estiverem desenhando. A troca de clipe o próprio WeaponTrail já vê
    /// (whileClip); isto cobre o golpe seguinte que toca o MESMO clipe: habilidade sem movimento próprio, que cai no "Attack".
    /// </summary>
    private void CutAttackTrails()
    {
        foreach (var trail in _attackTrails)
            if (IsInstanceValid(trail)) trail.Cut();
        _attackTrails.Clear();
    }

    /// <summary>Onde a ponta da arma está no chão agora (o golpe acabou de bater); sem arma, 1,3 m à frente do herói.</summary>
    private Vector3 WeaponStrikePoint()
    {
        var feet = _player.GlobalPosition;
        if (_sword is { } sword && sword.IsVisibleInTree())
        {
            var tip = sword.GlobalTransform * WeaponTrail.BladeAxis(sword).Tip;
            var flat = Flat(tip) - Flat(feet);
            if (flat.Length() is > 0.3f and < 3f) return new Vector3(tip.X, feet.Y, tip.Z);
        }
        return feet + HeroForward * 1.3f;
    }

    /// <summary>Os pés dos monstros vivos dentro do raio (o mesmo círculo do servidor), os mais perto primeiro.</summary>
    private List<Vector3> MonsterFeetWithin(float meters) => _monsters.Values
        .Where(m => m.Alive && Flat(_player.GlobalPosition).DistanceTo(Flat(m.Position)) <= meters)
        .OrderBy(m => Flat(_player.GlobalPosition).DistanceTo(Flat(m.Position)))
        .Select(m => m.Position)
        .ToList();

    /// <summary>Investida: o herói avança rápido até perto do alvo (no máximo 4 m — o servidor aceita até 6 m por passo).</summary>
    private void Dash(Vector3 target)
    {
        var from = _player.GlobalPosition;
        var to = Flat(target) - Flat(from);
        var distance = to.Length() - 1.4f;
        if (distance <= 0.2f) return;
        var step = to.Normalized() * Math.Min(4f, distance);
        var end = from + new Vector3(step.X, 0, step.Y);
        var map = _agent.GetNavigationMap();
        var onNav = NavigationServer3D.MapGetClosestPoint(map, end);
        if (onNav != Vector3.Zero) end = onNav + Vector3.Up * 0.05f;
        _moveTarget = null;
        _player.CreateTween().TweenProperty(_player, "global_position", end, 0.15).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        SkillEffects.Burst(this, from + Vector3.Up * 0.3f, new Color(0.8f, 0.7f, 0.5f), 20, 0.4f, 1f);
    }

    /// <summary>
    /// Decisão #84 — Teleporte: vai pro ponto do chão sob o mouse (até 6 m; mais longe, vai 6 m naquela direção).
    /// Online o servidor confirma a posição.
    /// </summary>
    private async System.Threading.Tasks.Task CastTeleportAsync(SkillTemplate s)
    {
        var from = _player.GlobalPosition;
        var dest = GroundUnderMouse() ?? from + HeroForward * 5f;
        var offset = Flat(dest) - Flat(from);
        var maxMeters = ClassicSkills.TeleportRange * WorldScale - 0.2f;
        if (offset.Length() > maxMeters) offset = offset.Normalized() * maxMeters;
        dest = from + new Vector3(offset.X, 0, offset.Y);
        var onNav = NavigationServer3D.MapGetClosestPoint(_agent.GetNavigationMap(), dest);
        if (onNav != Vector3.Zero) dest = onNav + Vector3.Up * 0.05f;
        if (Flat(dest).DistanceTo(Flat(from)) < 0.5f) { SkillNotice("Aponte o mouse pra onde quer ir."); return; }

        _skillInFlight = true;
        try
        {
            if (Online)
            {
                var logical = WorldToLogical(dest);
                var r = await GameSession.Connection!.SendTeleportSkillAsync(s.SkillId, logical.X, logical.Y);
                if (!r.Success) { SkillNotice(r.Message); return; }
                dest = LogicalToWorld(r.X, r.Y) with { Y = dest.Y };
            }
            SpendSkill(s);
            SkillEffects.Burst(this, from + Vector3.Up * 1f, new Color(0.55f, 0.6f, 1f), 40, 0.5f, 1.5f);
            (_moveTarget, _pendingSkill) = (null, -1);
            _player.GlobalPosition = dest;
            SkillEffects.Burst(this, dest + Vector3.Up * 1f, new Color(0.55f, 0.6f, 1f), 40, 0.5f, 1.5f);
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    /// <summary>
    /// Decisão #84 — Cura, Defesa Maior e Dano Maior: no jogador sob o mouse ou, sem ninguém, na própria elfa.
    /// Offline só existe a própria elfa.
    /// </summary>
    private async System.Threading.Tasks.Task CastAllyAsync(SkillTemplate s)
    {
        var name = Online ? PlayerUnderMouse() : null;
        _skillInFlight = true;
        try
        {
            PlaySkill(s);
            if (Online)
            {
                var (success, message) = await GameSession.Connection!.SendUseAllySkillAsync(s.SkillId, name ?? "");
                _hud.Log(message, success ? UiStyle.Gold : UiStyle.TextDim);
                if (!success) return;
            }
            SpendSkill(s);
            var where = name is not null && _others.Values.FirstOrDefault(o => o.Name == name) is { } other ? other.Position : _player.GlobalPosition;
            SkillEffects.Aura(this, where, s.SkillId == ClassicSkills.Heal ? new Color(0.5f, 1f, 0.55f) : TypeColor(s.Type));
            if (name is not null) return;

            // Nela mesma: guarda o buff pra mostrar no HUD (e, offline, aplicar).
            if (s.SkillId == ClassicSkills.Heal)
            {
                var healed = Online ? ClassicSkills.HealAmount(_stats.Energy) : _stats.HealHpAmount(ClassicSkills.HealAmount(_stats.Energy));
                if (!Online) _hud.Log($"Cura: +{healed} de HP.", UiStyle.Gold);
                RefreshStatsUi();
            }
            else if (s.SkillId == ClassicSkills.GreaterDefense)
            {
                (_elfDefenseBonus, _elfDefenseUntil) = (ClassicSkills.GreaterDefenseBonus(_stats.Energy), _clock + ClassicSkills.ElfBuffSeconds);
                if (!Online) _hud.Log($"Defesa Maior: +{_elfDefenseBonus} de defesa por {ClassicSkills.ElfBuffSeconds}s.", UiStyle.Gold);
            }
            else
            {
                (_elfDamageBonus, _elfDamageUntil) = (ClassicSkills.GreaterDamageBonus(_stats.Energy), _clock + ClassicSkills.ElfBuffSeconds);
                if (!Online) _hud.Log($"Dano Maior: +{_elfDamageBonus} de dano por {ClassicSkills.ElfBuffSeconds}s.", UiStyle.Gold);
            }
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    /// <summary>Os pés dos outros monstros que o golpe atinge além do alvo (a mesma conta do servidor), para o efeito.</summary>
    private List<Vector3> StruckNeighbors(SkillTemplate s, Monster target) =>
        MonstersInShape(s, target).Where(m => m != target).Select(m => m.Position).ToList();

    /// <summary>Monstros vivos dentro do formato do golpe (a mesma conta do servidor); o leque pega no máximo 3.</summary>
    private List<Monster> MonstersInShape(SkillTemplate s, Monster target)
    {
        var shape = ClassicSkills.ShapeOf(s.SkillId, s.Type);
        var me = WorldToLogicalF(_player.GlobalPosition);
        var aim = WorldToLogicalF(target.Position);
        var hits = _monsters.Values
            .Where(m => m.Alive)
            .Select(m => (Monster: m, At: WorldToLogicalF(m.Position)))
            .Where(x => ClassicSkills.InShape(shape, me.X, me.Y, aim.X, aim.Y, x.At.X, x.At.Y, AreaRadiusUnits))
            .OrderBy(x => x.At.DistanceTo(me))
            .Select(x => x.Monster);
        return (shape == SkillShape.Cone ? hits.Take(ClassicSkills.TripleShotTargets) : hits).ToList();
    }

    /// <summary>Ponto do chão sob o mouse (nulo = o mouse não está no chão).</summary>
    private Vector3? GroundUnderMouse()
    {
        var mouse = GetViewport().GetMousePosition();
        var from = _camera.ProjectRayOrigin(mouse);
        var to = from + _camera.ProjectRayNormal(mouse) * 300f;
        if (_newSceneryBody is not null) return FloorPoint(from, to); // decisão #157: na Lorencia nova o chão é o plano do chão
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(SkipNewScenery(PhysicsRayQueryParameters3D.Create(from, to)));
        return hit.Count == 0 ? null : hit["position"].AsVector3();
    }

    /// <summary>Nome do jogador sob o mouse (nulo = ninguém).</summary>
    private string? PlayerUnderMouse()
    {
        var mouse = GetViewport().GetMousePosition();
        var from = _camera.ProjectRayOrigin(mouse);
        var query = PhysicsRayQueryParameters3D.Create(from, from + _camera.ProjectRayNormal(mouse) * 300f);
        query.CollisionMask = 0xFFFFFFFF;
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(SkipNewScenery(query));
        if (hit.Count == 0) return null;
        var collider = hit["collider"].As<Node>();
        return collider is not null && collider.HasMeta("player") ? collider.GetMeta("player").AsString() : null;
    }

    // --- alvo ------------------------------------------------------------------------------------

    private Monster? MonsterUnderMouse()
    {
        var mouse = GetViewport().GetMousePosition();
        var from = _camera.ProjectRayOrigin(mouse);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(SkipNewScenery(PhysicsRayQueryParameters3D.Create(from, from + _camera.ProjectRayNormal(mouse) * 300f)));
        if (hit.Count == 0) return null;
        var collider = hit["collider"].As<Node>();
        return collider is not null && collider.HasMeta("monster") && _monsters.TryGetValue(collider.GetMeta("monster").AsInt32(), out var m) && m.Alive ? m : null;
    }

    private Monster? NearestMonster(float maxDistance) => _monsters.Values
        .Where(m => m.Alive)
        .Select(m => (Monster: m, Distance: Flat(_player.GlobalPosition).DistanceTo(Flat(m.Position))))
        .Where(x => x.Distance <= maxDistance)
        .OrderBy(x => x.Distance)
        .Select(x => x.Monster)
        .FirstOrDefault();

    // --- aparência -------------------------------------------------------------------------------

    private static Color TypeColor(SkillType type) => type switch
    {
        SkillType.Basic => new Color(0.75f, 0.85f, 1f),
        SkillType.Aoe => new Color(1f, 0.55f, 0.15f),
        SkillType.Mobility => new Color(0.95f, 0.85f, 0.4f),
        SkillType.Buff => new Color(1f, 0.82f, 0.25f),
        SkillType.Advanced => new Color(0.95f, 0.15f, 0.15f),
        _ => new Color(0.65f, 0.3f, 1f),
    };

    private static string TypeName(SkillType type) => type switch
    {
        SkillType.Basic => "Golpe", SkillType.Aoe => "Área", SkillType.Mobility => "Investida", SkillType.Buff => "Fortalecimento",
        SkillType.Advanced => "Avançada", _ => "Assinatura",
    };

    private static string AttributeName(AttributeType attribute) => attribute switch
    {
        AttributeType.Strength => "Força", AttributeType.Agility => "Agilidade", AttributeType.Vitality => "Vitalidade",
        AttributeType.Energy => "Energia", _ => attribute.ToString(),
    };

    private static string Abbreviation(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 2).Take(2).Select(w => char.ToUpperInvariant(w[0])));

    private static Texture2D? SkillIcon(SkillTemplate s)
    {
        var path = $"res://Assets/Icons/Skills/{s.SkillId}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private string SkillTooltip(SkillTemplate s)
    {
        var lines = new List<string> { $"{s.Name}  ({TypeName(s.Type)})", SkillEffectText(s) };
        if (ClassicSkills.HitsMany(s.SkillId, s.Type))
            lines.Add(ClassicSkills.ShapeOf(s.SkillId, s.Type) switch
            {
                SkillShape.AroundCaster => "Atinge todos em volta de você",
                SkillShape.AtTarget => "Atinge todos em volta do alvo",
                SkillShape.Line => "Atinge todos numa linha até o alvo e além",
                _ => $"Até {ClassicSkills.TripleShotTargets} alvos na sua frente",
            });
        lines.Add((s.ManaCost > 0 ? $"MP: {s.ManaCost}" : $"MP: {s.ManaCostFraction:P0} do máximo") + (s.AgCostFraction > 0 ? $"  ·  AG: {s.AgCostFraction:P0}" : ""));
        lines.Add($"Recarga: {s.CooldownBaseMs / 1000.0:0.#}s (menos com Agilidade)");
        var needs = new List<string>();
        if (s.UnlockLevel > 1) needs.Add($"nível {s.UnlockLevel}");
        if (s.RequiredAttributeAmount > 0) needs.Add($"{s.RequiredAttributeAmount} de {AttributeName(s.RequiredAttribute)}");
        if (needs.Count > 0) lines.Add("Pede " + string.Join(" e ", needs));
        lines.Add(SkillControlsHint);
        return string.Join("\n", lines);
    }

    /// <summary>O que a habilidade faz, com os números de agora (decisão #84 pras do mago e da elfa).</summary>
    private string SkillEffectText(SkillTemplate s) => s.SkillId switch
    {
        ClassicSkills.Teleport => $"Leva você na hora até {ClassicSkills.TeleportRange * WorldScale:0} m, pro ponto do mouse",
        ClassicSkills.SoulBarrier => $"Segura {ClassicSkills.SoulBarrierReduction(_stats.Energy, _stats.Agility):P0} do dano recebido (gasta MP) — você e a party perto, {ClassicSkills.SoulBarrierSeconds(_stats.Energy)}s",
        ClassicSkills.Heal => $"+{ClassicSkills.HealAmount(_stats.Energy)} de HP no jogador sob o mouse (ou em você)",
        ClassicSkills.GreaterDefense => $"+{ClassicSkills.GreaterDefenseBonus(_stats.Energy)} de defesa por {ClassicSkills.ElfBuffSeconds}s no jogador sob o mouse (ou em você)",
        ClassicSkills.GreaterDamage => $"+{ClassicSkills.GreaterDamageBonus(_stats.Energy)} de dano por {ClassicSkills.ElfBuffSeconds}s no jogador sob o mouse (ou em você)",
        SummonRules.SummonSkill => SummonRules.Best(_stats.LearnedSkills, _stats.Energy) is { } kind
            ? $"Chama {kind.Name} (nível {kind.Level}, MP {kind.Mana}), que segue você e luta do seu lado"
            : "Chama a invocação mais forte que você sabe (orbes com a Elf Lala, em Noria)",
        ClassicSkills.GreaterFortitude => $"+{ClassicSkills.GreaterFortitudeBonus(_stats.Vitality, _stats.Energy):P0} de HP máximo por {ClassicSkills.GreaterFortitudeSeconds(_stats.Energy)}s — você e a party perto",
        _ when s.Type == SkillType.Buff && BuffEffectCatalog.Definitions.TryGetValue(s.SkillId, out var e)
            => $"+{e.Magnitude:P0} de {(e.EffectType == BuffEffectType.DamagePercent ? "dano" : "efeito")} por {e.DurationSeconds}s",
        _ => $"Dano: {ClassicSkills.Multiplier(s, (CharacterClass)GameSession.ActiveCharacterClass, _stats.Energy):P0} do ataque" + (s.SkillDamage > 0 ? $" + {s.BonusDamage}" : "")
             + (ClassicSkills.IsWeaponSkill(s.SkillId) ? $" · vem com {ClassicSkills.WeaponSkillSource(s.SkillId)}" : "")
             + (s.SkillId == ClassicSkills.Ice ? $" · deixa o monstro lento por {ClassicSkills.IceSlowSeconds:0}s" : "")
             + (s.SkillId == ClassicSkills.IceArrow ? $" · congela o monstro por {ClassicSkills.IceArrowFreezeSeconds:0}s" : ""),
    };
}
