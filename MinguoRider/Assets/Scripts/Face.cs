using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>捏臉：在執行時改頭部網格的形狀與顏色，換髮型、鬍子和身形。</summary>
public static class Face
{
    public static readonly string[] Part = { "性別", "膚色", "髮型", "髮色", "鬍子", "平時戴帽" };
    public static readonly string[][] Choice =
    {
        new[] { "男", "女" }, new[] { "一般", "白皙", "小麥", "黝黑", "紅潤" }, new[] { "光頭", "短髮", "分頭", "長辮", "髮髻", "長髮" },
        new[] { "烏黑", "深棕", "灰白", "銀白", "栗紅" }, new[] { "無", "八字鬍", "山羊鬍", "絡腮鬍" }, new[] { "不戴", "戴" }
    };
    public static readonly string[] Shape = { "臉寬", "下巴", "臉長", "鼻子", "眼睛" };
    static readonly Color[] Skin = { new Color(1, 1, 1), new Color(1.1f, 1.13f, 1.18f), new Color(.86f, .8f, .73f), new Color(.66f, .57f, .5f), new Color(1.06f, .93f, .9f) };
    static readonly Color32[] Hair = { new Color32(29, 24, 21, 0), new Color32(66, 42, 27, 0), new Color32(120, 116, 112, 0), new Color32(206, 203, 196, 0), new Color32(98, 44, 26, 0) };
    public static int[] Plain() => new[] { 0, 0, 1, 0, 0, 1 };

    static float Fade(float from, float to, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, v));
    static float Bell(float d, float s) => Mathf.Exp(-d * d / (s * s));

    /// <summary>模型座標：X 左右、Y 高度、Z 前方。k 依序是臉寬、下巴、臉長、鼻子、眼睛，各在 -1 到 1。</summary>
    static Vector3 Bend(Vector3 p, float[] k)
    {
        float y = p.y;
        p.x *= 1 + .11f * k[0] * Fade(1.765f, 1.70f, y); p.x *= 1 + .22f * k[1] * Fade(1.645f, 1.575f, y);
        if (y < 1.67f && y > 1.5f) p.y = 1.67f + (y - 1.67f) * (1 + .13f * k[2]);
        float nose = p.z > .09f ? Bell(p.x, .017f) * Fade(1.620f, 1.636f, y) * Fade(1.704f, 1.680f, y) : 0; p.z += .013f * k[3] * nose; p.x *= 1 + .4f * k[3] * nose;
        foreach (int s in new[] { -1, 1 })
        {
            float dx = p.x - s * .033f, dy = y - 1.671f, near = p.z > .06f ? Bell(Mathf.Sqrt(dx * dx + dy * dy), .021f) : 0; p.x += dx * .5f * k[4] * near; p.y += dy * .7f * k[4] * near;
        }
        return p;
    }

    public static MeshFilter Source(string model, string bone) => Resources.Load<GameObject>("Models/" + model).GetComponentsInChildren<MeshFilter>().First(m => m.name == bone);

    /// <summary>複製一份網格，換膚色與髮色；shape 不是 null 就一併變形。頂點色的 alpha 記著材質：2 皮膚、12 毛髮。</summary>
    public static Mesh Make(MeshFilter src, int[] f, float[] shape)
    {
        var m = UnityEngine.Object.Instantiate(src.sharedMesh); var c = m.colors32; var skin = Skin[f[1]]; var hair = Hair[f[3]];
        for (int i = 0; i < c.Length; i++)
        {
            int id = Mathf.RoundToInt((255 - c[i].a) / 8f); byte a = c[i].a;
            if (id == 2) { Color q = c[i]; q = new Color(Mathf.Min(1, q.r * skin.r), Mathf.Min(1, q.g * skin.g), Mathf.Min(1, q.b * skin.b)); c[i] = q; c[i].a = a; }
            else if (id == 12) { c[i] = hair; c[i].a = a; }
        }
        m.colors32 = c; if (shape == null) return m;
        var to = src.transform.localToWorldMatrix; var back = to.inverse; var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = back.MultiplyPoint3x4(Bend(to.MultiplyPoint3x4(v[i]), shape));
        m.vertices = v; m.RecalculateBounds(); return m;
    }
}

public partial class Player
{
    public readonly int[] face = Face.Plain(); public readonly float[] shape = new float[5];
    readonly List<Mesh> skinMesh = new List<Mesh>(); readonly List<GameObject> hairParts = new List<GameObject>();

    /// <summary>依目前的選擇重做頭、手、身體與毛髮。</summary>
    public void Reshape()
    {
        foreach (var m in skinMesh) Destroy(m); skinMesh.Clear(); foreach (var g in hairParts) Destroy(g); hairParts.Clear();
        Mesh New(string model, string bone, bool bend) { var m = Face.Make(Face.Source(model, bone), face, bend ? shape : null); skinMesh.Add(m); return m; }
        void Set(int bone, string model) { var t = rig.bone[bone]; t.GetComponent<MeshFilter>().sharedMesh = New(model, t.name, bone == Rig.Head); }
        Set(Rig.Head, "HeadBald"); Set(Rig.Torso, face[0] == 1 ? "TorsoF" : "Hero"); Set(Rig.ForeL, "Hero"); Set(Rig.ForeR, "Hero");
        void Add(string model) { foreach (var g in Attach(model)) { g.GetComponent<MeshFilter>().sharedMesh = New(model, "Head", true); hairParts.Add(g); } }
        if (face[2] > 0) Add("Hair" + face[2]); if (face[4] > 0) Add("Beard" + face[4]); Dress();
    }

