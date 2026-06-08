using Ledger.Application.DTOs;
using MediatR;

namespace Ledger.Application.Accounts.Commands.CreateAccount;

/// <summary>
/// Command to open a new financial account.
/// Commands are write-only — they carry intent and return a minimal result.
/// </summary>
public sealed record CreateAccountCommand(
    string OwnerId,
    string OwnerName,
    string Currency) : IRequest<AccountDto>;
