using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// An accessory made at the jeweller: worn by you ("me"), by a worker (its id) or by nobody.
public class Acc { public double id; public string t, s, on, mods = "", mt = "iron"; public int q = 50; } // q: craft quality 0-100, 50 = the old flat bonus

// A villager's order: n of material k from the stockpile for pay coins. wait > 0: the next villager is still on the way.
public class Order { public string k; public int n, who; public long pay; public float wait; }

// A hired worker (mkW in index.html): class, district, stats, proficiency per district, energy and trait.
public class Worker
{
    public double id; public string n, c = "lumberjack", st = ""; public int d, str = 1, spd = 1, end = 1, tr; public float en = 100, tot; public double earned; public bool bed;
    public Dictionary<string, float> px = new Dictionary<string, float>();
    public string Id { get { return id.ToString("R", CultureInfo.InvariantCulture); } }
    public float Px(int ri) { return px.TryGetValue(ri.ToString(), out var v) ? v : 0; }
    public void AddPx(int ri, float v) { px[ri.ToString()] = Px(ri) + v; }
}

// The saved state: fresh() and the load code from index.html.
public class State
{
    public long coins, run, life, t, clsT, chT; // clsT, chT: when the class / the looks were last changed (ms)
    public int acorns, rebirths, total, mined, picked, dug, houses, hc, pl, br, pt;
    public float extra;
    public string cls = "", rl = "base", pet;
    public Dictionary<string, int> pk = new Dictionary<string, int>(), ach = new Dictionary<string, int>(), up = new Dictionary<string, int>();
    public Dictionary<string, int> inv = new Dictionary<string, int> { { "thyme", 0 }, { "chicory", 0 }, { "coneflower", 0 }, { "silkweed", 0 }, { "wirefiber", 0 }, { "hemp", 0 }, { "fungus", 0 }, { "bugloss", 0 }, { "firebloom", 0 }, { "ginseng", 0 }, { "pine", 0 }, { "oak", 0 }, { "birch", 0 }, { "stone", 0 }, { "coal", 0 }, { "iron", 0 }, { "gem", 0 }, { "clay", 0 }, { "granite", 0 }, { "copper", 0 }, { "salt", 0 }, { "obsidian", 0 }, { "slate", 0 }, { "sulfur", 0 }, { "mithril", 0 }, { "coins", 0 }, { "pearl", 0 }, { "amber", 0 }, { "vase", 0 }, { "jade", 0 }, { "mask", 0 }, { "idol", 0 }, { "crown", 0 } };
    public Dictionary<string, int> made = new Dictionary<string, int> { { "wood", 0 }, { "stone", 0 }, { "gem", 0 }, { "iron", 0 } };
    public Dictionary<string, int> cut = new Dictionary<string, int> { { "emerald", 0 }, { "diamond", 0 } };
    public Dictionary<string, int> cq = new Dictionary<string, int>(); // summed quality of the cut stones in stock
    public Dictionary<string, int> art = new Dictionary<string, int>(), gear = new Dictionary<string, int>(), geq = new Dictionary<string, int>(), mat = new Dictionary<string, int>();
    public Dictionary<string, int> fg = new Dictionary<string, int> { { "a", 0 }, { "p", 0 }, { "s", 0 }, { "d", 0 } };
    public Dictionary<string, int> bk = new Dictionary<string, int>(), pets = new Dictionary<string, int>();
    public Dictionary<string, int> lv = new Dictionary<string, int> { { "wood", 0 }, { "mine", 0 }, { "herb", 0 }, { "isle", 0 } }, pg = new Dictionary<string, int> { { "wood", 0 }, { "mine", 0 }, { "herb", 0 }, { "isle", 0 } };
    public Dictionary<string, int> lp = new Dictionary<string, int>(), rec = new Dictionary<string, int>(); // endless loops this run, and the deepest district of past runs, per realm
    public Dictionary<string, int> cosOwn = new Dictionary<string, int>();
    public Dictionary<string, string> cosEq = new Dictionary<string, string>();
    public List<Acc> acc = new List<Acc>();
    public List<Worker> wk = new List<Worker>();
    public List<Order> ord = new List<Order>(); public int ordN; // the order board, and orders filled this run
    // kept across prestiges: prestige points ever gained, best districts cleared per realm, botanist unlocked / shown
    public int pts, bestW, bestM, herbSeen, daniel, herbOpen = 1;  // the Herb Wilds stay open for now
    public Dictionary<string, int> pot = new Dictionary<string, int>(); // bottled potions from the alchemy bench
    // fishing: the bucket (x = species, y = kg), catches per species, heaviest per species in 1/100 kg, total caught
    public List<Vector2> fish = new List<Vector2>(); public Dictionary<string, int> fishDex = new Dictionary<string, int>(), fishBest = new Dictionary<string, int>(); public int fishN;
    public int par; // how often the parrot was petted this run
    public int maps, bigD, bigS; // the Lost Isles: map pieces held (0-3), and the big treasure: its district + 1 (0 = none) and the seed of its spot
    // the collection book: finds per kind ("t0", "r2", "h1"), golden finds ("g") and finished sections ("d_t")
    public Dictionary<string, int> dx = new Dictionary<string, int>(), hunt = new Dictionary<string, int>();
    public Dictionary<string, object> ch; // character from the creator (later batch); kept as raw data

