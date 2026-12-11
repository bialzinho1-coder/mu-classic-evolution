using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Items;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Arma e escudo equipados no herói (2026-12-08): o modelo da arma na mão direita, o escudo no antebraço esquerdo e a
/// postura (clipes) pelo tipo de arma, pela tabela de <see cref="WeaponLooks"/>. Só aparência: o que pode ser equipado
/// continua sendo regra do servidor. Feito para o Dark Knight; serve também para o <c>OtherPlayer</c> quando o servidor
/// mandar o equipamento dos outros.
/// Arma nas costas (Diretor, 2026-12-10): na cidade a arma e o escudo saem das mãos e aparecem presos às costas
/// (<see cref="SetSheathed"/>; quem decide quando é o Game). A visibilidade das mãos e das costas é só daqui.
/// </summary>
internal sealed class HeroGearView
{
    private const float ShieldAlong = 0.55f; // 0 = cotovelo, 1 = punho (a mesma regra de jogo_escudos.gd)
    private const float ShieldGap = 0.055f;  // do eixo do antebraço até o verso do escudo, em metros
    private const float ShieldRoll = 0f;     // giro da face em volta do antebraço, em graus (rodada 2: 0 ficou o melhor)
    // rodada 2: o alto do escudo 45° fora do eixo do antebraço, no plano do escudo. Ao longo do antebraço ele deitava
    // ao comprido em 48% da corrida (o antebraço vai na horizontal); assim fica em pé na corrida e inclinado parado.
    // Rodada 3: é o padrão; cada escudo pode ter a sua ("inclinacao" na linha dele em aparencia.json)
    private const float ShieldTilt = 45f;
    private const string SwapFrom = "_PostureSwap"; // o clipe de antes da troca de postura, só para a mistura
    private const double SwapBlend = 0.10; // rodada 2: 0,15 s deixava a arma nova passar na horizontal
    private const string BackBone = "Spine2"; // o osso das costas (mixamorig:Spine2 no hero_knight.glb): os encaixes "costas_*" estão no espaço dele

    private readonly MeshInstance3D? _hand;
    private readonly Mesh? _fileMesh;
    private readonly Transform3D _fileGrip = Transform3D.Identity;
    private readonly AnimationPlayer? _anim;
    private readonly AnimationLibrary? _shared, _own;
    private readonly MeshInstance3D? _shield;
    private readonly MeshInstance3D? _leftHand; // duas armas (2026-12-09): a arma na mão esquerda
    // Arma nas costas (2026-12-10): os três nós presos ao osso das costas, com a MESMA malha dos nós das mãos
    private readonly MeshInstance3D? _backRight, _backLeft, _backShield;
    private readonly BackFrame _backFrame;
    private readonly HashSet<string> _badBackFits = new(); // encaixes de pegadas.json em outro osso: avisados uma vez
    // que encaixe cada peça guardada usa agora e se ele veio de pegadas.json (falso = o provisório do código); só leitura
    private (string Fit, bool Real) _fitRight, _fitLeft, _fitShield;
    private readonly HashSet<string> _swapped = new();
    private readonly Dictionary<string, string> _sources = new(); // nome de sempre -> clipe que toca por trás dele
    // rodada 3: cópias dos clipes de origem com o modo de laço trocado; o recurso da biblioteca compartilhada (o dos
    // outros jogadores) nunca é mexido
    private readonly Dictionary<(string, bool), Animation> _copies = new();
    private Transform3D _shieldMount = Transform3D.Identity; // encaixe do escudo sem a inclinação no plano
    private string _posture = "";
    private bool _cityLayer;   // a camada "Cidade" está por cima da postura (arma guardada)
    private bool _shown;
    private bool _sheathed;    // o que o jogo pediu por último (SetSheathed)
    private bool _bow;         // arco na mão direita: fica na mão (fora desta entrega)
    private bool _shieldOnArm; // há escudo para mostrar (tem modelo e a regra de mãos deixa)
    private int? _weaponId, _shieldId; // _shieldId = o item da mão esquerda (escudo ou arma)

    public HeroGearView(Node3D model, AnimationPlayer? anim)
    {
        // o mesmo nó que o Game guarda em _sword: trocar a malha dele mantém rastro, ponto do golpe e visibilidade
        _hand = model.FindChild("Weapon_*", true, false) as MeshInstance3D;
        if (_hand is not null) (_fileMesh, _fileGrip) = (_hand.Mesh, _hand.Transform);
        _anim = anim;
        // biblioteca própria do herói, com as mesmas animações: a postura troca os clipes só nela, e os outros
        // jogadores (que usam o mesmo modelo e a mesma biblioteca) não mudam
        if (anim is not null && anim.HasAnimationLibrary(""))
        {
            _shared = anim.GetAnimationLibrary("");
            _own = new AnimationLibrary();
            foreach (var name in _shared.GetAnimationList()) _own.AddAnimation(name, _shared.GetAnimation(name));
            anim.RemoveAnimationLibrary("");
            anim.AddAnimationLibrary("", _own);
        }
        _shield = MountShield(model);
        _leftHand = MountLeftHand(model);
        (_backRight, _backLeft, _backShield, _backFrame) = MountBack(model);
    }

