using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static R;

// 10,000 grass clumps drawn instanced (three.js InstancedMesh in the web game).
public class Grass
{
    readonly Mesh mesh; readonly Material mat;
    readonly List<(int part, Matrix4x4[] m)> batches = new List<(int, Matrix4x4[])>();
    public bool visible = true; bool winter;

    public Grass()
    {
        var g = new Geo { col = new List<Color>() };
        Color bas = C(0x2b3814).linear; var tips = new[] { C(0x8d9a3c).linear, C(0xb3a254).linear, C(0x6f8a30).linear };
        for (int b = 0; b < 9; b++)
        {
            float a = rnd(0, TAU), ox = rnd(-.22f, .22f), oz = rnd(-.22f, .22f), h = rnd(.22f, .55f), w = rnd(.012f, .022f), lx = Mathf.Cos(a) * rnd(.05f, .22f), lz = Mathf.Sin(a) * rnd(.05f, .22f), sx = -Mathf.Sin(a) * w, sz = Mathf.Cos(a) * w;
            var tip = tips[b % 3];
            Vector3 L = V(ox - sx, 0, oz - sz), Rr = V(ox + sx, 0, oz + sz), ML = V(ox + lx * .35f - sx * .7f, h * .6f, oz + lz * .35f - sz * .7f), MR = V(ox + lx * .35f + sx * .7f, h * .6f, oz + lz * .35f + sz * .7f), Tp = V(ox + lx, h, oz + lz);
            var mid = Color.Lerp(bas, tip, .6f);
            foreach (var (v, c) in new[] { (L, bas), (Rr, bas), (MR, mid), (L, bas), (MR, mid), (ML, mid), (ML, mid), (MR, mid), (Tp, tip) })
            { g.pos.Add(v); g.nrm.Add(Vector3.up); g.uv.Add(Vector2.zero); g.col.Add(c); }
        }
        mesh = g.Mesh();
        mat = new Material(M.Sh("TT/Grass")) { enableInstancing = true };
        const int N = 10000; var all = new List<Matrix4x4>();
        int i = 0; var root = Sc.Root.localToWorldMatrix;
        var parts = new List<Matrix4x4>[1 + 2 * Data.NR]; for (int p = 0; p < parts.Length; p++) parts[p] = new List<Matrix4x4>(); // village, then each district's part inside the base wall, then its part beyond it
        while (i < N)
        {
            float px = rnd(-68, 68), pz = rnd(-68, 68);
            if (Mathf.Abs(px) < 1.8f && pz > 0 || Mathf.Abs(pz) < 1.8f || hypot(px, pz) < 12 || Mathf.Abs(px) < 10 && pz > -1 && pz < 24 || Fish.Covers(px, pz)) continue;
            float far = hypot(px, pz); if (far <= Data.ROUT + 2) parts[far < 27 ? 0 : 1 + World.SectorOf(px, pz) + (far < World.BASE_R + 2 ? 0 : Data.NR)].Add(root * Matrix4x4.TRS(V(px, 0, pz), R.EulerXYZ(0, rnd(0, TAU), 0), Vector3.one * rnd(.6f, 1.4f))); i++;
        }
        for (int p = 0; p < parts.Length; p++) for (int s = 0; s < parts[p].Count; s += 1023) batches.Add((p, parts[p].GetRange(s, Mathf.Min(1023, parts[p].Count - s)).ToArray()));
    }
    public void SetSeason(int idx, Vector3 c)
    {
        winter = idx == 3;
        mat.SetColor("_Color", new Color(c.x == 0 ? 1 : c.x, c.y == 0 ? 1 : c.y, c.z == 0 ? 1 : c.z).gamma);
    }
    public void Draw()
    {
        if (!visible || winter) return;
        bool inBase = Game.realm == "base";
        // batches were cut in forest-sized sectors: the herb realm has wider ones
        int Sector(int i) { if (Game.realm != "herb") return i; var p = World.Polar((180 + 360f / Data.NR * i) * Mathf.Deg2Rad, 40); return World.SectorOf(p.x, p.y); }
        foreach (var (part, b) in batches)
            if (part == 0 || (inBase ? part <= Data.NR : Game.Open(Game.Off() + Sector((part - 1) % Data.NR)))) // nothing behind a rock wall
                Graphics.DrawMeshInstanced(mesh, 0, mat, b, b.Length, null, ShadowCastingMode.Off, true);
    }
}

