using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>GTA 式導航：在地圖上標點，沿道路規劃路線，並在世界裡立一道光柱。</summary>
public partial class Game
{
    public Vector3? waypoint; public readonly List<Vector3> route = new List<Vector3>();
    public bool RouteIsQuest => !waypoint.HasValue && (Coop.Guest ? Coop.TaskAt.HasValue : quest != Quest.None);
    public Vector3? RouteTarget => waypoint ?? (Coop.Guest ? Coop.TaskAt : quest != Quest.None ? questPos : Guide);
    static readonly Color WayColor = new Color(.8f, .45f, 1), QuestColor = new Color(1, .85f, .2f);
    public Color RouteColor => RouteIsQuest || Guiding ? QuestColor : WayColor;
    /// <summary>剛開始玩、手上沒有任務時，直接把下一步標在世界裡：先是馬，再來是村長。</summary>
    public bool testGuide; Vector3? guide; float guideT = -9; public bool Guiding => !Coop.Guest && !waypoint.HasValue && quest == Quest.None && Guide.HasValue;
    public string GuideWord => step == 0 ? "你的馬" : "村長";
    public Vector3? Guide
    {
        get
        {
            if (step > 3 || AutoTest.Running && !testGuide || Owned > 0) return null; if (Time.time - guideT < .5f && Time.time >= guideT) return guide; guideT = Time.time; guide = null; var p = Player.I.transform.position;
            if (step == 0) { float d = 1e9f; foreach (var h in Horse.All) if (h && h.owned && !h.dead && !h.rider) { float q = Flat(h.transform.position, p); if (q < d) { d = q; guide = h.transform.position; } } return guide; }
            var s = SiteOf("青石村"); guide = s.Pos; foreach (var a in Actor.All) if (a is Npc n && n.role == Role.Elder && n.site == s && !n.dead) guide = n.transform.position; return guide;
        }
    }
    Vector2[] node; bool[] sail; List<int>[] link; MeshRenderer beam; float routeT;

    public void SetWaypoint(Vector3? p)
    {
        waypoint = p.HasValue ? World.At(p.Value.x, p.Value.z) : (Vector3?)null; PlanRoute();
        if (p.HasValue) Sfx.Play("coin", Player.I.transform.position, .4f);
    }

