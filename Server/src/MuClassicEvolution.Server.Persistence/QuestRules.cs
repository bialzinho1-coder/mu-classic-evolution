using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Uma missão de classe do original: quem dá, nível, Zen pra começar, o item que pede e onde ele cai.</summary>
public readonly record struct QuestDef(int Index, string Name, int NpcId, int MinLevel, long Zen, int DropMinLevel, int DropMaxLevel, string Reward);

/// <summary>
/// Missões de classe (decisão #87, Era 8e), como no original (referência de leitura: as missões "legadas" do OpenMU,
/// licença MIT). Sebina, em Devias: <b>Pergaminho do Imperador</b> (nível 150, 1.000.000 Zen, +10 pontos) e
/// <b>Tesouros de Mu</b> (nível 150, 2.000.000 Zen, +10 pontos e a 2ª classe: Blade Knight, Soul Master, Muse Elf).
/// Marlon, em Lorencia: <b>Status de Herói</b> (nível 220, 3.000.000 Zen, +1 ponto por nível depois do 220; a Muse Elf
/// ganha a Flecha Infinita) e, só pro Blade Knight, <b>Segredo da Pedra Escura</b> (nível 220, 2.000.000 Zen, o Combo).
/// O item de cada missão cai de monstros na faixa de nível do original (só pra quem está na missão, 0,1% por morte);
/// até existirem esses mapas, a Sebina e o Marlon vendem os itens pra teste (escolha do usuário). MG e DL não têm
/// essas missões no original. A 2ª classe muda o nome e libera o Marlon (asas e itens de 2ª classe vêm depois).
/// <para>Estado guardado no personagem (<see cref="Character.QuestState"/>): missões feitas × 2 + 1 se a próxima está aceita.</para>
/// Arquivo compartilhado com o cliente.
/// </summary>
public static class QuestRules
{
    public const int SebinaNpcId = 11, MarlonNpcId = 12;

    // Itens das missões.
    public const int ScrollOfEmperor = 86, BrokenSword = 87, SoulShardOfWizard = 88, TearOfElf = 89;

    public static readonly QuestDef[] Quests =
    [
        new(0, "Pergaminho do Imperador", SebinaNpcId, 150, 1_000_000, 45, 60, "+10 pontos"),
        new(1, "Tesouros de Mu", SebinaNpcId, 150, 2_000_000, 62, 76, "+10 pontos e a 2ª classe"),
        new(2, "Status de Herói", MarlonNpcId, 220, 3_000_000, 72, 108, "+1 ponto por nível depois do 220"),
        new(3, "Segredo da Pedra Escura", MarlonNpcId, 220, 2_000_000, 78, 108, "o Combo"),
    ];

    /// <summary>Chance de o item da missão cair, por monstro na faixa de nível (original: 10/10000).</summary>
    public const double DropChance = 0.001;

    public static bool HasQuests(CharacterClass c) => c is CharacterClass.DarkKnight or CharacterClass.DarkWizard or CharacterClass.FairyElf;

    public static int Completed(int questState) => questState / 2;
    public static bool Active(int questState) => questState % 2 == 1;

    /// <summary>Quantas missões a classe tem (o Combo é só do cavaleiro).</summary>
    public static int QuestCount(CharacterClass c) => c == CharacterClass.DarkKnight ? 4 : HasQuests(c) ? 3 : 0;

    /// <summary>A próxima missão da classe (nula = acabou ou a classe não tem).</summary>
    public static QuestDef? Next(CharacterClass c, int questState) =>
        Completed(questState) < QuestCount(c) ? Quests[Completed(questState)] : null;

    /// <summary>O item que a missão pede pra essa classe.</summary>
    public static int ItemFor(QuestDef quest, CharacterClass c) => quest.Index switch
    {
        1 => c switch { CharacterClass.DarkWizard => SoulShardOfWizard, CharacterClass.FairyElf => TearOfElf, _ => BrokenSword },
        3 => BrokenSword,
        _ => ScrollOfEmperor,
    };

    /// <summary>Já fez a 2ª classe (Tesouros de Mu)?</summary>
    public static bool Evolved(int questState) => Completed(questState) >= 2;

    /// <summary>Status de Herói feito (+1 ponto por nível depois do 220)?</summary>
    public static bool Hero(int questState) => Completed(questState) >= 3;

    /// <summary>O Blade Knight terminou o Segredo da Pedra Escura?</summary>
    public static bool HasCombo(CharacterClass c, int questState) => c == CharacterClass.DarkKnight && Completed(questState) >= 4;

    /// <summary>Nome da classe com a 2ª classe.</summary>
    public static string? EvolvedName(CharacterClass c, int questState) => !Evolved(questState) ? null : c switch
    {
        CharacterClass.DarkKnight => "Blade Knight",
        CharacterClass.DarkWizard => "Soul Master",
        CharacterClass.FairyElf => "Muse Elf",
        _ => null,
    };

