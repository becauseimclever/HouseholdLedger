// <copyright file="LedgerService.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Application.Transactions;

using HouseholdLedger.Application.Accounts;
using HouseholdLedger.Domain.Transactions;

/// <summary>Reads the ledger and validates reviewed bank transactions.</summary>
public sealed class LedgerService(ILedgerRepository repository, IAccountRepository accounts)
{
    /// <summary>Lists all ledger entries.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The recorded entries.</returns>
    public Task<IReadOnlyList<LedgerEntry>> ListAsync(CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);

    /// <summary>Imports the selected rows into an existing account.</summary>
    /// <param name="accountId">The target account.</param>
    /// <param name="entries">The reviewed entries.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task ImportAsync(Guid accountId, IReadOnlyList<ImportEntry> entries, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (accountId == Guid.Empty || await accounts.FindAsync(accountId, cancellationToken) is null)
        {
            throw new ArgumentException("Choose an existing account.", nameof(accountId));
        }

        if (entries.Count is 0 or > 10000
            || entries.Any(entry => entry is null
                || entry.Id == Guid.Empty
                || entry.Amount == 0
                || entry.Amount < -ExpenseTransaction.MaximumAmount
                || entry.Amount > ExpenseTransaction.MaximumAmount
                || decimal.Round(entry.Amount, 2) != entry.Amount
                || string.IsNullOrWhiteSpace(entry.Description)
                || entry.Description.Length > 200)
            || entries.Select(entry => entry.Id).Distinct().Count() != entries.Count)
        {
            throw new ArgumentException("Import rows must have a unique identifier, date, description and nonzero amount with at most two decimal places.", nameof(entries));
        }

        await repository.AddAsync(accountId, entries, cancellationToken);
    }
}
