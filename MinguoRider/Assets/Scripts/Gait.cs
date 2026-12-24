using System.Collections.Generic;
using UnityEngine;

/// <summary>馬的骨架和步態。先照真馬的落蹄順序決定四個蹄子在哪裡，再反推每條腿怎麼彎，所以踩在地上的蹄子不會滑。
/// 走：四拍，左後、左前、右後、右前。小跑：對角的兩隻一起。慢跑：三拍。狂奔：四拍加騰空。
/// 舊模型只有 12 個關節，新模型多了肩、股、球節、腰、耳朵；有就用，沒有就略過。</summary>
public class HorseRig
{
    class Bone { public Transform t; public Quaternion rest; public Vector3 at; }
    class Leg
    {
        public Bone up, a, b, c; public bool front; public Vector3 U, A, B, C, F; public float l1, l2, r1, r2, r3, off, h;
    }
    public readonly Transform root; readonly Bone body, loin, neck, neck2, head, earL, earR; readonly Bone[] tail = new Bone[3]; readonly Leg[] leg = new Leg[4];
    /// <summary>身體起伏（公尺），騎的人要跟著動。</summary>
    public float bob; public float graze;      // graze：1 是低頭吃草
    float ph, duty = .62f, stride = 1.7f, lift = 1, move, v, run, turn, yaw, seed, grazeK; int gait;

    //                                  左前   右前   左後   右後（落地的時間點，一步是 1）
    static readonly float[][] Order = { new[] { .25f, .75f, 0, .5f }, new[] { .5f, 0, 0, .5f }, new[] { .62f, .30f, .30f, 0 }, new[] { .58f, .44f, .12f, 0 } };
    static readonly float[] Duty = { .62f, .42f, .34f, .22f }, Air = { 0, 0, .97f, .88f }, Lift = { .12f, .2f, .26f, .32f };
    static readonly float[] Up = { 2.4f, 5.8f, 9.6f, 99 };

    public HorseRig(Transform t)
    {
        root = t; seed = Random.value * 100; yaw = t.eulerAngles.y;
        body = Get("Body"); loin = Get("Loin"); neck = Get("Neck"); neck2 = Get("Neck2"); head = Get("HeadH"); earL = Get("EarL"); earR = Get("EarR"); tail[0] = Get("Tail"); tail[1] = Get("Tail2"); tail[2] = Get("Tail3");
        var id = new[] { "FL", "FR", "HL", "HR" };
        for (int i = 0; i < 4; i++)
        {
            var g = leg[i] = new Leg { front = i < 2, up = Get("Upper" + id[i]), a = Get("Leg" + id[i]), b = Get("Cannon" + id[i]), c = Get("Hoof" + id[i]), off = Order[0][i] };
            g.A = g.a.at; g.B = g.b.at; g.U = g.up != null ? g.up.at : new Vector3(g.A.x, g.A.y + .28f, g.A.z + (g.front ? -.06f : .02f));
            g.F = g.c != null ? new Vector3(g.c.at.x, 0, g.c.at.z + .1f) : new Vector3(g.B.x, 0, g.B.z + .05f); g.C = g.c != null ? g.c.at : g.F;      // 蹄子不能單獨動的舊模型，直接用蹄尖去瞄準
            g.l1 = Len(g.B - g.A); g.l2 = Len(g.C - g.B); g.r1 = Ang(g.B - g.A); g.r2 = Ang(g.C - g.B); g.r3 = g.c != null ? Ang(g.F - g.C) : 0;
        }
    }

