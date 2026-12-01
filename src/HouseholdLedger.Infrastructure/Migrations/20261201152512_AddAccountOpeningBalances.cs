// <copyright file="20261201152512_AddAccountOpeningBalances.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Infrastructure.Migrations;

using Microsoft.EntityFrameworkCore.Migrations;

/// <inheritdoc />
public partial class AddAccountOpeningBalances : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "opening_balance",
            table: "accounts",
            type: "numeric",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_accounts_opening_balance",
            table: "accounts",
            sql: "opening_balance IS NULL OR (abs(opening_balance) <= 9999999999999999.99 AND opening_balance = round(opening_balance, 2))");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_accounts_opening_balance",
            table: "accounts");

        migrationBuilder.DropColumn(
            name: "opening_balance",
            table: "accounts");
    }
}
