using Ledger.Domain.Common;
using Ledger.Domain.Events;
using Ledger.Domain.Exceptions;

namespace Ledger.Domain.Accounts;

/// <summary>
/// The Account aggregate root.
///
/// Core design decisions:
/// - Private constructor: accounts can only be created via <see cref="Open"/>.
/// - All state changes go through domain events; the Apply methods are the single
///   source of truth for how state mutates — enabling full event replay.
/// - Balance is never stored directly in the event store; it is always projected
///   from the event stream.
/// </summary>
public sealed class Account : AggregateRoot
{
    public Guid Id { get; private set; }
    public string OwnerId { get; private set; } = string.Empty;
    public string OwnerName { get; private set; } = string.Empty;
    public Money Balance { get; private set; } = null!;
    public AccountStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    // EF Core requires a parameterless constructor for materialization.
    // Private ensures no one can create an invalid aggregate from outside.
    private Account() { }

    /// <summary>
    /// Factory method — the only way to open a new account.
    /// Raises <see cref="AccountCreatedEvent"/> to record the fact.
    /// </summary>
    public static Account Open(string ownerId, string ownerName, string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerName);

        var account = new Account();
        var @event = new AccountCreatedEvent(
            AccountId: Guid.NewGuid(),
            OwnerId: ownerId,
            OwnerName: ownerName,
            Currency: currency,
            CreatedAt: DateTimeOffset.UtcNow);

        account.Apply(@event);
        account.RaiseDomainEvent(@event);
        return account;
    }

    /// <summary>
    /// Deposits money into the account.
    /// Validates account status before allowing the operation.
    /// </summary>
    public void Deposit(decimal amount, string description, string initiatedByUserId)
    {
        EnsureAccountIsActive();
        ArgumentException.ThrowIfNullOrWhiteSpace(initiatedByUserId);

        var money = Money.Of(amount, Balance.Currency);

        var @event = new MoneyDepositedEvent(
            AccountId: Id,
            TransactionId: Guid.NewGuid(),
            Amount: money.Amount,
            Currency: money.Currency,
            Description: description,
            InitiatedByUserId: initiatedByUserId);

        Apply(@event);
        RaiseDomainEvent(@event);
    }

    /// <summary>
    /// Withdraws money from the account.
    /// The Money value object enforces overdraft protection.
    /// </summary>
    public void Withdraw(decimal amount, string description, string initiatedByUserId)
    {
        EnsureAccountIsActive();
        ArgumentException.ThrowIfNullOrWhiteSpace(initiatedByUserId);

        var money = Money.Of(amount, Balance.Currency);

        // Money.Subtract throws DomainException if insufficient funds
        _ = Balance.Subtract(money);

        var @event = new MoneyWithdrawnEvent(
            AccountId: Id,
            TransactionId: Guid.NewGuid(),
            Amount: money.Amount,
            Currency: money.Currency,
            Description: description,
            InitiatedByUserId: initiatedByUserId);

        Apply(@event);
        RaiseDomainEvent(@event);
    }

    /// <summary>
    /// Initiates a transfer out of this account.
    /// The Application layer is responsible for crediting the destination account.
    /// </summary>
    public Guid InitiateTransfer(
        Guid destinationAccountId,
        decimal amount,
        string description,
        string initiatedByUserId)
    {
        EnsureAccountIsActive();

        if (destinationAccountId == Id)
            throw new DomainException("Cannot transfer to the same account.");

        var money = Money.Of(amount, Balance.Currency);
        _ = Balance.Subtract(money); // guard: will throw if insufficient

        var transferId = Guid.NewGuid();

        var @event = new TransferInitiatedEvent(
            SourceAccountId: Id,
            DestinationAccountId: destinationAccountId,
            TransferId: transferId,
            Amount: money.Amount,
            Currency: money.Currency,
            Description: description,
            InitiatedByUserId: initiatedByUserId);

        Apply(@event);
        RaiseDomainEvent(@event);
        return transferId;
    }

    /// <summary>
    /// Credits this account from an inbound transfer.
    /// </summary>
    public void ReceiveTransfer(
        Guid sourceAccountId,
        Guid transferId,
        decimal amount,
        string currency,
        string description,
        string initiatedByUserId)
    {
        EnsureAccountIsActive();

        var money = Money.Of(amount, currency);

        var @event = new TransferReceivedEvent(
            DestinationAccountId: Id,
            SourceAccountId: sourceAccountId,
            TransferId: transferId,
            Amount: money.Amount,
            Currency: money.Currency,
            Description: description,
            InitiatedByUserId: initiatedByUserId);

        Apply(@event);
        RaiseDomainEvent(@event);
    }

    // ─── State applicators ────────────────────────────────────────────────────
    // Apply methods are the single place where state mutates.
    // They are also used during event replay (reconstitution from event store).

    private void Apply(AccountCreatedEvent e)
    {
        Id = e.AccountId;
        OwnerId = e.OwnerId;
        OwnerName = e.OwnerName;
        Balance = Money.Zero(e.Currency);
        Status = AccountStatus.Active;
        CreatedAt = e.CreatedAt;
    }

    private void Apply(MoneyDepositedEvent e) =>
        Balance = Balance.Add(Money.Of(e.Amount, e.Currency));

    private void Apply(MoneyWithdrawnEvent e) =>
        Balance = Balance.Subtract(Money.Of(e.Amount, e.Currency));

    private void Apply(TransferInitiatedEvent e) =>
        Balance = Balance.Subtract(Money.Of(e.Amount, e.Currency));

    private void Apply(TransferReceivedEvent e) =>
        Balance = Balance.Add(Money.Of(e.Amount, e.Currency));

    // ─── Guards ───────────────────────────────────────────────────────────────

    private void EnsureAccountIsActive()
    {
        if (Status != AccountStatus.Active)
            throw new DomainException($"Account {Id} is not active. Current status: {Status}.");
    }
}
