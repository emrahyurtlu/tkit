using System.CommandLine;

namespace TKit.Tests;

/// <summary>A real folder on disk: the tool's whole job is files, so faking them would test little.</summary>
public sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("tkit-tests-").FullName;

    public TempFolder With(string file, string content)
    {
        var path = System.IO.Path.Combine(Path, file);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return this;
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}

internal sealed record CliResult(int ExitCode, string Output, string Error)
{
    /// <summary>Runs the tool in-process, through the same entry point as Program.cs.</summary>
    public static CliResult Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CommandLineApp.Run(args, new InvocationConfiguration { Output = output, Error = error });
        return new CliResult(exitCode, output.ToString(), error.ToString());
    }
}
