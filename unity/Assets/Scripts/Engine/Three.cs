using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Small helpers that mirror the three.js calls the web game uses, so the world
// can be ported almost line by line. Every number stays in three.js
// coordinates; the whole world hangs under a root mirrored on Z (see Sc.Root),
// which turns three's right-handed space into what Unity draws.
public static class R
{
    public const float TAU = Mathf.PI * 2f;
    public static float rnd(float a, float b) { return a + UnityEngine.Random.value * (b - a); }
    public static float clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
    public static float ease(float k, float dt) { return 1f - Mathf.Exp(-k * dt); }
    public static float hypot(float a, float b) { return Mathf.Sqrt(a * a + b * b); }
    public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    // three.js colour from hex, in sRGB (Unity converts material colours itself)
    public static Color C(int hex) { return Painter.Hex(hex); }
    // three Euler "XYZ" in radians
    public static Quaternion EulerXYZ(float x, float y, float z)
    {
        return Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
    }
    public static Quaternion EulerYXZ(float x, float y, float z)
    {
        return Quaternion.AngleAxis(y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
    }
    public static Quaternion AxisAngle(Vector3 axis, float a) { return Quaternion.AngleAxis(a * Mathf.Rad2Deg, axis); }
    // from three space to Unity world space (outside the mirrored root)
    public static Vector3 W(Vector3 v) { return new Vector3(v.x, v.y, -v.z); }
    public static Quaternion W(Quaternion q) { return new Quaternion(-q.x, -q.y, q.z, q.w); }
}

// Geometry in three.js layout: same vertex order, uvs, normals and groups.
public partial class Geo
{
    public List<Vector3> pos = new List<Vector3>(), nrm = new List<Vector3>();
    public List<Vector2> uv = new List<Vector2>();
    public List<Color> col; // optional vertex colours
    public List<Vector4> uv2, uv3; // extra channels (grass wind)
    public List<int> idx; // null = not indexed
    public List<(int start, int count, int mat)> groups = new List<(int, int, int)>();
    Mesh cached;

    public int Count { get { return pos.Count; } }
    internal void AddV(float x, float y, float z, float nx, float ny, float nz, float u, float v) { pos.Add(new Vector3(x, y, z)); nrm.Add(new Vector3(nx, ny, nz)); uv.Add(new Vector2(u, v)); }

    public Geo Clone()
    {
        var g = new Geo { pos = new List<Vector3>(pos), nrm = new List<Vector3>(nrm), uv = new List<Vector2>(uv), groups = new List<(int, int, int)>(groups) };
        if (col != null) g.col = new List<Color>(col);
        if (idx != null) g.idx = new List<int>(idx);
        if (uv2 != null) g.uv2 = new List<Vector4>(uv2);
        if (uv3 != null) g.uv3 = new List<Vector4>(uv3);
        return g;
    }

    // ---------- transforms (return this, like three)
    public Geo Apply(Matrix4x4 m)
    {
        var nm = m.inverse.transpose;
        for (int i = 0; i < pos.Count; i++) { pos[i] = m.MultiplyPoint3x4(pos[i]); nrm[i] = nm.MultiplyVector(nrm[i]).normalized; }
        cached = null; return this;
    }
    public Geo Translate(float x, float y, float z) { for (int i = 0; i < pos.Count; i++) pos[i] += new Vector3(x, y, z); cached = null; return this; }
    public Geo RotateX(float a) { return Apply(Matrix4x4.Rotate(R.AxisAngle(Vector3.right, a))); }
    public Geo RotateY(float a) { return Apply(Matrix4x4.Rotate(R.AxisAngle(Vector3.up, a))); }
    public Geo RotateZ(float a) { return Apply(Matrix4x4.Rotate(R.AxisAngle(Vector3.forward, a))); }
    public Geo Scale(float x, float y, float z) { return Apply(Matrix4x4.Scale(new Vector3(x, y, z))); }

    public Geo NonIndexed()
    {
        if (idx == null) return Clone();
        var g = new Geo();
        foreach (var i in idx)
        {
            g.pos.Add(pos[i]); g.nrm.Add(nrm[i]); g.uv.Add(uv[i]);
            if (col != null) { if (g.col == null) g.col = new List<Color>(); g.col.Add(col[i]); }
        }
        return g;
    }
    public Geo ComputeNormals()
    {
        var n = new Vector3[pos.Count];
        int tri = idx != null ? idx.Count : pos.Count;
        for (int t = 0; t < tri; t += 3)
        {
            int a = idx != null ? idx[t] : t, b = idx != null ? idx[t + 1] : t + 1, c = idx != null ? idx[t + 2] : t + 2;
            var f = Vector3.Cross(pos[c] - pos[b], pos[a] - pos[b]);
            n[a] += f; n[b] += f; n[c] += f;
        }
        for (int i = 0; i < n.Length; i++) nrm[i] = n[i].normalized;
        cached = null; return this;
    }
    public Geo Flat() { var g = NonIndexed(); g.ComputeNormals(); return g; }

