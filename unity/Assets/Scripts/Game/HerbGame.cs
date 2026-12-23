using System;
using System.Collections.Generic;
using UnityEngine;
using static Data;
using static R;
using Random = UnityEngine.Random;

// The botanist: unlocking the herb realm, the sealed portal in the base and cutting herbs.
public partial class Game
{
    public const int SICKLE = 5; // tool number (0 axe, 1 pickaxe)
    public const int NEED_PTS = 50, NEED_BOSSES = 5;
    public static int ToolOf(Node t) { return t.dig ? SHOVEL : t.herb ? SICKLE : t.rock ? 1 : 0; }
    public static string RelicName(int gi) { return DIST[gi].bn + " " + RELIC_N[gi % 6]; }

    // ---------- unlocking
    static bool HerbReady() { return S.rebirths >= 1 && S.pts >= NEED_PTS && S.bestW >= NEED_BOSSES && S.bestM >= NEED_BOSSES; }
    public void CheckHerb()
    {
        if (S.herbOpen != 0 || !HerbReady()) return;
        S.herbOpen = 1; S.Save(); HerbGateSync();
        HUD.Toast("Something stirs in your base: a new portal can be opened!", 7); Sfx("power");
    }
    public string HerbNeeds()
    {
        return "Sealed. Prestige once (" + Mathf.Min(1, S.rebirths) + "/1), earn " + NEED_PTS + " prestige points (" + Mathf.Min(NEED_PTS, S.pts) + "), beat " + NEED_BOSSES + " bosses in the Forest (" + Mathf.Min(NEED_BOSSES, S.bestW) + ") and the Mine (" + Mathf.Min(NEED_BOSSES, S.bestM) + ")";
    }

