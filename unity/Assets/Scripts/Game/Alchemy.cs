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
    public static readonly Vector3 POT = new Vector3(20.7f, 0, .5f); // the cauldron in world coordinates (the bench is turned to face the street)
    public static Material potLiquid;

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
        potLiquid = M.Std(0x4aff8a, emissive: 0x20c060, emissiveIntensity: 1.4f, rough: .2f);
        Sc.Mesh(Geo.Circle(.62f, 24), potLiquid, pot).At(0, 1.64f, 0).Rot(-Mathf.PI / 2, 0, 0);
        var bubbles = new List<Transform>(); for (int i = 0; i < 9; i++) bubbles.Add(Sc.Ball(.09f, potLiquid, 0, 1.65f, 0, pot));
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
    public List<Transform> b; public static float rate = 1;
    void Update()
    {
        for (int i = 0; i < b.Count; i++)
        {
            float u = (Time.time * .7f * rate + i * .37f) % 1;
            b[i].At(Mathf.Cos(i * 2.4f) * .4f, 1.64f + u * .9f * (i % 3 == 0 ? 1.6f : .5f), Mathf.Sin(i * 2.4f) * .4f); b[i].Sc1(Mathf.Sin(u * Mathf.PI) * (.6f + i % 3 * .3f));
        }
    }
}

// Brewing: the hero walks to the cauldron, stirs it with a big spoon while the brew changes colour, and a bottle pops out.
public partial class Game
{
    Hero.Rig brewHero; Transform brewSpoon, brewSpoonIn, brewBottle; Vector2 brewFrom; float brewAcc, brewTick;

    public void StartBrew(string key)
    {
        if (ez != null || realm != "base") { S.pot[key] = State.Get(S.pot, key) + 1; HUD.Potion(key, false); return; }
        Menu.CloseStation(); Cursor.lockState = CursorLockMode.Locked;
        var B = BUFFS[key]; var col = Painter.Hex(B.c);
        brewHero = Hero.Make(S.ch ?? new Dictionary<string, object>(), null); foreach (var t in brewHero.tools) t.Vis(false);
        brewHero.root.At(me.x, 0, me.z).Sc1(HeroH()); brewFrom = new Vector2(me.x, me.z);
        var wood = M.Std(0x8a5a2c, rough: .6f);
        brewSpoon = Sc.Group(); brewSpoonIn = Sc.Group(0, 0, 0, brewSpoon); Sc.Cyl(.03f, .03f, 1.6f, wood, 0, 0, .8f, brewSpoonIn, 8).Rot(Mathf.PI / 2, 0, 0); Sc.Ball(.09f, wood, 0, 0, 1.6f, brewSpoonIn, 1, .5f, 1);
        var bm = M.Std(Rgb(col), emissive: Rgb(col), emissiveIntensity: .8f, rough: .15f); var cork = M.Std(0xc8a070, rough: .8f);
        brewBottle = Sc.Group(); Sc.Ball(.2f, bm, 0, .2f, 0, brewBottle); Sc.Cyl(.07f, .09f, .3f, bm, 0, .5f, 0, brewBottle, 8); Sc.Cyl(.08f, .08f, .08f, cork, 0, .7f, 0, brewBottle, 8); brewBottle.Vis(false);
        ez = new Ez { kind = 5, dur = 4.2f, key = key }; ezSub = ""; brewTick = 0; Sfx("creak");
    }

