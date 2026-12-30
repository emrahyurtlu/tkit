using System.Text.Json;
using System.Text.RegularExpressions;

namespace TKit.Checks.Rules;

internal sealed partial class NoSecretsInSettingsRule : IRule
{
    private static readonly string[] SecretSuffixes =
        ["password", "secret", "apikey", "accesskey", "secretkey", "privatekey", "token"];

    private static readonly JsonDocumentOptions Lenient =
        new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public string Id => "TK006";

    public string Title => "No secrets in appsettings files";

    public IEnumerable<Violation> Evaluate(ProjectFiles files)
    {
        var settings = files.WithExtension(".json")
            .Where(file => Path.GetFileName(file).StartsWith("appsettings", StringComparison.OrdinalIgnoreCase));

        foreach (var file in settings)
        {
            var (keys, valid) = FindSecrets(files.Read(file));

            if (!valid)
            {
                yield return new Violation(Id, "Not valid JSON, so it could not be checked.", file);
            }

            foreach (var key in keys)
            {
                // Report the key, never the value: this output ends up in CI logs.
                yield return new Violation(Id, $"'{key}' looks like a secret. Use an environment variable or a secret store.", file);
            }
        }
    }

    private static (IReadOnlyList<string> Keys, bool Valid) FindSecrets(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, Lenient);
            return ([.. Walk(document.RootElement, "")], true);
        }
        catch (JsonException)
        {
            return ([], false);
        }
    }

    private static IEnumerable<string> Walk(JsonElement element, string path)
    {
        var children = element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject().Select(child => (child.Name, child.Value)),
            JsonValueKind.Array => element.EnumerateArray().Select((child, index) => (Name: $"{index}", Value: child)),
            _ => [],
        };

        foreach (var (name, value) in children)
        {
            var childPath = path.Length == 0 ? name : $"{path}:{name}";

            if (value.ValueKind == JsonValueKind.String && IsSecret(name, value.GetString()!))
            {
                yield return childPath;
            }

            foreach (var nested in Walk(value, childPath))
            {
                yield return nested;
            }
        }
    }

    private static bool IsSecret(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(value) || Placeholder().IsMatch(value))
        {
            return false;
        }

        var normalized = key.Replace("_", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);
        return SecretSuffixes.Any(suffix => normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            || PasswordInConnectionString().IsMatch(value);
    }

    // ${DB_PASSWORD} and #{DbPassword}# are filled in at deployment.
    [GeneratedRegex(@"\A(\$\{[^}]+\}|#\{[^}]+\}#?)\z")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"\b(password|pwd)\s*=\s*(?!\$\{|#\{)[^;\s]", RegexOptions.IgnoreCase)]
    private static partial Regex PasswordInConnectionString();
}
