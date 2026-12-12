using System;
using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client.Effects.Composicao;

/// <summary>
/// A peça de uma composição da bancada (F2-E3): UMA MALHA que nasce no disparo, orbita a âncora, gira sobre si, muda de
/// escala e apaga por curvas (<see cref="EffectComposition.PieceAt"/>). A malha vem de um de dois lugares:
///  - do CATÁLOGO: uma das fábricas de malha que o <see cref="Vfx"/> já tem (esfera, anel, faixa, arco, meia_lua,
///    lanca, lamina, risco_chao), com o material pelo nome: brilho (<see cref="Vfx.Glow"/>), brilho_frente (o mesmo,
///    por cima de tudo) ou sombra (o shader do <see cref="Vfx.Dark"/>). Nenhuma malha nova;
///  - da ARMA de uma mão: outro MeshInstance3D com o MESMO recurso de malha da arma (sem copiar geometria, como o jogo
///    já faz entre a mão e as costas), posto pelo quadro canônico (a lâmina no +Y da peça) em volta do pivô. Com o
///    material "proprio" não há material novo: a arma aparece como ela é e a opacidade vai pela propriedade
///    Transparency do nó (1 − opacidade).
/// Cor (gradiente × força), opacidade e revelar vão POR INSTÂNCIA no brilho (tint, fade, reveal). O shader da sombra não
/// tem tint por instância (a cor dele é do material): aqui a peça de sombra tem um material só dela, com esse shader, e
/// a cor é posta nele a cada instante; o Vfx.Dark guardado por cor não serve para cor que muda no tempo.
/// Função do tempo do clipe, como a rajada e o clarão compostos: o mesmo instante dá sempre o mesmo desenho.
/// Fica no mundo (TopLevel). A orientação usa os eixos do herói, nunca o giro do osso. Sem <c>seguir</c>, o centro e os
/// eixos são os do instante do disparo; com <c>seguir</c>, quem chama o <see cref="Show"/> passa a âncora e o espaço de
/// cada instante.
/// Some sozinha: no primeiro <see cref="Show"/> com t depois de <see cref="End"/> o nó sai da cena.
/// A ARMA DA MÃO NÃO É ESCONDIDA (isso é decisão do Diretor, reservada no formato) e a cópia não solta rastro.
/// SOMBRA PROJETADA: a cópia da arma com o material "proprio" projeta sombra, igual à arma da mão (CastShadow fica no
/// padrão do nó); as peças de brilho e de sombra pintada não projetam (CastShadow desligado). Decisão aceita na F2-E3.
/// PADRÕES DO CATÁLOGO: o jogo não lê o catálogo da bancada, e a bancada grava sempre <c>fonte.parametros</c> completos
/// e <c>material</c> na peça de catálogo. A peça que chega sem um deles não aparece: <see cref="Fire"/> devolve nulo e
/// o motivo diz qual parâmetro (ou que o material) falta. Só o ajudante de teste passa padrões, lidos do catálogo.
/// PARÂMETROS DO MATERIAL (formato 1.4, <c>material_parametros</c>): a borda, o miolo e a ponta que a peça traz vão para
/// o <see cref="Vfx.Glow"/> (que guarda um material por combinação: nenhum material novo por golpe); na sombra, a borda
/// vai para o <c>edge_soft</c> do material próprio da peça. O que a peça não traz vale o padrão de sempre
/// (<see cref="DefaultEdge"/>, <see cref="DefaultCore"/>, <see cref="DefaultTip"/>; na sombra, a borda do Vfx.Dark).
/// QUEM DESENHA ESTA PEÇA: o ajudante de teste (Tools/Efeitos/AjudanteComposicao.cs) e, no jogo, só o
/// <see cref="ComposedSkillEffect"/>, atrás da chave MU_HABILIDADE_COMPOSTA, que nasce desligada (F2-E5). Ligar uma peça
/// num golpe para o jogador é mudança de jogo: decisão do Diretor.
/// </summary>
public partial class ComposedPieceView : MeshInstance3D
{
    private PieceDef _piece = null!;
    private PieceShot _shot = null!;
    private CompositionSpace _space;
    private double _clipDuration;
    private WeaponFit? _fit;
    private ShaderMaterial? _dark;

