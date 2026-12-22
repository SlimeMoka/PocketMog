using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Explica cada habilidad de combate a partir de sus datos: así el texto siempre dice lo que hace de verdad.</summary>
internal static class SkillText
{
    public static string Name(CombatSkill s) => Loc.T(CombatSkills.NameKey(s));

    public static string Element(Element e) => Loc.T("elem." + e.ToString().ToLowerInvariant());

    public static string Status(Ailment a) => Loc.T("ail." + a.ToString().ToLowerInvariant());

    private static string Percent(float x) => Loc.N($"{MathF.Round(x * 100):0}");

    /// <summary>«Fuerza: +28 % de daño, 4 turnos».</summary>
    public static string Affix(in Affix a, float boost = 1)
    {
        // Los rangos del árbol mejoran cada estado de una forma distinta (igual que en el combate).
        var k = a.Kind is Ailment.Poison or Ailment.Burn or Ailment.Barrier ? boost : a.Bad ? 1 : 1 + ((boost - 1) * 0.6f);
        var what = Loc.T("ail.fx." + a.Kind.ToString().ToLowerInvariant(), Percent(a.Value * k));
        var text = a.Turns >= 9 || a.Kind == Ailment.Stun ? what : Loc.T(a.Turns == 1 ? "cs.turn" : "cs.turns", what, a.Turns);
        return a.Chance < 1 ? Loc.T("cs.chance", Percent(a.Chance), text) : text;
    }

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpper(s[0], CultureInfo.CurrentCulture) + s[1..];

    /// <summary>El nombre de una criatura para una lista: sin artículo y con mayúscula.</summary>
    public static string Foe(string id)
    {
        if (TowerFoes.Boss(id) != null)
            return Loc.T("tower.boss." + id);
        var name = Loc.T("adv.enemy." + id);
        foreach (var article in new[] { "un ", "una ", "unos ", "unas ", "a ", "an ", "some " })
        {
            if (name.StartsWith(article, StringComparison.OrdinalIgnoreCase))
                return Capital(name[article.Length..]);
        }

        return Capital(name);
    }

    /// <summary>Todo lo que hace, en frases cortas.</summary>
    public static string Describe(CombatSkill s, float boost = 1)
    {
        var parts = new List<string>();
        if (s.Hurts)
        {
            var of = s.Element == Pet.Element.None ? string.Empty : Loc.T("cs.of." + s.Element.ToString().ToLowerInvariant());
            var key = s.Reach switch
            {
                Reach.All => "cs.dmg_all",
                Reach.Scatter => "cs.dmg_scatter",
                _ => s.Hits > 1 ? "cs.dmg_hits" : "cs.dmg_one",
            };
            parts.Add(Loc.T(key, Percent(s.Power * boost), of, s.Hits));
        }

        if (s.SureCrit)
            parts.Add(Loc.T("cs.sure_crit"));
        if (s.Finisher)
            parts.Add(Loc.T("cs.finisher"));
        if (s.Wild)
            parts.Add(Loc.T("cs.wild"));
        if (s.Heal > 0)
            parts.Add(Loc.T("cs.heal", Percent(s.Heal * boost)));
        if (s.Drain > 0)
            parts.Add(Loc.T("cs.drain"));
        if (s.Mana > 0)
            parts.Add(Loc.T("cs.mana", s.Mana));
        if (s.Cleanse)
            parts.Add(Loc.T("cs.cleanse"));
        if (s.Steal)
            parts.Add(Loc.T("cs.steal"));
        var good = s.Affixes.Where(a => !a.Bad).Select(a => Affix(a, boost)).ToList();
        if (good.Count > 0)
            parts.Add(s.OneOf ? Loc.T("cs.one_of", string.Join("; ", good)) : Capital(string.Join("; ", good)) + ".");
        var bad = s.Affixes.Where(a => a.Bad).Select(a => Affix(a, boost)).ToList();
        if (bad.Count > 0)
            parts.Add(Loc.T(s.Reach == Reach.All ? "cs.to_foes" : "cs.to_foe", string.Join("; ", bad)));
        if (s.Quick)
            parts.Add(Loc.T("cs.quick"));
        if (s.Wait >= 50)
            parts.Add(Loc.T("cs.once"));
        else if (s.Wait > 1)
            parts.Add(Loc.T("cs.wait", s.Wait));
        return string.Join(" ", parts);
    }

    /// <summary>Lo que cuesta: «24 PM», «Gratis» o «Límite».</summary>
    public static string Cost(CombatSkill s) => s.Limit ? Loc.T("cs.limit") : s.Cost == 0 ? Loc.T("cs.free") : Loc.T("cs.cost", s.Cost);
}
