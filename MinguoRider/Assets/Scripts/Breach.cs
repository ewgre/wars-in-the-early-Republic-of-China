using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

/// <summary>一段可以炸開的城牆。</summary>
public class WallSeg { public Site site; public GameObject go; public Vector3 dir; public float o, hurt; public int ok; public Vector3 From, To; public GameObject heap; public readonly List<NavMeshLinkInstance> links = new List<NavMeshLinkInstance>(); public bool Open => heap; public Vector3 Face => site.Pos + dir * (site.half + 1.6f) + Vector3.Cross(Vector3.up, dir) * o; }

/// <summary>點燃的炸藥包：五秒後爆炸。</summary>
public class WallCharge : MonoBehaviour
{
    public const float Fuse = 5; float left = Fuse, spark; public static int Set;
    public static void Light(WallSeg g) { var p = g.Face; p.y = World.H(p.x, p.z) + .1f; var go = Art.Spawn("Satchel", p, Random.value * 360); go.transform.localScale *= 1.5f; go.AddComponent<WallCharge>(); Set++; Sfx.Play("thud", p, .5f); HUD.Toast("炸藥包點著了，快退開！"); }
    void Update()
    {
        if ((spark -= Time.deltaTime) <= 0) { spark = .12f; Art.Puff(transform.position + Vector3.up * .5f, new Color(1, .75f, .3f, .9f), 2, .12f, 1.8f, .4f); }
        if ((left -= Time.deltaTime) > 0) return; Boom.Blast(transform.position + Vector3.up, 7.5f, 200, 700, Player.I); Destroy(gameObject);
    }
}

public partial class Game
{
    public readonly List<WallSeg> holes = new List<WallSeg>();
    /// <summary>要幾個炸藥包才炸得開。</summary>
    public static float WallNeed(Site s) => (s.Size == 2 ? 2 : 1) + (s.def[Wall] >= 2 && Mine(s) ? 1 : 0);

