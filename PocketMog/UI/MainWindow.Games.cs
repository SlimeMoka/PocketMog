using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using PocketMog.UI.Games;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Pestaña Juegos: los de uno, cada uno en su tarjeta con dibujo, y aparte los que se juegan contra un rival.</summary>
public sealed partial class MainWindow
{
    private const int SoloSub = 0;
    private const int RivalSub = 1;

    private int gamesSub;

    private static string GameKey(MinigameKind kind) => kind switch
    {
        >= MinigameKind.Tennis => "duo." + kind,
        _ => "game." + kind.ToString().ToLowerInvariant(),
    };

    private static string LevelName(GameDifficulty d) => Loc.T("diff." + d.ToString().ToLowerInvariant());

    /// <summary>Tamaño de la escena mientras se juega: ancha, pero dejando sitio a la pantalla de la derecha.</summary>
    private static Vector2 GameSceneSize(float all, float rest, float wide)
    {
        var w = Math.Max(wide, Math.Min(Math.Clamp(all * 0.5f, 300 * S, 660 * S), Math.Max(200 * S, rest - (230 * S))));
        var room = Math.Max(210 * S, ImGui.GetContentRegionAvail().Y - UiKit.GameButtonHeight - (16 * S));
        return new Vector2(w, Math.Clamp(w / 1.45f, w / 1.82f, Math.Max(w / 1.82f, room)));
    }

    /// <summary>El juego en grande: todo el ancho libre, con la misma proporción de siempre y sin que los botones de debajo se salgan.</summary>
    private static Vector2 BigGameSize(float rest)
    {
        var room = Math.Max(210 * S, ImGui.GetContentRegionAvail().Y - UiKit.GameButtonHeight - (18 * S));
        var w = Math.Min(rest, room * 1.82f);
        return new Vector2(w, Math.Min(room, w / 1.45f));
    }

    /// <summary>A la izquierda se ve la casa en una pantalla donde manda ella: ahí se puede agrandar. En la tienda y las listas, no, que necesitan el sitio.</summary>
    private bool HomeOnScreen => tab is CareTab or WardrobeTab or HomeTab;

    /// <summary>Con el ancho que hay, la torre puede verse más grande.</summary>
    private bool towerCanGrow;

    /// <summary>Se ha pulsado agrandar y todavía no se ha soltado el ratón: ese clic no es para la escena.</summary>
    private bool bigHeld;

    /// <summary>El botón de agrandar, arriba a la derecha de una escena. Devuelve si el ratón está encima. <paramref name="why"/>: por qué no se puede ahora.</summary>
    private bool BigToggle(Vector2 min, Vector2 size, bool hovered, bool big, string what, string? why, Action flip)
    {
        var r = WorldHud.BigRect(min, size, big);
        var over = hovered && WorldHud.Inside(ImGui.GetMousePos(), r);
        WorldHud.DrawBig(ImGui.GetWindowDrawList(), r, big, over, why ?? Loc.T(big ? "big.small_tip" : "big." + what), why == null);
        if (over && why == null && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            flip();
            bigHeld = true;
            Config.Save();
        }

        return over;
    }

    /// <summary>El mismo botón en la fila de debajo de la escena, donde no se pulsa sin querer mientras se juega.</summary>
    private bool BigGameButton(string id, bool big, string what, Vector2 size, bool named) =>
        UiKit.GameButton(id, big ? FontAwesomeIcon.CompressArrowsAlt : FontAwesomeIcon.ExpandArrowsAlt, named ? Loc.T(big ? "garden.small" : "garden.big") : string.Empty, UiKit.PlainColor, size, tip: Loc.T(big ? "big.small_tip" : "big." + what));

    /// <summary>Hasta cuándo espera el segundo clic que confirma la salida, y cuándo se pulsó por última vez fuera del juego.</summary>
    private double exitAsk;
    private double strayClick = -9;

    /// <summary>Hay una partida en marcha en la escena, del tipo que sea.</summary>
    private bool InGame => (games.Active != MinigameKind.None && games.Result == null) || fishing != null || hunting != null || gardenView is { GameActive: true } || towerFight != null || ((concert != null || puzzle != null) && TownOnScreen) || AwayOnScreen;

