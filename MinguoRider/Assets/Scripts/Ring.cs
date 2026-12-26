using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>比武場：接下比武就進到獨立的校場，只有你和對手兩個人；分出勝負後回到原來的地方。校場搭在城鎮上空，看不到也碰不到外面。</summary>
public partial class Game
{
    GameObject ring; NavMeshDataInstance ringNav; Npc ringMan; Vector3 ringMid, ringBack; float ringGo, ringEnd; int ringCount;
    public bool InRing => ring; public Npc RingMan => ring ? ringMan : null; public Vector3 RingMid => ringMid;
    const float RingUp = 320, RingHalf = 15.5f, RingRoom = 13.2f;
    static readonly Weapon[] RingArms = { Weapon.All[0], Weapon.All[1], Weapon.All[23], Weapon.All[20] };

    void EnterRing(Site s)
    {
        CloseRing(false); var p = Player.I; ringBack = p.transform.position; ringMid = new Vector3(s.c.x, World.H(s.c.x, s.c.y) + RingUp, s.c.y); BuildRing(s.c.y > 0); questPos = ringMid;
        p.Teleport(ringMid + new Vector3(0, 0, -5)); p.LookTo(0); HUD.Curtain();
        var f = Factions.Military(s.owner) ? s.owner : Fac.Zhi; rival = ringMan = Cast(Npc.Make(Factions.Model[(int)f], f, ringMid + new Vector3(0, 0, 5), RingArms[Random.Range(0, RingArms.Length)]), false);
        rival.transform.rotation = Quaternion.Euler(0, 180, 0); rival.title = "練家子"; rival.maxHp = rival.hp = 260; rival.dmgMul = .8f; rival.duel = rival.spared = true; rival.wander = 0; ringGo = Time.time + 3; ringEnd = 0; ringCount = 4;
        questText = "和練家子單挑，只能用刀槍棍棒";
    }

