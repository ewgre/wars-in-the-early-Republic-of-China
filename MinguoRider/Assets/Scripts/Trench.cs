using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>壕溝戰場：地形真的往下挖，兩條折線壕溝相對，中間是彈坑和鐵絲網。士兵站在射擊台上開槍，哨音一響就一批批衝過去。</summary>
public partial class World
{
    /// <summary>一個壕溝戰場。ax 指向 0 號壕溝那一邊，al 是壕溝走的方向；k 是每一站挖多深（0 到 1）。</summary>
    public class Dig { public int field; public Vector2 c, ax, al; public readonly float[][] k = { new float[Stations], new float[Stations] }; public readonly List<Vector3>[] slots = { new List<Vector3>(), new List<Vector3>() }; public Vector4[] holes = { }; public Vector3 Axis => new Vector3(ax.x, 0, ax.y); }
    public static readonly List<Dig> Digs = new List<Dig>(); const int Stations = 87; const float DigStep = .8f, DigHalf = 34.4f, DigAway = 20, StepY = -.7f, FloorY = -1.2f;
    public static Dig DigAt(Vector3 p, float r = 12) { int i = FieldAt(p, r); return i < 0 ? null : Digs.FirstOrDefault(d => d.field == i); }
    /// <summary>壕溝的中線：每隔一段折一下，砲彈的破片才不會掃過整條壕溝。</summary>
    static float DigMid(int line, float u) => (line == 0 ? DigAway : -DigAway) + 2.2f * Mathf.Clamp(Mathf.Sin(u * 6.2832f / 26 + line * 1.3f) * 2.2f, -1, 1);
    static float DigK(Dig d, int line, float u) { float f = (u + DigHalf) / DigStep; int i = Mathf.FloorToInt(f); return i < 0 || i >= Stations - 1 ? 0 : Mathf.Lerp(d.k[line][i], d.k[line][i + 1], f - i); }
    static Vector2 DigPos(Dig d, float u, float v) => d.c + d.al * u + d.ax * v;

    /// <summary>選一個最不會碰到路和河的方向；碰到的地方就不挖。</summary>
    static void PlanDigs()
    {
        Digs.Clear(); for (int i = 0; i < Fields.Length; i++)
        {
            if (Kinds[i] != FieldKind.Trench) continue; Dig best = null; int least = 9999;
            for (int a = 0; a < 12; a++)
            {
                float r = a * Mathf.PI / 12; var d = new Dig { field = i, c = Fields[i], ax = V(Mathf.Sin(r), Mathf.Cos(r)), al = V(Mathf.Cos(r), -Mathf.Sin(r)) }; int bad = 0;
                for (int l = 0; l < 2; l++)
                {
                    var far = new float[Stations]; for (int j = 0; j < Stations; j++) { float u = j * DigStep - DigHalf; var p = DigPos(d, u, DigMid(l, u)); bool cut = j == 0 || j == Stations - 1 || RoadDist(p.x, p.y) < 10 || RiverDist(p.x, p.y) < 24; far[j] = cut ? 0 : 999; if (cut) bad++; }
                    for (int j = 1; j < Stations; j++) far[j] = Mathf.Min(far[j], far[j - 1] + DigStep); for (int j = Stations - 2; j >= 0; j--) far[j] = Mathf.Min(far[j], far[j + 1] + DigStep); for (int j = 0; j < Stations; j++) d.k[l][j] = Mathf.Clamp01(far[j] / 5.6f);
                }
                if (bad < least) { least = bad; best = d; }
            }
            var q = new System.Random(77 + i); float F(float a, float b) => a + (float)q.NextDouble() * (b - a); best.holes = Enumerable.Range(0, 11).Select(_ => { var p = DigPos(best, F(-32, 32), F(-7, 7)); return new Vector4(p.x, p.y, F(2.6f, 4.4f), RoadDist(p.x, p.y) < 9 ? 0 : F(.5f, 1.1f)); }).ToArray(); Digs.Add(best);
        }
    }

