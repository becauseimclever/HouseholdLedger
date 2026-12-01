// <copyright file="CsvReaderTests.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.ComponentTests;

using HouseholdLedger.Client.Import;
using Xunit;

/// <summary>Verifies bank CSV parsing.</summary>
public sealed class CsvReaderTests
{
    /// <summary>Quoted delimiters, newlines and escaped quotes stay in their field.</summary>
    [Fact]
    public void ReadsQuotedFieldsAndDifferentLineEndings()
    {
        var rows = CsvReader.Parse("Date;Description;Amount\r\n2026-01-02;\"Shop; \"\"East\"\"\r\nBranch\";-12.34\n", ';');
        Assert.Equal(2, rows.Count);
        Assert.Equal(["2026-01-02", "Shop; \"East\"\r\nBranch", "-12.34"], rows[1]);
    }

    /// <summary>Incomplete or malformed quoted fields must not produce transactions.</summary>
    /// <param name="text">The malformed file contents.</param>
    [Theory]
    [InlineData("Date,Description\n2026-01-02,\"unclosed")]
    [InlineData("Date,Description\n2026-01-02,\"shop\"oops")]
    [InlineData("Date,Description\n2026-01-02,sho\"p")]
    public void RejectsMalformedQuotes(string text)
    {
        Assert.Throws<FormatException>(() => CsvReader.Parse(text, ','));
    }
}
