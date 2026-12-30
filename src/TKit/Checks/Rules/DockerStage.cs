using System.Text.RegularExpressions;

namespace TKit.Checks.Rules;

/// <summary>Just enough Dockerfile parsing for the rules: build stages, base images and USER.</summary>
internal sealed partial record DockerStage(string Image, string? Alias, string? User)
{
    public static IReadOnlyList<DockerStage> Parse(string dockerfile)
    {
        var stages = new List<DockerStage>();

        // A trailing backslash continues an instruction on the next line.
        foreach (var line in LineContinuation().Replace(dockerfile, " ").Split('\n').Select(line => line.Trim()))
        {
            if (FromInstruction().Match(line) is { Success: true } from)
            {
                var alias = from.Groups["alias"];
                stages.Add(new DockerStage(from.Groups["image"].Value, alias.Success ? alias.Value : null, null));
            }
            else if (stages.Count > 0 && UserInstruction().Match(line) is { Success: true } user)
            {
                stages[^1] = stages[^1] with { User = user.Groups["user"].Value };
            }
        }

        return stages;
    }

    [GeneratedRegex(@"\\[ \t]*\r?\n")]
    private static partial Regex LineContinuation();

    [GeneratedRegex(@"\AFROM\s+(--\S+\s+)*(?<image>\S+)(\s+AS\s+(?<alias>\S+))?", RegexOptions.IgnoreCase)]
    private static partial Regex FromInstruction();

    [GeneratedRegex(@"\AUSER\s+(?<user>\S+)", RegexOptions.IgnoreCase)]
    private static partial Regex UserInstruction();
}
