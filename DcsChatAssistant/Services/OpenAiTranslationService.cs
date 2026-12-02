using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DcsChatAssistant.Models;

namespace DcsChatAssistant.Services;

public sealed class OpenAiTranslationService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };

    internal async Task<string> TranslateAsync(string text, TranslationRole role, string apiKey, string model, CancellationToken cancellationToken = default, bool toEnglish = false, string effort = "none", string nativeLanguage = "Japanese", string targetLanguage = "English", ChatContextRequest? context = null, bool chatSupplement = false)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        DiagnosticLog.Write("Translation started");
        try
        {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException(UiText.English?"No API key configured. Set it in Settings.":"APIキーが設定されていません。設定メニューから登録してください。");
        var instructions = role.Instructions + "\nPreserve the original meaning, radio intent, numbers, bearings, distances, altitudes, and callsigns. Keep short messages short.";
        instructions += "\nHighest priority: Translate " + (toEnglish ? nativeLanguage + " into " + targetLanguage : "the source text into " + nativeLanguage) + ". This target language overrides any conflicting role instructions. Return only the translation.";
        context ??= new ChatContextRequest(Array.Empty<ContextMessage>(), "Self", false);
        instructions += "\n\n" + ChatContextRequest.SpeakerInstructions;
        if (context.IncludePreviousMessages) instructions += "\n\n" + ChatContextRequest.PreviousInstructions;
        if (chatSupplement && !toEnglish && nativeLanguage == "Japanese")
            instructions += "\n\nIf the message is sarcastic, append \"(皮肉)\" to the end of the translation.";
        var price = ModelCatalog.Load().FirstOrDefault(m => m.Id == model)
            ?? throw new InvalidOperationException(UiText.English?"Select a configured model in API settings.":"API設定で定義済みモデルを選択してください。");
        var effectiveEffort = price.ResolveEffort(effort);
        var payload = new Dictionary<string, object> { ["model"] = model, ["instructions"] = instructions, ["input"] = context.Format(text), ["max_output_tokens"] = 500 };
        if (effectiveEffort is not null) payload["reasoning"] = new { effort = effectiveEffort };
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            DiagnosticLog.Write("OpenAI HTTP status: " + (int)response.StatusCode);
            string detail = body;
            try { using var errorDoc = JsonDocument.Parse(body); if (errorDoc.RootElement.TryGetProperty("error", out var err) && err.TryGetProperty("message", out var msg)) detail = msg.GetString() ?? body; } catch { }
            throw new HttpRequestException($"{(UiText.English?"OpenAI API error":"OpenAI API エラー")} ({(int)response.StatusCode}): {detail}");
        }
        using var doc = JsonDocument.Parse(body);
        ApiUsage.Record(doc.RootElement, model, effectiveEffort ?? "default", price);
        if (doc.RootElement.TryGetProperty("output_text", out var outputText)) return outputText.GetString()?.Trim() ?? "";
        var pieces = new List<string>();
        if (doc.RootElement.TryGetProperty("output", out var output) && output.ValueKind == JsonValueKind.Array)
            foreach (var item in output.EnumerateArray())
                if (item.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
                    foreach (var part in content.EnumerateArray())
                        if (part.TryGetProperty("type", out var type) && type.GetString() == "output_text" && part.TryGetProperty("text", out var t)) pieces.Add(t.GetString() ?? "");
        var result = string.Join("\n", pieces).Trim();
        if (result.Length == 0) throw new InvalidOperationException(UiText.English?"No translation text in API response.":"API応答から翻訳テキストを取得できませんでした。");
        return result;
        }
        catch (Exception ex) { DiagnosticLog.Error("Translation failed", ex); throw; }
        finally { DiagnosticLog.Write("Translation finished in " + timer.ElapsedMilliseconds + " ms"); }
    }

    public async Task<string> TestAsync(string apiKey, string model, CancellationToken cancellationToken = default, string effort = "none", string nativeLanguage = "")
    {
        var role = new TranslationRole { Name = "Connection test", Instructions = "Return the short test message in the specified target language." };
        return await TranslateAsync("This is a connection test result.", role, apiKey, model, cancellationToken, effort: effort, nativeLanguage: string.IsNullOrWhiteSpace(nativeLanguage)?"English":nativeLanguage);
    }
}
