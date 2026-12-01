// <copyright file="20261201052814_AllowZeroImportedAmounts.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Infrastructure.Migrations;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

/// <inheritdoc />
public partial class AllowZeroImportedAmounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_imported_transactions_amount",
            table: "imported_transactions");

        migrationBuilder.AddCheckConstraint(
            name: "ck_imported_transactions_amount",
            table: "imported_transactions",
            sql: "abs(amount) <= 9999999999999999.99 AND amount = round(amount, 2)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_imported_transactions_amount",
            table: "imported_transactions");

        migrationBuilder.AddCheckConstraint(
            name: "ck_imported_transactions_amount",
            table: "imported_transactions",
            sql: "amount <> 0 AND abs(amount) <= 9999999999999999.99 AND amount = round(amount, 2)");
    }
}