    // ---------- the portal in the base: a big X and the requirements until it opens
    World.Portal herbGate; Transform herbX, herbBench; readonly List<Label> herbSigns = new List<Label>();
    float openT = -1; bool benchShown;
    void BuildHerbGate()
    {
        herbGate = wld.portals.Find(q => q.to == "herb");
        herbX = Sc.Group(0, 2f, .45f, herbGate.g);
        var red = M.Std(0xd8262a, emissive: 0x80100c, rough: .5f);
        foreach (var k in new[] { -1, 1 }) foreach (var z in new[] { .06f, -.9f }) Sc.Box(.34f, 4.7f, .14f, red, 0, 0, z, herbX).Rot(0, 0, k * .72f);
        for (int i = 0; i < 4; i++) herbSigns.Add(Label.Make("locked", herbGate.g, new Vector3(0, 6.6f - i * .42f, 0), i == 0 ? .42f : .3f));
        herbBench = vil.BuildAlchemy();
        HerbGateSync();
    }
    public void HerbGateSync()
    {
        if (herbGate == null) return;
        bool shut = S.herbOpen == 0 || S.herbSeen == 0;
        if (openT < 0)
        {
            herbX.Vis(shut); herbX.Sc1(1); herbX.At(0, 2f, .45f); herbGate.disc.Vis(!shut); herbGate.disc.Sc1(1);
            herbBench.Vis(realm == "base" && !shut); herbBench.localScale = Vector3.one; herbBench.localPosition = new Vector3(Village.ALCHEMY.x, 0, Village.ALCHEMY.y);
        }
        string Tick(bool ok) { return ok ? "  ✔" : ""; }
        string[] txt = { "THE HERB WILDS ARE LOCKED",
            "Prestige once (" + Mathf.Min(1, S.rebirths) + "/1)" + Tick(S.rebirths >= 1),
            "Prestige points earned: " + Mathf.Min(NEED_PTS, S.pts) + "/" + NEED_PTS + Tick(S.pts >= NEED_PTS),
            "Bosses beaten: Forest " + Mathf.Min(NEED_BOSSES, S.bestW) + "/" + NEED_BOSSES + " · Mine " + Mathf.Min(NEED_BOSSES, S.bestM) + "/" + NEED_BOSSES + Tick(S.bestW >= NEED_BOSSES && S.bestM >= NEED_BOSSES) };
        for (int i = 0; i < 4; i++) { herbSigns[i].Set(txt[i], i == 0 ? Painter.Hex("#ff7a6a") : Color.white); herbSigns[i].gameObject.SetActive(shut); }
        herbGate.label.gameObject.SetActive(!shut);
        if (realm == "base") vil.AlchemyOpen(!shut);
    }
    // a few seconds in the base: the X breaks, the portal swirls open, then the alchemy bench rises
    void HerbGateTick(float dt)
    {
        if (openT < 0)
        {
            if (realm != "base" || S.herbOpen == 0 || S.herbSeen != 0 || menu || Overlay.Any) return;
            openT = 0; benchShown = false; me.x = 1; me.z = -6; me.y = 0; travelCD = 9;
            HUD.Toast("The sealed portal is opening!", 4); Sfx("creak");
        }
        float was = openT; openT += dt; me.stun = .2f; me.vx = me.vz = 0;
        var gate = World.HERB_GATE; var bench = Village.ALCHEMY;
        var look = openT < 4.5f ? gate : bench;
        float want = Mathf.Atan2(-(look.x - me.x), -(look.y - me.z));
        me.yaw = Mathf.LerpAngle(me.yaw * Mathf.Rad2Deg, want * Mathf.Rad2Deg, Mathf.Min(1, dt * 4)) * Mathf.Deg2Rad; me.pitch = Mathf.Lerp(me.pitch, .12f, Mathf.Min(1, dt * 3));
        if (openT < 4.5f)
        {
            float u = Mathf.Clamp01((openT - .8f) / 1.2f);
            if (openT < 2) { me.shake = Mathf.Max(me.shake, .1f); herbX.At(Mathf.Sin(openT * 60) * .06f * openT, 2f, .45f); }
            if (was < 2 && openT >= 2) { herbX.Vis(false); herbGate.disc.Vis(true); Sfx("shatter"); Sfx("power"); HUD.Flash(.8f); fx.Flare(gate.x, 2, gate.y, 0xc88aff, 7, .6f); fx.Burst(gate.x, 2.2f, gate.y, fx.sparkMat, 90, 9); fx.Wave(gate.x, gate.y, 0xb06aff, 8); foreach (var s in herbSigns) s.gameObject.SetActive(false); }
            if (openT >= 2) herbGate.disc.Sc1(Mathf.Clamp01((openT - 2) / 1.6f));
            if (openT >= 2 && Random.value < .5f) fx.Burst(gate.x + rnd(-1.5f, 1.5f), rnd(.3f, 3.6f), gate.y, fx.leafFall[0], 3, 2.5f);
        }
        else
        {
            if (!benchShown) { benchShown = true; herbBench.Vis(true); HUD.Toast("A new building rises: the Alchemy Bench", 4); Sfx("creak"); }
            float u = Mathf.Clamp01((openT - 4.8f) / 2.6f), e = 1 - (1 - u) * (1 - u);
            herbBench.localPosition = new Vector3(bench.x + (u < 1 ? Mathf.Sin(openT * 50) * .05f : 0), -5.5f * (1 - e), bench.y);
            if (u < 1) { me.shake = Mathf.Max(me.shake, .12f); if (Random.value < .7f) fx.Dust(bench.x + rnd(-3, 3), .3f, bench.y + rnd(-3, 3), 3, 0xb89a70, 1.4f, .6f); }
            if (was < 7.4f && openT >= 7.4f) { Sfx("buy"); Sfx("power"); HUD.Flash(.6f); fx.Flare(bench.x, 2, bench.y, 0x8affb0, 6, .5f); fx.Burst(bench.x, 3, bench.y, fx.sparkMat, 60, 7); fx.Wave(bench.x, bench.y, 0x8affb0, 7); }
        }
        if (openT >= 8.2f) { openT = -1; S.herbSeen = 1; S.Save(); HerbGateSync(); HUD.Toast("The Botanist class is unlocked! Pick it in Settings > class, or walk through the new portal", 7); }
    }