    Bone Get(string n) { var t = Art.Find(root, n); return t ? new Bone { t = t, rest = Quaternion.Inverse(root.rotation) * t.rotation, at = root.InverseTransformPoint(t.position) } : null; }
    static float Len(Vector3 d) => Mathf.Sqrt(d.y * d.y + d.z * d.z);
    static float Ang(Vector3 d) => Mathf.Atan2(d.z, -d.y);      // 從正下方往前擺的角度
    static Vector3 Dir(float a) => new Vector3(0, -Mathf.Cos(a), Mathf.Sin(a));
    static Quaternion Swing(float a) => Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.right);
    void Set(Bone b, Vector3 p, Quaternion q) { if (b != null) b.t.SetPositionAndRotation(root.TransformPoint(p), root.rotation * q * b.rest); }

    /// <summary>每格呼叫一次；回傳身體起伏高度。</summary>
    public float Gait(float speed, float dt, Vector3 soundPos)
    {
        if (dt <= 0) return bob;
        v = Mathf.Lerp(v, speed, 1 - Mathf.Exp(-10 * dt)); float s = Mathf.Abs(v), T = Time.time + seed;
        if (s > Up[gait]) gait++; else if (gait > 0 && s < Up[gait - 1] - .5f) gait--;
        float k = 1 - Mathf.Exp(-5 * dt); run = Mathf.Lerp(run, gait >= 2 ? Mathf.InverseLerp(5, 12, s) : 0, k); move = Mathf.MoveTowards(move, s > .12f ? 1 : 0, dt * 3.2f);
        stride = Mathf.Lerp(stride, gait == 0 ? .75f + .65f * s : gait == 1 ? 1.15f + .38f * s : gait == 2 ? 1.2f + .345f * s : 1.4f + .33f * s, k); duty = Mathf.Lerp(duty, Duty[gait], k); lift = Mathf.Lerp(lift, Lift[gait], k);
        float step = v / stride * dt; ph += step; if (Mathf.Abs(ph) > 1000) ph %= 1;
        float y1 = root.eulerAngles.y, rate = Mathf.DeltaAngle(yaw, y1) / dt; yaw = y1; turn = Mathf.Lerp(turn, Mathf.Clamp(rate / 90, -1, 1), 1 - Mathf.Exp(-5 * dt)); grazeK = Mathf.MoveTowards(grazeK, move > 0 ? 0 : graze, dt * .8f);

        // 身體：走路輕輕晃，小跑一步彈兩次，奔跑一步騰空一次
        float w = Mathf.PI * 2, two = Mathf.Cos(w * 2 * (ph - duty / 2)), one = Mathf.Cos(w * (ph - Air[gait])), hop = gait >= 2 ? 1 : 0; airK = Mathf.Lerp(airK, hop, k);
        sink = Mathf.Lerp(sink, gait == 0 ? .03f : gait == 1 ? .045f : .055f + .035f * run, k); bob = move * (Mathf.Lerp(-two * (gait == 1 ? .032f : .008f), one * Mathf.Lerp(.045f, .06f, run), airK) - sink) + Mathf.Sin(T * 1.6f) * .003f;
        float pitch = move * airK * -Mathf.Cos(w * (ph - .12f)) * Mathf.Lerp(3.5f, 4.5f, run), roll = move * (1 - airK) * Mathf.Sin(w * ph) * (gait == 0 ? 1.6f : .7f) + turn * -5 * Mathf.Clamp01(s / 8);
        // 站著休息：偶爾把重心換到另一邊，一隻後腳只用蹄尖點地
        float rest = Mathf.PerlinNoise(T * .07f, seed) * 2 - 1, idle = (1 - move) * (1 - grazeK); int lazy = rest > 0 ? 2 : 3; rest = Mathf.Clamp01((Mathf.Abs(rest) - .18f) * 6) * (1 - move); roll += rest * (lazy == 2 ? 1.6f : -1.6f);
        var at = body.at + Vector3.up * bob; var q = Quaternion.Euler(pitch, 0, roll); Set(body, at, q); Vector3 On(Vector3 p) => at + q * (p - body.at);
        var lq = q * Quaternion.Euler(move * airK * Mathf.Cos(w * (ph - .93f)) * -Mathf.Lerp(5, 9, run), move * (1 - airK) * Mathf.Sin(w * ph) * 2.2f, 0); Vector3 lp = loin != null ? On(loin.at) : Vector3.zero; Set(loin, lp, lq); Vector3 Aft(Vector3 p) => loin != null ? lp + lq * (p - loin.at) : On(p); var aq = loin != null ? lq : q;

        // 脖子：走路時跟著前腳點頭，跑起來往前伸
        float nod = move * Mathf.Lerp(Mathf.Cos(w * 2 * (ph - .12f)) * (gait == 0 ? 3.6f : 1.2f), Mathf.Cos(w * (ph - .62f)) * Mathf.Lerp(5, 8, run), airK), look = idle * (Mathf.PerlinNoise(T * .16f, 3 + seed) - .5f), dip = idle * (Mathf.PerlinNoise(T * .11f, 9 + seed) - .5f) * 14;
        float down = move * (gait == 0 ? 5 : 2) + run * 15 + nod + dip + grazeK * (neck2 != null ? 58 : 82), side = look * 50 + turn * 14; float half = neck2 != null ? .55f : 1;
        var np = On(neck.at); var nq = q * Quaternion.Euler(down * half - pitch * .7f, side * half * .6f, 0); Set(neck, np, nq); var hp = np + nq * (head.at - neck.at); var hq = nq;
        if (neck2 != null) { var p2 = np + nq * (neck2.at - neck.at); hq = nq * Quaternion.Euler(down * .45f + grazeK * 14, side * .4f, 0); Set(neck2, p2, hq); hp = p2 + hq * (head.at - neck2.at); }
        var ha = hq; hq = hq * Quaternion.Euler(-nod * .6f - run * 14 - dip * .5f + grazeK * (Mathf.Sin(T * 5) * 2.5f - 18), side * .5f, look * 8); Set(head, hp, hq);
        for (int i = 0; i < 2; i++) { var e = i == 0 ? earL : earR; if (e == null) continue; float f = Mathf.Pow(Mathf.PerlinNoise(T * .9f, i * 7 + seed), 3) * 60 * (1 - run); Set(e, hp + hq * (e.at - head.at), hq * Quaternion.Euler(-run * 50, (i == 0 ? -1 : 1) * f, 0)); }

        // 尾巴：一節跟著一節，跑起來揚起
        var tp = Aft(tail[0].at); var tq = aq;
        for (int i = 0; i < 3 && tail[i] != null; i++)
        {
            float d = i * .7f, sw = Mathf.Sin(T * 1.9f - d) * (idle * 9 + 3) * (.4f + Mathf.PerlinNoise(T * .3f, seed + 20) * 1.4f); if (i > 0) tp += tq * (tail[i].at - tail[i - 1].at);
            tq = tq * Quaternion.Euler((run * (i == 0 ? 44 : -8) + move * (i == 0 ? 6 : 0)) + Mathf.Sin(w * (ph * (airK > .5f ? 1 : 2)) - d - 1) * move * 5, sw - turn * 8, 0); Set(tail[i], tp, tq);
        }

        // 四條腿
        bool near = Camera.main && (Camera.main.transform.position - soundPos).sqrMagnitude < 900;
        for (int i = 0; i < 4; i++)
        {
            var g = leg[i]; float to = Order[gait][i]; g.off += Mathf.DeltaAngle(g.off * 360, to * 360) / 360 * k; float t = Mathf.Repeat(ph - g.off, 1), d = Mathf.Min(duty, .94f / stride), E = stride * d;
            if (step > 0 && t < step && s > .5f && (near || i % 3 == 0)) Sfx.Play("hoof", soundPos, (near ? .16f : .25f) + run * .3f);
            float z, y = 0, h; float mid = g.front ? .02f + .05f * run : .05f + .1f * run;
            if (t < d) { float u = t / d; z = Mathf.Lerp(E / 2, -E / 2, u); h = Mathf.SmoothStep(0, 26, (u - .72f) / .28f); }      // 踩著地：和地面一樣快往後退
            else
            {
                float u = (t - d) / (1 - d), m = -E / d * (1 - d) * .55f, u2 = u * u, u3 = u2 * u; z = (2 * u3 - 3 * u2 + 1) * -E / 2 + (u3 - 2 * u2 + u) * m + (3 * u2 - 2 * u3) * E / 2 + (u3 - u2) * m;
                y = lift * (g.front ? 1 : .78f) * Mathf.Sin(Mathf.PI * Mathf.Pow(u, .82f)); h = u < .28f ? Mathf.SmoothStep(26, 78, u / .28f) : Mathf.SmoothStep(78, -8, (u - .28f) / .6f); if (u > .88f) h = Mathf.Lerp(-8, 0, (u - .88f) / .12f);
            }
            z = (z + mid) * move; y *= move; h *= move; if (i == lazy && rest > 0) { h += rest * 34; z += rest * .06f; }
            // 蹄尖著地，球節繞著蹄尖抬起
            var toe = new Vector3(g.F.x, y, g.F.z + z); float hr = h * Mathf.Deg2Rad; var C = toe + Quaternion.AngleAxis(h, Vector3.right) * (g.C - g.F); C.x = g.C.x;
            var qb = g.front ? q : aq; var U = g.front ? On(g.U) : Aft(g.U); float a = Ang(C - U) - Ang(g.C - g.U), up = a * (g.front ? .34f : .5f) + y * (g.front ? .5f : 1.1f); var uq = qb * Swing(up); Set(g.up, U, uq);
            var A = U + uq * (g.A - g.U); float full = (g.l1 + g.l2) * .9985f; var D = C - A; float len = Mathf.Clamp(Len(D), Mathf.Abs(g.l1 - g.l2) + .05f, full), aim = Ang(D);
            float bend = Mathf.Acos(Mathf.Clamp((g.l1 * g.l1 + len * len - g.l2 * g.l2) / (2 * g.l1 * len), -1, 1)), a1 = aim + (g.front ? bend : -bend); var B = A + Dir(a1) * g.l1; C = A + Dir(aim) * len; float a2 = Ang(C - B), a3 = Ang(toe - C);
            A.x = U.x + (g.A.x - g.U.x); B.x = A.x + (g.B.x - g.A.x); C.x = B.x + (g.C.x - g.B.x); Set(g.a, A, Swing(a1 - g.r1)); Set(g.b, B, Swing(a2 - g.r2)); Set(g.c, C, Swing(a3 - g.r3));
        }
        return bob;
    }
    float airK, sink;
    /// <summary>測試用：一步幾秒、蹄尖在哪裡、是不是踩著地。</summary>
    public float Period => stride / Mathf.Max(.1f, Mathf.Abs(v));
    public bool Down(int i) => Mathf.Repeat(ph - leg[i].off, 1) < Mathf.Min(duty, .94f / stride) && move > .99f;
    public Vector3 Sole(int i) { var g = leg[i]; var b = g.c ?? g.b; return b.t.position + b.t.rotation * Quaternion.Inverse(root.rotation * b.rest) * (root.rotation * (g.F - b.at)); }
}