    public static Geo Merge(params Geo[] list)
    {
        var o = new Geo();
        foreach (var src in list)
        {
            var g = src.NonIndexed();
            o.pos.AddRange(g.pos); o.nrm.AddRange(g.nrm); o.uv.AddRange(g.uv);
        }
        return o;
    }
    public static Geo Merge(List<Geo> list) { return Merge(list.ToArray()); }

    // ---------- to Unity
    public Mesh Mesh()
    {
        if (cached != null) return cached;
        var m = new Mesh();
        if (pos.Count > 65000) m.indexFormat = IndexFormat.UInt32;
        m.SetVertices(pos); m.SetNormals(nrm); m.SetUVs(0, uv);
        if (col != null) m.SetColors(col);
        if (uv2 != null) m.SetUVs(1, uv2);
        if (uv3 != null) m.SetUVs(2, uv3);
        var ix = idx ?? Seq(pos.Count);
        if (groups.Count > 1)
        {
            int maxMat = 0; foreach (var gr in groups) maxMat = Math.Max(maxMat, gr.mat);
            m.subMeshCount = maxMat + 1;
            for (int s = 0; s <= maxMat; s++)
            {
                var l = new List<int>();
                foreach (var gr in groups) if (gr.mat == s) l.AddRange(ix.GetRange(gr.start, gr.count));
                m.SetTriangles(l, s);
            }
        }
        else m.SetTriangles(ix, 0);
        m.RecalculateBounds();
        try { m.RecalculateTangents(); } catch { }
        cached = m; return m;
    }
    static List<int> Seq(int n) { var l = new List<int>(n); for (int i = 0; i < n; i++) l.Add(i); return l; }

    // ---------- the three.js primitives (r128)
    public static Geo Box(float w, float h, float d)
    {
        var g = new Geo { idx = new List<int>() };
        int gs = 0;
        void Plane(int u, int v, int wa, float udir, float vdir, float width, float height, float depth, int mat)
        {
            int start = g.Count, n0 = g.idx.Count;
            for (int iy = 0; iy < 2; iy++) for (int ix = 0; ix < 2; ix++)
                {
                    float x = ix * width - width / 2, y = iy * height - height / 2;
                    var p = new float[3]; p[u] = x * udir; p[v] = y * vdir; p[wa] = depth / 2;
                    var n = new float[3]; n[wa] = depth > 0 ? 1 : -1;
                    g.AddV(p[0], p[1], p[2], n[0], n[1], n[2], ix, 1 - iy);
                }
            int a = start, b = start + 2, c = start + 3, dd = start + 1;
            g.idx.AddRange(new[] { a, b, dd, b, c, dd });
            g.groups.Add((n0, 6, mat)); gs++;
        }
        Plane(2, 1, 0, -1, -1, d, h, w, 0);
        Plane(2, 1, 0, 1, -1, d, h, -w, 1);
        Plane(0, 2, 1, 1, 1, w, d, h, 2);
        Plane(0, 2, 1, 1, -1, w, d, -h, 3);
        Plane(0, 1, 2, 1, -1, w, h, d, 4);
        Plane(0, 1, 2, -1, -1, w, h, -d, 5);
        return g;
    }

