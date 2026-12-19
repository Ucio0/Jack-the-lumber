using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// The player and the main loop: a port of update() and frame() from index.html.
// All positions are in the web game's coordinates (see Sc.Root).
public class Game : MonoBehaviour
{
    public static State S = new State();
    public static string realm = "base";
    public static float clock;
    public static Game I;
    public static int Off() { return realm == "mine" ? NR : 0; }
    public static bool Open(int i) { return i >= Off() && i < Off() + NR && i - Off() <= Mathf.Min(S.level, NR - 1); }

    public class Me { public float x, z = 7, y, vx, vz, vy, yaw, pitch, bob, swing, shake, kick, stop, equip = 1, fovK, pose, stun, insp; }
    public static Me me = new Me();
    World wld; Camera cam;
    int tool; float travelCD, denyT, stepAt, cartT; Node aimT; bool sellReady; public static bool menu;
    readonly List<(Transform m, float vy, string item, float mult)> logs = new List<(Transform, float, string, float)>();
    static readonly Dictionary<string, string> REALM_NAMES = new Dictionary<string, string> { { "base", "Your base" }, { "wood", "The Forest" }, { "mine", "The Mine" } };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);
        new GameObject("Timber trail").AddComponent<Game>();
    }

    void Start()
    {
        I = this;
        wld = new World();
        var cg = new GameObject("Main Camera"); cg.tag = "MainCamera";
        cam = cg.AddComponent<Camera>(); cam.fieldOfView = 72; cam.nearClipPlane = .1f; cam.farClipPlane = 400; cam.allowHDR = true; cam.allowMSAA = true;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = C(0xac9c88);
        cg.AddComponent<PostFX>(); cg.AddComponent<AudioListener>();
        new GameObject("HUD").AddComponent<HUD>();
        wld.seaIdx = SeasonNow(); wld.ApplySeason(true);
        Travel(S.rl, true);
    }

    int SeasonNow() { return (int)(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 200 % 4); }

    // ---------- realms
    public void Travel(string r, bool quiet = false)
    {
        var prev = realm; if (r == prev && !quiet) return;
        realm = r; S.rl = r;
        foreach (var t in wld.trees) t.g.Vis(r == "wood");
        foreach (var t in wld.rocks) t.g.Vis(r == "mine");
        wld.baseObjs.Vis(r == "base"); wld.dWood.Vis(r == "wood"); wld.dMine.Vis(r == "mine");
        foreach (var q in wld.portals) q.g.Vis(q.to == "base" ? r != "base" : r == "base");
        foreach (var g in wld.gates) g.gg.Vis(r != "base" && g.D.rl == r);
        wld.gravels.Vis(r == "mine"); wld.decor.Vis(r != "mine"); wld.grass.visible = r != "mine";
        wld.floorMat.SetColor("_Color", C(ENV[r].floor));
        foreach (var l in logs) Destroy(l.m.gameObject); logs.Clear();
        me.vx = me.vz = 0; me.pitch = 0;
        if (r == "base")
        {
            if (quiet || prev == "base") { me.x = 0; me.z = 8; me.yaw = 0; }
            else { var q = prev == "mine" ? new Vector2(17, -10) : new Vector2(-17, -10); me.x = q.x * .8f; me.z = q.y * .8f; FaceTo(0, 0); }
        }
        else { me.x = 0; me.z = 5.5f; me.yaw = 0; tool = r == "mine" ? 1 : 0; me.equip = 0; me.swing = 0; }
        travelCD = 1.4f;
        if (!quiet) { HUD.Flash(.8f); HUD.Toast(REALM_NAMES[r], 2.5f); }
        wld.PaintGates();
    }
    void FaceTo(float tx, float tz) { me.yaw = Mathf.Atan2(-(tx - me.x), -(tz - me.z)); }

    // the inner fence can only be crossed at its gate
    bool Allowed(float x, float z)
    {
        float r = hypot(x, z); if (realm == "base") return r < 46; if (r <= 26.6f) return true;
        int i = World.SectorOf(x, z); if (r > ROUT || !Open(i + Off())) return false;
        return r > 27.4f || Mathf.Abs((((Mathf.Atan2(x, z) / World.DEG - 180 - SEC * i + 900) % 360 + 360) % 360) - 180) < GWD;
    }

    // ---------- economy
    float Boost() { return 1 + S.pk["gold"] * .15f; }
    int Pay()
    {
        // as in v0.1: the inventory always lists ore keys, so the ore bonuses apply to every sale
        int n = S.Bag();
        return Mathf.RoundToInt((n + S.extra) * (1 + S.up["smelt"] * .25f) * (1 + S.pk["mmarket"] * .15f) * (S.cls == "miner" ? 1.1f : 1) * Boost());
    }
    void Earn(int c) { S.coins += c; }
    bool SellAll()
    {
        if (!sellReady || S.Bag() == 0) return false;
        int c = Pay(), n = S.Bag();
        foreach (var k in new List<string>(S.inv.Keys)) S.inv[k] = 0; S.extra = 0; Earn(c);
        HUD.Toast("Sold " + n + (n == 1 ? " item" : " items") + " for " + c + " gold", 2.5f);
        return true;
    }

    // ---------- districts
    void Advance(Node t)
    {
        if (S.level > NR - 1 || t.d != Off() + S.level) return;
        var D = DIST[Off() + S.level]; if (S.prog >= D.goal) return; S.prog++;
        if (S.prog >= D.goal)
        {
            HUD.Toast("Quest complete! The " + D.n + " guardian awakens", 5); HUD.Flash(.6f);
            ClearDistrict(); // boss fights are ported in a later batch
        }
        wld.PaintGates();
    }
    void ClearDistrict()
    {
        int gi = Off() + S.level; var D = DIST[gi];
        S.level++; S.prog = 0;
        int rw = Mathf.RoundToInt(D.reward * (1 + .5f * S.rebirths) * (1 + S.pk[realm == "mine" ? "mbounty" : "wbounty"] * .25f)); Earn(rw);
        HUD.Toast(S.level > NR - 1 ? "Every district here is cleared!" : D.n + " guardian defeated! +" + rw + " coins. " + DIST[Off() + S.level].n + " is now open", 6);
        wld.PaintGates();
    }

    // ---------- chopping and mining
    float Damage(Node t, bool lucky)
    {
        string rk = t.rock ? "pick" : "axe";
        return (1 + S.up[rk] * .8f) * (1 + S.pk[t.rock ? "mblood" : "wblood"] * .08f) * (S.cls == (t.rock ? "miner" : "lumberjack") ? 1.15f : 1) * (lucky ? 2 : 1);
    }
    int DropCount(Node t) { var k = (t.rock ? ROCKS : KINDS)[t.k]; return k.drops + (Random.value < S.up["bonus"] * .1f + S.pk[t.rock ? "mharvest" : "wharvest"] * .04f ? 1 : 0); }
    float Dist(Node t) { return hypot(t.x - me.x, t.z - me.z); }

    void Strike(Node t, bool lucky)
    {
        float power = lucky ? 1.7f : 1; me.fovK = Mathf.Max(me.fovK, power);
        float dx = t.x - me.x, dz = t.z - me.z, l = hypot(dx, dz); if (l == 0) l = 1;
        t.barT = 3; me.kick = power; me.stop = lucky ? .11f : .06f;
        if (t.rock) t.sqV += 2.6f * power;
        else
        {
            t.bendV += (t.k == 1 ? .55f : t.k == 2 ? 1.5f : 1) * power;
            t.axis = Quaternion.AngleAxis(-t.rotY * Mathf.Rad2Deg, Vector3.up) * V(dz / l, 0, -dx / l);
        }
    }
    void Fell(Node t)
    {
        t.state = "falling"; t.age = 0; float dx = t.x - me.x, dz = t.z - me.z, l = hypot(dx, dz); if (l == 0) l = 1; t.dir = new Vector2(dx / l, dz / l);
        t.axis = Quaternion.AngleAxis(-t.rotY * Mathf.Rad2Deg, Vector3.up) * V(t.dir.y, 0, -t.dir.x);
        t.stump.Vis(true); S.total++; Advance(t);
    }
    void Land(Node t)
    {
        me.shake = Mathf.Max(me.shake, .5f - Dist(t) * .025f);
        if (Random.value < .04f) Gem(t.x + t.dir.x * 2, t.z + t.dir.y * 2);
        for (int i = DropCount(t); i > 0; i--) { float d = rnd(1, 6); Spill(KINDS[t.k].item, t.x + t.dir.x * d + rnd(-.6f, .6f), rnd(.6f, 1.6f), t.z + t.dir.y * d + rnd(-.6f, .6f), DIST[t.d].val); }
    }
    void Shatter(Node t)
    {
        if (Random.value < .06f) Gem(t.x, t.z);
        t.state = "stump"; t.age = 0; t.body.Vis(false); t.rubble.Vis(true); S.mined++; Advance(t);
        me.shake = Mathf.Max(me.shake, .3f - Dist(t) * .03f);
        for (int i = DropCount(t); i > 0; i--) Spill(ROCKS[t.k].item, t.x + rnd(-1, 1), rnd(.5f, 1.2f), t.z + rnd(-1, 1), DIST[t.d].val);
    }
    void Gem(float x, float z) { Spill("gem", x, 1.2f, z); HUD.Toast("Rare find! A gem, worth 40", 3); HUD.Flash(.8f); }
    void Spill(string item, float px, float py, float pz, float mult = 1)
    {
        bool ore = ITEMS[item].ore; Transform m;
        if (ore) m = Sc.Mesh(wld.chunk, item == "stone" ? wld.rockMats[0] : item == "coal" ? wld.veinMats[1] : item == "iron" ? wld.veinMats[2] : wld.gemMat);
        else { int k = item == "pine" ? 0 : item == "oak" ? 1 : 2; m = Sc.Mesh(wld.logGeo, new[] { wld.barkMats[k], wld.stumpTop, wld.stumpTop }); }
        m.At(clamp(px, -66, 66), py, clamp(pz, -66, 66)); m.RotY(rnd(0, TAU));
        logs.Add((m, rnd(1, 3), item, mult));
        while (logs.Count > 180) { Destroy(logs[0].m.gameObject); logs.RemoveAt(0); }
    }
    void Revive(Node t) { t.sq = t.sqV = 0; t.ghost = 1; t.barT = 0; t.state = "up"; t.hp = t.max; t.age = 0; t.body.Vis(true); t.rubble.Vis(false); }

    // ---------- input
    bool Key(KeyCode k) { return Input.GetKey(k); }
    void Look(float dx, float dy, float s) { me.yaw -= dx * s; me.pitch = clamp(me.pitch - dy * s, -1.2f, 1.2f); }
    void Inputs()
    {
        menu = HUD.shop;
        if (Input.GetMouseButtonDown(0) && !menu) Cursor.lockState = CursorLockMode.Locked;
        if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; HUD.shop = false; }
        if (Cursor.lockState == CursorLockMode.Locked && !menu) Look(Input.GetAxisRaw("Mouse X") * 10, -Input.GetAxisRaw("Mouse Y") * 10, .0024f);
        if (menu) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) Select(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Select(1);
        if (Input.mouseScrollDelta.y != 0) { tool = (tool + 1) % 2; me.equip = 0; }
        if (Input.GetKeyDown(KeyCode.Space) && me.y <= .02f && me.stun <= 0) { me.vy = 8.2f; me.y = .02f; }
        if (Input.GetKeyDown(KeyCode.E)) Interact();
    }
    void Select(int i) { if (i == tool) return; tool = i; me.equip = 0; me.swing = 0; }
    void Interact()
    {
        if (SellAll()) return;
        if (realm == "base" && hypot(me.x, me.z) < 6) { HUD.shop = true; Cursor.lockState = CursorLockMode.None; }
    }

    // ---------- update (game time)
    void Tick(float dt)
    {
        clock += dt; Shader.SetGlobalFloat("_TTWind", clock); me.shake = Mathf.Max(0, me.shake - dt); denyT -= dt;
        me.yaw += ((Key(KeyCode.LeftArrow) ? 1 : 0) - (Key(KeyCode.RightArrow) ? 1 : 0)) * 2.2f * dt;
        float f = (!menu && (Key(KeyCode.W) || Key(KeyCode.UpArrow)) ? 1 : 0) - (!menu && (Key(KeyCode.S) || Key(KeyCode.DownArrow)) ? 1 : 0);
        float s = (!menu && Key(KeyCode.D) ? 1 : 0) - (!menu && Key(KeyCode.A) ? 1 : 0);
        if (me.stun > 0) { me.stun -= dt; f = s = 0; }
        float l = Mathf.Max(1, hypot(f, s)), sp = (4.6f + S.up["boots"] * .45f) * (1 + S.pk["feet"] * .05f) * (Key(KeyCode.LeftShift) || Key(KeyCode.RightShift) ? 1.45f : 1);
        float sin = Mathf.Sin(me.yaw), cos = Mathf.Cos(me.yaw), k = ease(f != 0 || s != 0 ? 8 : 11, dt);
        me.vx += ((-sin * f + cos * s) / l * sp - me.vx) * k; me.vz += ((-cos * f - sin * s) / l * sp - me.vz) * k;
        float ox = me.x, oz = me.z; me.x += me.vx * dt; me.z += me.vz * dt;
        if (me.y > 0 || me.vy > 0) { me.vy -= 24 * dt; me.y = Mathf.Max(0, me.y + me.vy * dt); if (me.y == 0) me.vy = 0; }
        System.Action<float, float, float> push = (cx, cz, r) => { float dx = me.x - cx, dz = me.z - cz, d = hypot(dx, dz); if (d < r && d > 0) { me.x = cx + dx / d * r; me.z = cz + dz / d * r; } };
        if (realm == "wood") foreach (var t in wld.trees) if (t.state == "up") push(t.x, t.z, .85f * t.s);
        if (realm == "mine") foreach (var t in wld.rocks) if (t.state == "up") push(t.x, t.z, 1.35f);
        if (realm != "base") { foreach (var x in new[] { -1.8f, 0, 1.8f }) push(x, -3.8f, 1.3f); push(-1.6f, 10, .55f); push(1.6f, 10, .55f); }
        if (!Allowed(me.x, me.z))
        {
            float nx = me.x, nz = me.z; if (Allowed(nx, oz)) me.z = oz; else if (Allowed(ox, nz)) me.x = ox; else { me.x = ox; me.z = oz; }
            if (denyT <= 0 && hypot(me.x, me.z) < 28 && realm != "base" && !Open(World.SectorOf(nx, nz) + Off())) { denyT = 2.5f; HUD.Toast("Locked. Clear " + DIST[Off() + S.level].n + " first", 2); }
        }
        float v = hypot(me.vx, me.vz); me.bob += v * dt * 1.9f; if (v > 1.5f && me.bob > stepAt) stepAt = me.bob + Mathf.PI;

        // aim, chop and mine
        float fx = -Mathf.Sin(me.yaw), fz = -Mathf.Cos(me.yaw); aimT = null; float best = 1e9f;
        System.Action<Node, float, float> aim = (t, range, size) =>
        {
            if (!t.g.gameObject.activeSelf || !Open(t.d)) return;
            float dx = t.x - me.x, dz = t.z - me.z, d = hypot(dx, dz);
            if (d < range && d < best && me.pitch < (t.rock ? .3f : 1) && me.pitch > -1.2f && Mathf.Acos(clamp((dx * fx + dz * fz) / d, -1, 1)) < Mathf.Atan(size / d) + .14f) { aimT = t; best = d; }
        };
        foreach (var t in wld.trees)
        {
            if (t.state == "up")
            {
                t.age += dt; if (realm == "wood") aim(t, 2.7f, new[] { .4f, .6f, .3f }[t.k]);
                if (t.age < 3) t.top.Sc1(t.s * Mathf.Min(1, .15f + t.age * .7f));
                if (t.bend != 0 || t.bendV != 0)
                {
                    for (int i = 0; i < 3; i++) { t.bendV += (-t.bend * 170 - t.bendV * 7) * dt / 3; t.bend += t.bendV * dt / 3; }
                    if (Mathf.Abs(t.bend) < .0004f && Mathf.Abs(t.bendV) < .004f) t.bend = t.bendV = 0;
                    t.top.localRotation = AxisAngle(t.axis, t.bend * .55f);
                }
            }
            else if (t.state == "falling")
            {
                t.age += dt; float p = Mathf.Min(1, t.age / 1.9f);
                t.top.localRotation = AxisAngle(t.axis, Mathf.Pow(p, 2.7f) * 1.52f + (p < .3f ? Mathf.Sin(t.age * 38) * .008f : 0));
                if (p >= 1) { t.state = "impact"; t.age = 0; Land(t); }
            }
            else if (t.state == "impact")
            {
                t.age += dt; float q = Mathf.Min(1, t.age / .45f), gone = clamp((t.age - .45f) / .5f, 0, 1);
                t.top.localRotation = AxisAngle(t.axis, 1.52f - Mathf.Abs(Mathf.Sin(q * Mathf.PI * 2)) * .09f * (1 - q));
                t.leaves.Sc1(1 - gone * gone); t.trunk.Sc3(1 - gone, 1, 1 - gone);
                if (gone >= 1) { t.top.Vis(false); t.state = "stump"; t.age = 0; }
            }
            else { t.age += dt; if (t.age > 35 / ((1 + S.up["seeds"] * .3f) * (1 + S.pk["soil"] * .08f)) && Dist(t) > 8) wld.Grow(t); }
        }
        foreach (var t in wld.rocks)
        {
            if (t.state == "up")
            {
                t.age += dt; if (realm == "mine") aim(t, 2.9f, .8f);
                if (t.sq != 0 || t.sqV != 0)
                {
                    for (int i = 0; i < 3; i++) { t.sqV += (-t.sq * 330 - t.sqV * 11) * dt / 3; t.sq += t.sqV * dt / 3; }
                    if (Mathf.Abs(t.sq) < .001f && Mathf.Abs(t.sqV) < .01f) t.sq = t.sqV = 0;
                }
                float g = t.age < 1.5f ? Mathf.Min(1, .2f + t.age * .6f) : 1;
                t.body.Sc3(g * (1 + t.sq * .6f), g * (1 - t.sq), g * (1 + t.sq * .6f)); t.body.At(Mathf.Sin(clock * 75) * t.sq * .12f, 0, 0);
            }
            else { t.age += dt; if (t.age > 40 / ((1 + S.up["geo"] * .3f) * (1 + S.pk["soil"] * .08f)) && Dist(t) > 8) Revive(t); }
        }
        float was = me.swing; bool right = aimT != null && me.stun <= 0 && tool == (aimT.rock ? 1 : 0);
        if (right && !menu)
        {
            if (me.stop > 0) me.stop -= dt; else me.swing += dt * 1.4f * (1 + S.up["swing"] * .1f);
            if (Mathf.Floor(me.swing - .68f) > Mathf.Floor(was - .68f))
            {
                var t = aimT; bool lucky = Random.value < S.up["luck"] * .08f + S.pk[t.rock ? "mcrit" : "wcrit"] * .03f;
                float dmg = Damage(t, lucky); t.hp -= dmg; me.shake = lucky ? .24f : .13f;
                HUD.Floater((lucky ? "LUCKY! " : "") + "-" + Mathf.Round(dmg * 10) / 10, lucky ? Painter.Hex("#ffd23f") : Color.white);
                Strike(t, lucky);
                if (t.hp <= 0) { if (t.rock) Shatter(t); else Fell(t); }
            }
        }
        else { me.swing = 0; if (aimT != null && denyT <= 0) denyT = 2.5f; }

        // gather
        float reach = 1.9f + S.up["reach"] * .55f;
        for (int i = logs.Count - 1; i >= 0; i--)
        {
            var g = logs[i]; var p = g.m.localPosition;
            if (p.y > .18f || g.vy > 0) { g.vy -= 12 * dt; p.y = Mathf.Max(.18f, p.y + g.vy * dt); if (p.y == .18f) g.vy = 0; }
            float d = hypot(p.x - me.x, p.z - me.z);
            if (S.Bag() < S.Cap() && d < reach)
            {
                float m = Mathf.Min(1, dt * (5 + 9 / (d + .3f))); p.x += (me.x - p.x) * m; p.z += (me.z - p.z) * m; p.y += (.8f - p.y) * m;
                if (hypot(p.x - me.x, p.z - me.z) < .5f)
                {
                    S.inv[g.item]++; S.extra += ITEMS[g.item].v * ((g.mult == 0 ? 1 : g.mult) - 1);
                    Destroy(g.m.gameObject); logs.RemoveAt(i); HUD.Floater("+1 " + ITEMS[g.item].n, g.item == "gem" ? Painter.Hex("#7fe8ff") : Color.white, .66f);
                    continue;
                }
            }
            g.m.localPosition = p; logs[i] = g;
        }
        sellReady = realm != "base" && S.Bag() > 0 && hypot(me.x, me.z) < 6 && !menu;
        HUD.prompt = sellReady ? "Sell all your resources for " + Pay() + " gold, press E" : realm == "base" && hypot(me.x, me.z) < 6 && !menu ? "Press E: Shop (temporary until the village is ported)" : null;
        cartT -= dt;
        if (S.up["cart"] > 0 && S.Bag() >= S.Cap() && cartT <= 0 && hypot(me.x, me.z) >= 6)
        {
            float rr = .5f + .125f * S.up["cart"]; int c = Mathf.RoundToInt(Pay() * rr), n = S.Bag();
            foreach (var key in new List<string>(S.inv.Keys)) S.inv[key] = 0; S.extra = 0; Earn(c); cartT = 4; HUD.Floater("Cart sold " + n + " for " + c, Painter.Hex("#9fe8ff"), .5f);
        }
        // portals
        foreach (var q in wld.portals) if (q.g.gameObject.activeSelf) q.disc.localRotation *= Quaternion.AngleAxis(dt * .8f * Mathf.Rad2Deg, Vector3.forward);
        if (travelCD > 0) travelCD -= dt;
        else foreach (var q in wld.portals) if (q.g.gameObject.activeSelf && hypot(me.x - q.x, me.z - q.z) < 1.5f) { Travel(q.to); break; }
        wld.FogTick();
        int n2 = SeasonNow(); if (n2 != wld.seaIdx) { wld.seaIdx = n2; wld.ApplySeason(false); }
        wld.SeasonTick(dt, V(me.x, 0, me.z));
    }

    // ---------- frame: camera and light
    void Update()
    {
        float rdt = Mathf.Clamp(Time.unscaledDeltaTime, 0, .05f), dt = rdt;
        Inputs();
        me.fovK *= Mathf.Exp(-9 * rdt);
        Tick(dt);
        float v = hypot(me.vx, me.vz), amt = Mathf.Min(1, v / 5), q = me.shake * .12f;
        me.kick *= Mathf.Exp(-9 * dt);
        var cp = V(me.x + Mathf.Sin(clock * 71) * q * .6f, 1.7f + me.y + Mathf.Sin(me.bob * 2) * .045f * amt + Mathf.Sin(clock * 89) * q * .6f, me.z);
        var cr = EulerYXZ(me.pitch + me.kick * .022f * Mathf.Cos(me.kick * 5), me.yaw, Mathf.Sin(me.bob) * .006f * amt + Mathf.Sin(clock * 53) * q * .12f);
        cam.transform.SetPositionAndRotation(R.W(cp), R.W(cr));
        float fov = 72 - me.fovK * 2.6f; if (Mathf.Abs(cam.fieldOfView - fov) > .1f) cam.fieldOfView += (fov - cam.fieldOfView) * ease(12, dt);
        World.I.sky.localPosition = cp;
        var sunPos = World.sunDir * 55 + cp; var target = V(me.x, 0, me.z);
        World.I.sun.transform.rotation = Quaternion.LookRotation(R.W(target - sunPos));
        World.I.grass.Draw();
    }
}
