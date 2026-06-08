using FluentAssertions;
using Ledger.Domain.Accounts;
using Ledger.Domain.Exceptions;

namespace Ledger.UnitTests.Domain;

public sealed class MoneyTests
{
    [Fact]
    public void Of_ValidAmount_CreatesMoneyCorrectly()
    {
        var money = Money.Of(100.50m, "AUD");

        money.Amount.Should().Be(100.50m);
        money.Currency.Should().Be("AUD");
    }

    [Fact]
    public void Of_LowercaseCurrency_NormalisesToUppercase()
    {
        var money = Money.Of(50m, "aud");

        money.Currency.Should().Be("AUD");
    }

    [Fact]
    public void Of_NegativeAmount_ThrowsDomainException()
    {
        var act = () => Money.Of(-1m, "AUD");

        act.Should().Throw<DomainException>()
            .WithMessage("*negative*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("AU")]
    [InlineData("AUDD")]
    [InlineData(null)]
    public void Of_InvalidCurrency_ThrowsDomainException(string? currency)
    {
        var act = () => Money.Of(100m, currency!);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Add_SameCurrency_ReturnsSumCorrectly()
    {
        var a = Money.Of(100m, "AUD");
        var b = Money.Of(50m, "AUD");

        var result = a.Add(b);

        result.Amount.Should().Be(150m);
        result.Currency.Should().Be("AUD");
    }

    [Fact]
    public void Subtract_SufficientFunds_ReturnsCorrectBalance()
    {
        var balance = Money.Of(200m, "AUD");
        var withdrawal = Money.Of(75m, "AUD");

        var result = balance.Subtract(withdrawal);

        result.Amount.Should().Be(125m);
    }

    [Fact]
    public void Subtract_InsufficientFunds_ThrowsDomainException()
    {
        var balance = Money.Of(50m, "AUD");
        var withdrawal = Money.Of(100m, "AUD");

        var act = () => balance.Subtract(withdrawal);

        act.Should().Throw<DomainException>()
            .WithMessage("*Insufficient funds*");
    }

    [Fact]
    public void Add_DifferentCurrencies_ThrowsDomainException()
    {
        var aud = Money.Of(100m, "AUD");
        var usd = Money.Of(50m, "USD");

        var act = () => aud.Add(usd);

        act.Should().Throw<DomainException>()
            .WithMessage("*Currency mismatch*");
    }

    [Fact]
    public void Equality_SameAmountAndCurrency_AreEqual()
    {
        var a = Money.Of(100m, "AUD");
        var b = Money.Of(100m, "AUD");

        a.Should().Be(b);
        (a == b).Should().BeTrue();
    }

    [Fact]
    public void Equality_DifferentAmount_AreNotEqual()
    {
        var a = Money.Of(100m, "AUD");
        var b = Money.Of(200m, "AUD");

        a.Should().NotBe(b);
    }
}
