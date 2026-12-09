using System;
using System.Collections.Generic;
using Godot;
using MuClassicEvolution.Server.Persistence;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// O chão (decisão #63): o desenho de cada entrada (item ou pilha de Zen) e a coleta pela barra de espaço.
/// Drop de Zen (Diretor, 2026-12-09): "pegar com barra de espaço"; o clique continua valendo. O servidor decide tudo
/// (alcance, reserva, divisão na party): a tecla só escolhe o alvo e usa o mesmo pedido de pegar do clique.
/// </summary>
public partial class Game
{
    /// <summary>
    /// Até onde a barra de espaço procura (m): mais longe que o alcance de coleta, o herói anda até lá e pega. Igual ao
    /// alcance de habilidade do servidor (70 unidades = 8,4 m), para a pilha de um monstro morto no limite entrar.
    /// </summary>
    private const float SpacePickUpReach = 8.4f;
    /// <summary>Segurando a tecla, um pedido por vez e no mínimo este intervalo entre um alvo e o próximo (s).</summary>
    private const double SpacePickUpGap = 0.25;
    /// <summary>Entrada que o servidor recusou (mochila cheia, longe) fica fora da barra de espaço por este tempo (s).</summary>
    private const double SpacePickUpRefusedFor = 3.0;
    /// <summary>Recusa por reserva de outro: fica de fora o tempo da reserva inteira (15 s, #63) — a tecla vai para a próxima.</summary>
    private const double SpacePickUpReservedFor = 15.0;
    private double _spacePickUpTimer;
    /// <summary>Até quando (no <c>_clock</c>) cada entrada recusada fica fora da barra de espaço.</summary>
    private readonly Dictionary<Guid, double> _pickUpRefused = new();

    /// <summary>Recusa que veio do servidor: reservada a outro fica de fora até o fim da reserva; o resto, por 3 s.</summary>
    private void RefusePickUp(Guid groundId, string message)
    {
        if (_pickUpRefused.Count > 256) // pilhas que já sumiram: não acumula
            foreach (var old in new List<Guid>(_pickUpRefused.Keys))
                if (!_groundViews.ContainsKey(old)) _pickUpRefused.Remove(old);
        _pickUpRefused[groundId] = _clock + (message.Contains("reservado") ? SpacePickUpReservedFor : SpacePickUpRefusedFor);
    }

    private void TickSpacePickUp(double delta)
    {
        _spacePickUpTimer -= delta;
        if (_spacePickUpTimer > 0 || !Input.IsKeyPressed(Key.Space)) return;
        if (_dead || _hud.ChatOpen || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) return;
        if (_pickupInFlight || _pickupTarget is not null) return;
        _spacePickUpTimer = SpacePickUpGap;

        var here = Flat(_player.GlobalPosition);
        GroundItemView? nearest = null;
        var best = SpacePickUpReach;
        foreach (var view in _groundViews.Values)
        {
            if (_pickUpRefused.TryGetValue(view.GroundId, out var until) && _clock < until) continue;
            var distance = here.DistanceTo(Flat(view.Position));
            if (distance > best) continue;
            (best, nearest) = (distance, view);
        }
        if (nearest is null) return;

        // O mesmo caminho do clique: perto, pega na hora (no próximo passo de movimento); um pouco longe, anda e pega.
        _pvpTarget = null;
        _pickupTarget = nearest;
        _attackTarget = null;
        _moveTarget = null;
    }

    /// <summary>
    /// Entrada no chão (decisão #63): item com ícone de pé girando devagar + nome colorido (verde = Excelente); pilha de
    /// Zen (modelo -1) com as moedas do cenário de Lorencia e a quantia em dourado. Clicável — o herói anda até ela e pega.
    /// </summary>
    private sealed class GroundItemView
    {
        private const string CoinsModel = "res://Assets/Environment/Lorencia/Props/lor_moedas.glb";
        /// <summary>O modelo tem 0,84 m × 0,41 m (arca do cenário); a pilha do chão fica com ~0,5 m × 0,25 m.</summary>
        private const float CoinsScale = 0.6f;
        private static PackedScene? _coins;

