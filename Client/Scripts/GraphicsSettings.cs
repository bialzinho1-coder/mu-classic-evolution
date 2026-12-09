using System;
using Godot;

namespace MUClassicEvolution.Client;

/// <summary>Nível de qualidade dos gráficos que o jogador escolhe na janela de Opções.</summary>
public enum GraphicsQuality
{
    Low,
    Medium,
    High,
    Ultra,
}

/// <summary>
/// O que cada nível liga. Nenhum nível troca modelo ou textura: muda só como a cena é desenhada
/// (tamanho da imagem, suavização das bordas, sombras e efeitos de luz).
/// </summary>
public sealed record GraphicsLevel(
    string Name,
    string Summary,
    float RenderScale,
    Viewport.Msaa Msaa,
    Viewport.ScreenSpaceAAEnum ScreenAa,
    float ShadowDistance,
    DirectionalLight3D.ShadowMode ShadowSplits,
    int ShadowAtlas,
    RenderingServer.ShadowQuality ShadowFilter,
    bool Ssao,
    RenderingServer.EnvironmentSsaoQuality SsaoQuality,
    bool SsaoHalfSize,
    bool Ssil,
    bool Glow,
    float LodThreshold);

/// <summary>
/// Opções de gráfico do jogo: os quatro níveis (Baixo, Médio, Alto, Ultra), tela cheia, sincronia vertical,
/// limite de quadros e o contador de quadros. Valem na hora, sem reiniciar, e ficam salvas neste computador
/// (user://graficos.cfg), não na conta. O nível "Alto" é o jogo como era antes desta tela, mais a suavização das bordas.
/// </summary>
public static class GraphicsSettings
{
    public static readonly GraphicsLevel[] Levels =
    {
        new("Baixo", "Para máquina fraca: a cena é desenhada a 67% e ampliada, sombra curta e simples, sem efeitos de luz.",
            0.67f, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Disabled,
            30f, DirectionalLight3D.ShadowMode.Orthogonal, 2048, RenderingServer.ShadowQuality.Hard,
            false, RenderingServer.EnvironmentSsaoQuality.VeryLow, true, false, false, 4f),
        new("Médio", "A cena é desenhada a 85% e ampliada, sombra média e suavização leve das bordas.",
            0.85f, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Fxaa,
            45f, DirectionalLight3D.ShadowMode.Parallel2Splits, 2048, RenderingServer.ShadowQuality.SoftHigh,
            false, RenderingServer.EnvironmentSsaoQuality.Low, true, false, false, 2f),
        new("Alto", "Imagem cheia, sombra suave, sombreado nos cantos e bordas suavizadas.",
            1f, Viewport.Msaa.Msaa4X, Viewport.ScreenSpaceAAEnum.Disabled,
            60f, DirectionalLight3D.ShadowMode.Parallel4Splits, 4096, RenderingServer.ShadowQuality.SoftHigh,
            true, RenderingServer.EnvironmentSsaoQuality.Medium, true, false, false, 1f),
        new("Ultra", "Para máquina forte: sombra mais nítida e mais longe, brilho, luz rebatida e suavização máxima.",
            1f, Viewport.Msaa.Msaa8X, Viewport.ScreenSpaceAAEnum.Disabled,
            90f, DirectionalLight3D.ShadowMode.Parallel4Splits, 8192, RenderingServer.ShadowQuality.SoftHigh,
            true, RenderingServer.EnvironmentSsaoQuality.High, false, true, true, 1f),
    };

    /// <summary>Limites de quadros por segundo oferecidos; 0 = sem limite.</summary>
    public static readonly int[] FpsLimits = { 30, 60, 120, 0 };

    private const string Section = "graficos";
    private static bool _loaded;

    public static GraphicsQuality Quality { get; set; } = GraphicsQuality.High;
    public static bool Fullscreen { get; set; }
    public static bool VSync { get; set; } = true;
    public static int FpsLimit { get; set; }
    public static bool ShowFps { get; set; }

    public static GraphicsLevel Level => Levels[(int)Quality];

    // MU_GRAFICOS_ARQUIVO troca o arquivo: é o que os testes usam para não mexer nas opções de quem joga nesta máquina.
    private static string FilePath => OS.GetEnvironment("MU_GRAFICOS_ARQUIVO") is { Length: > 0 } path ? path : "user://graficos.cfg";

