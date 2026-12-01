// <copyright file="AccountsPageTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.ComponentTests;

using System.Net;
using System.Net.Http.Json;
using Bunit;
using HouseholdLedger.Api.Contracts;
using HouseholdLedger.Client.Api;
using HouseholdLedger.Client.Pages;
using HouseholdLedger.Client.State;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>Verifies the account-management page.</summary>
public sealed class AccountsPageTests
{
    /// <summary>Verifies an empty backend catalog renders only the creation card.</summary>
    [Fact]
    public void EmptyCatalogRendersTruthfulStateAndCreationCard()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient(Array.Empty<AccountResponse>()));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new StubAccountTransactionsApiClient());

        var component = context.Render<AccountsPage>();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal("No accounts yet.", component.Find(".accounts-load-state").TextContent),
            () => Assert.Empty(component.FindAll("article.account-card")),
            () => Assert.Single(component.FindAll(".new-account-card")),
            () => Assert.Equal("Name", component.Find("label[for='account-name']").TextContent),
            () => Assert.Equal("submit", component.Find("button").GetAttribute("type"))));
    }

    /// <summary>Verifies persisted accounts remain in backend order and use native detail links.</summary>
    [Fact]
    public void PopulatedCatalogRendersAccountCardsInBackendOrder()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var accounts = new AccountResponse[]
        {
            new(Guid.Parse("10000000-0000-0000-0000-000000000002"), "Cash Wallet"),
            new(Guid.Parse("10000000-0000-0000-0000-000000000001"), "Household Checking"),
        };
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient(accounts));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new StubAccountTransactionsApiClient());

        var component = context.Render<AccountsPage>();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal(2, component.FindAll("article.account-card").Count),
            () => Assert.Equal("Cash Wallet", component.FindAll("article.account-card h2")[0].TextContent),
            () => Assert.Equal("Household Checking", component.FindAll("article.account-card h2")[1].TextContent),
            () => Assert.Equal("/accounts/10000000-0000-0000-0000-000000000002", component.FindAll("article.account-card a")[0].GetAttribute("href")),
            () => Assert.Equal("/accounts/10000000-0000-0000-0000-000000000001", component.FindAll("article.account-card a")[1].GetAttribute("href"))));
    }

    /// <summary>Verifies blank names fail locally without an API mutation.</summary>
    [Fact]
    public void BlankNameShowsAccessibleFieldErrorWithoutCallingApi()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var apiClient = new StubAccountsApiClient(Array.Empty<AccountResponse>());
        context.Services.AddSingleton<IAccountsApiClient>(apiClient);
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new StubAccountTransactionsApiClient());
        var component = context.Render<AccountsPage>();
        component.WaitForElement("form");

        component.Find("#account-name").Input("   ");
        component.Find("form").Submit();

        Assert.Multiple(
            () => Assert.Equal("true", component.Find("#account-name").GetAttribute("aria-invalid")),
            () => Assert.Equal("account-name-error", component.Find("#account-name").GetAttribute("aria-describedby")),
            () => Assert.Contains("Enter an account name", component.Find("#account-name-error").TextContent, StringComparison.Ordinal),
            () => Assert.Equal(0, apiClient.CreateCalls));
    }

    /// <summary>Verifies successful creation rereads backend state before announcing success.</summary>
    [Fact]
    public void ValidCreationUsesTrimmedNameAndRendersAuthoritativeReread()
    {
        using var context = new BunitContext();
        var accountCatalogState = new AccountCatalogState();
        context.Services.AddSingleton(accountCatalogState);
        var catalogChanges = 0;
        accountCatalogState.Changed += () => catalogChanges++;
        var created = new AccountResponse(
            Guid.Parse("10000000-0000-0000-0000-000000000001"),
            "Household Checking");
        var apiClient = new StubAccountsApiClient(Array.Empty<AccountResponse>(), [created]);
        context.Services.AddSingleton<IAccountsApiClient>(apiClient);
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new StubAccountTransactionsApiClient());
        var component = context.Render<AccountsPage>();
        component.WaitForElement("form");

        component.Find("#account-name").Input("  Household Checking  ");
        component.Find("form").Submit();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal(1, apiClient.CreateCalls),
            () => Assert.Equal(2, apiClient.ListCalls),
            () => Assert.Equal("Household Checking", apiClient.LastRequest!.Name),
            () => Assert.Equal("Household Checking", component.Find("article.account-card h2").TextContent),
            () => Assert.Equal(string.Empty, component.Find("#account-name").GetAttribute("value")),
            () => Assert.Equal("Account created.", component.Find(".success-state").TextContent),
            () => Assert.Equal(1, catalogChanges)));
    }

    /// <summary>Verifies route selection and accessible transaction table content.</summary>
    [Fact]
    public void SelectedAccountShowsFocusedCardAndClearlyNamedExpenseHistory()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.Parse("10000000-0000-0000-0000-000000000001"), "Household Checking");
        var history = new AccountTransactionHistoryResponse(
            account,
            [
                new(Guid.NewGuid(), account.Id, account.Name, new DateOnly(2026, 9, 30), 40m, "Unexpected", "Urgent car repair"),
                new(Guid.NewGuid(), account.Id, account.Name, new DateOnly(2026, 9, 3), 6.50m, "Optional"),
            ]);
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new StubAccountTransactionsApiClient(history));

        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal("page", component.Find("article.account-card a").GetAttribute("aria-current")),
            () => Assert.Equal("Selected", component.Find(".selected-account-marker").TextContent),
            () => Assert.Equal("Expense history", component.Find("#account-history-heading").TextContent),
            () => Assert.Contains("not an account balance", component.Find(".account-history").TextContent, StringComparison.Ordinal),
            () => Assert.Equal(2, component.FindAll("tbody tr").Count),
            () => Assert.Equal("Sep 30, 2026", component.FindAll("tbody tr")[0].Children[0].TextContent),
            () => Assert.Equal("$40.00", component.FindAll("tbody tr")[0].Children[1].TextContent),
            () => Assert.Equal("Unexpected", component.FindAll("tbody tr")[0].Children[2].TextContent),
            () => Assert.Equal("Urgent car repair", component.FindAll("tbody tr")[0].Children[3].TextContent),
            () => Assert.Equal($"Expense history for {account.Name}", component.Find("caption").TextContent),
            () => Assert.Single(component.FindAll(".account-card:not(.new-account-card)"))));
    }

    /// <summary>Shows imported and income entries only for the selected account without duplicating expenses.</summary>
    [Fact]
    public void SelectedAccountShowsItsImportedTransactionsAndIncome()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Checking");
        var otherAccount = new AccountResponse(Guid.NewGuid(), "Savings");
        var date = new DateOnly(2026, 11, 1);
        LedgerEntryResponse[] entries =
        [
            new(Guid.NewGuid(), account.Id, account.Name, date, -12.50m, "Imported purchase", "Import"),
            new(Guid.NewGuid(), account.Id, account.Name, date, 20m, "Income receipt", "Income receipt allocation"),
            new(Guid.NewGuid(), account.Id, account.Name, date, -5m, "Recorded expense", "Expense"),
            new(Guid.NewGuid(), otherAccount.Id, otherAccount.Name, date, -10m, "Other account", "Import"),
        ];
        using var handler = new AccountLedgerHandler(account, new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(entries) });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account, otherAccount]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new AccountTransactionsApiClient(http));

        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));

        component.WaitForAssertion(() =>
        {
            var rows = component.FindAll(".additional-transactions tbody tr");
            Assert.Equal(2, rows.Count);
            Assert.Contains("Imported purchase", rows[0].TextContent, StringComparison.Ordinal);
            Assert.Contains("-$12.50", rows[0].TextContent, StringComparison.Ordinal);
            Assert.Contains("Income receipt", rows[1].TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("Other account", component.Find(".additional-transactions").TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("Recorded expense", component.Find(".additional-transactions").TextContent, StringComparison.Ordinal);
        });
    }

    /// <summary>A ledger failure is visible and retryable without hiding the expense history.</summary>
    [Fact]
    public void LedgerFailureCanBeRetried()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Checking");
        LedgerEntryResponse[] entries =
        [
            new(Guid.NewGuid(), account.Id, account.Name, new DateOnly(2026, 11, 1), -5m, "Imported purchase", "Import"),
        ];
        using var handler = new AccountLedgerHandler(
            account,
            new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(entries) });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new AccountTransactionsApiClient(http));

        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));

        component.WaitForAssertion(() => Assert.Contains("could not be loaded", component.Find(".additional-transactions [role=alert]").TextContent, StringComparison.Ordinal));
        Assert.Equal("Expense history", component.Find("#account-history-heading").TextContent);
        component.Find(".additional-transactions button").Click();
        component.WaitForAssertion(() => Assert.Contains("Imported purchase", component.Find(".additional-transactions tbody").TextContent, StringComparison.Ordinal));
    }

    /// <summary>Opening balances require valid input and are saved for the selected account.</summary>
    [Fact]
    public void SavesSelectedAccountsOpeningBalance()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Checking");
        var api = new StubAccountsApiClient([account]) { OpeningBalanceResult = account with { OpeningBalance = -12.34m } };
        context.Services.AddSingleton<IAccountsApiClient>(api);
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new StubAccountTransactionsApiClient(new AccountTransactionHistoryResponse(account, [])));
        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));
        component.WaitForElement("#opening-balance");

        component.Find("#opening-balance").Input("1.234");
        component.Find("#opening-balance").Closest("form")!.Submit();
        Assert.Equal("true", component.Find("#opening-balance").GetAttribute("aria-invalid"));
        Assert.Equal(0, api.OpeningBalanceCalls);

        component.Find("#opening-balance").Input("-12.34");
        component.Find("#opening-balance").Closest("form")!.Submit();
        component.WaitForAssertion(() =>
        {
            Assert.Equal(1, api.OpeningBalanceCalls);
            Assert.Equal(account.Id, api.LastOpeningAccountId);
            Assert.Equal(-12.34m, api.LastOpeningAmount);
            Assert.Contains("Opening balance saved", component.Markup, StringComparison.Ordinal);
        });
    }

    /// <summary>Verifies an existing history view responds to the shared display-currency state.</summary>
    /// <returns>A task representing the test.</returns>
    [Fact]
    public async Task CurrencyConfirmationRerendersVisibleHistoryAndFilterLabels()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Household Checking");
        var history = new AccountTransactionHistoryResponse(
            account,
            [new(Guid.NewGuid(), account.Id, account.Name, new DateOnly(2026, 9, 3), 82.45m, "Optional")]);
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(new StubAccountTransactionsApiClient(history));
        using var currencyState = new GlobalSettingsState(new StubGlobalSettingsApiClient());

        var component = context.Render<CascadingValue<GlobalSettingsState>>(parameters => parameters
            .Add(value => value.Value, currencyState)
            .AddChildContent<AccountsPage>(childParameters => childParameters.Add(page => page.AccountId, account.Id)));

        component.WaitForAssertion(() => Assert.Equal("$82.45", component.Find("tbody tr").Children[1].TextContent));
        await currencyState.ConfirmCurrencyAsync("EUR", CancellationToken.None);

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal("82,45 €", component.Find("tbody tr").Children[1].TextContent),
            () => Assert.Equal("Minimum amount (EUR)", component.Find("label[for='filter-minimum-amount']").TextContent),
            () => Assert.Equal("Maximum amount (EUR)", component.Find("label[for='filter-maximum-amount']").TextContent)));
    }

    /// <summary>Verifies empty, missing, and retryable unavailable states remain distinct.</summary>
    [Fact]
    public void AccountHistoryRendersDistinctHonestStatesAndRetries()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Rainy Day Savings");
        var historyClient = new StubAccountTransactionsApiClient(
            new HttpRequestException("Unavailable"),
            new AccountTransactionHistoryResponse(account, []),
            null);
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(historyClient);
        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));

        component.WaitForElement(".history-state button").Click();
        component.WaitForAssertion(() => Assert.Equal(
            "No expenses recorded for this account.",
            component.Find(".account-history .history-state").TextContent));

        component.Render(parameters => parameters.Add(page => page.AccountId, Guid.NewGuid()));

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal("Account not found", component.Find("#account-history-heading").TextContent),
            () => Assert.Empty(component.FindAll("tbody tr")),
            () => Assert.Equal(3, historyClient.GetCalls)));
    }

    /// <summary>Verifies an obsolete response cannot replace the latest route selection.</summary>
    /// <returns>A task representing the test.</returns>
    [Fact]
    public async Task RouteChangeRejectsStaleAccountHistoryResponse()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var first = new AccountResponse(Guid.NewGuid(), "Household Checking");
        var second = new AccountResponse(Guid.NewGuid(), "Cash Wallet");
        var historyClient = new DeferredAccountTransactionsApiClient();
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([first, second]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(historyClient);
        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, first.Id));
        component.WaitForAssertion(() => Assert.Single(historyClient.Requests));

        component.Render(parameters => parameters.Add(page => page.AccountId, second.Id));
        component.WaitForAssertion(() => Assert.Equal(2, historyClient.Requests.Count));
        historyClient.Requests[1].Completion.SetResult(new AccountTransactionHistoryResponse(second, []));
        await component.InvokeAsync(() => Task.CompletedTask);
        component.WaitForAssertion(() => Assert.Equal("Expense history", component.Find("#account-history-heading").TextContent));

        historyClient.Requests[0].Completion.SetResult(new AccountTransactionHistoryResponse(first, []));
        await component.InvokeAsync(() => Task.CompletedTask);

        component.WaitForAssertion(() => Assert.Equal("Expense history", component.Find("#account-history-heading").TextContent));
    }

    /// <summary>A late ledger response must not appear under a different selected account.</summary>
    /// <returns>A task representing the test.</returns>
    [Fact]
    public async Task RouteChangeRejectsStaleLedgerResponse()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var first = new AccountResponse(Guid.NewGuid(), "First");
        var second = new AccountResponse(Guid.NewGuid(), "Second");
        var historyClient = new DeferredLedgerClient(first, second);
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([first, second]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(historyClient);
        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, first.Id));
        component.WaitForAssertion(() => Assert.Single(historyClient.Requests));

        component.Render(parameters => parameters.Add(page => page.AccountId, second.Id));
        component.WaitForAssertion(() => Assert.Equal(2, historyClient.Requests.Count));
        var date = new DateOnly(2026, 11, 1);
        historyClient.Requests[1].SetResult([new LedgerEntryResponse(Guid.NewGuid(), second.Id, second.Name, date, -2m, "Second purchase", "Import")]);
        component.WaitForAssertion(() => Assert.Contains("Second purchase", component.Find(".additional-transactions").TextContent, StringComparison.Ordinal));

        historyClient.Requests[0].SetResult([new LedgerEntryResponse(Guid.NewGuid(), first.Id, first.Name, date, -1m, "First purchase", "Import")]);
        await component.InvokeAsync(() => Task.CompletedTask);
        component.WaitForAssertion(() =>
        {
            Assert.Contains("Second purchase", component.Find(".additional-transactions").TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("First purchase", component.Find(".additional-transactions").TextContent, StringComparison.Ordinal);
        });
    }

    /// <summary>Verifies URL criteria restore the form, reach the API, and report a filtered result count.</summary>
    [Fact]
    public void QueryCriteriaRestoreFilterFormAndResults()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Household Checking");
        var historyClient = new StubAccountTransactionsApiClient(new AccountTransactionHistoryResponse(
            account,
            [new(Guid.NewGuid(), account.Id, account.Name, new DateOnly(2026, 9, 3), 14m, "Culture")]));
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(historyClient);
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(
            $"/accounts/{account.Id}?from=2026-09-01&classification=Culture&search=%20%2014%20%20");
        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal("2026-09-01", component.Find("#filter-from").GetAttribute("value")),
            () => Assert.Equal("Culture", component.Find("#filter-classification").GetAttribute("value")),
            () => Assert.Equal("  14  ", component.Find("#filter-search").GetAttribute("value")),
            () => Assert.Equal("1 transaction", component.Find(".result-count").TextContent),
            () => Assert.Equal(new DateOnly(2026, 9, 1), historyClient.LastFilters!.From),
            () => Assert.Equal("14", historyClient.LastFilters!.Search)));
    }

    /// <summary>Verifies Apply normalizes the address and Clear restores complete history.</summary>
    [Fact]
    public void ApplyAndClearSynchronizeUrlAndRequests()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Household Checking");
        var historyClient = new StubAccountTransactionsApiClient(
            new AccountTransactionHistoryResponse(account, []),
            new AccountTransactionHistoryResponse(account, []),
            new AccountTransactionHistoryResponse(account, []));
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(historyClient);
        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));
        component.WaitForElement(".transaction-filters");

        component.Find("#filter-from").Change("2026-09-01");
        component.Find("#filter-minimum-amount").Change("5.00");
        component.Find("#filter-search").Input("  culture  ");
        component.Find(".transaction-filters").Submit();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Contains("from=2026-09-01", context.Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal),
            () => Assert.Contains("minimumAmount=5.00", context.Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal),
            () => Assert.Contains("search=culture", context.Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal),
            () => Assert.Equal(5m, historyClient.LastFilters!.MinimumAmount),
            () => Assert.Equal("culture", historyClient.LastFilters!.Search),
            () => Assert.Equal("No expenses match these filters.", component.Find(".history-state").TextContent)));

        component.Find(".secondary-action").Click();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.DoesNotContain('?', context.Services.GetRequiredService<NavigationManager>().Uri),
            () => Assert.Null(historyClient.LastFilters!.MinimumAmount),
            () => Assert.Null(historyClient.LastFilters!.Search),
            () => Assert.Equal("No expenses recorded for this account.", component.Find(".history-state").TextContent)));
    }

    /// <summary>Verifies an invalid range remains distinct and does not issue an unbounded request.</summary>
    [Fact]
    public void InvalidFilterRangeShowsErrorWithoutRequest()
    {
        using var context = new BunitContext();
        context.Services.AddScoped<AccountCatalogState>();
        var account = new AccountResponse(Guid.NewGuid(), "Household Checking");
        var historyClient = new StubAccountTransactionsApiClient(new AccountTransactionHistoryResponse(account, []));
        context.Services.AddSingleton<IAccountsApiClient>(new StubAccountsApiClient([account]));
        context.Services.AddSingleton<IAccountTransactionsApiClient>(historyClient);
        var component = context.Render<AccountsPage>(parameters => parameters.Add(page => page.AccountId, account.Id));
        component.WaitForElement(".transaction-filters");

        component.Find("#filter-minimum-amount").Change("20");
        component.Find("#filter-maximum-amount").Change("10");
        component.Find(".transaction-filters").Submit();

        Assert.Multiple(
            () => Assert.Equal("Minimum amount must not exceed Maximum amount.", component.Find("#transaction-filter-error").TextContent),
            () => Assert.Equal("alert", component.Find("#transaction-filter-error").GetAttribute("role")),
            () => Assert.Equal(1, historyClient.GetCalls));
    }

    private sealed class StubAccountsApiClient(params IReadOnlyList<AccountResponse>[] responses) : IAccountsApiClient
    {
        private readonly Queue<IReadOnlyList<AccountResponse>> responses = new(responses);

        public int CreateCalls { get; private set; }

        public int ListCalls { get; private set; }

        public CreateAccountRequest? LastRequest { get; private set; }

        public AccountResponse? OpeningBalanceResult { get; init; }

        public int OpeningBalanceCalls { get; private set; }

        public Guid LastOpeningAccountId { get; private set; }

        public decimal LastOpeningAmount { get; private set; }

        public Task<AccountResponse?> SetOpeningBalanceAsync(Guid accountId, decimal amount, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            this.OpeningBalanceCalls++;
            this.LastOpeningAccountId = accountId;
            this.LastOpeningAmount = amount;
            return Task.FromResult(this.OpeningBalanceResult);
        }

        public Task<AccountCreationResult> CreateAsync(
            CreateAccountRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            this.CreateCalls++;
            this.LastRequest = request;
            return Task.FromResult(AccountCreationResult.Success);
        }

        public Task<IReadOnlyList<AccountResponse>> ListAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            this.ListCalls++;
            return Task.FromResult(this.responses.Dequeue());
        }
    }

    private sealed class StubAccountTransactionsApiClient(params object?[] responses) : IAccountTransactionsApiClient
    {
        private readonly Queue<object?> responses = new(responses);

        public int GetCalls { get; private set; }

        public AccountTransactionFilterRequest? LastFilters { get; private set; }

        public Task<IReadOnlyList<LedgerEntryResponse>> ListLedgerEntriesAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LedgerEntryResponse>>([]);

        public Task<AccountTransactionHistoryResponse?> GetAsync(
            Guid accountId,
            CancellationToken cancellationToken)
        {
            return this.GetAsync(accountId, new AccountTransactionFilterRequest(), cancellationToken);
        }

        public Task<AccountTransactionHistoryResponse?> GetAsync(
            Guid accountId,
            AccountTransactionFilterRequest filters,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            this.GetCalls++;
            this.LastFilters = filters;
            if (this.responses.Count == 0)
            {
                return Task.FromResult<AccountTransactionHistoryResponse?>(null);
            }

            var response = this.responses.Dequeue();
            return response is Exception exception
                ? Task.FromException<AccountTransactionHistoryResponse?>(exception)
                : Task.FromResult((AccountTransactionHistoryResponse?)response);
        }
    }

    private sealed class StubGlobalSettingsApiClient : IGlobalSettingsApiClient
    {
        public Task<GlobalSettingsResponse> GetAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new GlobalSettingsResponse("USD", "workbench-dark", false));
        }

        public Task<GlobalSettingsResponse> ConfirmCurrencyAsync(
            string currency,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new GlobalSettingsResponse(currency, "workbench-dark", true));
        }

        public Task<GlobalSettingsResponse> UpdateThemeAsync(
            string theme,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new GlobalSettingsResponse("USD", theme, true));
        }
    }

    private sealed class DeferredAccountTransactionsApiClient : IAccountTransactionsApiClient
    {
        public List<HistoryRequest> Requests { get; } = [];

        public Task<IReadOnlyList<LedgerEntryResponse>> ListLedgerEntriesAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LedgerEntryResponse>>([]);

        public Task<AccountTransactionHistoryResponse?> GetAsync(
            Guid accountId,
            CancellationToken cancellationToken)
        {
            var request = new HistoryRequest(accountId);
            this.Requests.Add(request);
            return request.Completion.Task;
        }
    }

    private sealed class AccountLedgerHandler(AccountResponse account, params HttpResponseMessage[] ledgerResponses) : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> ledgerResponses = new(ledgerResponses);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/transactions", StringComparison.Ordinal))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new AccountTransactionHistoryResponse(account, [])),
                });
            }

            return Task.FromResult(this.ledgerResponses.Dequeue());
        }
    }

    private sealed class DeferredLedgerClient(params AccountResponse[] accounts) : IAccountTransactionsApiClient
    {
        public List<TaskCompletionSource<IReadOnlyList<LedgerEntryResponse>>> Requests { get; } = [];

        public Task<AccountTransactionHistoryResponse?> GetAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult<AccountTransactionHistoryResponse?>(new AccountTransactionHistoryResponse(accounts.Single(account => account.Id == accountId), []));

        public Task<IReadOnlyList<LedgerEntryResponse>> ListLedgerEntriesAsync(Guid accountId, CancellationToken cancellationToken)
        {
            var completion = new TaskCompletionSource<IReadOnlyList<LedgerEntryResponse>>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.Requests.Add(completion);
            return completion.Task;
        }
    }

    private sealed record HistoryRequest(Guid AccountId)
    {
        public TaskCompletionSource<AccountTransactionHistoryResponse?> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
