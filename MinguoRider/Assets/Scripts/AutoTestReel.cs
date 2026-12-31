using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>在瀏覽器裡拍宣傳素材：一鏡到底的騎馬衝鋒和近戰（REEL），加上幾個場景的照片（SHOT）。網頁端由 tools/reelweb.py 錄。</summary>
public partial class AutoTest
{
    IEnumerator Pose(string n, float s = 1.6f) { yield return W(s); HUD.Close(); HUD.ClearLog(); yield return W(.4f); Debug.Log("SHOT " + n); yield return Shot("reel_" + n); for (float t = 0; t < 2.4f; t += Time.unscaledDeltaTime) yield return null; }
    List<Npc> Squad(int n, Fac f, Vector3 at, bool horse, float hp) { G.skill[2] = 30; G.money = 99999; var l = new List<Npc>(); for (int i = 0; i < n; i++) { var x = G.Recruit(f, horse ? 1 : 0); if (!x) continue; x.maxHp = x.hp = hp; x.JumpTo(World.At(at.x + (i % 6 - 2.5f) * (horse ? 2.6f : 1.7f), at.z - i / 6 * (horse ? 3.6f : 2))); l.Add(x); } G.money = 860; return l; }
    /// <summary>把自己的兵排到鏡頭前面，照片才有主角以外的人。</summary>
    void Front(float yaw, float dist, int wide, float gap) { var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); int i = 0; foreach (var n in G.party) if (n && !n.dead) { var q = P.transform.position + f * (dist + i / wide * gap * 1.3f) + r * ((i % wide - (wide - 1) / 2f) * gap); n.JumpTo(World.At(q.x, q.z)); n.transform.rotation = Quaternion.Euler(0, yaw + 14, 0); i++; } G.order = Game.Hold; }
    IEnumerator PartReel()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e5f; foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject);
        // 一鏡到底：帶騎兵穿過原野，下馬近戰
        World.Hour = 15.6f; var o = Wild(60, 200); Game.SetWarPublic(Fac.Player, Fac.Feng); P.Teleport(o); yield return W(.8f); P.slots[0] = Weapon.All[20]; P.SetSlot(0); var h = Horse.Make(o + Vector3.right, 0, true); yield return null; P.Ride(h); P.TestLook(0, 9);
        Squad(14, Fac.Zhi, o - Vector3.forward * 5, true, 260); G.order = Game.Follow; var foes = new List<Npc>();
        for (int i = 0; i < 26; i++) { var q = World.At(o.x + (i % 9 - 4) * 2.4f, o.z + 100 + i / 9 * 3.2f); var n = Npc.Make("Warlord", Fac.Feng, q, i % 4 == 0 ? Weapon.Rifle : Weapon.Dadao); n.JumpTo(q); n.maxHp = n.hp = 70; foes.Add(n); }
        yield return W(1.2f); HUD.Close(); HUD.ClearLog(); Debug.Log("REEL start"); bool down = false; float next = 0, yaw = 0; P.testRide = true; bool shot = false;
        for (float t = 0; t < 18; t += Time.deltaTime)
        {
            Input.FakeDown.Clear(); var foe = foes.Where(n => n && !n.dead).OrderBy(n => Vector3.Distance(n.transform.position, P.transform.position)).FirstOrDefault(); if (!foe) P.testWalk = false;
            else
            {
                var d = foe.transform.position - P.transform.position; d.y = 0; if (!down && (d.magnitude < 13 || t > 10)) { down = true; P.testRide = false; P.Dismount(false); G.order = Game.Charge; foreach (var n in foes) if (n && !n.dead) n.target = P; }
                if (!down) P.TestLook(0, 9); else { yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(d).eulerAngles.y, Time.deltaTime * 4); P.TestLook(yaw, 9); P.testWalk = d.magnitude > 2.8f; if (t > next && d.magnitude < 3.6f) { next = t + .3f; Input.FakeDown.Add(KeyCode.Mouse0); if (!shot && t > 14) { shot = true; Debug.Log("SHOT melee"); } } }
            }
            yield return null;
        }
        Input.FakeDown.Clear(); P.testWalk = P.testRide = false; Debug.Log("REEL stop"); foreach (var n in foes) if (n) Destroy(n.gameObject); yield return W(1); G.order = Game.Follow;

        // 傍晚逆光的騎兵
        if (!P.horse) P.Ride(Horse.All.OrderBy(x => Vector3.Distance(x.transform.position, P.transform.position)).First(x => !x.rider)); World.Hour = 17.05f; P.Teleport(Wild(-30, 0)); P.TestLook(300, 4); yield return W(1.5f); Front(306, 7, 5, 3.2f); yield return Pose("cavalry", .7f); if (P.horse) P.Dismount(false);
        // 城裡與城牆
        var town = G_Site("北京") ?? World.Sites[0]; P.Teleport(World.At(town.c.x + 2, town.c.y - town.half * .72f)); World.Hour = 9.2f; P.TestLook(4, 2); yield return Pose("city", 3);
        P.Teleport(new Vector3(town.c.x - 14, 0, town.c.y - town.half - 46)); World.Hour = 15.8f; P.TestLook(24, -1); yield return W(2); Front(28, 8, 7, 2.8f); yield return Pose("wall", .7f); G.order = Game.Follow;
        // 出海
        Vector2 at = Vector2.zero; float best = -1e9f; for (float x = 900; x < 1900; x += 25) for (float z = -1300; z < -300; z += 25) { float v = -Mathf.Abs(World.Shore(x, z) + 90); if (v > best) { best = v; at = new Vector2(x, z); } }
        World.Hour = 16.4f; var b = Boat.Make(at, 40, null); yield return null; G.Board(b); b.auto = true; P.TestLook(12, 17); for (float t = 0; t < 6; t += Time.deltaTime) { b.Steer(1, 0, true); yield return null; } HUD.Close(); HUD.ClearLog(); Debug.Log("SHOT sea"); for (float t = 0; t < 3; t += Time.deltaTime) { b.Steer(1, 0, true); yield return null; }
        Check("拍完", true);
    }
}
