// <copyright file="CurrencySetup.razor.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Components;

using System.Text.Json;
using HouseholdLedger.Client.Formatting;
using HouseholdLedger.Client.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

/// <summary>Collects the owner's one-time household currency confirmation.</summary>
public partial class CurrencySetup : ComponentBase, IDisposable
{
    private static readonly IReadOnlyList<DisplayCurrencyOption> NamedCurrencies =
        MoneyFormatter.SupportedCurrencies
            .Where(currency => !string.Equals(currency.Code, "XXX", StringComparison.Ordinal))
            .ToArray();

    private readonly CancellationTokenSource lifetimeCancellation = new();
    private readonly CurrencySetupModel formModel = new();
    private string? error;
    private bool isSaving;

    [Inject]
    private GlobalSettingsState CurrencyState { get; set; } = null!;

    /// <inheritdoc/>
    public void Dispose()
    {
        this.lifetimeCancellation.Cancel();
        this.lifetimeCancellation.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    protected override Task OnInitializedAsync() =>
        this.CurrencyState.EnsureLoadedAsync(this.lifetimeCancellation.Token);

    private static bool IsApiFailure(Exception exception) =>
        exception is HttpRequestException or JsonException or NotSupportedException
        || exception is OperationCanceledException;

    private void ClearError() => this.error = null;

    private Task RetryAsync() => this.CurrencyState.ReloadAsync(this.lifetimeCancellation.Token);

    private Task HandleSubmitAsync(EditContext editContext) => this.ConfirmAsync();

    private async Task ConfirmAsync()
    {
        if (this.isSaving
            || !this.formModel.HasConfirmedExistingAmounts
            || !NamedCurrencies.Any(currency => string.Equals(
                currency.Code,
                this.formModel.SelectedCurrency,
                StringComparison.Ordinal)))
        {
            return;
        }

        this.isSaving = true;
        this.error = null;
        try
        {
            await this.CurrencyState.ConfirmCurrencyAsync(
                this.formModel.SelectedCurrency,
                this.lifetimeCancellation.Token);
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            this.error = "Household currency could not be confirmed. No new currency is active; try again.";
        }
        finally
        {
            this.isSaving = false;
        }
    }

    private sealed class CurrencySetupModel
    {
        public string SelectedCurrency { get; set; } = string.Empty;

        public bool HasConfirmedExistingAmounts { get; set; }
    }
}
