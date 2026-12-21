using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static R;

// Building blocks shared by the village and the depots. Everything is built in a parent group
// whose front faces +z.
public static class Kit
{
    static World W { get { return World.I; } }
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    // merge everything under root that never moves on its own into one mesh per material, so it is drawn in far fewer calls
    public static void Bake(Transform root, ICollection<Transform> skip = null)
    {
        var sets = new Dictionary<(Material, ShadowCastingMode), List<CombineInstance>>(); var toRoot = root.worldToLocalMatrix;
        foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = f.GetComponent<MeshRenderer>(); if (r == null || f.name != "m") continue;
            bool keep = false; for (var t = f.transform; t != root; t = t.parent) keep |= !t.gameObject.activeSelf || skip != null && skip.Contains(t);
            if (keep) continue;
            var mats = r.sharedMaterials;
            for (int s = 0; s < f.sharedMesh.subMeshCount; s++)
            {
                var key = (mats[Mathf.Min(s, mats.Length - 1)], r.shadowCastingMode);
                if (!sets.TryGetValue(key, out var l)) sets[key] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = toRoot * f.transform.localToWorldMatrix });
            }
            Object.Destroy(r); Object.Destroy(f);
        }
        foreach (var kv in sets)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 }; mesh.CombineMeshes(kv.Value.ToArray());
            var go = new GameObject("baked"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key.Item1; r.shadowCastingMode = kv.Key.Item2; r.receiveShadows = true;
        }
    }

    public static Material Flat(int color, float rough = .85f, float metal = 0, int emissive = 0)
    {
        var key = "f" + color + "/" + rough + "/" + metal + "/" + emissive;
        if (!cache.TryGetValue(key, out var m)) cache[key] = m = M.Std(color, rough: rough, metal: metal, emissive: emissive);
        return m;
    }

    // staggered roof tiles, painted once per colour
    public static Material Shingle(string col)
    {
        if (cache.TryGetValue(col, out var m)) return m;
        var p = new Painter(256, 256); p.FillRect(0, 0, 256, 256, col);
        for (int row = 0; row < 8; row++)
            for (int i = -1; i < 9; i++)
            {
                float x = i * 32 + (row % 2) * 16, y = row * 32;
                float v = rnd(-1, 1); p.FillRect(x + 1, y, 30, 27, v > 0 ? new Color(1, 1, 1, v * .16f) : new Color(0, 0, 0, -v * .2f));
                p.Ellipse(x + 16, y + 26, 15, 5, 0, col);
                p.FillRect(x, y, 2, 30, new Color(0, 0, 0, .35f));
                p.FillRect(x, y + 29, 32, 3, new Color(0, 0, 0, .4f));
            }
        var t = Tex.Make(p, new Vector2(2, 1));
        return cache[col] = M.Std(map: t, normal: Tex.Normals(p, t, 2), rough: .7f);
    }

    public static Material Plaster(int color)
    {
        var key = "p" + color;
        if (!cache.TryGetValue(key, out var m)) cache[key] = m = M.Std(color, Tex.Cloth("#e8e0d0"), doubleSide: true);
        return m;
    }

    public static Transform Box(Transform p, float w, float h, float d, Material m, float x, float y, float z) { return Sc.Box(w, h, d, m, x, y, z, p); }
    public static Transform Cyl(Transform p, float r1, float r2, float h, Material m, float x, float y, float z, int seg = 14) { return Sc.Cyl(r1, r2, h, m, x, y, z, p, seg); }

    // a rough stone footing with blocks standing proud of it
    public static void Stones(Transform p, float x, float z, float w, float h, float d)
    {
        Box(p, w, h, d, W.stoneWall, x, h / 2, z);
        var dark = Flat(0x6f6a62, .95f); var light = Flat(0xa29b8e, .95f);
        for (float u = -w / 2 + .25f; u < w / 2 - .2f; u += .46f)
            foreach (var s in new[] { -1, 1 })
                Box(p, rnd(.26f, .4f), rnd(.14f, .24f), .1f, rnd(0, 1) > .5f ? dark : light, x + u, rnd(.14f, h - .12f), z + s * d / 2);
        for (float u = -d / 2 + .25f; u < d / 2 - .2f; u += .46f)
            foreach (var s in new[] { -1, 1 })
                Box(p, .1f, rnd(.14f, .24f), rnd(.26f, .4f), rnd(0, 1) > .5f ? dark : light, x + s * w / 2, rnd(.14f, h - .12f), z + u);
    }

    // timber framed walls: plaster, corner posts, rails and braces
    public static void Walls(Transform p, float x, float y, float z, float w, float h, float d, int plaster)
    {
        var beam = W.beam;
        Box(p, w, h, d, Plaster(plaster), x, y + h / 2, z);
        foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Box(p, .18f, h, .18f, beam, x + sx * w / 2, y + h / 2, z + sz * d / 2);
        foreach (var sz in new[] { -1, 1 })
        {
            foreach (var yy in new[] { .07f, h - .07f }) Box(p, w + .1f, .14f, .1f, beam, x, y + yy, z + sz * (d / 2 + .02f));
            foreach (var sx in new[] { -1, 1 }) Box(p, .1f, Mathf.Sqrt(h * h + .36f) - .1f, .06f, beam, x + sx * (w / 2 - .34f), y + h / 2, z + sz * (d / 2 + .02f)).Rot(0, 0, sx * Mathf.Atan2(.6f, h));
        }
        foreach (var sx in new[] { -1, 1 })
        {
            foreach (var yy in new[] { .07f, h * .5f, h - .07f }) Box(p, .1f, .12f, d + .1f, beam, x + sx * (w / 2 + .02f), y + yy, z);
            Box(p, .1f, h, .12f, beam, x + sx * (w / 2 + .02f), y + h / 2, z);
        }
    }

    // a tiled gable roof. The gable faces the front unless sideways is set (ridge running left to right)
    public static Transform Gable(Transform p, float x, float y, float z, float w, float d, float h, Material roof, int plaster, bool sideways = false)
    {
        var g = Sc.Group(x, y, z, p); if (sideways) g.RotY(Mathf.PI / 2);
        const float o = .35f;
        float half = w / 2 + o, drop = h * half / (w / 2), len = Mathf.Sqrt(half * half + drop * drop), a = Mathf.Atan2(drop, half);
        foreach (var s in new[] { -1, 1 })
            for (int i = 0; i < 4; i++)
            {
                float u = (i + .5f) / 4; // 0 at the ridge, 1 at the eave
                var t = Box(g, len / 4 + .1f, .1f, d + 2 * o - (i % 2) * .05f, roof, s * (half * u + Mathf.Sin(a) * .05f), h - drop * u + Mathf.Cos(a) * .05f, 0);
                t.Rot(0, 0, -s * (a - .07f));
            }
        var tri = new Shape2().MoveTo(-w / 2, 0).LineTo(w / 2, 0).LineTo(0, h); var gm = Plaster(plaster);
        foreach (var s in new[] { -1, 1 })
        {
            Sc.Mesh(Geo.ShapeGeo(tri), gm, g).At(0, 0, s * d / 2);
            float zz = s * (d / 2 + o - .02f);
            foreach (var k in new[] { -1, 1 }) Box(g, len + .06f, .14f, .12f, W.beam, k * half / 2, h - drop / 2 + .02f, zz).Rot(0, 0, -k * a);
            Box(g, .12f, h, .08f, W.beam, 0, h / 2, s * (d / 2 + .02f));
            Box(g, w * .55f, .1f, .07f, W.beam, 0, h * .42f, s * (d / 2 + .02f));
        }
        Cyl(g, .09f, .09f, d + 2 * o + .2f, W.beam, 0, h + .08f, 0, 8).Rot(Mathf.PI / 2, 0, 0);
        return g;
    }

    // a four sided roof with upturned corners
    public static void Hip(Transform p, float x, float y, float z, float w, float d, float h, Material roof, float top = .18f)
    {
        var geo = Geo.Cylinder(top, 1, 1, 4).RotateY(Mathf.PI / 4);
        Sc.Mesh(geo, roof, p).At(x, y + h / 2, z).Sc3(w * .707f, h, d * .707f);
        Box(p, w + .1f, .09f, d + .1f, W.beam, x, y, z);
        foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
            Box(p, .34f, .1f, .14f, Flat(0xe0b050, .4f, .6f), x + sx * w / 2, y + .1f, z + sz * d / 2).Rot(0, -sx * sz * Mathf.PI / 4, sx * .6f);
    }

    public static void Window(Transform p, float x, float y, float z, int shutter = 0x3f6b52, float s = 1)
    {
        var g = Sc.Group(x, y, z, p); g.Sc1(s);
        Box(g, .46f, .54f, .05f, W.glow, 0, 0, 0);
        foreach (var yy in new[] { -.3f, 0, .3f }) Box(g, .56f, yy == 0 ? .035f : .08f, .1f, W.beam, 0, yy, .02f);
        foreach (var xx in new[] { -.26f, 0, .26f }) Box(g, xx == 0 ? .035f : .08f, .66f, .1f, W.beam, xx, 0, .02f);
        if (shutter != 0) foreach (var k in new[] { -1, 1 }) { Box(g, .2f, .6f, .06f, Flat(shutter), k * .41f, 0, 0); foreach (var yy in new[] { -.18f, .18f }) Box(g, .2f, .04f, .08f, W.beam, k * .41f, yy, 0); }
    }

    // plank door in a stone arch
    public static void ArchDoor(Transform p, float x, float z, float w = .9f, float h = 1.5f)
    {
        Box(p, w, h, .08f, W.plank, x, h / 2, z);
        foreach (var k in new[] { -.25f, 0, .25f }) Box(p, .03f, h, .1f, W.beam, x + k * w, h / 2, z);
        for (int i = 0; i <= 8; i++)
        {
            float a = i / 8f * Mathf.PI;
            Box(p, .22f, .2f, .18f, W.stoneWall, x + Mathf.Cos(a) * (w / 2 + .08f), h + Mathf.Sin(a) * .28f, z).Rot(0, 0, a);
        }
        foreach (var k in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Box(p, .2f, h / 4 - .03f, .18f, W.stoneWall, x + k * (w / 2 + .08f), h * (i + .5f) / 4, z);
        Sc.Ball(.05f, W.gold, x + w * .3f, h * .48f, z + .08f, p);
    }

    public static void Chimney(Transform p, float x, float y, float z, float h)
    {
        Box(p, .44f, h, .44f, W.stoneWall, x, y + h / 2, z);
        Box(p, .58f, .12f, .58f, Flat(0x6f6a62, .95f), x, y + h, z);
        Box(p, .2f, .18f, .2f, W.black, x, y + h + .12f, z);
    }

    public static void Awning(Transform p, float x, float y, float z, float w, Material a, Material b)
    {
        int n = Mathf.Max(2, Mathf.RoundToInt(w / .4f)); float sw = w / n;
        for (int i = 0; i < n; i++)
        {
            float xx = x - w / 2 + sw * (i + .5f);
            Box(p, sw, .05f, .95f, i % 2 == 1 ? a : b, xx, y, z + .4f).Rot(.4f, 0, 0);
            Box(p, sw * .8f, .16f, .03f, i % 2 == 1 ? a : b, xx, y - .26f, z + .83f);
        }
    }

    public static void Crate(Transform p, float x, float y, float z, float s = .6f)
    {
        var g = Sc.Group(x, y, z, p); g.RotY(rnd(-.3f, .3f));
        Box(g, s, s, s, W.plank, 0, s / 2, 0);
        foreach (var k in new[] { -1, 1 }) { Box(g, s + .04f, .07f, .07f, W.beam, 0, s / 2 + k * s / 2, s / 2); Box(g, .07f, s + .04f, .07f, W.beam, k * s / 2, s / 2, s / 2); }
    }

    public static void Barrel(Transform p, float x, float z, float s = 1)
    {
        if (Models.Place("barrel", x, 0, z, 1.1f * s, rnd(0, TAU), p) != null) return;
        Cyl(p, .26f * s, .26f * s, .75f * s, W.beam, x, .38f * s, z);
    }

    // logs lying along x, or along z when turned
    public static void LogPile(Transform p, float x, float z, int rows, float len, bool turned = false)
    {
        var g = Sc.Group(x, 0, z, p); if (turned) g.RotY(Mathf.PI / 2);
        for (int r = 0; r < rows; r++)
            for (int i = 0; i < rows - r; i++)
                Sc.Mesh(Geo.Cylinder(.2f, .2f, len + rnd(-.15f, .15f), 12).RotateZ(Mathf.PI / 2), new[] { W.barkMats[0], W.stumpTop, W.stumpTop }, g).At(rnd(-.08f, .08f), .2f + r * .33f, (i - (rows - r - 1) / 2f) * .41f);
    }

    public static void Planks(Transform p, float x, float y, float z, int n)
    {
        for (int i = 0; i < n; i++) Box(p, 1.3f, .09f, .28f, W.plank, x + rnd(-.06f, .06f), y + .06f + (i / 3) * .1f, z + (i % 3 - 1) * .31f);
    }

    public static void Stump(Transform p, float x, float z, bool axe = true)
    {
        Sc.Mesh(Geo.Cylinder(.28f, .34f, .5f, 14), new[] { W.barkMats[0], W.stumpTop, W.stumpTop }, p).At(x, .25f, z);
        if (!axe) return;
        var a = Sc.Group(x, .52f, z, p); a.Rot(0, .4f, -.7f);
        Cyl(a, .03f, .035f, .7f, W.beam, 0, .34f, 0, 8); Box(a, .24f, .18f, .05f, W.iron, .08f, .02f, 0);
    }

    public static Transform Saw(Transform p, float r, float x, float y, float z)
    {
        var blade = Sc.Group(x, y, z, p);
        Sc.Mesh(Geo.Cylinder(r, r, .04f, 40).RotateX(Mathf.PI / 2), W.iron, blade);
        for (int i = 0; i < 20; i++)
        {
            float a = i / 20f * TAU; var t = Sc.Mesh(Geo.Cone(r * .12f, r * .26f, 3), W.iron, blade);
            t.At(Mathf.Cos(a) * r * 1.07f, Mathf.Sin(a) * r * 1.07f, 0); t.Rot(0, 0, a - .9f);
        }
        Sc.Mesh(Geo.Cylinder(r * .2f, r * .2f, .1f, 16).RotateX(Mathf.PI / 2), W.black, blade);
        foreach (var k in new[] { 0, 1, 2 }) Box(blade, r * 1.3f, .05f, .05f, Flat(0x5a626a, .4f, .8f), 0, 0, 0).Rot(0, 0, k * Mathf.PI / 3);
        return blade;
    }

    public static Transform Cog(Transform p, float r, float x, float y, float z)
    {
        var g = Sc.Group(x, y, z, p); var m = Flat(0xb08a4a, .35f, .8f);
        Sc.Mesh(Geo.Torus(r, r * .18f, 8, 24), m, g);
        for (int i = 0; i < 8; i++) { float a = i / 8f * TAU; Box(g, r * .34f, r * .3f, .08f, m, Mathf.Cos(a) * r * 1.22f, Mathf.Sin(a) * r * 1.22f, 0).Rot(0, 0, a); }
        foreach (var k in new[] { 0, 1 }) Box(g, r * 2, r * .2f, .06f, m, 0, 0, 0).Rot(0, 0, k * Mathf.PI / 2);
        return g;
    }

    // a pile of rock with a few boulders stuck to it
    public static void Outcrop(Transform p, float x, float z, float w, float h)
    {
        var a = Flat(0x8b8881, .98f); var b = Flat(0x74716c, .98f); var c = Flat(0x9d998f, .98f);
        for (int i = 0; i < 16; i++)
        {
            float u = rnd(-.5f, .5f), top = h * (1 - Mathf.Abs(u) * 1.1f), r = rnd(.6f, 1.15f);
            var m = Sc.Mesh(Geo.Dodecahedron(r), i % 3 == 0 ? b : i % 3 == 1 ? c : a, p);
            m.At(x + u * w, Mathf.Max(.3f, rnd(.1f, 1) * top - .5f), z + rnd(-.6f, .4f)); m.Rot(rnd(0, 3), rnd(0, 3), 0); m.Sc3(1, rnd(.8f, 1.4f), .9f);
        }
    }

    public static void Crystal(Transform p, float x, float y, float z, float s, int col)
    {
        var m = M.Std(col, emissive: col, emissiveIntensity: .7f, metal: .2f, rough: .1f);
        Sc.Mesh(Geo.Octahedron(s), m, p).At(x, y + s * 1.3f, z).Sc3(.6f, 1.6f, .6f);
        Sc.Mesh(Geo.Octahedron(s * .6f), m, p).At(x + s * .6f, y + s * .5f, z).Rot(0, 0, -.5f).Sc3(.6f, 1.5f, .6f);
    }

    // a carved round shop sign with a solid emblem on it, mounted on the front of a building
    public static void Emblem(Transform p, string id, float x, float y, float z)
    {
        var g = Sc.Group(x, y, z, p);
        Cyl(g, .52f, .52f, .1f, W.beam, 0, 0, 0, 28).Rot(Mathf.PI / 2, 0, 0);
        Cyl(g, .42f, .42f, .04f, Flat(0xe8c98a), 0, 0, .06f, 28).Rot(Mathf.PI / 2, 0, 0);
        Sc.Mesh(Geo.Torus(.49f, .045f, 8, 36), W.gold, g).At(0, 0, .05f);
        var i = Sc.Group(0, 0, .13f, g); var iron = Flat(0x4a5058, .35f, .7f); var steel = Flat(0xc8d0d8, .3f, .8f); var wood = Flat(0x7a4a24); var red = Flat(0xc8442a);
        switch (id)
        {
            case "forge": Box(i, .42f, .12f, .1f, iron, 0, .05f, 0); Sc.Mesh(Geo.Cone(.065f, .2f, 8), iron, i).At(-.29f, .05f, 0).Rot(0, 0, Mathf.PI / 2); Box(i, .16f, .14f, .08f, iron, 0, -.08f, 0); Box(i, .34f, .07f, .1f, iron, 0, -.17f, 0); break;
            case "saw": Saw(i, .2f, 0, 0, 0); break;
            case "house": Box(i, .36f, .26f, .08f, Flat(0xf4efe2), 0, -.11f, 0); foreach (var k in new[] { -1, 1 }) Box(i, .34f, .09f, .1f, red, k * .12f, .11f, 0).Rot(0, 0, -k * .7f); Box(i, .09f, .15f, .1f, wood, 0, -.16f, 0); break;
            case "kiln": for (int r = 0; r < 3; r++) for (int c = 0; c < 2; c++) Box(i, .24f, .11f, .08f, red, -.13f + c * .26f + (r % 2) * .06f - .03f, -.15f + r * .14f, 0); break;
            case "gem": Sc.Mesh(Geo.Torus(.18f, .045f, 10, 28), W.gold, i).At(0, -.07f, 0); Sc.Mesh(Geo.Octahedron(.13f), Flat(0xff4f6d, .15f, .3f, 0x601020), i).At(0, .17f, .02f); break;
            case "cut": Sc.Mesh(Geo.Octahedron(.26f), Flat(0x46d8ff, .1f, .3f, 0x105060), i).Sc3(1, 1.1f, .5f); break;
            case "carve": Sc.Ball(.11f, Flat(0xb8b4ac), 0, .11f, 0, i); Box(i, .26f, .2f, .1f, Flat(0xb8b4ac), 0, -.07f, 0); Box(i, .36f, .07f, .12f, iron, 0, -.21f, 0); break;
            case "gamble":
                Box(i, .3f, .3f, .14f, Flat(0xf6f2e8), 0, 0, 0).Rot(0, 0, .3f);
                foreach (var d in new[] { new Vector2(0, 0), new Vector2(-.08f, .08f), new Vector2(.08f, -.08f) }) Sc.Ball(.03f, W.black, d.x, d.y, .08f, i);
                break;
            case "fish": Sc.Ball(.2f, Flat(0x5aa8d8, .4f), -.04f, 0, 0, i, 1.4f, .85f, .5f); Sc.Mesh(Geo.Cone(.14f, .18f, 3), Flat(0x3a82b0, .5f), i).At(.24f, 0, 0).Rot(0, 0, Mathf.PI / 2).Sc3(1, 1, .4f); Sc.Ball(.03f, W.black, -.16f, .04f, .09f, i); break;
            case "gear": Box(i, .34f, .24f, .09f, red, 0, .05f, 0); Sc.Mesh(Geo.Cone(.24f, .24f, 4).RotateY(Mathf.PI / 4), red, i).At(0, -.18f, 0).Rot(Mathf.PI, 0, 0).Sc3(1, 1, .26f); Box(i, .06f, .34f, .11f, W.gold, 0, -.01f, 0); break;
        }
        if (id == "forge") foreach (var k in new[] { -1, 1 }) Box(i, .05f, .36f, .03f, steel, 0, .02f, -.04f).Rot(0, 0, k * .9f);
    }

    // name board with an optional second line for counts
    public static TextMesh Board(Transform p, string title, float x, float y, float z, float s = .8f)
    {
        var (board, _, sub) = W.Sign(title, 0, 0, 0, false);
        board.SetParent(p, false); board.localPosition = new Vector3(x, y, z); board.localScale = new Vector3(s, s, s);
        return sub;
    }
}
