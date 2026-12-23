using UnityEngine;

/// <summary>插在戰場上的木旗：派隊伍去哪裡，那裡就立一支，旗上寫著隊名。</summary>
public class SquadFlag : MonoBehaviour
{
    const int Seg = 12; const float Len = 1.7f, Tall = 1.06f, High = 3.9f; Mesh cloth; readonly Vector3[] v = new Vector3[(Seg + 1) * 4];
    static Material wood; static readonly Material[] face = new Material[3]; Vector3 at; float rise;

    static Material Wood()
    {
        if (wood) return wood; var t = new Texture2D(64, 256, TextureFormat.RGBA32, true); var c = new Color[64 * 256];
        for (int y = 0; y < 256; y++) for (int x = 0; x < 64; x++) { float g = Mathf.PerlinNoise(x * .32f, y * .018f) * .6f + Mathf.PerlinNoise(x * .9f + 7, y * .05f) * .4f, k = Mathf.PerlinNoise(x * .1f + 30, y * .045f); c[y * 64 + x] = Color.Lerp(new Color(.24f, .14f, .07f), new Color(.56f, .37f, .20f), g) * (k > .74f ? .55f : 1); }      // 木紋和木節
        t.SetPixels(c); t.Apply(); return wood = new Material(Resources.Load<Shader>("Shaders/Flag")) { mainTexture = t };
    }

    public static SquadFlag Make(int squad)
    {
        var g = new GameObject("SquadFlag" + squad); var f = g.AddComponent<SquadFlag>();
        void Stick(Vector3 p, Vector3 size, Vector3 turn, PrimitiveType kind) { var q = GameObject.CreatePrimitive(kind); DestroyImmediate(q.GetComponent<Collider>()); q.transform.SetParent(g.transform, false); q.transform.localPosition = p; q.transform.localScale = size; q.transform.localEulerAngles = turn; q.GetComponent<Renderer>().sharedMaterial = Wood(); }
        Stick(new Vector3(0, High / 2 - .3f, 0), new Vector3(.1f, High / 2 + .3f, .1f), Vector3.zero, PrimitiveType.Cylinder); Stick(new Vector3(0, High + .04f, 0), new Vector3(.17f, .2f, .17f), Vector3.zero, PrimitiveType.Sphere);
        for (int i = 0; i < 3; i++) { float a = i * 120 * Mathf.Deg2Rad; Stick(new Vector3(Mathf.Sin(a) * .2f, .22f, Mathf.Cos(a) * .2f), new Vector3(.07f, .36f, .07f), Quaternion.FromToRotation(Vector3.up, new Vector3(-Mathf.Sin(a) * .55f, 1, -Mathf.Cos(a) * .55f)).eulerAngles, PrimitiveType.Cylinder); }      // 三根撐木
        var o = new GameObject("Cloth"); o.transform.SetParent(g.transform, false); o.transform.localPosition = new Vector3(.05f, High - .1f, 0); f.cloth = new Mesh(); o.AddComponent<MeshFilter>().sharedMesh = f.cloth;
        if (!face[squad]) face[squad] = new Material(Resources.Load<Shader>("Shaders/Flag")) { mainTexture = Banner.SquadTex(HUD.SquadC[squad], HUD.SquadChar[squad]) }; o.AddComponent<MeshRenderer>().sharedMaterial = face[squad];
        var uv = new Vector2[f.v.Length]; var tri = new int[Seg * 12]; int n = Seg + 1;
        for (int i = 0; i <= Seg; i++) { float u = i / (float)Seg; uv[i] = new Vector2(u, 1); uv[n + i] = new Vector2(u, 0); uv[2 * n + i] = new Vector2(1 - u, 1); uv[3 * n + i] = new Vector2(1 - u, 0); }
        for (int i = 0; i < Seg; i++) { int k = i * 12, a = i, b = n + i, c = 2 * n + i, d = 3 * n + i; foreach (int q in new[] { a, a + 1, b, a + 1, b + 1, b, c, d, c + 1, c + 1, d, d + 1 }) tri[k++] = q; }
        f.Wave(); f.cloth.uv = uv; f.cloth.triangles = tri; f.Wave(); return f;
    }

