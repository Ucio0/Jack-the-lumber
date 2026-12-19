using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// Boss fights from index.html: when a district's quest is done its guardian awakens with a short
// cinematic, fights with melee slams, thrown cones or rocks, root spikes, minions and jumps, and has
// one district ability. Also the player's health, knock-outs and the corrupted last districts.
public partial class Game
{
    public class Boss : Node
    {
        public District D; public int di; public Material mat; public string name;
        public float sx, sz, r, hy, cd = 3, face, minionCd = 5, jumpCd = 7, walk, rm, dt, dp, shT = float.NaN, sh, hpL, stT = float.NaN, kT = float.NaN;
        public bool enraged, dead, cine; public List<Transform> arms = new List<Transform>(), eyes = new List<Transform>(); public float[] armX = new float[2];
        public Att att; public Abil ab; public List<Vector3> stk = new List<Vector3>();
    }
    public class Minion : Node { public float t, cd; }
    public class Att { public string type, phase = "wind"; public float t; public int n; public bool done; public Tele tele; public List<Tele> teles; public List<Vector2> pts; public Vector2 target, from; }
    public class Tele { public Transform m, f; public Material mm, fm; public float t, life; public bool kill; }
    class Shot { public Transform m; public Vector3 v; public bool rock; public float life, dmg, rx, rz; }
    class Spike { public Transform m; public float t; }
    class Bit { public Transform m; public float sx, sz, ex, ez, ey, t, dur, arc, sc, rx, ry; }
    public class Cine { public float t, dur = 3.4f, a0, acc, ttlT = -1; public bool w1, hit; public List<Node> near; public Vector3 camPos; public Quaternion camRot; }
    public class Abil { public string n, d; public float strikes, slow, dust, thorns, regen, pull, shield, knock, scorch; public int col; }

    public static Boss bs; public static Cine cine;
    public static readonly List<Minion> minions = new List<Minion>();
    readonly List<Shot> shots = new List<Shot>(); readonly List<Spike> spikes = new List<Spike>(); readonly List<Tele> teles = new List<Tele>(); readonly List<Bit> bits = new List<Bit>();
    public float slowT; float hintT, cjT, cfT; string lockKey = "";

    static Geo coneGeo, rockShot, spikeGeo; static Material coneMat, eyeMat, mawMat, glitchMat;
    void BossMats()
    {
        if (coneGeo != null) return;
        coneGeo = Geo.Icosahedron(.32f).Scale(.8f, 1.3f, .8f); rockShot = Geo.Dodecahedron(.65f); spikeGeo = Geo.Cone(.5f, 3.2f, 8).Translate(0, 1.6f, 0);
        coneMat = M.Std(0x8a5a2c, rough: .8f, emissive: 0x2a1004); eyeMat = M.Std(0xffd23f, emissive: 0xff5a10, emissiveIntensity: 2.2f); mawMat = M.Std(0x120a06);
        glitchMat = new Material(M.Sh("TT/Glitch"));
    }

    static readonly string[][] BNAME = { new[] { "Mutant Pine", "Mutant Oak", "Mutant Birch" }, new[] { "Stone Golem", "Coal Golem", "Iron Golem", "Crystal Golem" } };
    static Abil Ab(string n, string d, int col, float strikes = 0, float slow = 0, float dust = 0, float thorns = 0, float regen = 0, float pull = 0, float shield = 0, float knock = 0, float scorch = 0)
    { return new Abil { n = n, d = d, col = col, strikes = strikes, slow = slow, dust = dust, thorns = thorns, regen = regen, pull = pull, shield = shield, knock = knock, scorch = scorch }; }
    static readonly Abil[] ABIL_WOOD = {
        Ab("Needle rain","Pine needles rain down around you",0x7fbf5a,strikes:3.2f), Ab("Acorn barrage","Heavy acorns crash down often",0xb08a4a,strikes:2.2f), Ab("Birch mist","A cold mist slows you down",0xdfe8ff,slow:1),
        Ab("Spore cloud","Poisonous spores slow you and hurt over time",0x9acc4a,dust:3), Ab("Briar thorns","Hitting the guardian hurts you back",0x6a8a3a,thorns:9), Ab("Moonlit regrowth","The guardian slowly heals",0xbcd0ff,regen:.012f),
        Ab("Gravity roots","Roots drag you toward the guardian",0x8a5a3a,pull:4), Ab("Sulfur fumes","Choking fumes hurt you over time",0xcfc040,dust:4), Ab("Bark armor","Sometimes the guardian is invulnerable",0xa07a50,shield:14),
        Ab("Windstorm","Gusts blow you away from the guardian",0xcfe8ff,knock:6), Ab("Spirit drain","Heals itself and the air saps you",0xc8a0ff,regen:.01f,dust:2.5f), Ab("Wildfire","Burning near the guardian and fiery strikes",0xff7a2a,scorch:6,strikes:4),
        Ab("Soul pull","Drags you in and hurts if you hit it",0xb090ff,pull:3.5f,thorns:10), Ab("World's grasp","Invulnerable phases and shockwaves",0xfff0a0,shield:13,knock:8), Ab("Corruption","Poison, strikes and healing at once",0x40ffe0,dust:3,strikes:3.5f,regen:.008f) };
    static readonly Abil[] ABIL_MINE = {
        Ab("Rockfall","Boulders fall from the ceiling",0xb0aaa0,strikes:3), Ab("Coal dust","Coal particles slow you and hurt over time",0x2a2a2e,dust:3,slow:1), Ab("Iron plating","Sometimes the guardian is invulnerable",0xb0b8c0,shield:14),
        Ab("Crystal shards","Shards fall and cut you when you hit it",0x8fd8ff,strikes:3.5f,thorns:8), Ab("Dust storm","A choking dust slows you",0xc8b090,slow:1), Ab("Magma heat","Burning heat near the guardian",0xff5a1a,scorch:7),
        Ab("Magnet pull","Pulls you toward the guardian",0x9aa0b8,pull:4.5f), Ab("Gem resonance","Shockwaves throw you back",0x80ffd0,knock:6), Ab("Frost breath","Icy air slows and hurts you",0xa0e0ff,dust:2.5f,slow:1),
        Ab("Sulphur gas","Poison gas hurts over time",0xd8d040,dust:4.5f), Ab("Deep regrowth","Heals itself and gets invulnerable",0x9a70c0,regen:.01f,shield:15), Ab("Eruption","Fiery strikes and scorching heat",0xff6a20,strikes:2.8f,scorch:5),
        Ab("Gravity well","Pulls you in and shoves you out",0x6a70ff,pull:3.5f,knock:8), Ab("Mithril armor","Invulnerable phases and thorns",0xaad0f0,shield:12,thorns:10), Ab("Heart's fury","Poison, strikes, healing and shockwaves",0xffe040,dust:3,strikes:3.5f,regen:.008f,knock:9) };

