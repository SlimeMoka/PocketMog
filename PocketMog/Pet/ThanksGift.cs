using System;

namespace PocketMog.Pet;

/// <summary>
/// Regalo de agradecimiento de una única versión: sale al entrar, una vez por partida, y se cobra al pulsar «Aceptar».
/// Las versiones siguientes ya no lo dan ni lo enseñan.
/// </summary>
public static class ThanksGift
{
    /// <summary>La única versión que lo regala.</summary>
    public const string Version = "0.1.5.3";

    public const int Fantasias = 1;

    public const int Nuts = 400;

    public const int Stamps = 20;

    private const string Flag = "thanks_" + Version;

    /// <summary>Le toca el regalo: es la versión que lo da, ya tiene moogle y todavía no lo ha aceptado.</summary>
    public static bool Due(PetSim sim, string installed)
        => string.Equals(installed, Version, StringComparison.Ordinal) && sim.Pet.Created && !sim.Profile.Flags.Contains(Flag);

    /// <summary>Entrega el regalo. Devuelve false si no tocaba (así no se puede cobrar dos veces).</summary>
    public static bool Accept(PetSim sim, string installed)
    {
        if (!Due(sim, installed))
            return false;
        sim.Profile.Flags.Add(Flag);
        sim.Profile.FantasiaPotions += Fantasias;
        sim.AddNuts(Nuts, quiet: true);
        sim.AddStamps(Stamps);
        sim.Touch();
        return true;
    }
}
