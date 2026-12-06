using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MUClassicEvolution.Client.Ui;

public enum MarkerKind
{
    Hero,
    Party,
    Player,
    Monster,
    Npc,
    /// <summary>Saída do mapa (portão para outro mapa); Name = o destino.</summary>
    Gate,
    /// <summary>Saída para um mapa que ainda não abriu.</summary>
    GateClosed,
    /// <summary>Área de caça: só o nome dos monstros, no mapa grande (uma linha por monstro).</summary>
    Area,
}

/// <summary>Um ponto no mapa (decisão #75). X/Y em unidades lógicas; Facing = pra onde o herói olha no plano lógico ((sen, cos) em (x, y)).</summary>
public readonly record struct MapMarker(float X, float Y, MarkerKind Kind, string Name = "", float Facing = 0);

/// <summary>
/// Minimapa (decisão #75, Era 6d): canto superior direito, norte pra cima, mostrando ~160 unidades
/// (19 m) em volta do herói sobre a foto de cima do mapa; embaixo, o nome do mapa e as coordenadas,
/// como no MU. O mapa inteiro (Tab/M) é o <see cref="WorldMapOverlay"/>.
/// </summary>
public sealed partial class Minimap : Control
{
    public const float SizePx = 176;
    private const float ViewRadius = 160; // unidades lógicas mostradas pra cada lado

    private readonly Texture2D? _texture;
    private readonly Label _caption;
    private readonly Font _font = ThemeDB.FallbackFont;

    /// <summary>
    /// Decisão #117: como os eixos lógicos (x, y) aparecem na tela (direita, baixo) — com a câmera diagonal o minimapa e o
    /// mapa grande giram junto, como no original. O Game atualiza a cada quadro.
    /// </summary>
    public static Transform2D View { get; set; } = Transform2D.Identity;

    /// <summary>Direção na tela de um ângulo no plano lógico.</summary>
    internal static Vector2 ScreenDir(float facing) => View.BasisXform(new Vector2(Mathf.Sin(facing), Mathf.Cos(facing))).Normalized();
    private readonly Func<List<MapMarker>> _markers;

    public Minimap(Texture2D? texture, Func<List<MapMarker>> markers)
    {
        (_texture, _markers) = (texture, markers);
        Name = "Minimap";
        MouseFilter = MouseFilterEnum.Ignore;
        AnchorLeft = AnchorRight = 1f;
        OffsetLeft = -SizePx - 14; OffsetRight = -14; OffsetTop = 12; OffsetBottom = 12 + SizePx;
        ClipContents = true;
        _caption = UiStyle.Label("", 12, UiStyle.Gold, outline: true);
        _caption.Name = "MinimapCaption";
        _caption.HorizontalAlignment = HorizontalAlignment.Center;
        _caption.Position = new Vector2(0, SizePx + 2);
        _caption.Size = new Vector2(SizePx, 16);
    }

    /// <summary>Legenda fica fora da área recortada do minimapa — quem cria põe no mesmo pai.</summary>
    public Label Caption => _caption;

    /// <summary>Quando esconder (a mochila abre no mesmo canto — decisão #76).</summary>
    public Func<bool>? HideWhen { get; set; }