    /// <summary>Nível de partida, pela placa de vídeo: dedicada = Alto, integrada = Médio, o resto = Baixo. Nunca Ultra sozinho.</summary>
    public static GraphicsQuality Suggested() => RenderingServer.GetVideoAdapterType() switch
    {
        RenderingDevice.DeviceType.DiscreteGpu => GraphicsQuality.High,
        RenderingDevice.DeviceType.IntegratedGpu => GraphicsQuality.Medium,
        _ => GraphicsQuality.Low,
    };

    /// <summary>Lê as opções salvas (uma vez). Sem arquivo, ou com valor inválido nele, fica o padrão daquele campo.</summary>
    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        Quality = Suggested();
        var file = new ConfigFile();
        if (file.Load(FilePath) != Error.Ok) return;
        var quality = ReadInt(file, "qualidade", (int)Quality);
        if (quality >= 0 && quality < Levels.Length) Quality = (GraphicsQuality)quality;
        Fullscreen = ReadBool(file, "tela_cheia", false);
        VSync = ReadBool(file, "sincronia_vertical", true);
        var limit = ReadInt(file, "limite_de_quadros", 0);
        FpsLimit = Array.IndexOf(FpsLimits, limit) >= 0 ? limit : 0;
        ShowFps = ReadBool(file, "mostrar_quadros", false);
    }

    // Arquivo mexido à mão: valor do tipo errado ("false" entre aspas, por exemplo) não vale; fica o padrão.
    private static bool ReadBool(ConfigFile file, string key, bool fallback) =>
        file.GetValue(Section, key, fallback) is { VariantType: Variant.Type.Bool } value ? value.AsBool() : fallback;

    private static int ReadInt(ConfigFile file, string key, int fallback) =>
        file.GetValue(Section, key, fallback) is { VariantType: Variant.Type.Int } value ? value.AsInt32() : fallback;

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue(Section, "qualidade", (int)Quality);
        file.SetValue(Section, "tela_cheia", Fullscreen);
        file.SetValue(Section, "sincronia_vertical", VSync);
        file.SetValue(Section, "limite_de_quadros", FpsLimit);
        file.SetValue(Section, "mostrar_quadros", ShowFps);
        if (file.Save(FilePath) != Error.Ok) GD.PushWarning($"Não consegui salvar as opções de gráfico em {FilePath}.");
    }

    /// <summary>
    /// Põe as opções em vigor: na janela e na tela inteira do jogo (valem para todas as cenas) e, dentro de
    /// <paramref name="scene"/>, no ambiente e no sol que ela tiver. Chamar ao entrar em cada cena e a cada troca de opção.
    /// </summary>
    public static void Apply(Node scene)
    {
        Load();
        var level = Level;

        var view = scene.GetTree().Root;
        view.Scaling3DMode = level.RenderScale < 1f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        view.Scaling3DScale = level.RenderScale;
        // Com a imagem ampliada o motor já puxa a textura mais nítida sozinho (log2 da escala); somar mais faria o chão cintilar.
        view.TextureMipmapBias = 0f;
        view.Msaa3D = level.Msaa;
        view.ScreenSpaceAA = level.ScreenAa;
        view.MeshLodThreshold = level.LodThreshold;

        RenderingServer.DirectionalShadowAtlasSetSize(level.ShadowAtlas, true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(level.ShadowFilter);
        RenderingServer.PositionalSoftShadowFilterSetQuality(level.ShadowFilter);
        RenderingServer.EnvironmentSetSsaoQuality(level.SsaoQuality, level.SsaoHalfSize, 0.5f, 2, 50f, 300f);

        foreach (var node in scene.FindChildren("*", nameof(WorldEnvironment), true, false))
        {
            if (node is not WorldEnvironment { Environment: { } environment }) continue;
            environment.SsaoEnabled = level.Ssao;
            environment.SsilEnabled = level.Ssil;
            environment.GlowEnabled = level.Glow;
            if (!level.Glow) continue;
            // Brilho contido: só o que já é muito claro (magias, céu) ganha halo; a cena não muda de cor.
            environment.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive;
            environment.GlowIntensity = 0.5f;
            environment.GlowBloom = 0f;
            environment.GlowHdrThreshold = 1f;
        }

        foreach (var node in scene.FindChildren("*", nameof(DirectionalLight3D), true, false))
        {
            if (node is not DirectionalLight3D { ShadowEnabled: true } sun) continue;
            sun.DirectionalShadowMode = level.ShadowSplits;
            sun.DirectionalShadowMaxDistance = level.ShadowDistance;
        }

        DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = FpsLimit;

        // Só troca o modo da janela quando a opção muda: quem maximizou a janela na mão não perde isso a cada clique.
        var mode = DisplayServer.WindowGetMode();
        var full = mode is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (full != Fullscreen)
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }
}
