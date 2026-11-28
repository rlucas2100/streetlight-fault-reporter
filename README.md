# Report a streetlight fault

A council-style digital service built with **ASP.NET Core Razor Pages, EF Core and SQLite**.
Residents report a streetlight that is out, flickering or on during the day. The street
lighting team triages the reports in a staff queue, and other systems can use a small JSON API.

> **This is a portfolio demo.** The reports, staff and phone number are fictional, and nothing
> is sent to a council. Street names are real places around Balham, Wandsworth and Richmond.

![The start page: a pixel art terrace at night where one streetlight is out and a resident is reporting it](docs/screenshots/start-page.png)

## What it does

| Screen | What happens |
| --- | --- |
| **Report a fault** | The resident gives the street and the nearest landmark, picks what is wrong (light out, flickering or on during daylight) and can add the lamp post number and a description. |
| **Confirmation** | Shows a reference such as `SL-7K4M2Q` and the location they reported. |
| **Staff queue** | Signed-in staff filter reports by status, search by reference, street or landmark, and open a report. |
| **Report detail** | Staff move a report from Received to In progress to Resolved, with an optional note. Every change is recorded with who made it and when. |
| **JSON API** | `GET /api/reports`, `GET /api/reports/{reference}` and `POST /api/reports`, described by an OpenAPI document. |

<p>
  <img src="docs/screenshots/report-form.png" width="49%" alt="The report form, with pixel art cards for the three kinds of fault">
  <img src="docs/screenshots/confirmation.png" width="49%" alt="The confirmation page, showing the reference number in a large amber box">
</p>
<p>
  <img src="docs/screenshots/staff-queue.png" width="49%" alt="The staff queue: a table of reports with traffic light status tags">
  <img src="docs/screenshots/staff-report.png" width="49%" alt="A report's detail page with its history and a traffic light progress indicator">
</p>

## Design decisions