    public override void _Process(double delta)
    {
        var hidden = HideWhen?.Invoke() == true;
        Visible = !hidden;
        _caption.Visible = !hidden;
        if (hidden) return;
        var hero = _markers().Find(m => m.Kind == MarkerKind.Hero);
        _caption.Text = $"{Game.CurrentMapName} ({(int)hero.X}, {(int)hero.Y})";
        _caption.GlobalPosition = GlobalPosition + new Vector2(0, SizePx + 2);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = new Vector2(SizePx, SizePx);
        DrawRect(new Rect2(Vector2.Zero, size), new Color(0.04f, 0.035f, 0.03f, 0.9f));
        var markers = _markers();
        var hero = markers.Find(m => m.Kind == MarkerKind.Hero);
        var scale = SizePx / (ViewRadius * 2); // pixels do minimapa por unidade lógica
        var center = new Vector2(SizePx / 2, SizePx / 2);
        Vector2 ToScreen(float x, float y) => View.BasisXform(new Vector2(x - hero.X, y - hero.Y)) * scale + center;

        if (_texture is not null)
        {
            // Decisão #117: a foto é desenhada no plano lógico e girada com a câmera (um pedaço maior, pra cobrir os cantos).
            var pxPerUnit = _texture.GetWidth() / (float)Game.CurrentMapSize;
            var r = ViewRadius * 1.5f;
            DrawSetTransformMatrix(new Transform2D(View.X * scale, View.Y * scale, center - View.BasisXform(new Vector2(hero.X, hero.Y)) * scale));
            DrawTextureRectRegion(_texture, new Rect2(hero.X - r, hero.Y - r, r * 2, r * 2), new Rect2((hero.X - r) * pxPerUnit, (hero.Y - r) * pxPerUnit, r * 2 * pxPerUnit, r * 2 * pxPerUnit));
            DrawSetTransformMatrix(Transform2D.Identity);
        }

        foreach (var m in markers)
        {
            if (m.Kind is MarkerKind.Hero or MarkerKind.Area) continue;
            var p = ToScreen(m.X, m.Y);
            if (m.Kind is MarkerKind.Gate or MarkerKind.GateClosed)
            {
                DrawGateOnMinimap(p, center, m);
                continue;
            }
            if (p.X < -4 || p.Y < -4 || p.X > SizePx + 4 || p.Y > SizePx + 4) continue;
            DrawMarker(this, p, m, 1f);
        }
        DrawHero(this, center, ScreenDir(hero.Facing), 1f);
        DrawRect(new Rect2(Vector2.Zero, size), UiStyle.Gold, filled: false, width: 2);
    }

    /// <summary>
    /// A saída do mapa no minimapa: dentro da vista é um losango com o nome; fora dela vira uma seta na borda apontando
    /// o rumo, com o nome do destino, para o jogador saber para que lado andar (pedido do Diretor, #167).
    /// </summary>
    private void DrawGateOnMinimap(Vector2 p, Vector2 center, MapMarker m)
    {
        const float inset = 12;
        var color = ColorOf(m.Kind);
        var label = m.Kind == MarkerKind.GateClosed ? $"{m.Name} (fechado)" : m.Name;
        var width = _font.GetStringSize(label, HorizontalAlignment.Left, -1, 10).X;
        var inside = p.X >= inset && p.Y >= inset && p.X <= SizePx - inset && p.Y <= SizePx - inset;
        Vector2 text;
        if (inside)
        {
            DrawMarker(this, p, m, 1f);
            text = p + new Vector2(-width / 2, 16);
        }
        else
        {
            var d = p - center;
            var reach = SizePx / 2 - inset;
            var at = center + d * (reach / Mathf.Max(Mathf.Abs(d.X), Mathf.Abs(d.Y)));
            var dir = d.Normalized();
            var side = new Vector2(-dir.Y, dir.X);
            DrawColoredPolygon([at + dir * 9, at - dir * 4 + side * 6.5f, at - dir * 4 - side * 6.5f], new Color(0, 0, 0, 0.85f));
            DrawColoredPolygon([at + dir * 7, at - dir * 2.5f + side * 4.5f, at - dir * 2.5f - side * 4.5f], color);
            text = at - dir * 16 + new Vector2(-width / 2, 4);
        }
        text = new Vector2(Mathf.Clamp(text.X, 3, SizePx - width - 3), Mathf.Clamp(text.Y, 11, SizePx - 4));
        DrawStringOutline(_font, text, label, HorizontalAlignment.Left, -1, 10, 4, new Color(0, 0, 0, 0.9f));
        DrawString(_font, text, label, HorizontalAlignment.Left, -1, 10, color);
    }

