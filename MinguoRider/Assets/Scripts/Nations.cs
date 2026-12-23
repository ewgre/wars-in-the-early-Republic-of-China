using UnityEngine;

public enum Fac { Player, Zhi, Feng, Wan, Gui, Dian, Jin, Xibei, Chuan, Yue, Nra, Red, Japan, Bandit, Civil, Police }

/// <summary>每一派都是一個國家：首都、要塞、村莊、督軍、兩名帶兵將領、一位傳奇高手。人物皆為虛構。</summary>
public class Nation
{
    public string cap, fort, village, ruler, motto; public string[] lords; public string legend, legendModel; public Vector2 pos;
}

public static class Factions
{
    public const int N = 16;
    public static readonly string[] Name = { "義軍", "直系", "奉系", "皖系", "桂系", "滇系", "晉系", "西北軍", "川軍", "粵系", "國民革命軍", "紅軍", "日軍", "土匪", "百姓", "巡警" };
    public static readonly string[] Model = { "Farmer", "Warlord", "Fengtian", "Wan", "Guangxi", "Dian", "Jin", "Xibei", "Chuan", "Yue", "Nra", "RedArmy", "Japan", "Bandit", "CivMan", "Police" };
    public static readonly Color[] Color =
    {
        new Color(.95f, .65f, .15f), new Color(.45f, .35f, .62f), new Color(.15f, .5f, .36f), new Color(.15f, .3f, .62f), new Color(.72f, .42f, .18f), new Color(.62f, .55f, .2f), new Color(.55f, .55f, .52f), new Color(.42f, .27f, .16f),
        new Color(.25f, .6f, .65f), new Color(.85f, .5f, .6f), new Color(.2f, .45f, .9f), new Color(.8f, .15f, .12f), new Color(.92f, .9f, .82f), new Color(.2f, .16f, .13f), new Color(.6f, .75f, .5f), new Color(.15f, .2f, .35f)
    };
    public static bool Warlord(Fac f) => f >= Fac.Zhi && f <= Fac.Yue;
    public static bool Military(Fac f) => f >= Fac.Zhi && f <= Fac.Japan;

    static Nation Na(float x, float z, string cap, string fort, string village, string ruler, string l1, string l2, string legend, string lm, string motto) =>
        new Nation { pos = new Vector2(x, z), cap = cap, fort = fort, village = village, ruler = ruler, lords = new[] { l1, l2 }, legend = legend, legendModel = lm, motto = motto };

    /// <summary>索引 = 陣營編號 - 1</summary>
    public static readonly Nation[] Nations =
    {
        Na(-200, 0, "臨河城", "虎踞營", "青石村", "大帥曹鎮山", "吳定邦", "馮守義", "莫問", "CivMan", "「我直系的大刀隊，天下誰人不知？」"),
        Na(600, 500, "盛安城", "長白營", "榆樹屯", "大帥張霸川", "郭雲龍", "韓鐵城", "關山月", "CivGent", "「關外的鐵騎，價錢公道。」"),
        Na(200, 0, "廬陽城", "淮口營", "柳家莊", "督軍段承武", "倪錦堂", "徐伯年", "燕七娘", "CivWoman", "「武力統一，才是正途。」"),
        Na(-200, -500, "柳江城", "桂山碉寨", "石橋村", "督軍陸嘯南", "黃石虎", "白嶺山", "趙無極", "Farmer", "「桂軍能打山地仗，吃得了苦。」"),
        Na(-600, -500, "昆池城", "蒼山營", "茶花寨", "督軍唐嘯雲", "龍在田", "楊烈", "花想容", "CivWoman", "「天高皇帝遠，滇軍自有規矩。」"),
        Na(200, 500, "并原城", "雁門營", "杏花村", "督軍閻百福", "傅長安", "商啟明", "老鐵頭", "Farmer", "「保境安民，把帳算清楚最要緊。」"),
        Na(-600, 500, "朔風城", "黃沙營", "沙棗村", "總司令馬奔雷", "馬踏雪", "石敢當", "仇九", "Bandit", "「風沙裡長大的漢子，不怕死。」"),
        Na(-600, 0, "錦官城", "劍門營", "竹溪村", "督軍劉西嶺", "楊子江", "鄧九如", "柳無聲", "CivGent", "「出川容易入川難，來了就喝茶。」"),
        Na(200, -500, "珠江城", "虎門營", "荔灣村", "督軍陳濟川", "李沙舟", "許海濤", "沈驚鴻", "CivWoman", "「粵軍背靠大海，有的是洋槍。」"),
        Na(600, -500, "南都", "鐘山營", "河口村", "總指揮何秉鈞", "顧維漢", "薛長風", "司徒烈", "CivGent", "「統一未竟，正需要人才。」"),
        Na(-200, 500, "紅都", "紅岩山寨", "梨樹坪", "政委方明遠", "彭大山", "賀青松", "陸離", "Farmer", "「打土豪、分田地，窮人的隊伍歡迎你。」"),
        Na(600, 0, "租界港", "海港要塞", "漁港村", "司令官黑川", "藤原", "西村", "無明", "CivMan", "")
    };
    public static Nation Of(Fac f) => Nations[(int)f - 1];
}
