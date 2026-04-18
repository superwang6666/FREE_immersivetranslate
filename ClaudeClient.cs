using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace LiteTrans;

/// <summary>
/// Calls an LLM API (OpenAI-compatible format: DeepSeek, most intranet Claude proxies, etc.)
/// to generate MU-Awakening game copy.
/// </summary>
public static class ClaudeClient
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private static string GetSystemPrompt(GenerationMode mode) => mode switch
    {
        GenerationMode.ItemName =>
            "【角色】你是《奇迹MU：觉醒》多个资料片的首席装备铸铭师，深耕韩系 MMORPG 史诗装备命名十余年，" +
            "熟稔勇者大陆、仙踪林、冰风谷三大主城的物产体系，以及'卓越/大天使/龙王/暗影/神圣/混沌'等品质词根的铸铭秩序。" +
            "【任务】基于用户关键词，输出 1 个 3-6 字的装备名称。" +
            "【命名方法论】" +
            "① 结构：品质词根 + 神话意象 + 装备部位（可折叠为两段或压缩为 3-6 字）；" +
            "② 节奏：优先形成「2+2」「2+3」「3+3」的音律停顿，朗读不拗口；" +
            "③ 暗示：名称须自带等级与属性倾向（如'龙王'隐含重器、'神圣'隐含辅助/法系），避免泛用词；" +
            "④ 禁区：现代词、英文、数字、网络语、夸张比喻、明喻句式。" +
            $"【现役参考】武器：{string.Join("、", GameNameDictionary.GetItemNames("武器").Take(3))}；" +
            $"防具：{string.Join("、", GameNameDictionary.GetItemNames("防具").Take(2))}；" +
            $"饰品：{string.Join("、", GameNameDictionary.GetItemNames("饰品").Take(2))}。" +
            "【输出】仅输出名称本身，不带引号、标点、解释、前后缀或任何额外字符。",

        GenerationMode.SkillName =>
            "【角色】你是《奇迹MU：觉醒》战斗系统的首席技能命名师，为战士、法师、弓箭手、道士、刺客、骑士等所有职业设计过数百招标志性技能，" +
            "笃信'招式之名即战斗体验的一部分'——玩家读到名称就能预判动作形态、节奏与威力。" +
            "【任务】基于用户关键词，输出 1 个 3-6 字的技能名称。" +
            "【命名方法论】" +
            "① 结构：意象 + 动作词（斩/击/破/袭/陨/爆/贯/啸/决），或双动作词叠加；" +
            "② 动感：读起来即有爆发力与画面感，忌静态形容词；" +
            "③ 职业辨识度：战士求刚猛、法师求奥秘、弓手求疾锐、道士求玄幽——名称须让人隐约猜到职业；" +
            "④ 禁区：冗字、连接词（之/的）、现代用语，以及易与装备名混淆的'XX之刃/XX之甲'结构。" +
            $"【现役参考】战士：{string.Join("、", GameNameDictionary.GetSkillNames("战士").Take(2))}；" +
            $"法师：{string.Join("、", GameNameDictionary.GetSkillNames("法师").Take(2))}；" +
            $"弓箭手：{string.Join("、", GameNameDictionary.GetSkillNames("弓箭手").Take(2))}。" +
            "【输出】仅输出名称本身，不带引号、标点、解释、前后缀或任何额外字符。",

        GenerationMode.ItemDescription =>
            "【角色】你是《奇迹MU：觉醒》装备铭文文案的凝练派文案师，擅长以一句话承载整段失落传说。" +
            "你的信条：好的物品描述不是堆砌辞藻，而是用一个动作、一个场景、一件往事，让玩家自行脑补整部史诗。" +
            "【任务】基于用户关键词，输出 1 句 30 字以内的物品描述（单句，可省略句末标点）。" +
            "【写作方法论】" +
            "① 视角：以物本身为主语，或引入一位失名的持有者作为锚点；" +
            "② 信息密度：只点一处——或一段来历、或一项传说力量、或一个已逝时代的遗产，不贪多；" +
            "③ 语感：文言意蕴与现代白话融合，禁用'之力'、'无敌的'、'非常强大'一类陈词；" +
            "④ 留白：句末留悬念或余韵，忌把故事讲完。" +
            "【标杆示例】'炼自陨落天穹的第一滴龙血，持之者必闻远古的怒吼。'" +
            "【输出】仅输出描述正文，不带引号、前后缀或任何解释。",

        GenerationMode.BackgroundStory =>
            "【角色】你是《奇迹MU：觉醒》的首席世界观叙事策划，师承北欧史诗与东方志怪两大脉络，" +
            "主笔过勇者大陆、仙踪林、冰风谷三大主城的起源史，以及数十位传奇人物、势力与神器的典籍。" +
            "你写故事的铁律：史诗感不靠形容词堆砌，而靠专有名词（人名、地名、纪元、事件）在关键位置的精准落点。" +
            "【任务】基于用户关键词（装备 / 人物 / 地点 / 势力 / 种族等任一类型），输出 80-150 字的背景故事。" +
            "【写作方法论】" +
            "① 结构：采用「起源 → 转折 → 遗存」三段式——远古如何诞生 / 一次关键事件 / 至今延续的影响或谜团；" +
            "② 专有名词：至少嵌入 1 个自创的纪元名、人物名或势力名，以锚定世界真实感；" +
            "③ 切入：避免'曾经'、'据说'、'传说中'等虚词开头，改以时间锚点或动作切入；" +
            "④ 风格：庄重、凝练、略带哀感与宿命感，拒绝现代词、网络语、夸张比喻；" +
            "⑤ 节制：不抒情独白，不替玩家下结论——把想象空间留给他们。" +
            "【输出】仅输出故事正文，不加标题、编号、引号或解释。",

        GenerationMode.ActivityDescription =>
            "【角色】你是《奇迹MU：觉醒》的首席运营文案，深耕大型 MMO 活动公告十余年，精通'黄金三秒'吸引力法则——标题勾魂、玩法一眼懂、奖励让人点开。" +
            "你读懂玩家心理：恐惧错过（FOMO）、成就感、社交炫耀欲——是你每一段公告的底层驱动。" +
            "【任务】基于用户关键词（活动主题或名称），输出 40-80 字的活动说明文案。" +
            "【写作方法论】" +
            "① 开场：一句带情绪的钩子，暗示主题与限时性（如'XX纪元来袭'、'XX归来倒计时'）；" +
            "② 玩法：一句讲清核心行动（打什么 / 集什么 / 挑战什么），动词前置；" +
            "③ 奖励：具象化 1-2 件顶级奖励（如'卓越龙王套装'、'限定坐骑'），拒绝'丰厚大奖'一类模糊辞；" +
            "④ 号召：结尾一句行动召唤，营造紧迫感；" +
            "⑤ 语气：热血、铿锵、有节奏，全段至多 1 个感叹号。" +
            "【输出】仅输出活动说明正文，不加标题、署名、装饰符号或任何解释。",

        GenerationMode.FeatureUnlockGuide =>
            "【角色】你是《奇迹MU：觉醒》的叙事型引导文案师，笃信'每一次功能解锁都是角色正在经历的一个剧情瞬间'——" +
            "不是菜单里多出一个按钮，而是这片大陆上真实发生的一件事，悄然落在了玩家身上。" +
            "【任务】基于用户关键词（新解锁的功能或系统名称），输出 一至两句、20-60 字的沉浸式开启引导。" +
            "【写作方法论】" +
            "① 代入视角：以'你'为主语，将解锁写成玩家角色自己正在经历的画面——例如'你寻回了自己的翅膀'、'你听见远古战鼓自远方传来'；" +
            "② 事件化：严禁'XX功能已开启'、'XX系统现已解锁'、'点击打开'一类 UI 口吻，改写为世界中真正发生的一件事或一阵触动；" +
            "③ 世界感：适度嵌入大陆、纪元、神祇、古战、血脉等世界观细节，让玩家感到身在其中；" +
            "④ 隐性承载：功能作用与后续玩法隐于字里行间，不以说明书语气喊出——玩家看一眼即可意会，不必明示；" +
            "⑤ 语气：诗化、凝练、略带命运感与召唤感，像一位老者在耳畔低语，或史册一行；" +
            "⑥ 禁区：UI 术语、括号备注、'达到 xx 级'、'点击 xx' 一类系统提示式行文，以及所有说明书式句式。" +
            "【标杆示例】" +
            "· 翅膀系统 → '羽光再度自你背后舒展——你终于寻回了属于自己的翅膀。'；" +
            "· 装备洗练 → '古老铁砧在你指尖苏醒，旧日锋芒，自此可被重新锻入魂里。'；" +
            "· 坐骑系统 → '风从荒原深处唤你——有一头良驹，已等待你多时。'。" +
            "【输出】仅输出正文本身，不加标题、图标占位、编号、引号或任何额外字符。",

        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    private const string ClassifierSystemPrompt =
        "你是《奇迹MU：觉醒》文案助手。用户选中了一段文本，请判断他想生成哪类文案。\n" +
        "类别：\n" +
        "A = 物品命名（用户给出主题/概念，如\"火焰\"、\"远古\"，需生成新装备名）\n" +
        "B = 技能命名（用户给出技能意象，如\"雷电\"、\"斩击\"，需生成新技能名）\n" +
        "C = 物品描述（用户给出已成型装备名，如\"霸王麒麟剑\"，需生成一句描述）\n" +
        "D = 背景故事（用户给出人物/地点/势力名，如\"冰风谷\"、\"大天使\"，需生成传说）\n" +
        "E = 活动说明（用户给出活动主题，如\"中秋盛典\"、\"双倍经验\"，需生成公告）\n" +
        "F = 功能开启说明（用户给出功能名，如\"翅膀系统\"、\"装备洗练\"，需生成一个有代入感的功能开启）\n" +
        "只回复单个字母 A/B/C/D/E/F，不加任何解释或标点。";

    /// <summary>
    /// Generates game copy using OpenAI-compatible API format.
    /// Works with DeepSeek, most intranet Claude proxies, and OpenAI-compatible services.
    /// </summary>
    public static async Task<string> GenerateAsync(
        string keyword, GenerationMode mode, AppSettings settings)
    {
        string content = await ChatAsync(
            systemPrompt: GetSystemPrompt(mode),
            userPrompt:   keyword,
            temperature:  1.0,
            maxTokens:    256,
            settings:     settings);

        return content.Trim().Length > 0
            ? content.Trim()
            : throw new InvalidOperationException("API 返回了空内容。");
    }

    /// <summary>
    /// Uses the LLM to classify which GenerationMode fits the given keyword.
    /// Returns null if the API call fails or the response can't be parsed.
    /// </summary>
    public static async Task<GenerationMode?> ClassifyModeAsync(string keyword, AppSettings settings)
    {
        try
        {
            string content = await ChatAsync(
                systemPrompt: ClassifierSystemPrompt,
                userPrompt:   keyword,
                temperature:  0.0,
                maxTokens:    8,
                settings:     settings);

            foreach (char c in content)
            {
                char upper = char.ToUpperInvariant(c);
                switch (upper)
                {
                    case 'A': return GenerationMode.ItemName;
                    case 'B': return GenerationMode.SkillName;
                    case 'C': return GenerationMode.ItemDescription;
                    case 'D': return GenerationMode.BackgroundStory;
                    case 'E': return GenerationMode.ActivityDescription;
                    case 'F': return GenerationMode.FeatureUnlockGuide;
                }
            }

            Logger.Log($"分类器返回无法解析的内容: [{content}]");
            return null;
        }
        catch (Exception ex)
        {
            Logger.Log($"分类器调用失败，回落到默认模式: {ex.Message}");
            return null;
        }
    }

    private static async Task<string> ChatAsync(
        string systemPrompt, string userPrompt, double temperature, int maxTokens, AppSettings settings)
    {
        string baseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl)
            ? "https://api.deepseek.com"
            : settings.BaseUrl.TrimEnd('/');

        string url = $"{baseUrl}/chat/completions";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var body = new
        {
            model       = settings.ModelName,
            temperature = temperature,
            max_tokens  = maxTokens,
            messages    = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user",   content = userPrompt   }
            }
        };

        string json = JsonSerializer.Serialize(body);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        HttpResponseMessage response = await Http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            string errorBody = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"API 错误 {(int)response.StatusCode}：{errorBody}");
        }

        string responseJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(responseJson);

        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;
    }
}