    /// <summary>地面要往下挖多少；壕溝的牆和邊坡是另外做的模型，會蓋住這個坑。</summary>
    static float DigDown(float x, float z)
    {
        float down = 0; for (int i = 0; i < Digs.Count; i++)
        {
            var d = Digs[i]; float dx = x - d.c.x, dz = z - d.c.y; if (dx * dx + dz * dz > 50 * 50) continue; float u = dx * d.al.x + dz * d.al.y, v = dx * d.ax.x + dz * d.ax.y;
            for (int l = 0; l < 2; l++) { float e = Mathf.Abs(v - DigMid(l, u)); if (e < 8) down = Mathf.Max(down, 1.8f * DigK(d, l, u) * (1 - SS(4.6f, 8, e))); }
            foreach (var h in d.holes) { float e = (x - h.x) * (x - h.x) + (z - h.y) * (z - h.y); if (e < h.z * h.z) down = Mathf.Max(down, h.w * (1 - SS(.15f, 1, Mathf.Sqrt(e) / h.z))); }
        }
        return down;
    }

    // 剖面：離中線多遠、比原本的地面高多少。第一組是有射擊台的牆，第二組是可以衝出去的斜坡
    static readonly Vector2[] Side0 = { V(.66f, FloorY), V(.72f, StepY), V(1.5f, StepY), V(1.54f, .1f), V(2, .16f), V(2.9f, .13f), V(5, .02f), V(8.2f, -.3f) }, Slope0 = { V(.66f, FloorY), V(.95f, FloorY + .14f), V(1.6f, -.78f), V(2.2f, -.5f), V(2.8f, -.22f), V(3.4f, .03f), V(5, .02f), V(8.2f, -.3f) };
    /// <summary>這一站這一側是不是斜坡：朝敵人那側密一點，後側少一點。</summary>
    static bool Out(int j, bool front) => front ? j % 12 >= 5 && j % 12 <= 8 : j % 24 >= 11 && j % 24 <= 13;

