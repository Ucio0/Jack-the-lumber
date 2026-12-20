using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// Throwing the tool (G) and the grappling hook (3) from index.html.
public partial class Game
{
    public class Hook { public float x, y, z, stand, t, fly, rs, d0; public bool boss; }
    class Thrown { public Transform g, inner; public Vector3 v; public float life, spin; public bool pick, back; }
    public static Hook hook; public static float hookCD, hookMax = 3, throwCD, throwMax = 1.1f; float hookBoss;
    readonly List<Thrown> thrown = new List<Thrown>();
    Transform hookRope, hookHead; Material metalMat;
    // the camera in web coordinates, kept from the last frame
    Vector3 camP; Quaternion camQ = Quaternion.identity;
    Vector3 CamDir() { return camQ * Vector3.back; }

    float HookRange() { return 22 + S.up["grapr"] * 5; }
    float HookCool() { return Mathf.Max(1, 3 - S.up["grapcd"] * .35f); }

    void ToolsInit()
    {
        if (hookRope != null) return;
        metalMat = M.Std(0xc9d0d6, metal: .85f, rough: .3f);
        hookRope = Sc.Mesh(Geo.Cylinder(.022f, .022f, 1, 6), M.Std(0xb08a52, rough: .8f), null, false);
        hookHead = Sc.Group(); Sc.Mesh(Geo.Cone(.07f, .22f, 6), metalMat, hookHead, false);
        var c = Sc.Mesh(Geo.Torus(.07f, .016f, 6, 12, Mathf.PI * 1.4f), metalMat, hookHead, false); c.At(0, -.1f, 0); c.RotY(Mathf.PI / 2);
        hookRope.Vis(false); hookHead.Vis(false);
    }

    public void Grapple()
    {
        if (menu || cine != null || me.stun > 0 || hook != null) return; ToolsInit();
        if (hookCD > 0) { Sfx("deny"); return; }
        Vector3 d = CamDir(), o = camP; float R_ = HookRange(), ba = .2f; Hook best = null;
        System.Action<float, float, float, bool, float> cand = (x, y, z, boss, stand) =>
        {
            var v = V(x - o.x, y - o.y, z - o.z); float l = v.magnitude; if (l > R_ || l < 2) return;
            float a = Vector3.Angle(v / l, d) * Mathf.Deg2Rad; if (a < ba) { ba = a; best = new Hook { x = x, y = y, z = z, boss = boss, stand = stand }; }
        };
        if (bs != null && !bs.dead) cand(bs.x, bs.hy * .8f, bs.z, true, bs.r + 1.2f);
        if (realm != "base") foreach (var t in realm == "wood" ? wld.trees : wld.rocks) if (t.state == "up" && t.g.gameObject.activeSelf && Open(t.d) && Allowed(t.x, t.z)) cand(t.x, t.rock ? 1.4f : 4, t.z, false, 1.6f);
        if (best == null && d.y < -.05f) { float l = o.y / -d.y; if (l <= R_ && l > 3) { float gx = o.x + d.x * l, gz = o.z + d.z * l; if (Allowed(gx, gz)) best = new Hook { x = gx, y = 0, z = gz, stand = .3f }; } }
        if (best == null) { hookCD = .5f; hookMax = .5f; HUD.Toast("Nothing to hook onto in range", 1.5f); Sfx("deny"); return; }
        me.insp = 0; hook = best; Sfx("hookThrow"); hookCD = hookMax = HookCool(); Sfx("creak"); HUD.Flash(.15f);
    }
    void HookVis(Hook h, float p)
    {
        var hand = camP + camQ * V(.35f, -.3f, -.6f); var end = V(h.x, h.y, h.z); if (p < 1) end = Vector3.Lerp(hand, end, p);
        var dir = end - hand; float L = dir.magnitude; if (L < .01f) L = .01f; dir /= L;
        var q = Quaternion.FromToRotation(Vector3.up, dir);
        hookRope.localPosition = hand + dir * (L / 2); hookRope.localScale = V(1, L, 1); hookRope.localRotation = q;
        hookHead.localPosition = end; hookHead.localRotation = q; hookRope.Vis(true); hookHead.Vis(true);
    }
    void HookStep(float dt)
    {
        var h = hook;
        if (h.fly < .2f)
        {
            h.fly += dt; me.vx *= .8f; me.vz *= .8f; HookVis(h, Mathf.Min(1, h.fly / .2f));
            if (h.fly >= .2f) { Sfx("hookHit"); me.shake = Mathf.Max(me.shake, .15f); }
            return;
        }
        HookVis(h, 1); if ((h.rs -= dt) <= 0) { h.rs = .11f; Sfx("reel"); }
        h.t += dt; float tx = h.x, tz = h.z, ty = Mathf.Max(0, Mathf.Min(8, h.y - 1.5f)), dx = tx - me.x, dz = tz - me.z, dh = hypot(dx, dz);
        if (h.d0 == 0) h.d0 = Mathf.Max(1, dh);
        // glide: ease into speed, arc up over the middle of the trip, ease out at the end
        float prog = 1 - Mathf.Clamp01(dh / h.d0), dy = ty + 1.6f * Mathf.Sin(Mathf.PI * prog) * Mathf.Clamp01(h.d0 / 12) - me.y, len = hypot(dh, dy);
        if (len <= h.stand + .6f || h.t > 1.6f) { hook = null; float l = dh == 0 ? 1 : dh; me.vx = dx / l * 5; me.vz = dz / l * 5; me.vy = h.y > 1 ? 2 : 0; if (h.boss) hookBoss = 1.6f; return; }
        float sp = Mathf.Min(36, 10 + 70 * h.t) * Mathf.Min(1, .35f + len / 6), dhn = dh == 0 ? 1 : dh, step = Mathf.Min(len, sp * dt);
        var nx = me.x + dx / dhn * step * dh / len; var nz = me.z + dz / dhn * step * dh / len;
        if (!Allowed(nx, nz)) { hook = null; me.vx = me.vz = me.vy = 0; return; }
        me.vx = dx / dhn * sp * dh / len; me.vz = dz / dhn * sp * dh / len; if (dh < h.stand) me.vx = me.vz = 0;
        me.y = Mathf.Max(0, me.y + dy / len * step); me.vy = 0; me.fovK = Mathf.Max(me.fovK, 2);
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
        if (hook == null && hookRope != null && hookRope.gameObject.activeSelf) { hookRope.Vis(false); hookHead.Vis(false); }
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
                        if (t.hp <= 0) { if (t.rock) Shatter(t, false, true); else Fell(t, true); }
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
