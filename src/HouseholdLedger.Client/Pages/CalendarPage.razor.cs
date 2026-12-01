// <copyright file="CalendarPage.razor.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Pages;

using System.Globalization;
using System.Text.Json;

using HouseholdLedger.Api.Contracts;
using HouseholdLedger.Client.Api;
using HouseholdLedger.Client.Formatting;
using HouseholdLedger.Client.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

/// <summary>
/// Presents the calendar workspace surface.
/// </summary>
public partial class CalendarPage : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetimeCancellation = new();
    private IReadOnlyDictionary<DateOnly, DailyExpenseSummaryResponse> expenseSummaries =
        new Dictionary<DateOnly, DailyExpenseSummaryResponse>();

    private IReadOnlyDictionary<DateOnly, decimal> completedIncomeTotals = new Dictionary<DateOnly, decimal>();
    private CancellationTokenSource? summaryRequestCancellation;
    private CancellationTokenSource? receiptsRequestCancellation;
    private CancellationTokenSource? ledgerRequestCancellation;
    private bool incomeLoadError;
    private bool ledgerLoadError;
    private bool ledgerLoaded;
    private bool openingBalancesMissing;
    private decimal openingTotal;
    private IReadOnlyDictionary<DateOnly, decimal> dailyLedgerTotals = new Dictionary<DateOnly, decimal>();

    private DateOnly currentDate;
    private ElementReference activeDateControl;
    private FocusTarget pendingFocus;

    private enum CalendarMode
    {
        Today,
        Week,
        Month,
    }

    private enum FocusTarget
    {
        None,
        ActiveDate,
    }

    private static CultureInfo CurrentCulture => CultureInfo.CurrentCulture;

    private static IReadOnlyList<string> WeekdayHeaders => Enumerable.Range(0, 7)
        .Select(offset => CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(
            (DayOfWeek)(((int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek + offset) % 7)))
        .ToArray();

    /// <summary>
    /// Gets or sets the client-local clock used to determine the initial active date.
    /// </summary>
    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    /// <summary>
    /// Gets or sets the monthly expense summary client.
    /// </summary>
    [Inject]
    private IMonthlyExpenseSummaryApiClient MonthlyExpenseSummaryApi { get; set; } = null!;

    /// <summary>Gets or sets the service provider used for optional receipt data.</summary>
    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    /// <summary>Gets or sets the global display-currency state.</summary>
    [CascadingParameter]
    private GlobalSettingsState? DisplayCurrency { get; set; }

    /// <summary>
    /// Gets or sets the shared selected-date state.
    /// </summary>
    [Inject]
    private SelectedDateState SelectedDate { get; set; } = null!;

    private DateOnly ActiveDate { get; set; }

    private CalendarMode CurrentMode { get; set; } = CalendarMode.Month;

    private IReadOnlyList<IReadOnlyList<DateOnly?>> MonthWeeks => this.GetMonthWeeks();

    private string MonthTableLabel => $"Month of {this.ActiveDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture)}";

    private string PeriodHeading => this.CurrentMode switch
    {
        CalendarMode.Today => this.ActiveDate.ToString("D", CultureInfo.CurrentCulture),
        CalendarMode.Week => $"Week of {GetWeekStart(this.ActiveDate).ToString("MMMM d", CultureInfo.CurrentCulture)}",
        CalendarMode.Month => this.ActiveDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture),
        _ => throw new InvalidOperationException("The calendar mode is not supported."),
    };

    private string PeriodStatus => this.CurrentMode switch
    {
        CalendarMode.Today => $"Showing {AccessibleDateName(this.ActiveDate)}.",
        CalendarMode.Week => $"Showing the week containing {AccessibleDateName(this.ActiveDate)}.",
        CalendarMode.Month => $"Showing {this.ActiveDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture)}.",
        _ => throw new InvalidOperationException("The calendar mode is not supported."),
    };

    private DateOnly[] WeekDates => Enumerable.Range(0, 7)
        .Select(offset => GetWeekStart(this.ActiveDate).AddDays(offset))
        .ToArray();

    /// <inheritdoc/>
    public void Dispose()
    {
        this.SelectedDate.TransactionsChanged -= this.OnTransactionsChanged;
        this.SelectedDate.IncomeReceiptsChanged -= this.OnIncomeReceiptsChanged;
        if (this.DisplayCurrency is not null)
        {
            this.DisplayCurrency.Changed -= this.RefreshCurrency;
        }

        this.summaryRequestCancellation?.Cancel();
        this.summaryRequestCancellation?.Dispose();
        this.receiptsRequestCancellation?.Cancel();
        this.receiptsRequestCancellation?.Dispose();
        this.ledgerRequestCancellation?.Cancel();
        this.ledgerRequestCancellation?.Dispose();
        this.lifetimeCancellation.Cancel();
        this.lifetimeCancellation.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        this.currentDate = DateOnly.FromDateTime(this.Clock.GetLocalNow().DateTime);
        this.ActiveDate = this.currentDate;
        if (this.DisplayCurrency is not null)
        {
            this.DisplayCurrency.Changed += this.RefreshCurrency;
            _ = this.DisplayCurrency.EnsureLoadedAsync(this.lifetimeCancellation.Token);
        }

        this.SelectedDate.TransactionsChanged += this.OnTransactionsChanged;
        this.SelectedDate.IncomeReceiptsChanged += this.OnIncomeReceiptsChanged;
        this.SelectedDate.Select(this.currentDate);
        await this.LoadExpenseSummariesAsync();
        await this.LoadIncomeReceiptsAsync();
        await this.LoadLedgerAsync();
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _ = firstRender;

        switch (this.pendingFocus)
        {
            case FocusTarget.ActiveDate:
                await this.activeDateControl.FocusAsync();
                break;
        }

        this.pendingFocus = FocusTarget.None;
    }

    private static DateOnly GetWeekStart(DateOnly date)
    {
        var firstDayOfWeek = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        var offset = ((int)date.DayOfWeek - firstDayOfWeek + 7) % 7;
        return date.AddDays(-offset);
    }

    private static string AccessibleDateName(DateOnly date) => date.ToString("D", CultureInfo.CurrentCulture);

    private static string GetSummaryId(DateOnly date) => $"expense-summary-{date:yyyyMMdd}";

    private static string GetLedgerSummaryId(DateOnly date) => $"ledger-summary-{date:yyyyMMdd}";

    private string? GetDescriptions(DateOnly date) => string.Join(" ", new[]
    {
        this.GetExpenseSummary(date) is null ? null : GetSummaryId(date),
        this.ledgerLoaded ? GetLedgerSummaryId(date) : null,
    }.Where(id => id is not null)) is { Length: > 0 } ids ? ids : null;

    private decimal GetDailyLedgerTotal(DateOnly date) => this.dailyLedgerTotals.GetValueOrDefault(date);

    private decimal? GetRunningBalance(DateOnly date) => this.openingBalancesMissing
        ? null
        : this.openingTotal + this.dailyLedgerTotals.Where(item => item.Key <= date).Sum(item => item.Value);

    private string FormatCurrency(decimal amount) => MoneyFormatter.Format(
        amount,
        this.DisplayCurrency?.CurrentCode ?? MoneyFormatter.DefaultCurrencyCode);

    private void RefreshCurrency() => _ = this.InvokeAsync(this.StateHasChanged);

    private string? CurrentDateState(DateOnly date) => date == this.currentDate ? "date" : null;

    private List<IReadOnlyList<DateOnly?>> GetMonthWeeks()
    {
        var firstOfMonth = new DateOnly(this.ActiveDate.Year, this.ActiveDate.Month, 1);
        var firstVisibleDate = GetWeekStart(firstOfMonth);
        var lastOfMonth = firstOfMonth.AddMonths(1).AddDays(-1);
        var dayCount = lastOfMonth.Day;
        var cellCount = GetWeekStart(lastOfMonth).DayNumber - firstVisibleDate.DayNumber + 7;
        var weeks = new List<IReadOnlyList<DateOnly?>>();

        for (var cellOffset = 0; cellOffset < cellCount; cellOffset += 7)
        {
            var week = new List<DateOnly?>();
            for (var dayOffset = 0; dayOffset < 7; dayOffset++)
            {
                var date = firstVisibleDate.AddDays(cellOffset + dayOffset);
                week.Add(date.Month == this.ActiveDate.Month && date.Day <= dayCount ? date : null);
            }

            weeks.Add(week);
        }

        return weeks;
    }

    private DailyExpenseSummaryResponse? GetExpenseSummary(DateOnly date)
    {
        var summary = this.expenseSummaries.GetValueOrDefault(date);
        return summary?.DailyTotal > 0 ? summary : null;
    }

    private decimal? GetCompletedIncomeTotal(DateOnly date) => this.completedIncomeTotals.GetValueOrDefault(date) is var total && total > 0 ? total : null;

    private (DateOnly From, DateOnly To) GetReceiptRange() => this.CurrentMode switch
    {
        CalendarMode.Today => (this.ActiveDate, this.ActiveDate),
        CalendarMode.Week => (GetWeekStart(this.ActiveDate), GetWeekStart(this.ActiveDate).AddDays(6)),
        CalendarMode.Month => (new DateOnly(this.ActiveDate.Year, this.ActiveDate.Month, 1), new DateOnly(this.ActiveDate.Year, this.ActiveDate.Month, 1).AddMonths(1).AddDays(-1)),
        _ => throw new InvalidOperationException("The calendar mode is not supported."),
    };

    private async Task LoadIncomeReceiptsAsync()
    {
        var (from, to) = this.GetReceiptRange();
        var paySchedulesApi = this.Services.GetService(typeof(IPaySchedulesApiClient)) as IPaySchedulesApiClient;
        if (paySchedulesApi is null)
        {
            this.completedIncomeTotals = new Dictionary<DateOnly, decimal>();
            this.incomeLoadError = true;
            return;
        }

        this.receiptsRequestCancellation?.Cancel();
        this.receiptsRequestCancellation?.Dispose();
        var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(this.lifetimeCancellation.Token);
        this.receiptsRequestCancellation = requestCancellation;
        this.completedIncomeTotals = new Dictionary<DateOnly, decimal>();
        this.incomeLoadError = false;

        try
        {
            var receipts = await paySchedulesApi.ListReceiptsAsync(from, to, requestCancellation.Token);
            if (!requestCancellation.IsCancellationRequested && this.GetReceiptRange() == (from, to))
            {
                this.completedIncomeTotals = receipts.GroupBy(receipt => receipt.PayDate)
                    .ToDictionary(group => group.Key, group => group.Sum(receipt => receipt.NetIncome));
            }
        }
        catch (OperationCanceledException) when (requestCancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!requestCancellation.IsCancellationRequested && this.GetReceiptRange() == (from, to))
            {
                this.incomeLoadError = true;
            }
        }
        finally
        {
            if (ReferenceEquals(this.receiptsRequestCancellation, requestCancellation))
            {
                this.receiptsRequestCancellation = null;
            }

            requestCancellation.Dispose();
            await this.InvokeAsync(this.StateHasChanged);
        }
    }

    private async Task LoadLedgerAsync()
    {
        this.ledgerRequestCancellation?.Cancel();
        this.ledgerRequestCancellation?.Dispose();
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(this.lifetimeCancellation.Token);
        this.ledgerRequestCancellation = cancellation;
        this.ledgerLoaded = false;
        this.ledgerLoadError = false;
        try
        {
            var client = this.Services.GetService(typeof(CalendarLedgerApiClient)) as CalendarLedgerApiClient
                ?? throw new HttpRequestException("The ledger client is unavailable.");
            var (accounts, entries) = await client.LoadAsync(cancellation.Token);
            if (!cancellation.IsCancellationRequested)
            {
                var accountIds = accounts.Select(account => account.Id).ToHashSet();
                if (entries.Any(entry => !accountIds.Contains(entry.AccountId)))
                {
                    throw new JsonException("The ledger contains an account not present in the account catalog.");
                }

                this.openingBalancesMissing = accounts.Length == 0 || accounts.Any(account => account.OpeningBalance is null);
                this.openingTotal = accounts.Sum(account => account.OpeningBalance ?? 0m);
                this.dailyLedgerTotals = entries.GroupBy(entry => entry.Date)
                    .ToDictionary(group => group.Key, group => group.Sum(entry => entry.Amount));
                this.ledgerLoaded = true;
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!cancellation.IsCancellationRequested)
            {
                this.ledgerLoadError = true;
            }
        }
        finally
        {
            if (ReferenceEquals(this.ledgerRequestCancellation, cancellation))
            {
                this.ledgerRequestCancellation = null;
            }

            cancellation.Dispose();
            await this.InvokeAsync(this.StateHasChanged);
        }
    }

    private async Task LoadExpenseSummariesAsync()
    {
        var year = this.ActiveDate.Year;
        var month = this.ActiveDate.Month;
        this.summaryRequestCancellation?.Cancel();
        this.summaryRequestCancellation?.Dispose();
        var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(this.lifetimeCancellation.Token);
        this.summaryRequestCancellation = requestCancellation;
        this.expenseSummaries = new Dictionary<DateOnly, DailyExpenseSummaryResponse>();

        try
        {
            var summaries = await this.MonthlyExpenseSummaryApi.GetAsync(
                year,
                month,
                requestCancellation.Token);
            if (!requestCancellation.IsCancellationRequested
                && this.ActiveDate.Year == year
                && this.ActiveDate.Month == month)
            {
                this.expenseSummaries = summaries.ToDictionary(summary => summary.Date);
            }
        }
        catch (OperationCanceledException) when (requestCancellation.IsCancellationRequested)
        {
        }
        catch (HttpRequestException)
        {
            if (!requestCancellation.IsCancellationRequested
                && this.ActiveDate.Year == year
                && this.ActiveDate.Month == month)
            {
                this.expenseSummaries = new Dictionary<DateOnly, DailyExpenseSummaryResponse>();
            }
        }
        finally
        {
            if (ReferenceEquals(this.summaryRequestCancellation, requestCancellation))
            {
                this.summaryRequestCancellation = null;
            }

            requestCancellation.Dispose();
        }
    }

    private async Task HandleGridKeyDown(DateOnly date, KeyboardEventArgs args)
    {
        switch (args.Key)
        {
            case "ArrowLeft":
                await this.SelectDateAsync(date.AddDays(-1), true);
                break;
            case "ArrowRight":
                await this.SelectDateAsync(date.AddDays(1), true);
                break;
            case "ArrowUp":
                await this.SelectDateAsync(date.AddDays(-7), true);
                break;
            case "ArrowDown":
                await this.SelectDateAsync(date.AddDays(7), true);
                break;
        }
    }

    private async Task MoveActiveDate(int direction)
    {
        var targetDate = this.CurrentMode switch
        {
            CalendarMode.Today => this.ActiveDate.AddDays(direction),
            CalendarMode.Week => this.ActiveDate.AddDays(direction * 7),
            CalendarMode.Month => this.ActiveDate.AddMonths(direction),
            _ => throw new InvalidOperationException("The calendar mode is not supported."),
        };

        await this.SelectDateAsync(targetDate, true);
    }

    private async Task GoToTodayAsync()
    {
        this.currentDate = DateOnly.FromDateTime(this.Clock.GetLocalNow().DateTime);
        var monthChanged = this.ActiveDate.Year != this.currentDate.Year || this.ActiveDate.Month != this.currentDate.Month;
        this.CurrentMode = CalendarMode.Month;
        await this.SelectDateAsync(this.currentDate, false);
        if (!monthChanged)
        {
            await this.LoadExpenseSummariesAsync();
        }
    }

    private void OnTransactionsChanged(DateOnly ledgerDate)
    {
        _ = this.InvokeAsync(this.LoadLedgerAsync);
        if (ledgerDate.Year == this.ActiveDate.Year && ledgerDate.Month == this.ActiveDate.Month)
        {
            _ = this.InvokeAsync(async () =>
            {
                await this.LoadExpenseSummariesAsync();
                this.StateHasChanged();
            });
        }
    }

    private async Task SelectDateAsync(DateOnly date, bool shouldFocus)
    {
        var monthChanged = date.Year != this.ActiveDate.Year || date.Month != this.ActiveDate.Month;
        this.ActiveDate = date;
        this.SelectedDate.Select(date);
        this.pendingFocus = shouldFocus && this.CurrentMode != CalendarMode.Today
            ? FocusTarget.ActiveDate
            : FocusTarget.None;

        if (monthChanged && this.CurrentMode == CalendarMode.Month)
        {
            await this.LoadExpenseSummariesAsync();
        }

        await this.LoadIncomeReceiptsAsync();
    }

    private async Task SetMode(CalendarMode mode)
    {
        this.CurrentMode = mode;
        if (mode == CalendarMode.Month)
        {
            await this.LoadExpenseSummariesAsync();
        }

        await this.LoadIncomeReceiptsAsync();
    }

    private void OnIncomeReceiptsChanged(DateOnly date)
    {
        _ = this.InvokeAsync(this.LoadLedgerAsync);
        var (from, to) = this.GetReceiptRange();
        if (date >= from && date <= to)
        {
            _ = this.InvokeAsync(this.LoadIncomeReceiptsAsync);
        }
    }
}
