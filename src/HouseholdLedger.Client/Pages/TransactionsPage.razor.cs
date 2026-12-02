// <copyright file="TransactionsPage.razor.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Pages;

using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using HouseholdLedger.Api.Contracts;
using HouseholdLedger.Client.Import;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

/// <summary>Shows the combined ledger and reviews CSV imports.</summary>
public partial class TransactionsPage : ComponentBase
{
    private static readonly CultureInfo CsvDateCulture = CreateCsvDateCulture();
    private IReadOnlyList<AccountResponse> accounts = [];
    private IReadOnlyList<LedgerEntryResponse> entries = [];
    private IReadOnlyList<string[]> records = [];
    private List<PreviewRow> preview = [];
    private string? fileText;
    private string? error;
    private string? notice;
    private string accountId = string.Empty;
    private string delimiter = ",";
    private string amountMode = "signed";
    private string dateFormat = "MM/dd/yyyy";
    private string numberCulture = "en-US";
    private int dateColumn = -1;
    private int descriptionColumn = -1;
    private int amountColumn = -1;
    private int typeColumn = -1;
    private int debitColumn = -1;
    private int creditColumn = -1;
    private int headerRecord = 1;
    private int fileVersion;
    private bool isLoading;
    private bool loadFailed;
    private bool isSaving;

    [Inject]
    private HttpClient Http { get; set; } = default!;

    /// <inheritdoc/>
    protected override Task OnInitializedAsync() => this.LoadAsync();

