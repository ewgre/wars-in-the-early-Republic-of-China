using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

/// <summary>多人連線（電腦版走區域網路，網頁版走房號）：一人開房當房主，最多三個朋友加入房主的世界一起打仗。人物、傷害、時間都由房主算，朋友的電腦只負責自己的角色和畫面。</summary>
public static partial class Coop
{
    public const int Port = 7777, FindPort = 7778, Guests = 3, Version = 9; const float See = 240, Beat = 1 / 14f; const int Most = 120, MaxPacket = 65536;
    enum M : byte { Hello = 1, State, Hit, Take, Put, Miss, Talk, Pick, Ride, Welcome = 10, Spec, Snap, Hurt, Owners, Say, Full, Loot, Got, Page, Herd, Steed, Stay, Reward, Order, Men, War, Mates, Cars, Rungs, Board, Keys, Wheel, Park, Dent, Task, Lead, House }

    /// <summary>一條連線。怎麼傳由子類別決定，之後要接 Steam 好友連線也是多一個子類別。</summary>
    abstract class Link
    {
        public readonly ConcurrentQueue<byte[]> got = new ConcurrentQueue<byte[]>(); public volatile bool dead; public abstract void Send(byte[] b); public abstract void Close();
        public Npc body; public Persona look; public string name = "朋友"; public readonly HashSet<int> told = new HashSet<int>(); public bool ready; public (string t, Action a)[] page; public int pageNo; public Npc with; public Horse pony; public float ponyT, stayT; public float born = Time.realtimeSinceStartup; public readonly List<Npc> men = new List<Npc>(); public readonly List<int[]> units = new List<int[]>(); public int house; public int mode, purse, lead = 10; public Vector3 spot;
    }
    /// <summary>網頁版：瀏覽器之間直接對傳。</summary>
    class WebLink : Link
    {
        public readonly int id; public WebLink(int k) { id = k; } public override void Send(byte[] b) { if (!dead) Room.Send(id, b); } public override void Close() { dead = true; Room.Go("drop", id.ToString()); }
    }
    /// <summary>區域網路：背景執行緒收，主執行緒處理。</summary>
    class LanLink : Link
    {
        public TcpClient tcp; public NetworkStream net; readonly BlockingCollection<byte[]> send = new BlockingCollection<byte[]>(400);
        public LanLink(TcpClient t)
        {
            tcp = t; t.NoDelay = true; t.SendTimeout = 4000; net = t.GetStream();
            new Thread(() => { try { var h = new byte[4]; while (!dead) { Fill(h, 4); int n = BitConverter.ToInt32(h, 0); if (n < 1 || n > MaxPacket || got.Count > 600) break; var b = new byte[n]; Fill(b, n); got.Enqueue(b); } } catch (Exception) { } dead = true; }) { IsBackground = true }.Start();
            new Thread(() => { try { foreach (var b in send.GetConsumingEnumerable()) { net.Write(BitConverter.GetBytes(b.Length), 0, 4); net.Write(b, 0, b.Length); } } catch (Exception) { } dead = true; }) { IsBackground = true }.Start();
        }
        void Fill(byte[] b, int n) { int i = 0; while (i < n) { int k = net.Read(b, i, n - i); if (k <= 0) throw new IOException(); i += k; } }
        public override void Send(byte[] b) { if (!dead && !send.TryAdd(b)) dead = true; }      // 塞了四百個還送不出去，當作斷線
        public override void Close() { dead = true; try { send.CompleteAdding(); tcp.Close(); } catch (Exception) { } }
    }

    static TcpListener door; static UdpClient beacon; static readonly List<Link> links = new List<Link>(); static Link up; static float beat, slow; static int serial = 1;
    static readonly Dictionary<Actor, int> ids = new Dictionary<Actor, int>(); static readonly Dictionary<int, Npc> puppets = new Dictionary<int, Npc>(); static readonly Dictionary<int, float> seen = new Dictionary<int, float>();
    static bool room, joining, wantRoom; static string state = ""; static float heard; static Action menuBack; public static bool Host => door != null || room; public static bool Guest => up != null; public static bool On => Host || Guest; public static int Count => Host ? links.Count(l => l.ready) : puppets.Count; public static float DownFor;
    public static IEnumerable<Vector3> Friends => links.Where(l => l.body).Select(l => l.body.transform.position);
    static string MyName { get { if (Game.I.Named) return Game.I.heroName; string s = Room.Name.Trim(); return s == "" ? "無名氏" : s.Length > 12 ? s.Substring(0, 12) : s; } }

