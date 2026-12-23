using System;
using System.Collections.Generic;
using UnityEngine;
using static R;

// The base village: sawmill, street, houses, brickworks, jeweller, carve bench,
// gem cutter, station markers, lanterns, smoke, plus the undergrowth of the forest.
// Ported from the "village" part of start() in index.html.
public partial class Village
{
    public static Village I;
    readonly World W;
    public static readonly Vector2 SAW = new Vector2(-22, -23), KILN = new Vector2(-14, -23), HB = new Vector2(-6, -23), GEM = new Vector2(0, -31), CARVE = new Vector2(-30, -13), CUT = new Vector2(30, -13);
    public class Station { public string id, n; public float x, z, r; }
    public readonly List<Station> STATIONS = new List<Station>();
    public class House { public Transform g, door; public List<Transform> parts = new List<Transform>(); public Label zzz; public float x, z, ry, swing, doorRy; public int sleepers; public Vector2 step, inside; }
    public readonly List<House> houses = new List<House>();
    Transform blade, rideLog, ridePlank, fire, workLog; readonly List<Transform> workPlanks = new List<Transform>(), workBricks = new List<Transform>();
    string workId; float workT, workChip; const float WORKDUR = 3f; readonly List<Spr> puffs = new List<Spr>();
    readonly List<Transform> bricks = new List<Transform>(), necklaces = new List<Transform>(), rings = new List<Transform>();
    public Material brickMat, flowerFallback;
    TextMesh sawSign, kilnSign, gemSign, houseSign;
    public Texture2D puffTex;

    static float StreetX(float z) { return Mathf.Sin(Mathf.Max(0, z - 2) / 18 * Mathf.PI * 1.5f) * .9f; }
    Transform grp;
    public Village(World w)
    {
        I = this; W = w;
        var root = W.root; int vStart = root.childCount;
        Build();
        // one group for the whole village, so toggling it never overrides a child's own visibility (bricks, jewellery, work props)
        grp = Sc.Group(); var kids = new List<Transform>(); for (int i = vStart; i < root.childCount - 1; i++) kids.Add(root.GetChild(i));
        foreach (var c in kids) c.SetParent(grp, false);
        Bake();
        W.baseObjs.Add(grp);
        Lake();
        Sellers();
        Undergrowth();
    }

    // the village is thousands of small boxes: merge the ones that never move (see Kit.Bake)
    void Bake()
    {
        var moving = new HashSet<Transform> { blade, flywheel, grind, rideLog, ridePlank, fire, workLog, rope, boulder, ram };
        foreach (var l in new[] { cogs, workPlanks, workBricks, bricks, necklaces, rings, figures }) moving.UnionWith(l);
        foreach (var h in houses) { foreach (var p in h.parts) Kit.Bake(p); moving.Add(h.g); }
        var groups = new List<Transform>(); foreach (Transform c in grp) if (c.name == "g") groups.Add(c);
        foreach (var g in groups) if (!moving.Contains(g)) Kit.Bake(g, moving);
        foreach (var g in cogs) Kit.Bake(g);
        Kit.Bake(blade); Kit.Bake(flywheel); Kit.Bake(grind);
        moving.UnionWith(groups); Kit.Bake(grp, moving); // street, lamps and other loose pieces
    }
    Transform Box(float a, float b, float c, Material m, float x, float y, float z, Transform p = null) { return Sc.Box(a, b, c, m, x, y, z, p); }
    Transform Cyl(float a, float b, float h, Material m, float x, float y, float z, Transform p = null, int seg = 14) { return Sc.Cyl(a, b, h, m, x, y, z, p, seg); }
    // a table beside the carve bench showing the carvings you own, each built from its own silhouette
    readonly List<Transform> figures = new List<Transform>();
    void CarvingTable(Vector2 p)
    {
        Box(3.3f, .1f, .8f, W.plank, p.x, .85f, p.y);
        foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Box(.1f, .8f, .1f, W.beam, p.x + sx * 1.52f, .4f, p.y + sz * .3f);
        const float c = .036f; int n = Data.ART.Length;
        for (int f = 0; f < n; f++)
        {
            var k = Data.ART[f].k; var g = Sc.Group(p.x + (f - (n - 1) / 2f) * .4f, .9f, p.y); g.Sc1(.7f); var body = new List<Geo>(); var marks = new Dictionary<Color, List<Geo>>();
            Box(.56f, .04f, .34f, W.beam, 0, .02f, 0, g);
            for (int j = 0; j < 16; j++) for (int i = 0; i < 16; i++)
            {
                if (!Mini.InShape(k, (i + .5f) / 8 - 1, (j + .5f) / 8 - 1)) continue;
                float x = (i - 7.5f) * c, y = .06f + (15.5f - j) * c;
                body.Add(Geo.Box(c, c, .12f).Translate(x, y, 0));
                var d = Mini.Detail(k, i, j); if (d == null) continue;
                if (!marks.TryGetValue(d.Value, out var l)) marks[d.Value] = l = new List<Geo>();
                l.Add(Geo.Box(c, c, .02f).Translate(x, y, .065f));
            }
            var col = Mini.ShapeCol(k);
            Sc.Mesh(Geo.Merge(body), M.Std(Rgb(col), rough: .55f), g);
            foreach (var m in marks) Sc.Mesh(Geo.Merge(m.Value), M.Std(Rgb(m.Key), rough: .5f), g);
            figures.Add(g);
        }
    }
    static int Rgb(Color c) { Color32 k = c; return k.r << 16 | k.g << 8 | k.b; }

