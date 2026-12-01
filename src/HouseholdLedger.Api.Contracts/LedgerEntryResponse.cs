// <copyright file="LedgerEntryResponse.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.Contracts;

/// <summary>One entry in the combined transaction view.</summary>
public sealed record LedgerEntryResponse(Guid Id, Guid AccountId, string AccountName, DateOnly Date, decimal Amount, string Description, string Source);
