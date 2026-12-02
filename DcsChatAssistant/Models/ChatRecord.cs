using System.Text.Json.Serialization;

namespace DcsChatAssistant.Models;

public sealed class ChatRecord
{
    [JsonPropertyName("captured_at")] public string CapturedAt { get; set; } = "";
    [JsonPropertyName("source")] public string Source { get; set; } = "";
    [JsonPropertyName("from_player_id")] public string FromPlayerId { get; set; } = "";
    [JsonPropertyName("player_name")] public string PlayerName { get; set; } = "";
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("to_player_id")] public string ToPlayerId { get; set; } = "";
    [JsonPropertyName("side")] public int? Side { get; set; }
    [JsonPropertyName("session_id")] public string SessionId { get; set; } = "";
    [JsonIgnore] internal ChatContextRequest? Context { get; set; }
    [JsonIgnore] public string Translation { get; set; } = "";
    [JsonIgnore] public bool IsPrivate => !IsSystem && int.TryParse(ToPlayerId, out int to) && to > 0;
    [JsonIgnore] public bool IsSystem => FromPlayerId == "0" || string.IsNullOrWhiteSpace(PlayerName);
}
