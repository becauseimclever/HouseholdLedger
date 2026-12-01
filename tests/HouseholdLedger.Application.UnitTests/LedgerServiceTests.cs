// <copyright file="LedgerServiceTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Application.UnitTests;

using HouseholdLedger.Application.Accounts;
using HouseholdLedger.Application.Transactions;
using HouseholdLedger.Domain.Accounts;
using Xunit;

/// <summary>Verifies import validation before persistence.</summary>
public sealed class LedgerServiceTests
{
    /// <summary>Valid signed rows are saved together without changing their amounts.</summary>
    /// <returns>A task representing the test.</returns>
    [Fact]
    public async Task ImportsSignedRowsTogether()
    {
        var account = new Account(Guid.NewGuid(), "Checking");
        var repository = new LedgerStub();
        var service = new LedgerService(repository, new AccountStub(account));
        ImportEntry[] rows =
        [
            new(Guid.NewGuid(), new DateOnly(2026, 1, 1), -5.25m, "Shop"),
            new(Guid.NewGuid(), new DateOnly(2026, 1, 2), 20m, "Deposit"),
            new(Guid.NewGuid(), new DateOnly(2026, 1, 3), 0m, "Zero amount"),
        ];

        await service.ImportAsync(account.Id, rows, TestContext.Current.CancellationToken);

        Assert.Equal(rows, repository.Saved);
    }

    /// <summary>An invalid row rejects the entire batch.</summary>
    /// <param name="amount">The invalid amount.</param>
    /// <returns>A task representing the test.</returns>
    [Theory]
    [InlineData(1.001)]
    public async Task RejectsInvalidBatch(decimal amount)
    {
        var account = new Account(Guid.NewGuid(), "Checking");
        var repository = new LedgerStub();
        var service = new LedgerService(repository, new AccountStub(account));
        ImportEntry[] rows = [new(Guid.NewGuid(), new DateOnly(2026, 1, 1), amount, "Shop")];

        await Assert.ThrowsAsync<ArgumentException>(() => service.ImportAsync(account.Id, rows, TestContext.Current.CancellationToken));
        Assert.Empty(repository.Saved);
    }

    private sealed class LedgerStub : ILedgerRepository
    {
        public IReadOnlyList<ImportEntry> Saved { get; private set; } = [];

        public Task<IReadOnlyList<LedgerEntry>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LedgerEntry>>([]);

        public Task AddAsync(Guid accountId, IReadOnlyList<ImportEntry> entries, CancellationToken cancellationToken)
        {
            this.Saved = entries;
            return Task.CompletedTask;
        }
    }

    private sealed class AccountStub(Account account) : IAccountRepository
    {
        public Task<bool> SetOpeningBalanceAsync(Account account, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Account?> FindAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult(account.Id == accountId ? account : null);

        public Task<bool> TryAddAsync(Account accountToAdd, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Account>> ListAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
