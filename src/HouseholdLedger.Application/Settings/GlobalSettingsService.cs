// <copyright file="GlobalSettingsService.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Application.Settings;

using HouseholdLedger.Domain.Settings;

/// <summary>Reads and updates application-wide settings.</summary>
public sealed class GlobalSettingsService(IGlobalSettingsRepository repository)
{
    /// <summary>Gets persisted settings and reports whether currency is confirmed.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The authoritative effective settings.</returns>
    public async Task<GlobalSettingsDto> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await repository.GetAsync(cancellationToken);
        return new(
            settings?.DisplayCurrency ?? DisplayCurrency.USD,
            settings?.Theme ?? WorkbenchTheme.WorkbenchDark,
            settings?.CurrencyConfirmed ?? false);
    }

    /// <summary>Confirms a supported named currency exactly once.</summary>
    /// <param name="currency">The supported named currency.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The authoritative saved settings.</returns>
    /// <exception cref="InvalidOperationException">The currency has already been confirmed.</exception>
    public async Task<GlobalSettingsDto> ConfirmCurrencyAsync(
        DisplayCurrency currency,
        CancellationToken cancellationToken)
    {
        var candidate = new GlobalSettings(currency);
        candidate.ConfirmCurrency(currency);
        var settings = await repository.TryConfirmCurrencyAsync(currency, cancellationToken)
            ?? throw new InvalidOperationException("The household currency has already been confirmed.");
        return new(settings.DisplayCurrency, settings.Theme, settings.CurrencyConfirmed);
    }

    /// <summary>Persists a supported workbench theme without changing currency.</summary>
    /// <param name="theme">The supported workbench theme.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The authoritative saved settings.</returns>
    public async Task<GlobalSettingsDto> UpdateThemeAsync(
        WorkbenchTheme theme,
        CancellationToken cancellationToken)
    {
        _ = new GlobalSettings(DisplayCurrency.USD, theme);
        var settings = await repository.UpsertThemeAsync(theme, cancellationToken);
        return new(settings.DisplayCurrency, settings.Theme, settings.CurrencyConfirmed);
    }
}
