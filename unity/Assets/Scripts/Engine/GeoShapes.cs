using System.Collections.Generic;
using UnityEngine;

// 2D shapes, extrusions, tubes and the tetrahedron (three.js r128 behaviour).
public class Shape2
{
    public readonly List<Vector2> pts = new List<Vector2>();
    public Shape2 MoveTo(float x, float y) { pts.Add(new Vector2(x, y)); return this; }
    public Shape2 LineTo(float x, float y) { pts.Add(new Vector2(x, y)); return this; }
    public Shape2 QuadTo(float cx, float cy, float x, float y, int seg = 12)
    {
        var s = pts[pts.Count - 1]; var c = new Vector2(cx, cy); var e = new Vector2(x, y);
        for (int i = 1; i <= seg; i++) { float t = i / (float)seg, u = 1 - t; pts.Add(u * u * s + 2 * u * t * c + t * t * e); }
        return this;
    }
    public List<Vector2> Points()
    {
        var l = new List<Vector2>(pts);
        if (l.Count > 1 && (l[0] - l[l.Count - 1]).sqrMagnitude < 1e-10f) l.RemoveAt(l.Count - 1);
        return l;
    }
    public static float Area(List<Vector2> c) { float a = 0; for (int p = c.Count - 1, q = 0; q < c.Count; p = q++) a += c[p].x * c[q].y - c[q].x * c[p].y; return a * .5f; }
    // ear clipping; returns triangles wound counter-clockwise
    public static List<int> Triangulate(List<Vector2> c)
    {
        var res = new List<int>(); int n = c.Count; if (n < 3) return res;
        var V = new List<int>(); bool ccw = Area(c) > 0;
        for (int i = 0; i < n; i++) V.Add(ccw ? i : n - 1 - i);
        int guard = 0;
        while (V.Count > 2 && guard++ < 10000)
        {
            bool cut = false;
            for (int i = 0; i < V.Count; i++)
            {
                int a = V[(i + V.Count - 1) % V.Count], b = V[i], d = V[(i + 1) % V.Count];
                Vector2 A = c[a], B = c[b], D = c[d];
                if ((B.x - A.x) * (D.y - A.y) - (B.y - A.y) * (D.x - A.x) <= 1e-12f) continue;
                bool inside = false;
                foreach (var p in V) { if (p == a || p == b || p == d) continue; if (In(c[p], A, B, D)) { inside = true; break; } }
                if (inside) continue;
                res.Add(a); res.Add(b); res.Add(d); V.RemoveAt(i); cut = true; break;
            }
            if (!cut) { // degenerate leftovers: fan them
                for (int i = 1; i + 1 < V.Count; i++) { res.Add(V[0]); res.Add(V[i]); res.Add(V[i + 1]); }
                break;
            }
        }
        return res;
    }
    static bool In(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x), d2 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x), d3 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
        return d1 >= 0 && d2 >= 0 && d3 >= 0;
    }
}

public partial class Geo
{
    // flat shape in the xy plane facing +z
    public static Geo ShapeGeo(Shape2 s)
    {
        var c = s.Points(); var g = new Geo { idx = new List<int>() };
        foreach (var p in c) g.AddV(p.x, p.y, 0, 0, 0, 1, p.x, p.y);
        g.idx.AddRange(Shape2.Triangulate(c));
        return g;
    }

