// <copyright file="ImportTransactionRequest.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.Contracts;

/// <summary>One reviewed bank transaction with a stable import identifier.</summary>
public sealed record ImportTransactionRequest(Guid Id, DateOnly Date, decimal Amount, string Description);