    /// <summary>
    /// Mostra a arma da direita e o item da mão esquerda (escudo ou, com duas armas, a segunda arma; nulo = nada). Sai
    /// cedo se nada mudou: o inventário chama a cada atualização.
    /// </summary>
    public void Show(int? weaponId, int? shieldId)
    {
        if (_shown && weaponId == _weaponId && shieldId == _shieldId) return;
        (_shown, _weaponId, _shieldId) = (true, weaponId, shieldId);

        var look = weaponId is { } w ? WeaponLooks.For(w) : null;
        var mesh = look is { } l ? WeaponLooks.MeshOf(l.Model) : null;
        if (_hand is not null)
        {
            // item sem linha na tabela (ou modelo que não abre): a espada e o encaixe do arquivo
            _hand.Mesh = mesh ?? _fileMesh;
            _hand.Transform = mesh is not null && look is { } g && WeaponLooks.Grip(g.Grip) is { } grip ? grip : _fileGrip;
        }

        // Duas armas (Diretor, 2026-12-09): arma na esquerda vai na mão esquerda (o espelho da pegada de uma mão); com
        // arma também na direita, a postura Dual; só na esquerda, a de base. O escudo some.
        var leftWeapon = shieldId is { } lw && DualWieldRules.IsWeapon(lw) ? lw : (int?)null;
        if (_leftHand is not null)
        {
            var leftLook = leftWeapon is { } lid ? WeaponLooks.For(lid) : null;
            var leftMesh = leftLook is { } ll ? WeaponLooks.MeshOf(ll.Model) : null;
            _leftHand.Mesh = leftWeapon is null ? null : leftMesh ?? _fileMesh; // sem linha na tabela: a espada do arquivo
            _leftHand.Transform = WeaponLooks.Grip(WeaponLooks.LeftGrip) ?? Transform3D.Identity;
        }
        // Mãos vazias (Diretor, 2026-12-10): com NADA nas duas mãos vale a postura dos socos. Escudo na esquerda e a
        // direita vazia (2026-12-11): a postura "Escudo" (mãos vazias, só o soco de direita). Só arma na esquerda: a de base.
        var posture = weaponId is null && shieldId is null ? WeaponLooks.FistPosture
            : weaponId is null && leftWeapon is null ? WeaponLooks.ShieldPosture
            : leftWeapon is not null && weaponId is { } right && DualWieldRules.IsWeapon(right) ? WeaponLooks.DualPosture
            : mesh is not null && look is { } p ? p.Posture : "";

        _shieldOnArm = false;
        if (_shield is not null)
        {
            var path = shieldId is { } s && leftWeapon is null ? WeaponLooks.ShieldModelFor(s) : null;
            _shield.Mesh = path is null ? null : WeaponLooks.MeshOf(path);
            // a visão não mostra o que a regra proíbe: arma de duas mãos não vai com escudo (o servidor recusa; o offline não confere)
            _shieldOnArm = _shield.Mesh is not null && !(weaponId is { } two && ItemCatalog.IsTwoHanded(two));
            _shield.Transform = _shieldMount * Tilt(shieldId is { } t ? WeaponLooks.ShieldTiltFor(t) ?? ShieldTilt : ShieldTilt);
        }

        _bow = weaponId is { } bow && ArcheryRules.IsBow(bow);
        PlaceOnBack(leftWeapon is not null);
        ApplyVisibility(); // trocar de arma com ela guardada: a nova já aparece nas costas
        UsePosture(posture, Sheathed);
    }

    /// <summary>
    /// A arma está guardada: o jogo pediu e há o que guardar onde guardar. Arco não se guarda (fica na mão, como antes),
    /// e um modelo sem o osso das costas não guarda nada. Com as mãos vazias vale também (só a postura muda).
    /// </summary>
    public bool Sheathed => _sheathed && !_bow && _backRight is not null;

    /// <summary>O que o jogo pediu por último (com arco fica verdadeiro e nada vai às costas: ver <see cref="Sheathed"/>).</summary>
    public bool SheathAsked => _sheathed;

    /// <summary>
    /// Guarda a arma e o escudo nas costas (verdadeiro) ou devolve às mãos (falso). As peças trocam de lugar na hora.
    /// A camada de clipes "Cidade" (parado, andar e correr de mãos vazias) vai junto, a não ser com
    /// <paramref name="clipsLater"/>: aí só as peças trocam, e os clipes ficam para a próxima chamada sem ele.
    /// É o caso do saque no começo de um golpe (2026-12-11): o golpe vai tocar por cima do parado ou do andar que
    /// estava tocando, e trocar o clipe embaixo desse nome agora cortaria a mistura em curso (o braço pulava um quadro
    /// quando o herói tinha acabado de parar ou de bater). Quem pede sem ele depois é o Game, antes de o parado ou o
    /// andar começar de novo, quando esses nomes não estão tocando e a troca sai de graça.
    /// Barato de chamar a cada quadro: sai cedo se nada mudou.
    /// </summary>
    public void SetSheathed(bool sheathed, bool clipsLater = false)
    {
        if (sheathed != _sheathed)
        {
            _sheathed = sheathed;
            if (_shown) ApplyVisibility(); // sem o inventário ainda: vale na primeira vez que as mãos forem mostradas (Show)
        }
        if (_shown && !clipsLater) UsePosture(_posture, Sheathed);
    }

