using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MUClassicEvolution.Client.Effects.Composicao;

/// <summary>
/// O condutor do efeito composto de uma habilidade NO JOGO (F2-E5): monta os clarões, as rajadas e as peças ligadas de
/// uma composição da bancada no instante do acerto, leva o tempo delas a cada quadro e sai da cena quando tudo acabou.
/// SÓ EXISTE COM A CHAVE MU_HABILIDADE_COMPOSTA LIGADA: quem o cria é o <see cref="SkillEffectTable.TryPlay"/>.
/// <para>
/// ALVO REAL: a posição do alvo é levada aos eixos do herói (<see cref="CompositionSpace"/>) e a composição recebe uma
/// cópia com o alvo trocado (<see cref="EffectComposition.WithTarget"/>: distância e lateral reais; altura e raio os da
/// composição). O desnível entre o herói e o alvo não entra (lacuna L12: o alvo da composição fica no chão do herói).
/// </para>
/// <para>
/// ACERTO REAL: o efeito nasce na chamada do acerto, a mesma em que o efeito feito à mão nasceria. O "agora" é
/// <c>t0 = acerto · T</c> (s do clipe a 1×) e, a cada quadro, <c>t = t0 + e · v</c>: <c>e</c> é o tempo real somado e
/// <c>v</c> a velocidade do golpe (o SpeedScale do AnimationPlayer no acerto, se o clipe da habilidade é o que está
/// tocando e o número serve; senão 1). As contas são as do adaptador (<see cref="CompositionMath.ShotTime(double, double)"/>
/// e <see cref="CompositionMath.ToClip"/>): nenhuma conta nova.
/// </para>
/// <para>
/// A POSE É A DO ACERTO: o jogo não volta o clipe para amostrar outro instante, então toda âncora de osso, mão ou arma
/// vale onde está na chamada, mesmo para um disparo marcado para outro instante; a direção "contra a lâmina" de uma
/// rajada cai na normal. Âncoras de herói, de alvo e de mundo não dependem da pose. O que dispararia antes do acerto
/// entra já com a idade que teria (ou não aparece, se já teria acabado).
/// </para>
/// <para>
/// IGNORA O BLOCO <c>rastro</c>: o rastro da habilidade continua o do jogo (StartSkillTrail, que liga no lançamento).
/// Daqui não nasce <see cref="ComposedTrailMesh"/> nenhum. As partículas seguem <see cref="Vfx.Amount"/>; o clarão não
/// cria luz abaixo do Alto (<see cref="Vfx.Lights"/>), por conta do <see cref="ComposedFlashView"/>.
/// </para>
/// <para>
/// ENTRA INTEIRO OU NÃO ENTRA: todos os disparos são calculados antes de qualquer nó; um disparo com erro não cria nó
/// nenhum, e uma peça que não pode aparecer ou uma exceção tiram de vista na hora o que já tinha nascido (o nó sai da
/// cena no fim do mesmo quadro). SOME SOZINHO: cada desenho tem fim finito (o leitor recusa número que não é finito),
/// conferido na montagem; os nós são filhos deste, e quando o último acaba este sai da cena.
/// </para>
/// <para>
/// DOIS TIPOS DE FALHA AO MONTAR (<see cref="StartFailure"/>). DO HERÓI, passageira: o modelo fora da cena, sem o nó do
/// herói, sem AnimationPlayer, sem o clipe da habilidade ou com um clipe de duração que não serve. Não é defeito da
/// composição: neste golpe sai o efeito feito à mão e o golpe seguinte tenta de novo. DA COMPOSIÇÃO: um disparo com
/// erro (âncora que não resolve), uma peça que não pode ser criada, nada vivo no acerto, ou uma exceção: a habilidade
/// fica marcada como quebrada (<see cref="SkillEffectTable.MarkBroken"/>) e segue com o efeito feito à mão até o fim da sessão.
/// </para>
/// <para>
/// FALHA NO MEIO DO EFEITO (um quadro lança depois de o efeito já estar em cena): o resto do efeito DAQUELE golpe é
/// cortado, os nós saem e nada o substitui; o efeito já tinha aparecido, e não se recomeça o feito à mão no meio. A
/// habilidade é marcada como quebrada, e só os golpes SEGUINTES voltam ao efeito feito à mão. Limitação aceita pelo
/// contrato da F2-E5.
/// </para>
/// Há outro condutor, o do ajudante de teste (Tools/Efeitos/AjudanteComposicao.cs), que anda por quadros do clipe
/// parado. Unificar os dois ficou fora da F2-E5.
/// </summary>
/// <summary>
/// Por que o <see cref="ComposedSkillEffect.Start"/> não montou o efeito. <see cref="Hero"/>: falta algo do herói neste
/// instante (passageira: a habilidade NÃO é marcada como quebrada). <see cref="Composition"/>: a composição não monta
/// (a habilidade fica quebrada até o fim da sessão).
/// </summary>
internal enum StartFailure
{
    None,
    Hero,
    Composition,
}

