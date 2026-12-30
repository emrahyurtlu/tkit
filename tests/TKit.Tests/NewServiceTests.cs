namespace TKit.Tests;

public class NewServiceTests
{
    [Fact]
    public void A_new_service_passes_every_check()
    {
        using var folder = new TempFolder();

        Assert.Equal(ExitCodes.Success, CliResult.Run("new", "service", "LoanApplication", "-o", folder.Path).ExitCode);

        var check = CliResult.Run("check", Path.Combine(folder.Path, "LoanApplication"));
        Assert.True(check.ExitCode == ExitCodes.Success, check.Output);
    }

    [Fact]
    public void No_template_token_is_left_behind()
    {
        using var folder = new TempFolder();
        CliResult.Run("new", "service", "LoanApplication", "-o", folder.Path);

        var files = Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories);

        Assert.NotEmpty(files);
        Assert.All(files, file =>
        {
            Assert.DoesNotContain("__ServiceName__", file, StringComparison.Ordinal);
            Assert.DoesNotContain("{{ServiceName}}", File.ReadAllText(file), StringComparison.Ordinal);
            Assert.DoesNotContain("{{service-name}}", File.ReadAllText(file), StringComparison.Ordinal);
        });
    }

    [Fact]
    public void An_existing_folder_is_never_touched()
    {
        using var folder = new TempFolder().With("LoanApplication/notes.txt", "mine");

        var result = CliResult.Run("new", "service", "LoanApplication", "-o", folder.Path);

        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
        Assert.Contains("already exists", result.Error, StringComparison.Ordinal);
        Assert.Single(Directory.GetFileSystemEntries(folder.Path));
        Assert.Single(Directory.GetFileSystemEntries(Path.Combine(folder.Path, "LoanApplication")));
    }

    [Fact]
    public void Dry_run_writes_nothing()
    {
        using var folder = new TempFolder();

        var result = CliResult.Run("new", "service", "LoanApplication", "-o", folder.Path, "--dry-run");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains("Dockerfile", result.Output, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(folder.Path));
    }
}
