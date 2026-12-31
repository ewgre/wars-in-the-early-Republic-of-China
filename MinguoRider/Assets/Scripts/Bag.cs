using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>物品編號：0-19 是武器（Weapon.All），100 起是裝備（Gear.All）。</summary>
public static class Item
{
    public const int GearBase = 100, WareBase = 200;      // 200 起是跑商的貨物
    static readonly int[] Plain = { 8, 14, 60, 45 }, Fine = { 45, 55, 220, 160 };
    public static bool IsGear(int i) => i >= GearBase && i < WareBase; public static bool IsWare(int i) => i >= WareBase;
    public static string Model(int i) => IsWare(i) ? new[] { "Jar", "Crate", "Hay" }[i - WareBase] : IsGear(i) ? G(i).hat >= 0 ? "Hat" + G(i).hat + "_" + (int)G(i).from.FirstOrDefault() : "Gear" + Gear.Shape(i - GearBase) : W(i).model;
    public static Weapon W(int i) => Weapon.All[i];
    public static Gear G(int i) => Gear.All[i - GearBase];
    public static string Name(int i) => IsWare(i) ? Game.Ware[i - WareBase] : IsGear(i) ? G(i).name : W(i).name;
    public static int Tier(int i) => i >= GearBase ? 0 : W(i).tier;
    /// <summary>商人收購二手貨的價錢，遠低於新品。</summary>
    public static int Price(int i) => IsWare(i) ? Game.I.WareSell(i - WareBase) : IsGear(i) ? G(i).price / 2 : W(i).price > 0 ? W(i).price / 5 : W(i).tier == 2 ? 600 : (W(i).tier == 1 ? Fine : Plain)[W(i).kind];
    public static string Text(int i)
    {
        if (IsWare(i)) return Game.I.Quotes(i - WareBase); if (IsGear(i)) return $"{Gear.Slot[G(i).slot]}　{G(i).Text}";
        var w = W(i); return $"{(w.ranged ? "槍械" : "刀槍")}　傷害 {w.dmg:0}{(w.pellets > 1 ? "×" + w.pellets : "")}{(w.auto ? "　連發" : "")}" + (w.ranged ? $"　彈匣 {w.mag} 發　射程 {w.range:0} 公尺" : $"　長度 {w.reach:0.0} 公尺");
    }
}

public partial class Player
{
    public const int BagMax = 12; /// <summary>身邊那匹馬的馬鞍袋放得下幾件，看牠的置物空間等級。</summary>
    public int SaddleMax => NearHorse is Horse h && h ? h.Space : 16;
    public readonly List<int> bag = new List<int>();

    /// <summary>用得到馬鞍袋的馬：騎著的，或十公尺內自己的馬。</summary>
    public Horse NearHorse => horse && horse.Mine ? horse : Horse.All.Where(h => h && h.Mine && Vector3.Distance(h.transform.position, transform.position) < 10).OrderBy(h => Vector3.Distance(h.transform.position, transform.position)).FirstOrDefault();
    public bool HasGear(int k) => worn[Gear.All[k].slot] == k || bag.Contains(Item.GearBase + k) || NearHorse && NearHorse.bag.Contains(Item.GearBase + k);
    public bool Room => bag.Count < BagMax || NearHorse is Horse h && h && h.bag.Count < h.Space;

    /// <summary>騎馬時先放馬鞍袋，走路時先放背包；都滿了回傳 null。</summary>
    string Stow(int item)
    {
        var h = NearHorse; bool inBag = bag.Count < BagMax, inSaddle = h && h.bag.Count < h.Space;
        if (inSaddle && (horse || !inBag)) { h.bag.Add(item); return "馬鞍袋"; }
        if (inBag) { bag.Add(item); return "背包"; }
        return null;
    }

    /// <summary>換下來的東西：放得下就收好，放不下就放在腳邊。</summary>
    void PutAway(int item) { if (Stow(item) == null) { Pickup.DropItem(item, transform.position + transform.right); HUD.Toast($"背包滿了，{Item.Name(item)}放在地上"); } }