    /// <summary>
    /// O único lugar que decide o que aparece: cada peça ou na mão, ou nas costas, nunca nas duas. A mão direita só
    /// mostra arma com arma equipada (era do Game, em ApplyWeaponVisuals, e desfaria a guarda a cada inventário).
    /// </summary>
    private void ApplyVisibility()
    {
        var back = Sheathed;
        if (_hand is not null) _hand.Visible = _weaponId is not null && !back;
        if (_leftHand is not null) _leftHand.Visible = _leftHand.Mesh is not null && !back;
        if (_shield is not null) _shield.Visible = _shieldOnArm && !back;
        if (_backRight is not null) _backRight.Visible = back && _backRight.Mesh is not null;
        if (_backLeft is not null) _backLeft.Visible = back && _backLeft.Mesh is not null;
        if (_backShield is not null) _backShield.Visible = back && _backShield.Mesh is not null;
    }

    /// <summary>
    /// Passa para os nós das costas a MESMA malha que está nos nós das mãos (nada é lido de novo) e o encaixe de cada um:
    /// o de pegadas.json, se a chave existe; senão o provisório (ver <see cref="ProvisionalBackWeapon"/>).
    /// </summary>
    private void PlaceOnBack(bool leftIsWeapon)
    {
        if (_backRight is null || _backLeft is null || _backShield is null) return;
        var right = _weaponId is not null && !_bow;
        var (dualRight, dualLeft) = WeaponLooks.BackDualFits;
        (_fitRight, _fitLeft, _fitShield) = (default, default, default);
        _backRight.Mesh = right ? _hand?.Mesh : null;
        if (_backRight.Mesh is not null)
            (_backRight.Transform, _fitRight) = BackWeaponFit(leftIsWeapon ? dualRight : WeaponLooks.BackFit(_weaponId!.Value));
        _backLeft.Mesh = leftIsWeapon && !_bow ? _leftHand?.Mesh : null;
        if (_backLeft.Mesh is not null) (_backLeft.Transform, _fitLeft) = BackWeaponFit(dualLeft);
        _backShield.Mesh = _shieldOnArm && !_bow ? _shield?.Mesh : null;
        if (_backShield.Mesh is not null)
        {
            // 2026-12-11: sem arma guardada junto, o escudo tem o encaixe próprio (mais perto das costas); com arma, vai
            // por fora dela. Sem a chave em pegadas.json, o provisório faz a mesma distinção.
            var alone = _backRight.Mesh is null && _backLeft.Mesh is null;
            var fit = WeaponLooks.BackShieldFit(alone);
            var real = RealBackFit(fit);
            (_backShield.Transform, _fitShield) = (real ?? ProvisionalBackShield(_backFrame, overWeapon: !alone), (fit, real is not null));
        }
    }

    private (Transform3D Fit, (string, bool) Used) BackWeaponFit(string fit)
    {
        var real = RealBackFit(fit);
        return (real ?? ProvisionalBackWeapon(_backFrame, fit, _fileGrip.Basis.Scale.X), (fit, real is not null));
    }

    /// <summary>
    /// O encaixe de verdade (pegadas.json), se a chave existe e está no espaço do osso das costas. Em outro osso não serve
    /// para o nó preso ao <see cref="BackBone"/>: avisa uma vez e fica o provisório.
    /// </summary>
    private Transform3D? RealBackFit(string fit)
    {
        if (WeaponLooks.Grip(fit) is not { } real) return null;
        var bone = WeaponLooks.GripBone(fit);
        if (bone.Length == 0 || bone.EndsWith(BackBone, StringComparison.Ordinal)) return real;
        if (_badBackFits.Add(fit)) GD.PushWarning($"Encaixe {fit}: está no osso {bone}, e a arma guardada fica no {BackBone}. Vale o provisório.");
        return null;
    }

