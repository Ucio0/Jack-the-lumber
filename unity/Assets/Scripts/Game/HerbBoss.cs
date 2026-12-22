using System.Collections.Generic;
using UnityEngine;
using static Data;
using static R;
using Random = UnityEngine.Random;

// The ten herb guardians, one grown out of each herb, and the plant tricks they fight with.
public partial class Game
{
    static readonly Abil[] ABIL_HERB = {
        Ab("Bitter scent","A heavy smell slows you down",0xc89ad8,slow:1),
        Ab("Petal storm","Sharp petals rain down around you",0x6aa0ff,strikes:2.6f),
        Ab("Thorn crown","Hitting the guardian hurts you back",0xe0569a,thorns:9),
        Ab("Silk snare","Silk drifts slow you and tug you closer",0xf0d8e0,slow:1,pull:3),
        Ab("Wire coil","Wires drag you in and cut when you strike",0xd8c060,pull:4.5f,thorns:8),
        Ab("Frost resin","Icy resin slows and stings",0x8fd0ff,dust:3,slow:1),
        Ab("Spore bloom","Spores poison the air and feed the guardian",0xd86a3a,dust:4,regen:.008f),
        Ab("Viper venom","Venom in the air and darts from above",0x6a4ae0,dust:3.5f,strikes:3),
        Ab("Bad breath","A burning stench, and roars that throw you back",0xff3a20,scorch:7,knock:7),
        Ab("Ancient vigor","Heals, shields itself and shakes the earth",0xffe08a,regen:.012f,shield:13,knock:8,strikes:3.5f) };

    class Pool { public Transform m; public Spr s; public float x, z, t; }
    readonly List<Pool> pools = new List<Pool>();
    Material poisonMat, fangMat;

    void HerbClear() { foreach (var o in pools) { Del(o.m); if (o.s != null) o.s.Kill(); } pools.Clear(); SplashClear(); DropHeldRock(); }
    Material Poison() { if (poisonMat == null) poisonMat = M.Std(0x8aff3a, emissive: 0x3a9010, emissiveIntensity: 1.4f, rough: .2f); return poisonMat; }