    // ============================================================ 選單
    public static void Menu(Action back)
    {
        if (Web.On) { RoomMenu(back); return; }
        var o = new List<(string, Action)>(); string text;
        if (Host) { text = $"你的位址　{string.Join("　", Mine())}\n同一個網路的朋友會自動找到你。\n\n{(Count == 0 ? "還沒有人加入" : "已加入　" + string.Join("、", links.Where(l => l.ready).Select(l => l.name)))}"; o.Add(("複製位址", () => { GUIUtility.systemCopyBuffer = Mine().FirstOrDefault() ?? ""; Menu(back); })); o.Add(("關閉房間", () => { Stop(); Menu(back); })); }
        else if (Guest) { text = "你在朋友的世界裡。"; o.Add(("離開房間", () => Leave("離開了房間"))); }
        else
        {
            text = "開房的人帶著朋友打自己的天下，最多四人。"; o.Add(("開房間", () => { if (!Open()) HUD.Toast("開不了房間，連接埠 7777 被占用"); Menu(back); })); o.Add(("找附近的房間", () => Search(back)));
            o.Add(("加入剪貼簿裡的位址", () => { if (IPAddress.TryParse((GUIUtility.systemCopyBuffer ?? "").Trim(), out var ip)) Join(ip.ToString()); else { HUD.Toast("剪貼簿裡不是位址"); Menu(back); } }));
        }
        if(On)o.Insert(0,("軍閥爭霸",()=>HouseMenu(()=>Menu(back))));
        o.Add(("返回", back)); HUD.Menu("一起玩", text, o.ToArray()); HUD.back = back;
    }
    const string Head = "一起玩";
    /// <summary>網頁版：開房拿到六個字的房號和連結，朋友輸入房號或點連結就進來。</summary>
    static void RoomMenu(Action back)
    {
        menuBack = back; var o = new List<(string, Action)>(); string text, s = state = Room.State; void Again() => RoomMenu(back);
        if (room && s.StartsWith("open:"))
        {
            text = $"房號　<size=40>{s.Substring(5)}</size>\n\n把房號或連結傳給朋友，最多三個人能進來。\n這是你專用的房號，下次開房還是同一個。\n傳完連結請回到這個畫面，朋友才進得來。\n\n" + (Count == 0 ? "還沒有人加入" : "已加入　" + string.Join("、", links.Where(l => l.ready).Select(l => l.name)));
            if (!Web.Portal && Room.CanShare) o.Add(("分享連結", () => { Room.Go("share", Lang.T("來我的民國亂世一起打天下！")); Again(); })); if (!Web.Portal) o.Add(("複製連結", () => { Room.Go("link", Lang.T("複製這條連結給朋友")); HUD.Toast("連結複製好了，傳給朋友就能加入"); Again(); }));
            o.Add(("複製房號", () => { Room.Go("code", Lang.T("把房號告訴朋友")); HUD.Toast("房號複製好了"); Again(); })); o.Add(("換一個房號", () => { Stop(); room = true; Room.Go("fresh"); Again(); })); o.Add(("關閉房間", () => { Stop(); Again(); }));
        }
        else if (room) { text = "正在開房間……"; o.Add(("取消", () => { Stop(); Again(); })); }
        else if (Guest) { text = "你在朋友的世界裡。"; o.Add(("離開房間", () => Leave("離開了房間"))); }
        else if (joining) { text = s == "joining:wait" ? "房主暫時不在，可能剛好切到別的畫面。\n請他回到遊戲，這裡會自動再試……\n\n一直進不去的話，檢查房號有沒有打錯。" : "正在找朋友的房間……"; o.Add(("取消", () => { joining = false; Room.Go("stop"); Again(); })); }
        else
        {
            text = (s.StartsWith("err:") ? Why(s) + "\n\n" : "") + "和朋友在同一個世界打天下，最多四人。\n加入時帶自己最近的角色，賺到的錢、等級和裝備都會存回自己這邊。"; o.Add(("開房間，邀朋友進來", Invite)); string last = Room.Last; if (last.Length == 6) o.Add(($"回到朋友的房間　{last}", () => JoinRoom(last))); o.Add(("輸入房號加入", () => { string c = new string(Web.Ask(Lang.T("朋友的房號（六個字）"), "").Where(char.IsLetterOrDigit).ToArray()); if (c == "") Again(); else JoinRoom(c); }));
        }
        if(On)o.Insert(0,("軍閥爭霸",()=>HouseMenu(Again)));
        o.Add(room && s.StartsWith("open:") ? ("回到遊戲", null) : ("返回", back)); HUD.Menu(Head, text, o.ToArray()); HUD.back = back;
    }
    static string Why(string s) => s == "err:none" ? "找不到這個房間。房號可能打錯，或朋友已經關掉了。" : s == "err:path" ? "找到房間，但兩邊的網路連不起來。換成手機熱點或另一個 Wi-Fi 再試。" : s == "err:old" ? "這個瀏覽器不支援一起玩，請換成 Chrome、Edge 或 Safari。" : "連不上配對伺服器，請檢查網路再試一次。";
    /// <summary>在標題畫面開房：先進到自己的世界，再開門讓朋友進來。</summary>
    static void Invite() { var g = Game.I; if (!g.title) { Open(); RoomMenu(menuBack); return; } wantRoom = true; if (!g.Resume()) g.NewMenu(); }
    public static void JoinRoom(string code) { if (On || joining) return; joining = true; Room.Go("join", code); RoomMenu(menuBack ?? Game.I.Root); }
    /// <summary>從朋友給的連結打開遊戲：直接加入。</summary>
    public static bool Invited() { if (!Web.On || AutoTest.Running) return false; string c = Room.Invite; if (c == "") return false; menuBack = Game.I.Title; JoinRoom(c); return true; }

