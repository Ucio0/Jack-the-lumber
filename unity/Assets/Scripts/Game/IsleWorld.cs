using System;
using System.Collections.Generic;
using UnityEngine;
using static Data;
using static R;

// The Lost Isles: a ring of fifteen sandy islands with the sea behind them, the scenery of each one, the buried treasure and the trader's hut.
public partial class World
{
    public List<Node> digs = new List<Node>();
    public List<Transform> dIsle = new List<Transform>();
    public static readonly Vector2 ISLE_GATE = new Vector2(-10.5f, -16);
    public static readonly List<Vector3> isleSolid = new List<Vector3>(); // x = x, y = radius, z = z
    const int DIGN = 8; // buried treasures per district
    List<Node>[] allNodes;
    public List<Node>[] all { get { return allNodes ?? (allNodes = new[] { trees, rocks, herbs, digs }); } }
    public List<Node> NodesOf(string rl) { return rl == "isle" ? digs : rl == "mine" ? rocks : rl == "herb" ? herbs : trees; }

    Texture2D sandTex, sandN; Transform isleAll; readonly Transform[] isleDist = new Transform[NR]; readonly Material[] sandMats = new Material[NR], moundMats = new Material[NR]; readonly MeshRenderer[] sandR = new MeshRenderer[NR];
    Material trunkM, frondM, frondDry, jungleM, fernM, ruinM, mossM, sandstoneM, ashM, boneM, driftM, canvasM, bambooM, coralA, coralB, flameM, goldM, redM, holeM, glowM, shellM;
    System.Random irng = new System.Random(77); // always the same islands, so a treasure map still points at the right spot after a reload
    float Ir(float a, float b) { return a + (float)irng.NextDouble() * (b - a); }
    int Ii(int n) { return irng.Next(n); }

    // ---------- materials and textures
    void IsleMats()
    {
        var p = new Painter(256, 256); p.FillRect(0, 0, 256, 256, "#f4ecd8");
        p.Speck(2600, new[] { "#d8c8a0", "#fffaf0", "#c4b084", "#ffffff" }, 1, 2); p.Mottle(new[] { 8, 32, 64 }, .14f);
        for (int i = 0; i < 9; i++) { var l = new List<Vector2>(); float y = i * 28.4f + 10; for (int x = -8; x <= 264; x += 8) l.Add(new Vector2(x, y + Mathf.Sin(x / 256f * TAU * 2 + i) * 5)); p.Stroke(l, 3, Painter.Hex("#d2be9040")); } // ripples left by the wind
        sandTex = Tex.Make(p, new Vector2(24, 24)); sandN = Tex.Normals(p, sandTex, 1.2f);
        trunkM = M.Std(0xa98a62, Tex.bark, Tex.barkN, rough: .9f);
        frondM = M.Std(0x5fae3c, rough: .7f, doubleSide: true, vcol: true, wind: true, emissive: 0x0c1a04); frondDry = M.Std(0xb09a52, rough: .9f, doubleSide: true, vcol: true, wind: true);
        jungleM = LeafMat(Tex.oakLeaf, 0x6cc850); fernM = M.Std(0x3f9a3a, rough: .8f, doubleSide: true);
        ruinM = M.Std(0xb8b096, Tex.stone, Tex.stoneN, rough: .95f); mossM = M.Std(0x6a8a48, rough: 1); sandstoneM = M.Std(0xcdb487, Tex.stone, Tex.stoneN, rough: .9f, vcol: true); ashM = M.Std(0x4a4244, Tex.stone, Tex.stoneN, rough: .85f, vcol: true);
        boneM = M.Std(0xeee4cc, rough: .7f); driftM = M.Std(0xb8a68c, Tex.bark, Tex.barkN, rough: .95f); canvasM = M.Std(0xe6dcc0, Tex.Cloth("#e8e0d0"), rough: .95f, doubleSide: true);
        bambooM = M.Std(0x9ab84a, rough: .55f); coralA = M.Std(0xff7a6a, rough: .7f); coralB = M.Std(0xffb04a, rough: .7f); flameM = M.Std(0xffb040, emissive: 0xff7a20, emissiveIntensity: 1.6f);
        goldM = M.Std(0xffcf4a, metal: .85f, rough: .25f, emissive: 0x3a2800); redM = M.Std(0xc8281e, rough: .7f, emissive: 0x300604); shellM = M.Std(0xf6e6dc, rough: .4f);
        holeM = M.Std(0x2a1d12, rough: 1, offset: -4); glowM = M.Basic(new Color(1, .82f, .4f, .45f), transparent: true, additive: true, map: Tex.soft, depthWrite: false);
    }

