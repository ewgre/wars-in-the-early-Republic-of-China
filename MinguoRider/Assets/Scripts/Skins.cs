using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>手機 App 的外觀：衣服、馬飾、武器。只換樣子，不改能力。素材放在 android_assets，只有 Android 版會帶，別的版本整個功能不會出現。</summary>
public static class Skins
{
    public class Item { public string id, name, say; public int kind, at; public bool free; public Color tint = Color.white; }
    public const int Cloth = 0, Mount = 1, Gun = 2, Hat = 3, Kinds = 4; public const string Pack = "skin_pack_all";
    /// <summary>id 就是 Google Play 的商品編號，上架後不能改。at 是同類裡的第幾套素材，0 是換色。</summary>
    public static readonly Item[] All =
    {
        new Item { id = "free_green", name = "墨綠布衣", say = "原本的衣服染成墨綠色。", free = true, tint = new Color(1.4f, 1.45f, .74f) },
        new Item { id = "free_ochre", name = "赭紅布衣", say = "原本的衣服染成赭紅色。", free = true, tint = new Color(2.3f, 1.1f, .62f) },
        new Item { id = "skin_cloth_marshal", name = "大帥禮服", say = "深藍禮服，金繡、綬帶、肩章一樣不少。", at = 1 },
        new Item { id = "skin_cloth_coat", name = "黑呢大衣", say = "長到膝下的黑呢大衣，配軟軍帽。", at = 2 },
        new Item { id = "skin_cloth_wanderer", name = "江湖俠客", say = "斗笠、短披風，行走江湖的打扮。", at = 3 },
        new Item { id = "skin_cloth_northwest", name = "西北皮襖", say = "羊皮襖、厚毛領，擋得住塞外的風雪。", at = 4 },
        new Item { id = "skin_horse_silver", name = "白馬銀鞍", say = "白馬，銀釘胸帶和銀邊馬鞍。", kind = Mount, at = 1 },
        new Item { id = "skin_horse_tassel", name = "黑馬紅纓", say = "黑馬，頭上、胸前掛滿紅纓。", kind = Mount, at = 2 },
        new Item { id = "skin_horse_brocade", name = "錦緞馬衣", say = "大紅錦緞馬衣，繡金花、鑲藍邊。", kind = Mount, at = 3 },
        new Item { id = "skin_gun_silver", name = "雕花銀槍", say = "長槍和短槍都換成銀色雕花、紅木槍托。", kind = Gun, at = 1 },
        new Item { id = "skin_gun_ebony", name = "烏木鎏金", say = "長槍和短槍都換成烏木槍托、鎏金花紋。", kind = Gun, at = 2 },
        new Item { id = "free_santa", name = "聖誕帽", say = "紅絨帽、白毛邊，帽尖垂著一顆毛球。", kind = Hat, at = 1, free = true },
    };
    static int has = -1; /// <summary>有沒有這個功能：手機 App，而且帶了素材。</summary>
    public static bool Ready { get { if (!Web.App) return false; if (has < 0) has = Resources.Load<GameObject>("HD/Hero/Skinsm") ? 1 : 0; return has == 1; } }

    static string Key(string k) => (AutoTest.Running ? "test_" : "") + k;
    static readonly string[] worn = new string[Kinds]; static readonly HashSet<string> own = new HashSet<string>(); static bool read; public static readonly Item[] trial = new Item[Kinds];
    static void Read() { if (read) return; read = true; for (int i = 0; i < Kinds; i++) worn[i] = PlayerPrefs.GetString(Key("skin" + i), ""); foreach (var x in PlayerPrefs.GetString(Key("skins"), "").Split(',')) if (x != "") own.Add(x); }
    static void Keep() { for (int i = 0; i < Kinds; i++) PlayerPrefs.SetString(Key("skin" + i), worn[i]); PlayerPrefs.SetString(Key("skins"), string.Join(",", own)); PlayerPrefs.Save(); }
    /// <summary>測試用：當成重開遊戲，或全部清掉。</summary>
    public static void Forget(bool wipe) { read = false; own.Clear(); Array.Clear(trial, 0, Kinds); if (wipe) { for (int i = 0; i < Kinds; i++) PlayerPrefs.DeleteKey(Key("skin" + i)); PlayerPrefs.DeleteKey(Key("skins")); } Read(); Redo(); }

