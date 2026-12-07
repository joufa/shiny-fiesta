# Hierarchical grading items

## Status

The domain model supports child configuration, and `GradeService` calculates split items from transient child grade inputs. Settings supports creating a split, editing descriptions, adding and removing children, and converting a split back to a single item. The Arvosanat page supports transient hierarchical grade entry. Persistence compatibility from Tasks 006-A1 through A3 remains in place.

## Approved behavior

- A top-level item may remain single or have two or more children.
- Children have equal relative weights. The parent's percentage remains its weight in the overall configuration.
- A split parent's grade is the arithmetic mean of its valid, non-empty child grades. Missing child grades are excluded; invalid non-empty grades fail validation.
- If every child grade is missing, the parent grade is unavailable and calculation fails with an `InvalidOperationException`.
- Parent averages are not rounded before the existing final weighted and regular average calculations. Those final averages retain the existing upward quarter-grade rounding and letter notation.
- Unsplit items retain their existing calculation behavior.

## Calculation implementation

`GradeInputModel` has an optional transient `SubItems` list. A non-empty list selects split calculation; the parent's own `Rating` is ignored in that mode, so a split parent never contributes both its own grade and child grades. Child ratings are parsed and validated with the existing Finnish grade rules, accepting comma or point decimal notation. `AverageCalculator` computes the child mean without rounding. The resulting parent value is included once in the weighted average with the parent's percentage and once in the parent-level regular average.

A split item with all child ratings blank has no available parent grade. `GradeService.GetGrade` reports this as an `InvalidOperationException`; an invalid supplied child grade reports an `ArgumentException`. The input UI still needs to map these outcomes to per-field and parent-level validation feedback when hierarchical inputs are implemented.

## Persistence and model

`GradingIssue` has an optional `SubItems` collection of `GradingSubItem` configuration objects. Each child has a stable `Guid` identifier and a required description. Null and empty child collections mean single mode; a non-empty collection means split mode, while `HasValidSplit` identifies whether at least two children exist. `EqualSubItemWeight` derives the relative child share; child percentages are not persisted.

The existing `StorageService` serializer persists the complete `GradingIssue` list under the existing `grades.app.storage` key. It includes parent identifiers, names, percentage weights and lock states, plus each configured child's identifier, description and list order. Mixed single and split items are supported. Computed properties (`Mode`, `HasValidSplit` and `EqualSubItemWeight`) are excluded from JSON; child grade values remain transient on `GradeInputModel` and are not persisted.

Null child collections are omitted from JSON; empty child collections serialize as `[]`. Both are interpreted as single mode, as is an absent collection in legacy JSON. Loading does not write or migrate data. An explicit save uses the established JSON shape, preserving the legacy parent properties and key. Editing child descriptions, adding or removing children, and converting a split item to single mode are persisted by saving the updated list.

Example hierarchical representation (alongside an ordinary single item):

```json
[
  {
    "Id": "00000000-0000-0000-0000-000000000001",
    "Name": "Essay",
    "Percentage": 60,
    "Locked": true,
    "SubItems": [
      { "Id": "00000000-0000-0000-0000-000000000011", "Description": "Draft" },
      { "Id": "00000000-0000-0000-0000-000000000012", "Description": "Final" }
    ]
  },
  {
    "Id": "00000000-0000-0000-0000-000000000002",
    "Name": "Quiz",
    "Percentage": 40,
    "Locked": false
  }
]
```

## Settings implementation (Task 006-D2)

Unlocked split items can append children with unique identifiers and parent-based default descriptions. Individual deletion is disabled at the minimum of two children, and the disabled action explains the minimum. The entire split can be removed after native confirmation. Locked parents hide child configuration actions and keep child descriptions read-only. Child descriptions are checked for non-empty values as part of Settings save validation. Child changes use the existing item equality and save snapshot, so unsaved tracking and storage serialization include them. Child count changes do not modify the parent percentage; relative weights remain derived equally.

## Grade input implementation (Task 006-E)

The Arvosanat page displays split children directly under their parent. Child grade fields use the persisted child GUID as their Blazor identity and remain transient. The parent row shows its original overall percentage, calculated unrounded arithmetic mean, and assessment progress. Missing child ratings are excluded from the parent mean. The parent average comes from `GradeService` and contributes once at the configured parent percentage during final calculation. Single items retain their editable field and compact row layout.

The page recalculates on each input event, including while a field remains focused. Missing single grades and child grades are excluded; a split parent uses the arithmetic mean of its valid entered children. A parent with no entered valid grade is excluded from a preliminary weighted average, and remaining parent weights are normalized by their included total. Preliminary and complete results retain the existing upward quarter-grade rounding and notation. A result is complete only when every single grade and every configured child grade is valid. Invalid non-empty values suppress the result and show field feedback; empty values remain neutral while typing. The result area distinguishes empty, preliminary, complete, and invalid states and reports both completed top-level items and included parent weight.

Reset clears transient grades, validation messages, parent averages, result state, and progress without saving or changing the grading configuration. Student grades are never written to browser storage.

## Remaining work

- Task 006-D1 and 006-D2: Settings supports split configuration management and persistence as described above.
- Task 006-F: Browser interaction verification and automated UI coverage, including keyboard navigation, responsive behavior, and field retention.
- Keep explicit saves additive and preserve legacy identifiers, property values, and the storage key.

Browser verification remains future work.
