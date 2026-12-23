using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>El puesto del Bazar Kupo dentro del pueblo: la tienda a la derecha y quien vende, que habla, aconseja y da las gracias.</summary>
public sealed partial class MainWindow
{
    /// <summary>El género del puesto, en el orden de los apartados de la tienda.</summary>
    private static readonly string[] Wares = { "home", "garden", "food", "toys", "adventure", "tackle", "paissa" };

    private int stampsSpent = -1;

    private string VendorHello => Loc.T("town.bz.hi." + townRng.Next(TownText.VendorHellos), Sim.Pet.Name);

    private void BazaarPanel()
    {
        // Si se acaba de pagar algo, lo agradece en voz alta.
        var spent = Sim.Profile.StampsSpent;
        if (stampsSpent >= 0 && spent > stampsSpent)
            Village.Welcome(TownMap.Stallkeeper, Loc.T("town.bz.thanks." + townRng.Next(TownText.VendorThanks), Sim.Pet.Name));
        stampsSpent = spent;
        ImGui.TextColored(Dim, Loc.T("town.bz.tip"));
        ImGui.Spacing();
        DrawStampShop();
    }

    /// <summary>Se ha acercado a una parte del puesto: se abre su apartado y quien vende dice qué hay.</summary>
    private void LookAtWares(string id)
    {
        var k = Array.IndexOf(Wares, id);
        if (k < 0)
            return;
        bazaarKind = k;
        Village.Welcome(TownMap.Stallkeeper, Loc.T("town.bz.ware." + id));
        Service.Sounds.Play(SoundCue.Click);
    }

    private void TalkToVendor()
    {
        Village.Talk.Begin(TownMap.Stallkeeper);
        Speak(TownMap.Stallkeeper, VendorHello);
        VendorOptions();
    }

    private void VendorOptions()
    {
        const string who = TownMap.Stallkeeper;
        void Tells(string text)
        {
            Speak(who, text);
            VendorOptions();
        }

        Village.Talk.Choices(new TalkOption[]
        {
            new(FontAwesomeIcon.Star, Loc.T("town.bz.opt.pick"), () => Tells(Advice())),
            new(FontAwesomeIcon.QuestionCircle, Loc.T("town.bz.opt.stamps"), () =>
            {
                Speak(who, Loc.T("town.bz.stamps.0"));
                Tells(Loc.T("town.bz.stamps.1"));
            }),
            new(FontAwesomeIcon.Comments, Loc.T("town.opt.chat"), () => Tells(Loc.T("town.bz.chat." + townRng.Next(TownText.VendorChats), Sim.Pet.Name))),
            new(FontAwesomeIcon.DoorOpen, Loc.T("town.opt.bye"), () => Speak(who, Loc.T("town.bz.bye." + townRng.Next(TownText.VendorByes), Sim.Pet.Name))),
        });
    }

    /// <summary>Aconseja algo que aún no se tenga, mejor si ya alcanzan los sellos, y deja abierto su apartado.</summary>
    private string Advice()
    {
        var kinds = new[] { ItemKind.Furniture, ItemKind.GardenDecor, ItemKind.Food, ItemKind.Toy };
        var all = Catalog.ById.Values.Where(i => i.Special && i.StampPrice > 0 && kinds.Contains(i.Kind) && (i.Kind == ItemKind.Food || !Sim.Has(i.Id))).ToList();
        var some = all.Where(i => i.StampPrice <= Sim.Profile.Stamps).ToList();
        var pool = some.Count > 0 ? some : all;
        if (pool.Count == 0)
            return Loc.T("town.bz.pick_none", Sim.Pet.Name);
        var it = pool[townRng.Next(pool.Count)];
        bazaarKind = Array.IndexOf(kinds, it.Kind);
        var text = Loc.T(some.Count > 0 ? "town.bz.pick" : "town.bz.pick_save", Loc.T(it.NameKey), it.StampPrice);
        return Loc.Has("bazaar.desc." + it.Id) ? text + " " + Loc.T("bazaar.desc." + it.Id) : text;
    }
}
