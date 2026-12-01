// <copyright file="ImportedTransactionRecord.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Infrastructure.Persistence;

internal sealed class ImportedTransactionRecord
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public DateOnly Date { get; set; }

    public decimal Amount { get; set; }

    public string Description { get; set; } = string.Empty;
}