    /// <summary>把所有道路切成 10 公尺一點，路口相近的點互相接起來。</summary>
    void BuildRoadGraph()
    {
        var n = new List<Vector2>(); var road = new List<int>(); var l = new List<List<int>>(); var ends = new List<int>();
        for (int r = 0; r < World.Roads.Count; r++)
        {
            var line = World.Roads[r]; int first = n.Count;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                int k = Mathf.Max(1, Mathf.CeilToInt((line[i + 1] - line[i]).magnitude / 10));
                for (int j = i == 0 ? 0 : 1; j <= k; j++)
                {
                    n.Add(Vector2.Lerp(line[i], line[i + 1], j / (float)k)); road.Add(r); l.Add(new List<int>());
                    int m = n.Count - 1; if (m > first) { l[m].Add(m - 1); l[m - 1].Add(m); }
                }
            }
            ends.Add(first); ends.Add(n.Count - 1);
        }
        void Join(int a, int b) { if (!l[a].Contains(b)) { l[a].Add(b); l[b].Add(a); } }
        for (int a = 0; a < n.Count; a++) for (int b = a + 1; b < n.Count; b++) if (road[a] != road[b] && (n[a] - n[b]).sqrMagnitude < 9 * 9) Join(a, b);
        foreach (int e in ends)                                                   // 路的盡頭接到最近的另一條路
        {
            int best = -1; float d = 95 * 95;
            for (int b = 0; b < n.Count; b++) { float q = (n[e] - n[b]).sqrMagnitude; if (road[b] != road[e] && q < d) { d = q; best = b; } }
            if (best >= 0) Join(e, best);
        }
        int land = n.Count; const float G = 50; int cx = (int)(World.HalfX * 2 / G), cz = (int)(World.HalfZ * 2 / G); var sea = new int[cx, cz];      // 海面切成格子，航線會繞過陸地
        int Add(Vector2 p) { n.Add(p); road.Add(-1); l.Add(new List<int>()); return n.Count - 1; }
        for (int i = 0; i < cx; i++) for (int j = 0; j < cz; j++) { var p = new Vector2(World.MidX - World.HalfX + (i + .5f) * G, -World.HalfZ + (j + .5f) * G); sea[i, j] = i > 0 && j > 0 && i < cx - 1 && j < cz - 1 && World.Shore(p.x, p.y) < -18 ? Add(p) : -1; }
        for (int i = 0; i < cx; i++) for (int j = 0; j < cz; j++) if (sea[i, j] >= 0) foreach (var (dx, dz) in new[] { (1, 0), (0, 1), (1, 1), (1, -1) })
        {
            int a = i + dx, b = j + dz; if (a >= cx || b < 0 || b >= cz || sea[a, b] < 0) continue; var m = (n[sea[i, j]] + n[sea[a, b]]) / 2; if (World.Shore(m.x, m.y) < -16) Join(sea[i, j], sea[a, b]);
        }
        int seaEnd = n.Count;
        foreach (var s in World.Sites)
        {
            if (!s.dock.HasValue) continue; int quay = Add(s.PierAt(2)), moor = Add(s.PierAt(49)); Join(quay, moor); int best = -1, near = -1; float bd = 1e9f, nd = 1e9f;
            for (int i = 0; i < land; i++) { float q = (n[i] - n[quay]).sqrMagnitude; if (q < bd) { bd = q; best = i; } }
            for (int i = land; i < seaEnd; i++) { float q = (n[i] - n[moor]).sqrMagnitude; if (q < nd) { nd = q; near = i; } }
            Join(quay, best); Join(moor, near);
        }
        node = n.ToArray(); link = l.ToArray(); sail = new bool[node.Length]; for (int i = 0; i < node.Length; i++) sail[i] = World.Shore(node[i].x, node[i].y) < -4;
    }

    /// <summary>兩點之間的直線會不會跨過河。</summary>
    static bool Wet(Vector2 a, Vector2 b)
    {
        float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y); var r = b - a;
        foreach (var l in World.Rivers)
            for (int i = 0; i + 1 < l.Length; i++)
            {
                Vector2 c = l[i], e = l[i + 1]; if (Mathf.Max(c.x, e.x) < x0 || Mathf.Min(c.x, e.x) > x1 || Mathf.Max(c.y, e.y) < y0 || Mathf.Min(c.y, e.y) > y1) continue;
                var s = e - c; float q = r.x * s.y - r.y * s.x; if (Mathf.Abs(q) < 1e-6f) continue; var w = c - a; float t = (w.x * s.y - w.y * s.x) / q, u = (w.x * r.y - w.y * r.x) / q; if (t >= 0 && t <= 1 && u >= 0 && u <= 1) return true;
            }
        return false;
    }
    readonly List<(float d, int i)> heap = new List<(float, int)>();
    void Push(float d, int i) { heap.Add((d, i)); int k = heap.Count - 1; while (k > 0 && heap[(k - 1) / 2].d > heap[k].d) { (heap[k], heap[(k - 1) / 2]) = (heap[(k - 1) / 2], heap[k]); k = (k - 1) / 2; } }
    (float d, int i) Pop()
    {
        var top = heap[0]; heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1); int k = 0;
        while (true) { int c = k * 2 + 1; if (c >= heap.Count) break; if (c + 1 < heap.Count && heap[c + 1].d < heap[c].d) c++; if (heap[k].d <= heap[c].d) break; (heap[k], heap[c]) = (heap[c], heap[k]); k = c; }
        return top;
    }

    public void PlanRoute()
    {
        route.Clear(); var to = RouteTarget; if (!to.HasValue) return;
        if (node == null) BuildRoadGraph();
        const float rough = 1.6f;                                                 // 離開道路的代價
        var s = new Vector2(Player.I.transform.position.x, Player.I.transform.position.z); var t = new Vector2(to.Value.x, to.Value.z);
        bool afloat = World.Shore(s.x, s.y) < 0, toSea = World.Shore(t.x, t.y) < 0;
        bool Apart(Vector2 a, Vector2 b, bool wet) => wet ? (a - b).sqrMagnitude > 120 * 120 : Wet(a, b) || World.OverSea(a, b);
        int n = node.Length; var dist = new float[n]; var from = new int[n]; var done = new bool[n];
        heap.Clear(); for (int i = 0; i < n; i++) { float d = (node[i] - s).magnitude; dist[i] = d < 500 && sail[i] == afloat && !Apart(node[i], s, afloat) ? d * rough : 1e9f; from[i] = -1; if (dist[i] < 1e9f) Push(dist[i], i); }
        float best = afloat != toSea || Apart(s, t, afloat) ? 1e9f : (s - t).magnitude * rough; int last = -1;
        while (heap.Count > 0)
        {
            var (d, u) = Pop(); if (d >= best) break; if (done[u]) continue; done[u] = true;
            float e0 = d + (node[u] - t).magnitude * rough; if (e0 < best && sail[u] == toSea && !Apart(node[u], t, toSea)) { best = e0; last = u; }
            foreach (int v in link[u]) { float e = d + (node[u] - node[v]).magnitude; if (e < dist[v]) { dist[v] = e; from[v] = u; Push(e, v); } }
        }
        if (best > 9e8f) return; route.Add(to.Value);
        for (int k = last; k >= 0; k = from[k]) route.Add(new Vector3(node[k].x, 0, node[k].y));
        route.Add(Player.I.transform.position); route.Reverse();
    }

    public float RouteLength { get { float d = 0; for (int i = 0; i + 1 < route.Count; i++) d += Flat(route[i], route[i + 1]); return d; } }

    void NavTick(float dt)
    {
        var p = Player.I.transform.position;
        if (waypoint.HasValue && Flat(p, waypoint.Value) < 14) { SetWaypoint(null); HUD.Toast("已到達標記地點"); }
        if ((routeT -= dt) <= 0) { routeT = 1.5f; PlanRoute(); }
        var t = RouteTarget;
        if (!beam) { beam = new GameObject("RouteBeam").AddComponent<MeshRenderer>(); beam.gameObject.AddComponent<MeshFilter>(); beam.sharedMaterial = Art.Line; beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; beam.receiveShadows = false; }
        beam.enabled = t.HasValue && Flat(p, t.Value) > (Guiding ? 5 : 10); if (!beam.enabled) return;
        beam.GetComponent<MeshFilter>().sharedMesh = Glow.Shape(RouteColor); float wide = Mathf.Clamp(Flat(p, t.Value) / 40, 1.2f, 6); beam.transform.position = t.Value + Vector3.up * .1f; beam.transform.localScale = new Vector3(wide, 70, wide);
    }

    public Vector3? NearestTavern() => World.Sites.Where(s => s.tavern != null).OrderBy(Travel).Select(s => s.tavern).FirstOrDefault();
    public Vector3 NearestSite(SiteKind k) => World.Sites.Where(s => s.kind == k).OrderBy(Travel).First().Pos;
    public Vector3 NearestPort() { var d = World.Sites.Where(s => s.dock.HasValue).OrderBy(Travel).First().PierAt(8); return new Vector3(d.x, World.PierY, d.y); }
    /// <summary>找最近的地方時，隔著海的排後面。</summary>
    static float Travel(Site s) { var p = Player.I.transform.position; return Flat(s.Pos, p) + (s.isle == World.Isle(p.x, p.z) ? 0 : 3000); }
    /// <summary>雜貨鋪在每座首都的市集。</summary>
    public Vector3 NearestShop() => NearestSite(SiteKind.Town) + new Vector3(22, 0, -21);
}
