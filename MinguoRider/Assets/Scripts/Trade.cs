using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>騎砍式買賣：兩邊的物品庫一起打開，東西來回拖，按「成交」才一次結清差額；沒成交就全部放回原位。</summary>
public partial class Game
{
    /// <summary>back：剛賣給他的東西，可以照原價買回。lost：玩家戰敗時被收走、流落到這裡的。</summary>
    public struct Goods { public int item, price; public bool back, lost; }
    public readonly List<Goods> stock = new List<Goods>();
    Site shop; readonly List<Goods> got = new List<Goods>(); readonly List<int> sold = new List<int>(); public readonly int[] extra = new int[3];      // extra：步槍子彈、手槍子彈、金創藥
    public static readonly string[] ExtraName = { "步槍子彈 20 發", "手槍子彈 40 發", "金創藥" }; public static readonly int[] ExtraPrice = { 15, 14, 18 };
    readonly List<int> bag0 = new List<int>(), saddle0 = new List<int>(); readonly List<Goods> stock0 = new List<Goods>(); readonly int[] cargo0 = new int[3]; Horse horse0;

    int priceDay = -1;
    public void Restock(Npc n)
    {
        stock.Clear(); shop = n ? n.site : null; if (n == null) { Mark(); return; }
        if (shop != null)
        {
            if (!Coop.Guest) foreach (int i in shop.lost) stock.Add(new Goods { item = i, price = Item.Price(i), lost = true });      // 你的東西放最前面
            if (Coop.Guest && priceDay != Coop.Today) { priceDay = Coop.Today; RollPrices(); }      // 在朋友的世界：行情也每天變
            if (local.ContainsKey(shop)) for (int g = 0; g < 3; g++) stock.Add(new Goods { item = Item.WareBase + g, price = WarePrice(shop, g) });
            if (n.role == Role.Keeper) { Mark(); return; }      // 酒館只收售貨物
            foreach (int i in Trait.Of(shop.owner).goods) if (!Weapon.All[i].Heavy || SellsMg(shop)) stock.Add(new Goods { item = i, price = Weapon.All[i].price });      // 本地特產
        }
        for (int i = 0; i < WeaponPrice.Length; i++) stock.Add(new Goods { item = i, price = WeaponPrice[i] });
        if (shop != null && shop.kind == SiteKind.Town) stock.Add(new Goods { item = Weapon.Flamer, price = Weapon.All[Weapon.Flamer].price });
        for (int i = 0; i < Gear.All.Length; i++) if (Gear.All[i].Sold(shop)) stock.Add(new Goods { item = Item.GearBase + i, price = Gear.All[i].price });
        Mark();
    }

    /// <summary>記住現在的樣子，取消時照這份還原。</summary>
    public void Mark()
    {
        var p = Player.I; got.Clear(); sold.Clear(); for (int i = 0; i < 3; i++) { extra[i] = 0; cargo0[i] = cargo[i]; }
        bag0.Clear(); bag0.AddRange(p.bag); horse0 = p.NearHorse; saddle0.Clear(); if (horse0) saddle0.AddRange(horse0.bag); stock0.Clear(); stock0.AddRange(stock);
    }

    int WareNet(int g) => cargo[g] - cargo0[g];
    public bool Dealing => got.Count > 0 || sold.Count > 0 || extra.Any(x => x > 0) || Enumerable.Range(0, 3).Any(g => WareNet(g) != 0);
    /// <summary>我拿他的東西值多少、我給他的東西值多少。</summary>
    public int Taking => got.Sum(k => k.price) + Enumerable.Range(0, 3).Sum(i => extra[i] * ExtraPrice[i] + (WareNet(i) > 0 ? WareNet(i) * WarePrice(shop, i) : 0));
    public int Giving => sold.Sum(Item.Price) + Enumerable.Range(0, 3).Sum(g => WareNet(g) < 0 ? -WareNet(g) * SellPrice(shop, g) : 0);
    public int WareSell(int g) => shop != null && local.ContainsKey(shop) ? SellPrice(shop, g) : 0;

