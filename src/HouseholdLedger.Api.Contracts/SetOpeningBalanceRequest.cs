// <copyright file="SetOpeningBalanceRequest.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.Contracts;

/// <summary>Requests a signed account opening balance.</summary>
/// <param name="Amount">The balance before recorded transactions.</param>
public sealed record SetOpeningBalanceRequest(decimal? Amount);
