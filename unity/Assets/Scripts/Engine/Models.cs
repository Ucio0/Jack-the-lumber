using System;
using System.Collections.Generic;
using UnityEngine;

// Scanned CC0 models and photo leaves from Poly Haven (polyhaven.com), shrunk to game size and kept in
// Resources/Models. A mesh file is: vertex count, index count, then 8 floats per vertex (position,
// normal, uv) in three.js space, then the indices. Textures are plain JPG/PNG files named .bytes.
// Anything missing returns null and the game keeps its built-in shape or painted texture.
public static class Models
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetModelsCache() { mats.Clear(); } // a second Play without a domain reload must not reuse destroyed materials (they draw pink)

    public static Geo Load(string name)
    {
        var file = Resources.Load<TextAsset>("Models/" + name); if (file == null) return null;
        var b = file.bytes; int nv = BitConverter.ToInt32(b, 0), ni = BitConverter.ToInt32(b, 4), o = 8;
        Func<float> f = () => { var v = BitConverter.ToSingle(b, o); o += 4; return v; };
        var g = new Geo { idx = new List<int>(ni) };
        for (int i = 0; i < nv; i++)
        {
            g.pos.Add(new Vector3(f(), f(), f())); g.nrm.Add(new Vector3(f(), f(), f())); g.uv.Add(new Vector2(f(), f()));
        }
        for (int i = 0; i < ni; i++, o += 4) g.idx.Add(BitConverter.ToInt32(b, o));
        return g;
    }

    public static Texture2D Texture(string name)
    {
        var file = Resources.Load<TextAsset>("Models/" + name); if (file == null) return null;
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(file.bytes); t.anisoLevel = 4; return t;
    }

    public static Material Mat(string name)
    {
        Material m; if (!mats.TryGetValue(name, out m)) mats[name] = m = M.Std(map: Texture(name + "_tex"), rough: .85f);
        return m;
    }

    // repaint a texture so its average colour (of the solid pixels) matches the painted one it replaces:
    // ore colours, seasons and district tints then keep working
    public static Texture2D Matched(string name, Painter like)
    {
        var t = Texture(name); if (t == null) return null;
        var px = t.GetPixels(); Color want = Mean(like.px), have = Mean(px);
        float r = want.r / Mathf.Max(.01f, have.r), g = want.g / Mathf.Max(.01f, have.g), b = want.b / Mathf.Max(.01f, have.b);
        for (int i = 0; i < px.Length; i++) px[i] = new Color(Mathf.Clamp01(px[i].r * r), Mathf.Clamp01(px[i].g * g), Mathf.Clamp01(px[i].b * b), px[i].a);
        t.SetPixels(px); t.Apply(true); return t;
    }
    static Color Mean(Color[] px) { float r = 0, g = 0, b = 0, n = 0; foreach (var c in px) if (c.a > .5f) { r += c.r; g += c.g; b += c.b; n++; } return n > 0 ? new Color(r / n, g / n, b / n) : Color.gray; }

    // place a model: a textured mesh standing on the given point
    public static Transform Place(string name, float x, float y, float z, float scale, float ry = 0, Transform parent = null)
    {
        var geo = Load(name); if (geo == null) return null;
        var t = Sc.Mesh(geo, Mat(name), parent); t.At(x, y, z).Sc1(scale); t.RotY(ry); return t;
    }
}