    /// <summary>這一段後面有沒有路通到城中心。擋著石階、公署、房子的不行。</summary>
    public bool Fits(WallSeg g)
    {
        if (g.ok != 0) return g.ok > 0; g.ok = -1; var s = g.site; var side = Vector3.Cross(Vector3.up, g.dir); if (g.dir != Vector3.back) foreach (float a in StairAt) if (g.o + 5 > a - StairRun - 1 && g.o - 5 < a + 1.5f) return false;
        foreach (float x in new[] { 0f, 1.5f, -1.5f })
        {
            var a = s.Pos + g.dir * (s.half + 3.4f) + side * (g.o + x); if (!NavMesh.SamplePosition(World.At(a.x, a.z), out var h1, 2.2f, NavMesh.AllAreas) || Within(s, h1.position)) continue;
            foreach (float k in new[] { 3.4f, 4.6f, 6 })
            {
                var b = s.Pos + g.dir * (s.half - k) + side * (g.o + x); if (!NavMesh.SamplePosition(World.At(b.x, b.z), out var h2, 1.6f, NavMesh.AllAreas) || !Within(s, h2.position)) continue; if (Mathf.Abs(Along(s, g.dir, h2.position) - g.o) > 3 || Mathf.Abs(Along(s, g.dir, h1.position) - g.o) > 3) continue;
                var eye = h2.position + Vector3.up; if (Physics.Raycast(eye, g.dir, out var hit, 12, Art.StaticMask) && !hit.collider.transform.IsChildOf(g.go.transform)) continue; var path = new NavMeshPath(); if (!World.OnNav(s.Pos, 6, out var mid) || !NavMesh.CalculatePath(h2.position, mid, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue; g.From = h1.position; g.To = h2.position; g.ok = 1; return true;
            }
        }
        return false;
    }

    /// <summary>離這個點最近、炸得開的一段。</summary>
    public WallSeg SegNear(Site s, Vector3 p, float r) => s.segs.Where(g => !g.Open && Flat(g.Face, p) < r).OrderBy(g => Flat(g.Face, p)).FirstOrDefault(Fits);

    /// <summary>用炸藥包炸城牆：人在牆邊就自己放，不然派一名步兵去。</summary>
    bool SendWall(Vector3 p)
    {
        if (Coop.Guest) { HUD.Toast("在朋友的世界，由房主來炸城牆"); return false; }
        var s = battle != null && Walled(battle) && battle.live && battle.side == 0 ? battle.site : World.Sites.FirstOrDefault(x => x.live && x.kind == SiteKind.Town && !Mine(x) && x.owner != Fac.Bandit && AtWar(Fac.Player, x.owner) && Mathf.Max(Mathf.Abs(p.x - x.c.x), Mathf.Abs(p.z - x.c.y)) < x.half + 70); if (s == null || Within(s, p) || Mathf.Max(Mathf.Abs(p.x - s.c.x), Mathf.Abs(p.z - s.c.y)) > s.half + 90) return false;
        var aim = p; var cam = Camera.main; if (cam && Physics.Raycast(cam.transform.position, cam.transform.forward, out var h, 160, Art.StaticMask) && s.segs.Any(g => h.collider.transform.IsChildOf(g.go.transform))) aim = h.point; var seg = SegNear(s, aim, 40) ?? SegNear(s, p, 60);
        if (seg == null) { HUD.Toast("這附近的牆後面沒有路，沿著城牆換個地方"); return false; } if (battle == null && !Assault(s)) { HUD.Toast("現在還不能攻城"); return false; }
        if (Flat(seg.Face, p) < 6 && !Player.I.horse) { WallCharge.Light(seg); return true; }
        var n = party.Where(k => k && !k.dead && k.hero == null && !k.charge && !k.Mounted && !k.onWall && k.sap == null && Flat(k.transform.position, p) < 80).OrderBy(k => Flat(k.transform.position, seg.From)).FirstOrDefault(); if (!n) { HUD.Toast("沒有步兵弟兄可以派，自己走到牆邊再放"); return false; }
        n.Sapper(); n.charge = false; n.sap = seg; HUD.Toast("一名弟兄背起炸藥包，往城牆摸過去，掩護他！"); return true;
    }

    /// <summary>爆炸傷到城牆：炸藥包一個就夠，反坦克手雷和戰車砲要好幾發。</summary>
    public void WallShock(Vector3 p, float r, float piercing, Actor from)
    {
        var g = battle; if (piercing < 240 || !Walled(g) || !g.live || g.side == 1 || (from != null ? !MayBreach(from) : g.a != Fac.Japan)) return; var seg = g.site.segs.Where(x => !x.Open && Flat(x.Face, p) < r).OrderBy(x => Flat(x.Face, p)).FirstOrDefault(Fits); if (seg == null) return;
        seg.hurt += (piercing - 150) / 550; if (seg.hurt >= WallNeed(g.site) - .02f) Collapse(seg); else { Art.Puff(seg.Face + Vector3.up * 3, new Color(.6f, .56f, .5f, .8f), 20, .9f, 4, 1.4f); if (piercing > 600) HUD.Toast("城牆裂開了，同一個地方再炸一次！"); }
    }

    /// <summary>多人連線的客人：缺口跟房主一樣。</summary>
    public void SameHoles(List<WallSeg> l) { if (holes.Count > 0 && holes.Any(g => !l.Contains(g))) Mend(); foreach (var g in l) if (!g.Open && Fits(g)) Collapse(g); }
    public bool testHole;
    public void Collapse(WallSeg g)
    {
        if (g.Open) return; var s = g.site; var side = Vector3.Cross(Vector3.up, g.dir); g.go.SetActive(false); g.heap = Rubble(g); holes.Add(g); foreach (var l in Ladder.All.Where(l => l.dir == g.dir && Mathf.Abs(l.o - g.o) < 6.5f).ToArray()) { l.Topple(); if (Player.I.hauling == l) Player.I.hauling = null; Destroy(l.gameObject); }
        foreach (float x in new[] { 0f, 1.7f, -1.7f })      // 三條並排，一個人慢了後面還能走旁邊
        {
            var a1 = g.From; var b1 = g.To; if (x != 0) { if (!NavMesh.SamplePosition(g.From + side * x, out var h1, .6f, NavMesh.AllAreas) || Within(s, h1.position) || !NavMesh.SamplePosition(g.To + side * x, out var h2, .6f, NavMesh.AllAreas) || !Within(s, h2.position)) continue; a1 = h1.position; b1 = h2.position; if (Physics.CapsuleCast(a1 + Vector3.up * .8f, a1 + Vector3.up * 1.5f, .35f, (b1 - a1).normalized, (b1 - a1).magnitude, Art.StaticMask)) continue; }
            g.links.Add(NavMesh.AddLink(new NavMeshLinkData { startPosition = a1, endPosition = b1, width = 1, costModifier = -1, bidirectional = true, area = 0, agentTypeID = 0 })); }
        foreach (var a in Actor.All.ToArray()) if (a is Npc n && !n.net && n.onWall && Flat(n.transform.position, g.Face) < 7.5f) { if (!n.dead) n.Damage(9999, Player.I, n.Chest, g.dir); n.Fling(g.dir * Random.Range(2, 5f) + Vector3.up * Random.Range(3, 6f)); }
        var c = g.Face - g.dir * 1.6f; for (int i = 0; i < Web.Pick(5, 3, 2); i++) Art.Puff(c + side * Random.Range(-4, 4f) + Vector3.up * Random.Range(.5f, 5), new Color(.56f, .52f, .45f, .85f), 26, 2.4f, 6, 2.6f); Sfx.Play("boom", c, 1); Sfx.Play("thud", c, 1); HUD.Toast("城牆炸開一個缺口！從缺口衝進去！"); if (!Coop.Guest) Breached();
    }
    /// <summary>仗打完、你也走遠了，城牆就修好。</summary>
    void HoleTick() { if (holes.Count == 0 || testHole) return; var s = holes[0].site; if ((battle == null || battle.site != s) && Flat(Player.I.transform.position, s.Pos) > s.half + 130) Mend(); }
    public void Mend() { foreach (var g in holes) { foreach (var l in g.links) l.Remove(); g.links.Clear(); if (g.heap) Destroy(g.heap); g.heap = null; g.hurt = 0; g.go.SetActive(true); } holes.Clear(); foreach (var s in World.Sites) foreach (var g in s.segs) g.hurt = 0; }

    /// <summary>缺口：兩側參差的斷牆，中間是能踩過去的碎磚。</summary>
    static GameObject Rubble(WallSeg g)
    {
        var go = new GameObject("Rubble"); go.layer = Art.StaticLayer; go.transform.SetPositionAndRotation(g.go.transform.position, g.go.transform.rotation); var b = new Bounds(); bool any = false; foreach (var mf in g.go.GetComponentsInChildren<MeshCollider>(true)) { var m = mf.sharedMesh.bounds; if (any) b.Encapsulate(m); else b = m; any = true; }
        float z0 = b.center.z, T = Mathf.Clamp(b.size.z * .8f, 1.6f, 4), E = b.extents.x, H = 5.2f; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var r = new System.Random((int)(g.o * 10) + (int)g.site.c.x); float F(float a, float c) => a + (float)r.NextDouble() * (c - a);
        void Box(Vector3 c, Vector3 s, Quaternion q)
        {
            foreach (var d in new[] { Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var u = d == Vector3.up ? Vector3.right : Vector3.Cross(Vector3.up, d); var w = Vector3.Cross(d, u); float su = Mathf.Abs(Vector3.Dot(u, s)) / 2, sw = Mathf.Abs(Vector3.Dot(w, s)) / 2, sd = Mathf.Abs(Vector3.Dot(d, s)) / 2; int k = v.Count; float ox = c.x * .37f + c.z * .21f, oy = c.y * .4f;
                foreach (var (x, y) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { v.Add(c + q * (d * sd + u * (su * x) + w * (sw * y))); n.Add(q * d); uv.Add(new Vector2(ox + x * su * .4f, oy + y * sw * .4f)); }
                t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
            }
        }
        float step = Web.On ? .65f : .43f; foreach (int e in new[] { -1, 1 })
        {
            for (float y = 0; y < H; y += step) for (int k = 0; k < 2; k++) { float L = Mathf.Lerp(2.3f, .35f, y / H) + F(-.3f, .35f), th = T / 2; Box(new Vector3(b.center.x + e * (E - L / 2), y + step / 2, z0 + (k - .5f) * th), new Vector3(L, step + .01f, th), Quaternion.identity); }
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(b.center.x + e * (E - .8f), H / 2, z0); bc.size = new Vector3(1.6f, H, T);
        }
        int bits = Web.Pick(90, 44, 26); for (int i = 0; i < bits; i++) { float x = F(-1, 1), z = F(-1, 1), s = F(.18f, .62f); s *= 1 - .45f * (1 - Mathf.Abs(x)); Box(new Vector3(b.center.x + x * (E - .6f), F(0, .16f), z0 + z * (T / 2 + 2.6f)), new Vector3(s * F(1, 1.7f), s * .6f, s), Quaternion.Euler(F(-22, 22), F(0, 360), F(-22, 22))); }
        var mesh = new Mesh { name = "Rubble" }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = Stonework.Mat(g.site.c.y > 0, g.site.home == Fac.Japan && g.site.isle > 0, 5.2f); return go;
    }

    // ============================================================ 內應
    public static bool Night => World.Hour >= 20 || World.Hour < 5; const int InsideDays = 5, BanDays = 3;
    public bool HasInside(Site s) => s.inside > Clock;
    /// <summary>守門官答不答應：駐軍的主公心情越差、你名聲越好、酒喝得越多，越有機會。</summary>
    public float BribeOdds(Site s) => Mathf.Clamp(.4f + (50 - temper[(int)s.owner]) / 125 + Mathf.Clamp(karma, -50, 50) / 250f + s.drinks * .12f, .05f, .95f);
    static float KeyOdds => Night ? .6f : .3f;
    void PorterMenu(Npc n)
    {
        var s = n.site; var o = new List<(string, System.Action)>(); System.Action me = () => PorterMenu(n); string t; int fee = s.Size == 2 ? 600 : s.Size == 1 ? 320 : 160;
        if (Mine(s) || s.owner == allegiance) t = "「自己人，放心。這道門有我看著。」"; else if (HasInside(s)) t = $"他左右看了看，壓低聲音。\n\n「天黑以後，你的人一到，我就開門。」\n\n約定還剩 {Hours(s.inside - Clock)}"; else if (s.ban > Clock) t = "「你還敢來？滾遠一點，不然我叫人了！」";
        else
        {
            t = $"「城門幾時開、幾時關，都歸我管。」\n\n買通他，或弄到他的鑰匙，{InsideDays} 天內的夜裡來攻城，就有人替你開門。\n\n買通的把握　{OddsWord(BribeOdds(s))}\n偷鑰匙的把握　{OddsWord(KeyOdds)}{(Night ? "" : "，夜裡比較容易")}\n\n大洋 {money}";
            o.Add(($"買通他　{fee} 大洋", () => { if (money < fee) { HUD.Toast("大洋不夠"); me(); } else { money -= fee; Turncoat(n, true); } })); o.Add(("偷他的鑰匙", () => Turncoat(n, false)));
            if (s.drinks < 3) o.Add(("請他喝酒　15 大洋", () => { if (money < 15) HUD.Toast("大洋不夠"); else if (s.drinkDay == day + 1) HUD.Toast("今天喝夠了，明天再來"); else { money -= 15; s.drinks++; s.drinkDay = day + 1; Sfx.Play("coin", n.transform.position); HUD.Toast("幾杯下肚，他話多了起來"); } me(); }));
        }
        o.Add(("告辭", null)); HUD.Menu(n.title, t, o.ToArray());
    }
    public bool Turncoat(Npc n, bool pay, float luck = -1)
    {
        var s = n.site; HUD.Close(); if ((luck < 0 ? Random.value : luck) < (pay ? BribeOdds(s) : KeyOdds)) { s.inside = Clock + InsideDays; Sfx.Play("coin", n.transform.position); HUD.Toast(pay ? $"他收下了錢。{InsideDays} 天內趁夜攻城，他會開門" : $"鑰匙到手了。{InsideDays} 天內趁夜攻城，會有弟兄混進去開門"); return true; }
        s.ban = Clock + BanDays; s.drinks = 0; HUD.Toast(pay ? "「想收買我？來人啊！」他收了錢還翻臉" : "手剛碰到鑰匙就被抓住了！"); Crime(pay ? 40 : 30, pay ? "收買守軍" : "偷竊"); return false;
    }
    /// <summary>夜裡攻城、城門還關著：內應摸黑過去開門。</summary>
    void InsideTick(Battle g)
    {
        if (!Shut || g.side != 0 || g.site == null || !HasInside(g.site) || !Night) return; g.inside++; if (g.inside == 1) HUD.Toast("城裡有火光晃了三下，內應去開門了，撐住！"); if (g.inside < 14) return; g.site.inside = 0; g.site.drinks = 0; MainGate.Unbar(); HUD.Toast("內應打開了城門！衝進去！"); Breached();
    }
    void WaitNight(Site s) { World.Hour = 20.5f; asked = null; HUD.Close(); HUD.Toast("全隊在城外等到天黑"); }

    int[] SaveInside() => World.Sites.SelectMany(s => new[] { Mathf.RoundToInt(s.inside * 100), Mathf.RoundToInt(s.ban * 100), s.drinks, s.drinkDay }).ToArray();
    void LoadInside(int[] a) { Mend(); for (int i = 0; i < World.Sites.Count; i++) { var s = World.Sites[i]; bool ok = a != null && i * 4 + 3 < a.Length; s.inside = ok ? a[i * 4] / 100f : 0; s.ban = ok ? a[i * 4 + 1] / 100f : 0; s.drinks = ok ? a[i * 4 + 2] : 0; s.drinkDay = ok ? a[i * 4 + 3] : 0; } }
}

public partial class Npc
{
    public WallSeg sap; float sapBack; GameObject pack;
    /// <summary>背炸藥包到牆腳放好，點火，退回來。</summary>
    bool WallSap()
    {
        if (sapBack > Time.time) { think = .15f; target = null; gate = null; lad = null; if (World.OnNav(transform.position + sapAway * 9, 5, out var q)) Go(q, 6); return true; }
        if (sap == null) return false; if (sap.Open || Game.I.battle == null || Game.I.battle.site != sap.site) { Unpack(); return false; } think = .15f; target = null; gate = null; lad = null;
        if (Flat2(sap.From - transform.position) > 1.8f) { Go(sap.From, 6); return true; } sapAway = sap.dir; WallCharge.Light(sap); Unpack(); sapBack = Time.time + WallCharge.Fuse + .5f; return true;
    }
    Vector3 sapAway; void Unpack() { sap = null; maxHp /= 2; hp = Mathf.Min(hp, maxHp); if (pack) DestroyImmediate(pack); rends = GetComponentsInChildren<Renderer>(); }
}
