namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Decisão #134: "Criar conta" e a identidade do servidor que não muda a cada vez que liga.</summary>
public class AccountMessageTests134
{
    [Fact]
    public void RegisterAccount_UsesItsOwnOpcodes_AndTheLoginRequestFormat()
    {
        Assert.Equal(1192, (int)GameOpcode.RegisterAccountRequest);
        Assert.Equal(1193, (int)GameOpcode.RegisterAccountResponse);
        Assert.Equal(("Heroi", "segredo1"), LoginRequestMessage.Read(LoginRequestMessage.Write("Heroi", "segredo1")));
    }

    [Fact]
    public void RegisterAccountResponse_RoundTrip()
    {
        Assert.Equal((true, "Conta criada."), RegisterAccountResponseMessage.Read(RegisterAccountResponseMessage.Write(true, "Conta criada.")));
        Assert.Equal((false, "Já existe uma conta com esse usuário."),
            RegisterAccountResponseMessage.Read(RegisterAccountResponseMessage.Write(false, "Já existe uma conta com esse usuário.")));
    }

    [Fact]
    public void Identity_IsCreatedOnce_ThenLoadedFromTheFile()
    {
        var folder = Path.Combine(Path.GetTempPath(), "mu134_" + Guid.NewGuid().ToString("N"));
        var keyFile = Path.Combine(folder, "server_identity.key");
        try
        {
            var first = ServerIdentity.LoadOrCreate(keyFile);
            var second = ServerIdentity.LoadOrCreate(keyFile);

            Assert.Equal(first.PublicKey.GetEncoded(), second.PublicKey.GetEncoded());
            Assert.Equal(Convert.ToHexString(first.PublicKey.GetEncoded()), File.ReadAllText(Path.Combine(folder, "server_identity.pub")));

            // A chave lida do arquivo assina de verdade: o aperto de mão confere com a chave pública gravada.
            var transcript = new byte[] { 1, 2, 3, 4 };
            Assert.True(ServerIdentity.VerifyHandshake(first.PublicKey, transcript, second.SignHandshake(transcript)));
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Identity_WithADamagedFile_IsCreatedAgain()
    {
        var folder = Path.Combine(Path.GetTempPath(), "mu134_" + Guid.NewGuid().ToString("N"));
        var keyFile = Path.Combine(folder, "server_identity.key");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(keyFile, "isto não é uma chave");

            var created = ServerIdentity.LoadOrCreate(keyFile);
            var loaded = ServerIdentity.LoadOrCreate(keyFile);

            Assert.Equal(created.PublicKey.GetEncoded(), loaded.PublicKey.GetEncoded());
            Assert.Equal(64, File.ReadAllText(keyFile).Length); // 32 bytes em hexadecimal
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void EphemeralIdentities_AreDifferentEachTime() =>
        Assert.NotEqual(ServerIdentity.CreateEphemeralForDevelopment().PublicKey.GetEncoded(), ServerIdentity.CreateEphemeralForDevelopment().PublicKey.GetEncoded());
}