    // ---------- cutting herbs
    void HerbStrike(Node t, bool lucky)
    {
        float dx = t.x - me.x, dz = t.z - me.z, l = hypot(dx, dz); if (l == 0) l = 1;
        float power = lucky ? 1.7f : 1; me.fovK = Mathf.Max(me.fovK, power); me.kick = power * .7f; me.stop = lucky ? .09f : .045f;
        t.barT = t.healT = 3; t.bump = 1; t.bendV += 2.4f * power;
        t.axis = Quaternion.AngleAxis(-t.rotY * Mathf.Rad2Deg, Vector3.up) * V(dz / l, 0, -dx / l);
        int col = t.Kd.col; float hx = t.x - dx / l * .3f, hz = t.z - dz / l * .3f;
        fx.Flare(hx, .8f, hz, lucky ? 0xffd23f : col, lucky ? 1.4f : .8f, .18f); fx.Wave(hx, hz, col, lucky ? 1.5f : .9f);
        fx.Burst(hx, .9f, hz, fx.leafFall[0], lucky ? 18 : 10, 2.6f); fx.Dust(hx, .7f, hz, 2, col, .4f, .1f);
        for (int i = 0; i < 6; i++) fx.Dust(t.x + Mathf.Cos(i * 1.047f) * .45f, .12f, t.z + Mathf.Sin(i * 1.047f) * .45f, 2, 0x6a4c30, .45f, .12f); // turned earth round the root
    }
    public void HerbCut(Node t, bool own = false, bool carried = false)
    {
        float dx = t.x - me.x, dz = t.z - me.z, l = hypot(dx, dz); if (l == 0) l = 1;
        t.state = "falling"; t.age = 0; t.carried = carried; t.axis = Quaternion.AngleAxis(-t.rotY * Mathf.Rad2Deg, Vector3.up) * V(dz / l, 0, -dx / l);
        t.stump.Vis(true); S.picked++; Advance(t); Sfx("snip", Near(t));
        if (own) Reward(t);
    }
    void HerbLand(Node t)
    {
        fx.Dust(t.x, .3f, t.z, 8, 0x8aa860, 1, .4f); fx.Burst(t.x, .6f, t.z, fx.leafFall[0], 20, 3); fx.Wave(t.x, t.z, t.Kd.col, 2);
        if (t.carried) { t.carried = false; return; }
        if (Random.value < .03f) Gem(t.x, t.z);
        for (int i = DropCount(t); i > 0; i--) Spill(t.Kd.item, t.x + rnd(-.5f, .5f), rnd(.4f, .8f), t.z + rnd(-.5f, .5f), DIST[t.d].val);
    }
    public void RegrowHerb(Node t) { wld.GrowHerb(t); }
    void HerbTick(float dt, Action<Node, float, float> aim)
    {
        foreach (var t in wld.herbs)
        {
            if (t.state == "up")
            {
                t.age += dt; if (realm == "herb") aim(t, 2.8f, .5f * t.s);
                if (t.age < 2) t.top.Sc1(t.s * Mathf.Min(1, .15f + t.age * .7f)); else if (t.age < 2.2f) t.top.Sc1(t.s);
                if (t.bend != 0 || t.bendV != 0)
                {
                    for (int i = 0; i < 3; i++) { t.bendV += (-t.bend * 190 - t.bendV * 8) * dt / 3; t.bend += t.bendV * dt / 3; }
                    if (Mathf.Abs(t.bend) < .0004f && Mathf.Abs(t.bendV) < .004f) t.bend = t.bendV = 0;
                    t.top.localRotation = AxisAngle(t.axis, t.bend);
                }
            }
            else if (t.state == "falling") // cut at the foot: it hops, tips over and shrivels
            {
                t.age += dt; float p = Mathf.Min(1, t.age / .7f);
                t.top.localRotation = AxisAngle(t.axis, p * p * 1.5f); t.top.At(0, Mathf.Sin(p * Mathf.PI) * .45f, 0);
                if (p > .7f) t.top.Sc1(t.s * (1 - (p - .7f) / .3f));
                if (p >= 1) { t.state = "stump"; t.age = 0; t.top.Vis(false); t.top.At(0, 0, 0); HerbLand(t); }
            }
            else if (t.state != "absorbed") { t.age += dt; if (t.age > 30 / ((1 + S.up["compost"] * .3f) * (1 + S.pk["soil"] * .08f)) && Dist(t) > 8) wld.GrowHerb(t); }
        }
    }
}