    private static CultureInfo CreateCsvDateCulture()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.DateTimeFormat.Calendar.TwoDigitYearMax = 2049;
        return culture;
    }

    private static bool TryConsume<TKey>(Dictionary<TKey, int> counts, TKey key)
        where TKey : notnull
    {
        if (!counts.TryGetValue(key, out var count) || count == 0)
        {
            return false;
        }

        counts[key] = count - 1;
        return true;
    }

    private async Task LoadAsync()
    {
        this.isLoading = true;
        this.loadFailed = false;
        try
        {
            this.accounts = await this.Http.GetFromJsonAsync<AccountResponse[]>("api/v1/accounts") ?? throw new JsonException();
            this.entries = await this.Http.GetFromJsonAsync<LedgerEntryResponse[]>("api/v1/ledger") ?? throw new JsonException();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            this.loadFailed = true;
        }
        finally
        {
            this.isLoading = false;
        }
    }

    private async Task LoadFileAsync(InputFileChangeEventArgs args)
    {
        var version = ++this.fileVersion;
        this.fileText = null;
        this.records = [];
        this.ClearPreview();
        this.error = null;
        this.notice = null;
        try
        {
            await using var stream = args.File.OpenReadStream(10 * 1024 * 1024);
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
            var text = await reader.ReadToEndAsync();
            if (version == this.fileVersion)
            {
                this.fileText = text;
                var detected = ImportMappingDetector.DetectDelimiter(text);
                this.delimiter = detected == '\t' ? "tab" : detected.ToString();
                this.ParseFile();
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            if (version == this.fileVersion)
            {
                this.error = "The file could not be read. Choose a file no larger than 10 MB.";
            }
        }
        catch (DecoderFallbackException)
        {
            if (version == this.fileVersion)
            {
                this.error = "The file is not valid UTF-8. Export it as UTF-8 and try again.";
            }
        }
    }

    private void ParseFile()
    {
        this.ClearPreview();
        this.records = [];
        this.headerRecord = 1;
        this.ResetColumns();
        this.error = null;
        try
        {
            this.records = CsvReader.Parse(this.fileText ?? string.Empty, this.delimiter == "tab" ? '\t' : this.delimiter[0]);
            if (this.records.Count < 2)
            {
                this.error = "The file must contain a header and at least one transaction.";
            }
            else if (this.records.Count > 10001)
            {
                this.error = "A file can contain at most 10,001 nonblank records, including the header.";
                this.records = [];
            }
            else
            {
                this.headerRecord = ImportMappingDetector.DetectHeaderRecord(this.records);
                this.ApplyDetectedColumns();
            }
        }
        catch (FormatException exception)
        {
            this.error = exception.Message;
        }
    }

    private void ClearPreview() => this.preview = [];

    private void ChangeHeader()
    {
        this.ClearPreview();
        this.ResetColumns();
        if (this.headerRecord >= 1 && this.headerRecord < this.records.Count)
        {
            this.ApplyDetectedColumns();
        }
    }

    private void ApplyDetectedColumns()
    {
        var mapping = ImportMappingDetector.DetectColumns(this.records, this.headerRecord);
        this.dateColumn = mapping.DateColumn;
        this.descriptionColumn = mapping.DescriptionColumn;
        this.amountColumn = mapping.AmountColumn;
        this.typeColumn = mapping.TypeColumn;
        this.debitColumn = mapping.DebitColumn;
        this.creditColumn = mapping.CreditColumn;
        this.amountMode = mapping.AmountMode;
        this.dateFormat = mapping.DateFormat ?? this.dateFormat;
        this.numberCulture = mapping.NumberCulture;
    }

    private void ResetColumns() =>
        this.dateColumn = this.descriptionColumn = this.amountColumn = this.typeColumn = this.debitColumn = this.creditColumn = -1;

    private void Preview()
    {
        this.ClearPreview();
        this.error = null;
        this.notice = null;
        if (this.isLoading || this.loadFailed)
        {
            this.error = "Load the ledger before checking for possible duplicates.";
            return;
        }

        if (!Guid.TryParse(this.accountId, out var selectedAccount)
            || !this.accounts.Any(account => account.Id == selectedAccount)
            || this.headerRecord < 1 || this.headerRecord >= this.records.Count
            || this.dateColumn < 0 || this.descriptionColumn < 0
            || (this.amountMode == "split" ? this.debitColumn < 0 || this.creditColumn < 0 : this.amountColumn < 0)
            || (this.amountMode == "type" && this.typeColumn < 0))
        {
            this.error = "Choose an account and all required columns.";
            return;
        }

        var mappings = this.amountMode == "split"
            ? new[] { this.dateColumn, this.descriptionColumn, this.debitColumn, this.creditColumn }
            : this.amountMode == "type"
            ? new[] { this.dateColumn, this.descriptionColumn, this.amountColumn, this.typeColumn }
            : new[] { this.dateColumn, this.descriptionColumn, this.amountColumn };
        if (mappings.Distinct().Count() != mappings.Length)
        {
            this.error = "Choose a different column for each field.";
            return;
        }

        var culture = CultureInfo.GetCultureInfo(this.numberCulture);

        // Count existing entries so a file's legitimately repeated rows (same day, amount and description)
        // are only flagged when the ledger already holds that many copies.
        var known = this.entries.Where(entry => entry.AccountId == selectedAccount)
            .CountBy(entry => (entry.Date, entry.Amount, Description: entry.Description.ToUpperInvariant()))
            .ToDictionary();
        var incompleteDescriptions = this.entries.Where(entry => entry.AccountId == selectedAccount
                && (entry.Source == "Income receipt allocation" || string.IsNullOrEmpty(entry.Description)))
            .CountBy(entry => (entry.Date, entry.Amount))
            .ToDictionary();
        for (var index = this.headerRecord; index < this.records.Count; index++)
        {
            var fields = this.records[index];
            var row = new PreviewRow { Number = index + 1, Id = Guid.NewGuid() };
            this.preview.Add(row);
            if (fields.Length != this.records[this.headerRecord - 1].Length || mappings.Any(column => column >= fields.Length))
            {
                row.Error = "The row has a different number of columns than the header.";
                continue;
            }

            row.Description = fields[this.descriptionColumn].Trim();
            if (!DateOnly.TryParseExact(fields[this.dateColumn], this.dateFormat, CsvDateCulture, DateTimeStyles.None, out var date)
                || string.IsNullOrWhiteSpace(row.Description) || row.Description.Length > 200
                || !this.TryAmount(fields, culture, out var amount)
                || amount < -9999999999999999.99m || amount > 9999999999999999.99m
                || decimal.Round(amount, 2) != amount)
            {
                row.Error = "Check date, description, amount and debit/credit type against the selected formats.";
                continue;
            }

            row.Date = date;
            row.Amount = amount;
            var key = (date, amount, row.Description.ToUpperInvariant());
            row.Duplicate = TryConsume(known, key) || TryConsume(incompleteDescriptions, (date, amount));
            row.Selected = !row.Duplicate;
        }
    }

    private bool TryAmount(string[] fields, CultureInfo culture, out decimal amount)
    {
        const NumberStyles styles = NumberStyles.Number | NumberStyles.AllowCurrencySymbol | NumberStyles.AllowParentheses;
        if (this.amountMode != "split")
        {
            if (!decimal.TryParse(fields[this.amountColumn], styles, culture, out amount))
            {
                return false;
            }

            if (this.amountMode == "reversed")
            {
                if (amount == decimal.MinValue)
                {
                    return false;
                }

                amount = -amount;
            }
            else if (this.amountMode == "type")
            {
                var type = fields[this.typeColumn].Trim();
                if (amount == decimal.MinValue)
                {
                    return false;
                }

                if (type.Equals("Debit", StringComparison.OrdinalIgnoreCase))
                {
                    amount = -Math.Abs(amount);
                }
                else if (type.Equals("Credit", StringComparison.OrdinalIgnoreCase))
                {
                    amount = Math.Abs(amount);
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        amount = 0;
        var debitText = fields[this.debitColumn];
        var creditText = fields[this.creditColumn];
        if ((!string.IsNullOrWhiteSpace(debitText) && !decimal.TryParse(debitText, styles, culture, out _))
            || (!string.IsNullOrWhiteSpace(creditText) && !decimal.TryParse(creditText, styles, culture, out _)))
        {
            return false;
        }

        var debit = string.IsNullOrWhiteSpace(debitText) ? 0m : decimal.Parse(debitText, styles, culture);
        var credit = string.IsNullOrWhiteSpace(creditText) ? 0m : decimal.Parse(creditText, styles, culture);
        if ((string.IsNullOrWhiteSpace(debitText) && string.IsNullOrWhiteSpace(creditText))
            || (debit != 0 && credit != 0) || debit == decimal.MinValue || credit == decimal.MinValue)
        {
            return false;
        }

        amount = debit != 0 ? -Math.Abs(debit) : Math.Abs(credit);
        return true;
    }

    private async Task ImportAsync()
    {
        if (!Guid.TryParse(this.accountId, out var selectedAccount) || this.isSaving)
        {
            return;
        }

        var selected = this.preview.Where(row => row.Selected && row.Error is null)
            .Select(row => new ImportTransactionRequest(row.Id, row.Date!.Value, row.Amount!.Value, row.Description)).ToArray();
        if (selected.Length == 0)
        {
            this.error = "Select at least one valid row.";
            return;
        }

        this.isSaving = true;
        this.error = null;
        try
        {
            using var response = await this.Http.PostAsJsonAsync("api/v1/ledger/imports", new ImportTransactionsRequest(selectedAccount, selected));
            response.EnsureSuccessStatusCode();
            this.notice = $"Imported {selected.Length} {(selected.Length == 1 ? "transaction" : "transactions")}.";
            this.fileText = null;
            this.records = [];
            this.ClearPreview();
            await this.LoadAsync();
        }
        catch (HttpRequestException)
        {
            this.error = "The import could not be confirmed. Refresh the ledger and check for imported rows before trying again.";
        }
        finally
        {
            this.isSaving = false;
        }
    }

    private sealed class PreviewRow
    {
        public int Number { get; init; }

        public Guid Id { get; init; }

        public DateOnly? Date { get; set; }

        public decimal? Amount { get; set; }

        public string Description { get; set; } = string.Empty;

        public string? Error { get; set; }

        public bool Duplicate { get; set; }

        public bool Selected { get; set; }
    }
}