    // ------------------------------------------------------------ 撿
    public bool Take(Pickup k)
    {
        if (k.net) { if (Time.time < k.asked) return false; k.asked = Time.time + 1.5f; Coop.Ask(k.netId); return true; }      // 在朋友的世界：先問房主，免得兩個人撿到同一件
        bool ok = k.gear >= 0 ? PickUpGear(k.gear) : PickUp(k.w, !k.spent);
        if (ok) { Pickup.All.Remove(k); Destroy(k.gameObject); } return ok;
    }

    public bool PickUpGear(int k)
    {
        var g = Gear.All[k]; int now = worn[g.slot];
        if (now < 0 || Gear.All[now].price < g.price) { Wear(k); HUD.Toast($"撿到並穿上{g.name}（{g.Text}）"); }
        else { string at = Stow(Item.GearBase + k); if (at == null) { HUD.Toast("背包和馬鞍袋都滿了"); return false; } HUD.Toast($"{g.name}放進{at}"); }
        Game.I.Discover(Item.GearBase + k); Sfx.Play("coin", transform.position, .5f); return true;
    }

    /// <summary>比手上的好就直接裝備，否則收進背包或馬鞍袋。fresh：槍裡還有子彈。</summary>
    public bool PickUp(Weapon n, bool fresh = true)
    {
        var old = slots[n.kind];
        if (old != null && old.tier >= n.tier)
        {
            string at = Stow(n.Id); if (at == null) { HUD.Toast("背包和馬鞍袋都滿了"); return false; }
            if (n.ranged && fresh) reserve[n.kind] += n.mag * 2;
            Game.I.Discover(n.Id); HUD.Toast($"{n.name}放進{at}（可賣 {Item.Price(n.Id)} 大洋）"); Sfx.Play("clang", transform.position, .4f); return true;
        }
        if (n.ranged && fresh) { reserve[n.kind] += n.mag * 2; ammo[n.kind] = n.mag; }
        Hold(n); Game.I.Discover(n.Id); if (old != null) PutAway(old.Id);
        HUD.Toast((n.tier == 2 ? "獲得傳奇武器！" : "獲得") + n.name + $"（按 {n.kind + 1} 使用）"); Sfx.Play(n.tier == 2 ? "gong" : "clang", transform.position, .7f);
        return true;
    }

    void Hold(Weapon n) { slots[n.kind] = n; ammo[n.kind] = Mathf.Min(ammo[n.kind], n.mag); SetSlot(n.kind); }

    // ------------------------------------------------------------ 物品欄操作。src：0 手上武器 1 穿戴 2 背包 3 馬鞍袋 4 物品庫
    public static int Cap(int src) => src == 4 ? Game.VaultMax : src == 3 ? Player.I.SaddleMax : BagMax;
    public List<int> List(int src) => src == 4 ? Game.I.vault : src == 3 ? NearHorse ? NearHorse.bag : null : src == 2 ? bag : null;
    public int At(int src, int i)
    {
        var fit = HUD.Fit; if (fit != null && src < 2) return src == 0 ? i == 0 ? fit.Held.Id : -1 : i < 5 && fit.worn[i] >= 0 ? Item.GearBase + fit.worn[i] : -1;
        if (src == 0) return i < 4 && slots[i] != null ? slots[i].Id : -1;
        if (src == 1) return i < 5 && worn[i] >= 0 ? Item.GearBase + worn[i] : -1;
        if (src == Shop) return i >= 0 && i < Game.I.stock.Count ? Game.I.stock[i].item : -1;
        if (src == Cargo) return i >= 0 && i < 3 && Game.I.cargo[i] > 0 ? Item.WareBase + i : -1;
        var l = List(src); return l != null && i >= 0 && i < l.Count ? l[i] : -1;
    }

    /// <summary>把東西從原本的位置拿出來；最後一把武器不能拿掉。</summary>
    bool Remove(int src, int i)
    {
        if (At(src, i) < 0) return false;
        if (src >= 2) { List(src).RemoveAt(i); return true; }
        var fit = HUD.Fit; if (fit != null) { if (src == 0) { HUD.Toast("夥伴至少要有一把武器，從背包拿另一把就會交換"); return false; } fit.worn[i] = -1; Game.I.Refit(fit); return true; }
        if (src == 1) { worn[i] = -1; RecalcGear(); return true; }
        if (slots.Count(x => x != null) < 2) { HUD.Toast("至少要留一把武器在身上"); return false; }
        slots[i] = null; if (slot == i) SetSlot(Array.FindIndex(slots, x => x != null)); return true;
    }

