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
    /// <summary>Columns are matched automatically, duplicates are opt-in, and only selected valid rows are imported.</summary>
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

    /// <summary>Identical rows within one file are separate transactions; only rows already in the ledger are duplicates.</summary>
    [Fact]
    public void KeepsRepeatedRowsWithinOneFile()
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
            "Date,Description,Amount\n01/02/2026,Shop,-5.00\n01/02/2026,Shop,-5.00\n01/03/2026,Fee,-34.00\n01/03/2026,Fee,-34.00",
            "transactions.csv"));
        page.WaitForElement("#date-column");
        page.FindAll("button").Single(button => button.TextContent == "Review transactions").Click();

        var checks = page.FindAll("input[type=checkbox]");
        Assert.Equal([false, true, true, true], checks.Select(check => check.HasAttribute("checked")));
        page.FindAll("button").Single(button => button.TextContent == "Import selected").Click();
        page.WaitForAssertion(() =>
        {
            Assert.NotNull(handler.Request);
            Assert.Equal([-5m, -34m, -34m], handler.Request!.Transactions.Select(item => item.Amount));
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
            "Date,Description,Debit,Credit\n01/03/2026,Deposit,0,10\n01/04/2026,Purchase,-3,0\n01/05/2026,Zero,0,\n01/06/2026,Missing,,",
            "transactions.csv"));
        page.WaitForElement("#date-column");
        page.Find("#date-column").Change("0");
        page.Find("#description-column").Change("1");
        page.Find("#amount-mode").Change("split");
        page.Find("#debit-column").Change("2");
        page.Find("#credit-column").Change("3");
        page.FindAll("button").Single(button => button.TextContent == "Review transactions").Click();
        Assert.True(page.FindAll("input[type=checkbox]")[3].HasAttribute("disabled"));
        page.FindAll("button").Single(button => button.TextContent == "Import selected").Click();

        page.WaitForAssertion(() =>
        {
            Assert.NotNull(handler.Request);
            Assert.Equal([10m, -3m, 0m], handler.Request!.Transactions.Select(item => item.Amount));
        });
    }

    /// <summary>A later header excludes a statement summary, while non-transaction rows stay invalid.</summary>
    [Fact]
    public void ReviewsTransactionsAfterSelectedHeader()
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
            "Summary,Amount\nTotal,100\n\nDate,Description,Amount\n01/01/2026,Opening balance,\n01/02/2026,Purchase,-6",
            "statement.csv"));
        page.WaitForElement("#header-record");
        page.Find("#header-record").Change("99");
        Assert.Contains("Choose a header record followed by at least one transaction record.", page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("#date-column"));
        page.Find("#header-record").Change("3");
        page.Find("#date-column").Change("0");
        page.Find("#description-column").Change("1");
        page.Find("#amount-column").Change("2");
        page.FindAll("button").Single(button => button.TextContent == "Review transactions").Click();

        var checks = page.FindAll("input[type=checkbox]");
        Assert.Equal(2, checks.Count);
        Assert.True(checks[0].HasAttribute("disabled"));
        Assert.True(checks[1].HasAttribute("checked"));
        page.FindAll("button").Single(button => button.TextContent == "Import selected").Click();
        page.WaitForAssertion(() =>
        {
            Assert.NotNull(handler.Request);
            var transaction = Assert.Single(handler.Request!.Transactions);
            Assert.Equal("Purchase", transaction.Description);
            Assert.Equal(-6m, transaction.Amount);
        });
    }

    /// <summary>Two-digit dates and a separate type column determine the signed transaction amounts.</summary>
    /// <param name="dateFormat">The selected date format.</param>
    /// <param name="date">A date matching the selected format.</param>
    [Theory]
    [InlineData("MM/dd/yy", "01/02/24")]
    [InlineData("M/d/yy", "1/2/24")]
    public void ReviewsAmountWithDebitCreditType(string dateFormat, string date)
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
            $"Date,Description,Type,Amount\n{date},Purchase,Debit,5\n12/31/49,Pay,credit,10\n01/01/50,Refund,Credit,2\n01/02/50,Zero,Debit,0\n01/03/50,Unknown,Other,2",
            "statement.csv"));
        page.WaitForElement("#date-column");
        page.Find("#date-column").Change("0");
        page.Find("#description-column").Change("1");
        page.Find("#amount-mode").Change("type");
        page.Find("#amount-column").Change("3");
        page.Find("#type-column").Change("2");
        page.Find("#date-format").Change(dateFormat);
        page.FindAll("button").Single(button => button.TextContent == "Review transactions").Click();

        var checks = page.FindAll("input[type=checkbox]");
        Assert.True(checks[0].HasAttribute("checked"));
        Assert.True(checks[1].HasAttribute("checked"));
        Assert.True(checks[2].HasAttribute("checked"));
        Assert.True(checks[3].HasAttribute("checked"));
        Assert.True(checks[4].HasAttribute("disabled"));
        page.FindAll("button").Single(button => button.TextContent == "Import selected").Click();
        page.WaitForAssertion(() =>
        {
            Assert.NotNull(handler.Request);
            Assert.Equal([-5m, 10m, 2m, 0m], handler.Request!.Transactions.Select(item => item.Amount));
            Assert.Equal([new DateOnly(2024, 1, 2), new DateOnly(2049, 12, 31), new DateOnly(1950, 1, 1), new DateOnly(1950, 1, 2)], handler.Request.Transactions.Select(item => item.Date));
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