    public static Geo Cylinder(float rt, float rb, float h, int rs = 8, int hs = 1, bool open = false, float t0 = 0, float tl = R.TAU)
    {
        var g = new Geo { idx = new List<int>() };
        float hh = h / 2, slope = (rb - rt) / h;
        var grid = new List<int[]>();
        for (int y = 0; y <= hs; y++)
        {
            var row = new int[rs + 1]; float v = y / (float)hs, rad = v * (rb - rt) + rt;
            for (int x = 0; x <= rs; x++)
            {
                float u = x / (float)rs, th = u * tl + t0, s = Mathf.Sin(th), c = Mathf.Cos(th);
                var n = new Vector3(s, slope, c).normalized;
                row[x] = g.Count; g.AddV(rad * s, -v * h + hh, rad * c, n.x, n.y, n.z, u, 1 - v);
            }
            grid.Add(row);
        }
        for (int x = 0; x < rs; x++) for (int y = 0; y < hs; y++)
            {
                int a = grid[y][x], b = grid[y + 1][x], c = grid[y + 1][x + 1], d = grid[y][x + 1];
                g.idx.AddRange(new[] { a, b, d, b, c, d });
            }
        g.groups.Add((0, g.idx.Count, 0));
        void Cap(bool top)
        {
            int start = g.idx.Count; float rad = top ? rt : rb, sign = top ? 1 : -1;
            int cs = g.Count;
            for (int x = 1; x <= rs; x++) g.AddV(0, hh * sign, 0, 0, sign, 0, .5f, .5f);
            int ce = g.Count;
            for (int x = 0; x <= rs; x++)
            {
                float u = x / (float)rs, th = u * tl + t0, c = Mathf.Cos(th), s = Mathf.Sin(th);
                g.AddV(rad * s, hh * sign, rad * c, 0, sign, 0, c * .5f + .5f, s * .5f * sign + .5f);
            }
            for (int x = 0; x < rs; x++)
            {
                int c = cs + x, i = ce + x;
                if (top) g.idx.AddRange(new[] { i, i + 1, c }); else g.idx.AddRange(new[] { i + 1, i, c });
            }
            g.groups.Add((start, g.idx.Count - start, top ? 1 : 2));
        }
        if (!open) { if (rt > 0) Cap(true); if (rb > 0) Cap(false); }
        return g;
    }
    public static Geo Cone(float r, float h, int rs = 8) { return Cylinder(0, r, h, rs); }

    public static Geo Sphere(float r, int ws = 8, int hs = 6, float p0 = 0, float pl = R.TAU, float t0 = 0, float tl = Mathf.PI)
    {
        ws = Math.Max(3, ws); hs = Math.Max(2, hs);
        var g = new Geo { idx = new List<int>() };
        float tEnd = Mathf.Min(t0 + tl, Mathf.PI);
        var grid = new List<int[]>();
        for (int iy = 0; iy <= hs; iy++)
        {
            var row = new int[ws + 1]; float v = iy / (float)hs, uo = 0;
            if (iy == 0 && t0 == 0) uo = .5f / ws; else if (iy == hs && Mathf.Approximately(tEnd, Mathf.PI)) uo = -.5f / ws;
            for (int ix = 0; ix <= ws; ix++)
            {
                float u = ix / (float)ws;
                float x = -r * Mathf.Cos(p0 + u * pl) * Mathf.Sin(t0 + v * tl), y = r * Mathf.Cos(t0 + v * tl), z = r * Mathf.Sin(p0 + u * pl) * Mathf.Sin(t0 + v * tl);
                var n = new Vector3(x, y, z).normalized;
                row[ix] = g.Count; g.AddV(x, y, z, n.x, n.y, n.z, u + uo, 1 - v);
            }
            grid.Add(row);
        }
        for (int iy = 0; iy < hs; iy++) for (int ix = 0; ix < ws; ix++)
            {
                int a = grid[iy][ix + 1], b = grid[iy][ix], c = grid[iy + 1][ix], d = grid[iy + 1][ix + 1];
                if (iy != 0 || t0 > 0) g.idx.AddRange(new[] { a, b, d });
                if (iy != hs - 1 || tEnd < Mathf.PI) g.idx.AddRange(new[] { b, c, d });
            }
        return g;
    }

    public static Geo Plane(float w, float h, int ws = 1, int hs = 1)
    {
        var g = new Geo { idx = new List<int>() };
        for (int iy = 0; iy <= hs; iy++) for (int ix = 0; ix <= ws; ix++)
                g.AddV(ix * w / ws - w / 2, -(iy * h / hs - h / 2), 0, 0, 0, 1, ix / (float)ws, 1 - iy / (float)hs);
        for (int iy = 0; iy < hs; iy++) for (int ix = 0; ix < ws; ix++)
            {
                int a = ix + (ws + 1) * iy, b = ix + (ws + 1) * (iy + 1), c = ix + 1 + (ws + 1) * (iy + 1), d = ix + 1 + (ws + 1) * iy;
                g.idx.AddRange(new[] { a, b, d, b, c, d });
            }
        return g;
    }