    /// <summary>
    /// A borda, o miolo e a ponta do brilho quando a peça não os traz: os padrões do <see cref="Vfx.Glow"/> (Vfx.cs), que
    /// são os do contrato do formato 1.4 (0,6; 0,6; 0). Mudou lá, mude aqui: o modo --formato-1.3 do ajudante confere que
    /// a peça sem parâmetros sai com o MESMO material guardado do Vfx.Glow().
    /// </summary>
    public const double DefaultEdge = 0.6, DefaultCore = 0.6, DefaultTip = 0;

    /// <summary>O brilho da peça: o de sempre se ela não traz parâmetro nenhum; senão o do Vfx com os dela (e o padrão no que falta).</summary>
    private static ShaderMaterial Glow(PieceDef piece, bool onTop) =>
        piece is { MaterialEdge: null, MaterialCore: null, MaterialTip: null }
            ? Vfx.Glow(onTop: onTop)
            : Vfx.Glow((float)(piece.MaterialEdge ?? DefaultEdge), (float)(piece.MaterialCore ?? DefaultCore), (float)(piece.MaterialTip ?? DefaultTip), onTop);

    public string PieceId => _piece.Id;

    /// <summary>A velocidade do golpe com que a peça foi armada (1 = o clipe a 1×).</summary>
    public double StrikeSpeed { get; private set; } = CompositionMath.DefaultStrikeSpeed;

    /// <summary>s do clipe em que a peça acaba (<see cref="EffectComposition.PieceEnd"/>).</summary>
    public double End => EffectComposition.PieceEnd(_piece, _shot.S, _clipDuration, StrikeSpeed);

    /// <summary>O material em uso (o do arquivo, ou o padrão que quem armou a peça disse).</summary>
    public PieceMaterial Material { get; private set; }

    /// <summary>A peça é a cópia da arma de uma mão?</summary>
    public bool IsWeaponCopy => _piece.IsWeapon;

    /// <summary>Com a cópia da arma: a ponta da lâmina no espaço da malha (para medir onde a ponta está); nulo no catálogo.</summary>
    public Vector3? TipLocal { get; private set; }

    /// <summary>A conta do último <see cref="Show"/> (em double, nos eixos da composição). O que o nó tem de fato lê-se do nó.</summary>
    public PieceState State { get; private set; }

    /// <summary>Com a sombra: a cor que o material desta peça tem agora; nulo nos outros materiais.</summary>
    public Color? MaterialColor => _dark is null ? null : _dark.GetShaderParameter("color").AsColor();

