using System;
using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Raiz de um efeito (VFX, 2026-12-08): conta o próprio tempo, chama o <see cref="Tick"/> a cada quadro com a idade
/// em segundos e se apaga sozinha em <see cref="Life"/> segundos, levando todos os filhos junto. Nada do efeito
/// fica vivo depois disso. <see cref="Live"/> conta quantas estão na cena (para conferir vazamento).
/// Com <see cref="Follow"/>, a raiz anda junto com esse nó (o efeito em volta do herói vai com ele).
/// Com <see cref="Claim"/>, um efeito novo do mesmo tipo no mesmo dono tira o anterior da cena (reinicia em vez de empilhar).
/// </summary>
public partial class VfxNode : Node3D
{
    public static int Live { get; private set; }

    public double Life { get; set; } = 1;
    public double Age { get; private set; }
    public Action<VfxNode, double>? Tick { get; set; }

    /// <summary>Nó que a raiz acompanha a cada quadro (os pés do herói). Nulo = fica onde nasceu.</summary>
    public Node3D? Follow { get; set; }

    private static readonly Dictionary<(ulong Owner, string Kind), VfxNode> Claimed = new();
    private (ulong Owner, string Kind)? _claim;

    /// <summary>
    /// Este efeito é o único do tipo <paramref name="kind"/> no <paramref name="owner"/>: o anterior, se ainda estiver
    /// vivo, sai da cena agora (o golpe novo reinicia o efeito, não põe um segundo por cima).
    /// </summary>
    public void Claim(Node owner, string kind)
    {
        var key = (owner.GetInstanceId(), kind);
        if (Claimed.TryGetValue(key, out var old) && IsInstanceValid(old) && old != this) old.Finish();
        Claimed[key] = this;
        _claim = key;
    }

    /// <summary>Some agora (sem esperar a vida acabar).</summary>
    public void Finish()
    {
        Tick = null;
        Follow = null;
        Release();
        Visible = false; // sai da tela neste quadro
        QueueFree();
    }

    public override void _EnterTree() => Live++;

    public override void _ExitTree()
    {
        Live--;
        Release();
    }

    private void Release()
    {
        if (_claim is { } key && Claimed.TryGetValue(key, out var mine) && mine == this) Claimed.Remove(key);
        _claim = null;
    }

    public override void _Process(double delta)
    {
        Age += delta;
        if (Age >= Life)
        {
            Tick = null;
            QueueFree();
            return;
        }
        if (Follow is { } target)
        {
            if (IsInstanceValid(target) && target.IsInsideTree()) GlobalPosition = target.GlobalPosition;
            else Follow = null;
        }
        Tick?.Invoke(this, Age);
    }
}