        private readonly StaticBody3D _root;
        private readonly Sprite3D? _icon;
        private double _time;

        public Guid GroundId { get; }
        public bool IsZen { get; }
        public long ZenAmount { get; }
        public Vector3 Position => _root.GlobalPosition;

        public GroundItemView(Game game, GroundItemData item, Vector3 position)
        {
            GroundId = item.GroundId;
            IsZen = item.TemplateId == ItemCatalog.ZenTemplateId;
            ZenAmount = IsZen ? item.Quantity : 0;
            // Decisão #133: só o clique enxerga o item — antes era um bloco sólido de 0,9 m e o herói batia nele e corria sem sair do lugar.
            _root = new StaticBody3D { Name = $"Ground_{item.Name}", CollisionLayer = ClickLayer, CollisionMask = 0 };
            _root.SetMeta("ground_item", item.GroundId.ToString());
            _root.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.9f, 0.6f, 0.9f) }, Position = new Vector3(0, 0.3f, 0) });

            if (IsZen)
            {
                _coins ??= ResourceLoader.Exists(CoinsModel) ? GD.Load<PackedScene>(CoinsModel) : null;
                if (_coins?.Instantiate() is Node3D coins)
                {
                    coins.Scale = Vector3.One * CoinsScale;
                    coins.RotationDegrees = new Vector3(0, (float)(item.GroundId.GetHashCode() % 360), 0); // pilhas vizinhas não ficam iguais
                    _root.AddChild(coins);
                }
                else // sem o modelo: um disco dourado pequeno
                    _root.AddChild(new MeshInstance3D
                    {
                        Mesh = new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.22f, Height = 0.12f }, Position = new Vector3(0, 0.06f, 0),
                        MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.8f, 0.25f), Metallic = 0.8f, Roughness = 0.35f },
                    });
                _root.AddChild(new Label3D
                {
                    Text = item.Name, Position = new Vector3(0, 0.75f, 0),
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 36, OutlineSize = 8, Modulate = UiStyle.Gold, NoDepthTest = true,
                });
                game.AddChild(_root);
                _root.GlobalPosition = position;
                return;
            }

            _icon = new Sprite3D
            {
                Texture = ItemVisuals.Icon(item.ItemSlot, item.TemplateId), Position = new Vector3(0, 0.45f, 0),
                PixelSize = 0.8f / Math.Max(1, Math.Max(ItemVisuals.Icon(item.ItemSlot, item.TemplateId)?.GetWidth() ?? 1, ItemVisuals.Icon(item.ItemSlot, item.TemplateId)?.GetHeight() ?? 1)), // ~0,8 m no maior lado
                Billboard = BaseMaterial3D.BillboardModeEnum.FixedY, Shaded = false, AlphaCut = SpriteBase3D.AlphaCutMode.Discard,
            };
            _root.AddChild(_icon);
            _root.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.32f, BottomRadius = 0.32f, Height = 0.02f },
                Position = new Vector3(0, 0.02f, 0),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = item.IsExcellent ? new Color(0.3f, 1f, 0.3f, 0.35f) : new Color(1f, 0.85f, 0.4f, 0.3f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            });
            var label = new Label3D
            {
                Text = ItemVisuals.DisplayName(item.Name, item.IsExcellent, item.UpgradeLevel), Position = new Vector3(0, 1.05f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 36, OutlineSize = 8,
                Modulate = JewelRules.IsJewel(item.TemplateId) ? ItemVisuals.JewelName : ItemVisuals.NameColor(item.IsExcellent, item.UpgradeLevel), NoDepthTest = true,
            };
            _root.AddChild(label);

            game.AddChild(_root);
            _root.GlobalPosition = position;
        }

        public void Tick(double delta)
        {
            if (_icon is null) return;
            _time += delta;
            _icon.Position = new Vector3(0, 0.45f + 0.06f * Mathf.Sin((float)_time * 2.5f), 0);
        }

        public void Free() => _root.QueueFree();
    }
}
