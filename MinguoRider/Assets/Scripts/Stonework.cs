using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高畫質城牆：只換外觀，碰撞仍用原本的模型，所以攻城、爬牆、射擊都不變。</summary>
public static class Stonework
{
    static Dictionary<string, Mesh> stone; static readonly Dictionary<string, Mesh> rest = new Dictionary<string, Mesh>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Color32[] Brick = { new Color32(0x7f, 0x7d, 0x78, 0), new Color32(0x95, 0x92, 0x8a, 0), new Color32(0x8a, 0x87, 0x7f, 0) };
    public static int Dressed;

    /// <summary>北方灰磚色、南方黃砂石、日軍據點深灰石。</summary>
    public static Material Mat(bool north, bool jp, float top)
    {
        string k = (jp ? "j" : north ? "n" : "s") + top;
        if (mats.TryGetValue(k, out var m) && m) return m;
        m = new Material(Resources.Load<Shader>("Shaders/Stone")) { enableInstancing = true };
        m.SetTexture("_MainTex", Resources.Load<Texture>("HD/Stone_A")); m.SetTexture("_BumpMap", Resources.Load<Texture>("HD/Stone_N"));
        m.SetColor("_Tint", jp ? new Color(.62f, .68f, .74f) : north ? new Color(.86f, .90f, .94f) : new Color(1.12f, 1.02f, .88f)); m.SetFloat("_Top", top); return mats[k] = m;
    }
    /// <summary>長城用的牆面：東段灰磚，西段夯土。高度存在第二組 UV。</summary>
    public static Material Rampart(bool mud)
    {
        string k = "wall" + mud; if (mats.TryGetValue(k, out var m) && m) return m; m = new Material(Mat(true, false, 6.4f)) { enableInstancing = false }; m.SetFloat("_Rel", 1); m.SetColor("_Tint", mud ? new Color(1.34f, 1.05f, .70f) : new Color(.98f, .96f, .92f)); return mats[k] = m;
    }
    public static void Dress(GameObject go, string model, bool north, bool jp)
    {
        if (model != "Wall" && model != "Tower" && model != "Gate" && model != "GateFort" && model != "Stair") return;
        if (stone == null || stone.Values.Any(q => !q)) stone = Resources.LoadAll<Mesh>("HD/Walls").GroupBy(q => q.name).ToDictionary(g => g.Key, g => g.First());
        var p = go.transform.position; int v = 1 + Mathf.Abs(Mathf.RoundToInt(p.x * 7 + p.z * 13)) % 3; if (!stone.TryGetValue(model == "Wall" ? "Wall" + v : model, out var mesh)) { Debug.LogError("缺少石牆模型 " + model); return; }
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (model == "Gate" || model == "GateFort") { if (!rest.TryGetValue(model, out var keep) || !keep) rest[model] = keep = Strip(mf.sharedMesh); mf.sharedMesh = keep; }      // 城樓、燈籠、門板留著，磚石換掉
            else mf.GetComponent<Renderer>().enabled = false;
        var g2 = new GameObject("Stone"); g2.layer = go.layer; g2.transform.SetParent(go.transform, false); g2.AddComponent<MeshFilter>().sharedMesh = mesh;
        g2.AddComponent<MeshRenderer>().sharedMaterial = Mat(north, jp, model == "Tower" || model == "GateFort" ? 8.2f : model == "Gate" ? 6.9f : 5.2f); Dressed++;
    }
    static Mesh Strip(Mesh m)
    {
        var c = m.colors32; var grey = new HashSet<Color32>(); bool Is(Color32 a) { foreach (var b in Brick) if (Mathf.Abs(a.r - b.r) < 4 && Mathf.Abs(a.g - b.g) < 4 && Mathf.Abs(a.b - b.b) < 4) return true; int hi = Mathf.Max(a.r, Mathf.Max(a.g, a.b)), lo = Mathf.Min(a.r, Mathf.Min(a.g, a.b)); return hi - lo < 14 && lo > 95 && hi < 200; }
        var k = Object.Instantiate(m); k.name = m.name + "_rest"; var t = m.triangles; var o = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (!Is(c[t[i]])) { o.Add(t[i]); o.Add(t[i + 1]); o.Add(t[i + 2]); }
        k.triangles = o.ToArray(); return k;
    }
}