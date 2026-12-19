using UnityEngine;

// Immediate-mode HUD, sell stand and shop. Temporary: a proper UI Toolkit pass comes later.
public class UI : MonoBehaviour
{
    public static bool Open;
    public Transform player, stand; Rect shop = new Rect(40, 40, 380, 420); string msg = "";

    void Update()
    {
        bool near = (player.position - stand.position).sqrMagnitude < 16f;
        if (near && Input.GetKeyDown(KeyCode.E)) Open = !Open;
        if (!near) Open = false;
        if (Input.GetKeyDown(KeyCode.Tab) && !Open) GameState.I.SetRealm(!GameState.I.mine);
    }

    void OnGUI()
    {
        var g = GameState.I; var d = g.D;
        GUI.Label(new Rect(12, 8, 600, 24), (g.mine ? "Mine: " : "Forest: ") + d.name + "   Gold: " + g.gold + "   Bag: " + g.bag + "/" + g.BagMax + "   (Tab: switch realm)");
        GUI.Label(new Rect(Screen.width / 2 - 4, Screen.height / 2 - 10, 20, 20), "+");
        if ((player.position - stand.position).sqrMagnitude < 16f && !Open) GUI.Label(new Rect(Screen.width / 2 - 70, Screen.height - 80, 200, 24), "E: sell and shop");
        if (!Open) return;
        GUILayout.BeginArea(shop, GUI.skin.box);
        GUILayout.Label("Stand   " + msg);
        if (GUILayout.Button("Sell everything (" + Mathf.RoundToInt(g.bag * d.val * g.SellBonus) + " gold)")) msg = "Sold for " + g.SellAll();
        foreach (var u in GameState.Shop)
        {
            string lvl = g.Lv(u.key) + (u.max > 0 ? "/" + u.max : "");
            if (GUILayout.Button(u.name + " (" + lvl + ") - " + u.desc + " - " + g.Cost(u) + "g")) msg = g.Buy(u) ? "Bought" : "Cannot buy";
        }
        if (GUILayout.Button("Close (E)")) Open = false;
        GUILayout.EndArea();
    }
}
