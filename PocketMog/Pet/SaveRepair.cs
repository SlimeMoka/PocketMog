using System;

namespace PocketMog.Pet;

public static class SaveRepair
{
    private static readonly string[] AllWorks = { "flowers", "benches", "lamps", "bridge", "stairs", "bunting", "fountain", "stage", "spring", "clock", "statue" };

    private const int BoatParts = 4;
    private const int CastleFloors = 6;

    public static bool FromAchievements(ProfileData p)
    {
        var changed = false;
        bool Got(string id) => p.Achievements.ContainsKey(id);

        if (Got("town_work_all"))
            foreach (var work in AllWorks)
                changed |= p.Town.Works.Add(work);

        if (Got("sea_boat") && p.Sea.Built < BoatParts)
        {
            p.Sea.Built = BoatParts;
            changed = true;
        }

        if (Got("farm_starts"))
            foreach (var part in new[] { "engine", "wheels", "plow" })
                if (!p.Farm.Tractor.TryGetValue(part, out var level) || level < 1)
                {
                    p.Farm.Tractor[part] = 1;
                    changed = true;
                }

        if (Got("sand_castle") && p.Town.Castle < CastleFloors)
        {
            p.Town.Castle = CastleFloors;
            changed = true;
        }

        return changed;
    }
}