    internal static Color ColorOf(MarkerKind kind) => kind switch
    {
        MarkerKind.Gate => new Color(0.45f, 0.75f, 1f),
        MarkerKind.GateClosed => new Color(0.85f, 0.5f, 0.42f),
        MarkerKind.Area => new Color(1f, 0.62f, 0.55f),
        MarkerKind.Party => new Color(0.35f, 0.7f, 1f),
        MarkerKind.Player => new Color(0.95f, 0.95f, 0.9f),
        MarkerKind.Monster => new Color(0.95f, 0.25f, 0.2f),
        MarkerKind.Npc => new Color(1f, 0.85f, 0.3f),
        _ => Colors.White,
    };

    internal static void DrawMarker(CanvasItem canvas, Vector2 p, MapMarker m, float zoom)
    {
        if (m.Kind is MarkerKind.Gate or MarkerKind.GateClosed) // losango, para não confundir com NPC ou monstro
        {
            var (o, i) = (6.5f * zoom, 5f * zoom);
            canvas.DrawColoredPolygon([p + new Vector2(0, -o), p + new Vector2(o, 0), p + new Vector2(0, o), p + new Vector2(-o, 0)], new Color(0, 0, 0, 0.85f));
            canvas.DrawColoredPolygon([p + new Vector2(0, -i), p + new Vector2(i, 0), p + new Vector2(0, i), p + new Vector2(-i, 0)], ColorOf(m.Kind));
            return;
        }
        var radius = (m.Kind is MarkerKind.Party or MarkerKind.Player ? 3.5f : 3f) * zoom;
        canvas.DrawCircle(p, radius + 1.2f, new Color(0, 0, 0, 0.8f));
        canvas.DrawCircle(p, radius, ColorOf(m.Kind));
    }

    /// <summary>Seta branca apontando pra onde o herói olha (direção já na tela).</summary>
    internal static void DrawHero(CanvasItem canvas, Vector2 p, Vector2 dir, float zoom)
    {
        var side = new Vector2(-dir.Y, dir.X);
        var tip = p + dir * 7 * zoom;
        var a = p - dir * 4 * zoom + side * 4.5f * zoom;
        var b = p - dir * 4 * zoom - side * 4.5f * zoom;
        canvas.DrawColoredPolygon([tip, a, b], new Color(0, 0, 0, 0.85f));
        canvas.DrawColoredPolygon([p + dir * 5.5f * zoom, p - dir * 2.8f * zoom + side * 3.2f * zoom, p - dir * 2.8f * zoom - side * 3.2f * zoom], Colors.White);
    }
}

/// <summary>Mapa inteiro por cima da tela (Tab ou M), com os pontos e os nomes dos NPCs (decisão #75).</summary>
public sealed partial class WorldMapOverlay : Control
{
    private const float MapPx = 620;
    private readonly Texture2D? _texture;
    private readonly Func<List<MapMarker>> _markers;
    private readonly Font _font;

    public WorldMapOverlay(Texture2D? texture, Func<List<MapMarker>> markers)
    {
        (_texture, _markers) = (texture, markers);
        Name = "WorldMap";
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        _font = ThemeDB.FallbackFont;
    }

    public override void _Process(double delta)
    {
        if (Visible) QueueRedraw();
    }

