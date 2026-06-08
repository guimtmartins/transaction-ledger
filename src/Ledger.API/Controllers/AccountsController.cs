using Ledger.Application.Accounts.Commands.CreateAccount;
using Ledger.Application.Accounts.Commands.Deposit;
using Ledger.Application.Accounts.Commands.Transfer;
using Ledger.Application.Accounts.Commands.Withdraw;
using Ledger.Application.Accounts.Queries.GetAccount;
using Ledger.Application.Accounts.Queries.GetTransactionHistory;
using Ledger.Application.Accounts.Queries.ListAccounts;
using Ledger.Application.Common.Pagination;
using Ledger.Application.DTOs;
using Ledger.API.Requests;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Ledger.API.Controllers;

/// <summary>
/// Financial account management endpoints.
///
/// Design decisions:
/// - Controllers are thin — they only map HTTP → MediatR command/query and back.
/// - No business logic here. Everything flows through the MediatR pipeline.
/// - ProducesResponseType attributes drive Swagger documentation.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class AccountsController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Returns a paginated list of accounts, optionally filtered by owner.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AccountDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAccounts(
        [FromQuery] string? ownerId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new ListAccountsQuery(ownerId, page, pageSize);
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Opens a new financial account.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateAccount(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateAccountCommand(
            OwnerId: request.OwnerId,
            OwnerName: request.OwnerName,
            Currency: request.Currency);

        var account = await mediator.Send(command, cancellationToken);

        return CreatedAtAction(nameof(GetAccount), new { accountId = account.Id }, account);
    }

    /// <summary>Retrieves account details and current balance.</summary>
    [HttpGet("{accountId:guid}")]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAccount(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var query = new GetAccountQuery(accountId);
        var account = await mediator.Send(query, cancellationToken);
        return Ok(account);
    }

    /// <summary>
    /// Returns the paginated event stream for an account — the immutable audit trail.
    /// Every deposit, withdrawal and transfer is recorded here forever.
    /// </summary>
    [HttpGet("{accountId:guid}/transactions")]
    [ProducesResponseType(typeof(PagedResult<TransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactionHistory(
        Guid accountId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetTransactionHistoryQuery(accountId, page, pageSize);
        var transactions = await mediator.Send(query, cancellationToken);
        return Ok(transactions);
    }

    /// <summary>Deposits funds into an account.</summary>
    [HttpPost("{accountId:guid}/deposit")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Deposit(
        Guid accountId,
        [FromBody] DepositRequest request,
        CancellationToken cancellationToken)
    {
        var command = new DepositCommand(
            AccountId: accountId,
            Amount: request.Amount,
            Description: request.Description,
            InitiatedByUserId: request.InitiatedByUserId);

        await mediator.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Withdraws funds from an account. Returns 422 if insufficient funds.</summary>
    [HttpPost("{accountId:guid}/withdraw")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Withdraw(
        Guid accountId,
        [FromBody] WithdrawRequest request,
        CancellationToken cancellationToken)
    {
        var command = new WithdrawCommand(
            AccountId: accountId,
            Amount: request.Amount,
            Description: request.Description,
            InitiatedByUserId: request.InitiatedByUserId);

        await mediator.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Transfers funds between two accounts.
    /// Returns the TransferId for correlation in the audit trail.
    /// </summary>
    [HttpPost("{accountId:guid}/transfer")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Transfer(
        Guid accountId,
        [FromBody] TransferRequest request,
        CancellationToken cancellationToken)
    {
        var command = new TransferCommand(
            SourceAccountId: accountId,
            DestinationAccountId: request.DestinationAccountId,
            Amount: request.Amount,
            Description: request.Description,
            InitiatedByUserId: request.InitiatedByUserId);

        var transferId = await mediator.Send(command, cancellationToken);
        return Ok(new { transferId });
    }
}
