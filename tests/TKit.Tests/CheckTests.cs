using System.Text.Json;
using TKit.Checks;

namespace TKit.Tests;

public class CheckTests
{
    private static List<Violation> Violations(TempFolder folder, string ruleId) =>
        [.. RuleCatalog.All.Single(rule => rule.Id == ruleId).Evaluate(new ProjectFiles(folder.Path))];

    [Fact]
    public void Missing_dockerfile_is_reported()
    {
        using var folder = new TempFolder();
        Assert.Single(Violations(folder, "TK001"));
    }

    [Theory]
    [InlineData("FROM a:1", 1)]
    [InlineData("FROM a:1\nUSER root", 1)]
    [InlineData("FROM a:1\nUSER 0:0", 1)]
    [InlineData("FROM a:1\nUSER app\nFROM b:1", 1)]
    [InlineData("FROM a:1\nUSER root\nRUN x\nUSER $APP_UID", 0)]
    [InlineData("FROM a:1 AS build\nUSER root\nFROM b:1\nUSER app", 0)]
    public void Only_the_final_user_of_the_final_stage_counts(string dockerfile, int expected)
    {
        using var folder = new TempFolder().With("Dockerfile", dockerfile);
        Assert.Equal(expected, Violations(folder, "TK002").Count);
    }

    [Theory]
    [InlineData("FROM nginx", 1)]
    [InlineData("FROM nginx:latest", 1)]
    [InlineData("FROM localhost:5000/api", 1)]
    [InlineData("FROM --platform=$BUILDPLATFORM nginx AS web", 1)]
    [InlineData("FROM localhost:5000/api:1.2", 0)]
    [InlineData("FROM nginx@sha256:abc", 0)]
    [InlineData("FROM scratch", 0)]
    [InlineData("FROM ${BASE_IMAGE}", 0)]
    [InlineData("FROM nginx:1.27 AS web\nFROM web", 0)]
    public void Floating_base_images_are_reported(string dockerfile, int expected)
    {
        using var folder = new TempFolder().With("Dockerfile", dockerfile);
        Assert.Equal(expected, Violations(folder, "TK003").Count);
    }

    [Fact]
    public void Each_missing_health_endpoint_is_reported()
    {
        using var folder = new TempFolder().With("Program.cs", """app.MapHealthChecks("/health/live");""");
        var violation = Assert.Single(Violations(folder, "TK004"));
        Assert.Contains("/health/ready", violation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Project_settings_are_inherited_from_the_nearest_build_props_only()
    {
        const string Strict = "<Project><PropertyGroup><Nullable>enable</Nullable><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>";
        using var folder = new TempFolder()
            .With("Directory.Build.props", Strict)
            .With("src/Good/Good.csproj", "<Project />")
            .With("src/Overrides/Overrides.csproj", "<Project><PropertyGroup><Nullable>disable</Nullable></PropertyGroup></Project>")
            .With("legacy/Directory.Build.props", "<Project />")
            .With("legacy/Old/Old.csproj", "<Project />");

        var files = Violations(folder, "TK005").Select(violation => violation.File).ToList();

        Assert.Equal(["legacy/Old/Old.csproj", "legacy/Old/Old.csproj", "src/Overrides/Overrides.csproj"], files);
    }

    [Theory]
    [InlineData("""{ "Jwt": { "SigningSecret": "abc" } }""", "Jwt:SigningSecret")]
    [InlineData("""{ "Clients": [ { "api_key": "abc" } ] }""", "Clients:0:api_key")]
    [InlineData("""{ "ConnectionStrings": { "Db": "Server=x;Password=hunter2" } }""", "ConnectionStrings:Db")]
    public void Secrets_are_reported_by_key_and_never_by_value(string json, string key)
    {
        using var folder = new TempFolder().With("appsettings.json", json);
        var violation = Assert.Single(Violations(folder, "TK006"));
        Assert.Contains($"'{key}'", violation.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", violation.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "Password": "" }""")]
    [InlineData("""{ "Password": "${DB_PASSWORD}" }""")]
    [InlineData("""{ "TokenLifetime": "00:15:00" }""")]
    [InlineData("""{ "Db": "Server=x;Password=${DB_PASSWORD}" }""")]
    [InlineData("""{ "Db": "Server=x;Trusted_Connection=True" /* comment */ }""")]
    public void Placeholders_and_ordinary_settings_are_not_secrets(string json)
    {
        using var folder = new TempFolder().With("appsettings.json", json);
        Assert.Empty(Violations(folder, "TK006"));
    }

    [Fact]
    public void Every_deployment_in_a_manifest_is_checked_on_its_own()
    {
        using var folder = new TempFolder().With("k8s.yaml", """
            kind: Deployment
            spec:
              livenessProbe: {}
              readinessProbe: {}
              resources: {}
            ---
            kind: Service
            ---
            kind: Deployment
            spec:
              livenessProbe: {}
            """);

        Assert.Equal(2, Violations(folder, "TK007").Count);
    }

    [Fact]
    public void Build_output_is_ignored()
    {
        using var folder = new TempFolder().With("bin/Debug/appsettings.json", """{ "Password": "x" }""");
        Assert.Empty(Violations(folder, "TK006"));
    }

    [Fact]
    public void Violations_exit_with_1_and_json_stays_parseable()
    {
        using var folder = new TempFolder();

        var result = CliResult.Run("check", folder.Path, "--format", "json");

        Assert.Equal(ExitCodes.ViolationsFound, result.ExitCode);
        using var document = JsonDocument.Parse(result.Output);
        Assert.False(document.RootElement.GetProperty("passed").GetBoolean());
        Assert.NotEqual(0, document.RootElement.GetProperty("violations").GetArrayLength());
    }

    [Fact]
    public void Disabled_rules_do_not_fail_the_check()
    {
        using var folder = new TempFolder();
        Assert.Equal(ExitCodes.Success, CliResult.Run("check", folder.Path, "--disable", "TK001", "--disable", "TK004").ExitCode);
    }

    [Theory]
    [InlineData("check", "/no/such/folder")]
    [InlineData("check", "--format", "xml")]
    [InlineData("check", "--disable", "TK999")]
    [InlineData("unknown")]
    [InlineData("new", "service", "not-valid")]
    public void Wrong_usage_exits_with_2(params string[] args) =>
        Assert.Equal(ExitCodes.UsageError, CliResult.Run(args).ExitCode);
}
