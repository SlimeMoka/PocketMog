using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Los descansos del pueblo en la ventana: sus carteles, el rato que duran (en el sitio de la escena) y lo que se dice al volver.</summary>
public sealed partial class MainWindow
{
    private RestView? rest;

    /// <summary>Lo que se está viendo en el sitio del pueblo ocupa toda la escena: el viaje por mar o un rato de descanso.</summary>
    private bool TownAway => voyage != null || rest != null;

    /// <summary>El pícnic se ve en el huerto; los demás descansos, en el pueblo.</summary>
    private bool RestOnScreen => rest is { Kind: RestKind.Picnic } ? tab == GardenTab && Town.CanWalk : TownOnScreen;

    private bool AwayOnScreen => (voyage != null && TownOnScreen) || (rest != null && RestOnScreen);

    private void StartRest(RestKind kind)
    {
        if (TownAway || concert != null || puzzle != null)
            return;
        Village.Talk.Close();
        rest = new RestView(
            plugin,
            kind,
            kind switch
            {
                RestKind.Spring => RestView.GuestFor(Town, ScenePainter.Hour, townRng),
                RestKind.Picnic => RestView.PicnicGuest(Town, ScenePainter.Hour, townRng),
                _ => null,
            },
            kind == RestKind.Campfire ? RestView.PartyFor(Town, RestView.CampHour(Config), townRng) : null);
        picnicPage = 0;
        if (kind == RestKind.Spring)
            Service.Sounds.PlayFarm("sea_drip", false, 1, true);
    }

    private void EndRest()
    {
        if (rest is not { } done)
            return;
        done.Close();
        rest = null;
        Service.Sounds.Hush();
        var got = (int)MathF.Round(done.Gained);
        if (got <= 0)
            return;
        var text = Loc.T("rest.got", Sim.Pet.Name, got);
        if (TownOnScreen)
            Village.Toast(text, Vg.Col(255, 226, 120), FontAwesomeIcon.Bolt);
        else
            (message, messageUntil) = (text, DateTime.UtcNow.AddSeconds(4));
    }

    /// <summary>Por qué no se puede descansar ahora, dicho para que se entienda.</summary>
    private string RestWhy(RestKind kind, RestResult why) => why switch
    {
        RestResult.Wait when kind == RestKind.Picnic => Loc.T("rest.picnic_done"),
        RestResult.Wait when kind == RestKind.Campfire => Loc.T("rest.camp_done"),
        RestResult.NoFood => Loc.T("rest.picnic_empty", Sim.Pet.Name),
        RestResult.NoBranches => Loc.T("rest.camp_branches", RestCatalog.FireBranches, Town.Branches),
        RestResult.Daylight => Loc.T("rest.camp_day"),
        RestResult.Closed or RestResult.Busy when kind == RestKind.Picnic => Loc.T("rest.picnic_busy", Sim.Pet.Name),
        RestResult.Wait => Loc.T(kind == RestKind.Hammock ? "rest.wait_nap" : "rest.wait_massage", Sim.Pet.Name, GardenView.GardenTime(kind == RestKind.Hammock ? Town.HammockWait : Town.MassageWait)),
        RestResult.Rested => Loc.T("rest.rested", Sim.Pet.Name),
        RestResult.NoNuts => Loc.T("rest.poor", RestCatalog.MassageNuts),
        _ => Loc.T("rest.closed", Sim.Pet.Name),
    };

    // ---------------- Los carteles ----------------

