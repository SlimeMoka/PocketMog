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
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Aventura → Torre: la escena de la izquierda, las órdenes del combate y la pantalla para elegir por dónde subir.</summary>
public sealed partial class MainWindow
{
    private const int TowerSub = 5;

    private readonly TowerView towerView = new();

    /// <summary>El combate que se está enseñando (sigue aquí hasta que se ve el final, aunque ya esté decidido).</summary>
    private TowerBattle? towerFight;
    private List<string> towerFoes = new();
    private bool towerAuto;
    private bool towerSeen = true;
    private double fleeAsk;
    private TowerNoise? towerNoise;

    private sealed class TowerNoise(Sounds sounds) : ISoundOut
    {
        public void Hit(bool crit) => sounds.Play(crit ? SoundCue.Celebrate : SoundCue.Click);

        public void Cast(bool limit) => sounds.Play(limit ? SoundCue.Evolve : SoundCue.Play);

        public void Down(bool own) => sounds.Play(own ? SoundCue.Lose : SoundCue.Coin);

        public void Warn() => sounds.Play(SoundCue.Cranky);

        public void Win() => sounds.Play(SoundCue.Win);
    }

    /// <summary>A la izquierda se ve la torre (si el moogle puede estar allí).</summary>
    private bool TowerOnScreen => tab == AdventureTab && advSub == TowerSub && games.Active == MinigameKind.None
        && (towerFight != null || (Sim.Pet.Created && !Sim.Away && !Sim.Pet.Sleeping && Sim.Pet.Stage != Stage.Egg));

    /// <summary>Piso recién superado que todavía se está celebrando.</summary>
    private TowerFloorResult? TowerWon => towerFight == null && Adv.TowerFloor is { Won: true } r && (Adv.Data.Tower != null || (r.Top && !towerSeen)) ? r : null;

    private static string FoeName(string id) => SkillText.Foe(id);

    private static int ClearedZones(AdventureSim adv) => Enumerable.Range(1, 10).Count(i => adv.TowerBeaten(i * 10));

    // ---------------- La escena ----------------

    private void DrawTowerScene(Vector2 size, float dt)
    {
        towerNoise ??= new TowerNoise(Service.Sounds);
        var run = Adv.Data.Tower;
        var won = TowerWon;
        var fight = towerFight;
        var look = AdventureView.Dressed(Sim, Service.Look());
        var role = Adv.Data.Role;
        var weapon = AdventureView.WeaponOf(Adv, role);
        TowerShot shot;
        if (fight != null)
        {
            Service.MarkBusy();
            shot = new TowerShot(TowerStage.Fight, fight.Floor, look, role, Adv.Spec(role), weapon?.Base, weapon?.Rarity ?? Rarity.Common, towerFoes, 0, null);
        }
        else if (won != null)
        {
            shot = new TowerShot(TowerStage.Won, won.Floor, look, role, Adv.Spec(role), weapon?.Base, weapon?.Rarity ?? Rarity.Common, Array.Empty<string>(), 0, won);
        }
        else if (run != null)
        {
            shot = new TowerShot(TowerStage.Room, run.Floor, look, role, Adv.Spec(role), weapon?.Base, weapon?.Rarity ?? Rarity.Common, TowerCatalog.FoesOf(run.Seed, run.Floor), 0, null);
        }
        else
        {
            shot = new TowerShot(TowerStage.Outside, 0, look, role, Adv.Spec(role), weapon?.Base, weapon?.Rarity ?? Rarity.Common, Array.Empty<string>(), ClearedZones(Adv), null);
        }

        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##tower", size);
        var over = ImGui.IsItemHovered();
        var why = towerCanGrow || Config.TowerBig ? null : Loc.T("big.full");
        var spot = WorldHud.BigRect(min, size, Config.TowerBig);
        towerView.Reserve = spot.Max.X - spot.Min.X + (12 * S);
        var overBig = over && WorldHud.Inside(ImGui.GetMousePos(), spot);
        towerView.Update(dt, Math.Clamp(Config.TowerSpeed, 1, 3), towerNoise);
        towerView.Draw(ImGui.GetWindowDrawList(), min, size, shot, Time, over && !overBig && !bigHeld && fight != null);
        BigToggle(min, size, over, Config.TowerBig, "tower", why, () => Config.TowerBig = !Config.TowerBig);
        if (bigHeld && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
            bigHeld = false;
        if (fight != null && towerView.Hover >= 0)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (ImGui.IsItemClicked())
                towerView.Target = towerView.Hover;
            else if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
                FoeTip(fight, towerView.Hover);
        }

        if (fight == null || towerView.Busy)
            return;
        if (fight.Won)
        {
            towerFight = null;
            towerSeen = false;
            towerView.Reset();
        }
        else if (!fight.Over && towerAuto)
        {
            var (command, skill, target) = TowerAuto.Pick(fight);
            towerView.Target = target;
            TowerDo(command, skill);
        }
    }

    private void TowerEnter()
    {
        if (Adv.TowerFight() is not { } b)
            return;
        towerFight = b;
        towerFoes = b.Foes.Select(f => f.Kind).ToList();
        towerView.Begin(b);
        fleeAsk = 0;
        plugin.Service.Sounds.Play(SoundCue.Cranky);
    }

    private void TowerDo(Command command, CombatSkill? skill = null)
    {
        if (towerFight is not { Over: false } b || towerView.Busy)
            return;
        towerView.Play(b.Do(command, skill, towerView.Target));

        // El premio (o la caída) se guarda ya, antes de enseñar nada.
        if (b.Over)
            Adv.TowerSettle();
    }

    private void TowerFlee()
    {
        Adv.TowerSurrender();
        towerFight = null;
        towerView.Reset();
    }

    // ---------------- Debajo de la escena ----------------