    static void Del(Transform t) { if (t != null) Destroy(t.gameObject); }

    Tele Telegraph(float x, float z, float r, int col = 0xff3a2a, float life = 1.2f)
    {
        var c = C(col);
        var mm = M.Basic(new Color(c.r * 2.2f, c.g * 2.2f, c.b * 2.2f, .95f), false, true, true, null, false, false);
        var fm = M.Basic(new Color(c.r * 1.4f, c.g * 1.4f, c.b * 1.4f, .1f), false, true, true, null, false, false);
        var m = Sc.Mesh(Geo.Ring(r * .9f, r, 48).RotateX(-Mathf.PI / 2), mm, null, false); m.At(x, .12f, z);
        var f = Sc.Mesh(Geo.Circle(r, 40).RotateX(-Mathf.PI / 2), fm, null, false); f.At(x, .1f, z);
        var o = new Tele { m = m, f = f, mm = mm, fm = fm, life = life }; teles.Add(o); return o;
    }
    void KillTele(Tele o) { Del(o.m); Del(o.f); Destroy(o.mm); Destroy(o.fm); }

    // ---------- spawn and the intro cinematic
    void SpawnBoss()
    {
        if (bs != null || realm == "base" || S.level > NR - 1) return; int di = Off() + S.level; var D = DIST[di]; if (S.prog < D.goal) return;
        BossMats();
        var c = World.Polar(World.GateAngle(D.ri), 46); var g = Sc.Group(); int k = D.k; float sz = D.size; bool rock = D.rock;
        var mat = rock ? wld.distRock[di] : wld.barkMats[k]; var B = new Boss { D = D, di = di, k = k, rock = rock, mat = mat, g = g, boss = true, d = di, x = c.x, z = c.y, sx = c.x, sz = c.y, s = sz, rm = 1 + D.ri * .1f, state = "up", name = BNAME[rock ? 1 : 0][k] };
        if (!rock)
        {
            float s = 1.9f * sz; var bark = wld.barkMats[k]; var main = Sc.Group(0, 0, 0, g);
            Sc.Mesh(wld.trunkGeo[k], bark, main); Sc.Mesh(wld.foliageGeo[k][0], wld.LeafFor(D), main, false); main.Sc1(s);
            for (int i = 0; i < 3; i++)
            {
                float aa = i / 3f * TAU + .6f; var sm = Sc.Group(0, 0, 0, g);
                Sc.Mesh(wld.trunkGeo[k], bark, sm); Sc.Mesh(wld.foliageGeo[k][1], wld.LeafFor(D), sm, false);
                sm.Sc1(s * .62f); sm.At(Mathf.Cos(aa) * s, 0, Mathf.Sin(aa) * s); sm.Rot(Mathf.Sin(aa) * .28f, 0, -Mathf.Cos(aa) * .28f);
            }
            var hd = Sc.Group(0, 3.05f * s, .2f * s, g); Sc.Ball(.64f * s, bark, 0, 0, 0, hd, 1, 1.15f, .92f);
            foreach (var x in new[] { -1f, 1f })
            {
                Sc.Ball(.18f * s, mawMat, x * .26f * s, .2f * s, .5f * s, hd, 1.1f, 1, .5f); B.eyes.Add(Sc.Ball(.09f * s, eyeMat, x * .26f * s, .2f * s, .56f * s, hd));
                Sc.Box(.42f * s, .1f * s, .12f * s, bark, x * .27f * s, .42f * s, .52f * s, hd).Rot(0, 0, -x * .35f);
            }
            var nose = Sc.Mesh(Geo.Cone(.1f * s, .34f * s, 6), bark, hd); nose.At(0, .02f * s, .68f * s); nose.Rot(Mathf.PI / 2, 0, 0);
            Sc.Box(.5f * s, .1f * s, .08f * s, mawMat, 0, -.3f * s, .56f * s, hd); for (int i = -2; i <= 2; i++) Sc.Box(.05f * s, .09f * s, .05f * s, wld.plaster, i * .095f * s, -.25f * s, .6f * s, hd);
            foreach (var x in new[] { -1f, 1f })
            {
                var pv = Sc.Group(x * .95f * s, 3.25f * s, .1f * s, g); pv.Sc1(s);
                Sc.Mesh(Geo.Cylinder(.16f, .28f, 2.4f, 10).Translate(0, -1.2f, 0), bark, pv); Sc.Ball(.4f, bark, 0, -2.5f, .2f, pv); B.arms.Add(pv);
            }
            B.r = 1.7f * s; B.hy = 3.6f * s;
        }
        else
        {
            var tor = Sc.Mesh(wld.boulder, mat, g); tor.Sc3(3.6f * sz, 3 * sz, 3.2f * sz); tor.At(0, 2.4f * sz, 0);
            if (k > 0) Sc.Mesh(wld.veinGeo, D.vein >= 0 ? wld.hotVein : k < wld.veinMats.Length && wld.veinMats[k] != null ? wld.veinMats[k] : wld.gemMat, tor, false);
            var hd = Sc.Mesh(wld.boulder, mat, g); hd.Sc1(1.5f * sz); hd.At(0, 5.2f * sz, .4f * sz);
            foreach (var q in new[] { new Vector4(-2.6f, 3.2f, -.9f, 1.7f), new Vector4(2.5f, 3.5f, -1, 1.6f), new Vector4(0, 1.3f, -2.5f, 1.8f) }) { var m = Sc.Mesh(wld.boulder, mat, g); m.Sc1(q.w * sz); m.At(q.x * sz, q.y * sz, q.z * sz); }
            foreach (var x in new[] { -1f, 1f })
            {
                B.eyes.Add(Sc.Ball(.16f * sz, eyeMat, x * .5f * sz, 5.3f * sz, 1.5f * sz, g));
                var pv = Sc.Group(x * 3.3f * sz, 4 * sz, .2f * sz, g); pv.Sc1(sz);
                var a = Sc.Mesh(wld.boulder, mat, pv); a.Sc3(1, 1.7f, 1); a.At(0, -1.5f, .2f);
                var fist = Sc.Mesh(wld.boulder, mat, pv); fist.Sc1(1.3f); fist.At(0, -3.2f, .5f); B.arms.Add(pv);
            }
            B.r = 3.4f * sz; B.hy = 4.6f * sz;
        }
        B.max = B.hp = Mathf.Round(70 * (1 + .8f * Mathf.Min(D.ri + 1, 12)) * Rules.Hs());
        g.At(c.x, 0, c.y); bs = B;
        var A = (rock ? ABIL_MINE : ABIL_WOOD)[D.ri]; B.ab = A; StartCoroutine(HUD.Later(.6f, () => HUD.Toast("Guardian ability: " + A.n + " - " + A.d, 5)));
        me.hpMax = HpMax(); me.hp = me.hpMax; B.cine = true; g.Sc1(.02f); StartCine(); wld.PaintGates();
    }
    float HpMax() { return 100 + 8 * Rules.Cl() + Rules.GearHp(); }
    void StartCine()
    {
        cine = new Cine { a0 = Mathf.Atan2(me.x - bs.x, me.z - bs.z) + .55f };
        Sfx("creak"); me.swing = 0; me.vx = me.vz = 0;
    }
    void EndCine() { cine = null; foreach (var o in bits) Del(o.m); bits.Clear(); }
    void CamLook(Vector3 p, Vector3 target)
    {
        var d = target - p; if (d.sqrMagnitude < 1e-6f) d = Vector3.forward;
        cine.camPos = p; cine.camRot = Quaternion.LookRotation(-d.normalized, Vector3.up);
    }
    void CineTick(float dt)
    {
        var c = cine; var B = bs; c.t += dt; float u = Mathf.Min(1, c.t / c.dur), e = u * u * (3 - 2 * u);
        c.acc += dt * (30 + 60 * u);
        while (c.acc >= 1 && bits.Count < 110)
        {
            c.acc--; float a = rnd(0, TAU), rad = B.r + rnd(5, 17);
            var mat = B.rock ? B.mat : Random.value < .45f ? wld.LeafFor(B.D) : wld.barkMats[B.k];
            var m = Sc.Mesh(rockShot, mat, null, false); float sc = rnd(.18f, .55f); m.Sc1(sc);
            bits.Add(new Bit { m = m, sx = B.x + Mathf.Cos(a) * rad, sz = B.z + Mathf.Sin(a) * rad, ex = B.x + rnd(-B.r, B.r) * .5f, ez = B.z + rnd(-B.r, B.r) * .5f, ey = rnd(.6f, B.hy * .55f), dur = rnd(.7f, 1.3f), arc = rnd(.8f, 3), sc = sc });
        }
        c.acc = Mathf.Min(c.acc, 1);
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var o = bits[i]; o.t += dt; float q = Mathf.Min(1, o.t / o.dur), k = q * q;
            o.m.At(o.sx + (o.ex - o.sx) * k, .2f + (o.ey - .2f) * k + Mathf.Sin(q * Mathf.PI) * o.arc, o.sz + (o.ez - o.sz) * k);
            o.rx += dt * 7; o.ry += dt * 5; o.m.Rot(o.rx, o.ry, 0); o.m.Sc1(o.sc * (1 - q * .7f));
            if (q >= 1) { Del(o.m); bits.RemoveAt(i); }
        }
        float gu = clamp((u - .1f) / .78f, 0, 1), x1 = gu - 1, gs = gu >= 1 ? 1 : 1 + 2.7f * x1 * x1 * x1 + 1.7f * x1 * x1;
        B.g.Sc1(Mathf.Max(.02f, gs)); B.g.At(B.x, -(1 - Mathf.Min(1, gs)) * B.hy * .5f, B.z); B.g.RotY(B.face + (1 - gu) * 1.4f);
        if (Random.value < dt * 14 * (.4f + u)) fx.Dust(B.x + rnd(-B.r, B.r), .3f, B.z + rnd(-B.r, B.r), 2, 0xa89068, 1.3f, .7f);
        if (!c.w1 && u > .3f) { c.w1 = true; fx.Wave(B.x, B.z, B.rock ? 0xffd0a0 : 0xb8e090, B.r + 9); }
        if (!c.hit && c.t > 2.55f) { c.hit = true; Sfx("crash"); fx.Flare(B.x, B.hy * .6f, B.z, B.rock ? 0xfff0c8 : 0xd8ffb0, 8, .5f); fx.Wave(B.x, B.z, 0xffffff, B.r + 7); fx.Dust(B.x, .5f, B.z, 14, 0xb09a7a, 2, 2.5f); c.ttlT = 0; }
        if (c.ttlT >= 0) c.ttlT += dt;
        float R0 = B.r * 5.2f + 7, R1 = B.r * 2.7f + 3.5f, rr = R0 + (R1 - R0) * e, ang = c.a0 - u * .85f, cy = 2 + (B.hy * .5f - 2) * e + Mathf.Sin(u * 3) * .3f, shake = .05f * u * (u < .8f ? 1 : 0), ty = Mathf.Max(1, B.hy * .55f * Mathf.Min(1, gs));
        CamLook(V(B.x + Mathf.Sin(ang) * rr + Mathf.Sin(c.t * 53) * shake, Mathf.Max(1, cy) + Mathf.Sin(c.t * 61) * shake, B.z + Mathf.Cos(ang) * rr), V(B.x, ty, B.z));
        {
            float R = B.r + 24, kk = Mathf.Max(0, 1 - Mathf.Max(0, u - .05f) / .7f);
            if (c.near == null) { c.near = new List<Node>(); foreach (var l in new[] { wld.trees, wld.rocks }) foreach (var t in l) if (t.state == "up" && t.g.gameObject.activeSelf && hypot(t.x - B.x, t.z - B.z) < R) c.near.Add(t); }
            foreach (var t in c.near) if (t.state == "up") t.g.Sc1(Mathf.Max(.001f, kk * kk));
        }
        if (c.t >= c.dur)
        {
            foreach (var t in c.near) { if (t.state == "up") { t.state = "absorbed"; t.g.Vis(false); } t.g.Sc1(1); }
            EndCine(); B.cine = false; me.inv = 1.5f; HUD.Flash(.5f); HUD.Toast("Defeat the " + B.name + "!", 3);
        }
    }

    void RestoreNodes()
    {
        int n = 0;
        foreach (var l in new[] { wld.trees, wld.rocks }) foreach (var t in l) if (t.state == "absorbed")
                { n++; t.g.Sc1(1); t.g.Vis(realm == (t.rock ? "mine" : "wood")); if (t.rock) Revive(t); else wld.Grow(t); }
        if (n > 0) ApplyLocks();
    }
    void BossClear()
    {
        if (cine != null && cine.near != null) foreach (var t in cine.near) if (t.state == "up") t.g.Sc1(1);
        EndCine(); RestoreNodes(); if (bs != null) Del(bs.g); bs = null;
        foreach (var o in shots) Del(o.m); shots.Clear(); foreach (var o in spikes) Del(o.m); spikes.Clear();
        foreach (var o in minions) Del(o.g); minions.Clear(); foreach (var o in teles) KillTele(o); teles.Clear();
    }

    // ---------- the player's health
    void DoKO()
    {
        S.prog = Mathf.FloorToInt(S.prog * .5f); hook = null; me.insp = 0; me.stun = 0; me.vx = me.vz = 0; me.y = me.vy = 0; me.rootT = 0; me.hurtT = 9;
        Travel("base", true); me.hp = me.hpMax; HUD.Toast("You were knocked out! You wake up in the village. Half of this district's progress is lost.", 6); S.Save();
    }
    void Hurt(float d, float fx_, float fz, float kb = 12)
    {
        if (me.inv > 0 || bs == null || bs.dead) return;
        if (hookBoss > 0) { me.stun = 2; hookBoss = 0; HUD.Toast("Knocked down! Stunned for 2 seconds", 2.5f); }
        d = Mathf.Round(d * bs.rm); me.hp -= d; me.hurtT = 0; me.inv = .5f; me.shake = Mathf.Max(me.shake, .5f); HUD.Hurt(); Sfx("deny");
        float dx = me.x - fx_, dz = me.z - fz, l = hypot(dx, dz); if (l == 0) l = 1; me.vx += dx / l * kb; me.vz += dz / l * kb;
        HUD.Floater("-" + d, Painter.Hex("#ff5a4a"), HUD.vw / 2, HUD.vh * .55f, 34, -60, 800);
        if (me.hp <= 0) me.ko = true;
    }

    // ---------- abilities
    void AbilityTick(float dt)
    {
        var a = bs.ab; if (a == null || bs.dead) return;
        float dd = hypot(me.x - bs.x, me.z - bs.z), dps = (a.dust > 0 ? a.dust : a.scorch) * (1 + bs.D.ri * .25f) * bs.rm;
        if (a.dust > 0 && dd < bs.r + 14)
        {
            if ((bs.dp -= dt) <= 0) { bs.dp = .1f; fx.Dust(me.x + rnd(-3, 3), rnd(.3f, 2.6f), me.z + rnd(-3, 3), 2, a.col, 1.4f, 1.2f); }
            me.hp -= dps * dt; me.hurtT = 0; if (a.slow > 0) me.rootT = Mathf.Max(me.rootT, .25f);
        }
        else if (a.slow > 0 && dd < bs.r + 16) { me.rootT = Mathf.Max(me.rootT, .25f); if ((bs.dp -= dt) <= 0) { bs.dp = .12f; fx.Dust(me.x + rnd(-3, 3), rnd(.3f, 2.4f), me.z + rnd(-3, 3), 1, a.col, 1.4f, 1.2f); } }
        if (a.scorch > 0 && dd < bs.r + 6) { if ((bs.dp -= dt) <= 0) { bs.dp = .1f; fx.Dust(me.x + rnd(-2, 2), rnd(.3f, 2), me.z + rnd(-2, 2), 2, a.col, 1, 1); } me.hp -= dps * dt; me.hurtT = 0; }
        if (a.pull > 0 && dd > bs.r + 2.5f && dd < bs.r + 30) { me.x += (bs.x - me.x) / dd * a.pull * dt; me.z += (bs.z - me.z) / dd * a.pull * dt; }
        if (a.regen > 0 && bs.hp < bs.max) bs.hp = Mathf.Min(bs.max, bs.hp + bs.max * a.regen * dt);
        if (a.shield > 0)
        {
            bs.shT = (float.IsNaN(bs.shT) ? a.shield - 4 : bs.shT) + dt; if (bs.shT >= a.shield) { bs.shT = 0; bs.sh = 3; HUD.Toast("The guardian is shielded!", 2); }
            if (bs.sh > 0) { bs.sh -= dt; bs.hp = bs.hpL > 0 ? bs.hpL : bs.hp; foreach (var e in bs.eyes) e.Vis(Mathf.Sin(clock * 30) > 0); }
            else { bs.hpL = bs.hp; foreach (var e in bs.eyes) e.Vis(true); }
        }
        if (a.strikes > 0)
        {
            bs.stT = (float.IsNaN(bs.stT) ? 2 : bs.stT) - dt;
            if (bs.stT <= 0) { bs.stT = a.strikes; float x = me.x + rnd(-4, 4), z = me.z + rnd(-4, 4); bs.stk.Add(V(x, z, 1.2f)); fx.Wave(x, z, a.col, 3); }
        }
        for (int i = bs.stk.Count - 1; i >= 0; i--)
        {
            var o = bs.stk[i]; o.z -= dt; bs.stk[i] = o;
            if (o.z <= 0)
            {
                bs.stk.RemoveAt(i); HUD.Flash(.25f); fx.Dust(o.x, .5f, o.y, 6, a.col, 1.6f, 1.2f); fx.Burst(o.x, .5f, o.y, bs.rock ? fx.sparkMat : fx.chipMat, 10, 4);
                me.shake = Mathf.Max(me.shake, .3f); Sfx("crash"); if (hypot(me.x - o.x, me.z - o.y) < 2.6f) Hurt(12, o.x, o.y, 6);
                if (bs == null) return;
            }
        }
        if (a.knock > 0 && dd < bs.r + 10)
        {
            bs.kT = (float.IsNaN(bs.kT) ? a.knock : bs.kT) - dt;
            if (bs.kT <= 0) { bs.kT = a.knock; fx.Wave(bs.x, bs.z, a.col, 12); Sfx("crash"); float l = dd == 0 ? 1 : dd; me.vx += (me.x - bs.x) / l * 16; me.vz += (me.z - bs.z) / l * 16; Hurt(8, bs.x, bs.z, 10); }
        }
        if (me.hp <= 0) me.ko = true;
    }

    // ---------- attacks
    void FireShot(bool rock, float sx, float sy, float sz)
    {
        float tx = me.x + me.vx * .3f, tz = me.z + me.vz * .3f, ty = 1.3f + me.y, dx = tx - sx, dz = tz - sz, dh = hypot(dx, dz); if (dh == 0) dh = 1;
        float T_ = Mathf.Max(.5f, dh / (rock ? 13 : 16)), gr = 14, vy = (ty - sy + .5f * gr * T_ * T_) / T_;
        var m = Sc.Mesh(rock ? rockShot : coneGeo, rock ? bs.mat : coneMat); m.At(sx, sy, sz);
        shots.Add(new Shot { m = m, v = V(dx / T_, vy, dz / T_), rock = rock, life = 5, dmg = rock ? 16 : 10 });
    }
    void AddMinion(float x, float z)
    {
        var g = Sc.Group(); var m = Sc.Mesh(wld.boulder, bs.mat, g); m.Sc1(.55f); m.At(0, .45f, 0);
        foreach (var e in new[] { -1f, 1f }) Sc.Ball(.07f, eyeMat, e * .16f, .6f, .42f, g);
        g.At(x, 0, z); minions.Add(new Minion { g = g, x = x, z = z, rock = true, minion = true, hp = 1, max = 1, state = "up", d = bs.di, k = bs.k, s = 1 });
        fx.Dust(x, .3f, z, 4, 0x9a9288, .7f, .3f);
    }
    void MinionDie(Minion m)
    {
        fx.Shards(m.x, .5f, m.z, bs != null ? bs.mat : wld.rockMats[0], 8, 3, .05f, .12f); fx.Burst(m.x, .6f, m.z, fx.sparkMat, 8, 4); fx.Dust(m.x, .4f, m.z, 3, 0x9a9288, .6f, .2f);
        Sfx("shatter"); Del(m.g); minions.Remove(m); if (aimT == m) aimT = null;
    }
    void BossHit(Boss t, bool lucky)
    {
        if (t.ab != null && t.ab.thorns > 0 && !(t.sh > 0)) Hurt(t.ab.thorns, t.x, t.z, 3);
        float power = lucky ? 1.7f : 1; me.fovK = Mathf.Max(me.fovK, power); me.kick = power; me.stop = lucky ? .11f : .06f; t.sqV += 1.2f * power;
        float dx = t.x - me.x, dz = t.z - me.z, l = hypot(dx, dz); if (l == 0) l = 1; float hx = t.x - dx / l * t.r * .8f, hz = t.z - dz / l * t.r * .8f, hy = t.rock ? 2.4f : 2.8f;
        fx.Flare(hx, hy, hz, lucky ? 0xffd23f : t.rock ? 0xffe2b0 : 0xffe8c0, lucky ? 3.2f : 2.2f, .2f);
        if (t.rock) { fx.Shards(hx, hy, hz, t.mat, lucky ? 9 : 5, 3, .05f, .12f); fx.Burst(hx, hy, hz, fx.sparkMat, lucky ? 18 : 10, 5); }
        else { fx.Burst(hx, hy, hz, fx.chipMat, lucky ? 24 : 14, 3.4f); fx.Leaves(hx, hy + 1, hz, lucky ? 20 : 10, 1.6f, t.k); }
        fx.Dust(hx, hy, hz, 3, t.rock ? 0x9a9288 : 0xb89a70, .7f, .3f);
        if (!t.enraged && t.hp < t.max * .5f) { t.enraged = true; HUD.Toast("The " + t.name + " is enraged!", 3); Sfx("creak"); HUD.Flash(.5f); foreach (var e in t.eyes) e.localScale *= 1.5f; }
    }
    void BossDie()
    {
        if (bs == null || bs.dead) return; if (bs.sh > 0) { bs.hp = bs.hpL > 0 ? bs.hpL : bs.max * .1f; return; }
        bs.dead = true; bs.dt = 0; slowT = .6f; me.fovK = 4; HUD.Flash(.9f); Sfx("shatter"); Sfx("crash");
        fx.Flare(bs.x, bs.hy * .7f, bs.z, bs.rock ? 0xfff0c8 : 0xffe0a0, 10, .6f); fx.Wave(bs.x, bs.z, 0xffd060, 10); fx.Burst(bs.x, bs.hy * .6f, bs.z, bs.rock ? fx.sparkMat : fx.chipMat, 60, 8);
        string item = bs.rock ? ROCKS[bs.k].item : KINDS[bs.k].item; for (int i = 0; i < 18; i++) Spill(item, bs.x + rnd(-4, 4), rnd(1, 3), bs.z + rnd(-4, 4), DIST[bs.di].val * 2);
        if (Random.value < .5f) Gem(bs.x, bs.z);
        foreach (var o in shots) Del(o.m); shots.Clear(); foreach (var m in new List<Minion>(minions)) MinionDie(m);
        foreach (var o in teles) KillTele(o); teles.Clear(); foreach (var o in spikes) Del(o.m); spikes.Clear();
        if (aimT == bs) aimT = null; HUD.Toast("Guardian defeated!", 4);
    }

    // ---------- corrupted districts: glitching trees and rocks that need a corrupted tool
    readonly Dictionary<Renderer, Material[]> origMats = new Dictionary<Renderer, Material[]>();
    bool Blocked(Node t) { return t.corrupt && !Rules.CanCorrupt(t.rock); }
    void ApplyLocks()
    {
        BossMats();
        foreach (var l in new[] { wld.trees, wld.rocks }) foreach (var t in l)
            {
                bool glitch = t.corrupt && Open(t.d);
                t.g.Vis(realm == (t.rock ? "mine" : "wood") && Open(t.d) && t.state != "absorbed");
                if (!t.corrupt) continue;
                foreach (var r in t.g.GetComponentsInChildren<Renderer>(true))
                {
                    if (glitch)
                    {
                        if (r.sharedMaterial != glitchMat) origMats[r] = r.sharedMaterials;
                        var arr = new Material[r.sharedMaterials.Length]; for (int i = 0; i < arr.Length; i++) arr[i] = glitchMat; r.sharedMaterials = arr;
                    }
                    else if (origMats.TryGetValue(r, out var om)) { r.sharedMaterials = om; origMats.Remove(r); }
                }
            }
    }
    void CorruptTick(float dt)
    {
        Shader.SetGlobalFloat("_TTGlitch", clock); hintT -= dt; cfT -= dt;
        if (cfT <= 0) { cfT = .5f; ApplyLocks(); }
        cjT -= dt;
        if (cjT <= 0)
        {
            cjT = .08f;
            foreach (var l in new[] { wld.trees, wld.rocks }) foreach (var t in l) if (t.corrupt && t.state == "up" && t.g.gameObject.activeSelf && Open(t.d))
                    { t.g.At(t.x + rnd(-.3f, .3f), Random.value < .12f ? rnd(0, .5f) : 0, t.z + rnd(-.3f, .3f)); if (Random.value < .3f) t.g.RotY(rnd(0, TAU)); }
        }
    }

    // ---------- the boss loop
    void BossTick(float dt)
    {
        CorruptTick(dt);
        if (cine != null && bs != null && !menu) { me.inv = 1; me.swing = 0; me.vx = me.vz = 0; }
        { string lk = S.lv["wood"] + "," + S.lv["mine"] + realm; if (lk != lockKey) { lockKey = lk; ApplyLocks(); } }
        if (menu) return;
        if (bs != null && !bs.cine && cine == null) AbilityTick(dt);
        if (bs == null && realm != "base" && S.level < NR && S.prog >= DIST[Off() + S.level].goal) SpawnBoss();
        me.hpMax = HpMax(); if (me.inv > 0) me.inv -= dt; me.hurtT += dt; if (me.rootT > 0) me.rootT -= dt;
        if (me.hp < me.hpMax && me.hurtT > 5) me.hp = Mathf.Min(me.hpMax, me.hp + (bs != null ? 4 : 20) * dt);
        for (int i = teles.Count - 1; i >= 0; i--)
        {
            var o = teles[i]; o.t += dt; var fc = o.fm.color; fc.a = .08f + .34f * Mathf.Min(1, o.t / o.life); o.fm.color = fc;
            if (o.t >= o.life + .08f || o.kill) { KillTele(o); teles.RemoveAt(i); }
        }
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var o = shots[i]; var p = o.m.localPosition; o.life -= dt; o.v.y -= 14 * dt; p += o.v * dt; o.m.localPosition = p; o.rx += dt * 6; o.rz += dt * 4; o.m.Rot(o.rx, 0, o.rz);
            bool hit = hypot(p.x - me.x, p.z - me.z) < (o.rock ? 1.2f : .9f) && Mathf.Abs(p.y - (1.3f + me.y)) < 1.3f;
            if (hit || p.y < .2f || o.life < 0)
            {
                if (hit) Hurt(o.dmg, p.x - o.v.x, p.z - o.v.z, 9);
                if (o.rock) { fx.Shards(p.x, .4f, p.z, bs != null ? bs.mat : wld.rockMats[0], 8, 3, .05f, .14f); fx.Burst(p.x, .5f, p.z, fx.sparkMat, 6, 3); } else fx.Burst(p.x, .4f, p.z, fx.chipMat, 8, 2.5f);
                fx.Dust(p.x, .2f, p.z, 3, 0xa89068, .7f, .2f); Del(o.m); shots.Remove(o);
            }
        }
        for (int i = spikes.Count - 1; i >= 0; i--)
        {
            var o = spikes[i]; o.t += dt; float u = o.t < .14f ? o.t / .14f : o.t < .55f ? 1 : Mathf.Max(0, 1 - (o.t - .55f) / .3f);
            o.m.Sc3(1, Mathf.Max(.01f, u), 1); if (o.t > .85f) { Del(o.m); spikes.RemoveAt(i); }
        }
        for (int i = minions.Count - 1; i >= 0; i--)
        {
            var m = minions[i]; m.t += dt; float dx = me.x - m.x, dz = me.z - m.z, md = hypot(dx, dz); if (md == 0) md = 1;
            if (md > 1) { m.x += dx / md * 3.3f * dt; m.z += dz / md * 3.3f * dt; }
            m.g.At(m.x, Mathf.Abs(Mathf.Sin(m.t * 9)) * .12f, m.z); m.g.RotY(Mathf.Atan2(dx, dz)); m.cd -= dt;
            if (md < 1.3f && m.cd <= 0 && me.y < .6f) { m.cd = .9f; Hurt(7, m.x, m.z, 6); }
            if (m.t > 22) MinionDie(m);
        }
        if (bs == null) return;
        if (cine != null) { CineTick(dt); return; }
        var D = bs.D;
        if (bs.dead)
        {
            bs.dt += dt; float u = Mathf.Min(1, bs.dt / 2.2f); bs.g.Sc1(Mathf.Max(.01f, 1 - u * u)); bs.g.At(bs.x, -u * 2.5f, bs.z); bs.face += dt * 3 * (1 - u); bs.g.RotY(bs.face);
            if (Random.value < .5f) fx.Dust(bs.x + rnd(-2, 2), .6f, bs.z + rnd(-2, 2), 1, 0xb09a7a, 1.4f, .4f);
            if (u >= 1) { BossClear(); ClearDistrict(); }
            return;
        }
        bs.age += dt; float bx = me.x - bs.x, bz = me.z - bs.z, dd = hypot(bx, bz); if (dd == 0) dd = 1; float want = Mathf.Atan2(bx, bz);
        bool air = bs.att != null && bs.att.type == "jump" && bs.att.phase == "air";
        if (!air) bs.face += Mathf.Atan2(Mathf.Sin(want - bs.face), Mathf.Cos(want - bs.face)) * ease(3.2f, dt);
        bool aggro = dd < 44; float fwx = Mathf.Sin(bs.face), fwz = Mathf.Cos(bs.face);
        if (aggro && (bs.att == null || bs.att.type == "cones" || bs.att.type == "throw") && dd > bs.r + 3.4f)
        {
            float sp = (bs.enraged ? 3.6f : 2.6f) * (bs.att != null ? .4f : 1), nx = bs.x + bx / dd * sp * dt, nz = bs.z + bz / dd * sp * dt, rr = hypot(nx, nz);
            if (World.SectorOf(nx, nz) == D.ri && rr > 35 && rr < ROUT - 5) { bs.x = nx; bs.z = nz; bs.walk += dt; }
        }
        bs.cd -= dt; bs.minionCd -= dt; bs.jumpCd -= dt;
        float tune = bs.enraged ? .7f : 1;
        if (bs.att == null && aggro && bs.cd <= 0)
        {
            bool near = dd < bs.r + 5.2f;
            var opts = bs.rock
                ? new List<(string, float)> { ("melee", near ? 4 : 0), ("throw", dd > 8 ? 3 : 1), ("minions", minions.Count < 3 && bs.minionCd <= 0 ? 3 : 0), ("jump", dd > 11 && bs.jumpCd <= 0 ? 4 : 0) }
                : new List<(string, float)> { ("melee", near ? 4 : 0), ("cones", dd > 8 ? 3 : 1), ("roots", 2.4f) };
            float tot = 0; foreach (var o in opts) tot += o.Item2; float pick = Random.value * tot; string type = opts[0].Item1;
            foreach (var o in opts) { if (pick < o.Item2) { type = o.Item1; break; } pick -= o.Item2; }
            bs.att = new Att { type = type };
            if (type == "melee") bs.att.tele = Telegraph(bs.x, bs.z, bs.r + 6.2f, 0xff4a2a, .95f * tune);
            if (type == "roots")
            {
                float px = me.x + me.vx * 1.1f, pz = me.z + me.vz * 1.1f; bs.att.pts = new List<Vector2> { new Vector2(px, pz) };
                for (int i = 0; i < 5; i++) { float a = rnd(0, TAU), q = rnd(2.2f, 7); bs.att.pts.Add(new Vector2(px + Mathf.Cos(a) * q, pz + Mathf.Sin(a) * q)); }
                bs.att.teles = new List<Tele>(); foreach (var q in bs.att.pts) bs.att.teles.Add(Telegraph(q.x, q.y, 1.9f, 0xff5a20, 1.3f * tune));
            }
            if (type == "jump") { bs.att.target = new Vector2(me.x, me.z); bs.att.tele = Telegraph(me.x, me.z, 8.5f, 0xff3a2a, 1.8f); }
            if (type == "minions") bs.minionCd = 16; if (type == "jump") bs.jumpCd = 12;
        }
        float ax = Mathf.Sin(bs.age * 1.6f) * .12f, crouch = 0; var at = bs.att;
        if (at != null)
        {
            at.t += dt; string T0 = at.type;
            if (T0 == "melee")
            {
                float w = .95f * tune;
                if (at.t < w) ax = -2.7f * Mathf.Min(1, at.t / w);
                else
                {
                    ax = .7f;
                    if (!at.done) { at.done = true; me.shake = Mathf.Max(me.shake, .6f); fx.Dust(bs.x + fwx * bs.r, .4f, bs.z + fwz * bs.r, 6, 0xb09a7a, 1.6f, 1); fx.Wave(bs.x, bs.z, 0xffa060, bs.r + 4); Sfx("crash"); if (dd < bs.r + 6.2f) Hurt(18, bs.x, bs.z, 17); }
                }
                if (at.t > 1.5f) { bs.att = null; bs.cd = rnd(1, 1.8f) * tune; }
            }
            else if (T0 == "cones" || T0 == "throw")
            {
                float w = .85f * tune;
                if (at.t < w) ax = -2.5f * (at.t / w);
                else
                {
                    ax = -.8f; int total = T0 == "throw" ? 1 : 3;
                    if (at.n < total && at.t > w + at.n * .22f) { at.n++; int k = at.n - 1; float sy = bs.hy, sx = bs.x + fwx * bs.r * .6f, sz = bs.z + fwz * bs.r * .6f; FireShot(bs.rock, sx + (k - 1) * .8f, sy, sz); Sfx("chop"); }
                }
                if (at.t > w + .9f) { bs.att = null; bs.cd = rnd(1, 1.9f) * tune; }
            }
            else if (T0 == "roots")
            {
                float w = 1.4f * tune;
                if (at.t < w) ax = -2.8f * (at.t / w) + Mathf.Sin(at.t * 30) * .08f;
                else
                {
                    ax = .4f;
                    if (!at.done)
                    {
                        at.done = true; Sfx("crash"); me.shake = Mathf.Max(me.shake, .5f); bool got = false;
                        foreach (var q in at.pts)
                        {
                            var m = Sc.Mesh(spikeGeo, wld.barkMats[bs.k]); m.At(q.x, 0, q.y); m.RotY(rnd(0, TAU)); m.Sc3(1, .01f, 1); spikes.Add(new Spike { m = m });
                            fx.Dust(q.x, .3f, q.y, 3, 0x6a5236, 1.1f, .4f); fx.Burst(q.x, .6f, q.y, fx.chipMat, 6, 3);
                            if (!got && hypot(me.x - q.x, me.z - q.y) < 1.9f && me.y < .8f) { got = true; me.rootT = 2; Hurt(14, q.x, q.y, 4); }
                        }
                    }
                }
                if (at.t > w + 1 && bs != null) { bs.att = null; bs.cd = rnd(1.2f, 2) * tune; }
            }
            else if (T0 == "minions")
            {
                ax = -2 + Mathf.Sin(at.t * 14) * .3f;
                if (at.t > .9f && !at.done) { at.done = true; for (int i = 0; i < 3; i++) { float q = i / 3f * TAU + bs.age; AddMinion(bs.x + Mathf.Cos(q) * (bs.r + 1), bs.z + Mathf.Sin(q) * (bs.r + 1)); } Sfx("crash"); }
                if (at.t > 1.7f) { bs.att = null; bs.cd = rnd(1.2f, 2) * tune; }
            }
            else if (T0 == "jump")
            {
                ax = -1.2f;
                if (at.phase == "wind")
                {
                    crouch = Mathf.Min(.3f, at.t * .2f);
                    if (at.t < 1.1f) { at.target = new Vector2(me.x, me.z); at.tele.m.At(me.x, .12f, me.z); at.tele.f.At(me.x, .1f, me.z); }
                    if (at.t >= 1.8f) { at.phase = "air"; at.t = 0; at.from = new Vector2(bs.x, bs.z); Sfx("creak"); }
                }
                else if (at.phase == "air")
                {
                    float u = Mathf.Min(1, at.t / .75f); bs.x = at.from.x + (at.target.x - at.from.x) * u; bs.z = at.from.y + (at.target.y - at.from.y) * u; bs.g.At(bs.x, Mathf.Sin(u * Mathf.PI) * 9, bs.z);
                    if (u >= 1)
                    {
                        at.phase = "land"; at.t = 0; bs.g.At(bs.x, 0, bs.z); me.shake = Mathf.Max(me.shake, 1.5f); slowT = Mathf.Max(slowT, .15f); Sfx("crash");
                        fx.Flare(bs.x, .8f, bs.z, 0xffd9a0, 9, .4f); fx.Wave(bs.x, bs.z, 0xffa060, 9); fx.Wave(bs.x, bs.z, 0xffffff, 6); fx.Dust(bs.x, .5f, bs.z, 14, 0xb09a7a, 2, 3); fx.Shards(bs.x, .6f, bs.z, bs.mat, 14, 5, .1f, .3f);
                        if (at.tele != null) at.tele.kill = true;
                        if (hypot(me.x - bs.x, me.z - bs.z) < 8.5f) { Hurt(24, bs.x, bs.z, 10); me.vy = 11; me.y = Mathf.Max(me.y, .05f); }
                    }
                }
                else if (at.t > .9f && bs != null) { bs.att = null; bs.cd = rnd(1, 1.6f) * tune; }
            }
        }
        if (bs == null) return;
        // pose
        for (int i = 0; i < bs.arms.Count; i++) { bs.armX[i] += (ax - bs.armX[i]) * ease(13, dt); bs.arms[i].localRotation = EulerXYZ(bs.armX[i], 0, 0); }
        var gp = bs.g.localPosition; if (gp.y > 0 && !(bs.att != null && bs.att.type == "jump" && bs.att.phase == "air")) gp.y = 0;
        bs.sqV += (-bs.sq * 230 - bs.sqV * 10) * dt; bs.sq += bs.sqV * dt; float bob = bs.walk != 0 ? Mathf.Sin(bs.walk * 2.2f) * .05f : 0;
        bs.g.Sc3(1 + bs.sq * .4f, 1 - bs.sq * .6f - crouch, 1 + bs.sq * .4f); bs.g.localRotation = EulerXYZ(0, bs.face, Mathf.Sin(bs.walk * 2) * .03f + bob);
        bs.g.localPosition = new Vector3(bs.x, gp.y, bs.z); bs.walk *= .97f;
    }
}
