using System.Collections.Generic;

namespace LiteTrans;

/// <summary>
/// 游戏内现有名称字典库，用于提供文风参考。
/// 包含物品和技能的分类示例名称。
/// </summary>
public static class GameNameDictionary
{
    private static readonly Random _random = new();
    private static readonly List<string> _allItemNames;
    private static readonly List<string> _allSkillNames;

    static GameNameDictionary()
    {
        _allItemNames = new List<string>();
        foreach (var category in ItemNames.Values)
        {
            _allItemNames.AddRange(category);
        }

        _allSkillNames = new List<string>();
        foreach (var profession in SkillNames.Values)
        {
            _allSkillNames.AddRange(profession);
        }
    }
    /// <summary>
    /// 物品名称字典，按类别组织
    /// </summary>
    public static readonly Dictionary<string, List<string>> ItemNames = new()
    {
        ["战纹"] = new List<string>
        {
            "卓越龙王战纹",
            "神圣天使战纹",
            "暗影魔王战纹",
            "火焰凤凰战纹",
            "冰霜巨龙战纹",
            "雷霆风暴战纹",
            "大地守护战纹",
            "光明审判战纹"
        },

        ["消耗品"] = new List<string>
        {
            "生命药水",
            "魔法药水",
            "体力药剂",
            "速度药水",
            "力量药剂",
            "敏捷药水",
            "智力药水",
            "幸运药水"
        },

        ["翅膀"] = new List<string>
        {
            "天使之翼",
            "恶魔之翼",
            "凤凰之翼",
            "龙翼",
            "蝴蝶之翼",
            "风暴之翼",
            "光明之翼",
            "黑暗之翼"
        },

        ["武器"] = new List<string>
        {
            "卓越龙王剑",
            "神圣天使杖",
            "暗影魔王斧",
            "火焰凤凰弓",
            "冰霜巨龙锤",
            "雷霆风暴枪",
            "大地守护盾",
            "光明审判刃"
        },

        ["防具"] = new List<string>
        {
            "卓越龙王甲",
            "神圣天使袍",
            "暗影魔王铠",
            "火焰凤凰衣",
            "冰霜巨龙盔",
            "雷霆风暴靴",
            "大地守护手套",
            "光明审判肩甲"
        },

        ["饰品"] = new List<string>
        {
            "卓越龙王戒指",
            "神圣天使项链",
            "暗影魔王手镯",
            "火焰凤凰耳环",
            "冰霜巨龙腰带",
            "雷霆风暴护符",
            "大地守护徽章",
            "光明审判勋章"
        },

        ["坐骑"] = new List<string>
        {
            "卓越龙王坐骑",
            "神圣天使独角兽",
            "暗影魔王梦魇",
            "火焰凤凰战马",
            "冰霜巨龙雪狼",
            "雷霆风暴狮鹫",
            "大地守护猛犸",
            "光明审判天马"
        },

        ["宠物"] = new List<string>
        {
            "卓越龙王幼龙",
            "神圣天使小精灵",
            "暗影魔王小恶魔",
            "火焰凤凰雏鸟",
            "冰霜巨龙雪狐",
            "雷霆风暴雷鹰",
            "大地守护熊崽",
            "光明审判圣鸽"
        }
    };

    /// <summary>
    /// 技能名称字典，按职业组织
    /// </summary>
    public static readonly Dictionary<string, List<string>> SkillNames = new()
    {
        ["战士"] = new List<string>
        {
            "狂暴斩击",
            "力量冲击",
            "防御壁垒",
            "冲锋陷阵",
            "旋风斩",
            "大地践踏",
            "铁壁防御",
            "怒火爆发"
        },

        ["法师"] = new List<string>
        {
            "火球术",
            "冰霜箭",
            "雷霆风暴",
            "魔法护盾",
            "连锁闪电",
            "火焰风暴",
            "寒冰屏障",
            "奥术飞弹"
        },

        ["弓箭手"] = new List<string>
        {
            "精准射击",
            "多重箭",
            "冰霜箭雨",
            "火焰箭",
            "穿透射击",
            "追踪箭",
            "爆炸箭",
            "风之箭"
        },

        ["道士"] = new List<string>
        {
            "治愈术",
            "灵魂火符",
            "神圣护盾",
            "复活术",
            "诅咒术",
            "祝福术",
            "灵魂召唤",
            "净化术"
        },

        ["刺客"] = new List<string>
        {
            "影袭",
            "毒刃",
            "隐身术",
            "闪击",
            "背刺",
            "连击",
            "潜行",
            "致命一击"
        },

        ["召唤师"] = new List<string>
        {
            "召唤骷髅",
            "召唤天使",
            "召唤恶魔",
            "召唤元素",
            "灵魂链接",
            "群体召唤",
            "契约绑定",
            "灵魂控制"
        },

        ["骑士"] = new List<string>
        {
            "圣光审判",
            "神圣护佑",
            "十字军打击",
            "正义之锤",
            "守护天使",
            "神圣风暴",
            "信仰之力",
            "救赎之光"
        },

        ["火枪手"] = new List<string>
        {
            "爆破弹",
            "穿甲弹",
            "冰冻弹",
            "火焰弹",
            "连发射击",
            "狙击",
            "散射",
            "追踪弹"
        }
    };

    /// <summary>
    /// 获取指定类别的物品名称示例
    /// </summary>
    public static List<string> GetItemNames(string category)
    {
        return ItemNames.TryGetValue(category, out var names) ? names : new List<string>();
    }

    /// <summary>
    /// 获取指定职业的技能名称示例
    /// </summary>
    public static List<string> GetSkillNames(string profession)
    {
        return SkillNames.TryGetValue(profession, out var names) ? names : new List<string>();
    }

    /// <summary>
    /// 获取所有物品类别
    /// </summary>
    public static List<string> GetItemCategories()
    {
        return new List<string>(ItemNames.Keys);
    }

    /// <summary>
    /// 获取所有职业
    /// </summary>
    public static List<string> GetProfessions()
    {
        return new List<string>(SkillNames.Keys);
    }

    /// <summary>
    /// 获取随机物品名称示例（用于文风参考）
    /// </summary>
    public static string GetRandomItemName()
    {
        if (_allItemNames.Count == 0)
            return "卓越龙王剑";

        return _allItemNames[_random.Next(_allItemNames.Count)];
    }

    /// <summary>
    /// 获取随机技能名称示例（用于文风参考）
    /// </summary>
    public static string GetRandomSkillName()
    {
        if (_allSkillNames.Count == 0)
            return "狂暴斩击";

        return _allSkillNames[_random.Next(_allSkillNames.Count)];
    }
}