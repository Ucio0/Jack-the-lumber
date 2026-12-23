using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// The crew and the companions from update() in index.html: workers that walk through the gates to
// their district, chop or mine, haul loads to the depot and go home to rest; see Pets.cs for the animals.
public partial class Game
{
    // ================= crew
    public class Helper
    {
        public Transform g, upper, bag, fill, gemSpot, fly; public int slots; public float pick; public bool haul; public Vector3 flyFrom; public Transform[] legs = new Transform[2], arms = new Transform[2]; public Worker w;
        public float x, z, ry, face, gait, move, work, tap, say = rnd(10, 20); public int via = -1; public AudioSource voice;
        public Node goal; public Dictionary<string, int> load; public float extra;
        public class Rest { public string phase; public bool bed, hid; }
        public Rest rest;
    }
    public static readonly List<Helper> helpers = new List<Helper>();
    readonly Dictionary<Worker, Helper> liveOf = new Dictionary<Worker, Helper>();
    float passAcc;

    // one helper at a time says a random line, with a shared cooldown so lines never overlap; "chop chop" is for lumberjacks only
    static readonly string[] LINES = { "revelion", "munca", "ora_noua", "pog_day" };
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static float nextVoice;
    void Speak(Helper b, float dt)
    {
        if ((b.say -= dt) > 0) return;
        b.say = rnd(20, 40);
        if (Time.time < nextVoice) return;
        if (!b.g.gameObject.activeInHierarchy || Synth.muted) return;
        int n = LINES.Length + (b.w.c == "lumberjack" ? 1 : 0), i = Random.Range(0, n); string k = i < LINES.Length ? LINES[i] : "chop_chop";
        if (!clips.TryGetValue(k, out var clip)) clips[k] = clip = Resources.Load<AudioClip>("Voice/" + k);
        if (clip == null) return;
        if (b.voice == null) { b.voice = b.g.gameObject.AddComponent<AudioSource>(); b.voice.spatialBlend = 1; b.voice.minDistance = 4; b.voice.maxDistance = 40; }
        nextVoice = Time.time + clip.length + rnd(25, 50);
        b.voice.PlayOneShot(clip, Mathf.Clamp01(Settings.fx * Settings.master * 5));
    }

    Helper MakeHelper(Worker w)
    {
        bool miner = w.c == "miner", herb = w.c == "botanist", dig = w.c == "finder"; var g = wld.Person(miner || dig ? wld.linen : herb ? wld.apron : wld.plaidGreen, miner ? "helmet" : "beanie");
        var b = new Helper { g = g, w = w };
        int li = 0, ai = 0;
        foreach (Transform c in g)
        {
            if (c.name != "g") continue;
            if (Mathf.Abs(c.localPosition.y - .92f) < .01f && li < 2) b.legs[li++] = c;
            else if (Mathf.Abs(c.localPosition.y - 1.43f) < .01f && ai < 2) b.arms[ai++] = c;
        }
        vil.ToolIn(b.arms[1], miner ? "pick" : herb ? "sickle" : dig ? "shovel" : "axe");
        // everything above the hips hangs off one group so they can bend over
        b.upper = Sc.Group(0, .92f, 0, g);
        var up = new List<Transform>(); foreach (Transform c in g) if (c != b.upper && c != b.legs[0] && c != b.legs[1]) up.Add(c);
        foreach (var c in up) { var q = c.localPosition; c.SetParent(b.upper, false); c.localPosition = q - new Vector3(0, .92f, 0); }
        MakeBag(b, herb);
        b.x = rnd(-4, 4); b.z = 3; g.At(b.x, 0, b.z);
        helpers.Add(b); liveOf[w] = b; return b;
    }
    void KillHelper(Helper b) { if (b.fly != null) Destroy(b.fly.gameObject); Destroy(b.g.gameObject); helpers.Remove(b); liveOf.Remove(b.w); }

