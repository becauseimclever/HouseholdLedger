// <copyright file="ImportMappingDetectorTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.ComponentTests;

using HouseholdLedger.Client.Import;
using Xunit;

/// <summary>Verifies automatic CSV mapping for common bank layouts.</summary>
public sealed class ImportMappingDetectorTests
{
    /// <summary>A statement summary is skipped and a signed amount is matched without the running balance.</summary>
    [Fact]
    public void DetectsHeaderAfterSummaryAndSignedAmount()
    {
        var records = CsvReader.Parse(
            "Description,,Summary Amt.\nTotal credits,,\"4,528.07\"\n\nDate,Description,Amount,Running Bal.\n11/01/2026,Zelle,\"1,100.00\",\"457.05\"\n",
            ',');

        var header = ImportMappingDetector.DetectHeaderRecord(records);
        var mapping = ImportMappingDetector.DetectColumns(records, header);

        Assert.Equal(3, header);
        Assert.Equal(new ImportMapping(0, 1, 2, -1, -1, -1, "signed", "MM/dd/yyyy", "en-US"), mapping);
    }

    /// <summary>An amount with a Debit/Credit column and two-digit years is recognized.</summary>
    [Fact]
    public void DetectsAmountWithTypeColumn()
    {
        var records = CsvReader.Parse(
            "Account Number,Transaction Description,Transaction Date,Transaction Type,Transaction Amount,Balance\n1234,Shop,12/16/26,Debit,28.66,168.05\n1234,Pay,12/15/26,Credit,100,196.71",
            ',');

        Assert.Equal(new ImportMapping(2, 1, 4, 3, -1, -1, "type", "MM/dd/yy", "en-US"), ImportMappingDetector.DetectColumns(records, 1));
    }

    /// <summary>Separate debit and credit columns are matched while unrelated columns are ignored.</summary>
    [Fact]
    public void DetectsSplitDebitAndCreditColumns()
    {
        var records = CsvReader.Parse(
            "Account Number,Post Date,Check,Description,Debit,Credit,Status,Balance\n\"5678S90\",12/17/2026,,\"Deposit\",,.99,Posted,855.35\n\"5678S90\",12/17/2026,,\"Fuel\",15.23,,Posted,854.36",
            ',');

        Assert.Equal(new ImportMapping(1, 3, -1, -1, 4, 5, "split", "MM/dd/yyyy", "en-US"), ImportMappingDetector.DetectColumns(records, 1));
    }

    /// <summary>Semicolon files with comma decimals are recognized.</summary>
    [Fact]
    public void DetectsSemicolonDelimiterAndCommaDecimals()
    {
        const string text = "Date;Payee;Amount\n2026-12-01;Bakery;-1.234,56\n2026-12-02;Salary;2.000,00";

        var delimiter = ImportMappingDetector.DetectDelimiter(text);
        var mapping = ImportMappingDetector.DetectColumns(CsvReader.Parse(text, delimiter), 1);

        Assert.Equal(';', delimiter);
        Assert.Equal(new ImportMapping(0, 1, 2, -1, -1, -1, "signed", "yyyy-MM-dd", "de-DE"), mapping);
    }
}