    void Build()
    {
        var beam = W.beam; var glow = W.glow; var black = W.black;
        Sawmill();
        Brickworks();
        Builder();
        // cobbled street with lamps, garden fences and flower beds
        {
            var cp = new Painter(512, 512); cp.FillRect(0, 0, 512, 512, "#4a4034");
            var cc = new[] { "#8f877a", "#7d766b", "#9b9284", "#6f685e" };
            for (int y = 0; y < 512; y += 32) for (int x = (y / 32 % 2) * 20 - 20; x < 512; x += 40)
                    cp.Ellipse(x + 20 + rnd(-3, 3), y + 16 + rnd(-2, 2), rnd(15, 19), rnd(11, 14), rnd(-.2f, .2f), Painter.Hex(cc[UnityEngine.Random.Range(0, 4)]));
            cp.Mottle(new[] { 16, 128 }, .35f);
            var cobble = Tex.Make(cp, new Vector2(1, 8));
            Action<float, float, Material, float> road = (w, x0, m, y) =>
            {
                var g = Geo.Plane(w, 40, 1, 80).RotateX(-Mathf.PI / 2).Translate(0, 0, 18);
                for (int i = 0; i < g.pos.Count; i++) { var p = g.pos[i]; p.x += StreetX(p.z) + x0; g.pos[i] = p; }
                var o = Sc.Mesh(g, m, null, false); o.At(0, y, 0);
            };
            road(3.6f, 0, M.Std(map: cobble, normal: Tex.Normals(cp, cobble, 3), offset: -4), .025f);
            foreach (var s in new[] { -1, 1 }) road(.22f, s * 1.9f, M.Std(0x8a8478, offset: -5), .035f);
            for (int z = 6; z < 36; z += 9) foreach (var s in new[] { -1, 1 }) { float x = StreetX(z) + s * 2.35f; Cyl(.05f, .07f, 2.3f, beam, x, 1.15f, z); Box(.24f, .3f, .24f, glow, x, 2.42f, z); Cyl(.02f, .22f, .14f, black, x, 2.66f, z); }
            for (int z = 3; z <= 30; z += 9) foreach (var s in new[] { -1, 1 }) foreach (var off in new[] { -1.9f, 1.9f })
                    {
                        float x = StreetX(z) + s * 3.1f, zz = z + off; Box(.5f, .22f, 1.2f, beam, x, .11f, zz);
                        for (int k = 0; k < 6; k++) Sc.Ball(.07f, Kit.Flat(new[] { 0xd8452f, 0xf2c230, 0xf4efe2, 0x9a78e8 }[k % 4], .6f), x + rnd(-.14f, .14f), .3f + rnd(0, .06f), zz + rnd(-.5f, .5f));
                    }
        }
        for (int hi = 0; hi < 8; hi++)
        {
            int side = hi % 2 == 1 ? 1 : -1; float z = 3 + (hi / 2) * 9, px = StreetX(z) + side * 8.5f, pz = z, ry = -side * Mathf.PI / 2;
            var g = Sc.Group(px, 0, pz); g.RotY(ry); g.Sc1(1.4f);
            var h = new House { g = g, x = px, z = pz, ry = ry };
            Home(h, new[] { 0, 1, 2, 1, 2, 0, 1, 2 }[hi], hi);
            h.zzz = Label.Make("Z z z", W.root, new Vector3(px, 7, pz), 1.0f);
            float fr(float r, bool xz) => xz ? px + Mathf.Sin(ry) * r : pz + Mathf.Cos(ry) * r;
            h.step = new Vector2(fr(3.7f, true), fr(3.7f, false)); h.inside = new Vector2(fr(.4f, true), fr(.4f, false));
            houses.Add(h);
        }

        // brick stock and the bricks being pressed
        var bp = new Painter(128, 128); bp.FillRect(0, 0, 128, 128, "#a5482e"); bp.Speck(1400, new[] { "#00000040", "#ffffff20" }, 2, 3); bp.Mottle(new[] { 16, 64 }, .35f);
        var brickTex = Tex.Make(bp, new Vector2(2, 2)); brickMat = M.Std(map: brickTex, normal: Tex.Normals(bp, brickTex, 2));
        var brickGeo = Geo.Box(.34f, .15f, .17f);
        for (int i = 0; i < 120; i++) { int row = i / 15; var b = Sc.Mesh(brickGeo, brickMat); b.At(KILN.x + 2.2f + (i % 5) * .36f + (row % 2) * .09f, .08f + row * .16f, KILN.y + .5f + (i / 5 % 3) * .2f); bricks.Add(b); }
        for (int i = 0; i < 4; i++) { var wb = Sc.Mesh(brickGeo, brickMat).At(KILN.x - 1.6f + (i - 1.5f) * .3f, .92f, KILN.y); wb.Vis(false); workBricks.Add(wb); }

        Jeweller();
        var gold = W.gold; var iron = W.iron; var linen = W.linen;
        var stoneCols = new[] { 0x46d8ff, 0xff4f6d, 0x55f08a, 0xc478ff, 0xffd14a, 0x4f7dff };
        for (int i = 0; i < 6; i++)
        {
            var g = Sc.Group(GEM.x - 1.35f + i * .54f, 1.95f, GEM.y - .96f); var chain = Sc.Mesh(Geo.Torus(.19f, .016f, 8, 36), gold, g); chain.Sc3(1, 1.25f, 1);
            int c = stoneCols[i]; Sc.Mesh(Geo.Octahedron(.085f), M.Std(c, emissive: c, emissiveIntensity: .55f, metal: .3f, rough: .08f), g).At(0, -.29f, .03f); necklaces.Add(g);
        }
        for (int i = 0; i < 10; i++)
        {
            var g = Sc.Group(GEM.x - 1.3f + (i % 5) * .65f, 1.05f, GEM.y + .3f + (i / 5) * .36f); Cyl(.09f, .11f, .05f, linen, 0, 0, 0, g);
            Sc.Mesh(Geo.Torus(.075f, .02f, 10, 28), i % 2 == 1 ? gold : iron, g).At(0, .09f, 0);
            Sc.Mesh(Geo.Octahedron(.032f), M.Std(stoneCols[i % 6], emissive: stoneCols[i % 6], emissiveIntensity: .6f), g).At(0, .18f, 0); rings.Add(g);
        }
        Carver();
        Cutter();

        STATIONS.Add(new Station { id = "saw", x = SAW.x, z = SAW.y + 2.6f, r = 3.4f, n = "Sawmill" });
        STATIONS.Add(new Station { id = "house", x = HB.x, z = HB.y + 2.4f, r = 3.2f, n = "House builder" });
        STATIONS.Add(new Station { id = "kiln", x = KILN.x, z = KILN.y + 2.6f, r = 3.4f, n = "Brickworks" });
        STATIONS.Add(new Station { id = "gem", x = GEM.x, z = GEM.y + 2, r = 3.2f, n = "Jeweller" });
        STATIONS.Add(new Station { id = "carve", x = CARVE.x, z = CARVE.y + 1.8f, r = 3, n = "Carve bench" });
        STATIONS.Add(new Station { id = "cut", x = CUT.x, z = CUT.y + 2.2f, r = 3, n = "Gem cutter" });
        Gambling();
        // mirror: a standing glass in a wooden frame
        { var mp = new Vector2(-18.2f, 10); /* beside the gear stall, clear of the houses */ var mg = Sc.Group(mp.x, 0, mp.y); mg.RotY(.5f);
          Box(1.5f, 2.4f, .12f, beam, 0, 1.3f, 0, mg); Box(1.26f, 2.16f, .06f, M.Std(0xcfe6f0, emissive: 0x6a8a9a, emissiveIntensity: .35f, metal: .9f, rough: .05f), 0, 1.3f, .05f, mg);
          foreach (var sd in new[] { -1, 1 }) Box(.1f, .5f, .1f, beam, sd * .6f, .25f, -.2f, mg).Rot(.3f, 0, 0);
          STATIONS.Add(new Station { id = "mirror", x = mp.x + .3f, z = mp.y + 1.8f, r = 2.6f, n = "Mirror" }); }
        OrderBoard();
        Gear();
        Forge();
        STATIONS.Add(new Station { id = "forge", x = 14, z = 12.2f, r = 3, n = "Forge" });
        var ringM = M.Basic(new Color(1, .82f, .25f, .35f), transparent: true);
        foreach (var q in STATIONS) Sc.Mesh(Geo.Ring(1.15f, 1.27f, 40), ringM, null, false).Rot(-Mathf.PI / 2, 0, 0).At(q.x, .05f, q.z);
        foreach (var p in new[] { new Vector2(-3.6f, -1), new Vector2(3.6f, -1), new Vector2(-4, -8), new Vector2(4, -8) }) { Cyl(.06f, .08f, 2.2f, beam, p.x, 1.1f, p.y); Box(.22f, .28f, .22f, glow, p.x, 2.3f, p.y); Cyl(.02f, .2f, .14f, black, p.x, 2.52f, p.y); }
        // smoke
        var pp = new Painter(128, 128); pp.RadialRect(64, 64, 4, 62, 0, 0, 128, 128, new[] { 0f, 1f }, new[] { Painter.Hex("#ffffffcc"), Painter.Hex("#ffffff00") });
        puffTex = Tex.Make(pp);
        for (int i = 0; i < 22; i++) { var s = Spr.Make(puffTex, false, true); s.color = C(0xb9b0a6); s.u = i / 22f; puffs.Add(s); }
    }

