using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>各派系的兵種特色：體力、傷害、防禦、速度、準度、近戰、騎兵比例、招募價，以及愛用的武器。</summary>
public class Trait
{
    public string note; public float hp = 1, dmg = 1, armor = 1, speed = 1, aim = 1, melee = 1, cav = .1f, cost = 1;
    public int[] arms, goods; public float[] odds;      // arms 是武器編號，odds 是比例；goods 是當地商人才有的武器

    /// <summary>armor 是受到的傷害倍率（越小越耐打），aim 是散布倍率（越小越準）。mix：武器編號, 比例, 武器編號, 比例…</summary>
    static Trait T(string note, float hp, float dmg, float armor, float speed, float aim, float melee, float cav, float cost, int[] goods, params float[] mix) => new Trait
    {
        note = note, hp = hp, dmg = dmg, armor = armor, speed = speed, aim = aim, melee = melee, cav = cav, cost = cost, goods = goods,
        arms = mix.Where((_, i) => i % 2 == 0).Select(x => (int)x).ToArray(), odds = mix.Where((_, i) => i % 2 == 1).ToArray()
    };

    static readonly int[] None = { 25, 28 };
    /// <summary>索引 = 陣營編號</summary>
    public static readonly Trait[] All =
    {
        T("什麼人都有，不好不壞", 1, 1, 1, 1, 1, 1, .1f, 1, new[] { 25, 28, 36 }, 2, .44f, 0, .2f, 1, .2f, 36, .07f, 25, .09f),
        T("苗刀營：大刀苗刀傷害高，槍少", 1.08f, 1, 1, 1.02f, 1.1f, 1.35f, .1f, 1, new[] { 40, 28 }, 0, .31f, 40, .24f, 2, .37f, 39, .08f),
        T("關外鐵騎：騎兵多，用自家兵工廠的遼十三式，配有機槍", 1, 1.08f, .95f, 1, 1, 1.05f, .45f, 1.15f, new[] { 32, 27, 37 }, 32, .72f, 27, .1f, 37, .18f),
        T("參戰軍：日本借款換來的三八式，槍法最準，身子單薄", .92f, 1, 1.05f, 1, .6f, .9f, .1f, 1.1f, new[] { 24, 28 }, 24, .4f, 2, .42f, 28, .18f),
        T("山地狼兵：最能扛，長兵器多", 1.45f, .92f, 1, 1.05f, 1.15f, 1.1f, .05f, 1.1f, new[] { 22, 23, 34 }, 2, .33f, 34, .12f, 1, .22f, 23, .18f, 22, .15f),
        T("高原快腿：法國槍從越南進來，跑得快，打了就走", 1.02f, 1, 1, 1.22f, .85f, 1, .1f, 1, new[] { 34, 28 }, 34, .62f, 2, .2f, 28, .18f),
        T("重裝守軍：防禦最硬，走得慢，太原自造湯姆生", 1.05f, .95f, .66f, .86f, 1, 1, .05f, 1.2f, new[] { 35, 22 }, 2, .7f, 35, .14f, 0, .16f),
        T("西北刀客：近戰傷害最高，騎兵多，用蘇聯援助的水連珠，槍法差", 1.1f, 1, 1.08f, 1.08f, 1.4f, 1.6f, .35f, 1.05f, new[] { 31, 21, 23 }, 0, .54f, 21, .14f, 31, .32f),
        T("裝備破舊、體格瘦弱，但招募最便宜", .85f, .85f, 1.08f, 1.05f, 1.25f, 1, .05f, .55f, new[] { 36, 22, 25 }, 22, .24f, 1, .18f, 2, .36f, 36, .1f, 25, .12f),
        T("洋槍隊：火力猛、連發槍多，但不耐打", .82f, 1.12f, 1.12f, 1, .95f, .85f, .05f, 1.3f, new[] { 26, 41, 39 }, 2, .33f, 41, .24f, 26, .25f, 39, .18f),
        T("魯軍：人高馬大，收編白俄兵帶來水連珠，軍紀鬆散", 1.2f, 1.02f, 1.06f, .96f, 1.2f, 1.25f, .12f, .85f, new[] { 21, 31 }, 0, .38f, 21, .12f, 31, .2f, 2, .22f, 3, .08f),
        T("五省聯軍：新式裝備，槍法好，不擅肉搏", .95f, 1.05f, 1, 1, .75f, .8f, .06f, 1.2f, new[] { 41, 26, 39 }, 2, .46f, 41, .28f, 26, .12f, 39, .14f),
        T("湘軍：吃苦耐勞，肉搏勇猛，價錢公道", 1.15f, 1, .98f, 1.04f, 1.05f, 1.25f, .05f, .9f, new[] { 23, 25 }, 2, .55f, 1, .17f, 23, .08f, 0, .2f),
        T("黔軍：翻山越嶺如履平地，還在用抬槍土砲", .95f, .92f, 1.04f, 1.2f, 1.1f, 1.05f, .03f, .6f, new[] { 36, 22, 25 }, 36, .16f, 25, .16f, 2, .33f, 1, .2f, 0, .15f),
        T("馬家軍：騎兵最多，馬刀衝鋒最凶", 1.12f, 1.05f, 1, 1.05f, 1.2f, 1.45f, .65f, 1.15f, new[] { 37, 41 }, 37, .55f, 41, .15f, 2, .3f),
        T("新疆軍：大漠騎手，耐力好，火器多是俄國貨", 1.18f, .95f, 1, 1.06f, 1.1f, 1.15f, .5f, .8f, new[] { 37, 31, 25 }, 37, .36f, 1, .18f, 25, .14f, 31, .32f),
        T("正規軍：中正式步槍、德式鋼盔，樣樣都好，招募價高", 1.12f, 1.1f, .94f, 1, .82f, 1, .08f, 1.4f, new[] { 33, 26, 27 }, 33, .7f, 27, .12f, 3, .18f),
        T("游擊戰士：腳程快、意志強，彈藥少", 1.2f, .95f, 1, 1.18f, 1.05f, 1.15f, .05f, .75f, new[] { 31, 22, 36 }, 2, .34f, 31, .18f, 1, .25f, 36, .08f, 0, .15f),
        T("全國最強的軍隊：火力、體力、防禦、槍法樣樣頂尖，招募也最貴", 1.4f, 1.7f, .7f, 1.1f, .62f, 1.4f, .08f, 3.5f, new[] { 20, 24, 29, 38 }, 24, .66f, 20, .16f, 29, .1f, 38, .08f),
        T("烏合之眾", .78f, .95f, 1.05f, 1, 1.25f, 1.05f, .1f, 1, None, 0, .33f, 21, .12f, 3, .2f, 2, .16f, 25, .11f, 36, .08f)
    };
    public static Trait Of(Fac f) => (int)f < All.Length ? All[(int)f] : All[0];