    /// <summary>背包裡的東西拿來用：換上武器或穿上裝備，原本的放回同一格。</summary>
    public void UseItem(int src, int i)
    {
        int it = At(src, i); if (it < 0 || src < 2 || src >= Shop || HUD.Haggling) return; var l = List(src); var fit = HUD.Fit; int old = Item.IsGear(it) ? At(1, Item.G(it).slot) : At(0, fit != null ? 0 : Item.W(it).kind);
        if (old >= 0) l[i] = old; else l.RemoveAt(i);
        if (fit != null) { if (Item.IsGear(it)) fit.worn[Item.G(it).slot] = it - Item.GearBase; else fit.arm = Item.W(it); Game.I.Refit(fit); }
        else if (Item.IsGear(it)) { worn[Item.G(it).slot] = it - Item.GearBase; RecalcGear(); } else Hold(Item.W(it));
        Sfx.Play("clang", transform.position, .4f);
    }

    public bool MoveItem(int src, int i, int to)
    {
        int it = At(src, i); var l = List(to); if (it < 0 || l == null || src == to || src >= Shop) return false;
        if (l.Count >= Cap(to)) { HUD.Toast(new[] { "背包", "馬鞍袋", "物品庫" }[to - 2] + "滿了"); return false; }
        if (!Remove(src, i)) return false; l.Add(it); return true;
    }

    /// <summary>背包與馬鞍袋的東西一次全部存進物品庫。</summary>
    public void StoreAll() { foreach (int src in new[] { 2, 3 }) while (At(src, 0) >= 0 && Game.I.vault.Count < Game.VaultMax) MoveItem(src, 0, 4); if (Game.I.vault.Count >= Game.VaultMax) HUD.Toast("物品庫滿了"); }

    public void DropItem(int src, int i) { int it = At(src, i); if (it >= 0 && src < Shop && !HUD.Haggling && !Kept(it) && Remove(src, i)) { Pickup.DropItem(it, transform.position + CamForward * 1.6f); if (Coop.On) HUD.Toast("放在地上了，隊友可以撿"); } }
    /// <summary>直接刪掉，不會留在地上。</summary>
    public void Discard(int src, int i) { int it = At(src, i); if (it >= 0 && src < Shop && !HUD.Haggling && !Kept(it) && Remove(src, i)) { if (Coop.Guest) Coop.Gone(it); HUD.Toast($"{Item.Name(it)}已刪除"); } }
    /// <summary>從朋友的世界回來：撿到的帶回家，送出去的從身上拿掉。</summary>
    public int Settle(List<int> got, List<int> gave)
    {
        foreach (int it in gave) { if (bag.Remove(it)) continue; int i = Item.IsGear(it) ? -1 : Array.FindIndex(slots, x => x != null && x.Id == it); if (i >= 0 && slots.Count(x => x != null) > 1) { slots[i] = null; if (slot == i) SetSlot(Array.FindIndex(slots, x => x != null)); } else if (Item.IsGear(it) && worn[Item.G(it).slot] == it - Item.GearBase) { worn[Item.G(it).slot] = -1; RecalcGear(); } }
        foreach (int it in got) if (Stow(it) == null) Pickup.DropItem(it, transform.position + transform.right); return got.Count;
    }

}

/// <summary>物品欄畫面：左邊是身上的裝備，中間背包，右邊馬鞍袋。</summary>
public partial class HUD
{
    bool inv, vaultMode; Npc buyer; int selSrc = -1, selIdx, page; const float Cell = 112, Gap = 6;
    static readonly Dictionary<string, RenderTexture> icons = new Dictionary<string, RenderTexture>();

    public static bool BagOpen => I && I.inv;
    /// <summary>n 不是 null 時是跟商人賣東西。</summary>
    public static void OpenBag(Npc n = null, bool store = false) { Shut(); I.supplyCount="1"; I.inv = true; I.fit = null; if (store) Game.I.UseVault(n.site); I.vaultMode = store; I.buyer = store ? null : n; I.host = n; I.selSrc = I.dragSrc = -1; I.page = I.sPage = 0; Game.I.Restock(store ? null : n); }
    Npc host; const int Page = 20;
    /// <summary>有東西談到一半：先成交或還原，才能穿脫、丟東西。</summary>
    public static bool Haggling { get { if (!I || !I.inv || !I.buyer || !Game.I.Dealing) return false; Toast("先成交或還原，再換裝備"); return true; } }
    static RenderTexture IconOf(int it) => Icon(Item.Model(it), Item.IsGear(it), Item.IsGear(it) ? Item.G(it).tint : Color.white);

