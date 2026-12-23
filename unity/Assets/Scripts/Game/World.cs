using System;
using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// A tree or a rock (the web game's `t` objects).
public class Node
{
    public bool lucky; public float gold; public Transform beam;
    public MeshRenderer[] bodyR; public Material[] bodyMats;
    public float x, z, s = 1, age, hp, max, bend, bendV, sq, sqV, barT, ghost = 1, rotY, bump;
    public bool carried, boss, minion, corrupt;
    public float healT; /* seconds until it starts to heal, endless only */ public int d, k, variant; public MeshRenderer skin; public bool live, rock, herb, dig, big, found; // dig = buried treasure, big = the one a full map leads to, found = you can see where it is
    public string rl { get { return dig ? "isle" : herb ? "herb" : rock ? "mine" : "wood"; } }
    public Kind Kd { get { return Data.KindOf(rock, herb, k, dig); } }
    public string state = "up";
    public Transform g, top, trunk, leaves, stump, body, rubble, notch, crack;
    public MeshFilter trunkF, leavesF; public MeshRenderer trunkR, leavesR, stumpR;
    public Vector3 axis = Vector3.right; public Vector2 dir;
    public Material mat;
    // the rock shape's box in game (three.js) space; z is mirrored but sizes are not
    public Bounds bodyBounds() { return body.GetComponentInChildren<MeshRenderer>().bounds; }
}

// Builds the world exactly like the top of start() in index.html.
public partial class World
{
    public static World I;
    public Transform root;
    public Material[] leafMats, barkMats; public Material stumpTop;
    public Dictionary<string, Material> tinted = new Dictionary<string, Material>();
    public Material[] rockMats, distRock, veinMats; public Material hotVein, gemMat;
    public Geo[] trunkGeo; public Geo[][] foliageGeo; public Geo[][] trunkVar, crownVar; const int NV = 6; public Geo stumpGeo, boulder, veinGeo, chunk, logGeo;
    public List<Node> trees = new List<Node>(), rocks = new List<Node>();
    public List<Transform> decor = new List<Transform>(), dWood = new List<Transform>(), dMine = new List<Transform>(), baseObjs = new List<Transform>(), gravels = new List<Transform>();
    public Material thatch; public Geo shardGeo;
    public Material plank, beam, stoneWall, plaster, glow, iron, gold, black, skin, denim, leather, hair, plaidRed, plaidGreen, apron, linen, logMatBark;
    public Material[] logMat;
    public Transform floor; public Material floorMat;
    public Transform sky; public Material skyMat;
    public Light sun;
    public Grass grass;
    public List<Portal> portals = new List<Portal>();
    public List<Gate> gates = new List<Gate>();
    public Weather weather;
    public static readonly Vector3 sunDir = new Vector3(-.7f, .4f, -.3f).normalized;
    public int seaIdx = 1;

    public class Portal { public Transform g, disc; public float x, z; public string to; public Label label; }
    public class Gate { public District D; public int i; public Transform gg, side, front; public MeshFilter frontF; public TextMesh title, sub; }

    // ---------- helpers
    static Color Lin(Color linear) { return linear.gamma; }
    public static Color Lin(Vector3 v) { return new Color(v.x, v.y, v.z).gamma; }
    Transform Slice(List<Transform> into, Action fn) { int n = root.childCount; fn(); for (int i = n; i < root.childCount; i++) into.Add(root.GetChild(i)); return root; }

    public World()
    {
        I = this;
        var go = new GameObject("World (three.js space)");
        root = go.transform; root.localScale = new Vector3(1, 1, -1); Sc.Root = root;
        Tex.Build();
        Sky(); Ground(); Foliage(); Trees(); Rocks(); GrassAndPebbles(); Materials(); Herbs(); IsleScenery(); Digs(); Depots(); HerbDepot(); IsleDepot(); Portals(); Districts();
        weather = new Weather();
    }

    // ---------- sky and light
    void Sky()
    {
        skyMat = new Material(M.Sh("TT/Sky"));
        skyMat.SetVector("_S", sunDir);
        sky = Sc.Mesh(Geo.Sphere(300, 48, 24), skyMat, root, false);
        sky.GetComponent<MeshRenderer>().receiveShadows = false;

        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .015f;
        RenderSettings.fogColor = C(0xac9c88);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        Color skyC = C(0xaec4e8), grd = C(0x4a3a22);
        RenderSettings.ambientSkyColor = skyC; RenderSettings.ambientGroundColor = grd;
        RenderSettings.ambientEquatorColor = Lin((skyC.linear + grd.linear) * .5f);
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0;
        UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity = true;

        var l = new GameObject("Sun").AddComponent<Light>();
        l.type = LightType.Directional; l.color = C(0xffc98a); l.intensity = 3.4f;
        l.shadows = LightShadows.Soft; l.shadowBias = .02f; l.shadowNormalBias = .3f; l.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;
        sun = l;
        QualitySettings.shadowDistance = 60; QualitySettings.shadowCascades = 4; QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.antiAliasing = 4; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
    }

    void Ground()
    {
        floorMat = M.Std(map: Tex.ground, normal: Tex.groundN);
        floorMat.shader = M.Sh("TT/Ground"); floorMat.SetTexture("_Tex2", Tex.dirt); floorMat.SetTextureScale("_Tex2", new Vector2(18, 18)); // splat: dirt patches show through where the turbulence mask is high
        floor = Sc.Mesh(Geo.Plane(240, 240), floorMat, root, false); floor.Rot(-Mathf.PI / 2, 0, 0);
        // simple dirt paths from the middle to the portals and to the south gate
        foreach (var to in new[] { new Vector2(-17, -10), new Vector2(17, -10), new Vector2(0, 10), new Vector2(0, -27), HERB_GATE, ISLE_GATE, new Vector2(18.5f, 2), new Vector2(18.5f, 23.5f), new Vector2(Fish.LAKE.x - Fish.RAD - 1, Fish.LAKE.y) }) Path(new Vector2(0, -3), to, 2.2f);
    }

