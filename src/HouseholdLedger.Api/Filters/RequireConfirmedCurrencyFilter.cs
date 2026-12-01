// <copyright file="RequireConfirmedCurrencyFilter.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.Filters;

using HouseholdLedger.Application.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

/// <summary>Rejects API mutations until the household currency is confirmed.</summary>
public sealed class RequireConfirmedCurrencyFilter(IGlobalSettingsRepository settingsRepository) : IAsyncActionFilter
{
    /// <inheritdoc/>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        if (!request.Path.StartsWithSegments("/api/v1")
            || HttpMethods.IsGet(request.Method)
            || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method)
            || IsCurrencySetupEndpoint(request.Path))
        {
            await next();
            return;
        }

        var settings = await settingsRepository.GetAsync(context.HttpContext.RequestAborted);
        if (settings?.CurrencyConfirmed != true)
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Household currency is not confirmed",
                Detail = "Confirm the household currency before recording or changing monetary data.",
            })
            {
                StatusCode = StatusCodes.Status409Conflict,
            };
            return;
        }

        await next();
    }

    private static bool IsCurrencySetupEndpoint(PathString path) =>
        path.Equals("/api/v1/settings")
        || path.Equals("/api/v1/settings/theme");
}