    // the order board: a roofed notice board with pinned papers, between the street and the portals
    public static readonly Vector2 ORDERB = new Vector2(8.5f, -3.6f);
    void OrderBoard()
    {
        var g = Sc.Group(ORDERB.x, 0, ORDERB.y); var beam = W.beam;
        foreach (var s in new[] { -1, 1 }) Box(.16f, 2.5f, .16f, beam, s * 1.3f, 1.25f, 0, g);
        Box(2.5f, 1.4f, .08f, W.plank, 0, 1.45f, 0, g);
        foreach (var s in new[] { -1, 1 }) Box(3f, .07f, .5f, beam, 0, 2.5f, s * .2f, g).Rot(s * .5f, 0, 0);
        var paper = Kit.Flat(0xf0dca8); var pin = Kit.Flat(0xc8442a);
        foreach (var (x, y, w, h, r) in new[] { (-.8f, 1.5f, .55f, .75f, .06f), (0f, 1.42f, .6f, .85f, -.04f), (.8f, 1.52f, .52f, .7f, .08f) })
        { Box(w, h, .02f, paper, x, y, .06f, g).Rot(0, 0, r); Sc.Ball(.035f, pin, x, y + h * .42f, .09f, g); for (int i = 0; i < 3; i++) Box(w * .65f, .03f, .01f, beam, x, y + .12f - i * .14f, .075f, g).Rot(0, 0, r); }
        STATIONS.Add(new Station { id = "orders", x = ORDERB.x, z = ORDERB.y + 1.9f, r = 2.6f, n = "Village orders" });
    }