    // a lobbed glob of venom: it leaves a pool that burns whoever stands in it
    void SpitShot(float sx, float sy, float sz, float spread)
    {
        float tx = me.x + me.vx * .35f + rnd(-spread, spread), tz = me.z + me.vz * .35f + rnd(-spread, spread), dx = tx - sx, dz = tz - sz, dh = hypot(dx, dz);
        float time = Mathf.Max(.7f, dh / 13), vy = (.2f - sy + .5f * 14 * time * time) / time;
        var m = Sc.Group(sx, sy, sz); var drop = AcidLoad() ? AcidSprite(acidDrop, 0, 0, 0, .85f, m) : null;
        shots.Add(new Shot { m = m, spr = drop, v = V(dx / time, vy, dz / time), life = 5, dmg = 10, poison = true });
    }
    // a ring of seeds thrown out every way
    void SeedBurst(int n)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i * TAU / n + bs.age; var m = Sc.Mesh(coneGeo, World.I.HerbMat(bs.k, 2)); float sx = bs.x + Mathf.Sin(a) * bs.r, sz = bs.z + Mathf.Cos(a) * bs.r; m.At(sx, 1.5f, sz);
            shots.Add(new Shot { m = m, v = V(Mathf.Sin(a) * 11, 3, Mathf.Cos(a) * 11), life = 3, dmg = 9 });
        }
    }
    void AddPool(float x, float z)
    {
        var m = Sc.Mesh(Geo.Circle(2.1f, 26).RotateX(-Mathf.PI / 2), M.Basic(new Color(.45f, 1f, .2f, .16f), transparent: true, depthWrite: false)); m.At(x, .03f, z); // a faint mark of how far the pool reaches
        pools.Add(new Pool { m = m, s = AcidGround(x, z, 5.2f), x = x, z = z });
    }
    void PoolTick(float dt)
    {
        SplashTick(dt);
        for (int i = pools.Count - 1; i >= 0; i--)
        {
            var o = pools[i]; o.t += dt; o.m.Sc3(Mathf.Min(1, .3f + o.t * 2) * (o.t > 5 ? Mathf.Max(0, 6 - o.t) : 1), 1, Mathf.Min(1, .3f + o.t * 2) * (o.t > 5 ? Mathf.Max(0, 6 - o.t) : 1));
            AcidPoolFrame(o.s, o.t, 6);
            if (hypot(me.x - o.x, me.z - o.z) < 2.1f && me.y < .5f && bs != null && !bs.dead) me.poisT = 3;
            if (o.t > 6) { Del(o.m); if (o.s != null) o.s.Kill(); pools.RemoveAt(i); }
        }
    }
    // a little walking sapling of the guardian's own kind
    void AddSprout(float x, float z)
    {
        var w = World.I; var g = Sc.Group(x, 0, z); var body = Sc.Group(0, 0, 0, g);
        Sc.Ball(.3f, w.HerbMat(bs.k, 1), 0, .45f, 0, body, 1, 1.15f, 1);
        foreach (var e in new[] { -1f, 1f }) { Sc.Ball(.07f, eyeMat, e * .12f, .55f, .26f, body); Sc.Mesh(World.Blade(Vector3.zero, new Vector3(e, .8f, 0), .5f, .2f), w.HerbMat(bs.k, 1), body).At(0, .7f, 0); Sc.Cyl(.05f, .08f, .25f, w.HerbMat(bs.k, 0), e * .16f, .12f, 0, body, 6); }
        Sc.Ball(.13f, w.HerbMat(bs.k, 2), 0, .9f, 0, body);
        minions.Add(new Minion { g = g, x = x, z = z, herb = true, minion = true, hp = 1, max = 1, state = "up", d = bs.di, k = bs.k, s = 1 });
        fx.Dust(x, .3f, z, 4, 0x6a5236, .7f, .3f); fx.Burst(x, .5f, z, fx.leafFall[1], 6, 2);
    }

    // ---------- the bodies
    void BuildHerbBoss(Boss B, District D, Transform g)
    {
        var w = World.I; int k = D.k;
        // the fight scales and squashes the root itself, so the size by district goes on a child
        float sc = 1 + D.ri * .025f; g = Sc.Group(0, 0, 0, g); g.Sc1(sc);
        Material stem = w.HerbMat(k, 0), leaf = w.HerbMat(k, 1), bloom = w.HerbMat(k, 2);
        if (fangMat == null) fangMat = M.Std(0xf4ecd0, rough: .4f);
        Transform Add(Transform p, Geo geo, Material m) { return Sc.Mesh(geo, m, p); }
        void Limb(Transform p, Material m, Vector3 a, Vector3 b, float r0, float r1) { Add(p, World.Stick(a, b, r0, r1), m); Add(p, Geo.Sphere(r1, 8, 6).Translate(b.x, b.y, b.z), m); }
        void Leaf(Transform p, Material m, Vector3 at, Vector3 dir, float len, float wid) { Add(p, World.Blade(at, dir, len, wid), m); }
        void Eyes(Transform p, float x, float y, float z, float r) { foreach (var s in new[] { -1f, 1f }) { Sc.Ball(r * 1.6f, mawMat, s * x, y, z - r * .7f, p); B.eyes.Add(Sc.Ball(r, eyeMat, s * x, y, z, p)); } }
        // a mouth with two rows of teeth
        void Maw(Transform p, float y, float z, float wd, float h)
        {
            Sc.Ball(.5f, mawMat, 0, y, z, p, wd * 2, h * 2, .5f);
            for (int i = 0; i < 9; i++) { float u = i / 8f * 2 - 1, x = u * wd * .85f, e = h * Mathf.Sqrt(Mathf.Max(0, 1 - u * u * .8f)); Add(p, World.Stick(new Vector3(x, y + e, z + .2f), new Vector3(x, y + e * .35f, z + .3f), .09f, .005f), fangMat); Add(p, World.Stick(new Vector3(x, y - e, z + .2f), new Vector3(x, y - e * .35f, z + .3f), .09f, .005f), fangMat); }
        }
        Transform Arm(float x, float y, float z) { var a = Sc.Group(x, y, z, g); B.arms.Add(a); return a; }
        Vector3 Ring(float a, float r, float y) { return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }

        switch (k)
        {
            case 0: // Thyme: a great shaggy mound bristling with twigs
                Sc.Ball(1.9f, leaf, 0, 1.6f, 0, g, 1, .85f, 1);
                for (int i = 0; i < 70; i++)
                {
                    float a = i * 2.4f, u = (i % 14) / 14f; var d = Ring(a, Mathf.Cos(u * 1.4f), Mathf.Sin(u * 1.4f)); if (d.z > .65f && d.y < .6f) continue;
                    var from = new Vector3(d.x * 1.7f, 1.6f + d.y * 1.45f, d.z * 1.7f); var to = from + d * .7f; Limb(g, stem, from, to, .07f, .03f);
                    for (int j = 0; j < 3; j++) Leaf(g, leaf, Vector3.Lerp(from, to, .4f + j * .3f), d + Ring(j * 2.1f, 1, .3f), .38f, .2f);
                    if (i % 4 == 0) Sc.Ball(.14f, bloom, to.x, to.y, to.z, g);
                }
                Eyes(g, .55f, 2.2f, 1.75f, .2f); Maw(g, 1.35f, 1.6f, .75f, .28f);
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * 1.7f, 2.1f, .4f); Limb(a, stem, Vector3.zero, new Vector3(s * .6f, -.7f, .5f), .22f, .18f); Limb(a, stem, new Vector3(s * .6f, -.7f, .5f), new Vector3(s * .5f, -1.4f, 1.3f), .18f, .14f); Sc.Ball(.5f, leaf, s * .5f, -1.5f, 1.45f, a); for (int i = 0; i < 6; i++) Limb(a, stem, new Vector3(s * .5f, -1.5f, 1.45f), new Vector3(s * .5f, -1.5f, 1.45f) + Ring(i, .7f, -.2f + i % 2 * .4f), .07f, .02f); }
                B.r = 2.4f; B.hy = 3.4f; break;
            case 1: // Chicory: a spindly dancer with a blue star for a face and whips for arms
                for (int i = 0; i < 5; i++) Limb(g, stem, Ring(i * 1.256f, 1.6f, 0), new Vector3(0, 2.2f, 0), .12f, .2f);
                Limb(g, stem, new Vector3(0, 2.2f, 0), new Vector3(0, 4.4f, .2f), .28f, .18f);
                for (int q = 0; q < 16; q++) Leaf(g, bloom, new Vector3(0, 4.6f, .35f), new Vector3(Mathf.Cos(q * TAU / 16), Mathf.Sin(q * TAU / 16), .12f), 1.5f, .34f);
                Sc.Ball(.6f, leaf, 0, 4.6f, .3f, g); Eyes(g, .24f, 4.78f, .88f, .12f); Maw(g, 4.35f, .75f, .36f, .15f);
                for (int i = 0; i < 4; i++) { var tip = Ring(i * 1.7f + .6f, 1.1f, 3.4f + i * .35f); Limb(g, stem, new Vector3(0, 2.4f + i * .4f, 0), tip, .07f, .04f); for (int q = 0; q < 9; q++) Leaf(g, bloom, tip, Ring(q * TAU / 9, 1, .2f), .42f, .1f); Sc.Ball(.12f, stem, tip.x, tip.y, tip.z, g); }
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * .2f, 3.2f, .1f); var p = Vector3.zero; for (int j = 1; j <= 7; j++) { var n = new Vector3(s * (.35f * j + Mathf.Sin(j) * .15f), -.12f * j * j * .5f, .25f * j); Limb(a, stem, p, n, .14f - j * .012f, .13f - j * .012f); Leaf(a, leaf, n, new Vector3(s, .3f, -.2f), .35f, .12f); p = n; } Sc.Ball(.2f, bloom, p.x, p.y, p.z, a); }
                B.r = 1.9f; B.hy = 5.4f; break;
            case 2: // Coneflower: a star-shaped thorn beast, its head a great seed cone in a mane of petals
                for (int i = 0; i < 6; i++)
                {
                    float a = i * TAU / 6 + .52f; var knee = Ring(a, 2f, 2f); var foot = Ring(a, 3f, 0);
                    Limb(g, stem, new Vector3(0, 1.7f, 0), knee, .42f, .26f); Limb(g, stem, knee, foot, .26f, .06f);
                    for (int j = 1; j < 5; j++) { var p = Vector3.Lerp(knee, foot, j / 5f); Add(g, World.Stick(p, p + Ring(a + (j % 2 == 0 ? .8f : -.8f), .45f, .25f), .09f, .005f), fangMat); }
                    Leaf(g, leaf, knee, Ring(a, 1, .9f), 1.2f, .5f);
                }
                Sc.Ball(1.05f, stem, 0, 1.9f, 0, g);
                for (int q = 0; q < 18; q++) { float a = q * TAU / 18; Leaf(g, bloom, new Vector3(0, 2.9f, .5f), new Vector3(Mathf.Cos(a), Mathf.Sin(a) - .25f, -.15f), 1.9f, .48f); }
                Add(g, Geo.Sphere(1.05f, 24, 18).Scale(1, 1.25f, .9f).Translate(0, 3.1f, .55f), stem);
                for (int i = 0; i < 40; i++) { float u = (i + .5f) / 40, a = i * 2.4f, rr = Mathf.Sqrt(u); var n = new Vector3(Mathf.Cos(a) * rr, Mathf.Abs(Mathf.Sin(a)) * rr, Mathf.Sqrt(1 - u)); var p = new Vector3(n.x * 1.02f, 3.4f + n.y * 1.2f, .55f + n.z * .9f); Add(g, World.Stick(p, p + n * .22f, .09f, .02f), fangMat); }
                Eyes(g, .42f, 3.15f, 1.46f, .19f); Maw(g, 2.45f, 1.3f, .62f, .32f);
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * 1f, 2.6f, .3f); Limb(a, stem, Vector3.zero, new Vector3(s * 1.1f, .2f, .7f), .3f, .2f); Limb(a, stem, new Vector3(s * 1.1f, .2f, .7f), new Vector3(s * 1f, -1.2f, 1.7f), .2f, .1f); for (int i = -1; i <= 1; i++) Add(a, World.Stick(new Vector3(s * 1f, -1.2f, 1.7f), new Vector3(s * 1f + i * .35f, -1.9f, 2.2f), .12f, .005f), fangMat); }
                B.r = 2.5f; B.hy = 4.4f; break;
            case 3: // Silkweed: a swollen pod mother trailing clouds of silk
                Add(g, Geo.Sphere(1.6f, 24, 18).Scale(1, 1.45f, 1).Translate(0, 2.6f, 0), leaf);
                for (int i = 0; i < 26; i++) { float a = i * 2.4f, y = 1.1f + (i % 9) * .38f; var n = Ring(a, 1, 0); if (n.z > .4f && y > 1.6f && y < 3.8f) continue; Add(g, World.Stick(n * 1.4f + Vector3.up * y, n * 1.9f + Vector3.up * (y + .1f), .14f, .01f), stem); }
                for (int i = 0; i < 90; i++) { float a = i * 2.4f; var p = Ring(a, rnd(.2f, 1.5f), rnd(3.9f, 5.2f)); if (i % 3 == 0) p = Ring(a, rnd(1.6f, 2.3f), rnd(.2f, 1.6f)); Sc.Ball(rnd(.12f, .34f), bloom, p.x, p.y, p.z, g); }
                for (int i = 0; i < 7; i++) Leaf(g, leaf, new Vector3(0, .9f, 0), Ring(i * .9f, 1, -.15f), 2.6f, 1f);
                Eyes(g, .5f, 3.1f, 1.45f, .2f); Maw(g, 2.2f, 1.4f, .6f, .24f);
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * 1.4f, 3.2f, .2f); Limb(a, stem, Vector3.zero, new Vector3(s * 1f, -.6f, .6f), .26f, .2f); Limb(a, stem, new Vector3(s * 1f, -.6f, .6f), new Vector3(s * .9f, -1.6f, 1.4f), .2f, .14f); Add(a, Geo.Sphere(.45f, 14, 10).Scale(1, 1.7f, 1).Translate(s * .9f, -2.1f, 1.5f), leaf); for (int i = 0; i < 9; i++) Sc.Ball(.18f, bloom, s * .9f + rnd(-.45f, .45f), -2.6f + rnd(-.3f, .3f), 1.5f + rnd(-.4f, .4f), a); }
                B.r = 2.2f; B.hy = 4.8f; break;
            case 4: // Wire Fiber: a crouching weaver of blades and curled wires
                for (int i = 0; i < 34; i++) { float a = i * 2.4f; var dir = Ring(a, 1, rnd(.3f, 1.6f)); if (dir.z > .6f && dir.y < .9f) continue; Leaf(g, leaf, new Vector3(0, 1.8f, 0), dir, rnd(2.2f, 3.6f), .34f); }
                Sc.Ball(1.1f, stem, 0, 1.9f, 0, g);
                Sc.Ball(.62f, fangMat, 0, 2.2f, .9f, g); B.eyes.Add(Sc.Ball(.32f, eyeMat, 0, 2.22f, 1.45f, g)); Sc.Ball(.13f, mawMat, 0, 2.22f, 1.76f, g, .5f, 1.6f, .5f);
                Maw(g, 1.35f, .95f, .55f, .2f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * TAU / 8 + .39f; var p = Ring(a, .8f, 1.8f);
                    var parent = i == 0 || i == 7 ? Arm(p.x, p.y, p.z) : g; var off = parent == g ? Vector3.zero : p;
                    for (int j = 1; j <= 9; j++) { var n = Ring(a + Mathf.Sin(j * 1.3f) * .18f, .8f + j * .26f, Mathf.Max(.06f, 1.8f + Mathf.Sin(j / 9f * Mathf.PI) * 1.6f - j * .2f)); Limb(parent, bloom, p - off, n - off, .11f - j * .008f, .1f - j * .008f); p = n; }
                }
                B.r = 2.6f; B.hy = 3.6f; break;
            case 5: // Frost Hemp: a tall leaf-woman of the frost, with vine tails and fans of leaves
                foreach (var s in new[] { -1f, 1f }) { Limb(g, stem, new Vector3(s * .7f, 0, .2f), new Vector3(s * .45f, 1.5f, 0), .2f, .28f); Limb(g, stem, new Vector3(s * .45f, 1.5f, 0), new Vector3(s * .28f, 2.7f, 0), .28f, .36f); for (int i = 0; i < 4; i++) Add(g, World.Stick(new Vector3(s * .6f, .5f + i * .45f, .15f), new Vector3(s * 1.15f, .8f + i * .45f, .1f), .09f, .005f), bloom); }
                Add(g, Geo.Sphere(.6f, 20, 14).Scale(1, .9f, .75f).Translate(0, 2.8f, 0), leaf);
                Limb(g, leaf, new Vector3(0, 3f, 0), new Vector3(0, 3.9f, .05f), .3f, .55f);
                Add(g, Geo.Sphere(.52f, 20, 16).Scale(.9f, 1.05f, .9f).Translate(0, 4.75f, .1f), leaf);
                Eyes(g, .19f, 4.82f, .56f, .1f); Sc.Box(.26f, .06f, .05f, mawMat, 0, 4.48f, .55f, g);
                for (int i = 0; i < 26; i++) { float a = i * 2.4f; var dir = Ring(a, 1, rnd(-.2f, 1.2f)); if (dir.z > .35f && dir.y < .7f) continue; Leaf(g, i % 3 == 0 ? bloom : leaf, new Vector3(0, 5.05f, -.05f), dir, rnd(1f, 1.9f), .22f); }
                for (int i = 0; i < 9; i++) for (int q = -2; q <= 2; q++) Leaf(g, leaf, new Vector3(0, 2.6f, 0), Ring(i * TAU / 9 + q * .14f, 1, -.9f - Mathf.Abs(q) * .12f), 1.5f - Mathf.Abs(q) * .25f, .2f);
                foreach (var s in new[] { -1f, 1f }) { var p = new Vector3(s * .3f, 2.6f, -.4f); for (int j = 1; j <= 10; j++) { var n = new Vector3(s * (.3f + j * .28f), Mathf.Max(.1f, 2.6f - j * .33f) + Mathf.Sin(j * .9f) * .35f, -.4f - Mathf.Sin(j * .5f) * 1.2f); Limb(g, stem, p, n, .2f - j * .016f, .19f - j * .016f); p = n; } }
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * .65f, 3.85f, 0); Limb(a, leaf, Vector3.zero, new Vector3(s * .65f, -.8f, .15f), .2f, .15f); Limb(a, stem, new Vector3(s * .65f, -.8f, .15f), new Vector3(s * .7f, -1.6f, .9f), .15f, .1f); for (int q = -3; q <= 3; q++) Leaf(a, bloom, new Vector3(s * .7f, -1.6f, .9f), new Vector3(s * .2f + q * .25f, -.7f, .7f), 1.1f - Mathf.Abs(q) * .18f, .14f); }
                B.r = 1.7f; B.hy = 5.6f; break;
            case 6: // Fungus: a toadstool elder with shelf shoulders and cap fists
                Limb(g, stem, new Vector3(0, .1f, 0), new Vector3(0, 3.4f, 0), 1.5f, 1.05f);
                for (int i = 0; i < 9; i++) Limb(g, stem, new Vector3(0, .5f, 0), Ring(i * .7f, 2.3f, .05f), .45f, .12f);
                Add(g, Geo.Sphere(3f, 32, 14, 0, TAU, 0, Mathf.PI / 2).Scale(1, .68f, 1).Translate(0, 3.7f, 0), bloom);
                Add(g, Geo.Cylinder(2.95f, 1.1f, .5f, 32).Translate(0, 3.48f, 0), leaf);
                for (int i = 0; i < 22; i++) { float a = i * 2.4f, u = .25f + (i % 7) * .1f; var p = Ring(a, 3f * Mathf.Sin(u * 1.5f), 3.7f + 2.04f * Mathf.Cos(u * 1.5f)); Sc.Ball(.3f, fangMat, p.x, p.y, p.z, g, 1, .45f, 1); }
                Eyes(g, .45f, 2.6f, 1.14f, .2f); Maw(g, 1.6f, 1.2f, .65f, .35f);
                for (int i = 0; i < 6; i++) { var p = Ring(2.2f + i * .5f, 1.35f, 1f + (i % 3) * .6f); Add(g, Geo.Sphere(.6f - i * .04f, 14, 8, 0, TAU, 0, Mathf.PI / 2).Scale(1, .5f, 1).Translate(p.x, p.y, p.z), bloom); }
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * 1.2f, 2.4f, .2f); Limb(a, stem, Vector3.zero, new Vector3(s * 1.2f, -.4f, .5f), .35f, .26f); Limb(a, stem, new Vector3(s * 1.2f, -.4f, .5f), new Vector3(s * 1.3f, -1.3f, 1.4f), .26f, .3f); Add(a, Geo.Sphere(.75f, 18, 10, 0, TAU, 0, Mathf.PI / 2).Translate(s * 1.3f, -1.4f, 1.45f), bloom); Add(a, Geo.Cylinder(.73f, .3f, .2f, 18).Translate(s * 1.3f, -1.48f, 1.45f), leaf); }
                B.r = 2.8f; B.hy = 5.2f; break;
            case 7: // Viper's Bugloss: a serpent stalk rearing up into a bud that splits into jaws
                for (int i = 0; i < 26; i++) { float a = i * .5f; Sc.Ball(.55f - i * .006f, stem, Mathf.Sin(a) * (2f - i * .03f), .35f + i * .035f, Mathf.Cos(a) * (2f - i * .03f), g); }
                { var p = new Vector3(0, 1.1f, -1f); for (int j = 1; j <= 8; j++) { var n = new Vector3(Mathf.Sin(j * .8f) * .5f, 1.1f + j * .4f, -1f + Mathf.Sin(j / 8f * Mathf.PI * .6f) * 1.3f); Limb(g, stem, p, n, .5f - j * .012f, .48f - j * .012f); Leaf(g, leaf, n, new Vector3(j % 2 == 0 ? 1 : -1, .4f, -.5f), 1.2f, .3f); p = n; } }
                Sc.Ball(1f, stem, 0, 4.5f, .1f, g);
                foreach (var s in new[] { -1f, 1f }) // upper and lower jaw
                {
                    Add(g, Geo.Sphere(1.15f, 24, 14, 0, TAU, 0, Mathf.PI / 2).Scale(1, .6f * s, 1.5f).Translate(0, 4.55f + s * .5f, 1.1f), leaf);
                    Sc.Ball(.8f, bloom, 0, 4.55f + s * .48f, 1.1f, g, 1.2f, .1f, 1.7f);
                    for (int i = 0; i < 15; i++) { float a = (i / 14f - .5f) * 3.6f; var p = new Vector3(Mathf.Sin(a) * 1.1f, 4.55f + s * .5f, 1.1f + Mathf.Cos(a) * 1.65f); Add(g, World.Stick(p, p + new Vector3(0, -s * .48f, .12f), .1f, .005f), fangMat); }
                }
                Eyes(g, .72f, 5.35f, 1.25f, .19f);
                for (int i = 0; i < 7; i++) { var p = Ring((i / 6f - .5f) * 2.6f + Mathf.PI, 1f, 4.9f); var top = p + new Vector3(p.x * .8f, 1.6f, p.z * .5f); Limb(g, stem, p, top, .1f, .03f); for (int j = 0; j < 14; j++) { var q = Vector3.Lerp(p, top, j / 14f) + Ring(j * 2.4f, .2f, 0); Sc.Ball(.13f - j * .005f, bloom, q.x, q.y, q.z, g); } }
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * .5f, 2.6f, -.1f); Limb(a, stem, Vector3.zero, new Vector3(s * 1.6f, .2f, .6f), .2f, .14f); Sc.Ball(.3f, leaf, s * 1.6f, .2f, .6f, a); foreach (var u in new[] { -1f, 1f }) { Add(a, Geo.Sphere(.6f, 14, 8, 0, TAU, 0, Mathf.PI / 2).Scale(.9f, .5f * u, 1.3f).Translate(s * 1.7f, .2f + u * .2f, 1.2f), leaf); for (int i = -2; i <= 2; i++) Add(a, World.Stick(new Vector3(s * 1.7f + i * .2f, .2f + u * .18f, 1.95f - Mathf.Abs(i) * .12f), new Vector3(s * 1.7f + i * .22f, .2f - u * .14f, 2.05f - Mathf.Abs(i) * .12f), .06f, .005f), fangMat); } }
                B.r = 2.4f; B.hy = 5.4f; break;
            case 8: // Firebloom: a huge toothy maw on a writhing bed of tentacles, eyes on stalks
                Add(g, Geo.Sphere(2.1f, 32, 22).Scale(1.1f, .95f, 1).Translate(0, 2.3f, 0), leaf);
                Maw(g, 1.9f, 1.95f, 1.45f, .75f);
                Sc.Ball(.4f, bloom, 0, 1.5f, 2.25f, g, 1.6f, .5f, 2.2f); // tongue
                for (int i = 0; i < 16; i++)
                {
                    float a = i * TAU / 16; var p = Ring(a, 1.6f, 1.2f);
                    for (int j = 1; j <= 6; j++) { var n = Ring(a + Mathf.Sin(j * 1.1f + i) * .25f, 1.6f + j * .34f, Mathf.Max(.08f, 1.2f - j * .28f + (j > 4 ? (j - 4) * .35f : 0))); Limb(g, j > 4 ? bloom : stem, p, n, .3f - j * .04f, .28f - j * .04f); p = n; }
                }
                for (int i = 0; i < 9; i++) { var p = Ring(i * 2.4f, rnd(.3f, 1.5f), 3.8f); var top = new Vector3(p.x * 1.7f, rnd(4.6f, 5.8f), p.z * 1.3f + .4f); Limb(g, stem, p, top, .16f, .09f); Sc.Ball(.26f, fangMat, top.x, top.y, top.z, g); B.eyes.Add(Sc.Ball(.14f, eyeMat, top.x, top.y, top.z + .2f, g)); }
                for (int i = 0; i < 30; i++) { float a = i * 2.4f; var n = Ring(a, 1, rnd(.3f, 1.4f)).normalized; var p = new Vector3(n.x * 2.2f, 2.3f + n.y * 1.9f, n.z * 2f); if (n.z < .6f) Add(g, World.Stick(p, p + n * .7f, .16f, .01f), bloom); }
                Eyes(g, .85f, 3.2f, 1.85f, .2f);
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * 2f, 2.6f, .3f); var p = Vector3.zero; for (int j = 1; j <= 8; j++) { var n = new Vector3(s * (Mathf.Sin(j / 8f * Mathf.PI) * 1.3f), -j * .22f, j * .27f); Limb(a, stem, p, n, .32f - j * .025f, .3f - j * .025f); p = n; } Sc.Ball(.4f, bloom, p.x, p.y, p.z, a); for (int i = 0; i < 7; i++) Add(a, World.Stick(p, p + Ring(i * .9f, .65f, (i % 3 - 1) * .4f), .1f, .005f), bloom); }
                B.r = 3f; B.hy = 5f; break;
            default: // Wild Ginseng: the ancient root sage, bearded and crowned with leaves and red berries
                foreach (var s in new[] { -1f, 1f })
                {
                    Limb(g, stem, new Vector3(s * .5f, 2.6f, 0), new Vector3(s * 1.3f, 1.3f, .3f), .75f, .45f); Limb(g, stem, new Vector3(s * 1.3f, 1.3f, .3f), new Vector3(s * 1.5f, .1f, .5f), .45f, .28f);
                    for (int i = 0; i < 5; i++) Limb(g, stem, new Vector3(s * 1.5f, .2f, .5f), new Vector3(s * 1.5f, .2f, .5f) + Ring(i * 1.25f, 1f, -.15f), .14f, .03f);
                }
                Limb(g, stem, new Vector3(0, 2.3f, 0), new Vector3(0, 4.2f, 0), 1.15f, .85f);
                for (int i = 0; i < 9; i++) Add(g, Geo.Torus(1.08f - i * .04f, .05f, 6, 26).RotateX(Mathf.PI / 2).Translate(0, 2.4f + i * .21f, 0), stem);
                Add(g, Geo.Sphere(.95f, 24, 18).Scale(1, 1.1f, .95f).Translate(0, 5f, .15f), stem);
                Eyes(g, .36f, 5.2f, 1.02f, .15f);
                foreach (var s in new[] { -1f, 1f }) { Limb(g, fangMat, new Vector3(s * .12f, 5.45f, 1.05f), new Vector3(s * .9f, 5.6f, .8f), .12f, .04f); Limb(g, fangMat, new Vector3(s * .1f, 4.7f, 1.1f), new Vector3(s * 1f, 4.1f, 1.25f), .1f, .02f); }
                for (int i = 0; i < 13; i++) { float x = (i - 6) * .12f; var p = new Vector3(x, 4.55f, .95f); for (int j = 1; j <= 5; j++) { var n = new Vector3(x * (1 + j * .16f) + Mathf.Sin(j * 2 + i) * .08f, 4.55f - j * (.4f - Mathf.Abs(i - 6) * .02f), .95f + Mathf.Sin(j / 5f * Mathf.PI) * .5f); Limb(g, fangMat, p, n, .07f - j * .01f, .065f - j * .01f); p = n; } }
                for (int i = 0; i < 9; i++) { var tip = Ring(i * TAU / 9, 1.5f, 6.5f + (i % 2) * .4f); Limb(g, leaf, new Vector3(0, 5.8f, 0), tip, .09f, .05f); for (int q = -2; q <= 2; q++) Leaf(g, leaf, tip, Ring(i * TAU / 9 + q * .55f, 1, .25f), 1.3f - Mathf.Abs(q) * .25f, .45f); }
                for (int i = 0; i < 24; i++) Sc.Ball(.2f, M.Std(0xe0242a, emissive: 0x70080a, rough: .3f), rnd(-.45f, .45f), rnd(6.4f, 7.1f), rnd(-.45f, .45f), g);
                foreach (var s in new[] { -1f, 1f }) { var a = Arm(s * 1f, 3.9f, 0); Limb(a, stem, Vector3.zero, new Vector3(s * 1.4f, -.5f, .3f), .45f, .3f); Limb(a, stem, new Vector3(s * 1.4f, -.5f, .3f), new Vector3(s * 1.7f, -2f, 1.2f), .3f, .22f); for (int i = 0; i < 4; i++) { var mid = new Vector3(s * 1.7f + (i - 1.5f) * .3f, -2.5f, 1.55f); Limb(a, stem, new Vector3(s * 1.7f, -2f, 1.2f), mid, .15f, .08f); Limb(a, stem, mid, mid + new Vector3((i - 1.5f) * .15f, -.55f, .35f), .08f, .02f); } Leaf(a, leaf, new Vector3(s * 1.4f, -.4f, .3f), new Vector3(s, 1, 0), 1.3f, .5f); }
                B.r = 2.6f; B.hy = 6.2f; break;
        }
        B.r *= sc; B.hy *= sc;
    }
}