public partial class ComposedSkillEffect : Node
{
    /// <summary>O passo que a direção "contra a lâmina" pede ao disparo da rajada (s do clipe). Aqui não muda nada: a pose é uma só.</summary>
    private const double PoseStep = 1.0 / 60;

    /// <summary>Quantos condutores estão na cena (para conferir vazamento, como o <see cref="VfxNode.Live"/>).</summary>
    public static int Live { get; private set; }

    private EffectComposition _c = null!;
    private Node3D _hero = null!;
    private CompositionRig _rig = null!;
    private readonly List<(ComposedPieceView View, PieceDef Piece)> _pieces = new();
    private readonly List<ComposedFlashView> _flashes = new();
    private readonly List<ComposedBurstView> _bursts = new();
    private double _t0;
    private bool _follows, _done;

    public int SkillId { get; private set; }

    /// <summary>A velocidade do golpe com que o efeito foi montado (1 = o clipe a 1×).</summary>
    public double StrikeSpeed { get; private set; } = CompositionMath.DefaultStrikeSpeed;

    /// <summary>A duração do clipe da habilidade a 1× (s).</summary>
    public double ClipDuration { get; private set; }

    /// <summary>O tempo real somado desde o acerto (s).</summary>
    public double Elapsed { get; private set; }

    /// <summary>O instante do clipe em que o efeito está (s do clipe a 1×): t0 + tempo real × velocidade do golpe.</summary>
    public double ClipTime => _t0 + CompositionMath.ToClip(Elapsed, StrikeSpeed);

    /// <summary>O instante do clipe em que o último desenho acaba (s do clipe a 1×).</summary>
    public double End { get; private set; }

    /// <summary>O alvo real nos eixos do herói, como entrou na composição: distância (à frente) e lateral (à direita), em m.</summary>
    public (double Distance, double Lateral) Target { get; private set; }

    /// <summary>Quantas peças, rajadas e clarões foram montados (os que já acabaram continuam na conta).</summary>
    public (int Pieces, int Bursts, int Flashes) Mounted { get; private set; }

