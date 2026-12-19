using System;
using System.Collections.Generic;
using UnityEngine;

public class Upgrade { public string key, name, desc; public int cost, max; public float mult; }

public class GameState
{
    public static GameState I = new GameState();
    public int gold, bagBase = 12;
    public int bag;                 // items carried
    public float carriedValue;      // gold the bag is worth at the current district rate
    public bool mine;               // realm
    public int district;            // index 0..14
    public Dictionary<string,int> lv = new Dictionary<string,int>();
    public event Action Changed;

    public static readonly Upgrade[] Shop = {
        new Upgrade{key="axe",  name="Sharper axe",       desc="Axe hits harder",        cost=30, mult=1.8f},
        new Upgrade{key="pick", name="Tempered pickaxe",  desc="Pickaxe hits harder",    cost=30, mult=1.8f},
        new Upgrade{key="bag",  name="Bigger backpack",   desc="Carry 6 more items",     cost=20, mult=1.6f},
        new Upgrade{key="boots",name="Trail boots",       desc="Walk faster",            cost=40, mult=1.8f, max=10},
        new Upgrade{key="saw",  name="Better saw blade",  desc="Wood sells for 25% more",cost=90, mult=1.9f},
        new Upgrade{key="smelt",name="Ore smelter",       desc="Ore sells for 25% more", cost=90, mult=1.9f},
        new Upgrade{key="swing",name="Quick hands",       desc="Swing 10% faster",       cost=60, mult=1.9f, max=10},
    };

    public int Lv(string k) { int v; return lv.TryGetValue(k, out v) ? v : 0; }
    public int Cost(Upgrade u) { return Mathf.RoundToInt(u.cost * Mathf.Pow(u.mult, Lv(u.key))); }
    public int BagMax { get { return bagBase + 6 * Lv("bag"); } }
    public float Damage { get { return 1f + .5f * Lv(mine ? "pick" : "axe"); } }
    public float WalkSpeed { get { return 6f * (1f + .08f * Lv("boots")); } }
    public float SwingTime { get { return .45f * Mathf.Pow(.9f, Lv("swing")); } }
    public float SellBonus { get { return 1f + .25f * Lv(mine ? "smelt" : "saw"); } }
    public District D { get { return Data.Districts(mine)[district]; } }

    public bool Add(int n)
    {
        int room = BagMax - bag; if (room <= 0) return false;
        bag += Mathf.Min(room, n); Fire(); return true;
    }
    public int SellAll()
    {
        int g = Mathf.RoundToInt(bag * D.val * SellBonus);
        gold += g; bag = 0; Fire(); return g;
    }
    public bool Buy(Upgrade u)
    {
        if (u.max > 0 && Lv(u.key) >= u.max) return false;
        int c = Cost(u); if (gold < c) return false;
        gold -= c; lv[u.key] = Lv(u.key) + 1; Fire(); return true;
    }
    public void SetRealm(bool m) { mine = m; Fire(); }
    void Fire() { if (Changed != null) Changed(); }
}
