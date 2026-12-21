using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// Throwing the tool (G) and the grappling hook (3) from index.html.
public partial class Game
{
    // x, y, z: where the hook bit; fly/flyT: the throw out; taut: rope sag (0 slack, 1 tight); hb/pb: a worker or pet it follows
    public class Hook { public float x, y, z, stand, t, fly, flyT, taut, rs, d0; public bool boss; public Helper hb; public PetBody pb; }
    class Thrown { public Transform g, inner; public Vector3 v; public float life, spin; public bool pick, back; }
    public static Hook hook; public static float hookCD, hookMax = 3, throwCD, throwMax = 1.1f; float hookBoss;
    readonly List<Thrown> thrown = new List<Thrown>();
    public static bool fling; // after a hook release you keep your momentum until you land
    Transform hookHead; LineRenderer hookRope; Material metalMat; const int ROPE = 14;
    // the camera in web coordinates, kept from the last frame
    Vector3 camP; Quaternion camQ = Quaternion.identity;
    Vector3 CamDir() { return camQ * Vector3.back; }

    // distance along a ray (d normalised) to an upright cylinder or a sphere, or -1 when missed or inside
    static float RayCyl(Vector3 o, Vector3 d, float cx, float cz, float r, float y0, float y1)
    {
        float ox = o.x - cx, oz = o.z - cz, a = d.x * d.x + d.z * d.z, b = ox * d.x + oz * d.z, c = ox * ox + oz * oz - r * r;
        if (c <= 0 || a < 1e-6f) return -1; float disc = b * b - a * c; if (disc < 0) return -1;
        float t = (-b - Mathf.Sqrt(disc)) / a, y = o.y + d.y * t; return t > 0 && y >= y0 && y <= y1 ? t : -1;
    }
    static float RaySph(Vector3 o, Vector3 d, Vector3 c, float r)
    {
        var oc = o - c; float b = Vector3.Dot(oc, d), q = oc.sqrMagnitude - r * r; if (q <= 0) return -1;
        float disc = b * b - q; if (disc < 0) return -1; float t = -b - Mathf.Sqrt(disc); return t > 0 ? t : -1;
    }
    float HookRange() { return 22 + S.up["grapr"] * 5; }
    float HookCool() { return Mathf.Max(1, 3 - S.up["grapcd"] * .35f); }

    void ToolsInit()
    {
        if (hookRope != null) return;
        metalMat = M.Std(0xc9d0d6, metal: .85f, rough: .3f);
        hookRope = Sc.Group().gameObject.AddComponent<LineRenderer>(); hookRope.useWorldSpace = false; hookRope.positionCount = ROPE;
        hookRope.widthMultiplier = .035f; hookRope.numCapVertices = 2; hookRope.material = M.Std(0xb08a52, rough: .8f, doubleSide: true); hookRope.generateLightingData = true;
        hookRope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hookHead = Sc.Group(); Sc.Mesh(Geo.Cone(.07f, .22f, 6), metalMat, hookHead, false);
        var c = Sc.Mesh(Geo.Torus(.07f, .016f, 6, 12, Mathf.PI * 1.4f), metalMat, hookHead, false); c.At(0, -.1f, 0); c.RotY(Mathf.PI / 2);
        hookRope.enabled = false; hookHead.Vis(false);
    }

