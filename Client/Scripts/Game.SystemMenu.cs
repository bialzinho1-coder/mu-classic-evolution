using System;
using Godot;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Menu do jogo (Diretor, 2026-12-09: "selecionar o personagem sem sair do jogo, como no MU"). Esc sem janela aberta
/// (ou o botão "Menu" do canto) abre; "Selecionar personagem" conta 5 s — só na tela, como no original, e dá pra
/// cancelar — e então pede ao servidor pra sair do mundo (1194): a conexão continua, vem a lista de personagens e
/// abre a tela de escolha. O servidor não decide nada por essa contagem: sair pelo menu vale o mesmo que fechar o jogo.
/// Offline não há tela de escolha (o offline entra direto do início): a opção fica escondida.
/// </summary>
public partial class Game
{
    private const double LeaveCountdownSeconds = 5;

    private SystemMenuWindow _systemMenu = null!;
    private double _leaveCountdown = -1; // < 0: sem contagem
    private int _leaveSecondShown;
    private bool _leavingWorld; // pedido já enviado: a cena não manda mais nada

    private void BuildSystemMenu()
    {
        var screen = GetViewport().GetVisibleRect().Size;
        _systemMenu = new SystemMenuWindow(new Vector2(screen.X / 2 - SystemMenuWindow.Width / 2, screen.Y / 2 - 140), Online);
        _systemMenu.SelectCharacterPressed += StartLeaveCountdown;
        _systemMenu.CancelPressed += () => CancelLeaveCountdown(closeMenu: false);
        _systemMenu.ResumePressed += () => CancelLeaveCountdown(closeMenu: true);
        _systemMenu.Closed += () => CancelLeaveCountdown(closeMenu: false);
        _hud.AddWindow(_systemMenu);

        // Um botão "Menu" logo acima do "Opções" do canto (sem mexer no resto da barra).
        if (GetNodeOrNull<CanvasLayer>("Hud")?.FindChild("OptionsButton", true, false) is Button options && options.GetParent() is Control parent)
        {
            var menu = UiStyle.Button("Menu", 13);
            menu.Name = "SystemMenuButton";
            menu.TooltipText = "Menu do jogo (Esc)";
            menu.AnchorLeft = menu.AnchorRight = menu.AnchorTop = menu.AnchorBottom = 1f;
            menu.OffsetLeft = options.OffsetLeft; menu.OffsetRight = options.OffsetRight;
            menu.OffsetTop = -104; menu.OffsetBottom = -72; // acima do contador de quadros (que fica em -66…-46)
            menu.Pressed += OpenSystemMenu;
            parent.AddChild(menu);
        }
    }

    /// <summary>Alguma janela, item preso ao mouse ou o mapa está aberto? Esc fecha isso antes de abrir o menu.</summary>
    private bool AnythingOpenForEscape()
    {
        if (_inventoryWindow.Held is not null || _vaultWindow.Held is not null || _worldMap.Visible) return true;
        if (GetNodeOrNull<CanvasLayer>("Hud")?.FindChild("Windows", true, false) is not Control windows) return false;
        foreach (var child in windows.GetChildren())
            if (child is Control { Visible: true } window && window != _systemMenu.Root) return true;
        return false;
    }

    /// <summary>Esc: com o menu aberto, fecha (e cancela a contagem); devolve falso se o menu não estava aberto.</summary>
    private bool EscapeSystemMenu()
    {
        if (!_systemMenu.Visible) return false;
        CancelLeaveCountdown(closeMenu: true);
        return true;
    }

    private void OpenSystemMenu()
    {
        if (_leavingWorld) return;
        if (!_systemMenu.Visible) _systemMenu.Toggle();
        _systemMenu.ShowChoices();
    }

    private void StartLeaveCountdown()
    {
        if (!Online || _leavingWorld || _leaveCountdown >= 0) return;
        _leaveCountdown = LeaveCountdownSeconds;
        _leaveSecondShown = (int)LeaveCountdownSeconds;
        _systemMenu.ShowCountdown(_leaveSecondShown);
        _hud.Log($"Voltando à seleção de personagem em {_leaveSecondShown}...", UiStyle.Gold);
    }

