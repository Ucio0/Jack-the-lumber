using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// The crew and the companions from update() in index.html: workers that walk through the gates to
// their district, chop or mine, haul loads to the depot and go home to rest; plus the dog, cat and boar.
public partial class Game
{
    // ================= crew
    public class Helper
    {
        public Transform g, cargo; public Transform[] legs = new Transform[2], arms = new Transform[2]; public Worker w; public Label tag; public string tagN;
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
        bool miner = w.c == "miner", herb = w.c == "botanist"; var g = wld.Person(miner ? wld.linen : herb ? wld.apron : wld.plaidGreen, miner ? "helmet" : "beanie");
        var b = new Helper { g = g, w = w };
        int li = 0, ai = 0;
        foreach (Transform c in g)
        {
            if (c.name != "g") continue;
            if (Mathf.Abs(c.localPosition.y - .92f) < .01f && li < 2) b.legs[li++] = c;
            else if (Mathf.Abs(c.localPosition.y - 1.43f) < .01f && ai < 2) b.arms[ai++] = c;
        }
        vil.ToolIn(b.arms[1], miner ? "pick" : herb ? "sickle" : "axe");
        if (miner) { b.cargo = Sc.Mesh(wld.chunk, wld.rockMats[0], g); b.cargo.At(0, 1.3f, -.3f); b.cargo.Sc1(1.6f); }
        else { b.cargo = Sc.Mesh(wld.logGeo, wld.logMat, g); b.cargo.At(-.26f, 1.58f, 0); b.cargo.RotY(Mathf.PI / 2); }
        b.cargo.Vis(false);
        b.x = rnd(-4, 4); b.z = 3; g.At(b.x, 0, b.z);
        b.tag = Label.Make(w.n, g, V(0, 2.15f, 0), .26f);
        helpers.Add(b); liveOf[w] = b; return b;
    }
    void TagTick(Helper b) { if (b.tagN == b.w.n) return; b.tagN = b.w.n; b.tag.Set(b.w.n, Painter.Hex(b.w.c == "miner" ? "#ffd9a0" : b.w.c == "botanist" ? "#e0c8ff" : "#c8f0b0")); }
    void KillHelper(Helper b) { Label.all.Remove(b.tag); Destroy(b.tag.gameObject); Destroy(b.g.gameObject); helpers.Remove(b); liveOf.Remove(b.w); }

    // where a worker should head next so it passes through the gates
    Vector2 Route(Helper b, float tx, float tz)
    {
        int sa = hypot(b.x, b.z) > 27 ? World.SectorOf(b.x, b.z) : -1, sb = hypot(tx, tz) > 27 ? World.SectorOf(tx, tz) : -1; if (sa == sb) return new Vector2(tx, tz);
        int g = sa >= 0 ? sa : sb; var inner = World.Polar(World.GateAngle(g), 25); var outer = World.Polar(World.GateAngle(g), 29.5f);
        var first = sa >= 0 ? outer : inner; var then = sa >= 0 ? inner : outer; int tagV = g + (sa >= 0 ? 100 : 0);
        if (hypot(b.x - first.x, b.z - first.y) < 1) b.via = tagV;
        return b.via == tagV ? then : first;
    }

    public void Hire(string c)
    {
        long k = Rules.HireCost(); if (S.wk.Count >= WMAX || S.coins < k) { Sfx("deny"); return; }
        S.coins -= k; var w = Rules.MkW(c, Mathf.Min(S.lv[c == "miner" ? "mine" : c == "botanist" ? "herb" : "wood"], (c == "botanist" ? NH : NR) - 1)); S.wk.Add(w); HUD.Toast(w.n + " joined as a " + c + "!", 3); Sfx("buy"); S.Save();
    }

