// <copyright file="LedgerRepositoryTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Infrastructure.IntegrationTests;

using HouseholdLedger.Application.Transactions;
using HouseholdLedger.Domain.Accounts;
using HouseholdLedger.Domain.Income;
using HouseholdLedger.Domain.Transactions;
using HouseholdLedger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

/// <summary>Verifies the combined ledger against a disposable PostgreSQL database.</summary>
[Collection(PostgreSqlConnectivityTests.PostgreSqlCollectionDefinition.Name)]
public sealed class LedgerRepositoryTests
{
    /// <summary>Imports persist and existing expenses and income allocations remain visible.</summary>
    /// <returns>A task representing the test.</returns>
    [Fact]
    public async Task CombinesImportedAndExistingEntries()
    {
        var supplied = Environment.GetEnvironmentVariable("HOUSEHOLDLEDGER_TEST_POSTGRES_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(supplied))
        {
            Assert.Skip("Supply a PostgreSQL test connection with permission to create a disposable database.");
        }

        var databaseName = $"ledger_import_test_{Guid.NewGuid():N}";
        var builder = new NpgsqlConnectionStringBuilder(supplied) { Database = databaseName, Pooling = false };
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var admin = new NpgsqlConnection(supplied);
        await admin.OpenAsync(cancellationToken);
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin))
        {
            await create.ExecuteNonQueryAsync(cancellationToken);
        }

        try
        {
            var options = new DbContextOptionsBuilder<HouseholdLedgerDbContext>().UseNpgsql(builder.ConnectionString).Options;
            var account = new Account(Guid.NewGuid(), "Checking");
            var date = new DateOnly(2026, 1, 2);
            await using (var setup = new HouseholdLedgerDbContext(options))
            {
                await setup.Database.MigrateAsync(cancellationToken);
                Assert.False(setup.Database.HasPendingModelChanges());
                setup.Accounts.Add(account);
                await setup.SaveChangesAsync(cancellationToken);
                await new ExpenseTransactionRepository(setup).AddAsync(
                    new ExpenseTransaction(Guid.NewGuid(), account.Id, date, 5m, ExpenseClassification.Necessities, description: "Shop"),
                    cancellationToken);
                await new IncomeScheduleRepository(setup).AddReceiptAsync(
                    new IncomeReceipt(Guid.NewGuid(), null, date, 10m, [new IncomeAccountAllocation(account.Id, 10m)]),
                    cancellationToken);
                await new LedgerRepository(setup).AddAsync(
                    account.Id,
                    [new ImportEntry(Guid.NewGuid(), date, -7m, "Bank"), new ImportEntry(Guid.NewGuid(), date, 0m, "Zero amount")],
                    cancellationToken);
            }

            await using var verification = new HouseholdLedgerDbContext(options);
            var entries = await new LedgerRepository(verification).ListAsync(cancellationToken);
            Assert.Equal(4, entries.Count);
            Assert.Contains(entries, item => item.Source == "Import" && item.Amount == -7m && item.Description == "Bank");
            Assert.Contains(entries, item => item.Source == "Import" && item.Amount == 0m && item.Description == "Zero amount");
            Assert.Contains(entries, item => item.Source == "Expense" && item.Amount == -5m && item.Description == "Shop");
            Assert.Contains(entries, item => item.Source == "Income receipt allocation" && item.Amount == 10m);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{databaseName}\"", admin);
            await drop.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }
}
