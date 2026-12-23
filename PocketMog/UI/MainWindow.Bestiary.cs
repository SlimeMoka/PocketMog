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
        // Las que tienen premio van delante, para no tener que buscarlas.
        var creatures = BestiaryCatalog.Creatures.OrderBy(c => Adv.CanClaimBestiary(c) ? 0 : 1).ToArray();
        var seen = creatures.Count(Adv.Seen);
        Section(Loc.T("best.title"), FontAwesomeIcon.Paw, Loc.T("best.note", seen, creatures.Length));
        using (ImRaii.TextWrapPos(0))
            ImGui.TextColored(Gold, Loc.T("adv.best_count", seen, Adv.BestiaryBronze, Adv.BestiaryGold, creatures.Length, Adv.BestiarySilver));
        var prizes = Adv.BestiaryPrizes;
        if (prizes > 0)
        {
            using (ImRaii.TextWrapPos(0))
                ImGui.TextColored(Good, PrizesText(prizes));
        }

        ImGui.Spacing();

        // Fichas en rejilla: tantas columnas como quepan (al menos una).
        var style = ImGui.GetStyle();
        var cardW = 168 * S;
        var cardH = 218 * S;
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
        Plate(dl, pos, pos + size, BoardColor, LabelSeed(id), 0, 1.2f, 8, 0.8f);
        dl.AddRect(pos, pos + size, border, 8 * S, ImDrawFlags.None, (tier > 0 ? 2f : 1f) * S);
        if (!ImGui.IsRectVisible(pos, pos + size))
        {
            ImGui.Dummy(size);
            return;
        }

        // Con premio sin recoger, el borde brilla en dorado.
        if (claimed < tier)
        {
            var pulse = 0.5f + (0.5f * MathF.Sin(t * 5));
            for (var k = 2; k >= 1; k--)
            {
                var e = new Vector2(k * 1.6f * S);
                dl.AddRect(pos - e, pos + size + e, Vg.Col(255, 200, 70, (int)((60 + (90 * pulse)) / k)), (8 * S) + e.X, ImDrawFlags.None, 2 * S);
            }

            dl.AddRect(pos, pos + size, Vg.Col(255, 214, 96), 8 * S, ImDrawFlags.None, 2.4f * S);
        }

        // Dibujo: la criatura en el sitio donde vive; si aún no la ha visto, solo su sombra.
        var art = new Vector2(size.X, 104 * S);
        var (a, b) = (pos + new Vector2(6 * S), pos + new Vector2(size.X - (6 * S), art.Y - (3 * S)));
        var home = BestiaryCatalog.PlacesOf(id).First().Id;
        SceneThumbs.Draw(dl, a, b, home, (p, q) => AdventurePainter.Place(dl, p, q, home, 2, 0, 13));
        dl.AddRectFilled(a, b, seen ? Vg.Col(255, 250, 235, 46) : Vg.Col(20, 16, 34, 150));
        dl.PushClipRect(a, b, true);
        var from = dl.VtxBuffer.Size;
        AdventurePainter.EnemyIn(dl, a, b - a, id, seen ? t : 0.4f, 1.2f * S);
        if (!seen)
        {
            Shade(dl, from, Vg.Col(16, 12, 28));
            WriteOutlined(dl, "?", ImGui.GetFontSize() * 2.2f, ((a + b) / 2) - (Measure("?", ImGui.GetFontSize() * 2.2f) / 2), Vg.Col(255, 240, 206), Vg.Col(20, 14, 30, 230), 1.6f * S);
        }

        dl.PopClipRect();
        PictureFrame(dl, a - new Vector2(S), b + new Vector2(S));

        // Las tres medallas: las que le faltan, en gris.
        for (var i = 0; i < BestiaryCatalog.Tiers.Length; i++)
        {
            var c = new Vector2(b.X - ((57 - (i * 21)) * S), a.Y + (13 * S));
            from = dl.VtxBuffer.Size;
            FishPainter.Medal(new Vg(dl, c, 0.92f * S), (FishQuality)i, t);
            if (tier <= i)
                Shade(dl, from, Vg.Col(96, 88, 96), 0.75f);
        }

        ImGui.SetCursorScreenPos(pos + new Vector2(8 * S, art.Y + (2 * S)));
        var inner = size.X - (16 * S);
        ImGui.BeginGroup();
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + inner))
        {
            ImGui.TextColored(seen ? Gold : Dim, seen ? SkillText.Foe(id) : "???");
            ImGui.TextUnformatted(Loc.T("adv.best_wins", wins));

            // Barra hasta el siguiente nivel.
            var next = tier < BestiaryCatalog.Tiers.Length ? BestiaryCatalog.Tiers[tier] : BestiaryCatalog.Tiers[^1];
            var prev = tier == 0 ? 0 : BestiaryCatalog.Tiers[tier - 1];
            var frac = tier >= BestiaryCatalog.Tiers.Length ? 1f : Math.Clamp((wins - prev) / (float)(next - prev), 0, 1);
            var bar = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(inner, 9 * S));
            NeedPainter.Tube(dl, bar, bar + new Vector2(inner, 9 * S), tier >= 3 ? Vg.Col(250, 206, 92) : Vg.Col(140, 204, 128), frac, 0, t, (int)(LabelSeed(id) % 50));
            ImGui.TextColored(Dim, tier >= BestiaryCatalog.Tiers.Length ? Loc.T("adv.best_done") : Loc.T("adv.best_next", Loc.T("adv.best_tier" + (tier + 1)), next));

            if (claimed < tier)
            {
                var (nuts, stamps) = BestiaryCatalog.Rewards[claimed];
                if (GameButton("claim" + id, FontAwesomeIcon.Gift, Loc.T("adv.best_claim", Loc.T("adv.best_tier" + (claimed + 1))), AgainColor, new Vector2(inner, 30 * S), true, true, Loc.T("adv.best_reward", nuts, stamps)))
                {
                    var got = Adv.ClaimBestiary(id);
                    if (got.Nuts > 0)
                    {
                        message = Loc.T("adv.best_got", got.Nuts, got.Stamps);
                        messageUntil = DateTime.UtcNow.AddSeconds(4);
                        Service.Sounds.Play(Game.SoundCue.Coin);
                    }
                }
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

    /// <summary>Tiñe lo que se ha dibujado desde <paramref name="from"/>, sin tocar su transparencia.</summary>
    private static unsafe void Shade(ImDrawListPtr dl, int from, uint col, float strength = 1)
    {
        var p = (ImDrawVert*)dl.VtxBuffer.Data;
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            var c = p[i].Col;
            p[i].Col = (Vg.Mix(c | 0xFF000000, col, strength) & 0x00FFFFFF) | (c & 0xFF000000);
        }
    }
}
