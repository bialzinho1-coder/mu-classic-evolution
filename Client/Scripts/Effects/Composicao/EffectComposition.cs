using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace MUClassicEvolution.Client.Effects.Composicao;

// Leitura de uma composição de efeitos da Bancada de Animação (formato "bancada-composicao" versão 1: os arquivos de
// Tools/Bancada/composicoes/<nome>.json e os exportados para o jogo em Client/Assets/Efeitos/Composicoes/<clipe>.json) e
// a passagem dela para o mundo do Godot. A composição diz onde ficam as âncoras, quando cada efeito liga e quanto dura;
// a aparência final só se aprova no jogo.
// Aqui se confere só o formato, a versão e os campos usados: a validação completa é da bancada (composicao.js validar).
// Espelho de composicao.js (campos), ancoras.js (âncoras) e rajada.js (disparo): mudou aqui ou lá, rode
// `node Tools/Bancada/cli.mjs comparar-godot` (as contas puras, de CompositionMath.cs, têm também um teste que não
// precisa do Godot: Tools/Efeitos/TesteComposicao).
//
// QUEM CHAMA O QUÊ (desde a #213):
//  - NO JOGO, só a LEITURA: o AttackTrailTable chama EffectComposition.Parse para cada arquivo exportado e tira dele os
//    RASTROS, que viram parâmetros do WeaponTrail no ataque normal (Game.Skills.cs StartAttackTrails). Nada mais do
//    arquivo chega à tela: as rajadas e o alvo que a composição traz são lidos por Parse e ficam sem uso no jogo.
//  - NO JOGO, ATRÁS DA CHAVE MU_HABILIDADE_COMPOSTA (F2-E5, DESLIGADA por padrão): o SkillEffectTable lê
//    Assets/Efeitos/Habilidades/<id>.json e o ComposedSkillEffect desenha clarões, rajadas e peças no lugar do efeito
//    feito à mão do golpe. Com a chave desligada nada disto roda.
//  - SÓ NO TESTE (Tools/Efeitos/AjudanteComposicao.cs): as contas que dependem da pose (Ribbon, Shot...), o desenho
//    (ComposedTrailMesh, ComposedBurstView) e a ponte com o esqueleto (CompositionSpace, CompositionRig). O que o
//    ajudante grava no medido.json como fitas e partículas é lido do que foi DESENHADO (os vértices do ComposedTrailMesh
//    e as instâncias do ComposedBurstView), em float32 no mundo do Godot: contra a conta em double da bancada, a
//    diferença esperada é da ordem de 1e-7 m.
// Só a parte de cima deste arquivo (até a marca da ponte) é conta em double.
//
// VERSÃO MENOR 2 (F2-E1 e F2-E2): este leitor já lê, quando o arquivo os traz, os campos saturar e miolo do rastro,
// habilidade na raiz e o bloco "clarao" (só a luz). NADA DISSO CHEGA AO JOGO: o AttackTrailTable não usa saturar,
// miolo nem o clarão; quem os lê de volta é só o ajudante de teste.
//
// VERSÃO MENOR 3 (F2-E3): este leitor lê também o bloco "peca" (uma malha do catálogo do Vfx ou a cópia da arma de uma
// mão, que orbita, gira, muda de escala e apaga por curvas) e a âncora "heroi" (o chão sob o herói, com os eixos dele).
// UMA PEÇA MAL ESCRITA NUNCA É ERRO DE LEITURA: vira uma entrada em Warnings e fica de fora, porque o que o jogo não
// desenha não pode derrubar o rastro que ele desenha. (A rajada e o clarão mal escritos continuam sendo erro.)
// O jogo não desenha peça nenhuma: o AttackTrailTable só a anota em LeftOut.
//
// VERSÃO MENOR 4 (F2-E5): campo novo e opcional na peça, irmão de "material": material_parametros { borda, miolo, ponta },
// cada um de 0 a 1 (os parâmetros edge_soft, core_white e tip_boost do brilho; na sombra só a borda). Ausente = os
// padrões de sempre. E WithTarget: a cópia da composição com o alvo real do golpe.
// A VERSÃO MENOR QUE ESTE LEITOR CONHECE É A 4 (EffectComposition.MinorVersion): o aviso "versao_menor N é mais nova que
// a deste leitor" só sai para arquivo acima de 4. Conhecer não é desenhar no jogo: do arquivo, o ataque normal só usa os
// rastros, e a habilidade composta fica atrás da chave desligada.
//
// TEMPO (F2-E0): janela do rastro, acerto e "em" da rajada são fração do clipe; atraso_s é s do clipe a 1×;
// persistência do rastro e vida das partículas são s de TEMPO REAL. As contas daqui que usam persistência ou vida recebem
// a velocidade do golpe (strikeSpeed, padrão 1; ver o cabeçalho de CompositionMath.cs).

/// <summary>A composição não pôde ser lida (formato, versão ou um campo usado).</summary>
public sealed class CompositionException(string message) : Exception(message);

public enum AnchorKind { Bone, Hand, Weapon, Target, World, Hero, Unknown }

/// <summary>
/// Uma âncora: ponto preso a um osso, à mão, à arma (fração da lâmina: 0 = base, 1 = ponta), ao alvo, ao mundo ou ao
/// herói (F2-E3: a origem dos eixos da composição, o chão sob a raiz dele, mais o deslocamento nos eixos dele).
/// <see cref="Problem"/> preenchido = valor que este leitor não conhece: a âncora é conservada mas não resolve.
/// </summary>
public sealed record AnchorDef(string Id, AnchorKind Kind)
{
    public string Bone { get; init; } = "";
    public bool Right { get; init; } = true;
    public double Fraction { get; init; }
    public string TargetPoint { get; init; } = "";
    public Vec3? Offset { get; init; }
    public Vec3 Position { get; init; }
    public string? Problem { get; init; }
}

/// <summary>O alvo de treino (boneco): cilindro em pé a <c>Distance</c> m à frente do herói e <c>Lateral</c> m à direita.</summary>
public sealed record TargetDef(bool On, double Distance, double Lateral, double Height, double Radius)
{
    public TargetBody Body => new(Distance, Lateral, Radius, Height);
}

/// <summary>
/// Rastro: fita entre duas âncoras durante a janela (frações do clipe), cada pedaço sumindo em <c>Keep</c> s de tempo
/// real (não escala com a velocidade do golpe).
/// </summary>
public sealed record TrailDef(string Id, string From, string To, double Start, double End, double Keep,
    double R, double G, double B, double Opacity, double Power)
{
    /// <summary>O miolo branco do rastro quando o arquivo não traz <c>miolo</c>: o do ataque de hoje (WeaponTrail, core_white 0,3).</summary>
    public const double DefaultCore = 0.3;

    /// <summary>
    /// <c>saturar</c> (F2-E1): a cor passa pelo WeaponTrail.Vivid, como nos golpes de habilidade com estilo. Sem o campo:
    /// falso (o ataque de hoje). O jogo não lê isto: o AttackTrailTable desenha sem saturar.
    /// </summary>
    public bool Saturate { get; init; }

    /// <summary><c>miolo</c> (F2-E1): o core_white do shader do brilho. Sem o campo: <see cref="DefaultCore"/>. O jogo não lê isto.</summary>
    public double Core { get; init; } = DefaultCore;
}

public enum BurstDirection { TargetNormal, AgainstBlade, Up, Vector }

/// <summary>
/// Rajada: disparo único de partículas. Quando: fração do clipe (<c>AtFraction</c>) ou um evento mais atraso em s do
/// clipe a 1× (<c>DelaySeconds</c>: anda com o clipe). Onde: uma âncora, ou o contato da lâmina do lado com o alvo (de
/// <c>CutFrom</c> da lâmina até a ponta). <c>Life</c>: s de tempo real (não escala com a velocidade do golpe).
/// </summary>
public sealed record BurstDef(string Id)
{
    public double? AtFraction { get; init; }
    public string EventId { get; init; } = "";
    public double DelaySeconds { get; init; }
    public string? AnchorId { get; init; }
    public bool? ContactRight { get; init; }
    public double CutFrom { get; init; }
    public int Count { get; init; }
    public double Life { get; init; }
    public BurstDirection Direction { get; init; }
    public Vec3 DirectionVector { get; init; }
    public double Opening { get; init; }
    public double SpeedMin { get; init; }
    public double SpeedMax { get; init; }
    public double Gravity { get; init; }
    public double SizeMin { get; init; }
    public double SizeMax { get; init; }
    public double SizeEnd { get; init; }
    public Vec3 ColorStart { get; init; }
    public Vec3 ColorEnd { get; init; }
    public double OpacityStart { get; init; }
    public double OpacityEnd { get; init; }
    public uint Seed { get; init; }

    /// <summary>O instante do disparo em s do clipe (rajada.js <c>instante</c>); nulo se o evento não existe.</summary>
    public double? ShotTime(EffectComposition c, double duration) => c.ShotTime(AtFraction, EventId, DelaySeconds, duration);

    public ParticleBirth[] Births(Vec3 dir) => CompositionMath.Births(Seed, Count, Opening, SpeedMin, SpeedMax, SizeMin, SizeMax, dir);
}

/// <summary>Um evento do clipe; <c>At</c> em fração do clipe (o acerto do golpe).</summary>
public sealed record EventDef(string Id, string Kind, double? At);

/// <summary>Onde e quando uma rajada dispara: instante, ponto, normal para fora do alvo e direção de base; ou o erro.</summary>
public sealed record BurstShot(double S, Vec3 P, Vec3 N, Vec3 Dir, string? Error = null);

/// <summary>
/// Clarão (F2-E2): SÓ A LUZ de um disparo, num ponto fixo do mundo (a âncora no instante do disparo; não segue o herói).
/// Quando: como a rajada (fração do clipe, ou um evento mais atraso em s do clipe a 1×). <c>Range</c>: alcance da luz em m
/// do jogo. <c>Energy</c>: a CURVA da energia, chaves em s de TEMPO REAL desde o disparo (não escala com a velocidade do
/// golpe); a última chave é o fim do clarão. A esfera do halo e o brilho de tela não são deste bloco.
/// </summary>
public sealed record FlashDef(string Id)
{
    public double? AtFraction { get; init; }
    public string EventId { get; init; } = "";
    public double DelaySeconds { get; init; }
    public string AnchorId { get; init; } = "";
    public Vec3 Color { get; init; }
    public double Range { get; init; }
    public IReadOnlyList<CurveKey> Energy { get; init; } = [];

