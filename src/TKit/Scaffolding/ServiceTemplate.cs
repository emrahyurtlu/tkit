using System.Reflection;

namespace TKit.Scaffolding;

internal sealed record RenderedFile(string RelativePath, string Content);

internal static class ServiceTemplate
{
    private const string Root = "service/";

    /// <summary>
    /// Plain token replacement. Conditions and loops in templates are where scaffolding tools
    /// become hard to maintain; if one is ever needed, that is the time to add an engine.
    /// </summary>
    public static IReadOnlyList<RenderedFile> Render(ServiceName name)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Resource names carry the separator of the machine that built the tool.
        return [.. assembly.GetManifestResourceNames()
            .Select(resource => (Resource: resource, Path: resource.Replace('\\', '/')))
            .Where(entry => entry.Path.StartsWith(Root, StringComparison.Ordinal))
            .OrderBy(entry => entry.Path, StringComparer.Ordinal)
            .Select(entry => new RenderedFile(
                entry.Path[Root.Length..].Replace("__ServiceName__", name.Value, StringComparison.Ordinal),
                Read(assembly, entry.Resource)
                    .Replace("{{ServiceName}}", name.Value, StringComparison.Ordinal)
                    .Replace("{{service-name}}", name.KebabCase, StringComparison.Ordinal)))];
    }

    private static string Read(Assembly assembly, string resource)
    {
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
