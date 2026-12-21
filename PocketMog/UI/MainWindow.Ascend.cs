using System;
using Dalamud.Bindings.ImGui;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

public sealed partial class MainWindow
{
    /// <summary>Al pasar el ratón por la línea de estado de un adulto: lo que le falta para la segunda evolución.</summary>
    private void AscendTip(PetData p)
    {
        if (p.Stage != Stage.Adult || !ImGui.IsItemHovered())
            return;
        if (p.Ascended)
        {
            WrapTip(Loc.T("form.ascended_tip", p.Name));
            return;
        }

        WrapTip(Loc.T("form.ascend_tip", p.Name, Math.Min(p.DaysWith, PetSim.AscendDays), PetSim.AscendDays,
            (int)Math.Min(p.Affection, PetSim.AscendLove), (int)PetSim.AscendLove, (int)Math.Min(p.Quality, PetSim.AscendQuality), (int)PetSim.AscendQuality));
    }
}
