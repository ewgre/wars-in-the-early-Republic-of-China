using UnityEngine;

public enum Fac { Player, Zhi, Feng, Wan, Gui, Dian, Jin, Xibei, Chuan, Yue, Lu, Su, Xiang, Qian, Ma, Xin, Nra, Red, Japan, Bandit, Civil, Police }

/// <summary>每一派都是一個國家：首領、兩名帶兵將領、一位傳奇高手。據點在 ChinaData.cs。首領與將領取自史實人物，言行與戰績是遊戲虛構；傳奇高手全屬虛構。</summary>
public class Nation { public string ruler, motto; public string[] lords; public string legend, legendModel; }

public static class Factions
{
    public const int N = 22;
    /// <summary>第 0 個是玩家自己的派系，打下第一座城後可以改名。</summary>
    public static readonly string[] Name = { "義軍", "直系", "奉系", "皖系", "桂系", "滇系", "晉系", "西北軍", "川軍", "粵系", "魯軍", "東南聯軍", "湘軍", "黔軍", "馬家軍", "新疆軍", "國民革命軍", "共軍", "日軍", "土匪", "百姓", "巡警" };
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
        Na("前總理段祺瑞", "徐樹錚", "倪嗣沖", "燕七娘", "CivWoman", "「武力統一，才是正途。」"),
        Na("總司令李宗仁", "白崇禧", "黃紹竑", "趙無極", "Farmer", "「桂軍能打山地仗，吃得了苦。」"),
        Na("督軍唐繼堯", "龍雲", "胡若愚", "花想容", "CivWoman", "「天高皇帝遠，滇軍自有規矩。」"),
        Na("督軍閻錫山", "商震", "傅作義", "老鐵頭", "Farmer", "「保境安民，把帳算清楚最要緊。」"),
        Na("總司令馮玉祥", "張之江", "鹿鍾麟", "仇九", "Bandit", "「風沙裡長大的漢子，不怕死。」"),
        Na("總司令劉湘", "楊森", "劉文輝", "柳無聲", "CivGent", "「出川容易入川難，來了就喝茶。」"),
        Na("總司令陳濟棠", "余漢謀", "李揚敬", "沈驚鴻", "CivWoman", "「粵軍背靠大海，有的是洋槍。」"),
        Na("督辦張宗昌", "褚玉璞", "畢庶澄", "魯大錘", "Bandit", "「俺山東的弟兄，一個頂仨！」"),
        Na("聯帥孫傳芳", "盧香亭", "周蔭人", "顧斜陽", "CivGent", "「東南富庶之地，豈容他人染指。」"),
        Na("省長趙恆惕", "唐生智", "葉開鑫", "楚狂生", "Farmer", "「無湘不成軍，這話不是白說的。」"),
        Na("省長周西成", "王家烈", "毛光翔", "藍蝶衣", "CivWoman", "「天無三日晴，路也難走，坐下歇歇。」"),
        Na("鎮守使馬麒", "馬步芳", "馬鴻賓", "沙中客", "Bandit", "「好馬好刀，在咱們這兒才值錢。」"),
        Na("督軍楊增新", "金樹仁", "樊耀南", "白駝叟", "CivMan", "「關內打得再凶，也別把火燒到天山來。」"),
        Na("總司令蔣中正", "何應欽", "薛岳", "司徒烈", "CivGent", "「統一未竟，正需要人才。」"),
        Na("總司令朱德", "彭德懷", "賀龍", "陸離", "Farmer", "「打土豪、分田地，窮人的隊伍歡迎你。」"),
        Na("司令官黑川", "藤原", "西村", "無明", "CivMan", "")
    };
    /// <summary>首領的出身經歷（史實）。</summary>
    public static readonly string[] Past =
    {
        "山東蓬萊人，秀才出身，後投筆從戎，讀保定的陸軍學堂。人稱「玉帥」，坐鎮洛陽練兵。",
        "奉天海城人，綠林出身，受招安後一路做到東三省巡閱使。自辦兵工廠，人稱「大帥」。",
        "安徽合肥人，北洋武備學堂砲科畢業，留學德國學砲兵。三次組閣，借日本的錢編練參戰軍。",
        "廣西臨桂人，廣西陸軍速成學堂畢業，從排長打起，收服各路自治軍統一廣西。",
        "雲南會澤人，日本陸軍士官學校畢業。護國討袁的發起人之一，長年主政雲南。",
        "山西五台人，日本陸軍士官學校畢業。辛亥以來一直守著山西，會算帳，不輕易出兵。",
        "祖籍安徽巢縣，行伍出身，從小兵一級級升上來。治軍嚴，官兵同吃同住。",
        "四川大邑人，四川陸軍速成學堂畢業。川軍各部各占防區、連年混戰，他和楊森、劉文輝時打時和。",
        "廣東防城人，廣東陸軍速成學校畢業，從粵軍排長做起，後來主政廣東。",
        "山東掖縣人，少年闖關東，在海參崴當過工頭。投奔張作霖，靠奉系撐腰督辦山東，部下收了一整隊白俄兵。",
        "山東歷城人，日本陸軍士官學校畢業。直系出身，先據福建、浙江，民國十四年自任東南五省聯軍總司令。",
        "湖南衡山人，日本陸軍士官學校砲科畢業。主張聯省自治，頒行了湖南省憲法。",
        "貴州桐梓人，貴州講武學堂畢業。主政貴州時修了省裡第一條公路。",
        "甘肅臨夏人，出身馬家將門，任寧海鎮守使，開馬氏在青海的基業。",
        "雲南蒙自人，前清進士，文官出身。主政新疆十七年，封關自守，不捲入關內的仗。",
        "浙江奉化人，保定陸軍學堂肄業，留日入振武學校。黃埔軍校校長，率軍北伐。",
        "四川儀隴人，雲南陸軍講武堂畢業，當過滇軍旅長，後赴德國留學。",
        "關東軍的駐屯司令官。"
    };
    public static Nation Of(Fac f) => Nations[(int)f - 1];
}
