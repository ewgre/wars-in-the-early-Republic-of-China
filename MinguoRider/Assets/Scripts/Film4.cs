#if !UNITY_WEBGL && !UNITY_ANDROID
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>連線影片：同時開好幾個遊戲，真的連進同一個房間，各錄各的畫面，再剪成分割畫面。
/// 每一台：-film -ui -list live -live 第幾台（0 是房主） -many 共幾台 -sync 共用資料夾 -scenes meet,ride,fight。</summary>
public partial class Film
{
    int me, many; string sync; float hitAt, freeAt = -1; static readonly string[] Names = { "大風", "阿福", "小六", "石頭" };
    static readonly int[][] Wear4 = { new[] { 22, 5, 8, 11, 14 }, new[] { 0, 3, 7, 10 }, new[] { 18, 24, 8, 12 }, new[] { 16, 25, 7, 11, 14 } };
    Vector3 HostAt { get { if (me == 0) return P.transform.position; var h = Coop.Puppets.FirstOrDefault(n => n.netHost); return h ? h.transform.position : P.transform.position; } }

    IEnumerator Live()
    {
        Time.captureFramerate = 0; Application.targetFrameRate = 60; me = int.Parse(Arg("-live", "0")); many = int.Parse(Arg("-many", "2")); sync = Arg("-sync", dir); G.heroName = Names[me]; P.ClearGear(); foreach (int k in Wear4[me]) if (k < Gear.All.Length) P.Wear(k); for (int i = 0; i < 5; i++) P.face[i] = (me * 2 + i) % 3; HUD.Close();
        if (me == 0) { World.Hour = 8.6f; P.Teleport(AutoTest.Wild(120, 60)); yield return Wait(1); Drop(n => n.site == null); Coop.Open(); Ready(); for (float t = 0; t < 90 && Coop.Count < many - 1; t += Time.unscaledDeltaTime) yield return null; }
        else for (float t = 0; t < 90 && !Coop.Guest; t += 1) { if (File.Exists(Path.Combine(sync, "open"))) Coop.Join("127.0.0.1"); yield return new WaitForSecondsRealtime(1); }
        log.Add($"INFO 連線 {(me == 0 ? Coop.Count : Coop.Puppets.Length)}"); yield return Wait(2);
        foreach (var s in Arg("-scenes", "meet").Split(',')) { yield return s == "meet" ? Meet() : s == "ride" ? Ride4() : Fight4(); if (me == 0) { Clean(); World.Hour = 8.6f; } P.testRide = P.testWalk = false; Input.FakeHeld.Clear(); if (P.horse) P.Dismount(false); }
        yield return Wait(3); Coop.Quit();
    }
    void Calm() { if (!rolling || sync == null) return; HUD.hurt = Mathf.Min(HUD.hurt, .22f); if (P && !P.dead) P.hp = P.maxHp = 3000; }
    /// <summary>房主站好位置，朋友才過去。</summary>
    IEnumerator Set(string n) { string f = Path.Combine(sync, n + ".set.go"); if (me == 0) { File.WriteAllText(f, ""); yield return Wait(3.5f); } else { for (float t = 0; t < 60 && !File.Exists(f); t += Time.unscaledDeltaTime) yield return null; yield return Wait(1.6f); } }
    void Ready() { File.WriteAllText(Path.Combine(sync, "open"), ""); }

