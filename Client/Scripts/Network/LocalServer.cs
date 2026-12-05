using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using Godot;

namespace MUClassicEvolution.Client.Network;

/// <summary>
/// Decisão #134: liga o servidor do jogo nesta máquina quando ele está desligado, pra abrir o jogo ser
/// um clique só. Só existe quando o jogo roda de dentro da pasta do projeto (a pasta <c>Server</c> ao lado
/// da <c>Client</c>); num jogo exportado não há o que ligar. O servidor que esta janela ligou é desligado
/// quando ela fecha — assim a próxima abertura sempre usa o código mais novo.
/// </summary>
public static class LocalServer
{
    public const string Host = "127.0.0.1";
    public const int Port = 55901;

    private const string HostProject = "MuClassicEvolution.Server.Host";
    private static Process? _process;
    private static string _lastLines = "";

    /// <summary>Pasta do projeto do servidor, ou nulo se o jogo não está rodando de dentro da pasta do projeto.</summary>
    public static string? ProjectDir
    {
        get
        {
            var client = ProjectSettings.GlobalizePath("res://");
            var dir = Path.GetFullPath(Path.Combine(client, "..", "Server", "src", HostProject));
            return File.Exists(Path.Combine(dir, HostProject + ".csproj")) ? dir : null;
        }
    }

    public static bool Available => ProjectDir is not null;

    /// <summary>Onde fica o registro do servidor ligado por esta janela (pra olhar quando algo dá errado).</summary>
    public static string LogFile => ProjectSettings.GlobalizePath("user://servidor_local.log");

    /// <summary>Tem alguém atendendo na porta do jogo?</summary>
    public static async Task<bool> IsListeningAsync(string host = Host, int port = Port, int timeoutMs = 500)
    {
        try
        {
            using var probe = new TcpClient();
            var connect = probe.ConnectAsync(host, port);
            return await Task.WhenAny(connect, Task.Delay(timeoutMs)) == connect && probe.Connected;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Compila (rápido quando nada mudou) e liga o servidor, esperando ele atender. <paramref name="say"/> recebe
    /// o que está acontecendo, pra tela mostrar.
    /// </summary>
    public static async Task<(bool Ok, string Message)> StartAsync(Action<string> say)
    {
        if (ProjectDir is not { } dir) return (false, "O servidor não está nesta máquina.");
        if (await IsListeningAsync()) return (true, "Servidor ligado.");

        try
        {
            say("Preparando o servidor (na primeira vez demora um pouco)...");
            var build = await RunAsync("dotnet", $"build \"{Path.Combine(dir, HostProject + ".csproj")}\" -v q -nologo", dir);
            var exe = Path.Combine(dir, "bin", "Debug", "net10.0", HostProject + ".exe");
            if (!File.Exists(exe))
                return (false, build.ExitCode == 0 ? "Não achei o servidor compilado." : "Não consegui compilar o servidor:\n" + Tail(build.Output));
            // Compilação falhou mas existe uma versão anterior (ex.: outro servidor aberto segurando os arquivos): usa a anterior.

            say("Ligando o servidor...");
            var info = new ProcessStartInfo(exe)
            {
                WorkingDirectory = Path.GetDirectoryName(exe)!,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            info.Environment["DOTNET_ENVIRONMENT"] = "Development";

            File.WriteAllText(LogFile, "");
            _lastLines = "";
            var process = new Process { StartInfo = info, EnableRaisingEvents = true };
            process.OutputDataReceived += (_, e) => Log(e.Data);
            process.ErrorDataReceived += (_, e) => Log(e.Data);
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            _process = process;
            AppDomain.CurrentDomain.ProcessExit += (_, _) => Stop();

            for (var i = 0; i < 180; i++) // até 90 s: a primeira vez cria as tabelas do banco
            {
                if (await IsListeningAsync()) return (true, "Servidor ligado.");
                if (process.HasExited)
                {
                    _process = null;
                    return (false, "O servidor fechou ao ligar (o banco de dados PostgreSQL está ligado?):\n" + Tail(_lastLines));
                }
                await Task.Delay(500);
            }

            return (false, "O servidor demorou demais pra ligar. Veja " + LogFile);
        }
        catch (Exception e)
        {
            return (false, "Não consegui ligar o servidor: " + e.Message);
        }
    }

    /// <summary>Desliga o servidor que esta janela ligou (se ligou algum).</summary>
    public static void Stop()
    {
        var process = _process;
        _process = null;
        if (process is null) return;
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch (Exception)
        {
            // já fechou
        }
    }

    /// <summary>
    /// Pendura na raiz da árvore um nó que desliga o servidor quando o jogo fecha (a raiz sobrevive às trocas de cena).
    /// </summary>
    public static void StopWhenTheGameCloses(SceneTree tree)
    {
        if (tree.Root.HasNode("LocalServerGuard")) return;
        tree.Root.CallDeferred(Node.MethodName.AddChild, new LocalServerGuard { Name = "LocalServerGuard" });
    }

    private static void Log(string? line)
    {
        if (line is null) return;
        try
        {
            lock (typeof(LocalServer))
            {
                File.AppendAllText(LogFile, line + "\n");
                _lastLines = (_lastLines + line + "\n");
                if (_lastLines.Length > 4000) _lastLines = _lastLines[^4000..];
            }
        }
        catch (Exception)
        {
            // registro é só ajuda; não pode derrubar o jogo
        }
    }

    private static string Tail(string text)
    {
        var lines = text.Trim().Split('\n');
        return string.Join("\n", lines[Math.Max(0, lines.Length - 4)..]);
    }

    private static async Task<(int ExitCode, string Output)> RunAsync(string file, string arguments, string workingDirectory)
    {
        var info = new ProcessStartInfo(file, arguments)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await error);
    }
}
