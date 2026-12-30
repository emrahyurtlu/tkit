using System.Text.Json;

namespace TKit.Checks;

internal static class ReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static void WriteText(TextWriter writer, CheckReport report)
    {
        foreach (var rule in report.Rules)
        {
            var violations = report.Violations.Where(violation => violation.RuleId == rule.Id).ToList();
            writer.WriteLine($"{(violations.Count == 0 ? "PASS" : "FAIL")}  {rule.Id}  {rule.Title}");

            foreach (var violation in violations)
            {
                var location = violation.File is null ? "" : $"{violation.File}: ";
                writer.WriteLine($"        {location}{violation.Message}");
            }
        }

        writer.WriteLine();
        writer.WriteLine(report.Passed
            ? $"All {report.Rules.Count} rules passed."
            : $"{report.Violations.Count} violation(s) found.");
    }

    public static void WriteJson(TextWriter writer, CheckReport report) =>
        writer.WriteLine(JsonSerializer.Serialize(
            new
            {
                report.Passed,
                Rules = report.Rules.Select(rule => new { rule.Id, rule.Title }),
                report.Violations,
            },
            JsonOptions));
}
