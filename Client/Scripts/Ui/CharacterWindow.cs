using System;
using System.Globalization;
using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Janela do Personagem (tecla C): nível, XP, pontos livres, os 4 atributos com botão "+"
/// (Shift+clique distribui 10) e os valores que derivam deles. Quem decide o que o "+" faz
/// (servidor ou simulação offline) é o Game, via <see cref="AddPointRequested"/>.
/// </summary>
public sealed class CharacterWindow : GameWindow
{
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly (byte Id, string Name, string Hint)[] Attributes =
    {
        (1, "Força", "Aumenta o ataque físico"),
        (2, "Agilidade", "Defesa, chance de crítico e velocidade de ataque"),
        (3, "Vitalidade", "Aumenta o HP máximo"),
        (4, "Energia", "Aumenta o MP máximo e o dano das habilidades"),
        (5, "Comando", "Só o Dark Lord: liderança — comanda o corvo e o cavalo e fortalece a party"),
    };

    private readonly Panel[] _rows = new Panel[Attributes.Length];

    private readonly Label _name;
    private readonly Label _level;
    private readonly Label _xp;
    private readonly Label _free;
    private readonly Label[] _values = new Label[Attributes.Length];
    private readonly Button[] _plus = new Button[Attributes.Length];
    private readonly Label _derived;

    /// <summary>Atributo (1=STR, 2=AGI, 3=VIT, 4=ENE, 5=Comando) e quantidade.</summary>
    public event Action<byte, int>? AddPointRequested;

