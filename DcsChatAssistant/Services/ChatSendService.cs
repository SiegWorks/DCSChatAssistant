using System.Text;
using DcsChatAssistant.Models;
using System.Text.Json;

namespace DcsChatAssistant.Services;

internal static class ChatSendService
{
    public static async Task<ChatRecord> SendAsync(string? logPath, string message, bool all)
    {
        if (string.IsNullOrWhiteSpace(logPath)) throw new InvalidOperationException("Invalid DCS chat log path.");
        var dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(logPath))!, "send");
        Directory.CreateDirectory(dir);
        if (message.Contains('\r') || message.Contains('\n') || message.Contains('\0')) throw new InvalidOperationException("Enter chat on one line.");
        var id = Guid.NewGuid().ToString("N");
        var request = Path.Combine(dir, id + ".req");
        var temp = request + ".tmp";
        var ack = Path.Combine(dir, id + ".ack");
        try
        {
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(new { id, expires = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 8, all, message }), new UTF8Encoding(false));
            File.Move(temp, request);
            for (int i = 0; i < 100; i++)
            {
                if (File.Exists(ack))
                {
                    var result = await File.ReadAllTextAsync(ack);
                    if (result.StartsWith("OK\n", StringComparison.Ordinal))
                        return JsonSerializer.Deserialize<ChatRecord>(result[3..]) ?? throw new InvalidOperationException("Sender information is missing.");
                    throw new InvalidOperationException(result);
                }
                await Task.Delay(100);
            }
            throw new TimeoutException("No response from DCS. Check chat before retrying; the message may have been sent.");
        }
        finally
        {
            foreach (var path in new[] { temp, request, ack })
                try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
