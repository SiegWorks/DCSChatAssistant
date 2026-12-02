using DcsChatAssistant.Models;

namespace DcsChatAssistant.Settings;

public sealed class AppSettings
{
    public string NativeLanguage { get; set; } = Services.LanguageCatalog.InitialNative();
    public string TargetLanguage { get; set; } = "en";
    public int? MainWindowX { get; set; }
    public int? MainWindowY { get; set; }
    public int? MainWindowWidth { get; set; }
    public int? MainWindowHeight { get; set; }
    public int? MainWindowDpi { get; set; }
    public bool MainWindowMaximized { get; set; }
    public string GameHotkey { get; set; } = "Ctrl+Shift+j";
    public bool TranslateSystemMessages { get; set; } // legacy migration
    public List<ChatFilterRule>? ChatFilters { get; set; }
    public string SelectedRoleName { get; set; } = "Standard Translation";
    public bool ChatSupplement { get; set; } = false;
    public int ChatContextMessages { get; set; } = 2;
    public int ChatContextTimeSeconds { get; set; } = 120;
    public string ReasoningEffort { get; set; } = "none";
    public decimal YenPerDollar { get; set; } = 150m;
    public string Model { get; set; } = "gpt-6-luna";
    public string? ProtectedApiKey { get; set; }
    public List<TranslationRole> Roles { get; set; } = DefaultRoles();

    public static List<TranslationRole> DefaultRoles() => [TranslationRole.Standard("en")];
}