    /// <summary>從商人那邊拿一樣過來，還沒付錢。to：2 背包 3 馬鞍袋 -1 自動。n：貨物的份數。</summary>
    public bool TakeWare(int i, int to = -1, int n = 1)
    {
        if (i < 0 || i >= stock.Count) return false; var k = stock[i]; var p = Player.I;
        if (Item.IsWare(k.item)) { n = Mathf.Min(n, CargoMax - CargoCount); if (n <= 0) { HUD.Toast($"貨物最多帶 {CargoMax} 份，弟兄越多帶得越多"); return false; } cargo[k.item - Item.WareBase] += n; return true; }
        var h = p.NearHorse; bool inBag = p.bag.Count < Player.BagMax, inSaddle = h && h.bag.Count < h.Space; if (to != 2 && to != 3) to = inBag ? 2 : 3;
        if (!(to == 3 ? inSaddle : inBag)) { HUD.Toast((to == 3 ? inBag || h ? "馬鞍袋" : "背包" : "背包") + "滿了，先把東西給他或騰出空位"); return false; }
        (to == 3 ? h.bag : p.bag).Add(k.item); if (k.back || k.lost) stock.RemoveAt(i);
        if (!(k.back && sold.Remove(k.item))) got.Add(k); return true;
    }

    /// <summary>把自己的東西放到商人那邊；剛從他那裡拿的等於退回。</summary>
    public bool GiveWare(int src, int i, int n = 999)
    {
        var p = Player.I; int it = p.At(src, i); if (it < 0) return false;
        if (Item.IsWare(it)) { if (WareSell(i) == 0) { HUD.Toast("他不收貨物"); return false; } cargo[i] -= Mathf.Min(n, cargo[i]); return true; }
        var l = src == 2 || src == 3 ? p.List(src) : null; if (l == null) return false; if (p.locked.Contains(it) && !JustTook(it)) { HUD.Toast($"{Item.Name(it)}鎖住了，先解鎖才能賣"); return false; } l.RemoveAt(i); int q = got.FindLastIndex(k => k.item == it);
        if (q >= 0) { var k = got[q]; got.RemoveAt(q); if (k.back || k.lost) stock.Insert(0, k); }
        else { sold.Add(it); stock.Insert(0, new Goods { item = it, price = Item.Price(it), back = true }); }
        return true;
    }

    /// <summary>成交：一次結清差額，買來的子彈入袋，身上缺的裝備直接換上。</summary>
    public bool Settle()
    {
        if (!Dealing) return false; var p = Player.I; int due = Giving - Taking; if (money + due < 0) { HUD.Toast($"大洋不夠，還差 {-due - money}"); return false; }
        money += due; if (Coop.Guest) { Coop.Deal(due, got.Select(k => k.item), sold, extra); for (int g = 0; g < 3; g++) Coop.Haul[g] += WareNet(g); } else if (shop != null) { shop.lost.Clear(); shop.lost.AddRange(stock.Where(k => k.lost).Select(k => k.item)); }
        p.reserve[2] += extra[0] * 20; p.reserve[3] += extra[1] * 40; p.meds += extra[2];
        foreach (var k in got) { Discover(k.item); bool fresh = !k.back && !k.lost; if (fresh && !Item.IsGear(k.item) && Item.W(k.item).ranged) p.reserve[Item.W(k.item).kind] += Item.W(k.item).mag * 2; p.WearNew(k.item, fresh); }
        Sfx.Play("coin", p.transform.position); HUD.Toast(due > 0 ? $"成交！他付你 {due} 大洋" : due < 0 ? $"成交！你付他 {-due} 大洋" : "成交！兩不相欠"); Mark(); return true;
    }

    /// <summary>沒有成交：兩邊的東西都放回原位。</summary>
    public void CallOff(bool tell = true)
    {
        if (!Dealing) return; var p = Player.I; p.bag.Clear(); p.bag.AddRange(bag0); if (horse0) { horse0.bag.Clear(); horse0.bag.AddRange(saddle0); }
        cargo0.CopyTo(cargo, 0); stock.Clear(); stock.AddRange(stock0); Mark(); if (tell) HUD.Toast("沒有成交，東西都放回原位");
    }

