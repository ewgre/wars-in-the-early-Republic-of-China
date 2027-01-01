using UnityEngine;

/// <summary>開槍的火光、彈殼、彈孔和分材質的命中效果。全部重複使用，不會一直產生物件。</summary>
public class GunFx : MonoBehaviour
{
    const int Shells = 40, Holes = 64;
    struct Shell { public Vector3 p, v, spin; public Quaternion r; public float end; }
    static GunFx me; /// <summary>測試用：關掉就回到舊的樣子，拿來對照。</summary>
    public static bool Off; public static int LastKind = -1, HoleCount, ShellCount;
    Light flash; float flashT, flashPower; int flashAt; readonly Shell[] shells = new Shell[Shells]; int si, hi; Mesh brass, holes; Material soft;
    readonly Vector3[] hv = new Vector3[Holes * 4]; readonly Color[] hc = new Color[Holes * 4];
    static GunFx I { get { if (!me) { me = new GameObject("GunFx").AddComponent<GunFx>(); HoleCount = ShellCount = 0; } return me; } }

    // 切換存檔時清除舊世界的特效，保留可重用的網格和材質。
    internal static void ResetWorld()
    {
        LastKind = -1; HoleCount = ShellCount = 0;
        if (!me) return;
        me.hi = me.si = 0;
        me.flash.enabled = false;
        System.Array.Clear(me.shells, 0, me.shells.Length);
        System.Array.Clear(me.hv, 0, me.hv.Length);
        System.Array.Clear(me.hc, 0, me.hc.Length);
    }