    // a narrow, slightly winding dirt track with ragged soft edges; the dirt keeps its real size along the whole length
    Material pathMat; int paths;
    public void Path(Vector2 a, Vector2 b, float width)
    {
        if (pathMat == null)
        {
            var p = new Painter(256, 256); p.Draw(Tex.dirtP, 0, 0, 256, 256);
            p.Speck(500, new[] { "#4a3826", "#a89270", "#6a5236" }, 4, 3); p.Mottle(new[] { 8, 32 }, .3f); // pebbles and worn spots
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                {
                    float wobble = .09f * Mathf.Sin(y / 256f * TAU * 2) + .05f * Mathf.Sin(y / 256f * TAU * 7 + x * .05f) + .07f * (Mathf.PerlinNoise(x * .11f, y * .11f) - .5f);
                    float edge = 1 - Mathf.Abs(x / 255f * 2 - 1) + wobble; var c = p.px[y * 256 + x]; c.a = Mathf.SmoothStep(0, 1, Mathf.Clamp01((edge - .08f) / .3f)); p.px[y * 256 + x] = c;
                }
            var t = p.ToTexture(true, true); t.wrapModeU = TextureWrapMode.Clamp;
            pathMat = M.Std(0xb4a894, t, Tex.dirtN, transparent: true, depthWrite: false, offset: -3);
            pathMat.SetTexture("_AlphaMap", Texture2D.whiteTexture); // the soft edge is in the colour map's own alpha
        }
        var d = b - a; float len = d.magnitude; var side = new Vector2(-d.y, d.x) / len; int n = Mathf.CeilToInt(len);
        var g = new Geo { idx = new List<int>() };
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n; var c = a + d * u + side * (Mathf.Sin(u * Mathf.PI * 3) * .35f * Mathf.Sin(u * Mathf.PI));
            foreach (var s in new[] { -1, 1 }) { var q = c + side * (s * width / 2); g.pos.Add(V(q.x, 0, q.y)); g.nrm.Add(Vector3.up); g.uv.Add(new Vector2((s + 1) / 2f, len * u / width)); }
            if (i < n) { int k = i * 2; g.idx.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); }
        }
        Sc.Mesh(g, pathMat, null, false).At(0, .018f + .0004f * (paths++ % 12), 0);
    }

    // ---------- foliage geometry
    static Geo Cards(List<(Vector3 c, Vector3 r, Vector3 u, Vector3 no, float shade)> list)
    {
        var g = new Geo { idx = new List<int>(), col = new List<Color>() };
        int i = 0;
        foreach (var q in list)
        {
            float warm = rnd(-.08f, .08f);
            foreach (var ab in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
            {
                g.pos.Add(q.c + q.r * ab.x + q.u * ab.y); g.nrm.Add(q.no); g.uv.Add(new Vector2((ab.x + 1) / 2, (ab.y + 1) / 2));
                g.col.Add(new Color(q.shade * (1 + warm), q.shade, q.shade * (1 - warm)));
            }
            int o = i * 4; g.idx.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); i++;
        }
        return g;
    }
    static Geo PineGeo(int tiers = 9, float y0 = 3.2f, float step = .6f, float len0 = 2.3f)
    {
        var l = new List<(Vector3, Vector3, Vector3, Vector3, float)>();
        for (int i = 0; i < tiers; i++)
        {
            float y = y0 + i * step, len = len0 * (1 - i / (tiers + 1.5f)); int num = i > tiers - 3 ? 5 : 7;
            for (int j = 0; j < num; j++)
            {
                float a = j / (float)num * TAU + i * .9f + rnd(-.2f, .2f);
                var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = V(-o.z, 0, o.x); var down = V(o.x, -.42f, o.z).normalized;
                var c = o * (len * .5f); c.y = y + rnd(-.15f, .15f);
                l.Add((c, side * (len * .48f), down * (-len * .62f), V(o.x * .6f, .8f, o.z * .6f).normalized, .6f + i * (.5f / tiers) + rnd(-.08f, .08f)));
            }
        }
        foreach (var a in new[] { 0f, Mathf.PI / 2 }) l.Add((V(0, y0 + tiers * step - .6f, 0), V(Mathf.Cos(a) * .6f, 0, Mathf.Sin(a) * .6f), V(0, -.9f, 0), V(0, 1, 0), 1f));
        return Cards(l);
    }
    static Vector3 RV() { return V(rnd(-1, 1), rnd(-1, 1), rnd(-1, 1)); }
    static Geo CrownGeo(int count, Vector3 mid, float rx, float ry, float size)
    {
        var l = new List<(Vector3, Vector3, Vector3, Vector3, float)>();
        for (int i = 0; i < count; i++)
        {
            var d = RV().normalized; var c = Vector3.Scale(d, V(rx, ry, rx)) * rnd(.35f, 1) + mid;
            var r = V(rnd(-1, 1), rnd(-.4f, .4f), rnd(-1, 1)).normalized; var u = Vector3.Cross(r, RV()).normalized; float q = rnd(size * .8f, size * 1.15f);
            float sh = .45f + .65f * Mathf.Min(1, Vector3.Distance(c, mid) / rx) + d.y * .15f;
            var dn = d; dn.y += .45f;
            l.Add((c, r * q, u * q, dn.normalized, sh));
        }
        return Cards(l);
    }
    public static Geo Limb(Vector3 from, Vector3 to, float r1, float r2)
    {
        var d = to - from; float len = d.magnitude;
        var g = Geo.Cylinder(r2, r1, len, 14, 1).Translate(0, len / 2, 0);
        g.Apply(Matrix4x4.Rotate(Quaternion.FromToRotation(Vector3.up, d.normalized)));
        return g.Translate(from.x, from.y, from.z);
    }
    // fractal branching: every limb splits into 2-3 shorter, thinner ones; twig tips get the leaf clusters
    static void Branch(List<Geo> limbs, List<Vector3> tips, Vector3 from, Vector3 dir, float len, float r, int depth, int fan, float ang, float lift)
    {
        var to = from + dir * len; limbs.Add(Limb(from, to, r, r * .62f));
        if (depth == 0) { tips.Add(to); return; }
        int n = fan + (UnityEngine.Random.value < .4f ? 1 : 0);
        for (int i = 0; i < n; i++)
        {
            var perp = Vector3.Cross(dir, Mathf.Abs(dir.y) > .95f ? Vector3.right : Vector3.up).normalized;
            perp = Quaternion.AngleAxis(i * 360f / n + rnd(-35, 35), dir) * perp;
            var nd = Quaternion.AngleAxis(ang + rnd(-8, 8), perp) * dir; nd.y += lift; nd.Normalize();
            Branch(limbs, tips, to, nd, len * rnd(.66f, .8f), r * .6f, depth - 1, fan, ang, lift);
        }
    }
    // kind 1 = oak (wide, spreading), 2 = birch (tall, slim); h scales the height
    static (Geo trunk, Geo crown) FractalTree(int kind, float h)
    {
        var limbs = Roots(kind == 1 ? .55f : .2f, kind == 1 ? .55f : .25f); var tips = new List<Vector3>();
        float bole = (kind == 1 ? 3f : 4.4f) * h, r0 = kind == 1 ? .55f : .2f;
        var lean = V(rnd(-.1f, .1f), 1, rnd(-.1f, .1f)).normalized;
        Branch(limbs, tips, V(0, 0, 0), lean, bole, r0, kind == 1 ? 3 : 2, 2, kind == 1 ? 42 : 24, kind == 1 ? .12f : .35f);
        var crowns = new List<Geo>(); float rho = kind == 1 ? 1.5f : .95f;
        foreach (var t in tips) crowns.Add(CrownGeo(kind == 1 ? 11 : 10, t, rho, rho * .8f, kind == 1 ? .72f : .5f));
        return (Geo.Merge(limbs), Geo.Merge(crowns));
    }
    static List<Geo> Roots(float r, float len)
    {
        var l = new List<Geo>();
        for (int i = 0; i < 6; i++) { float a = i / 6f * TAU + rnd(-.3f, .3f); l.Add(Limb(V(Mathf.Cos(a) * r * .55f, .55f, Mathf.Sin(a) * r * .55f), V(Mathf.Cos(a) * (r + len), -.04f, Mathf.Sin(a) * (r + len)), r * .42f, .03f)); }
        return l;
    }

    void Foliage()
    {
        foliageGeo = new[] {
            new[]{PineGeo(),PineGeo()},
            new[]{CrownGeo(190,V(0,5.3f,0),3.4f,1.9f,.72f),CrownGeo(190,V(0,5.2f,0),3.2f,2.1f,.72f)},
            new[]{CrownGeo(90,V(0,6,0),1.4f,2.4f,.5f),CrownGeo(90,V(0,5.8f,0),1.55f,2.2f,.5f)}};
        var snags = new List<Geo>();
        for (int i = 0; i < 7; i++) { float a = i * 2.4f, y = 1.9f + i * .33f; snags.Add(Limb(V(0, y, 0), V(Mathf.Cos(a) * rnd(.5f, .9f), y + rnd(-.1f, .25f), Mathf.Sin(a) * rnd(.5f, .9f)), .045f, .008f)); }
        var t0 = new List<Geo> { Geo.Cylinder(.14f, .32f, 6.4f, 24, 6).Translate(0, 3.2f, 0) }; t0.AddRange(Roots(.3f, .35f)); t0.AddRange(snags);
        var t1 = Roots(.55f, .55f); t1.AddRange(new[] { Limb(V(0, 0, 0), V(0, 3.2f, 0), .6f, .42f), Limb(V(0, 2.8f, 0), V(1.8f, 4.8f, .4f), .3f, .1f), Limb(V(0, 2.9f, 0), V(-1.7f, 5, -.3f), .3f, .1f), Limb(V(0, 3, 0), V(.2f, 5.8f, -.8f), .34f, .1f), Limb(V(0, 2.6f, 0), V(-.4f, 4.4f, 1.7f), .24f, .08f) });
        var t2 = Roots(.2f, .25f); t2.AddRange(new[] { Limb(V(0, 0, 0), V(.12f, 4, 0), .21f, .15f), Limb(V(.12f, 4, 0), V(-.05f, 7.4f, 0), .15f, .04f), Limb(V(.1f, 3.8f, 0), V(.9f, 5.6f, .2f), .07f, .02f), Limb(V(.08f, 4.4f, 0), V(-.8f, 6, -.2f), .07f, .02f) });
        trunkGeo = new[] { Geo.Merge(t0), Geo.Merge(t1), Geo.Merge(t2) };
        // NV shape variants per species: different heights, spreads and branch layouts
        trunkVar = new Geo[3][]; crownVar = new Geo[3][];
        for (int k = 0; k < 3; k++) { trunkVar[k] = new Geo[NV]; crownVar[k] = new Geo[NV]; }
        for (int v = 0; v < NV; v++)
        {
            int tiers = 6 + v % 5; float y0 = rnd(2.2f, 3.4f), st = rnd(.46f, .66f), top = y0 + tiers * st;
            var pt = new List<Geo> { Geo.Cylinder(.04f, .3f, top, 24, 6).Translate(0, top / 2, 0) }; pt.AddRange(Roots(.3f, .35f));
            trunkVar[0][v] = Geo.Merge(pt); crownVar[0][v] = PineGeo(tiers, y0, st, rnd(1.8f, 2.7f));
            for (int k = 1; k < 3; k++) { var ft = FractalTree(k, rnd(.75f, 1.35f)); trunkVar[k][v] = ft.trunk; crownVar[k][v] = ft.crown; }
        }

        var leafTex = new[] { Tex.needle, Tex.oakLeaf, Tex.birchLeaf };
        leafMats = new Material[3];
        for (int i = 0; i < 3; i++) leafMats[i] = SeaLeaf(LeafMat(leafTex[i], 0xffffff), i);
        barkMats = new Material[3];
        for (int i = 0; i < 3; i++) barkMats[i] = M.Std(KINDS[i].bark, i == 2 ? Tex.birch : Tex.bark, i == 2 ? Tex.birchN : Tex.barkN);
        stumpGeo = Geo.Cylinder(.34f, .44f, .55f, 12).Translate(0, .27f, 0);
        stumpTop = M.Std(map: Tex.ring);
    }
    Material LeafMat(Texture map, int color) { var m = M.Std(color, map, rough: .75f, alphaTest: .25f, doubleSide: true, vcol: true, emissive: 0x1a2208, emissiveMap: map, wind: true); m.SetFloat("_SSS", .55f); return m; }
    // season tint: base colour times the kind's factor, done in linear space like three
    readonly Dictionary<Material, (int k, Color b)> seaLeaf = new Dictionary<Material, (int, Color)>();
    Material SeaLeaf(Material m, int k) { seaLeaf[m] = (k, m.GetColor("_Color").linear); return m; }
    public void SeasonColor(Material m)
    {
        var e = seaLeaf[m]; var c = LEAFK[e.k][seaIdx];
        m.SetColor("_Color", new Color(e.b.r * c.x, e.b.g * c.y, e.b.b * c.z).gamma);
    }
    public Material LeafFor(District D)
    {
        var L = Rules.LookOf(D.rl); if (D.tint < 0 && L == null) return leafMats[D.k];
        string key = D.bn + (L == null ? "" : "|" + L.n); Material m; if (tinted.TryGetValue(key, out m)) return m;
        int tint = D.tint < 0 ? 0xffffff : D.tint; if (L != null) { Color32 c = Color.Lerp(Painter.Hex(tint), Painter.Hex(L.leaf), .75f); tint = c.r << 16 | c.g << 8 | c.b; }
        var leafTex = new[] { Tex.needle, Tex.oakLeaf, Tex.birchLeaf };
        m = SeaLeaf(LeafMat(leafTex[D.k], tint), D.k); SeasonColor(m); tinted[key] = m; return m;
    }
    public float hs() { return 1 + .35f * Game.S.rebirths; }

    // ---------- trees
    // Poisson-disk style sampling (best candidate): each new point is the one farthest from the others, never closer than 3.3
    public static Vector2[] Spots(District D, int n)
    {
        var o = new List<Vector2>();
        for (int tries = 0; o.Count < n && tries < 400; tries++)
        {
            Vector2 best = default; float bd = -1;
            for (int c = 0; c < 14; c++)
            {
                float SEC = Data.Sec(D.rl), a = (180 + SEC * D.ri + rnd(-(SEC / 2 - 2.5f), SEC / 2 - 2.5f)) * Mathf.PI / 180, r = Mathf.Sqrt(rnd(31 * 31, (ROUT - 3) * (ROUT - 3)));
                var p = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); float d = float.MaxValue;
                foreach (var q in o) d = Mathf.Min(d, (q - p).magnitude);
                if (d > bd) { bd = d; best = p; }
            }
            if (bd > 3.3f) o.Add(best);
        }
        return o.ToArray();
    }
    // soft dark blob on the ground under trees and rocks: cheap ambient occlusion where they touch the floor
    Material contactMat; static Geo contactGeo;
    void Contact(Transform g, float size)
    {
        if (contactMat == null) { contactMat = M.Std(0x000000, alphaMap: Tex.soft, transparent: true, depthWrite: false, offset: -3, opacity: .55f); contactGeo = Geo.Plane(1, 1); }
        var m = Sc.Mesh(contactGeo, contactMat, g, false); m.Rot(-Mathf.PI / 2, 0, 0); m.At(0, .02f, 0); m.Sc3(size, size, 1);
    }
    Node MakeTree(float px, float pz, bool live, int d = 0)
    {
        var t = new Node { x = px, z = pz, d = d, live = live };
        t.g = Sc.Group(); t.top = Sc.Group(0, 0, 0, t.g); Contact(t.g, live ? 5.2f : 4.2f);
        t.trunk = Sc.Mesh(trunkGeo[0], barkMats[0], t.top); t.leaves = Sc.Mesh(foliageGeo[0][0], leafMats[0], t.top, live);
        t.stump = Sc.Mesh(stumpGeo, new[] { barkMats[0], stumpTop, stumpTop }, t.g); t.stump.Vis(false);
        t.trunkF = t.trunk.GetComponent<MeshFilter>(); t.trunkR = t.trunk.GetComponent<MeshRenderer>();
        t.leavesF = t.leaves.GetComponent<MeshFilter>(); t.leavesR = t.leaves.GetComponent<MeshRenderer>(); t.stumpR = t.stump.GetComponent<MeshRenderer>();
        t.g.At(px, 0, pz); t.rotY = rnd(0, TAU); t.g.RotY(t.rotY);
        t.s = rnd(.8f, 1.15f) * (d < DIST.Length ? DIST[d].size : 1);
        if (live) Grow(t);
        else
        {
            int k = UnityEngine.Random.value < .7f ? 0 : 1;
            int v = UnityEngine.Random.Range(0, NV); t.trunkF.sharedMesh = trunkVar[k][v].Mesh(); t.trunkR.sharedMaterial = barkMats[k];
            t.leavesF.sharedMesh = crownVar[k][v].Mesh(); t.leavesR.sharedMaterial = leafMats[k]; t.k = k;
            t.top.Sc1(t.s);
        }
        return t;
    }
    public void Grow(Node t)
    {
        var D = DIST[t.d]; int k = D.k; t.k = k;
        t.max = t.hp = Mathf.Round(KINDS[k].hp * D.hp * hs() * 1.5f); t.state = "up"; t.age = 0;
        int v = UnityEngine.Random.Range(0, NV); t.trunkF.sharedMesh = trunkVar[k][v].Mesh(); t.trunkR.sharedMaterial = barkMats[k];
        t.leavesR.sharedMaterial = LeafFor(D); t.leavesF.sharedMesh = crownVar[k][v].Mesh();
        t.stumpR.sharedMaterials = new[] { barkMats[k], stumpTop, stumpTop }; t.stump.Sc1(new[] { 1f, 1.6f, .65f }[k]); t.stump.Vis(false);
        t.top.Vis(true); t.top.localRotation = Quaternion.identity; t.top.Sc1(t.s); t.leaves.Sc1(1); t.trunk.Sc1(1);
        if (t.notch) t.notch.Vis(false);
        t.bend = t.bendV = 0; t.barT = 0; t.ghost = 1;
        t.leaves.Vis(!(seaIdx == 3 && t.k != 0));
    }
    void Trees()
    {
        for (int i = 0; i < DIST.Length; i++) { var D = DIST[i]; if (!D.rock && !D.herb && !D.dig) foreach (var p in Spots(D, 14)) trees.Add(MakeTree(p.x, p.y, true, i)); }
    }

    // ---------- rocks
    static Geo Lumpy(float r, float s = 0)
    {
        var g = Geo.Sphere(r, 56, 40);
        var planes = new[] { V(.8f, .5f, .3f), V(-.6f, .3f, .74f), V(.1f, .9f, -.4f), V(-.5f, .4f, -.76f) };
        g.col = new List<Color>(g.pos.Count);
        for (int i = 0; i < g.pos.Count; i++)
        {
            var p = g.pos[i]; float x = p.x, y = p.y, z = p.z, u = x + s, w = z - s * 1.7f; // s shifts the noise so each variant is a different rock
            float q = 1 + .2f * Mathf.Sin(u * 4.1f + y * 2.3f) * Mathf.Cos(w * 3.7f + u * 1.9f) + .1f * Mathf.Sin(y * 7 + w * 5 + u * 3) + .05f * Mathf.Sin(x * 15 + z * 11) * Mathf.Sin(y * 13) + .02f * Mathf.Sin(x * 37 + y * 29) * Mathf.Sin(z * 31);
            float wear = 0; foreach (var pl in planes) { float d = (x * pl.x + y * pl.y + z * pl.z) / r * q; if (d > .82f) { q *= .82f / d; wear = Mathf.Max(wear, Mathf.Clamp01((d - .82f) * 5)); } }
            g.pos[i] = new Vector3(x * q, y * q, z * q);
            float ao = Mathf.Lerp(.5f, 1, Mathf.Clamp01((y / r + .85f) / 1.1f)) * (.78f + .45f * Mathf.Clamp01(q - .75f)) + .16f * wear; // dark at the base and in dips, lighter on worn edges
            g.col.Add(new Color(ao, ao, ao));
        }
        return g.ComputeNormals();
    }
    void Rocks()
    {
        boulder = Lumpy(.8f); for (int i = 0; i < rockVar.Length; i++) rockVar[i] = ScannedRock(i) ?? Lumpy(.8f, 1.3f + i * 2.1f); shardGeo = Lumpy(1);
        var nugget = Geo.Icosahedron(.19f);
        rockMats = new Material[4];
        for (int i = 0; i < 4; i++) rockMats[i] = M.Std(ROCKS[i].col, Tex.stone, Tex.stoneN, rough: .85f, vcol: true);
        distRock = new Material[DIST.Length];
        for (int i = 0; i < DIST.Length; i++) distRock[i] = DIST[i].herb || DIST[i].dig ? rockMats[0] : DIST[i].col >= 0 ? M.Std(DIST[i].col, Tex.stone, Tex.stoneN, rough: .8f, vcol: true) : rockMats[DIST[i].k];
        gemMat = M.Std(0x4fe0ff, emissive: 0x1a8fc0, rough: .1f, metal: .3f);
        veinMats = new[] { null, M.Std(0x15151a, rough: .18f, metal: .6f), M.Std(0xc8793c, rough: .3f, metal: .85f), gemMat };
        var parts = new List<Geo>();
        for (int i = 0; i < 11; i++)
        {
            float a = i * 2.4f, h = .15f + (i % 4) * .22f, q = Mathf.Sqrt(Mathf.Max(.1f, 1 - Mathf.Pow((h - .1f) / .8f, 2))), k = rnd(.7f, 1.25f);
            parts.Add(nugget.Clone().Scale(k, k * (i % 2 == 1 ? 1.7f : 1), k).RotateZ(a * .7f).RotateY(i).Translate(Mathf.Cos(a) * .74f * q, .3f + h, Mathf.Sin(a) * .67f * q));
        }
        veinGeo = Geo.Merge(parts);
        for (int v = 0; v < rockVar.Length; v++) veinVar[v] = VeinsOn(rockVar[v], nugget);
        hotVein = M.Std(0xff3a28, emissive: 0x801000, rough: .2f, metal: .6f);
        for (int i = 0; i < DIST.Length; i++) { var D = DIST[i]; if (D.rock) { LoopRock(i); foreach (var p in Spots(D, 14)) MakeRock(p.x, p.y, i); } }
        chunk = Geo.Dodecahedron(.2f);
        logGeo = Geo.Cylinder(.17f, .19f, 1.1f, 14).RotateZ(Mathf.PI / 2);
    }
    readonly Geo[] rockVar = new Geo[5], veinVar = new Geo[5];
    bool scannedRocks;
    // a scanned rock stretched to the size of the built-in one, darker towards the ground
    Geo ScannedRock(int i)
    {
        var g = Models.Load("rock" + i); if (g == null) return null;
        var b = new Bounds(g.pos[0], Vector3.zero); foreach (var p in g.pos) b.Encapsulate(p);
        g.Translate(-b.center.x, -b.center.y, -b.center.z).Scale(1.64f / b.size.x, 1.6f / b.size.y, 1.6f / b.size.z);
        g.col = new List<Color>(g.pos.Count);
        foreach (var p in g.pos) { float ao = Mathf.Lerp(.55f, 1.05f, Mathf.Clamp01((p.y / .8f + .85f) / 1.3f)); g.col.Add(new Color(ao, ao, ao)); }
        scannedRocks = true; return g;
    }
    // the district's rock colour over the scan's own grey surface detail
    readonly Dictionary<(Material, int), Material> rockSkins = new Dictionary<(Material, int), Material>(); Texture2D[] rockPhoto;
    Material RockSkin(int d, int v)
    {
        if (!scannedRocks) return distRock[d];
        if (rockPhoto == null) rockPhoto = new[] { Models.Matched("rock0_tex", Tex.stoneP), Models.Matched("rock1_tex", Tex.stoneP) };
        var photo = rockPhoto[v == 0 ? 0 : 1]; if (photo == null) return distRock[d];
        var key = (distRock[d], v == 0 ? 0 : 1); Material m;
        if (!rockSkins.TryGetValue(key, out m)) { m = new Material(distRock[d]); m.SetTexture("_MainTex", photo); m.SetTextureScale("_MainTex", Vector2.one); m.SetTexture("_BumpMap", null); rockSkins[key] = m; }
        return m;
    }
    // ore nuggets sitting on the surface of this shape: cast from the middle outwards and keep the farthest hit
    Geo VeinsOn(Geo rock, Geo nugget)
    {
        var parts = new List<Geo>(); Vector3 c = V(0, .5f, 0), scale = V(1.1f, .85f, 1);
        var tri = rock.idx; int n = tri != null ? tri.Count : rock.pos.Count;
        for (int i = 0; i < 11; i++)
        {
            float a = i * 2.4f, h = .15f + (i % 4) * .22f, q = Mathf.Sqrt(Mathf.Max(.1f, 1 - Mathf.Pow((h - .1f) / .8f, 2))), k = rnd(.7f, 1.25f);
            var want = V(Mathf.Cos(a) * .74f * q, .3f + h, Mathf.Sin(a) * .67f * q) - c;
            var dir = V(want.x / scale.x, want.y / scale.y, want.z / scale.z).normalized; float far = 0;
            for (int t = 0; t + 2 < n; t += 3)
            {   // ray from the origin against one triangle (Moller-Trumbore)
                Vector3 p0 = rock.pos[tri != null ? tri[t] : t], e1 = rock.pos[tri != null ? tri[t + 1] : t + 1] - p0, e2 = rock.pos[tri != null ? tri[t + 2] : t + 2] - p0;
                var pv = Vector3.Cross(dir, e2); float det = Vector3.Dot(e1, pv); if (Mathf.Abs(det) < 1e-9f) continue;
                float u = Vector3.Dot(-p0, pv) / det; if (u < 0 || u > 1) continue;
                var qv = Vector3.Cross(-p0, e1); float w = Vector3.Dot(dir, qv) / det; if (w < 0 || u + w > 1) continue;
                far = Mathf.Max(far, Vector3.Dot(e2, qv) / det);
            }
            var at = far > 0 ? c + Vector3.Scale(dir * far * .97f, scale) : c + want;
            parts.Add(nugget.Clone().Scale(k, k * (i % 2 == 1 ? 1.7f : 1), k).RotateZ(a * .7f).RotateY(i).Translate(at.x, at.y, at.z));
        }
        return Geo.Merge(parts);
    }
    Node MakeRock(float px, float pz, int d)
    {
        var D = DIST[d]; int k = D.k;
        var t = new Node { x = px, z = pz, d = d, k = k, rock = true, mat = distRock[d] };
        t.g = Sc.Group(); t.body = Sc.Group(0, 0, 0, t.g);
        // random shape and size per rock: scale the shape group so the veins follow
        float sz = rnd(.7f, 1.5f), sy = sz * rnd(.65f, 1.3f);
        var sh = Sc.Group(0, 0, 0, t.body); sh.Sc3(sz * rnd(.85f, 1.2f), sy, sz * rnd(.85f, 1.2f));
        int rv = UnityEngine.Random.Range(0, rockVar.Length); var b = Sc.Mesh(rockVar[rv], RockSkin(d, rv), sh); t.variant = rv; t.skin = b.GetComponent<MeshRenderer>(); b.At(0, .5f, 0).Sc3(1.1f, .85f, 1);
        if (k > 0) Sc.Mesh(veinVar[rv], D.vein >= 0 ? HotVein(D.vein) : veinMats[k], sh);
        Contact(t.g, 3.4f * sz);
        t.rubble = Sc.Group(0, 0, 0, t.g);
        for (int i = 0; i < 4; i++) { var m = Sc.Mesh(boulder, distRock[d], t.rubble, false); m.Sc1(rnd(.1f, .2f)); m.At(rnd(-.6f, .6f), .08f, rnd(-.6f, .6f)); }
        t.rubble.Vis(false);
        t.g.At(px, 0, pz); t.rotY = rnd(0, TAU); t.g.RotY(t.rotY);
        t.max = t.hp = Mathf.Round(ROCKS[k].hp * D.hp * hs() * 1.5f);
        rocks.Add(t); return t;
    }
    // the web game uses one hot vein material for every glowing district
    Material HotVein(int c) { return hotVein; }

    // ---------- grass and pebbles
    void GrassAndPebbles()
    {
        grass = new Grass();
        var pebbleMat = M.Std(0x77736a, rough: .9f); var pebbleGeo = Geo.Dodecahedron(.16f);
        for (int i = 0; i < 120; i++)
        {
            var m = Sc.Mesh(pebbleGeo, pebbleMat, root); var p = V(rnd(-64, 64), .08f, rnd(-64, 64));
            if (hypot(p.x, p.z) < 24) p.x += 44;
            m.localPosition = p; m.Sc3(rnd(.4f, 1.4f), rnd(.3f, .8f), rnd(.4f, 1.4f)); m.RotY(rnd(0, TAU));
        }
    }

    // ---------- shared village materials
    void Materials()
    {
        plank = M.Std(map: Tex.plank, normal: Tex.plankN); beam = M.Std(map: Tex.beam, normal: Tex.beamN);
        plaster = M.Std(0xa8977a, Tex.Cloth("#e8e0d0"));
        stoneWall = M.Std(0x8d877c, Tex.stone, Tex.stoneN);
        glow = M.Std(0xc89050, emissive: 0xff9a2a, emissiveIntensity: .65f); iron = M.Std(0x8c9297, metal: .85f, rough: .35f);
        gold = M.Std(0xf0c14b, metal: .95f, rough: .22f, emissive: 0x3a2600); black = M.Std(0x17120e);
        skin = M.Std(0xbd8462, rough: .65f); denim = M.Std(map: Tex.Cloth("#3c4a63")); leather = M.Std(map: Tex.Cloth("#6b4526"), rough: .6f); hair = M.Std(map: Tex.Cloth("#4a2e1a"));
        plaidRed = M.Std(map: Tex.Weave("#8a2b22", "#1a0c0a77")); plaidGreen = M.Std(map: Tex.Weave("#3f5a38", "#0f170c77")); apron = M.Std(map: Tex.Cloth("#8a6a44")); linen = M.Std(map: Tex.Cloth("#c9bfa8"));
        logMat = new[] { M.Std(0x8a6a52, Tex.bark), stumpTop, stumpTop };
        thatch = M.Std(map: Tex.Make(Tex.Grain("#8a4a30", "#3c1a1299", "#b8704e99")));
    }

    // ---------- people (static for now: the village batch animates them)
    public Transform Person(Material shirtM, string hat)
    {
        var g = Sc.Group();
        foreach (var s in new[] { -1, 1 }) { var leg = Sc.Group(s * .12f, .92f, 0, g); Sc.Cyl(.1f, .07f, .8f, denim, 0, -.4f, 0, leg); Sc.Box(.16f, .13f, .27f, leather, 0, -.85f, .05f, leg); }
        var prof = new[] { new Vector2(.001f, 0), new Vector2(.19f, .01f), new Vector2(.18f, .16f), new Vector2(.23f, .42f), new Vector2(.25f, .54f), new Vector2(.17f, .63f), new Vector2(.07f, .67f) };
        var torso = Sc.Mesh(Geo.Lathe(prof, 20), shirtM, g); torso.At(0, .89f, 0); torso.Sc3(1, 1, .68f);
        Sc.Cyl(.195f, .195f, .07f, leather, 0, .93f, 0, g, 20).Sc3(1, 1, .7f);
        foreach (var s in new[] { -1, 1 })
        {
            var arm = Sc.Group(s * .28f, 1.43f, 0, g); Sc.Ball(.095f, shirtM, 0, 0, 0, arm); Sc.Cyl(.085f, .065f, .34f, shirtM, 0, -.17f, 0, arm); Sc.Cyl(.058f, .045f, .3f, skin, 0, -.47f, 0, arm); Sc.Ball(.062f, leather, 0, -.66f, 0, arm, .9f, 1.15f, .8f);
            arm.Rot(0, 0, s * .08f);
        }
        Sc.Cyl(.065f, .075f, .1f, skin, 0, 1.58f, 0, g);
        var head = Sc.Group(0, 1.73f, 0, g);
        Sc.Ball(.13f, skin, 0, 0, 0, head, .95f, 1.08f, 1); Sc.Ball(.135f, hair, 0, .02f, -.025f, head, 1, 1, .95f); Sc.Ball(.085f, hair, 0, -.075f, .06f, head, 1.1f, .85f, .8f); Sc.Ball(.028f, skin, 0, -.01f, .128f, head);
        foreach (var s in new[] { -1, 1 }) { Sc.Ball(.016f, black, s * .045f, .025f, .119f, head); Sc.Ball(.03f, skin, s * .128f, 0, 0, head, .5f, 1, .8f); }
        if (hat == "helmet")
        {
            var h = M.Std(0xd99a1c, rough: .4f); Sc.Mesh(Geo.Sphere(.155f, 20, 10, 0, TAU, 0, Mathf.PI / 2), h, head).At(0, .045f, 0);
            Sc.Cyl(.17f, .17f, .02f, h, 0, .05f, 0, head, 20); Sc.Ball(.035f, glow, 0, .1f, .145f, head);
        }
        else if (hat == "cap") { Sc.Mesh(Geo.Sphere(.145f, 20, 10, 0, TAU, 0, Mathf.PI / 2), apron, head).At(0, .05f, 0); Sc.Box(.16f, .02f, .1f, apron, 0, .06f, .15f, head); }
        else if (hat != "none") { Sc.Mesh(Geo.Sphere(.148f, 20, 10, 0, TAU, 0, Mathf.PI / 2), M.Std(map: Tex.Cloth("#a8521f")), head).At(0, .04f, 0); Sc.Cyl(.15f, .15f, .045f, leather, 0, .05f, 0, head, 20); }
        return g;
    }

    // ---------- signs: painted board plus text
    public Painter SignBack(int w = 512, int h = 160)
    {
        var p = new Painter(w, h); p.Draw(Tex.wallP, 0, 0, w, h); p.FillRect(8, 8, w - 16, h - 16, Painter.Hex("#000a")); return p;
    }
    public static TextMesh Text(Transform parent, string s, float x, float y, float z, float em, Color c, bool bold = true)
    {
        var go = new GameObject("text"); go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, z);
        // flip on z: readable from three's +z side once the world mirror is applied
        float k = em / .64f; go.transform.localScale = new Vector3(k, k, -k);
        var t = go.AddComponent<TextMesh>(); t.text = s; t.fontSize = 64; t.characterSize = .1f; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
        t.font = Font(); t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; t.color = c;
        go.GetComponent<MeshRenderer>().sharedMaterial = SignText(t.font);
        return t;
    }
    static Material signText;
    static Material SignText(Font f)
    {
        if (signText == null)
        {
            signText = new Material(M.Sh("TT/Text")) { mainTexture = f.material.mainTexture };
            UnityEngine.Font.textureRebuilt += r => { if (r == f) signText.mainTexture = f.material.mainTexture; }; // the font atlas is replaced as it grows
        }
        return signText;
    }
    static Font font;
    public static Font Font() { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; }

    public (Transform board, TextMesh title, TextMesh sub) Sign(string title, float px, float py, float pz, bool posts = true)
    {
        var face = M.Std(map: Tex.Make(SignBack()), emissive: 0x443322); face.SetTexture("_EmissionMap", face.GetTexture("_MainTex"));
        var o = Sc.Box(2.6f, .82f, .08f, new[] { beam, beam, beam, beam, face, beam }, px, py, pz);
        if (posts) foreach (var s in new[] { -1, 1 }) Sc.Cyl(.05f, .06f, py - .4f, beam, px + s * 1.15f, (py - .4f) / 2, pz - .02f);
        // canvas 512x160 over a 2.6 x .82 face: title at y=72px, sub at y=128px
        float k = .82f / 160;
        var a = Text(o, title, 0, (80 - 72 + 20) * k, .041f, 58 * k, Painter.Hex("#ffe9bd"));
        var b = Text(o, "", 0, (80 - 128 + 14) * k, .041f, 38 * k, Painter.Hex("#ffd23f"));
        return (o, a, b);
    }
    // ---------- depots in the Forest and the Mine (the sellers themselves are made and animated by Village)
    void Depots()
    {
        Slice(dWood, () =>
        {
            var g = Sc.Group(0, 0, -3.8f); var roof = Kit.Shingle("#2f7f80");
            // a timber lodge: heavy posts and braces, plank back wall and a stepped teal roof
            for (float z = -1.5f; z <= 1f; z += .29f) Kit.Box(g, 5f, .08f, .27f, plank, 0, .04f, z);
            foreach (var sx in new[] { -1, 1 })
            {
                foreach (var z in new[] { -1.4f, .9f }) { Kit.Box(g, .3f, 2.7f, .3f, beam, sx * 2.2f, 1.35f, z); Kit.Box(g, .42f, .24f, .42f, stoneWall, sx * 2.2f, .14f, z); }
                Kit.Box(g, .14f, 1f, .14f, beam, sx * 1.82f, 2.3f, .9f).Rot(0, 0, sx * .8f);
                Kit.Box(g, .22f, .22f, 2.6f, beam, sx * 2.2f, 2.72f, -.25f);
            }
            for (float x = -1.9f; x <= 1.95f; x += .42f) Kit.Box(g, .38f, 1.9f, .09f, plank, x, 1f + rnd(-.05f, .05f), -1.45f);
            Kit.Gable(g, 0, 2.8f, -.25f, 2.9f, 4.8f, 1.15f, roof, 0x8a6238, true);
            Kit.Box(g, 3.6f, .14f, .9f, plank, 0, .9f, .5f); foreach (var sx in new[] { -1, 1 }) Kit.Box(g, .2f, .85f, .7f, beam, sx * 1.6f, .43f, .5f);
            Kit.LogPile(g, -3.6f, -1.8f, 4, 2.4f); Kit.Planks(g, 3.4f, 0, -1.4f, 9); Kit.Stump(g, 2.9f, 1.3f);
            foreach (var k in new[] { -1, 1 }) Kit.Box(g, .09f, .9f, .09f, beam, -3.2f, .4f, 1f + k * .15f).Rot(k * .5f, 0, 0);
            Kit.Box(g, 1.3f, .3f, .025f, iron, -3.2f, 1f, 1f).Rot(0, 0, .12f);
            CampProps();
            var s = Kit.Board(g, "LUMBER CAMP", 0, 2.3f, 1.65f); s.text = "Sell your logs here";
            Kit.Emblem(g, "saw", 0, 3.45f, 1.55f);
        });
        Slice(dMine, () =>
        {
            var g = Sc.Group(0, 0, -3.8f); var yellow = Kit.Shingle("#c9952a");
            // a compact mine shed: a rock face with a tunnel mouth at the back, a short roof over the counter, a cart
            var ra = Kit.Flat(0x8b8881, .98f); var rb = Kit.Flat(0x74716c, .98f); var rc = Kit.Flat(0x9d998f, .98f);
            float[] rx = { -2.4f, -1.4f, -.4f, .6f, 1.6f, 2.5f }, rr = { .8f, .95f, 1.0f, .9f, .95f, .75f };
            for (int i = 0; i < 6; i++) { var m = Sc.Mesh(Geo.Dodecahedron(rr[i]), i % 3 == 0 ? rb : i % 3 == 1 ? rc : ra, g); m.At(rx[i], rr[i] * .7f, -2.2f - (i % 2) * .2f); m.Rot(i, i * 2, 0); m.Sc3(1, 1f, .9f); }
            for (int i = 0; i < 4; i++) { var m = Sc.Mesh(Geo.Dodecahedron(.6f), i % 2 == 0 ? rc : rb, g); m.At(-1.9f + i * 1.25f, 1.3f, -2.3f); m.Rot(i, 0, i); }
            Kit.Box(g, 1.4f, 1.5f, .1f, black, -.9f, .75f, -1.55f);
            foreach (var sx in new[] { -1, 1 }) Kit.Box(g, .2f, 1.6f, .2f, beam, -.9f + sx * .78f, .8f, -1.5f); Kit.Box(g, 1.95f, .22f, .24f, beam, -.9f, 1.65f, -1.5f);
            foreach (var sx in new[] { -1, 1 }) { Kit.Box(g, .2f, 2.4f, .2f, beam, sx * 2.1f, 1.2f, .9f); Kit.Box(g, .2f, 2.4f, .2f, beam, sx * 2.1f, 1.2f, -.9f); Kit.Box(g, .2f, .2f, 1.9f, beam, sx * 2.1f, 2.4f, 0); }
            Kit.Box(g, 4.9f, .12f, 2.3f, yellow, 0, 2.55f, 0).Rot(.14f, 0, 0);
            Kit.Box(g, 3.6f, .9f, .9f, stoneWall, 0, .45f, .5f); Kit.Box(g, 3.8f, .1f, 1f, plank, 0, .95f, .5f);
            var cart = Sc.Group(-4f, 0, -.2f, g); Sc.Box(1.5f, .6f, .95f, iron, 0, .6f, 0, cart);
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Sc.Cyl(.2f, .2f, .12f, black, sx * .55f, .2f, sz * .5f, cart, 14).Rot(Mathf.PI / 2, 0, 0);
            for (int i = 0; i < 6; i++) { var c = Sc.Mesh(chunk, rockMats[i % 3], cart); c.At(rnd(-.5f, .5f), .98f, rnd(-.25f, .25f)); c.Sc1(rnd(1, 1.4f)); }
            for (int i = 0; i < 5; i++) { float sc = rnd(1.4f, 2.2f); var c = Sc.Mesh(chunk, rockMats[i % 2], root); c.At(3.4f + rnd(-.3f, .5f) + i * .15f, .2f * sc * .8f, -3.0f + rnd(-.4f, .4f)); c.Sc1(sc); }
            CampProps();
            var s = Kit.Board(g, "ORE DEPOT", 0, 2.1f, 1.35f); s.text = "Sell your ore here";
            Kit.Emblem(g, "kiln", 1.6f, 3.0f, .7f);
        });
    }

    // barrels by the shed and a lantern on the counter
    void CampProps()
    {
        Models.Place("barrel", -2.75f, 0, -3.2f, 1.15f, rnd(0, TAU)); Models.Place("barrel", -2.95f, 0, -4.2f, 1.15f, rnd(0, TAU));
        Models.Place("lantern", 1.45f, .99f, -3.25f, 1, rnd(-.5f, .5f));
    }

    // ---------- portals
    Portal MakePortal(float x, float z, string col, string label, string to)
    {
        var g = Sc.Group(x, 0, z); g.RotY(Mathf.Atan2(-x, -z));
        foreach (var s in new[] { -1, 1 }) { Sc.Box(.6f, 3.7f, .6f, stoneWall, s * 1.75f, 1.85f, 0, g); Sc.Box(.8f, .3f, .8f, stoneWall, s * 1.75f, .15f, 0, g); Sc.Box(.8f, .3f, .8f, stoneWall, s * 1.75f, 3.8f, 0, g); }
        Sc.Box(4.6f, .5f, .7f, stoneWall, 0, 3.95f, 0, g);
        var p = new Painter(256, 256);
        p.RadialRect(128, 128, 8, 128, 0, 0, 256, 256, new[] { 0f, .55f, 1f }, new[] { Painter.Hex("#ffffff"), Painter.Hex(col), Painter.Hex("#0000") });
        for (int k = 0; k < 4; k++)
        {
            var path = new List<Vector2>();
            for (float a = 0; a < 4.6f; a += .1f) { float r = 8 + a * 24; path.Add(new Vector2(128 + Mathf.Cos(a + k * 1.5708f) * r, 128 + Mathf.Sin(a + k * 1.5708f) * r)); }
            p.Stroke(path, 6, Painter.Hex("#ffffffcc"));
        }
        var tx = Tex.Make(p);
        var discM = M.Basic(new Color(1.7f, 1.7f, 1.7f).gamma, additive: true, doubleSide: true, map: tx, fog: false);
        var disc = Sc.Mesh(Geo.Circle(1.8f, 40), discM, g, false); disc.At(0, 2, 0);
        var P = new Portal { g = g, x = x, z = z, to = to, disc = disc };
        P.label = Label.Make(label, g, new Vector3(0, 4.9f, 0), .85f);
        portals.Add(P); return P;
    }
    void Portals()
    {
        MakePortal(-17, -10, "#58e07a", "FOREST", "wood"); MakePortal(17, -10, "#ff9a4a", "MINE", "mine"); MakePortal(0, 10, "#8fd0ff", "BASE", "base");
        MakePortal(HERB_GATE.x, HERB_GATE.y, "#b06aff", "HERB WILDS", "herb"); MakePortal(HUNT_GATE.x, HUNT_GATE.y, "#ff7a3a", "THE HUNT", "hunt"); MakePortal(ISLE_GATE.x, ISLE_GATE.y, "#3fd8e0", "LOST ISLES", "isle");
    }

    // ---------- districts: fences, gates, signs, gravel and fog walls
    public const float DEG = Mathf.PI / 180;
    public static float GateAngle(int i) { return (180 + Data.Sec(Game.realm) * (i % Game.Cnt())) * DEG; }
    public static float GateAngle(District D) { return (180 + Data.Sec(D.rl) * D.ri) * DEG; }
    public static int SectorOf(float x, float z) { float SEC = Data.Sec(Game.realm); return Mathf.FloorToInt((((Mathf.Atan2(x, z) / DEG - 180 + SEC / 2 + 720) % 360) + 360) % 360 / SEC); }
    public static Vector2 Polar(float a, float r) { return new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
    Geo closedGeo, openGeo, radialGeo, closedH, openH; public List<Transform> fogW = new List<Transform>(); Material fogWM;

    static Geo Post(float x, float z, float h = 1.25f) { return Geo.Box(.18f, h, .18f).Translate(x, h / 2, z); }
    static Geo[] Rail(float x1, float z1, float x2, float z2)
    {
        var l = new List<Geo>();
        foreach (var y in new[] { .55f, 1f }) l.Add(Geo.Box(.07f, .11f, hypot(x2 - x1, z2 - z1)).RotateY(Mathf.Atan2(x2 - x1, z2 - z1)).Translate((x1 + x2) / 2, y, (z1 + z2) / 2));
        return l.ToArray();
    }
    static List<Geo> Arc(float from, float to)
    {
        var l = new List<Geo>();
        for (int k = 0; k <= 5; k++)
        {
            var p = Polar((from + (to - from) * k / 5) * DEG, 27); l.Add(Post(p.x, p.y));
            if (k > 0) { var q = Polar((from + (to - from) * (k - 1) / 5) * DEG, 27); l.AddRange(Rail(q.x, q.y, p.x, p.y)); }
        }
        return l;
    }
    void Districts()
    {
        var gravel = M.Std(0x8b857b, Tex.stone, Tex.stoneN, transparent: true, opacity: .8f, depthWrite: false, offset: -1);
        var soil = M.Std(0x6a7a4a, Tex.stone, Tex.stoneN, transparent: true, opacity: .55f, depthWrite: false, offset: -1);
        foreach (var D in DIST)
        {
            if (!D.rock && !D.herb) continue;
            float SEC = Data.Sec(D.rl);
            var g = Geo.Ring(27.5f, ROUT + 1, 24, 6, GateAngle(D) - Mathf.PI / 2 - (SEC / 2 - .5f) * DEG, (SEC - 1) * DEG);
            for (int k = 0; k < g.uv.Count; k++) g.uv[k] = new Vector2(g.pos[k].x / 7, g.pos[k].y / 7);
            var m = Sc.Mesh(g, D.herb ? soil : gravel, root, false); m.Rot(-Mathf.PI / 2, 0, 0); m.At(0, .012f, 0); (D.herb ? soils : gravels).Add(m);
        }
        var radial = new List<Geo>();
        for (float r = 27; r < ROUT + 1; r += 2.6f) { radial.Add(Post(0, r)); radial.AddRange(Rail(0, r, 0, r + 2.6f)); }
        radialGeo = Geo.Merge(radial);
        Geo Open(float half) { var og = Arc(-half, -GWD); og.AddRange(Arc(GWD, half)); og.Add(Post(-2.8f, 26.85f, 3.6f)); og.Add(Post(2.8f, 26.85f, 3.6f)); return Geo.Merge(og); }
        float hw = Data.Sec("wood") / 2, hh = Data.Sec("herb") / 2;
        closedGeo = Geo.Merge(Arc(-hw, hw)); openGeo = Open(hw); closedH = Geo.Merge(Arc(-hh, hh)); openH = Open(hh);
        for (int i = 0; i < DIST.Length; i++)
        {
            var D = DIST[i]; var gg = Sc.Group(); float a = GateAngle(D), HALF = Data.Sec(D.rl) / 2;
            var side = Sc.Mesh(radialGeo, beam, gg); side.RotY(a - HALF * DEG);
            var front = Sc.Mesh(D.herb ? closedH : closedGeo, beam, gg); front.RotY(a);
            var face = M.Std(map: Tex.Make(SignBack()), emissive: 0x665544); face.SetTexture("_EmissionMap", face.GetTexture("_MainTex"));
            var p = Polar(a, 26.85f);
            var board = Sc.Mesh(Geo.Box(5.6f, 1.5f, .12f), new[] { beam, beam, beam, beam, face, beam }, gg); board.At(p.x, 3.45f, p.y); board.RotY(a + Mathf.PI);
            foreach (var s in new[] { -2.8f, 2.8f }) { var m = Sc.Mesh(Geo.Cylinder(.11f, .13f, 4.2f, 10), beam, gg); m.At(p.x + Mathf.Cos(a) * s, 2.1f, p.y - Mathf.Sin(a) * s); }
            float k = 1.5f / 160;
            var gate = new Gate { D = D, i = i, gg = gg, side = side, front = front, frontF = front.GetComponent<MeshFilter>() };
            gate.title = Text(board, "", 0, (80 - 66 + 17) * k, .061f, 50 * k, Painter.Hex("#ffe9bd"));
            gate.sub = Text(board, "", 0, (80 - 126 + 15) * k, .061f, 42 * k, Color.white);
            gates.Add(gate);
        }
        Cliffs();
    }

    // ---------- rock walls: one ring where the districts end, and one round every locked district
    Transform outerWall, baseWall; Material cliffMat;
    public const float BASE_R = 46; // how far you can walk in the base
    void Cliffs()
    {
        cliffMat = M.Std(0x8a8074, Tex.stone, Tex.stoneN, rough: .95f, vcol: true);
        var ring = new List<Vector2>(); for (int i = 0; i <= 260; i++) ring.Add(Polar(i / 260f * TAU, ROUT + 2.2f));
        outerWall = Wall(new List<Geo> { Cliff(ring, .9f, 17, 3, _ => Vector2.zero) });
        var yard = new List<Vector2>(); for (int i = 0; i <= 200; i++) yard.Add(Polar(i / 200f * TAU, BASE_R + 1.8f)); // round the base, just past where you can walk
        baseWall = Wall(new List<Geo> { Cliff(yard, .9f, 15, 11, _ => Vector2.zero) });
        foreach (var gt in gates)
        {
            float a = GateAngle(gt.D), FR = 27.7f, SEC = Data.Sec(gt.D.rl), HALF = SEC / 2;
            var arc = new List<Vector2>(); for (int i = 0; i <= 24; i++) arc.Add(Polar(a + (i / 24f - .5f) * SEC * DEG, FR));
            var parts = new List<Geo> { Cliff(arc, .25f, 13, gt.i, _ => Vector2.zero) }; // seen from the village
            foreach (var e in new[] { -HALF, HALF })
            {
                float ea = a + e * DEG; var into = new Vector2(Mathf.Cos(ea), -Mathf.Sin(ea)) * -Mathf.Sign(e); // towards the locked side
                var side = new List<Vector2>(); for (int i = 0; i <= 30; i++) side.Add(Polar(ea, Mathf.Lerp(FR, ROUT + 2.2f, i / 30f)) + into * .35f);
                parts.Add(Cliff(side, .25f, 13, gt.i * 7 + e, p => p - into * 5)); // seen from the district next door
            }
            fogW.Add(Wall(parts));
        }
    }
    Transform Wall(List<Geo> parts)
    {
        var m = Sc.Mesh(Geo.Merge(parts.ToArray()), cliffMat, root, false); m.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // a shadow this big would darken the district
        return m;
    }
    // a craggy wall standing on a line; viewer says which side of each point its face looks at
    static Geo Cliff(List<Vector2> line, float depth, float height, float seed, System.Func<Vector2, Vector2> viewer)
    {
        const int ROWS = 9; var g = new Geo { idx = new List<int>(), col = new List<Color>() }; float along = 0;
        var mid = line[line.Count / 2]; var dm = line[line.Count / 2 + 1] - mid; bool flip = Vector2.Dot(new Vector2(-dm.y, dm.x), viewer(mid) - mid) < 0;
        for (int i = 0; i < line.Count; i++)
        {
            var p = line[i]; if (i > 0) along += (p - line[i - 1]).magnitude;
            var d = line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]; var n = new Vector2(-d.y, d.x).normalized;
            float top = height * (.82f + .36f * Mathf.PerlinNoise(p.x * .13f + seed, p.y * .13f));
            for (int r = 0; r <= ROWS; r++)
            {
                float v = r / (float)ROWS, k = Mathf.PerlinNoise(p.x * .37f + seed + r * 2.3f, p.y * .37f + r * 1.7f) - .5f;
                var q = p + n * (k * 2.4f * depth); float y = v * top - (r == 0 ? .3f : 0);
                g.pos.Add(V(q.x, y, q.y)); g.nrm.Add(Vector3.up); g.uv.Add(new Vector2(along / 7, y / 7));
                float ao = Mathf.Lerp(.45f, 1, Mathf.Clamp01(v * 2.2f)) * (.8f + .5f * (k + .5f)); g.col.Add(new Color(ao, ao, ao));
            }
        }
        for (int i = 0; i < line.Count - 1; i++) for (int r = 0; r < ROWS; r++)
        {
            int a = i * (ROWS + 1) + r, b = a + ROWS + 1;
            g.idx.AddRange(flip ? new[] { a, a + 1, b, b, a + 1, b + 1 } : new[] { a, b, a + 1, b, b + 1, a + 1 });
        }
        return g.ComputeNormals();
    }

    public void PaintGates()
    {
        var S = Game.S; string rl = Game.realm == "mine" || Game.realm == "herb" || Game.realm == "isle" ? Game.realm : "wood";
        foreach (var g in gates)
        {
            if (g.D.rl != rl || (Game.loopShut >= 0 && g.D.ri >= Mathf.Max(1, Game.loopShut))) continue; // the reset sweep has not shut this one yet
            int ri = g.D.ri; bool done = S.level > ri, now = S.level == ri, locked = !Game.Open(g.i);
            g.title.text = g.D.num + ". " + g.D.n;
            g.sub.color = Painter.Hex(done ? "#8ee86a" : now ? "#ffd23f" : "#ff8a70");
            g.sub.text = done ? "CLEARED" : now ? (S.prog >= g.D.goal ? (Game.bs != null ? "BOSS FIGHT" : "PRESS T") : S.prog + " / " + g.D.goal + (g.D.dig ? " treasures" : g.D.herb ? " herbs" : g.D.rock ? " rocks" : " trees")) : "LOCKED";
            g.frontF.sharedMesh = (locked ? (g.D.herb ? closedH : closedGeo) : (g.D.herb ? openH : openGeo)).Mesh();
            int n = Data.Count(rl); g.side.Vis(locked || !Game.Open(Data.First(rl) + (ri + n - 1) % n));
        }
    }
    // only what can be seen is drawn: nothing behind a rock wall
    public string cullKey; List<Transform> scenery; public List<Transform> soils = new List<Transform>();
    public void FogTick()
    {
        string rl = Game.realm == "mine" || Game.realm == "herb" || Game.realm == "isle" ? Game.realm : "wood"; bool inBase = Game.realm == "base";
        string key = Game.realm; for (int i = 0; i < Game.Cnt(); i++) key += Game.Open(Game.Off() + i) ? '1' : '0';
        if (key == cullKey) return;
        cullKey = key;
        for (int i = 0; i < gates.Count; i++) fogW[i].Vis(!inBase && Game.realm != "hunt" && gates[i].D.rl == rl && !Game.Open(gates[i].i));
        outerWall.Vis(!inBase && Game.realm != "isle"); IsleVis(); baseWall.Vis(inBase);
        foreach (var t in trees) t.g.Vis(Game.realm == "wood" && Game.Open(t.d));
        foreach (var t in rocks) t.g.Vis(Game.realm == "mine" && Game.Open(t.d));
        foreach (var t in herbs) t.g.Vis(Game.realm == "herb" && Game.Open(t.d));
        foreach (var t in soils) t.Vis(Game.realm == "herb");
        foreach (var t in digs) t.g.Vis(Game.realm == "isle" && Game.Open(t.d));
        if (scenery == null)
        {
            scenery = new List<Transform>();
            void Add(Transform t) { var p = t.localPosition; if (hypot(p.x, p.z) > 27) scenery.Add(t); }
            foreach (var d in decor) if (d.localPosition == Vector3.zero) foreach (Transform c in d) Add(c); else Add(d);
        }
        foreach (var t in scenery) { var p = t.localPosition; float r = hypot(p.x, p.z); t.Vis(Game.realm != "isle" && (inBase ? r < BASE_R + 2 : r <= ROUT + 1 && (Game.realm == "hunt" || Game.Open(Game.Off() + SectorOf(p.x, p.z))))); }
    }

    // ---------- seasons
    public void ApplySeason(bool first)
    {
        var S_ = SEAS[seaIdx];
        foreach (var m in seaLeaf.Keys) SeasonColor(m);
        foreach (var t in trees) t.leaves.Vis(!(seaIdx == 3 && t.k != 0));
        grass.SetSeason(seaIdx, S_.grass);
        floorMat.SetTexture("_MainTex", Tex.seaGround[seaIdx]);
        weather.Season(S_);
        if (!first) HUD.Toast(S_.e + " " + S_.n + " has arrived: " + S_.b, 4);
    }
    Vector3 curHor = V(.86f, .70f, .52f), curZen = V(.2f, .4f, .8f); float curCov = .55f;
    public void SeasonTick(float dt, Vector3 me)
    {
        var S_ = SEAS[seaIdx]; float k = Mathf.Min(1, dt * .8f); bool isle = Game.realm == "isle", mine = Game.realm == "mine" || isle; // the isles have their own weather: always sunny
        curHor = Vector3.Lerp(curHor, isle ? V(.66f, .74f, .78f) : S_.hor, k); curZen = Vector3.Lerp(curZen, isle ? V(.16f, .42f, .82f) : S_.zen, k); curCov += ((isle ? .35f : S_.cov) - curCov) * k;
        skyMat.SetVector("_H", curHor); skyMat.SetVector("_Z", curZen); skyMat.SetFloat("_Cov", curCov);
        var E = ENV[Game.realm]; var f = C(E.fog); if (!mine) f = Color.Lerp(f, C(S_.fog), .7f); f = LoopFog(f, Game.realm);
        var fl = Color.Lerp(RenderSettings.fogColor.linear, f.linear, k); RenderSettings.fogColor = fl.gamma;
        float dens = E.dens * (mine ? 1 : S_.dens); RenderSettings.fogDensity += (dens - RenderSettings.fogDensity) * k;
        sun.intensity += ((mine ? E.sun : S_.sun) - sun.intensity) * k;
        floorMat.SetTexture("_Tex2", isle ? sandTex : Tex.dirt); floorMat.SetTexture("_MainTex", isle ? sandTex : mine ? Tex.ground : Tex.seaGround[seaIdx]);
        { var L = Rules.LookOf(Game.realm); floorMat.SetColor("_Color", L == null ? C(E.floor) : Color.Lerp(C(E.floor), C(L.fog), .45f)); }
        weather.Tick(dt, !mine, me);
    }
}

