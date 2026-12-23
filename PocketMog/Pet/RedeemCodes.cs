using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace PocketMog.Pet;

public enum RedeemResult
{
    Ok,
    Invalid,
    Used,
}

/// <summary>
/// Códigos secretos de canje. Solo se guarda su huella (SHA-256), así que los códigos no se pueden leer
/// ni en el plugin ni en su código fuente. Cada código vale una vez por personaje, salvo los reutilizables.
/// </summary>
public static class RedeemCodes
{
    /// <param name="Reusable">Se puede canjear las veces que quieras (no se apunta como usado).</param>
    /// <param name="FullEnergy">Rellena la energía del moogle al 100 %.</param>
    /// <param name="FinishAdventure">Termina ya la aventura en curso (para pruebas).</param>
    /// <param name="AdventureLevel">Sube el rol de aventura actual a este nivel si está por debajo (para pruebas).</param>
    /// <param name="Butler">1: da los objetos del Paissa y lo recluta gratis. -1: lo quita y lo deja todo como antes de conseguirlo (para pruebas).</param>
    /// <param name="Climbs">Devuelve las subidas a la torre de hoy.</param>
    /// <param name="GardenLevel">Sube el huerto a este nivel si está por debajo (para pruebas).</param>
    /// <param name="Works">Da los materiales y las nueces que falten para acabar todas las obras del pueblo (para pruebas).</param>
    /// <param name="Boat">Da los materiales que falten para construir la barca entera (para pruebas).</param>
    /// <param name="Materials">Mete en el bolsillo estas unidades de cada material suelto: conchas, plumas, piedras, ramas y flores silvestres.</param>
    private sealed record Reward(int Nuts = 0, int Stamps = 0, string[]? Items = null, int FarmLevel = 0, bool Reusable = false, bool FullEnergy = false, bool FinishAdventure = false, int AdventureLevel = 0, int Butler = 0, string? Thanks = null, bool Climbs = false, int GardenLevel = 0, bool Works = false, bool Boat = false, int Materials = 0);

    private static readonly Dictionary<string, Reward> Codes = new()
    {
        ["8054aab3a443eda47c3f560ad778d5ed27419f1e180b1a7bc4d1a7bcdb2bd31b"] = new(Nuts: 1000, Items: new[] { "bg_marble" }, FarmLevel: 3),
        ["62a359a80db286f195cf12230cec7e886c0e99ce3e7967f712a47a8ca4a796b6"] = new(Nuts: 2000),
        ["970bad82b74a9ed993a3b8fe4c071bf109a7931e239e31b01686f7e661a33219"] = new(Stamps: 100),
        ["822d83a8dd57ffca33cb2f458009affa9329c26e070c1d84c827d469dd0ca533"] = new(Nuts: 100, Stamps: 10, Items: new[] { "bg_tonberry" }, Thanks: "redeem.thanks_tonberry"),
        // Reutilizables (también en la versión publicada mientras el plugin está en beta).
        ["ab70313106ab7af2e4d9f4e7f2273bcb04b137933300c11044180868b48003f7"] = new(Reusable: true, FullEnergy: true),
        ["e614447aa58462a75bcb57a991a1a5ff493e3723724d03c98f40787bc98a3c1b"] = new(Nuts: 1000, Reusable: true),
        ["723535b50fa125370256927e40617dced7473da30d173f940406691a560741b2"] = new(Reusable: true, FinishAdventure: true),
        ["d64526e0b6e66c5d26d1f87065eda20c03029ec0f55c340cc06025ad63f13506"] = new(Reusable: true, AdventureLevel: 6),
        ["ced365d6780c80ff015030cf39c37988b8401a66b642310a08aaf2642cdd48f8"] = new(Reusable: true, Butler: 1),
        ["5395b92924a0afac50d6dcc7006024d4d032debdb4ade015bb9fc30426a278f1"] = new(Reusable: true, Butler: -1),
        ["e5f99ec5372d3ec0775bb545514e5191da2e44d1cc9a8a98246cd5fc239c49bc"] = new(Reusable: true, Climbs: true),
        ["40b4cb1eaa418b8c58ce53903f9c080cbfbddd3e3d46088efd8c08d2b451c555"] = new(Reusable: true, GardenLevel: 12, Works: true, Thanks: "redeem.thanks_works"),
        ["93b091a5d9fc48fc729bc56f23df29d06b764412e4ce036768b34e3385d3c25d"] = new(Reusable: true, Boat: true, Thanks: "redeem.thanks_boat"),
        ["92d5412b2056de381f783b80004361eeadf7aa1d285f78357ed3c7e51fa043b5"] = new(Reusable: true, Materials: 10, Thanks: "redeem.thanks_materials"),
    };

    private static string Hash(string code)
    {
        var normalized = "pocketmog:" + code.Trim().ToLowerInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
    }

