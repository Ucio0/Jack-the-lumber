using UnityEngine;

public class Kind { public string name; public float hp; public int drops; public Color col; }
public class District { public string name; public bool rock; public int kind, ri; public float hp; public int val; public Color tint; }

public static class Data
{
    public static readonly Kind[] Trees = {
        new Kind{name="Pine",hp=3,drops=3,col=new Color(.54f,.42f,.32f)},
        new Kind{name="Oak",hp=8,drops=4,col=new Color(.37f,.30f,.23f)},
        new Kind{name="Birch",hp=5,drops=3,col=Color.white}};
    public static readonly Kind[] Rocks = {
        new Kind{name="Stone",hp=4,drops=3,col=new Color(.55f,.56f,.58f)},
        new Kind{name="Coal",hp=8,drops=3,col=new Color(.29f,.29f,.31f)},
        new Kind{name="Iron",hp=14,drops=3,col=new Color(.54f,.48f,.42f)},
        new Kind{name="Crystal",hp=20,drops=2,col=new Color(.42f,.45f,.56f)}};

    // name, kind index (wood: tree, mine: rock). Same order as RAW in index.html.
    static readonly (string, int)[] Wood = {
        ("Pine Grove",0),("Birch Meadow",2),("Oak Wood",1),("Willow Fen",2),("Frost Firs",0),
        ("Maple Heights",1),("Amber Pines",0),("Cherry Grove",2),("Ancient Oaks",1),("Golden Birches",2),
        ("Redwood Ridge",0),("Moonlit Birches",2),("Emerald Vale",1),("Spirit Willows",2),("World Tree Grove",1)};
    static readonly (string, int)[] Mine = {
        ("Stone Quarry",0),("Clay Banks",0),("Coal Pit",1),("Granite Cliffs",0),("Iron Ridge",2),
        ("Copper Hills",2),("Salt Flats",0),("Crystal Cavern",3),("Obsidian Fields",1),("Dragon's Vein",2),
        ("Slate Falls",0),("Sulfur Springs",1),("Mithril Deep",2),("Ruby Hollow",3),("Heart of the Mountain",2)};

    public static District[] Districts(bool rock)
    {
        var src = rock ? Mine : Wood; var res = new District[src.Length];
        for (int ri = 0; ri < src.Length; ri++)
        {
            float H = 4f * Mathf.Pow(1.4f, ri) * (rock ? 1.15f : 1f);
            var k = (rock ? Rocks : Trees)[src[ri].Item2];
            res[ri] = new District{name=src[ri].Item1, rock=rock, kind=src[ri].Item2, ri=ri, hp=H, val=2+3*ri,
                tint=Color.Lerp(k.col, new Color(.4f,.7f,.3f), rock?0f:.35f)};
        }
        return res;
    }
}