    public static bool Owned(Item x) { Read(); return x.free || own.Contains(Pack) || own.Contains(x.id); }
    public static bool OwnAll => All.All(Owned);
    /// <summary>身上這一類正在用的（不算試穿）；沒有就是 null。</summary>
    public static Item Using(int kind) { Read(); var x = Array.Find(All, k => k.id == worn[kind]); return x != null && x.kind == kind && Owned(x) ? x : null; }
    /// <summary>現在要畫出來的：試穿中的優先。</summary>
    public static Item Now(int kind) => !Ready ? null : trial[kind] ?? Using(kind);
    public static int At(int kind) => Now(kind)?.at ?? 0;
    public static void Wear(int kind, Item x) { Read(); trial[kind] = null; worn[kind] = x?.id ?? ""; Keep(); Redo(); }
    public static void Try(Item x) { trial[x.kind] = x; Redo(); }
    public static void EndTry() { bool any = trial.Any(x => x != null); Array.Clear(trial, 0, Kinds); if (any) Redo(); }

    /// <summary>商店說買到了。</summary>
    public static void Grant(string id) { Read(); if (id != Pack && !All.Any(x => x.id == id) || !own.Add(id)) return; Keep(); var k = Array.Find(All, x => x.id == id); if (k != null && trial[k.kind] == k) Wear(k.kind, k); else Redo(); }
    /// <summary>商店給的完整清單：退款的會從這裡消失。</summary>
    public static void Settle(IEnumerable<string> ids) { Read(); var l = new HashSet<string>(ids); if (l.SetEquals(own)) return; own.Clear(); own.UnionWith(l); Keep(); Redo(); }
    static void Redo() { if (Player.I && Ready) Player.I.Reskin(); }

    static readonly string[] Look = { "", "Silver", "Ebony" };
    /// <summary>這把槍要不要換外觀；不是槍就不換。</summary>
    public static bool Paints(Weapon w) => w != null && w.ranged && (w.kind == 2 || w.kind == 3) && Kit.SetOf(w.model).StartsWith("Arms") && Kit.SetOf(w.model) != "ArmsHeavy" && At(Gun) > 0;
    public static void Paint(GameObject g, Weapon w) { if (!g || !Paints(w)) return; var m = Kit.Mat(Kit.SetOf(w.model) + Look[At(Gun)]); foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = m; }
}

public static partial class Kit
{
    public static string SetOf(string model) => set.TryGetValue(model, out var s) ? s : model;
    static Matrix4x4[] rest; static readonly Mesh[] barding = new Mesh[4];
    /// <summary>馬飾：0 拿掉，1 銀鞍（白馬）、2 紅纓（黑馬）、3 錦緞（毛色不變）。</summary>
    public static void Barding(Transform w, string coat, int k)
    {
        if (Fine || rest == null) return; var skin = Enumerable.Range(0, 3).Select(i => w.Find("Skin" + i)?.GetComponent<SkinnedMeshRenderer>()).ToArray(); if (skin.Any(r => !r)) return;
        var old = w.Find("Barding"); if (old) { old.SetParent(null); UnityEngine.Object.Destroy(old.gameObject); } if (k == 1) coat = "HorseWhite"; if (k == 2) coat = "HorseBlack";
        foreach (var r in skin) r.sharedMaterial = coat == "Horse" ? Mat("Horse") : Mat("Horse", coat.Substring(5), "HD/Kit/" + coat + "_A");
        var lg = w.GetComponent<LODGroup>(); var lods = lg.GetLODs(); SkinnedMeshRenderer set = null;
        if (k > 0)
        {
            if (!barding[k])
            {
                var f = Prefab("HorseSet").GetComponentsInChildren<MeshFilter>().First(x => x.name == "Set" + k); var m = UnityEngine.Object.Instantiate(f.sharedMesh); m.name = "Barding" + k; var a = new List<Vector2>(); var b = new List<Vector2>(); m.GetUVs(1, a); m.GetUVs(2, b);
                m.boneWeights = a.Select((q, i) => new BoneWeight { boneIndex0 = Mathf.RoundToInt(q.x), weight0 = q.y, boneIndex1 = Mathf.RoundToInt(b[i].x), weight1 = b[i].y }).ToArray(); m.bindposes = rest.Select(t => t * f.transform.localToWorldMatrix).ToArray(); m.SetUVs(1, (List<Vector2>)null); m.SetUVs(2, (List<Vector2>)null); m.UploadMeshData(true); barding[k] = m;
            }
            var g = new GameObject("Barding") { layer = skin[0].gameObject.layer }; g.transform.SetParent(w, false); set = g.AddComponent<SkinnedMeshRenderer>(); set.sharedMesh = barding[k]; set.bones = skin[0].bones; set.rootBone = skin[0].rootBone; set.localBounds = skin[0].localBounds; set.sharedMaterial = Mat("HorseSet"); set.quality = SkinQuality.Bone2;
        }
        for (int i = 0; i < 3; i++) lods[i].renderers = set && i < 2 ? new Renderer[] { skin[i], set } : new Renderer[] { skin[i] }; lg.SetLODs(lods);
    }
}

public partial class Player
{
    /// <summary>外觀換了：衣服、手上的槍、自己的馬都重畫一次。</summary>
    public void Reskin() { Dress(); if (w != null && w.ranged) Equip(w); foreach (var h in Horse.All) h.Restyle(); if (HUD.WardOpen) Stage(HUD.wardTab); }