    static void Pump()
    {
        if (wantRoom && !Game.I.title) { wantRoom = false; menuBack = Game.I.PauseMenu; Open(); RoomMenu(menuBack); }
        while (Room.Next(out int kind, out int id, out var data))
        {
            if (kind == 1 && room) { var l = new WebLink(id); if (links.Count >= Guests) { l.Send(Pack(M.Full, w => { })); l.Close(); } else links.Add(l); }
            else if (kind == 1 && joining) { joining = false; heard = Time.realtimeSinceStartup; Enter(new WebLink(id)); }
            else { var l = room ? links.FirstOrDefault(x => x is WebLink w && w.id == id) : up is WebLink u && u.id == id ? u : null; if (l == null) continue; if (kind == 2) l.got.Enqueue(data); else if (kind == 3) l.dead = true; }
        }
        string s = Room.State; if (s == state) return; state = s; if (s.StartsWith("err:")) { joining = room = false; } if (HUD.LastTitle == Head || s.StartsWith("err:") && !Guest) RoomMenu(menuBack ?? Game.I.Root);
    }
    static IEnumerable<string> Mine() { try { return Dns.GetHostAddresses(Dns.GetHostName()).Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)).Select(a => a.ToString()).ToArray(); } catch (Exception) { return new string[0]; } }

    static readonly ConcurrentDictionary<string, string> found = new ConcurrentDictionary<string, string>();
    static void Search(Action back)
    {
        found.Clear(); new Thread(() => { try { using (var u = new UdpClient()) { u.EnableBroadcast = true; u.Client.ReceiveTimeout = 1200; var q = System.Text.Encoding.UTF8.GetBytes("MINGUO?"); u.Send(q, q.Length, new IPEndPoint(IPAddress.Broadcast, FindPort)); while (true) { var from = new IPEndPoint(IPAddress.Any, 0); var s = System.Text.Encoding.UTF8.GetString(u.Receive(ref from)); if (s.StartsWith("MINGUO!") && s.Length < 40) found[from.Address.ToString()] = s.Substring(7); } } } catch (Exception) { } }) { IsBackground = true }.Start();
        void Show() { var o = found.Take(8).Select(x => ($"{x.Value}的房間", (Action)(() => Join(x.Key)))).ToList(); o.Add(("重新整理", Show)); o.Add(("返回", () => Menu(back))); HUD.Menu("附近的房間", found.IsEmpty ? "正在找……按「重新整理」看結果。" : "", o.ToArray()); HUD.back = () => Menu(back); }
        Show();
    }

    // ============================================================ 開房、加入、離開
    public static bool Open()
    {
        if (On) return Host; if (Web.On) { joining = false; room = true; Room.Go("host"); return true; }
        try { door = new TcpListener(AutoTest.Running ? IPAddress.Loopback : IPAddress.Any, Port); door.Start(4); } catch (Exception) { door = null; return false; }
        if (AutoTest.Running) return true; string me = MyName; try { var b = beacon = new UdpClient(FindPort); new Thread(() => { try { while (true) { var from = new IPEndPoint(IPAddress.Any, 0); var d = b.Receive(ref from); if (System.Text.Encoding.UTF8.GetString(d) == "MINGUO?") { var r = System.Text.Encoding.UTF8.GetBytes("MINGUO!" + me); b.Send(r, r.Length, from); } } } catch (Exception) { } }) { IsBackground = true }.Start(); } catch (Exception) { }
        Application.runInBackground = true; return true;
    }
    public static void Join(string ip)
    {
        if (On) return; TcpClient t = null; try { t = new TcpClient(); if (!t.ConnectAsync(ip, Port).Wait(3000)) throw new IOException(); } catch (Exception) { t?.Close(); HUD.Toast("連不上這個房間"); return; }
        Enter(new LanLink(t));
    }
    static void Enter(Link l)
    {
        var g = Game.I; if (!AutoTest.Running || g.testKeep) { if (g.title) g.MyOwn(); if (!g.title) g.Save(); } up = l; Application.runInBackground = true; DownFor = 0; Gained.Clear(); Given.Clear(); Cash = Earned = 0; Array.Clear(Kept, 0, Kept.Length); Array.Clear(Haul, 0, 3); mount = null; herd.Clear(); own = !g.title; ClearThings(); g.EnterFriend(); g.DropLadders(); ClearSquad(); HUD.Close(); slow = 0; puppets.Clear(); seen.Clear();
        up.Send(Pack(M.Hello, w => { w.Write(Version); w.Write(MyName); Looks(w); }));
    }
    public static void Stop()
    {
        foreach (var l in links) { l.Close(); DropMen(l); if (l.body) UnityEngine.Object.Destroy(l.body.gameObject); } ResetHouses(); links.Clear(); ids.Clear(); try { door?.Stop(); beacon?.Close(); } catch (Exception) { } door = null; beacon = null; if (Web.On) { room = joining = wantRoom = false; Room.Go("stop"); }
    }
    public static void Leave(string why) { if (!Guest) return; up.Close(); up = null; ResetHouses(); NoTask(); if (Web.On) Room.Go("stop"); ClearHerd(); ClearThings(); foreach (var p in puppets.Values) if (p) UnityEngine.Object.Destroy(p.gameObject); puppets.Clear(); foreach (var k in loot.Values) if (k) UnityEngine.Object.Destroy(k.gameObject); loot.Clear(); Game.I.battle = null; Sitting = false; Game.I.downList.Clear(); Game.I.LeaveFriend(); HUD.Toast(why); }
    public static void Quit() { bool want = wantRoom; Stop(); wantRoom = want; up?.Close(); up = null; }

    // ============================================================ 封包
    static byte[] Pack(M m, Action<BinaryWriter> f) { using (var s = new MemoryStream()) using (var w = new BinaryWriter(s)) { w.Write((byte)m); f(w); w.Flush(); return s.ToArray(); } }
    static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    static float F(BinaryReader r, float a, float b) { float x = r.ReadSingle(); return float.IsNaN(x) ? a : Mathf.Clamp(x, a, b); }      // 對方送來的數字一律夾在合理範圍
    static Vector3 V(BinaryReader r) => new Vector3(F(r, -9000, 9000), F(r, -500, 2000), F(r, -9000, 9000));
    static string S(BinaryReader r, int max) { var s = r.ReadString(); s = new string(s.Where(c => c != '<' && c != '>' && !char.IsControl(c)).ToArray()); return s.Length > max ? s.Substring(0, max) : s; }
    static void Looks(BinaryWriter w) { var p = Player.I; for (int i = 0; i < 5; i++) w.Write((sbyte)p.face[i]); for (int i = 0; i < 5; i++) w.Write(p.shape[i]); for (int i = 0; i < 5; i++) w.Write((sbyte)p.worn[i]); }
    static Persona Looks(BinaryReader r)
    {
        int[] top = { 1, 4, 5, 4, 3 }; var p = new Persona { face = new int[6], shape = new float[5], worn = new int[5] }; for (int i = 0; i < 5; i++) p.face[i] = Mathf.Clamp(r.ReadSByte(), 0, top[i]); for (int i = 0; i < 5; i++) p.shape[i] = F(r, -1, 1);
        for (int i = 0; i < 5; i++) { int k = r.ReadSByte(); p.worn[i] = k >= 0 && k < Gear.All.Length && Gear.All[k].slot == i ? k : -1; } return p;
    }

    // ============================================================ 每一格
    public static void Tick(float dt)
    {
        if (Web.On) Pump(); if (Host) HostTick(dt); else if (Guest) GuestTick(dt);
    }
    static void Read(Link l, Action<M, BinaryReader> f) { int n = 0; while (n++ < 200 && l.got.TryDequeue(out var b)) { try { using (var r = new BinaryReader(new MemoryStream(b))) f((M)r.ReadByte(), r); } catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException || e is IndexOutOfRangeException) { l.dead = true; return; } } }

    static void HostTick(float dt)
    {
        while (door != null && door.Pending()) { var t = door.AcceptTcpClient(); var l = new LanLink(t); if (links.Count >= Guests) { l.Send(Pack(M.Full, w => { })); l.Close(); } else links.Add(l); }
        foreach (var l in links.ToArray())
        {
            Read(l, (m, r) => FromGuest(l, m, r)); if (!l.dead && (l.ready || Time.realtimeSinceStartup - l.born < 8)) continue;
            l.Close(); links.Remove(l); DropMen(l); if (l.pony && !l.pony.rider) Drop(l.pony); if (l.body) UnityEngine.Object.Destroy(l.body.gameObject); if (l.ready) Say(l.name + "離開了");
        }
        foreach (var l in links) if (l.ready && !l.body) { l.body = Friend(l.name, l.look, Player.I.transform.position + Vector3.right * 2); l.body.netBack = l; RaiseMen(l); l.told.Clear(); l.Send(Pack(M.Welcome, w => { V(w, l.body.transform.position); w.Write(World.Hour); })); }      // 房主讀了別的進度
        CarTick(); MenTick(dt); HouseTick(dt); foreach (var a in ids.Keys.Where(a => !a).ToArray()) ids.Remove(a); if ((beat -= dt) > 0 || links.Count == 0) return; beat = Beat; bool lazy = (slow -= Beat) < 0; if (lazy) slow = 2;
        bool floor = (lootT -= Beat) < 0; if (floor) lootT = .4f; half = !half; foreach (var l in links) if (l.ready && l.body) { SendWorld(l, lazy); SendCars(l); if (half) { SendHerd(l); SendRungs(l); } if (floor) SendLoot(l); }
    }
    /// <summary>對房主來說：0 不相干、1 敵人、2 自己人。朋友的電腦照這個分敵我，不看他自己存檔的外交關係。</summary>
    static int Side(Actor a) => a is Player || a.fac == Fac.Player || a is Npc n && n.ally ? 2 : Foe(a as Npc) ? 1 : 0;
    static bool Foe(Npc n) => n && n.ocean>0 ? Game.Hostile(n,Player.I) : n && n.captive <= 0 && !n.duel && !n.neutral && (n.questTarget || n.angry || (n.fac == Fac.Police ? Game.Hostile(n, Player.I) : n.fac != Fac.Civil && Game.I.rel[(int)n.fac] <= -20));      // 房主倒下時也要分得出敵人
    static int Id(Actor a) { if (!ids.TryGetValue(a, out int k)) ids[a] = k = serial = serial % 65000 + 1; return k; }
    static void Say(string s) { HUD.Toast(s); foreach (var l in links) if (l.ready) l.Send(Pack(M.Say, w => w.Write(s))); }

    static void SendWorld(Link l, bool lazy)
    {
        var at = l.body.transform.position; var near = Actor.All.Where(a => a && a != l.body && a.gameObject.activeInHierarchy && !(a is Npc q && (q.below || q.aboard)) && (a is Player || (a.transform.position - at).sqrMagnitude < See * See)).OrderBy(a => a is Player ? -1 : a is Npc w && (w.role != Role.None || w.legend || w.hero != null) ? 0 : (a.transform.position - at).sqrMagnitude).ToList();
        if (near.Count > Most) { var foes = near.Where(a => Side(a) == 1).Take(Most / 2).ToList(); var rest = near.Except(foes).Take(Most - foes.Count); near = rest.Concat(foes).ToList(); }      // 人太多時留一半名額給敵人，不然身邊全是友軍就看不到對面
        foreach (var a in near) { int id = Id(a); if (!l.told.Add(id)) continue; l.Send(Pack(M.Spec, w => Spec(w, id, a))); }
        l.Send(Pack(M.Snap, w => { w.Write(World.Hour); w.Write((ushort)Mathf.Clamp(Game.I.day, 0, 65000)); w.Write((byte)near.Count); foreach (var a in near) { w.Write((ushort)Id(a)); Pose(w, a, l.body); } }));
        if (lazy) l.Send(Pack(M.Owners, w => { w.Write((byte)World.Sites.Count); foreach (var s in World.Sites) w.Write((byte)s.owner); w.Write(Banner.Turned); var hs = Game.I.holes.Take(20).ToList(); w.Write((byte)hs.Count); foreach (var g in hs) { w.Write((byte)World.Sites.IndexOf(g.site)); w.Write((byte)g.site.segs.IndexOf(g)); } foreach (int x in Game.I.pacificState) w.Write((byte)Mathf.Clamp(x, 0, 255)); }));
    }
    // ============================================================ 地上的東西：由房主保管，朋友要撿先問房主
    static readonly Dictionary<int, Pickup> loot = new Dictionary<int, Pickup>(); static int lootId; static float lootT, missT; static readonly List<int> miss = new List<int>(); const float LootSee = 90; const int LootMost = 60; static bool own;
    public static readonly List<int> Gained = new List<int>(), Given = new List<int>(); public static bool Own => own;
    static void SendLoot(Link l)
    {
        var at = l.body.transform.position; var near = Pickup.All.Where(k => k && (k.transform.position - at).sqrMagnitude < LootSee * LootSee).OrderBy(k => (k.transform.position - at).sqrMagnitude).Take(LootMost).ToList();
        l.Send(Pack(M.Loot, w => { w.Write((byte)near.Count); foreach (var k in near) { if (k.netId == 0) k.netId = lootId = lootId % 65000 + 1; w.Write((ushort)k.netId); w.Write((short)k.Id); V(w, k.transform.position); w.Write(k.spent); } }));
    }
    static void ReadLoot(BinaryReader r)
    {
        int n = r.ReadByte(); var have = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            int id = r.ReadUInt16(), item = r.ReadInt16(); var p = V(r); bool spent = r.ReadBoolean(); if (!Pickup.Real(item)) continue; have.Add(id);
            if (loot.TryGetValue(id, out var k) && k && k.Id == item) continue; if (k) UnityEngine.Object.Destroy(k.gameObject); k = Pickup.Lay(item, p); k.net = true; k.netId = id; k.spent = spent; loot[id] = k;
        }
        foreach (int id in loot.Keys.Where(q => !have.Contains(q)).ToArray()) { if (loot[id]) UnityEngine.Object.Destroy(loot[id].gameObject); loot.Remove(id); }
    }
    public static void Ask(int id) => up?.Send(Pack(M.Take, w => w.Write((ushort)id)));
    public static void Put(int item, Vector3 p) { Gone(item); up?.Send(Pack(M.Put, w => { w.Write((short)item); V(w, p); })); }
    /// <summary>朋友身上少了一件：是在這裡撿的就抵銷，是自己帶來的就記下來。</summary>
    public static void Gone(int item) { if (!Gained.Remove(item)) Given.Add(item); }

    static void Spec(BinaryWriter w, int id, Actor a)
    {
        w.Write((ushort)id); var n = a as Npc; bool own = n == null || n.netLook != null; w.Write(own); w.Write(n ? n.name : "CivMan"); w.Write((byte)a.fac); w.Write(n ? n.title ?? "" : MyName); w.Write(n ? n.Known ?? "" : ""); w.Write(n ? n.Coat ?? "" : "Horse"); w.Write(n && n.Look && n.Suit.Kind < 0); w.Write((byte)(n ? n.role : Role.None)); w.Write((byte)(n && n.site != null ? World.Sites.IndexOf(n.site) : 255)); w.Write(n && n.Suit && n.Suit.PacificKit);
        if (n == null) Looks(w); else if (own) { var p = n.netLook; for (int i = 0; i < 5; i++) w.Write((sbyte)p.face[i]); foreach (float x in p.shape) w.Write(x); foreach (int x in p.worn) w.Write((sbyte)x); }
    }
    /// <summary>一個人的位置和動作，二十幾個位元組。</summary>
    static void Pose(BinaryWriter w, Actor a, Npc me = null)
    {
        V(w, a.transform.position); w.Write((byte)(Mathf.Repeat(a.Facing, 360) / 360 * 255)); w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(new Vector3(a.velocity.x, 0, a.velocity.z).magnitude * 8), 0, 127));
        w.Write((byte)((a.dead ? 1 : 0) | (a.aiming ? 2 : 0) | (a.blocking ? 4 : 0) | (a.Mounted ? 8 : 0) | (a.Attacking ? 16 : 0) | (a.atkDir & 3) << 5 | (a.Kneeling ? 128 : 0))); w.Write((sbyte)(a.w != null ? a.w.Id : -1)); w.Write(a.shots); w.Write((byte)Mathf.Clamp(a.hp / Mathf.Max(1, a.maxHp) * 255, 0, 255)); w.Write((sbyte)Mathf.Clamp(a.Pitch, -80, 80)); w.Write((sbyte)CoatOf(a)); w.Write((byte)(!Host ? 0 : me && a is Npc q && q.pal == me ? 3 : Rival(me,a) ? 1 : Side(a)));
    }
    static void Pose(BinaryReader r, Npc n)
    {
        var p = V(r); float y = r.ReadByte() / 255f * 360, v = r.ReadSByte() / 8f; int f = r.ReadByte(), k = r.ReadSByte(); byte shots = r.ReadByte(); float hp = r.ReadByte() / 255f, pitch = r.ReadSByte(); int coat = r.ReadSByte(), side = r.ReadByte(); if (!n) return; if (Guest) { n.mine = side == 3; if (n.mine) side = 2; n.netSide = side; n.ally = side == 2 && n.fac != Fac.Player; } if (coat >= 0 && coat < Horse.Coats.Length && !n.Mounted) n.netCoat = Horse.Coats[coat];
        n.NetPose(p, y, v, (f & 1) != 0, (f & 2) != 0, (f & 4) != 0, (f & 8) != 0, (f & 16) != 0, f >> 5 & 3, k >= 0 && k < Weapon.All.Length ? Weapon.All[k] : null, shots, hp, pitch); n.NetKneel((f & 128) != 0 && (f & 9) == 0);
    }

    static void FromGuest(Link l, M m, BinaryReader r)
    {
        if (m == M.Lead) { l.lead = Mathf.Clamp(r.ReadByte(), 1, 60); return; }
        if (m == M.Hello && !l.ready)
        {
            if (r.ReadInt32() != Version) { l.Send(Pack(M.Say, w => w.Write("兩邊的遊戲版本不同，重新整理網頁再試"))); l.Close(); return; } l.name = S(r, 12); var look = l.look = Looks(r); var at = Player.I.transform.position + Vector3.right * 2; l.body = Friend(l.name, look, at); l.body.netBack = l; l.ready = true; SendScore();
            l.Send(Pack(M.Welcome, w => { V(w, l.body.transform.position); w.Write(World.Hour); })); Say(l.name + "加入了"); if (HUD.LastTitle == Head && Web.On) RoomMenu(menuBack);
        }
        else if (!l.ready) l.dead = true;
        else if(m==M.House)SetHouse(l,r.ReadByte());
        else if (m == M.State) Pose(r, l.body);
        else if (m == M.Miss) { int n = r.ReadByte(); for (int i = 0; i < n; i++) l.told.Remove(r.ReadUInt16()); }
        else if (m == M.Talk) { int id = r.ReadUInt16(); l.purse = Mathf.Clamp(r.ReadInt32(), 0, 9999999); HearTalk(l, id); } else if (m == M.Pick) { int no = r.ReadUInt16(), i = r.ReadByte(); l.purse = Mathf.Clamp(r.ReadInt32(), 0, 9999999); HearPick(l, no, i); } else if (m == M.Order) { int k = r.ReadByte(); HearOrder(l, k, V(r)); } else if (m == M.Ride) HearRide(l, r.ReadUInt16()); else if (m == M.Stay) HearStay(l, r); else if (m == M.Board) HearBoard(l, r.ReadUInt16()); else if (m == M.Wheel) HearWheel(l, r, false); else if (m == M.Park) HearWheel(l, r, true); else if (m == M.Dent) HearDent(l, r);
        else if (m == M.Take)
        {
            int id = r.ReadUInt16(); var k = Pickup.All.FirstOrDefault(x => x && x.netId == id); if (!k || !l.body || l.body.dead || (k.transform.position - l.body.transform.position).sqrMagnitude > 9 * 9) return;
            int item = k.Id; bool spent = k.spent; Pickup.All.Remove(k); UnityEngine.Object.Destroy(k.gameObject); l.Send(Pack(M.Got, w => { w.Write((short)item); w.Write(spent); })); lootT = 0;
        }
        else if (m == M.Put) { int item = r.ReadInt16(); var p = V(r); if (!l.body || !Pickup.Real(item)) return; var at = l.body.transform.position; if ((p - at).sqrMagnitude > 10 * 10) p = at; Pickup.DropItem(item, p); lootT = 0; }
        else if (m == M.Hit)
        {
            int id = r.ReadUInt16(); float d = F(r, 0, 900); var pt = V(r); var dir = V(r); var a = ids.FirstOrDefault(x => x.Value == id).Key; if (!a || a == l.body || a.fac == Fac.Player && !Rival(a,l.body) || a is Npc pal && pal.ally || (a.transform.position - l.body.transform.position).sqrMagnitude > 260 * 260) return; a.Damage(d, l.body, pt, dir);
        }
    }
    static Npc Friend(string name, Persona look, Vector3 at) { var n = Npc.Make("CivMan", Fac.Player, at, Weapon.Dadao, false, null, true); n.title = name; n.maxHp = n.hp = 150; n.Puppet(look); return n; }

    static void GuestTick(float dt)
    {
        var l = up; if (!l.got.IsEmpty) heard = Time.realtimeSinceStartup; else if (Time.realtimeSinceStartup - heard > 4) { heard = Time.realtimeSinceStartup + 6; HUD.Toast("房主那邊停住了，等他回到遊戲畫面"); }
        Read(l, FromHost); if (up == null) return; if (l.dead) { Leave(Web.On ? "和房主斷線了，選單的「一起玩」可以再加入" : "和房主斷線了"); return; }
        var p = Player.I; if (DownFor > 0 && (DownFor -= dt) <= 0) { var h = puppets.Values.FirstOrDefault(n => n && n.netHost); p.Respawn(h ? h.transform.position + Vector3.right * 2 : p.transform.position); }
        foreach (var k in seen.Where(x => Time.realtimeSinceStartup - x.Value > 1.2f).Select(x => x.Key).ToArray()) { seen.Remove(k); if (puppets.TryGetValue(k, out var n) && n) UnityEngine.Object.Destroy(n.gameObject); puppets.Remove(k); }
        MountTick(); Game.I.OweTick(dt); SquadTick(dt); Game.I.LootTick(); if ((beat -= dt) > 0) return; beat = Beat; l.Send(Pack(M.State, w => Pose(w, p))); DriveTick(); TellLead(l);
    }
    static void FromHost(M m, BinaryReader r)
    {
        if (m == M.Welcome) { var p = V(r); World.Hour = F(r, 0, 24); Player.I.Teleport(p); }
        else if (m == M.Loot) ReadLoot(r); else if (m == M.Page) ReadPage(r); else if (m == M.Herd) ReadHerd(r); else if (m == M.Steed) ReadSteed(r); else if (m == M.Men) ReadMen(r); else if (m == M.War) ReadWar(r); else if (m == M.Mates) ReadMates(r); else if (m == M.Cars) ReadCars(r); else if (m == M.Rungs) ReadRungs(r); else if (m == M.Keys) ReadKeys(r.ReadUInt16());
        else if (m == M.Got) { int item = r.ReadInt16(); bool spent = r.ReadBoolean(); if (!Pickup.Real(item)) return; Gained.Add(item); var p = Player.I; if (!(Item.IsGear(item) ? p.PickUpGear(item - Item.GearBase) : p.PickUp(Item.W(item), !spent))) Pickup.DropItem(item, p.transform.position + p.transform.right); }
        else if (m == M.Full) Leave("房間滿了"); else if (m == M.Task) ReadTask(r);
        else if (m == M.Reward) { int xp = Mathf.Clamp(r.ReadInt32(), 0, 5000), loot = Mathf.Clamp(r.ReadInt32(), 0, 6000); var g = Game.I; Earned += xp; Cash += loot; g.money += loot; if (loot > 0) { g.kills++; HUD.Toast($"搜得 {loot} 塊大洋"); } g.GainXp(xp); }
        else if (m == M.Say) HUD.Toast(S(r, 200));
        else if(m==M.House)ReadScore(r);
        else if (m == M.Hurt) { float d = F(r, 0, 900); var dir = V(r); var p = Player.I; if (!p.dead) p.Damage(d, null, p.Chest, dir); }
        else if (m == M.Owners) { int n = r.ReadByte(); for (int i = 0; i < n; i++) { int f = r.ReadByte(); if (i < World.Sites.Count && f < Factions.N && (int)World.Sites[i].owner != f) { World.Sites[i].owner = (Fac)f; World.SetFlag(World.Sites[i]); } } if (r.BaseStream.Position < r.BaseStream.Length) Banner.Turn(r.ReadBoolean()); if (r.BaseStream.Position < r.BaseStream.Length) { var hs = new List<WallSeg>(); int k = Mathf.Min(20, r.ReadByte()); for (int i = 0; i < k; i++) { int a = r.ReadByte(), b = r.ReadByte(); if (a < World.Sites.Count && b < World.Sites[a].segs.Count) hs.Add(World.Sites[a].segs[b]); } Game.I.SameHoles(hs); } if (r.BaseStream.Length - r.BaseStream.Position >= 12) { var sea = new int[12]; for (int i = 0; i < 12; i++) sea[i] = r.ReadByte(); Game.I.friendOcean = sea; } }
        else if (m == M.Spec)
        {
            int id = r.ReadUInt16(); bool own = r.ReadBoolean(); string model = S(r, 30); int f = r.ReadByte(); string title = S(r, 30), known = S(r, 20), coat = S(r, 30); bool civ = r.ReadBoolean(); int role = r.ReadByte(), at = r.ReadByte(); bool gi = r.ReadBoolean(); var look = own ? Looks(r) : null; if (f >= Factions.N || !own && !Real(model)) return;
            if (puppets.TryGetValue(id, out var old) && old) UnityEngine.Object.Destroy(old.gameObject); var n = Npc.Make(own ? "CivMan" : model, (Fac)f, Player.I.transform.position, null, false, null, own || civ); if (title != "") n.title = title; if (role <= (int)Role.Porter) n.role = (Role)role; if (at < World.Sites.Count) n.site = World.Sites[at]; if (known != "") n.Become(known); n.netCoat = Array.IndexOf(Horse.Coats, coat) >= 0 ? coat : null; n.Puppet(look); if (gi && n.Suit) n.Suit.DressPacific(); if (own && !puppets.Values.Any(x => x && x.netHost)) n.netHost = true; puppets[id] = n; seen[id] = Time.realtimeSinceStartup + 2;
        }
        else if (m == M.Snap)
        {
            World.Hour = F(r, 0, 24); Day = r.ReadUInt16(); int n = r.ReadByte(); miss.Clear(); for (int i = 0; i < n; i++) { int id = r.ReadUInt16(); puppets.TryGetValue(id, out var a); if (a) seen[id] = Time.realtimeSinceStartup; else miss.Add(id); Pose(r, a); }
            if (miss.Count > 0 && Time.realtimeSinceStartup > missT) { missT = Time.realtimeSinceStartup + .5f; up.Send(Pack(M.Miss, w => { w.Write((byte)miss.Count); foreach (int id in miss) w.Write((ushort)id); })); }      // 走遠或網路卡住時替身會收掉，再碰面要請房主重新介紹
        }
    }
    static bool Real(string m) => m.Length > 0 && m.All(char.IsLetterOrDigit) && (Kit.Has(m) || Resources.Load<GameObject>("Models/" + m));
    /// <summary>打到替身：朋友的電腦把傷害送給房主；房主把朋友受的傷送回去。</summary>
    public static void Hit(Npc n, float d, Actor from, Vector3 pt, Vector3 dir)
    {
        Art.Puff(pt, new Color(.42f, .06f, .05f, .8f), 5, .13f, 1.6f, .4f); Sfx.Play("hit", pt, .7f); n.Stagger();
        if (Guest) { if (!(from is Player) || n.ally) return; int id = puppets.FirstOrDefault(x => x.Value == n).Key; if (id > 0) up.Send(Pack(M.Hit, w => { w.Write((ushort)id); w.Write(d); V(w, pt); V(w, dir); })); }
        else if (n.netBack is Link l && (!from || from.fac!=Fac.Player || Rival(n,from))) l.Send(Pack(M.Hurt, w => { w.Write(d); V(w, dir); }));
    }
    /// <summary>測試用：連自己開的房間時，模擬朋友那一端。</summary>
    public static Npc AnyFriend => links.FirstOrDefault(l => l.body)?.body; public static Npc[] Puppets => puppets.Values.Where(n => n).ToArray();
}

