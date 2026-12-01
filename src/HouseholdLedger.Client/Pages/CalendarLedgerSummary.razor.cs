// <copyright file="CalendarLedgerSummary.razor.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Pages;

using HouseholdLedger.Client.Formatting;
using Microsoft.AspNetCore.Components;

/// <summary>Shows one day's ledger net and combined balance.</summary>
public partial class CalendarLedgerSummary : ComponentBase
{
    /// <summary>Gets or sets the accessible summary identifier.</summary>
    [Parameter]
    [EditorRequired]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the signed daily total.</summary>
    [Parameter]
    public decimal DailyTotal { get; set; }

    /// <summary>Gets or sets the balance, when all opening balances are known.</summary>
    [Parameter]
    public decimal? Balance { get; set; }

    /// <summary>Gets or sets the display currency.</summary>
    [Parameter]
    [EditorRequired]
    public string CurrencyCode { get; set; } = MoneyFormatter.DefaultCurrencyCode;
}