    public Weapon Pick() { float r = Random.value * odds.Sum(); for (int i = 0; i < arms.Length; i++) if ((r -= odds[i]) <= 0) return Weapon.All[arms[i]]; return Weapon.All[arms[0]]; }
    // ---- 練到最高的樣子：每一派的王牌稱號、專用武器、最高階級都不同
    static readonly string[] AceName = { "鄉勇頭目", "大刀敢死隊", "關外鐵騎", "新軍教導隊", "狼兵死士", "高原飛軍", "重裝近衛", "破風刀客", "袍哥弟兄", "洋槍標兵", "響馬好漢", "模範射手", "湘勇親兵", "山地嚮導", "馬刀親兵", "大漠遊騎", "德械精銳", "赤色尖兵", "櫻花近衛", "山寨悍匪" };
    // ---- 兵種的武器是固定的：同一派、同一兵種、同一階級拿的都一樣，升級就換更好的。欄位是新兵、老兵、精銳、王牌
    static readonly int[][] Foot = { new[] { 2, 6, 26, 27 }, new[] { 2, 6, 26, 27 }, new[] { 2, 32, 26, 27 }, new[] { 2, 24, 26, 27 }, new[] { 2, 6, 26, 27 }, new[] { 34, 6, 26, 27 }, new[] { 2, 6, 35, 27 }, new[] { 2, 31, 26, 27 }, new[] { 2, 6, 26, 26 }, new[] { 2, 41, 26, 27 }, new[] { 2, 31, 26, 27 }, new[] { 2, 41, 26, 27 }, new[] { 2, 6, 26, 27 }, new[] { 2, 6, 26, 26 }, new[] { 2, 41, 26, 27 }, new[] { 2, 31, 26, 27 }, new[] { 33, 6, 26, 27 }, new[] { 2, 31, 26, 27 }, new[] { 24, 24, 38, 38 }, new[] { 2, 6, 26, 26 } };
    /// <summary>近戰出名的幾派，精兵拿冷兵器；其他派的精兵比步兵早一階拿到連發槍。</summary>
    static readonly Dictionary<int, int[]> Blade = new Dictionary<int, int[]> { [1] = new[] { 0, 4, 40, 40 }, [4] = new[] { 1, 5, 23, 23 }, [7] = new[] { 0, 4, 23, 23 }, [10] = new[] { 21, 21, 23, 23 }, [14] = new[] { 37, 4, 40, 40 } };
    static readonly int[] Ride = { 37, 3, 7, 26 }, Sabre = { 0, 37, 40, 40 }, Guard = { 3, 7, 26, 35 };
    /// <summary>這名士兵該拿什麼武器。隊長一定有連發槍；騎馬的不拿機槍。</summary>
    public static int ArmOf(int f, int kind, int rank, bool mounted, bool cap = false)
    {
        f = Ix(f); rank = Mathf.Clamp(rank, 0, 3); int smg = f == 6 ? 35 : f == 18 && !mounted ? 38 : 26, id;
        if (kind == 1) id = f == 7 || f == 14 || f == 15 ? Sabre[rank] : Ride[rank]; else if (kind == 2) id = Guard[rank];
        else if (kind == 3) id = Blade.TryGetValue(f, out var b) ? b[rank] : f == 18 ? new[] { 24, 24, 38, 38 }[rank] : new[] { Foot[f][1], smg, smg, 27 }[rank]; else id = Foot[f][rank];
        if (mounted && Weapon.All[id].Heavy) id = f == 6 ? 35 : 26; return cap && !Weapon.All[id].auto ? smg : id;
    }
    /// <summary>雜牌軍底子差，最多練到精銳；正規的軍隊才出得了王牌。</summary>
    static readonly int[] Top = { 2, 3, 3, 3, 3, 3, 3, 3, 2, 3, 3, 3, 3, 2, 3, 3, 3, 3, 3, 1 };
    static int Ix(int f) => f < All.Length ? f : 0;
    public static int TopRank(int f) => Top[Ix(f)]; public static string Ace(int f) => AceName[Ix(f)];
    /// <summary>升一階：各派往自己的長處長，所以最後練出來的兵都不一樣。</summary>
    public void Grow(ref float h, ref float d, ref float a, ref float s, ref float m)
    { h *= 1.18f + (hp - 1) * .3f; d *= 1.11f + (dmg - 1) * .3f; a *= .94f + (armor - 1) * .15f; s *= .9f + (aim - 1) * .15f; m *= 1 + (melee - 1) * .2f; }
    /// <summary>兵種的底子：體力、傷害。0 步兵 1 騎兵 2 傘騎 3 精兵</summary>
    public static (float, float) Base(int kind) => kind == 1 ? (105, 1.08f) : kind == 2 ? (170, 1.25f) : kind == 3 ? (175, 1.3f) : (90, 1);
    /// <summary>給玩家看的戰力，普通新兵大約 100。</summary>
    public static int Might(int key)
    {
        var t = All[Ix(key / 100)]; var (h, d) = Base(key / 10 % 10); h *= t.hp; d *= t.dmg; float a = t.armor, s = t.aim, m = t.melee; for (int i = 0; i < key % 10; i++) t.Grow(ref h, ref d, ref a, ref s, ref m);
        return Mathf.RoundToInt(100 * Mathf.Sqrt(h / 90 / a * d * (.5f + .3f * m + .2f / s) * (.7f + .3f * t.speed)));
    }