    /// <summary>Vida, PM y Límite, y los botones del combate. Devuelve false si no está subiendo (se ven las barras de siempre).</summary>
    private bool TowerPanel(float width)
    {
        var fight = towerFight;
        var run = Adv.Data.Tower;
        if (fight == null && run == null)
            return false;
        float hp, mana, gauge;
        int max;
        if (fight != null)
        {
            (hp, max) = towerView.Life(-1);
            (mana, gauge) = (fight.Mana, fight.Gauge);
        }
        else
        {
            max = Math.Max(10, Adv.Stats().Hp);
            (hp, mana, gauge) = (max * run!.Hp, run.Mana, run.Gauge);
        }

        var part = hp / max;
        VitalBar(FontAwesomeIcon.Heart, part < 0.25f ? Vg.Col(236, 90, 80) : part < 0.5f ? Vg.Col(236, 170, 64) : Vg.Col(108, 196, 100), part, Loc.T("battle.hp", (int)MathF.Ceiling(hp), max), width, Loc.T("battle.hp_tip"), 1);
        VitalBar(FontAwesomeIcon.Tint, Vg.Col(96, 146, 240), mana / CombatSkills.MaxMana, Loc.T("battle.mp", (int)mana, CombatSkills.MaxMana), width, Loc.T("battle.mp_tip", TowerBattle.ManaTurn, TowerBattle.ManaAttack, TowerBattle.ManaDefend), 2);
        VitalBar(FontAwesomeIcon.Star, gauge >= 1 ? Vg.Mix(Vg.Col(255, 200, 80), Vg.Col(255, 246, 190), 0.5f + (0.5f * MathF.Sin(Time * 6))) : Vg.Col(226, 160, 70), gauge, gauge >= 1 ? Loc.T("battle.limit_ready") : Loc.T("battle.limit_bar", (int)(gauge * 100)), width, Loc.T("battle.limit_tip"), 3);
        if (fight == null)
        {
            ImGui.Spacing();
            var row = new ChipRow();
            if (row.Add(FontAwesomeIcon.Flask, Vg.Col(240, 110, 120), Loc.T("battle.potions", run!.Potions)))
                WrapTip(Loc.T("battle.potion_tip", (int)(TowerBattle.PotionHeal * 100)));
            if (row.Add(FontAwesomeIcon.Vial, Vg.Col(120, 160, 250), Loc.T("battle.ethers", run.Ethers)))
                WrapTip(Loc.T("battle.ether_tip", TowerBattle.EtherMana));
            if (row.Add(FontAwesomeIcon.Bolt, Vg.Col(250, 210, 90), Loc.T("tower.energy_now", (int)Sim.Pet.Energy)))
                WrapTip(Loc.T("tower.energy_tip", Sim.Pet.Name, Loc.N($"{Adv.TowerEnergy:0.#}")));
            return true;
        }

        var gap = 8 * S;
        var h = GameButtonHeight;
        var half = new Vector2((width - gap) / 2, h);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (3 * S));
        if (GameButton("towerauto", FontAwesomeIcon.Robot, Loc.T(towerAuto ? "battle.auto_on" : "battle.auto"), towerAuto ? AgainColor : Classic ? Vg.Col(78, 88, 112) : Vg.Col(112, 82, 58), half, towerAuto, true, Loc.T("battle.auto_tip")))
            towerAuto = !towerAuto;
        ImGui.SameLine(0, gap);
        var speed = Math.Clamp(Config.TowerSpeed, 1, 3);
        if (GameButton("towerspeed", FontAwesomeIcon.Forward, Loc.T("battle.speed", speed), Classic ? Vg.Col(78, 88, 112) : Vg.Col(112, 82, 58), half, false, true, Loc.T("battle.speed_tip")))
            Config.TowerSpeed = (speed % 3) + 1;
        var sure = !fight.Over && Service.Now < fleeAsk;
        if (GameButton("towerflee", FontAwesomeIcon.Flag, Loc.T(sure ? "battle.flee_sure" : "battle.flee"), sure ? Vg.Lighten(ExitColor, 0.12f) : ExitColor, new Vector2(width, h), sure, !fight.Over, Loc.T("battle.flee_tip")))
        {
            fleeAsk = sure ? 0 : Service.Now + 3;
            if (sure)
                TowerFlee();
        }

