namespace TKit.Checks.Rules;

internal sealed class NonRootContainerRule : IRule
{
    public string Id => "TK002";

    public string Title => "Container does not run as root";

    public IEnumerable<Violation> Evaluate(ProjectFiles files)
    {
        foreach (var file in files.Dockerfiles)
        {
            // Only the last stage reaches production; build stages may run as root.
            if (DockerStage.Parse(files.Read(file)) is not [.., var final])
            {
                continue;
            }

            var user = final.User?.Split(':')[0];
            if (user is null or "root" or "0")
            {
                yield return new Violation(Id, "The final stage runs as root. Add 'USER $APP_UID'.", file);
            }
        }
    }
}
