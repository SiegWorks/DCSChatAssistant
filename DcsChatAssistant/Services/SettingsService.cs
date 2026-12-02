using DcsChatAssistant.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DcsChatAssistant.Settings;

namespace DcsChatAssistant.Services;

public sealed class SettingsService
{
    private readonly string _directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DCSChatAssistant");
    private string FilePath => Path.Combine(_directory, "settings.json");
    public AppSettings Current { get; private set; } = new();

    public void Load()
    {
        Directory.CreateDirectory(_directory);
        if (!File.Exists(FilePath)) { Current = new(); Current.ChatFilters = ChatFilterRule.Defaults(false); NormalizeRoles(); Save(); return; }
        try { Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception ex) { DiagnosticLog.Error("Settings load", ex); Current = new(); }
        Current.ChatContextMessages = Math.Clamp(Current.ChatContextMessages, 0, 5);
        if (Current.ChatContextTimeSeconds is < 1 or > 300) Current.ChatContextTimeSeconds = 120;
        Current.ChatFilters = ChatFilterRule.Normalize(Current.ChatFilters, Current.TranslateSystemMessages);
        NormalizeRoles();
    }

    private void NormalizeRoles()
    {
        Current.Roles ??= new();
        var standard = TranslationRole.Standard("en");
        Current.Roles.RemoveAll(r => string.Equals(r.Name, standard.Name, StringComparison.OrdinalIgnoreCase));
        Current.Roles.Insert(0, standard);
        if (!Current.Roles.Any(r => r.Name == Current.SelectedRoleName))
        {
            Current.SelectedRoleName = Current.Roles[0].Name;
        }
    }

    internal void Update(Action change)
    {
        var backup = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(Current))!;
        try { change(); Save(); }
        catch { foreach (var prop in typeof(AppSettings).GetProperties().Where(p => p.CanWrite)) prop.SetValue(Current, prop.GetValue(backup)); throw; }
    }

    public void Save()
    {
        Directory.CreateDirectory(_directory);
        var json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
        var temp = FilePath + ".tmp";
        try { File.WriteAllText(temp, json, Encoding.UTF8); File.Move(temp, FilePath, true); }
        catch (Exception ex) { DiagnosticLog.Error("Settings save", ex); throw; }
    }

    public string GetApiKey()
    {
        if (string.IsNullOrWhiteSpace(Current.ProtectedApiKey)) return "";
        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(Current.ProtectedApiKey), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch { return ""; }
    }

    public void SetApiKey(string key)
    {
        if (string.IsNullOrEmpty(key)) { Current.ProtectedApiKey = null; return; }
        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser);
        Current.ProtectedApiKey = Convert.ToBase64String(bytes);
    }
}
