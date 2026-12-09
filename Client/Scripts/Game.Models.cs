using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client;

/// <summary>
/// Abertura dos modelos 3D (.glb) de monstros e NPCs. Rodada 167.
/// </summary>
public partial class Game
{
    // Modelos lidos direto do arquivo nesta execução (null = a cena importada serve). Um por caminho: os monstros
    // iguais dividem malha, textura e animações, como dividem na cena importada.
    private static readonly Dictionary<string, PackedScene?> ModelsReadFromFile = new();

    /// <summary>
    /// Abre um modelo .glb. O normal é a cena que o editor do Godot importou (<c>.godot/imported</c>). Só que o jogo
    /// aberto pelos .bat não importa nada: um .glb regravado continuava aparecendo na versão velha (com as animações
    /// velhas) até alguém abrir o editor. Por isso, quando o .glb é mais novo que a cena importada dele, ou ainda não
    /// foi importado, o arquivo é lido direto. No jogo exportado o .glb de origem não existe e vale a cena importada.
    /// Devolve null quando não há modelo nenhum.
    /// </summary>
    internal static Node3D? LoadModelScene(string path)
    {
        if (!ModelsReadFromFile.TryGetValue(path, out var fromFile))
        {
            fromFile = ImportedSceneIsStale(path) ? ReadModelFile(path) : null;
            ModelsReadFromFile[path] = fromFile;
            if (fromFile is not null) GD.Print($"Modelo lido direto do arquivo (a importação do editor está mais velha ou não existe): {path}");
        }
        if (fromFile is not null) return fromFile.Instantiate<Node3D>();
        return ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path).Instantiate<Node3D>() : null;
    }

    /// <summary>O .glb existe em disco e a cena importada dele não existe ou é mais velha que ele.</summary>
    internal static bool ImportedSceneIsStale(string path)
    {
        if (!Godot.FileAccess.FileExists(path)) return false; // jogo exportado: só existe a cena importada
        var import = new ConfigFile();
        if (import.Load(path + ".import") != Error.Ok) return true;
        var imported = import.GetValue("remap", "path", "").AsString();
        if (imported == "" || !Godot.FileAccess.FileExists(imported)) return true;
        return Godot.FileAccess.GetModifiedTime(path) > Godot.FileAccess.GetModifiedTime(imported);
    }

    /// <summary>Lê o .glb e guarda como cena, pra ser instanciada quantas vezes for preciso.</summary>
    private static PackedScene? ReadModelFile(string path)
    {
        var document = new GltfDocument();
        var state = new GltfState();
        if (document.AppendFromFile(ProjectSettings.GlobalizePath(path), state) != Error.Ok) return null;
        if (document.GenerateScene(state) is not Node3D root) return null;
        var scene = new PackedScene();
        var packed = scene.Pack(root) == Error.Ok;
        root.Free();
        return packed ? scene : null;
    }
}