    float PanelW => Wide ? 1560 : 1320;
    Vector2 InvOrigin => new Vector2(W / 2 - PanelW / 2, 90);
    int Count(int src) => src == 6 ? vaultMode || Fit != null ? 0 : 3 : src == 5 ? buyer ? Page : 0 : src == 4 ? vaultMode ? Page : 0 : src < 2 && Wide ? 0 : src == 0 ? Fit != null ? 1 : 4 : src == 1 ? 5 : src == 2 ? Player.BagMax : Mathf.Clamp(Player.I.SaddleMax - sPage * SaddlePage, 1, SaddlePage);
    string supplyCount = "1";
    internal static bool AddSupply(Game g,int kind,string text)
    {
        if(kind<0 || kind>=g.extra.Length || !int.TryParse(text,out int count) || count<1 || count>999) return false;
        g.extra[kind]=Mathf.Min(9999,g.extra[kind]+count);
        return true;
    }
    int sPage; const int SaddlePage = 16; int SaddlePages => (Player.I.SaddleMax + SaddlePage - 1) / SaddlePage; public static void TurnSaddle(int k) => I.sPage = k;
    int Index(int src, int i) => src == 4 || src == 5 ? page * Page + i : src == 3 ? sPage * SaddlePage + i : i;
    Rect CellRect(int src, int i)
    {
        var o = InvOrigin + new Vector2(30, 150); float s = Cell + Gap;
        if (src == 6) return new Rect(o.x + 290 + (Wide ? 226 : 0) + i * s, o.y + 3 * s + 34, Cell, Cell);
        if (src < 2) return new Rect(o.x + src * s, o.y + i * s, Cell, Cell);
        return new Rect(o.x + (src >= 4 ? 0 : (src == 2 ? 290 : 800) + (Wide ? 226 : 0)) + i % 4 * s, o.y + i / 4 * s, Cell, Cell);
    }
    /// <summary>自動測試用：某一格的中心座標。</summary>
    public static Vector2 CellCenter(int src, int i) => I.CellRect(src, i).center;

