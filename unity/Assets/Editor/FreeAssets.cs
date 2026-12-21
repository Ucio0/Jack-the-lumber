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

    static FreeAssets() { EditorApplication.delayCall += () => { if (!Application.isBatchMode && Missing().Count + MissingModels().Count > 0) Fetch(false); }; }

    static List<string> Missing()
    {
        var m = new List<string>(); foreach (var k in LIST.Keys) if (!File.Exists(DIR + "/" + k + ".jpg")) m.Add(k); return m;
    }

    [MenuItem("Timber/Download free textures and models")]
    static void FetchMenu() { Fetch(false); }

    // wait = true blocks until done (used by the command-line build)
    public static void Fetch(bool wait)
    {
        Directory.CreateDirectory(DIR); var todo = Missing(); var mods = MissingModels(); if (todo.Count + mods.Count == 0) return;
        Debug.Log("Timber trail: downloading " + todo.Count + " free textures and " + mods.Count + " free models from Poly Haven");
        left = 1; // held until every job is queued
        foreach (var id in mods) FetchModel(id, wait);
        foreach (var name in todo)
        {
            string n = name, id = LIST[name]; left++;
            Get("https://api.polyhaven.com/files/" + id, wait, info =>
            {
                var m = info == null ? null : Regex.Match(System.Text.Encoding.UTF8.GetString(info), "https://dl\\.polyhaven\\.org/[^\"]*_diff_1k\\.jpg");
                if (m == null || !m.Success) { Debug.LogWarning("Timber trail: no texture for " + id); Done(); return; }
                Get(m.Value, wait, img => { if (img != null) File.WriteAllBytes(DIR + "/" + n + ".jpg", img); else Debug.LogWarning("Timber trail: download failed for " + id); Done(); });
            });
        }
        Done();
    }

    // ---------- models: the fbx and the colour/alpha textures it points to (Unity finds them by name in textures/)
    const string MDIR = "Assets/Resources/Models";
    static readonly string[] PROPS = { "tree_stump_01", "tree_stump_02", "dead_tree_trunk", "Barrel_01", "wooden_crate_01", "wooden_crate_02", "wooden_lantern_01", "wooden_bucket_01" };
    static List<string> MissingModels()
    {
        var m = new List<string>(); foreach (var id in Models.ROCKS) if (!File.Exists(MDIR + "/" + id + "/" + id + "_1k.fbx")) m.Add(id);
        foreach (var id in PROPS) if (!File.Exists(MDIR + "/" + id + "/" + id + "_1k.fbx")) m.Add(id); return m;
    }
    static void FetchModel(string id, bool wait)
    {
        left++; var dir = MDIR + "/" + id;
        Get("https://api.polyhaven.com/files/" + id, wait, info =>
        {
            var js = info == null ? "" : System.Text.Encoding.UTF8.GetString(info);
            var f = Regex.Match(js, "\"url\"\\s*:\\s*\"(https://dl\\.polyhaven\\.org/[^\"]*/fbx/1k/[^\"]+\\.fbx)\"(\\s*,\\s*\"size\"\\s*:\\s*(\\d+))?");
            if (!f.Success) { Debug.LogWarning("Timber trail: no model for " + id); Done(); return; }
            if (f.Groups[3].Success && long.Parse(f.Groups[3].Value) > 60000000) { Debug.LogWarning("Timber trail: model " + id + " is too big, skipped"); Done(); return; }
            Directory.CreateDirectory(dir + "/textures"); var got = new HashSet<string>();
            foreach (Match t in Regex.Matches(js, "\"(textures/[^\"]+)\"\\s*:\\s*\\{\\s*\"url\"\\s*:\\s*\"(https://[^\"]+/(?:jpg|png)/1k/[^\"]+)\""))
            {
                string key = t.Groups[1].Value; if (!(key.Contains("_diff") || key.Contains("_alpha")) || !got.Add(key)) continue;
                left++; Get(t.Groups[2].Value, wait, img => { if (img != null) File.WriteAllBytes(dir + "/" + key, img); Done(); });
            }
            // the model last, so its textures are already there when Unity imports it
            Get(f.Groups[1].Value, wait, b => { if (b != null) File.WriteAllBytes(dir + "/" + id + "_1k.fbx", b); else Debug.LogWarning("Timber trail: download failed for " + id); Done(); });
        });
    }
    static int left;
    static void Done() { if (--left == 0) { AssetDatabase.Refresh(); Debug.Log("Timber trail: free textures and models ready"); } }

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

// The photos are read pixel by pixel at startup, so they must stay readable; so must the models' meshes (rocks are rebuilt from them).
class PhotoImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/Models/")) return;
        var mi = (ModelImporter)assetImporter; mi.isReadable = true; mi.bakeAxisConversion = true; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
    }
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/Photo/")) return;
        var ti = (TextureImporter)assetImporter; ti.isReadable = true; ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = assetPath.EndsWith("ground.jpg") ? 1024 : 512; // painter sizes; keeps the web build small
    }
}
#endif
