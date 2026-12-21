using System;
using System.Collections.Generic;
using UnityEngine;
using static R;

// Every texture of the web game, painted at startup the same way.
public static class Tex
{
    static Painter P(int w, int h) { return new Painter(w, h); }
    // tex(): painter -> texture, with three's repeat when given
    public static Texture2D Make(Painter p, Vector2? rep = null)
    {
        var t = p.ToTexture(true, rep.HasValue);
        if (rep.HasValue) M.Rep[t] = rep.Value;
        return t;
    }
    public static Texture2D Normals(Painter p, Texture2D like, float strength)
    {
        var n = p.Normals(strength);
        Vector2 r; if (M.Rep.TryGetValue(like, out r)) M.Rep[n] = r;
        return n;
    }
    static Color H(string s) { return Painter.Hex(s); }

    // Free CC0 photo textures from Poly Haven (fetched by Editor/FreeAssets into Resources/Photo).
    // When one is there it replaces the painted pixels, rescaled to the painted colour average,
    // so tints, seasons and normal maps built from the painter keep working. Missing: painted look stays.
    public static void Photo(Painter p, string name)
    {
        var t = Resources.Load<Texture2D>("Photo/" + name); if (t == null || !t.isReadable) return;
        Color pm = Mean(p.px), tm = Color.black; var c = new Color[p.px.Length];
        for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++) { var v = t.GetPixelBilinear((x + .5f) / p.W, 1 - (y + .5f) / p.H); c[y * p.W + x] = v; tm += v; }
        tm /= c.Length; float kr = pm.r / Mathf.Max(.01f, tm.r), kg = pm.g / Mathf.Max(.01f, tm.g), kb = pm.b / Mathf.Max(.01f, tm.b);
        for (int i = 0; i < c.Length; i++) p.px[i] = new Color(Mathf.Clamp01(c[i].r * kr), Mathf.Clamp01(c[i].g * kg), Mathf.Clamp01(c[i].b * kb), 1);
    }
    static Color Mean(Color[] px) { var m = Color.black; foreach (var c in px) m += c; return m / px.Length; }

    public static Painter groundP, barkP, birchP, wallP, stoneP, dirtP, plankP, beamP;
    public static Texture2D ground, groundN, bark, birch, ring, oakLeaf, birchLeaf, needle, wall, stone, stoneN, dirt, dirtN, soft, plank, brick, brickN, beam, plankN, beamN, barkN, birchN, dot;
    public static Texture2D[] seaGround;

    public static void Build()
    {
        // ground
        groundP = P(1024, 1024);
        {
            var g = groundP; int w = 1024, h = 1024;
            g.FillRect(0, 0, w, h, "#3b3a22");
            var cols = new[] { "#4a5a24cc", "#2c2416cc", "#56602acc", "#5c4a2ccc" };
            for (int i = 0; i < 520; i++)
            {
                float x = rnd(0, w), y = rnd(0, h), r = rnd(20, 90);
                g.RadialRect(x, y, 0, r, x - r, y - r, r * 2, r * 2, new[] { 0f, 1f }, new[] { H(cols[i % 4]), H("#0000") });
            }
            g.Strokes(9000, new[] { "#6d6a34", "#8a7440", "#4d5c22", "#2a2414", "#7b8438" }, 16, 2);
            var e = new[] { "#8a5a24", "#6e4420", "#a07a34", "#4f3318" };
            for (int i = 0; i < 900; i++) g.Ellipse(rnd(0, w), rnd(0, h), rnd(4, 9), rnd(2, 4), rnd(0, TAU), H(e[i % 4]));
            g.Mottle(new[] { 16, 64, 512 }, .35f);
        }
        Photo(groundP, "ground");
        ground = Make(groundP, new Vector2(24, 24));
        groundN = Normals(groundP, ground, 3);
        seaGround = new[] { Grade(0), ground, Grade(2), Grade(3) };

        // bark
        barkP = P(256, 512);
        {
            var g = barkP; int w = 256, h = 512; g.FillRect(0, 0, w, h, "#6b5646");
            var cols = new[] { "#2a1d14", "#3a2a1f", "#8d7766", "#a08b76", "#1e140d" };
            for (int i = 0; i < 520; i++)
            {
                float x = rnd(0, w), y = rnd(-60, h); var path = new List<Vector2> { new Vector2(x, y) }; float lw = rnd(2, 7);
                for (int k = 0; k < 5; k++) { x += rnd(-6, 6); y += rnd(8, 26); path.Add(new Vector2(x, y)); }
                g.Stroke(path, lw, H(cols[i % 5]));
            }
            g.Mottle(new[] { 32, 256 }, .4f);
        }
        Photo(barkP, "bark");
        bark = Make(barkP, new Vector2(2, 2)); barkN = Normals(barkP, bark, 4);

        birchP = P(256, 512);
        {
            var g = birchP; int w = 256, h = 512; g.FillRect(0, 0, w, h, "#d8d3c4");
            g.Speck(900, new[] { "#c2bcaa", "#ece8dc", "#aaa392" }, 18, 3);
            for (int i = 0; i < 110; i++) g.Ellipse(rnd(0, w), rnd(0, h), rnd(6, 34), rnd(1, 6), 0, H(i % 2 == 0 ? "#1f1b16" : "#4a433a"));
            g.Mottle(new[] { 16, 128 }, .3f);
        }
        birch = Make(birchP, new Vector2(1, 2)); birchN = Normals(birchP, birch, 1.5f);

        {
            var g = P(256, 256); g.FillRect(0, 0, 256, 256, "#b9895a");
            for (float r = 6; r < 118; r += rnd(4, 11))
            {
                var path = new List<Vector2>(); float lw = rnd(1, 4);
                for (float a = 0; a <= TAU + .1f; a += .2f) path.Add(new Vector2(128 + Mathf.Cos(a) * (r + Mathf.Sin(a * 3 + r) * 2), 128 + Mathf.Sin(a) * (r + Mathf.Cos(a * 2 + r) * 2)));
                g.Stroke(path, lw, H("#6e4a2acc"));
            }
            g.Strokes(60, new[] { "#5a3c2288" }, 50, 2);
            var circ = new List<Vector2>(); for (int i = 0; i <= 96; i++) { float a = i / 96f * TAU; circ.Add(new Vector2(128 + Mathf.Cos(a) * 122, 128 + Mathf.Sin(a) * 122)); }
            g.Stroke(circ, 18, H("#3a2718"));
            g.Mottle(new[] { 64 }, .3f);
            ring = Make(g);
        }

        oakLeaf = Cluster("oakleaf", new[] { "#1d3514", "#2a471a", "#3a5a20", "#4f7028", "#6c8a34" }, 520, 17, 9);
        birchLeaf = Cluster("birchleaf", new[] { "#55701f", "#728a26", "#91a232", "#b2b440", "#cbc254" }, 430, 13, 9);
        {
            var g = P(512, 512);
            var nc = new[] { "#16301f", "#213f27", "#2e5230", "#426536", "#1b3822" };
            Action<float, float, float, float> sprig = (x, y, a, len) =>
            {
                g.Line(x, y, x + Mathf.Cos(a) * len, y + Mathf.Sin(a) * len, 3, H("#35261a"));
                for (int i = 4; i < len; i += 3) foreach (var d in new[] { -1, 1 })
                    {
                        float px = x + Mathf.Cos(a) * i, py = y + Mathf.Sin(a) * i, b = a + d * rnd(.5f, 1), n = rnd(14, 30) * (1 - i / len * .5f);
                        g.Line(px, py, px + Mathf.Cos(b) * n, py + Mathf.Sin(b) * n, 2, H(nc[((i + d + 5) % 5 + 5) % 5]));
                    }
            };
            sprig(256, 20, Mathf.PI / 2, 450);
            for (int y = 40; y < 430; y += 34) { float len = 50 + y * .36f; sprig(256, y, .7f + rnd(-.15f, .15f), len); sprig(256, y, Mathf.PI - .7f + rnd(-.15f, .15f), len); }
            needle = Leaf(g, "needle");
        }

        wallP = P(512, 512);
        {
            var g = wallP; int w = 512, h = 512;
            for (int y = 0; y < h; y += 64) g.LinearRectV(y, y + 64, 0, y, w, 64, new[] { 0f, .4f, 1f }, new[] { H("#2c1c10"), H("#7d5736"), H("#20130a") });
            var c = new[] { "#1c1008aa", "#a67c5066", "#3a241488" };
            for (int i = 0; i < 700; i++) g.FillRect(rnd(0, w), rnd(0, h), rnd(10, 70), rnd(1, 3), H(c[i % 3]));
            g.Mottle(new[] { 32, 256 }, .35f);
        }
        wall = Make(wallP, new Vector2(3, 2));

        stoneP = P(512, 512);
        {
            var g = stoneP; int w = 512, h = 512; g.FillRect(0, 0, w, h, "#b9b6ae");
            g.Speck(5000, new[] { "#8d8a82", "#dcd9d0", "#6f6c66", "#a6a29a" }, 4, 4);
            for (int i = 0; i < 26; i++)
            {
                float x = rnd(0, w), y = rnd(0, h), lw = rnd(1, 3); var path = new List<Vector2> { new Vector2(x, y) };
                for (int k = 0; k < 8; k++) { x += rnd(-30, 30); y += rnd(-30, 30); path.Add(new Vector2(x, y)); }
                g.Stroke(path, lw, H("#4a4740aa"));
            }
            for (int i = 0; i < 40; i++) g.Ellipse(rnd(0, w), rnd(0, h), rnd(6, 30), rnd(5, 20), rnd(0, 3), H("#6c7a3a55"));
            g.Mottle(new[] { 8, 32, 256 }, .45f);
        }
        Photo(stoneP, "stone");
        stone = Make(stoneP, new Vector2(2, 1)); stoneN = Normals(stoneP, stone, 4);

        dirtP = P(512, 512);
        {
            var g = dirtP; int w = 512, h = 512; g.FillRect(0, 0, w, h, "#6a5236");
            var c = new[] { "#8d7350", "#46341f", "#9b8566", "#3a2b1a", "#776043" };
            for (int i = 0; i < 2600; i++) g.Ellipse(rnd(0, w), rnd(0, h), rnd(1, 5), rnd(1, 4), rnd(0, 3), H(c[i % 5]));
            g.Mottle(new[] { 8, 64, 512 }, .45f);
        }
        Photo(dirtP, "dirt");
        dirt = Make(dirtP, new Vector2(3, 3)); dirtN = Normals(dirtP, dirt, 2.5f);
        {
            var g = P(128, 128);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                {
                    float e = Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 127 - y)) / 20f, v = Mathf.Clamp(e * 255 + rnd(-90, 30), 0, 255) / 255f;
                    g.px[y * 128 + x] = new Color(v, v, v, 1);
                }
            soft = Make(g);
        }

        plankP = Grain("#b98d58", "#7a542e99", "#d9b47e99"); Photo(plankP, "plank"); plank = Make(plankP); plankN = Normals(plankP, plank, 2);
        { // red bricks in running bond with pale mortar
            var bp = P(256, 256); bp.FillRect(0, 0, 256, 256, "#cdbfa8");
            for (int r = 0; r < 8; r++) for (int c = -1; c < 4; c++)
            { float bx = c * 64 + (r % 2) * 32 + 2, by = r * 32 + 2; bp.FillRect(bx, by, 60, 28, new[] { "#a8442c", "#9a3b26", "#b5523a", "#8c3422" }[(int)rnd(0, 4)]); }
            bp.Speck(900, new[] { "#6a2a1c", "#c46a4e" }, 2, 2); bp.Mottle(new[] { 8, 32 }, .25f);
            brick = Make(bp); brickN = Normals(bp, brick, 3);
        }
        beamP = Grain("#5e4126", "#2e1e1099", "#86603a88"); beam = Make(beamP); beamN = Normals(beamP, beam, 2);

        {
            var g = P(64, 64);
            g.RadialRect(32, 32, 0, 32, 0, 0, 64, 64, new[] { 0f, .5f, 1f }, new[] { H("#fff"), H("#fffc"), H("#fff0") });
            dot = Make(g);
        }
    }

    static Texture2D Grade(int k)
    {
        var g = groundP.Copy(); int w = g.W;
        if (k == 0) { g.op = "overlay"; g.alpha = .65f; g.FillRect(0, 0, w, w, "#6fe04a"); g.alpha = 1; g.op = "source-over"; g.Speck(2200, new[] { "#fff6f0", "#ffc8dc", "#ffe860", "#e8f0ff" }, 5, 5); }
        if (k == 2) { g.op = "multiply"; g.alpha = .85f; g.FillRect(0, 0, w, w, "#d8903c"); g.alpha = 1; g.op = "source-over"; g.Strokes(5000, new[] { "#c8501c", "#e08a24", "#a8341a", "#d8b030", "#8a3a14" }, 16, 4); }
        if (k == 3) { g.op = "screen"; g.alpha = .9f; g.FillRect(0, 0, w, w, "#dbe6f2"); g.alpha = 1; g.op = "source-over"; g.Speck(2500, new[] { "#b4c6dc", "#ffffff", "#a6b8d0" }, 6, 4); g.Mottle(new[] { 16, 64 }, .12f); }
        return Make(g, new Vector2(24, 24));
    }

    static void LeafShape(Painter g, float x, float y, float a, float l, float w, Color c)
    {
        float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
        Func<float, float, Vector2> T = (px, py) => new Vector2(x + px * cs - py * sn, y + px * sn + py * cs);
        var path = new List<Vector2> { T(-l, 0) };
        Painter.Quad(path, T(0, -w), T(l, 0), 8); Painter.Quad(path, T(0, w), T(-l, 0), 8);
        g.Fill(path, c);
        var a0 = T(-l, 0); var a1 = T(l, 0);
        g.Line(a0.x, a0.y, a1.x, a1.y, 1, Painter.Hex("#ffffff30"));
    }
    static Texture2D Cluster(string name, string[] cols, int n, float l, float w)
    {
        var g = P(512, 512);
        for (int i = 0; i < 14; i++)
        {
            var path = new List<Vector2> { new Vector2(256, 256) };
            Painter.Quad(path, new Vector2(256 + rnd(-90, 90), 256 + rnd(-90, 90)), new Vector2(256 + rnd(-180, 180), 256 + rnd(-180, 180)), 16);
            g.Stroke(path, 3, H("#3a2b1c"));
        }
        for (int i = 0; i < n; i++)
        {
            float a = rnd(0, TAU), r = Mathf.Pow(UnityEngine.Random.value, .6f) * 225;
            LeafShape(g, 256 + Mathf.Cos(a) * r, 256 + Mathf.Sin(a) * r, rnd(0, TAU), rnd(l * .7f, l), rnd(w * .7f, w), H(cols[(int)Mathf.Floor(i / (float)n * cols.Length)]));
        }
        return Leaf(g, name);
    }
    // photo leaves when they are there, the painted card otherwise
    static Texture2D Leaf(Painter painted, string name)
    {
        var t = Models.Matched(name, painted); if (t == null) return Make(painted);
        t.wrapMode = TextureWrapMode.Clamp; return t;
    }
    public static Painter Grain(string bas, string dark, string light)
    {
        var g = P(256, 256); g.FillRect(0, 0, 256, 256, bas);
        for (int i = 0; i < 500; i++) g.FillRect(rnd(-40, 256), rnd(0, 256), rnd(20, 110), rnd(1, 3), H(i % 2 == 1 ? dark : light));
        g.Mottle(new[] { 16, 128 }, .35f);
        return g;
    }
    public static Texture2D Weave(string bas, string line)
    {
        var g = P(128, 128); g.FillRect(0, 0, 128, 128, bas);
        foreach (var a in new[] { 14, 78 }) { g.FillRect(a, 0, 26, 128, line); g.FillRect(0, a, 128, 26, line); }
        g.Speck(900, new[] { "#00000033", "#ffffff22" }, 2, 2); g.Mottle(new[] { 32 }, .3f);
        return Make(g, new Vector2(2, 2));
    }
    public static Texture2D Cloth(string c)
    {
        var g = P(128, 128); g.FillRect(0, 0, 128, 128, c);
        g.Speck(1400, new[] { "#00000040", "#ffffff20" }, 2, 3); g.Mottle(new[] { 16, 64 }, .35f);
        return Make(g, new Vector2(2, 2));
    }
}
