using System;
using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// Endless districts. When every guardian of a realm is beaten, L starts the next loop: the same ring of districts with new
// looks, and health, coins and rewards that carry on from where the last district left off. State.lp counts the loops per realm.
public static partial class Rules
{
    // growth per district past the last hand-made one; the herb realm has 10 districts instead of 15, so its steps are bigger
    public static double HpGrow(string rl) { return rl == "herb" ? 1.298 : 1.19; }
    public static double CoinGrow(string rl) { return rl == "herb" ? 1.266 : 1.17; }

    public class Look { public string n, twist; public int leaf, rock, fog; }
    public static readonly Look[] LOOKS = {
        new Look{n="Ashen",leaf=0x8c8a92,rock=0x5a5658,fog=0x8a8480}, new Look{n="Frozen",leaf=0xa8e0ff,rock=0x9cc8e0,fog=0xb8d8ea},
        new Look{n="Crimson",leaf=0xff4a3a,rock=0x9a3030,fog=0xa85a4a}, new Look{n="Spectral",leaf=0xb08aff,rock=0x6a58a0,fog=0x8a7ab8},
        new Look{n="Gilded",leaf=0xffc83a,rock=0xc89a3a,fog=0xc8a860}, new Look{n="Void",leaf=0x40e0c0,rock=0x2a2440,fog=0x3a3458}};
    public static readonly string[] TWISTS = {
        "Guardians have two abilities", "Trees, rocks, herbs and dig spots heal when left alone", "Guardians hit 25% harder", "Goals are 50% longer, rewards are doubled" };

    public static readonly Dictionary<string, int> testLp = new Dictionary<string, int>(); // extra loops while the test switch is on, never saved
    public static int Loop(string rl) { if (S == null) return 0; return State.Get(S.lp, rl) + (Settings.free ? State.Get(testLp, rl) : 0); }
    public static int MaxLoop() { int m = 0; foreach (var r in REALMS) m = Mathf.Max(m, Loop(r)); return m; }
    public static Look LookOf(string rl) { int l = Loop(rl); return l > 0 ? LOOKS[(l - 1) % LOOKS.Length] : null; }
    public static string LoopName(string rl) { int l = Loop(rl), again = (l - 1) / LOOKS.Length; return l < 1 ? "" : LOOKS[(l - 1) % LOOKS.Length].n + (again > 0 ? " " + (again + 1) : ""); }
    // the twists add up: loop 2 has one, loop 3 has two. Once all are in, guardians get 25% more health per loop instead
    public static bool Twist(string rl, int i) { return Loop(rl) > i; }
    public static string TwistText(int loop) { return loop <= TWISTS.Length ? TWISTS[loop - 1] : "Guardians have 25% more health"; }
    public static double BossMul(string rl) { return Math.Pow(1.25, Mathf.Max(0, Loop(rl) - TWISTS.Length)); }

    public static int Depth(string rl) { return State.Get(S.lp, rl) * Count(rl) + S.lv[rl]; } // districts cleared this run
    public static int DepthAll() { int n = 0; foreach (var r in REALMS) n += Depth(r); return n; }
    public static int Best(string rl) { return Mathf.Max(State.Get(S.rec, rl), Depth(rl)); }
    // +2% prestige points per endless district cleared this run, +3% more for each one past the old record
    public static float EndlessBonus()
    {
        float b = 0; foreach (var r in REALMS) { int d = Depth(r), n = Count(r); b += .02f * Mathf.Max(0, d - n) + .03f * Mathf.Max(0, d - Mathf.Max(n, State.Get(S.rec, r))); }
        return b;
    }

    // upgrades get this many extra levels per loop; the ones left out would break the game or do nothing more
    static readonly Dictionary<string, int> EXTRA = new Dictionary<string, int> { { "swing", 2 }, { "luck", 1 }, { "bonus", 3 }, { "thrdmg", 5 }, { "thrcd", 3 }, { "boots", 1 }, { "reach", 1 }, { "luckorb", 2 }, { "long", 3 }, { "compost", 3 }, { "satchel", 4 }, { "tide", 3 }, { "fortune", 2 }, { "seeds", 3 }, { "geo", 3 }, { "train", 4 }, { "crewpay", 5 }, { "carry", 2 }, { "crewstr", 5 } };
    public static int Limit(ShopItem s)
    {
        if (s.g == "Endless") return 25 * MaxLoop();
        if (s.k == "luck") return s.max + Mathf.Min(4, MaxLoop()); // 100% is the most a chance can use
        return s.max > 0 ? s.max + (EXTRA.TryGetValue(s.k, out var e) ? e * Mathf.Min(10, MaxLoop()) : 0) : 1000000000;
    }
    public static double EdgeMul() { return Math.Pow(1.25, S.up["e_edge"]); }
    public static double TradeMul() { return Math.Pow(1.1, S.up["e_trade"]); }
    public static double CrewMul() { return Math.Pow(1.15, S.up["e_crew"]); }
    // how much a district is worth to a worker who earns in the background
    public static double CrewVal(string rl, int ri) { int l = Loop(rl), n = Count(rl); return l == 0 ? 1 + ri * .5 : (1 + (n - 1) * .5) * Math.Pow(CoinGrow(rl), l * n + ri - n + 1); }

