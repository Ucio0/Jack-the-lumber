using System.Collections.Generic;
using UnityEngine;
using static R;
using static Kit;

// The lake in your Base: sand and water, shore stones, reeds and lily pads, a wooden pier to fish from, and the fisherman's hut.
// Fish jump now and then. Also builds the fish models (see FishData) used for the jumpers, the drying rack and the catch close-up.
public class Lake
{
    public static Lake I;
    public static readonly Vector2 POS = new Vector2(31, 21), HUT = new Vector2(18, 27), BOB = new Vector2(POS.x - 3.4f, POS.y + .5f);
    public const float RAD = 7;
    static World W { get { return World.I; } }

    readonly Transform grp, jumpGrp, bobber; Material waterMat; string bobMode = "off"; float bobT, bobW, jumpT = 4;
    class Jump { public FishObj f; public float t, x, z, dx, dz, yaw; public bool on; }
    readonly List<Jump> jumpers = new List<Jump>();
    public class FishObj { public Transform g, tail; public float L; }

    public Lake()
    {
        I = this; var V = Village.I;
        grp = Sc.Group(); jumpGrp = Sc.Group(0, 0, 0, grp);
        var skip = new HashSet<Transform> { jumpGrp };
        Water(); Shore(); Pier();
        bobber = Sc.Group(BOB.x, .09f, BOB.y, grp); skip.Add(bobber); bobber.Vis(false);
        Sc.Ball(.1f, M.Std(0xf4f0e6, rough: .4f), 0, 0, 0, bobber); Sc.Ball(.075f, M.Std(0xd8321f, rough: .4f), 0, .05f, 0, bobber); Sc.Cyl(.008f, .008f, .2f, W.black, 0, .2f, 0, bobber, 5);
        skip.Add(Hut());
        for (int i = 0; i < 4; i++) // the fish that jump: one model each, reused
        {
            var sp = FishData.FISH[new[] { 0, 1, 3, 5 }[i]]; var f = MakeFish(sp, (sp.wmin + sp.wmax) / 2, jumpGrp); f.g.Vis(false);
            jumpers.Add(new Jump { f = f });
        }
        V.STATIONS.Add(new Village.Station { id = "fish", x = POS.x - RAD - 1.6f, z = POS.y, r = 2.4f, n = "Fish in the lake" });
        V.STATIONS.Add(new Village.Station { id = "fsell", x = HUT.x, z = HUT.y + 2.1f, r = 2.8f, n = "Fisherman: sell your fish" });
        var ringM = M.Basic(new Color(1, .82f, .25f, .35f), transparent: true);
        foreach (var q in new[] { new Vector2(POS.x - RAD - 1.6f, POS.y), new Vector2(HUT.x, HUT.y + 2.1f) }) Sc.Mesh(Geo.Ring(1.15f, 1.27f, 40), ringM, grp, false).Rot(-Mathf.PI / 2, 0, 0).At(q.x, .05f, q.y);
        Kit.Bake(grp, skip);
        W.baseObjs.Add(grp);
    }

    public void Collide(System.Action<float, float, float> push) { push(POS.x, POS.y, RAD - .2f); push(HUT.x, HUT.y - 1.4f, 2.4f); }