    /// <summary>Pontos a mais por nível ganho (Status de Herói: +1 depois do nível 220).</summary>
    public static int ExtraPoints(int questState, int newLevel) => Hero(questState) && newLevel > 220 ? 1 : 0;

    /// <summary>Por que não pode aceitar a próxima missão nesse NPC (nulo = pode).</summary>
    public static string? AcceptProblem(CharacterClass c, int level, long zen, int questState, int npcId)
    {
        if (!HasQuests(c)) return "Não tenho missão pra sua classe.";
        if (Next(c, questState) is not { } quest) return "Você já fez todas as missões.";
        if (quest.NpcId != npcId) return $"Sua próxima missão é com {(quest.NpcId == SebinaNpcId ? "a Sebina, em Devias" : "o Marlon, em Lorencia")}.";
        if (Active(questState)) return $"Você já está na missão \"{quest.Name}\".";
        if (level < quest.MinLevel) return $"\"{quest.Name}\" pede nível {quest.MinLevel}.";
        if (zen < quest.Zen) return $"\"{quest.Name}\" custa {quest.Zen:N0} Zen pra começar.";
        return null;
    }

    /// <summary>O que a missão atual pede, pro NPC mostrar.</summary>
    public static string Describe(CharacterClass c, int questState, int npcId)
    {
        if (!HasQuests(c)) return "Não tenho missão pra sua classe.";
        if (Next(c, questState) is not { } quest) return "Você já fez todas as missões.";
        if (quest.NpcId != npcId) return $"Sua próxima missão é com {(quest.NpcId == SebinaNpcId ? "a Sebina, em Devias" : "o Marlon, em Lorencia")}.";
        var item = ItemCatalog.Templates[ItemFor(quest, c)].Name;
        return Active(questState)
            ? $"Missão \"{quest.Name}\": traga {item} (cai de monstros nível {quest.DropMinLevel}–{quest.DropMaxLevel}). Recompensa: {quest.Reward}."
            : $"Missão \"{quest.Name}\" (nível {quest.MinLevel}, {quest.Zen:N0} Zen pra começar): trazer {item}. Recompensa: {quest.Reward}.";
    }

    /// <summary>Item de missão que cai desse monstro pra quem está na missão (nulo = nenhum).</summary>
    public static int? RollQuestDrop(CharacterClass c, int questState, int monsterLevel, Random random)
    {
        if (!Active(questState) || Next(c, questState) is not { } quest) return null;
        if (monsterLevel < quest.DropMinLevel || monsterLevel > quest.DropMaxLevel) return null;
        return random.NextDouble() < DropChance ? ItemFor(quest, c) : null;
    }

    // --- Combo do Blade Knight ----------------------------------------------------------------

    /// <summary>1º passo: um golpe da arma; 2º e último: Golpe Giratório, Golpe Furioso ou Golpe Mortal (diferente do anterior).</summary>
    private static readonly HashSet<int> ComboFirst = [901, 902, 903, 904, 905];
    private static readonly HashSet<int> ComboNext = [906, 907, 908];

    /// <summary>Tempo pra fechar o Combo depois do 1º golpe (original: 3 s).</summary>
    public static readonly TimeSpan ComboWindow = TimeSpan.FromSeconds(3);

    /// <summary>Andamento do Combo de um personagem.</summary>
    public sealed class ComboState
    {
        public int Step { get; set; }
        public int LastSkill { get; set; }
        public DateTimeOffset StartedAt { get; set; }
    }

    /// <summary>Registra um golpe; devolve true se ele fechou o Combo (3º golpe certo dentro de 3 s).</summary>
    public static bool RegisterCombo(ComboState state, int skillId, DateTimeOffset now)
    {
        if (state.Step > 0 && now - state.StartedAt > ComboWindow) state.Step = 0;
        if (state.Step == 0 || (state.Step > 0 && !ComboNext.Contains(skillId)) || skillId == state.LastSkill)
        {
            (state.Step, state.LastSkill, state.StartedAt) = ComboFirst.Contains(skillId) ? (1, skillId, now) : (0, 0, now);
            return false;
        }
        if (state.Step == 1)
        {
            (state.Step, state.LastSkill) = (2, skillId);
            return false;
        }
        state.Step = 0;
        state.LastSkill = 0;
        return true;
    }

    /// <summary>
    /// Dano a mais do Combo (fórmula conhecida da comunidade, não está na referência): Força × 1,5 + Agilidade +
    /// Energia, na escala de dano do jogo (× 9,6).
    /// </summary>
    public static int ComboDamage(int strength, int agility, int energy) =>
        (int)((strength * 1.5 + agility + energy) * ClassFormulas.DamageScale);

    // --- Flecha Infinita (Muse Elf com Status de Herói) ---------------------------------------

    /// <summary>Flecha Infinita: os tiros não gastam flecha por 10 minutos (original: 600 s).</summary>
    public const int InfinityArrow = 1108;
    public const int InfinityArrowSeconds = 600;
}
