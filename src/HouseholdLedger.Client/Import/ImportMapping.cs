// <copyright file="ImportMapping.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Import;

/// <summary>Suggested CSV column mapping and formats.</summary>
/// <param name="DateColumn">The date column, or -1.</param>
/// <param name="DescriptionColumn">The description column, or -1.</param>
/// <param name="AmountColumn">The amount column, or -1.</param>
/// <param name="TypeColumn">The debit/credit type column, or -1.</param>
/// <param name="DebitColumn">The debit column, or -1.</param>
/// <param name="CreditColumn">The credit column, or -1.</param>
/// <param name="AmountMode">The amount layout: signed, split or type.</param>
/// <param name="DateFormat">The best matching date format, or null when none matched.</param>
/// <param name="NumberCulture">The number culture name.</param>
public sealed record ImportMapping(
    int DateColumn,
    int DescriptionColumn,
    int AmountColumn,
    int TypeColumn,
    int DebitColumn,
    int CreditColumn,
    string AmountMode,
    string? DateFormat,
    string NumberCulture);