    public CharacterWindow(Vector2 position) : base("Personagem", new Vector2(310, 530), position) // decisão #91: espaço pras linhas das opções
    {
        _name = UiStyle.Label("", 20, UiStyle.Gold, outline: true);
        _name.Position = new Vector2(0, 0);
        Body.AddChild(_name);
        _level = UiStyle.Label("", 14, UiStyle.Text);
        _level.Position = new Vector2(0, 28);
        Body.AddChild(_level);
        _xp = UiStyle.Label("", 13, UiStyle.TextDim);
        _xp.Position = new Vector2(0, 48);
        Body.AddChild(_xp);

        _free = UiStyle.Label("", 15, UiStyle.Gold, outline: true);
        _free.Position = new Vector2(0, 78);
        Body.AddChild(_free);

        for (var i = 0; i < Attributes.Length; i++)
        {
            var y = 108 + i * 40;
            var row = new Panel { Position = new Vector2(0, y), Size = new Vector2(286, 34), MouseFilter = Control.MouseFilterEnum.Pass, TooltipText = Attributes[i].Hint };
            row.AddThemeStyleboxOverride("panel", UiStyle.Slot());
            Body.AddChild(row);
            _rows[i] = row;

            var name = UiStyle.Label(Attributes[i].Name, 15);
            name.Position = new Vector2(10, 7);
            row.AddChild(name);

            _values[i] = UiStyle.Label("", 15, UiStyle.Gold);
            _values[i].Position = new Vector2(150, 7);
            _values[i].Size = new Vector2(80, 20);
            _values[i].HorizontalAlignment = HorizontalAlignment.Right;
            row.AddChild(_values[i]);

            var attribute = Attributes[i].Id;
            _plus[i] = UiStyle.Button("+", 16);
            _plus[i].Position = new Vector2(246, 3);
            _plus[i].Size = new Vector2(34, 28);
            _plus[i].TooltipText = "Distribuir 1 ponto (Shift+clique: 10)";
            _plus[i].Pressed += () => AddPointRequested?.Invoke(attribute, Input.IsKeyPressed(Key.Shift) ? 10 : 1);
            row.AddChild(_plus[i]);
        }

        _derived = UiStyle.Label("", 13, UiStyle.TextDim);
        _derived.Position = new Vector2(0, 272);
        _derived.Size = new Vector2(286, 0);
        _derived.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_derived);
    }

    public void Refresh(PlayerStats s)
    {
        _name.Text = s.Name;
        _level.Text = $"{s.ClassName}  ·  Nível {s.Level}";
        _xp.Text = s.ExperienceToNext > 0
            ? $"XP {s.Experience.ToString("N0", Pt)} / {s.ExperienceToNext.ToString("N0", Pt)}"
            : "Nível máximo";
        _free.Text = $"Pontos livres: {s.FreePoints}";
        _free.AddThemeColorOverride("font_color", s.FreePoints > 0 ? UiStyle.Gold : UiStyle.TextDim);

        int[] values = { s.Strength, s.Agility, s.Vitality, s.Energy, s.Command };
        int[] bonus = { s.Gear.Strength, s.Gear.Agility, s.Gear.Vitality, s.Gear.Energy, s.Gear.Command }; // decisão #93: itens Ancient
        for (var i = 0; i < values.Length; i++)
        {
            _values[i].Text = values[i].ToString(Pt) + (bonus[i] > 0 ? $" +{bonus[i]}" : "");
            _values[i].AddThemeColorOverride("font_color", bonus[i] > 0 ? MUClassicEvolution.Client.Items.ItemVisuals.AncientName : UiStyle.Gold);
            _plus[i].Disabled = s.FreePoints <= 0;
        }
        // Comando só existe no Dark Lord (como no original); nas outras classes a linha some.
        var hasCommand = s.Class == MuClassicEvolution.Server.Persistence.CharacterClass.DarkLord;
        _rows[4].Visible = hasCommand;
        _derived.Position = new Vector2(0, hasCommand ? 312 : 272);

        _derived.Text =
            $"Ataque físico: {s.PhysicalAttackMin} – {s.PhysicalAttackMax}\n" +
            (s.UsesMagic ? $"Ataque mágico: {s.MagicAttackMin} – {s.MagicAttackMax}\n" : "") +
            $"Defesa: {s.Defense}" + (s.ArmorDefense > 0 ? $"  ({s.AgilityDefense} + {s.ArmorDefense} dos itens)" : "") + "\n" +
            $"Chance de crítico: {(s.CriticalChance * 100).ToString("0.0", Pt)}%\n" +
            // Decisão #109: taxa de ataque e de defesa, como no original (contra monstro · contra jogador).
            $"Taxa de ataque: {MuClassicEvolution.Server.Persistence.ClassFormulas.AttackRatePvm(s.Class, s.Level, s.TotalStrength, s.TotalAgility, s.TotalCommand) + s.Gear.AttackRate}" +
            $"  ·  PvP {MuClassicEvolution.Server.Persistence.ClassFormulas.AttackRatePvp(s.Class, s.Level, s.TotalAgility) + s.Gear.AttackRate}\n" +
            $"Taxa de defesa: {(int)(MuClassicEvolution.Server.Persistence.ClassFormulas.DefenseRatePvm(s.Class, s.TotalAgility) * (1 + s.Gear.EvasionBonus))}" +
            $"  ·  PvP {(int)(MuClassicEvolution.Server.Persistence.ClassFormulas.DefenseRatePvp(s.Class, s.Level, s.TotalAgility) * (1 + s.Gear.EvasionBonus))}\n" +
            (s.Gear.ExcellentChance > 0 ? $"Chance de dano Excelente: {(s.Gear.ExcellentChance * 100).ToString("0", Pt)}%\n" : "") + // decisão #91
            GearLine(s.Gear) +
            $"Intervalo de ataque: {s.AttackCooldownMs} ms\n" +
            $"HP {s.MaxHp}   ·   MP {s.MaxMp}   ·   AG {s.MaxAg}";
    }

    /// <summary>Decisão #91: o que as peças Excelentes dão ao apanhar (só aparece quando tem).</summary>
    private static string GearLine(MuClassicEvolution.Server.Persistence.GearBonuses g)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (g.DamageReduction > 0) parts.Add($"dano recebido −{g.DamageReduction * 100:0}%");
        if (g.Reflect > 0) parts.Add($"reflete {g.Reflect * 100:0}%");
        if (g.EvasionBonus > 0) parts.Add($"esquiva +{g.EvasionBonus * 100:0}%");
        if (g.ZenPercent > 0) parts.Add($"Zen +{g.ZenPercent * 100:0}%");
        if (g.WingDamage > 0) parts.Add($"asas: dano +{g.WingDamage * 100:0}%, absorve {g.WingAbsorb * 100:0}%"); // decisão #92
        if (g.ShieldBlock > 0) parts.Add($"escudo: bloqueia {g.ShieldBlock * 100:0.#}%");
        // Decisão #93: o que os sets Ancient somam além dos atributos.
        if (g.SkillDamage > 0) parts.Add($"dano das habilidades +{g.SkillDamage}");
        if (g.FinalDamage > 0) parts.Add($"dano +{g.FinalDamage}");
        if (g.WizardryPercent > 0) parts.Add($"dano mágico +{g.WizardryPercent * 100:0}%");
        if (g.Defense > 0) parts.Add($"defesa +{g.Defense}");
        if (g.HpFlat > 0) parts.Add($"HP +{g.HpFlat}");
        if (g.MpFlat > 0) parts.Add($"MP +{g.MpFlat}");
        if (g.DoubleDamage > 0) parts.Add($"dano dobrado {g.DoubleDamage * 100:0}%");
        // Decisão #114: resistências dos anéis e colares e a recuperação de HP.
        if (g.IceResist > 0) parts.Add($"resist. gelo {g.IceResist}");
        if (g.PoisonResist > 0) parts.Add($"resist. veneno {g.PoisonResist}");
        if (g.LightningResist > 0) parts.Add($"resist. raio {g.LightningResist}");
        if (g.FireResist > 0) parts.Add($"resist. fogo {g.FireResist}");
        if (g.HpRecovery > 0) parts.Add($"recupera HP +{g.HpRecovery * 100:0}%");
        if (g.IgnoreDefense > 0) parts.Add($"ignora defesa {g.IgnoreDefense * 100:0}%");
        return parts.Count == 0 ? "" : "Itens: " + string.Join(" · ", parts) + "\n";
    }
}