    /// <summary>
    /// Põe por trás dos nomes de sempre (Idle, Walk, Attack, SkillSlash...) os clipes da postura; vazio volta aos de
    /// base. Quem toca os clipes (Play, embalo, rastro, ponto do golpe) continua pedindo pelos nomes de sempre.
    /// Com a arma guardada (<paramref name="city"/>), a camada "Cidade" cobre a postura nos nomes que ela traz (parado,
    /// andar e correr de mãos vazias; o tranco de apanhar e a queda de base, que não seguram um cabo que não está na
    /// mão); golpes, habilidades e buffs continuam os da postura da arma, e a arma já voltou à mão quando eles tocam.
    /// Um nome que aponta para ele mesmo na camada ("Hit": "Hit") quer dizer o clipe de base.
    /// Clipe que o modelo ainda não tem: fica o de base, sem aviso.
    /// </summary>
    private void UsePosture(string posture, bool city)
    {
        if (_anim is null || _shared is null || _own is null || (posture == _posture && city == _cityLayer)) return;
        (_posture, _cityLayer) = (posture, city);
        var playing = _anim.IsPlaying() ? (string)_anim.CurrentAnimation : "";
        var phase = playing != "" && _anim.CurrentAnimationLength > 0 ? _anim.CurrentAnimationPosition / _anim.CurrentAnimationLength : 0;
        var before = playing != "" ? _own.GetAnimation(playing) : null;
        var clips = WeaponLooks.PostureClips(posture);
        if (city && WeaponLooks.PostureClips(WeaponLooks.CityLayer) is { Count: > 0 } layer)
        {
            var merged = new Dictionary<string, string[]>(clips);
            foreach (var (name, sources) in layer) merged[name] = sources;
            clips = merged;
        }
        foreach (var name in _swapped.Union(clips.Keys).ToList())
        {
            if (!_shared.HasAnimation(name)) continue; // o modelo não tem o clipe de base: nada a trocar
            // o primeiro candidato que o modelo tem (o glb sem os clipes novos cai no seguinte, ou no de base)
            var from = clips.TryGetValue(name, out var sources) ? sources.FirstOrDefault(c => _shared.HasAnimation(c)) ?? name : name;
            var clip = _shared.GetAnimation(from);
            if (from != name)
            {
                // o modo de laço é do recurso: com o modo trocado (Idle2H atrás de um nome de uma vez só), vai uma cópia
                var loop = Loops(name);
                if ((clip.LoopMode != Animation.LoopModeEnum.None) != loop)
                {
                    if (!_copies.TryGetValue((from, loop), out var copy))
                    {
                        _copies[(from, loop)] = copy = (Animation)clip.Duplicate();
                        copy.LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
                    }
                    clip = copy;
                }
                _swapped.Add(name);
                _sources[name] = from;
            }
            else
            {
                _swapped.Remove(name);
                _sources.Remove(name);
            }
            if (_own.GetAnimation(name) == clip) continue;
            _own.RemoveAnimation(name);
            _own.AddAnimation(name, clip);
        }
        // o clipe que tocava foi trocado embaixo do nome: toca de novo, no mesmo ponto (do passo, no andar), misturando
        // a partir do clipe de antes (guardado num nome à parte); sem a mistura o braço pulava de pose num quadro.
        // Só se o clipe por trás do nome mudou mesmo: guardar e sacar a arma num modelo sem os clipes de mãos vazias
        // não troca nada no parado de uma mão, e tocar de novo ali só reiniciaria a mistura que estava em curso.
        if (playing != "" && _anim.HasAnimation(playing) && before is not null && _own.GetAnimation(playing) != before)
        {
            if (_own.HasAnimation(SwapFrom)) _own.RemoveAnimation(SwapFrom);
            _own.AddAnimation(SwapFrom, before);
            _anim.Play(SwapFrom, customBlend: 0);
            _anim.Seek(before.Length * phase, true);
            _anim.Play(playing, customBlend: SwapBlend);
            _anim.Seek(_anim.CurrentAnimationLength * phase, true);
        }
    }

    private static bool Loops(string name) => name is "Idle" or "Walk" or "Run";

    /// <summary>Giro do escudo no próprio plano (em volta da normal da face, pelo centro), em graus.</summary>
    private static Transform3D Tilt(float degrees) => new(new Basis(Vector3.Back, Mathf.DegToRad(degrees)), Vector3.Zero);

    /// <summary>
    /// O nome pelo qual o cliente pede o instante do golpe e a janela do rastro (AnimationRules.ImpactFractionOf,
    /// TrailWindow) para o clipe que toca com este nome: o clipe que está de fato por trás dele, sem o sufixo da postura
    /// (Attack2H → Attack, Attack2H2 → Attack2, Buff2H → Buff). Assim o efeito sai quando a arma que se vê acerta,
    /// mesmo com o Golpe Furioso tocando o Attack2H por trás do nome "SkillRage". Fora da postura: o próprio nome.
    /// </summary>
    public string TimingClip(string played)
    {
        if (_posture.Length == 0 || !_sources.TryGetValue(played, out var source)) return played;
        if (source.EndsWith(_posture + "2", StringComparison.Ordinal)) return source[..^(_posture.Length + 1)] + "2";
        return source.EndsWith(_posture, StringComparison.Ordinal) ? source[..^_posture.Length] : source;
    }

    /// <summary>
    /// O clipe que de fato toca por trás deste nome ("Attack" → "AttackDual" com duas armas, "Attack2H" com espadão); fora
    /// de uma postura, ou para um nome que ela não troca, o próprio nome. Só leitura.
    /// </summary>
    public string SourceClip(string played) => _sources.TryGetValue(played, out var source) ? source : played;

    /// <summary>
    /// O nó da arma da mão esquerda (duas armas), só enquanto ele mostra uma arma; nulo com escudo, com a mão vazia ou
    /// num modelo sem o osso. Só leitura.
    /// </summary>
    public MeshInstance3D? LeftWeapon => _leftHand is { Visible: true, Mesh: not null } ? _leftHand : null;

    /// <summary>Rodada 3: o instante próprio do clipe que toca por trás deste nome ("tempos" em aparencia.json), se houver.</summary>
    public ClipTiming? TimingOf(string played) =>
        _posture.Length > 0 && _sources.TryGetValue(played, out var source) ? WeaponLooks.TimingOf(source) : null;

