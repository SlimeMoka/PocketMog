using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Nombre de una forma, también con la segunda evolución («Gran moogle real»).</summary>
public static class FormText
{
    public static string Name(Form form, bool ascended = false)
    {
        var name = Loc.T("form." + form);
        if (!ascended || name.Length == 0)
            return name;
        return Loc.T("form.ascended", char.ToLowerInvariant(name[0]) + name[1..]);
    }
}