    // ---------- plants
    // a palm crown: arched ribs with two rows of leaflets hanging from each
    Geo Fronds(int n, float len)
    {
        var g = new Geo { idx = new List<int>(), col = new List<Color>() };
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 no, float s0, float s1)
        {
            int o = g.pos.Count; g.pos.Add(a); g.pos.Add(b); g.pos.Add(c);
            for (int k = 0; k < 3; k++) { g.nrm.Add(no); g.uv.Add(new Vector2(k == 1 ? 1 : 0, k == 2 ? 1 : 0)); float s = k == 2 ? s1 : s0; g.col.Add(new Color(s, s, s)); }
            g.idx.Add(o); g.idx.Add(o + 1); g.idx.Add(o + 2);
        }
        for (int f = 0; f < n; f++)
        {
            float a = f * TAU / n + Ir(-.2f, .2f), L = len * Ir(.85f, 1.1f), lift = f % 3 == 0 ? .75f : Ir(.25f, .5f); var d = V(Mathf.Sin(a), 0, Mathf.Cos(a)); var side = V(d.z, 0, -d.x);
            Vector3 Rib(float u) { return d * (L * u) + V(0, L * (lift * u - (lift + .55f) * u * u), 0); }
            const int N = 11;
            for (int i = 0; i < N; i++)
            {
                float u = i / (float)N, w = L * .26f * Mathf.Sin(Mathf.Clamp01(u * .9f + .12f) * Mathf.PI) + .05f, sh = .6f + .4f * u;
                Vector3 p0 = Rib(u), p1 = Rib(u + 1.15f / N);
                foreach (var s in new[] { -1f, 1f }) Tri(p0, p1, Vector3.Lerp(p0, p1, .9f) + side * (s * w) + d * (w * .45f) + V(0, -w * .5f, 0), (Vector3.up * 1.2f + side * (s * .5f) + d * .3f).normalized, sh * .75f, sh * 1.15f);
            }
        }
        return g;
    }
    readonly List<(Geo trunk, Geo crown, Vector3 top)> palms = new List<(Geo, Geo, Vector3)>(); Geo fernG, tuftG;
    void IslePlants()
    {
        for (int v = 0; v < 4; v++)
        {
            float h = 4.6f + v * .8f, lean = .5f + v * .35f; var parts = new List<Geo>(); Vector3 At(float u) { return V(lean * u * u * 1.6f, h * u, 0); }
            for (int i = 0; i < 9; i++) { float r = .19f - i * .008f; parts.Add(Limb(At(i / 9f), At((i + 1) / 9f), r + (i == 0 ? .08f : .025f), r)); }
            palms.Add((Geo.Merge(parts), Fronds(10, 2.5f), At(1)));
        }
        var fern = new List<Geo>(); for (int i = 0; i < 9; i++) { var d = Around(i * .7f, 1, .75f); fern.Add(Blade(V(0, .05f, 0), d, .75f, .16f)); fern.Add(Blade(V(0, .05f, 0) + d.normalized * .6f, V(d.x, -.15f, d.z), .55f, .13f)); }
        fernG = Geo.Merge(fern);
        var tuft = new List<Geo>(); for (int i = 0; i < 12; i++) tuft.Add(Blade(Around(i * 2.4f, .08f, 0), Around(i * 2.4f, .45f, 1.1f), .35f + i % 4 * .11f, .035f));
        tuftG = Geo.Merge(tuft);
    }
    void Palm(Transform p, float x, float z, float s = 1, bool dry = false)
    {
        var q = palms[Ii(palms.Count)]; var g = Sc.Group(x, 0, z, p); g.RotY(Ir(0, TAU)); g.Sc1(s);
        Sc.Mesh(q.trunk, trunkM, g); Sc.Mesh(q.crown, dry ? frondDry : frondM, g).At(q.top.x, q.top.y, q.top.z);
        for (int i = 0; i < 4; i++) Sc.Ball(.13f, driftM, q.top.x + Mathf.Sin(i * 1.7f) * .2f, q.top.y - .16f, Mathf.Cos(i * 1.7f) * .2f, g);
        isleSolid.Add(V(x, .5f * s, z));
    }
    void JungleTree(Transform p, float x, float z)
    {
        int v = Ii(NV); float s = Ir(.75f, 1.1f); var g = Sc.Group(x, 0, z, p); g.RotY(Ir(0, TAU)); g.Sc1(s); Sc.Mesh(trunkVar[1][v], barkMats[1], g); Sc.Mesh(crownVar[1][v], jungleM, g);
        for (int i = 0; i < 4; i++) { float a = Ir(0, TAU), r = Ir(1.2f, 2.6f), l = Ir(1.4f, 2.8f); Sc.Cyl(.025f, .02f, l, fernM, Mathf.Sin(a) * r, 5.4f - l / 2, Mathf.Cos(a) * r, g, 5); } // hanging vines
        isleSolid.Add(V(x, .8f * s, z));
    }
    void Bamboo(Transform p, float x, float z)
    {
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, r = .12f + i * .085f, h = Ir(4, 6.8f), bx = x + Mathf.Sin(a) * r, bz = z + Mathf.Cos(a) * r, tx = Ir(-.09f, .09f), tz = Ir(-.09f, .09f); var g = Sc.Group(bx, 0, bz, p); g.Rot(tx, 0, tz);
            Sc.Cyl(.055f, .075f, h, bambooM, 0, h / 2, 0, g, 7); for (int k = 1; k < 7; k++) Sc.Cyl(.085f, .085f, .035f, mossM, 0, h * k / 7f, 0, g, 7);
            for (int k = 0; k < 6; k++) Sc.Mesh(Blade(V(0, h * (.55f + k * .08f), 0), Around(k * 2.1f + i, 1, -.25f), .8f, .11f), fernM, g);
        }
        isleSolid.Add(V(x, 1.1f, z));
    }
    void Fern(Transform p, float x, float z) { var m = Sc.Mesh(fernG, fernM, p); m.At(x, 0, z); m.RotY(Ir(0, TAU)); m.Sc1(Ir(.8f, 1.5f)); }
    void Tuft(Transform p, float x, float z) { var m = Sc.Mesh(tuftG, bambooM, p, false); m.At(x, 0, z); m.RotY(Ir(0, TAU)); m.Sc1(Ir(.7f, 1.3f)); }

    // ---------- stones, wood and bones
    void Boulder(Transform p, float x, float z, float s, Material m) { var o = Sc.Mesh(rockVar[Ii(rockVar.Length)], m, p); o.At(x, .3f * s, z); o.Sc3(s, s * Ir(.7f, 1.1f), s * Ir(.85f, 1.1f)); o.RotY(Ir(0, TAU)); isleSolid.Add(V(x, .85f * s, z)); }
    void Driftwood(Transform p, float x, float z)
    {
        float l = Ir(2, 3.4f); var g = Sc.Group(x, .16f, z, p); g.RotY(Ir(0, TAU)); Sc.Cyl(.1f, .19f, l, driftM, 0, 0, 0, g, 9).Rot(Mathf.PI / 2, 0, 0);
        Sc.Mesh(Limb(V(0, 0, l * .15f), V(.55f, .5f, l * .32f), .08f, .02f), driftM, g); Sc.Mesh(Limb(V(0, 0, -l * .2f), V(-.4f, .35f, -l * .05f), .07f, .02f), driftM, g);
    }
    void Shells(Transform p, float x, float z)
    {
        for (int i = 0; i < 3; i++) { var o = Sc.Mesh(Geo.Sphere(.09f, 9, 5, 0, TAU, 0, Mathf.PI / 2), i == 1 ? coralB : shellM, p, false); o.At(x + Ir(-.7f, .7f), .01f, z + Ir(-.7f, .7f)); o.Sc3(1, .6f, 1.25f); o.RotY(Ir(0, TAU)); }
        if (Ii(2) == 0) { var s = Sc.Group(x, .03f, z, p); for (int i = 0; i < 5; i++) Sc.Mesh(Blade(Vector3.zero, Around(i * TAU / 5, 1, 0), .2f, .09f), coralA, s, false).Sc3(1, 2.5f, 1); } // a starfish
    }
    void Coral(Transform p, float x, float z, float s)
    {
        var g = Sc.Group(x, 0, z, p); g.Sc1(s); var m = Ii(2) == 0 ? coralA : coralB; var l = new List<Geo>();
        for (int i = 0; i < 7; i++) { var a = Around(i * .9f, .16f + i % 3 * .1f, .55f + i % 2 * .2f); l.Add(Limb(V(0, 0, 0), a, .09f, .055f)); for (int k = 0; k < 2; k++) { var b = a + Around(i * .9f + k * 1.6f - .8f, .28f, .35f); l.Add(Limb(a, b, .055f, .035f)); l.Add(Dot(b, .06f)); } }
        Sc.Mesh(Geo.Merge(l), m, g); isleSolid.Add(V(x, .45f * s, z));
    }
    void Column(Transform p, float x, float z, float h, bool broken)
    {
        var g = Sc.Group(x, 0, z, p); g.RotY(Ir(0, 1.5f)); Sc.Box(1.25f, .35f, 1.25f, ruinM, 0, .17f, 0, g); int n = Mathf.Max(1, Mathf.RoundToInt(h / .95f));
        for (int i = 0; i < n; i++) Sc.Cyl(.42f, .45f, .97f, ruinM, Ir(-.03f, .03f), .35f + .485f + i * .95f, Ir(-.03f, .03f), g, 12);
        if (!broken) Sc.Box(1.15f, .32f, 1.15f, ruinM, 0, .5f + n * .95f, 0, g); else Sc.Cyl(.42f, .42f, 1.1f, ruinM, 1.3f, .4f, .5f, g, 12).Rot(Mathf.PI / 2, 0, .6f);
        Sc.Ball(.5f, mossM, .1f, .35f + n * .95f * (broken ? 1 : .55f), .06f, g, 1, .35f, 1); isleSolid.Add(V(x, .8f, z));
    }
    // a stone face half sunk in the sand
    void Statue(Transform p, float x, float z, float s, Material m)
    {
        var g = Sc.Group(x, 0, z, p); g.Sc1(s); g.Rot(Ir(-.08f, .08f), Mathf.Atan2(-x, -z) + Ir(-.4f, .4f), Ir(-.1f, .1f));
        Sc.Box(1.5f, 2.6f, 1.2f, m, 0, 1.1f, 0, g); Sc.Box(1.7f, .4f, 1.35f, m, 0, 2.05f, .05f, g); Sc.Box(.4f, 1f, .35f, m, 0, 1.4f, .68f, g); Sc.Box(.95f, .18f, .2f, m, 0, .7f, .62f, g); Sc.Box(1.3f, .3f, 1.05f, m, 0, 2.55f, 0, g);
        foreach (var k in new[] { -1, 1 }) { Sc.Box(.34f, .22f, .1f, black, k * .42f, 1.72f, .6f, g); Sc.Box(.2f, .9f, .5f, m, k * .82f, 1.45f, 0, g); }
        Sc.Ball(.7f, mossM, .1f, 2.7f, 0, g, 1, .2f, .8f); isleSolid.Add(V(x, 1.2f * s, z));
    }
    void Archway(Transform p, float x, float z, float ry)
    {
        var g = Sc.Group(x, 0, z, p); g.RotY(ry); foreach (var k in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) Sc.Box(1 + Ir(-.08f, .08f), .95f, 1, ruinM, k * 1.9f, .47f + i * .95f, Ir(-.05f, .05f), g); isleSolid.Add(V(x + Mathf.Cos(ry) * k * 1.9f, .85f, z - Mathf.Sin(ry) * k * 1.9f)); }
        Sc.Box(5.2f, .8f, 1.15f, ruinM, 0, 4.2f, 0, g).Rot(0, 0, .03f); Sc.Box(3.4f, .5f, .9f, ruinM, -.2f, 4.85f, 0, g); Sc.Ball(.8f, mossM, 1.2f, 4.65f, 0, g, 1.4f, .3f, .8f);
    }
    void Pyramid(Transform p, float x, float z, float s, bool gold)
    {
        var g = Sc.Group(x, 0, z, p); g.Sc1(s); g.RotY(Mathf.Atan2(-x, -z)); for (int i = 0; i < 6; i++) Sc.Box(8 - i * 1.25f, 1, 8 - i * 1.25f, i % 2 == 0 ? ruinM : sandstoneM, 0, .5f + i, 0, g);
        for (int i = 0; i < 12; i++) Sc.Box(1.7f, .5f, .5f, ruinM, 0, .25f + i * .5f, 4.4f - i * .31f, g); // the stairs
        Sc.Box(1.5f, 1.3f, 1.5f, ruinM, 0, 6.6f, 0, g); Sc.Box(.7f, 1, .1f, black, 0, 6.5f, .76f, g); Sc.Mesh(Geo.Cylinder(0, 1.25f, .9f, 4).RotateY(Mathf.PI / 4), gold ? goldM : ruinM, g).At(0, 7.7f, 0);
        isleSolid.Add(V(x, 5.1f * s, z));
    }
    void Wreck(Transform p, float x, float z, float ry)
    {
        var g = Sc.Group(x, -.35f, z, p); g.Rot(0, ry, 0); var h = Sc.Group(0, 0, 0, g); h.Rot(.05f, 0, .28f); Sc.Box(.3f, .3f, 9.5f, beam, 0, .2f, 0, h);
        for (int i = -5; i <= 5; i++)
        {
            float k = 1 - Mathf.Pow(Mathf.Abs(i) / 6.2f, 2.2f); foreach (var s in new[] { -1, 1 })
            {
                var a = V(0, .2f, i * .85f); var b = V(s * 1.5f * k, .9f, i * .85f); var c = V(s * 1.9f * k, 2.5f, i * .85f); Sc.Mesh(Limb(a, b, .11f, .1f), beam, h); if (s < 0 || i % 2 == 0) Sc.Mesh(Limb(b, c, .1f, .07f), beam, h);
                if (i < 5) for (int r = 0; r < (s < 0 ? 5 : i > 0 ? 1 : 3); r++) // planks from rib to rib, most of them gone on the open side
                    { float k2 = 1 - Mathf.Pow(Mathf.Abs(i + 1) / 6.2f, 2.2f), y = .45f + r * .43f, w = Mathf.Lerp(1, 1.9f, r / 4f); if (Ii(7) == 0) continue; var q0 = V(s * w * k, y, i * .85f); var q1 = V(s * w * k2, y, (i + 1) * .85f); var d = q1 - q0; var pl = Sc.Box(.07f, .36f, d.magnitude + .08f, plank, (q0.x + q1.x) / 2, y, (q0.z + q1.z) / 2, h); pl.localRotation = Quaternion.LookRotation(d) * Quaternion.AngleAxis(s * -22, Vector3.forward); }
            }
        }
        Sc.Cyl(.11f, .17f, 6.5f, beam, 0, 3.2f, -.5f, h, 9); Sc.Cyl(.07f, .07f, 3.6f, beam, 0, 4.9f, -.5f, h, 8).Rot(0, 0, Mathf.PI / 2); var sail = Sc.Mesh(Geo.Plane(3, 2.6f, 6, 5), canvasM, h); sail.At(.15f, 3.55f, -.42f); sail.Rot(.12f, 0, -.05f);
        for (int i = -1; i <= 1; i++) isleSolid.Add(V(x + Mathf.Sin(ry) * i * 3, 1.9f, z + Mathf.Cos(ry) * i * 3));
    }
    void SkullRock(Transform p, float x, float z, float s)
    {
        var g = Sc.Group(x, 0, z, p); g.Sc1(s); g.RotY(Mathf.Atan2(-x, -z)); Sc.Mesh(shardGeo, sandstoneM, g).At(0, 2.5f, 0).Sc3(2.2f, 2.1f, 2.1f); Sc.Mesh(shardGeo, sandstoneM, g).At(0, .8f, .5f).Sc3(1.5f, 1.1f, 1.4f);
        foreach (var k in new[] { -1, 1 }) { Sc.Ball(.55f, black, k * .8f, 2.4f, 1.65f, g, 1, 1.1f, .5f); Sc.Mesh(shardGeo, sandstoneM, g).At(k * 1.5f, 1.4f, .9f).Sc3(.7f, .6f, .7f); }
        Sc.Mesh(Geo.Cone(.28f, .55f, 3), black, g).At(0, 1.65f, 1.95f); for (int i = -2; i <= 2; i++) Sc.Box(.34f, .55f, .3f, boneM, i * .42f, .85f, 1.85f - Mathf.Abs(i) * .1f, g); isleSolid.Add(V(x, 2.2f * s, z));
    }
    void WhaleBones(Transform p, float x, float z, float ry)
    {
        var g = Sc.Group(x, 0, z, p); g.RotY(ry); for (int i = 0; i < 8; i++) Sc.Ball(.24f, boneM, 0, .2f, -3 + i * .85f, g, 1, .8f, 1.3f);
        for (int i = 0; i < 6; i++) foreach (var s in new[] { -1, 1 }) { float h = 2 - Mathf.Abs(i - 2) * .35f; var a = V(0, .25f, -2.4f + i * .8f); var b = V(s * 1.2f, h * .75f, a.z); Sc.Mesh(Limb(a, b, .09f, .075f), boneM, g); Sc.Mesh(Limb(b, V(s * .75f, h * 1.35f, a.z + .1f), .075f, .03f), boneM, g); }
        for (int i = -1; i <= 1; i++) isleSolid.Add(V(x + Mathf.Sin(ry) * i * 1.9f, .7f, z + Mathf.Cos(ry) * i * 1.9f));
    }
    void Pond(Transform p, float x, float z, float r)
    {
        var w = new Material(M.Sh("TT/Water")); w.SetVector("_Center", new Vector4(x, -z, 0, r)); w.SetVector("_Flow", new Vector4(.15f, .1f, 0, 0)); Sc.Mesh(Geo.Circle(r, 48).RotateX(-Mathf.PI / 2), w, p, false).At(x, .05f, z);
        for (int i = 0; i < 18; i++) { float a = i * TAU / 18, s = Ir(.3f, .55f); var o = Sc.Mesh(rockVar[Ii(rockVar.Length)], sandstoneM, p); o.At(x + Mathf.Sin(a) * (r + .15f), .1f, z + Mathf.Cos(a) * (r + .15f)); o.Sc3(s, s * .6f, s); o.RotY(a * 3); }
        isleSolid.Add(V(x, r + .35f, z));
    }
    void Rowboat(Transform p, float x, float z)
    {
        var g = Sc.Group(x, .1f, z, p); g.Rot(0, Ir(0, TAU), .16f); foreach (var s in new[] { -1, 1 }) for (int r = 0; r < 3; r++) for (int i = -2; i < 3; i++) { float k = 1 - Mathf.Pow(Mathf.Abs(i) / 3.1f, 2); Sc.Box(.05f, .2f, .72f, r == 2 ? redM : plank, s * (.42f + r * .11f) * k, .14f + r * .18f, i * .68f, g).Rot(0, -s * i * .16f, s * -.3f); }
        Sc.Box(.7f, .06f, 3.2f, plank, 0, .06f, 0, g); foreach (var q in new[] { -.7f, .7f }) Sc.Box(1.05f, .06f, .28f, plank, 0, .42f, q, g); isleSolid.Add(V(x, 1.1f, z));
    }
    void Torch(Transform p, float x, float z) { Sc.Cyl(.05f, .07f, 2.1f, bambooM, x, 1.05f, z, p, 7); Sc.Cyl(.15f, .09f, .28f, beam, x, 2.15f, z, p, 9); Sc.Mesh(Geo.Cone(.12f, .42f, 7), flameM, p, false).At(x, 2.47f, z); isleSolid.Add(V(x, .35f, z)); }

    // ---------- the fifteen islands
    void IsleScenery()
    {
        isleSolid.Clear(); IsleMats(); IslePlants(); isleAll = Sc.Group();
        // the sea all round, a strip of wet sand and a few far islands
        var sea = new Material(M.Sh("TT/Water")); sea.SetVector("_Center", new Vector4(0, 0, 0, -(ROUT + 1.2f))); sea.SetVector("_Flow", new Vector4(.22f, .14f, 0, 0));
        Sc.Mesh(Geo.Ring(ROUT + 1.2f, 290, 120, 5).RotateX(-Mathf.PI / 2), sea, isleAll, false).At(0, .13f, 0);
        Sc.Mesh(Geo.Ring(ROUT - 1.6f, ROUT + 1.6f, 120, 1).RotateX(-Mathf.PI / 2), M.Std(0x8a7448, transparent: true, opacity: .45f, depthWrite: false, offset: -2, rough: .35f), isleAll, false).At(0, .02f, 0);
        for (int i = 0; i < 7; i++)
        {
            var c = Polar(i * .9f + .3f, Ir(125, 175)); float s = Ir(9, 17); var far = Sc.Group(c.x, 0, c.y, isleAll); Sc.Mesh(Geo.Sphere(1, 16, 8), sandstoneM, far, false).Sc3(s * 1.5f, 1.3f, s * 1.2f); Sc.Mesh(shardGeo, mossM, far, false).At(0, .5f, 0).Sc3(s, s * Ir(.35f, .6f), s * .8f);
            for (int k = 0; k < 3; k++) { var q = palms[k]; var pg = Sc.Group(Ir(-s, s), 1, Ir(-s, s) * .5f, far); pg.Sc1(1.8f); Sc.Mesh(q.trunk, trunkM, pg, false); Sc.Mesh(q.crown, frondM, pg, false).At(q.top.x, q.top.y, q.top.z); }
        }
        { // the volcano behind Volcano Beach
            var c = Polar((180 + 24 * 11) * DEG, 128); var vg = Sc.Group(c.x, 0, c.y, isleAll); Sc.Mesh(Geo.Cylinder(8, 40, 38, 28, 6), ashM, vg, false).At(0, 17, 0); Sc.Mesh(Geo.Cylinder(7.4f, 7.4f, .4f, 24), flameM, vg, false).At(0, 36, 0);
            for (int i = 0; i < 6; i++) { float a = i * 1.05f; Sc.Mesh(Limb(V(Mathf.Sin(a) * 7.6f, 36, Mathf.Cos(a) * 7.6f), V(Mathf.Sin(a + .2f) * 22, 16 - i % 3 * 4, Mathf.Cos(a + .2f) * 22), 1.1f, .4f), flameM, vg, false); }
        }
        // round the trader's hut in the middle
        for (int i = 0; i < 11; i++) { float a = (12 + 24 * i + 24 * (i > 5 ? 3 : 0)) * DEG; var c = Polar(a, Ir(17, 23)); Palm(isleAll, c.x, c.y, Ir(.85f, 1.1f)); Tuft(isleAll, c.x + 1, c.y + .6f); Tuft(isleAll, c.x - .8f, c.y - .7f); }
        for (int i = 0; i < 16; i++) { var c = Polar(Ir(0, TAU), Ir(8, 25)); if (c.y > 6 && Mathf.Abs(c.x) < 4) continue; if (i % 3 == 0) Shells(isleAll, c.x, c.y); else Tuft(isleAll, c.x, c.y); }
        Rowboat(isleAll, -9, 5); Torch(isleAll, -3.6f, -1); Torch(isleAll, 3.6f, -1);
        // the ground of every district, then what stands on it
        for (int ri = 0; ri < NR; ri++)
        {
            var D = DIST[First("isle") + ri]; float SEC = Sec("isle"); var c = C(D.col);
            sandMats[ri] = M.Std(D.col, sandTex, sandN, transparent: true, opacity: .92f, depthWrite: false, offset: -1); sandMats[ri].SetTextureScale("_MainTex", Vector2.one);
            moundMats[ri] = M.Std(0xffffff, sandTex, sandN, rough: 1); moundMats[ri].SetTextureScale("_MainTex", Vector2.one); moundMats[ri].SetColor("_Color", new Color(c.r * .82f, c.g * .78f, c.b * .72f));
            var p = isleDist[ri] = Sc.Group(); var g = Geo.Ring(27.5f, ROUT + 1, 24, 6, GateAngle(D) - Mathf.PI / 2 - (SEC / 2 - .5f) * DEG, (SEC - 1) * DEG);
            for (int k = 0; k < g.uv.Count; k++) g.uv[k] = new Vector2(g.pos[k].x / 7, g.pos[k].y / 7);
            var ground = Sc.Mesh(g, sandMats[ri], root, false); ground.Rot(-Mathf.PI / 2, 0, 0); ground.At(0, .012f, 0); sandR[ri] = ground.GetComponent<MeshRenderer>();
            Dress(D, p); Kit.Bake(p); ground.SetParent(p, false);
        }
        Kit.Bake(isleAll);
    }
    void Dress(District D, Transform p)
    {
        float mid = 180 + Sec("isle") * D.ri; string th = IsleTheme(D.ri); Vector2 L(float off, float r) { return Polar((mid + off) * DEG, r); }
        // up to n things on free ground, clear of the gate and of the middle where the guardian rises
        void Put(int n, float pad, float r0, float r1, Action<float, float> make)
        {
            for (int i = 0, tries = 0; i < n && tries < 200; tries++)
            {
                float r = Ir(r0, r1), off = Ir(-9.6f, 9.6f); if (r < 36 && Mathf.Abs(off) < 5.5f) continue; var c = L(off, r); if (hypot(c.x - L(0, 46).x, c.y - L(0, 46).y) < 5.5f || !IsleFree(c.x, c.y, pad)) continue; make(c.x, c.y); i++;
            }
        }
        Material rk = th == "ash" ? ashM : sandstoneM; float ry = mid * DEG;
        switch (th)
        {
            case "beach": if (D.ri == 3) { var w = L(-6, 57); WhaleBones(p, w.x, w.y, ry + 1.2f); } else { var b = L(6, 57); Rowboat(p, b.x, b.y); } Put(6, 2.2f, 31, 63, (x, z) => Palm(p, x, z, Ir(.8f, 1.1f))); Put(6, 1.5f, 31, 63, (x, z) => Driftwood(p, x, z)); Put(4, 1.8f, 31, 63, (x, z) => Boulder(p, x, z, Ir(.7f, 1.4f), rk)); break;
            case "coral": Put(10, 1.6f, 31, 63, (x, z) => Coral(p, x, z, Ir(1, 2))); Put(4, 2.2f, 34, 63, (x, z) => Palm(p, x, z)); Put(6, 1.8f, 31, 63, (x, z) => Boulder(p, x, z, Ir(.7f, 1.5f), rk)); break;
            case "palm": { var w = L(-6.5f, 57); Pond(p, w.x, w.y, 3.6f); if (D.ri == 13) { var s = L(6.5f, 58); Statue(p, s.x, s.y, 1.5f, goldM); } Put(13, 2.1f, 31, 63, (x, z) => Palm(p, x, z, Ir(.8f, 1.2f))); Put(10, 1, 30, 63, (x, z) => Fern(p, x, z)); Put(3, 1.8f, 31, 63, (x, z) => Boulder(p, x, z, Ir(.7f, 1.2f), rk)); break; }
            case "wreck": { var w = L(5.5f, 57); if (D.ri == 10) SkullRock(p, w.x, w.y, 1.35f); else Wreck(p, w.x, w.y, ry + 1); Put(4, 2.2f, 31, 63, (x, z) => Palm(p, x, z, .9f, true)); Put(5, 1.8f, 31, 63, (x, z) => Boulder(p, x, z, Ir(.8f, 1.7f), rk)); Put(5, 1.5f, 31, 63, (x, z) => Driftwood(p, x, z)); Put(3, 1.6f, 31, 60, (x, z) => { Models.Place("crate", x, 0, z, 1.1f, Ir(0, TAU), p); isleSolid.Add(V(x, .8f, z)); }); Put(3, 1.6f, 31, 60, (x, z) => { Models.Place("barrel", x, 0, z, 1.15f, Ir(0, TAU), p); isleSolid.Add(V(x, .6f, z)); }); break; }
            case "dune": Put(7, 3.4f, 36, 62, (x, z) => { float s = Ir(2, 3.6f); var o = Sc.Mesh(Geo.Sphere(1, 20, 8, 0, TAU, 0, Mathf.PI / 2), moundMats[D.ri], p); o.At(x, -.05f, z); o.Sc3(s, s * .32f, s * .75f); o.RotY(Ir(0, TAU)); isleSolid.Add(V(x, s * .8f, z)); }); Put(3, 2.2f, 31, 63, (x, z) => Palm(p, x, z, .8f, true)); Put(4, 1.8f, 31, 63, (x, z) => Boulder(p, x, z, Ir(.8f, 1.6f), rk)); Put(12, .8f, 30, 63, (x, z) => Tuft(p, x, z)); break;
            case "jungle": if (D.ri == 9) { var w = L(-6, 57); Pond(p, w.x, w.y, 4); var s = L(6.5f, 58); Statue(p, s.x, s.y, 1.4f, mossM); } else Put(8, 2.2f, 31, 63, (x, z) => Bamboo(p, x, z)); Put(6, 3, 34, 63, (x, z) => JungleTree(p, x, z)); Put(4, 2.1f, 31, 63, (x, z) => Palm(p, x, z)); Put(18, .8f, 30, 63, (x, z) => Fern(p, x, z)); break;
            case "ruins": { var a = L(0, 60); Archway(p, a.x, a.y, ry); if (D.ri == 8) { var w = L(-6.5f, 54); Pond(p, w.x, w.y, 3.4f); } var s = L(6.8f, 55); Statue(p, s.x, s.y, 1.3f, ruinM); Put(8, 2.4f, 32, 62, (x, z) => Column(p, x, z, Ir(1.5f, 4.4f), Ii(2) == 0)); Put(3, 3, 34, 63, (x, z) => JungleTree(p, x, z)); Put(3, 2, 31, 63, (x, z) => Palm(p, x, z)); Put(12, .8f, 30, 63, (x, z) => Fern(p, x, z)); break; }
            case "ash": Put(9, 2, 31, 63, (x, z) => Boulder(p, x, z, Ir(.9f, 2.2f), rk)); Put(5, 2.2f, 32, 62, (x, z) => { Sc.Mesh(Geo.Circle(Ir(.9f, 1.5f), 14).RotateX(-Mathf.PI / 2), flameM, p, false).At(x, .035f, z); isleSolid.Add(V(x, 1.5f, z)); }); Put(4, 2.2f, 31, 63, (x, z) => Palm(p, x, z, .85f, true)); Put(4, 1.5f, 31, 63, (x, z) => Driftwood(p, x, z)); break;
            case "city": { var a = L(0, 60.5f); Pyramid(p, a.x, a.y, .72f, true); foreach (var o in new[] { -6.5f, 6.5f }) { var s = L(o, 53); Statue(p, s.x, s.y, 1.3f, goldM); } for (int i = 0; i < 3; i++) foreach (var o in new[] { -7.6f, 7.6f }) { var q = L(o, 34 + i * 6.5f); Column(p, q.x, q.y, 4.3f, i == 1 && o < 0); } foreach (var o in new[] { -4.6f, 4.6f }) { var q = L(o, 38); Torch(p, q.x, q.y); } Put(3, 2.2f, 32, 63, (x, z) => Palm(p, x, z)); Put(8, .8f, 30, 63, (x, z) => Fern(p, x, z)); break; }
        }
        Put(th == "ash" ? 2 : 6, .8f, 29, 63.5f, (x, z) => Shells(p, x, z)); if (th != "ash" && th != "dune") Put(9, .7f, 29, 63, (x, z) => Tuft(p, x, z));
    }
    static bool IsleFree(float x, float z, float pad) { foreach (var s in isleSolid) if (hypot(x - s.x, z - s.z) < s.y + pad) return false; return true; }
    // the districts of the isles in the colours of the current loop
    public void LoopSand(int d) { int ri = d - First("isle"); var L = Rules.LookOf("isle"); sandR[ri].sharedMaterial = L == null ? sandMats[ri] : LoopMat("s" + ri, sandMats[ri], L.leaf, "isle"); }
    void IsleVis() { bool on = Game.realm == "isle"; isleAll.Vis(on); for (int i = 0; i < NR; i++) isleDist[i].Vis(on && Game.Open(First("isle") + i)); }

    // ---------- the trader's hut, where treasure is sold
    void IsleDepot()
    {
        Slice(dIsle, () =>
        {
            var g = Sc.Group(0, 0, -3.8f); var straw = Kit.Shingle("#c9a657"); var teal = Kit.Flat(0x2f9aa8); var cream = Kit.Flat(0xf0e6cc);
            for (float z = -1.5f; z <= 1f; z += .29f) Kit.Box(g, 5f, .08f, .27f, plank, 0, .04f, z);
            foreach (var sx in new[] { -1, 1 }) foreach (var z in new[] { -1.4f, .9f }) for (int i = 0; i < 3; i++) Kit.Cyl(g, .1f, .11f, .95f, bambooM, sx * 2.15f + (i % 2) * .02f, .47f + i * .93f, z, 9);
            for (float x = -2; x <= 2.05f; x += .2f) Kit.Cyl(g, .08f, .085f, 1.9f + rnd(-.08f, .08f), bambooM, x, .95f, -1.45f, 7);
            Kit.Gable(g, 0, 2.75f, -.25f, 3.1f, 4.9f, 1.35f, straw, 0xd8c08a, true); Kit.Awning(g, 0, 2.55f, 1.25f, 4.4f, teal, cream);
            Kit.Box(g, 3.6f, .14f, .9f, plank, 0, .9f, .5f); for (float x = -1.7f; x <= 1.75f; x += .2f) Kit.Cyl(g, .08f, .08f, .85f, bambooM, x, .43f, .72f, 7);
            // finds on the counter and on the shelf
            var v = LootPiece("vase"); v.SetParent(g, false); v.At(-1.35f, .97f, .5f); v.Sc1(.75f); var ma = LootPiece("mask"); ma.SetParent(g, false); ma.At(1.1f, 1.35f, -1.3f); ma.Sc1(.9f); var id = LootPiece("idol"); id.SetParent(g, false); id.At(1.4f, .97f, .45f); id.Sc1(.7f);
            Models.Place("barrel", -2.95f, 0, -3.4f, 1.15f, rnd(0, TAU)); Models.Place("crate", 3.1f, 0, -3.5f, 1, rnd(0, TAU)); Models.Place("lantern", .75f, .99f, -3.25f, 1, rnd(-.5f, .5f));
            Kit.Box(g, .5f, 2.3f, .09f, teal, -2.75f, 1.12f, -1.15f).Rot(-.12f, .3f, .05f); Kit.Box(g, .08f, 2.2f, .1f, cream, -2.75f, 1.12f, -1.14f).Rot(-.12f, .3f, .05f); // a surfboard
            var s = Kit.Board(g, "TRADER'S HUT", 0, 2.15f, 1.75f); s.text = "Sell your treasures here";
        });
    }

    // ---------- buried treasure
    // the model of one find, about .6 high, standing on the ground
    readonly Dictionary<string, List<(Geo g, Material m)>> lootGeo = new Dictionary<string, List<(Geo, Material)>>();
    public Material LootMat(string item) { return Kit.Flat(LOOT[Mathf.Max(0, Array.FindIndex(LOOT, k => k.item == item))].col, .45f, item == "coins" || item == "mask" || item == "idol" || item == "crown" ? .7f : 0); }
    public Transform LootPiece(string item)
    {
        if (!lootGeo.TryGetValue(item, out var l)) lootGeo[item] = l = LootShape(item);
        var t = Sc.Group(); foreach (var (g, m) in l) Sc.Mesh(g, m, t); return t;
    }
    List<(Geo, Material)> LootShape(string item)
    {
        var a = new List<Geo>(); var b = new List<Geo>(); Material m = LootMat(item), m2 = Kit.Flat(0x2a2018);
        void Idol(bool crown)
        {
            a.Add(Geo.Box(.42f, .08f, .34f).Translate(0, .04f, 0)); a.Add(Geo.Sphere(.17f, 14, 10).Scale(1, .95f, .8f).Translate(0, .22f, 0)); a.Add(Geo.Sphere(.13f, 14, 10).Scale(1.1f, 1, .9f).Translate(0, .46f, .02f));
            foreach (var s in new[] { -1, 1 }) { a.Add(Limb(V(s * .15f, .3f, .02f), V(s * .12f, .16f, .15f), .05f, .04f)); a.Add(Limb(V(s * .1f, .12f, .02f), V(s * .19f, .11f, .15f), .06f, .05f)); a.Add(Dot(V(s * .15f, .46f, 0), .045f)); b.Add(Dot(V(s * .05f, .48f, .125f), .022f)); }
            b.Add(Geo.Box(.09f, .02f, .02f).Translate(0, .41f, .13f));
            if (crown) { a.Add(Geo.Cylinder(.17f, .13f, .1f, 12).Translate(0, .6f, 0)); for (int i = 0; i < 7; i++) a.Add(Geo.Cone(.035f, .14f, 5).Translate(Mathf.Sin(i * .9f) * .13f, .71f, Mathf.Cos(i * .9f) * .13f)); } else a.Add(Geo.Cone(.09f, .16f, 8).Translate(0, .63f, 0));
        }
        switch (item)
        {
            case "coins": for (int i = 0; i < 15; i++) { float r = i < 8 ? .2f : i < 13 ? .11f : .03f; a.Add(Geo.Cylinder(.095f, .095f, .025f, 14).RotateX(Mathf.Sin(i * 3f) * .45f).RotateZ(Mathf.Cos(i * 2f) * .4f).Translate(Mathf.Sin(i * 2.4f) * r, .04f + (i < 8 ? 0 : i < 13 ? .07f : .14f), Mathf.Cos(i * 2.4f) * r)); } a.Add(Geo.Cylinder(.1f, .1f, .025f, 16).RotateX(1.3f).Translate(.05f, .27f, .02f)); break;
            case "pearl": // an open clam with its pearl
                foreach (var up in new[] { 0f, -1.05f }) b.Add(Geo.Sphere(.27f, 16, 6, 0, TAU, Mathf.PI / 2, Mathf.PI / 2).Scale(1, .42f, .85f).Translate(0, 0, .2f).RotateX(up == 0 ? 0 : Mathf.PI + 1f).Translate(0, .13f, -.2f)); m2 = Kit.Flat(0xc89a9a, .4f); a.Add(Dot(V(0, .14f, .02f), .1f)); a.Add(Dot(V(.13f, .1f, .08f), .045f)); break;
            case "amber": a.Add(Geo.Icosahedron(.2f).Scale(1, 1.25f, .9f).Translate(0, .24f, 0)); a.Add(Geo.Icosahedron(.11f).Translate(.2f, .1f, .08f)); a.Add(Geo.Icosahedron(.09f).Translate(-.18f, .08f, .1f)); m = M.Std(0xff9a2a, emissive: 0x8a3a00, rough: .1f); b.Add(Dot(V(.03f, .24f, .16f), .028f)); break;
            case "vase":
                a.Add(Geo.Lathe(new[] { new Vector2(.001f, 0), new Vector2(.11f, 0), new Vector2(.12f, .03f), new Vector2(.21f, .2f), new Vector2(.2f, .33f), new Vector2(.1f, .45f), new Vector2(.085f, .52f), new Vector2(.13f, .58f), new Vector2(.1f, .575f) }, 20));
                foreach (var s in new[] { -1, 1 }) a.Add(Geo.Torus(.075f, .018f, 6, 12).Translate(s * .18f, .43f, 0)); b.Add(Geo.Cylinder(.216f, .216f, .025f, 20).Translate(0, .22f, 0)); b.Add(Geo.Cylinder(.205f, .213f, .02f, 20).Translate(0, .29f, 0)); break;
            case "jade": Idol(false); break;
            case "mask":
                a.Add(Geo.Sphere(.24f, 18, 12).Scale(.85f, 1.15f, .35f).Translate(0, .33f, 0)); for (int i = 0; i < 7; i++) { float q = (i - 3) * .33f; a.Add(Geo.Cone(.045f, .2f, 5).RotateZ(-q).Translate(Mathf.Sin(q) * .27f, .33f + Mathf.Cos(q) * .33f, 0)); }
                a.Add(Geo.Box(.05f, .16f, .06f).Translate(0, .32f, .09f)); foreach (var s in new[] { -1, 1 }) b.Add(Geo.Sphere(.042f, 10, 6).Scale(1.4f, .7f, 1).Translate(s * .085f, .39f, .066f)); b.Add(Geo.Box(.14f, .03f, .03f).Translate(0, .19f, .072f)); break;
            case "idol": Idol(true); m2 = Kit.Flat(0x9a1f3a, .3f); break;
            default: // the royal crown
                a.Add(Geo.Cylinder(.23f, .2f, .13f, 24, 1, true).Translate(0, .1f, 0)); a.Add(Geo.Torus(.205f, .025f, 8, 28).RotateX(Mathf.PI / 2).Translate(0, .04f, 0)); a.Add(Geo.Cylinder(.18f, .18f, .1f, 20).Translate(0, .07f, 0));
                for (int i = 0; i < 8; i++) { float q = i * TAU / 8, x = Mathf.Sin(q) * .225f, z = Mathf.Cos(q) * .225f; a.Add(Geo.Cone(.055f, .22f, 6).Translate(x, .26f, z)); b.Add(Dot(V(x, .385f, z), .032f)); b.Add(Dot(V(x * 1.02f, .1f, z * 1.02f), .03f)); } m2 = Kit.Flat(0xd02848, .2f); break;
        }
        var o = new List<(Geo, Material)> { (Geo.Merge(a), m) }; if (b.Count > 0) o.Add((Geo.Merge(b), m2)); return o;
    }

    public Material SandMat(int d) { return moundMats[d - First("isle")]; }
    Geo moundG, rimG, discG, spotG;
    void Digs()
    {
        moundG = Geo.Sphere(.62f, 18, 6, 0, TAU, 0, Mathf.PI / 2).Scale(1, .2f, 1); rimG = Geo.Torus(.62f, .17f, 8, 26).RotateX(Mathf.PI / 2).Scale(1, .55f, 1); discG = Geo.Circle(.62f, 26).RotateX(-Mathf.PI / 2); spotG = Geo.Plane(2.6f, 2.6f).RotateX(-Mathf.PI / 2);
        for (int d = First("isle"); d < DIST.Length; d++) for (int i = 0; i < DIGN; i++) digs.Add(MakeDig(d, false));
    }
    // top = the disturbed sand you see once it is found, stump = the hole, body = what comes out of it
    public Node MakeDig(int d, bool big)
    {
        var t = new Node { d = d, k = DIST[d].k, dig = true, live = true, big = big }; int ri = d - First("isle"); t.g = Sc.Group();
        t.top = Sc.Group(0, 0, 0, t.g); Sc.Mesh(moundG, moundMats[ri], t.top, false); for (int i = 0; i < 6; i++) { float a = i * 1.05f + rnd(-.3f, .3f); Sc.Ball(rnd(.03f, .07f), i % 2 == 0 ? shellM : driftM, Mathf.Sin(a) * .7f, .03f, Mathf.Cos(a) * .7f, t.top, 1, .7f, 1); }
        if (big) foreach (var s in new[] { -1, 1 }) Sc.Box(.34f, .06f, 2.3f, redM, 0, .15f, 0, t.top).RotY(s * .785f); // X marks the spot
        t.leaves = Sc.Mesh(spotG, glowM, t.top, false); t.leaves.At(0, .06f, 0);
        t.stump = Sc.Group(0, 0, 0, t.g); Sc.Mesh(discG, holeM, t.stump, false).At(0, .035f, 0); Sc.Mesh(rimG, moundMats[ri], t.stump, false).At(0, .03f, 0); Sc.Mesh(moundG, moundMats[ri], t.stump).At(1.05f, 0, .35f).Sc3(.9f, 2, .8f);
        t.body = big ? ChestModel(2, out _) : LootPiece(t.Kd.item); t.body.SetParent(t.g, false); if (!big) t.body.Sc1(1.15f);
        t.rotY = rnd(0, TAU); GrowDig(t); return t;
    }
    // a fresh treasure, buried somewhere new in the same district
    public void GrowDig(Node t)
    {
        var D = DIST[t.d]; t.max = t.hp = Mathf.Max(1, Mathf.Round(t.Kd.hp * D.hp * hs() * 1.5f)) * (t.big ? 5 : 1); t.state = "up"; t.age = 0; t.found = false; t.barT = 0; t.ghost = 1; t.bump = 0; t.carried = false;
        var q = DigSpot(D, t, t.big ? new System.Random(Game.S.bigS) : null); t.x = q.x; t.z = q.y; t.g.At(t.x, 0, t.z); t.g.RotY(t.big ? 0 : t.rotY); t.g.Sc1(1); ShowDig(t);
    }
    Vector2 DigSpot(District D, Node self, System.Random seeded)
    {
        float Rn_(float a, float b) { return seeded != null ? a + (float)seeded.NextDouble() * (b - a) : rnd(a, b); }
        float half = Sec("isle") / 2 - 2.8f; var c = Vector2.zero; var me = Game.me;
        for (int tries = 0; tries < 80; tries++)
        {
            c = Polar((180 + Sec("isle") * D.ri + Rn_(-half, half)) * DEG, Mathf.Sqrt(Rn_(30.5f * 30.5f, 62.5f * 62.5f))); if (!IsleFree(c.x, c.y, 1.2f)) continue; if (seeded != null) return c;
            bool ok = Game.realm != "isle" || hypot(c.x - me.x, c.y - me.z) > 6; foreach (var t in digs) if (ok && t != self && t.d == self.d && hypot(t.x - c.x, t.z - c.y) < 4.2f) ok = false; if (ok) return c;
        }
        return c;
    }
    // what can be seen of it right now
    public void ShowDig(Node t)
    {
        if (t.gold > 0) t.found = true; float k = t.state == "up" ? 1 - Mathf.Clamp01(t.hp / t.max) : 1; bool up = t.state == "up";
        t.top.Vis(up && t.found && k <= 0); t.stump.Vis(!up || k > 0); t.body.Vis(up && k > 0); if (t.stump.gameObject.activeSelf) t.stump.Sc1((t.big ? 1.7f : 1) * (.55f + .45f * k)); if (k > 0 && up) t.body.At(0, (t.big ? -1.05f : -.72f) + (t.big ? .5f : .55f) * k, 0);
    }

    // ---------- chests: 0 wood, 1 silver, 2 gold. The lid turns round its back edge
    public Transform ChestModel(int tier, out Transform lid)
    {
        var g = Sc.Group(); Material wood = tier == 2 ? Kit.Flat(0x7a1f2a, .6f) : tier == 1 ? Kit.Flat(0x3a4a6a, .6f) : plank, band = tier == 2 ? goldM : tier == 1 ? Kit.Flat(0xd0dae2, .25f, .85f) : iron; const float w = 1.15f, h = .5f, d = .75f;
        foreach (var s in new[] { -1, 1 }) { Sc.Box(w, h, .07f, wood, 0, h / 2, s * (d / 2 - .035f), g); Sc.Box(.07f, h, d, wood, s * (w / 2 - .035f), h / 2, 0, g); Sc.Box(.1f, h + .02f, d + .04f, band, s * w * .33f, h / 2, 0, g); } Sc.Box(w, .06f, d, wood, 0, .03f, 0, g); Sc.Box(w + .03f, .07f, d + .03f, band, 0, .035f, 0, g);
        for (int i = 0; i < 22; i++) Sc.Cyl(.075f, .075f, .02f, goldM, Mathf.Sin(i * 2.4f) * .42f * ((i % 5) / 4f), .36f + (i % 3) * .035f, Mathf.Cos(i * 2.4f) * .24f, g, 12).Rot(Mathf.Sin(i) * .5f, 0, Mathf.Cos(i) * .5f); Sc.Box(w - .16f, .3f, d - .16f, goldM, 0, .2f, 0, g);
        lid = Sc.Group(0, h, -d / 2, g); Sc.Mesh(Geo.Cylinder(d / 2, d / 2, w, 16, 1, false, 0, Mathf.PI).RotateZ(Mathf.PI / 2), wood, lid).At(0, 0, d / 2); foreach (var s in new[] { -1, 1 }) Sc.Mesh(Geo.Cylinder(d / 2 + .02f, d / 2 + .02f, .1f, 16, 1, false, 0, Mathf.PI).RotateZ(Mathf.PI / 2), band, lid).At(s * w * .33f, 0, d / 2);
        Sc.Box(w - .06f, .02f, d - .06f, black, 0, .02f, d / 2, lid); Sc.Box(.18f, .22f, .07f, band, 0, -.02f, d + .02f, lid); Sc.Ball(.04f, black, 0, -.03f, d + .055f, lid); return g;
    }
}
