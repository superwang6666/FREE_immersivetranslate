using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace LiteTrans;

/// <summary>
/// Calls the DeepSeek Chat Completions API to translate Chinese text into
/// natural, colloquial English.
/// </summary>
public static class DeepSeekClient
{
    // Static singleton: reuse the same HttpClient to avoid socket exhaustion.
    private static readonly HttpClient Http = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private const string ApiUrl = "https://api.deepseek.com/chat/completions";

    private const string SystemPrompt =
        "You are an expert in English oral communication. " +
        "Translate the user's Chinese input into natural, idiomatic, and colloquial English. " +
        "Avoid textbook phrasing. Return ONLY the translated text.";

    /// <summary>
    /// Sends <paramref name="chineseText"/> to DeepSeek and returns the translated English string.
    /// Throws <see cref="HttpRequestException"/> on network/API errors.
    /// </summary>
    public static async Task<string> TranslateAsync(string chineseText, string apiKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var body = new
        {
            model = "deepseek-chat",
            messages = new[]
            {
                new { role = "system", content = SystemPrompt },
                new { role = "user",   content = chineseText  }
            },
            temperature = 1.0,
            max_tokens  = 2048
        };

        var json = JsonSerializer.Serialize(body);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        HttpResponseMessage response = await Http.SendAsync(request);
        response.EnsureSuccessStatusCode(); // throws HttpRequestException on 4xx/5xx

        string responseJson = await response.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(responseJson);
        string? content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return content ?? throw new InvalidOperationException("API returned an empty translation.");
    }
}
