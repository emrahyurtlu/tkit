using TKit.Scaffolding;

namespace TKit.Tests;

public class ServiceNameTests
{
    [Theory]
    [InlineData("LoanApplication", "loan-application")]
    [InlineData("Loans.Application", "loans-application")]
    [InlineData("SMSGateway", "sms-gateway")]
    [InlineData("Invoice", "invoice")]
    [InlineData("Orders2Go", "orders2-go")]
    public void Valid_names_get_a_kebab_case_form(string input, string expected)
    {
        Assert.True(ServiceName.TryParse(input, out var name, out _));
        Assert.Equal(input, name.Value);
        Assert.Equal(expected, name.KebabCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("loanApplication")]
    [InlineData("Loan-Application")]
    [InlineData("../Escape")]
    [InlineData("Loans.")]
    [InlineData("KrediBaşvuru")]
    [InlineData("Loans\n")]
    [InlineData("System")]
    [InlineData("Microsoft.Loans")]
    public void Invalid_names_are_rejected_with_a_reason(string input)
    {
        Assert.False(ServiceName.TryParse(input, out _, out var error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Names_longer_than_a_kubernetes_label_are_rejected() =>
        Assert.False(ServiceName.TryParse(new string('A', 64), out _, out _));
}