    /// <summary>
    /// Duas armas: o nó da arma da mão esquerda, preso ao osso da mão esquerda. A pegada (pegadas.json, "uma_mao_esquerda")
    /// está no espaço do próprio osso, como a do nó Weapon_* do arquivo na mão direita. Nulo se o modelo não tem o osso.
    /// </summary>
    private MeshInstance3D? MountLeftHand(Node3D model)
    {
        Skeleton3D? skel = null;
        for (Node? n = _hand; n is not null && skel is null; n = n.GetParent()) skel = n as Skeleton3D;
        skel ??= model.FindChild("Skeleton3D", true, false) as Skeleton3D;
        if (skel is null) return null;
        var bone = -1;
        for (var i = 0; i < skel.GetBoneCount() && bone < 0; i++)
            if (skel.GetBoneName(i).EndsWith("LeftHand", StringComparison.Ordinal)) bone = i;
        if (bone < 0) return null;
        var mount = new BoneAttachment3D { Name = "Gear_LeftHand" };
        skel.AddChild(mount);
        mount.BoneName = skel.GetBoneName(bone);
        var weapon = new MeshInstance3D { Name = "Gear_LeftWeapon", Visible = false };
        mount.AddChild(weapon);
        return weapon;
    }

    /// <summary>
    /// Suporte do escudo no antebraço esquerdo, calculado uma vez com o esqueleto em repouso: centro do verso a 55% do
    /// cotovelo ao punho, 5,5 cm para fora do braço, o alto do escudo para o cotovelo e a frente para fora do corpo.
    /// O escudo vem em metros: a escala do esqueleto entra na matriz. Nulo se o modelo não tem os ossos.
    /// </summary>
    private MeshInstance3D? MountShield(Node3D model)
    {
        Skeleton3D? skel = null;
        for (Node? n = _hand; n is not null && skel is null; n = n.GetParent()) skel = n as Skeleton3D;
        skel ??= model.FindChild("Skeleton3D", true, false) as Skeleton3D;
        if (skel is null) return null;
        int Bone(string part)
        {
            for (var i = 0; i < skel.GetBoneCount(); i++)
                if (skel.GetBoneName(i).EndsWith(part, StringComparison.Ordinal)) return i;
            return -1;
        }
        var (fore, hand, armL, armR) = (Bone("LeftForeArm"), Bone("LeftHand"), Bone("LeftArm"), Bone("RightArm"));
        if (fore < 0 || hand < 0 || armL < 0 || armR < 0) return null;
        Vector3 At(int bone) => skel.GetBoneGlobalRest(bone).Origin;
        var (elbow, wrist) = (At(fore), At(hand));
        var axis = (elbow - wrist).Normalized();
        var left = (At(armL) - At(armR)).Normalized();
        // a face gira em volta do antebraço (ShieldRoll): em repouso, para fora do corpo
        var outward = (left - axis * left.Dot(axis)).Normalized().Rotated(axis, Mathf.DegToRad(ShieldRoll));
        var scale = skel.IsInsideTree() ? skel.GlobalTransform.Basis.Scale.X : 1f;
        var place = new Transform3D(new Basis(axis.Cross(outward) / scale, axis / scale, outward / scale),
            elbow.Lerp(wrist, ShieldAlong) + outward * (ShieldGap / scale));
        var mount = new BoneAttachment3D { Name = "Gear_Shield" };
        skel.AddChild(mount);
        mount.BoneName = skel.GetBoneName(fore);
        _shieldMount = skel.GetBoneGlobalRest(fore).AffineInverse() * place;
        var shield = new MeshInstance3D { Name = "Shield", Transform = _shieldMount * Tilt(ShieldTilt), Visible = false };
        mount.AddChild(shield);
        return shield;
    }

    /// <summary>
    /// O que os encaixes provisórios precisam saber do esqueleto em repouso, no espaço dele: onde está o osso das costas,
    /// para que lado ficam a esquerda, o alto e as costas do herói, a escala do herói (os encaixes são dados em metros do
    /// jogo) e a matriz que leva do espaço do esqueleto ao do osso.
    /// </summary>
    private readonly record struct BackFrame(Transform3D ToBone, Vector3 Origin, Vector3 Left, Vector3 Up, Vector3 Back, float Scale);

