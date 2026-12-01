// <copyright file="GlobalSettingsRepository.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Infrastructure.Persistence;

using HouseholdLedger.Application.Settings;
using HouseholdLedger.Domain.Settings;
using Microsoft.EntityFrameworkCore;

/// <summary>Persists the singleton global application settings.</summary>
public sealed class GlobalSettingsRepository(HouseholdLedgerDbContext dbContext)
    : IGlobalSettingsRepository
{
    /// <inheritdoc/>
    public async Task<GlobalSettings?> GetAsync(CancellationToken cancellationToken)
    {
        return await dbContext.GlobalSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<GlobalSettings?> TryConfirmCurrencyAsync(
        DisplayCurrency currency,
        CancellationToken cancellationToken)
    {
        var currencyCode = currency.ToString();
        var defaultTheme = WorkbenchThemeCode.Default;
        FormattableString command = $$"""
                        INSERT INTO global_settings (id, display_currency, theme, currency_confirmed)
                        VALUES ({{GlobalSettings.SingletonId}}, {{currencyCode}}, {{defaultTheme}}, TRUE)
                        ON CONFLICT (id) DO UPDATE
                        SET display_currency = EXCLUDED.display_currency,
                            currency_confirmed = TRUE
                        WHERE global_settings.currency_confirmed = FALSE
            """;
        var rowsAffected = await dbContext.Database.ExecuteSqlInterpolatedAsync(command, cancellationToken);
        return rowsAffected == 0 ? null : await this.GetPersistedAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<GlobalSettings> UpsertThemeAsync(
        WorkbenchTheme theme,
        CancellationToken cancellationToken)
    {
        var themeCode = WorkbenchThemeCode.ToCode(theme);
        var defaultCurrency = DisplayCurrency.USD.ToString();
        FormattableString command = $$"""
                        INSERT INTO global_settings (id, display_currency, theme, currency_confirmed)
                        VALUES ({{GlobalSettings.SingletonId}}, {{defaultCurrency}}, {{themeCode}}, FALSE)
                        ON CONFLICT (id) DO UPDATE
                        SET theme = EXCLUDED.theme
            """;
        await dbContext.Database.ExecuteSqlInterpolatedAsync(command, cancellationToken);

        return await this.GetPersistedAsync(cancellationToken);
    }

    private async Task<GlobalSettings> GetPersistedAsync(CancellationToken cancellationToken) =>
        await dbContext.GlobalSettings
            .AsNoTracking()
            .SingleAsync(cancellationToken);
}