public abstract partial class Actor { public byte shots; public float Facing => body ? body.eulerAngles.y : transform.eulerAngles.y; public float Pitch => aimPitch; }

public partial class Npc
{
    // 替身：由別台電腦控制的人
    public bool net, netHost; public int netSide; public Persona netLook; public object netBack; public string netCoat, Coat; Vector3 netPos; float netYaw, netSpd, netPitch, netAt; bool netSwing;
    public void Puppet(Persona look) { net = true; follower = false; wander = 0; netPos = transform.position; if (ag.enabled) ag.enabled = false; if (look != null && this.look) { netLook = look; this.look.Looks(look); this.look.Wear(look.worn, false); Art.SetLayer(gameObject, Art.ActorLayer); rends = GetComponentsInChildren<Renderer>(); } }
    public void NetPose(Vector3 p, float yaw, float spd, bool down, bool aim, bool block, bool ride, bool swing, int dir, Weapon x, byte shot, float life, float pitch)
    {
        if ((p - netPos).sqrMagnitude > 400) transform.position = p; netPos = p; netYaw = yaw; netSpd = spd; netPitch = pitch; hp = life * maxHp; aiming = aim; blocking = block;
        if (down != dead) { dead = down; hitbox.enabled = !down && !inCar; if (down) NetRide(false); else { body.localRotation = Quaternion.identity; body.localPosition = Vector3.zero; } }
        if (!down) NetRide(ride); if (x != w) Arm(x); if (swing && !netSwing && w != null && !w.ranged) { atkDir = dir; wind = 0; } if (!swing && wind >= 0) { wind = -1; strike = 0; } netSwing = swing;
        if (shot != shots) { shots = shot; if (w != null && w.ranged && !w.flame) { var o = Chest + Vector3.up * .2f + transform.forward * .7f; Art.Tracer(o, o + Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward * Mathf.Min(w.range, 90)); Sfx.Play(w.sound, o, 1, false); if (suit) suit.Shot(); } }
    }
    public void NetKneel(bool on)
    {
        if (netLook == null) { if (suit && suit.CanKneel) SetKneel(on); return; } if (on == kneel) return; kneel = on; if (suit) suit.Sneak = on; hitbox.height = on ? 1.32f : 1.85f; hitbox.center = Vector3.up * (on ? .66f : .93f);      // 朋友蹲下
    }
    void NetRide(bool on)
    {
        if (on == (horse != null)) return; if (on) { Mount(netCoat ?? "Horse"); rends = GetComponentsInChildren<Renderer>(); return; }
        Destroy(horseBody.gameObject); horse = null; horseBody = null; seated = false; hitbox.height = 1.85f; hitbox.center = Vector3.up * .93f; hitbox.radius = .36f; body.localPosition = Vector3.zero; rends = GetComponentsInChildren<Renderer>();
    }
    void NetTick(float dt)
    {
        var was = transform.position; transform.position = Vector3.Lerp(was, netPos + Quaternion.Euler(0, netYaw, 0) * Vector3.forward * (netSpd * .05f), 1 - Mathf.Exp(-dt * 12)); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, netYaw, 0), 1 - Mathf.Exp(-dt * 14)); velocity = (transform.position - was) / Mathf.Max(dt, .001f); aimPitch = netPitch; if (inCar) return;
        if (dead) { Animate(0, dt); return; } if (wind >= 0) wind += dt; if (strike >= 0 && (strike += dt / .4f) >= 1) strike = -1;
        if (Mounted) { bob = horse.Gait(netSpd, dt, transform.position); horseBody.localPosition = Vector3.zero; body.localPosition = Vector3.up * (.62f + bob); } Animate(Mounted ? 0 : netSpd, dt);
    }
}

