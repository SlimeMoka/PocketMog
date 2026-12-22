using System;
using System.Collections.Generic;

namespace PocketMog.UI;

/// <summary>
/// La coreografía de cada emote del juego (por su comando en inglés) y de las acciones del moogle (las que empiezan por «@»).
/// <para>Pasos separados por «|»: segundos (con «!» arranca de golpe, «=» a ritmo fijo, «&lt;» acelera, «o» se pasa y vuelve) y a qué postura llega.
/// [ a | b ]3 se repite tres veces y [ a | b ]* hasta que tu personaje pare.</para>
/// <para>x y dip lean flip spin sq: cuerpo (spin=1 es una vuelta bailada: se mece entero a los lados, no gira la cabeza); hx hy ht lx ly: cabeza y mirada; L R (o B, en espejo): manos; l r: pies; e m b: ojos, boca y cejas;
/// pL pR: lo que lleva; fx mk: efecto y dibujito. valor~vaivén@veces por segundo+fase. La mano principal es L: la derecha del moogle, visto de frente.</para>
/// </summary>
public static class EmoteMoves
{
    private static readonly Dictionary<string, EmoteScript?> Cache = new();
    private static Dictionary<string, string>? texts;

    /// <summary>El gesto de un comando, o null si no tiene uno propio.</summary>
    public static EmoteScript? Find(string name)
    {
        if (Cache.TryGetValue(name, out var s))
            return s;

        // «gesto~» es ese gesto con la otra mano.
        if (name.EndsWith('~'))
            return Cache[name] = Find(name[..^1])?.Flipped();
        return Cache[name] = Texts.TryGetValue(name, out var text) ? EmoteScript.Parse(text) : null;
    }

    public static IEnumerable<string> All => Texts.Keys;