    /// <summary>
    /// A malha de uma entrada do catálogo, pelas fábricas do <see cref="Vfx"/>. Cada parâmetro vem de
    /// <paramref name="parameters"/> (o que o arquivo traz) ou, faltando, de <paramref name="defaults"/> (os padrões da
    /// entrada do catálogo da bancada, que só quem chama conhece). Parâmetro que falta nos dois, ou que não é um número
    /// finito maior que 0 (as fábricas medem comprimentos e graus), devolve nulo com o motivo.
    /// </summary>
    public static Mesh? CatalogMesh(string name, IReadOnlyDictionary<string, double> parameters, IReadOnlyDictionary<string, double>? defaults, out string? error)
    {
        error = null;
        if (!EffectComposition.PieceCatalog.TryGetValue(name, out var wanted))
        {
            error = $"peça do catálogo \"{name}\" desconhecida";
            return null;
        }
        var p = new float[wanted.Length];
        for (var i = 0; i < wanted.Length; i++)
        {
            if (!parameters.TryGetValue(wanted[i], out var value) && !(defaults is not null && defaults.TryGetValue(wanted[i], out value)))
            {
                error = $"falta o parâmetro \"{wanted[i]}\" da peça \"{name}\" (o arquivo não o traz e este adaptador não tem os padrões do catálogo da bancada)";
                return null;
            }
            if (!(value > 0) || !double.IsFinite(value))
            {
                error = $"o parâmetro \"{wanted[i]}\" da peça \"{name}\" tem de ser um número finito maior que 0";
                return null;
            }
            p[i] = (float)value;
        }
        return name switch
        {
            "esfera" => Vfx.Sphere(p[0]),
            "anel" => Vfx.Ring(p[0], p[1]),
            "faixa" => Vfx.Band(p[0], p[1], p[2]),
            "arco" => Vfx.Arc(p[0], p[1], p[2]),
            "meia_lua" => Vfx.Crescent(p[0], p[1], p[2]),
            "lanca" => Vfx.Lance(p[0], p[1]),
            "lamina" => Vfx.Blade(p[0], p[1]),
            "risco_chao" => Vfx.GroundStreak(p[0], p[1]),
            _ => null,
        };
    }

    /// <summary>
    /// Arma a peça no instante e na âncora do disparo (<see cref="EffectComposition.Piece"/>). Nada aparece até o
    /// <see cref="Show"/> de um instante dentro da vida. Devolve nulo, com o motivo em <paramref name="error"/> e sem
    /// criar nó, quando a peça não pode aparecer: disparo com erro, mão sem arma, arma que não é um MeshInstance3D com a
    /// malha direto nele, parâmetro ou material que faltam.
    /// <paramref name="clipDuration"/>: a duração do clipe a 1× (o relógio "fracao_clipe" e o fim dependem dela).
    /// <paramref name="space"/>: os eixos do herói no instante do disparo. <paramref name="rig"/>: o herói montado, só
    /// para a cópia da arma. <paramref name="defaultParameters"/> e <paramref name="defaultMaterial"/>: os padrões da
    /// entrada do catálogo, para o que o arquivo não traz. <paramref name="strikeSpeed"/>: a velocidade do golpe; tem de
    /// ser finita e maior que 0.
    /// </summary>
    public static ComposedPieceView? Fire(Node parent, PieceDef piece, PieceShot shot, double clipDuration, CompositionSpace space, CompositionRig? rig,
        out string? error, double strikeSpeed = CompositionMath.DefaultStrikeSpeed,
        IReadOnlyDictionary<string, double>? defaultParameters = null, PieceMaterial? defaultMaterial = null)
    {
        strikeSpeed = CompositionMath.CheckSpeed(strikeSpeed); // antes de criar o nó: velocidade que não serve não deixa nó solto
        error = shot.Error;
        if (error is not null) return null;

        Mesh? mesh;
        WeaponFit? fit = null;
        Vector3? tip = null;
        if (piece.IsWeapon)
        {
            var hand = piece.WeaponRight ? "direita" : "esquerda";
            if (rig is null) error = "a cópia da arma pede o herói montado";
            else if (!rig.HasWeapon(piece.WeaponRight)) error = $"não há arma na mão {hand}";
            mesh = error is null ? rig!.WeaponMesh(piece.WeaponRight) : null;
            if (error is null && mesh is null) error = $"a arma da mão {hand} não é um MeshInstance3D com a malha direto nele";
            if (error is null && (fit = rig!.WeaponFit(piece.WeaponRight, piece.Pivot)) is null) error = $"não deu para medir a arma da mão {hand} (ela está fora da cena)";
            if (error is null) tip = rig!.BladeAxis(piece.WeaponRight)!.Value.Tip;
        }
        else mesh = CatalogMesh(piece.Catalog!, piece.Parameters, defaultParameters, out error);
        if (error is not null || mesh is null) return null;

        if ((piece.Material ?? defaultMaterial) is not { } material)
        {
            error = $"falta o material da peça \"{piece.Catalog}\" (o arquivo não o traz e este adaptador não tem o material padrão do catálogo da bancada)";
            return null;
        }
        if (material == PieceMaterial.Own && !piece.IsWeapon)
        {
            error = "o material \"proprio\" só existe com a arma";
            return null;
        }

        var view = new ComposedPieceView
        {
            Name = Vfx.Prefix + "ComposedPiece_" + piece.Id, TopLevel = true, Visible = false, Mesh = mesh,
            _piece = piece, _shot = shot, _space = space, _clipDuration = clipDuration, _fit = fit,
            StrikeSpeed = strikeSpeed, Material = material, TipLocal = tip,
        };
        switch (material)
        {
            case PieceMaterial.Glow: view.MaterialOverride = Glow(piece, onTop: false); break;
            case PieceMaterial.GlowOnTop: view.MaterialOverride = Glow(piece, onTop: true); break;
            case PieceMaterial.Dark:
                // o mesmo shader do Vfx.Dark, num material só desta peça: a cor dele é do material, e aqui ela muda no tempo.
                // A borda: a da peça (material_parametros.borda), ou a de sempre do Vfx.Dark. Miolo e ponta não existem na sombra.
                var standard = Vfx.Dark(Colors.Black);
                view._dark = new ShaderMaterial { Shader = standard.Shader };
                view._dark.SetShaderParameter("edge_soft", piece.MaterialEdge is { } soft ? Variant.From((float)soft) : standard.GetShaderParameter("edge_soft"));
                view.MaterialOverride = view._dark;
                break;
        }
        // a arma com o material dela faz sombra como a da mão; as peças de luz e de sombra pintada, não
        if (material != PieceMaterial.Own) view.CastShadow = ShadowCastingSetting.Off;
        parent.AddChild(view);
        return view;
    }

