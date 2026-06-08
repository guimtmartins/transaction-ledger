using FluentAssertions;
using Ledger.Domain.Accounts;
using Ledger.Domain.Events;
using Ledger.Domain.Exceptions;

namespace Ledger.UnitTests.Domain;

public sealed class AccountTests
{
    // ─── Open ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Open_ValidData_CreatesAccountWithZeroBalance()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");

        account.Id.Should().NotBeEmpty();
        account.OwnerId.Should().Be("user-1");
        account.OwnerName.Should().Be("John Doe");
        account.Balance.Amount.Should().Be(0m);
        account.Balance.Currency.Should().Be("AUD");
        account.Status.Should().Be(AccountStatus.Active);
    }

    [Fact]
    public void Open_RaisesAccountCreatedEvent()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");

        account.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<AccountCreatedEvent>();
    }

    [Theory]
    [InlineData("", "John Doe", "AUD")]
    [InlineData("user-1", "", "AUD")]
    public void Open_InvalidArguments_ThrowsArgumentException(
        string ownerId, string ownerName, string currency)
    {
        var act = () => Account.Open(ownerId, ownerName, currency);

        act.Should().Throw<ArgumentException>();
    }

    // ─── Deposit ──────────────────────────────────────────────────────────────

    [Fact]
    public void Deposit_ValidAmount_IncreasesBalance()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");
        account.ClearDomainEvents();

        account.Deposit(500m, "Paycheck", "user-1");

        account.Balance.Amount.Should().Be(500m);
    }

    [Fact]
    public void Deposit_RaisesMoneyDepositedEvent()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");
        account.ClearDomainEvents();

        account.Deposit(100m, "Test deposit", "user-1");

        account.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<MoneyDepositedEvent>();
    }

    [Fact]
    public void Deposit_NegativeAmount_ThrowsDomainException()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");

        var act = () => account.Deposit(-1m, "Bad deposit", "user-1");

        act.Should().Throw<DomainException>();
    }

    // ─── Withdraw ─────────────────────────────────────────────────────────────

    [Fact]
    public void Withdraw_SufficientFunds_DecreasesBalance()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");
        account.Deposit(1000m, "Initial deposit", "user-1");
        account.ClearDomainEvents();

        account.Withdraw(300m, "Rent", "user-1");

        account.Balance.Amount.Should().Be(700m);
    }

    [Fact]
    public void Withdraw_InsufficientFunds_ThrowsDomainException()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");
        account.Deposit(100m, "Deposit", "user-1");

        var act = () => account.Withdraw(500m, "Too much", "user-1");

        act.Should().Throw<DomainException>()
            .WithMessage("*Insufficient funds*");
    }

    [Fact]
    public void Withdraw_RaisesMoneyWithdrawnEvent()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");
        account.Deposit(500m, "Deposit", "user-1");
        account.ClearDomainEvents();

        account.Withdraw(200m, "ATM withdrawal", "user-1");

        account.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<MoneyWithdrawnEvent>();
    }

    // ─── Transfer ─────────────────────────────────────────────────────────────

    [Fact]
    public void InitiateTransfer_ValidTransfer_DeductsFromSource()
    {
        var source = Account.Open("user-1", "Alice", "AUD");
        source.Deposit(1000m, "Deposit", "user-1");

        var transferId = source.InitiateTransfer(Guid.NewGuid(), 400m, "Transfer", "user-1");

        source.Balance.Amount.Should().Be(600m);
        transferId.Should().NotBeEmpty();
    }

    [Fact]
    public void InitiateTransfer_SameAccount_ThrowsDomainException()
    {
        var account = Account.Open("user-1", "Alice", "AUD");
        account.Deposit(1000m, "Deposit", "user-1");

        var act = () => account.InitiateTransfer(account.Id, 100m, "Self", "user-1");

        act.Should().Throw<DomainException>()
            .WithMessage("*same account*");
    }

    [Fact]
    public void InitiateTransfer_InsufficientFunds_ThrowsDomainException()
    {
        var source = Account.Open("user-1", "Alice", "AUD");
        source.Deposit(50m, "Deposit", "user-1");

        var act = () => source.InitiateTransfer(Guid.NewGuid(), 200m, "Transfer", "user-1");

        act.Should().Throw<DomainException>()
            .WithMessage("*Insufficient funds*");
    }

    [Fact]
    public void FullTransfer_BothAccountsHaveCorrectBalance()
    {
        var transferId = Guid.NewGuid();
        var source = Account.Open("user-1", "Alice", "AUD");
        var destination = Account.Open("user-2", "Bob", "AUD");

        source.Deposit(1000m, "Deposit", "user-1");

        var tid = source.InitiateTransfer(destination.Id, 300m, "Payment", "user-1");
        destination.ReceiveTransfer(source.Id, tid, 300m, "AUD", "Payment", "user-1");

        source.Balance.Amount.Should().Be(700m);
        destination.Balance.Amount.Should().Be(300m);
    }

    // ─── Domain events lifecycle ──────────────────────────────────────────────

    [Fact]
    public void ClearDomainEvents_RemovesAllEvents()
    {
        var account = Account.Open("user-1", "John Doe", "AUD");
        account.DomainEvents.Should().NotBeEmpty();

        account.ClearDomainEvents();

        account.DomainEvents.Should().BeEmpty();
    }
}
