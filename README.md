# Grades

Grades is a standalone Blazor WebAssembly application for configuring weighted grading categories and calculating a weighted grade from entered ratings. It also shows an unweighted comparison and the weighted calculation steps.

## Current functionality

- At `/settings`, add, edit, lock, and delete grading categories. A valid collection has at least three categories and percentages totaling 100.
- At `/input`, enter a rating for each saved category. Ratings accept grades from 4 through 10, with quarter-step values such as `7,25`. The page displays the weighted result, calculation, and unweighted result.
- Categories are stored in the browser's local storage. There is no server-side API or account-based synchronization in this repository.
- At `/`, choose whether to edit grading settings or enter grades.

## Technology

- .NET 10 / C# with Blazor WebAssembly
- BlazorStrap 5.2 for UI components and Bootstrap styles
- Blazored.LocalStorage 4.5 for browser persistence
- NUnit 5, NUnit3TestAdapter 6, and Moq 4 for tests

BlazorStrap 5.2.104 supports .NET 7 and later, so it remains compatible with .NET 10. Its newer 5.2.105 builds are prereleases and are not used. Bootstrap remains the checked-in Bootstrap 5.1.0 stylesheet under `Grades.Client/wwwroot/css/bootstrap`; it is not a NuGet dependency, and the migration leaves it unchanged to avoid unrelated UI changes. Blazored.LocalStorage remains on its stable 4.5 release, which preserves the existing serialization behavior and local storage key.

## Repository layout

```text
Grades.sln
Grades.Client/       Blazor WebAssembly app, pages, services, and static assets
Grades.Tests/        NUnit tests for calculation, validation, and storage
.github/workflows/   GitHub Actions build/test and Azure Static Web Apps workflows
```

## Architecture

- [Grades.Client/Program.cs](Grades.Client/Program.cs) configures the WebAssembly host and dependency injection. It registers `IGradeService`, `IStorageService`, and `IGuidService` as scoped services, plus Blazored.LocalStorage and BlazorStrap.
- [Grades.Client/App.razor](Grades.Client/App.razor) defines routing and the shared layout.
- [Grades.Client/Pages/Settings.razor](Grades.Client/Pages/Settings.razor) manages grading categories and persistence; [Pages/GradeInput.razor](Grades.Client/Pages/GradeInput.razor) loads categories and collects ratings for calculation. [Pages/Home.razor](Grades.Client/Pages/Home.razor) is the current root page.
- [Grades.Client/GradeService.cs](Grades.Client/GradeService.cs) validates category collections, constructs categories with generated IDs, calculates weighted and regular averages, rounds them upward to quarter-grade increments, and formats the result.
- [Grades.Client/AverageCalculator.cs](Grades.Client/AverageCalculator.cs) calculates averages and produces calculation text. [GradingIssue.cs](Grades.Client/GradingIssue.cs) defines the persisted category model. [RatingInputValidator.cs](Grades.Client/RatingInputValidator.cs) validates rating input.
- [Grades.Client/StorageService.cs](Grades.Client/StorageService.cs) reads and writes the category list; [IGuidService.cs](Grades.Client/IGuidService.cs) provides GUID generation.
- [Grades.Tests/](Grades.Tests/) contains unit tests, including storage, validation, and average calculation tests.

## Prerequisites and local development

Install the .NET 10 SDK. `global.json` selects SDK 10.0.401 or a later feature band. From the repository root:

```sh
dotnet restore Grades.sln
dotnet build Grades.sln -c Release
dotnet run --project Grades.Client/Grades.Client.csproj
dotnet test Grades.sln -c Release
dotnet publish Grades.Client/Grades.Client.csproj -c Release
```

On Windows, you can start the app by double-clicking [`launch.cmd`](launch.cmd) in the repository root. It runs the HTTP development profile and opens the app at `http://localhost:5172`; keep the command window open while using the app, and press Ctrl+C in it to stop the server. You can also start it from a terminal with `launch.cmd`.

The launch settings define HTTP at `http://localhost:5172` and HTTPS at `https://localhost:7221` (also serving HTTP on port 5172). The development server opens a browser when run interactively. Publishing creates static WebAssembly assets under `Grades.Client/bin/Release/net10.0/publish/wwwroot`; the .NET workflow writes them to `build`. Deployment hosting must serve the published assets.

## Data persistence

`StorageService` serializes the list of `GradingIssue` records to the Blazored.LocalStorage key `grades.app.storage`. This is browser local storage scoped to the site origin and browser profile, not a remote database. Data therefore does not automatically move between browsers/devices and may be removed by clearing site data. A missing key loads as an empty list. `SaveGradingIssues` does not overwrite storage when passed a null or empty list. The grading page reads saved categories when initialized; ratings entered for a calculation are not saved by that page.

## CI and deployment

- [The .NET workflow](.github/workflows/dotnet.yml) runs on pushes to `main`: installs .NET 10, restores, builds, tests, installs `wasm-tools`, and publishes the client Release output to `build`.
- [The Azure Static Web Apps workflow](.github/workflows/azure-static-web-apps-ambitious-coast-0f9569303.yml) invokes deployment on pushes to `main` and pull requests targeting `main`; it publishes the client with .NET 10, uploads the published `wwwroot` content, and closes the preview deployment when a pull request closes. Deployment requires the configured Azure token secret.

## Limitations visible in the source

- There is no backend, user account, or cross-device data sync.
- Browser viewport and accessibility-tree verification could not be completed in the final UI review because the browser access host was unavailable. Source-level review confirmed labels and named actions, and identified 32px settings actions and English validation errors; both were corrected. The delete and lock actions now have 44px targets, and rating validation messages are Finnish.
- The settings validator requires at least three categories despite a comment in `GradeService` saying `at least 2`. The implemented condition is authoritative.
- Empty category lists are not persisted by `StorageService`, so saving an empty list does not clear a previously stored list.
