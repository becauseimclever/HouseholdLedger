// <copyright file="ILedgerRepository.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Application.Transactions;

/// <summary>Reads the combined ledger and saves reviewed imports.</summary>
public interface ILedgerRepository
{
    /// <summary>Lists all recorded entries.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The ledger entries.</returns>
    Task<IReadOnlyList<LedgerEntry>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Saves all rows atomically.</summary>
    /// <param name="accountId">The target account.</param>
    /// <param name="entries">The reviewed entries.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    Task AddAsync(Guid accountId, IReadOnlyList<ImportEntry> entries, CancellationToken cancellationToken);
}
