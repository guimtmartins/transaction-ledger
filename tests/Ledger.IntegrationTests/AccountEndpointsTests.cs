using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Ledger.Application.Common.Pagination;
using Ledger.Application.DTOs;
using Ledger.IntegrationTests.Infrastructure;

namespace Ledger.IntegrationTests;

/// <summary>
/// Integration tests that exercise the full HTTP → Domain → PostgreSQL stack.
/// Each test runs against a real PostgreSQL instance via Testcontainers.
/// </summary>
public sealed class AccountEndpointsTests(LedgerWebAppFactory factory)
    : IClassFixture<LedgerWebAppFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // ─── POST /api/accounts ───────────────────────────────────────────────────

    [Fact]
    public async Task CreateAccount_ValidRequest_Returns201WithAccountDto()
    {
        var response = await _client.PostAsJsonAsync("/api/accounts", new
        {
            ownerId = "user-001",
            ownerName = "Guim Martins",
            currency = "AUD"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var account = await response.Content.ReadFromJsonAsync<AccountDto>();
        account.Should().NotBeNull();
        account!.OwnerId.Should().Be("user-001");
        account.Balance.Should().Be(0m);
        account.Currency.Should().Be("AUD");
        account.Status.Should().Be("Active");
    }

    [Fact]
    public async Task CreateAccount_InvalidCurrency_Returns422()
    {
        var response = await _client.PostAsJsonAsync("/api/accounts", new
        {
            ownerId = "user-001",
            ownerName = "Test User",
            currency = "XXX"  // not in the supported list
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreateAccount_MissingFields_Returns422()
    {
        var response = await _client.PostAsJsonAsync("/api/accounts", new
        {
            ownerId = "",
            ownerName = "",
            currency = "AUD"
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // ─── GET /api/accounts/{id} ───────────────────────────────────────────────

    [Fact]
    public async Task GetAccount_ExistingAccount_Returns200()
    {
        var accountId = await CreateAccountAsync("user-002", "Alice", "AUD");

        var response = await _client.GetAsync($"/api/accounts/{accountId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var account = await response.Content.ReadFromJsonAsync<AccountDto>();
        account!.Id.Should().Be(accountId);
    }

    [Fact]
    public async Task GetAccount_NonExistentId_Returns404()
    {
        var response = await _client.GetAsync($"/api/accounts/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── POST /deposit + GET /transactions ───────────────────────────────────

    [Fact]
    public async Task Deposit_ValidAmount_UpdatesBalanceAndCreatesEvent()
    {
        var accountId = await CreateAccountAsync("user-003", "Bob", "AUD");

        var depositResponse = await _client.PostAsJsonAsync(
            $"/api/accounts/{accountId}/deposit", new
            {
                amount = 500.00m,
                description = "Paycheck",
                initiatedByUserId = "user-003"
            });

        depositResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify balance updated on the read model
        var account = await GetAccountAsync(accountId);
        account.Balance.Should().Be(500m);

        // Verify event recorded in the audit trail
        var history = await GetTransactionHistoryAsync(accountId);
        history.Items.Should().Contain(e => e.EventType == "MoneyDepositedEvent");
    }

    [Fact]
    public async Task Withdraw_InsufficientFunds_Returns422WithDomainError()
    {
        var accountId = await CreateAccountAsync("user-004", "Charlie", "AUD");

        await _client.PostAsJsonAsync($"/api/accounts/{accountId}/deposit", new
        {
            amount = 100m,
            description = "Initial",
            initiatedByUserId = "user-004"
        });

        var response = await _client.PostAsJsonAsync(
            $"/api/accounts/{accountId}/withdraw", new
            {
                amount = 9999m,
                description = "Too much",
                initiatedByUserId = "user-004"
            });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Balance must be unchanged
        var account = await GetAccountAsync(accountId);
        account.Balance.Should().Be(100m);
    }

    [Fact]
    public async Task Transfer_ValidTransfer_BothAccountsUpdatedAndEventsRecorded()
    {
        var sourceId = await CreateAccountAsync("user-005", "Alice", "AUD");
        var destId = await CreateAccountAsync("user-006", "Bob", "AUD");

        await _client.PostAsJsonAsync($"/api/accounts/{sourceId}/deposit", new
        {
            amount = 1000m,
            description = "Initial",
            initiatedByUserId = "user-005"
        });

        var transferResponse = await _client.PostAsJsonAsync(
            $"/api/accounts/{sourceId}/transfer", new
            {
                destinationAccountId = destId,
                amount = 300m,
                description = "Rent payment",
                initiatedByUserId = "user-005"
            });

        transferResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var source = await GetAccountAsync(sourceId);
        var dest = await GetAccountAsync(destId);

        source.Balance.Should().Be(700m);
        dest.Balance.Should().Be(300m);

        // Both streams should have transfer events
        var sourceHistory = await GetTransactionHistoryAsync(sourceId);
        var destHistory = await GetTransactionHistoryAsync(destId);

        sourceHistory.Items.Should().Contain(e => e.EventType == "TransferInitiatedEvent");
        destHistory.Items.Should().Contain(e => e.EventType == "TransferReceivedEvent");
    }

    // ─── GET /api/accounts ────────────────────────────────────────────────────

    [Fact]
    public async Task ListAccounts_FilterByOwnerId_ReturnsOnlyOwnerAccounts()
    {
        var ownerId = $"owner-{Guid.NewGuid()}"; // unique to avoid cross-test pollution
        await CreateAccountAsync(ownerId, "Test Owner", "AUD");
        await CreateAccountAsync(ownerId, "Test Owner 2", "USD");

        var response = await _client.GetAsync($"/api/accounts?ownerId={ownerId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<AccountDto>>();

        result!.Items.Should().HaveCount(2);
        result.Items.Should().OnlyContain(a => a.OwnerId == ownerId);
        result.TotalCount.Should().Be(2);
    }

    // ─── GET /health ──────────────────────────────────────────────────────────

    [Fact]
    public async Task HealthCheck_WithHealthyDb_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Healthy");
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private async Task<Guid> CreateAccountAsync(string ownerId, string ownerName, string currency)
    {
        var response = await _client.PostAsJsonAsync("/api/accounts", new
        {
            ownerId,
            ownerName,
            currency
        });

        response.EnsureSuccessStatusCode();
        var account = await response.Content.ReadFromJsonAsync<AccountDto>();
        return account!.Id;
    }

    private async Task<AccountDto> GetAccountAsync(Guid accountId)
    {
        var response = await _client.GetAsync($"/api/accounts/{accountId}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountDto>())!;
    }

    private async Task<PagedResult<TransactionDto>> GetTransactionHistoryAsync(Guid accountId)
    {
        var response = await _client.GetAsync($"/api/accounts/{accountId}/transactions");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PagedResult<TransactionDto>>())!;
    }
}
