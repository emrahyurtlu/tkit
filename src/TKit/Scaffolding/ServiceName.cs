using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace TKit.Scaffolding;

/// <summary>
/// A validated service name. One input feeds a C# namespace, a folder, an image name and a
/// Kubernetes label, so it must satisfy the strictest of them before anything is written.
/// </summary>
internal sealed partial class ServiceName
{
    private const int MaxKubernetesLabelLength = 63;

    // As a first segment these would shadow the real System/Microsoft namespaces or the
    // compiler-generated Program class, and the generated code would not compile.
    private static readonly HashSet<string> ReservedRoots = ["System", "Microsoft", "Program"];

    private ServiceName(string value, string kebabCase)
    {
        Value = value;
        KebabCase = kebabCase;
    }

    /// <summary>PascalCase form: namespace, project and folder name.</summary>
    public string Value { get; }

    /// <summary>kebab-case form: container image and Kubernetes resource name.</summary>
    public string KebabCase { get; }

    public static bool TryParse(
        string input,
        [NotNullWhen(true)] out ServiceName? name,
        [NotNullWhen(false)] out string? error)
    {
        name = null;
        error = null;

        if (!PascalCaseSegments().IsMatch(input))
        {
            error = $"'{input}' is not a valid name. Use PascalCase with ASCII letters and digits, for example LoanApplication.";
            return false;
        }

        if (ReservedRoots.Contains(input.Split('.')[0]))
        {
            error = $"'{input}' starts with a reserved name and would not compile.";
            return false;
        }

        // Invariant on purpose: under tr-TR, "Invoice".ToLower() gives "ınvoice",
        // which is not a valid image name.
        var kebab = WordBoundary().Replace(input, "-").Replace('.', '-').ToLowerInvariant();
        if (kebab.Length > MaxKubernetesLabelLength)
        {
            error = $"'{kebab}' is longer than the {MaxKubernetesLabelLength} characters Kubernetes allows.";
            return false;
        }

        name = new ServiceName(input, kebab);
        return true;
    }

    [GeneratedRegex(@"\A[A-Z][A-Za-z0-9]*(\.[A-Z][A-Za-z0-9]*)*\z")]
    private static partial Regex PascalCaseSegments();

    // Between "n" and "A" in LoanApplication, and between "S" and "G" in SMSGateway.
    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();
}
