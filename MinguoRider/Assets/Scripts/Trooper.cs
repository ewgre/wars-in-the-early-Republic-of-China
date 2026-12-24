using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高畫質士兵：真人比例、蒙皮、布料皺褶貼圖、三級精細度。動作片段在 Blender 就做好（blender/hd）。</summary>
public class Trooper : MonoBehaviour
{
    static GameObject prefab; static Material brow; static Mesh[] hats, far, badges; static readonly Dictionary<Mesh, Mesh> noGun = new Dictionary<Mesh, Mesh>();
    static Vector3 HeadUpPos;      // 鋼盔往上抬一點，才不會蓋住眼睛
    static Quaternion longRot, shortRot; static Vector3 shortPos;
    int face; Animation anim; string now, up; readonly Dictionary<string, AnimationState> st = new Dictionary<string, AnimationState>(); SkinnedMeshRenderer[] skin; Mesh[] full; Transform head, spine; Renderer hatR, farR, badgeR; float pitch, shotT = -9;
    public Transform LongGrip, ShortGrip, Back; public int Kind { get; private set; }

    public static Trooper Spawn(Vector3 pos, float yaw, int uniform = 1, Fac? side = null, Transform parent = null)
    {
        if (!prefab) Prepare();
        var g = Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0), parent); g.name = "Trooper"; var t = g.AddComponent<Trooper>(); t.Kind = uniform; if (uniform < 0) t.Bare(); else t.Wear(side ?? (Fac)uniform); return t;
    }

    static Matrix4x4 Rest(SkinnedMeshRenderer r, string bone) => r.transform.localToWorldMatrix * r.sharedMesh.bindposes[System.Array.FindIndex(r.bones, b => b.name == bone)].inverse;
    /// <summary>一次算好：帽子放進頭部座標、握把方向。用綁定姿勢算，不受預設動作影響。</summary>
    static void Prepare()
    {
        prefab = Resources.Load<GameObject>(Uniform.Fine ? "HD2/Soldier/Soldier" : "HD/Soldier"); brow = Resources.Load<Material>("HD/BrowMat"); var p = Instantiate(prefab); var r = p.GetComponentsInChildren<SkinnedMeshRenderer>().First(x => x.name.EndsWith("LOD0")); var inv = Rest(r, "head").inverse; HeadUp = Rest(r, "head").rotation;
        HeadUpPos = Rest(r, "head").GetColumn(3); var hp = Instantiate(Resources.Load<GameObject>("HD/Hats")); var mf = hp.GetComponentsInChildren<MeshFilter>();
        Mesh Bake(string n)
        {
            var f = mf.First(x => x.name == n); var m = Instantiate(f.sharedMesh); m.name = n; var k = inv * (n == "Hat2" || n == "HatFar2" || n == "Badge2" ? Matrix4x4.TRS(HeadUpPos + Vector3.up * .011f, Quaternion.Euler(-7, 0, 0), Vector3.one) * Matrix4x4.Translate(-HeadUpPos) : Matrix4x4.identity) * f.transform.localToWorldMatrix; m.vertices = m.vertices.Select(v => k.MultiplyPoint3x4(v)).ToArray(); m.normals = m.normals.Select(v => k.MultiplyVector(v).normalized).ToArray();
            m.tangents = m.tangents.Select(v => { var q = k.MultiplyVector(v).normalized; return new Vector4(q.x, q.y, q.z, v.w); }).ToArray(); m.RecalculateBounds(); return m;
        }
        hats = Enumerable.Range(0, 13).Select(i => Bake("Hat" + i)).ToArray(); far = Enumerable.Range(0, 13).Select(i => Bake("HatFar" + i)).ToArray(); badges = Enumerable.Range(0, 13).Select(i => Bake("Badge" + i)).ToArray(); DestroyImmediate(hp);
        longRot = Quaternion.Inverse(Rest(r, "weapon").rotation); var hand = Rest(r, "hand_r"); Vector3 P(string b) => Rest(r, b).GetColumn(3); var h = (Vector3)hand.GetColumn(3); var a = P("middle_01_r") - h; var across = (P("pinky_01_r") - P("index_01_r")).normalized; var palm = Vector3.Cross(a.normalized, across); if (palm.y > 0) palm = -palm;
        shortPos = hand.inverse.MultiplyPoint3x4(h + a * .88f + palm * .032f); shortRot = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(-across, -a); DestroyImmediate(p);
    }

    void Awake()
    {
        anim = GetComponentInChildren<Animation>(); anim.playAutomatically = false; anim.Stop(); anim.cullingType = AnimationCullingType.BasedOnRenderers; foreach (AnimationState s in anim) st[s.name] = s;
        skin = GetComponentsInChildren<SkinnedMeshRenderer>(); var old = GetComponentInChildren<LODGroup>(); if (old) DestroyImmediate(old); full = skin.Select(r => r.sharedMesh).ToArray();
        Transform B(string n) => skin[0].bones.Concat(skin.SelectMany(r => r.bones)).First(b => b.name == n); head = B("head"); spine = B("spine_01"); Back = B("spine_03");
        Transform Grip(string n, Transform b, Vector3 p, Quaternion q) { var t = new GameObject(n).transform; t.SetParent(b, false); t.localPosition = p; t.localRotation = q; return t; }
        LongGrip = Grip("LongGrip", B("weapon"), Vector3.zero, longRot); ShortGrip = Grip("ShortGrip", B("hand_r"), shortPos, shortRot);
        foreach (var n in Upper) { var s = st[n]; s.layer = 1; s.AddMixingTransform(spine); }
        transform.localScale = Vector3.one * Random.Range(.965f, 1.035f); face = Random.Range(0, 9);
    }
    static readonly string[] Upper = { "Aim", "Shoot", "Bolt", "Stab", "Hit", "Hit1", "Slash", "SlashB", "Over", "Block", "PAim", "PShoot", "PReload" };

    /// <summary>頭部骨頭擺正時的方向：帽子單獨拿出來看時用。</summary>
    public static Quaternion HeadUp { get; private set; }
    public static Mesh HatMesh(int k) { if (!prefab) Prepare(); return hats[k]; }
    public Transform Head => head; bool bare;
    public Dictionary<string, Transform> Bones => skin.SelectMany(r => r.bones).Distinct().ToDictionary(b => b.name);
    /// <summary>只留骨架、動作和手上的步槍，外觀由 Hero 接手。</summary>
    void Bare() { bare = true; anim.cullingType = AnimationCullingType.AlwaysAnimate;      // 自己的外皮藏起來了，不能靠它判斷看不看得見
        transform.localScale = Vector3.one; foreach (var r in skin) { r.gameObject.SetActive(r.name.EndsWith("LOD0")); r.updateWhenOffscreen = true; r.sharedMaterial = Uniform.Body(1, Fac.Player, 0); } }
    void OnEnable() { now = up = null; }      // 上下車會關掉又打開，動作要重新播

    /// <summary>穿上這一派的顏色與帽徽；帽子款式跟著原本的部隊。</summary>
    public void Wear(Fac side)
    {
        var m = Uniform.Mats(Kind, side);
        if (!hatR)
        {
            Renderer Part(string n, Mesh x) { var g = new GameObject(n); g.layer = gameObject.layer; g.transform.SetParent(head, false); g.AddComponent<MeshFilter>().sharedMesh = x; return g.AddComponent<MeshRenderer>(); }
            int k = Mathf.Max(0, Uniform.Hat[Kind]); hatR = Part("Hat", hats[k]); farR = Part("HatFar", far[k]); badgeR = Part("Badge", badges[k]); badgeR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Renderer[] L(int i) => skin.Where(r => r.name.EndsWith("LOD" + i) || i == 0 && r.name.StartsWith("Brow")).Concat(i == 2 ? new[] { farR } : new[] { hatR, badgeR }).ToArray();
            foreach (var r in skin) { r.updateWhenOffscreen = false; r.quality = r.name.EndsWith("LOD1") ? SkinQuality.Bone2 : r.name.EndsWith("LOD2") ? SkinQuality.Bone1 : SkinQuality.Auto; if (r.name.StartsWith("Brow")) { r.sharedMaterial = brow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } }
            var g2 = gameObject.AddComponent<LODGroup>(); g2.SetLODs(new[] { new LOD(.30f, L(0)), new LOD(.09f, L(1)), new LOD(.006f, L(2)) }); g2.RecalculateBounds();
        }
        foreach (var r in skin) if (!r.name.StartsWith("Brow")) r.sharedMaterial = Uniform.Body(Kind, side, face); hatR.sharedMaterial = farR.sharedMaterial = m.hat; badgeR.sharedMaterial = m.badge;
    }

    /// <summary>手上是不是模型自帶的步槍；拿別的武器時把那支槍的面拿掉。</summary>
    public void ShowRifle(bool on)
    {
        if (bare) { var g = System.Array.Find(skin, r => r.name.EndsWith("LOD0")); g.enabled = on; g.sharedMesh = GunOnly(full[System.Array.IndexOf(skin, g)], System.Array.FindIndex(g.bones, b => b.name == "weapon")); return; }
        for (int i = 0; i < skin.Length; i++) skin[i].sharedMesh = on || skin[i].name.StartsWith("Brow") ? full[i] : Without(full[i], System.Array.FindIndex(skin[i].bones, b => b.name == "weapon"));
    }
    static Mesh gun; static Mesh GunOnly(Mesh m, int bone) => gun ? gun : gun = Split(m, bone, true);
    static Mesh Without(Mesh m, int bone) => noGun.TryGetValue(m, out var x) && x ? x : noGun[m] = Split(m, bone, false);
    static Mesh Split(Mesh m, int bone, bool only)
    {
        var x = Instantiate(m); x.name = m.name + (only ? "_Gun" : "_NoGun"); var w = m.boneWeights; var t = m.triangles; var keep = new List<int>(t.Length);
        for (int i = 0; i < t.Length; i += 3) if ((w[t[i]].boneIndex0 == bone && w[t[i]].weight0 > .9f) == only) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        x.triangles = keep.ToArray(); return x;
    }

    /// <summary>播放片段；phase 讓一群人不會動作完全同步。</summary>
    public void Play(string clip, float fade = .18f, float phase = -1)
    {
        if (now == clip) return; now = clip; anim.CrossFade(clip, fade, PlayMode.StopSameLayer); if (phase >= 0) st[clip].normalizedTime = phase;
    }
    void Over(string clip, float at = -1, float speed = 1)
    {
        if (up != clip) { if (clip == null) anim.Blend(up, 0, .2f); else { st[clip].normalizedTime = 0; anim.CrossFade(clip, .1f, PlayMode.StopSameLayer); } up = clip; }
        if (clip == null) return; var s = st[clip]; if (at >= 0) { s.speed = 0; s.normalizedTime = at; } else s.speed = speed;
    }
    public void Shot() => shotT = Time.time;
    /// <summary>拿長傢伙的攻擊只有突刺；刀有三個方向。peak 是動作裡揮得最快的那一刻，對準判定時間。</summary>
    static float Swing(float wind, float strike, float peak) => strike < 0 ? Mathf.Clamp01(wind / .35f) * peak * .7f : strike < .4f ? Mathf.Lerp(peak * .7f, peak + .06f, strike / .4f) : Mathf.Lerp(peak + .06f, Mathf.Min(1, peak + .5f), (strike - .4f) / .6f);

    public void Drive(float spd, Weapon w, bool dead, bool seated, bool aiming, bool blocking, bool reloading, float wind, float strike, int dir, float flinch, float aimPitch)
    {
        pitch = 0; if (dead) { if (now != "Death") { Over(null); Play("Death", .12f, 0); } return; }
        bool two = w != null && (w.kind == 1 || w.kind == 2), gun = w != null && w.ranged; string s = two ? "" : "1"; float sg = spd < 0 ? -1 : 1; spd = Mathf.Abs(spd);
        string c = seated ? two ? "RideC" : "Ride" : (spd < .25f ? "Idle" : spd < 2.3f ? "Walk" : spd < 5.6f ? "Run" : "Sprint") + s; if (now == null) Play(c, 0, Random.value); else Play(c, .2f);
        st[c].speed = seated || spd < .25f ? 1 : sg * (spd < 2.3f ? Mathf.Max(.6f, spd / 1.4f) : spd < 5.6f ? spd / 3.6f : spd / 6.2f);
        if (gun && Time.time - shotT < .3f) { Over(two ? "Shoot" : "PShoot"); pitch = aimPitch; }
        else if (gun && reloading) Over(two ? "Bolt" : "PReload", -1, .65f);
        else if (gun && aiming) { Over(two ? "Aim" : "PAim"); pitch = aimPitch; }
        else if (wind >= 0 || strike >= 0) { if (two) Over("Stab", Swing(wind, strike, .26f)); else if (dir == 0) Over("Slash", Swing(wind, strike, .54f)); else if (dir == 1) Over("SlashB", Swing(wind, strike, .44f)); else Over("Over", Swing(wind, strike, .24f)); }
        else if (blocking && !two) Over("Block", .3f);
        else if (flinch > .25f) Over("Hit" + s);
        else if (up != null) Over(null);
    }
    void LateUpdate() { if (pitch > 1.5f || pitch < -1.5f) spine.rotation = Quaternion.AngleAxis(pitch, transform.right) * spine.rotation; }

    public IEnumerable<string> Clips => st.Keys;
    /// <summary>停在片段的某一刻（拍照用）。</summary>
    public void Freeze(string clip, float at) { if (System.Array.IndexOf(Upper, clip) >= 0) { Play("Idle", 0, .3f); up = null; Over(clip, at); st[clip].weight = 1; st[clip].enabled = true; } else { now = clip; anim.Play(clip); st[clip].normalizedTime = at; st[clip].speed = 0; } anim.Sample(); }
    public int Tris(int lod) => skin.Where(r => r.name.EndsWith("LOD" + lod)).Sum(r => r.sharedMesh.triangles.Length / 3);
}