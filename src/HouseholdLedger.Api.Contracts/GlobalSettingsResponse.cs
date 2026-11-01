// <copyright file="GlobalSettingsResponse.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.Contracts;

/// <summary>Represents the authoritative global application settings.</summary>
/// <param name="DisplayCurrency">The supported ISO 4217 display-currency code.</param>
/// <param name="Theme">The supported workbench theme identifier.</param>
/// <param name="CurrencyConfirmed">Whether the owner confirmed the household ledger currency.</param>
public sealed record GlobalSettingsResponse(string DisplayCurrency, string Theme, bool CurrencyConfirmed);
