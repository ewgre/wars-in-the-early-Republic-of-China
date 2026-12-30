using System.Collections;
using System.Linq;
using UnityEngine;

public partial class AutoTest
{
    /// <summary>將領帶的兵不佔自己的名額；馬的置物空間等級。</summary>
    IEnumerator PartSpace()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; WipeAll(); G.party.Clear(); G.skill[2] = 10; G.money = 99999; P.Teleport(Wild()); yield return null;
        int cap = G.PartyMax; var h = G.Heroes.First(x => !x.mounted); G.JoinHero(h); h.level = 8; while (G.OwnMen < cap) { G.Recruit(Fac.Zhi); if (G.Heads % 10 == 0) yield return null; } yield return null; Check("帶滿了", G.OwnMen == cap, $"{G.OwnMen}/{cap}");
        int key = Game.KeyOf(G.Units.First()); G.Assign(h, key, 10); int led = G.LedMen; Check("撥給將領，名額就空出來", led > 0 && G.OwnMen == cap - led && G.PartyMax == cap, $"自己 {G.OwnMen}/{G.PartyMax} 將領帶 {led}");
        for (int i = 0; i < led; i++) G.Recruit(Fac.Zhi); yield return W(.3f); Check("空出來的名額可以再招滿", G.OwnMen == cap && G.Heads == cap + led, $"共 {G.Heads} 人"); yield return W(1.2f); if (Web.On && !Web.Phone) Check("場上人數有上限", G.party.Count <= 100); HUD.OpenParty(); yield return W(.3f); yield return Shot("space_party"); HUD.Close();
        G.Save(); G.Load(); yield return W(1.5f); HUD.Close(); Check("存檔讀回來人數一樣", G.OwnMen == cap && G.LedMen == led, $"自己 {G.OwnMen} 將領帶 {G.LedMen}"); P.maxHp = P.hp = 1e6f;