    public State() { foreach (var s in Data.SHOP) up[s.k] = 0; foreach (var q in Data.PERKS) pk[q.k] = 0; }

    string RK { get { return Game.realm == "isle" ? "isle" : Game.realm == "mine" ? "mine" : Game.realm == "herb" ? "herb" : "wood"; } }
    public int level { get { return lv[RK]; } set { lv[RK] = value; } }
    public int prog { get { return pg[RK]; } set { pg[RK] = value; } }
    public int Bag() { int n = 0; foreach (var v in inv.Values) n += v; return n; }
    public int Cap() { return Mathf.RoundToInt((10 + up["bag"] * 6) * (1 + Rules.ArtB("bag"))); }
    public const long COOLDOWN = 30 * 60 * 1000;
    static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }
    // seconds left before the class / the looks can be changed again (0 = free)
    public int ClsWait() { return (int)Math.Max(0, Math.Ceiling((clsT + COOLDOWN - Now()) / 1000.0)); }
    public int LooksWait() { return (int)Math.Max(0, Math.Ceiling((chT + COOLDOWN - Now()) / 1000.0)); }
    public static string Mmss(int s) { return (s / 60) + ":" + (s % 60).ToString("00"); }
    public static int Get(Dictionary<string, int> d, string k) { return d.TryGetValue(k, out var v) ? v : 0; }

    // ---------- save
    public const string KEY = "timber-trail-v1";
    public static bool NOSAVE;
    public void Save()
    {
        if (NOSAVE) return; t = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Settings.Real(this, () => PlayerPrefs.SetString(KEY, Json.Write(ToObj()))); PlayerPrefs.Save();
    }
    Dictionary<string, object> ToObj()
    {
        var accL = new List<object>();
        foreach (var a in acc) accL.Add(new Dictionary<string, object> { { "id", a.id }, { "t", a.t }, { "s", a.s }, { "on", a.on }, { "q", a.q }, { "m", a.mods }, { "mt", a.mt } });
        var fishL = new List<object>();
        foreach (var f in fish) fishL.Add(new List<object> { (double)f.x, System.Math.Round((double)f.y, 2) });
        var ordL = new List<object>();
        foreach (var o in ord) ordL.Add(new Dictionary<string, object> { { "k", o.k }, { "n", o.n }, { "w", o.who }, { "p", o.pay }, { "t", (double)o.wait } });
        return new Dictionary<string, object> {
            {"lp",lp},{"rec",rec},{"ord",ordL},{"ordN",ordN},
            {"dx",dx},{"hunt",hunt},{"fish",fishL},{"fishDex",fishDex},{"fishBest",fishBest},{"fishN",fishN},
            {"coins",coins},{"run",run},{"life",life},{"t",t},{"clsT",clsT},{"chT",chT},{"acorns",acorns},{"rebirths",rebirths},{"total",total},{"mined",mined},{"picked",picked},{"dug",dug},{"maps",maps},{"bigD",bigD},{"bigS",bigS},{"houses",houses},{"hc",hc},{"pl",pl},{"br",br},{"pt",pt},{"par",par},
            {"extra",extra},{"cls",cls},{"rl",rl},{"pet",pet},{"pk",pk},{"ach",ach},{"up",up},{"inv",inv},{"made",made},{"cut",cut},{"cq",cq},{"art",art},{"gear",gear},{"geq",geq},{"mat",mat},{"fg",fg},
            {"pts",pts},{"bestW",bestW},{"bestM",bestM},{"herbOpen",herbOpen},{"herbSeen",herbSeen},{"daniel",daniel},{"pot",pot},{"bk",bk},{"pets",pets},{"lv",lv},{"pg",pg},{"cos",new Dictionary<string,object>{{"own",cosOwn},{"eq",cosEq}}},{"acc",accL},{"ch",ch},{"wk",WkL()}};
    }
    List<object> WkL()
    {
        var l = new List<object>();
        foreach (var w in wk)
        {
            var px = new Dictionary<string, object>(); foreach (var kv in w.px) px[kv.Key] = (double)kv.Value;
            l.Add(new Dictionary<string, object> { { "id", w.id }, { "n", w.n }, { "c", w.c }, { "d", w.d }, { "str", w.str }, { "spd", w.spd }, { "end", w.end }, { "px", px }, { "en", w.en }, { "tr", w.tr }, { "tot", w.tot }, { "earn", Math.Round(w.earned) }, { "bed", false }, { "st", "" } });
        }
        return l;
    }
    // an unreadable save is about to be overwritten by a new game: put a copy aside first
    static void Keep(string raw) { PlayerPrefs.SetString(KEY + "-broken", raw); PlayerPrefs.Save(); }
    public static State Load()
    {
        var S = new State(); var raw = "";
        try
        {
            raw = PlayerPrefs.GetString(KEY, ""); if (raw == "") return S;
            if (!(Json.Read(raw) is Dictionary<string, object> d) || !d.ContainsKey("up")) { Keep(raw); return S; }
            long L(string k) { return d.TryGetValue(k, out var v) && v is double x && !double.IsNaN(x) && !double.IsInfinity(x) ? (long)x : 0; }
            int I(string k) { return (int)L(k); }
            string Str(string k, string def) { return d.TryGetValue(k, out var v) && v is string x ? x : def; }
            void Into(string k, Dictionary<string, int> into)
            {
                if (!d.TryGetValue(k, out var v) || !(v is Dictionary<string, object> o)) return;
                foreach (var kv in o) if (kv.Value is double x) into[kv.Key] = (int)x;
            }
            S.coins = L("coins"); S.run = L("run"); S.life = L("life"); S.t = L("t"); S.clsT = L("clsT"); S.chT = L("chT"); S.acorns = I("acorns"); S.rebirths = I("rebirths"); S.total = I("total"); S.mined = I("mined"); S.picked = I("picked"); S.dug = I("dug"); S.maps = Mathf.Clamp(I("maps"), 0, 3); S.bigD = Mathf.Clamp(I("bigD"), 0, Data.NR); S.bigS = I("bigS");
            S.houses = I("houses"); S.hc = I("hc"); S.pl = I("pl"); S.br = I("br"); S.pt = I("pt"); S.par = I("par");
            S.extra = d.TryGetValue("extra", out var ex) && ex is double exd ? (float)exd : 0;
            S.pts = I("pts"); S.bestW = I("bestW"); S.bestM = I("bestM"); S.herbOpen = 1; S.herbSeen = I("herbSeen"); S.daniel = I("daniel");
            S.cls = Str("cls", ""); S.rl = Str("rl", "base"); if (S.rl != "wood" && S.rl != "mine" && !(S.rl == "herb" && S.herbOpen != 0) && S.rl != "hunt" && S.rl != "isle") S.rl = "base";
            S.pet = Str("pet", null); if (S.pet != null && !Data.PETS.ContainsKey(S.pet)) S.pet = null;
            foreach (var (k, into) in new (string, Dictionary<string, int>)[] { ("pk", S.pk), ("ach", S.ach), ("up", S.up), ("inv", S.inv), ("made", S.made), ("cut", S.cut), ("cq", S.cq), ("art", S.art), ("gear", S.gear), ("geq", S.geq), ("mat", S.mat), ("fg", S.fg), ("bk", S.bk), ("pets", S.pets), ("lv", S.lv), ("lp", S.lp), ("rec", S.rec), ("pg", S.pg), ("pot", S.pot), ("fishDex", S.fishDex), ("fishBest", S.fishBest), ("dx", S.dx), ("hunt", S.hunt) }) Into(k, into);
            S.fishN = I("fishN"); S.ordN = I("ordN");
            if (d.TryGetValue("ord", out var orv) && orv is List<object> orl)
                foreach (var o in orl) if (o is Dictionary<string, object> q && q.TryGetValue("k", out var ok) && ok is string oks && Rules.NM.ContainsKey(oks) && S.ord.Count < Rules.ORDERS)
                    {
                        double Q(string k) { return q.TryGetValue(k, out var v) && v is double x && !double.IsNaN(x) ? x : 0; }
                        S.ord.Add(new Order { k = oks, n = Math.Max(1, (int)Q("n")), who = Math.Max(0, (int)Q("w")), pay = Math.Max(1, (long)Q("p")), wait = (float)Q("t") });
                    }
            if (d.TryGetValue("fish", out var fv) && fv is List<object> fl)
                foreach (var o in fl) if (o is List<object> q && q.Count == 2 && q[0] is double fi && q[1] is double fw && fi >= 0 && fi < Fish.ALL.Length) S.fish.Add(new Vector2((int)fi, (float)fw));
            // carvings used to be a totem, fox, bear and owl: they became the pet carvings with the same passives
            foreach (var (artOld, artNew) in new[] { ("fox", "dog"), ("owl", "cat"), ("bear", "boar"), ("totem", "salamander") })
            {
                if (S.art.TryGetValue(artOld, out var artHad)) { if (artHad != 0) S.art[artNew] = 1; S.art.Remove(artOld); }
                if (S.cq.TryGetValue("art_" + artOld, out var artQ)) { S.cq["art_" + artNew] = artQ; S.cq.Remove("art_" + artOld); }
            }
            // saves from before the one-set rule: keep the set with more pieces on
            int Worn(string set) { int n = 0; foreach (var p in Data.GEAR[set].p) if (Get(S.geq, set + "_" + p.sl) != 0 && Get(S.gear, set + "_" + p.sl) != 0) n++; return n; }
            { string keep = null; int top = 0; foreach (var g in Data.GEAR.Keys) if (Worn(g) > top) { keep = g; top = Worn(g); } if (keep != null) foreach (var g in Data.GEAR) if (g.Key != keep) foreach (var p in g.Value.p) S.geq[g.Key + "_" + p.sl] = 0; }
            if (d.TryGetValue("cos", out var co) && co is Dictionary<string, object> cos)
            {
                if (cos.TryGetValue("own", out var ow) && ow is Dictionary<string, object> own) foreach (var kv in own) if (kv.Value is double) S.cosOwn[kv.Key] = 1;
                if (cos.TryGetValue("eq", out var eqo) && eqo is Dictionary<string, object> eq) foreach (var kv in eq) if (kv.Value is string sv) S.cosEq[kv.Key] = sv;
            }
            if (d.TryGetValue("acc", out var ac) && ac is List<object> al)
                foreach (var o in al) if (o is Dictionary<string, object> a)
                        S.acc.Add(new Acc { id = a.TryGetValue("id", out var id) && id is double di ? di : 0, t = a.TryGetValue("t", out var tt) ? tt as string : "ring", s = a.TryGetValue("s", out var ss) ? ss as string : "emerald", on = a.TryGetValue("on", out var on) ? (on is double od ? od.ToString(CultureInfo.InvariantCulture) : on as string) : null, q = a.TryGetValue("q", out var qv) && qv is double qd ? Mathf.Clamp((int)qd, 0, 100) : 50, mods = a.TryGetValue("m", out var mv) && mv is string ms ? ms : "", mt = a.TryGetValue("mt", out var mtv) && mtv is string mts ? mts : "iron" });
            if (d.TryGetValue("wk", out var wv) && wv is List<object> wl)
                foreach (var o in wl) if (o is Dictionary<string, object> a && a.TryGetValue("c", out var cv) && cv is string cs)
                    {
                        double D(string k, double def) { return a.TryGetValue(k, out var v) && v is double x && !double.IsNaN(x) ? x : def; }
                        var w = new Worker { id = D("id", 0), n = a.TryGetValue("n", out var nv) && nv is string ns ? ns : "Worker", c = cs, d = Mathf.Clamp((int)D("d", 0), 0, (cs == "botanist" ? Data.NH : Data.NR) - 1), str = (int)D("str", 1), spd = (int)D("spd", 1), end = (int)D("end", 1), en = (float)D("en", 100), tr = Mathf.Clamp((int)D("tr", 0), 0, 3), tot = (float)D("tot", 0), earned = D("earn", 0) };
                        if (a.TryGetValue("px", out var pv) && pv is Dictionary<string, object> pd) foreach (var kv in pd) if (kv.Value is double x) w.px[kv.Key] = (float)x;
                        S.wk.Add(w);
                    }
            if (d.TryGetValue("ch", out var chv) && chv is Dictionary<string, object> chd) S.ch = chd;
            foreach (var r in Data.REALMS) { S.lv[r] = Mathf.Clamp(S.lv[r], 0, Data.Count(r)); S.lp[r] = Mathf.Clamp(Get(S.lp, r), 0, 1000); }
            // older saves never counted lifetime points: take what is held plus what was spent on perks
            if (!d.ContainsKey("pts")) { int spent = 0; foreach (var q in Data.PERKS) for (int i = 0; i < Get(S.pk, q.k); i++) spent += Rules.Pseq(i) * q.c; S.pts = S.acorns + spent; }
            S.bestW = Math.Max(S.bestW, S.lv["wood"]); S.bestM = Math.Max(S.bestM, S.lv["mine"]);
        }
        catch (Exception e) { Keep(raw); Debug.LogWarning("Save could not be read: " + e.Message); }
        return S;
    }
}