    public static void InvClick(Vector2 at, int button, int clicks, bool ctrl = false)
    {
        var p = Player.I; if (!I.CellAt(at, out int src, out int i)) { if (src >= 0) I.selSrc = -1; return; }
        bool trade = I.buyer, quick = ctrl && button == 0, twice = button == 0 && clicks == 2; I.selSrc = src; I.selIdx = i;
        if (trade && src != Player.Shop && (quick || twice) && Item.Tier(p.At(src, i)) == 2) { HUD.Toast("這是傳奇武器。要賣就拖過去，或按「給他」"); return; }
        if (quick || trade && twice) p.QuickMove(src, i, trade, I.vaultMode);
        else if (I.vaultMode && (button == 1 || twice)) p.MoveItem(src, i, src == 4 ? 2 : 4);
        else if (button == 1) { if (src == Player.Shop) p.Transfer(src, i, -1, 1); else p.MoveItem(src, i, src == 2 ? 3 : 2); }
        else if (twice) { if (src >= 2) p.UseItem(src, i); else p.MoveItem(src, i, 2); }
        if (quick || button == 1 || twice) I.selSrc = -1;
    }
    void Inventory(Player p, Game g)
    {
        if (!ReferenceEquals(buyer, null) && (!buyer || buyer.dead)) EndTrade();
        var o = InvOrigin; var ev = Event.current; float w = PanelW; const float h = 900; bool saddle = p.NearHorse;
        if (sPage >= SaddlePages) sPage = 0; DragEvents(ev); if (page >= Pages) page = 0;
        if (ev.type == EventType.Repaint)
        {
            Box(0, 0, W, H, new Color(0, 0, 0, .45f)); Box(o.x, o.y, w, h, new Color(Ink.r, Ink.g, Ink.b, .96f)); Box(o.x, o.y, 6, h, Red);
            Label(o.x + 30, o.y + 18, 600, 60, vaultMode ? "物品庫" : buyer ? "買賣" : Fit != null ? "夥伴裝備" : "物品欄", big, Gold); Label(o.x + 330, o.y + 32, 960, 34, vaultMode ? $"身上 {g.money} 大洋　　庫存 {g.vaultMoney} 大洋　　只能在{g.VaultName}存取，死掉也不會不見" : Fit != null ? Game.HeroSummary(Fit) : $"大洋 {g.money}　　{g.GearSummary()}", txt, Paper);
            Label(o.x + 30, o.y + 108, 440, 34, vaultMode ? $"物品庫　{g.vault.Count}/{Game.VaultMax}（第 {page + 1}/2 頁）" : buyer ? $"{buyer.title}的貨（第 {page + 1}/{Pages} 頁）" : Fit != null ? Fit.name + "的裝備" : "身上裝備", txt, Gold); float bagX = CellRect(2, 0).x; Label(bagX, o.y + 108, 470, 34, $"背包　{p.bag.Count}/{Player.BagMax}", txt, Gold);
            Label(bagX + 510, o.y + 108, 480, 34, saddle ? $"馬鞍袋　{p.NearHorse.bag.Count}/{p.SaddleMax}" : "馬鞍袋（要在自己的馬旁邊）", txt, saddle ? Gold : new Color(1, 1, 1, .4f));
            if (Count(6) > 0) Label(bagX, CellRect(6, 0).y - 34, 470, 34, $"貨物　{g.CargoCount}/{g.CargoMax}", txt, Gold);
            for (int src = 0; src < 7; src++) for (int i = 0; i < Count(src); i++) DrawCell(p, src, i, src != 3 || saddle);
        }
        if (saddle && SaddlePages > 1 && GUI.Button(new Rect(CellRect(3, 0).x + 338, o.y + 102, 128, 42), $"換頁 {sPage + 1}/{SaddlePages}", btn)) { sPage = (sPage + 1) % SaddlePages; selSrc = -1; }
        FitTabs(g, o.x + 30, o.y - 48);
        // 下方：選取的物品與動作
        int it = selSrc < 0 ? -1 : p.At(selSrc, selIdx); float y = o.y + h - 130, x = o.x + (Wide ? 30 : 320);
        if (it < 0) delKey = -1; if (it < 0) Label(x, y + 6, 1480, Wide ? 34 : 70, vaultMode ? "拖過去，或按住 Ctrl 點一下：存進物品庫，或從物品庫拿到背包。" : buyer ? "左邊是他的，右邊是你的。互相拖過去，或按住 Ctrl 點一下；最後按「成交」一次結清。沒成交就關掉，東西會放回原位。" : "拖到身上，或按住 Ctrl 點一下：直接換上或脫下。右鍵在背包與馬鞍袋之間移動。[E] 關閉", txt, new Color(1, 1, 1, .6f));
        else Label(x, y, 960, 34, $"{Item.Name(it)}　　{Item.Text(it)}　　{(selSrc == Player.Shop ? $"{(g.stock[selIdx].lost ? "贖回" : g.stock[selIdx].back ? "買回" : "售價")} {g.stock[selIdx].price}" : $"收購價 {Item.Price(it)}")} 大洋", txt, TierColor(it));
        float bx = x; int s = selSrc, k = selIdx;
        void B(string t, float bw, Action a) { if (GUI.Button(new Rect(bx, y + 48, bw, 46), t, btn)) { a(); selSrc = -1; } bx += bw + 8; }
        if (vaultMode)
        {
            B("存 100 大洋", 150, () => g.Bank(100)); B("全部存入", 120, () => g.Bank(g.money)); B("取 100 大洋", 150, () => g.Bank(-100)); B("全部取出", 120, () => g.Bank(-g.vaultMoney));
            B("東西全部存入", 170, () => p.StoreAll()); B("換頁", 80, () => page = 1 - page); if (it >= 0) B(s == 4 ? "拿到背包" : "存進物品庫", 150, () => p.MoveItem(s, k, s == 4 ? 2 : 4));
        }
        else if (it >= 0 && s == Player.Shop) { if (Item.IsWare(it)) foreach (int q in new[] { 1, 10, 999 }) { int c = q; B(c == 999 ? "裝滿" : $"拿 {c} 份", 110, () => g.TakeWare(k, -1, c)); } else B($"拿過來　{g.stock[k].price} 大洋", 240, () => g.TakeWare(k)); }
        else if (it >= 0 && s == Player.Cargo) { if (buyer) foreach (int q in new[] { 1, 10, 999 }) { int c = q; B(c == 999 ? "全部給他" : $"給 {c} 份", 130, () => g.GiveWare(s, k, c)); } }
        else if (it >= 0)
        {
            if (buyer) B($"給他　{Item.Price(it)} 大洋", 220, () => g.GiveWare(s, k));
            if (s >= 2) B(Item.IsGear(it) ? "穿上" : "拿來用", 110, () => p.UseItem(s, k));
            if (s != 2) B(s < 2 ? "收進背包" : "移到背包", 130, () => p.MoveItem(s, k, 2)); if (s != 3 && saddle) B("放馬鞍袋", 130, () => p.MoveItem(s, k, 3));
            if (s < Player.Shop) B(p.locked.Contains(it) ? "解鎖" : "鎖定", 90, () => p.Lock(it)); if (!buyer)
            {
                B("丟在地上", 130, () => p.DropItem(s, k)); int key = s * 1000 + k; if (delKey != key) delKey = -1; bool sure = delKey == key;      // 刪除要按兩次
                if (GUI.Button(new Rect(bx, y + 48, 130, 46), sure ? "確定刪除？" : "刪除", btn)) { if (sure) { p.Discard(s, k); selSrc = -1; delKey = -1; } else delKey = key; } bx += 138;
            }
        }
        else if (buyer)
        {
            supplyCount = GUI.TextField(new Rect(bx, y + 48, 64, 46), supplyCount, 3, btn); bx += 72;
            for (int q = 0; q < 3; q++)
            {
                int c = q;
                B($"＋{Game.ExtraName[c]} {Game.ExtraPrice[c]}", c == 2 ? 120 : 205, () => {
                    if(!AddSupply(g,c,supplyCount)) HUD.Toast("請輸入 1 到 999");

                });
            }
        }
        else if (saddle && Fit == null && p.NearHorse.steed is Steed mount && mount.id > 0)
        {
            void Transfer(int amount) { g.money -= amount; mount.cash += amount; }
            B($"存 100（{mount.cash}/{mount.CashMax}）", 300, () => Transfer(Mathf.Max(0, Mathf.Min(100, g.money, mount.CashMax - mount.cash))));
            B("取 100", 120, () => Transfer(-Mathf.Min(100, mount.cash)));
            B("全部取出", 150, () => Transfer(-mount.cash));
        }
        if (buyer) { bx = o.x + w - 616; B("沒鎖定的全給他", 228, () => p.GiveAll()); } if (buyer && Pages > 1) { bx = o.x + w - 704; B("換頁", 80, () => page = (page + 1) % Pages); } bx = o.x + w - 380; if (buyer) { B("普通武器全給他", 240, () => p.GivePlain()); Bill(g, CellRect(2, 0).x, o.y + 690); } bx = o.x + w - 130; B("關閉", 100, () => { var n = host; Close(); if (n) g.Talk(n); });
        if (ev.type == EventType.Repaint) DrawDrag();
    }