    public static Geo Circle(float r, int segs = 8, float t0 = 0, float tl = R.TAU)
    {
        var g = new Geo { idx = new List<int>() };
        g.AddV(0, 0, 0, 0, 0, 1, .5f, .5f);
        for (int s = 0; s <= segs; s++)
        {
            float a = t0 + s / (float)segs * tl, x = r * Mathf.Cos(a), y = r * Mathf.Sin(a);
            g.AddV(x, y, 0, 0, 0, 1, (x / r + 1) / 2, (y / r + 1) / 2);
        }
        for (int i = 1; i <= segs; i++) g.idx.AddRange(new[] { i, i + 1, 0 });
        return g;
    }

    public static Geo Ring(float inner, float outer, int ts = 8, int ps = 1, float t0 = 0, float tl = R.TAU)
    {
        var g = new Geo { idx = new List<int>() };
        float rad = inner, step = (outer - inner) / ps;
        for (int j = 0; j <= ps; j++)
        {
            for (int i = 0; i <= ts; i++)
            {
                float a = t0 + i / (float)ts * tl, x = rad * Mathf.Cos(a), y = rad * Mathf.Sin(a);
                g.AddV(x, y, 0, 0, 0, 1, (x / outer + 1) / 2, (y / outer + 1) / 2);
            }
            rad += step;
        }
        for (int j = 0; j < ps; j++)
        {
            int lvl = j * (ts + 1);
            for (int i = 0; i < ts; i++)
            {
                int s = i + lvl, a = s, b = s + ts + 1, c = s + ts + 2, d = s + 1;
                g.idx.AddRange(new[] { a, b, d, b, c, d });
            }
        }
        return g;
    }

    public static Geo Lathe(Vector2[] pts, int segs = 12)
    {
        var g = new Geo { idx = new List<int>() };
        for (int i = 0; i <= segs; i++)
        {
            float phi = i / (float)segs * R.TAU, s = Mathf.Sin(phi), c = Mathf.Cos(phi);
            for (int j = 0; j < pts.Length; j++) g.AddV(pts[j].x * s, pts[j].y, pts[j].x * c, 0, 0, 0, i / (float)segs, j / (float)(pts.Length - 1));
        }
        for (int i = 0; i < segs; i++) for (int j = 0; j < pts.Length - 1; j++)
            {
                int bs = j + i * pts.Length, a = bs, b = bs + pts.Length, c = bs + pts.Length + 1, d = bs + 1;
                g.idx.AddRange(new[] { a, b, d, b, c, d });
            }
        g.ComputeNormals();
        // close the seam
        int lastRow = segs * pts.Length;
        for (int j = 0; j < pts.Length; j++) { var n = (g.nrm[j] + g.nrm[lastRow + j]).normalized; g.nrm[j] = n; g.nrm[lastRow + j] = n; }
        return g;
    }

    public static Geo Torus(float r, float tube, int rad, int tub, float arc = R.TAU)
    {
        var g = new Geo { idx = new List<int>() };
        for (int j = 0; j <= rad; j++) for (int i = 0; i <= tub; i++)
            {
                float u = i / (float)tub * arc, v = j / (float)rad * R.TAU;
                var p = new Vector3((r + tube * Mathf.Cos(v)) * Mathf.Cos(u), (r + tube * Mathf.Cos(v)) * Mathf.Sin(u), tube * Mathf.Sin(v));
                var n = (p - new Vector3(r * Mathf.Cos(u), r * Mathf.Sin(u), 0)).normalized;
                g.AddV(p.x, p.y, p.z, n.x, n.y, n.z, i / (float)tub, j / (float)rad);
            }
        for (int j = 1; j <= rad; j++) for (int i = 1; i <= tub; i++)
            {
                int a = (tub + 1) * j + i - 1, b = (tub + 1) * (j - 1) + i - 1, c = (tub + 1) * (j - 1) + i, d = (tub + 1) * j + i;
                g.idx.AddRange(new[] { a, b, d, b, c, d });
            }
        return g;
    }