    /// <summary>O instante do disparo em s do clipe (a regra da rajada); nulo se o evento não existe.</summary>
    public double? ShotTime(EffectComposition c, double duration) => c.ShotTime(AtFraction, EventId, DelaySeconds, duration);
}

/// <summary>Onde e quando um clarão dispara: instante (s do clipe) e ponto (eixos da composição); ou o erro.</summary>
public sealed record FlashShot(double S, Vec3 P, string? Error = null);

/// <summary>Uma CURVA de um campo da peça: as chaves e se ela recomeça depois da última (<c>repetir</c>).</summary>
public sealed record CurveDef(IReadOnlyList<CurveKey> Keys, bool Repeat = false)
{
    /// <summary>A curva que vale sempre o mesmo número (o campo que o arquivo não traz).</summary>
    public static CurveDef Constant(double value) => new([new CurveKey(0, value)]);

    public double At(double u) => CompositionMath.Curve(Keys, u, Repeat);
}

/// <summary>Um GRADIENTE de cor: as mesmas chaves para os três canais (r, g, b de 0 a 1), com as mesmas formas e o mesmo laço.</summary>
public sealed record GradientDef(IReadOnlyList<CurveKey> Red, IReadOnlyList<CurveKey> Green, IReadOnlyList<CurveKey> Blue, bool Repeat = false)
{
    /// <summary>Branco o tempo todo (a peça sem o campo <c>cor</c>).</summary>
    public static GradientDef White { get; } = new([new CurveKey(0, 1)], [new CurveKey(0, 1)], [new CurveKey(0, 1)]);

    public Vec3 At(double u) => CompositionMath.Gradient(Red, Green, Blue, u, Repeat);
}

/// <summary>O material de uma peça: brilho (Vfx.Glow), brilho por cima de tudo, sombra (Vfx.Dark) ou o próprio da arma.</summary>
public enum PieceMaterial { Glow, GlowOnTop, Dark, Own }

/// <summary>
/// Peça (F2-E3): uma malha do catálogo (as que o Vfx já fabrica) ou a cópia da arma de uma mão, que nasce no disparo,
/// orbita a âncora (raio, altura, ângulo), tem uma orientação de base (graus, ordem YXZ), gira sobre um eixo dela, muda
/// de escala e apaga, tudo por curvas num relógio só (<see cref="Clock"/>): s de tempo real ou fração do clipe, sempre
/// desde o disparo. A orientação usa os eixos do herói, nunca o giro do osso; a âncora só dá o ponto.
/// <see cref="Catalog"/> nulo = a fonte é a arma da mão <see cref="WeaponRight"/>. <see cref="Material"/> nulo = o
/// material padrão da entrada do catálogo, que este leitor não conhece (quem desenha tem de dizer).
/// </summary>
public sealed record PieceDef(string Id)
{
    public string? Catalog { get; init; }
    public bool WeaponRight { get; init; } = true;
    /// <summary>Os parâmetros da malha do catálogo que o arquivo traz (os que faltam valem o padrão da entrada do catálogo).</summary>
    public IReadOnlyDictionary<string, double> Parameters { get; init; } = new Dictionary<string, double>();
    /// <summary>Com a arma: o ponto da lâmina em torno do qual a cópia gira (0 = base, 1 = ponta).</summary>
    public double Pivot { get; init; }
    public double? AtFraction { get; init; }
    public string EventId { get; init; } = "";
    public double DelaySeconds { get; init; }
    /// <summary>Quanto a peça dura, no relógio dela (s de tempo real, ou fração do clipe).</summary>
    public double Duration { get; init; }
    public PieceClock Clock { get; init; }
    public string AnchorId { get; init; } = "";
    /// <summary>Verdadeiro: o centro e os eixos acompanham o herói; falso: ficam presos no instante do disparo.</summary>
    public bool Follow { get; init; }
    public CurveDef Radius { get; init; } = CurveDef.Constant(0);
    public CurveDef Height { get; init; } = CurveDef.Constant(0);
    public CurveDef Angle { get; init; } = CurveDef.Constant(0);
    /// <summary>A orientação de base em graus: (rx, ry, rz), aplicada na ordem YXZ.</summary>
    public Vec3 BaseDegrees { get; init; }
    /// <summary>O eixo da peça em torno do qual ela gira, depois da base: 0 = X, 1 = Y, 2 = Z.</summary>
    public int SpinAxis { get; init; } = 1;
    public CurveDef Spin { get; init; } = CurveDef.Constant(0);
    public CurveDef Scale { get; init; } = CurveDef.Constant(1);
    public CurveDef Opacity { get; init; } = CurveDef.Constant(1);
    public PieceMaterial? Material { get; init; }
    /// <summary>
    /// <c>material_parametros</c> (formato 1.4): a borda (<c>edge_soft</c>), o miolo (<c>core_white</c>) e a ponta
    /// (<c>tip_boost</c>) do material, cada um de 0 a 1. Nulo = o arquivo não traz: vale o padrão de sempre do material.
    /// Na sombra só a borda existe; com o material "proprio" nenhum (o leitor já os zera nesses casos, com aviso).
    /// </summary>
    public double? MaterialEdge { get; init; }
    public double? MaterialCore { get; init; }
    public double? MaterialTip { get; init; }
    public GradientDef Color { get; init; } = GradientDef.White;
    public CurveDef Power { get; init; } = CurveDef.Constant(1);
    public CurveDef Reveal { get; init; } = CurveDef.Constant(2);

    public bool IsWeapon => Catalog is null;

    /// <summary>O instante do disparo em s do clipe (a regra da rajada e do clarão); nulo se o evento não existe.</summary>
    public double? ShotTime(EffectComposition c, double duration) => c.ShotTime(AtFraction, EventId, DelaySeconds, duration);
}

/// <summary>Onde e quando uma peça dispara: instante (s do clipe) e a âncora nesse instante (eixos da composição); ou o erro.</summary>
public sealed record PieceShot(double S, Vec3 P, string? Error = null);

/// <summary>
/// A peça num instante: o tempo dela (<c>U</c>), se está viva, a transformação nos eixos da composição (origem = M·0 e
/// as três colunas da parte linear, com a escala), a opacidade, o revelar e a cor do gradiente × a força.
/// </summary>
public readonly record struct PieceState(double U, bool Alive, Vec3 Origin, Mat3 Basis, double Opacity, double Reveal, Vec3 Tint);

/// <summary>
/// O herói num instante do clipe, já nos eixos da composição: cada âncora (nulo = não resolve) e a lâmina de cada mão
/// (do cabo, fração 0, à ponta).
/// </summary>
public sealed record PoseSample(double S, IReadOnlyDictionary<string, Vec3?> Anchors, (Vec3 Grip, Vec3 Tip)? Right, (Vec3 Grip, Vec3 Tip)? Left)
{
    /// <summary>A lâmina do lado, de <paramref name="from"/> (fração a partir do cabo) até a ponta (rajada.js <c>lamina</c>).</summary>
    public (Vec3 Base, Vec3 Tip)? Blade(bool right, double from = 0) =>
        (right ? Right : Left) is { } b ? (b.Grip.Lerp(b.Tip, from), b.Tip) : null;
}

public sealed class EffectComposition
{
    public const string Format = "bancada-composicao";
    public const int Version = 1;
    /// <summary>
    /// A versão menor mais alta que este leitor conhece (1.4: saturar, miolo, habilidade, clarão, peça, âncora "heroi"
    /// e material_parametros na peça). Arquivo acima disto é lido com o aviso de versão mais nova, e o que o leitor não
    /// conhece fica de fora.
    /// </summary>
    public const int MinorVersion = 4;
    /// <summary>Teto de partículas por rajada (composicao.js <c>MAX.particulas</c>).</summary>
    public const int MaxParticles = 512;
    /// <summary>
    /// A maior persistência de rastro que o FORMATO aceita, em s de tempo real. Não é um teto do jogo: é a faixa da
    /// validação da bancada, "segundos, mais de 0 e até 2" (Tools/Bancada/pagina/composicao.js, <c>validar</c>, o campo
    /// <c>persistencia</c> das trilhas de rastro; a mesma regra em Tools/Bancada/composicoes.py). Mudou lá, mude aqui.
    /// </summary>
    public const double MaxTrailKeep = 2;

    /// <summary>A persistência está na faixa do formato (mais de 0 e até <see cref="MaxTrailKeep"/> s)?</summary>
    public static bool IsTrailKeep(double keep) => keep > 0 && keep <= MaxTrailKeep;

    public string Name { get; private init; } = "";
    public int Revision { get; private init; } = 1;
    public string Clip { get; private init; } = "";
    public string GameName { get; private init; } = "";
    public int? RightWeapon { get; private init; }
    public int? LeftWeapon { get; private init; }
    public TargetDef? Target { get; private init; }
    public IReadOnlyList<AnchorDef> Anchors { get; private init; } = [];
    /// <summary>Só as trilhas ligadas e conhecidas (as outras são da bancada: conservadas lá, não desenhadas aqui).</summary>
    public IReadOnlyList<TrailDef> Trails { get; private init; } = [];
    /// <summary>
    /// As rajadas ligadas e conhecidas. NO ATAQUE NORMAL NINGUÉM AS DISPARA: as que os arquivos exportados trazem são
    /// proposta que o Diretor ainda não viu no jogo (o <see cref="AttackTrailTable"/> as deixa de fora de propósito e diz
    /// quantas eram em <c>LeftOut</c>). Ligá-las é mudança de jogo: pede decisão dele, não só um leitor novo. Na
    /// habilidade composta (F2-E5) quem as dispara é o <see cref="ComposedSkillEffect"/>, só com a chave ligada.
    /// </summary>
    public IReadOnlyList<BurstDef> Bursts { get; private init; } = [];
    /// <summary>
    /// Os clarões ligados e conhecidos (F2-E2). NO JOGO NINGUÉM OS ACENDE fora da habilidade composta atrás da chave
    /// desligada (F2-E5), como as rajadas: é ferramenta da bancada; se o
    /// ataque normal ou uma habilidade ganha clarão é decisão do Diretor.
    /// </summary>
    public IReadOnlyList<FlashDef> Flashes { get; private init; } = [];
    /// <summary>
    /// As peças ligadas e bem escritas (F2-E3). NO JOGO NINGUÉM AS DESENHA fora da habilidade composta atrás da chave
    /// desligada (F2-E5): é ferramenta da bancada; a peça mal escrita ou de forma reservada não entra aqui, só em
    /// <see cref="Warnings"/> e em <see cref="RefusedPieces"/>.
    /// </summary>
    public IReadOnlyList<PieceDef> Pieces { get; private init; } = [];
    /// <summary>As peças ligadas que este leitor deixou de fora (mal escritas ou de forma reservada), com o motivo de cada uma.</summary>
    public IReadOnlyList<(string Id, string Reason)> RefusedPieces { get; private init; } = [];
    /// <summary>
    /// As rajadas e os clarões ligados que este leitor deixou de fora por usarem forma reservada (lida e ainda não
    /// desenhada), com o motivo de cada um. Quem desenha a composição INTEIRA no lugar de outro efeito (a habilidade
    /// composta) tem de saber que ficou faltando parte; o bloco de nome desconhecido não entra aqui (só em <see cref="Warnings"/>).
    /// </summary>
    public IReadOnlyList<(string Id, string Reason)> RefusedBlocks { get; private init; } = [];
    /// <summary>
    /// <c>habilidade</c> (F2-E1): o número da habilidade de que esta composição é o golpe; nulo = golpe sem habilidade (ou
    /// arquivo anterior ao campo). O ataque normal não lê isto; o <see cref="SkillEffectTable"/> confere que é o número
    /// do nome do arquivo.
    /// </summary>
    public int? Skill { get; private init; }
    public IReadOnlyList<EventDef> Events { get; private init; } = [];
    /// <summary>O que foi pulado ou lido com ressalva (bloco desconhecido, versão menor mais nova...).</summary>
    public IReadOnlyList<string> Warnings { get; private init; } = [];