    void CrewTick(float dt)
    {
        // workers not in this realm earn in the background, the ones here walk and work
        {
            int N = S.wk.Count; float bf = Mathf.Min(1, Rules.Beds() / (float)Mathf.Max(1, N)), inc = 0;
            foreach (var w in S.wk)
            {
                if (Rules.Wrl(w) == realm) continue; int ri = Mathf.Min(w.d, S.lv[Rules.Wrl(w)]); w.d = ri; w.en = Mathf.Min(100, w.en + dt * 3);
                w.st = "Working the " + (w.c == "miner" ? "Mine" : w.c == "botanist" ? "Herb Wilds" : "Forest") + " while you are away"; inc += Rules.WkRate(w, ri, bf); w.AddPx(ri, dt * .05f * (w.tr == 2 ? 1.5f : 1));
            }
            passAcc += inc * dt; if (passAcc >= 1) { int c = Mathf.FloorToInt(passAcc); passAcc -= c; Earn(c); }
        }
        foreach (var w in S.wk) if (!liveOf.ContainsKey(w)) MakeHelper(w);
        foreach (var b in helpers.ToArray()) if (!S.wk.Contains(b.w)) KillHelper(b);
        foreach (var b in helpers) b.g.Vis(realm == Rules.Wrl(b.w) && !(b.rest != null && b.rest.hid));
        foreach (var b in helpers) Speak(b, dt);
        float quick = (1 + S.up["train"] * .2f + S.pk["meals"] * .08f) * (1 + Rules.Ab("crew")) * (S.pet == "cat" ? 1.05f : 1);
        if (realm != "base")
        {
            var nodes = realm == "wood" ? wld.trees : realm == "herb" ? wld.herbs : wld.rocks; string want = Data.ClassOf(realm);
            foreach (var b in helpers)
            {
                var w = b.w; if (w.c != want) continue;
                int ri = Mathf.Min(w.d, Mathf.Min(S.lv[realm], Cnt() - 1)); w.d = ri; int prof = Rules.ProfLv(w, ri); string dn = DIST[Off() + ri].n;
                void Go(float tx, float tz, bool direct = false)
                {
                    var to = direct ? new Vector2(tx, tz) : Route(b, tx, tz); float dx = to.x - b.x, dz = to.y - b.z, d = hypot(dx, dz); if (d == 0) d = 1;
                    float m = Mathf.Min(2.4f * quick * (1 + Rules.BonusHelp(w)) * (1 + .04f * (w.spd - 1)) * (w.tr == 3 ? 1.2f : 1) * dt, d);
                    b.x += dx / d * m; b.z += dz / d * m; b.move = 1; b.face = Mathf.Atan2(dx, dz);
                }
                b.move = 0; b.cargo.Vis(b.load != null);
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
                if (b.load != null)
                {
                    w.st = "Hauling to the depot"; Go(0, 0);
                    if (hypot(b.x, b.z) < 4) { Earn(Rules.Pay(b.load, b.extra)); foreach (var kv in b.load) S.mat[kv.Key] = State.Get(S.mat, kv.Key) + kv.Value; vil.Deliver(b.load, new Vector2(b.x, b.z)); b.load = null; }
                }
                else
                {
                    if (ri == S.level && S.level < Cnt() && S.prog >= DIST[Off() + ri].goal - 1) { w.st = "Afraid of the guardian, waiting it out"; b.goal = null; if (hypot(b.x - 2, b.z - 3) > 1.5f) Go(2, 3); continue; }
                    if (w.en <= 0) { int used = S.wk.FindAll(x => x.bed).Count; bool bed = used < Rules.Beds(); if (bed) w.bed = true; b.rest = new Helper.Rest { phase = "walk", bed = bed }; b.goal = null; continue; }
                    if (b.goal == null || b.goal.state != "up" || b.goal.d != Off() + ri)
                    {
                        Node best = null; float bd = 1e9f;
                        foreach (var t in nodes) if (t.state == "up" && t.d == Off() + ri && !Blocked(t)) { float d = hypot(t.x - b.x, t.z - b.z); if (d < bd) { bd = d; best = t; } }
                        b.goal = best;
                    }
                    var tg = b.goal;
                    if (tg == null) { w.st = "Waiting for " + (realm == "mine" ? "rocks" : realm == "herb" ? "herbs" : "trees") + " to return in " + dn; if (hypot(b.x, b.z) > 6) Go(2, 3); continue; }
                    if (hypot(tg.x - b.x, tg.z - b.z) > (tg.rock ? 1.45f : 1.15f)) { w.st = "Walking to " + dn; Go(tg.x, tg.z); }
                    else
                    {
                        w.st = (tg.rock ? "Mining in " : tg.herb ? "Gathering in " : "Chopping in ") + dn; b.face = Mathf.Atan2(tg.x - b.x, tg.z - b.z);
                        w.en -= dt * 100 / Rules.WorkSeconds(w); b.work += dt * quick * (1 + .1f * (w.str - 1)) * (1 + .07f * prof) * (w.en < 20 ? .6f : 1);
                        if ((b.tap += dt) > .9f)
                        {
                            b.tap = 0;
                            if (tg.rock) { tg.sqV += 1.4f; fx.Shards(tg.x, .9f, tg.z, tg.mat, 2, 2, .03f, .08f); }
                            else
                            {
                                float dx = tg.x - b.x, dz = tg.z - b.z, l = hypot(dx, dz); if (l == 0) l = 1;
                                tg.axis = Quaternion.AngleAxis(-tg.rotY * Mathf.Rad2Deg, Vector3.up) * V(dz / l, 0, -dx / l); tg.bendV += .5f; fx.Burst(tg.x - dx / l * .3f, 1.1f, tg.z - dz / l * .3f, fx.chipMat, 5, 2);
                            }
                        }
                        if (b.work > 2 + Mathf.Min(tg.max, 60) * .4f)
                        {
                            b.work = 0; var K = tg.Kd; b.load = new Dictionary<string, int> { { K.item, K.drops } };
                            b.extra = ITEMS[K.item].v * K.drops * (DIST[tg.d].val * (1 + .06f * prof) * (1 + .04f * (w.str - 1)) - 1);
                            if (tg.herb) HerbCut(tg, false, true); else if (tg.rock) Shatter(tg, false, true); else { Fell(tg); tg.carried = true; }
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
            TagTick(b);
            float turn = Mathf.Atan2(Mathf.Sin(b.face - b.ry), Mathf.Cos(b.face - b.ry)); b.ry += turn * ease(9, dt);
            b.gait += (b.move - b.gait) * ease(8, dt); float wv = Mathf.Sin(clock * 9) * .6f * b.gait; bool working = b.load == null && b.goal != null && b.goal.state == "up" && b.move == 0;
            float l0 = wv, l1 = -wv, a0 = -wv * .8f, a1 = working ? -1.25f + Mathf.Sin(clock * 7) * .85f : wv * .8f, y = Mathf.Abs(wv) * .04f;
            if (b.rest != null && b.rest.phase == "sit") { l0 = l1 = -1.35f; a1 = 0; y = -.32f; }
            b.legs[0].Rot(l0, 0, 0); b.legs[1].Rot(l1, 0, 0); b.arms[0].Rot(a0, 0, -.08f); b.arms[1].Rot(a1, 0, .08f);
            b.g.At(b.x, y, b.z); b.g.RotY(b.ry);
        }
    }
    void CrewReset()
    {
        foreach (var b in helpers) { b.goal = null; b.load = null; b.rest = null; b.w.bed = false; b.x = rnd(-3, 3); b.z = rnd(3, 6); b.via = -1; }
    }

    // ================= companions
    public class PetBody { public Transform g, bd, hd, tl; public List<Transform> legs = new List<Transform>(), ears = new List<Transform>(); public float x, z, ph, vy, y, yaw, ry; }
    PetBody pet; string petKind, petBusyK; float petT = 4, petHappy, petRam, petLunge; int petMoving; Node petTarget; Vector2 petGoal; Transform petStk, petStkW;
    public bool PetNear { get { return pet != null && hypot(pet.x - me.x, pet.z - me.z) < 3.4f && !menu; } }

    PetBody MkPet(string k)
    {
        var p = new PetBody(); p.g = Sc.Group(); p.bd = Sc.Group(0, 0, 0, p.g);
        int[] cols = k == "dog" ? new[] { 0xd9a05b, 0xf3dcb0, 0x8a5a2b } : k == "cat" ? new[] { 0xb9bdc6, 0xe9d9d0, 0x6d727c } : new[] { 0x6b4a36, 0xc99a86, 0x3b2a20 };
        var m = new[] { M.Std(cols[0], rough: .9f), M.Std(cols[1], rough: .9f), M.Std(cols[2], rough: .9f) }; var dk = M.Std(0x140d0a, rough: .35f); var wh = M.Basic(Color.white);
        Transform Sp(float r, Material mt, float x, float y, float z, float sx, float sy, float sz, Transform par) { var o = Sc.Mesh(Geo.Sphere(r, 14, 10), mt, par); o.At(x, y, z); o.Sc3(sx, sy, sz); return o; }
        Transform Bx(float w, float h, float d, Material mt, float x, float y, float z, Transform par) { return Sc.Box(w, h, d, mt, x, y, z, par); }
        float sc = k == "boar" ? 1.25f : k == "cat" ? .85f : 1;
        Sp(.3f, m[0], 0, .44f, 0, 1, .88f, 1.4f, p.bd); Sp(.22f, m[1], 0, .36f, .06f, .95f, .7f, 1.2f, p.bd);
        p.hd = Sc.Group(0, .66f, .44f, p.bd); Sp(.25f, m[0], 0, 0, 0, 1, .95f, .95f, p.hd);
        foreach (var sd in new[] { -1, 1 }) { Sp(.052f, dk, sd * .1f, .05f, .2f, 1, 1.1f, .7f, p.hd); Sp(.018f, wh, sd * .1f + .015f, .075f, .235f, 1, 1, 1, p.hd); }
        if (k == "dog")
        {
            Sp(.11f, m[1], 0, -.07f, .21f, 1, .8f, 1.1f, p.hd); Sp(.04f, dk, 0, -.03f, .31f, 1, .8f, 1, p.hd);
            foreach (var sd in new[] { -1, 1 }) { var e = Bx(.09f, .22f, .07f, m[2], sd * .2f, 0, -.02f, p.hd); e.Rot(0, 0, sd * .35f); p.ears.Add(e); }
        }
        else if (k == "cat")
        {
            Sp(.07f, m[1], 0, -.06f, .22f, 1.2f, .8f, .9f, p.hd); Sp(.028f, M.Std(0xf2a7b5), 0, -.03f, .29f, 1, .8f, 1, p.hd);
            foreach (var sd in new[] { -1, 1 }) { var e = Sc.Mesh(Geo.Cone(.085f, .18f, 4), m[0], p.hd); e.At(sd * .14f, .21f, 0); e.Rot(0, 0, -sd * .18f); p.ears.Add(e); }
            for (int i = 0; i < 3; i++) Bx(.34f, .03f, .07f, m[2], 0, .42f + i * .07f, -.06f - i * .08f, p.bd);
        }
        else
        {
            var sn = Sc.Mesh(Geo.Cylinder(.1f, .12f, .17f, 12), m[1], p.hd); sn.Rot(Mathf.PI / 2, 0, 0); sn.At(0, -.06f, .27f);
            foreach (var sd in new[] { -1, 1 })
            {
                Sp(.018f, dk, sd * .04f, -.06f, .36f, 1, 1, 1, p.hd); Bx(.03f, .09f, .03f, wh, sd * .09f, -.12f, .28f, p.hd).Rot(0, 0, sd * .3f);
                var e = Bx(.09f, .1f, .04f, m[2], sd * .17f, .15f, -.03f, p.hd); e.Rot(0, 0, -sd * .4f); p.ears.Add(e);
            }
            Bx(.07f, .07f, .5f, m[2], 0, .76f, 0, p.bd);
        }
        foreach (var (x, z) in new[] { (-.15f, .22f), (.15f, .22f), (-.15f, -.22f), (.15f, -.22f) })
        {
            var l = Sc.Group(x, .24f, z, p.bd); Bx(.1f, .24f, .1f, m[k == "boar" ? 2 : 0], 0, -.12f, 0, l); Bx(.11f, .05f, .13f, m[1], 0, -.23f, .02f, l); p.legs.Add(l);
        }
        p.tl = Sc.Group(0, .55f, -.42f, p.bd);
        if (k == "cat") Bx(.05f, .05f, .5f, m[0], 0, .2f, -.1f, p.tl).Rot(.9f, 0, 0);
        else if (k == "dog") Bx(.06f, .06f, .3f, m[0], 0, .12f, -.05f, p.tl).Rot(.8f, 0, 0);
        else Sp(.05f, m[0], 0, .04f, -.04f, 1, 1, 1, p.tl);
        p.g.Sc1(sc); p.x = me.x + 1.8f; p.z = me.z + 1.8f; return p;
    }
    int petRow; public static string petFlew; // pets in a row while still in the air; 30 earns that animal its wings
    public void PetIt()
    {
        if (pet == null || menu || hypot(pet.x - me.x, pet.z - me.z) > 3.4f) return;
        petRow = pet.y > 0 || pet.vy > 0 ? petRow + 1 : 1;
        petHappy = 45; S.pt++; pet.vy = 3; petLunge = 0;
        if (petRow == 30) { petFlew = petKind; CheckAch(); petFlew = null; }
        for (int i = 0; i < 3; i++) HUD.Floater("♥", Painter.Hex("#ff7a9a"), HUD.vw / 2 + rnd(-60, 60), HUD.vh * .5f + rnd(-20, 20), rnd(22, 34), -90, 1200, rnd(-20, 20));
        Sfx("collect"); if (S.pt % 10 == 1) HUD.Toast("Happy " + PETS[petKind].n.ToLower() + "! It works faster for a while.", 3); S.Save();
    }
    float PetMove(float tx, float tz, float sp, float dt)
    {
        float dx = tx - pet.x, dz = tz - pet.z, d = hypot(dx, dz);
        if (d > .05f) { float st = Mathf.Min(d, sp * dt); pet.x += dx / d * st; pet.z += dz / d * st; pet.yaw = Mathf.Atan2(dx, dz); petMoving = 1; }
        return d;
    }
    void PetFace(float tx, float tz) { pet.yaw = Mathf.Atan2(tx - pet.x, tz - pet.z); }
    void PetDrop() { petBusyK = null; if (petStk != null) petStk.Vis(false); if (petStkW != null) petStkW.Vis(false); }
    void PetTick(float dt)
    {
        string want = S.pet != null && PETS.ContainsKey(S.pet) ? S.pet : null;
        if (want != petKind) { PetDrop(); if (pet != null) { Destroy(pet.g.gameObject); pet = null; petStk = null; } petKind = want; petT = 3; if (want != null) pet = MkPet(want); }
        if (pet == null) return; petMoving = 0; float dm = hypot(pet.x - me.x, pet.z - me.z);
        if (dm > 40) { pet.x = me.x + 2; pet.z = me.z + 2; petBusyK = null; }
        if (menu) return;
        if (petHappy > 0) petHappy -= dt; petT -= dt;
        if (realm == "base" && petBusyK != null) PetDrop();
        if (petKind == "dog" && realm != "base")
        {
            if (petBusyK == null && petT <= 0)
            {
                float a = rnd(0, 6.28f), r = rnd(7, 16); petBusyK = "fetch"; petGoal = new Vector2(me.x + Mathf.Cos(a) * r, me.z + Mathf.Sin(a) * r);
                if (petStkW == null) petStkW = Sc.Mesh(Geo.Cylinder(.03f, .03f, .6f, 6), M.Std(0x7a5230)); petStkW.Vis(true); petStkW.Rot(0, rnd(0, 3), Mathf.PI / 2); petStkW.At(petGoal.x, .06f, petGoal.y);
            }
            if (petBusyK == "fetch")
            {
                if (PetMove(petGoal.x, petGoal.y, 9, dt) < .7f)
                {
                    petBusyK = "ret"; petStkW.Vis(false);
                    if (petStk == null) { petStk = Sc.Mesh(Geo.Cylinder(.03f, .03f, .5f, 6), M.Std(0x7a5230), pet.hd); petStk.Rot(0, 0, Mathf.PI / 2); petStk.At(0, -.1f, .28f); }
                    petStk.Vis(true);
                }
            }
            else if (petBusyK == "ret" && PetMove(1.6f, 1.6f, 9.5f, dt) < 1.3f)
            {
                int ri = Mathf.Max(0, (S.level == 0 ? 1 : S.level) - 1); int c = Mathf.RoundToInt(6 * (2 + 3 * ri) * Rules.Boost() * (petHappy > 0 ? 1.5f : 1)); Earn(c);
                HUD.Floater("Stick delivered +" + c, Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .28f, 22, -40, 1800); Sfx("sell");
                petStk.Vis(false); petBusyK = null; petT = petHappy > 0 ? 14 : 24; pet.vy = 3;
            }
        }
        if (petKind == "boar" && realm == "mine")
        {
            if (petBusyK == null && petT <= 0)
            {
                Node bt = null; float bd = 36;
                foreach (var t in wld.rocks) if (t.state == "up" && t.g.gameObject.activeSelf && Open(t.d) && !Blocked(t)) { float d = hypot(t.x - pet.x, t.z - pet.z); if (d < bd) { bd = d; bt = t; } }
                if (bt != null) { petBusyK = "ram"; petTarget = bt; petRam = 0; } else petT = 1.5f;
            }
            if (petBusyK == "ram")
            {
                var t = petTarget;
                if (t.state != "up" || !t.g.gameObject.activeSelf) { petBusyK = null; petT = .6f; }
                else
                {
                    float dx = t.x - pet.x, dz = t.z - pet.z, d = hypot(dx, dz), stand = 1.7f;
                    if (d > stand + .3f) PetMove(t.x - dx / d * stand, t.z - dz / d * stand, 8, dt);
                    else
                    {
                        PetFace(t.x, t.z); petRam -= dt;
                        if (petRam <= 0)
                        {
                            petRam = petHappy > 0 ? .8f : 1.2f; petLunge = .3f;
                            float dmg = .7f * (1 + S.up["pick"] * .8f) * (1 + Rules.Ab("dmg")) * (1 + Rules.GearDmg("mine")) * (1 + Rules.FgDmg("mine")); t.hp -= dmg;
                            float f0 = me.fovK, k0 = me.kick, s0 = me.stop; Sfx("pick"); Strike(t, false, pet.x, pet.z); me.fovK = f0; me.kick = k0; me.stop = s0;
                            if (t.hp <= 0) { Shatter(t); petBusyK = null; petT = .8f; }
                        }
                    }
                }
            }
        }
        if (petBusyK == null)
        {
            if (dm > 3.2f) PetMove(me.x, me.z, Mathf.Min(11, 2 + dm * 2), dt);
            else if (dm < 1.4f && dm > .01f) PetMove(pet.x + (pet.x - me.x), pet.z + (pet.z - me.z), 1.5f, dt);
            else if (petHappy > 40 || dm < 3.4f && petHappy > 0 && pet.vy > 0) PetFace(me.x, me.z);
        }
        // look and motion
        pet.ph += dt * (petMoving == 1 ? (petKind == "boar" ? 13 : 15) : 0); float sw = petMoving == 1 ? Mathf.Sin(pet.ph) * .7f : 0;
        for (int i = 0; i < pet.legs.Count; i++) pet.legs[i].Rot((i % 2 == 1 ? -sw : sw) * (i < 2 ? 1 : -1), 0, 0);
        if (pet.vy != 0 || pet.y > 0) { pet.vy -= 12 * dt; pet.y = Mathf.Max(0, pet.y + pet.vy * dt); if (pet.y == 0) pet.vy = 0; }
        float dy = pet.yaw - pet.ry; dy = Mathf.Atan2(Mathf.Sin(dy), Mathf.Cos(dy)); pet.ry += dy * Mathf.Min(1, dt * 10);
        petLunge = Mathf.Max(0, petLunge - dt); float lu = petLunge > 0 ? Mathf.Sin(petLunge / .3f * Mathf.PI) * .35f : 0;
        pet.g.At(pet.x + Mathf.Sin(pet.ry) * lu, pet.y + (petMoving == 1 ? Mathf.Abs(Mathf.Sin(pet.ph)) * .05f : 0), pet.z + Mathf.Cos(pet.ry) * lu); pet.g.RotY(pet.ry);
        float wag = Mathf.Sin(clock * (petHappy > 0 ? 22 : petBusyK != null ? 14 : 6)) * (petKind == "cat" ? .35f : .7f);
        pet.tl.Rot(0, wag, petKind == "cat" ? Mathf.Sin(clock * 2) * .2f : 0);
        pet.hd.Rot(petHappy > 0 ? -.15f : Mathf.Sin(clock * 1.3f) * .04f, 0, petHappy > 0 ? Mathf.Sin(clock * 5) * .12f : 0);
        pet.bd.localScale = new Vector3(1, 1 + Mathf.Sin(clock * (petHappy > 0 ? 9 : 2.4f)) * .015f, 1);
    }
}