    // ============================================================ 戰敗：裝備流落到最近的雜貨鋪
    const int LostMax = 80;
    /// <summary>身上、背包、馬鞍袋的武器與裝備，送到離倒下地點最近的雜貨鋪。回傳那座城；沒有東西就回傳 null。</summary>
    Site LoseGear(Vector3 at, out int n)
    {
        var p = Player.I; var l = p.slots.Where(w => w != null && w != Weapon.Dadao).Select(w => w.Id).ToList();      // 普通大刀會留在身上
        l.AddRange(p.worn.Where(k => k >= 0).Select(k => Item.GearBase + k)); l.AddRange(p.bag); foreach (var h in Horse.All) if (h && h.owned && !h.dead) l.AddRange(h.bag);
        n = l.Count; if (n == 0) return null; int isle = World.Isle(at.x, at.z);
        var s = World.Sites.Where(x => x.kind == SiteKind.Town).OrderBy(x => (x.isle == isle ? 0 : 1e5f) + Flat(x.Pos, at)).First(); s.lost.AddRange(l); if (s.lost.Count > LostMax) s.lost.RemoveRange(0, s.lost.Count - LostMax); return s;
    }
}

public partial class Player
{
    public const int Shop = 5, Cargo = 6;

    /// <summary>剛買來的東西，身上那一格是空的就直接裝備。</summary>
    public void WearNew(int it, bool fresh)
    {
        bool gear = Item.IsGear(it); if (gear ? worn[Item.G(it).slot] >= 0 : slots[Item.W(it).kind] != null) return;
        if (!bag.Remove(it) && !(NearHorse && NearHorse.bag.Remove(it))) return;
        if (gear) { worn[Item.G(it).slot] = it - Item.GearBase; RecalcGear(); } else { var w = Item.W(it); Hold(w); if (fresh) ammo[w.kind] = w.mag; }
    }

    /// <summary>把一格的東西搬到另一區：買、賣、存、取、穿、脫都走這裡。</summary>
    public void Transfer(int src, int i, int to, int n = 0)
    {
        if (src == to || At(src, i) < 0) return;
        if (src == Shop) Game.I.TakeWare(i, to, n > 0 ? n : 5); else if (to == Shop) Game.I.GiveWare(src, i, n > 0 ? n : 999); else if (to >= 0 && to < 2) { if (src >= 2) UseItem(src, i); } else MoveItem(src, i, to);
    }

    /// <summary>Ctrl＋點一下：交易時送到對面，物品庫直接存取，平時直接穿脫。</summary>
    public void QuickMove(int src, int i, bool trade, bool store)
    {
        if (trade) Transfer(src, i, src == Shop ? -1 : Shop, 1); else if (store) Transfer(src, i, src == 4 ? 2 : 4); else if (src >= 2) UseItem(src, i); else MoveItem(src, i, 2);
    }

    /// <summary>把背包與馬鞍袋裡所有普通武器放到商人那邊；精良、傳奇與裝備不動，剛拿過來的也不動。</summary>
    public int GivePlain()
    {
        int n = 0; foreach (int src in new[] { 2, 3 }) { var l = List(src); if (l == null) continue; for (int i = l.Count - 1; i >= 0; i--) if (!Item.IsGear(l[i]) && Item.Tier(l[i]) == 0 && !locked.Contains(l[i]) && !Game.I.JustTook(l[i]) && Game.I.GiveWare(src, i)) n++; }
        if (n == 0) HUD.Toast("沒有普通武器可以賣"); return n;
    }
    /// <summary>鎖住的物品：賣不掉、丟不掉、刪不掉。同一種都算。</summary>
    public readonly HashSet<int> locked = new HashSet<int>();
    public void Lock(int it) { if (!locked.Remove(it)) locked.Add(it); HUD.Toast(locked.Contains(it) ? $"{Item.Name(it)}鎖住了，賣東西時不會動到" : $"{Item.Name(it)}解鎖了"); }
    bool Kept(int it) { if (!locked.Contains(it)) return false; HUD.Toast($"{Item.Name(it)}鎖住了，先解鎖"); return true; }
    /// <summary>背包和馬鞍袋裡沒鎖定的，全部放到商人那邊；傳奇武器和剛拿過來的不動。</summary>
    public int GiveAll()
    {
        int n = 0; foreach (int src in new[] { 2, 3 }) { var l = List(src); if (l == null) continue; for (int i = l.Count - 1; i >= 0; i--) if (Item.Tier(l[i]) < 2 && !locked.Contains(l[i]) && !Game.I.JustTook(l[i]) && Game.I.GiveWare(src, i)) n++; }
        HUD.Toast(n == 0 ? "沒有東西可以賣" : $"放了 {n} 件過去，按「成交」才會賣掉"); return n;
    }
}

public partial class Game { public bool JustTook(int it) => got.Any(k => k.item == it); }

