# Domain logic audit

## Scope

Reviewed grade calculation, grade input parsing and validation, grading collection validation, settings/input page state, and local storage behavior in the source and NUnit tests. The requested `docs/FUNCTIONAL.md` and `docs/ARCHITECTURE.md` are not present in this checkout; `README.md` and `AGENTS.md` were used as available references. No browser tooling was available in this coding session.

## Findings

### D-1 — Out-of-range fractional ratings pass validation

- **Classification/severity:** Confirmed bug, High.
- **Location:** `Grades.Client/RatingInputValidator.cs`, `IsValidNumber`.
- **Reproduction:** Validate `3,50` or `11,75`. Before the fix, the validator returns valid because the fractional alternatives were not grouped with the 4–10 integer-range condition.
- **Expected:** Reject values outside the documented 4–10 rating range. `GradeInputModel.Rating` uses this validator, and `README.md` documents grades from 4 through 10.
- **Actual:** `3,50` and `11,75` are accepted.
- **Correction:** Group the allowed fractional values under the in-range predicate. Added regression cases in `Grades.Tests/GradingValidatorTests.cs`.

### D-2 — Validator accepts exponent syntax the calculation parser rejects

- **Classification/severity:** Confirmed bug, Medium.
- **Location:** `Grades.Client/RatingInputValidator.cs` and `Grades.Client/GradeService.cs` (`ConvertStringToDecimal`).
- **Reproduction:** `4e0` passed `NumberStyles.Any` validation, then failed when `GradeService` parsed it with `NumberStyles.AllowDecimalPoint`.
- **Expected:** Inputs accepted by the form validator must be parseable by the calculation path. The documented notation is a number with a comma decimal fraction (also implemented with dot support), not exponent notation.
- **Actual:** The UI could accept the value and then throw during calculation.
- **Correction:** Restrict the validator's numeric styles to `AllowDecimalPoint`, matching the calculation parser's syntax. Added `4e0` regression coverage.

### D-3 — Minimum category comment disagrees with implementation

- **Classification/severity:** Documentation inconsistency, Low.
- **Location:** `Grades.Client/GradeService.cs`, `ValidateCollection` comment.
- **Reproduction:** A two-item collection totaling 100 is rejected; a three-item collection totaling 100 is accepted. `AGENTS.md` and `README.md` identify the implemented minimum as three.
- **Correction:** Update the misleading comment to say at least three. No behavior change.

### D-4 — Empty save leaves the prior stored collection

- **Classification/severity:** Product decision / technical concern, Medium.
- **Location:** `Grades.Client/StorageService.cs`, `SaveGradingIssues`; `Grades.Client/Pages/Settings.razor`.
- **Reproduction:** Save a non-empty collection, then call `SaveGradingIssues([])`. A later load returns the previously saved collection because empty saves are ignored.
- **Expected/actual:** The API name can suggest replacement, but README explicitly documents that empty saves do not overwrite storage, and the settings UI disables saving invalid/empty collections. Whether an empty configuration should clear persisted data is a product decision, so behavior is preserved.
- **Recommendation:** Decide explicitly whether an empty save means clear; if so, add a deliberate clear operation or change save semantics with compatibility coverage.

### D-5 — Rounding policy is upward to quarter-grade increments

- **Classification/severity:** Product decision, Low.
- **Location:** `Grades.Client/GradeService.cs`, `RoundWeightedAverage`.
- **Observation:** `Ceiling(average / 0.25) * 0.25` rounds every non-quarter result upward. This is internally consistent and uses decimal arithmetic. The source and README describe this policy, but no independent policy requirement defines alternate midpoint behavior. It is not changed.

## Calculation and state checks

- Independently checked weighted example: ratings 8.25 at 40% and 7 at 60% produce `(8.25×40 + 7×60)/100 = 7.5`; the regular average is `(8.25 + 7)/2 = 7.625`. With the documented upward-quarter policy and notation, results display as `7 ½` and `8-`.
- `AverageCalculator` uses decimal arithmetic and sums `value × weight` divided by total weight. For valid settings weights totaling 100, this is mathematically correct; no intermediate rounding affects the returned decimal result. The calculation explanation displays one decimal place only, so it may be less precise than the result used for final rounding.
- The calculator rejects an empty list, but a non-empty all-zero weight list passed directly to it divides by zero. The normal validated settings flow requires a total of 100; direct invalid calls remain a robustness concern rather than a demonstrated reachable UI bug.
- `ValidateCollection` checks item count and total only; `GradingIssue` also has data annotation constraints for required names and 1–100 percentages. Whether service-level validation must duplicate the UI annotations is not specified. Duplicate IDs also have no documented uniqueness rule beyond generated GUIDs.
- Rating values are not stored with the category configuration; changing configuration and reopening `/input` creates fresh blank rating fields. No stale calculated value persistence was found. The calculation view can remain visible after an invalid edit until another valid submit or reset; this is a UI state concern, not altered in this domain-focused fix.
- Storage keeps the existing `grades.app.storage` key and serialized `GradingIssue` shape. Malformed JSON currently propagates a deserialization exception; recovery behavior is unspecified and was not changed.

## Regression tests and verification

- Added invalid cases for `3,25`, `3.50`, `11,75`, and `4e0` to `GradingValidatorTests`.
- Ran the focused tests before the fix: the out-of-range fractional cases and exponent notation failed, confirming reproduction.
- Focused validator and grade service tests: **16 passed**.
- Full solution test suite: **22 passed, 0 failed**.
- Release solution build: **succeeded, 0 warnings, 0 errors**.
- Browser verification was not performed because browser tooling was not available.