    /// <summary>
    /// Monta o efeito e o põe em cena no instante do acerto. Nulo, com o motivo em <paramref name="error"/> e o tipo da
    /// falha em <paramref name="failure"/> (do herói, passageira; ou da composição), quando não dá: nada fica desenhado.
    /// Pode lançar (quem chama, o <see cref="SkillEffectTable.TryPlay"/>, segura, e conta como falha da composição);
    /// antes de lançar tira de vista o que criou.
    /// </summary>
    internal static ComposedSkillEffect? Start(Node parent, int skillId, EffectComposition composition, Node3D model, AnimationPlayer? anim, Vector3 target,
        out string? error, out StartFailure failure)
    {
        error = Check(composition, model, anim, out var hero, out var duration, out failure);
        if (error is not null) return null;
        failure = StartFailure.Composition; // daqui em diante o herói está inteiro: o que falhar é da composição

        // a velocidade do golpe: a do AnimationPlayer, se é o clipe da habilidade que está tocando e o número serve; senão 1
        double speed = anim!.SpeedScale;
        if (!(anim.IsPlaying() && anim.CurrentAnimation == composition.GameName && double.IsFinite(speed) && speed > 0)) speed = CompositionMath.DefaultStrikeSpeed;

        // o alvo real nos eixos do herói (o desnível não entra: lacuna L12)
        var space = new CompositionSpace(hero!);
        var at = space.FromWorld(target);
        var c = composition.WithTarget(at.X, at.Z);

        var rig = new CompositionRig(hero!);
        var t0 = CompositionMath.ShotTime(composition.Impact!.Value, duration);
        var pose = rig.Snapshot(c, t0);
        PoseSample Now(double s) => pose; // a pose é a do acerto para todo instante: o jogo não volta o clipe

        // todos os disparos antes de qualquer nó: um erro aqui não deixa nada em cena
        var end = t0;
        var pieceShots = new PieceShot[c.Pieces.Count];
        for (var i = 0; i < pieceShots.Length; i++)
        {
            var shot = pieceShots[i] = c.Piece(c.Pieces[i], duration, Now);
            if (shot.Error is not null) { error = $"peça {c.Pieces[i].Id}: {shot.Error}"; return null; }
            end = Math.Max(end, EffectComposition.PieceEnd(c.Pieces[i], shot.S, duration, speed));
        }
        var flashShots = new FlashShot[c.Flashes.Count];
        for (var i = 0; i < flashShots.Length; i++)
        {
            var shot = flashShots[i] = c.Flash(c.Flashes[i], duration, Now);
            if (shot.Error is not null) { error = $"clarão {c.Flashes[i].Id}: {shot.Error}"; return null; }
            end = Math.Max(end, EffectComposition.FlashEnd(c.Flashes[i], shot, speed));
        }
        var burstShots = new BurstShot[c.Bursts.Count];
        for (var i = 0; i < burstShots.Length; i++)
        {
            var shot = burstShots[i] = c.Shot(c.Bursts[i], duration, PoseStep, Now);
            if (shot.Error is not null) { error = $"rajada {c.Bursts[i].Id}: {shot.Error}"; return null; }
            end = Math.Max(end, EffectComposition.BurstEnd(c.Bursts[i], shot, speed));
        }
        if (!double.IsFinite(end)) { error = "o fim do efeito não é um número finito"; return null; }

        var effect = new ComposedSkillEffect
        {
            Name = Vfx.Prefix + "ComposedSkill_" + skillId,
            _c = c, _hero = hero!, _rig = rig, _t0 = t0, _follows = c.Pieces.Any(p => p.Follow),
            SkillId = skillId, StrikeSpeed = speed, ClipDuration = duration, End = end, Target = (at.X, at.Z),
        };
        parent.AddChild(effect);
        try
        {
            // a ordem do efeito feito à mão: as malhas, a luz, as partículas
            for (var i = 0; i < pieceShots.Length; i++)
            {
                if (ComposedPieceView.Fire(effect, c.Pieces[i], pieceShots[i], duration, space, rig, out var why, speed) is not { } view)
                {
                    error = $"peça {c.Pieces[i].Id}: {why ?? "não pôde ser criada"}";
                    effect.Leave();
                    return null;
                }
                effect._pieces.Add((view, c.Pieces[i]));
            }
            for (var i = 0; i < flashShots.Length; i++) effect._flashes.Add(ComposedFlashView.Fire(effect, c.Flashes[i], flashShots[i], space, speed));
            for (var i = 0; i < burstShots.Length; i++) effect._bursts.Add(ComposedBurstView.Fire(effect, c.Bursts[i], burstShots[i], space, Vfx.Amount, speed));
            effect.Mounted = (effect._pieces.Count, effect._bursts.Count, effect._flashes.Count);
            // o quadro do acerto já sai desenhado (o efeito feito à mão também nasce visível na chamada)
            if (!effect.Advance())
            {
                // tudo já teria acabado antes do acerto: sem isto o golpe sairia sem efeito nenhum
                error = "nenhum desenho da composição está vivo no acerto";
                effect.Leave();
                return null;
            }
        }
        catch
        {
            effect.Leave();
            throw;
        }
        failure = StartFailure.None;
        return effect;
    }