    private void SpringSign()
    {
        Note(Town.SoakLeft >= RestCatalog.SpringEnergy - 0.5f
            ? Loc.T("rest.spring_sign", (int)RestCatalog.SpringEnergy)
            : Town.SoakLeft >= 0.5f ? Loc.T("rest.spring_left", (int)MathF.Ceiling(Town.SoakLeft)) : Loc.T("rest.spring_done", Sim.Pet.Name));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Bath, Loc.T("rest.spring_go"), () => StartRest(RestKind.Spring)),
            new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }),
        });
    }

    private void HammockSign()
    {
        Note(Loc.T("rest.hammock_sign", RestCatalog.HammockMin, RestCatalog.HammockMax, RestCatalog.HammockHours));
        var can = Town.CanNap();
        if (can != RestResult.Ok)
        {
            Village.Talk.Say(Sim.Pet.Name, MoogleColor, RestWhy(RestKind.Hammock, can), true);
            return;
        }

        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Moon, Loc.T("rest.hammock_go"), () => StartRest(RestKind.Hammock)),
            new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }),
        });
    }

    private void CampSign()
    {
        Note(Loc.T("rest.camp_sign", RestCatalog.FireEnergy, RestCatalog.FireBranches, Town.Branches));
        var can = Town.CanCamp(RestView.CampHour(Config));
        if (can != RestResult.Ok)
        {
            Village.Talk.Say(Sim.Pet.Name, MoogleColor, RestWhy(RestKind.Campfire, can), true);
            return;
        }

        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Fire, Loc.T("rest.camp_go"), () => StartRest(RestKind.Campfire)),
            new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }),
        });
    }

    /// <summary>A extender el mantel; si no se puede, dice por qué debajo de la escena.</summary>
    private void GoPicnic()
    {
        if (GardenScene.GameActive)
            return;
        var can = Town.CanPicnic();
        if (can == RestResult.Ok)
            StartRest(RestKind.Picnic);
        else
            (message, messageUntil) = (RestWhy(RestKind.Picnic, can), DateTime.UtcNow.AddSeconds(5));
    }

    /// <summary>El masaje: se paga, se descansa y se ve. Si no se puede, Nacarina lo explica.</summary>
    private void Massage(string nb)
    {
        var can = Town.Massage();
        if (can == RestResult.Ok)
        {
            Service.Sounds.Play(SoundCue.Coin);
            StartRest(RestKind.Massage);
            return;
        }

        Speak(nb, can switch
        {
            RestResult.Wait => Loc.T("rest.nurse_wait", GardenView.GardenTime(Town.MassageWait)),
            RestResult.NoNuts => Loc.T("rest.nurse_poor", RestCatalog.MassageNuts),
            _ => Loc.T("rest.nurse_fine", Sim.Pet.Name),
        });
        Village.Talk.Then(() => TalkMenu(nb));
    }

    /// <summary>La tarjeta del masaje en la caracola.</summary>
    private void MassageCard()
    {
        var can = Town.CanMassage();
        using var card = Card("##massage", can == RestResult.Ok);
        var go = Loc.T("rest.massage_go");
        card.Body(46 * S, SideWidth(go), () => ArtBox(46 * S, v => RestArt(v, "massage", Time), 52), () =>
        {
            ImGui.TextColored(Gold, Loc.T("rest.massage"));
            ImGui.TextWrapped(Loc.T("rest.massage_about", RestCatalog.MassageEnergy, RestCatalog.MassageMinutes));
            if (Town.MassageWait > 0)
                ImGui.TextColored(Bad, Loc.T("sea.heal_wait", GardenView.GardenTime(Town.MassageWait)));
            else if (can == RestResult.Rested)
                ImGui.TextColored(Good, Loc.T("rest.rested", Sim.Pet.Name));
        }, () =>
        {
            SidePrice(NutIcon, RestCatalog.MassageNuts.ToString(), Sim.Profile.Nuts >= RestCatalog.MassageNuts ? Gold : Bad);
            if (SideButton(go, can == RestResult.Ok, true))
                Massage(SeaCatalog.Nurse);
        });
    }

    /// <summary>El dibujo de cada descanso en las tarjetas y en el tutorial. Unas 52 unidades de lado.</summary>
    internal static void RestArt(Vg v, string id, float t)
    {
        switch (id)
        {
            case "spring":
                v.Ellipse(0, 12, 25, 11, Vg.Col(172, 164, 168), Craft.L, 1.6f);
                v.Ellipse(0, 11, 20, 7.6f, Vg.Col(120, 208, 206));
                v.Ellipse(-4, 8.6f, 12, 3, Vg.Col(200, 244, 236));
                ScenePainter.RubberDuck(v.At(new Vector2(3, 12), 0, 0.62f), t, 0);
                for (var i = 0; i < 3; i++)
                {
                    var k = ((t * 0.3f) + (i / 3f)) % 1;
                    v.Soft(-13 + (i * 13), 4 - (k * 24), 8 + (k * 4), 7 + (k * 3), Craft.White, 0.75f * MathF.Sin(k * MathF.PI));
                }

                break;
            case "hammock":
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 23, 22, s * 25, 4, s * 21, -14, Craft.L, 5);
                    v.Curve(s * 23, 22, s * 25, 4, s * 21, -14, Vg.Col(186, 138, 92), 3);
                    for (var i = -2; i <= 2; i++)
                        MogPainter.Leaf(v.At(new Vector2(s * 21, -14), i * 0.9f), new Vector2(0, -13), 2.4f, i % 2 == 0 ? Vg.Col(92, 164, 84) : Vg.Col(120, 188, 96), Craft.L);
                }

                ScenePainter.HammockNet(v.At(new Vector2(0, 7), MathF.Sin(t * 1.4f) * 0.05f), 21, 7, t, true);
                break;
            case "picnic":
                v.Ellipse(0, 17, 26, 8, Vg.Col(255, 250, 238), Craft.L, 1.6f);
                for (var i = -2; i <= 2; i++)
                    v.Ellipse(i * 9.4f, 17 + (MathF.Abs(i) % 2 * 2) - 1, 3.6f, 2.2f, ScenePainter.PicnicCloth);
                ScenePainter.PicnicBasket(v.At(new Vector2(0, 16), 0, 0.72f), t);
                break;
            case "camp":
                ScenePainter.CampPit(v.At(new Vector2(0, 14), 0, 0.52f), 3, 0.92f, t);
                ScenePainter.MarshStick(v, new Vector2(26, -2), new Vector2(3, -10), 0.84f, t, false, 0.8f);
                break;
            case "massage":
                PaissaPainter.Nurse(v.At(new Vector2(0, 22), 0, 0.72f), false, t, false);
                v.Heart(17, -14 + MathF.Sin(t * 2.4f), 5, Vg.Col(236, 84, 110));
                break;
            case "paissa":
                PaissaPainter.Draw(v.At(new Vector2(0, 21), 0, 0.74f), PaissaPainter.Pose.Sleep, t);
                v.Text(12, -22 + MathF.Sin(t * 1.6f), "Z", Vg.Col(120, 130, 210), 11);
                break;
            case "bed":
                Craft.Wood(v, -23, -12, -18, 18, Craft.Oak, 1.6f, true, 1.5f);
                Craft.Wood(v, 18, -3, 23, 18, Craft.Oak, 1.6f, true, 1.5f);
                Craft.Wood(v, -20, 6, 20, 13, Craft.Oak, 1.6f, false, 1.5f);
                Craft.Pillow(v, -10, -1, 15, 11, Craft.White, Vg.Col(140, 206, 220));
                Craft.Quilt(v, -4, 20, -5, 9, Vg.Col(108, 148, 206), Vg.Col(255, 250, 240), 1);
                break;
            default:
                // La luna: dormir.
                v.Fan(new Vector2(-7, 2), Craft.Soft(new(7, -19), new(-9, -17), new(-18, -2), new(-11, 14), new(5, 19), new(14, 12), new(1, 9), new(-5, -2), new(-1, -12)), Vg.Col(255, 222, 120), Craft.L, 1.7f);
                v.Star(13, -8, 5, Vg.Col(255, 240, 180), t * 0.3f);
                v.Star(18, 6, 3, Vg.Col(255, 240, 180), 1);
                break;
        }
    }

    // ---------------- El rato que dura ----------------

    private void DrawRest(Vector2 size, float dt)
    {
        var view = rest!;
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##rest", size);
        var click = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var key = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput && ImGui.IsKeyPressed(ImGuiKey.Space, false);
        dl.PushClipRect(min, min + size, true);
        view.Held = ImGui.IsItemActive() || (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput && ImGui.IsKeyDown(ImGuiKey.Space));
        view.Draw(dl, min, size, dt, ImGui.GetMousePos(), click, key);
        RestHud(dl, min, size, view);
        if (view is { Kind: RestKind.Picnic, Food: null, Clock: > 0.9f })
            PicnicCard(dl, min, size, view, click);
        dl.PopClipRect();
        RestButtons(size.X, view);
        if (view.Over)
            EndRest();
    }

    private void RestHud(ImDrawListPtr dl, Vector2 min, Vector2 size, RestView view)
    {
        if (view.Dreaming)
            return;
        var pad = 6 * S;
        var gold = Vg.Col(255, 214, 110);
        var at = min + new Vector2(pad);
        var (icon, tint) = view.Kind switch
        {
            RestKind.Spring => (FontAwesomeIcon.Bath, Vg.Col(150, 226, 230)),
            RestKind.Hammock => (FontAwesomeIcon.UmbrellaBeach, Vg.Col(255, 206, 140)),
            RestKind.Picnic => (FontAwesomeIcon.Utensils, Vg.Col(176, 230, 150)),
            RestKind.Campfire => (FontAwesomeIcon.Fire, Vg.Col(255, 176, 96)),
            _ => (FontAwesomeIcon.HandHoldingHeart, Vg.Col(255, 170, 186)),
        };
        var row = SeaTag(dl, at, icon, Loc.T("rest.name_" + view.Kind.ToString().ToLowerInvariant()), tint);
        view.TagEnd = (row.X + pad) * RestView.Tall / size.Y;
        at.Y += row.Y + (3 * S);
        SeaTag(dl, at, FontAwesomeIcon.Bolt, $"{(int)Sim.Pet.Energy}/100", gold);

        var side = min + new Vector2(size.X - pad, pad);
        switch (view.Kind)
        {
            case RestKind.Spring:
            {
                var had = RestCatalog.SpringEnergy - Town.SoakLeft;
                SeaTag(dl, side, FontAwesomeIcon.Tint, Loc.T("rest.today", (int)MathF.Round(had), (int)RestCatalog.SpringEnergy), Vg.Col(150, 226, 230), 0, true);
                break;
            }

            case RestKind.Hammock when !view.Finished:
                SeaTag(dl, side, FontAwesomeIcon.Bolt, "+" + RestCatalog.NapEnergy(view.Score), gold, 0, true);
                if (view.Clock < 6.2f)
                    SceneHint(dl, min, size, Loc.T("rest.hammock_how"), false, 12);
                break;
            case RestKind.Hammock:
                NapCard(dl, min, size, view);
                break;
            case RestKind.Picnic when view.Food != null:
                SeaTag(dl, side, RestView.StarryNow ? FontAwesomeIcon.Star : FontAwesomeIcon.Cloud, view.SkyFound >= RestView.SkyGoal ? view.SkyFound.ToString() : $"{view.SkyFound}/{RestView.SkyGoal}", view.SkyFound >= RestView.SkyGoal ? gold : Vg.Col(214, 236, 255), 0, true);
                if (view.SkyFound == 0 && view.Served is > 1 and < 14)
                    SceneHint(dl, min, size, Loc.T(RestView.StarryNow ? "rest.picnic_stars" : "rest.picnic_how"), false, 12);
                break;
            case RestKind.Picnic:
                break;
            case RestKind.Campfire when !view.Lit:
                SceneHint(dl, min, size, Loc.T("rest.camp_light"), false, 12);
                break;
            case RestKind.Campfire:
                SeaTag(dl, side, FontAwesomeIcon.Bolt, "+" + RestCatalog.FireEnergy, gold, 0, true);
                if (view.Joy > 0)
                    SeaTag(dl, side + new Vector2(0, row.Y + (3 * S)), FontAwesomeIcon.Smile, "+" + view.Joy, Vg.Col(255, 170, 186), 0, true);
                if (view is { Toasted: 0, Held: false, Clock: < 40 })
                    SceneHint(dl, min, size, Loc.T("rest.camp_how"), false, 12);
                break;
            default:
                SeaTag(dl, side, FontAwesomeIcon.Bolt, "+" + RestCatalog.MassageEnergy, gold, 0, true);
                if (view.Clock is > 2.4f and < 6)
                    SceneHint(dl, min, size, Loc.T("rest.massage_how"), false, 12);
                break;
        }
    }

    /// <summary>Lo que ha descansado en la siesta.</summary>
    private void NapCard(ImDrawListPtr dl, Vector2 min, Vector2 size, RestView view)
    {
        var title = Loc.T(view.Score >= 0.85f ? "rest.nap_best" : view.Score >= 0.5f ? "rest.nap_fine" : "rest.nap_poor");
        var got = Loc.T("rest.nap_got", (int)view.Gained);
        var next = Loc.T("rest.nap_next", RestCatalog.HammockHours);
        var line = ImGui.GetTextLineHeight();
        var px = ImGui.GetFontSize() * 1.25f;
        var wide = Math.Min(size.X - (20 * S), Math.Max(Measure(title, px).X, Math.Max(ImGui.CalcTextSize(got).X, ImGui.CalcTextSize(next).X)) + (40 * S));
        var foot = WrapToWidth(next, wide - (24 * S));
        var tall = (line * (2.5f + foot.Count)) + (24 * S);
        var at = min + new Vector2((size.X - wide) / 2, size.Y - tall - (10 * S));
        var end = at + new Vector2(wide, tall);
        var blue = Vg.Col(92, 150, 190);
        dl.AddRectFilled(at + new Vector2(0, 4 * S), end + new Vector2(0, 5 * S), Vg.Col(0, 0, 0, 90), 13 * S);
        dl.AddRectFilled(at, end, Vg.Col(255, 249, 234), 13 * S);
        dl.AddRect(at, end, blue, 13 * S, ImDrawFlags.None, 3 * S);
        dl.AddRect(at + new Vector2(4 * S), end - new Vector2(4 * S), Vg.WithAlpha(blue, 0.4f), 10 * S, ImDrawFlags.None, 1.2f * S);
        var y = at.Y + (9 * S);
        Write(dl, title, px, new Vector2(at.X + ((wide - Measure(title, px).X) / 2), y), Vg.Col(48, 104, 146));
        y += (line * 1.35f) + (3 * S);
        dl.AddText(new Vector2(at.X + ((wide - ImGui.CalcTextSize(got).X) / 2), y), Vg.Col(176, 118, 30), got);
        y += line + (3 * S);
        foreach (var l in foot)
        {
            dl.AddText(new Vector2(at.X + ((wide - ImGui.CalcTextSize(l).X) / 2), y), Vg.Col(120, 98, 84), l);
            y += line;
        }
    }

    private int picnicPage;

    /// <summary>La despensa, encima del prado: se elige qué se pone en el mantel.</summary>
    private void PicnicCard(ImDrawListPtr dl, Vector2 min, Vector2 size, RestView view, bool click)
    {
        var foods = Town.PicnicFoods.OrderByDescending(f => f.Id == Sim.Pet.FavoriteFood).ThenByDescending(f => f.Hunger).ToList();
        if (foods.Count == 0)
        {
            EndRest();
            return;
        }

        var cell = 46 * S;
        var gap = 5 * S;
        var pad = 11 * S;
        var title = Loc.T("rest.picnic_pick");
        var titleLines = WrapToWidth(title, size.X - (16 * S) - (pad * 2));
        var line = ImGui.GetTextLineHeight();
        var cols = Math.Clamp((int)((size.X - (16 * S) - (pad * 2) + gap) / (cell + gap)), 3, 8);
        var rows = foods.Count > cols && size.Y > 230 * S ? 2 : 1;
        var paged = foods.Count > cols * rows;
        var per = paged ? (cols * rows) - 2 : cols * rows;
        var pages = Math.Max(1, (foods.Count + per - 1) / per);
        picnicPage = Math.Clamp(picnicPage, 0, pages - 1);
        var shown = foods.Skip(picnicPage * per).Take(per).ToList();
        var across = paged ? cols : Math.Min(cols, foods.Count);
        var grid = (across * (cell + gap)) - gap;
        var wide = Math.Max(grid, titleLines.Max(l => ImGui.CalcTextSize(l).X)) + (pad * 2);
        var tall = (titleLines.Count * line) + (7 * S) + (rows * (cell + gap)) - gap + (pad * 2);
        var at = min + new Vector2((size.X - wide) / 2, size.Y - tall - (8 * S));
        var end = at + new Vector2(wide, tall);
        var edge = ScenePainter.PicnicCloth;
        dl.AddRectFilled(at + new Vector2(0, 4 * S), end + new Vector2(0, 5 * S), Vg.Col(0, 0, 0, 90), 13 * S);
        dl.AddRectFilled(at, end, Vg.Col(255, 249, 234), 13 * S);
        dl.AddRect(at, end, edge, 13 * S, ImDrawFlags.None, 3 * S);
        dl.AddRect(at + new Vector2(4 * S), end - new Vector2(4 * S), Vg.WithAlpha(edge, 0.4f), 10 * S, ImDrawFlags.None, 1.2f * S);
        for (var i = 0; i < titleLines.Count; i++)
            dl.AddText(new Vector2(at.X + ((wide - ImGui.CalcTextSize(titleLines[i]).X) / 2), at.Y + pad + (i * line)), Vg.Col(104, 62, 44), titleLines[i]);

        var mouse = ImGui.GetMousePos();
        var hovering = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var from = new Vector2(at.X + ((wide - grid) / 2), at.Y + pad + (titleLines.Count * line) + (7 * S));
        for (var i = 0; i < shown.Count + (paged ? 2 : 0); i++)
        {
            // En la última fila, las dos últimas casillas son las flechas.
            var arrow = i - shown.Count;
            var slot = arrow < 0 ? i : (cols * rows) - 2 + arrow;
            var p = from + new Vector2((slot % across) * (cell + gap), (slot / across) * (cell + gap));
            var q = p + new Vector2(cell);
            var over = hovering && mouse.X >= p.X && mouse.X < q.X && mouse.Y >= p.Y && mouse.Y < q.Y;
            Slot(dl, p, q, over);
            if (over)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (arrow >= 0)
            {
                CenteredIcon(dl, arrow == 0 ? FontAwesomeIcon.ChevronLeft : FontAwesomeIcon.ChevronRight, (p + q) / 2, line, Vg.Col(255, 236, 190));
                if (over && click)
                    picnicPage = (picnicPage + (arrow == 0 ? pages - 1 : 1)) % pages;
                continue;
            }

            var food = shown[i];
            ItemPainter.Icon(new Vg(dl, (p + q) / 2, cell / 40f), food.Id, Time);
            var count = "x" + Sim.PantryCount(food.Id);
            var small = ImGui.GetFontSize() * 0.86f;
            WriteOutlined(dl, count, small, q - new Vector2((ImGui.CalcTextSize(count).X * 0.86f) + (3 * S), small + (2 * S)), Vg.Col(255, 255, 255), Vg.Col(40, 28, 40), 1.2f * S);
            if (food.Id == Sim.Pet.FavoriteFood)
                new Vg(dl, p + new Vector2(8 * S), S).Heart(0, 0, 5, Vg.Col(236, 84, 110));
            if (!over)
                continue;
            WrapTip(FoodTip(food.Id));
            if (click && !view.Serve(food.Id))
                Service.Sounds.Play(SoundCue.Sad);
        }
    }

    private void RestButtons(float width, RestView view)
    {
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (3 * S));
        var gap = 6 * S;
        Vector2 Wide(int n) => new((width - (gap * (n - 1))) / n, GameButtonHeight);
        switch (view.Kind)
        {
            case RestKind.Spring:
                var chat = Loc.T(view.Talking ? "rest.next" : "rest.chat");
                var leave = Loc.T("rest.leave");
                GameRow = new[] { chat, leave };
                if (GameButton("restchat", FontAwesomeIcon.Comments, chat, AgainColor, Wide(2), false, true, Loc.T("rest.chat_tip")))
                    view.Chat();
                ImGui.SameLine(0, gap);
                if (GameButton("restleave", FontAwesomeIcon.DoorOpen, leave, ExitColor, Wide(2), Town.SoakLeft <= 0, true, Loc.T("rest.leave_tip")))
                    EndRest();
                GameRow = Array.Empty<string>();
                break;
            case RestKind.Picnic when view.Food == null:
                if (GameButton("picnicback", FontAwesomeIcon.DoorOpen, Loc.T("rest.picnic_back"), ExitColor, Wide(1), false, true, Loc.T("rest.picnic_back_tip")))
                    EndRest();
                break;
            case RestKind.Campfire when !view.Lit:
                if (GameButton("campback", FontAwesomeIcon.DoorOpen, Loc.T("rest.camp_back"), ExitColor, Wide(1), false, true, Loc.T("rest.camp_back_tip")))
                    EndRest();
                break;
            case RestKind.Picnic or RestKind.Campfire:
                var fire = view.Kind == RestKind.Campfire;
                var more = Loc.T(view.Talking ? "rest.next" : fire && view.StoriesLeft ? "rest.camp_story" : "rest.chat");
                var end = Loc.T(fire ? "rest.camp_leave" : "rest.picnic_leave");
                GameRow = new[] { more, end };
                if (GameButton("resttalk", FontAwesomeIcon.Comments, more, AgainColor, Wide(2), false, true, Loc.T(fire ? "rest.camp_story_tip" : "rest.picnic_chat_tip")))
                    view.Chat();
                ImGui.SameLine(0, gap);
                if (GameButton("restpack", FontAwesomeIcon.DoorOpen, end, ExitColor, Wide(2), fire ? view.Toasted >= RestView.Marshes : view.Emptied, true, Loc.T(fire ? "rest.camp_leave_tip" : "rest.picnic_leave_tip")))
                    EndRest();
                GameRow = Array.Empty<string>();
                break;
            case RestKind.Hammock when view.Finished:
                if (GameButton("restup", FontAwesomeIcon.Sun, Loc.T("rest.up"), AgainColor, Wide(1), true))
                    EndRest();
                break;
            case RestKind.Hammock when view.Dreaming:
                if (GameButton("restwake", FontAwesomeIcon.Sun, Loc.T("act.wake"), AgainColor, Wide(1)))
                    view.WakeUp();
                break;
            case RestKind.Hammock:
                if (GameButton("restquit", FontAwesomeIcon.DoorOpen, Loc.T("rest.quit"), ExitColor, Wide(1), false, true, Loc.T("rest.quit_tip")))
                    EndRest();
                break;
            default:
                if (GameButton("restdone", view.Finished ? FontAwesomeIcon.Smile : FontAwesomeIcon.DoorOpen, Loc.T(view.Finished ? "rest.massage_done" : "rest.leave_massage"), view.Finished ? AgainColor : ExitColor, Wide(1), view.Finished))
                    EndRest();
                break;
        }
    }
}
