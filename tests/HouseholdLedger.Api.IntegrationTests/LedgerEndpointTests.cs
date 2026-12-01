// <copyright file="LedgerEndpointTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using HouseholdLedger.Api.Contracts;
using HouseholdLedger.Application.Accounts;
using HouseholdLedger.Application.Transactions;
using HouseholdLedger.Domain.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>Verifies combined ledger transport and import validation.</summary>
public sealed class LedgerEndpointTests
{
    /// <summary>A valid import is persisted; invalid batches are rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Fact]
    public async Task ImportsAndListsTransactions()
    {
        var account = new Account(Guid.NewGuid(), "Checking");
        var repository = new LedgerStub(account);
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                ApiTestClient.ConfigureConfirmedCurrency(services);
                services.AddSingleton(new LedgerService(repository, new AccountStub(account)));
            }));
        using var client = ApiTestClient.Create(factory);
        var token = TestContext.Current.CancellationToken;
        var valid = new ImportTransactionsRequest(account.Id, [
            new ImportTransactionRequest(Guid.NewGuid(), new DateOnly(2026, 1, 2), -12.50m, "Shop"),
            new ImportTransactionRequest(Guid.NewGuid(), new DateOnly(2026, 1, 3), 0m, "Zero amount")]);

        using var imported = await client.PostAsJsonAsync("/api/v1/ledger/imports", valid, token);
        var list = await client.GetFromJsonAsync<LedgerEntryResponse[]>("/api/v1/ledger", token);
        using var invalid = await client.PostAsJsonAsync(
            "/api/v1/ledger/imports",
            new ImportTransactionsRequest(account.Id, [new ImportTransactionRequest(Guid.NewGuid(), new DateOnly(2026, 1, 2), 1.001m, "Bad")]),
            token);

        Assert.True(imported.IsSuccessStatusCode, await imported.Content.ReadAsStringAsync(token));
        Assert.Contains(list!, item => item.Amount == -12.50m);
        Assert.Contains(list!, item => item.Amount == 0m);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(2, repository.Items.Count);
    }

    private sealed class LedgerStub(Account account) : ILedgerRepository
    {
        public List<LedgerEntry> Items { get; } = [];

        public Task<IReadOnlyList<LedgerEntry>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LedgerEntry>>(this.Items.ToArray());

        public Task AddAsync(Guid accountId, IReadOnlyList<ImportEntry> entries, CancellationToken cancellationToken)
        {
            this.Items.AddRange(entries.Select(item => new LedgerEntry(item.Id, accountId, account.Name, item.Date, item.Amount, item.Description, "Import")));
            return Task.CompletedTask;
        }
    }

    private sealed class AccountStub(Account account) : IAccountRepository
    {
        public Task<bool> SetOpeningBalanceAsync(Account account, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Account?> FindAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult(accountId == account.Id ? account : null);

        public Task<bool> TryAddAsync(Account accountToAdd, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Account>> ListAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
