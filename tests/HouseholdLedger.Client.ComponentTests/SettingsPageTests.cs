// <copyright file="SettingsPageTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.ComponentTests;

using Bunit;
using HouseholdLedger.Api.Contracts;
using HouseholdLedger.Client.Api;
using HouseholdLedger.Client.Components;
using HouseholdLedger.Client.Formatting;
using HouseholdLedger.Client.Pages;
using HouseholdLedger.Client.State;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>Verifies fixed household currency setup and settings behavior.</summary>
public sealed class SettingsPageTests
{
    /// <summary>Verifies each supported code uses its documented formatting culture.</summary>
    /// <param name="currencyCode">The currency code.</param>
    /// <param name="expected">The expected formatted amount.</param>
    [Theory]
    [InlineData("USD", "$82.45")]
    [InlineData("CAD", "$82.45")]
    [InlineData("EUR", "82,45 €")]
    [InlineData("GBP", "£82.45")]
    [InlineData("AUD", "$82.45")]
    [InlineData("XXX", "¤82.45")]
    public void FormatsEverySupportedCurrency(string currencyCode, string expected)
    {
        Assert.Equal(expected, MoneyFormatter.Format(82.45m, currencyCode));
    }

    /// <summary>Verifies no currency is preselected and generic display is not offered for confirmation.</summary>
    [Fact]
    public void CurrencySetupRequiresExplicitNamedChoiceAndLegacyAcknowledgement()
    {
        using var context = CreateContext();

        var component = context.Render<CurrencySetup>();

        Assert.Multiple(
            () => Assert.Equal(string.Empty, component.Find("#household-currency").GetAttribute("value") ?? string.Empty),
            () => Assert.Equal(6, component.FindAll("#household-currency option").Count),
            () => Assert.True(component.Find("button[type='submit']").HasAttribute("disabled")),
            () => Assert.Contains("will remain numerically unchanged", component.Markup, StringComparison.Ordinal),
            () => Assert.Contains("previous display setting is not used", component.Markup, StringComparison.Ordinal));
    }

    /// <summary>Verifies a currency is activated only after explicit confirmation.</summary>
    [Fact]
    public void OwnerAttestsLegacyValuesAndConfirmsCurrencyOnce()
    {
        using var context = CreateContext();
        var state = context.Services.GetRequiredService<GlobalSettingsState>();
        var api = context.Services.GetRequiredService<IGlobalSettingsApiClient>();
        var component = context.Render<CurrencySetup>();
        component.WaitForAssertion(() => Assert.True(state.IsLoaded));
        component.WaitForElement("#household-currency");
        component.WaitForElement("form");

        component.Find("#household-currency").Change("EUR");
        component.Find("#confirm-household-currency").Change(true);
        component.Find("form").Submit();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.True(state.CurrencyConfirmed),
            () => Assert.Equal("EUR", state.CurrentCode),
            () => Assert.Equal("EUR", ((StubGlobalSettingsApiClient)api).ConfirmedCurrency),
            () => Assert.Equal("EUR", component.Find("#household-currency").GetAttribute("value"))));
    }

    /// <summary>Verifies a failed confirmation leaves currency inactive.</summary>
    [Fact]
    public void FailedCurrencyConfirmationDoesNotPublishSelection()
    {
        var api = new StubGlobalSettingsApiClient { FailSave = true };
        using var context = CreateContext(api);
        var state = context.Services.GetRequiredService<GlobalSettingsState>();
        var component = context.Render<CurrencySetup>();
        component.WaitForAssertion(() => Assert.True(state.IsLoaded));
        component.WaitForElement("#household-currency");
        component.WaitForElement("form");

        component.Find("#household-currency").Change("GBP");
        component.Find("#confirm-household-currency").Change(true);
        component.Find("form").Submit();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.False(state.CurrencyConfirmed),
            () => Assert.Contains("could not be confirmed", component.Markup, StringComparison.Ordinal),
            () => Assert.Equal("GBP", component.Find("#household-currency").GetAttribute("value"))));
    }

    /// <summary>Verifies confirmed currency is read-only while theme remains editable.</summary>
    [Fact]
    public void SettingsDisplayFixedCurrencyAndAllowThemeChange()
    {
        var api = new StubGlobalSettingsApiClient
        {
            LoadedCurrency = "EUR",
            InitiallyConfirmed = true,
        };
        using var context = CreateContext(api);
        var state = context.Services.GetRequiredService<GlobalSettingsState>();
        var component = context.Render<SettingsPage>();
        component.WaitForElement("#workbench-theme");

        Assert.Multiple(
            () => Assert.Contains("Euro (EUR)", component.Find("#confirmed-household-currency").TextContent, StringComparison.Ordinal),
            () => Assert.DoesNotContain("display-currency", component.Markup, StringComparison.Ordinal));

        component.Find("#workbench-theme").Change("workbench-light");
        component.Find(".theme-settings-form").Submit();

        component.WaitForAssertion(() => Assert.Multiple(
            () => Assert.Equal("EUR", state.CurrentCode),
            () => Assert.True(state.CurrencyConfirmed),
            () => Assert.Equal("workbench-light", state.CurrentTheme),
            () => Assert.Contains("Theme saved as Workbench Light", component.Markup, StringComparison.Ordinal)));
    }

    private static BunitContext CreateContext(StubGlobalSettingsApiClient? apiClient = null)
    {
        var context = new BunitContext();
        apiClient ??= new StubGlobalSettingsApiClient();
        context.Services.AddSingleton<IGlobalSettingsApiClient>(apiClient);
        context.Services.AddSingleton<GlobalSettingsState>();
        return context;
    }

    private sealed class StubGlobalSettingsApiClient : IGlobalSettingsApiClient
    {
        public bool FailLoad { get; set; }

        public bool FailSave { get; init; }

        public bool InitiallyConfirmed { get; init; }

        public string LoadedCurrency { get; init; } = "USD";

        public string LoadedTheme { get; init; } = "workbench-dark";

        public string? ConfirmedCurrency { get; private set; }

        private string CurrentCurrency { get; set; } = "USD";

        private string CurrentTheme { get; set; } = "workbench-dark";

        public Task<GlobalSettingsResponse> GetAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return this.FailLoad
                ? Task.FromException<GlobalSettingsResponse>(new HttpRequestException("Unavailable"))
                : Task.FromResult(new GlobalSettingsResponse(
                    this.CurrentCurrency = this.LoadedCurrency,
                    this.CurrentTheme = this.LoadedTheme,
                    this.InitiallyConfirmed));
        }

        public Task<GlobalSettingsResponse> ConfirmCurrencyAsync(
            string currency,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (this.FailSave)
            {
                return Task.FromException<GlobalSettingsResponse>(new HttpRequestException("Unavailable"));
            }

            this.ConfirmedCurrency = this.CurrentCurrency = currency;
            return Task.FromResult(new GlobalSettingsResponse(this.CurrentCurrency, this.CurrentTheme, true));
        }

        public Task<GlobalSettingsResponse> UpdateThemeAsync(
            string theme,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (this.FailSave)
            {
                return Task.FromException<GlobalSettingsResponse>(new HttpRequestException("Unavailable"));
            }

            this.CurrentTheme = theme;
            return Task.FromResult(new GlobalSettingsResponse(
                this.CurrentCurrency,
                this.CurrentTheme,
                this.InitiallyConfirmed || this.ConfirmedCurrency is not null));
        }
    }
}