    /// <summary>O acerto do golpe, em fração do clipe (o evento de tipo "acerto"); nulo se a composição não tem.</summary>
    public double? Impact => Events.FirstOrDefault(e => e.Kind == "acerto")?.At;

    public AnchorDef? Anchor(string id) => Anchors.FirstOrDefault(a => a.Id == id);

    /// <summary>
    /// A mesma composição com o alvo em outro lugar (F2-E5: o alvo REAL do golpe no jogo): <paramref name="distance"/> m
    /// à frente do herói e <paramref name="lateral"/> m à direita, nos eixos dele. A altura, o raio e o ligado continuam
    /// os da composição. Não é conta nova: as âncoras de alvo seguem saindo de <see cref="CompositionMath.TargetPoint"/>,
    /// com este corpo. Sem alvo na composição devolve ela mesma (não há o que trocar). Número que não é finito: erro
    /// (<see cref="ArgumentOutOfRangeException"/>), para nenhuma peça nascer num lugar que não existe.
    /// Tudo o mais é a mesma lista (as definições não mudam depois de lidas). CAMPO NOVO NA CLASSE: copie-o aqui.
    /// </summary>
    public EffectComposition WithTarget(double distance, double lateral)
    {
        if (!double.IsFinite(distance)) throw new ArgumentOutOfRangeException(nameof(distance), distance, "a distância do alvo tem de ser um número finito");
        if (!double.IsFinite(lateral)) throw new ArgumentOutOfRangeException(nameof(lateral), lateral, "a lateral do alvo tem de ser um número finito");
        if (Target is null) return this;
        return new EffectComposition
        {
            Name = Name, Revision = Revision, Clip = Clip, GameName = GameName, RightWeapon = RightWeapon, LeftWeapon = LeftWeapon,
            Target = Target with { Distance = distance, Lateral = lateral },
            Anchors = Anchors, Trails = Trails, Bursts = Bursts, Flashes = Flashes, Pieces = Pieces, RefusedPieces = RefusedPieces,
            RefusedBlocks = RefusedBlocks, Skill = Skill, Events = Events, Warnings = Warnings,
        };
    }

    /// <summary>
    /// O disparo de uma rajada ou de um clarão, em s do clipe: "em" (fração do clipe) ou o evento mais o atraso; nulo se o
    /// evento não existe. A conta é a do <see cref="CompositionMath.ShotTime(double, double)"/>.
    /// </summary>
    internal double? ShotTime(double? atFraction, string eventId, double delaySeconds, double duration)
    {
        if (atFraction is { } at) return CompositionMath.ShotTime(at, duration);
        return Events.FirstOrDefault(e => e.Id == eventId)?.At is { } ev ? CompositionMath.ShotTime(ev, duration, delaySeconds) : null;
    }

    /// <summary>O corpo do alvo, só se ele existe e está ligado (rajada.js <c>alvoLigado</c>).</summary>
    public TargetBody? LiveTarget => Target is { On: true } t ? t.Body : null;

    // ---- leitura -------------------------------------------------------------------------------------------------------

    /// <summary>Lê o texto JSON de uma composição. Erro de formato, de versão ou de campo usado: <see cref="CompositionException"/>.</summary>
    public static EffectComposition Parse(string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException e) { throw new CompositionException("JSON inválido: " + e.Message); }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new CompositionException("a composição tem de ser um objeto");
            if (Text(root, "formato") != Format) throw new CompositionException($"formato tem de ser \"{Format}\"");
            if (!root.TryGetProperty("versao", out var version) || version.ValueKind != JsonValueKind.Number || version.GetDouble() != Version)
                throw new CompositionException($"versão principal não suportada: este leitor lê a versao {Version}");
            var warnings = new List<string>();
            if (root.TryGetProperty("versao_menor", out var minor) && minor.ValueKind == JsonValueKind.Number && minor.GetDouble() > MinorVersion)
                warnings.Add($"versao_menor {minor.GetDouble()} é mais nova que a deste leitor ({MinorVersion}): o que ele não conhece fica de fora");

            var clip = Text(root, "clipe");
            if (clip.Length == 0) throw new CompositionException("falta o clipe");
            var weapons = root.TryGetProperty("armas", out var w) && w.ValueKind == JsonValueKind.Object ? w : default;

            var events = new List<EventDef>();
            foreach (var e in Items(root, "eventos"))
                events.Add(new EventDef(Text(e, "id"), Text(e, "tipo"), e.TryGetProperty("em", out var em) && em.ValueKind == JsonValueKind.Object ? Value(e, "em", "evento " + Text(e, "id")) : null));

            var anchors = Items(root, "ancoras").Select(ReadAnchor).ToList();
            var trails = new List<TrailDef>();
            var bursts = new List<BurstDef>();
            var flashes = new List<FlashDef>();
            var pieces = new List<PieceDef>();
            var refused = new List<(string Id, string Reason)>();
            List<(string Id, string Reason)>? refusedBlocks = null; // só existe se alguma rajada ou clarão ficar de fora
            foreach (var t in Items(root, "trilhas"))
            {
                var id = Text(t, "id");
                if (!(t.TryGetProperty("ligado", out var on) && on.ValueKind == JsonValueKind.True)) continue;
                switch (Text(t, "bloco"))
                {
                    case "rastro": trails.Add(ReadTrail(t, id)); break;
                    case "rajada":
                        if (ReadBurst(t, id, out var problem) is { } burst) bursts.Add(burst);
                        else
                        {
                            (refusedBlocks ??= []).Add((id, problem ?? "forma reservada"));
                            warnings.Add($"rajada {id}: {problem} (conservada pela bancada, não desenhada)");
                        }
                        break;
                    case "clarao":
                        if (ReadFlash(t, id, out var reserved) is { } flash) flashes.Add(flash);
                        else
                        {
                            (refusedBlocks ??= []).Add((id, reserved ?? "forma reservada"));
                            warnings.Add($"clarão {id}: {reserved} (conservado pela bancada, não desenhado)");
                        }
                        break;
                    case "peca":
                        if (ReadPiece(t, id, out var wrong, out var note) is { } piece)
                        {
                            pieces.Add(piece);
                            if (note is not null) warnings.Add($"peça {id}: {note}"); // a peça é desenhada; só o que o aviso diz ficou de fora
                        }
                        else
                        {
                            refused.Add((id, wrong ?? "mal escrita"));
                            warnings.Add($"peça {id}: {wrong} (não desenhada)");
                        }
                        break;
                    default: warnings.Add($"trilha {id}: bloco \"{Text(t, "bloco")}\" desconhecido, não desenhado"); break;
                }
            }

