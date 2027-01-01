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

public partial class Game
{
    internal void TestSinkPlayer() => StartCoroutine(OceanShell(fleet[1],fleet[0],2));
    internal void TestSeaOverlap()
    {
        // 兩發同時瞄準僅剩一擊的日艦，另模擬訪客特效飛抵時已無連線。
        StartCoroutine(OceanShell(fleet[0],fleet[1],3));
        StartCoroutine(OceanShell(fleet[0],fleet[1],3));
        StartCoroutine(OceanShell(fleet[1],fleet[0],0));
    }
}

public partial class AutoTest
{
    IEnumerator PartSeaReset()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp=P.hp=1e6f;
        G.day=(34-Chronicle.Start)*12+6;
        var p=World.Pacific[0]; P.Teleport(World.At(p.x,p.z-13));
        G.PacificTick(); G.enabled=false;
        Check("戰艦就位",G.ShipsSeen==2);
        if(G.ShipsSeen!=2){G.enabled=true; yield break;}
        var unit=System.Array.Find(FindObjectsOfType<Npc>(), x=>x.ocean==2);
        float old=unit.reloadMul;
        int phase=G.pacificState[0];
        G.pacificState[0]=100; // 哨兵值，讓誤扣可被量測
        G.pacificState[3]=25;
        G.TestSeaOverlap(); yield return W(1.6f);
        Check("訪客特效不改戰役欄位", G.pacificState[0]==100, $"100 → {G.pacificState[0]}");
        G.pacificState[0]=phase;
        Check("同一戰艦只罰一次", Mathf.Approximately(unit.reloadMul,old*1.4f), $"{unit.reloadMul/old:F2}");
        Check("沉船動畫已開始",GameObject.Find("沉船")!=null);
        GunFx.Hit(P.transform.position+Vector3.up*3,Vector3.up,1);
        Check("產生彈孔",GunFx.HoleCount>0);
        G.Save(); G.Load(); HUD.Close(); G.enabled=true; yield return W(.3f);
        Check("讀檔清掉沉船",!GameObject.Find("沉船"));
        Check("讀檔清掉彈孔",GunFx.HoleCount==0);
    }
}

public partial class AutoTest
{
    IEnumerator PartFleet()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.hp=P.maxHp=1e6f;
        G.enabled=false; G.day=(34-Chronicle.Start)*12+6; World.Hour=15;
        var p=World.Pacific[0]; P.Teleport(World.At(p.x,p.z-13)); G.PacificTick();
        yield return null;
        var us=GameObject.Find("美軍戰艦");var jp=GameObject.Find("日軍戰艦");
        Check("戰艦齊備",us && jp);if(!us || !jp){G.enabled=true;yield break;}
        P.enabled=false;
        var cam=Camera.main;
        foreach(var go in new[]{us,jp}){
            var b=go.GetComponent<Battleship>();
            var other=(go==us?jp:us).transform;
            var mr=go.GetComponentInChildren<MeshRenderer>();
            Check(go.name+" 完整模型", b.big && go.GetComponent<LODGroup>() && go.GetComponent<LODGroup>().lodCount==2);
            var mat=mr.sharedMaterial;
            Check(go.name+" 船身材質",b.big && mat.shader.isSupported && mat.mainTexture && mat.GetTexture("_BumpMap") && mat.GetTexture("_Pbr"),b.big && mat.mainTexture?mat.name+" "+mat.mainTexture.width:"缺");
            Check(go.name+" 首輪前接敵", b.foe==other);
            var fire=b.Salvo();
            Check(go.name+" 三座三聯裝主砲",fire.Count==9,fire.Count+" 門");
            cam.transform.position=go.transform.position+go.transform.TransformDirection(new Vector3(52,17,60));
            cam.transform.LookAt(go.transform.position+Vector3.up*5);cam.fieldOfView=53;
            yield return W(.5f); yield return Shot(go==us?"fleet_iowa":"fleet_yamato");
        }
        for(int i=0;i<2;i++)G.PacificTick();
        yield return W(1.6f);
        Check("首輪只扣一次",G.pacificState[3]==75 && G.pacificState[2]==100);
        G.pacificState[1]=1;
        Check("訪客不重生撤退戰艦",Game.ShipPresent(G.pacificState,0,1) && !Game.ShipPresent(G.pacificState,0,2));
        P.Teleport(World.At(0,0));G.PacificTick();yield return null;
        P.Teleport(World.At(p.x,p.z-13));G.PacificTick();yield return null;
        Check("重返勝負已分的戰場只剩勝方戰艦",G.ShipsSeen==1);
        P.enabled=true;G.enabled=true;
    }
}

