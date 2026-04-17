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
    /// Detects the generation mode from the input text.
    /// </summary>
    public static GenerationMode DetectModeFromText(string text, GenerationMode fallback)
    {
        if (string.IsNullOrWhiteSpace(text))
            return fallback;

        string lower = text.ToLowerInvariant();

        // 优先检查描述类关键词
        if (ContainsAny(lower, "物品描述", "装备描述", "道具描述", "描述", "介绍", "说明"))
            return GenerationMode.ItemDescription;

        // 检查技能名称关键词
        if (ContainsAny(lower, "技能名称", "技能名", "技能名字", "技能"))
            return GenerationMode.SkillName;

        // 检查物品名称关键词
        if (ContainsAny(lower, "物品名称", "物品名", "装备名称", "装备名", "道具名称", "道具名", "名称", "名字"))
            return GenerationMode.ItemName;

        return fallback;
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