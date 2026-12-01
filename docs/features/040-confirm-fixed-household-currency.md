# Feature 040: Confirm a Fixed Household Currency

## Status

Status: In progress; legacy-data transition approved 2026-11-01.

- Delivers L01 from the [Delivery Plan](../development/delivery-plan.md).
- Depends on B03 owner authorization. It is not blocked by the still-unverified
  B04 deployment acceptance.
- The current persisted currency is a changeable display preference, not
  authoritative evidence of the denomination used by existing amounts.

## Outcome

The owner confirms one supported currency before recording monetary data. The
application then uses that currency consistently and rejects attempts to
change it.

## Acceptance Criteria

| Criterion | Observable outcome |
| --- | --- |
| AC-01: Explicit first confirmation | Before the first monetary record can be created or imported, the authorized owner chooses a supported named currency and explicitly confirms it. Missing settings are not treated as an implicit USD choice. |
| AC-02: Backend enforcement | The backend rejects monetary writes and imports until currency is confirmed. Hiding or disabling client controls alone is insufficient. Non-financial access needed to sign in, confirm currency, and use the application remains available. |
| AC-03: Immutable selection | The owner can read the confirmed currency but cannot change it through the API or UI. Invalid, generic-display, or unsupported values are rejected. |
| AC-04: Consistent money behavior | Account, transaction, income, plan, and report entry and presentation use the confirmed currency and its supported precision rules. Existing exact decimal validation and calculations remain authoritative. |
| AC-05: Honest failure and recovery | A failed confirmation does not make currency appear confirmed. Concurrent or repeated confirmation attempts cannot silently replace an already confirmed value. |
| AC-06: Legacy-data transition | The approved transition for existing settings and monetary records is implemented without silently converting or reinterpreting amounts. Existing numeric values remain unchanged unless a separately approved migration explicitly says otherwise. |
| AC-07: Keyboard and regression coverage | The owner can complete first-time confirmation using the keyboard. API, application, persistence, component, and hosted journey tests prove enforcement and preserve unrelated theme and authentication behavior. |

## Legacy-Data Transition

Existing installations have stored account, transaction, receipt, schedule, and
plan amounts but no authoritative currency per record. The current display
preference may have changed without changing those values; it must not be
silently treated as their currency.

Approved policy: require the owner to choose and explicitly attest to one
supported named currency for the existing ledger. Preserve every numeric amount
unchanged; do not infer currency from the old setting, convert values, or
rewrite financial records. The application cannot detect historical mixed
currencies; the owner must resolve that separately before attesting.

## Scope Boundaries

- One currency applies to the household ledger; per-account and multi-currency
  support are out of scope.
- The initial supported named choices are USD, CAD, EUR, GBP, and AUD, using
  the application's existing two-decimal amount precision.
- Currency selection does not convert or round stored amounts.
- The generic `XXX` display option is not a real ledger currency.
- Currency changes, exchange rates, bank connectivity, and currency conversion
  are out of scope.
- Do not infer the meaning of existing amounts from the current display label.

## Validation

- Domain and application tests cover supported currencies, explicit
  confirmation, immutable selection, and exact decimal precision boundaries.
- API tests prove unauthorized and invalid attempts fail and monetary writes
  are rejected before confirmation.
- PostgreSQL tests prove the selection persists once, concurrent confirmation
  cannot replace it, and all legacy numeric values are preserved under the
  approved transition.
- Client and hosted browser tests cover first-run selection, keyboard
  confirmation, failure/retry, and existing workflows after confirmation.

## Definition of Done

An authorized owner must explicitly confirm one supported currency before
monetary records can be written. The backend enforces that choice, no interface
or API can change it afterward, existing amounts retain their numeric values,
and the approved legacy-data transition and regression evidence are complete.