    /// <summary>
    /// Arma nas costas: um suporte "Gear_Back" preso ao osso <see cref="BackBone"/>, com três nós vazios e escondidos
    /// (Back_Right, Back_Left, Back_Shield) que o <see cref="Show"/> preenche. Nulos se o modelo não tem os ossos: aí
    /// nada se guarda e a arma fica na mão.
    /// </summary>
    private (MeshInstance3D? Right, MeshInstance3D? Left, MeshInstance3D? Shield, BackFrame Frame) MountBack(Node3D model)
    {
        Skeleton3D? skel = null;
        for (Node? n = _hand; n is not null && skel is null; n = n.GetParent()) skel = n as Skeleton3D;
        skel ??= model.FindChild("Skeleton3D", true, false) as Skeleton3D;
        if (skel is null) return default;
        int Bone(string part)
        {
            for (var i = 0; i < skel.GetBoneCount(); i++)
                if (skel.GetBoneName(i).EndsWith(part, StringComparison.Ordinal)) return i;
            return -1;
        }
        var (spine, armL, armR) = (Bone(BackBone), Bone("LeftArm"), Bone("RightArm"));
        if (spine < 0 || armL < 0 || armR < 0) return default;
        Vector3 At(int bone) => skel.GetBoneGlobalRest(bone).Origin;
        var inTree = skel.IsInsideTree();
        var left = (At(armL) - At(armR)).Normalized();
        var worldUp = inTree ? (skel.GlobalTransform.Basis.Inverse() * Vector3.Up).Normalized() : Vector3.Up;
        var up = (worldUp - left * worldUp.Dot(left)).Normalized();
        var frame = new BackFrame(skel.GetBoneGlobalRest(spine).AffineInverse(), At(spine), left, up, up.Cross(left),
            inTree ? skel.GlobalTransform.Basis.Scale.X : 1f);
        var mount = new BoneAttachment3D { Name = "Gear_Back" };
        skel.AddChild(mount);
        mount.BoneName = skel.GetBoneName(spine);
        MeshInstance3D Slot(string name)
        {
            var slot = new MeshInstance3D { Name = name, Visible = false };
            mount.AddChild(slot);
            return slot;
        }
        return (Slot("Back_Right"), Slot("Back_Left"), Slot("Back_Shield"), frame);
    }

    // =====================================================================================================================
    // ENCAIXES PROVISÓRIOS NAS COSTAS (2026-12-10). Valem só enquanto a chave "costas_*" não existe em
    // hero_knight.pegadas.json; os de verdade vêm do gerador do herói (matriz no espaço do osso Spine2) e passam na frente
    // sem mexer aqui. Tudo o que é provisório está neste bloco. Medidas em metros do jogo, com o herói em repouso.
    // Medido no hero_knight.glb (herói de 1,80 m): do osso Spine2 até a pele das costas, 11,9 cm; até a placa das costas
    // da Armadura 1, 20,3 cm. As distâncias abaixo livram a Armadura 1 por 1 a 3 cm (conta feita com as malhas em repouso);
    // sem armadura a arma fica uns 9 a 10 cm afastada da pele. Com escudo, a arma fica entre ele e as costas.
    // =====================================================================================================================

    /// <summary>Inclinação a partir da vertical (graus), lado do ombro do cabo (+1 direito, −1 esquerdo) e distância do osso para trás.</summary>
    private readonly record struct BackGuess(float Degrees, float Side, float Gap);

    private const float BackGripY = -0.40f;     // o meio do cabo no quadro das armas prontas (pegadas.json: meio da mão em y = -0,40)
    private const float BackShoulderOut = 0.17f; // o meio do cabo fica a esta distância do meio das costas, para o lado do ombro
    private const float BackShoulderUp = 0.14f;  // e a esta altura acima do osso Spine2 (um palmo acima do ombro)
    private const float BackShieldDrop = 0.13f;  // o centro do escudo, abaixo do osso Spine2 (o alto dele na altura do pescoço)
    private const float BackShieldGap = 0.26f;   // do osso ao verso do escudo, sem arma por baixo
    private const float BackShieldOverWeapon = 0.375f; // com arma: o escudo por fora dela, com 2 a 5 cm de folga

    private static BackGuess GuessFor(string fit) => fit switch
    {
        "costas_duas_maos" => new(30f, 1f, 0.27f),      // espadão: mais em pé; a guarda é mais grossa
        "costas_haste" => new(20f, 1f, 0.275f),         // lança: quase em pé (tem 2,2 m; a ponta fica a 20 a 30 cm do chão)
        "costas_dual_esquerda" => new(40f, -1f, 0.29f), // a segunda do X: cabo no ombro esquerdo, 3 cm por fora da primeira
        _ => new(40f, 1f, 0.26f),                       // costas_uma_mao, costas_dual_direita e nome sem linha
    };

    /// <summary>
    /// PROVISÓRIO. Arma em diagonal nas costas: o meio do cabo acima do ombro, a ponta descendo para o quadril do outro
    /// lado, a lâmina deitada contra as costas (o lado fino da arma, o X do quadro dela, aponta para trás).
    /// <paramref name="weaponScale"/> = quanto vale, no esqueleto, uma unidade do quadro das armas (a escala do nó da mão).
    /// </summary>
    private static Transform3D ProvisionalBackWeapon(BackFrame f, string fit, float weaponScale)
    {
        var g = GuessFor(fit);
        var angle = Mathf.DegToRad(g.Degrees);
        var tip = (-f.Up * Mathf.Cos(angle) + f.Left * (g.Side * Mathf.Sin(angle))).Normalized();
        var grip = f.Origin - f.Left * (g.Side * BackShoulderOut / f.Scale) + f.Up * (BackShoulderUp / f.Scale) + f.Back * (g.Gap / f.Scale);
        var basis = new Basis(f.Back * weaponScale, tip * weaponScale, f.Back.Cross(tip) * weaponScale);
        return f.ToBone * new Transform3D(basis, grip - tip * (weaponScale * BackGripY));
    }