    void BrewTick(Ez z, float dt)
    {
        // the scene was written for 6 seconds; it plays about a third faster now and Space, E or a click skips it
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) z.t = z.dur;
        float t = Mathf.Min(6f, z.t * (6f / 4.2f)); var B = BUFFS[z.key]; var col = Painter.Hex(B.c); var pot = Village.POT;
        float sx = pot.x - 1.35f, sz = pot.z, walk = Smooth(Mathf.Clamp01(t / 1.1f)), hh = HeroH();
        var r = brewHero.root; float px = Mathf.Lerp(brewFrom.x, sx, walk), pz = Mathf.Lerp(brewFrom.y, sz, walk);
        float yawWalk = Mathf.Atan2(sx - brewFrom.x, sz - brewFrom.y), yaw = t < 1.1f ? Mathf.LerpAngle(yawWalk * Mathf.Rad2Deg, 90, Mathf.Clamp01((t - .7f) / .4f)) * Mathf.Deg2Rad : Mathf.PI / 2;
        r.At(px, 0, pz).RotY(yaw); r.Sc1(hh);
        float step = t < 1.1f ? Mathf.Sin(t * 14) * .7f : 0; brewHero.legL.localRotation = R.EulerXYZ(step, 0, 0); brewHero.legR.localRotation = R.EulerXYZ(-step, 0, 0);
        float stir = Mathf.Clamp01((t - 1.1f) / .4f) * (t < 4.4f ? 1 : Mathf.Clamp01((4.8f - t) / .4f)), a = (t - 1.1f) * 5.5f;
        float cheer = Mathf.Clamp01((t - 4.5f) / .3f);
        // arms: forward on the spoon while stirring, then both up for the bottle
        float ap = Mathf.Lerp(-.9f, -1.25f, stir) + Mathf.Sin(a) * .1f * stir; float armUp = Mathf.Lerp(ap, -2.7f, cheer);
        brewHero.armL.localRotation = R.EulerXYZ(armUp, 0, .08f); brewHero.armR.localRotation = R.EulerXYZ(armUp, 0, -.08f); brewHero.head.localRotation = R.EulerXYZ(.15f * stir, 0, 0);
        // the spoon: handle in his hands, tip circling inside the pot
        brewSpoon.Vis(t > .8f && t < 4.9f);
        var hand = V(r.localPosition.x + Mathf.Sin(yaw) * .62f * hh, 1.22f * hh + Mathf.Sin(a + 1) * .05f, r.localPosition.z + Mathf.Cos(yaw) * .62f * hh);
        var tip = V(pot.x + Mathf.Cos(a) * .3f * stir, 1.35f, pot.z + Mathf.Sin(a) * .3f * stir); if (stir < 1) tip = Vector3.Lerp(hand + V(.9f, -.3f, 0), tip, stir);
        var d = tip - hand; float L = d.magnitude, ys = Mathf.Atan2(d.x, d.z), pitch = Mathf.Atan2(-d.y, hypot(d.x, d.z));
        brewSpoon.At(hand.x, hand.y, hand.z).RotY(ys); brewSpoonIn.Rot(pitch, 0, 0); brewSpoonIn.Sc3(1, 1, L / 1.6f);
        // the brew: swirls faster, turns the colour of the potion, bubbles wildly
        float mix = Smooth(Mathf.Clamp01((t - 1.4f) / 2.6f)); Bubbles.rate = 1 + 3 * stir;
        var lc = Color.Lerp(new Color(.29f, 1f, .54f), col, mix); Village.potLiquid.SetColor("_Color", lc); Village.potLiquid.SetColor("_EmissionColor", lc * 1.2f);
        brewAcc += dt * (4 + 14 * stir); while (brewAcc >= 1) { brewAcc--; fx.Burst(pot.x + rnd(-.4f, .4f), 1.8f, pot.z + rnd(-.4f, .4f), fx.sparkMat, 1, 1.6f); }
        if ((brewTick -= dt) <= 0 && stir > .5f) { brewTick = .55f; Sfx("tick", .5f); Sfx("splash", .25f); }
        // the bottle rises out of the pot
        if (t > 4.4f)
        {
            if (!z.f1) { z.f1 = true; Sfx("power"); Sfx("perfect", 2); fx.Flare(pot.x, 1.9f, pot.z, B.c, 6, .5f); fx.Wave(pot.x, pot.z, B.c, 3); HUD.Flash(.3f); }
            float u = Mathf.Clamp01((t - 4.4f) / 1.1f); brewBottle.Vis(true); brewBottle.At(pot.x, 1.7f + Smooth(u) * 1.0f, pot.z).RotY(t * 3).Sc1(Smooth(Mathf.Clamp01(u * 3)) * 1.2f);
        }
        // the camera: from your eyes to a three-quarter view of you and the pot
        var end = V(pot.x - 3.4f, 2.4f, pot.z + 3.6f); EzLook(Vector3.Lerp(Eye(), end, Smooth(Mathf.Clamp01(t / 1.2f))), V(pot.x - .6f, 1.4f, pot.z));
        ezSub = t < 1.3f ? "" : t < 4.4f ? "Stirring the " + B.n.ToLower() + "..." : B.n + " is ready!";
        if (z.t >= z.dur)
        {
            ez = null; ezSub = null; Destroy(brewHero.root.gameObject); Destroy(brewSpoon.gameObject); Destroy(brewBottle.gameObject); brewHero = null;
            Bubbles.rate = 1; var gc = new Color(.29f, 1f, .54f); Village.potLiquid.SetColor("_Color", gc); Village.potLiquid.SetColor("_EmissionColor", gc * 1.2f);
            S.pot[z.key] = State.Get(S.pot, z.key) + 1; HUD.Potion(z.key, false); HUD.Toast("Brewed: " + B.n + " · " + B.d, 4); S.Save(); Village.I.Refresh();
        }
    }
    static int Rgb(Color c) { Color32 k = c; return k.r << 16 | k.g << 8 | k.b; }
}
