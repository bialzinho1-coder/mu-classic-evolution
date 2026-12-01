namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Subida de nível e distribuição de pontos de atributo (decisão #59). Única fonte dessa regra —
/// antes o laço de subir de nível estava copiado em três serviços de combate, e nenhum deles dava
/// pontos de atributo ao jogador.
/// </summary>
public static class LevelProgression
{
    public const int MaxLevel = 400;

    /// <summary>
    /// Soma a XP, sobe quantos níveis ela permitir (até o nível 400) e credita
    /// <see cref="ClassBaseStats.PointsPerLevel"/> pontos livres por nível ganho. Retorna quantos
    /// níveis o personagem subiu.
    /// </summary>
    public static int ApplyExperience(Character character, long experience)
    {
        character.Experience += experience;

        var levelsGained = 0;
        while (character.Level < MaxLevel && character.Experience >= CombatFormulas.ExpNeeded(character.Level))
        {
            character.Experience -= CombatFormulas.ExpNeeded(character.Level);
            character.Level++;
            levelsGained++;
            character.FreePoints += QuestRules.ExtraPoints(character.QuestState, character.Level); // decisão #87: Status de Herói
        }

        character.FreePoints += levelsGained * ClassBaseStatsTable.Values[character.Class].PointsPerLevel;
        return levelsGained;
    }

    /// <summary>Move pontos livres para um atributo. Comando só pode receber pontos no Dark Lord.</summary>
    public static (bool Success, string Message) AllocatePoints(Character character, AttributeType attribute, int amount)
    {
        if (amount <= 0)
            return (false, "Quantidade de pontos precisa ser maior que zero.");

        if (amount > character.FreePoints)
            return (false, $"Pontos livres insuficientes ({character.FreePoints} disponíveis).");

        switch (attribute)
        {
            case AttributeType.Strength:
                character.Strength += amount;
                break;
            case AttributeType.Agility:
                character.Agility += amount;
                break;
            case AttributeType.Vitality:
                character.Vitality += amount;
                break;
            case AttributeType.Energy:
                character.Energy += amount;
                break;
            case AttributeType.Command when character.Class == CharacterClass.DarkLord:
                character.Command += amount;
                break;
            case AttributeType.Command:
                return (false, "Só o Dark Lord tem o atributo Comando.");
            default:
                return (false, "Atributo inválido.");
        }

        character.FreePoints -= amount;
        return (true, $"{amount} ponto(s) distribuído(s). Restam {character.FreePoints}.");
    }
}