public partial class Game
{
    /// <summary>進朋友的世界：自己的世界先收起來，離開時從存檔回來。</summary>
    public void EnterFriend()
    {
        var me = Player.I; if (me.horse) me.Dismount(false); if (me.car) me.ExitVehicle(); foreach (var h in Horse.All.ToArray()) if (h) Destroy(h.gameObject); title = false; battle = null; Mend(); ClearField(); foreach (var u in party) if (u) Destroy(u.gameObject); party.Clear(); rear.Clear(); foreach (var s in World.Sites) if (s.live) Unload(s); foreach (var a in Actor.All.ToArray()) if (a is Npc n) Destroy(n.gameObject); foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject);
    }
    public void LeaveFriend() { if (AutoTest.Running && !testKeep) return; if (!System.IO.File.Exists(SlotPath(slot))) { Title(); return; } Owe(true); Load(slot); }

    // ------------------------------------------------------------ 在朋友的世界賺到的，隨時記在自己這邊；直接關掉網頁也不會不見
    [Serializable] class Owed { public int slot, cash, earned; public bool own; public int[] got, gave, haul, kept, skills, men; }
    public bool testKeep; float oweT; string oweWas; public static string OwePath => SlotPath(1) + ".coop";
    /// <summary>從開始畫面加入：帶自己最近的角色進去；第一次玩就先替他開一份存檔。</summary>
    public void MyOwn()
    {
        try { int k = Latest(); if (k < 0) { k = Enumerable.Range(1, SlotCount).FirstOrDefault(i => !System.IO.File.Exists(SlotPath(i))); if (k == 0) return; System.IO.File.WriteAllText(SlotPath(k), pristine); } Load(k); } catch (Exception e) { Debug.LogWarning("帶不了自己的角色 " + e.Message); }
    }
    public void OweTick(float dt) { if (AutoTest.Running && !testKeep || (oweT -= dt) > 0) return; oweT = 10; Owe(false); }
    void Owe(bool now)
    {
        try
        {
            if (!System.IO.File.Exists(SlotPath(slot))) return; var s = JsonUtility.ToJson(new Owed { slot = slot, own = Coop.Own, cash = Coop.Cash, earned = Coop.Earned, got = Coop.Gained.ToArray(), gave = Coop.Given.ToArray(), haul = Coop.Haul.ToArray(), kept = Coop.Kept.ToArray(), skills = Coop.Own ? SkillState() : new int[0], men = Flat6(Coop.Men) });
            if (s == oweWas && !now) return; oweWas = s; System.IO.File.WriteAllText(OwePath, s);
        }
        catch (Exception e) { Debug.LogWarning("好友房紀錄存不了 " + e.Message); }
    }
    static Owed ReadOwe() { try { return System.IO.File.Exists(OwePath) ? JsonUtility.FromJson<Owed>(System.IO.File.ReadAllText(OwePath)) : null; } catch (Exception) { return null; } }
    /// <summary>讀檔後，把上次在朋友那邊賺到的加進來。</summary>
    void TakeOwe()
    {
        var o = ReadOwe(); if (o == null || o.slot != slot || o.haul == null || o.haul.Length != 3 || o.kept == null || o.kept.Length != Coop.Kept.Length) return; System.IO.File.Delete(OwePath); oweWas = null; Coop.Gained.Clear(); Coop.Given.Clear(); Coop.Men.Clear();
        Coop.Cash = o.cash; Coop.Earned = o.earned; o.haul.CopyTo(Coop.Haul, 0); o.kept.CopyTo(Coop.Kept, 0); var men = new List<int[]>(); for (int i = 0; o.men != null && (i + 1) * UnitLen <= o.men.Length; i++) men.Add(Cut(o.men, i)); var gave = o.own && o.gave != null ? o.gave.ToList() : new List<int>(); int m0 = money, x0 = TotalXp();
        bool dealt = Bring() | BringSkills(o.own && o.skills != null && o.skills.Length > 5 ? o.skills : null) | BringMen(men); int n = Player.I.Settle((o.got ?? new int[0]).ToList(), gave); if (n + gave.Count == 0 && !dealt) return; Save(); HUD.Toast($"帶回在朋友那邊的收穫：大洋 {money - m0:+0;-0;0}　經驗 +{Mathf.Max(0, TotalXp() - x0)}　物品 {n} 件");
    }
    void DropOwe(int k) { var o = ReadOwe(); if (o != null && o.slot == k) System.IO.File.Delete(OwePath); }
    /// <summary>在朋友的世界練的等級和技能；從開始畫面直接加入的人，把賺到的經驗加到自己的進度上。</summary>
    public bool BringSkills(int[] learnt)
    {
        int xp = Coop.Earned; Coop.Earned = 0; if (learnt == null) { if (xp > 0) GainXp(xp); return xp > 0; }
        if (learnt.SequenceEqual(SkillState())) return false; LoadSkills(learnt); var p = Player.I; float before = p.maxHp; p.RecalcGear(); p.hp = Mathf.Min(p.maxHp, p.hp + Mathf.Max(0, p.maxHp - before)); return true;
    }
    /// <summary>在朋友的世界跟雜貨鋪買賣的錢和補給，還有殺敵搜到的錢。</summary>
    public bool Bring() { var k = Coop.Kept; if (Coop.Cash == 0 && k.All(x => x == 0) && Coop.Haul.All(x => x == 0)) return false; var p = Player.I; for (int i = 0; i < 3; i++) cargo[i] = Mathf.Max(0, cargo[i] + Coop.Haul[i]); Array.Clear(Coop.Haul, 0, 3); money = Mathf.Max(0, money + Coop.Cash); p.reserve[2] += k[0] * 20; p.reserve[3] += k[1] * 40; p.meds += k[2]; for (int i = 0; i < 4; i++) p.bombs[i] += k[3 + i]; Coop.Cash = 0; Array.Clear(k, 0, k.Length); return true; }
}