    private static Dictionary<string, string> Texts
    {
        get
        {
            if (texts != null)
                return texts;
            texts = new();
            foreach (var raw in Table.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                var at = line.IndexOf(':');
                var text = line[(at + 1)..].Trim();
                foreach (var name in line[..at].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    texts[name] = text.StartsWith('>') ? texts[text[1..].Trim()] : text;
            }

            return texts;
        }
    }

    private const string Table = """
        # ---------- Saludos ----------
        wave: .28! L=-31,-60 e=happy m=open ht=.07 lean=-.03 | 1.9 L=-31,-60~6,1.5@2.3 ht=.07~.03@1.15 | .35 rest
        goodbye: .3! L=-33,-74 e=happy m=open lean=.05 y=2 | 2.2 L=-32,-74~8,2@1.7 lean=0~.05@1.7 ht=0~.05@1.7 | .4 rest
        bow: .25 L=-4,-26 R=20,-20 e=open | .5 hy=13 ly=1.3 dip=2 sq=.05 e=closed sway=.5 | .75 | .55 hy=0 ly=0 dip=0 sq=0 e=happy | .35 rest
        easternbow: .3 B=8,-16 e=closed m=flat | .6 hy=16 ly=1.4 dip=3 sq=.06 B=8,-12 sway=.6 | .9 | .7 hy=0 ly=0 dip=0 sq=0 | .4 rest
        easterngreeting: .4 B=4,-32 e=closed ht=0 | .5 hy=7 ly=.8 | .8 | .5 hy=0 ly=0 e=happy | .4 rest
        greet: .3! L=-29,-56 e=happy m=open lean=-.05 ht=.08 | .5 L=-29,-56~0,2@3 | .35 L=-27,-46 lean=.02 | .6 wink=R m=grin | .35 rest
        welcome: .4 B=33,-40 e=happy m=open lean=0 | .7 B=34,-42~1,1@2 | .45 L=-30,-30 R=6,-26 hy=6 ly=.7 lean=.07 | .8 | .4 rest
        salute: .3! L=-17,-64 R=21,-18 e=open m=flat b=.3 sq=-.03 | 1.4 | .25! L=-28,-40 | .3 rest
        gcsalute55: .3! L=-9,-31 R=19,-18 m=flat b=.4 sq=-.03 e=open | .15! L=-8,-30 hop=1.5 fx=thump | 1.3 | .3 rest
        gcsalute56: .35! L=8,-34 R=16,-14 m=smile e=closed hy=3 ly=.4 | 1.3 | .35 rest
        gcsalute57: .3! L=-27,-34 R=19,-18 m=flat b=.5 | .18! L=-13,-68 sq=-.04 fx=spark | 1.3 | .3 rest
        imperialsalute: .28! L=8,-36 R=-8,-22 m=flat b=.6 sq=-.04 | 1.5 e=closed | .3 rest
        laliho: .2 dip=3 L=-22,-26 m=flat | .22! dip=0 L=-30,-72 hop=7 m=shout e=happy b=.3 fx=burst | [ .24 hop=4 L=-30,-66 | .24 L=-30,-74 ]3 | .35 rest
        ohokaliy: .3! B=32,-52 e=happy m=open | [ .28 hop=8 B=36,-66 wing=.7 | .28 B=30,-36 dip=3 wing=-.4 ]4 | .35 rest
        highfive: .3 L=-26,-34 lean=.06 e=happy | .18! L=-30,-74 lean=-.08 hop=6 m=open | .1! L=-35,-72 fx=clap | .7 m=grin | .35 rest
        fistbump: .3 L=-22,-26 lean=.05 m=smirk | .18! L=-40,-32 lean=-.1 fx=clap | .5 m=grin | .3 L=-26,-40 lean=0 e=happy | .35 rest
        handover: .3 B=8,-26 pR=gift | .5 B=9,-24 hy=4 ly=.6 dip=1 lean=-.06 L=-14,-28 R=-4,-28 e=happy | 1 | .4 rest
        attend: .4 L=-3,-30 R=17,-16 e=closed hy=5 ly=.5 | [ 1.6 L=-3,-30~0,.6@.4 e=open | 1.6 e=closed ]*

        # ---------- Alegría ----------
        cheer: .16 dip=4 B=22,-24 | .24! dip=0 B=31,-74 hop=10 e=happy m=shout | [ .2 B=30,-62 dip=2 | .24 B=32,-78 dip=0 hop=10 ]4 | .35 rest
        clap: .22 B=9,-34 e=happy m=open | [ .1! B=2,-34 ht=.04 fx=clap | .13 B=11,-35 ht=-.04 ]9 | .35 rest
        joy: .2 B=5,-36 e=happy m=open | [ .22 hop=6 lx=-1 ht=-.1 | .22 hop=6 lx=1 ht=.1 ]4 | .35 rest
        happy: .16 dip=4 B=12,-28 e=tight | .3! dip=0 B=28,-66 hop=15 e=happy m=shout fx=confetti spin=1 | .5 B=30,-66~2,4@4 | .4 rest
        hurray: .2 L=-20,-24 dip=3 m=flat b=.4 | .2! L=-31,-80 R=18,-20 dip=0 hop=8 m=shout b=.4 fx=burst | 1.1 L=-31,-78~0,2@3 | .35 rest
        fistpump: .25 L=-26,-52 dip=0 m=flat e=tight | .16! L=-20,-28 dip=4 lean=-.06 m=grin b=.4 | .2 L=-26,-46 dip=1 | .16! L=-20,-28 dip=4 | .6 e=happy | .35 rest
        congratulate: .25 B=10,-36 e=happy m=open | [ .1! B=2,-36 fx=clap | .14 B=12,-37 ]5 | .3 L=-30,-52 R=16,-24 | .7 wink=R m=grin | .35 rest
        victorypose: .18 dip=5 B=16,-24 m=flat | .3! dip=0 hop=14 L=-30,-76 R=20,-22 spin=1 m=grin e=happy | 1.3 lean=-.07 r=5,-3 mk=spark | .35 rest
        flex: .3 B=30,-36 m=flat b=.4 | .25! B=25,-54 sq=.05 m=grin b=.5 | .6 B=25,-54~1,1@9 | .3! L=-14,-24 R=14,-26 lean=.1 sq=.07 | .6 L=-14,-24~1,1@9 e=tight | .35 rest
        thumbsup: .3! L=-26,-46 pL=thumb lean=-.05 e=happy m=grin | 1.4 wink=R mk=spark | .35 rest
        yes: .18 hy=5 ly=1 e=closed | .18 hy=-2 ly=-.4 e=happy | .18 hy=5 ly=1 | .18 hy=-1 ly=0 | .4 m=open | .25 rest
        laugh: .25 L=-4,-24 R=6,-24 e=tight m=shout ly=-.8 lean=-.08 | 1.8 hy=0~1.5@5 sq=.02~.04@5 | .3 ly=.8 hy=5 lean=.05 | .6 sq=.03~.03@6 | .4 rest
        chuckle: .3 L=1,-40 e=happy ht=.08 | 1.4 hy=0~1@4 sq=0~.02@4 | .35 rest
        cackle: .4 B=19,-22 ly=-1 e=happy m=shout b=.5 lean=-.05 sq=-.03 | [ .9 hy=-1~2@4 sq=-.02~.04@4 ht=0~.05@.5 ]*
        deride: .3 L=-34,-40 pL=point e=half m=smirk lean=.05 | .4 R=4,-28 e=happy m=shout | 1.3 hy=0~1.5@4.5 sq=0~.03@4.5 | .35 rest
        delighted: .3 B=4,-38 e=star m=open blush=1.4 fx=sparkle | [ .3 lean=-.09 ht=-.08 hop=3 | .3 lean=.09 ht=.08 hop=3 ]4 | .35 rest
        eureka: .5 L=-5,-38 ht=.12 e=half m=flat ly=-.4 | .16! L=-27,-78 pL=point ht=0 hop=9 e=wide m=shout mk=bulb | 1.3 e=happy m=open | .35 rest
        wow: .2 B=16,-46 e=star m=ooh mk=bang | .3 hop=6 | 1.3 B=15,-46~1,1@3 fx=sparkle m=open | .35 rest
        jumpforjoy1: .3 dip=6 B=20,-18 sq=.08 | .55! dip=0 sq=-.05 y=26 B=34,-72 l=-6,-6 r=6,-6 e=happy m=shout | .8= y=27~1@1 | .3< y=0 l=0,0 r=0,0 | .35 rest
        jumpforjoy2: .3 dip=6 B=20,-18 sq=.08 | .55! dip=0 sq=0 y=25 L=-30,-80 R=32,-30 l=-10,2 r=4,-12 lean=.12 e=happy m=open | .8= y=26~1@1 | .3< y=0 l=0,0 r=0,0 lean=0 | .35 rest
        jumpforjoy3: .3 dip=6 B=20,-18 sq=.08 | .55! dip=0 sq=0 y=24 B=6,-38 l=-2,-9 r=2,-9 e=tight m=grin | .8= y=25~1@1 | .3< y=0 l=0,0 r=0,0 | .35 rest
        jumpforjoy4: .3 dip=6 B=20,-18 sq=.08 | .55! dip=0 sq=0 y=25 L=-37,-44 R=30,-78 l=-12,-2 r=12,-2 lean=-.14 e=happy m=shout | .8= y=26~1@1 | .3< y=0 l=0,0 r=0,0 lean=0 | .35 rest
        jumpforjoy5: .3 dip=6 B=20,-18 sq=.08 | .6! dip=0 sq=0 y=27 B=33,-64 spin=1 l=-5,-5 r=5,-5 e=happy m=shout | .8= y=28~1@1 fx=confetti | .3< y=0 l=0,0 r=0,0 | .35 rest
        humbletriumph: .3 L=-12,-24 e=closed m=smirk | .2! L=-12,-32 dip=2 | .7 e=happy blush=1.2 | .3 L=-8,-26 lx=-.8 | .35 rest
        victoryreveal: .4 dip=5 hy=5 ht=-.1 lean=-.06 e=closed m=flat B=10,-28 | .4 B=12,-26 | .35! dip=0 hy=0 ht=0 lean=0 hop=12 L=-32,-66 R=22,-22 e=happy m=grin fx=burst | 1.2 lean=-.05 | .35 rest
        spirit: .3 B=16,-38 b=.5 m=flat dip=2 | [ .18! B=17,-44 dip=0 m=shout e=tight | .32 B=16,-34 dip=3 m=flat e=open ]*
        determined: .4 L=-10,-32 e=closed m=flat | .25! L=-14,-40 e=open b=.6 sq=-.03 fx=spark | 1.1 L=-14,-40~.4,.4@9 | .35 rest

        # ---------- Pena y vergüenza ----------
        cry: .35 B=8,-52 e=closed m=wavy b=-1 hy=4 fx=tears | 2.3 hy=5~1.4@3 sq=.02~.02@3 B=8,-52~1.5,1@3 | .5 rest
        upset: .3 B=20,-30 e=tight m=frown b=-1 fx=tears | [ .2 l=0,-5 lean=.05 B=20,-24 | .2 l=0,0 r=0,-5 lean=-.05 B=20,-36 ]5 | .4 r=0,0 | .2 rest
        sulk: .4 spin=-.12 lx=1 hy=5 ly=.7 e=half m=frown L=-9,-20 R=9,-20 mk=gloom | 1.8 r=0~2,0@1.2 | .4 rest
        disappointed: .4 hy=8 ly=1.2 dip=3 B=18,-12 e=closed m=frown b=-1 mk=gloom | .5 dip=5 sq=.06 B=14,-6 hy=12 | 1.5 | .5 rest
        slump: .5 sit=1 dip=3 hy=10 ly=1.3 B=17,-6 e=closed m=frown b=-1 mk=gloom | [ 1.8 hy=11~1@.35 sway=.8 ]*
        blush: .35 L=-15,-46 lx=1 ly=.3 e=open m=wavy blush=1.6 ht=.1 | .6 R=14,-46 e=closed | 1 lean=0~.04@1.4 | .35 rest
        panic: .15! B=14,-70 e=wide m=shout b=-1 mk=sweat | [ .18 x=-10 lx=-1 lean=-.1 l=0,-5 r=0,0 | .18 x=-4 l=0,0 r=0,-5 | .18 x=8 lx=1 lean=.1 l=0,-5 r=0,0 | .18 x=3 l=0,0 r=0,-5 ]3 | .35 rest
        tremble: .3 B=8,-34 e=tight m=wavy b=-1 dip=3 sq=.03 | [ 1 x=0~.9@13 ht=0~.03@11 B=8,-34~1,1@12 mk=sweat | .6 e=wide lx=-1 | .6 lx=1 ]*
        shiver: .3 L=9,-30 R=-9,-28 e=tight m=wavy blush=1.4 dip=3 | [ 1.2 x=0~.8@12 fx=cold L=9,-30~2,0@3 R=-9,-28~2,0@3 ]*
        scared: .3 e=wide m=wavy b=-1 B=9,-36 | 2.4 x=0~.5@13 | .35 rest
        stagger: .2! lean=.22 e=wide m=ooh b=-1 L=-30,-40 r=8,-2 x=5 | .4 lean=-.16 r=0,0 x=-4 R=30,-44 l=-7,-2 | .5 lean=.09 x=2 l=0,0 e=dizzy mk=stars | .7 L=-8,-60 hy=4 | .4 rest
        winded: .4 hy=7 ly=.9 dip=4 B=12,-10 e=half m=open mk=sweat | [ .45 sq=.05 hy=9 m=open | .45 sq=-.03 hy=5 m=ooh ]*
        sweat: .4 L=-11,-66 e=half m=wavy mk=sweat | [ .7 L=2,-66 | .3 L=-13,-65 | .9 L=-26,-38 hy=3 m=open | .3 L=-11,-66 hy=0 m=wavy ]*
        dazed: .4 e=dizzy m=wavy mk=stars B=20,-20 | [ .8 lean=.12 ht=.14 hx=2 x=3 | .8 lean=-.12 ht=-.14 hx=-2 x=-3 ]*
        headache: .3 L=-15,-64 e=tight m=frown b=-.8 hy=3 mk=vein | 1.6 ht=.05~.05@1.2 L=-15,-64~1.5,1@2 | .4 rest
        clutchhead: .25! B=18,-72 e=tight m=shout b=-1 hy=5 dip=3 | 1.7 ht=0~.12@1.6 x=0~.6@9 mk=gloom | .4 rest
        facepalm: .35 ly=-.4 e=half m=flat | .2! L=-1,-58 hy=5 ly=.5 e=closed fx=clap | 1.2 ht=0~.05@.9 mk=dots | .4 rest
        grovel: .3 B=14,-12 dip=4 e=closed | .4 hy=20 ly=1.5 dip=7 sq=.16 B=21,-3 b=-1 m=frown | .5 hy=16 | .3 hy=20 | .8 | .5 rest
        ouch: .15! e=tight m=wavy b=-1 hop=2 | 2 x=0~.5@10 mk=vein | .3 rest
        endure: .2 e=tight m=grin b=.5 | 2.4 ht=0~.02@10 | .3 rest

        # ---------- Enfado ----------
        angry: .25! B=19,-24 e=open m=frown b=1 lean=.05 mk=anger | [ .16 r=0,-6 sq=-.03 | .12! r=0,0 sq=.05 fx=thump ]4 | .5 L=12,-28 R=-12,-26 spin=.06 e=closed | .6 | .35 rest
        furious: .2! B=29,-62 e=tight m=shout b=1 mk=anger blush=1.6 | [ .15 l=0,-7 B=29,-68 lean=.06 | .13! l=0,0 B=27,-54 fx=thump | .15 r=0,-7 B=29,-68 lean=-.06 | .13! r=0,0 B=27,-54 fx=thump ]3 | .4 rest
        fume: .3 L=11,-29 R=-11,-26 e=closed m=frown b=1 mk=anger blush=1.4 | [ .25 sq=.05 hy=2 | .4 sq=-.04 hy=-1 fx=steam ]3 | .35 rest
        rage: .4 dip=5 B=17,-20 e=tight b=1 m=grin hy=4 | [ .5 x=0~1@12 dip=5 B=17,-20 m=grin fx=- | .25! dip=0 B=33,-58 hy=-2 ly=-1 m=shout sq=-.05 fx=aura:r | .7 x=0~1@12 | .3 dip=5 B=17,-20 ly=0 ]*
        reprimand: .3 R=18,-20 L=-20,-48 pL=point b=.8 m=frown | [ .16 L=-16,-50 m=open lean=.05 | .16 L=-25,-46 m=frown | .16 L=-16,-50 m=open | .3 L=-25,-46 lean=0 e=closed | .3 e=open ]*
        no: .16 lx=-1.4 ht=-.05 e=closed m=flat | [ .18 lx=1.4 ht=.05 | .18 lx=-1.4 ht=-.05 ]3 | .25 rest
        deny: .25! B=12,-38 e=closed m=open b=-.4 | [ .15 L=-24,-38 R=24,-38 lx=-1.2 | .15 L=6,-36 R=-6,-38 lx=1.2 ]4 | .35 rest
        stomp: .25 l=2,-15 lean=.08 B=22,-38 b=.8 m=flat | .12! l=0,0 lean=-.02 sq=.09 B=20,-18 m=shout fx=dust | .5 sq=0 | .3 l=2,-15 lean=.08 B=22,-38 | .12! l=0,0 lean=-.02 sq=.09 B=20,-18 fx=dust | .6 m=frown | .35 rest
        slap: .3 L=-34,-50 lean=.1 b=.8 m=frown | .14! L=12,-46 lean=-.1 spin=.05 m=shout fx=clap | .5 | .3 L=-20,-24 e=closed | .35 rest
        annoyed: .25 e=half m=frown b=.8 | 1 lx=-1 | 1.4 lx=1 mk=vein | .3 rest
        vexed: .4 L=-7,-62 e=closed m=frown b=.6 hy=3 | .7 ht=-.08 | .4 L=-33,-34 ht=.08 e=half hy=0 m=open | .9 lx=1 mk=dots | .4 rest

        # ---------- Sorpresa y gestos con las manos ----------
        surprised: .14! B=31,-54 lean=-.09 hop=8 e=wide m=shout b=-.6 mk=bang | 1.2 B=30,-52~1,1@8 | .4 rest
        shocked: .14! B=15,-50 e=wide m=shout b=-1 lean=-.07 mk=bolt | 1.5 x=0~.4@12 | .4 rest
        aback: .2! x=6 lean=-.13 B=26,-48 e=wide m=ooh r=5,0 mk=bang | .9 | .4 x=0 lean=0 r=0,0 e=half mk=sweat | .4 rest
        overreact: .12! B=33,-68 lean=-.14 hop=16 e=wide m=shout b=-1 fx=bolt x=5 | .5 x=5~1@14 | .3 B=16,-54 x=3 lean=.06 | .8 e=dizzy x=0~.6@12 mk=sweat | .4 rest
        huh: .3 ht=.2 L=-23,-42 e=wide m=ooh lx=-.6 mk=question | 1.3 | .3 rest
        doubt: .35 L=11,-28 R=-11,-26 ht=.12 e=half m=flat b=.4 | 1.2 lx=-1 mk=dots | .4 rest
        think: .35 L=-5,-36 R=-6,-23 e=half m=flat ly=-.5 ht=.08 | 1.8 L=-5,-36~0,1@1.6 mk=dots | .35 rest
        consider: .35 L=-5,-36 R=-6,-23 e=closed m=flat ht=-.08 mk=dots | 1.2 | .2! e=open L=-22,-52 pL=point ht=.04 m=smirk mk=spark | .9 | .35 rest
        ponder reflect: .3 e=closed m=flat ht=.08 mk=dots | 2.2 ht=.08~.04@.5 | .3 rest
        shrug: .3! B=32,-38 hy=3 ht=.13 e=closed m=flat b=-.4 | .9 | .35 rest
        psych: .3! B=9,-36 dip=3 e=tight m=flat | .16! B=33,-46 dip=0 lean=-.05 m=tongue e=happy hop=5 | 1 ht=0~.08@2 | .35 rest
        point: .3 L=-22,-34 b=.2 | .14! L=-40,-42 pL=point lean=.05 lx=-1.2 m=open | 1.2 | .35 rest
        poke: .3 L=-26,-34 pL=point m=smirk lean=.03 | [ .12! L=-40,-34 lean=-.06 | .2 L=-28,-34 lean=.02 ]3 | .35 rest
        beckon: .3 L=-30,-48 lean=-.04 e=happy m=open | [ .18 L=-24,-38 lean=.03 | .2 L=-32,-50 lean=-.04 ]4 | .35 rest
        lookout: .35 L=-12,-65 lean=-.06 lx=-1.4 m=flat | .9 | .5 lx=1.4 lean=.06 | .9 | .35 rest
        lookback: .4 spin=.17 L=-14,-20 R=14,-20 | [ 1.3 spin=.18 ht=.05 e=open | .25 e=closed | 1.6 e=happy ht=-.05 | .5 e=open ]*
        me: .3 L=-5,-30 m=open e=open | .2 L=-9,-30 | .2 L=-4,-30 e=happy | .8 sq=-.03 | .35 rest
        handtoheart: .4 L=-1,-29 e=closed m=smile blush=1.1 | 1.5 hy=2 ly=.3 fx=hearts | .4 rest
        soothe: .35 L=-32,-40 lean=-.06 e=happy | [ .35 L=-34,-34 | .35 L=-31,-46 ]3 | .35 rest
        comfort: .35 B=30,-36 lean=-.05 b=-.6 m=smile | .4 L=-33,-36 R=8,-34 | [ .3 L=-34,-30 | .3 L=-32,-40 ]3 | .3 e=happy | .3 rest
        stroke: .35 L=-36,-34 lean=-.1 e=happy blush=1.2 | [ .3 L=-41,-30 | .3 L=-32,-36 ]4 | .35 rest
        rally: .3 L=-34,-46 lean=.07 m=open b=.4 | [ .13! L=-40,-34 lean=-.06 fx=clap | .22 L=-33,-46 lean=.04 ]2 | .4 L=-28,-62 e=happy m=shout | .4 | .35 rest
        pray: .4 B=4,-33 e=closed m=flat | .5 hy=5 ly=.7 | 1.6 fx=light | .5 rest
        ritualprayer: .5 sit=.45 dip=5 B=4,-32 e=closed m=flat | [ 1.6 hy=7 ly=.8 fx=light | 1.6 hy=2 ly=-.3 B=5,-40 ]*
        kneel: .5 dip=6 sq=.08 l=-4,1 r=5,-1 L=-3,-26 R=13,-9 hy=7 ly=.8 e=closed m=flat | 2 | .5 rest
        respect: .5 L=-3,-29 hy=5 ly=.8 e=closed m=flat b=-.4 | 1.9 fx=light | .5 rest
        prettyplease: .3 B=4,-37 e=star m=wavy b=-.8 blush=1.3 dip=2 | [ .22 ht=.1 hop=2 | .22 ht=-.1 hop=2 ]4 | .35 rest
        insist: .3 B=17,-36 b=-.5 m=open lean=.03 | [ .2 B=20,-28 hy=3 | .25 B=16,-38 hy=0 ]4 | .35 rest
        airquotes: .35 B=26,-60 pL=quotes pR=quotes e=half m=smirk ht=.06 | [ .16 B=26,-55 | .16 B=26,-61 ]3 | .5 lx=1 | .35 rest
        converse: .3 L=-26,-38 R=17,-22 m=open e=open | .4 L=-31,-34 m=smile ht=.06 | .35 R=27,-40 L=-18,-24 m=open lx=.6 | .4 R=31,-36 e=happy | .35 L=-28,-44 R=18,-24 m=open lx=-.4 | .4 rest
        elucidate: .35 L=-20,-50 pL=point R=17,-20 e=closed m=open | .5 L=-24,-54 | .3 L=-31,-38 e=open m=smile lx=-.8 | .5 L=-31,-38~2,2@1.6 m=open | .3 L=-20,-50 e=happy | .5 | .35 rest
        shush: .3 L=0,-41 pL=point lean=-.05 e=open m=ooh b=.3 | .7 hy=2 | .3 wink=R | .6 | .35 rest
        snap: .35 L=-28,-60 m=smirk e=half | .1! L=-26,-55 fx=spark | .7 wink=R m=grin | .35 rest
        blowkiss: .35 L=-2,-41 e=closed m=kiss | .4 | .3! L=-34,-46 lean=-.06 wink=R m=kiss fx=kiss | .9 | .35 rest
        hug: .35 B=33,-40 e=happy m=open lean=-.05 | .3 L=10,-29 R=-10,-26 e=closed m=smile blush=1.4 | 1.3 lean=0~.06@.9 fx=hearts | .4 rest
        embrace: .5 B=32,-36 e=happy blush=1.2 | .5 L=12,-31 R=-12,-28 e=closed blush=1.6 ht=.13 | 2 lean=0~.04@.45 fx=hearts | .5 rest
        dote: .35 dip=4 lean=-.09 L=-34,-22 e=heart m=open blush=1.5 | [ .3 L=-38,-18 | .3 L=-32,-22 fx=hearts ]4 | .4 rest
        charmed: .4 e=heart m=open blush=1.6 B=6,-36 | [ .7 lean=.1 ht=.12 x=3 fx=hearts | .7 lean=-.1 ht=-.12 x=-3 ]*
        loveheart: .4 B=17,-86 e=happy blush=1.4 m=open fx=bigheart | [ .5 lean=.08 hop=2 | .5 lean=-.08 hop=2 ]*
        scheme: .4 B=5,-30 e=half m=smirk b=.7 hy=3 | [ .25 L=-6,-32 R=4,-28 | .25 L=-4,-28 R=6,-32 ]*
        wringhands: .4 B=4,-26 e=sad m=wavy b=-.8 hy=2 | [ .3 L=-6,-28 R=3,-24 lx=-.7 | .3 L=-3,-24 R=6,-28 | .3 L=-6,-28 R=3,-24 lx=.7 | .3 L=-3,-24 R=6,-28 mk=sweat ]*
        confirm: .4 L=11,-28 R=-11,-26 m=flat | [ .3 hy=5 ly=.9 e=closed | .3 hy=0 ly=0 e=open | .3 hy=5 ly=.9 e=closed | 1.3 hy=0 ly=0 e=happy m=smile ]*
        malevolence: .5 hy=5 ly=.4 e=half b=1 m=smirk B=20,-20 | [ 1.1 B=30,-52 ly=-.3 hy=0 m=grin fx=aura:v | .9 B=31,-54~1,1@7 | 1 B=22,-34 m=smirk ]*
        linkpearl: .35 L=-25,-54 pL=pearl e=open lx=1 m=flat | .5 mk=dots | .5 m=open mk=- | .3 hy=4 e=closed m=smile | .5 hy=0 e=open m=open | .4 rest
        frighten: .35 B=24,-54 hy=3 e=wide m=tongue pL=claw pR=claw fx=ghost | [ .3 B=25,-60 lean=.07 | .3 B=24,-50 lean=-.07 ]3 | .15! B=28,-66 hop=8 m=shout | .5 | .35 rest
        earwiggle: .35 B=13,-88 pL=ear pR=ear e=happy m=smile | [ .16 B=13,-84 ht=.09 | .16 B=13,-90 ht=-.09 ]5 | .35 rest

        # ---------- Poses y cuerpo ----------
        pose: .35 L=-20,-22 R=18,-64 lean=.07 m=smirk r=4,0 | .9 wink=R mk=spark | .35 rest
        examineself: .35 L=-31,-36 ly=.9 lx=-1 | .7 | .35 L=-20,-24 R=31,-36 lx=1 spin=.05 | .7 | .4 off ly=0 lx=0 spin=1 e=happy | .3 rest
        visor: .3 B=20,-74 e=open m=flat | .25! B=21,-68 hy=2 | .5 | .3 B=20,-76 hy=-1 e=happy m=grin | .35 rest
        spectacles: .3 L=-11,-55 e=closed m=flat | .15! L=-11,-59 e=open m=smirk hy=-1 mk=glint | 1 | .35 rest
        stretch: .5 B=26,-74 sq=-.06 e=tight m=open ly=-.6 | .7 B=25,-80 y=2 | .3 B=30,-44 e=happy sq=.02 y=0 | .4 lean=.1 | .4 lean=-.1 | .35 rest
        easternstretch: .45 L=6,-32 R=22,-24 | .5 L=20,-36 R=6,-30 spin=.06 lean=.08 | .5 L=-20,-24 R=-20,-36 spin=-.06 lean=-.08 | .5 B=14,-78 spin=0 lean=0 e=closed | .4 | .35 rest
        limberup: .35 B=18,-20 | [ .35 l=-9,0 dip=5 lean=-.13 | .35 l=0,0 dip=0 lean=0 | .35 r=9,0 dip=5 lean=.13 | .35 r=0,0 dip=0 lean=0 ]2 | [ .22 B=30,-60 hop=4 | .22 B=24,-28 ]3 | .35 rest
        doze: .5 e=half m=flat hy=3 | .7 hy=9 ly=.9 e=closed ht=.1 mk=zzz | .8 | .12! hy=-1 ly=0 e=wide ht=0 mk=bang | .4 lx=-1 | .7 hy=9 ly=.9 lx=0 e=closed ht=-.1 mk=zzz | 1.2 | .4 rest
        lounge: .4 sit=1 dip=1 B=12,-12 | [ 2.4 r=0~0,2@.5 l=0~0,2@.5+.5 | 1.2 ht=.08 e=closed | 1.6 ht=-.05 e=open ]*
        groundsit: .45 sit=1 dip=2 B=16,-7 | [ 2.6 ht=0~.05@.25 | .16 e=closed | 2.2 e=open lx=-1 | 2 lx=.8 e=happy ]*
        lean: .5 lean=.13 L=11,-28 R=-11,-26 e=half r=-7,0 m=smirk | [ 2 ht=.05~.03@.3 | 1.5 e=closed | 1.5 e=half lx=-1 ]*
        changepose: .4 B=19,-21 lean=.05 m=smirk | 1.6 | .35 rest
        attention: .3! B=20,-15 sq=-.05 m=flat b=.2 lean=0 wing=-.2 | [ 2.4 y=0 | .15 e=closed | .1 e=open ]*
        atease: .4 L=-12,-20 R=12,-20 l=-3,0 r=3,0 m=flat | [ 2.2 lx=-.8 | 2.2 lx=.8 | .15 e=closed | .1 e=open ]*
        guard: .4 L=11,-29 R=-11,-26 l=-3,0 r=3,0 m=flat b=.5 | [ 1.6 lx=-1.2 | 1.6 lx=1.2 | 1 lx=0 ]*
        battlestance: .25! l=-6,0 r=6,0 dip=4 L=-20,-38 R=6,-30 b=.7 m=flat lean=-.05 | 1.4 dip=4~.8@1.2 L=-20,-38~1,1@1.2 | .35 rest
        box: .3 B=10,-36 b=.6 m=flat dip=2 | [ .1! L=-38,-42 lean=-.06 fx=punch | .14 L=-10,-36 lean=.02 | .1! R=36,-42 lean=.06 | .14 R=10,-36 lean=0 | .3 y=0~1.5@3 x=-3 | .1! L=-30,-62 dip=0 | .2 L=-10,-36 dip=2 x=0 ]*
        squats: .3 B=26,-34 m=flat | [ .5 dip=8 sq=.1 B=32,-32 e=tight | .4 dip=0 sq=-.02 B=22,-24 e=open m=open | .2 m=flat ]*
        pushups: .5 lean=1.42 y=17 x=-34 B=24,-46 e=open m=flat | [ .45 y=12 B=17,-40 e=tight sq=.03 | .4 y=20 B=26,-48 e=open sq=0 ]*
        situps: .5 lean=-1.35 y=17 x=34 B=15,-72 e=open m=flat | [ .5! lean=-.35 y=2 x=8 e=tight m=grin | .55 lean=-1.35 y=17 x=34 e=open m=open ]*
        breathcontrol: .4 B=16,-22 e=closed m=flat | [ 1.4 B=30,-52 sq=-.07 hy=-2 ly=-.4 m=smile | .5 | 1.4 B=16,-20 sq=.05 hy=2 ly=.2 m=ooh fx=breath | .4 ]*
        playdead: .2 L=-2,-30 e=wide m=ooh b=-1 | .3 lean=.3 e=dizzy | .4< lean=1.5 y=22 x=-32 B=26,-40 m=tongue | .1! y=25 fx=dust | [ 2.4 y=22 e=dizzy m=tongue | .12 e=open lx=-1 | .5 | .12 e=dizzy ]*
        backflip: .3 dip=6 B=20,-14 sq=.09 b=.3 m=flat | .75= dip=0 sq=0 flip=-1 hop=46 B=26,-56 | .18! dip=5 sq=.08 B=24,-30 fx=dust | .3 dip=0 sq=0 B=30,-62 e=happy m=grin | .6 | .35 rest
        twirl: .25 dip=2 B=10,-30 e=closed | .8 dip=0 spin=2 B=30,-40 y=3 e=happy | .4! B=24,-28 y=0 hy=4 r=4,0 m=open fx=sparkle | .6 | .35 rest
        blownaway: .2 L=-12,-62 e=tight m=wavy fx=wind lean=.08 | .9 lean=.17~.04@5 x=0~1@6 r=5,0 | .5! x=26 y=26 lean=.8 B=33,-62 e=wide m=shout r=0,0 | .5< x=20 y=4 lean=.2 flip=1 | .2! y=0 sq=.12 e=dizzy mk=stars fx=dust | .7 lean=0 sq=0 | .5 x=0 | .2 rest
        runwaywalk: .3 R=19,-22 L=-22,-18 e=half m=smirk | [ .3 x=-5 lean=-.07 l=4,-3 r=0,0 | .3 x=5 lean=.07 l=0,0 r=-4,-3 ]4 | .3 x=0 lean=.09 L=-12,-68 r=5,0 l=0,0 | .5 mk=spark wink=R | .5 spin=1 lean=0 | .35 rest
        hildibrand: .3 B=14,-28 b=.4 m=flat | .2! L=-38,-60 pL=point R=20,-22 lean=.09 r=6,0 m=grin mk=glint | [ 1.4 L=-38,-60~.6,.6@4 | .25! L=16,-66 R=22,-20 lean=-.08 | 1.2 mk=glint | .25! L=-38,-60 lean=.09 ]*
        haurchefant: .3 B=20,-40 e=star m=open blush=1.6 | [ .2 B=12,-30 dip=3 e=tight | .2 B=26,-44 dip=0 e=star m=shout ]3 | .3 L=8,-30 R=-8,-28 e=closed m=grin | .7 lean=0~.07@2 fx=hearts | .35 rest
        rangerpose1r: .25! L=-36,-66 R=16,-34 lean=.08 r=7,0 b=.6 m=grin fx=burst:r | [ 2 L=-36,-66~.5,.5@3 ]*
        rangerpose1l: .25! R=36,-66 L=-16,-34 lean=-.08 l=-7,0 b=.6 m=grin fx=burst:r | [ 2 R=36,-66~.5,.5@3 ]*
        rangerpose2r: .25! L=-34,-28 R=-14,-46 dip=4 r=8,0 lean=.05 b=.6 m=flat fx=burst:k | [ 2 L=-34,-28~.5,.5@3 ]*
        rangerpose2l: .25! R=34,-28 L=14,-46 dip=4 l=-8,0 lean=-.05 b=.6 m=flat fx=burst:k | [ 2 R=34,-28~.5,.5@3 ]*
        rangerpose3r: .25! L=-30,-78 R=32,-40 l=-7,0 dip=2 b=.5 m=open fx=burst:y | [ 2 L=-30,-78~.5,.5@3 ]*
        rangerpose3l: .25! R=30,-78 L=-32,-40 r=7,0 dip=2 b=.5 m=open fx=burst:y | [ 2 R=30,-78~.5,.5@3 ]*
        sabotender: .2! L=-32,-56 R=31,-22 l=-3,0 r=7,-6 e=wide m=ooh | .5 | .2! L=-31,-22 R=32,-56 l=-7,-6 r=3,0 | .5 | .2! L=-32,-56 R=31,-22 l=-3,0 r=7,-6 | .5 fx=needles | .35 rest
        poseoftheunbound: .4 B=6,-30 e=closed m=flat | .3! B=35,-62 e=open m=grin b=.4 l=-6,0 r=6,0 dip=2 fx=aura | 1.4 B=35,-62~.6,.6@5 | .4 rest
        divinearm: .4 L=-14,-24 e=closed b=.4 m=flat | .2! L=-32,-78 R=18,-22 e=open sq=-.04 fx=aura | 1.4 | .4 rest
        divinedisk: .4 B=6,-30 e=closed m=flat | .35 spin=1 L=-36,-46 R=28,-32 e=open b=.4 fx=disk | 1.4 lean=.06 | .4 rest
        divinetiara: .4 B=8,-32 e=closed m=flat | .5 B=17,-84 fx=light | .4! B=33,-52 e=open m=smile mk=spark | 1.1 | .4 rest
        pantomime: .3 B=16,-46 e=wide m=ooh fx=wall | [ .3 L=-24,-56 | .3 R=24,-56 | .3 L=-24,-34 | .3 R=24,-34 lx=1 | .3 L=-8,-46 R=8,-50 lx=0 lean=-.06 hy=1 ]2 | .4 e=happy off fx=- | .3 rest

        # ---------- Voz y música ----------
        songbird: .5 L=-3,-30 R=28,-40 e=closed m=open | [ .9 R=31,-48 m=shout lean=.05 ht=.06 fx=notes | .9 R=26,-36 m=open lean=-.05 ht=-.06 | .7 L=-28,-48 m=shout ly=-.5 | .6 L=-3,-30 ly=0 m=smile ]*
        hum: .3 e=closed B=14,-20 | [ .5 ht=.12 lean=.05 fx=notes | .5 ht=-.12 lean=-.05 ]*
        conduct: .4 L=-28,-50 pL=baton R=26,-40 e=closed m=flat | [ .3 L=-24,-36 R=24,-28 dip=1 | .3 L=-36,-46 R=32,-44 fx=notes | .3 L=-22,-48 R=22,-46 | .3 L=-30,-66 R=28,-60 dip=0 ly=-.3 ]*
        wasshoi: .3 B=24,-74 e=happy m=shout pL=uchiwa b=.2 | [ .22 hop=6 lean=.07 l=0,-5 | .1 l=0,0 sq=.04 | .22 hop=6 lean=-.07 r=0,-5 | .1 r=0,0 sq=.04 ]*
        uchiwasshoi: .3 B=26,-52 pL=uchiwa pR=uchiwa e=happy m=open | [ .25 L=-34,-70 R=20,-34 hop=5 lean=.08 | .25 L=-20,-34 R=34,-70 hop=5 lean=-.08 ]4 | .3! B=33,-74 spin=1 m=shout fx=petals | .7 | .35 rest
        littleladiesdance: .4 B=12,-32 pL=fan pR=fan e=closed | .6 L=-32,-52 R=8,-32 lean=.07 ht=.08 | .6 L=-8,-32 R=32,-52 lean=-.07 ht=-.08 | .6 B=20,-76 spin=1 fx=petals | .6 B=26,-36 hy=4 e=happy | .4 | .4 rest

        # ---------- Bailes ----------
        dance: .2 e=happy m=open B=20,-34 | [ .26 L=-30,-58 R=16,-24 lean=.1 ht=-.08 l=0,-4 | .1 l=0,0 | .26 L=-16,-24 R=30,-58 lean=-.1 ht=.08 r=0,-4 | .1 r=0,0 ]6 | .3! B=30,-66 hop=8 spin=1 | .3 rest
        stepdance: .3 B=17,-24 m=grin b=.3 | [ .22 L=-20,-44 R=14,-20 dip=4 l=-6,0 x=-4 | .22 L=-12,-22 R=20,-24 dip=0 l=0,-6 x=-2 | .22 R=20,-44 L=-14,-20 dip=4 l=0,0 r=6,0 x=4 | .22 R=12,-22 L=-20,-24 dip=0 r=0,-6 x=2 | .2 r=0,0 B=26,-50 hop=5 x=0 | .2 B=18,-24 dip=3 ]*
        harvestdance: .3 e=happy m=open B=26,-40 | [ .3 L=-30,-74 R=22,-26 hop=6 r=6,-6 lean=.09 | .15 r=0,0 | .3 L=-22,-26 R=30,-74 hop=6 l=-6,-6 lean=-.09 | .15 l=0,0 | .3 B=30,-66 hop=5 | .3 B=14,-34 spin=1 | .15 fx=notes ]*
        balldance: .5 L=-32,-46 R=10,-34 e=closed ht=.08 | [ .6 x=-7 lean=-.07 y=2 l=-4,0 | .5 x=0 lean=0 y=0 spin=1 l=0,0 | .6 x=7 lean=.07 y=2 r=4,0 | .5 x=0 lean=0 y=0 r=0,0 fx=sparkle | .7 L=-34,-56 R=30,-28 hy=3 | .4 L=-32,-46 R=10,-34 hy=0 ]*
        mandervilledance: .3 B=18,-22 m=grin b=.4 e=open l=-4,0 r=4,0 | [ .18 dip=5 x=-4 lean=.09 | .18 dip=2 x=0 lean=0 | .18 dip=5 x=4 lean=-.09 | .18 dip=2 x=0 lean=0 | .18 dip=5 x=-4 lean=.09 | .18 dip=2 x=0 lean=0 | .16! L=-30,-76 dip=0 hop=5 m=shout | .16 L=-18,-22 dip=4 | .16! R=30,-76 dip=0 hop=5 | .16 R=18,-22 dip=4 | .3 B=31,-62 dip=6 e=happy sq=.06 | .3 B=18,-22 dip=0 sq=0 e=open m=grin ]*
        bombdance: .3 B=24,-52 e=tight m=grin | [ .7 x=0~2@7 lean=0~.07@7 B=24,-52~3,3@7 dip=4 fx=steam | .25! B=33,-72 dip=0 hop=15 e=wide m=shout fx=burst x=0 lean=0 | .3 B=24,-46 dip=3 e=tight m=grin ]*
        thavdance: .4 L=-31,-52 R=31,-34 e=closed m=smile | [ .5 L=-33,-36 R=33,-56 x=-4 lean=.09 ht=-.09 | .5 L=-33,-56 R=33,-36 x=4 lean=-.09 ht=.09 | .5 B=10,-84 x=0 lean=0~.05@3 | .5 B=30,-44 spin=1 lean=0 | .4 x=0~3@2.5 e=happy ]*
        golddance: .5 B=5,-90 e=closed ht=0 | [ .35 hx=-5 x=3 | .35 hx=5 x=-3 | .35 hx=-5 x=3 | .35 hx=5 x=-3 | .5 hx=0 x=0 B=32,-52 e=happy fx=sparkle | .5 B=33,-36 dip=4 | .5 B=5,-90 dip=0 e=closed spin=1 ]*
        sundance: .4 L=-20,-74 R=20,-24 e=half m=smirk blush=1.2 | [ .4 x=-5 lean=.12 dip=2 | .4 x=5 lean=-.12 dip=0 | .4 x=-5 lean=.12 dip=2 | .4 x=0 lean=0 R=20,-74 L=-20,-24 dip=0 | .4 x=5 lean=-.12 dip=2 | .4 x=-5 lean=.12 dip=0 | .5 B=30,-60 spin=1 x=0 lean=0 | .3 L=-20,-74 R=20,-24 wink=R ]*
        mogdance: .3 e=happy m=open B=26,-40 wing=0~.7@6 | [ .3 L=-32,-64 R=26,-30 y=8 lean=.12 | .3 L=-26,-30 R=32,-64 y=8 lean=-.12 | .3 B=30,-66 y=16 spin=1 fx=sparkle | .3 B=22,-28 y=0 sq=.06 lean=0 | .22 hop=5 sq=0 ht=.1 | .22 hop=5 ht=-.1 ]*
        easterndance: .4 B=20,-60 e=closed m=smile | [ .4 L=-34,-66 R=10,-52 lean=.07 l=-5,0 | .3 L=-28,-56 R=16,-60 l=0,0 | .4 L=-10,-52 R=34,-66 lean=-.07 r=5,0 | .3 L=-16,-60 R=28,-56 r=0,0 | .2 B=8,-34 dip=2 lean=0 | .15! B=3,-34 fx=clap | .3 B=20,-60 dip=0 ]*
        moonlift: .3 B=16,-34 e=happy m=open | [ .25 B=30,-70 hop=4 lean=.06 | .25 B=16,-34 dip=4 | .25 B=30,-70 hop=4 lean=-.06 dip=0 | .25 B=16,-34 dip=4 | .3 L=-30,-70 R=16,-30 x=-6 dip=0 l=-4,0 | .3 R=30,-70 L=-16,-30 x=6 l=0,0 r=4,0 | .3 x=0 r=0,0 B=22,-40 spin=1 ]*
        yoldance: .3 B=32,-46 b=.3 m=open | [ .3 lean=.13 l=-4,-6 L=-34,-32 R=33,-62 | .2 l=0,0 sq=.05 fx=dust | .3 lean=-.13 r=4,-6 L=-33,-62 R=34,-32 | .2 r=0,0 sq=.05 fx=dust | .4 B=34,-50 lean=0 spin=1 y=3 | .25 y=0 dip=4 | .25 dip=0 hop=8 m=shout ]*
        boxstep: .3 B=16,-32 m=smile e=happy | [ .28 x=-6 l=-3,-4 lean=.05 L=-20,-38 R=12,-26 | .28 l=0,0 hy=2 | .28 x=6 r=3,-4 lean=-.05 L=-12,-26 R=20,-38 | .28 r=0,0 hy=0 ]*
        sidestep: .3 B=18,-26 m=grin e=happy | [ .22 x=-9 l=-6,0 B=26,-40 | .22 l=0,0 B=5,-34 fx=clap | .22 x=0 B=20,-28 | .22 x=9 r=6,0 B=26,-40 | .22 r=0,0 B=5,-34 fx=clap | .22 x=0 B=20,-28 ]*
        getfantasy: .3 L=-12,-50 R=20,-22 e=happy m=open | [ .25 L=-30,-62 x=-4 lean=.08 | .25 L=-12,-50 x=0 lean=0 | .25 L=-30,-62 x=-4 lean=.08 | .25 L=-14,-24 R=12,-50 x=0 lean=0 | .25 R=30,-62 x=4 lean=-.08 | .25 R=12,-50 x=0 lean=0 | .4 B=6,-34 spin=1 | .4! L=-34,-52 pL=point R=20,-22 wink=R fx=sparkle | .2 pL=- L=-12,-50 ]*
        popotostep: .25 B=14,-30 e=happy m=smile | [ .18 l=0,-7 L=-10,-34 R=18,-22 ht=.08 | .14 l=0,0 | .18 r=0,-7 L=-18,-22 R=10,-34 ht=-.08 | .14 r=0,0 | .18 l=0,-7 L=-10,-34 R=18,-22 ht=.08 | .14 l=0,0 | .24 hop=7 B=28,-54 spin=1 m=open ]*
        heeltoe: .3 B=19,-22 m=grin | [ .18 l=-9,-2 lean=.05 | .16 l=0,0 | .18 l=4,-3 | .16 l=0,0 lean=0 | .18 r=9,-2 lean=-.05 | .16 r=0,0 | .18 r=-4,-3 | .16 r=0,0 lean=0 | .2 hop=5 e=happy ]*
        goobbuedo: .3 B=27,-54 e=half m=open | [ .45 lean=.16 l=0,-7 L=-24,-66 R=30,-44 ht=.08 | .2! l=0,0 sq=.07 fx=dust | .45 lean=-.16 r=0,-7 L=-30,-44 R=24,-66 ht=-.08 | .2! r=0,0 sq=.07 fx=dust | .4 lean=0 B=32,-34 sq=.1 dip=4 e=happy | .3 B=27,-54 sq=0 dip=0 e=half ]*
        mandervillemambo: .25 B=16,-28 m=grin e=happy b=.2 | [ .2 x=-5 lean=.1 L=-22,-40 R=10,-28 | .2 x=5 lean=-.1 L=-10,-28 R=22,-40 | .2 x=-5 lean=.1 L=-22,-40 R=10,-28 | .2 x=0 lean=0 B=30,-68 hop=6 m=shout | .2 x=5 lean=-.1 L=-10,-28 R=22,-40 | .2 x=-5 lean=.1 L=-22,-40 R=10,-28 m=grin | .4 x=0 lean=0 spin=1 B=20,-50 | .2 L=-32,-60 R=18,-22 r=6,0 | .2 r=0,0 ]*
        flamedance: .3 B=30,-40 e=half m=smirk | [ .35 L=-34,-68 R=30,-26 lean=.1 x=-4 fx=embers | .35 L=-30,-26 R=34,-68 lean=-.1 x=4 | .3 B=33,-50 spin=1 x=0 lean=0 | .2 dip=5 B=26,-20 | .3! dip=0 B=30,-78 hop=9 m=shout | .2 B=30,-40 m=smirk ]*
        beesknees: .25 B=12,-14 dip=5 e=happy m=open | [ .16 L=6,-13 R=-6,-13 l=5,0 r=-5,0 | .16 B=13,-14 l=-4,0 r=4,0 | .16 L=6,-13 R=-6,-13 l=5,0 r=-5,0 | .16 B=13,-14 l=-4,0 r=4,0 | .25 B=30,-62 dip=0 l=0,0 r=0,0 hop=5 | .2 B=13,-14 dip=5 ]*
        lalihop: .25 B=20,-26 e=happy m=shout | [ .2 L=-30,-66 hop=7 l=-3,-4 | .12 sq=.05 l=0,0 L=-20,-26 | .2 R=30,-66 hop=7 r=3,-4 | .12 sq=.05 r=0,0 R=20,-26 | .2 B=30,-70 hop=9 sq=0 | .12 sq=.05 B=20,-26 | .3 spin=1 sq=0 B=26,-40 ]*
        lophop: .25 B=12,-86 pL=ear pR=ear e=happy m=smile | [ .22 hop=9 x=-6 lean=-.06 | .1 sq=.06 | .22 hop=9 x=0 lean=0 sq=0 | .1 sq=.06 | .22 hop=9 x=6 lean=.06 sq=0 | .1 sq=.06 | .22 hop=9 x=0 lean=0 sq=0 | .1 sq=.06 | .3 B=14,-34 pL=- pR=- sq=0 ht=.12 | .3 ht=-.12 | .2 pL=ear pR=ear B=12,-86 ht=0 ]*
        breakdance: .3 B=22,-30 dip=4 m=grin b=.4 | .3 lean=.35 L=-24,-10 r=12,-6 | .3 lean=-.35 R=24,-10 r=0,0 l=-12,-6 | .3 l=0,0 lean=0 dip=5 | .3 flip=.5 y=26 B=20,-88 | 1.6= spin=3 l=-9,-4 r=9,-4 | .35 flip=1 y=0 dip=4 l=0,0 r=0,0 B=22,-20 fx=dust | .3! dip=0 L=11,-30 R=-11,-27 lean=.08 m=smirk e=half | 1 mk=glint | .35 rest
        simulationm: .3 L=-20,-36 R=20,-20 e=open m=flat | [ .1! L=-32,-36 R=32,-58 ht=.1 | .25 | .1! L=-32,-58 R=32,-36 ht=-.1 | .25 | .1! B=26,-26 ht=0 spin=.12 | .25 | .1! spin=-.12 B=28,-66 | .25 | .1! spin=0 L=-34,-46 R=34,-46 dip=4 fx=scan | .3 | .1! dip=0 B=20,-24 ]*
        simulationf: .3 B=18,-26 e=half m=smirk | [ .3 L=-14,-68 R=19,-22 x=-5 lean=.1 | .3 x=4 lean=-.09 | .3 x=-5 lean=.1 | .1! L=-34,-46 pL=point x=0 lean=0 fx=scan | .3 | .3 pL=- R=14,-68 L=-19,-22 x=5 lean=-.1 | .3 x=-4 lean=.09 | .4 spin=1 x=0 lean=0 B=30,-42 | .3 B=18,-26 wink=R ]*

        # ---------- Animadores con sus luces ----------
        cheeronblue: .25 L=-26,-46 pL=stick:b e=happy m=shout R=17,-24 | [ .2 L=-30,-74 y=2 | .2 L=-26,-48 dip=2 y=0 | .2 L=-30,-74 y=2 dip=0 | .3 L=-26,-48 y=0 ]*
        cheerwaveyellow: .3 B=26,-72 pL=stick:y pR=stick:y e=happy m=open | [ .5 L=-36,-64 R=14,-80 lean=-.1 ht=-.06 | .5 L=-14,-80 R=36,-64 lean=.1 ht=.06 ]*
        cheerjumpred: .2 B=24,-44 pL=stick:r pR=stick:r e=happy m=shout | [ .32 hop=14 B=31,-78 | .14 B=24,-46 sq=.07 | .32 hop=14 B=31,-78 sq=0 spin=1 | .14 B=24,-46 sq=.07 | .02 sq=0 ]*
        cheeronbright: .25 L=-26,-46 pL=stick:w e=happy m=shout R=17,-24 | [ .2 L=-30,-74 y=2 | .2 L=-26,-48 dip=2 y=0 | .2 L=-30,-74 y=2 dip=0 | .3 L=-26,-48 y=0 ]*
        cheeronorange: .25 L=-26,-46 pL=stick:o e=happy m=shout R=17,-24 | [ .2 L=-30,-74 y=2 | .2 L=-26,-48 dip=2 y=0 | .2 L=-30,-74 y=2 dip=0 | .3 L=-26,-48 y=0 ]*
        cheerwaveviolet: .3 B=26,-72 pL=stick:v pR=stick:v e=happy m=open | [ .5 L=-36,-64 R=14,-80 lean=-.1 ht=-.06 | .5 L=-14,-80 R=36,-64 lean=.1 ht=.06 ]*
        cheerwavepink: .3 B=26,-72 pL=stick:p pR=stick:p e=happy m=open | [ .5 L=-36,-64 R=14,-80 lean=-.1 ht=-.06 | .5 L=-14,-80 R=36,-64 lean=.1 ht=.06 ]*
        cheerjumpgreen: .2 B=24,-44 pL=stick:g pR=stick:g e=happy m=shout | [ .32 hop=14 B=31,-78 | .14 B=24,-46 sq=.07 | .32 hop=14 B=31,-78 sq=0 spin=1 | .14 B=24,-46 sq=.07 | .02 sq=0 ]*
        cheerjumpindigo: .2 B=24,-44 pL=stick:i pR=stick:i e=happy m=shout | [ .32 hop=14 B=31,-78 | .14 B=24,-46 sq=.07 | .32 hop=14 B=31,-78 sq=0 spin=1 | .14 B=24,-46 sq=.07 | .02 sq=0 ]*
        cheerrhythmred: .25 B=23,-36 pL=stick:r pR=stick:r e=happy m=open | [ .18 L=-34,-50 lean=.06 | .18 L=-22,-34 | .18 R=34,-50 lean=-.06 | .18 R=22,-34 lean=0 | .18! B=30,-72 hop=5 | .18 B=23,-36 ]*
        cheerrhythmviolet: .25 B=23,-36 pL=stick:v pR=stick:v e=happy m=open | [ .18 L=-34,-50 lean=.06 | .18 L=-22,-34 | .18 R=34,-50 lean=-.06 | .18 R=22,-34 lean=0 | .18! B=30,-72 hop=5 | .18 B=23,-36 ]*
        cheerrhythmbright: .25 B=23,-36 pL=stick:w pR=stick:w e=happy m=open | [ .18 L=-34,-50 lean=.06 | .18 L=-22,-34 | .18 R=34,-50 lean=-.06 | .18 R=22,-34 lean=0 | .18! B=30,-72 hop=5 | .18 B=23,-36 ]*
        cheerlightyellow: .3 B=8,-40 pL=stick:y pR=stick:y e=closed | [ .7 B=32,-60 e=happy m=open fx=sparkle | .5 B=30,-76 y=2 | .7 B=8,-40 y=0 e=closed m=smile ]*
        cheerlightblue: .3 B=8,-40 pL=stick:b pR=stick:b e=closed | [ .7 B=32,-60 e=happy m=open fx=sparkle | .5 B=30,-76 y=2 | .7 B=8,-40 y=0 e=closed m=smile ]*
        cheerlightgreen: .3 B=8,-40 pL=stick:g pR=stick:g e=closed | [ .7 B=32,-60 e=happy m=open fx=sparkle | .5 B=30,-76 y=2 | .7 B=8,-40 y=0 e=closed m=smile ]*

        # ---------- Comer y beber ----------
        eatriceball: .35 L=-14,-34 R=9,-26 pL=onigiri e=happy | [ .25 L=-7,-37 m=open | .1! L=-5,-39 | .9 L=-14,-32 m=chew chew=.5~.5@2.4 e=closed blush=1.3 ]3 | .3 pL=- e=happy m=smile chew=0 L=-4,-24 | .6 fx=hearts | .35 rest
        eatapple: .3 L=-16,-32 R=8,-26 | .3 L=-8,-26~5,0@3 pL=apple | .4 | [ .22 L=-7,-37 m=open | .1! L=-5,-39 | .8 L=-15,-34 m=chew chew=.5~.5@2.8 e=happy ]3 | .35 rest
        eatchocolate: .35 L=-13,-34 R=9,-28 pL=choco e=star | [ .25 L=-6,-37 m=open | .1! L=-4,-39 | 1 L=-14,-33 m=chew chew=.4~.4@2 e=closed blush=1.5 ht=0~.08@.8 ]2 | .5 e=happy m=smile chew=0 fx=hearts | .35 rest
        eategg: .3 L=-13,-34 pL=egg R=10,-30 | [ .14! L=-13,-28 fx=clap | .2 L=-13,-36 ]2 | [ .22 L=-6,-37 m=open | .1! L=-4,-39 | .8 L=-14,-33 m=chew chew=.5~.5@2.6 e=happy ]2 | .4 chew=0 m=smile | .35 rest
        eatpumpkincookie: .35 L=-13,-34 R=9,-28 pL=cookie e=happy | [ .22 L=-6,-37 m=open | .1! L=-4,-39 fx=crumbs | .8 L=-14,-33 m=chew chew=.5~.5@3 e=closed ]3 | .35 rest
        eatpizza: .35 L=-16,-46 pL=pizza R=9,-28 ly=-.6 e=star m=open | [ .3 L=-7,-40 | .3 L=-22,-50 m=chew chew=.5~.5@2.4 e=closed | .7 L=-16,-44 ]3 | .4 chew=0 e=happy m=smile ly=0 | .35 rest
        eatchicken: .3 L=-14,-36 pL=chicken R=9,-28 b=.4 e=star | [ .16! L=-5,-39 m=shout | .22 L=-20,-36 lean=.07 m=chew chew=.6~.4@3 e=tight | .5 L=-16,-34 lean=0 ]4 | .4 chew=0 e=happy m=smile | .35 rest
        eattaco: .35 L=-11,-34 R=7,-32 pL=taco ht=.2 e=happy | [ .22 L=-6,-38 R=9,-34 m=open | .1! L=-4,-39 fx=crumbs | .8 L=-13,-33 R=6,-31 m=chew chew=.5~.5@2.6 e=closed ]3 | .35 rest
        devourtaco: .3 L=-11,-34 R=7,-32 pL=taco ht=.2 e=star | [ .12! L=-4,-39 m=shout fx=crumbs | .3 L=-12,-34 m=chew chew=.6~.4@4.5 e=tight ]*
        breakfast: .3 L=-12,-36 pL=toast e=wide mk=bang | .2 L=-3,-40 m=chew | [ .14 l=0,-6 r=0,0 lean=.12 x=-6 off pL=mouthtoast mk=sweat | .14 l=0,0 r=0,-6 x=-2 ]7 | .4 r=0,0 x=0 lean=0 chew=.5~.5@3 e=happy | .35 rest
        tea: .4 L=-12,-32 R=7,-26 pL=teacup pR=saucer e=closed | .35 L=-4,-39 m=ooh hy=-1 | .8 fx=steam | .4 L=-14,-32 m=smile e=happy blush=1.2 | .5 | .3 L=-4,-39 m=ooh e=closed | .6 | .4 rest
        drinkgreentea: .4 L=-6,-30 R=6,-30 pL=chawan e=closed | .5 L=-5,-38 R=5,-37 m=ooh hy=-1 | .9 | .4 L=-6,-30 R=6,-30 m=smile hy=2 fx=steam blush=1.2 | .9 | .4 rest
        savortea: .4 L=-6,-30 R=6,-30 pL=chawan e=closed fx=steam | [ .6 L=-5,-38 R=5,-37 m=ooh hy=-1 | 1.1 | .6 L=-6,-30 R=6,-30 m=smile hy=2 blush=1.2 | 1.8 ht=0~.04@.5 ]*
        gridaniansip: .4 L=-14,-34 pL=cup:g e=happy | .35 L=-5,-39 e=closed m=ooh | .9 | .4 L=-15,-34 e=happy m=smile blush=1.3 | .7 | .4 rest
        uldahnsip: .4 L=-14,-34 pL=cup:u e=happy | .35 L=-5,-39 e=closed m=ooh | .9 | .4 L=-15,-34 e=happy m=smile blush=1.3 | .7 | .4 rest
        lominsansip: .4 L=-14,-34 pL=cup:l e=happy | .35 L=-5,-39 e=closed m=ooh | .9 | .4 L=-15,-34 e=happy m=smile blush=1.3 | .7 | .4 rest
        gridaniangulp: .4 L=-14,-34 pL=cup:g e=happy | [ .3! L=-4,-42 R=18,-22 ly=-1 e=tight m=ooh lean=-.07 | 1.3 L=-4,-42~0,1@3 | .3 L=-18,-32 ly=0 lean=0 e=happy m=open blush=1.5 | .9 m=grin ]*
        uldahngulp: .4 L=-14,-34 pL=cup:u e=happy | [ .3! L=-4,-42 R=18,-22 ly=-1 e=tight m=ooh lean=-.07 | 1.3 L=-4,-42~0,1@3 | .3 L=-18,-32 ly=0 lean=0 e=happy m=open blush=1.5 | .9 m=grin ]*
        lominsangulp: .4 L=-14,-34 pL=cup:l e=happy | [ .3! L=-4,-42 R=18,-22 ly=-1 e=tight m=ooh lean=-.07 | 1.3 L=-4,-42~0,1@3 | .3 L=-18,-32 ly=0 lean=0 e=happy m=open blush=1.5 | .9 m=grin ]*
        toast: .35 L=-20,-36 pL=glass e=happy | .3! L=-32,-62 m=shout lean=-.05 fx=clink | .8 | .35 L=-5,-41 m=ooh e=closed ly=-.4 lean=0 | .8 | .3 L=-18,-34 ly=0 m=open e=happy blush=1.5 | .5 | .35 rest

        # ---------- Con cosas en las manos ----------
        read: .4 L=-7,-28 R=7,-28 pR=book ly=1 e=half m=flat | .7 lx=-.8 | .7 lx=.8 | .3 L=-1,-32 | .2 L=-7,-28 lx=-.8 | .8 lx=.8 e=open | .5 e=happy m=smile | .4 rest
        study: .4 L=-10,-30 pL=quill R=7,-26 pR=openbook ly=.9 m=flat | [ 1.4 L=-5,-30~3,1@2.4 lx=-.4 | .5 L=-6,-37 ly=-.5 mk=dots e=half | .8 | .3 L=-10,-30 ly=.9 mk=- e=open ]*
        reference: .4 L=-6,-28 R=8,-28 pR=book ly=1 e=half | .3 L=-1,-32 | .3 L=-6,-28 | .3 L=-1,-32 | .3 L=-6,-28 lx=-.7 | .2! e=wide L=-24,-56 pL=point m=open ly=0 mk=bang | .9 e=happy | .4 rest
        pen: .4 L=-10,-30 pL=quill R=7,-27 pR=notebook ly=.9 m=flat | [ .9 L=-5,-31~3,1@3 | .5 L=-9,-34 ly=0 e=closed | .3 ly=.9 e=open ]*
        carrybook: .4 B=10,-22 pR=books e=wide m=flat b=-.3 | [ .4 lean=.05 x=-3 l=0,-4 | .15 l=0,0 | .4 lean=-.05 x=3 r=0,-4 | .15 r=0,0 mk=sweat ]*
        tomestone: .35 L=-9,-32 pL=tome R=6,-26 ly=.8 | [ .25 R=-3,-30 | .25 R=-5,-34 ]4 | .5 e=happy m=open | .35 rest
        tomescroll: .4 L=-9,-32 pL=tome ly=.8 e=half | [ .3 R=-4,-30 | .3 R=-5,-36 | .9 R=2,-28 lx=-.3 | .3 R=-4,-30 | .3 R=-5,-36 | .7 R=2,-28 e=happy | .4 e=half ]*
        magitype: .4 B=11,-30 e=open m=flat fx=keys b=.2 | [ .12 L=-14,-28 R=8,-32 | .12 L=-8,-32 R=14,-28 ]8 | .2! L=-22,-44 pL=point m=smirk | .1! L=-22,-38 fx=scan e=happy | .7 | .35 rest
        photograph: .4 B=9,-44 pR=camera wink=L m=smile | .7 lean=-.06 wink=L | .08! fx=flash wink=L | .5 wink=L | .3 B=10,-30 e=happy m=grin | .6 wink=R | .35 rest
        visage: .4 L=-16,-50 R=16,-66 pL=frame pR=frame wink=L m=smile | .9 lean=.06 wink=L | .08! fx=flash wink=L | .6 e=happy m=grin | .35 rest
        sweep: .4 L=-12,-34 R=9,-24 pL=broom m=smile | [ .35 L=-17,-32 R=3,-23 lean=.06 lx=-.6 fx=dustL | .35 L=-7,-34 R=14,-24 lean=-.04 lx=.2 ]*
        water: .4 L=-28,-32 pL=can lean=-.05 e=happy | [ .8 L=-30,-34 fx=water ht=-.05 | .8 L=-28,-30 ht=.05 ]*
        shakedrink: .4 L=-8,-40 R=6,-32 pL=shaker m=smirk e=open | [ .1 L=-14,-46 R=0,-38 | .1 L=-6,-36 R=8,-28 | .1 L=-14,-46 R=0,-38 | .1 L=-6,-36 R=8,-28 | .1 L=-14,-54 R=0,-46 | .1 L=-6,-44 R=8,-36 ht=.05 | .1 L=-14,-54 R=0,-46 | .1 L=-6,-44 R=8,-36 ht=-.05 e=happy ]*
        bouquet: .4 L=-6,-28 R=7,-26 pL=bouquet e=closed blush=1.3 | [ .8 L=-6,-32 hy=4 ly=.6 | .8 L=-6,-28 hy=0 ly=0 e=happy fx=petals | .7 ht=.1 | .7 ht=-.05 e=closed ]*
        blowbubbles: .4 L=-10,-37 pL=pipe R=16,-22 e=open m=ooh | .8 fx=bubbles ly=-.2 | .8 e=closed | .5 L=-18,-34 e=happy m=open ly=-.6 | .7 | .35 rest
        flowershower: .4 L=-8,-28 R=7,-26 pR=petalbasket e=happy | .25! L=-32,-74 m=open fx=petals | .4 | .3 L=-8,-28 | .25! L=-32,-74 hop=5 fx=petals | .9 L=-32,-70~2,2@2 | .35 rest
        fryegg: .4 L=-24,-28 pL=pan R=17,-24 m=smile ly=.4 | [ .5 L=-24,-28~2,.5@3 fx=sizzle | .15 L=-24,-24 | .2! L=-24,-36 fx=eggflip ly=-.6 e=wide | .5 L=-24,-28 ly=.4 e=happy ]2 | .4 m=grin | .35 rest
        magictrick: .4 L=-16,-32 R=12,-30 pR=tophat pL=wand e=happy m=smirk | [ .2 L=4,-46 | .2 L=0,-42 ]2 | .2! L=-28,-62 m=shout e=star fx=doves | 1.2 | .4 hy=6 ly=.6 e=closed | .35 rest
        gratuity: .3 L=-22,-34 m=smirk e=half | .12! L=-24,-46 fx=coin | .6 ly=-.6 e=open | .2! L=-24,-38 ly=0 e=happy m=grin | .5 | .35 rest
        throw: .3 dip=4 L=-18,-12 pL=snowball e=happy | .35 dip=0 L=-34,-62 lean=.12 m=grin b=.3 | .12! L=-20,-40 lean=-.12 pL=- fx=throw | .7 e=happy m=open | .35 rest
        paintblack: .35 L=-24,-34 pL=brush:k m=smirk | .3 L=-32,-64 lean=.09 b=.3 | .14! L=6,-32 lean=-.1 fx=paint:k m=shout | .7 | .3 L=-22,-50 e=happy m=grin | .4 | .35 rest
        paintred: .35 L=-24,-34 pL=brush:r m=smirk | .3 L=-32,-64 lean=.09 b=.3 | .14! L=6,-32 lean=-.1 fx=paint:r m=shout | .7 | .3 L=-22,-50 e=happy m=grin | .4 | .35 rest
        paintyellow: .35 L=-24,-34 pL=brush:y m=smirk | .3 L=-32,-64 lean=.09 b=.3 | .14! L=6,-32 lean=-.1 fx=paint:y m=shout | .7 | .3 L=-22,-50 e=happy m=grin | .4 | .35 rest
        paintblue: .35 L=-24,-34 pL=brush:b m=smirk | .3 L=-32,-64 lean=.09 b=.3 | .14! L=6,-32 lean=-.1 fx=paint:b m=shout | .7 | .3 L=-22,-50 e=happy m=grin | .4 | .35 rest
        splash: .3 dip=6 B=14,-8 e=happy m=smile | .16! dip=0 B=30,-60 m=shout fx=splash hop=4 | .7 | .3 dip=6 B=14,-8 | .16! dip=0 B=30,-60 fx=splash hop=4 | .7 | .35 rest
        showright: .4 L=-33,-46 R=17,-22 pL=sign lean=.05 lx=-1 e=happy m=open | [ 1.2 L=-33,-46~0,1@1 | .5 lx=.2 | .8 e=closed | .5 e=happy lx=-1 ]*
        showleft: .4 R=33,-46 L=-17,-22 pR=sign lean=-.05 lx=1 e=happy m=open | [ 1.2 R=33,-46~0,1@1 | .5 lx=-.2 | .8 e=closed | .5 e=happy lx=1 ]*
        navigate: .4 L=-12,-30 R=12,-30 pR=map ly=.9 m=flat | .7 lx=-.7 | .6 lx=.7 | .4 L=-13,-65 ly=-.2 lx=-1.4 | .7 | .15! L=-40,-46 pL=point e=happy m=open | .9 | .35 rest

        # ---------- Combate y magia ----------
        sheathe: .3 L=-20,-40 pL=blade b=.3 m=flat | .3 L=12,-26 | .2 L=16,-20 pL=- | .4 e=closed | .3 rest
        draw: .25 L=14,-22 b=.5 m=flat | .15! L=-32,-50 pL=blade fx=spark l=-4,0 | .9 dip=2 | .35 rest
        zantetsuken: .4 L=13,-22 R=16,-20 dip=5 e=closed m=flat b=.4 l=-6,0 r=5,0 | .7 | .08! x=-16 L=-36,-40 pL=blade dip=2 e=open fx=slash | .7 | .5 L=12,-26 x=-10 | .3 L=16,-20 pL=- e=closed | .15! hy=2 fx=spark | .5 x=0 l=0,0 r=0,0 dip=0 | .35 rest
        megaflare: .4 dip=6 B=14,-14 e=closed b=.6 m=flat hy=5 | .5 y=14 dip=0 B=34,-50 hy=0 wing=.8 e=open fx=charge | .7 y=16~1@2 B=34,-50~1,1@8 ly=-.5 m=shout | .15! ly=.4 fx=flare | 1.2 x=0~1@14 | .4 y=0 off | .35 rest
        crimsonlotus: .3 L=-14,-26 R=12,-30 dip=4 b=.7 m=flat fx=embers | .15! L=-38,-46 lean=-.08 dip=1 m=shout | .15 L=-12,-30 | .15! R=38,-46 lean=.08 | .2 R=12,-30 dip=5 | .25! L=-28,-80 dip=0 hop=18 spin=1 fx=lotus | .9 L=-28,-74 | .35 rest
        iceheart: .4 B=8,-36 e=closed | .7 spin=2 y=8 B=30,-70 fx=ice | .3! y=4 L=-32,-60 R=30,-34 e=open m=smile | 1.2 y=4~1.5@.6 | .4 y=0 | .35 rest
        powerup: .4 dip=6 B=18,-22 e=tight m=grin b=.8 l=-5,0 r=5,0 | .9 x=0~1@14 fx=aura:y | .15! dip=1 B=26,-34 m=shout e=open ly=-.5 sq=-.04 fx=aura:y | 1.4 x=0~1.2@14 | .4 rest
        ultima: .5 B=6,-32 e=closed b=.4 m=flat | .6 y=12 B=33,-56 fx=charge | .8 y=14~1@1 ly=-.4 e=open | .15! B=36,-76 m=shout fx=ultima | 1.3 x=0~.8@14 | .5 y=0 | .35 rest
        sundering: .5 L=-28,-48 R=28,-48 e=closed b=.4 m=flat | [ 1.1 L=-34,-60 R=34,-36 e=open fx=orbs y=4 | 1.1 L=-34,-36 R=34,-60 m=smirk | .5 B=8,-40 | .3! B=35,-52 m=shout ]*
        adventoflight: .4 L=-6,-30 hy=3 e=closed m=flat | .5 L=-28,-80 hy=-1 ly=-.8 e=open fx=beam | 1.6 m=smile L=-28,-80~.5,1@1 | .5 rest
        allsaintscharm: .35 L=-24,-44 pL=wand m=smirk | .5 L=-24,-50~6,5@2 fx=sparkle | .15! L=-36,-46 lean=-.06 m=open e=happy fx=pumpkin | 1.2 | .35 rest

        # ---------- Solo la cara ----------
        straightface: .2 e=open m=flat | 3 | .3 rest
        smile: .2 e=happy m=smile blush=1.1 | 3 ht=0~.03@.5 | .3 rest
        grin: .2 e=happy m=grin | 3 | .3 rest
        biggrin: .2 e=happy m=grin ly=-.2 | 3 hy=0~.8@3 | .3 rest
        smirk: .2 e=half m=smirk ht=.05 | 3 | .3 rest
        taunt: .2 e=half m=tongue ht=-.08 b=.4 | 3 ht=-.08~.05@1.5 | .3 rest
        shuteyes: .2 e=closed m=smile | 3 | .3 rest
        sad: .3 e=sad m=frown hy=2 b=-.8 | 3 | .3 rest
        amazed: .15! e=wide m=ooh mk=bang | 3 | .3 rest
        alert: .15! e=wide m=flat b=.4 mk=bang | 3 lx=0~1@.4 | .3 rest
        worried: .2 e=open m=wavy b=-1 mk=sweat | 3 | .3 rest
        furrow: .2 e=open m=flat b=1 | 3 | .3 rest
        scoff: .2 e=closed m=smirk lx=1 ht=.06 | 3 | .3 rest
        wink: .2 wink=L m=smile ht=-.06 | 1.4 wink=L mk=spark | .3 rest
        leftwink: .2 wink=R m=smile ht=.06 | 1.4 wink=R mk=spark | .3 rest
        sneer: .2 e=half m=smirk b=.8 ly=-.3 | 3 | .3 rest
        puckerup: .3 e=closed m=kiss ly=-.2 blush=1.4 | 2.4 fx=hearts | .3 rest
        concentrate: .2 e=open m=flat b=.7 | 3 | .3 rest
        disturbed: .2 e=wide m=wavy b=-.6 ht=.1 mk=question | 3 | .3 rest
        simper: .2 e=closed m=smile blush=1.6 lx=.8 ht=.08 | 3 ht=.08~.04@.8 | .3 rest
        beam: .2 e=happy m=open blush=1.4 | 3 fx=sparkle | .3 rest
        content: .2 e=closed m=smile blush=1.3 ht=.06 | 3 | .3 rest
        fakesmile: .2 e=happy m=grin b=-.5 mk=sweat | 3 | .3 rest

        # ---------- Agua ----------
        waterfloat: .5 lean=-1.4 y=22 x=34 B=30,-50 e=closed m=smile | [ 3 y=23~2@.4 ]*
        waterflip: .2 dip=3 | .9= dip=0 flip=1 y=16 B=28,-60 fx=bubbles | .5 y=0 e=happy | .3 rest
        sleep: .6 lean=-1.4 y=20 x=34 e=closed m=none | [ 3 sq=0~.03@.3 mk=zzz ]*

        # ---------- Acciones del moogle ----------
        @play: .16 dip=3 B=20,-26 e=happy m=open | [ .26 hop=11 B=30,-60 lean=.06 wing=.6 | .1 sq=.06 B=22,-34 | .26 hop=11 B=30,-60 lean=-.06 sq=0 | .1 sq=.06 B=22,-34 wing=-.2 | .02 sq=0 ]*
        @throw: .2 dip=3 B=12,-40 ly=-.4 e=open | .16! dip=0 B=22,-66 hop=4 e=happy m=open | .5 B=22,-40 | .3 rest
        @catch: .3 B=20,-30 e=open m=smile dip=2 | .75 B=18,-58 ly=-.8 dip=0 | .25! B=12,-41 ly=0 dip=3 e=happy m=open | .3 dip=0 | .2 B=12,-40
        @tag: .1 R=20,-30 lean=-.04 | .14! R=40,-38 lean=.14 m=shout e=happy fx=clap | .35 | .3 rest
        @toy_ball: .12 B=13,-46 e=happy m=open ly=-1 hy=-1 | [ .14 B=14,-34 sq=.03 | .42! B=13,-40 sq=0 wing=.3 | .14 B=13,-47 hy=-2 | .14 B=14,-34 sq=.03 lean=.03 | .42! B=13,-40 sq=0 wing=0 | .14 B=13,-47 lean=-.03 ]*
        @toy_top: .2 dip=4 lx=1.4 ly=1 lean=.06 B=12,-30 e=happy m=open | [ .18 B=15,-34 hop=3 | .18 B=6,-33 | .18 B=15,-34 | .18 B=6,-33 ht=.08 | .18 B=15,-34 hop=3 | .18 B=6,-33 ht=-.04 ]*
        @toy_yarn: .25 sit=1 dip=4 ly=1.2 hy=2 B=16,-20 e=happy m=smile | [ .35 L=-16,-13 R=20,-26 lx=-1 lean=-.05 | .35 L=-20,-26 R=16,-13 lx=1 lean=.05 ]*
        @toy_bubbles: .2 R=22,-36 L=-18,-22 lx=1 m=smile | [ .3 hy=-1 sq=-.03 m=smile | .9 hy=1 hx=2 sq=.04 lean=.04 m=ooh e=closed | .4 e=happy m=smile hx=0 lean=0 sq=0 wing=.3 ]*
        @toy_plush: .2 B=10,-24 e=closed m=smile blush=1.5 hy=2 | [ .5 lean=.09 ht=.1 | .5 lean=-.09 ht=-.1 ]*
        @toy_drum: .2 B=18,-34 e=happy m=open | [ .13 L=-16,-31 R=18,-44 ht=.04 | .13 L=-18,-44 R=16,-31 ht=-.04 | .13 L=-16,-31 R=18,-44 ht=.04 hop=2 | .13 L=-18,-44 R=16,-31 ht=-.04 hop=2 ]*
        @toy_kite: .25 R=27,-66 L=-16,-34 lx=1 ly=-1.4 hy=-2 e=happy m=open | [ .4 R=29,-60 lean=-.05 x=2 l=-2,0 | .4 R=26,-68 lean=-.02 x=5 | .4 R=30,-62 lean=-.07 x=2 hop=5 | .4 R=26,-66 lean=-.03 x=-1 ]*
        @toy_duck: .2 B=15,-27 e=happy m=smile ly=.8 | [ .4 B=11,-28 sq=.03 m=open | .4 B=15,-28 sq=0 m=smile ht=.08 | .4 B=11,-28 sq=.03 m=open | .4 B=15,-28 sq=0 m=smile ht=-.08 ]*
        @toy_balloon: .2 R=25,-58 L=-24,-34 ly=-1 e=happy m=open | [ .75 hop=20 l=-3,3 r=3,1 wing=.8 lean=.06 | .12 sq=.06 wing=0 | .75 hop=20 l=-3,1 r=3,3 wing=.8 lean=-.06 | .12 sq=.06 wing=0 ]*
        @toy_wand: .2 R=24,-44 L=-20,-30 e=happy m=smile | [ .22! R=34,-56 lean=.05 lx=1 | .22! R=18,-48 lean=-.03 lx=0 | .22! R=33,-38 lean=.05 lx=1 | .3 R=20,-64 lean=-.05 hop=6 m=open | .34 R=34,-46 spin=1 | .1 m=smile ]*
        @toy_rocket: .2 R=26,-50 L=-18,-34 e=happy m=open lx=1 | [ .357 R=34,-66 lean=.07 ly=-1 | .357 R=26,-78 lean=0 ly=-1.4 hop=4 | .357 R=20,-62 lean=-.06 ly=-1 | .357 R=28,-44 lean=0 ly=.4 ]*
        @treasure: .2 B=12,-30 e=wide m=open | .3! B=15,-86 e=star hop=8 blush=1.3 | [ .6 ht=.07 lean=.04 e=happy hop=4 | .6 ht=-.07 lean=-.04 hop=4 ]*
        @clean: .2 B=12,-34 e=closed m=smile blush=1.3 | [ .16 L=-14,-60 R=8,-28 ht=.07 | .16 L=-10,-66 R=14,-24 | .16 L=-18,-54 R=8,-30 ht=-.07 | .16 L=-8,-28 R=14,-60 | .16 L=-14,-24 R=10,-66 ht=.05 | .16 L=-8,-30 R=18,-54 ]*
        @pet: .2 e=happy blush=1.6 sq=.04 hy=2 B=8,-32 | [ .3 ht=.12 lean=.04 | .3 ht=-.12 lean=-.04 ]*
        @comfort: .4 e=sad m=wavy b=-1 hy=4 B=8,-48 fx=tears | 1.2 hy=4~1@2.4 | .4 L=-8,-52 e=closed fx=- | .4 B=10,-32 e=happy m=smile blush=1.4 hy=0 b=0 | [ .5 ht=.08 | .5 ht=-.08 ]*
        @refuse: .2! B=16,-40 e=closed m=flat lx=-1.3 | [ .16 lx=1.3 L=6,-36 R=-6,-38 | .16 lx=-1.3 L=-20,-38 R=20,-38 ]3 | .3 rest
        @cranky: .2! L=11,-29 R=-11,-26 e=closed m=frown b=1 lx=1 mk=anger | 1 r=0~0,2@4 | .3 rest
        @hatch: .3 dip=6 sq=.12 e=closed B=8,-24 | .5! dip=0 sq=-.05 e=wide m=open hop=12 B=30,-58 fx=burst | [ .2 hop=6 e=happy | .2 hop=6 ]*
        @evolve: .5 dip=4 e=closed B=8,-34 m=flat | 1.1 y=16 B=20,-46 fx=charge sq=0~.04@6 spin=1 | .3! y=20 B=33,-66 e=star m=shout fx=burst wing=.8 | .7 y=20~1@1 e=happy | .4 y=0 | [ 1 B=30,-62~1,3@2 ]*
        @cured: .4 e=dizzy m=frown ht=0~.08@2 | .5 | .3! e=happy m=open B=30,-60 hop=8 fx=sparkle | [ .3 lean=.06 | .3 lean=-.06 ]*
        @tummy: .25 L=-6,-20 R=6,-20 e=tight m=wavy b=-1 dip=2 hy=3 | [ .4 lean=.07 mk=sweat | .4 lean=-.07 | .2 x=0~1@10 | .2 x=0 ]*
        @yawn: .5 L=-1,-42 e=tight m=shout ly=-.6 | .6 sq=-.05 R=27,-62 | .5 e=half m=flat off sq=0 ly=0 | .3 rest
        @hop: .12 dip=4 sq=.07 e=happy | .42 dip=0 sq=0 hop=14 B=27,-44 m=open wing=.6 | .14 sq=.06 off | .15 rest
        @look: .4 lx=-1.5 ht=-.06 | .5 | .45 lx=1.5 ht=.06 L=-12,-64 | .55 | .35 rest
        @flutter: .3 y=10 B=27,-36 e=happy wing=0~.75@5 | [ .5 y=15 lean=.06 l=1,2 r=1,2 | .5 y=9 lean=-.06 ]2 | .3 y=0 l=0,0 r=0,0 | .2 rest
        @celebrate: .15 dip=4 B=20,-26 e=happy m=shout | [ .3 hop=16 B=32,-74 dip=0 wing=.7 fx=confetti | .1 sq=.07 B=24,-40 | .3 hop=16 B=32,-74 sq=0 spin=1 | .1 sq=.07 B=24,-40 wing=-.2 | .02 sq=0 ]*
        @belly: .3 L=-6,-20 R=17,-22 e=closed blush=1.2 | [ .3 L=3,-17 | .3 L=-6,-22 ]3 | .3 m=tongue e=happy | .4 | .3 rest
        @scratch: .3 L=-20,-74 ht=-.12 e=closed | 1 L=-20,-74~2,3@6 | .3 rest
        @groom: .3 L=-16,-54 e=closed ht=.05 | [ .22 L=-19,-46 | .22 L=-15,-58 ]3 | .3 rest
        @sing: .3 e=closed m=open B=20,-34 | [ .5 ht=.1 lean=.05 m=shout fx=notes R=30,-46 | .5 ht=-.1 lean=-.05 m=open L=-30,-46 R=20,-34 | .1 L=-20,-34 ]2 | .3 rest
        @fidget: .4 B=4,-26 lx=-.6 hy=2 m=wavy blush=1.3 | [ .3 L=-6,-28 R=3,-24 | .3 L=-3,-24 R=6,-28 ]3 | .3 e=happy m=smile lx=0 | .3 rest
        @kick: .3 B=20,-26 lx=-.8 | [ .3 l=-10,-5 lean=.05 | .3 l=2,-1 ]2 | .3 rest
        """;
}
