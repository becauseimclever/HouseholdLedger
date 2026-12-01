// <copyright file="LedgerController.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Api.Controllers;

using HouseholdLedger.Api.Contracts;
using HouseholdLedger.Application.Transactions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Provides the combined ledger and imports reviewed bank transactions.</summary>
[ApiController]
[Route("api/v1/ledger")]
public sealed class LedgerController(LedgerService service) : ControllerBase
{
    /// <summary>Lists all imported and previously recorded entries.</summary>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The combined ledger.</returns>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<LedgerEntryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LedgerEntryResponse>>> List(CancellationToken cancellationToken)
    {
        var entries = await service.ListAsync(cancellationToken);
        return this.Ok(entries.Select(item => new LedgerEntryResponse(item.Id, item.AccountId, item.AccountName, item.Date, item.Amount, item.Description, item.Source)).ToArray());
    }

    /// <summary>Imports the selected transactions into an account.</summary>
    /// <param name="request">The reviewed transactions.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The number of imported transactions.</returns>
    [HttpPost("imports")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<int>> Import(ImportTransactionsRequest request, CancellationToken cancellationToken)
    {
        if (request.Transactions is null || request.Transactions.Any(item => item is null))
        {
            return this.ValidationProblem("Transactions are required.");
        }

        try
        {
            await service.ImportAsync(
                request.AccountId,
                request.Transactions.Select(item => new ImportEntry(item.Id, item.Date, item.Amount, item.Description)).ToArray(),
                cancellationToken);
            return this.Ok(request.Transactions.Count);
        }
        catch (ArgumentException exception)
        {
            return this.ValidationProblem(exception.Message);
        }
    }
}