    private void CancelLeaveCountdown(bool closeMenu)
    {
        if (_leavingWorld) return;
        if (_leaveCountdown >= 0) _hud.Log("Seleção de personagem cancelada.", UiStyle.TextDim);
        _leaveCountdown = -1;
        _systemMenu.ShowChoices();
        if (closeMenu && _systemMenu.Visible) _systemMenu.Toggle();
    }

    private void TickSystemMenu(double delta)
    {
        if (_leaveCountdown < 0 || _leavingWorld) return;
        _leaveCountdown -= delta;
        var second = (int)Math.Ceiling(_leaveCountdown);
        if (second < _leaveSecondShown && second > 0)
        {
            _leaveSecondShown = second;
            _systemMenu.ShowCountdown(second);
            _hud.Log($"{second}...", UiStyle.Gold);
        }
        if (_leaveCountdown <= 0) _ = LeaveToCharacterSelectAsync();
    }

    /// <summary>
    /// Revisão de QA (2026-12-09): a saída está em voo (1194 enviado, 1195 não chegou). Estático porque a cena pode ser
    /// recriada no meio; enquanto vale, troca de mapa nenhuma recarrega a cena (a saída prevalece).
    /// </summary>
    private static bool _leaveInFlight;

    /// <summary>Contando ou saindo: viagem, portão e entrada em evento pedidos pelo cliente esperam (devolve verdadeiro e avisa).</summary>
    private bool MapChangeBlocked()
    {
        if (_leaveCountdown < 0 && !_leaveInFlight) return false;
        _hud.Log("Saindo para a seleção de personagem — cancele no menu (Esc) pra viajar.", UiStyle.TextDim);
        return true;
    }

    /// <summary>
    /// Chamado pela troca de mapa (<see cref="ChangeMap"/>). Com a saída em voo, a troca é ignorada (devolve verdadeiro).
    /// Na contagem, a troca que veio do servidor (renascer, convocação, evento) cancela a contagem com aviso na cena nova.
    /// </summary>
    private bool LeaveAbsorbsMapChange(ref string arrivalMessage)
    {
        if (_leaveInFlight) return true;
        if (_leaveCountdown >= 0)
        {
            _leaveCountdown = -1;
            arrivalMessage += " Seleção de personagem cancelada: você mudou de mapa.";
        }
        return false;
    }

    private async System.Threading.Tasks.Task LeaveToCharacterSelectAsync()
    {
        if (_leavingWorld || _leaveInFlight || GameSession.Connection is not { } connection) return;
        // A troca de cena usa a árvore guardada aqui, não este nó: se a cena for recriada no meio, a ida pra seleção acontece igual.
        var tree = GetTree();
        _leavingWorld = true;
        _leaveInFlight = true;
        _leaveCountdown = -1;
        _systemMenu.ShowLeaving();
        try
        {
            var (success, message, characters) = await connection.SendLeaveWorldAsync();
            // Saiu agora, ou o servidor diz que já estava fora (rede de segurança): de todo jeito, fora do mundo.
            if (characters.Count > 0)
            {
                if (!success) GD.PrintErr($"Selecionar personagem: o servidor já tinha largado o personagem ({message}).");
                GameSession.Characters = characters;
                ForgetCharacterState();
                tree.ChangeSceneToFile("res://Scenes/CharacterSelect.tscn");
                return;
            }
            BackToLogin(tree, success ? "A conta não tem personagens." : message);
        }
        catch (Exception e)
        {
            // A conexão caiu no meio: o servidor já largou o personagem (fim da conexão).
            BackToLogin(tree, $"A conexão com o servidor caiu ({e.Message}).");
        }
    }

