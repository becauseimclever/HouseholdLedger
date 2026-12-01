# Feature 038: Use a Weekly Kakeibo Cycle and Track Paycheck Distribution

## Status

Status: Planned; approved 2026-11-01.

- Delivers weekly interval, next-interval planning, current-interval reflection,
  independent income expectations, and realized paycheck distribution
  (K01, K03, K04, K06, and K07) from the
  [Delivery Plan](../development/delivery-plan.md).
- Depends on the applicable account, financial-date, safe-edit, and income
  expectation foundations listed there. This specification does not waive
  those prerequisites or claim they are implemented.
- Uses a generalized acceptance scenario: a paycheck is received on Friday,
  allocated across four accounts, and followed by a Sunday-start weekly
  interval whose first review is the next Saturday.

## Outcome

An owner can configure a weekly Kakeibo interval independently of pay dates,
record one actually received paycheck as reconciled account activity across
multiple accounts, and review the first completed week on its Saturday end
date.

## Acceptance Criteria

| Criterion | Observable outcome |
| --- | --- |
| AC-01: Explicit weekly boundaries | The owner chooses a weekly cadence and explicit start date. A Sunday-start interval includes Sunday through Saturday; its first review is available on that Saturday. Current and immediately following intervals show their exact boundaries. |
| AC-02: Planning and reflection remain distinct | Reflection concerns the current interval; planning targets the immediately following interval. Saving either preserves its dates and does not change account activity. Existing monthly plans and reflections remain intact and are not silently rebucketed. |
| AC-03: Pay dates do not control the interval | A Friday receipt or an independent pay schedule does not move, shorten, or reset the Sunday-start interval. Pay schedules remain expectations only. |
| AC-04: Realized paycheck distribution | After confirming money was actually received, the owner can distribute one paycheck across four selected accounts. The allocations reconcile exactly to the receipt; the corresponding account activity uses the supported account-type accounting treatment, is linked to that receipt, and does not count household income more than once. |
| AC-05: Honest actuals and retries | Expected income never changes balances or actuals. An unreceived paycheck cannot be confirmed. Repeating an unchanged confirmation request cannot duplicate the receipt or account activity. Corrections preserve the link and reconcile the corrected actuals. |
| AC-06: First-week review | On the first interval's Saturday end date, the owner can review actual recorded activity for that interval, reflect on it without requiring a complete plan, and see the next interval separately. |
| AC-07: Isolation and accessibility | Automated tests cover exact date boundaries, allocation and account effects, persistence, retry/correction behavior, and the complete keyboard workflow. Fixtures use generated non-personal data and isolated persistence. |

## Scope Boundaries

- The weekly start day is an owner choice; Sunday is the acceptance example, not
  a global default imposed on every household.
- Pay cadence and Kakeibo cadence remain independent.
- A paycheck is one income event with multiple linked account allocations. This
  is not general split-transaction support or an automatic transfer.
- Paycheck allocations become actual account activity only through explicit
  receipt confirmation. A schedule, forecast, or planned allocation does not
  post money.
- This feature does not add bank connectivity, infer savings, or silently
  convert historical monthly data.

## Validation

- Domain and application tests prove interval boundaries, exact allocation
  reconciliation, and single-count income semantics.
- API and PostgreSQL integration tests prove authorization, atomic persistence,
  account effects, idempotent confirmation, and correction behavior.
- Component and browser tests cover setup, the Friday-before-Sunday example,
  recording four allocations, and the first Saturday review after refresh.
- Existing monthly workflows and all affected regression journeys continue to
  pass.

## Definition of Done

The owner can explicitly configure a weekly interval, record a received
paycheck across four accounts without double-counting it, and review the first
completed week on its Saturday boundary. Historical monthly data remains
unchanged, and automated schedules never create actuals.
