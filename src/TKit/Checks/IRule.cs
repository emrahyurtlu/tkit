namespace TKit.Checks;

/// <summary>One team standard. A new standard is a new class plus one line in <see cref="RuleCatalog"/>.</summary>
internal interface IRule
{
    string Id { get; }

    string Title { get; }

    IEnumerable<Violation> Evaluate(ProjectFiles files);
}

/// <param name="Message">What is wrong and how to fix it.</param>
/// <param name="File">Path relative to the checked folder, or null when a file is missing altogether.</param>
internal sealed record Violation(string RuleId, string Message, string? File = null);
