// <copyright file="ImportMappingDetector.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Import;

using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>Guesses CSV import settings from common bank export layouts so the user only reviews them.</summary>
public static partial class ImportMappingDetector
{
    private const int SampleSize = 50;

    // Unambiguous and US formats come first so 01/02/2026-style values default to month first.
    private static readonly string[] DateFormats =
        ["yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy", "MM/dd/yy", "M/d/yy", "dd/MM/yyyy", "d/M/yyyy"];

    private static readonly char[] Delimiters = [',', ';', '\t', '|'];

    private static readonly CultureInfo DateCulture = CreateDateCulture();

    /// <summary>Chooses the separator that yields the most records sharing a multi-column layout.</summary>
    /// <param name="text">The decoded file contents.</param>
    /// <returns>The detected separator, or a comma when none fits better.</returns>
    public static char DetectDelimiter(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var best = ',';
        var bestScore = 0;
        foreach (var delimiter in Delimiters)
        {
            IReadOnlyList<string[]> records;
            try
            {
                records = CsvReader.Parse(text, delimiter);
            }
            catch (FormatException)
            {
                continue;
            }

            var score = records.Where(record => record.Length > 1)
                .GroupBy(record => record.Length)
                .Select(group => group.Count())
                .DefaultIfEmpty(0)
                .Max();
            if (score > bestScore)
            {
                best = delimiter;
                bestScore = score;
            }
        }

        return best;
    }

    /// <summary>Finds the first record that looks like a transaction header, skipping bank summary preambles.</summary>
    /// <param name="records">The parsed records.</param>
    /// <returns>The 1-based header record number.</returns>
    public static int DetectHeaderRecord(IReadOnlyList<string[]> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        for (var index = 0; index < Math.Min(records.Count - 1, 30); index++)
        {
            var headers = records[index];
            if (headers.Length == records[index + 1].Length
                && Best(headers, DateScore) >= 0
                && (Best(headers, AmountScore) >= 0 || Best(headers, DebitScore) >= 0 || Best(headers, CreditScore) >= 0))
            {
                return index + 1;
            }
        }

        return 1;
    }

    /// <summary>Matches columns and formats for the selected header record.</summary>
    /// <param name="records">The parsed records.</param>
    /// <param name="headerRecord">The 1-based header record number.</param>
    /// <returns>The suggested mapping; unmatched columns are -1.</returns>
    public static ImportMapping DetectColumns(IReadOnlyList<string[]> records, int headerRecord)
    {
        ArgumentNullException.ThrowIfNull(records);
        var headers = records[headerRecord - 1];
        var rows = records.Skip(headerRecord).Where(row => row.Length == headers.Length).Take(SampleSize).ToArray();
        var used = new HashSet<int>();
        var date = Take(headers, DateScore, used);
        var description = Take(headers, DescriptionScore, used);
        var amount = Take(headers, AmountScore, used);
        int debit = -1, credit = -1, type = -1;
        string mode = "signed";
        if (amount >= 0)
        {
            type = Take(headers, TypeScore, used);
            if (type >= 0 && rows.Length > 0 && rows.All(row => IsDebitOrCredit(row[type])))
            {
                mode = "type";
            }
            else
            {
                type = -1;
            }
        }
        else
        {
            debit = Take(headers, DebitScore, used);
            credit = Take(headers, CreditScore, used);
            if (debit >= 0 && credit >= 0)
            {
                mode = "split";
            }
        }

        var amountValues = (mode == "split" ? new[] { debit, credit } : new[] { amount })
            .Where(column => column >= 0)
            .SelectMany(column => rows.Select(row => row[column]))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
        return new ImportMapping(
            date,
            description,
            amount,
            type,
            debit,
            credit,
            mode,
            date >= 0 ? DetectDateFormat(rows.Select(row => row[date])) : null,
            DetectNumberCulture(amountValues));
    }

    private static string? DetectDateFormat(IEnumerable<string> values)
    {
        var samples = values.Where(value => !string.IsNullOrWhiteSpace(value)).ToArray();
        string? best = null;
        var bestCount = 0;
        foreach (var format in DateFormats)
        {
            var count = samples.Count(value => DateOnly.TryParseExact(value, format, DateCulture, DateTimeStyles.None, out _));
            if (count > bestCount)
            {
                best = format;
                bestCount = count;
            }
        }

        return best;
    }

    private static string DetectNumberCulture(IReadOnlyCollection<string> values) =>
        values.Any(value => CommaDecimal().IsMatch(value)) && !values.Any(value => DotDecimal().IsMatch(value))
            ? "de-DE"
            : "en-US";

    private static bool IsDebitOrCredit(string value) =>
        value.Trim().Equals("Debit", StringComparison.OrdinalIgnoreCase)
        || value.Trim().Equals("Credit", StringComparison.OrdinalIgnoreCase);

    private static int Take(string[] headers, Func<string, int> score, HashSet<int> used)
    {
        var column = Best(headers, score, used);
        if (column >= 0)
        {
            used.Add(column);
        }

        return column;
    }

    private static int Best(string[] headers, Func<string, int> score, HashSet<int>? used = null)
    {
        var best = -1;
        var bestScore = 0;
        for (var index = 0; index < headers.Length; index++)
        {
            var value = used?.Contains(index) == true ? 0 : score(Normalize(headers[index]));
            if (value > bestScore)
            {
                best = index;
                bestScore = value;
            }
        }

        return best;
    }

    private static string Normalize(string header) =>
        new(header.ToLowerInvariant().Where(char.IsLetter).ToArray());

    private static int DateScore(string header) => header switch
    {
        "date" or "transactiondate" or "postdate" or "posteddate" or "postingdate" or "bookingdate" => 3,
        _ when header.Contains("date", StringComparison.Ordinal) && !header.Contains("value", StringComparison.Ordinal) => 1,
        _ => 0,
    };

    private static int DescriptionScore(string header) => header switch
    {
        "description" or "transactiondescription" => 4,
        "payee" or "merchant" or "name" or "details" or "transactiondetails" => 3,
        "memo" or "narrative" or "reference" => 2,
        _ when header.Contains("description", StringComparison.Ordinal) => 1,
        _ => 0,
    };

    private static int AmountScore(string header) => header switch
    {
        _ when header.Contains("bal", StringComparison.Ordinal) => 0,
        "amount" or "transactionamount" or "amt" => 3,
        _ when header.Contains("amount", StringComparison.Ordinal) => 1,
        _ => 0,
    };

    private static int DebitScore(string header) => header switch
    {
        "debit" or "debits" or "withdrawal" or "withdrawals" or "moneyout" or "paidout" or "debitamount" => 2,
        _ => 0,
    };

    private static int CreditScore(string header) => header switch
    {
        "credit" or "credits" or "deposit" or "deposits" or "moneyin" or "paidin" or "creditamount" => 2,
        _ => 0,
    };

    private static int TypeScore(string header) => header switch
    {
        "transactiontype" or "type" or "creditdebitindicator" or "debitcredit" or "drcr" => 2,
        _ => 0,
    };

    private static CultureInfo CreateDateCulture()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.DateTimeFormat.Calendar.TwoDigitYearMax = 2049;
        return culture;
    }

    [GeneratedRegex(@",\d{1,2}\)?$")]
    private static partial Regex CommaDecimal();

    [GeneratedRegex(@"\.\d{1,2}\)?$")]
    private static partial Regex DotDecimal();
}
