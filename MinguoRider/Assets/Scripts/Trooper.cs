using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高畫質士兵：真人比例、蒙皮、布料皺褶貼圖、三級精細度。動作片段在 Blender 就做好（blender/hd）。</summary>
public partial class Trooper : MonoBehaviour
{
    static GameObject prefab; static Material brow; static Mesh[] hats, far, badges; static readonly Dictionary<Mesh, Mesh> noGun = new Dictionary<Mesh, Mesh>();
    public static Matrix4x4 PackRest;
    static Matrix4x4 headInv; static Mesh santa; static Vector3 HeadUpPos;      // 鋼盔往上抬一點，才不會蓋住眼睛
    static Quaternion longRot, shortRot, pistolRot; static Vector3 shortPos;
    int face; Animation anim; string now, up; readonly Dictionary<string, AnimationState> st = new Dictionary<string, AnimationState>(); SkinnedMeshRenderer[] skin; Mesh[] full; Transform head, spine; Renderer hatR, farR, badgeR; float pitch, shotT = -9;
    public Transform LongGrip, ShortGrip, PistolGrip, Back; public int Kind { get; private set; }

    public static Trooper Spawn(Vector3 pos, float yaw, int uniform = 1, Fac? side = null, Transform parent = null)
    {
        if (!prefab) Prepare();
        var g = Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0), parent); g.name = "Trooper"; var t = g.AddComponent<Trooper>(); t.Kind = uniform; if (uniform < 0) t.Bare(); else t.Wear(side ?? (Fac)uniform); return t;
    }

    static Matrix4x4 Rest(SkinnedMeshRenderer r, string bone) => r.transform.localToWorldMatrix * r.sharedMesh.bindposes[System.Array.FindIndex(r.bones, b => b.name == bone)].inverse;
    /// <summary>一次算好：帽子放進頭部座標、握把方向。用綁定姿勢算，不受預設動作影響。</summary>
    static void Prepare()
    {
        prefab = Resources.Load<GameObject>(Uniform.Fine ? "HD2/Soldier/Soldier" : "HD/Soldier"); brow = Resources.Load<Material>("HD/BrowMat"); var p = Instantiate(prefab); var r = p.GetComponentsInChildren<SkinnedMeshRenderer>().First(x => x.name.EndsWith("LOD0")); var inv = headInv = Rest(r, "head").inverse; HeadUp = Rest(r, "head").rotation; PackRest = Rest(r, "spine_03");
        HeadUpPos = Rest(r, "head").GetColumn(3); var hp = Instantiate((Uniform.Fine && Resources.Load<GameObject>("HD2/Soldier/Hats") ? Resources.Load<GameObject>("HD2/Soldier/Hats") : Resources.Load<GameObject>("HD/Hats"))); var mf = hp.GetComponentsInChildren<MeshFilter>();
        Mesh Bake(string n)
        {
            var f = mf.First(x => x.name == n); var m = Instantiate(f.sharedMesh); m.name = n; var k = inv * (n == "Hat2" || n == "HatFar2" || n == "Badge2" ? Matrix4x4.TRS(HeadUpPos + Vector3.up * .011f, Quaternion.Euler(-7, 0, 0), Vector3.one) * Matrix4x4.Translate(-HeadUpPos) : Matrix4x4.identity) * f.transform.localToWorldMatrix; m.vertices = m.vertices.Select(v => k.MultiplyPoint3x4(v)).ToArray(); m.normals = m.normals.Select(v => k.MultiplyVector(v).normalized).ToArray();
            m.tangents = m.tangents.Select(v => { var q = k.MultiplyVector(v).normalized; return new Vector4(q.x, q.y, q.z, v.w); }).ToArray(); m.RecalculateBounds(); return m;
        }
        hats = Enumerable.Range(0, 13).Select(i => Bake("Hat" + i)).ToArray(); far = Enumerable.Range(0, 13).Select(i => Bake("HatFar" + i)).ToArray(); badges = Enumerable.Range(0, 13).Select(i => Bake("Badge" + i)).ToArray(); DestroyImmediate(hp);
        longRot = Quaternion.Inverse(Rest(r, "weapon").rotation); var hand = Rest(r, "hand_r"); Vector3 P(string b) => Rest(r, b).GetColumn(3); var h = (Vector3)hand.GetColumn(3); var a = P("middle_01_r") - h; var across = (P("pinky_01_r") - P("index_01_r")).normalized; var palm = Vector3.Cross(a.normalized, across); if (palm.y > 0) palm = -palm;
        shortPos = hand.inverse.MultiplyPoint3x4(h + a * .88f + palm * .032f); shortRot = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(-across, -a); { var f = (a.normalized + across * .23f).normalized; pistolRot = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(f, -across); } DestroyImmediate(p);      // 刀順著虎口，手槍順著手指
    }

    void Awake()
    {
        anim = GetComponentInChildren<Animation>(); anim.playAutomatically = false; anim.Stop(); anim.cullingType = AnimationCullingType.BasedOnRenderers; foreach (AnimationState s in anim) st[s.name] = s;
        skin = GetComponentsInChildren<SkinnedMeshRenderer>(); var old = GetComponentInChildren<LODGroup>(); if (old) DestroyImmediate(old); full = skin.Select(r => r.sharedMesh).ToArray();
        Transform B(string n) => skin[0].bones.Concat(skin.SelectMany(r => r.bones)).First(b => b.name == n); head = B("head"); spine = B("spine_01"); Back = B("spine_03");
        Transform Grip(string n, Transform b, Vector3 p, Quaternion q) { var t = new GameObject(n).transform; t.SetParent(b, false); t.localPosition = p; t.localRotation = q; return t; }
        LongGrip = Grip("LongGrip", B("weapon"), Vector3.zero, longRot); ShortGrip = Grip("ShortGrip", B("hand_r"), shortPos, shortRot); PistolGrip = Grip("PistolGrip", B("hand_r"), shortPos, pistolRot);
        foreach (var n in Upper) { var s = st[n]; s.layer = 1; s.AddMixingTransform(spine); }
        transform.localScale = Vector3.one * Random.Range(.965f, 1.035f); face = Random.Range(0, 9);
    }
    static readonly string[] Upper = { "Aim", "Shoot", "Bolt", "Stab", "Hit", "Hit1", "Slash", "SlashB", "Over", "Block", "PAim", "PShoot", "PReload" };

    /// <summary>頭部骨頭擺正時的方向：帽子單獨拿出來看時用。</summary>
    public static Quaternion HeadUp { get; private set; }
    public static Mesh HatMesh(int k) { if (!prefab) Prepare(); return k == Gear.SteelHat ? SteelHat : k == Santa ? SantaHat() : hats[k]; }
    /// <summary>衣櫃裡的聖誕帽；素材只有手機 App 有。</summary>
    public const int Santa = 50;
    static Mesh SantaHat()
    {
        if (santa) return santa; var f = Resources.Load<GameObject>("HD/Hero/Santa").GetComponentInChildren<MeshFilter>(); var m = Instantiate(f.sharedMesh); m.name = "Santa"; var k = headInv * f.transform.localToWorldMatrix; m.vertices = m.vertices.Select(v => k.MultiplyPoint3x4(v)).ToArray(); m.normals = m.normals.Select(v => k.MultiplyVector(v).normalized).ToArray();
        m.tangents = m.tangents.Select(v => { var q = k.MultiplyVector(v).normalized; return new Vector4(q.x, q.y, q.z, v.w); }).ToArray(); m.RecalculateBounds(); return santa = m;
    }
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
            if (Kind > 0 && Kind < (int)Fac.Bandit) TravelKit.Add(Back, PackRest, g2, Kind % 2);
        }
        foreach (var r in skin) if (!r.name.StartsWith("Brow")) r.sharedMaterial = Uniform.Body(Kind, side, face); hatR.sharedMaterial = farR.sharedMaterial = Uniform.HatMat(Kind, side); badgeR.sharedMaterial = m.badge; Realistic(side);
    }

    /// <summary>手上是不是模型自帶的步槍；拿別的武器時把那支槍的面拿掉。</summary>
    public void ShowRifle(bool on)
    {
        if (bare) { var g = System.Array.Find(skin, r => r.name.EndsWith("LOD0")); g.enabled = on; g.sharedMesh = GunOnly(full[System.Array.IndexOf(skin, g)], System.Array.FindIndex(g.bones, b => b.name == "weapon")); return; }
        for (int i = 0; i < skin.Length; i++) skin[i].sharedMesh = on || skin[i].name.StartsWith("Brow") ? full[i] : Without(full[i], System.Array.FindIndex(skin[i].bones, b => b.name == "weapon"));
    }
    static Mesh gun; static Mesh GunOnly(Mesh m, int bone) => gun ? gun : gun = Split(m, bone, true);
    static Mesh Without(Mesh m, int bone) => noGun.TryGetValue(m, out var x) && x ? x : noGun[m] = Split(m, bone, false);
    /// <summary>首領：軍服不變，頭換成自己的。遠處用原本的簡化模型。</summary>
    public bool Beheaded; static readonly Dictionary<Mesh, Mesh> heads = new Dictionary<Mesh, Mesh>();
    public static Mesh HeadOnly(Mesh m, Transform[] b) { if (heads.TryGetValue(m, out var x) && x) return x; var set = new HashSet<int>(Enumerable.Range(0, b.Length).Where(i => b[i].name == "head" || b[i].name.StartsWith("neck"))); return heads[m] = Cut(m, set, true); }
    static Mesh Cut(Mesh m, HashSet<int> set, bool only)
    {
        var x = Instantiate(m); x.name = m.name + (only ? "_Head" : "_NoHead"); var w = m.boneWeights; for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var keep = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) if ((set.Contains(w[t[i]].boneIndex0) && set.Contains(w[t[i + 1]].boneIndex0) && set.Contains(w[t[i + 2]].boneIndex0)) == only || only && (set.Contains(w[t[i]].boneIndex0) || set.Contains(w[t[i + 1]].boneIndex0) || set.Contains(w[t[i + 2]].boneIndex0))) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); } x.SetTriangles(keep, s); } return x;
    }
    public void Portrait(HeroLook h)
    {
        Beheaded = true; Realistic(Fac.Player);
        var body = System.Array.Find(skin, r => r.name.EndsWith("LOD0") && !r.name.StartsWith("Brow")); int k = System.Array.IndexOf(skin, body); full[k] = Tidy(full[k], body.bones); int cap = Kind == (int)Fac.Feng || Kind == (int)Fac.Red || Kind == (int)Fac.Japan || Kind == (int)Fac.Ma ? Mathf.Max(0, Uniform.Hat[Kind]) : 0; hatR.GetComponent<MeshFilter>().sharedMesh = hats[cap]; farR.GetComponent<MeshFilter>().sharedMesh = far[cap]; badgeR.GetComponent<MeshFilter>().sharedMesh = badges[cap]; hatR.transform.localPosition = badgeR.transform.localPosition = Quaternion.Inverse(HeadUp) * Vector3.up * .017f;      // 帽簷抬高一點，看得到眼睛
        body.sharedMesh = full[k]; foreach (var r in skin) if (r.name.StartsWith("Brow") || r.name.EndsWith("LOD1")) r.gameObject.SetActive(false); ShowRifle(false);
        h.Tuck(hats[cap], hatR.transform.localPosition);
        GetComponent<LODGroup>().SetLODs(new[] { new LOD(.06f, new Renderer[] { body, hatR, badgeR }.Concat(h.Parts).ToArray()), new LOD(.006f, skin.Where(r => r.name.EndsWith("LOD2")).Cast<Renderer>().Concat(new[] { farR }).ToArray()) });
    }
    static Mesh tidy;
    /// <summary>軍官不背鋪蓋、水壺和子彈袋：把腰背上一塊塊獨立的裝備拿掉，只留衣服和皮帶。</summary>
    static Mesh Tidy(Mesh m, Transform[] b)
    {
        if (tidy) return tidy; var v = m.vertices; var t = m.triangles; var bp = m.bindposes; Vector3 At(string n) => bp[System.Array.FindIndex(b, x => x.name == n)].inverse.GetColumn(3);
        var root = At("pelvis"); var up = (At("head") - root).normalized; float unit = (At("head") - root).magnitude / .62f; var right = Vector3.ProjectOnPlane(At("hand_r") - At("hand_l"), up).normalized;      // 不管模型用什麼座標軸和單位
        var weld = new Dictionary<Vector3Int, int>(); var id = new int[v.Length]; float g = 2000 / unit; for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * g); if (!weld.TryGetValue(k, out id[i])) weld[k] = id[i] = i; }
        var p = Enumerable.Range(0, v.Length).ToArray(); int Find(int i) { while (p[i] != i) i = p[i] = p[p[i]]; return i; } for (int i = 0; i < t.Length; i += 3) { int a = Find(id[t[i]]); p[Find(id[t[i + 1]])] = a; p[Find(id[t[i + 2]])] = a; }
        var box = new Dictionary<int, Bounds>(); for (int i = 0; i < v.Length; i++) { int r = Find(id[i]); var q = (v[i] - root) / unit; if (box.TryGetValue(r, out var x)) { x.Encapsulate(q); box[r] = x; } else box[r] = new Bounds(q, Vector3.zero); }
        var front = Vector3.Cross(right, up); if (Vector3.Dot(At("ball_l") - At("foot_l"), front) < 0) front = -front; var w = m.boneWeights; int hb = System.Array.FindIndex(b, x => x.name == "head"); var skull = new HashSet<int>(); for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == hb && w[i].weight0 > .95f) skull.Add(Find(id[i]));      // 原本的頭整塊拿掉，連脖子
        var off = new HashSet<int>(box.Where(x => { float big = Mathf.Max(x.Value.size.x, x.Value.size.y, x.Value.size.z), h = Vector3.Dot(x.Value.center, up), s = Mathf.Abs(Vector3.Dot(x.Value.center, right)); float off2 = Vector3.ProjectOnPlane(x.Value.center, up).magnitude; bool ring = big > .22f && off2 < .075f, sleeve = s > .17f && h > .12f; if (skull.Contains(x.Key)) return true; return big > .02f && big < .47f && s < .34f && h > -.35f && h < .40f && !ring && !sleeve && Vector3.Dot(x.Value.center, front) < -.06f; }).Select(x => x.Key));
        var keep = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) if (!off.Contains(Find(id[t[i]]))) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        tidy = Instantiate(m); tidy.name = m.name + "_Officer"; tidy.triangles = keep.ToArray(); return tidy;
    }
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
    public Vector3 HeadAt => head.position; public void Pose(int k, Fac f) { face = k; Wear(f); }
    public void Shot() => shotT = Time.time; public bool Kneel, Low, Toss; public bool CanKneel => st.ContainsKey("CrouchAim") && st.ContainsKey("Crouch");      // Kneel：跪姿射擊；Low：壓低身子跑
    /// <summary>拿長傢伙的攻擊只有突刺；刀有三個方向。peak 是動作裡揮得最快的那一刻，對準判定時間。</summary>
    static float Swing(float wind, float strike, float peak) => strike < 0 ? Mathf.Clamp01(wind / .35f) * peak * .7f : strike < .4f ? Mathf.Lerp(peak * .7f, peak + .06f, strike / .4f) : Mathf.Lerp(peak + .06f, Mathf.Min(1, peak + .5f), (strike - .4f) / .6f);

    public void Drive(float spd, Weapon w, bool dead, bool seated, bool aiming, bool blocking, bool reloading, float wind, float strike, int dir, float flinch, float aimPitch)
    {
        pitch = 0; if (Gunner && !dead) { Over(null); Play("Idle"); return; } aimNow = aiming || Time.time - shotT < .3f; if (dead) { if (now != "Death") { Over(null); Play("Death", .12f, 0); } return; }
        bool two = w != null && (w.kind == 1 || w.kind == 2), gun = w != null && w.ranged; string s = two ? "" : "1"; float sg = spd < 0 ? -1 : 1; spd = Mathf.Abs(spd);
        string c = seated ? two ? "RideC" : "Ride" : (spd < .25f ? "Idle" : spd < 2.3f ? "Walk" : spd < 5.6f ? "Run" : "Sprint") + s; if (now == null) Play(c, 0, Random.value); else Play(c, .2f);
        if (Kneel && !Toss && two && !seated && spd < .5f) knee = true; else knee = false; if (Low && two && !seated && spd > 2.3f) pitch = 11;
        st[c].speed = seated || spd < .25f ? 1 : sg * (spd < 2.3f ? Mathf.Max(.6f, spd / 1.4f) : spd < 5.6f ? spd / 3.6f : spd / 6.2f);
        if (Toss) Over("Over", Swing(wind, strike, .24f)); else if (gun && Time.time - shotT < .3f) { Over(two ? "Shoot" : "PShoot"); pitch = aimPitch; }
        else if (gun && reloading) Over(two ? "Bolt" : "PReload", -1, .65f);
        else if (gun && aiming) { Over(two ? "Aim" : "PAim"); pitch = aimPitch; }
        else if (wind >= 0 || strike >= 0) { if (two) Over("Stab", Swing(wind, strike, .26f)); else if (dir == 0) Over("Slash", Swing(wind, strike, .54f)); else if (dir == 1) Over("SlashB", Swing(wind, strike, .44f)); else Over("Over", Swing(wind, strike, .24f)); }
        else if (blocking && !two) Over("Block", .3f);
        else if (flinch > .25f) Over("Hit" + s);
        else if (up != null) Over(null);
    }
    public bool OnLadder;
    Transform[] ladderBones;
    void LadderPose()
    {
        if (ladderBones == null)
        {
            var bones = skin.SelectMany(r => r.bones).ToArray();
            ladderBones = new[] { "upperarm_l","lowerarm_l","hand_l","thigh_l","calf_l","foot_l",
                "upperarm_r","lowerarm_r","hand_r","thigh_r","calf_r","foot_r" }
                .Select(name => bones.FirstOrDefault(b => b && b.name == name)).ToArray();
        }
        void Point(int i, float up, float forward)
        {
            var a = ladderBones[i]; var b = ladderBones[i+1];
            if (!a || !b) return;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, transform.forward * forward + Vector3.up * up) * a.rotation;
        }
        float swing = Mathf.Sin(transform.position.y * Mathf.PI / .38f);
        for (int i = 0; i <= 6; i += 6)
        {
            float t = i == 0 ? swing : -swing;
            Point(i, .25f + t, .8f); Point(i+1, 1, .32f);
            Point(i+3, -.8f + .48f * t, .62f + .3f * t); Point(i+4, -1, -.42f);
        }
    }
    void LateUpdate() { if (Gunner) { GunPose(); return; } if (OnLadder) { LadderPose(); return; } Squat(Time.deltaTime); if (pitch > 1.5f || pitch < -1.5f) spine.rotation = Quaternion.AngleAxis(pitch, transform.right) * spine.rotation; Shoulder(Time.deltaTime); }

    public IEnumerable<string> Clips => st.Keys;
    /// <summary>停在片段的某一刻（拍照用）。</summary>
    public void Freeze(string clip, float at) { if (System.Array.IndexOf(Upper, clip) >= 0) { Play("Idle", 0, .3f); up = null; Over(clip, at); st[clip].weight = 1; st[clip].enabled = true; } else { now = clip; anim.Play(clip); st[clip].normalizedTime = at; st[clip].speed = 0; } anim.Sample(); }
    public int Tris(int lod) => skin.Where(r => r.name.EndsWith("LOD" + lod)).Sum(r => r.sharedMesh.triangles.Length / 3);
}