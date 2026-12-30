namespace TKit;

/// <summary>
/// Exit codes are the contract with CI. A pipeline must be able to tell
/// "the project breaks a rule" from "the tool was called wrongly".
/// </summary>
internal static class ExitCodes
{
    public const int Success = 0;
    public const int ViolationsFound = 1;
    public const int UsageError = 2;
}