    /// <summary>
    /// Da los objetos y el nivel de granjero de todos los códigos ya canjeados por este personaje. Así, si un código gana un premio nuevo,
    /// quien lo canjeó antes lo recibe sin volver a canjearlo.
    /// </summary>
    public static void GrantItems(PetSim sim)
    {
        foreach (var hash in sim.Profile.RedeemedCodes)
        {
            if (!Codes.TryGetValue(hash, out var reward))
                continue;
            foreach (var item in reward.Items ?? Array.Empty<string>())
                sim.Profile.Owned.Add(item);

            // Sube el nivel de granjero hasta el del código (nunca lo baja).
            if (reward.FarmLevel > 0)
            {
                var garden = sim.Profile.Garden;
                garden.FarmXp = Math.Max(garden.FarmXp, GardenSkills.XpFor(reward.FarmLevel));
            }
        }
    }

    /// <summary>Canjea un código. Devuelve lo que ha dado (nueces, sellos y objetos) para el mensaje.</summary>
    public static RedeemResult Redeem(PetSim sim, string code, out int nuts, out int stamps, out string[] items, out int farmLevel, out bool fullEnergy, out bool adventureDone, out bool adventureLevel, out int butler)
        => Redeem(sim, code, out nuts, out stamps, out items, out farmLevel, out fullEnergy, out adventureDone, out adventureLevel, out butler, out _, out _);

    /// <summary>Igual, y además el mensaje de agradecimiento del código (clave de texto), si tiene.</summary>
    public static RedeemResult Redeem(PetSim sim, string code, out int nuts, out int stamps, out string[] items, out int farmLevel, out bool fullEnergy, out bool adventureDone, out bool adventureLevel, out int butler, out string? thanks)
        => Redeem(sim, code, out nuts, out stamps, out items, out farmLevel, out fullEnergy, out adventureDone, out adventureLevel, out butler, out thanks, out _);

    /// <summary>Igual, y además si ha devuelto las subidas a la torre de hoy.</summary>
    public static RedeemResult Redeem(PetSim sim, string code, out int nuts, out int stamps, out string[] items, out int farmLevel, out bool fullEnergy, out bool adventureDone, out bool adventureLevel, out int butler, out string? thanks, out bool climbs)
    {
        thanks = null;
        climbs = false;
        butler = 0;
        adventureLevel = false;
        fullEnergy = false;
        adventureDone = false;
        nuts = 0;
        stamps = 0;
        farmLevel = 0;
        items = Array.Empty<string>();
        if (string.IsNullOrWhiteSpace(code))
            return RedeemResult.Invalid;
        var hash = Hash(code);
        if (!Codes.TryGetValue(hash, out var reward))
            return RedeemResult.Invalid;
        if (!reward.Reusable && !sim.Profile.RedeemedCodes.Add(hash))
            return RedeemResult.Used;

        // Vuelta inmediata de la aventura (con el resultado que tenía previsto).
        if (reward.FinishAdventure)
            adventureDone = sim.Adventure.FinishNow();
        if (reward.AdventureLevel > 0)
            adventureLevel = sim.Adventure.RaiseTo(reward.AdventureLevel);

        // El mayordomo Paissa (para pruebas): reclutado gratis o quitado del todo.
        if (reward.Butler > 0 && sim.Garden.GiveButler())
            butler = 1;
        else if (reward.Butler < 0 && sim.Garden.TakeButler())
            butler = -1;

        // Energía al máximo (se despierta si estaba durmiendo).
        if (reward.FullEnergy && !sim.IsEgg)
        {
            sim.Pet.Energy = 100;
            sim.Pet.Sleeping = false;
            fullEnergy = true;
        }

        // Las subidas a la torre de hoy, otra vez enteras.
        if (reward.Climbs)
            climbs = sim.Adventure.TowerRefill();

        if (reward.GardenLevel > 0)
            sim.Profile.Garden.Xp = Math.Max(sim.Profile.Garden.Xp, GardenCatalog.LevelRange(reward.GardenLevel).From);

        thanks = reward.Thanks;
        if (reward.Boat && !sim.Sea.StockForBoat())
            thanks = "redeem.boat_done";
        if (reward.Materials > 0)
        {
            var pocket = sim.Town.Data.Pocket;
            foreach (var kind in new[] { "shell", "feather", "stone", "branch", "flower" })
                pocket[kind] = pocket.GetValueOrDefault(kind) + reward.Materials;
        }

        nuts = reward.Nuts + (reward.Works ? sim.Town.StockForWorks() + sim.Farm.StockForTractor() : 0);
        stamps = reward.Stamps;
        items = reward.Items ?? Array.Empty<string>();
        farmLevel = reward.FarmLevel;
        if (reward.Stamps > 0)
        {
            sim.Profile.Stamps += reward.Stamps;
            sim.Profile.StampsEarned += reward.Stamps;
        }

        if (nuts > 0)
            sim.AddNuts(nuts);
        GrantItems(sim);
        sim.Touch();
        return RedeemResult.Ok;
    }
}