    /// <summary>
    /// Mientras se juega, la cabecera, el menú y la pantalla de la derecha quedan tapados: un clic perdido no toca nada.
    /// Solo responden la escena y los botones que tiene debajo.
    /// </summary>
    private void LockRest(Vector2 head, Vector2 body, float navWidth, Vector2 min, Vector2 max, bool page = true)
    {
        var shake = Math.Max(0, 0.45f - (float)(Service.Now - strayClick));
        var garden = gardenView is { GameActive: true } && games.Active == MinigameKind.None;
        var hit = UiKit.Shield("head", head, new Vector2(max.X, body.Y - (3 * S)));
        hit |= UiKit.Shield("nav", body, new Vector2(body.X + navWidth, max.Y));
        if (towerFight == null && page)
            hit |= UiKit.Shield("page", min, max, Loc.T(rest != null ? "rest.locked" : "games.locked"), Loc.T(concert != null ? "games.locked_concert" : puzzle != null ? "games.locked_puzzle" : voyage != null ? "games.locked_sea" : rest != null ? "games.locked_rest" : garden ? "games.locked_garden" : "games.locked_tip"), shake);
        if (hit)
            strayClick = Service.Now;
    }

    /// <summary>Debajo de la escena: salir (con un segundo clic si la partida sigue) y, al terminar, jugar de nuevo.</summary>
    private void GameButtons(float width)
    {
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (4 * S));
        var gap = 10 * S;
        var h = UiKit.GameButtonHeight;
        if (games.Result == null)
        {
            var sure = Service.Now < exitAsk;
            var bigSize = new Vector2(Math.Min(170 * S, (width - gap) * 0.45f), h);
            var size = new Vector2(Math.Min(width - gap - bigSize.X, 230 * S), h);
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((width - size.X - gap - bigSize.X) / 2));
            var row = ImGui.GetCursorPos();
            ImGui.SetCursorPosX(row.X + size.X + gap);
            if (BigGameButton("gamebig", Config.GamesBig, "games", bigSize, true))
                FlipGames();
            ImGui.SetCursorPos(row);
            if (!UiKit.GameButton("gameexit", FontAwesomeIcon.DoorOpen, Loc.T(sure ? "game.exit_sure" : "game.exit"), sure ? Vg.Lighten(UiKit.ExitColor, 0.12f) : UiKit.ExitColor, size, sure, tip: sure ? null : Loc.T("game.exit_tip")))
                return;
            exitAsk = sure ? 0 : Service.Now + 3;
            if (sure)
                games.Stop();
            return;
        }

        exitAsk = 0;
        var half = new Vector2((width - h - (gap * 2)) / 2, h);
        var can = Sim.CanPlayMinigame;
        var again = UiKit.GameButton("gameagain", FontAwesomeIcon.Redo, Loc.T("game.again"), UiKit.AgainColor, half, true, can, can ? null : Loc.T(Sim.Away ? "res.Away" : "game.tired", Sim.Pet.Name));
        ImGui.SameLine(0, gap);
        var leave = UiKit.GameButton("gameexit", FontAwesomeIcon.DoorOpen, Loc.T("game.exit"), UiKit.ExitColor, half);
        ImGui.SameLine(0, gap);
        if (BigGameButton("gamebig", Config.GamesBig, "games", new Vector2(h), false))
            FlipGames();
        if (leave)
            games.Stop();
        else if (again)
            games.Start(games.Active, games.Difficulty);
    }

    private void FlipGames()
    {
        Config.GamesBig = !Config.GamesBig;
        Config.Save();
    }

    private void DrawGames()
    {
        var tabs = new TileTab[]
        {
            new(FontAwesomeIcon.User, Loc.T("games.tab_solo"), Vg.Col(240, 150, 70), Tip: Hint("games", SoloSub)),
            new(FontAwesomeIcon.UserFriends, Loc.T("games.tab_rivals"), Vg.Col(115, 160, 240), plugin.Link.Requests.Count, Hint("games", RivalSub)),
        };
        gamesSub = TileTabs("gamestabs", tabs, gamesSub);
        UiKit.Line();
        if (Sim.Away)
            ImGui.TextColored(Bad, Loc.T("res.Away", Sim.Pet.Name));
        else if (!Sim.CanPlayMinigame)
            ImGui.TextColored(Bad, Loc.T("game.tired", Sim.Pet.Name));
        GamesToday();
        ImGui.Spacing();
        if (gamesSub == SoloSub)
        {
            GameCards(Minigames.Solo, 262, 3);
            Section(Loc.T("farm.games"), FontAwesomeIcon.Tractor);
            if (Farm.Open)
                GameCards(Minigames.Farm, 262, 3);
            else
                ImGui.TextColored(Dim, Loc.T("farm.games_shut"));
            Section(Loc.T("club.games"), FontAwesomeIcon.UmbrellaBeach);
            if (OutdoorOpen.Length > 0)
                GameCards(OutdoorOpen, 262, 3);
            if (OutdoorOpen.Length < Minigames.Outdoor.Length)
                ImGui.TextColored(Dim, Loc.T(OutdoorOpen.Length > 0 ? "club.games_some" : "club.games_shut"));
            return;
        }

        GameCards(Minigames.Versus, 300, 3);
        ImGui.Spacing();
        DrawPartySection();
    }

    /// <summary>Cuántas partidas de hoy pagan el premio entero y lo que cansa cada una.</summary>
    private void GamesToday()
    {
        var played = Sim.GamesToday;
        var full = Math.Min(played, PetSim.FullPayGames);
        var chips = new ChipRow();
        var rate = Sim.MinigamePayRate;
        if (chips.Add(FontAwesomeIcon.Coins, Vg.Col(240, 200, 90), rate >= 1 ? Loc.T("games.full", PetSim.FullPayGames - full) : Loc.T(rate >= 0.5f ? "games.half" : "games.quarter"), rate >= 1 ? Gold : Dim))
            WrapTip(Loc.T("games.pay_tip", PetSim.FullPayGames, PetSim.FullPayGames * 2));
        if (chips.Add(FontAwesomeIcon.Bolt, Vg.Col(120, 190, 240), Loc.T("games.cost", PetSim.GameEnergy, PetSim.GameHunger)))
            WrapTip(Loc.T("games.cost_tip", Sim.Pet.Name, PetSim.GameMinEnergy));
        Bars.Progress(1 - (full / (float)PetSim.FullPayGames), new Vector2(ImGui.GetContentRegionAvail().X, 8 * S), Vg.Col(240, 200, 90), Loc.T("bar.pay", PetSim.FullPayGames - full, PetSim.FullPayGames));
    }

    /// <summary>Rejilla de juegos: todas las tarjetas de una fila igual de altas y con los botones a la misma altura.</summary>
    private void GameCards(MinigameKind[] kinds, float minWidth, int max)
    {
        using var grid = Cards("##games" + kinds[0], minWidth, max);
        if (!grid.Open)
            return;
        for (var i = 0; i < kinds.Length; i++)
        {
            var row = kinds.Skip(i / grid.Columns * grid.Columns).Take(grid.Columns).ToArray();
            GameCard(grid, kinds[i], row);
        }
    }

    private void GameCard(in CardGrid grid, MinigameKind kind, MinigameKind[] row)
    {
        var active = games.Active == kind && games.Result == null;
        using var card = grid.Next(active);
        if (!card.Visible)
            return;
        using var id = ImRaii.PushId("game" + kind);
        var inner = card.Inner;
        var pos = ImGui.GetCursorScreenPos();
        var banner = new Vector2(inner, Math.Clamp(inner * 0.4f, 78 * S, 138 * S));
        var lit = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(card.Pos, card.Pos + new Vector2(card.Width, card.Height));
        ImGui.Dummy(banner);
        if (ImGui.IsItemVisible())
            GameBanner.Draw(ImGui.GetWindowDrawList(), pos, banner, kind, Service.Look() is { Stage: Stage.Egg } egg ? egg with { Stage = Stage.Baby } : Service.Look(), lit, Time);

        // Nombre y explicación, enteros. Lo que le falte a esta frente a la más larga de su fila se deja en blanco.
        var left = ImGui.GetCursorPosX();
        float TextHeight(MinigameKind k) => ImGui.CalcTextSize(Loc.T(GameKey(k)), false, inner).Y + ImGui.CalcTextSize(Loc.T(GameKey(k) + ".desc"), false, inner).Y;
        using (ImRaii.TextWrapPos(left + inner))
        {
            ImGui.TextColored(Gold, Loc.T(GameKey(kind)));
            ImGui.TextUnformatted(Loc.T(GameKey(kind) + ".desc"));
        }

        var gap = row.Max(TextHeight) - TextHeight(kind);
        if (gap > 0.5f)
            ImGui.Dummy(new Vector2(1, gap - ImGui.GetStyle().ItemSpacing.Y > 0 ? gap - ImGui.GetStyle().ItemSpacing.Y : 0));
        if (Minigames.IsVersus(kind))
            ImGui.TextColored(Dim, Loc.T("duo.vs_bot"));
        LevelButtons(kind, inner);
        if (Minigames.IsVersus(kind))
            PlayersOff(inner);
    }

    /// <summary>Un botón por dificultad con sus estrellas y su récord debajo (o las victorias, si es contra un rival).</summary>
    private void LevelButtons(MinigameKind kind, float inner)
    {
        var levels = Enum.GetValues<GameDifficulty>();
        var gap = 6 * S;
        var w = (inner - (gap * (levels.Length - 1))) / levels.Length;
        var start = ImGui.GetCursorScreenPos();
        var h = ImGui.GetFrameHeight() * 1.12f;
        var line = ImGui.GetTextLineHeight();
        var star = Math.Min(line * 0.92f, w / 3.4f);
        var versus = Minigames.IsVersus(kind);
        var free = Sim.CanPlayMinigame && (games.Active == MinigameKind.None || games.Result != null);
        var dl = ImGui.GetWindowDrawList();
        for (var i = 0; i < levels.Length; i++)
        {
            var d = levels[i];
            var a = start + new Vector2(i * (w + gap), 0);
            ImGui.SetCursorScreenPos(a);
            var on = ImGui.ColorConvertU32ToFloat4(GameHud.LevelColor(d));
            var dark = new Vector4(on.X * 0.72f, on.Y * 0.72f, on.Z * 0.72f, 1);
            using (ImRaii.Disabled(!free))
            using (ImRaii.PushColor(ImGuiCol.Button, dark).Push(ImGuiCol.ButtonHovered, on).Push(ImGuiCol.ButtonActive, on))
            {
                if (UiKit.Button(LevelName(d) + "##" + d, new Vector2(w, h)))
                {
                    games.Start(kind, d);
                    Service.Sounds.Play(SoundCue.Click);
                }
            }

            Sim.Profile.GameBest.TryGetValue(Minigames.Key(kind, d), out var best);
            var y = a.Y + h + (3 * S);
            if (!versus)
            {
                var stars = GameStars.For(kind, d, best);
                for (var k = 0; k < 3; k++)
                {
                    var v = new Vg(dl, new Vector2(a.X + (w / 2) + ((k - 1) * star * 1.08f), y + (line / 2)), star / 20f);
                    GardenPainter.FatStar(v, 0, 0, 9.4f, Vg.Col(38, 24, 26, 200));
                    GardenPainter.FatStar(v, 0, 0, 7.4f, k < stars ? Vg.Col(255, 208, 74) : Vg.Col(112, 98, 98));
                }

                y += line + (2 * S);
            }

            var text = Loc.T(versus ? "games.wins" : "games.best", best);
            if (ImGui.CalcTextSize(text).X > w)
                text = best.ToString();
            dl.AddText(new Vector2(a.X + ((w - ImGui.CalcTextSize(text).X) / 2), y), ImGui.ColorConvertFloat4ToU32(best > 0 ? Gold : Dim), text);
            var end = new Vector2(a.X + w, y + line);
            if (!ImGui.IsWindowHovered() || !ImGui.IsMouseHoveringRect(a, end))
                continue;
            var tip = LevelName(d) + "\n" + Loc.T(versus ? "games.wins" : "games.best", best);
            if (!versus)
            {
                var next = GameStars.Next(kind, d, best);
                tip += "\n" + (next > 0 ? Loc.T("games.next_star", next) : Loc.T("games.all_stars"));
            }

            WrapTip(tip);
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(inner, h + (3 * S) + line + (versus ? 0 : line + (2 * S))));
    }

    /// <summary>Retar a otro jugador, apagado en esta versión: al pasar el ratón se explica.</summary>
    private static void PlayersOff(float inner)
    {
        using (ImRaii.Disabled())
            UiKit.Button(Loc.T("games.players") + "##off", new Vector2(inner, ImGui.GetFrameHeight()));
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            WrapTip(Loc.T("games.players_off"));
    }
}