    GameObject stage; Light lamp;
    /// <summary>衣櫃的展示：衣服看本人，馬和槍另外擺一個在原地。</summary>
    public void Stage(int tab)
    {
        if (stage) Destroy(stage); stage = null; if (tab < 0) { if (lamp) Destroy(lamp.gameObject); body.gameObject.SetActive(true); return; }
        if (!lamp) { lamp = new GameObject("WardLamp").AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 12; lamp.shadows = LightShadows.None; lamp.cullingMask = 1 << Art.ActorLayer; }
        bool self = tab == Skins.Cloth || tab == Skins.Hat; if (body.gameObject.activeSelf != self) body.gameObject.SetActive(self); if (self) return;
        stage = new GameObject("Stage"); stage.transform.SetPositionAndRotation(transform.position, Quaternion.Euler(0, transform.eulerAngles.y, 0));
        if (tab == Skins.Mount) { var mine = Horse.All.FirstOrDefault(h => h && h.Mine); string coat = Horse.Coats[mine ? mine.coat : 0]; var g = Art.Spawn(coat, stage.transform.position, stage.transform.eulerAngles.y, stage.transform); Kit.Barding(g.transform, coat, Skins.At(Skins.Mount)); }
        else foreach (var (gun, y) in new[] { (slots[2] ?? Weapon.Rifle, 1.5f), (slots[3] ?? Weapon.Pistol, 1.14f) })
        {
            var g = Art.Spawn(gun.model, stage.transform.position, stage.transform.eulerAngles.y, stage.transform); Skins.Paint(g, gun); if (gun.kind == 3) g.transform.localScale = Vector3.one * 1.5f;
            var rs = g.GetComponentsInChildren<MeshRenderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); g.transform.position += stage.transform.position + Vector3.up * y - b.center;
        }
        Art.SetLayer(stage, Art.ActorLayer);
    }
    bool WardCam()
    {
        if (!HUD.WardOpen) return false; int tab = HUD.wardTab; var at = transform.position + Vector3.up * (tab == Skins.Cloth ? .96f : tab == Skins.Hat ? 1.50f : tab == Skins.Mount ? 1.15f : 1.34f); float want = tab == Skins.Cloth ? 3.7f : tab == Skins.Hat ? 1.6f : tab == Skins.Mount ? 5.6f : 1.9f;
        if (horse && (tab == Skins.Cloth || tab == Skins.Hat)) { at = horse.transform.position + Vector3.up * (tab == Skins.Hat ? 2.3f : 1.5f); want = tab == Skins.Hat ? 2.6f : 5.6f; }
        var fwd = Quaternion.Euler(0, transform.eulerAngles.y + HUD.wardYaw, 0) * Vector3.forward; var eye = at + Vector3.up * want * .06f; float d = Physics.SphereCast(at, .15f, (eye + fwd * want - at).normalized, out var hit, want, Art.StaticMask) ? Mathf.Max(1.2f, hit.distance) : want;
        var pos = at + (eye + fwd * want - at).normalized * d; var rot = Quaternion.LookRotation(at - pos); cam.fieldOfView = 34; cam.transform.SetPositionAndRotation(pos + rot * Vector3.right * d * .19f, rot); camPos = transform.position + Vector3.up * 1.6f;
        if (lamp) { lamp.transform.position = pos + rot * new Vector3(-.8f, 1.1f, 0); lamp.intensity = Mathf.Lerp(1.5f, .55f, Mathf.Clamp01(1 - Mathf.Abs(World.Hour - 12.5f) / 7)); } return true;
    }
}

public partial class Horse
{
    int styled; /// <summary>自己的馬換上選好的馬飾；小馬和別人的馬不換。</summary>
    public void Restyle() { int k = Mine && !young ? Skins.At(Skins.Mount) : 0; if (k == styled || !body) return; styled = k; Kit.Barding(body, Coats[coat], k); }
}

public partial class HUD
{
    bool wardOn; Action wardThen; Skins.Item wardPick; public static int wardTab; public static float wardYaw; public static bool WardOpen => I && I.wardOn; public static string WardNote = "";
    public static void OpenWard(Action then) { if (Player.I.Driving) { Toast("先下車再開衣櫃"); return; } Shut(); I.wardOn = true; I.wardThen = then; WardNote = ""; Store.Open(); WardTab(Skins.Cloth); }
    public static void WardTab(int k) { wardTab = k; wardYaw = k == Skins.Cloth || k == Skins.Hat ? 20 : k == Skins.Mount ? 62 : 90; I.wardPick = Skins.Now(k); Player.I.Stage(k); }
    /// <summary>點一套：有的直接換上，沒有的先試穿。null 是原本的樣子。</summary>
    public static void WardPick(Skins.Item x) { I.wardPick = x; WardNote = ""; if (x == null || Skins.Owned(x)) Skins.Wear(wardTab, x); else Skins.Try(x); }
    public static void WardBuy(string id) { WardNote = "等商店回應…"; Store.Buy(id); }
    public static void WardDone() { var then = I.wardThen; Close(); then?.Invoke(); }
    void EndWard() { wardOn = false; wardPick = null; Skins.EndTry(); Player.I.Stage(-1); }

