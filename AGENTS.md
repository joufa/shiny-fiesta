# AI coding agent instructions

## Working approach

- Treat the current source code as the source of truth. Do not infer product behavior from comments when implementation differs.
- Make reasonable implementation decisions without asking for approval on routine choices. Product behavior changes and major architectural changes need explicit justification in the task or proposed change.
- Keep changes focused on the requested task. Preserve existing behavior and compatibility with data already stored by users unless the task specifically requires a migration or behavior change.
- Do not add dependencies, workflows, or unrelated refactors unless requested.

## Important locations

- [Grades.sln](Grades.sln): solution containing the client and tests.
- [Grades.Client/Program.cs](Grades.Client/Program.cs): WebAssembly startup and dependency injection registrations.
- [Grades.Client/App.razor](Grades.Client/App.razor): router and default layout.
- [Grades.Client/Pages/](Grades.Client/Pages/): routed UI. `Home.razor` is `/`, `GradeInput.razor` is `/input`, and `Settings.razor` is `/settings`.
- [Grades.Client/GradeService.cs](Grades.Client/GradeService.cs): category validation and grade calculation.
- [Grades.Client/AverageCalculator.cs](Grades.Client/AverageCalculator.cs): arithmetic and calculation descriptions.
- [Grades.Client/GradingIssue.cs](Grades.Client/GradingIssue.cs): category data model persisted to browser storage.
- [Grades.Client/RatingInputValidator.cs](Grades.Client/RatingInputValidator.cs): rating validation attribute.
- [Grades.Client/StorageService.cs](Grades.Client/StorageService.cs): local storage access and serialization key.
- [Grades.Client/IGuidService.cs](Grades.Client/IGuidService.cs): GUID abstraction and implementation.
- [Grades.Tests/](Grades.Tests/): NUnit regression tests. Find tests by concern (for example `StorageServiceTests.cs`, `AverageCalculatorTests.cs`, `GradeValidatorTests.cs`, and `GradingValidatorTests.cs`).
- [.github/workflows/](.github/workflows/): CI and Azure Static Web Apps deployment definitions.

## Architecture and conventions

- This is a standalone .NET 10 Blazor WebAssembly app; there is no server project or API in the solution.
- UI lives in Razor components under `Pages/`; shared shell components are under `Layout/`.
- Services are registered in `Program.cs` and consumed by pages through Blazor dependency injection. Keep storage, calculation, and UI responsibilities in their existing layers.
- Core types and services mostly use the `Grades` namespace; startup uses `Grades.Client`.
- Nullable reference types and implicit usings are enabled in both project files. Follow existing C# and Razor style and keep validation messages consistent with the app's Finnish UI unless the task specifies otherwise.
- Persisted grading categories use the `GradingIssue` shape and `grades.app.storage` key. Preserve both when changing storage; if a data format change is necessary, explain and implement compatibility deliberately.
- The implemented collection rule is at least three categories totaling exactly 100. Do not rely on contradictory comments.
- Shared visual tokens, CSS conventions, and layout guidance are documented in [docs/UI-DESIGN.md](docs/UI-DESIGN.md). Follow it when making UI changes; keep page redesigns separate from foundational styling work.
- Approved hierarchical grading requirements and a proposed implementation are documented in [docs/features/hierarchical-grading.md](docs/features/hierarchical-grading.md).

## Finding relevant code

Start from the route or visible behavior, then trace its injected interface to the implementation and related tests. Use targeted searches (for example `rg "IStorageService|SaveGradingIssues"`) and inspect only the relevant component, service, model, and tests rather than reading the whole repository. Check `Program.cs` when changing registration or startup behavior, and inspect the workflows when changing build or deployment assumptions.

## Build and validation

Prerequisite: .NET 10 SDK (selected with `global.json`). Run commands from the repository root:

```sh
dotnet restore Grades.sln
dotnet build Grades.sln -c Release
dotnet test Grades.sln -c Release
dotnet run --project Grades.Client/Grades.Client.csproj
dotnet publish Grades.Client/Grades.Client.csproj -c Release
```

For code changes, run the focused relevant tests and the solution test suite when practical; report what was run and any failure that predates the change. Add or update NUnit regression tests for changed logic, validation, persistence, or other behavior. For documentation-only changes, verify links, commands, and claims against the project files, source, and workflows; do not make code changes just to align docs.

## Documentation and scope

- Keep `README.md` and this file synchronized when architecture, commands, persistence, or workflows change.
- Document implemented behavior separately from possible improvements. Do not present proposals as existing functionality.
- Prefer relative links to source files in repository documentation.
- Preserve existing functionality and stored data. Avoid changing product behavior as an incidental part of documentation or maintenance work.
- Keep edits limited to the requested task and summarize material decisions and validation in the final response.
