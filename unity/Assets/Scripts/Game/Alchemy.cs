using System;
using System.Collections.Generic;
using UnityEngine;
using static Data;
using static R;
using Random = UnityEngine.Random;

public static partial class Data
{
    // potions: key (also its buff and icon) and the dried herbs one bottle takes
    public static readonly (string k, (string k, int n)[] cost)[] POTIONS = {
        ("p_might", new[] { ("thyme", 12), ("chicory", 8), ("gold", 500) }),
        ("p_swift", new[] { ("chicory", 12), ("coneflower", 8), ("gold", 900) }),
        ("p_luck", new[] { ("coneflower", 14), ("silkweed", 10), ("gold", 1800) }),
        ("p_ward", new[] { ("wirefiber", 14), ("hemp", 10), ("gold", 3500) }),
        ("p_bloom", new[] { ("hemp", 14), ("fungus", 12), ("gold", 7000) }),
        ("p_gold", new[] { ("fungus", 16), ("bugloss", 12), ("gold", 14000) }),
        ("p_crew", new[] { ("bugloss", 16), ("firebloom", 12), ("gold", 28000) }),
        ("p_elixir", new[] { ("firebloom", 16), ("ginseng", 10), ("gold", 60000) }) };
}

public static partial class Rules
{
    // a potion's bonus while it lasts; the ginseng elixir counts as every one of them
    public static float Pot(string k, float v) { return Buff(k) || Buff("p_elixir") ? v : 0; }
    public static bool Drink(string k)
    {
        int n = State.Get(S.pot, k); if (n <= 0) return false;
        S.pot[k] = n - 1; buffs[k] = BUFFS[k].t; HUD.Potion(k, true); S.Save(); return true;
    }
}

// The alchemy bench: a witch's workshop east of the street.
public partial class Village
{
    public static readonly Vector2 ALCHEMY = new Vector2(22, 2);