    public void SetFace(int[] f, float[] s)
    {
        var d = Face.Plain(); for (int i = 0; i < face.Length; i++) face[i] = f != null && f.Length == face.Length ? Mathf.Clamp(f[i], 0, Face.Choice[i].Length - 1) : d[i];
        for (int i = 0; i < shape.Length; i++) shape[i] = s != null && s.Length == shape.Length ? Mathf.Clamp(s[i], -1, 1) : 0; Reshape();
    }

    public void RandomFace()
    {
        for (int i = 0; i < 5; i++) face[i] = UnityEngine.Random.Range(0, Face.Choice[i].Length); if (face[0] == 1) { face[4] = 0; face[2] = UnityEngine.Random.Range(1, 6); }
        for (int i = 0; i < shape.Length; i++) shape[i] = UnityEngine.Random.Range(-.8f, .8f); Reshape();
    }

    /// <summary>捏臉時鏡頭正對著臉。</summary>
    bool FaceCam()
    {
        if (!HUD.FaceOpen) return false; var head = rig.bone[Rig.Head].position + Vector3.up * .1f; var fwd = body.forward; fwd.y = 0; var dir = Quaternion.Euler(0, HUD.faceYaw, 0) * fwd.normalized;
        var pos = head + dir * 1.25f + Vector3.up * .04f; var rot = Quaternion.LookRotation(head - pos); cam.fieldOfView = 34; cam.transform.SetPositionAndRotation(pos + rot * Vector3.right * .2f, rot); camPos = transform.position + Vector3.up * 1.6f; return true;
    }
}

public partial class Game
{
    public void EditFace(Action then = null) { if (Player.I.Driving) { HUD.Toast("先下車再整理儀容"); return; } HUD.OpenFace(then); }
}

public partial class HUD
{
    bool faceOn; Action faceThen; float turnAt = -1; public static float faceYaw; public static bool FaceOpen => I && I.faceOn;
    public static void OpenFace(Action then) { Shut(); I.faceOn = true; I.faceThen = then; faceYaw = 20; Player.I.RecalcGear(); }
    public static void FaceDone() { var then = I.faceThen; Close(); then?.Invoke(); }

    void FacePanel(Player p)
    {
        float w = 620, x = W - w - 50, y = 80, h = 920; var ev = Event.current; Box(x, y, w, h, new Color(Ink.r, Ink.g, Ink.b, .94f)); Box(x, y, 6, h, Red); Label(x + 36, y + 18, 400, 60, "容貌", big, Gold); float ly = y + 96;
        for (int i = 0; i < Face.Part.Length; i++)
        {
            int k = i, n = Face.Choice[i].Length; Label(x + 36, ly + 8, 150, 34, Face.Part[i], txt, Paper);
            void Step(int d) { p.face[k] = (p.face[k] + d + n) % n; if (k != 5) p.Reshape(); }
            if (GUI.Button(new Rect(x + 190, ly, 60, 46), "◀", btn)) Step(-1); Label(x + 256, ly + 1, 244, 44, Face.Choice[i][p.face[i]], center, Gold); if (GUI.Button(new Rect(x + 506, ly, 60, 46), "▶", btn)) Step(1); ly += 54;
        }
        ly += 12;
        for (int i = 0; i < Face.Shape.Length; i++)
        {
            Label(x + 36, ly + 2, 150, 34, Face.Shape[i], txt, Paper); Box(x + 190, ly + 16, 376, 6, new Color(.35f, .29f, .22f)); float v = GUI.HorizontalSlider(new Rect(x + 190, ly + 9, 376, 22), p.shape[i], -1, 1); Box(x + 190 + (v + 1) / 2 * 362, ly + 6, 14, 26, Gold);
            if (Mathf.Abs(v - p.shape[i]) > .001f) { p.shape[i] = Mathf.Abs(v) < .05f ? 0 : v; p.Reshape(); } ly += 44;
        }
        ly += 16; if (GUI.Button(new Rect(x + 36, ly, 170, 48), "隨機", btn)) p.RandomFace(); if (GUI.Button(new Rect(x + 216, ly, 170, 48), "還原", btn)) p.SetFace(null, null); if (GUI.Button(new Rect(x + 396, ly, 170, 48), "完成", btn)) { FaceDone(); return; }
        Label(x + 36, ly + 60, 540, 34, "在左邊按住滑鼠拖曳可以轉頭看　[Esc] 完成", small, new Color(1, 1, 1, .6f));
        if (ev.type == EventType.MouseDown && ev.mousePosition.x < x) turnAt = ev.mousePosition.x; if (ev.rawType == EventType.MouseUp) turnAt = -1;
        if (ev.type == EventType.MouseDrag && turnAt >= 0) { faceYaw += (ev.mousePosition.x - turnAt) * .4f; turnAt = ev.mousePosition.x; }
    }
}
