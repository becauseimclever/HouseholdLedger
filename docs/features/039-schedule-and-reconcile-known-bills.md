# Feature 039: Schedule and Reconcile Known Bills

## Status

Status: Planned; follow-up to Feature 038, approved 2026-11-01.

- Supports recurring expense expectations described by PERIOD-006.
- Depends on weekly interval support, account tracking, and safe transaction
  edits from the [Delivery Plan](../development/delivery-plan.md).
- Uses a generalized acceptance example: a recurring monthly housing payment
  is expected on a selected day and is externally processed from one selected
  account.

## Outcome

An owner can plan a known recurring bill against its expected date and source
account, see it in the appropriate Kakeibo interval, and reconcile it to the
actual expense without treating an expectation as a posted transaction.

## Acceptance Criteria

| Criterion | Observable outcome |
| --- | --- |
| AC-01: Explicit bill expectation | The owner can create, revise, pause, or resume a monthly bill expectation with a name, expected due day, expected amount, selected account, and owner-selected Kakeibo classification. |
| AC-02: Interval-aware planning | Upcoming bill occurrences appear as expectations in the weekly plan and are assigned by their expected date. They do not change the weekly interval boundaries or the independent pay schedule. |
| AC-03: External autopay stays external | A bill that a bank or service processes automatically remains an expectation in this application. Due-date arrival does not create an expense, alter an account balance, mark the bill paid, or change recorded actuals. |
| AC-04: Reconcile only a real expense | After the owner records the actual expense, they can associate it with the expected occurrence. Reconciliation uses the actual transaction's date, amount, account, and classification; it does not create a second transaction or overwrite the original expectation. |
| AC-05: Differences remain visible | A missing, late, changed, or differently funded payment is shown as unresolved or different from expectation. The application does not silently change the expected amount or account to make the records appear reconciled. |
| AC-06: Safe lifecycle and accessibility | Pausing or revising a schedule does not rewrite past occurrences or actual transactions. Tests cover due dates, interval boundaries, account selection, matching, duplicate prevention, persistence, and complete keyboard operation. |

## Scope Boundaries

- The application plans and tracks bills; it does not initiate, authorize, or
  verify a payment with a bank or biller.
- The expected account describes the planned source only. The actual expense's
  account is authoritative and may differ.
- The owner chooses the Kakeibo classification; the application does not
  assume every housing or recurring bill is a Necessity.
- Bank import, automatic transaction matching, payment credentials, and
  automatic posting are out of scope.
- Historical transactions and already-created expectations are not silently
  rewritten when a schedule changes.

## Validation

- Domain and application tests prove recurring-date generation and that
  expectations cannot affect actual totals or account balances.
- API and persistence tests cover schedule lifecycle, occurrence identity,
  transaction association, changes, and duplicate prevention.
- Component and browser tests cover a monthly bill expected on a selected day,
  an externally processed payment, and explicit reconciliation with a recorded
  expense in the chosen account.
- Tests use generated non-personal data and isolated persistence; existing
  income, weekly review, and expense-recording journeys continue to pass.

## Definition of Done

The owner can see a recurring bill expectation in the correct weekly interval
and reconcile it to one separately recorded actual expense. Neither a due date
nor an external autopay event is represented as an application-recorded actual
without an explicit, persisted transaction.
