using System.Collections.Generic;
using UnityEngine;
using static R;

// The catch close-up: the camera swings round from your eyes to the front of you, holding the fish up, with the rarity and weight on screen.
public partial class Game
{
    Hero.Rig fishRig; Lake.FishObj fishObj; float fcx, fcz, fa0, fsc; Vector2 ff; Vector3 look0; int fRar; bool fPop;

    public void FishCatch(int idx, float w)
    {
        if (cine != null) return; FishClean();
        var sp = FishData.FISH[idx]; var rar = FishData.RAR[sp.r]; fRar = sp.r;
        ff = new Vector2(-Mathf.Sin(me.yaw), -Mathf.Cos(me.yaw)); fcx = me.x; fcz = me.z; fa0 = Mathf.Atan2(-ff.x, -ff.y);
        fishRig = Hero.Make(S.ch ?? new Dictionary<string, object>(), null, hands.head);
        var rg = fishRig; rg.root.localPosition = V(fcx, 0, fcz); rg.root.localRotation = R.EulerXYZ(0, me.yaw + Mathf.PI, 0); rg.root.localScale = Vector3.one * HeroH();
        foreach (var t in rg.tools) if (t != null) t.Vis(false);
        rg.armL.localRotation = R.EulerXYZ(-2.2f, 0, .08f); rg.armR.localRotation = R.EulerXYZ(-2.2f, 0, -.08f);
        rg.root.Vis(false);
        fishObj = Lake.MakeFish(sp, w, rg.root); fishObj.g.At(0, 1.88f, .64f); fsc = Mathf.Min(1, 1.3f / fishObj.L); fishObj.g.Sc1(.01f);
        cine = new Cine { fish = true, dur = 5.6f, ttl = sp.n + " · " + FishData.Kg(w), sub = rar.n + " catch", col = FishData.Col(sp.r) };
        float cp = Mathf.Cos(me.pitch), sn = Mathf.Sin(me.pitch);
        look0 = V(me.x, 1.7f * HeroH() + me.y, me.z) + V(ff.x * cp * 4, sn * 4, ff.y * cp * 4); fPop = false;
        me.swing = 0; me.vx = me.vz = 0; Sfx("splash");
    }
    static void KillTree(Transform t)
    {
        if (t == null) return;
        foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Destroy(f.sharedMesh);
        Destroy(t.gameObject);
    }
    void FishClean() { if (fishRig != null) KillTree(fishRig.root); fishRig = null; fishObj = null; }

    void FishTick(float dt)
    {
        if (fishRig != null && (cine == null || !cine.fish)) FishClean(); // the cinematic was cut short (travel)
        if (cine == null || !cine.fish || fishRig == null) return;
        var c = cine; c.t += dt; me.inv = 1; me.swing = 0; me.vx = me.vz = 0;
        float u = Mathf.Min(1, c.t / c.dur), e0 = Mathf.Min(1, c.t / 2.3f), e = e0 * e0 * (3 - 2 * e0);
        float ph = e * Mathf.PI + (c.t > 2.3f ? Mathf.Sin((c.t - 2.3f) * .9f) * .22f : 0), a = fa0 + ph;
        float rr = .1f + (1.85f - .12f * Mathf.Clamp01((c.t - 2.3f) / 3)) * e, cy = 1.7f - .1f * e, shake = c.t > 1.55f && c.t < 1.9f ? .03f : 0;
        fishRig.root.Vis(c.t > .25f);
        // the fish is raised, wriggles and the arms hold it up
        float fp = Mathf.Clamp01((c.t - .55f) / .9f), pk = fp * fp * (3 - 2 * fp);
        fishObj.g.Sc1(Mathf.Max(.01f, fsc * (pk + Mathf.Sin(pk * Mathf.PI) * .18f)));
        fishObj.g.Rot(0, 0, Mathf.Sin(c.t * 7) * .1f * (1 - u * .6f)); fishObj.g.At(0, 1.88f + Mathf.Sin(c.t * 3) * .025f, .64f);
        fishObj.tail.Rot(0, Mathf.Sin(c.t * 15) * .55f * (1 - u * .7f), 0);
        float arm = -2.2f + Mathf.Sin(c.t * 3) * .04f; fishRig.armL.localRotation = R.EulerXYZ(arm, 0, .08f); fishRig.armR.localRotation = R.EulerXYZ(arm, 0, -.08f);
        if (!fPop && c.t > 1.5f)
        {
            fPop = true; float px = fcx + ff.x * .64f, pz = fcz + ff.y * .64f; int col = FishData.HexInt(FishData.RAR[fRar].hex);
            Sfx(fRar >= 3 ? "jackpot" : "power"); fx.Flare(px, 1.9f, pz, col, 5 + fRar * 1.6f, .5f); fx.Wave(fcx, fcz, col, 2.5f + fRar); fx.Burst(px, 1.9f, pz, fx.sparkMat, 10 + fRar * 6, 3); fx.Dust(fcx, .3f, fcz, 6, 0xcfe4f0, 1.2f, 1.2f);
            c.ttlT = 0; HUD.Flash(.35f);
        }
        if (c.ttlT >= 0) c.ttlT += dt;
        if (fPop && Random.value < dt * (4 + fRar * 3)) fx.Burst(fcx + ff.x * .64f + rnd(-.5f, .5f), 1.9f + rnd(-.3f, .5f), fcz + ff.y * .64f + rnd(-.5f, .5f), fx.sparkMat, 2, 1.2f);
        float tx = look0.x + (fcx + ff.x * .3f - look0.x) * e, ty = look0.y + (1.72f - look0.y) * e, tz = look0.z + (fcz + ff.y * .3f - look0.z) * e;
        CamLook(V(fcx + Mathf.Sin(a) * rr + Mathf.Sin(c.t * 53) * shake, cy + Mathf.Sin(c.t * 61) * shake, fcz + Mathf.Cos(a) * rr), V(tx, ty, tz));
        if (c.t >= c.dur) { string t = c.ttl; EndCine(); FishClean(); me.inv = .5f; HUD.Toast("Caught: " + t + ". Sell it to the fisherman.", 4); }
    }
}