        int totalBefore = G.Heads; G.AssignAll();
        Check("分兵人數守恆且不超編", G.Heads == totalBefore && G.LedMen >= led && G.Heroes.All(x => G.LedBy(x) <= Game.CapOf(x)));
        // 馬的置物空間
        var s = World.Sites.First(x => x.kind == SiteKind.Town && x.isle == 0); G.Rooms(s)[0] = 5; G.money = 99999; var k = G.Enroll(new Steed { breed = 1, coat = 1, hp = 60, spd = 60, sta = 60, bty = 60, name = 2 }, s); Check("一開始 1 級，放 16 件", k.sack == 1 && k.Space == 16);
        P.Teleport(s.Pos); G.Load(s, true); while (s.filling) yield return null; var n = Npc.Make("CivGent", Fac.Civil, P.transform.position + Vector3.forward * 2, null); n.role = Role.Stable; n.title = "測試馬販"; n.site = s; n.enabled = false; int m0 = G.money; G.StableMenu(n); Pick("我的馬"); Pick(k.Title); yield return W(.2f); yield return Shot("space_menu"); while (HUD.Find("加大置物空間") >= 0) Pick("加大置物空間"); Check("最高 5 級，放 50 件", k.sack == 5 && k.Space == 50 && G.money == m0 - 3000, $"{k.sack} 級 {k.Space} 件 花 {m0 - G.money}"); HUD.Close();
        P.Teleport(Wild()); yield return W(.3f); G.Saddle(k); yield return null; int got = 0; P.bag.Clear(); while (got < 80) { var d = Pickup.Drop(Weapon.Dadao, P.transform.position); bool ok = P.Take(d); if (!ok) { if (d) Destroy(d.gameObject); break; } got++; } Check("馬鞍袋撿滿 50 件", k.obj.bag.Count == 50, $"馬 {k.obj.bag.Count} 背包 {P.bag.Count}");
        P.bag.Clear(); HUD.OpenBag(); yield return W(.3f); yield return Shot("space_bag"); HUD.TurnSaddle(3); yield return W(.3f); yield return Shot("space_bag4"); int c0 = k.obj.bag.Count; k.obj.bag[49] = 4; HUD.InvClick(HUD.CellCenter(3, 1), 1, 1); Check("翻到最後一頁也拿得出來", k.obj.bag.Count == c0 - 1 && P.bag.LastOrDefault() == 4, $"{k.obj.bag.Count}"); HUD.Close();
        for (int i = 0; i < 12; i++) if (P.bag.Count < Player.BagMax) P.bag.Add(0); Check("背包放不下就不牽進馬廄，東西不會掉滿地", !G.Lodge(k, s) && k.obj && k.obj.bag.Count == 49); k.cash = 4500; G.Save(); G.Load(); yield return W(1.5f); k = G.steeds.First(x => x.id == k.id); Check("馬匹存款按編號保存", k.cash == 4500 && k.CashMax == 5000); Check("等級和東西都存得住", k.sack == 5 && k.obj && k.obj.bag.Count == 49, $"{k.sack} 級 {(k.obj ? k.obj.bag.Count : -1)} 件");
        var kid = Steed.Child(new Steed { sack = 4, id = 901, hp = 50, spd = 50, sta = 50, bty = 50 }, new Steed { sack = 2, id = 902, hp = 50, spd = 50, sta = 50, bty = 50 }); var old = new Steed { id = 5 }.Pack(); old[14] = 0; Check("等級傳給小馬，舊存檔算 1 級", kid.sack == 4 && Steed.Read(old, 0).sack == 1);
    }

    /// <summary>好友房裡接任務，房主這邊：和 taskguest 同時跑。</summary>
    IEnumerator PartTaskHost()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); WipeAll(); P.Teleport(Wild()); yield return null; G.party.Clear(); G.money = 1000; Check("開得了房間", Coop.Open()); var v = World.Sites.First(x => x.kind == SiteKind.Village && x.owner != Fac.Japan && Game.I.LetterOffer(x).to >= 0);
        var el = Npc.Make("Farmer", Fac.Civil, P.transform.position + new Vector3(4, 0, 3), null); el.role = Role.Elder; el.title = "測試村長"; el.site = v; el.enabled = false; IEnumerator Until(System.Func<bool> f, float s) { float a = Time.realtimeSinceStartup; while (!f() && Time.realtimeSinceStartup - a < s) yield return null; }
        yield return Until(() => Coop.AnyFriend, 100); Check("朋友加入了", Coop.AnyFriend); if (!Coop.AnyFriend) yield break;
        yield return Until(() => Coop.FriendMen.Length > 8, 45); Check("朋友在房裡能帶超過八名", Coop.FriendMen.Length > 8 && G.party.Count == 0, $"{Coop.FriendMen.Length} 名"); yield return Until(() => G.quest == Game.Quest.Letter, 45); Check("朋友接到送信", G.quest == Game.Quest.Letter, G.questText); var at = P.transform.position; yield return Until(() => G.quest == Game.Quest.None, 30); Check("朋友送到就算完成，房主不用跟去", G.quest == Game.Quest.None && Flat(at, P.transform.position) < 5 && G.money > 1000, $"{G.money}");
        yield return Until(() => !Coop.AnyFriend, 30); Coop.Stop();
    }
    IEnumerator PartTaskGuest()
    {
        yield return W(1); P.maxHp = P.hp = 1e5f; float t0 = Time.realtimeSinceStartup; while (!Coop.Guest && Time.realtimeSinceStartup - t0 < 90) { if (Web.On) Coop.JoinRoom(Room.Invite); else Coop.Join("127.0.0.1"); yield return W(1); } Check("連得上房主", Coop.Guest); if (!Coop.Guest) yield break; yield return W(2.5f); HUD.Close(); G.money = 500; Coop.Cash = 0;
        IEnumerator Until(System.Func<bool> f, float s) { float a = Time.realtimeSinceStartup; while (!f() && Time.realtimeSinceStartup - a < s) yield return null; } var el = Coop.Puppets.FirstOrDefault(n => n.title == "測試村長"); Check("沒任務時沒有路線", !G.RouteTarget.HasValue); if (!el) { Check("看得到村長", false); yield break; }
        G.skill[2] = 4; yield return W(1.5f); int cap = Web.Phone ? 18 : 30; Check("上限照自己的統帥技能", G.PartyMax == cap && G.BaseMax == 30, $"{G.PartyMax}"); P.Teleport(el.transform.position + new Vector3(1.4f, 0, 0)); yield return W(1); Coop.Talk(el); yield return Until(() => HUD.Find("招募鄉勇") >= 0, 5); if (HUD.Find("招募鄉勇 ×10") >= 0) Pick("招募鄉勇 ×10"); else for (int i = 0; i < 10; i++) { HUD.Close(); yield return W(.5f); Coop.Talk(el); yield return Until(() => HUD.Find("招募鄉勇") >= 0, 4); if (HUD.Find("招募鄉勇") >= 0) Pick("招募鄉勇"); yield return Until(() => Coop.Men.Count > i, 3); } yield return Until(() => Coop.Men.Count >= 10, 6); Check("招到十名，歸自己", Coop.Men.Count == 10 && G.money == 320, $"{Coop.Men.Count} 名 {G.money}"); HUD.Close(); yield return W(.6f); G.money = 500; Coop.Cash = 0; Coop.Talk(el); yield return Until(() => HUD.LastTitle != null, 4); yield return Shot("task_talk"); Check("看得到送信的任務", HUD.Find("密信") >= 0, HUD.LastTitle); if (HUD.Find("密信") >= 0) Pick("密信"); yield return Until(() => Coop.TaskAt.HasValue, 5); HUD.Close(); yield return W(1);
        Check("朋友有目的地和路線", G.RouteTarget.HasValue && G.RouteIsQuest && G.route.Count >= 2 && Coop.TaskText != "", $"{Coop.TaskText} 路線 {G.route.Count} 點 {G.RouteLength:0} 公尺"); yield return Shot("task_world"); HUD.OpenMap(1); yield return W(.4f); yield return Shot("task_map"); HUD.Close(); if (!Coop.TaskAt.HasValue) yield break;
        int pay = Coop.TaskPay, m = G.money; P.Teleport(Coop.TaskAt.Value); yield return Until(() => !Coop.TaskAt.HasValue, 12); yield return W(.5f); Check("送到了，朋友也拿到獎金", pay > 0 && G.money == m + pay && Coop.Cash == pay, $"獎金 {pay}　{m} → {G.money}"); Check("完成後路線消失", !G.RouteTarget.HasValue); Coop.Leave("離開"); yield return W(.5f); Check("離開後不留任務", !Coop.TaskAt.HasValue && Coop.TaskText == "");
    }
}
