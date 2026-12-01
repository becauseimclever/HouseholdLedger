// <copyright file="CsvReader.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Client.Import;

using System.Text;

/// <summary>Reads delimited records, including quoted separators and line breaks.</summary>
public static class CsvReader
{
    /// <summary>Parses a file using the selected delimiter.</summary>
    /// <param name="text">The decoded file contents.</param>
    /// <param name="delimiter">The field separator.</param>
    /// <returns>The records in file order.</returns>
    public static IReadOnlyList<string[]> Parse(string text, char delimiter)
    {
        ArgumentNullException.ThrowIfNull(text);
        var records = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        var closedQuote = false;
        var atFieldStart = true;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (quoted)
            {
                if (character == '"' && index + 1 < text.Length && text[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else if (character == '"')
                {
                    quoted = false;
                    closedQuote = true;
                }
                else
                {
                    field.Append(character);
                }

                continue;
            }

            if (character == '"' && atFieldStart)
            {
                quoted = true;
                atFieldStart = false;
            }
            else if (character == delimiter || character == '\r' || character == '\n')
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
                closedQuote = false;
                atFieldStart = true;
                if (character != delimiter)
                {
                    if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                    {
                        index++;
                    }

                    if (fields.Count > 1 || fields[0].Length > 0)
                    {
                        records.Add(fields.ToArray());
                    }

                    fields.Clear();
                }
            }
            else if (character == '"' || (closedQuote && !char.IsWhiteSpace(character)))
            {
                throw new FormatException("Invalid quoting in the CSV file.");
            }
            else if (!closedQuote)
            {
                field.Append(character);
                atFieldStart = false;
            }
        }

        if (quoted)
        {
            throw new FormatException("A quoted CSV field is not closed.");
        }

        if (field.Length > 0 || fields.Count > 0 || closedQuote)
        {
            fields.Add(field.ToString().Trim());
            records.Add(fields.ToArray());
        }

        return records;
    }
}
