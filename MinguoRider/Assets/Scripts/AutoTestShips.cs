using System.Collections;
using UnityEngine;

/// <summary>拍戰艦對轟的照片。砲彈、爆炸、扣耐久都走遊戲原本的流程，這裡只負責擺鏡頭和按快門。</summary>
public partial class AutoTest
{
    IEnumerator PartShips()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; G.day = (34 - Chronicle.Start) * 12 + 6; World.Hour = 6;
        var p = World.Pacific[0]; P.Teleport(World.At(p.x, p.z - 13)); G.PacificTick(); yield return W(1.5f);
        var us = GameObject.Find("美軍戰艦"); var jp = GameObject.Find("日軍戰艦"); Check("兩艘軍艦都在", us && jp); if (!us || !jp) yield break;
        P.enabled = false; var hud = FindFirstObjectByType<HUD>(); if (hud) hud.enabled = false; var cam = Camera.main; Vector3 a = us.transform.position, b = jp.transform.position, mid = (a + b) / 2;
        // 名稱、鏡頭位置、看哪裡、視角、時間
        // 時間只能往前：往回撥會被當成過了一天，月份一跳就停戰撤艦
        var set = new (string n, Vector3 at, Vector3 look, float fov, float hour)[] {
            ("1_yamato", b + new Vector3(-36, 9, 62), b + new Vector3(2, 8, 4), 44, 6.9f), ("2_duel", b + new Vector3(-26, 19, -40), Vector3.Lerp(b, a, .4f) + new Vector3(0, 6, 12), 58, 15.2f),
            ("3_hit", a + new Vector3(-52, 8, 34), a + new Vector3(0, 7, 0), 58, 16.0f), ("4_iowa", a + new Vector3(34, 9, -60), a + new Vector3(-2, 8, -4), 46, 16.6f), ("5_dusk", b + new Vector3(-30, 6, 46), Vector3.Lerp(b, a, .25f) + new Vector3(0, 9, 0), 62, 17.3f) };
        int k = 2; foreach (var s in set)
        {
            cam.transform.position = s.at; cam.transform.LookAt(s.look); cam.fieldOfView = s.fov; World.Hour = s.hour; G.day = (34 - Chronicle.Start) * 12 + 6; G.pacificState[k] = G.pacificState[k + 1] = 100; yield return W(2.2f); World.Hour = s.hour; int hp = G.pacificState[k] + G.pacificState[k + 1];
            for (int i = 0; i < 6; i++) G.PacificTick();      // 兩邊各開一砲
            Time.timeScale = .3f; for (int i = 0; i < 24; i++) { yield return Shot($"ship_{s.n}_{i:00}"); yield return W(.06f); } Time.timeScale = 1;      // 慢動作只為了抓到每一格
            float t = Time.time; while (G.pacificState[k] + G.pacificState[k + 1] == hp && Time.time - t < 3) yield return null;
            Check("兩艘都還在 " + s.n, us && jp); Check("打中會扣耐久 " + s.n, G.pacificState[k] + G.pacificState[k + 1] < hp, $"{hp} → {G.pacificState[k] + G.pacificState[k + 1]}");
        }
        // 打沉：從炸開、傾斜到沒入水裡
        cam.transform.position = a + new Vector3(-48, 12, 40); cam.transform.LookAt(a + Vector3.up * 5); cam.fieldOfView = 58; G.pacificState[k + 1] = 100; G.pacificState[k] = 5; for (int i = 0; i < 6; i++) G.PacificTick(); float w0 = Time.time; while (us && us.name != "沉船" && Time.time - w0 < 8) yield return null;
        Check("耐久歸零會沉", us && us.name == "沉船"); for (int i = 0; i < 6; i++) { yield return Shot($"ship_6_sink_{i:00}"); yield return W(2); } yield return W(3); Check("沉完會消失", !us);
    }
}