    public Transform BuildAlchemy()
    {
        var g = Sc.Group(ALCHEMY.x, 0, ALCHEMY.y); g.RotY(-Mathf.PI / 2); // the front looks back to the street
        var stone = W.stoneWall; var wood = W.beam; var plank = W.plank;
        var roof = Kit.Shingle("#5a3a8a");
        var brew = M.Std(0x4aff8a, emissive: 0x20c060, emissiveIntensity: 1.4f, rough: .2f);
        var pink = M.Std(0xff5ac0, emissive: 0xc02080, rough: .2f); var blue = M.Std(0x50b0ff, emissive: 0x1060c0, rough: .2f); var gold = M.Std(0xffd23f, emissive: 0x906000, metal: .6f, rough: .2f);
        // floor, a crooked stone back room with a tall purple witch-hat roof
        Kit.Box(g, 6.6f, .24f, 5.6f, stone, 0, .12f, 0);
        Kit.Box(g, 5.2f, 2.8f, 2.2f, stone, 0, 1.6f, -1.6f);
        foreach (var sx in new[] { -1, 1 }) { Kit.Box(g, .26f, 3.1f, .26f, wood, sx * 2.65f, 1.75f, -.45f); Kit.Box(g, .26f, 2.7f, .26f, wood, sx * 2.7f, 1.45f, 2.2f); Kit.Window(g, sx * 1.6f, 1.9f, -.46f, 0x6a3a8a, .9f); }
        Kit.Box(g, 1.2f, 2f, .1f, wood, 0, 1.25f, -.47f); Sc.Ball(.07f, gold, .35f, 1.2f, -.38f, g);
        Sc.Mesh(Geo.Cone(3.9f, 3.2f, 8), roof, g).At(0, 4.6f, -1.3f);
        Sc.Mesh(Geo.Torus(2.6f, .12f, 6, 24), gold, g).At(0, 3.9f, -1.3f).Rot(Mathf.PI / 2, 0, 0);
        var tip = Sc.Group(0, 6f, -1.3f, g); tip.Rot(0, 0, -.45f); Sc.Mesh(Geo.Cone(.7f, 1.5f, 8), roof, tip).At(0, .5f, 0); Sc.Mesh(Geo.Octahedron(.24f), gold, tip).At(0, 1.45f, 0);
        Kit.Box(g, 6f, .14f, 2f, roof, 0, 2.95f, 1.5f).Rot(.28f, 0, 0);
        // the cauldron over its fire
        var pot = Sc.Group(-1.5f, 0, 1.3f, g);
        foreach (var k in new[] { -1, 1 }) { Sc.Cyl(.08f, .08f, 1.1f, wood, 0, .34f, k * .2f, pot, 6).Rot(0, 0, k * 1.35f); }
        for (int i = 0; i < 5; i++) Sc.Mesh(Geo.Cone(.14f, .4f + i % 2 * .2f, 7), W.glow, pot).At(Mathf.Cos(i * 1.26f) * .3f, .42f, Mathf.Sin(i * 1.26f) * .3f);
        Sc.Mesh(Geo.Sphere(.85f, 20, 14, 0, TAU, Mathf.PI * .28f, Mathf.PI * .72f), W.iron, pot).At(0, 1.15f, 0);
        Sc.Mesh(Geo.Torus(.66f, .09f, 8, 24), W.iron, pot).At(0, 1.68f, 0).Rot(Mathf.PI / 2, 0, 0);
        Sc.Mesh(Geo.Circle(.62f, 24), brew, pot).At(0, 1.64f, 0).Rot(-Mathf.PI / 2, 0, 0);
        var bubbles = new List<Transform>(); for (int i = 0; i < 9; i++) bubbles.Add(Sc.Ball(.09f, brew, 0, 1.65f, 0, pot));
        // the bench: bottles, a mortar, an open book and a crystal ball
        Kit.Box(g, 2.6f, .14f, 1f, plank, 1.4f, 1.15f, 1.4f); foreach (var sx in new[] { -1, 1 }) Kit.Box(g, .14f, .9f, .8f, wood, 1.4f + sx * 1.1f, .68f, 1.4f);
        var liquid = new[] { brew, pink, blue, gold };
        for (int i = 0; i < 6; i++)
        {
            float x = .35f + i * .3f, z = i % 2 == 0 ? 1.15f : 1.35f; var l = liquid[i % 4];
            Sc.Ball(.11f, l, x, 1.34f, z, g, 1, 1 + i % 3 * .25f, 1); Sc.Cyl(.035f, .045f, .14f, l, x, 1.5f + i % 3 * .02f, z, g, 8); Sc.Cyl(.05f, .05f, .05f, wood, x, 1.6f + i % 3 * .02f, z, g, 8);
        }
        Sc.Cyl(.2f, .13f, .2f, stone, 2.3f, 1.32f, 1.6f, g, 12); Sc.Cyl(.035f, .05f, .34f, wood, 2.34f, 1.48f, 1.6f, g, 8).Rot(0, 0, -.5f);
        foreach (var k in new[] { -1, 1 }) Kit.Box(g, .34f, .05f, .46f, W.linen, .75f + k * .17f, 1.26f, 1.68f).Rot(0, 0, k * .18f);
        Sc.Cyl(.14f, .18f, .1f, gold, 1.75f, 1.27f, 1.72f, g, 12); Sc.Ball(.19f, M.Std(0xc8a0ff, emissive: 0x6040c0, rough: .05f, metal: .2f), 1.75f, 1.48f, 1.72f, g);
        // shelves of jars and hanging herbs
        for (int r = 0; r < 2; r++) { Kit.Box(g, 1.1f, .07f, .3f, wood, -2f, .9f + r * .6f, -.3f); for (int i = 0; i < 4; i++) Sc.Cyl(.09f, .09f, .22f, liquid[(i + r) % 4], -2.4f + i * .27f, 1.05f + r * .6f, -.3f, g, 8); }
        for (int i = 0; i < 6; i++) Sc.Mesh(Geo.Cone(.13f, .42f, 7), M.Std(HERBS[i + 2].col, rough: .8f), g).At(-2f + i * .8f, 2.45f, 2.25f);
        var sign = Kit.Board(g, "ALCHEMY BENCH", 0, 3.35f, 2.5f); sign.text = "Brew your herbs here";
        g.gameObject.AddComponent<Bubbles>().b = bubbles;
        g.gameObject.SetActive(false);
        return g;
    }
    // the station and its walls only exist once the bench has risen
    public void AlchemyOpen(bool open)
    {
        int i = STATIONS.FindIndex(q => q.id == "alchemy");
        if (open && i < 0) STATIONS.Add(new Station { id = "alchemy", x = ALCHEMY.x - 3.4f, z = ALCHEMY.y, r = 3.2f, n = "Alchemy bench" });
        else if (!open && i >= 0) STATIONS.RemoveAt(i);
    }
}

public class Bubbles : MonoBehaviour
{
    public List<Transform> b;
    void Update()
    {
        for (int i = 0; i < b.Count; i++)
        {
            float u = (Time.time * .7f + i * .37f) % 1;
            b[i].At(Mathf.Cos(i * 2.4f) * .4f, 1.64f + u * .9f * (i % 3 == 0 ? 1.6f : .5f), Mathf.Sin(i * 2.4f) * .4f); b[i].Sc1(Mathf.Sin(u * Mathf.PI) * (.6f + i % 3 * .3f));
        }
    }
}
