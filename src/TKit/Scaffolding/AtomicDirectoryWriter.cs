namespace TKit.Scaffolding;

internal static class AtomicDirectoryWriter
{
    /// <summary>
    /// Writes to a temporary sibling folder and then renames it, so a full disk or Ctrl+C
    /// never leaves a half-written service that looks complete. The sibling location keeps
    /// the rename on one volume; a move across volumes would fail.
    /// </summary>
    /// <exception cref="IOException">The target already exists.</exception>
    public static void Write(string target, IEnumerable<RenderedFile> files)
    {
        if (Path.Exists(target))
        {
            throw new IOException($"{target} already exists. Nothing was written.");
        }

        var parent = Path.GetDirectoryName(Path.GetFullPath(target))!;
        Directory.CreateDirectory(parent);
        var staging = Path.Combine(parent, $".tkit-{Guid.NewGuid():N}");

        try
        {
            foreach (var file in files)
            {
                var path = Path.Combine(staging, file.RelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, file.Content);
            }

            Directory.Move(staging, target);
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }
}
