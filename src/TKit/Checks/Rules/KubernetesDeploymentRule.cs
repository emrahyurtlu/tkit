using System.Text.RegularExpressions;

namespace TKit.Checks.Rules;

/// <summary>
/// Text-based on purpose: it only asks whether a block is present, which does not justify a
/// YAML dependency. It does not check each container of a multi-container pod.
/// </summary>
internal sealed partial class KubernetesDeploymentRule : IRule
{
    private static readonly string[] RequiredBlocks = ["livenessProbe", "readinessProbe", "resources"];

    public string Id => "TK007";

    public string Title => "Kubernetes deployments define probes and resources";

    public IEnumerable<Violation> Evaluate(ProjectFiles files)
    {
        foreach (var file in files.WithExtension(".yaml", ".yml"))
        {
            foreach (var document in DocumentSeparator().Split(files.Read(file)).Where(text => DeploymentKind().IsMatch(text)))
            {
                foreach (var block in RequiredBlocks)
                {
                    if (!Regex.IsMatch(document, $@"^[ \t-]*{block}:", RegexOptions.Multiline))
                    {
                        yield return new Violation(Id, $"A Deployment has no '{block}'.", file);
                    }
                }
            }
        }
    }

    [GeneratedRegex(@"^---.*$", RegexOptions.Multiline)]
    private static partial Regex DocumentSeparator();

    [GeneratedRegex(@"^kind:[ \t]*Deployment\b", RegexOptions.Multiline)]
    private static partial Regex DeploymentKind();
}
