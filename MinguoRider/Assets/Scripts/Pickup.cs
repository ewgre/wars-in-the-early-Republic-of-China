using System.Collections.Generic;
using UnityEngine;

/// <summary>掉在地上的武器或裝備。傳奇武器有光柱而且不會消失。</summary>
public class Pickup : MonoBehaviour
{
    public static readonly List<Pickup> All = new List<Pickup>();
    public Weapon w; public int gear = -1; public bool spent;     // spent：玩家丟出來的槍，不再附贈子彈
    float life = 180; public int netId; public bool net; public float asked; public int Id => gear >= 0 ? Item.GearBase + gear : w.Id; public bool spoils; public float calm;      // spoils：戰死者留下的，停火一陣子後會被勝方撿走（見 Spoils.cs）
    public string Name => gear >= 0 ? Gear.All[gear].name : w.name;

    /// <summary>戰死者留下的裝備包，越便宜的越常見。</summary>
    public static Pickup DropGear(Vector3 p, Fac? side = null)
    {
        if (side != null && Random.value < .4f) { var l = new List<int>(); for (int k = 0; k < Gear.All.Length; k++) if (Gear.All[k].from != null && System.Array.IndexOf(Gear.All[k].from, side.Value) >= 0) l.Add(k); if (l.Count > 0) return MakeGear(l[Random.Range(0, l.Count)], p); }
        float sum = 0; const int plain = 16; for (int k = 0; k < plain; k++) sum += 1f / Gear.All[k].price; float r = Random.value * sum; int i = 0;
        while (i < plain - 1 && (r -= 1f / Gear.All[i].price) > 0) i++;
        return MakeGear(i, p);
    }

    /// <summary>把一件東西放在地上。在朋友的世界裡交給房主放，大家才都看得到。</summary>
    public static Pickup DropItem(int item, Vector3 p) { if (Coop.Guest) { Coop.Put(item, p); return null; } var k = Lay(item, p); k.spent = true; k.life = 600; return k; }
    public static bool Real(int item) => item >= 0 && item < Weapon.All.Length || item >= Item.GearBase && item < Item.GearBase + Gear.All.Length;
    public static Pickup Lay(int item, Vector3 p) => Item.IsGear(item) ? MakeGear(item - Item.GearBase, p) : Drop(Weapon.All[item], p);

    static Pickup MakeGear(int i, Vector3 p)
    {
        var go = Art.Spawn("Crate", new Vector3(p.x, World.Ground(p) + .1f, p.z), Random.value * 360); go.transform.localScale = Vector3.one * .45f; Art.Tint(go, new Color(1.2f, 1.05f, .6f));
        Glow.Add(go, Gear.All[i].price >= 220 ? Glow.Fine : Glow.Gear, 2.1f); var k = go.AddComponent<Pickup>(); k.gear = i; Register(k); return k;
    }

    static void Register(Pickup k)
    {
        All.Add(k); if (All.Count <= 70) return;                                  // 大會戰時避免滿地東西拖慢畫面：先清最舊的
        var old = All.Find(x => x.gear >= 0 || x.w.tier == 0); if (old && old != k) { All.Remove(old); Destroy(old.gameObject); }
    }

    public static Pickup Drop(Weapon w, Vector3 p)
    {
        var go = Art.Spawn(w.model, new Vector3(p.x, World.Ground(p) + .35f, p.z), Random.value * 360);
        var k = go.AddComponent<Pickup>(); k.w = w; Register(k);
        if (w.tier > 0) Art.Tint(go, w.tier == 2 ? new Color(1.6f, 1.25f, .5f) : new Color(.8f, 1.1f, 1.4f));
        Glow.Add(go, w.tier == 2 ? Glow.Epic : w.tier == 1 ? Glow.Fine : Glow.Arms, w.tier == 2 ? 14 : 2.4f);
        if (w.tier == 2)
        {
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .75f, .25f); l.range = 9; l.intensity = 3;
        }
        return k;
    }

    void OnDestroy() => All.Remove(this);

    void Update()
    {
        transform.Rotate(0, 50 * Time.deltaTime, 0);
        if (!net && (gear >= 0 || w.tier < 2) && (life -= Time.deltaTime) < 0) Destroy(gameObject);
    }
}
