using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>有名有姓的人各有自己的長相：夥伴、傳奇高手、各派首領。臉照史料的特徵捏，不套別人的照片。</summary>
public class Persona
{
    public int[] face; public float[] shape; public int[] worn; public Color coat = Color.white; public float tall = 1;
    // 臉：性別 膚色 髮型 髮色 鬍子；形狀：臉寬 下巴 臉長 鼻子 眼睛
    static Persona P(int sex, int skin, int hair, int tone, int beard, float w, float c, float l, float n, float e, Color coat, float tall = 1, params int[] worn) => new Persona { face = new[] { sex, skin, hair, tone, beard, 0 }, shape = new[] { w, c, l, n, e }, coat = coat, tall = tall, worn = Full(worn) };
    static int[] Full(int[] g) { var w = new[] { -1, -1, -1, -1, -1 }; foreach (int k in g) w[Gear.All[k].slot] = k; return w; }
    static readonly Color Brown = new Color(2f, 1.1f, .5f), Moss = new Color(1.3f, 1.35f, .55f), Wine = new Color(2.2f, .7f, .45f), Ash = new Color(2.4f, 2f, 1.35f), Ink = new Color(.55f, .5f, .4f), Sand = new Color(3f, 2.1f, 1.05f), Plum = new Color(1.7f, .75f, .9f), Snow = new Color(3.6f, 3.1f, 2.1f), Teal = new Color(.8f, 1.5f, .9f), None = Color.white;
    static readonly Dictionary<string, Persona> all = new Dictionary<string, Persona>
    {
        // 夥伴（穿戴跟著玩家給的裝備）
        { "沈鐵山", P(0, 2, 0, 0, 3, .7f, .8f, -.1f, .5f, -.2f, Brown, 1.07f) }, { "陸青禾", P(1, 0, 3, 0, 0, -.3f, -.4f, 0, -.2f, .5f, Teal, .98f) }, { "馬三刀", P(0, 3, 1, 1, 1, .1f, .3f, .3f, .6f, -.3f, Wine) },
        { "顧文彬", P(0, 1, 2, 0, 0, -.4f, -.2f, .2f, 0, .2f, Ash) }, { "韋阿虎", P(0, 3, 1, 0, 0, .9f, .9f, -.3f, .4f, -.4f, Moss, 1.03f) }, { "白老九", P(0, 0, 2, 0, 1, -.8f, -.5f, .4f, .1f, -.5f, Ink, .98f) },
        // 傳奇高手
        { "莫問", P(0, 0, 5, 2, 2, -.4f, -.2f, .4f, .2f, -.3f, Ash) }, { "關山月", P(0, 2, 1, 0, 3, .3f, .5f, .1f, .4f, 0, Brown, 1.04f, 25, 16) }, { "燕七娘", P(1, 0, 4, 0, 0, -.2f, -.3f, .1f, 0, .3f, Wine, 1, 8) }, { "趙無極", P(0, 2, 1, 1, 0, .4f, .3f, 0, .3f, 0, Moss, 1, 26, 0) },
        { "花想容", P(1, 1, 5, 0, 0, -.4f, -.5f, 0, -.3f, .6f, Plum) }, { "老鐵頭", P(0, 3, 0, 3, 3, .8f, .6f, -.2f, .6f, -.3f, Brown, 1.02f, 9) }, { "仇九", P(0, 3, 1, 0, 3, .2f, .7f, .2f, .5f, -.4f, Ink, 1.02f, 4) }, { "柳無聲", P(0, 1, 5, 0, 0, -.6f, -.3f, .3f, 0, -.1f, Snow) },
        { "沈驚鴻", P(1, 2, 3, 0, 0, 0, -.2f, 0, .1f, .3f, Teal, 1, 14) }, { "魯大錘", P(0, 2, 0, 0, 3, 1, 1, -.2f, .7f, -.2f, Wine, 1.08f, 4, 9) }, { "顧斜陽", P(0, 1, 2, 2, 1, -.3f, 0, .3f, .1f, 0, Ink) }, { "楚狂生", P(0, 0, 5, 0, 2, 0, .1f, .2f, .3f, .1f, Wine) },
        { "藍蝶衣", P(1, 0, 4, 4, 0, -.3f, -.4f, -.1f, -.1f, .5f, None, .98f) }, { "沙中客", P(0, 3, 1, 1, 2, -.1f, .2f, .4f, .8f, -.3f, Sand, 1, 24, 18) }, { "白駝叟", P(0, 4, 5, 3, 2, 0, -.2f, .5f, .5f, -.4f, Sand, .98f, 24) }, { "司徒烈", P(0, 0, 2, 0, 1, .2f, .4f, .1f, .2f, 0, Moss) },
        { "陸離", P(0, 2, 1, 0, 0, 0, 0, .1f, .1f, .2f, Ash, 1, 20) }, { "無明", P(0, 1, 0, 0, 2, -.2f, .1f, .2f, 0, -.5f, Ink) },
        // 各派首領（穿自己的軍服，只換頭）
        { "吳佩孚", P(0, 4, 1, 1, 1, -.2f, -.1f, .3f, .2f, .1f, None) }, { "張作霖", P(0, 0, 0, 0, 1, -.4f, -.4f, .1f, -.1f, .2f, None, .95f) }, { "段祺瑞", P(0, 0, 0, 2, 1, .1f, .1f, .3f, .3f, -.2f, None) }, { "李宗仁", P(0, 2, 1, 0, 0, .5f, .7f, 0, .4f, 0, None) }, { "唐繼堯", P(0, 1, 2, 0, 1, .2f, .1f, 0, 0, .2f, None) }, { "閻錫山", P(0, 0, 1, 0, 1, .8f, .4f, -.1f, .3f, -.2f, None) },
        { "馮玉祥", P(0, 2, 0, 0, 0, 1, .9f, 0, .5f, -.1f, None, 1.08f) }, { "劉湘", P(0, 0, 1, 0, 0, .6f, .3f, .1f, .2f, 0, None, 1.03f) }, { "陳濟棠", P(0, 2, 2, 0, 0, .2f, .1f, 0, .4f, 0, None) }, { "張宗昌", P(0, 2, 1, 0, 1, .7f, .8f, .4f, .6f, -.1f, None, 1.12f) }, { "孫傳芳", P(0, 0, 0, 0, 0, .1f, .2f, .1f, .1f, .1f, None) }, { "趙恆惕", P(0, 0, 1, 0, 1, -.1f, 0, .2f, 0, 0, None) },
        { "周西成", P(0, 2, 1, 0, 0, 0, .2f, -.1f, .2f, -.2f, None, .98f) }, { "馬麒", P(0, 4, 0, 2, 3, .2f, .2f, .5f, .7f, -.1f, None, 1.03f) }, { "楊增新", P(0, 0, 0, 3, 2, -.2f, -.2f, .4f, .2f, -.2f, None) }, { "蔣中正", P(0, 1, 0, 0, 1, -.4f, -.1f, .4f, .2f, 0, None) }, { "朱德", P(0, 3, 1, 0, 0, .7f, .5f, .1f, .7f, 0, None) }, { "黑川", P(0, 1, 1, 0, 1, 0, .1f, 0, 0, -.3f, None, .97f) }
    };
    public static Persona Of(string title)
    {
        if (string.IsNullOrEmpty(title)) return null; if (all.TryGetValue(title, out var p)) return p; foreach (var x in all) if (title.EndsWith(x.Key)) return x.Value; return null;
    }
    /// <summary>沒有名號的隨從：照號碼分一張臉。</summary>
    public static Persona Any(int k) { var r = new System.Random(k); float F() => (float)r.NextDouble() * 1.6f - .8f; return P(0, r.Next(5), r.Next(1, 3), r.Next(3), r.Next(4), F(), F(), F(), F(), F() * .6f, new[] { Brown, Moss, Ash, Ink, Sand }[r.Next(5)]); }
}

public partial class Npc
{
    HeroLook look; public HeroLook Look => look; Persona self; public string Known;
    /// <summary>依名字換上自己的長相。kitted：夥伴的穿戴由玩家決定。</summary>
    public void Become(string name)
    {
        if (!suit) return; Known = name; self = Persona.Of(name); if (self == null) { if (suit.Kind >= 0) return; self = Persona.Any(GetInstanceID()); }
        if (suit.Kind >= 0) { if (Uniform.Fine) { look = HeroLook.On(suit, true); suit.Beheaded = true; look.Looks(self); suit.Portrait(look); } }
        else { if (!look) look = HeroLook.On(suit, false); look.Looks(self); look.Wear(self.worn, false); }
        Art.SetLayer(gameObject, Art.ActorLayer); rends = GetComponentsInChildren<Renderer>();
    }
}