#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

// Downloads free CC0 photo textures from Poly Haven (polyhaven.com, no account or attribution needed)
// into Assets/Resources/Photo the first time the project opens. Tex.Photo() uses them in place of
// the painted textures; if a download fails the game keeps its painted look.
[InitializeOnLoad]
public static class FreeAssets
{
    const string DIR = "Assets/Resources/Photo";
    // game texture -> Poly Haven asset id
    static readonly Dictionary<string, string> LIST = new Dictionary<string, string> {
        { "ground", "forest_ground_04" }, { "bark", "japanese_camphor_bark" }, { "stone", "rock_face_03" },
        { "dirt", "dirt_floor" }, { "plank", "wood_planks" },
    };

    static FreeAssets() { EditorApplication.delayCall += () => { if (!Application.isBatchMode && Missing().Count > 0) Fetch(false); }; }

    static List<string> Missing()
    {
        var m = new List<string>(); foreach (var k in LIST.Keys) if (!File.Exists(DIR + "/" + k + ".jpg")) m.Add(k); return m;
    }

    [MenuItem("Timber/Download free textures")]
    static void FetchMenu() { Fetch(false); }

    // wait = true blocks until done (used by the command-line build)
    public static void Fetch(bool wait)
    {
        Directory.CreateDirectory(DIR); var todo = Missing(); if (todo.Count == 0) return;
        Debug.Log("Timber trail: downloading " + todo.Count + " free textures from Poly Haven");
        left = todo.Count;
        foreach (var name in todo)
        {
            string n = name, id = LIST[name];
            Get("https://api.polyhaven.com/files/" + id, wait, info =>
            {
                var m = info == null ? null : Regex.Match(System.Text.Encoding.UTF8.GetString(info), "https://dl\\.polyhaven\\.org/[^\"]*_diff_1k\\.jpg");
                if (m == null || !m.Success) { Debug.LogWarning("Timber trail: no texture for " + id); Done(); return; }
                Get(m.Value, wait, img => { if (img != null) File.WriteAllBytes(DIR + "/" + n + ".jpg", img); else Debug.LogWarning("Timber trail: download failed for " + id); Done(); });
            });
        }
    }
    static int left;
    static void Done() { if (--left == 0) { AssetDatabase.Refresh(); Debug.Log("Timber trail: free textures ready"); } }

    static void Get(string url, bool wait, System.Action<byte[]> done)
    {
        var r = UnityWebRequest.Get(url); r.SetRequestHeader("User-Agent", "TimberTrail-Unity"); var op = r.SendWebRequest();
        System.Action finish = () => { done(r.result == UnityWebRequest.Result.Success ? r.downloadHandler.data : null); r.Dispose(); };
        if (wait) { while (!op.isDone) System.Threading.Thread.Sleep(20); finish(); return; }
        EditorApplication.CallbackFunction tick = null;
        tick = () => { if (!op.isDone) return; EditorApplication.update -= tick; finish(); };
        EditorApplication.update += tick;
    }
}

// The photos are read pixel by pixel at startup, so they must stay readable.
class PhotoImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/Photo/")) return;
        var ti = (TextureImporter)assetImporter; ti.isReadable = true; ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = assetPath.EndsWith("ground.jpg") ? 1024 : 512; // painter sizes; keeps the web build small
    }
}
#endif