    // health and damage numbers: decimals while they are small, shortened when they get huge
    public static string NF(float v) { return Mathf.Abs(v) < 100000 ? (Mathf.Round(v * 10) / 10).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : N((long)Math.Min(9e18, v)); }
    public static long Sat(double v) { return v >= 9e18 ? 9000000000000000000L : (long)v; }
}

public partial class World
{
    readonly Dictionary<string, Material> loopMats = new Dictionary<string, Material>();
    // the same material in the colours of the realm's current loop (itself in the first round)
    Material LoopMat(string key, Material m, int col, string rl)
    {
        int l = Rules.Loop(rl); if (l == 0) return m; key += "|" + (l - 1) % Rules.LOOKS.Length;
        if (loopMats.TryGetValue(key, out var o)) return o;
        o = new Material(m); o.SetColor("_Color", Color.Lerp(m.GetColor("_Color"), Painter.Hex(col), .72f)); loopMats[key] = o; return o;
    }
    Material HerbLoopMat(int k, int part) { var L = Rules.LookOf("herb"); return L == null ? herbMats[k][part] : LoopMat("h" + k + "_" + part, herbMats[k][part], L.leaf, "herb"); }
    // the rock colour of district d in the current loop
    public void LoopRock(int d)
    {
        if (rockBase == null) rockBase = (Material[])distRock.Clone();
        var L = Rules.LookOf("mine"); distRock[d] = L == null ? rockBase[d] : LoopMat("r" + d, rockBase[d], L.rock, "mine");
    }
    Material[] rockBase;
    public void SkinRock(Node t)
    {
        t.mat = distRock[t.d]; t.bodyR = null; t.skin.sharedMaterial = RockSkin(t.d, t.variant);
        foreach (var r in t.rubble.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = distRock[t.d];
        t.max = t.hp = Mathf.Round(ROCKS[t.k].hp * DIST[t.d].hp * hs() * 1.5f);
    }
    Color LoopFog(Color f, string rl) { var L = Rules.LookOf(rl); return L == null ? f : Color.Lerp(f, C(L.fog), .6f); }
}

public partial class Game
{
    // ---------- the key: only when every guardian of this realm is beaten, or any time with the test switch on (a preview, not saved)
    public static bool LoopReady { get { return realm != "base" && realm != "hunt" && cine == null && bs == null && ez == null && fishing == null && (Settings.free || S.level >= Cnt()); } }

    // the reset sweeps round the ring like a clock hand: a district is changed first, then its wall closes
    public static int loopLook = -1, loopShut = -1; // districts changed and shut so far, -1 = no reset running
    const float LT0 = 1.5f, LSTEP = .34f, LEND = 3.2f; Vector3 loopP0; Quaternion loopQ0; string loopRl;
    public static float loopTitle; // seconds the title has been up
    static bool Sweeping { get { return loopShut >= 0; } }

