using System.Collections.Generic;
using UnityEngine;
using static R;

// A three.js Sprite: a camera-facing square with its own material.
public class Spr
{
    public Transform t; Material m; float _size = 1, _op = 1; Color _c = Color.white;
    public float u; // free slot for animations
    public static Spr Make(Texture map, bool additive, bool fog, Transform parent = null)
    {
        var s = new Spr(); var go = new GameObject("sprite"); go.transform.SetParent(parent ?? Sc.Root, false); s.t = go.transform;
        go.AddComponent<MeshFilter>().sharedMesh = Quad(); var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        s.m = new Material(M.Sh("TT/Points")); s.m.SetTexture("_MainTex", map); s.m.SetFloat("_K", 1); s.m.SetFloat("_Fog", fog ? 1 : 0);
        s.m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); s.m.SetFloat("_Dst", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        r.sharedMaterial = s.m; return s;
    }
    static Mesh quad;
    static Mesh Quad()
    {
        if (quad != null) return quad;
        quad = new Mesh { vertices = new Vector3[4], uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
        quad.bounds = new Bounds(Vector3.zero, Vector3.one * 20); return quad;
    }
    public float size { get { return _size; } set { _size = value; m.SetFloat("_Size", value); } }
    public float opacity { get { return _op; } set { _op = value; m.SetFloat("_Opacity", value); } }
    public Color color { get { return _c; } set { _c = value; m.SetColor("_Color", value); } }
    public void Frame(Texture map) { m.SetTexture("_MainTex", map); }
    public void Kill() { Object.Destroy(m); Object.Destroy(t.gameObject); }
}

// Hit effects: chips, falling leaves, rock shards, flares, dust and shock waves.
public class FX
{
    public static FX I;
    readonly World W;
    public Geo chipGeo, bitGeo; public Material chipMat, sparkMat; public Material[] leafFall; Texture2D puffTex;
    Geo waveGeo; public Material notchMat; public Material[] crackMats;
    class Chip { public Transform m; public Vector3 v, w; public float life, size, drag, flutter; }
    readonly List<Chip> chips = new List<Chip>();
    class Puff { public Spr s; public Vector3 v; public float t, life, size; }
    readonly List<Puff> dusts = new List<Puff>(), flashes = new List<Puff>();
    readonly List<(Transform m, Material mat, float t, float size)> waves = new List<(Transform, Material, float, float)>();

    public FX(World w)
    {
        I = this; W = w;
        chipGeo = Geo.Tetrahedron(.055f).Scale(1, .45f, 1.9f); chipMat = M.Std(0xd9ab6e);
        bitGeo = Geo.Circle(.075f, 6).Scale(1, .52f, 1);
        leafFall = new[] { M.Std(0x3f5f2a, doubleSide: true, emissive: 0x0c1204), M.Std(0x5f7d2c, doubleSide: true, emissive: 0x0c1204), M.Std(0x93a83a, doubleSide: true, emissive: 0x0c1204) };
        sparkMat = M.Basic(new Color(4, 2.2f, .7f).gamma);
        puffTex = Village.I.puffTex;
        waveGeo = Geo.Ring(.8f, 1, 48).RotateX(-Mathf.PI / 2);
        // notch that deepens in trunks
        var np = new Painter(256, 128);
        var poly = new List<Vector2> { new Vector2(8, 64) };
        for (int x = 8; x <= 248; x += 16) poly.Add(new Vector2(x, 64 - Mathf.Sin(x / 256f * Mathf.PI) * 52 + rnd(-9, 9)));
        for (int x = 248; x >= 8; x -= 16) poly.Add(new Vector2(x, 64 + Mathf.Sin(x / 256f * Mathf.PI) * 42 + rnd(-9, 9)));
        np.Fill(poly, Painter.Hex("#d9a866"));
        var mask = np.Copy();
        var sc = new[] { "#8a5a2c", "#f0cc90", "#a9763e" };
        for (int i = 0; i < 120; i++) { float x = rnd(0, 256), y = rnd(10, 118); np.Line(x, y, x + rnd(10, 50), y + rnd(-5, 5), rnd(1, 3), Painter.Hex(sc[i % 3])); }
        np.LinearRectV(30, 100, 0, 0, 256, 128, new[] { 0f, .55f, 1f }, new[] { Painter.Hex("#0000"), Painter.Hex("#3a200ccc"), Painter.Hex("#0000") });
        for (int i = 0; i < np.px.Length; i++) { var c = np.px[i]; c.a = mask.px[i].a; np.px[i] = c; } // source-atop: keep the notch shape
        notchMat = M.Std(map: Tex.Make(np), alphaTest: .3f, offset: -3);
        notchGeoList = new Geo[3]; var rs = new[] { .31f, .54f, .19f };
        for (int i = 0; i < 3; i++) notchGeoList[i] = Geo.Cylinder(rs[i] * 1.04f, rs[i] * 1.07f, 1, 24, 1, true, -1.15f, 2.3f);
        // cracks that spread over rocks
        crackMats = new Material[3]; var ns = new[] { 9, 20, 34 };
        for (int stage = 0; stage < 3; stage++)
        {
            var p = new Painter(512, 256);
            for (int i = 0; i < ns[stage]; i++)
            {
                float x = rnd(0, 512), y = rnd(40, 216), a = rnd(0, TAU), wd = 2.5f + stage * 1.3f;
                for (int k = 0; k < 6; k++)
                {
                    float nx = x + Mathf.Cos(a) * rnd(8, 22), ny = y + Mathf.Sin(a) * rnd(8, 22);
                    p.Line(x, y, nx, ny, Mathf.Max(1, wd * (1 - k / 7f)), Painter.Hex("#0d0a08"));
                    p.Line(x + 2, y + 2, nx + 2, ny + 2, 1, Painter.Hex("#fff6"));
                    x = nx; y = ny; a += rnd(-.9f, .9f);
                }
            }
            var m = M.Basic(Color.white, transparent: true, map: Tex.Make(p)); m.SetFloat("_OffF", -2); m.SetFloat("_OffU", -2); crackMats[stage] = m;
        }
    }
    public Geo[] notchGeoList;
    // fewer pieces in every burst: the screen was too busy
    static int Cut(int n) { return n <= 1 ? n : Mathf.Max(1, Mathf.RoundToInt(n * .4f)); }