public partial class AutoTest
{
    IEnumerator PartNaval()
    {
        yield return W(.6f);HUD.Close();WipeAll();P.hp=P.maxHp=1e6f;G.day=1;World.Hour=14;
        var p=World.Pacific[0];P.Teleport(World.At(p.x,p.z-15));
        var boat=Boat.Make(new Vector2(p.x,p.z+215),0,null);G.Board(boat);
        yield return W(.5f);G.PacificTick();yield return W(.5f);
        Check("小船接駁",P.prompt?.Contains("演練")==true,P.prompt??"無");
        P.TestUse();yield return W(.6f);Check("登艦",G.OnDuty && G.drill && G.post==0);
        if(!G.OnDuty)yield break;
        Check("舵輪模型",GameObject.Find("NavalWheel") && GameObject.Find("NavalBridge"));
        yield return Shot("helm");
        var start=G.flagship.transform.position;float heading=G.flagship.transform.eulerAngles.y;
        for(int i=0;i<40;i++)G.Sail(1,.5f,.05f);
        Check("操船",Vector3.Distance(start,G.flagship.transform.position)>2 && Mathf.Abs(Mathf.DeltaAngle(heading,G.flagship.transform.eulerAngles.y))>3,G.flagship.transform.position.ToString());
        P.TestUse();yield return W(.6f);
        Check("切換砲手",G.post==1 && GameObject.Find("NavalSight"));
        yield return Shot("sight");
        Check("失準不能命中",!G.FireBattery(P.CamYaw+80));
        Check("砲手開砲",G.FireBattery(P.CamYaw));
        Check("裝填鎖",!G.FireBattery(P.CamYaw));yield return W(1.6f);
        Check("演練傷害獨立",G.TheirHull==75 && G.pacificState[3]==0,G.TheirHull.ToString());
        yield return Shot("salvo");
        P.TestUse();yield return W(.5f);Check("甲板",G.post==2);yield return Shot("deck");
        P.TestUse();yield return W(.3f);Check("回到艦橋",G.post==0);
        G.Disembark();yield return W(.3f);
        Check("返回原船",!G.OnDuty && P.boat==boat && boat.helm==P && Vector3.Distance(P.transform.position,boat.HelmAt)<1);
        G.EnlistAs(1);yield return W(.3f);
        Check("大和艦橋",G.OnDuty && G.flagship.name=="日軍戰艦");
        G.Disembark();
        G.day=(34-Chronicle.Start)*12+6;G.PacificTick();
        G.Enlist();yield return W(.2f);Check("正式戰役登艦",G.OnDuty && !G.drill);
        if(!G.OnDuty)yield break;
        G.ChangePost(1);Check("實戰開砲",G.FireBattery(P.CamYaw));yield return W(1.6f);
        Check("實戰耐久",G.pacificState[3]==75,G.pacificState[3].ToString());
        G.pacificState[2]=25;
        G.TestSinkPlayer();yield return W(1.5f);
        Check("沉艦自動回船",!G.OnDuty && P.boat==boat && G.pacificState[2]==0);
        G.day=(34-Chronicle.Start)*12+9;G.PacificTick();
        G.Enlist();yield return W(.3f);
        Check("停戰演練",G.drill && G.OnDuty);
        G.Save();G.Load();HUD.Close();yield return W(.6f);
        Check("讀檔離艦",!G.OnDuty && !P.boat && !GameObject.Find("NavalWheel"));
        P.Teleport(World.At(p.x,p.z));yield return W(.4f);
        Check("傳送釋放艦位",!G.OnDuty && !P.boat && !GameObject.Find("NavalSight"));
    }
}
