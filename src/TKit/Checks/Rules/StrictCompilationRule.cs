using System.Xml;
using System.Xml.Linq;

namespace TKit.Checks.Rules;

internal sealed class StrictCompilationRule : IRule
{
    private static readonly (string Property, string Expected)[] Required =
        [("Nullable", "enable"), ("TreatWarningsAsErrors", "true")];

    public string Id => "TK005";

    public string Title => "Nullable is on and warnings fail the build";

    public IEnumerable<Violation> Evaluate(ProjectFiles files)
    {
        foreach (var project in files.WithExtension(".csproj"))
        {
            var props = NearestBuildProps(files, project);

            foreach (var (property, expected) in Required)
            {
                // MSBuild imports Directory.Build.props first, so the project file wins.
                var actual = ReadProperty(files, project, property)
                    ?? (props is null ? null : ReadProperty(files, props, property));

                if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                {
                    yield return new Violation(Id, $"Set <{property}>{expected}</{property}>.", project);
                }
            }
        }
    }

    // MSBuild stops at the first Directory.Build.props it finds going up; it does not merge them.
    private static string? NearestBuildProps(ProjectFiles files, string project)
    {
        var folder = project;
        while (folder.Length > 0)
        {
            folder = folder.Contains('/') ? folder[..folder.LastIndexOf('/')] : "";
            var candidate = folder.Length == 0 ? "Directory.Build.props" : $"{folder}/Directory.Build.props";
            if (files.All.Contains(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string? ReadProperty(ProjectFiles files, string file, string property)
    {
        try
        {
            return XDocument.Parse(files.Read(file))
                .Descendants()
                .LastOrDefault(element => element.Name.LocalName == property)?
                .Value.Trim();
        }
        catch (XmlException)
        {
            // An unreadable project sets nothing, so the rule reports it.
            return null;
        }
    }
}