    int delKey = -1;
    static Color TierColor(int it) => Item.Tier(it) == 2 ? new Color(1, .75f, .25f) : Item.Tier(it) == 1 ? new Color(.6f, .85f, 1) : Paper;

    void DrawCell(Player p, int src, int c, bool on)
    {
        var r = CellRect(src, c); int i = Index(src, c), it = p.At(src, i); bool sel = src == selSrc && i == selIdx && it >= 0, hover = it >= 0 && r.Contains(Event.current.mousePosition);
        Box(r.x - 2, r.y - 2, r.width + 4, r.height + 4, sel ? Gold : new Color(.35f, .29f, .22f, on ? 1 : .3f)); Box(r.x, r.y, r.width, r.height, hover ? new Color(.33f, .24f, .17f) : new Color(.16f, .13f, .1f, 1));
        if (it < 0) { if (src == 6) Label(r.x, r.y, r.width, r.height, Game.Ware[i], center, new Color(1, 1, 1, .22f)); if (src < 2) Label(r.x, r.y, r.width, r.height, src == 0 && Fit != null ? "武器" : src == 0 ? new[] { "刀", "長槍", "步槍", "手槍" }[i] : Gear.Slot[i], center, new Color(1, 1, 1, .22f)); return; }
        GUI.DrawTexture(new Rect(r.x + 14, r.y + 2, 84, 84), IconOf(it));
        small.alignment = TextAnchor.MiddleCenter; Label(r.x, r.y + 82, r.width, 28, Item.Name(it).Replace("傳奇・", ""), small, TierColor(it));
        if (src < Player.Shop && p.locked.Contains(it)) { Box(r.x + r.width - 28, r.y + r.height - 54, 26, 24, new Color(0, 0, 0, .7f)); small.alignment = TextAnchor.MiddleCenter; Label(r.x + r.width - 38, r.y + r.height - 55, 46, 26, "鎖", small, Gold); }
        if (src == 6) { small.alignment = TextAnchor.UpperLeft; Label(r.x + 6, r.y + 2, 80, 24, "×" + Game.I.cargo[i], small, Paper); }
        if (buyer) { small.alignment = TextAnchor.UpperRight; bool shop = src == Player.Shop; int c0 = shop ? Game.I.stock[i].price : Item.Price(it); Label(r.x, r.y + 2, r.width - 6, 24, c0.ToString(), small, shop && c0 > Game.I.money + Game.I.Giving - Game.I.Taking ? new Color(1, .45f, .38f) : Gold); if (shop && Game.I.stock[i].lost) { small.alignment = TextAnchor.UpperLeft; Label(r.x + 6, r.y + 2, 80, 24, "你的", small, Gold); } else if (shop && Game.I.stock[i].back) { small.alignment = TextAnchor.UpperLeft; Label(r.x + 6, r.y + 2, 80, 24, "買回", small, new Color(.6f, 1, .6f)); } }
        small.alignment = TextAnchor.UpperLeft;
    }

