# HouseholdLedger

HouseholdLedger is a self-hosted household transaction tracker. Import bank CSV
files and review transactions from multiple accounts in one place.

## Transactions and CSV import

Create an account, open **Transactions**, and choose a CSV file. Select its
separator, account, header record, date and description columns, amount columns,
date format, and number format. Review the parsed rows before importing. Negative
amounts represent money out and positive amounts represent money in; the mapping
can reverse the sign, use separate debit and credit columns, or use an amount
with a `Debit`/`Credit` type column.

The file must be UTF-8 (or Unicode with a byte-order mark), have a header row,
and contain no more than 10,001 nonblank records, including the header. Header
record numbers exclude blank lines, so select a later header when a statement
has a summary above it. Two-digit years map 00-49 to 2000-2049 and 50-99 to
1950-1999.
Quoted fields and embedded line breaks are supported. Invalid rows are not
imported; explicitly supplied zero amounts are retained, but missing amounts
are invalid. Possible duplicates are unchecked for review, not automatically
discarded; identical-looking transactions can be genuine separate transactions.

The combined view also shows previously recorded expenses and income receipt
allocations. These may overlap imported bank transactions; income allocations
are shown per account, not as bank-confirmed transactions. Imported transactions
and income allocations are also shown on their account page, separately from
the filterable expense history. The calendar's daily net and combined running
balance include all three sources, so overlapping entries are counted twice.
Set each account's opening balance on its account page: it represents the balance
before that account's recorded transactions. The combined balance is unavailable
until every account has an opening balance. Expense classifications and monthly
budget reviews still use recorded expenses only. Imported entries cannot yet be
edited or deleted from the application.
Apply the normal database migrations before using this feature.

## Existing Budgeting Features

Use the calendar to record expenses in four Kakeibo-inspired classifications:
Necessities, Optional, Culture, and Unexpected. Named accounts describe where
money is held, not what it is intended for.

Plan expected monthly income across intended savings and those classifications.
Confirm income only after receiving it, then compare the plan with recorded
actuals. Pay schedules offer editable expectations; they never record receipts,
move money, or change a plan automatically.

Correct or remove mistaken receipts, add optional expense descriptions, and
save what worked plus one intention for next month. Reflection does not require
a completed financial plan. Unsaved monthly intentions have navigation warnings,
and unchanged confirmation retries cannot create duplicate receipts.

The product is a ledger, not a bank-balance or transfer system. Intended savings
is a target, and an unallocated remainder is not evidence of savings achieved.
Changing the display currency changes formatting only, never amount values.

## Technology

- .NET 10 and C# 14
- Standalone Blazor WebAssembly
- ASP.NET Core MVC and OpenAPI
- EF Core, Npgsql, and PostgreSQL at the Infrastructure boundary
- xUnit v3 and bUnit tests
- Owner-only OIDC/Authentik hosting with server-side sessions and antiforgery

The API references, publishes, and serves the Blazor WebAssembly Client as one
hosted application. Any replacement frontend can consume the HTTP/OpenAPI
contract without referencing server implementation assemblies.
Real PostgreSQL integration tests and the package-free Firefox/W3C browser
journeys validate persistence and user workflows in isolated test databases.
Pinned Firefox and geckodriver hashes are enforced. Automated tests must never
use the persistent manual-development database.

Docker/Compose deployment, explicit migrations, health checks, and operator
backup/restore steps are in [Self-Hosted Deployment](docs/development/deployment.md).
The first deployable baseline remains unverified pending real Authentik,
minimum-host/browser acceptance, and remote PR protections; see the
[Delivery Plan](docs/development/delivery-plan.md#implementation-and-evidence).

## Start Contributing

The [Global Requirements](docs/requirements.md) define the shared technology,
architecture, frontend independence, TDD, and testing-pyramid standards.

1. Read [Development Setup](docs/development/setup.md).
2. Review the [Architecture Overview](docs/architecture/overview.md).
3. Run the appropriate layers in [Testing](docs/development/testing.md).
4. Follow the [Contribution Guide](docs/development/contributing.md).

Dependency changes use the proportionate checks in
[Dependency Governance](docs/development/dependency-governance.md). Browser E2E
approval, runtime review, and residual observability limit are recorded in the
[Browser E2E Dependency Review](docs/development/browser-e2e-dependency-review.md).

For known setup failures, see
[Troubleshooting](docs/development/troubleshooting.md). The approved scope and
current outcomes are recorded in the [Feature Index](docs/features/README.md).