    void MakeDig(Dig d, List<Cover> cover)
    {
        var mat = Style.Ground;
        for (int l = 0; l < 2; l++)
        {
            int front = l == 0 ? -1 : 1; var v = new List<Vector3>(); var nn = new List<Vector3>(); var col = new List<Color>(); var mix = new List<Vector4>(); var bio = new List<Vector4>(); var tri = new List<int>();
            Vector3 P(int j, int s, int i) { float u = j * DigStep - DigHalf, k = d.k[l][j]; var q = (Out(j, s == front) ? Slope0 : Side0)[i]; float mid = DigMid(l, u); var m = DigPos(d, u, mid); float y0 = H(m.x, m.y) + DigDown(m.x, m.y); var p = DigPos(d, u, mid + s * q.x); if (i >= 6) y0 = Mathf.Lerp(y0, H(p.x, p.y) + DigDown(p.x, p.y), i == 6 ? .5f : 1); return new Vector3(p.x, y0 + q.y * (i >= 6 ? 1 : k) - .06f * (1 - k), p.y); }
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float own) { var w = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, e - a); w.Normalize(); bool flip = w.y < -.02f; int o = v.Count; foreach (var q in new[] { a, b, c, e }) { v.Add(q); nn.Add(flip ? -w : w); var g = Col(q.x, q.z, q.y, 0, out var mx, out var bi); float o1 = own * (.8f + .2f * Mathf.PerlinNoise(q.x * .7f, q.z * .7f)); col.Add(Color.Lerp(g, Color.Lerp(dirt, mud, .55f), o1)); mix.Add(Vector4.Lerp(mx, new Vector4(1, 0, 0, 0), o1)); bio.Add(Web.On ? new Vector4(0, 0, -1, 0) : Vector4.Lerp(bi, Vector4.zero, o1)); } if (flip) tri.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 }); else tri.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
            void Flush()
            {
                if (v.Count == 0) return; var m = new Mesh { name = "Trench" }; m.SetVertices(v); m.SetNormals(nn); m.SetColors(col); m.SetUVs(0, mix); m.SetUVs(1, bio); m.SetTriangles(tri, 0); m.RecalculateBounds();
                var go = new GameObject("Ground"); go.transform.SetParent(root); go.layer = Art.StaticLayer; go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = mat; go.AddComponent<MeshCollider>().sharedMesh = m; v.Clear(); nn.Clear(); col.Clear(); mix.Clear(); bio.Clear(); tri.Clear();      // 名字要叫 Ground，導航才會把它當成能走的地面
            }
            for (int j = 0; j + 1 < Stations; j++)
            {
                if (d.k[l][j] + d.k[l][j + 1] <= 0) { Flush(); continue; }
                Quad(P(j, -1, 0), P(j + 1, -1, 0), P(j + 1, 1, 0), P(j, 1, 0), 1); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 7; i++) Quad(P(j, s, i), P(j + 1, s, i), P(j + 1, s, i + 1), P(j, s, i + 1), i < 5 ? 1 : i == 5 ? .7f : .15f);
            }
            Flush();
            for (int j = 2; j + 2 < Stations; j++)
            {
                float u = j * DigStep - DigHalf, mid = DigMid(l, u), slope = (DigMid(l, u + 1.2f) - DigMid(l, u - 1.2f)) / 2.4f; if (d.k[l][j] < .97f) continue; var m = DigPos(d, u, mid); float y0 = H(m.x, m.y) + DigDown(m.x, m.y); var t = d.al + d.ax * slope; var along = new Vector3(t.x, 0, t.y).normalized; float yaw = Quaternion.LookRotation(new Vector3(d.ax.x, 0, d.ax.y) - along * Vector3.Dot(along, new Vector3(d.ax.x, 0, d.ax.y))).eulerAngles.y;
                foreach (int s in new[] { -1, 1 })
                {
                    bool f = s == front; if (Out(j, f)) continue; var st = DigPos(d, u, mid + s * 1.1f); if (f && j % 2 == 0) d.slots[l].Add(new Vector3(st.x, y0 + StepY, st.y));
                    if (j % 4 != 0 || Out(j - 2, f) || Out(j + 2, f) || Out(j - 1, f) || Out(j + 1, f)) continue; var w = DigPos(d, u, mid + s * 1.5f); Put("TrenchWall", w.x, w.y, yaw + (s > 0 ? 180 : 0), 0, false, y0 + StepY); var cp = DigPos(d, u, mid + s * 2.1f); cover.Add(new Cover { p = new Vector3(cp.x, y0 + StepY, cp.y), along = along, half = 1.5f });
                }
                if (j % 4 == 0) Put("TrenchFloor", m.x, m.y, yaw, 0, false, y0 + FloorY);
            }
        }
        // 中間地帶：鐵絲網留出通道，枯樹；壕溝後面放物資
        var r = new System.Random(500 + d.field); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); float face = Quaternion.LookRotation(d.Axis).eulerAngles.y; bool Free(Vector2 p) => RoadDist(p.x, p.y) > 7 && RiverDist(p.x, p.y) > 18;
        foreach (int s in new[] { -1, 1 }) for (int k = -4; k <= 4; k++) { var p = DigPos(d, k * 7.6f + s * 1.6f, s * F(7.4f, 8.6f)); if (!Free(p)) continue; var g = Put("Wire", p.x, p.y, face + F(-9, 9), 0, false); var b = g.AddComponent<BoxCollider>(); b.center = Vector3.up * .5f; b.size = new Vector3(3.4f, 1, .9f); }
        for (int k = 0; k < 7; k++) { var p = DigPos(d, F(-33, 33), F(-5.5f, 5.5f)); if (Free(p)) Put("DeadTree", p.x, p.y, F(0, 360), .2f); }
        foreach (int s in new[] { -1, 1 }) for (int k = -2; k <= 2; k++) { var p = DigPos(d, k * 13 + F(-2, 2), s * F(32, 36)); if (Free(p)) Put(k % 2 == 0 ? "Tent" : "Crate", p.x, p.y, face + (s > 0 ? 180 : 0) + F(-15, 15)); }
    }
}

