# Learning guide: ASP.NET Core for a Laravel developer

This guide walks through how Streetlight Reports was built, one step at a time, and compares
each part with what you already know from Laravel. Read it alongside the code: every section
names the files it is talking about.

## Contents

1. [Laravel to ASP.NET Core at a glance](#1-laravel-to-aspnet-core-at-a-glance)
2. [Creating the project](#2-creating-the-project)
3. [Program.cs: the whole app wiring on one page](#3-programcs-the-whole-app-wiring-on-one-page)
4. [Configuration and secrets](#4-configuration-and-secrets)
5. [C# for PHP developers](#5-c-for-php-developers)
6. [The domain model](#6-the-domain-model)
7. [The database with EF Core](#7-the-database-with-ef-core)
8. [Razor Pages](#8-razor-pages)
9. [Validation and the GOV.UK error pattern](#9-validation-and-the-govuk-error-pattern)
10. [Staff accounts with ASP.NET Core Identity](#10-staff-accounts-with-aspnet-core-identity)
11. [The JSON API](#11-the-json-api)
12. [Security: where each defence lives](#12-security-where-each-defence-lives)
13. [Accessibility: what the markup is doing](#13-accessibility-what-the-markup-is-doing)
14. [The front end without a framework](#14-the-front-end-without-a-framework)
15. [Testing](#15-testing)
16. [Interview talking points](#16-interview-talking-points)
17. [Practice exercises](#17-practice-exercises)
18. [Iteration 2: adding maps](#18-iteration-2-adding-maps)

---

## 1. Laravel to ASP.NET Core at a glance

| Laravel | ASP.NET Core (in this project) |
| --- | --- |
| `composer.json`, Packagist | `StreetlightReports.csproj`, NuGet |
| `composer create-project laravel/laravel` | `dotnet new web` (empty) or `dotnet new webapp` (Razor Pages) |
| `php artisan serve` | `dotnet run` (or `dotnet watch` for hot reload) |
| `php artisan ...` | The `dotnet` CLI, plus tools such as `dotnet ef` |
| `.env` and `config/*.php` | `appsettings.json`, `appsettings.Development.json`, User Secrets, environment variables |
| `bootstrap/app.php` and service providers | `Program.cs` |
| The service container | The built-in dependency injection container |
| Middleware stack | Middleware pipeline: the `app.Use...()` calls in `Program.cs` |
| `routes/web.php` + controller + Blade view | A Razor Page: `Pages/Report/Index.cshtml` (view) + `Index.cshtml.cs` (PageModel) |
| `routes/api.php` | Minimal APIs: `app.MapGet(...)`, `app.MapPost(...)` in `Api/ReportsApi.cs` |
| Blade `{{ $street }}` | Razor `@street` (HTML-encoded, so safe from XSS) |
| Blade `{!! $html !!}` | `@Html.Raw(html)` (never use it with user input) |
| `@csrf` | Automatic: the form tag helper adds a hidden `__RequestVerificationToken` |
| `layouts/app.blade.php`, `@yield`, `@section` | `Pages/Shared/_Layout.cshtml`, `@RenderBody()`, `@RenderSectionAsync()`, `@section` |
| `@include('partials.x')` | `<partial name="_ErrorSummary" model="..." />` |
| Blade components (`<x-alert />`) | Tag helpers (`<pixel-sprite />`) and view components |
| Form Request `rules()` | Validation attributes on a class: `[Required]`, `[StringLength(100)]` |
| `$errors` | `ModelState` |
| `old('street')` | Automatic: `asp-for` refills fields from the posted model |
| `$fillable` / `$guarded` | Bind a dedicated input class (`ReportInput`), never the database entity |
| `redirect()->with('message', ...)` | `TempData["Success"] = ...` |
| Eloquent model | EF Core entity: a plain class such as `FaultReport` |
| Database connection and model registry | `DbContext` (`Data/AppDbContext.cs`) |
| `FaultReport::where(...)->get()` | `db.FaultReports.Where(...).ToListAsync()` (LINQ) |
| `->with('statusChanges')` | `.Include(r => r.StatusChanges)` |
| `$casts` | Value conversions, such as `.HasConversion<string>()` |
| Local query scopes | Extension methods on `IQueryable<T>` (`Services/ReportQueries.cs`) |
| `php artisan make:migration` | `dotnet ef migrations add Name` (generated from your classes) |
| `php artisan migrate` | `dotnet ef database update`, or `Database.MigrateAsync()` at startup |
| Seeders | `Data/DemoDataSeeder.cs` |
| Breeze or Fortify | ASP.NET Core Identity |
| `Auth::attempt()` | `SignInManager.PasswordSignInAsync()` |
| `auth` middleware on a route group | `options.Conventions.AuthorizeFolder("/Staff", policy)` |
| Gates and policies | Authorization policies (`AddPolicy("StaffOnly", ...)`) |
| `throttle` middleware | The rate limiting middleware (`Infrastructure/RateLimiting.cs`) |
| API Resources | Record types that define the JSON (`Api/ApiModels.cs`) |
| `$this->post('/report', [...])->assertRedirect()` | xUnit with `WebApplicationFactory` |
| `RefreshDatabase` | A fresh SQLite file for each test class |

---

## 2. Creating the project

These are the commands that built the skeleton. Run `dotnet --help` or `dotnet new list` to explore further.

```bash
git init -b main
dotnet new gitignore                         # the standard .NET .gitignore
dotnet new globaljson --sdk-version 10.0.100 --roll-forward latestFeature
dotnet new sln -n StreetlightReports          # a solution groups projects (.slnx in .NET 10)
dotnet new web   -n StreetlightReports       -o src/StreetlightReports
dotnet new xunit -n StreetlightReports.Tests -o tests/StreetlightReports.Tests
dotnet sln add src/StreetlightReports tests/StreetlightReports.Tests

cd src/StreetlightReports
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.15
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.15
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 10.0.15
dotnet add package Microsoft.AspNetCore.OpenApi --version 10.0.15
dotnet user-secrets init                     # adds a UserSecretsId to the .csproj

cd ../..
dotnet new tool-manifest                     # like a composer.json for CLI tools
dotnet tool install dotnet-ef --version 10.0.15
```

**Why pin `--version 10.0.15`?** The newest packages on NuGet are 11.0, which need the .NET 11 SDK.
This project targets .NET 10, the **long-term support (LTS)** release: three years of security fixes,
which is what councils and most employers standardise on. Package versions must match the framework
version, so they are pinned. Upgrading later means changing `<TargetFramework>` to `net11.0` and
bumping the package versions.

Commands you will use every day:

| Command | Laravel equivalent |
| --- | --- |
| `dotnet run --project src/StreetlightReports` | `php artisan serve` |
| `dotnet watch --project src/StreetlightReports` | `npm run dev`-style hot reload |
| `dotnet build` | (no equivalent: C# is compiled, so type errors appear here) |
| `dotnet test` | `php artisan test` |
| `dotnet ef migrations add AddLocation --project src/StreetlightReports --output-dir Data/Migrations` | `php artisan make:migration` |
| `dotnet ef database update --project src/StreetlightReports` | `php artisan migrate` |
| `dotnet list package --vulnerable --include-transitive` | `composer audit` |

---

## 3. Program.cs: the whole app wiring on one page

[`src/StreetlightReports/Program.cs`](../src/StreetlightReports/Program.cs) does the jobs of
Laravel's `bootstrap/app.php`, the service providers, the middleware stack and the route files.
It reads top to bottom in four parts.

### Part 1: services (dependency injection)

```csharp
builder.Services.AddDbContext<AppDbContext>(...);       // the database
builder.Services.AddIdentity<IdentityUser, IdentityRole>(...);
builder.Services.AddRazorPages(...);
builder.Services.AddScoped<FaultReportService>();       // our own class
```

Registering a service means "when something asks for this type, here is how to make one".
Then any class can ask for it in its constructor, exactly like type-hinting in Laravel:

```csharp
public class IndexModel(FaultReportService reports) : PageModel   // injected for you
```

Each service has a **lifetime**:

| ASP.NET Core | Meaning | Laravel |
| --- | --- | --- |
| `AddSingleton` | One instance for the whole app (`TimeProvider`) | `$this->app->singleton()` |
| `AddScoped` | One instance per HTTP request (`AppDbContext`, `FaultReportService`) | `$this->app->scoped()` |
| `AddTransient` | A new instance every time it is asked for | `$this->app->bind()` |

`DbContext` is scoped on purpose: everything in one request shares one connection and one
unit of work, which is thrown away when the request ends.

### Part 2: startup tasks

```csharp
await app.PrepareDatabaseAsync();   // migrate, then seed (Data/DatabaseSetup.cs)
```

### Part 3: the middleware pipeline

Each request passes down this list in order, and the response comes back up through it:

```csharp
app.UseExceptionHandler("/error");     // catch crashes (production only)
app.UseFriendlyStatusCodePages();      // 404/429 pages for people, JSON for the API
app.UseHttpsRedirection();
app.UseSecurityHeaders();              // our own middleware: CSP and friends
app.UseRouting();                      // work out which endpoint will handle the request
app.UseRateLimiter();                  // needs routing first, to know which policy applies
app.UseAuthentication();               // who are you? (reads the sign-in cookie)
app.UseAuthorization();                // are you allowed? (needs authentication first)
```

Order matters for the same reasons as in Laravel. Authorization cannot run before
authentication, and the rate limiter must come after routing because each endpoint chooses
its own policy.

### Part 4: endpoints

```csharp
app.MapStaticAssets();     // CSS, JS and fonts, fingerprinted and compressed at build time
app.MapRazorPages();       // every .cshtml page with an @page directive
app.MapReportsApi();       // our /api/reports endpoints
app.MapOpenApi();          // /openapi/v1.json
```

---

## 4. Configuration and secrets

Configuration is layered. Later sources override earlier ones:

1. `appsettings.json`: shared settings, committed to Git
2. `appsettings.Development.json`: overrides when `ASPNETCORE_ENVIRONMENT=Development`
3. **User Secrets**: development only, stored outside the repository
4. Environment variables, using a double underscore for nesting: `DemoStaff__Password`
5. Command-line arguments

Laravel puts secrets in `.env`, which must never be committed. In .NET, User Secrets play that
role on a developer's machine. The file lives at
`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`, nowhere near the repository, so
it cannot be committed by accident:

```bash
dotnet user-secrets set "DemoStaff:Password" "a-long-passphrase" --project src/StreetlightReports
dotnet user-secrets list --project src/StreetlightReports
```

On a server you would set an environment variable (`DemoStaff__Password`) or use a vault such as
Azure Key Vault. Code reads every source the same way: `configuration["DemoStaff:Password"]`.

Settings in [`appsettings.json`](../src/StreetlightReports/appsettings.json): the connection
string, whether to seed demo data, the demo staff email (not the password) and the rate limits.
`appsettings.Development.json` turns on SQL logging, so you can watch EF Core's queries in the console.

---

## 5. C# for PHP developers

| PHP | C# | Notes |
| --- | --- | --- |
| `$street = 'Garratt Lane';` | `var street = "Garratt Lane";` | `var` infers the type, but it is fixed: `street` is a `string` forever. |
| `?string $note` | `string? note` | Nullable goes after the type. The compiler warns if you might use a null. |
| `public function __construct(private Foo $foo)` | `class Bar(Foo foo)` | C# 12 primary constructors, like PHP 8 constructor promotion. |
| `public string $street;` | `public string Street { get; set; }` | A property. `{ get; private set; }` means only the class can change it. |
| `final class` | `sealed class` | |
| `readonly class` with promoted properties | `record ReportSummary(string Reference, ...)` | Immutable data with value equality. |
| `enum Status: string { case Received = 'received'; }` | `enum ReportStatus { Received = 1, ... }` | |
| `match ($status) { ... }` | `status switch { ... }` | A switch expression; see `Domain/ReportStatus.cs`. |
| `fn ($r) => $r->status === $wanted` | `r => r.Status == wanted` | Lambdas, used everywhere in LINQ. |
| `$report?->street` | `report?.Street` | Null-safe access. `??` works the same in both. |
| `"Report {$ref}"` | `$"Report {reference}"` | String interpolation. |
| heredoc / nowdoc | `"""` raw string literals | Used for the pixel art in `PixelArt/SpriteLibrary.cs`. |
| `#[Required]` | `[Required]` | Attributes. |
| `instanceof` | `is` | `if (Model.Report is not { } report)` checks and unwraps in one go. |
| `$collection->filter()->map()` | `.Where(...).Select(...)` | LINQ, which is similar to Laravel collections. |
| (none) | `async Task<T>` / `await` | Waits for I/O without blocking a thread. |
| (none) | `List<FaultReport>` | Generics: the compiler enforces what a collection holds. |
| (none) | `value!` | The "null-forgiving" operator: "trust me, this is not null". Use sparingly. |
| (none) | `report.Status.DisplayName()` | An extension method: a static method that reads like an instance method. |

Methods that end in `Async` return a `Task`, so you `await` them. Most take a `CancellationToken`,
which ASP.NET Core cancels if the browser disconnects, so the database stops working on an
abandoned request.

---

## 6. The domain model

Files: [`Domain/`](../src/StreetlightReports/Domain/)

`FaultReport` and `StatusChange` are plain C# classes. EF Core maps them to tables, as Eloquent
does with models, but they do not inherit from any framework class.

The important rule lives in one method:

```csharp
public ReportStatus Status { get; private set; }   // nothing outside the class can set it

public StatusChange MoveTo(ReportStatus next, string changedBy, string? note, DateTime nowUtc)
{
    if (!CanMoveTo(next)) throw new InvalidOperationException(...);
    var change = new StatusChange { FromStatus = Status, ToStatus = next, ... };
    StatusChanges.Add(change);   // the history row
    Status = next;               // the current status
    LastUpdatedAtUtc = nowUtc;
    return change;
}
```

Because the setter is private, there is no way to change a status without writing a history row.
In Laravel you might guard the attribute and add a `moveTo()` method to the model; the idea is the same.

The report stores its **current** status as well as the full history. Strictly, the current status
could be worked out from the latest history row, but storing it makes the queue's "filter by status"
a simple indexed `WHERE`. Both are saved in one `SaveChanges`, so they cannot drift apart.

`ReferenceGenerator` uses `RandomNumberGenerator.GetString`, which is cryptographically random.
`Random` would be predictable.

---

## 7. The database with EF Core

This is where your MySQL and SQLite experience carries straight over.

### The DbContext

[`Data/AppDbContext.cs`](../src/StreetlightReports/Data/AppDbContext.cs) is the gateway to the
database. `DbSet<FaultReport> FaultReports` is the equivalent of `FaultReport::query()`. It
inherits from `IdentityDbContext`, which adds Identity's seven tables (`AspNetUsers`,
`AspNetRoles`, `AspNetUserRoles` and so on).

`OnModelCreating` configures the schema in code (the "fluent API"). This is where the decisions
a DBA would care about are made:

```csharp
report.HasIndex(r => r.Reference).IsUnique();                  // unique index
report.Property(r => r.FaultType).HasConversion<string>();      // store "LightOut", not 1
report.HasIndex(r => new { r.Status, r.CreatedAtUtc });        // composite index for the queue
report.HasMany(r => r.StatusChanges).WithOne()
      .HasForeignKey(c => c.FaultReportId)
      .OnDelete(DeleteBehavior.Cascade);                       // one-to-many, cascade delete
report.Property(r => r.Status).IsConcurrencyToken();           // see "optimistic concurrency"
```

**Enums as text**: a row reads `InProgress` rather than `2`, so the table makes sense in any SQL
client, and reordering the enum later cannot silently change the meaning of existing rows. The
cost is a few extra bytes per row.

### Migrations

Laravel migrations are hand-written. EF Core **generates** them by comparing your classes with a
snapshot of the last migration:

```bash
dotnet ef migrations add InitialCreate --project src/StreetlightReports --output-dir Data/Migrations
dotnet ef migrations script --project src/StreetlightReports     # show the SQL without running it
dotnet ef database update --project src/StreetlightReports       # apply pending migrations
dotnet ef migrations remove --project src/StreetlightReports     # undo the last, unapplied one
```

Always read a generated migration before committing it. This is part of the SQL that
`InitialCreate` produced:

```sql
CREATE TABLE "FaultReports" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_FaultReports" PRIMARY KEY AUTOINCREMENT,
    "Reference" TEXT NOT NULL,
    "StreetName" TEXT NOT NULL,
    "Landmark" TEXT NOT NULL,
    "LampPostNumber" TEXT NULL,
    "FaultType" TEXT NOT NULL,
    "Description" TEXT NULL,
    "Status" TEXT NOT NULL,
    "CreatedAtUtc" TEXT NOT NULL,
    "LastUpdatedAtUtc" TEXT NOT NULL
);

CREATE TABLE "StatusChanges" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_StatusChanges" PRIMARY KEY AUTOINCREMENT,
    "FaultReportId" INTEGER NOT NULL,
    "FromStatus" TEXT NULL,
    "ToStatus" TEXT NOT NULL,
    "ChangedAtUtc" TEXT NOT NULL,
    "ChangedBy" TEXT NOT NULL,
    "Note" TEXT NULL,
    CONSTRAINT "FK_StatusChanges_FaultReports_FaultReportId" FOREIGN KEY ("FaultReportId")
        REFERENCES "FaultReports" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_FaultReports_Reference" ON "FaultReports" ("Reference");
CREATE INDEX "IX_FaultReports_Status_CreatedAtUtc" ON "FaultReports" ("Status", "CreatedAtUtc");
CREATE INDEX "IX_StatusChanges_FaultReportId_ChangedAtUtc" ON "StatusChanges" ("FaultReportId", "ChangedAtUtc");
```

Things to notice:

- `string?` (nullable in C#) became `NULL`; `string` became `NOT NULL`.
- **SQLite ignores length limits.** `HasMaxLength(100)` becomes plain `TEXT` here, but it would be
  `nvarchar(100)` on SQL Server. On SQLite, the `[StringLength]` validation rules are what keep
  data short.
- There is no separate index on `FaultReportId`: the composite index starts with that column, so
  it already serves foreign key lookups.

In development, this app applies migrations when it starts (`Data/DatabaseSetup.cs`). With
several servers in production, you would instead run `dotnet ef migrations script --idempotent`
from the deployment pipeline, so two instances never race to migrate the same database.

### Queries become SQL

LINQ builds a query; nothing runs until you call something like `ToListAsync()`. That is the
same as Eloquent, where nothing runs until `->get()`. This query from the staff queue
([`Pages/Staff/Index.cshtml.cs`](../src/StreetlightReports/Pages/Staff/Index.cshtml.cs)):

```csharp
var query = db.FaultReports.AsNoTracking().Matching(Search);
if (Status is { } wanted)
{
    query = query.Where(r => r.Status == wanted);
}

Reports = await query
    .OrderByDescending(r => r.CreatedAtUtc)
    .Select(r => new QueueRow(r.Reference, r.StreetName, r.Landmark, r.FaultType, r.Status, r.CreatedAtUtc))
    .ToListAsync(cancellationToken);
```

became this SQL, copied from the development console log:

```sql
SELECT "f"."Reference", "f"."StreetName", "f"."Landmark", "f"."FaultType", "f"."Status", "f"."CreatedAtUtc"
FROM "FaultReports" AS "f"
WHERE ("f"."Reference" LIKE @pattern ESCAPE '\' OR "f"."StreetName" LIKE @pattern ESCAPE '\'
       OR "f"."Landmark" LIKE @pattern ESCAPE '\') AND "f"."Status" = @wanted
ORDER BY "f"."CreatedAtUtc" DESC
```

- **Values are always parameters** (`@pattern`, `@wanted`), never pasted into the SQL, so SQL
  injection is not possible.
- **`Select` keeps the query narrow.** Only the six columns the page needs are read; the
  description is not.
- **`LIKE` rather than `Contains`.** EF Core turns `string.Contains` into SQLite's `instr()`, which
  is case-sensitive. `LIKE` ignores case in SQLite, so "balham" finds "Balham High Road". The
  search text is escaped so a `%` typed by a user is not treated as a wildcard.
- **`AsNoTracking()`** tells EF Core not to keep watching these objects for changes, which is
  cheaper for read-only pages.

The tab counts are a single `GROUP BY`:

```csharp
db.FaultReports.GroupBy(r => r.Status).Select(g => new { Status = g.Key, Count = g.Count() })
```

```sql
SELECT "f"."Status", COUNT(*) AS "Count" FROM "FaultReports" AS "f" GROUP BY "f"."Status"
```

**Eager loading** avoids the N+1 problem in the same way as `with()`:
`.Include(r => r.StatusChanges)` loads a report and its history in one query. EF Core never
lazy-loads unless you add a package for it, so you cannot cause N+1 queries by accident.

### Transactions and the unit of work

EF Core watches the objects it loaded. `SaveChangesAsync()` works out every `INSERT` and `UPDATE`
needed and runs them **in one transaction**. In `FaultReportService.SubmitAsync`, the report and
its first history row are saved together or not at all.

### Optimistic concurrency

If two staff members open the same report and both press "Mark as in progress", the second
click must not create a duplicate change (the "lost update" problem). Two defences work together:

1. The form posts the status the staff member could see (`Update.ExpectedStatus`). If the report
   has moved on since, the service does nothing and shows a message.
2. `Status` is a **concurrency token**, so EF Core adds the original value to the `WHERE` clause:

```sql
UPDATE "FaultReports" SET "LastUpdatedAtUtc" = @p0, "Status" = @p1
WHERE "Id" = @p2 AND "Status" = @p3
RETURNING 1;
```

If another request changed the status between our read and our write, no row matches, EF Core
throws `DbUpdateConcurrencyException`, and the service reports a conflict rather than overwriting.

### Dates and time zones

Every time is stored in **UTC** (`CreatedAtUtc`) and converted to UK time only for display
(`Infrastructure/UkTime.cs`), so the clocks changing in March and October never corrupt the data.
SQLite has no date type and stores dates as text (`2026-11-28 21:14:00`), and EF Core reads them
back without a time zone. The small converter at the bottom of `AppDbContext.cs` labels them as UTC,
which is why the API's JSON dates end in `Z`.

### SQLite now, SQL Server later

The job advert mentions SQL Server. Switching means adding the
`Microsoft.EntityFrameworkCore.SqlServer` package, changing `UseSqlite` to `UseSqlServer`,
changing the connection string, and creating a fresh migration. The queries stay the same.
One difference to remember: SQL Server's default collation is case-insensitive, so `=` and `LIKE`
already ignore case.

### Looking inside the database

The file is `src/StreetlightReports/App_Data/streetlights.db`. Open it with
[DB Browser for SQLite](https://sqlitebrowser.org/) or the VS Code "SQLite Viewer" extension, and try:

```sql
SELECT r.Reference, r.StreetName, c.FromStatus, c.ToStatus, c.ChangedAtUtc, c.ChangedBy
FROM FaultReports r
JOIN StatusChanges c ON c.FaultReportId = r.Id
ORDER BY r.Reference, c.ChangedAtUtc;
```

---

## 8. Razor Pages

### A page is two files

| File | Job | Laravel equivalent |
| --- | --- | --- |
| `Pages/Report/Index.cshtml` | HTML with Razor syntax | A Blade view |
| `Pages/Report/Index.cshtml.cs` | The `PageModel`: handlers and data | A controller with only this page's actions |

Razor Pages suit form-based services, because each screen keeps its view and logic side by side.
ASP.NET Core also has MVC controllers, which look much more like Laravel controllers and are
useful when many actions share one controller.

### Routing

The URL is set at the top of the view, not in a routes file:

```cshtml
@page "/report"
@page "/staff/reports/{reference}"     @* {reference} becomes a handler parameter *@
```

### Handlers

```csharp
public void OnGet() { }                                      // GET /report

public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)   // POST /report
{
    if (!ModelState.IsValid) return Page();                  // show the form again with errors
    var report = await reports.SubmitAsync(Input, cancellationToken);
    TempData[ConfirmationModel.ReferenceKey] = report.Reference;
    return RedirectToPage("Confirmation");                   // Post/Redirect/Get
}
```

Return values: `Page()` renders the view, `RedirectToPage(...)` redirects,
`NotFound()` gives a 404, and `LocalRedirect(url)` redirects only within this site.

### Model binding

```csharp
[BindProperty(Name = "Input")]
public ReportInput Input { get; set; } = new();
```

On a POST, ASP.NET Core fills `Input` from form fields named `Input.StreetName`,
`Input.Landmark` and so on, then runs the validation attributes. Only `ReportInput`'s properties
can be filled, so extra fields such as `Status=Resolved` are ignored. This prevents over-posting,
the same problem Laravel solves with `$fillable`. A test proves it.

Two details:

- `[BindProperty]` only binds on POST unless you add `SupportsGet = true`, which the queue's
  `?status=` and `?q=` filters use.
- **The `Name = "Input"` gotcha.** A test found this. With a plain `[BindProperty]`, a post that
  contains no `Input.*` fields at all makes ASP.NET Core fall back to an empty prefix. The
  validation errors then appear under `StreetName` instead of `Input.StreetName`, so the page
  shows "Error:" in its title but an empty error summary. Naming the prefix explicitly turns the
  fallback off.

### Razor syntax

```cshtml
@Model.Report.StreetName                 @* output, HTML-encoded *@
@{ var next = report.Status.Next(); }    @* a block of C# *@
@if (next is { } nextStatus) { ... }     @* control flow, like @if in Blade *@
@foreach (var row in Model.Reports) { }
@* a comment, like {{-- --}} in Blade *@
<input aria-invalid="@(error is null ? null : "true")" />   @* null leaves the attribute out *@
<input checked="@(Model.Input.FaultType == faultType)" />   @* true gives checked="checked" *@
```

### Tag helpers

Tag helpers are attributes and elements that run on the server:

```cshtml
<label asp-for="Input.StreetName">Street name</label>    @* sets for="Input_StreetName" *@
<input asp-for="Input.StreetName" />                     @* id, name, value and type *@
<a asp-page="/Staff/Report" asp-route-reference="@row.Reference">   @* builds the URL *@
<form method="post">                                     @* adds the anti-forgery token *@
```

They are enabled in `Pages/_ViewImports.cshtml`, which also adds `using` lines for every view.
`_ViewStart.cshtml` sets the layout for every page.

### Layouts, sections and partials

`Pages/Shared/_Layout.cshtml` is the master page. `@RenderBody()` is where each page goes, as with
`@yield('content')`. Pages can fill optional sections: the start page fills `Hero`, and form
pages fill `BackLink`. Partials (`_ErrorSummary`, `_StatusTag`, `_Flash`) are reusable snippets.

### Post/Redirect/Get and TempData

After a successful POST, the app redirects to a GET page. Refreshing the confirmation page
then cannot send the report twice. TempData carries the reference across the redirect, like
`session()->flash()`. It is stored in a cookie encrypted by ASP.NET Core's Data Protection system,
so it cannot be read or changed by the user.

---

## 9. Validation and the GOV.UK error pattern

The rules are attributes on [`Services/ReportInput.cs`](../src/StreetlightReports/Services/ReportInput.cs):

```csharp
[Required(ErrorMessage = "Enter the name of the street")]
[StringLength(100, ErrorMessage = "Street name must be 100 characters or fewer")]
public string? StreetName { get; set; }

[Required(ErrorMessage = "Select what is wrong with the light")]
[EnumDataType(typeof(Domain.FaultType), ErrorMessage = "Select what is wrong with the light")]
public FaultType? FaultType { get; set; }
```

**Why is `FaultType` nullable?** A non-nullable enum always has a value (its default), so
`[Required]` could never fail and a missing answer would quietly become "Light out". This
catches out many people new to C#. `[EnumDataType]` rejects numbers that are not real options.

The same class validates the web form (through `ModelState`) and the JSON API (through
`AddValidation()`), so the rules exist in exactly one place.

How the errors are shown follows the GOV.UK Design System:

- An **error summary** at the top, listing problems in field order, with links to each field
  (`Pages/Shared/_ErrorSummary.cshtml`). `site.js` moves focus to it.
- An **inline message** above each field, linked with `aria-describedby`, so screen readers read
  it with the label.
- **"Error: "** at the start of the page title.
- Messages say what to do ("Enter the name of the street"), not what went wrong ("Field invalid").
- `novalidate` on the form switches off browser error bubbles. Many people find them hard to
  read, and they look different in every browser.

`ModelState.ErrorFor("Input.StreetName")` (`Infrastructure/FormHelpers.cs`) works like
`$errors->first('street_name')`.

---

## 10. Staff accounts with ASP.NET Core Identity

Identity is set up in `Program.cs` with `AddIdentity<IdentityUser, IdentityRole>()` and stores
everything through `AppDbContext`.

- **No registration page.** The usual Identity UI includes self-registration, which would let
  anyone become staff. This app has its own sign-in page
  ([`Pages/Staff/SignIn.cshtml.cs`](../src/StreetlightReports/Pages/Staff/SignIn.cshtml.cs)) and
  accounts are created by the seeder.
- **Signing in:** `signInManager.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: true)`.
  Identity checks the salted password hash, counts failures and issues the cookie.
- **Password rules follow NCSC advice:** at least 12 characters, with no "must contain a symbol" rules.
- **Lockout:** 5 wrong attempts pauses sign-in for 15 minutes.
- **The cookie:** named `__Host-Staff`, so browsers only accept it over HTTPS for this site. It is
  `HttpOnly` (JavaScript cannot read it) and `SameSite=Lax`, and it expires after an hour of inactivity.
- **Authorisation:** one line protects the whole folder:

```csharp
options.Conventions.AuthorizeFolder("/Staff", StaffAccess.Policy);   // needs the Staff role
options.Conventions.AllowAnonymousToPage("/Staff/SignIn");
```

This is like wrapping routes in `Route::middleware(['auth', 'role:staff'])->group(...)`, except a
new page added to the folder is protected automatically.

The demo account's password comes from User Secrets, so it is never in the code or Git history.

---

## 11. The JSON API

[`Api/ReportsApi.cs`](../src/StreetlightReports/Api/ReportsApi.cs) uses **minimal APIs**: routes
mapped straight to methods, like closures in `routes/api.php`.

```csharp
var reports = app.MapGroup("/api/reports");
reports.MapGet("/", ListReportsAsync);
reports.MapGet("/{reference}", GetReportAsync);
reports.MapPost("/", CreateReportAsync).RequireRateLimiting(RateLimiting.Submissions);
```

Handler parameters are filled automatically: `string? status` from the query string,
`ReportInput input` from the JSON body, and `AppDbContext db` from dependency injection.

- **Typed results:** `Results<Ok<ReportDetails>, ProblemHttpResult>` declares every possible
  response, which also documents the API in the OpenAPI file.
- **Validation:** `builder.Services.AddValidation()` (new in .NET 10) checks the body against
  `ReportInput`'s attributes before the handler runs. Laravel answers validation failures with
  `422`; ASP.NET Core uses `400 Bad Request` with a standard "problem details" body (RFC 9457):

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "StreetName": ["Enter the name of the street"] }
}
```

- **Enums as strings:** `JsonStringEnumConverter` sends `"inProgress"` rather than `2`, and
  `allowIntegerValues: false` rejects numbers coming in.
- **The JSON shape is separate from the database** (`Api/ApiModels.cs`), like an API Resource, so
  the public API never exposes descriptions, staff names or internal notes.
- **CSRF** does not apply here: the API does not use cookies, and browsers will not send JSON
  across origins without CORS permission, which the app does not grant.

---

## 12. Security: where each defence lives

The README has a table mapped to the [OWASP Top 10:2025](https://top10.owasp.org/2025/). This
is where to find each defence in the code:

| Defence | Where |
| --- | --- |
| Security headers, Content Security Policy | `Infrastructure/SecurityHeaders.cs` |
| Rate limiting (posts only, per IP address) | `Infrastructure/RateLimiting.cs` and `[EnableRateLimiting]` on the pages |
| Staff-only folder, role policy | `Program.cs` (`AuthorizeFolder`, `AddPolicy`) |
| Anti-forgery tokens | Automatic for Razor Pages forms; tested in `ReportFormTests` |
| Over-posting protection | `ReportInput` and `[BindProperty]`; tested in `ReportFormTests` |
| Open redirect protection | `SafeReturnUrl` in `Pages/Staff/SignIn.cshtml.cs` |
| Generic sign-in errors and lockout | `Pages/Staff/SignIn.cshtml.cs` and `Program.cs` |
| Unguessable references | `Domain/ReferenceGenerator.cs` |
| No IDs in the confirmation URL | `Pages/Report/Confirmation.cshtml.cs` (TempData) |
| No stack traces for users | `UseExceptionHandler("/error")` and `Pages/Error.cshtml` |
| No personal data in logs or the public API | `FaultReportService` logging, `Api/ApiModels.cs` |
| Known-vulnerable package check | `dotnet list package --vulnerable --include-transitive` |

Two notes for a real deployment:

- Set `AllowedHosts` to the real domain name instead of `*`.
- Behind a load balancer, configure forwarded headers so the rate limiter sees each resident's
  IP address rather than the proxy's.

---

## 13. Accessibility: what the markup is doing

WCAG 2.2 added nine success criteria, six of which are needed for level AA. Dragging Movements
(2.5.7) does not apply, because nothing here is dragged. The other five are handled like this:

| New in 2.2 | Here |
| --- | --- |
| 2.4.11 Focus Not Obscured (Minimum) | Nothing sticky covers the focused element. |
| 2.5.8 Target Size (Minimum) | Choice cards and buttons are well over 24×24 pixels. |
| 3.2.6 Consistent Help | The "Get help" panel is in the same place on every page. |
| 3.3.7 Redundant Entry | After an error, everything the resident typed is still there. |
| 3.3.8 Accessible Authentication (Minimum) | `autocomplete="username"` and `"current-password"`, pasting allowed, a show password button, no CAPTCHA. |

Other details in the markup:

- `<html lang="en-GB">`, a skip link, and `<main id="main" tabindex="-1">` so the skip link moves focus.
- Every input has a `<label>`. Groups of questions use `<fieldset>` with a `<legend>`.
- The choice cards are real radio buttons, so arrow keys and screen readers work as usual. The
  label is stretched over the card, so the whole card is clickable.
- Decorative pixel art has `aria-hidden="true"`. Each fault's meaning is in its visible label.
- Tables have a `<caption>` and `scope="col"` headers. The wide queue table scrolls inside its
  own focusable region on small screens, which WCAG 1.4.10 Reflow allows for data tables.
- `aria-current="page"` marks the active filter tab, and `aria-current="step"` marks the current
  stage in the progress traffic light.
- The character count uses a polite live region that speaks after typing pauses, rather than
  after every keystroke.
- The flicker animation stays well inside 2.2.2 (under 5 seconds) and 2.3.1 (fewer than 3
  flashes a second), and honours `prefers-reduced-motion`.

Automated checks catch roughly a third of accessibility problems. Before calling it done, test
with a keyboard only, with NVDA (free on Windows), and at 400% zoom.

---

## 14. The front end without a framework

The job advert asks for "JavaScript and modern frontend frameworks". This first iteration
deliberately uses none. A council form must work on old phones and with JavaScript turned off,
so the server renders complete HTML and JavaScript only **enhances** it (progressive enhancement).
The map in iteration 2 is a better place for a framework.

**CSS** ([`wwwroot/css/site.css`](../src/StreetlightReports/wwwroot/css/site.css)) starts with
design tokens (custom properties such as `--night` and `--sodium`), so the palette lives in one
place. Each text colour is commented with its contrast ratio.

**JavaScript** ([`wwwroot/js/site.js`](../src/StreetlightReports/wwwroot/js/site.js)) is a single
ES module with four enhancements: focusing the error summary, live character counts, the show
password button and double-submit protection. The Content Security Policy forbids inline
scripts, so there are no `onclick=` attributes; everything uses `addEventListener`.

**The pixel art pipeline** is the most unusual part of the project:

1. [`PixelArt/SpriteLibrary.cs`](../src/StreetlightReports/PixelArt/SpriteLibrary.cs): each
   picture is ASCII art in a C# raw string, where one character is one pixel. A palette maps
   characters to colours (`'G'` is lit glass, `'O'` is unlit glass).
2. [`PixelArt/PixelSprite.cs`](../src/StreetlightReports/PixelArt/PixelSprite.cs) turns the grid
   into SVG once, when the app starts. Each run of same-coloured pixels on a row becomes a
   1-pixel-high rectangle, and each colour becomes one `<path>`. The hero street scene is 96×40
   pixels but only a few dozen SVG elements.
3. [`PixelArt/PixelSpriteTagHelper.cs`](../src/StreetlightReports/PixelArt/PixelSpriteTagHelper.cs)
   makes `<pixel-sprite name="lamp-flicker" scale="3" />` output that SVG inline.
4. Every path has a class such as `px-glass-on`, so CSS can recolour or animate any part. The
   flicker animation targets the glow layer of the `lamp-flicker` sprite, and the status traffic
   light dims all three lamps and lights one based on its parent's class.

`shape-rendering="crispEdges"` keeps the pixels sharp at any size.

---

## 15. Testing

The tests are in [`tests/StreetlightReports.Tests/`](../tests/StreetlightReports.Tests/).

- **Unit tests** (`DomainTests.cs`) check the rules directly: allowed status moves, reference
  format and validation messages. They need no web server and no database.
- **Integration tests** use `WebApplicationFactory<Program>`, which starts the real app in memory.
  `TestAppFactory` gives each test class its own SQLite file (like `RefreshDatabase`), turns off
  demo data, and creates a known staff account.

```csharp
var response = await browser.SubmitFormAsync("/report", new()
{
    ["Input.StreetName"] = "Hildreth Street",
    ["Input.Landmark"] = "Outside the market",
    ["Input.FaultType"] = "OnDuringDaylight",
});
Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
```

`SubmitFormAsync` loads the page first and copies its anti-forgery token, exactly as a browser
would. Laravel's test helpers usually skip CSRF; here it is tested for real.

Testing ideas worth borrowing: the over-posting test sends `Status=Resolved` and checks it is
ignored; the API test checks that staff names and notes never appear in public JSON; the security
test checks that no page contains inline scripts that the CSP would block.

---

## 16. Interview talking points

**"How did you put residents first?"**
Someone standing on a dark street often cannot read the number on a lamp post, so it is
optional and the form asks for a landmark instead. The reference avoids characters that are easy
to confuse when read aloud. The form asks for no personal details at all.

**"How did you meet WCAG 2.2?"**
GOV.UK patterns for errors and hints, statuses that never rely on colour alone (the traffic light
uses position as well), the five new 2.2 criteria that apply here, an animation that stays inside
the flash and motion rules, and a published accessibility statement.

**"How did you approach security?"**
Walk through the OWASP table: access control by folder, a Content Security Policy that blocks
inline script, parameterised SQL, anti-forgery tokens, rate limiting, lockout, and an input model
that prevents over-posting, each with a test.

**"Tell me about a bug you fixed."**
- *Lower-case URLs.* I turned on `LowercaseUrls` for tidy URLs. It also lowercased route values,
  so the queue linked to `/staff/reports/sl-7eqkrr` while references were stored in capitals, and
  every report page returned 404. I found it while testing with curl. The fix was to remove the
  setting (every page already had an explicit lowercase route) and normalise references, so
  hand-typed lowercase URLs still work. A test now covers it.
- *The model binding prefix.* An integration test that posted an empty form found an error page
  with no error summary. ASP.NET Core falls back to an empty prefix when no `Input.*` fields are
  posted, so the errors were stored under different keys. `[BindProperty(Name = "Input")]` fixed it.

**"What about two people updating the same record?"**
Optimistic concurrency. The form posts the status the user saw, and EF Core adds the original
status to the `UPDATE ... WHERE` clause, so a stale change does nothing. Show the SQL from
section 7.

**"Why these trade-offs?"**
- The rate limit counts every post, including ones with errors, and residents can share an IP
  address (offices, mobile networks). That is why it is a generous 10 in 10 minutes rather than 5.
- The current status is stored on the report as well as in the history, so the queue filter is a
  simple indexed query.
- The app targets .NET 10 LTS rather than the newer .NET 11.

**"How did you make a map accessible?"**
By not relying on it. The written location is always enough and the map only appears once
JavaScript is running. A single tap places the pin, which meets WCAG 2.2's new Dragging
Movements criterion. Keyboard users move the map under a crosshair and press Enter. What happens
is read out through a live region, staff pins differ by symbol as well as colour, and every
pinned report is also in the list view.

**"Have you integrated with an external API?"**
The Nominatim street finder (section 18): a typed `HttpClient` from `IHttpClientFactory`, a
4-second timeout, a day-long cache, one shared rate limit to respect the provider's usage policy,
graceful failure, and tests that use a stub handler instead of the network.

**"How would you take it further?"**
The roadmap in the README: photo uploads with location metadata stripped, email updates with
consent, an authenticated partner API, real borough boundaries with SQL Server's geography type,
SQL Server on Azure, and CI with GitHub Actions.

---

## 17. Practice exercises

Try these yourself. Each one touches a different part of the stack.

1. **Check the status of a report.** Add a page at `/report/status` where a resident types a
   reference and sees its public history. You will need a GET form, `[BindProperty(SupportsGet = true)]`,
   and a query that reuses `ReferenceGenerator.Normalise`.
2. **Pagination.** Show 10 reports per page in the staff queue with `Skip()` and `Take()`, and look
   at the SQL it produces (`LIMIT` and `OFFSET`).
3. **Let staff correct a pin.** Add a `MovePin(MapPin pin, string changedBy)` method to
   `FaultReport`, a small form on the staff report page (reuse the picker from the report form),
   and a test that a pin outside the service area is refused.
4. **A reopen rule.** Allow Resolved to go back to In progress. Change `ReportStatus.Next()` (or add
   `CanReopen()`), then write the test first and watch it fail.
5. **SQL Server.** Run SQL Server in Docker, switch the provider, and compare the generated
   migration with the SQLite one (look at `nvarchar(100)` and the index definitions).

---

## 18. Iteration 2: adding maps

The second iteration lets residents drop a pin on a map of Wandsworth and Richmond, gives staff a
map of every report, and adds a GeoJSON layer to the API. It touches every layer of the app, so
it is a good tour of how a feature grows.

| Layer | What changed |
| --- | --- |
| Domain | `MapPin` (a latitude and longitude that always travel together) and `ServiceArea` (the rectangle the service covers) |
| Database | Two nullable columns and a `CHECK` constraint, added by a second migration |
| Validation | A cross-field rule: both coordinates or neither, and inside the service area |
| API | A `location` on each report, `/api/reports.geojson`, and an internal street lookup |
| Integration | A typed `HttpClient` that asks OpenStreetMap's Nominatim service for street names |
| Pages | The map picker on the form, mini maps, and a staff map page |
| Front end | Leaflet (self-hosted), `maps.js`, and pixel art map pins |
| Security | The Content Security Policy now allows map tiles, and `Permissions-Policy` allows location |

### A second migration, and why SQLite rebuilt the table

```bash
dotnet ef migrations add AddReportLocation --project src/StreetlightReports --output-dir Data/Migrations
```

EF Core compared the classes with the last snapshot and found two new properties and a new
constraint. The SQL it generated is worth reading line by line:

```sql
ALTER TABLE "FaultReports" ADD "Latitude" REAL NULL;
ALTER TABLE "FaultReports" ADD "Longitude" REAL NULL;

CREATE TABLE "ef_temp_FaultReports" (
    ...all the columns...,
    CONSTRAINT "CK_FaultReports_PinComplete" CHECK ((Latitude IS NULL AND Longitude IS NULL)
                                                  OR (Latitude IS NOT NULL AND Longitude IS NOT NULL))
);
INSERT INTO "ef_temp_FaultReports" (...) SELECT ... FROM "FaultReports";

PRAGMA foreign_keys = 0;
DROP TABLE "FaultReports";
ALTER TABLE "ef_temp_FaultReports" RENAME TO "FaultReports";
PRAGMA foreign_keys = 1;

CREATE UNIQUE INDEX "IX_FaultReports_Reference" ON "FaultReports" ("Reference");
CREATE INDEX "IX_FaultReports_Status_CreatedAtUtc" ON "FaultReports" ("Status", "CreatedAtUtc");
```

SQLite can add a column, but it cannot add a constraint to an existing table. So EF Core builds a
new table with the constraint, copies every row across, drops the old table and renames the new
one. On SQL Server this would be a one-line `ALTER TABLE ... ADD CONSTRAINT`.

Notice `PRAGMA foreign_keys = 0`. With foreign keys switched on, SQLite treats `DROP TABLE` as
"delete every row first", and the `ON DELETE CASCADE` on `StatusChanges` would wipe the entire
status history. EF Core switches foreign keys off around the swap to stop that. It is a good
example of why you should always read a generated migration before running it on real data.

**Why a `CHECK` constraint when the app already validates?** Defence in depth: if a future bug,
script or person ever writes half a pin, the database refuses it. The rule is written in plain
SQL that works on both SQLite and SQL Server.

### Storing a pin

```csharp
public readonly record struct MapPin(double Latitude, double Longitude)
{
    public MapPin Rounded() => new(Math.Round(Latitude, 6), Math.Round(Longitude, 6));
}
```

`FaultReport` stores two nullable `double` columns (`REAL` in SQLite) and exposes them together
as `Pin`. That property has no setter, so EF Core does not try to map it. Six decimal places is
about 10 cm, plenty for finding a lamp post.

A spatial type (SQL Server's `geography`, or PostGIS) would let the database answer questions
such as "which reports are within 50 metres of here?" and check real borough boundaries. For a
rectangle and a few hundred points, two numbers are simpler. That is a trade-off worth naming in
an interview.

### Validation across fields: IValidatableObject

Attributes check one field at a time. "Both coordinates or neither, and inside the area" involves
two fields, so `ReportInput` implements `IValidatableObject`, which is like the `withValidator()`
hook on a Laravel Form Request:

```csharp
public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
{
    if (Latitude.HasValue != Longitude.HasValue)
        yield return new ValidationResult("Put the pin on the map again, or remove it", [nameof(Latitude)]);
    else if (Latitude is { } lat && Longitude is { } lng && !ServiceArea.Contains(lat, lng))
        yield return new ValidationResult("Put the pin somewhere in Wandsworth or Richmond. ...", [nameof(Latitude)]);
}
```

By default, ASP.NET Core only runs these cross-field rules when every single field is already
valid, so a resident would fix one batch of errors and then get a new one.
`options.ValidateComplexTypesIfChildValidationFails = true` in `Program.cs` makes all the
problems appear together, as the GOV.UK pattern expects. The same rule also protects the JSON API,
because .NET 10's `AddValidation()` runs `IValidatableObject` too (a test proves it).

### Leaflet, served from our own site

Leaflet is the most widely used open source map library. Instead of loading it from a CDN, the
files are in `wwwroot/lib/leaflet`. That keeps `script-src 'self'` in the Content Security Policy,
avoids depending on a third party at run time, and means visitors' browsers never contact the CDN.

The download was checked against the checksum published in the npm registry (OWASP A03, software
supply chain failures):

```bash
curl -s https://registry.npmjs.org/leaflet          # dist.integrity for 1.9.4: sha512-nxS1ynzJ...
curl -sL -o leaflet.tgz https://registry.npmjs.org/leaflet/-/leaflet-1.9.4.tgz
openssl dgst -sha512 -binary leaflet.tgz | openssl base64 -A   # must match exactly
```

Only pages with a map load it. They fill the layout's new `Head` section with
`<partial name="_MapAssets" />`, the same idea as `@push('scripts')` in Blade.

`asp-append-version` combined with `MapStaticAssets()` serves **fingerprinted** file names such as
`/lib/leaflet/leaflet.abc123.js`, so browsers can cache files for ever and still pick up new
versions, like Vite's versioned assets in Laravel. One test first looked for the plain file name
and failed for exactly this reason.

### Making a map accessible

Maps are hard for many people to use, so this one is designed never to be required:

- **Words first.** The street and landmark questions are always enough, and the map's heading says
  "(optional)".
- **Hidden until JavaScript runs.** The picker has the `hidden` attribute and `maps.js` removes it,
  so nobody without JavaScript sees a broken map.
- **No dragging needed.** One tap places the pin. WCAG 2.2 added Dragging Movements (2.5.7):
  anything you can drag must also work with a single pointer.
- **Keyboard.** The map can take focus. Arrow keys move it and + and - zoom. A crosshair marks the
  middle, and Enter or the "Put the pin in the middle of the map" button drops the pin there.
- **Screen readers.** A `role="status"` live region reads out what happened, for example: "Pin
  placed at your location. The nearest street is Balham High Road. A fault near here has already
  been reported."
- **Not colour alone.** Staff pins have a symbol (!, ... or a tick) as well as a colour, and the
  same reports are in the list view.
- **Focus is never lost.** When "Remove the pin" hides itself, focus moves to the next sensible button.
- **No scroll traps.** Scroll-wheel zoom is off, so scrolling the page never gets stuck inside a map.

### Calling another web service: the Nominatim street finder

When a pin lands, the form suggests the street name. The browser asks our server, and our server
asks OpenStreetMap's Nominatim service ("reverse geocoding"). See
[`Services/StreetFinder.cs`](../src/StreetlightReports/Services/StreetFinder.cs).

| Laravel | ASP.NET Core here |
| --- | --- |
| `Http::withHeaders([...])->get(...)` | A typed `HttpClient`, configured once in `Program.cs` |
| `config/services.php` | The options pattern: `GeocodingOptions` bound to the "Geocoding" section of appsettings.json |
| `Cache::remember($key, $ttl, fn () => ...)` | `IMemoryCache`, with `TryGetValue` and `Set` |
| `throttle` middleware | A rate limiter with one shared partition for everyone |
| `Http::fake()` | A stub `HttpMessageHandler` in the tests |

```csharp
builder.Services.AddHttpClient<IStreetFinder, NominatimStreetFinder>((services, client) =>
{
    var options = services.GetRequiredService<IOptions<GeocodingOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(4);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
});
```

`IHttpClientFactory` manages the connections underneath. Writing `new HttpClient()` for every
request can run out of sockets under load, which is a classic .NET mistake.

Being a good citizen of a free service:

- **Nominatim allows one request per second from the whole app.** The endpoint's rate limiter uses
  a single partition for every visitor, with a short queue, rather than one partition per IP address.
- **Answers are cached for a day**, keyed on coordinates rounded to about 10 metres, so nearby
  pins share one lookup.
- **The browser waits 700 ms** after the pin stops moving before asking, so dragging a pin does
  not send a burst of requests.
- **The app identifies itself** in the `User-Agent` header, as the usage policy asks. A real
  deployment should add contact details there.
- **It fails gracefully.** A timeout, a 500 or unreadable JSON just means no suggestion, and the
  resident types the street name as before (OWASP A10, mishandling of exceptional conditions).
- **It is not an open proxy.** The endpoint only looks up points inside the service area and only
  ever calls one fixed host, which rules out server-side request forgery (SSRF is part of A01 in
  the 2025 list).

The code depends on the `IStreetFinder` interface, not on Nominatim. The integration tests
register a `FakeStreetFinder`, so they never touch the internet. `StreetFinderTests` checks the
real class against a stub handler: the exact URL it requests, how it reads the reply, the cache,
and what happens when the service fails.

### GeoJSON: the format maps speak

`/api/reports.geojson` returns a GeoJSON `FeatureCollection` (RFC 7946) with the content type
`application/geo+json`. Leaflet, QGIS and most open data portals can load it directly. The staff
map in this app is built from that same public endpoint, so the front end uses our own API.

The famous trap: **GeoJSON writes coordinates as `[longitude, latitude]`**, while Leaflet and most
people say latitude first. Swap them and every pin lands in the wrong place, often in the sea.
`GeoJsonPoint` and the `toLatLng()` helper in `maps.js` each do the swap in one place, and a test
checks the order.

### Keeping the front end safe

- **No HTML strings from data.** Pop-ups and the "already reported" list are built with
  `document.createElement` and `textContent`. A landmark containing `<script>` would be shown as
  text, never run.
- **The CSP changed by exactly one source.** `img-src 'self' https://tile.openstreetmap.org` allows
  map tiles and nothing else. `script-src` is still `'self'`.
- **`Permissions-Policy: geolocation=(self)`.** This site may ask for the visitor's location;
  embedded third parties may not. The browser still asks the visitor first, and the position is
  only saved if they send the report, as the pin.
- **Settings without inline script.** The tile URL, attribution and service area reach JavaScript
  through data attributes on a `<template id="map-kit">` element. That needs no inline `<script>`
  and no `Html.Raw`.

### Culture: why "51.443993" needed care

Model binding reads form values using the current culture. On a server set to a culture that uses
a comma as the decimal separator, "51.443993" would not be read as a decimal at all.
`UseRequestLocalization()` with `en-GB` as the only culture fixes the behaviour everywhere, and
coordinates are always written with `CultureInfo.InvariantCulture`.

### A Razor gotcha met along the way

```cshtml
<partial name="_StatusFilterTabs" model="new StatusFilterTabs("/Staff/Map", ...)" />   @* does not compile *@
```

The attribute value is wrapped in double quotes, so the C# string inside ends it early. The fix is
to build the model in a `@{ var tabs = ...; }` block first and pass `model="tabs"`.
