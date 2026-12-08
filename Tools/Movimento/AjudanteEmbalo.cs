using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (DEC-182). Não faz parte do jogo: fica em Tools/Movimento/ e é copiado para Client/Scripts só na cópia de
/// teste, para o embalo_jogo.gd ler o embalo do herói e pôr em cena um "outro jogador" de mentira. A sombra entra pela
/// mesma função que recebe a lista do servidor (ApplyOtherPlayers), com a posição em casas inteiras, como o servidor manda.
/// </summary>
public partial class AjudanteEmbalo : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Guid ShadowId = new("00000000-0000-0000-0000-000000000182");

    /// <summary>O embalo do herói neste quadro.</summary>
    public Godot.Collections.Dictionary Embalo(Node game)
    {
        var m = (MovementRules.Momentum)typeof(Game).GetField("_momentum", Any)!.GetValue(game)!;
        return new Godot.Collections.Dictionary { ["moving_for"] = m.MovingFor, ["run"] = m.Run, ["running"] = m.Running };
    }

    private static void Apply(Node game, List<PlayerViewData> players) =>
        typeof(Game).GetMethod("ApplyOtherPlayers", Any)!.Invoke(game, new object[] { players });

    /// <summary>Uma atualização do "servidor": o outro jogador está neste ponto do mundo.</summary>
    public void Shadow(Node game, Vector3 at)
    {
        var l = (Vector2)typeof(Game).GetMethod("WorldToLogicalF", Any)!.Invoke(null, new object[] { at })!;
        Apply(game, new List<PlayerViewData>
        {
            new(ShadowId, "Sombra", GameSession.ActiveCharacterClass, 1, MathF.Round(l.X), MathF.Round(l.Y), false),
        });
    }

    public void ClearShadow(Node game) => Apply(game, new List<PlayerViewData>());

    /// <summary>Clipe, ritmo e lugar do outro jogador de mentira (vazio se ele não está em cena).</summary>
    public Godot.Collections.Dictionary ShadowInfo(Node game)
    {
        var others = (IDictionary)typeof(Game).GetField("_others", Any)!.GetValue(game)!;
        foreach (DictionaryEntry e in others)
        {
            var other = e.Value!;
            var anim = other.GetType().GetField("_anim", Any)!.GetValue(other) as AnimationPlayer;
            var root = (Node3D)other.GetType().GetField("_root", Any)!.GetValue(other)!;
            return new Godot.Collections.Dictionary
            {
                ["clip"] = anim?.CurrentAnimation ?? "", ["scale"] = anim?.SpeedScale ?? 0f, ["at"] = root.GlobalPosition,
            };
        }
        return new Godot.Collections.Dictionary();
    }
}
