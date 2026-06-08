using FluentAssertions;
using Ledger.Application.Accounts.Commands.CreateAccount;
using Ledger.Application.Common.Interfaces;
using Ledger.Domain.Accounts;
using NSubstitute;

namespace Ledger.UnitTests.Application;

public sealed class CreateAccountCommandHandlerTests
{
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly IEventStoreRepository _eventStore = Substitute.For<IEventStoreRepository>();
    private readonly CreateAccountCommandHandler _handler;

    public CreateAccountCommandHandlerTests()
    {
        _handler = new CreateAccountCommandHandler(_accountRepository, _eventStore);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsAccountDtoWithZeroBalance()
    {
        var command = new CreateAccountCommand("user-1", "John Doe", "AUD");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.OwnerId.Should().Be("user-1");
        result.OwnerName.Should().Be("John Doe");
        result.Currency.Should().Be("AUD");
        result.Balance.Should().Be(0m);
        result.Status.Should().Be("Active");
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_ValidCommand_PersistsAccountToRepository()
    {
        var command = new CreateAccountCommand("user-1", "John Doe", "AUD");

        await _handler.Handle(command, CancellationToken.None);

        await _accountRepository
            .Received(1)
            .AddAsync(Arg.Any<Account>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ValidCommand_AppendsEventsToEventStore()
    {
        var command = new CreateAccountCommand("user-1", "John Doe", "AUD");

        await _handler.Handle(command, CancellationToken.None);

        await _eventStore
            .Received(1)
            .AppendEventsAsync(
                streamId: Arg.Any<Guid>(),
                events: Arg.Any<IEnumerable<Ledger.Domain.Common.DomainEvent>>(),
                initiatedByUserId: Arg.Is("user-1"),
                correlationId: Arg.Any<string>(),
                cancellationToken: Arg.Any<CancellationToken>());
    }
}
