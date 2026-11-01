// <copyright file="ApiTestClient.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.IntegrationTests;

using HouseholdLedger.Application.Settings;
using HouseholdLedger.Domain.Settings;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ApiTestClient
{
    private static readonly Uri HttpsBaseAddress = new("https://localhost");

    public static void ConfigureConfirmedCurrency(IServiceCollection services)
    {
        var settings = new GlobalSettings(DisplayCurrency.USD, currencyConfirmed: true);
        services.RemoveAll<IGlobalSettingsRepository>();
        services.AddSingleton<IGlobalSettingsRepository>(new ConfirmedCurrencyRepository(settings));
    }

    public static HttpClient Create(WebApplicationFactory<Program> factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = HttpsBaseAddress,
        });
    }

    private sealed class ConfirmedCurrencyRepository(GlobalSettings settings) : IGlobalSettingsRepository
    {
        public Task<GlobalSettings?> GetAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<GlobalSettings?>(settings);
        }

        public Task<GlobalSettings?> TryConfirmCurrencyAsync(
            DisplayCurrency displayCurrency,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<GlobalSettings?>(null);
        }

        public Task<GlobalSettings> UpsertThemeAsync(
            WorkbenchTheme theme,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            settings.ChangeTheme(theme);
            return Task.FromResult(settings);
        }
    }
}
