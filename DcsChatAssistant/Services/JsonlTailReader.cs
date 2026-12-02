using System.Text;
using System.Text.Json;
using DcsChatAssistant.Models;

namespace DcsChatAssistant.Services;

public sealed class JsonlTailReader : IDisposable
{
    private string? _path;
    private long _position;
    private readonly StringBuilder _pending = new();
    private readonly object _gate = new();
    public event EventHandler<ChatRecord>? RecordReceived;
    public event EventHandler<string>? Error;

    public void SetFile(string path)
    {
        lock (_gate) { _path = path; _position = 0; _pending.Clear(); }
        if (File.Exists(path)) ReadNewLines();
    }

    public void ReadNewLines()
    {
        lock (_gate)
        {
            if (string.IsNullOrWhiteSpace(_path) || !File.Exists(_path)) return;
            try
            {
                using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                if (stream.Length < _position) { _position = 0; _pending.Clear(); }
                stream.Seek(_position, SeekOrigin.Begin);
                using var reader = new StreamReader(stream, new UTF8Encoding(false), true, 4096, leaveOpen: true);
                var chunk = reader.ReadToEnd();
                _position = stream.Position;
                _pending.Append(chunk);
                while (true)
                {
                    var all = _pending.ToString();
                    var newline = all.IndexOf('\n');
                    if (newline < 0) break;
                    var line = all[..newline].TrimEnd('\r');
                    _pending.Remove(0, newline + 1);
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        var record = JsonSerializer.Deserialize<ChatRecord>(line);
                        if (record is not null && (record.Source == "contextSession" || !string.IsNullOrWhiteSpace(record.Message))) RecordReceived?.Invoke(this, record);
                    }
                    catch (JsonException ex) { Error?.Invoke(this, $"JSONL parse error: {ex.Message}"); }
                }
            }
            catch (Exception ex) { Error?.Invoke(this, $"Log read error: {ex.Message}"); }
        }
    }
    public void Dispose() { }
}