    public void Grapple()
    {
        if (menu || cine != null || me.stun > 0 || hook != null) return; ToolsInit();
        if (hookCD > 0) { Sfx("deny"); return; }
        // the hook goes exactly where the crosshair ray first touches something
        Vector3 d = CamDir(), o = camP; float R_ = HookRange(), bt = R_; Hook best = null;
        System.Func<float, float, Hook> take = (t, stand) =>
        {
            if (t < 1.5f || t >= bt) return null; bt = t; var p = o + d * t;
            return best = new Hook { x = p.x, y = p.y, z = p.z, stand = stand };
        };
        Hook h;
        if (bs != null && !bs.dead && (h = take(RayCyl(o, d, bs.x, bs.z, bs.r, 0, bs.hy * 1.5f), 1.2f)) != null) h.boss = true;
        if (realm == "wood") foreach (var t in wld.trees) { if (t.state == "up" && t.g.gameObject.activeSelf && Open(t.d) && Allowed(t.x, t.z)) take(RayCyl(o, d, t.x, t.z, .55f * t.s, 0, 10 * t.s), .9f); }
        if (realm == "mine") foreach (var t in wld.rocks) { if (t.state == "up" && t.g.gameObject.activeSelf && Open(t.d) && Allowed(t.x, t.z)) take(RaySph(o, d, V(t.x, .7f, t.z), 1.35f), .9f); }
        // buildings: the village in the base, the camp and depot elsewhere (same shapes the player bumps into)
        System.Action<float, float, float> bld = (cx, cz, r) => take(RayCyl(o, d, cx, cz, r, 0, r > 2 ? 5 : 3), .8f);
        if (realm == "base") vil.Collide(bld); else { foreach (var x in new[] { -1.8f, 0, 1.8f }) bld(x, -3.8f, 1.3f); }
        // pets and workers: the hook sticks to them and you fly to them, following if they move
        if (pet != null && (h = take(RaySph(o, d, V(pet.x, .45f, pet.z), .55f), 1.2f)) != null) h.pb = pet;
        foreach (var b in helpers) if (b.g.gameObject.activeInHierarchy && (h = take(RayCyl(o, d, b.x, b.z, .45f, 0, 2), 1.2f)) != null) h.hb = b;
        if (best == null && d.y < -.05f) { float l = o.y / -d.y; if (l <= R_ && l > 3) { float gx = o.x + d.x * l, gz = o.z + d.z * l; if (Allowed(gx, gz)) best = new Hook { x = gx, y = 0, z = gz, stand = .3f }; } }
        if (best == null) { hookCD = .5f; hookMax = .5f; HUD.Toast("Nothing to hook onto in range", 1.5f); Sfx("deny"); return; }
        best.flyT = Mathf.Clamp(Vector3.Distance(o, V(best.x, best.y, best.z)) / 60, .1f, .35f);
        me.insp = 0; hook = best; Sfx("hookThrow"); hookCD = hookMax = HookCool(); Sfx("creak"); HUD.Flash(.15f);
    }
    // Space while hooked: let go and keep your speed (mid-air too); during the throw it just reels back in
    public void HookCancel()
    {
        if (hook == null) return; bool out_ = hook.fly < hook.flyT; hook = null; Sfx("step");
        if (out_ || me.y <= 0) return;
        me.vy = Mathf.Max(me.vy, 0) + 2.5f; fling = true;
    }
    // rope from the hand to the hook: sags and wiggles while slack, pulls straight once it bites
    void HookVis(Hook h, float p)
    {
        var hand = camP + camQ * V(.35f, -.3f, -.6f); var end = V(h.x, h.y, h.z); if (p < 1) end = Vector3.Lerp(hand, end, p);
        var dir = end - hand; float L = dir.magnitude; if (L < .01f) L = .01f; dir /= L;
        var side = Vector3.Cross(dir, Vector3.up); if (side.sqrMagnitude < 1e-4f) side = Vector3.right; side.Normalize();
        float slack = 1 - h.taut, sag = slack * Mathf.Min(1.2f, L * .12f), wav = slack * Mathf.Min(.25f, L * .03f);
        for (int i = 0; i < ROPE; i++)
        {
            float u = i / (float)(ROPE - 1), env = Mathf.Sin(Mathf.PI * u);
            hookRope.SetPosition(i, hand + dir * (L * u) + Vector3.down * (sag * env) + side * (wav * env * Mathf.Sin(u * 9 - clock * 22)));
        }
        hookHead.localPosition = end; hookHead.localRotation = Quaternion.FromToRotation(Vector3.up, dir); hookRope.enabled = true; hookHead.Vis(true);
    }
    void HookStep(float dt)
    {
        var h = hook;
        if (h.fly < h.flyT)
        {
            h.fly += dt; me.vx *= .85f; me.vz *= .85f; float p = Mathf.Min(1, h.fly / h.flyT); HookVis(h, 1 - (1 - p) * (1 - p) * (1 - p));
            if (h.fly >= h.flyT) { Sfx("hookHit"); me.shake = Mathf.Max(me.shake, .15f); }
            return;
        }
        h.taut = Mathf.Min(1, h.taut + dt * 7); if ((h.rs -= dt) <= 0) { h.rs = .11f; Sfx("reel"); }
        h.t += dt;
        if (h.pb != null || h.hb != null)
        {   // stuck to a pet or worker: the hook rides along with them
            if ((h.pb != null && h.pb != pet) || (h.hb != null && (!helpers.Contains(h.hb) || !h.hb.g.gameObject.activeInHierarchy))) { hook = null; return; }
            float nx = h.pb != null ? h.pb.x : h.hb.x, nz = h.pb != null ? h.pb.z : h.hb.z; h.d0 += hypot(nx - h.x, nz - h.z); h.x = nx; h.z = nz;
        }
        HookVis(h, 1);
        float tx = h.x, tz = h.z, ty = Mathf.Max(0, Mathf.Min(8, h.y - 1.5f)), dx = tx - me.x, dz = tz - me.z, dh = hypot(dx, dz);
        if (h.d0 == 0) h.d0 = Mathf.Max(1, dh);
        // glide: speed ramps up, path arcs over the middle of the trip; velocity is eased so turns and stops are smooth
        float prog = 1 - Mathf.Clamp01(dh / h.d0), dy = ty + 1.6f * Mathf.Sin(Mathf.PI * prog) * Mathf.Clamp01(h.d0 / 12) - me.y, len = hypot(dh, dy);
        if (len <= h.stand + .6f || h.t > 1.8f)
        {   // arrive: keep some of the swing so it flows into walking
            hook = null; me.vx *= .45f; me.vz *= .45f; me.vy = h.y > 1 ? 3 : Mathf.Max(me.vy * .5f, 0); fling = me.y > 0; if (h.boss) hookBoss = 1.6f; return;
        }
        float sp = Mathf.Min(34, 10 + 60 * h.t) * Mathf.Min(1, .35f + len / 6), k = ease(14, dt);
        var want = V(dx, dy, dz) / len * sp; if (dh < h.stand) want.x = want.z = 0;
        me.vx += (want.x - me.vx) * k; me.vz += (want.z - me.vz) * k; me.vy += (want.y - me.vy) * k;
        if (!Allowed(me.x + me.vx * dt, me.z + me.vz * dt)) { hook = null; me.vx = me.vz = 0; me.vy = Mathf.Min(me.vy, 0); return; }
        me.y = Mathf.Max(0, me.y + me.vy * dt); me.fovK = Mathf.Max(me.fovK, 2);
    }
    public void ThrowTool()
    {
        if (menu || cine != null || realm == "base") return; ToolsInit();
        if (throwCD > 0 || me.equip < .5f) { if (throwCD > 0) Sfx("deny"); return; }
        me.insp = 0; bool pick = tool == 1; var g = Sc.Group(); var inner = Sc.Group(0, 0, 0, g);
        Sc.Cyl(.03f, .035f, .9f, wld.beam, 0, 0, 0, inner, 8);
        if (pick) { Sc.Box(.8f, .08f, .08f, metalMat, 0, .43f, 0, inner); Sc.Box(.1f, .2f, .08f, metalMat, .38f, .36f, 0, inner); Sc.Box(.1f, .2f, .08f, metalMat, -.38f, .36f, 0, inner); }
        else Sc.Box(.05f, .34f, .4f, metalMat, 0, .34f, .2f, inner);
        var d = CamDir(); var p = camP + d * .9f; p.y -= .22f; g.localPosition = p;
        thrown.Add(new Thrown { g = g, inner = inner, v = d * 30, life = 2, pick = pick });
        throwCD = 1.1f / (1 + S.up["swing"] * .1f) / (1 + S.up["thrcd"] * .08f) / (Rules.Buff("coffee") ? 1.6f : 1); throwMax = throwCD; me.equip = -.35f; me.kick = 1; Sfx("chop");
    }

