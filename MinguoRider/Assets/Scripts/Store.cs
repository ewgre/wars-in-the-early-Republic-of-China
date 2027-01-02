using System.Collections.Generic;
using System.Linq;
#if UNITY_ANDROID && MINGUO_IAP
using UnityEngine.Purchasing;
#endif

/// <summary>Google Play 內購。MINGUO_IAP 由 make_android.ps1 打開；沒打開的 Android 版買不了東西。電腦上只有自動測試會用到假的商店。</summary>
public static class Store
{
    public static readonly string[] Ids = Skins.All.Where(x => !x.free).Select(x => x.id).Append(Skins.Pack).ToArray();
#if UNITY_ANDROID && MINGUO_IAP
    static StoreController shop; static bool opening, listed; static readonly Dictionary<string, string> price = new Dictionary<string, string>();
    public static string Price(string id) => price.TryGetValue(id, out var s) ? s : null;
    static IEnumerable<string> In(Order o) => o.CartOrdered.Items().Select(x => x.Product.definition.id);
    /// <summary>連上商店、拿價格，再問一次這個帳號買過什麼。</summary>
    public static async void Open()
    {
        if (!Skins.Ready || opening || listed) return; opening = true;
        try
        {
            if (shop == null)
            {
                shop = UnityIAPServices.StoreController();
                shop.OnStoreDisconnected += _ => { listed = false; };
                shop.OnProductsFetched += l => { foreach (var p in l) price[p.definition.id] = p.metadata.localizedPriceString; listed = price.Count > 0; shop.FetchPurchases(); };
                shop.OnProductsFetchFailed += _ => HUD.WardNote = "商店現在沒有回應，等一下再試";
                shop.OnPurchasesFetched += o => Skins.Settle(o.ConfirmedOrders.SelectMany(In).Concat(o.PendingOrders.SelectMany(In)).ToArray());
                shop.OnPurchasePending += o => { foreach (var id in In(o)) Skins.Grant(id); shop.ConfirmPurchase(o); };      // 先給東西再回報，中途斷線下次會補
                shop.OnPurchaseConfirmed += o => HUD.WardNote = o is FailedOrder ? "購買還沒完成確認，下次開遊戲會再處理" : "買好了，謝謝支持！";
                shop.OnPurchaseDeferred += _ => HUD.WardNote = "付款處理中，完成後會自動送到";
                shop.OnPurchaseFailed += o => { HUD.WardNote = o.FailureReason == PurchaseFailureReason.UserCancelled ? "" : "沒有買成，也沒有扣款"; if (o.FailureReason == PurchaseFailureReason.DuplicateTransaction) { HUD.WardNote = "這個帳號已經買過了"; shop.FetchPurchases(); } };
            }
            await shop.Connect(); shop.FetchProducts(Ids.Select(id => new ProductDefinition(id, ProductType.NonConsumable)).ToList());
        }
        catch (System.Exception e) { UnityEngine.Debug.LogWarning("商店連不上 " + e.Message); HUD.WardNote = "連不上商店，請確認網路和 Google Play"; }
        opening = false;
    }
    public static void Buy(string id) { if (!listed) { Open(); HUD.WardNote = "連不上商店，請確認網路和 Google Play"; return; } shop.PurchaseProduct(id); }
    public static void Restore() { if (!listed) { Open(); HUD.WardNote = "連不上商店，請確認網路和 Google Play"; return; } shop.RestoreTransactions((ok, _) => { HUD.WardNote = ok ? "已經找回買過的外觀" : "商店現在沒有回應，等一下再試"; if (ok) shop.FetchPurchases(); }); }
#elif UNITY_ANDROID
    public static string Price(string id) => null; public static void Open() { } public static void Buy(string id) { } public static void Restore() => HUD.WardNote = "連不上商店，請確認網路和 Google Play";
#else
    /// <summary>測試用：下一次購買會失敗；帳號裡買過的東西。</summary>
    public static bool Deny; public static readonly HashSet<string> Bought = new HashSet<string>();
    public static string Price(string id) => id == Skins.Pack ? "NT$290" : id.StartsWith("skin_gun") ? "NT$30" : "NT$60"; public static void Open() { }
    public static void Buy(string id) { if (Deny) { HUD.WardNote = "沒有買成，也沒有扣款"; return; } Bought.Add(id); Skins.Grant(id); HUD.WardNote = "買好了，謝謝支持！"; }
    public static void Restore() { Skins.Settle(Bought); HUD.WardNote = "已經找回買過的外觀"; }
#endif
}