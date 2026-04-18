using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace LiteTrans;

/// <summary>
/// Handles text processing, mode detection, and API calls for text generation.
/// </summary>
public static class TextProcessor
{
    /// <summary>
    /// Detects the generation mode from keyword hints embedded in the text.
    /// Returns null if no hint keyword is found.
    /// </summary>
    public static GenerationMode? TryDetectModeFromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        string lower = text.ToLowerInvariant();

        // 先匹配最具体的新模式关键词，避免被更泛的 "说明"/"描述" 抢走
        if (ContainsAny(lower, "活动说明", "活动"))
            return GenerationMode.ActivityDescription;

        if (ContainsAny(lower, "功能开启说明", "功能说明", "功能开启", "功能"))
            return GenerationMode.FeatureUnlockGuide;

        if (ContainsAny(lower, "背景故事", "背景", "故事"))
            return GenerationMode.BackgroundStory;

        // 优先检查描述类关键词
        if (ContainsAny(lower, "物品描述", "装备描述", "道具描述", "描述", "介绍", "说明"))
            return GenerationMode.ItemDescription;

        // 检查技能名称关键词
        if (ContainsAny(lower, "技能名称", "技能名", "技能名字", "技能"))
            return GenerationMode.SkillName;

        // 检查物品名称关键词
        if (ContainsAny(lower, "物品名称", "物品名", "装备名称", "装备名", "道具名称", "道具名", "名称", "名字"))
            return GenerationMode.ItemName;

        return null;
    }

    /// <summary>
    /// Detects the generation mode from the input text; falls back to the given default.
    /// </summary>
    public static GenerationMode DetectModeFromText(string text, GenerationMode fallback)
        => TryDetectModeFromText(text) ?? fallback;

    /// <summary>
    /// Smart detection: keyword hint → LLM classification → user's default mode.
    /// </summary>
    public static async Task<GenerationMode> DetectModeAsync(string text, AppSettings settings)
    {
        var keywordMatch = TryDetectModeFromText(text);
        if (keywordMatch.HasValue)
        {
            Logger.Log($"模式识别: 关键词命中 → {keywordMatch.Value}");
            return keywordMatch.Value;
        }

        var llmMatch = await ClaudeClient.ClassifyModeAsync(text, settings);
        if (llmMatch.HasValue)
        {
            Logger.Log($"模式识别: LLM 分类 → {llmMatch.Value}");
            return llmMatch.Value;
        }

        Logger.Log($"模式识别: 回落到默认 → {settings.CurrentMode}");
        return settings.CurrentMode;
    }

    /// <summary>
    /// Removes mode hint keywords from the text.
    /// </summary>
    public static string RemoveModeHint(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        string result = text;
        foreach (string token in new[]
        {
            "功能开启说明", "功能说明", "功能开启", "功能",
            "活动说明", "活动",
            "背景故事", "背景", "故事",
            "技能名称", "技能名", "技能名字", "技能",
            "物品描述", "装备描述", "道具描述", "描述", "介绍", "说明",
            "物品名称", "物品名", "装备名称", "装备名", "道具名称", "道具名", "名称", "名字"
        })
        {
            result = result.Replace(token, string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        return NormalizeWhitespace(result);
    }

    /// <summary>
    /// Generates text using the Claude API.
    /// </summary>
    public static async Task<string> GenerateTextAsync(string keyword, GenerationMode mode, AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new InvalidOperationException("API key not configured");

        Logger.Log($"生成中 mode={mode} keyword=[{keyword}]");
        return await ClaudeClient.GenerateAsync(keyword, mode, settings);
    }

    private static string NormalizeWhitespace(string text) =>
        string.Join(' ', text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries));

    private static bool ContainsAny(string source, params string[] values)
    {
        foreach (string value in values)
        {
            if (source.Contains(value, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}