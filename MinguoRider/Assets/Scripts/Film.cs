#if !UNITY_WEBGL && !UNITY_ANDROID
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>拍宣傳片：MinguoRider.exe -film -out 資料夾 -shots abc -w 1080 -h 1920 -ss 1.5 -ffmpeg 路徑。
/// 時間一格一格走，算圖再慢，拍出來也是順的。每個鏡頭一支影片，另外記下每個音效發生在第幾秒，配音時用。</summary>
[DefaultExecutionOrder(10000)]
public partial class Film : MonoBehaviour
{
    string dir = ".", shots = "abcdefghi", ff = "ffmpeg"; int w = 1080, h = 1920, fps = 60; float ss = 1; bool Tall => h > w;
    Player P => Player.I; Game G => Game.I; Camera cam; RenderTexture rt; Action<float> view; float at; bool rolling; readonly List<string> heard = new List<string>(), log = new List<string>();
    static string Arg(string n, string or) { var a = Web.Args; int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : or; }

    void Awake()
    {
        AutoTest.Running = true; AutoTest.Part = "film"; Application.runInBackground = true; QualitySettings.vSyncCount = 0; dir = Arg("-out", dir); shots = Arg("-shots", shots); ff = Arg("-ffmpeg", ff); w = int.Parse(Arg("-w", "1080")); h = int.Parse(Arg("-h", "1920")); fps = int.Parse(Arg("-fps", "60")); ss = float.Parse(Arg("-ss", "1"), System.Globalization.CultureInfo.InvariantCulture);
        Sfx.Heard = (n, p, v) => { if (rolling) heard.Add(FormattableString.Invariant($"{at:0.000},{n},{v:0.00},{Vector3.Distance(cam.transform.position, p):0.0}")); }; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) log.Add("ERROR " + m + " | " + st.Split('\n').FirstOrDefault()); };
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(1); Directory.CreateDirectory(dir); ui = Web.Args.Contains("-ui"); hud = FindFirstObjectByType<HUD>(); hud.enabled = ui; cam = Camera.main; rt = new RenderTexture(Mathf.RoundToInt(w * ss) / 2 * 2, Mathf.RoundToInt(h * ss) / 2 * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create(); if (!ui) cam.targetTexture = rt;
        QualitySettings.lodBias = 4; Time.captureFramerate = fps;
        foreach (var n in Arg("-list", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { Random.InitState(n.GetHashCode() & 0xffff); var st = new Stack<IEnumerator>(); st.Push(Ep(n)); while (st.Count > 0) { bool on; try { on = st.Peek().MoveNext(); } catch (Exception x) { log.Add($"CRASH {n} {x}"); break; } if (!on) { st.Pop(); continue; } if (st.Peek().Current is IEnumerator inner) st.Push(inner); else yield return st.Peek().Current; } Clean(); yield return Wait(.5f); }
        if (Arg("-list", "") == "") foreach (char c in shots)
        {
            Random.InitState(1911 + c); var e = Shot(c); while (true) { try { if (!e.MoveNext()) break; } catch (Exception x) { log.Add($"CRASH {c} {x}"); break; } yield return e.Current; }
            Clean(); yield return Wait(.5f);
        }
        log.Add("DONE"); File.WriteAllLines(Path.Combine(dir, "film.txt"), log); Application.Quit();
    }

    void Clean()
    {
        view = null; Time.timeScale = 1; G.battle = null; P.testRide = P.testWalk = false; P.testDrive = null; if (P.horse) P.Dismount(false); if (P.car) P.ExitVehicle(); if (P.boat) { P.boat.auto = false; P.boat.Leave(World.Sites[0].Pos); }
        foreach (var n in G.party.ToArray()) if (n) Destroy(n.gameObject); G.party.Clear(); foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject); foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject); Hide(false); World.Hour = 10;
    }
    void Hide(bool on) { foreach (var r in P.GetComponentsInChildren<Renderer>(true)) r.enabled = !on; }

    static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
    void LateUpdate() { Calm(); P.maxHp = P.hp = 1e6f; if (view != null) view(at); }
    /// <summary>直的畫面左右比較窄，視角要放大一點。</summary>
    void Look(Vector3 from, Vector3 to, float fov, float roll = 0, float wide = 1.28f) { cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(to - from) * Quaternion.Euler(0, 0, roll); cam.fieldOfView = Tall ? fov * wide : fov; }
    static float S(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }
    static Vector3 Up(float y) => Vector3.up * y;
    static Vector3 G0(Vector3 p, float up = 0) { p.y = World.Ground(p + Up(3)) + up; return p; }

    /// <summary>開拍：先空轉讓陰影和反鋸齒穩定，再錄 sec 秒。</summary>
    IEnumerator Roll(string n, float sec, Action<float> v, float slow = 1)
    {
        view = v; at = 0; Time.timeScale = .001f; for (int i = 0; i < 12; i++) yield return null; Time.timeScale = slow; heard.Clear(); rolling = true; log.Add($"INFO {n} {Actor.All.Count(a => !a.dead)} 人");
        var psi = new ProcessStartInfo(ff, $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {W}x{Hh} -r {fps} -i - -vf \"vflip,scale={w}:{h}:flags=lanczos,format=yuv420p\" -c:v libx264 -preset fast -crf 12 -color_primaries bt709 -color_trc bt709 -colorspace bt709 \"{Path.Combine(dir, n + ".mp4")}\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
        var p = Process.Start(psi); var o = p.StandardInput.BaseStream; var tx = new Texture2D(W, Hh, TextureFormat.RGBA32, false); var end = new WaitForEndOfFrame();
        for (int i = 0; i < sec * fps; i++) { at = i / (float)fps; yield return end; RenderTexture.active = ui ? null : rt; tx.ReadPixels(new Rect(0, 0, W, Hh), 0, 0, false); RenderTexture.active = null; var raw = tx.GetRawTextureData(); for (int q = 0; q < raw.Length; q += 1 << 20) o.Write(raw, q, Mathf.Min(1 << 20, raw.Length - q)); }
        o.Close(); p.WaitForExit(); rolling = false; Destroy(tx); File.WriteAllLines(Path.Combine(dir, n + ".csv"), heard); view = null; Time.timeScale = 1;
    }

    int W => ui ? Screen.width / 2 * 2 : rt.width; int Hh => ui ? Screen.height / 2 * 2 : rt.height;
    IEnumerator Shot(char c) => c == 'a' ? Charge() : c == 'b' ? City() : c == 'c' ? Ride() : c == 'd' ? Drive() : c == 'e' ? Wall() : c == 'f' ? Siege() : c == 'g' ? Tanks() : c == 'h' ? Sea() : c == 'i' ? Hero() : c == 'k' ? Enlist() : c == 'l' ? Conquer() : c == 'm' ? Chart() : c == 'n' ? Chase() : c == 'o' ? Blade() : c == 'p' ? Horses() : c == 'q' ? Volley() : c == 'r' ? Grow() : c == 's' ? KeyArt() : Play();

    static Vector3 Side(Vector3 d) => Vector3.Cross(Vector3.up, d).normalized;
    IEnumerator Fight(Fac a, Fac b, int size, Vector3 at, float gap)
    {
        Game.SetWarPublic(a, b); G.StartBattle(a, b, null, size); var g = G.battle; g.asked = true; g.pos = at; g.dir = Vector3.forward; g.shell = 999; Hide(true); P.Teleport(at + Side(g.dir) * 70); for (float t = 0; t < 14 && (g.ua.Count < 100 || g.ub.Count < 100); t += Time.deltaTime) { g.muster = 9; yield return null; }
        var ua = g.ua.Where(n => n && !n.dead).ToList(); var ub = g.ub.Where(n => n && !n.dead).ToList(); for (int k = 0; k < 2; k++) { var l = k == 0 ? ua : ub; float s = k == 0 ? 1 : -1; for (int i = 0; i < l.Count; i++) { l[i].JumpTo(World.At(at.x + (i % 22 - 10.5f) * 1.9f + Random.Range(-.6f, .6f), at.z + s * (gap / 2 + i / 22 * 3f + Random.Range(-.9f, .9f)))); l[i].transform.rotation = Quaternion.LookRotation(Vector3.back * s); } }
        yield return Wait(.3f);
    }

    /// <summary>兩軍對衝：鏡頭貼地跟著前排跑，再拉高看到整個戰場。</summary>
    IEnumerator Charge()
    {
        World.Hour = 16.6f; var o = AutoTest.Wild(); yield return Fight(Fac.Zhi, Fac.Feng, 3, o, 74); var g = G.battle; foreach (var n in g.ua) if (n && n.w != null && n.w.ranged && Random.value < .75f) n.Equip(Weapon.All[0]); g.muster = 0; for (float t = 0; t < 1.6f; t += Time.deltaTime) { Rush(g); yield return null; }
        float bang = 1.1f; yield return Roll("a_charge", 8.5f, t =>
        {
            Rush(g); var front = g.ua.Where(n => n && !n.dead).Select(n => n.transform.position).DefaultIfEmpty(o).OrderBy(p => p.z).Take(12).ToList(); float fz = front.Average(p => p.z); if (t < .02f) z0 = fz; z0 = Mathf.Lerp(z0, fz, .06f); float up = S(3.6f, 7.2f, t);
            var from = World.At(o.x + Mathf.Lerp(5.5f, 13, up), z0 - Mathf.Lerp(5.5f, -11, up)); from.y += Mathf.Lerp(.95f, 9.5f, up); var to = World.At(o.x + Mathf.Lerp(-1.5f, -3, up), z0 + Mathf.Lerp(3.5f, -14, up)) + Up(Mathf.Lerp(1.2f, 0, up)); Look(from, to, Mathf.Lerp(44, 52, up));
            if (t > bang) { bang += Random.Range(.35f, .8f); Bang(G0(new Vector3(o.x + Random.Range(-20f, 20f), 0, z0 - Random.Range(8f, 34f)), .3f), 4, 45); }
        });
    }
    /// <summary>電影感的爆炸：火球、往上噴的土柱、慢慢散開的黑煙，再加一閃的光。</summary>
    void Bang(Vector3 p, float r, float dmg)
    {
        Sfx.Play("boom", p, .9f); foreach (var a in Actor.All.ToArray()) if (!a.dead && a != P) { float q = Vector3.Distance(a.transform.position + Up(.8f), p); if (q < r) a.Damage(dmg * Mathf.Clamp01(1.15f - q / r), null, a.Chest, (a.transform.position - p).normalized + Up(1)); }
        Art.Puff(p + Up(.8f), new Color(1, .68f, .3f, .85f), 20, 1.7f, 7, .5f); Art.Puff(p + Up(.6f), new Color(1, .9f, .66f, 1), 18, 1.3f, 9, .32f);
        for (int i = 0; i < 6; i++) { Art.Puff(p + Up(i * .9f), new Color(.30f, .23f, .16f, .9f), 7, .9f + i * .12f, 4.5f, 1.3f); Art.Puff(p + Up(1 + i * 1.1f) + Random.insideUnitSphere * .8f, new Color(.13f, .12f, .11f, .55f), 4, 1.8f + i * .25f, 1.8f, 2.6f); }
        var l = new GameObject("Flash").AddComponent<Light>(); l.transform.position = p + Up(2); l.color = new Color(1, .62f, .28f); l.range = 26; l.intensity = 7; Destroy(l.gameObject, .13f);
    }
    /// <summary>不要騎兵，也清掉沒人騎的馬。</summary>
    static void OnFoot() { foreach (var n in Actor.All.OfType<Npc>().Where(n => n.Mounted && n.site == null).ToArray()) Destroy(n.gameObject); foreach (var h in Horse.All.Where(h => h != Player.I.horse).ToArray()) Destroy(h.gameObject); }
    float z0;
    static void Rush(Battle g) { foreach (var n in g.ua) if (n && !n.dead) n.speedMul = 1.5f; foreach (var n in g.ub) if (n && !n.dead) n.speedMul = 1.25f; }

    /// <summary>飛進城門、沿著大街到城中心，再升起來看全城。</summary>
    IEnumerator City()
    {
        World.Hour = 9.2f; var s = Game.SiteOf("北京"); float half = s.half; Hide(true); P.Teleport(World.At(s.c.x + 6, s.c.y + half * .45f)); G.Load(s, true); while (s.filling) yield return null; yield return Wait(3);
        Vector3 A(float x, float z, float y) { var q = World.At(s.c.x + x, s.c.y + z); q.y = s.Pos.y + y; return q; }
        yield return Roll("b_city", 8, t => { float k = S(-1.2f, 6.2f, t), up = S(3.2f, 8f, t); float z = Mathf.Lerp(half + 26, 26, k); Look(A(Mathf.Lerp(0, 16, up), z + up * 8, Mathf.Lerp(2.5f, 34, up)), A(Mathf.Lerp(0, -12, up), z - Mathf.Lerp(30, 58, up), Mathf.Lerp(3.4f, 0, up)), Mathf.Lerp(58, 56, up)); });
    }

    /// <summary>騎馬帶騎兵穿過原野，夕陽側拍。</summary>
    IEnumerator Ride()
    {
        World.Hour = 17.1f; var o = AutoTest.Wild(); P.Teleport(o + Vector3.back * 60); yield return Wait(.3f); var h = Horse.Make(P.transform.position + Vector3.right, 0, true); yield return null; P.Ride(h); for (int i = 0; i < 16; i++) { var n = G.Recruit(Fac.Feng, 1); n.JumpTo(P.transform.position + new Vector3((i % 4 - 1.5f) * 3.2f + Random.Range(-.6f, .6f), 0, -5 - i / 4 * 4.2f + Random.Range(-.8f, .8f))); n.speedMul = 2.6f; }
        G.Command(7, Game.Follow); P.TestLook(0, 8); P.testRide = true; yield return Wait(1.1f); { int i = 0; foreach (var n in G.party) { n.JumpTo(h.transform.position + new Vector3((i % 4 - 1.5f) * 3 + .8f, 0, -4 - i / 4 * 4)); i++; } }
        yield return Roll("c_ride", 6, t => { var p = h.transform.position; var f = h.transform.forward; var r = Side(f); float a = Mathf.Lerp(0, 1, S(0, 6, t)); var from = p + r * Mathf.Lerp(-4.4f, -6.8f, a) + f * Mathf.Lerp(5.5f, 6.5f, a); from.y = World.H(from.x, from.z) + Mathf.Lerp(.8f, 2.4f, a); Look(from, p + Up(1.5f) - f * Mathf.Lerp(.6f, 1.8f, a), Mathf.Lerp(40, 50, a), Mathf.Sin(t * 7) * .25f); });
    }

    /// <summary>開車在公路上狂飆。</summary>
    IEnumerator Drive()
    {
        World.Hour = 8.2f; var rt0 = Vehicle.Route(AutoTest.Straight(out int e0)); int i0 = Mathf.Max(1, e0 - 6); Vector3 At(int i) => World.At(rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].x, rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].y); var d = (At(i0 + 1) - At(i0)).normalized; P.Teleport(At(i0) + Side(d) * 9); yield return Wait(1); var car = Vehicle.Make("Car", At(i0) + Up(.3f), Quaternion.LookRotation(d).eulerAngles.y, false); yield return Wait(.6f); P.EnterVehicle(car); int leg = i0;
        void Steer() { var p = car.transform.position; while (leg < rt0.Length - 2 && Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(At(leg).x, 0, At(leg).z)) < 13) leg++; var to = At(leg) - p; to.y = 0; var f = car.transform.forward; f.y = 0; P.testDrive = new Vector2(1, Mathf.Clamp(Vector3.SignedAngle(f, to, Vector3.up) / 22, -1, 1)); }
        for (float t = 0; t < 1.6f; t += Time.deltaTime) { Steer(); yield return null; }
        yield return Roll("d_car", 6, t => { Steer(); var p = car.transform.position; var f = car.transform.forward; f.y = 0; f.Normalize(); var r = Side(f); float a = S(0, 5.5f, t) * 205 - 20; var off = Quaternion.AngleAxis(a, Vector3.up) * f; var from = p + off * Mathf.Lerp(6.4f, 8.5f, S(0, 6, t)); from.y = Mathf.Max(World.H(from.x, from.z) + .55f, p.y + Mathf.Lerp(.65f, 2.6f, S(1.5f, 6, t))); Look(from, p + Up(.95f), 46, Mathf.Sin(t * 9) * .3f); });
    }

    /// <summary>沿著長城飛。</summary>
    IEnumerator Wall()
    {
        World.Hour = 6.9f; int m = World.WallTop.Count / 4; Vector3 T(float i) { int k = Mathf.Clamp((int)i, 0, World.WallTop.Count - 2); return Vector3.Lerp(World.WallTop[k], World.WallTop[k + 1], i - k); } Vector3 Sm(float i) { var v = Vector3.zero; for (int k = -6; k <= 6; k++) v += T(i + k); return v / 13; }
        Hide(true); P.Teleport(T(m + 25) + Side(T(m + 26) - T(m + 25)) * 14); yield return Wait(2); yield return Roll("e_wall", 6, t => { float i = m + t * 7.5f; var p = Sm(i); var f = (Sm(i + 9) - Sm(i)).normalized; var r = Side(f); Look(p + r * Mathf.Lerp(10, 13, S(0, 6, t)) + Up(Mathf.Lerp(7, 11, S(0, 6, t))), Sm(i + 17) + Up(1), 52); });
    }

    /// <summary>攻城：跟著部隊衝向城門，炸開城門。</summary>
    IEnumerator Siege()
    {
        World.Hour = 16.9f; var s = Game.SiteOf("瀋陽"); G.StartBattle(Fac.Jin, Fac.Feng, s); var g = G.battle; g.asked = true; Hide(true); P.Teleport(s.Pos + g.dir * (s.half + 50)); while (!g.live) yield return null; yield return Wait(1.5f); G.TakeSide(0); var d = g.dir; var r = Side(d); var gate = G.MainGate; var gp = gate.transform.position;
        for (int i = 0; i < 46; i++) { var n = G.Soldier(Fac.Jin, World.At(gp.x, gp.z) + d * 40, null); g.ua.Add(n); } g.muster = 0; int j = 0; foreach (var n in g.ua.Where(n => n && !n.dead)) { var q = gp + d * (17 + j / 11 * 3.4f + Random.Range(-1f, 1f)) + r * ((j % 11 - 5) * 2.1f + Random.Range(-.5f, .5f)); n.JumpTo(World.At(q.x, q.z)); n.ally = true; n.maxHp = n.hp = 420; n.speedMul = 1.25f; j++; } yield return Wait(.8f); float bang = .5f; bool open = false;
        yield return Roll("f_siege", 8, t =>
        {
            float k = S(0, 7.5f, t); var from = gp + d * Mathf.Lerp(33, 13.5f, k) + r * Mathf.Lerp(7, 1.5f, k); from.y = World.H(from.x, from.z) + Mathf.Lerp(1.5f, 2.6f, k); Look(from, gp + Up(Mathf.Lerp(4.6f, 3.4f, k)), Mathf.Lerp(50, 56, k), Mathf.Sin(t * 8) * .2f);
            if (t > bang) { bang += Random.Range(.4f, .75f); var q = gp + d * Random.Range(4f, 20f) + r * (Random.value < .5f ? -1 : 1) * Random.Range(5f, 15f); Bang(G0(q, .3f), 3, 30); }
            if (!open && t > 4.6f) { open = true; for (int i = 0; i < 4; i++) Bang(gp + d * 1.3f + r * (i * 1.6f - 2.4f) + Up(1.2f + i % 2), 2, 5); gate.Hit(1e7f, gp + Up(2)); }
        });
    }

    /// <summary>戰車從煙塵裡開過來。</summary>
    IEnumerator Tanks()
    {
        World.Hour = 7.4f; G.day = 190; var o = AutoTest.Wild(); yield return Fight(Fac.Japan, Fac.Nra, 2, o, 90); OnFoot(); var g = G.battle; g.muster = 0; foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject); yield return null; var tk = new List<Vehicle>(); for (int i = 0; i < 4; i++) tk.Add(Vehicle.Panzer(World.At(o.x + (i - 1.5f) * 11, o.z + 34 + Mathf.Abs(i - 1.5f) * 5), 180, true)); yield return Wait(2.4f); float bang = .3f; var lead = tk[1]; Vector3 lp = lead.transform.position;
        yield return Roll("g_tank", 6.5f, t => { if (lead) lp = Vector3.Lerp(lp, lead.transform.position, .1f); var from = lp + new Vector3(Mathf.Lerp(-6.5f, 5.5f, S(0, 6.5f, t)), 0, Mathf.Lerp(-14, -9, S(0, 6.5f, t))); from.y = World.H(from.x, from.z) + Mathf.Lerp(.6f, 1.6f, S(0, 6, t)); Look(from, lp + Up(1.5f) + Vector3.right * 1.5f, 44, Mathf.Sin(t * 11) * .35f, 1.08f); if (t > bang) { bang += Random.Range(.4f, .8f); Bang(G0(new Vector3(lp.x + (Random.value < .5f ? -1 : 1) * Random.Range(7f, 19f), 0, lp.z + Random.Range(-3f, 16f)), .3f), 3, 20); } });
    }

    /// <summary>帆船出海。</summary>
    IEnumerator Sea()
    {
        World.Hour = 17.15f; Vector2 q = Vector2.zero; float best = -1e9f; for (float x = 900; x < 1900; x += 25) for (float z = -900; z < 400; z += 25) { float v = -Mathf.Abs(World.Shore(x, z) + 75); if (v > best) { best = v; q = new Vector2(x, z); } } var b = Boat.Make(q, 0, World.Sites[0]); yield return null; for (int i = 0; i < 12; i++) G.Recruit(Fac.Yue); G.Board(b); b.auto = true; Hide(false); for (float t = 0; t < 4; t += Time.deltaTime) { b.Steer(1, 0, true); yield return null; }
        yield return Roll("h_sea", 5, t => { b.Steer(1, 0, true); var p = b.transform.position; p.y = World.Water; var f = b.transform.forward; f.y = 0; f.Normalize(); var a = Quaternion.AngleAxis(Mathf.Lerp(35, 100, S(0, 5, t)), Vector3.up) * f; Look(p + a * Mathf.Lerp(25, 31, S(0, 5, t)) + Up(Mathf.Lerp(2, 6, S(0, 5, t))), p + Up(5), 50); });
    }

    /// <summary>結尾：主角騎馬站在大軍前面，鏡頭繞過去。</summary>
    IEnumerator Hero()
    {
        World.Hour = 17.05f; var o = AutoTest.Wild(); P.Teleport(o); yield return Wait(.3f); G.skill[2] = 30; var fs = new[] { Fac.Zhi, Fac.Feng, Fac.Jin, Fac.Gui, Fac.Yue }; for (int i = 0; i < 130; i++) { var n = G.Recruit(fs[i % 26 / 6 % 5], 0); n.enabled = true; } yield return null; foreach (var n in G.party.Where(n => n.Mounted).ToArray()) { G.party.Remove(n); Destroy(n.gameObject); } yield return null; OnFoot(); yield return Wait(.5f); int j = 0; foreach (var n in G.party.ToArray()) { var q = World.At(o.x + (j % 26 - 12.5f) * 1.45f, o.z - 7 - j / 26 * 2.2f); n.JumpTo(q); n.enabled = false; n.transform.position = q; n.transform.rotation = Quaternion.identity; j++; }
        var h = Horse.Make(o + Vector3.right, 0, true); yield return null; P.Ride(h); P.TestLook(0, 5); for (int i = 0; i < 3; i++) { var fl = SquadFlag.Make(i); fl.Plant(World.At(o.x + (i - 1) * 9, o.z - 4.5f)); } yield return Wait(1.5f); h.transform.rotation = Quaternion.identity;
        yield return Roll("i_hero", 7, t => { float k = S(-1, 7, t); var from = o + Quaternion.Euler(0, Mathf.Lerp(-38, 14, k), 0) * Vector3.forward * Mathf.Lerp(4.4f, 7.5f, k); from.y = World.H(from.x, from.z) + Mathf.Lerp(.9f, 1.5f, k); Look(from, h.transform.position + Up(2.1f), Mathf.Lerp(40, 46, k), 0, 1.12f); });
    }

    /// <summary>招兵：主角站在村口，新兵一批批跑來排成隊。</summary>
    IEnumerator Enlist()
    {
        World.Hour = 9.4f; var v = World.Sites.Where(s => s.kind == SiteKind.Village).OrderBy(s => (s.Pos - World.Sites[0].Pos).sqrMagnitude).First(); P.Teleport(v.Pos + new Vector3(0, 0, -30)); G.Load(v, true); while (v.filling) yield return null; yield return Wait(1); var o = G0(v.Pos + new Vector3(0, 0, -30)); P.Teleport(o); P.TestLook(180, 0); P.transform.rotation = Quaternion.Euler(0, 180, 0); G.skill[2] = 30;
        var l = new List<Npc>(); var a = new List<Vector3>(); var b = new List<Vector3>(); for (int i = 0; i < 40; i++) { var n = G.Recruit(Fac.Zhi, 0); if (!n) continue; int c = i % 8, r = i / 8; b.Add(World.At(o.x + (c - 3.5f) * 1.5f, o.z + 3.2f + r * 1.9f)); a.Add(World.At(o.x + (c - 3.5f) * 1.9f + Random.Range(-.5f, .5f), o.z + 17 + r * 3 + Random.Range(-.8f, .8f))); n.JumpTo(a[a.Count - 1]); l.Add(n); }
        yield return null; OnFoot(); yield return Wait(.6f); for (int i = 0; i < l.Count; i++) if (l[i]) { l[i].JumpTo(a[i]); l[i].follower = false; l[i].wander = 0; l[i].home = b[i]; l[i].march = b[i]; l[i].speedMul = 1.7f; }
        yield return Roll("k_enlist", 6, t => { P.transform.rotation = Quaternion.Euler(0, 180, 0); for (int i = 0; i < l.Count; i++) if (l[i] && Vector3.Distance(l[i].transform.position, b[i]) < .8f) { l[i].march = null; l[i].transform.rotation = Quaternion.Euler(0, 180, 0); } float k = S(0, 6, t); var from = o + new Vector3(Mathf.Lerp(-1.9f, 1.8f, k), 0, Mathf.Lerp(-4.4f, -7.5f, k)); from.y = World.H(from.x, from.z) + Mathf.Lerp(1.1f, 3.4f, k); Look(from, o + Up(Mathf.Lerp(1.5f, 1.1f, k)) + Vector3.forward * 3, Mathf.Lerp(42, 50, k), 0, 1.15f); });
    }

    /// <summary>佔領城池：城裡的旗子換成自己的，士兵圍在旗下。</summary>
    IEnumerator Conquer()
    {
        World.Hour = 16.4f; var s = Game.SiteOf("瀋陽"); s.owner = Fac.Feng; World.SetFlag(s); Hide(true); var p = s.FlagPos; P.Teleport(p + Vector3.back * 16); G.Load(s, true); while (s.filling) yield return null; yield return Wait(1); foreach (var n in Actor.All.OfType<Npc>().Where(n => Vector3.Distance(n.transform.position, p) < 45).ToArray()) Destroy(n.gameObject); G.skill[2] = 30; yield return null;
        for (int i = 0; i < 44; i++) G.Recruit(Fac.Zhi, 0); yield return null; OnFoot(); int j = 0; foreach (var n in G.party.ToArray()) { if (!n) continue; int ring = j < 16 ? 0 : 1; float g = (j - ring * 16) / (ring == 0 ? 16f : 28f) * 360; var q = p + Quaternion.Euler(0, g, 0) * Vector3.forward * (3.4f + ring * 2.2f); q = World.At(q.x, q.z); n.JumpTo(q); n.enabled = false; n.transform.position = q; n.transform.rotation = Quaternion.LookRotation(new Vector3(p.x - q.x, 0, p.z - q.z)); j++; }
        bool done = false; yield return Wait(.6f); yield return Roll("l_flag", 6.5f, t =>
        {
            if (!done && t > 1.25f) { done = true; s.owner = Fac.Player; World.SetFlag(s); Sfx.Play("gong", p, .9f); Art.Puff(p + Up(5), new Color(1, .85f, .45f, .8f), 26, 1.2f, 6, .6f); }
            float k = S(.4f, 6.5f, t); var from = p + Quaternion.Euler(0, Mathf.Lerp(155, 215, k), 0) * Vector3.forward * Mathf.Lerp(8f, 17, k) + Up(Mathf.Lerp(4.2f, 10.5f, k)); Look(from, p + Up(Mathf.Lerp(5.7f, 2.9f, k)), Mathf.Lerp(50, 50, k), 0, 1.1f);
        });
    }

    /// <summary>被通緝：主角在街上跑，巡警在後面追。</summary>
    IEnumerator Chase()
    {
        World.Hour = 10.2f; var s = Game.SiteOf("北京"); var o = World.At(s.c.x, s.c.y + s.half * .72f); P.Teleport(o); G.Load(s, true); while (s.filling) yield return null; yield return Wait(1); P.Teleport(o); P.TestLook(180, 4); P.transform.rotation = Quaternion.Euler(0, 180, 0); var l = new List<Npc>();
        for (int i = 0; i < 12; i++) { var n = Npc.Make("Police", Fac.Police, World.At(o.x + (i % 4 - 1.5f) * 2.1f + Random.Range(-.4f, .4f), o.z + 7 + i / 4 * 2.6f), Weapon.All[0]); n.homeSite = s; n.speedMul = 1.6f; l.Add(n); }
        G.Crime(300, "搶劫"); P.testWalk = true; Input.FakeHeld.Add(KeyCode.LeftShift); foreach (var n in l) { n.target = P; } yield return Wait(.8f);
        yield return Roll("n_chase", 5.5f, t => { foreach (var n in l) if (n && !n.dead) { n.target = P; var d = P.transform.position - n.transform.position; if (d.magnitude < 4.5f) n.speedMul = 1; else n.speedMul = 1.7f; } P.TestLook(180, 4); var p = P.transform.position; float k = S(0, 5.5f, t); var from = p + new Vector3(Mathf.Lerp(-1.8f, 2.2f, k), Mathf.Lerp(.7f, 1.9f, k), Mathf.Lerp(-4.6f, -6.2f, k)); Look(from, p + new Vector3(0, 1.25f, 2), Mathf.Lerp(44, 50, k), Mathf.Sin(t * 10) * .4f, 1.15f); });
        P.testWalk = false; Input.FakeHeld.Clear(); for (int i = 0; i < G.heat.Length; i++) G.heat[i] = 0;
    }

    /// <summary>近戰：真的用攻擊鍵打，看得到連招、卡刀和把人砍退。</summary>
    IEnumerator Blade()
    {
        World.Hour = 16.2f; var o = AutoTest.Wild(); Game.SetWarPublic(Fac.Player, Fac.Feng); P.Teleport(o); P.slots[0] = Weapon.All[20]; P.SetSlot(0); P.TestLook(0, 9); yield return Wait(.6f); var l = new List<Npc>();
        for (int i = 0; i < 12; i++) { float g = (i % 6 - 2.5f) * 15; var q = o + Quaternion.Euler(0, g, 0) * Vector3.forward * (i < 6 ? 3.2f + i % 3 * 1.2f : 8 + i % 3 * 1.5f); var n = Npc.Make("Warlord", Fac.Feng, World.At(q.x, q.z), Weapon.Dadao); n.JumpTo(World.At(q.x, q.z)); n.maxHp = n.hp = 62; n.target = P; l.Add(n); }
        yield return null; OnFoot(); float next = .25f, yaw = 0;
        yield return Roll("o_blade", 7, t =>
        {
            Input.FakeDown.Clear(); var foe = l.Where(n => n && !n.dead).OrderBy(n => Vector3.Distance(n.transform.position, P.transform.position) + Mathf.Abs(Vector3.SignedAngle(P.CamForward, n.transform.position - P.transform.position, Vector3.up)) * .02f).FirstOrDefault();
            if (foe) { var d = foe.transform.position - P.transform.position; yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(d).eulerAngles.y, .07f); P.TestLook(yaw, 9); if (t > next && d.magnitude < 3.6f) { next = t + .3f; Input.FakeDown.Add(KeyCode.Mouse0); } } if (Tall) cam.fieldOfView *= 1.12f;
        }); Input.FakeDown.Clear();
    }

    /// <summary>買馬：四種毛色的馬排開，鏡頭從馬頭前面滑過去，主角站在旁邊。</summary>
    IEnumerator Horses()
    {
        World.Hour = 8.6f; var v = World.Sites.Where(s => s.kind == SiteKind.Village).OrderBy(s => (s.Pos - World.Sites[0].Pos).sqrMagnitude).First(); P.Teleport(v.Pos + new Vector3(0, 0, -30)); G.Load(v, true); while (v.filling) yield return null; var o = G0(v.Pos + new Vector3(0, 0, -34)); P.Teleport(o + new Vector3(-1.2f, 0, -1.9f)); yield return Wait(.5f); OnFoot();
        for (int i = 0; i < 9; i++) Horse.Make(World.At(o.x + (i - 3) * 1.75f, o.z + i % 2 * .5f), 180 + Random.Range(-9f, 9f), true); yield return Wait(1.2f); P.TestLook(20, 0); P.transform.rotation = Quaternion.Euler(0, 40, 0);
        yield return Roll("p_horses", 5, t => { P.transform.rotation = Quaternion.Euler(0, 40, 0); float k = S(-.6f, 5, t); var from = o + new Vector3(Mathf.Lerp(-3.6f, 4.6f, k), 0, Mathf.Lerp(-5.2f, -4.6f, k)); from.y = World.H(from.x, from.z) + 1.5f; Look(from, o + new Vector3(Mathf.Lerp(.2f, 5.6f, k), 1.35f, 0), 46, 0, 1.1f); });
    }

    /// <summary>配槍：一排兵舉槍齊射。</summary>
    IEnumerator Volley()
    {
        World.Hour = 9.6f; var o = AutoTest.Wild(); Game.SetWarPublic(Fac.Player, Fac.Feng); Hide(true); P.Teleport(o + new Vector3(0, 0, -14)); G.skill[2] = 30; for (int i = 0; i < 26; i++) G.Recruit(Fac.Zhi, 0); yield return null; OnFoot(); int j = 0; foreach (var n in G.party.ToArray()) { if (!n) continue; n.Arm(Weapon.All[33]); n.JumpTo(World.At(o.x + (j % 13 - 6) * 1.35f, o.z - j / 13 * 1.7f)); n.transform.rotation = Quaternion.identity; j++; } G.Command(7, Game.Hold);
        for (int i = 0; i < 14; i++) { var n = Npc.Make("Japan", Fac.Japan, World.At(o.x + (i - 6.5f) * 1.9f, o.z + 26), Weapon.Dadao); n.JumpTo(World.At(o.x + (i - 6.5f) * 1.9f, o.z + 26)); n.maxHp = n.hp = 9999; n.enabled = false; } yield return Wait(1.6f);
        yield return Roll("q_volley", 5, t => { float k = S(-.5f, 5, t); var from = o + new Vector3(Mathf.Lerp(-10.2f, -7.6f, k), 0, Mathf.Lerp(3.4f, 4.6f, k)); from.y = World.H(from.x, from.z) + 1.45f; Look(from, o + new Vector3(Mathf.Lerp(-3, 0, k), 1.35f, 0), 40, 0, 1.12f); });
    }

    /// <summary>部隊越來越大：先是一個人，再十個、三十個、一百多個。</summary>
    IEnumerator Grow()
    {
        World.Hour = 16.8f; var o = AutoTest.Wild(); P.Teleport(o); G.skill[2] = 30; yield return Wait(.3f); var fs = new[] { Fac.Zhi, Fac.Feng, Fac.Jin, Fac.Gui, Fac.Yue }; for (int i = 0; i < 170; i++) G.Recruit(fs[i / 17 % 5], 0); yield return null; foreach (var n in G.party.Where(n => n.Mounted).ToArray()) { G.party.Remove(n); Destroy(n.gameObject); } yield return null; OnFoot(); yield return Wait(.4f);
        var step = new[] { 2.4f, 3.6f, 4.8f, 6 }; var size = new[] { 9, 35, 85, 999 }; var rs = new List<Renderer[]>(); var at0 = new List<Vector3>(); int j = 0;
        foreach (var n in G.party.ToArray()) { int row = 0, k = j; for (; ; row++) { int wide = 9 + row * 2; if (k < wide) { var q = World.At(o.x + (k - (wide - 1) / 2f) * 1.4f, o.z - 2.6f - row * 2); n.JumpTo(q); n.enabled = false; n.transform.position = q; n.transform.rotation = Quaternion.identity; at0.Add(q); break; } k -= wide; } var r = n.GetComponentsInChildren<Renderer>(); foreach (var x in r) x.enabled = false; rs.Add(r); j++; }
        P.TestLook(0, 5); P.transform.rotation = Quaternion.identity; yield return Wait(.6f); int shown = 0, st = 0;
        yield return Roll("r_grow", 7.6f, t =>
        {
            P.transform.rotation = Quaternion.identity; if (st < 4 && t >= step[st]) { int to = Mathf.Min(size[st], rs.Count); for (; shown < to; shown++) { foreach (var x in rs[shown]) if (x) x.enabled = true; if (shown % 3 == 0) Art.Puff(at0[shown] + Up(.3f), new Color(.5f, .42f, .3f, .5f), 2, .8f, 1.2f, .7f); } st++; }
            float k = S(2.2f, 7.2f, t); var from = o + Quaternion.Euler(0, Mathf.Lerp(-16, 10, S(0, 7.6f, t)), 0) * Vector3.forward * (Mathf.Lerp(5.6f, 4.6f, S(0, 2.4f, t)) + k * 8.5f); from.y = World.H(from.x, from.z) + Mathf.Lerp(1.1f, 6.2f, k); Look(from, o + Up(Mathf.Lerp(1.25f, .2f, k)) + Vector3.back * k * 5, Mathf.Lerp(38, 52, k), 0, 1.15f);
        });
    }
    /// <summary>不拍，只把地圖和各據點的位置、顏色存出來，剪接時做「地圖變成自己的顏色」。</summary>
    IEnumerator Chart()
    {
        var m = World.MapTex; var r = RenderTexture.GetTemporary(m.width, m.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(m, r); RenderTexture.active = r; var t = new Texture2D(m.width, m.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, m.width, m.height), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(dir, "m_map.png"), t.EncodeToPNG());
        string C(Fac f) => ColorUtility.ToHtmlStringRGB(Factions.Color[(int)f]); File.WriteAllLines(Path.Combine(dir, "m_sites.csv"), World.Sites.Select(s => FormattableString.Invariant($"{s.name},{(int)s.kind},{(s.Pos.x - World.MidX) / World.HalfX / 2 + .5f:0.0000},{.5f - s.Pos.z / World.HalfZ / 2:0.0000},{C(s.owner)},{Factions.Name[(int)s.owner]}")).Append("me,-1,0,0," + C(Fac.Player) + ",")); yield return null;
    }
    /// <summary>商店主視覺：主角騎白馬站在部隊前面，背後是冒煙的城門。前三秒主角在中間，再來偏右、偏左，留位置放標題。</summary>
    IEnumerator KeyArt()
    {
        World.Hour = 16.9f; var s = Game.SiteOf("瀋陽"); G.StartBattle(Fac.Jin, Fac.Feng, s); var g = G.battle; g.asked = true; P.Teleport(s.Pos + g.dir * (s.half + 50)); while (!g.live) yield return null; yield return Wait(1); var d = g.dir; var r = Side(d); var gp = G.MainGate.transform.position; G.battle = null; foreach (var n in Actor.All.OfType<Npc>().ToArray()) Destroy(n.gameObject); yield return null;
        var o = gp + d * 27; o = World.At(o.x, o.z); P.Teleport(o); G.skill[2] = 30; for (int i = 0; i < 96; i++) G.Recruit(Fac.Zhi, 0); yield return null; foreach (var n in G.party.Where(n => n.Mounted).ToArray()) { G.party.Remove(n); Destroy(n.gameObject); } yield return null; OnFoot(); yield return Wait(.4f); int j = 0;
        foreach (var n in G.party.ToArray()) { int row = j / 16, c = j % 16; float x = (c - 7.5f) * 1.5f; x += Mathf.Sign(x) * 1.1f; var q = o - d * (3.2f + row * 2) + r * (x + Random.Range(-.15f, .15f)); q = World.At(q.x, q.z); n.JumpTo(q); n.enabled = false; n.transform.position = q; n.transform.rotation = Quaternion.LookRotation(d); j++; }
        Horse h = null; for (int i = 0; i < 40 && !h; i++) { var x = Horse.Make(o + r, 0, true); if (x.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("HorseWhite"))) h = x; else Destroy(x.gameObject); } if (!h) h = Horse.Make(o + r, 0, true); yield return null; P.Ride(h); P.TestLook(Quaternion.LookRotation(d).eulerAngles.y, 5); for (int i = 0; i < 2; i++) { var q = o - d * 2.2f + r * (i * 9 - 4.5f); SquadFlag.Make(i).Plant(World.At(q.x, q.z)); } yield return Wait(1.5f); h.transform.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, 24, 0); float bang = 0;
        yield return Roll("s_key", 9, t =>
        {
            int k = Mathf.Min(2, (int)(t / 3)); float side = k == 0 ? 0 : k == 1 ? -1 : 1; var from = h.transform.position + d * 6.6f + r * 1.2f; from.y = World.H(from.x, from.z) + 1.05f; Look(from, h.transform.position + Up(Tall ? 2.7f : 2.35f) + r * side * 2.3f, Tall ? 50 : 42);
            if (t > bang) { bang += .55f; var q = gp + d * Random.Range(3f, 7f) + r * (Random.value < .5f ? -1 : 1) * Random.Range(7f, 20f); Bang(G0(q, .3f), 0, 0); }
        });
    }
    /// <summary>真正的遊玩畫面：玩家視角射擊，旁邊有部隊。</summary>
    IEnumerator Play()
    {
        World.Hour = 15.5f; var o = AutoTest.Wild(); yield return Fight(Fac.Zhi, Fac.Feng, 2, o, 60); var g = G.battle; G.TakeSide(0); g.muster = 0; Hide(false); P.slots[2] = Weapon.All[24]; P.SetSlot(2); P.ammo[2] = 5; P.Teleport(World.At(o.x + 2, o.z + 13)); foreach (var n in g.ua) if (n && Mathf.Abs(n.transform.position.x - o.x - 2) < 3.4f) n.JumpTo(n.transform.position + Vector3.right * (n.transform.position.x > o.x + 2 ? 5 : -5)); P.TestLook(180, 2); P.transform.rotation = Quaternion.Euler(0, 180, 0); yield return Wait(1.2f); float next = .8f, yaw = 180, pit = 2; Npc foe = null;
        yield return Roll("j_play", 7, t =>
        {
            var c = cam.transform.position; if (!foe || foe.dead) foe = g.ub.Where(n => n && !n.dead && Vector3.Distance(n.transform.position, c) > 9).OrderBy(n => Mathf.Abs(Vector3.SignedAngle(P.CamForward, n.transform.position - c, Vector3.up)) + Vector3.Distance(n.transform.position, c) * .4f).FirstOrDefault(); if (!foe) return;
            var q = Quaternion.LookRotation(foe.Chest - c).eulerAngles; yaw = Mathf.LerpAngle(yaw, q.y, .09f); pit = Mathf.LerpAngle(pit, q.x, .09f); P.TestLook(yaw, pit); P.transform.rotation = Quaternion.Euler(0, yaw, 0); Input.FakeDown.Clear(); if (t > next) { next = t + 1.25f; P.ammo[2] = 5; Input.FakeDown.Add(KeyCode.Mouse0); foe.Damage(200, P, foe.Chest, P.CamForward); foe = null; }
        }); Input.FakeHeld.Clear(); Input.FakeDown.Clear();
    }
}
#endif