    /// <summary>
    /// PROVISÓRIO. Escudo em pé no meio da parte de cima das costas, a face para fora. O escudo vem em metros (o quadro
    /// dos escudos, não o das armas): a escala do herói entra na matriz, como no braço.
    /// </summary>
    private static Transform3D ProvisionalBackShield(BackFrame f, bool overWeapon)
    {
        var gap = overWeapon ? BackShieldOverWeapon : BackShieldGap;
        var basis = new Basis(f.Up.Cross(f.Back) / f.Scale, f.Up / f.Scale, f.Back / f.Scale);
        return f.ToBone * new Transform3D(basis, f.Origin - f.Up * (BackShieldDrop / f.Scale) + f.Back * (gap / f.Scale));
    }
}

public partial class Game
{
    // Arma e escudo do herói (só o modelo do cavaleiro; as outras classes seguem com a arma do arquivo).
    private HeroGearView? _gear;

    /// <summary>O nome que dá o instante do golpe e o rastro do clipe que toca (ver HeroGearView.TimingClip).</summary>
    private string TimingClip(string played) => _gear?.TimingClip(played) ?? played;

    /// <summary>
    /// Fração do clipe que toca com este nome em que a arma acerta: a própria do clipe de postura, se a tabela der
    /// (rodada 3: o Empalar com haste estoca em outro instante), senão a regra compartilhada pelo nome de base.
    /// </summary>
    private double ImpactFraction(string played) =>
        _gear?.TimingOf(played)?.Impact ?? AnimationRules.ImpactFractionOf(TimingClip(played));

    /// <summary>
    /// Quanto depois do começo do golpe a arma acerta: a conta é a da regra compartilhada (AnimationRules.ImpactDelay),
    /// com o ponto do golpe do clipe de base. Se a tabela der o ponto próprio do clipe de postura, a regra recebe a duração
    /// equivalente (a que, com o ponto de sempre, cai no mesmo instante), para a conta e a guarda da velocidade ficarem só nela.
    /// </summary>
    private double ImpactDelay(string played, double length, float speed) => _gear?.TimingOf(played)?.Impact is { } own
        ? AnimationRules.ImpactDelay(length * own / AnimationRules.ImpactFraction, speed)
        : AnimationRules.ImpactDelay(length, speed, TimingClip(played));

    /// <summary>Trecho do rastro do clipe que toca com este nome: o próprio do clipe de postura, senão o do nome de base.</summary>
    private (float From, float To) TrailFor(string played) => _gear?.TimingOf(played)?.Trail ?? TrailWindow(TimingClip(played));

    /// <summary>A arma do modelo aparece só com arma equipada; o modelo da arma, o escudo e a postura vêm do equipado.
    /// Os modelos dos outros itens da mochila começam a ser lidos em segundo plano.
    /// No cavaleiro quem mostra e esconde a arma é o HeroGearView (mão ou costas); nas outras classes, como antes.</summary>
    private void ApplyWeaponVisuals()
    {
        var weapon = _inventoryWindow.EquippedIn(Items.Slots.Weapon);
        if (_gear is null)
        {
            if (_sword is not null) _sword.Visible = weapon is not null;
            return;
        }
        // o inventário chegou antes do primeiro passo do herói: a arma já nasce no lugar certo (mão ou costas)
        if (!_sheathSeen && SheathInTown) UpdateSheath(InTown, 0);
        _gear.Show(weapon?.TemplateId, _inventoryWindow.EquippedIn(Items.Slots.Shield)?.TemplateId);
        WeaponLooks.Preload(_inventoryWindow.Data.Items.Select(i => i.TemplateId)); // a próxima troca não engasga
    }

    /// <summary>
    /// Arma nas costas dentro da cidade (Diretor, 2026-12-10), como no original. A chave, lida uma vez (o mesmo jeito de
    /// Game.NewLorencia): <c>MU_ARMA_COSTAS=0</c> no ambiente, ou <c>-- --sem-arma-nas-costas</c>, e a arma fica sempre
    /// na mão, como antes. Só aparência, só o próprio herói; o arco não se guarda.
    /// </summary>
    public static bool SheathInTown { get; } =
        !(OS.GetCmdlineUserArgs().Contains("--sem-arma-nas-costas") || OS.GetEnvironment("MU_ARMA_COSTAS") == "0");

    private const double SheathSettle = 0.25; // a "cidade" só muda depois deste tempo seguido no valor novo
    private const float SheathJump = 2f;      // o corpo mudou mais que isto num quadro (m): chegou de outro jeito que não andando
    private bool _sheathTown;                 // a cidade, estável
    private bool _sheathSeen;                 // já houve a primeira avaliação neste mapa
    private double _sheathFor = -1;           // há quanto tempo o sinal está no valor novo; negativo = não está
    private Vector2 _sheathAt;                // onde o corpo estava na última avaliação
    private bool _sheathKept;                 // dentro da cidade, a arma ficou na mão depois do golpe porque a luta continua
    private double _sheathClipAge;            // há quanto tempo começou o último clipe que não é golpe (parado, andar, correr)

    /// <summary>
    /// A luta continua (2026-12-11): há alvo vivo (o ataque automático vai bater de novo, ou o herói está indo atrás
    /// dele), ou o botão da habilidade está apertado, ou uma habilidade espera o herói chegar ao alcance. Só serve para
    /// NÃO guardar entre dois golpes seguidos dentro da cidade; nunca saca nada.
    /// </summary>
    private bool SheathEngaged => _attackTarget is { Alive: true } || _pvpTarget is { Dead: false } || _skillHeld || _pendingSkill >= 0;