    void ThrowTick(float dt)
    {
        throwCD = Mathf.Max(0, throwCD - dt); hookCD = Mathf.Max(0, hookCD - dt); hookBoss = Mathf.Max(0, hookBoss - dt);
        if (hook == null && hookRope != null && hookRope.enabled) { hookRope.enabled = false; hookHead.Vis(false); }
        for (int i = thrown.Count - 1; i >= 0; i--)
        {
            var o = thrown[i]; var pos = o.g.localPosition; var prev = pos; o.life -= dt; o.v.y -= 7 * dt; if (o.back) { var to = new Vector3(me.x, 1.2f, me.z) - pos; o.v = to.normalized * 30; } pos += o.v * dt; o.g.localPosition = pos;
            if (o.v.sqrMagnitude > 1e-6f) o.g.localRotation = Quaternion.LookRotation(o.v); o.spin += dt * 22; o.inner.localRotation = EulerXYZ(o.spin, 0, 0);
            bool rock = o.pick; float dmg = Damage(rock, false) * 2.2f * (1 + S.up["thrdmg"] * .15f); bool hit = false; int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(prev, pos) / .6f));
            for (int k = 1; k <= n && !hit; k++)
            {
                var q = Vector3.Lerp(prev, pos, k / (float)n);
                if (bs != null && !bs.dead && bs.rock == o.pick && hypot(q.x - bs.x, q.z - bs.z) < bs.r + .4f && q.y < bs.hy * 1.5f && q.y > 0)
                { hit = true; bs.hp -= dmg; BossHit(bs, false); HUD.Floater(Mathf.Round(dmg).ToString(), Painter.Hex("#ffe08a"), HUD.vw / 2, HUD.vh * .4f, 30, -50, 700); if (bs.hp <= 0) BossDie(); break; }
                foreach (var m in minions) if (hypot(q.x - m.x, q.z - m.z) < 1 && q.y < 1.4f) { hit = true; MinionDie(m); break; }
                if (hit) break;
                var list = realm == "wood" ? wld.trees : realm == "mine" ? wld.rocks : null; if (list == null) continue;
                foreach (var t in list)
                    if (t.rock == o.pick && t.state == "up" && t.g.gameObject.activeSelf && Open(t.d) && !Blocked(t) && hypot(t.x - q.x, t.z - q.z) < (t.rock ? 1.3f : .8f * t.s) && q.y < (t.rock ? 1.8f : 6))
                    {
                        hit = true; t.hp -= dmg; Sfx(t.rock ? "pick" : "chop"); Strike(t, false, q.x, q.z);
                        if (t.hp <= 0) { if (t.rock) Shatter(t); else Fell(t, true); }
                        break;
                    }
            }
            if (hit && S.up["boom"] > 0 && !o.back) { o.back = true; o.life = 3; hit = false; }
            if (hit || (pos.y < .15f && !o.back) || o.life <= 0 || (o.back && hypot(pos.x - me.x, pos.z - me.z) < 1.2f))
            {
                if (!hit && pos.y < .15f) { fx.Dust(pos.x, .2f, pos.z, 3, 0xa89068, .6f, .2f); Sfx("step"); }
                Del(o.g); thrown.RemoveAt(i);
            }
        }
    }
}
