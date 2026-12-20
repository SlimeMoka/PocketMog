using System;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using PocketMog.Pet;

namespace PocketMog.Game;

/// <summary>Qué tipo de contenido es (mazmorra, trial, raid, savage, ultimate...), según las hojas del juego en inglés.</summary>
public sealed class DutyKinds
{
    private readonly IDataManager data;

    public DutyKinds(IDataManager data) => this.data = data;

    public DutyKind Of(uint contentFinderCondition)
    {
        try
        {
            if (contentFinderCondition == 0 || data.GetExcelSheet<ContentFinderCondition>(ClientLanguage.English).GetRowOrDefault(contentFinderCondition) is not { } cfc)
                return DutyKind.Other;
            var name = cfc.Name.ExtractText().ToLowerInvariant();
            var type = cfc.ContentType.ValueNullable?.Name.ExtractText().ToLowerInvariant() ?? string.Empty;
            bool Has(string s, string w) => s.Contains(w, StringComparison.Ordinal);

            if (Has(type, "ultimate"))
                return DutyKind.Ultimate;
            if (Has(type, "raid"))
                return Has(name, "(savage)") || Has(name, "(chaotic)") ? DutyKind.Savage : DutyKind.Raid;
            if (Has(type, "trial"))
                return Has(name, "(extreme)") || Has(name, "(unreal)") || Has(name, "minstrel") ? DutyKind.TrialExtreme : DutyKind.Trial;
            if (Has(type, "deep dungeon") || Has(type, "variant") || Has(type, "criterion"))
                return DutyKind.DeepDungeon;
            if (Has(type, "dungeon"))
                return DutyKind.Dungeon;
            if (Has(type, "guildhest"))
                return DutyKind.Guildhest;
        }
        catch (Exception)
        {
            // Sin hoja: contenido genérico.
        }

        return DutyKind.Other;
    }
}
