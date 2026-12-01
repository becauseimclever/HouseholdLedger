// <copyright file="CalendarLedgerApiClient.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Api;

using System.Net.Http.Json;
using System.Text.Json;
using HouseholdLedger.Api.Contracts;

/// <summary>Loads the account and ledger data used by the calendar.</summary>
public sealed class CalendarLedgerApiClient(HttpClient httpClient)
{
    /// <summary>Loads accounts and ledger entries.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The account catalog and combined ledger.</returns>
    public async Task<(AccountResponse[] Accounts, LedgerEntryResponse[] Entries)> LoadAsync(CancellationToken cancellationToken)
    {
        var accounts = await httpClient.GetFromJsonAsync<AccountResponse[]>("api/v1/accounts", cancellationToken)
            ?? throw new JsonException("The account response was empty.");
        var entries = await httpClient.GetFromJsonAsync<LedgerEntryResponse[]>("api/v1/ledger", cancellationToken)
            ?? throw new JsonException("The ledger response was empty.");
        return (accounts, entries);
    }
}
