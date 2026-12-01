// <copyright file="LedgerRepository.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Infrastructure.Persistence;

using HouseholdLedger.Application.Transactions;
using Microsoft.EntityFrameworkCore;

/// <summary>Combines existing records with imported bank transactions.</summary>
public sealed class LedgerRepository(HouseholdLedgerDbContext dbContext) : ILedgerRepository
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<LedgerEntry>> ListAsync(CancellationToken cancellationToken)
    {
        var imports = await dbContext.ImportedTransactions.AsNoTracking()
            .Join(
                dbContext.Accounts,
                item => item.AccountId,
                account => account.Id,
                (item, account) => new LedgerEntry(item.Id, account.Id, account.Name, item.Date, item.Amount, item.Description, "Import"))
            .ToArrayAsync(cancellationToken);
        var expenses = await dbContext.ExpenseTransactions.AsNoTracking()
            .Join(
                dbContext.Accounts,
                item => item.AccountId,
                account => account.Id,
                (item, account) => new LedgerEntry(item.Id, account.Id, account.Name, item.Date, -item.Amount, item.Description ?? string.Empty, "Expense"))
            .ToArrayAsync(cancellationToken);
        var receipts = await dbContext.IncomeReceiptRecords.AsNoTracking()
            .SelectMany(receipt => receipt.Allocations, (receipt, allocation) => new { receipt.Id, receipt.PayDate, allocation.AccountId, allocation.Amount })
            .Join(
                dbContext.Accounts,
                item => item.AccountId,
                account => account.Id,
                (item, account) => new LedgerEntry(item.Id, account.Id, account.Name, item.PayDate, item.Amount, "Income receipt", "Income receipt allocation"))
            .ToArrayAsync(cancellationToken);
        return imports.Concat(expenses).Concat(receipts)
            .OrderByDescending(item => item.Date)
            .ThenBy(item => item.AccountName, StringComparer.Ordinal)
            .ThenBy(item => item.Id)
            .ToArray();
    }

    /// <inheritdoc/>
    public async Task AddAsync(Guid accountId, IReadOnlyList<ImportEntry> entries, CancellationToken cancellationToken)
    {
        dbContext.ImportedTransactions.AddRange(entries.Select(entry => new ImportedTransactionRecord
        {
            Id = entry.Id,
            AccountId = accountId,
            Date = entry.Date,
            Amount = entry.Amount,
            Description = entry.Description.Trim(),
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
