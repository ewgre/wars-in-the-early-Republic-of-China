using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>碉堡機槍：外面、裡面、自己操作時的樣子。</summary>
public partial class AutoTest
{
    IEnumerator PartPort()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; World.Hour = 9; var y = Game.SiteOf("雁門關"); G.Capture(y, Fac.Player); HUD.Close(); P.Teleport(y.Pos + new Vector3(3, 0, 5)); G.Load(y, true); while (y.filling) yield return null; yield return W(2); HUD.Close();
        var cam = Camera.main; var hud = FindFirstObjectByType<HUD>(); foreach (bool big in new[] { false, true })
        {
            var b = Bunker.All.First(x => x.site == y && x.big == big && !x.Broken); var o = b.transform; string n = big ? "big" : "small"; P.Place(b.Door - o.forward * 6); yield return W(.5f); P.enabled = false; if (hud) hud.enabled = false;
            IEnumerator Snap(string k, Vector3 from, Vector3 to, float fov) { cam.transform.position = o.TransformPoint(from); cam.transform.LookAt(o.TransformPoint(to)); cam.fieldOfView = fov; yield return W(.5f); yield return Shot($"port_{n}_{k}"); }
            yield return Snap("1out", new Vector3(3, 1.9f, big ? 11 : 9), new Vector3(0, 1.4f, 2.5f), 42); yield return Snap("2in", new Vector3(big ? .9f : .5f, 1.75f, big ? -1.6f : -1.7f), new Vector3(0, 1.3f, 3), 66);
            if (b.Manned) { Check(n + " 守軍坐在機槍後面", b.gunner.Suit.Gunner == b); yield return Snap("2man", new Vector3(1.5f, 1.75f, .1f), new Vector3(0, 1.2f, 1.8f), 55); }
            P.Place(o.TransformPoint(new Vector3(0, .1f, big ? 2.2f : 1.1f))); if (hud) hud.enabled = true; P.enabled = true; P.TestLook(o.eulerAngles.y, 4); yield return W(.8f); Check(n + " 可以操作機槍", P.GunPrompt()); P.TestUse(); yield return W(1); Check(n + " 坐上機槍", P.Emplaced == b && P.Suit.Gunner == b); var seat = P.transform.position; P.testWalk = true; yield return W(.8f); P.testWalk = false; Check(n + " 坐著不能走動", Flat(seat, P.transform.position) < .02f); yield return Shot($"port_{n}_3use");
            foreach (int a in new[] { 0, 50, -50 })
            {
                P.enabled = true; P.TestLook(o.eulerAngles.y + a, 4); yield return W(.8f); var gz = b.Gun; var hb = P.Suit.Bones; for (int i = 0; i < 2; i++) { var h = hb[i == 0 ? "middle_01_l" : "middle_01_r"].position; float d = Vector3.Distance(h, gz.TransformPoint(i == 0 ? -.065f : .065f, .004f, -.42f)); Check($"{n} {a} 度手握在握把上", d < .09f, $"{d * 100:0.0} 公分"); }
                if (a != 0) yield return Shot($"port_{n}_3use{a}"); P.enabled = false; if (hud) hud.enabled = false; P.Ghost2(false); yield return Snap("4side" + a, new Vector3(1.5f, 1.75f, b.big ? 1.2f : .1f), new Vector3(0, 1.2f, b.big ? 2.8f : 1.8f), 55); yield return Snap("5left" + a, new Vector3(-1.75f, 1.5f, b.big ? 1.9f : .9f), new Vector3(0, 1.15f, b.big ? 2.7f : 1.7f), 55); if (hud) hud.enabled = true;
            }
            P.enabled = true; P.TestLook(o.eulerAngles.y, 2); yield return W(.6f); int belt = b.belt; for (float t = 0; t < 1; t += Time.deltaTime) { P.FixedGun(true); yield return null; } Check(n + " 打得出子彈", b.belt < belt, $"{belt}→{b.belt}"); yield return W(.3f); P.TestUse(); yield return W(.4f); Check(n + " 起身", !P.Emplaced && !P.Suit.Gunner && P.transform.position.y > o.position.y - .3f);
        }
    }
}
