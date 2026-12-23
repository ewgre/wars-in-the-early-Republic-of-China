using UnityEngine;

public enum Fac { Player, Zhi, Feng, Wan, Gui, Dian, Jin, Xibei, Chuan, Yue, Lu, Su, Xiang, Qian, Ma, Xin, Nra, Red, Japan, Bandit, Civil, Police }

/// <summary>每一派都是一個國家：首領、兩名帶兵將領、一位傳奇高手。據點在 ChinaData.cs。首領與將領取自史實人物，言行與戰績是遊戲虛構；傳奇高手全屬虛構。</summary>
public class Nation { public string ruler, motto; public string[] lords; public string legend, legendModel; }

public static class Factions
{
    public const int N = 22;
    /// <summary>第 0 個是玩家自己的派系，打下第一座城後可以改名。</summary>
    public static readonly string[] Name = { "義軍", "直系", "奉系", "皖系", "桂系", "滇系", "晉系", "西北軍", "川軍", "粵系", "魯軍", "東南聯軍", "湘軍", "黔軍", "馬家軍", "新疆軍", "國民革命軍", "紅軍", "日軍", "土匪", "百姓", "巡警" };
    public static readonly string[] Model = { "Farmer", "Warlord", "Fengtian", "Wan", "Guangxi", "Dian", "Jin", "Xibei", "Chuan", "Yue", "Lu", "Su", "Xiang", "Qian", "Majia", "Xinjiang", "Nra", "RedArmy", "Japan", "Bandit", "CivMan", "Police" };
    public static readonly Color[] Color =
    {
        new Color(.95f, .65f, .15f), new Color(.45f, .35f, .62f), new Color(.15f, .5f, .36f), new Color(.15f, .3f, .62f), new Color(.72f, .42f, .18f), new Color(.62f, .55f, .2f), new Color(.55f, .55f, .52f), new Color(.42f, .27f, .16f),
        new Color(.25f, .6f, .65f), new Color(.85f, .5f, .6f), new Color(.5f, .2f, .3f), new Color(.45f, .65f, .8f), new Color(.75f, .35f, .5f), new Color(.3f, .35f, .3f), new Color(.1f, .4f, .2f), new Color(.8f, .7f, .4f),
        new Color(.2f, .45f, .9f), new Color(.8f, .15f, .12f), new Color(.92f, .9f, .82f), new Color(.2f, .16f, .13f), new Color(.6f, .75f, .5f), new Color(.15f, .2f, .35f)
    };
    public static bool Warlord(Fac f) => f >= Fac.Zhi && f <= Fac.Xin;
    public static bool Military(Fac f) => f >= Fac.Zhi && f <= Fac.Japan;

    static Nation Na(string ruler, string l1, string l2, string legend, string lm, string motto) => new Nation { ruler = ruler, lords = new[] { l1, l2 }, legend = legend, legendModel = lm, motto = motto };

    /// <summary>索引 = 陣營編號 - 1</summary>
    public static readonly Nation[] Nations =
    {
        Na("大帥吳佩孚", "靳雲鶚", "田維勤", "莫問", "CivMan", "「我直系的大刀隊，天下誰人不知？」"),
        Na("大帥張作霖", "郭松齡", "楊宇霆", "關山月", "CivGent", "「關外的鐵騎，價錢公道。」"),
        Na("督軍段祺瑞", "徐樹錚", "倪嗣沖", "燕七娘", "CivWoman", "「武力統一，才是正途。」"),
        Na("督軍李宗仁", "白崇禧", "黃紹竑", "趙無極", "Farmer", "「桂軍能打山地仗，吃得了苦。」"),
        Na("督軍唐繼堯", "龍雲", "胡若愚", "花想容", "CivWoman", "「天高皇帝遠，滇軍自有規矩。」"),
        Na("督軍閻錫山", "商震", "傅作義", "老鐵頭", "Farmer", "「保境安民，把帳算清楚最要緊。」"),
        Na("總司令馮玉祥", "張之江", "鹿鍾麟", "仇九", "Bandit", "「風沙裡長大的漢子，不怕死。」"),
        Na("督軍劉湘", "楊森", "劉文輝", "柳無聲", "CivGent", "「出川容易入川難，來了就喝茶。」"),
        Na("督軍陳濟棠", "余漢謀", "李揚敬", "沈驚鴻", "CivWoman", "「粵軍背靠大海，有的是洋槍。」"),
        Na("督軍張宗昌", "褚玉璞", "畢庶澄", "魯大錘", "Bandit", "「俺山東的弟兄，一個頂仨！」"),
        Na("聯帥孫傳芳", "盧香亭", "周蔭人", "顧斜陽", "CivGent", "「東南富庶之地，豈容他人染指。」"),
        Na("省長趙恆惕", "唐生智", "葉開鑫", "楚狂生", "Farmer", "「無湘不成軍，這話不是白說的。」"),
        Na("省長周西成", "王家烈", "毛光翔", "藍蝶衣", "CivWoman", "「天無三日晴，路也難走，坐下歇歇。」"),
        Na("鎮守使馬麒", "馬步芳", "馬鴻賓", "沙中客", "Bandit", "「好馬好刀，在咱們這兒才值錢。」"),
        Na("督軍楊增新", "金樹仁", "樊耀南", "白駝叟", "CivMan", "「關內打得再凶，也別把火燒到天山來。」"),
        Na("總司令蔣中正", "何應欽", "薛岳", "司徒烈", "CivGent", "「統一未竟，正需要人才。」"),
        Na("總司令朱德", "彭德懷", "賀龍", "陸離", "Farmer", "「打土豪、分田地，窮人的隊伍歡迎你。」"),
        Na("司令官黑川", "藤原", "西村", "無明", "CivMan", "")
    };
    public static Nation Of(Fac f) => Nations[(int)f - 1];
}
