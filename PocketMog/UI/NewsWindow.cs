using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PocketMog.Localization;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Novedades de las últimas versiones (botón del periódico de la cabecera o /pmog novedades):
/// lo nuevo en verde y los ajustes y nerfeos en naranja.
/// </summary>
public sealed class NewsWindow : Window
{
    /// <summary>Versiones con notas, de la más nueva a la más antigua (news.{versión}.new / news.{versión}.nerf).</summary>
    public static readonly string[] Versions = { "0.1.6.0", "0.1.5.3", "0.1.5.2", "0.1.5.1", "0.1.5.0", "0.1.4.1", "0.1.4.0", "0.1.3.3", "0.1.3.2", "0.1.3.1", "0.1.3.0", "0.1.2.4", "0.1.2.3", "0.1.2.2", "0.1.2.1", "0.1.2.0", "0.1.1.5", "0.1.1.4", "0.1.1.3", "0.1.1.2", "0.1.1.1", "0.1.1.0", "0.1.0.9", "0.1.0.8", "0.1.0.7", "0.1.0.6", "0.1.0.5" };

    private static readonly Vector4 Nerf = new(1f, 0.65f, 0.3f, 1f);

    private readonly Plugin plugin;

    public NewsWindow(Plugin plugin)
        : base("Pocket Mog###PocketMogNews")
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(400, 320), MaximumSize = new Vector2(1000, 1400) };
        Size = new Vector2(520, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    /// <summary>La versión instalada, escrita como en las notas.</summary>
    public static string Installed => typeof(NewsWindow).Assembly.GetName().Version?.ToString() ?? Versions[0];

    /// <summary>Hay notas de esta versión que todavía no se han abierto.</summary>
    public bool Unread => plugin.Config.NewsSeen != Installed;

    public void Show()
    {
        IsOpen = true;
        BringToFront();
    }

    public override void OnOpen()
    {
        if (Unread)
        {
            plugin.Config.NewsSeen = Installed;
            plugin.Config.Save();
        }
    }

    public override bool DrawConditions() => Plugin.InGame;

    public override void PreDraw()
    {
        WindowName = $"Pocket Mog · {Loc.T("news.window")}###PocketMogNews";
        UiKit.PushTheme();
    }

    public override void PostDraw() => UiKit.PopTheme();

    public override void Draw()
    {
        UiKit.WindowBack();
        using var wrapAll = ImRaii.TextWrapPos(0);
        UpdateBanner(plugin);
        ImGui.TextColored(Dim, Loc.T("news.installed", Installed));
        ImGui.Spacing();
        for (var i = 0; i < Versions.Length; i++)
        {
            var v = Versions[i];
            if (!Loc.Has($"news.{v}.new") && !Loc.Has($"news.{v}.nerf"))
                continue;
            var title = Loc.T("news.version", v) + (v == Installed ? "  " + Loc.T("news.yours") : string.Empty);
            if (!UiKit.PlateHeader("news" + v, title, FontAwesomeIcon.Newspaper, i == 0 || v == Installed))
                continue;
            using var indent = ImRaii.PushIndent();
            Lines($"news.{v}.new", "news.new", Good);
            Lines($"news.{v}.nerf", "news.nerf", Nerf);
            ImGui.Spacing();
        }
    }

    private static void Lines(string key, string label, Vector4 color)
    {
        if (!Loc.Has(key))
            return;
        ImGui.TextColored(color, Loc.T(label));
        foreach (var line in Loc.T(key).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            // «# Título» es un subtítulo dentro de la versión, sin viñeta.
            if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                ImGui.TextColored(Gold, line[2..]);
                continue;
            }

            ImGui.Bullet();
            ImGui.SameLine();
            ImGui.TextWrapped(line.TrimStart('-', ' '));
        }
    }

    /// <summary>Aviso de versión nueva con el botón que abre el instalador de Dalamud en «Se puede actualizar».</summary>
    public static void UpdateBanner(Plugin plugin)
    {
        if (plugin.Updates.Available is not { } v)
            return;
        ImGui.TextColored(Gold, Loc.T("news.update_ready", v.ToString()));
        if (IconButton(FontAwesomeIcon.Download, Loc.T("news.update_button")))
            Plugin.PluginInterface.OpenPluginInstallerTo(PluginInstallerOpenKind.UpdateablePlugins, "Pocket Mog");
        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("news.update_tip"));
        UiKit.Line();
    }
}
