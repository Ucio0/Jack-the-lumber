using System;
using System.Collections.Generic;
using UnityEngine;
using static R;

// The base village: counter, sawmill, street, houses, brickworks, jeweller, carve bench,
// gem cutter, station markers, lanterns, smoke, plus the undergrowth of the forest.
// Ported from the "village" part of start() in index.html.
public class Village
{
    public static Village I;
    readonly World W;
    public static readonly Vector2 SAW = new Vector2(-22, -23), KILN = new Vector2(-14, -23), HB = new Vector2(-6, -23), GEM = new Vector2(0, -31), CARVE = new Vector2(-30, -13), CUT = new Vector2(30, -13);
    public class Station { public string id, n; public float x, z, r; }
    public readonly List<Station> STATIONS = new List<Station>();
    public class House { public Transform g, door; public List<Transform> parts = new List<Transform>(); public Label zzz; public float x, z, ry, swing, doorRy; public int sleepers; public Vector2 step, inside; }
    public readonly List<House> houses = new List<House>();
    public class Villager { public Transform g, arm0, arm1; public float speed; }
    public readonly List<Villager> villagers = new List<Villager>();
    Transform blade, rideLog, ridePlank, fire, workLog; readonly List<Transform> workPlanks = new List<Transform>(), workBricks = new List<Transform>();
    string workId; float workT, workChip; const float WORKDUR = 1.8f; readonly List<Spr> puffs = new List<Spr>();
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
        W.baseObjs.Add(grp);
        Undergrowth();
    }

    Transform Box(float a, float b, float c, Material m, float x, float y, float z, Transform p = null) { return Sc.Box(a, b, c, m, x, y, z, p); }
    Transform Cyl(float a, float b, float h, Material m, float x, float y, float z, Transform p = null, int seg = 14) { return Sc.Cyl(a, b, h, m, x, y, z, p, seg); }

    Villager AddVillager(float px, float pz, float ry, Material shirt, string hat, string tool, float speed)
    {
        var g = W.Person(shirt, hat); g.At(px, 0, pz).RotY(ry);
        // arms are the 2nd and 3rd groups made by Person (legs first, then torso parts)
        var arms = new List<Transform>(); foreach (Transform c in g) if (c.name == "g" && Mathf.Abs(c.localPosition.y - 1.43f) < .01f) arms.Add(c);
        var v = new Villager { g = g, arm0 = arms[0], arm1 = arms[1], speed = speed };
        if (tool != null) ToolIn(v.arm1, tool);
        villagers.Add(v); return v;
    }
    public void ToolIn(Transform arm, string kind)
    {
        var t = Sc.Group(0, -.66f, 0, arm);
        Cyl(.018f, .022f, .62f, W.beam, 0, 0, .22f, t, 8).Rot(Mathf.PI / 2, 0, 0);
        if (kind == "axe") Box(.035f, .19f, .11f, W.iron, 0, -.06f, .5f, t);
        else if (kind == "pick") { var a = Sc.Mesh(Geo.Torus(.19f, .025f, 8, 20, 2.2f), W.iron, t); a.At(0, -.17f, .5f); a.Rot(0, Mathf.PI / 2, .47f); }
        else Box(.09f, .09f, .16f, W.iron, 0, 0, .52f, t);
    }

    // a table beside the carve bench showing the carvings you own, each built from its own silhouette
    readonly List<Transform> figures = new List<Transform>();
    void CarvingTable(Vector2 p)
    {
        Box(2.7f, .1f, .8f, W.plank, p.x, .85f, p.y);
        foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Box(.1f, .8f, .1f, W.beam, p.x + sx * 1.22f, .4f, p.y + sz * .3f);
        const float c = .036f; int n = Data.ART.Length;
        for (int f = 0; f < n; f++)
        {
            var k = Data.ART[f].k; var g = Sc.Group(p.x + (f - (n - 1) / 2f) * .66f, .9f, p.y); var body = new List<Geo>(); var marks = new Dictionary<Color, List<Geo>>();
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
        var plank = W.plank; var beam = W.beam; var linen = W.linen; var gold = W.gold; var iron = W.iron; var glow = W.glow; var black = W.black; var stoneWall = W.stoneWall; var slate = W.slate;
        // selling counter in the middle
        var counter = Sc.Group(0, 0, -3.4f);
        Box(2.6f, .12f, 1, plank, 0, 1, 0, counter);
        foreach (var s in new[] { -1, 1 }) { Box(.14f, 1, .8f, beam, s * 1.15f, .5f, 0, counter); Cyl(.07f, .07f, 2.5f, beam, s * 1.25f, 1.25f, -.45f, counter); }
        Box(2.4f, .8f, .06f, plank, 0, .52f, .4f, counter);
        var redCloth = M.Std(map: Tex.Cloth("#8a2b22"));
        for (int i = 0; i < 6; i++) Box(.5f, .05f, 1.5f, i % 2 == 1 ? linen : redCloth, -1.25f + i * .5f, 2.55f, .05f, counter).Rot(.22f, 0, 0);
        Cyl(.16f, .2f, .22f, W.leather, -.75f, 1.17f, 0, counter);
        for (int i = 0; i < 14; i++) Cyl(.07f, .07f, .02f, gold, .55f + (i % 3) * .17f, 1.08f + (i / 6) * .022f, (i % 2) * .16f - .05f, counter, 16);
        AddVillager(0, -4.2f, 0, W.plaidGreen, "cap", null, 1.5f);

        // sawmill
        Shed(SAW.x, SAW.y, 3.6f, 2.4f, slate);
        Box(3.2f, .12f, .9f, plank, SAW.x, .85f, SAW.y); foreach (var s in new[] { -1, 1 }) Box(.14f, .85f, .8f, beam, SAW.x + s * 1.45f, .42f, SAW.y);
        blade = Sc.Group(SAW.x + .2f, 1, SAW.y);
        Sc.Mesh(Geo.Cylinder(.55f, .55f, .03f, 32).RotateX(Mathf.PI / 2), iron, blade);
        for (int i = 0; i < 22; i++) { float a = i / 22f * TAU; var t = Sc.Mesh(Geo.Cone(.06f, .14f, 3), iron, blade); t.At(Mathf.Cos(a) * .59f, Mathf.Sin(a) * .59f, 0); t.Rot(0, 0, a - Mathf.PI / 2); }
        workLog = Sc.Mesh(W.logGeo, W.logMat); workLog.Vis(false); for (int i = 0; i < 3; i++) { var wp = Box(.9f, .07f, .3f, plank, 0, 0, 0); wp.Vis(false); workPlanks.Add(wp); }
        rideLog = Sc.Mesh(W.logGeo, W.logMat); ridePlank = Box(.9f, .07f, .3f, plank, 0, 0, 0);
        for (int r = 0; r < 3; r++) for (int i = 0; i < 4 - r; i++) { var m = Sc.Mesh(W.logGeo, W.logMat); m.Sc3(1.5f, 1.2f, 1.2f); m.At(SAW.x - 2.6f, .2f + r * .34f, SAW.y - .7f + i * .42f + r * .21f); }
        AddVillager(SAW.x - .8f, SAW.y - .85f, 0, W.plaidRed, "beanie", "hammer", 5);
        sawSign = W.Sign("SAWMILL", SAW.x + .6f, 1.9f, SAW.y + 2.2f).sub;

        // house builder: drafting table with a little model house, beside the sawmill and brickworks
        Shed(HB.x, HB.y, 3.4f, 2.2f, M.Std(map: Tex.Cloth("#5a3a2a")));
        Box(3f, .12f, .9f, plank, HB.x, .9f, HB.y + .3f); foreach (var s in new[] { -1, 1 }) Box(.14f, .9f, .8f, beam, HB.x + s * 1.3f, .45f, HB.y + .3f);
        Box(.9f, .3f, .7f, linen, HB.x - .6f, 1.11f, HB.y + .3f); Box(.9f, .05f, .8f, M.Std(0xc8442a), HB.x - .6f, 1.3f, HB.y + .3f);
        Sc.Mesh(Geo.Cone(.6f, .35f, 4), M.Std(0xc8442a)).At(HB.x - .6f, 1.5f, HB.y + .3f).RotY(Mathf.PI / 4);
        for (int i = 0; i < 4; i++) Box(.5f, .06f, .25f, plank, HB.x + .7f, 1f + i * .06f, HB.y + .3f).RotY(i * .12f);
        for (int i = 0; i < 3; i++) Sc.Mesh(Geo.Box(.34f, .15f, .17f), M.Std(0xa5482e)).At(HB.x + 1f, 1.02f + i * .15f, HB.y + .3f);
        AddVillager(HB.x + .4f, HB.y - .6f, 0, W.plaidGreen, "cap", "hammer", 6);
        houseSign = W.Sign("HOUSE BUILDER", HB.x, 3.5f, HB.y + 1.3f, false).sub;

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
                        for (int k = 0; k < 6; k++) Sc.Ball(.07f, M.Std(new[] { 0xd8452f, 0xf2c230, 0xf4efe2, 0x9a78e8 }[k % 4], rough: .6f), x + rnd(-.14f, .14f), .3f + rnd(0, .06f), zz + rnd(-.5f, .5f));
                    }
        }
        var shutterM = M.Std(0x3f6b52, Tex.plank, rough: .7f); var flowerCols = new[] { 0xd8452f, 0xf2c230, 0xf4efe2, 0xff8aa8 };
        var brickM = M.Std(map: Tex.brick, normal: Tex.brickN);
        for (int hi = 0; hi < 8; hi++)
        {
            int side = hi % 2 == 1 ? 1 : -1; float z = 3 + (hi / 2) * 9, px = StreetX(z) + side * 8.5f, pz = z, ry = -side * Mathf.PI / 2;
            var g = Sc.Group(px, 0, pz); g.RotY(ry); g.Sc1(1.55f);
            var h = new House { g = g, x = px, z = pz, ry = ry };
            Func<Transform[], Transform> add = (o) => { var q = Sc.Group(0, 0, 0, g); foreach (var x in o) x.SetParent(q, false); h.parts.Add(q); return q; };
            add(new[] { Box(3.5f, .34f, 3.0f, brickM, 0, .17f, 0, g), Box(3.3f, .06f, 2.8f, brickM, 0, .36f, 0, g) });
            add(new[] { Box(3.0f, 1.9f, .14f, W.plank, 0, 1.3f, -1.25f, g) });
            add(new[] { Box(.14f, 1.9f, 2.5f, W.plank, -1.5f, 1.3f, 0, g) }); add(new[] { Box(.14f, 1.9f, 2.5f, W.plank, 1.5f, 1.3f, 0, g) });
            add(new[] { Box(1.0f, 1.9f, .14f, W.plank, -1.0f, 1.3f, 1.25f, g) }); add(new[] { Box(1.05f, 1.9f, .14f, W.plank, 1.0f, 1.3f, 1.25f, g) });
            add(new[] { Box(1.0f, .6f, .14f, W.plank, 0, 2.0f, 1.25f, g), Box(.62f, .09f, .2f, brickM, -.98f, .98f, 1.33f, g), Box(.62f, .09f, .2f, brickM, .98f, .98f, 1.33f, g) });
            {
                var l = new List<Transform>(); foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) }) l.Add(Box(.2f, 2.05f, .2f, beam, c.x * 1.5f, 1.32f, c.y * 1.27f, g));
                l.Add(Box(3.25f, .16f, .2f, beam, 0, 2.28f, 1.27f, g)); l.Add(Box(3.25f, .16f, .2f, beam, 0, 2.28f, -1.27f, g)); add(l.ToArray());
            }
            {
                var l = new List<Transform>(); foreach (var x in new[] { -1.1f, -.5f, .5f, 1.1f }) l.Add(Box(.09f, 1.5f, .05f, beam, x, 1.3f, 1.33f, g));
                foreach (var x in new[] { -1, 1 }) l.Add(Box(.05f, 1.5f, .09f, beam, x * 1.57f, 1.3f, .2f, g));
                l.Add(Box(2.9f, .09f, .05f, beam, 0, 1.6f, 1.33f, g)); add(l.ToArray());
            }
            var gable = new Shape2().MoveTo(-1.58f, 0).LineTo(1.58f, 0).LineTo(0, 1.12f); var gm = M.Std(map: Tex.plank, normal: Tex.plankN, doubleSide: true);
            foreach (var zz in new[] { 1.27f, -1.27f })
            {
                var m = Sc.Mesh(Geo.ShapeGeo(gable), gm, g); m.At(0, 2.36f, zz); var q = add(new[] { m });
                if (zz > 0) Box(.3f, .34f, .05f, glow, 0, 2.85f, 1.3f, g).SetParent(q, false);
            }
            foreach (var s in new[] { -1, 1 }) { var r = Box(1.98f, .13f, 3.5f, W.thatch, s * .9f, 3.0f, 0, g); r.Rot(0, 0, -s * .62f); add(new[] { r }); }
            Cyl(.1f, .1f, 3.5f, beam, 0, 3.52f, 0, g, 8).Rot(Mathf.PI / 2, 0, 0).SetParent(h.parts[h.parts.Count - 1], false);
            var door = Sc.Group(-.45f, 0, 1.3f, g); Box(.9f, 1.5f, .08f, beam, .45f, 1.05f, 0, door); Box(.62f, .1f, .07f, M.Std(map: Tex.plank), .45f, .9f, .05f, door); Box(.07f, .07f, .07f, gold, .76f, 1, .08f, door); Box(1.1f, .1f, .1f, beam, .45f, 1.86f, .02f, door);
            h.parts.Add(door); h.door = door;
            foreach (var sx in new[] { -1, 1 })
            {
                var w = Sc.Group(sx * .98f, 0, 1.31f, g); Box(.5f, .55f, .06f, glow, 0, 1.4f, 0, w); Box(.54f, .05f, .07f, beam, 0, 1.4f, .01f, w); Box(.05f, .6f, .07f, beam, 0, 1.4f, .01f, w);
                foreach (var k in new[] { -1, 1 }) Box(.22f, .6f, .04f, shutterM, k * .4f, 1.4f, 0, w);
                Box(.56f, .14f, .16f, plank, 0, 1.0f, .1f, w); for (int k = 0; k < 5; k++) Sc.Ball(.05f, M.Std(flowerCols[(k + hi) % 4], rough: .6f), -.2f + k * .1f, 1.1f, .12f, w);
                h.parts.Add(w);
            }
            add(new[] { Box(.42f, 1.6f, .42f, brickM, .85f, 3.15f, -.55f, g), Box(.52f, .1f, .52f, brickM, .85f, 3.98f, -.55f, g) });
            add(new[] { Box(1.1f, .12f, .5f, brickM, -.45f, .12f, 1.7f, g), Box(.9f, .12f, .3f, brickM, -.45f, .04f, 2.0f, g), Box(1.2f, .07f, .6f, W.thatch, -.45f, 2.35f, 1.62f, g) });
            { var l = Sc.Group(.25f, 1.8f, 1.4f, g); Cyl(.01f, .01f, .3f, iron, 0, .1f, 0, l, 5); Box(.12f, .18f, .12f, glow, 0, -.08f, 0, l); Box(.16f, .03f, .16f, black, 0, .03f, 0, l); h.parts.Add(l); }
            {
                var l = new List<Transform>(); for (int i = 0; i < 3; i++) l.Add(Cyl(.1f, .1f, .7f, beam, 1.0f + i * .2f, .12f, 1.75f, g, 8).Rot(Mathf.PI / 2, 0, 0));
                l.Add(Cyl(.28f, .25f, .6f, beam, 1.15f, .3f, 2.3f, g, 12)); add(l.ToArray());
            }
            h.zzz = Label.Make("Z z z", W.root, new Vector3(px, 7, pz), 1.0f);
            float fr(float r, bool xz) => xz ? px + Mathf.Sin(ry) * r : pz + Mathf.Cos(ry) * r;
            h.step = new Vector2(fr(3.7f, true), fr(3.7f, false)); h.inside = new Vector2(fr(.4f, true), fr(.4f, false));
            houses.Add(h);
        }

        // brickworks
        Sc.Mesh(Geo.Sphere(1.25f, 32, 16, 0, TAU, 0, Mathf.PI / 2), M.Std(0x9a5a40, Tex.stone, Tex.stoneN)).At(KILN.x + .4f, 0, KILN.y - .8f);
        Cyl(.22f, .3f, 1.6f, stoneWall, KILN.x + .4f, 1.7f, KILN.y - 1.1f); fire = Box(.6f, .5f, .2f, glow, KILN.x + .4f, .3f, KILN.y + .45f); Box(.9f, .15f, .3f, stoneWall, KILN.x + .4f, .62f, KILN.y + .42f);
        var bp = new Painter(128, 128); bp.FillRect(0, 0, 128, 128, "#a5482e"); bp.Speck(1400, new[] { "#00000040", "#ffffff20" }, 2, 3); bp.Mottle(new[] { 16, 64 }, .35f);
        var brickTex = Tex.Make(bp, new Vector2(2, 2)); brickMat = M.Std(map: brickTex, normal: Tex.Normals(bp, brickTex, 2));
        var brickGeo = Geo.Box(.34f, .15f, .17f);
        for (int i = 0; i < 120; i++) { int row = i / 10; var b = Sc.Mesh(brickGeo, brickMat); b.At(KILN.x - 1.6f + (i % 10) * .36f + (row % 2) * .18f, .08f + row * .16f, KILN.y + 1.5f); bricks.Add(b); }
        for (int i = 0; i < 4; i++) { var wb = Sc.Mesh(brickGeo, brickMat).At(KILN.x - 1.6f + (i - 1.5f) * .3f, .92f, KILN.y); wb.Vis(false); workBricks.Add(wb); }
        Box(1.3f, .1f, .8f, plank, KILN.x - 1.6f, .8f, KILN.y); foreach (var s in new[] { -1, 1 }) Box(.1f, .8f, .7f, beam, KILN.x - 1.6f + s * .55f, .4f, KILN.y);
        AddVillager(KILN.x - 1.6f, KILN.y - .75f, 0, linen, "cap", "hammer", 6);
        kilnSign = W.Sign("BRICKWORKS", KILN.x + 1.3f, 1.9f, KILN.y + 2).sub;

        // jeweller
        Shed(GEM.x, GEM.y, 3.8f, 2.2f, M.Std(map: Tex.Cloth("#3a2c52")));
        Box(3.4f, .1f, .9f, plank, GEM.x, .95f, GEM.y + .5f); Box(3.3f, .02f, .75f, M.Std(map: Tex.Cloth("#2a1a4a")), GEM.x, 1.01f, GEM.y + .5f);
        foreach (var s in new[] { -1, 1 }) Box(.14f, .95f, .8f, beam, GEM.x + s * 1.55f, .47f, GEM.y + .5f);
        Box(3.4f, 1.9f, .1f, beam, GEM.x, 1.15f, GEM.y - 1.05f);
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
        AddVillager(GEM.x + .6f, GEM.y - .35f, 0, M.Std(map: Tex.Cloth("#35486a")), "cap", "hammer", 9);
        gemSign = W.Sign("JEWELLER", GEM.x, 3.75f, GEM.y + 1.3f, false).sub;

        // carve bench and gem cutter
        Shed(CARVE.x, CARVE.y, 3.2f, 2, slate); Box(2.4f, .12f, .9f, plank, CARVE.x, .9f, CARVE.y + .4f);
        foreach (var s in new[] { -1, 1 }) Box(.12f, .9f, .7f, beam, CARVE.x + s * 1, .45f, CARVE.y + .4f);
        Cyl(.22f, .26f, .7f, beam, CARVE.x - .5f, 1.3f, CARVE.y + .4f); Box(.3f, .3f, .3f, plank, CARVE.x + .5f, 1.1f, CARVE.y + .4f).RotY(.6f);
        W.Sign("CARVE BENCH", CARVE.x, 3.5f, CARVE.y + 1.2f, false);
        CarvingTable(new Vector2(CARVE.x + 3.4f, CARVE.y + .8f));
        Shed(CUT.x, CUT.y, 3.2f, 2, M.Std(map: Tex.Cloth("#2a4a40"))); Box(2.4f, .12f, .9f, plank, CUT.x, .9f, CUT.y + .4f);
        foreach (var s in new[] { -1, 1 }) Box(.12f, .9f, .7f, beam, CUT.x + s * 1, .45f, CUT.y + .4f);
        foreach (var (dx, c) in new[] { (-.5f, 0x2fe07a), (.5f, 0xdff6ff) }) Sc.Mesh(Geo.Octahedron(.16f), M.Std(c, emissive: c, emissiveIntensity: .5f, metal: .2f, rough: .1f)).At(CUT.x + dx, 1.15f, CUT.y + .4f);
        W.Sign("GEM CUTTER", CUT.x, 3.5f, CUT.y + 1.2f, false);

        STATIONS.Add(new Station { id = "saw", x = SAW.x, z = SAW.y + 2.6f, r = 3.4f, n = "Sawmill" });
        STATIONS.Add(new Station { id = "house", x = HB.x, z = HB.y + 2.4f, r = 3.2f, n = "House builder" });
        STATIONS.Add(new Station { id = "kiln", x = KILN.x, z = KILN.y + 2.6f, r = 3.4f, n = "Brickworks" });
        STATIONS.Add(new Station { id = "gem", x = GEM.x, z = GEM.y + 2, r = 3.2f, n = "Jeweller" });
        STATIONS.Add(new Station { id = "carve", x = CARVE.x, z = CARVE.y + 1.8f, r = 3, n = "Carve bench" });
        STATIONS.Add(new Station { id = "cut", x = CUT.x, z = CUT.y + 1.8f, r = 3, n = "Gem cutter" });
        // gambling table: green felt, dice, chips and a lamp
        { var G = new Vector2(12, -26);
          Cyl(.9f, 1.0f, .08f, M.Std(0x1d6b3a, Tex.Cloth("#1d6b3a")), G.x, .92f, G.y); Cyl(.1f, .14f, .9f, beam, G.x, .45f, G.y);
          Cyl(.95f, .95f, .1f, plank, G.x, .86f, G.y); Cyl(.4f, .5f, .08f, beam, G.x, .04f, G.y);
          foreach (var (dx, dz, c) in new[] { (-.4f, .1f, 0xd8452f), (-.4f, .1f, 0xd8452f), (.35f, -.3f, 0xf2c230), (.45f, .2f, 0x2a6ad8) }) Cyl(.1f, .1f, .04f, M.Std(c, rough: .5f), G.x + dx, 1.0f + (dx < 0 ? .04f : 0), G.y + dz, null, 12);
          Box(.16f, .16f, .16f, linen, G.x + .1f, 1.04f, G.y + .1f).RotY(.5f); Box(.16f, .16f, .16f, linen, G.x - .1f, 1.04f, G.y - .15f).RotY(1.1f);
          Cyl(.02f, .02f, 2.2f, iron, G.x + 1.2f, 1.1f, G.y, null, 6); Box(.3f, .3f, .3f, glow, G.x + 1.2f, 2.3f, G.y);
          W.Sign("GAMBLING", G.x, 3.3f, G.y, false);
          STATIONS.Add(new Station { id = "gamble", x = G.x, z = G.y + 1.8f, r = 3.2f, n = "Gambling table" }); }
        // mirror: a standing glass in a wooden frame
        { var mp = new Vector2(-18.2f, 10); /* beside the gear stall, clear of the houses */ var mg = Sc.Group(mp.x, 0, mp.y); mg.RotY(.5f);
          Box(1.5f, 2.4f, .12f, beam, 0, 1.3f, 0, mg); Box(1.26f, 2.16f, .06f, M.Std(0xcfe6f0, emissive: 0x6a8a9a, emissiveIntensity: .35f, metal: .9f, rough: .05f), 0, 1.3f, .05f, mg);
          foreach (var sd in new[] { -1, 1 }) Box(.1f, .5f, .1f, beam, sd * .6f, .25f, -.2f, mg).Rot(.3f, 0, 0);
          STATIONS.Add(new Station { id = "mirror", x = mp.x + .3f, z = mp.y + 1.8f, r = 2.6f, n = "Mirror" }); }
        // gear: an open wardrobe stall beside the mirror
        { var P = new Vector2(-14, 9);
          Shed(P.x, P.y, 3.4f, 2, M.Std(map: Tex.Cloth("#6a2a22"))); Box(3.2f, 1.9f, .1f, plank, P.x, 1.15f, P.y - .95f);
          foreach (var (dx, shirt, cap) in new[] { (-.85f, W.plaidRed, 0xd8452f), (.85f, W.plaidGreen, 0xf2c230) })
          {
              Cyl(.04f, .04f, 1.1f, beam, P.x + dx, .55f, P.y - .3f, null, 8); Box(.62f, .7f, .32f, shirt, P.x + dx, 1.35f, P.y - .3f);
              Sc.Ball(.17f, linen, P.x + dx, 1.88f, P.y - .3f); Cyl(.14f, .2f, .14f, M.Std(cap, rough: .5f), P.x + dx, 2.05f, P.y - .3f);
              foreach (var s in new[] { -1, 1 }) Box(.18f, .16f, .28f, W.leather, P.x + dx + s * .14f, .09f, P.y + .35f);
          }
          W.Sign("GEAR", P.x, 3.5f, P.y + 1.2f, false);
          STATIONS.Add(new Station { id = "gear", x = P.x, z = P.y + 2, r = 2.6f, n = "Gear" }); }
        // forge: furnace, anvil and the blacksmith
        { var P = new Vector2(14, 10);
          Shed(P.x, P.y, 3.6f, 2.4f, slate);
          Box(1.3f, 1.1f, .9f, stoneWall, P.x - 1, .55f, P.y - .7f); Box(.6f, .45f, .06f, glow, P.x - 1, .55f, P.y - .23f); Box(.45f, 2.6f, .45f, stoneWall, P.x - 1, 2.3f, P.y - .8f);
          Cyl(.26f, .32f, .55f, beam, P.x + .5f, .28f, P.y + .3f); Box(.75f, .2f, .32f, iron, P.x + .5f, .72f, P.y + .3f); Box(.3f, .12f, .22f, iron, P.x + .5f, .59f, P.y + .3f); Box(.28f, .1f, .16f, iron, P.x + 1, .74f, P.y + .3f);
          AddVillager(P.x + .5f, P.y - .45f, 0, W.leather, "cap", "hammer", 5);
          W.Sign("FORGE", P.x, 3.5f, P.y + 1.3f, false);
          STATIONS.Add(new Station { id = "forge", x = P.x, z = P.y + 2.2f, r = 3, n = "Forge" }); }
        var ringM = M.Basic(new Color(1, .82f, .25f, .55f), transparent: true);
        foreach (var q in STATIONS)
        {
            Sc.Mesh(Geo.Ring(1.1f, 1.3f, 40), ringM, null, false).Rot(-Mathf.PI / 2, 0, 0).At(q.x, .05f, q.z);
            var sp = Spr.Make(StationIcon(q.id), false, false); sp.size = 1.6f; sp.t.localPosition = new Vector3(q.x, 4.2f, q.z);
        }
        foreach (var p in new[] { new Vector2(-3.6f, -1), new Vector2(3.6f, -1), new Vector2(-4, -8), new Vector2(4, -8) }) { Cyl(.06f, .08f, 2.2f, beam, p.x, 1.1f, p.y); Box(.22f, .28f, .22f, glow, p.x, 2.3f, p.y); Cyl(.02f, .2f, .14f, black, p.x, 2.52f, p.y); }
        // smoke
        var pp = new Painter(128, 128); pp.RadialRect(64, 64, 4, 62, 0, 0, 128, 128, new[] { 0f, 1f }, new[] { Painter.Hex("#ffffffcc"), Painter.Hex("#ffffff00") });
        puffTex = Tex.Make(pp);
        for (int i = 0; i < 22; i++) { var s = Spr.Make(puffTex, false, true); s.color = C(0xb9b0a6); s.u = i / 22f; puffs.Add(s); }
        Sc.Mesh(Geo.Ring(5.8f, 6, 64), M.Basic(new Color(1, .77f, .29f, .3f), transparent: true), null, false).Rot(-Mathf.PI / 2, 0, 0).At(0, .04f, 0);
    }

    // simple painted versions of the station emoji
    Texture2D StationIcon(string id)
    {
        var p = new Painter(128, 128);
        p.Ellipse(64, 64, 58, 58, 0, Painter.Hex("#000a"));
        var ring = new List<Vector2>(); for (int i = 0; i <= 64; i++) { float a = i / 64f * TAU; ring.Add(new Vector2(64 + Mathf.Cos(a) * 58, 64 + Mathf.Sin(a) * 58)); }
        p.Stroke(ring, 5, Painter.Hex("#ffd23f"));
        switch (id)
        {
            case "gear": { var d = new List<Vector2> { new Vector2(44, 36), new Vector2(84, 36), new Vector2(102, 56), new Vector2(88, 66), new Vector2(82, 60), new Vector2(82, 94), new Vector2(46, 94), new Vector2(46, 60), new Vector2(40, 66), new Vector2(26, 56) }; p.Fill(d, Painter.Hex("#d8452f")); p.FillRect(62, 40, 4, 54, "#f0dcc0"); break; }
            case "forge": p.FillRect(30, 54, 62, 16, "#aab2bc"); p.FillRect(92, 56, 12, 9, "#aab2bc"); p.FillRect(50, 70, 26, 18, "#7a828c"); p.FillRect(40, 88, 46, 9, "#aab2bc"); p.FillRect(54, 30, 34, 14, "#d0d6dc"); p.Line(62, 40, 38, 24, 6, Painter.Hex("#9a6a38")); break;
            case "mirror": p.Ellipse(64, 64, 28, 38, 0, "#cfe6f0"); p.Ellipse(64, 64, 20, 30, 0, "#e8f6ff"); break;
            case "saw": p.FillRect(30, 52, 64, 26, "#8a5a2c"); p.Ellipse(94, 65, 11, 13, 0, "#d9a866"); p.Ellipse(94, 65, 5, 6, 0, "#a9763e"); p.Line(34, 58, 88, 58, 2, Painter.Hex("#5a3818")); p.Line(34, 70, 88, 70, 2, Painter.Hex("#5a3818")); break;
            case "house": { var d = new List<Vector2> { new Vector2(30, 66), new Vector2(64, 34), new Vector2(98, 66) }; p.Fill(d, Painter.Hex("#c8442a")); p.FillRect(38, 66, 52, 32, "#f0dcc0"); p.FillRect(58, 76, 12, 22, "#8a5a32"); break; }
            case "kiln": for (int r = 0; r < 3; r++) for (int c = 0; c < 2; c++) { float x = 30 + c * 34 + (r % 2) * 17, y = 42 + r * 16; p.FillRect(x, y, 32, 14, "#c0532f"); } break;
            case "gem": { var d = new List<Vector2> { new Vector2(40, 52), new Vector2(52, 38), new Vector2(76, 38), new Vector2(88, 52), new Vector2(64, 92) }; p.Fill(d, Painter.Hex("#46d8ff")); p.Fill(new List<Vector2> { new Vector2(52, 38), new Vector2(76, 38), new Vector2(64, 52) }, Painter.Hex("#bff2ff")); break; }
            case "carve": p.Ellipse(64, 46, 14, 16, 0, "#9a9a9a"); p.FillRect(46, 60, 36, 34, "#8a8a8a"); p.FillRect(40, 92, 48, 8, "#6a6a6a"); break;
            default: foreach (var a in new[] { 0f, Mathf.PI / 2 }) { p.Ellipse(64, 64, 34, 7, a, "#fff2a0"); } p.Ellipse(64, 64, 9, 9, 0, "#ffffff"); break;
        }
        return Tex.Make(p);
    }

    void Shed(float px, float pz, float w, float d, Material roofM)
    {
        foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Cyl(.1f, .12f, 2.6f, W.beam, px + sx * w / 2, 1.3f, pz + sz * d / 2);
        foreach (var s in new[] { -1, 1 }) Box(w / 2 + .5f, .09f, d + .7f, roofM, px + s * (w / 4 + .1f), 2.95f, pz).Rot(0, 0, -s * .36f);
        Box(w + .2f, .14f, .14f, W.beam, px, 2.62f, pz + d / 2);
    }

    // ---------- undergrowth: ferns, flowers, mushrooms and fallen timber (forest only)
    void Undergrowth()
    {
        Func<float, float, bool> clear = (x, z) => Mathf.Abs(x) < 2.2f && z > 0 || Mathf.Abs(z) < 2.2f || hypot(x, z) < 24;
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
        if (kind == "stone") { SetBricks(((n * 2 - 1) % 120) + 1); FX.I.Burst(KILN.x, .8f, KILN.y + 1.5f, brickMat, 6, 2); }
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
                var m = ore ? Sc.Mesh(W.chunk, FX.ItemMat(kv.Key), null, false) : Sc.Mesh(W.logGeo, W.logMat, null, false);
                if (!ore) m.Sc1(.6f); m.Vis(false); m.SetParent(grp, false);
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
        if (workId != null) Working(dt);
        foreach (var p in puffs)
        {
            p.u = (p.u + dt * .16f) % 1;
            p.t.localPosition = V(KILN.x + .4f + p.u * 1.6f + Mathf.Sin(p.u * 9) * .15f, 2.5f + p.u * 3.6f, KILN.y - 1.1f);
            p.size = .35f + p.u * 1.5f; p.opacity = .55f * (1 - p.u) * Mathf.Min(1, p.u * 8);
        }
        foreach (var v in villagers)
        {
            float s = Mathf.Sin(clock * v.speed);
            v.arm1.localRotation = R.EulerXYZ(v.speed < 2 ? -.3f + s * .2f : -1 + s * .65f, 0, .08f);
            v.arm0.localRotation = R.EulerXYZ(v.speed < 2 ? 0 : -.8f, 0, -.08f);
            var gp = v.g.localPosition; gp.y = Mathf.Abs(s) * .01f; v.g.localPosition = gp;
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
            if (p < .5f && (workChip -= dt) < 0) { workChip = .08f; FX.I.Burst(KILN.x + .4f, .6f, KILN.y + .5f, FX.I.sparkMat, 3, 1.2f); }
            for (int i = 0; i < workBricks.Count; i++)
            {
                bool on = p > .5f + i * .1f; if (on && !workBricks[i].gameObject.activeSelf) { PopIn(workBricks[i]); FX.I.Burst(KILN.x - 1.6f + (i - 1.5f) * .3f, 1, KILN.y, brickMat, 4, 1.3f); }
                if (!on) workBricks[i].Vis(false);
            }
        }
        if (p < 1) return;
        foreach (var o in workPlanks) o.Vis(false); foreach (var o in workBricks) o.Vis(false); workLog.Vis(false);
        var id = workId; workId = null; Menu.OpenStation(id);
    }

    public void Collide(Action<float, float, float> push)
    {
        var S = Game.S;
        push(0, -3.4f, 1.6f); push(SAW.x, SAW.y, 2.3f); push(SAW.x - 2.6f, SAW.y, 1.1f); push(KILN.x + .4f, KILN.y - .8f, 1.6f); push(KILN.x - 1.6f, KILN.y, .9f); push(KILN.x, KILN.y + 1.5f, 1); push(KILN.x + 1.2f, KILN.y + 1.5f, 1);
        foreach (var s in new[] { -1.2f, 0, 1.2f }) push(GEM.x + s, GEM.y, 1.4f);
        for (int i = 0; i < houses.Count; i++) if (i < S.houses) push(houses[i].x, houses[i].z, 3.2f);
        push(CARVE.x, CARVE.y, 1.7f); push(CUT.x, CUT.y, 1.7f);
    }
}
