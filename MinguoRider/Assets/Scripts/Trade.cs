using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>騎砍式買賣：左邊商人的貨，右邊自己的背包與馬鞍袋，拖過去或按 Ctrl＋點一下就成交。</summary>
public partial class Game
{
    /// <summary>back：剛賣給他的東西，可以照原價買回。</summary>
    public struct Goods { public int item, price; public bool back; }
    public readonly List<Goods> stock = new List<Goods>();

    public void Restock(Npc n)
    {
        stock.Clear(); if (n == null) return;
        if (n.site != null) foreach (int i in Trait.Of(n.site.owner).goods) stock.Add(new Goods { item = i, price = Weapon.All[i].price });      // 本地特產放最前面
        for (int i = 0; i < WeaponPrice.Length; i++) stock.Add(new Goods { item = i, price = WeaponPrice[i] });
        for (int i = 0; i < Gear.All.Length; i++) stock.Add(new Goods { item = Item.GearBase + i, price = Gear.All[i].price });
    }
}

public partial class Player
{
    public const int Shop = 5;

    /// <summary>買下商人的貨。to：2 背包 3 馬鞍袋；-1 自動：身上缺的直接裝備，其餘收起來。</summary>
    public bool BuyWare(int i, int to = -1)
    {
        var g = Game.I; if (i < 0 || i >= g.stock.Count) return false; var k = g.stock[i]; bool gear = Item.IsGear(k.item); var l = to >= 2 ? List(to) : null;
        bool wear = to < 0 && (gear ? worn[Item.G(k.item).slot] < 0 : slots[Item.W(k.item).kind] == null);
        if (!wear && (l != null ? l.Count >= Cap(to) : !Room)) { HUD.Toast(l != null ? (to == 3 ? "馬鞍袋" : "背包") + "滿了" : "背包和馬鞍袋都滿了"); return false; }
        if (g.money < k.price) { HUD.Toast($"大洋不夠，還差 {k.price - g.money}"); return false; }
        g.money -= k.price; if (k.back) g.stock.RemoveAt(i); string at;
        if (!gear && Item.W(k.item).ranged && !k.back) reserve[Item.W(k.item).kind] += Item.W(k.item).mag * 2;
        if (!wear) { if (l != null) { l.Add(k.item); at = to == 3 ? "放進馬鞍袋" : "放進背包"; } else at = "放進" + Stow(k.item); }
        else if (gear) { worn[Item.G(k.item).slot] = k.item - Item.GearBase; RecalcGear(); at = "直接穿上"; }
        else { var w = Item.W(k.item); Hold(w); if (!k.back) ammo[w.kind] = w.mag; at = $"按 {w.kind + 1} 使用"; }
        Sfx.Play("coin", transform.position); HUD.Toast($"{(k.back ? "買回" : "買下")}{Item.Name(k.item)}，花 {k.price} 大洋（{at}）"); return true;
    }

    /// <summary>把一格的東西搬到另一區：買、賣、存、取、穿、脫都走這裡。</summary>
    public void Transfer(int src, int i, int to)
    {
        if (src == to || At(src, i) < 0) return;
        if (src == Shop) BuyWare(i, to >= 2 && to != 4 ? to : -1); else if (to == Shop) SellItem(src, i); else if (to >= 0 && to < 2) { if (src >= 2) UseItem(src, i); } else MoveItem(src, i, to);
    }

    /// <summary>Ctrl＋點一下：交易時直接買賣，物品庫直接存取，平時直接穿脫。</summary>
    public void QuickMove(int src, int i, bool trade, bool store)
    {
        if (trade) Transfer(src, i, src == Shop ? -1 : Shop); else if (store) Transfer(src, i, src == 4 ? 2 : 4); else if (src >= 2) UseItem(src, i); else MoveItem(src, i, 2);
    }
}

public partial class HUD
{
    int dragSrc = -1, dragI; Vector2 dragFrom, dragNow; bool Wide => vaultMode || buyer;
    int Pages => vaultMode ? 2 : Mathf.Max(1, (Game.I.stock.Count + Page - 1) / Page);

    /// <summary>滑鼠在哪一區：0 1 身上 2 背包 3 馬鞍袋 4 物品庫 5 商人；都不是回傳 -1。</summary>
    int Region(Vector2 at)
    {
        for (int s = 0; s < 6; s++) { int n = Count(s); if (n == 0) continue; Rect a = CellRect(s, 0), b = CellRect(s, n - 1), e = CellRect(s, Mathf.Min(3, n - 1)); if (Rect.MinMaxRect(a.xMin, a.yMin, s < 2 ? a.xMax : e.xMax, b.yMax).Contains(at)) return s; }
        return -1;
    }

    bool CellAt(Vector2 at, out int src, out int i)
    {
        for (src = 0; src < 6; src++) for (int c = 0; c < Count(src); c++) if (CellRect(src, c).Contains(at)) { i = Index(src, c); return Player.I.At(src, i) >= 0; }
        src = i = -1; return false;
    }

    void DragEvents(Event ev)
    {
        if (ev.type == EventType.MouseDown)
        {
            InvClick(ev.mousePosition, ev.button, ev.clickCount, ev.control); dragSrc = -1;
            if (ev.button == 0 && ev.clickCount == 1 && !ev.control && CellAt(ev.mousePosition, out int s, out int i)) { dragSrc = s; dragI = i; dragFrom = ev.mousePosition; }
        }
        dragNow = ev.mousePosition;
        if (ev.rawType == EventType.MouseUp && dragSrc >= 0) { int s = dragSrc; dragSrc = -1; if ((dragNow - dragFrom).magnitude > 24) Drop(s, dragI, dragNow); }
    }

    void Drop(int src, int i, Vector2 at) { int to = Region(at); if (to < 0 || to == src || src < 2 && to < 2) return; Player.I.Transfer(src, i, to); selSrc = -1; }

    void DrawDrag()
    {
        if (dragSrc < 0 || (dragNow - dragFrom).magnitude <= 24) return; int it = Player.I.At(dragSrc, dragI); if (it < 0) return;
        int to = Region(dragNow); var r = new Rect(dragNow.x - 46, dragNow.y - 46, 92, 92); Box(r.x - 2, r.y - 2, 96, 96, to >= 0 && to != dragSrc ? Gold : new Color(.35f, .29f, .22f)); GUI.DrawTexture(r, Icon(Item.IsGear(it) ? "Gear" + (it - Item.GearBase) : Item.W(it).model, Item.IsGear(it)));
        string t = to < 0 || to == dragSrc ? null : to == Player.Shop ? $"賣出 +{Item.Price(it)}" : dragSrc == Player.Shop ? $"買下 -{Game.I.stock[dragI].price}" : null; if (t != null) { Box(r.x - 20, r.yMax + 4, 132, 32, Ink); Label(r.x - 20, r.yMax + 4, 132, 32, t, center, Gold); }
    }

    /// <summary>自動測試用：從一點拖到另一點。</summary>
    public static void InvDrag(Vector2 a, Vector2 b) { if (I.CellAt(a, out int s, out int i)) I.Drop(s, i, b); }
    /// <summary>自動測試用：把商人的某樣貨翻到眼前，回傳那一格的中心。</summary>
    public static Vector2 WareAt(int item) { int i = Game.I.stock.FindIndex(k => k.item == item); I.page = Mathf.Max(0, i) / Page; return CellCenter(Player.Shop, Mathf.Max(0, i) % Page); }
}
