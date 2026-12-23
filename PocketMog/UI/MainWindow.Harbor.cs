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

/// <summary>El puerto en la calle: lo que pasa al usar la barca, la grada, el tablón o el cesto, y hablar con el marinero y con la enfermera.</summary>
public sealed partial class MainWindow
{
    private static bool OfHarbor(string who) => who is SeaCatalog.Sailor or SeaCatalog.Nurse;

    private bool HarborHappened(TownEvent e)
    {
        switch (e.Kind)
        {
            case "boat":
                BoatSign();
                return true;
            case "cradle":
                CradleSign();
                return true;
            case "seaboard":
                BoardSign();
                return true;
            case "basket":
                BasketSign();
                return true;
            case "harborfire":
                Thought(Loc.T("sea.fire." + townRng.Next(5), Sim.Pet.Name));
                return true;
            case "lighthouse":
                Note(Loc.T("sea.sign.lighthouse") + "\n" + Loc.T(Lake.Sky is FishSky.Rain or FishSky.Storm ? "sea.sky_bad" : "sea.sky_good"));
                return true;
            case "shut":
                Note(Loc.T("sea.cabin_locked", SeaCatalog.CabinHearts, Town.Hearts(SeaCatalog.Sailor)));
                return true;
            default:
                return false;
        }
    }

    // ---------------- Los carteles ----------------

    private IEnumerable<TalkOption> SailOptions() => SeaCatalog.Zones.Where(z => z.Sails <= Sea.Level("sails"))
        .Select(z => new TalkOption(FontAwesomeIcon.Anchor, Loc.T("sea.sail_to", Loc.T(z.NameKey)), () => SetSail(z.Id)));

    private void BoatSign()
    {
        var can = Sea.CanSail();
        ReadSign("sea.sign.boat", (can == SeaResult.Ok ? SailOptions() : Array.Empty<TalkOption>())
            .Append(new TalkOption(FontAwesomeIcon.PaintRoller, Loc.T("sea.opt.decor"), () => OpenHarbor(DecorPart)))
            .Append(new TalkOption(FontAwesomeIcon.LevelUpAlt, Loc.T("sea.opt.upgrade"), () => OpenHarbor(BoatPartSub))).ToArray());
        if (can != SeaResult.Ok)
            Village.Toast(Loc.T("sea.res." + can, Sim.Pet.Name), Vg.Col(255, 200, 120), FontAwesomeIcon.Anchor);
    }

    private string NeedText(IEnumerable<(string Item, int Count)> needs) => string.Join(", ", needs.Select(n => Loc.T("cook.need", n.Count, Loc.T("town.pks." + n.Item), Town.Data.Pocket.GetValueOrDefault(n.Item))));

