using System;

namespace PocketMog.Pet;

public static class ThanksGift
{
    public const string Version = "0.1.6.0";

    public const int Nuts = 400;

    public const int Stamps = 100;

    private const string Flag = "thanks_" + Version;

    public static bool Due(PetSim sim, string installed)
        => string.Equals(installed, Version, StringComparison.Ordinal) && sim.Pet.Created && !sim.Profile.Flags.Contains(Flag);

    public static bool Accept(PetSim sim, string installed)
    {
        if (!Due(sim, installed))
            return false;
        sim.Profile.Flags.Add(Flag);
        sim.AddNuts(Nuts, quiet: true);
        sim.AddStamps(Stamps);
        sim.Touch();
        return true;
    }
}