    /// <summary>騎兵不拿笨重的長槍械。</summary>
    public Weapon PickMounted() { for (int i = 0; i < 6; i++) { var w = Pick(); if (!w.Heavy && w.Id != 22 && w.Id != 36) return w; } return Weapon.Dadao; }

    /// <summary>base 體力與傷害倍率乘上派系特色。</summary>
    public void Apply(Npc n, float baseHp, float baseDmg = 1)
    {
        // 歷史大勢會讓這一派變強或變弱
        float e = Chronicle.Era((Fac)System.Array.IndexOf(All, this)); n.maxHp = n.hp = Mathf.Round(baseHp * hp * e); n.dmgMul = baseDmg * dmg * (1 + e) / 2 * Game.Forge((Fac)System.Array.IndexOf(All, this)); n.armor = armor; n.speedMul = speed; n.aimMul = aim; n.meleeMul = melee;
    }
}

/// <summary>人物頭上的派系徽章。</summary>
public partial class HUD
{
    public static readonly string[] BadgeChar = { "義", "直", "奉", "皖", "桂", "滇", "晉", "西", "川", "粵", "魯", "東", "湘", "黔", "馬", "新", "國", "共", "日", "匪" };
    readonly Texture2D[] badge = new Texture2D[BadgeChar.Length]; readonly Dictionary<Npc, (float t, bool see)> seen = new Dictionary<Npc, (float, bool)>();