    /// <summary>
    /// Põe a peça no instante t (s do clipe): lugar, giro, escala, cor, opacidade e revelar. Devolve falso quando a peça
    /// já acabou (o nó sai da cena). Antes do disparo a peça existe escondida.
    /// <paramref name="anchorNow"/> e <paramref name="spaceNow"/>: só com <c>seguir</c>, a âncora e os eixos do herói
    /// neste instante (<see cref="EffectComposition.PieceAnchor"/>); sem eles, ou sem <c>seguir</c>, valem os do disparo.
    /// </summary>
    public bool Show(double t, Vec3? anchorNow = null, CompositionSpace? spaceNow = null)
    {
        if (t > End)
        {
            Visible = false;
            QueueFree();
            return false;
        }
        var anchor = _piece.Follow && anchorNow is { } a ? a : _shot.P;
        var space = _piece.Follow && spaceNow is { } s ? s : _space;
        State = EffectComposition.PieceAt(_piece, _shot.S, t, _clipDuration, anchor, _fit, StrikeSpeed);
        Visible = State.Alive;
        var b = State.Basis;
        GlobalTransform = new Transform3D(new Basis(space.DirectionToWorld(b.X), space.DirectionToWorld(b.Y), space.DirectionToWorld(b.Z)), space.ToWorld(State.Origin));
        switch (Material)
        {
            case PieceMaterial.Own:
                Transparency = (float)Math.Clamp(1 - State.Opacity, 0, 1);
                break;
            case PieceMaterial.Dark:
                _dark!.SetShaderParameter("color", new Color((float)State.Tint.X, (float)State.Tint.Y, (float)State.Tint.Z, 1f));
                Vfx.Fade(this, (float)State.Opacity);
                Vfx.Reveal(this, (float)State.Reveal);
                break;
            default:
                Vfx.Tint(this, new Color((float)State.Tint.X, (float)State.Tint.Y, (float)State.Tint.Z, 1f));
                Vfx.Fade(this, (float)State.Opacity);
                Vfx.Reveal(this, (float)State.Reveal);
                break;
        }
        return true;
    }
}