// three.js Points as a mesh of camera-facing squares.
public class Points
{
    public readonly Vector3[] pos; readonly Vector3[] verts; readonly Mesh mesh; public readonly Material mat; public readonly Transform t;
    public Points(int n, Texture map, bool additive)
    {
        pos = new Vector3[n]; verts = new Vector3[n * 4];
        mesh = new Mesh(); mesh.vertices = verts;
        var uv = new Vector2[n * 4]; var ix = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            uv[i * 4] = V2(0, 0); uv[i * 4 + 1] = V2(1, 0); uv[i * 4 + 2] = V2(1, 1); uv[i * 4 + 3] = V2(0, 1);
            int o = i * 4; ix[i * 6] = o; ix[i * 6 + 1] = o + 1; ix[i * 6 + 2] = o + 2; ix[i * 6 + 3] = o; ix[i * 6 + 4] = o + 2; ix[i * 6 + 5] = o + 3;
        }
        mesh.uv = uv; mesh.triangles = ix; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        mat = new Material(M.Sh("TT/Points")); mat.SetTexture("_MainTex", map);
        mat.SetFloat("_Src", (float)BlendMode.SrcAlpha); mat.SetFloat("_Dst", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        var go = new GameObject("points"); go.transform.SetParent(Sc.Root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        t = go.transform;
    }
    static Vector2 V2(float a, float b) { return new Vector2(a, b); }
    public void Upload()
    {
        for (int i = 0; i < pos.Length; i++) { var p = pos[i]; verts[i * 4] = p; verts[i * 4 + 1] = p; verts[i * 4 + 2] = p; verts[i * 4 + 3] = p; }
        mesh.vertices = verts;
    }
}

// Seasonal weather (pollen, dust, leaves, snow) and the warm motes around the player.
public class Weather
{
    const int PN = 220; readonly Points pts, motes; readonly float[] ph = new float[PN];
    Data.Season s; const int MN = 110;
    // butterflies flutter around the hero in spring and summer
    const int BN = 9; readonly Spr[] fly = new Spr[BN]; readonly float[] fph = new float[BN]; readonly Vector3[] fpos = new Vector3[BN];
    // fireflies (summer and autumn) and a bird crossing the sky now and then
    const int FN = 36; readonly Points flies; readonly float[] fl = new float[FN];
    readonly Spr bird; readonly Texture2D bUp, bDn; float birdT = 12, birdU = -1; Vector3 birdA, birdB;
    public Weather()
    {
        var fp = new Painter(64, 64); fp.RadialRect(32, 32, 0, 32, 0, 0, 64, 64, new[] { 0f, .3f, 1f }, new[] { Painter.Hex("#fff"), Painter.Hex("#fff6"), Painter.Hex("#fff0") });
        flies = new Points(FN, Tex.Make(fp), true); flies.mat.SetColor("_Color", new Color(2.4f, 2.6f, .6f).gamma); flies.mat.SetFloat("_Size", .22f); flies.mat.SetFloat("_Fog", 1);
        for (int i = 0; i < FN; i++) { flies.pos[i] = V(rnd(-14, 14), rnd(.5f, 3.2f), rnd(-14, 14)); fl[i] = rnd(0, TAU); }
        bUp = BirdTex(true); bDn = BirdTex(false);
        bird = Spr.Make(bUp, false, true); bird.color = Painter.Hex("#2a2a30"); bird.size = 1.4f; bird.t.gameObject.SetActive(false);
        var bp = new Painter(64, 64); var wing = Painter.Hex("#ffffff");
        bp.Fill(new List<Vector2> { V2(32, 30), V2(6, 6), V2(2, 28), V2(14, 40), V2(32, 36) }, wing);
        bp.Fill(new List<Vector2> { V2(32, 30), V2(58, 6), V2(62, 28), V2(50, 40), V2(32, 36) }, wing);
        bp.Fill(new List<Vector2> { V2(32, 36), V2(12, 58), V2(22, 60), V2(32, 44) }, Painter.Hex("#e8e8e8"));
        bp.Fill(new List<Vector2> { V2(32, 36), V2(52, 58), V2(42, 60), V2(32, 44) }, Painter.Hex("#e8e8e8"));
        bp.Line(32, 22, 32, 52, 3, Painter.Hex("#2a1a10"));
        var bt = Tex.Make(bp); var bcol = new[] { 0xffa0c8, 0xffd23f, 0xa8d8ff, 0xffffff, 0xff9a4a };
        for (int i = 0; i < BN; i++)
        {
            fly[i] = Spr.Make(bt, false, true); fly[i].color = Painter.Hex(bcol[i % bcol.Length]); fly[i].size = .3f; fph[i] = rnd(0, TAU);
            fpos[i] = V(rnd(-9, 9), rnd(.8f, 2.6f), rnd(-9, 9)); fly[i].t.gameObject.SetActive(false);
        }
        pts = new Points(PN, Tex.dot, false);
        for (int i = 0; i < PN; i++) { pts.pos[i] = V(rnd(-20, 20), rnd(0, 14), rnd(-20, 20)); ph[i] = rnd(0, TAU); }
        pts.mat.SetFloat("_Opacity", .9f); pts.mat.SetFloat("_Size", .2f);
        // drifting pollen near the player: additive, bright
        var p = new Painter(64, 64); p.RadialRect(32, 32, 0, 32, 0, 0, 64, 64, new[] { 0f, 1f }, new[] { Painter.Hex("#fff"), Painter.Hex("#fff0") });
        motes = new Points(MN, Tex.Make(p), true);
        motes.mat.SetColor("_Color", new Color(2.2f, 1.6f, .8f).gamma); motes.mat.SetFloat("_Size", .06f); motes.mat.SetFloat("_Fog", 1);
        for (int i = 0; i < MN; i++) motes.pos[i] = V(rnd(-12, 12), rnd(.2f, 6), rnd(-12, 12));
    }
    public void Season(Data.Season S_)
    {
        s = S_;
        pts.mat.SetColor("_Color", new Color(((S_.part >> 16) & 255) / 255f, ((S_.part >> 8) & 255) / 255f, (S_.part & 255) / 255f).gamma);
        pts.mat.SetFloat("_Size", S_.psz);
    }
    public void Tick(float dt, bool on, Vector3 me)
    {
        float clock = Game.clock;
        pts.t.Vis(on);
        if (on && s != null)
        {
            for (int i = 0; i < PN; i++)
            {
                var p = pts.pos[i]; float x = p.x, y = p.y, z = p.z;
                y -= s.pv * dt; x += Mathf.Sin(clock * .9f + ph[i]) * s.sway * dt; z += Mathf.Cos(clock * .7f + ph[i] * 1.3f) * s.sway * dt;
                if (y < 0) y += 14; else if (y > 14) y -= 14;
                if (x - me.x > 20) x -= 40; else if (x - me.x < -20) x += 40;
                if (z - me.z > 20) z -= 40; else if (z - me.z < -20) z += 40;
                pts.pos[i] = V(x, y, z);
            }
            pts.Upload();
        }
        for (int i = 0; i < MN; i++)
        {
            var p = motes.pos[i];
            p.x = me.x + Mod(p.x - me.x + Mathf.Sin(clock * .4f + i) * dt * .3f + 36, 24) - 12;
            p.z = me.z + Mod(p.z - me.z + dt * .15f + 36, 24) - 12;
            p.y += Mathf.Sin(clock + i) * dt * .08f;
            motes.pos[i] = p;
        }
        motes.Upload(); SkyLife(dt, on, me);
        bool bf = on && s != null && (s.n == "Spring" || s.n == "Summer") && Game.realm != "mine";
        for (int i = 0; i < BN; i++)
        {
            var o = fly[i]; o.t.gameObject.SetActive(bf); if (!bf) continue;
            float ph0 = fph[i], sp = .55f + (i % 3) * .2f; var p = fpos[i];
            p.x += (Mathf.Cos(clock * .35f * sp + ph0) * 1.4f + Mathf.Sin(clock * 1.7f + ph0)) * dt * sp;
            p.z += (Mathf.Sin(clock * .3f * sp + ph0 * 1.7f) * 1.4f + Mathf.Cos(clock * 1.3f + ph0)) * dt * sp;
            p.y = Mathf.Clamp(p.y + Mathf.Sin(clock * 2.3f + ph0) * dt * .8f, .6f, 3f);
            p.x = me.x + Mod(p.x - me.x + 40, 20) - 10; p.z = me.z + Mod(p.z - me.z + 40, 20) - 10;
            fpos[i] = p; o.t.localPosition = p;
            o.size = .3f * (.45f + .55f * Mathf.Abs(Mathf.Sin(clock * 11 + ph0 * 3)));
        }
    }
    static float Mod(float a, float b) { return a - b * Mathf.Floor(a / b); }
    static Vector2 V2(float a, float b) { return new Vector2(a, b); }
    static Texture2D BirdTex(bool up)
    {
        var p = new Painter(64, 64); var c = Painter.Hex("#ffffff"); float y = up ? 14 : 46;
        p.Line(32, 32, 6, y, 5, c); p.Line(32, 32, 58, y, 5, c); p.Line(32, 32, 32, 38, 7, c);
        return Tex.Make(p);
    }
    void SkyLife(float dt, bool on, Vector3 me)
    {
        float clock = Game.clock; bool ff = on && s != null && (s.n == "Summer" || s.n == "Autumn") && Game.realm != "mine";
        flies.t.Vis(ff);
        if (ff)
        {
            flies.mat.SetFloat("_Opacity", .55f + .45f * Mathf.Sin(clock * 1.6f));
            for (int i = 0; i < FN; i++)
            {
                var p = flies.pos[i];
                p.x += Mathf.Sin(clock * .5f + fl[i]) * dt * .8f; p.z += Mathf.Cos(clock * .4f + fl[i] * 1.7f) * dt * .8f; p.y = Mathf.Clamp(p.y + Mathf.Sin(clock * .9f + fl[i]) * dt * .3f, .4f, 3.4f);
                p.x = me.x + Mod(p.x - me.x + 44, 28) - 14; p.z = me.z + Mod(p.z - me.z + 44, 28) - 14; flies.pos[i] = p;
            }
            flies.Upload();
        }
        bool bo = on && Game.realm != "mine";
        if (birdU < 0) { if (bo && (birdT -= dt) <= 0) { birdT = rnd(25, 50); birdU = 0; float a = rnd(0, TAU); birdA = V(me.x + Mathf.Cos(a) * 60, rnd(22, 34), me.z + Mathf.Sin(a) * 60); birdB = V(me.x - Mathf.Cos(a) * 60 + rnd(-20, 20), birdA.y + rnd(-4, 4), me.z - Mathf.Sin(a) * 60); Snd.Play("bird"); } else { bird.t.gameObject.SetActive(false); return; } }
        birdU += dt / 14; bird.t.gameObject.SetActive(true); bird.t.localPosition = Vector3.Lerp(birdA, birdB, birdU) + V(0, Mathf.Sin(birdU * 40) * .4f, 0);
        bird.SetMap(Mathf.Sin(clock * 9) > 0 ? bUp : bDn); if (birdU > .5f && birdU - dt / 14 <= .5f) Snd.Play("bird");
        if (birdU >= 1) birdU = -1;
    }
}

// Bloom, filmic tone curve, grade and vignette, as in the web game's render().
[RequireComponent(typeof(Camera))]
public class PostFX : MonoBehaviour
{
    Material m; public static RenderTexture source;
    void OnRenderImage(RenderTexture src0, RenderTexture dst)
    {
        var src = source != null ? source : src0;
        if (m == null) m = new Material(M.Sh("TT/Post"));
        int w = Mathf.Max(1, src.width >> 2), h = Mathf.Max(1, src.height >> 2);
        var a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf); var b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
        a.filterMode = b.filterMode = FilterMode.Bilinear;
        Graphics.Blit(src, a, m, 0);
        for (int k = 1; k <= 2; k++)
        {
            m.SetVector("_D", new Vector4(k / (float)w, 0)); Graphics.Blit(a, b, m, 1);
            m.SetVector("_D", new Vector4(0, k / (float)h)); Graphics.Blit(b, a, m, 1);
        }
        m.SetTexture("_Bloom", a);
        Graphics.Blit(src, dst, m, 2);
        RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b);
    }
}

// Screen-space ambient occlusion on the world camera: soft contact shadows in creases,
// under logs and roofs and between rocks. Runs before the hands are drawn, so they stay clean.
[RequireComponent(typeof(Camera))]
public class AmbientOcclusion : MonoBehaviour
{
    Material m;
    void OnEnable() { GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth; }
    [ImageEffectOpaque] // before glass, smoke and particles
    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (m == null) m = new Material(M.Sh("TT/Post"));
        int w = Mathf.Max(1, src.width >> 1), h = Mathf.Max(1, src.height >> 1);
        var a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf); var b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
        a.filterMode = b.filterMode = FilterMode.Bilinear;
        m.SetVector("_AO", new Vector4(.9f, 1.1f, 70, 0));
        Graphics.Blit(src, a, m, 3);
        m.SetVector("_D", new Vector4(1f / w, 0)); Graphics.Blit(a, b, m, 1);
        m.SetVector("_D", new Vector4(0, 1f / h)); Graphics.Blit(b, a, m, 1);
        m.SetTexture("_Bloom", a); Graphics.Blit(src, dst, m, 4);
        RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b);
    }
}