    // ---------- undergrowth: ferns, flowers, mushrooms and fallen timber (forest only)
    void Undergrowth()
    {
        Func<float, float, bool> clear = (x, z) => Mathf.Abs(x) < 2.2f && z > 0 || Mathf.Abs(z) < 2.2f || hypot(x, z) < 24 || Fish.Covers(x, z);
        Action<Geo, Material, int, float, float, bool> scatter = (geo, mat, n, lo, hi, near) =>
        {
            var grp = Sc.Group(); W.decor.Add(grp); int i = 0, tries = 0;
            while (i < n && tries++ < n * 20)
            {
                float x = rnd(-66, 66), z = rnd(-66, 66);
                if (near) { var t = W.trees[UnityEngine.Random.Range(0, W.trees.Count)]; float a = rnd(0, TAU), r = rnd(.7f, 2.2f); x = t.x + Mathf.Cos(a) * r; z = t.z + Mathf.Sin(a) * r; }
                if (clear(x, z)) continue;
                var o = Sc.Mesh(geo, mat, grp, false); o.At(x, 0, z); o.Rot(rnd(-.08f, .08f), rnd(0, TAU), rnd(-.08f, .08f)); o.Sc1(rnd(lo, hi)); i++;
            }
        };
        var fp = new Painter(256, 512);
        fp.Line(128, 512, 128, 30, 7, Painter.Hex("#4a5a22"));
        var fc = new[] { "#4f7a2a", "#628c30", "#3e6422" };
        for (int y = 480; y > 40; y -= 26) foreach (var s in new[] { -1, 1 })
            {
                float len = 20 + Mathf.Sin(y / 512f * Mathf.PI) * 95; float lx = 128 + s * len * .5f, ly = y - len * .22f, a = s * -.45f, l = len * .55f, w = 13, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Func<float, float, Vector2> T = (px, py) => new Vector2(lx + px * cs - py * sn, ly + px * sn + py * cs);
                var path = new List<Vector2> { T(-l, 0) }; Painter.Quad(path, T(0, -w), T(l, 0), 8); Painter.Quad(path, T(0, w), T(-l, 0), 8);
                fp.Fill(path, Painter.Hex(fc[(y / 26) % 3]));
            }
        var frondTex = Tex.Make(fp);
        var fern = new List<Geo>();
        for (int f = 0; f < 7; f++)
        {
            var g = Geo.Plane(.34f, .9f, 1, 6); float a = f / 7f * TAU + rnd(-.3f, .3f);
            for (int i = 0; i < g.pos.Count; i++) { float u = (g.pos[i].y + .45f) / .9f, o = u * .75f, up = Mathf.Sin(u * 2.3f) * .55f, x = g.pos[i].x; g.pos[i] = V(Mathf.Cos(a) * o - Mathf.Sin(a) * x, up, Mathf.Sin(a) * o + Mathf.Cos(a) * x); }
            fern.Add(g.ComputeNormals());
        }
        scatter(Geo.Merge(fern), M.Std(map: frondTex, alphaTest: .3f, doubleSide: true, rough: .8f, emissive: 0x0e1604, emissiveMap: frondTex), 420, .5f, 1.1f, true);
        foreach (var (color, n) in new[] { (0xf4efe2, 260), (0xf2c230, 240), (0x9a78e8, 180) })
        {
            var parts = new List<Geo>();
            for (int k = 0; k < 6; k++) { float x = rnd(-.22f, .22f), z = rnd(-.22f, .22f), h = rnd(.14f, .32f); for (int j = 0; j < 5; j++) parts.Add(Geo.Circle(.024f, 8).Scale(1, .6f, 1).Translate(.025f, 0, 0).RotateX(-Mathf.PI / 2 + .3f).RotateY(j / 5f * TAU).Translate(x, h, z)); }
            scatter(Geo.Merge(parts), M.Std(color, doubleSide: true, emissive: color, emissiveIntensity: .12f), n, .7f, 1.3f, false);
        }
        var cap = Geo.Sphere(.11f, 16, 8, 0, TAU, 0, Mathf.PI / 2).Scale(1, .75f, 1).Translate(0, .14f, 0); var stem = Geo.Cylinder(.032f, .045f, .15f, 10).Translate(0, .075f, 0);
        Func<Geo, Geo> trio = g => Geo.Merge(g.Clone(), g.Clone().Scale(.65f, .65f, .65f).Translate(.17f, 0, .05f), g.Clone().Scale(.45f, .45f, .45f).Translate(-.08f, 0, .15f));
        foreach (var (geo, color) in new[] { (stem, 0xe8ddc4), (cap, 0xb4432a) }) scatter(trio(geo), M.Std(color, rough: .5f), 130, .7f, 1.4f, true);
        var moss = M.Std(0x56702c, Tex.ground); var shard = World.I.shardGeo;
        for (int i = 0, n = 0; n < 16 && i < 400; i++)
        {
            float x = rnd(-60, 60), z = rnd(-60, 60); if (clear(x, z)) continue;
            bool hit = false; foreach (var o in W.trees) if (hypot(o.x - x, o.z - z) < 2.6f) { hit = true; break; }
            if (!hit) foreach (var o in W.rocks) if (hypot(o.x - x, o.z - z) < 2.6f) { hit = true; break; }
            if (hit) continue; n++;
            var g = Sc.Group(x, 0, z); g.RotY(rnd(0, TAU)); W.decor.Add(g);
            float len = rnd(1.6f, 3); var trunk = Models.Place("deadlog", 0, 0, 0, 1, 0, g);
            if (trunk != null) trunk.Sc3(len / 3.05f, 1.8f, 1.8f); else Sc.Mesh(Geo.Cylinder(.24f, .28f, len, 16).RotateZ(Mathf.PI / 2), new[] { W.barkMats[0], W.stumpTop, W.stumpTop }, g).At(0, .2f, 0);
            for (int k = 0; k < 5 && trunk == null; k++) { var m = Sc.Mesh(shard, moss, g, false); m.At(rnd(-len / 2, len / 2) * .85f, .42f, rnd(-.1f, .1f)); m.Sc3(rnd(.14f, .3f), .07f, rnd(.12f, .2f)); }
        }
    }

