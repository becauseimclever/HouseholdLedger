// <copyright file="ImportEntry.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Application.Transactions;

/// <summary>A reviewed transaction to import into an account.</summary>
public sealed record ImportEntry(Guid Id, DateOnly Date, decimal Amount, string Description);
