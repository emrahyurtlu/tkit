using TKit.Checks.Rules;

namespace TKit.Checks;

internal static class RuleCatalog
{
    // Listed by hand rather than found by reflection: the full set is visible in one place,
    // and forgetting to register a rule shows up in review.
    public static IReadOnlyList<IRule> All { get; } =
    [
        new DockerfileExistsRule(),
        new NonRootContainerRule(),
        new PinnedBaseImageRule(),
        new HealthEndpointsRule(),
        new StrictCompilationRule(),
        new NoSecretsInSettingsRule(),
        new KubernetesDeploymentRule(),
    ];
}