    // ---------- the water
    void Water()
    {
        var sand = Sc.Mesh(Geo.Circle(RAD + 1.7f, 56).RotateX(-Mathf.PI / 2), M.Std(map: Tex.Cloth("#b3996a")), grp, false); sand.At(POS.x, .03f, POS.y);
        var p = new Painter(256, 256); p.FillRect(0, 0, 256, 256, "#3b8fbd");
        for (int i = 0; i < 46; i++) p.Ellipse(rnd(0, 256), rnd(0, 256), rnd(8, 24), rnd(2, 6), 0, new Color(.75f, .91f, 1, rnd(.08f, .24f)));
        p.Mottle(new[] { 16, 64 }, .2f);
        var tex = Tex.Make(p, new Vector2(3, 3));
        waterMat = M.Std(map: tex, rough: .1f, metal: .25f, emissive: 0x0a3350, emissiveIntensity: .4f, transparent: true, opacity: .9f);
        var water = Sc.Mesh(Geo.Circle(RAD, 56).RotateX(-Mathf.PI / 2), waterMat, grp, false); water.At(POS.x, .07f, POS.y);
    }
    void Shore()
    {
        var reed = M.Std(0x4d7a30); var cat = M.Std(0x5a3a22); var pad = M.Std(0x3f7a34); var flower = M.Std(0xff9ab8, rough: .5f);
        for (int i = 0; i < 30; i++)
        {
            float a = i / 30f * TAU + rnd(-.08f, .08f), r = RAD + rnd(.1f, .9f);
            var m = Sc.Mesh(Geo.Dodecahedron(1), W.stoneWall, grp); m.Sc3(rnd(.25f, .6f), rnd(.18f, .4f), rnd(.25f, .55f)); m.At(POS.x + Mathf.Cos(a) * r, .12f, POS.y + Mathf.Sin(a) * r); m.Rot(rnd(0, 3), rnd(0, 3), 0);
        }
        for (int i = 0; i < 34; i++)
        {
            float a = rnd(0, TAU); if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180)) < 24) continue; // keep the pier clear
            float r = RAD + rnd(-.5f, .7f), x = POS.x + Mathf.Cos(a) * r, z = POS.y + Mathf.Sin(a) * r;
            for (int k = 0; k < 3; k++)
            {
                float h = rnd(.9f, 1.6f), px = x + rnd(-.2f, .2f), pz = z + rnd(-.2f, .2f);
                var c = Sc.Cyl(.012f, .02f, h, reed, px, h / 2, pz, grp, 5); c.Rot(rnd(-.12f, .12f), 0, rnd(-.12f, .12f));
                if (k == 0) Sc.Cyl(.03f, .03f, .22f, cat, px, h + .02f, pz, grp, 6);
            }
        }
        for (int i = 0; i < 14; i++)
        {
            float a = rnd(0, TAU), r = rnd(1, RAD - 1.2f); if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180)) < 28 && r > RAD - 3.5f) continue;
            float x = POS.x + Mathf.Cos(a) * r, z = POS.y + Mathf.Sin(a) * r;
            Sc.Cyl(.32f, .32f, .012f, pad, x, .085f, z, grp, 14); if (i % 3 == 0) Sc.Ball(.07f, flower, x + .05f, .12f, z, grp);
        }
    }
    void Pier()
    {
        float px = POS.x - RAD + 1.8f;
        Box(grp, 5.4f, .1f, 1.7f, W.plank, px, .2f, POS.y);
        foreach (var dz in new[] { -.75f, .75f }) foreach (var dx in new[] { -2.4f, -.8f, .8f, 2.4f }) Cyl(grp, .07f, .08f, .5f, W.beam, px + dx, .02f, POS.y + dz, 8);
        foreach (var dz in new[] { -.82f, .82f })
        {
            Box(grp, 5.4f, .06f, .06f, W.beam, px, .85f, POS.y + dz);
            foreach (var dx in new[] { -2.6f, 0, 2.6f }) Cyl(grp, .05f, .05f, .7f, W.beam, px + dx, .55f, POS.y + dz, 8);
        }
        Cyl(grp, .06f, .07f, 1.7f, W.beam, px + 2.7f, 1f, POS.y - .8f); Box(grp, .2f, .26f, .2f, W.glow, px + 2.7f, 1.95f, POS.y - .8f); Cyl(grp, .02f, .18f, .12f, W.black, px + 2.7f, 2.14f, POS.y - .8f);
    }

    // ---------- the fisherman's hut: a shop with a teal roof, an awning, a drying rack and crates
    Transform Hut()
    {
        var g = Sc.Group(HUT.x, 0, HUT.y, grp); g.Sc1(1.2f); var beam = W.beam; int cream = 0xd8c9a8;
        Stones(g, 0, -1.7f, 3.6f, .4f, 1.8f);
        Walls(g, 0, .4f, -1.7f, 3.4f, 2.2f, 1.6f, cream);
        Box(g, 3.7f, .14f, 1.9f, beam, 0, 2.66f, -1.7f);
        Walls(g, 0, 2.7f, -1.75f, 2.6f, .9f, 1.3f, cream);
        Gable(g, 0, 3.6f, -1.75f, 2.6f, 1.4f, 1.3f, Shingle("#2b5a6e"), cream);
        Window(g, 0, 3.15f, -1.08f, 0x2f5a44, .8f);
        Box(g, 2.5f, 1.6f, .08f, W.black, 0, 1.2f, -.9f);
        Awning(g, 0, 2.35f, -.9f, 3.2f, Flat(0x1f6a8a), Flat(0xe8ddc4));
        // the counter, with the fisherman behind it
        Box(g, 2.6f, .12f, .8f, W.plank, 0, .9f, -.3f); foreach (var s in new[] { -1, 1 }) Box(g, .14f, .9f, .6f, beam, s * 1.2f, .45f, -.3f);
        var man = W.Person(M.Std(map: Tex.Weave("#2f5d78", "#0a1820")), "beanie"); man.SetParent(g, false); man.At(.7f, 0, -.95f);
        var rod = Sc.Cyl(.014f, .009f, 2.4f, beam, -1.75f, 1.2f, -.4f, g, 6); rod.Rot(0, 0, .18f);
        // the drying rack: fish hang head down from a beam
        Box(g, 3f, .05f, .05f, beam, 0, 2.3f, -.55f);
        var rack = new[] { 0, 6, 7, 2, 3 };
        for (int k = 0; k < rack.Length; k++)
        {
            var sp = FishData.FISH[rack[k]]; var f = MakeFish(sp, sp.wmin + (sp.wmax - sp.wmin) * (.2f + .12f * k), g);
            f.g.Rot(0, 0, -Mathf.PI / 2).At(-1.2f + k * .6f, 2.28f - f.L * .5f, -.55f);
        }
        Crate(g, -2.1f, 0, -.9f); Barrel(g, 2.1f, -.9f, .9f); Crate(g, 2.2f, 0, .1f, .5f);
        Emblem(g, "fish", 0, 4.3f, -.8f);
        Board(g, "FISHERMAN", 0, 2.75f, -.02f, .65f).text = "Buys your catch";
        return man;
    }

    // ---------- fish models: a textured body, a tail, fins and eyes, plus whiskers, horns, spikes and glow for the rarer ones
    static readonly Dictionary<string, Texture2D> fishTex = new Dictionary<string, Texture2D>();
    static Texture2D FishTex(FishData.Sp sp)
    {
        if (fishTex.TryGetValue(sp.n, out var t)) return t;
        var p = new Painter(512, 256); var top = Painter.Hex(sp.top); var bel = Painter.Hex(sp.bel);
        p.LinearRectV(0, 256, 0, 0, 512, 256, new[] { 0f, .52f, .8f, 1f }, new[] { top, top, bel, bel });
        var mk = Painter.Hex(sp.mk ?? "#00000066"); var mk2 = sp.mk2 != null ? Painter.Hex(sp.mk2) : mk;
        switch (sp.pat)
        {
            case "bands": for (float x = 0; x < 512; x += 512 / 20f) p.FillRect(x, 0, 512 / 52f, 256 * .64f, mk); break;
            case "spots": for (int i = 0; i < 110; i++) { float r = rnd(2, 6); p.Ellipse(rnd(0, 512), rnd(0, 180), r, r, 0, i % 5 != 0 ? mk : mk2); } break;
            case "scales": for (int y = 0; y < 200; y += 18) for (int x = (y / 18 % 2) * 12; x < 512; x += 24) p.Ellipse(x, y, 10, 7, 0, mk); break;
            case "patches": for (int i = 0; i < 26; i++) p.Ellipse(rnd(0, 512), rnd(0, 165), rnd(14, 42), rnd(10, 26), rnd(0, 3), i % 3 != 0 ? mk : mk2); break;
            case "stripe": p.FillRect(0, 115, 512, 18, mk); break;
            case "glowlines": for (float x = 0; x < 512; x += 512 / 16f) p.FillRect(x, 50, 8, 128, mk); break;
        }
        p.Mottle(new[] { 16, 64 }, .22f);
        return fishTex[sp.n] = Tex.Make(p);
    }
    static readonly Dictionary<string, Material[]> fishMat = new Dictionary<string, Material[]>();
    public static FishObj MakeFish(FishData.Sp sp, float wt, Transform parent)
    {
        float t = sp.wmax > sp.wmin ? Mathf.Clamp01((wt - sp.wmin) / (sp.wmax - sp.wmin)) : .5f, L = sp.len * (.72f + .56f * t), H = L * sp.hh, Wd = Mathf.Max(H * .55f, .035f);
        var g = Sc.Group(0, 0, 0, parent); string ex = sp.ext ?? "";
        if (!fishMat.TryGetValue(sp.n, out var mats))
        {
            var tx = FishTex(sp);
            var body = ex.Contains("glow") ? M.Std(map: tx, rough: .3f, metal: .1f, emissive: 0xffffff, emissiveMap: tx, emissiveIntensity: .42f) : M.Std(map: tx, rough: .34f, metal: .14f);
            var fin = M.Std(FishData.HexInt(sp.fin), rough: .55f, doubleSide: true, transparent: true, opacity: .93f);
            fishMat[sp.n] = mats = new[] { body, fin, M.Std(0xffffff, rough: .2f), M.Std(0x050505, rough: .2f) };
        }
        Material bodyM = mats[0], finM = mats[1], eyeW = mats[2], eyeP = mats[3];
        Sc.Mesh(Geo.Sphere(.5f, 28, 18), bodyM, g, false).Sc3(L, H, Wd);
        var tail = Sc.Group(-L * .45f, 0, 0, g);
        Sc.Mesh(Geo.Cone(Mathf.Max(H * .72f, .03f), L * .32f, 3), finM, tail, false).Rot(0, 0, -Mathf.PI / 2).At(-L * .14f, 0, 0).Sc3(1, 1, .2f);
        Sc.Mesh(Geo.Cone(Mathf.Max(H * .3f, .02f), H * .55f, 4), finM, g, false).At(-L * .04f, H * .55f, 0).Sc3(1, 1, .16f);
        foreach (var s in new[] { -1, 1 }) Sc.Mesh(Geo.Sphere(1, 10, 8), finM, g, false).Sc3(L * .1f, H * .04f, H * .2f).At(L * .2f, -H * .16f, s * Wd * .52f).Rot(s * .5f, 0, -.35f);
        float er = Mathf.Max(H * .09f, .011f);
        foreach (var s in new[] { -1, 1 }) { Sc.Ball(er, eyeW, L * .35f, H * .1f, s * Wd * .36f, g); Sc.Ball(er * .6f, eyeP, L * .36f, H * .1f, s * (Wd * .36f + er * .55f), g); }
        if (ex.Contains("whisk")) foreach (var s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) Sc.Mesh(Geo.Cylinder(.005f, .003f, L * .24f, 5), finM, g, false).Rot(s * .7f, 0, Mathf.PI / 2 + (k == 1 ? .3f : -.1f)).At(L * .52f, -H * .12f - k * H * .08f, s * Wd * .22f);
        if (ex.Contains("horn")) Sc.Mesh(Geo.Cone(Mathf.Max(H * .09f, .012f), L * .2f, 6), finM, g, false).Rot(0, 0, -1.15f).At(L * .42f, H * .5f, 0);
        if (ex.Contains("crown")) for (int i = 0; i < 5; i++) Sc.Mesh(Geo.Cone(Mathf.Max(H * .05f, .01f), H * .3f, 5), W.gold, g, false).At(L * .3f, H * .5f + (2 - Mathf.Abs(i - 2)) * H * .04f, (i - 2) * Wd * .14f);
        if (ex.Contains("snout")) Sc.Mesh(Geo.Cone(H * .26f, L * .2f, 8), finM, g, false).Rot(0, 0, -Mathf.PI / 2).At(L * .58f, -H * .04f, 0).Sc3(1, 1, .8f);
        if (ex.Contains("spike"))
            for (int i = 0; i < 8; i++)
            {
                float x = L * (.32f - i * .085f), y = H * .5f * Mathf.Sqrt(Mathf.Max(.05f, 1 - Mathf.Pow(x / (L * .5f), 2)));
                Sc.Mesh(Geo.Cone(Mathf.Max(H * .06f, .01f), H * .3f, 5), finM, g, false).At(x, y, 0).Rot(0, 0, .25f);
            }
        if (ex.Contains("lure"))
        {
            Sc.Mesh(Geo.Cylinder(.006f, .006f, L * .34f, 5), eyeP, g, false).Rot(0, 0, -.9f).At(L * .38f, H * .7f, 0);
            Sc.Ball(Mathf.Max(H * .08f, .015f), M.Std(0xfff2a0, emissive: 0xffe070, emissiveIntensity: 1), L * .52f, H * .9f, 0, g);
        }
        return new FishObj { g = g, tail = tail, L = L };
    }

    // ---------- the bobber on the water while you fish
    public void Bob(string mode)
    {
        bobMode = mode; if (mode == "off") return;
        bobT = 0; bobW = 0;
        if (mode == "cast") { var me = Game.me; me.yaw = Mathf.Atan2(-(BOB.x - me.x), -(BOB.y - me.z)); me.pitch = -.2f; }
        Snd.Play("splash");
    }

    public static void Tick(float dt) { if (I != null) I.Step(dt); }
    void Step(float dt)
    {
        float clock = Game.clock; bool vis = Game.realm == "base";
        waterMat.SetTextureOffset("_MainTex", new Vector2(clock * .012f, clock * .007f));
        bobber.Vis(vis && bobMode != "off");
        if (vis && bobMode != "off")
        {
            bobT += dt; bobW -= dt; bool bite = bobMode == "bite";
            bobber.At(BOB.x, .09f + Mathf.Sin(clock * 2.4f) * .012f - (bite ? .04f + Mathf.Abs(Mathf.Sin(bobT * 13)) * .07f : 0), BOB.y);
            if (bobW <= 0) { bobW = bite ? .45f : 1.7f; FX.I.Wave(BOB.x, BOB.y, 0xcfeaff, bite ? 1.1f : .7f); }
        }
        if (!vis) { foreach (var j in jumpers) if (j.on) { j.on = false; j.f.g.Vis(false); } return; }
        if (!Game.menu && Game.cine == null && hypot(Game.me.x - POS.x, Game.me.z - POS.y) < 40 && (jumpT -= dt) <= 0)
        {
            jumpT = rnd(3.5f, 9);
            var j = jumpers.Find(q => !q.on);
            if (j != null)
            {
                float a = rnd(0, TAU), r = rnd(0, RAD - 3.2f), da = rnd(0, TAU);
                j.on = true; j.t = 0; j.x = POS.x + Mathf.Cos(a) * r; j.z = POS.y + Mathf.Sin(a) * r; j.dx = Mathf.Cos(da) * 2.4f; j.dz = Mathf.Sin(da) * 2.4f; j.yaw = -da; j.f.g.Vis(true);
                FX.I.Wave(j.x, j.z, 0xffffff, 1.3f); Snd.Play("splash", .5f);
            }
        }
        foreach (var j in jumpers)
        {
            if (!j.on) continue;
            j.t += dt / 1.15f; float u = Mathf.Min(1, j.t);
            j.f.g.At(j.x + j.dx * u, .1f + Mathf.Sin(u * Mathf.PI) * 1.15f, j.z + j.dz * u).Rot(0, j.yaw, .85f * Mathf.Cos(u * Mathf.PI));
            j.f.tail.Rot(0, Mathf.Sin(j.t * 30) * .5f, 0);
            if (j.t >= 1) { j.on = false; j.f.g.Vis(false); FX.I.Wave(j.x + j.dx, j.z + j.dz, 0xffffff, 1.5f); Snd.Play("splash", .5f); }
        }
    }
}
