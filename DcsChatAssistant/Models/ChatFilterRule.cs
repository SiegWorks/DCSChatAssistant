namespace DcsChatAssistant.Models;

public sealed class ChatFilterRule
{
    public string Name { get; set; } = "";
    public bool IsSystem { get; set; }
    public bool IsPrivate { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool IsFixed => IsSystem || IsPrivate;
    public bool Show { get; set; } = true;
    public bool Translate { get; set; } = true;
    public ChatFilterRule Copy() => new() { Name = Name, IsSystem = IsSystem, IsPrivate = IsPrivate, Show = Show, Translate = Show && Translate };
    public static List<ChatFilterRule> Defaults(bool systemTranslate) =>
        [new() { Name = "システム", IsSystem = true, Show = systemTranslate, Translate = systemTranslate }, new() { Name = "Private", IsPrivate = true, Show = false, Translate = false }, new() { Name = "Admin", Show = false, Translate = false }];
    public static List<ChatFilterRule> Normalize(List<ChatFilterRule>? rules, bool legacy)
    {
        if (rules == null) return Defaults(legacy);
        var system = rules.FirstOrDefault(r => r != null && r.IsSystem)?.Copy() ?? Defaults(legacy)[0];
        system.Name = "システム";
        system.IsPrivate = false;
        var privateRule = rules.FirstOrDefault(r => r != null && r.IsPrivate && !r.IsSystem)?.Copy() ?? Defaults(legacy)[1];
        privateRule.Name = "Private";
        var result = new List<ChatFilterRule> { system, privateRule };
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in rules)
        {
            if (rule == null || rule.IsFixed || string.IsNullOrWhiteSpace(rule.Name) || !names.Add(rule.Name.Trim())) continue;
            var copy = rule.Copy(); copy.Name = copy.Name.Trim(); result.Add(copy);
        }
        return result;
    }
    public static ChatFilterRule Match(IEnumerable<ChatFilterRule> rules, string? name, bool system, bool privateChat = false)
    {
        if (system) return rules.FirstOrDefault(r => r.IsSystem) ?? Defaults(false)[0];
        if (privateChat) return rules.FirstOrDefault(r => r.IsPrivate && !r.IsSystem) ?? Defaults(false)[1];
        return rules.Where(r => !r.IsFixed && !string.IsNullOrWhiteSpace(r.Name) && (name ?? "").Contains(r.Name, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => string.Equals(name, r.Name, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(r => r.Name.Length).FirstOrDefault() ?? new ChatFilterRule();
    }
}