    public static Geo Extrude(Shape2 s, float depth, float bevelSize, float bevelThickness, int bevelSegments)
    {
        var c = s.Points(); if (Shape2.Area(c) > 0) c.Reverse(); // three wants clockwise
        int n = c.Count;
        var mv = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 p = c[i], pv = c[(i + n - 1) % n], nx = c[(i + 1) % n];
            Vector2 e1 = (p - pv).normalized, e2 = (nx - p).normalized;
            var n1 = new Vector2(-e1.y, e1.x); var n2 = new Vector2(-e2.y, e2.x); // outward for clockwise
            var b = (n1 + n2); b = b.sqrMagnitude < 1e-8f ? n1 : b.normalized; float dd = Vector2.Dot(b, n1);
            mv[i] = b / Mathf.Max(.2f, dd);
        }
        var layers = new List<(float z, float bs)>();
        for (int b = 0; b < bevelSegments; b++) { float t = b / (float)bevelSegments; layers.Add((-bevelThickness * Mathf.Cos(t * Mathf.PI / 2), bevelSize * Mathf.Sin(t * Mathf.PI / 2))); }
        layers.Add((0, bevelSize)); layers.Add((depth, bevelSize));
        for (int b = bevelSegments - 1; b >= 0; b--) { float t = b / (float)bevelSegments; layers.Add((depth + bevelThickness * Mathf.Cos(t * Mathf.PI / 2), bevelSize * Mathf.Sin(t * Mathf.PI / 2))); }
        var vs = new List<Vector3>();
        foreach (var L in layers) for (int i = 0; i < n; i++) { var p = c[i] + mv[i] * L.bs; vs.Add(new Vector3(p.x, p.y, L.z)); }
        var g = new Geo();
        void Tri(int a, int b, int d) { foreach (var k in new[] { a, b, d }) g.AddV(vs[k].x, vs[k].y, vs[k].z, 0, 0, 0, vs[k].x, vs[k].y); }
        var faces = Shape2.Triangulate(c); // ccw triangles
        int last = (layers.Count - 1) * n;
        for (int i = 0; i < faces.Count; i += 3) Tri(faces[i + 2], faces[i + 1], faces[i]);            // front lid faces -z
        for (int i = 0; i < faces.Count; i += 3) Tri(faces[i] + last, faces[i + 1] + last, faces[i + 2] + last); // back lid faces +z
        for (int i = n - 1; i >= 0; i--)
        {
            int j = i, k = i - 1 < 0 ? n - 1 : i - 1;
            for (int sl = 0; sl < layers.Count - 1; sl++)
            {
                int a = j + n * sl, b = k + n * sl, cc = k + n * (sl + 1), d = j + n * (sl + 1);
                Tri(a, b, d); Tri(b, cc, d);
            }
        }
        return g.ComputeNormals();
    }

    public static Geo Tetrahedron(float r)
    {
        var v = new[] { new Vector3(1, 1, 1), new Vector3(-1, -1, 1), new Vector3(-1, 1, -1), new Vector3(1, -1, -1) };
        var ix = new[] { 2, 1, 0, 0, 3, 2, 1, 3, 0, 2, 3, 1 };
        var g = new Geo();
        foreach (var i in ix) { var p = v[i].normalized * r; g.AddV(p.x, p.y, p.z, 0, 0, 0, 0, 0); }
        return g.ComputeNormals();
    }

    public static Geo Tube(CatmullRom curve, int tub, float r, int rad)
    {
        var g = new Geo { idx = new List<int>() };
        var T = new Vector3[tub + 1]; var N = new Vector3[tub + 1]; var B = new Vector3[tub + 1];
        for (int i = 0; i <= tub; i++) T[i] = curve.TangentAt(i / (float)tub);
        // three's computeFrenetFrames: start normal along the smallest tangent axis, then parallel transport
        float mn = float.MaxValue; var t0 = T[0]; Vector3 nrm = Vector3.zero;
        float tx = Mathf.Abs(t0.x), ty = Mathf.Abs(t0.y), tz = Mathf.Abs(t0.z);
        if (tx <= mn) { mn = tx; nrm = Vector3.right; }
        if (ty <= mn) { mn = ty; nrm = Vector3.up; }
        if (tz <= mn) { nrm = Vector3.forward; }
        var vec = Vector3.Cross(t0, nrm).normalized;
        N[0] = Vector3.Cross(t0, vec); B[0] = Vector3.Cross(t0, N[0]);
        for (int i = 1; i <= tub; i++)
        {
            N[i] = N[i - 1]; B[i] = B[i - 1];
            var v2 = Vector3.Cross(T[i - 1], T[i]);
            if (v2.magnitude > float.Epsilon)
            {
                v2.Normalize(); float th = Mathf.Acos(Mathf.Clamp(Vector3.Dot(T[i - 1], T[i]), -1, 1));
                N[i] = Quaternion.AngleAxis(th * Mathf.Rad2Deg, v2) * N[i];
            }
            B[i] = Vector3.Cross(T[i], N[i]);
        }
        for (int i = 0; i <= tub; i++)
        {
            var P = curve.PointAt(i / (float)tub);
            for (int j = 0; j <= rad; j++)
            {
                float v = j / (float)rad * R.TAU, sn = Mathf.Sin(v), cs = -Mathf.Cos(v);
                var nn = (cs * N[i] + sn * B[i]).normalized; var p = P + r * nn;
                g.AddV(p.x, p.y, p.z, nn.x, nn.y, nn.z, i / (float)tub, j / (float)rad);
            }
        }
        for (int j = 1; j <= tub; j++) for (int i = 1; i <= rad; i++)
            {
                int a = (rad + 1) * (j - 1) + (i - 1), b = (rad + 1) * j + (i - 1), c = (rad + 1) * j + i, d = (rad + 1) * (j - 1) + i;
                g.idx.AddRange(new[] { a, b, d, b, c, d });
            }
        return g;
    }
}