// A small JSON reader and writer (numbers come back as double, objects as Dictionary, arrays as List).
public static class Json
{
    public static string Write(object o) { var sb = new StringBuilder(); W(sb, o); return sb.ToString(); }
    static void W(StringBuilder sb, object o)
    {
        switch (o)
        {
            case null: sb.Append("null"); break;
            case string s:
                sb.Append('"');
                foreach (var c in s) { if (c == '"' || c == '\\') sb.Append('\\').Append(c); else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); }
                sb.Append('"'); break;
            case bool b: sb.Append(b ? "true" : "false"); break;
            case int i: sb.Append(i); break;
            case long l: sb.Append(l); break;
            case float f: sb.Append(((double)f).ToString("R", CultureInfo.InvariantCulture)); break;
            case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
            case Dictionary<string, int> di: { bool first = true; sb.Append('{'); foreach (var kv in di) { if (!first) sb.Append(','); first = false; W(sb, kv.Key); sb.Append(':').Append(kv.Value); } sb.Append('}'); break; }
            case Dictionary<string, string> ds: { bool first = true; sb.Append('{'); foreach (var kv in ds) { if (!first) sb.Append(','); first = false; W(sb, kv.Key); sb.Append(':'); W(sb, kv.Value); } sb.Append('}'); break; }
            case Dictionary<string, object> dob: { bool first = true; sb.Append('{'); foreach (var kv in dob) { if (!first) sb.Append(','); first = false; W(sb, kv.Key); sb.Append(':'); W(sb, kv.Value); } sb.Append('}'); break; }
            case List<object> li: { sb.Append('['); for (int k = 0; k < li.Count; k++) { if (k > 0) sb.Append(','); W(sb, li[k]); } sb.Append(']'); break; }
            default: W(sb, o.ToString()); break;
        }
    }
    public static object Read(string s) { int i = 0; var v = V(s, ref i); return v; }
    static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
    static object V(string s, ref int i)
    {
        Ws(s, ref i); char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>(); i++; Ws(s, ref i); if (s[i] == '}') { i++; return d; }
            while (true) { Ws(s, ref i); var k = (string)V(s, ref i); Ws(s, ref i); i++; d[k] = V(s, ref i); Ws(s, ref i); if (s[i++] == '}') return d; }
        }
        if (c == '[')
        {
            var l = new List<object>(); i++; Ws(s, ref i); if (s[i] == ']') { i++; return l; }
            while (true) { l.Add(V(s, ref i)); Ws(s, ref i); if (s[i++] == ']') return l; }
        }
        if (c == '"')
        {
            var sb = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++; char e = s[i];
                    if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                    else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
                }
                else sb.Append(s[i]);
                i++;
            }
            i++; return sb.ToString();
        }
        if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
        if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
        if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
        int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
    }
}
