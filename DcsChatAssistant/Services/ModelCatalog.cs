using System.Globalization;

namespace DcsChatAssistant.Services;

internal sealed record ModelPrice(string Id, decimal Input, decimal Output, decimal? Cached, IReadOnlyList<string> SupportedEfforts)
{
    public string? ResolveEffort(string? effort) => effort != null && SupportedEfforts.Contains(effort) ? effort : SupportedEfforts.FirstOrDefault();
    public override string ToString() => Id;
}

internal static class ModelCatalog
{
    public static IReadOnlyList<ModelPrice> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "OpenAIModels.txt");
        var lines = File.ReadAllLines(path, new System.Text.UTF8Encoding(false, true));
        if (lines.Length == 0 || lines[0].Trim() != "ModelId,InputPrice,OutputPrice,CachedInputPrice,SupportedEfforts")
            throw new FormatException("Invalid model definition header. Use the new OpenAIModels.txt.");
        var result = new List<ModelPrice>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var fields = lines[i].Split(',').Select(x => x.Trim()).ToArray();
            if (fields.Length != 5 || string.IsNullOrWhiteSpace(fields[0]) ||
                !decimal.TryParse(fields[1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var input) ||
                !decimal.TryParse(fields[2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var output) ||
                input < 0 || output < 0 || !ids.Add(fields[0]))
                throw new FormatException($"Invalid model definition at line {i + 1}.");
            decimal? cached = null;
            if (fields[3].Length > 0)
            {
                if (!decimal.TryParse(fields[3], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var c) || c < 0)
                    throw new FormatException($"Invalid cached price at line {i + 1}.");
                cached = c;
            }
            var efforts = fields[4].Length == 0 ? Array.Empty<string>() : fields[4].Split('|').Select(x => x.Trim()).ToArray();
            if (efforts.Any(x => x.Length == 0 || !x.All(c => c >= 'a' && c <= 'z')) || efforts.Distinct(StringComparer.Ordinal).Count() != efforts.Length)
                throw new FormatException($"Invalid reasoning effort at line {i + 1}.");
            result.Add(new ModelPrice(fields[0], input, output, cached, Array.AsReadOnly(efforts)));
        }
        if (result.Count == 0) throw new FormatException("No models defined.");
        return result;
    }
}