    void Awake()
    {
        flash = new GameObject("Flash").AddComponent<Light>(); flash.transform.SetParent(transform); flash.type = LightType.Point; flash.range = 9; flash.color = new Color(1, .72f, .38f); flash.shadows = LightShadows.None; flash.enabled = false;
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); brass = Instantiate(cube.GetComponent<MeshFilter>().sharedMesh); cube.SetActive(false); Destroy(cube);
        var c = new Color[brass.vertexCount]; for (int i = 0; i < c.Length; i++) c[i] = new Color(.78f, .58f, .24f, .875f); brass.colors = c;      // alpha .875 是金屬那一層材質
        var uv = new Vector2[Holes * 4]; var t = new int[Holes * 6];
        for (int i = 0; i < Holes; i++) { int a = i * 4, q = i * 6; uv[a + 1] = Vector2.right; uv[a + 2] = Vector2.one; uv[a + 3] = Vector2.up; t[q] = a; t[q + 1] = a + 1; t[q + 2] = a + 2; t[q + 3] = a; t[q + 4] = a + 2; t[q + 5] = a + 3; }
        holes = new Mesh { vertices = hv, uv = uv, colors = hc, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 9999) }; holes.MarkDynamic(); soft = new Material(Resources.Load<Shader>("Shaders/Fx")); soft.SetFloat("_Soft", 1);
    }

    /// <summary>開一槍：火光 0.05 秒、槍口煙、拋彈殼。網頁版沒有額外的光源，只看得到火光。</summary>
    public static void Fire(Vector3 muzzle, Vector3 dir, bool auto, bool player)
    {
        var cam = Camera.main; if (Off || !cam || (muzzle - cam.transform.position).sqrMagnitude > 60 * 60) return;
        if (!Web.On && (player || !I.flash.enabled)) { I.flash.transform.position = muzzle + dir * .9f; I.flashPower = auto ? 2.2f : 3.2f; I.flashT = .05f; I.flash.intensity = I.flashPower; I.flashAt = Time.frameCount; I.flash.enabled = true; }
        Art.Puff(muzzle + dir * .15f, new Color(1, .78f, .36f, 1), 3, auto ? .16f : .24f, .6f, .05f); Art.Puff(muzzle + dir * .30f, new Color(.72f, .70f, .66f, .35f), auto ? 2 : 5, .22f, .9f, .9f);
        var right = Vector3.Cross(Vector3.up, dir).normalized; ref var s = ref I.shells[I.si++ % Shells]; ShellCount++;
        s.p = muzzle - dir * .55f; s.v = right * Random.Range(1.8f, 2.8f) + Vector3.up * Random.Range(1.4f, 2.2f); s.r = Random.rotation; s.spin = Random.insideUnitSphere * 900; s.end = Time.time + 6;
    }

    /// <summary>子彈打到的地方是泥土、牆還是金屬。</summary>
    public static int Kind(Vector3 p) => Mathf.Abs(p.y - World.H(p.x, p.z)) < .2f ? 0 : 1;
    /// <summary>子彈打到東西：0 泥土噴土、1 磚石掉屑留彈孔、2 金屬冒火花；打到水面是一圈漣漪。</summary>
    public static void Hit(Vector3 p, Vector3 n, int kind, bool pellet = false)
    {
        if (Off) { if (kind == 2) Art.Puff(p, new Color(1, .8f, .4f, 1), 5, .07f, 3, .2f); else Art.Puff(p, new Color(.6f, .53f, .42f, .7f), pellet ? 2 : 6, .25f, 1.3f, .6f); return; }
        if (p.y < World.Water && World.H(p.x, p.z) < World.Water - .1f) { LastKind = 3; Ripples.Ring(p, .1f, 1.4f, .5f, .08f, 1.6f, .3f); return; }
        LastKind = kind; var o = p + n * .03f; int k = pellet ? 2 : 6;
        if (kind == 2) Art.Puff(o, new Color(1, .82f, .42f, 1), k + 2, .05f, 4.5f, .22f);
        else if (kind == 1) { Art.Puff(o, new Color(.66f, .63f, .58f, .7f), k, .22f, 1.2f, .7f); Art.Puff(o, new Color(.42f, .40f, .37f, 1), k, .045f, 3.4f, .5f); }
        else Art.Puff(o, new Color(.36f, .27f, .17f, .85f), k + 2, .26f, 2.2f, .6f);
        if (kind == 1) I.Hole(p + n * .015f, n, pellet ? .04f : .07f);
    }
    void Hole(Vector3 p, Vector3 n, float r)
    {
        var a = Vector3.Cross(n, Mathf.Abs(n.y) > .9f ? Vector3.right : Vector3.up).normalized * r; var b = Vector3.Cross(n, a); int i = hi++ % Holes * 4; HoleCount++;
        hv[i] = p - a - b; hv[i + 1] = p + a - b; hv[i + 2] = p + a + b; hv[i + 3] = p - a + b; for (int k = 0; k < 4; k++) hc[i + k] = new Color(.06f, .055f, .05f, 1); holes.vertices = hv; holes.colors = hc;
    }

    void Update()
    {
        float dt = Time.deltaTime; if (flash.enabled && Time.frameCount > flashAt + 1) { flashT -= dt; flash.intensity = flashPower * Mathf.Clamp01(flashT / .05f); if (flashT <= 0) flash.enabled = false; } if (Off) return;
        for (int i = 0; i < Shells; i++)
        {
            ref var s = ref shells[i]; if (s.end < Time.time) continue;
            if (s.v != Vector3.zero)
            {
                s.v += Vector3.down * 9.8f * dt; s.p += s.v * dt; s.r = Quaternion.Euler(s.spin * dt) * s.r; float g = World.Ground(s.p) + .01f;
                if (s.p.y < g) { s.p.y = g; s.v = new Vector3(s.v.x * .4f, -s.v.y * .32f, s.v.z * .4f); s.spin *= .4f; if (s.v.sqrMagnitude < .12f) s.v = Vector3.zero; }
            }
            Graphics.DrawMesh(brass, Matrix4x4.TRS(s.p, s.r, new Vector3(.012f, .012f, .055f)), Art.Dynamic, 0);
        }
        if (hi > 0) Graphics.DrawMesh(holes, Matrix4x4.identity, soft, 0, null, 0, null, false, false);
    }
}
