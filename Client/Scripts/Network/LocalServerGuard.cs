using Godot;

namespace MUClassicEvolution.Client.Network;

/// <summary>Decisão #134: fica na raiz da árvore e desliga o servidor que esta janela ligou quando o jogo fecha.</summary>
public partial class LocalServerGuard : Node
{
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest || what == NotificationPredelete) LocalServer.Stop();
    }

    public override void _ExitTree() => LocalServer.Stop();
}