        // Los estados, debajo: así los botones no se mueven cuando aparece o se pasa uno.
        ImGui.Spacing();
        MarkRow(towerView.Marks(-1), width, true);
        return true;
    }

    /// <summary>Barra de vida, PM o Límite con su icono en un medallón y el número encima.</summary>
    private void VitalBar(FontAwesomeIcon icon, uint col, float value, string text, float width, string tip, int seed)
    {
        var fs = ImGui.GetFontSize();
        var h = fs + (10 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, h));
        if (ImGui.IsItemHovered())
            WrapTip(tip);
        var dl = ImGui.GetWindowDrawList();
        var r = h / 2;
        NeedPainter.Tube(dl, pos + new Vector2(r, 2 * S), pos + new Vector2(width, h - (2 * S)), col, value, r + (2 * S), Time, seed);
        var c = pos + new Vector2(r);
        var gold = Classic ? Vg.Col(196, 206, 222) : Vg.Col(238, 184, 92);
        dl.AddCircleFilled(c + new Vector2(0, S), r, Vg.Col(0, 0, 0, 90), 28);
        dl.AddCircleFilled(c, r - (0.5f * S), Vg.Darken(gold, 0.15f), 28);
        dl.AddCircleFilled(c, r - (2.6f * S), Vg.Darken(col, 0.45f), 28);
        dl.AddCircleFilled(c - new Vector2(0, S), r - (4 * S), Vg.Darken(col, 0.2f), 28);
        CenteredIcon(dl, icon, c, r * 1.05f, Vg.Col(255, 252, 240));
        var ts = Measure(text, fs);
        WriteOutlined(dl, text, fs, new Vector2(pos.X + h + Math.Max(4 * S, (width - h - ts.X) / 2), pos.Y + ((h - ts.Y) / 2)), Vg.Col(255, 255, 255), Vg.Col(26, 16, 18, 190), 1.1f * S);
    }

    /// <summary>Los estados con su dibujo, su nombre y los turnos que les quedan.</summary>
    private void MarkRow(IReadOnlyList<(Ailment Kind, int Turns)> marks, float width, bool names)
    {
        if (marks.Count == 0)
            return;
        var dl = ImGui.GetWindowDrawList();
        var line = ImGui.GetTextLineHeight();
        var icon = line * 1.25f;
        var start = ImGui.GetCursorScreenPos();
        var (x, y) = (0f, 0f);
        foreach (var (kind, turns) in marks)
        {
            var left = turns >= 9 ? string.Empty : $" {turns}";
            var text = names ? SkillText.Status(kind) + left : left.Trim();
            var w = icon + (text.Length > 0 ? ImGui.CalcTextSize(text).X + (4 * S) : 0) + (9 * S);
            if (x > 0 && x + w > width)
                (x, y) = (0, y + icon + (3 * S));
            AbilityPainter.Status(dl, start + new Vector2(x + (icon / 2), y + (icon / 2)), icon, kind, Time);
            if (text.Length > 0)
                dl.AddText(start + new Vector2(x + icon + (4 * S), y + ((icon - line) / 2)), kind <= Ailment.Frail ? Vg.Col(255, 170, 150) : Vg.Col(190, 240, 180), text);
            if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(start + new Vector2(x, y), start + new Vector2(x + w, y + icon)))
                WrapTip(SkillText.Status(kind) + "\n" + Loc.T("ail.tip." + kind.ToString().ToLowerInvariant()) + (turns >= 9 ? string.Empty : "\n" + Loc.T(turns == 1 ? "battle.turn_left" : "battle.turns_left", turns)));
            x += w;
        }

        ImGui.Dummy(new Vector2(width, y + icon));
    }

    // ---------------- Las órdenes ----------------

    private void TowerOrders()
    {
        var b = towerFight!;
        if (b.Lost && !towerView.Busy)
        {
            TowerFallen();
            return;
        }

        var ready = !towerView.Busy && !b.Over && !towerAuto;
        Section(Loc.T("battle.head", b.Floor, Loc.T("tower.zone." + TowerFoes.ZoneOf(b.Floor).Id)), FontAwesomeIcon.Dungeon, Loc.T("battle.turn", b.Turn));

        // De quién es el turno, siempre en el mismo sitio.
        var w = ImGui.GetContentRegionAvail().X;
        var dl = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var h = ImGui.GetTextLineHeight() + (10 * S);
        var say = Loc.T(ready ? "battle.your_turn" : towerAuto && !b.Over ? "battle.auto_turn" : "battle.wait_turn", Sim.Pet.Name);
        Plate(dl, pos, pos + new Vector2(w, h), ready ? AgainColor : BeamColor, 5, ready ? Vg.Col(200, 244, 160) : 0, 1.4f, 7);
        var tw = ImGui.CalcTextSize(say).X;
        dl.PushClipRect(pos, pos + new Vector2(w, h), true);
        dl.AddText(pos + new Vector2(Math.Max(8 * S, (w - tw) / 2), 5 * S), Vg.Col(255, 250, 234), say);
        dl.PopClipRect();
        ImGui.Dummy(new Vector2(w, h));

        // Rivales.
        ImGui.Spacing();
        FoeRows(b, ready);
        ImGui.Spacing();

        // Órdenes de siempre.
        var gap = 6 * S;
        var cols = w >= 400 * S ? 4 : 2;
        var cw = (w - (gap * (cols - 1))) / cols;
        var orders = new (Command Command, string Name, string Sub, string Tip, bool On)[]
        {
            (Command.Attack, Loc.T("battle.attack"), Loc.T("cs.mana_short", TowerBattle.ManaAttack), Loc.T("battle.attack_tip", TowerBattle.ManaAttack), true),
            (Command.Defend, Loc.T("battle.defend"), Loc.T("cs.mana_short", TowerBattle.ManaDefend), Loc.T("battle.defend_tip", TowerBattle.ManaDefend), true),
            (Command.Potion, Loc.T("battle.potion"), Loc.T("battle.left", b.Potions), Loc.T("battle.potion_tip", (int)(TowerBattle.PotionHeal * 100)), b.Potions > 0),
            (Command.Ether, Loc.T("battle.ether"), Loc.T("battle.left", b.Ethers), Loc.T("battle.ether_tip", TowerBattle.EtherMana), b.Ethers > 0),
        };
        for (var i = 0; i < orders.Length; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine(0, gap);
            var o = orders[i];
            if (OrderButton(o.Command, o.Name, o.Sub, o.Tip, cw, o.On, ready))
                TowerDo(o.Command);
        }

        ImGui.Spacing();
        Section(Loc.T("battle.skills"), FontAwesomeIcon.Magic, Loc.T("battle.mp", b.Mana, CombatSkills.MaxMana));
        var tiles = new List<AbilityTile>();
        void Add(CombatSkill s, float boost)
        {
            var cant = b.Cant(s);
            tiles.Add(new AbilityTile(s, boost, true, cant is null or "battle.over" or "battle.no_limit" ? null : Loc.T(cant, b.Waits.GetValueOrDefault(s.Id)), cant == null, s.Limit ? b.Gauge : -1));
        }

        Add(b.LimitSkill, 1);
        foreach (var (s, boost) in b.Skills)
            Add(s, boost);
        var hit = AbilityGrid("cast", tiles, 235, 3, true);
        if (hit >= 0 && ready)
            TowerDo(Command.Skill, tiles[hit].Skill);
        ImGui.TextColored(Dim, Loc.T("battle.skills_more"));
    }

    private bool OrderButton(Command command, string name, string sub, string tip, float width, bool on, bool ready)
    {
        var dl = ImGui.GetWindowDrawList();
        var fs = ImGui.GetFontSize();
        var icon = 38 * S;
        var h = icon + (12 * S);
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##order" + command, new Vector2(width, h)) && on && ready;
        var over = ImGui.IsItemHovered();
        if (over)
            WrapTip(name + "\n" + tip);
        var hot = over && on;
        if (hot)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (hot && ImGui.IsItemActive())
            pos.Y += 1.5f * S;
        Plate(dl, pos, pos + new Vector2(width, h), on ? hot ? Vg.Lighten(BeamColor, 0.12f) : BeamColor : Vg.Darken(PanelColor, 0.2f), (uint)command + 31, hot ? Vg.Col(255, 226, 150) : Vg.Col(240, 200, 130, on ? 130 : 40), hot ? 2 : 1.3f, 8, 0.9f);
        AbilityPainter.Order(dl, pos + new Vector2(6 * S), icon, command, Time, on);
        var x = pos.X + icon + (12 * S);
        var room = pos.X + width - (5 * S) - x;
        var px = fs * 1.05f;
        var nw = Measure(name, px).X;
        if (nw > room)
            px *= Math.Max(0.7f, room / nw);
        Write(dl, name, px, new Vector2(x, pos.Y + (h / 2) - fs - S), on ? Vg.Col(255, 246, 226) : Vg.Col(170, 160, 152));
        dl.AddText(ImGui.GetFont(), fs * Math.Clamp(room / Math.Max(1, ImGui.CalcTextSize(sub).X), 0.7f, 0.92f), new Vector2(x, pos.Y + (h / 2) + (2 * S)), on ? Vg.Col(180, 214, 255) : Vg.Col(150, 142, 136), sub);
        return clicked;
    }

    /// <summary>Cada rival: vida, debilidades, estados y lo que prepara. Al pulsarlo pasa a ser el blanco.</summary>
    private void FoeRows(TowerBattle b, bool ready)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var gap = 6 * S;
        var n = b.Foes.Count;
        var cols = Math.Clamp((int)((w + gap) / ((215 * S) + gap)), 1, n);
        var cw = (w - (gap * (cols - 1))) / cols;
        var line = ImGui.GetTextLineHeight();
        var h = (line * 2) + (31 * S);
        var dl = ImGui.GetWindowDrawList();
        for (var i = 0; i < n; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine(0, gap);
            var f = b.Foes[i];
            var (hp, max) = towerView.Life(i);
            var alive = hp > 0.5f;
            var pos = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton("##foe" + i, new Vector2(cw, h)) && alive)
                towerView.Target = i;
            var over = ImGui.IsItemHovered();
            if (over)
                FoeTip(b, i);
            var chosen = towerView.Target == i && alive;
            Plate(dl, pos, pos + new Vector2(cw, h), alive ? PanelColor : Vg.Darken(PanelColor, 0.3f), (uint)i + 77, chosen ? Vg.Col(255, 214, 96) : over && alive ? Vg.Col(255, 255, 255, 150) : Vg.Col(200, 120, 110, 90), chosen ? 2.2f : 1.3f, 8, 0.8f);
            var ih = h - (10 * S);
            var ip = pos + new Vector2(5 * S);
            Slot(dl, ip, ip + new Vector2(ih), false, 6, alive ? 1 : 0.6f);
            FoePortrait(dl, ip, new Vector2(ih), f.Kind);
            if (!alive)
            {
                dl.AddRectFilled(ip, ip + new Vector2(ih), Vg.Col(20, 14, 20, 170), 6 * S);
                CenteredIcon(dl, FontAwesomeIcon.Times, ip + new Vector2(ih / 2), ih * 0.5f, Vg.Col(240, 110, 100));
            }

            var x = pos.X + ih + (12 * S);
            var right = pos.X + cw - (7 * S);
            var gem = line * 1.15f;
            for (var g = 0; g < f.Weak.Length; g++)
                AbilityPainter.Gem(dl, new Vector2(right - (gem / 2) - ((f.Weak.Length - 1 - g) * (gem + (2 * S))), pos.Y + (6 * S) + (line / 2)), gem, f.Weak[g], Time);
            var name = FoeName(f.Kind);
            var room = right - (f.Weak.Length * (gem + (2 * S))) - (4 * S) - x;
            var px = Math.Min(1, room / Math.Max(1, ImGui.CalcTextSize(name).X));
            dl.PushClipRect(new Vector2(x, pos.Y), new Vector2(x + room, pos.Y + h), true);
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * Math.Max(0.78f, px), new Vector2(x, pos.Y + (6 * S)), alive ? Vg.Col(255, 240, 220) : Vg.Col(160, 150, 146), name);
            dl.PopClipRect();
            var by = pos.Y + line + (10 * S);
            NeedPainter.Tube(dl, new Vector2(x, by), new Vector2(right, by + (11 * S)), Vg.Col(226, 84, 88), hp / max, 0, Time, i + 20);

            // Tercera línea: los estados o, si prepara algo, el aviso.
            var ly = by + (14 * S);
            if (f is { Charged: true, Alive: true, Next: { } next })
            {
                CenteredIcon(dl, FontAwesomeIcon.ExclamationTriangle, new Vector2(x + (line / 2), ly + (line / 2)), line * 0.95f, Vg.Col(255, 206, 80));
                var warn = Loc.T("battle.charging", Loc.T("move." + next));
                dl.PushClipRect(new Vector2(x, ly), new Vector2(right, ly + line + (2 * S)), true);
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * Math.Clamp((right - x - line - (5 * S)) / Math.Max(1, ImGui.CalcTextSize(warn).X), 0.74f, 1), new Vector2(x + line + (5 * S), ly), Vg.Col(255, 200, 120), warn);
                dl.PopClipRect();
            }
            else if (alive && towerView.Marks(i) is { Count: > 0 } marks)
            {
                var mx = x;
                foreach (var (kind, turns) in marks.Take(6))
                {
                    AbilityPainter.Status(dl, new Vector2(mx + (gem / 2), ly + (line / 2)), gem, kind, Time);
                    dl.AddText(new Vector2(mx + gem + (2 * S), ly), Vg.Col(222, 210, 196), $"{turns}");
                    mx += gem + ImGui.CalcTextSize($"{turns}").X + (7 * S);
                }
            }
            else
            {
                dl.AddText(new Vector2(x, ly), Vg.Col(206, 192, 176), alive ? $"{(int)MathF.Ceiling(hp)} / {max}" : Loc.T("battle.beaten"));
            }
        }
    }

    private void FoeTip(TowerBattle b, int i)
    {
        var f = b.Foes[i];
        var text = FoeName(f.Kind);
        if (f.Boss)
            text += " · " + Loc.T("battle.boss");
        else if (f.Elite)
            text += " · " + Loc.T("battle.guard");
        text += "\n" + Loc.T("battle.hp", f.Hp, f.MaxHp) + "\n" + ElementLines(f.Weak, f.Resist);
        foreach (var (kind, turns) in towerView.Marks(i))
            text += "\n" + SkillText.Status(kind) + ": " + Loc.T("ail.tip." + kind.ToString().ToLowerInvariant()) + " " + Loc.T(turns == 1 ? "battle.turn_left" : "battle.turns_left", turns);
        if (f is { Charged: true, Next: { } next })
            text += "\n\n" + Loc.T("battle.charging_tip", Loc.T("move." + next));
        else if (f.Alive)
            text += "\n\n" + Loc.T("battle.pick_tip");
        WrapTip(text);
    }

    private static string ElementLines(IReadOnlyCollection<Element> weak, IReadOnlyCollection<Element> resist)
    {
        var a = Loc.T("battle.weak_to", weak.Count == 0 ? Loc.T("battle.nothing") : string.Join(", ", weak.Select(SkillText.Element)));
        var r = Loc.T("battle.resists", resist.Count == 0 ? Loc.T("battle.nothing") : string.Join(", ", resist.Select(SkillText.Element)));
        return a + "\n" + r;
    }

    private void FoePortrait(ImDrawListPtr dl, Vector2 min, Vector2 size, string id)
    {
        if (TowerFoes.Boss(id) == null)
        {
            AdventurePainter.EnemyIn(dl, min, size, id, Time, size.Y / 74);
            return;
        }

        dl.PushClipRect(min, min + size, true);
        var k = Math.Min(size.X / 142, size.Y / (TowerBosses.Height(id) + 16));
        TowerBosses.Draw(new Vg(dl, min + new Vector2(size.X / 2, size.Y - (6 * k)), k), id, Time, 1, false, 0, false);
        dl.PopClipRect();
    }

    private void TowerFallen()
    {
        Section(Loc.T("tower.fell_head"), FontAwesomeIcon.HeartBroken);
        TowerSummaryCard();
        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("tower.fell_tip", Sim.Pet.Name));
        ImGui.Spacing();
        var w = Math.Min(ImGui.GetContentRegionAvail().X, 300 * S);
        if (GameButton("towerback", FontAwesomeIcon.DoorOpen, Loc.T("tower.go_down"), AgainColor, new Vector2(w, GameButtonHeight), true))
        {
            towerFight = null;
            towerView.Reset();
        }
    }

    /// <summary>Lo que se trajo de la última subida.</summary>
    private void TowerSummaryCard()
    {
        if (Adv.TowerLast is not { } last)
            return;
        using var card = Card("towerlast", true);
        if (!card.Visible)
            return;
        using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
        var none = last.Floor < last.From;
        var head = none ? Loc.T("tower.last_none", Sim.Pet.Name, last.From) : Loc.T(last.Fell ? "tower.last_fell" : "tower.last_left", Sim.Pet.Name, last.Floor);
        ImGui.TextColored(last.Fell ? new Vector4(1f, 0.72f, 0.5f, 1) : Good, head);
        DotLine(card.Inner, new DotPart(Loc.T("tower.got_nuts", last.Nuts), Gold), new DotPart(Loc.T("tower.got_treasures", last.Treasures.Count), Good), new DotPart(Loc.T("tower.got_xp", last.Xp), new Vector4(0.6f, 0.8f, 1, 1)));
        if (last.Treasures.Count > 0)
            TreasureStrip(last.Treasures, card.Inner);
        if (last.LostNuts > 0 || last.LostTreasures > 0)
            ImGui.TextColored(Bad, Loc.T("tower.lost", last.LostNuts, last.LostTreasures));
    }

    private void TreasureStrip(IReadOnlyList<string> ids, float width)
    {
        var size = 40 * S;
        var gap = 5 * S;
        var x = 0f;
        foreach (var g in ids.GroupBy(i => i))
        {
            if (x > 0 && x + gap + size <= width)
                ImGui.SameLine(0, gap);
            else
                x = 0;
            x += (x > 0 ? gap : 0) + size;
            var pos = IconBox(new Vector2(size));
            var dl = ImGui.GetWindowDrawList();
            TreasurePainter.Draw(new Vg(dl, pos + new Vector2(size / 2), size / 40), g.Key, Time);
            if (g.Count() > 1)
                WriteOutlined(dl, $"×{g.Count()}", ImGui.GetFontSize() * 0.9f, pos + new Vector2(size - (17 * S), size - (15 * S)), Vg.Col(255, 255, 255), Vg.Col(20, 14, 18, 220), S);
            if (ImGui.IsItemHovered())
                WrapTip(Loc.T("adv.tr." + g.Key));
        }
    }

    // ---------------- Fuera del combate ----------------

    private void AdventureTower()
    {
        if (Sim.Away)
            ImGui.TextColored(Bad, Loc.T("adv.why_away", Sim.Pet.Name));
        TowerRecords();
        ImGui.Spacing();
        if (Adv.Data.Tower is { } run)
            TowerClimb(run);
        else if (TowerWon is { } top)
            TowerTop(top);
        else
            TowerFoot();

        ImGui.Spacing();
        TowerWeek();
        ImGui.Spacing();
        if (Fold("tower.how", Loc.T("tower.how"), FontAwesomeIcon.QuestionCircle))
            ImGui.TextWrapped(Loc.T("tower.intro", TowerCatalog.RunsPerDay, Loc.N($"{TowerCatalog.FloorEnergy:0.#}")));
    }

    private void TowerRecords()
    {
        var chips = new ChipRow();
        if (chips.Add(FontAwesomeIcon.DoorOpen, Vg.Col(150, 220, 130), Loc.T("tower.chip_runs", Adv.TowerRunsLeft, TowerCatalog.RunsPerDay), Adv.TowerRunsLeft > 0 ? Good : Dim))
            WrapTip(Loc.T("tower.chip_runs_tip", Hours((float)(DateTime.UtcNow.Date.AddDays(1) - DateTime.UtcNow).TotalHours)));
        if (chips.Add(FontAwesomeIcon.CalendarWeek, Vg.Col(130, 190, 250), Loc.T("tower.chip_week", Adv.TowerWeekBest)))
            WrapTip(Loc.T("tower.chip_week_tip"));
        if (chips.Add(FontAwesomeIcon.Trophy, Vg.Col(250, 206, 96), Loc.T("tower.chip_best", Adv.Data.TowerBest), Gold))
            WrapTip(Loc.T("tower.chip_best_tip", TowerCatalog.Floors));
        if (chips.Add(FontAwesomeIcon.Bolt, Vg.Col(250, 210, 90), Loc.T("tower.chip_energy", Loc.N($"{Adv.TowerEnergy:0.#}"))))
            WrapTip(Loc.T("tower.energy_tip", Sim.Pet.Name, Loc.N($"{Adv.TowerEnergy:0.#}")));
    }

    /// <summary>Al pie de la torre: cómo fue la última y por dónde empezar.</summary>
    private void TowerFoot()
    {
        if (Adv.TowerLast != null)
        {
            Section(Loc.T("tower.last"), FontAwesomeIcon.Flag);
            TowerSummaryCard();
            ImGui.Spacing();
        }

        var why = Adv.TowerCantClimb();
        if (why != null)
            ImGui.TextColored(Bad, Loc.T(why, Sim.Pet.Name));
        else if (Adv.TowerRunsLeft <= 0)
            ImGui.TextColored(Bad, Loc.T("tower.no_runs", Hours((float)(DateTime.UtcNow.Date.AddDays(1) - DateTime.UtcNow).TotalHours)));
        if (!Fold("tower.zones", Loc.T("tower.zones"), FontAwesomeIcon.Stairs, Loc.T("tower.zones_note", ClearedZones(Adv), TowerFoes.Zones.Length)))
            return;
        ImGui.TextColored(Dim, Loc.T("tower.zones_tip"));
        ImGui.Spacing();

        // La más alta abierta es la recomendada.
        var best = Enumerable.Range(0, TowerFoes.Zones.Length).Last(Adv.TowerOpen);
        using var grid = Cards("##towerzones", 300, 2);
        if (!grid.Open)
            return;
        for (var i = 0; i < TowerFoes.Zones.Length; i++)
        {
            var zone = TowerFoes.Zones[i];
            var boss = TowerFoes.BossAt(zone.To)!;
            var open = Adv.TowerOpen(i);
            var beaten = Adv.TowerBeaten(zone.To);
            var can = open && why == null && Adv.TowerRunsLeft > 0;
            var climb = Loc.T("tower.climb");
            using var card = grid.Next(i == best && can);
            var index = i;
            card.Body(82 * S, SideWidth(climb), () => ZoneIcon(index, boss, open, beaten, new Vector2(78 * S)), () =>
            {
                ImGui.TextColored(open ? Gold : Dim, Loc.T("tower.zone." + zone.Id));
                ImGui.TextColored(Dim, Loc.T("tower.zone_floors", zone.From, zone.To, TowerCatalog.LevelOf(zone.From), TowerCatalog.LevelOf(zone.To)));
                ImGui.TextWrapped(Loc.T("tower.zone_desc." + zone.Id));
                ImGui.TextColored(beaten ? Good : new Vector4(1f, 0.72f, 0.55f, 1), Loc.T(beaten ? "tower.boss_done" : "tower.boss_next", FoeName(boss.Id)));
                if (!beaten)
                {
                    var prize = TowerCatalog.FirstKill(zone.To);
                    ImGui.TextColored(EpicColor, Loc.T("tower.first_prize", prize.Nuts, prize.Stamps));
                }

                if (!open)
                    ImGui.TextColored(Dim, Loc.T("tower.zone_closed", FoeName(TowerFoes.BossAt(zone.From - 1)!.Id)));
            }, () =>
            {
                if (!open)
                    return;
                if (SideButton(climb + "##zone" + index, can, index == best) && Adv.TowerStart(index))
                {
                    towerView.Reset();
                    plugin.Service.Sounds.Play(SoundCue.Celebrate);
                }
            });
        }
    }

    /// <summary>El jefe de un tramo sobre los colores de su sala, con candado o con la marca de vencido.</summary>
    private void ZoneIcon(int zone, BossDef boss, bool open, bool beaten, Vector2 size)
    {
        var pos = IconBox(size);
        var dl = ImGui.GetWindowDrawList();
        var col = TowerScenes.Bands[zone];
        var pad = new Vector2(3 * S);
        dl.AddRectFilledMultiColor(pos + pad, pos + size - pad, Vg.Lighten(col, 0.15f), Vg.Lighten(col, 0.15f), Vg.Darken(col, 0.5f), Vg.Darken(col, 0.5f));
        FoePortrait(dl, pos + pad, size - (pad * 2), boss.Id);
        if (!open)
        {
            dl.AddRectFilled(pos + pad, pos + size - pad, Vg.Col(24, 18, 30, 190), 4 * S);
            CenteredIcon(dl, FontAwesomeIcon.Lock, pos + (size / 2), size.Y * 0.34f, Vg.Col(240, 226, 200));
        }
        else if (beaten)
        {
            var c = pos + size - new Vector2(13 * S);
            dl.AddCircleFilled(c, 10 * S, Vg.Col(24, 40, 24, 230));
            CenteredIcon(dl, FontAwesomeIcon.CheckCircle, c, 17 * S, ImGui.ColorConvertFloat4ToU32(Good));
        }

        if (ImGui.IsItemHovered())
            WrapTip(FoeName(boss.Id) + "\n" + Loc.T("tower.boss_desc." + boss.Id) + "\n\n" + ElementLines(boss.Weak, boss.Resist));
    }

    /// <summary>En plena subida: lo ganado en el último piso, el camino hasta el jefe y lo que espera en el siguiente.</summary>
    private void TowerClimb(TowerRun run)
    {
        if (TowerWon is { } won)
        {
            TowerPrizeCard(won);
            ImGui.Spacing();
        }

        var zone = TowerFoes.ZoneOf(run.Floor);
        Section(Loc.T("tower.next", run.Floor), FontAwesomeIcon.Stairs, Loc.T("tower.zone." + zone.Id));
        FloorPath(run, zone);
        ImGui.Spacing();

        var ids = TowerCatalog.FoesOf(run.Seed, run.Floor);
        var kind = TowerCatalog.KindOf(run.Floor);
        var why = Adv.TowerCantClimb();
        using (var card = Card("towernext", kind != FloorKind.Normal))
        {
            if (card.Visible)
            {
                using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
                ImGui.TextColored(kind == FloorKind.Boss ? EpicColor : kind == FloorKind.Guard ? Gold : new Vector4(1f, 0.95f, 0.86f, 1), Loc.T("tower.kind_" + kind.ToString().ToLowerInvariant(), run.Floor));
                InlineText(Dim, Loc.T("tower.foes_level", TowerCatalog.LevelOf(run.Floor)));
                var size = (kind == FloorKind.Boss ? 104 : 72) * S;
                var gap = 8 * S;
                for (var i = 0; i < ids.Count; i++)
                {
                    if (i > 0)
                        ImGui.SameLine(0, gap);
                    ImGui.BeginGroup();
                    var pos = IconBox(new Vector2(size));
                    FoePortrait(ImGui.GetWindowDrawList(), pos, new Vector2(size), ids[i]);
                    var weak = TowerFoes.Boss(ids[i])?.Weak ?? TowerFoes.Foe(ids[i]).Weak;
                    var resist = TowerFoes.Boss(ids[i])?.Resist ?? TowerFoes.Foe(ids[i]).Resist;
                    if (ImGui.IsItemHovered())
                        WrapTip(FoeName(ids[i]) + (TowerFoes.Boss(ids[i]) != null ? "\n" + Loc.T("tower.boss_desc." + ids[i]) : string.Empty) + "\n" + ElementLines(weak, resist));
                    for (var g = 0; g < weak.Length; g++)
                        AbilityPainter.Gem(ImGui.GetWindowDrawList(), pos + new Vector2(size - (9 * S) - (g * 17 * S), 9 * S), 16 * S, weak[g], Time);
                    ImGui.EndGroup();
                }

                ImGui.TextWrapped(string.Join(", ", ids.Select(FoeName)));
                ImGui.TextColored(Dim, Loc.T("tower.weak_hint"));
                if (kind != FloorKind.Normal)
                    ImGui.TextColored(Gold, Loc.T(kind == FloorKind.Guard ? "tower.chest_here" : Adv.TowerBeaten(run.Floor) ? "tower.boss_chest" : "tower.boss_chest_first"));
            }
        }

        ImGui.Spacing();
        if (why != null)
            ImGui.TextColored(Bad, Loc.T(why, Sim.Pet.Name));
        var w = ImGui.GetContentRegionAvail().X;
        var space = 8 * S;
        var side = w >= 380 * S;
        var bw = side ? (w - space) / 2 : w;
        if (GameButton("towerfight", FontAwesomeIcon.Khanda, Loc.T("tower.fight", TowerCatalog.NutsFor(run.Floor)), AgainColor, new Vector2(bw, GameButtonHeight), why == null, why == null))
        {
            TowerEnter();
            return;
        }

        if (side)
            ImGui.SameLine(0, space);
        if (GameButton("towerleave", FontAwesomeIcon.DoorOpen, Loc.T("tower.leave"), ExitColor, new Vector2(bw, GameButtonHeight), false, true, Loc.T("tower.leave_tip", run.Nuts, run.Nuts / 2)))
        {
            Adv.TowerLeave();
            towerView.Reset();
            return;
        }

        ImGui.Spacing();
        Section(Loc.T("tower.bag"), FontAwesomeIcon.ShoppingBag);
        var chips = new ChipRow();
        if (chips.Add(FontAwesomeIcon.Coins, Vg.Col(240, 200, 90), Loc.T("tower.carry", run.Nuts, run.Treasures.Count), Gold))
            WrapTip(Loc.T("tower.carry_tip"));
        if (run.SafeNuts > 0 || run.SafeTreasures.Count > 0)
        {
            if (chips.Add(FontAwesomeIcon.Lock, Vg.Col(150, 220, 130), Loc.T("tower.safe", run.SafeNuts, run.SafeTreasures.Count), Good))
                WrapTip(Loc.T("tower.safe_tip"));
        }

        if (run.Treasures.Count > 0)
            TreasureStrip(run.Treasures, w);
        ImGui.TextColored(Dim, Loc.T("tower.leave_tip", run.Nuts, run.Nuts / 2));
    }

    /// <summary>Los diez pisos del tramo en fila: los superados, el de ahora, el del cofre y el del jefe.</summary>
    private void FloorPath(TowerRun run, TowerZone zone)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = 34 * S;
        var pos = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        ImGui.Dummy(new Vector2(w, h + ImGui.GetTextLineHeight()));
        var step = (w - h) / 9;
        var y = pos.Y + (h / 2);
        var col = TowerScenes.Bands[(zone.From - 1) / 10];
        dl.AddLine(new Vector2(pos.X + (h / 2), y), new Vector2(pos.X + w - (h / 2), y), Vg.Col(20, 14, 16, 200), 7 * S);
        dl.AddLine(new Vector2(pos.X + (h / 2), y), new Vector2(pos.X + (h / 2) + (step * (run.Floor - zone.From)), y), Vg.Lighten(col, 0.2f), 4 * S);
        for (var i = 0; i < 10; i++)
        {
            var floor = zone.From + i;
            var kind = TowerCatalog.KindOf(floor);
            var done = floor < run.Floor;
            var now = floor == run.Floor;
            var r = Math.Min(step * 0.46f, (kind == FloorKind.Normal ? 9 : 14) * S) + (now ? (1 + MathF.Sin(Time * 4)) * S : 0);
            var c = new Vector2(pos.X + (h / 2) + (step * i), y);
            var tint = kind switch { FloorKind.Boss => Vg.Col(190, 130, 240), FloorKind.Guard => Vg.Col(240, 190, 90), _ => col };
            if (now)
                dl.AddCircle(c, r + (3 * S), Vg.Col(255, 240, 170), 28, 2 * S);
            dl.AddCircleFilled(c, r + (1.6f * S), Vg.Col(30, 20, 22), 28);
            dl.AddCircleFilled(c, r, done ? Vg.Darken(tint, 0.25f) : now ? Vg.Lighten(tint, 0.25f) : Vg.Mix(tint, Vg.Col(60, 50, 54), 0.62f), 28);
            var icon = done ? FontAwesomeIcon.Check : kind switch { FloorKind.Boss => FontAwesomeIcon.Crown, FloorKind.Guard => FontAwesomeIcon.Gem, _ => now ? FontAwesomeIcon.MapMarkerAlt : FontAwesomeIcon.None };
            if (icon != FontAwesomeIcon.None)
                CenteredIcon(dl, icon, c, r * 1.15f, Vg.Col(255, 252, 240, done || now ? 255 : 190));
            var label = $"{floor}";
            var small = ImGui.GetFontSize() * 0.86f;
            var lw = ImGui.CalcTextSize(label).X * 0.86f;
            dl.AddText(ImGui.GetFont(), small, new Vector2(c.X - (lw / 2), pos.Y + h), now ? Vg.Col(255, 230, 150) : Vg.Col(190, 178, 164), label);
            if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(c - new Vector2(r + (3 * S)), c + new Vector2(r + (3 * S))))
                WrapTip(Loc.T("tower.kind_" + kind.ToString().ToLowerInvariant(), floor) + (kind == FloorKind.Boss ? "\n" + FoeName(TowerFoes.BossAt(floor)!.Id) : string.Empty));
        }
    }

    /// <summary>Premio del piso recién superado.</summary>
    private void TowerPrizeCard(TowerFloorResult r)
    {
        Section(Loc.T(r.Kind == FloorKind.Boss ? "tower.won_boss" : "tower.won", r.Floor), FontAwesomeIcon.Trophy);
        using var card = Card("towerprize", true);
        if (!card.Visible)
            return;
        using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
        if (r.First)
            ImGui.TextColored(EpicColor, Loc.T("tower.first_time"));
        DotLine(card.Inner,
            new DotPart(Loc.T("tower.got_nuts", r.Nuts), Gold),
            new DotPart(Loc.T("tower.got_xp", r.Xp), new Vector4(0.6f, 0.8f, 1, 1)),
            new DotPart(r.Stamps > 0 ? Loc.T("tower.got_stamps", r.Stamps) : string.Empty, StampColor));
        if (r.LevelsUp > 0)
            ImGui.TextColored(Good, Loc.T("adv.back_level", Loc.T("adv.role." + Adv.Data.Role), Adv.Level(Adv.Data.Role)));
        var size = 46 * S;
        void Item(Action<Vector2> draw, string name, Vector4 color)
        {
            var pos = IconBox(new Vector2(size));
            draw(pos);
            ImGui.SameLine(0, 8 * S);
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((size - ImGui.GetTextLineHeight()) / 2));
            ImGui.TextColored(color, name);
        }

        if (r.Treasure is { } tr && AdventureCatalog.Treasures.FirstOrDefault(t => t.Id == tr) is { } def)
            Item(p => TreasurePainter.Draw(new Vg(ImGui.GetWindowDrawList(), p + new Vector2(size / 2), size / 40), tr, Time), Loc.T("adv.tr." + tr), RarityColor(def.Rarity));
        if (r.Gear is { } g)
            Item(p => AdventureGear.Icon(new Vg(ImGui.GetWindowDrawList(), p + new Vector2(size / 2), size / 40), g, Time), GearName(g), GearColor(g));
        if (r.Seed is { } seed)
            ImGui.TextColored(EpicColor, "· " + Loc.T("crop." + seed) + " (" + Loc.T("adv.seed_word") + ")");
        if (r.Piece is { } piece)
            Item(p => RanchPainter.Piece(new Vg(ImGui.GetWindowDrawList(), p + new Vector2(size / 2), size / 46), piece, Time), Loc.T("farm.piece." + piece) + " (" + Loc.T("farm.for_tractor") + ")", BonusColor);
        if (r.BagFull)
            ImGui.TextColored(Bad, Loc.T("tower.bag_full"));
        if (r.Kind == FloorKind.Boss)
            ImGui.TextColored(Good, Loc.T("tower.banked", Sim.Pet.Name));
    }

    /// <summary>Ha llegado arriba del todo.</summary>
    private void TowerTop(TowerFloorResult r)
    {
        TowerPrizeCard(r);
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("tower.top", Sim.Pet.Name));
        TowerSummaryCard();
        if (GameButton("towertop", FontAwesomeIcon.DoorOpen, Loc.T("tower.go_down"), AgainColor, new Vector2(Math.Min(300 * S, ImGui.GetContentRegionAvail().X), GameButtonHeight), true))
        {
            towerSeen = true;
            towerView.Reset();
        }
    }

    /// <summary>Premios de la semana por el piso más alto superado.</summary>
    private void TowerWeek()
    {
        var now = DateTime.UtcNow;
        var next = now.Date.AddDays(((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7);
        if (next <= now)
            next = next.AddDays(7);
        var got = TowerCatalog.Weekly.Count(p => Adv.TowerWeekBest >= p.Floor);
        if (!Fold("tower.week", Loc.T("tower.week"), FontAwesomeIcon.Gift, Loc.T("daily.count", got, TowerCatalog.Weekly.Length)))
            return;
        ImGui.TextColored(Dim, Loc.T("tower.weekly", Hours((float)(next - now).TotalHours)));
        Bars.Progress(Adv.TowerWeekBest / (float)TowerCatalog.Floors, new Vector2(ImGui.GetContentRegionAvail().X, 8 * S), Vg.Col(240, 200, 90), Loc.T("bar.floor", Adv.TowerWeekBest, TowerCatalog.Floors));
        ImGui.Spacing();
        var claim = Loc.T("tower.claim");
        using var grid = Cards("##towerweek", 205, 5);
        if (!grid.Open)
            return;
        foreach (var (floor, nuts, stamps) in TowerCatalog.Weekly)
        {
            var can = Adv.CanClaimTowerWeek(floor);
            var done = Adv.Data.TowerWeekClaimed?.Contains(floor) == true;
            using var card = grid.Next(can);
            card.Body(44 * S, SideWidth(claim), () =>
            {
                var pos = IconBox(new Vector2(40 * S), !can && !done);
                var dl = ImGui.GetWindowDrawList();
                AdventurePainter.Chest(new Vg(dl, pos + new Vector2(20 * S, 33 * S), 0.62f * S), can ? 0.5f + (0.5f * MathF.Sin(Time * 3)) : done ? 1 : 0);
            }, () =>
            {
                ImGui.TextColored(can || done ? Gold : Dim, Loc.T("tower.floor", floor));
                NutIcon();
                ImGui.SameLine(0, 4 * S);
                ImGui.TextUnformatted($"{nuts}");
                ImGui.SameLine(0, 9 * S);
                StampIcon();
                ImGui.SameLine(0, 4 * S);
                ImGui.TextColored(StampColor, $"{stamps}");
            }, () =>
            {
                if (done)
                    SideDone();
                else if (can && SideButton(claim + "##week" + floor, true, true) && Adv.ClaimTowerWeek(floor))
                {
                    message = Loc.T("tower.claim_done", nuts, stamps);
                    messageUntil = DateTime.UtcNow.AddSeconds(5);
                    plugin.Service.Sounds.Play(SoundCue.Coin);
                }
            });
        }
    }
}