    /// <summary>
    /// Guarda a arma nas costas na cidade e devolve à mão fora dela. <paramref name="town"/> é o mesmo sinal do andar e
    /// correr (InTown), lido uma vez por quadro pelo TickMovement.
    /// Regra: guardada = cidade estável, nenhuma ação tocando e nenhuma luta em curso com a arma já na mão.
    /// A borda da cidade é feita de retângulos, e quem anda rente trocaria a cada passo: a "cidade" só muda depois de
    /// <see cref="SheathSettle"/> segundos seguidos no valor novo. Sem essa espera na primeira avaliação do mapa e quando
    /// o corpo aparece em outro lugar (teleporte; a volta à vida é vista antes, em <see cref="SheathBeforeClip"/>).
    /// No começo de um golpe quem saca é o PlayAction, na hora, antes de o rastro olhar para a arma (só as peças: os
    /// clipes de parado e andar ficam como estão até o golpe sair). Quando o golpe dá lugar ao parado ou ao andar, quem
    /// decide é o <see cref="SheathBeforeClip"/>, antes de o clipe começar: guarda, ou deixa na mão se a luta continua.
    /// Aqui fica o resto: a borda da cidade, e guardar quando a luta acaba com o herói parado ou andando — esse só
    /// depois de o clipe em curso ter <see cref="SheathSettle"/> segundos, para a troca não cortar a mistura da entrada dele.
    /// </summary>
    private void UpdateSheath(bool town, double delta)
    {
        if (_gear is null || !SheathInTown) return;
        var here = Flat(_player.GlobalPosition);
        if (!_sheathSeen || here.DistanceTo(_sheathAt) > SheathJump) (_sheathTown, _sheathFor, _sheathKept) = (town, -1, false);
        else if (town == _sheathTown) _sheathFor = -1;
        else
        {
            _sheathFor = _sheathFor < 0 ? 0 : _sheathFor + delta; // conta a partir do quadro em que o valor novo foi visto
            if (_sheathFor >= SheathSettle - 1e-6) (_sheathTown, _sheathFor) = (town, -1);
        }
        (_sheathSeen, _sheathAt) = (true, here);
        _sheathClipAge += delta;
        var action = _anim is not null && _anim.IsPlaying() && AnimationRules.IsAction(_anim.CurrentAnimation);
        if (!_sheathTown || (_sheathKept && !action && !SheathEngaged && _sheathClipAge >= SheathSettle - 1e-6)) _sheathKept = false;
        // com um golpe tocando só as peças importam (estão na mão); os clipes de parado e andar esperam o golpe sair
        _gear.SetSheathed(_sheathTown && !action && !_sheathKept, clipsLater: action);
    }

    /// <summary>
    /// Chamado pelo Play logo antes de um clipe que não é golpe começar (parado, andar, correr, a queda, o tranco).
    /// Saindo de um golpe (ou voltando à vida), é aqui que a arma vai para o lugar dela ANTES de o clipe começar: nenhum
    /// dos clipes que a camada de mãos vazias troca está tocando, então a troca sai de graça, e o clipe novo mistura a
    /// partir do fim do golpe. Um quadro depois (pelo UpdateSheath) a troca pegaria o parado já tocando e cortaria essa
    /// mistura: o braço pularia do fim do golpe para a pose de parado.
    /// Dentro da cidade: guarda — a não ser que a luta continue (<see cref="SheathEngaged"/>): aí a arma fica na mão e
    /// o parado e o andar passam a ser os da arma, até a luta acabar. Sem isso, entre dois golpes seguidos a arma ia às
    /// costas e voltava. Fora da cidade: os clipes da arma (o saque de dentro da cidade tinha deixado os de mãos vazias).
    /// Com o parado ou o andar já tocando não mexe em nada: aí quem cuida é o UpdateSheath, no tempo dele.
    /// </summary>
    private void SheathBeforeClip(string name)
    {
        if (_gear is null || !SheathInTown || _anim is null) return;
        _sheathClipAge = 0;
        if (!_sheathSeen || name == "Hit") return; // o tranco de apanhar não guarda nem saca
        var current = _anim.IsPlaying() ? (string)_anim.CurrentAnimation : "";
        if (current.Length > 0 && current != "Death" && !AnimationRules.IsAction(current)) return;
        if (name == "Death")
        {
            // cai com o que tem na mão, nos clipes da arma; guardada, cai como está (a queda de base)
            if (!_gear.SheathAsked) _gear.SetSheathed(false);
            return;
        }
        // voltou à vida em outro lugar (o UpdateSheath não roda com o herói caído): vale a cidade de onde ele está agora
        var here = Flat(_player.GlobalPosition);
        if (here.DistanceTo(_sheathAt) > SheathJump) (_sheathTown, _sheathFor, _sheathAt) = (InTown, -1, here);
        _sheathKept = _sheathTown && !_gear.SheathAsked && SheathEngaged;
        _gear.SetSheathed(_sheathTown && !_sheathKept);
    }
}