    private void CradleSign()
    {
        if (Sea.NextPart is not { } part)
        {
            ReadSign("sea.sign.cradle_done", new TalkOption(FontAwesomeIcon.LevelUpAlt, Loc.T("sea.opt.upgrade"), () => OpenHarbor(BoatPartSub)));
            return;
        }

        Note(Loc.T("sea.sign.cradle", Loc.T(part.NameKey), NeedText(part.Needs)));
        var list = new List<TalkOption>();
        if (Sea.HasAll(part.Needs))
            list.Add(new TalkOption(FontAwesomeIcon.Hammer, Loc.T("sea.opt.build", Loc.T(part.NameKey)), BuildBoat));
        list.Add(new TalkOption(FontAwesomeIcon.Ship, Loc.T("sea.opt.see"), () => OpenHarbor(BoatPartSub)));
        list.Add(new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }));
        Village.Talk.Choices(list);
    }

    private static string RequestText(SeaRequest r) => Loc.T("sea.want", r.Count, Loc.T(SeaCatalog.Get(r.Fish)!.NameKey));

    private void BoardSign()
    {
        if (!Sea.Ready)
        {
            Note(Loc.T("sea.sign.board_shut"));
            return;
        }

        var left = Sea.Requests.Where(r => !r.Done).ToList();
        if (left.Count == 0)
        {
            Note(Loc.T("sea.sign.board_done"));
            return;
        }

        Note(Loc.T("sea.sign.board", string.Join(", ", left.Select(RequestText))));
        var list = new List<TalkOption>();
        if (Sea.Waiting > 0)
            list.Add(new TalkOption(FontAwesomeIcon.ClipboardCheck, Loc.T("sea.opt.deliver", Sea.Waiting), () => DeliverAll()));
        list.Add(new TalkOption(FontAwesomeIcon.ClipboardList, Loc.T("sea.opt.see"), () => OpenHarbor(SailorPart)));
        list.Add(new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }));
        Village.Talk.Choices(list);
    }

    private int DeliverAll()
    {
        var n = 0;
        foreach (var r in Sea.Requests.ToList())
        {
            if (Sea.CanDeliver(r) && DeliverSea(r))
                n++;
        }

        return n;
    }

    private void BasketSign()
    {
        if (!Sea.BasketReady)
        {
            Note(Loc.T("sea.sign.basket_done"));
            return;
        }

        Note(Loc.T("sea.sign.basket", SeaCatalog.BasketMin, SeaCatalog.BasketMax, SeaCatalog.BasketStamps, Sim.Profile.Stamps));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.ShoppingBasket, Loc.T("sea.opt.basket", SeaCatalog.BasketStamps), () => BuyBasket()),
            new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }),
        });
    }

    // ---------------- Las charlas ----------------

    private void TalkAtHarbor(string nb)
    {
        Village.Talk.Begin(nb);
        var seen = Town.Data.TalksToday.GetValueOrDefault(nb);
        Town.Greet(nb);
        if (!Sea.Data.Met.Contains(nb))
        {
            Sea.Data.Met.Add(nb);
            for (var i = 0; i < 4; i++)
                Speak(nb, Loc.T($"sea.met.{nb}.{i}", Sim.Pet.Name), i == 1);
        }
        else if (nb == SeaCatalog.Nurse && Sea.NeedsHeal)
        {
            Speak(nb, Loc.T("sea.nurse.see." + townRng.Next(3), Sim.Pet.Name));
        }
        else
        {
            Speak(nb, Fill(Greeting(nb, seen)));
            if (nb == SeaCatalog.Sailor && Sea.Waiting > 0)
                Speak(nb, Loc.T("sea.smell", Sim.Pet.Name));
        }

        Village.Talk.Choices(HarborOptions(nb));
    }

    private List<TalkOption> HarborOptions(string nb)
    {
        var list = new List<TalkOption>();
        void Add(FontAwesomeIcon icon, string text, Action act) => list.Add(new TalkOption(icon, text, act));
        void Back(string text)
        {
            Speak(nb, text);
            Village.Talk.Then(() => TalkMenu(nb));
        }

        if (nb == SeaCatalog.Nurse)
        {
            if (Sea.NeedsHeal)
                Add(FontAwesomeIcon.BriefcaseMedical, Loc.T("sea.opt.heal", SeaCatalog.HealNuts), () => Cure(nb));
            Add(FontAwesomeIcon.HandHoldingHeart, Loc.T("rest.opt_massage", RestCatalog.MassageNuts, RestCatalog.MassageEnergy), () => Massage(nb));
            Add(FontAwesomeIcon.Comments, Loc.T("town.opt.chat"), () => Chat(nb));
            Add(FontAwesomeIcon.QuestionCircle, Loc.T("sea.opt.advice"), () => Back(Loc.T("sea.nurse.tip." + townRng.Next(8), Sim.Pet.Name)));
        }
        else
        {
            if (Sea.Waiting > 0)
            {
                Add(FontAwesomeIcon.ClipboardCheck, Loc.T("sea.opt.deliver", Sea.Waiting), () =>
                {
                    DeliverAll();
                    Speak(nb, Loc.T("sea.give"), true);
                    Back(Loc.T("sea.thanks." + townRng.Next(4), Sim.Pet.Name));
                });
            }

            if (Sea.NextPart is { } part)
            {
                Add(FontAwesomeIcon.Hammer, Loc.T("sea.opt.boat"), () =>
                {
                    Speak(nb, Loc.T("sea.part_ask." + part.Id));
                    if (!Sea.HasAll(part.Needs))
                    {
                        Back(Loc.T("sea.part_need", Loc.T(part.NameKey), NeedText(part.Needs)));
                        return;
                    }

                    Speak(nb, Loc.T("sea.part_ready", Loc.T(part.NameKey)));
                    Village.Talk.Choices(new[]
                    {
                        new TalkOption(FontAwesomeIcon.Hammer, Loc.T("sea.opt.build", Loc.T(part.NameKey)), () =>
                        {
                            BuildBoat();
                            Back(Loc.T(Sea.Ready ? "sea.part_all" : "sea.part_done", Sim.Pet.Name));
                        }),
                        new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => TalkMenu(nb)),
                    });
                });
            }
            else
            {
                Add(FontAwesomeIcon.Anchor, Loc.T("sea.opt.sail"), () =>
                {
                    var can = Sea.CanSail();
                    if (can != SeaResult.Ok)
                    {
                        Back(Loc.T("sea.res." + can, Sim.Pet.Name));
                        return;
                    }

                    Speak(nb, Loc.T("sea.sail_ask." + townRng.Next(3), Sim.Pet.Name));
                    Village.Talk.Choices(SailOptions().Append(new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => TalkMenu(nb))));
                });
                if (Sea.Waiting == 0)
                {
                    Add(FontAwesomeIcon.ClipboardList, Loc.T("sea.opt.requests"), () =>
                    {
                        var left = Sea.Requests.Where(r => !r.Done).ToList();
                        Back(left.Count == 0 ? Loc.T("sea.want_none") : Loc.T("sea.want_list", string.Join(", ", left.Select(RequestText))));
                    });
                }

                Add(FontAwesomeIcon.LevelUpAlt, Loc.T("sea.opt.upgrade"), () =>
                {
                    OpenHarbor(BoatPartSub);
                    Back(Loc.T("sea.up_ask"));
                });
            }

            Add(FontAwesomeIcon.Comments, Loc.T("town.opt.chat"), () => Chat(nb));
            if (Sea.BasketReady)
            {
                Add(FontAwesomeIcon.ShoppingBasket, Loc.T("sea.opt.basket", SeaCatalog.BasketStamps), () =>
                {
                    if (BuyBasket() is { } got)
                    {
                        Speak(nb, got);
                        Back(Loc.T("sea.basket_bye." + townRng.Next(3)));
                    }
                    else
                    {
                        Back(Loc.T("sea.basket_poor", SeaCatalog.BasketStamps));
                    }
                });
            }
        }

        if (!Town.Gifted(nb))
            Add(FontAwesomeIcon.Gift, Loc.T("town.opt.gift"), () => AskGift(nb));
        Add(FontAwesomeIcon.DoorOpen, Loc.T("town.opt.bye"), () => Speak(nb, Fill(TownTalk.Pick(nb, "adios"))));
        return list;
    }

    /// <summary>La enfermera cura del todo, si no lo ha hecho hace poco y se le paga.</summary>
    private void Cure(string nb)
    {
        switch (Sea.Heal())
        {
            case SeaResult.Ok:
                Service.Sounds.PlayFarm("sea_heal", false, 1, true);
                Speak(nb, Loc.T("sea.nurse.heal." + townRng.Next(3), Sim.Pet.Name));
                Speak(nb, Loc.T("sea.nurse.after", SeaCatalog.HealMinutes));
                Village.Toast(Loc.T("sea.healed", Sim.Pet.Name), Vg.Col(150, 230, 170), FontAwesomeIcon.Heart);
                break;
            case SeaResult.NoNuts:
                Speak(nb, Loc.T("sea.nurse.poor", SeaCatalog.HealNuts));
                break;
            case SeaResult.Tired:
                Speak(nb, Loc.T("sea.nurse.wait", GardenView.GardenTime(Sea.HealWait)));
                break;
            default:
                Speak(nb, Loc.T("sea.nurse.fine", Sim.Pet.Name));
                break;
        }

        Village.Talk.Then(() => TalkMenu(nb));
    }

    // ---------------- Lo de dentro ----------------

    private void CabinPanel()
    {
        ImGui.TextWrapped(Loc.T("sea.cabin_about"));
        ImGui.Spacing();
        SailorPanel();
    }

    private void ConchPanel()
    {
        ImGui.TextWrapped(Loc.T("sea.conch_about"));
        ImGui.Spacing();
        NurseCard();
        ImGui.Spacing();
        MassageCard();
    }

    /// <summary>La cura de Nacarina: cuánto cuesta, qué arregla y cuánto le queda para poder repetir.</summary>
    private void NurseCard()
    {
        using var card = UiKit.Card("##nurse", Sea.NeedsHeal && Sea.HealWait <= 0);
        var heal = Loc.T("sea.heal");
        card.Body(
            PortraitSize.X * S,
            SideWidth(heal),
            () => NeighborPortrait(OrderCatalog.Nurse, true, 41),
            () =>
            {
                ImGui.TextColored(Gold, OrderCatalog.Nurse.Name);
                ImGui.TextColored(Dim, Loc.T("town.job_" + SeaCatalog.Nurse));
                HeartRow(SeaCatalog.Nurse);
                ImGui.TextWrapped(Loc.T("sea.heal_about", SeaCatalog.HealMinutes));
                if (Sea.HealWait > 0)
                    ImGui.TextColored(Bad, Loc.T("sea.heal_wait", GardenView.GardenTime(Sea.HealWait)));
                else if (!Sea.NeedsHeal)
                    ImGui.TextColored(Good, Loc.T("sea.heal_fine", Sim.Pet.Name));
            },
            () =>
            {
                SidePrice(NutIcon, SeaCatalog.HealNuts.ToString(), Sim.Profile.Nuts >= SeaCatalog.HealNuts ? Gold : Bad);
                if (!SideButton(heal, Sea.NeedsHeal && Sea.HealWait <= 0 && Sim.Profile.Nuts >= SeaCatalog.HealNuts, true))
                    return;
                Village.Talk.Begin(SeaCatalog.Nurse);
                Cure(SeaCatalog.Nurse);
            });
    }
}