    void WardPanel(Player p)
    {
        float w = 620, x = W - w - 50, y = 50, h = 980, ix = x + 36, iw = w - 72, ly = y + 92; var ev = Event.current; Box(x, y, w, h, new Color(Ink.r, Ink.g, Ink.b, .94f)); Box(x, y, 6, h, Red); Label(ix, y + 14, 400, 60, "衣櫃", big, Gold);
        var tabs = new[] { "衣服", "戰馬", "武器", "帽子" }; for (int i = 0; i < Skins.Kinds; i++) { var r = new Rect(ix + i * (iw + 10) / Skins.Kinds, ly, (iw + 10) / Skins.Kinds - 10, 54); if (GUI.Button(r, "", btn) && wardTab != i) { Skins.EndTry(); WardTab(i); } if (wardTab == i) Box(r.x, r.yMax - 5, r.width, 5, Gold); Label(r.x, r.y, r.width, r.height, tabs[i], center, wardTab == i ? Gold : Paper); } ly += 68;
        foreach (var it in new Skins.Item[] { null }.Concat(Skins.All.Where(k => k.kind == wardTab)))
        {
            var r = new Rect(ix, ly, iw, 52); if (GUI.Button(r, "", btn)) WardPick(it); bool sel = wardPick == it, mine = it == null || Skins.Owned(it), use = Skins.Using(wardTab) == it; if (sel) Box(r.x, r.y, 5, r.height, Gold);
            Label(r.x + 20, r.y + 9, 320, 36, it == null ? "原本的樣子" : it.name, txt, sel ? Gold : Paper); string tag = use ? "使用中" : it != null && it.free ? "免費" : mine ? it == null ? "" : "已擁有" : Store.Price(it.id) ?? "";
            small.alignment = TextAnchor.MiddleRight; Label(r.x + 330, r.y, iw - 348, r.height, tag, small, use ? new Color(.55f, .9f, .55f) : mine ? new Color(1, 1, 1, .6f) : Gold); small.alignment = TextAnchor.UpperLeft; ly += 58;
        }
        ly = y + 578; if (wardPick != null) Label(ix, ly, iw, 64, wardPick.say, txt, Paper); ly += 72;
        if (wardPick != null && !Skins.Owned(wardPick)) { string c = Store.Price(wardPick.id); if (Gold2(new Rect(ix, ly, iw, 60), c == null ? "商店還沒連上" : "買下這套　" + c) && c != null) WardBuy(wardPick.id); }
        ly += 70; if (!Skins.OwnAll) { string c = Store.Price(Skins.Pack); if (c != null && GUI.Button(new Rect(ix, ly, iw, 54), "", btn)) WardBuy(Skins.Pack); if (c != null) Label(ix, ly, iw, 54, "全套包：九套全部　" + c, center, Paper); }
        ly += 66; if (GUI.Button(new Rect(ix, ly, iw / 2 - 5, 54), "", btn)) { WardNote = "等商店回應…"; Store.Restore(); } Label(ix, ly, iw / 2 - 5, 54, "恢復購買", center, Paper); if (GUI.Button(new Rect(ix + iw / 2 + 5, ly, iw / 2 - 5, 54), "", btn)) { WardDone(); return; } Label(ix + iw / 2 + 5, ly, iw / 2 - 5, 54, "完成", center, Gold);
        small.wordWrap = true; Label(ix, ly + 62, iw, 54, WardNote != "" ? WardNote : "只換外觀，不影響能力。買一次就一直是你的，換手機登入同一個 Google 帳號可以拿回來。", small, WardNote != "" ? Gold : new Color(1, 1, 1, .6f)); small.wordWrap = false;
        if (ev.type == EventType.MouseDown && ev.mousePosition.x < x) turnAt = ev.mousePosition.x; if (ev.rawType == EventType.MouseUp) turnAt = -1; if (ev.type == EventType.MouseDrag && turnAt >= 0) { wardYaw += (ev.mousePosition.x - turnAt) * .4f; turnAt = ev.mousePosition.x; }
    }
    bool Gold2(Rect r, string s) { bool hit = GUI.Button(r, "", btn); Box(r.x, r.y, r.width, r.height, new Color(.78f, .55f, .16f)); Label(r.x, r.y, r.width, r.height, s, center, Color.white); return hit; }
}