    /// <summary>
    /// O que falta para montar (nulo = nada). Do herói (<see cref="StartFailure.Hero"/>): o nó dele na cena, o
    /// AnimationPlayer e o clipe da habilidade com duração que serve. Da composição: o evento de acerto.
    /// </summary>
    private static string? Check(EffectComposition composition, Node3D model, AnimationPlayer? anim, out Node3D? hero, out double duration, out StartFailure failure)
    {
        (hero, duration, failure) = (null, 0, StartFailure.Hero);
        if (!IsInstanceValid(model) || !model.IsInsideTree()) return "o modelo do herói não está na cena";
        hero = model.GetNodeOrNull<Node3D>(SkillEffectTable.HeroNode);
        if (hero is null) return $"o modelo do herói não tem o nó \"{SkillEffectTable.HeroNode}\" (os eixos da composição saem dele)";
        if (anim is null || !IsInstanceValid(anim)) return "o herói não tem AnimationPlayer";
        if (!anim.HasAnimation(composition.GameName)) return $"o herói não tem o clipe {composition.GameName}";
        duration = anim.GetAnimation(composition.GameName).Length;
        if (!(double.IsFinite(duration) && duration > 0)) return $"a duração do clipe {composition.GameName} não serve ({duration})";
        failure = StartFailure.Composition;
        if (composition.Impact is null) return "a composição não tem evento de acerto";
        failure = StartFailure.None;
        return null;
    }

    public override void _EnterTree() => Live++;

    public override void _ExitTree() => Live--;

    public override void _Process(double delta)
    {
        if (_done) return;
        try
        {
            Elapsed += delta;
            if (!Advance()) Leave();
        }
        catch (Exception e)
        {
            // um quadro falhou no meio do efeito: o resto do efeito DESTE golpe é cortado (os nós saem; o feito à mão não
            // recomeça no meio), um aviso, e a habilidade fica quebrada: os golpes seguintes saem com o efeito feito à mão
            Leave();
            try { SkillEffectTable.MarkBroken(SkillId, $"o efeito composto falhou no meio ({e.GetType().Name}: {e.Message})"); }
            catch { /* nem o aviso pode derrubar o quadro */ }
        }
    }

    /// <summary>Leva cada desenho ao instante de agora; os que acabaram saem (cada um se apaga). Falso = não sobrou nenhum.</summary>
    private bool Advance()
    {
        var t = ClipTime;
        // com "seguir": a âncora e os eixos de agora (se o herói saiu da cena, ou a âncora não resolve agora, valem os do disparo)
        PoseSample? pose = null;
        CompositionSpace? space = null;
        if (_follows && IsInstanceValid(_hero) && _hero.IsInsideTree())
        {
            pose = _rig.Snapshot(_c, t);
            space = new CompositionSpace(_hero);
        }
        for (var i = _pieces.Count - 1; i >= 0; i--)
        {
            var (view, piece) = _pieces[i];
            var anchor = pose is not null && piece.Follow ? _c.PieceAnchor(piece, pose).P : null;
            if (!view.Show(t, anchor, space)) _pieces.RemoveAt(i);
        }
        for (var i = _flashes.Count - 1; i >= 0; i--)
            if (!_flashes[i].Show(t)) _flashes.RemoveAt(i);
        for (var i = _bursts.Count - 1; i >= 0; i--)
            if (!_bursts[i].Show(t)) _bursts.RemoveAt(i);
        return _pieces.Count + _flashes.Count + _bursts.Count > 0;
    }

    /// <summary>
    /// Acabou (ou falhou): nada do efeito fica desenhado a partir deste quadro (os filhos somem de vista na hora) e o nó
    /// sai da cena no fim do quadro, com os filhos (QueueFree, como o <see cref="VfxNode"/>). Não roda mais nenhum quadro.
    /// </summary>
    private void Leave()
    {
        if (_done) return;
        _done = true;
        foreach (var child in GetChildren())
            if (child is Node3D drawn) drawn.Visible = false;
        _pieces.Clear();
        _flashes.Clear();
        _bursts.Clear();
        QueueFree();
    }
}
