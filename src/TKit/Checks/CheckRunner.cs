namespace TKit.Checks;

internal sealed record CheckReport(IReadOnlyList<IRule> Rules, IReadOnlyList<Violation> Violations)
{
    public bool Passed => Violations.Count == 0;
}

internal static class CheckRunner
{
    /// <summary>Runs every rule instead of stopping at the first failure, so one CI run shows all the work.</summary>
    public static CheckReport Run(ProjectFiles files, IReadOnlyList<IRule> rules) =>
        new(rules, [.. rules.SelectMany(rule => rule.Evaluate(files))]);
}
