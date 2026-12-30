namespace TKit.Checks.Rules;

internal sealed class HealthEndpointsRule : IRule
{
    private static readonly string[] RequiredEndpoints = ["/health/live", "/health/ready"];

    public string Id => "TK004";

    public string Title => "Liveness and readiness endpoints are separate";

    public IEnumerable<Violation> Evaluate(ProjectFiles files)
    {
        var sources = files.WithExtension(".cs").ToList();

        foreach (var endpoint in RequiredEndpoints)
        {
            if (!sources.Any(file => files.Read(file).Contains($"\"{endpoint}\"", StringComparison.Ordinal)))
            {
                yield return new Violation(Id, $"No C# file maps \"{endpoint}\".");
            }
        }
    }
}