- **The lamp post number is optional.** Someone standing on a dark street often cannot read the
  small plate on the post, so the form asks for a landmark instead ("outside the library,
  opposite the bus stop"). The number helps, but nobody is blocked without it.
- **References are random and easy to read aloud.** `SL-7K4M2Q` is generated with a
  cryptographic random number generator, so references cannot be guessed or worked through in
  order. It leaves out 0/O, 1/I/L and U, so it reads clearly over the phone and is unlikely to
  spell a word.
- **Statuses are a traffic light.** Red for Received, amber for In progress, green for Resolved.
  As on a real traffic light, the position of the lit lamp carries the meaning as well as the
  colour, and the status is always written out in words.
- **No personal data.** The form never asks for a name or email address. Descriptions are kept
  out of the public API and out of the logs, in case residents type personal details into them.
- **Pixel art drawn as text.** The illustrations are ASCII art in
  [`SpriteLibrary.cs`](src/StreetlightReports/PixelArt/SpriteLibrary.cs), turned into inline SVG
  by a custom tag helper (`<pixel-sprite name="lamp-out" />`). They are sharp at any size, need
  no image files, and the stylesheet can animate parts of them.

## Accessibility (WCAG 2.2 AA)

Built to meet WCAG 2.2 at level AA, following patterns from the GOV.UK Design System.

| What | How |
| --- | --- |
| Forms | Visible labels, hints and errors linked with `aria-describedby`; an error summary that links to each field; "Error:" added to the page title; answers kept after a failed submit (3.3.7 Redundant Entry). |
| Colour and contrast | All text is 4.5:1 or better (most is over 7:1). Status never relies on colour alone (1.4.1). |
| Keyboard and focus | Native form controls, a skip link and a high-visibility yellow focus style that nothing covers (2.4.7, 2.4.11). |
| Target size | Choice cards are large tap targets and buttons are at least 44px tall (2.5.8). |
| Motion | The "flickering" animation runs for under 5 seconds, blinks about twice a second and switches off with `prefers-reduced-motion` (2.2.2, 2.3.1). |
| Sign-in | Works with password managers, allows pasting and has a show password button. No CAPTCHA (3.3.8 Accessible Authentication). |
| Help | The help panel is in the same place on every page (3.2.6 Consistent Help). |
| Typeface | Atkinson Hyperlegible, designed by the Braille Institute for readers with low vision, hosted on this site. |

There is an [accessibility statement](src/StreetlightReports/Pages/Accessibility.cshtml) page in the app, as UK public sector websites must publish one.
The service has not been independently audited or tested with disabled users.

## Security (OWASP Top 10:2025)

| Risk | How this app handles it |
| --- | --- |
| A01 Broken access control | The whole `/Staff` folder needs the Staff role. The confirmation page reads the reference from an encrypted cookie, not the URL. |
| A02 Security misconfiguration | Content Security Policy with no inline scripts or styles, `nosniff`, `frame-ancestors 'none'`, HSTS, and no stack traces outside development. |
| A03 Software supply chain failures | Few dependencies, pinned versions, `dotnet list package --vulnerable` checks, and the font is hosted here rather than on a CDN. |
| A04 Cryptographic failures | HTTPS only. Passwords are salted and hashed by ASP.NET Core Identity. Cookies are encrypted with Data Protection. |
| A05 Injection | EF Core always sends values as SQL parameters, Razor encodes all output, and the CSP blocks inline script. |
| A06 Insecure design | Rate limits on reports and sign-in, a separate input model to stop over-posting, and checks that stop two staff members overwriting each other's changes. |
| A07 Authentication failures | Account lockout after 5 attempts, long passwords (NCSC guidance), one generic error message, `__Host-` cookies that are `Secure`, `HttpOnly` and `SameSite`, sign-out by POST only, and protection against open redirects. |
| A08 Software or data integrity failures | Anti-forgery tokens on every form, and the status history is only ever appended to. |
| A09 Security logging and alerting failures | Failed sign-ins and status changes are logged; personal data is not. |
| A10 Mishandling of exceptional conditions | Friendly error pages, JSON problem details for the API, and status changes that fail closed when the data has moved on. |

## Tech stack

- **.NET 10** (long-term support): ASP.NET Core Razor Pages and minimal APIs
- **EF Core 10** with **SQLite** (one line to change for SQL Server)
- **ASP.NET Core Identity** for staff accounts
- **xUnit** and `WebApplicationFactory`: 45 unit and integration tests
- Hand-written CSS and a small amount of vanilla JavaScript for progressive enhancement. Every page works without JavaScript.

## Running it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/rlucas2100/StreetlightReports.git
cd StreetlightReports

# Trust the local HTTPS certificate (once per machine)
dotnet dev-certs https --trust

# Choose a password for the demo staff account. It is stored outside the repository.
dotnet user-secrets set "DemoStaff:Password" "choose-a-long-passphrase" --project src/StreetlightReports

dotnet run --project src/StreetlightReports
```

Open <https://localhost:7115>. To see the staff area, sign in as `staff@example.org` with the
password you chose.

The SQLite database is created and filled with fictional reports on first run, at
`src/StreetlightReports/App_Data/streetlights.db`. Delete that file to start again.

## Running the tests

```bash
dotnet test
```

The integration tests start the real app in memory with a throwaway database. They cover the resident journey,
anti-forgery protection, over-posting, staff sign-in, the status rules, the API and the security headers.

## The API

```bash
# Reports in progress, newest first (descriptions are never included)
curl https://localhost:7115/api/reports?status=inProgress

# One report and its public history
curl https://localhost:7115/api/reports/SL-7K4M2Q

# Report a fault
curl -X POST https://localhost:7115/api/reports \
  -H "Content-Type: application/json" \
  -d '{"streetName":"Garratt Lane","landmark":"Opposite the bus garage","faultType":"lightOut"}'
```

There are more examples on the app's `/developers` page and in
[`StreetlightReports.http`](src/StreetlightReports/StreetlightReports.http). The OpenAPI document is at `/openapi/v1.json`.

## Project structure

```text
src/StreetlightReports/
├── Program.cs            Services, middleware and endpoints: the whole app wiring on one page
├── Domain/               FaultReport, StatusChange and the status rules
├── Data/                 AppDbContext, migrations and the demo data seeder
├── Services/             The input model (validation rules), FaultReportService and queries
├── Api/                  Minimal API endpoints and the JSON shapes
├── Pages/                Razor Pages: the resident journey, the staff area and error pages
├── Infrastructure/       Security headers, rate limiting, error pages, dates and form helpers
├── PixelArt/             The sprite library and the <pixel-sprite> tag helper
└── wwwroot/              CSS, JavaScript, fonts and the favicon
tests/StreetlightReports.Tests/
docs/                     Learning guide and screenshots
```

## Roadmap

The first iteration is deliberately small. Planned next steps:

1. **Maps.** A resident can drop a pin, centred on Wandsworth and Richmond (Balham, Earlsfield,
   SW18). Uses Leaflet with OpenStreetMap tiles, adds latitude and longitude through a new
   migration, and shows a staff map of open faults.
2. **Photo uploads.** Optional photo with type and size checks, location metadata stripped,
   and files stored outside `wwwroot`.
3. **Email updates.** An optional email address for "fixed" notifications, with clear consent
   and a retention period.
4. **Partner API.** Authenticated endpoints (API keys or OAuth) so a lighting contractor's
   system can update statuses, with versioning.
5. **Also considered:** a "check the status of a report" page, duplicate detection for the same
   light, SQL Server with an Azure deployment, and GitHub Actions CI.

## Learning notes

[`docs/learning-guide.md`](docs/learning-guide.md) explains how the app works step by step,
comparing each part with its Laravel equivalent and including the SQL that EF Core generates.

## Author

Made by Ryan Lucas ([rlucas2100](https://github.com/rlucas2100)).