    static Geo Poly(float[] v, int[] ix, float r)
    {
        var g = new Geo();
        for (int i = 0; i < ix.Length; i++)
        {
            var p = new Vector3(v[ix[i] * 3], v[ix[i] * 3 + 1], v[ix[i] * 3 + 2]).normalized * r;
            float u = Mathf.Atan2(p.z, -p.x) / R.TAU + .5f, w = Mathf.Atan2(-p.y, Mathf.Sqrt(p.x * p.x + p.z * p.z)) / Mathf.PI + .5f;
            g.AddV(p.x, p.y, p.z, 0, 0, 0, u, w);
        }
        g.ComputeNormals();
        return g;
    }
    public static Geo Dodecahedron(float r)
    {
        float t = (1 + Mathf.Sqrt(5)) / 2, q = 1 / t;
        var v = new float[] { -1, -1, -1, -1, -1, 1, -1, 1, -1, -1, 1, 1, 1, -1, -1, 1, -1, 1, 1, 1, -1, 1, 1, 1, 0, -q, -t, 0, -q, t, 0, q, -t, 0, q, t, -q, -t, 0, -q, t, 0, q, -t, 0, q, t, 0, -t, 0, -q, t, 0, -q, -t, 0, q, t, 0, q };
        var ix = new[] { 3, 11, 7, 3, 7, 15, 3, 15, 13, 7, 19, 17, 7, 17, 6, 7, 6, 15, 17, 4, 8, 17, 8, 10, 17, 10, 6, 8, 0, 16, 8, 16, 2, 8, 2, 10, 0, 12, 1, 0, 1, 18, 0, 18, 16, 6, 10, 2, 6, 2, 13, 6, 13, 15, 2, 16, 18, 2, 18, 3, 2, 3, 13, 18, 1, 9, 18, 9, 11, 18, 11, 3, 4, 14, 12, 4, 12, 0, 4, 0, 8, 11, 9, 5, 11, 5, 19, 11, 19, 7, 19, 5, 14, 19, 14, 4, 19, 4, 17, 1, 12, 14, 1, 14, 5, 1, 5, 9 };
        return Poly(v, ix, r);
    }
    public static Geo Icosahedron(float r)
    {
        float t = (1 + Mathf.Sqrt(5)) / 2;
        var v = new float[] { -1, t, 0, 1, t, 0, -1, -t, 0, 1, -t, 0, 0, -1, t, 0, 1, t, 0, -1, -t, 0, 1, -t, t, 0, -1, t, 0, 1, -t, 0, -1, -t, 0, 1 };
        var ix = new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        return Poly(v, ix, r);
    }
    public static Geo Octahedron(float r)
    {
        var v = new float[] { 1, 0, 0, -1, 0, 0, 0, 1, 0, 0, -1, 0, 0, 0, 1, 0, 0, -1 };
        var ix = new[] { 0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2, 1, 2, 5, 1, 5, 3, 1, 3, 4, 1, 4, 2 };
        return Poly(v, ix, r);
    }
}

// Materials that behave like three's MeshStandardMaterial and friends.
public static class M
{
    static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
    public static Shader Sh(string name)
    {
        Shader s;
        if (shaders.TryGetValue(name, out s) && s != null) return s;
        s = Resources.Load<Shader>("Shaders/" + name.Replace("TT/", ""));
        if (s == null) s = Shader.Find(name);
        if (s == null) Debug.LogError("Missing shader " + name);
        shaders[name] = s; return s;
    }
    public static readonly Dictionary<Texture, Vector2> Rep = new Dictionary<Texture, Vector2>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetThreeCache() { Rep.Clear(); } // a second Play without a domain reload must not reuse destroyed materials (they draw pink)

