using System.Globalization;
using System.Text.RegularExpressions;
namespace DcsChatAssistant.Services;
internal static class DiagnosticLog
{
    internal static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "DCS", "Logs", "DCSChatAssistant");
    internal static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DCSChatAssistant");
    internal static string ChatPath(DateTime date) => Path.Combine(DirectoryPath, "DCSChatAssistant_Chat_" + date.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".jsonl");
    private static readonly object Gate = new();
    internal static void Write(string message)
    {
        try { lock (Gate) { var now = DateTime.Now; Directory.CreateDirectory(DirectoryPath); File.AppendAllText(Path.Combine(DirectoryPath, "DCSChatAssistant_App_" + now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log"), now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + Regex.Replace(message, @"(?i)\b(?:sk-[A-Za-z0-9_-]+|Bearer\s+[^\s]+)", "[REDACTED]").Replace("\r", " ").Replace("\n", " ") + Environment.NewLine); } } catch { }
    }
    internal static void Error(string context, Exception ex) => Write(context + ": " + ex.GetType().Name + " " + ex.StackTrace);
    internal static void Cleanup(DateTime now)
    {
        Clean(DirectoryPath, @"\ADCSChatAssistant_(?:(?:App|GUI)_(?<date>[0-9]{8})\.log|Chat_(?<date>[0-9]{8})\.jsonl)\z", "yyyyMMdd", now.Date.AddDays(-6));
        Clean(SettingsPath, @"\AApiUsage_(?<date>[0-9]{6})\.jsonl\z", "yyyyMM", new DateTime(now.Year, now.Month, 1).AddMonths(-1));
    }
    private static void Clean(string directory, string pattern, string format, DateTime cutoff)
    {
        try { if (!Directory.Exists(directory)) return; foreach (var file in Directory.EnumerateFiles(directory)) { var match = Regex.Match(Path.GetFileName(file), pattern); if (!match.Success || !DateTime.TryParseExact(match.Groups["date"].Value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date >= cutoff) continue; try { File.Delete(file); } catch (Exception ex) { Error("Log cleanup", ex); } } } catch (Exception ex) { Error("Log enumeration", ex); }
    }
}
