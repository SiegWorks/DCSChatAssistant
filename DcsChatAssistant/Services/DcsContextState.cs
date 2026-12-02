using System.Text.Json;
using System.Text.Json.Serialization;

namespace DcsChatAssistant.Services;

internal sealed class DcsContextState
{
    [JsonPropertyName("session_id")] public string SessionId { get; set; } = "";
    [JsonPropertyName("player_name")] public string PlayerName { get; set; } = "";
    [JsonPropertyName("connected")] public bool Connected { get; set; } = true;
    [JsonPropertyName("updated_at")] public long UpdatedAt { get; set; }

    internal static DcsContextState? Read(string logPath)
    {
        try
        {
            string path = Path.Combine(Path.GetDirectoryName(logPath)!, "context_state.json");
            // Share with the Lua hook while it writes. A partial or stale file is ignored.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var state = JsonSerializer.Deserialize<DcsContextState>(stream);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return state is not null && !string.IsNullOrWhiteSpace(state.SessionId) && state.UpdatedAt >= now - (state.Connected ? 5 : 300) && state.UpdatedAt <= now + 1 ? state : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }
}
