using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Janela do Inventário (teclas V ou I) — Era 1 só monta a moldura: os 12 espaços de
/// equipamento em volta do personagem, a grade 8×8 e a linha de Zen. Itens de verdade
/// (tamanhos 1×1 a 2×4, arrastar, equipar, soltar no chão) entram na Era 2.
/// </summary>
public sealed class InventoryWindow : GameWindow
{
    public const int GridColumns = 8;
    public const int GridRows = 8;
    private const float Cell = 34;

    // Posições dos espaços de equipamento (x, y, largura, altura) em volta da silhueta.
    private static readonly (string Name, float X, float Y, float W, float H)[] EquipmentSlots =
    {
        ("Pet", 0, 0, 44, 44),
        ("Elmo", 116, 0, 44, 44),
        ("Asas", 184, 0, 92, 44),
        ("Arma", 0, 52, 44, 88),
        ("Colar", 70, 52, 36, 36),
        ("Armadura", 116, 52, 44, 64),
        ("Escudo", 232, 52, 44, 88),
        ("Anel", 70, 124, 36, 36),
        ("Calça", 116, 124, 44, 44),
        ("Anel", 170, 124, 36, 36),
        ("Luvas", 0, 148, 44, 44),
        ("Botas", 232, 148, 44, 44),
    };

    private readonly Label _zen;

    public InventoryWindow(Vector2 position) : base("Inventário", new Vector2(300, 556), position)
    {
        foreach (var (name, x, y, w, h) in EquipmentSlots)
        {
            var slot = new Panel { Position = new Vector2(x, y), Size = new Vector2(w, h), MouseFilter = Control.MouseFilterEnum.Pass, TooltipText = name };
            slot.AddThemeStyleboxOverride("panel", UiStyle.Slot(highlighted: true));
            var label = UiStyle.Label(name, 9, UiStyle.TextDim);
            label.Size = new Vector2(w, h);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            slot.AddChild(label);
            Body.AddChild(slot);
        }

        const float gridTop = 204;
        var grid = new Panel { Position = new Vector2(0, gridTop), Size = new Vector2(GridColumns * Cell, GridRows * Cell), MouseFilter = Control.MouseFilterEnum.Pass };
        grid.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        Body.AddChild(grid);
        for (var row = 0; row < GridRows; row++)
        for (var col = 0; col < GridColumns; col++)
        {
            var cell = new Panel { Position = new Vector2(col * Cell, row * Cell), Size = new Vector2(Cell, Cell), MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = (row + col) % 2 == 0 ? new Color(0.05f, 0.045f, 0.04f) : new Color(0.065f, 0.058f, 0.05f),
                BorderColor = new Color(UiStyle.GoldDim, 0.35f),
                BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            grid.AddChild(cell);
        }

        _zen = UiStyle.Label("Zen: —", 15, UiStyle.Gold, outline: true);
        _zen.Position = new Vector2(0, gridTop + GridRows * Cell + 8);
        Body.AddChild(_zen);

        var note = UiStyle.Label("itens na Era 2", 11, UiStyle.TextDim);
        note.Position = new Vector2(190, gridTop + GridRows * Cell + 11);
        Body.AddChild(note);
    }

    public void SetZen(long zen) => _zen.Text = $"Zen: {zen.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))}";
}
