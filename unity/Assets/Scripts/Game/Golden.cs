using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// Golden trees and veins that appear for a short time, coin pop-ups on every felled tree or broken rock,
// and the finds that fill the collection book.
public partial class Game
{
    float goldT = 50; readonly List<Node> goldList = new List<Node>(); static Material beamMat; static Geo beamGeo;

    // every 200 to 350 seconds one tree, vein or herb nearby turns gold with a light beam for 18 seconds and has triple health: hit it for a big payout
    void GoldTick(float dt)
    {
        for (int i = goldList.Count - 1; i >= 0; i--)
        {
            var t = goldList[i];
            if (t.state != "up" || realm != GoldRealm(t)) { GoldEnd(t, false); continue; }
            t.gold -= dt; if (t.beam != null && beamMat != null) beamMat.SetColor("_Color", new Color(1, .82f, .25f, .22f + Mathf.Sin(clock * 6) * .1f));
            if (t.gold <= 0) GoldEnd(t, false);
        }
        if (menu || bs != null || cine != null || (realm != "wood" && realm != "mine" && realm != "herb" && realm != "isle")) return;
        goldT -= dt; if (goldT > 0) return; goldT = rnd(200, 350);
        var pool = new List<Node>();
        foreach (var t in wld.NodesOf(realm)) if (t.state == "up" && !t.big && !t.lucky && !t.boss && t.g.gameObject.activeSelf && Open(t.d) && !Blocked(t) && Dist(t) > 6 && Dist(t) < 38) pool.Add(t);
        if (pool.Count > 0) GoldStart(pool[Random.Range(0, pool.Count)]);
    }
    static string GoldRealm(Node t) { return t.rl; }
    void GoldStart(Node t)
    {
        t.lucky = true; t.gold = 18; t.max *= 3; t.hp *= 3; // golden ones are three times as tough
        if (t.dig) wld.ShowDig(t); else if (t.herb) { } else if (t.rock) SetLuckyRock(t); else t.leavesR.sharedMaterial = GoldLeaf();
        if (beamMat == null) { beamMat = M.Basic(new Color(1, .82f, .25f, .3f), true, true, true, null, false, false); beamGeo = Geo.Cylinder(.55f, .55f, 46, 14); }
        t.beam = Sc.Mesh(beamGeo, beamMat, null, false); t.beam.At(t.x, 23, t.z);
        goldList.Add(t); HUD.Toast("A golden " + (t.dig ? "treasure" : t.rock ? "vein" : t.herb ? "herb" : "tree") + " appeared nearby! Hit it fast (18s)", 5); Sfx("power");
    }
    void GoldEnd(Node t, bool hit)
    {
        if (t.gold > 0) { t.max = Mathf.Round(t.max / 3); t.hp = t.hp / 3; }
        t.gold = 0; if (t.beam != null) { Del(t.beam); t.beam = null; } goldList.Remove(t);
        if (hit) return;
        t.lucky = false;
        if (t.herb || t.dig) { } else if (t.rock) SetLuckyRock(t); else if (t.state == "up") t.leavesR.sharedMaterial = wld.LeafFor(DIST[t.d]);
        HUD.Toast("The golden " + (t.dig ? "treasure" : t.rock ? "vein" : t.herb ? "herb" : "tree") + " faded away.", 3);
    }

    // the coins a felled tree or broken rock is worth, popping up where you look
    void CoinPop(Node t)
    {
        var inv = new Dictionary<string, int> { { t.Kd.item, DropCount(t) } }; long v = Rules.Pay(inv);
        if (v > 0) HUD.Floater("+" + Rules.N(v), Painter.Hex("#ffe38a"), HUD.vw / 2 + rnd(-90, 90), HUD.vh * .56f, 18 + Mathf.Min(14, Mathf.Log10(v + 1) * 5), -90, 1000, rnd(-30, 30));
    }

