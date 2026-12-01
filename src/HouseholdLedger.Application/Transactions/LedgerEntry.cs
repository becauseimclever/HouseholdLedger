// <copyright file="LedgerEntry.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Application.Transactions;

/// <summary>A transaction or an existing recorded income allocation.</summary>
public sealed record LedgerEntry(
    Guid Id,
    Guid AccountId,
    string AccountName,
    DateOnly Date,
    decimal Amount,
    string Description,
    string Source);