// Camera-facing text labels (three.js sprites with canvas text).
public class Label : MonoBehaviour
{
    public Transform anchor; public Vector3 off;
    public static readonly List<Label> all = new List<Label>();
    public static Label Make(string s, Transform anchor, Vector3 off, float h)
    {
        var go = new GameObject("label " + s); var l = go.AddComponent<Label>(); l.anchor = anchor; l.off = off; all.Add(l);
        float k = h * 44f / 64f / .64f;
        foreach (var o in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1), Vector2.zero })
        {
            var c = new GameObject("t"); c.transform.SetParent(go.transform, false); c.transform.localPosition = new Vector3(o.x, o.y, o == Vector2.zero ? -.01f : 0) * .02f;
            c.transform.localScale = new Vector3(k, k, k);
            var t = c.AddComponent<TextMesh>(); t.text = s; t.fontSize = 64; t.characterSize = .1f; t.anchor = TextAnchor.MiddleCenter; t.font = World.Font(); t.fontStyle = FontStyle.Bold;
            t.color = o == Vector2.zero ? Color.white : new Color(0, 0, 0, .8f);
            c.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
        }
        return l;
    }
    public void Set(string s, Color c)
    {
        int i = 0, n = transform.childCount;
        foreach (Transform ch in transform) { var t = ch.GetComponent<TextMesh>(); t.text = s; if (++i == n) t.color = c; }
    }
    void LateUpdate()
    {
        var cam = Camera.main; if (!cam || !anchor) return;
        bool vis = anchor.gameObject.activeInHierarchy;
        foreach (Transform c in transform) c.gameObject.SetActive(vis);
        transform.position = anchor.TransformPoint(off);
        transform.rotation = cam.transform.rotation;
    }
}
