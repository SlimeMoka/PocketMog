using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Localization;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

public sealed partial class MainWindow
{
    /// <summary>Pestaña del huerto con el pueblo moogle.</summary>
    private const int TownSub = 9;

    /// <summary>El pueblo moogle: de momento solo el aviso de que llega pronto.</summary>
    private void DrawTown()
    {
        Section(Loc.T("town.tab"), FontAwesomeIcon.Home);
        ImGui.TextColored(Dim, Loc.T("town.soon"));
    }
}
