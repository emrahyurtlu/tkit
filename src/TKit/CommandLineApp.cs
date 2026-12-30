using System.CommandLine;
using TKit.Commands;

namespace TKit;

internal static class CommandLineApp
{
    public static int Run(string[] args, InvocationConfiguration configuration)
    {
        var parseResult = BuildRootCommand().Parse(args);

        // System.CommandLine returns 1 for a parse error, which is our "violations found".
        // Print its help and suggestions as usual, but return our own code.
        if (parseResult.Errors.Count > 0)
        {
            parseResult.Invoke(configuration);
            return ExitCodes.UsageError;
        }

        return parseResult.Invoke(configuration);
    }

    private static RootCommand BuildRootCommand() =>
        new("Scaffolds production-ready .NET services and checks them against team standards.")
        {
            new Command("new", "Create something from a template.") { NewServiceCommand.Create() },
            CheckCommand.Create(),
        };
}
