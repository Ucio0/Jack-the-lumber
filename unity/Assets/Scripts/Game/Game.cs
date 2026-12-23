using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// The player and the main loop: a port of update() and frame() from index.html.
// All positions are in the web game's coordinates (see Sc.Root).
public partial class Game : MonoBehaviour
{
    public static State S = new State();
    public static string realm = "base";
    public static float clock;
    public static Game I;
    public static int Off() { return Data.First(realm); }
    public static int Cnt() { return Data.Count(realm); } // districts in this realm
    public static bool Open(int i) { if (loopShut >= 0) return i >= Off() && i < Off() + Cnt() && (Settings.free || i == Off() || i - Off() >= loopShut); return i >= Off() && i < Off() + Cnt() && (Settings.free || i - Off() <= Mathf.Min(S.level, Cnt() - 1)); } // the test switch opens every district

    public class Me { public float x, z = 7, y, vx, vz, vy, yaw, pitch, bob, swing, shake, kick, stop, equip = 1, fovK, pose, stun, insp, swayX, swayY, ly, lp, hp = 100, hpMax = 100, inv, hurtT = 9, rootT, poisT; public bool ko; }
    public static Me me = new Me();
    World wld; public Camera cam; Village vil; FX fx; Hands hands; RenderTexture rt; Village.Station nearSt;
    public static int tool; public static Node aimT; float travelCD, denyT, stepAt, cartT, orbT = 5, streakT, comboT, saveT, achT; int streak, combo; bool sellReady; public static bool menu;
    public class Log { public Transform m; public float vy, mult; public string item; }
    public static readonly List<Log> logs = new List<Log>();
    public class Orb { public Transform g, item, ring; public Label tag; public float x, z, life; public string type; }
    public static readonly List<Orb> orbs = new List<Orb>();
    public void Sfx(string name, float v = 1) { Snd.Play(name, v); }
    static readonly Dictionary<string, string> REALM_NAMES = new Dictionary<string, string> { { "base", "Your base" }, { "wood", "The Forest" }, { "mine", "The Mine" }, { "herb", "The Herb Wilds" }, { "hunt", "The Great Hunt" }, { "isle", "The Lost Isles" } };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        // Resources.FindObjectsOfTypeAll has no sort-mode argument, so it builds without warnings on every Unity 6 release
        foreach (var c in Resources.FindObjectsOfTypeAll<Camera>()) if (c.gameObject.scene.IsValid()) c.gameObject.SetActive(false);
        foreach (var l in Resources.FindObjectsOfTypeAll<Light>()) if (l.gameObject.scene.IsValid()) l.gameObject.SetActive(false);
        new GameObject("Timber trail").AddComponent<Game>();
    }

    void Start()
    {
        I = this; S = State.Load(); realm = "base"; Settings.Load();
        wld = new World(); vil = new Village(wld); fx = new FX(wld);
        var cg = new GameObject("Main Camera"); cg.tag = "MainCamera";
        cam = cg.AddComponent<Camera>(); cam.fieldOfView = 72; cam.nearClipPlane = .1f; cam.farClipPlane = 400; cam.allowHDR = true; cam.allowMSAA = true;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = C(0xac9c88); cam.cullingMask = ~(1 << Hands.LAYER | 1 << Hero.LAYER);
        cg.AddComponent<AudioListener>(); cg.AddComponent<Synth>(); cg.AddComponent<AmbientOcclusion>();
        MusicSetup();
        wld.sun.cullingMask = ~(1 << Hands.LAYER | 1 << Hero.LAYER);
        hands = new Hands(wld, cam);
        // world and hands render into one HDR target; a last camera runs the post chain to the screen
        var pg = new GameObject("Present"); var pc = pg.AddComponent<Camera>(); pc.cullingMask = 0; pc.clearFlags = CameraClearFlags.Nothing; pc.depth = hands.cam.depth + 1; pc.allowHDR = false; pc.allowMSAA = false;
        pg.AddComponent<PostFX>();
        vil.Rebuild();
        new GameObject("HUD").AddComponent<HUD>();
        CosApply();
        foreach (var l in wld.all) foreach (var t in l) if (DIST[t.d].ri == Data.Count(DIST[t.d].rl) - 1) t.corrupt = true; // the last district of every realm
        SyncBig(); CheckHerb(); BuildHerbGate();
        wld.seaIdx = SeasonNow(); wld.ApplySeason(true);
        Travel(S.rl, true); ApplyHero();
        third = false; // the game always starts in first person
        away = S.t > 0 ? Rules.Away((System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - S.t) / 1000f) : (0, 0);
        Overlay.OpenStart(); // the start menu comes first; Start calls BeginPlay
    }
    (long c, float sec) away;
    // the Start button: on to the character creator, the class picker or straight into the game
    public void BeginPlay()
    {
        if (S.ch == null) Overlay.OpenCreator(true); else if (string.IsNullOrEmpty(S.cls)) Overlay.OpenClass(false);
        HUD.Toast(away.c > 0 ? "Welcome back! Your workers earned " + Rules.N(away.c) + " coins in " + Mathf.RoundToInt(away.sec / 60) + " min" : "Sell at the depot in the middle of the realm. Your base turns sales into a village", away.c > 0 ? 8 : 6);
        away = (0, 0);
    }
    void OnApplicationQuit() { S.Save(); }
    void OnApplicationPause(bool p) { if (p) S.Save(); }

    int SeasonNow() { if (Settings.season != "auto" && int.TryParse(Settings.season, out var fixedSea)) return Mathf.Clamp(fixedSea, 0, 3); return (int)(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 200 % 4); }

    // ---------- realms
    public void Travel(string r, bool quiet = false)
    {
        var prev = realm; if (r == prev && !quiet) return; BossClear(); if (prev == "hunt" && r != "hunt") HuntClear(); StopFishing(); hook = null;
        realm = r; S.rl = r; wld.cullKey = null; RhyReset();
        foreach (var t in wld.trees) t.g.Vis(r == "wood");
        foreach (var t in wld.rocks) t.g.Vis(r == "mine");
        foreach (var t in wld.herbs) t.g.Vis(r == "herb");
        foreach (var t in wld.digs) t.g.Vis(r == "isle"); wld.dIsle.Vis(r == "isle"); detSig = 0;
        wld.baseObjs.Vis(r == "base"); wld.dWood.Vis(r == "wood"); wld.dMine.Vis(r == "mine"); wld.dHerb.Vis(r == "herb");
        foreach (var q in wld.portals) q.g.Vis(q.to == "base" ? r != "base" : r == "base");
        foreach (var g in wld.gates) g.gg.Vis(r != "base" && g.D.rl == r);
        wld.gravels.Vis(r == "mine"); wld.decor.Vis(r != "mine" && r != "isle"); wld.grass.visible = r != "mine" && r != "isle";
        wld.floorMat.SetColor("_Color", C(ENV[r].floor));
        foreach (var l in logs) Destroy(l.m.gameObject); logs.Clear();
        foreach (var o in orbs) KillOrb(o); orbs.Clear();
        if (r != "base") vil.EndFlights();
        foreach (var o in thrown) Del(o.g); thrown.Clear();
        CrewReset();
        me.vx = me.vz = 0; me.pitch = 0;
        if (r == "base")
        {
            if (quiet || prev == "base") { me.x = 0; me.z = 8; me.yaw = 0; }
            else { var q = prev == "mine" ? new Vector2(17, -10) : prev == "herb" ? World.HERB_GATE : prev == "hunt" ? World.HUNT_GATE : prev == "isle" ? World.ISLE_GATE : new Vector2(-17, -10); me.x = q.x * .8f; me.z = q.y * .8f; FaceTo(0, 0); }
        }
        else { me.x = 0; me.z = 5.5f; me.yaw = 0; tool = r == "isle" ? SHOVEL : r == "mine" ? 1 : r == "herb" ? SICKLE : 0; if (r == "hunt") { me.x = 0; me.z = 0; } me.equip = 0; me.swing = 0; }
        travelCD = 1.4f;
        if (!quiet) { HUD.Flash(.8f); if (r == "isle" && S.dug == 0) HUD.Toast("Welcome to the Lost Isles! Walk through the gate: your detector beeps faster near buried treasure, and the shovel digs once you stand over it", 10); else HUD.Toast(REALM_NAMES[r], 2.5f); if (r == "base") vil.FlyIn(new Vector2(me.x, me.z)); }
        lockKey = ""; HerbGateSync(); ApplyLocks(); wld.PaintGates(); S.Save();
    }
    void FaceTo(float tx, float tz) { me.yaw = Mathf.Atan2(-(tx - me.x), -(tz - me.z)); }

    // the inner fence can only be crossed at its gate
    bool Allowed(float x, float z)
    {
        float r = hypot(x, z); if (realm == "base") return r < World.BASE_R; if (realm == "hunt") return r < 62 && !HuntWater(x, z) && HuntOpenAt(x, z); if (r <= 26.6f) return true;
        int i = World.SectorOf(x, z); if (r > ROUT || !Open(i + Off())) return false; float SEC = Data.Sec(realm);
        // keep a body-width away from a locked district so the fog wall can never be touched
        float da = .7f / r, a0 = Mathf.Atan2(x, z); foreach (var sg in new[] { -da, da }) { if (!Open(World.SectorOf(r * Mathf.Sin(a0 + sg), r * Mathf.Cos(a0 + sg)) + Off())) return false; }
        return r > 27.4f || Mathf.Abs((((Mathf.Atan2(x, z) / World.DEG - 180 - SEC * i + 900) % 360 + 360) % 360) - 180) < GWD;
    }

    // ---------- economy
    // as in v0.1: the inventory always lists ore keys, so the ore bonuses apply to every sale
    long Pay() { return Rules.Pay(S.inv, S.extra); }
    static long Add(long a, long b) { const long top = 9000000000000000000L; return a > top - b ? top : a + b; }
    public static void Earn(long c) { S.coins = Add(S.coins, c); S.run = Add(S.run, c); S.life = Add(S.life, c); }
    bool SellAll()
    {
        if (!sellReady || S.Bag() == 0) return false;
        long c = Pay(); int n = S.Bag();
        foreach (var kv in S.inv) S.mat[kv.Key] = (S.mat.TryGetValue(kv.Key, out var had) ? had : 0) + kv.Value;
        S.extra = 0; Earn(c);
        HUD.Toast("Sold " + n + (n == 1 ? " item" : " items")); Sfx("sell", n); HUD.Coins(c); HUD.Flash(.6f); HUD.Floater("+" + Rules.N(c) + " coins", Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .55f, 44, -90, 1600);
        vil.Deliver(new Dictionary<string, int>(S.inv), new Vector2(me.x, me.z));
        foreach (var k in new List<string>(S.inv.Keys)) S.inv[k] = 0;
        S.Save(); return true;
    }

    // ---------- districts
    void Advance(Node t)
    {
        if (S.level > Cnt() - 1 || t.d != Off() + S.level) return;
        var D = DIST[Off() + S.level]; if (S.prog >= D.goal) return; S.prog++;
        if (S.prog >= D.goal)
        {
            HUD.Toast("Quest complete! The " + D.n + " guardian is waiting", 5); Sfx("creak"); HUD.Flash(.6f);
        }
        wld.PaintGates();
    }
    void ClearDistrict(float dropX, float dropZ)
    {
        if (Settings.free) { HUD.Toast("Test mode: guardian defeated (no progress or relic saved)", 4); HUD.Flash(.6f); Sfx("buy"); return; }
        int gi = Off() + S.level; var D = DIST[gi];
        if (State.Get(S.bk, gi.ToString()) == 0)
        {
            S.bk[gi.ToString()] = 1; var t = RELIC_T[gi % 6]; string nm = RelicName(gi), relic = nm + " · " + t.d + " forever"; HUD.relicIcon = t.i;
            StartCoroutine(CharmPickup(dropX, dropZ, nm, relic));
        }
        S.level++; S.prog = 0;
        if (realm == "wood") S.bestW = Mathf.Max(S.bestW, Rules.Depth("wood")); else if (realm == "mine") S.bestM = Mathf.Max(S.bestM, Rules.Depth("mine"));
        CheckHerb();
        long rw = Rules.Sat(D.reward * (double)(1 + .5f * S.rebirths) * (1 + S.pk[Data.Pre(realm) + "bounty"] * .25f)); Earn(rw);
        int lvNow = S.level, doneNow = Rules.Depth(realm); string realmNow = realm;
        StartCoroutine(HUD.Later(.9f, () =>
        {
            int cn = Data.Count(realmNow);
            HUD.Toast(lvNow > cn - 1 ? "Every district here is cleared! Press L to make it ENDLESS" : D.n + " guardian defeated! +" + Rules.N(rw) + " coins. " + DIST[Data.First(realmNow) + Mathf.Min(lvNow, cn - 1)].n + " is now open", 6);
            HUD.Coins(rw); HUD.Flash(.9f); Sfx("buy"); Sfx("power"); HUD.Floater((lvNow > cn - 1 ? "ALL CLEARED" : "LEVEL " + (doneNow + 1)), Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .42f, 46, -60, 2200);
            fx.Wave(me.x, me.z, 0xffd060, 9); fx.Burst(me.x, 1.6f, me.z, fx.sparkMat, 60, 6); fx.Flare(me.x, 1.6f, me.z, 0xffd060, 3, .5f); slowT = Mathf.Max(slowT, .35f); me.fovK = Mathf.Max(me.fovK, 3);
        }));
        if (S.level < Cnt()) { var p = World.Polar(World.GateAngle(S.level), 27); fx.Dust(p.x, .5f, p.y, 18, 0xd8c090, 1.6f, 2); fx.Wave(p.x, p.y, 0xffd060, 6); fx.Burst(p.x, 2, p.y, fx.sparkMat, 40, 6); }
        S.Save(); wld.PaintGates();
    }

    // the boss leaves its charm: it rises, then flies to the player over 2 seconds and joins the relics
    System.Collections.IEnumerator CharmPickup(float x, float z, string name, string relic)
    {
        var g = Sc.Group(x, 1, z); var gold = M.Std(0xffd23f, emissive: 0xffc030, emissiveIntensity: 1.2f, metal: .5f, rough: .15f);
        var spin = Sc.Group(0, 0, 0, g); Sc.Mesh(Geo.Octahedron(.32f), gold, spin, false); Sc.Mesh(Geo.Torus(.4f, .03f, 8, 28), gold, spin, false);
        Sc.Mesh(Geo.Sphere(.7f, 16, 12), M.Basic(new Color(1, .82f, .25f, .25f), transparent: true, additive: true, depthWrite: false), g, false);
        Sc.Mesh(Geo.Cylinder(.06f, .06f, 12, 8, 1, true).Translate(0, 6, 0), M.Basic(new Color(1, .85f, .3f, .35f), transparent: true, depthWrite: false), g, false);
        Sfx("power"); HUD.Toast("The guardian drops a charm!", 2);
        const float DUR = 2f, RISE = .8f; float t = 0;
        while (t < DUR)
        {
            t += Time.deltaTime; float u = Mathf.Clamp01(t / DUR); Vector3 a0 = new Vector3(x, 2f, z), a1 = new Vector3(me.x, 1.3f + me.y, me.z);
            Vector3 p;
            if (t < RISE) p = new Vector3(x, Mathf.Lerp(.8f, 2f, t / RISE), z);
            else { float f = (t - RISE) / (DUR - RISE); f = f * f * (3 - 2 * f); p = Vector3.Lerp(a0, a1, f); p.y += Mathf.Sin(f * Mathf.PI) * 1.2f; }
            g.localPosition = p; spin.Rot(t * 3, t * 5, 0); g.Sc1(t < RISE ? 1 : 1 - .6f * (u - RISE / DUR) / (1 - RISE / DUR));
            if (Random.value < .5f) fx.Burst(p.x, p.y, p.z, fx.sparkMat, 1, 1.5f);
            yield return null;
        }
        Destroy(g.gameObject); fx.Flare(me.x, 1.3f + me.y, me.z, 0xffd23f, 2f, .3f); HUD.Flash(.5f); Sfx("collect");
        HUD.RelicFly();
        HUD.Toast("New relic: " + relic, 7); HUD.Floater(name, Painter.Hex("#9fe0ff"), HUD.vw / 2, HUD.vh * .55f, 28, -40, 3200); Sfx("power");
    }

    // ---------- chopping and mining
    float Damage(Node t, bool lucky) { return Damage(t.rl, lucky) * (1 + Rules.Mast(t) * .02f); }
    float Damage(string rl, bool lucky)
    {
        return (1 + S.up[Data.ToolUp(rl)] * .8f) * (1 + Rules.Ab("dmg")) * (1 + Rules.GearDmg(rl)) * (1 + Rules.FgDmg(rl)) * (1 + S.pk[Data.Pre(rl) + "blood"] * .08f) * (S.cls == Data.ClassOf(rl) ? 1.15f : 1) * (Rules.Buff("axe") ? 2 : 1) * (1 + Rules.Pot("p_might", .5f)) * (1 + Rules.GloveB(1)) * (1 + Rules.ToolB(0) + Rules.BonusDmg() + Book.Bonus()) * (lucky ? 2 : 1) * (float)Rules.EdgeMul();
    }
    // a chance over 100% is one sure extra drop plus the rest as a chance
    int DropCount(Node t)
    {
        float c = S.up["bonus"] * .1f + Rules.Ab("drop") + Rules.FgX(t.rl) + S.pk[Data.Pre(t.rl) + "harvest"] * .04f + (t.herb ? S.up["satchel"] * .06f : 0) + Rules.Mast(t) * .01f + Rules.Pot("p_bloom", .5f);
        if (t.dig) c += (t.Kd.drops + c) * (ParrotLoot - 1);
        return t.Kd.drops + Mathf.FloorToInt(c) + (Random.value < c - Mathf.Floor(c) ? 1 : 0);
    }
    float Dist(Node t) { return hypot(t.x - me.x, t.z - me.z); }

    void Strike(Node t, bool lucky, float fromX = float.NaN, float fromZ = float.NaN)
    {
        float sx = float.IsNaN(fromX) ? me.x : fromX, sz = float.IsNaN(fromZ) ? me.z : fromZ;
        float power = lucky ? 1.7f : 1; me.fovK = Mathf.Max(me.fovK, power);
        float dx = t.x - sx, dz = t.z - sz, l = hypot(dx, dz); if (l == 0) l = 1;
        float ratio = Mathf.Max(0, t.hp / t.max);
        float off = t.rock ? .8f : .3f, hx = t.x - (t.x - sx) / l * off, hz = t.z - (t.z - sz) / l * off, hy = t.rock ? .9f : 1.25f;
        fx.Flare(hx, hy, hz, lucky ? 0xffd23f : t.rock ? 0xffe2b0 : 0xffe8c0, lucky ? 1.8f : t.rock ? 1.2f : .9f, .2f); fx.Wave(hx, hz, t.rock ? 0xfff0d0 : 0xe8c890, lucky ? 1.8f : 1.1f);
        t.barT = t.healT = 3; t.bump = 1; me.kick = power; me.stop = lucky ? .11f : .06f;
        if (t.rock)
        {
            t.sqV += 2.6f * power; fx.Shards(hx, hy, hz, t.mat, lucky ? 8 : 5, 2.6f, .04f, .1f); fx.Burst(hx, hy, hz, fx.sparkMat, lucky ? 16 : 9, 4); fx.Dust(hx, hy, hz, 3, 0x9a9288, .55f, .15f);
            if (t.crack == null) { t.crack = Sc.Mesh(wld.boulder, fx.crackMats[0], t.body, false); t.crack.At(0, .5f, 0); t.crack.Sc3(1.108f, .856f, 1.008f); }
            t.crack.Vis(true); t.crack.GetComponent<MeshRenderer>().sharedMaterial = fx.crackMats[ratio > .66f ? 0 : ratio > .33f ? 1 : 2];
        }
        else
        {
            t.bendV += (t.k == 1 ? .55f : t.k == 2 ? 1.5f : 1) * power;
            t.axis = Quaternion.AngleAxis(-t.rotY * Mathf.Rad2Deg, Vector3.up) * V(dz / l, 0, -dx / l);
            fx.Burst(hx, hy, hz, fx.chipMat, lucky ? 22 : 13, 2.8f); fx.Dust(hx, hy, hz, 2, 0xb89a70, .35f, .08f); fx.Leaves(t.x, t.k == 2 ? 5.2f : 4.4f, t.z, lucky ? 22 : 12, 1.8f, t.k);
            if (t.notch == null) t.notch = Sc.Mesh(fx.notchGeoList[0], fx.notchMat, t.top, false);
            t.notch.GetComponent<MeshFilter>().sharedMesh = fx.notchGeoList[t.k].Mesh(); t.notch.Vis(true);
            t.notch.At(0, 1.15f / t.s, 0); t.notch.Sc3(1, .22f + (1 - ratio) * .5f, 1); t.notch.RotY(Mathf.Atan2(-dx, -dz) - t.rotY);
        }
    }
    void Fell(Node t, bool own = false)
    {
        t.state = "falling"; t.age = 0; float dx = t.x - me.x, dz = t.z - me.z, l = hypot(dx, dz); if (l == 0) l = 1; t.dir = new Vector2(dx / l, dz / l);
        t.axis = Quaternion.AngleAxis(-t.rotY * Mathf.Rad2Deg, Vector3.up) * V(t.dir.y, 0, -t.dir.x);
        t.stump.Vis(false); S.total++; Advance(t); Sfx("creak", Near(t)); if (own) Reward(t);
    }
    // gear drops, combo streak and the flash on every felled tree or broken rock
    static Material goldLeaf;
    Material GoldLeaf() { if (goldLeaf == null) goldLeaf = M.Std(0xffd23f); return goldLeaf; }
    void SetLuckyRock(Node t)
    {
        if (t.bodyR == null) { t.bodyR = t.body.GetComponentsInChildren<MeshRenderer>(true); t.bodyMats = new Material[t.bodyR.Length]; for (int i = 0; i < t.bodyR.Length; i++) t.bodyMats[i] = t.bodyR[i].sharedMaterial; }
        for (int i = 0; i < t.bodyR.Length; i++) t.bodyR[i].sharedMaterial = t.lucky ? GoldLeaf() : t.bodyMats[i];
    }
    void LuckyPay(Node t)
    {
        bool gold = t.gold > 0; if (gold) { GoldEnd(t, true); S.dx["g"] = State.Get(S.dx, "g") + 1; }
        string it = t.Kd.item; long c = (long)(20 * DIST[t.d].val * 3);
        Earn(c);
        for (int i = 0; i < 20; i++) Spill(it, t.x + rnd(-.5f, .5f), rnd(.3f, .6f), t.z + rnd(-.5f, .5f), DIST[t.d].val);
        for (int i = 0; i < 5; i++) Spill("gem", t.x + rnd(-.5f, .5f), rnd(.3f, .6f), t.z + rnd(-.5f, .5f), 1);
        HUD.Toast((gold ? "GOLDEN " : "Lucky ") + (t.dig ? "treasure" : t.rock ? "vein" : t.herb ? "herb" : "tree") + "! 20 more, 5 gems and " + Rules.N(c) + " coins", 6); HUD.Coins(c); Sfx("power");
    }
    void Reward(Node t)
    {
        BookFind(t); CoinPop(t);
        if (t.lucky) { t.lucky = false; LuckyPay(t); }
        DropGear(t.rl); streak++; streakT = 9; int n = Mathf.Min(streak, 10);
        if (n > 1) { int c = n * 2; S.coins += c; Sfx("bonus", n); HUD.Floater("COMBO ×" + streak + "  +" + c, Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .36f, 20 + n * 1.5f, -50, 1100); }
        HUD.Flash(.35f + n * .03f);
    }
    void DropGear(string rl)
    {
        string set = rl == "isle" ? "tf" : rl == "herb" ? "bt" : rl == "mine" ? "mn" : "lj"; var miss = new List<GearPiece>(); foreach (var x in GEAR[set].p) if (State.Get(S.gear, set + "_" + x.sl) == 0) miss.Add(x);
        if (miss.Count == 0 || Random.value > .001f) return;
        var g = miss[Random.Range(0, miss.Count)]; S.gear[set + "_" + g.sl] = 1;
        HUD.Toast("Found: " + g.n + "! Put it on at the Gear bench in your base.", 6); HUD.Floater(g.n, Painter.Hex("#9fe0ff"), HUD.vw / 2, HUD.vh * .45f, 30, -40, 3000); Sfx("power"); HUD.Flash(.6f); S.Save();
    }
    void Land(Node t)
    {
        var dr = t.dir; float n = Near(t); Sfx("crash", n);
        if (n > .45f) me.fovK = Mathf.Max(me.fovK, 2);
        fx.Flare(t.x + dr.x * 4, .5f, t.z + dr.y * 4, 0xffe6b0, 3.4f, .4f); fx.Wave(t.x + dr.x * 2, t.z + dr.y * 2, 0xd8c090, 3);
        for (int i = 1; i < 7; i++) fx.Dust(t.x + dr.x * i * .9f, .25f, t.z + dr.y * i * .9f, 3, 0xa89068, 1.3f, .5f);
        fx.Leaves(t.x + dr.x * 5, 1.2f, t.z + dr.y * 5, 70, 1.8f, t.k); fx.Burst(t.x + dr.x * 2.5f, .5f, t.z + dr.y * 2.5f, wld.barkMats[t.k], 40, 4.2f); fx.Wave(t.x + dr.x * 4, t.z + dr.y * 4, 0xd8c090, 4.5f);
        me.shake = Mathf.Max(me.shake, .5f - Dist(t) * .025f);
        if (!t.carried && n > .45f) slowT = Mathf.Max(slowT, .14f);
        if (t.carried) { t.carried = false; return; }
        if (Random.value < .04f) Gem(t.x + t.dir.x * 2, t.z + t.dir.y * 2);
        for (int i = DropCount(t); i > 0; i--) { Spill(KINDS[t.k].item, t.x + rnd(-.5f, .5f), rnd(.3f, .6f), t.z + rnd(-.5f, .5f), DIST[t.d].val); }
    }
    float Near(Node t) { return clamp(1 - Dist(t) / 30, 0, 1); }
    void Shatter(Node t, bool own = false, bool quiet = false)
    {
        Sfx("shatter", Near(t)); if (own) { Reward(t); slowT = Mathf.Max(slowT, .16f); me.fovK = Mathf.Max(me.fovK, 2.4f); HUD.Flash(.22f); }
        fx.Flare(t.x, .9f, t.z, t.k == 2 ? 0xffc080 : t.k == 3 ? 0x90e8ff : 0xfff0c8, 4.2f, .38f); fx.Shards(t.x, .7f, t.z, t.mat, 9, 3.2f, .2f, .38f); fx.Burst(t.x, 1, t.z, fx.sparkMat, 14, 6);
        fx.Shards(t.x, .65f, t.z, t.mat, 22, 4.2f, .09f, .3f); if (t.k > 0) fx.Shards(t.x, .8f, t.z, wld.veinMats[t.k], 10, 4.5f, .06f, .12f); fx.Burst(t.x, .8f, t.z, fx.sparkMat, 18, 5);
        fx.Dust(t.x, .4f, t.z, 12, 0x9a9288, 1.5f, .6f); fx.Wave(t.x, t.z, t.k == 2 ? 0xffa050 : t.k == 1 ? 0x8090ff : 0xe0d8c8, 3.2f);
        if (!quiet && Random.value < .06f) Gem(t.x, t.z);
        t.state = "stump"; t.age = 0; t.body.Vis(false); t.rubble.Vis(true); S.mined++; Advance(t);
        me.shake = Mathf.Max(me.shake, .3f - Dist(t) * .03f);
        if (quiet) return;
        // every rock gives 1-3 stone, then its own material (gems count as Gems)
        string mat = DIST[t.d].mat; if (mat != null && GEMS.Contains(mat)) mat = "gem"; if (mat == null) mat = ROCKS[t.k].item;
        if (mat != "stone") for (int i = Random.Range(1, 4); i > 0; i--) Spill("stone", t.x + rnd(-.4f, .4f), rnd(.3f, .6f), t.z + rnd(-.4f, .4f), DIST[t.d].val);
        for (int i = DropCount(t); i > 0; i--) Spill(mat, t.x + rnd(-.4f, .4f), rnd(.3f, .6f), t.z + rnd(-.4f, .4f), DIST[t.d].val, t.mat);
    }
    void Gem(float x, float z) { Spill("gem", x, 1.2f, z); HUD.Toast("Rare find! A gem, worth 40", 3); Sfx("power"); HUD.Flash(.8f); }
    void Spill(string item, float px, float py, float pz, float mult = 1, Material tint = null)
    {
        bool ore = ITEMS[item].ore; Transform m;
        if (Data.IsLoot(item)) { m = wld.LootPiece(item); m.Sc1(.62f); } else if (Data.IsHerb(item)) m = wld.HerbBundle(item);
        else if (ore) m = Sc.Mesh(wld.chunk, item == "stone" ? wld.rockMats[0] : item == "coal" ? wld.veinMats[1] : item == "iron" ? wld.veinMats[2] : item == "gem" ? wld.gemMat : tint != null ? tint : wld.rockMats[0]);
        else { int k = item == "pine" ? 0 : item == "oak" ? 1 : 2; m = Sc.Mesh(wld.logGeo, new[] { wld.barkMats[k], wld.stumpTop, wld.stumpTop }); }
        m.At(clamp(px, -66, 66), py, clamp(pz, -66, 66)); m.RotY(rnd(0, TAU));
        logs.Add(new Log { m = m, vy = rnd(1, 3), item = item, mult = mult });
        while (logs.Count > 180) { Destroy(logs[0].m.gameObject); logs.RemoveAt(0); }
    }
    void Revive(Node t) { if (t.crack != null) t.crack.Vis(false); t.sq = t.sqV = 0; t.ghost = 1; t.barT = 0; t.state = "up"; t.hp = t.max; t.age = 0; t.body.Vis(true); t.rubble.Vis(false); if (t.rock) SetLuckyRock(t); }

    // ---------- input
    bool Key(KeyCode k) { return Input.GetKey(k); }
    void Look(float dx, float dy, float s) { me.yaw -= dx * s; me.pitch = clamp(me.pitch - dy * s, -1.2f, 1.2f); }
    void Inputs()
    {
        if ((Menu.station == "gear" || Menu.station == "forge") && !AtBench(Menu.station)) Menu.CloseStation();
        if (fishing != null)
        {   // while the line is out, the mouse and Space only work the cursor
            menu = true; if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab)) StopFishing();
            return;
        }
        if (Overlay.Any) { if (Input.GetKeyDown(KeyCode.Escape)) Overlay.EscPause(); } // Esc again closes the pause menu
        else if (Menu.work && Mini.Busy) { } // a paid craft in the workshop is not abandoned with Tab or Esc
        else if (Input.GetKeyDown(KeyCode.Tab)) Menu.Toggle(!Menu.work);
        else if (Menu.station != null && !Mini.Busy && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))) Menu.CloseStation();
        else if (Menu.work && Input.GetKeyDown(KeyCode.Escape)) Menu.Toggle(false);
        else if (Input.GetKeyDown(KeyCode.Escape) && Menu.station == null) Overlay.OpenPause(); // pauses the game with Resume, Settings and Exit
        bool was = menu; menu = Menu.Open || Overlay.Any; if (menu && !was) { Cursor.lockState = CursorLockMode.None; me.vx = me.vz = 0; }
        if (Input.GetMouseButtonDown(0) && !menu && !was && !UI.overUI) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState == CursorLockMode.Locked && !menu) Look(Input.GetAxisRaw("Mouse X") * 10, -Input.GetAxisRaw("Mouse Y") * 10, .0024f);
        if (menu || cine != null && cine.fish) return;
        if (Input.GetKeyDown(KeyCode.F3)) TpToggle();
        if (Settings.Down("axe")) Select(0);
        if (Settings.Down("pick")) Select(1);
        if (Settings.Down("sickle") && S.herbOpen != 0) Select(SICKLE);
        if (Settings.Down("shovel")) Select(SHOVEL);
        if (Input.mouseScrollDelta.y != 0 && Cursor.lockState == CursorLockMode.Locked) { tool = tool == 0 ? 1 : tool == 1 && S.herbOpen != 0 ? SICKLE : tool == 1 || tool == SICKLE ? SHOVEL : 0; me.equip = 0; }
        if (Settings.Down("inspect") && cine == null && (tool < 2 || tool == SICKLE || tool == SHOVEL) && me.insp <= 0) { me.insp = 2.4f; Sfx("power"); }
        if (Input.GetKeyDown(KeyCode.Space) && hook != null) HookCancel();
        else if (Input.GetKeyDown(KeyCode.Space) && cine == null && hook == null && me.y <= .02f && me.stun <= 0) { me.vy = 8.2f; me.y = .02f; Sfx("step"); }
        if (Settings.Down("throw")) ThrowTool();
        if (Settings.Down("hook")) Grapple();
        if (Input.GetKeyDown(KeyCode.L)) StartLoop();
        if (Input.GetKeyDown(KeyCode.T)) { if (BossReady) SpawnBoss(); else if (realm == "hunt") HuntCallBoss(); }
        if (Input.GetKeyDown(KeyCode.E)) Interact();
    }
    public void Select(int i) { if (i == tool) return; tool = i; me.equip = 0; me.swing = 0; Sfx("step"); }
    // gear and forge only work while you stand at their bench
    public bool AtBench(string id) { return realm == "base" && vil.STATIONS.Exists(q => q.id == id && hypot(me.x - q.x, me.z - q.z) < q.r); }
    public bool BenchPrompt { get { return nearSt != null && (nearSt.id == "gear" || nearSt.id == "forge"); } }
    public void Interact()
    {
        if (ez != null) return;
        if (EasterInteract()) return;
        if (HuntSellValue(true) > 0) return;
        if (SellAll()) return;
        if (nearSt != null && !menu) { if (nearSt.id == "fish") StartFishing(); else Menu.OpenStation(nearSt.id); return; }
        PetIt();
    }

    // ---------- forge, cosmetics and rebirth
    public void Craft(string k)
    {
        int tier = S.fg[k]; var F = tier + 1 < FG.Length ? FG[tier + 1] : null;
        if (!AtBench("forge") || F == null || !Rules.Can(F.c)) { Sfx("deny"); return; }
        Rules.Pays(F.c); S.fg[k] = tier + 1;
        HUD.Toast("Forged: " + F.n + " " + (k == "a" ? "Axe" : k == "p" ? "Pickaxe" : k == "d" ? "Shovel" : "Sickle") + "!" + (tier + 1 == 6 ? " Corrupted districts are open to you." : ""), 5); Sfx("power"); HUD.Flash(.7f); S.Save();
    }
    Color? finish; // tool finish from Cosmetics, shown on the tip only
    public void CosApply()
    {
        finish = Rules.CosEq("tool") == "steel" ? (Color?)null : Painter.Hex(Rules.CosNow("tool").col);
        hands.glove.SetColor("_Color", C(Rules.CosNow("glove").col)); wld.thatch.SetColor("_Color", C(Rules.CosNow("roof").col));
        var l = Rules.CosNow("lamp"); wld.glow.SetColor("_EmissionColor", C(l.col) * .65f); wld.glow.SetColor("_Color", C(l.col2));
    }
    float HeroH() { return S.ch != null ? Overlay.CF(S.ch, "hh", 1) : 1; }
    public void ApplyHero() { tpDirty = true; if (third && tpRig != null) TpBuild(); var sk = S.ch != null ? Overlay.CS(S.ch, "skin") : null; if (sk != null) hands.heroSkin.SetColor("_Color", Painter.Hex(sk)); }
    public void PickClass(string c)
    {
        bool first = string.IsNullOrEmpty(S.cls); if (!first && S.cls != c) S.clsT = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); S.cls = c; if (first) S.coins += 50;
        Travel(Data.RealmOf(c));
        HUD.Toast(c == "finder" ? "Treasure finder chosen. Follow the beeps of your detector, dig up treasure and sell it at the trader's hut" : c == "skinner" ? "Skinner chosen. Hunt beasts for pelts, bones and meat, then craft armor and food at your base" : c == "miner" ? "Miner chosen. Break rocks, sell ore at the depot" : c == "botanist" ? "Botanist chosen. Cut herbs with your sickle, sell them or brew them" : "Lumberjack chosen. Fell trees, sell logs at the depot", 5); S.Save();
    }
    // Settings > Hard reset: erase the save and start over at the character creator
    public void HardReset()
    {
        Settings.SetFree(false); PlayerPrefs.DeleteKey(State.KEY); PlayerPrefs.DeleteKey(State.KEY + "-broken"); S = new State(); ResetWorld(); Menu.Toggle(false); Menu.CloseStation();
        me.hp = me.hpMax = 100; Travel("base", true); ApplyHero(); Overlay.OpenCreator(true);
    }
    public void Rebirth()
    {
        int g = Rules.Pending(); if (Rules.Cl() < 3 || g < 1) return;
        Settings.SetFree(false); var o = S; var n = new State();
        n.cls = o.cls; n.clsT = o.clsT; n.chT = o.chT; n.acorns = o.acorns + g; n.ach = o.ach; n.ach.Remove(System.Array.FindIndex(ACH, a => a.n == PARROT_ACH).ToString()); /* the parrot is won anew every time */ n.rebirths = o.rebirths + 1; n.ch = o.ch;
        n.life = o.life; n.total = o.total; n.mined = o.mined; n.picked = o.picked; n.dug = o.dug;
        o.dx.Remove("ratGone"); o.dx.Remove("goldGone"); o.dx.Remove("gomu"); o.dx.Remove("colossus"); o.dx.Remove("whaleCaught"); n.dx = o.dx; n.hunt = o.hunt; n.fish = o.fish; n.fishDex = o.fishDex; n.fishBest = o.fishBest; n.fishN = o.fishN;
        n.pts = o.pts + g; n.bestW = Mathf.Max(o.bestW, Rules.Depth("wood")); n.bestM = Mathf.Max(o.bestM, Rules.Depth("mine")); n.herbOpen = o.herbOpen; n.herbSeen = o.herbSeen;
        foreach (var r in Data.REALMS) n.rec[r] = Rules.Best(r); // S is still the old run here
        n.coins = 150 * n.pk["head"]; // gold resets to 0; only the Head start perk grants coins
        S = n;
        CheckHerb(); ResetWorld(); Menu.Toggle(false); Travel("base", true);
        HUD.Toast("Reborn! +" + g + " prestige points. You are stronger, and the valley is tougher", 7); HUD.Flash(1); Sfx("power"); Sfx("buy"); HUD.Coins(80);
        HUD.Floater("REBIRTH " + S.rebirths, Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .4f, 50, -60, 2400); S.Save();
    }
    void ResetWorld()
    {
        BossClear(); foreach (var l in logs) Destroy(l.m.gameObject); logs.Clear(); foreach (var o in orbs) KillOrb(o); orbs.Clear(); Rules.buffs.Clear();
        foreach (var t in wld.trees) { if (t.state != "up") wld.Grow(t); t.hp = t.max; t.barT = 0; }
        foreach (var t in wld.rocks) { if (t.state != "up") Revive(t); t.hp = t.max; t.barT = 0; }
        foreach (var t in wld.herbs) { if (t.state != "up") RegrowHerb(t); t.hp = t.max; t.barT = 0; }
        foreach (var t in wld.digs) if (t.state != "gone") { wld.GrowDig(t); t.lucky = false; }
        ReLoop(); digsSinceMap = 0; SyncBig();
        vil.queue.Clear(); vil.Rebuild(); CosApply(); HerbGateSync();
    }

    // ---------- power-ups
    // a power-up is its picture floating over a stone base with a ring of its colour
    static void OrbModel(string type, Transform p)
    {
        Sc.Mesh(Geo.Plane(.7f, .7f), M.Basic(Color.white, transparent: true, doubleSide: true, map: Icons.Get(BUFFS[type].i), fog: false), p, false).At(0, .5f, 0);
    }
    // each type is built once and copied, so new pickups make no new meshes or materials
    readonly Dictionary<string, Transform> orbModels = new Dictionary<string, Transform>();
    Transform OrbBuild(string type)
    {
        var g = Sc.Group(); var bc = C(BUFFS[type].c);
        Sc.Cyl(.52f, .6f, .16f, wld.stoneWall, 0, .08f, 0, g, 20);
        Sc.Cyl(.44f, .48f, .06f, Kit.Flat(0x3a332a, .9f), 0, .18f, 0, g, 20);
        var ring = Sc.Mesh(Geo.Ring(.68f, .86f, 48).RotateX(-Mathf.PI / 2), M.Basic(new Color(bc.r, bc.g, bc.b, .7f), transparent: true, additive: true, depthWrite: false), g, false); ring.At(0, .04f, 0); ring.name = "ring";
        var item = Sc.Group(0, .21f, 0, g); OrbModel(type, item); item.Sc1(1.35f); item.name = "item";
        g.gameObject.SetActive(false); return g;
    }
    void AddOrb(string type, float px, float pz)
    {
        if (!orbModels.TryGetValue(type, out var model)) orbModels[type] = model = OrbBuild(type);
        var g = Instantiate(model.gameObject, model.parent).transform; g.gameObject.SetActive(true); g.At(px, 0, pz);
        var tag = Label.Make(BUFFS[type].n, g, V(0, 1.45f, 0), .18f);
        orbs.Add(new Orb { g = g, item = g.Find("item"), ring = g.Find("ring"), tag = tag, x = px, z = pz, type = type, life = 40 });
    }
    void KillOrb(Orb o) { if (o.tag != null) { Label.all.Remove(o.tag); Destroy(o.tag.gameObject); } Destroy(o.g.gameObject); }
    void Power(string type)
    {
        var b = BUFFS[type]; HUD.Toast(b.n + " · " + b.d, 3);
        HUD.Floater(b.n + "!", Painter.Hex(b.c), HUD.vw / 2, HUD.vh * .5f, 34, -30, 1600); Sfx("power"); HUD.Flash(.7f);
        Rules.buffs[type] = b.t * (1 + S.up["long"] * .15f);
    }
    void OrbTick(float dt)
    {
        orbT -= dt;
        if (orbT <= 0 && orbs.Count < 3 && realm != "base")
        {
            orbT = rnd(10, 18) / (1 + S.up["luckorb"] * .2f); float a = rnd(0, TAU), r = rnd(8, 18); var keys = new List<string>(BUFFS.Keys); keys.RemoveAll(q => q.StartsWith("p_")); float ox = me.x + Mathf.Cos(a) * r, oz = me.z + Mathf.Sin(a) * r;
            if (Allowed(ox, oz)) AddOrb(keys[Random.Range(0, keys.Count)], ox, oz); else orbT = 1;
        }
        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            var o = orbs[i]; o.life -= dt; o.item.RotY(Mathf.Atan2(camP.x - o.x, camP.z - o.z) + Mathf.Sin(clock * 1.3f + i) * .35f); o.item.At(0, .21f + Mathf.Sin(clock * 2 + i) * .04f, 0); // faces you with a small sway, so it is never seen edge on
            o.ring.Sc1(1 + Mathf.Sin(clock * 3 + i) * .08f);
            if (Random.value < dt * 3) fx.Burst(o.x + rnd(-.4f, .4f), rnd(.3f, .9f), o.z + rnd(-.4f, .4f), fx.sparkMat, 1, .5f);
            bool got = hypot(me.x - o.x, me.z - o.z) < 1.3f;
            if (got || o.life < 0) { if (got) Power(o.type); KillOrb(o); orbs.RemoveAt(i); }
        }
    }
    void CheckAch()
    {
        int n = 0; long sum = 0; string name = "";
        // the test switch gives no progress, but the hidden ones are earned by doing something, so they still count
        for (int i = 0; i < ACH.Length; i++) if (!S.ach.ContainsKey(i.ToString()) && (!Settings.free || HiddenAch(ACH[i].n)) && ACH[i].ok(S)) { S.ach[i.ToString()] = 1; n++; sum += ACH[i].c; name = ACH[i].n; if (Settings.free) Settings.Gift(ACH[i].c); else Earn(ACH[i].c); if (n <= 3) HUD.AchPop(AchIcon(name), name, ACH[i].c); }
        if (n > 3) HUD.AchPop("trophy", n + " achievements", sum); // an old save can unlock a whole pile at once
        if (n > 0) { HUD.Flash(.5f); S.Save(); }
    }

    // ---------- update (game time)
    float stepD;
    void Tick(float dt)
    {
        if (me.ko) { me.ko = false; DoKO(); }
        clock += dt; Shader.SetGlobalFloat("_TTWind", clock); Shader.SetGlobalVector("_TTHero", new Vector4(me.x, 0, -me.z, 0)); me.shake = Mathf.Max(0, me.shake - dt); denyT -= dt; Income.Tick(dt); LoopTick(dt); Rules.OrderTick(dt);
        if ((streakT -= dt) <= 0) streak = 0; if ((comboT -= dt) <= 0) combo = 0; RhyTick(dt);
        foreach (var bk in new List<string>(Rules.buffs.Keys)) { Rules.buffs[bk] -= dt; if (Rules.buffs[bk] <= 0) Rules.buffs.Remove(bk); }
        if ((saveT += dt) > 5) { saveT = 0; S.Save(); }
        Settings.TopUp(S);
        if ((achT += dt) > .5f) { achT = 0; CheckAch(); }
        HUD.BarTick(dt);
        me.yaw += ((Key(KeyCode.LeftArrow) ? 1 : 0) - (Key(KeyCode.RightArrow) ? 1 : 0)) * 2.2f * dt;
        bool free = !menu && cine == null && ez == null;
        float f = (free && (Settings.Held("fwd") || Key(KeyCode.UpArrow)) ? 1 : 0) - (free && (Settings.Held("back") || Key(KeyCode.DownArrow)) ? 1 : 0);
        float s = (free && Settings.Held("right") ? 1 : 0) - (free && Settings.Held("left") ? 1 : 0);
        if (me.stun > 0) { me.stun -= dt; f = s = 0; }
        if (me.insp > 0) { me.insp -= dt; if (me.swing > 0 || hook != null) me.insp = 0; }
        float l = Mathf.Max(1, hypot(f, s)), sp = (4.6f + S.up["boots"] * .45f) * (1 + S.pk["feet"] * .05f) * (1 + Rules.Ab("walk") + Rules.GearWalk() + Rules.BonusWalk()) * (me.rootT > 0 ? .35f : 1) * (Rules.Buff("coffee") ? 1.6f : 1) * (Key(KeyCode.LeftShift) || Key(KeyCode.RightShift) ? 1.45f : 1);
        float sin = Mathf.Sin(me.yaw), cos = Mathf.Cos(me.yaw), k = ease(f != 0 || s != 0 ? 8 : 11, dt);
        if (hook != null && hook.fly >= hook.flyT) k = 0; else if (fling && me.y > 0) k *= .1f; // the hook and its swing own your speed
        me.vx += ((-sin * f + cos * s) / l * sp - me.vx) * k; me.vz += ((-cos * f - sin * s) / l * sp - me.vz) * k;
        if (drop) { if (me.y > 0) me.vx = me.vz = 0; else drop = false; }
        if (hook != null) HookStep(dt);
        float ox = me.x, oz = me.z; me.x += me.vx * dt; me.z += me.vz * dt;
        if ((hook == null || hook.fly < hook.flyT) && (me.y > 0 || me.vy > 0)) { me.vy -= 24 * dt; me.y = Mathf.Max(0, me.y + me.vy * dt); if (me.y == 0) { if (me.vy < -4 && realm != "mine") { fx.Dust(me.x, .1f, me.z, 5, realm == "isle" ? 0xc4b08a : realm == "base" ? 0xb09a7a : 0x8a7a5a, .7f, .5f); Sfx("step"); me.shake = Mathf.Max(me.shake, Mathf.Min(.2f, -me.vy * .01f)); } me.vy = 0; fling = false; } }
        stepD += me.y <= .02f ? hypot(me.x - ox, me.z - oz) : 0; if (stepD > 2.2f) { stepD = 0; if (hypot(me.vx, me.vz) > 3.5f && me.y <= .02f && hook == null) fx.Dust(me.x - me.vx * .08f, .08f, me.z - me.vz * .08f, 1, realm == "isle" ? 0xc4b08a : realm == "base" ? 0xb09a7a : 0x7a6a4a, .45f, .15f); }
        System.Action<float, float, float> push = (cx, cz, r) => { float dx = me.x - cx, dz = me.z - cz, d = hypot(dx, dz); if (d < r && d > 0) { me.x = cx + dx / d * r; me.z = cz + dz / d * r; } };
        if (realm == "wood") foreach (var t in wld.trees) if (t.state == "up") push(t.x, t.z, .85f * t.s);
        if (realm == "mine") foreach (var t in wld.rocks) if (t.state == "up") push(t.x, t.z, 1.35f);
        if (realm == "herb") foreach (var t in wld.herbs) if (t.state == "up") push(t.x, t.z, .6f * t.s);
        if (realm == "mine") { foreach (var x in new[] { -2.4f, 0, 2.4f }) push(x, -6.2f, 1.8f); }
        if (realm != "base" && realm != "hunt") { foreach (var x in new[] { -1.8f, 0, 1.8f }) push(x, -3.8f, 1.3f); push(-1.6f, 10, .55f); push(1.6f, 10, .55f); }
        else if (realm == "base") { vil.Collide(push); EasterCollide(push); }
        if (realm == "isle") foreach (var sd in World.isleSolid) push(sd.x, sd.z, sd.y);
        if (realm == "hunt") foreach (var sd in huntSolid) push(sd.x, sd.z, sd.y);
        if (!Allowed(me.x, me.z))
        {
            float nx = me.x, nz = me.z; if (Allowed(nx, oz)) me.z = oz; else if (Allowed(ox, nz)) me.x = ox; else { me.x = ox; me.z = oz; }
            if (denyT <= 0 && hypot(me.x, me.z) < 28 && realm != "base" && !Open(World.SectorOf(nx, nz) + Off())) { denyT = 2.5f; HUD.Toast("Locked. Clear " + DIST[Off() + S.level].n + " first", 2); }
        }
        float v = hypot(me.vx, me.vz); if (hook != null) v = 0; me.bob += v * dt * 1.9f; if (v > 1.5f && me.bob > stepAt) { stepAt = me.bob + Mathf.PI; Sfx("step"); }

        // aim, chop and mine
        float fwx = -Mathf.Sin(me.yaw), fwz = -Mathf.Cos(me.yaw); aimT = null; float best = 1e9f; // smallest angle off the crosshair wins
        System.Action<Node, float, float> aim = (t, range, size) =>
        {
            if (!t.g.gameObject.activeSelf || !Open(t.d)) return;
            if (Blocked(t)) { if (hintT <= 0 && hypot(t.x - me.x, t.z - me.z) < 3.4f) { hintT = 5; HUD.Toast("Corrupted! Forge a corrupted " + (t.dig ? "shovel" : t.rock ? "pickaxe" : t.herb ? "sickle" : "axe") + " at your Base", 4); } return; }
            float dx = t.x - me.x, dz = t.z - me.z, d = Mathf.Max(.01f, hypot(dx, dz)); bool under = t.dig && !t.boss && !t.minion; // buried right under your feet: you may look straight down
            if (d >= range || me.pitch >= (t.rock && !t.boss ? .3f : 1) || me.pitch <= -1.2f && !under) return;
            float off = Mathf.Acos(clamp((dx * fwx + dz * fwz) / d, -1, 1)), a = off - Mathf.Atan(size / d); if (under && d < 1.2f) { off = Mathf.Min(off, .4f); a = 0; }
            if (a < .03f && off < best) { aimT = t; best = off; }
        };
        foreach (var t in wld.trees)
        {
            if (t.state == "up")
            {
                t.age += dt; if (realm == "wood") aim(t, 2.7f, new[] { .4f, .6f, .3f }[t.k]);
                if (t.age < 3) t.top.Sc1(t.s * Mathf.Min(1, .15f + t.age * .7f));
                if (t.bend != 0 || t.bendV != 0)
                {
                    for (int i = 0; i < 3; i++) { t.bendV += (-t.bend * 170 - t.bendV * 7) * dt / 3; t.bend += t.bendV * dt / 3; }
                    if (Mathf.Abs(t.bend) < .0004f && Mathf.Abs(t.bendV) < .004f) t.bend = t.bendV = 0;
                    t.top.localRotation = AxisAngle(t.axis, t.bend * .55f);
                }
            }
            else if (t.state == "falling")
            {
                t.age += dt; float p = Mathf.Min(1, t.age / 1.9f);
                t.top.localRotation = AxisAngle(t.axis, Mathf.Pow(p, 2.7f) * 1.52f + (p < .3f ? Mathf.Sin(t.age * 38) * .008f : 0));
                if (p >= 1) { t.state = "impact"; t.age = 0; Land(t); }
            }
            else if (t.state == "impact")
            {
                t.age += dt; float q = Mathf.Min(1, t.age / .45f), gone = clamp((t.age - .45f) / .5f, 0, 1);
                t.top.localRotation = AxisAngle(t.axis, 1.52f - Mathf.Abs(Mathf.Sin(q * Mathf.PI * 2)) * .09f * (1 - q));
                t.leaves.Sc1(1 - gone * gone); t.trunk.Sc3(1 - gone, 1, 1 - gone);
                if (gone >= 1) { t.top.Vis(false); t.state = "stump"; t.age = 0; }
            }
            else if (t.state != "absorbed") { t.age += dt; if (t.age > 35 / ((1 + S.up["seeds"] * .3f) * (1 + S.pk["soil"] * .08f)) && Dist(t) > 8) { t.lucky = Random.value < .001f; wld.Grow(t); if (t.lucky) t.leavesR.sharedMaterial = GoldLeaf(); } }
        }
        foreach (var t in wld.rocks)
        {
            if (t.state == "up")
            {
                t.age += dt; if (realm == "mine") aim(t, 2.9f, .8f);
                if (t.sq != 0 || t.sqV != 0)
                {
                    for (int i = 0; i < 3; i++) { t.sqV += (-t.sq * 330 - t.sqV * 11) * dt / 3; t.sq += t.sqV * dt / 3; }
                    if (Mathf.Abs(t.sq) < .001f && Mathf.Abs(t.sqV) < .01f) t.sq = t.sqV = 0;
                }
                float g = t.age < 1.5f ? Mathf.Min(1, .2f + t.age * .6f) : 1;
                t.body.Sc3(g * (1 + t.sq * .6f), g * (1 - t.sq), g * (1 + t.sq * .6f)); t.body.At(Mathf.Sin(clock * 75) * t.sq * .12f, 0, 0);
            }
            else if (t.state != "absorbed") { t.age += dt; if (t.age > 40 / ((1 + S.up["geo"] * .3f) * (1 + S.pk["soil"] * .08f)) && Dist(t) > 8) { t.lucky = Random.value < .001f; Revive(t); } }
        }
        HerbTick(dt, aim); DigTick(dt, aim); HuntTick(dt, fwx, fwz);
        if (bs != null && bs.state == "up" && !bs.dead && !bs.cine) aim(bs, bs.r + 2.6f, bs.r * .85f);
        foreach (var m in minions) aim(m, 2.9f, .75f);
        float was = me.swing; bool right = aimT != null && me.stun <= 0 && tool == ToolOf(aimT);
        if (realm == "hunt") HuntSwing(dt, was);
        else if (right && !menu)
        {
            if (me.stop > 0) me.stop -= dt; else me.swing += dt * (Rules.Buff("coffee") ? 2.1f : 1.4f) * (1 + S.up["swing"] * .1f) * (1 + Rules.ToolB(1)) * (1 + Rules.GloveB(0)) * (1 + Rules.BonusSwing()) * (1 + Rules.Ab("swing")) * (1 + Rules.Pot("p_swift", .25f)) * RhySpeed;
            if (Mathf.Floor(me.swing - .68f) > Mathf.Floor(was - .68f))
            {
                var t = aimT; bool lucky = RhyLucky || Random.value < Rules.Lk(t.rl) + Rules.BonusLuck() + S.up["luck"] * .08f + S.pk[Data.Pre(t.rl) + "crit"] * .03f;
                float dmg = Damage(t, lucky); t.hp -= dmg; me.shake = lucky ? .24f : .13f;
                Sfx(t.dig && !t.boss ? "dig" : t.rock ? "pick" : t.herb ? "snip" : "chop"); if (!t.dig) RhyHit();
                HUD.Floater((lucky ? "LUCKY! " : "") + "-" + Rules.NF(dmg), lucky ? Painter.Hex("#ffd23f") : Color.white, HUD.vw / 2 + rnd(-50, 50), HUD.vh * .47f, lucky ? 28 : 19, -70, 700, rnd(-40, 40));
                if (t.boss) { BossHit(bs, lucky, dmg); if (t.hp <= 0) BossDie(); }
                else if (t.minion) MinionDie((Minion)t);
                else
                {
                    if (t.dig) { DigStrike(t, lucky); if (t.hp <= 0) DigOut(t, true); }
                    else if (t.herb) { HerbStrike(t, lucky); if (t.hp <= 0) HerbCut(t, true); }
                    else { Strike(t, lucky); if (t.hp <= 0) { if (t.rock) Shatter(t, true); else Fell(t, true); } }
                }
            }
        }
        else { me.swing = 0; if (aimT != null && denyT <= 0) { denyT = 2.5f; Sfx("deny"); } }

        // gather
        float reach = Rules.Buff("magnet") ? 12 : 1.9f + S.up["reach"] * .55f;
        for (int i = logs.Count - 1; i >= 0; i--)
        {
            var g = logs[i]; var p = g.m.localPosition;
            if (p.y > .18f || g.vy > 0) { g.vy -= 12 * dt; p.y = Mathf.Max(.18f, p.y + g.vy * dt); if (p.y == .18f) g.vy = 0; }
            float d = hypot(p.x - me.x, p.z - me.z);
            if (S.Bag() < S.Cap() && d < reach)
            {
                float m = Mathf.Min(1, dt * (5 + 9 / (d + .3f))); p.x += (me.x - p.x) * m; p.z += (me.z - p.z) * m; p.y += (.8f - p.y) * m; if (Random.value < dt * 24) fx.Burst(p.x, p.y, p.z, fx.sparkMat, 1, .4f);
                if (hypot(p.x - me.x, p.z - me.z) < .5f)
                {
                    S.inv[g.item]++; S.extra += ITEMS[g.item].v * ((g.mult == 0 ? 1 : g.mult) - 1);
                    Destroy(g.m.gameObject); logs.RemoveAt(i); combo++; comboT = 1.5f; Sfx("collect", combo); fx.Flare(p.x, p.y, p.z, g.item == "gem" ? 0x7fe8ff : 0xffd060, .6f, .18f);
                    HUD.Floater("+1 " + ITEMS[g.item].n, g.item == "gem" ? Painter.Hex("#7fe8ff") : Color.white, HUD.vw / 2 + rnd(-70, 70), HUD.vh * .66f, 17, -60, 800);
                    continue;
                }
            }
            g.m.localPosition = p; logs[i] = g;
        }
        sellReady = realm != "base" && S.Bag() > 0 && hypot(me.x, me.z) < 6 && !menu;
        nearSt = null; if (realm == "base" && !menu) foreach (var q in vil.STATIONS) if (hypot(me.x - q.x, me.z - q.z) < q.r) { nearSt = q; break; }
        HUD.prompt = sellReady ? "Sell all your resources for " + Rules.N(Pay()) + " gold, press E" : nearSt != null ? "Press E: " + nearSt.n + (nearSt.id == "orders" && Rules.OrdersReady() > 0 ? " (" + Rules.OrdersReady() + " ready)" : "") : null;
        if (realm == "hunt" && !menu && hypot(me.x, me.z - MARKET_Z) < 5.8f) { long hv = HuntSellValue(false); HUD.prompt = hv > 0 ? "Sell your spare loot for " + Rules.N(hv) + " gold, press E" : "Hunter's market: keeps what armor and food still need"; }
        EasterPrompt();
        cartT -= dt;
        if (S.up["cart"] > 0 && S.Bag() >= S.Cap() && cartT <= 0 && hypot(me.x, me.z) >= 6)
        {
            float rr = .5f + .125f * S.up["cart"]; long c = Rules.Sat(Pay() * (double)rr); int n = S.Bag();
            foreach (var kv in S.inv) S.mat[kv.Key] = State.Get(S.mat, kv.Key) + kv.Value; vil.Deliver(new Dictionary<string, int>(S.inv), new Vector2(me.x, me.z));
            foreach (var key in new List<string>(S.inv.Keys)) S.inv[key] = 0; S.extra = 0; Earn(c); cartT = 4; Sfx("sell", n); HUD.Floater("Cart sold " + n + " for " + Rules.N(c), Painter.Hex("#9fe8ff"), HUD.vw / 2, HUD.vh * .5f, 26, -80, 1500);
        }
        GoldTick(dt); EasterTick(dt); HerbGateTick(dt); OrbTick(dt); CrewTick(dt); PetTick(dt); BossTick(dt); ThrowTick(dt); FishTick(dt); CatchTick(dt);
        // portals
        foreach (var q in wld.portals) if (q.g.gameObject.activeSelf) q.disc.localRotation *= Quaternion.AngleAxis(dt * .8f * Mathf.Rad2Deg, Vector3.forward);
        if (travelCD > 0) travelCD -= dt;
        else foreach (var q in wld.portals) if (q.g.gameObject.activeSelf && hypot(me.x - q.x, me.z - q.z) < 1.5f) { if (q.to == "herb" && S.herbOpen == 0) { travelCD = 3; Sfx("deny"); HUD.Toast(HerbNeeds(), 5); } else Travel(q.to); break; }
        wld.FogTick(); vil.Tick(dt); fx.Tick(dt);
        int n2 = SeasonNow(); if (n2 != wld.seaIdx) { wld.seaIdx = n2; wld.ApplySeason(false); }
        wld.SeasonTick(dt, V(me.x, 0, me.z));
    }

    // ---------- camera: first person eye, or the third person camera behind the shoulder (F3)
    public static bool third; Hero.Rig tpRig; bool tpDirty = true; float tpPh, tpArm; Vector3 eyeP;
    void TpToggle()
    {
        if (cine != null) return;
        third = !third; if (third && (tpRig == null || tpDirty)) TpBuild();
        HUD.Toast(third ? "Third person (F3 to go back)" : "First person", 1.8f);
    }
    void TpBuild()
    {
        if (tpRig != null) Destroy(tpRig.root.gameObject);
        tpRig = Hero.Make(S.ch ?? new Dictionary<string, object>(), null, hands.head); tpDirty = false;
    }
    // where the camera is this instant: the shake, the kick and the hook all read it
    void PoseCam()
    {
        float v = hypot(me.vx, me.vz), amt = hook != null ? 0 : Mathf.Min(1, v / 5), q = me.shake * .12f;
        var cp = V(me.x + Mathf.Sin(clock * 71) * q * .6f, 1.7f * HeroH() + me.y - (me.stun > 0 ? Mathf.Min(1, me.stun * 1.5f) * .9f : 0) + Mathf.Sin(me.bob * 2) * .045f * amt + Mathf.Sin(clock * 89) * q * .6f, me.z);
        var cr = EulerYXZ(me.pitch + me.kick * .022f * Mathf.Cos(me.kick * 5), me.yaw, Mathf.Sin(me.bob) * .006f * amt + Mathf.Sin(clock * 53) * q * .12f);
        eyeP = cp;
        if (fishing != null && cine == null) { cp = fishCamP; cr = fishCamQ; eyeP = cp; }
        else if (ez != null) { cp = ez.cam; cr = ez.rot; eyeP = cp; }
        else if (cine != null) { cp = cine.camPos; cr = cine.camRot; eyeP = cp; }
        else if (third)
        {   // behind and a little above and to the right, so the crosshair still shows what the hook and throw will hit
            cp += cr * Vector3.forward * 3.4f + cr * Vector3.up * .3f + cr * Vector3.right * .6f; cp.y = Mathf.Max(.35f, cp.y);
        }
        camP = cp; camQ = cr;
    }
    // the visible hero while in third person: walks, swings the tool, looks where you look
    void TpTick(float dt)
    {
        bool on = third && cine == null && fishing == null && !(ez != null && (ez.kind == 5 || ez.kind == 6)) && Overlay.open != "creator" && Overlay.open != "mirror" && !me.ko;
        if (tpRig == null) return;
        tpRig.root.Vis(on); if (!on) return;
        var r = tpRig; float v = hypot(me.vx, me.vz), amt = Mathf.Min(1, v / 5), air = me.y > .05f ? 1 : 0;
        tpPh += v * dt * 1.7f; float sw = Mathf.Sin(tpPh) * .75f * amt;
        r.root.localPosition = V(me.x, me.y + Mathf.Abs(Mathf.Cos(tpPh)) * .035f * amt * (1 - air), me.z);
        r.root.localRotation = R.EulerXYZ(0, me.yaw + Mathf.PI, 0); r.root.localScale = Vector3.one * HeroH();
        r.legL.localRotation = R.EulerXYZ(air * -.5f + sw, 0, 0); r.legR.localRotation = R.EulerXYZ(air * .3f - sw, 0, 0);
        r.armL.localRotation = R.EulerXYZ(-sw * .8f - air * .6f, 0, .08f);
        float a = me.pose, up = Mathf.Max(0, -a), down = Mathf.Max(0, a);
        float arm = hook != null ? -2.8f : tool < 2 || tool == SICKLE || tool == SHOVEL ? -.9f - up * 1.6f + down * .75f : -.4f + sw * .5f;
        tpArm += (arm - tpArm) * ease(18, dt);
        r.armR.localRotation = R.EulerXYZ(tpArm, 0, -.08f);
        r.head.localRotation = R.EulerXYZ(-me.pitch * .6f, 0, 0);
        for (int i = 0; i < 4; i++) r.tools[i].Vis(tool == (i == 3 ? SHOVEL : i == 2 ? SICKLE : i));
    }

    // ---------- frame: camera and light
    void Update()
    {
        float rdt = Mathf.Clamp(Time.unscaledDeltaTime, 0, .05f), dt = rdt; if (slowT > 0) { slowT -= rdt; dt = rdt * .28f; }
        Inputs();
        me.fovK *= Mathf.Exp(-9 * rdt);
        Tick(Overlay.Frozen ? 0 : dt); Snd.Tick(rdt); MusicPlay(rdt); Hero.Tick(Overlay.open == "creator" || Overlay.open == "mirror");
        float amt = hook != null ? 0 : Mathf.Min(1, hypot(me.vx, me.vz) / 5);
        me.kick *= Mathf.Exp(-9 * dt);
        PoseCam(); var cp = camP; var cr = camQ;
        hands.cam.enabled = cine == null && fishing == null && ez == null && !third;
        cam.transform.SetPositionAndRotation(R.W(cp), R.W(cr));
        float fov = 72 - me.fovK * 2.6f; if (Mathf.Abs(cam.fieldOfView - fov) > .1f) cam.fieldOfView += (fov - cam.fieldOfView) * ease(12, dt);
        World.I.sky.localPosition = cp;
        var sunPos = World.sunDir * 55 + cp; var target = V(me.x, 0, me.z);
        World.I.sun.transform.rotation = Quaternion.LookRotation(R.W(target - sunPos));
        World.I.grass.Draw();
        hands.Pose(dt, tool, amt); TpTick(dt);
        { int ti = tool == 0 ? S.fg["a"] : tool == 1 ? S.fg["p"] : tool == SICKLE ? S.fg["s"] : tool == SHOVEL ? S.fg["d"] : 0; var F = FG[Mathf.Clamp(ti, 0, FG.Length - 1)]; hands.Look(ti, Rules.Buff("axe") ? Painter.Hex(0xffc93c) : Painter.Hex(F.col), F.em, F.gem, ti >= 3, finish); hands.Glow(RhyCol, RhyGlow); }
        if (rt == null || rt.width != Screen.width || rt.height != Screen.height)
        {
            if (rt != null) { cam.targetTexture = null; hands.cam.targetTexture = null; rt.Release(); }
            rt = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing) };
            cam.targetTexture = rt; hands.cam.targetTexture = rt; PostFX.source = rt;
        }
        hands.cam.aspect = cam.aspect = Screen.width / (float)Screen.height;
    }
}