    void Wave()
    {
        int n = Seg + 1; for (int i = 0; i <= Seg; i++) { float u = i / (float)Seg, z = Mathf.Sin(u * 7 - Time.time * 5) * .16f * u, y = -u * u * .14f; v[i] = v[2 * n + i] = new Vector3(u * Len, y, z); v[n + i] = v[3 * n + i] = new Vector3(u * Len, y - Tall, z * 1.15f); }
        cloth.vertices = v; if (cloth.triangles.Length > 0) cloth.RecalculateNormals(); cloth.RecalculateBounds();
    }

    /// <summary>插到新的位置：從土裡升起來。</summary>
    public void Plant(Vector3 p) { p.y = World.Ground(p + Vector3.up * 2); if ((p - at).sqrMagnitude > .3f || !gameObject.activeSelf) { rise = 0; Art.Puff(p + Vector3.up * .2f, new Color(.45f, .36f, .24f, .7f), 8, .5f, 1.5f, .6f); } at = p; gameObject.SetActive(true); }
    void OnDestroy() { if (cloth) Destroy(cloth); }
    void Update() { rise = Mathf.MoveTowards(rise, 1, Time.unscaledDeltaTime * 4); transform.position = at + Vector3.down * (1 - rise) * 2.5f; transform.rotation = Quaternion.Euler(0, 25 + Mathf.Sin(Time.time * .4f) * 14, 0); if ((Camera.main.transform.position - at).sqrMagnitude < 150 * 150) Wave(); }
}

public partial class Game
{
    public readonly SquadFlag[] flags = new SquadFlag[3];
    /// <summary>哪一隊有指定位置，就在那裡立旗；改了命令就收起來。</summary>
    void FlagTick() { for (int i = 0; i < 3; i++) { bool on = mode[i] == GoTo && squadN[i] > 0 && party.Count > 0; if (on) { if (!flags[i]) { flags[i] = SquadFlag.Make(i); flags[i].gameObject.SetActive(false); } if (!flags[i].gameObject.activeSelf || planted[i] != spot[i]) { planted[i] = spot[i]; flags[i].Plant(spot[i]); } } else if (flags[i] && flags[i].gameObject.activeSelf) flags[i].gameObject.SetActive(false); } }
    readonly Vector3[] planted = new Vector3[3];

    /// <summary>按 B：把旗插在你正看著的地方，部下就過去那裡。</summary>
    public void PlantFlag()
    {
        if (!party.Exists(n => n && !n.dead)) { HUD.Toast("你還沒有部下可以指揮"); return; } var c = Camera.main.transform; Vector3 p;
        if (Physics.Raycast(c.position, c.forward, out var h, 220, Art.StaticMask)) p = h.point; else { var f = c.forward; f.y = 0; p = Player.I.transform.position + f.normalized * 60; }
        if (World.OnNav(World.At(p.x, p.z), 12, out var q)) Command(HUD.Picked, GoTo, q); else HUD.Toast("那裡走不過去");
    }
}

public partial class HUD
{
    public const string SquadChar = "步槍騎"; public static int Picked => I.cmdPick; int dragSq = -1; Vector2 flagFrom;
    /// <summary>旗子上方標出隊名和還有多遠，隔著人群也找得到。</summary>
    void FlagMarks(Game g, Player p)
    {
        var cam = Camera.main; float k = Screen.height / 1080f; for (int i = 0; i < 3; i++) { if (g.mode[i] != Game.GoTo || g.squadN[i] == 0) continue; var v = cam.WorldToScreenPoint(g.spot[i] + Vector3.up * 4.7f); if (v.z < 1) continue; float x = v.x / k, y = H - v.y / k; Label(x - 90, y - 30, 180, 30, $"{Game.SquadName[i]}　{Vector3.Distance(g.spot[i], p.transform.position):0} 公尺", center, Color.Lerp(SquadC[i], Color.white, .55f)); }
    }
}