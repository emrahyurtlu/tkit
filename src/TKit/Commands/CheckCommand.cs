using System.CommandLine;
using TKit.Checks;

namespace TKit.Commands;

internal static class CheckCommand
{
    public static Command Create()
    {
        var path = new Argument<DirectoryInfo>("path")
        {
            Description = "Service folder to check.",
            DefaultValueFactory = _ => new DirectoryInfo(Directory.GetCurrentDirectory()),
        };
        var format = new Option<string>("--format")
        {
            Description = "Output format.",
            DefaultValueFactory = _ => "text",
        };
        format.AcceptOnlyFromAmong("text", "json");
        var disable = new Option<string[]>("--disable")
        {
            Description = "Rule to skip, for example TK007. Can be repeated.",
        };
        disable.AcceptOnlyFromAmong([.. RuleCatalog.All.Select(rule => rule.Id)]);

        var command = new Command("check", "Check a service against the team standards.") { path, format, disable };

        command.SetAction(result =>
        {
            var root = result.GetRequiredValue(path);
            if (!root.Exists)
            {
                result.InvocationConfiguration.Error.WriteLine($"error: folder not found: {root.FullName}");
                return ExitCodes.UsageError;
            }

            var disabled = result.GetValue(disable) ?? [];
            var rules = RuleCatalog.All.Where(rule => !disabled.Contains(rule.Id)).ToList();

            CheckReport report;
            try
            {
                report = CheckRunner.Run(new ProjectFiles(root.FullName), rules);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                result.InvocationConfiguration.Error.WriteLine($"error: {exception.Message}");
                return ExitCodes.UsageError;
            }

            var stdout = result.InvocationConfiguration.Output;
            if (result.GetValue(format) == "json")
            {
                ReportWriter.WriteJson(stdout, report);
            }
            else
            {
                ReportWriter.WriteText(stdout, report);
            }

            return report.Passed ? ExitCodes.Success : ExitCodes.ViolationsFound;
        });

        return command;
    }
}
