namespace TKit.Checks.Rules;

internal sealed class PinnedBaseImageRule : IRule
{
    public string Id => "TK003";

    public string Title => "Base images have a fixed version";

    public IEnumerable<Violation> Evaluate(ProjectFiles files)
    {
        foreach (var file in files.Dockerfiles)
        {
            var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var stage in DockerStage.Parse(files.Read(file)))
            {
                if (!aliases.Contains(stage.Image) && IsFloating(stage.Image))
                {
                    yield return new Violation(Id, $"'{stage.Image}' can change between builds. Use a version tag.", file);
                }

                if (stage.Alias is not null)
                {
                    aliases.Add(stage.Alias);
                }
            }
        }
    }

    private static bool IsFloating(string image)
    {
        // A variable is resolved at build time, so its value is unknown here.
        if (image.Equals("scratch", StringComparison.OrdinalIgnoreCase) || image.Contains('$') || image.Contains('@'))
        {
            return false;
        }

        // Look after the last slash: in "localhost:5000/api" the colon belongs to the port.
        var name = image[(image.LastIndexOf('/') + 1)..];
        var colon = name.IndexOf(':', StringComparison.Ordinal);
        return colon < 0 || name[(colon + 1)..] == "latest";
    }
}