    public static Material ItemMat(string item)
    {
        var W = World.I; return item == "stone" ? W.rockMats[0] : item == "coal" ? W.veinMats[1] : item == "iron" ? W.veinMats[2] : W.gemMat;
    }

    void Piece(Geo geo, Material mat, float px, float py, float pz, float vx, float vy, float vz, float size, float life, float drag = 0)
    {
        var m = Sc.Mesh(geo, mat, null, false); m.At(px, py, pz); m.Sc1(size); m.Rot(rnd(0, 6), rnd(0, 6), rnd(0, 6));
        chips.Add(new Chip { m = m, v = V(vx, vy, vz), w = V(rnd(-11, 11), rnd(-11, 11), rnd(-11, 11)), life = life, size = size, drag = drag, flutter = drag > 0 ? rnd(0, 6) : 0 });
        while (chips.Count > 340) { Object.Destroy(chips[0].m.gameObject); chips.RemoveAt(0); }
    }
    public void Burst(float px, float py, float pz, Material mat, int n, float sp = 2.5f)
    {
        bool spark = mat == sparkMat; n = Cut(n);
        for (int i = 0; i < n; i++) Piece(chipGeo, mat, px, py, pz, rnd(-sp, sp), rnd(.5f, sp * 1.5f), rnd(-sp, sp), spark ? rnd(.2f, .45f) : rnd(.7f, 1.5f), spark ? rnd(.25f, .6f) : rnd(.8f, 1.7f));
    }
    public void Leaves(float px, float py, float pz, int n, float spread, int k)
    {
        n = Cut(n);
        for (int i = 0; i < n; i++) Piece(bitGeo, leafFall[k == 2 ? 2 : Random.value < .5f ? 0 : 1], px + rnd(-spread, spread), py + rnd(-.8f, .8f), pz + rnd(-spread, spread), rnd(-.7f, .7f), rnd(-.2f, .8f), rnd(-.7f, .7f), rnd(.8f, 1.5f), rnd(2, 3.8f), 2.2f);
    }
    public void Shards(float px, float py, float pz, Material mat, int n, float sp, float lo, float hi)
    {
        n = Cut(n);
        for (int i = 0; i < n; i++) { float a = rnd(0, TAU), s = rnd(.3f, sp); Piece(W.shardGeo, mat, px + Mathf.Cos(a) * .35f, py + rnd(-.35f, .45f), pz + Mathf.Sin(a) * .35f, Mathf.Cos(a) * s, rnd(1, sp * 1.4f), Mathf.Sin(a) * s, rnd(lo, hi), rnd(1.6f, 2.8f)); }
    }
    public void Flare(float px, float py, float pz, int color, float size, float life = .22f)
    {
        var s = Spr.Make(puffTex, true, false); var c = C(color).linear * 2.6f; s.color = new Color(c.r, c.g, c.b).gamma; s.t.localPosition = V(px, py, pz); s.size = size * .3f;
        flashes.Add(new Puff { s = s, t = 0, life = life, size = size });
    }
    public void Dust(float px, float py, float pz, int n, int color, float size, float spread)
    {
        n = Cut(n);
        for (int i = 0; i < n; i++)
        {
            var s = Spr.Make(puffTex, false, true); s.color = C(color); s.t.localPosition = V(px + rnd(-spread, spread), py + rnd(0, spread * .5f), pz + rnd(-spread, spread));
            dusts.Add(new Puff { s = s, v = V(rnd(-.8f, .8f), rnd(.15f, .9f), rnd(-.8f, .8f)), t = 0, life = rnd(.7f, 1.5f), size = size * rnd(.6f, 1.3f) });
        }
        while (dusts.Count > 70) { dusts[0].s.Kill(); dusts.RemoveAt(0); }
    }
    // ---- the pixel-art smoke burst of a pickaxe hit: a strip of square frames played once
    static Texture2D[] smoke; readonly List<Puff> bursts = new List<Puff>(); const float SMOKE_T = .5f;
    static Texture2D[] Frames(string name)
    {
        var file = Resources.Load<TextAsset>("Effects/" + name); if (file == null) return new Texture2D[0];
        var sheet = new Texture2D(2, 2); sheet.LoadImage(file.bytes); // read as raw bytes so import settings can't blur or resize it
        int w = sheet.height; var frames = new Texture2D[sheet.width / w];
        for (int i = 0; i < frames.Length; i++)
        {
            var t = new Texture2D(w, w, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(sheet.GetPixels(i * w, 0, w, w)); t.Apply(); frames[i] = t;
        }
        Object.Destroy(sheet); return frames;
    }
    public void RockSmoke(float px, float py, float pz, float size)
    {
        if (smoke == null || smoke.Length == 0 || smoke[0] == null) smoke = Frames("rock_smoke");
        if (smoke.Length == 0) return;
        var s = Spr.Make(smoke[0], false, true); s.color = Color.white; s.t.localPosition = V(px, py, pz); s.size = size;
        bursts.Add(new Puff { s = s });
    }

    public void Wave(float px, float pz, int color, float size)
    {
        var mat = M.Basic(C(color), additive: true, doubleSide: true); var m = Sc.Mesh(waveGeo, mat, null, false); m.At(px, .12f, pz);
        waves.Add((m, mat, 0, size));
    }

    public void Tick(float dt)
    {
        float clock = Game.clock;
        for (int i = flashes.Count - 1; i >= 0; i--)
        {
            var f = flashes[i]; f.t += dt / f.life; float u = Mathf.Min(1, f.t);
            f.s.size = f.size * (.3f + .7f * Mathf.Sqrt(u)); f.s.opacity = Mathf.Pow(1 - u, 1.6f);
            if (f.t >= 1) { f.s.Kill(); flashes.RemoveAt(i); }
        }
        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            var b = bursts[i]; b.t += dt / SMOKE_T;
            if (b.t >= 1) { b.s.Kill(); bursts.RemoveAt(i); }
            else b.s.Frame(smoke[(int)(b.t * smoke.Length)]);
        }
        for (int i = chips.Count - 1; i >= 0; i--)
        {
            var c = chips[i]; var p = c.m.localPosition; c.life -= dt; c.v.y -= (c.drag > 0 ? 2.2f : 11) * dt;
            if (c.drag > 0) { c.v *= Mathf.Exp(-c.drag * dt); p.x += Mathf.Sin(clock * 5 + c.flutter) * dt * .5f; }
            p += c.v * dt; float floor = c.size < 1 && c.drag == 0 ? c.size * .5f : .03f;
            if (p.y < floor) { p.y = floor; if (c.v.y < -1.5f) { c.v.y *= -.36f; c.v.x *= .6f; c.v.z *= .6f; c.w *= .6f; } else { c.v = Vector3.zero; c.w = Vector3.zero; } }
            c.m.localPosition = p;
            c.m.localRotation = c.m.localRotation * R.EulerXYZ(c.w.x * dt, c.w.y * dt, c.w.z * dt);
            c.m.Sc1(c.size * Mathf.Min(1, c.life * 2.5f));
            if (c.life < 0) { Object.Destroy(c.m.gameObject); chips.RemoveAt(i); }
        }
        for (int i = dusts.Count - 1; i >= 0; i--)
        {
            var d = dusts[i]; d.t += dt / d.life; d.s.t.localPosition += d.v * dt; d.v *= Mathf.Exp(-2 * dt);
            d.s.size = d.size * (.35f + Mathf.Sqrt(d.t)); d.s.opacity = .6f * Mathf.Max(0, 1 - d.t) * Mathf.Min(1, d.t * 9);
            if (d.t >= 1) { d.s.Kill(); dusts.RemoveAt(i); }
        }
        for (int i = waves.Count - 1; i >= 0; i--)
        {
            var w = waves[i]; w.t += dt * 2.1f; waves[i] = w;
            w.m.Sc1(.3f + w.size * (1 - Mathf.Pow(1 - Mathf.Min(1, w.t), 3)));
            var c = w.mat.GetColor("_Color"); c.a = .7f * Mathf.Max(0, 1 - w.t); w.mat.SetColor("_Color", c);
            if (w.t >= 1) { Object.Destroy(w.m.gameObject); Object.Destroy(w.mat); waves.RemoveAt(i); }
        }
    }
}