    public static Material Std(int color = 0xffffff, Texture map = null, Texture normal = null, float rough = .95f, float metal = 0, int emissive = 0, Texture emissiveMap = null,
        float emissiveIntensity = 1, float alphaTest = 0, bool doubleSide = false, bool vcol = false, bool transparent = false, float opacity = 1, Texture alphaMap = null,
        float offset = 0, bool wind = false, bool depthWrite = true)
    {
        var m = new Material(Sh(transparent ? "TT/Fade" : "TT/Std"));
        m.SetColor("_Color", new Color(R.C(color).r, R.C(color).g, R.C(color).b, opacity));
        if (map != null)
        {
            m.SetTexture("_MainTex", map);
            Vector2 rp; if (Rep.TryGetValue(map, out rp)) m.SetTextureScale("_MainTex", rp);
        }
        if (normal != null) m.SetTexture("_BumpMap", normal);
        m.SetFloat("_Glossiness", Mathf.Clamp01(1 - rough));
        m.SetFloat("_Metallic", metal);
        m.SetColor("_EmissionColor", R.C(emissive) * emissiveIntensity);
        if (emissiveMap != null) m.SetTexture("_EmissionMap", emissiveMap);
        m.SetFloat("_Cutoff", alphaTest);
        m.SetFloat("_Cull", doubleSide ? 0 : 2);
        m.SetFloat("_VCol", vcol ? 1 : 0);
        m.SetFloat("_Wind", wind ? 1 : 0);
        m.SetFloat("_OffF", offset); m.SetFloat("_OffU", offset);
        if (alphaMap != null) m.SetTexture("_AlphaMap", alphaMap);
        if (transparent && depthWrite) m.SetFloat("_ZWrite", 1);
        m.enableInstancing = !transparent; // repeated plants, posts and rocks are drawn together
        return m;
    }
    public static Material Basic(Color c, bool transparent = false, bool additive = false, bool doubleSide = false, Texture map = null, bool fog = true, bool depthWrite = true)
    {
        var m = new Material(Sh("TT/Basic"));
        m.SetColor("_Color", c);
        if (map != null) m.SetTexture("_MainTex", map);
        m.SetFloat("_Cull", doubleSide ? 0 : 2);
        m.SetFloat("_Src", (float)(transparent || additive ? BlendMode.SrcAlpha : BlendMode.One));
        m.SetFloat("_Dst", (float)(additive ? BlendMode.One : transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
        m.SetFloat("_ZWrite", depthWrite && !transparent && !additive ? 1 : 0);
        m.SetFloat("_Fog", fog ? 1 : 0);
        m.renderQueue = transparent || additive ? 3000 : 2000;
        return m;
    }
}

// Scene helpers: mesh, box, cyl, ball and group, with the web game's argument order.
public static class Sc
{
    public static Transform Root;
    public static Transform Mesh(Geo g, Material mat, Transform parent = null, bool cast = true) { return Mesh(g, new[] { mat }, parent, cast); }
    public static Transform Mesh(Geo g, Material[] mats, Transform parent = null, bool cast = true)
    {
        var go = new GameObject("m");
        go.transform.SetParent(parent ?? Root, false);
        go.AddComponent<MeshFilter>().sharedMesh = g.Mesh();
        var r = go.AddComponent<MeshRenderer>();
        var mesh = g.Mesh();
        if (mats.Length >= mesh.subMeshCount) r.sharedMaterials = mats;
        else { var l = new Material[mesh.subMeshCount]; for (int i = 0; i < l.Length; i++) l[i] = mats[Math.Min(i, mats.Length - 1)]; r.sharedMaterials = l; }
        r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
        r.receiveShadows = true;
        return go.transform;
    }
    public static Transform Group(float x = 0, float y = 0, float z = 0, Transform parent = null)
    {
        var go = new GameObject("g"); go.transform.SetParent(parent ?? Root, false); go.transform.localPosition = new Vector3(x, y, z); return go.transform;
    }
    public static Transform Box(float w, float h, float d, Material m, float x, float y, float z, Transform parent = null) { var o = Mesh(Geo.Box(w, h, d), m, parent); o.localPosition = new Vector3(x, y, z); return o; }
    public static Transform Box(float w, float h, float d, Material[] m, float x, float y, float z, Transform parent = null) { var o = Mesh(Geo.Box(w, h, d), m, parent); o.localPosition = new Vector3(x, y, z); return o; }
    public static Transform Cyl(float r1, float r2, float h, Material m, float x, float y, float z, Transform parent = null, int seg = 14) { var o = Mesh(Geo.Cylinder(r1, r2, h, seg), m, parent); o.localPosition = new Vector3(x, y, z); return o; }
    public static Transform Ball(float r, Material m, float x, float y, float z, Transform parent = null, float sx = 1, float sy = 1, float sz = 1) { var o = Mesh(Geo.Sphere(r, 18, 14), m, parent); o.localPosition = new Vector3(x, y, z); o.localScale = new Vector3(sx, sy, sz); return o; }

    // three-style rotation setters
    public static Transform Rot(this Transform t, float x, float y, float z) { t.localRotation = R.EulerXYZ(x, y, z); return t; }
    public static Transform RotY(this Transform t, float y) { t.localRotation = R.EulerXYZ(0, y, 0); return t; }
    public static Transform At(this Transform t, float x, float y, float z) { t.localPosition = new Vector3(x, y, z); return t; }
    public static Transform Sc3(this Transform t, float x, float y, float z) { t.localScale = new Vector3(x, y, z); return t; }
    public static Transform Sc1(this Transform t, float s) { t.localScale = new Vector3(s, s, s); return t; }
    public static void Vis(this Transform t, bool v) { if (t.gameObject.activeSelf != v) t.gameObject.SetActive(v); }
    public static void Vis(this List<Transform> l, bool v) { foreach (var t in l) t.Vis(v); }
}
