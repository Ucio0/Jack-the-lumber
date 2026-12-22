using System.Collections.Generic;
using UnityEngine;
using static Data;
using static R;

// The botanist's side of the world: ten kinds of herbs, the drying hut and the dropped bundles.
public partial class World
{
    public List<Node> herbs = new List<Node>();
    public List<Transform> dHerb = new List<Transform>();
    public static readonly Vector2 HERB_GATE = new Vector2(7, -17), HUNT_GATE = new Vector2(-27, 12);
    const int HV = 3; // variants per herb
    readonly Geo[][][] herbGeo = new Geo[NH][][]; // [kind][variant] = stems, leaves, blooms
    Material[][] herbMats; Geo bundleGeo;

    static float Rn(float a, float b) { return Random.Range(a, b); }
    // a thin stick from a to b
    public static Geo Stick(Vector3 a, Vector3 b, float r0, float r1)
    {
        var d = b - a; float l = d.magnitude;
        var g = Geo.Cylinder(r1, r0, l, 5).Translate(0, l / 2, 0);
        return g.Apply(Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d / Mathf.Max(.001f, l)), Vector3.one));
    }
    // a flat blade (leaf, petal) growing from p towards dir
    public static Geo Blade(Vector3 p, Vector3 dir, float len, float wid)
    {
        var g = Geo.Sphere(.5f, 6, 4).Scale(wid, .018f, len).Translate(0, 0, len / 2);
        return g.Apply(Matrix4x4.TRS(p, Quaternion.LookRotation(dir.normalized), Vector3.one));
    }
    static Geo Dot(Vector3 p, float r, float sy = 1) { return Geo.Sphere(r, 7, 5).Scale(1, sy, 1).Translate(p.x, p.y, p.z); }
    static Vector3 Around(float a, float r, float y) { return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }

    static Geo[] HerbShape(int k)
    {
        var stem = new List<Geo>(); var leaf = new List<Geo>(); var bloom = new List<Geo>();
        switch (k)
        {
            case 0: // thyme: a low woody cushion of tiny leaves
                for (int i = 0; i < 22; i++)
                {
                    float a = i * 2.4f; var tip = Around(a, Rn(.08f, .42f), Rn(.18f, .42f));
                    stem.Add(Stick(Vector3.zero, tip, .016f, .008f));
                    for (int j = 1; j <= 4; j++) { var p = tip * (j / 4.5f + .1f); leaf.Add(Blade(p, Around(a + j * 2, 1, .3f), .08f, .045f)); leaf.Add(Blade(p, Around(a + j * 2 + Mathf.PI, 1, .3f), .08f, .045f)); }
                    if (i % 2 == 0) bloom.Add(Dot(tip, .035f));
                }
                break;
            case 1: // chicory: wiry branching stalks with flat blue stars
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.3f; var top = Around(a, Rn(.1f, .35f), Rn(.8f, 1.35f));
                    stem.Add(Stick(Vector3.zero, top, .03f, .012f));
                    for (int j = 1; j <= 2; j++)
                    {
                        var from = top * (j * .33f); var to = from + Around(a + j * 2.5f, .22f, .2f);
                        stem.Add(Stick(from, to, .014f, .008f));
                        for (int q = 0; q < 10; q++) bloom.Add(Blade(to, Around(q * TAU / 10, 1, .15f), .09f, .025f));
                        stem.Add(Dot(to, .025f));
                    }
                }
                for (int i = 0; i < 8; i++) leaf.Add(Blade(Vector3.up * .03f, Around(i * .8f, 1, Rn(.2f, .5f)), Rn(.28f, .42f), .09f));
                break;
            case 2: // coneflower: straight stems, drooping petals round a tall seed cone
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.26f; var top = Around(a, i == 0 ? .02f : Rn(.18f, .34f), Rn(.7f, 1.15f));
                    stem.Add(Stick(Vector3.zero, top, .028f, .018f));
                    stem.Add(Geo.Cone(.07f, .13f, 9).Translate(top.x, top.y + .06f, top.z));
                    for (int q = 0; q < 11; q++) bloom.Add(Blade(top, Around(q * TAU / 11, 1, -.55f), .2f, .055f));
                    leaf.Add(Blade(top * .45f, Around(a + 1, 1, .2f), .26f, .09f)); leaf.Add(Blade(top * .25f, Around(a + 4, 1, .2f), .26f, .09f));
                }
                break;
            case 3: // silkweed: thick stalks, big paired leaves, pods spilling silk
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.1f; var top = Around(a, i * .13f, Rn(.95f, 1.35f));
                    stem.Add(Stick(Vector3.zero, top, .05f, .03f));
                    for (int j = 1; j < 5; j++) { var p = top * (j / 5f); leaf.Add(Blade(p, Around(j * 1.6f, 1, .35f), .36f, .17f)); leaf.Add(Blade(p, Around(j * 1.6f + Mathf.PI, 1, .35f), .36f, .17f)); }
                    for (int j = 0; j < 3; j++)
                    {
                        var pod = top + Around(a + j * 2.1f, .14f, Rn(-.1f, .12f)); leaf.Add(Stick(top, pod, .016f, .012f));
                        leaf.Add(Geo.Sphere(.07f, 8, 6).Scale(1, 1.9f, 1).Translate(pod.x, pod.y + .1f, pod.z));
                        for (int q = 0; q < 7; q++) bloom.Add(Dot(pod + new Vector3(Rn(-.1f, .1f), Rn(.18f, .34f), Rn(-.1f, .1f)), Rn(.025f, .055f)));
                    }
                }
                break;
            case 4: // wire fiber: a rosette of sword blades and curled wire stalks
                for (int i = 0; i < 18; i++) leaf.Add(Blade(Vector3.up * .05f, Around(i * 2.4f, 1, Rn(.5f, 1.6f)), Rn(.5f, .85f), .075f));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.05f; Vector3 p = Vector3.up * .1f;
                    for (int j = 1; j <= 7; j++) { var q = p + Around(a + j * 1.4f, .09f, .19f); stem.Add(Stick(p, q, .014f, .012f)); p = q; }
                    for (int j = 0; j < 6; j++) bloom.Add(Stick(p, p + Around(j * 1.05f, .11f, Rn(.02f, .14f)), .01f, .003f));
                }
                break;
            case 5: // frost hemp: a tall stalk carrying whorls of fingered leaves
                for (int s = 0; s < 3; s++)
                {
                    var top = Around(s * 2.3f, s * .2f, s == 0 ? 2.1f : Rn(1.2f, 1.6f));
                    stem.Add(Stick(Vector3.zero, top, .045f, .014f));
                    for (int j = 1; j <= 5; j++)
                    {
                        var p = top * (j / 5.6f); var side = p + Around(j * 2.2f + s, .2f, .06f); stem.Add(Stick(p, side, .012f, .008f));
                        for (int q = -3; q <= 3; q++) leaf.Add(Blade(side, Around(j * 2.2f + s + q * .48f, 1, .1f - Mathf.Abs(q) * .08f), .28f - Mathf.Abs(q) * .045f, .045f));
                    }
                    for (int j = 0; j < 16; j++) bloom.Add(Dot(top + new Vector3(Rn(-.07f, .07f), Rn(-.25f, .1f), Rn(-.07f, .07f)), Rn(.022f, .045f), 1.5f));
                }
                break;
            case 6: // fungus: a cluster of domed caps with pale spots
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 2.4f, h = i == 0 ? .95f : Rn(.22f, .65f), r = i == 0 ? .42f : h * .42f; var top = Around(a, i == 0 ? 0 : Rn(.25f, .5f), h);
                    stem.Add(Stick(new Vector3(top.x * .8f, 0, top.z * .8f), top, r * .3f, r * .2f));
                    bloom.Add(Geo.Sphere(r, 16, 8, 0, TAU, 0, Mathf.PI / 2).Scale(1, .65f, 1).Translate(top.x, top.y, top.z));
                    leaf.Add(Geo.Cylinder(r * .96f, r * .25f, r * .14f, 16).Translate(top.x, top.y - r * .05f, top.z));
                    for (int q = 0; q < 6; q++) { float b = q * 1.1f + i; stem.Add(Dot(top + Around(b, r * .62f, r * .48f), r * .09f, .45f)); }
                }
                break;
            case 7: // viper's bugloss: tall spikes packed with small purple-blue blooms
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f; var bot = Around(a, i * .03f, 0); var top = Around(a, i == 0 ? .03f : Rn(.2f, .45f), Rn(1.1f, 1.95f));
                    stem.Add(Stick(bot, top, .028f, .008f));
                    for (int j = 0; j < 26; j++) { float u = j / 26f; var p = Vector3.Lerp(bot, top, .45f + u * .55f); bloom.Add(Dot(p + Around(j * 2.4f, .09f * (1 - u) + .02f, 0), .04f * (1 - u * .5f), 1.3f)); }
                    for (int j = 0; j < 5; j++) leaf.Add(Blade(Vector3.Lerp(bot, top, j * .09f), Around(a + j * 2.4f, 1, .5f), .24f, .05f));
                }
                break;
            case 8: // firebloom: long spiny wands from one foot, tipped with red flames
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 2.4f; var mid = Around(a, Rn(.18f, .34f), Rn(.9f, 1.25f)); var top = mid + Around(a, Rn(0, .25f), Rn(.7f, 1.1f));
                    stem.Add(Stick(Vector3.zero, mid, .04f, .028f)); stem.Add(Stick(mid, top, .028f, .014f));
                    for (int j = 1; j < 9; j++) { var p = j < 5 ? mid * (j / 5f) : Vector3.Lerp(mid, top, (j - 4) / 5f); leaf.Add(Blade(p, Around(j * 2.4f + i, 1, .3f), .09f, .03f)); }
                    for (int j = 0; j < 9; j++) bloom.Add(Dot(top + Around(j * 2.4f, .03f, j * .028f), .042f * (1 - j / 14f), 2));
                }
                break;
            default: // wild ginseng: a forked golden root, a whorl of leaves and red berries
                bloom.Clear();
                stem.Add(Stick(new Vector3(0, .42f, 0), new Vector3(0, .06f, 0), .14f, .1f));
                for (int i = 0; i < 4; i++) { var a = Around(i * 1.7f, .22f, .12f); stem.Add(Stick(new Vector3(0, .25f, 0), a, .07f, .045f)); stem.Add(Stick(a, a * 2 + Vector3.down * .2f, .045f, .01f)); }
                leaf.Add(Stick(new Vector3(0, .4f, 0), new Vector3(0, 1.05f, 0), .022f, .014f));
                for (int i = 0; i < 4; i++)
                {
                    var p = Around(i * 1.57f + .4f, .24f, .95f); leaf.Add(Stick(new Vector3(0, .85f, 0), p, .012f, .009f));
                    for (int q = -2; q <= 2; q++) leaf.Add(Blade(p, Around(i * 1.57f + .4f + q * .6f, 1, .15f), .34f - Mathf.Abs(q) * .07f, .13f));
                }
                for (int j = 0; j < 14; j++) bloom.Add(Dot(new Vector3(Rn(-.09f, .09f), Rn(1.05f, 1.22f), Rn(-.09f, .09f)), .05f));
                break;
        }
        return new[] { Geo.Merge(stem), Geo.Merge(leaf), Geo.Merge(bloom) };
    }

    public Material HerbMat(int k, int part) { return herbMats[k][part]; }
    void HerbAssets()
    {
        herbMats = new Material[NH][];
        int[] greens = { 0x6f8f5a, 0x4f8a38, 0x3f7a30, 0x6a9a48, 0x8a9a50, 0x3a7a8a, 0xf0e4c8, 0x3f6a34, 0x5a8a2a, 0x3f8a34 };
        for (int k = 0; k < NH; k++)
        {
            var H = HERBS[k];
            herbMats[k] = new[] { M.Std(H.bark, rough: .9f), M.Std(greens[k], rough: .8f, doubleSide: true), M.Std(H.col, emissive: H.col, emissiveIntensity: k == 5 || k == 8 || k == 9 ? .35f : .08f, rough: .6f, doubleSide: true) };
            herbGeo[k] = new Geo[HV][];
            for (int v = 0; v < HV; v++) herbGeo[k][v] = HerbShape(k);
        }
        bundleGeo = Geo.Merge(Blade(Vector3.zero, new Vector3(1, .3f, 0), .34f, .14f), Blade(Vector3.zero, new Vector3(-.5f, .3f, .8f), .3f, .13f), Blade(Vector3.zero, new Vector3(-.5f, .4f, -.8f), .3f, .13f));
    }
    // a little bundle of leaves and a bloom: what a cut herb drops
    public Transform HerbBundle(string item)
    {
        int k = System.Array.FindIndex(HERBS, h => h.item == item);
        var m = Sc.Mesh(bundleGeo, herbMats[k][1]);
        Sc.Ball(.1f, herbMats[k][2], 0, .09f, 0, m);
        return m;
    }

    void Herbs()
    {
        HerbAssets();
        for (int i = 0; i < DIST.Length; i++)
        {
            var D = DIST[i]; if (!D.herb) continue;
            foreach (var p in Spots(D, 16)) herbs.Add(MakeHerb(p.x, p.y, i));
        }
    }
    public Node MakeHerb(float px, float pz, int d)
    {
        var t = new Node { x = px, z = pz, d = d, k = DIST[d].k, herb = true, live = true };
        t.g = Sc.Group(px, 0, pz); t.top = Sc.Group(0, 0, 0, t.g); Contact(t.g, 2f);
        t.stump = Sc.Group(0, 0, 0, t.g);
        for (int i = 0; i < 6; i++) Sc.Cyl(.012f, .022f, .16f + i % 3 * .04f, herbMats[t.k][0], Mathf.Cos(i * 1.05f) * .09f, .08f, Mathf.Sin(i * 1.05f) * .09f, t.stump, 5).Rot(Mathf.Sin(i) * .3f, 0, Mathf.Cos(i) * .3f);
        t.rotY = Rn(0, TAU); t.g.RotY(t.rotY); t.s = Rn(.85f, 1.3f);
        GrowHerb(t);
        return t;
    }
    public void GrowHerb(Node t)
    {
        var D = DIST[t.d];
        t.max = t.hp = Mathf.Max(1, Mathf.Round(HERBS[t.k].hp * D.hp * hs() * 1.5f)); t.state = "up"; t.age = 0;
        foreach (Transform c in t.top) Object.Destroy(c.gameObject);
        var geo = herbGeo[t.k][Random.Range(0, HV)];
        for (int i = 0; i < 3; i++) Sc.Mesh(geo[i], herbMats[t.k][i], t.top, i < 2);
        t.stump.Vis(false); t.top.Vis(true); t.top.localRotation = Quaternion.identity; t.top.Sc1(t.s * .15f);
        t.bend = t.bendV = 0; t.barT = 0; t.ghost = 1;
    }

    // ---------- the herbalist's drying hut: where herbs are sold
    void HerbDepot()
    {
        Slice(dHerb, () =>
        {
            var g = Sc.Group(0, 0, -3.8f); var roof = Kit.Shingle("#4f8a3a");
            foreach (var sx in new[] { -1, 1 }) foreach (var z in new[] { -1.4f, .9f }) { Kit.Box(g, .24f, 2.6f, .24f, beam, sx * 2.1f, 1.3f, z); Kit.Box(g, .4f, .22f, .4f, stoneWall, sx * 2.1f, .12f, z); }
            for (float x = -1.9f; x <= 1.95f; x += .42f) Kit.Box(g, .38f, 1.5f, .08f, plank, x, .8f, -1.45f);
            Kit.Gable(g, 0, 2.65f, -.25f, 2.9f, 4.6f, 1.35f, roof, 0x8a6238, true);
            Kit.Box(g, 3.6f, .14f, .9f, plank, 0, .9f, .5f); foreach (var sx in new[] { -1, 1 }) Kit.Box(g, .2f, .85f, .7f, beam, sx * 1.6f, .43f, .5f);
            // bundles hung up to dry, and jars on the counter
            Kit.Box(g, 4.2f, .07f, .07f, beam, 0, 2.3f, -.9f);
            for (int i = 0; i < 9; i++) { var b = Sc.Group(-1.8f + i * .45f, 2.25f, -.9f, g); Sc.Cyl(.02f, .02f, .25f, beam, 0, -.12f, 0, b, 6); Sc.Mesh(Geo.Cone(.14f, .46f, 8), herbMats[i][i % 3 == 0 ? 2 : 1], b).At(0, -.45f, 0); }
            for (int i = 0; i < 5; i++) { Sc.Cyl(.13f, .13f, .26f, herbMats[i * 2][2], -1.3f + i * .65f, 1.1f, .45f, g, 10); Sc.Cyl(.09f, .09f, .06f, beam, -1.3f + i * .65f, 1.26f, .45f, g, 10); }
            CampProps();
            var s = Kit.Board(g, "ESCO'S BAR", 0, 2.2f, 1.45f); s.text = "Sell your herbs here";
            Kit.Emblem(g, "saw", 0, 3.5f, 1.55f);
        });
    }
}
