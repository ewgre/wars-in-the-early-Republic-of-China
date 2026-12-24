using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>音效：先用程式算一套，再用 Resources/Sfx 裡的真實錄音（CC0，tools/make_sfx.py 剪的）換掉；缺哪個就用算的。
/// 槍聲分三層：自己開的槍永遠清楚；附近別人的槍小聲一點；遠處的換成悶悶的「啪」，同時響的數量有上限，
/// 其他的合成一層低音量的背景交火聲。這樣大會戰聽得出來很激烈，但不會幾十聲疊在一起刺耳。</summary>
public static class Sfx
{
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); static readonly Dictionary<string, float> last = new Dictionary<string, float>();
    public const int SR = 22050;

    static void Make(string n, float len, Func<float, float> f)
    {
        var d = new float[(int)(len * SR)];
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1, 1);
        var c = AudioClip.Create(n, d.Length, 1, SR, false);
        c.SetData(d, 0);
        clips[n] = c;
    }

    const int Kinds = 3;      // 每種槍聲做幾個不同的版本，連著聽才不會像機器
    public static void Init()
    {
        clips.Clear(); last.Clear(); Load();
        var r = new System.Random(5);
        Func<float> N = () => (float)r.NextDouble() * 2 - 1;
        float lp = 0;
        // 一聲槍響＝極短的爆裂、中頻的「砰」、低頻的餘音；開頭留 1 毫秒爬升，才不會有「喀」的雜音
        void Gun(string n, float len, float crack, float body, float bodyLp, float bodyFade, float tail, float tailFade, float gain)
        {
            float b = 0, b2 = 0, l = 0, was = 0;
            Make(n, len, t => { float x = N(), hi = x - was; was = x; b += (x - b) * bodyLp; b2 += (b - b2) * bodyLp; l += (x - l) * .035f; float y = hi * crack * Mathf.Exp(-t * 260) + b2 * body * Mathf.Exp(-t * bodyFade) + l * tail * Mathf.Exp(-t * tailFade); return (float)Math.Tanh(y) * gain * Mathf.Min(1, t * 1000) * Mathf.Min(1, (len - t) * 12); });
        }
        for (int k = 0; k < Kinds; k++)
        {
            float v = 1 + (k - 1) * .13f;
            Gun("rifle" + k, .6f, .5f, 3.2f, .34f * v, 24 / v, 4.5f, 6.5f, .78f); Gun("pistol" + k, .34f, .4f, 2.4f, .42f * v, 34 / v, 2, 13, .62f);
            Gun("far" + k, .75f, 0, 5.5f, .11f * v, 19 / v, 5, 5.5f, .6f);
        }
        // 背景交火：四秒一圈，隨機的遠處悶響，頭尾接得起來
        {
            const float L = 4; int n = (int)(L * SR); var d = new float[n]; for (int s = 0; s < 34; s++) { int at = r.Next(n); float g = .12f + (float)r.NextDouble() * .3f, k = .06f + (float)r.NextDouble() * .05f, a = 0, b = 0; for (int i = 0; i < SR / 3; i++) { a += (N() - a) * k; b += (a - b) * k; float t = i / (float)SR; d[(at + i) % n] += b * g * 7 * Mathf.Exp(-t * 15) * Mathf.Min(1, t * 400); } }
            int q = 0; Make("war", L, t => (float)Math.Tanh(d[q++]));
        }
        Make("flame", .3f, t => { lp = Mathf.Lerp(lp, N(), .3f); return lp * Mathf.Sin(t / .3f * Mathf.PI) * .8f; });
        Make("boom", 1.6f, t => { lp = Mathf.Lerp(lp, N(), .06f); return lp * Mathf.Exp(-t * 2.6f) * 5; });
        Make("swing", .25f, t => { lp = Mathf.Lerp(lp, N(), .25f); return lp * Mathf.Sin(t / .25f * Mathf.PI) * .5f; });
        Make("clang", .5f, t => (Mathf.Sin(t * 13800) + Mathf.Sin(t * 20900) * .7f + Mathf.Sin(t * 8700) * .5f) * Mathf.Exp(-t * 11) * .3f);
        Make("hit", .2f, t => { lp = Mathf.Lerp(lp, N(), .12f); return (lp * 2 + Mathf.Sin(t * 500) * .4f) * Mathf.Exp(-t * 24); });
        { float a = 0, b = 0, was = 0; Make("slash", .26f, t => { float x = N(), hi = x - was; was = x; a += (x - a) * .38f; b += (a - b) * .1f; return (float)Math.Tanh(hi * .5f * Mathf.Exp(-t * 70) + a * 1.5f * Mathf.Exp(-t * 30) + b * 5 * Mathf.Exp(-t * 17)) * .8f * Mathf.Min(1, t * 900); }); }
        { float a = 0; Make("thud", .34f, t => { a += (N() - a) * .05f; return (float)Math.Tanh(Mathf.Sin(t * 2 * Mathf.PI * (52 + 60 * Mathf.Exp(-t * 26))) * 1.3f * Mathf.Exp(-t * 11) + a * 4 * Mathf.Exp(-t * 16)) * .8f * Mathf.Min(1, t * 700); }); }
        Make("parry", .7f, t => (Mathf.Sin(t * 15200) + Mathf.Sin(t * 22800) * .5f + Mathf.Sin(t * 9900) * .7f) * Mathf.Exp(-t * 7) * .24f + N() * Mathf.Exp(-t * 90) * .35f);
        Make("hoof", .12f, t => { lp = Mathf.Lerp(lp, N(), .16f); return (lp * 1.5f + Mathf.Sin(t * 620) * .5f) * Mathf.Exp(-t * 45) * .7f; });
        Make("step", .09f, t => { lp = Mathf.Lerp(lp, N(), .2f); return lp * Mathf.Exp(-t * 45) * .6f; });
        Make("coin", .4f, t => (Mathf.Sin(t * 15700) + Mathf.Sin(t * 23500 + 1) * .6f) * Mathf.Exp(-(t % .13f) * 26) * .25f);
        Make("whistle", .9f, t => Mathf.Sin(t * 15400 + Mathf.Sin(t * 150) * 3) * Mathf.Min(1, (.9f - t) * 6) * .22f);
        Make("whistle", .75f, t => Mathf.Sin(6.2832f * (t < .28f ? 1500 * t + 1900 * t * t : 420 + 149 + 2560 * (t - .28f) - 900 * (t - .28f) * (t - .28f))) * Mathf.Min(1, t * 30) * Mathf.Min(1, (.75f - t) * 9) * (t > .25f && t < .31f ? .15f : 1) * .3f);
        Make("horn", .6f, t => (Mathf.Sin(t * 2300) + Mathf.Sin(t * 2900) * .7f + Mathf.Sin(t * 4600) * .4f) * Mathf.Min(1, (.6f - t) * 12) * .25f);
        Make("gong", 2.2f, t => (Mathf.Sin(t * 900) + Mathf.Sin(t * 1370) * .6f + Mathf.Sin(t * 2110) * .4f) * Mathf.Exp(-t * 2.2f) * .35f);
        Make("engine", 1f, t => (Mathf.Sin(t * Mathf.PI * 2 * 40) + Mathf.Sin(t * Mathf.PI * 2 * 80) * .6f + Mathf.Sin(t * Mathf.PI * 2 * 20) * .7f) * .22f);
        Recorded();
    }

    /// <summary>同一種聲音有好幾段錄音，播的時候隨機挑一段。</summary>
    static readonly Dictionary<string, List<AudioClip>> takes = new Dictionary<string, List<AudioClip>>();
    static void Recorded()
    {
        takes.Clear(); foreach (var c in Resources.LoadAll<AudioClip>("Sfx").OrderBy(c => c.name)) { string n = c.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (n == "rifle" || n == "pistol" || n == "far") { clips[c.name] = c; continue; } if (!takes.TryGetValue(n, out var l)) { takes[n] = l = new List<AudioClip>(); clips[n] = c; } l.Add(c); }
        foreach (var n in new[] { "war", "engine" }) { var b = Resources.Load<TextAsset>("Sfx/" + n); if (!b) continue; var s = b.bytes; int k = 0; Make(n, s.Length / 2 / (float)SR, t => { int i = Mathf.Min(k++ * 2, s.Length - 2); return (short)(s[i] | s[i + 1] << 8) / 32768f; }); }
    }
    static AudioClip Take(string n) => takes.TryGetValue(n, out var l) ? l[UnityEngine.Random.Range(0, l.Count)] : clips[n];

    public static AudioClip Get(string n) => clips[n];

    // ------------------------------------------------------------ 音量設定
    public static float all = 1, guns = .75f;
    static void Load() { if (!AutoTest.Running) { all = PlayerPrefs.GetFloat("vol", 1); guns = PlayerPrefs.GetFloat("volguns", .75f); } AudioListener.volume = all; }
    public static void Set(float a, float g) { all = Mathf.Clamp01(a); guns = Mathf.Clamp01(g); AudioListener.volume = all; if (AutoTest.Running) return; PlayerPrefs.SetFloat("vol", all); PlayerPrefs.SetFloat("volguns", guns); PlayerPrefs.Save(); }
    static float was = 1;
    public static void Menu()
    {
        Action back = () => { if (Game.I.title) Game.I.Title(); else Game.I.PauseMenu(); };
        void To(float a, float g, bool shot = false) { Set(Mathf.Round(a * 10) / 10, Mathf.Round(g * 10) / 10); Play(shot ? "rifle" : "coin", Player.I.transform.position, 1, true); Menu(); }
        HUD.Menu("聲音", $"總音量　{all * 100:0}%　　槍聲與爆炸　{guns * 100:0}%\n遠處的槍聲會自動變小、變悶；你自己開的槍永遠聽得清楚。", ("聲音大一點", () => To(all + .1f, guns)), ("聲音小一點", () => To(all - .1f, guns)), (all > 0 ? "關閉聲音" : "打開聲音", () => { if (all > 0) { was = all; To(0, guns); } else To(was, guns); }), ("槍聲大一點", () => To(all, guns + .1f, true)), ("槍聲小一點", () => To(all, guns - .1f, true)), ("返回", back)); HUD.back = back;
    }

    // ------------------------------------------------------------ 播放
    /// <summary>heat：最近一秒左右大約開了幾槍；room：現在還能再響幾聲別人的槍。</summary>
    public static float heat; static float room = Cap, at; const float Cap = 4, Refill = 8; static AudioSource bed;
    static void Cool(float now) { float dt = Mathf.Clamp(now - at, 0, 5); at = now; heat *= Mathf.Exp(-dt / 1.2f); room = Mathf.Min(Cap, room + dt * Refill); }

    /// <summary>決定這一槍要用哪個聲音、多大聲；回傳 null 就是不單獨播，算進背景交火聲。測試也用這個算。</summary>
    public static string Pick(string n, float dist, bool mine, float now, out float vol, out float near)
    {
        Cool(now); near = 6; int k = UnityEngine.Random.Range(0, Kinds); if (mine) { vol = .8f; return n + k; }
        heat++; float crowd = 1 / Mathf.Sqrt(1 + heat / 5); vol = 0; bool close = dist < 28;
        if (room < (close ? -2 : 1)) return null; room--;      // 近的優先，遠的讓位
        if (close) { vol = .5f * Mathf.Max(crowd, .45f); return n + k; } near = 16; vol = .42f * crowd; return "far" + k;
    }
    /// <summary>背景交火聲該多大聲。</summary>
    public static float Bed => Mathf.Clamp01((heat - 5) / 30) * .16f;

    /// <summary>每一格更新背景交火聲；暫停時收掉。</summary>
    public static void Tick(GameObject host)
    {
        if (!clips.ContainsKey("war")) return; Cool(Time.time); if (!bed) { bed = host.AddComponent<AudioSource>(); bed.clip = clips["war"]; bed.loop = true; bed.spatialBlend = 0; bed.volume = 0; bed.playOnAwake = false; }
        float want = HUD.Modal ? 0 : Bed * guns; bed.volume = Mathf.MoveTowards(bed.volume, want, Time.unscaledDeltaTime * .15f); if (bed.volume > .001f) { if (!bed.isPlaying) bed.Play(); } else if (bed.isPlaying) bed.Stop();
    }

    /// <summary>拍片時記下哪一刻響了什麼。</summary>
    public static Action<string, Vector3, float> Heard;
    public static void Play(string n, Vector3 p, float vol = 1, bool mine = false)
    {
        if (!clips.ContainsKey(n + (n == "rifle" || n == "pistol" ? "0" : ""))) return; Heard?.Invoke(n, p, vol); var cam = Camera.main; if (!cam) return; float d = (cam.transform.position - p).magnitude, near = 6; if (d > 160) return;
        if (n == "rifle" || n == "pistol") { n = Pick(n, d, mine, Time.time, out float v, out near); if (n == null) return; vol *= v * guns; }
        else
        {
            float gap = n == "boom" ? .12f : .035f; if (last.TryGetValue(n, out float t) && Time.unscaledTime - t < gap && Time.unscaledTime >= t) return; last[n] = Time.unscaledTime;      // 同一瞬間一樣的聲音只播一次
            if (n == "boom") { vol *= guns * (d > 40 ? .7f : .9f); heat += 2; } else if (n == "flame") vol *= guns;
        }
        var go = new GameObject("Sfx");
        go.transform.position = p;
        var s = go.AddComponent<AudioSource>();
        var clip = s.clip = Take(n); s.volume = vol; s.pitch = UnityEngine.Random.Range(.93f, 1.08f);
        s.spatialBlend = mine ? .3f : 1; s.minDistance = near; s.maxDistance = 160; s.rolloffMode = AudioRolloffMode.Logarithmic; s.priority = mine ? 40 : 128;
        s.Play();
        UnityEngine.Object.Destroy(go, clip.length / .9f + .1f);
    }
}