    // ---------- backpacks: every load takes one slot, and so does a gem
    static int CarryCap() { return 2 + 3 * S.up["carry"]; }
    void MakeBag(Helper b, bool herb)
    {
        var lt = M.Std(herb ? 0x8a6a3a : b.w.c == "miner" ? 0x5a5048 : 0x7a4a28, rough: .9f); var rim = M.Std(0x3a2616, rough: .8f);
        var u = b.upper;
        if (!herb)
        {
            var p = b.bag = Sc.Group(0, .3f, -.3f, u);
            Sc.Box(.4f, .05f, .26f, rim, 0, -.2f, 0, p);
            foreach (var s in new[] { -1, 1 }) { Sc.Box(.04f, .4f, .26f, lt, s * .2f, 0, 0, p); Sc.Box(.06f, .46f, .03f, rim, s * .14f, .05f, .14f, p); Sc.Box(.42f, .34f, .035f, lt, 0, -.03f, s * .125f, p); }
            Sc.Box(.22f, .14f, .09f, rim, 0, -.08f, -.17f, p);
            b.gemSpot = Sc.Group(0, .01f, -.17f, p);
        }
        else
        {
            var p = b.bag = Sc.Group(.3f, .02f, -.04f, u);
            Sc.Ball(.13f, lt, 0, 0, 0, p, .9f, 1, 1); Sc.Mesh(Geo.Torus(.085f, .02f, 8, 20), rim, p).At(0, .11f, 0).Rot(Mathf.PI / 2, 0, 0); Sc.Ball(.05f, rim, .09f, -.03f, .05f, p);
            b.gemSpot = Sc.Group(.1f, .01f, .07f, p);
        }
        b.fill = Sc.Group(0, herb ? .1f : .14f, 0, b.bag);
    }
    Transform Piece(string item, Transform parent)
    {
        Transform m;
        if (IsLoot(item)) { m = wld.LootPiece(item); m.SetParent(parent, false); m.Sc1(.24f); return m; }
        if (item == "gem") { m = Sc.Mesh(Geo.Octahedron(.05f), wld.gemMat, parent); }
        else if (IsHerb(item)) { m = wld.HerbBundle(item); m.SetParent(parent, false); m.Sc1(.55f); }
        else if (ITEMS[item].ore) { m = Sc.Mesh(wld.chunk, FX.ItemMat(item), parent); m.Sc1(.75f); }
        else { m = Sc.Mesh(wld.logGeo, wld.logMat, parent); m.Sc1(.3f); }
        return m;
    }
    // the bag fills up visibly: more pieces the closer it is to full
    void FillBag(Helper b)
    {
        foreach (Transform c in b.fill) Destroy(c.gameObject); foreach (Transform c in b.gemSpot) Destroy(c.gameObject);
        if (b.load == null) return;
        var kinds = new List<string>(); foreach (var kv in b.load) if (kv.Key != "gem") kinds.Add(kv.Key);
        bool herb = b.w.c == "botanist", logs = b.w.c == "lumberjack";
        int n = kinds.Count == 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(9f * b.slots / CarryCap()), 1, 9);
        for (int i = 0; i < n; i++)
        {
            var m = Piece(kinds[i % kinds.Count], b.fill); int col = i % 3 - 1, row = i / 3;
            m.At(col * (herb ? .06f : .11f), row * (logs ? .09f : herb ? .05f : .08f), (row % 2 == 0 ? -.04f : .04f));
            if (logs) m.Rot(.15f * col, 0, Mathf.PI / 2 - .12f * col); else m.Rot(i, i * 2.3f, col * .4f);
        }
        for (int i = 0; i < Mathf.Min(3, State.Get(b.load, "gem")); i++) Piece("gem", b.gemSpot).At((i - 1) * .06f, 0, 0).Rot(0, i, 0);
    }

    // bend down, grab it, swing it over the shoulder into the bag
    const float PICK = .95f;
    void StartPick(Helper b, Node t, string item)
    {
        b.pick = PICK; b.fly = Piece(item, null); if (item != "gem") b.fly.Sc1(IsLoot(item) ? .55f : IsHerb(item) ? .9f : ITEMS[item].ore ? 1.1f : .6f);
        b.flyFrom = V(t.x, t.rock ? .5f : .3f, t.z); b.fly.localPosition = b.flyFrom; b.face = Mathf.Atan2(t.x - b.x, t.z - b.z);
    }
    void EndPick(Helper b) { b.pick = 0; if (b.fly != null) Destroy(b.fly.gameObject); b.fly = null; FillBag(b); }
    void PickTick(Helper b, float dt)
    {
        b.pick -= dt; if (b.pick <= 0) { EndPick(b); return; }
        float u = 1 - b.pick / PICK, f = Mathf.Sin(b.ry), c = Mathf.Cos(b.ry);
        Vector3 hand = V(b.x + f * .5f, .45f, b.z + c * .5f), over = V(b.x, 2.15f, b.z), bag = V(b.x - f * .3f, 1.35f, b.z - c * .3f);
        Vector3 p = u < .35f ? Vector3.Lerp(b.flyFrom, hand, u / .35f) : u < .7f ? Vector3.Lerp(hand, over, (u - .35f) / .35f) : Vector3.Lerp(over, bag, (u - .7f) / .3f);
        b.fly.localPosition = p; b.fly.Rot(u * 4, u * 7, 0);
    }
    static void Unload(Helper b) { b.load = null; b.slots = 0; b.extra = 0; b.haul = false; }

    public void Fire(Worker w)
    {
        if (liveOf.TryGetValue(w, out var b)) KillHelper(b);
        S.wk.Remove(w); HUD.Toast(w.n + " was let go.", 3); Sfx("step"); S.Save();
    }

    // where a worker should head next so it passes through the gates
    Vector2 Route(float x, float z, ref int via, float tx, float tz)
    {
        int sa = hypot(x, z) > 27 ? World.SectorOf(x, z) : -1, sb = hypot(tx, tz) > 27 ? World.SectorOf(tx, tz) : -1; if (sa == sb) return new Vector2(tx, tz);
        int g = sa >= 0 ? sa : sb; var inner = World.Polar(World.GateAngle(g), 25); var outer = World.Polar(World.GateAngle(g), 29.5f);
        var first = sa >= 0 ? outer : inner; var then = sa >= 0 ? inner : outer; int tagV = g + (sa >= 0 ? 100 : 0);
        if (hypot(x - first.x, z - first.y) < 1) via = tagV;
        return via == tagV ? then : first;
    }

    public void Hire(string c)
    {
        long k = Rules.HireCost(); if (S.wk.Count >= Rules.Beds()) { HUD.Toast(S.houses > 0 ? "No free bed. Build another house first." : "Build a house first: every worker needs a bed.", 3); Sfx("deny"); return; } if (S.wk.Count >= WMAX || S.coins < k) { Sfx("deny"); return; }
        S.coins -= k; var w = Rules.MkW(c, Mathf.Min(S.lv[Data.RealmOf(c)], Data.Count(Data.RealmOf(c)) - 1)); S.wk.Add(w); HUD.Toast(w.n + " joined as a " + Data.ClsName(c) + "!", 3); Sfx("buy"); S.Save();
    }

    void CrewTick(float dt)
    {
        // workers not in this realm earn in the background, the ones here walk and work
        {
            int N = S.wk.Count; float bf = Mathf.Min(1, Rules.Beds() / (float)Mathf.Max(1, N)), inc = 0;
            foreach (var w in S.wk)
            {
                if (Rules.Wrl(w) == realm) continue; int ri = Mathf.Min(w.d, S.lv[Rules.Wrl(w)]); w.d = ri; w.en = Mathf.Min(100, w.en + dt * 3);
                w.st = "Working the " + (w.c == "finder" ? "Lost Isles" : w.c == "miner" ? "Mine" : w.c == "botanist" ? "Herb Wilds" : "Forest") + " while you are away"; { float wr = Rules.WkRate(w, ri, bf); inc += wr; w.earned += wr * dt; } w.AddPx(ri, dt * .05f * (w.tr == 2 ? 1.5f : 1));
            }
            passAcc += inc * dt; if (passAcc >= 1) { int c = Mathf.FloorToInt(passAcc); passAcc -= c; Earn(c); }
        }
        foreach (var w in S.wk) if (!liveOf.ContainsKey(w)) MakeHelper(w);
        foreach (var b in helpers.ToArray()) if (!S.wk.Contains(b.w)) KillHelper(b);
        foreach (var b in helpers) b.g.Vis(realm == Rules.Wrl(b.w) && !(b.rest != null && b.rest.hid));
        foreach (var b in helpers) if (b.pick > 0 && realm != Rules.Wrl(b.w)) EndPick(b);
        foreach (var b in helpers) Speak(b, dt);
        float quick = (1 + S.up["train"] * .2f + S.pk["meals"] * .08f) * (1 + Rules.Pot("p_morale", .05f)) * (1 + Rules.Ab("crew")) * (S.pet == "cat" ? 1.05f : 1);
        if (realm != "base" && realm != "hunt")
        {
            var nodes = wld.NodesOf(realm); string want = Data.ClassOf(realm);
            foreach (var b in helpers)
            {
                var w = b.w; if (w.c != want) continue;
                int ri = Mathf.Min(w.d, Mathf.Min(S.lv[realm], Cnt() - 1)); w.d = ri; int prof = Rules.ProfLv(w, ri); string dn = DIST[Off() + ri].n;
                void Go(float tx, float tz, bool direct = false)
                {
                    var to = direct ? new Vector2(tx, tz) : Route(b.x, b.z, ref b.via, tx, tz); float dx = to.x - b.x, dz = to.y - b.z, d = hypot(dx, dz); if (d == 0) d = 1;
                    float m = Mathf.Min(2.4f * quick * (1 + Rules.BonusHelp(w)) * (1 + .04f * (w.spd - 1)) * (w.tr == 3 ? 1.2f : 1) * dt, d);
                    b.x += dx / d * m; b.z += dz / d * m; b.move = 1; b.face = Mathf.Atan2(dx, dz);
                }
                b.move = 0;
                if (b.pick > 0) { w.st = "Packing the bag"; PickTick(b, dt); continue; }
                bool waiting = bs != null && bs.state == "up" && bs.d == Off() + ri; // they only flee while a guardian has really been called in their district
                if (b.load != null && (b.slots >= CarryCap() || w.en <= 0 || waiting)) b.haul = true;
                if (b.rest != null)
                {
                    var r = b.rest;
                    if (r.phase == "walk") { w.st = "Heading to rest"; Go(1.5f, 2.5f); if (hypot(b.x - 1.5f, b.z - 2.5f) < 1.4f) { r.phase = r.bed ? "sleep" : "sit"; r.hid = r.bed; } }
                    else
                    {
                        w.en = Mathf.Min(100, w.en + dt * (r.bed ? 100 / 14f * (1 + S.hc * .3f + Rules.RoofB(3) + S.pk["night"] * .1f) : 100 / 45f) * (w.tr == 0 ? 1.5f : 1)); w.st = r.bed ? "Sleeping at home" : "Catching its breath (no free bed)";
                        if (w.en >= 100) { w.bed = false; b.rest = null; b.x = 1.5f; b.z = 2.5f; }
                    }
                    continue;
                }
                if (b.haul && b.load != null)
                {
                    w.st = "Hauling to the depot"; Go(0, 0);
                    if (hypot(b.x, b.z) < 4) { long hc = Rules.Pay(b.load, b.extra); Earn(hc); w.earned += hc; foreach (var kv in b.load) S.mat[kv.Key] = State.Get(S.mat, kv.Key) + kv.Value; vil.Deliver(b.load, new Vector2(b.x, b.z)); Unload(b); FillBag(b); }
                }
                else
                {
                    if (waiting) { w.st = "Afraid of the guardian, waiting it out"; b.goal = null; if (hypot(b.x - 2, b.z - 3) > 1.5f) Go(2, 3); continue; }
                    if (w.en <= 0) { int used = S.wk.FindAll(x => x.bed).Count; bool bed = used < Rules.Beds(); if (bed) w.bed = true; b.rest = new Helper.Rest { phase = "walk", bed = bed }; b.goal = null; continue; }
                    if (b.goal == null || b.goal.state != "up" || b.goal.d != Off() + ri)
                    {
                        Node best = null; float bd = 1e9f;
                        foreach (var t in nodes) if (t.state == "up" && t.d == Off() + ri && !t.big && !Blocked(t) && !helpers.Exists(o => o != b && o.goal == t)) { float d = hypot(t.x - b.x, t.z - b.z); if (d < bd) { bd = d; best = t; } }
                        b.goal = best;
                    }
                    var tg = b.goal;
                    // nothing left nearby: take what is in the bag home
                    if (b.load != null && (tg == null || hypot(tg.x - b.x, tg.z - b.z) > 17)) { b.haul = true; continue; }
                    if (tg == null) { w.st = "Waiting for " + (realm == "isle" ? "treasure" : realm == "mine" ? "rocks" : realm == "herb" ? "herbs" : "trees") + " to return in " + dn; if (hypot(b.x, b.z) > 6) Go(2, 3); continue; }
                    if (hypot(tg.x - b.x, tg.z - b.z) > (tg.rock ? 1.45f : 1.15f)) { w.st = "Walking to " + dn; Go(tg.x, tg.z); }
                    else
                    {
                        if (tg.dig && !tg.found) { tg.found = true; wld.ShowDig(tg); }
                        w.st = (tg.dig ? "Digging in " : tg.rock ? "Mining in " : tg.herb ? "Gathering in " : "Chopping in ") + dn; b.face = Mathf.Atan2(tg.x - b.x, tg.z - b.z);
                        w.en -= dt * 100 / Rules.WorkSeconds(w); b.work += dt * quick * (1 + .1f * (w.str - 1)) * (1 + .07f * prof) * (w.en < 20 ? .6f : 1);
                        if ((b.tap += dt) > .9f)
                        {
                            b.tap = 0;
                            if (tg.dig) { fx.Dust(tg.x, .2f, tg.z, 3, DIST[tg.d].col, .5f, .3f); fx.Burst(tg.x, .2f, tg.z, wld.SandMat(tg.d), 5, 2); }
                            else if (tg.rock) { tg.sqV += 1.4f; fx.Shards(tg.x, .9f, tg.z, tg.mat, 2, 2, .03f, .08f); }
                            else
                            {
                                float dx = tg.x - b.x, dz = tg.z - b.z, l = hypot(dx, dz); if (l == 0) l = 1;
                                tg.axis = Quaternion.AngleAxis(-tg.rotY * Mathf.Rad2Deg, Vector3.up) * V(dz / l, 0, -dx / l); tg.bendV += .5f; fx.Burst(tg.x - dx / l * .3f, 1.1f, tg.z - dz / l * .3f, fx.chipMat, 5, 2);
                            }
                        }
                        if (b.work > (2 + Mathf.Min(tg.max, 60) * .4f) * (tg.dig ? 1.8f : 1)) // finding it takes a while
                        {
                            b.work = 0; var K = tg.Kd; if (b.load == null) b.load = new Dictionary<string, int>();
                            b.load[K.item] = State.Get(b.load, K.item) + K.drops; b.slots++;
                            b.extra += ITEMS[K.item].v * K.drops * (DIST[tg.d].val * (float)Rules.CrewMul() * (1 + .06f * prof) * (1 + .04f * (w.str - 1)) - 1);
                            if (b.slots < CarryCap() && Random.value < .06f) { b.load["gem"] = State.Get(b.load, "gem") + 1; b.slots++; }
                            StartPick(b, tg, K.item);
                            if (tg.dig) DigOut(tg, false, true); else if (tg.herb) HerbCut(tg, false, true); else if (tg.rock) Shatter(tg, false, true); else { Fell(tg); tg.carried = true; }
                            int was = prof; w.AddPx(ri, w.tr == 2 ? 1.5f : 1); w.tot += 1;
                            if (Rules.ProfLv(w, ri) > was) { HUD.Toast(w.n + " reached proficiency " + Rules.ProfLv(w, ri) + " in " + dn, 4); Sfx("power"); }
                        }
                    }
                }
            }
        }
        // walk cycle, tool swing and the sitting pose
        foreach (var b in helpers)
        {
            float turn = Mathf.Atan2(Mathf.Sin(b.face - b.ry), Mathf.Cos(b.face - b.ry)); b.ry += turn * ease(9, dt);
            b.gait += (b.move - b.gait) * ease(8, dt); float wv = Mathf.Sin(clock * 9) * .6f * b.gait; bool working = !b.haul && b.pick <= 0 && b.goal != null && b.goal.state == "up" && b.move == 0;
            float l0 = wv, l1 = -wv, a0 = -wv * .8f, a1 = working ? -1.25f + Mathf.Sin(clock * 7) * .85f : wv * .8f, y = Mathf.Abs(wv) * .04f;
            if (b.rest != null && b.rest.phase == "sit") { l0 = l1 = -1.35f; a1 = 0; y = -.32f; }
            float lean = b.gait * .08f, az = .08f, az0 = -.08f;
            if (working && b.w.c == "botanist")
            { // stoop, steady the plant with the free hand, then hook the sickle round the stem and pull it in with one clean cut
                float u = Mathf.Clamp01(b.tap / .9f), reach = u < .45f ? Mathf.SmoothStep(0, 1, u / .45f) : 1, cut = u < .45f ? 0 : u < .75f ? Mathf.SmoothStep(0, 1, (u - .45f) / .3f) : 1 - Mathf.SmoothStep(0, 1, (u - .75f) / .25f);
                lean = .5f + .08f * reach; a1 = Mathf.Lerp(-.7f, -1.3f, reach) + cut * .2f; az = Mathf.Lerp(.05f, -.12f, reach) - cut * .4f; a0 = -.9f - reach * .15f; az0 = -.12f; y = -.04f * reach;
            }
            else if (working && b.w.c == "lumberjack")
            { // one-handed axe chop: swing it high over the shoulder, then bring it down on the trunk as the chips fly
                float u = Mathf.Clamp01(b.tap / .9f), up = u < .7f ? Mathf.SmoothStep(0, 1, u / .7f) : 1 - Mathf.Pow((u - .7f) / .3f, 2);
                a1 = Mathf.Lerp(-.5f, -2.9f, up); a0 = -.5f - up * .35f; az = .05f; az0 = -.12f; lean = Mathf.Lerp(.5f, -.08f, up); y = -.02f * (1 - up);
            }
            else if (working && b.w.c == "finder")
            { // both hands on the shovel: push it into the sand, then throw a load over the side
                float u = Mathf.Clamp01(b.tap / .9f), lift = u < .55f ? Mathf.SmoothStep(0, 1, u / .55f) : 1 - Mathf.SmoothStep(0, 1, (u - .55f) / .45f);
                a1 = Mathf.Lerp(-.35f, -1.25f, lift); a0 = a1 - .25f; az = -.12f; az0 = .28f; lean = Mathf.Lerp(.75f, .25f, lift); y = -.06f * (1 - lift);
            }
            else if (working && b.w.c == "miner")
            { // two-handed pickaxe swing: heave it up, then strike as the shards fly (when tap wraps)
                float u = Mathf.Clamp01(b.tap / .9f), up = u < .7f ? Mathf.SmoothStep(0, 1, u / .7f) : 1 - Mathf.Pow((u - .7f) / .3f, 2);
                a1 = Mathf.Lerp(-.4f, -2.6f, up); a0 = a1 * .9f; az = -.1f; az0 = .25f; lean = Mathf.Lerp(.45f, -.05f, up);
            }
            if (b.pick > 0)
            {
                float u = 1 - b.pick / PICK, bend = Mathf.Sin(Mathf.Clamp01(u / .6f) * Mathf.PI);
                lean = bend * .8f; y = -.14f * bend; l0 = .35f * bend; l1 = -.25f * bend;
                a0 = u < .35f ? -1.5f * (u / .35f) : u < .75f ? Mathf.Lerp(-1.5f, -3.3f, (u - .35f) / .4f) : Mathf.Lerp(-3.3f, 0, (u - .75f) / .25f); a1 = a0 * .5f; az0 = .12f;
            }
            b.upper.Rot(lean, 0, 0);
            b.legs[0].Rot(l0, 0, 0); b.legs[1].Rot(l1, 0, 0); b.arms[0].Rot(a0, 0, az0); b.arms[1].Rot(a1, 0, az);
            b.g.At(b.x, y, b.z); b.g.RotY(b.ry);
        }
    }
    void CrewReset()
    {
        foreach (var b in helpers) { if (b.pick > 0) EndPick(b); Unload(b); FillBag(b); b.goal = null; b.rest = null; b.w.bed = false; b.x = rnd(-3, 3); b.z = rnd(3, 6); b.via = -1; }
    }

}
