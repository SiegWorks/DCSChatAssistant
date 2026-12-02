using System.Text.Json;

namespace DcsChatAssistant.Services;

internal sealed record UsageEntry(DateTimeOffset Time, string Model, string Effort, long Input, long Cached, long Output, long Reasoning, long Total, decimal? Cost, bool Measured);
internal static class ApiUsage
{
    private static readonly object Gate = new();
    private static string PathName(DateTime date) => Path.Combine(DiagnosticLog.SettingsPath, "ApiUsage_" + date.ToString("yyyyMM", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
    private static readonly List<UsageEntry> History = new();
    private static readonly List<UsageEntry> Session = new();
    public static string Warning { get; private set; } = "";
    static ApiUsage()
    {
        try { var now = DateTime.Now; foreach (var path in new[] { PathName(now.AddMonths(-1)), PathName(now) }) if (File.Exists(path)) foreach (var line in File.ReadLines(path)) { try { var e = JsonSerializer.Deserialize<UsageEntry>(line); if (e != null) History.Add(e); } catch { Warning = "Usage history contains unreadable lines."; } } }
        catch { Warning = "Failed to read usage history."; }
    }
    public static void Record(JsonElement root, string model, string effort, ModelPrice? price)
    {
        static long Num(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.TryGetInt64(out var n) ? Math.Max(0,n) : 0;
        root.TryGetProperty("usage", out var u);
        bool measured = u.ValueKind == JsonValueKind.Object && u.TryGetProperty("input_tokens", out _) && u.TryGetProperty("output_tokens", out _);
        long input = Num(u,"input_tokens"), output = Num(u,"output_tokens"), cached = 0, reasoning = 0;
        if (measured && u.TryGetProperty("input_tokens_details", out var id)) cached = Math.Min(input,Num(id,"cached_tokens"));
        if (measured && u.TryGetProperty("output_tokens_details", out var od)) reasoning = Num(od,"reasoning_tokens");
        decimal? cost = measured && price != null && (cached == 0 || price.Cached.HasValue) ? ((input-cached)*price.Input + cached*(price.Cached ?? 0) + output*price.Output)/1000000m : null;
        var entry = new UsageEntry(DateTimeOffset.Now,model,effort,input,cached,output,reasoning,input+output,cost,measured);
        lock(Gate) { Session.Add(entry); History.Add(entry); try { var path = PathName(entry.Time.LocalDateTime); Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.AppendAllText(path,JsonSerializer.Serialize(entry)+Environment.NewLine); } catch { Warning = "Failed to save usage history."; DiagnosticLog.Write(Warning); } }
    }
    public static UsageEntry[] Get(int period)
    {
        lock(Gate) { var now=DateTime.Now; return period switch { 0 => Session.ToArray(), 1 => History.Where(e=>e.Time.LocalDateTime.Date==now.Date).ToArray(), 2 => History.Where(e=>e.Time.LocalDateTime.Year==now.Year && e.Time.LocalDateTime.Month==now.Month).ToArray(), _ => History.ToArray() }; }
    }
    public static string CostText(UsageEntry[] entries) => "$"+entries.Sum(e=>e.Cost ?? 0).ToString("0.0000",System.Globalization.CultureInfo.InvariantCulture)+(entries.Any(e=>!e.Cost.HasValue)?(UiText.English?" + unknown":" + 不明"):"");
}
