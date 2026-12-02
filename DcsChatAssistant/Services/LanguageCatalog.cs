using System.Globalization;
namespace DcsChatAssistant.Services;
internal sealed record LanguageChoice(string Code, string Name, string Prompt)
{
    public override string ToString() => Name;
}
internal static class LanguageCatalog
{
    private static readonly Lazy<List<LanguageChoice>> Catalog = new(Read);
    public static List<LanguageChoice> Load() => Catalog.Value;
    private static List<LanguageChoice> Read() { try { return File.ReadLines(Path.Combine(AppContext.BaseDirectory,"TranslationLanguages.txt")).Skip(1).Select(x=>x.Split(',')).Where(x=>x.Length==3 && x[0]!="en").Select(x=>new LanguageChoice(x[0],x[1],x[2])).ToList(); } catch (IOException) { return new(); } catch (UnauthorizedAccessException) { return new(); } }
    public static string InitialNative()
    {
        var c=CultureInfo.CurrentUICulture; var code=c.TwoLetterISOLanguageName;
        if(code=="zh") code=c.Name.Contains("Hant") || c.Name.EndsWith("TW") || c.Name.EndsWith("HK") || c.Name.EndsWith("MO") ? "zh-TW":"zh-CN";
        return Load().FirstOrDefault(x=>x.Code==code)?.Code ?? "en";
    }
    public static string Prompt(string? code)=>code=="en"?"English":Load().FirstOrDefault(x=>x.Code==code)?.Prompt ?? "";
}
