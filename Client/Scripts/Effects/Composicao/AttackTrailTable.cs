using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Items;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Effects.Composicao;

/// <summary>
/// Uma fita do ataque normal, já nos termos do <see cref="WeaponTrail"/>: de que mão, a janela em fração do clipe, a
/// persistência em segundos de tempo real, onde a fita começa na lâmina (fração a partir do cabo), cor com a opacidade
/// e a força do brilho.
/// </summary>
internal readonly record struct AttackTrail(string Id, bool Right, double Start, double End, double Keep, float From, Color Color, float Power);

/// <summary>
/// Rastro da arma no ataque normal (pedido do Diretor, 2026-12-10): que fitas cada clipe de ataque liga. Os valores vêm
/// das composições da Bancada de Animação gravadas em <c>Assets/Efeitos/Composicoes/*.json</c> (formato
/// "bancada-composicao"), uma por clipe REAL (AttackDual, Attack2H...), e continuam "proposta" até o Diretor ver no jogo.
/// Daqui só saem PARÂMETROS: quem desenha é o <see cref="WeaponTrail"/> de sempre, que segue a arma ao vivo. O acerto da
/// composição é só conferido contra a regra (aviso se diferir); o instante do dano continua sendo o do jogo.
/// Sem a pasta, sem arquivo para o clipe ou com a composição inválida: sem rastro naquele clipe, nunca erro no meio do jogo.
/// Desliga tudo: <c>MU_RASTRO_ATAQUE=0</c> no ambiente, ou <c>-- --sem-rastro-ataque</c> na linha de comando.
/// </summary>
internal static class AttackTrailTable
{
    public const string Folder = "res://Assets/Efeitos/Composicoes";

    /// <summary>A chave, lida uma vez (o mesmo jeito da chave de cenário, Game.NewLorencia).</summary>
    public static bool Enabled { get; } =
        !(OS.GetCmdlineUserArgs().Contains("--sem-rastro-ataque") || OS.GetEnvironment("MU_RASTRO_ATAQUE") == "0");

    private static Dictionary<string, AttackTrail[]>? _byClip;
    private static readonly List<string> Notes = new();

    /// <summary>
    /// As fitas do clipe real (o que toca por trás do nome, HeroGearView.SourceClip); nulo se não há, ou com a chave
    /// desligada. A pasta é lida na primeira consulta.
    /// </summary>
    public static IReadOnlyList<AttackTrail>? For(string clip)
    {
        if (!Enabled) return null;
        _byClip ??= LoadSafely(Folder);
        return _byClip.TryGetValue(clip, out var trails) && trails.Length > 0 ? trails : null;
    }

    /// <summary>Lê de novo, desta pasta (nulo = a do jogo). Só os testes chamam: o jogo lê uma vez e fica com o que leu.</summary>
    internal static void Reload(string? folder = null) => _byClip = Load(folder ?? Folder);

    /// <summary>Os clipes com fita e quantas cada um tem (para os testes e o registro).</summary>
    internal static IReadOnlyDictionary<string, int> Clips => (_byClip ??= LoadSafely(Folder)).ToDictionary(p => p.Key, p => p.Value.Length);

    /// <summary>O que a última leitura recusou ou estranhou.</summary>
    internal static IReadOnlyList<string> LastNotes => Notes;

    /// <summary>
    /// A leitura que o jogo usa: o rastro é só aparência e é chamado no meio do ataque (antes de o golpe ir ao servidor),
    /// então nenhuma falha de leitura pode passar daqui. Se falhar, o jogo fica sem rastro e não tenta de novo a cada golpe.
    /// </summary>
    private static Dictionary<string, AttackTrail[]> LoadSafely(string folder)
    {
        try { return Load(folder); }
        catch (Exception e)
        {
            GD.PushWarning($"Rastro do ataque: não deu para ler {folder} ({e.GetType().Name}: {e.Message}); o jogo segue sem rastro no ataque normal.");
            return new Dictionary<string, AttackTrail[]>();
        }
    }

    private static Dictionary<string, AttackTrail[]> Load(string folder)
    {
        var table = new Dictionary<string, AttackTrail[]>();
        Notes.Clear();
        using var dir = DirAccess.Open(folder);
        if (dir is null) return table; // sem a pasta: sem rastro, sem aviso
        foreach (var file in dir.GetFiles().Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.Ordinal))
        {
            var path = folder.TrimEnd('/') + "/" + file;
            try
            {
                var c = EffectComposition.Parse(Godot.FileAccess.GetFileAsString(path));
                if (table.ContainsKey(c.Clip))
                {
                    Note($"{file}: já há uma composição para o clipe {c.Clip}; esta fica de fora");
                    continue;
                }
                var trails = new List<AttackTrail>();
                foreach (var t in c.Trails)
                {
                    if (Convert(c, t, out var why) is { } trail) trails.Add(trail);
                    else Note($"{file}: rastro {t.Id} fica de fora ({why})");
                }
                table[c.Clip] = trails.ToArray();
                // o dano sai no instante da regra do jogo; a composição só diz onde a bancada supôs que ele estava
                var rule = WeaponLooks.TimingOf(c.Clip)?.Impact ?? AnimationRules.ImpactFractionOf(c.Clip);
                if (c.Impact is { } impact && Math.Abs(impact - rule) > 1e-4)
                    Note($"{file}: o acerto da composição ({impact:0.###}) não é o do jogo para {c.Clip} ({rule:0.###}); vale o do jogo");
            }
            catch (CompositionException e)
            {
                Note($"{file}: composição inválida, sem rastro para o clipe dela ({e.Message})");
            }
        }
        return table;
    }

    /// <summary>
    /// A trilha nos termos do WeaponTrail, que só sabe desenhar de um ponto da lâmina até a PONTA da mesma arma. Qualquer
    /// outra coisa (âncora na mão, no osso, com deslocamento, "até" que não é a ponta) é recusada, com o motivo.
    /// </summary>
    private static AttackTrail? Convert(EffectComposition c, TrailDef t, out string why)
    {
        why = "";
        var to = c.Anchor(t.To);
        var from = c.Anchor(t.From);
        if (to is not { Kind: AnchorKind.Weapon, Problem: null } || to.Fraction != 1 || Shifted(to))
            why = $"o \"ate\" ({t.To}) tem de ser a ponta da arma";
        else if (from is not { Kind: AnchorKind.Weapon, Problem: null } || from.Right != to.Right || !(from.Fraction >= 0 && from.Fraction < 1) || Shifted(from))
            why = $"o \"de\" ({t.From}) tem de ser um ponto da lâmina da mesma arma";
        else if (!(Math.Min(1, t.End) > Math.Max(0, t.Start)))
            why = "a janela é vazia";
        else if (!(t.Keep > 0))
            why = "a persistência tem de ser maior que zero";
        if (why.Length > 0) return null;
        return new AttackTrail(t.Id, to!.Right, Math.Max(0, t.Start), Math.Min(1, t.End), t.Keep, (float)from!.Fraction,
            new Color((float)t.R, (float)t.G, (float)t.B, (float)t.Opacity), (float)t.Power);
    }

    private static bool Shifted(AnchorDef a) => a.Offset is { } o && o.Length > 1e-9;

    private static void Note(string text)
    {
        Notes.Add(text);
        GD.PushWarning("Rastro do ataque: " + text);
    }
}
