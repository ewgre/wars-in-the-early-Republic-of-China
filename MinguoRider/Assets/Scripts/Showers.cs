using UnityEngine;

// 存檔既有日期與時間共同決定天候，讀檔時不會洗掉天氣。
[RequireComponent(typeof(Camera))]
public sealed class Showers : MonoBehaviour
{
    public static int Mode = 1; // 0 關、1 隨天氣、2 常下雨
    public static bool Mirrors = true;
    public static bool Force;
    Camera lens;
    Material wet;
    float intensity, next, hoof;
    int cycle;
    internal static int drops, steps, hooves, tires, airborne;
    static readonly Color spray = new Color(.64f,.79f,.91f,.52f);
    void Awake()
    {
        lens = GetComponent<Camera>();
        if (!AutoTest.Running)
        {
            Mode = Mathf.Clamp(PlayerPrefs.GetInt("rain", 1),0,2);
            Mirrors = PlayerPrefs.GetInt("wetMirror",1) != 0;
        }
    }
    public static void SaveOptions()
    {
        if (AutoTest.Running) return;
        PlayerPrefs.SetInt("rain", Mode);
        PlayerPrefs.SetInt("wetMirror", Mirrors ? 1 : 0);
        PlayerPrefs.Save();
    }
    void Update()
    {
        var pl = Player.I;
        if (!pl || Game.I == null || Game.I.title || Game.I.InRing) { intensity = 0; return; }
        float clock = Game.I.day * 24f + World.Hour;
        float weather = Mathf.PerlinNoise(clock * .14f, 2.237f);
        float desire = Force || Mode == 2 ? 1 : Mode == 0 || AutoTest.Running ? 0 : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.60f,.71f,weather));
        intensity = Mathf.MoveTowards(intensity, desire, Time.deltaTime*.52f);
        if (intensity <= .01f) return;
        if (!wet)
        {
            var shader = Resources.Load<Shader>("Shaders/Showers");
            if (!shader || !shader.isSupported) { enabled = false; return; }
            wet = new Material(shader);
        }
        lens.depthTextureMode |= DepthTextureMode.Depth;
        if (Time.time < next || pl.boat) return;
        next = Time.time + (Web.Phone ? .16f : .08f);
        var state = Random.state;
        Random.InitState(++cycle);
        var pos = pl.transform.position;
        for (int i = 0; i < (Web.Phone ? 2 : 6); i++)
        {
            var r = Random.insideUnitCircle * 7;
            var p = pos + new Vector3(r.x,0,r.y);
            p.y = World.Ground(p)+.035f;
            if (AutoTest.Running) drops++;
            Art.Puff(p, spray, 2,.045f,.47f,.17f);
        }
        if (pl.car)
        {
            var car = pl.car;
            if (Mathf.Abs(car.Speed)>1.5f)
                for (int j=0; j<4; j++)
                {
                    if (!car.WheelContact(j, out var p)) continue;
                    p.y += .05f;
                    if (AutoTest.Running) { tires++; if (car.transform.position.y-p.y>2) airborne++; }
                    Art.Puff(p,spray,4,.1f,1.7f,.26f);
                }
        }
        else if (Time.time >= hoof)
        {
            float speed = pl.horse ? Mathf.Abs(pl.horse.speed) : pl.velocity.magnitude;
            if (speed > 1)
            {
                hoof = Time.time + Mathf.Clamp(1.1f/speed,.09f,.36f);
                var root = pl.horse ? pl.horse.transform : pl.transform;
                int pairs = pl.horse ? 2 : 1;
                for (int i=0;i<pairs;i++)
                {
                    var p = root.TransformPoint(((cycle+i)%2==0 ? 1 : -1)*.19f,0,pairs==1 ? 0 : i==0 ? -.76f:.76f);
                    float floor = World.Ground(p);
                    if (Mathf.Abs(p.y-floor)>.52f) continue;
                    p.y = floor+.04f;
                    if (AutoTest.Running) { if (pl.horse) hooves++; else steps++; }
                    Art.Puff(p,spray,5,.08f,1.1f,.24f);
                }
            }
        }
        Random.state = state;
    }
    void OnRenderImage(RenderTexture source, RenderTexture result)
    {
        if (intensity <= .01f || !wet) { Graphics.Blit(source,result); return; }
        wet.SetFloat("_Amount", intensity);
        wet.SetFloat("_Mirror", Mirrors && !Web.Phone && (!Web.On || Web.Level == 0) ? 1:0);
        wet.SetMatrix("_Eye",lens.cameraToWorldMatrix);
        wet.SetMatrix("_ToClip",lens.nonJitteredProjectionMatrix);
        Graphics.Blit(source,result,wet);
    }
    void OnDestroy() { if (wet) Destroy(wet); }
}
