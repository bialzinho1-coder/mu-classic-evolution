namespace MuClassicEvolution.Server.Network;

/// <summary>Configuração da camada de rede (seção "Network" do appsettings).</summary>
public sealed class NetworkOptions
{
    public const string SectionName = "Network";

    public int Port { get; set; } = 55901;

    /// <summary>Versão do protocolo anunciada/exigida no handshake (ver Documentation/PROTOCOL.md).</summary>
    public ushort ProtocolVersion { get; set; } = 1;

    /// <summary>
    /// Decisão #134: guarda a identidade do servidor em <see cref="ServerIdentity.DefaultKeyFile"/> (em vez de criar
    /// uma nova a cada vez que liga), pra o cliente da mesma máquina poder conferir e entrar. Ligado no ambiente de
    /// desenvolvimento; os testes continuam com identidade descartável.
    /// </summary>
    public bool PersistIdentity { get; set; }
}
