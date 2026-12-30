using System.Collections.Concurrent;

namespace TKit.Checks;

/// <summary>Read-only view of the checked folder. Rules never touch the disk directly.</summary>
internal sealed class ProjectFiles
{
    private static readonly HashSet<string> IgnoredFolders =
        new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".git", ".vs", ".idea", "node_modules" };

    private readonly ConcurrentDictionary<string, string> _contents = new(StringComparer.Ordinal);
    private readonly string _root;

    public ProjectFiles(string root)
    {
        _root = root;
        All = [.. Enumerate(new DirectoryInfo(root)).Order(StringComparer.Ordinal)];
    }

    /// <summary>Paths relative to the root, always with forward slashes.</summary>
    public IReadOnlyList<string> All { get; }

    public IEnumerable<string> WithExtension(params string[] extensions) =>
        All.Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase));

    public IEnumerable<string> Dockerfiles =>
        All.Where(file => Path.GetFileName(file).Equals("Dockerfile", StringComparison.OrdinalIgnoreCase));

    public string Read(string file) =>
        _contents.GetOrAdd(file, relative => File.ReadAllText(Path.Combine(_root, relative)));

    private IEnumerable<string> Enumerate(DirectoryInfo folder)
    {
        foreach (var file in folder.EnumerateFiles())
        {
            yield return Path.GetRelativePath(_root, file.FullName).Replace('\\', '/');
        }

        foreach (var child in folder.EnumerateDirectories())
        {
            // Links are skipped: a link to a parent folder would never end.
            if (IgnoredFolders.Contains(child.Name) || child.LinkTarget is not null)
            {
                continue;
            }

            foreach (var file in Enumerate(child))
            {
                yield return file;
            }
        }
    }
}
