using UnityEngine;

// Builds the whole world at runtime from primitives, so any empty scene works.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        var gs = GameState.I;
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = new Vector3(20, 1, 20); Mat(ground, new Color(.3f, .55f, .25f));

        var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stand.name = "Stand"; stand.transform.position = new Vector3(0, .75f, 6); stand.transform.localScale = new Vector3(3, 1.5f, 1); Mat(stand, new Color(.7f, .5f, .25f));

        var pl = new GameObject("Player"); pl.transform.position = new Vector3(0, 1.1f, 0);
        var cc = pl.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .35f;
        var camGo = new GameObject("Cam"); camGo.transform.SetParent(pl.transform, false); camGo.transform.localPosition = new Vector3(0, .7f, 0);
        var cam = camGo.AddComponent<Camera>(); camGo.tag = "MainCamera";
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.gameObject.SetActive(false);
        var p = pl.AddComponent<Player>(); p.cam = cam;

        var light = new GameObject("Sun").AddComponent<Light>(); light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(50, -30, 0);

        var ui = new GameObject("UI").AddComponent<UI>(); ui.player = pl.transform; ui.stand = stand.transform;

        var world = new GameObject("World").AddComponent<WorldBuilder>();
    }

    public static void Mat(GameObject g, Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh); m.color = c; g.GetComponent<Renderer>().material = m;
    }
}

// Fills the current district with trees or rocks and rebuilds when the realm changes.
public class WorldBuilder : MonoBehaviour
{
    void Start() { GameState.I.Changed += Rebuild; Rebuild(); }
    bool lastMine; bool built;

    void Rebuild()
    {
        var g = GameState.I; if (built && lastMine == g.mine) return;
        built = true; lastMine = g.mine;
        foreach (Transform t in transform) Destroy(t.gameObject);
        var d = g.D; var kinds = g.mine ? Data.Rocks : Data.Trees;
        Random.InitState(1234 + d.ri);
        for (int i = 0; i < 60; i++)
        {
            var pos = new Vector3(Random.Range(-45f, 45f), 0, Random.Range(-45f, 20f));
            if (pos.magnitude < 6f) continue;
            var k = kinds[d.kind];
            var root = new GameObject(k.name); root.transform.SetParent(transform); root.transform.position = pos;
            if (g.mine)
            {
                var r = GameObject.CreatePrimitive(PrimitiveType.Sphere); r.transform.SetParent(root.transform, false);
                r.transform.localPosition = Vector3.up * .8f; r.transform.localScale = new Vector3(2f, 1.6f, 1.8f); Bootstrap.Mat(r, k.col);
            }
            else
            {
                var tr = GameObject.CreatePrimitive(PrimitiveType.Cylinder); tr.transform.SetParent(root.transform, false);
                tr.transform.localPosition = Vector3.up * 2f; tr.transform.localScale = new Vector3(.6f, 2f, .6f); Bootstrap.Mat(tr, k.col);
                var top = GameObject.CreatePrimitive(PrimitiveType.Sphere); top.transform.SetParent(root.transform, false);
                top.transform.localPosition = Vector3.up * 4.5f; top.transform.localScale = new Vector3(2.6f, 2.6f, 2.6f); Bootstrap.Mat(top, d.tint);
            }
            var res = root.AddComponent<Resource>(); res.kind = k; res.maxHp = d.hp; res.rock = g.mine;
        }
    }
}
