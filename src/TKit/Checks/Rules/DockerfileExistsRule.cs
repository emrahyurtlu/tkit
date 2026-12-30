namespace TKit.Checks.Rules;

internal sealed class DockerfileExistsRule : IRule
{
    public string Id => "TK001";

    public string Title => "Service has a Dockerfile";

    public IEnumerable<Violation> Evaluate(ProjectFiles files)
    {
        if (!files.Dockerfiles.Any())
        {
            yield return new Violation(Id, "No Dockerfile found. Every service must ship as a container image.");
        }
    }
}
