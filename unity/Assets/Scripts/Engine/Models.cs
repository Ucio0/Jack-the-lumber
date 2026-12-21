using System.Collections.Generic;
using UnityEngine;

// Free CC0 3D models from Poly Haven, fetched by Editor/FreeAssets into Resources/Models/<id>/.
// Rocks are scanned at very high detail, so they are rebuilt here as light meshes (about 1-2k triangles)
// that fit the game's rock box; props are used as they come. Anything missing returns null and the
// game keeps its own shapes.
public static class Models
{
    public static readonly string[] ROCKS = { "boulder_01", "rock_07", "rock_09", "stone_01", "namaqualand_boulder_02", "namaqualand_boulder_03" };

    static GameObject Load(string id) { return Resources.Load<GameObject>("Models/" + id + "/" + id + "_1k"); }

    static readonly Dictionary<string, Mesh> rockCache = new Dictionary<string, Mesh>();
    static List<Mesh> rocks;
    // every rock model that is there, as light meshes inside [-.8, .8] on each axis (the size of the game's own rocks)
    public static List<Mesh> Rocks()
    {
        if (rocks != null) return rocks;
        rocks = new List<Mesh>();
        foreach (var id in ROCKS) { var m = Rock(id); if (m != null) rocks.Add(m); }
        return rocks;
    }
    public static Mesh Rock(string id)
    {
        if (rockCache.TryGetValue(id, out var c)) return c;
        Mesh res = null; var go = Load(id);
        if (go != null) try { res = Simplify(go, 16, .8f); } catch (System.Exception e) { Debug.LogWarning("Timber trail: rock model " + id + " skipped: " + e.Message); }
        rockCache[id] = res; return res;
    }

    // Vertex clustering: snap every vertex to an n*n*n grid over the model and keep one vertex per cell.
    // UVs are wrapped around the rock (the tiling stone texture is used), colours are white for the vein tint.
    public static Mesh Simplify(GameObject go, int n, float half)
    {
        var pos = new List<Vector3>(); var tri = new List<int>(); var root = go.transform.worldToLocalMatrix;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
            var mx = root * mf.transform.localToWorldMatrix; int b0 = pos.Count;
            foreach (var v in m.vertices) pos.Add(mx.MultiplyPoint3x4(v));
            for (int s = 0; s < m.subMeshCount; s++) foreach (var i in m.GetTriangles(s)) tri.Add(b0 + i);
        }
        if (pos.Count == 0) return null;
        var bb = new Bounds(pos[0], Vector3.zero); foreach (var p in pos) bb.Encapsulate(p);
        var ext = Vector3.Max(bb.extents, Vector3.one * 1e-4f);
        var cellOf = new int[pos.Count]; var cells = new Dictionary<int, int>(); var sum = new List<Vector3>(); var cnt = new List<int>();
        for (int i = 0; i < pos.Count; i++)
        {
            var q = (pos[i] - bb.min); int x = Mathf.Min(n - 1, (int)(q.x / (2 * ext.x) * n)), y = Mathf.Min(n - 1, (int)(q.y / (2 * ext.y) * n)), z = Mathf.Min(n - 1, (int)(q.z / (2 * ext.z) * n));
            int key = (x * n + y) * n + z;
            if (!cells.TryGetValue(key, out var k)) { k = sum.Count; cells[key] = k; sum.Add(Vector3.zero); cnt.Add(0); }
            sum[k] += pos[i]; cnt[k]++; cellOf[i] = k;
        }
        // centred and stretched to fill the box, like the procedural rock it replaces
        var vs = new List<Vector3>(); for (int k = 0; k < sum.Count; k++) { var p = sum[k] / cnt[k] - bb.center; vs.Add(new Vector3(p.x / ext.x, p.y / ext.y, p.z / ext.z) * half); }
        var uv = new List<Vector2>(); foreach (var p in vs) uv.Add(new Vector2(Mathf.Atan2(p.z, p.x) / (2 * Mathf.PI) + .5f, p.y / (2 * half) + .5f));
        var outT = new List<int>(); var seen = new HashSet<long>(); var wrap = new Dictionary<int, int>();
        for (int t = 0; t + 2 < tri.Count; t += 3)
        {
            int a = cellOf[tri[t]], b = cellOf[tri[t + 1]], c = cellOf[tri[t + 2]];
            if (a == b || b == c || a == c) continue;
            int lo = Mathf.Min(a, Mathf.Min(b, c)), hi = Mathf.Max(a, Mathf.Max(b, c)), mid = a + b + c - lo - hi;
            if (!seen.Add(((long)lo * sum.Count + mid) * sum.Count + hi)) continue;
            // triangles across the texture seam get copies of their low-u corners shifted by one
            float u0 = uv[a].x, u1 = uv[b].x, u2 = uv[c].x;
            if (Mathf.Max(u0, Mathf.Max(u1, u2)) - Mathf.Min(u0, Mathf.Min(u1, u2)) > .5f)
            {
                int W(int i) { if (uv[i].x >= .5f) return i; if (!wrap.TryGetValue(i, out var j)) { j = vs.Count; vs.Add(vs[i]); uv.Add(uv[i] + Vector2.right); wrap[i] = j; } return j; }
                a = W(a); b = W(b); c = W(c);
            }
            outT.Add(a); outT.Add(b); outT.Add(c);
        }
        var mesh = new Mesh { indexFormat = vs.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(vs); mesh.SetUVs(0, uv); mesh.SetTriangles(outT, 0);
        var col = new Color[vs.Count]; for (int i = 0; i < col.Length; i++) col[i] = Color.white; mesh.colors = col;
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        return mesh;
    }

    // A prop as imported (its own materials and textures), scaled so its height is h and its feet are at y = 0.
    public static Transform Prop(string id, float h, Transform parent = null)
    {
        var go = Load(id); if (go == null) return null;
        var g = Sc.Group(0, 0, 0, parent); var o = Object.Instantiate(go, g, false).transform;
        var rs = o.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.Destroy(g.gameObject); return null; }
        var bb = rs[0].bounds; foreach (var r in rs) { bb.Encapsulate(r.bounds); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
        // bounds are in world space: bring them into the group's space before fitting
        var lo = g.InverseTransformPoint(bb.min); var hi = g.InverseTransformPoint(bb.max);
        float hh = Mathf.Abs(hi.y - lo.y); if (hh < 1e-4f) hh = 1;
        float s = h / hh; o.localScale *= s; var ctr = (lo + hi) * .5f;
        o.localPosition = new Vector3(-ctr.x * s, -Mathf.Min(lo.y, hi.y) * s, -ctr.z * s);
        return g;
    }
}