    public override void _Draw()
    {
        var view = GetViewportRect().Size;
        // Cabe entre o topo e a barra de baixo (~130 px) com espaço pro título.
        var mapPx = Mathf.Min(MapPx, view.Y - 190);
        var origin = new Vector2((view.X - mapPx) / 2, 44);
        // Decisão #117: o mapa gira com a câmera (diagonal: vira um losango, como no original) e cabe no quadro.
        var size = (float)Game.CurrentMapSize;
        var half = new Vector2(size / 2, size / 2);
        var corners = new[] { new Vector2(0, 0), new Vector2(size, 0), new Vector2(size, size), new Vector2(0, size) };
        var extent = 1f;
        foreach (var c in corners)
        {
            var s = Minimap.View.BasisXform(c - half);
            extent = Mathf.Max(extent, Mathf.Max(Mathf.Abs(s.X), Mathf.Abs(s.Y)));
        }
        var scale = mapPx / 2 / extent;
        var mid = origin + new Vector2(mapPx / 2, mapPx / 2);
        Vector2 ToScreen(float x, float y) => mid + Minimap.View.BasisXform(new Vector2(x, y) - half) * scale;
        DrawRect(new Rect2(origin - new Vector2(6, 30), new Vector2(mapPx + 12, mapPx + 36)), new Color(0.04f, 0.035f, 0.03f, 0.85f));
        if (_texture is not null)
        {
            DrawSetTransformMatrix(new Transform2D(Minimap.View.X * scale, Minimap.View.Y * scale, mid - Minimap.View.BasisXform(half) * scale));
            DrawTextureRect(_texture, new Rect2(0, 0, size, size), false, new Color(1, 1, 1, 0.92f));
            DrawSetTransformMatrix(Transform2D.Identity);
        }
        var outline = corners.Select(c => ToScreen(c.X, c.Y)).ToList();
        outline.Add(outline[0]);
        DrawPolyline(outline.ToArray(), UiStyle.Gold, 2);
        DrawString(_font, origin + new Vector2(0, -10), $"{Game.CurrentMapName}  —  Tab ou M fecha", HorizontalAlignment.Left, -1, 16, UiStyle.Gold);

        var markers = _markers();
        var labels = new List<Rect2>();
        // Primeiro todos os pontos (monstros por baixo, saídas por cima); depois os nomes, que ficam por cima dos pontos.
        foreach (var m in markers.OrderBy(m => m.Kind == MarkerKind.Monster ? 0 : m.Kind is MarkerKind.Gate or MarkerKind.GateClosed ? 2 : 1))
            if (m.Kind is not (MarkerKind.Hero or MarkerKind.Area)) Minimap.DrawMarker(this, ToScreen(m.X, m.Y), m, m.Kind == MarkerKind.Monster ? 1f : 1.3f);
        // Os nomes das saídas e das áreas de caça ficam no lugar; os dos NPCs é que se ajeitam em volta.
        foreach (var m in markers.OrderBy(m => m.Kind is MarkerKind.Gate or MarkerKind.GateClosed ? 0 : m.Kind == MarkerKind.Area ? 1 : 2))
        {
            if (m.Kind is MarkerKind.Hero or MarkerKind.Monster or MarkerKind.Player || m.Name == "") continue;
            var p = ToScreen(m.X, m.Y);
            var big = m.Kind is MarkerKind.Gate or MarkerKind.GateClosed or MarkerKind.Area;
            var fontSize = big ? 13 : 11;
            var text = m.Kind switch
            {
                MarkerKind.Gate => $"Saída: {m.Name}",
                MarkerKind.GateClosed => $"{m.Name} (fechado)",
                _ => m.Name,
            };
            var top = m.Kind == MarkerKind.Area ? -8f : 9f;
            foreach (var line in text.Split('\n'))
            {
                // Nomes perto um do outro (os NPCs da praça) vão descendo pra não se sobrepor.
                var width = _font.GetStringSize(line, HorizontalAlignment.Left, -1, fontSize).X;
                var rect = new Rect2(p + new Vector2(-width / 2, top), new Vector2(width, fontSize + 1));
                rect.Position = new Vector2(Mathf.Clamp(rect.Position.X, origin.X, origin.X + mapPx - width), rect.Position.Y);
                for (var tries = 0; tries < 8 && labels.Exists(r => r.Intersects(rect)); tries++) rect.Position += new Vector2(0, fontSize + 1);
                labels.Add(rect);
                if (big) DrawStringOutline(_font, rect.Position + new Vector2(0, fontSize - 1), line, HorizontalAlignment.Left, -1, fontSize, 5, new Color(0, 0, 0, 0.9f));
                DrawString(_font, rect.Position + new Vector2(0, fontSize - 1), line, HorizontalAlignment.Left, -1, fontSize, Minimap.ColorOf(m.Kind));
                top += fontSize + 1;
            }
        }
        var hero = markers.Find(m => m.Kind == MarkerKind.Hero);
        Minimap.DrawHero(this, ToScreen(hero.X, hero.Y), Minimap.ScreenDir(hero.Facing), 1.5f);
    }
}