    static Texture2D MakeBadge(Color c)
    {
        const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        // 盾形：上半方、下半收尖；外圈金邊
        float D(float x, float y) { float w = y > -.1f ? .86f : .86f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((-.1f - y) / .86f, 2))); return Mathf.Min(w - Mathf.Abs(x), .9f - y, y + .97f); }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            float x = (i + .5f) / n * 2 - 1, y = (j + .5f) / n * 2 - 1, d = D(x, y); var k = d < .05f ? Ink : d < .17f ? Gold : c * (.82f + .22f * (y * .5f + .5f)); k.a = Mathf.Clamp01(d * n / 2 + .5f); t.SetPixel(i, j, k);
        }
        t.Apply(); return t;
    }

    void DrawBadge(int f, float cx, float cy, float size, float alpha)
    {
        if (!badge[f]) badge[f] = MakeBadge(Factions.Color[f]); var c = Factions.Color[f]; bool light = c.r * .3f + c.g * .6f + c.b * .1f > .6f;
        GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(new Rect(cx - size / 2, cy - size / 2, size, size), badge[f]); GUI.color = Color.white;
        int fs = small.fontSize; small.fontSize = Mathf.RoundToInt(size * .52f); small.alignment = TextAnchor.MiddleCenter; Lang.Raw = true; Label(cx - size, cy - size / 2 - 1, size * 2, size * .94f, BadgeChar[f], small, light ? new Color(.55f, .08f, .05f, alpha) : new Color(1, .97f, .88f, alpha)); Lang.Raw = false; small.fontSize = fs; small.alignment = TextAnchor.UpperLeft;
    }

    void Badges(Player p)
    {
        var cam = Camera.main; float s = HUD.Scale; var eye = cam.transform.position; if (seen.Count > 400) seen.Clear();
        foreach (var a in Actor.All)
        {
            if (!(a is Npc n) || n.dead || (int)n.fac >= BadgeChar.Length || n.w == null) continue;
            float d = Vector3.Distance(n.transform.position, eye); if (d > (n.follower && Game.I.party.Count > 30 ? 14 : 60) || d < 1.5f) continue;      // 帶大部隊時自己人只標近的，畫面不會全是徽章
            var top = n.transform.position + Vector3.up * (n.Mounted ? 2.95f : 2.12f); var v = cam.WorldToScreenPoint(top); if (v.z < 0) continue;
            if (!seen.TryGetValue(n, out var k) || Time.unscaledTime - k.t > .35f) seen[n] = k = (Time.unscaledTime + Random.value * .1f, !Physics.Linecast(eye, top, Art.StaticMask));
            if (!k.see || n.ocean==1) continue; float size = Mathf.Lerp(34, 18, d / 45); bool named = n.title != null && d < 22 || n.army != null && n.title != null;
            DrawBadge((int)n.fac, v.x / s, H - v.y / s - size * .5f - (named ? 26 : 0), size, Mathf.Clamp01((60 - d) / 12));
        }
    }
}
