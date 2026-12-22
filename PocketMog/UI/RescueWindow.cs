using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PocketMog.Game;
using PocketMog.Localization;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Ventana emergente para no perder nunca un moogle:
/// salta sola al entrar cuando el moogle se ha recuperado solo de una copia (o si la partida no se pudo leer
/// y no había copia), y pide confirmación antes de recuperar a mano una copia, explicando qué va a pasar.
/// </summary>
public sealed class RescueWindow : Window
{
    private readonly Plugin plugin;

    /// <summary>Copia que se va a recuperar a mano (pregunta de confirmación).</summary>
    private SaveStore.Backup? confirm;

    /// <summary>Lo que pasó al entrar (moogle recuperado solo, o partida que no se pudo leer sin copia).</summary>
    private PetService.RescueInfo? rescued;

    /// <summary>Resultado de la última recuperación, para enseñarlo en la ventana.</summary>
    private string? done;
    private bool doneOk;

    public RescueWindow(Plugin plugin)
        : base("Pocket Mog###PocketMogRescue", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoDocking)
    {
        this.plugin = plugin;
        IsOpen = false;
        RespectCloseHotkey = false;
    }

    private PetService Service => plugin.Service;

    /// <summary>Al entrar: el moogle ha vuelto solo, o la partida no se pudo leer y no había copia.</summary>
    public void ShowRescued(PetService.RescueInfo info)
    {
        rescued = info;
        confirm = null;
        done = null;
        Open();
    }

    /// <summary>Pregunta antes de recuperar una copia.</summary>
    public void AskRestore(SaveStore.Backup backup)
    {
        confirm = backup;
        done = null;
        Open();
    }

    private void Open()
    {
        IsOpen = true;
        BringToFront();
    }

    public override void PreDraw()
    {
        WindowName = $"Pocket Mog · {Loc.T(confirm != null ? "rescue.confirm_title" : "rescue.title")}###PocketMogRescue";
        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(vp.GetCenter(), ImGuiCond.Appearing, new Vector2(0.5f));
        UiKit.PushTheme();
    }

    public override void PostDraw() => UiKit.PopTheme();

    public override void Draw()
    {
        UiKit.WindowBack();
        using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + (420 * S));

        if (done != null)
        {
            ImGui.TextColored(doneOk ? Good : Bad, done);
            ImGui.Spacing();
            if (UiKit.Button(Loc.T("rescue.close")))
                IsOpen = false;
            return;
        }

        if (confirm != null)
        {
            DrawConfirm(confirm);
            return;
        }

        if (rescued != null)
            DrawRescued(rescued);
        else
            IsOpen = false;
    }

    private void DrawConfirm(SaveStore.Backup b)
    {
        ImGui.TextColored(Gold, Loc.T("rescue.confirm_q", b.Name ?? "?", b.When.ToString("dd/MM/yyyy HH:mm")));
        ImGui.Spacing();
        if (Service.Sim.Pet.Created)
            ImGui.TextWrapped(Loc.T("rescue.confirm_keep", Service.Sim.Pet.Name));
        else
            ImGui.TextWrapped(Loc.T("rescue.confirm_new"));
        ImGui.Spacing();

        using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.2f, 0.5f, 0.25f, 1f)))
        {
            if (UiKit.Button(Loc.T("rescue.yes", b.Name ?? "?")))
            {
                doneOk = Service.RestoreBackup(b.Path);
                done = doneOk ? Loc.T("set.backup_done", b.Name ?? "?") : Loc.T("set.backup_fail");
                confirm = null;
                if (doneOk)
                    Service.Sounds.Play(SoundCue.Celebrate);
            }
        }

        ImGui.SameLine();
        if (UiKit.Button(Loc.T("rescue.no")))
        {
            confirm = null;
            IsOpen = false;
        }
    }

    private void DrawRescued(PetService.RescueInfo info)
    {
        if (info.Name != null)
        {
            ImGui.SetWindowFontScale(1.3f);
            ImGui.TextColored(Gold, Loc.T("rescue.back_head", info.Name));
            ImGui.SetWindowFontScale(1f);
            ImGui.Spacing();
            ImGui.TextWrapped(Loc.T(info.Unreadable ? "rescue.back_unreadable" : "rescue.back_lost", info.Name, info.When.ToString("dd/MM/yyyy HH:mm")));
            ImGui.Spacing();
            ImGui.TextColored(Dim, Loc.T("rescue.back_kept"));
        }
        else
        {
            ImGui.TextColored(Bad, Loc.T("rescue.failed_head"));
            ImGui.Spacing();
            ImGui.TextWrapped(Loc.T("rescue.failed_nocopy"));
        }

        ImGui.Spacing();
        if (UiKit.Button(Loc.T("rescue.ok")))
        {
            rescued = null;
            IsOpen = false;
        }

        ImGui.SameLine();
        if (UiKit.Button(Loc.T("create.recover_more")))
        {
            rescued = null;
            IsOpen = false;
            plugin.OpenSettings();
        }
    }
}
