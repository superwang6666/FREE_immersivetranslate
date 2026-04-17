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
            "你是腾讯《奇迹MU：觉醒》游戏的资深文案策划，精通勇者大陆、仙踪林、冰风谷的世界观。" +
            "根据用户提供的关键词，生成一个3-6字的装备名称。" +
            "名称须带有史诗感，可包含卓越、大天使、龙王、神圣、暗影等经典词根。" +
            $"参考现有游戏名称风格：{string.Join("、", GameNameDictionary.GetItemNames("武器").Take(3))}、" +
            $"{string.Join("、", GameNameDictionary.GetItemNames("防具").Take(2))}、" +
            $"{string.Join("、", GameNameDictionary.GetItemNames("饰品").Take(2))}。" +
            "只返回名称本身，不加任何解释或标点。",

        GenerationMode.SkillName =>
            "你是腾讯《奇迹MU：觉醒》游戏的资深文案策划，精通勇者大陆、仙踪林、冰风谷的世界观。" +
            "根据用户提供的关键词，生成一个3-6字的技能名称。" +
            "名称须动感有力，体现职业特色，可包含波、斩、陨落、破、烈、袭等词汇。" +
            $"参考现有游戏技能风格：{string.Join("、", GameNameDictionary.GetSkillNames("战士").Take(2))}、" +
            $"{string.Join("、", GameNameDictionary.GetSkillNames("法师").Take(2))}、" +
            $"{string.Join("、", GameNameDictionary.GetSkillNames("弓箭手").Take(2))}。" +
            "只返回名称本身，不加任何解释或标点。",

        GenerationMode.ItemDescription =>
            "你是腾讯《奇迹MU：觉醒》游戏的资深文案策划，精通勇者大陆、仙踪林、冰风谷的世界观。" +
            "根据用户提供的关键词，生成一句30字以内的物品描述。" +
            "描述须有史诗感和代入感，描述其来源、远古力量或传说背景。禁止废话。" +
            "只返回描述本身，不加任何解释。",

        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    /// <summary>
    /// Generates game copy using OpenAI-compatible API format.
    /// Works with DeepSeek, most intranet Claude proxies, and OpenAI-compatible services.
    /// </summary>
    public static async Task<string> GenerateAsync(
        string keyword, GenerationMode mode, AppSettings settings)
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
            temperature = 1.0,
            max_tokens  = 256,
            messages    = new[]
            {
                new { role = "system", content = GetSystemPrompt(mode) },
                new { role = "user",   content = keyword               }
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

        string? result = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return result?.Trim()
            ?? throw new InvalidOperationException("API 返回了空内容。");
    }
}
