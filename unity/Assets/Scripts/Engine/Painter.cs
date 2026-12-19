using System;
using System.Collections.Generic;
using UnityEngine;

// A small software version of the HTML canvas 2D API, enough to paint the
// same procedural textures the web game draws at startup. Pixels are kept in
// gamma (sRGB) space like a browser canvas, row 0 at the top.
public class Painter
{
    public readonly int W, H;
    public readonly Color[] px;
    public float alpha = 1f;          // globalAlpha
    public string op = "source-over"; // globalCompositeOperation

    public Painter(int w, int h) { W = w; H = h; px = new Color[w * h]; }

    // ---------- colours
    public static Color Hex(string s)
    {
        s = s.TrimStart('#');
        if (s.Length == 3 || s.Length == 4)
        {
            var e = "";
            foreach (var ch in s) { e += ch; e += ch; }
            s = e;
        }
        float r = Convert.ToInt32(s.Substring(0, 2), 16) / 255f, g = Convert.ToInt32(s.Substring(2, 2), 16) / 255f, b = Convert.ToInt32(s.Substring(4, 2), 16) / 255f;
        float a = s.Length >= 8 ? Convert.ToInt32(s.Substring(6, 2), 16) / 255f : 1f;
        return new Color(r, g, b, a);
    }
    public static Color Hex(int h, float a = 1f) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a); }

    // ---------- blending of one pixel
    public void Blend(int x, int y, Color s, float cov)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        float a = s.a * cov * alpha; if (a <= 0f) return;
        int i = y * W + x; var d = px[i];
        if (op == "source-over")
        {
            float ao = a + d.a * (1 - a);
            if (ao <= 0) return;
            px[i] = new Color((s.r * a + d.r * d.a * (1 - a)) / ao, (s.g * a + d.g * d.a * (1 - a)) / ao, (s.b * a + d.b * d.a * (1 - a)) / ao, ao);
            return;
        }
        Color m;
        switch (op)
        {
            case "overlay": m = new Color(Ov(d.r, s.r), Ov(d.g, s.g), Ov(d.b, s.b)); break;
            case "multiply": m = new Color(d.r * s.r, d.g * s.g, d.b * s.b); break;
            case "screen": m = new Color(d.r + s.r - d.r * s.r, d.g + s.g - d.g * s.g, d.b + s.b - d.b * s.b); break;
            default: m = s; break;
        }
        // separable blend on an opaque-ish backdrop
        var mixd = new Color(m.r * d.a + s.r * (1 - d.a), m.g * d.a + s.g * (1 - d.a), m.b * d.a + s.b * (1 - d.a));
        float ao2 = a + d.a * (1 - a);
        px[i] = new Color((mixd.r * a + d.r * d.a * (1 - a)) / ao2, (mixd.g * a + d.g * d.a * (1 - a)) / ao2, (mixd.b * a + d.b * d.a * (1 - a)) / ao2, ao2);
    }
    static float Ov(float b, float s) { return b <= .5f ? 2 * b * s : 1 - 2 * (1 - b) * (1 - s); }

    // ---------- shapes
    public void FillRect(float x, float y, float w, float h, Color c)
    {
        if (w < 0) { x += w; w = -w; }
        if (h < 0) { y += h; h = -h; }
        int x0 = Mathf.Max(0, Mathf.FloorToInt(x)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(x + w) - 1);
        int y0 = Mathf.Max(0, Mathf.FloorToInt(y)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(y + h) - 1);
        for (int yy = y0; yy <= y1; yy++)
        {
            float cy = Mathf.Clamp01(Mathf.Min(yy + 1, y + h) - Mathf.Max(yy, y));
            for (int xx = x0; xx <= x1; xx++)
            {
                float cx = Mathf.Clamp01(Mathf.Min(xx + 1, x + w) - Mathf.Max(xx, x));
                Blend(xx, yy, c, cx * cy);
            }
        }
    }
    public void FillRect(float x, float y, float w, float h, string c) { FillRect(x, y, w, h, Hex(c)); }

    public void Ellipse(float cx, float cy, float rx, float ry, float rot, Color c)
    {
        rx = Mathf.Abs(rx); ry = Mathf.Abs(ry); if (rx < .01f || ry < .01f) return;
        float R = Mathf.Max(rx, ry) + 1.5f, cs = Mathf.Cos(rot), sn = Mathf.Sin(rot), mn = Mathf.Min(rx, ry);
        int x0 = Mathf.FloorToInt(cx - R), x1 = Mathf.CeilToInt(cx + R), y0 = Mathf.FloorToInt(cy - R), y1 = Mathf.CeilToInt(cy + R);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float dx = x + .5f - cx, dy = y + .5f - cy, u = (dx * cs + dy * sn) / rx, v = (-dx * sn + dy * cs) / ry;
                float d = (Mathf.Sqrt(u * u + v * v) - 1f) * mn;
                float cov = Mathf.Clamp01(.5f - d);
                if (cov > 0) Blend(x, y, c, cov);
            }
    }
    public void Ellipse(float cx, float cy, float rx, float ry, float rot, string c) { Ellipse(cx, cy, rx, ry, rot, Hex(c)); }

    // radial gradient centred at (gx,gy) from radius r0 to r1, used to fill a rectangle
    public void RadialRect(float gx, float gy, float r0, float r1, float x, float y, float w, float h, float[] stops, Color[] cols)
    {
        int xa = Mathf.Max(0, Mathf.FloorToInt(x)), xb = Mathf.Min(W - 1, Mathf.CeilToInt(x + w) - 1), ya = Mathf.Max(0, Mathf.FloorToInt(y)), yb = Mathf.Min(H - 1, Mathf.CeilToInt(y + h) - 1);
        for (int yy = ya; yy <= yb; yy++) for (int xx = xa; xx <= xb; xx++)
            {
                float d = Mathf.Sqrt((xx + .5f - gx) * (xx + .5f - gx) + (yy + .5f - gy) * (yy + .5f - gy));
                float t = Mathf.Clamp01((d - r0) / Mathf.Max(1e-4f, r1 - r0));
                Blend(xx, yy, Stop(t, stops, cols), 1);
            }
    }
    public void LinearRectV(float y0g, float y1g, float x, float y, float w, float h, float[] stops, Color[] cols)
    {
        int xa = Mathf.Max(0, Mathf.FloorToInt(x)), xb = Mathf.Min(W - 1, Mathf.CeilToInt(x + w) - 1), ya = Mathf.Max(0, Mathf.FloorToInt(y)), yb = Mathf.Min(H - 1, Mathf.CeilToInt(y + h) - 1);
        for (int yy = ya; yy <= yb; yy++)
        {
            var c = Stop(Mathf.Clamp01((yy + .5f - y0g) / (y1g - y0g)), stops, cols);
            for (int xx = xa; xx <= xb; xx++) Blend(xx, yy, c, 1);
        }
    }
    static Color Stop(float t, float[] s, Color[] c)
    {
        if (t <= s[0]) return c[0];
        for (int i = 1; i < s.Length; i++)
            if (t <= s[i])
            {
                float k = (t - s[i - 1]) / Mathf.Max(1e-5f, s[i] - s[i - 1]);
                Color a = c[i - 1], b = c[i];
                float al = Mathf.Lerp(a.a, b.a, k);
                if (al <= 0) return new Color(0, 0, 0, 0);
                // premultiplied interpolation
                return new Color((a.r * a.a + (b.r * b.a - a.r * a.a) * k) / al, (a.g * a.a + (b.g * b.a - a.g * a.a) * k) / al, (a.b * a.a + (b.b * b.a - a.b * a.a) * k) / al, al);
            }
        return c[c.Length - 1];
    }

    // stroke of a polyline (round caps and joins)
    public void Stroke(List<Vector2> pts, float width, Color c)
    {
        if (pts.Count < 2) return;
        float hw = Mathf.Max(.5f, width / 2f);
        float minx = 1e9f, miny = 1e9f, maxx = -1e9f, maxy = -1e9f;
        foreach (var p in pts) { minx = Mathf.Min(minx, p.x); miny = Mathf.Min(miny, p.y); maxx = Mathf.Max(maxx, p.x); maxy = Mathf.Max(maxy, p.y); }
        int x0 = Mathf.FloorToInt(minx - hw - 1), x1 = Mathf.CeilToInt(maxx + hw + 1), y0 = Mathf.FloorToInt(miny - hw - 1), y1 = Mathf.CeilToInt(maxy + hw + 1);
        x0 = Mathf.Max(x0, 0); y0 = Mathf.Max(y0, 0); x1 = Mathf.Min(x1, W - 1); y1 = Mathf.Min(y1, H - 1);
        float thin = width < 1f ? width : 1f; // hairlines fade instead of thinning
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                var q = new Vector2(x + .5f, y + .5f); float best = 1e9f;
                for (int i = 1; i < pts.Count; i++) best = Mathf.Min(best, SegDist(q, pts[i - 1], pts[i]));
                float cov = Mathf.Clamp01(hw + .5f - best) * thin;
                if (cov > 0) Blend(x, y, c, cov);
            }
    }
    public void Line(float x0, float y0, float x1, float y1, float width, Color c) { Stroke(new List<Vector2> { new Vector2(x0, y0), new Vector2(x1, y1) }, width, c); }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float l = ab.sqrMagnitude; float t = l > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l) : 0;
        return (p - (a + ab * t)).magnitude;
    }
    public static void Quad(List<Vector2> path, Vector2 c, Vector2 e, int n = 12)
    {
        var s = path[path.Count - 1];
        for (int i = 1; i <= n; i++) { float t = i / (float)n, u = 1 - t; path.Add(u * u * s + 2 * u * t * c + t * t * e); }
    }

    // fill a closed polygon (non-zero, 2x2 supersampling)
    public void Fill(List<Vector2> poly, Color c)
    {
        float minx = 1e9f, miny = 1e9f, maxx = -1e9f, maxy = -1e9f;
        foreach (var p in poly) { minx = Mathf.Min(minx, p.x); miny = Mathf.Min(miny, p.y); maxx = Mathf.Max(maxx, p.x); maxy = Mathf.Max(maxy, p.y); }
        int x0 = Mathf.Max(0, Mathf.FloorToInt(minx)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxx)), y0 = Mathf.Max(0, Mathf.FloorToInt(miny)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxy));
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++) if (Inside(poly, x + .25f + sx * .5f, y + .25f + sy * .5f)) hit++;
                if (hit > 0) Blend(x, y, c, hit / 4f);
            }
    }
    static bool Inside(List<Vector2> p, float x, float y)
    {
        int wn = 0;
        for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
        {
            var a = p[j]; var b = p[i];
            if (a.y <= y) { if (b.y > y && Cross(a, b, x, y) > 0) wn++; }
            else if (b.y <= y && Cross(a, b, x, y) < 0) wn--;
        }
        return wn != 0;
    }
    static float Cross(Vector2 a, Vector2 b, float x, float y) { return (b.x - a.x) * (y - a.y) - (x - a.x) * (b.y - a.y); }

    // ---------- images
    // drawImage of another painter, scaled to w x h at (x,y) with bilinear filtering
    public void Draw(Painter src, float x, float y, float w, float h)
    {
        int xa = Mathf.Max(0, Mathf.FloorToInt(x)), xb = Mathf.Min(W - 1, Mathf.CeilToInt(x + w) - 1), ya = Mathf.Max(0, Mathf.FloorToInt(y)), yb = Mathf.Min(H - 1, Mathf.CeilToInt(y + h) - 1);
        for (int yy = ya; yy <= yb; yy++) for (int xx = xa; xx <= xb; xx++)
            {
                float u = (xx + .5f - x) / w * src.W - .5f, v = (yy + .5f - y) / h * src.H - .5f;
                Blend(xx, yy, src.Sample(u, v), 1);
            }
    }
    public Color Sample(float u, float v)
    {
        int x0 = Mathf.FloorToInt(u), y0 = Mathf.FloorToInt(v); float fx = u - x0, fy = v - y0;
        Color a = At(x0, y0), b = At(x0 + 1, y0), c = At(x0, y0 + 1), d = At(x0 + 1, y0 + 1);
        return Color.Lerp(Color.Lerp(a, b, fx), Color.Lerp(c, d, fx), fy);
    }
    Color At(int x, int y) { x = Mathf.Clamp(x, 0, W - 1); y = Mathf.Clamp(y, 0, H - 1); return px[y * W + x]; }
    public Painter Copy() { var p = new Painter(W, H); Array.Copy(px, p.px, px.Length); return p; }

    // ---------- the helpers the web game builds its textures with
    public void Speck(int n, string[] cols, float a, float b)
    {
        for (int i = 0; i < n; i++) FillRect(R.rnd(0, W), R.rnd(0, H), R.rnd(1, a), R.rnd(1, b), Hex(cols[i % cols.Length]));
    }
    public void Strokes(int n, string[] cols, float len, float wid)
    {
        for (int i = 0; i < n; i++)
        {
            float x = R.rnd(0, W), y = R.rnd(0, H), a = R.rnd(0, R.TAU), l = R.rnd(len * .4f, len);
            var c = Hex(cols[i % cols.Length]); float lw = R.rnd(1, wid);
            Line(x, y, x + Mathf.Cos(a) * l, y + Mathf.Sin(a) * l, lw, c);
        }
    }
    // soft multi-scale noise blended with "overlay"
    public void Mottle(int[] scales, float a)
    {
        foreach (var n in scales)
        {
            var noise = new float[n * n];
            for (int i = 0; i < noise.Length; i++) noise[i] = UnityEngine.Random.value;
            string pop = op; float pa = alpha; op = "overlay"; alpha = a;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float u = (x + .5f) / W * n - .5f, v = (y + .5f) / H * n - .5f;
                    int x0 = Mathf.FloorToInt(u), y0 = Mathf.FloorToInt(v); float fx = u - x0, fy = v - y0;
                    float s00 = noise[Mathf.Clamp(y0, 0, n - 1) * n + Mathf.Clamp(x0, 0, n - 1)], s10 = noise[Mathf.Clamp(y0, 0, n - 1) * n + Mathf.Clamp(x0 + 1, 0, n - 1)];
                    float s01 = noise[Mathf.Clamp(y0 + 1, 0, n - 1) * n + Mathf.Clamp(x0, 0, n - 1)], s11 = noise[Mathf.Clamp(y0 + 1, 0, n - 1) * n + Mathf.Clamp(x0 + 1, 0, n - 1)];
                    float s = Mathf.Lerp(Mathf.Lerp(s00, s10, fx), Mathf.Lerp(s01, s11, fx), fy);
                    Blend(x, y, new Color(s, s, s, 1), 1);
                }
            op = pop; alpha = pa;
        }
    }

    // ---------- to Unity
    // like a canvas uploaded with flipY: canvas row 0 ends up at v = 1
    public Texture2D ToTexture(bool srgb = true, bool repeat = false, bool mips = true)
    {
        var t = new Texture2D(W, H, TextureFormat.RGBA32, mips, !srgb);
        var c32 = new Color32[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) c32[(H - 1 - y) * W + x] = px[y * W + x];
        t.SetPixels32(c32); t.Apply(mips, false);
        t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear;
        return t;
    }
    // bump detail derived from the green channel, the same way the web game does it
    public Texture2D Normals(float strength)
    {
        var t = new Texture2D(W, H, TextureFormat.RGBA32, true, true);
        var c32 = new Color32[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float nx = (G(x - 1, y) - G(x + 1, y)) * strength, ny = (G(x, y + 1) - G(x, y - 1)) * strength, l = Mathf.Sqrt(nx * nx + ny * ny + 1);
                c32[(H - 1 - y) * W + x] = new Color(nx / l * .5f + .5f, ny / l * .5f + .5f, 1 / l * .5f + .5f, 1);
            }
        t.SetPixels32(c32); t.Apply(true, false); t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear;
        return t;
    }
    float G(int x, int y) { return px[((y + H) % H) * W + (x + W) % W].g; }
}