    // ---------- production: sales are delivered to workshops and become things
    readonly Dictionary<string, int> shown = new Dictionary<string, int> { { "wood", 0 }, { "stone", 0 }, { "gem", 0 }, { "iron", 0 } };
    readonly List<(Transform m, string kind, Vector3 a, Vector3 b, float t)> flights = new List<(Transform, string, Vector3, Vector3, float)>();
    readonly List<(Transform o, float t, Vector3 s)> pops = new List<(Transform, float, Vector3)>();
    public Dictionary<string, int> queue = new Dictionary<string, int>();
    static (string kind, Vector2 to) Feed(string item)
    {
        if (Data.IsHerb(item)) return (null, ALCHEMY); // herbs go to the bench and build nothing by themselves
        if (Data.IsLoot(item)) return (null, GEM); // the jeweller buys treasure
        switch (item) { case "stone": return ("stone", KILN); case "coal": return (null, KILN); case "iron": return ("iron", GEM); case "gem": return ("gem", GEM); default: return ("wood", SAW); }
    }
    void SetBricks(int count) { for (int i = 0; i < bricks.Count; i++) bricks[i].Vis(i < count); }
    public void Refresh()
    {
        var S = Game.S;
        for (int i = 0; i < houses.Count; i++) foreach (var o in houses[i].parts) o.Vis(i < S.houses);
        SetBricks(shown["stone"] > 0 ? ((shown["stone"] * 2 - 1) % 120) + 1 : 0);
        for (int i = 0; i < necklaces.Count; i++) necklaces[i].Vis(i < shown["gem"]);
        for (int i = 0; i < figures.Count; i++) figures[i].Vis(State.Get(S.art, Data.ART[i].k) != 0);
        for (int i = 0; i < rings.Count; i++) rings[i].Vis(i < shown["iron"]);
        PaintSigns();
    }
    public void PaintSigns()
    {
        var S = Game.S;
        sawSign.text = "Planks " + S.pl; houseSign.text = "Houses " + Mathf.Min(S.houses, 8) + "/8"; kilnSign.text = "Bricks " + S.br;
        gemSign.text = "Necklaces " + S.acc.FindAll(p => p.t == "necklace").Count + " · Rings " + S.acc.FindAll(p => p.t == "ring").Count;
    }
    void Reveal(string kind)
    {
        int n = ++shown[kind];
        if (kind == "stone") { SetBricks(((n * 2 - 1) % 120) + 1); FX.I.Burst(KILN.x + 2.9f, .8f, KILN.y + .7f, brickMat, 6, 2); }
        else if (kind != "wood") { var list = kind == "gem" ? necklaces : rings; if (n - 1 < list.Count) PopIn(list[n - 1]); FX.I.Burst(GEM.x, 1.6f, GEM.y + .4f, FX.I.sparkMat, 14, 3); }
        PaintSigns();
    }
    // a new house pops in part by part
    public void HouseBuilt(int i)
    {
        if (i >= houses.Count) return; var h = houses[i];
        for (int j = 0; j < h.parts.Count; j++) { var o = h.parts[j]; o.Vis(false); Game.I.StartCoroutine(HUD.Later(j * .06f, () => PopIn(o))); }
        Game.I.Sfx("power");
    }
    void PopIn(Transform o) { o.Vis(true); pops.Add((o, 0, o.localScale)); }
    public void Deliver(Dictionary<string, int> inv, Vector2 from)
    {
        int d = 0;
        foreach (var kv in inv) for (int i = 0; i < kv.Value; i++)
            {
                var f = Feed(kv.Key); if (f.kind != null) Game.S.made[f.kind]++;
                if (Game.realm != "base") { queue[kv.Key] = (queue.TryGetValue(kv.Key, out var q) ? q : 0) + 1; continue; }
                if (flights.Count > 50) { if (f.kind != null) Reveal(f.kind); continue; }
                bool ore = Data.ITEMS[kv.Key].ore;
                bool herb = Data.IsHerb(kv.Key), loot = Data.IsLoot(kv.Key);
                var m = loot ? W.LootPiece(kv.Key) : herb ? W.HerbBundle(kv.Key) : ore ? Sc.Mesh(W.chunk, FX.ItemMat(kv.Key), null, false) : Sc.Mesh(W.logGeo, W.logMat, null, false);
                if (loot || !ore && !herb) m.Sc1(.6f); m.Vis(false); m.SetParent(grp, false);
                flights.Add((m, f.kind, V(from.x, 1, from.y), V(f.to.x, 1.2f, f.to.y), -(d++) * .11f));
            }
    }
    // leaving the base mid-delivery: finish the flights now so no logs or ore hang in the air in the other realms
    public void EndFlights() { foreach (var f in flights) { UnityEngine.Object.Destroy(f.m.gameObject); if (f.kind != null) Reveal(f.kind); } flights.Clear(); }
    public void FlyIn(Vector2 me) { var q = queue; queue = new Dictionary<string, int>(); Deliver(q, me); }
    public void Rebuild()
    {
        foreach (var f in flights) UnityEngine.Object.Destroy(f.m.gameObject); flights.Clear();
        foreach (var k in new List<string>(shown.Keys)) shown[k] = Game.S.made.TryGetValue(k, out var v) ? v : 0;
        Refresh();
    }

