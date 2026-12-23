using System;
using System.Collections.Generic;
using UnityEngine;
using static Data;

// Mastery of each tree, rock and herb kind, and the village order board.
public static partial class Rules
{
    // ---------- mastery: levels come from the finds the collection book already counts
    public const int MASTMAX = 25;
    public static int MastNeed(int lv) { return 4 * lv * lv; }
    public static int MastLv(int finds) { return Mathf.Clamp(Mathf.FloorToInt(Mathf.Sqrt(finds / 4f)), 0, MASTMAX); }
    public static int Mast(Node t) { return MastLv(State.Get(S.dx, (t.dig ? "i" : t.herb ? "h" : t.rock ? "r" : "t") + t.k)); }
    public static string MastText(int lv) { return "+" + lv * 2 + "% damage, +" + lv + "% extra drops"; }

    // ---------- orders: villagers pay well for materials from the stockpile (everything you have sold at a depot)
    public const int ORDERS = 3; const float ORDWAIT = 60;
    public static readonly (string n, string why)[] FOLK = {
        ("Old Marta", "is patching the bakery roof"), ("Smith Orin", "is behind on work"), ("Young Tilly", "is building a treehouse"), ("Granny Wick", "wants a warmer winter"),
        ("Barrel Bo", "has a cart to fix"), ("Captain Reed", "is mending the pier"), ("Mayor Pell", "is planning a feast"), ("Nib the tinker", "will not say what it is for") };
    static Order NewOrder()
    {
        var pool = new List<(string k, float val)>(); int w = Mathf.Min(S.lv["wood"], NR - 1), m = Mathf.Min(S.lv["mine"], NR - 1), h = Mathf.Min(S.lv["herb"], NH - 1), il = Mathf.Min(S.lv["isle"], NR - 1);
        float wv = DIST[First("wood") + w].val, mv = DIST[First("mine") + m].val; int md = Depth("mine");
        pool.Add(("wood", wv)); pool.Add(("wood", wv)); pool.Add(("stone", mv));
        if (md >= 2) pool.Add(("coal", mv)); if (md >= 4) pool.Add(("iron", mv)); if (md >= 7) pool.Add(("gem", 5 * mv));
        if (S.herbOpen != 0 && (S.cls == "botanist" || Depth("herb") > 0)) for (int i = Mathf.Max(0, h - 2); i <= h; i++) pool.Add((HERBS[i].item, DIST[First("herb") + i].val * ITEMS[HERBS[i].item].v));
        if (S.cls == "finder" || Depth("isle") > 0) for (int i = Mathf.Max(0, il - 2); i <= il; i++) { var D = DIST[First("isle") + i]; pool.Add((D.Kd.item, D.val * ITEMS[D.Kd.item].v)); }
        // three different materials on the board where possible
        var free = pool.FindAll(q => !S.ord.Exists(o => o.wait <= 0 && o.k == q.k)); if (free.Count > 0) pool = free;
        var p = pool[UnityEngine.Random.Range(0, pool.Count)]; int lv = p.k == "wood" ? w : IsHerb(p.k) ? h : IsLoot(p.k) ? il : m;
        int n = Mathf.RoundToInt((12 + 4 * lv) * UnityEngine.Random.Range(.7f, 1.4f)); if (p.k == "gem") n = Mathf.Max(2, n / 8);
        int who = UnityEngine.Random.Range(0, FOLK.Length); for (int i = 0; i < FOLK.Length && S.ord.Exists(o => o.wait <= 0 && o.who == who); i++) who = (who + 1) % FOLK.Length;
        return new Order { k = p.k, n = n, who = who, pay = Math.Max(5, Sat(Math.Round(n * (double)p.val * 2 * Boost()))) };
    }
    public static void OrderTick(float dt)
    {
        while (S.ord.Count < ORDERS) S.ord.Add(NewOrder());
        for (int i = 0; i < S.ord.Count; i++) if (S.ord[i].wait > 0 && (S.ord[i].wait -= dt) <= 0) S.ord[i] = NewOrder();
    }
    // every fifth order pays double
    public static bool OrderDouble() { return S.ordN % 5 == 4; }
    public static long OrderPay(Order o) { return o.pay * (OrderDouble() ? 2 : 1); }
    public static bool OrderReady(Order o) { return o.wait <= 0 && Hv(o.k) >= o.n; }
    public static int OrdersReady() { int n = 0; foreach (var o in S.ord) if (OrderReady(o)) n++; return n; }
    public static void OrderDone(Order o) // the materials are already paid
    {
        long c = OrderPay(o); S.ordN++; o.wait = ORDWAIT; Game.Earn(c);
        HUD.Coins(c); HUD.Toast(FOLK[o.who % FOLK.Length].n + " pays " + N(c) + " coins. Thank you!", 4);
    }
    public static void OrderSkip(Order o) { o.wait = ORDWAIT; }
}

// Coins earned over the last minute of play, sampled once a second from the lifetime total.
public static class Income
{
    static readonly Queue<long> samples = new Queue<long>(); static State of; static float t; static long now;
    public static long PerMin { get { return now; } }
    public static void Tick(float dt)
    {
        if ((t += dt) < 1 && of == Game.S) return;
        if (of != Game.S) { of = Game.S; samples.Clear(); } // a new run or a reset starts counting again
        t = 0; samples.Enqueue(of.life); while (samples.Count > 61) samples.Dequeue();
        int sec = samples.Count - 1; now = sec < 5 ? 0 : (of.life - samples.Peek()) * 60 / sec;
    }
}
