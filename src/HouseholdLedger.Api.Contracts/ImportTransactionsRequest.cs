// <copyright file="ImportTransactionsRequest.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.Contracts;

/// <summary>Reviewed transactions for one account.</summary>
public sealed record ImportTransactionsRequest(Guid AccountId, IReadOnlyList<ImportTransactionRequest> Transactions);