    public void StartLoop()
    {
        if (!LoopReady) return;
        BossClear(); foreach (var t in goldList.ToArray()) GoldEnd(t, false); CrewReset(); hook = null;
        loopRl = realm; loopP0 = camP; loopQ0 = camQ; loopLook = loopShut = 0; loopTitle = 0;
        if (Settings.free) Rules.testLp[realm] = State.Get(Rules.testLp, realm) + 1;
        else { S.lp[realm] = State.Get(S.lp, realm) + 1; S.level = 0; S.prog = 0; S.Save(); } // saved first: quitting during the show loses nothing
        me.x = 0; me.z = 5.5f; me.y = me.vy = me.vx = me.vz = 0; me.yaw = me.pitch = 0; me.swing = 0; me.insp = 0;
        cine = new Cine { loop = true, dur = LT0 + Cnt() * LSTEP + LEND, camPos = camP, camRot = camQ };
        Sfx("creak"); Sfx("howl"); HUD.Flash(.5f); wld.PaintGates();
    }
    void LoopTick(float dt)
    {
        if (!Sweeping)
        {
            // loop 3 and up: what you leave alone heals
            if (realm != "base" && realm != "hunt" && Rules.Twist(realm, 1))
                foreach (var t in wld.NodesOf(realm)) if (t.state == "up" && t.hp < t.max && (t.healT -= dt) <= 0) t.hp = Mathf.Min(t.max, t.hp + t.max * .03f * dt);
            return;
        }
        if (cine == null || !cine.loop || realm != loopRl) { LoopEnd(); return; } // cut short: finish everything at once
        var c = cine; c.t += dt; int n = Cnt(); float w = (c.t - LT0) / LSTEP;
        me.inv = 1; me.vx = me.vz = 0; me.yaw = me.pitch = 0;
        while (loopLook < n && w >= loopLook) { LoopDistrict(loopLook, true); loopLook++; wld.PaintGates(); }
        int shut = Mathf.Clamp(Mathf.FloorToInt(w - 2.2f), 0, n);
        if (shut > loopShut) { loopShut = shut; wld.PaintGates(); Sfx("crash", .35f); me.shake = Mathf.Max(me.shake, .25f); }
        wld.FogTick();
        if (!Settings.free) for (int i = 1; i < n; i++) { float a = Mathf.Clamp01((w - 2.2f - i - 1) * LSTEP / .5f); if (i < loopShut) wld.fogW[Off() + i].Sc3(1, Mathf.Max(.02f, 1 - (1 - a) * (1 - a)), 1); }
        // up above the depot, looking out along the hand, then back down to your eyes
        float hand = Mathf.Clamp(w, 0, n), ang = (180 + Data.Sec(realm) * hand) * World.DEG;
        var back = World.Polar(ang + Mathf.PI, 13); var to = World.Polar(ang, 44);
        CamLook(V(back.x, 25, back.y), V(to.x, 1, to.y)); var p = c.camPos; var q = c.camRot;
        float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(c.t / LT0)), down = Mathf.SmoothStep(0, 1, Mathf.Clamp01((c.t - (c.dur - 1.2f)) / 1.2f));
        p = Vector3.Lerp(loopP0, p, up); q = Quaternion.Slerp(loopQ0, q, up);
        p = Vector3.Lerp(p, V(me.x, 1.7f * HeroH(), me.z), down); q = Quaternion.Slerp(q, EulerYXZ(0, me.yaw, 0), down);
        float sh = me.shake * .25f; c.camPos = p + V(Mathf.Sin(clock * 71) * sh, Mathf.Sin(clock * 89) * sh, 0); c.camRot = q;
        if (w >= n)
        {
            if (loopTitle == 0) { Sfx("victory"); Sfx("power"); HUD.Flash(.8f); fx.Wave(0, 0, Rules.LookOf(realm).leaf, 40); }
            loopTitle += dt;
        }
        if (c.t >= c.dur) LoopEnd();
    }
    void LoopEnd()
    {
        string rl = loopRl; int off = Data.First(rl), n = Data.Count(rl);
        for (; loopLook < n; loopLook++) LoopDistrict(loopLook, false);
        for (int i = 0; i < n; i++) wld.fogW[off + i].Sc3(1, 1, 1);
        loopLook = loopShut = -1; if (cine != null && cine.loop) EndCine();
        if (rl == "isle") SyncBig(); lockKey = ""; wld.cullKey = null; ApplyLocks(); wld.FogTick(); wld.PaintGates(); me.inv = 1.5f;
        int l = Rules.Loop(rl); HUD.Toast("Loop " + (l + 1) + ": " + Rules.TwistText(l) + ". Health and coins keep growing", 8); S.Save();
    }
    // give one district (0 = the first of the realm) the health and colours of the current loop
    void LoopDistrict(int i, bool show)
    {
        int d = Data.First(loopRl) + i; var L = Rules.LookOf(loopRl); int col = L == null ? 0xffe0a0 : L.leaf;
        ReNode(d); if (!show) return;
        var c = World.Polar(World.GateAngle(i), 44); int k = 0;
        fx.Wave(c.x, c.y, col, 17); fx.Flare(c.x, 3, c.y, col, 16, .5f); Sfx(loopRl == "isle" ? "dig" : loopRl == "mine" ? "shatter" : loopRl == "herb" ? "snip" : "crash", .4f); Sfx("bonus", i % 9); me.shake = Mathf.Max(me.shake, .15f);
        foreach (var t in wld.NodesOf(loopRl))
        {
            if (t.d != d || k++ % 3 != 0) continue;
            fx.Dust(t.x, .4f, t.z, 5, col, 2.2f, .8f); fx.Burst(t.x, 1.5f, t.z, fx.sparkMat, 8, 5); if (!t.rock && !t.dig) fx.Leaves(t.x, 3, t.z, 10, 1.5f, t.herb ? 0 : t.k);
        }
    }
    void ReNode(int d)
    {
        var D = DIST[d]; if (D.rock) wld.LoopRock(d); if (D.dig) wld.LoopSand(d);
        foreach (var t in wld.NodesOf(D.rl))
        {
            if (t.d != d) continue;
            t.lucky = false; t.carried = false;
            if (D.rock) { foreach (var r in t.g.GetComponentsInChildren<Renderer>(true)) if (origMats.TryGetValue(r, out var om)) { r.sharedMaterials = om; origMats.Remove(r); } wld.SkinRock(t); Revive(t); }
            else
            {
                foreach (var r in t.g.GetComponentsInChildren<Renderer>(true)) if (origMats.TryGetValue(r, out var om)) { r.sharedMaterials = om; origMats.Remove(r); }
                if (D.dig) { wld.GrowDig(t); continue; }
                t.top.At(0, 0, 0); if (D.herb) wld.GrowHerb(t); else wld.Grow(t);
            }
        }
    }
    // rebirth, hard reset or the test switch going off: every realm back to the loop its save says
    public void ReLoop()
    {
        if (Sweeping) LoopEnd();
        for (int d = 0; d < DIST.Length; d++) ReNode(d);
        lockKey = ""; wld.cullKey = null; ApplyLocks(); wld.PaintGates();
    }
}