public partial class Npc
{
    /// <summary>分到的射擊位置；over 是已經跳出壕溝衝鋒了。</summary>
    [System.NonSerialized] public Vector3? dug; [System.NonSerialized] public bool over;
    /// <summary>先跑進壕溝再打；九公尺內有敵人才停下來拚。</summary>
    bool DugThink() { if (!dug.HasValue || Gap(dug.Value) < 1.1f || Search(9) || !World.OnNav(dug.Value, 1.6f, out var p)) return false; target = null; Go(p, 5.8f); return true; }
}

public partial class Game
{
    /// <summary>壕溝戰的指揮：先占射擊位，再輪流吹哨衝鋒，最後拖太久就全線衝鋒。</summary>
    bool TrenchOrders(Battle g, bool fight)
    {
        var d = g.site == null ? World.DigAt(g.pos) : null; if (d == null) return false; bool aIs0 = Vector3.Dot(g.dir, d.Axis) > 0;
        for (int s = 0; s < 2; s++)
        {
            var l = s == 0 ? g.ua : g.ub; var slots = d.slots[(s == 0) == aIs0 ? 0 : 1]; var used = new HashSet<Vector3>(); foreach (var n in l) if (n && !n.dead && n.dug.HasValue) used.Add(n.dug.Value);
            foreach (var n in l) { if (!n || n.dead || n.over || n.dug.HasValue) continue; n.march = null; if (n.Mounted || n.gun) continue; float bd = 1e9f; Vector3? pick = null; foreach (var q in slots) { if (used.Contains(q)) continue; float e = Flat(q, n.transform.position); if (e < bd) { bd = e; pick = q; } } if (!pick.HasValue) break; n.dug = pick; used.Add(pick.Value); }
        }
        if (!fight) return true; g.fought += 3; if ((g.whistle -= 3) <= 0)
        {
            g.whistle = Random.Range(13f, 21f); bool all = g.fought > 90 || Mathf.Min(g.Na, g.Nb) < 9; int s = g.Na > g.Nb * 1.5f ? 0 : g.Nb > g.Na * 1.5f ? 1 : Random.value < .6f ? 0 : 1; for (int k = 0; k < 2; k++) if (all || k == s) Over(g, k, all);
        }
        for (int s = 0; s < 2; s++) { var go = (s == 0 ? g.ua : g.ub).Where(n => n && !n.dead && n.over).ToList(); Orders(go, s == 0 ? g.ub : g.ua, Base(g, s == 1), 999); }
        return true;
    }
    /// <summary>一聲哨音，這一邊大約一半的人跳出壕溝；沒分到位置的後備和騎兵先上。</summary>
    void Over(Battle g, int s, bool all)
    {
        var l = (s == 0 ? g.ua : g.ub).Where(n => n && !n.dead && !n.over).ToList(); if (l.Count == 0) return; var p = l[0].transform.position; int want = all ? l.Count : Mathf.Max(6, l.Count / 2); foreach (var n in l.OrderBy(n => n.dug.HasValue ? 1 + Random.value : Random.value).Take(want)) { n.over = true; n.dug = null; n.speedMul *= 1.2f; }
        Sfx.Play("whistle", p); Sfx.Play("shout", p, .8f); Charges++; if (Flat(p, Player.I.transform.position) < 110) HUD.Toast(g.side == s ? "哨音響了，弟兄們衝出壕溝！" : g.side >= 0 ? "敵人衝出壕溝了，守住！" : "哨音響了，一隊人衝出壕溝");
    }
    public static int Charges; public void Whistle(int side) => Over(battle, side, true);
}