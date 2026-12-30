using System.CommandLine;
using TKit.Scaffolding;

namespace TKit.Commands;

internal static class NewServiceCommand
{
    public static Command Create()
    {
        var name = new Argument<string>("name")
        {
            Description = "PascalCase service name, for example LoanApplication or Loans.Application.",
        };
        var output = new Option<DirectoryInfo>("--output", "-o")
        {
            Description = "Folder in which the service folder is created.",
            DefaultValueFactory = _ => new DirectoryInfo(Directory.GetCurrentDirectory()),
        };
        var dryRun = new Option<bool>("--dry-run")
        {
            Description = "List the files without writing them.",
        };

        var command = new Command("service", "Create a containerized ASP.NET Core service.") { name, output, dryRun };

        command.SetAction(result =>
        {
            var stdout = result.InvocationConfiguration.Output;
            var stderr = result.InvocationConfiguration.Error;

            if (!ServiceName.TryParse(result.GetRequiredValue(name), out var serviceName, out var error))
            {
                stderr.WriteLine($"error: {error}");
                return ExitCodes.UsageError;
            }

            var target = Path.Combine(result.GetRequiredValue(output).FullName, serviceName.Value);
            var files = ServiceTemplate.Render(serviceName);

            if (result.GetValue(dryRun))
            {
                stdout.WriteLine($"Would create {target}:");
                WriteFileList(stdout, files);
                return ExitCodes.Success;
            }

            try
            {
                AtomicDirectoryWriter.Write(target, files);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                stderr.WriteLine($"error: {exception.Message}");
                return ExitCodes.UsageError;
            }

            stdout.WriteLine($"Created {target}:");
            WriteFileList(stdout, files);
            stdout.WriteLine();
            stdout.WriteLine($"Next: dotnet run --project \"{Path.Combine(target, "src", serviceName.Value)}\"");
            return ExitCodes.Success;
        });

        return command;
    }

    private static void WriteFileList(TextWriter writer, IEnumerable<RenderedFile> files)
    {
        foreach (var file in files)
        {
            writer.WriteLine($"  {file.RelativePath}");
        }
    }
}
