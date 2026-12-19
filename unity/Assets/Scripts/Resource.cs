using UnityEngine;

// A tree or rock. Takes hits, drops loot into the bag, regrows after a while.
public class Resource : MonoBehaviour
{
    public Kind kind; public float maxHp; public bool rock;
    float hp; float regrow; Vector3 baseScale;

    void Start() { hp = maxHp; baseScale = transform.localScale; }

    public void Hit(float dmg)
    {
        if (hp <= 0) return;
        hp -= dmg; transform.localScale = baseScale * Random.Range(.95f, 1f);
        if (hp <= 0)
        {
            GameState.I.Add(kind.drops);
            regrow = 12f; foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }
    }

    void Update()
    {
        if (hp > 0) { transform.localScale = Vector3.Lerp(transform.localScale, baseScale, Time.deltaTime * 10f); return; }
        regrow -= Time.deltaTime;
        if (regrow <= 0)
        {
            hp = maxHp;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
        }
    }
}