    void BuildRing(bool north)
    {
        ring = new GameObject("Ring"); ring.transform.position = ringMid; var t = ring.transform;
        GameObject Set(string m, float x, float z, float yaw, float y = 0, float size = 1) { var g = Art.Spawn(m, ringMid + new Vector3(x, y, z), yaw, t, true); g.transform.localScale = Vector3.one * size; Art.SetLayer(g, Art.StaticLayer); if (!Web.On) { Stonework.Dress(g, m, north, false); if (size == 1 || Arch.Flora(m)) Arch.Dress(g, m); } return g; }
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = -1; i <= 1; i++) { if (i != 0 || s > 0) Set("Wall", i * 10, s * RingHalf, s > 0 ? 0 : 180); Set("Wall", s * RingHalf, i * 10, s > 0 ? 90 : -90); }
            foreach (int q in new[] { -1, 1 }) Set("Tower", s * RingHalf, q * RingHalf, 0);
            var flag = Set("Flag", s * 11.6f, 11.6f, 180); var cloth = Art.Find(flag.transform, "Cloth"); if (cloth) Art.Tint(cloth.gameObject, new Color(.62f, .08f, .06f)); Set("Lamp", s * 11.8f, -11.8f, 0); Set("Jar", s * 12.2f, 9.6f, 0); Set("Jar", s * 12.4f, 8.6f, 40);
            Set(north ? "Pine" : "Banyan", s * 23, 24, s * 50); Set(north ? "Poplar" : "Bamboo", s * 25, -8, 0);
            for (int k = 0; k < 4; k++) { var g = Art.Spawn(k % 2 == 0 ? "Spear" : "Guandao", ringMid + new Vector3(s * 12.9f, 1.1f, -3 + k * .7f), 0, t, true); g.transform.rotation = Quaternion.Euler(-80, s * 90, 0); }
        }
        Set(north ? "Gate" : "GateFort", 0, -RingHalf, 180); Set("Temple", 0, 27, 180);
        Floor(north); void Block(Vector3 at, Vector3 size) { var b = ring.AddComponent<BoxCollider>(); b.center = at; b.size = size; }
        ring.layer = Art.StaticLayer; Block(new Vector3(0, -1, 0), new Vector3(60, 2, 60)); foreach (int s in new[] { -1, 1 }) { Block(new Vector3(s * (RingRoom + 2), 8, 0), new Vector3(4, 20, 40)); Block(new Vector3(0, 8, s * (RingRoom + 2)), new Vector3(40, 20, 4)); }
        if (World.Hour < 6.5f || World.Hour > 17.5f) foreach (int s in new[] { -1, 1 }) { var l = new GameObject("RingLight").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(s * 8, 5, -4); l.type = LightType.Point; l.range = 24; l.color = new Color(1, .78f, .48f); l.intensity = 2; if (Web.On) l.renderMode = LightRenderMode.ForceVertex; }
        Physics.SyncTransforms();
        var src = new List<NavMeshBuildSource> { new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(24, 2, 24), transform = Matrix4x4.Translate(ringMid + Vector3.down), area = 0 } };
        ringNav = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), src, new Bounds(ringMid, new Vector3(40, 12, 40)), Vector3.zero, Quaternion.identity));
    }

    /// <summary>青石板地面：一塊一塊鋪，顏色略有深淺；中間是夯土的比武圈。</summary>
    void Floor(bool north)
    {
        const float step = 1.25f; const int n = 26; var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var up = new List<Vector2>(); var tri = new List<int>(); var tan = new List<Vector4>();
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            float x = (i - n / 2f) * step, z = (j - n / 2f + (i % 2) * .5f) * step, g = .012f; float k = Random.Range(.86f, 1.06f), mid = new Vector2(x + step / 2, z + step / 2).magnitude; var col = mid < 7.6f ? new Color(.60f, .50f, .36f) * k : (north ? new Color(.50f, .50f, .48f) : new Color(.58f, .53f, .44f)) * k; col.a = 1;
            int b = v.Count; foreach (var q in new[] { new Vector2(g, g), new Vector2(g, step - g), new Vector2(step - g, step - g), new Vector2(step - g, g) }) { v.Add(new Vector3(x + q.x, .02f, z + q.y)); c.Add(col); uv.Add(new Vector2(x + q.x, z + q.y) * .32f); up.Add(new Vector2(0, 4)); tan.Add(new Vector4(1, 0, 0, 1)); }
            tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        int e = v.Count; foreach (var q in new[] { new Vector2(-30, -30), new Vector2(-30, 30), new Vector2(30, 30), new Vector2(30, -30) }) { v.Add(new Vector3(q.x, 0, q.y)); c.Add(new Color(.2f, .18f, .15f, 1)); uv.Add(q * .32f); up.Add(new Vector2(0, 4)); tan.Add(new Vector4(1, 0, 0, 1)); } tri.AddRange(new[] { e, e + 1, e + 2, e, e + 2, e + 3 });
        var m = new Mesh { name = "RingFloor" }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetUVs(1, up); m.SetTangents(tan); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        var go = new GameObject("RingFloor"); go.layer = Art.StaticLayer; go.transform.SetParent(ring.transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = Art.Static;
    }

    void RingTick()
    {
        if (!ring) return; var p = Player.I;
        if ((p.transform.position - ringMid).magnitude > 60) { CloseRing(false); if (quest == Quest.Duel) Fail("你離開了擂台"); return; }      // 讀檔或被送到別處
        if (quest == Quest.Duel)
        {
            if (HUD.Modal) return;
            if (!ringMan || ringMan.dead) { QuestDone(); return; } float left = ringGo - Time.time; int c = Mathf.CeilToInt(left);
            if (ringMan.spared && ringMan.duel) { if (c < ringCount && c > 0) { ringCount = c; Sfx.Play("coin", p.transform.position, .35f); } if (left <= 0) { ringMan.spared = false; ringMan.target = p; ringCount = 0; Sfx.Play("gong", p.transform.position, .8f); } }
            return;
        }
        if (ringEnd <= 0) ringEnd = Time.unscaledTime + 2.6f; else if (Time.unscaledTime >= ringEnd) CloseRing(true);
    }
    /// <summary>開打前的倒數，0 是已經開打。</summary>
    public int RingCount => ring && quest == Quest.Duel && ringMan && ringMan.spared ? Mathf.Clamp(Mathf.CeilToInt(ringGo - Time.time), 1, 3) : 0;

    void CloseRing(bool back)
    {
        if (!ring) return; var p = Player.I; if (ringMan) Destroy(ringMan.gameObject); ringMan = null; ringNav.Remove(); foreach (var f in ring.GetComponentsInChildren<MeshFilter>()) if (f.name == "RingFloor") Destroy(f.sharedMesh); foreach (var b in ring.GetComponents<BoxCollider>()) b.enabled = false; Destroy(ring); ring = null; ringEnd = 0;
        if (back) { p.Teleport(ringBack); HUD.Curtain(); }
    }
}
