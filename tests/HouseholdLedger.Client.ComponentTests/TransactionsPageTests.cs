// <copyright file="TransactionsPageTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.ComponentTests;

using System.Net;
using System.Net.Http.Json;
using Bunit;
using HouseholdLedger.Api.Contracts;
using HouseholdLedger.Client.Pages;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>Verifies the import review workflow.</summary>
public sealed class TransactionsPageTests
{
    /// <summary>Mappings are reviewed, duplicates are opt-in, and only selected valid rows are imported.</summary>
    [Fact]
    public void MapsAndImportsReviewedRows()
    {
        var accountId = Guid.NewGuid();
        using var handler = new LedgerHandler(accountId);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        using var context = new BunitContext();
        context.Services.AddSingleton(http);
        var page = context.Render<TransactionsPage>();
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("#import-account option").Count));
        page.Find("#import-account").Change(accountId.ToString());
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(
            "Date,Description,Amount\n01/02/2026,Shop,-5.00\n01/03/2026,Pay,10.00\nbad,Oops,1.00",
            "transactions.csv"));
        page.WaitForElement("#date-column");
        page.Find("#date-column").Change("0");
        page.Find("#description-column").Change("1");
        page.Find("#amount-column").Change("2");
        page.FindAll("button").Single(button => button.TextContent == "Review transactions").Click();

        var checks = page.FindAll("input[type=checkbox]");
        Assert.False(checks[0].HasAttribute("checked"));
        Assert.True(checks[1].HasAttribute("checked"));
        Assert.True(checks[2].HasAttribute("disabled"));
        Assert.Contains("Possible duplicate", page.Markup, StringComparison.Ordinal);
        page.FindAll("button").Single(button => button.TextContent == "Import selected").Click();

        page.WaitForAssertion(() =>
        {
            Assert.NotNull(handler.Request);
            Assert.Equal(accountId, handler.Request!.AccountId);
            Assert.Equal("Pay", Assert.Single(handler.Request.Transactions).Description);
            Assert.Contains("Imported 1 transaction", page.Markup, StringComparison.Ordinal);
        });
    }

    /// <summary>Separate debit and credit columns accept zero or blank cells.</summary>
    [Fact]
    public void ReviewsSeparateDebitAndCreditColumns()
    {
        var accountId = Guid.NewGuid();
        using var handler = new LedgerHandler(accountId);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        using var context = new BunitContext();
        context.Services.AddSingleton(http);
        var page = context.Render<TransactionsPage>();
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("#import-account option").Count));
        page.Find("#import-account").Change(accountId.ToString());
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(
            "Date,Description,Debit,Credit\n01/03/2026,Deposit,0,10\n01/04/2026,Purchase,-3,0",
            "transactions.csv"));
        page.WaitForElement("#date-column");
        page.Find("#date-column").Change("0");
        page.Find("#description-column").Change("1");
        page.Find("#amount-mode").Change("split");
        page.Find("#debit-column").Change("2");
        page.Find("#credit-column").Change("3");
        page.FindAll("button").Single(button => button.TextContent == "Review transactions").Click();
        page.FindAll("button").Single(button => button.TextContent == "Import selected").Click();

        page.WaitForAssertion(() =>
        {
            Assert.NotNull(handler.Request);
            Assert.Equal([10m, -3m], handler.Request!.Transactions.Select(item => item.Amount));
        });
    }

    private sealed class LedgerHandler(Guid accountId) : HttpMessageHandler
    {
        public ImportTransactionsRequest? Request { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Post)
            {
                this.Request = await request.Content!.ReadFromJsonAsync<ImportTransactionsRequest>(cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(1) };
            }

            if (request.RequestUri!.AbsolutePath.EndsWith("/accounts", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new[] { new AccountResponse(accountId, "Checking") }) };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new[] { new LedgerEntryResponse(Guid.NewGuid(), accountId, "Checking", new DateOnly(2026, 1, 2), -5m, "Shop", "Import") }),
            };
        }
    }
}
