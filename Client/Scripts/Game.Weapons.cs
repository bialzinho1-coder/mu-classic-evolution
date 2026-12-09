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

    private readonly MeshInstance3D? _hand;
    private readonly Mesh? _fileMesh;
    private readonly Transform3D _fileGrip = Transform3D.Identity;
    private readonly AnimationPlayer? _anim;
    private readonly AnimationLibrary? _shared, _own;
    private readonly MeshInstance3D? _shield;
    private readonly MeshInstance3D? _leftHand; // duas armas (2026-12-09): a arma na mão esquerda
    private readonly HashSet<string> _swapped = new();
    private readonly Dictionary<string, string> _sources = new(); // nome de sempre -> clipe que toca por trás dele
    // rodada 3: cópias dos clipes de origem com o modo de laço trocado; o recurso da biblioteca compartilhada (o dos
    // outros jogadores) nunca é mexido
    private readonly Dictionary<(string, bool), Animation> _copies = new();
    private Transform3D _shieldMount = Transform3D.Identity; // encaixe do escudo sem a inclinação no plano
    private string _posture = "";
    private bool _shown;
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
            _leftHand.Visible = _leftHand.Mesh is not null;
        }
        UsePosture(leftWeapon is not null && weaponId is { } right && DualWieldRules.IsWeapon(right) ? WeaponLooks.DualPosture
            : mesh is not null && look is { } p ? p.Posture : "");

        if (_shield is not null)
        {
            var path = shieldId is { } s && leftWeapon is null ? WeaponLooks.ShieldModelFor(s) : null;
            _shield.Mesh = path is null ? null : WeaponLooks.MeshOf(path);
            // a visão não mostra o que a regra proíbe: arma de duas mãos não vai com escudo (o servidor recusa; o offline não confere)
            _shield.Visible = _shield.Mesh is not null && !(weaponId is { } two && ItemCatalog.IsTwoHanded(two));
            _shield.Transform = _shieldMount * Tilt(shieldId is { } t ? WeaponLooks.ShieldTiltFor(t) ?? ShieldTilt : ShieldTilt);
        }
    }

    /// <summary>
    /// Põe por trás dos nomes de sempre (Idle, Walk, Attack, SkillSlash...) os clipes da postura; vazio volta aos de
    /// base. Quem toca os clipes (Play, embalo, rastro, ponto do golpe) continua pedindo pelos nomes de sempre.
    /// </summary>
    private void UsePosture(string posture)
    {
        if (_anim is null || _shared is null || _own is null || posture == _posture) return;
        _posture = posture;
        var playing = _anim.IsPlaying() ? (string)_anim.CurrentAnimation : "";
        var phase = playing != "" && _anim.CurrentAnimationLength > 0 ? _anim.CurrentAnimationPosition / _anim.CurrentAnimationLength : 0;
        var before = playing != "" ? _own.GetAnimation(playing) : null;
        var clips = WeaponLooks.PostureClips(posture);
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
        // a partir do clipe de antes (guardado num nome à parte); sem a mistura o braço pulava de pose num quadro
        if (playing != "" && _anim.HasAnimation(playing) && before is not null)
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
    /// Os modelos dos outros itens da mochila começam a ser lidos em segundo plano.</summary>
    private void ApplyWeaponVisuals()
    {
        var weapon = _inventoryWindow.EquippedIn(Items.Slots.Weapon);
        if (_sword is not null) _sword.Visible = weapon is not null;
        _gear?.Show(weapon?.TemplateId, _inventoryWindow.EquippedIn(Items.Slots.Shield)?.TemplateId);
        if (_gear is not null) WeaponLooks.Preload(_inventoryWindow.Data.Items.Select(i => i.TemplateId)); // a próxima troca não engasga
    }
}