    /// <summary>Sem lista pra escolher: avisa na tela (se a cena ainda existe) e volta ao início depois de um instante.</summary>
    private void BackToLogin(SceneTree tree, string reason)
    {
        GD.PrintErr($"Selecionar personagem: {reason}");
        GameSession.Connection?.Dispose();
        GameSession.Connection = null;
        ForgetCharacterState();
        if (IsInstanceValid(this) && IsInsideTree()) _hud.ShowBanner(reason + "\nVoltando ao início...");
        tree.CreateTimer(2.5).Timeout += () => tree.ChangeSceneToFile("res://Scenes/Login.tscn");
    }

    /// <summary>O que a cena guarda entre um mapa e outro (estático) não pode passar pro próximo personagem.</summary>
    private static void ForgetCharacterState()
    {
        _hostileGuilds = new System.Collections.Generic.HashSet<string>();
        _warEnemy = "";
        _arrivalMessage = null;
        _offlineArrival = null;
        _csArena = null;
        _csNeedsBake = false;
        _ccDanger = null;
        _leaveInFlight = false;
        _rememberedSkill = null; // a habilidade ativa é do personagem que saiu
        GameSession.ActiveCharacterName = "";
        (GameSession.MapId, GameSession.MapName, GameSession.PositionX, GameSession.PositionY) = (0, "", 0, 0);
    }

    /// <summary>A janela do menu: as escolhas, ou a contagem com "Cancelar".</summary>
    private sealed class SystemMenuWindow : GameWindow
    {
        public const float Width = 300;

        private readonly Button _select;
        private readonly Button _resume;
        private readonly Button _cancel;
        private readonly Label _countdown;
        private readonly bool _online;

        public event Action? SelectCharacterPressed;
        public event Action? ResumePressed;
        public event Action? CancelPressed;
        public event Action? Closed;

        public SystemMenuWindow(Vector2 position, bool online) : base("Menu", new Vector2(Width, 200), position)
        {
            const float inner = Width - 24;
            _online = online;
            _select = UiStyle.Button("Selecionar personagem", 15);
            _select.Name = "SelectCharacterButton";
            _select.Position = new Vector2(0, 10);
            _select.Size = new Vector2(inner, 40);
            _select.Visible = online; // offline não há tela de escolha
            _select.Pressed += () => SelectCharacterPressed?.Invoke();
            Body.AddChild(_select);

            _resume = UiStyle.Button("Voltar ao jogo", 15);
            _resume.Name = "ResumeButton";
            _resume.Position = new Vector2(0, online ? 62 : 10);
            _resume.Size = new Vector2(inner, 40);
            _resume.Pressed += () => ResumePressed?.Invoke();
            Body.AddChild(_resume);

            _countdown = UiStyle.Label("", 17, UiStyle.Gold, outline: true);
            _countdown.Name = "Countdown";
            _countdown.Position = new Vector2(0, 14);
            _countdown.Size = new Vector2(inner, 40);
            _countdown.HorizontalAlignment = HorizontalAlignment.Center;
            _countdown.Visible = false;
            Body.AddChild(_countdown);

            _cancel = UiStyle.Button("Cancelar", 15);
            _cancel.Name = "CancelButton";
            _cancel.Position = new Vector2(0, 62);
            _cancel.Size = new Vector2(inner, 40);
            _cancel.Visible = false;
            _cancel.Pressed += () => CancelPressed?.Invoke();
            Body.AddChild(_cancel);
        }

        public void ShowChoices() => Show(choices: true, "");

        public void ShowCountdown(int seconds) => Show(choices: false, $"Saindo em {seconds}...");

        public void ShowLeaving()
        {
            Show(choices: false, "Saindo...");
            _cancel.Disabled = true;
        }

        private void Show(bool choices, string text)
        {
            _select.Visible = choices && _online;
            _resume.Visible = choices;
            _countdown.Visible = !choices;
            _countdown.Text = text;
            _cancel.Visible = !choices;
            _cancel.Disabled = false;
        }

        protected override void OnClosed() => Closed?.Invoke();
    }
}
