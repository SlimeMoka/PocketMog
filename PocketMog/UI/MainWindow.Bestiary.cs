using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Aventura > Bestiario: una ficha por criatura (dibujada si ya la ha visto) con sus victorias, dónde vive y
/// los premios de bronce, plata y oro (10, 50 y 200 victorias).
/// </summary>
public sealed partial class MainWindow
{
    private void AdventureBestiary()
    {
        var creatures = BestiaryCatalog.Creatures;
        using (ImRaii.TextWrapPos(0))
        {
            ImGui.TextColored(Dim, Loc.T("adv.best_intro", BestiaryCatalog.Tiers[0], BestiaryCatalog.Tiers[1], BestiaryCatalog.Tiers[2]));
            ImGui.TextColored(Gold, Loc.T("adv.best_count", creatures.Count(Adv.Seen), Adv.BestiaryBronze, Adv.BestiaryGold, creatures.Length));
        }

        ImGui.Spacing();

        // Fichas en rejilla: tantas columnas como quepan (al menos una).
        var style = ImGui.GetStyle();
        var cardW = 168 * S;
        var cardH = 196 * S;
        var avail = ImGui.GetContentRegionAvail().X;
        var cols = Math.Max(1, (int)((avail + style.ItemSpacing.X) / (cardW + style.ItemSpacing.X)));
        cardW = Math.Max(cardW, ((avail + style.ItemSpacing.X) / cols) - style.ItemSpacing.X);
        var t = (float)Service.Now;
        for (var i = 0; i < creatures.Length; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine();
            BestiaryCard(creatures[i], new Vector2(cardW, cardH), t);
        }
    }

    private void BestiaryCard(string id, Vector2 size, float t)
    {
        using var pid = ImRaii.PushId(id);
        var seen = Adv.Seen(id);
        var wins = Adv.Defeated(id);
        var tier = Adv.BestiaryTier(id);
        var claimed = Adv.BestiaryClaimedTier(id);
        var dl = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var border = tier >= 3 ? Vg.Col(255, 210, 90) : tier == 2 ? Vg.Col(200, 205, 220) : tier == 1 ? Vg.Col(205, 140, 80) : Vg.Col(255, 255, 255, 40);
        dl.AddRectFilled(pos, pos + size, Vg.Col(255, 255, 255, 12), 8 * S);
        dl.AddRect(pos, pos + size, border, 8 * S, ImDrawFlags.None, (tier > 0 ? 2f : 1f) * S);

        // Dibujo: la criatura si ya la ha visto; si no, una interrogación.
        var art = new Vector2(size.X, 82 * S);
        var feet = pos + new Vector2(size.X / 2, art.Y - (6 * S));
        dl.PushClipRect(pos, pos + art, true);
        if (seen)
            AdventurePainter.Enemy(new Vg(dl, feet, 1.15f * S), id, t);
        else
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 2.2f, pos + new Vector2((size.X - (ImGui.CalcTextSize("?").X * 2.2f)) / 2, 18 * S), Vg.Col(170, 170, 180, 160), "?");
        dl.PopClipRect();

        ImGui.SetCursorScreenPos(pos + new Vector2(8 * S, art.Y + (2 * S)));
        var inner = size.X - (16 * S);
        ImGui.BeginGroup();
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + inner))
        {
            ImGui.TextColored(seen ? Gold : Dim, seen ? Loc.T("adv.enemy." + id) : "???");
            ImGui.TextUnformatted(Loc.T("adv.best_wins", wins));

            // Barra hasta el siguiente nivel.
            var next = tier < BestiaryCatalog.Tiers.Length ? BestiaryCatalog.Tiers[tier] : BestiaryCatalog.Tiers[^1];
            var prev = tier == 0 ? 0 : BestiaryCatalog.Tiers[tier - 1];
            var frac = tier >= BestiaryCatalog.Tiers.Length ? 1f : Math.Clamp((wins - prev) / (float)(next - prev), 0, 1);
            using (ImRaii.PushColor(ImGuiCol.PlotHistogram, tier >= 3 ? new Vector4(1f, 0.82f, 0.35f, 1) : new Vector4(0.55f, 0.8f, 0.5f, 1)))
                ImGui.ProgressBar(frac, new Vector2(inner, 8 * S), string.Empty);
            ImGui.TextColored(Dim, tier >= BestiaryCatalog.Tiers.Length ? Loc.T("adv.best_done") : Loc.T("adv.best_next", Loc.T("adv.best_tier" + (tier + 1)), next));

            if (claimed < tier)
            {
                var (nuts, stamps) = BestiaryCatalog.Rewards[claimed];
                if (IconButton(FontAwesomeIcon.Gift, Loc.T("adv.best_claim", Loc.T("adv.best_tier" + (claimed + 1)))))
                {
                    var got = Adv.ClaimBestiary(id);
                    if (got.Nuts > 0)
                    {
                        message = Loc.T("adv.best_got", got.Nuts, got.Stamps);
                        messageUntil = DateTime.UtcNow.AddSeconds(4);
                        Service.Sounds.Play(Game.SoundCue.Coin);
                    }
                }

                if (ImGui.IsItemHovered())
                    WrapTip(Loc.T("adv.best_reward", nuts, stamps));
            }
        }

        ImGui.EndGroup();

        // Al pasar el ratón: dónde vive.
        ImGui.SetCursorScreenPos(pos);
        ImGui.Dummy(size);
        if (ImGui.IsItemHovered() && !ImGui.IsAnyItemActive())
        {
            var places = string.Join(", ", BestiaryCatalog.PlacesOf(id).Select(p => Loc.T("butler.place", Loc.T("adv.place." + p.Id), p.Level)));
            WrapTip(seen ? Loc.T("adv.best_where", places) : Loc.T("adv.best_unseen", places));
        }
    }
}