            return new EffectComposition
            {
                Name = Text(root, "nome"), Clip = clip,
                GameName = Text(root, "nome_no_jogo") is { Length: > 0 } game ? game : clip,
                Revision = root.TryGetProperty("revisao", out var rev) && rev.ValueKind == JsonValueKind.Number ? (int)Math.Round(rev.GetDouble()) : 1,
                RightWeapon = Id(weapons, "direita"), LeftWeapon = Id(weapons, "esquerda"),
                Target = ReadTarget(root), Anchors = anchors, Trails = trails, Bursts = bursts, Flashes = flashes, Pieces = pieces, RefusedPieces = refused, RefusedBlocks = refusedBlocks is null ? [] : refusedBlocks,
                Events = events, Warnings = warnings,
                Skill = ReadSkill(root),
            };
        }
    }

    private static TargetDef? ReadTarget(JsonElement root)
    {
        if (!root.TryGetProperty("alvo", out var a) || a.ValueKind != JsonValueKind.Object || Text(a, "tipo") != "boneco") return null;
        return new TargetDef(a.TryGetProperty("ligado", out var on) && on.ValueKind == JsonValueKind.True,
            Value(a, "distancia", "alvo"), Value(a, "lateral", "alvo"), Value(a, "altura", "alvo"), Value(a, "raio", "alvo"));
    }

    private static AnchorDef ReadAnchor(JsonElement a)
    {
        var id = Text(a, "id");
        var where = "âncora " + id;
        // a âncora "heroi" (F2-E3) só serve à peça: como a peça, mal escrita não é erro de leitura, só não resolve
        if (Text(a, "tipo") == "heroi")
        {
            var given = a.TryGetProperty("deslocamento", out var h);
            var shift = given && h.ValueKind == JsonValueKind.Array && h.GetArrayLength() == 3
                && h.EnumerateArray().All(x => x.ValueKind == JsonValueKind.Number && double.IsFinite(x.GetDouble())) // 1e400 é lido como infinito
                ? new Vec3(h[0].GetDouble(), h[1].GetDouble(), h[2].GetDouble()) : (Vec3?)null;
            return new AnchorDef(id, AnchorKind.Hero) { Offset = shift, Problem = given && shift is null ? "deslocamento: esperava três números finitos" : null };
        }
        var offset = a.TryGetProperty("deslocamento", out var d) ? Triple(d, where + ": deslocamento") : (Vec3?)null;
        switch (Text(a, "tipo"))
        {
            case "osso":
                return new AnchorDef(id, AnchorKind.Bone) { Bone = Text(a, "osso"), Offset = offset };
            case "mao":
                return new AnchorDef(id, AnchorKind.Hand) { Right = Text(a, "mao") == "direita", Offset = offset, Problem = Side(Text(a, "mao"), "mão") };
            case "arma":
                var point = Text(a, "ponto");
                return new AnchorDef(id, AnchorKind.Weapon)
                {
                    Right = Text(a, "arma") == "direita", Offset = offset,
                    Fraction = point == "base" ? 0 : point == "ponta" ? 1 : point == "lamina" ? Value(a, "fracao", where) : 0,
                    Problem = Side(Text(a, "arma"), "arma") ?? (point is "base" or "ponta" or "lamina" ? null : $"ponto da arma \"{point}\" desconhecido"),
                };
            case "alvo":
                var at = Text(a, "ponto");
                return new AnchorDef(id, AnchorKind.Target)
                {
                    TargetPoint = at, Offset = offset,
                    Problem = CompositionMath.TargetHeight(at) is null ? $"ponto do alvo \"{at}\" desconhecido" : null,
                };
            case "mundo":
                return new AnchorDef(id, AnchorKind.World) { Position = a.TryGetProperty("posicao", out var p) ? Triple(p, where + ": posicao") : throw new CompositionException(where + ": falta a posicao") };
            default:
                return new AnchorDef(id, AnchorKind.Unknown) { Problem = $"tipo de âncora desconhecido: {Text(a, "tipo")}" };
        }
    }

    private static string? Side(string side, string what) => side is "direita" or "esquerda" ? null : $"{what} \"{side}\" desconhecida";

    private static TrailDef ReadTrail(JsonElement t, string id)
    {
        var where = "rastro " + id;
        var color = Rgb(t, "cor", where);
        return new TrailDef(id, Text(t, "de"), Text(t, "ate"), Value(t, "inicio", where), Value(t, "fim", where), Value(t, "persistencia", where),
            color.X, color.Y, color.Z, Value(t, "opacidade", where), Value(t, "forca", where))
        {
            // os dois campos da versão menor 2: lidos só se o arquivo os traz; sem eles, o rastro de sempre
            Saturate = t.TryGetProperty("saturar", out _) && Flag(t, "saturar", where),
            Core = t.TryGetProperty("miolo", out _) ? Value(t, "miolo", where) : TrailDef.DefaultCore,
        };
    }

    /// <summary>
    /// <c>habilidade</c> na raiz: inteiro de 1 a 999999 (a faixa do formato, do contrato da F2-E1), ou ausente. Presente
    /// com outro tipo ou fora da faixa é campo conhecido com valor errado: a composição não é lida.
    /// </summary>
    private static int? ReadSkill(JsonElement root)
    {
        if (!root.TryGetProperty("habilidade", out var s) || s.ValueKind == JsonValueKind.Null) return null;
        if (s.ValueKind == JsonValueKind.Number && s.GetDouble() is var n && n == Math.Floor(n) && n >= 1 && n <= 999999) return (int)n;
        throw new CompositionException("habilidade: esperava um número inteiro de 1 a 999999");
    }

    /// <summary>
    /// O clarão, ou nulo com o motivo se usa uma forma que este leitor não desenha: "quando" ou "onde" de outra forma
    /// (<c>contato</c> fica reservado), <c>seguir: true</c> e <c>tempo</c> diferente de "real_s" (formas reservadas:
    /// lidas e ainda não desenhadas), forma de trecho desconhecida e número que não é finito (1e400 é lido como
    /// infinito). Nesses casos sai aviso, sem erro. Falta ou tipo errado num campo lido: erro.
    /// </summary>
    private static FlashDef? ReadFlash(JsonElement t, string id, out string? problem)
    {
        var where = "clarão " + id;
        problem = null;
        var when = t.TryGetProperty("quando", out var q) && q.ValueKind == JsonValueKind.Object ? q : throw new CompositionException(where + ": falta o quando");
        var place = t.TryGetProperty("onde", out var o) && o.ValueKind == JsonValueKind.Object ? o : throw new CompositionException(where + ": falta o onde");
        bool hasAt = when.TryGetProperty("em", out _), hasEvent = when.TryGetProperty("evento", out _);
        var anchor = Text(place, "ancora");
        if (!hasAt && !hasEvent) problem = "forma do \"quando\" desconhecida";
        else if (anchor.Length == 0) problem = place.TryGetProperty("contato", out _) ? "\"onde\" por contato é reservado" : "forma do \"onde\" desconhecida";
        else if (place.TryGetProperty("seguir", out _) && Flag(place, "seguir", where)) problem = "seguir: true é forma reservada: lida e ainda não desenhada";

        if (!t.TryGetProperty("energia", out var energy) || energy.ValueKind != JsonValueKind.Object
            || !energy.TryGetProperty("valor", out var curve) || curve.ValueKind != JsonValueKind.Object)
            throw new CompositionException(where + ": falta a curva energia.valor");
        if (curve.TryGetProperty("tempo", out var time) && !(time.ValueKind == JsonValueKind.String && time.GetString() == "real_s"))
            problem ??= $"tempo \"{(time.ValueKind == JsonValueKind.String ? time.GetString() : time.GetRawText())}\" da curva é forma reservada: lida e ainda não desenhada (este leitor só conta \"real_s\")";
        var keys = ReadKeys(curve, where + ": energia", ref problem);
        if (problem is not null) return null;

        var color = Rgb(t, "cor", where);
        var flash = new FlashDef(id)
        {
            AtFraction = hasAt ? Value(when, "em", where) : null,
            EventId = hasAt ? "" : Text(when, "evento"),
            DelaySeconds = hasAt ? 0 : Value(when, "atraso_s", where),
            AnchorId = anchor, Color = color, Range = Value(t, "alcance", where), Energy = keys,
        };
        // número que não é finito (1e400 é lido como infinito): o fim do clarão ficaria infinito e a luz nunca sairia
        if (double.IsFinite(flash.AtFraction ?? 0) && double.IsFinite(flash.DelaySeconds) && double.IsFinite(flash.Range) && keys.All(k => double.IsFinite(k.T) && double.IsFinite(k.V)))
            return flash;
        problem = "tem um número que não é finito";
        return null;
    }

    /// <summary>
    /// Os nomes do catálogo de peças que este adaptador sabe fabricar (as fábricas de malha do Vfx que já existem no
    /// jogo) e os parâmetros de cada uma, na ordem da fábrica. Os VALORES padrão e o material padrão de cada entrada
    /// estão só no catálogo da bancada (Tools/Bancada/perfis/catalogo_pecas.json), que o jogo não lê.
    /// </summary>
    public static IReadOnlyDictionary<string, string[]> PieceCatalog { get; } = new Dictionary<string, string[]>
    {
        ["esfera"] = ["raio"],
        ["anel"] = ["raio", "largura"],
        ["faixa"] = ["raio", "altura", "graus"],
        ["arco"] = ["raio", "largura", "graus"],
        ["meia_lua"] = ["raio", "largura", "graus"],
        ["lanca"] = ["comprimento", "largura"],
        ["lamina"] = ["comprimento", "largura"],
        ["risco_chao"] = ["comprimento", "largura"],
    };

    /// <summary>O material pelo nome do formato; nulo se o nome é outro.</summary>
    public static PieceMaterial? MaterialOf(string name) => name switch
    {
        "brilho" => PieceMaterial.Glow, "brilho_frente" => PieceMaterial.GlowOnTop, "sombra" => PieceMaterial.Dark, "proprio" => PieceMaterial.Own, _ => null,
    };

    /// <summary>
    /// A peça, ou nulo com o motivo. NUNCA LANÇA: valor faltando, de tipo errado, número que não é finito (1e400 é lido
    /// como infinito: o fim da peça ficaria infinito e o nó nunca sairia), nome desconhecido (catálogo, lado,
    /// material, eixo, relógio, forma de trecho), curva com relógio diferente do da peça, laço sem período, combinação
    /// que o formato não aceita (<c>proprio</c> fora da arma; <c>cor</c> ou <c>forca</c> com <c>proprio</c>),
    /// <c>material_parametros</c> mal escrito (não é objeto, chave desconhecida, valor que não é número finito de 0 a 1) e
    /// <c>esconder_original: true</c> (reservado: é decisão do Diretor) devolvem nulo, e o motivo vira aviso. As faixas
    /// de formato dos outros números não são conferidas aqui (quem valida é a bancada), só o que a conta exige.
    /// <paramref name="note"/>: a peça foi lida e é desenhada, mas uma parte do que o arquivo traz não vale para ela
    /// (<c>material_parametros</c> com o material "proprio"; miolo ou ponta na sombra): vira aviso, sem tirar a peça.
    /// </summary>
    private static PieceDef? ReadPiece(JsonElement t, string id, out string? problem, out string? note)
    {
        var where = "peça " + id;
        note = null;
        try
        {
            return ReadPieceOrThrow(t, id, where, out problem, out note);
        }
        catch (Exception e) when (e is CompositionException or InvalidOperationException or FormatException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException)
        {
            problem = e is not CompositionException ? "valor de tipo errado: " + e.Message
                : e.Message.StartsWith(where + ": ", StringComparison.Ordinal) ? e.Message[(where.Length + 2)..] : e.Message;
            return null;
        }
    }

    private static PieceDef? ReadPieceOrThrow(JsonElement t, string id, string where, out string? problem, out string? note)
    {
        problem = null;
        note = null;
        // todo número da peça passa por aqui: o que não é finito recusa a peça, com o nome do campo
        double Finite(double x, string what) => double.IsFinite(x) ? x : throw new CompositionException($"{where}: {what} não é um número finito");
        var clockName = t.TryGetProperty("tempo", out var tempo) ? (tempo.ValueKind == JsonValueKind.String ? tempo.GetString() ?? "" : tempo.GetRawText()) : "real_s";
        if (CompositionMath.ClockOf(clockName) is not { } clock) { problem = $"relógio \"{clockName}\" desconhecido"; return null; }

        // a fonte: uma malha do catálogo ou a arma de uma mão
        if (!t.TryGetProperty("fonte", out var source) || source.ValueKind != JsonValueKind.Object) throw new CompositionException(where + ": falta a fonte");
        bool fromCatalog = source.TryGetProperty("catalogo", out _), fromWeapon = source.TryGetProperty("arma", out _);
        if (fromCatalog == fromWeapon) { problem = "a fonte tem de ser { catalogo } ou { arma }, uma das duas"; return null; }
        var parameters = new Dictionary<string, double>();
        var pivot = 0.0;
        if (fromCatalog)
        {
            var name = Text(source, "catalogo");
            if (!PieceCatalog.TryGetValue(name, out var known)) { problem = $"peça do catálogo \"{name}\" desconhecida"; return null; }
            if (source.TryGetProperty("parametros", out var given))
            {
                if (given.ValueKind != JsonValueKind.Object) throw new CompositionException(where + ": fonte.parametros tem de ser um objeto");
                foreach (var p in given.EnumerateObject())
                {
                    if (Array.IndexOf(known, p.Name) < 0) { problem = $"a peça \"{name}\" do catálogo não tem o parâmetro \"{p.Name}\""; return null; }
                    // o número direto ou { valor, origem }
                    var number = p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("valor", out var inner) ? inner : p.Value;
                    if (number.ValueKind != JsonValueKind.Number) throw new CompositionException($"{where}: falta o número fonte.parametros.{p.Name}");
                    parameters[p.Name] = Finite(number.GetDouble(), "fonte.parametros." + p.Name);
                }
            }
        }
        else
        {
            if (Side(Text(source, "arma"), "arma") is { } side) { problem = side; return null; }
            if (source.TryGetProperty("pivo", out _)) pivot = Finite(Value(source, "pivo", where + ": fonte"), "fonte.pivo");
        }

        // quando e onde: as formas do clarão
        var when = t.TryGetProperty("quando", out var q) && q.ValueKind == JsonValueKind.Object ? q : throw new CompositionException(where + ": falta o quando");
        var place = t.TryGetProperty("onde", out var o) && o.ValueKind == JsonValueKind.Object ? o : throw new CompositionException(where + ": falta o onde");
        bool hasAt = when.TryGetProperty("em", out _), hasEvent = when.TryGetProperty("evento", out _);
        if (!hasAt && !hasEvent) { problem = "forma do \"quando\" desconhecida"; return null; }
        var anchor = Text(place, "ancora");
        if (anchor.Length == 0) { problem = "forma do \"onde\" desconhecida (a peça pede { ancora })"; return null; }
        if (t.TryGetProperty("esconder_original", out _) && Flag(t, "esconder_original", where))
        {
            problem = "esconder_original: true é reservado (tirar a arma da mão é decisão do Diretor)";
            return null;
        }
        var duration = Value(t, "duracao", where);
        if (!(duration > 0) || !double.IsFinite(duration)) { problem = "a duracao tem de ser um número finito maior que 0"; return null; }

        // o material: sem o campo, a arma usa o próprio e o catálogo usa o padrão da entrada (que só a bancada conhece)
        PieceMaterial? material = fromWeapon ? PieceMaterial.Own : null;
        if (t.TryGetProperty("material", out var m))
        {
            var name = m.ValueKind == JsonValueKind.Object ? Text(m, "valor") : "";
            if (MaterialOf(name) is not { } named) { problem = $"material \"{name}\" desconhecido"; return null; }
            material = named;
        }
        if (material == PieceMaterial.Own)
        {
            if (fromCatalog) { problem = "o material \"proprio\" só existe com a arma"; return null; }
            foreach (var key in new[] { "cor", "forca" })
                if (t.TryGetProperty(key, out _)) { problem = $"\"{key}\" não pode existir com o material \"proprio\""; return null; }
        }

        // material_parametros (formato 1.4): borda, miolo e ponta, cada um opcional, número direto ou { valor }, de 0 a 1
        double? edge = null, core = null, tip = null;
        if (t.TryGetProperty("material_parametros", out var tuned))
        {
            if (tuned.ValueKind != JsonValueKind.Object) { problem = "material_parametros tem de ser um objeto { borda, miolo, ponta }"; return null; }
            foreach (var p in tuned.EnumerateObject())
            {
                if (p.Name is not ("borda" or "miolo" or "ponta")) { problem = $"material_parametros não tem o parâmetro \"{p.Name}\" (só borda, miolo e ponta)"; return null; }
                var number = p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("valor", out var inner) ? inner : p.Value;
                // fora de 0 a 1, texto, ou número que não é finito (1e400 é lido como infinito; não cabe em 0 a 1): a peça é recusada
                if (number.ValueKind != JsonValueKind.Number || number.GetDouble() is not (>= 0 and <= 1))
                {
                    problem = $"material_parametros.{p.Name} tem de ser um número de 0 a 1";
                    return null;
                }
                var x = number.GetDouble();
                if (p.Name == "borda") edge = x;
                else if (p.Name == "miolo") core = x;
                else tip = x;
            }
            // o que não vale para o material da peça fica de fora, com aviso (a peça continua)
            if (material == PieceMaterial.Own && (edge ?? core ?? tip) is not null)
            {
                note = "material_parametros não vale com o material \"proprio\" (a arma aparece como ela é): ignorado";
                (edge, core, tip) = (null, null, null);
            }
            else if (material == PieceMaterial.Dark && (core ?? tip) is not null)
            {
                note = "na sombra, de material_parametros só a borda vale: miolo e ponta ignorados";
                (core, tip) = (null, null);
            }
        }

        var axis = 1;
        if (t.TryGetProperty("eixo_do_giro", out var spinAxis))
        {
            var name = spinAxis.ValueKind == JsonValueKind.Object ? Text(spinAxis, "valor") : "";
            if (CompositionMath.AxisOf(name) is not { } known) { problem = $"eixo_do_giro \"{name}\" desconhecido"; return null; }
            axis = known;
        }
        var turned = Vec3.Zero;
        if (t.TryGetProperty("base", out var b))
            turned = b.ValueKind == JsonValueKind.Object && b.TryGetProperty("valor", out var angles) ? Triple(angles, where + ": base.valor") : throw new CompositionException(where + ": falta base.valor");
        Finite(turned.X + turned.Y + turned.Z, "base");

        CurveDef Curve(string key, double missing)
        {
            if (!t.TryGetProperty(key, out var field)) return CurveDef.Constant(missing);
            var curve = CurveBody(field, key);
            string? wrong = null;
            var keys = ReadKeys(curve, where + ": " + key, ref wrong);
            if (wrong is not null) throw new CompositionException($"{where}: {key}: {wrong}");
            foreach (var k in keys) Finite(k.T + k.V, "uma chave de " + key);
            return new CurveDef(keys, Repeats(curve, key, keys[0].T, keys[^1].T));
        }
        // a curva de um campo: { valor: { tempo?, chaves, repetir? }, origem } (ou as chaves direto no campo); o relógio escrito tem de ser o da peça
        JsonElement CurveBody(JsonElement field, string key)
        {
            var curve = field.ValueKind == JsonValueKind.Object && field.TryGetProperty("valor", out var inner) ? inner : field;
            if (curve.ValueKind != JsonValueKind.Object) throw new CompositionException($"{where}: falta a curva {key}.valor");
            if (curve.TryGetProperty("tempo", out var own) && !(own.ValueKind == JsonValueKind.String && own.GetString() == clockName))
                throw new CompositionException($"{where}: a curva {key} tem relógio diferente do da peça (\"{clockName}\")");
            return curve;
        }
        bool Repeats(JsonElement curve, string key, double first, double last)
        {
            if (!curve.TryGetProperty("repetir", out var repeat) || repeat.ValueKind == JsonValueKind.False) return false;
            if (repeat.ValueKind != JsonValueKind.True) throw new CompositionException($"{where}: {key}.repetir tem de ser true ou false");
            if (!(last - first > 0)) throw new CompositionException($"{where}: {key} com repetir pede duas chaves ou mais (o período tem de ser maior que 0)");
            return true;
        }

        var color = GradientDef.White;
        if (t.TryGetProperty("cor", out var tint))
        {
            var curve = CurveBody(tint, "cor");
            if (!curve.TryGetProperty("chaves", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0)
                throw new CompositionException(where + ": cor: falta a lista chaves (pelo menos uma chave [t, \"#rrggbb\"])");
            List<CurveKey> red = new(), green = new(), blue = new();
            foreach (var k in list.EnumerateArray())
            {
                if (k.ValueKind != JsonValueKind.Array || k.GetArrayLength() is not (2 or 3) || k[0].ValueKind != JsonValueKind.Number || k[1].ValueKind != JsonValueKind.String
                    || (k.GetArrayLength() == 3 && k[2].ValueKind != JsonValueKind.String) || CompositionMath.HexColor(k[1].GetString()) is not { } rgb)
                    throw new CompositionException(where + ": cor: cada chave é [t, \"#rrggbb\"] ou [t, \"#rrggbb\", forma]");
                var shape = (k.GetArrayLength() == 3 ? k[2].GetString() : "linear") switch
                {
                    "linear" => CurveShape.Linear, "sai_cubica" => CurveShape.EaseOutCubic,
                    var other => throw new CompositionException($"{where}: cor: forma de trecho \"{other}\" desconhecida"),
                };
                var at = Finite(k[0].GetDouble(), "o instante de uma chave de cor");
                if (red.Count > 0 && !(at > red[^1].T)) throw new CompositionException(where + ": cor: os instantes das chaves têm de crescer");
                red.Add(new CurveKey(at, rgb.X, shape));
                green.Add(new CurveKey(at, rgb.Y, shape));
                blue.Add(new CurveKey(at, rgb.Z, shape));
            }
            color = new GradientDef(red, green, blue, Repeats(curve, "cor", red[0].T, red[^1].T));
        }

        return new PieceDef(id)
        {
            Catalog = fromCatalog ? Text(source, "catalogo") : null, WeaponRight = !fromWeapon || Text(source, "arma") == "direita",
            Parameters = parameters, Pivot = pivot,
            AtFraction = hasAt ? Finite(Value(when, "em", where), "quando.em") : null,
            EventId = hasAt ? "" : Text(when, "evento"),
            DelaySeconds = hasAt ? 0 : Finite(Value(when, "atraso_s", where), "quando.atraso_s"),
            Duration = duration, Clock = clock, AnchorId = anchor,
            Follow = place.TryGetProperty("seguir", out _) && Flag(place, "seguir", where),
            Radius = Curve("raio", 0), Height = Curve("altura", 0), Angle = Curve("angulo", 0),
            BaseDegrees = turned, SpinAxis = axis, Spin = Curve("giro", 0), Scale = Curve("escala", 1), Opacity = Curve("opacidade", 1),
            Material = material, MaterialEdge = edge, MaterialCore = core, MaterialTip = tip,
            Color = color, Power = Curve("forca", 1), Reveal = Curve("revelar", 2),
        };
    }

    /// <summary>
    /// As chaves de uma CURVA: <c>chaves: [[t, v], [t, v, "sai_cubica"], …]</c>, pelo menos uma, t estritamente crescente
    /// (a conta divide por tᵢ₊₁ − tᵢ). O terceiro elemento é a forma do trecho que começa na chave: "linear" (padrão) ou
    /// "sai_cubica"; outra palavra vira <paramref name="problem"/> (não desenhada, com aviso).
    /// </summary>
    private static List<CurveKey> ReadKeys(JsonElement curve, string where, ref string? problem)
    {
        if (!curve.TryGetProperty("chaves", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0)
            throw new CompositionException(where + ": falta a lista chaves (pelo menos uma chave [t, v])");
        var keys = new List<CurveKey>(list.GetArrayLength());
        foreach (var k in list.EnumerateArray())
        {
            if (k.ValueKind != JsonValueKind.Array || k.GetArrayLength() is not (2 or 3) || k[0].ValueKind != JsonValueKind.Number || k[1].ValueKind != JsonValueKind.Number
                || (k.GetArrayLength() == 3 && k[2].ValueKind != JsonValueKind.String))
                throw new CompositionException(where + ": cada chave é [t, v] ou [t, v, forma]");
            var shape = CurveShape.Linear;
            switch (k.GetArrayLength() == 3 ? k[2].GetString() : "linear")
            {
                case "linear": break;
                case "sai_cubica": shape = CurveShape.EaseOutCubic; break;
                default: problem ??= $"forma de trecho \"{k[2].GetString()}\" desconhecida"; break;
            }
            var at = k[0].GetDouble();
            if (keys.Count > 0 && !(at > keys[^1].T)) throw new CompositionException(where + ": os instantes das chaves têm de crescer");
            keys.Add(new CurveKey(at, k[1].GetDouble(), shape));
        }
        return keys;
    }

    /// <summary>A rajada, ou nulo com o motivo se tem um valor que este leitor não conhece (composicao.js <c>desconhecidoNaTrilha</c>).</summary>
    private static BurstDef? ReadBurst(JsonElement t, string id, out string? problem)
    {
        var where = "rajada " + id;
        problem = null;
        var when = t.TryGetProperty("quando", out var q) && q.ValueKind == JsonValueKind.Object ? q : throw new CompositionException(where + ": falta o quando");
        var place = t.TryGetProperty("onde", out var o) && o.ValueKind == JsonValueKind.Object ? o : throw new CompositionException(where + ": falta o onde");
        bool hasAt = when.TryGetProperty("em", out _), hasEvent = when.TryGetProperty("evento", out _);
        bool hasAnchor = place.TryGetProperty("ancora", out _), hasContact = place.TryGetProperty("contato", out _);
        if (!hasAt && !hasEvent) problem = "forma do \"quando\" desconhecida";
        else if (!hasAnchor && !hasContact) problem = "forma do \"onde\" desconhecida";
        else if (hasContact && Side(Text(place, "contato"), "lado do contato") is { } side) problem = side;
        var direction = BurstDirection.Vector;
        var vector = Vec3.Zero;
        if (!t.TryGetProperty("direcao", out var dir) || dir.ValueKind != JsonValueKind.Object || !dir.TryGetProperty("valor", out var dv))
            throw new CompositionException(where + ": falta direcao.valor");
        if (dv.ValueKind == JsonValueKind.String)
        {
            switch (dv.GetString())
            {
                case "normal_do_alvo": direction = BurstDirection.TargetNormal; break;
                case "contra_a_lamina": direction = BurstDirection.AgainstBlade; break;
                case "para_cima": direction = BurstDirection.Up; break;
                default: problem ??= $"direção \"{dv.GetString()}\" desconhecida"; break;
            }
        }
        else vector = Triple(dv, where + ": direcao");
        if (problem is not null) return null;

        var count = Value(t, "quantidade", where);
        if (!(count >= 0 && count <= MaxParticles)) throw new CompositionException($"{where}: quantidade fora de 0 a {MaxParticles}");
        var seed = Value(t, "semente", where);
        if (!(seed >= 0 && seed <= uint.MaxValue)) throw new CompositionException(where + ": semente fora de 0 a 2^32 − 1");
        return new BurstDef(id)
        {
            AtFraction = hasAt ? Value(when, "em", where) : null,
            EventId = hasAt ? "" : Text(when, "evento"),
            DelaySeconds = hasAt ? 0 : Value(when, "atraso_s", where),
            ContactRight = hasContact ? Text(place, "contato") == "direita" : null,
            AnchorId = hasContact ? null : Text(place, "ancora"),
            // sem "desde" vale o padrão da bancada (LEIA: "arquivo sem desde usa 0,35"), conferido contra ela por teste
            CutFrom = hasContact && place.TryGetProperty("desde", out _) ? Value(place, "desde", where) : CompositionMath.DefaultCutFrom,
            Count = (int)Math.Round(count), Life = Value(t, "vida", where),
            Direction = direction, DirectionVector = vector, Opening = Value(t, "abertura", where),
            SpeedMin = Value(t, "velocidade_min", where), SpeedMax = Value(t, "velocidade_max", where), Gravity = Value(t, "gravidade", where),
            SizeMin = Value(t, "tamanho_min", where), SizeMax = Value(t, "tamanho_max", where), SizeEnd = Value(t, "tamanho_fim", where),
            ColorStart = Rgb(t, "cor_inicio", where), ColorEnd = Rgb(t, "cor_fim", where),
            OpacityStart = Value(t, "opacidade_inicio", where), OpacityEnd = Value(t, "opacidade_fim", where),
            Seed = (uint)Math.Round(seed),
        };
    }

    private static IEnumerable<JsonElement> Items(JsonElement root, string key)
    {
        if (!root.TryGetProperty(key, out var list) || list.ValueKind != JsonValueKind.Array) throw new CompositionException($"falta a lista {key}");
        return list.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object);
    }

    private static string Text(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static int? Id(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? (int)Math.Round(v.GetDouble()) : null;

    /// <summary>O sim ou não de um campo { valor, origem }.</summary>
    private static bool Flag(JsonElement owner, string key, string where)
    {
        if (owner.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Object && v.TryGetProperty("valor", out var b)
            && b.ValueKind is JsonValueKind.True or JsonValueKind.False)
            return b.GetBoolean();
        throw new CompositionException($"{where}: falta o sim ou não {key}.valor (true ou false)");
    }

    /// <summary>O número de um campo { valor, origem }.</summary>
    private static double Value(JsonElement owner, string key, string where)
    {
        if (owner.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Object && v.TryGetProperty("valor", out var n) && n.ValueKind == JsonValueKind.Number)
            return n.GetDouble();
        throw new CompositionException($"{where}: falta o número {key}.valor");
    }

    private static Vec3 Triple(JsonElement list, string where)
    {
        if (list.ValueKind == JsonValueKind.Array && list.GetArrayLength() == 3 && list.EnumerateArray().All(x => x.ValueKind == JsonValueKind.Number))
            return new Vec3(list[0].GetDouble(), list[1].GetDouble(), list[2].GetDouble());
        throw new CompositionException($"{where}: esperava três números");
    }

    /// <summary>Cor "#rrggbb" de um campo { valor }, em 0–1 por canal (rajada.js <c>hexRgb</c>).</summary>
    private static Vec3 Rgb(JsonElement owner, string key, string where)
    {
        var hex = owner.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Object ? Text(v, "valor") : "";
        if (hex.Length == 7 && hex[0] == '#' && int.TryParse(hex.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out var rgb))
            return new Vec3(((rgb >> 16) & 255) / 255.0, ((rgb >> 8) & 255) / 255.0, (rgb & 255) / 255.0);
        throw new CompositionException($"{where}: falta a cor {key}.valor (#rrggbb)");
    }

    // ---- as contas que dependem da pose (a pose vem de fora: quem chama amostra o clipe) ----------------------------------

    // strikeSpeed: a velocidade do golpe (padrão 1 = o clipe a 1×, os números de sempre); t, duração e os instantes são s do clipe.

    /// <summary>Os instantes da fita do rastro em t (rastro.js <c>instantes</c>).</summary>
    public static List<double> TrailInstants(TrailDef trail, double t, double duration, double step, double strikeSpeed = CompositionMath.DefaultStrikeSpeed) =>
        CompositionMath.Instants(t, trail.Start, trail.End, trail.Keep, duration, step, strikeSpeed);

    /// <summary>A fita do rastro em t, ou nulo se uma das âncoras não resolve (rastro.js <c>fita</c>).</summary>
    public static List<RibbonPoint>? Ribbon(TrailDef trail, double t, double duration, double step, Func<double, PoseSample> poseAt,
        double strikeSpeed = CompositionMath.DefaultStrikeSpeed) =>
        CompositionMath.Ribbon(TrailInstants(trail, t, duration, step, strikeSpeed), t, trail.Keep, s =>
        {
            var pose = poseAt(s);
            return pose.Anchors.GetValueOrDefault(trail.From) is { } from && pose.Anchors.GetValueOrDefault(trail.To) is { } to ? (from, to) : null;
        }, strikeSpeed);

    /// <summary>
    /// O instante do clipe em que o rastro já apagou todo: fim da janela (preso ao clipe) + persistência·v (a
    /// persistência é tempo real; em s do clipe ela vale persistência × velocidade do golpe).
    /// </summary>
    public static double TrailEnd(TrailDef trail, double duration, double strikeSpeed = CompositionMath.DefaultStrikeSpeed) =>
        Math.Min(duration, trail.End * duration) + CompositionMath.ToClip(trail.Keep, strikeSpeed);

    /// <summary>O instante do clipe em que a peça acaba: disparo + duração·v (relógio real) ou disparo + duração·T (fração do clipe).</summary>
    public static double PieceEnd(PieceDef piece, double shot, double clipDuration, double strikeSpeed = CompositionMath.DefaultStrikeSpeed) =>
        CompositionMath.PieceEnd(shot, piece.Duration, piece.Clock, clipDuration, strikeSpeed);

    /// <summary>
    /// A peça em t (s do clipe): o tempo dela, se está viva, e a transformação, a opacidade, o revelar e a cor × força
    /// tirados das curvas nesse tempo. <paramref name="anchor"/>: a âncora nos eixos da composição (a do disparo, ou a
    /// de agora com <c>seguir</c>). <paramref name="weapon"/>: o tamanho, o quadro e o pivô da arma, quando a fonte é a arma.
    /// Fora da vida a conta continua definida (as curvas seguram a primeira e a última chave); quem desenha esconde.
    /// </summary>
    public static PieceState PieceAt(PieceDef piece, double shot, double t, double clipDuration, Vec3 anchor, WeaponFit? weapon = null,
        double strikeSpeed = CompositionMath.DefaultStrikeSpeed)
    {
        var u = CompositionMath.PieceTime(t, shot, piece.Clock, clipDuration, strikeSpeed);
        var (origin, basis) = CompositionMath.PieceTransform(anchor, piece.Radius.At(u), piece.Height.At(u), piece.Angle.At(u), piece.BaseDegrees,
            piece.SpinAxis, piece.Spin.At(u), piece.Scale.At(u), weapon);
        return new PieceState(u, CompositionMath.PieceAlive(u, piece.Duration), origin, basis, piece.Opacity.At(u), piece.Reveal.At(u), piece.Color.At(u) * piece.Power.At(u));
    }

    /// <summary>Em que instante do clipe o disparo desta peça precisa da pose (para quem amostra antes de calcular).</summary>
    public IEnumerable<double> ShotInstants(PieceDef piece, double duration)
    {
        if (piece.ShotTime(this, duration) is { } s) yield return Math.Clamp(s, 0, duration);
    }

    /// <summary>A âncora da peça numa pose (nos eixos da composição), ou o motivo de não resolver.</summary>
    public (Vec3? P, string? Error) PieceAnchor(PieceDef piece, PoseSample pose)
    {
        var anchor = Anchor(piece.AnchorId);
        if (anchor is null) return (null, "âncora que não existe");
        if (anchor is { Kind: AnchorKind.Target } && Target is not null && LiveTarget is null) return (null, $"a âncora {anchor.Id} está no alvo: pede o alvo ligado");
        return pose.Anchors.GetValueOrDefault(anchor.Id) is { } p ? (p, null) : (null, anchor.Problem ?? $"a âncora {anchor.Id} não resolve");
    }

    /// <summary>
    /// Onde e quando a peça dispara: o instante da regra do clarão e a âncora nesse instante (preso ao clipe). Sem
    /// <c>seguir</c> o centro fica aí; com <c>seguir</c> quem desenha passa a âncora de cada instante
    /// (<see cref="PieceAnchor"/>). <paramref name="poseAt"/> recebe o instante já preso ao clipe.
    /// </summary>
    public PieceShot Piece(PieceDef piece, double duration, Func<double, PoseSample> poseAt)
    {
        if (piece.ShotTime(this, duration) is not { } shot) return new PieceShot(double.NaN, Vec3.Zero, $"o evento {piece.EventId} não existe");
        var (p, error) = PieceAnchor(piece, poseAt(Math.Clamp(shot, 0, duration)));
        return p is { } at ? new PieceShot(shot, at) : new PieceShot(shot, Vec3.Zero, error);
    }

    /// <summary>O instante do clipe em que o clarão acaba: disparo + T da última chave·v (as chaves são tempo real).</summary>
    public static double FlashEnd(FlashDef flash, FlashShot shot, double strikeSpeed = CompositionMath.DefaultStrikeSpeed) =>
        CompositionMath.FlashEnd(flash.Energy, shot.S, strikeSpeed);

    /// <summary>Em que instante do clipe o disparo deste clarão precisa da pose (para quem amostra antes de calcular).</summary>
    public IEnumerable<double> ShotInstants(FlashDef flash, double duration)
    {
        if (flash.ShotTime(this, duration) is { } s) yield return Math.Clamp(s, 0, duration);
    }

    /// <summary>
    /// Onde e quando o clarão dispara: o instante da regra da rajada e a posição da âncora nesse instante (preso ao
    /// clipe, como no disparo da rajada). Depois disso o ponto fica parado no mundo. <paramref name="poseAt"/> recebe o
    /// instante já preso ao clipe.
    /// </summary>
    public FlashShot Flash(FlashDef flash, double duration, Func<double, PoseSample> poseAt)
    {
        if (flash.ShotTime(this, duration) is not { } shot) return new FlashShot(double.NaN, Vec3.Zero, $"o evento {flash.EventId} não existe");
        var anchor = Anchor(flash.AnchorId);
        if (anchor is null) return new FlashShot(shot, Vec3.Zero, "âncora que não existe");
        if (anchor is { Kind: AnchorKind.Target } && Target is not null && LiveTarget is null)
            return new FlashShot(shot, Vec3.Zero, $"a âncora {anchor.Id} está no alvo: pede o alvo ligado");
        return poseAt(Math.Clamp(shot, 0, duration)).Anchors.GetValueOrDefault(anchor.Id) is { } p
            ? new FlashShot(shot, p)
            : new FlashShot(shot, Vec3.Zero, anchor.Problem ?? $"a âncora {anchor.Id} não resolve");
    }

    /// <summary>O instante do clipe em que a última partícula da rajada some: disparo + vida·v (a vida é tempo real).</summary>
    public static double BurstEnd(BurstDef burst, BurstShot shot, double strikeSpeed = CompositionMath.DefaultStrikeSpeed) =>
        CompositionMath.BurstEnd(shot.S, burst.Life, strikeSpeed);

    /// <summary>Em que instantes do clipe o disparo desta rajada precisa da pose (para quem amostra antes de calcular).</summary>
    public IEnumerable<double> ShotInstants(BurstDef burst, double duration, double step)
    {
        if (burst.ShotTime(this, duration) is not { } s) yield break;
        yield return Math.Clamp(s, 0, duration);
        if (burst.Direction != BurstDirection.AgainstBlade) yield break;
        yield return Math.Clamp(Math.Max(0, s - step), 0, duration);
        yield return Math.Clamp(Math.Min(duration, s + step), 0, duration);
    }

    /// <summary>
    /// Onde e quando a rajada dispara (rajada.js <c>disparo</c>). Contato: o ponto do alvo mais perto da parte que corta da
    /// lâmina no disparo, e a normal para fora ali. Direção: a normal (padrão), para cima, contra a velocidade da ponta da
    /// lâmina, ou o vetor dado. <paramref name="poseAt"/> recebe o instante já preso ao clipe.
    /// </summary>
    public BurstShot Shot(BurstDef burst, double duration, double step, Func<double, PoseSample> poseAt)
    {
        BurstShot Fail(double s, string error) => new(s, Vec3.Zero, Vec3.Zero, Vec3.Zero, error);
        PoseSample At(double s) => poseAt(Math.Clamp(s, 0, duration));
        if (burst.ShotTime(this, duration) is not { } shot) return Fail(double.NaN, $"o evento {burst.EventId} não existe");
        var body = LiveTarget;
        Vec3 p, n;
        bool? side = null;
        if (burst.ContactRight is { } right)
        {
            side = right;
            if (Target is null) return Fail(shot, "contato pede um alvo");
            if (body is not { } k) return Fail(shot, "contato pede o alvo ligado");
            if (At(shot).Blade(right, burst.CutFrom) is not { } blade) return Fail(shot, $"não há arma na mão {(right ? "direita" : "esquerda")}");
            var contact = CompositionMath.Closest(blade.Base, blade.Tip, k);
            (p, n) = (contact.OnTarget, contact.Normal);
        }
        else
        {
            var anchor = Anchor(burst.AnchorId ?? "");
            if (anchor is { Kind: AnchorKind.Target } && Target is not null && body is null) return Fail(shot, $"a âncora {anchor.Id} está no alvo: pede o alvo ligado");
            if (anchor is null) return Fail(shot, "âncora que não existe");
            if (At(shot).Anchors.GetValueOrDefault(anchor.Id) is not { } at) return Fail(shot, anchor.Problem ?? $"a âncora {anchor.Id} não resolve");
            p = at;
            if (body is { } k)
            {
                var surface = CompositionMath.Surface(p, k);
                n = CompositionMath.Distance(p, k) > 1e-6 ? surface.N : new Vec3(surface.N.X, 0, surface.N.Z);
            }
            else n = new Vec3(-1, 0, 0);
            if (anchor.Kind == AnchorKind.Weapon) side = anchor.Right;
        }
        var dir = n;
        switch (burst.Direction)
        {
            case BurstDirection.Vector: dir = burst.DirectionVector.Normalized() ?? n; break;
            case BurstDirection.Up: dir = Vec3.Up; break;
            case BurstDirection.AgainstBlade when side is { } s:
                var before = At(Math.Max(0, shot - step)).Blade(s);
                var after = At(Math.Min(duration, shot + step)).Blade(s);
                if (before is { } a && after is { } b) dir = (a.Tip - b.Tip).Normalized() ?? n;
                break;
        }
        return new BurstShot(shot, p, n, dir);
    }
}

// ==== daqui para baixo: a ponte com o Godot (nós, ossos, eixos) ============================================================

/// <summary>
/// Passagem entre o mundo do Godot e os eixos da composição (+X frente do herói, +Y alto, +Z direita; origem nos pés;
/// metros do jogo). Os eixos são os do nó do modelo do herói no mundo, sem a escala: composição = base⁻¹ · (mundo −
/// origem). Nenhum eixo é escrito à mão: se o jogo virar ou mudar a escala do herói, a conta acompanha.
/// </summary>
public readonly struct CompositionSpace
{
    private readonly Vec3 _x, _y, _z, _origin;

    public CompositionSpace(Node3D model)
    {
        var t = model.GlobalTransform;
        var b = t.Basis.Orthonormalized();
        (_x, _y, _z, _origin) = (Wide(b.X), Wide(b.Y), Wide(b.Z), Wide(t.Origin));
    }

    public static Vec3 Wide(Vector3 v) => new(v.X, v.Y, v.Z);
    private static Vector3 Narrow(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    public Vec3 FromWorld(Vector3 world) => DirectionFromWorld(Wide(world) - _origin);
    public Vec3 DirectionFromWorld(Vector3 world) => DirectionFromWorld(Wide(world));
    public Vector3 ToWorld(Vec3 c) => Narrow(_origin + _x * c.X + _y * c.Y + _z * c.Z);
    public Vector3 DirectionToWorld(Vec3 c) => Narrow(_x * c.X + _y * c.Y + _z * c.Z);

    private Vec3 DirectionFromWorld(Vec3 d) => new(d.Dot(_x), d.Dot(_y), d.Dot(_z));
}

/// <summary>
/// O herói montado no Godot, visto pela composição: esqueleto, a arma de cada mão e a lâmina dela
/// (<see cref="WeaponTrail.BladeAxis"/>). Resolve cada âncora na pose em que o esqueleto está agora.
/// Arma da direita = o nó <c>Weapon_*</c> do modelo; da esquerda = o filho de <c>Gear_LeftHand</c> (HeroGearView).
/// Monte depois de pôr as armas (HeroGearView.Show): a lâmina é medida uma vez, aqui.
/// </summary>
public sealed class CompositionRig
{
    private sealed record Hand(Node3D Weapon, Vector3 Grip, Vector3 Tip, int Bone, Transform3D Mount);

    private readonly Hand? _right, _left;
    private readonly Dictionary<string, int> _bones = new();

    public Node3D Model { get; }
    public Skeleton3D? Skeleton { get; }

    /// <summary>
    /// Falso (padrão): a arma vale o que o nó dela diz (GlobalTransform), como o rastro do jogo. Verdadeiro: pose do osso
    /// da mão × o encaixe medido uma vez, para quando o nó preso ao osso ainda não acompanhou a pose (logo depois de um
    /// salto no clipe).
    /// </summary>
    public bool FromBones { get; set; }

    public CompositionRig(Node3D model)
    {
        Model = model;
        var right = model.FindChild("Weapon_*", true, false) as Node3D;
        Skeleton3D? skeleton = null;
        for (Node? n = right; n is not null && skeleton is null; n = n.GetParent()) skeleton = n as Skeleton3D;
        Skeleton = skeleton ?? model.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault();
        var left = Skeleton?.GetNodeOrNull("Gear_LeftHand")?.GetChildren().OfType<Node3D>().FirstOrDefault();
        _right = HandOf(right);
        _left = HandOf(left);
    }

    /// <summary>Há arma (visível, com malha) nessa mão?</summary>
    public bool HasWeapon(bool right) => (right ? _right : _left) is not null;

    /// <summary>A lâmina no espaço da arma (base e ponta), como o <see cref="WeaponTrail.BladeAxis"/> devolve; nulo sem arma.</summary>
    public (Vector3 Grip, Vector3 Tip)? BladeAxis(bool right) => (right ? _right : _left) is { } h ? (h.Grip, h.Tip) : null;

    private readonly double[]?[] _weaponColumns = new double[]?[2];

    /// <summary>
    /// A malha da arma dessa mão, para a cópia da peça (F2-E3): o MESMO recurso que o nó da arma usa, sem copiar
    /// geometria (é como o jogo já divide a malha entre a mão e as costas). Nulo sem arma, ou se o nó da arma não é um
    /// MeshInstance3D com a malha direto nele.
    /// </summary>
    public Mesh? WeaponMesh(bool right) => (right ? _right : _left)?.Weapon is MeshInstance3D { Mesh: { } mesh } ? mesh : null;

    /// <summary>
    /// Os comprimentos das três colunas do giro global do nó da arma (inclui a escala do herói e a da pegada), medidos
    /// uma vez, na primeira consulta com a arma dentro da cena. Nulo sem arma (ou fora da cena).
    /// </summary>
    public (double X, double Y, double Z)? WeaponColumns(bool right)
    {
        var slot = right ? 0 : 1;
        if (_weaponColumns[slot] is null)
        {
            if ((right ? _right : _left) is not { } h || !h.Weapon.IsInsideTree()) return null;
            var b = h.Weapon.GlobalTransform.Basis;
            _weaponColumns[slot] = [CompositionSpace.Wide(b.X).Length, CompositionSpace.Wide(b.Y).Length, CompositionSpace.Wide(b.Z).Length];
        }
        var c = _weaponColumns[slot]!;
        return (c[0], c[1], c[2]);
    }

    /// <summary><c>k</c>, o tamanho da arma no mundo do herói: a média dos três comprimentos de <see cref="WeaponColumns"/>.</summary>
    public double? WeaponScale(bool right) => WeaponColumns(right) is { } c ? (c.X + c.Y + c.Z) / 3 : null;

    /// <summary>
    /// O que a transformação da peça precisa da arma dessa mão: <c>k</c>, o quadro canônico (a lâmina para o +Y da peça)
    /// e o pivô na fração <paramref name="pivot"/> da lâmina (0 = base, 1 = ponta). Nulo sem arma.
    /// </summary>
    public WeaponFit? WeaponFit(bool right, double pivot)
    {
        if (BladeAxis(right) is not { } blade || WeaponScale(right) is not { } k) return null;
        var frame = CompositionMath.BladeFrame(CompositionSpace.Wide(blade.Grip), CompositionSpace.Wide(blade.Tip), pivot);
        return new WeaponFit(k, frame.Pc, frame.Pivot);
    }

    /// <summary>O osso em que a arma está presa tem leitura direta (para o caminho de reserva)?</summary>
    public bool CanUseBones(bool right) => (right ? _right : _left) is { Bone: >= 0 } && Skeleton is not null;

    private Hand? HandOf(Node3D? weapon)
    {
        if (weapon is null || !weapon.Visible) return null;
        var hasMesh = weapon is MeshInstance3D { Mesh: not null } || weapon.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Any(m => m.Mesh is not null);
        if (!hasMesh) return null;
        var (grip, tip) = WeaponTrail.BladeAxis(weapon);
        // o encaixe: da arma até o nó preso ao osso, só pelas matrizes locais (não depende da pose)
        var mount = Transform3D.Identity;
        Node? at = weapon;
        for (; at is Node3D n and not BoneAttachment3D; at = n.GetParent()) mount = n.Transform * mount;
        var bone = at is BoneAttachment3D attachment && Skeleton is not null
            ? attachment.BoneIdx >= 0 ? attachment.BoneIdx : Skeleton.FindBone(attachment.BoneName)
            : -1;
        return new Hand(weapon, grip, tip, bone, mount);
    }

    /// <summary>A arma no mundo, pelo caminho em uso (nó ou osso × encaixe); nulo sem arma.</summary>
    public Transform3D? WeaponWorld(bool right) => WeaponWorld(right, FromBones);

    public Transform3D? WeaponWorld(bool right, bool fromBones)
    {
        if ((right ? _right : _left) is not { } h) return null;
        if (!fromBones) return h.Weapon.GlobalTransform;
        return Skeleton is not null && h.Bone >= 0 ? Skeleton.GlobalTransform * Skeleton.GetBoneGlobalPose(h.Bone) * h.Mount : null;
    }

    /// <summary>A lâmina da mão no mundo (cabo e ponta), pelo caminho pedido; nulo sem arma.</summary>
    public (Vector3 Grip, Vector3 Tip)? BladeWorld(bool right, bool fromBones) =>
        WeaponWorld(right, fromBones) is { } w && (right ? _right : _left) is { } h ? (w * h.Grip, w * h.Tip) : null;

    /// <summary>O osso com este nome (o do .glb sem o prefixo: "RightHand" acha "mixamorig_RightHand"); -1 se não existe.</summary>
    public int BoneIndex(string name)
    {
        if (Skeleton is null || name.Length == 0) return -1;
        if (_bones.TryGetValue(name, out var known)) return known;
        var index = Skeleton.FindBone(name);
        for (var i = 0; i < Skeleton.GetBoneCount() && index < 0; i++)
        {
            var bone = Skeleton.GetBoneName(i);
            if (bone.EndsWith(":" + name, StringComparison.Ordinal) || bone.EndsWith("_" + name, StringComparison.Ordinal)) index = i;
        }
        return _bones[name] = index;
    }

    /// <summary>
    /// Onde está a âncora agora, nos eixos da composição e em metros do jogo (ancoras.js <c>posicao</c>); nulo = não
    /// resolve. Arma: arma no mundo × (base + (ponta − base) · fração). O deslocamento gira com o osso ou com a arma.
    /// </summary>
    public Vec3? Resolve(AnchorDef anchor, TargetDef? target, CompositionSpace space)
    {
        if (anchor.Problem is not null) return null;
        switch (anchor.Kind)
        {
            case AnchorKind.World:
                return anchor.Position;
            case AnchorKind.Hero:
                return anchor.Offset ?? Vec3.Zero; // a origem dos eixos da composição; o deslocamento já está nos eixos do herói
            case AnchorKind.Target:
                if (target is null || CompositionMath.TargetHeight(anchor.TargetPoint) is not { } height) return null;
                return CompositionMath.TargetPoint(target.Body, height) + (anchor.Offset ?? Vec3.Zero); // o alvo não gira
            case AnchorKind.Bone:
            case AnchorKind.Hand:
                var bone = BoneIndex(anchor.Kind == AnchorKind.Hand ? (anchor.Right ? "RightHand" : "LeftHand") : anchor.Bone);
                if (bone < 0 || Skeleton is null) return null;
                return Place(Skeleton.GlobalTransform * Skeleton.GetBoneGlobalPose(bone), Vector3.Zero, anchor.Offset, space);
            case AnchorKind.Weapon:
                if (WeaponWorld(anchor.Right) is not { } weapon || BladeAxis(anchor.Right) is not { } blade) return null;
                return Place(weapon, blade.Grip.Lerp(blade.Tip, (float)anchor.Fraction), anchor.Offset, space);
            default:
                return null;
        }
    }

    private static Vec3 Place(Transform3D frame, Vector3 local, Vec3? offset, CompositionSpace space)
    {
        var at = space.FromWorld(frame * local);
        if (offset is not { } o) return at;
        // só o giro (colunas normalizadas), como o giroDe do ancoras.js
        var b = frame.Basis;
        var turned = b.X.Normalized() * (float)o.X + b.Y.Normalized() * (float)o.Y + b.Z.Normalized() * (float)o.Z;
        return at + space.DirectionFromWorld(turned);
    }

    /// <summary>A pose de agora vista pela composição: todas as âncoras e a lâmina de cada mão.</summary>
    public PoseSample Snapshot(EffectComposition composition, double s)
    {
        var space = new CompositionSpace(Model);
        var anchors = new Dictionary<string, Vec3?>();
        foreach (var a in composition.Anchors) anchors[a.Id] = Resolve(a, composition.Target, space);
        (Vec3, Vec3)? Blade(bool right) => BladeWorld(right, FromBones) is { } b ? (space.FromWorld(b.Grip), space.FromWorld(b.Tip)) : null;
        return new PoseSample(s, anchors, Blade(true), Blade(false));
    }
}
