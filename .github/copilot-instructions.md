# Copilot instructions for SuggestionSiteApp

## Build and run

- The solution uses .NET 6 and has two projects: `SuggestionAppUI` (ASP.NET Core server-side Blazor) and `SuggestionAppLibrary` (domain models and MongoDB data access).
- Restore and build the whole solution: `dotnet restore` and `dotnet build -c Release`.
- The CI workflow runs `dotnet restore`, `dotnet build --no-restore -c Release`, and `dotnet test --no-build -c Release --verbosity normal`.
- Build only the web app: `dotnet build SuggestionAppUI/SuggestionAppUI.csproj -c Release`.
- Run locally with HTTPS: `dotnet run --project SuggestionAppUI/SuggestionAppUI.csproj` (launch settings use `https://localhost:7202`).
- Run through Docker: `docker build -f SuggestionAppUI/Dockerfile -t suggestion-app .` or use the Visual Studio `Container (Dockerfile)` launch profile.
- There is currently no test project or test source in the repository. `dotnet test` will therefore not exercise tests until one is added. When tests exist, run one test with `dotnet test <test-project.csproj> --filter "FullyQualifiedName~Namespace.Class.TestMethod"`.
- Do not run formatting or lint commands as a separate project dependency: formatting, nullable analysis, and warnings are controlled by `.editorconfig` and `Directory.Build.props`. `TreatWarningsAsErrors=true` applies to builds.

## Architecture

- `SuggestionAppUI` is the composition root and presentation layer. `Program.cs` calls `RegisterServices.ConfigureServices`, and `RegisterServices.cs` registers authentication, authorization, memory caching, MongoDB, and all data-access services.
- `SuggestionAppLibrary` contains MongoDB-backed implementations and shared models. The UI project references the library project; keep UI-specific DTO/validation types in `SuggestionAppUI/Models` and MongoDB/domain types in `SuggestionAppLibrary/Models`.
- `SuggestionAppLibrary/DataAccess/IDbConnection.cs` exposes one MongoDB database plus the category, status, user, and suggestion collections. `DbConnection.cs` reads `MongoDB` from connection strings and `DatabaseName` from configuration.
- Data access follows interface/implementation pairs such as `ISuggestionData` / `MongoSuggestionData`. Register implementations as singletons in `RegisterServices.ConfigureServices` and inject the interface in Razor components.
- MongoDB document models use `[BsonId]` and `[BsonRepresentation(BsonType.ObjectId)]` for string IDs. Basic nested projections (`BasicUserModel`, `BasicSuggestionModel`) are stored on parent documents instead of embedding full models.
- Suggestion lifecycle state is represented by `ApprovedForRelease`, `Rejected`, and `Archived` flags, plus an optional `SuggestionStatus`. Pending, approved, archived, and rejected lists are derived from these fields in the UI.
- Azure AD/OIDC authentication uses Microsoft Identity Web. Claims are mapped so inbound claim names remain unchanged (`JwtSecurityTokenHandler.DefaultMapInboundClaims = false`), and code looks up the Entra/OIDC object ID using the `oid` claim.
- The `RequireAdmin` authorization policy requires a `jobTitle` claim with value `Admin`. Apply it with `@attribute [Authorize(Policy = "RequireAdmin")]`; use `@attribute [Authorize]` for an authenticated page and `AuthorizeView` for navigation-only UI.

## Repository conventions

- Razor pages are server-side Blazor route components under `SuggestionAppUI/Pages`. Shared layout/navigation components are under `SuggestionAppUI/Shared`, reusable UI components under `SuggestionAppUI/Components`, and UI helpers under `SuggestionAppUI/Helpers`.
- Inject data interfaces with `@inject` and access Blazor authentication through `AuthenticationStateProvider`. The `GetUserFromObjectIdAsync` extension resolves the current `oid` claim to a MongoDB `UserModel`.
- New-user synchronization is important: the UI compares the MongoDB user with `oid`, `email`, `name`, `givenname`, and `surname` claims, creates missing users, and upserts changed records. Preserve this claim-to-user mapping when changing authentication or profile code.
- Category and status collections are cache-aside lists cached for one day. Suggestion lists use shorter one-minute memory-cache entries. Mutations must invalidate the relevant cache key (for example `SuggestionData` and user-specific suggestion caches as applicable).
- Suggestion creation and upvote operations use MongoDB transactions to keep the suggestion/user documents synchronized. Follow the existing session, `WithTransactionAsync` or `StartSessionAsync` patterns rather than adding independent writes.
- Keep the MongoDB connection string, Azure AD credentials, and other environment-specific secrets out of source. `appsettings.json` and `appsettings.Development.json` may contain configuration shape, while local/deployment values belong in user secrets or environment variables. `*.env` is ignored by Git.
- Preserve the C# style in `.editorconfig`: 3-space indentation, CRLF for C# files, file-scoped namespaces, explicit types preferred, interfaces begin with `I`, and private fields begin `_`.
- The UI currently uses `Virtualize` and protected session storage for the suggestion index. Filter state is persisted by field name through `ProtectedSessionStorage`; preserve these names and behaviors unless the feature change explicitly replaces them.
- The GitHub Actions CI workflow is pull-request based and targets `main`; CD builds the `SuggestionAppUI/Dockerfile`, publishes to GHCR, and deploys the immutable image digest to the Azure Web App `SuggestionSiteApp`.
