namespace MuClassicEvolution.Server.Network;

/// <summary>Configuração da camada de rede (seção "Network" do appsettings).</summary>
public sealed class NetworkOptions
{
    public const string SectionName = "Network";

    public int Port { get; set; } = 55901;

    /// <summary>Versão do protocolo anunciada/exigida no handshake (ver Documentation/PROTOCOL.md).</summary>
    public ushort ProtocolVersion { get; set; } = 1;
}