    /// <summary>用一台臨時相機把武器模型拍成圖示，每種只拍一次。</summary>
    static RenderTexture Icon(string model, bool wear, Color tint)
    {
        string key = model + (tint == Color.white ? "" : tint.ToString()); if (icons.TryGetValue(key, out var t) && t && t.IsCreated()) return t;
        t = new RenderTexture(168, 168, 16, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        const int layer = 31; var at = new Vector3(0, 900, 0); var go = Art.Spawn(model, at); if (tint != Color.white && !model.StartsWith("Hat")) Art.Tint(go, tint); Art.SetLayer(go, layer); foreach (var lg in go.GetComponentsInChildren<LODGroup>()) lg.ForceLOD(0);
        var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var e = b.extents;
        // 沿最薄的方向看過去，讓最長的方向斜放在格子裡
        int thin = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2, lng = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2; Vector3 look = Vector3.zero, along = Vector3.zero; look[thin] = 1; along[lng] = 1;
        if (wear) { look = new Vector3(.25f, -.2f, -1).normalized; along = Vector3.up; }      // 穿戴的東西從正前方看
        float half = wear ? Mathf.Max(e.x, e.y) * 1.08f : (e[lng] + e[3 - lng - thin]) * .74f;
        var c = new GameObject("IconCam").AddComponent<Camera>(); c.enabled = false; c.orthographic = true; c.orthographicSize = half; c.cullingMask = 1 << layer; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.16f, .13f, .1f, 1);
        c.nearClipPlane = .1f; c.farClipPlane = 20; c.transform.SetPositionAndRotation(b.center - look * 8, Quaternion.LookRotation(look, along) * Quaternion.Euler(0, 0, wear ? 0 : 45));
        var l = new GameObject("IconLight").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.1f; l.cullingMask = 1 << layer; l.transform.rotation = c.transform.rotation * Quaternion.Euler(35, 25, 0);
        c.targetTexture = t; c.Render(); c.targetTexture = null;
        DestroyImmediate(go); DestroyImmediate(c.gameObject); DestroyImmediate(l.gameObject); icons[key] = t; return t;
    }
}