    void BookFind(Node t)
    {
        string k = (t.dig ? "i" : t.herb ? "h" : t.rock ? "r" : "t") + t.k; int n = State.Get(S.dx, k);
        if (n == 0) { HUD.Toast("New in your book: " + t.Kd.n, 4); Sfx("bonus", 3); }
        S.dx[k] = n + 1; Book.Check();
        int lv = Rules.MastLv(n + 1);
        if (lv > Rules.MastLv(n))
        {
            HUD.Toast(t.Kd.n + " mastery " + lv + (lv >= Rules.MASTMAX ? " (max)" : "") + "! Now " + Rules.MastText(lv), 4); Sfx("achieve");
            HUD.Floater(t.Kd.n + " mastery " + lv, Painter.Hex("#8ee86a"), HUD.vw / 2, HUD.vh * .46f, 26, -50, 1800);
        }
    }
}

// The collection book: every tree, rock, herb, gear piece, pet and fish you find gets logged.
// A finished section gives +3% damage for good.
public static class Book
{
    static State S { get { return Game.S; } }
    public class Entry { public string n, icon; public bool ok, mast; public int c; }
    public class Section { public string id, title; public List<Entry> items = new List<Entry>(); public bool Done { get { foreach (var e in items) if (!e.ok) return false; return items.Count > 0; } } }

    public static List<Section> All()
    {
        var l = new List<Section>();
        var tr = new Section { id = "t", title = "Trees" }; for (int i = 0; i < KINDS.Length; i++) tr.items.Add(new Entry { n = KINDS[i].n, icon = "tree", mast = true, c = State.Get(S.dx, "t" + i), ok = State.Get(S.dx, "t" + i) > 0 }); l.Add(tr);
        var rk = new Section { id = "r", title = "Rocks and ores" }; for (int i = 0; i < ROCKS.Length; i++) rk.items.Add(new Entry { n = ROCKS[i].n, icon = "stone", mast = true, c = State.Get(S.dx, "r" + i), ok = State.Get(S.dx, "r" + i) > 0 }); l.Add(rk);
        if (S.herbOpen != 0) { var hb = new Section { id = "h", title = "Herbs" }; for (int i = 0; i < HERBS.Length; i++) hb.items.Add(new Entry { n = HERBS[i].n, icon = "herb", mast = true, c = State.Get(S.dx, "h" + i), ok = State.Get(S.dx, "h" + i) > 0 }); l.Add(hb); }
        var lt = new Section { id = "i", title = "Treasures" }; for (int i = 0; i < LOOT.Length; i++) lt.items.Add(new Entry { n = LOOT[i].n, icon = "idol", mast = true, c = State.Get(S.dx, "i" + i), ok = State.Get(S.dx, "i" + i) > 0 }); l.Add(lt);
        var cs = new Section { id = "c", title = "Chests" }; for (int i = 0; i < Game.CHESTS.Length; i++) cs.items.Add(new Entry { n = Game.CHESTS[i].n, icon = "chest", c = State.Get(S.dx, "c" + i), ok = State.Get(S.dx, "c" + i) > 0 }); l.Add(cs);
        var gr = new Section { id = "g", title = "Gear" }; foreach (var kv in GEAR) foreach (var p in kv.Value.p) gr.items.Add(new Entry { n = p.n, icon = p.i, ok = State.Get(S.gear, kv.Key + "_" + p.sl) != 0 }); l.Add(gr);
        var pt = new Section { id = "p", title = "Pets" }; foreach (var kv in PETS) pt.items.Add(new Entry { n = kv.Value.n, icon = kv.Value.i, ok = State.Get(S.pets, kv.Key) != 0 }); l.Add(pt);
        var fs = new Section { id = "f", title = "Fish" }; for (int i = 0; i < Fish.ALL.Length; i++) fs.items.Add(new Entry { n = Fish.ALL[i].n, icon = "fish", c = State.Get(S.fishDex, i.ToString()), ok = State.Get(S.fishDex, i.ToString()) > 0 }); l.Add(fs);
        return l;
    }
    public static int DoneCount() { int n = 0; foreach (var kv in S.dx) if (kv.Key.StartsWith("d_") && kv.Value != 0) n++; return n; }
    public static float Bonus() { return DoneCount() * .03f; }
    public static void Check()
    {
        foreach (var s in All())
        {
            if (State.Get(S.dx, "d_" + s.id) != 0 || !s.Done) continue;
            S.dx["d_" + s.id] = 1; HUD.Toast("Collection complete: " + s.title + "! +3% damage for good", 6); Game.I.Sfx("power");
        }
    }
}