// three.js CatmullRomCurve3 (centripetal, open) with arc-length sampling.
public class CatmullRom
{
    readonly Vector3[] p; readonly float[] lens;
    public CatmullRom(params Vector3[] pts)
    {
        p = pts; lens = new float[201]; var prev = Point(0);
        for (int i = 1; i <= 200; i++) { var q = Point(i / 200f); lens[i] = lens[i - 1] + (q - prev).magnitude; prev = q; }
    }
    public Vector3 Point(float t)
    {
        int l = p.Length; float pt = (l - 1) * t; int i = Mathf.FloorToInt(pt); float w = pt - i;
        if (i >= l - 1) { i = l - 2; w = 1; }
        Vector3 p0 = i > 0 ? p[i - 1] : 2 * p[0] - p[1], p1 = p[i], p2 = p[i + 1], p3 = i + 2 < l ? p[i + 2] : 2 * p[l - 1] - p[l - 2];
        float d01 = Mathf.Pow((p0 - p1).sqrMagnitude, .25f), d12 = Mathf.Pow((p1 - p2).sqrMagnitude, .25f), d23 = Mathf.Pow((p2 - p3).sqrMagnitude, .25f);
        if (d12 < 1e-4f) d12 = 1; if (d01 < 1e-4f) d01 = d12; if (d23 < 1e-4f) d23 = d12;
        var r = new Vector3();
        for (int k = 0; k < 3; k++)
        {
            float x0 = p0[k], x1 = p1[k], x2 = p2[k], x3 = p3[k];
            float t1 = (x1 - x0) / d01 - (x2 - x0) / (d01 + d12) + (x2 - x1) / d12, t2 = (x2 - x1) / d12 - (x3 - x1) / (d12 + d23) + (x3 - x2) / d23;
            t1 *= d12; t2 *= d12;
            float c0 = x1, c1 = t1, c2 = -3 * x1 + 3 * x2 - 2 * t1 - t2, c3 = 2 * x1 - 2 * x2 + t1 + t2;
            r[k] = c0 + c1 * w + c2 * w * w + c3 * w * w * w;
        }
        return r;
    }
    float U(float u)
    {
        float target = u * lens[200]; int lo = 0, hi = 200;
        while (lo < hi - 1) { int m = (lo + hi) / 2; if (lens[m] < target) lo = m; else hi = m; }
        float seg = lens[hi] - lens[lo]; return (lo + (seg > 0 ? (target - lens[lo]) / seg : 0)) / 200f;
    }
    public Vector3 PointAt(float u) { return Point(U(u)); }
    public Vector3 TangentAt(float u) { float t = U(u), a = Mathf.Max(0, t - .0001f), b = Mathf.Min(1, t + .0001f); return (Point(b) - Point(a)).normalized; }
}