    /// <summary>房主擺好場面就定一個開拍時間，大家照同一個時鐘開始錄。</summary>
    IEnumerator Together(string n, float sec, Action<float> act)
    {
        string f = Path.Combine(sync, n + ".go"); if (me == 0) { File.WriteAllText(f + "t", DateTime.UtcNow.AddSeconds(4).Ticks.ToString()); File.Move(f + "t", f); }
        for (float t = 0; t < 120 && !File.Exists(f); t += Time.unscaledDeltaTime) yield return null; if (!File.Exists(f)) { log.Add("MISS " + n); yield break; } var go = new DateTime(long.Parse(File.ReadAllText(f)));
        while ((go - DateTime.UtcNow).TotalSeconds > 1.2) yield return null; HUD.Close(); HUD.ClearLog(); act(-1); while (DateTime.UtcNow < go) yield return null; hitAt = 0; freeAt = -1;
        var psi = new ProcessStartInfo(ff, $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {W}x{Hh} -r {fps} -i - -vf \"vflip,format=yuv420p\" -c:v libx264 -preset ultrafast -crf 14 -color_primaries bt709 -color_trc bt709 -colorspace bt709 \"{Path.Combine(dir, $"{n}_{me}.mp4")}\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
        var p = Process.Start(psi); var o = p.StandardInput.BaseStream; var tx = new Texture2D(W, Hh, TextureFormat.RGBA32, false); var end = new WaitForEndOfFrame(); int i = 0, all = (int)(sec * fps), real = 0; heard.Clear(); rolling = true;
        while (i < all) { at = (float)(DateTime.UtcNow - go).TotalSeconds; act(at); yield return end; int want = Mathf.Min(all, (int)((DateTime.UtcNow - go).TotalSeconds * fps) + 1); if (want <= i) continue; tx.ReadPixels(new Rect(0, 0, W, Hh), 0, 0, false); var raw = tx.GetRawTextureData(); real++; for (; i < want; i++) o.Write(raw, 0, raw.Length); }
        o.Close(); p.WaitForExit(); rolling = false; Destroy(tx); File.WriteAllLines(Path.Combine(dir, $"{n}_{me}.csv"), heard); log.Add($"INFO {n} 實際 {real / sec:0.0} fps，{Actor.All.Count(a => !a.dead)} 人");
    }

    /// <summary>朋友從旁邊走過來會合。</summary>
    IEnumerator Meet()
    {
        if (me == 0) { var s = Game.SiteOf("北京"); World.Hour = 9.2f; P.Teleport(World.At(s.c.x, s.c.y - s.half - 24)); P.TestLook(0, 5); yield return Set("meet"); } else { yield return Set("meet"); var h = HostAt; P.Teleport(World.At(h.x + 2, h.z + 14)); yield return Wait(1); }
        yield return Together("meet", 6, t => { if (me == 0) { P.TestLook(4 + Mathf.Sin(Mathf.Max(0, t) * .5f) * 7, 5); return; } var d = HostAt + new Vector3(1.7f, 0, 1.2f) - P.transform.position; d.y = 0; if (d.magnitude < .5f) d = Vector3.back + Vector3.left * .4f; P.TestLook(Quaternion.LookRotation(d).eulerAngles.y, 7); P.testWalk = t > .5f && d.magnitude > 1.1f; });
    }
    float Flank => me == 1 ? 2.6f : me == 2 ? -2.6f : 5.2f;
    /// <summary>並排騎馬，後面跟著房主的騎兵。</summary>
    IEnumerator Ride4()
    {
        if (me == 0) { var o = AutoTest.Wild(60, 200); P.Teleport(o); World.Hour = 16.4f; yield return Wait(1); yield return Set("ride"); } else yield return Set("ride"); var h0 = HostAt; var at = me == 0 ? h0 : World.At(h0.x + Flank, h0.z + 1.5f); P.Teleport(at); yield return Wait(.3f);
        var h = Horse.Make(at + Vector3.right, me, true); yield return null; P.Ride(h); if (me == 0) { var l = Men(12, Fac.Zhi, at - Vector3.forward * 6, 6, true); foreach (var n in l) n.speedMul = 2.2f; G.order = Game.Follow; } P.TestLook(0, 7); yield return Wait(me == 0 ? 5 : 1.5f);
        yield return Together("ride", 7, t => { P.testRide = true; h.stamina = 100; float dx = me == 0 ? 0 : (HostAt.x + Flank - P.transform.position.x) * 3; P.TestLook(Mathf.Clamp(dx, -14, 14), 6); h.top = 11 * (me == 0 ? 1 : 1 + Mathf.Clamp(HostAt.z + 1.5f - P.transform.position.z, -4, 8) * .06f); });
    }
    /// <summary>一起打一場會戰。房主和第三台拿刀，其他人拿槍。</summary>
    IEnumerator Fight4()
    {
        bool gun = me % 2 == 1; if (me == 0) { World.Hour = 8.2f; var o = AutoTest.Wild(120, 60); yield return Fight(Fac.Zhi, Fac.Feng, 2, o, 46); Hide(false); var g = G.battle; G.TakeSide(0); P.Teleport(World.At(o.x, o.z + 17)); g.muster = 6; foreach (var n in g.ub) if (n) n.maxHp = n.hp = 70; yield return Set("fight"); } else { yield return Set("fight"); var h = HostAt; P.Teleport(World.At(h.x + (me == 1 ? 3 : me == 2 ? -3 : 6), h.z + 4)); }
        P.slots[0] = Weapon.All[0]; P.SetSlot(0); if (gun) { int k = Enumerable.Range(0, 4).FirstOrDefault(i => P.slots[i] != null && P.slots[i].ranged); P.SetSlot(k); } P.TestLook(180, 7);
        yield return Together("fight", 12, t => { if (me == 0 && G.battle != null) { G.battle.muster = 0; Rush(G.battle); } Brawl(t, gun); });
    }
    void Brawl(float t, bool gun)
    {
        var e = Actor.All.OfType<Npc>().Where(n => n && !n.dead && n.fac == Fac.Feng).OrderBy(n => (n.transform.position - P.transform.position).sqrMagnitude).FirstOrDefault(); if (!e) { P.testWalk = false; return; } var d = e.transform.position - P.transform.position; d.y = 0; float a = Mathf.LerpAngle(P.Facing, Quaternion.LookRotation(d).eulerAngles.y, gun ? 1 : .35f); P.TestLook(a, gun ? 3 : 8);
        P.testWalk = gun ? P.transform.position.z > HostAt.z + 4.5f : d.magnitude > 2; if (P.testWalk && !gun) Input.FakeHeld.Add(KeyCode.LeftShift); else Input.FakeHeld.Remove(KeyCode.LeftShift); if (freeAt > 0 && t > freeAt) { freeAt = -1; if (!gun) P.TestRelease(); } if (t < hitAt) return;
        if (gun) { hitAt = t + 1.05f; P.ammo[P.slot] = 5; P.TestFire(e.Chest); } else if (d.magnitude < 3.2f) { hitAt = t + .72f; freeAt = t + .26f; P.TestAttack(Random.Range(0, 3)); }
    }
}
#endif