public partial class HUD
{
    int dragSrc = -1, dragI; Vector2 dragFrom, dragNow; bool Wide => vaultMode || buyer;
    int Pages => vaultMode ? 2 : Mathf.Max(1, (Game.I.stock.Count + Page - 1) / Page);

    /// <summary>滑鼠在哪一區：0 1 身上 2 背包 3 馬鞍袋 4 物品庫 5 商人 6 貨物；都不是回傳 -1。</summary>
    int Region(Vector2 at)
    {
        for (int s = 0; s < 7; s++) { int n = Count(s); if (n == 0) continue; Rect a = CellRect(s, 0), b = CellRect(s, n - 1), e = CellRect(s, Mathf.Min(3, n - 1)); if (Rect.MinMaxRect(a.xMin, a.yMin, s < 2 ? a.xMax : e.xMax, b.yMax).Contains(at)) return s; }
        return -1;
    }

    bool CellAt(Vector2 at, out int src, out int i)
    {
        for (src = 0; src < 7; src++) for (int c = 0; c < Count(src); c++) if (CellRect(src, c).Contains(at)) { i = Index(src, c); return Player.I.At(src, i) >= 0; }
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
        int to = Region(dragNow); var r = new Rect(dragNow.x - 46, dragNow.y - 46, 92, 92); Box(r.x - 2, r.y - 2, 96, 96, to >= 0 && to != dragSrc ? Gold : new Color(.35f, .29f, .22f)); GUI.DrawTexture(r, IconOf(it));
        string t = to < 0 || to == dragSrc ? null : to == Player.Shop ? "給他" : dragSrc == Player.Shop ? Item.IsWare(it) ? "拿 5 份" : "拿過來" : null; if (t != null) { Box(r.x - 20, r.yMax + 4, 132, 32, Ink); Label(r.x - 20, r.yMax + 4, 132, 32, t, center, Gold); }
    }

    /// <summary>視窗關掉時，還沒成交的東西要放回去。</summary>
    static void EndTrade() { if (I.inv && !ReferenceEquals(I.buyer, null)) { Game.I.CallOff(); I.buyer = null; } }

    /// <summary>右下角的結算：拿了多少、給了多少，最後誰付誰。</summary>
    void Bill(Game g, float x, float y)
    {
        int take = g.Taking, give = g.Giving, due = give - take; bool on = g.Dealing, poor = g.money + due < 0;
        Box(x, y, 980, 74, new Color(.13f, .1f, .08f, 1)); Box(x, y, 4, 74, on ? Gold : new Color(.35f, .29f, .22f));
        Label(x + 18, y + 4, 630, 34, $"我拿他的　{take}　　　我給他的　{give}", txt, Paper);
        string ex = string.Join("、", Enumerable.Range(0, 3).Where(i => g.extra[i] > 0).Select(i => $"{Game.ExtraName[i]}×{g.extra[i]}"));
        Label(x + 18, y + 37, 630, 34, !on ? "把東西拖到對面，談好再一次結清" : (due > 0 ? $"他要付你 {due} 大洋" : due < 0 ? $"你要付他 {-due} 大洋" + (poor ? $"（還差 {-due - g.money}）" : "") : "兩不相欠") + (ex != "" ? "　含" + ex : ""), txt, !on ? new Color(1, 1, 1, .5f) : poor ? new Color(1, .45f, .38f) : Gold);
        GUI.enabled = on; if (GUI.Button(new Rect(x + 655, y + 14, 145, 46), "全部還原", btn)) g.CallOff(false); GUI.enabled = on && !poor; if (GUI.Button(new Rect(x + 810, y + 10, 156, 54), "成　交", btn)) g.Settle(); GUI.enabled = true;
    }

    /// <summary>自動測試用：從一點拖到另一點。</summary>
    public static void InvDrag(Vector2 a, Vector2 b) { if (I.CellAt(a, out int s, out int i)) I.Drop(s, i, b); }
    /// <summary>自動測試用：把商人的某樣貨翻到眼前，回傳那一格的中心。</summary>
    public static Vector2 WareAt(int item, bool lost = false) { int i = Game.I.stock.FindIndex(k => k.item == item && k.lost == lost); I.page = Mathf.Max(0, i) / Page; return CellCenter(Player.Shop, Mathf.Max(0, i) % Page); }
}