    public void Tick(float dt)
    {
        float clock = Game.clock; bool vis = Game.realm == "base";
        KeeperTick(); LakeTick(dt);
        foreach (var h in houses)
        {
            h.swing = Mathf.Max(0, h.swing - dt); h.doorRy += ((h.swing > 0 ? -1.7f : 0) - h.doorRy) * ease(7, dt); h.door.RotY(h.doorRy);
            h.zzz.gameObject.SetActive(h.sleepers > 0 && vis); h.zzz.off = new Vector3(h.x, 7 + Mathf.Sin(clock * 2) * .3f, h.z);
        }
        if (!vis) return;
        blade.localRotation *= Quaternion.AngleAxis(-dt * 9 * Mathf.Rad2Deg, Vector3.forward);
        float c = (clock * .35f) % 1; rideLog.Vis(c < .5f); ridePlank.Vis(c >= .5f);
        rideLog.At(SAW.x - 1.5f + c * 3.4f, 1.12f, SAW.y); ridePlank.At(SAW.x + .2f + (c - .5f) * 2.8f, .96f, SAW.y);
        fire.Sc3(1, 1 + Mathf.Sin(clock * 13) * .08f + Mathf.Sin(clock * 7) * .06f, 1);
        float spin = workId == "saw" ? 9 : 1.4f; flywheel.localRotation *= Quaternion.AngleAxis(-dt * spin * Mathf.Rad2Deg, Vector3.forward);
        float turn = workId == "kiln" ? 5 : .5f; for (int i = 0; i < cogs.Count; i++) cogs[i].localRotation *= Quaternion.AngleAxis((i == 0 ? turn : -turn * 1.5f) * dt * Mathf.Rad2Deg, Vector3.forward);
        grind.localRotation *= Quaternion.AngleAxis(dt * 120, Vector3.forward);
        if (workId != "kiln") CraneAt(0);
        if (workId != null) Working(dt);
        foreach (var p in puffs)
        {
            p.u = (p.u + dt * .16f) % 1;
            p.t.localPosition = V(KILN.x + 1.8f + p.u * 1.6f + Mathf.Sin(p.u * 9) * .15f, 3.9f + p.u * 3.6f, KILN.y - 1.7f);
            p.size = .35f + p.u * 1.5f; p.opacity = .55f * (1 - p.u) * Mathf.Min(1, p.u * 8);
        }
        for (int i = 0; i < necklaces.Count; i++) necklaces[i].RotY(Mathf.Sin(clock * 1.3f + i) * .35f);
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            var f = flights[i]; f.t += dt / .9f; flights[i] = f; if (f.t < 0) continue;
            float p = Mathf.Min(1, f.t); f.m.Vis(true); var pos = Vector3.Lerp(f.a, f.b, p); pos.y += Mathf.Sin(p * Mathf.PI) * 2.6f; f.m.localPosition = pos;
            f.m.localRotation *= Quaternion.Euler(dt * 9 * Mathf.Rad2Deg, dt * 5 * Mathf.Rad2Deg, 0);
            if (p >= 1) { UnityEngine.Object.Destroy(f.m.gameObject); flights.RemoveAt(i); if (f.kind != null) Reveal(f.kind); }
        }
        for (int i = pops.Count - 1; i >= 0; i--)
        {
            var q = pops[i]; q.t += dt * 2.6f; pops[i] = q; float p = Mathf.Min(1, q.t), k = 1 + Mathf.Sin(p * Mathf.PI) * .35f;
            q.o.localScale = q.s * (p < 1 ? Mathf.Min(1, p * 2) * k : 1); if (p >= 1) pops.RemoveAt(i);
        }
    }

    // the bench the player just used shows the work: the sawmill feeds a log through the blade and stacks planks, the brickworks flares the kiln and presses bricks
    public void Work(string id) { workId = id; workT = workChip = 0; Menu.CloseStation(); }
    void Working(float dt)
    {
        workT += dt; float p = workT / WORKDUR;
        if (workId == "saw")
        {
            blade.localRotation *= Quaternion.AngleAxis(-dt * 30 * Mathf.Rad2Deg, Vector3.forward);
            workLog.Vis(p < .5f); workLog.At(SAW.x - 1.5f + Mathf.Clamp01(p / .5f) * 1.7f, 1.12f, SAW.y);
            if (p > .08f && p < .5f && (workChip -= dt) < 0) { workChip = .06f; FX.I.Burst(SAW.x + .2f, 1.1f, SAW.y, W.logMat[0], 3, 1.4f); }
            for (int i = 0; i < workPlanks.Count; i++) { float q = Mathf.Clamp01((p - .5f - i * .1f) / .2f); workPlanks[i].Vis(q > 0); workPlanks[i].At(SAW.x + .3f + q * 1.1f, .96f + i * .08f, SAW.y); }
        }
        else
        {
            fire.Sc3(1.6f + Mathf.Sin(workT * 30) * .2f, 1.8f + Mathf.Sin(workT * 25) * .25f, 1);
            // the hammer stone drops on the press again and again, then the bricks come out
            float beat = p < .6f ? (p / .2f) % 1 : 0, drop = beat < .6f ? 0 : Mathf.Sin((beat - .6f) / .4f * Mathf.PI);
            CraneAt(drop);
            if (drop > .9f) FX.I.Burst(KILN.x - 1.6f, .95f, KILN.y, FX.I.sparkMat, 4, 2);
            if (p < .6f && (workChip -= dt) < 0) { workChip = .08f; FX.I.Burst(KILN.x + .9f, .6f, KILN.y + .5f, FX.I.sparkMat, 3, 1.2f); }
            for (int i = 0; i < workBricks.Count; i++)
            {
                bool on = p > .6f + i * .08f; if (on && !workBricks[i].gameObject.activeSelf) { PopIn(workBricks[i]); FX.I.Burst(KILN.x - 1.6f + (i - 1.5f) * .3f, 1, KILN.y, brickMat, 4, 1.3f); }
                if (!on) workBricks[i].Vis(false);
            }
        }
        if (p < 1) return;
        foreach (var o in workPlanks) o.Vis(false); foreach (var o in workBricks) o.Vis(false); workLog.Vis(false);
        var id = workId; workId = null; if (!Menu.Open && Game.I.AtBench(id)) Menu.OpenStation(id); // not if the player has left
    }

    // the lake is solid water except for the pier, which you can walk out on: rings of circles for the water, a gap where the pier runs in and a row of posts along its sides
    void LakeCollide(Action<float, float, float> push)
    {
        float lx = Fish.LAKE.x, lz = Fish.LAKE.y, R_ = Fish.RAD;
        push(lx, lz, 3.5f);
        for (int i = 0; i < 24; i++) { float a = i / 24f * TAU, dz = Mathf.Sin(a) * (R_ - 1); if (Mathf.Cos(a) < 0 && Mathf.Abs(dz) < 2.4f) continue; push(lx + Mathf.Cos(a) * (R_ - 1), lz + dz, 1.5f); }
        for (int i = 0; i < 14; i++) { float a = i / 14f * TAU, dz = Mathf.Sin(a) * 4.3f; if (Mathf.Cos(a) < 0 && Mathf.Abs(dz) < 2.5f) continue; push(lx + Mathf.Cos(a) * 4.3f, lz + dz, 1.6f); }
        for (float x = lx - R_ + .2f; x <= lx - 3.4f; x += 1) { push(x, lz - 1.55f, .7f); push(x, lz + 1.55f, .7f); }
    }

    public void Collide(Action<float, float, float> push)
    {
        var S = Game.S;
        foreach (var s in new[] { -1.4f, 0, 1.4f }) push(SAW.x + s, SAW.y, 1.7f); push(SAW.x - 3, SAW.y - .2f, 1);
        push(KILN.x - 1.6f, KILN.y, 1); push(KILN.x + .7f, KILN.y - .9f, 1.7f); push(KILN.x + 2.9f, KILN.y + .7f, 1);
        foreach (var s in new[] { -1.2f, 1.2f }) push(HB.x + s, HB.y - .6f, 1.6f);
        foreach (var s in new[] { -1.2f, 0, 1.2f }) push(GEM.x + s, GEM.y - 1.2f, 1.6f); push(GEM.x - 1, GEM.y + .3f, .9f); push(GEM.x + 1, GEM.y + .3f, .9f);
        for (int i = 0; i < houses.Count; i++) if (i < S.houses) push(houses[i].x, houses[i].z, 2.9f);
        push(CARVE.x, CARVE.y - .8f, 1.9f); push(CUT.x, CUT.y - 1.2f, 1.7f); push(CUT.x + .5f, CUT.y + .9f, .9f);
        if (STATIONS.Exists(q => q.id == "alchemy")) { push(ALCHEMY.x, ALCHEMY.y - 1.6f, 2.2f); push(ALCHEMY.x, ALCHEMY.y + 1.6f, 2.2f); }
        LakeCollide(push); push(Fish.HUT.x, Fish.HUT.y, 1.8f);
        push(14, 8.8f, 2.2f); push(16.9f, 9, 1.6f); push(-14, 7.6f, 2.2f); push(12, -28.8f, 2.4f); push(12, -26, 1.1f);
        foreach (var s in new[] { -.8f, .8f }) push(ORDERB.x + s, ORDERB.y, .8f);
    }
}
