using DcsChatAssistant.Models;
using DcsChatAssistant.Settings;

namespace DcsChatAssistant.Services;

// Accessed on the Windows Forms UI thread. Capture snapshots before recording the current message.
internal sealed class ChatContextHistory
{
    private sealed record Entry(DateTime ReceivedAt, string Speaker, string Message);
    private readonly List<Entry> _entries = new();
    private string _session = "";

    internal void SetSession(string? session)
    {
        session ??= "";
        if (string.Equals(_session, session, StringComparison.Ordinal)) return;
        _entries.Clear();
        _session = session;
    }

    internal ChatContextRequest Snapshot(DateTime at, string? session, string speaker, AppSettings settings)
    {
        int count = Math.Clamp(settings.ChatContextMessages, 0, 5);
        var previous = Array.Empty<ContextMessage>();
        if (count > 0 && !string.IsNullOrWhiteSpace(session) && string.Equals(_session, session, StringComparison.Ordinal))
        {
            int seconds = Math.Clamp(settings.ChatContextTimeSeconds, 1, 300);
            previous = _entries.Where(x => x.ReceivedAt <= at && x.ReceivedAt >= at.AddSeconds(-seconds))
                .Where(x => { var rule = ChatFilterRule.Match(settings.ChatFilters ?? ChatFilterRule.Defaults(false), x.Speaker, false); return rule.Show && rule.Translate; })
                .TakeLast(count).Select(x => new ContextMessage(x.Speaker, x.Message)).ToArray();
        }
        return new ChatContextRequest(previous, string.IsNullOrWhiteSpace(speaker) ? "Unknown" : speaker, count > 0);
    }

    internal void Capture(ChatRecord record, DateTime at, AppSettings settings)
    {
        SetSession(record.SessionId);
        record.Context = Snapshot(at, record.SessionId, record.IsSystem ? "System" : record.PlayerName, settings);
        _entries.RemoveAll(x => x.ReceivedAt < at.AddSeconds(-300) || x.ReceivedAt > at);
        if (string.IsNullOrWhiteSpace(record.SessionId) || record.IsSystem || record.Side is not (1 or 2)
            || record.ToPlayerId is not ("-1" or "-2") || string.IsNullOrWhiteSpace(record.Message)) return;
        var rule = ChatFilterRule.Match(settings.ChatFilters ?? ChatFilterRule.Defaults(false), record.PlayerName, false);
        if (!rule.Show || !rule.Translate) return;
        _entries.Add(new Entry(at, record.PlayerName, record.Message));
    }
}
